# Phase657 implementation: fibre-dependent chirality route audit

Study root: `studies/phase657_fibre_dependent_chirality_route_audit_001`.
Recorded terminal: `fibre-dependent-chirality-route-audit-complete-no-well-defined-zero-mode-count`.
An exploration under explicitly listed choices; not the author's theory and no
statement about nature. Exact arithmetic for computed statements; literature
statements are labelled with the source actually read. Predictions were written
before the run. Written by a delegated agent on 2026-12-10 and rerun by the
main session. NOT independently verified.

## Purpose

Phase656 (verified) showed no constant background yields a healthy net-chiral
spectrum, leaving one unexamined escape: fields depending on the fibre
coordinates, where a zero-mode count or fibre topology might give a net index.

## Recorded result (27 checks, all pass; 13 of 13 predictions held)

- Topology (proved): the fibre is diffeomorphic to a three-dimensional real
  projective space times a seven-dimensional flat factor; fundamental group of
  order two; parallelisable; no characteristic number is defined.
- CLOSED for the draft as written (proved, given Phase656): the draft passes to
  four dimensions by pull-back along a section, i.e. restriction. Restriction
  keeps all components, so the content stays self-conjugate and the Phase656
  obstruction applies verbatim. The draft gives no zero-mode, normalisability
  or compactification prescription.
- As a zero-mode count the question is ILL-POSED, not answered "zero": with
  four time-like fibre directions the fibre operator is not elliptic (its
  symbol has half rank on null covectors) and the fibre spinor bundle has no
  invariant positive-definite Hermitian form.
- Rank criterion (quoted from Kassel-Kobayashi 2020, for scalar functions):
  discrete spectrum requires rank G/H = rank K/(K meet H). Computed: 3 versus 1
  for the semisimple part, 4 versus 1 with the centre. Not met. Transfer to
  spinor sections is unresolved.
- Exact localisation models: with a uniform coupling no normalisable zero mode
  exists once any direction is time-like; with a coupling matched to the
  signature a ground mode exists but the kernel is infinite and the count is
  not stable under deformation.
- Reopening would need structure absent from the draft: a positive-definite
  reference metric on the fibre with a confining point-like background, a
  compactifying quotient, or multi-time boundary conditions.

## Limits

The flat model says nothing about the curved fibre's global structure. Several
analytic facts are recalled or read only in extracts and are labelled so in
STUDY.md, which lists the sources consulted. The first run passed 24 of 25 (a
control drew a nilpotent element); disclosed.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Independent verification addendum (2026-12-10)

A separate agent, forbidden to read the study source or to build or run
anything in the repo, re-derived the claims with its own exact code
(`independent_verification/` under the study root). No claim was refuted.
Scope corrections, which take precedence over the text above:

- "Closed" must be read as: the field CONTENT obtained by restriction is
  non-chiral, which the draft itself states. The draft's own chirality claim is
  effective decoupling of the two halves; this study does not address it.
- The rank criterion quoted applies to scalar functions. It is not the
  governing criterion for spinors. Two spinor theorems found in the literature
  (requiring equal complex ranks) do not apply to this fibre, and no
  non-existence theorem for spinors was found. "Ill-posed" stands; "ruled
  out" does not.
- The main session's suggestion that fibre-invariant fields reproduce the
  soldered content was wrong: invariant spinors vanish identically.
- In the covariant ("matched") localisation model the level-graded net
  handedness is plus or minus one for every slope ratio, and the kernel is
  one-dimensional for irrational ratios. The study stated this but
  underweighted it.
- The draft does name a reduction to a maximal compact subgroup (section
  11.4), without a mechanism.

New finding (verifier; partly proved). The fibre alone has explicit
orientation-reversing isometries. The total fourteen-dimensional space carries
a canonical orientation, and every diffeomorphism lifted from the base,
parity included, preserves the fourteen-dimensional handedness; no symmetry
exchanging the two half-spinor bundles was found (isometries not preserving
the fibration: undetermined). So the mirror half comes from the draft's choice
of full spinors, not from the geometry. A single complex half-spinor is
four-dimensionally chiral by standard representation rules (not
machine-checked). Using one is a departure from the draft.

Not checked: the full isometry group of the total space, the (6,4) flat model,
two original papers behind the rank criterion.
