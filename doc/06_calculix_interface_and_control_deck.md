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

The deck is the complete, reproducible description of a run. Two runs with the same
deck, the same referenced files, and the same model unit system produce the same
results.

### 13.1 Encoding and line structure

- The deck is UTF-8. A byte-order mark is tolerated and ignored.
- Lines end with LF or CRLF. A lone CR is treated as a line break.
- Leading and trailing whitespace on a line is ignored.
- Blank lines are ignored.
- A keyword line starts with `*` in the first non-blank column.
- The keyword ends at the first comma outside a quoted value.
- Everything after that comma is a comma-separated parameter list.
- Keywords are case-insensitive.
- Whitespace inside a keyword is removed before matching, so `*END STEP`,
  `*ENDSTEP`, and `*end step` are the same keyword.
- The number of a parameter is its position in the parameter list, counted from one.

### 13.2 Comments

- A line whose first non-blank characters are `**` is a comment and is ignored.
- There are no trailing comments. `**` is a comment only at the start of a line.
- A comment may not appear inside a quoted value.
- Blank lines and comment lines inside a continuation run are skipped.

### 13.3 Continuation

A line whose last non-blank character is a comma continues on the next non-blank,
non-comment line.

- The continuation is joined to the current line with a single space.
- The continuation may be applied repeatedly.
- A continuation line may not start a new keyword. Starting one is an error.
- Reaching the end of the file while a continuation is pending is an error.

Because a trailing comma always means continuation, an optional parameter is omitted by
leaving it out, never by writing a trailing comma. `*OUTDIR` with no fields is a valid
empty declaration; `*OUTDIR,` is a continuation and fails if no line follows.

### 13.4 Quoting

- A value that contains a comma, a space, or a quote is written inside double quotes.
- A double quote inside a quoted value is escaped by doubling it: `"a""b"` is `a"b`.
- A comma inside a quoted value is not a separator.
- Whitespace between the separator and the opening quote is ignored.
- After the closing quote only whitespace may follow before the next separator.
- An unterminated quoted value is an error.
- Single quotes are not special.

### 13.5 Numeric syntax

- Values use the invariant culture: `.` is the decimal separator.
- An exponent is written with `e` or `E`.
- Thousands separators are not accepted.
- `Inf`, `NaN`, and `-Inf` are rejected. Every numeric value must be finite.
- Integer parameters reject a fractional part.
- Numeric values carry no unit suffix. They are interpreted in the model unit system
  declared by `*GRAVITY`.

### 13.6 Boolean syntax

A boolean parameter accepts `YES`, `NO`, `TRUE`, `FALSE`, `1`, and `0`, in any case.
Any other value is an error.

### 13.7 Names

A user-defined name is a job name, a step name, a PSD short name, or a curve name.

- Allowed characters are letters, digits, `_`, `-`, and `.`.
- A name may not be `.` or `..`.
- A name may not end with `.` or a space.
- A name may not contain a path separator.
- Names preserve case.
- Uniqueness is checked case-insensitively.

Display names and selection names are free text. They may contain spaces and commas and
are therefore quoted.

### 13.8 Data lines

The deck has no data lines. Every value is a parameter of a keyword. A line that does
not start with `*` and does not continue a parameter list is an error.

### 13.9 Scope

Two scopes exist:

| Scope | Where | Applies to |
|---|---|---|
| Global | Outside any `*STEP` | The whole run. |
| Step | Between `*STEP` and `*END STEP` | That load case only. |

A global keyword inside a step is an error. A step keyword outside a step is an error.
Steps may not nest. A step that is not closed is an error.

### 13.10 Path resolution

- All relative paths are resolved against the directory of the control deck file.
- The one exception is a step-level `*OUTDIR`, which is resolved against the global
  output directory.
- Absolute paths are used as given.
- A path that cannot be resolved is an error reported at the keyword location.

### 13.11 What the format deliberately does not contain

| Not present | Replacement |
|---|---|
| Format version keyword | The deck is versioned by the user, not by the file. |
| `*UNITS` | `*GRAVITY` declares the model length and time scale. |
| `*MODES` | Every mode present in the modal result is used. |
| `*FREQUENCY` | The integration and curve grids use documented defaults. |
| `*WORKDIR` | Paths resolve relative to the control deck file. |
| `*INCLUDE` | Not implemented. One self-contained deck file. |
| `*BC` | Constraints are read from the CalculiX model deck and the `.dof` map. |
| `*MATERIAL`, `*SECTION` | Not needed. The modal basis comes from CalculiX. |

---

## 14. Global keywords

| Keyword | Syntax | Fields | Occurrence |
|---|---|---|---|
| `*JOB` | `*JOB, <name>` | 1 | Exactly once, required |
| `*GRAVITY` | `*GRAVITY, <value>` | 1 | Exactly once, required |
| `*OUTDIR` | `*OUTDIR` or `*OUTDIR, <path>` | 0 or 1 | At most once |
| `*DAMPINGCONSTANT` | `*DAMPINGCONSTANT, <zeta>` | 1 | One damping definition in total |
| `*DAMPINGRAYLEIGH` | `*DAMPINGRAYLEIGH, <alpha>, <beta>` | 2 | One damping definition in total |
| `*PSD` | `*PSD, <shortname>, "<display name>"` | 2 | Any number |
| `*PSDPOINT` | `*PSDPOINT, <shortname>, <f>, <S>` | 3 | Any number |
| `*COMBINATION` | `*COMBINATION, <method>` | 1 | At most once |
| `*RESVEC` | `*RESVEC, <bool>` | 1 | At most once |
| `*OUTPUTDISP` | `*OUTPUTDISP, <component>, ...` | 1 or more | At most once |
| `*OUTPUTSTRESS` | `*OUTPUTSTRESS, <component>, ...` | 1 or more | At most once |
| `*OUTCURVE` | `*OUTCURVE, NODE, <id>, "<name>"` or `*OUTCURVE, SELECTION, "<set>"` | 3 or 2 | Any number |

### 14.1 `*JOB`

Declares the job name. It is the stem of every CalculiX file the run reads:

| File | Content | Required |
|---|---|---|
| `<job>.inp` | CalculiX model deck. | Yes for sets, constraints, and scopes. |
| `<job>.frd` | Modal displacements, modal stresses, static stress fields. | Yes for fields and stress. |
| `<job>.dat` | Eigenfrequencies, participation factors, effective modal mass. | Yes for participation data. |
| `<job>.eig` | Eigenvalues, eigenvectors, stiffness and mass matrices. | Primary residual source. |
| `<job>.sti`, `<job>.mas`, `<job>.dof` | ASCII matrices and DOF map. | Alternative residual source. |

The job name is validated as a name. It is required; a deck without `*JOB` is an error.

### 14.2 `*GRAVITY`

Declares standard gravity $g$ in model length and time units. It is the only physical
constant in the calculation and the only unit declaration in the deck.

| Model units | Value |
|---|---|
| `(m, s)` | `9.80665` |
| `(mm, s)` | `9806.65` |
| `(in, s)` | `386.0886` |

The value must be finite and greater than zero. The input acceleration PSD is expressed
in `g²/Hz`; the physical PSD is obtained by multiplying by $g^2$ with $g$ in model
units. A model in millimetres therefore uses $(9806.65\ \mathrm{mm/s^2})^2$. The factor
follows from the model length unit, not from a fixed SI constant.

`*GRAVITY` is required. A deck without it is an error, because without $g$ the input PSD
cannot be converted to model units.

### 14.3 `*OUTDIR`

Declares the global output directory.

- `*OUTDIR` with no field, or a field that is empty after trimming, selects the
  directory of the control deck file.
- `*OUTDIR, <path>` with a relative path resolves against the control deck directory.
- An absolute path is used as given.

The resolved directory is the default output directory of every step.

### 14.4 Damping

Exactly one damping definition is required. A second damping keyword is an error. A deck
without damping is an error, not a default; a run without damping is physically invalid
at resonance.

`*DAMPINGCONSTANT, <zeta>` applies one modal ratio to every mode and requires
$0 < \zeta < 1$.

`*DAMPINGRAYLEIGH, <alpha>, <beta>` defines the modal ratio

$$
\zeta_i = \frac{\alpha}{2\omega_i} + \frac{\beta\omega_i}{2},
$$

where $\alpha$ is in `[T]⁻¹`, $\beta$ is in `[T]`, and $\omega_i$ is the angular
frequency of mode $i$ in `[T]⁻¹`. Both coefficients must be non-negative and at least one
must be positive. The resulting ratio must satisfy $0 < \zeta_i < 1$ for every retained
mode; a mode outside this range is an error.

### 14.5 `*PSD` and `*PSDPOINT`

A spectrum is declared once with `*PSD` and filled with any number of `*PSDPOINT`
lines. The short name links the two; the display name is carried into summaries and
output metadata.

| Parameter | Meaning | Unit |
|---|---|---|
| `<shortname>` | Reference name used by `*PSDPOINT` and `*EXCITATION`. | — |
| `<display name>` | Free-text label. | — |
| `<f>` | Table frequency. | `[f]` |
| `<S>` | One-sided acceleration PSD value. | `g²/Hz` |

Rules:

- The short name is validated as a name and must be unique case-insensitively.
- The display name must not be empty.
- `*PSDPOINT` may appear before the matching `*PSD`. Binding is order-independent.
- A point that references an unknown short name is an error.
- Frequencies must be finite, non-negative, and strictly increasing in file order
  within one spectrum.
- Values must be finite and non-negative.
- A spectrum needs at least two points.
- A spectrum needs at least one positive value. A spectrum with zero total area is
  invalid.

Interpolation is per segment. Log-log is the default on segments with $f_i > 0$ and
positive endpoint values. A segment with $f_i = 0$ or a zero endpoint is interpolated
linearly. The PSD is zero outside the table.

### 14.6 `*COMBINATION`

Selects the mode combination method.

| Value | Meaning |
|---|---|
| `FULL` | Exact PSD covariance, direct integration over frequency. Default. |
| `SRSS` | Square root of the sum of squares of the modal variances. |
| `CQC` | Complete quadratic combination with modal correlation. |
| `ABS` | Sum of absolute modal contributions. |

The value is case-insensitive. Any other value is an error. `FULL` is required when
residual correction is enabled.

### 14.7 `*RESVEC`

Enables residual vector static correction for modes omitted from the modal basis.

The default is `NO`. The value must be a boolean. Enabling it requires the constrained
stiffness matrix, a consistent DOF map, and `*COMBINATION, FULL`. When stress output is
requested, every excited axis needs a static stress field in the step.

### 14.8 `*OUTPUTDISP`

Requests 1σ displacement components.

| Component | Quantity | Unit |
|---|---|---|
| `ux`, `uy`, `uz` | 1σ displacement component. | `[L]` |
| `usum` | RMS displacement magnitude. | `[L]` |

At least one component is required. Components are case-insensitive and may not repeat.
`usum` is a derived non-negative quantity and is reported as RMS, not as 1σ.

### 14.9 `*OUTPUTSTRESS`

Requests 1σ stress components.

| Component | Quantity | Unit |
|---|---|---|
| `sx`, `sy`, `sz` | 1σ normal stress component. | `[S]` |
| `txy`, `txz`, `tyz` | 1σ shear stress component. | `[S]` |
| `smises` | RMS von Mises stress. | `[S]` |

At least one component is required. Components are case-insensitive and may not repeat.

The component order follows the tensor order $[\sigma_{xx}, \sigma_{yy}, \sigma_{zz},
\sigma_{xy}, \sigma_{yz}, \sigma_{zx}]$. The keyword spelling `txy`, `txz`, `tyz` is the
input alias for the shear pairs; `txz` denotes $\sigma_{zx}$.

`smises` is the square root of the expected value of the squared von Mises stress,
computed from the full stress covariance. It is not the von Mises value of the 1σ
components. The definition is in document 04.

### 14.10 `*OUTCURVE`

Requests PSD response curves.

| Form | Fields | Meaning |
|---|---|---|
| `*OUTCURVE, NODE, <id>, "<name>"` | 3 | One curve at node `<id>`. |
| `*OUTCURVE, SELECTION, "<set>"` | 2 | One curve per node of element set `<set>`. |

The node identifier must be a positive integer. The name must not be empty and must be
unique case-insensitively across all curve requests. The selection form resolves the
element set to its unique nodes; a node shared by several elements is written once.

A curve is a PSD in `g²/Hz`. The von Mises stress is not a valid curve component: it is
a quadratic functional of the stress components and has no linear transfer function.

---

## 15. Step keywords

| Keyword | Syntax | Fields | Occurrence |
|---|---|---|---|
| `*STEP` | `*STEP, <name>` | 1 | At least one, required |
| `*END STEP` | `*END STEP` | 0 | One per `*STEP` |
| `*OUTDIR` | `*OUTDIR` or `*OUTDIR, <path>` | 0 or 1 | At most once per step |
| `*EXCITATION` | `*EXCITATION, <shortname>, <x>, <y>, <z>` | 4 | Exactly once per step |
| `*RESVECSTATICRESULT` | `*RESVECSTATICRESULT, <axis>, <path>` | 2 | Any number per step |

### 15.1 `*STEP`

Opens a load case. Each step is one excitation direction and is solved and written
separately.

- The step name is required and validated as a name.
- Step names are unique case-insensitively.
- Steps may not nest.
- A step that is not closed is an error.
- At least one step is required.

### 15.2 `*END STEP`

Closes the current step. It takes no parameters. Without an open step it is an error.

### 15.3 `*OUTDIR` inside a step

Overrides the output directory for this step only.

- With no field, or an empty field, the step inherits the global output directory.
- With a relative path, the path resolves against the global output directory, not
  against the control deck directory.
- With an absolute path, the path is used as given.
- At most one `*OUTDIR` per step.

Every step therefore has a resolved output directory: its own override, or the global
directory.

### 15.4 `*EXCITATION`

Associates a spectrum with a base-excitation direction.

| Parameter | Meaning | Unit |
|---|---|---|
| `<shortname>` | PSD short name. | — |
| `<x>`, `<y>`, `<z>` | Direction components in the global system. | — |

- Exactly one excitation per step.
- The referenced spectrum must exist.
- The direction must not be the zero vector.
- The direction is normalized to unit length. `1, 1, 0` and `0.7071, 0.7071, 0` are
  equivalent.
- The excitation acts at the common base. There is no per-support excitation.

### 15.5 `*RESVECSTATICRESULT`

Declares the static CalculiX stress field for one global axis.

| Parameter | Meaning |
|---|---|
| `<axis>` | `X`, `Y`, or `Z`, case-insensitive. |
| `<path>` | Path to the static result file, resolved against the control deck directory. |

- The path must not be empty.
- An axis may not repeat within one step.
- Declaring a static result while `*RESVEC` is `NO` is an error.

An oblique excitation direction is handled by the linear combination of the axis
residuals. Only the three global axes are declared; a separate field per arbitrary
direction is not required.

---

## 16. Output layout

Each step produces one result group. File names use the prefix `<job>_<step>`.

| Item | Value |
|---|---|
| Global output directory | `*OUTDIR` outside a step, otherwise the control deck directory. |
| Step output directory | Step `*OUTDIR` resolved against the global directory, otherwise the global directory. |
| File name prefix | `<job>_<step>` |

The resolved directories are part of the bound input. They are reported before the run
so that the user can verify the layout.

---

## 17. Cross-field validation

The following combinations are errors:

| Condition | Reason |
|---|---|
| `*RESVEC, YES` with `*COMBINATION` other than `FULL` | A truncated-modal covariance cannot be corrected consistently by a static residual. |
| `*RESVEC, YES` with `*OUTPUTSTRESS` and a step that lacks a static result for an excited axis | The residual stress for that axis is undefined. |
| `*RESVEC, NO` with any `*RESVECSTATICRESULT` | The declaration would be silently ignored. |
| Step without `*EXCITATION` | A load case needs an excitation. |
| Two damping keywords | The modal damping would be ambiguous. |
| Global keyword inside a step | Scope violation. |
| Step keyword outside a step | Scope violation. |
| Repeated singular keyword | Ambiguous declaration. |
| Unknown keyword | It may affect geometry, constraints, or results. |

An axis counts as excited when its direction component is non-zero after normalization.
An oblique direction therefore requires a static result for every axis it touches.

---

## 18. Defaults

| Setting | Default |
|---|---|
| Global output directory | Control deck directory |
| Step output directory | Global output directory |
| Combination method | `FULL` |
| Residual correction | `NO` |
| Displacement output | None |
| Stress output | None |
| PSD curves | None |
| PSD interpolation | Log-log on segments with positive endpoints and $f_i > 0$, linear otherwise |
| PSD outside the table | Zero |
| Integration relative tolerance | $10^{-4}$ |
| Damping | No default, must be specified |
| Field output scope | All nodes and elements present in the result data |

An output that is not requested is not produced. There is no implicit component, no
implicit set, and no implicit unit substitution.

---

## 19. Implementation status

The following stages exist and are covered by tests:

- parsing the deck into keywords and parameters;
- binding the keywords into a validated input model, including path resolution, step
  scopes, and the cross-field rules of section 17.

The following stages are not implemented yet and are therefore not described here as
runnable behaviour:

- reading CalculiX result files;
- assembling and solving the modal covariance;
- writing FRD, CSV, and JSON output;
- the run manifest.

A deck that passes parsing and binding is a valid description of a run. It does not yet
produce result files.

---

## 20. Diagnostics

Every diagnostic carries a severity, a category, a code, a message, and a source
location with file, line, and column. Invalid user input never raises an exception; it
produces diagnostics and a non-zero exit code.

| Code | Meaning |
|---|---|
| `RX0001` | The control deck path is invalid. |
| `RX0002` | A continuation was announced by a trailing comma but no line follows. |
| `RX0003` | A continuation line starts a new keyword. |
| `RX0004` | The control deck file or its directory does not exist. |
| `RX0005` | The control deck file cannot be read. |
| `RX0006` | Access to the control deck file is denied. |
| `RX0010` | The keyword name is empty. |
| `RX0011` | A line does not start a keyword and does not continue a parameter list. |
| `RX0012` | A quoted value is not terminated. |
| `RX0013` | Text follows a closed quoted value, or a quote is reopened. |
| `RX0100` | `*STEP` appears inside an open step. |
| `RX0101` | `*END STEP` appears without an open step. |
| `RX0102` | `*END STEP` carries parameters. |
| `RX0103` | A step keyword appears outside a step. |
| `RX0104` | A global keyword appears inside a step. |
| `RX0105` | A step is not closed. |
| `RX0106` | A keyword carries data lines. |
| `RX0107` | Unknown keyword. |
| `RX0108` | A singular keyword is declared twice. |
| `RX0109` | Wrong number of parameters. |
| `RX0110` | A required parameter is missing. |
| `RX0111` | Invalid job name. |
| `RX0112` | `*GRAVITY` is not positive. |
| `RX0113` | Invalid PSD short name. |
| `RX0114` | Empty PSD display name. |
| `RX0115` | Duplicate PSD short name. |
| `RX0116` | Negative PSD frequency. |
| `RX0117` | Negative PSD value. |
| `RX0118` | Damping ratio outside $0 < \zeta < 1$. |
| `RX0119` | More than one damping definition. |
| `RX0120` | Negative Rayleigh coefficient. |
| `RX0121` | Both Rayleigh coefficients are zero. |
| `RX0122` | Unknown combination method. |
| `RX0123` | `*OUTPUTDISP` without a component. |
| `RX0124` | Duplicate displacement component. |
| `RX0125` | Unknown displacement component. |
| `RX0126` | `*OUTPUTSTRESS` without a component. |
| `RX0127` | Duplicate stress component. |
| `RX0128` | Unknown stress component. |
| `RX0129` | `*OUTCURVE` without `NODE` or `SELECTION`. |
| `RX0130` | Invalid node identifier. |
| `RX0131` | Empty curve name. |
| `RX0132` | Duplicate curve name. |
| `RX0133` | Empty selection name. |
| `RX0134` | `*OUTCURVE` with an unknown request kind. |
| `RX0135` | `*OUTDIR` carries more than one parameter. |
| `RX0136` | More than one `*OUTDIR` in a step. |
| `RX0137` | `*STEP` does not carry exactly one name. |
| `RX0138` | Invalid step name. |
| `RX0139` | More than one `*EXCITATION` in a step. |
| `RX0140` | Zero excitation direction. |
| `RX0141` | Unknown axis in `*RESVECSTATICRESULT`. |
| `RX0142` | Duplicate axis in one step. |
| `RX0143` | Empty static result path. |
| `RX0144` | Missing `*JOB`. |
| `RX0145` | Missing `*GRAVITY`. |
| `RX0146` | Missing damping definition. |
| `RX0147` | No `*STEP` defined. |
| `RX0148` | Duplicate step name. |
| `RX0149` | A spectrum has fewer than two points. |
| `RX0150` | Spectrum frequencies are not strictly increasing. |
| `RX0151` | A spectrum has no positive value. |
| `RX0152` | A PSD point references an unknown spectrum. |
| `RX0153` | An excitation references an unknown spectrum. |
| `RX0154` | A step has no `*EXCITATION`. |
| `RX0155` | Residual correction requires `*COMBINATION, FULL`. |
| `RX0156` | A step lacks a static result for an excited axis. |
| `RX0157` | A static result is declared while residual correction is disabled. |
| `RX0158` | A path cannot be resolved. |
| `RX0159` | A numeric value cannot be parsed or is not finite. |
| `RX0160` | A boolean value is invalid. |

Exit codes: `0` success, `1` user error, `2` input/output error, `3` internal error.

---

## 21. References

1. CalculiX CrunchiX User's Manual, `*FREQUENCY`, `*NODE FILE`, `*EL FILE`,
   `STORAGE`, `SOLVER=MATRIXSTORAGE`, `.eig`, `.frd`, `.dat`, `*BOUNDARY`,
   `*EQUATION`, `*ORIENTATION`.
2. CalculiX GraphiX manual, FRD result format.
3. PrePoMax documentation, CalculiX result import.
4. Abaqus Analysis User's Guide, input-file syntax (for terminology only).
5. Ansys Mechanical APDL Command Reference, `PSDCOM`, `PSDUNIT`, `SPOPT`.
6. RandoliX documents 01–05 and 07 for the mathematics, result semantics, and the
   condensed keyword reference.
