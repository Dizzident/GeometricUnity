# Phase673 implementation: fermion chiral link and frozen shell audit

Study root: `studies/phase673_fermion_chiral_link_and_frozen_shell_audit_001`.
Recorded terminal:
`fermion-chiral-link-and-frozen-shell-audit-complete-link-exists-shell-reading-dependent-ratio-not-promoted`.
OUR analysis. No statement about nature, no comparison with observation, and
nothing here is a property of any particle. History: a source audit of the
author's other statements held in the repo (three talk transcripts and the
reference records; summary at the end of this note) pointed to a mechanism
stated in words and never computed on the literal background; it was explored
in Python outside the repo on 2026-12-11, independently re-derived by a
second agent with its own code from the written definitions, and
re-implemented exactly here by a third. Rerun by the main session.

## The mechanism under test

The draft says its fermionic operator decouples into two Dirac-like operators
when no sub-field of the connection-type field has a vacuum value, and that a
zeroth-order term set by curvature links the two halves (section 12.9 is
explicitly a stylised sketch). Phases 671 and 672 supply the displacement
solutions needed to evaluate this on the literal background in the adopted
signature with the fibre parameter 1/2.

## Recorded result (30 checks, all pass)

- Background curvature: Ricci/g is +1/4 on five legs (four horizontal and
  the fibre trace) and -5/4 on the nine traceless fibre legs; the Einstein
  tensor has the two eigenvalues 21/4 and 15/4. The split is five against
  nine, NOT four against ten.
- THE LINK EXISTS for the chirally projected and anticommutator-type members
  and is absent for the commutator type. Its strength is the inverse of the
  draft's constant times the Einstein tensor, not the scalar curvature of the
  draft's sketch. For a chirally projected member it is a one-way map between
  the chiral halves.
- With the link off the operator splits into two Dirac-like operators, but on
  halves that are not the pairing of labels printed in eq. 9.16.
- Whether the link produces a shell DEPENDS ON THE READING. With eq. 9.18
  read literally, the chiral member moves 64 of the 960 light-cone factors
  to a shell (proved for all momenta); the moved factor is not invariant
  under the orthogonal group of the fourteen-dimensional metric. With the
  block pattern printed in eq. 9.16 there is no shell.
- For the leading (large-constant) form of the anticommutator-type solution:
  every root leaves the light cone, and there are two exact,
  momentum-independent shells whose values are in the ratio 198 : 210, that
  is 33 : 35, in closed form (3 G_h + 9 G_f) / (5 G_h + 7 G_f). The ratio is
  unchanged by the Clifford sign convention, the adjoint sign convention, the
  normalisation of the contraction and the overall scale. It changes with the
  fibre parameter (9/10, 81/85 and 1 at three other values) and with the
  constant away from the limit. The determinant is recorded in closed form,
  including a cofactor with non-real or opposite-sign roots (256 of 1920).

## WHY THIS IS NOT PROMOTED

1. The frozen-coefficient approximation is not controlled where the ratio
   applies. The background curvature varies at a rate comparable to itself,
   so the shells dominate only for a small value of the constant, while the
   solution they are computed on is certified only for a large one, where the
   shell value lies far below the curvature scale.
2. It is a statement about fourteen-dimensional momentum with a five against
   nine split. No reduction to the base exists, and Phases 667, 670 and 672
   found no dispersion relation on the base.
3. It holds for one operator member under one of two printed forms of the
   fermionic equation that do not agree with each other.
4. It needs equal coefficients on legs that the true finite-constant solution
   distinguishes; the ratio then drifts and one shell loses part of its
   content (float evidence only).
5. Part of the spectrum in that case is not on real shells of the common
   sign.

## Corrections made along the way

The exploration's multiplicity of the two shells was direction-special
(verifier). The verifier's statement of where the multiplicity rises is exact
for one adjoint sign convention only; for the other the port found one
further isolated locus on each shell. "A quarter of the roots" should read
2/15.

## Source audit summary (2026-12-11; quotes held in the session's quote ledger, not reproduced here)

The author's other statements in the repo's transcripts: (a) fix the fibre
metric to the trace-reversed form with no free parameter, which is the value
1/2 used in Phases 671 to 673, and call the other trace sign excluded,
without derivation; (b) confirm that both fermion fields are matter, with the
family structure of the draft; (c) describe the fermion content as obtained
by an odd extension of the gauge group, so the reading tested in Phase669 is
the author's stated intent even though the printed draft does not implement
it; (d) concede that the non-compactness and unbounded-spectrum problem has
no known cure; (e) give no operator selection, no value or sign of the
constant, no choice between the two candidate total signatures, and no
numerical claim. Two labels in earlier records are corrected accordingly:
the positive reference structures of Phases 640 and 658 to 661 were called
"our addition", but footnote 5 of the draft already points to the same
device; and the Phase669 note should be read with (c) in mind.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Superseding addendum (2026-12-11, from Phase674)

Phase674 redid the fermionic problem without freezing. No exact
mass-shell-type structure exists on the literal background, and the shell
ratio 33 : 35 recorded here appears in no exact quantity: the frozen shells
are the principal part of the exact characteristic polynomial. The ratio is a
number of the frozen approximation only. The existence of the link between
the chiral halves is unaffected.
