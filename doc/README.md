# RandoliX Documentation

This directory contains the normative technical documentation for RandoliX, a
modal random-vibration solver built on CalculiX modal results.

The documentation is written for engineers, reviewers, and implementers. It defines
the mathematics, units, sign conventions, file interfaces, and result semantics needed
to solve the random-vibration problem. It deliberately does not describe command-line
options, logging, performance tuning, or software architecture.

---

## 1. Reading order

| Document | Purpose |
|---|---|
| [00_solver_overview.md](00_solver_overview.md) | Readable end-to-end overview: inputs, flow, step-by-step formulas with symbol tables, and outputs. Start here. |
| [01_modal_basis_and_resvec.md](01_modal_basis_and_resvec.md) | Generalized eigenvalue problem, mass normalization, participation factors, effective mass, damping, truncation, residual vectors, and RESVEC. |
| [02_random_vibration_and_psd.md](02_random_vibration_and_psd.md) | Stationary random processes, one-sided PSD, base excitation, transfer functions, multi-directional inputs, response PSD, RMS, interpolation, integration, and peak factor. |
| [03_mode_combination_and_psdcom.md](03_mode_combination_and_psdcom.md) | Modal covariance, direct integration, CQC/SRSS/ABS, PSDCOM, significance, cut analysis, covariance factorization, and block processing. |
| [04_stress_and_displacement_results.md](04_stress_and_displacement_results.md) | Displacement covariance, stress basis, stress covariance, 1σ components, RMS von Mises, principal values, and PSD curve semantics. |
| [05_units_and_conventions.md](05_units_and_conventions.md) | Notation, generic unit symbols, `g`, one-sided PSD, frequency conversion, real covariance, sign conventions, 1σ versus RMS, and static-field unit bridge. |
| [06_calculix_interface_and_control_deck.md](06_calculix_interface_and_control_deck.md) | Read-only CalculiX files, `.dat`, `.frd`, `.eig`, `.sti`/`.mas`/`.dof`, the model-deck subset, and what the PSD control deck must express. |
| [07_input_reference.md](07_input_reference.md) | Condensed control-deck reference: every keyword, every parameter, and a short description. |

A reader who wants a readable end-to-end overview starts with document 00. The shortest
path to the core mathematics then reads documents 01, 02, 03, and 04 in that order.
Document 05 defines the conventions used by all four. Document 06 defines the external
interfaces.

---

## 2. Scope of the solver

RandoliX consumes an existing CalculiX modal solution. It does not run CalculiX and
does not perform a new eigenanalysis of the structure.

The primary result is a set of random-vibration fields:

- 1σ displacement components and, if requested, the RMS displacement magnitude;
- 1σ stress components and, if requested, the RMS von Mises stress;
- PSD response curves in `g²/Hz` at nodes selected through element sets.

The stress basis is the modal stress written by CalculiX when the modal step requests
element stress output. This is **Path A** and is the only supported stress path.
RandoliX combines the modal stress basis with the modal covariance matrix. It does not
reconstruct stresses from displacements with its own element library.

Excitation is a single base with one or more correlated directions. Multi-support
excitation with independent support groups is outside the current scope.

RESVEC is supported. It requires the constrained stiffness and mass matrices and, for
stress correction, static CalculiX stress fields for the three global axes.

---

## 3. Documentation conventions

- All documentation and `AGENTS.md` are written in English.
- `doc/` is the normative source for formulas, symbols, units, sign conventions, file
  formats, and result semantics.
- Every formula that affects a result states the formula, a symbol table with the
  meaning and the unit of every symbol, the unit of the result, and the assumptions
  under which it is valid.
- Every matrix, vector, and tensor example states its dimensions and the meaning of
  the rows and columns.
- Symbols and formulas in running text are inline math. Code spans are reserved for
  keywords, file names, and unit strings.
- No runnable example deck is published before the feature exists and is covered by a
  test. Keyword grammar and parameter semantics may be described. Keyword, parameter,
  column, and component names become normative only once the feature exists and is
  covered by a test.

### 3.1 Generic unit symbols

RandoliX is unit-agnostic. It reads one consistent model unit system, computes in that
system, and writes results in the same system. It does not convert to SI. The symbol
tables therefore express units as dimensions, not as concrete SI units. The base
symbols are:

| Symbol | Meaning |
|---|---|
| `[L]` | length unit |
| `[M]` | mass unit |
| `[T]` | time unit |

The derived symbols used in the documentation are:

| Symbol | Meaning | In base symbols |
|---|---|---|
| `[F]` | force unit | `[M][L][T]⁻²` |
| `[S]` | stress unit | `[M][L]⁻¹[T]⁻²` |
| `[A]` | acceleration unit | `[L][T]⁻²` |
| `[f]` | frequency unit | `[T]⁻¹` |

The following derived units are used in the tables:

| Quantity | Unit |
|---|---|
| Mass-normalized mode shape $\boldsymbol\phi_i$ | `1/√[M]` |
| Modal coordinate $q_i$ | `√[M]·[L]` |
| Participation factor $\Gamma_i$ | `√[M]` |
| Modal force $p_i$ | `[F]/√[M]` |
| Transfer function $H_i$, residual vector $\boldsymbol\psi_k$ | `[T]²` |
| Stiffness matrix $\mathbf K$ | `[M]/[T]²` |
| Damping matrix $\mathbf C$ | `[M]/[T]` |
| Power spectral density of a quantity $x$ | `[x]²/[f]` |
| Load vector per unit base acceleration $\mathbf F_{0,k}$ | `[M]` |
| Residual stress per unit base acceleration | `[S]/[A]` |

Two items remain tied to a concrete physical reference:

- **Standard gravity $g$.** It is the only physical constant in the calculation. Its
  value depends on the model length and time units: `9.80665` for `(m, s)`, `9806.65`
  for `(mm, s)`, `386.0886` for `(in, s)`. The bridge is defined in
  [05_units_and_conventions.md](05_units_and_conventions.md).
- **The input acceleration PSD unit `g²/Hz`.** It is a user-facing declaration, not a
  solver-internal unit. `g` is interpreted in the model unit system, and `Hz` denotes
  `[f]`.

All formulas are valid only when every quantity comes from the same consistent unit
system. Mixing two systems is an input error, not a unit conversion.

### 3.2 Math markup

The documents target GitHub's Markdown renderer. GitHub passes `$$...$$` blocks to
MathJax after its own Markdown processing, so a few LaTeX constructs must be avoided:

- Keep the math-block delimiters on their own lines, separated from the surrounding
  text by blank lines.
- Never leave a line inside a block that contains only `=` or `-`. Markdown reads such
  a line as a setext heading underline and splits the block, which prevents MathJax
  from seeing it.
- Write `\lbrace` and `\rbrace` instead of `\{` and `\}`.
- Write `\ ` (control space) for spacing instead of `\,`, `\;`, `\!`, or `\:`. GitHub
  removes the backslash because these are escapable punctuation characters.
- Use plain `\\` as the row separator inside matrices. Do not use `\\[6pt]` or other
  optional row spacing.
- Do not put an unescaped `|` inside a table cell, including inside code spans and
  inline math. Use `\lvert`, `\rvert`, `\lVert`, or `\rVert`.
- Do not use `\operatorname`. GitHub blocks it. Write `\mathrm{diag}` and `\mathrm{tr}`
  instead.
- Do not write `^*` inside math. Use `^{\ast}`, because an unpaired `*` can be read as
  Markdown emphasis.

Inline formulas use `$...$` with no space immediately inside the delimiters.

---

## 4. References

1. CalculiX CrunchiX User's Manual, `*FREQUENCY`, `*NODE FILE`, `*EL FILE`, matrix
   storage, and the `.frd` format.
2. Ansys Mechanical APDL Command Reference, `PSDCOM`.
3. Ansys Mechanical APDL Structural Analysis Guide, random vibration analysis.
4. A. Der Kiureghian, "A response spectrum method for random vibration analysis of
   MDF systems", Earthquake Engineering and Structural Dynamics, 1981.
5. S. O. Rice, "Mathematical analysis of random noise", Bell System Technical
   Journal, 1944–1945.
6. PrePoMax documentation, CalculiX result import.
