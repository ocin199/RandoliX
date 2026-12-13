# 06 — CalculiX Interface and Control Deck

This document defines the external interfaces of RandoliX: the CalculiX files it reads,
the subset of the CalculiX model deck it needs, and the grammar and keywords of the
PSD control deck.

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
P_i = \mathbf U_i^T\mathbf M\mathbf R,
$$

where $\mathbf R$ is a unit rigid-body translation or rotation. This is the same
quantity as $\Gamma_i^{k}$ in document 01. The effective modal mass is $P_i^2$.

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
| Displacement output | Optional; useful for validation. |
| Reference acceleration | 1 g or 1 m/s², declared in the control deck. |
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

The `.dat` values are in the model unit system. RandoliX converts to SI at the
ingestion boundary and records the conversion in the run summary. The conversion rules
are in document 05.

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
in ASCII FRD; it must be carried by CSV, JSON, or a future binary format.

The file may contain several steps and several result types. RandoliX selects the modal
step and the requested result blocks.

### 6.2 Modal displacement blocks

The displacement block contains, per mode:

- node identifier;
- three displacement components;
- optionally rotations for shell and beam nodes.

The values are in the model length unit. The mode shape is mass-normalized because
CalculiX normalizes it that way.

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
\mathbf T_\sigma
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

where $\mathcal N(e)$ is the set of nodes of element $e$. A node that belongs to
several elements appears once.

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
The per-g to per-m/s² conversion is defined in document 05.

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
- No multi-support excitation with independent support groups. All inputs are
  directions at one common base.

---

## 13. CalculiX validation ideas

1. **Mode count.** `.dat`, `.eig`, `.frd` displacement, and `.frd` stress all report the
   same number of modes.
2. **Frequency match.** Frequencies from `.dat` and `.eig` agree within tolerance.
3. **Mode ordering.** The first, middle, and last modes map to the same frequency and
   shape across files.
4. **Normalization.** $\boldsymbol\phi_i^{T}\mathbf M\boldsymbol\phi_i = 1$ within
   tolerance when $\mathbf M$ is available.
5. **Participation.** Recomputed participation factors match `.dat` within tolerance.
6. **Stress presence.** Every retained mode has a stress block when stress is requested.
7. **Coordinate system.** A known local stress field transforms to the expected global
   values.
8. **DOF map.** Every active DOF appears once; constrained DOF are absent from the free
   system.
9. **Matrix symmetry.** Stored $\mathbf K$ and $\mathbf M$ are symmetric within
   tolerance.
10. **Static field sign.** A unit acceleration in $+x$ produces the expected sign in
    the residual stress.
11. **Large file.** A synthetic `.frd` larger than available memory streams without
    loading the whole file.
12. **Version fixture.** Each supported CalculiX version has a fixture for `.eig`,
    `.sti`, `.mas`, and `.dof`.

---

# Part B — Control Deck

## 14. File model

### 14.1 Encoding and line structure

- The deck is a text file.
- The default encoding is UTF-8 without a byte-order mark.
- Lines are terminated by LF or CRLF.
- Leading and trailing whitespace is ignored.
- Blank lines are ignored.
- Keywords start with `*` in the first non-blank column.
- Data lines follow the keyword that consumes them.
- A keyword line may contain parameters after the keyword, separated by commas.
- A parameter has the form `NAME=VALUE`.
- Parameter and keyword names are case-insensitive.
- File names, set names, and user-defined names preserve case.

### 14.2 Comments

- A line whose first non-blank characters are `**` is a comment.
- A `!` character outside a quoted string starts a trailing comment.
- Comments are not allowed inside a quoted string.

### 14.3 Continuation

A keyword line or data line that ends with a comma continues on the next line. The
continuation is joined with a single space. A continuation may not start a new keyword.

### 14.4 Includes

`*INCLUDE` inserts another file at the current position.

- The path is resolved relative to the directory of the including file.
- Absolute paths are allowed only when the control deck enables them.
- Include cycles are detected and rejected.
- The maximum include depth is finite and configurable.
- Diagnostics report the include stack.

### 14.5 Quoting

Values that contain commas, spaces, or `!` are quoted with double quotes. A double
quote inside a quoted value is escaped by doubling it. Single quotes are not special.

### 14.6 Numeric syntax

- Decimal point: `.`.
- Exponent: `e` or `E`.
- No thousands separators.
- `Inf`, `NaN`, and `-Inf` are invalid.
- Integer parameters reject fractional values.
- Boolean values are `YES`/`NO`, `TRUE`/`FALSE`, or `1`/`0`.

### 14.7 Units in values

Most numeric parameters are interpreted in the unit system declared by `*UNITS`.
Parameters that carry an explicit unit suffix are documented individually.

---

## 15. Deck structure

A valid deck has the following logical order:

1. Header and version.
2. Unit declaration.
3. Model and modal result references.
4. Damping and frequency settings.
5. PSD definitions.
6. Excitation definitions and correlations.
7. RESVEC settings.
8. PSDCOM settings.
9. Output requests.
10. End marker.

The parser may accept sections in a different order if all references are resolved
before execution.

---

## 16. Header and units

### 16.1 `*RANDOLIX`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `VERSION` | yes | `1.0` | – | Control-deck format version. |
| `NAME` | no | text | file name | Run name used in summaries. |

An unknown major version is a fatal error. An unknown minor version produces a warning
if all used keywords are known.

### 16.2 `*UNITS`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `LENGTH` | yes | `M`, `MM`, `CM`, `IN` | – | Model length unit. |
| `MASS` | yes | `KG`, `T`, `G`, `LB` | – | Model mass unit. |
| `TIME` | yes | `S` | `S` | Time unit. |
| `FORCE` | no | `N`, `KN`, `LBF` | derived | Force unit. |
| `STRESS` | no | `PA`, `KPA`, `MPA`, `GPA`, `PSI` | derived | Stress unit. |
| `ACCEL` | no | `G` | `G` | Acceleration input unit. |

The declarations form a consistent system. For example, `MM` with `T` and `S` gives
force in `N` and stress in `MPa`. The parser validates the consistency and reports the
derived units in the summary.

`ACCEL=G` is the only supported input acceleration unit in version 1.0. The value `G`
means standard gravity, $9.80665\ \mathrm{m/s^2}$, independent of the length unit.

---

## 17. Model and result references

### 17.1 `*MODEL`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `FILE` | yes | path | – | CalculiX model deck. |
| `READ_SETS` | no | `YES`, `NO` | `YES` | Read node and element sets. |
| `READ_BC` | no | `YES`, `NO` | `YES` | Read boundary conditions and equations. |
| `STRICT` | no | `YES`, `NO` | `YES` | Reject unknown result-affecting keywords. |

The model deck is read-only. RandoliX never writes to it.

### 17.2 `*MODAL`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `FRD` | yes | path | – | Modal displacement and stress result file. |
| `DAT` | yes | path | – | Frequencies, participation factors, effective mass. |
| `EIG` | no | path | – | Eigenvalues, eigenvectors, and matrices. |
| `STI` | no | path | – | ASCII stiffness matrix, if used. |
| `MAS` | no | path | – | ASCII mass matrix, if used. |
| `DOF` | no | path | – | DOF map for the ASCII matrix route. |
| `MODES` | no | integer | all | Maximum number of modes to read. |
| `MIN_FREQ` | no | frequency | 0 | Lower mode frequency bound. |
| `MAX_FREQ` | no | frequency | ∞ | Upper mode frequency bound. |

The modal result must contain:

- frequencies and mode shapes;
- participation factors or enough data to compute them;
- modal stress fields if stress output is requested.

If RESVEC is requested, the run needs the constrained stiffness and mass matrices. The
preferred source is the `.eig` file written with `STORAGE=YES`. The alternative is the
ASCII `.sti`/`.mas` pair with its `.dof` map.

---

## 18. Damping

### 18.1 `*DAMPING`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `MODEL` | no | `CONSTANT`, `RAYLEIGH`, `TABLE` | `CONSTANT` | Damping model. |
| `ZETA` | conditional | positive real | – | Constant modal damping ratio. |
| `ALPHA` | conditional | non-negative real | – | Mass-proportional Rayleigh coefficient. |
| `BETA` | conditional | non-negative real | – | Stiffness-proportional Rayleigh coefficient. |
| `TABLE` | conditional | name | – | Per-mode damping table. |

For `MODEL=CONSTANT`, `ZETA` is required and must satisfy `0 < ZETA < 1`.

For `MODEL=RAYLEIGH`, `ALPHA` and `BETA` are required. At least one must be positive.
The resulting modal damping ratio satisfies $0 < \zeta_i < 1$ for every retained mode.
A mode outside this range is a fatal error.

For `MODEL=TABLE`, a data block follows with two columns: mode number or frequency, and
damping ratio. The column type is declared explicitly. Missing modes are an error unless
a default is declared.

A missing damping definition is an error, not a default. A run without damping is
physically invalid at resonance.

---

## 19. Frequency settings

### 19.1 `*FREQUENCY`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `MIN` | no | frequency | lowest PSD frequency | Lower bound. |
| `MAX` | no | frequency | highest PSD frequency | Upper bound. |
| `POINTS` | no | integer ≥ 2 | 1000 | Number of output frequency points. |
| `SPACING` | no | `LINEAR`, `LOG` | `LOG` | Output grid spacing. |
| `INTEGRATION_TOL` | no | positive real | `1e-6` | Relative integration tolerance. |
| `PEAK_REFINEMENT` | no | `YES`, `NO` | `YES` | Refine around resonances. |
| `PEAK_BANDWIDTH` | no | positive real | `8` | Half-power bandwidths to refine on each side. |

The integration grid is not the same as the output grid. The integrator may use a
finer adaptive grid. The output grid is written to CSV and used for PSD curves.

`MIN` and `MAX` must lie inside the union of the defined PSD bands, unless the user
explicitly allows zero PSD outside the band.

---

## 20. PSD definitions

### 20.1 `*PSD`

Defines a named one-sided PSD.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `NAME` | yes | text | – | Unique PSD name. |
| `TYPE` | no | `ACCEL` | `ACCEL` | PSD quantity. |
| `UNIT` | no | `G2_PER_HZ` | `G2_PER_HZ` | PSD unit. |
| `INTERPOLATION` | no | `LINEAR`, `LOGLOG`, `CONSTANT` | `LOGLOG` | Interpolation between points. |
| `OUTSIDE` | no | `ZERO`, `ERROR` | `ZERO` | Behaviour outside the table. |

A data block follows with two columns: frequency and PSD value.

Rules:

- Frequencies are strictly increasing.
- Frequencies are non-negative.
- PSD values are non-negative and finite.
- At least two points are required.
- `LOGLOG` requires positive PSD values.
- Duplicate names are invalid.
- A PSD with zero total area is invalid.

`TYPE=ACCEL` and `UNIT=G2_PER_HZ` are the primary supported combination. Other types
and units are reserved for future versions and are rejected if not implemented.

---

## 21. Excitation definitions

### 21.1 `*EXCITATION`

Associates a PSD with a direction at the common base.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `NAME` | yes | text | – | Unique excitation name. |
| `PSD` | yes | name | – | Referenced `*PSD`. |
| `DIRECTION` | yes | `X`, `Y`, `Z`, or vector | – | Global base direction. |
| `SCALE` | no | real | `1.0` | Amplitude scale factor. |
| `PHASE` | no | angle | `0` | Phase offset, degrees or radians as declared. |
| `ANGLE_UNIT` | no | `DEG`, `RAD` | `DEG` | Unit of `PHASE`. |

A direction may be a unit vector $(n_x, n_y, n_z)$; it is normalized and checked for
zero length. All excitations act at the same base. The excitation name is used by
`*CORRELATION` and by output summaries.

Multiple `*EXCITATION` entries with different directions are the supported form of
multi-directional excitation.

### 21.2 `*CORRELATION`

Defines the cross-spectrum between two excitations.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `FIRST` | yes | excitation name | – | First excitation. |
| `SECOND` | yes | excitation name | – | Second excitation. |
| `COHERENCE` | no | `0..1` | `0` | Coherence magnitude. |
| `PHASE` | no | angle | `0` | Phase of second relative to first. |
| `ANGLE_UNIT` | no | `DEG`, `RAD` | `DEG` | Unit of `PHASE`. |
| `TABLE` | no | name | – | Frequency-dependent coherence/phase table. |

If no `*CORRELATION` is given for a pair, the default is zero coherence.

The complete coherence matrix is Hermitian positive semidefinite at every frequency.
A violation is a fatal error unless an explicit repair mode is enabled and reported.

---

## 22. RESVEC

### 22.1 `*RESVEC`

Requests residual-vector static correction.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `ENABLE` | no | `YES`, `NO` | `NO` | Enable residual correction. |
| `DIRECTIONS` | no | list of `X,Y,Z` | axes used by the excitations | Axes to correct. |
| `STRESS` | no | `YES`, `NO` | `NO` | Also correct stress. |
| `STATIC_ACCEL` | no | `G`, `M_S2`, `MM_S2` | `G` | Unit acceleration of the static fields. |
| `STATIC_FRD_X` | conditional | path | – | Static stress field for X. |
| `STATIC_FRD_Y` | conditional | path | – | Static stress field for Y. |
| `STATIC_FRD_Z` | conditional | path | – | Static stress field for Z. |
| `TOL` | no | positive real | `1e-8` | Orthogonality and solve tolerance. |
| `CACHE` | no | `YES`, `NO` | `YES` | Cache residual vectors. |

Rules:

- `ENABLE=YES` requires a constrained stiffness matrix and a consistent DOF map.
- The preferred matrix source is the `.eig` file; the alternative is `.sti`/`.mas`
  with `.dof`.
- `STRESS=YES` requires the static stress fields for every corrected axis.
- If `STRESS=YES` and a static field is missing, the default is a fatal error.
- A documented downgrade `STRESS=NO` may be used to continue with a warning.
- The unit of the static fields must match `STATIC_ACCEL`. Mixing units is fatal.
- An arbitrary excitation direction is handled by the linear combination of the axis
  residuals. A separate static field per arbitrary direction is not required.

---

## 23. PSDCOM

### 23.1 `*PSDCOM`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `SIGNIF` | no | `0..1` | `1e-4` | Significance threshold. |
| `COMODE` | no | `ALL` or positive integer | `ALL` | First N significant modes to combine. |
| `FORCETYPE` | no | `STATIC`, `TOTAL` | `STATIC` | Modal force type. |
| `REPORT` | no | `YES`, `NO` | `YES` | Write the cut report. |

`SIGNIF` applies to the dynamic modal covariance terms. It identifies the significant
pairs and modes. `COMODE` then keeps the first N significant modes in ascending
frequency order. Residual-static terms are retained when RESVEC is enabled and are
reported separately.

`FORCETYPE=STATIC` is the default and the supported choice for Path A displacement and
stress fields. `FORCETYPE=TOTAL` is accepted only for quantities for which the inertial
force basis is available.

The effective-mass, captured-variance, and pair-removal statistics are reported in the
summary with the documented default warning thresholds. Configurable warning and
failure thresholds, and covariance rank truncation, are reserved for a later version.

---

## 24. Output requests

### 24.1 `*OUTPUT`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `DIRECTORY` | no | path | `results` | Output directory. |
| `FORMAT` | no | list of `FRD`, `CSV`, `JSON` | `FRD` | Output formats. |
| `OVERWRITE` | no | `YES`, `NO` | `NO` | Overwrite existing results. |
| `PREFIX` | no | text | run name | Output file prefix. |
| `ATOMIC` | no | `YES`, `NO` | `YES` | Write via temporary files. |
| `MANIFEST` | no | `YES`, `NO` | `YES` | Write a run manifest. |

`FRD` is the primary field format for PrePoMax. `CSV` and `JSON` are used for PSD
curves and summaries. `VTU` is reserved for a later version.

### 24.2 `*OUTPUT DISPLACEMENT`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `COMPONENTS` | yes | list of `UX`, `UY`, `UZ`, `UMAG`, `NONE` | – | Fields to write. |
| `SET` | no | node or element set | all nodes | Output scope. |
| `FORMAT` | no | list of formats | global format | Override global format. |

If `COMPONENTS` is omitted or `NONE`, no displacement field is written.

### 24.3 `*OUTPUT STRESS`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `COMPONENTS` | yes | list of `SXX`, `SYY`, `SZZ`, `SXY`, `SYZ`, `SZX`, `VMISES`, `NONE` | – | Fields to write. |
| `SET` | no | node or element set | all nodes | Output scope. |
| `FORMAT` | no | list of formats | global format | Override global format. |
| `COORDINATE` | no | `GLOBAL` | `GLOBAL` | Output coordinate system. Version 1.0 writes global components only. |

If `COMPONENTS` is omitted or `NONE`, no stress field is written.

`VMISES` is the statistically consistent RMS value defined in document 04. A request
for `VMISES_NAIVE` is not accepted.

### 24.4 `*PSD CURVE`

Defines PSD response curves on an element set.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `NAME` | yes | text | – | Unique curve group name. |
| `ELSET` | yes | element set | – | Element set defining the nodes. |
| `COMPONENTS` | yes | list | – | Response components. |
| `FREQUENCY` | no | name | global grid | Referenced frequency definition. |
| `FORMAT` | no | `CSV`, `JSON` | `CSV` | Curve format. |
| `CUMULATIVE` | no | `YES`, `NO` | `YES` | Write cumulative RMS. |
| `PEAK` | no | `YES`, `NO` | `NO` | Write peak frequency and value. |

Components:

| Component | Meaning | PSD unit |
|---|---|---|
| `AX`, `AY`, `AZ` | Absolute acceleration | `g²/Hz` |
| `VX`, `VY`, `VZ` | Relative velocity | `(length/s)²/Hz` |
| `UX`, `UY`, `UZ` | Relative displacement | `length²/Hz` |
| `SXX` … `SZX` | Stress component | `stress²/Hz` |

A component named `VM` or `VM2` is not accepted. The von Mises stress is a quadratic
functional of the stress components, and its PSD is not a linear transfer. The RMS von
Mises result is a field, not a PSD curve.

The element set is resolved to unique nodes. A node shared by several elements is
written once. The curve group's node count is reported before the run.

### 24.5 `*PEAK`

Optional peak-factor settings. This keyword is reserved and may be implemented after
the core result path.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `METHOD` | no | `SIGMA`, `RICE`, `NONE` | `NONE` | Peak method. |
| `SIGMA` | conditional | positive real | `3` | Number of standard deviations. |
| `DURATION` | conditional | positive real | – | Duration for Rice peak factor. |
| `APPLY_TO` | no | list of components | – | Components for peak output. |

Peak factors are separate scalar summaries. They do not modify the 1σ fields and are
not applied to the RMS von Mises or magnitude values.

### 24.6 `*INCLUDE`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `FILE` | yes | path | – | File to include. |
| `ONCE` | no | `YES`, `NO` | `NO` | Include only once. |

### 24.7 `*END`

Marks the end of the deck. Content after `*END` is ignored with a warning. A missing
`*END` is a warning, not an error, unless strict mode is enabled.

---

## 25. Validation rules

### 25.1 Structural validation

- Unknown keywords are errors.
- Unknown parameters on a known keyword are errors unless documented as ignored.
- Duplicate names are errors.
- Missing required parameters are errors.
- Referenced names exist.
- Include cycles are errors.
- A data block contains the number of columns specified by its keyword.

### 25.2 Physical validation

- Frequencies are strictly increasing and non-negative.
- PSD values are finite and non-negative.
- Coherence is in `[0,1]`.
- The coherence matrix is positive semidefinite.
- Damping is positive and less than critical for every retained mode.
- Mode shapes are mass-normalized or can be normalized.
- Modal stress fields exist if stress output is requested.
- Static fields exist if stress RESVEC is requested.
- Sets are non-empty when used for output.
- Requested components are supported.
- Requested output scope is compatible with the available result data.
- The number of output curves is reported before the run.

---

## 26. Defaults

Defaults are safe and documented. The following defaults are normative:

| Setting | Default |
|---|---|
| PSD interpolation | `LOGLOG` |
| PSD outside band | `ZERO` |
| Coherence between unspecified inputs | `0` |
| Damping | no default; must be specified |
| RESVEC | `NO` |
| PSDCOM `SIGNIF` | `1e-4` |
| PSDCOM `COMODE` | `ALL` |
| PSDCOM `ForceType` | `STATIC` |
| Stress output | none; must be requested |
| Displacement output | none; must be requested |
| PSD curves | none; must be requested |
| Output format | `FRD` if a field is requested, otherwise `JSON` |
| Overwrite | `NO` |

A missing damping definition is an error, not a default.

---

## 27. Mapping from Ansys and Abaqus concepts

| Ansys or Abaqus concept | RandoliX control |
|---|---|
| `PSDUNIT` | `*PSD, TYPE=ACCEL, UNIT=G2_PER_HZ` |
| PSD table | `*PSD` data block |
| `DLOAD` base excitation | `*EXCITATION` |
| Multiple PSDs | Multiple `*EXCITATION` plus `*CORRELATION` |
| `PSDCOM` | `*PSDCOM` |
| `SIGNIF` | `*PSDCOM, SIGNIF=` |
| `COMODE` | `*PSDCOM, COMODE=` |
| `ForceType` | `*PSDCOM, FORCETYPE=` |
| RESVEC | `*RESVEC` |
| `SET` | `*MODEL` sets, referenced by `ELSET` or `SET` |
| `PSDRES` output selection | `*OUTPUT DISPLACEMENT`, `*OUTPUT STRESS`, `*PSD CURVE` |
| Abaqus `*STEP`, `*FREQUENCY` | CalculiX model deck, read-only |
| Abaqus `*EL FILE S` | CalculiX modal stress output, read-only |

The mapping is conceptual, not a syntax compatibility layer. RandoliX does not parse
Ansys or Abaqus command files.

---

## 28. Versioning and compatibility

- The control-deck format has an explicit `VERSION`.
- A major version change may remove or rename keywords.
- A minor version may add optional parameters and keywords.
- Unknown optional parameters produce a warning only if the keyword documents them as
  forward-compatible.
- Unknown result-affecting keywords are always errors.
- Deprecated keywords remain accepted for at least one major version and report a
  deprecation warning.

---

## 29. Control-deck validation ideas

1. **Round-trip parse.** A generated deck parses to the same normalized model as the
   source representation.
2. **Unknown keyword.** An unknown keyword fails with file and line.
3. **Duplicate name.** Two PSDs with the same name fail.
4. **Non-monotonic frequency.** A decreasing frequency fails.
5. **Negative PSD.** A negative value fails.
6. **LOGLOG with zero.** A zero value under log-log interpolation fails with a clear
   message.
7. **Coherence out of range.** $\gamma > 1$ fails.
8. **Non-PSD coherence matrix.** A matrix with a negative eigenvalue fails.
9. **Missing damping.** A run without damping fails.
10. **Missing modal stress.** A stress request without modal stress fails.
11. **Missing static stress.** `*RESVEC, STRESS=YES` without static fields fails.
12. **Empty element set.** A PSD curve on an empty set fails.
13. **Unsupported component.** An unknown output component fails.
14. **Unit inconsistency.** `MM` with `KG` and `N` is detected as inconsistent or
    converted with an explicit report.
15. **Include cycle.** A cycle fails with the include stack.
16. **Continuation.** A continued keyword line parses identically to the same line
    written without continuation.
17. **Quoting.** A quoted name with a comma survives parsing.
18. **Direction vector.** A zero-length direction vector fails.
19. **Arbitrary direction.** An arbitrary direction excitation equals the linear
    combination of the axis excitations with the same spectra.

---

## 30. References

1. CalculiX CrunchiX User's Manual, `*FREQUENCY`, `*NODE FILE`, `*EL FILE`,
   `STORAGE`, `SOLVER=MATRIXSTORAGE`, `.eig`, `.frd`, `.dat`, `*BOUNDARY`,
   `*EQUATION`, `*ORIENTATION`.
2. CalculiX GraphiX manual, FRD result format.
3. PrePoMax documentation, CalculiX result import.
4. Abaqus Analysis User's Guide, input-file syntax (for terminology only).
5. Ansys Mechanical APDL Command Reference, `PSDCOM`, `PSDUNIT`, `SPOPT`.
6. RandoliX documents 01–05 for the mathematics and result semantics referenced here.
