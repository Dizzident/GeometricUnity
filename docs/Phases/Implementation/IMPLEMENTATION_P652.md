# Phase652 implementation: soldered branch induced gravity ratio audit

Study root: `studies/phase652_soldered_branch_induced_gravity_ratio_audit_001`.
Recorded terminal:
`soldered-branch-induced-gravity-audit-completed-scalar-curvature-restriction-has-no-quadratic-terms`.
An exploration under explicitly listed choices; not the author's theory and no
statement about nature. No measured value appears anywhere. Exact arithmetic
only. Predictions were written before the run (`predictions_before_run.txt`).
Written by a delegated agent on 2026-12-09 and rerun by the main session.

## Purpose

Develops the most rigid piece of the draft's own soldered branch (the
fourteen-dimensional space as the bundle of metrics, no independent internal
symmetry): which dimensionless numbers the geometry fixes.

## Recorded result (22 checks, all pass; 10 of 10 predictions held)

- Fibre metric family with parameter lambda: signature (7,3) below 1/4,
  degenerate at 1/4, (6,4) above. The literal Frobenius form gives (7,3); the
  draft fixes only the trace sign and gives no value of lambda.
- Fibre scalar curvature is -9 for every lambda.
- NEGATIVE: the fourteen-dimensional scalar curvature restricted to a section
  is exactly the four-dimensional scalar curvature plus a constant. The
  horizontal-distribution curvature vanishes on the metric's own section, so
  there are no curvature-squared terms, no coefficient ratios and no extra
  excitations. The constant depends on the unfixed lambda and on a length the
  draft does not supply.
- Other fourteen-dimensional invariants give curvature-squared terms whose
  ratios are those of the plain four-dimensional invariants.
- Seven choices are unfixed by the draft. Nothing is distinctive: all results
  hold for any construction on the bundle of metrics with its natural metric.

## Verification

The main session confirmed the signature table with separate exact code, and
the fibre scalar curvatures against the known general formula. The central
no-quadratic-terms claim was not independently re-derived.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
