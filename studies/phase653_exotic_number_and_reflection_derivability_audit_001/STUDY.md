# Phase 653: exotic number and reflection symmetry - derivable or imposed?

**Construction.** This is OUR construction "in the spirit of" the April 2021 draft (phases 629-651). It
is not the author's theory, and nothing here is attributed to it.

**Claim boundary.** Exact integer / rational algebra and counting only. No quantity in physical units,
no comparison with any measured value, nothing here is a validated prediction.
`promotedPhysicalMassClaimCount = 0`. The phase is a standalone study and is NOT wired into the
validation surfaces (generator script, traversal, scanners, phase101, phase202, integrity verifier).

**Evidence tags.** proved (hand argument checked by the exact computation), computed (exact computation
at the stated points/members), recalled (taken from an earlier phase or standard representation theory,
not re-derived), inferred (argument, not computed), unresolved.

## Questions

- Q1. Is the exotic-number symmetry of phase649 (or its Z2) derivable - from 14-dimensional spin(7,7)
  covariance of the fermion bilinears, or from kinetic health of the spinor-valued one-form?
- Q2. Is the reflection R already a symmetry of the bosonic action, and do the vacua of phases 641/643
  preserve it?
- Q3. With both imposed, is the theory closed, leaving exactly the real two-matrix form (S-CP / S-CP-1
  of phase648)?

## Answers (final run: 23/23 checks, 14 of 17 predictions held outright)

### Q1: NOT derivable. It is an imposed input.

*14D covariance (computed).* The 14D gamma-trace of the T embedding is 4 chi, of the N embedding
10 chi; only T + N is the 14D trace, and the orthogonal family combination 5T - 2N lies in the
14D-traceless irreducible piece together with Z and Q. The commutant of so(7,7) on vector (x) S- has
dimension 2 (64 + 832). The exotic projector (onto Z + Q), the Z projector and the Q projector commute
with all 51 generators of the reduced algebra and with 0 of the 40 mixed ones. There is no so(7,7)-
invariant bare mass term. For the eight covariant structures of phase645, after removing the
combinations that vanish identically for anticommuting fields, the exotic-conserving combinations number
3 of 6 (degree 1), 1 of 3 (degree 3), 4 of 7 (degree 5); they cut the family couplings to rank 3 of 6 /
1 of 3 / 4 of 6. 14D covariance is in tension with the symmetry; it does not supply it. phase649's
untested P13 holds in degrees 1 and 3 and FAILS in degree 5 (one extra conserving combination).

*Kinetic health (computed on explicit members; the general statement is inferred).* Residue inertia of
the first-order kinetic form on its on-shell space, at three rational null momenta, with the positive
dressed form:

| member | residues (+,-,0) | gauge kernel | healthy | symmetry of the kinetic terms |
|---|---|---|---|---|
| Dirac control (64 comp.) | (32,0,0) | 0 | yes | - |
| Rarita-Schwinger control (256) | (32,0,64) | 64 | yes | - |
| Q alone | (32,0,96) | 64 | NO: 32 zero-norm solutions beyond the gauge kernel | - |
| M-dirac (Dirac terms for all, no gauge invariance) | (448,32,0) | 0 | NO: wrong-sign modes | Z-number |
| M-std (compensator T) | (384,0,64) | 64 | yes; T does not propagate | Z-number; NOT the exotic number |
| M-inv-metric (undressed normal metric) | (256,128,64) | 64 | NO | none |
| M-nu-comp (compensator nu) | (384,0,64) | 64 | yes; nu does not propagate | Z-number |
| M-zf-comp (compensator = family-like part of Z) | (384,0,64) | 64 | yes; nu, T, N all propagate | exotic parity and the number Z +1, Q -1 |
| M-exotic-number (no Q cross term) | (416,0,32) | 0 | NO: non-simple roots | exotic number of phase649 |

- The two-parameter vector-spinor family is healthy exactly on its gauge curve (4 of 5 curve members;
  0 of 14 off the curve).
- The exotic number in phase649's form (Z and Q both charged) is EXCLUDED by kinetic health: Q needs the
  fermionic gauge invariance, whose cross term pairs Q with a compensator of a different charge.
- In every healthy member exactly one family-type K-multiplet of {nu, T, N, family-like part of Z} is
  pure gauge. Three propagating family-type multiplets require the family-like part of Z to be the
  compensator; the compatible symmetry is then the exotic parity or the modified number (Z +1, Q -1).
- Before the reduction the so(7,7)-covariant first-order terms span 3 dimensions and propagate nothing
  (same kernel at null and generic momentum; time density balanced (64,64,832)).
- Kinetic health constrains which exotic symmetry is possible; it selects none and implies none.

### Q2: R is NOT a symmetry of the bosonic action as it stands.

- The four dressed gauge kinetic forms are even under a 6-block reflection (4 + 0); under a 4-block
  reflection 3 + 1 (the two su(2) halves are exchanged). (computed)
- R-odd K-invariant polynomials exist (exact torus integration; control 8 / 0 / 253 reproduced):
  five-form alone 2 of 8 quadratic and 100 of 253 quartic (6-block type; 3 and 116 for the 4-block
  type); with one real vector 3 of 12 and 176 of 419; with two real vectors 4 or 6 of 18 and 294 or
  304 of 686. Imposing R forces all of these coefficients to vanish. (computed)
- Vacua: v0 alone and v0 + one real vector preserve a 6-block R, with no R-odd flat or unstable
  direction beyond the orbit. Every 4-block reflection is broken by v0 (it maps v0 out of its
  K-irreducible). The two-vector point of phase643 BREAKS R spontaneously: phi1.phi2 and a Kaehler-type
  pairing are both nonzero there and have opposite R-parity for every type assignment. The member with
  perpendicular one-forms preserves R: Hessian (260,0,12), R-odd block (129,0,7) with 7 orbit
  directions. (computed; the obstruction is proved)
- R commutes with the sector projectors and anticommutes with J: it inverts the U(1) and commutes with
  the parity. The two symmetries are compatible. (computed)

### Q3: conditionally closed at tree level; what is left is the real two-matrix form.

With a U(1) exotic symmetry and every allowed pairing on (40 Z- Z+ terms), or with the parity only
(+ 8 + 8 same-sector terms), the phase647 rank engine gives at C / L19 / L20 / L22 / L25: complex
13/19/19/19/19, real 11/12/12/12/12 - identical to level B of phase649 and to S-CP. Light states are
pure family states; the four Dirac-type matrices are real symmetric and span 2 dimensions. S-CP: 12
parameters (relations against the phase-blind class 1/5/6/6/9); S-CP-1: 11 parameters (2/6/7/7/10).

**Ledger (main deliverable): 11 hand-made inputs against 1 or 2 relations among charged-fermion
quantities.**

1. one chirality of the one-form spinor as the matter content (recalled)
2. the added conjugate sectors Z+, Q+ (recalled)
3. the positive dressing of the normal directions in the kinetic terms (computed: needed)
4. the kinetic member = which family-type multiplet is the compensator (computed: decides 2 or 3
   propagating family-type multiplets and which exotic symmetry is possible)
5. an exotic symmetry on the non-derivative terms (computed: not derivable)
6. R on the fermion couplings AND on the bosonic action (computed: R-odd bosonic invariants exist)
7. R of the 6-block type (forced once R is wanted)
8. a vacuum member that preserves R (computed: the phase643 point does not)
9. one real vector, or two locked into one complex vector (changes the count by one)
10. which weak doublets are light, and the heavy-singlet term (recalled, not re-derived)
11. v0 in W rather than its mirror (computed)

Counting only: no relation was compared with anything measured.

## Predictions (written before any computation: `predictions_before_run.txt`)

Held: P1, P2, P3, P5, P6 (with a correction: the defect of Q alone is non-simple roots, not wrong-sign
residues), P7, P8, P9, P11, P12, P13, P14, P15, P16. Refuted in part: P4 (degree 5 has one extra
conserving combination), P10 (a member with three healthy family-type multiplets and healthy Q exists;
it conserves the parity / modified number, not the exotic number of phase649 and not the Z-number),
P17 (ledger clause held; "the three-family premise fails kinetic health" is false as stated).

## Failures before the final run

- Part 1, first run: the conserving space came out 5 / 6 / 5 instead of 3 because the eight structures
  are not independent as bilinears of anticommuting fields. Fixed by quotienting by the identically
  vanishing combinations.
- Part 2, first run: 3 of 8 checks. (a) the vector-spinor operator had the overall sign opposite to the
  Dirac terms (control read (0,32,64), M-std (352,32,64)); corrected, both signs are reported in the
  control. (b) the check on the so(7,7)-covariant kinetic terms expected "unhealthy"; they are
  degenerate instead, and the check now states what is observed. (c) the expectation that the Q-only
  operator has wrong-sign residues was wrong (see P6).
- A guard helper rejected valid entries (no effect on any reported number).
- P10 was not rescued: its refutation is reported.

## Limits

- Kinetic health is tested on six explicit members and a 19-point grid, free theory only; "exactly one
  family-type multiplet is pure gauge in every healthy member" is inferred beyond those.
- The consistency of the fermionic gauge invariance with interactions, anomalies and loop corrections
  are not examined. Stability of the closure under corrections is inferred, not computed.
- With compensator T or nu only two family-type multiplets propagate; the count for that two-family
  light theory was not computed (unresolved).
- The statement about the added conjugate sectors (Q+ compensated by the family-like part of Z+) is
  inferred.
- Invariant counting covers the five-form and one or two vectors to quartic order; the three-form
  order parameter, the coset field and derivative couplings are not covered. The epsilon-tensor gauge
  terms are recalled, not computed.

## Run

```
cd studies/phase653_exotic_number_and_reflection_derivability_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase653_exotic_number_and_reflection_derivability_audit_001/Phase653ExoticNumberAndReflectionDerivabilityAudit.csproj
```

About 35 s. Sources of phases 629, 633, 635, 639, 643, 645, 647, 648, 649 are linked read-only. Outputs:
`output/exotic_number_and_reflection_derivability_audit.json` and `..._summary.json`.
