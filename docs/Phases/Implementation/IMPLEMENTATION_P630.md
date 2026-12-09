# Phase630 implementation: draft unitary form-degree decomposition audit

Study root: `studies/phase630_draft_unitary_form_degree_decomposition_audit_001`.
Recorded terminal:
`draft-eq-3.26-3.27-confirmed-all-degrees-real-spin-equivariant-identification-with-exterior-algebra-exists`.
Exit 0 means the audit completed; a mismatch with the draft is a result carried in
the terminal and the checks, not a failure of the phase. Exact arithmetic only.
The audit was written by a delegated agent on 2026-12-09 and rerun by the main
session; the code has not had an independent line-by-line review.

## Purpose

Checks the draft's equations 3.18 and 3.26-3.27 on an explicit real 128x128
representation of Cl(7,7), which the draft's own footnote asks to have checked.

## Recorded result (257 checks, all pass)

- The 16384 blades are linearly independent: Cl(7,7) is the real 128x128 matrix
  algebra.
- Exactly two spin-invariant forms exist up to scale. The symmetric one has
  signature (64,64) and its skew blades (degrees 1,2 mod 4) span so(64,64),
  dimension 8128. Equation 3.26 is correct at every degree.
- Equation 3.27 is correct at every degree, total 16384, under the adjoint the
  draft states. Under reversal alone it would fail at every odd degree; that
  reading is recorded and not adopted.
- u(64,64) is not contained in the real Clifford algebra; it exists only in the
  complexified algebra.
- A real-linear bijection from the exterior algebra onto u(64,64) exists and is
  equivariant for the spin group, in split and definite signature alike. It is
  NOT equivariant for the full unitary group: the unitary adjoint action does not
  preserve form degree (exact witness recorded).
- Ten small-signature and definite-signature controls match the standard
  classification.

## Limits

The published objection concerns the full gauge group. This audit settles only
the spin-group statement; whether the draft's contraction operator preserves the
real form is left to Phase632.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal, the
check counts and the exact set of non-passing checks.
`promotedPhysicalMassClaimCount = 0`.
