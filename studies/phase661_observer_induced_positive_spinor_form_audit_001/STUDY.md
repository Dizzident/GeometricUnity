# Phase661 - does the observer field supply a positive time form for the fermions?

**Status of this document.** OUR construction: a unit time-like "observer"
vector field `u` added to the soldered branch of the April 2021 draft (the
draft contains no such field), with one handedness of spinor as in phase660.
It is not the author's theory, it is not a prediction, and no number here is
compared with any measurement. Every statement is a property of the stated
construction under the choices listed in section 9.
`promotedPhysicalMassClaimCount = 0`. Not wired into the generator, traversal,
package or integrity surfaces; writes only inside its own directory.

Labels: **[proved]** short argument from computed ingredients; **[computed]**
exact computation in this phase; **[recalled]**; **[inferred]**;
**[unresolved]**.

Run:

```
cd studies/phase661_observer_induced_positive_spinor_form_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase661_observer_induced_positive_spinor_form_audit_001/Phase661ObserverInducedPositiveSpinorFormAudit.csproj
```

Under 1 s; 33/33 checks; terminal status
`observer-induced-positive-spinor-form-audit-complete-positive-form-exists-up-to-a-family-zero-form-base-propagation-healthy-unit-speed-fibre-and-one-form-sectors-incomplete-soldered-single-handedness-unprotected`.
Outputs: `output/observer_induced_positive_spinor_form_audit.json` and
`..._summary.json`. Sources: `Program.cs`, `Lib.cs` (rationals, exact inertia
and rank, Sym^2 algebra, dense integer matrices, formal characters); linked
read-only: phase660 `Cliff.cs` (Fock model of Cl(7,7)). Arithmetic: integers,
rationals, Gaussian integers. Inertia of the large forms is obtained from
exact polynomial identities plus traces; small forms by exact congruence
diagonalisation; ranks by fraction-free integer elimination.
`float_cross_check_not_a_verdict.py` is a floating-point sanity check of two
character counts with an explicit embedding; it carries no verdict.

## 0. Short answer

1. **The negative 4-plane exists and is covariant, but (g, u, lambda) fix it
   only up to one real parameter [computed + proved].** There are two
   so(3)-singlets in Sym^2 (`g` and `u(.)u`), spanning a plane of signature
   (1,1).
2. **A positive-definite time form exists [computed].** On the adapted model
   it is the identity matrix, `H+ = -C gamma_t Pi_P`, inertia (128,0), (64,0)
   on each half-spinor. Its invariance algebra is so(3)+so(6)+so(4),
   dimension 24. It is not unique: on a real `S+` the invariant positive forms
   are `a + b Pi_N`, `a > |b|`.
3. **A real single-handed field propagates healthily on the base
   [computed + proved].** `K^t = 1`, `K^i` symmetric, squared speeds exactly
   1. Along the fibre: symmetric on the 4 directions of `N_u`, no real
   first-order term at all on the 6 directions of `P_u`.
4. **The one-form spinor is not settled [computed].** Positive only when the
   index is dressed too; the simplest Rarita-Schwinger-type base operator is
   indefinite before gauge reduction; the gauge-map / cross-coupling
   handedness tension stands.
5. **The index is a count of positive-norm states only in the
   abstract-bundle reading [computed].** On the soldered branch the residual
   algebra cannot tell the two handednesses apart, and 8 Lorentz-invariant
   antisymmetric bilinears exist on a single real handedness, with or without
   the observer field; at least one is of gap type.

## 1. Conventions

Sym^2 side: `g = diag(-1,1,1,1)`, `u = (1,0,0,0)`,
`G_lambda(h,k) = A(h,k) - lambda B(h,k)`, `A = tr(g^-1 h g^-1 k)`,
`B = tr(g^-1 h) tr(g^-1 k)`.

Clifford side (phase660 model): `e_i` square +1 (symmetric matrices), `f_i`
square -1 (antisymmetric). Base: time `e6` (along `u`), space `f4,f5,f6`.
Fibre: `e0..e5` = `P_u` (`e0..e4` the spatial traceless quintet, `e5` the
traceless singlet), `f0..f3` = `N_u` (`f0,f1,f2` = `u(.)e_i`, `f3` = the trace
direction `g`). Sign bookkeeping **[computed]**: the base time and the six
`P_u` directions share one Clifford sign, the three base space directions and
the four `N_u` directions the other: (1+6, 3+4) = (7,7). `Pi_N = f0f1f2f3`,
`Pi_P = e0...e5`, `J = +-Pi_P Pi_N`, `C = e0...e6`, `S+` = even Fock states.
The orthonormal fibre basis absorbs lambda (only the normalisation of the
trace direction depends on it) **[proved]**.

Health criteria, fixed in `predictions_before_run.txt` before any code ran and
not changed: H1 time form positive definite; H2 every `K^a` symmetric (real
field) or Hermitian (complex field), defect = number of directions failing;
H3 all characteristic roots real; H4 base squared speeds exactly 1.

## 2. The negative 4-plane (item 1)

* `N_u = span{u(.)e_i} + R g`: Gram matrices `A = diag(-2,-2,-2,4)`,
  `B = diag(0,0,0,16)`, so `G_lambda = diag(-2,-2,-2,4(1-4 lambda))`: negative
  definite exactly for lambda > 1/4. `P_u` (the common A- and B-orthogonal
  complement: traceless tensors with no time-space component) has `B = 0` and
  `A` of inertia (6,0). Both subspaces are lambda-independent
  **[proved for all lambda from the two exact Gram matrices]**; confirmed at
  lambda = 251/1000, 13/50, 1/3, 1/2, 1, 2, 7, 1000 **[computed]**.
* Covariance under a rational Lorentz transformation (two boosts and a
  rotation): `N_{Lu} = L N_u`, `P_{Lu} = L P_u`, `theta_{Lu} L = L theta_u`
  **[computed]**.
* `theta` (-1 on `N_u`, +1 on `P_u`) equals phase658's `theta_u` composed with
  the trace reflection `tau: h -> h - (tr h / 2) g`. `tau` is built from `g`
  alone, is Lorentz invariant and a `G_lambda`-isometry for every lambda. The
  phase658 inertia (9,1) and the composite (10,0) are reproduced. `theta` is a
  Cartan involution: 45 = 21 + 24 **[computed]**.
* **What is not canonical.** Sym^2 = 1 + 1 + 3 + 5 under so(3) (commutant
  dimension 6). On the singlet plane `G_lambda` has determinant
  `3(1 - 4 lambda)`, inertia (1,1). Every so(3)-invariant maximal negative
  subspace is `N_s = triplet + R(g + s w)`, `w = 4 u(.)u + g`, valid exactly
  for `3 s^2 < 4 lambda - 1`: a ONE-parameter family **[computed on 32 pairs;
  completeness proved]**. G-orthogonality of the positive part does not select
  a member. `s = 0` is the only member whose splitting is lambda-independent
  and the only one containing the Lorentz-invariant line. The member `s = -1`
  is `N' = u(.)T*X` ("everything with a time index"); it is valid exactly for
  lambda > 1. So the answer is: **canonical only up to a one-parameter
  family; s = 0 is natural, not forced.**

## 3. The positive spinor form (item 2)

Candidates `{C, C Omega} x <gamma_t, Pi_N, Pi_P>` (16; the table with type,
inertia on the full spinor, on `S+`, on `S-`, and invariance algebra is in the
output JSON) **[computed]**:

* exactly one is definite on the full spinor: `C gamma_t Pi_P = -identity`;
  (128,0), and (64,0) on each half, after the overall sign;
* the other 15 have (64,64) on the full spinor. One of them,
  `C Omega gamma_t Pi_P = +-Omega`, is definite on each half separately with
  opposite signs (not predicted; on `S+` alone it is the same form);
* invariance algebra of `H+` inside spin(1,3)+spin(6,4): 3 + 15 + 6 = 24,
  so(3)+so(6)+so(4); the 3 base boosts and the 24 non-compact fibre
  generators are broken. Both splittings in `H+` depend on `u`: `gamma_t` is
  `gamma(u)`, `Pi_P` is the volume of `P_u`.
* All invariant forms: exactly 16 of the 16384 Clifford monomials commute
  with so(3)+so(6)+so(4), and `C` times them are the 16 candidates, so the
  list is complete. Positive cones: complex full spinor 16 real parameters,
  real full spinor 8, complex `S+` 4, real `S+` 2 (`a + b Pi_N`).
  The lift of the spatial reflection anticommutes with `Pi_N`; demanding it
  sets `b = 0`. That demand is a further choice.
* The family parameter of section 2 acts on spinors through `e5 f3`:
  `H_t = cosh t + sinh t e5 f3` is positive for every `t`, with a different
  compact subalgebra.
* Relation to phase660: `C Gamma_t J = +-Pi_N` on `S+` ((32,32) reproduced);
  the dressing is multiplication by `Pi_N`, a sign flip on the `Pi_N = -1`
  sector.

## 4. Kinetic usability on the base (item 3)

`K^a = H+ gamma_t^-1 gamma^a`: `K^t = 1`, `K^i = -e6 f_i`.

* Real symmetric, handedness-preserving, square +1, mutually anticommuting
  **[computed]**; hence `(k.K)^2 = |k|^2` and
  `det(w - k.K) = (w^2 - |k|^2)^32` on `S+` **[proved; dense check at three
  integer momenta]**. All roots real, squared speeds exactly 1, no
  u-dependence. A REAL anticommuting single-handed `S+` has a non-vanishing
  base kinetic term with positive time form (phase660's `C Gamma_a J` was
  symmetric but (32,32)). Same for complex `S+` and the full spinor.
* Covariance `B^T K^a + K^a B = rho(B)^a_b K^b` holds for 27 of 51
  generators: all base rotations AND boosts, and the 21 compact fibre
  generators; it fails for the 24 non-compact fibre generators
  **[computed]**. On the soldered branch a boost is (base boost) + (its image
  in so(6,4)), and that image is purely non-compact, so the boosts are broken
  there; the residual algebra is the diagonal so(3). The breaking is
  spontaneous: the operator is covariant when `u` is transformed too.

## 5. Fibre derivatives (item 4)

* `K^a` for the 4 directions of `N_u`: symmetric, square +1 (space-like
  behaviour). For the 6 directions of `P_u`: ANTISYMMETRIC, square -1
  **[computed]**. The covariant symbol squares to
  `k_base^2 + k_N^2 - k_P^2` **[proved; dense check]**.
* On a real `S+` no residual-covariant symmetric first-order matrix with a
  `P_u` index exists at all: 0 of the 8 handedness-preserving candidates
  **[computed]**.
* Table (H1 holds everywhere; defect = directions failing H2):

| field | symmetric/Hermitian directions | defect |
|---|---|---|
| real `S+`, covariant operator | t + 3 base + 4 `N_u` = 8 of 14 | 6 |
| complex `S+`, covariant operator | 8 of 14 | 6 (anti-Hermitian; imaginary roots if kept) |
| full spinor, covariant operator | 8 of 14 | 6 |
| complex field with the `P_u` terms multiplied by i | 14 of 14, symbol square `k_base^2 + k_N^2 + k_P^2` | 0, but a further choice with free relative coefficients |

No claim is made about what fibre dependence means.

## 6. The one-form spinor (item 5)

Real one-form spinor with values in `S+`, 896 real components; algebraic time
form = (spinor form) x (index metric) **[computed]**:

| spinor part | index | inertia |
|---|---|---|
| dressed | undressed (7,7) metric | (448,448) [base (64,192), fibre (384,256)] |
| dressed | fibre dressed, base undressed | (704,192) |
| dressed | both dressed (`g_E` on the base, `G(., theta .)` on the fibre) | (896,0) |

The invariance algebra of the fully dressed form is again so(3)+so(6)+so(4)
**[proved]**; dressing the BASE index breaks the base boosts even for an
abstract bundle. With the Dirac-type operator `K^a d_a (x) (dressed index
metric)` every component has squared speed 1 **[proved from section 4]**;
other dressed words carry free coefficients and can make speeds u-dependent
**[inferred, not computed]**.

Simplest dressed Rarita-Schwinger-type operator on the base-index components
(256), `zeta_b^T e6 gamma^[b gamma^d gamma^c] d_d zeta_c` with the undressed
base index **[computed]**: block-symmetric, so it does not vanish on a real
`S+` (the undressed `C`-based one is block-antisymmetric). Time form: 64 null
(time index); on the 192 space-index components `M^2 - M - 2 = 0` with trace
0, i.e. 64 of one sign and 128 of the other. **Indefinite before gauge
reduction; H1 fails as it stands.** Symbol: 64 gauge directions
`zeta -> zeta + d epsilon`; exact rank 192 at time-like and space-like sample
momenta, 160 at null ones; by base Lorentz covariance the rank drops exactly
on the null cone (squared speed 1). No canonical operator for the mixed
base/fibre index sector; none is claimed.

**Tension [computed parity types; conclusion inferred].** The gauge parameter
has the SAME handedness as `zeta`; the draft-type action cross-coupling pairs
OPPOSITE handedness. With base Lorentz covariance kept the dressed
intertwiners are `e6` times even fibre elements and still exchange handedness,
so the tension stands. If only the residual compact algebra is demanded an
equal-handedness cross term exists, but then `S+` and `S-` are isomorphic and
the assignment has no invariant meaning. Not resolved.

## 7. The family index with a positive norm (item 6)

* `S+ = (L;16) + (R;16bar)` restricts under so(6)+so(4) as
  `(L;4,2,1) + (L;4bar,1,2) + (R;4bar,2,1) + (R;4,1,2)`, 16 weights each
  (naming of 4/4bar and of the two su(2) factors is a convention; the computed
  fact is the correlation of the so(6) and so(4) chiralities) **[computed]**.
* Under so(3)+so(6)+so(4) `S+` and `S-` have IDENTICAL characters
  **[computed]**: the handedness is carried by the base boosts alone.
* **Abstract-bundle reading** (base Lorentz kept, internal algebra reduced to
  its compact part). The net count per real `S+` is +1 and is a statement
  about the module, so the dressing cannot change it **[proved]**; all states
  have positive norm **[computed]**. Invariant bilinears on real `S+`: 2
  symmetric (1, `Pi_N`), 2 antisymmetric (`Pi_P`, `J`); both antisymmetric
  ones commute with `K^i` (frame-shift `w = +-|k| +- mu`, no gap)
  **[proved]**; with the base boosts restored: 0 and 0 **[computed]**. No
  mass-type singlet. The phase660 caveats (counting rule, assignment,
  accompanying higher-spin and 144-type content) are untouched.
* **Soldered reading.** Diagonal so(3): real `S+` = 4 x spin-5/2 + 8 x
  spin-3/2 + 4 x spin-1/2; 40 symmetric and 56 antisymmetric invariant
  bilinears **[computed by characters]**. Full diagonal Lorentz algebra (no
  observer field needed): complexified `S+` =
  (5,2)+(3,2)+(3,4)+(1,4)+(2,5)+(2,3)+(4,3)+(4,1), each once, all symplectic:
  0 symmetric and **8 antisymmetric** invariant bilinears **[computed by
  formal characters; the Cartan charges derived by hand; both counts
  reproduced by the floating-point cross-check with an explicit embedding]**.
  Explicit member `C Gamma(g)` (the metric is an invariant vector of the fibre
  Sym^2): antisymmetric, square -1, anticommutes with every `K^i`, hence
  `w^2 = |k|^2 + mu^2` with the positive form: gap type **[computed +
  proved]**. A second, u-dependent one: `e6 e5`. **On the soldered branch a
  single real handedness is not protected.**

## 8. Verdict (item 7)

(i) Positive form from (g, u, lambda): **yes up to a family** - one real
parameter `s` in the splitting, one relative weight `b` in the form; natural
member `s = 0`, `b = 0`. If only the soldered residual so(3) is demanded the
cone is 40-dimensional.
(ii) Zero-form: **healthy on the base**, squared speed 1, for real `S+`,
complex `S+`, full spinor. Fibre: 4 of 10 directions.
(iii) One-form: **open**. (896,0) only with index and spinor both dressed;
the Rarita-Schwinger-type operator needs a gauge reduction that this study
does not supply.
(iv) Broken: the 24 non-compact internal generators; on the soldered branch
therefore the local boosts, spontaneously.
(v) Different from phase640: the dressing is the image of `u` under the
equivariant embedding SO(1,3)/SO(3) -> SO(6,4)/(SO(6)xSO(4)) (stabiliser
exactly so(3), boosts anticommute with `theta`) **[computed]**: 3 components
instead of 24. The singlet ambiguity adds one constant `s` (one more scalar
component if promoted to a field), and the form one constant `b`.
(vi) Hand-made inputs: 12 (section 9).
(vii) Open: interactions and back-reaction on `u`; the one-form gauge
structure and mixed sector; the handedness tension; phase658's unanalysed
fourth-order terms; the phase660 index densities; `P_u` derivatives for real
fields; anything that would select `s` and `b`.

## 9. Hand-made inputs

I1 the observer field. I2 the soldered branch. I3 lambda > 1/4. I4 the member
`s = 0`. I5 the weight `b = 0`. I6 demanding the full compact so(6)+so(4)
although the soldered residual algebra is the diagonal so(3). I7 one
handedness; real or complex. I8 `K^a = H+ gamma_t^-1 gamma^a`. I9 treatment of
fibre derivatives. I10 one-form index dressing. I11 the choice of the
"simplest" one-form operator. I12 naming and orientation conventions.

## 10. Predictions and history

All 20 predictions written before the run held, including the least certain
one (rank 160 at null momenta). Not predicted: that `C Omega gamma_t Pi_P` is
definite on each half-spinor; that no real first-order term along `P_u`
exists even with the reduced symmetry (check F2, added while writing the
program).

Changes before the final run, none affecting a criterion or a prediction:
the first build passed 33/33; the detail text of check B1 was then extended
(half-spinor definiteness of `+-Omega`, with an added assertion), and check
Z3 was rewritten because its first wording wrongly said the dressed
intertwiner preserves handedness (`e6` is odd, like `C`); the corrected check
asserts the parity types and invariances actually computed. Two coding slips
were fixed before the first build (a projector sign and a label count in R1).
The first floating-point cross-check script was killed for run time and
rewritten; its result did not exist before the exact run.

## 11. Least certain

* The Cartan charges of the diagonal Lorentz algebra inside so(6,4) used for
  the character counts (R5, R6) are derived by hand, not from an exact
  explicit embedding (which needs square roots). The floating-point
  cross-check supports 40/56 and 0/8, but it is not exact.
* "Gap type" is judged from anticommutation with the base `K^i` in the free
  operator only.
* Rank statements for the Rarita-Schwinger-type symbol are exact at six
  sample momenta and extended by covariance.
* Whether the soldered or the abstract reading is the relevant one is not
  decided here; the two give opposite answers on protection.
