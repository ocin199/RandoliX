# 04 — Stress and Displacement Results

This document defines the result quantities that RandoliX produces from the modal
solution: displacement covariance, stress covariance, 1σ component fields, the RMS von
Mises stress, the RMS displacement magnitude, residual corrections, and PSD response
curves at nodes selected through element sets.

The stress basis is **Path A**: CalculiX writes modal stresses, and RandoliX combines
them. RandoliX does not perform element stress recovery.

---

## 1. Output selection

Stress and displacement results are user-selectable. The control deck decides:

- which displacement components are written;
- whether the displacement magnitude is written;
- which stress components are written;
- whether von Mises is written;
- which node or element sets define the output scope;
- which element sets define PSD curve locations;
- which output formats are written.

An output that is not requested is not computed and not written.

### 1.1 Displacement components

| Label | Meaning | Unit |
|---|---|---|
| `UX` | 1σ displacement in global $x$ | model length |
| `UY` | 1σ displacement in global $y$ | model length |
| `UZ` | 1σ displacement in global $z$ | model length |
| `UMAG` | RMS displacement magnitude | model length |

The displacement components are zero-mean Gaussian, so their 1σ value is also their
RMS value. `UMAG` is different: it is the RMS of a non-negative quantity. It is the
square root of the expected squared magnitude:

$$
u_{\mathrm{mag,rms}} =
\sqrt{\mathbb E\left[u_x^2+u_y^2+u_z^2\right]} =
\sqrt{\mathrm{tr}\left(\mathbf C_u\right)}.
$$

This equals
$\sqrt{\sigma_{ux}^{2} + \sigma_{uy}^{2} + \sigma_{uz}^{2}}$ because the trace is the
sum of the component variances. It is not the standard deviation of the magnitude and
must be labelled as an RMS value, not as 1σ.

### 1.2 Stress components

| Label | Meaning | Unit |
|---|---|---|
| `SXX` | 1σ normal stress $\sigma_{xx}$ | model stress |
| `SYY` | 1σ normal stress $\sigma_{yy}$ | model stress |
| `SZZ` | 1σ normal stress $\sigma_{zz}$ | model stress |
| `SXY` | 1σ shear stress $\tau_{xy}$ | model stress |
| `SYZ` | 1σ shear stress $\tau_{yz}$ | model stress |
| `SZX` | 1σ shear stress $\tau_{zx}$ | model stress |
| `VMISES` | RMS von Mises stress | model stress |

All component values are positive standard deviations. A shear component's 1σ value
does not carry a sign; the sign of a zero-mean Gaussian shear stress is not defined by
its standard deviation.

`VMISES` is the square root of the expected value of the squared von Mises stress. It
is an RMS value, not a standard deviation, because the von Mises stress is
non-negative and not Gaussian. The definition is in Section 5.

### 1.3 Optional quantities

The following may be requested, but they are not defaults:

- principal values of the 1σ stress tensor (diagnostic only, see Section 6);
- displacement/velocity/acceleration PSD curves;
- stress component PSD curves;
- peak factors.

---

## 2. Displacement covariance

At a node or point $p$, collect the displacement basis vectors:

$$
\boldsymbol\phi_i(p) =
\begin{bmatrix}
\phi_{i,x}(p) & \phi_{i,y}(p) & \phi_{i,z}(p)
\end{bmatrix}^T.
$$

The displacement covariance is

$$
\mathbf C_u(p) =
\sum_{i=1}^{n_m}
\sum_{j=1}^{n_m}
\boldsymbol\phi_i(p)\
\boldsymbol\phi_j^T(p)\
C_{ij}
+
\text{residual terms}.
$$

With the generalized coordinate formulation,

$$
\mathbf C_u(p) =
\mathbf A_u(p)\
\mathbf C_z\
\mathbf A_u^T(p),
$$

where $\mathbf A_u(p)$ is $3 \times n_z$ and $\mathbf C_z$ is the generalized
covariance matrix from document 03.

The diagonal entries are the component variances:

$$
C_{u,xx} = \mathbb E[u_x^2],
\qquad
C_{u,yy} = \mathbb E[u_y^2],
\qquad
C_{u,zz} = \mathbb E[u_z^2].
$$

The 1σ components are

$$
u_{x,1\sigma} = \sqrt{C_{u,xx}},
\qquad
u_{y,1\sigma} = \sqrt{C_{u,yy}},
\qquad
u_{z,1\sigma} = \sqrt{C_{u,zz}}.
$$

The off-diagonal entries describe correlation between components. They are not written
as separate fields by default, but they are used for the magnitude and for any
direction-dependent quantity.

### 2.1 Velocity and acceleration

For velocity, the dynamic part of the response cross-spectral matrix is obtained by
multiplying the dynamic displacement transfer by $i\omega$:

$$
\mathbf S_{vv}(p,\omega) =
\omega^2\ \mathbf S_{uu,\mathrm{dyn}}(p,\omega).
$$

The velocity covariance is the integral of $\mathbf S_{vv}$ over frequency. It is not
obtained by multiplying the integrated displacement covariance by a single frequency.
The residual vector is a quasi-static displacement correction; its time derivative is
not represented by the retained modal basis. The default is to omit it from velocity
output and to state that choice in the metadata.

For absolute acceleration, the transfer includes the rigid-body ground acceleration
term. Using the sign convention $q_i = -\Gamma_i H_i a_g$, the relative acceleration of
the retained modes is $+\omega^{2} \boldsymbol\phi_i \Gamma_i H_i$, so for a single
input in direction $k$,

$$
\mathbf a_{\mathrm{abs}}(p,\omega) =
\left[
\mathbf r_k(p)
+
\omega^2
\sum_{i=1}^{n_m}
\boldsymbol\phi_i(p)\Gamma_i^k H_i(\omega)
\right]
a_{g,k}(\omega).
$$

The first term is the ground acceleration; the second is the relative acceleration of
the retained modes. The residual displacement is omitted from the acceleration transfer
by default. Treating it as a frequency-independent displacement transfer would add a
$-\omega^{2}\boldsymbol\psi_k$ term that grows without bound and is not physically
valid at high frequency. If a user requests a residual acceleration approximation, the
approximation and its validity range are documented and reported.

---

## 3. Stress basis from CalculiX

### 3.1 Modal stress output

CalculiX writes modal stresses when the modal step requests element stress output. For
each mode $i$, the result file contains a nodal stress field

$$
\boldsymbol\sigma_i(p) =
\begin{bmatrix}
\sigma_{i,xx} & \sigma_{i,yy} & \sigma_{i,zz} &
\tau_{i,xy} & \tau_{i,yz} & \tau_{i,zx}
\end{bmatrix}^T.
$$

RandoliX reads this field and uses it as the stress basis. It does not apply
$\mathbf D\mathbf B$ to the modal displacements.

### 3.2 Normalization

The modal stresses inherit the eigenvector normalization. If the mode shape is
mass-normalized, the stress basis is the stress per unit modal coordinate:

$$
\boldsymbol\sigma_i = \mathbf D\mathbf B\boldsymbol\phi_i.
$$

There is no separate stress normalization. The physical stress is
$\boldsymbol\sigma_i q_i$.

### 3.3 Nodal values

CalculiX writes nodal values after its own extrapolation and averaging. RandoliX does
not repeat the element-to-node extrapolation.

`*EL FILE` normally produces one averaged value per node and mode. If a result file
contains more than one value for the same node and mode, RandoliX stops with a
diagnostic that names the node and mode. It does not silently average or select one of
the values. The fix is to regenerate the CalculiX output with the intended averaging
setting.

### 3.4 Coordinate system

Stress components must be expressed in a known coordinate system. Version 1.0 supports
global stress components only. If a CalculiX result stores local stress components, the
reader must either transform them to global using the orientation data from the model
deck, or stop with a clear diagnostic. Mixing global and local components within one
combination is a fatal error.

The transformation is

$$
\boldsymbol\sigma_{\mathrm{global}} =
\mathbf T_\sigma
\boldsymbol\sigma_{\mathrm{local}},
$$

where $\mathbf T_\sigma$ is the $6 \times 6$ stress transformation matrix built from
the direction cosines of the local frame. The direction cosines must come from
`*ORIENTATION`, the element local frame, or an equivalent documented source. If the
frame cannot be determined, the run stops.

### 3.5 Missing modal stresses

If stress output is requested and the modal stress fields are missing, the run stops
with an instruction to rerun CalculiX with element stress output. A displacement-only
run may continue.

---

## 4. Stress covariance

At a node or point $p$, collect the stress basis vectors:

$$
\mathbf A_\sigma(p) =
\begin{bmatrix}
\boldsymbol\sigma_1(p) & \cdots & \boldsymbol\sigma_{n_m}(p) &
\boldsymbol\sigma_{\mathrm{res},1}(p) & \cdots
\end{bmatrix}.
$$

The stress covariance is

$$
\mathbf C_\sigma(p) =
\mathbf A_\sigma(p)\
\mathbf C_z\
\mathbf A_\sigma^T(p).
$$

$\mathbf C_\sigma$ is a $6 \times 6$ real symmetric matrix:

$$
\mathbf C_\sigma =
\begin{bmatrix}
C_{11} & C_{12} & C_{13} & C_{14} & C_{15} & C_{16} \\
C_{21} & C_{22} & C_{23} & C_{24} & C_{25} & C_{26} \\
C_{31} & C_{32} & C_{33} & C_{34} & C_{35} & C_{36} \\
C_{41} & C_{42} & C_{43} & C_{44} & C_{45} & C_{46} \\
C_{51} & C_{52} & C_{53} & C_{54} & C_{55} & C_{56} \\
C_{61} & C_{62} & C_{63} & C_{64} & C_{65} & C_{66}
\end{bmatrix},
$$

with indices `1..6` corresponding to `xx, yy, zz, xy, yz, zx`.

The diagonal entries are the component variances:

$$
C_{11} = \mathbb E[\sigma_{xx}^2],
\quad
C_{22} = \mathbb E[\sigma_{yy}^2],
\quad
\ldots
$$

The 1σ component values are

$$
\sigma_{xx,1\sigma} = \sqrt{C_{11}},
\qquad
\sigma_{yy,1\sigma} = \sqrt{C_{22}},
\qquad
\ldots
$$

### 4.1 Explicit modal sum

For a single input and no residual,

$$
\mathbf C_\sigma(p) =
\sum_{i=1}^{n_m}
\sum_{j=1}^{n_m}
\boldsymbol\sigma_i(p)\
\boldsymbol\sigma_j^T(p)\
C_{ij}.
$$

This is the central formula for stress results. The double sum is evaluated through
the covariance factorization, not by a naive loop over all mode pairs at every node.

### 4.2 Residual stress

The residual stress basis is included as an additional static column:

$$
\boldsymbol\sigma_{\mathrm{res},k} =
\boldsymbol\sigma_{\mathrm{st},k} -
\sum_{i=1}^{n_m}
\boldsymbol\sigma_i
\frac{\boldsymbol\phi_i^T\mathbf F_{0,k}}{\omega_i^2} =
\boldsymbol\sigma_{\mathrm{st},k}
+
\sum_{i=1}^{n_m}
\boldsymbol\sigma_i
\frac{\Gamma_i^k}{\omega_i^2}.
$$

Its generalized coordinate is the base acceleration $a_{g,k}(t)$, with unit transfer.
The cross-covariance with the dynamic modes is given in document 03.

---

## 5. Statistically consistent von Mises

### 5.1 Definition

The von Mises stress is

$$
\sigma_{\mathrm{vm}}^2 =
\sigma_{xx}^2+\sigma_{yy}^2+\sigma_{zz}^2
-\sigma_{xx}\sigma_{yy}
-\sigma_{yy}\sigma_{zz}
-\sigma_{zz}\sigma_{xx}
+3\left(\tau_{xy}^2+\tau_{yz}^2+\tau_{zx}^2\right).
$$

In matrix form,

$$
\sigma_{\mathrm{vm}}^2 =
\boldsymbol\sigma^T\mathbf A\boldsymbol\sigma,
$$

with

$$
\mathbf A =
\begin{bmatrix}
1 & -\tfrac12 & -\tfrac12 & 0 & 0 & 0 \\
-\tfrac12 & 1 & -\tfrac12 & 0 & 0 & 0 \\
-\tfrac12 & -\tfrac12 & 1 & 0 & 0 & 0 \\
0 & 0 & 0 & 3 & 0 & 0 \\
0 & 0 & 0 & 0 & 3 & 0 \\
0 & 0 & 0 & 0 & 0 & 3
\end{bmatrix}.
$$

### 5.2 Expected value

Because expectation is linear,

$$
\mathbb E\left[\sigma_{\mathrm{vm}}^2\right] =
\mathrm{tr}\left(\mathbf A\mathbf C_\sigma\right).
$$

Explicitly,

$$
\mathbb E\left[\sigma_{\mathrm{vm}}^2\right] =
C_{11}+C_{22}+C_{33}
-C_{12}-C_{23}-C_{13}
+3\left(C_{44}+C_{55}+C_{66}\right).
$$

The reported von Mises value is the RMS value:

$$
\sigma_{\mathrm{vm,RMS}} =
\sqrt{\mathbb E\left[\sigma_{\mathrm{vm}}^2\right]}.
$$

This is the RMS of the von Mises stress for a zero-mean stress process. It is not the
von Mises stress of the RMS components, and it is not a standard deviation.

### 5.3 Why the naive formula is wrong

The naive approach computes

$$
\sigma_{\mathrm{vm}}^{\mathrm{naive}} =
\sqrt{
\sigma_{xx,1\sigma}^2+\sigma_{yy,1\sigma}^2+\sigma_{zz,1\sigma}^2
-\sigma_{xx,1\sigma}\sigma_{yy,1\sigma}-\cdots
+3\left(\tau_{xy,1\sigma}^2+\cdots\right)
}.
$$

This treats the 1σ component values as if they occurred simultaneously with the same
sign. The actual components fluctuate and are correlated. The correct result uses the
full covariance, including the off-diagonal terms. The naive formula is neither an
upper nor a lower bound in general.

### 5.4 Validation identities

For a uniaxial stress state with only $\sigma_{xx}$ random,

$$
\mathbb E[\sigma_{\mathrm{vm}}^2] = C_{11},
\qquad
\sigma_{\mathrm{vm,RMS}} = \sigma_{xx,1\sigma}.
$$

For pure shear with only $\tau_{xy}$ random,

$$
\mathbb E[\sigma_{\mathrm{vm}}^2] = 3C_{44},
\qquad
\sigma_{\mathrm{vm,RMS}} = \sqrt{3}\ \tau_{xy,1\sigma}.
$$

For hydrostatic stress with
$\sigma_{xx} = \sigma_{yy} = \sigma_{zz} = p$ and zero shear,

$$
\sigma_{\mathrm{vm}} = 0.
$$

These identities are mandatory unit tests.

---

## 6. Principal stresses

The principal values of the 1σ stress tensor are the eigenvalues of

$$
\mathbf S_{1\sigma} =
\begin{bmatrix}
\sigma_{xx,1\sigma} & \tau_{xy,1\sigma} & \tau_{zx,1\sigma} \\
\tau_{xy,1\sigma} & \sigma_{yy,1\sigma} & \tau_{yz,1\sigma} \\
\tau_{zx,1\sigma} & \tau_{yz,1\sigma} & \sigma_{zz,1\sigma}
\end{bmatrix}.
$$

This is a diagnostic construction. It is **not** the RMS of the principal stresses,
because the principal directions rotate with time and the eigenvalues are nonlinear
functions of the components.

If principal values are requested, they are labelled as "principal values of the 1σ
tensor" and accompanied by a warning. They are not output by default.

---

## 7. Stress PSD curves

### 7.1 Component PSD

For a stress component $c$, the response PSD at a node is

$$
S_{\sigma_c\sigma_c}(f) =
\left|
-\sum_{i=1}^{n_m}
\sigma_{i,c}\ \Gamma_i H_i(2\pi f)
+
\sigma_{\mathrm{res},c}
\right|^2
S_a(f)
$$

for a single input, with the sign convention of document 01. For multiple inputs, use
the input transfer vector as in document 02.

The cumulative RMS is

$$
\sigma_{c,\mathrm{rms}}(f) =
\sqrt{\int_0^f S_{\sigma_c\sigma_c}(f')\ df'}.
$$

### 7.2 Von Mises PSD is not a linear transfer

The von Mises stress is a quadratic function of the stress components. Its PSD is not
obtained by a linear transfer function.

The expected squared von Mises stress can be written as an integral of a mean-square
contribution density:

$$
\mathbb E\left[\sigma_{\mathrm{vm}}^2\right] =
\int_0^\infty
\mathrm{tr}\left(\mathbf A\ \mathbf S_\sigma(f)\right)\ df,
$$

where $\mathbf S_{\sigma}(f)$ is the $6 \times 6$ cross-spectral matrix of the stress
components at frequency $f$.

The integrand

$$
q(f) = \mathrm{tr}\left(\mathbf A\ \mathbf S_\sigma(f)\right)
$$

is **not** the PSD of $\sigma_{\mathrm{vm}}^{2}$. The PSD of a quadratic functional of a
Gaussian process involves fourth-order moments and frequency convolutions, not a
pointwise linear combination of the component spectra. Its rigorous evaluation is
outside the current scope.

Therefore:

- component stress PSDs may be written;
- a PSD labelled $\sigma_{\mathrm{vm}}$ is not written;
- a PSD labelled $\sigma_{\mathrm{vm}}^{2}$ is not written;
- the von Mises result is an RMS field, computed from the integrated covariance.

### 7.3 Cross-spectral matrix

For completeness, the stress cross-spectral matrix at frequency $f$ is

$$
\mathbf S_\sigma(f) =
\mathbf T_\sigma(f)\
\mathbf S_a(f)\
\mathbf T_\sigma^H(f),
$$

where $\mathbf T_\sigma$ is the $6 \times n_{\mathrm{in}}$ transfer matrix from input
acceleration to stress components. This matrix is used for component PSDs and for
diagnostic cross-correlations. It is not sufficient to construct a von Mises PSD curve.

---

## 8. PSD curves on element sets

### 8.1 Request semantics

A PSD curve request names an element set, one or more components, and a frequency grid.
The solver:

1. resolves the element set to its unique nodes;
2. orders the nodes deterministically;
3. evaluates the requested transfer functions at each node;
4. writes one curve per node and component;
5. writes the set name, node identifier, component, units, and cumulative RMS.

### 8.2 Resolution rule

For an element set $E$,

$$
\mathcal N(E) =
\bigcup_{e\in E}\mathcal N(e).
$$

A node that belongs to several elements appears once. The output order is ascending
node identifier unless the control deck requests the input order.

### 8.3 Stress at shared nodes

The stress value is the nodal value from the CalculiX modal stress field. CalculiX
averages the element contributions before writing. RandoliX does not recompute
stresses per element. If the result file contains duplicate values for a node, the
reader stops as described in Section 3.3.

### 8.4 Frequency grid

The frequency grid for curves is the union of:

- the requested output frequencies;
- the PSD breakpoints;
- resonance refinement points for the retained modes.

The written curve uses the requested output frequencies, with the response evaluated
there. The integration for RMS uses the refined grid internally. The report states the
integration grid and the error estimate.

### 8.5 Curve metadata

Each curve carries:

- run identifier;
- input file;
- element set name;
- node identifier;
- component;
- unit;
- frequency unit;
- PSD unit;
- RMS unit;
- modal basis identifier;
- PSDCOM settings;
- RESVEC status;
- software version.

---

## 9. Output fields and formats

### 9.1 Field labels

The FRD writer produces, as requested:

| Block | Components | Meaning |
|---|---|---|
| `DISP` | `D1`, `D2`, `D3` | 1σ displacement components |
| `STRESS` | `SXX`, `SYY`, `SZZ`, `SXY`, `SYZ`, `SZX` | 1σ stress components |
| optional | `UMAG` | RMS displacement magnitude |

The step label states the result type, for example
`RANDOM VIBRATION - RMS (1 SIGMA COMPONENTS)`. It must not imply a static or modal
result.

The six stress components are written so that PrePoMax and CGX can compute the von
Mises stress from them. A separate custom FRD block for von Mises is written only if
the target reader is verified to accept it. Otherwise the statistically consistent RMS
von Mises value is reported in the JSON summary and, if requested, in a CSV field.

### 9.2 Node and element identity

The FRD output uses the original CalculiX node and element identifiers. Renumbering is
not allowed, because PrePoMax and CGX rely on the identity for comparison and
selection.

### 9.3 FRD numeric precision

FRD ASCII uses fixed-width `E12.5` fields, i.e. about six significant digits. Node
identifiers use the short `I5` or long `I10` format. Higher precision is not available
in the ASCII FRD format; if it is required, the result must be written to CSV, JSON, or
a future binary/VTU format. The writer records the chosen FRD format.

### 9.4 CSV curves

The default is a long-format CSV with one row per frequency, node, and component.

Columns, in order:

| Column | Type | Meaning |
|---|---|---|
| `run_id` | text | Run identifier. |
| `elset` | text | Element set that defined the curve group. |
| `node_id` | integer | Node identifier. |
| `component` | text | `AX`, `AY`, `AZ`, `UX`, ..., `SXX`, ... |
| `frequency_hz` | real | Frequency in Hz. |
| `psd` | real | One-sided response PSD. |
| `psd_unit` | text | Unit of `psd`. |
| `cumulative_rms` | real | Cumulative RMS from zero to this frequency. |
| `rms_unit` | text | Unit of `cumulative_rms`. |

A wide layout may be requested for a small number of nodes. The CSV starts with `#`
comment lines containing the run identifier, input deck, element set, component list,
frequency range, units, modal basis identifier, PSDCOM settings, RESVEC status,
software version, and creation time. Numeric values use the invariant culture, a
decimal point, and at least 16 significant digits in CSV (the FRD precision limit does
not apply to CSV).

### 9.5 JSON summary

The JSON summary records the requested fields, the curve groups, the node counts, the
units, the PSDCOM cut report, the RESVEC status, the RMS von Mises values, and the
warnings. The exact schema is part of the output contract; the field names and units
are normative.

### 9.6 Atomic output

Field files are written to a temporary file, flushed, validated, and renamed only
after the run completes successfully. A failed or cancelled run must not leave a file
that looks complete. The file naming and manifest rules are defined in document 06.

---

## 10. Validation ideas

1. **Uniaxial tension.** A random uniaxial stress gives $\sigma_{xx,1\sigma}$ equal to
   the applied RMS and $\sigma_{\mathrm{vm,RMS}}$ equal to the same value; all other
   components zero.
2. **Pure shear.** A random $\tau_{xy}$ gives
   $\sigma_{\mathrm{vm,RMS}} = \sqrt{3}\ \tau_{xy,1\sigma}$.
3. **Hydrostatic stress.** Equal normal stresses with zero shear give zero von Mises
   for every realization and therefore zero RMS.
4. **Rigid-body motion.** A rigid translation or rotation produces zero stress.
5. **Covariance symmetry.** $\mathbf C_\sigma$ is symmetric within tolerance.
6. **Covariance positivity.** All eigenvalues of $\mathbf C_\sigma$ are non-negative
   within tolerance.
7. **von Mises identity.** $\mathrm{tr}(\mathbf A\mathbf C_\sigma)$ equals the direct
   expectation computed from a synthetic ensemble.
8. **Component RMS.** $\sqrt{C_{ii}}$ matches the standard deviation of a synthetic
   time history for component $i$.
9. **Displacement magnitude.** $\sqrt{\mathrm{tr}(\mathbf C_u)}$ matches the RMS of the
   magnitude from a synthetic ensemble.
10. **Residual static limit.** With a constant unit acceleration, modal plus residual
    stress equals the static CalculiX stress.
11. **PSD consistency.** The integral of a component stress PSD matches the
    corresponding covariance diagonal.
12. **Element-set resolution.** A shared node appears once.
13. **FRD round-trip.** PrePoMax imports the file, shows the correct node count, and
    displays the requested fields with the correct labels.
14. **Unit scaling.** Changing the model length unit from m to mm scales displacement
    fields by 1000 and leaves stress fields unchanged when the material and load units
    are converted consistently.
15. **Ansys comparison.** A cantilever or plate with a known PSD agrees with Ansys
    within the documented tolerance for displacement and stress RMS.

---

## 11. References

1. CalculiX CrunchiX User's Manual, `*EL FILE S`, `.frd` stress blocks, nodal
   extrapolation.
2. Ansys Mechanical APDL, random vibration stress results and `PSDCOM`.
3. PrePoMax documentation, CalculiX result import and field display.
4. Timoshenko and Goodier, *Theory of Elasticity*, von Mises and principal stresses.
5. Zienkiewicz, Taylor, and Zhu, *The Finite Element Method*, stress recovery and
   extrapolation.
