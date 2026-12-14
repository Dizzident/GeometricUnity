# Phase675 implementation: turning value invariance audit

Study root: `studies/phase675_turning_value_invariance_audit_001`.
Recorded terminal:
`turning-value-invariance-audit-complete-turning-values-are-not-invariant-no-threshold-for-a-section-observer`.
OUR analysis. No statement about nature, no comparison with observation, and
nothing here is a property of any particle. History: explored in Python
outside the repo on 2026-12-14 (a first attempt on 2026-12-11 was interrupted
before anything was written), then re-implemented exactly in C# by a separate
delegated agent with no disagreement in any number. Rerun by the main session.

## The idea tested

After Phase674 the only mass-type numbers left in the exact reductions were
"turning values" of the fibre variable (the squared base momentum as measured
by the metric at a point of the fibre), such as 1/32 and 9/32 for the
zero-displacement fermion control. A section observer measures exactly that
variable, so if turning values were well defined the observer would see
thresholds, and ratios of thresholds would be parameter-free numbers of the
literal construction with no operator choice involved.

## Recorded result (27 checks, all pass): the idea fails

- What Phase674 computed under that name is a zero of the frozen matrix in
  one frame, not a change of character of the solutions.
- It is unchanged by a reparametrisation of the fibre coordinate, but:
  (1) it depends on the second exponent, along the scale of the metric: each
  value is a CURVE that sweeps the whole positive axis as that exponent
  varies (exact, on all blocks);
  (2) a scalar change of the unknown function moves it freely;
  (3) a further, flux-preserving change of frame removes every such value on
  every block of this type. That this change of frame preserves the flux
  form was checked exactly here, on all four recorded forms.
- Exact root-type counts on both sides of all thirteen recorded values show
  no change. The clean values are the squared cone exponents divided by
  eight; the invariants behind them are the cone exponents, already recorded
  in Phase674.
- Scalar control, in closed form with the fibre parameter symbolic: the
  solutions are of Bessel type, and the regular solution is positive,
  increasing and convex through its nominal turning value. There is no gap.
- The edge 5/(4L) of Phase666 is a different, well-defined object: the edge
  of the spectrum of one sector, with a closed form in the fibre parameter.
  It is a spectral parameter of that sector, not a value of squared base
  momentum, and at the author's fibre parameter it has the opposite sign.

## Reading

Turning values are not invariant numbers of the construction, and no
threshold for a section observer can be established. In the reduced
equations the only invariant locus is the cone. For anything more the draft
would have to supply a boundary or normalisability condition along the
fibre, a rule selecting the second exponent, and closed sectors.

## Corrections made by the port

One identity quoted by the exploration holds as a matrix identity on three
blocks only (on the others the difference is nilpotent and non-zero). The
port found more places where the root type changes than the exploration
followed; they are bracketed, not exactly located, and are removed by the
same change of frame. A caveat of the port: after the frame change in (3)
the system no longer looks first-kind at the cone; if such frames were
excluded by some principle, points (1) and the exact root-type counts would
still carry the verdict.

## Not done

The commutator-type member; the plain-spinor control as a function of the
fibre parameter.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
