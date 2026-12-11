# Phase669 implementation: fermion odd extension reading audit

Study root: `studies/phase669_fermion_odd_extension_reading_audit_001`.
Recorded terminal:
`odd-extension-reading-refuted-as-reading-of-printed-draft-algebraic-skeleton-exists`.
OUR test of a reading of the draft. No statement about nature, no comparison
with observation. History: the hypothesis came from an independent reviewing
agent; it was tested in Python outside the repo with the verdict rule
declared before running; a separate agent re-implemented it exactly here with
no disagreement in any number. Rerun by the main session, which also added
the list of checks to the summary output (a reporting change only; no check
or result changed) so that the integrity verifier can pin it.

## The hypothesis

That the draft's spinor zero-form and spinor-valued one-form, together with
its bosonic fields, are a compensator and a connection for an odd extension
of the draft's algebra, with the zero-form spinor a pure compensator.

## Recorded result (75 checks, all pass)

- The graded algebra EXISTS: even part the draft's algebra in its defining
  action on the 128-dimensional spinor, odd part one complex spinor, with the
  odd-odd bracket carrying a trace term (without it the graded Jacobi
  identity fails). No new even generator is needed. With a single real spinor
  the only option has a different even part.
- Document test (92 fragments, each checked at its line): the text permits
  the skeleton but contradicts the compensator half. It treats the zero-form
  spinor as matter giving one family, lists only the ordinary gauge symmetry,
  and states that the relevant theory was not entered into.
- Term-by-term comparison of the literal odd extension of the first-order
  action with the printed fermionic structure: one match, four matches of
  type only, four structural mismatches. Decisive exact statement: the
  printed pattern is invariant under the odd shift only if both of its cross
  blocks vanish.
- The reviewer's supporting computation is REFUTED as stated: the
  contraction whose bosonic expression cancels the leading variation of the
  vector-spinor kinetic term is the one-sided one, not the anticommutator
  type, and no member of the family cancels all terms.
- Conditional on adopting the reading anyway: no massless mode of any spin at
  either background when the draft's constant is non-zero; in a
  four-dimensional analogue the two shells carry opposite norms (sampled).

## Reading

The odd-extension reading is refuted as a reading of the printed draft; the
algebraic skeleton is real. With this, each of the four experiments the
reviewer proposed as a stopping rule has been run (Phases 665 to 669).

## Limits

The port shares the exploration's reading of two partly garbled equations
(9.16 and 10.10); checking them against the original document is the main
residual risk. Several items are sampled, and the health statement rests on a
four-dimensional analogue. One observation (that the printed pattern is
consistent with the zero-form spinor acting as a multiplier) was made after
the fact.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Check against the original document (main session, 2026-12-11)

The main residual risk recorded above was that exploration and port shared a
reading of two equations that are garbled in the text mirror. The main
session downloaded the original PDF from the address in
`docs/Reference/ExperimentReferences/GU-DRAFT-2021.md`, confirmed that its
SHA-256 equals the one recorded there, rendered pages 46 and 49, and read the
two equations directly.

- Eq. 9.16 as printed: the one-form/one-form block has the contraction
  applied to (d_0 + connection block) off the diagonal and the contraction
  applied to a connection block on the diagonal; the one-form/zero-form block
  has (d_0 + connection block) and a bare connection block; the
  zero-form/one-form block has minus the adjoints of these; the
  zero-form/zero-form block is ZERO. The sentence after it says other
  versions exist with a non-trivial map in the lower right quadrant.
- Eq. 10.10 as printed: the only arrow out of the zero-form algebra
  parameters into the one-forms is the pair (one-form spinor, d_A), that is
  the ordinary gauge action; the second constant appears once, in a
  zeroth-order map from the zero-forms to the top-degree spinor forms. The
  draft adds a note that the diagram is carried over from an older version
  and may contain inconsistencies.

This agrees with the reading used in the study in every block relevant to
the comparison (kinetic term with the contraction; minimal coupling;
derivative cross blocks with opposite signs; zero lower-right block; a
zeroth-order second constant; no odd parameter among the symmetries). The
verdict is unchanged. The PDF is not stored in the repo.
