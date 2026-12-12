# 11 — Numerics and Performance

This document defines the numerical building blocks, the memory model, the blocking
strategy, the native solver choices, and the performance rules for RandoliX.

The design target is not one model size. It is a family of models and machines, from a
small verification case on a laptop to a very large production case on a server. The
solver adapts to the user's core count and RAM budget.

---

## 1. Numerical building blocks

| Block | Size | Method |
|---|---|---|
| Modal covariance $C$ | $n_m \times n_m$, typically 100–1000 | Dense integration, Cholesky, eigen-decomposition |
| Modal displacement basis | $N \times 3 \times n_m$ | Streamed blocks |
| Modal stress basis | $N \times 6 \times n_m$ | Streamed blocks |
| Sparse stiffness $K$ | $n_{\mathrm{dof}} \times n_{\mathrm{dof}}$ | Sparse direct factorization |
| Sparse mass $M$ | $n_{\mathrm{dof}} \times n_{\mathrm{dof}}$ | Sparse storage, matrix-vector products |
| Residual vectors | $3N \times n_{\mathrm{res}}$ | Sparse solves and cache |
| Response covariance per node | $3 \times 3$ or $6 \times 6$ | Small dense products |

The covariance matrix is tiny compared with the field data. The field data are the
scaling problem. The sparse factorization is the memory problem when RESVEC is enabled.

---

## 2. Dense covariance work

### 2.1 Covariance build

For $n_m$ modes, the number of unique Hermitian pairs is

$$
N_{\mathrm{pairs}} = \frac{n_m(n_m+1)}{2}.
$$

For 300 modes, 45 150 pairs. For 1000 modes, 500 500 pairs. Each pair requires a
frequency integral with adaptive quadrature.

The work is small compared with full-field combination, but it is not free. The
integrator must:

- reuse the frequency grid across pairs;
- cache transfer-function values where possible;
- refine only near the relevant resonances;
- use symmetry to halve the work;
- parallelize over pairs without oversubscribing.

### 2.2 Cholesky

For a Hermitian positive-definite $C$,

$$
\mathbf C = \mathbf L\mathbf L^H.
$$

The cost is approximately

$$
\frac{1}{3}n_m^3
$$

floating-point operations. For 300 modes, that is about 9 million operations. For 1000
modes, about 333 million. Both are negligible compared with the field combination.

If $C$ is semidefinite, use an eigendecomposition with a documented eigenvalue floor.
Do not add an undocumented jitter.

### 2.3 Eigen-decomposition

The symmetric eigendecomposition costs $O(n_m^{3})$ and is used for:

- diagnostics;
- rank truncation;
- positive-semidefiniteness checks;
- covariance contribution analysis.

It is not on the hot path for every node.

---

## 3. Sparse stiffness factorization

### 3.1 When it is needed

The sparse factorization is needed only for RESVEC. It is not needed for a pure modal
combination when residual correction is disabled.

The factorization must use the constrained stiffness matrix. The constraints must match
the modal analysis.

### 3.2 Primary backend: Intel oneMKL PARDISO

PARDISO is the primary in-core sparse direct solver.

Recommended settings, subject to the wrapper API:

| Setting | Value | Reason |
|---|---|---|
| Matrix type | symmetric positive definite | Structural stiffness after constraints. |
| Reordering | nested dissection | Good fill-in reduction for 3D models. |
| Threads | effective core count | Match the process budget. |
| Index base | zero-based | Match the managed arrays. |
| 64-bit integers | enabled for large problems | Avoid 32-bit overflow. |
| Memory reporting | enabled | Compare estimated and actual factor memory. |
| Matrix check | enabled in debug | Catch structural errors early. |

For very large problems, use the 64-bit interface. A 32-bit index space is not sufficient
for models with hundreds of millions of nonzeros or more.

### 3.3 Out-of-core backend

When the factor does not fit the RAM budget:

- oneMKL DSS may be used for out-of-core factorization and solve;
- MUMPS may be used as an alternative out-of-core backend;
- the solver reports the chosen strategy and the temporary disk requirement;
- the temporary directory must have enough free space;
- cancellation and cleanup must remove temporary files.

### 3.4 MUMPS

MUMPS is an optional multifrontal solver with out-of-core support. Relevant controls:

- out-of-core activation;
- memory limit;
- ordering;
- parallelism;
- error reporting.

The exact control indices depend on the MUMPS version. The wrapper must document the
supported version and test it against a reference matrix.

### 3.5 Managed fallback

A managed dense or sparse solver is used for:

- small test matrices;
- environments without native libraries;
- verification of the native wrapper.

The fallback must not be used silently for a large production model. If it is selected
because a native library is missing, the run fails with exit code 6 unless the user
explicitly allows the fallback.

### 3.6 Factorization memory

The factor storage depends on fill-in. A planning estimate is:

$$
M_{\mathrm{factor}} \approx \eta\ M_{\mathrm{K}},
$$

where $\eta$ is typically between 2 and 10 for 3D solid models, and can be larger for
unfavorable orderings.

The solver must query the library for its estimate and compare it with the budget before
committing. If the estimate exceeds the budget, it must choose out-of-core or fail with
exit code 5.

---

## 4. Memory model

### 4.1 Budget components

The RAM budget covers:

- managed heap;
- pooled arrays;
- native solver factors and workspaces;
- modal cache in RAM;
- output buffers;
- file cache pressure;
- safety reserve.

A safety reserve of at least 10–15% is recommended. The default budget is 75% of
physical RAM, which leaves room for the operating system and native overhead.

### 4.2 Block-size selection

For a node block of $n_b$ nodes, $n_m$ modes, and $c$ components per node, the modal
block size is

$$
M_{\mathrm{block}} =
n_b \times c \times n_m \times 8\ \text{bytes}.
$$

For displacement, $c = 3$. For stress, $c = 6$.

The transformed block $Y = A L$ has the same size. The covariance workspace is
$n_b \times c \times c$.

Choose $n_b$ such that

$$
M_{\mathrm{block}} + M_{\mathrm{transformed}} + M_{\mathrm{covariance}} +
M_{\mathrm{reserve}}
\le M_{\mathrm{budget}}.
$$

Round $n_b$ down to a cache-friendly multiple, for example 256 or 1024 nodes.

### 4.3 Example block sizes

For $n_m = 300$:

| Nodes per block | Displacement block | Stress block |
|---:|---:|---:|
| 256 | 1.84 MB | 3.69 MB |
| 1024 | 7.37 MB | 14.7 MB |
| 4096 | 29.5 MB | 59.0 MB |
| 16384 | 118 MB | 236 MB |

With the transformed block and workspace, multiply by roughly 2.5. A 4096-node stress
block needs about 150 MB, which is reasonable on a workstation but may be too large on a
small machine. The block size must be adaptive.

### 4.4 Cache size

The node-major modal cache for displacement is

$$
M_{u,\mathrm{cache}} = N \times 3 \times n_m \times 8.
$$

For stress,

$$
M_{\sigma,\mathrm{cache}} = N \times 6 \times n_m \times 8.
$$

Examples:

| Nodes | Modes | Displacement cache | Stress cache |
|---:|---:|---:|---:|
| 100 000 | 300 | 720 MB | 1.44 GB |
| 1 000 000 | 300 | 7.2 GB | 14.4 GB |
| 15 000 000 | 300 | 108 GB | 216 GB |

A single-precision cache halves these values but introduces a precision trade-off. The
default is double precision. A float cache may be enabled only with a documented error
budget and a validation case.

### 4.5 Out-of-core cache

When the cache does not fit:

- store it in a node-major binary file;
- memory-map it or read it in blocks;
- keep a small LRU page cache;
- verify a header, version, dimensions, and checksum before use;
- invalidate the cache when the source files or settings change.

The cache is an optimization, not a source of truth. It can always be rebuilt from the
CalculiX files.

---

## 5. Block processing

### 5.1 Node-major layout

The FRD file is organized by result block and mode. The covariance combination wants
all modes for a node block. A node-major cache is therefore built once:

```text
node block 0: [node 0: all modes, components], [node 1: ...], ...
node block 1: ...
```

The exact binary layout is an implementation detail, but the access pattern is
normative: a block of nodes must be readable without scanning all modes.

### 5.2 Displacement combination

For a node block:

1. Read the displacement basis $A_b$ of size $n_b \times 3 \times n_z$.
2. Reshape to three component matrices $A_x$, $A_y$, $A_z$, each $n_b \times n_z$.
3. Compute $Y_c = A_c L$ for each component.
4. For each node, compute the 3 × 3 covariance from the rows of $Y$.
5. Write the requested components.
6. Release the block.

### 5.3 Stress combination

For a node block:

1. Read the stress basis $A_b$ of size $n_b \times 6 \times n_z$.
2. Compute $Y_c = A_c L$ for each of the six components.
3. For each node, compute the 6 × 6 covariance:

$$
C_{ab} = \sum_{r=1}^{n_z} Y_{a,r}\ \overline{Y_{b,r}}.
$$

For real-valued bases and a real covariance factor, the overbar has no effect and the
computation is a plain sum of products. For a complex Hermitian factorization, the
conjugate must be retained.

4. Compute the requested component RMS values and the von Mises RMS.
5. Write the requested fields.
6. Release the block.

Only the 21 unique entries of the 6 × 6 covariance are needed. The full 6 × 6 matrix is
small and can be kept in registers or a local buffer.

### 5.4 Mode blocking

If a node block cannot hold all modes, process mode blocks:

1. Read modes `r..s` for the node block.
2. Accumulate their contribution to the per-node covariance.
3. Continue with the next mode block.
4. Do not discard the per-node covariance accumulator.

This keeps the working set bounded by the node block and one mode block. The node block
is the outer loop; the mode block is the inner loop.

### 5.5 Parallelism

- Parallelize over node blocks, not over individual nodes.
- Each worker owns its block buffers.
- Do not share a single covariance accumulator across threads.
- Reductions are deterministic: assign blocks to workers in a fixed order and combine
  partial results in block order.
- Avoid nested parallelism inside native BLAS calls. Use a single thread pool budget.

---

## 6. Frequency-domain work

The frequency path is used for:

- PSD curves at selected nodes;
- verification of the covariance path;
- diagnostics.

For $n_{\mathrm{curve}}$ nodes, $n_c$ components, and $n_f$ frequencies, the cost is

$$
O\left(n_{\mathrm{curve}}\ n_c\ n_m\ n_f\right)
$$

for the transfer-function evaluation, plus the integration cost.

For 100 nodes, 3 components, 300 modes, 2000 frequencies:

$$
100 \times 3 \times 300 \times 2000 = 180\ \mathrm{million}
$$

complex operations. This is small. For 10 000 nodes it is 18 billion, which is still
manageable but should be blocked and parallelized by node.

The full-field path is not evaluated frequency by frequency. That would be

$$
O\left(N\ n_m\ n_f\right),
$$

which is orders of magnitude larger.

---

## 7. Threading model

### 7.1 One budget

`--cores` is the single budget. It is split between:

- native math threads;
- managed block workers;
- I/O threads.

Do not let each layer create its own full set of threads.

### 7.2 Native math

- Set `MKL_NUM_THREADS` and `OMP_NUM_THREADS` before the first native call.
- Use the native API to set the thread count as well, if available.
- Record the effective count.
- For small matrices, native threading may be slower; use a threshold below which the
  call is single-threaded.

### 7.3 Managed parallelism

- Use `Parallel.For` or a task pool with `MaxDegreeOfParallelism`.
- Partition by node block, not by node.
- Avoid false sharing by giving each worker its own buffers.
- Avoid `lock` inside hot loops.
- Check cancellation at block boundaries.

### 7.4 NUMA and processor groups

For machines with more than one processor group or NUMA node:

- report the topology in the run log;
- prefer memory allocation close to the worker;
- avoid migrating large buffers between NUMA nodes;
- do not assume a single flat core count above the group limit.

---

## 8. I/O strategy

### 8.1 Reading

- Read the FRD sequentially once to build metadata and the cache.
- Use large buffered reads.
- Avoid random access in the ASCII file.
- Parse in a streaming fashion; do not split the whole file into strings.
- Validate block headers and counts early.

### 8.2 Writing

- Stream result blocks.
- Use buffered writes.
- Flush and validate at the end.
- Write to a temporary file and rename atomically.
- Do not hold the whole output in memory.

### 8.3 Cache

- Store a header with magic, version, endianness, precision, dimensions, and source
  hashes.
- Store data in a node-major or block-major layout suitable for the combination.
- Use a checksum per block or for the whole file.
- Detect truncation and corruption.
- Rebuild automatically when the source changes, unless the user forbids it.

### 8.4 Temporary space

Out-of-core factorization and large caches need temporary disk space. The solver must:

- estimate the requirement;
- check free space before starting;
- fail early with exit code 5 if insufficient;
- clean up on success and on failure where possible;
- leave a diagnostic path if cleanup fails.

---

## 9. Performance model

### 9.1 Full-field covariance

The dominant cost is

$$
O\left(N\ n_z^2\right)
$$

per scalar component, where $n_z = n_m + n_{\mathrm{res}}$.

For $N = 10^{6}$, $n_z = 300$, one component:

$$
10^6 \times 300^2 = 9\times10^{10}
$$

multiply-adds. With six stress components and 21 covariance entries, the constant
factor is larger, but the scaling is the same.

### 9.2 Frequency path

For selected curves, the cost is

$$
O\left(n_{\mathrm{curve}}\ n_c\ n_m\ n_f\right).
$$

This is why curves are cheap and full fields are not.

### 9.3 Sparse factorization

The factorization cost depends on the fill-in and the ordering. It can dominate the
entire run for RESVEC on a large model. It must be measured and reported separately.

### 9.4 I/O

The ASCII FRD can be very large. For 300 modes:

| Nodes | Displacement values | Stress values | Approx. ASCII volume |
|---:|---:|---:|---:|
| 100 000 | 90 M | 180 M | 2–4 GB |
| 1 000 000 | 900 M | 1.8 B | 20–40 GB |
| 15 000 000 | 13.5 B | 27 B | 300–600 GB |

The exact volume depends on formatting and line lengths. A binary node-major cache is
essential for repeated passes. The first read may be I/O-bound; subsequent passes should
use the cache.

---

## 10. Benchmark matrix

Performance claims must be backed by measurements. The benchmark suite covers:

| Dimension | Values |
|---|---|
| Nodes | 10k, 100k, 1M, 15M |
| Modes | 100, 300, 500 |
| Inputs | 1, 3, 10 |
| Stress | off, on |
| RESVEC | off, on |
| Damping | 1%, 2%, 5% |
| Spectrum | flat, measured, narrow-band |
| Backend | MKL PARDISO, DSS, MUMPS, managed |
| Machine | laptop, workstation, server |

Metrics:

- wall-clock time per stage;
- peak managed and native memory;
- I/O bytes read and written;
- cache hit rate;
- factorization fill-in;
- effective GFLOPS for dense blocks;
- convergence and integration error;
- output file size.

The benchmark must not hard-code a 15-million-node case. That case is one row in a
scaling study, not an assumption in the code.

---

## 11. Failure modes and responses

| Failure | Response |
|---|---|
| Native library missing | Exit 6, name the library, platform, and installation action. |
| Factor memory exceeds budget | Switch to out-of-core or exit 5 before allocation. |
| Temporary disk full | Exit 5 or 7 with the path and required space. |
| Cache corrupt | Delete and rebuild, or exit 4 if rebuild is disabled. |
| Non-finite result | Stop, identify the stage and node, exit 4. |
| Covariance not positive semidefinite | Report the negative eigenvalue and the source; exit 4. |
| Thread oversubscription | Reduce native threads, log the change. |
| Output file exists | Exit 7 unless overwrite is enabled. |
| Cancellation | Flush, mark partial, exit 130. |

---

## 12. Validation ideas

1. **Block independence.** A field computed in blocks must match the same field computed
   in one block within tolerance.
2. **Mode-block independence.** Processing modes in blocks must match the single-block
   reference.
3. **Cache round-trip.** A cache written and read back must reproduce the source values
   bit-for-bit or within the documented precision.
4. **Memory estimate.** The predicted peak memory must be within a documented margin of
   the actual peak.
5. **Thread scaling.** Throughput must improve with cores up to the memory-bandwidth
   limit; it must not collapse from oversubscription.
6. **Determinism.** Repeated runs with the same settings must produce identical numeric
   output.
7. **Sparse solver comparison.** PARDISO, DSS, MUMPS, and the managed fallback must agree
   on a small matrix within tolerance.
8. **Factorization residual.** $\lVert K x - b\rVert / \lVert b\rVert$ must be below the documented
   tolerance.
9. **Out-of-core equivalence.** An out-of-core run must match an in-core run on a
   problem that fits both.
10. **I/O scaling.** The cache must reduce the second-pass time significantly on a large
    synthetic case.
11. **Cancellation.** A cancelled factorization or block loop must clean up temporary
    files and leave a partial manifest.

---

## 13. References

1. Intel oneMKL Developer Reference, PARDISO and DSS.
2. MKL.NET package documentation.
3. MUMPS User's Guide.
4. Schenk and Gärtner, "Solving unsymmetric sparse systems of linear equations with
   PARDISO", 2004.
5. Golub and Van Loan, *Matrix Computations*.
6. .NET runtime documentation, `ArrayPool<T>`, `Parallel`, and memory-mapped files.
