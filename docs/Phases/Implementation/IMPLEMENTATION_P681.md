# Phase681 implementation: small-constant critical point fluctuation audit

Study root: `studies/phase681_small_constant_critical_point_fluctuation_audit_001`.
Recorded terminal:
`small-constant-critical-point-fluctuation-audit-complete-no-sector-passes-at-any-certified-critical-point-examined`.
OUR analysis. No statement about nature, no comparison with observation.
Written directly as a recorded study by a delegated agent on 2026-12-14, with
predictions fixed beforehand and earlier results reproduced as controls; rerun
by the main session (14 of 14 checks). No second derivation and no independent
verification.

## Purpose

The independent verification of Phase680 showed that at every value of the
constant examined so far the inertias of the mass form were those of the
pairing alone, so the pre-fixed criteria had only been asked where the answer
was forced. The author's lecture equation carries no free constant, which
puts the constant at order one in fibre units. This phase asks the question
there, at the values 5, 1 and 0, for four members of the anticommutator-type
family (proportions 0, 1/2, 2, 3).

## Recorded result

- 320 certified, pairwise different critical points: 61 / 48 / 36 for the
  plain member at the three values, and between 23 and 34 for each of the
  other members at the values 1 and 0. Phase679's stored points are all
  re-certified. These are LOWER BOUNDS: every converged start of the
  additional search gave a new point.
- Filter (short proof in the study text): given regularity and two
  non-singularities, three of the criteria hold jointly exactly when the
  index of the dynamical part of a closed block is definite.
- Uniform (dilation) sector, certified at the true points: none of the 1280
  blocks has a definite index; the smallest minority count is 8, so nothing
  is near. Every point has non-real exponent squares (exact at the working
  centre).
- Base-momentum sector at four points (three chosen by the pre-fixed rule,
  one added afterwards so that both sign classes are represented): all 32
  inertia pairs certified, no finite singular point, index mixed in all 32
  sector-sides. The inertia of the mass form equals the pairing's in only 2
  of 32, so here the inertias are properties of the critical points.
  Exponents are FLOATING POINT ONLY (a labelled side note): a mixture of
  complex, real and a few purely imaginary values in every sector.
- Thresholds of the constant above which the inertia is forced (largest real
  root of the mass pencil): exact on the uniform blocks at zero displacement
  (6, the square root of 40, 12.447189, 6.870541 for the plain member), and
  the earlier large-constant points all lie above their own thresholds on
  those blocks. On the base-momentum sectors only floating-point values with
  certified lower bounds exist. For the plain member the sharp threshold
  (about 4) and the spectral radius (21 to 28.5) differ; the verifier's
  "automatic" at Phase680's lowest value of the constant holds only in the
  sharper form and only through the zero-displacement value.
- Exact relation at zero displacement on the uniform blocks: the mass pencil
  of a member is that of the plain member with its variable rescaled by the
  square root of one minus the squared proportion, including across the
  dividing case (a quarter turn of the root set). No equivalence of the
  non-linear problems is claimed.

## Reading

In the regime where the background matters, no sector passing the pre-fixed
criteria was found among the certified critical points examined. This is NOT
a proof that none exists: the point lists are far from exhausted, only four
points were taken through the base-momentum stage, and exact exponents there
are out of reach within the limits.

## Departures from the pre-run file (all listed in the study text, section 8)

The plain Newton search failed and was replaced by a damped one; the first
uniform-sector stage was too slow and uncertified and was rewritten; working
centres for the base-momentum certificates were refined; the fourth
base-momentum point and the additional search for the plain member are scope
changes made after seeing results; several checks assert values first seen
in diagnostic runs.

## Not done

Exact base-momentum exponents; more base-momentum points; certified upper
thresholds there; fields with little-group spin; the other Clifford sign;
exhaustive point lists; critical points outside the stable subspace;
independent verification.

## Independent verification (2026-12-14)

A separate agent re-derived the load-bearing claims without reading this
study's source (scripts under `independent_verification/`; it reused the
geometry scripts recorded with earlier, separately re-derived studies and
inherited the member tables, which it validated entrywise against a
table-free matrix route for three of the four members). No numerical
disagreement. Its findings take precedence where they differ:

- THE FILTER IS CONFIRMED in both directions by an independent proof; 360
  small trial pencils in high precision gave no counterexample. One caveat:
  the converse needs both clauses of the flux criterion (definite on each
  eigenspace and one sign); a per-eigenvector sign test could be fooled on a
  degenerate eigenspace. The verdicts here use inertias only and are not
  affected. At two points the four blocks do not split into smaller closed
  sectors (floating point).
- BLOCKS CONFIRMED BY TWO ROUTES at four small-constant points (exact at a
  rational point within about 1e-48 of the zero; and a floating-point route
  that does not use the tables): inertias, kernel inertias, index and root
  counts agree with the recorded output. All 79 stored starting points agree
  in floating point. The carry to the true point was not redone.
- THRESHOLDS CONFIRMED exactly, all sixteen values, and the member relation
  coefficient by coefficient (also between the proportions 3 and 0). Wording
  slip in the study text: coefficients of odd co-degree vanish for every
  member, not only across the dividing case. In floating point the relation
  holds at six further proportions; the thresholds collapse to zero at the
  dividing case.
- THE SAMPLE IS NEGLIGIBLE. A further 16,030 search starts for the plain
  member gave 1,595 new critical points, none in the study's list and none
  found twice: the critical sets are very large. None of their 6,380 blocks
  is definite and the smallest minority count is again 8. The index is
  concentrated near half (a definite block lies 8 to 12 sample standard
  deviations away), so a random search could not find a definite block even
  if rare special ones existed. "None among 320" is correct as worded and
  carries little weight as evidence of absence.
- ONE STATEMENT DOES NOT GENERALISE. "The inertia differs from the pairing's
  at every point" is true of the study's sample only: at the value 5 of the
  constant, 6 of 376 further points have the pairing's inertia on all four
  blocks (exact recheck).
- NOT NOTED BY THE STUDY: at zero constant the grade involution maps
  critical points to critical points with opposite action density and
  reversed index (floating point).

Not checked by the verifier: the point certificates and their separation;
the study's own-search points; non-plain members away from zero
displacement; everything about the base-momentum sectors; the
large-constant table; the two-sided bounds to the true points.
