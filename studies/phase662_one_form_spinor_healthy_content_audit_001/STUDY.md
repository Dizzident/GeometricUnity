# Phase662 - one-form spinor: healthy propagating content of (nu+, zeta-)

**Status of this document.** OUR construction: one handedness of spinor per
field (phase660), the added positive reference structure of phase661, the
abstract-bundle reading (base Lorentz invariance kept, internal group reduced
to its compact part), free (quadratic) level, fields depending on base
coordinates only. It is not the author's theory, it is not a prediction, and
no number here is compared with any measurement. Every integer is a property
of the stated family of Lagrangians. `promotedPhysicalMassClaimCount = 0`. Not
wired into the generator, traversal, package or integrity surfaces; writes only
inside its own directory.

Labels: **[proved]** short argument from computed ingredients; **[computed]**
exact computation in this phase; **[recalled]**; **[inferred]**;
**[unresolved]**.

Run:

```
cd studies/phase662_one_form_spinor_healthy_content_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase662_one_form_spinor_healthy_content_audit_001/Phase662OneFormSpinorHealthyContentAudit.csproj
```

About 3 s; 38/38 checks; terminal status
`one-form-spinor-healthy-content-audit-complete-gauge-type-symmetry-forced-two-spin-half-16-families-rigid-on-strictly-healthy-set-third-naive-unit-is-gauge-part-cross-coupling-removable-interacting-consistency-not-analysed`.
Outputs: `output/one_form_spinor_healthy_content_audit.json` and
`..._summary.json`. No linked sources. `Exact.cs` (rationals, Gaussian
rationals, exact rank / null space / inertia), `Chars.cs` (formal characters,
Weyl character formula), `Internal.cs` (real model of Cl(6,4)), `Lorentz.cs`
(four-dimensional words, helicity blocks, the pencil analysis), `ModP.cs` (one
rank modulo 2^31-1, closed by an exact lower bound), `Program.cs`. The
phase654 engine was not used; the pencil analysis is written for this phase.

## 0. Short answer

1. **Reduced field set [computed].** Per internal class: one right-handed
   vector-spinor `psi_mu` (from `zeta_mu`) and n left-handed Weyl fields of the
   same internal type as its gamma-trace `lambda = gamma.psi`. Label reading
   (16 and 144 as labels): n = 2 (`nu`, the fibre gamma-trace `chi`), plus one
   144-type Weyl field `rho`. Under the actual residual group
   so(6)+so(4) the 144bar contains a further copy of `(4,2,1) + (4bar,1,2)`,
   so each of these two classes has n = 3.
2. **Parameters [computed].** `(n+2)^2` real parameters per class: 17 in the
   label reading, 54 under the residual group. A Weyl vector-spinor alone has
   FOUR real first-order invariants (not three). No mass-type term.
3. **A gauge-type symmetry is forced [proved from computed data].** Whenever
   the gamma-traceless part of `zeta_mu` has a kinetic term (`a != 0`), the
   member is healthy only on one codimension-one hypersurface, where the symbol
   has the null direction `delta zeta_mu = d_mu epsilon` (up to an algebraic
   field redefinition), with `epsilon` of the handedness and internal type of
   `zeta_mu`. Off it: a non-diagonalisable double root and/or a wrong-sign
   mode, always.
4. **The integers [computed].** On the strictly healthy set (every field
   present): `N3/2 = 1` and `N1/2 = n` at every point - rigid. Label reading:
   `N1/2(16) = 2` (signed +2), `N3/2(16) = 1` (signed -1), `N1/2(144) = 1`
   (signed -1). Residual-group reading: 3 Weyl fields in each of `(4,2,1)` and
   `(4bar,1,2)`. Of the three naive units of phase660 one is the
   gauge/constraint part of the vector-spinor. Lower values occur only on
   degenerate loci (section 5).
5. **The draft's text [document comparison].** The text counts three spin-1/2
   units, the third "revealed" inside the vector-spinor remainder. In our
   healthy free theory no third spin-1/2 16-family is borne by the
   vector-spinor; it carries the helicity-3/2 multiplet only.
6. **The cross-coupling carries no content at free level [computed].** It is
   allowed on the healthy set and removable by a field redefinition.

## 1. Reduction to four dimensions (task item 1)

Formal characters, complexified base Lorentz algebra with so(10) weights for
the label and so(6)+so(4) for the residual group **[computed]**:

| field | label content | residual-group content |
|---|---|---|
| `nu+` | `(1/2,0);16` + conjugate | `(4,2,1) + (4bar,1,2)` |
| `zeta-_mu` | `(1/2,1);16 + (1/2,0);16` + conjugates | same two classes, in each Lorentz type |
| `zeta-_A` | `(1/2,0);16 + (1/2,0);144bar` + conjugates | `2 (4,2,1) + 2 (4bar,1,2) + (20bar,2,1) + (20,1,2) + (4bar,3,2) + (4,2,3)` |

The real `zeta-` is `2 (L;16) + (L;144bar) + ((1,1/2);16bar)` plus conjugates:
the phase660 row, reproduced with an independent weight computation (check
A1). `zeta_mu` is a right-handed vector-spinor valued in the 16; its
gamma-trace is a left-handed 16, the type of `nu`.

Internal forms, on a real 32-dimensional model of Cl(6,4) (six symmetric and
four antisymmetric generators; all ranks below are halved to complex
dimensions) **[computed]**:

| form on `zeta_A` (160) | whole | gamma-trace part (16) | gamma-traceless part (144) |
|---|---|---|---|
| spinor and index dressed | (160,0) | (16,0) | (144,0), orthogonal to the trace part |
| spinor dressed, index left (6,4) | (96,64) | (16,0) | (80,64), not orthogonal to the trace part |

The dressed form is the identity on this model and the 21 compact generators
are antisymmetric, so it is positive on every invariant subspace **[proved]**.
Without the index dressing the two copies of `(4,2,1)` (and of `(4bar,1,2)`)
in `zeta_A` have norms of opposite sign: one wrong-sign family per class.
Everything below uses the fully dressed form; it is the only one of the two
with a chance of health.

## 2. The family of free Lagrangians (task item 2)

Per internal class, with `psi_mu = psihat_mu + gamma_mu lambda / 4`
(`psihat` gamma-traceless, Lorentz type (1/2,1); `lambda` left-handed Weyl)
and Weyl multiplet `Phi = (lambda, phi_1, ..., phi_n)`:

```
L = a psihat-bar p-slash psihat
  + sum_I ( b_I Phi_I-bar p.psihat + h.c. )
  + sum_IJ A_IJ Phi_I-bar p-slash Phi_J          (A Hermitian)
```

* `a` real, `b` in C^(n+1), `A` Hermitian: `(n+2)^2` real parameters.
* Derived, not recalled **[computed + proved]**: the covariance conditions on
  a general first-order symbol of a right-handed vector-spinor have rank 252
  of 256 modulo a prime (at most 4 solutions) and the 4 constructed words are
  exactly independent. For a WEYL vector-spinor the invariants are
  `psi-bar_mu p-slash psi^mu`, the real and the imaginary part of
  `psi-bar_mu gamma^mu p.psi`, and `(gamma.psi)-bar p-slash (gamma.psi)`.
  In these words `a = c1`, `b_lambda = c1/2 + c2`,
  `A_lambda,lambda = c3 - c1/8 + Re(c2)/2`; for a Weyl field with cross words
  `x1 phi-bar p.psi + x2 phi-bar p-slash gamma.psi`: `b_I = x1`,
  `A_I,lambda = x1/4 + x2` (check C5).
* Cross terms of `nu` (and of `chi`) with `zeta_mu` exist for opposite
  handedness: two complex words each. For equal handedness there is none of
  first order (check A8).
* Mass-type terms: none. Zeroth-order sesquilinear 0, holomorphic 0, under
  base Lorentz x so(6)+so(4) (check A7, C4). The dressing adds none while base
  Lorentz invariance is kept. For EQUAL handedness (nu+, zeta+) there are 2
  with `zeta_mu` and 4 with `zeta_A` (one and one with the label algebra).
* Counts by characters: 17 with the labels (16 for `{nu, chi, zeta_mu}` + 1
  for `rho`), 54 under the residual group (25 + 25 + 4).
* Field redefinitions `psihat -> c psihat`, `Phi -> G Phi` act by
  `a -> |c|^2 a`, `b -> c G^dagger b`, `A -> G^dagger A G`. The only
  continuous invariant is `b^dagger A^-1 b / a`.

## 3. Health (task item 3)

Criteria H1-H4, fixed in `predictions_before_run.txt` before any code ran and
not changed: per helicity block of `K = E A - k B`, after removing absent
combinations and first-order gauge directions with their constraints: regular;
all roots at `E = +-k`; all roots semisimple; `A` positive on every root
space. "Strictly healthy" = healthy with no field combination absent.

**Normal forms [proved; tested on 38 transported members].** By the
redefinitions above every member is one of: (I) a core `(a, b = 1, alpha)`
plus decoupled Weyl fields with kinetic signs +, 0, -; (II) a "hyperbolic"
core (a Weyl field entering only through a mixed kinetic term with the coupled
one) plus decoupled Weyl fields; (III) `b = 0`: `psihat` alone plus Weyl
fields.

**Cores [computed].**

| core | result |
|---|---|
| `a alpha = (3/2) |b|^2`, one sign of `a` | healthy, strict; one gauge direction in each helicity +-1/2 block; one root in each of h = +-3/2; NO root in h = +-1/2 |
| same hypersurface, other sign of `a` | wrong-sign helicity-3/2 mode |
| `a != 0`, `b != 0`, any other `alpha` | unhealthy for every `alpha` (see below) |
| `a != 0`, `b = 0` (gamma-traceless part alone) | non-diagonalisable double root at helicity 1/2 |
| hyperbolic, `a != 0` | non-diagonalisable and wrong-sign |
| `a = 0`, `b = 0` | `psihat` absent; `lambda` is a free Weyl field of sign `alpha` |
| `a = 0`, `b != 0` (also hyperbolic) | healthy but degenerate and EMPTY: `psihat` is a multiplier and removes the Weyl combination it couples to |

Proof for the third row: the determinant of each helicity-1/2 block is
`(alpha - alpha*)` times an `alpha`-independent cubic, and the determinant of
its time form `A` vanishes exactly at the same `alpha*` **[computed]**. So for
`alpha != alpha*` the pencil is regular with non-singular `A`; H2-H4 then
force `A` to be positive definite (root spaces of distinct real roots are
`A`-orthogonal and span); its inertia is (1,2) or (2,1), never (3,0)
**[computed]**. 44 direct runs agree.

**Consequence.** For `a != 0` a member is healthy exactly when
`2 a det(A) = 3 b^dagger adj(A) b`, `sign(a)` is the healthy one, and `A`
restricted to the orthogonal complement of `b` is positive semidefinite with
its null vectors absent from the whole action; strictly healthy when that
restriction is positive definite (28 directly generated members, n = 2 and 3,
agree: 15 healthy, 13 not). A generic member is unhealthy (24 of 24 random
members). So **the gauge-type symmetry is forced** whenever the helicity-3/2
part propagates. Its explicit form on the gauge-invariant word is
`K(p)(p_mu epsilon) = 0` with `epsilon` right-handed in the 16: the handedness
of `zeta`. In a general strictly healthy member it is
`delta psi_mu = p_mu eps + c gamma_mu p-slash eps`,
`delta phi_I = w_I p-slash eps` (check F5).

Independent of the pencil reduction: the rank of the full symbol at off-cone
and null rational momenta drops on the cone by exactly `N3/2 + N1/2` (check
F0); for the gauge-invariant vector-spinor it is 6 and 5 of 8, which are
phase661's 192 and 160.

## 4. The integers (task item 4)

| reading | N1/2 | N3/2 | other |
|---|---|---|---|
| label, strictly healthy | 16: 2 (signed +2) | 16: 1 (signed -1) | 144: 1 (signed -1) |
| residual group, strictly healthy | 3 in `(4,2,1)`, 3 in `(4bar,1,2)` | 1 in each | one Weyl field in each of the four further classes |

Rigid on the strictly healthy set. All propagating spin-1/2 modes have the
chirality type of a left-handed 16; the helicity-3/2 mode the opposite type.

Relation to phase660's naive +3 (sum counting, `nu+`, `zeta-`): the three
left-handed 16-type units are `nu`, `chi` and `gamma.zeta_mu`. Two
combinations propagate; one is the gauge/constraint part of the vector-spinor.
WHICH one is not invariant: it is the combination `b^dagger Phi` that the
gamma-traceless part couples to. In a member with no `nu-zeta_mu` and
`chi-zeta_mu` cross terms it is `gamma.zeta_mu`, and `nu`, `chi` propagate.
The naive (-1) spin-3/2 unit is the helicity +-3/2 multiplet; the naive (-1)
144 unit is one Weyl field.

Under the residual group the label "16-family" is not sharp: the 144-type
field supplies a third Weyl field in each of the two classes that make up a
16. Both readings are reported; neither is promoted.

## 5. Exceptional loci [computed]

| locus | (N3/2, N1/2) for n Weyl fields |
|---|---|
| reduced Weyl kinetic form of rank n-k (inside the gauge hypersurface, real codimension k^2) | (1, n-k) |
| beyond that boundary (form indefinite) | not healthy |
| `a = 0`, `b = 0`, `A` positive semidefinite of rank r (real codimension 2n+3) | (0, r), r up to n+1 |
| `a = 0`, `b != 0` (real codimension 1) | (0, r), r up to n |

Example of the first row (check F3): the gauge-invariant vector-spinor word
plus the gauge-invariant cross word with coefficient 1 plus
`W nu-bar p-slash nu`: strictly healthy for `W > -3/2` (in the healthy sign
convention of the run), `nu` absorbed at `W = -3/2`, wrong-sign below. The
bare sign of `W` is not the criterion.

`N1/2 = n+1` (three 16-families in the label reading) occurs only on
`a = b = 0`, where the vector-spinor has no helicity-3/2 states at all.

## 6. Comparison with the draft's TEXT (task item 5; document comparison only)

* Section 11.2: "While we do believe that a second copy of Fermionic matter
  matches this description, we believe that a third family is merely
  effectively identical to the other two and, presumably, only at low energy."
* Section 12.10, title: "Three Generations Should be Replaced by 2+1 model of
  two True Generations and one Effective Imposter Generation". Text: "We
  instead posited here that the so-called third generation of matter is
  instead part of pure Rarita-Schwinger Spin-3/2 matter on Y and its Spin-1/2
  appearance on X is the result of branching rules under pull back from Y
  where it is native". Eq. 12.22 splits the pulled-back remainder into three
  summands, `R(TX) (x) S(N)`, `S(TX) (x) R(N)`, `S(TX) (x) S(N)`, the last
  under-braced "Imposter Third Generation". "Thus, part of the field zeta in
  Omega^1(Y, S_R) is an ordinary second generation spinor in Omega^0(Y, S_L)
  via the Dirac gamma matrix contraction while the complement [...] contains
  the imposter third generation which is only revealed under decomposition as
  in the above. Thus, it is not a true generation as it has a different
  representation structure than the other two".
* Section 12.11, items viii-ix: "The branching rules of nu leads to the
  appearance of one family of Fermions. ix) zeta branches as a second family
  due to gamma matrix multiplication on Y [...] with a Rarita-Schwinger
  remainder. The Spin 3/2 portion of zeta breaks down under pull back to
  reveal a third 'imposter generation' that is merely effective".

Structure in the text: three spin-1/2 units - `nu`; the fourteen-dimensional
gamma-contraction of `zeta`; the `S(TX) (x) S(N)` summand of the remainder.
In our variables the second and third are two combinations of `chi` and
`gamma.zeta_mu`.

Structure found: of `nu`, `chi`, `gamma.zeta_mu` exactly one combination is
removed by the forced gauge-type symmetry. Two spin-1/2 16-families propagate;
the vector-spinor bears the helicity-3/2 multiplet (the FIRST summand of
eq. 12.22, which the text does not call a generation) and no spin-1/2 family.
So: the same in having two ordinary families and a third unit tied to the
vector-spinor; different in that the third unit does not appear as a spin-1/2
family at all in the healthy free theory. In the residual-group reading a
third 16-like spin-1/2 piece does exist, but it comes from the 144-type part
(the MIDDLE summand), not the under-braced one.

Departures of our construction from the text: one handedness per field (the
text: "unadorned non-chiral Dirac spinors"); an added positive structure;
base dependence only; free level; the general family of Lagrangians rather
than the draft's operator, whose coefficients were not located in this family.

## 7. Caveats (task item 6)

1. **[recalled; not analysed]** A massless vector-spinor in a non-trivial
   representation of a gauged internal group: interacting consistency of
   gauge-coupled massless spin-3/2 fields is known to fail outside special
   theories in which the gauge-type parameter is a local symmetry of the whole
   action. The strictly healthy content contains such a field in the 16.
   Nothing here addresses it. This may be the decisive open point.
2. **[computed]** The forced parameter has the handedness of `zeta`. `nu`
   need not take part. The cross terms are NOT forced to vanish, but on the
   healthy set they are removable by `zeta_mu -> zeta_mu + gamma_mu (c nu + ...)`,
   after which `nu` is decoupled. So at free level the cross-coupling cannot
   be what fixes the relative handedness. What separates the assignments here
   is protection: with equal handedness mass-type pairings of `nu` with `zeta`
   exist, with opposite handedness none. Nothing computed here forces either.
3. **[inferred from phase661; not recomputed]** The constants `s`, `b` enter
   no count: `b` rescales the two residual classes, `s` conjugates the compact
   subgroup.
4. **[not treated]** Fibre dependence, fibre-derivative terms, the mixed
   base/fibre operator.
5. **[computed; the weight 3 of the helicity-3/2 multiplet recalled]** SU(4)
   cubic index in units of the 4: 4: 1, 4bar: -1, 6: 0, 20: 7, 20bar: -7;
   16, 16bar, 10, 144bar: 0. Strictly healthy content: total 0, multiplet by
   multiplet. On degenerate loci where the classes `(4,2,1)` and `(4bar,1,2)`
   keep n1 and n2 Weyl fields it is `2 (n1 - n2)`: the residual group does not
   tie the two classes. Global and gravitational questions not analysed.

Also: "healthy" here is a statement about the free symbol only. The
classification into normal forms is a hand proof tested on samples.

## 8. Controls (task item 7)

Single Weyl field: healthy, one family; sign-reversed: two wrong-sign modes.
Gauge-invariant vector-spinor: exactly the two helicity states +-3/2 per
internal component, no spin-1/2 shell, for one overall sign. `psi-bar_mu
p-slash psi^mu` alone: wrong-sign modes for either sign. 23 random
non-gauge-invariant vector-spinor members: all regular and unhealthy.
Undressed index: negative-norm components (section 1). Bookkeeping sums:
A1-A6.

## 9. Predictions (`predictions_before_run.txt`)

Held: P1-P8, P12-P15 (P8 for `a != 0` and non-degenerate Weyl part; P15 by
argument). **Held in part: P9** (the hyperbolic core with `a = 0` is not
unhealthy but degenerate healthy and empty) and **P10** (the list of
degenerate loci missed `a = 0, b != 0`). **Refuted: P11** (`a = 0, b != 0` is
healthy, degenerate, empty). The expected kind of failure off the hypersurface
(non-diagonalisable) held in 43 of 44 line samples; one is wrong-sign only.

## 10. Run history

* Before the first build, by inspection: a wrong extra line in the inertia
  routine was removed.
* Build 1 failed to compile (name clashes). Fixed.
* Run 1: 36/37. **K4 failed**: one of the 24 random `(c1,c2,c3)` samples,
  `(-1, 1/3 - 4i/3, -3)`, lies exactly on the gauge hypersurface
  (`2 a alpha = 3 |b|^2 = 65/12`) and is correctly healthy. The control now
  separates samples on the hypersurface (1, consistent) from those off it
  (23, all unhealthy). The health criteria were not touched.
* In run 1 the checks D6 and D7 were descriptive (always passing) because
  their outcome was uncertain; their results contradicted P11 and part of P9.
  They now assert the computed results and say so.
* After run 1: the text of D3 was corrected (the time-form determinant
  vanishes at `alpha*` itself, now asserted in D1); the multiplier and
  hyperbolic cores were added to the transport test E1; the rank check F0, two
  locus rows and the caveat and prediction tables were added; an unnecessary
  clause in E2 was removed. Final: 38/38.
* No check was weakened and no criterion changed to rescue a result.

## 11. Least certain

* The gauge reduction inside the pencil analysis (remove `v = E v0 + k v1`,
  impose `v0^dagger B u = 0`, quotient by `v0, v1`) is written for this phase.
  It is supported by the controls and by the rank drops of F0, not by a second
  implementation.
* Completeness of the normal-form list is a hand argument.
* Counting degenerate members as "healthy" is a convention; with it the
  integer is rigid only on the strictly healthy set.
* Which reading (label: 2; residual group: 3 per class) is the relevant one is
  not decided here.
* Caveat 1 is untouched and may void the content altogether once interactions
  are included.
