# Phase665 - the draft-literal background: unique Einstein point of the tautological total-space metric, and the displacement equation on the invariant ansatz

**Status of this document.** OUR analysis of the background that the April
2021 draft names literally: the Levi-Civita connection of the metric on the
tangent bundle of Y, for Y the bundle of Lorentzian metrics over flat
X = R^4. It is not the author's theory, it is not a prediction, and no number
here is compared with any measurement. Every number is a property of the
stated geometric or algebraic setting. `promotedPhysicalMassClaimCount = 0`.
Not wired into the generator, traversal, package or integrity surfaces; writes
only inside its own directory.

**History.** The computation was proposed by an independent reviewing agent on
2026-12-10, explored the same day in Python outside the repository (label
x666; sympy / numpy, exact in parts, floating point in parts), and then ported
and re-derived exactly here in C#. The exploration's pre-run predictions are
kept verbatim (`predictions_before_run_x666.txt`); this phase's own pre-run
file is `predictions_before_run.txt`, written before any C# code existed. The
exploration scripts are copied unchanged into `exploration_scripts/` (scripts
only; they contain a scratch path and are not run by this phase).

**Difference from phases 654-656.** Those phases used a different background
connection (Levi-Civita on the tangent part plus the induced connection on the
fibre; choice C4 of phase654) and restricted forms to X (C3), with the metric
varied (C13 of phase655). This phase uses the other option named there: the
Levi-Civita connection of the metric on Y itself, on all of Y, with the metric
of Y fixed.

Labels: **[proved]** exact identity in the stated variables, or a short
argument from computed ingredients; **[computed]** exact computation at the
stated member; **[sampled]** exact arithmetic at finitely many members or
points, no general statement; **[inferred]** follows from computed results
through a recalled theorem; **[recalled]** standard fact not re-derived here;
**[not ported]**.

Run:

```
cd studies/phase665_total_space_einstein_point_and_literal_vacuum_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase665_total_space_einstein_point_and_literal_vacuum_audit_001/Phase665TotalSpaceEinsteinPointAndLiteralVacuumAudit.csproj
```

About 2 seconds, at most 4 threads. 27 of 27 checks pass. Outputs:
`output/total_space_einstein_point_and_literal_vacuum_audit.json` and
`..._summary.json`.

## 0. Results in one page

1. **Hypersurface model.** With P the affine matrix of x and
   Q = P^T diag(g, s) P on R^5, the invariant form
   tr(Q^-1 dQ Q^-1 dQ) - mu tr(Q^-1 dQ)^2 restricted to the image is
   G_mu(dg,dg) + (2/s) g(dx,dx); so g_tot is that induced metric with L = s/2.
   **[proved]** at n = 2 (symbolic); **[sampled]** at n = 4 (6 rational
   points, both trace parts separately, s of both signs).
2. **Ricci tensor** of g_tot = h g(dx,dx) + L G_lambda(dg,dg) for
   Aff(n)/O(1,n-1), n = 2, 3, 4, symbolic in lambda, L, h, with
   w = 1 - n lambda **[proved]**: diagonal in the adapted basis, mixed block
   zero, and

       Ric/g = -1/(4 L w)      on the horizontal block and the fibre trace direction,
       Ric/g = -(n+1)/(4 L)    on the traceless fibre directions.

   For n = 4: 1/(4L(4 lambda - 1)) and -5/(4L) on 9 directions. h drops out.
3. **Einstein iff lambda = 1/(n+1)** for every L != 0 of either sign
   **[proved]**: the difference of the two ratios times 4Lw is (n+1)w - 1. For
   w < 0 (lambda > 1/n) the two ratios have opposite sign, so there is **no
   Einstein point for lambda > 1/4** (n = 4), any L. At n = 4:
   lambda = 1/5, Ric = -5/(4L) g, R = -35/(2L). At n = 2: lambda = 1/3,
   R = -15/(4L). The scalar curvature equals phase652's C(lambda)/L
   **[proved]** (two Moebius functions equal at 14 points).
4. **At lambda = 1/5** (L = 1, -1, 3/2, -2/7) **[computed]**: nabla Riem = 0;
   the curvature operators span a 10-dimensional Lie algebra, closed under
   ad Lambda(Z) (the holonomy algebra); Killing form inertia (6,4) for L > 0
   and (4,6) for L < 0; commutant in gl(14) of dimension 1; stabiliser of Riem
   in so(T) of dimension 10. Signatures: fibre (7,3), total (8,6) for L > 0;
   (3,7), (4,10) for L < 0.
5. **Elsewhere** **[sampled]**: 13 rational lambda != 1/5 with L = +1 and -1
   (26 members): nabla Riem != 0, curvature operators generate all of so(T)
   (dimension 91), stabiliser of Riem of dimension 6.
6. **The four tangent-normal connection matrices** X_m = Lambda(e_m) generate
   a Lie algebra of dimension 10 at lambda = 1/5 **[computed]** (it equals the
   holonomy algebra) and 91 at the 26 other members **[sampled]**.
7. **Displacement equation on the ansatz T = x Gamma_a e^a at lambda = 1/5**,
   convention {Gamma_a,Gamma_b} = 2 g_ab **[computed]**: d_B T = 0;
   T^T = 2 x^2 Gamma_ab; E3A(F_B)_j = -(15/(2L)) Gamma_j;
   E3A(T^T)_j = 312 x^2 Gamma_j; the true gradient of the cubic term is three
   times the naive term on the ansatz (936 = 3 * 312) and is NOT at a generic
   T (explicit exact counterexample); the adjoint term drops. Equation:

       n_E (312 x^2 - 15/(2L)) + kappa x = 0,
       x = ( -kappa +- sqrt(kappa^2 + 9360 n_E^2 / L) ) / (624 n_E).

   For L > 0: two real roots of opposite sign for every real kappa.
8. **Opposite Clifford sign** {Gamma_a,Gamma_b} = -2 g_ab **[computed here;
   the exploration only argued it]**: the same literal formulas give
   n_E (312 x^2 + 15/(2L)) + kappa x = 0, with real roots only if
   kappa^2 >= 9360 n_E^2 / L. **Whether the equation has a real solution for
   every kappa depends on the real-form convention.**
9. F_A at the solution is neither flat nor of constant-curvature type
   **[computed]** (the curvature operator of the background has rank 10 on a
   91-dimensional space). On-shell action density
   7 n_E x (208 L x^2 + 15)/(2L), nonzero.
10. **lambda != 1/5** **[sampled, 4 values]**: the invariant degree-one ansatz
    does not close for the draft-form equation.
11. **The draft's text and our computation.** The unique Einstein point of the
    tautological metric lies in the trace-sign sector that the draft's text
    sets aside (fibre (7,3)/(3,7), total (8,6)/(4,10); draft lines 1084-1085);
    in the sector the draft adopts (lambda > 1/4) there is none.

## 1. Setting and conventions

* Y = {(x, g)}: g a Lorentzian form on R^4, base X = R^4 flat. Tautological
  metric g_tot = h g(dx,dx) + L G_lambda(dg,dg),
  G_lambda(h,k) = tr(g^-1 h g^-1 k) - lambda tr(g^-1 h) tr(g^-1 k). h = 1 is
  phase652's normalisation; h is kept symbolic in section 0 item 2 and drops
  out of Ric/g. This is reading A of phase642 (horizontal metric at the point
  g is g itself).
* Y = Aff(4)/O(1,3) with base point (0, eta), eta = diag(+1,-1,-1,-1);
  aff(4) as 5 x 5 matrices [[M,b],[0,0]]; m = translations (+) eta-symmetric M;
  adapted basis e_i, S_ij, D_k, I (orthogonal, Gram entries h eta_i,
  8 L eta_i eta_j, 4 L |d|^2, 4 L n w). Check B0 verifies that these Gram
  entries are g_tot evaluated on the orbit fields.
* Nomizu: Lambda(X)Y = (1/2)[X,Y]_m + U(X,Y),
  <U(X,Y),Z> = (1/2)(<[Z,X]_m,Y> + <X,[Z,Y]_m>);
  R(X,Y) = [Lambda(X),Lambda(Y)] - Lambda([X,Y]_m) - ad([X,Y]_h);
  Ric(Y,Z) = tr(X -> R(X,Y)Z); nabla_Z of an invariant tensor is Lambda(Z)
  acting on it.
* Clifford: {Gamma_a,Gamma_b} = 2 eps g_ab, eps = +1 unless stated;
  F_ab = (1/(4 eps)) R_cdab Gamma^c Gamma^d, R_cdab = <R(e_a,e_b)e_d, e_c>
  (covariance [sigma(A),Gamma_c] = Gamma_d A^d_c checked on all 91 generators);
  (T^T)_ab = [T_a,T_b]; E3A(w)_j = - sum_{a<b} {Gamma_jab, w^ab} (the operator
  of phase632, indices raised with g); pairing p(X,Y) = -tr(XY)/128,
  <T,S> = sum_j g^jj p(T_j,S_j).
* Action density used (form of eq 12.4, lines 2994-3000):
  <T, n_E E3A(F_B + (1/2) d_B T + (1/3) T^T)> + (kappa/2)<T,T>.
* **Exactness.** Rationals throughout. The Clifford computations are done in
  the Clifford algebra of the rational Gram form in the NON-normalised adapted
  frame, so no square root occurs anywhere. Separately, real integer
  128 x 128 gamma matrices of signature (8,6) are built (orthonormal frame);
  there the frame normalisations are irrational and F_B is split into square
  classes {1, 2, 3, 6, 10, 15, 30} as in the exploration, every operation
  applied being linear (check E9). Modular arithmetic is used only for ranks
  that are certified exactly: rank 91 mod p is full rank; an upper bound
  91 - rank on a stabiliser is paired with an exact lower bound.

## 2. What is proved, computed, sampled, inferred, recalled

**Proved (symbolic identities in this program).** Item 1 at n = 2; items 2
and 3 for n = 2, 3, 4 (Laurent polynomials in L, w, h; skewness, zero torsion,
first Bianchi and pair symmetry are checked symbolically as well); the n = 2
Killing statement below. E3A(F)_j = -(Ric_jc - R g_jc/2) Gamma^c on all 5565
Kulkarni-Nomizu products of elementary symmetric tensors, which span the
algebraic curvature tensors **[recalled]**, hence for every algebraic
curvature tensor; with item 2 this gives E3A(F_B) = -(15/(2L)) Gamma for every
L at lambda = 1/5.

**Computed (exact, at the stated members).** Items 4, 6 (at 1/5), 7, 8, 9.
Dimension 10 is an exact rational closure. The stabiliser dimension 10 is
squeezed between "the 10 holonomy elements annihilate Riem exactly" and
"91 - rank mod p"; the commutant dimension 1 between the identity and
"196 - rank mod p".

**Sampled.** Item 5, item 6 away from 1/5, item 10; item 1 at n = 4 in the
point. "91 for every lambda != 1/5" is NOT claimed; only the 26 members.

**n = 2 Killing fields [proved, symbolic].** The 9 generators of gl(3) acting
on Q, compensated by a multiple of Q so as to stay on the hypersurface, give
vector fields (dx1, dx2, da, db, dc) listed in the output table
`killingFieldsN2`; the identity generator gives zero, the rest span 8
dimensions. The Lie derivative of g_tot vanishes identically in lambda for 7
of them (the affine ones and the dilation), and for all 9 at lambda = 1/3.
For the two projective generators it is divisible by (1 - 3 lambda) and does
not vanish at lambda = 0.

**Inferred, not computed.**
* **"Killing algebra of dimension 24" at lambda = 1/5, n = 4** is INFERRED
  from nabla Riem = 0 and the 10-dimensional stabiliser through the recalled
  theorem that on a locally symmetric space every skew endomorphism preserving
  the curvature integrates to a local isometry (14 + 10 = 24). It was not
  computed at n = 4.
* so(2,3) for L > 0 and so(1,4) for L < 0: from the Killing-form inertia and
  the recalled list of real forms of the 10-dimensional simple type.
* Irreducibility from the commutant uses complete reducibility **[recalled]**.
* At the sampled lambda != 1/5 the Killing algebra has dimension exactly 20:
  the isotropy of any Killing algebra embeds in the stabiliser of Riem
  (dimension 6) **[recalled]**; aff(4) realises 20.
* Local isometry of the lambda = 1/5 member with an open subset of a symmetric
  space of sl(5) type rests on item 1 and the exploration's hand argument.

## 3. The draft's text (verified by the program, check F1; 1-based lines of the mirror)

* Trace sign, lines 913-914: "... with a freedom to assign either a (0,1) or
  (1,0) signature to the trace component. In this exposition we choose the
  later"; line 917 gives "(4, 6) for i = 1, n = 4" (eq 3.9).
* Lines 1074-1077: "a (3, 6) signature on the space of traceless symmetric two
  tensors which, when combined with the trace portion seen as either a (0, 1)
  or (1, 0) space, can become either a (3, 7) or the (4, 6) metric
  respectively. Here again, we make an anthropic choice and select the latter
  of the two ...".
* Lines 1084-1087: "could lead to (4, 10) or (8, 6) in the discarded former
  cases of (7, 3) or (3, 7), or (5, 9) or (7, 7) in the case of the latter
  (4, 6) or (6, 4). We do not know how to choose between these however as this
  is one of the few places in the model where choices are made that are not
  yet forced."
* Lines 1088-1089: "To begin with, we will assume that the metric on Y is
  split with signature (7, 7) (rather than (9, 5) ...)".
* Distinguished connection, section 6, lines 1764-1767: the connection
  "determines a metric g on T Y given the metric data already present on the
  horizontal and vertical tangent sub-bundles HY and VY. This, in turn,
  determines a Levi-Civita connection ... which, by abuse of notation, we will
  consider as determining a spin connection on the structure bundle".
* Eq 12.4, lines 2994-3000: the bracket is printed as
  (F_B + 1/2 d_B T + 1/3 T ^ T), the fractions stacked over lines 2994/2996;
  the printed cubic coefficient is 1/3.
* Annotation under eq 9.10, lines 2249-2253: the left side is annotated
  "R_mu nu - (s/2) g_mu nu" and the right side "Lambda g_mu nu", jointly
  "T_mu nu" (the mirror prints the first as "Rµν − 2s gµν").

**Structural conclusion (a statement about our computation and the text).**
Writing the draft's freedom in the sign of the trace direction as the family
G_lambda, the trace direction changes sign at lambda = 1/4. The unique
Einstein point lambda = 1/5 lies on the side with fibre signature (7,3) or
(3,7) and total signature (8,6) or (4,10) - the cases the text calls
"discarded". On the side the text adopts (fibre (4,6)/(6,4), total (7,7) or
(5,9)) the family has no Einstein point. In our parametrisation the Frobenius
form as printed in eq 3.8 is lambda = 0, and the same form with the trace sign
reversed at unchanged size is lambda = 1/2 (our reading); both are among the
sampled members and neither is Einstein. The family G_lambda itself is OUR
parametrisation of the freedom the text describes; the text does not single
out a value.

## 4. Not claimed

* That the solution of the displacement equation is healthy, meaningful, or a
  ground state in any dynamical sense. It solves one equation (the
  T-equation) on one ansatz, with the metric of Y fixed; the metric equation
  is not considered.
* Any fluctuation spectrum. The exploration's scalar-mode side note is not a
  consistent truncation and is **not ported**.
* Anything about lambda != 1/5 beyond the sampled members, and nothing about
  the true Euler-Lagrange equation on the non-uniform block ansatz (only the
  draft-form equation E3A(F_A) + kappa T = 0 was analysed there).
* Global statements: the identification with a symmetric space is local (an
  open subset; the metric is incomplete) **[inherited from the exploration,
  not examined]**.
* Any relation to observation.

## 5. Agreement with the exploration, and what differs

**Disagreements with the exploration: none.** Every number of the
exploration's outputs that was ported is reproduced: Ricci blocks, Einstein
points and constants, scalar curvature, 0 / 688 nonzero components of
nabla Riem, span 10 / 16, generated algebras 10 / 91, stabilisers 10 / 6,
inertias (6,4,0) and (4,6,0), commutant 1, square-class component counts
(632, 48, 240, 200, 112, 32, 24), -15/2, 312, 936, -24, 9360, the on-shell
density, the n = 2 Killing pattern.

Differences of method or scope (none changes a result):

* The opposite Clifford sign was **computed** here in the abstract Clifford
  algebra; the exploration printed that case from an argument (T -> i x Gamma).
  With that sign on signature (8,6) the algebra is Cl(6,8), of quaternionic
  type **[recalled]**, with no real 128-dimensional representation, so it
  cannot be done with the real matrices. The literal result is
  n_E(312 x^2 + 15/(2L)) + kappa x = 0; the exploration's printed form
  -312 x^2 - 15/(2L) + kappa x/n_E = 0 is the same up to an overall sign and
  kappa -> -kappa (a normalisation of the operator). The reality condition
  kappa^2 >= 9360 n_E^2/L is identical.
* Exact replacements: the exploration's float64 matrices with integrality
  assertions became checked 64-bit integer matrices plus the rational Clifford
  algebra; its floating-point rank of span{F_B} became the exact rank 10 of
  the curvature operator; its two random curvature tensors became an
  exhaustive spanning set (plus two random ones in the matrix route).
* The symbolic n = 2 coordinate curvature computation is **not ported**; it is
  replaced by the symbolic Nomizu computation, check B0, the phase652
  cross-check and the symbolic Killing computation.
* Sample points, random directions and the generic counterexample are this
  program's own (deterministic generator). The counterexample is
  T = Gamma + three monomials (listed in the output), exact derivative 56,
  three times naive 12; the exploration's own numbers (-8070 against -7833)
  belong to its different random T and are not compared.

## 6. Failures and redefinitions before the final run

1. First run: aborted in check B0 with a division by zero. My sample list
   contained lambda = 1/2, which is the degenerate value w = 0 at n = 2.
   Sample replaced by lambda = 3/5. No result involved.
2. Second run: 25 of 27. Check E5 failed because my search for a generic
   counterexample used random monomials of arbitrary Clifford degree as
   perturbation and direction, for which both sides of the comparison are
   trivially zero; 40 tries found nothing. The search was redefined: low
   degree (1 to 3) monomials, and the direction is chosen on the support of
   the difference of the two one-forms. Then 12 of 12 perturbations differ.
   E9 failed only because it re-evaluates that counterexample.
3. Draft line numbers: my first quote table was off by one on several lines
   (taken from a windowed listing); corrected against a numbered listing
   before the first complete run. The program checks each quote at its line.
4. After the final run one word of `predictions_before_run.txt` was reworded
   ("in any case" for a synonym that contained a letter sequence the
   repository's text hygiene rule excludes). No expectation was changed.
5. From the exploration's record: its pre-run file expected the Einstein locus
   "not derived by hand" and guessed the L < 0 case; both guesses held. No
   exploration prediction failed.

## 7. What an independent verifier should re-derive first

1. The Ricci block formula at n = 4 by a route that does not use the Nomizu
   formulas (coordinates, or the O'Neill pieces of phase652): everything in
   item 3 and item 11 hangs on -1/(4Lw) against -5/(4L).
2. The identification of the draft's "discarded" trace sign with
   lambda < 1/4 (section 3): it is a reading of lines 913-914 and 1074-1085.
3. E3A(F_B) = -(15/(2L)) Gamma and E3A(T^T) = 312 x^2 Gamma, and the sign of
   the product alpha/beta, since the sign decides the reality statement.
4. The opposite-sign computation (item 8): it exists only in this phase.
