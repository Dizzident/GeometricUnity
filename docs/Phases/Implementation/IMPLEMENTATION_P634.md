# Phase634 implementation: fourteen-dimensional anomaly polynomial audit

Study root: `studies/phase634_fourteen_dimensional_anomaly_polynomial_audit_001`.
Recorded terminal:
`anomaly-polynomial-audit-completed-non-chiral-reading-vanishes-chiral-readings-non-zero-not-factorizable-split-signature-formal-only`.
Exit 0 means the audit completed; a mismatch with the draft is a result carried in
the terminal and the checks, not a failure of the phase. Exact arithmetic only.
The audit was written by a delegated agent on 2026-12-09 and rerun by the main
session; the code has not had an independent line-by-line review.

## Purpose

Computes the degree-8 characteristic-class polynomial for the draft's spinor
and vector-spinor fields under each reading of their chirality, completing the
part Phase631 left uncomputed.

## Recorded result (23 checks, all pass; 16 known-answer controls)

- Controls through the same code path: genus tables, projective-space index
  checks including the vector-spinor path, the two- and four-dimensional abelian
  coefficients, the ten-dimensional 496 count and three-coefficient cancellation,
  and the six-dimensional 273 condition.
- Non-chiral reading (the draft's stated one): the polynomial vanishes
  identically.
- Either chiral reading: non-zero and not factorizable, and the three available
  field types are linearly independent, so no multiplicities cancel the
  gravitational part.
- In signature (7,7) there is no established anomaly notion; these are formal
  characteristic-class obstructions there.

## Limits

Recalled index formulas, each validated by controls. Whether any quantisation
realises these polynomials, and the four-dimensional statement after pull-back,
are unresolved.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal, the
check counts and the exact set of non-passing checks.
`promotedPhysicalMassClaimCount = 0`.
