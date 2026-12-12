# 07 — Input Deck Reference

This document defines the grammar and the keywords of the RandoliX PSD control deck.
The deck is a separate control file. It references a CalculiX model and CalculiX result
files; it is not a replacement for the CalculiX model deck.

No runnable example deck is included here. The feature set is documented, but a deck is
only published once the corresponding feature exists and is covered by a test.

---

## 1. File model

### 1.1 Encoding and line structure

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

### 1.2 Comments

- A line whose first non-blank characters are `**` is a comment.
- A `!` character outside a quoted string starts a trailing comment.
- Comments are not allowed inside a quoted string.
- Comment text is preserved in the parsed deck only for diagnostics; it does not affect
  results.

### 1.3 Continuation

A keyword line or data line that ends with a comma continues on the next line. The
continuation is joined with a single space. A continuation may not start a new keyword.

This rule is intentionally simple. It avoids ambiguity between a trailing comma as a
separator and a trailing comma as a continuation marker.

### 1.4 Includes

`*INCLUDE` inserts another file at the current position.

- The path is resolved relative to the directory of the including file.
- Absolute paths are allowed only when the control deck enables them.
- Include cycles are detected and rejected.
- The maximum include depth is configurable and finite.
- Diagnostics report the full include stack.

### 1.5 Quoting

Values that contain commas, spaces, or `!` must be quoted with double quotes. A double
quote inside a quoted value is escaped by doubling it. Single quotes are not special.

### 1.6 Numeric syntax

- Decimal point: `.`.
- Exponent: `e` or `E`.
- No thousands separators.
- `Inf`, `NaN`, and `-Inf` are invalid.
- Integer parameters reject fractional values.
- Boolean values are `YES`/`NO`, `TRUE`/`FALSE`, or `1`/`0`.

### 1.7 Units in values

Most numeric parameters are interpreted in the unit system declared by `*UNITS`.
Parameters that carry an explicit unit suffix are documented individually.

---

## 2. Deck structure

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
before execution. The documentation and diagnostics use the logical order above.

---

## 3. Header and units

### 3.1 `*RANDOLIX`

Declares the deck and its format version.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `VERSION` | yes | `1.0` | – | Control-deck format version. |
| `NAME` | no | text | file name | Run name used in logs and manifests. |

The version is checked against the supported versions. An unknown major version is a
fatal error. An unknown minor version produces a warning if all used keywords are known.

### 3.2 `*UNITS`

Declares the consistent unit system of the model and the output.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `LENGTH` | yes | `M`, `MM`, `CM`, `IN` | – | Model length unit. |
| `MASS` | yes | `KG`, `T`, `G`, `LB` | – | Model mass unit. |
| `TIME` | yes | `S` | `S` | Time unit. |
| `FORCE` | no | `N`, `KN`, `LBF` | derived | Force unit. |
| `STRESS` | no | `PA`, `KPA`, `MPA`, `GPA`, `PSI` | derived | Stress unit. |
| `ACCEL` | no | `G` | `G` | Acceleration input unit. |

The declarations must form a consistent system. For example, `MM` with `T` and `S`
gives force in `N` and stress in `MPa`. The parser validates the consistency and reports
the derived units in the startup log.

`ACCEL=G` is the only supported input acceleration unit in version 1.0. The value
`G` means standard gravity, $9.80665\ \mathrm{m}/\mathrm{s}^2$, independent of the length unit.

---

## 4. Model and result references

### 4.1 `*MODEL`

References the CalculiX model deck that defines nodes, elements, sets, materials,
sections, orientations, boundary conditions, and equations.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `FILE` | yes | path | – | CalculiX model deck. |
| `READ_SETS` | no | `YES`, `NO` | `YES` | Read node and element sets. |
| `READ_BC` | no | `YES`, `NO` | `YES` | Read boundary conditions and equations. |
| `STRICT` | no | `YES`, `NO` | `YES` | Reject unknown result-affecting keywords. |

The model deck is read-only. RandoliX never writes to it.

### 4.2 `*MODAL`

References the CalculiX modal result files.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `FRD` | yes | path | – | Modal displacement and stress result file. |
| `DAT` | yes | path | – | Frequencies, participation factors, effective mass. |
| `EIG` | no | path | – | Eigenvalues, eigenvectors, and optional matrix data. |
| `STI` | no | path | – | Stiffness matrix storage, if used. |
| `MAS` | no | path | – | Mass matrix storage, if used. |
| `DOF` | no | path | – | DOF map for matrix storage. |
| `MODES` | no | integer | all | Maximum number of modes to read. |
| `MIN_FREQ` | no | frequency | 0 | Lower mode frequency bound. |
| `MAX_FREQ` | no | frequency | ∞ | Upper mode frequency bound. |

The modal result must contain:

- frequencies and mode shapes;
- participation factors or enough data to compute them;
- modal stress fields if stress output is requested.

If `MAS` or `STI` is missing and RESVEC is requested, the run fails with a clear
instruction unless an equivalent `.eig` data set is available.

---

## 5. Damping

### 5.1 `*DAMPING`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `MODEL` | no | `CONSTANT`, `RAYLEIGH`, `TABLE` | `CONSTANT` | Damping model. |
| `ZETA` | conditional | positive real | – | Constant modal damping ratio. |
| `ALPHA` | conditional | non-negative real | – | Mass-proportional Rayleigh coefficient. |
| `BETA` | conditional | non-negative real | – | Stiffness-proportional Rayleigh coefficient. |
| `TABLE` | conditional | name | – | Per-mode damping table. |

For `MODEL=CONSTANT`, `ZETA` is required and must satisfy `0 < ZETA < 1`.

For `MODEL=RAYLEIGH`, `ALPHA` and `BETA` are required. At least one must be positive.
The resulting modal damping ratio must satisfy $0 < \zeta_i < 1$ for every retained mode.
A mode outside this range is a fatal error.

For `MODEL=TABLE`, a data block follows with two columns: mode number or frequency, and
damping ratio. Missing modes are an error unless a default is explicitly declared.

Zero damping is rejected for a resonant PSD analysis because the response variance is
unbounded at a resonance.

---

## 6. Frequency settings

### 6.1 `*FREQUENCY`

Defines the output and integration frequency grid.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `MIN` | no | frequency | lowest PSD frequency | Lower bound. |
| `MAX` | no | frequency | highest PSD frequency | Upper bound. |
| `POINTS` | no | integer ≥ 2 | 1000 | Number of output frequency points. |
| `SPACING` | no | `LINEAR`, `LOG` | `LOG` | Output grid spacing. |
| `INTEGRATION_TOL` | no | positive real | `1e-6` | Relative integration tolerance. |
| `PEAK_REFINEMENT` | no | `YES`, `NO` | `YES` | Refine around resonances. |
| `PEAK_BANDWIDTH` | no | positive real | `8` | Half-power bandwidths to refine on each side. |

The integration grid is not the same as the output grid. The integrator may use a finer
adaptive grid. The output grid is written to CSV and used for PSD curves.

`MIN` and `MAX` must lie inside the union of the defined PSD bands, unless the user
explicitly allows zero PSD outside the band.

---

## 7. PSD definitions

### 7.1 `*PSD`

Defines a named one-sided PSD.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `NAME` | yes | text | – | Unique PSD name. |
| `TYPE` | no | `ACCEL` | `ACCEL` | PSD quantity. |
| `UNIT` | no | `G2_PER_HZ` | `G2_PER_HZ` | PSD unit. |
| `INTERPOLATION` | no | `LINEAR`, `LOGLOG`, `CONSTANT` | `LOGLOG` | Interpolation between points. |
| `OUTSIDE` | no | `ZERO`, `ERROR` | `ZERO` | Behaviour outside the table. |
| `NORMALIZE` | no | `YES`, `NO` | `NO` | Normalize the PSD to a declared RMS. |
| `RMS` | conditional | positive real | – | Target RMS if `NORMALIZE=YES`. |

A data block follows with two columns: frequency and PSD value.

Rules:

- Frequencies must be strictly increasing.
- Frequencies must be non-negative.
- PSD values must be non-negative and finite.
- At least two points are required.
- `LOGLOG` requires positive PSD values.
- Duplicate names are invalid.
- A PSD with zero total area is invalid.

`TYPE=ACCEL` and `UNIT=G2_PER_HZ` are the primary supported combination. Other types
and units are reserved for future versions and must be rejected if not implemented.

### 7.2 Normalization

If `NORMALIZE=YES`, the input table is scaled so that

$$
\int_0^\infty S(f)\ df = \mathrm{RMS}^2.
$$

The scale factor is applied before any excitation is built. The run log records the
original and normalized RMS.

---

## 8. Excitation definitions

### 8.1 `*EXCITATION`

Associates a PSD with a direction or support group.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `NAME` | yes | text | – | Unique excitation name. |
| `PSD` | yes | name | – | Referenced `*PSD`. |
| `DIRECTION` | conditional | `X`, `Y`, `Z`, or vector | – | Global base direction. |
| `SUPPORT` | conditional | set name | – | Support group for multi-support excitation. |
| `SCALE` | no | real | `1.0` | Amplitude scale factor. |
| `PHASE` | no | angle | `0` | Phase offset, degrees or radians as declared. |
| `ANGLE_UNIT` | no | `DEG`, `RAD` | `DEG` | Unit of `PHASE`. |

Exactly one of `DIRECTION` or `SUPPORT` must be present. A direction may be a unit vector
$(n_x, n_y, n_z)$; it is normalized and checked for zero length.

The excitation name is used by `*CORRELATION` and by output summaries.

### 8.2 `*CORRELATION`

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

The complete coherence matrix must be Hermitian positive semidefinite at every
frequency. A violation is a fatal error unless an explicit repair mode is enabled and
reported.

---

## 9. RESVEC

### 9.1 `*RESVEC`

Requests residual-vector static correction.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `ENABLE` | no | `YES`, `NO` | `NO` | Enable residual correction. |
| `DIRECTIONS` | no | list of `X,Y,Z` | all excitation directions | Directions to correct. |
| `SUPPORTS` | no | list of set names | – | Support groups to correct. |
| `STRESS` | no | `YES`, `NO` | `NO` | Also correct stress. |
| `SOLVER` | no | `AUTO`, `PARDISO`, `DSS`, `MUMPS` | `AUTO` | Sparse solver. |
| `STATIC_ACCEL` | no | `G`, `M_S2`, `MM_S2` | `G` | Unit acceleration of the static fields. |
| `STATIC_FRD_X` | conditional | path | – | Static stress field for X. |
| `STATIC_FRD_Y` | conditional | path | – | Static stress field for Y. |
| `STATIC_FRD_Z` | conditional | path | – | Static stress field for Z. |
| `STATIC_FRD` | conditional | list of paths | – | Static fields for support groups. |
| `TOL` | no | positive real | `1e-8` | Orthogonality and solve tolerance. |
| `CACHE` | no | `YES`, `NO` | `YES` | Cache residual vectors. |

Rules:

- `ENABLE=YES` requires a constrained stiffness matrix and a consistent DOF map.
- `STRESS=YES` requires the static stress fields for every corrected direction or
  support group.
- If `STRESS=YES` and a static field is missing, the default is a fatal error.
- A documented downgrade `STRESS=NO` may be used to continue with a warning.
- The unit of the static fields must match `STATIC_ACCEL`. Mixing units is fatal.
- `SOLVER=AUTO` chooses the available native solver within the RAM budget.

---

## 10. PSDCOM

### 10.1 `*PSDCOM`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `SIGNIF` | no | `0..1` | `1e-4` | Significance threshold. |
| `COMODE` | no | `ALL` or positive integer | `ALL` | First N modes to combine. |
| `FORCETYPE` | no | `STATIC`, `TOTAL` | `STATIC` | Modal force type. |
| `REPORT` | no | `YES`, `NO` | `YES` | Write the cut report. |
| `WARN_EFFECTIVE_MASS` | no | `0..1` | `0.90` | Warn below this effective mass fraction. |
| `WARN_CAPTURE` | no | `0..1` | `0.99` | Warn below this captured variance fraction. |
| `FAIL_CAPTURE` | no | `0..1` | off | Fail below this captured variance fraction. |
| `RANK` | no | positive integer | off | Optional rank truncation of the covariance. |
| `RANK_TOL` | no | positive real | `1e-10` | Eigenvalue floor for rank truncation. |

`SIGNIF` applies to the dynamic modal covariance terms. `COMODE` applies to the first N
modes in ascending frequency order. Residual-static terms are retained when RESVEC is
enabled and are reported separately.

`FORCETYPE=STATIC` is the default and the supported choice for Path A displacement and
stress fields. `FORCETYPE=TOTAL` is accepted only for quantities for which the inertial
force basis is available.

---

## 11. Output requests

### 11.1 `*OUTPUT`

Global output settings.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `DIRECTORY` | no | path | `results` | Output directory. |
| `FORMAT` | no | list of `FRD`, `CSV`, `JSON` | `FRD` | Output formats. |
| `OVERWRITE` | no | `YES`, `NO` | `NO` | Overwrite existing results. |
| `PREFIX` | no | text | run name | Output file prefix. |
| `ATOMIC` | no | `YES`, `NO` | `YES` | Write via temporary files. |
| `MANIFEST` | no | `YES`, `NO` | `YES` | Write a run manifest. |

`FRD` is the primary field format for PrePoMax. `CSV` and `JSON` are used for PSD curves
and summaries. `VTU` is reserved for a later version.

### 11.2 `*OUTPUT DISPLACEMENT`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `COMPONENTS` | yes | list of `UX`, `UY`, `UZ`, `UMAG`, `NONE` | – | Fields to write. |
| `SET` | no | node or element set | all nodes | Output scope. |
| `FORMAT` | no | list of formats | global format | Override global format. |

If `COMPONENTS` is omitted or `NONE`, no displacement field is written.

### 11.3 `*OUTPUT STRESS`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `COMPONENTS` | yes | list of `SXX`, `SYY`, `SZZ`, `SXY`, `SYZ`, `SZX`, `VMISES`, `NONE` | – | Fields to write. |
| `SET` | no | node or element set | all nodes | Output scope. |
| `FORMAT` | no | list of formats | global format | Override global format. |
| `AVERAGING` | no | `CALCULIX`, `MEAN` | `CALCULIX` | Duplicate-resolution policy. |
| `COORDINATE` | no | `GLOBAL` | `GLOBAL` | Output coordinate system. Version 1.0 writes global components only. |

If `COMPONENTS` is omitted or `NONE`, no stress field is written.

`VMISES` is always the statistically consistent value defined in document 06. A request
for `VMISES_NAIVE` is not accepted; the solver must not produce the inconsistent value
under an ambiguous label.

### 11.4 `*PSD CURVE`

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
functional of the stress components, and its PSD is not a linear transfer. The von Mises
result is provided as a 1σ RMS field, not as a PSD curve. Component stress PSDs are
available for spectral diagnostics.

The element set is resolved to unique nodes. A node shared by several elements is
written once. The curve group's node count is reported before the run.

### 11.5 `*PEAK`

Optional peak-factor settings.

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `METHOD` | no | `SIGMA`, `RICE`, `NONE` | `NONE` | Peak method. |
| `SIGMA` | conditional | positive real | `3` | Number of standard deviations. |
| `DURATION` | conditional | positive real | – | Duration for Rice peak factor. |
| `APPLY_TO` | no | list of components | – | Components for peak output. |

Peak factors are separate scalar summaries. They do not modify the 1σ fields.

### 11.6 `*INCLUDE`

| Parameter | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `FILE` | yes | path | – | File to include. |
| `ONCE` | no | `YES`, `NO` | `NO` | Include only once. |

### 11.7 `*END`

Marks the end of the deck. Content after `*END` is ignored with a warning. A missing
`*END` is a warning, not an error, unless strict mode is enabled.

---

## 12. Validation rules

### 12.1 Structural validation

- Unknown keywords are errors.
- Unknown parameters on a known keyword are errors unless documented as ignored.
- Duplicate names are errors.
- Missing required parameters are errors.
- Referenced names must exist.
- Include cycles are errors.
- A data block must contain the number of columns specified by its keyword.

### 12.2 Physical validation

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

### 12.3 Resource validation

- The estimated memory is compared with the RAM budget before allocation.
- The number of output curves is reported before the run.
- The estimated output size is reported.
- If the budget is insufficient, the solver may propose a smaller block size or an
  out-of-core strategy, but it must not silently exceed the budget.

---

## 13. Defaults

Defaults must be safe and documented. The following defaults are normative:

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

A missing damping definition is an error, not a default. A run without damping is
physically invalid at resonance.

---

## 14. Mapping from Ansys and Abaqus concepts

| Ansys / Abaqus concept | RandoliX control |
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

## 15. Versioning and compatibility

- The control-deck format has an explicit `VERSION`.
- A major version change may remove or rename keywords.
- A minor version may add optional parameters and keywords.
- Unknown optional parameters produce a warning only if the keyword documents them as
  forward-compatible.
- Unknown result-affecting keywords are always errors.
- Deprecated keywords remain accepted for at least one major version and log a
  deprecation warning.

---

## 16. Validation ideas

1. **Round-trip parse.** A generated deck must parse to the same normalized model as
   the source representation.
2. **Unknown keyword.** An unknown keyword must fail with file and line.
3. **Duplicate name.** Two PSDs with the same name must fail.
4. **Non-monotonic frequency.** A decreasing frequency must fail.
5. **Negative PSD.** A negative value must fail.
6. **LOGLOG with zero.** A zero value under log-log interpolation must fail with a
   clear message.
7. **Coherence out of range.** $\gamma > 1$ must fail.
8. **Non-PSD coherence matrix.** A matrix with a negative eigenvalue must fail.
9. **Missing damping.** A run without damping must fail.
10. **Missing modal stress.** A stress request without modal stress must fail.
11. **Missing static stress.** `*RESVEC, STRESS=YES` without static fields must fail.
12. **Empty element set.** A PSD curve on an empty set must fail.
13. **Unsupported component.** An unknown output component must fail.
14. **Unit inconsistency.** `MM` with `KG` and `N` must be detected as inconsistent or
    converted with an explicit report.
15. **Include cycle.** A cycle must fail with the include stack.
16. **Continuation.** A continued keyword line must parse identically to the same line
    written without continuation.
17. **Quoting.** A quoted name with a comma must survive parsing.

---

## 17. References

1. CalculiX CrunchiX User's Manual, input-deck syntax and keyword conventions.
2. Abaqus Analysis User's Guide, input-file syntax.
3. Ansys Mechanical APDL Command Reference, `PSDCOM`, `PSDUNIT`, `SPOPT`.
4. RandoliX documents 03, 04, 05, 06, 08, and 09 for the mathematics and output
   semantics referenced here.
