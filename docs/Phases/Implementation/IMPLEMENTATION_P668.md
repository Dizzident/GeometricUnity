# Phase668 implementation: Lorentz commutant, symbol incompatibility and cubic coefficient audit

Study root:
`studies/phase668_lorentz_commutant_symbol_incompatibility_and_cubic_coefficient_audit_001`.
Recorded terminal:
`lorentz-commutant-symbol-incompatibility-and-cubic-coefficient-audit-completed-commutant-gl2c-to-the-fourth-self-adjoint-members-of-the-span-never-have-gauge-only-symbol-kernel-phase655-cubic-coefficient-is-twice-the-transgression-value`.
OUR analysis. No statement about nature, no comparison with observation.
History: three claims by an independent reviewing agent; tested by a second
agent with its own code in Python outside the repo on 2026-12-10;
re-implemented exactly here by a third, with no disagreement in any number.
Rerun by the main session.

## Part 1: commutant of the diagonal Lorentz algebra (proved)

On the draft-literal background the Lorentz algebra acts diagonally on the
tangent directions and on the fibre. Its commutant on the 128-dimensional
spinor has dimension 32, with real structure four copies of the 2 x 2 complex
matrices; on one half-spinor it is abelian. No real form of a complex simple
Lie algebra of rank two or more commutes with it there. Requiring in addition
invariance of the first-order symbol for all fourteen directions leaves only
scalars. In the tangent-only (abstract) reading the commutant has dimension
2048, which is what the soldering removes.

LIMITS. This is proved for the spinor only. On reducible field spaces the
multiplicities are large and Lorentz covariance alone does not exclude larger
commuting algebras; excluding them needs the kinetic operator. That the
unbroken algebra is the diagonal one is taken from the geometry, not computed
here.

## Part 2: symbol ranks versus formal self-adjointness (proved within the span)

In the sixteen-dimensional operator span built from Phase632's own tables,
the members whose first-order operator is formally self-adjoint form exactly
a two-dimensional family, and every one of them has a symbol kernel far
larger than the gauge directions, at every covector and in every signature
(the determinant of the relevant blocks vanishes identically). Members whose
kernel is exactly the gauge directions exist, at non-null covectors, but are
not formally self-adjoint. At null covectors every member is degenerate, so
none is elliptic modulo gauge in an indefinite signature. The draft asserts
both that its equation is the variation of its action and that the equation
carries an elliptic complex in Euclidean signature (both passages quoted with
line numbers in STUDY.md); for operators of this shape the two are
incompatible at the level of the principal symbol. Whether the draft's
complex, with the group-valued field included, has exactly this symbol is not
settled.

## Part 3: the cubic coefficient of Phase655 (CORRECTION TO AN EARLIER STUDY)

Phase655 used twice the transgression value of the cubic coefficient. The
draft prints the term in two notations; only the transgression value is
consistent with its own variation formula and with its comparison at
eq. 12.4. Rerun here with Phase655's sources linked read-only, at both
values:

- UNCHANGED: the vanishing of the potential on the chiral background; that
  flat space is forced there; the healthy set (chirally projected members);
  the on-shell and off-shell kernel dimensions; the null-cone structure in
  the named cases.
- CHANGED: the background coefficient and the coefficient of the
  Einstein-type term, each recorded as kappa/16 in Phase655, are kappa/8 at
  the transgression value. Shell values of non-chiral members move, and one
  shell disappears.
- NOT RECOMPUTED: Phase655's full 512-sector analysis, its 1114-case scan and
  its controls.

Phase655's recorded outputs are left as they are; this document and the
Phase655 implementation addendum carry the correction.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
