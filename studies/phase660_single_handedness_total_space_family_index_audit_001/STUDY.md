# Phase660 - one 14-dimensional handedness: is the family number a net index?

**Status of this document.** OUR construction. It departs from the April 2021
draft, whose fermions are full ("unadorned non-chiral Dirac") spinors on the
14-dimensional total space; here ONE handedness is kept. It is not the
author's theory, it is not a prediction, and no number here is compared with
any measurement. Every integer is a property of the stated construction under
the choices listed in section 8. `promotedPhysicalMassClaimCount = 0`. Not
wired into the generator, traversal, package or integrity surfaces; writes
only inside its own directory.

Labels: **[proved]** short argument given here from computed ingredients;
**[computed]** exact computation in this phase; **[recalled]**; **[inferred]**;
**[unresolved]**.

Run:

```
cd studies/phase660_single_handedness_total_space_family_index_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase660_single_handedness_total_space_family_index_audit_001/Phase660SingleHandednessTotalSpaceFamilyIndexAudit.csproj
```

About 2 s; 34/34 checks; terminal status
`single-handedness-family-index-audit-complete-net-index-nonzero-odd-but-counting-and-assignment-dependent-no-covariant-real-kinetic-term-gravitational-density-uncancelled`.
Outputs: `output/single_handedness_total_space_family_index_audit.json` and
`..._summary.json`. No linked sources: `Cliff.cs` (Fock model of Cl(7,7),
rebuilt with the phase635 convention), `Weights.cs` (weight multisets, Weyl
alternating sum), `Forms.cs` (bilinear words, modular rank), `Anomaly.cs`
(rationals, index densities), `Program.cs`. Arithmetic: integers, Gaussian
integers, rationals. Two ranks are computed modulo a prime (a lower bound) and
closed by a proved upper bound.

## 0. Short answer

1. **Base fact confirmed [computed].** `S+ = (L;16) + (R;16bar)`,
   `S- = (L;16bar) + (R;16)`. The half-spinors are real. For Spin(6,4) the 16
   is of complex type and its conjugate is the 16bar. A real `S+` is exactly
   ONE four-dimensional Weyl multiplet; a complex `S+` is TWO.
2. **A single real handedness has no 14-covariant kinetic term [computed +
   proved].** The vector lies in `Lambda^2 S+`. The minimal content with a
   Spin(7,7)-covariant first-order term is one COMPLEX half-spinor, which
   doubles every count. With only the base/fibre-split symmetry a real `S+`
   does have a first-order term, with base derivatives only.
3. **The family number is a non-zero net index, but it is not one integer
   [computed].** Per real field the net spin-1/2 16 number is +-3 or +-1,
   depending on the relative handedness of the two fields and on the counting
   rule. Always odd, never 0, always accompanied by one net spin-3/2
   multiplet and one net 144-type multiplet of the opposite sign.
4. **No mass-type term exists on one handedness [computed]**, and on the
   opposite-handedness assignment no coupling to the displacement background
   of phases 655/656 exists either.
5. **Internal cubic trace: zero [computed]. Purely gravitational
   14-dimensional density: not cancellable by spinors and one-form spinors
   alone [computed from recalled formulas]; its meaning in this signature is
   unresolved.**

## 1. Conventions

Fock model of Cl(7,7) on R^128: `e_i` (square +1, index i), `f_i` (square -1,
index 7+i), i = 0..6. Base: time `e6`, space `f4, f5, f6` (one time-like,
three space-like). Fibre: `e0..e5` (+) and `f0..f3` (-), signature (6,4).
Same split as phases 638/645/656. `Omega` = product of generators 0..13;
`C = e0...e6`. Adapted Cartan elements, each squaring to +1: `H0..H3 = e_i f_i`
and `H4 = i e4 e5` (fibre), `H5 = i f4 f5`, `H6 = e6 f6` (base).
`L := H5 H6 = +1`; `16 := H0 H1 H2 H3 H4 = +1`; `S+ :=` even Fock states.
`Omega = -(Fock parity)`, so `S+` has `Omega = -1` **[computed]**. The names
are conventions; exchanging them changes overall signs only.

Net numbers are per REAL field: `n(R) = #(L;R) - #(L;Rbar)`; the `(R;Rbar)`
partner of a real field is the conjugate of `(L;R)`, not a second field. A
complex field doubles every net number.

## 2. The half-spinors [computed]

Weight multiplicities are traces of
`prod_k (1 + s_k H_k)/2 * (1 -+ Omega)/2`; every half-spinor has 64 weights,
each once. Decomposition by the Weyl alternating sum over
`W(D5) x W(D2)`, dimension totals enforced:

| | content |
|---|---|
| `S+` | `(L;16) + (R;16bar)` |
| `S-` | `(L;16bar) + (R;16)` |

Reality. All generators are real matrices and `Omega` is real with
`Omega^2 = +1`, so entrywise conjugation is a real structure commuting with
`Omega`: Majorana-Weyl half-spinors with 64 real components exist. The base
volume element and the fibre volume element `J` are real with square -1, and
`chi4 = +i Vol4`, `chi10 = +i J`. Conjugation therefore reverses the
four-dimensional chirality and the internal chirality separately. So 16 and
16bar are conjugate (complex type: neither real nor quaternionic), and
`conj(L;16) = (R;16bar)`.

| field | real components | four-dimensional Weyl multiplets of type (L;16) |
|---|---|---|
| real `S+` | 64 | 1 |
| complex `S+` | 128 | 2 |

## 3. Bilinears and kinetic terms

* Invariant bilinears on S **[computed]**: of the 16384 Clifford monomials
  exactly two commute with spin(7,7), 1 and `Omega`. So the invariant forms
  are `C` (antisymmetric) and `C Omega` (symmetric); both pair `S+` only with
  `S-`. This is the draft's own statement that the two real Weyl halves are
  dual (its eqs. 3.23-3.24). Hence **no Spin(7,7)-invariant mass-type term on
  one handedness**. Even with the symmetry reduced to spin(1,3)+spin(6,4)
  the trivial representation occurs 0 times in `S+ (x) S+`.
* Tensor squares **[computed twice: symmetry of the matrices `C Gamma_I`, and
  characters over the 322560 elements of W(D7)]**:
  `Lambda^2 S+ = 14 + 2002`, `Sym^2 S+ = 364 + 1716`,
  `S+ (x) S- = 1 + 91 + 1001 + 3003`. **The vector is in the antisymmetric
  square**: `C Gamma_a` is antisymmetric for all 14 directions.
* Consequence **[proved]**: for anticommuting fields
  `psi^T M d psi = psi^T M^T d psi` up to a total derivative, so only the
  symmetric part of M survives. The covariant first-order term of one real
  `S+` vanishes identically.
* Minimal content with a covariant first-order term: two real copies with an
  antisymmetric pairing, i.e. one **complex** `S+` with
  `i psi^dagger C Gamma^a d_a psi`. The time form has signature (32,32).
  In four-dimensional terms the two Weyl multiplets enter with invariant
  forms of opposite relative sign **[proved: `C Gamma^mu = -(C Gamma^mu J) J`;
  not machine-checked]**.
* With only spin(1,3)+spin(6,4) there is a second vector bilinear,
  `C Gamma_a J` **[computed]**: symmetric for the 4 base directions,
  antisymmetric for the 10 fibre directions. So one real `S+` has the usual
  four-dimensional first-order term with base derivatives, none with fibre
  derivatives. Time form: signature (32,32), indefinite as every invariant
  form of the non-compact internal group is. Earlier phases obtain a positive
  form only by reducing further to the compact part **[recalled, phase653]**.

### The one-form spinor and the blocks of the draft-type operator

Source of the operator: draft section 9.3, eq. 9.16 (4 x 4 block operator
between `(zeta-bar, nu-bar)` and `(zeta, nu)`, first-order blocks `d_0 + ...`
linking the two fields, the nu-nu quadrant printed as zero) and eq. 9.18
(`d_A nu + * eth . d_A zeta`, `d_A zeta`, and the bilinears
`nu-bar zeta + zeta-bar nu + eth zeta-bar zeta`). As in phase656 every
contraction with gammas or the metric is kept as a word. The word list is
complete **[computed by characters]**: the number of invariants in
`V^k (x) S_a (x) S_b`, k = 0..3, is 0, 1, 0, 4 for equal and 1, 0, 2, 0 for
opposite handedness.

| word | needs | one real handedness |
|---|---|---|
| `nu C Gamma.d nu` | equal | vanishes (antisymmetric) |
| `nu C d.zeta`, `nu C Gamma Gamma d zeta` | opposite | survive (cross terms) |
| `zeta C Gamma.d zeta`, triple-gamma word, Rarita-Schwinger word | equal | vanish |
| `(Gamma.zeta) C (d.zeta)` | equal | **survives** (the only one of four) |
| `nu C nu`, `zeta C zeta`, `zeta C Gamma Gamma zeta` (zeroth order) | opposite | absent |
| `nu C Gamma^a zeta_a` (zeroth order) | equal | present on (nu+, zeta+) only |

Consistent assignments:

* **Opposite handedness, (nu+, zeta-) or its mirror.** The derivative cross
  terms of the draft's operator exist. No zeroth-order invariant of any kind.
  This is the draft's own labelling: its appendix places the families at
  `nu_L` and `zeta_R`, and section 12.10 speaks of
  `zeta in Omega^1(Y, S_R)` contracting to a spinor in `Omega^0(Y, S_L)`.
* **Equal handedness, (nu+, zeta+) or its mirror.** The exterior derivative
  `d : Omega^0(S+) -> Omega^1(S+)` preserves handedness, so this is the
  assignment of the two-step complex. No derivative cross term in the
  action; one algebraic term pairing `nu` with the gamma-trace of `zeta`.

Real fields are degenerate in both **[computed + proved]**: the generic
first-order symbol has rank exactly 128 of 960; 832 real components have no
first-order term. With complex fields the generic Hermitian symbol has rank
960 of 960 in both assignments **[computed]**. Rank says nothing about the
signs of residues; health was not examined.

## 4. The net index [computed]

Restricted content of each real piece (one-form index split 4 base + 10
fibre):

| piece | content (plus conjugates) | net spin-1/2 16 | net spin-1/2 144 | net spin-3/2 16 |
|---|---|---|---|---|
| `nu+` | `(L;16)` | +1 | 0 | 0 |
| `nu-` | `(L;16bar)` | -1 | 0 | 0 |
| `zeta+`, base index | `(L;16bar) + (L32;16)` | -1 | 0 | +1 |
| `zeta+`, fibre index | `(L;16bar) + (L;144)` | -1 | +1 | 0 |
| `zeta+` | | -2 | +1 | +1 |
| `zeta-` | `2 (L;16) + (L;144bar) + (L32;16bar)` | +2 | -1 | -1 |

`L32 = (1,1/2)`. Only these representations occur; every piece is
self-conjugate, as a real field must be.

Family integer = net spin-1/2 16 number, per real field:

| (nu, zeta) | sum of both fields | one-form minus zero-form | net 144 | net spin-3/2 16 |
|---|---|---|---|---|
| (+,+) | -1 | -3 | +1 | +1 |
| (+,-) | +3 | +1 | -1 | -1 |
| (-,+) | -3 | -1 | +1 | +1 |
| (-,-) | +1 | +3 | -1 | -1 |

For complex fields (the 14-covariant minimal content of section 3) every
entry doubles: 6 or 2 in absolute value.

* Sum counting treats `nu` and `zeta` as independent physical fields.
  One-form-minus-zero-form counting treats the zero-form as the gauge
  parameter of the one-form, as in a two-step deformation complex; it is the
  index-type count **[recalled: the index density of a gauge-subtracted
  one-form spinor is that of the one-form spinor minus one spinor of the same
  handedness]**.
* **No integer is independent of both counting and assignment.** The eight
  values are +-1 and +-3.
* What is common to all eight: odd, never 0; sign opposite to the net
  spin-3/2 16 number and to the net 144 number, each of absolute value 1.
  These two accompanying net-chiral sectors are part of the content and
  cannot be removed inside one handedness: there is nothing for them to pair
  with (section 3: no mass-type invariant).
* Each counting gives 3 on the assignment natural to it (sum with opposite
  handedness; difference with equal handedness). This is the identity
  `n(nu-) = -n(nu+)`, not an independent agreement.
* Under Spin(7,7), `Lambda^1 (x) S- = S+ (64) + 832`. The sum-counting 3 of
  (nu+, zeta-) is 1 (zero-form) + 1 (gamma-trace) + 1 inside the irreducible
  832, which carries net (+1, -1, -1).
* The label "net number of 16s" is meaningful only while the internal algebra
  is unbroken; under a subalgebra the 144-type multiplet contributes further
  net-chiral pieces **[recalled from phase645; not recomputed]**.

### What the draft's text supports

* Section 11.2: "While we do believe that a second copy of Fermionic matter
  matches this description, we believe that a third family is merely
  effectively identical to the other two and, presumably, only at low
  energy."
* Section 12.10, title: "Three Generations Should be Replaced by 2+1 model of
  two True Generations and one Effective Imposter Generation". Text: "the
  so-called third generation of matter is instead part of pure
  Rarita-Schwinger Spin-3/2 matter on Y and its Spin-1/2 appearance on X is
  the result of branching rules under pull back from Y where it is native"
  (eq. 12.22, the last summand labelled "Imposter Third Generation"); "part
  of the field zeta in Omega^1(Y, S_R) is an ordinary second generation
  spinor in Omega^0(Y, S_L) via the Dirac gamma matrix contraction while the
  complement [...] contains the imposter third generation which is only
  revealed under decomposition"; "it is not a true generation as it has a
  different representation structure than the other two".
* Section 12.11, items viii-ix: "The branching rules of nu leads to the
  appearance of one family of Fermions. ix) zeta branches as a second family
  due to gamma matrix multiplication on Y [...] with a Rarita-Schwinger
  remainder. The Spin 3/2 portion of zeta breaks down under pull back to
  reveal a third 'imposter generation' that is merely effective".
* Section 12.11, item iii: fermions "are pullbacks [...] of unadorned
  non-chiral Dirac spinors".

So the draft counts by SUM (all components are fields) with OPPOSITE labels on
the two fields: the (+,-) row, 1 + 1 + 1, which is exactly the split computed
above. It does so for full spinors, where the net is 0 (control, and
phase656); the net 3 is a property of OUR single-handedness departure.

## 5. Anomaly-type statements

| item | statement | status |
|---|---|---|
| internal cubic trace on 16, 16bar | zero for all 16215 unordered generator triples; single traces zero | computed |
| on 10, hence on 144, 144bar | zero; `d(144) = 16 d(10) + 10 d(16) - d(16bar)`; third weight moments zero | computed + proved |
| mixed trace with base curvature | zero (traceless generators) | computed |
| spin-3/2 multiplets weigh differently (factor 3 in the gauge trace) | irrelevant here because the cubic invariant is absent | recalled |
| controls | unitary rank-4 subalgebra: five- and ten-dimensional pieces non-zero, cancelling; so(6) on one four-dimensional half-spinor: 15 non-zero triples | computed |
| 14 = 4*3 + 2: a single chiral spinor has a purely gravitational density of degree 16 | recalled |
| degree-16 parts of `A-hat` and `A-hat (ch T - 1)` are linearly independent | computed from recalled formulas |
| whether that is an obstruction in signature (7,7), for these fields | **unresolved** |

The two degree-16 coefficient vectors, in power sums `P_k` of the formal
curvature eigenvalues, order `P1^4, P1^2 P2, P2^2, P1 P3, P4`:

```
spinor                          1/7962624   1/3317760   1/16588800    1/4354560   1/9676800
gauge-subtracted one-form   -83/7962624   41/663552   493/16588800  -103/870912  493/9676800
```

Rank 2: no multiplicities of spinors and one-form spinors of either
handedness cancel the density. In ten dimensions the analogous cancellation
needs a third kind of field (self-dual forms) **[recalled, as a guide only]**;
whether 14 dimensions admits one, or a factorised remainder, was not
examined. Controls: the two-dimensional ratio -23 is reproduced; rank 2 in
ten dimensions.

## 6. What one handedness costs and breaks

* **Mass-type terms.** None on `nu` alone, in either symmetry. On
  (nu+, zeta-): none at all. On (nu+, zeta+): one, `nu C Gamma^a zeta_a`.
  Masses on the opposite-handedness assignment therefore require a breaking
  of Spin(7,7) that is not a bilinear in this family.
* **The displacement background `T0_a = Gamma_a (1 + s Omega)` [computed].**
  - Opposite handedness: all 26 words of phase656 vanish, for both s. The
    fermions do not see the background at this order.
  - Equal handedness, field of `Omega` eigenvalue omega: only nu-zeta words
    survive. With `s omega = +1` the six words with T adjacent to a field
    survive; with `s omega = -1` the four words with T between gammas
    survive.
  - Literal reading `d_A = d + T.`: T0 acts on the field as
    `(1 + s omega) Gamma_a`, so it is `2 Gamma_a` or `0`. **One sign of s
    decouples the background from the handedness entirely in this reading.**
    The link is to the product `s omega` only. Phase655 found the healthy
    bosonic branch for both signs of s **[recalled]**, so nothing fixes
    `s omega`; it is one more choice, not a derived correlation.
* **Doubling.** Covariant kinetic terms force complex fields.
* **Reduced covariance** if real fields are kept.
* **The accompanying net-chiral spin-3/2 and 144-type sectors** can no longer
  be lifted by the other half; phase645's second selection has no
  counterpart here.

## 7. Predictions (`predictions_before_run.txt`)

Held: P1, P2, P3, P4, P5, P7, P8, P9, P10, P11, P12, P13, P14, P15, P16.
**Refuted in part: P6.** It said every covariant first-order bilinear of one
real handedness vanishes, the one-form spinor included. One survives,
`(Gamma.zeta) C (d.zeta)`. The spinor part of P6 and the complex part held.
While writing the code, and before running it, the surviving term was found by
hand and the rank of P9 was then expected to exceed 128; it is exactly 128,
so the written P9 held and the revised expectation was wrong.

## 8. Choices (11)

C1 one handedness instead of full spinors (the departure). C2 handedness of
the zero-form. C3 handedness of the one-form. C4 real or complex fields.
C5 covariance demanded of the kinetic term. C6 counting rule. C7 the
base/fibre split and signature assignment. C8 restriction to the base keeps
all components. C9 naming conventions. C10 the bilinear word family.
C11 flat constant background, no fibre dependence, no topology.

## 9. Run history

* Build 1 failed to compile (a duplicate local name). Fixed.
* Run 1: 33/33.
* After run 1, check D6 was tightened from "rank at most 192 / 128" to "rank
  exactly 128" with the proof of the upper bound added to its text; the
  computed ranks did not change.
* After run 1, check E7 (the 14-dimensional split of the one-form spinor) was
  added. Final: 34/34.
* No check was weakened and no criterion was changed to rescue a result.

## 10. Limits

* Kinetic health (signs of residues, gauge structure) of the single-handed
  content is not examined. The time forms found are all indefinite.
* The statement that the two Weyl multiplets of a complex `S+` carry opposite
  relative signs is a hand argument.
* Index densities use recalled Euclidean-signature formulas.
* "Counting" here is representation content after restriction; no zero-mode
  or index theorem on the fibre is used (phase657: ill-posed).
* The identification of the one-form-minus-zero-form count with a physical
  gauge subtraction is recalled, not derived for this operator.
