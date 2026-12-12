# 03 — Random Vibration and PSD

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

The reported 1σ field is this standard deviation.

### 1.2 Autocorrelation

The autocorrelation function is

$$
R_{xx}(\tau) = \mathbb E[x(t)x(t+\tau)].
$$

For a stationary process, $R_{xx}(0) = \sigma_x^{2}$.

### 1.3 Power spectral density

The Wiener–Khinchin relation defines the two-sided PSD:

$$
S_{xx}^{\mathrm{two}}(f) =
\int_{-\infty}^{\infty}
R_{xx}(\tau)e^{-i2\pi f\tau}\ d\tau.
$$

The inverse relation is

$$
R_{xx}(\tau) =
\int_{-\infty}^{\infty}
S_{xx}^{\mathrm{two}}(f)e^{i2\pi f\tau}\ df.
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

RandoliX uses the one-sided convention everywhere.

---

## 2. Input acceleration PSD

### 2.1 Definition

The input is a one-sided acceleration PSD

$$
S_a(f) \quad [\mathrm{g^2/Hz}], \qquad f \ge 0.
$$

The physical acceleration PSD is

$$
S_a^{\mathrm{SI}}(f) = g^2 S_a(f),
\qquad g = 9.80665\ \mathrm{m/s^2}.
$$

For a model in millimetres,

$$
S_a^{\mathrm{mm}}(f) = (9806.65)^2 S_a(f)
\quad [\mathrm{mm^2/s^4/Hz}].
$$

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
S_q(f) = \left|H_d(2\pi f)\right|^2 S_a^{\mathrm{SI}}(f).
$$

### 3.2 Relative velocity

Differentiating $q$ in the frequency domain multiplies it by $i\omega$:

$$
H_v(\omega) = -i\omega H_d(\omega) =
\frac{-i\omega}{\omega_0^2-\omega^2+2i\zeta\omega_0\omega}.
$$

The sign is irrelevant for an auto-spectrum but must be kept for a cross-spectrum.

### 3.3 Absolute acceleration

The absolute acceleration is

$$
a_{\mathrm{abs}}(t) = \ddot q(t) + a_g(t).
$$

Because $q = -H_d a_g$, the relative acceleration is $\ddot q = +\omega^{2} H_d a_g$. In the frequency
domain,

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

The absolute acceleration PSD in `g²/Hz` is

$$
S_{aa}(f) =
\left|H_{aa}(2\pi f)\right|^2 S_a(f).
$$

Because both input and output are expressed in $g$, the transfer function is
dimensionless and the `g²` factor cancels.

### 3.4 White-noise approximations

For a white one-sided PSD $S_a$ (constant over the relevant band) and light damping,
the relative displacement variance is approximately

$$
\sigma_q^2
\approx
\frac{S_a^{\mathrm{SI}}(f_0)}{8\zeta\omega_0^3}.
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

---

## 4. Example hand calculation

Consider a single mode with

| Quantity | Value |
|---|---:|
| Natural frequency | $f_0 = 100\ \mathrm{Hz}$ |
| Damping ratio | $\zeta = 0.02$ |
| Input PSD | $S_a = 0.1\ \mathrm{g}^2/\mathrm{Hz}$, white from 20 Hz to 2000 Hz |

Relative displacement:

$$
\omega_0 = 2\pi(100) = 628.3185\ \mathrm{rad/s},
$$

$$
S_a^{\mathrm{SI}} = 0.1 \times 9.80665^2
= 9.6170\ \mathrm{m^2/s^4/Hz},
$$

$$
\sigma_q^2
\approx
\frac{9.6170}{8(0.02)(628.3185)^3} =
2.423\times10^{-7}\ \mathrm{m^2},
$$

$$
\sigma_q \approx 4.92\times10^{-4}\ \mathrm{m}
= 0.492\ \mathrm{mm}.
$$

Absolute acceleration:

$$
\sigma_{aa}^2
\approx
\frac{\pi(100)(0.1)}{4(0.02)} =
392.7\ \mathrm{g^2},
$$

$$
\sigma_{aa} \approx 19.8\ \mathrm{g}.
$$

The 3σ acceleration estimate is approximately `59.4 g`. This is a peak estimate for a
Gaussian response, not a guarantee and not a substitute for the full spectrum.

---

## 5. Modal superposition

### 5.1 Single input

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

The term $\psi_k$ is the residual vector from document 02. It has unit transfer because it
is multiplied directly by the base acceleration.

### 5.2 Multiple inputs

For inputs $k = 1,\ldots,n_{\mathrm{in}}$,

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

### 5.3 Response PSD at a point

For a scalar response component $y$ at a point, define the transfer vector

$$
\mathbf T_y(\omega) =
\begin{bmatrix}
T_{y,1}(\omega) & \cdots & T_{y,n_m}(\omega) & T_{y,\psi_1} & \cdots
\end{bmatrix}.
$$

Then

$$
S_{yy}(\omega) =
\mathbf T_y(\omega)\ 
\mathbf S_a(\omega)\ 
\mathbf T_y^H(\omega),
$$

where $S_a$ is the input cross-spectral matrix. For a single input, this reduces to

$$
S_{yy}(\omega) =
\left|\mathbf T_y(\omega)\right|^2 S_a(\omega).
$$

If the transfer is parameterized by $\omega$ and the input PSD is tabulated in $f$, write

$$
S_{yy}(f) =
\left|\mathbf T_y(2\pi f)\right|^2 S_a(f).
$$

Do not additionally apply $S_a(f) = 2\pi S_a(\omega)$. The alternative route is to
convert the input density first, $S_a(\omega) = S_a(f)/(2\pi)$, and then use
$S_{yy}(\omega) = \left\lvert T_y(\omega)\right\rvert^2 S_a(\omega)$. Applying both conversions
double-count the $2\pi$ factor.

### 5.4 Displacement, velocity, acceleration

For a displacement component, $T_y$ contains the modal displacement and residual
displacement.

For velocity, multiply each dynamic modal term by $i\omega$:

$$
\mathbf v(\mathbf x,\omega) =
\left[
-i\omega
\sum_{i=1}^{n_m}
\boldsymbol\phi_i(\mathbf x)\Gamma_i^k H_i(\omega)
\right]
a_{g,k}(\omega).
$$

The residual vector is a quasi-static displacement correction. Its time derivative is
not represented by the retained modal basis. The default is therefore to omit the
residual term from velocity and acceleration outputs and to state that choice in the
output metadata. A quasi-static residual velocity may be requested only with a
documented approximation.

For absolute acceleration, the dynamic modal term is multiplied by $-\omega^{2}$ relative to
the relative-displacement transfer, and the rigid-body ground acceleration is added.
Using the sign convention $q_i = -\Gamma_i H_i a_g$, the result for a single input is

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
the retained modes. The residual displacement is omitted from the acceleration transfer
by default for the same reason as for velocity.

For stress, replace the displacement basis $\varphi_i$ by the stress basis $\sigma_i$ and the
residual displacement by the residual stress. The formulas are identical.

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
\left(\frac{f}{f_i}\right)^{m},
\qquad
m =
\frac{\ln(S_{i+1}/S_i)}{\ln(f_{i+1}/f_i)}.
$$

Log-log interpolation is the default for measured acceleration spectra because it
preserves the power-law shape between breakpoints.

If a value is zero, log-log interpolation is undefined. The solver must either:

- reject the table with a clear message, or
- switch to linear interpolation for that segment and record the switch.

The default is to reject zero values when log-log is requested.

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

For $\zeta = 0.01$ and $f_i = 1000\ \mathrm{Hz}$, the bandwidth is about `20 Hz`. A uniform grid with
a 10 Hz step barely resolves it; a 1 Hz step resolves it but is expensive over a wide
band. The integrator must refine around the peaks.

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
absolute tolerance. The integrand for $C_{ij}$ is complex; real and imaginary parts are
integrated separately.

For a mode pair `i,j`, the integrand is

$$
g_{ij}(f) =
H_i(2\pi f)H_j^{\ast}(2\pi f)S_{ij}(f).
$$

Near $f_i$ and $f_j$, the integrand varies rapidly. The refinement must use the
half-power bandwidth of both modes.

### 8.4 Closed-form fallbacks

For a white PSD and well-separated modes, the CQC correlation formula from document 04
may be used as a cross-check. It is not the primary method when the input spectrum is
arbitrary.

### 8.5 Integration limits

The default lower limit is the lower bound of the defined PSD, or zero if the PSD is
defined from zero. The default upper limit is the upper bound of the defined PSD. The
user may request a narrower band; the report must state that the result is band-limited
and is not the full-band RMS.

---

## 9. Peak factor

### 9.1 Instantaneous sigma versus peak

A 1σ field is an instantaneous standard deviation. It is not the maximum response over
a time interval.

For a stationary Gaussian process observed over duration $T$, the expected peak factor
is approximately

$$
\eta =
\sqrt{2\ln(\nu_0 T)}
+
\frac{0.5772}{\sqrt{2\ln(\nu_0 T)}},
$$

where $\nu_0$ is the mean zero-crossing rate. For a narrow-band process near frequency
$f_0$, $\nu_0 \approx f_0$.

The expected peak is

$$
x_{\mathrm{peak}} \approx \eta\ \sigma_x.
$$

### 9.2 3σ convention

The common $3\sigma$ value is a probability statement:

$$
P(|x| > 3\sigma) \approx 0.0027
$$

at a given instant for a Gaussian process. It is not a fatigue limit and not a
guarantee.

### 9.3 Non-Gaussian quantities

The von Mises stress is a nonlinear function of Gaussian stress components. Its
distribution is not Gaussian. Do not apply a Gaussian peak factor to von Mises without
a documented approximation and a warning. The primary output is the von Mises RMS.

---

## 10. Units of common outputs

| Output | PSD unit | RMS unit |
|---|---|---|
| Base acceleration | `g²/Hz` | $g$ |
| Absolute acceleration | `g²/Hz` | $g$ |
| Relative displacement | `(model length)²/Hz` | model length |
| Relative velocity | `(model length/s)²/Hz` | model length/s |
| Stress component | `(model stress)²/Hz` | model stress |
| von Mises | not written as a curve | model stress |

The von Mises stress is reported only as a 1σ RMS field. It has no documented PSD
curve because it is a quadratic functional of the stress components; see document 06.

If the model uses millimetres and megapascals, displacement PSD is `mm²/Hz` and stress
PSD is `MPa²/Hz`. The metadata must state the unit explicitly.

---

## 11. Example sizes

For a 300-mode model and a 2000-point frequency grid:

| Quantity | Size |
|---|---:|
| Modal covariance matrix | 300 × 300 = 90 000 entries |
| Transfer vector per output component | 300 complex values = 4.8 kB |
| Transfer matrix for 100 selected nodes, 3 components | 100 × 3 × 300 complex = 1.44 MB |
| Response PSD for 100 nodes, 3 components, 2000 frequencies | 4.8 MB |
| Full-field covariance path | 3 × 3 per node, independent of frequency count |

The full-field path is preferred for all-node fields because its cost grows with nodes
and modes, not with the frequency grid. The frequency path is used for the requested
PSD curves at selected element-set nodes.

---

## 12. Validation ideas

1. **SDOF white noise.** Compare the numerical integral with the closed-form
   approximation in Section 3.4.
2. **SDOF harmonic input.** A narrow-band PSD around $f_0$ must reproduce the
   analytical transfer-function peak.
3. **Unit conversion.** Doubling $S_a$ in `g²/Hz` must double the variance, not the
   RMS.
4. **PSD integration.** The integral of a constant PSD over a band must equal
   $S \times \text{bandwidth}$.
5. **Interpolation.** Log-log interpolation must reproduce a pure power law exactly.
6. **Band limit.** Integrating only part of the band must produce a cumulative RMS
   smaller than the full-band value.
7. **Zero outside band.** A PSD defined on `[20, 2000] Hz` must produce zero response
   from modes outside that band only through the transfer function, not through
   negative or extrapolated PSD values.
8. **Parseval check.** For a synthetic time history, the PSD integral must match the
   time-domain variance within the documented tolerance.
9. **Peak refinement.** Refining the grid around a resonance must converge the
   covariance entry to the adaptive-quadrature reference.
10. **Sign of cross terms.** Conjugate symmetry must be preserved:
    $C_{ij} = C_{ji}^{\ast}$.

---

## 13. References

1. S. O. Rice, "Mathematical analysis of random noise", Bell System Technical Journal,
   1944–1945.
2. Newland, *An Introduction to Random Vibrations, Spectral and Wavelet Analysis*.
3. Bendat and Piersol, *Random Data: Analysis and Measurement Procedures*.
4. Wirsching, Paez, and Ortiz, *Random Vibrations: Theory and Practice*.
5. Ansys Mechanical APDL Structural Analysis Guide, random vibration analysis.
6. CalculiX CrunchiX User's Manual, frequency-domain and modal result output.
