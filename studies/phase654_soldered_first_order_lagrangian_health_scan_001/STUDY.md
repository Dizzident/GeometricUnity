# Phase654 — soldered branch: quadratic health scan of the draft's first-order Lagrangian

**Status of this document.** An exploration of one branch of the April 2021
draft (fibre = space of metrics, nothing internal independent of
four-dimensional geometry), under the explicitly listed choices of section 2.
It is not the author's theory, it is not a prediction, and no number here is
compared with any measurement. Every number is a property of the stated
construction at quadratic order around the stated background, in arbitrary
units. `promotedPhysicalMassClaimCount = 0`. Not wired into the generator,
traversal, package or integrity surfaces; writes only inside its own directory.

Labels: **[proved]** short argument given here; **[computed]** exact rational
computation ("full" or the sample is stated); **[recalled]**; **[inferred]**;
**[unresolved]**.

Run:

```
cd studies/phase654_soldered_first_order_lagrangian_health_scan_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase654_soldered_first_order_lagrangian_health_scan_001/Phase654SolderedFirstOrderLagrangianHealthScan.csproj
```

About 46 s on 4 threads; 24/24 checks. Outputs:
`output/soldered_first_order_lagrangian_health_scan.json` (all tables) and
`..._summary.json`. Linked read-only: phase632 `Core.cs` (operator family),
phase633 `Exact.cs` (rationals), phase636 `Engine.cs`, `Exact.cs` (pairing
signs, inertia and kernel-residue routines), phase637 `Alg.cs`, `Model.cs`
(first-order gravity control), phase652 `Geometry.cs` (fibre metric).

## 0. Short answer

**The health region is empty in every reading, for every member of the
operator family, every real kappa and every lambda > 1/4. Health selects
nothing.** Not even the Einstein-type member is healthy, and plain first-order
gravity is not a point of the family in this setting.

* As posed (displacement valued in the spin algebra, readings R1 and R2) the
  question is degenerate: the first-order Lagrangian vanishes identically at
  quadratic order for the whole family (a parity property of the operators).
* On the nearest well-defined settings (algebra degrees 1 + 2, and all of the
  draft's algebra) every member fails, and the first failure is always the
  same: the metric fluctuation has no quadratic term of its own, so after the
  displacement field is eliminated its helicity-2 part is a **double root at
  the null cone with a Jordan chain of length 2**, never a simple root with
  residue (2,0). In addition residues of both signs occur on every shell
  family, and on degrees 1 + 2 every finite shell lies at xi^2 < 0.

## 1. Setting, from the draft

* Fields (draft section 6-7): omega = (eps, displacement) in the inhomogeneous
  gauge group; A = A_0 + displacement, B = A_0 + eps^-1 d_0 eps (eq. 6.22);
  augmented torsion T = displacement - eps^-1 d_0 eps (eq. 9.4, item 2).
* First-order action (eq. 9.4):
  `I = < T , *( O(F_B + (1/2) d_B T + (1/3)[T,T]) + (kappa/2) T ) >`,
  with O the contraction operator of eq. 9.2-9.3 and kappa the draft's kappa_1.
* Quadratic order around A_0 flat, eps = 1, T = 0, with the metric fluctuation
  h entering through the induced curvature F_B = F_{A_0}(g):

  `L2 = (1/2) g(T, O(dT)) + g(T, O(Riem_lin(h))) + (kappa/2) g(T,T)`.

  eps enters only through T (it is the gauge direction of the tilted gauge
  group), so fixing eps = 1 leaves T = displacement. There is **no h-h term**:
  every other term is already quadratic in T. **[proved]**
* Pairing: (metric on form legs) x (-Re Tr on the algebra), the phase632/636
  convention; the algebra basis is the real basis f_J of u(64,64).
* Soldering: tangent axes (1,3); normal axes = a rational G_lambda-orthonormal
  basis of Sym^2 (six positive, three negative traceless tensors, and the
  trace direction, negative for lambda > 1/4). The so(1,3) action on
  tangent + Sym^2 is a homomorphism into so(7,7) **[computed, 15 commutators]**.
  The linearised induced curvature is `R_{mu nu}^{ab} (J_ab + rho(J_ab))`.
* Momentum-space symbol: first-order terms give a Hermitian matrix i A(xi);
  multiplying the odd-degree components and h by i makes the whole pencil
  P(xi) real symmetric (a unitary congruence; inertias unchanged). Only the
  antisymmetric part of g(T, O(xi ^ T')) enters; the symmetric part is a total
  derivative.

## 2. Choices made beyond the draft

C1 the action of eq. 9.4 is taken as fundamental; the relations 9.7-9.10 are
**not** assumed (phase632 found they do not follow from an action at cubic
order; nothing here uses them). C2 eps gauge-fixed to the identity. C3 forms
are restricted to X along the canonical section; the 14D operator acts on the
pushed-forward form and the tangent legs of the output are kept. C4 the
connection on the pulled-back chimeric bundle is Levi-Civita on the tangent
part plus the induced connection on Sym^2; the alternative (Levi-Civita
connection of a metric on Y, with tangent-normal components of size 1/L on the
section) is not used. C5 background: flat X, T = 0. C6 operator: any real
combination of the 20 phase632 base operators (16-dimensional span) at
eps = identity. C7 algebra of the displacement: readings R1-R4 below. C8 fibre
metric G_lambda, lambda > 1/4. C9 kappa real; kappa != 0 scaled to 1 (it sets
the unit of xi^2; member coefficients scale xi^2 by the inverse square) and
kappa = 0 separately. C10 Hodge stars and frames are background at this order.
C11 health criteria, fixed before the run: off-shell kernel exactly 4; no
spacelike or non-real roots in u = xi^2; residues of one sign; no Jordan
chains; null cone = exactly helicity +-2 with residue (2,0).

## 3. Method

For a pencil P(xi) of degree <= 2: restriction to the line
xi(u) = ((u+1)/2, 0, 0, (u-1)/2), which has xi^2 = u for every rational u
(timelike, null and spacelike covectors on one footing; Lorentz covariance of
the pencil is checked, so roots depend on u only). Per connected component:
generic kernel; reduced characteristic polynomial (gcd of determinants of
maximal principal minors, by exact interpolation); square-free factorisation,
rational roots, Sturm counts for the rest; on each rational shell the kernel,
the residue form dP/du on it (inertia; cross-checked with the linked phase636
routine and with the change of inertia of P(u) across the shell), the number
of Jordan chains of length >= 2 (zero count of the residue form minus generic
kernel) and >= 3 (block-Toeplitz kernels), and helicities (weights of the
soldered rotation about the spatial direction of xi on kernel modulo radical).
Irrational shells: sign by Sturm, residue signature by the inertia jump.
All arithmetic is exact (rationals / big integers).

## 4. Results

### 4.1 Family

20 base operators, span 16 (phase632). Effective dimension = rank of the map
member -> quadratic action **[computed, full]**:

| reading | fields | effective dimension |
|---|---|---|
| R1: soldered Lorentz image only | 24 + 10 | 0 |
| R2: spin(7,7) | 364 + 10 | 0 |
| R3a: tangent degree-1 + soldered Lorentz image | 40 + 10 | 4 |
| R3b: degrees 1 + 2 | 420 + 10 | 4 |
| R4: all of u(64,64) (kinetic forms, all 2048 blocks) | 65536 + 10 | 14 |

The Einstein-type contraction is a point of the family: member E3A applied to
the induced curvature gives 1/2 x (linearised Einstein tensor) in the tangent
degree-1 slot, symmetric and conserved **[computed]**.

### 4.2 R1 and R2: the question as posed is degenerate

Every base operator maps (two-form) x (algebra degree k) to (one-form) x
(algebra degree of opposite parity), and the pairing is diagonal in the
degree **[proved; computed: 0 non-zero entries of the kinetic form and of the
coupling over all 20 operators on the 364-component space]**. So for a
displacement valued in the spin algebra L2 = (kappa/2) g(T,T): no shell at
all, h entirely undetermined (kernel 10, not 4). **Empty, at the first
criterion.** This is exact and holds for every member, kappa and lambda.

The nearest well-defined question needs odd-degree components of the algebra;
the draft's own ad is u(64,64) (R4). R3a/R3b are the smallest truncations on
which the Lagrangian is non-zero (degrees 1 + 2 is a Lie subalgebra but is not
closed under O; it is a truncation, not a consistent reduction).

### 4.3 lambda

lambda drops out **[proved + computed]**: the form on traceless tensors does
not contain lambda, the trace direction is Lorentz-invariant and orthogonal,
its normalisation never enters. Checked at lambda = 3/10, 1/2, 1, 2, 37/29.

### 4.4 Why no member can be healthy

* **kappa != 0 [proved; computed in R3a/R3b for 568 scanned + 28 named
  members, in R4 for 15 members].** (a) det of the T-block is a polynomial in
  u (covariance), equal to det(kappa G) != 0 at xi = 0, hence non-zero on the
  whole null cone: no massless T shell. (b) The null-cone structure is
  therefore that of S(u) = -E^T K^-1 E on h (10 x 10), E quadratic in xi. On a
  transverse-traceless h every term of S(u) h contains at least four
  covectors contracted among themselves (giving u) or with h (giving O(u) on
  the line), and no epsilon-tensor term survives with a single vector, so
  S(u) h = O(u^2): a root vector of order >= 2. Either that direction is in
  the off-shell kernel (kernel > 4) or it is a Jordan chain of length >= 2.
  Observed, identically for **every** member with non-zero coupling in R3a,
  R3b and R4: off-shell kernel 4; null-cone kernel 9 = 4 gauge + 2 simple
  states of helicity +-1 (residue (2,0) or (0,2)) + 3 Jordan chains of length
  exactly 2 (helicity 0 and +-2). The simple (2,0) states are *not* spin-2.
* **kappa = 0 [proved; computed].** The pencil is odd under the algebra-degree
  grading (T_even -> -T_even is a congruence P -> -P preserving kernels), so
  every residue form has inertia (p,p,z); a (2,0) is impossible. Observed: all
  roots on the null cone, off-shell kernel >= 18 (R3a).

### 4.5 Further failures, per reading (kappa = 1)

* R3a/R3b scan: integer grid {-2..2}^4 (projective, 272 points) + 12 random
  rational points, each for both readings: 0 healthy of 568. **Every finite
  shell of every member is at xi^2 < 0** (1010 and 1486 shells; 0 timelike, 0
  non-real) and every member has residues of both signs **[computed]**. Cause
  **[inferred]**: the trace form gives degree-1 and degree-2 elements the
  opposite relative sign to a metric-induced form, which turns each
  first-order massive pair into a spacelike shell for real kappa.
* Example, member E3A: R3b shells u = -1/4 (residue (2,1), helicities 0,+-1)
  and u = -1/8 (residue (1,2)); R3a the same times 7 (-7/4, -7/8; the factor
  7 = 1 + 6 is the index of the soldered Lorentz image). Ratio 2 in both.
  Other members have other shell sets (e.g. the eq-9.3 two-term reading CCA:
  -1, -1/2, -1/3, -1/5, -1/6, -4/3 on R3b).
* Eliminating the 24 connection-like components exactly (Schur complement)
  gives a second-order pencil on 16 + 10 fields with the same shells, kernels
  and residues **[computed, two members]**; its off-shell inertia is
  indefinite ((12,10,4) timelike, (10,12,4) spacelike).
* R4, the 1948 blocks of 32 not coupled to h, 17 members **[computed, full
  blocks]**: every member with propagating content has residues of both signs
  in nearly equal numbers (e.g. 7308 : 7302). Random combinations also have
  non-real roots. The principal-variational family (alpha + beta Omega) E3A
  has exactly three shells u = -1/(4D), -1/(8D), -1/(16D), D = alpha^2 -
  beta^2 (state counts 8 : 6 : 1 x 974): spacelike for |alpha| > |beta|,
  timelike for |beta| > |alpha|, nothing propagating at alpha = +-beta; no
  Jordan chains or non-real roots; both signs on every shell. The ratios
  4 : 2 : 1 are rigid inside that family **[computed at 6 members; closed form
  read off the first runs]** but belong to an unhealthy member and are not an
  output. Whether *every* member has both signs in these blocks is
  **[unresolved]** (not needed: 4.4 already excludes every member).

### 4.6 Answers to the questions

(a) Health region: empty in R1, R2, R3a, R3b, R4. (b) No healthy member, so
no content list and no ratio. (c) The Einstein-type member is not healthy
either; nothing survives, including plain first-order gravity, which is not a
point of the family here (no frame field, and no connection-connection term
at T = 0). Dependence on phase652's seven choices: lambda none; L, the
horizontal distribution off the section and tautological-versus-frozen do not
enter at this order; signs fixed to (1,3)+(6,4); the 14D Lagrangian is here
the draft's first-order one; restriction-then-variation applies (C3).

## 5. Controls (same analyser)

| control | off-shell kernel | result |
|---|---|---|
| first-order gravity, linked phase637 model | 10 = 6 + 4 | null cone only, residue (2,0), simple; (0,2) with the sign reversed |
| second-order linearised gravity | 4 | null cone (2,0), helicity +-2 |
| auxiliary-field form of a curvature-squared system | 4 | null cone (2,0) plus shell u = 3 with residue (0,5), one spin-2: **flagged** |
| first-order massive vector | 0 | one shell u = 2, residue (3,0); (0,3) reversed |

The linked phase636 kernel-residue routine gives the same inertias on the
control shells and on the full R3b pencil.

## 6. Honesty

* Quadratic order only, flat background, classical. The action is taken as
  fundamental; phase632's cubic-order finding concerns the draft's written
  equations and is neither used nor contradicted.
* Generic versus distinctive. The decisive failure is **generic**: any action
  `<T, O(F)> + kappa <T,T>` expanded around T = 0 in which the metric enters
  only through F has no h-h term and a fourth-order effective form for h.
  Distinctive to this construction: the parity property (zero Lagrangian on
  the spin algebra), the relative sign of the trace form between degrees, and
  the shell values.
* The background T = 0 is the task's "trivial displacement". **[unresolved]**
  A background displacement proportional to the tautological one-form (the
  invariant degree-1 element) would make `<T, O(F)>` linear in the curvature,
  i.e. supply a second-order term for h; the draft's own annotation of
  eq. 9.10 reads T as a cosmological-type term, which points that way. That
  background is not flat-space-with-T=0 and was not computed. Likewise choice
  C4: the other connection gives a constant background curvature and a term
  linear in T.
* R3a/R3b are truncations. R4 is restricted to X (C3); the 14D problem was
  not studied. The "every member" statement in R4 rests on the argument of
  4.4 plus 15 computed members, not on a scan of the 14 effective parameters.
* Irrational shells: multiplicity is read from the reduced determinant and
  the signature from the inertia jump; kernels there are not computed.

## 7. Predictions (file written before any code)

Held: P1 (parity, R1/R2 empty), P2 (lambda), P3 (no simple spin-2; empty
everywhere), P6, P8, P9, P10. P4: structure held, both guessed numbers wrong
(4, not 3, on degrees 1 + 2; 14, not about 8, on all degrees). P5 partly
refuted: both signs occur, but at xi^2 < 0, and 16 : 14 of 30 states, not
18 : 12. P7 held and understated: that every finite shell on degrees 1 + 2 is
spacelike was not predicted.

## 8. Failures and redefinitions before the final run

1. Analyser crash: the symmetry test read entries not yet assigned. Fixed.
2. Check C5 first expected a kernel of 6 for first-order gravity; the linked
   routine reports 12. The analyser was summing only components with a rank
   drop; the reported kernel now includes the generic kernel of the others.
   Reporting convention only; no inertia changed.
3. Two build errors and a crash from using square-matrix helpers on
   rectangular matrices.
4. The criterion "massless (2,0)" was tightened to require helicity +-2 after
   the first run showed simple (2,0) states of helicity +-1. No verdict
   depended on it (those members already fail on Jordan chains).
5. The first attempt at the R4 h sector (dense analysis of the connected
   component, up to 2240 components) did not finish. Replaced by exact
   elimination of T (10 x 10 Taylor coefficients), validated against the full
   analyser on R3b (check F4). A partial-block development run of the first
   attempt printed numbers for a truncated block set; they are not results.
6. Irrational shells were first listed once per component; relabelled.

## 9. What an independent verifier should re-derive first

The parity statement (4.2); the null-cone structure "9 = 4 + 2 + 3 chains"
for member E3A on R3a (50 fields); the sign of the shells (xi^2 < 0), which
depends on the relative sign of the trace form between algebra degrees 1 and
2 and on the factor i convention of section 1; and the argument of 4.4(b).
