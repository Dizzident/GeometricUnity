# Phase660 implementation: single handedness total space family index audit

Study root: `studies/phase660_single_handedness_total_space_family_index_audit_001`.
Recorded terminal:
`single-handedness-family-index-audit-complete-net-index-nonzero-odd-but-counting-and-assignment-dependent-no-covariant-real-kinetic-term-gravitational-density-uncancelled`.
OUR construction: ONE handedness of spinor on the fourteen-dimensional total
space, a departure from the draft's full spinors. Eleven listed choices. Not
the author's theory, no statement about nature, no comparison with
observation. Exact arithmetic. Predictions written before the run. Written by
a delegated agent on 2026-12-10 and rerun by the main session. NOT
independently verified, apart from a hand check of the net-index table by the
main session.

## Purpose

The Phase657 verification found that the geometry does not force the mirror
half. This study asks whether, with one handedness, the family number becomes
a rigid integer, and whether the construction is consistent.

## Recorded result (34 checks, all pass; 15 of 16 predictions held)

- Machine-checked: one half-spinor restricts to (L;16) + (R;16bar); the
  half-spinors are real and the internal 16 is of complex type, so one REAL
  half-spinor is exactly one Weyl family and one complex half-spinor is two.
- No invariant mass-type bilinear exists on one handedness.
- One real half-spinor has NO kinetic term covariant under the full
  fourteen-dimensional group (the vector sits in the antisymmetric square).
  The minimal covariant content is a complex half-spinor, which doubles every
  count. With only the split symmetry a real half-spinor has a base-derivative
  kinetic term, but the first-order symbol of the real pair is degenerate
  (rank 128 of 960).
- Net index per real field (spin-half 16; 144; spin-three-halves 16):
  zero-form (+1, 0, 0) or (-1, 0, 0); one-form (-2, +1, +1) or (+2, -1, -1).
- Net spin-half family index over the four handedness assignments and two
  countings: -1, +3, -3, +1 (sum) and -3, +1, -1, +3 (one-form minus
  zero-form); complex fields double these. NO integer is independent of
  counting and assignment. Common to all: odd, never zero, and always
  accompanied by net spin-three-halves and 144 sectors of magnitude one that
  cannot be removed.
- The draft's own text supports the sum counting with opposite labels, but
  for full spinors, where the net is zero.
- Gauge cubic and linear traces vanish on all the content. The
  fourteen-dimensional index densities of the two fields are linearly
  independent (from recalled formulas), so they cannot cancel each other;
  their meaning in this signature is unresolved.
- The handedness and the sign of the bosonic chiral projection are not tied
  by anything derived; their relative sign is a further choice.

## Reading

A single handedness does give a non-zero net index, which full spinors cannot.
It does not give a rigid family number: the integer depends on the assignment
and counting, a covariant kinetic term forces doubling, and extra net-chiral
higher-spin and 144 content always comes with it.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
