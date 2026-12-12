# 08 — Command Line, Resources, and Logging

This document defines how RandoliX is started, how cores and memory are budgeted, how
failures are reported, and how console and run-file logging behave.

Logging is part of the user interface. A clean console and a complete run file are
required deliverables, not debug leftovers.

---

## 1. Invocation

RandoliX is a console application. The minimum invocation supplies a control deck:

```text
RandoliX --input analysis.inp
```

The executable name may differ by packaging. The option names are stable.

The application has two modes:

- **Solve mode:** parse, validate, solve, write results.
- **Validation mode:** parse and validate only, without allocating large solver
  buffers or writing result fields.

A dry-run mode additionally reports the planned stages, estimated memory, and estimated
output size.

---

## 2. Command-line options

### 2.1 Core options

| Option | Required | Values | Default | Meaning |
|---|---|---|---|---|
| `--input <path>` | yes | file path | – | Control deck. |
| `--cores <n>` | no | integer ≥ 1 | logical processor count | Worker threads for .NET and native math. |
| `--max-memory <size>` | no | size with unit | 75% of physical RAM | Hard budget for managed and native memory. |
| `--output <dir>` | no | directory | `results` | Output directory. |
| `--format <list>` | no | `frd,csv,json` | deck setting | Output formats. |
| `--temp <dir>` | no | directory | system temp | Temporary and out-of-core directory. |
| `--overwrite` | no | flag | off | Replace existing outputs. |

### 2.2 Execution options

| Option | Values | Default | Meaning |
|---|---|---|---|
| `--validate` | flag | off | Parse and validate only. |
| `--dry-run` | flag | off | Validate, estimate resources, do not solve. |
| `--log-level <level>` | `trace`, `debug`, `info`, `warn`, `error` | `info` | Console log level. |
| `--file-log-level <level>` | same | `debug` | Run-file log level. |
| `--log-file <path>` | file path | generated | Explicit run-file path. |
| `--no-color` | flag | off | Disable ANSI colour. |
| `--quiet` | flag | off | Console shows warnings and errors only. |
| `--stack-traces` | flag | off | Show stack traces on the console. |
| `--version` | flag | – | Print version and exit. |
| `--help` | flag | – | Print help and exit. |

### 2.3 Core count

`--cores` sets the total worker budget. It does not create more threads than the
operating system and the native math library can use efficiently.

Rules:

- `--cores 1` forces single-threaded execution, including native math.
- The effective count is `min(requested, logical processors)` unless the user
  explicitly overrides an affinity mask.
- The console logs requested and effective counts.
- MKL/OpenMP thread variables are set before the first native math call.
- .NET parallelism and native parallelism are configured together to avoid
  oversubscription.
- Processor groups and NUMA nodes are reported when the count exceeds a single group.

### 2.4 Memory budget

`--max-memory` accepts:

| Suffix | Meaning |
|---|---|
| `B` | bytes |
| `KB` | 1000 bytes |
| `MB` | 10^6 bytes |
| `GB` | 10^9 bytes |
| `KiB` | 1024 bytes |
| `MiB` | 1024² bytes |
| `GiB` | 1024³ bytes |
| `TB`, `TiB` | corresponding large units |

The budget covers:

- managed heap and pooled buffers;
- native solver factors and workspaces;
- modal caches that are resident;
- output buffers;
- a safety reserve.

The default is 75% of physical RAM, leaving headroom for the operating system, the
file cache, and native library overhead. The default is logged.

The solver must:

- estimate memory before large allocations;
- choose block sizes from the budget;
- choose in-core, memory-mapped, or out-of-core strategies;
- fail with exit code 5 before the operating system kills the process;
- report estimated and actual peak memory.

### 2.5 Output directory

The default is `./results`. The directory is created if it does not exist. Existing
files are not overwritten unless `--overwrite` is given or the deck sets
`OVERWRITE=YES`.

The output directory contains:

- result fields (FRD);
- PSD curves (CSV);
- summaries and manifests (JSON);
- the run log, unless `--log-file` points elsewhere.

### 2.6 Validation and dry run

`--validate`:

- parses the complete deck, including includes;
- resolves all names and sets;
- checks file existence and result metadata;
- validates units, PSD tables, coherence, damping, and output requests;
- does not read full modal fields or factorize matrices;
- exits with 0 if valid and 3 if invalid.

`--dry-run`:

- performs all validation;
- reads headers and metadata, not full arrays;
- estimates peak memory, output size, and stage counts;
- reports the planned solver backend and blocking strategy;
- exits without writing result fields.

---

## 3. Exit codes

| Code | Meaning |
|---:|---|
| `0` | Success. |
| `1` | Invalid command line or unsupported option. |
| `2` | Input deck parse error. |
| `3` | Semantic validation failure. |
| `4` | Solver or numerical failure. |
| `5` | Resource budget exceeded or out of memory. |
| `6` | Native library missing or incompatible. |
| `7` | Output I/O failure. |
| `8` | Internal error or unexpected exception. |
| `130` | Cancelled by the user. |

The console prints a single-line error summary for non-zero exits. The run file contains
the full context, including the exception and stack trace when available.

---

## 4. Logging architecture

### 4.1 Provider and abstraction

All application logging uses `Microsoft.Extensions.Logging.ILogger<T>`. Serilog is the
provider configured at the console boundary.

- The solver library receives `ILogger<T>` instances and never configures sinks.
- The console application owns the logging configuration and the lifetime of the
  logger.
- No production code writes to `Console.Out`, `Console.Error`, or a log file directly.
- No production code creates its own `Serilog.Log.Logger` global instance.

This keeps the solver testable and prevents hidden console output.

### 4.2 Sinks

Two sinks are mandatory:

| Sink | Purpose | Level | Format |
|---|---|---|---|
| Console | Human-readable progress and summary | `Information` by default | Compact, coloured, one line per event |
| Run file | Complete diagnostic record | `Debug` by default | Timestamped, structured, stack traces |

The console sink is clean:

- stage messages are short;
- warnings and errors are visually distinct;
- progress is a single updating line;
- no stack traces unless `--stack-traces` is set;
- no debug noise;
- no duplicate messages from library and host.

The run-file sink is complete:

- every console event is also written;
- debug and trace detail is included;
- exceptions include stack traces;
- configuration, input hashes, and resource decisions are recorded;
- timings and memory are recorded;
- the file is flushed on exit.

### 4.3 Run file

Default path:

```text
<output>/logs/run-<timestamp>-<runid>.log
```

If `--log-file` is given, that path is used. The file is opened in append mode only when
the user explicitly requests it; the default is create-new.

The run file starts with a header:

- software version and build identifier;
- run identifier;
- start time in UTC and local time;
- operating system and architecture;
- .NET runtime version;
- requested and effective core count;
- memory budget and physical memory;
- input deck path and SHA-256 hash;
- output directory;
- native backend and library versions;
- effective log levels.

The run file ends with a footer:

- end time and elapsed time;
- exit code and status;
- peak managed and native memory;
- number of modes, covariance pairs, output nodes, and curves;
- warnings and errors count;
- list of written files with sizes and hashes.

### 4.4 Structured properties

Use structured properties rather than string concatenation. Recommended property names:

| Property | Meaning |
|---|---|
| `RunId` | Short unique run identifier. |
| `Stage` | Pipeline stage. |
| `Mode` | Mode index or mode count. |
| `Block` | Block index. |
| `NodeCount` | Number of nodes in the current block or model. |
| `ElementCount` | Number of elements. |
| `CurveCount` | Number of requested PSD curves. |
| `ElapsedMs` | Elapsed time for the event. |
| `PeakMemoryBytes` | Peak memory. |
| `SolverBackend` | `PARDISO`, `DSS`, `MUMPS`, or managed. |
| `EffectiveMassX`, `EffectiveMassY`, `EffectiveMassZ` | Effective mass fractions. |
| `CapturedVariance` | PSDCOM captured variance. |
| `WarningCode` | Stable warning identifier. |
| `ErrorCode` | Stable error identifier. |

Stable codes make it possible to test log content without matching prose.

### 4.5 Log levels

| Level | Use |
|---|---|
| `Trace` | Per-block or per-pair detail; never on the console by default. |
| `Debug` | Configuration decisions, solver parameters, cache strategy. |
| `Information` | Stage start/end, counts, summary. |
| `Warning` | Recoverable condition that affects accuracy or performance. |
| `Error` | A stage failed; the run will not produce a complete result. |
| `Critical` | The process cannot continue. |

The default console level is `Information`; the default file level is `Debug`.

### 4.6 Progress

Progress is reported at stage level and, for long stages, at block level.

- The console progress line is updated at most four times per second.
- The line contains stage, percentage, current/total counts, elapsed time, and estimated
  remaining time when available.
- When the console is redirected or `--no-color` is used, progress is emitted as
  periodic normal lines, not carriage-return animation.
- The run file records progress at a lower frequency, for example every 5% or every
  30 seconds, to avoid enormous logs.
- Per-node or per-element logging is forbidden in normal operation.

### 4.7 Parallel logging

Serilog sinks are thread-safe, but logging is not free. In parallel regions:

- do not log per item;
- aggregate counts and log once per block;
- use pre-sized message templates;
- avoid logging inside the innermost loop;
- pass a `CancellationToken` and check it at block boundaries.

### 4.8 Exceptions and flush

- Wrap the top-level run in a try/finally.
- On normal completion, log the summary and flush.
- On cancellation, log the cancellation, write a partial-run marker, and flush.
- On unhandled exception, log the exception at `Critical`, flush, and return exit code
  8.
- Do not call `Environment.Exit` before the logger is flushed.
- A crash handler must not allocate large objects or perform solver work.

---

## 5. Console output

### 5.1 Normal run

The console shows:

1. A short banner: version, run identifier, input deck.
2. Effective configuration: cores, memory budget, output directory, native backend.
3. Stage lines: parse, validate, read model, read modal, covariance, PSDCOM, residual,
   fields, curves, write.
4. Warnings, if any.
5. A final summary: elapsed time, peak memory, modes, retained pairs, captured variance,
   effective mass, output files.
6. Exit status.

Example shape (not a deck):

```text
RandoliX 0.1.0  run 20261213-142501-a1b2c3
Input: analysis.inp
Cores: 32 requested / 32 effective   Memory budget: 128 GiB
[1/9] Parse deck                 ok   0.02 s
[2/9] Validate                  ok   0.11 s
...
Done: 9.4 s, peak 18.2 GiB, 287/300 modes, 91.3% pairs, 99.87% variance
```

The actual message text may change; the information content is normative.

### 5.2 Validation-only run

The console prints a compact validation report:

- number of keywords and data lines;
- number of nodes, elements, sets, modes;
- PSD names and bands;
- excitation and correlation summary;
- requested outputs and curve count;
- errors and warnings.

### 5.3 Errors

A fatal error is one line on the console:

```text
error RX-0203: analysis.inp:148: unknown element set "WING_TOP"
```

The run file contains the full context, the include stack, and the suggested action.
The console does not print a stack trace unless `--stack-traces` is set.

---

## 6. Warning and error codes

Stable codes are part of the user interface.

| Prefix | Area |
|---|---|
| `RX-01xx` | Command line and process. |
| `RX-02xx` | Deck parsing and validation. |
| `RX-03xx` | Model and set resolution. |
| `RX-04xx` | CalculiX result reading. |
| `RX-05xx` | Modal and RESVEC. |
| `RX-06xx` | PSD, covariance, PSDCOM. |
| `RX-07xx` | Stress and displacement results. |
| `RX-08xx` | Output writing. |
| `RX-09xx` | Native libraries and numerics. |

Examples:

| Code | Meaning |
|---|---|
| `RX-0203` | Unknown set reference. |
| `RX-0211` | Non-monotonic PSD frequency. |
| `RX-0220` | Coherence matrix not positive semidefinite. |
| `RX-0401` | Modal stress data missing. |
| `RX-0502` | Effective mass below warning threshold. |
| `RX-0604` | PSDCOM captured variance below warning threshold. |
| `RX-0901` | Native solver library not found. |

The exact code list is maintained with the parser and writer tests. Codes are never
reused for a different meaning.

---

## 7. Cancellation

- `Ctrl+C` requests cooperative cancellation.
- A second `Ctrl+C` forces termination after the logger has attempted a flush.
- The solver checks cancellation at stage and block boundaries.
- Long native calls that cannot be interrupted are allowed to finish, but no new blocks
  are started.
- On cancellation, the output is marked partial and the manifest status is
  `cancelled`.
- Exit code is `130`.

---

## 8. Deployment

### 8.1 Windows

- Supported architectures: x64; ARM64 only if all required native libraries are
  available.
- The native math libraries are resolved from the application directory or a
  configured path.
- The run log records the resolved native library paths and versions.
- Long paths are supported through the .NET APIs; the output directory should still be
  kept reasonably short.

### 8.2 Linux

- Supported architectures: x64; ARM64 only with a compatible native math build.
- Native libraries are resolved through the standard loader path, `LD_LIBRARY_PATH`, or
  an explicit configuration.
- The run log records `LD_LIBRARY_PATH` only as a redacted summary, not as a full
  environment dump.
- File permissions and case sensitivity are respected.

### 8.3 Native math libraries

- Intel oneMKL is the primary backend for PARDISO and dense BLAS/LAPACK.
- MKL.NET may be used for packaging and managed bindings.
- MUMPS is an optional out-of-core backend.
- A managed fallback is used for small matrices and tests.
- The solver selects a backend from the request and the budget.
- If the requested backend is unavailable, the run fails with code 6 and a message that
  names the library and the platform.
- Thread counts for MKL/OpenMP are set before the first native call.

### 8.4 Environment variables

| Variable | Effect |
|---|---|
| `RANDOLIX_LOG_LEVEL` | Default console log level. |
| `RANDOLIX_FILE_LOG_LEVEL` | Default run-file log level. |
| `RANDOLIX_TEMP` | Default temporary directory. |
| `MKL_NUM_THREADS` | Native math threads; overridden by `--cores`. |
| `OMP_NUM_THREADS` | OpenMP threads; overridden by `--cores`. |

Command-line options take precedence over environment variables. The effective values
are logged.

---

## 9. Testing the CLI and logging

Required tests:

1. `--help` and `--version` exit 0 and print a stable summary.
2. Missing `--input` exits 1.
3. An unknown option exits 1.
4. A parse error exits 2 and reports file and line.
5. A semantic validation error exits 3 and reports a stable code.
6. A budget failure exits 5 before allocating beyond the budget.
7. A missing native library exits 6 with a platform-specific message.
8. A write failure exits 7.
9. `Ctrl+C` produces exit 130 and a partial manifest.
10. The run file exists, contains the header and footer, and is flushed after an
    exception.
11. The console contains no debug or trace messages at the default level.
12. The console contains no stack trace at the default level.
13. `--quiet` suppresses informational messages but not warnings and errors.
14. Progress animation is disabled when output is redirected.
15. No solver-library type writes to the console; this is enforced by a test that
    redirects the console and captures output.
16. Stable warning and error codes appear in both console and run file.

---

## 10. References

1. Serilog documentation, sinks, enrichers, and structured logging.
2. `Microsoft.Extensions.Logging` documentation, `ILogger<T>` and providers.
3. Intel oneMKL Developer Reference, threading and PARDISO.
4. MUMPS User's Guide, out-of-core and thread settings.
5. .NET runtime documentation, `NativeLibrary`, `CancellationToken`, and process exit.
