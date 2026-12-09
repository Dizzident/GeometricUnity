# Phase641: Compact-Reduced Five-Form Vacuum Completion

**This is our construction "in the spirit of" the April 2021 draft. It is not
the author's theory.** The draft has five-forms among its bosonic form degrees
and speaks of "privileging a complex volume form"; it gives no potential, no
vacuum and no reduction to a compact group. Phase633/639 showed that the real
part `v0 = Re Omega_J` of a complex volume form on the normal fibre has
stabiliser exactly `su(3)+su(2)+u(1)_Y` inside `so(6)+so(4)`, and that with
the non-compact group every quartic potential is unbounded below.

**Assumption of this phase:** the internal symmetry has been reduced to the
compact algebra `k = so(6)+so(4)` (dimension 21) and all invariant forms are
the positive-definite K-invariant ones. Whether a mechanism for that reduction
exists is the subject of phase640 and is not examined here.

Exact integer/rational computation only. No measured quantity is used or
predicted. `promotedPhysicalMassClaimCount = 0`. Not wired into the generator,
traversal, package or integrity surfaces.

Evidence tags: **computed** (exact, in code; "sampled" where only sample
points are used), **proved** (short argument given here from computed
ingredients), **recalled**, **inferred**, **unresolved**.

## Correction to the task statement

The task asked for an orbit of dimension `45 - 12 = 33`. That uses
`dim so(10) = 45`. The symmetry here is `k = so(6)+so(4)`, of dimension
**21**, so the orbit of `v0` has dimension **9** and there are **243**
non-orbit directions, not 219. (**computed**: rank of `k.v0` is 9.)

## Conventions

- `R^10 = R^6 + R^4`, Euclidean inner product, basis `e_0..e_9`; five-forms in
  the monomial basis `e_I` (orthonormal). `L_ab = E_ab - E_ba`.
- `J = J6 + J4`, `J6 = L01+L23+L45`, `J4 = L67-L89` (phase639 convention),
  `Omega = (e0+ie1)(e2+ie3)(e4+ie5)(e6+ie7)(e8-ie9)`, `v0 = Re Omega`
  (16 coefficients `+-1`, `|v0|^2 = 16`), `Y = 2 J6 - 3 J4`. `|Y|` is quoted
  in the unit where the doublet of the vector 10 has `|Y| = 1/2`.
- `su(2)_L` = self-dual generators of `so(4)` (commutes with `J4`),
  `su(2)_R` = anti-self-dual ones.
- `q(w) = |w|^2`; `q_X` = squared norm of the component in `X`.

## 1. Decomposition (computed)

`Lambda^5(R^10) = sum_{p+q=5} Lambda^p(R^6) (x) Lambda^q(R^4)`:

| name | space | real dim | su(4) x su(2)_L x su(2)_R | type |
|---|---|---|---|---|
| A1 | Lambda^1 (x) Lambda^4 | 6 | (6;1,1) | real |
| A5 | Lambda^5 (x) Lambda^0 | 6 | (6;1,1) | real |
| B2 | Lambda^2 (x) Lambda^3 | 60 | (15;2,2) | real |
| B4 | Lambda^4 (x) Lambda^1 | 60 | (15;2,2) | real |
| CL | Lambda^3 (x) Lambda^2_sd | 60 | (10;3,1) + conjugate | complex |
| W | Lambda^3 (x) Lambda^2_asd | 60 | (10;1,3) + conjugate | complex |

Total 252. Irreducibility over R and the labels come from exact Weyl-character
counting (commutant dimensions 1,1,1,1,2,2; `End_k(Lambda^5)` has dimension
12). **v0 lies entirely in W** (squared projection 16 on W, 0 elsewhere).
Stabiliser of `v0` in `k`: dimension 12, equal to the independently defined
`{X in k : [X,J] = 0, tr(XJ) = 0}`, derived algebra `su(3)+su(2)_L` (8+3),
centre spanned by `Y`. This reproduces phase639's b3 result in a compact
Euclidean realisation. Orbit dimension 9.

## 2. Automatic criticality (computed + proved)

The `h`-fixed subspace of `Lambda^5` has dimension `d_h = 2`: it is
`span(Re Omega, Im Omega)`. `Im Omega = -J.v0/5` is an orbit direction (`J`
is in `k` and normalises `h`). So the `h`-fixed part of the slice is the line
of `v0`. **Proved** (symmetric criticality): the gradient at `v0` of any
K-invariant function is `h`-fixed and orthogonal to the orbit, hence radial.
`v0` is a critical direction of **every** K-invariant function; criticality of
a potential is one radial equation. (Also checked directly: the gradient of
each of the 7 basis quartics at `v0` is radial.)

## 3. Invariants (computed)

Method: multiplicity of the trivial representation in `Sym^d` from the weight
multiset, `sum_w sgn(w) m(rho - w rho)`. Controls: SO(3) on the 5 gives
0,1,1,1,1,2 in degrees 1..6 (Molien series `1/((1-t^2)(1-t^3))`); SO(4) on
`R^4` gives 0,1,0,1; so(10) on `Lambda^5` gives 0,1,0,6.

| space | deg 2 | deg 3 | deg 4 |
|---|---|---|---|
| Lambda^5 under K | 8 | 0 | 253 |
| W | 1 | 0 | 7 (5 invariant under the phase rotation of W, 2 of determinant type) |
| CL | 1 | 0 | 7 |
| B2, B4 | 1 each | 0 | 4 each |
| A1, A5 | 1 each | 0 | 1 each |

The 8 quadratic invariants are the six component norms plus the two cross
terms A1-A5 and B2-B4. There is **no cubic invariant** (`-1` is in K), so the
general quartic potential is `V = (quadratic) + sum l_a Q_a`. It is bounded
below iff the quartic part is `>= 0` on the unit sphere and the quadratic part
is `>= 0` where the quartic part vanishes; strict positivity of the quartic
part on the sphere is sufficient and is an open condition on the couplings
(**proved**, standard; compactness of the sphere uses positive-definiteness).

Mixed quartics involving W, **counted but not enumerated**: type `W^3 X`: 4
(2 with A1, 2 with A5); type `W^2 X Y`: 47. The `W^3 X` invariants were not
anticipated by the hand estimate made before the run.

`h`-invariant quadratic forms (the curvature parameters symmetry allows at
`v0` for arbitrary invariant functions): 34 on the 243-dimensional slice, 7 on
the 51-dimensional slice inside W.

## 4. Stability at v0

**Complete on W (computed).** 96 explicit quartics `tr(M M^T M M^T)`, built
from the six flattenings `M` of a (3,2)-form with the invariant complex
structure `I = star_6` inserted, have exact rank 7 at 16 integer points; the
character count is 7; so the 7 selected forms are a basis of all quartic
K-invariants on W. For each, the Hessian at `v0` (after eliminating the
quadratic coefficient by the radial equation) annihilates the 9 orbit
directions and is a scalar on each `h`-block:

| block of W | real dim | role |
|---|---|---|
| (1,1) Y=0 | 2 | radial (1) + orbit (1) |
| (3,1) Y=2/3 | 6 | orbit |
| (1,1) Y=1 | 2 | orbit |
| (3,1) Y=1/3 | 6 | physical |
| (3,1) Y=4/3 | 6 | physical |
| (6,1) Y=1/3, 2/3, 4/3 | 12 each | physical |
| (1,1) Y=2 | 2 | physical |

The linear map (7 couplings) -> (7 block curvatures) has **rank 5, kernel 2**.
Two relations hold for every quartic K-invariant potential on W (W-W block):

```
2 k[(3,1)1/3] - 2 k[(6,1)1/3] + k[(6,1)4/3] = 0
2 k[(3,1)1/3] - 2 k[(3,1)4/3] + k[(1,1)2]   = 0
```

`v0` is a strict local minimum modulo K, within W, exactly on the open cone
where all seven curvature rows (table `curvatureMap` in the output) are
positive; the cone is non-empty (next paragraph).

**Explicit stable point on all of Lambda^5 (computed).**
`V = -mu2 q + l1 q^2 - l2 Fhat + m2 (q - q_W)` with `Fhat = F16/16^2`,
`F16(w) = tr((A^dagger A)^2)`, `A(w) = sum w_I Gamma_I` restricted
`S+ -> S-` (the fermion-bilinear matrix of the five-form). At
`mu2 = 32, l1 = 2, l2 = 1, m2 = 64`: `v0` is critical, `V(v0) = -256`, the
exact 252x252 Hessian annihilates the 9 orbit directions and has inertia
**(243, 0, 9)**. Block curvatures inside W: 128 (radial), 32, 64, 64, 64, 64,
64. Hessian entries were cross-checked against a generic exact
finite-difference second derivative (8 random direction pairs, sampled) and
against the W-coordinate curvature map (all entries).

**Global minimum (proved from computed ingredients).** For `l1 > l2 > 0`,
`m2 > 0`, `mu2 > 0`:
`V = [-mu2 q + (l1-l2) q^2] + l2 (q^2 - Fhat) + m2 (q - q_W)`.
Computed: `tr(A^dagger A) = 16 q` on all 252x252 basis pairs; `A` is
K-equivariant; `A(v0)` has rank 1 and `Fhat(v0) = q(v0)^2`. Hence
`Fhat <= q^2` with equality iff `rank A = 1`, and
`V >= -mu2^2/(4(l1-l2))` with equality iff `w` is in W, `A(w)` has rank one
and `q` is fixed. Hand argument: a rank-one symmetric bilinear `x (x) x` lies
in W iff `x = a (x) b` is decomposable in the (4,1,2)-type half of the 16, and
unit vectors of that form are one orbit of `SU(4) x SU(2)_R`. So **the orbit
of `v0` is the unique global minimum and V is bounded below** on this open
family. The last step (single orbit) is by hand, not coded.

**Not forced (computed).** With the sign of `l2` reversed
(`mu2 = 96, l1 = 2, l2 = -1, m2 = 192`, still bounded below) `v0` is still
critical but its Hessian has inertia (193, 50, 9).

**Scope.** The 47 `W^2 X Y` and 4 `W^3 X` mixed quartics are not enumerated.
Outside W only the norm portal `m2 (q - q_W)` is used; it makes all 192
directions outside W positive, which suffices for the positive answer. The
full stability region in the 253-dimensional coupling space is **unresolved**.
`W^3 X` couplings would mix the (3,1) Y=1/3 block of W with A1/A5.

## 5. Competing strata (computed; 15 directions examined)

Exact stabiliser, fixed space, ray minimum and (where critical) Hessian
inertia at both coupling points; full table in the output JSON.

| direction | component | stabiliser dim | value at stable point | Hessian there |
|---|---|---|---|---|
| v0 | W | 12 | -256 | (243,0,9) minimum |
| Re(omega3)^(e67-e89): same su(3)+su(2)_L, other u(1) | W | 12 | -512/3 | (229,2,21) saddle |
| sum of 2 / 3 / 4 orbit-type weight vectors | W | 8 / 7 / 9 | -512/3, -768/5, -1024/7 | saddles |
| e012^(e67-e89) | W | 10 | -2048/15 | (193,29,30) saddle |
| mirror Re Omega_J' (unbroken su(3)+su(2)_R+u(1)) | CL | 12 | not condensed (0) | - |
| e01234, e0^e6789 (so(5)+so(4)) | A5, A1 | 16 | 0 | - |
| e01^e678, e0123^e6, Kaehler-type | B2, B4 | 10, 10, 12, 12 | 0 | - |
| e012^e67 | CL+W | 8 | 0 | - |

At the stable point `v0` is the lowest of all examined and the only examined
critical point without negative directions (consistent with the proof). At
the reversed point the lowest examined is `e012^(e67-e89)` (-18432/17 against
-768 for `v0`), critical with inertia (222,0,30): no negative direction but
19 flat non-orbit directions, so its status at that special point is
**unresolved**.

Fixed vectors in `Lambda^5`: `su(4)`: none; `so(6)+so(3)`: none;
`su(3)+su(2)+su(2)+u(1)`: none; `so(5)+so(4)`: a plane (one line in A1, one
in A5). The mirror direction has the same value as `v0` for any potential
symmetric under exchange of the two `su(2)` factors; here it is disfavoured
only because `m2` was put on CL and not on W. The list is not a
classification of all strata.

**Answer to "forced, one of a few, or one of many":** not forced. The vacuum
is always critical, is the global minimum on an open coupling region, and is
selected by (i) which of the six components carries the negative quadratic
coefficient (W rather than its mirror CL or A/B) and (ii) the sign of one
quartic combination. Within W, among the directions examined, it is the only
local minimum on that side.

## 6. What the vacuum supplies (computed)

(a) Fermion bilinear: `A(v0)` on a 16 has exactly one nonzero entry in the
weight basis (rank 1). The state it acts on has weights
`(-1/2,-1/2,-1/2,-1/2,+1/2)`, is annihilated by all of `h` (the Standard Model
singlet, right-handed-neutrino direction; `J`-charge -5/2, `Y = 0`), and its
image has the opposite weights: a Majorana-type self-pairing of the singlet.
The other 15 states get no mass-type pairing.

(b) Broken generators (9), by `h`-content: one complex colour triplet,
`|Y| = 2/3`, inside `su(4)`, `J6`-charge 2 (these vector fields connect the
colour-triplet and colour-singlet states of a family and so carry both baryon
and lepton number; **inferred** from the computed charges); one charged
colour-singlet pair, `|Y| = 1`, inside `su(2)_R`; one neutral combination of
`J6` and `J4` orthogonal to `Y`. Mass-squared form `|X.v0|^2/(N(X)|v0|^2)`,
`N(X) = tr(X^T X)/2`: 1 (triplet), 1 (charged pair), and
`(3 g4^2 + 2 gR^2)` for the neutral one with separate couplings (5 at equal
couplings); `Y` stays massless. Group-theory numbers in arbitrary units, not
predictions of any measured quantity.

(c) `su(2)_L` and `Y` annihilate `v0`: **electroweak breaking is not
achieved.** A colour-singlet `su(2)_L` doublet with `|Y| = 1/2` occurs in the
vector 10 (phase639) and also inside B2 and B4 of `Lambda^5` (4 real
dimensions each), none in W.

## 7. Controls (computed)

- Stabiliser reproduces phase639 (dimension 12, equal to the independently
  defined algebra).
- Counting method reproduces SO(3), SO(4) and so(10) cases (section 3).
- Toy potential, SO(3) on the 5, `V = -9 tr S^2 + (tr S^2)^2 + 2 tr S^3`,
  through the same finite-difference Hessian and orbit-kernel code:
  `diag(1,1,-2)` has stabiliser so(2), inertia (3,0,2) (minimum);
  `-3/4 diag(1,1,-2)` has inertia (1,2,2) (saddle). Textbook pattern.

## Predictions

`predictions_before_run.txt` was written before any code was compiled. All
twelve held on the first execution; no check or threshold was changed
afterwards (two later edits only added table fields and reworded one
message). Not predicted: the 4 quartic invariants of type `W^3 X` (a hand
estimate made while planning said none; the count is right, the estimate
missed the mixed holomorphic/antiholomorphic type).

## Limitations

- The compact reduction is assumed, not derived.
- Tree-level polynomial potential of degree 4 only; no gradient terms, gauge
  back-reaction or quantum effects.
- Mixed quartics between W and the other components are counted, not
  enumerated; the stability region outside the explicit family is unresolved.
- Competing strata: 15 directions examined, not a classification.
- "Single orbit of rank-one elements in W" is a hand argument.
- Whether the draft's action contains any such potential is not examined.

## Run

```
cd studies/phase641_compact_reduced_five_form_vacuum_completion_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase641_compact_reduced_five_form_vacuum_completion_001/Phase641CompactReducedFiveFormVacuumCompletion.csproj
```

About 3 seconds. Outputs:
`output/compact_reduced_five_form_vacuum_completion.json`,
`output/compact_reduced_five_form_vacuum_completion_summary.json`.
Linked read-only: phase633 `Exact.cs`, phase639 `Common.cs`.
