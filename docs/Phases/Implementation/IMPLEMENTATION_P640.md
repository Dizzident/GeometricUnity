# Phase640 implementation: coset-dressed positive form completion

Study root: `studies/phase640_coset_dressed_positive_form_completion_001`.
Recorded terminal:
`construction-complete-coset-dressing-removes-wrong-sign-modes-for-frame-independent-internal-group-but-breaks-lorentz-boosts-if-tied-to-the-frame-and-needs-a-reference-element-absent-from-the-draft`.
This is a COMPLETION study: our construction in the spirit of the draft, not the
author's theory and not a test of the printed equations. Exit 0 means the study
completed; "this completion fails" is a result. Exact arithmetic only.
Predictions were written before the run (`predictions_before_run.txt`). Written
by a delegated agent on 2026-12-09 and rerun by the main session; no independent
line-by-line review.

## Purpose

Tests the repair "replace the fixed indefinite invariant form of the non-compact
internal group by a positive-definite form depending on a field valued in the
coset by the maximal compact subgroup".

## Recorded result (150 checks, all pass; twelve hand-derivable predictions held)

- Controls through the same residue code: scalar, wrong-sign scalar, massless
  and massive abelian vectors, and the undressed internal algebra, which
  reproduces the Phase636 wrong-sign count (42,48).
- Dressed internal gauge sector in signature (1,3): null cone (42,0), massive
  shell (72,0), no other shells. 114 modes, none wrong-sign: 21 massless compact
  vectors and 24 massive non-compact ones that absorb the 24 coset scalars.
- Fermion time density on a chiral family goes from (16,16) undressed to (32,0)
  dressed. Invariance under all 45 internal generators holds when the dressing
  field transforms; only 21 when it is frozen.
- FRAME DEPENDENCE: if the internal group is independent of the tangent frame,
  the dressing field is 24 Lorentz scalars and nothing breaks. If the internal
  fibre is literally the symmetric square of the tangent space, no coset point
  is Lorentz invariant and all three boosts are broken.
- The draft's conjugating field transforms in the required pattern, but the
  construction needs a reference element that is absent from the draft; the
  positive form is in effect a new 24-component field.

## Limits

Quadratic level. Transformation laws and positivity sampled at exact group
elements, not proved globally. The massive-shell extension of the residue
criterion is defined in this study and validated on two controls. The
curvature-squared term is added by hand. At least five free couplings.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Independent verification (2026-12-09)

A separate verifier (own exact Python implementation, own basis, no study
source read; scripts in `independent_verification/`) CONFIRMED all three
claims with identical numbers, with known-answer controls on four smaller
algebras, and found no hidden sign choice: one convention makes both the gauge
term and the dressing-field term healthy.

New defect found, not disclosed in the study: the fermion kinetic term as
written is not Hermitian once the dressing field varies; it needs
symmetrising. This enters at cubic order and does not affect the quadratic
result. Positivity is a choice of five independent coupling signs, as the
study states.
