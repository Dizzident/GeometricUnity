# Phase680 implementation: anticommutator base-momentum sector audit

Study root: `studies/phase680_anticommutator_base_momentum_sector_audit_001`.
Recorded terminal:
`anticommutator-base-momentum-sector-audit-complete-no-finite-singular-point-no-definite-sector-index-mixed-everywhere`.
OUR analysis. No statement about nature, no comparison with observation.
Written directly as a recorded study by a delegated agent on 2026-12-14, with
predictions fixed beforehand and two earlier results reproduced as controls;
rerun by the main session. No second derivation and no independent
verification.

## Purpose

Phase679 left one computation that earlier results did not already decide:
fluctuations carrying base momentum about TRUE critical points of the action
for the anticommutator-type family, where two sampled proportions put the
propagating content on opposite sides of the cone.

## Recorded result (18 checks, all pass; no floating-point statement)

- Controls: at zero displacement with the commutator-type operator the
  reduction reproduces the exponent counts and inertias of Phase672; on the
  invariant configurations the second variation equals Phase679's tables
  entry by entry and gives its 120 exponents with the same indices.
- Five certified critical points are used: the perturbative branch at two
  values of the constant and one non-perturbative point for the plain
  anticommutator type, and one point each for the proportions 2 and 1/2.
- Closed sectors: the four sectors of the little-group scalar space remain
  closed at a true critical point, for every proportion. The Clifford-parity
  grading of the algebraic part is lost.
- The same on both sides of the cone and for all three proportions: 2136
  exponents, an algebraic part of 1768, index one, the same unitary shifts as
  Phase672. The compressions that could produce a finite singular point
  vanish exactly: NO finite singular point. The base momentum drops out.
- Signs (certified at the true points, 80 inertias): the mass form is
  indefinite in every sector on both sides at every critical point; the
  index is mixed in all forty sector-backgrounds. NO sector passes the
  pre-fixed criteria. At the perturbative points of the proportions 0 and
  1/2 the inertias equal those of the zero-displacement control and the
  dynamical index is exactly neutral; at the proportion 2 and at the
  non-perturbative point it is not neutral.

## Reading

The one computation that could have differed does not: no finite singular
point, no definite sector, for any proportion examined. What is new is
structural only (closure without the parity grading; quantities independent
of the proportion; neutral versus non-neutral index).

## Not done

The exponents themselves; sectors with little-group spin; unitary sectors;
the connection problem; the other Clifford sign convention.

## Disclosed by the study

One sign error in building the member for one side was found and fixed; the
erroneous run gave the same inertias, which is unexplained and is listed
first among the points for a verifier. Expected values for one check were
written after a diagnostic run.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Independent verification addendum (2026-12-14)

A separate agent re-derived the study with its own code from the written
definitions, without reading this study's source (scripts under
`independent_verification/`; it reused the geometry and reduction scripts
recorded with earlier, separately re-derived studies and inherited one
coefficient from them). All five headline claims reproduce exactly. Its
findings take precedence over the reading above where they differ:

- THE INERTIA TABLE CARRIES NO INFORMATION ABOUT THE CRITICAL POINTS. At
  every point examined the inertia of the mass form equals that of the
  pairing alone, and the "neutral versus non-neutral index" is a property of
  the pairing and the leading symbol. This is forced: the constant at those
  points exceeds the spectral radius of the remaining part, so no eigenvalue
  can cross zero on the path from the pure pairing. The equality with the
  zero-displacement control is therefore automatic.
- CORRECTED VERDICT. An indefinite mass form alone decides nothing; the
  study's joint argument (a definite reduced form is necessary for three of
  the criteria together) is sound and was re-derived. The correct statement
  is: no sector satisfies those three criteria jointly at the unitary point;
  at the perturbative points this follows from the pairing and the leading
  symbol alone, for any background while the constant exceeds the stated
  spectral radius; it is not a property of the critical points.
- EXPONENTS (floating point, a labelled cross-check; this study did not
  compute them): for the proportions 0 and 1/2 no exponent is oscillatory,
  all are real; for the proportion 2 all are imaginary with both flux signs.
  Semisimplicity undecided.
- THE UNEXPLAINED SIGN OBSERVATION IS EXPLAINED AND HARMLESS. The members
  with proportions r and minus r are exactly equivalent through an explicit
  rescaling of the two odd charge components that preserves the pairing; the
  critical points and their action densities correspond. The family depends
  on the proportion only through one minus its square. The erroneous run
  used the wrong member at an unrelated background, which is not an
  equivalent operator; its inertias coincided only because inertias are
  pairing-only at those points.
- The gradient was cross-checked: an independent solve reproduces Phase679's
  certified action density to twelve digits.

Not checked by the verifier: the non-perturbative point and one of the two
perturbative points; all basis directions of the stable subspace; an interval
bridge from its rational centre to the true critical point; exact exponents.
