# Phase636 implementation: indefinite form quadratic action inertia audit

Study root: `studies/phase636_indefinite_form_quadratic_action_inertia_audit_001`.
Recorded terminal:
`inertia-audit-complete-wrong-sign-on-shell-modes-in-every-reading`.
Exit 0 means the audit completed; a negative verdict on the draft is a result
carried in the terminal and the checks, not a failure of the phase. Exact
arithmetic only. The audit was written by a delegated agent on 2026-12-09 and
rerun by the main session; the code has not had an independent line-by-line
review.

## Purpose

Exact count of the signs of on-shell modes in the principal part of the draft's
second-order bosonic action, for seven readings of the contraction operator and
for plain Yang-Mills as comparison, on the full u(64,64) space in signature (7,7).

## Criterion and validation

Symbol form M = sigma^T G sigma; on-shell space is its kernel at a null covector;
the residue form on that kernel counts simple characteristic roots and their
signs. Validated before use, in signature (1,3), with hand values recorded first:
compact Yang-Mills definite; non-compact Yang-Mills with the expected wrong-sign
count; linearized gravity indefinite off shell but definite on shell.

## Recorded result (15 checks, all pass; all 4096 blocks, no sampling)

- NEGATIVE: every reading has on-shell modes of both signs, in nearly equal
  numbers. Gauge symmetry removes none.
- For every contraction-operator reading the symbol kernel is far larger than the
  gauge directions (roughly 90,000 to 127,000 extra directions per covector with
  no principal kinetic term).
- Source: in (7,7) the form-index signature alone already gives half and half
  (the Yang-Mills row). In the exact (1,3)/u(2,2) analogue the algebra form is
  the sole source of wrong-sign modes.
- Restricting to the maximal compact subalgebra is not a consistent truncation
  for any contraction-operator reading, removes the boosts of the spin
  connection, and still leaves the residue indefinite.
- Solutions of the first-order equation are saddles of the second-order action.

## Limits

Principal-symbol level at the trivial background. The true dispersion relation
with the lower-order coupling is not computed, and a full constraint analysis
could remove modes this criterion counts. Seven readings, not the whole span.
Rows using non-invariant forms are formal. One probe was added after the first
run and is marked post hoc.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.

## Independent verification (2026-12-09)

A separate verifier (own Python implementation from the written definitions,
no study source read; scripts in `independent_verification/`) reproduced the
principal reading and plain Yang-Mills at every tabulated point, including the
full case, and showed the negative directions are not gauge. CONFIRMED WITH
CAVEATS:

- The tabulated counts are for the lower-order coupling switched off. With it
  on, the shell moves and roots are double; a four-dimensional probe still
  finds both signs but with different counts.
- In the full case plain Yang-Mills with this group already has both signs
  equally, so the count there cannot separately attribute the result to the
  draft's operator.
- Only one of the readings was reproduced. "Every reading" is the study's
  claim, not independently verified.
- A set of kernel directions with no principal kinetic term is unclassified.
