# Phase646 implementation: large unitary algebra role completion

Study root: `studies/phase646_large_unitary_algebra_role_completion_001`.
Recorded terminal:
`lorentz-centraliser-is-gl32c-of-which-only-so64-or-its-complexification-so10c-is-anomaly-free-on-a-chiral-family-all-mixed-blocks-without-positive-form`.
This is a COMPLETION study: our construction in the spirit of the draft, not the
author's theory. Exit 0 means the study completed; a negative verdict is a
result. Exact arithmetic only. Predictions were written before the run
(`predictions_before_run.txt`). Written by a delegated agent on 2026-12-09 and
rerun by the main session; no independent line-by-line review.

## Purpose

Partitions the 16384 dimensions of the draft's unitary algebra according to
whether each part can be a symmetry of the joined four-dimensional construction:
commuting with the Lorentz algebra, admitting a positive dressed form, and
anomaly-free on a chiral family.

## Recorded result (64 checks, all pass)

- The centraliser of the Lorentz algebra is exactly the blocks of tangent degree
  0 and 4: dimension 2048, a real form identified as gl(32,C). Its dressed form
  is positive (inertia (2048,0,0)), so bosonically all of it could be gauged.
- On a chiral family the chirality-preserving half acts as gl(16,C); its cubic
  invariant is non-zero, so gauging it is anomalous. The anomaly-free algebras
  containing so(6,4) are exactly so(6,4) itself (45) and its complexification
  (90, with pseudoscalar generators).
- All blocks of tangent degree 1, 2, 3 (14330 dimensions) admit no positive
  Lorentz-invariant form, and no Lorentz-commuting Cartan involution exists on
  any subalgebra containing the Lorentz algebra (proved). In the first-order
  member they are algebraically determined auxiliaries.
- Partition: Lorentz 6; gaugeable 45 (or 90); duplicates 90; anomalous 844;
  not chirality-preserving 1024; no positive form 14330.

## Limits

The anomaly criterion requires the full complexified cubic invariant to vanish;
with coset-scalar counterterms the answer could enlarge (not analysed). The
pseudoscalar doubling's non-linear action was not jet-tested. Two control
expectations were corrected after the first run; disclosed in STUDY.md.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Independent verification (2026-12-09)

A separate verifier (bitmask blade arithmetic cross-checked by own matrices,
no study source read; scripts in `independent_verification/`) confirmed the
dimension bookkeeping, the Lorentz centraliser and its real form, and the
absence of any positive Lorentz-invariant form on the mixed blocks (with an
explicit sign-reversing certificate). CONFIRMED WITH CORRECTIONS:

- CORRECTION: "the anomaly-free algebras containing so(6,4) are exactly 45 and
  90" is true of the IMAGE acting on a family. Half of the relevant generators
  act as zero on a family; inside the algebra itself anomaly-free subalgebras
  extend to 90 + 512 = 602.
- CORRECTION: of the 844 labelled anomalous, only 422 independent directions
  act anomalously; the other 422 are combinations acting as zero on a family.
- The criterion is the strict complex-linear cubic trace; under a weaker
  criterion more would survive (already marked unresolved).
- The main session's brief to the verifier specified a real trace, which would
  miss an abelian anomaly; the study used the correct complex trace.
