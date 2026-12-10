# Phase659 implementation: observer field symmetry-fixed action health audit

Study root: `studies/phase659_observer_field_symmetry_fixed_action_health_audit_001`.
Recorded terminal:
`observer-field-symmetry-fixed-action-audit-complete-k1-only-is-a-choice-full-dressed-form-unhealthy-healthy-only-on-one-block-slice`.
OUR construction with an observer field ADDED to the draft's soldered branch.
Ten hand-made inputs listed in STUDY.md. Not the author's theory, no statement
about nature, no comparison with observation. Exact arithmetic. Predictions
were written before the run. Written by a delegated agent on 2026-12-10 and
rerun by the main session. NOT independently verified.

## Purpose

Phase658's two speed relations held only for a minimal action. This study
tests the two fixes proposed by the main session: a symmetry principle that
would force the minimal action, and inclusion of the dressed gauge-kinetic
term with the Lorentz connection independent.

## Recorded result (36 checks, all pass)

- NEGATIVE on the principle (the main session's proposal fails): the frame
  makes the extra contractions legitimate local scalars. The only rule that
  isolates the minimal term also deletes the first-order gravity term. Keeping
  the minimal term alone is a CHOICE, retaining 2 of 22 parity-even
  two-derivative terms.
- NEGATIVE on health: with an independent connection and the full dressed
  positive form the theory is unhealthy for every non-zero rotation-block
  coefficient of either sign. Two massive shells have mass-squared ratio
  exactly -2, so one is always at imaginary frequency. The dressing cures the
  kinetic sign only; the connection-squared part of the gravity term is what
  fails. Healthy only on the slice where the rotation block vanishes (a
  semi-definite form), or, with torsion constrained to zero, on the opposite
  slice.
- On the healthy slice the low-order speeds squared are 1+e, 1+e/2 and 1: the
  first Phase658 relation survives, the second is replaced by a unit
  spin-zero speed. Phase658's speeds are reproduced only in the
  torsion-constrained variant. The main session's expectation that the limit
  of vanishing gauge-kinetic term reproduces Phase658 for an independent
  connection was wrong.
- Generic: nothing specific to the draft enters. Local boost invariance is
  spontaneously broken.

## Limits

The second-order expansion is cross-checked by gauge invariance and controls
but not derived a second way. Parity-odd coefficients were not analysed.
Several formulas were read off a first run and then verified at further
points; a helper bug and two reworded checks are disclosed in STUDY.md.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Independent verification addendum (2026-12-10)

A separate agent, forbidden to read the study source or to build or run
anything in the repo, rebuilt the quadratic theory with its own symbolic code
in the opposite signature (`independent_verification/` under the study root).
All four headline claims reproduce as stated. Corrections that take precedence
over the text above:

- The unhealthiness for a non-zero rotation block is NOT ROBUST. It depends on
  the study's omission of torsion-squared terms. With the three
  Lorentz-invariant ones included the two massive shells shift independently
  and healthy points exist with a positive rotation block and vanishing boost
  block (84 of 500 pre-filtered grid points; one example checked on a denser
  grid; no all-momenta proof; residue signs in floating point). With BOTH
  blocks positive none was found (0 of 350, limited scan).
- Parity-odd terms do not rescue the theory (0 of 471 across two scans).
- The minimal term in first-order form is a FOUR-coefficient theory in
  second-order language: eliminating the connection exactly gives effective
  coefficients c1 = e(e+2)/(2(1+e)), c2 = e^2/((2-e)(1+e)),
  c3 = -e^2/(2(1+e)), c4 = -e^3/(2(1+e)(2+e)), and the standard speed formulas
  then return 1+e, 1+e/2 and 1 simultaneously. So "minimal term only" is
  formalism-dependent; this is the stronger reason it is a choice.
- "The only rule isolating the minimal term deletes the gravity term" holds
  for symmetry-type rules only. Minimal coupling of a coset sigma model is a
  conventional prescription that keeps gravity and excludes the other terms;
  it is a convention, not a symmetry.
- The relation 2 s1 - s2 - 1 = 0 persists with the parity-odd gravity partner
  switched on; the unit spin-zero speed does not.

Not checked: the torsion-constrained variant away from the limit, so(3)-only
torsion terms, torsion times vector-derivative terms, non-linear order.
