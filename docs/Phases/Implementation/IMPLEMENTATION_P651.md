# Phase651 implementation: dressed gauge coupling normalisation audit

Study root: `studies/phase651_dressed_gauge_coupling_normalisation_audit_001`.
Recorded terminal:
`dressed-gauge-coupling-normalisation-audit-completed-block-couplings-independent`.
An audit of OUR completed construction (in the spirit of the draft, not the
author's theory). No measured value appears anywhere. Exact arithmetic only.
Predictions were written before the run (`predictions_before_run.txt`). Written
by a delegated agent on 2026-12-09 and rerun by the main session.

## Purpose

Counts the independent gauge-kinetic invariants of the coset-dressed
construction and the coupling relations they leave at the symmetric point.

## Recorded result (16 checks, all pass)

- There are FOUR independent two-derivative gauge-kinetic invariants (the
  so(6) block, the two su(2) blocks, the 24 non-compact directions), so the
  three unbroken-factor couplings are independent. The single form used in
  Phase640 is one member, chosen and not forced.
- Relations among the three couplings at the symmetric point, tree level: none
  in general; one if an optional exchange element is imposed; two (equal
  couplings and the textbook mixing-parameter value for this embedding) only
  for the single form.
- The embedding indices and the hypercharge normalisation are the standard
  group-theory values; nothing from the draft or the dressing enters them.
- No abelian kinetic mixing at tree level. The gravity-to-gauge ratio is free
  (recalled from Phase644). At least six undetermined scales would enter any
  scale evolution, against at most two relations.

## Verification

The count of four was confirmed by the main session with separate exact code
(Python, no shared source), including four known-answer cases. The step from
invariant forms to allowed terms, and the index values, were not independently
re-derived.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Independent verification script

`independent_verification/forms.py` is the main session's separate exact count
of invariant symmetric forms (four known-answer cases, then the count of four).
