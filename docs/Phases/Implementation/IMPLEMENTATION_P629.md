# Phase629 implementation: draft generation and charge table branching audit

Study root: `studies/phase629_draft_generation_charge_table_branching_audit_001`.
Recorded terminal:
`draft-charge-tables-reproduced-by-exact-branching-under-sum-reading-imposter-labelling-not-a-single-family-chirality-vector-like-only-in-full-dirac-content`.
Exit 0 means the audit completed; a mismatch with the draft is a result carried in
the terminal and the checks, not a failure of the phase. Exact arithmetic only.
The audit was written by a delegated agent on 2026-12-09 and rerun by the main
session; the code has not had an independent line-by-line review.

## Purpose

Tests the draft's section 11 particle-content tables by exact branching of the
internal 16, its conjugate, the vector 10 and the product 10 x 16, with signed
hypercharge (n = 6Y, Y = (B-L)/2 + T3_R) and the 4D Lorentz type of each piece.

## Recorded result (46 checks, 42 pass; the four non-passes are comparison results)

- All three draft tables are reproduced: the 16, its conjugate, and all 23 rows of
  the 144 on colour, weak isospin, signed n, multiplicity and electric charge.
- The 23/23 match holds under the reading that sums the printed multiplicities of
  the two starred rows (total dimension 144). The three other readings of those
  rows mismatch on one or two rows and are recorded as non-passing checks.
- The match requires the spin-3/2 field to sit in the half-spinor opposite to the
  spinor field, which is the pairing the draft states; the other pairing conjugates
  every spin-3/2 piece.
- The spinor field and the gamma-trace of the spin-3/2 field each give exactly one
  family with a right-handed neutrino.
- The lines labelled as the third family in the third table do not form one family:
  they have internal dimension 28, not 16. Recorded as a non-passing check.
- With full spinors the content is exactly vector-like; one chiral half is chiral
  and satisfies the one-family sum rules. No decoupling mechanism is examined.

## Limits

Representation theory only. No dynamics, no operator, no mass term. Nothing here
is evidence about nature; it checks the draft's algebra against itself.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal, the
check counts and the exact set of non-passing checks.
`promotedPhysicalMassClaimCount = 0`.
