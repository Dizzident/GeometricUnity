# Phase677 implementation: lecture desiderata, operator and chirality audit

Study root:
`studies/phase677_lecture_desiderata_operator_and_chirality_audit_001`.
Recorded terminal:
`lecture-desiderata-audit-complete-span-narrowed-to-a-two-dimensional-family-ratio-free-nilpotency-alone-selects-nothing-chirality-assignment-favours-eq-9-18`.
OUR analysis. No statement about nature, no comparison with observation.
History: at the user's prompting on 2026-12-14 a second source audit read the
author's 2013 lecture (an edited transcript on the author's site) and a 2025
lecture (a transcript since posted), neither held in the repo. Their stated
requirements were imposed on the operator span in Python outside the repo and
then re-implemented exactly here by a separate delegated agent, with no
numerical disagreement. Rerun by the main session. The lecture texts are not
stored in the repo; STUDY.md tabulates the short fragments relied on.

## What the lectures state that the draft does not

For the contraction operator: it should carry the information of Einstein's
tensor when the displacement vanishes; it should remove the Weyl part; a
remark that it is a derivation; and a structural principle, that the fermions
sit in a complex whose failure to be nilpotent is the generalised Einstein
equation. The author also says that many such operators exist and that one
may be chosen to suit. For the fermions (2025): zero-forms in one
half-spinor bundle, one-forms in the other.

## Recorded result (27 checks, all pass; all ranks exact)

- The nilpotency principle alone SELECTS NOTHING: read strictly it has no
  solution in the real span; read with the lecture's identity leg it holds
  by construction for whichever bracket type matches a sign the author says
  he cannot keep straight.
- The Einstein requirement EXCLUDES the commutator-type member, which
  vanishes on every Riemann-type curvature. By itself it leaves fourteen of
  the sixteen dimensions; what it contributes is the bracket type.
- Together with gauge-perpendicularity and formal self-adjointness the
  surviving family is two-dimensional: the anticommutator-type member and
  its partner with the volume element, in any proportion. The proportion is
  NOT fixed. The chirally projected members are not singled out. Reading
  the lecture's remark that the dual invariants are not used as setting the
  partner to zero gives the plain anticommutator type; that is a reading.
- QUALIFICATIONS made by the port, which take precedence over the main
  session's earlier wording: (1) formal self-adjointness of the symbol alone
  already reduces the whole span to this family (Phase668), so the lecture
  requirements are consistent with it and add the bracket type, not the
  reduction; (2) the statement that the literal derivation property
  contradicts the Einstein requirement holds inside the gauge-perpendicular
  family; in the whole span there is a derivation-type contraction that
  returns the Ricci tensor, but it is not gauge-perpendicular.
- Fermionic equations against the 2025 chirality assignment: eq. 9.18 read
  literally closes consistently; eq. 9.16 as printed is inconsistent under
  any uniform reading of its labels and consistent in two of sixteen label
  conventions, where it coincides with the 9.18 pairing. This reduces the
  ambiguity recorded in Phase673 in favour of eq. 9.18, the reading under
  which Phase673 found frozen shells and Phase674 found no exact shell.
- The lecture's variant with an identity leg gives frozen shells at values
  set by coefficients the complex does not fix; Phase674 showed that frozen
  shells do not survive exact reduction on the literal background.

## Conflicts among the author's own statements (fragments in STUDY.md)

The 2013 identity leg against the 2025 remark that a zero block is wanted;
the draft's full spinors against the 2025 half-spinor assignment; the draft's
printed two-term operator shape, which is not gauge-perpendicular, against
the single bracket of 2013.

## Limits

The board diagrams of the lecture's complex were not available; its maps are
reconstructed from the narration. Our choices: where the identity leg sits,
tying the two operators, one sign, the reading of one degree-inconsistent
term, the proportion in the surviving family, the label convention of 9.16.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
