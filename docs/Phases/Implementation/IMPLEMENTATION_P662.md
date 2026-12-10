# Phase662 implementation: one-form spinor healthy content audit

Study root: `studies/phase662_one_form_spinor_healthy_content_audit_001`.
Recorded terminal:
`one-form-spinor-healthy-content-audit-complete-gauge-type-symmetry-forced-two-spin-half-16-families-rigid-on-strictly-healthy-set-third-naive-unit-is-gauge-part-cross-coupling-removable-interacting-consistency-not-analysed`.
OUR construction (single handedness, added positive structure,
abstract-bundle reading, base dependence only, free level). Not the author's
theory, no statement about nature, no comparison with observation. Exact
arithmetic. Predictions written before the run. Written by a delegated agent
on 2026-12-10 and rerun by the main session. NOT independently verified.

## Purpose

Phase660's naive net index of magnitude three rested on the one-form spinor,
whose health Phase661 left open. This study finds the healthy free content.

## Recorded result (38 checks, all pass)

- Reduced field set per internal class: one vector-spinor in the 16 and n
  Weyl fields of the type of its gamma-trace. Reading the internal
  representation as a label, n = 2 plus one 144-type Weyl field. Under the
  actual residual group Spin(6) x Spin(4) the 144-type field contains a
  further 16-like piece, so n = 3 in each of the two classes.
- The family of free Lagrangians has 17 real parameters (label reading) or 54
  (residual group). No mass-type term exists for opposite handedness.
- Health FORCES a gauge-type symmetry of the vector-spinor: the healthy set is
  a codimension-one hypersurface, and off it the helicity-half time form is
  never definite (proved; 24 of 24 generic members unhealthy).
- On the strictly healthy set the content is RIGID: one helicity-three-halves
  multiplet in the 16 and n spin-half families. Label reading: two spin-half
  16-families. Residual-group reading: three in each class.
- Of Phase660's three naive units, one combination is the gauge/constraint
  part of the vector-spinor and does not propagate as a spin-half family.
- The cross-coupling of the two fields is allowed on the healthy set but
  removable by a field redefinition, so it CANNOT fix their relative
  handedness. Only the absence of mass-type pairings distinguishes the
  opposite assignment. This withdraws the basis recorded in the Phase660
  addendum for selecting the opposite-handedness row.
- The cubic trace of the compact SU(4) factor vanishes on the strict content
  (using a recalled weight for the helicity-three-halves piece).

## Comparison with the draft's text (a document comparison only)

The text (sections 11.2, 12.10 with eq. 12.22, 12.11) describes two ordinary
families and a third tied to the vector-spinor. The healthy free content here
has the same two-plus-one SHAPE in the label reading, with a difference: the
third unit is not a spin-half family at all, the vector-spinor carries only
helicity three-halves. In the residual-group reading a third 16-like
spin-half piece does exist, but it comes from the 144-type part, not from the
summand the text labels.

## Limits

A massless vector-spinor carrying gauge charge is recalled to be inconsistent
at the interacting level outside special theories; this is NOT analysed and
may void the construction. Fibre dependence is untreated. Which reading
(label, 2; residual group, 3 per class) is relevant is undecided. The
gauge-reduction step has no second implementation.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Independent verification addendum (2026-12-10)

A separate agent re-derived the free-level claims with its own code, without
reading the study source (scripts under the Phase663 study root,
`independent_verification/`). The four real kinetic invariants, the healthy
hypersurface, the forced gauge-type symmetry (found explicitly), the
unhealthiness of every member off the hypersurface with a non-zero
vector-spinor kinetic coefficient, and the rigid content count all reproduce.
One wording correction: the hypersurface formula read literally gives false
positives where the spin-half kinetic matrix is singular; it must be applied
after deleting absent fields. No conclusion changes.
