# AGENTS.md

This file is the binding working agreement for everyone who changes RandoliX: human
contributors, coding agents, reviewers, and release engineers. It is intentionally
short enough to read before a change and precise enough to settle routine questions.

The normative technical reference is the documentation in `doc/`. When this file and
`doc/` disagree, `doc/` wins for mathematics, file formats, and numerical conventions;
this file wins for process, structure, and quality rules. Fix the disagreement in the
same change.

---

## 1. Mission

RandoliX is a modal random-vibration and power-spectral-density (PSD) solver for
structures whose modal solution has already been computed by CalculiX.

It reads CalculiX results, builds the modal covariance implied by one or more PSD
excitations, combines the modes, and writes statistically consistent RMS fields and
PSD response curves.

The central promise is:

- **CalculiX is read-only.** RandoliX never launches, modifies, or configures CalculiX.
- **The modal work is reused.** The expensive finite-element eigen solution is not
  repeated.
- **Results are statistically meaningful.** Component fields are reported as standard
  deviations (1σ). The von Mises result is reported as an RMS value computed from the
  full stress covariance, not as `vonMises(σ_rms)`.
- **The user decides what is written.** Stress and displacement outputs are explicit
  requests, not unconditional dumps.

---

## 2. Scope

### 2.1 In scope

- Reading CalculiX modal results (`.frd`, `.dat`, `.eig`, and optional matrix storage
  files such as `.sti`, `.mas`, `.dof`).
- Reading the subset of a CalculiX model deck needed to identify nodes, elements,
  sets, orientations, boundary conditions, and equations.
- Building modal participation factors, effective modal masses, and residual vectors.
- Single-input and multi-input stationary random vibration in `g²/Hz`, with optional
  cross-spectra, coherence, and phase.
- PSD mode combination in the style of Ansys `PSDCOM`, including `SIGNIF`, `COMODE`,
  and `ForceType`, with a transparent cut/truncation report.
- 1σ displacement and stress fields for user-selected components and user-selected
  node or element sets.
- PSD response curves in `g²/Hz` at nodes selected through element sets.
- FRD output for PrePoMax, CSV/JSON output for curves and summaries, and a documented
  path to VTU for ParaView.
- Windows and Linux.

### 2.2 Out of scope

- Running `ccx` or any other CalculiX executable.
- A general-purpose finite-element preprocessor.
- A new eigenvalue solver for the structural model.
- Element-level stress recovery inside RandoliX. The stress basis comes from
  CalculiX modal stress output. This is the agreed **Path A** and is the only stress
  path in scope.
- Multi-support excitation with independent support groups. All inputs are directions
  at one common base.
- Model updating, optimization, fatigue, crack growth, or nonlinear random vibration.
- Proprietary solvers or libraries whose licence prevents redistribution.

If a requested change needs an out-of-scope capability, stop and write a short design
note in `doc/` before writing code.

---

## 3. Repository map

```text
AGENTS.md                 This file.
README.md                 Project entry point.
doc/                      Normative technical documentation (English).
src/                      Production projects.
test/                     Unit, integration, golden-file, and end-to-end tests.
```

The solution contains a console application in `src/RandoliX.Console` and a solver
library in `src/RandoliX.Core`. The solver library must not depend on the console.
Tests mirror the two production projects. Shared test fixtures must not become a back
door that lets production code depend on test code.

---

## 4. Documentation rules

- All documentation and `AGENTS.md` are written in **English**.
- `doc/` is the normative source for formulas, symbols, units, sign conventions,
  file formats, and user-visible behaviour.
- Every formula that affects a result must have:
  - the formula,
  - a symbol table with the meaning and the unit of every symbol,
  - the unit of the result,
  - the assumptions under which it is valid.
- Every matrix, vector, and tensor example must state its dimensions and the meaning
  of the rows and columns.
- Do not add example input decks until the corresponding feature exists and is
  covered by a test. Documentation may describe keyword grammar and parameter
  semantics, but must not pretend that an unimplemented deck is runnable. Keyword,
  parameter, column, and component names are normative only once the feature exists
  and is covered by a test.
- Do not add namespace names, class names, or project-internal implementation detail
  to the documentation until that code exists. Describe responsibilities and data
  flow instead.
- When a formula, keyword, unit, default, or output field changes, update the relevant
  document in the same change.
- Prefer precise, testable statements over marketing language.
- Keep line lengths readable. Use tables for parameters and symbols. Use LaTeX for
  mathematics.
- Mathematics targets GitHub's MathJax renderer. Follow the markup rules in
  `doc/README.md`: no `\,`, `\;`, `\!`, `\{`, `\}` or `\\[dim]`, no `|` inside a table
  cell, no `$$` block line that contains only `=` or `-`, no `\operatorname` (use
  `\mathrm`), and no `^*` (use `^{\ast}`).
- Write symbols and formulas in running text as inline math, not as code spans. Code
  spans are reserved for keywords, options, environment variables, JSON keys, file
  names, and unit strings.

---

## 5. C# and .NET conventions

- Target framework: **.NET 10**.
- Nullable reference types are enabled. New code must be null-safe.
- Use file-scoped namespaces in production code once namespaces exist.
- Treat warnings as errors in CI.
- Use `InvariantCulture` for all parsing and formatting of numeric values that cross a
  process or file boundary.
- Use `CancellationToken` for all long-running public operations.
- Do not use `async void`. Use `async Task` and await or observe every task.
- Do not block on async work with `.Result` or `.Wait()`.
- Prefer immutable configuration objects and explicit result objects.
- Validate inputs at the boundary. Do not let invalid units, negative frequencies,
  or malformed sets propagate into the solver.
- Public APIs must document units in parameter names, XML documentation, or both.
- Avoid hidden global state. A solver run must be reproducible from its inputs and
  configuration.
- Do not add a dependency without a clear licence, platform, and maintenance
  rationale. Native dependencies must have a managed fallback or a precise,
  actionable failure message.

---

## 6. Numerical conventions

- Internal computation uses one **consistent model unit system**, declared by the input
  deck and expressed with the generic symbols `[L]`, `[M]`, `[T]`. The solver does not
  convert to SI; results are written in the declared system.
- Internal floating-point type is `double` unless a documented memory trade-off
  explicitly allows `float` for cached modal data.
- Frequencies are stored in `[f]` at user boundaries and converted to angular
  frequency with `ω = 2πf` inside the mathematics.
- Gravity is the only physical constant. Standard gravity `g` is expressed in the model
  length and time units: `9.80665` for `(m, s)`, `9806.65` for `(mm, s)`, `386.0886`
  for `(in, s)`.
- PSD input is one-sided and defined for `f ≥ 0`.
- Input acceleration PSD is expressed in **g²/Hz**. Physical acceleration PSD is
  obtained by multiplying by `g²`, with `g` in model units.
- A model in millimetres therefore uses `(9806.65 mm/s²)²`, not `9.80665²`; the factor
  follows from the model length unit, not from a fixed SI constant.
- Displacements, stresses, and accelerations are zero-mean stationary Gaussian
  processes unless a document explicitly states otherwise.
- Component fields are reported as **1σ** values. Derived non-negative quantities
  (von Mises, displacement magnitude) are reported as **RMS** values and labelled as
  such.
- von Mises RMS is the square root of the expected value of the squared von Mises
  stress. It is not `vonMises(σ_rms)`.
- Stress and strain vectors use the order
  `[xx, yy, zz, xy, yz, zx]`, with engineering shear strains
  `γxy, γyz, γzx`.
- Sign conventions for base excitation, residual vectors, and stress are defined in
  `doc/01_modal_basis_and_resvec.md` and `doc/05_units_and_conventions.md`.
- Never compare floating-point results with exact equality in tests. Use documented
  absolute and relative tolerances.

---

## 7. Input and validation rules

- The input is a **separate PSD control deck**. It references a CalculiX model and
  CalculiX result files; it is not a replacement for the CalculiX model deck.
- Keywords are case-insensitive. Parameter names are case-insensitive. Set and file
  names preserve case.
- Unknown keywords that can affect geometry, materials, boundary conditions, or
  results are errors, not warnings.
- Unknown keywords in explicitly ignored sections may be warnings only if the
  documentation says so.
- Comments, blank lines, and continuation rules are defined in
  `doc/06_calculix_interface_and_control_deck.md`.
- Include files are resolved relative to the including file, with cycle detection.
- Every diagnostic must identify the file and line.
- Validate units, frequency grids, PSD values, damping, set references, mode counts,
  and output requests before allocating large buffers.
- Reject physically invalid input: negative PSD, non-monotonic frequency, zero or
  negative damping where required, empty sets, missing modal data, and incompatible
  mode counts.

---

## 8. Output rules

- Stress output is **user-selectable**. The user chooses components, derived
  quantities, and scope.
- Displacement output is **user-selectable**. The user chooses components, magnitude,
  and scope.
- PSD response curves are requested on **element sets**. The solver resolves the set
  to its unique nodes and writes one curve per selected node and component.
- Never write a field that was not requested.
- Never silently substitute a different component, set, or unit.
- FRD output is the primary field format for PrePoMax. Every written field must have
  a clear step label, component label, and unit metadata.
- CSV and JSON outputs must be self-describing enough to be used without reading the
  source code: run identifier, input file, units, component names, node identifiers,
  element set, frequency grid, and software version.
- Use atomic file replacement: write to a temporary file, flush, validate, then
  rename.
- A run manifest must record input hashes, configuration, output files, and
  completion status.
- Partial results must be marked as partial.

---

## 9. Testing and coverage

- Test framework: xUnit.
- Every formula in `doc/` must have at least one test that exercises it directly or
  through a small analytical case.
- Required test classes:
  - unit tests for parsing, units, interpolation, integration, covariance, mode
    combination, stress covariance, von Mises, and writers;
  - analytical tests for single-degree-of-freedom and two-degree-of-freedom systems;
  - golden-file tests for small CalculiX result sets;
  - integration tests from control deck to written output;
  - native-backend tests that are skipped cleanly when the native library is absent.
- Coverage targets:
  - solver library: at least 90% line and branch coverage;
  - console application: at least 80%;
  - native interop glue may be excluded from coverage, but the logic around it must
    be tested.
- CI must fail when coverage falls below the target.
- Do not use flaky timing assertions. Test behaviour, not wall-clock duration.

---

## 10. Error handling

- Fail fast on invalid input. Do not continue with guessed defaults for
  result-affecting parameters.
- Distinguish user errors, solver errors, resource errors, and environment errors.
- Do not swallow exceptions. If an exception is expected and recoverable, report it
  with context and return a typed failure.
- Native-library load failures must name the missing library, the platform, and the
  installation or configuration action.

---

## 11. Git and review

- Keep changes focused. Do not mix refactoring, formatting, and behaviour changes in
  one commit unless they are inseparable.
- Commit messages are imperative and specific.
- A change that alters a formula, unit, keyword, or output field must include the
  documentation update and the test update.
- Reviewers should reject changes that add undocumented behaviour or silent
  fallbacks.

---

## 12. Definition of done

A change is done only when all of the following are true:

- The solution builds on Windows and Linux without warnings.
- All tests pass.
- Coverage targets are met.
- New or changed formulas are documented in `doc/` with symbols and units.
- New or changed input keywords are documented and validated.
- New or changed output fields are documented and covered by a writer test.
- No example deck is added for an unimplemented feature.

---

## 13. Do-not list

Do not:

- call CalculiX or any other external FE solver;
- implement element stress recovery inside RandoliX;
- add a second, undocumented stress path;
- compute von Mises from RMS components;
- apply the material matrix to the 1σ displacement field;
- add a full example deck before the feature exists;
- add namespace or class names to `doc/` before the code exists;
- add a dependency without a licence and platform review;
- hide a failed validation behind a warning;
- change a formula without changing its documentation and test.

---

## 14. Glossary

| Term | Meaning |
|---|---|
| 1σ | One standard deviation of a zero-mean Gaussian response component. |
| CQC | Complete quadratic combination of modal responses. |
| DOF | Degree of freedom. |
| Effective modal mass | Squared modal participation factor for a rigid-body influence vector. |
| FRD | CalculiX result file format, also readable by PrePoMax and CGX. |
| Mode shape | Mass-normalized eigenvector of the undamped structure. |
| PSD | Power spectral density. |
| PSDCOM | PSD mode combination with significance-based truncation. |
| RESVEC | Residual vector static correction for truncated modes. |
| RMS | Root mean square. For a zero-mean Gaussian component it equals the standard deviation; for a non-negative derived quantity such as von Mises it does not. |
| SPC | Single-point constraint. |
| SRSS | Square root of the sum of squares. |
| Transfer function | Frequency-dependent ratio of a response to an excitation. |
