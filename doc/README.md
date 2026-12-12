# RandoliX Documentation

This directory contains the normative technical documentation for RandoliX, a
modal random-vibration solver built on CalculiX modal results.

The documentation is written for engineers, reviewers, and implementers. It defines
the mathematics, units, sign conventions, file formats, user-facing behaviour, and
validation criteria. It deliberately does not contain source code, namespace names,
or runnable example decks at this stage.

---

## 1. Reading order

| Document | Purpose |
|---|---|
| [01_finite_element_basics.md](01_finite_element_basics.md) | Element stiffness and mass matrices, assembly, sparse storage, degrees of freedom, and model-size examples. |
| [02_modal_analysis_and_resvec.md](02_modal_analysis_and_resvec.md) | Generalized eigenvalue problem, normalization, participation factors, effective mass, damping, truncation, and residual vectors. |
| [03_random_vibration_psd.md](03_random_vibration_psd.md) | Stationary random processes, one-sided PSD, base excitation, transfer functions, response PSD, RMS, and integration. |
| [04_mode_combination_psdcom.md](04_mode_combination_psdcom.md) | Modal covariance, CQC/SRSS/ABS, PSDCOM, `SIGNIF`, `COMODE`, `ForceType`, and cut reports. |
| [05_multispectral_excitation.md](05_multispectral_excitation.md) | Multiple inputs, cross-PSD, coherence, phase, directional and multi-support excitation. |
| [06_stress_and_displacement_results.md](06_stress_and_displacement_results.md) | Stress basis, stress covariance, 1σ components, statistically consistent von Mises, displacement fields, and PSD curves on element sets. |
| [07_input_deck_reference.md](07_input_deck_reference.md) | Grammar, keywords, parameters, validation rules, and unit handling for the control deck. |
| [08_cli_and_logging.md](08_cli_and_logging.md) | Command-line options, resource budgets, exit codes, console logging, run files, and deployment. |
| [09_output_formats.md](09_output_formats.md) | FRD for PrePoMax, CSV/JSON for PSD curves, manifests, and future VTU output. |
| [10_calculix_interfaces.md](10_calculix_interfaces.md) | Read-only CalculiX files, modal and static result recipes, degree-of-freedom mapping, and limitations. |
| [11_numerics_and_performance.md](11_numerics_and_performance.md) | Sparse and dense solvers, memory budgets, blocking, caching, threading, and scaling. |
| [12_architecture_and_validation.md](12_architecture_and_validation.md) | Layered architecture, data flow, test pyramid, analytical cases, Ansys comparison, and release criteria. |

A reader who wants the shortest path to the core result should read documents 02, 03,
04, and 06 in that order.

---

## 2. Scope of the solver

RandoliX consumes an existing CalculiX modal solution. It does not run CalculiX and
does not perform a new eigenanalysis of the structure.

The primary result is a set of **1σ random-vibration fields**:

- displacement components and, if requested, displacement magnitude;
- stress components and, if requested, a statistically consistent von Mises stress;
- PSD response curves in `g²/Hz` at nodes selected through element sets.

The stress basis is the modal stress written by CalculiX when the modal step requests
element stress output. This is **Path A** and is the only supported stress path.
RandoliX combines the modal stress basis with the modal covariance matrix. It does
not reconstruct stresses from displacements with its own element library.

---

## 3. Notation

The following symbols are used throughout the documentation. A document may add
local symbols, but it must define them where they are introduced.

| Symbol | Meaning | Typical unit |
|---|---|---|
| $u$ | Displacement vector or field | m |
| $v$ | Relative displacement with respect to a moving base | m |
| $\varphi_i$ | Mass-normalized mode shape $i$ | 1/√kg |
| $\Phi$ | Matrix whose columns are retained mode shapes | 1/√kg |
| $q_i$ | Modal coordinate of mode $i$ | √kg·m |
| $\omega_i$ | Undamped circular natural frequency | rad/s |
| $f_i$ | Undamped natural frequency | Hz |
| $\zeta_i$ | Modal damping ratio | – |
| $M$, $K$, $C$ | Global mass, stiffness, and damping matrices | kg, N/m, N·s/m |
| $M_e$, $K_e$, $C_e$ | Element mass, stiffness, and damping matrices | kg, N/m, N·s/m |
| $B$ | Strain-displacement matrix | 1/m |
| $D$ | Material stiffness matrix | Pa |
| $N$ | Shape-function matrix | – |
| $J$ | Jacobian of the isoparametric mapping | m³ or m² |
| $\rho$ | Mass density | kg/m³ |
| $r_k$ | Rigid-body influence vector for excitation direction or support set $k$ | – |
| $\Gamma_i^{k}$ | Modal participation factor of mode $i$ for influence vector $r_k$ | √kg (translation) |
| $H_i(\omega)$ | Complex frequency-response function of mode $i$ | s² |
| $S_a(f)$ | One-sided acceleration PSD | g²/Hz |
| $S_{kl}(f)$ | Cross-spectral density between inputs $k$ and $l$ | g²/Hz |
| $C_{ij}$ | Modal covariance matrix entry | varies with response |
| $C_u$ | Displacement covariance matrix at a node or point | m² |
| $C_\sigma$ | Stress covariance matrix at a node or point | Pa² |
| $\sigma$ | Stress vector $[\sigma_{xx}, \sigma_{yy}, \sigma_{zz}, \tau_{xy}, \tau_{yz}, \tau_{zx}]$ | Pa |
| $\sigma_{\mathrm{vm}}$ | von Mises equivalent stress | Pa |
| $\psi_k$ | Residual vector for excitation direction $k$ | m per unit base acceleration (s²) |
| $\sigma_{\mathrm{res},k}$ | Residual stress basis for excitation direction $k$ | Pa per unit base acceleration |
| $g$ | Standard gravity, $9.80665\ \mathrm{m}/\mathrm{s}^2$ | m/s² |

### 3.1 Math markup

The documents target GitHub's Markdown renderer. GitHub passes `$$...$$` blocks to MathJax after its own Markdown processing, so a few LaTeX constructs must be avoided:

- Keep the math-block delimiters on their own lines, separated from the surrounding text by blank lines.
- Never leave a line inside a block that contains only `=` or `-`. Markdown reads such a line as a setext heading underline and splits the block, which prevents MathJax from seeing it.
- Write `\lbrace` and `\rbrace` instead of `\{` and `\}`.
- Write `\ ` (control space) for spacing instead of `\,`, `\;`, `\!`, or `\:`. GitHub removes the backslash because these are escapable punctuation characters.
- Use plain `\\` as the row separator inside matrices. Do not use `\\[6pt]` or other optional row spacing.
- Do not put an unescaped `|` inside a table cell, including inside code spans and inline math. Use `\lvert`, `\rvert`, `\lVert`, or `\rVert`.
- Do not use `\operatorname`. GitHub blocks it. Write `\mathrm{diag}` and `\mathrm{tr}` instead.
- Do not write `^*` inside math. Use `^{\ast}`, because an unpaired `*` can be read as Markdown emphasis.

Inline formulas use `$...$` with no space immediately inside the delimiters.

Mathematical symbols and expressions in running text use inline math, for example
$\varphi_i$, $\omega_i^{2}$, and $\Gamma_i^{k}$. Code spans are reserved for control-deck
keywords, command-line options, environment variables, JSON keys, file names, and unit
strings such as `g²/Hz`.

---

## 4. Units

### 4.1 Internal units

Internal calculations use SI:

| Quantity | Unit |
|---|---|
| Length | m |
| Mass | kg |
| Time | s |
| Force | N |
| Stress | Pa |
| Acceleration | m/s² |
| Frequency | Hz at boundaries, rad/s inside transfer functions |
| PSD | physical unit squared per Hz |

User-facing input may use a consistent model unit system, for example millimetre,
tonne, second, and megapascal. The control deck declares the unit system, and the
solver converts to SI at the ingestion boundary.

### 4.2 Acceleration PSD

The primary input is acceleration PSD in **g²/Hz**. The conversion to physical
acceleration PSD is

$$
S_a^{\mathrm{SI}}(f) = S_a^{g}(f)\ g^2,
\qquad g = 9.80665\ \mathrm{m/s^2}.
$$

For a model whose length unit is millimetres,

$$
S_a^{\mathrm{mm}}(f) = S_a^{g}(f)\ (9806.65\ \mathrm{mm/s^2})^2.
$$

The factor is `9806.65`, not `9.80665`, because the model length unit is millimetres.

### 4.3 One-sided and two-sided PSD

RandoliX uses the one-sided PSD $S(f)$ for $f \ge 0$. For a real-valued stationary
process,

$$
\sigma^2 = \int_0^\infty S(f)\ df.
$$

If a two-sided PSD $S^{\mathrm{two}}(f)$ is used, the one-sided value for $f > 0$ is

$$
S(f) = 2 S_{\mathrm{two}}(f).
$$

All transfer-function and covariance formulas in this documentation assume the
one-sided convention unless stated otherwise.

### 4.4 Frequency conversion

Transfer functions are written in angular frequency $\omega$. With $\omega = 2\pi f$,

$$
S(\omega) = \frac{S(f)}{2\pi},
\qquad
\int_0^\infty S(\omega)\ d\omega = \int_0^\infty S(f)\ df.
$$

This conversion must be applied consistently. A common error is to mix $S(f)$ with a
transfer function expressed in $\omega$ without the $2\pi$ factor.

---

## 5. Statistical conventions

- Excitations are stationary, zero-mean, and Gaussian unless a document states
  otherwise.
- Responses of a linear structure are then also stationary, zero-mean, and Gaussian.
- The reported 1σ value is the standard deviation, which equals the RMS for a
  zero-mean process.
- For a Gaussian process, the probability of exceeding $\pm 3\sigma$ at a given instant is
  approximately `0.27%`.
- The peak factor is a separate, optional quantity. It is not the same as the 1σ
  field.
- The von Mises stress is a nonlinear function of Gaussian components and is not
  itself Gaussian. Its RMS is defined through the expected value of its square.
- Cross-spectra must form a positive semidefinite coherence matrix. Inputs that
  violate this condition are rejected.

---

## 6. Sign conventions

### 6.1 Base excitation

Let $u$ be the absolute displacement and $v$ the displacement relative to a moving
base. For a base translation in direction $k$ with ground acceleration $a_{g,k}(t)$,

$$
\mathbf u(t) = \mathbf v(t) + \mathbf r_k\ d_g,k(t),
\qquad
\ddot{\mathbf u}(t) = \ddot{\mathbf v}(t) + \mathbf r_k\ a_{g,k}(t).
$$

The relative-motion equation is

$$
\mathbf M\ddot{\mathbf v}
+
\mathbf C\dot{\mathbf v}
+
\mathbf K\mathbf v =
-\mathbf M\mathbf r_k\ a_{g,k}(t).
$$

The load vector per unit ground acceleration is therefore

$$
\mathbf F_{0,k} = -\mathbf M\mathbf r_k.
$$

The modal participation factor is defined with the positive mass coupling,

$$
\Gamma_i^k = \boldsymbol\phi_i^T\mathbf M\mathbf r_k,
$$

so that

$$
\boldsymbol\phi_i^T\mathbf F_{0,k} = -\Gamma_i^k.
$$

This sign convention is used consistently in the residual-vector and stress formulas.

### 6.2 Stress

Stress is positive in tension. The stress vector is

$$
\boldsymbol\sigma =
\begin{bmatrix}
\sigma_{xx} & \sigma_{yy} & \sigma_{zz} &
\tau_{xy} & \tau_{yz} & \tau_{zx}
\end{bmatrix}^T.
$$

Shear components are ordered `xy`, `yz`, `zx`, matching the engineering strain order
$\gamma_{xy}$, $\gamma_{yz}$, $\gamma_{zx}$.

### 6.3 Residual vectors

The residual vector is the difference between the full static response and the
modal static response:

$$
\boldsymbol\psi_k =
\mathbf K^{-1}\mathbf F_{0,k} -
\sum_i \boldsymbol\phi_i
\frac{\boldsymbol\phi_i^T\mathbf F_{0,k}}{\omega_i^2}.
$$

It is added to the modal response with the same excitation time history. Its sign is
therefore the sign of the static response to $F_{0,k}$.

---

## 7. Path A stress policy

RandoliX supports one stress path:

1. CalculiX writes modal stresses for each requested mode.
2. RandoliX reads those modal stresses as a nodal field.
3. RandoliX combines them with the modal covariance matrix.
4. RandoliX writes 1σ stress components and a statistically consistent von Mises
   stress.

RandoliX does not implement shape functions, Gauss integration, or element stress
recovery. The element-level work is done by CalculiX.

Consequences:

- The supported element types are those for which CalculiX writes the required
  stress output.
- Nodal stress values are the values written by CalculiX, including its extrapolation
  and averaging behaviour. If the result file contains more than one value for the same
  node, RandoliX applies the documented duplicate-resolution policy defined in
  `doc/06_stress_and_displacement_results.md`; this is not a new element stress recovery.
- If modal stress output is missing, the stress result cannot be produced. The
  solver must fail with a clear instruction to rerun CalculiX with element stress
  output, unless the run explicitly requests displacement-only results.
- The residual stress contribution uses static CalculiX stress fields, not a new
  element recovery.

---

## 8. User-selectable results

Stress and displacement outputs are not unconditional.

The control deck selects:

- which stress components are written;
- whether von Mises is written;
- which displacement components and whether the displacement magnitude are written;
- whether acceleration or velocity PSD curves are written;
- which element sets define the PSD curve locations;
- which output formats are produced.

An output that is not requested is not computed and not written. This is a hard rule
because it controls memory, runtime, and file size.

---

## 9. PSD curves on element sets

A PSD curve is requested on an element set. The solver resolves the set to the unique
nodes that belong to its elements.

For each selected node and component, the solver writes:

- frequency in Hz;
- response PSD in the component's natural unit squared per Hz;
- cumulative RMS;
- optional peak frequency and peak value.

For acceleration, the response PSD is reported in `g²/Hz`. For displacement, it is
reported in the model length unit squared per Hz. For stress, it is reported in the
model stress unit squared per Hz.

If a node belongs to several elements in the set, it is written once. By default the
stress value is the nodal value from the CalculiX modal stress field. The optional `MEAN`
policy averages duplicate values for the same node; this is a duplicate-resolution rule,
not a new element stress recovery.

---

## 10. References

1. CalculiX CrunchiX User's Manual, current version. Especially the sections on
   `*FREQUENCY`, `*NODE FILE`, `*EL FILE`, matrix storage, and the `.frd` format.
2. Ansys Mechanical APDL Command Reference, `PSDCOM`.
3. Ansys Mechanical APDL Structural Analysis Guide, random vibration analysis.
4. A. Der Kiureghian, "A response spectrum method for random vibration analysis of
   MDF systems", Earthquake Engineering and Structural Dynamics, 1981.
5. S. O. Rice, "Mathematical analysis of random noise", Bell System Technical
   Journal, 1944–1945.
6. Intel oneMKL Developer Reference, PARDISO and DSS.
7. MUMPS User's Guide, out-of-core and parallel sparse direct solution.
8. PrePoMax documentation, CalculiX result import.
