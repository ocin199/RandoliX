# 12 — Architecture and Validation

This document describes the logical architecture, the data flow, the test strategy, and
the acceptance criteria for RandoliX.

It deliberately avoids namespace names and class names. The code does not exist yet, and
the documentation must not pretend that it does. The responsibilities and boundaries
defined here are normative; the eventual code must fit them.

---

## 1. Architectural principles

1. **Read-only CalculiX.** The solver never launches or modifies CalculiX.
2. **Thin console, rich solver.** The console owns process concerns; the solver owns
   mathematics and data.
3. **One stress path.** Path A: CalculiX modal stresses, combined by RandoliX.
4. **Explicit output.** Stress and displacement fields are written only when requested.
5. **Budget-driven scaling.** Core count and RAM budget drive blocking and solver choice.
6. **Streaming by default.** Full modal fields are not held in memory unless the budget
   allows it.
7. **Reproducibility.** Deterministic settings produce deterministic numeric output.
8. **Testable boundaries.** Parsing, mathematics, I/O, and native interop are separable.
9. **No silent degradation.** Every approximation, truncation, or fallback is reported.
10. **Documentation is normative.** Formulas, units, and formats live in `doc/`.

---

## 2. Logical layers

### 2.1 Console host

Responsibilities:

- parse command-line arguments;
- configure Serilog and `ILogger<T>`;
- create the run identifier and output directory;
- load and validate the control deck;
- run the pipeline;
- present progress and the final summary;
- map failures to exit codes;
- flush logs and write the manifest.

The console host does not contain solver mathematics. It does not read FRD blocks or
factorize matrices.

### 2.2 Deck parsing and validation

Responsibilities:

- tokenize and parse the control deck;
- resolve includes;
- build a typed configuration;
- validate names, units, PSD tables, coherence, damping, sets, and output requests;
- report file and line for every diagnostic;
- produce stable warning and error codes.

This layer must be usable without the solver, so that `--validate` and `--dry-run` are
cheap.

### 2.3 Model and set resolution

Responsibilities:

- read the CalculiX model subset;
- build node and element maps;
- resolve node and element sets;
- read materials, sections, orientations, boundary conditions, and equations;
- provide the DOF map;
- validate that referenced sets exist and are non-empty.

This layer does not compute stresses.

### 2.4 CalculiX result adapters

Responsibilities:

- read `.dat`, `.frd`, `.eig`, `.sti`, `.mas`, and `.dof`;
- identify the modal step and mode ordering;
- read modal displacements and modal stresses;
- read static stress fields for RESVEC;
- build a node-major binary cache;
- validate dimensions, hashes, and precision;
- report missing or inconsistent data.

The adapters are the only place that knows the file formats. The rest of the solver
works with normalized in-memory or cache-backed modal data.

### 2.5 Modal engine

Responsibilities:

- verify mass normalization;
- compute participation factors and effective mass;
- build influence vectors;
- perform the residual-vector solves;
- compute residual stress from static fields;
- store residual basis data;
- report residual metrics.

It depends on the sparse solver abstraction, not on a specific native library.

### 2.6 Spectral engine

Responsibilities:

- represent one-sided PSDs and cross-spectra;
- interpolate and integrate;
- build the modal covariance matrix;
- apply PSDCOM;
- factorize the covariance;
- compute response covariance blocks;
- produce curve transfers.

It must be usable with a small dense reference implementation and with the optimized
block path.

### 2.7 Result engine

Responsibilities:

- combine displacement and stress bases with the covariance;
- compute 1σ components, magnitude, and von Mises;
- evaluate PSD curves at element-set nodes;
- apply residual terms;
- produce per-node results in blocks.

It does not know about file formats.

### 2.8 Output writers

Responsibilities:

- write FRD fields;
- write CSV curves;
- write JSON summaries;
- write the manifest;
- stream large outputs;
- write atomically;
- compute hashes;
- preserve node and element identifiers.

Writers do not compute physics.

### 2.9 Numerics and native interop

Responsibilities:

- dense BLAS/LAPACK operations;
- sparse factorization and solve;
- memory and thread configuration;
- native library resolution;
- managed fallback;
- error mapping from native codes to stable diagnostics.

Native interop is isolated behind an abstraction. The rest of the solver does not call
native functions directly.

### 2.10 Diagnostics

Responsibilities:

- stage timing;
- memory accounting;
- progress events;
- validation reports;
- warning and error codes;
- run summary.

Diagnostics is cross-cutting but must not become a hidden dependency of the mathematics.

---

## 3. Dependency direction

```text
Console host
    |
    v
Parsing / validation
    |
    v
Model + CalculiX adapters
    |
    v
Modal engine ---> Numerics / native interop
    |
    v
Spectral engine
    |
    v
Result engine
    |
    v
Output writers
```

Rules:

- dependencies point downward;
- the modal and spectral engines do not reference the console;
- the writers do not reference the console;
- native interop is referenced only through an abstraction;
- tests may reference any layer they test, but production code never references tests;
- shared data structures are immutable where practical.

---

## 4. Data flow

```mermaid
flowchart LR
  A[Control deck] --> B[Parse and validate]
  B --> C[Read model and sets]
  B --> D[Read modal results]
  D --> E[Modal basis and stresses]
  C --> F[Influence vectors and DOF map]
  E --> G[Covariance build]
  F --> G
  G --> H[PSDCOM cut]
  H --> I[Covariance factor]
  I --> J[Displacement fields]
  I --> K[Stress fields]
  I --> L[PSD curves on element sets]
  J --> M[FRD writer]
  K --> M
  L --> N[CSV / JSON writer]
  M --> O[Manifest]
  N --> O
```

The modal result is read once into a normalized cache. The covariance is built once per
excitation scenario. The fields and curves are then produced from the same covariance.

---

## 5. Core data concepts

### 5.1 Model data

| Concept | Content |
|---|---|
| Node | Identifier, coordinates, active DOF. |
| Element | Identifier, type, connectivity, section, material. |
| Node set | Name, node identifiers. |
| Element set | Name, element identifiers. |
| Section | Solid, shell, or beam properties. |
| Material | Elastic constants, density, damping. |
| Orientation | Local material or element frame. |
| Constraint | SPC, equation, or MPC. |

### 5.2 Modal data

| Concept | Content |
|---|---|
| Mode | Index, frequency, eigenvalue, damping ratio. |
| Mode shape | Nodal displacement and rotation values. |
| Modal stress | Nodal stress values per mode. |
| Participation | Participation factor per mode and direction. |
| Effective mass | Effective mass per mode and direction. |
| Residual | Residual vector and residual stress per direction or support group. |

### 5.3 Spectral data

| Concept | Content |
|---|---|
| PSD | Name, type, unit, interpolation, frequency/value table. |
| Excitation | PSD reference, direction or support, scale, phase. |
| Correlation | Pair, coherence, phase, frequency dependence. |
| Covariance | Modal covariance and generalized covariance. |
| PSDCOM | Settings, retained modes, retained pairs, report. |

### 5.4 Result data

| Concept | Content |
|---|---|
| Displacement field | 1σ components, optional magnitude. |
| Stress field | 1σ components, optional von Mises. |
| Curve group | Element set, nodes, components, frequency grid. |
| Curve | Frequency, PSD, cumulative RMS. |
| Summary | Counts, metrics, warnings, resources. |

---

## 6. Pipeline stages

| Stage | Input | Output | Failure mode |
|---|---|---|---|
| 1. Parse | Deck text | Typed configuration | Parse error, exit 2 |
| 2. Validate | Configuration | Validated configuration | Semantic error, exit 3 |
| 3. Read model | CalculiX deck | Nodes, elements, sets, DOF | Missing data, exit 2 or 4 |
| 4. Read modal | `.dat`, `.frd`, `.eig` | Modes, frequencies, stresses | Missing data, exit 4 |
| 5. Build basis | Modal data | Participation, effective mass, cache | Numerical error, exit 4 |
| 6. RESVEC | K, M, influence vectors | Residual vectors and stresses | Solver or budget error, exit 4 or 5 |
| 7. Covariance | PSD, modes, residuals | $C$ | Integration or PSD error, exit 4 |
| 8. PSDCOM | $C$, settings | $C_{\mathrm{cut}}$, report | Truncation failure, exit 3 or 4 |
| 9. Factor | $C_{\mathrm{cut}}$ | Cholesky/eigen factor | Numerical error, exit 4 |
| 10. Fields | Factor, modal cache | Displacement and stress fields | Numerical or budget error, exit 4 or 5 |
| 11. Curves | Factor, modal data, element sets | PSD curves | Numerical error, exit 4 |
| 12. Write | Results | FRD, CSV, JSON, manifest | I/O error, exit 7 |

Stages are reported in the console and the run file. The manifest records which stages
completed.

---

## 7. Error handling

### 7.1 Error categories

| Category | Exit code | Example |
|---|---:|---|
| Command line | 1 | Unknown option. |
| Parse | 2 | Malformed keyword. |
| Validation | 3 | Empty element set, non-monotonic PSD. |
| Solver | 4 | Singular covariance, non-finite result. |
| Resource | 5 | RAM budget exceeded, disk full. |
| Native | 6 | PARDISO library missing. |
| Output | 7 | File exists, permission denied. |
| Internal | 8 | Unexpected exception. |
| Cancellation | 130 | User pressed Ctrl+C. |

### 7.2 Diagnostic content

Every error diagnostic must include:

- stable code;
- stage;
- file and line for input errors;
- affected object (set, PSD, mode, node block);
- a short message;
- a suggested action where one exists.

Example shape:

```text
RX-0401: modal stress data missing for mode 187
  file: job.frd
  action: rerun CalculiX with element stress output for the modal step
```

The console prints the code and message. The run file adds the stack trace and the
include stack.

### 7.3 No silent fallback

A fallback is allowed only when:

- it is documented;
- it is logged at `Warning`;
- it is recorded in the summary and manifest;
- it does not change the meaning of a requested output without the user's knowledge.

---

## 8. Test strategy

### 8.1 Test pyramid

| Level | Scope | Speed | Examples |
|---|---|---|---|
| Unit | One formula or parser rule | Fast | Interpolation, von Mises, unit conversion, tokenizer. |
| Component | One engine with fakes | Fast | Covariance build, PSDCOM, residual solve. |
| Integration | Deck to output | Medium | Small CalculiX fixture, FRD writer, CSV writer. |
| End-to-end | Console process | Slow | Arguments, logging, exit codes, cancellation. |
| Performance | Synthetic large data | Very slow | Block scaling, cache, native solver. |

### 8.2 Unit tests

Every formula in `doc/` must have at least one test. Priority areas:

- PSD interpolation and integration;
- transfer functions;
- covariance entries;
- CQC correlation;
- PSDCOM significance and cut metrics;
- effective mass;
- residual-vector orthogonality;
- stress covariance;
- von Mises expectation;
- displacement magnitude;
- unit conversions;
- parser and validator rules;
- writer formatting.

### 8.3 Analytical cases

| Case | What it validates |
|---|---|
| SDOF, white noise | Transfer function, integration, RMS. |
| SDOF, narrow-band | Peak refinement and damping. |
| Two DOF, close modes | CQC and direct covariance cross terms. |
| Two DOF, separated modes | SRSS limit. |
| Rigid-body translation | Zero strain and stress. |
| Uniaxial tension | $\sigma_{\mathrm{vm}} = \lvert\sigma_{xx}\rvert$. |
| Pure shear | $\sigma_{\mathrm{vm}} = \sqrt{3}\lvert\tau_{xy}\rvert$. |
| Hydrostatic stress | $\sigma_{\mathrm{vm}} = 0$. |
| Cantilever first mode | Frequency and tip displacement. |
| Simply supported plate | Frequency and mode shape. |
| Residual static limit | Modal plus residual equals static. |
| Multi-input limits | Uncorrelated and fully correlated sums. |
| Coherence antiphase | Cancellation. |

### 8.4 Golden files

Golden files are small, version-controlled CalculiX results with expected RandoliX
outputs.

Each golden case must include:

- the CalculiX model or a reduced fixture;
- the modal result files;
- the control deck;
- expected CSV/JSON values with tolerances;
- expected FRD structure;
- a short description of the physics.

Golden files are regenerated only with a documented reason and a review of the numeric
diff.

### 8.5 Integration tests

- Parse a deck, read a fixture, build covariance, write fields and curves.
- Test single-input and multi-input.
- Test RESVEC on and off.
- Test stress on and off.
- Test PSD curves on an element set with shared nodes.
- Test FRD round-trip.
- Test missing data and error paths.

### 8.6 End-to-end console tests

- `--help`, `--version`.
- Missing input, unknown option.
- Parse error, validation error.
- Budget error.
- Missing native library.
- Output collision.
- Cancellation.
- Log file creation and flush.
- Console silence of library code.
- Exit codes.

### 8.7 Performance tests

Separate from normal CI. They use synthetic data and a documented machine profile.
They measure:

- block throughput;
- cache effectiveness;
- native solver time and memory;
- parallel scaling;
- output streaming.

They are not pass/fail on wall-clock time in a shared CI runner. They fail on memory
budget violations, non-determinism, or a large regression against a stored baseline.

---

## 9. Validation against Ansys

### 9.1 Reference cases

- Cantilever beam with a flat PSD.
- Simply supported plate with a measured PSD.
- Two close modes to exercise CQC/PSDCOM.
- Multi-axis excitation.
- Residual-vector case with a truncated modal basis.

### 9.2 Comparison quantities

- natural frequencies;
- participation factors;
- effective modal mass;
- 1σ displacement components;
- 1σ stress components;
- von Mises RMS;
- PSDCOM retained modes and terms;
- captured variance;
- residual contribution.

### 9.3 Tolerances

| Quantity | Suggested tolerance |
|---|---|
| Frequency | `1e-6` relative |
| Participation factor | `1e-6` relative |
| Effective mass | `1e-6` relative |
| 1σ displacement | `1e-3` to `1e-2` relative |
| 1σ stress | `1e-3` to `1e-2` relative |
| von Mises RMS | `1e-3` to `1e-2` relative |
| PSDCOM cut fraction | `1e-3` absolute |

Tolerances depend on meshing, stress averaging, and whether the same modes are retained.
Differences must be explained, not hidden by loosening tolerances.

### 9.4 Known differences

- Stress averaging at shared nodes.
- Von Mises definition under random vibration.
- Residual-vector treatment.
- Mode count and PSDCOM defaults.
- Local versus global stress coordinates.
- Shell and beam section-point handling.

The validation report must state which differences are expected and why.

---

## 10. Validation against CalculiX

CalculiX is the source of the modal data, so consistency checks are possible without an
external reference:

- recompute participation factors and compare with `.dat`;
- verify mass normalization;
- verify mode ordering across files;
- compare a recovered static stress field with a CalculiX static run (validation only,
  not a production stress path);
- compare modal displacements and stresses at selected nodes with the `.frd` values;
- verify that the residual static limit reproduces the static response.

These checks are diagnostics, not a second solver.

---

## 11. PrePoMax acceptance

The FRD output is accepted when:

- PrePoMax imports it without warnings;
- node and element counts match the expected source;
- displacement and stress fields are visible with the correct labels;
- von Mises is present only when requested;
- values at check nodes match the JSON summary;
- the step label identifies the random-vibration result;
- the file can be opened together with the original mesh without identifier conflicts.

---

## 12. Coverage and CI

### 12.1 Coverage targets

| Project | Line coverage | Branch coverage |
|---|---:|---:|
| Solver library | ≥ 90% | ≥ 90% |
| Console application | ≥ 80% | ≥ 80% |

Native interop glue and generated code may be excluded, but the logic around them must
be tested.

### 12.2 CI gates

- restore, build, test on Windows and Linux;
- warnings as errors;
- coverage threshold;
- parser and writer golden tests;
- documentation link check;
- no direct console writes from solver code;
- no example deck for an unimplemented feature;
- formatting and analyzer checks.

### 12.3 Test data

- small fixtures are committed;
- large fixtures are generated or downloaded by a script;
- fixtures include a version marker and a checksum;
- no proprietary model data is committed without permission.

---

## 13. Acceptance criteria

### 13.1 Functional

- A valid control deck runs to completion.
- Displacement and stress fields are written only when requested.
- PSD curves are written for element-set nodes.
- RESVEC works for displacement and stress when data are available.
- PSDCOM reports modes and terms cut, effective mass, and captured variance.
- Multi-input excitation works with coherence and phase.
- Missing data produce a clear error, not a silent zero.

### 13.2 Numerical

- Analytical cases pass within tolerance.
- Ansys comparison passes within the documented tolerance.
- Covariance is Hermitian positive semidefinite.
- PSD curve integrals match covariance diagonals.
- Von Mises is statistically consistent.
- Residual static limit is satisfied.

### 13.3 Performance

- The run respects the RAM budget.
- Block size adapts to the budget.
- Large models stream without loading all modal data.
- Thread count is respected and not oversubscribed.
- The solver reports peak memory and per-stage timing.

### 13.4 User experience

- Console output is clean and informative.
- The run file is complete and flushed.
- Errors have stable codes and actionable messages.
- The summary states what was cut, what was approximated, and what was skipped.
- Output files are self-describing and atomic.

### 13.5 Documentation

- Every formula has symbols and units.
- Every keyword is documented.
- Every output field is documented.
- Every warning and error code has a meaning.
- No example deck is published before the feature exists.

---

## 14. Roadmap

| Phase | Content | Exit criterion |
|---|---|---|
| 0 | Documentation, `AGENTS.md`, repository hygiene. | Docs reviewed and accepted. |
| 1 | CLI, control-deck parser, validation, logging, exit codes. | `--validate` and `--dry-run` work. |
| 2 | Model reader, modal readers, binary cache, modal basis. | Modes and sets are read and validated. |
| 3 | Single-input covariance, PSDCOM, 1σ displacement, PSD curves. | SDOF and cantilever validation pass. |
| 4 | Stress fields from modal stress, von Mises, FRD/CSV/JSON. | PrePoMax import passes. |
| 5 | Multispectral and multi-support excitation. | Correlation limits pass. |
| 6 | RESVEC displacement and stress. | Static limit and orthogonality pass. |
| 7 | Scale and performance: blocking, cache, out-of-core, native tuning. | Budget and scaling targets pass. |
| 8 | Full validation, documentation, release. | Acceptance criteria met. |

The phases are ordered by dependency, not by perceived difficulty. Phase 6 can be
prepared in parallel with phase 4 because it depends on the matrix reader, not on the
stress writer.

---

## 15. Risks and mitigations

| Risk | Mitigation |
|---|---|
| `.eig` binary layout changes between CalculiX versions. | Version fixtures, header validation, fallback to `.dat`/`.frd`/matrix storage. |
| Modal stress output is missing. | Fail early with the exact CalculiX setting; allow displacement-only runs. |
| Large FRD files exceed I/O or disk capacity. | Node-major binary cache, streaming, subset requests, cache reuse. |
| RESVEC factorization exceeds RAM. | Out-of-core DSS/MUMPS, budget check, residual cache, clear failure. |
| Stress results at shared nodes differ from expectations. | Document the duplicate-resolution policy; validate against CalculiX and PrePoMax. |
| Von Mises definition is misunderstood. | Document the covariance formula; do not offer a misleading naive label. |
| Coherence input is not positive semidefinite. | Validate eigenvalues; fail or repair with a warning. |
| Native library deployment fails. | Managed fallback for tests, precise exit code and installation notes. |
| Scope creep into a full FE preprocessor. | Keep the control-deck boundary explicit; reject unsupported model keywords. |
| Performance claims are not reproducible. | Benchmark suite, machine profiles, stored baselines. |
| Units are mixed. | SI internally, explicit unit declarations, conversion tests. |

---

## 16. References

1. `doc/01` through `doc/11` of this documentation set.
2. CalculiX CrunchiX User's Manual.
3. Ansys Mechanical APDL Command Reference and Structural Analysis Guide.
4. PrePoMax documentation.
5. Intel oneMKL Developer Reference.
6. MUMPS User's Guide.
7. xUnit and coverlet documentation.
8. .NET runtime and `Microsoft.Extensions.Logging` documentation.
