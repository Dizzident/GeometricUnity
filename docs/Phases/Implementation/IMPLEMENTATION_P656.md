# Phase656 implementation: chiral background fermion spectrum audit

Study root: `studies/phase656_chiral_background_fermion_spectrum_audit_001`.
Recorded terminal: `chiral-background-fermion-spectrum-audit-complete-no-net-chirality`.
An exploration under twelve explicitly listed choices; not the author's theory
and no statement about nature. No measured value appears anywhere. Exact
arithmetic only. Predictions were written before the run. Written by a
delegated agent on 2026-12-10 and rerun by the main session. NOT independently
verified.

## Purpose

Phase655 found a chiral displacement background on which the bosonic theory is
plain linearised gravity. This study asks the draft's central question on that
background: does it leave a net-chiral massless fermion spectrum from the
draft's non-chiral fermion content?

## Recorded result (29 checks, all pass)

- NEGATIVE: no net-chiral massless spectrum. The net index is zero in every
  class, for every healthy kinetic member and every member of the
  displacement-coupling family analysed (0 of 123 analyses, 0 of 34 in a
  further scan).
- Every coupling to the background pairs one half of the content with the
  other half: the background couples the halves, it does not decouple them.
- Reason: the second half is the first with helicities reversed, so the
  content is a representation plus its conjugate under any internal
  subalgebra; with square mass matrices equal numbers stay massless (proved
  for Dirac-type kinetic terms; inferred for the gauge-invariant members).
- A generic member leaves nothing massless. The draft-literal member leaves one
  massless pair of a family-type multiplet and its conjugate.
- Mass-squared ratios occur but change with the member and with the kinetic
  member, so none is an output; one sector carries the wrong sign on each
  kinetic member examined.

## Limits

Hermitian reading used for verdicts. The symmetry-block projection has no
brute-force cross-check. A first run passed 25 of 28; three checks were
narrowed or corrected and two scans were added after seeing output; all
disclosed in STUDY.md.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Independent verification (2026-12-10)

A separate verifier (own exact Python in a six-dimensional analogue with the
same pairing type as the fourteen-dimensional case; scripts in
`independent_verification/`; no study source read) CONFIRMED the negative, with
caveats and a correction of scope:

- All couplings to the background are cross-half, with a proof by counting
  gamma factors. The content is a representation plus its conjugate, with the
  same 3 / 1 / 1 multiplicity pattern. No healthy net-chiral spectrum in 52
  random members.
- DISCREPANCY: on a tuned locus of single couplings the verifier finds a
  chirally asymmetric kernel where the study reports none. There the residue
  is indefinite, and off the locus the asymmetry survives only as a size-two
  Jordan block. So the background does leave a chiral imprint, but only in
  zero-norm or negative-norm modes. The study's kernel-count criterion is
  fragile and its "artefact on one reference member only" understates this.
- SCOPE, wider than the study claimed: the negative is NOT specific to this
  background. Content that is self-conjugate under the Lorentz and internal
  algebras stays self-conjugate under any subalgebra, so no constant background
  gives a healthy net-chiral spectrum relative to what it leaves unbroken. An
  explicit background that gives one half a mass and leaves the other massless
  was exhibited; it breaks the internal symmetry to an algebra under which the
  leftover is non-chiral. Only position-dependent backgrounds in the normal
  directions, or topology, could evade this; neither was examined.
- SCOPE, narrower than the main session's summary: the draft's own statement
  (after its eq. 11.6 and in its section 12.9) is that the operator decouples
  into two Dirac-like operators when the linking field vanishes, with the two
  halves linked only at order zero. That is a weaker claim than emergent net
  chirality, holds trivially at zero linking field with the mirror half still
  light, and is not refuted by this study, which tests the opposite regime.

Not checked by the verifier: the fourteen-dimensional case directly, the other
two kinetic members, the draft-literal member, spectra and ratios.
