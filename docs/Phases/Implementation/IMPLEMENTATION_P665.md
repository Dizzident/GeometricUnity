# Phase665 implementation: total space Einstein point and literal vacuum audit

Study root: `studies/phase665_total_space_einstein_point_and_literal_vacuum_audit_001`.
Recorded terminal:
`total-space-einstein-point-and-literal-vacuum-audit-complete-exploration-reproduced-unique-einstein-point-in-the-signature-sector-the-draft-sets-aside-displacement-equation-solved-on-the-ansatz-reality-convention-dependent`.
OUR analysis of the draft-literal background. No statement about nature, no
comparison with observation. History: on 2026-12-10 an independent reviewing
agent, asked to audit the program's framing, proposed this computation; a
second agent explored it in Python outside the repo and confirmed the
reviewer's five claims; a third agent re-implemented it exactly in C# here and
reports no disagreement. Rerun by the main session. No further independent
verification.

## Why this study exists

The reviewer's main finding about the program: Phases 654 to 656 did NOT
analyse the draft's geometry. They used "Levi-Civita on the tangent part plus
induced on the fibre" as background connection, dropped fibre legs and
restricted to the base (Phase654 choices C3 and C4). On a flat base that
removes the soldering entirely. The draft's distinguished connection is the
Levi-Civita connection of the metric on the total space, which Phase642 had
already computed to have a non-zero tangent-normal block. The labels "the
draft's own branch" and "soldered branch closed" used in earlier records are
therefore not supported, and are withdrawn here. The computations of those
phases stand as statements about the background they used.

## Recorded result (27 checks, all pass)

- The tautological total-space metric over a flat base is, for every fibre
  parameter, the induced metric on an affine-homogeneous hypersurface in a
  space of quadratic forms in one dimension more (proved at n = 2, exact at
  sample points at n = 4).
- Ricci blocks (proved symbolically, n = 2, 3, 4): for n = 4, Ricci/g is
  1/(4L(4 lambda - 1)) on the horizontal block and the fibre trace direction
  and -5/(4L) on the nine traceless fibre directions. The space is Einstein
  if and only if lambda = 1/5 (lambda = 1/(n+1) in general). The scalar
  curvature reproduces the Phase652 formula. Phase652's reading "nothing is
  distinctive" is WITHDRAWN: it had the formula and missed the point.
- At lambda = 1/5: the curvature is parallel, the holonomy algebra has
  dimension 10 and acts irreducibly, and the four tangent-normal connection
  matrices generate a 10-dimensional algebra. At 26 other sampled members
  the curvature is not parallel and the generated algebra is the full
  91-dimensional one. An isometry algebra of dimension 24 at the Einstein
  point is INFERRED from a recalled theorem, not computed at n = 4 (the
  eight fields are exhibited at n = 2).
- Signature: the Einstein point has fibre signature (7,3) and total (8,6).
  For lambda > 1/4, the (6,4) fibre the draft adopts, there is NO Einstein
  point for any scale or sign. The draft's text (quoted with line numbers in
  STUDY.md) lists the (7,3) sector among the cases it sets aside and calls
  its adopted signature a choice not yet forced.
- Literal vacuum at the Einstein point: with displacement x times the
  tautological one-form and the anticommutator-type degree-three contraction,
  the displacement equation collapses to n_E (312 x^2 - 15/(2L)) + kappa x = 0.
  On this ansatz the true gradient of the cubic term equals the draft's
  printed equation, although it does not at a generic displacement. Away
  from the Einstein point the ansatz does not close (sampled).
- REALITY IS CONVENTION-DEPENDENT: with one Clifford sign there are two real
  roots for every kappa when L > 0; with the other, real roots need kappa
  squared at least 9360 n_E^2 / L, and that algebra has no real
  128-dimensional representation (recalled).

## Not claimed

That the solution is healthy or a vacuum in any dynamical sense beyond
solving the displacement equation on the ansatz. What propagates on it is
not known. No metric equation is imposed.

## Other reviewer claims, recorded as UNVERIFIED

(1) Phase655 choice C12 may carry twice the cubic coefficient that the
draft's comparison at eq. 12.4 prints; if so its shell values and generic
health statements on displaced backgrounds need rerunning, while its
vanishing-potential lemma survives. (2) Variational members of the
gauge-perpendicular operator family are non-elliptic and elliptic members
non-variational. (3) The commutant of the diagonal Lorentz algebra on the
128 has dimension 32 with no factor of rank above one, so no colour-type
exact symmetry exists on a Lorentz-invariant finite-component vacuum of the
literal geometry. (4) The draft's fermion table fits a single odd extension
in which the zero-form spinor is a compensator. None of these is checked
here.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Check against the original document (main session, 2026-12-11)

The signature passage was read on page 22 of the original PDF (hash as
recorded in the reference file). It reads as the study quotes it: the trace
component may be given either sign; the draft selects one, giving a (4,6)
fibre, and lists the total signatures (4,10) or (8,6) for the cases it sets
aside and (5,9) or (7,7) for the cases it keeps, saying it does not know how
to choose among these and that this is one of the few places where choices
are not yet forced. It then assumes (7,7) as more balanced.

Two further points from the same page, relevant to Phases 665 to 670:

- The draft gives two reasons for its trace-sign choice: compatibility with
  the known forces, and keeping room for complex techniques. Neither is a
  derivation. Our result that the only Einstein point of the tautological
  metric lies in the sector set aside is therefore in tension with a choice
  the draft itself calls anthropic, not with a derived statement.
- Immediately before, the draft states that most metrics on the total space
  are never in play: the relevant metrics are only those determined from the
  base, so that the question of which fluctuations of the total-space metric
  are possible "doesn't arise". This supports treating the total-space metric
  as fixed by the section, as Phases 665 to 670 do, and it is consistent with
  the absence of a metric equation noted in the review.

The Clifford sign convention on which the health statements of Phases 666,
667 and 670 depend is NOT settled by the text: the draft states the real
matrix type only for its adopted (7,7) signature, where the two conventions
coincide, and it treats the mirror of the base signature as not meaningfully
distinguished.
