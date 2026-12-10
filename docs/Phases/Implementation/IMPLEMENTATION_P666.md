# Phase666 implementation: literal vacuum fluctuation audit

Study root: `studies/phase666_literal_vacuum_fluctuation_audit_001`.
Recorded terminal:
`literal-vacuum-fluctuation-audit-complete-frozen-theory-not-healthy-by-prefixed-criteria`.
OUR analysis of quadratic fluctuations around the Phase665 solution. No
statement about nature, no comparison with observation. History: explored in
Python outside the repo on 2026-12-10 with criteria fixed beforehand, then
re-implemented exactly in C# by a separate delegated agent. Rerun by the main
session. The re-implementation is the only second derivation.

## Recorded result (35 checks, all pass)

- Algebraic part of the fluctuation operator: it preserves Clifford degree
  and acts as a scalar on each of the three components of the one-form space
  in each degree; the full table is computed on all 229376 basis vectors and
  is independent of signature and of the Clifford sign convention. All values
  are rationals.
- Principal symbol: rank 122850 for every covector type; kernel beyond pure
  gradients 90142 (as in the earlier split-signature computation).
- Frozen pencil (exact for the symbol and for parallel modes; otherwise
  leading order in the inverse of the dimensionless background parameter):
  30 simple shells, rational in the coupling parameter, 61425 propagating
  states, 106526 non-propagating directions. NOT HEALTHY by the pre-fixed
  criteria: residues are indefinite on every non-singlet shell at the sampled
  couplings, the generic effect of the six negative directions. No excess
  gauge-type invariance at generic coupling; sixteen tuned couplings with
  extra kernels are tabulated.
- Exactly solved sector on the curved background (modes homogeneous under the
  unimodular affine group): for one Clifford sign convention and a background
  parameter below the positive root of an explicit quartic (about 0.0194) the
  mass form is definite and all sixty roots are oscillatory and semisimple,
  with one sign per parity class (proved). For the other convention unstable
  roots occur (sampled).
- Equation-first reading: same symbol; every shell is a dipole at generic
  coupling.

## Corrections made by the port to the exploration

The exploration's printed count of non-propagating directions was an
undercount (correct figure 106526). "Gauge images are never in the kernel of
the algebraic operator" is false at ten tuned couplings. The dipole statement
fails at one tuned coupling. The identification of the compact-type
subalgebra holds for one sign convention only.

## Limits, stated plainly

Every decisive sign flips with the Clifford sign convention, and which one
the draft intends is unresolved. Only the homogeneous sector is exact. The
reading of one criterion as "oscillatory" in the curved sector was adopted by
the exploration after the fact. The metric is fixed and only the displacement
equation is solved. Modes with non-zero base momentum are not analysed here.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
