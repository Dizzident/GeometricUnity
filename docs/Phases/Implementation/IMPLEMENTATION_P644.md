# Phase644 implementation: joined gravity and gauge action consistency completion

Study root: `studies/phase644_joined_gravity_gauge_action_consistency_completion_001`.
Recorded terminal:
`construction-complete-reduced-invariance-member-joins-consistently-at-quadratic-and-cubic-vertex-level-full-spin77-member-blocked-by-its-multiplier-structure`.
This is a COMPLETION study; constructions are ours, in the spirit of the draft, and are not
the author's theory. Exit 0 means the study completed; a negative verdict is a
result. Exact arithmetic only. Predictions were written before the run
(`predictions_before_run.txt`). Written by a delegated agent on 2026-12-09 and
rerun by the main session; no independent line-by-line review.

## Purpose

Joins the first-order gravity sector (Phase637) to the dressed internal gauge
sector (Phase640) in one action with the frame-built metric, and tests it.

## Recorded result (33 checks, all pass; twelve of thirteen predictions held)

- Invariance under finite local Lorentz, finite internal transformations
  including non-compact ones, and coordinate changes at rational jets; controls
  that should fail do fail.
- Flat background: all 260 field expressions vanish; no cross entries between
  gravity and the gauge and coset variables in the 284-variable symbol.
- On-shell residues: null cone (44,0) = 2 + 42, massive shell (72,0); 116 modes
  of one sign. With the undressed form the null cone is (44,48).
- Energy density: exact inertia (270,0,0) on field strengths and (96,0,0) on
  coset components; undressed (126,144,0). The stress tensor is symmetric and
  conserved on the linearized equations.
- Every invariant form on so(1,3) has inertia (3,3) (proved), so the Lorentz
  connection admits no positive curvature-squared term: gravity stays first
  order in this construction.
- NEGATIVE: the fully spin(7,7)-invariant member cannot be joined; its
  multiplier structure forces the internal field strengths to zero.
- Control: the abelian case reproduces the textbook results through the same
  code; a wrong-sign abelian field gives negative energy density.

## Limits

Quadratic level plus the first cubic vertex, around flat space. The five-form
sector and fermions with a dynamical frame are not included. About 16,300 of the
16,384 dimensions of the large unitary algebra, and the spin-3/2 field, have no
role. Seven free coefficients; several structures put in by hand. One check was
revised after the first run; disclosed in STUDY.md.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
