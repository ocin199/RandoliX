# 02 — Random Vibration and PSD

This document defines the stationary random-vibration model used by RandoliX: the
one-sided PSD, the transfer functions for base excitation, the response PSD, the RMS
integral, the interpolation of user spectra, and the numerical integration rules.

The input spectrum is acceleration PSD in `g²/Hz`. The same mathematics applies to
other PSD types if the control deck declares them, but acceleration is the primary and
fully specified case.

---

## 1. Random processes

### 1.1 Stationary zero-mean process

A response quantity $x(t)$ is modeled as a stationary, zero-mean, Gaussian random
process. Its mean is

$$
\mu_x = \mathbb E[x(t)] = 0.
$$

Its variance is

$$
\sigma_x^2 = \mathbb E[x^2(t)].
$$

For zero mean, the RMS value equals the standard deviation:

$$
x_{\mathrm{rms}} = \sqrt{\mathbb E[x^2(t)]} = \sigma_x.
$$

The reported 1σ component field is this standard deviation.

| Symbol | Meaning | Unit |
|---|---|---|
| $x(t)$ | Stationary, zero-mean, Gaussian response quantity | `[x]` |
| $\mu_x$ | Mean value of $x$ | `[x]` |
| $\sigma_x$ | Standard deviation of $x$ | `[x]` |
| $x_{\mathrm{rms}}$ | Root-mean-square value of $x$ | `[x]` |
| $\mathbb E[\cdot]$ | Expectation operator | – |

### 1.2 Power spectral density

The Wiener–Khinchin relation defines the two-sided PSD:

$$
S_{xx}^{\mathrm{two}}(f) =
\int_{-\infty}^{\infty}
R_{xx}(\tau)e^{-i2\pi f\tau}\ d\tau.
$$

For a real process, $S^{\mathrm{two}}(-f) = S^{\mathrm{two}}(f)$. The one-sided PSD is

$$
S_{xx}(f) =
\begin{cases}
2S_{xx}^{\mathrm{two}}(f), & f > 0, \\
S_{xx}^{\mathrm{two}}(0), & f = 0.
\end{cases}
$$

Then

$$
\sigma_x^2 = R_{xx}(0) = \int_0^\infty S_{xx}(f)\ df.
$$

RandoliX uses the one-sided convention everywhere. The relation between $S(f)$ and
the density per angular frequency, $S(\omega) = S(f)/(2\pi)$, is defined in
`doc/05_units_and_conventions.md`.

| Symbol | Meaning | Unit |
|---|---|---|
| $R_{xx}(\tau)$ | Autocorrelation function of $x$ | `[x]²` |
| $S_{xx}^{\mathrm{two}}(f)$ | Two-sided power spectral density | `[x]²/[f]` |
| $S_{xx}(f)$ | One-sided power spectral density | `[x]²/[f]` |
| $\tau$ | Time lag | `[T]` |
| $f$ | Frequency | `1/[T]` |

---

## 2. Input acceleration PSD

### 2.1 Definition

The input is a one-sided acceleration PSD

$$
S_a(f) \quad [\mathrm{g^2/Hz}], \qquad f \ge 0.
$$

The physical acceleration PSD is

$$
S_a^{\mathrm{phys}}(f) = g^2 S_a(f),
$$

with $g$ in `[A]`.

For a model whose length unit is millimetres, $g = 9806.65$, so the factor is
$(9806.65)^2$.

| Symbol | Meaning | Unit |
|---|---|---|
| $S_a(f)$ | One-sided acceleration PSD in multiples of standard gravity | `g²/[f]` |
| $S_a^{\mathrm{phys}}(f)$ | Physical acceleration PSD | `[A]²/[f]` |
| $g$ | Standard gravity, in model length and time units | `[A]` |

### 2.2 Band-limited input

A PSD table is typically defined on a finite frequency band. Outside the table:

- the default is zero PSD;
- the control deck may request an error instead;
- extrapolation is never implicit.

The zero-outside rule is physically appropriate for a band-limited specification and
prevents accidental integration of an undefined spectrum.

### 2.3 RMS of the input

The RMS acceleration of the input is

$$
a_{\mathrm{rms}} =
\sqrt{\int_0^\infty S_a(f)\ df}
\quad [\mathrm{g}].
$$

This is the RMS of the base acceleration, not of the structural response.

| Symbol | Meaning | Unit |
|---|---|---|
| $a_{\mathrm{rms}}$ | RMS value of the base acceleration | `g`, with `g` in model units |

---

## 3. Single-degree-of-freedom transfer functions

### 3.1 Relative displacement

For a single mode or a single-degree-of-freedom system,

$$
\ddot q + 2\zeta\omega_0\dot q + \omega_0^2 q = -a_g(t).
$$

The positive-denominator dynamic function is

$$
H_d(\omega) =
\frac{1}{\omega_0^2-\omega^2+2i\zeta\omega_0\omega}.
$$

With the minus sign in the equation, the relative displacement is

$$
q(\omega) = -H_d(\omega)\ a_g(\omega).
$$

The response PSD is quadratic in the transfer, so the sign cancels:

$$
S_q(f) = \left|H_d(2\pi f)\right|^2 S_a^{\mathrm{phys}}(f).
$$

| Symbol | Meaning | Unit |
|---|---|---|
| $\omega_0$ | Undamped circular natural frequency of the single-degree-of-freedom system | `1/[T]` |
| $\omega$ | Excitation circular frequency | `1/[T]` |
| $\zeta$ | Damping ratio | – |
| $q(t)$ | Relative displacement of the single-degree-of-freedom system | `[L]` |
| $a_g(t)$ | Base acceleration | `[A]` |
| $H_d(\omega)$ | Displacement transfer function | `[T]²` |
| $S_q(f)$ | One-sided PSD of the relative displacement | `[L]²/[f]` |

### 3.2 Relative velocity

Differentiating $q$ in the frequency domain multiplies it by $i\omega$:

$$
H_v(\omega) = -i\omega H_d(\omega) =
\frac{-i\omega}{\omega_0^2-\omega^2+2i\zeta\omega_0\omega}.
$$

The sign is irrelevant for an auto-spectrum but must be kept for a cross-spectrum.
The unit of $H_v$ is `[T]`, that is, velocity per unit acceleration.

### 3.3 Absolute acceleration

The absolute acceleration is

$$
a_{\mathrm{abs}}(t) = \ddot q(t) + a_g(t).
$$

Because $q = -H_d a_g$, the relative acceleration is
$\ddot q = +\omega^{2} H_d a_g$. In the frequency domain,

$$
H_{aa}(\omega) =
1 + \omega^2 H_d(\omega) =
\frac{\omega_0^2 + 2i\zeta\omega_0\omega}
{\omega_0^2-\omega^2+2i\zeta\omega_0\omega}.
$$

At resonance $\omega = \omega_0$,

$$
\left|H_{aa}(\omega_0)\right| =
\sqrt{1+\frac{1}{4\zeta^2}}
\approx
\frac{1}{2\zeta}
\quad \text{for small } \zeta.
$$

The absolute acceleration PSD is

$$
S_{aa}(f) =
\left|H_{aa}(2\pi f)\right|^2 S_a(f).
$$

Because both input and output are expressed in $g$, the transfer function is
dimensionless and the `g²` factor cancels.

| Symbol | Meaning | Unit |
|---|---|---|
| $a_{\mathrm{abs}}(t)$ | Absolute acceleration of the system | `[A]` |
| $H_{aa}(\omega)$ | Absolute-acceleration transfer function | – |
| $S_{aa}(f)$ | One-sided PSD of the absolute acceleration | `g²/[f]` |

### 3.4 White-noise approximations

For a white one-sided PSD $S_a$ (constant over the relevant band) and light damping,
the relative displacement variance is approximately

$$
\sigma_q^2
\approx
\frac{S_a^{\mathrm{phys}}(f_0)}{8\zeta\omega_0^3}.
$$

The absolute acceleration variance is approximately

$$
\sigma_{aa}^2
\approx
\frac{\pi f_0 S_a(f_0)}{4\zeta}
\quad [\mathrm{g^2}].
$$

These approximations are useful for verification. They are not used as the production
integration method, because real spectra are not white and modes are not isolated.

Here $f_0 = \omega_0/(2\pi)$ and $S_a(f_0)$ is the one-sided PSD at that frequency.
The assumptions are a PSD that is constant over the half-power bandwidth of the mode
and a damping ratio small enough that the peak dominates the integral. Both
approximations fail for a broad or non-smooth spectrum and for strongly coupled
modes.

| Symbol | Meaning | Unit |
|---|---|---|
| $\sigma_q^2$ | Variance of the relative displacement | `[L]²` |
| $\sigma_{aa}^2$ | Variance of the absolute acceleration | `g²` |
| $f_0$ | Undamped natural frequency, $f_0 = \omega_0/(2\pi)$ | `1/[T]` |

---

## 4. Modal superposition

### 4.1 Single input

For a single base input in direction $k$, the relative displacement in the frequency
domain is

$$
\mathbf v(\mathbf x,\omega) =
\left[
-\sum_{i=1}^{n_m}
\boldsymbol\phi_i(\mathbf x)\Gamma_i^k H_i(\omega)
+
\boldsymbol\psi_k(\mathbf x)
\right]
a_{g,k}(\omega),
$$

where

$$
H_i(\omega) =
\frac{1}{\omega_i^2-\omega^2+2i\zeta_i\omega_i\omega}.
$$

The term $\boldsymbol\psi_k$ is the residual vector from document 01. It has unit
transfer because it is multiplied directly by the base acceleration. The unit of
$H_i$ is `[T]²`, as for the single-degree-of-freedom system.

### 4.2 Multiple directional inputs

For inputs $k = 1,\ldots,n_{\mathrm{in}}$ at the same base,

$$
\mathbf v(\mathbf x,\omega) =
\sum_{k=1}^{n_{\mathrm{in}}}
\left[
-\sum_{i=1}^{n_m}
\boldsymbol\phi_i(\mathbf x)\Gamma_i^k H_i(\omega)
+
\boldsymbol\psi_k(\mathbf x)
\right]
a_{g,k}(\omega).
$$

Each input $k$ is a direction at the base. Typical cases are the three global axes
with correlated spectra, or a single input along an arbitrary unit direction
$\mathbf n$.

For an arbitrary direction $\mathbf n$, the influence vector, participation factor,
residual vector, and residual stress are the linear combinations defined in
document 01. The result is equivalent to a single input with the combined influence
vector.

### 4.3 Input cross-spectra

For inputs $k$ and $l$, the one-sided cross-spectral density is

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
| $\varphi_{kl}$ | Phase lag of input $l$ relative to input $k$ | – (angle) |
| $S_{kk}$, $S_{ll}$ | One-sided auto-spectra of inputs $k$ and $l$ | `g²/[f]` |
| $S_{kl}$ | Cross-spectral density | `g²/[f]` |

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

Define the coherence matrix

$$
\mathbf R(f) =
\left[\gamma_{kl}(f)e^{i\varphi_{kl}(f)}\right].
$$

The coherence matrix is a complex $n_{\mathrm{in}}\times n_{\mathrm{in}}$ matrix. Its
diagonal entries are one by definition.

For the cross-spectral matrix to be physically valid, $\mathbf R(f)$ is Hermitian
positive semidefinite for every frequency:

$$
\mathbf x^H\mathbf R(f)\mathbf x \ge 0
\quad
\forall \mathbf x.
$$

Equivalently, all eigenvalues of $\mathbf R(f)$ are non-negative. A user-specified
coherence matrix that violates this condition is invalid. The default is to stop with
a diagnostic. An optional repair mode may project the matrix onto the positive
semidefinite cone by clipping negative eigenvalues and renormalizing the diagonal, but
the repair is logged and reported in the output manifest.

The limiting cases are:

- **Uncorrelated:** $\gamma_{kl} = 0$ for $k \ne l$. The cross-spectra vanish and the
  response variances add.
- **Fully correlated, zero phase:** $\gamma_{kl} = 1$ and $\varphi_{kl} = 0$. The input
  amplitudes add coherently.
- **Fully correlated, phase $\pi$:** the inputs are in antiphase; the cross term is
  negative and cancellation is possible.

---

## 5. Response PSD at a point

### 5.1 Input transfer vector

For a scalar response component $y$ at a point, define the transfer from input $k$ to
$y$:

$$
T_{y,k}(\omega) =
\sum_{i=1}^{n_m}
b_{y,i}(p)\Gamma_i^k H_i(\omega)
+
b_{y,\psi_k}(p),
\qquad k = 1,\ldots,n_{\mathrm{in}}.
$$

Here $b_{y,i}(p)$ is the response basis value of mode $i$ at the point for the
requested quantity: $\phi_{i,y}(p)$ for a displacement component, $\sigma_{i,y}(p)$
for a stress component, and the corresponding residual value for $b_{y,\psi_k}(p)$.

The row vector is

$$
\mathbf T_y(\omega) =
\begin{bmatrix}
T_{y,1}(\omega) & \cdots & T_{y,n_{\mathrm{in}}}(\omega)
\end{bmatrix}.
$$

| Symbol | Meaning | Unit | Dimension |
|---|---|---|---|
| $y$ | Scalar response quantity at point $p$ (one component) | `[y]` | scalar |
| $p$ | Output point or node | – | – |
| $b_{y,i}(p)$ | Response basis value of mode $i$ for quantity $y$ | `[y]/(√[M]·[L])` | scalar |
| $b_{y,\psi_k}(p)$ | Residual basis value for input $k$ | `[y]/[A]` | scalar |
| $T_{y,k}(\omega)$ | Transfer from input $k$ to $y$ | `[y]/[A]` | scalar |
| $\mathbf T_y(\omega)$ | Row vector of input transfers | `[y]/[A]` | $1\times n_{\mathrm{in}}$ |
| $\mathbf S_a(\omega)$ | Input cross-spectral matrix | `g²/[f]` | $n_{\mathrm{in}}\times n_{\mathrm{in}}$ |
| $S_{yy}(f)$ | One-sided PSD of $y$ | `[y]²/[f]` | scalar |

The unit of $T_{y,k}$ follows from the response quantity. For a displacement
component, $b_{y,i}=\phi_{i,y}$ has unit `1/√[M]` and $T_{y,k}$ has unit `[T]²`. For a
stress component, $b_{y,i}=\sigma_{i,y}$ has unit `[S]/√[M]` and $T_{y,k}$ has unit
`[S]/[A]`.

Then

$$
S_{yy}(\omega) =
\mathbf T_y(\omega)\
\mathbf S_a(\omega)\
\mathbf T_y^H(\omega),
$$

where $\mathbf S_a$ is the $n_{\mathrm{in}} \times n_{\mathrm{in}}$ input
cross-spectral matrix. For a single input this reduces to

$$
S_{yy}(\omega) =
\left|T_{y,1}(\omega)\right|^2 S_a(\omega).
$$

If the transfer is parameterized by $\omega$ and the input PSD is tabulated in $f$,
write

$$
S_{yy}(f) =
\mathbf T_y(2\pi f)\
\mathbf S_a(f)\
\mathbf T_y^H(2\pi f).
$$

Do not additionally convert the input density to per-radian units in this form. If the
calculation is carried out in $\omega$, convert the input density once,
$S_a(\omega) = S_a(f)/(2\pi)$, and integrate over $\omega$. Applying both conversions
double-counts the $2\pi$ factor.

### 5.2 Displacement, velocity, acceleration

For a displacement component, $T_{y,k}$ contains the modal displacement and residual
displacement.

For relative velocity, multiply each dynamic modal term by $i\omega$:

$$
T_{y,k}^{(v)}(\omega) =
-i\omega
\sum_{i=1}^{n_m}
b_{y,i}(p)\Gamma_i^k H_i(\omega).
$$

The residual vector is a quasi-static displacement correction. Its time derivative is
not represented by the retained modal basis. The default is therefore to omit the
residual term from velocity and acceleration outputs and to state that choice in the
output metadata. A quasi-static residual velocity may be requested only with a
documented approximation.

For absolute acceleration, the dynamic modal term is multiplied by $-\omega^{2}$
relative to the relative-displacement transfer, and the rigid-body ground acceleration
is added. Using the sign convention $q_i = -\Gamma_i H_i a_g$, the result for a single
input is

$$
\mathbf a_{\mathrm{abs}}(\mathbf x,\omega) =
\left[
\mathbf r_k(\mathbf x)
+
\omega^2
\sum_{i=1}^{n_m}
\boldsymbol\phi_i(\mathbf x)\Gamma_i^k H_i(\omega)
\right]
a_{g,k}(\omega).
$$

The first term is the ground acceleration; the second is the relative acceleration of
the retained modes. The residual displacement is omitted from the acceleration
transfer by default for the same reason as for velocity.

For stress, replace the displacement basis $\boldsymbol\phi_i$ by the stress basis
$\boldsymbol\sigma_i$ and the residual displacement by the residual stress. The
formulas are identical.

---

## 6. RMS and cumulative RMS

The variance of a scalar response is

$$
\sigma_y^2 = \int_0^\infty S_{yy}(f)\ df.
$$

The 1σ value is

$$
\sigma_y = \sqrt{\sigma_y^2}.
$$

The cumulative RMS up to frequency $f$ is

$$
\sigma_y(f) =
\sqrt{\int_0^f S_{yy}(f')\ df'}.
$$

Here $f'$ is the integration variable and $\sigma_y(f)$ is the cumulative RMS. At
$f = 0$ it is zero and it increases monotonically.

| Symbol | Meaning | Unit |
|---|---|---|
| $\sigma_y^2$ | Variance of the scalar response $y$ | `[y]²` |
| $\sigma_y$ | 1σ value of $y$ | `[y]` |
| $\sigma_y(f)$ | Cumulative RMS of $y$ up to frequency $f$ | `[y]` |

At the upper limit of the defined spectrum, the cumulative RMS equals the reported 1σ
value for that component, up to integration error.

### 6.1 Integration error

The integration must report an estimated error. A response PSD with sharp resonant
peaks requires refinement around each natural frequency. A fixed uniform grid is not
sufficient for lightly damped structures.

---

## 7. PSD interpolation

### 7.1 Table format

A PSD is defined by points

$$
(f_1,S_1), (f_2,S_2), \ldots, (f_n,S_n),
\qquad
0 \le f_1 < f_2 < \cdots < f_n.
$$

Duplicate or decreasing frequencies are invalid. Negative PSD values are invalid.
Here $S_i$ is the one-sided PSD value at $f_i$ and $n$ is the number of table points.

### 7.2 Linear interpolation

For $f_i \le f \le f_{i+1}$,

$$
S(f) =
S_i
+
\frac{S_{i+1}-S_i}{f_{i+1}-f_i}
(f-f_i).
$$

Linear interpolation is robust and accepts zero values.

### 7.3 Log-log interpolation

For positive $S_i$ and $S_{i+1}$,

$$
S(f) =
S_i
\left(\frac{f}{f_i}\right)^{p},
\qquad
p =
\frac{\ln(S_{i+1}/S_i)}{\ln(f_{i+1}/f_i)}.
$$

The exponent $p$ is the local slope of the spectrum in log-log coordinates.

Log-log interpolation is the default for measured acceleration spectra because it
preserves the power-law shape between breakpoints.

If a value is zero, log-log interpolation is undefined. The solver either rejects the
table with a clear message or switches to linear interpolation for that segment and
records the switch. The default is to reject zero values when log-log is requested.

### 7.4 Piecewise constant

A piecewise-constant option may be provided for compatibility with legacy test
specifications. It is not the default and must be stated explicitly.

### 7.5 Extrapolation

No extrapolation beyond the first or last point. The default is zero outside the
defined band. An error-on-out-of-range option is available.

---

## 8. Numerical integration

### 8.1 Why a fixed grid is insufficient

The transfer function of a lightly damped mode has a half-power bandwidth

$$
\Delta f_{\mathrm{3dB}} \approx 2\zeta f_i.
$$

For $\zeta = 0.01$ and a natural frequency of 1000 frequency units, the bandwidth is
about 20 frequency units. A uniform grid with a 10-unit step barely resolves it; a
1-unit step resolves it but is expensive over a wide band. The integrator must refine
around the peaks.

### 8.2 Integration grid

The integration grid is the union of:

- all input PSD breakpoints;
- the lower and upper bounds of the requested frequency range;
- for each retained mode, points around $f_i$ covering several half-power bandwidths;
- adaptive refinement points chosen by the quadrature error estimate;
- optionally, user-specified output frequencies for curves.

The grid is not required to be uniform.

### 8.3 Quadrature

The default is adaptive Gauss–Kronrod quadrature on each interval, with a relative and
an absolute tolerance. The relative tolerance is unit-independent. The absolute
tolerance is interpreted in the model unit system of the integrand and must be derived
from a reference value such as the integral maximum, so that it scales with the
declared system. The integrand for the modal covariance is complex; the real part is
the covariance contribution.

For a mode pair $i,j$, the integrand is

$$
g_{ij}(f) =
H_i(2\pi f)H_j^{\ast}(2\pi f)S_{ij}(f).
$$

The covariance entry is the real part of the integral:

$$
C_{ij} =
\Gamma_i\Gamma_j
\int_0^\infty
\mathrm{Re}\left[g_{ij}(f)\right]\ df.
$$

Near $f_i$ and $f_j$, the integrand varies rapidly. The refinement must use the
half-power bandwidth of both modes.

| Symbol | Meaning | Unit |
|---|---|---|
| $g_{ij}(f)$ | Integrand of one mode-pair covariance entry | `[q_i q_j]/[f]` |
| $C_{ij}$ | Covariance entry between modal coordinates $i$ and $j$ | `[q_i q_j]` |
| $S_{ij}(f)$ | Input cross-spectral density applied to the mode pair | `g²/[f]` |

### 8.4 Closed-form fallbacks

For a white PSD and well-separated modes, the CQC correlation formula from document 03
may be selected as an alternative combination path. It is not the primary method when
the input spectrum is arbitrary.

### 8.5 Integration limits

The default lower limit is the lower bound of the defined PSD, or zero if the PSD is
defined from zero. The default upper limit is the upper bound of the defined PSD. The
user may request a narrower band; the report states that the result is band-limited
and is not the full-band RMS.

### 8.6 Generalised covariance

For multiple inputs, the modal covariance is

$$
C_{ij} =
\sum_{k=1}^{n_{\mathrm{in}}}
\sum_{l=1}^{n_{\mathrm{in}}}
\Gamma_i^k\Gamma_j^l
\int_0^\infty
\mathrm{Re}\left[
H_i(\omega)H_j^{\ast}(\omega)S_{kl}(\omega)
\right]\ d\omega,
$$

with $S_{kl}(\omega) = S_{kl}(f)/(2\pi)$. Equivalently, in $f$,

$$
C_{ij} =
\sum_{k=1}^{n_{\mathrm{in}}}
\sum_{l=1}^{n_{\mathrm{in}}}
\Gamma_i^k\Gamma_j^l
\int_0^\infty
\mathrm{Re}\left[
H_i(2\pi f)H_j^{\ast}(2\pi f)S_{kl}(f)
\right]\ df.
$$

The result is real and symmetric. The residual terms are included through the
generalised-coordinate formulation in document 03.

---

## 9. Peak factor

### 9.1 Instantaneous sigma versus peak

A 1σ field is an instantaneous standard deviation. It is not the maximum response over
a time interval.

For a stationary Gaussian process observed over duration $T$, the expected peak factor
is approximately

$$
\kappa_p =
\sqrt{2\ln(\nu_0 T)}
+
\frac{0.5772}{\sqrt{2\ln(\nu_0 T)}},
$$

where $\nu_0$ is the mean zero-crossing rate. For a narrow-band process near frequency
$f_0$, $\nu_0 \approx f_0$.

The expected peak is

$$
x_{\mathrm{peak}} \approx \kappa_p\ \sigma_x.
$$

| Symbol | Meaning | Unit |
|---|---|---|
| $\kappa_p$ | Expected peak factor for a stationary Gaussian process | – |
| $\nu_0$ | Mean zero-crossing rate | `1/[T]` |
| $T$ | Observation duration | `[T]` |
| $x_{\mathrm{peak}}$ | Expected peak value over the duration $T$ | `[x]` |

### 9.2 Three-sigma convention

The common $3\sigma$ value is a probability statement:

$$
P(\lvert x\rvert > 3\sigma) \approx 0.0027
$$

at a given instant for a Gaussian process. It is not a fatigue limit and not a
guarantee.

### 9.3 Non-Gaussian quantities

The von Mises stress is a nonlinear function of Gaussian stress components. Its
distribution is not Gaussian. Do not apply a Gaussian peak factor to von Mises without
a documented approximation and a warning. The primary von Mises output is the RMS
value defined in document 04.

---

## 10. References

1. S. O. Rice, "Mathematical analysis of random noise", Bell System Technical Journal,
   1944–1945.
2. Newland, *An Introduction to Random Vibrations, Spectral and Wavelet Analysis*.
3. Bendat and Piersol, *Random Data: Analysis and Measurement Procedures*.
4. Wirsching, Paez, and Ortiz, *Random Vibrations: Theory and Practice*.
5. Ansys Mechanical APDL Structural Analysis Guide, random vibration analysis.
6. CalculiX CrunchiX User's Manual, frequency-domain and modal result output.
