# 03 — Mode Combination and PSDCOM

This document defines how RandoliX turns a set of modal responses and a PSD excitation
into a covariance matrix, how it combines modes, how it applies PSDCOM truncation, and
how it reports the effect of truncation.

The covariance path is the primary path for full-field results. The frequency path is
used for PSD curves at selected nodes and for verification. Both paths use the same
modal basis and the same PSD data.

---

## 1. Generalized coordinates and modal covariance

### 1.1 Dynamic modal coordinates

The base excitation is one direction $k$. The modal coordinate of mode $i$ in the
frequency domain is

$$
q_i(\omega) =
-\Gamma_i^k H_i(\omega)\ a_{g,k}(\omega).
$$

The negative sign comes from $\mathbf F_{0,k} = -\mathbf M\mathbf r_k$. It cancels in
the auto-spectrum of a single mode but matters for the residual cross terms.

### 1.2 Generalized coordinate vector

Collect the dynamic modal coordinates and, when residual correction is enabled, the
single residual static coordinate:

$$
\mathbf z(\omega) =
\begin{bmatrix}
q_1(\omega) & \cdots & q_{n_m}(\omega) & s(\omega)
\end{bmatrix}^T,
$$

where $s(\omega) = a_{g,k}(\omega)$ is the base acceleration of the excitation
direction $k$. The residual displacement basis is $\boldsymbol\psi_k$, so the physical
displacement is

$$
\mathbf v(\mathbf x,\omega) =
\sum_{i=1}^{n_m}
\boldsymbol\phi_i(\mathbf x)q_i(\omega)
+
\boldsymbol\psi_k(\mathbf x)s(\omega).
$$

The residual stress basis is used in the same way.

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf z(\omega)$ | Generalized coordinate vector | mixed | $n_z\times 1$ |
| $s(\omega)$ | Residual static coordinate, equal to $a_{g,k}$ | `[A]` | scalar |
| $n_{\mathrm{res}}$ | Number of residual static coordinates | – | scalar |
| $n_z$ | $n_m+n_{\mathrm{res}}$ | – | scalar |

The number of residual static coordinates $n_{\mathrm{res}}$ is one when residual
correction is enabled and zero otherwise.

### 1.3 Covariance of the generalized coordinates

The input is one excitation with the physical one-sided PSD
$S_a^{\mathrm{phys}}$. Let $S_a^{\mathrm{phys}}(\omega) = S_a^{\mathrm{phys}}(f)/(2\pi)$.
The direction is fixed for the run, so the superscript $k$ is dropped from the
participation factors below. The entries are

$$
C_{q_i q_j} =
\Gamma_i\Gamma_j
\int_0^\infty
\mathrm{Re}\left[
H_i(\omega)H_j^{\ast}(\omega)S_a^{\mathrm{phys}}(\omega)
\right]\ d\omega,
$$

$$
C_{q_i s} =
-\Gamma_i
\int_0^\infty
\mathrm{Re}\left[
H_i(\omega)S_a^{\mathrm{phys}}(\omega)
\right]\ d\omega,
$$

$$
C_{ss} =
\int_0^\infty
S_a^{\mathrm{phys}}(\omega)\ d\omega.
$$

The full generalized covariance matrix is

$$
\mathbf C_z =
\begin{bmatrix}
\mathbf C_{qq} & \mathbf C_{qs} \\
\mathbf C_{sq} & C_{ss}
\end{bmatrix}.
$$

The blocks have different meanings and different units:

| Block | Pairs | Physical meaning | Unit | Dimension |
|---|---|---|---|---|
| $\mathbf C_{qq}$ | mode to mode | dynamic response; the diagonal is the variance of one modal coordinate | `[M][L]²` | $n_m\times n_m$ |
| $\mathbf C_{qs}$, $\mathbf C_{sq}$ | mode to residual | common motion of the dynamic response and the quasi-static residual part, driven by the same base acceleration | `√[M]·[L]·[A]` | $n_m\times 1$, $1\times n_m$ |
| $C_{ss}$ | residual to residual | variance of the base acceleration, equal to the area under the input PSD | `[A]²` | $1\times 1$ |

Without residual correction $C_{qs}$, $C_{sq}$, and $C_{ss}$ are absent and
$\mathbf C_z = \mathbf C_{qq}$.

For real mode shapes, real stress bases, and a real physical process, $\mathbf C_z$ is
real and symmetric. The transfer product is complex, but the covariance of two real
coordinates is real. The real part is taken before integrating, because on the one-sided
axis the imaginary part of $H_iH_j^{\ast}$ does not vanish by symmetry. Equivalently,
the calculation is carried out in $f$:

$$
C_{q_i q_j} =
\Gamma_i\Gamma_j
\int_0^\infty
\mathrm{Re}\left[
H_i(2\pi f)H_j^{\ast}(2\pi f)S_a^{\mathrm{phys}}(f)
\right]\ df.
$$

$\mathbf C_z$ is positive semidefinite because it is the covariance matrix of the
generalized coordinate vector $\mathbf z$.

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $S_a^{\mathrm{phys}}(f)$ | Physical one-sided input PSD, $S_a^{\mathrm{phys}} = g^2S_a$ | `[A]²/[f]` | scalar |

### 1.4 Response covariance

Let $\mathbf A$ be the matrix whose columns are the response basis vectors at a point
or node: mode shapes for displacement, modal stresses for stress, and residual vectors
for the static correction. Then

$$
\mathbf C_y =
\mathbf A\ \mathbf C_z\ \mathbf A^T.
$$

For displacement at a node, $\mathbf A$ is $3 \times (n_m + n_{\mathrm{res}})$ and
$\mathbf C_y$ is $3 \times 3$. For stress, $\mathbf A$ is
$6 \times (n_m + n_{\mathrm{res}})$ and $\mathbf C_y$ is $6 \times 6$. In general
$\mathbf A$ is $n_y\times n_z$ and $\mathbf C_y$ is $n_y\times n_y$, where $n_y$ is the
number of response components at the point ($n_y = 3$ for displacement and
$n_y = 6$ for stress).

The 1σ component values are the square roots of the diagonal entries. See document 04
for the stress-specific formulas and for the RMS von Mises and magnitude quantities.

---

## 2. Direct integration

The direct method evaluates the integrals in Section 1.3 numerically for every
retained mode pair. It is the reference implementation. It is used to verify faster
approximations and to produce the covariance matrix when the input spectrum is
arbitrary.

For $n_m = 300$, there are

$$
\frac{n_m(n_m+1)}{2} = 45\ 150
$$

unique symmetric pairs. Each pair requires an integral over frequency. With adaptive
quadrature and peak refinement, the cost is manageable, but it is not negligible.

### 2.1 Integration strategy

- Build a frequency grid that contains all PSD breakpoints and resonance regions.
- Integrate each mode pair with adaptive quadrature.
- Do not replace the direct integration by a closed-form approximation unless the user
  selects a comparison method (Section 3).
- Compute the upper triangle and mirror it.
- Report the integration error estimate and the number of function evaluations.

### 2.2 Cost

The cost is approximately

$$
O\left(n_m^2\ n_q\right),
$$

where $n_q$ is the number of quadrature points per pair. For 300 modes and 100 points
per pair, that is about 4.5 million integrand evaluations. Each evaluation is cheap
compared with the full-field block multiplication.

---

## 3. CQC, SRSS, and ABS

These methods are an alternative combination path. They are selected explicitly, they
are not the default, and they produce the same output quantities as the direct covariance
path: component covariances, 1σ values, the RMS magnitude, and the RMS von Mises.

### 3.1 CQC correlation

For proportional damping and a smooth input spectrum, the complete quadratic
combination uses the correlation coefficient

$$
\rho^{\mathrm{CQC}}_{ij} =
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
b_i b_j \rho^{\mathrm{CQC}}_{ij}\sigma_i\sigma_j,
$$

where $b_i$ is the basis value of mode $i$ for the requested response and $\sigma_i$ is
the standard deviation of the modal coordinate.

| Symbol | Meaning | Unit |
|---|---|---|
| $\rho^{\mathrm{CQC}}_{ij}$ | CQC correlation coefficient between modes $i$ and $j$ | – |
| $r$ | Frequency ratio, $r = \omega_j/\omega_i$ | – |
| $\zeta_i,\zeta_j$ | Damping ratios of modes $i$ and $j$ | – |
| $b_i$ | Basis value of mode $i$ for the requested response | `[y]/(√[M]·[L])` |
| $\sigma_i$ | Standard deviation of the modal coordinate $q_i$, $\sigma_i=\sqrt{C_{q_iq_i}}$ | `√[M]·[L]` |
| $\sigma^2$ | Combined response variance | `[y]²` |

For $i = j$, $\rho^{\mathrm{CQC}}_{ii} = 1$. For well-separated modes,
$\rho^{\mathrm{CQC}}_{ij} \to 0$.

### 3.2 SRSS

The square-root-of-sum-of-squares combination assumes uncorrelated modal responses:

$$
\rho^{\mathrm{SRSS}}_{ij} = \delta_{ij},
\qquad
\sigma^2 = \sum_{i=1}^{n_m} b_i^2\sigma_i^2.
$$

| Symbol | Meaning | Unit |
|---|---|---|
| $\rho^{\mathrm{SRSS}}_{ij}$ | SRSS correlation coefficient | – |
| $\delta_{ij}$ | Kronecker delta | – |
| $\sigma^2$ | Combined response variance | `[y]²` |

SRSS is exact only when the modal responses are uncorrelated. For well-separated modes
it is a useful alternative; for closely spaced modes it can underpredict the response
because the correlation is not zero.

### 3.3 ABS

The ABS method assumes full correlation:

$$
\rho^{\mathrm{ABS}}_{ij} = 1,
\qquad
\sigma^2 = \left(\sum_{i=1}^{n_m}b_i\sigma_i\right)^2.
$$

| Symbol | Meaning | Unit |
|---|---|---|
| $\rho^{\mathrm{ABS}}_{ij}$ | ABS correlation coefficient, equal to one | – |
| $\sigma^2$ | Combined response variance | `[y]²` |

Full correlation is a model: every modal contribution reaches its extreme at the same
instant with the sign of its mode. The signed sum is what the covariance formulas return
for $\rho^{\mathrm{ABS}}_{ij}=1$.

The classical absolute sum ignores those signs and adds the magnitudes:

$$
\sigma_{\mathrm{abs}} = \sum_{i=1}^{n_m}\lvert b_i\rvert\sigma_i.
$$

| Symbol | Meaning | Unit |
|---|---|---|
| $\sigma_{\mathrm{abs}}$ | Absolute sum of the modal contributions | `[y]` |

It is a conservative screening value, it is not a statistical result, and it is reported
separately in the run summary. It is not the diagonal of the ABS covariance.

### 3.4 Fields from a comparison method

A comparison method does not integrate the mode pairs, so it does not form the full
covariance matrix. It forms the component covariance at one point directly, using the
coefficient of the selected method from Sections 3.1 to 3.3:

$$
C^{\rho}_{uv}(p) =
\sum_{i=1}^{n_m}\sum_{j=1}^{n_m}
b_{u,i}(p) b_{v,j}(p) \rho_{ij} \sigma_i \sigma_j.
$$

| Symbol | Meaning | Unit |
|---|---|---|
| $C^{\rho}_{uv}(p)$ | Component covariance at point $p$ under the selected method | `[y]²` |
| $b_{u,i}(p)$ | Basis value of mode $i$ for component $u$ at point $p$ | `[y]/(√[M]·[L])` |
| $\sigma_i$ | Standard deviation of the modal coordinate $q_i$ | `√[M]·[L]` |
| $u,v$ | Two components at the same point | – |

Here $\rho_{ij}$ is $\rho^{\mathrm{CQC}}_{ij}$, $\rho^{\mathrm{SRSS}}_{ij}$, or
$\rho^{\mathrm{ABS}}_{ij}$, depending on the selected method.

The correlation coefficient $\rho_{ij}$ is a correlation matrix, so it is positive
semidefinite and $C^{\rho}_{uv}(p)$ is one too: it is the Gram matrix of the vectors with
entries $b_{u,i}(p)\sigma_i$ under that correlation. It replaces $\mathbf C_u$ and
$\mathbf C_\sigma$ whenever a comparison method is selected. The 1σ values, the RMS
magnitude, and the RMS von Mises are then obtained from it with the formulas of document
04, so the output is the same as for the direct covariance path.

The comparison methods use the retained mode set and the modal coordinates only. They are
not combined with residual vectors, because the residual static coordinate has no damping
and no correlation coefficient. A run that requests both is rejected.

### 3.5 Relationship to PSDCOM

PSDCOM is not a different correlation formula. It computes the covariance terms from
the actual PSD and then truncates terms whose significance is below a threshold. CQC,
SRSS, and ABS replace the covariance terms by analytic correlation coefficients. RandoliX
uses the direct PSD covariance for PSDCOM and reserves CQC/SRSS/ABS for explicit user
requests; the two routes produce the same output format.

---

## 4. PSDCOM

### 4.1 Purpose

PSDCOM controls how many modes and covariance terms are combined. It is the mechanism
that makes large modal bases practical without silently discarding important
contributions.

RandoliX follows the Ansys PSDCOM semantics for three controls. Ansys calls them
`SIGNIF`, `COMODE`, and `ForceType`; this document uses the descriptive names below.
Document 06 states what the control deck must be able to express; the concrete
parameter names are fixed when the parser exists.

| Ansys name | Concept |
|---|---|
| `SIGNIF` | Keep only covariance terms whose significance exceeds the threshold. |
| `COMODE` | Keep only the first $N$ significant sequential modes. |
| `ForceType` | Choose static or total modal forces for the combination. |

### 4.2 Significance

The significance of term $(i,j)$ is

$$
s_{ij} =
\frac{\left|C_{ij}\right|}
{\max_{k,l}\left|C_{kl}\right|}.
$$

Here $C_{ij}$ is the modal covariance entry $C_{q_iq_j}$ from Section 1.3 and the
maximum runs over all retained mode pairs. The significance is dimensionless and lies
in $[0,1]$.

A term is retained if

$$
s_{ij} \ge s_{\mathrm{thr}}.
$$

Here $s_{\mathrm{thr}}$ is the significance threshold. The default is
$s_{\mathrm{thr}} = 10^{-4}$, matching the Ansys default. A threshold of zero retains
every nonzero term.

Because $\mathbf C$ is real symmetric, the threshold is applied to the pair, not
independently to $(i,j)$ and $(j,i)$. Diagonal terms have $s_{ii} = 1$ and are
retained unless they are exactly zero.

### 4.3 Mode limit

The mode limit $N$ retains only the first $N$ significant modes in ascending frequency
order. It is a second-level control after the modal solution has produced $n_m$ modes.

Let $n_{\mathrm{sig}}$ be the number of modes that remain after the significance
test. The effective mode set is

$$
\mathcal M_{\mathrm{eff}} =
\lbrace1,\ldots,\min(N,n_{\mathrm{sig}})\rbrace.
$$

The documented order is:

1. Start with the retained modal basis from the modal result.
2. Apply the significance threshold to identify significant covariance pairs and
   significant modes.
3. Apply the mode limit to keep the first $N$ significant modes.
4. Always retain diagonal terms of the remaining modes.
5. Apply the residual-static terms separately, controlled by the RESVEC request.

This order matches the Ansys description that the mode limit operates only on the
significant modes. It is deterministic and is reported in the run summary.

### 4.4 Force type

The Ansys definitions are:

| Ansys `ForceType` | Meaning |
|---|---|
| `STATIC` | Combine the modal static forces, i.e. stiffness multiplied by mode shape. These are the stress-causing forces. |
| `TOTAL` | Combine the modal static plus inertial forces, i.e. stiffness and mass forces seen by the supports. |

`STATIC` is the default and is the appropriate choice for displacement and stress
fields. `TOTAL` is relevant when the requested quantity is defined in terms of the
total force seen by the supports, such as certain reaction quantities. It requires an
inertial force basis that is not part of the Path A modal stress output. Therefore:

- The static force type is fully supported for Path A fields.
- The total force type is accepted only for output quantities for which the inertial
  basis is available. Otherwise the run fails with a clear message rather than
  silently producing a static-only result under a total-force label.

### 4.5 Residual terms

The residual-static basis is not a mode. It is retained when RESVEC is enabled and the
required data are available. The significance threshold and the mode limit do not
remove it, because removing it would defeat the purpose of RESVEC. The report lists
residual terms separately.

If the user wants a run without residual correction, RESVEC is disabled explicitly;
the solver does not infer that from a PSDCOM threshold.

---

## 5. Cut and truncation analysis

### 5.1 What is reported

A PSDCOM run answers four questions:

1. How many modes were available, retained, and removed?
2. How many covariance terms were available, retained, and removed?
3. How much response variance is captured by the retained terms?
4. Which requested output is most affected by the removed terms?

### 5.2 Counts

For $n$ significant modes, the number of symmetric pairs is

$$
N_{\mathrm{pairs}} = \frac{n(n+1)}{2}.
$$

Report:

| Metric | Definition |
|---|---|
| Modes available | $n_m$ from the modal result. |
| Modes after the significance threshold | Count of modes that appear in at least one retained pair. |
| Modes after the mode limit | $\min(N, n_{\mathrm{sig}})$. |
| Pairs available | $n_{\mathrm{sig}}(n_{\mathrm{sig}}+1)/2$ before the threshold. |
| Pairs retained | Count after the significance threshold and the mode limit. |
| Pairs removed | Difference. |
| Retained fraction | `pairs_retained / pairs_available`. |

### 5.3 Variance capture

For a response vector $\mathbf a$ (one node and one component), the variance is

$$
\sigma_a^2 = \mathbf a^T\mathbf C\ \mathbf a.
$$

Here $\mathbf C$ is the generalized covariance matrix $\mathbf C_z$ of Section 1.3,
$\mathbf a$ is the $n_z\times 1$ response basis vector of the selected node and
component, and the truncated matrix $\mathbf C_{\mathrm{cut}}$ keeps only the retained
mode pairs.

The captured variance fraction is

$$
\kappa(\mathbf a) =
\frac{\mathbf a^T\mathbf C_{\mathrm{cut}}\ \mathbf a}
{\mathbf a^T\mathbf C_{\mathrm{full}}\ \mathbf a}.
$$

Because $\kappa$ depends on the response, the report must not claim a single global
percentage without qualification. Recommended reporting:

- exact $\kappa$ for every requested output component, if the output is computed
  anyway;
- the minimum, mean, and maximum $\kappa$ over the requested outputs;
- the node, component, and set where the minimum occurs;
- the smallest eigenvalue of $\mathbf C_{\mathrm{cut}}$.

The discarded matrix is

$$
\Delta\mathbf C = \mathbf C_{\mathrm{full}} - \mathbf C_{\mathrm{cut}}.
$$

If $\Delta\mathbf C$ is positive semidefinite, then for any response vector
$\mathbf a$,

$$
0 \le \mathbf a^T\Delta\mathbf C\ \mathbf a
\le
\lambda_{\max}(\Delta\mathbf C)\ \lVert\mathbf a\rVert^2.
$$

This bound is conservative but cheap and independent of the output field. It is only
valid when $\Delta\mathbf C$ is positive semidefinite; the truncation policy in
Section 6.2 states how a violation is handled.

### 5.4 Exact per-output contribution

If the full-field result is computed in blocks, the cut contribution can be obtained in
the same pass by evaluating both $\mathbf C_{\mathrm{full}}$ and
$\mathbf C_{\mathrm{cut}}$, or by evaluating the difference matrix. The additional cost
is one extra covariance multiplication per component.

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
- the significance threshold removes more than a configured fraction of pairs;
- the mode limit removes modes that carry more than a configured fraction of effective
  mass;
- the residual contribution is larger than a configured fraction of the total.

The warnings use documented default thresholds. Configurable failure thresholds are
reserved for a later version.

---

## 6. Covariance factorization and block processing

### 6.1 Factorization

For a real symmetric positive-definite covariance matrix,

$$
\mathbf C = \mathbf L\mathbf L^T,
$$

where $\mathbf L$ is lower triangular.

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf C$ | Generalized covariance matrix | `[z]²` | $n_z\times n_z$ |
| $\mathbf L$ | Lower-triangular Cholesky factor of $\mathbf C$ | `[z]` | $n_z\times n_z$ |

If $\mathbf C$ is positive semidefinite but singular, use an eigendecomposition with a
documented eigenvalue floor, or add a small diagonal jitter and report it. Both the
floor and the jitter are dimensionless relative to the largest diagonal entry of
$\mathbf C$. Do not add an undocumented jitter.

### 6.2 Truncation and positive semidefiniteness

Thresholding individual off-diagonal terms does not preserve positive
semidefiniteness in general. The matrix

$$
\mathbf C_{\mathrm{cut}}
$$

can therefore be indefinite even when $\mathbf C_{\mathrm{full}}$ is positive
semidefinite. The solver must not call Cholesky on $\mathbf C_{\mathrm{cut}}$ without a
check. Two supported strategies are:

1. **Default: factor the full covariance.** Compute fields with the factor of
   $\mathbf C_{\mathrm{full}}$ and use $\mathbf C_{\mathrm{cut}}$ only for the cut
   report and the captured-variance fraction. This preserves the physical result and
   keeps the factor positive semidefinite.
2. **Optional: factor the truncated covariance.** Eigendecompose
   $\mathbf C_{\mathrm{cut}}$, clip negative eigenvalues below a documented relative
   tolerance to zero, and report the clipped eigenvalues and their effect. This is only
   allowed when the user explicitly requests the truncated factor.

In both cases the report states which strategy was used, the smallest eigenvalue of
$\mathbf C_{\mathrm{cut}}$, and whether the truncation changed the result.

### 6.3 Block response

Let $\mathbf A_b$ be the $n_b \times n_z$ matrix of basis vectors for a block of $n_b$
output points, where $n_z = n_m + n_{\mathrm{res}}$ is the number of generalized
coordinates. Then

$$
\mathbf Y_b = \mathbf A_b\mathbf L,
\qquad
\mathbf C_{y,b} = \mathbf Y_b\mathbf Y_b^T.
$$

For a scalar component, the variance at point $p$ is the squared row norm:

$$
\sigma_p^2 = \sum_{r=1}^{n_z} Y_{b,pr}^2.
$$

For multiple components at the same point, compute the full small covariance matrix.

### 6.4 Cost

The block multiplication costs approximately

$$
2\ n_b\ n_z^2
$$

floating-point operations. For $n_b = 4096$, $n_z = 300$, that is about 737 million
operations per block. This is a dense BLAS operation.

The total cost over $N$ output points is

$$
O\left(N\ n_z^2\right).
$$

For 1 million points and 300 generalized coordinates, that is about 180 billion
operations for one scalar component. For six stress components, the basis has six
columns per point; the cost is correspondingly larger, but still far below a
frequency-by-frequency full-field evaluation.

### 6.5 Memory per block

For $n_b = 4096$, $n_z = 300$, double precision:

$$
4096 \times 300 \times 8 = 9.83\ \mathrm{MB}
$$

for the input block, and the same order for the transformed block. A 3-component
displacement block needs three such matrices, about 30 MB. A 6-component stress block
needs six, about 60 MB. These are manageable for a block-based implementation.

### 6.6 Rank truncation

If the covariance matrix has a rapidly decaying spectrum, it can be approximated by its
first $r$ eigenpairs:

$$
\mathbf C \approx \mathbf V_r\boldsymbol\Lambda_r\mathbf V_r^T.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $r$ | Number of retained covariance eigenpairs | – | scalar |
| $\mathbf V_r$ | Matrix of the first $r$ eigenvectors of $\mathbf C$ | – | $n_z\times r$ |
| $\boldsymbol\Lambda_r$ | Diagonal matrix of the first $r$ eigenvalues | `[C]` | $r\times r$ |
| $\lambda_k$ | Eigenvalue of covariance eigenpair $k$ | `[C]` | scalar |

Then

$$
\mathbf Y_b = \mathbf A_b\mathbf V_r\boldsymbol\Lambda_r^{1/2},
$$

and the cost drops to $O(N n_z r)$. The retained variance is

$$
\frac{\sum_{k=1}^{r}\lambda_k}{\sum_{k=1}^{n_z}\lambda_k}.
$$

Rank truncation is an optional acceleration. It is reported with the same rigor as
PSDCOM truncation. It is not enabled by default and is not exposed by the version 1.0
control deck.

---

## 7. Covariance eigen-analysis

The eigendecomposition

$$
\mathbf C = \mathbf V\boldsymbol\Lambda\mathbf V^T
$$

has several uses. Here $\mathbf V$ is the $n_z\times n_z$ matrix of orthonormal
eigenvectors and $\boldsymbol\Lambda$ is the $n_z\times n_z$ diagonal matrix of
eigenvalues. The uses are:

- detect a singular or nearly singular covariance;
- identify dominant mode combinations;
- compute the exact variance contribution of each covariance eigenpair;
- produce a low-rank approximation;
- diagnose a badly conditioned PSDCOM result.

For a response vector $\mathbf a$, the contribution of eigenpair $k$ is

$$
\left(\mathbf a^T\mathbf v_k\right)^2\lambda_k.
$$

Here $\mathbf v_k$ is the eigenvector of eigenpair $k$ and $\mathbf a$ is the response
basis vector of the selected component.

This decomposition explains why a small number of covariance eigenvalues can dominate a
response even when many modes are present.

The eigen-analysis is diagnostic. It does not replace the PSD integration or the
frequency-domain response curve.

---

## 8. PSD response from the covariance

The covariance matrix contains the integrated variance, not the frequency distribution.
It cannot reconstruct the response PSD by itself.

For a selected node and component, the response PSD is computed from the input transfer
as described in document 02:

$$
S_{yy}(f) =
\left|T_y(2\pi f)\right|^2
S_a^{\mathrm{phys}}(f).
$$

The covariance and the PSD curve must agree:

$$
\int_0^\infty S_{yy}(f)\ df
\approx
\mathbf a^T\mathbf C\ \mathbf a,
$$

provided that the same residual treatment is used in both paths. The default is to
include the residual in the displacement and stress covariance and to omit it from
velocity and acceleration curves, as stated in document 02. The solver reports the
deviation from this identity together with the integration error, so that a curve
request cannot silently disagree with the covariance result.

---

## 9. References

1. Ansys Mechanical APDL Command Reference, `PSDCOM`.
2. Ansys Mechanical APDL Structural Analysis Guide, random vibration analysis.
3. Der Kiureghian, "A response spectrum method for random vibration analysis of MDF
   systems", 1981.
4. Wilson, Blake, and Kiureghian, "A replacement for the SRSS method in seismic
   analysis", 1981.
5. Golub and Van Loan, *Matrix Computations*, Cholesky and eigenvalue decomposition.
