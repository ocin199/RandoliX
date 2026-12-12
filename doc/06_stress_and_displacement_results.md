# 06 — Stress and Displacement Results

This document defines the result quantities that RandoliX produces from the modal
solution: displacement covariance, stress covariance, 1σ component fields, the
statistically consistent von Mises stress, residual corrections, and PSD response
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
- which formats are written.

An output that is not requested is not computed and not written. This is a hard rule.

### 1.1 Displacement components

| Label | Meaning | Unit |
|---|---|---|
| `UX` | 1σ displacement in global $x$ | model length |
| `UY` | 1σ displacement in global $y$ | model length |
| `UZ` | 1σ displacement in global $z$ | model length |
| `UMAG` | RMS displacement magnitude | model length |

`UMAG` is the square root of the expected squared magnitude:

$$
u_{\mathrm{mag,rms}} =
\sqrt{\mathbb E\left[u_x^2+u_y^2+u_z^2\right]} =
\sqrt{\mathrm{tr}\left(\mathbf C_u\right)}.
$$

This equals $\sqrt{\sigma_{ux}^{2} + \sigma_{uy}^{2} + \sigma_{uz}^{2}}$ because the trace is the sum of the
component variances. It is not a signed vector magnitude.

### 1.2 Stress components

| Label | Meaning | Unit |
|---|---|---|
| `SXX` | 1σ normal stress $\sigma_{xx}$ | model stress |
| `SYY` | 1σ normal stress $\sigma_{yy}$ | model stress |
| `SZZ` | 1σ normal stress $\sigma_{zz}$ | model stress |
| `SXY` | 1σ shear stress $\tau_{xy}$ | model stress |
| `SYZ` | 1σ shear stress $\tau_{yz}$ | model stress |
| `SZX` | 1σ shear stress $\tau_{zx}$ | model stress |
| `VMISES` | statistically consistent 1σ von Mises | model stress |

All component values are positive standard deviations. A shear component's 1σ value
does not carry a sign; the sign of a zero-mean Gaussian shear stress is not defined by
its standard deviation.

### 1.3 Optional quantities

The following may be requested, but they are not defaults:

- principal values of the 1σ stress tensor (diagnostic only, see Section 6);
- displacement/velocity/acceleration PSD curves;
- stress component PSD curves;
- peak factors;
- reaction or support quantities, if the required basis exists.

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
\mathbf A_u^H(p),
$$

where $A_u(p)$ is $3 \times n_z$ and $C_z$ is the generalized covariance matrix.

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

The velocity covariance is the integral of $S_{vv}$ over frequency. It is not obtained by
multiplying the integrated displacement covariance by a single frequency. The residual
vector is a quasi-static displacement correction; its time derivative is not represented
by the retained modal basis. The default is to omit it from velocity output and to state
that choice in the metadata.

For absolute acceleration, the transfer includes the rigid-body ground acceleration
term. Using the sign convention $q_i = -\Gamma_i H_i a_g$, the relative acceleration of the
retained modes is $+\omega^{2} \varphi_i \Gamma_i H_i$, so for a single input in direction $k$,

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
$-\omega^{2}\psi_k$ term that grows without bound and is not physically valid at high frequency.
If a user requests a residual acceleration approximation, the approximation and its
validity range must be documented and reported.

---

## 3. Stress basis from CalculiX

### 3.1 Modal stress output

CalculiX writes modal stresses when the modal step requests element stress output.
For each mode $i$, the result file contains a nodal stress field

$$
\boldsymbol\sigma_i(p) =
\begin{bmatrix}
\sigma_{i,xx} & \sigma_{i,yy} & \sigma_{i,zz} &
\tau_{i,xy} & \tau_{i,yz} & \tau_{i,zx}
\end{bmatrix}^T.
$$

RandoliX reads this field and uses it as the stress basis. It does not apply `D B` to
the modal displacements.

### 3.2 Normalization

The modal stresses inherit the eigenvector normalization. If the mode shape is
mass-normalized, the stress basis is the stress per unit modal coordinate:

$$
\boldsymbol\sigma_i = \mathbf D\mathbf B\boldsymbol\phi_i.
$$

There is no separate stress normalization. The physical stress is $\sigma_i q_i$.

### 3.3 Nodal values and averaging

CalculiX writes nodal values after its own extrapolation and averaging. RandoliX does
not repeat the element-to-node extrapolation.

If the result file contains more than one value for the same node and mode, the reader
resolves it with the policy selected by `*OUTPUT STRESS, AVERAGING`:

- `CALCULIX` (default): use the nodal value written by CalculiX. If the file stores
  several entity values for the node, select the one associated with the requested
  element set. Do not average.
- `MEAN`: use the arithmetic mean of the contributing element values in the requested
  element set.

In both cases, record the number of contributions and warn when the choice is ambiguous.
The policy is a duplicate-resolution rule, not a new stress recovery.

### 3.4 Coordinate system

Stress components must be expressed in a known coordinate system. The result metadata
must state whether the values are global or local. If local, the transformation to
global is applied before combination:

$$
\boldsymbol\sigma_{\mathrm{global}} =
\mathbf T_\sigma
\boldsymbol\sigma_{\mathrm{local}},
$$

where $T_\sigma$ is the 6 × 6 stress transformation matrix built from the direction cosines.
Mixing global and local components within one combination is a fatal error. In version
1.0, all written stress fields are in global coordinates.

### 3.5 Missing modal stresses

If stress output is requested and the modal stress fields are missing, the run must
fail with an instruction to rerun CalculiX with element stress output. A
displacement-only run may continue.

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
\mathbf A_\sigma^H(p).
$$

$C_\sigma$ is a 6 × 6 real symmetric matrix:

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
The cross-covariance with the dynamic modes is given in documents 04 and 05.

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
\boxed{
\mathbb E\left[\sigma_{\mathrm{vm}}^2\right] =
C_{11}+C_{22}+C_{33}
-C_{12}-C_{23}-C_{13}
+3\left(C_{44}+C_{55}+C_{66}\right)
}
$$

The reported von Mises 1σ value is

$$
\sigma_{\mathrm{vm},1\sigma} =
\sqrt{\mathbb E\left[\sigma_{\mathrm{vm}}^2\right]}.
$$

This is the RMS of the von Mises stress for a zero-mean stress process. It is not the
von Mises stress of the RMS components.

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

### 5.4 Validation identity

For a uniaxial stress state with only $\sigma_{xx}$ random,

$$
\mathbb E[\sigma_{\mathrm{vm}}^2] = C_{11},
\qquad
\sigma_{\mathrm{vm},1\sigma} = \sigma_{xx,1\sigma}.
$$

For pure shear with only $\tau_{xy}$ random,

$$
\mathbb E[\sigma_{\mathrm{vm}}^2] = 3C_{44},
\qquad
\sigma_{\mathrm{vm},1\sigma} = \sqrt{3}\ \tau_{xy,1\sigma}.
$$

For hydrostatic stress with $\sigma_{xx} = \sigma_{yy} = \sigma_{zz} = p$ and zero shear,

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

If principal values are requested, they must be labeled as "principal values of the 1σ
tensor" and accompanied by a warning. They are not output by default.

---

## 7. Stress PSD curves

### 7.1 Component PSD

For a stress component $c$, the response PSD at a node is

$$
S_{\sigma_c\sigma_c}(f) =
\left|
-\sum_{i=1}^{n_m}
\sigma_{i,c}\ \Gamma_i H_i(f)
+
\sigma_{\mathrm{res},c}
\right|^2
S_a(f)
$$

for a single input, with the sign convention of document 02. For multiple inputs, use
the cross-spectral matrix as in document 05.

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

where $S_{\sigma}(f)$ is the 6 × 6 cross-spectral matrix of the stress components at frequency
$f$.

The integrand

$$
q(f) = \mathrm{tr}\left(\mathbf A\ \mathbf S_\sigma(f)\right)
$$

is **not** the PSD of $\sigma_{\mathrm{vm}}^{2}$. The PSD of a quadratic functional of a Gaussian process
involves fourth-order moments and frequency convolutions, not a pointwise linear
combination of the component spectra. Its rigorous evaluation is outside the current
scope.

Therefore:

- component stress PSDs may be written;
- a PSD labeled $\sigma_{\mathrm{vm}}$ is not written;
- a PSD labeled $\sigma_{\mathrm{vm}}^{2}$ is not written;
- the von Mises result is a 1σ RMS field, computed from the integrated covariance.

The default is to write component stress PSDs and the von Mises RMS field, not a von
Mises PSD curve.

### 7.3 Cross-spectral matrix

For completeness, the stress cross-spectral matrix at frequency $f$ is

$$
\mathbf S_\sigma(f) =
\mathbf T_\sigma(f)\ 
\mathbf S_a(f)\ 
\mathbf T_\sigma^H(f),
$$

where $T_\sigma$ is the 6 × n_in transfer matrix from input acceleration to stress
components. This matrix is used for component PSDs and for diagnostic cross-correlations.
It is not sufficient to construct a von Mises PSD curve.

---

## 8. PSD curves on element sets

### 8.1 Request semantics

A PSD curve request names an element set, one or more components, and a frequency
grid. The solver:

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

A node that belongs to several elements appears once. The output order is ascending node
identifier unless the control deck requests the input order.

### 8.3 Stress at shared nodes

If a node belongs to several elements in the set, the stress value is the nodal value
from the CalculiX modal stress field. The duplicate-resolution policy of Section 3.3
applies. RandoliX does not recompute stresses per element.

### 8.4 Frequency grid

The frequency grid for curves is the union of:

- the requested output frequencies;
- the PSD breakpoints;
- resonance refinement points for the retained modes.

The written curve uses the requested output frequencies, with the response evaluated
there. The integration for RMS uses the refined grid internally. The report states the
integration grid and the error estimate.

### 8.5 Curve metadata

Each curve must carry:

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

## 9. FRD output for PrePoMax

### 9.1 Field blocks

The FRD writer produces, as requested:

| Block | Components | Meaning |
|---|---|---|
| `DISP` | `UX`, `UY`, `UZ` | 1σ displacement components |
| `STRESS` | `SXX`, `SYY`, `SZZ`, `SXY`, `SYZ`, `SZX` | 1σ stress components |
| `MISES` | `MISES` | statistically consistent 1σ von Mises |
| optional | `UMAG` | RMS displacement magnitude |

The step label states the result type, for example `RANDOM VIBRATION - 1 SIGMA`. It must
not imply a static or modal result.

### 9.2 Node and element identity

The FRD output uses the original CalculiX node and element identifiers. Renumbering is
not allowed, because PrePoMax and CGX rely on the identity for comparison and selection.

### 9.3 Units

FRD itself is largely unit-agnostic. The run manifest and the accompanying JSON summary
must state the model unit system and the unit of every field. If the FRD format
supports a text header, the writer must include a clear unit note.

### 9.4 Large models

For large models, the writer streams blocks and never holds the whole field in memory.
The block size is derived from the RAM budget. The output is written to a temporary
file and atomically renamed after a successful flush.

---

## 10. Memory and cost

### 10.1 Per-node result storage

| Quantity | Entries per node | Double storage per node |
|---|---:|---:|
| Displacement 1σ | 3 | 24 B |
| Displacement magnitude | 1 | 8 B |
| Stress 1σ | 6 | 48 B |
| von Mises | 1 | 8 B |
| Stress covariance (unique) | 21 | 168 B |

The covariance is usually computed blockwise and not stored for all nodes. Only the
requested output fields are retained for writing.

### 10.2 Modal stress cache

The modal stress cache is the dominant storage:

$$
M_{\sigma,\mathrm{cache}} =
N \times 6 \times n_m \times 8\ \text{bytes}.
$$

| Nodes | Modes | Cache size |
|---:|---:|---:|
| 100 000 | 300 | 1.44 GB |
| 1 000 000 | 300 | 14.4 GB |
| 15 000 000 | 300 | 216 GB |

This is why modal stresses must be streamed or stored in a compact on-disk cache. A
full in-memory cache is not the default for large models.

### 10.3 Block sizing

For a block of $n_b$ nodes, $n_m$ modes, and six stress components:

$$
M_{\mathrm{block}} =
n_b \times 6 \times n_m \times 8\ \text{bytes}.
$$

For $n_b = 1024$, $n_m = 300$, this is 14.7 MB. For $n_b = 4096$, it is 59 MB. The
solver should choose $n_b$ so that the block plus the covariance factor fits the budget
with a safety margin.

### 10.4 Computational cost

The covariance path costs approximately

$$
O\left(N\ n_z^2\right)
$$

per scalar component, or

$$
O\left(6\ N\ n_z^2\right)
$$

for six stress components, with $n_z = n_m + n_{\mathrm{res}}$. This is the reason the covariance
path is preferred over a frequency loop for full-field results.

---

## 11. Validation ideas

1. **Uniaxial tension.** A random uniaxial stress must give $\sigma_{xx,1\sigma}$ equal to the
   applied RMS and $\sigma_{\mathrm{vm},1\sigma}$ equal to the same value; all other components zero.
2. **Pure shear.** A random $\tau_{xy}$ must give $\sigma_{\mathrm{vm},1\sigma} = \sqrt{3}\ \tau_{xy,1\sigma}$.
3. **Hydrostatic stress.** Equal normal stresses with zero shear must give zero von
   Mises for every realization and therefore zero RMS.
4. **Rigid-body motion.** A rigid translation or rotation must produce zero stress.
5. **Covariance symmetry.** $C_\sigma$ must be symmetric within tolerance.
6. **Covariance positivity.** All eigenvalues of $C_\sigma$ must be non-negative within
   tolerance.
7. **von Mises identity.** $\mathrm{tr}(A C_{\sigma})$ must equal the direct expectation computed
   from a synthetic ensemble.
8. **Component RMS.** $\sqrt{C_{ii}}$ must match the standard deviation of a synthetic
   time history for component $i$.
9. **Displacement magnitude.** $\sqrt{\mathrm{tr}(C_u)}$ must match the RMS of the magnitude
   from a synthetic ensemble.
10. **Residual static limit.** With a constant unit acceleration, modal plus residual
    stress must equal the static CalculiX stress.
11. **PSD consistency.** The integral of a component stress PSD must match the
    corresponding covariance diagonal.
12. **Element-set resolution.** A shared node must appear once, with the documented
    averaging policy.
13. **FRD round-trip.** PrePoMax must import the file, show the correct node count, and
    display the requested fields with the correct labels.
14. **Unit scaling.** Changing the model length unit from m to mm must scale
    displacement fields by 1000 and leave stress fields unchanged when the material and
    load units are converted consistently.
15. **Ansys comparison.** A cantilever or plate with a known PSD must agree with Ansys
    within the documented tolerance for displacement and stress RMS.

---

## 12. References

1. CalculiX CrunchiX User's Manual, `*EL FILE S`, `.frd` stress blocks, nodal
   extrapolation.
2. Ansys Mechanical APDL, random vibration stress results and `PSDCOM`.
3. PrePoMax documentation, CalculiX result import and field display.
4. Timoshenko and Goodier, *Theory of Elasticity*, von Mises and principal stresses.
5. Zienkiewicz, Taylor, and Zhu, *The Finite Element Method*, stress recovery and
   extrapolation.
