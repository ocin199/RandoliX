# 02 — Modal Analysis and Residual Vectors

This document defines the modal basis that RandoliX imports from CalculiX, the
normalization that makes the modal covariance formulas valid, the participation
factors that drive base excitation, and the residual-vector correction for truncated
modes.

The residual-vector correction is optional and is disabled by default. It is applied when
the user enables it in the control deck. When it is enabled and the required CalculiX
data are available, it is applied to both displacement and stress results. When it is
enabled but the data are missing, the run must fail or explicitly downgrade with a
warning, according to the control deck.

---

## 1. Generalized eigenvalue problem

For the undamped free vibration of the constrained structure,

$$
\mathbf M\ddot{\mathbf u} + \mathbf K\mathbf u = \mathbf 0.
$$

With the harmonic ansatz $u(t) = \varphi e^{i\omega t}$,

$$
\left(\mathbf K - \omega^2\mathbf M\right)\boldsymbol\phi = \mathbf 0.
$$

The generalized eigenvalue problem is

$$
\mathbf K\boldsymbol\phi_i =
\omega_i^2\mathbf M\boldsymbol\phi_i,
\qquad i = 1,\ldots,n_m.
$$

| Symbol | Meaning | Unit |
|---|---|---|
| $K$ | Constrained global stiffness matrix | N/m |
| $M$ | Global mass matrix | kg |
| $\varphi_i$ | Eigenvector (mode shape) | 1/√kg |
| $\omega_i$ | Undamped circular frequency | rad/s |
| $f_i$ | Undamped natural frequency, $f_i = \omega_i/(2\pi)$ | Hz |
| $n_m$ | Number of retained modes | – |

The eigenvalues are $\lambda_i = \omega_i^{2}$. For a stable structure with positive definite
stiffness, $\lambda_i > 0$.

CalculiX stores frequencies and mode shapes in its result files. RandoliX does not
solve this eigenproblem. It reads the modes, checks their normalization, and uses them
as a basis.

---

## 2. Mass normalization

CalculiX normalizes eigenvectors with respect to the mass matrix:

$$
\boldsymbol\phi_i^T\mathbf M\boldsymbol\phi_j = \delta_{ij},
\qquad
\boldsymbol\Phi^T\mathbf M\boldsymbol\Phi = \mathbf I.
$$

It does **not** generally enforce $\Phi^{T} \Phi = I$. The Euclidean length of a mode shape is
not one.

The stiffness orthogonality follows from the eigenproblem:

$$
\boldsymbol\phi_i^T\mathbf K\boldsymbol\phi_j =
\omega_i^2\delta_{ij}.
$$

### 2.1 Normalization check

If a mode shape is imported with an unknown scale $c_i$, the mass-normalized shape is

$$
\boldsymbol\phi_i^{\mathrm{norm}} =
\frac{\boldsymbol\phi_i}{\sqrt{\boldsymbol\phi_i^T\mathbf M\boldsymbol\phi_i}}.
$$

The check must be performed before participation factors or residual vectors are
computed. A mode with non-positive generalized mass is invalid.

### 2.2 Consistency with modal stresses

If CalculiX writes modal stresses $\sigma_i$ from the same eigenvectors, those stresses
inherit the same normalization:

$$
\boldsymbol\sigma_i = \mathbf D\mathbf B\boldsymbol\phi_i.
$$

There is no separate stress normalization. If $\varphi_i$ is scaled by $c$, then $\sigma_i$ is
scaled by $c$. The physical product $\sigma_i q_i$ is invariant when $q_i$ is scaled by
$1/c$.

The important rule is: use one normalization and one mode set for displacement and
stress. Do not combine mass-normalized displacements with differently scaled stresses.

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

Substituting into the equation of motion and premultiplying by $\Phi^{T}$ gives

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

---

## 4. Participation factors and effective mass

### 4.1 Influence vector

For a rigid-body base translation in direction $k$, the influence vector $r_k$ is the
unit rigid-body translation field in that direction. For a structure with all supports
moving together, this is one at every active translation DOF in that direction and zero
in the other directions. For a rotation, $r_k$ is the corresponding rigid-body rotation
field.

For a multi-support excitation, $r_k$ is the influence vector of support group $k$. It
is not necessarily a unit vector; it is the static displacement field produced by a
unit support motion of that group with all other supports held fixed. If all support
groups move together, the multi-support influence vectors combine into the same
rigid-body field as the single-base case.

### 4.2 Participation factor

$$
\Gamma_i^k = \boldsymbol\phi_i^T\mathbf M\mathbf r_k.
$$

| Symbol | Meaning | Unit |
|---|---|---|
| $\Gamma_i^{k}$ | Participation factor of mode $i$ for influence vector $k$ | √kg for translation, √kg·m for rotation |
| $r_k$ | Influence vector | – (translation), m (rotation) |
| $M$ | Mass matrix | kg |

Because $\varphi_i$ is mass-normalized, $\varphi_i^{T} M \varphi_i = 1$ and $\Gamma_i^{k}$ has units of the
square root of mass. Its square is the effective modal mass, which has units of mass.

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
the active free DOF for that influence vector; the prescribed support DOF are not part
of the free modal basis.

The retained effective mass fraction is

$$
\eta^k = \frac{\sum_{i=1}^{n_m} m_{\mathrm{eff},i}^k}{m_{\mathrm{tot}}^k}.
$$

For a complete modal basis, the sum over all modes approaches $m_{\mathrm{tot}}$ for the same
influence vector. A truncated basis leaves a missing-mass fraction.

### 4.4 Missing mass

The missing mass fraction is

$$
\eta_{\mathrm{miss}}^k = 1 - \eta^k.
$$

A low $\eta^{k}$ means the retained modes do not represent the rigid-body inertia in that
direction well. This is a warning sign for modal truncation. RESVEC addresses the
static part of the missing response but not the dynamic part of the omitted modes.

### 4.5 Example sizes

For $n_m = 300$ modes and three translation directions, the participation factors form
a $3 \times 300$ table. The effective masses form a $3 \times 300$ table. The covariance matrix
is $300 \times 300$, which is 90 000 entries and 720 kB in double precision.

For $n_m = 1000$, the covariance matrix is $1000 \times 1000$, 1 000 000 entries and 8 MB.
This remains small compared with the modal displacement and stress caches.

---

## 5. Base excitation

Let $u$ be absolute displacement and $v$ the displacement relative to the moving base:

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

For multiple simultaneous inputs $k = 1,\ldots,n_{\mathrm{in}}$,

$$
\ddot q_i + 2\zeta_i\omega_i\dot q_i + \omega_i^2 q_i =
-\sum_{k=1}^{n_{\mathrm{in}}}\Gamma_i^k\ a_{g,k}(t).
$$

This sign convention is used throughout. PSD quantities are quadratic in the response,
so the overall sign cancels, but the residual-vector formulas depend on it.

---

## 6. Damping models

### 6.1 Modal damping ratio

The default is a constant modal damping ratio $\zeta$ for all modes, or a per-mode table.
The modal equation is

$$
\ddot q_i + 2\zeta_i\omega_i\dot q_i + \omega_i^2 q_i = p_i(t).
$$

### 6.2 Rayleigh damping

$$
\mathbf C = \alpha\mathbf M + \beta\mathbf K,
\qquad
\zeta_i = \frac{\alpha}{2\omega_i} + \frac{\beta\omega_i}{2}.
$$

The coefficients $\alpha$ and $\beta$ may be derived from two target frequencies and damping
ratios:

$$
\begin{bmatrix}
1/(2\omega_1) & \omega_1/2 \\
1/(2\omega_2) & \omega_2/2
\end{bmatrix}
\begin{bmatrix}
\alpha \\ \beta
\end{bmatrix} =
\begin{bmatrix}
\zeta_1 \\ \zeta_2
\end{bmatrix}.
$$

### 6.3 Non-proportional damping

Full non-proportional damping produces complex modes and a non-diagonal modal damping
matrix. That is outside the current scope. RandoliX assumes proportional or modal
damping. If the imported modal damping matrix cannot be diagonalized, the run must
fail with a clear message rather than silently dropping off-diagonal terms.

---

## 7. Modal truncation

A finite modal basis omits modes above the requested frequency or mode count. The
truncation has two consequences:

1. The dynamic response of omitted modes is missing.
2. The static flexibility of omitted modes is missing.

RESVEC corrects the second consequence. It does not recover the dynamic response of
omitted modes.

The retained mode count should be chosen using at least one of:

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

This is a constrained static solve. The stiffness matrix must include the support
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

The second equality uses $\varphi_i^{T} F_{0,k} = -\Gamma_i^{k}$.

### 8.3 Residual vector

$$
\boxed{
\boldsymbol\psi_k =
\mathbf u_{\mathrm{stat},k} -
\mathbf u_{\mathrm{mod},k} =
-\mathbf K^{-1}\mathbf M\mathbf r_k
+
\sum_{i=1}^{n_m}
\boldsymbol\phi_i
\frac{\Gamma_i^k}{\omega_i^2}
}
$$

The residual vector is a displacement field per unit ground acceleration. Its unit is
$\mathrm{m}/(\mathrm{m}/\mathrm{s}^2) = \mathrm{s}^2$ if $r_k$ is a unit translation and $M$ is in kg.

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

because it is multiplied directly by the base acceleration. The modal transfer function
is

$$
H_i(\omega) =
\frac{1}{\omega_i^2-\omega^2+2i\zeta_i\omega_i\omega}.
$$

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

Proof sketch: using $K \varphi_i = \omega_i^{2} M \varphi_i$,

$$
\boldsymbol\phi_i^T\mathbf M\mathbf K^{-1}\mathbf F_{0,k} =
\frac{\boldsymbol\phi_i^T\mathbf F_{0,k}}{\omega_i^2},
$$

so the modal projection of $u_{\mathrm{stat},k}$ cancels the modal static part. The stiffness
orthogonality follows from $K \psi_k = F_{0,k} - M \Phi \Phi^{T} F_{0,k}$.

After a numerical solve, re-orthogonalize:

$$
\boldsymbol\psi_k
\leftarrow
\boldsymbol\psi_k -
\boldsymbol\Phi
\left(\boldsymbol\Phi^T\mathbf M\boldsymbol\psi_k\right).
$$

Record the norm of the correction. A large correction indicates an inaccurate solve
or inconsistent constraints.

### 8.6 Alternative residual solve

Instead of solving for $u_{\mathrm{stat},k}$ and subtracting the modal part, solve directly for
the residual load:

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
\boxed{
\boldsymbol\sigma_{\mathrm{res},k} =
\boldsymbol\sigma_{\mathrm{st},k} -
\boldsymbol\sigma_{\mathrm{mod},k} =
\boldsymbol\sigma_{\mathrm{st},k}
+
\sum_{i=1}^{n_m}
\boldsymbol\sigma_i
\frac{\Gamma_i^k}{\omega_i^2}
}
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

### 9.1 Unit acceleration convention

The static stress field must be generated for a known reference acceleration $a_{\mathrm{ref}}$.
Two conventions are allowed:

| Convention | Static CalculiX load | Input PSD unit | Residual scale |
|---|---|---|---|
| Gravity-based | 1 g in direction $k$ | `g²/Hz` | per 1 g |
| SI-based | 1 m/s² in direction $k$ | physical `(m/s²)²/Hz` | per 1 m/s² |

The control deck declares which convention was used. Mixing them is a fatal input
error. The recommended convention is gravity-based, because the primary PSD input is in
`g²/Hz`.

### 9.2 Missing static stress fields

If `RESVEC` is requested for displacement only, static stress fields are not needed.
If stress output is requested together with stress RESVEC and the static fields are
missing:

- the default is a fatal error with the CalculiX recipe;
- an explicit `STRESS=NO` or equivalent downgrade may continue with a warning and a
  reported estimate of the omitted residual contribution.

The downgrade must be visible in the console summary, the run file, the JSON summary,
and the output manifest.

---

## 10. RESVEC algorithm

1. Read the modal basis and verify mass normalization.
2. Read the constrained $K$ and $M$ from the CalculiX matrix storage, or read the
   equivalent data from the modal result files.
3. Build the influence vectors $r_k$ for the requested directions or support groups.
4. Compute participation factors $\Gamma_i^{k}$ and effective masses.
5. Factorize the constrained $K$ with the selected sparse solver.
6. For each $k$, solve for $u_{\mathrm{stat},k}$ or directly for $\psi_k$.
7. Subtract the modal static part and re-orthogonalize.
8. If stress RESVEC is requested, read the static stress field $\sigma_{\mathrm{st},k}$ and compute
   $\sigma_{\mathrm{res},k}$.
9. Store $\psi_k$ and $\sigma_{\mathrm{res},k}$ in the modal cache as static basis vectors with unit
   transfer.
10. Report residual norms, solve times, memory, and the residual contribution to the
    response variance.

The static basis vectors are not mass-normalized. They are used directly with their
physical units, and their generalized coordinate is the base acceleration $a_{g,k}(t)$.

---

## 11. Cost and memory

### 11.1 Sparse factorization

The dominant cost is the factorization of $K$. For a 3D solid model, the fill-in can
be several times the original nonzeros. The exact factor depends on the ordering,
the element type, and the mesh topology.

Approximate planning values:

| Model DOF | $K$ nonzeros | Factor storage, low fill | Factor storage, high fill |
|---:|---:|---:|---:|
| 300 000 | 24.3 M | 0.4 GB | 2 GB |
| 3 000 000 | 243 M | 4 GB | 20 GB |
| 45 000 000 | 3.645 B | 60 GB | 300 GB |

These are planning estimates, not guarantees. The solver must query the selected
library for its actual memory estimate and compare it with the user's budget.

### 11.2 Residual vectors

A residual vector has one displacement triple per node:

$$
M_{\psi} = 3N \times 8\ \text{bytes}.
$$

| Nodes | One residual vector | Three directions | Six directions |
|---:|---:|---:|---:|
| 100 000 | 2.4 MB | 7.2 MB | 14.4 MB |
| 1 000 000 | 24 MB | 72 MB | 144 MB |
| 15 000 000 | 360 MB | 1.08 GB | 2.16 GB |

### 11.3 Residual stress

A residual stress field has six components per node:

$$
M_{\sigma_{\mathrm{res}}} = 6N \times 8\ \text{bytes}.
$$

| Nodes | One direction | Three directions |
|---:|---:|---:|
| 100 000 | 4.8 MB | 14.4 MB |
| 1 000 000 | 48 MB | 144 MB |
| 15 000 000 | 720 MB | 2.16 GB |

The residual stress fields should be stored on disk in the modal cache and streamed
during the covariance combination when they do not fit in the budget.

---

## 12. RESVEC report

The run summary must include at least:

| Metric | Meaning |
|---|---|
| Retained modes | Number of modes used in the modal basis. |
| Excitation directions | Directions or support groups with residual vectors. |
| Effective mass per direction | $\eta^{k}$ before and after residual correction, if available. |
| Residual norm | $\lVert\psi_k\rVert$ and its mass-orthogonality correction. |
| Static solve time | Factorization and solve time per direction. |
| Factor memory | Estimated and actual peak memory of the factorization. |
| Residual variance contribution | Fraction of response variance contributed by the residual basis. |
| Stress residual status | Applied, skipped by request, or missing data. |
| Warnings | Low effective mass, large orthogonality correction, missing static fields. |

---

## 13. Validation ideas

1. **Static limit.** For a constant unit base acceleration and zero frequency, the
   combined modal plus residual response must equal $-K^{-1} M r_k$.
2. **Orthogonality.** $\Phi^{T} M \psi_k$ and $\Phi^{T} K \psi_k$ must be zero within tolerance.
3. **Residual decay.** As the mode count increases, $\lVert\psi_k\rVert$ must decrease for a
   fixed excitation direction.
4. **Rigid-body translation.** A free-free model with a pure translation influence
   vector must have zero residual for a complete modal basis.
5. **Effective mass.** The sum of effective modal masses plus the residual
   contribution must approach the total mass for a complete basis.
6. **Sign check.** The static residual displacement must oppose the applied ground
   acceleration for a simple cantilever.
7. **Stress static limit.** The combined modal plus residual stress must equal the
   static CalculiX stress field for a constant unit acceleration.
8. **Unit check.** Switching from 1 g to 1 m/s² static fields must change the residual
   by exactly the declared conversion factor.

---

## 14. References

1. CalculiX CrunchiX User's Manual, `*FREQUENCY`, `STORAGE=YES`,
   `SOLVER=MATRIXSTORAGE`, `.eig`, `.sti`, `.mas`, `.dof`.
2. Ansys Mechanical APDL, residual vector and mode combination documentation.
3. Bathe, *Finite Element Procedures*, modal superposition and truncation.
4. Craig and Bampton, "Coupling of substructures for dynamic analyses", AIAA Journal,
   1968.
5. Der Kiureghian, "A response spectrum method for random vibration analysis of MDF
   systems", 1981.
