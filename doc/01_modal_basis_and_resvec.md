# 01 — Modal Basis and Residual Vectors

This document defines the modal basis that RandoliX imports from CalculiX, the
normalization that makes the modal covariance formulas valid, the participation
factors that drive base excitation, and the residual-vector correction for truncated
modes.

RandoliX does not solve the eigenproblem. CalculiX does. RandoliX reads the modes,
checks their normalization, and uses them as a basis.

The residual-vector correction is optional and is disabled by default. It is applied
when the user enables it in the control deck. When it is enabled and the required
CalculiX data are available, it is applied to both displacement and stress results.
When it is enabled but the data are missing, the run fails or explicitly downgrades
with a warning, according to the control deck.

---

## 1. Generalized eigenvalue problem

For the undamped free vibration of the constrained structure,

$$
\mathbf M\ddot{\mathbf u} + \mathbf K\mathbf u = \mathbf 0.
$$

With the harmonic ansatz $\mathbf u(t) = \boldsymbol\phi e^{i\omega t}$,

$$
\left(\mathbf K - \omega^2\mathbf M\right)\boldsymbol\phi = \mathbf 0.
$$

The generalized eigenvalue problem is

$$
\mathbf K\boldsymbol\phi_i =
\omega_i^2\mathbf M\boldsymbol\phi_i,
\qquad i = 1,\ldots,n_m.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf M$ | Constrained global mass matrix | `[M]` | $n_{dof}\times n_{dof}$ |
| $\mathbf K$ | Constrained global stiffness matrix | `[M]/[T]²` | $n_{dof}\times n_{dof}$ |
| $\mathbf u(t)$ | Displacement vector of the active degrees of freedom | `[L]` | $n_{dof}\times 1$ |
| $\boldsymbol\phi_i$ | Eigenvector (mode shape) of mode $i$ | `1/√[M]` | $n_{dof}\times 1$ |
| $\mathbf x$ | Position (spatial coordinate) | `[L]` | $3\times 1$ |
| $\omega_i$ | Undamped circular frequency | `1/[T]` | scalar |
| $f_i$ | Undamped natural frequency, $f_i = \omega_i/(2\pi)$ | `1/[T]` | scalar |
| $\lambda_i$ | Eigenvalue, $\lambda_i = \omega_i^2$ | `1/[T]²` | scalar |
| $t$ | Time | `[T]` | scalar |
| $i$ | Imaginary unit, $i^2 = -1$ | – | scalar |
| $\delta_{ij}$ | Kronecker delta, one for $i = j$ and zero otherwise | – | scalar |
| $\mathbf I$ | Identity matrix | – | $n_m\times n_m$ |
| $n_{dof}$ | Number of active (free) degrees of freedom | – | scalar |
| $n_m$ | Number of retained modes | – | scalar |

The eigenvalues are $\lambda_i = \omega_i^{2}$. For a stable structure with positive
definite stiffness, $\lambda_i > 0$.

The letter $i$ denotes the imaginary unit in complex expressions and a mode index in
subscripts; its position disambiguates the two uses.

CalculiX stores frequencies and mode shapes in its result files. RandoliX does not
solve this eigenproblem. It reads the modes, checks their normalization, and uses them
as a basis.

---

## 2. Mass normalization

CalculiX normalizes every eigenvector with respect to the mass matrix:

$$
\boldsymbol\phi_i^T\mathbf M\boldsymbol\phi_j = \delta_{ij},
\qquad
\boldsymbol\Phi^T\mathbf M\boldsymbol\Phi = \mathbf I.
$$

It does **not** enforce $\boldsymbol\Phi^T\boldsymbol\Phi = \mathbf I$. The Euclidean
length of a mode shape is not one. Here $\boldsymbol\Phi$ is the $n_{dof}\times n_m$
matrix whose columns are the retained mode shapes, and $\mathbf I$ is the
$n_m\times n_m$ identity matrix.

The stiffness orthogonality follows from the eigenproblem:

$$
\boldsymbol\phi_i^T\mathbf K\boldsymbol\phi_j =
\omega_i^2\delta_{ij}.
$$

Because CalculiX always writes mass-normalized modes, the normalization check is a
consistency check, not a required correction. If a mode shape is imported from another
source, or if a file is suspected to be rescaled, the mass-normalized shape is

$$
\boldsymbol\phi_i^{\mathrm{norm}} =
\frac{\boldsymbol\phi_i}{\sqrt{\boldsymbol\phi_i^T\mathbf M\boldsymbol\phi_i}}.
$$

A mode with non-positive generalized mass is invalid.

### 2.1 Consistency with modal stresses

If CalculiX writes modal stresses $\boldsymbol\sigma_i$ from the same eigenvectors,
those stresses inherit the same normalization:

$$
\boldsymbol\sigma_i = \mathbf D\mathbf B\boldsymbol\phi_i.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf D$ | Material (constitutive) matrix | `[S]` | $6\times 6$ |
| $\mathbf B$ | Strain-displacement matrix at the stress point | `1/[L]` | $6\times n_{dof}$ |
| $\boldsymbol\sigma_i$ | Modal stress vector of mode $i$ | `[S]` | $6\times 1$ |
| $\mathbf D\mathbf B$ | Stress-displacement operator | `[S]/[L]` | $6\times n_{dof}$ |

There is no separate stress normalization. If $\boldsymbol\phi_i$ is scaled by $c$,
then $\boldsymbol\sigma_i$ is scaled by $c$. The physical product
$\boldsymbol\sigma_i q_i$ is invariant when $q_i$ is scaled by $1/c$.

The rule is: use one normalization and one mode set for displacement and stress. Do
not combine mass-normalized displacements with differently scaled stresses.

Equation $\boldsymbol\sigma_i = \mathbf D\mathbf B\boldsymbol\phi_i$ explains the
origin of the modal stress. RandoliX never evaluates it; the modal stresses are read
from the CalculiX result file.

---

## 3. Modal transformation

The displacement is expanded in the retained modes:

$$
\mathbf u(\mathbf x,t)
\approx
\sum_{i=1}^{n_m}
\boldsymbol\phi_i(\mathbf x)\ q_i(t) =
\boldsymbol\Phi(\mathbf x)\ \mathbf q(t).
$$

Substituting into the equation of motion and premultiplying by
$\boldsymbol\Phi^{T}$ gives

$$
\ddot{\mathbf q}
+
\boldsymbol\Phi^T\mathbf C\boldsymbol\Phi\ \dot{\mathbf q}
+
\boldsymbol\Omega^2\mathbf q =
\boldsymbol\Phi^T\mathbf f(t),
$$

where

$$
\boldsymbol\Omega^2 = \mathrm{diag}(\omega_1^2,\ldots,\omega_{n_m}^2).
$$

For proportional damping, the modal damping matrix is diagonal:

$$
\boldsymbol\Phi^T\mathbf C\boldsymbol\Phi =
\mathrm{diag}(2\zeta_1\omega_1,\ldots,2\zeta_{n_m}\omega_{n_m}).
$$

Each modal coordinate then satisfies

$$
\ddot q_i + 2\zeta_i\omega_i\dot q_i + \omega_i^2 q_i = p_i(t),
\qquad
p_i(t) = \boldsymbol\phi_i^T\mathbf f(t).
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf q(t)$ | Vector of modal coordinates | `√[M]·[L]` | $n_m\times 1$ |
| $\mathbf f(t)$ | External force vector on the active DOF | `[F]` | $n_{dof}\times 1$ |
| $\mathbf C$ | Viscous damping matrix | `[M]/[T]` | $n_{dof}\times n_{dof}$ |
| $\boldsymbol\Omega^2$ | Diagonal matrix of squared circular frequencies | `1/[T]²` | $n_m\times n_m$ |
| $\zeta_i$ | Modal damping ratio of mode $i$ | – | scalar |
| $q_i(t)$ | Modal coordinate of mode $i$ | `√[M]·[L]` | scalar |
| $p_i(t)$ | Modal force of mode $i$ | `[F]/√[M]` | scalar |

---

## 4. Participation factors and effective mass

### 4.1 Influence vector

For a rigid-body base translation in direction $k$, the influence vector
$\mathbf r_k$ is the unit rigid-body translation field in that direction. For a
structure whose supports move together, it is one at every active translation degree
of freedom in that direction and zero in the other directions. For a rotation,
$\mathbf r_k$ is the corresponding rigid-body rotation field.

The three translation directions are

$$
\mathbf r_x,\quad \mathbf r_y,\quad \mathbf r_z.
$$

For an arbitrary unit direction $\mathbf n = (n_x,n_y,n_z)$, the influence vector is
the linear combination

$$
\mathbf r_n = n_x\mathbf r_x + n_y\mathbf r_y + n_z\mathbf r_z.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf n$ | Unit direction vector | – | $3\times 1$ |
| $n_x,n_y,n_z$ | Direction cosines of $\mathbf n$ | – | scalar |
| $\mathbf r_n$ | Influence vector for direction $\mathbf n$ | – for translation, `[L]` for rotation | $n_{dof}\times 1$ |

The same linearity holds for every quantity derived linearly from the influence
vector, in particular the participation factor, the residual vector, and the residual
stress.

The influence vector is a column vector with $n_{dof}$ entries. The same is true for
every other displacement vector in this document.

### 4.2 Participation factor

$$
\Gamma_i^k = \boldsymbol\phi_i^T\mathbf M\mathbf r_k.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\Gamma_i^{k}$ | Participation factor of mode $i$ for influence vector $k$ | `√[M]` for translation, `√[M]·[L]` for rotation | scalar |
| $\mathbf r_k$ | Influence vector | – for translation, `[L]` for rotation | $n_{dof}\times 1$ |
| $\mathbf M$ | Mass matrix | `[M]` | $n_{dof}\times n_{dof}$ |
| $\boldsymbol\phi_i$ | Mass-normalized mode shape of mode $i$ | `1/√[M]` | $n_{dof}\times 1$ |

Because $\boldsymbol\phi_i$ is mass-normalized,
$\boldsymbol\phi_i^{T}\mathbf M\boldsymbol\phi_i = 1$, and $\Gamma_i^{k}$ has units of
the square root of mass. Its square is the effective modal mass, which has units of
mass.

For an arbitrary direction $\mathbf n$,

$$
\Gamma_i^{n} = \mathbf n\cdot
\begin{bmatrix}
\Gamma_i^{x} & \Gamma_i^{y} & \Gamma_i^{z}
\end{bmatrix}^T.
$$

CalculiX writes the participation factors for the six rigid-body directions to the
`.dat` file. For the three translations they are exactly the $\Gamma_i^{k}$ defined
here. RandoliX may read them directly. If they are missing, it computes them from the
mode shapes and the mass matrix.

### 4.3 Effective modal mass

For a translation direction,

$$
m_{\mathrm{eff},i}^k = \left(\Gamma_i^k\right)^2.
$$

The generalized mass of the influence vector is

$$
m_{\mathrm{tot}}^k = \mathbf r_k^T\mathbf M\mathbf r_k.
$$

For an unconstrained structure with a unit rigid-body translation, this equals the
total physical mass. For a fixed-base modal analysis, it is the participating mass of
the active free degrees of freedom for that influence vector; the prescribed support
degrees of freedom are not part of the free modal basis.

The retained effective mass fraction is

$$
\eta^k = \frac{\sum_{i=1}^{n_m} m_{\mathrm{eff},i}^k}{m_{\mathrm{tot}}^k}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $m_{\mathrm{eff},i}^k$ | Effective modal mass of mode $i$ for direction $k$ | `[M]` | scalar |
| $m_{\mathrm{tot}}^k$ | Generalized mass of the influence vector $\mathbf r_k$ | `[M]` | scalar |
| $\eta^k$ | Retained effective mass fraction for direction $k$ | – | scalar |

For a complete modal basis, the sum over all modes approaches $m_{\mathrm{tot}}$ for
the same influence vector. A truncated basis leaves a missing-mass fraction.

### 4.4 Missing mass

The missing mass fraction is

$$
\eta_{\mathrm{miss}}^k = 1 - \eta^k.
$$

A low $\eta^{k}$ means the retained modes do not represent the rigid-body inertia in
that direction well. This is a warning sign for modal truncation. RESVEC addresses the
static part of the missing response but not the dynamic part of the omitted modes.

---

## 5. Base excitation

Let $\mathbf u$ be absolute displacement and $\mathbf v$ the displacement relative to
the moving base:

$$
\mathbf u(t) = \mathbf v(t) + \mathbf r_k\ d_{g,k}(t),
\qquad
\ddot{\mathbf u}(t) = \ddot{\mathbf v}(t) + \mathbf r_k\ a_{g,k}(t).
$$

The equation for relative motion is

$$
\mathbf M\ddot{\mathbf v}
+
\mathbf C\dot{\mathbf v}
+
\mathbf K\mathbf v =
-\mathbf M\mathbf r_k\ a_{g,k}(t).
$$

The load vector per unit ground acceleration is

$$
\mathbf F_{0,k} = -\mathbf M\mathbf r_k.
$$

The modal force is

$$
p_i^k(t) =
\boldsymbol\phi_i^T\mathbf F_{0,k}\ a_{g,k}(t) =
-\Gamma_i^k\ a_{g,k}(t).
$$

Hence

$$
\ddot q_i + 2\zeta_i\omega_i\dot q_i + \omega_i^2 q_i =
-\Gamma_i^k\ a_{g,k}(t).
$$

For multiple simultaneous directional inputs $k = 1,\ldots,n_{\mathrm{in}}$ at the
same base,

$$
\ddot q_i + 2\zeta_i\omega_i\dot q_i + \omega_i^2 q_i =
-\sum_{k=1}^{n_{\mathrm{in}}}\Gamma_i^k\ a_{g,k}(t).
$$

The directional inputs $k$ are the global axes or an arbitrary set of unit
directions. The influence vectors are the corresponding rigid-body fields; no static
support solve is involved.

This sign convention is used throughout. PSD quantities are quadratic in the response,
so the overall sign cancels, but the residual-vector formulas depend on it.

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf u(t)$ | Absolute displacement | `[L]` | $n_{dof}\times 1$ |
| $\mathbf v(t)$ | Displacement relative to the moving base | `[L]` | $n_{dof}\times 1$ |
| $\mathbf r_k$ | Influence vector of direction $k$ | – for translation, `[L]` for rotation | $n_{dof}\times 1$ |
| $d_{g,k}(t)$ | Ground displacement in direction $k$ | `[L]` | scalar |
| $a_{g,k}(t)$ | Ground acceleration in direction $k$ | `[A]` | scalar |
| $\mathbf F_{0,k}$ | Load vector per unit ground acceleration | `[M]` | $n_{dof}\times 1$ |
| $p_i^k(t)$ | Modal force of mode $i$ from input $k$ | `[F]/√[M]` | scalar |
| $n_{\mathrm{in}}$ | Number of simultaneous directional inputs | – | scalar |

---

## 6. Damping

### 6.1 Modal damping ratio

The default is a constant modal damping ratio $\zeta$ for all modes, or a per-mode
table. The modal equation is

$$
\ddot q_i + 2\zeta_i\omega_i\dot q_i + \omega_i^2 q_i = p_i(t).
$$

### 6.2 Rayleigh damping

$$
\mathbf C = \alpha\mathbf M + \beta\mathbf K,
\qquad
\zeta_i = \frac{\alpha}{2\omega_i} + \frac{\beta\omega_i}{2}.
$$

The coefficients $\alpha$ and $\beta$ may be derived from two target frequencies and
damping ratios:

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

| Symbol | Meaning | Unit |
|---|---|---|
| $\alpha$ | Mass-proportional Rayleigh coefficient | `1/[T]` |
| $\beta$ | Stiffness-proportional Rayleigh coefficient | `[T]` |
| $\zeta_i$ | Modal damping ratio of mode $i$ | – |
| $\omega_i$ | Circular natural frequency of mode $i$ | `1/[T]` |

The 2×2 coefficient matrix is non-singular when $\omega_1 \ne \omega_2$. The
coefficient vector and the damping-ratio vector are both $2\times 1$.

### 6.3 Non-proportional damping

Full non-proportional damping produces complex modes and a non-diagonal modal damping
matrix. That is outside the current scope. RandoliX assumes proportional or modal
damping. If the imported modal damping matrix cannot be diagonalized, the run fails
with a clear message rather than silently dropping off-diagonal terms.

---

## 7. Modal truncation

A finite modal basis omits modes above the requested frequency or mode count. The
truncation has two consequences:

1. The dynamic response of omitted modes is missing.
2. The static flexibility of omitted modes is missing.

RESVEC corrects the second consequence. It does not recover the dynamic response of
omitted modes.

The retained mode count is chosen using at least one of:

- a frequency cutoff well above the highest excitation frequency;
- a target effective mass fraction per excitation direction;
- a fixed count for a parameter study;
- an explicit list of modes.

The control deck records the chosen criterion and the achieved effective mass. The
solver reports both.

---

## 8. Residual vector derivation

### 8.1 Static response

For excitation direction $k$, the static response to a unit ground acceleration is

$$
\mathbf u_{\mathrm{stat},k} =
\mathbf K^{-1}\mathbf F_{0,k} =
-\mathbf K^{-1}\mathbf M\mathbf r_k.
$$

This is a constrained static solve. The stiffness matrix includes the support
conditions used in the modal analysis.

### 8.2 Modal static response

The static part represented by the retained modes is

$$
\mathbf u_{\mathrm{mod},k} =
\sum_{i=1}^{n_m}
\boldsymbol\phi_i
\frac{\boldsymbol\phi_i^T\mathbf F_{0,k}}{\omega_i^2} =
-\sum_{i=1}^{n_m}
\boldsymbol\phi_i
\frac{\Gamma_i^k}{\omega_i^2}.
$$

The second equality uses
$\boldsymbol\phi_i^{T}\mathbf F_{0,k} = -\Gamma_i^{k}$.

### 8.3 Residual vector

$$
\boldsymbol\psi_k =
\mathbf u_{\mathrm{stat},k} -
\mathbf u_{\mathrm{mod},k} =
-\mathbf K^{-1}\mathbf M\mathbf r_k
+
\sum_{i=1}^{n_m}
\boldsymbol\phi_i
\frac{\Gamma_i^k}{\omega_i^2}.
$$

The residual vector is a displacement field per unit ground acceleration. Its unit is
`[L]/[A] = [T]²` if $\mathbf r_k$ is a unit translation. Unit handling is defined in
`doc/05_units_and_conventions.md`.

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\mathbf u_{\mathrm{stat},k}$ | Full static displacement per unit ground acceleration | `[T]²` | $n_{dof}\times 1$ |
| $\mathbf u_{\mathrm{mod},k}$ | Static displacement represented by the retained modes | `[T]²` | $n_{dof}\times 1$ |
| $\boldsymbol\psi_k$ | Residual vector per unit ground acceleration | `[T]²` | $n_{dof}\times 1$ |

Because the residual is linear in the influence vector, the residual for an arbitrary
direction $\mathbf n$ is

$$
\boldsymbol\psi_n =
n_x\boldsymbol\psi_x +
n_y\boldsymbol\psi_y +
n_z\boldsymbol\psi_z.
$$

### 8.4 Response with residual correction

The relative displacement is

$$
\mathbf v(\mathbf x,t) =
\sum_{i=1}^{n_m}
\boldsymbol\phi_i(\mathbf x)\ q_i(t)
+
\sum_{k=1}^{n_{\mathrm{in}}}
\boldsymbol\psi_k(\mathbf x)\ a_{g,k}(t).
$$

For a single input, this is the modal dynamic part plus a quasi-static residual part.

In the frequency domain, the residual has the transfer function

$$
H_{\psi,k}(\omega) = 1,
$$

because it is multiplied directly by the base acceleration. The modal transfer
function is

$$
H_i(\omega) =
\frac{1}{\omega_i^2-\omega^2+2i\zeta_i\omega_i\omega}.
$$

| Symbol | Meaning | Unit |
|---|---|---|
| $H_{\psi,k}(\omega)$ | Transfer function of the residual basis vector | – (dimensionless) |
| $H_i(\omega)$ | Transfer function of modal coordinate $i$ | `[T]²` |

Thus

$$
\mathbf v(\mathbf x,\omega) =
\left[
-\sum_{i=1}^{n_m}
\boldsymbol\phi_i(\mathbf x)\Gamma_i^k H_i(\omega)
+
\boldsymbol\psi_k(\mathbf x)
\right]
a_{g,k}(\omega).
$$

### 8.5 Orthogonality

In exact arithmetic, the residual vector is orthogonal to the retained modes in both
the mass and stiffness inner products:

$$
\boldsymbol\Phi^T\mathbf M\boldsymbol\psi_k = \mathbf 0,
\qquad
\boldsymbol\Phi^T\mathbf K\boldsymbol\psi_k = \mathbf 0.
$$

Proof sketch: using $\mathbf K\boldsymbol\phi_i = \omega_i^{2}\mathbf M\boldsymbol\phi_i$,

$$
\boldsymbol\phi_i^T\mathbf M\mathbf K^{-1}\mathbf F_{0,k} =
\frac{\boldsymbol\phi_i^T\mathbf F_{0,k}}{\omega_i^2},
$$

so the modal projection of $\mathbf u_{\mathrm{stat},k}$ cancels the modal static part.
The stiffness orthogonality follows from
$\mathbf K\boldsymbol\psi_k =
\mathbf F_{0,k} - \mathbf M\boldsymbol\Phi\boldsymbol\Phi^{T}\mathbf F_{0,k}$.

After a numerical solve, re-orthogonalize:

$$
\boldsymbol\psi_k
\leftarrow
\boldsymbol\psi_k -
\boldsymbol\Phi
\left(\boldsymbol\Phi^T\mathbf M\boldsymbol\psi_k\right).
$$

Because $\mathbf K\boldsymbol\phi_i = \omega_i^{2}\mathbf M\boldsymbol\phi_i$, the
mass-orthogonality correction also removes the stiffness projection. Record the norm
of the correction. A large correction indicates an inaccurate solve or inconsistent
constraints.

### 8.6 Alternative residual solve

Instead of solving for $\mathbf u_{\mathrm{stat},k}$ and subtracting the modal part,
solve directly for the residual load:

$$
\mathbf K\boldsymbol\psi_k =
\mathbf F_{0,k} -
\mathbf M\boldsymbol\Phi
\left(\boldsymbol\Phi^T\mathbf F_{0,k}\right).
$$

This avoids subtracting two large, nearly equal vectors and is often more accurate.
Both formulations are mathematically equivalent.

---

## 9. Residual stress

The residual vector is a displacement field. Its stress cannot be recovered inside
RandoliX because element stress recovery is out of scope. The residual stress is
therefore obtained from a **static CalculiX stress field** for the same unit base
acceleration:

$$
\boldsymbol\sigma_{\mathrm{st},k} =
\text{static stress for } \mathbf F_{0,k}.
$$

The modal static stress is

$$
\boldsymbol\sigma_{\mathrm{mod},k} =
\sum_{i=1}^{n_m}
\boldsymbol\sigma_i
\frac{\boldsymbol\phi_i^T\mathbf F_{0,k}}{\omega_i^2} =
-\sum_{i=1}^{n_m}
\boldsymbol\sigma_i
\frac{\Gamma_i^k}{\omega_i^2}.
$$

The residual stress is

$$
\boldsymbol\sigma_{\mathrm{res},k} =
\boldsymbol\sigma_{\mathrm{st},k} -
\boldsymbol\sigma_{\mathrm{mod},k} =
\boldsymbol\sigma_{\mathrm{st},k}
+
\sum_{i=1}^{n_m}
\boldsymbol\sigma_i
\frac{\Gamma_i^k}{\omega_i^2}.
$$

The total stress response is

$$
\boldsymbol\sigma(\mathbf x,t) =
\sum_{i=1}^{n_m}
\boldsymbol\sigma_i(\mathbf x)\ q_i(t)
+
\sum_{k=1}^{n_{\mathrm{in}}}
\boldsymbol\sigma_{\mathrm{res},k}(\mathbf x)\ a_{g,k}(t).
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $\boldsymbol\sigma_{\mathrm{st},k}$ | Static stress field for the load $\mathbf F_{0,k}$ | `[S]/[A]` | $6\times 1$ per point |
| $\boldsymbol\sigma_{\mathrm{mod},k}$ | Static stress represented by the retained modes | `[S]/[A]` | $6\times 1$ per point |
| $\boldsymbol\sigma_{\mathrm{res},k}$ | Residual stress basis | `[S]/[A]` | $6\times 1$ per point |
| $\boldsymbol\sigma_i$ | Modal stress vector of mode $i$ | `[S]` | $6\times 1$ per point |
| $a_{\mathrm{ref}}$ | Reference acceleration of the static field | `[A]`, or `g` in model units | scalar |

For an arbitrary direction $\mathbf n$,

$$
\boldsymbol\sigma_{\mathrm{res},n} =
n_x\boldsymbol\sigma_{\mathrm{res},x} +
n_y\boldsymbol\sigma_{\mathrm{res},y} +
n_z\boldsymbol\sigma_{\mathrm{res},z}.
$$

### 9.1 Unit acceleration convention

The static stress field must be generated for a known reference acceleration
$a_{\mathrm{ref}}$. Two conventions are allowed:

| Convention | Static CalculiX load | Input PSD unit | Residual scale |
|---|---|---|---|
| Gravity-based | 1 g in direction $k$ | `g²/Hz` | per 1 g |
| Model-based | 1 `[A]` in direction $k$ | physical `[A]²/[f]` | per 1 `[A]` |

The control deck declares which convention was used. Mixing them is a fatal input
error. The recommended convention is gravity-based, because the primary PSD input is
in `g²/Hz`. The explicit conversion between the two conventions is defined in
`doc/05_units_and_conventions.md`.

### 9.2 Missing static stress fields

If RESVEC is requested for displacement only, static stress fields are not needed. If
stress output is requested together with stress RESVEC and the static fields are
missing:

- the default is a fatal error with the CalculiX recipe;
- an explicitly declared downgrade to displacement-only residual correction may
  continue with a warning and a reported estimate of the omitted residual
  contribution.

The downgrade is visible in the result summary and the output manifest.

---

## 10. RESVEC algorithm

1. Read the modal basis and verify mass normalization.
2. Read the constrained $\mathbf K$ and $\mathbf M$ from the CalculiX `.eig` file, or
   from the `.sti`/`.mas` pair with its `.dof` map.
3. Read the participation factors from `.dat`. If they are missing, compute them from
   the mode shapes and the mass matrix.
4. Compute the residual vectors for the global axes $\mathbf X, \mathbf Y, \mathbf Z$
   and, if requested, the rigid-body rotations.
5. Factorize the constrained $\mathbf K$ with the selected sparse solver.
6. For each axis, solve for $\mathbf u_{\mathrm{stat},k}$ or directly for
   $\boldsymbol\psi_k$.
7. Subtract the modal static part and re-orthogonalize.
8. If stress RESVEC is requested, read the static stress field
   $\boldsymbol\sigma_{\mathrm{st},k}$ and compute $\boldsymbol\sigma_{\mathrm{res},k}$.
9. Store $\boldsymbol\psi_k$ and $\boldsymbol\sigma_{\mathrm{res},k}$ in the modal
   cache as static basis vectors with unit transfer.
10. Combine the axis results linearly for an arbitrary excitation direction.
11. Report residual norms, solve times, memory, and the residual contribution to the
    response variance.

The static basis vectors are not mass-normalized. They are used directly with the
declared model units, and their generalized coordinate is the base acceleration
$a_{g,k}(t)$.

Only the three translation axes and, optionally, the three rotations are required.
An arbitrary direction is a linear combination of these axis results, so the solver
does not need a separate static solve per user direction.

---

## 11. References

1. CalculiX CrunchiX User's Manual, `*FREQUENCY`, `STORAGE=YES`,
   `SOLVER=MATRIXSTORAGE`, `.eig`, `.sti`, `.mas`, `.dof`.
2. Ansys Mechanical APDL, residual vector and mode combination documentation.
3. Bathe, *Finite Element Procedures*, modal superposition and truncation.
4. Craig and Bampton, "Coupling of substructures for dynamic analyses", AIAA Journal,
   1968.
5. Der Kiureghian, "A response spectrum method for random vibration analysis of MDF
   systems", 1981.
