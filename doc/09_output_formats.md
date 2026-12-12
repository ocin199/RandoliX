# 09 — Output Formats

This document defines the files RandoliX writes, their content, their naming, and the
rules that keep them usable in PrePoMax, spreadsheets, and downstream automation.

The primary field format is FRD. The primary curve format is CSV. The primary summary
format is JSON. A manifest records what was written and whether the run completed.

---

## 1. Output directory layout

A successful run writes a self-contained result set:

```text
results/
  logs/
    run-<timestamp>-<runid>.log
  <prefix>.frd
  <prefix>-curves.csv
  <prefix>-summary.json
  <prefix>-manifest.json
```

`<prefix>` defaults to the run name from the control deck or the output prefix
parameter. It is sanitized to a portable file name:

- ASCII letters, digits, `-`, `_`, and `.` are allowed;
- path separators and reserved Windows names are rejected or replaced;
- the prefix must not be empty after sanitization;
- the prefix must be unique within the output directory unless `--overwrite` is set.

Optional files may be added later, for example VTU fields or compressed curve archives.
They must be listed in the manifest.

---

## 2. FRD field output

### 2.1 Purpose

FRD is the field format read by PrePoMax and CGX. It carries the 1σ displacement and
stress fields for all requested nodes.

The FRD writer must preserve:

- original CalculiX node identifiers;
- original CalculiX element identifiers;
- element types and connectivity;
- result component names and order;
- the distinction between displacement and stress blocks;
- the step label.

Renumbering is forbidden. PrePoMax users compare results by node and element identity.

### 2.2 Node block

The node block contains every node that is referenced by the written results, in
ascending identifier order. Each node has:

- node identifier;
- global `x`, `y`, `z` coordinates in the model length unit.

Coordinates are written with enough precision to reconstruct the original geometry.
The default is 16 significant digits.

### 2.3 Element block

The element block contains every element needed to display the results. It preserves:

- element identifier;
- CalculiX element type code;
- node connectivity in the original order;
- any material or section identifier required by the format.

If the output scope is a subset of the model, the element block may be reduced to the
elements touching the written nodes. The reduction must be documented in the manifest,
because it changes the visual mesh in PrePoMax.

### 2.4 Result blocks

The writer emits, when requested:

| Block | Component labels | Meaning |
|---|---|---|
| `DISP` | `D1`, `D2`, `D3` | 1σ displacement components in global coordinates. |
| `STRESS` | `SXX`, `SYY`, `SZZ`, `SXY`, `SYZ`, `SZX` | 1σ stress components in global coordinates. |
| `MISES` | `MISES` | Statistically consistent 1σ von Mises stress. |
| optional | `UMAG` | RMS displacement magnitude. |

The human-readable label for the step is `RANDOM VIBRATION - 1 SIGMA`. The exact FRD
step metadata must make clear that the values are standard deviations, not static or
modal amplitudes.

### 2.5 Units

FRD does not enforce a unit system. The writer must therefore:

- state the model unit system in the FRD header if the format allows;
- state the unit of every field in the JSON summary and manifest;
- never mix units within one file;
- write displacements in the model length unit and stresses in the model stress unit.

For a millimetre-tonne-second model, displacement is in mm and stress is in MPa. For an
SI model, displacement is in m and stress is in Pa.

### 2.6 Large-model streaming

The writer never holds the whole field in memory. It:

1. writes the node and element blocks;
2. writes each result block in node blocks;
3. flushes and validates the block;
4. continues with the next block.

The block size is derived from the RAM budget. The writer reports the number of nodes
and blocks written.

### 2.7 Atomic output

The FRD file is written to a temporary file in the output directory, flushed, and
renamed to the final name only after the run completes successfully. A failed or
cancelled run must not leave a file that looks complete.

If `ATOMIC=NO` is requested, the file is written directly and the manifest records that
the output is non-atomic.

---

## 3. CSV PSD curves

### 3.1 Default layout

The default is a long-format CSV with one row per frequency, node, and component.

Columns, in order:

| Column | Type | Meaning |
|---|---|---|
| `run_id` | text | Run identifier. |
| `elset` | text | Element set that defined the curve group. |
| `node_id` | integer | Node identifier. |
| `component` | text | `AX`, `AY`, `AZ`, `UX`, ..., `SXX`, ... |
| `frequency_hz` | real | Frequency in Hz. |
| `psd` | real | One-sided response PSD. |
| `psd_unit` | text | Unit of `psd`. |
| `cumulative_rms` | real | Cumulative RMS from zero to this frequency. |
| `rms_unit` | text | Unit of `cumulative_rms`. |

Additional columns may be added at the end. Consumers must ignore unknown trailing
columns.

### 3.2 Wide layout

A wide layout may be requested for a small number of nodes. Each component gets one
column per node:

```text
frequency_hz, node_1001_AX, node_1001_AY, ...
```

The wide layout is convenient for plotting but scales poorly with many nodes. The
default remains long format.

### 3.3 Header metadata

The CSV starts with comment lines beginning with `#`, containing:

- run identifier;
- input deck;
- element set;
- component list;
- frequency range;
- PSD unit;
- RMS unit;
- modal basis identifier;
- PSDCOM settings;
- RESVEC status;
- software version;
- creation time in UTC.

The first non-comment line is the column header.

### 3.4 Numeric formatting

- Use the invariant culture.
- Use a decimal point, never a decimal comma.
- Write at least 16 significant digits for double values.
- Do not write `NaN`, `Inf`, or `-Inf`.
- Use `0` for exact zero, not `-0`.
- Frequency values are strictly increasing within a node and component.

### 3.5 Ordering

Rows are sorted by:

1. element set name;
2. node identifier;
3. component name in the requested order;
4. frequency.

The order is deterministic and independent of parallel execution.

### 3.6 Cumulative RMS

The cumulative RMS column is the integral of the PSD from the lower frequency bound to
the current frequency:

$$
\mathrm{RMS}(f) =
\sqrt{\int_{f_{\min}}^{f} S(f')\ df'}.
$$

The integration uses the refined internal grid, not the written output grid. The value
at the last output frequency may therefore differ slightly from the integral of the
written samples by the trapezoidal rule. The report states the integration tolerance.

### 3.7 Stress curves

- `SXX`, `SYY`, `SZZ`, `SXY`, `SYZ`, `SZX` are linear stress component PSDs.
- A `VM` or `VM2` column is not written. The von Mises stress is a quadratic functional
  of the stress components, and its PSD is not a linear transfer. The von Mises result
  is provided as a 1σ RMS field in the FRD and summary, not as a curve.

---

## 4. JSON summary

### 4.1 Purpose

The summary is the machine-readable record of the run. It contains enough information
to reproduce the result and to audit the truncation decisions without reading the log.

### 4.2 Top-level structure

| Section | Content |
|---|---|
| `schema_version` | Version of the summary schema. |
| `software` | Name, version, build identifier, commit if available. |
| `run` | Run identifier, start/end time, duration, exit code, status. |
| `input` | Deck path, hash, included files and hashes. |
| `units` | Model unit system and output units. |
| `model` | Node count, element count, set count, element types. |
| `modal` | Mode count, frequency range, normalization, source files. |
| `damping` | Damping model and values. |
| `psd` | PSD names, bands, RMS, interpolation. |
| `excitation` | Excitations, directions or supports, scales, phases. |
| `correlation` | Coherence and phase definitions. |
| `resvec` | Enabled, directions, solver, residual norms, stress status. |
| `psdcom` | Settings, pair counts, effective mass, captured variance, warnings. |
| `results` | Requested fields, curve groups, node counts. |
| `outputs` | Files, sizes, hashes, formats. |
| `resources` | Cores, memory budget, peak memory, timings per stage. |
| `warnings` | Stable codes and messages. |
| `errors` | Stable codes and messages, if any. |

### 4.3 PSDCOM section

The PSDCOM section must include:

- `signif`, `comode`, `forcetype`;
- modes available, retained, and removed;
- pairs available, retained, and removed;
- retained pair fraction;
- captured variance minimum, mean, and maximum over requested outputs;
- worst node and component;
- effective mass per direction;
- residual variance contribution;
- largest removed term;
- warning codes.

### 4.4 RESVEC section

The RESVEC section must include:

- enabled flag;
- directions or support groups;
- static acceleration convention;
- residual vector norms;
- orthogonality correction norms;
- factorization time and memory;
- stress residual status;
- missing-data warnings.

### 4.5 Numeric conventions

- JSON numbers use the invariant culture.
- Units are explicit in field names or in a companion `units` object.
- No `NaN` or `Inf`; such values are errors.
- Times are ISO 8601 with an explicit offset.
- Hashes are lowercase hexadecimal SHA-256.

---

## 5. Run manifest

### 5.1 Purpose

The manifest is the index and integrity record of the output directory. It answers:

- what was requested;
- what was written;
- whether the run completed;
- whether any output is partial;
- which input files produced the result.

### 5.2 Content

| Field | Meaning |
|---|---|
| `manifest_version` | Schema version. |
| `run_id` | Run identifier. |
| `status` | `completed`, `failed`, `cancelled`, or `partial`. |
| `exit_code` | Process exit code. |
| `started_at`, `finished_at` | ISO 8601 timestamps. |
| `software` | Version and build. |
| `input` | Deck and include paths with hashes. |
| `configuration` | Effective command-line and deck settings. |
| `files` | Relative path, format, size, SHA-256, field list. |
| `outputs` | Human-readable output summary. |
| `warnings` | Stable codes. |
| `errors` | Stable codes. |

### 5.3 Partial runs

A cancelled or failed run writes a manifest with:

- `status = cancelled` or `failed`;
- the stage at which it stopped;
- the files that were fully written;
- the files that were not written;
- a `partial` flag on any file that may be incomplete.

A partial FRD must not be presented as a complete result. If atomic output is used, the
partial temporary file is removed or renamed with a `.partial` suffix.

### 5.4 Atomicity

The manifest is written last. It is written to a temporary file, flushed, and renamed.
Its presence with `status = completed` is the signal that the output set is complete.

---

## 6. Future VTU output

VTU is planned for ParaView and for very large models. It is not part of the first
output contract.

When implemented, it must:

- preserve node and element identifiers as data arrays;
- write displacement and stress as point-data arrays;
- write von Mises as a point-data array;
- include units in field metadata;
- stream blocks for large models;
- be listed in the manifest like any other output.

VTU must not replace FRD for PrePoMax. It is an additional format.

---

## 7. File naming and collisions

- The run prefix is sanitized and must be unique.
- If a file exists and `--overwrite` is not set, the run fails with exit code 7 before
  writing any result.
- If the output directory does not exist, it is created.
- If the output directory is not writable, the run fails with exit code 7.
- File names are case-sensitive on Linux and case-insensitive on Windows; the writer
  must avoid names that differ only by case.
- Temporary files use a `.tmp` suffix and are removed on failure where possible.

---

## 8. Checksums and reproducibility

The manifest records SHA-256 hashes for:

- the control deck;
- every include file;
- every input result file used;
- every output file.

The summary records:

- software version;
- effective core count;
- effective memory budget;
- solver backend and version;
- PSDCOM and RESVEC settings;
- integration tolerance.

Two runs with the same inputs and deterministic settings must produce numerically
identical fields within the documented floating-point tolerance. The log timestamps and
run identifier will differ.

---

## 9. PrePoMax acceptance checks

A field result is accepted only when:

1. PrePoMax opens the FRD without errors.
2. The node count and element count match the source model or the documented subset.
3. The `DISP` block shows `UX`, `UY`, `UZ` (or the FRD canonical `D1`, `D2`, `D3`)
   with the expected units.
4. The `STRESS` block shows all six components in global coordinates.
5. The `MISES` block is present only when requested.
6. The values at a set of check nodes match the JSON summary within tolerance.
7. The step label clearly identifies a 1σ random-vibration result.
8. Selecting a node in PrePoMax shows the same node identifier as the source model.

A curve result is accepted only when:

1. The CSV parses with a standard reader.
2. The header metadata states the correct units.
3. The frequency column is strictly increasing.
4. The cumulative RMS at the last frequency matches the 1σ value in the summary within
   the integration tolerance.
5. The curve integral matches the covariance diagonal within tolerance.

---

## 10. Validation ideas

1. **FRD round-trip.** Write a small field, read it with a parser, and compare node,
   element, and value arrays.
2. **PrePoMax import.** Open the file and verify fields and identifiers.
3. **CSV schema.** Validate the header, column count, ordering, and numeric format.
4. **JSON schema.** Validate against the documented schema and required sections.
5. **Manifest integrity.** Recompute every SHA-256 and compare.
6. **Atomic write.** Simulate a failure and verify that no complete-looking output
   remains.
7. **Cancellation.** Verify the partial status and the absence of a completed manifest.
8. **Large file.** Stream a synthetic large field and verify constant memory usage.
9. **Unit metadata.** Write mm-MPa and m-Pa runs and verify the unit strings.
10. **Determinism.** Two identical runs produce identical numeric files and hashes,
    apart from timestamps and run identifiers.
11. **No NaN.** Inject a NaN in a result and verify that writing fails with code 7 or 4,
    not a silent file.
12. **Unicode paths.** Write to a path with non-ASCII characters on both Windows and
    Linux.

---

## 11. References

1. CalculiX CrunchiX User's Manual, FRD format.
2. PrePoMax documentation, CalculiX result import.
3. CGX documentation, FRD result display.
4. JSON Schema specification.
5. RFC 3339, date and time on the Internet.
6. FIPS 180-4, SHA-256.
