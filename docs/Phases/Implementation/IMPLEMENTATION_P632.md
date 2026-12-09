# Phase632 implementation: Shiab full two-form domain uniqueness audit

Study root: `studies/phase632_shiab_full_two_form_domain_uniqueness_audit_001`.
Recorded terminal:
`full-domain-audit-complete-einstein-member-not-forced-continuous-family-in-span-gauge-perp-dim-4-with-principal-helmholtz-dim-2-cubic-dim-0`.
Exit 0 means the audit completed; a mismatch with the draft is a result carried in
the terminal and the checks, not a failure of the phase. Exact arithmetic only.
The audit was written by a delegated agent on 2026-12-09 and rerun by the main
session; the code has not had an independent line-by-line review.

## Purpose

Extends Phases 591/592 from Riemann-type inputs to the whole fibre of
algebra-valued two-forms (1,490,944 real dimensions, every form degree of the
algebra), for the eq 9.3 operator family: eight bracket readings, tied or untied
first-factor parameters, twenty base operators spanning sixteen dimensions.

## Recorded result (22 checks, all pass; no sampling of the domain)

- Every member annihilates the Cartan components of the input, 1,048,812
  dimensions. This holds for any equivariant map and selects nothing.
- What is kept is member-dependent. Off Riemann-type inputs the canonical member
  is not only a Ricci-and-scalar contraction; no two-term member is surjective.
- NEGATIVE: no nonzero two-term eq 9.3 member satisfies the gauge-perpendicularity
  symbol identity, in any reading. In the sixteen-dimensional span the solutions
  form a four-dimensional space of degree-3 contractions.
- Adding principal-order self-adjointness leaves a two-parameter continuous
  family; adding the cubic-order condition leaves nothing. The Einstein-matching
  member is therefore not forced, and no member of the span passes every
  condition.
- Phase592's chiral conclusion weakens: it follows only from the tied two-term
  restriction on Riemann inputs. On the full domain the chiral member is not
  gauge-perpendicular and has lower rank (167,922 against 229,258).
- Controls: exhaustive Cl(3,3) end to end, Phase591 component results, Phase592
  constraint, Cartan dimensions.

## Limits

Evaluated with the conjugating field at the identity and at principal-symbol
level; lower-order terms are untested. The degree-3 invariant space is not
classified. Ranks are exact at the listed parameter points.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal, the
check counts and the exact set of non-passing checks.
`promotedPhysicalMassClaimCount = 0`.
