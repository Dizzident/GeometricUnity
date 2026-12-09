# Phase643 implementation: electroweak order parameter and bilinear structure completion

Study root: `studies/phase643_electroweak_order_parameter_bilinear_structure_completion_001`.
Recorded terminal:
`construction-complete-electroweak-vacuum-stable-with-su3-u1em-ten-only-coupling-gives-no-quark-mixing-second-matrix-from-five-form-required-colour-triplet-scalars-violate-baryon-number-no-physical-claim`.
This is a COMPLETION study; constructions are ours, in the spirit of the draft, and are not
the author's theory. Exit 0 means the study completed; a negative verdict is a
result. Exact arithmetic only. Predictions were written before the run
(`predictions_before_run.txt`). Written by a delegated agent on 2026-12-09 and
rerun by the main session; no independent line-by-line review.

## Purpose

On top of the Phase641 vacuum, finds the available weak doublets, tests a
charge-preserving vacuum, and derives the exact dimensionless relations among
the fermion bilinears each order parameter induces. Structural relations of a
constructed model only: no physical masses, no comparison with measured values.

## Recorded result (16 checks, all pass; ten of eleven predictions held)

- Doublets occur in form degrees 1, 3, 4 and 5. A real vector gives one complex
  doublet (correction to the brief); two need a complex vector.
- Real vector: every non-zero value leaves su(3)+u(1) with the standard charge
  generator; explicit potential with Hessian inertia (250,0,12), kernel exactly
  the orbit. Complex vector: charge is preserved only for parallel doublets;
  stable for one sign of an alignment coupling, a saddle for the other.
- Lepton-to-quark coefficient ratio, exact: 1 for the vector and for the
  three-form's singlet-type doublet; -3 for the three-form's and five-form's
  adjoint-type doublets. The vector and five-form couplings are symmetric in
  family space, the three-form antisymmetric.
- NEGATIVE for the minimal construction: with the vector alone the up-type and
  down-type matrices are proportional, their commutator is exactly zero, and
  there is no quark mixing. A second matrix is required; the five-form's own
  doublet supplies one, sourced by an invariant quartic for the up-type only
  (the one refuted prediction).
- The neutral sector is exactly congruent to the standard block form with the
  heavy singlet pairing from Phase641 (formula only).
- Single exchange of the broken vector fields changes neither baryon nor lepton
  number; several colour-triplet scalars do change baryon number by one unit.

## Limits

Explicit potential families, not the general potential; stable region unmapped.
One check was restated after the first run to match what is computed; disclosed
in STUDY.md and the output.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
