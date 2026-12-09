# Phase637 implementation: frame-dependent first-order action completion

Study root: `studies/phase637_frame_dependent_first_order_action_completion_001`.
Recorded terminal:
`completion-study-complete-spin-invariant-frame-completion-gives-gravity-only-no-internal-dynamics`.
This is a COMPLETION study: our construction in the spirit of the draft, not the
author's theory and not a test of the printed equations. Exit 0 means the study
completed; "this completion fails" is a result. Exact arithmetic only.
Predictions were written before the run (`predictions_before_run.txt`). Written
by a delegated agent on 2026-12-09 and rerun by the main session; no independent
line-by-line review.

## Purpose

Tests the repair "let a dynamical frame do the curvature contraction, in an
action linear in curvature, on four-dimensional spacetime", which evades the
Phase596 obstruction by construction.

## Recorded result (25 checks, all pass; full Cl(7,7), not an analogue)

- Control: the Cl(1,3) Einstein-Cartan action gives an algebraic, uniquely
  solvable connection equation, reduces exactly to twice the Phase636 linearized
  gravity form, has on-shell residue (2,0), and passes the Helmholtz conditions.
- A degree-1 frame is stable only under the spin algebra or a subalgebra. With
  spin(7,7) invariance the only member is the unit-insertion term, which forces
  zero torsion and imposes nothing on the metric: no dynamics.
- With invariance reduced to spin(1,3)+spin(6,4) the tangent-volume member gives
  exactly gravity, residue (2,0), and reduces to the vacuum Einstein equation.
- Not predicted: with a frame of degree 1 plus degree 11 there is a second
  spin(7,7)-invariant member (volume-element insertion) that also gives gravity
  only, at a background tying the two frame parts together.
- In no member does any connection component acquire a derivative term. The
  internal components drop out or act as multipliers: no internal gauge dynamics.
- For the simplest curvature-squared term the invariant form on the internal
  algebra is unique, so compact and non-compact parts always get opposite signs.

## Limits

Quadratic order at chosen backgrounds. The residue criterion is applied to a
first-order pencil with multipliers without an independent constraint analysis.
Einstein reduction verified as polynomial identities at integer points. A frame
built from the draft's own conjugating field was not analysed.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
