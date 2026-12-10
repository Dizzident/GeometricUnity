# Phase658 — soldered branch with an observer field: induced vector-tensor coefficients

**Status of this document.** This is OUR construction: it adds a unit
time-like vector field `u` ("observer field") to the soldered branch of the
April 2021 draft. The draft contains no such field. It is not the author's
theory, it is not a prediction, and no number here is compared with any
measurement. Every number is a dimensionless property of the stated
construction under the choices listed in section 7, at quadratic order about
flat space, classically. `promotedPhysicalMassClaimCount = 0`. Not wired into
the generator, traversal, package or integrity surfaces.

Labels: **[proved]** short argument given; **[computed]** exact rational
computation by the program (symbolic where stated, otherwise at the stated
number of exact rational samples); **[recalled]** standard result, not
re-derived; **[inferred]**; **[unresolved]**.

Run: `dotnet run --no-build -c Release --project studies/phase658_soldered_observer_field_induced_coefficient_audit_001/Phase658SolderedObserverFieldInducedCoefficientAudit.csproj`
(about one second; 29/29 checks; 15/15 predictions held).

Conventions: signature (+,-,-,-), `u.u = +1`, `g_E = 2 u⊗u - g` (positive
definite), `R_u = g^-1 g_E = 2 u u^♭ - 1` (an involution in O(1,3) fixing u).
Invariants `K1 = ∇_a u_b ∇^a u^b`, `K2 = (∇.u)^2`, `K3 = ∇_a u_b ∇^b u^a`,
`K4 = (u.∇u_a)(u.∇u^a)`. Action convention, E the Einstein coefficient:
`L/E = -R - c1 K1 - c2 K2 - c3 K3 - c4 K4 + multiplier (u.u - 1)`.
`c13 = c1+c3`, `c14 = c1+c4`, `c123 = c1+c2+c3`.

## 1. The collapse

* **u alone is not enough on the draft's (6,4) branch [proved + computed].**
  Let `θ_u h = R_u^T h R_u` on Sym²T*X. `G_λ(h, θ_u k)` has inertia (10,0)
  for λ < 1/4, (9,0,1) at λ = 1/4 and **(9,1) for λ > 1/4** (8 values of λ,
  5 rational unit time-like u). Reason: the trace direction `h ∝ g` is
  Lorentz invariant, so no involution induced from u can flip its sign, and
  for λ > 1/4 that direction is one of the four negative ones. The form is
  positive exactly on the branch (7,3) that the draft discards.
* Correspondingly `Ad(θ_u)` is **not** a Cartan involution of
  so(G_λ) ≅ so(6,4): it fixes 24 dimensions and its dressed form has inertia
  (36,9) [computed, λ = 1/2 and 3].
* With the u-independent trace reflection `ρ_tr h = h - (1/2) tr_g(h) g`
  (an isometry of G_λ commuting with everything induced from so(1,3)),
  `σ_u = θ_u ρ_tr` gives `G_λ(h, σ_u k)` of inertia (10,0) for every
  λ > 1/4, and `Ad(σ_u)` fixes 21 = dim so(6)+so(4) with dressed form
  (45,0): a Cartan involution [computed]. The trace reflection is canonical
  but it is an additional ingredient (choice 3).
* **Counts [computed].** Abstract coset 45 - 21 = 24. The image of so(1,3)
  in so(G_λ) is 6-dimensional; its intersection with the stabiliser of
  `σ_u` is the so(3) that fixes u (3-dimensional); the map u → σ_u has
  tangent rank 3. So the reachable positive reference structures are
  SO(1,3)/SO(3), 3-dimensional inside the 24-dimensional coset. u and -u
  give the same structure.
* Positivity and covariance [computed]: the vector form `g_E` (4,0), the
  fibre form (10,0), the adjoint Cartan form (6,0) and the spinor form
  `-C u-slash` on real (Majorana) four-spinors (4,0) at 5 rational u; each
  is the identity (twice the identity for the adjoint) at u = (1,0,0,0);
  `ρ(Λ)^T M(Λu) ρ(Λ) = M(u)` under a rational boost and a rational
  boost·rotation·boost. Under the full so(1,3) the spinor module has no
  invariant symmetric form at all (count 0), and exactly one under so(3).
* Alternative reference [noted, not pursued]: a full positive-definite metric
  on X (10 components, GL(4)/O(4)-valued). The form built from `g_E` alone
  with the Frobenius-type family equals `G_0(h, θ_u k)` and is positive for
  its own trace parameter below 1/4 [computed]. The vector is the minimal
  case and is the main line here.

## 2. The induced action

### S1. Dressing kinetic term `(f²/8) tr(M^-1 ∇M · M^-1 ∇M)`

* `tr_ρ(M^-1 ∇_c M M^-1 ∇_d M) = -8 κ_ρ g(∇_c u, ∇_d u)` with
  **κ = 1 (vector), 6 (fibre Sym², for every λ), 2 (adjoint), 1/2 (spinor)**
  [computed, 30 exact samples; proved: `M^-1∇M` lies in the boost part of
  so(1,3), so every representation gives the trace form times its index].
  λ drops out because `ρ_tr` and `G_λ` are covariantly constant.
* Unequal block weights (`a u u + b (u u - g)` on vectors, `a_k`
  rotations + `a_p` boosts on the adjoint) multiply the same invariant by
  `(a+b)²/(4ab)` [computed]. The invariant metric on SO(1,3)/SO(3) is unique
  up to scale: one so(3)-invariant symmetric form on the three boosts
  [computed].
* Hence, with the derivative index contracted with g as in phase640:
  `L_S1 = -f_eff² K1`, i.e. **c1 = ε := f_eff²/E, c2 = c3 = c4 = 0**, where
  `f_eff²` collects all representations and weights. One parameter.
* **Soldered contractions [computed].** With
  `P_abc = g_bd (M^-1 ∇_a M)^d_c = 2 (u_b ∇_a u_c - u_c ∇_a u_b)`:
  `P_abc P^abc = 8 K1` (the phase640 term), and two contractions that exist
  only because the representation index is a tangent index:
  `P_abc P^bac = 4 (K3 + K4)` and `(P^a_ac)² = 4 (K2 + K4)`. These three are
  all g-only contractions (three parity-even so(1,3)-invariant forms on
  T⊗Λ² [computed]) and obey **c4 = c2 + c3**. If u may appear in the
  contraction, all four K_i are free: the so(3)-invariant quadratic forms on
  ∇u number 5, of which 4 are parity even [computed]. Contracting the
  derivative index with `g_E` gives `-8 (2 K4 - K1)`.
  Forced by the phase640 form: one term (K1). New free terms: two (g-only)
  or three (with u).

### S2. Dressed gauge-kinetic term

`M_ad(X,X) = -a_k tr X² - 2 (a_k + a_p) g(Xu, Xu)` on so(1,3) [computed], so
with F the Riemann tensor the term is
`-1/4 [a_k R_mnab R^mnab - 2 (a_k + a_p) R_mnab u^b R^mna_c u^c]`: quadratic in
curvature, fourth order in derivatives of g. **Recorded, not analysed**; it
does not contribute to c1..c4. Block normalisations on the soldered branch:
3 so(3)-invariant forms on so(1,3), 2 parity even (rotation block, boost
block) — phase651's four collapse to two. If the form indices may also be
contracted with u there are 10 quadratic curvature invariants, 8 parity even
[computed].

### S3. Curvature-linear terms

Exactly two so(3)-invariant linear functionals of the curvature: R and
`Ric(u,u)` [computed]. `Ric(u,u) = K2 - K3 +` total derivative [proved by the
commutator identity; computed at quadratic order about flat space as an
equality of 14×14 quadratic forms], so it is the shift
`(c2, c3) → (c2 + ζ, c3 - ζ)` and not a new term. If the Einstein term is
"dressed" by using `g_E` in its contractions:
`R_abcd g_E^ac g_E^bd = R - 4 Ric(u,u)` (ζ = -4),
`R_abcd g^ac g_E^bd = -(R - 2 Ric(u,u))` (ζ = -2) [computed]. Main line: ζ = 0.

### Parameter count

| admitted terms | free parameters | fixed |
|---|---|---|
| phase640 form only (main line) | 1 (ε) | c2/c1 = c3/c1 = c4/c1 = 0 |
| + g-only soldered contractions | 3 | c4 = c2 + c3 only |
| + contractions with u | 4 | nothing |

λ, the choice of representations, and all block weights drop out of the
two-derivative sector. The ratio ε = f_eff²/E to the Einstein coefficient is
free.

## 3. Linearised theory (derived by the program)

Fields `g = η + h`, `u = (1,0,0,0) + v`, unit constraint `v^0 = -h_00/2`;
13 variables. Each of `√-g R`, K1..K4 is expanded to second order from the
first-order Christoffel symbols and turned into an exact momentum-space
quadratic form.

* Gauge invariance under the four linearised diffeomorphisms
  (`δh = ∂ξ + ∂ξ`, `δv = -∂_0 ξ`), generic rank 9 = 13 - 4 [computed].
* `-√-g R` at second order is the unique gauge-invariant two-derivative form
  of h, `1/4 (∂_c h_ab)² - 1/2 (∂_a h^ab)² + 1/2 ∂_a h^ab ∂_b h - 1/4 (∂h)²`
  [computed].
* With momentum along z the form is block diagonal by helicity: 2 + (3+3) + 5
  variables. On the slice `h_xz = h_yz = h_zz = h_0z = 0` (transversal to the
  gauge directions at every frequency) the sector determinants are, with
  symbolic c1..c4 and frequency w at unit wave number **[computed
  symbolically]**:
  - helicity 2 (each of two polarisations): `(1/2)[(1 - c13) w² - 1]`;
  - helicity 1 (each of two): `A1 w² + B1` with
    `A1 = (1/2) c14 (1 - c13)`, `B1 = -(1/4)(2 c1 - c1² + c3²)`;
  - helicity 0 (one): `A0 w² + B0`, polynomials listed in the output JSON.
* Squared speeds, as exact polynomial identities in c1..c4:
  `s2 = 1/(1 - c13)`,
  `s1 = (2 c1 - c1² + c3²) / (2 c14 (1 - c13))`,
  `s0 = c123 (2 - c14) / (c14 (1 - c13)(2 + c13 + 3 c2))`.
  The closed forms were **recalled** before the run and the program's
  independently derived determinants reproduce them exactly.
* Kinetic signs: defined as the jump in the number of positive eigenvalues of
  the sector form between exact rational frequencies just below and just above
  the shell. At 302 / 241 / 177 real spin-2 / spin-1 / spin-0 shells of random
  rational coefficient sets (247 negative-sign shells among them) the sign
  equals: spin-2 always positive; spin-1 the sign of
  `(2 c1 - c1² + c3²)/(1 - c13)`; spin-0 the sign of `c14 (2 - c14)`
  **[recalled rules; agreement computed by sampling, not proved symbolically]**.
* Controls [computed]: all c_i = 0 gives s2 = 1 with positive sign, the vector
  drops out and no other shell exists; `c1 = -c3`, `c2 = c4 = 0`
  (curl-squared) gives s1 = 1, s2 = 1 and no propagating spin-0 mode.

## 4. The construction's coefficients, health, rigid outputs

Health criteria were fixed before the run (`predictions_before_run.txt`): all
three squared speeds defined and positive, all kinetic signs positive; speeds
above 1 recorded separately.

**Main line, c = (ε, 0, 0, 0):**

    s2 = 1/(1-ε),   s1 = (2-ε)/(2(1-ε)),   s0 = (2-ε)/((1-ε)(2+ε))

* Healthy **iff 0 < ε < 1** (113-point grid: healthy exactly at the 15 grid
  points inside (0,1)). For ε < 0 the spin-1 and spin-0 kinetic signs are
  negative; for ε > 1 squared speeds are negative.
* On the whole healthy range `s2 > s1 > s0 > 1`: every excitation propagates
  outside the null cone of g. Recorded; not counted as unhealthy.
* **Parameter-free outputs** (properties of this construction, not of nature):
  - `c2/c1 = c3/c1 = c4/c1 = 0`;
  - `(s1 - 1)/(s2 - 1) = 1/2` for every ε, i.e. `2 s1 - s2 - 1 = 0`;
  - `s0 (3 s2 - 1) - s2 (s2 + 1) = 0`;
  - small ε: `s2 - 1 ≈ ε`, `s1 - 1 ≈ ε/2`, `s0 - 1 ≈ ε²/2`.
  Three speeds, one parameter, two relations.

**Variants (negative results, kept):**

* Einstein term dressed with `g_E` (ζ = -2 or -4): no healthy value of ε on
  the grid; the spin-2 squared speed is negative for ε ≥ 0.
* Derivative index contracted with `g_E` (c = (-ε, 0, 0, 2ε)): no healthy
  point; spin-1 and spin-0 squared speeds negative for ε > 0. A positive
  reference metric on the derivative index gives an elliptic operator.
* g-only soldered class (c1, c2, c3 free, c4 = c2 + c3): the Jacobian of the
  three speeds has rank 3; **no relation among the speeds**. `s0` simplifies
  to `(2 - c)/((1 - c13)(2 + c13 + 3 c2))`, `c = c1+c2+c3`.
* With u-contractions: four free parameters, nothing fixed.

## 5. Is the outcome distinctive? No.

[inferred from the computed uniqueness and weight results] Any sigma model on
SO(1,3)/SO(3) minimally coupled to gravity gives `c = (ε,0,0,0)` and the same
relations. The GU-specific data — the fibre Sym²T*X, G_λ, λ, the algebra
so(6,4), the representation content — enter only through integer weights
(1 : 6 : 2 : 1/2) that rescale the single free parameter. The only places
where soldering adds structure are the two extra contractions of section 2,
and admitting them removes all relations.

## 6. Honesty statements

1. The observer field is our addition. A text search of the draft mirror
   (time-like, unit vector, vector field, positive definite, Euclidean,
   preferred, maximal compact) finds no unit time-like vector, preferred
   time-like direction or positive reference metric. Nearest passages:
   section 4.1, "it is natural to wonder whether the structure group breaking
   to a maximal compact subgroup with better stability behavior is
   advantaged", and footnote 5, "incorporating an endomorphism of the
   non-compact complements into to the Hodge Star operators but have yet to
   successfully resurrect the technique".
2. A dynamical unit time-like vector with a non-zero background value breaks
   local Lorentz (boost) invariance spontaneously. This is a property of the
   construction and is the price of the positive reference structure.
3. Scope: quadratic order, flat background with u = (1,0,0,0), classical. The
   fourth-order curvature-squared terms of S2 are not analysed and could
   change the health verdict beyond the two-derivative truncation
   [unresolved].
4. The health statement concerns the two-derivative truncation only.

## 7. Choices (13)

1. Add a unit time-like vector field u to the soldered branch.
2. Fibre branch λ > 1/4 (the draft's trace-sign choice).
3. Supplement u with the trace reflection to obtain a positive fibre form.
4. Dressing action of the phase640 form, `f² > 0`.
5. Levi-Civita connection of g in the covariant derivative.
6. Derivative index contracted with g, not `g_E`.
7. The two extra g-only soldered contractions are not admitted in the main line.
8. Contractions with explicit u are not admitted.
9. Einstein term undressed (ζ = 0).
10. Einstein coefficient E > 0 put in; its ratio to f² is free.
11. No potential for u (none exists on a homogeneous space); unit constraint
    by a multiplier.
12. Parity-odd invariants excluded.
13. Any set of representations with any block weights (absorbed in ε).

Choices 6–9 are the ones that produce the one-parameter result; each has a
computed alternative above.

## 8. Predictions and process record

All 15 recorded predictions (P1–P14, with P8 split into P8a/P8b) held. P14
(non-distinctiveness) is an inference, not an independent computation. The
central negative finding of section 1 (u alone gives (9,1) on the (6,4)
branch) was derived by hand before the run and is recorded as P1; it
contradicts the working assumption in the study brief that u supplies all
positive structures at once.

Before the first run, compile-stage edits only (an array type, one redundant
line removed, a set-comparison call, an exception guard in the bracketing
helper). After the first complete run (29/29) one reporting counter was added
(grid points whose shells are all real with uniformly negative kinetic sign:
0) and the P14 label was marked as inferred; no criterion, check or
prediction was changed. No failed run exists for this phase.

## 9. What an independent verifier should re-derive first

1. The second-order expansion and momentum-space sign rules in `Lib.cs`
   (`Quad`, `Lin.AddProd`): everything in sections 3–4 rests on them. They are
   cross-checked by gauge invariance, by uniqueness of the Einstein form, by
   the two controls and by agreement with the recalled closed forms, but a
   derivation by a different method (for example a 3+1 decomposition) would
   be independent.
2. The kinetic-sign criterion (inertia jump across the shell) and the
   recalled sign rules, which are only sample-verified.
3. The claim that the two extra soldered contractions are the complete
   g-only list.
