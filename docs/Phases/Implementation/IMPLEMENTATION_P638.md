# Phase638 implementation: four-dimensional chiral content completion search

Study root: `studies/phase638_four_dimensional_chiral_content_completion_search_001`.
Recorded terminal:
`search-completed-every-selection-four-dimensionally-anomaly-free-anomalies-select-nothing-three-families-only-by-splitting-the-832-invariant-kinetic-term-indefinite`.
This is a COMPLETION study: our construction in the spirit of the draft, not the
author's theory and not a test of the printed equations. Exit 0 means the study
completed; "this completion fails" is a result. Exact arithmetic only.
Predictions were written before the run (`predictions_before_run.txt`). Written
by a delegated agent on 2026-12-09 and rerun by the main session; no independent
line-by-line review.

## Purpose

Tests the repair "take a chiral selection of the draft's fermion pieces as
fields on four-dimensional spacetime and require four-dimensional consistency".

## Recorded result (37 checks, all pass; eleven hand-derived predictions held)

- All 64 + 64 + 1024 selections are anomaly-free in four dimensions under every
  spin-3/2 weighting, including the larger-group conditions. Anomalies therefore
  select nothing.
- With whole 14D-irreducible pieces only up to two families occur. Exactly three
  spin-1/2 families with all else vector-like occurs only by splitting the
  irreducible 832-type piece, and the third family then has the same labels as
  the other two.
- NEGATIVE: every kinetic term invariant under the internal Spin(6,4) is
  indefinite; the internal form on the 16 has signature (8,8), with weak doublets
  one sign and weak singlets the other. A positive-definite kinetic form exists
  but is invariant only under the compact part: it breaks all 24 non-compact
  internal generators.
- One real half-spinor has no invariant kinetic term; a complex one does.

## Limits

No mechanism producing any selection is supplied. Spin-3/2 anomaly weights and
the consistency problems of charged spin-3/2 matter are recalled, not derived.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
