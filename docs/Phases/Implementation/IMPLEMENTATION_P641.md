# Phase641 implementation: compact-reduced five-form vacuum completion

Study root: `studies/phase641_compact_reduced_five_form_vacuum_completion_001`.
Recorded terminal:
`construction-complete-stable-five-form-vacuum-with-standard-model-stabiliser-exists-as-global-minimum-on-an-open-coupling-region-not-forced-electroweak-breaking-not-supplied`.
This is a COMPLETION study: our construction in the spirit of the draft, not the
author's theory and not a test of the printed equations. Exit 0 means the study
completed; "this completion fails" is a result. Exact arithmetic only.
Predictions were written before the run (`predictions_before_run.txt`). Written
by a delegated agent on 2026-12-09 and rerun by the main session; no independent
line-by-line review.

## Purpose

Assuming the compact reduction of Phase640, asks whether a five-form order
parameter has a stable vacuum whose stabiliser is exactly the internal symmetry
algebra with the correct abelian generator.

## Recorded result (19 checks, all pass; twelve predictions held)

- Correction to the brief, made by the agent: the compact algebra has dimension
  21 (not 45); the orbit has dimension 9 and there are 243 non-orbit directions.
- The five-form space splits into six real irreducible pieces. The candidate
  vector lies in one 60-dimensional piece; its stabiliser has dimension 12 and
  equals the independently defined algebra. It is automatically critical.
- Invariants by exact character counting (validated on three known cases):
  8 quadratic, 0 cubic, 253 quartic; the 7 on the relevant piece are enumerated.
- An explicit rational potential has Hessian inertia (243,0,9) with kernel
  exactly the orbit, and on an open coupling region the orbit is the unique
  global minimum (last step a hand argument). NOT FORCED: reversing one coupling
  sign makes it a saddle, and a mirror vacuum with the other weak factor
  unbroken is disfavoured only by a choice of quadratic coefficient.
- At the vacuum the induced fermion bilinear has rank 1 (the neutral singlet
  only); nine generators are broken; electroweak breaking is not achieved.

## Limits

Fifteen competing strata examined, not a classification. Mixed quartic
invariants are counted but not enumerated, so stability with them switched on is
unresolved. The compact reduction is an assumption here.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
