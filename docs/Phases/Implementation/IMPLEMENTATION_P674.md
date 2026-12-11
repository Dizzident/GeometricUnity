# Phase674 implementation: fermion operator exact reduction audit

Study root: `studies/phase674_fermion_operator_exact_reduction_audit_001`.
Recorded terminal:
`fermion-operator-exact-reduction-audit-complete-no-exact-shell-structure-frozen-ratio-does-not-survive`.
OUR analysis. No statement about nature, no comparison with observation, and
nothing here is a property of any particle. History: explored in Python
outside the repo on 2026-12-11, then re-implemented exactly in C# by a
separate delegated agent with no disagreement in any number. Rerun by the
main session.

## Purpose

Phase673 found mass-type shells of the frozen symbol of the draft's fermionic
operator, with a shell ratio 33 : 35, and recorded that the frozen
approximation is not controlled. This study redoes the problem WITHOUT
freezing, using the exact homogeneity of the background as Phases 667 and 670
did for the other fields.

## Recorded result (36 checks, all pass)

- The reduction is exact: for modes with base momentum the operator acts on
  values through a pencil in the fibre exponent. The connection on the form
  index is forced to be the Levi-Civita one.
- Sector structure: every little-group spin is half-odd, and NO finite closed
  sector exists for half-odd spin (recalled standard argument). Only the
  operator on values, a diagonal block, is computable; every exponent
  statement below is about that block and is not the spectrum of a sector.
- On all three backgrounds (the chirally projected member's exact solution,
  the commutator-type member at zero displacement, and an exact stand-in for
  the anticommutator-type member): the leading matrix is invertible, there is
  no algebraic part, and there is NO finite singular point for any value of
  the constant. The base momentum drops out.
- Control at zero displacement: exponents exact and semisimple, with explicit
  rational values; flux forms exactly neutral.
- Chirally projected member: the characteristic polynomial is a polynomial in
  the inverse square of the constant whose top-weight coefficients are
  binomial multiples of powers of 131616 = 16 (3 x 4005 - 3789). That is the
  only place where the two numbers behind the Phase673 shell appear. The
  exponent matrix is not semisimple. Real turning values exist near the
  frozen value for small values of the constant and are absent for larger
  ones.
- Anticommutator-type stand-in: no real turning value on any block; nothing
  sits at the frozen shell values.

## Reading: Phase673's ratio does not survive

There is no exact mass-shell-type structure for the fermions on the literal
background. Neither the shell ratio 33 : 35 nor the pair 3789 and 4005 appears
in any exponent, singular point or exact factor. The frozen shells are the
principal part of the exact characteristic polynomial and nothing more. This
SUPERSEDES any reading of the Phase673 ratio beyond "a number of the frozen
approximation". The link between the chiral halves found in Phase673 is real;
it does not produce a shell.

## Limits

No health verdict is possible: every flux form is neutral, the diagonal block
is not a sector, and the chiral pencil has Jordan blocks. Every true sector
is infinite-dimensional and out of reach, as are the connection problem and
discrete levels. That the operator on values is the diagonal block of the
infinite sectors rests on a hand argument. One cross-check (full determinants
against block products on one side) is modular at one prime. The true
anticommutator-type root was not ported.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
