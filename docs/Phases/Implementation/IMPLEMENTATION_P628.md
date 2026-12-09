# Phase628 implementation: legacy defensible-value lineage demotion audit

Study root: `studies/phase628_legacy_defensible_value_lineage_demotion_audit_001`.
Success terminal:
`legacy-defensible-value-lineage-demotion-audit-complete-no-valid-prediction`.
Any missing input or drifted relation yields the review-required terminal and
exit 1; no demotion is asserted in that case.

## Purpose

Phase192 and Phase203 list three rows as defensible-promoted: a dimensionless
W/Z ratio and two masslessness indicators. A lineage audit on 2026-12-09 found
that none of them is a valid target-independent prediction. Phase628 binds the
evidence mechanically and records that negative result. It edits no earlier
phase, gate or output. The legacy artifacts stay in place as negative evidence.
It computes no new physical quantity and promotes nothing.

## Nine checks

1. All eight bound inputs are present.
2. Every one of the 12 Phase46 W/Z source values has magnitude below 1e-12 in
   internal units: they are null-space eigenvalues at floating-point round-off.
3. The campaign source still contains the synthetic construction: a diagonal
   selector operator, an identity mass operator, string-hash offsets, the
   charged-only shift term and a hard-coded relative extraction error.
4. The Phase44 comparison, before the term existed, failed for the same pair.
5. Phase45 computed a positive required ratio shift and found no non-trivial
   operator-term evidence.
6. The shift actually applied between Phase44 and Phase46 closes between 85%
   and 115% of that required shift (recorded value about 91%).
7. The Phase46 pass depends on the synthetic uncertainty: the pull against the
   target uncertainty alone exceeds five, and the refinement error is zero.
8. Phase175 and Phase177 record that no identity rule exists for either
   masslessness row, that the gauge basis has three components, and that no
   known massless prediction is allowed.
9. Phase203 still lists exactly these three rows as promoted (the conflict
   this audit resolves).

## Not machine-checked

The commit order of Phase45 and Phase46 is cited from git history. That the
term was chosen to meet the target is an inference from that order and from
check 6; the Phase46 run itself does not read the target.

## Consequences

`effectiveValidPredictionCount = 0`. Downstream readers must treat the legacy
count of three as superseded by this audit. Phase203's own output is not
rewritten. `promotedPhysicalMassClaimCount` stays 0.

## Wiring

Generator run line (placed before Phase627, on which it does not depend),
traversal item, scanner exclusion lists, Phase101 package block
`legacyDefensibleValueLineageDemotionAudit`, Phase202 checklist item
`legacy-defensible-value-lineage-demotion-audit-materialized`, and five
asserts in the integrity verifier. The Phase202 state is 407 passed and 4
failed; the fourth failure is the Phase627 row while that gate is closed.
