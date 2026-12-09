# Phase639 implementation: complex structure order-parameter completion search

Study root: `studies/phase639_complex_structure_order_parameter_completion_search_001`.
Recorded terminal:
`completion-search-complete-no-canonical-complex-structure-order-parameters-exist-in-draft-form-degrees-but-adjoint-potential-has-no-minimum-and-is-unbounded-below`.
This is a COMPLETION study: our construction in the spirit of the draft, not the
author's theory and not a test of the printed equations. Exit 0 means the study
completed; "this completion fails" is a result. Exact arithmetic only.
Predictions were written before the run (`predictions_before_run.txt`). Written
by a delegated agent on 2026-12-09 and rerun by the main session; no independent
line-by-line review.

## Purpose

Asks whether the three chosen inputs found by Phase633 can be supplied by
canonical geometry or by an order parameter among fields the draft already has.

## Recorded result (25 checks, all pass; twelve predictions held)

- No canonical complex structure: none invariant under the Lorentz algebra, an
  observer's rotations, a null stabiliser or the Hodge star; an observer plus a
  spatial axis leaves 32 candidates. The trace direction yields a boost whose
  centraliser cannot contain the internal symmetry algebra.
- A single five-form on the normal fibre (real part of the complex volume form)
  has stabiliser exactly su(3,2), and within the compact subalgebra exactly the
  internal symmetry algebra with the correct abelian generator. It supplies the
  complex structure and the determinant condition together, and five-forms occur
  among the draft's bosonic form degrees. A four-form (also present) is what
  would reduce to the compact subalgebra.
- NEGATIVE: for an adjoint order parameter with the general quartic potential
  there is no local minimum in any coupling region and the potential is
  unbounded below. The complex-structure orbit is a saddle. The compact control
  reproduces the standard stable vacua through the same code.
- Compatibility with the compact reduction is not automatic.

## Limits

No potential analysed for the five-form, four-form or coupled systems. The first
run had failed checks caused by a helper bug, fixed without changing any
prediction or check; disclosed in STUDY.md.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
