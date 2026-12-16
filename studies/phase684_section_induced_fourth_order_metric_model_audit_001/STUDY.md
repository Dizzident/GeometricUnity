# Phase684 - the section-induced fourth-order metric model: exact audit, verdict NO-GO

**Status of this document.** This is OUR construction
(`docs/OWN_COMPLETION_LINE.md`), not the draft's theory and not anyone
else's. It is a model that we wrote down, computed exactly, and that FAILED
its own go criterion. Every number below is a property of that model in the
stated setting. Nothing is compared with any measurement, nothing is a
prediction, no physical claim is made. `promotedPhysicalMassClaimCount = 0`.
Not wired into the generator, traversal, package or integrity surfaces by
this study; it writes only inside its own directory.

**Why this study exists.** An exploration outside the repository (label
x686, exact Python) worked the model out on 2026-12-15, and a second agent
(label verify686) re-derived its claims independently with its own scripts.
Both are copied unchanged into `exploration_scripts/` and
`independent_verification/`. This study re-establishes the claims a third
time in C#, in exact rational arithmetic, from the definitions, with its own
jets, its own organisation of the curvature computation and - for the
fluctuation operators - a method that uses no computer algebra at all.

**Labels.** **[exact]** computed here in exact rational arithmetic
(`System.Numerics.BigInteger` rationals, rational functions of the fibre
parameter); **[exact, sampled]** exact at finitely many rational points, not
a symbolic identity; **[imported]** taken from the exploration and its
verification, not re-derived here; **[hand]** a hand argument, written out
here or in the notes, not machine-checked; **[not done]**.

Run (about 4 seconds, at most 4 threads, peak working set 0.25 GiB):

```
cd studies/phase684_section_induced_fourth_order_metric_model_audit_001 && taskset -c 4-7 dotnet build -c Release
taskset -c 4-7 dotnet run --no-build -c Release --project studies/phase684_section_induced_fourth_order_metric_model_audit_001/Phase684SectionInducedFourthOrderMetricModelAudit.csproj
```

33 of 33 checks pass; terminal status
`section-induced-fourth-order-model-rigid-numbers-opposite-weight-spin-two-mode-no-go`.
Outputs: `output/section_induced_fourth_order_metric_model_audit.json` and
`output/section_induced_fourth_order_metric_model_audit_summary.json`. The
process exit code is 0 only when every check passes.

**Input files: none.** The program reads no file and links no source of an
earlier phase. The only numbers typed in from outside are the expected
values themselves (the block formulas, the closed forms, the exploration's
printed table of ten sampled fibre parameters in check E5) and the
four-dimensional definitions of the Weyl square and of the Euler density.

## 0. Results in one page

`Y^14` is the bundle of symmetric 2-tensors (metrics) over a
four-dimensional base `X^4`, with coordinates `(x^c, g_pq)`. A section
`gamma(x)` is a metric on `X`. The metric of `Y` is

```
G = g(dx,dx) + L [ tr(g^-1 Dg g^-1 Dg) - lam (tr g^-1 Dg)^2 ],
Dg_ab = dg_ab - (Gam^e_ca g_eb + Gam^e_cb g_ea) dx^c,
```

with `Gam` the Levi-Civita connection OF THE SECTION, used unchanged on the
whole fibre (the off-section rule of phase652). `W = 1/(4 lam - 1)`.
Curvature convention `R^a_bcd = d_c Gam^a_db - ...`, `Ric_bd = R^a_bad`;
constant curvature means `Ric = 3K g`, `R = 12K`. "Plus frame" = base metric
positive definite or `(-,+,+,+)`, with signed `L`.

1. **Ricci blocks on the section [exact, sampled: 20 jets + 4 for the frame
   map].** In the adapted frame (horizontal lifts, vertical):
   `Ric_Y(H,H) = Ric_4 + W g/(4L)`; `Ric_Y(H,V) = 0`;
   `Ric_Y(V,V)` has mixed values `W/(4L)` on the trace leg and `-5/(4L)` on
   the nine others; `R_Y = R_4 + (5W - 45)/(4L)`. No square of the Riemann
   tensor, no Weyl term, no gradient-of-curvature term, for a generic
   non-Einstein 3-jet of the section, in every signature and for both signs
   of `L`.
2. **Restricted density [exact].** With the natural contraction (full inverse
   metric of `Y`, i.e. the sum of squared mixed values, no leg signs),
   `G_AB G^AB = Ric^2 + (5/2) R^2 - (3a + 9b) R/L + (5a^2 + 9b^2)/L^2`,
   `a = W/4 - C/2`, `b = -5/4 - C/2`, `C = (5W - 45)/4`. At `lam = 1/2`:
   `Ric^2 + (5/2) R^2 - (99/(2L)) R + 2115/(8 L^2)`
   `= (1/2) Weyl^2 + (17/6) R^2 - (99/(2L)) R + 2115/(8 L^2)` up to the Euler
   density. The coefficients `1/2` and `17/6` do not depend on `lam`, `L` or
   signature.
3. **Fluctuation operators [exact, sampled at points, complete in the 4-jet
   of the perturbation].** For `sqrt|g| (alpha Ric^2 + beta R^2 + gamma R +
   delta)` on a constant-curvature background, with `cw = alpha/2`,
   `c2 = beta + alpha/3`, `gamma_eff = gamma + 24 c2 K`:
   criticality iff `delta = -6 gamma K`; tensor sector
   `(box - 2K)(gamma_eff + 2 cw (box - 4K)) h`; conformal sector
   `-3 (gamma - 6 c2 box)(box + 4K) psi`.
4. **Numbers at `lam = 1/2` [exact].** `K L = 235/264` (`R L = 235/22`);
   `gamma_eff L = 364/33`; `M^2 L = -37/4`; `m0^2 L = -99/34`;
   `m0^2/M^2 = 198/629`; `M^2/K = -2442/235`; `m0^2/K = -13068/3995`
   (plus frame, signed `L`; spin two `(box - 2K)(box - 2K - M^2)`, scalar
   `(box - m0^2)`).
5. **The sign of the squares is frame dependent; the opposite weight is not
   [exact + hand].** `G(-g; L) = -G(g; -L)` holds as an exact statement about
   2-jets, and the Ricci tensor and `G_AB G^AB` do not change under
   `G -> -G`. So the repo's convention (base `(+,-,-,-)`, `L > 0`, total
   signature (7,7)) is the plus frame with `L -> -L`: there `K < 0` and BOTH
   squares are POSITIVE (`M^2 = 37/(4L)`, `m0^2 = 99/(34L)`). In the plus
   frame with `L > 0` both squares are negative. In either frame the massive
   spin-two mode enters with the weight opposite to the massless one.
6. **General `lam` [exact].**
   `K L = 5(235 lam^2 - 130 lam + 18)/(12 (4 lam - 1)(25 lam - 7))`,
   `M^2 L = -(1675 lam^2 - 850 lam + 108)/(2 (4 lam - 1)(25 lam - 7))`,
   `m0^2 L = -9(25 lam - 7)/(17 (4 lam - 1))`,
   `gamma_eff L = (3100 lam^2 - 1600 lam + 207)/(3 (4 lam - 1)(25 lam - 7))`.
   The three quadratic numerators have discriminants `-20`, `-1100`,
   `-6800`: no real `lam` makes `K`, `M^2` or `gamma_eff` vanish. For every
   real `lam` other than `1/4` (degenerate fibre metric) and `7/25` (no
   critical point): `sign(M^2) = sign(m0^2) = -sign(K)` and the pattern of
   weights is `(s, s | -s)`.
7. **Rigidity table [exact arithmetic].** Leg-weighted variants, the
   horizontal-only variant (a perfect square, `M^2 = 0`), `R_Y` alone, the
   equation variant: section 3.6. No variant that contains the `Ric^2` term
   has one sign of weight.

**Verdict: NO-GO.** The numbers are rigid at leading order in `1/kappa`
(they do not depend on the proportion `r` or on `kappa`, by the hand step
recorded in section 1), but the model fails its own go criterion - a pairing
with one sign on everything that propagates. The reason is algebraic:
`cw = 1/2` for every `lam`, `L` and signature, and `M^2 != 0` for every real
`lam`, so the two spin-two factors always carry opposite weights.

## 1. The model, and the assumptions that are ours

The model is a route of the own-completion line: take the first-order action
of phases 678-680 on the total space, solve it at leading order in
`1/kappa`, restrict the resulting density to a section and read it as a
Lagrangian for the section. Each step below is an assumption or a hand step
of OURS; none is in the draft, and the ones marked "not in the records" are
not even in our own earlier phases.

- **A-684-1: the density is restricted to the section [assumption, not in
  the records].** The records (phase679) integrate over `Y` on a homogeneous
  background. That the four-dimensional functional is the leading density
  evaluated ON the section and integrated with `sqrt|g| d^4x` is our choice.
  Integrating over the fibre instead is a different functional (non-compact
  fibre, non-constant density) [not done].
- **A-684-2: the metric is varied at all [assumption, not in the records].**
  In the records `g` is a fixed background and only the first-order field is
  varied. Here the section is the variable, and it plays two roles locked
  together: it defines the connection, and it is the evaluation point. With
  `Y` fixed (built from a background section) and only the section varied,
  the varied section is no longer horizontal and off-section curvature terms
  enter at second order; the spectrum would differ [not done].
- **A-684-3: leading order in `1/kappa` [assumption].** Phase679's action
  `I[T] = <T,c> + (1/2)<T,DT> + (1/3)<T,Q> + (kappa/2)<T,T>` gives
  `T = -c/kappa + O(kappa^-2)` and `I = -<c,c>/(2 kappa) + O(kappa^-2)`
  [hand]; with phase678's source and pairing, `-<c,c> = G_AB G^AB`
  [imported; the recorded number `2115/(16 kappa)` on the flat base at
  `lam = 1/2` is matched, the pairing normalisation itself was not
  recomputed by anyone in this chain]. The next order brings derivatives of
  curvature [not done].
- **A-684-4: the off-section rule of phase652 [assumption, inherited].** The
  section's Christoffel symbols are used unchanged on the whole fibre. The
  Ricci tensor of `Y` at a section point needs vertical second derivatives
  of `G`, so the pieces `W/(4L)` and `-5/(4L)` depend on this rule. Control
  G2 shows how sensitive the blocks are to the connection's derivatives.
- **A-684-5: the overall factor `(1 - r^2)` is a hand step.** For the family
  with proportion `r`, `<c_r, c_r> = (1 - r^2) <c, c>` by a two-line argument
  (an involution that anticommutes with the odd elements); the records
  contain the factor `(1 - r^2)` for a related quantity at three values of
  `r`, not the leading density at `r != 0`. So "independent of the proportion
  and of `kappa`" means: an overall factor `(1 - r^2)/(2 kappa)` with no
  fixed sign, zero at `|r| = 1`. Only relative weights are meaningful.
- That the density is `-<c,c>/(2 kappa)` with `c` built from the Einstein
  tensor of `Y` for a non-homogeneous section is plausible (the algebra is
  pointwise) but recorded only for constant-curvature bases [imported,
  inferred].

## 2. What is re-derived here, and how

Own code throughout (`Num.cs`, `Ring.cs`, `Total.cs`, `Fluct.cs`,
`Program.cs`); nothing is transcribed from the Python.

**2.1 Total space (group A).** `Total.cs` builds, for a section given by a
random rational cubic jet (generic value `P^T eta P`, generic first, second
and third derivatives; NOT normal coordinates; not Einstein):
the section's Christoffel symbols by actual differentiation in a
truncated polynomial ring of degree 3 in `x`; the fibre point
`g = gamma(0) + y`; `Dg`; and the 14 x 14 metric `G` as a truncated
polynomial of degree 2 in the 14 coordinates, straight from the definition.
The Ricci tensor of `Y` at the point comes from the 2-jet of `G`
(Christoffel symbols and their first derivatives). The same pointwise
routine applied to the section's own 2-jet gives `Ric_4`, and a second,
independent route (the series ring) gives it again (check A3). The frame is
`H_c = d_c + theta_pq,c d_y_pq`, `V_i = d_y_i`.
The full 14-dimensional exact curvature turned out NOT to be heavy: 30
exact 2-jets take under 4 seconds on 4 threads, so nothing had to be
reduced.

Jets: seeds 684001..684020 (own generator, `splitmix64`), base signatures
`(+,+,+,+)` (8), `(+,-,-,-)` (8), `(-,+,+,+)` (3), `(+,+,-,-)` (1);
`lam` in `{1/2 (11 jets), 0, 1/3, 2, 3/7, 4/15, 2/7, 3/5, -1}`; `L` in
`{1, -1, -5/3, 2/3, 7/2, -3/2, 3/5, 9/4, 5/7, -1/3}`. These are different
jets from the exploration's 16 and the verifier's 23.

**2.2 Contraction (group B).** From the block statements the mixed values of
the Einstein tensor of `Y` on the section are `rho_i + a/L - R/2` (four
horizontal, `rho_i` the mixed values of `Ric_4`), `a/L - R/2` (trace leg),
`b/L - R/2` (nine legs). The sum of squares is formed in exact
rational-function arithmetic in `lam`. Independently, check A4 contracts the
actual Einstein tensor with the actual inverse 14 x 14 metric at every jet.

**2.3 Fluctuation operators (group C).** `Fluct.cs` does not use field
equations and does not use computer algebra. The metric
`gbar = (1/(k z^2)) diag(sz, s1, s2, sw)` is expanded around a point
`z = z0 + t` to degree 4 in `(t, w)`. Two nilpotent parameters carry the
perturbation `F` and a test function `G`; the coefficient of their product
in `sqrt|g| (Ric^2, R^2, R, 1)` - each formed from the definition of
curvature - is twice the polar form of the second-order Lagrangian. Pairing
with the six test monomials of degree at most 2 and solving a triangular
system gives the Euler-Lagrange expression at the point (the extraction is
self-tested in C0). The perturbation runs over ALL fifteen monomials
`t^i w^j` of degree at most 4, so at each point the identity is checked on
the complete 4-jet of an arbitrary function - which is all a fourth-order
operator can see at a point. The four densities are kept separate, so the
identity is checked coefficient by coefficient in `alpha`, `beta`, `gamma`:

```
tensor     h = F (dx1 dx2 + dx2 dx1):   EL / (sqrt|g| g^11 g^22) =
           alpha (box - 2K)(box + 4K) h + beta 24 K (box - 2K) h + gamma (box - 2K) h
conformal  g = gbar (1 + eps psi):      EL / sqrt|g| =
           alpha 6 box (box + 4K) psi + beta 18 box (box + 4K) psi - 3 gamma (box + 4K) psi
```

(`gamma` multiplying `R - 6K`, i.e. the constant term at its critical
value). Six sign cases: positive definite (`K < 0`); mostly-plus with `K > 0`
and with `K < 0`; signature (2,2); and two mostly-minus cases, which the
exploration did not run in this chart. Different `k` and `z0` in each, plus
two random quartic perturbations at further points. That `alpha` enters only
through `alpha/2` and `beta + alpha/3` - i.e. that the Euler density drops
out - is a consequence of these identities, not an input.

Criticality is tested for a general constant term, which the verifier did
not do: the first-order Euler-Lagrange expression in the conformal direction
is `alpha * 0 + beta * 0 + gamma e_R + delta e_1` with `e_R = 6 K e_1`,
`e_1 = 2 sqrt|g| != 0` (check C4), so it vanishes iff `delta = -6 gamma K`.

**2.4 Spectrum, closed forms, table (groups D, E, F).** Exact arithmetic on
the operators of group C; rational functions of `lam` with exact equality.

## 3. Results

### 3.1 Blocks (A1-A7) [exact, sampled]

| check | statement | result |
|---|---|---|
| A1 | frame block diagonal with horizontal block `g`; Ricci symmetric; `Ric_Y(H,H) = Ric_4 + W g/(4L)`; `Ric_Y(H,V) = 0`; `Ric_Y(V,V) = -(5/(4L)) G_VV + ((W+5)/(4L)) G_VV.Pi_trace`; `G(trace,trace) = -4L(4 lam - 1)`; `R_Y = R_4 + (5W - 45)/(4L)` | 20/20 each |
| A2 | base not Einstein at the point; third derivatives of the section enter the 2-jet of `G` | 20/20 |
| A3 | `Ric_4` by two routes | 20/20 |
| A4 | `G_AB G^AB` with the full inverse metric = general-`lam` formula | 20/20 |
| A5 | `lam = 1/2` form with `99/2` and `2115/8`; `R_Y = R_4 - 10/L` | 11/11 |
| A6 | `G(-g; L) = -G(g; -L)` as 2-jets (value, first, second derivatives), Ricci equal, `R_Y` opposite, norm equal | 2 jets |
| A7 | total signature by exact inertia: `(+,+,+,+)`, `L > 0`: (13,1); `(+,+,+,+)`, `L < 0`: (5,9); `(-,+,+,+)`, `L > 0`: (9,5); `(+,-,-,-)`, `L > 0`: (7,7); general count | 20/20 |

Why the blocks hold [imported, hand - the verifier's argument]: the section
is parallel for its own connection, so it is a horizontal submanifold and
the curvature of the linear connection annihilates the fibre point there;
the integrability tensor of the horizontal distribution vanishes along the
whole section with its derivatives along the section. Off the section this
fails (phase678). The statement is not a symbolic identity here: it is
sampled exactly.

### 3.2 Contraction (B1, B2) [exact]

`gamma L = -9(25 lam - 7)/(4 lam - 1)`,
`delta L^2 = 45(235 lam^2 - 130 lam + 18)/(2 (4 lam - 1)^2)`; at `lam = 1/2`:
`a = 21/4`, `b = 15/4`, `C = -10`, coefficients `(1, 5/2, -99/2, 2115/8)`.
`Ric^2 = Weyl^2/2 + R^2/3 - Euler/2` from the typed-in four-dimensional
definitions. The scaling with `L` is by counting dimensions [hand] and is
sampled through the jets (ten values of `L`).

### 3.3 Fluctuation operators (C0-C5) [exact, sampled at points]

All identities of section 2.3 hold on 92/92 perturbations per family (6 sign
cases x 15 monomials + 2 random quartics). They are not vacuous: every
perturbation that carries the fourth-order part (`t^4`, `t^2 w^2`, `w^4` in
each sign case, and the random quartics; 20/20 per family) gives a nonzero
value on both sides; monomials odd in `w` or of low degree are annihilated
at the point by both sides. Raw values for `t^2 w^2` are in the full output
JSON (`results.fluctuationSamples`).

That every direction is critical once the conformal one is, follows from
the symmetry of the background [hand]; the tensor direction is checked (C2).

### 3.4 Numbers at `lam = 1/2` (D1-D4)

- **D1 [exact]:** `K L = 235/264`, `gamma_eff L = 364/33`, `M^2 L = -37/4`,
  `m0^2 L = -99/34`, `m0^2/M^2 = 198/629`, `M^2/K = -2442/235`,
  `m0^2/K = -13068/3995`; massless-factor coefficient
  `gamma_eff - 4 cw K = -2 cw M^2 = 37/(4L)`.
- **D2 [exact algebra; reading as weights: hand; scalar: imported]:**
  `1/(alpha B (B - M^2)) = (1/(alpha M^2)) (1/(B - M^2) - 1/B)`: the two
  spin-two factors enter with exactly opposite coefficients whenever
  `alpha != 0`, `M^2 != 0`. The residue of the conformal kernel at
  `box = m0^2` is `1/gamma_eff` [exact]; that the scalar therefore has the
  sign of `gamma_eff`, and that `(box + 4K)` is not a propagating factor, are
  **imported from the exploration and its verification as hand arguments,
  not re-derived here**. For every `lam` the scalar sign so obtained agrees
  with the massless spin-two one, so reversing it would not rescue the model.
- **D3 [exact arithmetic + A6; the sign convention of a weight is a hand
  choice]:**

  | frame | `K` | `M^2` | `m0^2` | massless | scalar | massive spin-two |
  |---|---|---|---|---|---|---|
  | plus frame, `L > 0` (total (13,1) or (9,5)) | + | - | - | + | + | - |
  | repo convention `(+,-,-,-)`, `L > 0`, total (7,7) | - | + | + | - | - | + |

  The scout that preceded the exploration reported "both squares negative".
  That is true in the plus frame with `L > 0` only. In the repo's own
  convention both squares are positive and the failure is the
  opposite-weight mode alone. The exploration anticipated this (0.75)
  before its runs; `predictions_before_run.txt` records it.
- **D4 [arithmetic on an imported spectrum formula]:** with the
  transverse-traceless levels `-box = (l(l+3) - 2) K` of the four-sphere
  (imported, not re-derived), the form `(X + 2K)(X + 4K - gamma_eff)` at
  `L > 0` is negative on the lowest level `l = 2` only. A positive form in
  the positive definite reading would not remove the opposite Lorentzian
  weights.

### 3.5 General `lam` (E1-E5) [exact]

Closed forms as in section 0, item 6, plus
`M^2/m0^2 = 17(1675 lam^2 - 850 lam + 108)/(18 (25 lam - 7)^2)`,
`M^2/K = -6(1675 lam^2 - 850 lam + 108)/(5(235 lam^2 - 130 lam + 18))`,
`m0^2/K = -108(25 lam - 7)^2/(85(235 lam^2 - 130 lam + 18))`.
Discriminants `-20`, `-1100`, `-6800`. Sign theorem two ways: (i)
`K M^2 < 0`, `M^2 m0^2 > 0`, `K gamma_eff > 0` as exact rational-function
identities with sign-definite numerators; (ii) `gamma^2 - 11 delta =
-46 a^2 + 54 ab - 18 b^2` and `gamma^2 - (34/3) delta = -(143/3) a^2 + 54 ab
- 21 b^2` are negative definite (discriminants `-396`, `-1088`) and
`5a - 3b = 15` identically. At `lam = 7/25` the coefficient of `R` vanishes
while the constant term is `75/(2 L^2)`: no constant-curvature critical
point. For `1/4 < lam < 7/25` the two signs of `L` exchange roles. The
exploration's printed table at ten values of `lam` is reproduced 10/10
(`results.tableOfSampledLam`).

### 3.6 Rigidity table (F1-F4) [exact arithmetic, `lam = 1/2`, plus frame]

| variant | `K L` | `M^2 L` | `m0^2 L` | remark |
|---|---|---|---|---|
| natural contraction | 235/264 | -37/4 | -99/34 | the model |
| trace leg with a minus sign | 93/104 | -483/52 | -39/14 | not covariant on a Lorentzian base |
| nine legs with a minus sign | -5/48 | -179/8 | -9/5 | not covariant on a Lorentzian base |
| all vertical legs with a minus sign | 39/152 | -1113/76 | -57/26 | not covariant on a Lorentzian base |
| horizontal legs only | 7/4 | 0 | -21/4 | perfect square; double spin-two factor; degenerate, not one-signed |
| `R_Y` alone | 5/3 | - | - | second order, massless mode only; general `lam`: `5(18 lam - 5)/(12 (4 lam - 1))` |
| equation `G_Y = 0`, horizontal legs | 7/4 | - | - | second order; trace leg wants `R L = 21/2`, nine legs `R L = 15/2`: incompatible for every `lam` |

The two second-order variants have a single massless mode and one pure
number each, but they are not what the first-order action gives, and the
equation variant is inconsistent on the vertical legs.

### 3.7 Negative controls (G1-G5) [exact]

- G1: twice the section's connection in `Dg`: horizontal, mixed, vertical
  and scalar statements all fail on both jets tried.
- G2 (new here): the connection frozen at its point value - the metric of
  `Y` at the point is unchanged, only its derivatives change: horizontal,
  mixed, vertical and scalar statements all fail; the frame check still
  holds, as it must.
- G3: `lam + 1/10` in the metric against `lam` in the expected blocks: fails.
- G4: the `alpha` part of the tensor identity fails with `cw = alpha`
  (7/15 monomials), with `(box - 3K)` for `(box - 4K)` (4/15), with
  `c2 = beta + alpha/4` (4/15); the conformal one fails with the wrong `c2`
  (6/15). One failing monomial refutes a wrong identity.
- G5: `100` for `99`, `2116` for `2115`, `3` for `5/2` in the Lagrangian:
  none reproduces `235/264`, `-37/4`, `-99/34`.

## 4. Verdict

**NO-GO** for the restricted `|G_Y|^2` action in every variant, within the
assumptions of section 1. The numbers are rigid, the squares have a
frame-dependent sign, and there is always exactly one mode of opposite
weight: the massive spin-two mode. This is a property of a model of ours;
it says nothing about the draft and nothing about nature.

## 5. Comparison with the Python work

- **Discrepancies in any formula or number: none.** Every value of the
  exploration and of the verifier that this program recomputes is reproduced
  exactly, including the ten-row table.
- Differences of method: own jets and seeds; the section's connection from
  a degree-3 ring by differentiation; fluctuation identities by truncated
  polynomial arithmetic on the complete 4-jet at a point instead of symbolic
  functions; the three coefficients `alpha`, `beta`, `gamma` checked
  separately; criticality for a general constant term; two mostly-minus
  sign cases in the half-space chart; the frame map as an exact statement
  about 2-jets; total signatures by exact inertia; the frozen-connection
  control.
- Weaker than the Python in one respect: its fluctuation identities are
  symbolic in the point and in `k`; here they are exact at eight points
  (six with the complete 4-jet). The verifier's exponential-slicing chart
  was not ported.

## 6. Record of the first run

The first run gave 31/33 (`run_logs/first_run_31_of_33.log`, kept). The two
failures were not mathematical: every identity counted 92/92 and every
control behaved. Two thresholds of mine that guard against vacuous passes
were mis-set before the run - I had required the `alpha` part to be nonzero
on more than half of the monomials and each wrong operator to fail on at
least 10 of 15, without working out that monomials odd in `w` or of low
degree are annihilated at the point by both sides. They were replaced by
criteria with a reason: every perturbation carrying the fourth-order part
must give a nonzero value (20/20), and a wrong identity must fail on at
least one monomial. No expected value, formula or tolerance was changed.
`predictions_before_run.txt` predicted 85 % for C3/C5 passing and named a
slip of mine as the main risk; the slip was in the vacuity guard, not in
the extraction. Run time predicted 10 s to 3 min; actual 4 s.

## 7. NOT DONE

- The vector sector and the remaining (non-conformal) scalar sector of the
  second variation. Expected [hand] to add no further squares; not computed
  by anyone in this chain.
- A full constrained analysis of the scalar sector; the scalar weight sign
  is a hand argument [imported].
- The next order in `1/kappa`; the true critical point of the first-order
  action over a non-flat section.
- Fibre integration instead of restriction to the section.
- The fixed-`Y` variant (total space built from a background section, only
  the section varied): the second variation would differ.
- A symbolic block identity in the jet, `L` and `lam` (sampled exactly at 20
  jets here plus 4 runs for the frame map, 16 and 23 jets in the Python; phase678 has it symbolically on the
  round base only). `lam = 1/4` and `7/25` themselves not sampled in group A.
- Non-Einstein critical points (every Einstein metric with the stated `K` is
  critical [hand]; others not examined).
- A constant-curvature background with `K > 0` and a positive definite
  metric (not in the half-space chart; the identities are polynomial in `K`
  [inferred]).
- Fluctuation identities symbolic in the point (exact at sampled points
  here).
- The pairing normalisation `<c,c> = -G_AB G^AB` of phase679 and the factor
  `(1 - r^2)` at `r != 0` were not recomputed.
- Background-specific bounds on constant-curvature spaces were not applied;
  they cannot change the opposite-weight statement.
- No wiring into the validation surfaces was done by this study.

## 8. Files

- `Num.cs` - rationals, polynomials and rational functions of `lam`,
  inverse and inertia over Q, deterministic generator.
- `Ring.cs` - truncated polynomial rings; inverse, square root; Christoffel
  symbols and Ricci tensor of a metric with ring-valued components.
- `Total.cs` - the total space at a section point (group A, G1-G3).
- `Fluct.cs` - second variation on the half-space chart (group C, G4).
- `Program.cs` - the checks, the model algebra (groups B, D, E, F, G5), the
  output.
- `predictions_before_run.txt` - written before any code existed.
- `run_logs/` - console output of the first run (31/33) and of the final
  run (33/33).
- `exploration_scripts/` - the exploration's notes, expectations, scripts
  and logs, unchanged.
- `independent_verification/` - the verifier's notes, expectations, scripts
  and outputs, unchanged.
