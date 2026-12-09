# Phase639: Complex-Structure / Order-Parameter Completion Search

**This is our completion attempt "in the spirit of" the April 2021 draft. It
is not the author's theory.** The draft does not construct the complex
structure J, does not say what makes it compatible with the compact
reduction, and leaves the determinant condition optional (see the quoted
passages in `studies/phase633_draft_standard_model_group_intersection_audit_001/STUDY.md`).
Phase633 showed these three inputs are chosen. This phase asks whether
anything the theory already has could supply them, and evaluates each
candidate exactly.

Exact Lie-algebra and invariant-theory computation only. No measured quantity
is used or predicted. `promotedPhysicalMassClaimCount = 0`. Not wired into
the generator, traversal, package or integrity surfaces.

Evidence tags used below: **computed** (exact, in code), **proved** (short
argument given here, resting on computed dimensions), **recalled** (standard
or from an earlier phase, not recomputed), **inferred**, **unresolved**.

## Conventions

- Fibre: `N = Sym^2(T*X)` at a point, `g = diag(+,-,-,-)`, trace-reversed form
  `<h,k> = tr(g^-1 h g^-1 k) - (1/2) tr(g^-1 h) tr(g^-1 k)`, inertia (6,4).
  All fibre computations use the coordinate basis and its rational Gram
  matrix; no orthonormal basis is used (it needs sqrt 2). Where sqrt 2 is
  unavoidable (the split J), elements of Q(sqrt 2) are carried as pairs of
  rational matrices and all identities are checked as rational identities.
- Internal algebra: `so(p,q)` with `eta = diag(+^p, -^q)`, basis
  `X_ij = E_ij eta`, Cartan involution `theta(X) = eta X eta`.
- Potential: `V = mu2 tr(Phi^2) + a (tr Phi^2)^2 + b tr(Phi^4)`. This is the
  task's potential with the sign of the quadratic coefficient made explicit:
  in the compact case `tr Phi^2 < 0`, so `mu2 > 0` is the symmetry-breaking
  sign. Both signs of `mu2` are covered. The Pfaffian (degree 5) cannot enter
  a quartic potential, so "Pfaffian term included" and "excluded" coincide at
  this order.
- Orbit labels: `E(r,s)` = orbit of `theta J_W`, `J_W` an orthogonal complex
  structure on a subspace of signature (2r,2s); `H(k)` = orbit of
  `lambda K_W`, `K_W^2 = +1` on a subspace of signature (k,k).
- J for the representation tables: `J = J6 + J4`, `J6 = E01+E23+E45`,
  `J4 = E67-E89` (phase633 "JR+": su(2)_L unbroken), `Y = 2 J6 - 3 J4`.

## Results

### A. Canonical geometry on the fibre

A1 (computed + proved).
- Split: negative 4 = span(g, u.e_i), positive 6 = span(s, five spatial
  traceless), `s = u.u - g/4`. It depends on u: every boost moves it. Among
  so(3)_u-invariant splits there is a one-parameter family (the so(3)-scalars
  form a (1,1) plane); taking the trace line as the negative scalar line is
  the so(1,3)-invariant choice. So **the trace line plus an observer u give
  the maximal compact reduction canonically** (theta_u is a Cartan involution
  commuting with so(3)_u; fixed algebra of dimension 21).
- Invariance ladder for compatible J (J^2 = -1, J orthogonal):

  | invariance required | result | reason |
  |---|---|---|
  | so(1,3) | none | trace line is an invariant line |
  | so(3)_u | none | Casimir eigenspaces of dimension 2, 3, 5 |
  | maximal torus (rotation + boost) = stabiliser of a 2-plane or of a non-null two-form | none | boost eigenvalue 2 has a 1-dimensional eigenspace |
  | stabiliser of a null vector | none | invariant plane span(g, l.l) has a 1-dimensional radical |
  | stabiliser of a null line | none | invariant vectors form a line |
  | so(2) (u and a spatial axis) | continuous: 32 components, 16 of dimension 2 and 16 of dimension 4 | weight-0 block is R^(2,2), carrying O(2,2)/U(1,1) |
  | so(2) and commuting with theta_u | **finite: 32 (16 up to sign)** | five definite 2-planes, two complex structures each |

  The 32 split J are `sum_i (+/-) R_i / sqrt(c_i)` with
  `c = (8, 9/2, 4, 4, 4)`; two coefficients are irrational (in Q(sqrt 2)).
  The dimensions are computed; "32 components, one split J in each" is proved
  from the block structure and is not coded.
- Interpretation: no null direction, null vector, 2-plane, two-form
  (self-dual or not) or observer alone determines J. An observer plus a
  spatial axis gives a finite set of 32, i.e. five independent sign choices
  remain. **No single J is canonical.**

A2 (computed). The centraliser of so(3)_u in so(N) is one-dimensional. Its
generator acts in the plane span(trace g, u.u) and is a **boost**
(`tr G^2 = 6 > 0`, theta-odd), because that plane has signature (1,1). Its
centraliser is 29-dimensional (so(5,3)+so(1,1)); the compact part
so(5)+so(3) has dimension 13 and rank at most 3, so it cannot contain
su(3)+su(2)+u(1) (rank 4). The phase633 hypercharge generator and J are
elliptic; G is hyperbolic. Read literally on this fibre, the "one
distinguished dimension" hint supplies the compact reduction (with u), not J
and not a u(1). (That a compact subalgebra of the centraliser is conjugate
into its maximal compact subalgebra is recalled.)

A3 (computed). On Lambda^2 in signature (1,3): `star^2 = -1`, star commutes
with so(1,3), but the natural form is (3,3) and star is an anti-isometry of
it. `Hom_so(1,3)(Lambda^2, N) = Hom(N, Lambda^2) = Hom(T*, N) = 0`;
`Hom(Lambda^0, N)` is the trace line. T* is of real type (commutant R).
Reason: Lambda^2 (x) C = (1,0)+(0,1), T* = (1/2,1/2), N = (0,0)+(1,1).
**No.** And if the internal Spin(6,4) is independent of the tangent frame
group, as the draft's `Spin(1,3) x Spin(6,4)` effectively treats it, then no
spacetime tensor transforms under so(6,4) at all and nothing in part A can
select J: only an internal order parameter can.

### B. Order parameters

B1 (proved + computed). The critical equation is the matrix identity
`(2 mu2 + 4a tr Phi^2) Phi + 4b Phi^3 = 0`. For `mu2 != 0`, `b != 0` it
forces Phi semisimple with `Phi^2 = c P` for a single real c (a nilpotent
solution would need `mu2 = 0`), so the nonzero critical orbits are exactly
the E(r,s) and H(k), with `theta^2 = mu2/(2(2ak+b))` resp.
`lambda^2 = -mu2/(2(2ak+b))`, `k = r+s`, and critical value
`-k mu2^2/(2(2ak+b))`. The code cross-checks this on every Cartan class
(six for so(6,4); the list of classes is recalled, the completeness proof
does not depend on it), verifies the gradient and Hessian formulas against
the exact polynomial at random integer points, and computes stabilisers and
Hessian inertias. The Hessian is `2s (b Q1 + a Q2)` with parameter-free
rational forms; Q2 has rank one along Phi, and the radial direction
decouples for every orbit (computed), so the inertia in each sign region is
exact, not only sampled.

Control, compact so(10) (computed): stabilisers u(1)+so(8), u(2)+so(6),
u(3)+so(4), u(4)+so(2), u(5) (dimensions 29, 19, 15, 17, 25). For `b > 0`
the u(5) orbit is a strict local minimum modulo the group (transverse
inertia (25,0)) and has the lowest critical value in the bounded region; for
`b < 0` the so(8)+so(2) orbit is ((29,0)); k = 2, 3, 4 are saddles for both
signs. This is the textbook pattern.

B2, so(6,4) (computed):
- 15 nonzero critical orbit types: 11 elliptic, 4 hyperbolic (table in the
  output JSON with stabiliser, dimensions and inertias per region).
- **V is unbounded below for every a, every mu2 and every b != 0.** Explicit
  elements: A (eigenvalues +-1+-i) with `tr A^2 = 0, tr A^4 = -16`; B (one
  rotation plane plus one boost plane) with `tr B^2 = 0, tr B^4 = 4`. V
  vanishes identically on nilpotent elements, so it is never proper. For
  `b = 0` the potential depends on `tr Phi^2` only and selects no orbit.
- **No critical orbit is a local minimum modulo the group, in any region.**
  The zero field is not one either (the quadratic term is indefinite).
- The compatible-J orbit E(3,2) (stabiliser u(3,2), orbit dimension 20) is
  critical iff `mu2/(10a+b) > 0`; its transverse Hessian has inertia
  (13,12) for `mu2 > 0` and (12,13) for `mu2 < 0`, for both signs of b.
  Analytically the transverse form on su(3,2) is `-4 b theta^2 tr X^2`,
  proportional to the (indefinite) trace form.
- Relative to the invariant kinetic form `-tr((dPhi)^2)`, which is negative
  on non-compact directions, E(3,2) has transverse curvature of one relative
  sign on all 25 directions iff `b > 0, mu2 > 0` (the region where u(5) wins
  in the compact control). Then 12 transverse directions are ghost-like and
  the energy is unbounded below. Other orbits with this property: E(1,0) and
  E(0,1) for `b < 0, mu2 > 0`; H(1) for `b > 0, mu2 > 0, 2a+b < 0`.
- Input 2 is **not automatic**. Each critical J is elliptic (proved), but V
  is constant on the whole 20-dimensional orbit, and the J compatible with a
  given compact reduction are an 8-dimensional subfamily. Explicit non-split
  J (boost conjugate, centraliser in so(6)+so(4) of dimension 6 instead of
  13). The cross-invariant `f(J) = tr(J theta(J))` satisfies `f <= -10` with
  equality iff J is split (proved), with second variation of inertia
  (0,12,8) at split J (computed). A coupling `-c tr(Phi theta(Phi))`, `c > 0`,
  would align them; `c < 0` is a runaway. The sign is an input.

B3 (computed). Vectors invariant under su(3)+su(2)+u(1)_Y but not under the
u(1) generated by J:

| rep | SM-invariant | also J-invariant | removes exactly the J-u(1) | among draft bosons |
|---|---|---|---|---|
| 10 | 0 | 0 | no | yes (Lambda^1) |
| 16 (complex) | 1 | 0 | **yes** (charges J6 3/2, J4 1, J 5/2 in magnitude, Y 0, Q 0) | no; fermion bilinear needed |
| 45 | 2 | 2 | no | yes (Lambda^2) |
| 54 | 1 | 1 | no | no |
| 120 | 0 | 0 | no | yes (Lambda^3) |
| 210 | 3 | 3 | no | yes (Lambda^4) |
| 126 + conjugate = Lambda^5 | 2 real | 0 | **yes** (J-charge 5) | **yes (Lambda^5)** |

The Lambda^5 singlet plane is span(Re Omega, Im Omega) for the complex volume
form Omega of C^(3,2): exactly what the draft's section 11.4 calls
"privileging a complex volume form". Its stabiliser in so(6,4) is su(3,2)
(dimension 24); inside so(6)+so(4) it is exactly su(3)+su(2)+u(1)_Y
(dimension 12); its norm is non-null. The centraliser of su(3,2) is the line
of J, so **a five-form on this orbit supplies inputs 1 and 3 together.**
That every form degree of the normal 10 occurs in ad = u(64,64) is recalled
from phase630; that a Lorentz-scalar component of such a field is available
as an order parameter is inferred.

B4 (computed, not solved). Breaking to the maximal compact subalgebra needs
an so(6)+so(4)-invariant vector: only the 54 (absent) and Lambda^4 (present;
the volume form of the negative 4-plane, stabiliser exactly so(6)+so(4))
have one among the listed representations. Electroweak-type breaking needs a
vector invariant under su(3)+u(1)_Q but not the SM algebra: 10 (2 real, in
the negative 4), 16 (1 complex), and all larger listed representations.

## Verdict table

| input | supplied canonically | by an order parameter | evidence |
|---|---|---|---|
| 1. J | **no** | representation present (Lambda^2 or Lambda^5 of the normal 10), but for the adjoint quartic potential the J orbit is only a saddle of an unbounded potential, with 12 ghost-like transverse directions; five-form potential not analysed | computed, proved; dynamics unresolved |
| 2. compatibility with compact reduction | compact reduction: yes given trace line + u; compatibility: **no** | not automatic; needs a cross-coupling of one chosen sign between two present order parameters (Lambda^4 and Lambda^2/Lambda^5) | computed, proved; existence of the coupling in a full action inferred |
| 3. determinant condition | **no** | **yes: Lambda^5 (126 + conjugate), present among the draft's bosonic form degrees**; the 16 would need a fermion bilinear; potential not analysed | computed; recalled; unresolved |

Blunt summary: nothing canonical produces J. The right representations are
present in the draft's bosonic content, and the five-form does two jobs at
once, but the one potential we could analyse completely does not have the
required vacuum as a minimum and is unbounded below because the group is
non-compact. "An order parameter exists" is established at the level of
representation content only.

## Predictions

`predictions_before_run.txt` was written before any code ran. All twelve
held (the program prints and stores each). One result was not predicted:
the H(1) orbit is also free of relative-sign instabilities in the region
`b > 0, mu2 > 0, 2a+b < 0`.

Disclosure: the first execution reported 5 failed checks and 3 refuted
predictions (P2, P3, P10). The cause was a bug in a helper written for this
phase (`Lx.Inverse` did not reduce the augmented columns), which corrupted
the Gram inverse and one boost inverse. The helper was fixed; no prediction,
check or threshold was changed.

## Limitations

- Part A assumes the normal fibre carries the Sym^2 action of the tangent
  frames. It rules out invariant J, not J supplied as extra data.
- "32 components" for the so(2) case and "every invariant J is conjugate to
  a split one within its component" are proved by hand, not coded.
- Only the quartic single-adjoint potential is analysed. No five-form,
  four-form or coupled potential is analysed; higher-order invariants,
  gradient terms, gauge-field back-reaction and quantum effects are out of
  scope.
- The relative-sign criterion uses the invariant kinetic form; it is a
  statement about quadratic fluctuations, not about stability.
- Whether the draft's action contains any of these couplings is not examined.
- B4 is a list of requirements, not a solution.

## Run

```
cd studies/phase639_complex_structure_order_parameter_completion_search_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase639_complex_structure_order_parameter_completion_search_001/Phase639ComplexStructureOrderParameterCompletionSearch.csproj
```

Outputs: `output/complex_structure_order_parameter_completion_search.json`,
`output/complex_structure_order_parameter_completion_search_summary.json`.
Linked read-only: `../phase633_draft_standard_model_group_intersection_audit_001/Exact.cs`.
