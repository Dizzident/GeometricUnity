# Phase676 implementation: fibre normalisability audit

Study root: `studies/phase676_fibre_normalisability_audit_001`.
Recorded terminal:
`fibre-normalisability-audit-complete-square-integrability-alone-is-not-self-adjoint-in-the-reduced-sectors-no-rigid-level-without-added-structure`.
OUR analysis. No statement about nature, no comparison with observation, and
nothing here is a property of any particle. History: an exploratory analysis
outside the repo on 2026-12-14, re-derived and extended here by a separate
delegated agent. Rerun by the main session. No further independent
verification.

## The question

Phase675 found that the draft supplies no boundary or normalisability
condition along the fibre. The most natural one that adds no structure is
square-integrability along the fibre with the invariant measure. Does it make
the problem well posed and select a discrete set of solutions?

## Recorded result (27 checks, all pass; scalar field)

- Orbit structure: for a non-zero base covector the only invariant on the
  fibre is the squared length of the covector in the metric at the point.
  Recalled consequence (Mackey theory): the square-integrable functions on
  the total space form a multiple of ONE irreducible representation of the
  affine group, so the group supplies no spectral label.
- The reduced operator is a chain operator with exponential terms, checked
  directly on the fourteen-dimensional space; its exponent Gram matrix and
  the reduced measure are recorded in closed form in the fibre parameter.
- The solutions of Phase675 are constant on non-compact orbits of infinite
  volume and are never square-integrable.
- END CLASSIFICATION (proved in the separable sectors): the end at the cone
  is of limit-point type; the far end is of limit-circle type on one side of
  the cone and limit-point on the other. Deficiency indices are (1,1) on the
  limit-circle side and (0,0) on the other. So square-integrability alone
  does NOT define a self-adjoint problem there: a boundary condition must be
  added at the far end. This holds in the two-dimensional model and in the
  separable sectors of the four-dimensional case at both fibre parameters
  examined.
- With square-integrability alone: a continuum of solutions on one side,
  none on the other.
- With an added boundary condition: one free phase for each value of the
  second exponent. The levels are then an explicit quadratic sequence whose
  offset is that free phase, so every level and every ratio of levels moves
  with it. The only fixed quantity is the second difference, which is a known
  constant of the cone already recorded in Phase674. Integrated over the
  second exponent the levels smear into a continuum.
- Any level, with any boundary condition, is an eigenvalue of the
  total-space operator in units of the inverse fibre scale. It is never a
  value of the squared base momentum.

## Reading

The boundary-condition route is closed as a source of rigid numbers without
added structure. It is not shown that no added structure could work.

## Status of the parts

Proved in the reduced (separable) sectors; these are a null set of the full
decomposition. For the full operator: at the Einstein point of the other
signature non-self-adjointness is a theorem modulo one published proposition
whose proof was not checked plus a hand argument; at the author's fibre
parameter it is INFERRED. Field types other than scalars are undefined
without a positive structure and nothing was computed for them. The remarks
on a lattice quotient are remarks only.

## Corrections made to the exploration

One operator identity had a missing first-order term (no number depended on
it). A third regime of the fibre parameter was added. A threshold quoted by
the exploration belongs to one sector only. The main session's suggestion
that the levels would form a geometric sequence was wrong: they are
quadratic.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
