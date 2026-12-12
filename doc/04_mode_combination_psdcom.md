# 04 — Mode Combination and PSDCOM

This document defines how RandoliX turns a set of modal responses and a PSD
excitation into a covariance matrix, how it combines modes, and how it reports the
effect of truncation.

The covariance path is the primary path for full-field results. The frequency path is
used for PSD curves at selected nodes and for verification. Both paths use the same
modal basis and the same PSD data.

---

## 1. Modal covariance matrix

### 1.1 Dynamic modal coordinates

For a single base input in direction $k$, the modal coordinate of mode $i$ in the
frequency domain is

$$
q_i(\omega) =
-\Gamma_i^k H_i(\omega)\ a_{g,k}(\omega).
$$

For multiple inputs $k = 1,\ldots,n_{\mathrm{in}}$,

$$
q_i(\omega) =
-\sum_{k=1}^{n_{\mathrm{in}}}
\Gamma_i^k H_i(\omega)\ a_{g,k}(\omega).
$$

The negative sign comes from $F_{0,k} = -M r_k$. It cancels in auto-spectra but matters for
cross-spectra and for residual cross terms.

### 1.2 Generalized coordinate vector

Collect the dynamic modal coordinates and the residual static coordinates:

$$
\mathbf z(\omega) =
\begin{bmatrix}
q_1(\omega) & \cdots & q_{n_m}(\omega) &
s_1(\omega) & \cdots & s_{n_{\mathrm{res}}}(\omega)
\end{bmatrix}^T,
$$

where $s_k(\omega) = a_{g,k}(\omega)$ is the base acceleration of input $k$. The residual
displacement basis is $\psi_k$, so the physical displacement is

$$
\mathbf v(\mathbf x,\omega) =
\sum_{i=1}^{n_m}
\boldsymbol\phi_i(\mathbf x)q_i(\omega)
+
\sum_{k=1}^{n_{\mathrm{res}}}
\boldsymbol\psi_k(\mathbf x)s_k(\omega).
$$

The residual stress basis is used in the same way.

### 1.3 Covariance of the generalized coordinates

Let $S_{kl}(\omega)$ be the cross-spectral density between inputs $k$ and $l$. Then

$$
C_{q_i q_j} =
\sum_{k=1}^{n_{\mathrm{in}}}
\sum_{l=1}^{n_{\mathrm{in}}}
\Gamma_i^k\Gamma_j^l
\int_0^\infty
H_i(\omega)H_j^{\ast}(\omega)S_{kl}(\omega)\ d\omega,
$$

$$
C_{q_i s_l} =
-\sum_{k=1}^{n_{\mathrm{in}}}
\Gamma_i^k
\int_0^\infty
H_i(\omega)S_{kl}(\omega)\ d\omega,
$$

$$
C_{s_k s_l} =
\int_0^\infty
S_{kl}(\omega)\ d\omega.
$$

The full generalized covariance matrix is

$$
\mathbf C_z =
\begin{bmatrix}
\mathbf C_{qq} & \mathbf C_{qs} \\
\mathbf C_{sq} & \mathbf C_{ss}
\end{bmatrix}.
$$

It is Hermitian positive semidefinite if the input cross-spectral matrix is Hermitian
positive semidefinite.

For a single input and no residual vector, the usual modal covariance is

$$
C_{ij} =
\Gamma_i\Gamma_j
\int_0^\infty
H_i(\omega)H_j^{\ast}(\omega)S_a(\omega)\ d\omega.
$$

### 1.4 Response covariance

Let $A$ be the matrix whose columns are the response basis vectors at a point or node:
mode shapes for displacement, modal stresses for stress, and residual vectors for the
static correction. Then

$$
\mathbf C_y =
\mathbf A\ \mathbf C_z\ \mathbf A^H.
$$

For displacement at a node, $A$ is $3 \times (n_m + n_{\mathrm{res}})$ and $C_y$ is $3 \times 3$. For stress,
$A$ is $6 \times (n_m + n_{\mathrm{res}})$ and $C_y$ is $6 \times 6$.

The 1σ component values are the square roots of the diagonal entries. See document 06
for the stress-specific formulas.

### 1.5 Real-valued computation

For real mode shapes and real stress bases, and a real one-sided PSD, the covariance
matrix is real symmetric after integrating both positive and negative frequencies
correctly. The complex transfer functions still produce real auto-covariances and real
cross-covariances because the one-sided integral includes the conjugate symmetry.

In implementation, it is usually simplest to integrate the complex Hermitian matrix and
take the real part at the end, checking that the imaginary part is negligible.

---

## 2. Direct integration

The direct method evaluates the integrals in Section 1.3 numerically for every
retained mode pair.

For $n_m = 300$, there are

$$
\frac{n_m(n_m+1)}{2} = 45\ 150
$$

unique Hermitian pairs. Each pair requires an integral over frequency. With adaptive
quadrature and peak refinement, the cost is manageable, but it is not negligible.

The direct method is the reference implementation. It is used to validate faster
approximations and to produce the covariance matrix when the input spectrum is
arbitrary.

### 2.1 Integration strategy

- Build a frequency grid that contains all PSD breakpoints and resonance regions.
- Integrate each mode pair with adaptive quadrature.
- Use closed-form or CQC approximations only as a cross-check.
- Preserve Hermitian symmetry: compute the upper triangle and mirror with conjugation.
- Report the integration error estimate and the number of function evaluations.

### 2.2 Cost

The cost is approximately

$$
O\left(n_m^2\ n_q\right),
$$

where $n_q$ is the number of quadrature points per pair. For 300 modes and 100 points per
pair, that is about 4.5 million integrand evaluations. Each evaluation is cheap
compared with the full-field block multiplication.

---

## 3. CQC, SRSS, and ABS

### 3.1 CQC correlation

For proportional damping and a smooth input spectrum, the complete quadratic
combination uses the correlation coefficient

$$
\rho_{ij} =
\frac{
8\sqrt{\zeta_i\zeta_j}
\left(\zeta_i+r\zeta_j\right)r^{3/2}
}{
\left(1-r^2\right)^2
+
4\zeta_i\zeta_j r\left(1+r^2\right)
+
4\left(\zeta_i^2+\zeta_j^2\right)r^2
},
\qquad
r=\frac{\omega_j}{\omega_i}.
$$

The CQC variance is

$$
\sigma^2 =
\sum_{i=1}^{n_m}
\sum_{j=1}^{n_m}
a_i a_j \rho_{ij}\sigma_i\sigma_j,
$$

where $a_i$ is the response influence coefficient of mode $i$ and $\sigma_i$ is the modal
response standard deviation.

For $r = 1$, $\rho_{ii} = 1$. For well-separated modes, $\rho_{ij} \to 0$.

### 3.2 SRSS

The square-root-of-sum-of-squares combination assumes uncorrelated modal responses:

$$
\rho_{ij} = \delta_{ij},
\qquad
\sigma^2 = \sum_{i=1}^{n_m} a_i^2\sigma_i^2.
$$

SRSS is exact only when the modal responses are uncorrelated. For well-separated modes it
is a useful verification option; for closely spaced modes it can underpredict the
response because the correlation is not zero.

### 3.3 ABS

The absolute-sum combination assumes full correlation:

$$
\rho_{ij} = 1,
\qquad
\sigma = \sum_{i=1}^{n_m} |a_i|\sigma_i.
$$

ABS is an upper bound and is not a statistical result. It is provided for comparison
and for conservative screening, not as the default.

### 3.4 Relationship to PSDCOM

PSDCOM is not a different correlation formula. It computes the covariance terms from
the actual PSD and then truncates terms whose significance is below a threshold.
CQC, SRSS, and ABS are approximations to the correlation structure. RandoliX uses the
direct PSD covariance for PSDCOM and reserves CQC/SRSS/ABS for explicit user requests or
verification.

---

## 4. PSDCOM

### 4.1 Purpose

PSDCOM controls how many modes and covariance terms are combined. It is the mechanism
that makes large modal bases practical without silently discarding important
contributions.

The RandoliX implementation follows the Ansys semantics for the three user-facing
controls:

| Control | Meaning |
|---|---|
| `SIGNIF` | Keep only covariance terms whose significance exceeds the threshold. |
| `COMODE` | Combine only the first $N$ sequential modes. |
| `ForceType` | Choose static or total modal forces for the combination. |

### 4.2 Significance

The significance of term $(i,j)$ is

$$
s_{ij} =
\frac{\left|C_{ij}\right|}
{\max_{k,l}\left|C_{kl}\right|}.
$$

A term is retained if

$$
s_{ij} \ge \mathrm{SIGNIF}.
$$

The default is `SIGNIF = 1e-4`, matching the common Ansys default. A value of zero
retains every nonzero term.

Because $C$ is Hermitian, the threshold is applied to the pair, not independently to
$(i,j)$ and $(j,i)$. Diagonal terms have $s_{ii} = 1$ and are retained unless they are
exactly zero.

### 4.3 Mode limit

`COMODE = N` retains only the first $N$ modes in ascending frequency order. It is a
second-level control after the modal solution has produced $n_m$ modes.

The effective mode set is

$$
\mathcal M_{\mathrm{eff}} =
\lbrace1,\ldots,\min(N,n_m)\rbrace.
$$

If `COMODE` is omitted or set to all, the full mode set is used.

### 4.4 Order of operations

The documented order is:

1. Start with the retained modal basis from the modal result.
2. Apply `COMODE` to limit the sequential mode set.
3. Apply `SIGNIF` to the covariance terms within that set.
4. Always retain diagonal terms of the remaining modes.
5. Apply the residual-static terms separately, controlled by the RESVEC request.

This order is deterministic and is reported in the run summary.

### 4.5 ForceType

The Ansys definitions are:

| `ForceType` | Meaning |
|---|---|
| `STATIC` | Combine the modal static forces, i.e. stiffness multiplied by mode shape. These are the stress-causing forces. |
| `TOTAL` | Combine the modal static plus inertial forces, i.e. stiffness and mass forces seen by the supports. |

`STATIC` is the default and is the appropriate choice for displacement and stress
fields. `TOTAL` is relevant when the requested quantity is defined in terms of the
total force seen by the supports, such as certain reaction quantities. It requires an
inertial force basis that is not part of the Path A modal stress output. Therefore:

- `ForceType=STATIC` is fully supported for Path A fields.
- `ForceType=TOTAL` is accepted only for output quantities for which the inertial
  basis is available. Otherwise the run must fail with a clear message rather than
  silently producing a static-only result under a TOTAL label.

### 4.6 Residual terms

The residual-static basis is not a mode. It is retained when RESVEC is enabled and the
required data are available. `SIGNIF` and `COMODE` do not remove it, because removing
it would defeat the purpose of RESVEC. The report lists residual terms separately.

If the user wants a run without residual correction, RESVEC is disabled explicitly; the
solver does not infer that from a PSDCOM threshold.

---

## 5. Cut and truncation analysis

### 5.1 What must be reported

A PSDCOM run must answer four questions:

1. How many modes were available, retained, and removed?
2. How many covariance terms were available, retained, and removed?
3. How much response variance is captured by the retained terms?
4. Which requested output is most affected by the removed terms?

### 5.2 Counts

For $n$ retained modes, the number of Hermitian pairs is

$$
N_{\mathrm{pairs}} = \frac{n(n+1)}{2}.
$$

For a dense matrix, the number of stored complex entries is $n^{2}$; for a Hermitian
matrix, $n(n+1)/2$ unique entries.

Report:

| Metric | Definition |
|---|---|
| Modes available | $n_m$ from the modal result. |
| Modes after `COMODE` | $\min(\mathrm{COMODE}, n_m)$. |
| Modes with any retained term | Count of modes that appear in at least one retained pair. |
| Pairs available | $n(n+1)/2$ before significance. |
| Pairs retained | Count after significance. |
| Pairs removed | Difference. |
| Retained fraction | `pairs_retained / pairs_available`. |

### 5.3 Variance capture

For a response vector $a$ (one node and one component), the variance is

$$
\sigma_a^2 = \mathbf a^T\mathbf C\ \mathbf a.
$$

The captured variance fraction is

$$
\kappa(a) =
\frac{\mathbf a^T\mathbf C_{\mathrm{cut}}\ \mathbf a}
{\mathbf a^T\mathbf C_{\mathrm{full}}\ \mathbf a}.
$$

Because $\kappa$ depends on the response, the report must not claim a single global
percentage without qualification.

Recommended reporting:

- exact $\kappa$ for every requested output component, if the output is computed anyway;
- the minimum, mean, and maximum $\kappa$ over the requested outputs;
- the node, component, and set where the minimum occurs;
- a global bound based on the largest eigenvalue of the discarded matrix.

The discarded matrix is

$$
\Delta\mathbf C = \mathbf C_{\mathrm{full}} - \mathbf C_{\mathrm{cut}}.
$$

For any response vector $a$,

$$
0 \le \mathbf a^T\Delta\mathbf C\ \mathbf a
\le
\lambda_{\max}(\Delta\mathbf C)\ \lVert\mathbf a\rVert^2.
$$

This bound is conservative but cheap and independent of the output field.

### 5.4 Exact per-output contribution

If the full-field result is computed in blocks, the cut contribution can be obtained in
the same pass by evaluating both $C_{\mathrm{full}}$ and $C_{\mathrm{cut}}$, or by evaluating the difference
matrix. The additional cost is one extra covariance multiplication per component.

For a requested field, report:

- $\kappa_{\min}$, $\kappa_{\mathrm{mean}}$, $\kappa_{\max}$;
- worst node and component;
- absolute RMS difference at the worst location;
- whether the difference exceeds a user-defined tolerance.

### 5.5 Warnings and failure thresholds

The solver warns when:

- the effective mass fraction in any excitation direction is below a configured
  threshold, for example 90% or 95%;
- the captured variance for any requested output is below a configured threshold;
- `SIGNIF` removes more than a configured fraction of pairs;
- `COMODE` removes modes that carry more than a configured fraction of effective mass;
- the residual contribution is larger than a configured fraction of the total.

The run may be configured to fail instead of warn. Defaults must be documented and
logged.

### 5.6 Example report shape

The following is a schema, not a runnable deck:

| Field | Example value |
|---|---|
| Modes available / retained / removed | `300 / 287 / 13` |
| Covariance pairs available / retained / removed | `45 150 / 41 234 / 3 916` |
| Retained pair fraction | `91.3%` |
| Captured variance, minimum over requested outputs | `99.87%` |
| Worst output location | node `10432`, component `SZZ` |
| Effective mass, X / Y / Z | `92.1% / 91.8% / 90.4%` |
| Residual variance contribution | `2.1%` |
| Largest removed term, relative | `3.2e-5` |
| Warnings | `Z effective mass below 95%` |

The actual formatting belongs to the console and JSON output; the values and their
definitions are normative here.

---

## 6. Covariance factorization and block processing

### 6.1 Cholesky factorization

For a Hermitian positive-definite covariance matrix,

$$
\mathbf C = \mathbf L\mathbf L^H,
$$

where $L$ is lower triangular. For real symmetric data, $L$ is real.

If $C$ is positive semidefinite but singular, use an eigendecomposition with a
documented eigenvalue floor, or add a small diagonal jitter and report it.

### 6.2 Block response

Let $A_b$ be the $n_b \times n_z$ matrix of basis vectors for a block of $n_b$ output
points, where $n_z = n_m + n_{\mathrm{res}}$ is the number of generalized coordinates. Then

$$
\mathbf Y_b = \mathbf A_b\mathbf L,
\qquad
\mathbf C_{y,b} = \mathbf Y_b\mathbf Y_b^H.
$$

For a scalar component, the variance at point $p$ is the squared row norm:

$$
\sigma_p^2 = \sum_{r=1}^{n_z} \left|Y_{b,pr}\right|^2.
$$

For multiple components at the same point, compute the full small covariance matrix.

### 6.3 Cost

The block multiplication costs approximately

$$
2\ n_b\ n_z^2
$$

floating-point operations. For $n_b = 4096$, $n_z = 300$, that is about 737 million
operations per block. This is a dense BLAS operation and is well suited to multithreaded
execution.

The total cost over $N$ output points is

$$
O\left(N\ n_z^2\right).
$$

For 1 million points and 300 generalized coordinates, that is about 180 billion
operations for one scalar component. For six stress components, the basis has six
columns per point; the cost is correspondingly larger, but still far below a
frequency-by-frequency full-field evaluation.

### 6.4 Memory per block

For $n_b = 4096$, $n_z = 300$, double precision:

$$
4096 \times 300 \times 8 = 9.83\ \mathrm{MB}
$$

for the input block, and the same order for the transformed block. A 3-component
displacement block needs three such matrices, about 30 MB. A 6-component stress block
needs six, about 60 MB. These are manageable and can be sized from the RAM budget.

### 6.5 Rank truncation

If the covariance matrix has a rapidly decaying spectrum, it can be approximated by its
first $r$ eigenpairs:

$$
\mathbf C \approx \mathbf V_r\boldsymbol\Lambda_r\mathbf V_r^H.
$$

Then

$$
\mathbf Y_b = \mathbf A_b\mathbf V_r\boldsymbol\Lambda_r^{1/2},
$$

and the cost drops to $O(N n_z r)$. The retained variance is

$$
\frac{\sum_{k=1}^{r}\lambda_k}{\sum_{k=1}^{n_z}\lambda_k}.
$$

Rank truncation is an optional acceleration. It must be reported with the same rigor as
PSDCOM truncation. It is not enabled by default.

---

## 7. Covariance eigen-analysis

The eigendecomposition

$$
\mathbf C = \mathbf V\boldsymbol\Lambda\mathbf V^H
$$

has several uses:

- detect a singular or nearly singular covariance;
- identify dominant mode combinations;
- compute the exact variance contribution of each covariance eigenpair;
- produce a low-rank approximation;
- diagnose a badly conditioned PSDCOM result.

For a response vector $a$, the contribution of eigenpair $k$ is

$$
\left|\mathbf a^H\mathbf v_k\right|^2\lambda_k.
$$

This decomposition explains why a small number of covariance eigenvalues can dominate a
response even when many modes are present.

The eigen-analysis is diagnostic. It does not replace the PSD integration or the
frequency-domain response curve.

---

## 8. PSD response from the covariance

The covariance matrix contains the integrated variance, not the frequency distribution.
It cannot reconstruct the response PSD by itself.

For a selected node and component, the response PSD is computed from the transfer
vector as described in document 03:

$$
S_{yy}(f) =
\mathbf T_y(f)\ 
\mathbf S_a(f)\ 
\mathbf T_y^H(f).
$$

The covariance and the PSD curve must agree:

$$
\int_0^\infty S_{yy}(f)\ df
\approx
\mathbf a^T\mathbf C\ \mathbf a.
$$

This identity is a required validation check for every PSD curve request. The tolerance
depends on the integration error and must be reported.

---

## 9. Example sizes

For a 300-mode model:

| Quantity | Size |
|---|---:|
| Full covariance matrix | 300 × 300 = 90 000 complex entries |
| Unique Hermitian entries | 45 150 |
| Cholesky factor | 300 × 300 = 90 000 entries |
| Eigen-decomposition workspace | A few 300 × 300 matrices |
| Block of 4096 points × 300 coordinates | 9.83 MB per matrix |

For a 1000-mode model:

| Quantity | Size |
|---|---:|
| Full covariance matrix | 1 000 000 entries |
| Unique Hermitian entries | 500 500 |
| Cholesky factor | 1 000 000 entries |
| Block of 4096 points × 1000 coordinates | 32.8 MB per matrix |

The covariance work remains small compared with the modal field data. The block
multiplication, not the covariance factorization, dominates the full-field cost.

---

## 10. Validation ideas

1. **Single mode.** With one mode and no residual, the covariance must equal the
   single-mode variance from document 03.
2. **Two close modes.** Compare the direct covariance with the CQC approximation for a
   white spectrum; the agreement must be good for light damping.
3. **Two separated modes.** Compare with SRSS; the cross term must be small.
4. **Full correlation.** With $\rho = 1$, the result must approach the ABS combination for
   equal modal signs.
5. **Significance monotonicity.** Increasing `SIGNIF` must not increase the retained
   pair count or the captured variance.
6. **COMODE monotonicity.** Increasing `COMODE` must not decrease the captured
   variance for a positive semidefinite covariance.
7. **Hermitian symmetry.** $C_{ij} = C_{ji}^{\ast}$ within tolerance.
8. **Positive semidefiniteness.** All eigenvalues of $C$ must be non-negative within
   tolerance.
9. **Trace identity.** The trace of $C$ must equal the sum of modal variances.
10. **Cut bound.** The exact discarded variance must not exceed the eigenvalue bound.
11. **PSD consistency.** The integral of the response PSD must match the covariance
    diagonal within the reported integration tolerance.
12. **Residual cross terms.** With a residual basis, the static limit must reproduce the
    full static response.

---

## 11. References

1. Ansys Mechanical APDL Command Reference, `PSDCOM`.
2. Ansys Mechanical APDL Structural Analysis Guide, random vibration analysis.
3. Der Kiureghian, "A response spectrum method for random vibration analysis of MDF
   systems", 1981.
4. Wilson, Blake, and Kiureghian, "A replacement for the SRSS method in seismic
   analysis", 1981.
5. Golub and Van Loan, *Matrix Computations*, Cholesky and eigenvalue decomposition.
6. Intel oneMKL Developer Reference, BLAS and LAPACK dense routines.
