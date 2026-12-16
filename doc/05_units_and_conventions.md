# 05 — Units and Conventions

This document defines the units, frequency conventions, sign conventions, and
statistical labels used by every RandoliX calculation. The formulas in the other core
documents assume these conventions.

---

## 1. Notation

The following symbols are used throughout the core documentation. A document may add
local symbols, but it must define them where they are introduced.

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $u$, $\mathbf u$ | Absolute displacement vector or field | `[L]` | $n_{dof}\times 1$ |
| $v$, $\mathbf v$ | Relative displacement with respect to a moving base | `[L]` | $n_{dof}\times 1$ |
| $\mathbf x$ | Position (spatial coordinate) | `[L]` | $3\times 1$ |
| $t$ | Time | `[T]` | scalar |
| $\boldsymbol\phi_i$ | Mass-normalized mode shape $i$ | `1/√[M]` | $n_{dof}\times 1$ |
| $\boldsymbol\Phi$ | Matrix whose columns are the retained mode shapes | `1/√[M]` | $n_{dof}\times n_m$ |
| $q_i$ | Modal coordinate of mode $i$ | `√[M]·[L]` | scalar |
| $\mathbf q$ | Vector of modal coordinates | `√[M]·[L]` | $n_m\times 1$ |
| $s$ | Residual static coordinate, equal to base acceleration $a_{g,k}$ | `[A]` | scalar |
| $\mathbf z$ | Generalized coordinate vector, dynamic modes plus residual coordinates | mixed | $n_z\times 1$ |
| $\omega_i$ | Undamped circular natural frequency | `1/[T]` | scalar |
| $f_i$ | Undamped natural frequency, $f_i = \omega_i/(2\pi)$ | `1/[T]` | scalar |
| $\lambda_i$ | Eigenvalue, $\lambda_i = \omega_i^2$ | `1/[T]²` | scalar |
| $\zeta_i$ | Modal damping ratio | – | scalar |
| $\mathbf M$, $\mathbf K$, $\mathbf C$ | Global mass, stiffness, and damping matrices | `[M]`, `[M]/[T]²`, `[M]/[T]` | $n_{dof}\times n_{dof}$ |
| $\mathbf r_k$ | Rigid-body influence vector for direction $k$ | – for translation, `[L]` for rotation | $n_{dof}\times 1$ |
| $\mathbf F_{0,k}$ | Load vector per unit ground acceleration | `[M]` | $n_{dof}\times 1$ |
| $a_{g,k}$ | Ground acceleration in direction $k$ | `[A]` | scalar |
| $d_{g,k}$ | Ground displacement in direction $k$ | `[L]` | scalar |
| $p_i$ | Modal force of mode $i$ | `[F]/√[M]` | scalar |
| $\Gamma_i^{k}$ | Modal participation factor of mode $i$ for influence vector $\mathbf r_k$ | `√[M]` for translation, `√[M]·[L]` for rotation | scalar |
| $H_i(\omega)$ | Complex frequency-response function of mode $i$ | `[T]²` | scalar |
| $S_a(f)$ | One-sided acceleration PSD as written in the control deck | `g²/[f]`, with $g$ in model units | scalar |
| $S_a^{\mathrm{phys}}(f)$ | Physical acceleration PSD, $S_a^{\mathrm{phys}} = g^2S_a$ | `[A]²/[f]` | scalar |
| $C_{ij}$ | Modal covariance matrix entry | varies with response | scalar |
| $\mathbf C_z$ | Generalized covariance matrix | varies with response | $n_z\times n_z$ |
| $\mathbf C_u$ | Displacement covariance matrix at a node or point | `[L]²` | $3\times 3$ |
| $\mathbf C_\sigma$ | Stress covariance matrix at a node or point | `[S]²` | $6\times 6$ |
| $\mathbf A$ | Response basis matrix, columns are basis vectors | varies with response | $n_y\times n_z$ |
| $\mathbf L$ | Lower-triangular covariance factor, $\mathbf C = \mathbf L\mathbf L^T$ | varies with response | $n_z\times n_z$ |
| $\boldsymbol\sigma$ | Stress vector $[\sigma_{xx}, \sigma_{yy}, \sigma_{zz}, \tau_{xy}, \tau_{yz}, \tau_{zx}]$ | `[S]` | $6\times 1$ |
| $\mathbf G$ | von Mises metric matrix, $\sigma_{\mathrm{vm}}^2 = \boldsymbol\sigma^T\mathbf G\boldsymbol\sigma$ | – | $6\times 6$ |
| $\sigma_{\mathrm{vm}}$ | von Mises equivalent stress | `[S]` | scalar |
| $\boldsymbol\psi_k$ | Residual vector for direction $k$ | `[T]²` | $n_{dof}\times 1$ |
| $\boldsymbol\sigma_{\mathrm{res},k}$ | Residual stress basis for direction $k$ | `[S]/[A]` | $6\times 1$ |
| $\mathbf Q_\sigma$ | Local-to-global stress transformation matrix | – | $6\times 6$ |
| $\mathbf T_\sigma(f)$ | Transfer matrix from input acceleration to stress components | `[S]/[A]` | $6\times 1$ |
| $\delta_{ij}$ | Kronecker delta | – | scalar |
| $\mathbf I$ | Identity matrix | – | $n_m\times n_m$ |
| $g$ | Standard gravity, expressed in model units | `[A]` | scalar |
| $n_m$ | Number of retained modes | – | scalar |
| $n_{dof}$ | Number of active degrees of freedom | – | scalar |
| $n_{\mathrm{res}}$ | Number of residual static coordinates | – | scalar |
| $n_z$ | $n_m + n_{\mathrm{res}}$ | – | scalar |

---

## 2. Unit system

RandoliX is unit-agnostic. It computes in one consistent model unit system, declared by
the control deck, and writes results in the same system. It does not convert to SI. The
generic unit symbols `[L]`, `[M]`, `[T]`, `[F]`, `[S]`, `[A]`, and `[f]` are defined
once in `doc/README.md`.

The unit system has no keyword of its own. It is implied by the model deck and by one
declaration in the control deck:

- Length, mass, and time units are the units of the CalculiX model. RandoliX reads
  coordinates, mode shapes, and stresses in those units and never rescales them.
- The physical scale of the input acceleration is fixed by the `*GRAVITY` keyword, which
  declares standard gravity in model length and time units.

A consistent system is fixed by the length, mass, and time units. Force and stress are
derived:

| Quantity | Unit |
|---|---|
| Length | `[L]` |
| Mass | `[M]` |
| Time | `[T]` |
| Force | `[F] = [M][L][T]⁻²` |
| Stress | `[S] = [M][L]⁻¹[T]⁻²` |
| Acceleration | `[A] = [L][T]⁻²` |
| Frequency | `[f] = [T]⁻¹` at boundaries and inside the transfer functions |
| PSD | physical unit squared per frequency unit, `[x]²/[f]` |

There is no separate force or stress unit declaration, and no consistency check between
declared units. Mixing quantities from two unit systems is an input error that RandoliX
cannot detect from the numbers alone; it is the user's responsibility to keep one
system.

The only physical constant in the calculation is standard gravity `g`. It is expressed
in the model length and time units and declared with `*GRAVITY`:

| Length unit | Time unit | `g` |
|---|---|---|
| `m` | `s` | 9.80665 |
| `mm` | `s` | 9806.65 |
| `in` | `s` | 386.0886 |

The value of `g` is independent of the mass unit. A model in millimetres that declares
`9.80665` instead of `9806.65` is off by a factor of `1000` in every acceleration
quantity.

---

## 3. Acceleration PSD

The primary input is acceleration PSD in **`g²/Hz`**, where `g` is standard gravity in
the model length and time units and `Hz` denotes `[f]`. The conversion to physical
acceleration PSD is

$$
S_a^{\mathrm{phys}}(f) = S_a(f)\ g^2,
$$

with $g$ in `[A]`. Here $S_a$ is the input value in `g²/Hz` exactly as written in the
control deck, and $S_a^{\mathrm{phys}}$ is the value used in every transfer and
covariance formula.

For a model whose length unit is millimetres, the same formula uses $g = 9806.65$, so
the physical acceleration PSD is $S_a(f)$ multiplied by $(9806.65)^2$.

The factor is `9806.65`, not `9.80665`, because the model length unit is millimetres.
The same factor applies to every acceleration-derived quantity, including the residual
scaling.

---

## 4. One-sided and two-sided PSD

RandoliX uses the one-sided PSD $S(f)$ for $f \ge 0$. For a real-valued stationary
process,

$$
\sigma^2 = \int_0^\infty S(f)\ df.
$$

If a two-sided PSD $S^{\mathrm{two}}(f)$ is used, the one-sided value for $f > 0$ is

$$
S(f) = 2 S_{\mathrm{two}}(f).
$$

All transfer-function and covariance formulas assume the one-sided convention unless
stated otherwise.

---

## 5. Frequency conversion

Transfer functions are written in angular frequency $\omega$. With $\omega = 2\pi f$,

$$
S(\omega) = \frac{S(f)}{2\pi},
\qquad
\int_0^\infty S(\omega)\ d\omega = \int_0^\infty S(f)\ df.
$$

The covariance integral may be written in either variable:

$$
C_{ij} =
\int_0^\infty
\mathrm{Re}\left[H_i(2\pi f)H_j^{\ast}(2\pi f)S_a^{\mathrm{phys}}(f)\right]\ df =
\int_0^\infty
\mathrm{Re}\left[H_i(\omega)H_j^{\ast}(\omega)S_a^{\mathrm{phys}}(\omega)\right]\ d\omega.
$$

Apply the conversion exactly once. A common error is to use $S(f)$ together with a
transfer function evaluated at $\omega$ and then also multiply by $2\pi$. That
double-counts the factor.

---

## 6. Real covariance

For real mode shapes, real stress bases, and a real physical process, the covariance
matrix is **real and symmetric**. The transfer product is complex, and the real part is
taken before integrating:

$$
C_{ij} =
\Gamma_i\Gamma_j
\int_0^\infty
\mathrm{Re}\left[
H_i(\omega)H_j^{\ast}(\omega)S_a^{\mathrm{phys}}(\omega)
\right]\ d\omega.
$$

The covariance of two real modal coordinates is real. The imaginary part of the
one-sided integral is not ignored by symmetry; the real-part operator is applied to the
integrand, because the imaginary part of $H_iH_j^{\ast}$ is odd in $\omega$ and vanishes
only over the two-sided axis.

Consequently, the covariance factor is a real Cholesky factor $\mathbf L$ with
$\mathbf C = \mathbf L\mathbf L^T$, and the block response is
$\mathbf Y = \mathbf A\mathbf L$ with $\mathbf C_y = \mathbf Y\mathbf Y^T$. Complex
Hermitian arithmetic is not required for the real-mode solver. It is only needed if
complex modes are introduced in a future extension.

---

## 7. Sign conventions

### 7.1 Base excitation

Let $\mathbf u$ be the absolute displacement and $\mathbf v$ the displacement relative
to a moving base. For a base translation in direction $k$ with ground acceleration
$a_{g,k}(t)$,

$$
\mathbf u(t) = \mathbf v(t) + \mathbf r_k\ d_{g,k}(t),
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

The modal coordinate then satisfies

$$
\ddot q_i + 2\zeta_i\omega_i\dot q_i + \omega_i^2 q_i =
-\Gamma_i^k\ a_{g,k}(t),
\qquad
q_i(\omega) = -\Gamma_i^k H_i(\omega)\ a_{g,k}(\omega).
$$

### 7.2 Stress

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

### 7.3 Residual vectors

The residual vector is the difference between the full static response and the modal
static response:

$$
\boldsymbol\psi_k =
\mathbf K^{-1}\mathbf F_{0,k} -
\sum_i \boldsymbol\phi_i
\frac{\boldsymbol\phi_i^T\mathbf F_{0,k}}{\omega_i^2} =
-\mathbf K^{-1}\mathbf M\mathbf r_k
+
\sum_i \boldsymbol\phi_i
\frac{\Gamma_i^k}{\omega_i^2}.
$$

It is added to the modal response with the same excitation time history. Its sign is
therefore the sign of the static response to $\mathbf F_{0,k}$.

The residual stress is

$$
\boldsymbol\sigma_{\mathrm{res},k} =
\boldsymbol\sigma_{\mathrm{st},k}
+
\sum_i
\boldsymbol\sigma_i
\frac{\Gamma_i^k}{\omega_i^2}.
$$

The static field $\boldsymbol\sigma_{\mathrm{st},k}$ must be generated for the same
load sign as $\mathbf F_{0,k}$. A base acceleration in $+x$ produces an inertial body
force in $-x$; the static field must follow that convention.

---

## 8. 1σ versus RMS

A component of a zero-mean Gaussian process has a standard deviation equal to its RMS
value. For displacement and stress components, the reported value is the 1σ value,
which is the square root of the corresponding covariance diagonal.

Two derived quantities are **not** Gaussian and are **not** reported as 1σ:

| Quantity | Definition | Label |
|---|---|---|
| Displacement magnitude | $\sqrt{\mathrm{tr}(\mathbf C_u)}$ | RMS |
| von Mises stress | $\sqrt{\mathrm{tr}(\mathbf G\mathbf C_\sigma)}$ | RMS |

For a non-negative quantity $y$, the RMS value is
$\sqrt{\mathbb E[y^2]}$, which is larger than the standard deviation whenever
$\mathbb E[y] > 0$. Do not call these values 1σ. Do not apply a Gaussian peak factor to
them without a documented approximation and a warning.

---

## 9. Static field unit bridge

The modal residual formula is written for a load $\mathbf F_{0,k}$ per unit base
acceleration in model units. The static CalculiX stress field may be generated for 1 g
instead. The conversion must be explicit.

Let $\boldsymbol\sigma_{\mathrm{st},k}^{g}$ be the static stress per 1 g and
$\boldsymbol\sigma_{\mathrm{st},k}^{[A]}$ the static stress per unit base acceleration.
Then

$$
\boldsymbol\sigma_{\mathrm{st},k}^{[A]} =
\frac{1}{g}\ \boldsymbol\sigma_{\mathrm{st},k}^{g},
$$

with $g$ in `[A]`.

The residual stress per unit base acceleration is therefore

$$
\boldsymbol\sigma_{\mathrm{res},k}^{[A]} =
\frac{1}{g}\ \boldsymbol\sigma_{\mathrm{st},k}^{g}
+
\sum_i
\boldsymbol\sigma_i
\frac{\Gamma_i^k}{\omega_i^2}.
$$

The result is expressed per unit base acceleration.

For a model in millimetres, use $g = 9806.65$. If the input PSD is in `g²/Hz`, convert
it with the same $g$ before forming the covariance. Do not mix a per-g static field
with a per-acceleration-unit modal term.

The same rule applies to the residual displacement: the solved residual vector is per
unit base acceleration. If a static displacement field is used for verification,
convert it in the same way.

---

## 10. Coordinate systems

Version 1.0 supports global stress components. The result metadata states that the
values are global.

If a CalculiX result stores local stress components, the reader transforms them to
global before combination using the orientation data from the model deck. The
transformation is

$$
\boldsymbol\sigma_{\mathrm{global}} =
\mathbf Q_\sigma
\boldsymbol\sigma_{\mathrm{local}}.
$$

Mixing global and local components within one combination is a fatal error. If the
local frame cannot be determined, the run stops.

Displacements are always reported in global coordinates.

---

## 11. Units of result quantities

The declared model unit system and the unit of every written quantity are stated with
the result. In the generic unit symbols of `doc/README.md`, the following units apply:

| Quantity | Unit |
|---|---|
| Acceleration PSD | `g²/[f]`, with `g` in model units |
| Displacement PSD | `[L]²/[f]` |
| Velocity PSD | `([L]/[T])²/[f]` |
| Stress PSD | `[S]²/[f]` |
| Acceleration RMS | `g`, with `g` in model units |
| Displacement RMS or 1σ | `[L]` |
| Stress RMS or 1σ | `[S]` |

The written label uses the concrete unit name of the declared system. The concrete
file layout of a result is defined when the corresponding writer exists. Until then
this document defines only the quantity and its unit.

---

## 12. References

1. CalculiX CrunchiX User's Manual, `*FREQUENCY`, `*NODE FILE`, `*EL FILE`, `.frd`
   format, and matrix storage.
2. Ansys Mechanical APDL Command Reference, `PSDCOM`.
3. Ansys Mechanical APDL Structural Analysis Guide, random vibration analysis.
4. A. Der Kiureghian, "A response spectrum method for random vibration analysis of
   MDF systems", Earthquake Engineering and Structural Dynamics, 1981.
5. S. O. Rice, "Mathematical analysis of random noise", Bell System Technical
   Journal, 1944–1945.
6. PrePoMax documentation, CalculiX result import.
