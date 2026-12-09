# Phase645 implementation: reduced-symmetry fermion content and family count completion

Study root: `studies/phase645_reduced_symmetry_fermion_content_family_count_completion_001`.
Recorded terminal:
`construction-complete-three-left-handed-families-forced-by-zero-form-plus-one-form-content-independent-of-dimension-partners-lifted-only-with-hand-picked-conjugate-sectors-no-forced-family-texture-no-physical-claim`.
This is a COMPLETION study: our construction in the spirit of the draft, not the
author's theory. Exit 0 means the study completed; a negative verdict is a
result. Exact arithmetic only. Predictions were written before the run
(`predictions_before_run.txt`). Written by a delegated agent on 2026-12-09 and
rerun by the main session; no independent line-by-line review.

## Purpose

Asks whether the family multiplicity is forced by the draft's fermion fields
once the symmetry is reduced as our completion requires, what accompanies the
families, and whether the accompanying sectors can be lifted.

## Recorded result (33 checks, all pass; eleven hand-derived predictions held)

- THEOREM (proved and computed): a spinor plus an opposite-chirality
  spinor-valued one-form, reduced to four dimensions, has in one chiral half
  exactly three left-handed spin-1/2 copies of the basic internal spinor: one
  from the zero-form, one from the tangent trace, one from the normal trace.
  All three carry identical signed charges.
- NOT DISTINCTIVE: the same code gives three for internal dimension 2, 6, 10 and
  14. The count comes from the form degrees 0 and 1, not from the dimension or
  the group. A k-form spinor contributes min(k,4)+1.
- Accompanying sectors in the same half: a spin-3/2 conjugate multiplet and one
  irreducible 144-type block with 110 chiral states.
- That half alone cannot lift them. Of 32 additions from the other half exactly
  one leaves three families and nothing else; no principle selects it.
- REFUTED expectation of the main session: electroweak-preserving bilinears do
  link the families to the family-like part of the exotic block. Only the
  multiplicity three is protected.
- No texture is forced in family space: all nine entries of each matrix exist.
  A synthetic control confirms the test detects a texture when one is present.

## Limits

Kinetic health of the two trace-type families and of the spin-3/2 sectors is
unresolved. That the vacuum induces generic invariant terms is inferred.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
