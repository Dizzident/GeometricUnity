# Phase647 implementation: completed-model predictivity parameter count audit

Study root: `studies/phase647_completed_model_predictivity_parameter_count_audit_001`.
Recorded terminal: `predictivity-parameter-count-completed`.
A counting audit of OUR completed construction (in the spirit of the draft, not
the author's theory). No measured value appears anywhere in the program, outputs
or study text. Exact ranks over the rationals. Predictions were written before
the run (`predictions_before_run.txt`). Written by a delegated agent on
2026-12-09 and rerun by the main session; no independent line-by-line review.

## Purpose

Decides whether the flavour sector of the completed construction (Phase643) is
predictive in principle: free parameters modulo field redefinitions against the
independent quantities to be described, and the number of relations imposed, by
the generic rank of the map from parameters to basis-independent invariants.

## Recorded result (27 checks, all pass; ten of twelve predictions held)

- Control: completely general matrices give the hand-counted ranks at every
  level, validating the invariant coordinates.
- One coupling matrix: maximally constrained (9 or 10 relations among the 13
  charged-fermion and quark-mixing quantities) but quark mixing is identically
  trivial, so it is not viable.
- Two complex coupling matrices (19 to 21 parameters): NO relation among
  charged-fermion quantities and quark mixing, and none at the
  oscillation-type level of the neutral sector. Its only relations (3, or 1
  with both neutral terms) fix the absolute light neutral scale and the two
  Majorana-type phases.
- Two real coupling matrices (12 or 13 parameters): the only scenario with
  non-trivial mixing that constrains charged-fermion quantities (one relation,
  given explicitly and verified; six in total against the phase-blind class).
  The reality condition is put in by hand.
- Three coupling matrices: not predictive at any level.
- With member-dependent mixing with the exotic block (Phase645) every relation
  of the two-complex-matrix scenario is lost in all variants tried, and the
  real scenario keeps at most one. Those mixing parametrisations are
  illustrative, not derived.

## Limits

Tree level at the symmetry-breaking scale; no scale evolution. Rank counts
equalities only. Non-saturating ranks are computed at three points, not proved
generic. Two checks were restated after the first run; disclosed in STUDY.md.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
