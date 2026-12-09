# Phase642 implementation: internal group frame independence audit

Study root: `studies/phase642_internal_group_frame_independence_audit_001`.
Recorded terminal:
`audit-complete-draft-gauge-group-is-formally-frame-independent-but-its-distinguished-connection-is-soldered-and-our-completion-uses-only-the-tangent-normal-split`.
This is an AUDIT of the draft plus a check of our completion; constructions are ours, in the spirit of the draft, and are not
the author's theory. Exit 0 means the study completed; a negative verdict is a
result. Exact arithmetic only. Predictions were written before the run
(`predictions_before_run.txt`). Written by a delegated agent on 2026-12-09 and
rerun by the main session; no independent line-by-line review.

## Purpose

Decides whether the internal algebra so(6,4) acts independently of the tangent
frame, which Phase640's cure needs for Lorentz invariance.

## Recorded result (20 checks, all pass; twelve predictions held)

- Exact dichotomy. The stabiliser of the identification of the normal fibre
  with symmetric tensors of the tangent space, inside so(1,3)+so(6,4), is the
  diagonal so(1,3) only; the centraliser of the induced so(1,3) in so(6,4) is
  zero. If that identification enters the action, no internal symmetry remains
  and the 12-dimensional internal symmetry algebra has no room. If it does not,
  the internal algebra is Lorentz-inert.
- Keeping only the trace line is Lorentz-safe but cuts the internal symmetry
  algebra to dimension 9, losing the weak factor.
- Source reading (quoted with line numbers in STUDY.md): the draft's gauge group
  and varied fields are frame-independent, but its distinguished background
  connection is built from the metric geometry and carries the identification,
  and the text states that the theory has no internal symmetry. The draft does
  not reconcile these.
- None of our completion's structures uses the identification (stabilisers 51,
  27 with all six Lorentz generators, 24); it is Lorentz-invariant provided the
  normal bundle is treated as an abstract (6,4) bundle.

## Limits

Lie-algebra level. Which reading of the horizontal metric the author intends,
and whether the background's identification is physically active, cannot be
settled from the text. The verdict on the draft's section 4.2 is an inference.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
