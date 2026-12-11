# Phase655 implementation: soldered displaced background first-order health scan

Study root: `studies/phase655_soldered_displaced_background_first_order_health_scan_001`.
Recorded terminal:
`soldered-displaced-background-health-scan-completed-chiral-flat-branch-einstein-coefficient-kappa-over-16-healthy-set-is-the-chirally-projected-subspace-equivalent-to-plain-gravity-at-quadratic-order`.
An exploration under thirteen explicitly listed choices; not the author's theory
and no statement about nature. No measured value appears anywhere. Exact
arithmetic only. Predictions were written before the run. Written by a
delegated agent on 2026-12-09/10 and rerun in full by the main session (about
22 minutes).

## Purpose

Phase654 found no healthy member of the draft's first-order Lagrangian around
the zero-displacement background and flagged that background as the likely
cause. This study repeats the scan around non-zero displacement backgrounds.

## Recorded result (30 checks, all pass)

- Every solution has vanishing cubic potential (proved from the displacement
  and metric equations together).
- A displacement proportional to the soldering one-form alone has NO non-zero
  solution, in any reading.
- In the full algebra a CHIRAL combination (the soldering one-form times one
  plus-or-minus the volume-type element) is an exact solution on flat space.
  Flat space is forced on that branch. The action then contains an
  Einstein-type term with coefficient kappa/16 for every member, and no
  constant term. The number 1/16 is a normalisation artefact.
- HEALTH: a generic member is unhealthy on that branch. The healthy set is the
  chirally projected subspace (each volume-type coefficient tied to its plain
  partner), effective dimension 7 of 14. There the quadratic theory is exactly
  the linearised Einstein form: one helicity-two excitation and nothing else.
- No content beyond that excitation, no ratios, no rigid number. The seven
  remaining member coefficients are invisible at this order.

## Cross-check

An independent verifier working on Phase654 (own Python, four-dimensional
analogue, no study source read) separately found: no solution for the plain
soldering background; the chiral flat solution with zero potential; the
Einstein-type term on it; and that the simplest member is unhealthy there. The
two derivations did not see each other.

## Limits

- "Chirally projected members are healthy" rests on a sample (77 in a reduced
  setting, 5 in the full algebra); no algebraic mechanism is derived.
- The sign of the Einstein block comes out opposite to the linked control's
  convention and was accepted by the criterion as stated.
- Backgrounds with non-zero curvature were not analysed; 2 of 80 invariant
  one-form backgrounds were used.
- The agent's own predictions of an empty healthy set were refuted, and one
  check was replaced to report the finding (criteria unchanged). Seven
  failures or deviations are disclosed in STUDY.md.
- Quadratic order only.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Independent verification (2026-12-10)

A separate verifier (own exact Python in a four-dimensional analogue; scripts
in `independent_verification/`; read only a few lines of study source for one
definition) CONFIRMED the background statements, the Einstein-type term and
the health of chirally projected members, and found the MECHANISM, upgrading
the sample-based claim:

- Grade the algebra by half the adjoint action of the volume-type element,
  with charges +1, 0, -1. Projected operators have charge +1, the curvature 0,
  the chiral background -1 (the two opposite projectors multiply to zero).
- Hence the displacement block is independent of momentum (it does not
  propagate) and eliminating it contributes nothing: the metric sector is
  exactly the Einstein form.
- The action is linear in the charge +1 part of the displacement at every
  order (the verifier's argument from the charge structure; only the charge
  structure was computed). That part is a Lagrange multiplier: the branch is
  plain gravity because the displacement is constrained away. "Healthy" here
  means non-dynamical, so there is also no new bosonic content.

Caveats: projection is necessary, not sufficient (three projected members are
degenerate, with undetermined fields; generic ones are not). In the full
algebra the non-degeneracy condition still rests on the study's five-member
sample. Uniqueness of the projected set is unproven. The sign of the
Einstein block is a free convention (the action's overall sign stays inside
the family), fixed against scalar and vector controls.

## Correction addendum (2026-12-10, from Phase668)

This study used twice the transgression value of the cubic coefficient
(choice C12). Phase668 reran the chiral-branch computation at both values
with this study's sources linked read-only. Unchanged: the vanishing
potential lemma, forced flatness, the healthy set, the kernel dimensions.
Changed: the two coefficients recorded here as kappa/16 are kappa/8 at the
transgression value, and shell values of non-chiral members move. The full
512-sector analysis and the scan were not recomputed. In addition, Phase665
records that the background connection used here (choices inherited from
Phase654) is not the draft's distinguished connection, so this study is not
an analysis of the draft-literal background. The recorded outputs are left
unchanged.

## Scope addendum (2026-12-11, from Phase672)

Phase672 analyses the chirally projected members on the draft-literal
background in the adopted signature with the total-space metric fixed. There
the displacement is fixed algebraically by the background curvature, nothing
propagates, and the linearised Einstein structure recorded in this study does
not reappear: this study's background lies in the charge component that the
literal equation forces to zero. This study's result is therefore a statement
about the setting it used (a different background connection, the
displacement as a multiplier in an action, and the metric varied), and should
not be quoted as a property of the draft's literal setup.
