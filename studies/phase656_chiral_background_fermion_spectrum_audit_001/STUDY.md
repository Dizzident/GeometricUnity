# Phase656 — fermions on the chiral displaced background of the soldered branch: is the massless spectrum net chiral?

**Status of this document.** An exploration of one branch of the April 2021
draft under the explicitly listed choices of section 9. It is not the author's
theory, it is not a prediction, and no number here is compared with any
measurement. Every number is a property of the stated construction at
quadratic order in the fermions on a flat background, in units of the
background coefficient. `promotedPhysicalMassClaimCount = 0`. Not wired into
the generator, traversal, package or integrity surfaces; writes only inside
its own directory.

Labels: **[proved]** short argument given here; **[computed]** exact
computation (sample stated); **[recalled]** from an earlier phase;
**[inferred]**; **[unresolved]**.

Run:

```
cd studies/phase656_chiral_background_fermion_spectrum_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase656_chiral_background_fermion_spectrum_audit_001/Phase656ChiralBackgroundFermionSpectrumAudit.csproj
```

About 42 s on 4 threads; 29/29 checks; terminal status
`chiral-background-fermion-spectrum-audit-complete-no-net-chirality`. Outputs:
`output/chiral_background_fermion_spectrum_audit.json` and `..._summary.json`.
Linked read-only: phase629 `Algebra.cs`, phase633 `Exact.cs`, phase635
`Clifford.cs`, phase645 `Explicit.cs`. The kinetic members of phase653 are
ported verbatim into `Model.cs` (phase653's own classes are tied to one
half-spinor). Own sources: `Arith.cs` (Gaussian-integer elimination,
determinant polynomials by CRT against a rigorous bound, Sturm sequences),
`Model.cs` (field space, word family, kinetic members, symmetry blocks),
`Spectrum.cs` (kernels, helicity classification, residue forms, rest-frame
spectra), `Study.cs`, `Controls.cs`, `Program.cs`.

## 0. Short answer

1. **No.** On the healthy kinetic members of phase653, no member of the
   bilinear family leaves a net-chiral massless spectrum on the background
   `T0 = c theta (1 + s Omega)`: 0 of 123 analyses (generic and special
   members, both signs of s, three kinetic members), 0 of 34 more in a later
   health scan. **[computed]** The reason is counting: the content is
   `R + conjugate(R)` under the Lorentz algebra times any internal subalgebra,
   and the background breaks nothing internal. **[proved for Dirac-type
   kinetic terms; computed otherwise]** (section 5)
2. The chirality of the background shows up only in **which cross pairing** a
   term makes. Every term linear in T0 pairs a multiplet of one half of the
   draft's diagram with a conjugate-type multiplet of the other half; none
   acts inside a half, so the background cannot make one half heavy and leave
   the other light. It couples the halves instead of decoupling them.
   **[computed, all 26 words]**
3. Generic member: the fermionic gauge invariance of the one-form spinor is
   broken and nothing is massless. Draft-literal member: exactly one conjugate
   pair of 16-type multiplets stays massless (vector-like), everything else is
   massive, and one massive 64-mode sector has the **wrong sign** of the time
   form on each of the three kinetic members. **[computed]**
4. A chirally projected term on a single field: in the real-field (Hermitian)
   reading the projector drops out and the term is an ordinary mass; in the
   literal operator reading (barred field independent) it gives no mass at
   all, the mass squared being the product of the two chirality coefficients.
   In neither reading is one chirality gapped. **[computed + proved]**
5. Mass ratios exist but are not outputs: they change with the member of the
   family and with the kinetic member (free relative normalisations).
6. Criterion K1, fixed in advance, did fire on the **unhealthy** reference
   kinetic member (ten single-word members). Scrutiny: zero-norm solutions and
   equal algebraic multiplicities; a non-diagonalisable structure, not a
   spectrum. Reported, not hidden (section 6).

## 1. The draft's fermionic operator

Quoted from the text mirror (glyphs for the one-form field and for the
contraction print as `$` and `}`; written `varpi` and `eth` here).

* Section 9.3: "we can at the classical level take fields nu-bar, zeta-bar,
  nu, zeta on Y to be four distinct fields"; `nu in Omega^0(Y, S)`,
  `zeta in Omega^1(Y, S)`.
* **Eq. 9.16**: a 4 x 4 block operator between `(zeta-bar-, zeta-bar+,
  nu-bar-, nu-bar+)` and `(zeta+, zeta-, nu+, nu-)`, conjugated by
  `rho(epsilon)`. Zeroth-order blocks `varpi_++`, `varpi_--` (with `* eth .`
  in the zeta-zeta quadrant); first-order blocks `d_0 + varpi_+-`,
  `d_0 + varpi_-+`; the nu-nu quadrant is printed as zero, with the remark
  "other versions of the theory exist including one with a non-trivial map in
  the lower right quadrant".
* **Eq. 9.18**: the fermionic variation collected as
  `d_A nu + * eth . d_A zeta` (form degree d-1) and `d_A zeta` (degree d),
  with the bilinears `nu-bar zeta + zeta-bar nu + eth zeta-bar zeta`.
* Chirality (after eq. 11.6): "the full operator depicted decouples
  effectively into two separate Dirac like operators, when there is no vacuum
  expectation value pulling the various sub-fields of [varpi] to values
  significantly above zero. Thus we assert that a non-chiral total theory
  splits at the emergent level into two separate chiral theories". Section
  12.9: the two Weyl halves "are only linked by the scalar curvature term of
  order zero"; "Left handed spinors on Y do not remain exclusively Left
  handed on X".

So the displacement-type field enters the fermion operator through
`d_A = d_0 + (field)` acting on the spinor index, and through the contraction
`eth`. Ambiguities, each kept as a parameter or listed as a choice:

| ambiguity | treatment |
|---|---|
| which representation T acts in | Clifford (left) multiplication on S, T valued in the full algebra (the reading in which phase655's background exists) |
| contraction of the one-form index of T | every contraction with gammas or the metric: the word family below |
| meaning of `* eth . d_A zeta` | parameter; one named member reads it as `Gamma^{abc} T_b zeta_c` |
| nu-nu quadrant | zero in the printed version; the two nu-nu words are kept as the "other versions" |
| the `++/--/+-/-+` labels and the bars | undefined in the damaged text (phase635); not used |
| reality of the fields | two readings: real fields (Hermitian), and barred fields independent (operator) |
| `rho(epsilon)` | epsilon = 1 |

**The word family [computed counts].** Bilinears `left^T C (word) right`,
linear in T, modulo the Clifford relations: nu-nu 2 (`Gamma^a T_a`,
`T_a Gamma^a`); nu-zeta 5; zeta-nu 5; zeta-zeta 14 (6 with one metric
contraction, 2^3 placements of three gammas around T): **26 words**. A
covariant degree-reweighting of T (`X -> Gamma^b X Gamma_b`) maps
`theta (1 + s Omega)` to `-12 theta (1 - s Omega)`; allowing it gives the
**52-word** extended family. On the background, exact rank of the span:

| reading | 26 words | 52 words |
|---|---|---|
| Hermitian (antisymmetrised) | 8 | 10 |
| operator (not symmetrised) | 16 | 20 |

By sector (Hermitian, 26/52): nu-nu 1/1, nu-zeta with zeta-nu 3/4, zeta-zeta
4/5. Every zeta-nu word is minus the transpose of a nu-zeta word (the same
real bilinear). Upper bound from the residual symmetry
`spin(1,3) x spin(6,4)`: 22 real invariant mass-type forms (9 + 9 family, 2
exotic, 2 spin-3/2), a hand count from phase645's multiplicities
**[recalled, not computed here]**.

**Kinetic sector.** The draft's printed first-order terms propagate nothing
(phase653 **[recalled]**). Used instead: phase653's healthy members, extended
verbatim to both half-spinors: **M-std** (Dirac for nu, Rarita-Schwinger for
the tangent components with the trace T as compensator, Dirac with the
dressed positive metric for the normal components; main), **M-nu-comp** (nu
is the compensator) and **M-zf-comp** (the family-like part of the exotic
block is the compensator). On the doubled content each has gauge corank 128
and residue (768, 0, 128), twice phase653's (384, 0, 64). **[computed]**
M-dirac (wrong-sign modes) is kept as an unhealthy reference only.

## 2. Algebra of the background [computed, exact integer matrices]

* Both Spin(7,7)-invariant forms, `C` and `C Omega`, pair S+ with S- only;
  `C` is antisymmetric, `C Omega` symmetric.
* `Gamma^a T0_a = 4 (1 + s Omega)`, `T0_a Gamma^a = 4 (1 - s Omega)`,
  `T0_a T0_b = 0`, `(1/2) ad_Omega T0 = -s T0`.
* A generic member's mass form is annihilated by the tested generators of
  `spin(1,3)` and of `spin(6,4)` (compact and non-compact) and not by mixed
  tangent-normal ones. The kinetic forms are invariant under
  K = spin(6) x spin(4) only. Symmetry of the whole quadratic action: Lorentz
  times K.
* `Omega = -(Fock parity)`; S+ (even states, phase653's convention) is
  `Omega = -1`. Half A = {nu+, zeta-}, half B = {nu-, zeta+}.

## 3. What the projected terms pair

* **nu-nu [proved + computed].** `nu^T C (a (1 + s Omega) + b (1 - s Omega)) nu`:
  for anticommuting real fields only the antisymmetric structure survives, so
  the two words are equal after antisymmetrisation and the term is
  `(a + b) nu^T C nu`, a Dirac-type mass pairing nu+ with nu-. The projector
  drops out.
* **nu-zeta [computed].** Here the projector survives: for s = +1 the words
  with the projector on one side pair nu- (B) with the traces of zeta- (A),
  the others pair nu+ (A) with the traces of zeta+ (B). In four-dimensional
  language each pairs one left-handed 16-type multiplet with one left-handed
  conjugate-type multiplet, i.e. (L;16) of one half with (L;16bar) of the
  other.
* **All 26 words are cross-half [computed; proved by parity]:** the
  background is an odd Clifford element and `C` is odd. A 14-dimensional
  chiral projector correlates 4D chirality with internal chirality; it does
  not separate 4D left from right.

## 4. Spectrum [computed]

Method: 1920 real components; `H(p) = p_mu S^mu + i A` (S symmetric kinetic,
A the antisymmetrised mass form); 64 symmetry blocks of dimension 30 over the
Gaussian rationals; momentum along one axis. Massless modes = kernel at the
null momentum minus the kernel at a spacelike momentum (gauge), split by
class (c6, c4) and helicity. Rest-frame spectrum = roots of
`det(E S^t + i A)` (exact integer polynomials), time form evaluated exactly on
every kernel with rational E^2.

| member (M-std) | gauge corank | massless helicity 1/2 | 3/2 | net chiral |
|---|---|---|---|---|
| no background term | 128 | 704 | 64 | no |
| generic 26-word (5 + 1 at s = -1) | 0 | 0 | 0 | no |
| generic 52-word (5) | 0 | 0 | 0 | no |
| draft-literal, s = +1 and -1 | 0 | 64 | 0 | no |
| single nu-nu word | 128 | 640 | 64 | no |
| single nu-zeta word | 64 | 704 | 64 | no (32 zero-norm solutions; K2 fails) |

The verdict column is the same on M-nu-comp and M-zf-comp; other columns differ in places, e.g. the single nu-nu word breaks the gauge invariance where nu is the compensator (all rows in the JSON).

**Draft-literal member** (`nu^T C T^c zeta_c` plus `zeta_b^T C Gamma^{bac}
T_a zeta_c`, coefficients 1), M-std: massless table has 8 modes of each
helicity in each of the four classes: one 16-type multiplet and one conjugate
multiplet, helicity 1/2 only. For s = +1 half of the massless space is pure
nu+ and the rest mixes both halves; for s = -1 it is pure nu-. That is the
only trace of the background's chirality, and it is specific to M-std (on
M-nu-comp nothing is pure; on M-zf-comp both halves carry a pure part).
Rest frame: E^2 = 16 (576 modes per sign: the exotic pair), 4 (128: a massive
spin-3/2 pair), 240/119 (64: a family-type pair); the identification by
multiplicity is **[inferred]**. Time form: positive, positive, **negative**.
Ratios to the smallest: 119/15 : 119/60 : 1. On M-nu-comp the massless pair
has the opposite residue sign to the massive states; on M-zf-comp a 64-mode
sector at E^2 = 1/8836 is negative. So this member is not a healthy massive
theory on any of the three kinetic members.

**Generic members**, M-std: five values of E^2; two are rational (exotic
block and spin-3/2 block, one coefficient each), three are irrational (family sector; identification
**[inferred]**). Non-real roots in 4 of 10; types of the irrational ones not
computed **[unresolved]**.

**Health scan** (added after the first full run; not predicted): 34 further
analyses. The only certified-healthy members with massive states are the
single nu-nu word on M-std and M-zf-comp (nu+ with nu- massive, gauge
invariance intact). No certified-healthy member that gives masses to the
one-form spinor was found; the scan is not exhaustive.

**Mass ratios.** They depend on the member and on the kinetic member: the
draft-literal member gives 16 : 4 : 240/119 on M-std, but 16 and 1/64 (plus
two irrational values) on M-nu-comp. K-level kinetic terms carry one free
normalisation per K-multiplet, so no ratio is an output of the construction.

## 5. Why no net chirality is possible

* **[computed]** Free half A is chiral under K1 (index 88 per class in
  helicity 1/2, 8 in helicity 3/2) and half B is the same table with every
  helicity reversed. The content is `R + conjugate(R)` for the Lorentz
  algebra times any subalgebra of `spin(6,4)`.
* **[proved]** With Dirac-type kinetic terms, an invariant mass form pairs the
  n multiplets of a type with the n multiplets of the conjugate type through
  an n x n matrix M; the massless numbers are `n - rank M` and
  `n - rank M^T`, equal. Here n = 3 for the 16-type, 1 for the exotic type,
  1 for spin 3/2.
* **[inferred]** For the gauge-invariant kinetic members the same follows
  from invariance of the index under continuous deformation, provided the
  spectrum stays diagonalisable. **[computed]** in all 157 cases on the
  healthy kinetic members.
* Consequence: no choice in the family, generic or special, yields a
  net-chiral massless spectrum from this content on this background. The
  draft's own sentence requires the linking field values to be small for the
  halves to decouple; a non-zero displacement background does the opposite.

## 6. The K1 flags on the unhealthy reference member

On M-dirac the ten single nu-zeta / zeta-nu words are flagged by K1: kernel
asymmetry of 8 modes per class (32 in all, the size of one 16-type
multiplet), sign set by the projector of the word. Scrutiny **[computed]**:
residue (800, 32, 32) with no gauge kernel (32 zero-norm solutions), and the
algebraic multiplicity of the null momentum is the same for both rotation
labels in every class (112). The kernel is smaller than the root
multiplicity by different amounts for the two helicities: a Jordan structure,
not a spectrum. M-dirac is not a healthy member and supports no verdict. The
anomaly test of item 5 of the task was not run: there is no chiral content on
a healthy member to test.

## 7. Hermiticity

Field nu alone, form `a (word with 1 + Omega) + b (word with 1 - Omega)`:
operator reading E^2 = 64 a b (none for a single projector; negative for
opposite signs); Hermitian reading E^2 = 16 (a + b)^2. **[computed at six
points; proved by the algebra of section 2]** All verdicts use the Hermitian
reading; the operator reading of the full content is reported for
completeness (no net chirality in the kernel count either).

## 8. Controls (same block, kernel and determinant code)

| control | result |
|---|---|
| Dirac mass 3 | E^2 = 9, 64 modes per sign, positive, nothing massless |
| scalar 3 + pseudoscalar 4 | E^2 = 25 |
| projected term 3 (1 + gamma5) | operator: no mass, free kernel; Hermitian: E^2 = 9 |
| Weyl with Majorana mass 3 | E^2 = 9, 32 modes per sign, nothing massless |
| charges (+1, +1, -1), invariant mass (a, b), 5 points | one field stays massless, index of magnitude 16 unchanged, E^2 = (a^2 + b^2)/4 |

Also: the kinetic baseline reproduces twice phase653's numbers, and K1 flags
a single half as chiral.

## 9. Choices beyond the draft (12)

1. Fields restricted to flat four-dimensional space, plane waves, quadratic
   order in the fermions.
2. Real carrier fields; the Hermitian reading is the one used for verdicts.
3. Mass-type terms built with the Spin(7,7)-invariant form `C`.
4. T acts on S by Clifford multiplication in the full-algebra reading; the
   26-word family.
5. The 52-word extension through the degree-reweighting map.
6. The draft-literal member: `Gamma^{abc}` reading of the contraction, unit
   coefficients, the two cross terms taken as one real bilinear.
7. Kinetic sector = phase653's healthy members (dressed positive normal
   metric, time gamma as kinetic form), not the draft's printed terms.
8. Both half-spinors with the same kinetic member.
9. Background = phase655's chiral flat branch, real coefficient absorbed,
   tangent components only.
10. Criteria K1-K5 of `predictions_before_run.txt`.
11. Classification by the classes (c6, c4) and helicity, not by a full
    irreducible decomposition; Standard-Model-type members follow by
    branching of complete K-multiplets **[recalled, not recomputed]**.
12. Only terms linear in T; epsilon = 1; no curvature terms.

## 10. Predictions

Held: P1, P2, P4, P5, P6, P7, P8, P9, P11, P12. Held in part: P10 (several
mass values in 10/10; non-real roots in only 4/10). Refuted in part: P3 (26
words held; ranks 8 and 10, not 10 and 11; the bound 22 was not computed).
Not anticipated: the single nu-zeta word gives no mass on M-std; the
wrong-sign sector of the draft-literal member; the K1 flags on M-dirac; the
dependence of the ratios on the kinetic member.

## 11. Failures and changes before the final run

* First full run 25/28. (a) A check asserted that s selects the half of the
  untouched nu on all three kinetic members; true on M-std only. Narrowed,
  the other two reported. (b) A check asserted a positive time form on every
  kernel of the draft-literal member; the 64-mode pair is negative. The check
  now states the wrong sign. (c) A control expected 32 modes per sign where
  the correct number is 64 (arithmetic slip in the expectation).
* The first version tested the time form only at rational E. The pair at
  E^2 = 240/119 was untested and an interim signature argument suggested it
  was positive; the exact pair computation showed it is negative.
* Exploration used coefficients in -3..3 including zero; one draw had an
  accidentally vanishing exotic coefficient (576 extra massless modes).
  Sampling changed to non-zero +-1..+-7 before the final design.
* The operator reading of the full content has a singular pencil on the
  gauge-invariant members, so P9 is tested on nu alone.
* The health scan and the algebraic-multiplicity scrutiny were added after
  seeing output. K1-K5 were not changed.

## 12. Limits

* Flat background, quadratic order, one momentum axis (Lorentz invariance of
  the forms is checked on generators, not re-derived per momentum).
* The no-go is proved for Dirac-type kinetic terms and computed for the
  sampled members; the general statement for gauge-invariant kinetic terms
  is inferred.
* Health of massive sectors with irrational E^2 is unresolved.
* The 22-form upper bound and the Standard-Model-type branching are not
  recomputed here.
* Conditional on phase655's branch (itself with a five-member sample in the
  full algebra) and on phase653's kinetic members.
