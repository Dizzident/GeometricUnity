# Phase679 implementation: anticommutator action critical point audit

Study root: `studies/phase679_anticommutator_action_critical_point_audit_001`.
Recorded terminal:
`anticommutator-action-critical-point-audit-complete-critical-points-exist-for-every-constant-differ-from-printed-equation-no-sector-passes-prefixed-criteria`.
OUR analysis. No statement about nature, no comparison with observation.
History: Phase677 showed that the requirements the author states are
consistent with the two-dimensional anticommutator-type family, and Phase672
had left the fluctuations about that family's solutions undone. Explored in
Python outside the repo on 2026-12-14 and re-implemented here by a separate
delegated agent with its own certificates; no exact result differs. Rerun by
the main session.

## Two theories

For this operator the draft's printed displacement equation is not the
Euler-Lagrange equation of its own action (Phase632). The study treats both:
the printed equation (Phase671) and the critical points of the action with
its true gradient.

## Recorded result (34 checks, all pass)

- The true gradient has the same source and linear part as the printed
  equation and differs from it by a purely quadratic map.
- The symmetry group is not unimodular, with two consequences that correct
  the main session's commissioning brief: the Hessian restricted to invariant
  configurations is not symmetric for the invariant pairing (it differs by an
  explicit term along the trace axis and becomes symmetric at a shifted
  weight); and the principle of symmetric criticality FAILS here (the
  gradient of the restricted functional is not the restricted gradient).
  Equivariance still makes the vanishing of the true gradient on invariants
  the full equation. The formal self-adjointness of the first-order operator
  was recomputed from the homogeneous-space structure and confirmed.
- EXISTENCE (certified with this study's own certificates): for the plain
  anticommutator type a critical point exists for EVERY real value of the
  constant; unique in an explicit box for large magnitude; many further
  certified isolated critical points at sampled values (70, 53, 31, 26 and 22
  at five values; lower bounds). Stabiliser: the Lorentz algebra only
  (certified). The behaviour of the perturbative curve near one value of the
  constant (about 7.913) is unresolved.
- The critical points agree with the printed equation's solutions through
  third order in the inverse constant and separate at fourth order.
- FLUCTUATIONS: in the exactly reducible sector there are 120 exponents in
  four blocks; the Krein-type index is mixed in every block at every critical
  point examined (certified at the true critical points). No sector passes
  the pre-fixed criteria. On the perturbative branch at a large constant all
  exponents are of oscillatory type; non-real exponents appear at smaller
  values (counts exact at nearby centres only).
- Frozen pencil on the full fluctuation space, at the leading-order
  background only: every direction in the symbol kernel is auxiliary (exact);
  exact shell polynomials on every block give 166 and 182 distinct shells in
  the two covector classes, all real and on one side of the cone.
- FAMILY: at proportions 1/2 and 2 critical points also exist on certified
  ranges. Neither existence nor the criteria select a proportion: none
  passes. Inferred from the two sampled values: the sign of one minus the
  squared proportion sets the side of the cone, with the chirally projected
  members as the dividing case.

## Corrections made by the port to the exploration

Two floating-point counts: the number of distinct frozen shells (166 and 182,
not 144 and 158: a rounding-grid artefact) and a defect count for the
linearised printed equation.

## Reading

The operator family that the author's stated requirements point to has
solutions on the literal background, and content propagates around them, but
with both signs in every block. The positivity problem is not escaped.

## Not done

The frozen pencil at a true critical point (leading-order background only);
the base-momentum sector for this operator; the classification of the point
near 7.913; the frozen pencil for the other proportions.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Addendum (2026-12-14, from the verification of Phase680)

The members of the family with proportions r and minus r are exactly
equivalent (an explicit pairing-preserving rescaling of the odd charge
components maps one to the other, critical points included). The family
depends on the proportion only through one minus its square, which is
consistent with the inference recorded above that the sign of that quantity
sets the side of the cone.
