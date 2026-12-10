# Phase649 implementation: derived exotic mixing protection audit

Study root: `studies/phase649_derived_exotic_mixing_protection_audit_001`.
Recorded terminal:
`derived-exotic-mixing-protection-audit-completed`.
An audit of OUR completed construction (in the spirit of the draft, not the
author's theory). No measured value appears anywhere. Exact arithmetic only.
Predictions were written before the run (`predictions_before_run.txt`). Written
by a delegated agent on 2026-12-09 and rerun by the main session; no independent
line-by-line review.

## Purpose

Replaces the illustrative family-exotic mixing of Phase647 by the mixing
actually allowed by the symmetries of the completed construction, recomputes the
relation counts, and searches for a protecting symmetry that arises from the
construction.

## Recorded result (24 checks, all pass; 9 of 13 predictions held, 3 refuted
or refuted in part, 1 not tested)

- Derived mixing: none under the full internal algebra; two terms at the level
  of its compact part (one parity-even and member-independent, one parity-odd
  distinguishing weak doublets from singlets); member-dependent terms at first
  order in the five-form vacuum without any dressing.
- Relation counts with derived mixing: the two-complex-matrix scenario loses
  every relation already at the compact level through the parity-odd term; the
  real scenario keeps one relation at that level and none at first order in the
  vacuum. Only the unmixed and the parity-even member-independent levels leave
  the Phase647 relations intact.
- Symmetry search: the centre and fermion parity forbid nothing; none of 32
  form-degree or tangent/normal gradings works; parity protects only the
  compact level and is broken by the vacuum; the central elements forbid needed
  pairings. An imposed exotic-number symmetry satisfies all requirements but is
  ad hoc. A fermionic shift symmetry on the one-form spinor is not a
  protection: it removes the two trace families, leaving one family.
- NO natural protecting symmetry and no forced texture.

## Limits

Leading order in the ratio of scales. Rank runs use five rational points with
the maximum attained at three or more; one surviving relation is seen at three
of five. Symmetry charge assignments are hand-stated. One check was rewritten
after an initial expectation failed; disclosed in STUDY.md. Whether the exotic
number can be derived is unresolved.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
