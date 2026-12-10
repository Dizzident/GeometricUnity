# Phase652 — soldered branch: what the bundle-of-metrics geometry fixes on a section

**Status of this document.** An exploration of one branch of the April 2021
draft (the branch in which the fibre is literally the space of metrics and
nothing internal is independent of four-dimensional geometry), carried out
under the explicitly listed choices of section 6. It is not the author's
theory, it is not a prediction, and no number here is compared with any
measurement. Every number is a property of the stated construction at the
stated order (classical, restriction to a section, second order in
derivatives of the 14-dimensional metric). `promotedPhysicalMassClaimCount = 0`.

Labels: **[proved]** short argument given here and confirmed exactly;
**[computed]** exact rational computation (jets, finite linear algebra);
**[recalled]** standard result quoted, not re-derived; **[inferred]**
reasoning not machine-checked; **[unresolved]**.

Run: `dotnet run --no-build -c Release --project studies/phase652_soldered_branch_induced_gravity_ratio_audit_001/Phase652SolderedBranchInducedGravityRatioAudit.csproj`
(about one second; 22/22 checks; 10/10 predictions held).

## 1. Geometry taken from the draft

* Fibre metric (draft eq. 3.8): "Frobenius inner product ... double
  contraction against the metric represented by the point", `<A,B> = Tr(A.B)`
  in an orthonormal basis. The natural one-parameter family containing it is
  `G_lambda(h,k) = tr(g^-1 h g^-1 k) - lambda tr(g^-1 h) tr(g^-1 k)`.
* Signature at a (1,3) point **[proved + computed]**: the traceless part has
  signature (6,3) for every lambda; the trace direction is orthogonal to it
  with norm `4(1 - 4 lambda)`. So: (7,3) for lambda < 1/4; degenerate at
  lambda = 1/4; (6,4) for lambda > 1/4. With the (1,3) base, total (7,7)
  exactly for lambda > 1/4.
* What the draft fixes. Around eq. 3.9 and in section 3.5 the draft says the
  traceless part has a fixed signature and that there is "a freedom to assign
  either a (0,1) or (1,0) signature to the trace component", chooses the
  option giving (4,6) (later written (6,4)), and adds in a footnote that this
  is "one of the few non-forced choices". **The literal Frobenius form
  (lambda = 0) gives (7,3), i.e. the option the draft discards.** The draft's
  choice is the opposite trace sign, which in this family is the open
  half-line lambda > 1/4. The draft fixes that sign only; it gives no value of
  lambda. (An overall sign of the fibre metric exchanges (6,4) and (4,6); the
  draft uses both spellings.)
* Horizontal part (draft eq. 3.7): `H* = pi*(T*X)`, which "at the point g in Y
  carries an induced metric g". This is the *tautological* horizontal metric:
  the horizontal space at the fibre point g is measured with g itself. The
  chimeric bundle `C = V + H*` (eq. 3.10) carries `G + g` without any
  connection.
* Identification with the tangent bundle (draft after eq. 3.14): "When a
  metric is chosen below on X ... the Chimeric bundle and Tangent are given a
  natural isomorphism via the Levi-Civita connection". So a metric on the
  manifold Y needs a connection on X at every point of Y. The draft supplies
  the Levi-Civita connection of the chosen metric (the section) and is silent
  about anything else off the section. **Choice made here:** the Levi-Civita
  connection of the section, acting as a linear connection on Sym^2 T*X, is
  used on the whole fibre. The resulting metric on Y at (x,g) is
  `g(dx,dx) + L G_lambda(Dg,Dg)`, `D` the covariant differential of the
  section's connection. `L` is a constant with the dimension of a squared
  length: `G_lambda` is invariant under `g -> c g` while the horizontal part
  is not, so a relative scale is unavoidable and the draft gives none.
* This projection is **not** a Riemannian submersion (the horizontal metric
  varies along the fibre). Fibres are totally geodesic (the connection acts on
  the fibre by isometries of `G_lambda`) **[proved; confirmed by the
  vertical-vertical block]**. A frozen variant (horizontal metric = section
  metric), which is a Riemannian submersion, was also computed.

## 2. The fibre GL(4,R)/O(1,3) as a symmetric space

With `X = g^-1 h`:

* Levi-Civita connection `nabla_h k = -(1/2)(h g^-1 k + k g^-1 h)` for every
  lambda != 1/4 (the trace one-form is parallel), hence
  `R(X,Y)Z = -(1/4)[[X,Y],Z]`, the same (1,3) tensor for all lambda
  **[proved by hand; computed from jets of G_lambda in 38 cases: n = 2,3,4,
  definite and (1,n-1) signatures, 7 values of lambda]**.
* Ricci `= -(n/4)(tr(XY) - (1/n) trX trY)`: proportional to the traceless
  form only, zero on the trace direction, independent of lambda **[computed]**.
* Scalar curvature `= -n(n-1)(n+2)/8`: **-9 for n = 4**, for every lambda and
  for both the definite and the (1,3) point (an overall sign flip of the fibre
  metric flips it). Controls: -15/4 (n = 3), -1 (n = 2) **[computed]**.
* Control: Gaussian curvature of the traceless n = 2 factor is -1/2 in this
  normalisation; the trace line is flat **[computed]**.
* Sectional curvature `K = (1/4) tr([X,Y]^2) / (G(X,X)G(Y,Y) - G(X,Y)^2)`.
  Definite point with definite fibre metric: 600 random rational planes all in
  [-1/2, 0] **[computed sample; the range itself is recalled]**. (1,3) point:
  unbounded of both signs — exact rational pencil of planes through a
  degenerate plane with values -250000 and +250000 on either side
  **[computed]**; lambda enters only through the denominator.

## 3. Sections

* (a) First order **[proved + computed]**: `D(section) = nabla g = 0`. The
  section is horizontal for its own connection, its graph carries the section
  metric, and every first-derivative invariant of the pull-back vanishes. A
  non-trivial first-order invariant would need a second, independent
  connection, which the draft does not provide.
* The curvature of the horizontal distribution at the fibre point g is the 4D
  Riemann tensor acting on g. **It vanishes on the section** (the curvature
  annihilates its own metric) and is non-zero in every direction off it
  **[proved + computed]**. So the O'Neill A-tensor, whose norm was expected to
  produce the terms quadratic in 4D curvature, is zero exactly where one
  restricts.
* (b) Second order **[derived by hand before the run, then computed
  exactly]**:

  `R_Y | section = R_X + C(lambda)/L`, with
  `C = -(25 - 90 lambda) / (2 (1 - 4 lambda))`,

  i.e. `a = 1`, constant `C/L`, and **b1 = b2 = b3 = 0 identically**.
  Pieces (c = lambda/(1-4 lambda)): horizontal-horizontal `R_X + 3(1/2 - c)/L`
  (Gauss equation for the graph, whose second fundamental form is a constant
  tensor of size 1/L; the graph is neither totally geodesic nor minimal),
  vertical-vertical `-9/L`, mixed `-(10 + 4c)/(4L)` counted once.
  General n: `C = n(n-1)/4 (1/2 - c) - n(n-1)(n+2)/8 - (n(n+1)/2 + c n)/2`,
  `c = lambda/(1 - n lambda)`.
  Verified exactly at 92 points for n = 4 (random rational 2-jets of a (1,3)
  section, 20 values of lambda, both signs of L, constant-curvature,
  sphere-type and product examples, definite base points) and 12 points for
  n = 2, 3. Method: exact Riemann tensor of the 14-dimensional metric at one
  point from its rational 2-jet. Third-order jets of the section cannot enter
  a scalar linear in them (odd number of indices) **[proved]**.
* Frozen-horizontal variant: `R_Y | section = R_X - 9/L`, lambda-independent
  **[computed]**.
* Values: C(0) = -25/2; C(1/2) = -10; C(1/3) = -15/2; C(1) = -65/6;
  **C(5/18) = 0**; C > 0 for 1/4 < lambda < 5/18, C < 0 for lambda > 5/18
  (tending to -45/4) and for lambda < 1/4.

## 4. The rigid outputs

For the scalar-curvature choice:

* `b1 : b2 : b3` is undefined (0 : 0 : 0). There is no Weyl^2 term, no
  Gauss–Bonnet-type term, no R^2 term, hence no extra spin-2 or scalar
  excitation at quadratic order and **no mass-squared ratio**. This is a
  negative result and it is exact.
* Scaling under `g -> c g` (constant c, L fixed): the constant term is
  invariant, `R_X` scales as 1/c, a quadratic term would scale as 1/c^2. With
  only two kinds of terms and L free, **no scale-free combination exists**.
  The only pure number is `C(lambda)` itself (the constant term in units of
  1/L), a Moebius function of the unfixed lambda taking every value in
  (-45/4, +infinity) on the allowed half-line lambda > 1/4.
* The restricted Lagrangian `R_X + C/L` varied with respect to the section
  metric gives `Ric = -(C/(2L)) g`: a constant-curvature-type condition whose
  only dimensionless content is `C(lambda)`; at lambda = 5/18 it is Ricci-flat.

Secondary (a different, equally unforced choice of 14D Lagrangian): quadratic
invariants of Y restricted to the section are
`alpha/L^2 + beta R_X/L + b1 Riem^2 + b2 Ric^2 + b3 R^2` with no higher term
**[computed; closed forms fitted on part of a 12-point lambda grid, exact on
the rest and at 20 further points]**:

| invariant | alpha | beta | (b1,b2,b3) | Weyl^2 | GB-type | R^2 | m2^2/m0^2 |
|---|---|---|---|---|---|---|---|
| R_Y^2 | C^2 | 2C | (0,0,1) | 0 | 0 | 1 | undefined |
| \|Ric_Y\|^2 | (115/8 - 225 lambda/2 + 225 lambda^2)/(1-4 lambda)^2 | -1/(2(1-4 lambda)) | (0,1,0) | 1/2 | -1/2 | 1/3 | -2 |
| \|Riem_Y\|^2 | (197/8 - 387 lambda/2 + 765 lambda^2/2)/(1-4 lambda)^2 | (-17/2 + 33 lambda)/(1-4 lambda) | (19,0,0) | 38 | -19 | 19/3 | -1/2 |

* The quadratic coefficients are lambda-independent. The one
  construction-specific number is **19 = 1 + 3(n+2)**: the 14D Riemann-squared
  invariant restricted to a section is 19 times the 4D one (1 from the
  horizontal block; 18 from the mixed blocks, where the 4D Riemann tensor acts
  on Sym^2 with index n+2 = 6; the counting 12 + 6 is **[inferred]**, the
  value 19 is **[computed]**).
* Weyl^2 coefficient: positive (1/2, 38), R^2 coefficient positive (1/3,
  19/3), for every lambda. The ratio `m2^2/m0^2 = -3 (R^2 coeff)/(Weyl^2
  coeff)` **[recalled formula for a 4D Lagrangian linear plus quadratic in
  curvature]** is -2 and -1/2. These are exactly the values of the plain 4D
  invariants Ric^2 and Riem^2; the bundle contributes nothing to them. A
  negative ratio means exactly one of the two extra excitations has negative
  mass-squared, whichever the sign of the linear term; and a non-zero Weyl^2
  coefficient always comes with a spin-2 excitation whose residue has the
  sign opposite to the massless one **[recalled]**. For a mixture
  `c1 R_Y^2 + c2 |Ric_Y|^2 + c3 |Riem_Y|^2` the ratio is
  `-(19 c3 + c2 + 3 c1)/(38 c3 + c2/2)`, a function of free coefficients.
* For these choices alpha never vanishes (both numerators have negative
  discriminant), so flat space does not solve the restricted equations and the
  flat-space quadratic spectrum is formal only.
* The L-independent combination `alpha * (quadratic coeff) / beta^2` exists
  for these choices and is tabulated in the output; it depends on lambda and
  on the invariant chosen.

## 5. Honesty and limits

Unfixed choices (7): (1) lambda (only its range is fixed); (2) overall signs
of the vertical and horizontal parts (the draft says not forced); (3) the
scale L; (4) tautological versus frozen horizontal metric; (5) the horizontal
distribution off the section; (6) the 14D Lagrangian — scalar curvature is
not the draft's Lagrangian (phase632 found its second-order operator
undetermined), and mixtures add free coefficients; (7) restricting a
Lagrangian to a section and then varying the section is not the 14D field
equation on the section.

Distinctive or generic: generic. Signature count, fibre curvature (-9,
`-(1/4)[[X,Y],Z]`), `C(lambda)` and the factor 19 are properties of the bundle
of metrics with its natural one-parameter metric and a metric-compatible
horizontal lift; any construction on that bundle shares them. Nothing here
uses anything specific to the draft beyond eqs. 3.7–3.10.

Wrong-sign content: for the scalar-curvature choice there is none at this
order because there are no quadratic terms; the restricted Lagrangian is the
Einstein-type term plus a constant. For the quadratic choices the content is
that of the corresponding plain 4D invariant (above). Classical, tree-level
only.

## 6. Controls

Fibre curvature for n = 2, 3 and both signatures; hyperbolic-plane factor
-1/2; the named constant-curvature / sphere-type / product bases; n = 2, 3
versions of the total-space formula; and the curvature engine on a circle
bundle with constant field strength B over a surface of curvature K
(`R = 2K - B^2/2`, horizontal sectional `K - 3B^2/4`, mixed `B^2/4`; K = 4,
B = 2 reproduces the unit three-sphere of the Hopf fibration: all sectional
curvatures 1, R = 6, |Riem|^2 = 12).

## 7. Predictions and failures

All ten registered predictions held (P1–P8; P7 split into structure, the
Riemann-squared guess, and the degree guess). No coefficient of the
|Ric_Y|^2 / |Riem_Y|^2 restriction was predicted in advance.
Failure before the final run: check G1 failed in the first run because the
check itself hard-coded C(1/3) = +15/2; the correct value from the predicted
formula is -15/2 (arithmetic slip in the check, not in the formula or the
prediction file). Fixed; no result changed.

## 8. What remains

* The draft's own second-order Lagrangian on Y (undetermined per phase632)
  was not used; nothing here constrains it.
* Pulling back along a section different from the one supplying the
  connection (two metrics) makes the A-tensor non-zero and would give genuine
  quadratic terms, at the price of a second metric the draft does not have.
* The 14D field equations evaluated on a section (rather than the restricted
  Lagrangian) were not derived.
* Sign conventions for which of the two extra excitations is the one with
  negative mass-squared were not fixed independently; only the
  convention-free ratio is reported.
