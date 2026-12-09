# Phase638 - Four-Dimensional Chiral Content Completion Search

## Status of this study

This is **our completion attempt "in the spirit of" the April 2021 draft. It is
not the author's theory.** The draft's fermion content is non-chiral
(phase629/634/635). Here we impose, by hand, a chiral *selection* of the
draft's fermion pieces, treat the selected pieces as fields on the
four-dimensional spacetime X, and ask what four-dimensional consistency
allows. Nothing in the draft singles out any selection. No dynamics, masses or
couplings are examined, no statement about any measured quantity is made, and
`promotedPhysicalMassClaimCount = 0`.

Evidence labels used below: **proved** (elementary argument given),
**computed** (exact machine computation in this phase), **recalled**
(standard result quoted from memory, not verified here), **inferred**,
**unresolved**.

## Method (exact arithmetic only)

- Part 1: explicit Cl(7,7) as 14 real signed-permutation matrices on R^128
  (phase635 Fock model). Split used: time = `e6` (square +1), space =
  `f4,f5,f6` (square -1), normal = `e0..e5` (+) and `f0..f3` (-). Hermitian
  forms are Gaussian-integer matrices; signatures are exact inertias obtained
  by rational symmetric congruence (`Kinetic.cs`). No floating point.
- Parts 2-3: phase629 weight conventions and code (`Algebra.cs` linked
  read-only); irreducible content by the Weyl alternating-sum formula,
  validated by character reconstruction; anomaly coefficients as exact
  integers.
- Counting: one left-handed multiplet per conjugate pair of a **real**
  carrier. One real half-spinor = one left-handed 16 = one family with a
  singlet. A complex half-spinor is two of these.

## Part 1 result: kinetic terms and positivity

1. **computed** For both invariant forms and all 14 directions `C gamma_a`
   preserves each half-spinor space and is real antisymmetric. Hence (as in
   phase634 K16) one real half-spinor has no Spin(7,7)-invariant kinetic
   bilinear, while for complex psi in S+ (x) C the form
   `psi^dagger (C gamma^a) d_a psi` exists, is non-vanishing and real up to a
   total derivative as it stands. `C_E` and `C_F` give the same form on S+ up
   to sign.
2. **computed** The Hermitian density `i C gamma_a` has signature (32,32) on
   the 64 complex dimensions for every one of the 14 directions. (**proved**:
   i times a real antisymmetric matrix has a symmetric spectrum.)
3. **computed** Restricted to one four-dimensional chirality, (2,1;16), the
   time-direction density has signature (16,16); on one spin state, i.e. on
   the internal 16 of Spin(6,4), it is **(8,8)**. The two definite blocks are
   the eigenspaces of the so(4) chirality operator, i.e. (4,2,1) and
   (4bar,1,2) under Spin(6) x Spin(4): the weak doublets (3,2), (1,2) have one
   sign and the weak singlets (3bar,1), (3bar,1), (1,1), (1,1) the other. The
   overall sign is free; the relative sign is not.
   (**proved**: a non-compact generator is anti-Hermitian for the invariant
   form, Hermitian for the positive form, and exchanges the two compact
   blocks, which forces opposite signs.)
4. **computed** With invariance reduced to Spin(1,3) x Spin(6,4) one real
   half-spinor does get a kinetic term (`C_E Gamma_4 gamma^mu`, symmetric,
   invariant under exactly the 6 + 45 generators), with the same indefinite
   (32,32) real quadratic form.
5. **computed** The Dirac-type form built with the time generator alone,
   `psi^dagger (i e6 gamma^mu) d_mu psi`, has positive-definite density
   (64,0). Its invariance algebra is so(1,7) + so(6) (43 of 91 generators): it
   keeps Lorentz and the maximal compact so(6) + so(4) (which contains the
   Standard Model algebra) and breaks **all 24** non-compact generators of
   so(6,4).

Consequence, stated squarely: this is the fermionic form of the positivity
problem. Any kinetic term that respects the non-compact internal Spin(6,4)
gives half of every family the wrong sign. A positive kinetic term exists only
if the internal symmetry of the fermion action is the compact subgroup.
**recalled**: a connected non-compact simple group has no non-trivial
finite-dimensional unitary representation, so the same holds for the 144-type
and spin-3/2 pieces (not separately computed). This flag applies to every
selection below.

A second consequence (**inferred** from items 1 and counting): if the
14-dimensionally invariant kinetic term is insisted on, every field is
complex and every family number below is doubled, hence even.

## Part 2 result: the pieces

(n = 6Y; "16" = (3,2)_1 + (3bar,1)_-4 + (3bar,1)_2 + (1,2)_-3 + (1,1)_6 +
(1,1)_0 left-handed; all **computed**.)

| piece | left-handed spin 1/2 | left-handed spin 3/2 (1,1/2) |
|---|---|---|
| nu+ | 16 | - |
| gamma-trace of zeta- (14D) | 16 | - |
| 832- (14D gamma-traceless) | F-: 16; Z-: 144-type, family-type index (3,2,1,1,1) plus unpaired octets, sextets, triplets | Q-: 16bar |
| zeta- tangent (vector-spinor in S-) | 16 (tangent trace) | 16bar |
| zeta- normal (ten spinors in S-) | 16 (normal trace) + the same 144-type | - |

The "+" pieces of zeta and nu- are the conjugates. The four spin-1/2 64s
inside zeta_s (gamma-trace, F, tangent trace, normal trace) are isomorphic;
two are independent. Full multiplet lists are in the output JSON (`pieces`).

## Part 3 result: selections

Three enumerations (each piece absent or present; the conjugate of a piece is
the opposite-sign piece, so "present as its conjugate" is covered):

| set | selections | anomaly-free (every weighting) | chiral |
|---|---|---|---|
| six 14D-irreducible pieces | 64 | 64 | 52 |
| six tangent/normal pieces | 64 | 64 | 56 |
| ten Lorentz x Spin(6,4) sectors | 1024 | 1024 | 944 |

**computed** Every piece, and separately its spin-1/2 and spin-3/2 parts, has
vanishing SU(3)^3, SU(2)^2 U(1), SU(3)^2 U(1), U(1)^3 and gravitational-U(1)
coefficients and even SU(2) global parity; all cubic and linear weight sums of
the rank-5 internal algebra vanish (so the left-right colour-four subalgebra
and the full so(10)-type algebra are anomaly-free too). Reason: each piece is
made of complete internal Spin(6,4) multiplets. Therefore **the
four-dimensional anomaly conditions select nothing**, the spin-3/2 weighting
is immaterial (four weightings carried: 1/1, 3/-21, 5/-19, and spin 3/2
dropped), and no selection needs its spin-3/2 content for cancellation.

Spin-3/2 weights: 3 and -21 are **recalled**; the program rederives them (and
4/-20 for a vector-spinor, 5/-19 for a bare (1,1/2) field) from the
**recalled** index density `A-hat(R) ch(V) ch(F)`. That is a consistency
derivation, not an independent verification; a synthetic control shows the
code does distinguish the weightings.

The only selective requirement is "an integer number k of complete families
with everything else vector-like":

- **14D-irreducible pieces**: complete-family selections have |k| <= 2
  (k=0: 12, |k|=1: 16, |k|=2: 4). **No selection gives three.** The two-family
  selections are {nu+, gamma-trace(zeta-)} (and conjugate), optionally with
  the vector-like pair 832+ + 832-. Any selection with a single 832 has
  unequal family multiplicities, unpaired exotics and a chiral spin-3/2
  16bar; half A = {nu+, zeta-} gives (6,5,4,4,4).
- **Tangent/normal pieces**: no selection gives three spin-1/2 families.
  {nu+, zeta- tangent} gives two spin-1/2 families plus one spin-3/2
  **conjugate** family (16bar) and nothing else. Read as a gauge-type field
  (only the (1,1/2) part physical) it is one family plus a spin-3/2 conjugate
  family.
- **Sectors** (this splits the 832): exactly three spin-1/2 families with
  everything else vector-like and no net spin 3/2 occurs for 4 selections
  (plus 4 conjugates): {nu+, gamma-trace(zeta-), F-} with the pair Q+ + Q-
  and the pair Z+ + Z- each absent or present. None has |k| = 4.
  "Two spin-1/2 families plus a spin-3/2 family of the same handedness" occurs
  (e.g. {nu+, gamma-trace(zeta-), Q+}) but takes its spin-3/2 piece from the
  other half.

The draft's "two true generations plus an imposter" (section 12.10: nu, the
gamma-trace of zeta, and the F piece of the 832):
half A itself is not of that form. Keeping all of half A, the unique selection
that is exactly three families plus vector-like matter is half A plus the Q
and Z sectors of zeta+ without nu-, gamma-trace(zeta+) and F+. That splits the
14D-irreducible 832+ and is not a union of tangent/normal pieces. The third
family then differs from the other two only by where it sits in zeta, not by
its Lorentz x Standard Model labels.

Minimal anomaly-free chiral selection: any single 64 (nu+ alone: one family,
spin 1/2 only).

## Flags

- **recalled** Charged spin-3/2 fields without a local fermionic symmetry of
  their own have known consistency problems. Each row carries `spinFlag`
  ("spin-1/2 only" / vector-like spin 3/2 / chiral spin 3/2).
- Positivity flag of Part 1 applies to every selection.
- Selections are imposed by hand. A selection that splits the 832 is not
  covariant in 14 dimensions.

## Predictions

`predictions_before_run.txt` was written before any code was compiled.
P1-P11 all held on the first run (see `predictions` in the output). They were
derived by hand from representation theory beforehand, so agreement checks the
code against the reasoning rather than supplying an independent surprise.

## Controls

One family alone: anomaly-free, k = 1. Family + conjugate: k = 0. Family with
(1,1)_6 removed and a lone weak doublet: flagged. Half-A index (6,5,4,4,4)
through all three splittings, and its full net index equal to the string
recorded in the phase635 summary. Sector totals 384 / 32 / 104 as in phase635.

## Limitations / unresolved

- Bookkeeping and linear algebra only; no operator, no spectrum.
- The signature of the invariant form on the 144-type and spin-3/2 pieces is
  recalled-theorem level, not computed.
- Whether any mechanism in the draft produces any of these selections is
  **unresolved**; none is exhibited here.
- Not wired into the shared validation surfaces (generator script, traversal
  project, scanner exclusion lists, phase101/phase202, integrity verifier,
  implementation doc); that belongs to a checkpoint by whoever owns them.

## Run

```bash
cd studies/phase638_four_dimensional_chiral_content_completion_search_001 && dotnet build -c Release
cd ../.. && dotnet run --no-build -c Release --project studies/phase638_four_dimensional_chiral_content_completion_search_001/Phase638FourDimensionalChiralContentCompletionSearch.csproj
```

Exit 0 when the study completed (2 on an internal control failure). Outputs:
`output/four_dimensional_chiral_content_completion_search.json` and
`output/four_dimensional_chiral_content_completion_search_summary.json`.
