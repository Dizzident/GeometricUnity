# Phase654 implementation: soldered first-order Lagrangian health scan

Study root: `studies/phase654_soldered_first_order_lagrangian_health_scan_001`.
Recorded terminal:
`soldered-first-order-lagrangian-health-scan-completed-health-region-empty-in-every-reading-no-member-selected`.
An exploration under explicitly listed choices; not the author's theory and no
statement about nature. No measured value appears anywhere. Exact arithmetic
only. Predictions were written before the run (`predictions_before_run.txt`).
Written by a delegated agent on 2026-12-09 and rerun by the main session.

## Purpose

Evaluates the draft's first-order Lagrangian on the soldered branch over
the whole classified operator family, at quadratic order, and asks which
members are healthy. The action is taken as fundamental; the draft's written
field equations are not assumed.

## Recorded result (24 checks, all pass)

- In the two most soldered readings every operator of the family vanishes
  identically on spin-algebra-valued displacement (a parity statement), so
  nothing propagates and the metric fluctuation is undetermined.
- In the wider readings, for every member with non-zero coupling the
  helicity-two part of the metric fluctuation is a non-diagonalisable double
  root; other shells are spacelike or carry residues of both signs.
- The health region is EMPTY in every reading, for every member and parameter
  value scanned. Health selects nothing. The fibre parameter drops out.

## SCOPE LIMIT (decisive)

The scan is around the ZERO-DISPLACEMENT background, which is why there is no
second-order term for the metric fluctuation. A non-zero background
displacement (the draft's own annotation points to one proportional to the
tautological one-form) would make the Lagrangian linear in curvature. That
background was NOT computed, so "empty" is a statement about one background
only. Also unverified: the sign convention behind the spacelike shells, and
coverage of the widest reading.

Not independently verified at the time of recording. Six failures or
redefinitions before the final run are disclosed in STUDY.md.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Independent verification (2026-12-09)

A separate verifier (own Python, exact, four-dimensional analogue, no study
source read) CONFIRMED the parity statement, the absence of a metric-only
quadratic term at zero displacement, and the null-cone structure (kernel
9 = 4 + 2 + 3 chains). Criticisms:

- The two most soldered readings are not what the draft requires: its own
  equations need a displacement of odd algebra degree.
- The double root is the generic behaviour of a curvature-squared form with no
  Einstein-type term; it is an artefact of the zero background.
- "Every finite shell is spacelike" depends on an overall sign convention the
  draft treats as cosmetic.

It also computed non-zero backgrounds; see Phase655, which agrees.
