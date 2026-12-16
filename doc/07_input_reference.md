# 07 — Input Reference

This document is a condensed reference of the RandoliX control deck: every keyword,
every parameter, and a one-line description. It is written for daily use.

[06_calculix_interface_and_control_deck.md](06_calculix_interface_and_control_deck.md)
Part B is normative for grammar details, scope rules, and diagnostics. If the two
documents disagree, document 06 wins.

---

## 1. Deck skeleton

```text
** comments
*JOB, <name>                 required, exactly once
*GRAVITY, <value>            required, exactly once
*OUTDIR[, <path>]            optional, global output directory

<damping>                    required: *DAMPINGCONSTANT or *DAMPINGRAYLEIGH
<spectra>                    required: *PSD + *PSDPOINT pairs
<controls>                   optional: *COMBINATION, *RESVEC
<output requests>            optional: *OUTPUTDISP, *OUTPUTSTRESS, *OUTCURVE

*STEP, <name>                required, at least one
  *OUTDIR[, <path>]          optional, step output directory
  *EXCITATION, ...           required, exactly once per step
  *RESVECSTATICRESULT, ...   optional, zero or more
*END STEP
```

---

## 2. Syntax in brief

| Rule | Behaviour |
|---|---|
| Keyword marker | `*` in the first non-blank column. |
| Keyword case | Case-insensitive, internal blanks ignored (`*END STEP` = `*ENDSTEP`). |
| Parameter separator | Comma. |
| Comment | Full line starting with `**`. No trailing comments. |
| Continuation | A line ending with `,` continues on the next line. The parts are joined with one space. A continuation line may not start with `*`. |
| Quoting | Double quotes. A literal quote is written `""`. Commas inside quotes are not separators. |
| Data lines | Not allowed. Every value is a keyword parameter. |
| Numbers | Invariant culture: `.` decimal point, `e`/`E` exponent, finite only. |
| Booleans | `YES`/`NO`, `TRUE`/`FALSE`, `1`/`0`. |
| Names | Letters, digits, `_`, `-`, `.`. No path separators. Case-preserving, uniqueness checked case-insensitively. |

An empty optional parameter is written by omitting it, not by a trailing comma. A
trailing comma always means continuation.

---

## 3. Global keywords

Global keywords appear outside `*STEP`. They apply to the whole run.

### 3.1 `*JOB`

| Item | Value |
|---|---|
| Syntax | `*JOB, <name>` |
| Required | Yes, exactly once |
| Fields | 1 |
| Description | Job name. Selects the CalculiX files `<name>.inp`, `<name>.frd`, `<name>.dat`, and optionally `<name>.eig` or `<name>.sti`/`<name>.mas`/`<name>.dof`. |
| Validation | Name characters `[A-Za-z0-9_.-]`, not `.` or `..`, no trailing `.` |

### 3.2 `*GRAVITY`

| Item | Value |
|---|---|
| Syntax | `*GRAVITY, <value>` |
| Required | Yes, exactly once |
| Fields | 1 |
| Description | Standard gravity in model length and time units. `9.80665` for `(m, s)`, `9806.65` for `(mm, s)`, `386.0886` for `(in, s)`. Converts the input PSD from `g²/Hz` to physical acceleration. |
| Validation | Finite and greater than zero |

### 3.3 `*OUTDIR`

| Item | Value |
|---|---|
| Syntax | `*OUTDIR` or `*OUTDIR, <path>` |
| Required | No, at most once outside `*STEP` |
| Fields | 0 or 1 |
| Description | Global output directory. Empty or absent means the directory of the control deck file. A relative path is resolved against the control deck directory. |
| Validation | At most one field |

### 3.4 `*DAMPINGCONSTANT`

| Item | Value |
|---|---|
| Syntax | `*DAMPINGCONSTANT, <zeta>` |
| Required | Yes, one damping definition in total |
| Fields | 1 |
| Description | Constant modal damping ratio applied to every mode. |
| Validation | $0 < \zeta < 1$ |

### 3.5 `*DAMPINGRAYLEIGH`

| Item | Value |
|---|---|
| Syntax | `*DAMPINGRAYLEIGH, <alpha>, <beta>` |
| Required | Yes, one damping definition in total |
| Fields | 2 |
| Description | Rayleigh damping with the modal ratio $\zeta_i = \alpha/(2\omega_i) + \beta\omega_i/2$. |
| Validation | Both non-negative, at least one positive. Exactly one damping keyword per deck. |

### 3.6 `*PSD`

| Item | Value |
|---|---|
| Syntax | `*PSD, <shortname>, "<display name>"` |
| Required | Yes, at least one spectrum |
| Fields | 2 |
| Description | Declares a named one-sided acceleration PSD in `g²/Hz`. The short name is used by `*PSDPOINT` and `*EXCITATION`. The display name appears in summaries and output metadata. |
| Validation | Short name characters `[A-Za-z0-9_.-]`, unique case-insensitively; display name not empty |

### 3.7 `*PSDPOINT`

| Item | Value |
|---|---|
| Syntax | `*PSDPOINT, <shortname>, <frequency>, <value>` |
| Required | Yes, at least two per spectrum |
| Fields | 3 |
| Description | One table point of a spectrum. Frequency in `[f]`, value in `g²/Hz`. |
| Validation | Frequency finite and non-negative; value finite and non-negative; frequencies strictly increasing within a spectrum; at least one positive value per spectrum; the short name must exist |

### 3.8 `*COMBINATION`

| Item | Value |
|---|---|
| Syntax | `*COMBINATION, <method>` |
| Required | No, at most once |
| Fields | 1 |
| Default | `FULL` |
| Description | Mode combination method: `FULL` (exact PSD covariance), `SRSS`, `CQC`, or `ABS`. |
| Validation | One of the four names; `FULL` is required when `*RESVEC` is `YES` |

### 3.9 `*RESVEC`

| Item | Value |
|---|---|
| Syntax | `*RESVEC, <bool>` |
| Required | No, at most once |
| Fields | 1 |
| Default | `NO` |
| Description | Enables residual vector static correction for truncated modes. |
| Validation | Requires `*COMBINATION, FULL`; requires a static result for every excited axis when stress output is requested |

### 3.10 `*OUTPUTDISP`

| Item | Value |
|---|---|
| Syntax | `*OUTPUTDISP, <component>, ...` |
| Required | No, at most once |
| Fields | 1 or more |
| Description | Requests 1σ displacement components. Components: `ux`, `uy`, `uz` (1σ) and `usum` (RMS magnitude). |
| Validation | At least one component, no duplicates, known names only |

### 3.11 `*OUTPUTSTRESS`

| Item | Value |
|---|---|
| Syntax | `*OUTPUTSTRESS, <component>, ...` |
| Required | No, at most once |
| Fields | 1 or more |
| Description | Requests 1σ stress components. Components: `sx`, `sy`, `sz`, `txy`, `txz`, `tyz` (1σ) and `smises` (RMS von Mises). |
| Validation | At least one component, no duplicates, known names only |

### 3.12 `*OUTCURVE`

| Item | Value |
|---|---|
| Syntax | `*OUTCURVE, NODE, <node id>, "<name>"` or `*OUTCURVE, SELECTION, "<set>"` |
| Required | No, any number |
| Fields | 3 for `NODE`, 2 for `SELECTION` |
| Description | Requests PSD response curves. `NODE` writes curves at one node. `SELECTION` resolves an element set to its unique nodes and writes one curve per node. |
| Validation | Node id positive; names not empty and unique case-insensitively; first field is `NODE` or `SELECTION` |

---

## 4. Step keywords

Step keywords appear between `*STEP` and `*END STEP`.

### 4.1 `*STEP`

| Item | Value |
|---|---|
| Syntax | `*STEP, <name>` |
| Required | Yes, at least one |
| Fields | 1 |
| Description | Opens a load case. Each step is one excitation direction and is solved and written separately. |
| Validation | Name characters `[A-Za-z0-9_.-]`, unique case-insensitively; steps may not nest |

### 4.2 `*END STEP`

| Item | Value |
|---|---|
| Syntax | `*END STEP` |
| Required | Yes, one per `*STEP` |
| Fields | 0 |
| Description | Closes the current step. |
| Validation | A matching open `*STEP` must exist |

### 4.3 `*OUTDIR` inside a step

| Item | Value |
|---|---|
| Syntax | `*OUTDIR` or `*OUTDIR, <path>` |
| Required | No, at most once per step |
| Fields | 0 or 1 |
| Description | Overrides the output directory for this step only. Empty or absent inherits the global directory. A relative path is resolved against the global output directory, not the control deck directory. |
| Validation | At most one per step |

### 4.4 `*EXCITATION`

| Item | Value |
|---|---|
| Syntax | `*EXCITATION, <shortname>, <x>, <y>, <z>` |
| Required | Yes, exactly once per step |
| Fields | 4 |
| Description | Associates a spectrum with a base-excitation direction. The direction vector is normalized, so `1, 1, 0` and `0.7071, 0.7071, 0` are equivalent. |
| Validation | The spectrum must exist; the vector must not be zero |

### 4.5 `*RESVECSTATICRESULT`

| Item | Value |
|---|---|
| Syntax | `*RESVECSTATICRESULT, <axis>, <path>` |
| Required | No, zero or more per step |
| Fields | 2 |
| Description | Static CalculiX stress field for one global axis, used for residual stress correction. Axis is `X`, `Y`, or `Z`. The path is resolved against the control deck directory. |
| Validation | Known axis, no duplicate axis in the same step, non-empty path, `*RESVEC, YES` must be set |

---

## 5. Cross-field rules

| Rule | Result |
|---|---|
| `*RESVEC, YES` with `*COMBINATION` other than `FULL` | Error |
| `*RESVEC, YES` with `*OUTPUTSTRESS` and a step missing a static result for an excited axis | Error |
| `*RESVEC, NO` with any `*RESVECSTATICRESULT` | Error |
| Step without `*EXCITATION` | Error |
| Two damping keywords | Error |
| Global keyword inside `*STEP` | Error |
| Step keyword outside `*STEP` | Error |
| Repeated singular keyword (`*JOB`, `*GRAVITY`, `*OUTDIR`, `*COMBINATION`, `*RESVEC`, `*OUTPUTDISP`, `*OUTPUTSTRESS`) | Error |
| Unknown keyword | Error |

An axis counts as excited when its direction component is non-zero. An oblique direction
therefore requires static results for every axis it touches.

---

## 6. Defaults

| Setting | Default |
|---|---|
| `*OUTDIR` | Directory of the control deck file |
| Step `*OUTDIR` | Global output directory |
| `*COMBINATION` | `FULL` |
| `*RESVEC` | `NO` |
| Displacement output | None |
| Stress output | None |
| PSD curves | None |
| PSD interpolation | Log-log on segments with positive endpoints and $f_i > 0$, linear otherwise |
| PSD outside the table | Zero |
| Damping | No default, must be specified |

---

## 7. Example

The following deck is syntactically complete and passes parsing and validation.

```text
** Two horizontal load cases with residual correction
*JOB, demo
*GRAVITY, 9806.65
*DAMPINGCONSTANT, 0.02

*PSD, ground, "Ground acceleration"
*PSDPOINT, ground, 1.0, 0.001
*PSDPOINT, ground, 10.0, 0.01
*PSDPOINT, ground, 100.0, 0.001

*COMBINATION, FULL
*RESVEC, YES

*OUTPUTDISP, ux, uy, uz, usum
*OUTPUTSTRESS, sx, sy, sz, txy, txz, tyz, smises
*OUTCURVE, NODE, 42, "tip-x"

*STEP, x
*EXCITATION, ground, 1, 0, 0
*RESVECSTATICRESULT, X, static_x.frd
*END STEP

*STEP, y
*EXCITATION, ground, 0, 1, 0
*RESVECSTATICRESULT, Y, static_y.frd
*END STEP
```

This deck resolves to two load cases named `x` and `y`, both written into the control
deck directory. All paths are relative to the control deck file.
