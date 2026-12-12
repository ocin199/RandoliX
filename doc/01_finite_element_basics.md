# 01 — Finite-Element Basics

This document establishes the finite-element quantities that RandoliX consumes or
reconstructs from CalculiX. It starts at the continuum boundary-value problem and ends
at the assembled sparse matrices, the degree-of-freedom map, and the element sets used
for output requests.

RandoliX does not build these matrices from geometry. CalculiX does. The purpose of
this document is to define what the matrices mean, how they are normalized, and which
matrix sizes and memory volumes follow from a model.

---

## 1. Continuum problem

### 1.1 Strong form

For a solid domain $\Omega$ with boundary $\Gamma = \Gamma_u \cup \Gamma_t$, the balance of momentum is

$$
\nabla \cdot \boldsymbol\sigma(\mathbf x,t)
+
\mathbf b(\mathbf x,t) =
\rho(\mathbf x)\ \ddot{\mathbf u}(\mathbf x,t),
\qquad \mathbf x \in \Omega,
$$

with

$$
\boldsymbol\varepsilon =
\frac{1}{2}\left(\nabla\mathbf u + (\nabla\mathbf u)^T\right),
\qquad
\boldsymbol\sigma = \mathbf D\ \boldsymbol\varepsilon,
$$

and boundary conditions

$$
\mathbf u = \bar{\mathbf u} \ \text{on } \Gamma_u,
\qquad
\boldsymbol\sigma\cdot\mathbf n = \bar{\mathbf t} \ \text{on } \Gamma_t.
$$

| Symbol | Meaning | Unit |
|---|---|---|
| $u$ | Displacement field | m |
| $\sigma$ | Cauchy stress tensor | Pa |
| $\varepsilon$ | Small-strain tensor | – |
| $b$ | Body force per unit volume | N/m³ |
| $\rho$ | Mass density | kg/m³ |
| $D$ | Material stiffness tensor | Pa |
| $n$ | Outward unit normal | – |

The formulation is linear, small-strain, and time-invariant. Random vibration is a
linear post-processing operation on this system.

### 1.2 Weak form

Multiplying by a test function $\delta u$ and integrating by parts gives

$$
\int_\Omega
\boldsymbol\varepsilon(\delta\mathbf u)^T
\mathbf D\ 
\boldsymbol\varepsilon(\mathbf u)
\ d\Omega
+
\int_\Omega
\rho\ \delta\mathbf u^T\ddot{\mathbf u}
\ d\Omega =
\int_\Omega
\delta\mathbf u^T\mathbf b
\ d\Omega
+
\int_{\Gamma_t}
\delta\mathbf u^T\bar{\mathbf t}
\ d\Gamma.
$$

This is the starting point for the finite-element discretization.

---

## 2. Finite-element discretization

### 2.1 Shape functions

Within an element $e$, the displacement is interpolated from nodal values:

$$
\mathbf u(\mathbf x)
\approx
\sum_{a=1}^{n_e}
N_a(\boldsymbol\xi)\ \mathbf u_a,
$$

where $n_e$ is the number of element nodes, $N_a$ are the shape functions, and
$u_a$ are the nodal displacement vectors. For a solid element,

$$
\mathbf u_a =
\begin{bmatrix}
u_{a,x} & u_{a,y} & u_{a,z}
\end{bmatrix}^T.
$$

For a shell or beam, rotational degrees of freedom are added and $u_a$ has up to six
components.

### 2.2 Isoparametric mapping

The same shape functions map the reference element to the physical element:

$$
\mathbf x(\boldsymbol\xi) =
\sum_{a=1}^{n_e}
N_a(\boldsymbol\xi)\ \mathbf x_a.
$$

The Jacobian matrix is

$$
\mathbf J(\boldsymbol\xi) =
\frac{\partial\mathbf x}{\partial\boldsymbol\xi} =
\sum_{a=1}^{n_e}
\mathbf x_a
\otimes
\nabla_{\boldsymbol\xi}N_a,
$$

and the physical volume element is

$$
dV = \det(\mathbf J)\ d\xi\ d\eta\ d\zeta.
$$

A valid element requires $\det(J) > 0$ at every integration point.

### 2.3 Strain-displacement matrix

The strain vector is

$$
\boldsymbol\varepsilon =
\begin{bmatrix}
\varepsilon_{xx} &
\varepsilon_{yy} &
\varepsilon_{zz} &
\gamma_{xy} &
\gamma_{yz} &
\gamma_{zx}
\end{bmatrix}^T.
$$

Using engineering shear strains,

$$
\gamma_{xy} = \frac{\partial u_x}{\partial y} + \frac{\partial u_y}{\partial x},
\qquad
\gamma_{yz} = \frac{\partial u_y}{\partial z} + \frac{\partial u_z}{\partial y},
\qquad
\gamma_{zx} = \frac{\partial u_z}{\partial x} + \frac{\partial u_x}{\partial z}.
$$

The strain-displacement relation is

$$
\boldsymbol\varepsilon = \mathbf B\ \mathbf u_e,
\qquad
\mathbf B =
\begin{bmatrix}
\mathbf B_1 & \mathbf B_2 & \cdots & \mathbf B_{n_e}
\end{bmatrix},
$$

with, for each node $a$,

$$
\mathbf B_a =
\begin{bmatrix}
\dfrac{\partial N_a}{\partial x} & 0 & 0 \\
0 & \dfrac{\partial N_a}{\partial y} & 0 \\
0 & 0 & \dfrac{\partial N_a}{\partial z} \\
\dfrac{\partial N_a}{\partial y} & \dfrac{\partial N_a}{\partial x} & 0 \\
0 & \dfrac{\partial N_a}{\partial z} & \dfrac{\partial N_a}{\partial y} \\
\dfrac{\partial N_a}{\partial z} & 0 & \dfrac{\partial N_a}{\partial x}
\end{bmatrix}.
$$

$B$ has dimensions $6 \times 3n_e$ for a three-dimensional solid. The derivatives with
respect to physical coordinates are obtained from

$$
\begin{bmatrix}
\partial N_a/\partial x \\
\partial N_a/\partial y \\
\partial N_a/\partial z
\end{bmatrix} =
\mathbf J^{-T}
\begin{bmatrix}
\partial N_a/\partial \xi \\
\partial N_a/\partial \eta \\
\partial N_a/\partial \zeta
\end{bmatrix}.
$$

---

## 3. Material matrix

### 3.1 Isotropic three-dimensional material

For an isotropic linear-elastic material with Young's modulus $E$ and Poisson's ratio
$\nu$,

$$
\mathbf D =
\frac{E}{(1+\nu)(1-2\nu)}
\begin{bmatrix}
1-\nu & \nu & \nu & 0 & 0 & 0 \\
\nu & 1-\nu & \nu & 0 & 0 & 0 \\
\nu & \nu & 1-\nu & 0 & 0 & 0 \\
0 & 0 & 0 & \dfrac{1-2\nu}{2} & 0 & 0 \\
0 & 0 & 0 & 0 & \dfrac{1-2\nu}{2} & 0 \\
0 & 0 & 0 & 0 & 0 & \dfrac{1-2\nu}{2}
\end{bmatrix}.
$$

The shear modulus is

$$
G = \frac{E}{2(1+\nu)}.
$$

The diagonal shear entry equals $G$. The matrix is symmetric and positive definite for
$E > 0$ and $-1 < \nu < 0.5$.

### 3.2 Plane stress

For a thin two-dimensional element with $\sigma_{zz} = \tau_{yz} = \tau_{zx} = 0$,

$$
\mathbf D_{\mathrm{ps}} =
\frac{E}{1-\nu^2}
\begin{bmatrix}
1 & \nu & 0 \\
\nu & 1 & 0 \\
0 & 0 & \dfrac{1-\nu}{2}
\end{bmatrix},
$$

with strain order $[\varepsilon_{xx}, \varepsilon_{yy}, \gamma_{xy}]$.

### 3.3 Plane strain

For a long two-dimensional element with $\varepsilon_{zz} = \gamma_{yz} = \gamma_{zx} = 0$,

$$
\mathbf D_{\mathrm{pe}} =
\frac{E}{(1+\nu)(1-2\nu)}
\begin{bmatrix}
1-\nu & \nu & 0 \\
\nu & 1-\nu & 0 \\
0 & 0 & \dfrac{1-2\nu}{2}
\end{bmatrix}.
$$

### 3.4 Orthotropic material

For an orthotropic material, the compliance matrix has nine independent constants:

$$
\boldsymbol\varepsilon = \mathbf S\ \boldsymbol\sigma,
\qquad
\mathbf S =
\begin{bmatrix}
1/E_x & -\nu_{yx}/E_y & -\nu_{zx}/E_z & 0 & 0 & 0 \\
-\nu_{xy}/E_x & 1/E_y & -\nu_{zy}/E_z & 0 & 0 & 0 \\
-\nu_{xz}/E_x & -\nu_{yz}/E_y & 1/E_z & 0 & 0 & 0 \\
0 & 0 & 0 & 1/G_{xy} & 0 & 0 \\
0 & 0 & 0 & 0 & 1/G_{yz} & 0 \\
0 & 0 & 0 & 0 & 0 & 1/G_{zx}
\end{bmatrix},
$$

and $D = S^{-1}$. The symmetry conditions are

$$
\frac{\nu_{ij}}{E_i} = \frac{\nu_{ji}}{E_j}.
$$

Material orientation is handled through a local material frame. CalculiX writes the
stress in the result coordinate system; RandoliX must document whether values are
global or local and must not mix frames.

---

## 4. Element matrices

### 4.1 Stiffness

$$
\mathbf K_e =
\int_{V_e}
\mathbf B^T\mathbf D\mathbf B\ dV =
\int_{-1}^{1}\int_{-1}^{1}\int_{-1}^{1}
\mathbf B^T\mathbf D\mathbf B
\det(\mathbf J)
\ d\xi\ d\eta\ d\zeta.
$$

With Gauss quadrature,

$$
\mathbf K_e
\approx
\sum_{q=1}^{n_q}
w_q\ 
\mathbf B_q^T\mathbf D\mathbf B_q\ 
\det(\mathbf J_q).
$$

$K_e$ is symmetric and positive semidefinite for a stable element. It has six rigid-body
zero modes in three dimensions.

### 4.2 Consistent mass

$$
\mathbf M_e =
\int_{V_e}
\rho\ \mathbf N^T\mathbf N\ dV
\approx
\sum_{q=1}^{n_q}
w_q\ \rho\ \mathbf N_q^T\mathbf N_q\ 
\det(\mathbf J_q).
$$

$M_e$ is symmetric and positive definite for $\rho > 0$. It couples all nodal
translations, so its element matrix is dense.

### 4.3 Lumped mass

A lumped mass matrix is diagonal:

$$
\mathbf M_e^{\mathrm{lump}} =
\mathrm{diag}(m_1, m_1, m_1, m_2, m_2, m_2, \ldots),
\qquad
\sum_a m_a = \int_{V_e}\rho\ dV.
$$

CalculiX may use lumped or consistent mass depending on the step settings. RandoliX
must record which one was used, because participation factors and residual vectors
depend on it.

### 4.4 Damping

Rayleigh damping is

$$
\mathbf C = \alpha\mathbf M + \beta\mathbf K.
$$

For mode $i$,

$$
2\zeta_i\omega_i = \alpha + \beta\omega_i^2,
\qquad
\zeta_i = \frac{\alpha}{2\omega_i} + \frac{\beta\omega_i}{2}.
$$

Mass-proportional damping dominates at low frequencies; stiffness-proportional damping
dominates at high frequencies. The control deck may instead specify a constant modal
damping ratio or a per-mode table.

### 4.5 Element matrix sizes

The following table gives the nominal size of $K_e$ and $M_e$ for common CalculiX
element families. The number of integration points is indicative and may depend on the
element formulation and the selected integration rule.

| Element | Nodes | DOF per node | Element DOF | $K_e$, $M_e$ size | Typical Gauss points |
|---|---:|---:|---:|---:|---:|
| C3D4 | 4 | 3 | 12 | 12 × 12 | 1 |
| C3D6 | 6 | 3 | 18 | 18 × 18 | 2–3 |
| C3D8 | 8 | 3 | 24 | 24 × 24 | 8 |
| C3D8R | 8 | 3 | 24 | 24 × 24 | 1 |
| C3D8I | 8 | 3 | 24 | 24 × 24 | 8 |
| C3D10 | 10 | 3 | 30 | 30 × 30 | 4 |
| C3D15 | 15 | 3 | 45 | 45 × 45 | 9 |
| C3D20 | 20 | 3 | 60 | 60 × 60 | 27 |
| C3D20R | 20 | 3 | 60 | 60 × 60 | 8 |
| S3 | 3 | 6 | 18 | 18 × 18 | 1–3 |
| S4 | 4 | 6 | 24 | 24 × 24 | 4 |
| S6 | 6 | 6 | 36 | 36 × 36 | 3–7 |
| S8 | 8 | 6 | 48 | 48 × 48 | 9 |
| B31 | 2 | 6 | 12 | 12 × 12 | 2 |
| B32 | 3 | 6 | 18 | 18 × 18 | 3 |

For a solid mesh with $n_e = 8$, $B$ is $6 \times 24$ and $K_e$ is $24 \times 24$. For a
20-node brick, $B$ is $6 \times 60$ and $K_e$ is $60 \times 60$. These small matrices are never
the memory bottleneck; the assembled global matrices and the modal data are.

---

## 5. Gauss quadrature

The integrals are evaluated with Gauss–Legendre quadrature on the reference element.
In one dimension,

$$
\int_{-1}^{1} g(\xi)\ d\xi
\approx
\sum_{q=1}^{n} w_q\ g(\xi_q).
$$

In three dimensions,

$$
\int_{-1}^{1}\int_{-1}^{1}\int_{-1}^{1}
g(\xi,\eta,\zeta)\ 
d\xi\ d\eta\ d\zeta
\approx
\sum_{q=1}^{n_q}
w_q\ g(\xi_q,\eta_q,\zeta_q).
$$

The weights satisfy

$$
\sum_{q=1}^{n_q} w_q = 8
$$

for the reference cube. A typical reduced and full integration choice is:

| Element | Reduced | Full |
|---|---:|---:|
| Hexahedron | 1 | 8 or 27 |
| Tetrahedron | 1 | 4 |
| Wedge | 2 | 9 |
| Quadrilateral shell | 1 | 4 |
| Triangle shell | 1 | 3 |

Stress output from CalculiX is provided at nodes after its internal extrapolation and
averaging. RandoliX does not re-run Gauss-point integration. The quadrature is
documented here because it defines the element matrices and the modal stress basis
that CalculiX produces.

---

## 6. Assembly

### 6.1 Element-to-global mapping

Let $A_e$ be the boolean assembly matrix that maps element DOF to global DOF. Then

$$
\mathbf K = \sum_e \mathbf A_e^T\mathbf K_e\mathbf A_e,
\qquad
\mathbf M = \sum_e \mathbf A_e^T\mathbf M_e\mathbf A_e,
\qquad
\mathbf C = \sum_e \mathbf A_e^T\mathbf C_e\mathbf A_e.
$$

In practice, assembly scatters the element matrix into global rows and columns using
the DOF map. Duplicate entries are summed.

### 6.2 Sparse storage

The global matrices are stored in compressed sparse row (CSR) form:

$$
\mathbf K \approx
\left(
\mathbf{rowptr} \in \mathbb{Z}^{n+1},
\ 
\mathbf{colidx} \in \mathbb{Z}^{nnz},
\ 
\mathbf{values} \in \mathbb{R}^{nnz}
\right),
$$

where $n$ is the number of DOF and `nnz` is the number of stored nonzeros. For a
symmetric matrix, only the upper or lower triangle may be stored.

A symmetric CSR matrix uses approximately

$$
M_{\mathrm{CSR}}
\approx
nnz\ (8 + 8) + (n+1)\ 8
\ \text{bytes}
$$

for `double` values and 64-bit indices. The `+8` per row pointer is negligible for
large models.

### 6.3 Sparsity pattern

For a structured hexahedral mesh, a row connects to the 27 nodes of the surrounding
3 × 3 × 3 block, each with three DOF:

$$
nnz_{\mathrm{row}} \approx 27 \times 3 = 81.
$$

Boundary rows have fewer entries. For a tetrahedral mesh, the row width is smaller but
the node numbering quality matters more for fill-in.

The sparsity pattern is a property of the mesh and the DOF map. It must be built once
and reused for all solves in a run.

---

## 7. Degrees of freedom

### 7.1 Solid elements

For a solid model with $N$ nodes and three translations per node,

$$
n_{\mathrm{dof}} = 3N.
$$

Global DOF numbering is

$$
\mathrm{dof}(a, c) = 3(a-1) + c,
\qquad c \in \lbrace x,y,z\rbrace.
$$

### 7.2 Shell and beam elements

Shell and beam nodes carry three translations and three rotations:

$$
n_{\mathrm{dof}} = 6N.
$$

The rotational DOF are not present in a pure solid model. When solids and shells are
mixed, the DOF map must reflect the union of active DOF. CalculiX may use additional
internal DOF for some element formulations; those are condensed at the element level
and do not appear in the global modal vectors.

### 7.3 Constrained DOF

Single-point constraints (SPC) fix selected DOF:

$$
u_j = \bar u_j.
$$

After partitioning into free ($f$) and constrained ($c$) DOF,

$$
\begin{bmatrix}
\mathbf K_{ff} & \mathbf K_{fc} \\
\mathbf K_{cf} & \mathbf K_{cc}
\end{bmatrix}
\begin{bmatrix}
\mathbf u_f \\ \mathbf u_c
\end{bmatrix} =
\begin{bmatrix}
\mathbf f_f \\ \mathbf f_c
\end{bmatrix},
$$

the free system is

$$
\mathbf K_{ff}\mathbf u_f =
\mathbf f_f - \mathbf K_{fc}\mathbf u_c.
$$

For modal analysis the constrained DOF are removed from the eigenproblem. For RESVEC,
the same constrained stiffness matrix is factorized. Never factorize the unconstrained
singular matrix.

Multi-point constraints (MPC) and equations are eliminated or handled with Lagrange
multipliers. The choice must be consistent between the modal data and the residual
solve.

---

## 8. Sets

CalculiX node sets (`NSET`) and element sets (`ELSET`) are the user's handle for
scoping input and output.

- A node set is a list of node identifiers.
- An element set is a list of element identifiers.
- An element set resolves to the union of its element nodes.
- A node may belong to several elements; it appears once in the resolved node list.
- Set names are case-sensitive after parsing.
- Empty sets are an error if they are used for an output request.

PSD response curves are requested on element sets. The resolution rule is:

$$
\mathcal N(\mathcal E) =
\bigcup_{e \in \mathcal E}
\mathcal N(e),
$$

where $\mathcal N(e)$ is the set of nodes of element $e$. The output contains one curve per
unique node in $\mathcal N(E)$ and per requested component.

---

## 9. Model-size examples

The following table illustrates the scaling. It is not a performance guarantee and it
is not a hard-coded limit. The numbers are for a structured hexahedral mesh with three
translations per node, approximately 81 nonzeros per row, and symmetric CSR storage.

| Nodes | DOF | Approx. `nnz` | $K$ CSR (double + int64) | $M$ CSR, consistent | 300 mode shapes (double) | 300 modal stress fields, 6 components |
|---:|---:|---:|---:|---:|---:|---:|
| 10 000 | 30 000 | 2.43 M | 39 MB | 39 MB | 72 MB | 144 MB |
| 100 000 | 300 000 | 24.3 M | 389 MB | 389 MB | 720 MB | 1.44 GB |
| 1 000 000 | 3 000 000 | 243 M | 3.9 GB | 3.9 GB | 7.2 GB | 14.4 GB |
| 15 000 000 | 45 000 000 | 3.645 B | 58.3 GB | 58.3 GB | 108 GB | 216 GB |

The modal covariance matrix is negligible by comparison:

| Modes | Covariance entries | Double storage |
|---:|---:|---:|
| 100 | 10 000 | 80 kB |
| 300 | 90 000 | 720 kB |
| 500 | 250 000 | 2 MB |
| 1 000 | 1 000 000 | 8 MB |

The conclusion is structural:

- The global sparse matrices dominate memory when RESVEC is requested.
- The modal displacement and stress caches dominate memory when full fields are
  requested.
- The covariance matrix is small and dense; it can be factorized cheaply.
- A design that keeps all of these resident simultaneously will fail on realistic
  large models. The solver must stream and block.

A lumped mass matrix reduces the mass storage to the diagonal only:

$$
M_{\mathrm{diag}} \approx 8n_{\mathrm{dof}}\ \text{bytes}.
$$

For 45 million DOF, that is 360 MB instead of tens of gigabytes. The trade-off is a
different modal mass normalization and different participation factors; the choice must
match the CalculiX run.

---

## 10. Validation ideas

1. **Rigid-body test.** Apply a rigid translation or rotation to all nodes. The strain
   and stress must vanish; $K_e u_e$ must be zero up to round-off.
2. **Patch test.** A constant-strain patch must reproduce the exact constant stress.
3. **Matrix symmetry.** $K$ and $M$ must be symmetric within tolerance.
4. **Positive semidefiniteness.** $K$ has six zero eigenvalues for a free 3D solid;
   $M$ is positive definite for positive density.
5. **Total mass.** The sum of all entries of $M$ for a unit rigid translation equals
   the total mass.
6. **Volume.** The sum of $\det(J)\ w_q$ over all elements equals the model volume.
7. **Eigenpair residual.** For imported modes, check
   $\lVert K \varphi_i - \omega_i^{2} M \varphi_i\rVert / (\lVert K \varphi_i\rVert + \omega_i^{2} \lVert M \varphi_i\rVert)$.
8. **DOF map.** Every active DOF appears exactly once; constrained DOF are absent from
   the free system.
9. **Set resolution.** The resolved node set of an element set contains no duplicates
   and is independent of element order.

---

## 11. References

1. CalculiX CrunchiX User's Manual, element library and `*ELEMENT`, `*MATERIAL`,
   `*ELASTIC`, `*DENSITY`, `*SOLID SECTION`, `*SHELL SECTION`, `*BEAM SECTION`.
2. Zienkiewicz, Taylor, and Zhu, *The Finite Element Method*, 7th edition.
3. Bathe, *Finite Element Procedures*, 2nd edition.
4. Hughes, *The Finite Element Method: Linear Static and Dynamic Finite Element
   Analysis*.
5. Intel oneMKL Developer Reference, sparse matrix storage and PARDISO.
