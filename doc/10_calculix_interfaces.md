# 10 — CalculiX Interfaces

RandoliX reads CalculiX results. It never launches CalculiX, never edits the model
deck, and never writes into the CalculiX working directory.

This document defines which files are read, what they must contain, how modes and
stresses are mapped, and which CalculiX settings are required for a complete
random-vibration result.

---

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
| `.dat` | Frequencies, participation factors, effective mass, modal information. | Yes. |
| `.eig` | Eigenvalues, eigenvectors, optional stored matrices. | Optional; may replace parts of `.dat`/`.frd` metadata. |
| `.sti` | Stored stiffness matrix. | Required for RESVEC if not in `.eig`. |
| `.mas` | Stored mass matrix. | Required for RESVEC if not in `.eig`. |
| `.dof` | DOF map for stored matrices. | Required with `.sti`/`.mas`. |
| Model deck | Nodes, elements, sets, materials, sections, orientations, boundary conditions, equations. | Yes for sets, scopes, and RESVEC. |

A run that only needs displacement fields at existing nodes can sometimes proceed with
`.frd` and `.dat` alone. A run that needs RESVEC needs the matrices and the DOF map. A
run that needs stress needs modal stress blocks in the `.frd`.

---

## 3. Modal result requirements

### 3.1 Frequencies and mode shapes

The modal result must provide:

- the number of modes;
- the eigenvalue or natural frequency of each mode;
- the mode shape at every active DOF;
- the normalization of the mode shape;
- the mode ordering.

RandoliX expects mass-normalized mode shapes. If the normalization is unknown, it must
be computed from the mass matrix or verified from the `.dat` participation data. A mode
with non-positive generalized mass is invalid.

### 3.2 Participation factors and effective mass

The `.dat` file should contain the participation factors and effective modal masses for
the rigid-body directions. If it does not, RandoliX computes them from the mode shapes
and the mass matrix. If neither the `.dat` data nor the mass matrix is available,
participation factors cannot be established and the run fails.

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

The following settings are described as requirements, not as a runnable deck.

### 4.1 Modal step

| Setting | Requirement |
|---|---|
| Analysis step | `*FREQUENCY` |
| Number of modes | At least the requested retained modes plus a margin. |
| Storage | `STORAGE=YES` to store eigenvalues and eigenvectors. |
| Matrix storage | `SOLVER=MATRIXSTORAGE` when RESVEC needs $K$ and $M$. |
| Displacement output | `*NODE FILE` with `U`. |
| Stress output | `*EL FILE` with `S`. |
| Output frequency | Every mode, not a subset. |
| Coordinate system | Global, unless a documented local system is required. |

The stress request is the critical one. Without it, the `.frd` contains displacements
but no modal stresses, and RandoliX cannot produce Path A stress results.

### 4.2 Static steps for residual stress

For each residual direction or support group, a separate static step must produce the
stress field for a known unit acceleration or unit support motion.

| Setting | Requirement |
|---|---|
| Analysis step | `*STATIC` |
| Load | Unit base acceleration in the requested direction, or unit support motion. |
| Stress output | `*EL FILE` with `S`. |
| Displacement output | Optional; useful for validation. |
| Reference acceleration | 1 g or 1 m/s², declared in the control deck. |
| Other supports | Fixed, for a support-group influence field. |

The static stress fields must use the same material, section, orientation, and unit
system as the modal run.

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
- total effective mass;
- optionally, modal damping or other modal data.

The exact text layout depends on the CalculiX version and the analysis options.
RandoliX must parse the relevant sections with a version-tolerant reader and must fail
clearly if a required value is absent.

### 5.2 Mapping modes

Modes are identified by their sequential index in the modal step. The index must be
consistent across:

- `.dat` frequencies;
- `.eig` eigenvalues and eigenvectors;
- `.frd` displacement blocks;
- `.frd` stress blocks.

If the ordering is ambiguous, the run fails. It does not guess by frequency proximity.

### 5.3 Units

The `.dat` values are in the model unit system. RandoliX converts to SI at the
ingestion boundary and records the conversion in the run log.

---

## 6. `.frd` interface

### 6.1 Format

The `.frd` file is a text-based result file with:

- node coordinates;
- element connectivity;
- result blocks;
- component definitions;
- step and dataset metadata.

The file may contain several steps and several result types. RandoliX selects the modal
step and the requested result blocks.

### 6.2 Modal displacement blocks

The displacement block contains, per mode:

- node identifier;
- three displacement components;
- optionally rotations for shell and beam nodes.

The values are in the model length unit. The mode shape is mass-normalized if the
CalculiX run used the standard normalization.

### 6.3 Modal stress blocks

The stress block contains, per mode and node:

- six stress components;
- a coordinate system;
- a unit system inherited from the model.

The values are nodal values after CalculiX extrapolation and averaging. RandoliX does
not re-extrapolate.

### 6.4 Duplicate nodes and multiple values

If the file contains more than one value for a node and mode, the reader applies the
duplicate-resolution policy declared in the control deck. The default `CALCULIX` policy
uses the value written for the requested element set without averaging; the optional
`MEAN` policy uses the arithmetic mean of the contributing element values. The number of
contributions is logged in both cases.

### 6.5 Coordinate systems

Stress components must be transformed to global coordinates before combination if the
file stores local values. The transformation is

$$
\boldsymbol\sigma_{\mathrm{global}} =
\mathbf T_\sigma
\boldsymbol\sigma_{\mathrm{local}}.
$$

The direction cosines come from the element or material orientation. If the coordinate
system cannot be determined, the run fails.

### 6.6 Large files

The `.frd` file may be much larger than RAM. The reader must:

- scan metadata without loading all blocks;
- stream modal blocks in mode order or node blocks;
- build a compact binary cache;
- allow the solver to request only the modes and nodes it needs;
- never require the whole file in memory.

---

## 7. `.eig` interface

### 7.1 Content

The `.eig` file contains eigenvalues and eigenvectors, and may contain stored matrix
data depending on the CalculiX options. The exact binary layout is version-sensitive
and is not a stable public standard.

### 7.2 Reader strategy

- Parse the header and verify the format version and dimensions.
- Read eigenvalues and eigenvectors in the stored precision.
- Verify the mode count and the DOF count against `.dat` and `.frd`.
- Verify mass normalization if the mass matrix is available.
- Use fixtures generated by supported CalculiX versions.
- If the format is unknown, fall back to `.dat` + `.frd` + `.sti`/`.mas`/`.dof` where
  possible.
- Never guess a binary layout from file size alone.

### 7.3 Precision

The `.eig` file may store single or double precision depending on the build. RandoliX
converts to double internally and records the source precision.

---

## 8. `.sti`, `.mas`, and `.dof`

### 8.1 Matrix storage

`SOLVER=MATRIXSTORAGE` writes the stiffness and mass matrices in a storage format
accompanied by a DOF map. The exact file layout is implementation-defined and
version-sensitive.

The reader must obtain:

- matrix dimensions;
- nonzero structure;
- values;
- symmetric storage convention;
- DOF map;
- constrained and free DOF;
- equation numbering.

### 8.2 DOF map

The DOF map associates each node and component with an equation number. It is required
to:

- assemble the influence vector $r_k$;
- apply boundary conditions;
- map modal vectors to global DOF;
- compute participation factors;
- solve the residual system.

A mismatch between the DOF map and the modal vectors is fatal.

### 8.3 Matrix symmetry

The stiffness and mass matrices are symmetric. The reader must verify the storage
convention and reconstruct the full symmetric matrix or use a symmetric solver
interface. It must not treat a symmetric half-storage as a full matrix.

### 8.4 Constraints

The stored matrices may be unconstrained. RandoliX applies the boundary conditions and
equations from the model deck before factorization. The constrained matrix must match
the one used for the modal analysis. If the constraints differ, the residual vectors are
invalid.

---

## 9. Model deck subset

RandoliX reads only the parts needed for sets, scopes, and RESVEC.

### 9.1 Required keywords

| Keyword | Purpose |
|---|---|
| `*NODE` | Node coordinates. |
| `*ELEMENT` | Element connectivity and type. |
| `*NSET` | Node sets. |
| `*ELSET` | Element sets. |
| `*MATERIAL` | Material name. |
| `*ELASTIC` | Elastic constants. |
| `*DENSITY` | Density. |
| `*SOLID SECTION` | Solid section assignment. |
| `*SHELL SECTION` | Shell section assignment, if shells are present. |
| `*BEAM SECTION` | Beam section assignment, if beams are present. |
| `*ORIENTATION` | Material or element orientation. |
| `*BOUNDARY` | Single-point constraints. |
| `*EQUATION` | Multi-point constraints. |
| `*MPC` | Multi-point constraints. |
| `*INCLUDE` | Include files. |
| `*STEP` | Step boundaries. |
| `*FREQUENCY` | Modal step identification. |

### 9.2 Unknown keywords

Keywords that can affect geometry, materials, sections, orientations, constraints, or
results are errors if unsupported. Keywords that are clearly unrelated to the requested
result may be warnings, but the policy must be explicit and logged.

### 9.3 Sets

Sets may be defined inline, by generated ranges, or by include files. The reader must
support the forms used by the target models and must reject unsupported generation
rules with a clear message.

---

## 10. Boundary conditions and DOF mapping

### 10.1 Single-point constraints

A constrained DOF is removed from the free system. The constrained displacement may be
zero or a prescribed nonzero value. For base excitation, the influence vector approach
handles the prescribed motion; the residual solve uses the constrained stiffness.

### 10.2 Equations and MPCs

Equations couple DOF. They are eliminated before factorization or handled with a
consistent Lagrange formulation. The choice must match the modal analysis. Mixing an
eliminated modal basis with a Lagrange residual system is invalid.

### 10.3 Free-free models

A free-free model has rigid-body modes and a singular stiffness matrix. RESVEC for a
free-free model requires a supported reference or a projected solve. The documentation
must state which formulation is used. A naive factorization of the singular matrix is
forbidden.

### 10.4 Shell and beam rotations

Shell and beam nodes carry rotational DOF. The influence vector for a base translation
has zero rotation at the base unless the support condition imposes a rotation. The DOF
map must include the rotational equations.

---

## 11. Static stress fields for RESVEC

### 11.1 Requirement

Stress RESVEC needs a static stress field for each corrected direction or support
group. The field is produced by a CalculiX static step, not by RandoliX.

### 11.2 Load definition

For a translation direction $k$, apply a unit base acceleration in that direction to the
supported structure. The load may be applied as a gravity load or as an equivalent body
force, as long as it produces the same $F_{0,k} = -M r_k$.

For a support group, impose a unit support motion with the other groups fixed.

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

---

## 13. Validation ideas

1. **Mode count.** `.dat`, `.eig`, `.frd` displacement, and `.frd` stress all report the
   same number of modes.
2. **Frequency match.** Frequencies from `.dat` and `.eig` agree within tolerance.
3. **Mode ordering.** The first, middle, and last modes map to the same frequency and
   shape across files.
4. **Normalization.** $\varphi_i^{T} M \varphi_i = 1$ within tolerance when $M$ is available.
5. **Participation.** Recomputed participation factors match `.dat` within tolerance.
6. **Stress presence.** Every retained mode has a stress block when stress is requested.
7. **Coordinate system.** A known local stress field transforms to the expected global
   values.
8. **DOF map.** Every active DOF appears once; constrained DOF are absent from the free
   system.
9. **Matrix symmetry.** Stored $K$ and $M$ are symmetric within tolerance.
10. **Static field sign.** A unit acceleration in $+x$ produces the expected sign in the
    residual stress.
11. **Large file.** A synthetic `.frd` larger than RAM streams without loading the whole
    file.
12. **Version fixture.** Each supported CalculiX version has a fixture for `.eig`,
    `.sti`, `.mas`, and `.dof`.

---

## 14. References

1. CalculiX CrunchiX User's Manual, `*FREQUENCY`, `*NODE FILE`, `*EL FILE`,
   `STORAGE`, `SOLVER=MATRIXSTORAGE`, `.eig`, `.frd`, `.dat`.
2. CalculiX source code and example files for binary storage layouts.
3. PrePoMax documentation, CalculiX result import.
4. CGX documentation, FRD format.
5. Abaqus Analysis User's Guide, result file concepts (for terminology only).
