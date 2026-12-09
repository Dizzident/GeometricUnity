# Phase647: Completed Model Predictivity — Parameter Count Audit

**This is our construction "in the spirit of" the April 2021 draft. It is not
the author's theory.** The draft gives no fermion coupling matrices, no
vacuum and no reduction to a compact group. The fermion sector counted here
is the one built in phase643 on the assumptions of phases 640, 641, 644 and
645.

**Claim boundary.** This study only COUNTS: free parameters against
independent flavour quantities, and the number and algebraic form of the
relations between them. No measured value appears in the program, the
outputs or this file; no relation is tested against observation; nothing is
a prediction of a physical quantity. `promotedPhysicalMassClaimCount = 0`.
Exact rational arithmetic only. Not wired into the generator, traversal,
package or integrity surfaces.

Evidence tags: **computed** (exact, in code), **proved** (short argument from
computed ingredients), **recalled**, **inferred**, **unresolved**.

## Question

Is the construction predictive in principle: fewer free parameters than
independent flavour quantities? If so, how many relations, and what are
they?

## Blunt answer

- **S1 (vector 10 only)**: maximally constraining (9 or 10 relations among
  13 charged-fermion quantities) and structurally dead: quark mixing is
  identically trivial.
- **S2 (H + F, complex, the natural general case)**: **no relation at all
  among charged-fermion masses and quark mixing** (rank 13 of 13) and none
  among those plus the oscillation-type neutral quantities (19 of 19). With
  one neutral term it has 19 effective parameters against 22 low-energy
  quantities: **3 relations, all of which only fix the absolute light
  neutral scale and the two Majorana-type phases** in terms of the rest.
  With both neutral terms: 21 parameters, **1 relation**.
- **S3 (H + F, everything real)**: 12 parameters. Against the phase-blind
  class (all phases trivial by assumption): **1 relation among charged
  fermions and quark mixing, 6 in total with the neutral sector** (5 with
  both neutral terms). This is the only scenario that is both compatible
  with non-trivial quark mixing and constrains charged-fermion quantities.
  Its reality condition is an added assumption with no origin in the
  construction.
- **S4 (H + F + G)**: 31 effective parameters, **not predictive** at any
  level. The all-real version: 18 parameters against 18 phase-blind
  quantities, no low-energy relation.
- **Exotic-block mixing**: harmless if common to all members of a family;
  every member-dependent variant tried destroys **all** S2 relations and all
  (or all but one) S3 relations.

So: predictive on paper only in a weak sense (S2) or under an unmotivated
extra assumption (S3), and not robust against the mixing phase645 allows.

## 1. Flavour quantities (conventions; recalled counts, verified by control)

Tree level, at the symmetry-breaking scale. Masses are singular values of
the sector matrices; mixing is the mismatch of weak-doublet bases; rotations
of weak singlets are unobservable; light neutral states of Majorana type.

| block | quantities |
|---|---|
| charged fermions | 3 up-type + 3 down-type + 3 charged leptons = 9 |
| quark mixing | 3 angles + 1 phase = 4 |
| light neutral | 3 masses + 3 angles + 1 Dirac-type phase + 2 Majorana-type phases = 9 |
| heavy singlets | 3 masses (their mixings are not low-energy quantities) |

| level | content | N | N if all matrices real |
|---|---|---|---|
| Q | quark sector alone | 10 | 9 |
| C | charged fermions + quark mixing | 13 | 12 |
| L19 | C + 2 squared-mass splittings, 3 angles, Dirac-type phase | 19 | 17 |
| L20 | C + 3 neutral masses, 3 angles, Dirac-type phase | 20 | 18 |
| L22 | L20 + 2 Majorana-type phases | 22 | 18 |
| L25 | L22 + 3 heavy singlet masses | 25 | 21 |

Dimensionless quantities: remove one overall scale for the charged sectors
and one for the light neutral sector: 12, 17, 18, 20 at C, L19, L20, L22.
The relation counts are the same for the dimensionless quantities because
both scale directions are tangent to every model image up to L22
(**computed**, check `relations-are-scale-free-up-to-l22`).

## 2. Method

**Coordinates on observable space** (no diagonalisation, no numbers put in):
with `H_x = M_x M_x^dagger` (weak-doublet index first),
`tr H_x^k` (k = 1,2,3), `tr(H_u^a H_d^b)` (a,b in {1,2}),
`Im tr(H_u^2 H_d^2 H_u H_d)`; the same for the lepton pair
`(H_e, H_n = m m^dagger)` with `m` the light neutral matrix; for the
oscillation-type subset `H_n` is replaced by its traceless part; for the
Majorana-type phases, traces of words in `H_e, H_n` and
`G_k = m (H_e^*)^k m^dagger`; `tr (M_R M_R^dagger)^k` for the heavy
singlets. All are invariant under independent unitary basis changes of quark
doublets, lepton doublets and every weak singlet.

**Control (computed).** For completely general independent matrices (78 real
parameters) the Jacobian rank of these coordinates is 10, 13, 19, 20, 22, 25
at the six levels, at 3 rational points: the coordinate set is complete. For
general real matrices: 9, 12, 17, 18, 18, 21.

**Parameter count (computed + hand).** Parameter space = real and imaginary
parts of `H, F, G` and of the vacuum amplitudes. Redundancy group: family
rotation `H, F, G -> U^T . U` (U(3), or O(3) when real), and one rescaling
per coupling matrix against its amplitudes. Physical parameters =
dimension − exact rank of the infinitesimal action. "Effective" also
removes the rephasings that no low-energy quantity can see. Every orbit
direction is checked to be annihilated exactly by the Jacobian of all
invariants.

**Predictivity (computed).** Jacobian of (model parameters → invariants) by
exact forward-mode differentiation over the rationals, rank by fraction-free
elimination, 3 independent rational points per scenario. The model image is
an r-dimensional subvariety of the N-dimensional observable space: N − r
independent relations.

**Why the reported rank is the generic rank.** The rank at a point never
exceeds the generic rank (minors are rational functions). Where r equals the
upper bound min(N, effective parameters) it is therefore the generic rank
(**proved**). Otherwise the common value at 3 points is a proven lower bound
and generic with probability one (**computed**); each row of the output
carries this flag. Not saturating: S3 at level C (11; hand: r_R does not
enter the charged sector, so 11 parameters), S1b, S3-I+EHS.

**Sector matrices** (coefficients from phase643's table: lepton/quark = 1
for the 10 and the three-form `(1;2,2)`, −3 for the five-form and the
three-form `(15;2,2)`):

```
M_u   = v_u H + a_u F + (b_u + c_u) G      M_d = v_d H + a_d F + (b_d + c_d) G
M_nuD = v_u H - 3 a_u F + (b_u - 3 c_u) G  M_e = v_d H - 3 a_d F + (b_d - 3 c_d) G
M_R = v_R F     M_L = v_L F     m = M_L - M_nuD M_R^-1 M_nuD^T
```

## 3. Results (computed)

Entries: rank r (relations N − r; for real scenarios also the relations
within the phase-blind class).

| scenario | eff. param. | C (N=13) | L19 | L20 | L22 | L25 |
|---|---|---|---|---|---|---|
| S1c: 10 only, two complex amplitudes | 4 | 4 (9) | – | – | – | – |
| S1r: one real 10 | 3 | 3 (10) | – | – | – | – |
| S1b: S1 doublets, F only in `M_R` | 15 | 4 (9) | 10 (9) | 11 (9) | 13 (9) | 13 (12) |
| S2-I: H+F complex, type-I-like term | 19 | 13 (0) | 19 (0) | 19 (1) | 19 (3) | 19 (6) |
| S2-T: triplet term only | 20 | 13 (0) | 19 (0) | 19 (1) | 19 (3) | 20 (5) |
| S2-B: both terms | 21 | 13 (0) | 19 (0) | 20 (0) | 21 (1) | 21 (4) |
| S3-I: real, type-I-like term | 12 | 11 (2; 1) | 12 (7; 5) | 12 (8; 6) | 12 (10; 6) | 12 (13; 9) |
| S3-T: real, triplet term | 13 | 11 (2; 1) | 12 (7; 5) | 12 (8; 6) | 12 (10; 6) | 13 (12; 8) |
| S3-B: real, both | 13 | 11 (2; 1) | 13 (6; 4) | 13 (7; 5) | 13 (9; 5) | 13 (12; 8) |
| S4-I: H+F+G complex | 31 | 13 (0) | 19 (0) | 20 (0) | 22 (0) | 25 (0) |
| S4r-I: H+F+G real (extra) | 18 | 12 (1; 0) | 17 (2; 0) | 18 (2; 0) | 18 (4; 0) | 18 (7; 3) |

Parameter counts modulo redefinitions / effective at low energy, all equal
to the hand counts: S1c 5 / 4, S1r 3 / 3, S1b 17 / 15, S2-I 21 / 19, S2-T
23 / 20, S2-B 23 / 21, S3-I 12, S3-T 13, S3-B 13, S4-I 33 / 31, S4r-I 18.
Hand count for S2-I: `H` diagonal real 3, `F` complex symmetric 12, `|r1|`
1, `r2` 2, `|r_R|` 1. (**Recalled**: 19 is the standard count for this
two-matrix structure.) The rank at L25 equals the effective count for all
S2 / S3 scenarios: every non-redundant parameter is visible. S1b: 13
against 15 — two phases of `F` are invisible because all Dirac-type matrices
are simultaneously diagonal.

### Relations

**(a) S1 (computed; identities exact at 3 points, none holds at general
points).** `M_d = M_e`, `M_u ∝ M_d` (`= M_nuD`):

- `tr H_d^k = tr H_e^k`, k = 1,2,3 (3 relations);
- `(tr H_u)^2 tr H_d^2 = tr H_u^2 (tr H_d)^2`,
  `(tr H_u)^3 tr H_d^3 = tr H_u^3 (tr H_d)^3` (2: equal mass ratios);
- `tr(H_u^a H_d^b) (tr H_d)^a = (tr H_u)^a tr H_d^(a+b)`, a,b in {1,2}
  (4: trivial mixing); also `[H_u, H_d] = 0` and vanishing phase invariant.

Total 9 = 13 − 4. The real 10 adds `|v_u| = |v_d|`: 10.

**(b) S2 / S3: two linear matrix relations (computed, exact).** With
`D = v_u a_d − a_u v_d`:

```
M_e   = [ 4 v_d a_d M_u - (v_d a_u + 3 a_d v_u) M_d ] / D
M_nuD = [ (v_u a_d + 3 a_u v_d) M_u - 4 v_u a_u M_d ] / D
M_R   = (v_R / 4 a_d)(M_d - M_e) = (v_R / 4 a_u)(M_u - M_nuD)
```

- **S2: these produce no observable relation in the charged sector**
  (**computed**, rank 13). Reason (**proved** by count): symmetric `M_u`,
  `M_d` carry 5 phases beyond the 10 quark quantities, and the two complex
  coefficients add 3 more unknowns; 3 charged-lepton masses cannot
  over-determine 8 unknowns.
- **S3: one relation** among charged-lepton, down-type and up-type
  quantities and quark mixing, beyond the assumed absence of the quark
  phase. Explicit form (**computed**; vanishes exactly at 3 model points,
  nonzero for unrelated real symmetric matrices): with signed traces
  `t_x = tr M_x`, `s_xy = tr(M_x M_y)`, `c_xyz = tr(M_x M_y M_z)` and
  `beta = (t_e − alpha t_u)/t_d`,

  ```
  q(alpha) = s_uu alpha^2 + 2 s_ud alpha beta + s_dd beta^2 - s_ee
  c(alpha) = c_uuu alpha^3 + 3 c_uud alpha^2 beta + 3 c_udd alpha beta^2 + c_ddd beta^3 - c_eee
  Resultant_alpha(q, c) = 0
  ```

  The signed traces are fixed by masses and mixing only up to the
  unobservable signs of the nine eigenvalues: the relation holds for one
  sign assignment.

**(c) Neutral sector, given all charged-fermion quantities (computed
counts).**

| scenario | neutral quantities | free | determined | of the oscillation-type subset determined | heavy masses determined given all low-energy data |
|---|---|---|---|---|---|
| S2-I | 9 | 6 | 3 | 0 of 6 | 3 of 3 |
| S2-T | 9 | 6 | 3 | 0 of 6 | 2 of 3 (scale free) |
| S2-B | 9 | 8 | 1 | 0 of 6 | 3 of 3 |
| S3-I | 6 (no phases) | 1 | 5 | 4 of 5 | 3 of 3 |
| S3-T | 6 | 1 | 5 | 4 of 5 | 2 of 3 |
| S3-B | 6 | 2 | 4 | 3 of 5 | 3 of 3 |
| S4-I | 9 | 9 | 0 | 0 | 0 |

In S2 the determined quantities are, by the level pattern (L19: 0, L20: 1,
L22: 3), the absolute neutral scale and the two Majorana-type phases.
With a type-I-like term one relation at L25 ties the product of the light
and heavy scales to the square of the charged scale.

## 4. Caveats

**(i) Exotic-block mixing (computed; the parametrisations are ours,
inferred, not derived from phase645).** Light families overlap with the
family-like part of the exotic block through matrices `A_x` per member type
x in {Q, u^c, d^c, L, e^c, N}: `M_u -> A_Q^T M_u A_uc`, etc.

| variant | extra real parameters | S2-I rank at C / L19 / L20 / L22 | S3-I rank (phase-blind N: 12 / 17 / 18 / 18) |
|---|---|---|---|
| none | 0 | 13 / 19 / 19 / 19 | 11 / 12 / 12 / 12 |
| EU: one `A` for all members | 18 (9) | unchanged | unchanged |
| EHS: `A = 1` doublets, `1 + K` singlets, `K` Hermitian | 9 (6) | 13 / 19 / 20 / 22 | 12 / 17 / 17 / 17 |
| EHB: `A = 1 + s K`, s = 1/9 quark, 1 lepton members | 9 (6) | 13 / 19 / 20 / 22 | 12 / 17 / 18 / 18 |
| ELB: `A = 1 + (B−L) E`, `E` general | 18 (9) | 13 / 19 / 20 / 22 | 12 / 17 / 18 / 18 |
| EI: six independent matrices | 108 (54) | 13 / 19 / 20 / 22 | 12 / 17 / 18 / 18 |

A common matrix is absorbed in `H, F` (**proved**; confirmed). Any
member-dependent mixing — which is what terms linear in the five-form vacuum
allow, since that vacuum distinguishes the members — removes **every** S2
relation, even with only 9 extra parameters. S3 keeps exactly one relation
in the EHS variant and none in the others. **Predictivity does not survive
generic exotic-block mixing.**

**(ii)** All relations hold at tree level at the symmetry-breaking scale.
Scale evolution is not done and depends on undetermined intermediate scales
and spectrum (**unresolved**).

**(iii)** Which doublet combinations are light is chosen by hand. S2 assumes
four independent complex amplitudes (`v_u, v_d, a_u, a_d`); S4 four more.

**(iv)** Higher-dimensional operators are not included; each adds a family
matrix and removes relations (**inferred**).

**(v)** Rank counts equalities only. N − r = 0 does not mean every point of
observable space is reached: a full-rank image is open but can be a proper
subset (inequality-type restrictions are invisible to this method). Whether
any scenario can describe observation is a quantitative question this study
does not address.

**(vi)** S3's reality condition is an extra assumption. Counted against the
full N, its relations include the trivial-phase statements, which are
inputs; the phase-blind count is the honest one.

**(vii)** The three-form amplitudes in S4 are taken as four independent
complex numbers; a reality condition on the three-form would reduce them
(not examined).

## 5. Controls (computed)

- General matrices: ranks equal the hand counts at all six levels (above).
- Toy: two real symmetric 2×2 couplings, `M1 = H+F`, `M2 = H−3F`,
  `M3 = H+2F`. Hand: 6 − 1 = 5 parameters; two sectors N = 5, r = 5, 0
  relations; three sectors N = 7, r = 5, 2 relations:
  `4 tr M3 = 5 tr M1 − tr M2`,
  `16 tr M3^2 = 25 tr M1^2 − 10 tr(M1 M2) + tr M2^2`. Rank computation
  agrees at the generic points; orbit rank 1.
- S1 returns trivial mixing: `[H_u, H_d] = 0` exactly; quark-sector rank 4
  (complex) and 3 (real) of 10.
- Orbit directions lie in the kernel of the Jacobian for every scenario.

## Predictions

`predictions_before_run.txt` was written before any code was compiled.
**10 of 12 held; 2 refuted in part.**

- **P9 refuted in part.** Predicted: every member-dependent mixing raises S3
  to the phase-blind maximum 18. Observed: the EHS variant gives 17; one
  relation survives. The S2 part (all relations lost) held.
- **P11 refuted in part.** Predicted: all scale directions tangent. Holds up
  to L22. At L25 with a type-I-like term the light and heavy scales are
  tied; the prediction overlooked that the heavy matrix enters the light
  one.
- P5 (S2: 19 parameters, no charged-sector relation, 3 relations at L22),
  P7 (S3: 12 parameters, 11 at C), P8 (S4 not predictive), P12 held.

**First-run record.** The first execution finished 23/25. (1) The toy check
failed: one of its 3 points was special (`tr M1 = 0`, where the
squared-matrix coordinates degenerate) and gave rank 4. The check now uses 5
points, takes the generic rank as the maximum, requires it at ≥ 3 points and
requires every deficient point to be explained (traceless matrix or
commuting squares); 2 of the 5 points are special and are listed in the
output. No point was dropped. (2) The scale-tangency check failed at L25
(P11); it was split into the statement that holds (up to L22) and a recorded
heavy-scale tie. A third check (`effective-parameters-all-visible-at-l25`)
was added after the run. The hand value "15" for the S1b maximal rank was
wrong (13); see section 3.

## Limitations / unresolved

- Counting only; nothing here says the relations are right or wrong.
- The assumptions of phases 640, 641, 643–645 are inherited.
- Explicit invariant-level forms of the S2 relations (absolute neutral scale
  and Majorana-type phases as functions of the rest) and of the five S3
  neutral relations are not derived; only their number.
- The exotic-block parametrisations are illustrative, not derived.
- Not saturating ranks are computed at 3 points, not proved generic.

## Run

```
cd studies/phase647_completed_model_predictivity_parameter_count_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase647_completed_model_predictivity_parameter_count_audit_001/Phase647CompletedModelPredictivityParameterCountAudit.csproj
```

About 7 seconds on 4 workers. Outputs:
`output/completed_model_predictivity_parameter_count_audit.json`,
`output/completed_model_predictivity_parameter_count_audit_summary.json`.
Linked read-only: phase633 `Exact.cs`.
