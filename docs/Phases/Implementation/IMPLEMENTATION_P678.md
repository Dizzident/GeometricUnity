# Phase678 implementation: round base, total space and displacement audit

Study root:
`studies/phase678_round_base_total_space_and_displacement_audit_001`.
Recorded terminal:
`round-base-audit-complete-displacement-tends-to-the-flat-base-value-not-to-zero-no-scale-singled-out-unprojected-member-not-done`.
OUR analysis. No statement about nature, no comparison with observation.
History: the second source audit of 2026-12-14 found that the author's own
scenario for scales, in his 2013 lecture, uses a round sphere as base: the
equations force a non-zero displacement, which fades as the sphere is
inflated. All work from Phase665 on had used a flat base, and the main
session had dismissed a curved base by argument alone; that was too quick.
Explored in Python outside the repo, then re-implemented exactly here by a
separate delegated agent with no disagreement. Rerun by the main session.

## Recorded result (31 checks, all pass; identities symbolic in the parameters)

- Definition: the total-space metric is built from the section's connection
  (draft lines quoted and machine-checked); off the section the draft is
  silent, and Phase652's choice (the section's connection on the whole
  fibre) is used. Everything below depends on that choice.
- STRUCTURAL FINDING (proved): the total space depends on the section only
  through its affine connection, and rescaling a round metric leaves that
  connection unchanged. The radius of the sphere is therefore NOT a
  parameter of the total space. Only the squared radius as measured by the
  fibre point appears.
- Curvature on the conformal slice in closed form: the base contributes
  terms of the order of the inverse squared radius measured at the fibre
  point, separating the horizontal legs from the trace leg; the flat limit
  reproduces Phase665. The full Ricci tensor off the slice is also recorded
  in closed form.
- The charge-grading argument of Phase672 is background-independent
  (machine-checked in five signature classes). For the chirally projected
  member the displacement is the Einstein tensor of the total space times a
  fixed factor.
- THE AUTHOR'S SCENARIO: a non-zero displacement is forced, but not by the
  sphere: it is already forced over a flat base by the curvature of the
  fibre. As the sphere is inflated the displacement tends to the flat-base
  value and NOT to zero; only a correction fades. No scale of the section is
  singled out: each curvature component vanishes at its own point, never all
  together. (At one fibre parameter, 4/15, five of the fourteen components
  do tend to zero while nine do not.)
- Scalar reduction: the harmonic label on the sphere enters only through a
  combination absorbed along the fibre. Along the scale direction the
  potential is a single monotone exponential: no well, no finite singular
  point, no discrete levels. New relative to the flat base: the nine shape
  directions are confined toward the slice (proved for the first non-trivial
  harmonic; inferred beyond).

## Reading

Base curvature does not restore a relation between base harmonic labels and
anything of mass type, and the lecture's picture of a displacement that fades
for a large sphere does not hold for this geometry. The lecture works in
Euclidean signature, where the chiral projector is complex.

## Not done

The unprojected anticommutator-type member over the sphere, which is the
lecture's own equation and is non-linear. Only its source term is known.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
