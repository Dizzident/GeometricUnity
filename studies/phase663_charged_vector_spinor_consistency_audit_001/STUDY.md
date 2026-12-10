# Phase663 - the charged helicity-3/2 multiplet beyond free level

**Status of this document.** OUR construction: one handedness of spinor per
field (phase660), the added positive reference structure (phase661), the
abstract-bundle reading, and the healthy free content of phase662. It is not
the author's theory, it is not a prediction, and no number here is compared
with any measurement. Every integer is a property of the stated
representation-theoretic setting. `promotedPhysicalMassClaimCount = 0`. Not
wired into the generator, traversal, package or integrity surfaces; writes
only inside its own directory.

Labels: **[proved]** short argument from computed ingredients; **[computed]**
exact computation in this phase; **[recalled]** not re-read; **[literature]**
with the source and how much of it was read; **[inferred]**; **[unresolved]**.

Run:

```
cd studies/phase663_charged_vector_spinor_consistency_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase663_charged_vector_spinor_consistency_audit_001/Phase663ChargedVectorSpinorConsistencyAudit.csproj
```

About 1 s; 26/26 checks; terminal status
`charged-vector-spinor-consistency-audit-complete-massless-option-excluded-within-content-massive-option-needs-self-conjugate-16-and-eats-one-16-equivalent-construction-conditionally-viable-only`.
Outputs: `output/charged_vector_spinor_consistency_audit.json` and
`..._summary.json`. Linked read-only: `Exact.cs` of phase662 (rationals,
Gaussian rationals, exact rank and null space). Own files: `Lorentz4.cs`
(four-dimensional gamma algebra), `Internal.cs` (oscillator model of the 16,
subalgebras, Weyl-formula multiplicities, explicit invariant tensors),
`Program.cs`. Exact arithmetic throughout.

## 0. Short answer

1. **The obstruction [computed].** With `D = d + A.T`, the gauge-invariant
   vector-spinor word is no longer invariant under `delta psi_mu = D_mu eps`:
   the variation is `-psi-bar_mu Ft^(mu sigma) gamma_sigma eps + conjugate`
   (dual field strength acting on the internal index). It is non-zero, of full
   rank on the parameter, non-zero for constant `F`, and zero exactly when the
   covariant derivatives commute.
2. **Option A (massless, deformed symmetry): excluded within our content.**
   Every route to an order-g cancellation needs an invariant or a field type
   that does not exist at the label level or at the residual-group level
   **[computed]**; sixteen parameters exceed the bound of eight for maximal
   helicity 2 **[arithmetic computed, theorem recalled]**; the sources read
   say a massless vector-spinor cannot be minimally coupled in flat space and
   that the known cure needs the helicity-2 field inside a specific multiplet
   structure **[literature]**, which our content does not match.
3. **Option B (massive): open only where the 16 is self-conjugate
   [computed].** The mass matrix must be symmetric. Its maximal rank is 0 at
   the label, residual and left-right levels, 1 at the hypercharge-type level,
   16 at the colour-and-charge level - and already 16 at the stabiliser of a
   non-null fibre vector (`so(6)+so(3)` or `so(5)+so(4)`). The task's
   expectation "full rank only at the colour-and-charge level" is true along
   the hypercharge chain and false in general.
4. **Cost [computed + proved].** Gapping all 16 components removes 16
   spin-1/2 Weyl components of the matching type: one 16-equivalent. Label
   reading 2 -> 1; residual-group reading 3 -> 2 per class. Wherever this is
   possible the remaining spin-1/2 fields are themselves no longer protected
   from invariant mass terms.
5. **Verdict.** Our construction is not dead by this study but only
   conditionally viable; the conditions are listed in section 6 and none is
   established here. The massive charged spin-3/2 field has its own known
   problems, which this study did not compute.
6. **The draft's full spinor.** Same obstruction in the massless case, but
   its vector-spinor content `16 + 16bar` admits an invariant Dirac-type mass
   with the internal algebra unbroken. The text does not discuss the issue.

## 1. The obstruction (task item 1)

Conventions: metric (+,-,-,-), chiral basis, `gamma5 = i g0 g1 g2 g3`,
right-handed means `gamma5 = +1`, `eps^0123 = +1`,
`Ft^(mu sigma) = (1/2) eps^(mu sigma nu rho) F_(nu rho)`.
Word: `L = k psi-bar_mu gamma^(mu nu rho) D_nu psi_rho`; Hermitian for
`k = i` **[computed]**.

* `gamma^(mu nu rho) = c eps^(mu nu rho sigma) gamma_sigma gamma5` with
  `c = i`, all 64 index triples **[computed]**.
* Operator model: the `D_mu` are replaced by arbitrary anti-Hermitian matrices
  `M_mu` (3x3 Gaussian rationals, four random quadruples), `F = [M, M]`.
  Exactly:
  `K (M eps) = (1/2) gamma0 gamma^(mu nu rho) [M_nu, M_rho] eps = i gamma0 Ft^(mu sigma) gamma_sigma gamma5 eps`.
  So `delta L = (k/2) psi-bar_mu gamma^(mu nu rho) F_(nu rho) eps + conj
  = - psi-bar_mu Ft^(mu sigma) gamma_sigma gamma5 eps + conj`, and
  `gamma5 = +1` on our right-handed parameter **[computed]**. Also checked
  with explicit su(2) generators on a doublet and a constant potential.
* Rank on Weyl parameters: 2 of 2 for random constant `F`: no parameter
  direction escapes. A constant `F` solves the free gauge-field equation, so
  the obstruction is not proportional to that equation **[computed]**.
* On free solutions at a null momentum (3 solutions: 2 pure gauge, 1 helicity
  state) the form does not vanish, but with 3 solutions against 2 parameters
  this test cannot isolate the helicity state. Nothing about amplitudes is
  claimed from it.
* Controls: zero for `A = 0`; zero for an uncharged field (commuting
  derivatives, several momenta) **[computed]**.

**Can a first-order local modification cancel it?** The obstruction is of
order g, contains `F` undifferentiated and no derivative on `psi` or `eps`,
and carries no inverse scale. By derivative and dimension counting
**[proved]** only products "(coupling with inverse scale l) x (shift with
scale m)", `l m ~ g`, can produce such a term:

| route | needs | label so(10) | residual so(6)+so(4) |
|---|---|---|---|
| (a) Pauli-type word with `delta psi_mu = m gamma_mu (conjugate parameter)` | invariants in `16 x 16 x adjoint` and in `16 x 16` | 0 and 0 | 0 and 0 |
| (a') mixing word `psi-bar F gamma lambda` with `delta lambda = m eps` | a spin-1/2 field of the parameter's type (left-handed in the 16bar) | none | none |
| (b) `delta A ~ l eps-bar T psi` | invariant in `16bar x 16 x adjoint`: exists (1; 4) | does not help: its variation of the gauge-field term is `D_mu F^(mu nu)` times fermions, zero for constant `F` where the obstruction is not | same |
| (b') adjoint spin-1/2 partner of `A` | adjoint-type pieces in `{16, 10 x 16bar}` | 0 | 0 |

All counts **[computed]** by Weyl-formula multiplicities; the `16 x 16`
counts also by explicit null spaces.

Lorentz side **[computed]**: between two right-handed fields every Dirac-type
Pauli word `psi-bar_mu X^(mu nu)(F) psi_nu` (six hand-chosen `X`) vanishes
identically, so the linear system for cancellation has rank 0 against
augmented rank 1: not solvable. Control: for a Dirac (vector-like)
vector-spinor the same single condition is solvable (rank 2 = augmented rank
2, solution: the word `gamma5 Ft^(mu nu)` with coefficient `i`). Only that one
condition is tested; it is not a construction of a consistent theory.

Result: obstruction non-zero; cancellable at order g only with a
Majorana-type Pauli invariant plus a shift invariant, or a spin-1/2 field of
the parameter's type; none is present at the label or residual level.
Adjoint spin-1/2 content: none (confirms the phase660 table by multiplicity).
Route (a') is the massive (Stueckelberg-type) option in disguise: section 3.

## 2. Counting for option A (task item 2)

* The parameter is a right-handed Weyl spinor in the 16: 16 complex Weyl
  spinors = 64 real components = N = 16 in the usual counting **[computed]**.
* **[recalled, not re-read]** If the symmetry closes on translations, each
  generator shifts helicity by 1/2 and a massless multiplet spans N/2.
  Arithmetic **[computed]**: N = 16 gives span 8, so maximal |helicity| is at
  least 4. Maximal helicity 2 requires N <= 8, and then there are exactly 8
  helicity-3/2 states.
* Ours: 16 massless helicity-3/2 components, maximal helicity 2. Inconsistent
  by this counting.
* Residual group: the parameter is `(4,2,1) + (4bar,1,2)`, still 16. A
  truncation keeping one class (8) would need the complete eight-generator
  multiplet (28 helicity-1, 56 helicity-1/2, 70 helicity-0 states) - ours has
  21 compact gauge fields and 176 spin-1/2 Weyl components - and in any case
  phase662 requires the gauge symmetry for every vector-spinor component
  present, and both classes are present. No consistent truncation exists
  inside the content **[computed counts; argument inferred]**.
* **[recalled]** The closure also needs a positive invariant Hermitian form on
  the internal space of the parameters, which the non-compact group does not
  have on the 16; only the compact residual group could act.

## 3. Option B: mass (task item 3)

### (a) Mass pairings

Lorentz structure **[computed]**: a single right-handed vector-spinor has
exactly 2 invariant zeroth-order bilinears (`psi^T C gamma_(mu nu) psi` and
`psi^T C psi`), both antisymmetric as matrices on (index, spinor). The fields
anticommute, so the internal mass matrix must be **symmetric**. A Dirac-type
pairing of the field with itself vanishes by handedness.

Symmetric / antisymmetric invariant bilinears on the 16 and the maximal rank
of a symmetric invariant mass matrix. Two methods agree in every row (explicit
null space of the invariance equations with explicit generators; Weyl-formula
singlet counts in `Sym^2` and `Lambda^2`). The rank is exact: an exhibited
invariant matrix attains the Cartan upper bound **[computed + proved]**.

| unbroken algebra | dim | sym | antisym | max rank = components gapped | 16 equivalent to 16bar |
|---|---|---|---|---|---|
| so(10) label (complexified spin(6,4)) | 45 | 0 | 0 | 0 | no |
| so(6)+so(4) = su(4)+su(2)+su(2) (compact residual) | 21 | 0 | 0 | 0 | no |
| su(3)+su(2)+su(2)+u(1) (left-right symmetric) | 15 | 0 | 0 | 0 | no |
| su(3)+su(2)+u(1)+u(1) | 13 | 0 | 0 | 0 | no |
| su(3)+su(2)+u(1) (hypercharge-type) | 12 | 1 | 0 | 1 | no |
| su(3)+u(1) (colour-and-charge) | 9 | 6 | 4 | 16 | yes |
| so(6)+so(3) = su(4)+su(2)_diag | 18 | 1 | 1 | 16 | yes |
| so(5)+so(4) = sp(4)+su(2)+su(2) | 16 | 2 | 0 | 16 | yes |

* At the hypercharge-type level only the neutral singlet component can be
  gapped; 15 components stay massless and charged, i.e. option A again for
  them, which fails.
* At the colour-and-charge level the 16 is: two conjugate pairs of colour
  triplets (charges -1/3 with +1/3, and +2/3 with -2/3), one conjugate pair of
  charged singlets (-1 with +1), two neutral singlets **[computed]**.
* The last two rows are the stabilisers of a non-null fibre vector lying in
  the so(4) block or in the so(6) block. `Sym^2 16` is `10 + 126`-type, and a
  10-type order parameter already gives rank 16 **[computed for the two
  stabilisers; the identification with a vector order parameter inferred]**.
  So the helicity-3/2 multiplet can be gapped with a non-abelian algebra of
  dimension 18 or 16 unbroken. This corrects the expectation stated in the
  task and in `predictions_before_run.txt` P6 predicted it.

### (b) Goldstone-type spin-1/2 fields

A gauge-type vector-spinor component in the irrep `rho` of the unbroken
algebra needs a spin-1/2 field shifting with the parameter: right-handed in
`rho`, equivalently left-handed in the conjugate irrep. Our spin-1/2 fields
are left-handed in the 16 (`nu`, `chi`) and left-handed in `10 x 16bar`
(= 16 + 144bar). **[computed]**: for one 16-type field, the number of
vector-spinor components with a partner of the right type is 0, 0, 0, 0, 1,
16, 16, 16 in the order of the table: exactly the maximal mass rank. This is
not a coincidence **[proved]**: the partner of `rho` must lie in the conjugate
irrep inside the 16, which is the same condition as the mass pairing.

At the colour-and-charge level 16 and 16bar are equivalent, so left-handed
16-type fields serve for all 16 components. The fibre-index field supplies
further candidates there (5 to 8 additional left-handed Weyl fields of each
irrep; table `colourAndChargeLevelSpinHalfMultiplicities`).

Families eaten **[proved from the count of states]**: one Weyl spin-1/2
component per gapped vector-spinor component (2 + 2 states make the 4 of a
massive spin-3/2 Majorana-type field; a conjugate pair makes 8). Gapping all
16 removes 16 Weyl components = one 16-equivalent.

| reading | spin-1/2 16-type fields before | after |
|---|---|---|
| label | 2 | 1 |
| residual group | 3 per class | 2 per class |

Caveat: which combination is eaten is not determined; and at any level where
all 16 components can be gapped the remaining spin-1/2 fields also admit
invariant mass terms (the 16 is self-conjugate there), so "after" counts
fields not removed by this mechanism, not protected families.

### (c) Massive charged spin-3/2 **[literature; nothing computed here]**

* Rahman, lectures, PoS Modave VIII (2012) 004, arXiv:1307.3199 - sections
  3.1.3, 3.2, 4 (opening), 5, 6 (opening) read in full text. Statements: no
  massless particle of spin >= 3/2 can have minimal coupling to a vector field
  in flat space; a massive charged field of spin >= 3/2 with minimal coupling
  propagates superluminally even for arbitrarily small background invariants
  and stops propagating at a critical field of order mass squared over charge;
  the pathology persists for a wide class of non-minimal generalisations;
  cures are specific non-minimal terms, or a broken extended local fermionic
  symmetry containing the helicity-2 field in which charge and mass are tied
  together; a local effective description has a cutoff bounded by
  `m e^(-1/(2s-1))`.
* Henneaux, Lucena Gomez, Rahman, JHEP 08 (2012) 093, arXiv:1206.1048 -
  abstract, introduction, spin-3/2 section and the end of the second-order
  section read in full text. Statements: minimal coupling of a massless
  spin-3/2 field is ruled out; the one-derivative Pauli-type vertex deforms
  the gauge algebra and is obstructed at second order unless a new dynamical
  field (the helicity-2 field) is added or locality is given up.
* Boulanger, Julia, Traina, arXiv:1802.02966 (2018) - first half of the full
  text, read through an automated summary with short quotations, not line by
  line. Statements: coupling two or more real massless vector-spinors to
  vector gauge fields requires the helicity-2 field; charge requires mass-like
  terms and a negative cosmological term; with three, one massless spin-1/2
  field is required as well. Their assumptions include at most one spin-1/2
  field, so the result is not a classification covering our content.
* Porrati, Rahman, Phys. Rev. D 80 (2009) 025009 - abstract only. A massive
  charged spin-3/2 Lagrangian with chosen non-minimal couplings propagates
  causally in a constant external background without extra fields.
* Deser, Pascalutsa, Waldron, Phys. Rev. D 62 (2000) 105031 - abstract only
  (paraphrased by the fetch tool). None of the non-minimal models considered
  there removes the acausality of the minimal one.

What a resolution requires: specific non-minimal couplings (shown for
constant backgrounds only, in the abstract read), or an embedding in a theory
with a helicity-2 field and a broken extended local fermionic symmetry with
at most 8 generators. Can our content supply it? Non-minimal Majorana-type
Pauli invariants exist once the 16 is self-conjugate (4 at the two
vector-stabiliser levels, 14 at the colour-and-charge level **[computed]**),
so the first route is not excluded by representation theory; whether suitable
coefficients exist for a field in these representations of a non-abelian
algebra is **[unresolved]**. The second route is excluded by the counting of
section 2. The tuned free massive structure (mass word relative to the
kinetic word) was **not** computed here **[recalled]**.

## 4. The draft's full spinor (task item 4)

A full (non-chiral) one-form spinor gives right-handed vector-spinors in
`16 + 16bar`.

* Massless members: the phase662 analysis applies to each Weyl vector-spinor,
  and the obstruction of section 1 is an identity for any handedness
  **[computed; application to the draft inferred]**.
* Symmetric invariants on `16 + 16bar` **[computed, two methods]**: 1 under
  the label algebra, 2 under the residual algebra; maximal rank 32. A
  Dirac-type mass exists with the internal algebra unbroken. The obstruction
  is then replaced by the massive-charged-spin-3/2 problems of 3(c).
  Whether the draft's own operator contains this pairing is not determined
  here **[unresolved]**. Its spin-1/2 content is vector-like too, so partners
  of the right type exist.

The text (document search for "Rarita", "3/2", "imposter", "acausal", "Velo",
"consisten"):

* Section 2.5: "One of the goals of GU is to ensure that the bundles for
  spinors and Rarita-Schwinger matter do not vanish in the absence of a
  metric."
* Section 9.3, after eq. 9.17: the fermion multiplet "contains three
  generations of observed Fermions as well as [...] Rarita-Schwinger matter
  and more".
* Section 11.1, eq. 11.1: "a second piece giving the pure Rarita-Schwinger
  spin 3/2 representation corresponding to the sum of the highest weights of
  the factors".
* Section 12.5, table 12.9: naive spin "1/2, 3/2", name
  "'Dirac-Rarita-Schwinger'", fields "nu, zeta", order 1.
* Section 12.8 (paraphrase): the fields nu and zeta are suggested as carriers
  of a fermionic symmetry acting on the space of connections rather than on
  space-time.
* Section 12.10: "the so-called third generation of matter is instead part of
  pure Rarita-Schwinger Spin-3/2 matter on Y".

No passage addresses the consistency of a charged spin-3/2 field coupled to
the gauge field. This is a statement about a document.

## 5. Controls (task item 6)

Free variation zero at `A = 0`; uncharged field: zero; vector-like `R + Rbar`:
invariant pairing of full rank 32; colour-and-charge decomposition into
conjugate pairs listed; every count by two independent methods; maximal ranks
closed by an upper bound; the content `10 x 16bar` reproduces phase662 (the
16 once under the label algebra; each residual class twice; six irreducible
types of total dimension 160); subalgebra dimensions, generator spans and
Weyl-group orders (1920, 96, 24, 12, 12, 6, 48, 32) checked.

## 6. Verdict (task item 5)

(i) **Option A: impossible within the content.** Reasons: non-zero
obstruction [computed]; zero invariants for every order-g route at the label
and residual levels [computed]; 16 > 8 [recalled theorem]; flat-space
no-minimal-coupling results [literature, read].

(ii) **Option B: possible only where the 16 is self-conjugate under the
unbroken algebra.** On the hypercharge chain: only at the colour-and-charge
level. In general: already at the stabiliser of a non-null fibre vector. One
16-equivalent of spin-1/2 fields is eaten: label 2 -> 1, residual 3 -> 2 per
class.

(iii) **Our single-handedness construction: conditionally viable, not
established.** Conditions:
1. there is no consistent massless phase with the residual algebra unbroken;
   the construction must be defined with the internal algebra already broken
   to a subalgebra under which the 16 is self-conjugate;
2. a symmetric (10-type or 126-type) order parameter exists and couples to the
   vector-spinor; none has been exhibited in our construction;
3. the vector-spinor mass is tied to that breaking, so all 16 components sit
   at or below the breaking scale times a coupling [inferred];
4. the massive charged spin-3/2 field is causal with suitable non-minimal
   couplings in these representations [unresolved], or is accepted as an
   effective description with a cutoff parametrically close to its mass
   [literature];
5. the free massive structure is healthy [recalled, not computed];
6. the earlier open points stand (the two unfixed constants of phase661,
   fibre dependence).
The chirality protection that motivated single handedness is lost exactly
where the vector-spinor can be gapped.

(iv) **Draft's full-spinor content:** the massless charged case fails in the
same way; the massive case is open without breaking the internal algebra
because the content is vector-like, subject to 3(c). Not settled here; the
text does not address it.

(v) **Rigid structural output, a property of OUR construction:** the
helicity-3/2 multiplet cannot remain massless and charged; it can be gapped
only by a symmetric order parameter making the 16 self-conjugate, and gapping
it removes exactly 16 spin-1/2 Weyl components (one 16-equivalent). Along the
hypercharge chain the number of gappable components is 0, 0, 0, 1, 16.

(vi) **Hand-made inputs and recalled results:** the list of six Pauli-type
words; the derivative/dimension-counting argument for the routes; the choice
of subalgebras and the chain; the labels B-L, Y, Q (labels of subalgebras
only); the multiplet-structure theorem and the compactness requirement
(recalled); the state count of a massive spin-3/2 field (recalled); the
literature statements of 3(c) as read; the phase660-662 content tables.

## 7. Predictions (`predictions_before_run.txt`)

Held: P1 (c = i), P2, P3, P5, P6 (all eight rows, including the two extra
rows and their sym/antisym splits), P7, P8, P9, P10, P11 (12 adjoint-type
pieces at the colour-and-charge level), P12, P13. **Refuted in part: P4** -
the zeros held, but the residual count of the compensating gauge-field
variation is 4, not 3 (su(4) acts on both classes).

## 8. Run history

* Before the first build, by inspection: an unused variable, an awkward
  expression and two unused members were removed and one return type was
  corrected. Build 1 succeeded.
* Run 1: 25/26. **B11 failed**: it asserted the predicted value 3 for the
  residual count of invariants in `16bar x 16 x adjoint`; the computed value
  is 4. The assertion now states 4 and says so; P4 is recorded as refuted in
  that part. No criterion was changed; the count is not used in any verdict.
* After run 1 the wording of A6 and A7 was made more precise (A6: constant F;
  A7: the test cannot isolate the helicity state). The conditions were not
  altered.
* Run 2: 26/26. No check was weakened to rescue a result.

## 9. Least certain

* Option A rests on a recalled theorem and on literature whose assumptions
  (flat space, locality, limited spin-1/2 content in one source) do not cover
  our content exactly. The computed part shows only that the standard routes
  are closed at order g; it is not a cohomological classification.
* The derivative/dimension-counting argument for the list of routes is a hand
  argument.
* "Families eaten = one 16-equivalent" assumes the standard state count and a
  Stueckelberg-type description; the free massive structure was not computed.
* The operator model replaces covariant derivatives by matrices; an abelian
  field strength is represented only through the numerical-F form of the same
  tensor identity.
* Whether a suitable order parameter exists in our construction, and the
  causality of the resulting massive charged field, are untouched.
