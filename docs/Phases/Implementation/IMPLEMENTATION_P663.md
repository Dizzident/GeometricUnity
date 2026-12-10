# Phase663 implementation: charged vector-spinor consistency audit

Study root: `studies/phase663_charged_vector_spinor_consistency_audit_001`.
Recorded terminal:
`charged-vector-spinor-consistency-audit-complete-massless-option-excluded-within-content-massive-option-needs-self-conjugate-16-and-eats-one-16-equivalent-construction-conditionally-viable-only`.
OUR construction (single handedness, added positive structure,
abstract-bundle reading). Not the author's theory, no statement about nature,
no comparison with observation. Exact arithmetic in every computed item;
recalled and literature items are marked as such in STUDY.md. Predictions
written before the run. Written by a delegated agent on 2026-12-10 and rerun
by the main session. NOT independently verified.

## Purpose

Phase662 forced a gauge-type symmetry on the vector-spinor, leaving a
helicity-three-halves multiplet that carries gauge charge. This study asks
whether that multiplet can be consistent beyond free level.

## Recorded result (26 checks, all pass)

- Obstruction (computed): with the gauge field switched on, the gauge-type
  variation of the action is a non-zero term linear in the dual field
  strength. It is not proportional to the gauge-field equation. Nothing in the
  content cancels it at lowest order: the needed invariants number zero and
  there is no spin-half field in the adjoint.
- Massless option EXCLUDED within the content: the symmetry would need
  sixteen generators, which by a recalled multiplet theorem requires helicity
  of at least four; the content stops at two. The arithmetic is computed, the
  theorem is recalled, and the literature read does not cover this content
  exactly.
- Massive option: a mass needs a symmetric internal pairing. None exists for
  the label group, the residual compact group, or the next two steps of the
  chain examined; rank one at the hypercharge-type level; full rank sixteen
  only where the 16 is self-conjugate (the colour-and-charge level, or the
  stabiliser of a non-null fibre vector).
- Gapping all sixteen components absorbs exactly one 16-equivalent of
  spin-half fields: two families become one in the label reading, three per
  class become two in the residual-group reading. Where this is possible the
  remaining spin-half fields are no longer protected either.
- The draft's own full-spinor content: the massless charged case fails in the
  same way, but a Dirac-type mass exists with the algebra unbroken (rank 32),
  so the massive case is open there. The draft's text does not address
  interacting consistency.

## Reading

The construction is CONDITIONALLY VIABLE ONLY. It has no consistent massless
unbroken phase. The conditions for the massive route are not established: a
suitable order parameter is not exhibited, the free massive structure is not
computed, and the known causality problems of a massive charged field of this
spin are unresolved.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Independent verification addendum (2026-12-10)

A separate agent re-derived the claims with its own code, without reading the
study source (`independent_verification/` under the study root). Corrections
that take precedence over the text above:

- CONFIRMED: the gauge-variation obstruction; the absence in the content of
  every invariant the known consistent couplings need (lowest-order routes
  only, not a full classification); the whole mass-rank table, row by row.
- The massless exclusion: the counting is confirmed against a source read
  directly, and a more direct published argument that does not assume the
  fermionic algebra was located (it assumes Poincare invariance, locality and
  factorisation). The exclusion is therefore solid on the Lorentz-invariant
  branch and UNPROVEN on the boost-broken (soldered, observer-field) branch,
  which no source read covers.
- REFUTED: "gapping the multiplet absorbs exactly one family-equivalent of
  spin-half fields". A vector-spinor with the tuned mass alone already has
  the four massive states and needs no extra spinor; with one extra spin-half
  field the system is healthy with all states propagating on an open region,
  and the extra field stops propagating only on a codimension-one boundary.
  So the spin-half family count does NOT necessarily drop when the multiplet
  is gapped. The statements "two become one" and "three per class become two"
  are withdrawn.

The research conclusion that a chiral charged vector-spinor is not allowed,
so that chirality must sit in spin-half fields only, is unaffected on the
Lorentz-invariant branch.

Not checked: complex mass phases, interacting massive consistency, more than
two extra spin-half fields numerically.
