# Phase661 implementation: observer induced positive spinor form audit

Study root: `studies/phase661_observer_induced_positive_spinor_form_audit_001`.
Recorded terminal:
`observer-induced-positive-spinor-form-audit-complete-positive-form-exists-up-to-a-family-zero-form-base-propagation-healthy-unit-speed-fibre-and-one-form-sectors-incomplete-soldered-single-handedness-unprotected`.
OUR construction with an observer field ADDED to the draft. Twelve hand-made
inputs listed in STUDY.md. Not the author's theory, no statement about nature,
no comparison with observation. Exact arithmetic in every verdict. Predictions
written before the run. Written by a delegated agent on 2026-12-10 and rerun
by the main session. NOT independently verified.

## Purpose

Every line of the investigation ended at a missing positive reference
structure for the non-compact internal group. This study tests whether the
observer field supplies one for the fermions.

## Recorded result (33 checks, all pass; 20 of 20 predictions held)

- A positive-definite spinor time form EXISTS: exactly one of sixteen
  candidates is definite on the full spinor, with inertia (128,0), and it is
  definite on each half-spinor. Its invariance algebra is
  so(3) + so(6) + so(4), dimension 24.
- NOT CANONICAL. The fibre has two rotation singlets, so the negative
  four-plane fixed by the observer comes in a one-parameter family (parameter
  s, admissible range depending on the fibre-metric parameter), and the form
  on a real half-spinor has a further weight b. The member s = 0 is the only
  one independent of the fibre-metric parameter.
- Zero-form field: with the positive form a REAL single-handed field has a
  healthy base kinetic term, symmetric, handedness-preserving, with squared
  speed exactly one. The same holds for complex and full spinors.
- Symmetry broken: the 24 non-compact internal generators. On the soldered
  branch this means local boosts (spontaneously), leaving a diagonal so(3).
- Fibre directions: symmetric-hyperbolic on 8 of 14 directions only; the six
  positive fibre directions are antisymmetric for a real half-spinor (defect
  6). Incomplete.
- One-form spinor: a positive time form needs the index dressed as well
  ((896,0) when both are dressed), which breaks base boosts even for an
  abstract bundle. The simplest dressed base operator is indefinite before
  gauge reduction. The tension between the gauge-map reading (equal
  handedness) and the action cross-coupling (opposite handedness) stands.
  OPEN.
- Family index: in the abstract-bundle reading the net index of Phase660 is
  unchanged, all counted states have positive norm, and no mass-type singlet
  exists while base Lorentz invariance is kept (protected). In the SOLDERED
  reading eight antisymmetric invariants exist under the full diagonal Lorentz
  algebra, so a single handedness is NOT protected there.

## Reading

The shared obstacle is removed for the zero-form field at free, base-only
level, at the cost of two unfixed constants and of the internal non-compact
symmetry. It is not removed for the one-form field, on which the family index
of magnitude three depends, and the chiral protection holds only in the
abstract-bundle reading, which is not the draft's soldered branch.

## Limits

The soldered-reading invariant counts use hand-derived charges supported by a
floating-point cross-check only (`float_cross_check_not_a_verdict.py`).
Interactions, the one-form gauge structure, fourth-order terms and the
fourteen-dimensional index densities are not analysed.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
