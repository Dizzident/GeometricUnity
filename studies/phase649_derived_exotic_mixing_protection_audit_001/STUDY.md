# Phase649: derived family-exotic mixing and the search for a protecting symmetry

## What this is, and what it is not

This study concerns **our construction in the spirit of the April 2021 draft** (phases 637-647). It is
**not the author's theory**; nothing here is attributed to the draft's author.

Claim boundary: exact representation theory and parameter counting only. No quantity is in physical
units, nothing is compared with any measured value, and nothing here is a validated prediction.
`promotedPhysicalMassClaimCount = 0`.

Evidence tags used below: **proved** (argument holds for all parameter values), **computed** (exact
rational arithmetic in `Program.cs`), **recalled** (taken from an earlier phase or standard fact, not
re-derived), **inferred** (reasoned, not computed), **unresolved**.

## Questions

- Q1. Which bilinears between the three families (nu, T, N, each a 16) and the exotic 144-type blocks
  (Z-, and its added conjugate Z+) do the symmetries actually allow, and is the resulting mixing the
  same for every member of a family (harmless) or member-dependent (harmful)?
- Q2. Is there a symmetry of the construction that forbids the harmful mixing while keeping the family
  couplings and the exotic pairings?

## Method

- Counting: weights (phase645 machinery, linked) for the full internal algebra so(10)-type, the compact
  subalgebra k = so(6)+so(4), and h = su(3)+su(2)+u(1) (stabiliser of the vacuum direction v0), graded
  by the power of v0 a term needs.
- Explicit model: real integer 32x32 Clifford matrices in a weight basis; the 144-type block as 144
  traceless coordinates of vector (x) spinor; invariant bilinears obtained as exact null spaces of the
  invariance equations and matched against the counts and against explicit Clifford words.
- Mass problem: for each member type the light states are the kernel of the heavy bilinear, in graph
  form (family, X family); kinetic Gram matrices 1 + X^dagger G X; Dirac-type matrices at first order in
  the doublet values; light neutral matrix through the whole neutral weight-zero sector. Leading order
  in (doublet value)/(heavy scale) only.
- Predictivity: phase647's rank engine (linked, unmodified). Invariants are written for a
  non-orthonormal light basis (similar matrices built with the Gram matrices), which avoids square
  roots; at the bare level this adapter equals phase647's invariants exactly (control).
- Levels: B (bare pairing only), Kp (k-invariant terms even under the reflection P), K (all k-invariant
  terms), V1 (K plus all terms linear in v0), V2 (all h-invariant terms = everything up to second order
  in v0), each with the bare family-exotic and exotic-exotic doublet couplings off or on ("+Y"), and U
  (undressed theory: bare order-parameter couplings of every sector pair evaluated at v0, couplings tied).
- Scenarios: S2 (complex) and S3 (everything real). 5 rational points per level and scenario; the
  generic rank is the maximum (rank can only drop at special points) and is attained at 3 or more points
  in every case.

## Results

### 1. Allowed bilinears (computed; counts and explicit tensor spaces agree for every entry)

| pair | full internal algebra | k | h | order in v0 |
|---|---|---|---|---|
| family x Z+ | 0 | 2 (1 P-even, 1 P-odd) | 11, all grade 0 | 2 at order 0, 9 more at order 2 |
| family x Z- | 0 | 0 | 3 (grades -1: 1, +1: 2) | all 3 linear; 1 undressed, 2 need the dressing |
| Z- x Z+ | 1 | 6 (3 + 3 under P) | 40 | all by order 2 |
| Z- x Z- and Z+ x Z+ (symmetric) | 0 | 0 | 8 each | all linear |
| family x family (symmetric) | 0 | 0 | 1 ([N,N]) | linear |

No bilinear needs third order. The two k-singlets of family x Z+ come from the 54-type and 210-type
dressings (the sum over the four negative normal directions of chi^T C Gamma_a zeta_a, with and without
the volume element of the negative 4-plane). Standard-doublet channels: 12+12 in family x Z-, 4+4 in
family x Z+ (phase645 reproduced).

The family-like copy of the 16 inside the 144-type block is zeta_a = c_a Gamma_a chi with
(c6, c4) = (2, -3). The bare coupling restricted to it is 2(2 p6 - 3 p4) times the family coupling:
factors -3 (vector doublet), -5 and +5 (the two five-form doublet pieces), 0 (v0 direction). The
family-like part of the exotic block does not couple like a fourth family.

### 2. Member dependence of the mixing (computed; identical at 3 points per level)

Classes of member types with equal light-state overlap matrix:

| level | classes |
|---|---|
| B | no mixing |
| Kp | all eight members equal (harmless) |
| K | (u, d, nu, e) against (uc, dc, ec, N): weak doublets against weak singlets |
| U (undressed, at v0) | (dc, nu, e) mixed with one common matrix; all others unmixed |
| V1 | u,d / uc,ec / dc / nu,e / N |
| V2 | u,d / uc / dc / nu,e / ec / N: all six member types differ |

Answer to Q1: the mixing is member-independent only for the P-even k-level term. The P-odd k-level
term makes it left-right dependent, and member-dependent mixing appears at first order in v0, already
in the undressed theory.

Phase643 matrix relations, in the family-graph basis before normalisation (computed): with the
family-exotic doublet couplings off, the four Dirac-type matrices keep their 2-dimensional span and
symmetry at every order (damage then enters only through the member-dependent normalisation), but the
effective heavy-singlet matrix leaves the span from first order in v0. With those couplings on, the span
is 2 at B+Y, 3 at Kp+Y and K+Y, 4 at U, V1+Y, V2+Y.

### 3. Predictivity (computed; ranks at C / L19 / L20 / L22 / L25)

Observable counts: general class 13 / 19 / 20 / 22 / 25; phase-blind class 12 / 17 / 18 / 18 / 21.

| level | real parameters S2 / S3 | S2 rank | S3 rank |
|---|---|---|---|
| B | 36 / 18 | 13 / 19 / 19 / 19 / 19 | 11 / 12 / 12 / 12 / 12 |
| Kp | 46 / 23 | 13 / 19 / 19 / 19 / 19 | 11 / 12 / 12 / 12 / 12 |
| K | 58 / 29 | 13 / 19 / 20 / 22 / 25 | 12 / 17 / 17 / 17 / 17 |
| V1 | 108 / 54 | 13 / 19 / 20 / 22 / 25 | 12 / 17 / 18 / 18 / 21 |
| V2 | 230 / 115 | 13 / 19 / 20 / 22 / 25 | 12 / 17 / 18 / 18 / 21 |
| B+Y | 60 / 30 | 13 / 19 / 19 / 19 / 19 | 11 / 12 / 12 / 12 / 12 |
| Kp+Y | 70 / 35 | 13 / 19 / 20 / 22 / 25 | 12 / 17 / 18 / 18 / 18 |
| K+Y | 82 / 41 | 13 / 19 / 20 / 22 / 25 | 12 / 17 / 18 / 18 / 21 |
| U | 60 / 30 | 13 / 19 / 20 / 22 / 25 | 12 / 17 / 18 / 18 / 21 |
| V1+Y | 132 / 66 | 13 / 19 / 20 / 22 / 25 | 12 / 17 / 18 / 18 / 21 |
| V2+Y | 254 / 127 | 13 / 19 / 20 / 22 / 25 | 12 / 17 / 18 / 18 / 21 |

Reading:

- B and Kp (mixing alone, member-independent): phase647's relations survive unchanged (S2: 1 at L20,
  3 at L22; S3: 1 / 5 / 6 / 6 against the phase-blind class).
- S2 relations are lost at the k level as soon as the P-odd term is present.
- S3 keeps exactly one relation at L20 and L22 at level K (mixing alone) and none from first order in v0.
- With the family-exotic doublet couplings on, nothing changes without a mixing term (B+Y), and every
  relation is lost with any mixing term, including the member-independent P-even one (Kp+Y).
- The undressed theory at v0 (U) has no relations in either scenario.

Ranks equal to the observable count are generic by the upper bound (proved). The others are maxima over
5 points attained at 3 or more points (computed). The linked point generator draws from 24 small
rationals, so a few special points occur: 5 of 110 points gave a lower rank somewhere and 4 draws with a
singular heavy block were replaced by the next draw; both are recorded per row in the output.

### 4. Symmetry search

Requirements: R1 forbid every family-exotic mass term; R2 three massive families from the family
couplings; R3 exotic pairings Z- Z+ and Q- Q+ allowed; R4 survive the vacuum values. The verdicts are
computed by a selection-rule engine from charge assignments; the assignments themselves are stated by
hand (inferred) from how each candidate acts.

| candidate | verdict |
|---|---|
| (a) centre of the internal spin group; fermion parity | elements of the group already imposed; all 9 family-exotic channels allowed (proved). No. |
| (b) form degree, tangent-index and normal-index gradings | none of the 32 Z2 assignments generated by them gives R1 with R3; N and Z get equal charge, so N x Z+ is as allowed as the pairing (proved). Some force rank-2 textures. No. |
| (c) number of the doubly gamma-traceless part ("exotic number"), opposite sign on the added conjugates | R1-R4 all hold; unbroken by every vacuum value; also forbids all family-exotic doublet couplings; forces no texture zero. But it is imposed, not derived (inferred). Its Z2 part (exotic parity) is the minimal working choice. The same number with a common sign fails R3. |
| (c) fermionic shift symmetry | removes the N (normal shift) and T (tangent shift) families from every non-derivative term: three families become one (proved for the shift-invariance statement; two-family statement for the 14-dimensional shift recalled from phase645). Not a protection. |
| (d) reflection P = r5 r9 | forbids the P-odd k-level terms, leaving member-independent mixing; fails R4: P v0 lies in the mirror k-irreducible, so no element P k fixes v0 (proved); all v0-dependent terms return. Orientation-reversing reflections give reality conditions, not selection rules (inferred); this is a possible origin for the S3 reality assumption, nothing more. |
| (e) central element i; omega4 on the spinor index | i forbids everything including the pairings; omega4 gives charges (+,-,+) on (nu,T,N), a rank-2 texture and no pairings. Partner generators add no constraint (inferred). No. |
| (f) systematic abelian charges | requiring all family couplings and both pairings leaves a 3-dimensional solution space: family number, exotic number, spin-3/2 number. No family-exotic channel is allowed identically on it. Family number works but charges the order parameters and is broken to a parity. Six family-dependent textures exist in the scanned range; all ad hoc. |

Answer to Q2: **no symmetry that arises from the construction protects the relations.** A protecting
symmetry exists (exotic number, or just exotic parity) but has to be added by hand.

### 5. Forced texture

None. The only working symmetries without family-dependent charges force no zero, so the protected
theory is exactly level B: S2 13 / 19 / 19 / 19, S3 11 / 12 / 12 / 12, phase647's numbers, with neither
more nor fewer relations.

### 6. Controls (all pass)

- phase645 counts reproduced by an independent recount: 0 / 2 / 11; 0 / 0 / 3 with 3 linear; 1 / 6 / 40.
- phase647's own Runner on its own scenarios: baseline, common mixing (no rank change), illustrative
  left-right variant (13 / 19 / 20 / 22 and 12 / 17 / 17 / 17) reproduced.
- The explicit 336-state pipeline with exotic terms off reproduces phase647's baseline ranks.
- Invariant adapter equals phase647's invariants exactly at the bare level.
- Toy light-state extraction (M = 3, mu = 4): overlap 9/25 = M^2/(M^2+mu^2).

## Predictions written before the run (`predictions_before_run.txt`)

- Held: P1, P2, P3, P4, P6, P7, P8, P10, P12.
- Refuted in part: P5 (all 11 h-singlets of family x Z+ are at grade 0: 2 + 9 at second order, not
  9 + 2 at nonzero grade); P9 (the undressed theory keeps no S3 relation; one neutral relation was
  predicted to survive).
- Refuted: P11 (with doublet couplings on but no mixing term, exchange of neutral exotic states changes
  nothing: B+Y equals B).
- Not tested: P13 (14-dimensional covariance of the exotic number).

## Limitations and what remains

- Leading order in (doublet value)/(heavy scale); spin-3/2 sectors do not enter the spin-1/2 mass problem.
- Coefficients of independent invariant terms are treated as free parameters; no dynamics fixes them.
- Whether the exotic number can be derived (for instance as a consequence of a 14-dimensional
  structure) is unresolved; P13 was not computed. A hand identity suggests the bare family-exotic
  coupling is a cross term of the same 14-dimensional contraction that supplies family couplings, which
  would make imposing the exotic number costly; this is not established.
- Symmetry-candidate charge assignments are hand-derived; candidates outside the list (a)-(f) were not
  searched beyond the abelian system in (f).
- The S3 relation that survives at level K is generic at 3 of 5 points only.

## Run

```
cd studies/phase649_derived_exotic_mixing_protection_audit_001 && dotnet build -c Release
cd ../.. && dotnet run --no-build -c Release --project studies/phase649_derived_exotic_mixing_protection_audit_001/Phase649DerivedExoticMixingProtectionAudit.csproj
```

About 90 s on 4 cores. Outputs: `output/derived_exotic_mixing_protection_audit.json` and
`output/derived_exotic_mixing_protection_audit_summary.json`. This phase is not yet wired into the
validation surfaces (generator script, traversal, scanners, phase101/202, integrity verifier,
implementation doc); that was outside the scope of this study.
