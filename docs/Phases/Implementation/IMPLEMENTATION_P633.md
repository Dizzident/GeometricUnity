# Phase633 implementation: draft Standard Model group intersection audit

Study root: `studies/phase633_draft_standard_model_group_intersection_audit_001`.
Recorded terminal:
`draft-intersection-claim-reproduced-as-textbook-fact-conditional-on-chosen-compatible-complex-structure-and-determinant-condition`.
Exit 0 means the audit completed; a mismatch with the draft is a result carried in
the terminal and the checks, not a failure of the phase. Exact arithmetic only.
The audit was written by a delegated agent on 2026-12-09 and rerun by the main
session; the code has not had an independent line-by-line review.

## Purpose

Checks the draft's section 4.2 statement that the internal symmetry algebra
arises by intersecting the maximal compact subalgebra of so(6,4) with the unitary
algebra of a complex structure on the normal fibre.

## Recorded result (26 checks, all pass)

- For a complex structure compatible with the compact reduction, the intersection
  is u(3)+u(2), dimension 13, with two abelian factors. Imposing the determinant
  condition leaves one, whose charges on the 16 are n = (1,-4,2,-3,6,0) up to
  overall sign. The draft's eq 4.8 is this generator.
- NEGATIVE on derivation: the complex structure (a 20-dimensional space of
  choices), its compatibility with the compact reduction, and the determinant
  condition are all chosen, not supplied by the construction. Incompatible sampled
  choices give intersections of dimension 6 or 3 with no such algebra.
- The same code path on the compact real form gives identical matrices and
  charges: the statement is the standard one in a different real form.
- No complex structure invariant under the tangent-frame action exists on the
  symmetric-tensor fibre with the (6,4) form.
- Group level: the image is the quotient by the common kernel of order six.

## Limits

Incompatible complex structures are sampled, not classified. Full group
identification beyond tori and centres rests on recalled structure facts.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal, the
check counts and the exact set of non-passing checks.
`promotedPhysicalMassClaimCount = 0`.
