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
- **Results are statistically meaningful.** Components are reported as standard
  deviations (1σ), and von Mises is computed from the full stress covariance, not from
  RMS components.
- **The user decides what is written.** Stress and displacement outputs are explicit
  requests, not unconditional dumps.
- **The solver scales by budget, not by a hard-coded model size.** Core count and RAM
  budget drive blocking, caching, and out-of-core behaviour.

---

## 2. Scope

### 2.1 In scope

- Reading CalculiX modal results (`.frd`, `.dat`, `.eig`, and optional matrix storage
  files such as `.sti`, `.mas`, `.dof`).
- Reading the subset of a CalculiX model deck needed to identify nodes, elements,
  sets, materials, sections, orientations, boundary conditions, and equations.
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
- Clean console logging and a detailed run file through Serilog behind
  `ILogger<T>`.
- Windows and Linux.

### 2.2 Out of scope

- Running `ccx` or any other CalculiX executable.
- A general-purpose finite-element preprocessor.
- A new eigenvalue solver for the structural model.
- Element-level stress recovery inside RandoliX. The stress basis comes from
  CalculiX modal stress output. This is the agreed **Path A** and is the only stress
  path in scope.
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

The production code is split into a console application and a solver library:

- The **console application** owns argument parsing, configuration, logging setup,
  progress presentation, cancellation, exit codes, and process-level concerns.
- The **solver library** owns parsing, validation, CalculiX adapters, modal
  mathematics, spectral mathematics, result generation, and writers.
- The console depends on the solver library. The solver library never depends on the
  console and never writes to the console directly.

Tests mirror the two production projects. Shared test fixtures must not become a
back door that lets production code depend on test code.

---

## 4. Documentation rules

- All documentation and `AGENTS.md` are written in **English**.
- `doc/` is the normative source for formulas, symbols, units, sign conventions,
  file formats, and user-visible behaviour.
- Every formula that affects a result must have:
  - the formula,
  - a symbol table,
  - the unit of the result,
  - the assumptions under which it is valid,
  - at least one validation idea.
- Every matrix or tensor example must state its dimensions and the meaning of the
  rows and columns.
- Do not add example input decks until the corresponding feature exists and is
  covered by a test. Documentation may describe keyword grammar and parameter
  semantics, but must not pretend that an unimplemented deck is runnable.
- Do not add namespace names, class names, or project-internal implementation detail
  to the documentation until that code exists. Describe responsibilities and data
  flow instead.
- When a formula, keyword, unit, default, output field, or exit code changes, update
  the relevant document in the same change.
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
- Use `InvariantCulture` for all parsing, formatting, and logging of numeric values
  that cross a process or file boundary.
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

- Internal computation uses **SI** unless a conversion boundary is explicitly
  documented.
- Internal floating-point type is `double` unless a documented memory trade-off
  explicitly allows `float` for cached modal data.
- Frequencies are stored in **Hz** at user boundaries and converted to angular
  frequency with `ω = 2πf` inside the mathematics.
- Gravity constant: `g = 9.80665 m/s²`.
- PSD input is one-sided and defined for `f ≥ 0`.
- Input acceleration PSD is expressed in **g²/Hz**. Physical acceleration PSD is
  obtained by multiplying by `g²`.
- If the model uses millimetres, the corresponding acceleration conversion is
  `(9806.65 mm/s²)²`, not `9.80665²`.
- Displacements, stresses, and accelerations are zero-mean stationary Gaussian
  processes unless a document explicitly states otherwise.
- Reported fields are **1σ** values unless labelled otherwise.
- von Mises RMS is the square root of the expected value of the squared von Mises
  stress. It is not `vonMises(σ_rms)`.
- Stress and strain vectors use the order
  `[xx, yy, zz, xy, yz, zx]`, with engineering shear strains
  `γxy, γyz, γzx`.
- Sign conventions for base excitation, residual vectors, and stress are defined in
  `doc/02_modal_analysis_and_resvec.md` and `doc/03_random_vibration_psd.md`.
- Never compare floating-point results with exact equality in tests. Use documented
  absolute and relative tolerances.

---

## 7. Performance rules

- No hard-coded assumption about model size. The same code path must work for a
  small verification model and for a very large production model.
- The run must respect the user's core count and RAM budget.
- Do not allocate in hot loops. Prefer `Span<T>`, `ArrayPool<T>`, pooled buffers,
  and structured block processing.
- Use dense BLAS for small dense matrices and sparse direct solvers for the
  structural stiffness system.
- Keep the modal covariance matrix small and dense; it is typically only a few
  hundred by a few hundred.
- Stream modal and stress data in blocks. Never require all mode shapes and all modal
  stresses to be resident at once.
- Distinguish in-core, memory-mapped, and out-of-core strategies explicitly. A
  strategy change must be logged with the reason and the estimated memory.
- Avoid oversubscription. MKL/OpenMP threads and .NET parallelism are configured
  together from one budget.
- Deterministic reductions are required for reproducible results. If a parallel
  reduction is non-deterministic, document it and provide a deterministic mode.
- Performance changes require a benchmark or a measured before/after comparison.
- Do not optimize by weakening validation, changing formulas silently, or skipping
  requested outputs.

---

## 8. Logging rules

Logging is a product feature, not an afterthought.

- All application logging goes through `Microsoft.Extensions.Logging.ILogger<T>`.
  Serilog is the provider configured at the console boundary.
- Solver and library code must not call `Console.WriteLine`, `Console.Error`, or
  write directly to log files.
- Two sinks are mandatory:
  - **Console:** clean, human-readable, information level by default. One line per
    event. Progress is a single updating line and must be throttled. No stack traces
    unless the user asks for diagnostic detail.
  - **Run file:** detailed, structured, one file per run. Includes timestamps, log
    level, category, run identifier, stage, elapsed time, memory, warnings, errors,
    and stack traces.
- The run file must be flushed on normal exit, cancellation, and unhandled
  exceptions. A crash must not leave an empty or unreadable log.
- Use structured properties, not string concatenation. Useful properties include run
  identifier, stage, mode index, block index, node count, element count, elapsed
  milliseconds, peak memory, and solver backend.
- Do not log per node or per element in normal operation. Log block-level progress
  and aggregate statistics.
- Log the effective configuration at startup, including core count, RAM budget,
  input and output paths, selected output components, PSDCOM settings, RESVEC
  settings, and native backend.
- Log unit conversions and assumptions that affect results.
- Log warnings for:
  - low effective modal mass,
  - aggressive PSDCOM truncation,
  - missing residual stress data,
  - ignored or unsupported model keywords,
  - non-positive PSD values,
  - coherence matrices that are not positive semidefinite,
  - requested outputs that cannot be produced.
- Errors must include file, line, and a suggested corrective action where possible.
- Never log secrets, licence keys, or full environment dumps.
- The console must remain usable when output is redirected. Progress animation is
  disabled when the console is not interactive.

---

## 9. Input and validation rules

- The input is a **separate PSD control deck**. It references a CalculiX model and
  CalculiX result files; it is not a replacement for the CalculiX model deck.
- Keywords are case-insensitive. Parameter names are case-insensitive. Set and file
  names preserve case.
- Unknown keywords that can affect geometry, materials, boundary conditions, or
  results are errors, not warnings.
- Unknown keywords in explicitly ignored sections may be warnings only if the
  documentation says so.
- Comments, blank lines, and continuation rules are defined in
  `doc/07_input_deck_reference.md`.
- Include files are resolved relative to the including file, with cycle detection.
- Every diagnostic must identify the file and line.
- Validate units, frequency grids, PSD values, damping, set references, mode counts,
  and output requests before allocating large buffers.
- Reject physically invalid input: negative PSD, non-monotonic frequency, zero or
  negative damping where required, empty sets, missing modal data, and incompatible
  mode counts.
- A validation-only mode must parse and check the complete deck without running the
  solver.
- A dry-run mode must report planned stages, estimated memory, and estimated output
  size.

---

## 10. Output rules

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
- Partial results must be marked as partial. A cancelled run must not look complete.

---

## 11. Testing and coverage

- Test framework: xUnit.
- Every formula in `doc/` must have at least one test that exercises it directly or
  through a small analytical case.
- Required test classes:
  - unit tests for parsing, units, interpolation, integration, covariance, mode
    combination, stress covariance, von Mises, and writers;
  - analytical tests for single-degree-of-freedom and two-degree-of-freedom systems;
  - golden-file tests for small CalculiX result sets;
  - integration tests from control deck to written output;
  - native-backend tests that are skipped cleanly when the native library is absent;
  - end-to-end console tests for arguments, logging, exit codes, and cancellation.
- Coverage targets:
  - solver library: at least 90% line and branch coverage;
  - console application: at least 80%;
  - native interop glue may be excluded from coverage, but the logic around it must
    be tested.
- CI must fail when coverage falls below the target.
- Do not use flaky timing assertions. Test behaviour, not wall-clock duration.
- Performance tests are separate from the normal unit-test run.

---

## 12. Error handling and exit codes

- Fail fast on invalid input. Do not continue with guessed defaults for
  result-affecting parameters.
- Distinguish user errors, solver errors, resource errors, and environment errors.
- Every process exit uses a documented code. See
  `doc/08_cli_and_logging.md`.
- Do not swallow exceptions. If an exception is expected and recoverable, log it with
  context and return a typed failure.
- Native-library load failures must name the missing library, the platform, and the
  installation or configuration action.
- Out-of-memory and budget-exceeded conditions must be detected before the process is
  killed by the operating system where possible.
- Cancellation must be cooperative and must produce a partial-run marker.

---

## 13. Git and review

- Keep changes focused. Do not mix refactoring, formatting, and behaviour changes in
  one commit unless they are inseparable.
- Commit messages are imperative and specific.
- A change that alters a formula, unit, keyword, output field, or exit code must
  include the documentation update and the test update.
- A change that alters performance-sensitive code must include a benchmark note.
- Reviewers should reject changes that add undocumented behaviour, silent fallbacks,
  or console writes from library code.

---

## 14. Definition of done

A change is done only when all of the following are true:

- The solution builds on Windows and Linux without warnings.
- All tests pass.
- Coverage targets are met.
- New or changed formulas are documented in `doc/` with symbols and units.
- New or changed input keywords are documented and validated.
- New or changed output fields are documented and covered by a writer test.
- Logging is present at the right level, with no direct console writes from library
  code.
- Resource behaviour is documented: memory, blocking, and fallback strategy.
- The run manifest and user-facing summary are correct.
- If the change is performance-relevant, a benchmark or measurement is included.
- No example deck is added for an unimplemented feature.

---

## 15. Do-not list

Do not:

- call CalculiX or any other external FE solver;
- implement element stress recovery inside RandoliX;
- add a second, undocumented stress path;
- compute von Mises from RMS components;
- apply the material matrix to the 1σ displacement field;
- store all mode shapes and all modal stresses in memory by default;
- hard-code a node count, mode count, frequency count, or block size;
- write to the console from solver code;
- add a full example deck before the feature exists;
- add namespace or class names to `doc/` before the code exists;
- add a dependency without a licence and platform review;
- hide a failed validation behind a warning;
- change a formula without changing its documentation and test.

---

## 16. Glossary

| Term | Meaning |
|---|---|
| 1σ | One standard deviation of a zero-mean response quantity. |
| CQC | Complete quadratic combination of modal responses. |
| CSR | Compressed sparse row storage. |
| DOF | Degree of freedom. |
| Effective modal mass | Squared modal participation factor for a rigid-body influence vector. |
| FRD | CalculiX result file format, also readable by PrePoMax and CGX. |
| Mode shape | Mass-normalized eigenvector of the undamped structure. |
| PSD | Power spectral density. |
| PSDCOM | PSD mode combination with significance-based truncation. |
| RESVEC | Residual vector static correction for truncated modes. |
| RMS | Root mean square; for a zero-mean process, equal to the standard deviation. |
| SPC | Single-point constraint. |
| SRSS | Square root of the sum of squares. |
| Transfer function | Frequency-dependent ratio of a response to an excitation. |
