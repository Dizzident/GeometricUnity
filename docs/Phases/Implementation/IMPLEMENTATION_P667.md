# Phase667 implementation: literal vacuum base momentum sector audit

Study root: `studies/phase667_literal_vacuum_base_momentum_sector_audit_001`.
Recorded terminal:
`literal-vacuum-base-momentum-sector-audit-complete-no-four-dimensional-dispersion-relation`.
OUR analysis of fluctuations with non-zero base momentum around the Phase665
solution. No statement about nature, no comparison with observation. History:
explored in Python outside the repo on 2026-12-10 with readings of the
criteria fixed beforehand, then re-implemented exactly in C# by a separate
delegated agent. Rerun by the main session. The re-implementation is the only
second derivation.

## Recorded result (32 checks, all pass)

- Reduction (exact): for a mode with base momentum k the operator depends on
  the fibre point only through the frame components of k, so the sector
  closes and every non-zero k gives the same problem: one equation in the
  fibre variable that measures k against the metric at the point. The
  invariant spaces have 3904 dimensions on each side (time-like type and
  space-like type), splitting into four closed sectors.
- The equation is an index-one differential-algebraic system with 2136
  exponents per k. It has NO finite singular point; the null value is regular
  and infinity is irregular. All sixteen pencils are regular.
- For one Clifford sign convention the four time-like-type sectors are
  definite, hence oscillatory and semisimple with one sign each, for every
  background parameter below the unique positive root of an explicit integer
  polynomial of degree eight (about 0.017327, below the Phase666 threshold).
  This is PROVED on the whole range. The space-like-type sectors carry both
  signs. For the other convention the even and odd blocks are
  opposite-definite and no oscillatory exponent exists.
- Base diffeomorphisms (exact): the lift of a non-affine base vector field is
  not a Killing field of the total-space metric, and the induced displacement
  variation is not annihilated by the fluctuation operator for any value of
  the parameters. No gauge-type invariance protects a massless
  helicity-two-type mode on this background.

## Reading

In the sectors treated there is no four-dimensional dispersion relation and
no intrinsic discrete level: the quantity that would be a mass shell is a
coordinate on the fibre, and nothing in the equation singles out a value of
it. The field restricted to a section obeys no closed four-dimensional
equation.

## Corrections made by the port to the exploration

The stated chain of coupled Clifford degrees was wrong at its last link
(degrees 13 and 14 are not coupled); no number changes. One endpoint for a
secondary sector was not reproduced; the port proves a slightly smaller one.

## Limits, stated plainly

The helicity-carrying sectors (in particular helicity two) are NOT treated.
Confinement statements and the behaviour of solutions between the two ends
were float-only in the exploration and are not ported. One of the
exploration's pre-fixed criteria proved not to be a valid formulation for
part of the problem. Every sign statement depends on the Clifford sign
convention. The metric is fixed and only the displacement equation is solved.
The background is the one of Phase665, in the fibre signature the draft sets
aside.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
