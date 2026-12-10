# Phase648: Real Clifford Structure and the Reality of the Family Couplings

**This is our construction "in the spirit of" the April 2021 draft. It is not
the author's theory.** The draft works with the real algebra Cl(7,7) = R(128)
and real half-spinors; it gives no fermion coupling matrices, no vacuum and
no reduction to four dimensions. The reduction to Spin(1,3) x Spin(6,4), the
three origin sectors, the two-matrix sector formulas and the potentials are
ours (phases 638, 640, 641, 643, 645, 647) and are inherited here.

**Claim boundary.** Exact algebra and counting only. No measured value appears
in the program, the outputs or this file; no relation is tested against
observation; nothing is a prediction of a physical quantity.
`promotedPhysicalMassClaimCount = 0`. Not wired into the generator, traversal,
package or integrity surfaces.

Evidence tags: **computed** (exact, in code), **proved** (short argument from
computed ingredients), **recalled**, **inferred**, **unresolved**.

## Question

phase647 found that the flavour sector `M_u = v_u H + a_u F`,
`M_nuD = v_u H - 3 a_u F`, `M_d = v_d H + a_d F`, `M_e = v_d H - 3 a_d F`,
`M_R = v_R F` imposes a relation among charged-fermion quantities only if
`H`, `F` and the vacuum amplitudes are real ("S3"), a condition put in by
hand. If the fundamental fields are real spinors and real form fields and the
action is a real polynomial built with the real Clifford structure, is that
reality forced?

## Blunt answer

**No. The real structure does not force the condition.**

- A real `S+` field is exactly an unconstrained complex left-handed 16.
  Reality of the field imposes nothing.
- For each form degree 1, 3, 5 there are **two** real invariant couplings, not
  one: the direct one and its twist by the tangent volume element. Together
  they are the real and imaginary part of an arbitrary complex coupling. Each
  entry of each family matrix is a free complex number.
- With the field content assumed in phase643/647, the scenario the real
  structure gives is **S2, exactly**: 19 effective parameters, no relation
  among charged-fermion quantities.
- Reality of `H`, `F` (and `G`) is equivalent to an **added** discrete
  symmetry: invariance under a reflection element `R = G_t G_n`, an antilinear
  CP-type map. With it, and with a vacuum that respects it, one gets S3
  exactly. The symmetry is consistent, but nothing in the real structure
  requires it.
- "Just do not use the orientation" is not an available principle: the
  kinetic term of a real half-spinor itself contains the tangent volume
  element.

## 1. The real structure (computed)

Model: phase635 Fock realisation of Cl(7,7) on `R^128`, split as in phase638
(time `e6`, space `f4 f5 f6`, normal `e0..e5` (+), `f0..f3` (-)),
`C = e0...e6`. Every Clifford monomial is a real signed permutation. `S+` =
even states, `R^64`.

- `J = e6 f4 f5 f6`, the four-dimensional volume element: `J^2 = -1`,
  preserves `S+`, commutes with all 51 generators of `so(1,3)+so(6,4)`,
  anticommutes with all 40 mixed generators (it is not a Spin(7,7)
  invariant). On `S+` it equals the normal volume element `e0..e5 f0..f3`.
  Boosts are `-J` times rotations as exact identities
  (`e6 f4 = -J f5 f6` and cyclic): `so(1,3)` acts `J`-linearly through one
  chirality.
- Commutant on `S+` (exact solution of `X g = g X`): `so(7,7)`: 1;
  `so(1,3)+so(6,4)`: **2** (span of 1 and `J`); `so(1,3)` alone: 512 =
  `M_16(C)`; `so(6,4)` alone: 8 = `M_2(C)`. Hence `(S+, J) = (2,1) (x) 16`,
  2 x 16 = 32 complex = 64 real dimensions.
- Equivariant `J`-antilinear maps: **0**. There is no invariant real structure
  on the complex 32 (no Majorana-type condition). **Proved** from this: the
  map `chi -> (1 - iJ) chi / 2` is a real-linear bijection of `S+` onto the
  complex 32, so "real field" is a rewriting of "one complex left-handed
  Weyl multiplet in the 16" with nothing imposed. The only antilinear maps
  compatible with the symmetry are twisted by an outer automorphism: the
  reflections of section 4.
- Invariant bilinear forms on `S+`: under `so(1,3)+so(6,4)`: 0 (no bare mass
  term). Under `so(6,4)` alone: 8 = two Lorentz vectors: `C gamma^mu`
  (antisymmetric as a matrix: a total derivative for one anticommuting real
  field, phase638) and `C gamma^mu J` (symmetric: the kinetic term).
  **The kinetic term of a real half-spinor contains `J`.**

## 2. Real couplings (computed)

Lorentz-scalar bilinears on `S+`: 512 (symmetric 240, antisymmetric 272), all
`J`-bilinear (none of Hermitian type): each is the real part of a
complex-bilinear form on the complex 32. A basis is `B_A = C Gamma_A`, `A` an
odd subset of the ten normal directions (10 + 120 + 252 + 120 + 10;
invariance and orthogonality verified). `so(6,4)` acts on them as on forms,
with signs read off the matrices. And `B_A J = +/- B_(complement of A)` for
all 512.

Equivariant maps from a real normal `k`-form to these bilinears (every
invariance equation has at most two terms; solved exactly by union-find with
signs; the solver is checked against dense rational elimination on the toy):

| k | real invariants | they are | endomorphisms of the form field | if only `so(6)+so(4)` is required |
|---|---|---|---|---|
| 1 | **2** | `B_I` and `B_I J` (target degrees 1 and 9) | 1 | 8 |
| 3 | **2** | `B_I` and `B_I J` (3 and 7) | 1 | 16 |
| 5 | **2** | `B_I` and `B_I J` (both degree 5) | 2 (1 and Hodge star) | 20 |

In complex language `Phi^I chi1^T (h B_I + h' B_I J) chi2 =
Re[(h + i h') (16 16 Phi)]`: the complex coupling `y = h + i h'` is an
arbitrary complex number. **Two real dimensions per form degree; the real
structure does not fix the phase.** The second invariant is the coupling of
the form through its Hodge dual; the phase of `y` is the mixing angle between
the two.

Which phases are physical (**proved** from the counts above plus the orbit
ranks of section 6):

- A single coupling phase is never physical: the rotation `exp(theta J)` of
  all spinors commutes with the whole symmetry, preserves the kinetic term
  and rotates every `y` by the same phase.
- The five-form can absorb the phase of its own coupling by a Hodge rotation
  (endomorphism count 2); the one-form and the three-form cannot (count 1).
  The Hodge rotation is a symmetry only if the bosonic action allows it;
  otherwise the phase reappears in the potential.
- What is physical are relative phases: among the entries of one family
  matrix modulo the family rotation, and between `H`, `F`, `G` and the vacuum
  amplitudes. Complex symmetric `H`, `F`: 24 - 9 = 15 parameters; real: 9.

## 3. Family space (computed)

Three family spinors `(nu, T, N)` in `S+` (phase645). Entries per form degree
1 / 3 / 5: 6 / 3 / 6 (symmetric / antisymmetric / symmetric family matrix).

| source of the coupling | rank on `h` (direct) | rank on `h'` (`J`-twisted) |
|---|---|---|
| phase645's eight 14D-covariant structures (built with `C`, `G^a` only) | 6 / 3 / 6 | 0 / 0 / 0 |
| the same eight with `Phi -> Phi ^ (tangent volume)` | 0 / 0 / 0 | 6 / 3 / 6 |
| all invariants of the reduced symmetry | 6 / 3 / 6 | 6 / 3 / 6 |

So each entry is a **free complex number** under the reduced symmetry, and a
free real number only if the tangent volume form is excluded from the
couplings. In the complex basis of phase643's formulas: **`H`, `F`, `G`
generic complex**; not "real up to removable phases", not "`H` real, `F`
imaginary".

Can the volume form be excluded? **No** (computed + proved). Eight
orientation-free first-order structures (`nu^T C d^a zeta_a`,
`nu^T C G^a G^b d_a zeta_b`, ..., listed in the output) all reduce to exact
multiples of `C gamma^mu`, antisymmetric on spinors, so only the
family-antisymmetric part survives: a real antisymmetric 3 x 3 kinetic
matrix, i.e. a Hermitian form with eigenvalues `(+x, -x, 0)`. By reflection
covariance this holds for every contraction built with the metric only
(**proved**: such a contraction is a true vector, `C gamma^mu J` is not). An
orientation-free action has no healthy kinetic term for three real families.
The positive term needs `J`; once the orientation is in the action, nothing
in the real structure keeps it out of the couplings.

## 4. What would force reality: a reflection symmetry (computed)

`R = G_t G_n` (one tangent, one normal direction) is even, preserves `S+`,
**anticommutes with `J`** (antilinear in complex language), normalises
`so(1,3)+so(6,4)`, and `R^2 = -eta_t eta_n`: 22 of the 40 square to +1.
These are CP-type maps: antilinear, a reflection of the tangent space,
twisted by an internal reflection. For them:

- `R^T C R = -C`; the kinetic form `C gamma^mu J` transforms as a true
  vector; `C gamma^mu` with the opposite sign (the family-antisymmetric
  kinetic mixing is odd).
- `B_I -> -(reflection sign of I) B_I`, `B_I J -> +(reflection sign) B_I J`,
  all 512 `I`.

So if `R` is a symmetry and each form field has a definite reflection type
(`Phi -> eps r_n Phi`), **exactly one of the two real invariants survives per
form degree** (`B` for `eps = -1`, `B J` for `eps = +1`). `H`, `F`, `G` are
then each real up to one factor `i` per form degree, and that factor is
compensated in the vacuum amplitudes (section 5).

Item 7 (three-form): `G` is **not** forced imaginary and not forced absent.
Under the real structure alone it is free complex antisymmetric; under the
reflection symmetry it is real of its own type. The Hermitian pattern
(`H`, `F` real, `G` imaginary) is the mark of a Hermiticity-type condition,
which is not what this reflection gives; it is carried only as a comparison
row.

## 5. Vacuum amplitudes (computed unless marked)

- **Bookkeeping.** `v_u, v_d, a_u, a_d, v_R` are complex coordinates of
  neutral components (weight vectors) of real order parameters; all have
  zero electric charge and trivial colour. The charge matrix under the three
  Cartan directions has rank 2. Two real one-forms: 5 phases, 2 removable,
  **3 gauge-invariant** (`arg a_u/v_u`, `arg a_d/v_d`, `arg v_u v_d`). A single
  real one-form (`v_d = conj v_u`): 4 phases, 2 removable, **2
  gauge-invariant**. The phase of `v_R` is always removable. `arg v_u v_d`
  multiplies whole sector matrices and drops out of every flavour quantity
  (it lies in the redundancy orbit of the rank engine); the two relative
  phases between the one-form's and the five-form's doublet values are
  physical.
- **phase643 stable point.** The Hessian of the phase641/643 potential on the
  four real neutral directions of the five-form's doublets (`B2`, `B4`) has
  inertia (4,0,0), and the mixed terms of the family do not reach them. So
  `a_u = a_d = 0` there, no relative phase exists, and any five-form doublet
  value is **induced** by terms linear in it: unique, with the phase of its
  source.
- **Phase of the induced value.** `z = tr_{S+}(A^dag A A^dag gamma(phi))` is a
  complex invariant; `Re z` and `Im z` are two independent real quartics.
  First derivative at `(v0, phi)`: `Re z` sources a five-form doublet whose
  pairing ratio to the one-form's is **real** in every sector entry; `Im z`
  one whose ratio is **purely imaginary**, a fixed `+/- i` multiple of the
  former; lepton/quark = -3 throughout. A general real combination gives an
  arbitrary phase. Under an internal reflection of both arguments
  `z -> conj z` (3 integer points): `Re z` is reflection-even, `Im z`
  reflection-odd.
- **Two real one-forms.** At the phase643 point `v_u = (1+i)/2`,
  `v_d = (3+i)/2`, `Im(v_u v_d) = 1`: a complex-phase minimum, with the angle
  set by the free parameter `c0` (`cos^2 = 1/2`) and no flat direction
  (inertia (260,0,12)). This phase is the invisible one.

Conclusion. **Without the reflection symmetry the vacuum phases are free**
(two real quartic sources with independent coefficients). **With it**, exactly
one source is allowed (`Re z` if the two form fields have equal reflection
type, `Im z` if opposite), and in both cases the induced sector matrices are
relatively real: no spontaneous phase at the order where the five-form
doublet is induced linearly (**proved** from the positive block and the
computed ratios). Whether a reflection-symmetric potential with a large,
independent five-form doublet value can break the symmetry spontaneously is
**unresolved**; the Hessian of the reflection-symmetric member (`c0 = 0`) of
the phase643 family is not recomputed (**inferred** minimum at perpendicular
one-forms from the sum-of-squares form).

## 6. Scenarios through the phase647 rank engine (computed)

Type-I-like neutral term. Entries: rank r (relations N - r; for all-real
scenarios also within the phase-blind class). 5 rational points per
scenario; controls at phase647's own 3 points.

| scenario | what it is | eff. param. | C (N=13) | L19 | L20 | L22 | L25 |
|---|---|---|---|---|---|---|---|
| **S-real** | real structure, phase643/647 content | 19 | 13 (0) | 19 (0) | 19 (1) | 19 (3) | 19 (6) |
| S-real-1 | single real one-form (`v_d = conj v_u`) | 18 | 13 (0) | 18 (1) | 18 (2) | 18 (4) | 18 (7) |
| S-real-2 | two real one-forms, two matrices `H1`, `H2` | 29 | 13 (0) | 19 (0) | 20 (0) | 22 (0) | 25 (0) |
| **S-CP** | reflection symmetry, real vacuum | 12 | 11 (2; 1) | 12 (7; 5) | 12 (8; 6) | 12 (10; 6) | 12 (13; 9) |
| S-CP-1 | same, single real one-form | 11 | 10 (3; 2) | 11 (8; 6) | 11 (9; 7) | 11 (11; 7) | 11 (14; 10) |
| S-CP-2 | same, two one-forms of opposite type, independent matrices | 17 | 12 (1; 0) | 17 (2; 0) | 17 (3; 1) | 17 (5; 1) | 17 (8; 4) |
| S-CPv | reflection-symmetric couplings, complex vacuum | 14 | 13 (0) | 14 (5) | 14 (6) | 14 (8) | 14 (11) |
| S-CPv-1 | same, single real one-form | 13 | 12 (1) | 13 (6) | 13 (7) | 13 (9) | 13 (12) |
| S-K | real `h`, `f`, general kinetic mixing (illustrative) | 17 | 13 (0) | 17 (2) | 17 (3) | 17 (5) | 17 (8) |
| S-real+G | S-real + complex `G` | 31 | 13 (0) | 19 (0) | 20 (0) | 22 (0) | 25 (0) |
| S-real-1+G | | 30 | 13 (0) | 19 (0) | 20 (0) | 22 (0) | 25 (0) |
| S-CP+G | S-CP + real `G` | 18 | 12 (1; 0) | 17 (2; 0) | 18 (2; 0) | 18 (4; 0) | 18 (7; 3) |
| S-CP-1+G | | 17 | 12 (1; 0) | 17 (2; 0) | 17 (3; 1) | 17 (5; 1) | 17 (8; 4) |
| S-CPv+G | | 24 | 13 (0) | 19 (0) | 20 (0) | 22 (0) | 24 (1) |
| S-H+G | Hermitian pattern (not derived) | 18 | 13 (0) | 18 (1) | 18 (2) | 18 (4) | 18 (7) |

Reading:

- **S-real coincides with S2** (same sector matrices at the same points, same
  orbit ranks, same Jacobian ranks). The real structure does not move the
  count. S-CP coincides with S3; S-real+G with S4; S-CP+G with the all-real
  S4.
- S2 itself contains an assumption beyond the real structure: the two real
  one-forms couple through **one** matrix (`H2 = i H1`), which needs an extra
  phase symmetry. Without it (S-real-2) there is no relation at any level.
  With the draft's single real one-form (S-real-1) there is one more
  neutral-sector relation than in S2 and still none among charged fermions.
  So the honest range of "what the real structure gives" is S-real-1 ...
  S-real-2, with S2 in between, and **no charged-fermion relation anywhere in
  that range**.
- If the reflection symmetry is imposed but the vacuum breaks it: no
  charged-fermion relation with two one-forms (S-CPv); **one** with a single
  real one-form (S-CPv-1: 12 charged-sector parameters against 13
  quantities; proved generic because the bound is met).
- Two one-forms of the same reflection type with a real vacuum reduce to
  S-CP-1 (**proved**: both sectors receive the same combination of the two
  matrices).
- With `G`: nothing survives among charged fermions in any derived row.

Parameter counts (orbit-rank method, equal to the hand counts in every row):
modulo redefinitions / effective: S-real 21/19, S-real-1 20/18, S-real-2
31/29, S-CP 12, S-CP-1 11, S-CP-2 17, S-CPv 17/14, S-CPv-1 15/13, S-K 19/17,
S-real+G 33/31, S-real-1+G 32/30, S-CP+G 18, S-CP-1+G 17, S-CPv+G 27/24,
S-H+G 18. Scale directions change no rank up to L22.

## 7. Explicit relations (computed)

S-real, S-real-1, S-real-2, S-CPv: none among charged fermions.

S-CP (= S3): phase647's relation, reverified here and through phase647's own
linked check. With signed traces `t_x = tr M_x`, `s_xy = tr(M_x M_y)`,
`c_xyz = tr(M_x M_y M_z)` and `beta = (t_e - alpha t_u)/t_d`:

```
q(alpha) = s_uu alpha^2 + 2 s_ud alpha beta + s_dd beta^2 - s_ee
c(alpha) = c_uuu alpha^3 + 3 c_uud alpha^2 beta + 3 c_udd alpha beta^2 + c_ddd beta^3 - c_eee
Resultant_alpha(q, c) = 0
```

It vanishes exactly at the 5 S-CP points and the 5 S-CP-1 points and is
nonzero for unrelated real symmetric matrices.

S-CP-1 (single real one-form): `M_e = alpha M_u + (1 - alpha) M_d`, so
`alpha = (t_e - t_d)/(t_u - t_d)` and **both** `q(alpha) = 0` and
`c(alpha) = 0` with `beta = 1 - alpha` (exact at the 4 points where `alpha` is
defined; nonzero at the 4 S-CP points with `v_u != v_d`).

Kind of statement: a relation among the nine charged-fermion masses and the
quark mixing quantities (the mixing phase being trivial in this class), at
tree level at the symmetry-breaking scale. It involves the unobservable signs
of the nine real eigenvalues and holds for one sign assignment. Nothing is
evaluated on data. The one relation of S-CPv-1 involves the mixing phase; its
explicit form is not derived (**unresolved**).

## 8. Controls (computed)

- Clifford relations and `C G_a = G_a^T C`; the form action from Clifford
  commutators (45 pairs x 1024 monomials).
- Toy: `R^4 = C^2` with the quaternion units. `su(2)`: commutant 4, invariant
  bilinears 4 (1 symmetric + 3 antisymmetric), complex-bilinear 2, Hermitian
  type 2. With the commuting complex structure: commutant 2, invariant
  bilinears 2 (1 + 1), complex-bilinear 0. Known answers; union-find equals
  dense rational elimination on every count.
- phase647 rows S2-I, S3-I, S4-I, S4r-I reproduced through the linked engine
  (21/19: 13,19,19,19,19; 12: 11,12,12,12,12; 33/31: 13,19,20,22,25; 18:
  12,17,18,18,18); this study's generalised runner agrees with the linked
  runner at identical points.
- phase643 parts 0-4 through the linked sources: 15/15 of their checks.
- `J` commutes with everything claimed (51 generators) and anticommutes with
  the 40 mixed ones.

## Predictions

`predictions_before_run.txt` was written before any code was compiled.
**13 of 15 held; 2 refuted in part.**

- **P11 refuted in part.** Predicted rank 13 at C for S-CPv-1. Observed 12:
  one charged-fermion relation survives. The prediction forgot that the
  amplitude of the heavy matrix does not enter the charged sector (12
  parameters, not 13). The S-CPv part (14 parameters, rank 13) held.
- **P13 refuted in part.** Predicted 16 effective parameters for S-K. Observed
  17: the hand count forgot that the rescaling of `F` loses its phase when
  the generalised eigenvalues are real. Rank 13 at C held.
- P6: the written statement (antisymmetric kinetic matrices, matrix rank at
  most 2) held. Its first coding tested the dimension of the span of the
  eight structures (3) instead of a matrix rank; the coding was corrected,
  the statement was not changed.
- P3, P5, P7 (two invariants per degree, complex entries, reflection selects
  one) and P9, P10 (S-real = S2, S-CP = S3) held. They were derived by hand
  beforehand, so agreement tests the code against the reasoning.

**First-run record.**

1. First execution: stopped with a division by zero. One random point (S-H+G,
   seed 1) has an exactly singular heavy matrix, where the type-I-like term
   does not exist. Such a point is now replaced by the next one of the same
   generator and listed (check `special-points-recorded`).
2. Next execution: 38/41. (a) `parameter-count-S-K` failed on the wrong hand
   count 16 (see P13); the hand count was corrected to 17 with the reason.
   (b) `rank-stable-at-three-rational-points` failed: S-CP-1 at level C gave
   7, 10, 10. Seed 1 has `a_u = a_d`, hence `M_u = M_d` and trivial mixing.
   As in phase647's toy the check now uses 5 points, takes the maximum,
   requires it at >= 3 points and requires every deficient point to be an
   identified special point (`[H_u, H_d] = 0` exactly); the point is listed,
   not dropped. (c) the explicit-relation check failed: one S-CP point has
   `v_u = v_d` and therefore lies on S-CP-1, and one S-CP-1 point has
   `t_u = t_d`; the check now distinguishes and lists these.
3. Rows S-real-2 and S-CP-2 and the reflection check of `z` were added after
   the first complete run, to state what S2 and S3 assume beyond the real
   structure and to replace an inferred statement by a computed one.

## Limitations / unresolved

- All assumptions of phases 638, 640, 641, 643, 645, 647 are inherited.
- Couplings are taken `so(6,4)`-covariant. With only `so(6)+so(4)` there are
  8 / 16 / 20 real invariants per form field instead of 2; that relaxes every
  scenario further and is not followed up.
- The reflection symmetry is a candidate added principle. This study does not
  show that the draft contains it; the chiral selection of phase638/645 is
  itself made by hand.
- The potential analysis uses phase643's Euclidean Clifford conventions for
  the compact reduction. The doublet pieces all carry an odd number of
  indices in the negative block, so relative factors between them and the
  one-form's doublet are signs (**proved** by inspection of the bidegrees);
  the relative factor to `v0` is a phase that only moves the removable phase
  of `v_R`.
- "Real vacuum under the reflection symmetry" is established at linear
  sourcing only.
- S-K and S-H+G have no derivation. Non-saturating ranks are computed, not
  proved generic. Exotic-block mixing (phase647) is not repeated and removes
  relations in every row.
- Rank counts equalities only; nothing here says any scenario can describe
  observation.

## Run

```
cd studies/phase648_real_clifford_structure_coupling_reality_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase648_real_clifford_structure_coupling_reality_audit_001/Phase648RealCliffordStructureCouplingRealityAudit.csproj
```

About 4 seconds on 4 workers; 44/44 checks. Outputs:
`output/real_clifford_structure_coupling_reality_audit.json`,
`output/real_clifford_structure_coupling_reality_audit_summary.json`.
Linked read-only: phase633 `Exact.cs`, phase629 `Algebra.cs`, phase635
`Clifford.cs`, phase639 `Common.cs`, phase643 `Alg.cs`, `StudyGroup.cs`,
`StudyVacuum.cs`, `StudyFermion.cs`, phase645 `Explicit.cs`, phase647
`Engine.cs`, `Model.cs`, `Relations.cs`. Results of phase630 and phase638 are
used as recalled context (Cl(7,7) = R(128); kinetic forms), with the kinetic
symmetry statements recomputed here.
