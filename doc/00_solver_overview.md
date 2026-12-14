# 00 — Solver Overview: From Inputs to Results

This document is the short, readable map of the whole calculation. It answers four
questions:

- What does the user have to supply?
- What does the solver do with it, step by step?
- Which formulas are evaluated, and in which unit?
- What comes out at the end?

It is a summary. The normative definitions, derivations, and full validity conditions
live in documents 01 to 06. If this summary and a detail document disagree, the detail
document wins. The formulas below are taken from those documents without modification;
this document introduces no new mathematics. It describes the calculation that the
documentation defines and makes no statement about which parts are already implemented.

---

## 1. What the solver does

RandoliX is a modal random-vibration solver. The expensive finite-element eigen solution
has already been done by CalculiX. RandoliX reuses it.

The input is a structure with known modes and a random base excitation described by a
power spectral density (PSD). The output is the statistically expected response: how
large the displacements and stresses fluctuate, and how the response is distributed over
frequency.

The solver never runs CalculiX, never modifies the model, and never recovers element
stresses itself. Modal displacements and modal stresses are read from the CalculiX result
files and combined.

The central promise is:

- a component result is a **1σ value**, the standard deviation of a zero-mean Gaussian
  quantity;
- a derived non-negative result (displacement magnitude, von Mises stress) is an **RMS**
  value and is labelled as such;
- the von Mises RMS is computed from the full stress covariance, not from the 1σ
  components;
- only requested outputs are computed and written.

### 1.1 How to read the formulas

Every formula is followed by a symbol table. The table gives the meaning of every
symbol, its unit, and its matrix dimension. Only formulas that the solver evaluates are
shown. Quantities imported from CalculiX — natural frequencies, mode shapes, modal
stresses, participation factors, and effective modal masses — are defined as inputs in
Section 3 and are not derived here. Units are written with the generic symbols
of `doc/README.md`:

| Symbol | Meaning |
|---|---|
| `[L]` | length unit |
| `[M]` | mass unit |
| `[T]` | time unit |
| `[F]` | force unit, `[M][L][T]⁻²` |
| `[S]` | stress unit, `[M][L]⁻¹[T]⁻²` |
| `[A]` | acceleration unit, `[L][T]⁻²` |
| `[f]` | frequency unit, `[T]⁻¹` |

The solver works in one consistent model unit system and does not convert to SI. A
formula is only valid when every quantity in it comes from the same system. Mixing two
systems is an input error.

The only physical constant is standard gravity $g$. It depends on the model length and
time units:

| Length unit | Time unit | $g$ in `[A]` |
|---|---|---|
| `m` | `s` | 9.80665 |
| `mm` | `s` | 9806.65 |
| `in` | `s` | 386.0886 |

A model in millimetres therefore uses $g = 9806.65$, not $9.80665$.

---

## 2. The calculation in one paragraph

The solver reads the modes and the excitation. It turns each mode into a transfer
function that says how strongly the mode answers a unit base acceleration at frequency
$f$. The random input is a PSD, so the response of every mode pair is an integral of the
transfer product weighted by the input spectrum. Those integrals form a covariance
matrix of the modal coordinates. The covariance is then mapped to physical points with
the mode shapes (displacements) or with the modal stresses (stresses). The diagonal of
the resulting small covariance matrix gives the 1σ components, and its trace gives the
RMS magnitude and the RMS von Mises stress. For selected nodes the same transfer
functions are evaluated frequency by frequency to write PSD curves.

Instead of integrating every mode pair, the user may select CQC, SRSS, or ABS. The
covariance entries are then replaced by analytic correlation coefficients and only the
modal variances are integrated. The fields have the same format and the same meaning.

In one line:

```text
control deck + CalculiX files
    -> modes, participation factors, damping
    -> transfer functions
    -> modal covariance: frequency integration, or CQC / SRSS / ABS
    -> component covariance at nodes and stress points
    -> 1-sigma fields, RMS values, PSD curves
    -> files, curves, summary, manifest
```

---

## 3. Inputs

The user supplies one control deck and a set of CalculiX files. The control deck
references the files; it does not replace the CalculiX model deck.

| Input | Content | Needed for |
|---|---|---|
| Control deck | Units, damping, PSD tables, excitation directions, correlation, mode selection, residual settings, combination settings, output requests. | Every run. |
| CalculiX model deck | Nodes, elements, node sets, element sets, supports, equations, orientations. Read-only. | Set resolution, output scope, residual correction, local-to-global stress transform. |
| `.dat` | Eigenfrequencies, participation factors, effective modal masses. | Participation data. |
| `.frd` | Modal displacements and modal stresses. | All fields and all curves. |
| `.eig` | Eigenvalues, eigenvectors, stiffness and mass matrices. | Residual correction (primary source). |
| `.sti` + `.mas` + `.dof` | Stored stiffness and mass matrices with the DOF map. | Residual correction (alternative source). |
| Static `.frd` | Static stress field for a unit base acceleration in one axis. | Stress residual correction. |

A displacement-only run can work with the control deck, the model deck, `.dat`, and
`.frd`. A stress run additionally needs modal stress blocks in the `.frd`. Residual
correction additionally needs the matrices and the DOF map. Residual stress correction
additionally needs the static stress fields.

### 3.1 What the user must decide

The control deck must express, at minimum:

- the model unit system;
- the modal damping, either as one ratio, a per-mode table, or Rayleigh coefficients;
- the PSD tables and the excitation directions at the common base;
- which correlation exists between the excitations;
- the frequency band and the integration tolerance;
- which modes are retained;
- the combination method: the exact PSD covariance (default), CQC, SRSS, or ABS;
- whether residual correction is used;
- which displacement components, stress components, and curves are written.

Every one of these choices changes a result. The solver never guesses a
result-affecting value. A missing damping definition is an error, not a default.

### 3.2 Modal data read from CalculiX

The solver treats the following quantities as input. It reads them and checks them
against the assumptions below; it does not recompute them when they are present.
Document 01 defines the quantities and document 06 defines the file layout.

| Quantity | Symbol | Source | Assumption checked by the solver |
|---|---|---|---|
| Natural frequency | $f_i$ | `.dat`, `.frd` | Strictly positive, ascending, identical order in every file. |
| Mode shape | $\boldsymbol\phi_i$ | `.frd`, `.eig` | Mass-normalized, global displacements. |
| Modal stress | $\boldsymbol\sigma_i$ | `.frd` | Six global components, one value per node and mode. |
| Participation factor | $\Gamma_i^k$ | `.dat` | Present for every retained mode and every rigid-body direction. |
| Effective modal mass | $m_{\mathrm{eff},i}^k$ | `.dat` | Consistent with the participation data and the retained modes. |
| Total effective mass | $m_{\mathrm{tot}}^k$ | `.dat` | Positive. |

The primary source of the participation data is the `.dat` file. If a required value is
missing, the run either uses the fallback defined in document 06 or stops with a
diagnostic. The solver never guesses a value and never interpolates modal data.

---

## 4. End-to-end flow

```mermaid
flowchart TD
    A["Control deck<br/>units, damping, PSD, output requests"] --> V
    B["CalculiX model deck<br/>nodes, elements, sets, supports, orientations"] --> V
    C["dat file<br/>frequencies, participation factors, effective mass"] --> V
    D["frd file<br/>modal displacements and modal stresses"] --> V
    E["eig file or sti mas dof files<br/>K, M, DOF map"] --> V
    F["static frd file<br/>static stress fields per axis"] --> V
    V["Step 1: validate and read<br/>diagnostics name file and line"] -->|invalid| X["Stop"]
    V --> S2["Step 2: modal input<br/>f_i, phi_i, sigma_i"]
    S2 --> S3["Step 3: participation input<br/>Gamma, effective mass, retained fraction"]
    S3 --> S4["Step 4: damping<br/>zeta_i"]
    A -->|PSD tables| S5["Step 5: input PSD<br/>S_kl of f"]
    S4 --> S6["Step 6: transfer functions<br/>H_i of omega"]
    S5 --> S7
    S6 --> S7["Step 7: modal covariance<br/>C_z by numerical integration"]
    S2 --> S8
    S3 --> S8
    E --> S8
    F --> S8
    S8["Step 8 optional: residual vectors<br/>psi_k and sigma_res,k"]
    S7 --> M{"combination method<br/>selected in the control deck"}
    M -->|exact covariance, default| S10["Step 10: factorisation<br/>C_z = L L^T"]
    M -->|exact covariance| S9["Step 9 optional: PSDCOM<br/>significance, mode limit, cut report"]
    M -->|CQC / SRSS / ABS| S9B["Step 9.1 optional: correlation coefficients<br/>rho_ij replaces C_ij"]
    S9 -.->|truncated factorisation,<br/>optional| S10
    S9 --> S14
    S2 --> S9
    S10 --> S11["Step 11: displacement covariance<br/>C_u at each node"]
    S10 --> S12["Step 12: stress covariance<br/>C_sigma at each point"]
    S9B -->|rho-weighted entries| S11
    S9B -->|rho-weighted entries| S12
    S2 --> S11
    S2 --> S12
    S2 --> S13
    S8 --> S11
    S8 --> S12
    S8 --> S13
    S5 --> S13["Step 13: PSD curves<br/>S_yy of f and cumulative RMS"]
    S6 --> S13
    S11 --> R1["1-sigma displacements and RMS magnitude"]
    S12 --> R2["1-sigma stresses and RMS von Mises"]
    R1 --> S14["Step 14: outputs<br/>FRD fields, CSV or JSON curves, summary, manifest"]
    R2 --> S14
    S13 --> S14
```

The graph has one modal basis and three routes through it.

- The **exact route** (Steps 7 and 10 to 12) integrates the input spectrum into
  $\mathbf C_z$ and maps that matrix to the requested points. It is the default.
- The **comparison route** (Step 9.1) replaces the off-diagonal covariance entries by an
  analytic correlation coefficient and assembles the same component covariances at the
  same points. It is selected explicitly with CQC, SRSS, or ABS.
- The **frequency route** (Step 13) evaluates the transfer functions directly and writes
  the PSD curves. It is available with either combination method.

Both combination routes end in the same two result nodes, so they produce the same output
quantities: 1σ components, the RMS magnitude, and the RMS von Mises. The user selects the
method per run. A comparison method needs only the modal variances, so the solver does not
build the full covariance matrix in that case.

Step 9 (PSDCOM) belongs to the exact route. It reports the truncation and, only if
requested, supplies a truncated matrix to Step 10; the default is to factor the full
matrix. The comparison route uses the retained mode set of Step 3 and does not use the
PSDCOM cut. The comparison route covers the modal coordinates only, so it cannot be
combined with residual correction.

---

## 5. Step-by-step calculation

### 5.1 Step 1 — Read and validate

The solver reads the control deck first, then the CalculiX files it references. Every
value that can change a result is validated before large buffers are allocated.

The checks include:

- the declared units form one consistent system;
- PSD frequencies are strictly increasing and non-negative;
- PSD values are finite and non-negative;
- coherence values lie in $[0,1]$ and the coherence matrix is positive semidefinite;
- damping is positive and below critical for every retained mode;
- mode shapes are mass-normalized and their generalized mass is positive;
- modal stress fields exist if stress output is requested;
- static stress fields exist if stress residual correction is requested;
- the mode ordering is identical in `.dat`, `.eig`, and `.frd`;
- output sets are non-empty and the requested components are supported.

On failure the run stops with a diagnostic that names the file and the line. There is no
silent fallback. In particular, a missing mode in the stress data is a fatal error, not
a zero or an interpolation.

### 5.2 Step 2 — Modal input

The solver does not solve the eigenproblem. It reads the modal data produced by
CalculiX: for every retained mode $i$ the natural frequency $f_i$, the mass-normalized
mode shape $\boldsymbol\phi_i$, and — when stress output is requested — the modal stress
vector $\boldsymbol\sigma_i$. Participation factors and effective modal masses come from
the `.dat` file. Section 3.2 lists these inputs.

The modal data are used as delivered. The one frequency conversion is needed because the
transfer functions and the covariance integral are written in angular frequency, so the
solver evaluates

$$
\omega_i = 2\pi f_i.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $f_i$ | Undamped natural frequency read from CalculiX | `1/[T]` | scalar |
| $\omega_i$ | Undamped circular natural frequency used by the solver | `1/[T]` | scalar |

**Valid when.** $f_i$ is positive. A zero or negative frequency is a fatal input error.

The mode shapes are mass-normalized as delivered by CalculiX. The solver verifies the
normalization when the mass matrix is available:

$$
\boldsymbol\phi_i^T\mathbf M\boldsymbol\phi_i = 1.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\boldsymbol\phi_i$ | Mass-normalized mode shape of mode $i$ | `1/√[M]` | $n_{dof}\times 1$ |
| $\mathbf M$ | Constrained global mass matrix | `[M]` | $n_{dof}\times n_{dof}$ |
| $n_{dof}$ | Number of active degrees of freedom | – | scalar |

**Valid when.** $i$ is a retained mode. A generalized mass that is not positive is a
fatal input error.

The normalization matters because it fixes the unit of the participation factor and
therefore the unit of the modal coordinate. The solver does not rescale CalculiX modes;
it verifies them, and a deviation beyond tolerance is reported.

The modal stress vector is input as well. It has six global components,

$$
\boldsymbol\sigma_i =
\begin{bmatrix}
\sigma_{i,xx} & \sigma_{i,yy} & \sigma_{i,zz} &
\tau_{i,xy} & \tau_{i,yz} & \tau_{i,zx}
\end{bmatrix}^T.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\boldsymbol\sigma_i$ | Modal stress vector of mode $i$ | `[S]` | $6\times 1$ |

**Valid when.** Global components are used. The solver never reconstructs the stress from
the displacement; it reads the field CalculiX wrote.

### 5.3 Step 3 — Participation data

A base excitation is a rigid-body motion of the supports. For each rigid-body direction
$k$ the `.dat` file supplies the participation factor $\Gamma_i^k$ of every retained
mode. These values are input; the solver does not recompute them when the `.dat` data are
present. Section 3.2 lists the assumptions.

For an arbitrary unit direction $\mathbf n = (n_x,n_y,n_z)$, the solver combines the
axis values linearly:

$$
\Gamma_i^n = n_x\Gamma_i^x + n_y\Gamma_i^y + n_z\Gamma_i^z.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf n$ | Unit direction vector | – | $3\times 1$ |
| $n_x,n_y,n_z$ | Direction cosines of $\mathbf n$ | – | scalar |
| $\Gamma_i^x,\Gamma_i^y,\Gamma_i^z$ | Participation factors of mode $i$ for the three translation axes | `√[M]` | scalar |
| $\Gamma_i^n$ | Participation factor of mode $i$ for direction $\mathbf n$ | `√[M]` for translation, `√[M]·[L]` for rotation | scalar |

**Valid when.** All supports move together. Multi-support excitation with independent
support groups is outside the scope.

The `.dat` file also supplies the effective modal mass of every retained mode and the
total effective mass for each axis. The retained effective mass fraction is the part of
the total inertia that the retained modes represent:

$$
\eta^k = \frac{\sum_{i=1}^{n_m}m_{\mathrm{eff},i}^k}{m_{\mathrm{tot}}^k},
\qquad
\eta_{\mathrm{miss}}^k = 1-\eta^k.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $m_{\mathrm{eff},i}^k$ | Effective modal mass of mode $i$ in direction $k$, read from `.dat` | `[M]` | scalar |
| $m_{\mathrm{tot}}^k$ | Total effective mass in direction $k$, read from `.dat` | `[M]` | scalar |
| $\eta^k$ | Retained effective mass fraction in direction $k$ | – | scalar |
| $\eta_{\mathrm{miss}}^k$ | Missing mass fraction in direction $k$ | – | scalar |
| $n_m$ | Number of retained modes | – | scalar |

**Valid when.** All retained modes are counted and $m_{\mathrm{tot}}^k > 0$. A low
$\eta^k$ means that the retained modes do not represent the rigid-body inertia well; the
summary reports it as a warning sign for modal truncation.

The influence vector $\mathbf r_k$ is the unit rigid-body field of direction $k$. The
solver assembles it from the DOF map. It enters the residual correction in Step 8 and the
rigid-body ground term of the absolute acceleration in Step 11. It is not an output, and
it is not combined for arbitrary directions; the axis residuals are combined instead.

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf r_k$ | Unit rigid-body influence vector of direction $k$ | – for translation, `[L]` for rotation | $n_{dof}\times 1$ |

**Valid when.** The DOF map and the constraints match the modal analysis.

### 5.4 Step 4 — Damping

Damping is the only dissipative quantity and must be given explicitly. The simplest form
is one constant modal ratio for all modes. A per-mode table is also allowed.

For Rayleigh damping the modal damping ratio is

$$
\zeta_i = \frac{\alpha}{2\omega_i} + \frac{\beta\omega_i}{2}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\zeta_i$ | Modal damping ratio of mode $i$ | – | scalar |
| $\omega_i$ | Circular natural frequency of mode $i$ | `1/[T]` | scalar |
| $\alpha$ | Mass-proportional Rayleigh coefficient | `1/[T]` | scalar |
| $\beta$ | Stiffness-proportional Rayleigh coefficient | `[T]` | scalar |

**Valid when.** Proportional damping is assumed and $0 < \zeta_i < 1$ for every retained
mode; a mode outside this range is a fatal input error.

If two target frequencies and two target ratios are given instead, the coefficients
follow from the $2\times 2$ system

$$
\begin{bmatrix}
1/(2\omega_1) & \omega_1/2 \\
1/(2\omega_2) & \omega_2/2
\end{bmatrix}
\begin{bmatrix}
\alpha \\
\beta
\end{bmatrix} =
\begin{bmatrix}
\zeta_1 \\
\zeta_2
\end{bmatrix}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\omega_1,\omega_2$ | Two chosen circular frequencies | `1/[T]` | scalar |
| $\zeta_1,\zeta_2$ | Target damping ratios at those frequencies | – | scalar |

**Valid when.** $\omega_1 \ne \omega_2$, so the coefficient matrix is non-singular.

Non-proportional damping produces complex modes and a non-diagonal modal damping matrix.
That is outside the current scope. The solver fails clearly instead of dropping
off-diagonal terms.

### 5.5 Step 5 — Input PSD and cross-spectra

The input is a one-sided acceleration PSD in `g²/Hz`. The solver converts it once to a
physical acceleration PSD:

$$
S_a^{\mathrm{phys}}(f) = g^2S_a^{g}(f).
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $S_a^{g}(f)$ | Input acceleration PSD in multiples of standard gravity | `g²/[f]` | scalar |
| $S_a^{\mathrm{phys}}(f)$ | Physical acceleration PSD | `[A]²/[f]` | scalar |
| $g$ | Standard gravity in model units | `[A]` | scalar |

**Valid when.** `g` and the model length and time units belong to the same system. For a
model in millimetres the factor is $(9806.65)^2$.

The RMS of the base acceleration is the square root of the area under the input PSD:

$$
a_{\mathrm{rms}} = \sqrt{\int_0^\infty S_a(f)\ df}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $a_{\mathrm{rms}}$ | RMS value of the base acceleration | `g` | scalar |

**Valid when.** The process is zero-mean and stationary. This is the RMS of the input,
not of the structural response.

A PSD table is given by points $(f_1,S_1),\ldots,(f_n,S_n)$. Between two points the
solver interpolates. Linear interpolation is

$$
S(f) = S_i + \frac{S_{i+1}-S_i}{f_{i+1}-f_i}(f-f_i),
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $S_i$ | PSD value at table point $i$ | `g²/[f]` | scalar |
| $f_i$ | Frequency of table point $i$ | `1/[T]` | scalar |

**Valid when.** $f_i \le f \le f_{i+1}$ and the table is strictly increasing.

The default log-log interpolation is

$$
S(f) = S_i\left(\frac{f}{f_i}\right)^{p},
\qquad
p = \frac{\ln(S_{i+1}/S_i)}{\ln(f_{i+1}/f_i)}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $p$ | Local log-log slope of the spectrum | – | scalar |

**Valid when.** $S_i > 0$ and $S_{i+1} > 0$. A zero value is rejected when log-log
interpolation is requested.

Outside the table the PSD is zero by default. Extrapolation is never implicit.

Several excitations at the same base are described by their auto-spectra and
cross-spectra. The cross-spectrum between input $k$ and input $l$ is

$$
S_{kl}(f) = \gamma_{kl}(f)\sqrt{S_{kk}(f)S_{ll}(f)}\ e^{i\varphi_{kl}(f)}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $S_{kk},S_{ll}$ | One-sided auto-spectra of inputs $k$ and $l$ | `g²/[f]` | scalar |
| $S_{kl}$ | Cross-spectral density between inputs $k$ and $l$ | `g²/[f]` | scalar |
| $\gamma_{kl}$ | Coherence, $0 \le \gamma_{kl} \le 1$ | – | scalar |
| $\varphi_{kl}$ | Phase of input $l$ relative to input $k$ | – | angle |

**Valid when.** The cross-spectral matrix is Hermitian, $S_{lk}=S_{kl}^{\ast}$, and
positive semidefinite at every frequency. A violation is a fatal input error unless an
explicit, reported repair mode is enabled.

The three limiting cases explain the physics:

- **uncorrelated**, $\gamma_{kl}=0$: response variances add;
- **fully correlated, zero phase**, $\gamma_{kl}=1$ and $\varphi_{kl}=0$: amplitudes add
  coherently;
- **fully correlated, phase $\pi$**: the inputs act in antiphase and can cancel.

### 5.6 Step 6 — Transfer functions

The transfer function of mode $i$ answers: how large is the modal coordinate per unit
base acceleration at circular frequency $\omega$?

$$
H_i(\omega) = \frac{1}{\omega_i^2-\omega^2+2i\zeta_i\omega_i\omega}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $H_i(\omega)$ | Complex frequency-response function of mode $i$ | `[T]²` | scalar |
| $\omega$ | Excitation circular frequency | `1/[T]` | scalar |
| $i$ | Imaginary unit, $i^2=-1$ | – | scalar |

**Valid when.** The mode is mass-normalized and proportional damping is assumed.

The squared magnitude is the quantity that enters every auto-spectrum:

$$
\left|H_i(\omega)\right|^2 =
\frac{1}{\left(\omega_i^2-\omega^2\right)^2+\left(2\zeta_i\omega_i\omega\right)^2}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\lvert H_i(\omega)\rvert^2$ | Squared magnitude of the modal transfer | `[T]⁴` | scalar |

**Valid when.** Same as above; this is the real, non-negative factor used for variances.

Small damping produces a tall, narrow resonance peak. This is why the frequency
integration needs refinement: for $\zeta=0.01$ the peak is 50 times higher than the
static value, and its half-power bandwidth is only about $2\zeta f_i$.

The minus sign of the inertial load is already contained in the covariance formulas of
Step 7. It cancels in auto-spectra but matters for cross-spectra and residual cross
terms.

The static residual basis has unit transfer, because it is multiplied directly by the
base acceleration:

$$
H_{\psi,k}(\omega) = 1.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $H_{\psi,k}(\omega)$ | Transfer function of the residual basis vector | – | scalar |

**Valid when.** The residual vector is treated as a quasi-static displacement correction,
as in Section 5.8.

### 5.7 Step 7 — Modal covariance

The input is random, so the response is described by its covariance. The covariance of
two modal coordinates is the expected value of their product. In the frequency domain it
is an integral over all frequencies:

$$
C_{q_iq_j} =
\sum_{k=1}^{n_{\mathrm{in}}}
\sum_{l=1}^{n_{\mathrm{in}}}
\Gamma_i^k\Gamma_j^l
\int_0^\infty
\mathrm{Re}\left[H_i(\omega)H_j^{\ast}(\omega)S_{kl}(\omega)\right]\ d\omega.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $C_{q_iq_j}$ | Covariance between modal coordinates $i$ and $j$ | `[q_i q_j]` | scalar |
| $q_i,q_j$ | Modal coordinates of modes $i$ and $j$ | `√[M]·[L]` | scalar |
| $n_{\mathrm{in}}$ | Number of simultaneous directional inputs | – | scalar |
| $S_{kl}(\omega)$ | Cross-spectral density, $S_{kl}(f)/(2\pi)$ | `g²/[f]` | scalar |
| $H_j^{\ast}$ | Complex conjugate of the transfer of mode $j$ | `[T]²` | scalar |

**Valid when.** Modes are real (proportional damping) and the input cross-spectral
matrix is positive semidefinite. The imaginary part of the integral is discarded; the
covariance of two real modal coordinates is real.

The diagonal entry $C_{q_iq_i}$ is the variance of mode $i$. The off-diagonal entry
$C_{q_iq_j}$ is the correlation between two modes. This is the exact, spectrum-based
form of the complete quadratic combination.

Because the residual basis is multiplied directly by the base acceleration, it needs its
own covariance entries:

$$
C_{q_is_l} =
-\sum_{k=1}^{n_{\mathrm{in}}}\Gamma_i^k
\int_0^\infty
\mathrm{Re}\left[H_i(\omega)S_{kl}(\omega)\right]\ d\omega,
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $C_{q_is_l}$ | Cross-covariance between mode $i$ and residual coordinate $l$ | `[q_i s_l]` | scalar |
| $s_l$ | Residual static coordinate of input $l$, equal to $a_{g,l}$ | `[A]` | scalar |

**Valid when.** Residual correction is enabled. Otherwise this block is absent.

and

$$
C_{s_ks_l} = \int_0^\infty\mathrm{Re}\left[S_{kl}(\omega)\right]\ d\omega.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $C_{s_ks_l}$ | Covariance between residual coordinates $k$ and $l$ | `[A]²` | scalar |

**Valid when.** Residual correction is enabled.

All blocks are collected in one symmetric matrix:

$$
\mathbf C_z =
\begin{bmatrix}
\mathbf C_{qq} & \mathbf C_{qs} \\
\mathbf C_{sq} & \mathbf C_{ss}
\end{bmatrix}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf C_z$ | Generalized covariance matrix | mixed | $n_z\times n_z$ |
| $\mathbf C_{qq}$ | Modal block | `[q_i q_j]` | $n_m\times n_m$ |
| $\mathbf C_{qs}$ | Mode-to-residual block | mixed | $n_m\times n_{\mathrm{res}}$ |
| $\mathbf C_{ss}$ | Residual block | `[A]²` | $n_{\mathrm{res}}\times n_{\mathrm{res}}$ |
| $n_{\mathrm{res}}$ | Number of residual static coordinates | – | scalar |
| $n_z$ | $n_m+n_{\mathrm{res}}$ | – | scalar |

**Valid when.** The block ordering is modes first, residual coordinates second, and the
same ordering is used for every response basis matrix.

For a single input and no residual correction this reduces to the familiar form

$$
C_{ij} = \Gamma_i\Gamma_j\int_0^\infty
\left|H_i(2\pi f)\right|^2S_a(f)\ df.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $C_{ij}$ | Covariance between modes $i$ and $j$ | `[q_i q_j]` | scalar |

**Valid when.** One input, one auto-spectrum, no residual terms.

#### 5.7.1 How the integral is evaluated

The integrand is smooth except near the natural frequencies. The solver therefore builds
an integration grid from:

- all input PSD breakpoints;
- the lower and upper integration bounds;
- for each retained mode, points around $f_i$ covering several half-power bandwidths;
- adaptive refinement points chosen by the quadrature error estimate.

The half-power bandwidth of mode $i$ is

$$
\Delta f_{\mathrm{3dB}} \approx 2\zeta_if_i.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\Delta f_{\mathrm{3dB}}$ | Half-power bandwidth | `1/[T]` | scalar |

**Valid when.** $\zeta_i$ is small enough that the peak dominates its neighbourhood.

Each interval is integrated with adaptive Gauss–Kronrod quadrature, using a relative
tolerance and an absolute tolerance derived from a reference value. The grid is not
required to be uniform.

Only the upper triangle of $\mathbf C_z$ is computed and mirrored. The cost is
approximately

$$
O\left(n_m^2n_q\right),
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $n_q$ | Number of quadrature points per mode pair | – | scalar |

**Valid when.** The direct integration path is used. For 300 modes this is about 45 150
unique pairs.

The solver reports the integration error estimate and the number of function
evaluations. It does not report a covariance without an error estimate.

### 5.8 Step 8 — Residual vectors (optional)

A finite modal basis omits modes. The omitted modes still carry static flexibility: under
a static load, the structure deforms more than the retained modes alone predict. The
residual vector restores exactly this static part. It does not restore the dynamic
response of the omitted modes.

The full static displacement per unit base acceleration is

$$
\mathbf u_{\mathrm{stat},k} = -\mathbf K^{-1}\mathbf M\mathbf r_k.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf u_{\mathrm{stat},k}$ | Full static displacement per unit base acceleration | `[T]²` | $n_{dof}\times 1$ |
| $\mathbf K$ | Constrained global stiffness matrix | `[M]/[T]²` | $n_{dof}\times n_{dof}$ |

**Valid when.** $\mathbf K$ is the constrained stiffness of the modal analysis and is
non-singular. A free-free model needs a supported reference or a projected solve.

The part represented by the retained modes is

$$
\mathbf u_{\mathrm{mod},k} =
-\sum_{i=1}^{n_m}\boldsymbol\phi_i\frac{\Gamma_i^k}{\omega_i^2}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf u_{\mathrm{mod},k}$ | Static displacement represented by the retained modes | `[T]²` | $n_{dof}\times 1$ |

**Valid when.** The same modes and the same participation factors are used.

The residual vector is the difference:

$$
\boldsymbol\psi_k = \mathbf u_{\mathrm{stat},k}-\mathbf u_{\mathrm{mod},k} =
-\mathbf K^{-1}\mathbf M\mathbf r_k +
\sum_{i=1}^{n_m}\boldsymbol\phi_i\frac{\Gamma_i^k}{\omega_i^2}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\boldsymbol\psi_k$ | Residual vector per unit base acceleration | `[T]²` | $n_{dof}\times 1$ |

**Valid when.** The same constraints, the same units, and the same sign convention are
used in the modal and the static solution.

After a numerical solve, the solver re-orthogonalizes the residual against the retained
modes:

$$
\boldsymbol\psi_k \leftarrow
\boldsymbol\psi_k -
\boldsymbol\Phi\left(\boldsymbol\Phi^T\mathbf M\boldsymbol\psi_k\right),
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\boldsymbol\Phi$ | Matrix of retained mode shapes | `1/√[M]` | $n_{dof}\times n_m$ |
| $\leftarrow$ | Assignment of the corrected residual | – | – |

**Valid when.** The correction is small compared with the residual norm. A large
correction indicates an inaccurate solve or inconsistent constraints and is reported.

The residual is a displacement field. Its stress cannot be recovered inside the solver,
because element stress recovery is out of scope. It is taken from a static CalculiX
stress field for the same unit acceleration:

$$
\boldsymbol\sigma_{\mathrm{res},k} =
\boldsymbol\sigma_{\mathrm{st},k} +
\sum_{i=1}^{n_m}\boldsymbol\sigma_i\frac{\Gamma_i^k}{\omega_i^2}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\boldsymbol\sigma_{\mathrm{st},k}$ | Static stress field for unit base acceleration in direction $k$ (inertial load $-\mathbf M\mathbf r_k$) | `[S]/[A]` | $6\times 1$ |
| $\boldsymbol\sigma_{\mathrm{res},k}$ | Residual stress basis | `[S]/[A]` | $6\times 1$ |
| $\boldsymbol\sigma_i$ | Modal stress of mode $i$ | `[S]` | $6\times 1$ |

**Valid when.** The static field is generated for the same sign as the inertial load
$-\mathbf M\mathbf r_k$ and covers every requested node.

If the static field was written for 1 g instead of 1 acceleration unit, it is converted
explicitly:

$$
\boldsymbol\sigma_{\mathrm{st},k}^{[A]} =
\frac{1}{g}\boldsymbol\sigma_{\mathrm{st},k}^{g}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\boldsymbol\sigma_{\mathrm{st},k}^{g}$ | Static stress per 1 g | `[S]` per `g` | $6\times 1$ |
| $\boldsymbol\sigma_{\mathrm{st},k}^{[A]}$ | Static stress per unit acceleration | `[S]/[A]` | $6\times 1$ |

**Valid when.** $g$ is expressed in the same model units as the rest of the calculation.
Mixing the two conventions is a fatal error.

The dynamic part uses the mode shapes and the static part uses the residual vectors. The
stress result uses the modal stresses and the residual stress basis in the same way.

Only the three global axes, and optionally the three rotations, need a static solve. An
arbitrary direction is a linear combination of the axis results, because the residual is
linear in the influence vector.

### 5.9 Step 9 — Mode combination and truncation (optional)

For $n$ modes there are $n(n+1)/2$ unique covariance terms. Most of them are negligible.
PSDCOM keeps the important ones and reports what it removed. The Ansys names for the
three controls are `SIGNIF` for the significance threshold, `COMODE` for the mode limit,
and `ForceType` for the choice between static and total modal forces.

The significance of the pair $(i,j)$ is

$$
s_{ij} = \frac{\left|C_{ij}\right|}{\max_{k,l}\left|C_{kl}\right|}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $s_{ij}$ | Significance of the covariance term $(i,j)$ | – | scalar |
| $C_{ij}$ | Modal covariance entry | `[q_i q_j]` | scalar |

**Valid when.** The maximum runs over all retained mode pairs and is not zero.

A term is retained if

$$
s_{ij} \ge s_{\mathrm{thr}}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $s_{\mathrm{thr}}$ | Significance threshold, default $10^{-4}$ | – | scalar |

**Valid when.** The threshold is applied to the symmetric pair, not separately to $(i,j)$
and $(j,i)$.

The mode limit keeps only the first $N$ significant modes in ascending frequency order:

$$
\mathcal M_{\mathrm{eff}} = \lbrace1,\ldots,\min(N,n_{\mathrm{sig}})\rbrace.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $N$ | Mode limit | – | scalar |
| $n_{\mathrm{sig}}$ | Number of modes that appear in at least one retained pair | – | scalar |
| $\mathcal M_{\mathrm{eff}}$ | Effective retained mode set | – | set |

**Valid when.** The documented order is followed: significance first, then the mode
limit, and diagonal terms of the remaining modes are always kept.

The number of symmetric pairs is

$$
N_{\mathrm{pairs}} = \frac{n(n+1)}{2}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $N_{\mathrm{pairs}}$ | Number of unique symmetric pairs | – | scalar |

**Valid when.** All $n$ modes are considered.

The solver reports how much of a requested response is captured by the cut matrix:

$$
\kappa(\mathbf a) =
\frac{\mathbf a^T\mathbf C_{\mathrm{cut}}\mathbf a}
{\mathbf a^T\mathbf C_{\mathrm{full}}\mathbf a}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\kappa(\mathbf a)$ | Captured variance fraction for the response basis $\mathbf a$ | – | scalar |
| $\mathbf a$ | Response basis vector of one node and component | mixed | $n_z\times 1$ |
| $\mathbf C_{\mathrm{cut}}$ | Covariance with only the retained pairs | mixed | $n_z\times n_z$ |
| $\mathbf C_{\mathrm{full}}$ | Complete covariance | mixed | $n_z\times n_z$ |

**Valid when.** $n_z \ge 1$ and the denominator is positive. The fraction is
response-dependent, so the report gives exact values per output plus minimum, mean, and
maximum.

Thresholding individual off-diagonal terms does not preserve positive semidefiniteness.
The default is therefore to factor the **full** covariance and to use the cut matrix only
for the report. Factoring the truncated matrix is optional and requires an
eigendecomposition with a documented eigenvalue floor.

The static force type is the default and is the appropriate choice for displacement and
stress fields. The total force type requires an inertial force basis and is rejected
where that basis is unavailable.

#### 5.9.1 Comparison methods (optional)

Three classical combinations replace the integrated off-diagonal covariance by an
analytic correlation coefficient. They are not the default, and they are selected
explicitly. A comparison method produces the same output quantities as the exact route,
so the result nodes and the output format are identical.

The methods use only the diagonal of the covariance of Step 7, the modal variance:

$$
\sigma_i = \sqrt{C_{q_iq_i}}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\sigma_i$ | Standard deviation of the modal coordinate $q_i$ | `√[M]·[L]` | scalar |
| $C_{q_iq_i}$ | Diagonal entry of $\mathbf C_z$ | `[q_i q_i]` | scalar |

**Valid when.** Mode $i$ is retained. Only the diagonal entries are integrated when a
comparison method is selected; the off-diagonal pairs are not.

The CQC correlation coefficient is

$$
\rho^{\mathrm{CQC}}_{ij} =
\frac{
8\sqrt{\zeta_i\zeta_j}\left(\zeta_i+r\zeta_j\right)r^{3/2}
}{
\left(1-r^2\right)^2
+
4\zeta_i\zeta_jr\left(1+r^2\right)
+
4\left(\zeta_i^2+\zeta_j^2\right)r^2
},
\qquad
r = \frac{\omega_j}{\omega_i}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\rho^{\mathrm{CQC}}_{ij}$ | CQC correlation coefficient between modes $i$ and $j$ | – | scalar |
| $r$ | Frequency ratio, $r=\omega_j/\omega_i$ | – | scalar |

**Valid when.** Proportional damping and a smooth input spectrum. For $i=j$ the
coefficient $\rho^{\mathrm{CQC}}_{ii}$ is one; for well-separated modes it tends to zero.

The three methods differ only in the correlation coefficient:

$$
\rho_{ij} =
\begin{cases}
\rho^{\mathrm{CQC}}_{ij} & \mathrm{CQC}, \\
\delta_{ij} & \mathrm{SRSS}, \\
1 & \mathrm{ABS}.
\end{cases}
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\rho_{ij}$ | Correlation coefficient of the selected method | – | scalar |
| $\delta_{ij}$ | Kronecker delta | – | scalar |

**Valid when.** SRSS assumes uncorrelated modal responses and is exact only then. ABS
assumes that every modal contribution reaches its extreme at the same instant with the
sign of its mode shape; it is a model, not a bound.

The correlation coefficient replaces the frequency integral. The component covariance at
a point follows from it directly:

$$
C^{\rho}_{uv}(p) =
\sum_{i=1}^{n_m}\sum_{j=1}^{n_m}
b_{u,i}(p) b_{v,j}(p) \rho_{ij} \sigma_i \sigma_j.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $C^{\rho}_{uv}(p)$ | Component covariance at point $p$ under the selected method | `[y]²` | scalar |
| $b_{u,i}(p)$ | Basis value of mode $i$ for component $u$ at point $p$ | `[y]/(√[M]·[L])` | scalar |
| $u,v$ | Two components of the same response quantity at the same point | – | – |

**Valid when.** $b_{u,i}$ is $\phi_{i,u}(p)$ for a displacement component and
$\sigma_{i,u}(p)$ for a stress component. The diagonal $u=v$ is the variance of one
component; the matrix is assembled only for the requested components.

The absolute sum of the component envelopes is a separate screening value:

$$
\sigma_{u,\mathrm{abs}}(p) = \sum_{i=1}^{n_m}\lvert b_{u,i}(p)\rvert\sigma_i.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\sigma_{u,\mathrm{abs}}(p)$ | Absolute sum of the modal contributions of component $u$ | `[y]` | scalar |

**Valid when.** It is reported in the summary and is not the diagonal of
$\mathbf C^{\rho}$. It ignores the sign of each modal contribution, so it is a
conservative screening value but not a statistical result.

The rest of the calculation is unchanged. Steps 11 and 12 assemble $\mathbf C_u$ and
$\mathbf C_\sigma$ from $\mathbf C^{\rho}$ instead of $\mathbf C_z$, and the 1σ values,
the RMS magnitude, and the RMS von Mises follow from the same formulas.

The comparison route is restricted:

- it uses the retained mode set of Step 3, not the PSDCOM cut of Step 9;
- it covers the modal coordinates only, so it cannot be combined with residual
  correction; that combination is an input error;
- PSD curves of Step 13 are still produced, but their integral is compared with the
  variance of the selected method, not with a covariance matrix.

### 5.10 Step 10 — Factorisation and response covariance

The generalized covariance is large, but the response at a point needs only a small
matrix. The clean way to get it is a factorisation.

For a real symmetric positive-definite covariance,

$$
\mathbf C_z = \mathbf L\mathbf L^T.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf L$ | Lower-triangular Cholesky factor | mixed | $n_z\times n_z$ |

**Valid when.** $\mathbf C_z$ is positive definite. If it is only positive semidefinite,
an eigendecomposition with a documented eigenvalue floor or a reported diagonal jitter
is used instead.

For a block of $n_b$ output points with basis matrix $\mathbf A_b$,

$$
\mathbf Y_b = \mathbf A_b\mathbf L,
\qquad
\mathbf C_{y,b} = \mathbf Y_b\mathbf Y_b^T.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf A_b$ | Response basis matrix of the block | basis-dependent | $n_b\times n_z$ |
| $\mathbf Y_b$ | Transformed response block | basis-dependent | $n_b\times n_z$ |
| $\mathbf C_{y,b}$ | Response covariance of the block | varies with response | $n_b\times n_b$ |
| $n_b$ | Number of points in the block | – | scalar |

**Valid when.** All rows of $\mathbf A_b$ use the same generalized coordinate ordering as
$\mathbf L$.

For a single scalar component at point $p$ the variance is the squared row norm:

$$
\sigma_p^2 = \sum_{r=1}^{n_z}Y_{b,pr}^2.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\sigma_p^2$ | Variance of the scalar response at point $p$ | `[y]²` | scalar |
| $Y_{b,pr}$ | Entry of the transformed block | basis-dependent | scalar |
| $r$ | Column index over generalized coordinates | – | scalar |

**Valid when.** One component per row.

This is why the block form matters. A naive $n_m\times n_m$ sum at every point would be
far more expensive. The block multiplication costs about $2n_bn_z^2$ floating-point
operations and needs about $n_bn_zn_{\mathrm{comp}}\times 8$ bytes of memory for
double precision.

### 5.11 Step 11 — Displacement results

At a node $p$ the three displacement components form the basis matrix

$$
\mathbf A_u(p) =
\begin{bmatrix}
\boldsymbol\phi_1(p) & \cdots & \boldsymbol\phi_{n_m}(p) &
\boldsymbol\psi_1(p) & \cdots
\end{bmatrix}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf A_u(p)$ | Displacement basis matrix at node $p$ | basis-dependent | $3\times n_z$ |
| $\boldsymbol\phi_i(p)$ | Three displacement components of mode $i$ at node $p$ | `1/√[M]` | $3\times 1$ |

**Valid when.** Displacement is requested in global coordinates.

The displacement covariance is

$$
\mathbf C_u(p) = \mathbf A_u(p)\mathbf C_z\mathbf A_u^T(p).
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf C_u(p)$ | Displacement covariance at node $p$ | `[L]²` | $3\times 3$ |

**Valid when.** All columns use the same generalized coordinate ordering.

With a comparison method the residual columns are absent and the entries come from
Section 5.9.1 instead of from $\mathbf C_z$. The extraction below is unchanged.

The 1σ components are the square roots of the diagonal:

$$
u_{x,1\sigma} = \sqrt{C_{u,xx}},
\qquad
u_{y,1\sigma} = \sqrt{C_{u,yy}},
\qquad
u_{z,1\sigma} = \sqrt{C_{u,zz}}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $u_{x,1\sigma}$ | 1σ displacement in global $x$ | `[L]` | scalar |
| $C_{u,xx}$ | Variance of the $x$ component | `[L]²` | scalar |

**Valid when.** The process is zero-mean and Gaussian. The 1σ value is then also the RMS
value of that component.

The magnitude is different. It is non-negative and not Gaussian, so it is reported as an
RMS value:

$$
u_{\mathrm{mag,rms}} =
\sqrt{\mathbb E\left[u_x^2+u_y^2+u_z^2\right]} =
\sqrt{\mathrm{tr}\left(\mathbf C_u\right)} =
\sqrt{\sigma_{ux}^2+\sigma_{uy}^2+\sigma_{uz}^2}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $u_{\mathrm{mag,rms}}$ | RMS displacement magnitude | `[L]` | scalar |
| $\mathrm{tr}(\cdot)$ | Trace, the sum of the diagonal entries | – | – |

**Valid when.** The three components are jointly zero-mean. The trace is the sum of the
three variances.

This value is not the standard deviation of the magnitude and must be labelled RMS.

For velocity and acceleration, the dynamic part is differentiated in the frequency
domain:

$$
\mathbf S_{vv}(p,\omega) = \omega^2\mathbf S_{uu,\mathrm{dyn}}(p,\omega),
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf S_{vv}(p,\omega)$ | Velocity cross-spectral matrix at node $p$ | `([L]/[T])²/[f]` | $3\times 3$ |
| $\mathbf S_{uu,\mathrm{dyn}}(p,\omega)$ | Dynamic displacement cross-spectral matrix | `[L]²/[f]` | $3\times 3$ |

**Valid when.** The dynamic part of the response is used. The quasi-static residual is
omitted from velocity and acceleration by default, because its derivative is not
represented by the retained modes.

For absolute acceleration the rigid-body ground term is added:

$$
\mathbf a_{\mathrm{abs}}(p,\omega) =
\left[
\mathbf r_k(p)
+
\omega^2\sum_{i=1}^{n_m}\boldsymbol\phi_i(p)\Gamma_i^kH_i(\omega)
\right]a_{g,k}(\omega).
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf a_{\mathrm{abs}}(p,\omega)$ | Absolute acceleration at node $p$ | `[A]` | $3\times 1$ |
| $a_{g,k}(\omega)$ | Ground acceleration in direction $k$ | `[A]` | scalar |

**Valid when.** The sign convention of the covariance formulas in Step 7 is used and the
residual term is omitted.

### 5.12 Step 12 — Stress results and von Mises

The stress basis is Path A. CalculiX writes the modal stresses; the solver combines
them. It never reconstructs stresses from displacements with its own element library.

The stress vector order is

$$
\boldsymbol\sigma =
\begin{bmatrix}
\sigma_{xx} & \sigma_{yy} & \sigma_{zz} &
\tau_{xy} & \tau_{yz} & \tau_{zx}
\end{bmatrix}^T.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\boldsymbol\sigma$ | Stress vector | `[S]` | $6\times 1$ |

**Valid when.** Global components are used. Version 1.0 supports global components only.

If the result file stores local components, they are transformed before combination:

$$
\boldsymbol\sigma_{\mathrm{global}} = \mathbf Q_\sigma\boldsymbol\sigma_{\mathrm{local}}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf Q_\sigma$ | Local-to-global stress transformation matrix | – | $6\times 6$ |
| $\boldsymbol\sigma_{\mathrm{local}}$ | Stress vector in the local frame | `[S]` | $6\times 1$ |

**Valid when.** The direction cosines come from the model deck. If the frame cannot be
determined, the run stops.

At a node $p$ the stress basis matrix is

$$
\mathbf A_\sigma(p) =
\begin{bmatrix}
\boldsymbol\sigma_1(p) & \cdots & \boldsymbol\sigma_{n_m}(p) &
\boldsymbol\sigma_{\mathrm{res},1}(p) & \cdots
\end{bmatrix},
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf A_\sigma(p)$ | Stress basis matrix at node $p$ | basis-dependent | $6\times n_z$ |

**Valid when.** The modal stresses cover every requested node and every retained mode.

The stress covariance is

$$
\mathbf C_\sigma(p) = \mathbf A_\sigma(p)\mathbf C_z\mathbf A_\sigma^T(p).
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf C_\sigma(p)$ | Stress covariance at node $p$ | `[S]²` | $6\times 6$ |

**Valid when.** The same generalized coordinate ordering is used.

With a comparison method the residual columns are absent and the entries come from
Section 5.9.1 instead of from $\mathbf C_z$. The von Mises result below is unchanged.

The 1σ components are the square roots of its diagonal:

$$
\sigma_{xx,1\sigma} = \sqrt{C_{11}},
\qquad
\sigma_{yy,1\sigma} = \sqrt{C_{22}},
\qquad
\ldots
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\sigma_{xx,1\sigma}$ | 1σ normal stress in global $x$ | `[S]` | scalar |
| $C_{11}$ | Variance of $\sigma_{xx}$ | `[S]²` | scalar |

**Valid when.** Zero-mean Gaussian components. A shear 1σ value carries no sign.

In explicit form the covariance is the double sum over modes:

$$
\mathbf C_\sigma(p) =
\sum_{i=1}^{n_m}\sum_{j=1}^{n_m}
\boldsymbol\sigma_i(p)\boldsymbol\sigma_j^T(p)C_{ij}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $C_{ij}$ | Modal covariance entry | `[q_i q_j]` | scalar |

**Valid when.** Single input and no residual terms. The production path evaluates this
through the factorisation, not as a naive double loop at every node.

The von Mises stress is a quadratic form of the stress vector:

$$
\sigma_{\mathrm{vm}}^2 = \sigma_{xx}^2+\sigma_{yy}^2+\sigma_{zz}^2
-\sigma_{xx}\sigma_{yy}-\sigma_{yy}\sigma_{zz}-\sigma_{zz}\sigma_{xx}
+3\left(\tau_{xy}^2+\tau_{yz}^2+\tau_{zx}^2\right) =
\boldsymbol\sigma^T\mathbf G\boldsymbol\sigma,
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\sigma_{\mathrm{vm}}$ | von Mises equivalent stress | `[S]` | scalar |
| $\mathbf G$ | von Mises metric matrix | – | $6\times 6$ |

**Valid when.** The stress vector uses the order above.

The metric matrix is

$$
\mathbf G =
\begin{bmatrix}
1 & -\tfrac12 & -\tfrac12 & 0 & 0 & 0 \\
-\tfrac12 & 1 & -\tfrac12 & 0 & 0 & 0 \\
-\tfrac12 & -\tfrac12 & 1 & 0 & 0 & 0 \\
0 & 0 & 0 & 3 & 0 & 0 \\
0 & 0 & 0 & 0 & 3 & 0 \\
0 & 0 & 0 & 0 & 0 & 3
\end{bmatrix}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $-\tfrac12$ | Coefficient of the normal-stress cross terms | – | scalar |

**Valid when.** Engineering shear strains and the stated component order are used.

Because expectation is linear and the mean stress is zero,

$$
\mathbb E\left[\sigma_{\mathrm{vm}}^2\right] =
\mathrm{tr}\left(\mathbf G\mathbf C_\sigma\right) =
C_{11}+C_{22}+C_{33}-C_{12}-C_{23}-C_{13}
+3\left(C_{44}+C_{55}+C_{66}\right).
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbb E[\cdot]$ | Expectation operator | – | – |
| $C_{44},C_{55},C_{66}$ | Variances of the shear components | `[S]²` | scalar |

**Valid when.** The stress process is zero-mean and Gaussian, which is the stated model.

The reported value is the RMS von Mises stress:

$$
\sigma_{\mathrm{vm,RMS}} = \sqrt{\mathbb E\left[\sigma_{\mathrm{vm}}^2\right]}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\sigma_{\mathrm{vm,RMS}}$ | RMS von Mises stress | `[S]` | scalar |

**Valid when.** The full covariance is used, including the off-diagonal terms.

This is the statistically correct value. It must not be replaced by the von Mises stress
of the 1σ components. That construction assumes that all component extrema occur at the
same instant with the same sign, which is false for a random process, and it is neither
an upper nor a lower bound. Hydrostatic stress is the clearest example: equal normal
stresses and zero shear produce zero von Mises stress even though the individual
components fluctuate.

Principal values may be requested as a diagnostic. They are the eigenvalues of the
$3\times 3$ matrix assembled from 1σ values,

$$
\mathbf S_{1\sigma} =
\begin{bmatrix}
\sigma_{xx,1\sigma} & \tau_{xy,1\sigma} & \tau_{zx,1\sigma} \\
\tau_{xy,1\sigma} & \sigma_{yy,1\sigma} & \tau_{yz,1\sigma} \\
\tau_{zx,1\sigma} & \tau_{yz,1\sigma} & \sigma_{zz,1\sigma}
\end{bmatrix}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf S_{1\sigma}$ | Tensor assembled from 1σ component values | `[S]` | $3\times 3$ |

**Valid when.** Used only as diagnostics. It is not the RMS of the principal stresses,
because the principal directions rotate with time and the eigenvalues are nonlinear
functions of the components.

### 5.13 Step 13 — PSD curves

A curve request names an element set, one or more components, and an output frequency
grid. The set resolves to unique nodes:

$$
\mathcal N(E) = \bigcup_{e\in E}\mathcal N(e).
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $E$ | Requested element set | – | set |
| $e$ | One element of the set | – | – |
| $\mathcal N(e)$ | Nodes of element $e$ | – | set |
| $\mathcal N(E)$ | Unique nodes of the element set | – | set |

**Valid when.** The set is non-empty and the node ordering is deterministic. A node that
belongs to several elements appears once.

For a scalar response $y$ at point $p$, the transfer from input $k$ is

$$
T_{y,k}(\omega) =
\sum_{i=1}^{n_m}b_{y,i}(p)\Gamma_i^kH_i(\omega) + b_{y,\psi_k}(p).
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $T_{y,k}(\omega)$ | Transfer from input $k$ to response $y$ | `[y]/[A]` | scalar |
| $b_{y,i}(p)$ | Response basis value of mode $i$ for $y$ | `[y]/(√[M]·[L])` | scalar |
| $b_{y,\psi_k}(p)$ | Residual basis value for input $k$ | `[y]/[A]` | scalar |

**Valid when.** $b_{y,i}$ is $\phi_{i,y}$ for a displacement component and
$\sigma_{i,y}$ for a stress component. The matching residual value is used for the last
term.

The response PSD follows from the input cross-spectral matrix:

$$
S_{yy}(f) =
\mathbf T_y(2\pi f)\
\mathbf S_a(f)\
\mathbf T_y^H(2\pi f),
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf T_y(\omega)$ | Row vector of input transfers | `[y]/[A]` | $1\times n_{\mathrm{in}}$ |
| $\mathbf S_a(f)$ | Input cross-spectral matrix | `g²/[f]` | $n_{\mathrm{in}}\times n_{\mathrm{in}}$ |
| $S_{yy}(f)$ | One-sided PSD of the response | `[y]²/[f]` | scalar |

**Valid when.** The one-sided convention is used for both input and output. The transfer
is evaluated at $\omega=2\pi f$ and the input stays in $f$; converting both would
double-count the factor.

For a single input this reduces to

$$
S_{yy}(f) = \left|T_{y,1}(2\pi f)\right|^2S_a(f).
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $T_{y,1}$ | Transfer from the single input | `[y]/[A]` | scalar |

**Valid when.** One input and one auto-spectrum.

The variance is the area under the curve, and the cumulative RMS shows how the variance
builds up with frequency:

$$
\sigma_y^2 = \int_0^\infty S_{yy}(f)\ df,
\qquad
\sigma_y(f) = \sqrt{\int_0^fS_{yy}(f')\ df'}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\sigma_y^2$ | Variance of the response $y$ | `[y]²` | scalar |
| $\sigma_y$ | 1σ value of $y$ | `[y]` | scalar |
| $\sigma_y(f)$ | Cumulative RMS up to frequency $f$ | `[y]` | scalar |
| $f'$ | Integration variable | `1/[T]` | scalar |

**Valid when.** The integration covers the full defined band. At the upper limit the
cumulative RMS equals the reported 1σ value up to integration error.

For a stress component the same formula applies with the stress basis. The result has
unit `[S]²/[f]`, and its cumulative RMS has unit `[S]`.

A von Mises PSD curve is not produced. The von Mises stress is quadratic in the stress
components, so its spectrum is not a linear transfer and would require fourth-order
moments and frequency convolutions. Only the RMS von Mises field is written.

The curve and the covariance must agree:

$$
\int_0^\infty S_{yy}(f)\ df \approx \mathbf a^T\mathbf C_z\mathbf a.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf a$ | Response basis vector of the same node and component | mixed | $n_z\times 1$ |

**Valid when.** The same residual treatment is used in both paths. The solver reports the
deviation together with the integration error.

With a comparison method the reference variance is the one of Section 5.9.1. The
deviation then measures the approximation error of the correlation coefficient, not an
integration error, and is reported as such.

A peak factor may be requested as a separate scalar summary:

$$
\kappa_p =
\sqrt{2\ln(\nu_0T)} + \frac{0.5772}{\sqrt{2\ln(\nu_0T)}},
\qquad
x_{\mathrm{peak}} \approx \kappa_p\sigma_x.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\kappa_p$ | Expected peak factor | – | scalar |
| $\nu_0$ | Mean zero-crossing rate | `1/[T]` | scalar |
| $T$ | Observation duration | `[T]` | scalar |
| $x_{\mathrm{peak}}$ | Expected peak value over $T$ | `[x]` | scalar |

**Valid when.** The process is stationary and Gaussian and $\nu_0T$ is large. The peak
factor is not applied to the RMS von Mises stress or to the RMS magnitude, because those
quantities are not Gaussian.

### 5.14 Step 14 — Outputs and report

Only requested outputs are produced. Nothing is substituted, renamed, or rescaled
silently.

| Output | Content | Unit |
|---|---|---|
| Field file | 1σ displacement components, RMS magnitude, 1σ stress components, RMS von Mises. Primary format is FRD; CSV and JSON are available. | `[L]`, `[S]` |
| PSD curves | One curve per node and component, with cumulative RMS and metadata. | `[y]²/[f]` |
| Run summary | Mode counts, effective mass fraction, missing mass, retained pairs, captured variance, integration error, residual norms, warnings. | mixed |
| Run manifest | Input hashes, configuration, output file list, completion status. | – |

Diagnostics and warnings are written to a run log. The log format is not part of this
technical documentation. The stable contract is the summary and the manifest.

Every written field, curve, and summary must be interpretable without reading the source
code. It therefore carries:

- the run identifier and the input deck name;
- the declared unit system;
- the component name and whether it is 1σ or RMS;
- the node or element set scope;
- the frequency grid for curves;
- the modal basis identifier and the combination method, including its settings;
- the residual correction status;
- the software version.

Files are written to a temporary file, flushed, validated, and renamed only after the
run completes. A failed or cancelled run must not leave a file that looks complete. A
partial result is marked as partial.

Original CalculiX node and element identifiers are preserved. Renumbering is not
allowed, because downstream tools rely on the identity.

---

## 6. Formula quick reference

| Quantity | Formula | Unit |
|---|---|---|
| Natural frequency | $\omega_i=2\pi f_i$ | `1/[T]` |
| Mass normalization | $\boldsymbol\phi_i^T\mathbf M\boldsymbol\phi_i=1$ | – |
| Arbitrary-direction participation | $\Gamma_i^n=n_x\Gamma_i^x+n_y\Gamma_i^y+n_z\Gamma_i^z$ | `√[M]` |
| Retained mass fraction | $\eta^k=\sum_i m_{\mathrm{eff},i}^k/m_{\mathrm{tot}}^k$ | – |
| Missing mass | $\eta_{\mathrm{miss}}^k=1-\eta^k$ | – |
| Rayleigh damping | $\zeta_i=\alpha/(2\omega_i)+\beta\omega_i/2$ | – |
| Physical input PSD | $S_a^{\mathrm{phys}}=g^2S_a^{g}$ | `[A]²/[f]` |
| Modal transfer | $H_i=1/(\omega_i^2-\omega^2+2i\zeta_i\omega_i\omega)$ | `[T]²` |
| Modal covariance | $C_{q_iq_j}=\sum_k\sum_l\Gamma_i^k\Gamma_j^l\int\mathrm{Re}[H_iH_j^{\ast}S_{kl}]d\omega$ | `[q_i q_j]` |
| Residual vector | $\boldsymbol\psi_k=-\mathbf K^{-1}\mathbf M\mathbf r_k+\sum_i\boldsymbol\phi_i\Gamma_i^k/\omega_i^2$ | `[T]²` |
| Residual stress | $\boldsymbol\sigma_{\mathrm{res},k}=\boldsymbol\sigma_{\mathrm{st},k}+\sum_i\boldsymbol\sigma_i\Gamma_i^k/\omega_i^2$ | `[S]/[A]` |
| Significance | $s_{ij}=\lvert C_{ij}\rvert/\max_{k,l}\lvert C_{kl}\rvert$ | – |
| CQC covariance | $\sigma^2=\sum_i\sum_j b_ib_j\rho_{ij}\sigma_i\sigma_j$ | `[y]²` |
| SRSS covariance | $\sigma^2=\sum_i b_i^2\sigma_i^2$ | `[y]²` |
| ABS covariance | $\sigma^2=\left(\sum_i b_i\sigma_i\right)^2$ | `[y]²` |
| Absolute sum, screening only | $\sigma_{\mathrm{abs}}=\sum_i\lvert b_i\rvert\sigma_i$ | `[y]` |
| Covariance factor | $\mathbf C_z=\mathbf L\mathbf L^T$ | – |
| Response covariance | $\mathbf C_y=\mathbf A\mathbf C_z\mathbf A^T$ | `[y]²` |
| Displacement 1σ | $u_{x,1\sigma}=\sqrt{C_{u,xx}}$ | `[L]` |
| Magnitude RMS | $u_{\mathrm{mag,rms}}=\sqrt{\mathrm{tr}(\mathbf C_u)}$ | `[L]` |
| Stress 1σ | $\sigma_{xx,1\sigma}=\sqrt{C_{11}}$ | `[S]` |
| von Mises RMS | $\sigma_{\mathrm{vm,RMS}}=\sqrt{\mathrm{tr}(\mathbf G\mathbf C_\sigma)}$ | `[S]` |
| Response PSD | $S_{yy}=\mathbf T_y\mathbf S_a\mathbf T_y^H$ | `[y]²/[f]` |
| Cumulative RMS | $\sigma_y(f)=\sqrt{\int_0^fS_{yy}(f')df'}$ | `[y]` |
| Peak value | $x_{\mathrm{peak}}\approx\kappa_p\sigma_x$ | `[x]` |

---

## 7. What the solver does not do

- It does not run CalculiX or any other external solver.
- It does not solve the eigenproblem.
- It does not derive the modal data in the primary path. Frequencies, mode shapes, and
  modal stresses are CalculiX outputs; participation factors and effective masses come
  from `.dat`.
- It does not perform element stress recovery. Modal stresses come from CalculiX.
- It does not apply the material matrix to the 1σ displacement field.
- It does not compute von Mises from 1σ components.
- It does not extrapolate outside a PSD table.
- It does not convert between unit systems.
- It does not silently average duplicate nodal stress values.
- It does not support complex modes or non-proportional damping.
- It does not support multi-support excitation with independent support groups.
- It does not combine a comparison method with residual correction, because the
  correlation coefficients cover the modal coordinates only.
- It does not write a von Mises PSD curve.

---

## 8. Where each formula is defined

| Topic | Detail document |
|---|---|
| Eigenproblem, normalization, participation, effective mass, damping, truncation, residual vectors, residual stress | [01_modal_basis_and_resvec.md](01_modal_basis_and_resvec.md) |
| Stationary processes, one-sided PSD, transfer functions, response PSD, RMS, interpolation, integration, peak factor | [02_random_vibration_and_psd.md](02_random_vibration_and_psd.md) |
| Modal covariance, direct integration, CQC/SRSS/ABS, PSDCOM, significance, cut analysis, factorisation, block processing | [03_mode_combination_and_psdcom.md](03_mode_combination_and_psdcom.md) |
| Displacement covariance, stress covariance, 1σ components, RMS von Mises, principal values, curves, output scope | [04_stress_and_displacement_results.md](04_stress_and_displacement_results.md) |
| Unit symbols, `g`, one-sided convention, frequency conversion, real covariance, sign conventions, 1σ versus RMS | [05_units_and_conventions.md](05_units_and_conventions.md) |
| CalculiX files, model-deck subset, `.dat`, `.frd`, `.eig`, `.sti`/`.mas`/`.dof`, control-deck requirements | [06_calculix_interface_and_control_deck.md](06_calculix_interface_and_control_deck.md) |
