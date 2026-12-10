# Phase650: boson-sector spectrum and relation count audit

## Scope and status of the object studied

This study concerns **our construction "in the spirit of the draft"** (the completion built in
phases 640-647), **not the author's theory**. Everything here is tree level, exact rational
arithmetic, abstract units. No measured value appears anywhere; no state of the construction is
identified with an observed particle; nothing here is a validated prediction.
`promotedPhysicalMassClaimCount = 0`.

Labels such as W, Z, W_R, Z', X, P1, P5 are names for multiplets of the construction, chosen by
their quantum numbers under the unbroken algebra. They are not identifications.

Question: once the vacuum is fixed stage by stage, how many independent vector and scalar
mass-squared values are there (N), how many independent parameters do they depend on (r, the exact
Jacobian rank), and what are the N - r forced relations? Which of them are pure group theory,
which need the minimal order-parameter content, and which are artefacts of an explicit family?

## Conventions

L = -1/4 kappa(F,F) + (f^2/8) tr(M^-1 DM M^-1 DM) + sum 1/2 |D w|^2 - V, with
kappa(X,Y) = tr(X^T Y)/g^2 block by block: so(6) (g4), su(2)_L (gL), su(2)_R (gR), non-compact
part p (gp). "Single coupling" means all four equal. The mass form is
mu(X,Y) = f^2 tr(X_p^T Y_p) + sum <rho(X) vev, rho(Y) vev>, the mass-squared operator kappa^-1 mu.

Stages: A = dressing vacuum only; B = A plus the five-form value v0 (stabiliser
h = su(3)+su(2)_L+u(1)_Y, dimension 12); C = B plus doublet-type values in the
su(3)+u(1)_em-fixed subspace.

Evidence tags: **proved** (argument from representation content, checked by the program),
**computed** (exact computation at random rational points; generic rank = maximum attained),
**recalled** (taken from an earlier phase and re-executed here through linked sources),
**inferred**, **unresolved**.

## Method

- Linked read-only sources: phase632 Core, 633 Exact, 635 Clifford, 638 Kinetic, 639 Common,
  640 Core and Model, 641 Core, StudySetup and StudyVacuum, 643 Alg, 647 Engine (dual numbers,
  exact rank). Phase644 is not linked: it contains nothing reusable for this question. The phase643
  Hessian is a local function inside its program and cannot be linked, so its explicit family is
  rebuilt here on top of the linked phase641 Hessian and checked against the phase643 inertia.
- Vector masses: exact 45 x 45 mass operator, decomposed by the unbroken algebra; observables are
  the power sums of each sector; Jacobians by exact dual-number differentiation at 5 random
  rational points per model.
- Scalars at stage B: the 252-dimensional five-form is split into 16 real h-types; the Hessian is
  restricted type by type.
- General potential: invariant counts by exact character counting (linked phase641 counter); a
  lower bound on the rank from an explicit enlarged family of 199 quartic invariants.

## Results

### Vectors

| stage | multiplet (h or su(3), charge) | real dim | mass-squared | tag |
|---|---|---|---|---|
| A | (6;2,2) of K, all 24 non-compact | 24 | gp^2 f^2 | proved + computed |
| B | X (3,1,\|Y\|=2/3) | 6 | 1/2 g4^2 \|v0\|^2 | computed |
| B | W_R (1,1,\|Y\|=1) | 2 | 1/2 gR^2 \|v0\|^2 | computed |
| B | Z' (1,1,0) | 1 | (3/2 g4^2 + gR^2) \|v0\|^2 | computed |
| B | P1 (3,2,\|Y\|=1/6) | 12 | gp^2 (f^2 + 1/2 \|v0\|^2) | computed |
| B | P5 (3,2,\|Y\|=5/6) | 12 | gp^2 f^2 | proved + computed |
| C light | W | 2 | gL^2 (D/4 + T/2) | computed |
| C light | Z | 1 | (gL^2 + gY^2)(D/4 + T), 1/gY^2 = (2/3)/g4^2 + 1/gR^2 | computed |

D is the squared norm of the doublet-type values, T that of the triplet-type value in the CL
component. At stage B there is no entry between the 21 compact and the 24 non-compact generators.
P5 receives nothing from v0 because the five-form contains no (3,2,|Y|=5/6).

Stage C, full matrix: rank 36 = 45 - 9, kernel su(3)+u(1)_em, nine distinct nonzero values:
two neutral singlets, two charged singlets, colour triplets of |Q| = 2/3 (two), 1/3 (two),
4/3 (one). For a single coupling g = 1, one real 10 with value t, |v0|^2 = 16 u^2:
neutral pair sum 40u^2 + t^2/2, product 16u^2 t^2; charged pair sum 8u^2 + t^2/2, product
2u^2 t^2; |Q| = 2/3 pair: 8u^2 and f^2 + 8u^2; |Q| = 1/3 pair sum 2f^2 + 8u^2 + t^2/2;
|Q| = 4/3: f^2.

rho-type ratio rho = m_W^2/(m_Z^2 cos^2), cos^2 = gL^2/(gL^2+gY^2), at leading order:
rho = 1 for every doublet-type value (10, B2, B4); rho = (D + 2T)/(D + 4T) with the triplet-type
value, 1/2 for the triplet alone; v0 does not enter; cos^2 = 5/8 at a single coupling (a tree-level
number of the construction at the scale where the couplings are equal, nothing more). Beyond
leading order the ratio is not exactly 1: (delta m_W^2/m_W^2 - delta m_Z^2/m_Z^2) |v0|^2/|phi|^2 =
-23/50 at a single coupling with one real 10 (both shifts negative); with four couplings the
coefficient depends on them (sample -799/2304). The effect is suppressed by |phi|^2/|v0|^2.

### Counts (N observables, r Jacobian rank, N - r relations)

| case | N | r | N - r |
|---|---|---|---|
| A, vectors | 1 | 1 | 0 |
| B, vectors, single coupling | 5 | 2 | 3 |
| B, vectors, four couplings | 5 | 4 | 1 |
| C, vectors, single coupling, one real 10 | 9 | 3 | 6 |
| C, vectors, single coupling, complex 10 | 9 | 4 | 5 |
| C, vectors, single coupling, all fixed-subspace values | 9 | 8 | 1 |
| C, vectors, four couplings, one real 10 | 9 | 6 | 3 |
| C, vectors, four couplings, complex 10 | 9 | 7 | 2 |
| C, vectors, four couplings, all fixed-subspace values | 9 | 9 | 0 |
| B, vectors + scalars, explicit phase641 family, single coupling | 25 | 5 | 20 |
| B, vectors + scalars, explicit phase641 family, four couplings | 25 | 7 | 18 |
| B, scalars only, general quartic potential | 20 | 19 | 1 |

The dressed action does not tie the four gauge normalisations (4 independent K-invariant forms on
the adjoint, phase640 recalled and recounted), so the rows that matter are the four-coupling ones.

### Explicit relations

Class (a) pure group theory, (b) needs minimal order-parameter content or canonical kinetic terms,
(c) artefact of an explicit family or of the single-coupling choice.

- R1 (B, superheavy): m_Z'^2 = 3 m_X^2 + 2 m_WR^2 for arbitrary couplings. Class (b): it holds
  because v0 is the only value breaking K to h. Computed; generic for this breaking chain.
- R2 (B, superheavy): m_X^2 : m_WR^2 : m_Z'^2 = 1 : 1 : 5. Class (c): single coupling.
- R3 (B, superheavy): m_P5^2 = gp^2 f^2 and m_P1^2 - m_P5^2 = 1/2 gp^2 |v0|^2 (= m_X^2 at a single
  coupling). Class (b)/(c): the fixed number needs the canonical normalisation; the four
  two-derivative invariants of type p.p.W.W would make the two values independent.
- R4 (C, light): rho = 1 for doublet-type values. Class (a): the standard doublet statement.
- R5 (C, light): rho = (D + 2T)/(D + 4T). Class (a): the standard triplet statement. The general
  potential has invariants of type W.CL.(doublet)^2 (count 2), so a triplet-type value is induced
  in general and rho = 1 is not protected by the general potential.
- R6 (C, single coupling, one real 10): six relations, e.g. the |Q| = 2/3 pair is
  (m_X^2, m_X^2 + m_43^2), the |Q| = 1/3 pair is (m_43^2 + m_W^2, m_43^2 + m_WR^2),
  m_Z^2 + m_Z'^2 - m_W^2 - m_WR^2 = 4 m_X^2, m_Z^2 m_Z'^2 = 8 m_W^2 m_WR^2,
  2 m_W^2 m_WR^2 = m_X^2 (m_W^2 + m_WR^2 - m_X^2). Class (c) for the fixed numbers.
- R6b (C, four couplings, one real 10): three relations (F1-F3 in the output). Class (b).
  With a complex 10 two relations remain by count; they are not polynomial of weighted degree
  up to 3 in the sector sums and products and were **not extracted in closed form (unresolved)**.
  With all fixed-subspace values there is no relation.
- Single coupling, all fixed-subspace values: one relation, quadratic, given in the output table
  `stageCPolynomialRelationSearch`.
- R7 (B, superheavy scalars): -2 m^2[(6,1)1/3] + 2 m^2[(3,1)4/3] + m^2[(6,1)4/3] - m^2[(1,1)2] = 0
  for every quartic K-invariant potential of the five-form. Class (a)/(b): proved from the two
  relations of the phase641 curvature map and the invariant types, verified on the explicit family.
  The enlarged family reaches rank 19 of 20, so this is the only forced scalar relation at stage B
  (lower bound computed, upper bound proved).
- The 18-20 relations of the explicit phase641 family are class (c).

### Invariant counts (computed by exact character counting)

Adjoint forms 4; forms on p 1; h-invariant forms on p 2. Potential, degree 2/3/4: five-form
8/0/253; one real 10: 2/0/3; two real 10s: 6/0/21; mixed quadratic 2; mixed quartic with one 10:
116 + 43 + 4 (total quartic 419; with two 10s 686). No cubic invariants.

### Robustness and honesty

- Every fixed-number relation among vectors either involves only stage-B (superheavy) states, or
  is the standard doublet/triplet statement for the light pair, or needs the single-coupling
  choice, which the dressed action does not enforce.
- Nothing at the light scale goes beyond the standard doublet statement. The only light-sector
  number specific to the construction is the -23/50 second-order coefficient, which needs the
  single coupling and one real 10 and is suppressed by |phi|^2/|v0|^2.
- Nothing found is distinctive to this construction: the relations follow from the breaking chain
  and the representation content and would hold in any model with the same chain and content.
- Tree level only. No running, no loop corrections, no statement about scales in physical units.
- "No relation" is the result for the most general case studied (four couplings, all values).

## Controls

- Known-answer toys (su(2) doublet, su(2) triplet, su(3) adjoint with two value patterns,
  su(2) x u(1) doublet and Y = 1 triplet): all reproduce the hand values.
- Phase640 split 21 + 24 and form inertia reproduced through linked sources.
- Phase641 parts 1-4 re-executed through linked sources (14/14), stabiliser dimension 12.
- Goldstone counting: orbit dimension = broken generators = rank of the vector mass operator =
  absorbed scalars at every stage: 24, 33, 36.
- Phase643 family: inertia (250,0,12) and (260,0,12) reproduced.

## Predictions

`predictions_before_run.txt` was written before any phase650 code was compiled. All 13 held as
scored. Two caveats: P6 carried a hedge ("r = 8 would not surprise") and P9 explicitly did not
predict whether further scalar relations exist; the answer is that none do.

## Failures before the final run (kept on record)

1. Run 1 (15/18): the su(2)_L generator list was ordered (tau3, tau1, tau2) while the light-sector
   routine assumed (tau1, tau2, tau3). This produced wrong triplet ratios (83/64, 13/10) and a
   wrong second-order coefficient (23/400). Fixed by reordering; the toy control caught it.
2. Run 1: a check asserted that there is no mixed quadratic invariant between the five-form and a
   10. The exact count is 2 (the A1 and A5 components contain a (6;1,1)). The assertion was a
   hand-estimate error and was corrected to the computed value; it was not in the predictions file.
3. Run 3 (18/19): the first enlarged family (bilinear-matrix traces with component projectors
   only) spanned 14 of 34 forms and gave Jacobian rank 10, which decides nothing. The family was
   enlarged with equivariant insertions, the 7 phase641 W quartics, and moment-map and exchange
   quartics (rank 14, then 19). The pass condition was not relaxed; the family was enriched until
   the lower bound met the independently proved upper bound. Adding invariants can only raise a
   lower bound, so this is not tuning, but it is recorded here.

## What remains open

- Closed forms for the two relations with four couplings and a complex 10 (unresolved).
- Scalar relation count at stage C for the general potential (not attempted; only the phase643
  explicit family was reproduced there).
- The enlarged family spans 31 of the 34 forms (32 reachable); the count of forced relations among
  mixing entries, as opposed to mass values, is not claimed.
- General two-derivative couplings (4 invariants p.p.W.W, 4 of type p.p.T.T) were counted but not
  included in any mass matrix; they can only remove relations, not add them.
- Everything beyond tree level.

## Outputs

- `output/boson_sector_spectrum_relation_count_audit.json`
- `output/boson_sector_spectrum_relation_count_audit_summary.json`
