# Phase653 implementation: exotic number and reflection derivability audit

Study root: `studies/phase653_exotic_number_and_reflection_derivability_audit_001`.
Recorded terminal:
`exotic-symmetry-and-reflection-are-imposed-inputs-not-derived-closure-holds-conditionally`.
An exploration under explicitly listed choices; not the author's theory and no
statement about nature. No measured value appears anywhere. Exact arithmetic
only. Predictions were written before the run (`predictions_before_run.txt`).
Written by a delegated agent on 2026-12-09 and rerun by the main session.

## Purpose

Tests whether the two symmetries imposed by hand (Phases 648-649) can be
derived, and records the ledger of hand-made inputs against relations.

## Recorded result (23 checks, all pass; 14 of 17 predictions held outright)

- The exotic-number symmetry is NOT derivable. Fourteen-dimensional covariance
  is in tension with it, and kinetic health excludes the form used in Phase649.
- Kinetic health of the one-form spinor requires a fermionic gauge invariance,
  which always makes one family-type multiplet pure gauge. Three families
  propagate only if the compensator is the family-like part of the exotic
  block: a further hand-made selection. Plain kinetic terms for all three with
  no gauge invariance give wrong-sign modes. (The agent's own prediction that
  no healthy three-family member exists was refuted and is reported as such.)
- The reflection symmetry is NOT a symmetry of the bosonic action: a large
  share of the potential invariants are odd under it, and the Phase643
  two-vector vacuum breaks it spontaneously.
- LEDGER: with everything imposed the construction is closed at tree level and
  yields one relation among charged-fermion quantities (two with a single
  vector), resting on eleven hand-made inputs.

## Limits

Not independently verified. Interacting consistency of the fermionic gauge
invariance, anomalies and loop stability are not examined. Several failures
before the final run (a sign error in a control, rewritten checks, a
miscounted structure set) are disclosed in STUDY.md.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
