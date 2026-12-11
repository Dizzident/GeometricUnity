# Phase671 - the signature sector the draft adopts: Aff(4)-invariant solutions of the displacement equation exist for every real kappa

**Status of this document.** OUR analysis of one algebraic equation on one
ansatz over a fixed homogeneous background. It is not the author's theory, it
is not a prediction, and no number here is compared with any measurement.
Every number is a property of the stated geometric or algebraic setting.
`promotedPhysicalMassClaimCount = 0`. Not wired into the generator, traversal,
package or integrity surfaces; writes only inside its own directory.

**History.** Explored in Python outside the repository on 2026-12-11 (label
x672; exact rationals in parts, floating point in parts), then ported and
re-derived exactly here in C#. The exploration's pre-run predictions are kept
verbatim (`predictions_before_run_x672.txt`); this phase's own pre-run file is
`predictions_before_run.txt`, written before any C# code existed. The
exploration's scripts are copied unchanged into `exploration_scripts/`
(scripts only; they contain a scratch path and are not run by this phase).
Its first run failed and was redone; the record of that is
`exploration_scripts/failed_run1/README.txt` (no separate script versions of
the failed run exist: the faulty helper was corrected in place in `s7_W.py`).
The project file compiles only the C# sources of this directory and three
linked read-only helpers (rational type, exact linear algebra, report class of
phases 665-666). `exploration_starting_guesses.json` holds floating-point branch points of the
exploration; they are used as Newton STARTING GUESSES only and enter no
verdict.

**This port DISAGREES with the exploration in one of its main items
(section 3).** The existence statement stands and is re-certified here in
full; the description of the perturbative branch does not.

Labels: **[proved]** exact identity or a short argument from exactly computed
ingredients; **[certified]** exact inequality check (rational arithmetic) of a
Newton-Kantorovich-type or majorant condition; floating point only proposes
the centre, the approximate inverse, the weights; **[computed]** exact
computation at the stated member or point; **[sampled]** exact arithmetic at
finitely many members, no general statement; **[float only]** floating point,
no certificate; **[inferred]**; **[recalled]**; **[not ported]**.

Run:

```
cd studies/phase671_adopted_signature_homogeneous_solution_audit_001 && taskset -c 0-3 dotnet build -c Release
taskset -c 0-3 dotnet run --no-build -c Release --project studies/phase671_adopted_signature_homogeneous_solution_audit_001/Phase671AdoptedSignatureHomogeneousSolutionAudit.csproj
```

About 38 seconds, at most 4 threads, peak working set about 1.1 GiB. 25 of 25
checks pass. Outputs: `output/adopted_signature_homogeneous_solution_audit.json`
and `..._summary.json` (both carry the `checks` array). Two diagnostic
switches (`P671_ARC`, `P671_DUMP`, environment variables) print floating-point
traces and stop or dump; they take part in no verdict.

## 0. Results in one page

Setting: Y^14 = bundle of Lorentzian metrics over flat R^4, tautological
metric, homogeneous under Aff(4); displacement equation
Upsilon(T) = n_E E3A(F_B + d_B T + T^T) + kappa T = 0 for Aff(4)-invariant T
(a Wang map A = B + T). Adopted sector: fibre parameter lambda > 1/4 (fibre
(6,4), total (7,7)); main value lambda = 1/2, L = n_E = 1 (only
kappa sqrt(L)/n_E matters; taken over from the exploration's P5, not
re-derived).

1. **Correction of an earlier shorthand.** "The signature the draft adopts has
   no symmetric solution" is wrong as a shorthand. What is true: it has no
   MAXIMALLY symmetric solution (no Einstein point for lambda > 1/4,
   phase665). Aff(4)-invariant solutions of the displacement equation exist
   there for EVERY real kappa **[certified, lambda = 1/2]**.
2. **Invariants [computed + recalled count].** 216 = 80 tangent-leg + 136
   fibre-leg; by Clifford degree 1,3,3,7,20,31,30,26,30,31,20,7,3,3,1; parity
   classes 108/108; k/p split 122/94 (not 108/108); k and P-even 59.
3. **The equation is an exactly quadratic system** Upsilon = c + M T + Q(T,T)
   + kappa T on 216 rational coordinates; tables validated by full
   comparisons with a dictionary reference implementation **[computed]**.
4. **Constant term at lambda = 1/2 [computed].** E3A(F_B)_j = -(21/4) G_j on
   the 4 horizontal legs and the trace leg, -(15/4) G_j on the 9 traceless
   fibre legs (Ric/g = +1/4, -5/4; R = -10); nonzero exactly on the three
   degree-one invariants. So T = 0 does not solve the E3A member.
5. **Closed sub-systems [proved on the tables].** The labels k/p and P are
   gradings of the system; the sectors k (122), P-even (108), k and P-even
   (59) are stable. The smallest stable linear subspace containing the
   constant term, W, is a coordinate subspace of dimension 55 (Clifford
   degrees 1, 2, 5, 6, 9, 10 with multiplicities 3, 3, 13, 16, 13, 7).
6. **Structural facts [proved, lambda = 1/2].** Upsilon_kappa(alpha T) =
   -alpha Upsilon_(-kappa)(T) for the grade involution (the sign of kappa is
   immaterial); E3A(F_A) has no component on the four invariants of degree
   13/14 (for kappa != 0 those four coordinates of any solution vanish; at
   kappa = 0 there are 212 equations in 216 unknowns); the central shift
   theta^I (x) 1 leaves F unchanged.
7. **Existence [certified].**
   * (i) For |kappa| >= 603/8 exactly one solution in an explicit box (W-system
     and full 216-system; exact majorant and contraction inequalities): the
     perturbative root.
   * (ii) The perturbative root is ONE continuous curve of regular solutions
     (chain X: 125 interval certificates, all 124 junctions verified) from the
     box down to kappa = 8224/1024 = 8.03125. **Float only:** it turns back at
     kappa ~ 8.0252.
   * (iii) Chains C1 (551 intervals, [-1/1024, 3/2], one curve), C2 on
     [3/2, 33/4] and X cover [0, 603/8] contiguously and overlap the box. With
     item 6: a real solution in W for every real kappa. **No part of "every
     real kappa" rests on the exploration's certificates.** A second cover as
     in the exploration (C1 and C2 only, 545 intervals on C2) also holds.
8. **Structure of the solutions examined** (X at kappa = 20; Y at 8; C2 at 5
   and 20; two solutions at kappa = 0): 216 x 216 Jacobian invertible at the
   four kappa != 0 solutions (isolated) **[certified]**; at the two kappa = 0
   solutions the corank is EXACTLY 5 (at most 211 **[proved]** for every T in
   W, at least 211 **[certified]**) and the kernel is not inside the span of
   the 31 directions [A, eps] **[proved]**; stabiliser of T in so(7,7) exactly
   so(1,3), dimension 6, at all six **[certified]** (91 at lambda = 1/5,
   **[computed]**); not flat (**[proved]** for every solution with kappa != 0,
   **[certified]** at the two kappa = 0 solutions); span{F_ab} of rank 91 at
   the rational centres **[computed at the centre]** against 16 for F_B;
   pairing inertia on the invariants (112,104), exact.
9. **Other members.** E3C(F) = 0 for every Riemann-type curvature of the four
   metrics considered **[proved on a spanning set; own addition]**, so T = 0
   solves the commutator-type member for every kappa: "the solution must be
   displaced" is member-dependent. For (1 +- Omega^) E3A at lambda = 1/2:
   T = 0 is not a solution, T = -(n_E/kappa)(1 +- Omega^) E3A(F_B) is an exact
   solution for every kappa != 0 **[proved]**. lambda = 1/3 and 1: W again
   55-dimensional (same coordinates), boxes certified from 553/8 and 155/2.
10. **Not known.** The complete solution set (the exploration's numerical
    search has a low hit rate; nothing here bounds the number of solutions);
    solutions outside W for kappa != 0 (neither found nor excluded); what
    propagates on these solutions (no fluctuation analysis); existence for
    small kappa at lambda = 1/3 and 1. Only the displacement equation is
    solved, with the metric of Y FIXED; the metric equation is not considered.

## 1. Setting and conventions (those of phase665)

* Y = Aff(4)/O(1,3), base point (0, eta), eta = diag(+,-,-,-); aff(4) as 5x5
  matrices; m = translations (+) eta-symmetric matrices with basis e_i, S_ij,
  D_k, I; metric (e_i,e_j) = eta_ij, (S,S') = 4(tr SS' - lambda tr S tr S').
  Own geometry class `Geom` with lambda as an argument (phase667's linked
  class is fixed at lambda = 1/5). Each basis element carries a rational scale
  so that the Gram is integral: (1,-1,-1,-1,-2,-2,-2,2,2,2,2,6,3,g_I),
  g_I = -1, -3, -3, 5 at lambda = 1/2, 1/3, 1, 1/5. No square root occurs.
* Nomizu: Lambda(X)Y = (1/2)[X,Y]_m + U(X,Y); R(X,Y) = [Lambda X, Lambda Y]
  - Lambda([X,Y]_m) - ad([X,Y]_h).
* Clifford: {G_a,G_b} = 2 g_ab; sigma(A) = (1/2) sum_{c<d} (A^c_d/g_d) e_cd;
  F_ab = (1/4) R_cdab G^c G^d; (T^T)_ab = [T_a,T_b];
  E3A(w)_j = - sum_{a<b} {G_jab, w^ab}; E3C(w)_j = sum_{a<b} [G_jab, w^ab];
  chirally projected members: G_jab replaced by (1 +- Omega^) G_jab,
  Omega = G_0...G_13, Omega^2 = 2304, Omega^ = Omega/48 at lambda = 1/2.
* Wang: an invariant connection is A = B + T, B = sigma o Lambda,
  F(A)_ab = [A_a,A_b] - C_ab^c A_c - C_ab^k sigma(ad k). Checked exactly:
  d_B d_B T = [F_B ^ T] on 174 samples, Bianchi on all 364 triples, Wang
  curvature = F_B + d_B T + T^T = sigma(R) at T = 0.
* Invariant basis: 216 integer vectors in m (x) Cl ("upper components"), found
  block by block (leg type, Clifford tri-degree, weight class) as the reduced
  kernel of three isotropy generators mod p = 2^31 - 1, lifted, and VERIFIED
  exactly under all six generators; additionally each is equivariant in the
  reference algebra. The count 216 is the weight-multiplicity formula
  **[recalled]**; classes outside the candidate set are not searched.
  The basis coincides vector by vector with the exploration's (check A3).
* Coordinates of an invariant: read at the pivot of each basis vector.
  Tables: bilinear table in checked 64-bit integers, linear parts through the
  reference algebra with full span checks.
* Pairing p(X,Y) = - scalar part of XY, <T,S> = sum_j g^jj p(T_j,S_j).

## 2. What is proved, certified, computed, sampled, float only, inferred

**Proved.** Items 5 and 6 (exact pattern statements on the validated tables at
lambda = 1/2); the upper bound 211 on the rank of the Jacobian at kappa = 0
for every T in W (block structure, four vanishing rows in (k,P-even), one
vanishing column in (p,P-even)); "the kernel at kappa = 0 is not inside
span{[A,eps]}" (the central direction is scalar, a commutator has no scalar
part); "every solution with kappa != 0 is not flat" (F = 0 would force
kappa T = 0, and T = 0 is not a solution); E3C(F) = 0 on all 5565
Kulkarni-Nomizu products of elementary symmetric tensors in each of four Gram
frames, hence on every algebraic curvature tensor of these metrics (spanning
property **[recalled]**); the exact solutions of the chirally projected
members (O(d_B c) = 0 and O(c ^ c) = 0, checked in the Clifford algebra
directly, plus a direct evaluation at kappa = 3/7 and -5).

**Certified.** The boxes (item 7 i; also at lambda = 1/3, 1); every interval
certificate (for each kappa of the interval: exactly one solution in a
weighted ball around a dyadic centre line, Jacobian invertible there; the
inequality is stated in `Cert.cs`); the junction checks (at a common kappa the
small ball of one certificate lies inside the uniqueness ball of the next:
the two certified solutions coincide, so a chain is one continuous curve);
X is the perturbative root (point certificates on the chain at kappa = 603/8,
303/4, 76 lie inside the box); X and Y differ (disjoint certified balls at
kappa = 8.03125, 8.5, 9); invertibility of the 216 x 216 Jacobian, of the
211 x 211 minor at kappa = 0 and of the 85 x 85 minors of X -> X.T at the TRUE
solutions (exact bound delta + |Y| x perturbation < 1); non-flatness at
kappa = 0 (one exact coefficient of F_01 against an exact Lipschitz bound).

**Computed (exact, at the stated point).** Rank 31 of the directions [A,eps]
and rank 91 of span{F_ab} are computed at the RATIONAL CENTRE of the certified
ball (radius about 1e-22), not at the true solution; the rank 91 is a full
rank mod p = 2^61 - 1. Pairing inertia (112,104), (63,59) on k, (49,45) on p:
exact fraction-free congruence (the exploration had floating-point spectra).

**Sampled.** lambda = 1/3, 1/2, 1 only (plus the 1/5 control). Nothing is
claimed for general lambda > 1/4.

**Float only.** Turning points (check E6): perturbative curve X at
kappa ~ 8.025159, 8.026294, 7.674254; curve Y at ~ 7.645944. The majorant
threshold 74.5953. Determinant signs quoted for the chains (labels only; the
continuation routine uses them to refuse a silent change of curve, which can
only reject certificates, never accept one).

**Inferred.** That the exploration's solution "perturbative branch,
kappa = 8" is the point Y(8): norm agreement to five digits (0.63849), and
chain Y is started from the exploration's own path points. That its chain
changes curve between its centres 8.03287 and 8.03567: comparison of the
norms stored in its certificate files with my chains, done outside the
program.

**Spot audit (falsification test, not a proof).** Check E5: for 72
certificates (random, narrowest, worst quality number) an independent point
certificate with 100 fractional bits at both ends of the interval lies inside
the small ball of the interval certificate: 144 of 144.

## 3. Disagreements with the exploration

1. **Its item "certified continuation of the perturbative branch down to
   kappa = 7.6484 (296 intervals), same branch near kappa = 76, ending in a
   fold near 7.6471" is WRONG as stated.** Its 296 intervals are contiguous in
   kappa and each certifies a solution, but they do not lie on one branch.
   Here: chain X (the perturbative root, tied to the box) is one continuous
   certified curve on [8.03125, 76]; chain Y is one continuous certified curve
   on [7.646484, 9.25]; X and Y are certified different on their common range;
   the exploration's low-kappa intervals lie on Y. The exploration checked its
   chain against the box near kappa = 76 only and never compared consecutive
   certificates; near kappa = 8.034 the two curves differ by less than 1e-4 in
   norm and Newton's method steps from one to the other unnoticed. The
   junction check that exposed this is an addition of this phase.
   **Existence is not affected.**
   Confirmed independently of the C# tables, in floating point, with the
   exploration's own corrected reduced system (`port_side_check_two_curves.py`,
   run once outside the program): two different solutions at kappa = 8.5
   (norms 0.54231 and 0.62459, largest coordinate difference 0.059); the first
   continues upward to the perturbative root and downward only to 8.0252; the
   second runs continuously from 8 to 9.
2. **The fold "kappa_c ~ 7.6471" (float) is not a turning point of either
   curve.** Float values here: 8.0252 for the perturbative curve, 7.6459 for
   Y; Y is certified to exist at 7.646484 < 7.6471.
3. Consequently the exploration's structural statements for "the perturbative
   branch at kappa = 8" are statements about the solution Y(8). They are
   reproduced for that solution.
4. The exploration's "second branch" C2 is not one curve either: chain C2
   changes curve at kappa ~ 19.845914 (recorded inside a chunk; determinant
   sign +1 -> -1) and the junctions near 12.46-12.51 and 29.83-30.10 are not
   shown to connect (different norms on the two sides). Its coverage
   statement is unaffected and is reproduced.
5. No disagreement in any other ported number: 216, the splits, -21/4, -15/4,
   -15/2, 312, 55 and its degree pattern, the same 55 coordinates, the table
   counts (452712 raw bilinear entries; reduced system 3 / 312 / 8219), 603/8,
   553/8, 155/2, the float threshold 74.5953, 2304, the norms of the tested
   solutions, the stabiliser 6 and the ranks 91 / 16 / 31, the inertia.

Differences of method (none changes a result): W by support closure plus an
exact echelon closure inside it; own step rule and own interval counts
(X 125, Y 217, C1 551, C2 545; the exploration: 296 and 1048); certificates
carry two radii (a small ball and a uniqueness ball); point certificates with
100 fractional bits and an exact Newton polish; corank at kappa = 0 determined
exactly (5) instead of a float range; the chirally projected members checked
directly in the Clifford algebra, without tables for them.

## 4. Failures and redefinitions

**Of the exploration.**
* Its first run: a helper for the symmetric bilinear form halved the diagonal
  terms Q_k,ii, so its reduced 55-variable system was not the restriction of
  the true system. Caught by a residual check against the 216-variable system
  (residual of order one). Everything computed from it was discarded and
  redone. (Here the full-system residual is checked exactly at every point
  certificate: at most 7e-27.)
* Failed predictions: P6 (dim W guessed 6..40; it is 55); P8 (flat invariant
  connections at kappa = 0 in positive-dimensional families; the kappa = 0
  solutions examined are not flat and are isolated up to the central shift);
  P7 (the fold; see section 3).
* Found by this port: items 1-4 of section 3.

**Of this phase, before the final run.**
1. Run 1 (21 of 23): the "same branch" check compared the tubes of interval
   certificates with the box; the tubes are wider than the box in coordinates
   where the box is of width 1e-11. Replaced by point certificates tied to the
   chain.
2. Run 1: the chunk [16,20] of the second branch stopped at
   kappa = 19.84591378 (a turning point of the curve being followed), so the
   cover by C1 and C2 failed. Tracing this, and three junction failures of the
   "perturbative" chain exactly at a chunk boundary (kappa = 9: the chunk
   coming from 8 arrived with norm 0.64, the chunk started at 9 had norm
   0.48), led to section 3.
3. **Redefinition after seeing results** (recorded as such): the single chain
   "perturbative branch from 7832/1024" was split into X and Y; check E2 now
   says "one certified curve from 8224/1024"; check E3 (the disagreement) is
   new; the existence check uses C1, C2 up to 33/4 and X; the continuation
   routine refuses a certificate whose determinant sign differs from its
   predecessor's, and a change of curve is allowed and recorded on C2 only.
4. **The fold check was redefined.** Its first form asked for a turning point
   within 2e-3 of 7.6471 and PASSED in run 1 with 7.645944, i.e. for the wrong
   reason. It now records the turning points of X and Y and requires only
   that they lie below the certified lower ends of the two chains.
5. Failed predictions of mine (`predictions_before_run.txt`): the perturbative
   branch from about 7.65 (it is one curve only from about 8.03); the fold to
   three or four digits; "a few bridging intervals" (none needed on X, Y, C1;
   on C2 the check fails at genuine changes of curve); "no disagreement".
6. Added after the first complete run, all passing at once: cross-checks of
   the sparse isotropy and so(7,7) actions against the reference algebra, the
   exact full-system residual at point certificates, the spot audit E5, chain
   Y extended down to 7830/1024.
7. One message of check A6 indexed the wrong result slots; fixed before the
   first run.

## 5. Not ported

Multi-start searches and their solution counts; floating-point spectra of the
Jacobian and inertia of P.J; the on-shell value of the action density;
solutions outside W at kappa = 0 (float corank 4) and the large solution with
float corank 6; the "stabiliser of A = B + T" variant (B is not a tensor);
the test at random T of script s17; pointwise certificates at lambda = 1/3
and 1; Brouwer boxes and searches for the chirally projected members
(superseded by the exact solution); the further folds of the exploration's
arclength run; the scaling statement P5.

## 6. What an independent verifier should re-derive first

1. X and Y are different at kappa = 8.5: two Newton solutions of the
   55-variable system with coordinate norms 0.54231 and 0.62459, then the
   continuation of each in small steps towards 8.03 and towards 9. This is the
   disagreement; it needs no part of this program beyond the tables.
2. The tables c, M, Q against an independent evaluation of E3A(F_(B+T)):
   everything else hangs on them.
3. The certificate inequality in the header of `Cert.cs` (two radii), by hand.
4. The majorant box at 603/8.
5. The structural corank-5 argument at kappa = 0 and the spanning-set
   statement for E3C.
