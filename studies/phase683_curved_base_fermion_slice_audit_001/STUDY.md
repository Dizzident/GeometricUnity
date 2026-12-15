# Phase683 - the fermionic operator on the conformal slice over a constant-curvature base

**Status of this document.** OUR analysis of one reading of the fermionic
operator ("eq. 9.18 read literally", phase673) in one geometric setting (the
tautological metric on the bundle of metrics over a four-dimensional base of
constant curvature, horizontal distribution as chosen in phase652), and of ONE
TRUNCATION of it (the conformal slice). It is not the author's theory and not
a prediction. No number here is a property of the full theory, nothing is
compared with any measurement, no physical claim is made.
`promotedPhysicalMassClaimCount = 0`. Not wired into the generator, traversal,
package or integrity surfaces; writes only inside its own directory.

**Why this study exists.** The close-out review of 2026-12-15 (section A1)
observed that over a curved base the frozen link of phase673, fed with the
Einstein eigenvalues of phase678, passes through zero along the scale
direction, and that nobody had examined the fermionic operator there. An
exploration outside the repository (label x684, Python, mostly floating
point) looked at it the same day. This study re-establishes its claims in
exact or certified arithmetic, with a different method, and records where it
disagrees.

**Labels.** **[proved]** exact identity plus a short argument written here;
**[exact]** computed in exact rational / Gaussian-rational / algebraic
arithmetic; **[exact, sampled]** exact at finitely many rational points;
**[certified]** rigorous interval arithmetic plus a lemma proved here;
**[float]** floating point, side note only; **[inherited]** taken from an
earlier phase or from the exploration, not re-derived; **[argued]** hand
argument, not machine-checked; **[inferred]**; **[not done]**.

Run (about 23 seconds, at most 4 threads, peak working set 0.45 GiB):

```
cd studies/phase683_curved_base_fermion_slice_audit_001 && taskset -c 12-15 dotnet build -c Release
taskset -c 12-15 dotnet run --no-build -c Release --project studies/phase683_curved_base_fermion_slice_audit_001/Phase683CurvedBaseFermionSliceAudit.csproj
```

32 of 32 checks pass; terminal status
`curved-base-fermion-slice-audit-all-checks-passed`. Outputs:
`output/curved_base_fermion_slice_audit.json` and
`output/curved_base_fermion_slice_audit_summary.json`.

**Input files: none.** The program reads no file and links no source of an
earlier phase. The only numbers typed in from outside are, for comparison
only: the exploration's six float values of the discrete set and its six
float weight fractions (check D6, D7), and the expected tables themselves.

## 0. Results in one page

Units `L = n_E = 1`, fibre parameter `1/2`, `eps := n_E/(kappa sqrt L)` (the
one dimensionless constant), `tau = log s` (scale of the fibre point),
`u := K L / s = L / rho^2` (`rho` = curvature radius measured by the fibre
point). `cs` is the Clifford sign, `gamma_a^2 = cs eta_a`; `cs = +1` is the
sign RECORDED in phases 673/674.

1. **Link legs on the slice [exact; the rule `mu_j = sum t - 2 t_j`
   inherited from phase673 E1].** `mu_H = 99/2 - 66u`, `mu_tr = 99/2 - 60u`,
   `mu_9 = 105/2 - 60u` (units `n_E/(kappa L)`), zeros at `u = 3/4, 33/40,
   7/8`, the same functions of `u` in total signature (7,7), (9,5), (13,1).
   Frozen shells with these three-valued legs **[exact, sampled at eight
   rational u]**: `cs P.P = mu_H^2` with multiplicity 256 and `mu_9^2` with
   multiplicity 1024; the trace value is not a shell at generic `u`.
2. **Sign table [exact bookkeeping].** Zeros exist iff `K L > 0`. In (7,7)
   that is the so(2,3)-type base only; in (9,5) the so(1,4)-type base only
   (the constant positive curvature Lorentzian base with spatial spheres); in
   (13,1) the sphere.
3. **Chirally projected member [exact].** The three quadratics
   `6192u^2 - 9000u + 3789`, `5760u^2 - 8496u + 3789`,
   `5760u^2 - 8784u + 4005` have negative discriminants: nothing vanishes.
4. **Geometry [exact + argued].** At a slice point the Levi-Civita map of the
   adapted frame equals the flat-base map; the Ricci tensor of phase678 item 2
   is reproduced in four signature classes. The "curvature" produced by the
   exploration's bracket formula is NOT the Riemann tensor (first Bianchi
   identity fails for `K != 0`); only its Ricci contraction is right.
5. **Reduced system [exact, derived].** For the lowest sphere harmonic the
   slice-truncated operator is an ordinary system of dimension 12 in `tau`
   (48 for the next harmonic). It is the direct sum of four 3x3 blocks, two
   of each mirror type `sigma = +-1`. In the cyclic basis
   `(e1, (C+1) e1, B (C+1) e1)` every entry is rational:
   `C+1 = [[0,-3,0],[1,0,0],[0,0,0]]`, `B = [[0,0,0],[0,0,-4],[0,1,0]]`,
   `M0 = w sigma diag(99,-105,105)`, `M1 = w sigma diag(132,-120,120)`,
   `w = 1` for `cs = -1` and `w = i` for `cs = +1`. The square root of three
   and the 2 of the exploration's display are a rescaling of the basis:

       cs = -1:  Phi' = [[a1, r3, 0], [-r3, -a9, 2 sqrt u], [0, -2 sqrt u, a9]] Phi
       cs = +1:  Phi' = i [[a1, 0, r3], [0, a9, 2 sqrt u], [r3, 2 sqrt u, -a9]] Phi
       a1 = sigma eps (99 - 132u) = 2 sigma eps mu_H,  a9 = sigma eps (105 - 120u) = 2 sigma eps mu_9,  r3 = sqrt 3,  A = e^{-tau} Phi.

6. **Recorded Clifford sign [proved from exact identities].** The form
   `diag(1,3,12)` on each cyclic block is positive definite and invariant, so
   the flow is unitary and no solution is square-integrable at either end in
   the lowest harmonic. In the next harmonic this FAILS **[exact]**: `C+1`
   has the real eigenvalues `+-sqrt((2 sqrt157 - 17)/6) = +-1.159`.
7. **Other Clifford sign.** `eps_c = sqrt(3)/102 > 8/603` **[exact]**;
   exponents at the regular end `105 eps`, `-3 eps +- sqrt((102 eps)^2 - 3)`
   **[exact]**. The end counts change at `eps_* = 1/sqrt(3465)`, not at
   `eps_c` **[exact; disagreement with the exploration]**. Below `eps_*` a
   solution square-integrable at both ends exists only on a discrete set
   **[certified enclosures]**:

   | k | eps_k (enclosure of width 2e-34) | 1/eps_k |
   |---|---|---|
   | 1 | 0.0148398280662602600608756491699041(+-1) | 67.386225 |
   | 2 | 0.0079707599060316176343217939650849(+-1) | 125.458552 |
   | 3 | 0.0054548839346041534957548434356038(+-1) | 183.321957 |
   | 4 | 0.0041260590113570069027324939221951(+-1) | 242.362021 |
   | 5 | 0.0033128889204404303853584474900478(+-1) | 301.851352 |
   | 6 | 0.0027660357241163642263801391947864(+-1) | 361.528230 |

   `eps_1` lies above `8/603`, i.e. outside the range in which the plain link
   is certified; `eps_2 .. eps_6` lie inside. At each `eps_k` ALL FOUR blocks
   carry one such solution **[exact]**. These are values of the CONSTANT, not
   of a base label, and not quantities of mass type. The solutions are not
   concentrated at the sign change of the link: 5.1 %, 2.8 %, 2.0 %, 1.6 %,
   1.4 %, 1.2 % of the weight lies in `0.5 < u < 1.2` **[float]**.
8. **Projected member in the reduced system [exact].** Link matrices
   nilpotent of square zero; exponents `0, +-i sqrt 3` for every `eps`.
9. **Off the slice [exact series on inherited closed forms].** First-order
   splitting `6u h_i` of the horizontal legs; transverse quadratic form
   `5u(4u - 3/2) tr h^2` of the scalar-type legs; `tr h^2` has signature
   (6,3) on the nine shape directions over a Lorentzian base, (9,0) over the
   sphere.
10. **Negative controls [exact].** Reversing the sign of the base-curvature
    bracket, or merging the trace leg with the horizontal legs, fails to
    reproduce the tables.

**Verdict (recorded wording).** Over a constant-curvature base the frozen
link changes sign along the scale direction only when `K L > 0`. In the
slice-truncated model with the RECORDED Clifford sign nothing is normalisable
in the lowest harmonic. With the other sign a discrete set of values of the
CONSTANT (not of a base label, not of mass type) admits a
both-ends-normalisable solution, not concentrated at the sign change. The
slice truncation is NOT a consistent truncation of the full operator. Over a
Lorentzian base the transverse quadratic form is indefinite, so no
normalisable transverse profile is expected **[inferred]**. As the curvature
radius grows the link tends to its flat value, so the halves do not decouple
in the low-curvature regime. For the chirally projected member nothing
vanishes. No number here is a property of the full theory; nothing is
compared with any measurement; no physical claim.
`promotedPhysicalMassClaimCount = 0`.

## 1. Setting

* Total space `Y^14`: bundle of metrics over a base `X^4` of constant
  curvature `K`, tautological metric of phase678
  (`g_tot = g(dx,dx) + L G_lam(Dg,Dg)`, fibre parameter `1/2`). Conformal
  slice: fibre point `g = s x (section)`. Only `u = K L / s` enters
  (phase678 item 1).
* Frame at a slice point: legs 0..3 horizontal (orthonormal for the fibre
  point), 4..12 traceless fibre directions, 13 the fibre trace. The fibre legs
  are 4x4 matrices `X` with `eta X` symmetric, norm
  `4 L (tr X^2 - (1/2)(tr X)^2)`.
* Fermionic operator: phase673 STUDY.md section 2, on
  `psi = (zeta_b, nu)`, `1920 = 14 x 128 + 128` components,
  `E_j = gamma_j^{ab} (nabla_a + T_a) zeta_b + (nabla_j + T_j) nu`,
  `E_nu = nabla^a zeta_a - eps_C T^a zeta_a`, with `nabla` the Levi-Civita
  connection of the total space acting on spinors and on the form index, and
  `T_a = t_a gamma_a` (plain link, leading order in `1/kappa`,
  `t_a = (n_E/kappa) G_a`, `G` = Einstein eigenvalue of the leg) or
  `T_a = t_a (1 + Omega^) gamma_a` (chirally projected member).
* Slice truncation: the section depends only on the base point and on `tau`.
  Derivatives along the nine traceless fibre legs are DROPPED; the connection
  terms of all fourteen legs are kept (those of the nine legs turn out to act
  as zero on the reduced space, check C6).
* Round base, harmonic reduction: sections over (sphere) x (scale line) are
  functions on `SO(5) x R` equivariant under `H = SO(4)`; the component of an
  irreducible `pi` of so(5) is `Phi(g, tau) = A(tau) pi(g^-1) w`,
  `A in Hom_H(pi, V)`. The horizontal frame leg is `sqrt(u/L)` times the
  generator `ehat_i` of so(5) (unit frame of the metric `s g_0`, radius
  `1/sqrt K`), and the trace leg is `-(1/2) d/dtau` (the fundamental field of
  `(1/4) 1` scales the frame by `1 + t/4`, hence the metric by `1 - t/2`;
  the orientation is cross-checked against phase678 item 5 in check A5).
  The reduced system is

      -(1/2) S_I A' + [C + eps (M0 - u M1)] A - sqrt(u) B A = 0,   B A = sum_i S_i A pi(ehat_i),

  with `S_a` the symbol in direction `a`, `C` the connection term,
  `M0, M1` the link with `t = (21/4, 21/4, 15/4)` and `(3, 6, 6)` on
  (horizontal, trace, traceless) legs. The weight is `|A|^2 e^{2 tau} dtau
  = |Phi|^2 dtau`.

## 2. Method of the port (differs from the exploration)

* **No floating point in any gating statement except D7.** The exploration
  built dense complex 1920 x 1920 matrices, found invariant maps by a
  numerical null space and split the 12-dimensional system with a random
  element of its commutant.
* **Frames without square roots.** For the geometry an orthogonal,
  non-normalised rational frame is used in every signature. Over the round
  base a rational ORTHONORMAL frame exists (pairs of off-diagonal generators
  combined as `(M_ab +- M_cd)/4`, diagonal generators
  `diag(1,1,-1,-1)/4` etc.), so the whole operator lives over the Gaussian
  integers with explicit integer scale factors (machine words, every
  operation overflow-checked).
* **Invariant maps by highest-weight vectors.** `Hom_H(sigma, V)` for an
  irreducible `sigma` of `H` is the space of vectors of `V` with the weights
  of the highest vector of `sigma`, killed by the two raising operators. That
  space is found modulo the prime 2147483629 (which is 1 modulo 4), for the
  two conjugate embeddings of the Gaussian integers, brought to reduced
  echelon form and lifted to the Gaussian rationals. **Every lifted vector is
  then verified in exact integer arithmetic.** Dimensions are exact from both
  sides: the nullity modulo the prime is an upper bound of the true nullity,
  the verified independent vectors a lower bound.
* **Exact reduced matrices.** The twelve maps `A_k` are built from the
  highest-weight vectors with the lowering operator; `rho(h) A = A pi(h)` is
  verified for the six generators; each operator is shown to map the span of
  the `A_k` into itself with an exact matrix (coefficients read at echelon
  pivots, the full identity then checked on all 7680 components).
* **Blocks by a cyclic construction**, not by a random commutant element:
  take the eigenvectors `e1` of `2 S^-1 M0` at `+-99 w`, apply `C+1`, then
  `B`; verify nine vector identities per block and rank 12 of the twelve
  vectors.
* **Frozen shells by 64 blocks of 30** (the mechanism of phase673, coded
  afresh): half-turns in the planes of the six unused two-dimensional factors
  are diagonal sign matrices; the splitting is verified entry by entry; each
  block determinant is recovered as a polynomial of degree 30 in `p` from 31
  exact determinants (fraction-free elimination over the Gaussian integers).
* **Discrete set by an entire series and a cone lemma** (section 4.3), not by
  shooting from the irregular end.

## 3. Geometry and link (checks A1-A5, B1-B5, C3, F1, F2)

### 3.1 The Levi-Civita map on the slice is the flat-base map [proved by the following argument + exact Koszul formula, A2]

Work on the frame bundle of the base. The standard horizontal fields
`B(xi)` and the fundamental fields `X*` of matrices `X` satisfy
`[X*, B(xi)] = B(X xi)`, `[X*, Y*] = [X,Y]*`,
`[B(xi), B(xi')] = -(R_f(xi, xi'))*`, where `R_f` is the curvature of the
base connection read in the frame `f`. For a base of constant curvature and
a frame orthonormal for the fibre point `s g_0`,
`R_f(e_i, e_j) e_k = (K/s)(eta_jk e_i - eta_ik e_j)`: a rotation of the frame,
which does not move the fibre point. So at a slice point the bracket of two
horizontal legs has no component along the fourteen frame legs, exactly as
over a flat base, and the Koszul formula (constant metric coefficients)
returns the flat-base map `Lam`. Off the slice `R_f` acquires a component
along the fibre legs, of first order in the shape deviation; the Levi-Civita
map at slice points does not see it, the curvature does.

### 3.2 Ricci tensor [exact, A3] and a warning [exact, A4]

`[Lam_a, Lam_b] - Lam_[a,b] - (isotropy bracket)` contracted to a Ricci
tensor gives `Ric/g = (sgn(L)/4 + 3K/s, -5 sgn(L)/4, sgn(L)/4)` on
(4 horizontal, 9 traceless, trace) legs, mixed entries zero, at
`K/s = 0, 1, -4/5, 37/100` in (7,7), (9,5), (13,1), (5,9); and
`(W/4 + 3K/s, -5/4, W/4)`, `W = 1/(4 lam - 1)`, at fibre parameter `1/3`
and `1`. This is phase678 item 2 (proved there with exact 2-jets in two
charts, a different method).

The same operators satisfy the first Bianchi identity at `K = 0` and violate
it at every `K != 0` tested, in all four classes. The reason is in 3.1: the
brackets are not constant off the slice and the formula drops their
derivatives. **The object is not the Riemann tensor of the total space.** Its
Ricci contraction agrees with phase678; nothing else of it is used here.

### 3.3 Leg values, zeros, flat limit [exact, B1-B3]

From A3: `G_H = 21/4 - 3u`, `G_tr = 21/4 - 6u`, `G_9 = 15/4 - 6u`, and with
phase673 E1 (`mu_j = sum_a t_a - 2 t_j`, inherited, proved there on the
constrained subspace) the three functions of section 0 item 1. At `u = 0`:
`(99/2, 99/2, 105/2)`, ratio 33:35, never zero. General fibre parameter
(sampled at `1/3` and `1`): the exploration's formulas hold.

### 3.4 Frozen shells with three-valued legs [exact, sampled; C3]

Round-base signature, `cs = +1`, momentum `p` along horizontal leg 0, link
with `t = 4G` (units `n_E/(4 kappa)`), `u in {0, 3/10, 1/2, 3/4, 33/40, 7/8,
1, 2}`. The pencil `p S_0 + M` splits into 64 blocks of 30; every block
determinant has degree 30 and is even in `p`. Per block and per sign of the
root:

| u | mult at `198 - 264u` | at `198 - 240u` (trace) | at `210 - 240u` |
|---|---|---|---|
| 0 | 3 (two-valued: same root) | 3 | 8 |
| 3/10, 1/2, 1, 2 | 2 | 0 | 8 |
| 3/4 | 6 (root 0, counted once) | 0 | 8 |
| 33/40 | 2 | 0 (root 0) | 8 |
| 7/8 | 2 | **1** | 16 (root 0, counted once) |

Totals as values of `cs P.P`: 256 at `mu_H^2`, 1024 at `mu_9^2`, 384 at zero
when `u = 3/4`. **New relative to the exploration:** at `u = 7/8` (where
`mu_9 = 0`) the trace value `mu_tr^2` IS a root, simple in every block. The
complexified statement does not depend on the real form; it was computed in
one real form only.

### 3.5 Sign table [exact bookkeeping, B4]

All zeros are at `u > 0`, i.e. `K L > 0`. `K` is defined against the base
metric as signed. The quadric `eta(x,x) + w^2/K = 1/K` has ambient form
`eta (+) sign(K)` (the hyperquadric fact, standard, used as chart 2 in
phase678: **[inherited]**).

| total signature (L > 0) | base signs | K > 0 | K < 0 |
|---|---|---|---|
| (7,7) | (+,-,-,-) | so(2,3)-type base, zeros exist | so(1,4)-type base, none |
| (9,5) | (-,+,+,+) | so(1,4)-type base, zeros exist | so(2,3)-type base, none |
| (13,1) | (+,+,+,+) | sphere, zeros exist | so(1,4)-type (hyperbolic) base, none |

### 3.6 Chirally projected member [exact, B5]

With `tau_a = 4 G_a` and the form of the moved factor inherited from
phase673 D5, `w_H = 3 tau_H^2 + tau_tr^2 + 9 tau_9^2` etc. give the three
quadratics of section 0, discriminants `-12845952`, `-15116544`,
`-15116544`, minima `22302/43`, `6561/10`, `6561/10`.

## 4. The reduced system (checks C1-C11, D1-D7)

### 4.1 Dimensions and blocks [exact]

* `dim Hom_H(4, V) = 6 + 6 = 12` for both Clifford signs (C4);
  `dim Hom_H(16, V) = 12 + 18 + 18 = 48` (C5; the 16 is the kernel of the
  gamma-trace in `4 (x) 5`, and restricts to `H` as
  `(1,1/2) + (1/2,1) + (1/2,0) + (0,1/2)`). The largest entry of the
  verified integer highest-weight vectors is 4.
* Closure and invertibility of `S_I` on the 12-dimensional space; `C`
  restricted to the five slice legs gives the same reduced matrix as `C` on
  all fourteen (C6). Both invariant bilinear forms (`eps_C = +-1`) give the
  same blocks.
* Blocks (C7, C8): section 0 item 5. The invariants of a block under
  rescaling of the cyclic basis are the products `-3` (connection) and `-4`
  (base term) and the diagonal entries; the displayed forms follow with
  `diag(1, -1/sqrt3, -1/(2 sqrt3))` for `cs = -1` and with
  `(e1, e3~/(2 sqrt3), -i e2~/sqrt3)` for `cs = +1`, verified in
  `Q(i, sqrt3)` arithmetic.

### 4.2 Recorded Clifford sign [proved, C9; exact, C10]

With `G = diag(1,3,12)` on each cyclic block, `G X + X^dagger G = 0` for
`X = C+1, M0, M1, B` (exact). For real `eps` and `u >= 0` the generator
`N = (C+1) + eps (M0 - u M1) - sqrt(u) B` is a real combination, so
`(Phi^dagger G Phi)' = 0`: `|A|^2 e^{2 tau}` stays between two positive
multiples of a constant and the integral over `tau` diverges at both ends for
every non-zero solution. Characteristic polynomial of `C+1`:
`x^4 (x^2+3)^4`.

Next harmonic: on the highest-weight spaces of the two new `H`-types (18
dimensions each) the square-free part of the characteristic polynomial of
`C+1` is `x (x^2+3)(x^4 + (17/3) x^2 - 113/12)`, with a sign change on
`(9/8, 19/16)`. A real non-zero eigenvalue excludes an invariant definite
form. **[not done]**: the base term of the 48-dimensional system, its block
structure (exploration, float: two blocks of 24) and its end counts
(exploration, float: balanced for `cs = -1`).

### 4.3 Other Clifford sign: ends, the matching function, the cone lemma

**Regular end** `tau -> +infinity` (D1, exact): for the block `sigma = +1`
the constant part of the generator has eigenvalues `105 eps` and the roots of
`x^2 + 6 eps x + 3 - 10395 eps^2`, discriminant `4((102 eps)^2 - 3)`.
`eps_c^2 = 3/10404 > 64/363609 = (8/603)^2`. Two decaying solutions exist
for `0 < eps < eps_*`, `eps_*^2 = 1/3465`, one for `eps > eps_*`
(`eps_c^2 < eps_*^2`; between the two values both exponents are real and
negative).

**Irregular end** `tau -> -infinity` (`u -> infinity`): the diagonal
`eps u (-132, 120, -120)` dominates; one solution decays (D2).

**Mirror** (D3, exact): `C+1` and `B` are antisymmetric in the real form and
the link is diagonal and odd in `sigma`, so `-N1(eps)^T = N1(-eps)`: the
adjoint system of a block is the mirror block.

**Matching function.** Let `Psi` be the solution of the adjoint system with
exponent `210 eps` at `z = sqrt u = 0` (unique up to scale: the other two
exponents never differ from it by an integer, because
`(n + 12 eps)(n + 420 eps) + 12 > 0`). In the variable `z` the adjoint system
is `z Y' = (A0 + z A1 + z^2 A2) Y` with constant matrices, so
`Psi = z^(210 eps) x (entire series)`. `Delta(eps) := Psi . Phi_-` is
independent of `tau`, where `Phi_-` is the solution decaying at the irregular
end. `Delta = 0` iff `Phi_-` has no component on the growing solution at the
regular end, i.e. iff the block `sigma = +1` has a solution square-integrable
at both ends; and then `Psi` itself is such a solution of the mirror block.
So at a zero all four blocks have one.

**Cone lemma [proved].** Write `Phi = (x, y, w)`, `V1 = x^2 + w^2`,
`m(u) = eps (120u - 105)`, `g(u) = sqrt(3 + 4u)`. From the system,
`V1'/2 <= -m V1 + g |y| sqrt(V1)` and `(y^2)'/2 >= m y^2 - g |y| sqrt(V1)`
(using `132u - 99 >= 120u - 105` and Cauchy-Schwarz on `r3 x - 2 sqrt(u) w`).
Let `kappa <= 1` with `g(u) <= kappa m(u)` for all `u >= u1` (it suffices at
`u1`, since `g/m` decreases for `u > 7/8`). Then (i) the cone
`V1 <= kappa^2 y^2` is invariant forward in `tau` on `u >= u1`: on its
boundary `(V1 - kappa^2 y^2)'/2 <= kappa y^2 (g (1 + kappa^2) - 2 m kappa)
< 0`; (ii) outside the cone `V1'/2 <= -(m - g/kappa) V1 <= 0`, so `V1` does
not decrease backward in `tau` and a solution that is outside the cone at
`u1` stays outside and does not decay; (iii) a solution inside the cone for
all earlier `tau` has `(y^2)'/2 >= (m - g kappa) y^2`, so it decays like
`exp(-c u)`; existence of one such solution follows from compactness of
directions, uniqueness from (ii) applied to a combination with `y(u1) = 0`.
Hence `Phi_-(u1) = (x, 1, w)` with `x^2 + w^2 <= kappa^2`, and
`sign Delta = sign psi_2(u1)` whenever
`psi_2^2 > kappa^2 (psi_1^2 + psi_3^2)`.

**Certification [certified, D4, D5, D6].** The entire series is summed at
`z1 = sqrt(u1)` (an integer) in fixed-point interval arithmetic with outward
rounding (1646 bits for the first matching radius, 2010 for the second); the
tail is bounded by `2 max(||t_n||, ||t_(n-1)||)` once
`2 (n + 1 + 420 eps + 6)(4 z1 + 264 eps z1^2) <= (n+1)^2`. Results:

* the sign of `Delta` is certified at all 343 grid points
  `1/eps = 58.87 + k` (from just below `eps_*`), and changes in exactly six
  cells;
* in each cell a zero is located (false position with the Illinois
  modification on the midpoint of the enclosure) and the sign change is
  certified between the two rational points `r -+ 10^-34`, `r` the located
  value rounded to 34 decimals; table in section 0;
* margins: `psi_2^2 / (kappa^2 (psi_1^2 + psi_3^2))` between `10^3.0` and
  `10^4.5` (this ratio is a property of the dominant direction, it does not
  grow with precision); `|psi_2|` exceeds the width of its enclosure by a
  factor `2^941` or more; `kappa^2` between 0.008 and 0.063;
* at a second matching radius (`z1` = 13, 18, 22, 25, 28, 31 instead of 11,
  14, 17, 20, 22, 24) the same signs are certified at the same twelve points;
* the centres agree with the exploration's float values (obtained by
  shooting from the irregular end, an independent method) to better than
  `1e-11`.

What is certified: a sign change of `Delta` between the two ends of each
interval. That a zero lies inside uses continuity of `Delta` in `eps`
(`Psi(z1; eps)` is a uniformly convergent series of rational functions of
`eps`; the decaying direction depends continuously on parameters by the
uniform contraction of (i)-(iii)) **[argued]**. **Not certified:** that each
interval holds exactly one zero, and that no zero lies strictly inside a grid
cell without a sign change (a pair of zeros). **Not examined:** `eps` below
`1/400.87` (the exploration lists seven more values, float).

**Weights [float, D7].** One step size, fourth-order steps, start at large
`u` on the second axis. Fractions in `0.5 < u < 1.2`: 0.0512, 0.0284,
0.0199, 0.0163, 0.0138, 0.0120 (the exploration's four printed digits are
reproduced); 15 % to 82 % of the weight sits in the far tail `u < e^-9`.

**`K L < 0` [exact signs on a formal continuation, D2].** Replacing `u` by
`-|u|` in the reduced system (not derived from a harmonic analysis over the
corresponding base) the counts at `eps = 1/200` are (2,2) and (1,1): two
blocks carry a both-ends solution although the link has no zero. Square-
integrability is decided by the end counts, not by the sign change.

### 4.4 Chirally projected member [exact, C11]

Reduced link matrices `M0c`, `M1c` have rank 6, squares and mutual products
zero; the characteristic polynomial of `C + 1 + eps M0c` equals
`x^4 (x^2+3)^4` at 13 values of `eps` (its coefficients have degree at most
12 in `eps`), for both Clifford signs. The displacement
`(1 + Omega^) G_a gamma_a` is inherited from phase678 item 4.

## 5. Off the slice (checks E1, E2)

Input **[inherited, proved in phase678 item 3]**: the Ricci tensor at the
fibre point `diag(d_i)`. With `d_i = s eta_i exp(h_i)`, `sum h_i = 0`,
`S2 = tr h^2`, exact second-order series (own truncated series arithmetic,
coefficients polynomials in `u`):

    R        = -10 + 12u + u (3/2 - 4u) S2
    mu_tr    = 99/2 - 60u + 5u (4u - 3/2) S2
    mu_diag  = 105/2 - 60u + 5u (4u - 3/2) S2
    mu_(ij)  = mu_diag - 2u^2 (h_i - h_j)^2
    mu_H,i   = 99/2 - 66u + 6u h_i - 3u h_i^2 + 2u^2 (4 h_i^2 + S2) + 5u (4u - 3/2) S2

The coefficient `5u(4u - 3/2)` equals `45/8`, `297/40`, `35/4` at the three
zeros (positive). The horizontal legs split at FIRST order (`6u h_i`,
`9/2 h_i` at `u = 3/4`).

Extension from the three diagonal directions to all nine **[argued]**: the
scalar curvature and the Ricci eigenvalue of the trace leg are smooth
functions on the fibre invariant under the isotropy group of the slice point,
which acts on the nine traceless shape directions by an absolutely
irreducible representation; an invariant quadratic form there is a multiple
of `tr h^2`, and the multiple is fixed on the diagonal directions. (In
Lorentzian signature not every shape is diagonalisable, which is why the
argument goes through the Hessian and not through orbits.) `tr h^2` has
signature (6,3) in (7,7) and (9,5), (9,0) over the sphere **[exact]**. So
over a Lorentzian base the transverse quadratic form of the scalar-type legs
is indefinite. **[inferred]**: no normalisable transverse profile is expected
there (the pattern of phase657 sections 3-5). No transverse operator was
written down or solved.

## 6. Approximations, and what each drops

1. **Plain link at leading order in `1/kappa`** (phase673): drops
   `O(1/kappa^2)`. The range `kappa >= 603/8` (phase671) excludes `eps_c`,
   `eps_*` and `eps_1`.
2. **Slice truncation**: drops the derivatives along the nine shape
   directions and all dependence of the section on the shape. It is not a
   consistent truncation **[argued]**: the symbols of the nine dropped legs
   are of the same order as the terms kept, and the link itself has a
   first-order term `6u h_i` off the slice (section 5), so the slice is not a
   stationary locus of the coefficients. Nothing here bounds the error.
3. **One harmonic at a time**: lowest harmonic throughout; of the next one
   only the dimension and the connection term.
4. **Round base for the reduction**: the ordinary system was derived by
   compact harmonic analysis over the sphere (total signature (13,1)). Its
   use for `K L < 0` is a formal continuation. No reduction was carried out
   over a Lorentzian base.
5. **Frozen shells** (C3): momentum formal, coefficients frozen, as in
   phase673.
6. **Normalisability** means square-integrability in `tau` of
   `|A|^2 e^{2 tau}`; for `cs = +1` with the invariant form of 4.2. No
   self-adjointness question is addressed.

## 7. What is inherited

* phase673: the definition of the operator; `mu_j = sum t - 2 t_j` (E1);
  the form of the moved factor of the projected member (D5); the block
  mechanism (re-implemented and verified, not linked).
* phase678: the Ricci tensor on the slice (re-derived here by another
  route) and OFF the slice (used as input, not re-derived); the displacement
  of the projected member; the scalar operator along `tau` (orientation
  only); the hyperquadric chart.
* phase671: the range `kappa >= 603/8`.
* The exploration: the adapted frame, the harmonic ansatz, the form of the
  reduced equation. The steps are re-argued in sections 1 and 3.1; the
  machine checks behind them are A2, A3, A5, C1, C6. The factor `sqrt u` of
  the base term and the factor `-1/2` of the trace leg are argued, not
  machine-checked (a sign change of `B` or of the off-diagonal part of `C+1`
  is a change of basis and alters nothing).

## 8. Failures and redefinitions while porting

1. Build 1: an unreachable-code error on a constant test of the modulus;
   rewritten.
2. Run 1 (first try): the shell wrapper asked for a timing binary that does
   not exist on this machine; nothing ran. Timing and memory are reported by
   the program itself.
3. Run 1: check C3 FAILED. Expected multiplicity 0 of the trace value at
   `u = 7/8`; found 1 in every block. This is a fact about the pencil, not a
   defect: the check was REDEFINED to assert multiplicity 1 there and 0 at
   five generic samples, four samples were added (`3/10`, `33/40`, `1`, `2`),
   and the wording "the trace value is not a root for `u != 0`" was
   withdrawn. The other three samples of run 1 came out as predicted.
4. Run 1: crashed after D1 on a dictionary key (a fraction written
   unreduced). Fixed. Checks D2 onward first ran in run 2 and all passed.
5. After run 2 the dominance margins of D5 looked small (`10^3` to `10^5`);
   the working precision was raised by 580 bits to see whether rounding
   limited them. They did not move: the ratio is a property of the dominant
   direction (section 4.3). The higher precision was kept; a diagnostic of
   the enclosure width was added.
6. A result key of the JSON output was renamed for word hygiene, and the
   check ids D5/D6 with it; a comparison of the six values with `8/603` was
   added to D6 after run 4 (it passed at once).
7. No check other than C3 was weakened or redefined. The copied exploration
   scripts needed no edit for word hygiene.

## 9. Disagreements with the exploration

1. **Change of regime at `eps_*`, not `eps_c`** (exact). The exploration's
   report says that for `|eps| > eps_c` two blocks carry a both-ends solution
   for every `eps`. The counts change at `eps_* = 1/sqrt(3465) = 0.0169883`,
   where the product of the paired exponents changes sign;
   `eps_c = 0.0169809` is where the pair turns real. The window is 0.04 %
   wide; both lie above `8/603`.
2. **Four solutions at each `eps_k`, not two.** The exploration's
   12-dimensional float cross-check shows two small singular values. By the
   mirror identity there are four. Probable reason for the float result
   **[inferred]**: in the mirror blocks the both-ends solution is the
   recessive member of a two-dimensional subspace propagated over a long
   range and is lost below rounding.
3. **The bracket formula is not a curvature tensor** (exact; the
   exploration's own log shows the Bianchi defect but its library names the
   function as the Riemann tensor).
4. **Trace shell at `u = 7/8`** (exact; absent from the exploration's
   truncated printout).
5. **`eps_1` lies outside `8/603`** (exact; the exploration notes this only
   for `eps_c`).
6. No disagreement in any number: leg values, quadratics, block entries,
   exponents, six values of the discrete set (to all 12 printed digits),
   weight fractions (4 digits), off-slice expansions, signatures.

Not re-established (stay the exploration's float statements): the wall-type
solutions for `|eps| > eps_*` and their peak position; the Weber-type
explanation and the limit spacing 60 of `1/eps_k` (observed differences here:
58.07, 57.86, 59.04, 59.49, 59.68); values of the discrete set beyond the
sixth; everything about the 48-dimensional system except its dimension and
the real eigenvalue of `C+1`; the irregular end's Poincare rank.

## 10. Expectations against results

`predictions_before_run.txt` was written after reading the exploration and
before the first build.

| item | expected | result |
|---|---|---|
| P-a change of counts at `1/3465` | 95 % | confirmed |
| P-b four solutions per `eps_k` | 80 % | confirmed (exact identity) |
| P-c Bianchi fails for `K != 0` | 90 % | confirmed |
| leg values, zeros | 97 % | confirmed |
| shells, all four first samples as listed | 75 % | WRONG at `u = 7/8`: trace multiplicity 1, not 0; the count 6 at `u = 3/4` was right |
| Ricci at other fibre parameters | 85 % | confirmed |
| dimensions 12 and 48 | 85 % | confirmed |
| block relations and sign pattern | 80 % | confirmed |
| invariant form `diag(1,3,12)` | 85 % | confirmed |
| next harmonic: factor `12x^4 + 68x^2 - 113` | 60 % | confirmed exactly |
| six values to the exploration's digits | 90 % | confirmed |
| certified enclosures of width 2e-34 | 65 % | obtained |
| exactly six sign changes on the grid | 85 % | confirmed |
| projected member | 85 % | confirmed |
| off-slice | 95 % | confirmed |
| controls fail | 95 % | confirmed |
| run time 2 to 5 minutes, below 3 GiB | - | 23 s, 0.45 GiB |

The exploration's own expectations (`exploration_scripts/
expectations_before_run.txt`) are its record, not re-scored here.

## 11. Files

* `Program.cs` (checks, verdict, output), `Num.cs` (exact number types),
  `Geo.cs` (frame, Koszul map, Ricci), `Ferm.cs` (operator, arithmetic modulo
  the prime), `Reduce.cs` (harmonic reduction), `Shell.cs` (frozen blocks),
  `Ode.cs` (interval series, certification, float profile), `OffSlice.cs`.
* `predictions_before_run.txt`.
* `exploration_scripts/`: the exploration's sixteen Python scripts and its
  expectations file, copied unchanged; not run by this study. Its pickles,
  its `.npy` file and its logs were not copied.
* `output/`: the two JSON files.
* Non-code inputs read by the program: none.

## 12. What an independent verifier should re-derive first

1. **The reduced equation itself** (section 1): the factor `sqrt u` and the
   sign conventions of the base term, the factor `-1/2` of the trace leg, and
   above all whether dropping the nine shape derivatives leaves anything
   meaningful. Everything in section 4 is a statement about that truncated
   system.
2. **The cone lemma** (4.3) by hand, and the tail bound of the series. The
   certified enclosures rest on these two pieces of pencil work.
3. **The mirror identity and the count of four** (D3), since it contradicts
   the exploration's float cross-check: integrate a mirror block from the
   regular end towards large `u` at `eps_1` in high precision and watch the
   second component.
4. **`eps_*` against `eps_c`**: two lines of algebra on
   `x^2 + 6 eps x + 3 - 10395 eps^2`.
5. **The trace shell at `u = 7/8`**: an independent determinant of the
   frozen pencil in signature (7,7) with phase673's own code.
6. **The invariance argument of section 5** for the six off-diagonal shape
   directions: phase678's closed form covers diagonal fibre points only.
7. The highest-weight route to `Hom_H`: a direct null-space computation of
   `rho(h) A - A pi(h)` at one generator pair would test the weight
   conventions independently.
