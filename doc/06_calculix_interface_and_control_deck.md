# 06 — CalculiX Interface and Control Deck

This document defines the external interfaces of RandoliX: the CalculiX files it reads,
the subset of the CalculiX model deck it needs, and what the PSD control deck must
express.

RandoliX reads CalculiX results. It never launches CalculiX, never edits the model
deck, and never writes into the CalculiX working directory.

---

# Part A — CalculiX Interface

## 1. Read-only contract

The contract is:

- all CalculiX files are inputs;
- the model deck is opened read-only;
- no temporary file is written next to a CalculiX input;
- no CalculiX executable is started;
- no environment variable that changes CalculiX behaviour is set.

If a required file is missing or inconsistent, RandoliX stops with a diagnostic that
names the file and the missing content. It does not attempt to rerun CalculiX.

---

## 2. File types

| File | Content | Required |
|---|---|---|
| `.frd` | Modal displacements and modal stresses; optional static stress fields. | Yes for fields and stress. |
| `.dat` | Eigenfrequencies, participation factors, effective modal mass. | Yes for participation data. |
| `.eig` | Eigenvalues, eigenvectors, stiffness matrix, mass matrix. | Primary source for RESVEC. |
| `.sti` | Stored stiffness matrix (ASCII). | Alternative RESVEC source. |
| `.mas` | Stored mass matrix (ASCII). | Alternative RESVEC source. |
| `.dof` | DOF map for the stored matrices. | Required with `.sti`/`.mas`. |
| Model deck | Nodes, elements, sets, boundary conditions, equations, orientations. | Yes for sets, scopes, and RESVEC. |

A run that only needs displacement fields at existing nodes can proceed with `.frd`
and `.dat`. A run that needs RESVEC needs the matrices and the DOF map. A run that
needs stress needs modal stress blocks in the `.frd`.

---

## 3. Modal result requirements

### 3.1 Frequencies and mode shapes

The modal result must provide:

- the number of modes;
- the eigenvalue or natural frequency of each mode;
- the mode shape at every active degree of freedom;
- the normalization of the mode shape;
- the mode ordering.

CalculiX normalizes every eigenvector with respect to the mass matrix. The generalized
mass is one:

$$
\boldsymbol\phi_i^T\mathbf M\boldsymbol\phi_i = 1.
$$

The normalization is verified against the mass matrix when it is available. A mode with
non-positive generalized mass is invalid.

### 3.2 Participation factors and effective mass

The `.dat` file contains the eigenfrequencies and the participation factors and
effective modal masses for the six rigid-body directions. The participation factor is

$$
\Gamma_i^{k} = \boldsymbol\phi_i^T\mathbf M\mathbf r_k,
$$

where $\mathbf M$ is the $n_{dof}\times n_{dof}$ mass matrix, $\boldsymbol\phi_i$ is the
mass-normalized mode shape of mode $i$, and $\mathbf r_k$ is the unit rigid-body
translation or rotation in direction $k$. This is the same quantity as in document 01.
The effective modal mass is $\left(\Gamma_i^{k}\right)^2$.

RandoliX may read the participation factors directly. If they are missing, it computes
them from the mode shapes and the mass matrix. If neither the `.dat` data nor the mass
matrix is available, participation factors cannot be established and the run stops.

### 3.3 Modal stresses

Modal stresses are required for any stress output. They are present only when the
CalculiX modal step requests element stress output.

The modal stress block must:

- exist for every retained mode used in the stress result;
- use a known coordinate system;
- use a known unit system;
- cover the requested node or element set;
- have the same mode ordering as the displacement and frequency data.

A missing mode in the stress data is a fatal error for a stress run. Silent
interpolation or zero-filling is forbidden.

---

## 4. Recommended CalculiX modal setup

The following settings are requirements, not a runnable deck.

### 4.1 Modal step

| Setting | Requirement |
|---|---|
| Analysis step | `*FREQUENCY` |
| Number of modes | At least the requested retained modes plus a margin. |
| Storage | `STORAGE=YES` to store eigenvalues, eigenvectors, and the matrices in `.eig`. |
| Matrix storage | `SOLVER=MATRIXSTORAGE` only if the ASCII `.sti`/`.mas`/`.dof` route is used instead of `.eig`. |
| Displacement output | `*NODE FILE` with `U`. |
| Stress output | `*EL FILE` with `S`. |
| Output frequency | Every mode, not a subset. |
| Coordinate system | Global, unless a documented local system is required. |

The stress request is the critical one. Without it, the `.frd` contains displacements
but no modal stresses, and RandoliX cannot produce Path A stress results.

`STORAGE=YES` and `SOLVER=MATRIXSTORAGE` are two alternative routes to the matrices.
`MATRIXSTORAGE` writes the ASCII matrix files and stops after that step. It is not
combined with `STORAGE=YES` in the same run.

### 4.2 Static steps for residual stress

For each residual axis, a separate static step produces the stress field for a known
unit acceleration. An arbitrary direction is a linear combination of the axis fields.

| Setting | Requirement |
|---|---|
| Analysis step | `*STATIC` |
| Load | Unit base acceleration in the requested direction. |
| Stress output | `*EL FILE` with `S`. |
| Displacement output | Optional; useful for verification. |
| Reference acceleration | 1 g or 1 `[A]`, declared in the control deck. |
| Supports | Fixed, matching the modal run. |

The static stress fields must use the same material, section, orientation, and unit
system as the modal run.

Only the three global axes are required. An arbitrary direction is a linear combination
of the axis fields, as defined in document 01.

### 4.3 Mode count and frequency range

Choose the mode count so that:

- the highest retained frequency is well above the highest excitation frequency;
- the effective mass fraction is acceptable in every excitation direction;
- the requested stress output exists for every retained mode.

RESVEC corrects the static contribution of omitted modes. It does not replace a
sufficient dynamic mode count.

---

## 5. `.dat` interface

### 5.1 Content

The `.dat` file is a text file. The relevant content is:

- eigenvalues or frequencies;
- participation factors for translation and rotation directions;
- effective modal masses;
- total effective mass.

The exact text layout depends on the CalculiX version and the analysis options.
RandoliX parses the relevant sections with a version-tolerant reader and fails clearly
if a required value is absent.

### 5.2 Mapping modes

Modes are identified by their sequential index in the modal step. The index is
consistent across:

- `.dat` frequencies;
- `.eig` eigenvalues and eigenvectors;
- `.frd` displacement blocks;
- `.frd` stress blocks.

If the ordering is ambiguous, the run stops. It does not guess by frequency proximity.

### 5.3 Units

The `.dat` values are in the declared model unit system. RandoliX does not convert
units; it reads and combines the values in that system and records the declared system
in the run summary. The unit rules are in document 05.

---

## 6. `.frd` interface

### 6.1 Format

The `.frd` file is a text-based result file with:

- node coordinates;
- element connectivity;
- result blocks;
- component definitions;
- step and dataset metadata.

`*EL FILE` produces a completely ASCII `.frd`. `*ELEMENT OUTPUT` produces a mixture of
binary and ASCII. RandoliX reads the ASCII form.

ASCII values use fixed-width `E12.5` fields, i.e. about six significant digits. Node
identifiers use the short `I5` or long `I10` format. Higher precision is not available
in ASCII FRD; it must be carried by a higher-precision format.

The file may contain several steps and several result types. RandoliX selects the modal
step and the requested result blocks.

### 6.2 Modal displacement blocks

The displacement block contains, per mode:

- node identifier;
- three displacement components;
- optionally rotations for shell and beam nodes.

The values are in `[L]`. The mode shape is mass-normalized because CalculiX normalizes
it that way.

### 6.3 Modal stress blocks

The stress block contains, per mode and node:

- six stress components;
- the coordinate system assumed for the components (global by default);
- a unit system inherited from the model.

The values are nodal values after CalculiX extrapolation and averaging. RandoliX does
not re-extrapolate.

`*EL FILE` normally produces one averaged value per node and mode. If the file contains
more than one value for the same node and mode, the reader stops with a diagnostic that
names the node and mode. It does not silently average or select one value.

### 6.4 Coordinate systems

Stress components must be transformed to global coordinates before combination if the
file stores local values. The transformation is

$$
\boldsymbol\sigma_{\mathrm{global}} =
\mathbf Q_\sigma
\boldsymbol\sigma_{\mathrm{local}}.
$$

The direction cosines come from the element or material orientation (`*ORIENTATION`).
If the coordinate system cannot be determined, the run stops. Version 1.0 supports
global stress components only.

### 6.5 Large files

The `.frd` file may be much larger than available memory. The reader:

- scans metadata without loading all blocks;
- streams modal blocks in mode order or node blocks;
- builds a compact binary cache;
- allows the solver to request only the modes and nodes it needs;
- never requires the whole file in memory.

---

## 7. `.eig` interface

### 7.1 Content

With `STORAGE=YES`, the `.eig` file contains:

- eigenvalues;
- eigenvectors;
- stiffness matrix;
- mass matrix.

The file is a Fortran unformatted binary file and stores double-precision values. The
exact record layout is version-sensitive and is not a stable public standard.

### 7.2 Reader strategy

- Parse the header and verify the format version and dimensions.
- Read eigenvalues and eigenvectors in the stored precision.
- Verify the mode count and the DOF count against `.dat` and `.frd`.
- Verify mass normalization if the mass matrix is available.
- Use fixtures generated by supported CalculiX versions.
- If the format is unknown, fall back to `.dat` + `.frd` + `.sti`/`.mas`/`.dof` where
  possible.
- Never guess a binary layout from file size alone.

### 7.3 Matrices

The `.eig` file is the primary RESVEC source because it already contains the stiffness
and mass matrices. RandoliX reads the symmetric matrix storage, reconstructs the
constrained system, and factors it. A mismatch between the `.eig` matrices and the
modal basis is fatal.

---

## 8. `.sti`, `.mas`, and `.dof`

### 8.1 Matrix storage

With `*FREQUENCY, SOLVER=MATRIXSTORAGE`, CalculiX writes:

- `.sti`: the stiffness matrix;
- `.mas`: the mass matrix;
- `.dof`: the degree-of-freedom map.

The `.sti` and `.mas` files are ASCII. Each line contains two integers and one real:
row, column, value. The entries are listed column by column. The `.dof` file is ASCII;
each line has the form `a.b`, where `a` is the node number and `b` is the global degree
of freedom for the corresponding row.

`MATRIXSTORAGE` stops the program after creating these files. It is intended as the
last step of a separate run.

### 8.2 DOF map

The DOF map associates each node and component with an equation number. It is required
to:

- assemble the influence vector $\mathbf r_k$;
- apply boundary conditions;
- map modal vectors to global DOF;
- compute participation factors;
- solve the residual system.

A mismatch between the DOF map and the modal vectors is fatal.

### 8.3 Matrix symmetry

The stiffness and mass matrices are symmetric. The reader verifies the storage
convention and reconstructs the full symmetric matrix or uses a symmetric solver
interface. It does not treat a symmetric half-storage as a full matrix.

### 8.4 Constraints

The stored matrices and the DOF map must reflect the same constraints as the modal
analysis. If the constraints differ, the residual vectors are invalid. The solver
checks the constrained DOF against the model deck and the modal data.

---

## 9. Model deck subset

RandoliX reads only the parts needed for sets, scopes, and RESVEC.

### 9.1 Required keywords

| Keyword | Purpose | Needed for |
|---|---|---|
| `*NODE` | Node coordinates. | Output and set resolution. |
| `*ELEMENT` | Element connectivity and type. | Set resolution and connectivity. |
| `*NSET` | Node sets. | Output scopes. |
| `*ELSET` | Element sets. | Output scopes and curve locations. |
| `*INCLUDE` | Include files. | Deck composition. |
| `*STEP` | Step boundaries. | Modal step identification. |
| `*FREQUENCY` | Modal step identification. | Modal step identification. |
| `*BOUNDARY` | Single-point constraints. | RESVEC. |
| `*EQUATION` | Multi-point constraints. | RESVEC. |
| `*MPC` | Multi-point constraints. | RESVEC. |
| `*ORIENTATION` | Material or element orientation. | Local stress transformation. |

Materials, sections, and density are not needed for the modal combination because the
modal data and the modal stresses come from CalculiX. They are only needed if a
calculation re-derives participation factors or influence vectors from the mass matrix.

### 9.2 Unknown keywords

Keywords that can affect geometry, constraints, orientations, or results are errors if
unsupported. Keywords that are clearly unrelated to the requested result may be
warnings, but the policy is explicit and reported.

### 9.3 Sets

Sets may be defined inline, by generated ranges, or by include files. The reader
supports the forms used by the target models and rejects unsupported generation rules
with a clear message.

An element set resolves to the union of its element nodes:

$$
\mathcal N(\mathcal E) =
\bigcup_{e \in \mathcal E} \mathcal N(e),
$$

where $\mathcal E$ is the element set, $e$ is one element of the set, $\mathcal N(e)$
is the set of nodes of element $e$, and $\mathcal N(\mathcal E)$ is the resulting node
set. A node that belongs to several elements appears once.

---

## 10. Boundary conditions and DOF mapping

### 10.1 Single-point constraints

A constrained degree of freedom is removed from the free system. The constrained
displacement is zero for the base-excitation formulation; the influence vector handles
the prescribed motion. The residual solve uses the constrained stiffness.

### 10.2 Equations and MPCs

Equations couple degrees of freedom. They are eliminated before factorization or
handled with a consistent Lagrange formulation. The choice matches the modal analysis.
Mixing an eliminated modal basis with a Lagrange residual system is invalid.

### 10.3 Free-free models

A free-free model has rigid-body modes and a singular stiffness matrix. RESVEC for a
free-free model requires a supported reference or a projected solve. The naive
factorization of the singular matrix is forbidden.

### 10.4 Shell and beam rotations

Shell and beam nodes carry rotational degrees of freedom. The influence vector for a
base translation has zero rotation at the base unless the support condition imposes a
rotation. The DOF map includes the rotational equations.

---

## 11. Static stress fields for RESVEC

### 11.1 Requirement

Stress RESVEC needs a static stress field for each corrected axis. The field is
produced by a CalculiX static step, not by RandoliX.

### 11.2 Load definition

For a translation axis $k$, apply a unit base acceleration in that direction to the
supported structure. The load may be applied as a gravity load or as an equivalent body
force, as long as it produces the same
$\mathbf F_{0,k} = -\mathbf M\mathbf r_k$.

A base acceleration in $+x$ produces an inertial body force in $-x$. The static field
must follow that sign.

### 11.3 Sign and scale

The static field must use the same sign convention as the residual formula:

$$
\boldsymbol\sigma_{\mathrm{res},k} =
\boldsymbol\sigma_{\mathrm{st},k}
+
\sum_i
\boldsymbol\sigma_i
\frac{\Gamma_i^k}{\omega_i^2}.
$$

If the static load direction is reversed, the residual sign reverses. The control deck
records the direction and the reference acceleration so that the sign is unambiguous.
The per-g to per-acceleration-unit conversion is defined in document 05.

### 11.4 Coverage

The static stress field must cover every node for which a residual-corrected stress is
requested. Missing nodes are an error.

---

## 12. Limitations

- No complex modes or non-proportional damping.
- No nonlinear material or contact behaviour in the random-vibration combination.
- No acoustic or fluid-structure coupling unless the modal data already include it.
- No element stress recovery; Path A only.
- No automatic rerun of CalculiX when data are missing.
- No support for a result file whose mode ordering cannot be established.
- No silent unit conversion between inconsistent systems.
- No multi-support excitation with independent support groups. The excitation is a
  direction at one common base.

---

# Part B — Control Deck

## 13. File model

The deck is a separate text file. It references a CalculiX model deck and CalculiX
result files; it is not a replacement for the CalculiX model deck.

### 13.1 Encoding and line structure

- The deck is a text file.
- The default encoding is UTF-8 without a byte-order mark.
- Lines are terminated by LF or CRLF.
- Leading and trailing whitespace is ignored.
- Blank lines are ignored.
- Keyword lines start with a keyword marker in the first non-blank column.
- Data lines follow the keyword that consumes them.
- A keyword line may carry parameters after the keyword, separated by commas.
- A parameter has a name and a value.
- Parameter and keyword names are case-insensitive.
- File names, set names, and user-defined names preserve case.

The concrete spelling of the keyword marker, the keywords, and the parameter names is
fixed when the parser exists and is covered by a test. Until then this document
specifies only what the deck must be able to express.

### 13.2 Comments

- Full-line comments are supported and ignored.
- A trailing comment starts at a documented introducer character outside a quoted
  string.
- Comments are not allowed inside a quoted string.

### 13.3 Continuation

A keyword line or a data line that ends with a continuation marker continues on the next
line. The continuation is joined with a single space. A continuation may not start a new
keyword.

### 13.4 Includes

An include directive inserts another file at the current position.

- The path is resolved relative to the directory of the including file.
- Absolute paths are allowed only when the deck enables them.
- Include cycles are detected and rejected.
- The maximum include depth is finite and configurable.
- Diagnostics report the include stack.

### 13.5 Quoting

Values that contain commas, spaces, or the comment introducer are quoted with double
quotes. A double quote inside a quoted value is escaped by doubling it. Single quotes
are not special.

### 13.6 Numeric syntax

- Decimal point: `.`.
- Exponent: `e` or `E`.
- No thousands separators.
- `Inf`, `NaN`, and `-Inf` are invalid.
- Integer values reject fractional parts.
- Boolean values are `YES`/`NO`, `TRUE`/`FALSE`, or `1`/`0`.

### 13.7 Units in values

Most numeric parameters are interpreted in the unit system declared by the unit section.
Parameters that carry an explicit unit suffix are documented individually.

---

## 14. What the control deck must express

The deck must be able to express everything in this section. A run must be
reproducible from the deck and the referenced CalculiX files alone.

### 14.1 Run identity and units

- A format version and a run name.
- The model unit system: length unit, mass unit, time unit, and optionally force unit,
  stress unit, and the unit of the input acceleration.
- The declarations form a consistent system. The length, mass, and time units define
  the derived force and stress units; an optional explicit force or stress unit must
  match them. The parser validates the consistency and reports the derived units.
- In version 1.0 the input acceleration unit is a multiple of standard gravity, with
  `g` expressed in the declared length and time units.

An unknown major format version is a fatal error. An unknown minor version produces a
warning if every used keyword is known.

### 14.2 Model and result references

- The CalculiX model deck, read-only, with switches for reading sets and boundary
  conditions and a strict mode for unknown result-affecting keywords.
- The modal result file with displacements and modal stresses.
- The participation data file with eigenfrequencies, participation factors, and
  effective modal masses.
- Optionally the file with eigenvalues, eigenvectors, and matrices, or the ASCII matrix
  files with their degree-of-freedom map.
- A mode selection: maximum number of modes and a lower and upper frequency bound.

The modal result must contain frequencies and mode shapes, participation factors or
enough data to compute them, and modal stress fields if stress output is requested. If
residual correction is requested, the run needs the constrained stiffness and mass
matrices.

### 14.3 Damping

- A constant modal damping ratio for all modes, a per-mode table, or Rayleigh
  coefficients.
- For a constant ratio, the value must satisfy $0 < \zeta < 1$.
- For Rayleigh damping, both coefficients are given, at least one is positive, and the
  resulting ratio satisfies $0 < \zeta_i < 1$ for every retained mode. A mode outside
  this range is a fatal error.
- A per-mode table declares whether its first column is a mode number or a frequency.
  Missing modes are an error unless a default is declared.

A missing damping definition is an error, not a default. A run without damping is
physically invalid at resonance.

### 14.4 Frequency grid

- A lower and an upper integration bound.
- A number of output frequency points and a linear or logarithmic spacing.
- The relative integration tolerance. The relative tolerance is dimensionless; an
  absolute tolerance, if exposed, is expressed in the model unit system.
- Whether resonances are refined and how many half-power bandwidths are included on
  each side.

The integration grid is not the same as the output grid. The integrator may use a
finer adaptive grid, while the output grid is used for curves and summaries.

The integration bounds must lie inside the union of the defined PSD bands, unless the
deck explicitly allows zero PSD outside the band.

### 14.5 PSD definitions

- A named one-sided PSD with its quantity type, its unit, its interpolation rule, and
  its behaviour outside the table.
- A data block with pairs of frequency and PSD value.
- Frequencies are strictly increasing and non-negative.
- PSD values are non-negative and finite.
- At least two points are required.
- Interpolation is per segment. Log-log is the default on segments with $f_i > 0$ and
  positive endpoint values. A segment with $f_i = 0$ or a zero endpoint is interpolated
  linearly and the switch is recorded in the summary. Selecting linear explicitly applies
  linear interpolation to every segment.
- Names are unique.
- A PSD with zero total area is invalid.

In version 1.0 the supported combination is acceleration PSD in `g²/[f]` (written
`g²/Hz` when the time unit is seconds), with `g` in model units. Other types and units
are reserved for later versions and are rejected if not implemented.

### 14.6 Excitation

- One excitation is defined per run. It associates a named PSD with one direction at the
  common base.
- A direction is a global axis or a unit vector. A zero-length vector is invalid.
- The excitation acts at the common base.
- An amplitude scale factor on the PSD is allowed. A phase offset has no effect on a
  single stationary excitation and is not accepted.

Multiple simultaneous excitations at the same base, with cross-spectra, coherence, and
phase, are reserved for a later version. A deck that defines more than one excitation is
rejected.

### 14.7 Residual correction

- Whether residual correction is enabled.
- Which axes are corrected. The default is the excitation direction.
- Whether stress is corrected as well.
- The reference acceleration of the static stress fields, either 1 g or 1 acceleration
  unit `[A]`.
- The static stress field for every corrected axis.
- A dimensionless orthogonality and solve tolerance.
- Whether residual vectors are cached.

Enabling residual correction requires the constrained stiffness matrix and a consistent
degree-of-freedom map. Stress correction requires a static field for every corrected
axis; a missing field is a fatal error unless an explicitly declared downgrade is
reported with a warning. The unit of the static fields must match the declared
reference acceleration; mixing them is fatal.

An arbitrary excitation direction is handled by the linear combination of the axis
residuals. A separate static field per arbitrary direction is not required.

### 14.8 Combination controls

- The combination method: the exact PSD covariance (default), CQC, SRSS, or ABS.
  A comparison method uses the modal variances only and cannot be combined with residual
  correction.
- A significance threshold, a mode limit, and a modal force type.
- The significance threshold applies to the dynamic modal covariance terms and
  identifies the significant pairs and modes.
- The mode limit keeps the first $N$ significant modes in ascending frequency order.
- Residual static terms are retained when residual correction is enabled and are
  reported separately.
- The static force type is the supported choice for Path A displacement and stress
  fields. The total force type is accepted only for quantities for which the inertial
  force basis is available; otherwise the run fails rather than silently producing a
  static-only result under a total-force label.

The effective-mass, captured-variance, and pair-removal statistics are reported with
the documented default warning thresholds. Configurable warning and failure thresholds,
and covariance rank truncation, are reserved for a later version.

### 14.9 Output requests

- An output directory, the output formats, whether existing results are overwritten, a
  file prefix, whether files are written atomically, and whether a run manifest is
  written.
- Displacement output: which components, whether the magnitude is written, and the
  output scope.
- Stress output: which components, whether the von Mises RMS value is written, and the
  output scope. The output coordinate system is global in version 1.0.
- PSD curves: the element set, the response components, the frequency grid, the curve
  format, whether the cumulative RMS is written, and whether the peak frequency and
  value are written.
- Peak-factor settings, when they are implemented: the method, the number of standard
  deviations, the duration, and the components.

The von Mises result is the statistically consistent RMS value defined in document 04.
A naive von Mises request is not accepted.

A curve component named as a von Mises quantity is not accepted. The von Mises stress
is a quadratic functional of the stress components and its PSD is not a linear
transfer. The RMS von Mises result is a field, not a PSD curve.

An element set is resolved to unique nodes. A node shared by several elements is
written once. The curve group's node count is reported before the run.

Peak factors are separate scalar summaries. They do not modify the 1σ fields and are
not applied to the RMS von Mises or magnitude values.

An output that is not requested is not produced.

---

## 15. Validation rules

### 15.1 Structural validation

- Unknown keywords are errors.
- Unknown parameters on a known keyword are errors unless documented as ignored.
- Duplicate names are errors.
- Missing required parameters are errors.
- Referenced names exist.
- Include cycles are errors.
- A data block contains the number of columns specified by its keyword.

### 15.2 Physical validation

- Frequencies are strictly increasing and non-negative.
- PSD values are finite and non-negative.
- Damping is positive and less than critical for every retained mode.
- Mode shapes are mass-normalized or can be normalized.
- Modal stress fields exist if stress output is requested.
- Static fields exist if stress correction is requested.
- Sets are non-empty when used for output.
- Requested components are supported.
- Requested output scope is compatible with the available result data.
- The number of output curves is reported before the run.

---

## 16. Defaults

Defaults are safe and documented. The following behaviour is normative:

- PSD interpolation is logarithmic by default on segments with positive endpoints and
  $f_i > 0$. Segments with $f_i = 0$ or a zero endpoint are interpolated linearly and
  the switch is recorded in the summary.
- The PSD is zero outside its table by default.
- Exactly one excitation is defined per run.
- Damping has no default and must be specified.
- Residual correction is disabled by default.
- The significance threshold defaults to $10^{-4}$ and the mode limit keeps all
  significant modes.
- The static force type is the default.
- Stress output, displacement output, and PSD curves must be requested explicitly.
- A field is written in the primary field format if a field is requested, otherwise
  only the summary is written.
- Existing results are not overwritten by default.
- Files are written atomically by default.

A missing damping definition is an error, not a default.

---

## 17. Versioning and compatibility

- The control-deck format has an explicit version.
- A major version change may remove or rename keywords.
- A minor version may add optional parameters and keywords.
- Unknown optional parameters produce a warning only if the keyword documents them as
  forward-compatible.
- Unknown result-affecting keywords are always errors.
- Deprecated keywords remain accepted for at least one major version and report a
  deprecation warning.

---

## 18. References

1. CalculiX CrunchiX User's Manual, `*FREQUENCY`, `*NODE FILE`, `*EL FILE`,
   `STORAGE`, `SOLVER=MATRIXSTORAGE`, `.eig`, `.frd`, `.dat`, `*BOUNDARY`,
   `*EQUATION`, `*ORIENTATION`.
2. CalculiX GraphiX manual, FRD result format.
3. PrePoMax documentation, CalculiX result import.
4. Abaqus Analysis User's Guide, input-file syntax (for terminology only).
5. Ansys Mechanical APDL Command Reference, `PSDCOM`, `PSDUNIT`, `SPOPT`.
6. RandoliX documents 01–05 for the mathematics and result semantics referenced here.
