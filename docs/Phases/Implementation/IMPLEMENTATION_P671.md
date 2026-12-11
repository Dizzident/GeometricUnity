# Phase671 implementation: adopted signature homogeneous solution audit

Study root: `studies/phase671_adopted_signature_homogeneous_solution_audit_001`.
Recorded terminal:
`adopted-signature-homogeneous-solution-audit-complete-invariant-solutions-exist-for-every-real-kappa-certified`.
OUR analysis. No statement about nature, no comparison with observation.
History: explored in Python outside the repo on 2026-12-11, then
re-implemented exactly in C# by a separate delegated agent, which found one
disagreement with the exploration (below) and replaced all of its
certificates with its own. Rerun by the main session.

## CORRECTION TO EARLIER RECORDS

Earlier entries (journal and restart prompt, Phases 665 to 670) used the
shorthand "the signature the draft adopts has no symmetric solution". That
is wrong as worded. What Phase665 shows is that the adopted signature has no
Einstein point and hence no MAXIMALLY symmetric solution of that type. This
study shows that solutions of the displacement equation invariant under the
affine group DO exist there, for every real value of the draft's constant.

## Recorded result (25 checks, all pass; main value of the fibre parameter 1/2)

- Invariant configurations: 216 dimensions; the displacement equation is an
  exactly quadratic rational map on them. The smallest subspace stable under
  it that contains the source term has dimension 55.
- Source term: non-zero for the anticommutator-type contraction, with
  different coefficients on the horizontal-plus-trace legs and on the
  traceless fibre legs (the metric is not Einstein here).
- EXISTENCE, certified with exact interval arguments made in this study: the
  small-displacement root is unique in an explicit box for large magnitude of
  the constant, and certified chains of intervals cover the remaining range
  contiguously. With the exact symmetry that exchanges the two signs of the
  constant, a real invariant solution exists for every real value.
- Structure: at the tested solutions with non-zero constant the Jacobian is
  invertible (isolated solutions); at zero constant the corank is exactly 5
  and the kernel is not made of gauge directions; the stabiliser of each
  tested solution is exactly the Lorentz algebra (dimension 6, against 91 at
  the Einstein point of the other signature); the curvature of the displaced
  connection is never flat (proved for non-zero constant).
- Member dependence (exact): for the commutator-type contraction the source
  term vanishes on every Riemann-type curvature, so ZERO displacement solves
  that member for every value of the constant. For the chirally projected
  members there is an exact closed-form solution for every non-zero value.
  Whether the solution "must be displaced" therefore depends on the operator.

## Disagreement with the exploration

The exploration reported one "perturbative branch" continued down to a fold.
It is two distinct certified curves, with disjoint certified balls where both
exist; the quoted fold value is a turning point of neither. Float-only: the
small-displacement curve turns near 8.03 and the other near 7.65. The
existence statement is unaffected because coverage is by other chains.

## Limits

The complete solution set is NOT known: the multi-start search had a low hit
rate and was not ported; solutions outside the 55-dimensional subspace for
non-zero constant are neither found nor excluded. Only three values of the
fibre parameter in the adopted sector are treated. Nothing is known about
what propagates on these solutions. Only the displacement equation is solved
and the metric is fixed.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
