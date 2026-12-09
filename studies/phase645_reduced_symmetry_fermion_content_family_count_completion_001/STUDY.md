# Phase645 - Reduced-Symmetry Fermion Content and the Family Count

## Status of this study

This is **our construction "in the spirit of" the April 2021 draft. It is not
the author's theory.** The draft's fermion fields are `nu` in `Omega^0 (x) S`
and `zeta` in `Omega^1 (x) S` on a 14-dimensional space. Our completion
(phases 637-644) reduces the symmetry by hand to Lorentz `Spin(1,3)` times
internal `Spin(6,4)` (dressed to its compact part `k = so(6)+so(4)`), with
fields on four-dimensional spacetime, and uses the five-form vacuum `v0` of
phase641 (stabiliser `h = su(3)+su(2)+u(1)`). This phase is representation
bookkeeping on that construction: which multiplets one chiral half of the
draft's fermion fields contains, and which of them invariant bilinears can
pair.

**Claim boundary.** No dynamics, no operator, no spectrum. No quantity is in
physical units, nothing is compared with a measured value in the program or
its outputs, and no relation is a validated prediction.
`promotedPhysicalMassClaimCount = 0`. Exact integer arithmetic only.

Evidence tags: **proved** (short argument from computed ingredients),
**computed** (exact, in this phase), **recalled**, **inferred**,
**unresolved**.

## Conventions (phase629 / phase638)

- Weights of `so(14,C)`, indices 0..4 internal, 5,6 Lorentz.
  `S+ = (L;16) + (R;16bar)`, `S- = (L;16bar) + (R;16)`; `L = (1/2,0)`,
  left-handed means `j1 > j2`; "16" = internal half-spinor with an even number
  of minus signs. `n = 6Y`.
- Real-carrier counting: one left-handed multiplet per conjugate pair.
- Half A = `{nu+, zeta-}` (`nu` in `S+`, `zeta` in `Omega^1 (x) S-`); half B =
  `{nu-, zeta+}`.
- The one-form index splits as 4 tangent + 10 normal: `zeta_mu`, `zeta_n`.
- Explicit model: phase635 `Cl(7,7)` on `R^128`, split as in phase638 (time
  `e6`, space `f4,f5,f6`, normal `e0..e5`, `f0..f3`), `C = e0...e6`.
- Multiplicities: Weyl alternating-sum formula over products of `D_m` Weyl
  groups (`Weights.cs`), every decomposition checked against the dimension
  total; Standard Model content through phase629's `Algebra.cs` (linked
  read-only) with character reconstruction.

## 1. The family count (Q1)

**Theorem (proved from computed multiplicities; computed for n = 2, 6, 10,
14).** Take a spinor and a spinor-valued one-form in `D = 4 + n` dimensions,
of opposite chirality, and reduce to `Spin(1,3) x Spin(n)` (any signature;
`n/2` odd so that the internal half-spinor `Delta` is complex). One chiral
half then contains exactly

```
N_fam = 3 = 1 + 1 + 1
```

left-handed spin-1/2 copies of `Delta`, all of the same handedness, and no
left-handed spin-1/2 copy of the conjugate:

| origin | field component | multiplet |
|---|---|---|
| 0-form | `nu+` | `(L; Delta)` |
| tangent trace | `zeta_mu = gamma_mu chi` (4D gamma-trace of the vector-spinor) | `(L; Delta)` |
| normal trace | `zeta_n = Gamma_n chi'` (internal gamma-trace of the `n` spinors) | `(L; Delta)` |

Reason: `(1/2,1/2) (x) (0,1/2) = (1/2,0) + (1/2,1)` and
`V_n (x) Delta' = Delta + (irreducible traceless part)`, each containing the
basic piece exactly once; the 0-form contributes one more.

**The number does not depend on `n`.** Identical code gives 3 = 1 + 1 + 1 for
internal dimension 2, 6, 10 and 14. **The count comes from the field content
(form degrees 0 and 1), not from the number 14** and not from the internal
group. A spinor-valued `k`-form contributes `min(k,4) + 1` (computed: 1, 2,
3, 4 for `k = 0..3`), so a 0+1+2-form content would give 6 and 0+1+2+3 would
give 10. Any theory with a spinor and a vector-spinor above four dimensions
has this "three" once it is reduced this way; it is not distinctive of the
draft beyond its choice of field content. For `n = 8` the multiplicity is
also 3 but the internal half-spinors are self-conjugate, so there is no
chirality to speak of.

**Sector list of half A for n = 10 (computed).** 960 = 64 + 896.

| piece | Lorentz | internal | mult |
|---|---|---|---|
| `nu+` | (1/2,0) | 16 | 1 |
| `zeta_mu` (256) | (1/2,0) | 16 | 1 |
| | (1,1/2) spin 3/2 | 16bar | 1 |
| `zeta_n` (640) | (1/2,0) | 16 | 1 |
| | (1/2,0) | 144bar | 1 |

plus the right-handed conjugate of each row. The main session's reading of
the phase638 tables is **confirmed**.

**Relation to phase638's names (computed, explicit Clifford algebra).** With
`T: chi -> zeta_mu = gamma_mu chi`, `N: chi -> zeta_n = Gamma_n chi`:
the 14D gamma-trace is `4 chi` on `T` and `10 chi` on `N`;
`gammaTrace(zeta-) = G = T + N` (trace 14) and `F = 5T - 2N` (trace 0; in
general `n T - 4 N`) is the spin-1/2 16 inside the 832. `G` and `F` are
orthogonal for the invariant pairing and for the positive form (Gram
weights 4 and 10). `T`, `N`, `F` intertwine exactly the 51 generators of
`so(1,3)+so(6,4)` and none of the 40 mixed ones; `G` intertwines all 91.

## 2. Handedness (computed)

`nu+`, `T` and `N` are three equivariant copies of the **one** module `S+`,
so they have the same handedness and the same internal representation. Their
left-handed internal weight multisets are identical, hence identical signed
Standard Model content in all 8 phase629 naming conventions:
`(3,2)_1 + (3bar,1)_-4 + (3bar,1)_2 + (1,2)_-3 + (1,1)_6 + (1,1)_0`.
**Three families, not two families plus a mirror.** Half B is the exact
conjugate: three mirror families, a `(1,1/2;16)` and a `(1/2,0;144)`.

## 3. What accompanies them in half A (computed)

- **Spin 3/2 (`Q-`)**: `(1,1/2; 16bar)`: an **anti-family** at spin 3/2.
- **`Z-`**: one irreducible 144bar (traceless part of `10 (x) 16bar`). Under
  `k`: `(4;2,1) + (4bar;1,2) + (20bar;2,1) + (20;1,2) + (4bar;3,2) + (4;2,3)`;
  it contains a `k`-level copy of the family representation. Under `h`:
  34 states are vector-like inside the 144bar itself (`(8,1)_0`, `(1,3)_0`,
  `(1,1)_0`, and one pair each of `(3,2)_-5`, `(3bar,1)_2`, `(1,2)_-3` with
  its conjugate); **110 states are chiral under the Standard Model algebra**:
  family-type excess (3,2,1,1,1) for
  `(3,2)_1, (3bar,1)_-4, (3bar,1)_2, (1,2)_-3, (1,1)_6` plus colour octets,
  sextets, weak triplets and unusual-charge triplets and doublets. Full table:
  `zSectorStandardModelContent` in the output.

## 4. Lifting the partners (Q2)

Lorentz: scalar bilinears are diagonal in spin (computed); the spin-3/2
sector pairs only with a spin-3/2 sector. Pairing table (computed; singlets
of the full internal algebra / of `k` / of `h`; `v0`-linear = copies of
`(10;1,3)` or its conjugate, the `k`-irreducibles that carry `v0`):

| pair | full | k | h | v0-linear | doublets |
|---|---|---|---|---|---|
| 16 x 16, symmetric | 0 | 0 | 1 `[N,N]` | 1 | 2+2 |
| 16 x 16, antisymmetric | 0 | 0 | 0 | 0 | 2+2 |
| 16 x Z- | 0 | 0 | 3 | 3 | 12+12 |
| 16 x mirror 16bar | 1 | 2 | 6 | 0 | 1+1 |
| 16 x Z+ | 0 | **2** | 11 | 0 | 4+4 |
| Z- x Z-, symmetric | 0 | 0 | 8 | 8 | 21+21 |
| Z- x mirror 16bar | 0 | 2 | 11 | 0 | 4+4 |
| Z- x Z+ | 1 | 6 | 40 | 0 | 17+17 |
| Q- x Q-, symmetric | 0 | 0 | 1 | 1 | 2+2 |
| Q- x Q+ | 1 | 2 | 6 | 0 | 1+1 |

Maximal rank (generic invariant mass form: complex pair `m x mbar` block,
real `m(m+1)/2`, pseudoreal `m(m-1)/2`; the predicted number of terms equals
the exact singlet count in the symmetric square in every case - computed):

- **(b) Half A alone.** `k`-invariant bare terms pair **nothing**.
  `h`-invariant terms (generic, i.e. everything `v0` can induce at any order
  without breaking the electroweak symmetry) pair 37 of 192 spin-1/2 states
  and 1 of 16 spin-3/2 states. Unpaired: 155 spin-1/2 states with family-type
  index (6,5,4,4,4) plus exotics, and 15 spin-3/2 states. **Half A alone
  cannot be reduced to three families by electroweak-preserving terms**; the
  remainder is chiral under `h`.
- **(c) Minimal addition from half B.** Of the 32 subsets of
  `{nu-, tangentTrace+, normalTrace+, Z+, Q+}` added to half A, **exactly
  one, `{Z+, Q+}`**, leaves exactly three families and nothing else. Then
  terms invariant under the full internal algebra already pair `Z-` with `Z+`
  (288 states) and `Q-` with `Q+` (32 states); `k` leaves
  `3 x [(4;2,1)+(4bar;1,2)]`; `h` leaves 45 states = three families, the
  three neutral singlets being paired through the single `[N,N]` channel,
  linear in `v0`. Light content: **three families with heavy neutral
  singlets, and nothing else** (in the counting sense; **inferred** for the
  claim that `v0` actually induces generic `h`-invariant terms).
- **Refuted expectation.** "No electroweak-preserving bilinear pairs any of
  the three families" is **false** once the symmetry is only `k`:
  `16 x Z+` has 2 `k`-singlets (none under the full internal algebra), and
  `16 x Z-` has 3 `v0`-linear channels. The three *origin sectors* are not
  protected; only the **index 3** is. The light families are in general
  mixtures of the origin sectors with the family-like `k`-submultiplet of
  `Z-`. If the bare terms respect the full internal algebra the origin
  sectors themselves stay unpaired.
- **(d) By hand.** Keeping `Z+` and `Q+` but not `nu-`, `tangentTrace+`,
  `normalTrace+` splits the single field `zeta+` (and splits its
  14D-irreducible 832). **This is a choice made by hand.** The draft offers
  no principle for it and neither does this study. It is the same selection
  phase638 found by index counting; here it is recovered as the unique
  solution of the pairing problem.

## 5. Family structure (computed + proved)

By Schur, the three origin sectors are isomorphic irreducible modules of the
reduced symmetry, so every invariant `16_i 16_j Phi` exists for all nine
`(i,j)`; no internal vector index has to be supplied by the order parameter
(the trace embeddings already absorb it). The only constraint is the
symmetry of the internal form: symmetric family matrix for the vector and
five-form order parameters (6 entries), antisymmetric for the three-form (3).

Stronger test: require the couplings to descend from 14D-covariant bilinears
of `nu` and `zeta` (8 structures) with `Phi` a normal form. The reduction to
family space has **full rank** (6 of 6, 3 of 3, 6 of 6). **No zero and no
fixed ratio is forced. There is no model-specific texture.** For the
five-form `Gamma^n Phi Gamma_n = 0`, so individual structures have zeros,
but not their span. Control: restricted to the three structures that see
`zeta` only through its 14D gamma-trace, the same test reports rank 3 of 6
(two coupled families, `F` decoupled) - the 14D-irreducible reading.

The origin labelling (0-form / tangent trace / normal trace) is not a
symmetry label; kinetic mixing among the three is equally unconstrained.

## Predictions

`predictions_before_run.txt` was written before any code was compiled.
**P1-P11 all held on the first execution** (33/33 checks). They were derived
by hand beforehand, so agreement tests the code against the reasoning rather
than supplying a surprise. The task brief's own expectation that the families
could be shown untouched by every electroweak-preserving bilinear was
predicted false (P9) and is false.

## Recalled context, not a result of this study

It is **recalled** that fields of spin 3/2 carrying gauge charges, without a
local fermionic symmetry of their own, have known consistency problems, and
that the lower-spin components of a vector-spinor are in standard treatments
either removed by such a symmetry or liable to propagate with the wrong sign.
Two of the three families here are exactly such components (the 4D gamma-trace
of `zeta_mu` and the internal gamma-trace of `zeta_n`). It is also recalled
that observation shows a definite number of families with no charged matter
of the exotic types of section 3 at accessible scales; whether the pairing of
section 4 can be arranged with an acceptable hierarchy is a quantitative
question this study does not examine.

## Limitations / unresolved

- Bookkeeping only. Whether the trace components are independent propagating
  spin-1/2 fields with healthy kinetic terms is **unresolved** (phase638's
  positivity flag applies to every sector).
- "Generic `h`-invariant terms are induced by `v0`" is **inferred** (the
  linear channels are counted; higher orders are not constructed). The scales
  of bare terms and of `v0` are free.
- The 14D-covariant structure list is not claimed complete; completeness is
  not needed because the rank is already full.
- The selection `{half A, Z+, Q+}` has no justification (section 4d).
- Not wired into the shared validation surfaces (generator script, traversal
  project, scanner exclusion lists, phase101/phase202, integrity verifier,
  implementation doc); that belongs to a checkpoint by whoever owns them.

## Run

```bash
cd studies/phase645_reduced_symmetry_fermion_content_family_count_completion_001 && dotnet build -c Release
cd ../.. && dotnet run --no-build -c Release --project studies/phase645_reduced_symmetry_fermion_content_family_count_completion_001/Phase645ReducedSymmetryFermionContentFamilyCountCompletion.csproj
```

About one second. Exit 0 when the study completed (2 on an internal check
failure). Outputs:
`output/reduced_symmetry_fermion_content_family_count_completion.json` and
`output/reduced_symmetry_fermion_content_family_count_completion_summary.json`.
The phase638 control reads phase638's summary output (run from the repository
root). Linked read-only: phase629 `Algebra.cs`, phase635 `Clifford.cs`.
