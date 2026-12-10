# Phase658 implementation: soldered observer field induced coefficient audit

Study root: `studies/phase658_soldered_observer_field_induced_coefficient_audit_001`.
Recorded terminal: `soldered-observer-field-audit-complete-pure-k1-one-free-parameter-generic-not-distinctive`.
OUR construction: a unit time-like "observer" vector field ADDED to the draft's
soldered branch. The draft contains no such field. Thirteen listed choices. Not
the author's theory, no statement about nature, and no comparison with
observation anywhere. Exact arithmetic. Predictions were written before the
run. Written by a delegated agent on 2026-12-10 and rerun by the main session.

## Purpose

Phases 640 and 657 both ended at a missing positive-definite reference
structure. On the soldered branch a single unit time-like vector could supply
it, collapsing the 24-component dressing of the abstract completion to 3
components with an INDUCED action. The study computes that action's
coefficients in the general four-term two-derivative form for such a vector,
derives the propagation speeds, and lists every parameter-free number.

## Recorded result (29 checks, all pass; 15 of 15 predictions held)

- The collapse PARTLY FAILS as posed: for the draft's (6,4) fibre signature the
  vector alone gives fibre inertia (9,1), because the trace direction is
  invariant and nothing built from the vector can flip it. A further
  vector-independent trace reflection (an extra choice) is needed.
- The dressing kinetic term evaluates to a pure multiple of the first of the
  four invariants in every representation tried: coefficients (e, 0, 0, 0)
  with ONE free parameter e. The fibre parameter and the representation only
  rescale e.
- Speeds squared, derived in the study: spin-two 1/(1-e); spin-one
  (2-e)/(2(1-e)); spin-zero (2-e)/((1-e)(2+e)). Healthy for 0 < e < 1 in the
  two-derivative truncation. All three exceed one there.
- Parameter-free relations (three speeds, one parameter):
  2 s1 - s2 - 1 = 0 and s0 (3 s2 - 1) - s2 (s2 + 1) = 0.
- NOT ROBUST: admitting the two further soldered contractions leaves three
  free parameters and no relation; admitting the vector in contractions leaves
  four. Two other variants are unhealthy.
- NOT DISTINCTIVE (inferred): any minimally coupled sigma model for the same
  three-dimensional coset gives the same numbers; nothing specific to the
  draft enters beyond the rescaling of e.
- The field breaks local boost invariance spontaneously.
- Fourth-order curvature-squared terms from the dressed gauge-kinetic term were
  recorded and NOT analysed; they could overturn the health verdict.

## Verification

The main session checked with separate code
(`independent_verification/check.py`) the sigma-model evaluation, the
reduction of the general speed formulas to the stated ones, and both
relations. The general speed formulas also agree with the main session's
recollection of the standard ones. The second-order expansion in the study's
own library was not independently re-derived.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
