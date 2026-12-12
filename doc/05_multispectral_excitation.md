# 05 — Multispectral and Multi-Support Excitation

This document extends the single-input random-vibration formulation to several
simultaneous inputs: multiple directions at one base, multiple support groups, or a
general set of correlated acceleration spectra.

The formulation is linear. The only new data are the input cross-spectral densities and
the influence vectors that map each input to the modal forces.

---

## 1. Input model

### 1.1 Inputs

Let $a_k(t)$, $k = 1,\ldots,n_{\mathrm{in}}$, be zero-mean stationary Gaussian acceleration processes.
Each input has a one-sided auto-spectral density

$$
S_{kk}(f) \quad [\mathrm{g^2/Hz}].
$$

For each pair $(k,l)$, the one-sided cross-spectral density is

$$
S_{kl}(f) =
\gamma_{kl}(f)
\sqrt{S_{kk}(f)S_{ll}(f)}
\ e^{i\varphi_{kl}(f)},
$$

where

| Symbol | Meaning | Unit |
|---|---|---|
| $\gamma_{kl}$ | Coherence, $0 \le \gamma \le 1$ | – |
| $\varphi_{kl}$ | Phase lag of input $l$ relative to input $k$ | rad |
| $S_{kl}$ | Cross-spectral density | `g²/Hz` |

The cross-spectral matrix is Hermitian:

$$
S_{lk}(f) = S_{kl}^{\ast}(f).
$$

For real processes, the auto-spectra are real and non-negative, the coherence is
symmetric, and the phase is antisymmetric:

$$
\gamma_{lk} = \gamma_{kl},
\qquad
\varphi_{lk} = -\varphi_{kl}.
$$

### 1.2 Coherence matrix

Define the coherence matrix

$$
\mathbf R(f) =
\left[\gamma_{kl}(f)e^{i\varphi_{kl}(f)}\right].
$$

For the cross-spectral matrix to be physically valid, $\mathbf R(f)$ must be Hermitian positive
semidefinite for every frequency:

$$
\mathbf x^H\mathbf R(f)\mathbf x \ge 0
\quad
\forall \mathbf x.
$$

Equivalently, all eigenvalues of $\mathbf R(f)$ must be non-negative.

A user-specified coherence matrix that violates this condition is invalid. The default
is to stop with a diagnostic. An optional repair mode may project the matrix onto the
positive semidefinite cone by clipping negative eigenvalues and renormalizing the
diagonal, but the repair must be logged and reported in the output manifest.

### 1.3 Fully correlated and uncorrelated limits

- **Uncorrelated:** $\gamma_{kl} = 0$ for `k ≠ l`. The cross-spectra vanish and the response
  variances add.
- **Fully correlated, zero phase:** $\gamma_{kl} = 1$ and $\varphi_{kl} = 0$. The input amplitudes add
  coherently.
- **Fully correlated, phase $\pi$:** the inputs are in antiphase; the cross term is
  negative and cancellation is possible.

These limits are required validation cases.

---

## 2. Influence vectors

### 2.1 Directional excitation at one base

For a single base with three translation directions,

$$
\mathbf r_x,\quad \mathbf r_y,\quad \mathbf r_z
$$

are the rigid-body influence vectors for unit translations in $x$, $y$, and $z$.
For a rotational input, the corresponding influence vector is the rigid-body rotation
field.

If the base motion is a vector $a_g(t) = [a_x, a_y, a_z]^{T}$, the total base
displacement is

$$
\mathbf d_g(t) =
\mathbf r_x d_x(t)
+
\mathbf r_y d_y(t)
+
\mathbf r_z d_z(t).
$$

### 2.2 Multi-support excitation

For a support group $k$, the influence vector $r_k$ is the static displacement field
obtained by imposing a unit translation (or rotation) on support group $k$ while
holding all other support groups fixed.

This is a static solve on the constrained model. It is not simply a vector of ones at
the support nodes when the supports are not all moving together.

The modal participation factor remains

$$
\Gamma_i^k = \boldsymbol\phi_i^T\mathbf M\mathbf r_k.
$$

### 2.3 Support-group cross-spectra

Each support group has its own acceleration process $a_k(t)$. The cross-spectra
$S_{kl}(f)$ describe how the support motions are correlated. A common special case is a
single base with three directional components; another is a set of supports driven by a
common remote source with phase delays.

---

## 3. Modal force cross-spectrum

The modal force of mode $i$ is

$$
p_i(t) =
-\sum_{k=1}^{n_{\mathrm{in}}}
\Gamma_i^k\ a_k(t).
$$

The cross-spectral density of two modal forces is

$$
S_{p_i p_j}(f) =
\sum_{k=1}^{n_{\mathrm{in}}}
\sum_{l=1}^{n_{\mathrm{in}}}
\Gamma_i^k\Gamma_j^l\ S_{kl}(f).
$$

The signs cancel because both modal forces carry the same negative sign.

In matrix form,

$$
\mathbf S_p(f) =
\boldsymbol\Gamma\ \mathbf S_a(f)\ \boldsymbol\Gamma^T,
$$

where $\Gamma$ is the $n_m \times n_{\mathrm{in}}$ participation matrix and $S_a$ is the $n_{\mathrm{in}} \times n_{\mathrm{in}}$
cross-spectral matrix. $S_p$ is $n_m \times n_m$ and Hermitian positive semidefinite if
$S_a$ is.

---

## 4. Response covariance

### 4.1 Dynamic modal covariance

$$
C_{ij} =
\int_0^\infty
H_i(\omega)H_j^{\ast}(\omega)\ 
S_{p_i p_j}(\omega)\ d\omega.
$$

Substituting the modal force cross-spectrum,

$$
C_{ij} =
\sum_{k=1}^{n_{\mathrm{in}}}
\sum_{l=1}^{n_{\mathrm{in}}}
\Gamma_i^k\Gamma_j^l
\int_0^\infty
H_i(\omega)H_j^{\ast}(\omega)\ 
S_{kl}(\omega)\ d\omega.
$$

### 4.2 Residual cross terms

With residual vectors $\psi_k$ and residual stresses $\sigma_{\mathrm{res},k}$, the generalized
coordinates include the input accelerations. The residual cross-covariance is

$$
C_{q_i s_l} =
-\sum_{k=1}^{n_{\mathrm{in}}}
\Gamma_i^k
\int_0^\infty
H_i(\omega)S_{kl}(\omega)\ d\omega,
$$

and

$$
C_{s_k s_l} =
\int_0^\infty
S_{kl}(\omega)\ d\omega.
$$

The response covariance is then

$$
\mathbf C_y =
\mathbf A\ \mathbf C_z\ \mathbf A^H,
$$

with the same basis matrix $A$ as in document 04.

### 4.3 Two-input example

For two inputs and one mode,

$$
S_q(f) =
\left|H(f)\right|^2
\left[
\Gamma_1^2 S_{11}(f)
+
\Gamma_2^2 S_{22}(f)
+
2\Gamma_1\Gamma_2\gamma_{12}(f)
\sqrt{S_{11}(f)S_{22}(f)}
\cos\varphi_{12}(f)
\right].
$$

For equal inputs $S_{11} = S_{22} = S_0$, equal participation $\Gamma_1 = \Gamma_2 = \Gamma$, and zero
phase:

$$
S_q = \left|H\right|^2\Gamma^2 S_0
\left(2 + 2\gamma_{12}\right).
$$

For $\gamma = 0$, the result is $2\lvert H\rvert^{2}\Gamma^{2}S_0$, the sum of two uncorrelated variances. For
$\gamma = 1$, the result is $4\lvert H\rvert^{2}\Gamma^{2}S_0$, the square of the sum of the two amplitudes.

For $\gamma = 1$ and $\varphi = \pi$, the result is zero: the inputs cancel exactly.

---

## 5. Directional excitation

### 5.1 Three-axis base motion

A common specification gives three acceleration PSDs $S_{xx}$, $S_{yy}$, $S_{zz}$ and
cross-spectra between axes. The participation matrix has three columns:

$$
\boldsymbol\Gamma =
\begin{bmatrix}
\Gamma_1^x & \Gamma_1^y & \Gamma_1^z \\
\vdots & \vdots & \vdots \\
\Gamma_{n_m}^x & \Gamma_{n_m}^y & \Gamma_{n_m}^z
\end{bmatrix}.
$$

The input cross-spectral matrix is $3 \times 3$ at each frequency.

### 5.2 Isotropic and uncorrelated assumptions

Two frequent simplifications are:

- **Isotropic, uncorrelated:** $S_{xx} = S_{yy} = S_{zz}$, all cross terms zero.
- **Isotropic, fully correlated:** the three axes share a single underlying process
  with equal amplitude and a defined phase relation.

Both are special cases of the general cross-spectral matrix and must be validated
against the general implementation.

### 5.3 Direction cosines

If a single-axis shaker is mounted at an angle, the input direction vector $n$ is
projected onto the global axes. The influence vector is

$$
\mathbf r_n = n_x\mathbf r_x + n_y\mathbf r_y + n_z\mathbf r_z,
$$

and the participation factor is $\varphi_i^{T} M r_n$. This is equivalent to a single input
with a rotated influence vector.

---

## 6. Multi-support excitation

### 6.1 Why influence vectors are needed

If all supports move together, the base motion is a rigid-body translation and a single
influence vector is sufficient. If supports move independently, the structure deforms
quasi-statically between them even at low frequency. The influence vector for each
support group captures that quasi-static deformation.

### 6.2 Static correction

For support group $k$, the static response to a unit support motion is

$$
\mathbf u_{\mathrm{stat},k} =
\mathbf K^{-1}\mathbf F_{0,k} =
-\mathbf K^{-1}\mathbf M\mathbf r_k,
$$

with the other support groups held fixed. The residual vector is

$$
\boldsymbol\psi_k =
-\mathbf K^{-1}\mathbf M\mathbf r_k
+
\sum_{i=1}^{n_m}
\boldsymbol\phi_i
\frac{\Gamma_i^k}{\omega_i^2}.
$$

The static stress field for the same support motion gives the residual stress as in
document 02.

### 6.3 Multiple support groups

For $n_s$ support groups,

$$
\mathbf v(\mathbf x,t) =
\sum_{i=1}^{n_m}
\boldsymbol\phi_i(\mathbf x)q_i(t)
+
\sum_{k=1}^{n_s}
\boldsymbol\psi_k(\mathbf x)a_k(t),
$$

where $a_k(t)$ is the acceleration of support group $k$.

The modal coordinate is driven by all groups:

$$
\ddot q_i + 2\zeta_i\omega_i\dot q_i + \omega_i^2 q_i =
-\sum_{k=1}^{n_s}\Gamma_i^k a_k(t).
$$

### 6.4 Support compatibility

The support motions must be kinematically compatible with the influence vectors. If a
support group is constrained in a direction, it cannot have an independent acceleration
in that direction. The control deck must reject incompatible support definitions.

---

## 7. Coherence and phase input

### 7.1 Coherence definition

For two stationary processes $x$ and $y$, the magnitude-squared coherence is

$$
\gamma_{xy}^2(f) =
\frac{\left|S_{xy}(f)\right|^2}
{S_{xx}(f)S_{yy}(f)}.
$$

RandoliX uses $\gamma$ (not $\gamma^{2}$) as the input parameter, with $0 \le \gamma \le 1$. The documentation
and output must state which convention is used. The default is $\gamma$, the positive square
root of the magnitude-squared coherence.

### 7.2 Phase

The phase $\varphi_{kl}(f)$ is the phase of $S_{kl}$:

$$
S_{kl}(f) = \left|S_{kl}(f)\right|e^{i\varphi_{kl}(f)}.
$$

Input may be in degrees for user convenience, but it is converted to radians
immediately. The run manifest records the original unit and the conversion.

### 7.3 Frequency dependence

Coherence and phase may be frequency-dependent. The input table is interpolated with
the same rules as the PSD. Values outside the table are zero by default, which makes the
cross-spectrum zero outside the defined band.

### 7.4 Validation

At each frequency:

1. Build the coherence matrix $R$.
2. Check Hermitian symmetry.
3. Check $\gamma_{kk} = 1$ on the diagonal.
4. Check all eigenvalues are non-negative within tolerance.
5. If the check fails, stop with the frequency and the most negative eigenvalue.

---

## 8. Units and scaling

All input auto- and cross-spectra are in `g²/Hz`. The participation factors carry the
mass unit. The response covariance units follow from the response basis:

| Response | $C_y$ unit |
|---|---|
| Displacement | m² |
| Velocity | (m/s)² |
| Acceleration | (m/s²)² |
| Stress | Pa² |

For acceleration output in $g$, divide the physical acceleration by $g$ before
reporting. For stress in MPa, convert from Pa at the output boundary.

If the model uses millimetres, the participation factors and mode shapes are in the
model unit system. The input `g²/Hz` conversion must use $9806.65\ \mathrm{mm}/\mathrm{s}^2$, not
$9.80665\ \mathrm{m}/\mathrm{s}^2$.

---

## 9. Example sizes

For $n_m = 300$ modes and $n_{\mathrm{in}} = 3$ inputs:

| Quantity | Size |
|---|---:|
| Participation matrix $\Gamma$ | 300 × 3 = 900 values |
| Input cross-spectral matrix per frequency | 3 × 3 = 9 complex values |
| Modal force cross-spectral matrix per frequency | 300 × 300 = 90 000 complex values |
| Modal covariance matrix | 300 × 300 = 90 000 complex values |

The input cross-spectral matrix is tiny. The modal covariance matrix is the same size
as in the single-input case; only the integrand changes.

For $n_s = 10$ support groups:

| Quantity | Size |
|---|---:|
| Participation matrix | 300 × 10 = 3 000 values |
| Input cross-spectral matrix | 10 × 10 = 100 complex values |
| Residual vectors | 10 × 3N values |
| Residual stress fields | 10 × 6N values |

The residual storage grows linearly with the number of support groups and can dominate
memory for large models. The solver must budget it explicitly and allow the user to
request only the groups that matter.

---

## 10. Validation ideas

1. **Single-input reduction.** With one input, the multispectral result must equal the
   single-input result of document 03.
2. **Uncorrelated sum.** Two uncorrelated equal inputs must give twice the variance of
   one input.
3. **Fully correlated sum.** Two fully correlated equal in-phase inputs must give four
   times the variance of one input.
4. **Antiphase cancellation.** Two fully correlated equal inputs with phase $\pi$ must
   give zero response for a single mode.
5. **Coherence zero.** Setting $\gamma = 0$ must remove all cross terms.
6. **Coherence one and orthogonal participation.** If $\Gamma_1 = 0$, the second input alone
   must determine the response.
7. **Hermitian symmetry.** $S_{kl} = S_{lk}^{\ast}$ and $C_{ij} = C_{ji}^{\ast}$.
8. **Positive semidefiniteness.** The input coherence matrix and the modal covariance
   matrix must have non-negative eigenvalues.
9. **Directional rotation.** A single input along an inclined direction must equal the
   linear combination of the three axis inputs with the direction cosines.
10. **Multi-support rigid-body limit.** If all support groups move together, the
    multi-support result must equal the single rigid-body input result.
11. **Multi-support static limit.** For zero frequency, the response must equal the
    static solution for the prescribed support displacements.
12. **Phase interpolation.** A phase that varies linearly with frequency must produce
    the expected time delay in a narrow-band check.

---

## 11. References

1. Ansys Mechanical APDL, random vibration with multiple PSD excitations.
2. Bendat and Piersol, *Random Data*, coherence and cross-spectral estimation.
3. Wirsching, Paez, and Ortiz, *Random Vibrations: Theory and Practice*.
4. Clough and Penzien, *Dynamics of Structures*, multi-support excitation.
5. Der Kiureghian and Neuenhofer, "Response spectrum method for multi-support seismic
   excitations", 1992.
