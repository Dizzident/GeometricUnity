# Phase672 implementation: adopted signature fluctuation audit

Study root: `studies/phase672_adopted_signature_fluctuation_audit_001`.
Recorded terminal:
`adopted-signature-fluctuation-audit-complete-chiral-displacement-algebraic-and-non-propagating-commutator-member-fails-prefixed-criteria`.
OUR analysis. No statement about nature, no comparison with observation.
History: explored in Python outside the repo on 2026-12-11 (with eight
disclosed bugs before its final runs, one an arithmetic overflow that briefly
gave a false result), then re-implemented exactly in C# by a separate
delegated agent with overflow-safe arithmetic and no disagreement in any
number. Rerun by the main session.

## Recorded result (54 checks, all pass; fibre parameter 1/2, total signature (7,7))

- MECHANISM (proved as operator identities valid on the whole space): the
  normalised volume element anticommutes with every generator and grades the
  algebra with charges 0 and plus or minus 1. A chirally projected member
  annihilates input of its own charge and raises the other charges by one
  step; the background derivative preserves charge; a product of two elements
  of the same non-zero charge vanishes. Hence, for a non-zero constant, the
  displacement equation of a chirally projected member has, charge by charge,
  exactly ONE solution among all displacement fields: two components vanish
  and the third equals a fixed multiple of the member applied to the
  background curvature.
- That solution: explicit coefficients on the horizontal-plus-trace legs and
  on the traceless fibre legs; its covariant derivative is non-zero but its
  wedge square vanishes; its stabiliser has dimension 46. The same structure
  holds at two other fibre parameters of the adopted sector. In the signature
  set aside the volume element squares to a negative number and there is no
  real projector.
- LINEARISATION: the constant plus an operator whose cube is zero. It is
  invertible for a non-zero constant with no boundary condition, so NOTHING
  PROPAGATES. The frozen-pencil determinant is a pure power of the constant;
  the base-momentum sector has no exponents and no finite singular point.
- Base diffeomorphisms: a non-affine base vector field changes the solution,
  and the linearised operator does not annihilate the change. Whether the
  change is itself a gauge image was not tested.
- Commutator-type member at zero displacement: conjugate to the
  anticommutator-type operator about zero displacement; seventeen frozen
  shells with exact rational ratios; both residue signs on every shell but
  one; in the base-momentum sector no finite singular point and an indefinite
  mass form in every sector. It fails the pre-fixed criteria.

## Reading, and what it means for Phase655

On the literal background, with the total-space metric fixed as the draft's
text describes, the displacement of a chirally projected member is slaved to
the background curvature and has no dynamics of its own. The linearised
Einstein structure recorded in Phase655 does not reappear: that study's
background sat in the charge component that the literal equation forces to
zero. The exploration INFERS, without computing it, that Phase655's result
came from treating the displacement as a multiplier in an action and varying
the metric. Phase655 therefore stands as a result about that modified
setting, not about the literal one.

## Not done

Fluctuations about the anticommutator-type solutions of Phase671 (the
linearised equation there is not a symmetric operator and the pre-fixed
criteria do not apply); unitary sectors carrying little-group spin; the
connection problem; action-first branches on the literal background.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
