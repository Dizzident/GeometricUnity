# Phase651: Dressed Gauge-Coupling Normalisation Audit

**This is our construction "in the spirit of" the April 2021 draft. It is not
the author's theory.** The draft has no positive form on its non-compact
internal algebra, no coset field, no vacuum and no statement about gauge
couplings. The objects audited here are the coset-dressed form of phase640,
the five-form vacuum of phase641 and the joined action of phase644.

**Claim boundary.** Exact rational arithmetic only. No measured value appears
in the program, the outputs or this file, and nothing is compared with
observation. Every number below is a tree-level group-theory value at the
symmetric point of our construction. No scale evolution is performed. Nothing
here is a validated prediction. `promotedPhysicalMassClaimCount = 0`. Not
wired into the generator, traversal, package or integrity surfaces.

Evidence tags: **proved** (short argument given here), **computed** (exact, in
code; "sampled" where only sample points are used), **recalled** (standard or
taken from an earlier phase, not re-derived), **inferred**, **unresolved**.

## Question

At the vacuum, how many independent gauge couplings does the construction
have for the factors of `h = su(3)+su(2)+u(1)`, and what exact tree-level
relations does it impose among them?

## Blunt answer

- The dressed theory has **4 independent two-derivative gauge-kinetic
  invariants** (so(6), su(2)_L, su(2)_R, the 24 non-compact directions), hence
  **3 independent couplings for the massless compact vectors**. Invariance
  under so(6,4) acting on both the connection and the coset field does
  **not** force them equal.
- Phase640's `M_ad(X,Y) = -tr(X sigma Y sigma)` as written is one point of
  that family, the Cartan-involution form with all four coefficients equal.
  Using it alone is a **choice**. With that choice, and only then,
  `g_3 = g_2 = g_1`, `g_1^2 = (5/3) g'^2` and the mixing parameter
  `g'^2/(g_2^2+g'^2)` equals **3/8** at the symmetric point, tree level.
- In general `1/g'^2 = 1/g_R^2 + (2/3)/g_6^2` and
  `sin^2 = c_L / (c_L + c_R + (2/3) c_6)`: **no relation** among
  `(g_3, g_2, g')`. Imposing the one discrete element that exchanges the two
  su(2) factors leaves **one** relation.
- The value 3/8 is the standard group-theory number of this embedding of `h`.
  It is **not distinctive** of the construction.
- The ratio of the gravitational to the gauge coefficients is free
  (phase644). No abelian kinetic mixing at tree level.
- Relating any of this to low-energy quantities needs scale evolution through
  a spectrum with at least six undetermined scales. That is not done, and by
  count it could not be predictive without further input.

## Conventions

`g = so(6,4)`, `eta = diag(+6,-4)`, `k = so(6)+so(4)` (21), `p` (24),
phase640 basis. Adapted basis: so(6) [15], su(2)_L [3] (self-dual part of
so(4), commutes with `J4 = L67 - L89`), su(2)_R [3], p [24].
`T_3L = (L67+L89)/2`, `T_3R = (L67-L89)/2`, `B-L = -(2/3)(L01+L23+L45)`,
`Y = (B-L)/2 + T_3R = -(2 J6 - 3 J4)/6` (phase641's generator in the unit
where the doublet of the vector 10 has `|Y| = 1/2`), `Q = T_3L + Y`.

Kinetic term `L = -(1/4) sum_i c_i F_i(F,F)` with connection `D = d + A` and
`F_i` the block of `-tr_10(XY)`. A generator with `-tr_10(T^2) = 1` (isospin
1/2 on a doublet, colour generators with the usual 1/2 on a triplet) then has
`g_i^2 = 1/c_i`.

**computed**: the stabiliser of `v0 = Re Omega` in `k` is 12-dimensional and
equals `su(3) + su(2)_L + <Y>` with these generators; the explicit 16 of the
linked phase640 spinor has the same `(T_3L, Y, B-L)` multiset as the linked
phase643 state table.

## 1. The dressed form and the count of kinetic invariants

**Theorem (proved).** Let `G` act transitively on `G/K`. A `G`-invariant
kinetic function is a map `phi -> f(phi)`, `f(phi)` a symmetric form on `g`,
with `f(g.phi) = Ad(g)^-T f(phi) Ad(g)^-1`. Evaluating at the base point gives
a `K`-invariant form `f0`; conversely any `K`-invariant `f0` defines
`f(g.phi0) := Ad(g)^-T f0 Ad(g)^-1`, well defined exactly because `f0` is
stabiliser-invariant. So invariant kinetic functions correspond one-to-one to
`K`-invariant symmetric forms on `g`. There is no invariant scalar function of
the coset field alone (transitivity), so the coefficients are constants.
Changing the reference element moves the base point by conjugation and adds
no freedom. Expressions such as `tr(M F M F)`, `(tr M F)^2` or higher orders
in the dressing field are all inside this space.

**Count (computed, full).** `k`-invariant symmetric forms on so(6,4):

| block | so(6) | su(2)_L | su(2)_R | p |
|---|---|---|---|---|
| so(6) | 1 | 0 | 0 | 0 |
| su(2)_L | | 1 | 0 | 0 |
| su(2)_R | | | 1 | 0 |
| p | | | | 1 |

Dimension **4**, no cross terms. On so(4) as one block: 2. The dual (epsilon)
pairing on so(4) is `(1/2)(F_L - F_R)`; it is inside the span, not an extra
parity-odd form. (Agrees with phase640's count of 4; this is not independent
of that phase.)

**Explicit realisation (computed).** Four covariant expressions, with block
coordinates (so(6), su(2)_L, su(2)_R, p) at the base point:

| expression | coordinates |
|---|---|
| `I1 = -tr(F sigma F sigma)` (phase640) | (1, 1, 1, 1) |
| `I2 = -tr(F F)` (undressed) | (1, 1, 1, -1) |
| `I3 = -tr(F sigma F)` | (1, -1, -1, 0) |
| `I4 = Omega^{abcd} (eta F)_ab (eta F)_cd`, `Omega` the four-vector of the negative plane | (0, 1/2, -1/2, 0) |

Rank 4. Each satisfies `I_i(g.phi0)(gXg^-1, gYg^-1) = I_i(phi0)(X,Y)` on all
1035 basis pairs at 3 exact rational group elements (**sampled**: a generic
Cayley transform, a purely non-compact one, their product); with the form
frozen the identity fails. The dressed form has inertia (45,0,0) at every
sampled point. Positivity of the family needs all four coefficients positive
(phase640).

**Which point is phase640's form (computed).** `M_ad(phi0) = -B(X, theta Y)/8`
with `B` the Killing form (`B = 8 tr(XY)`) and `theta` the Cartan involution:
the member (1,1,1,1), inertia (45,0,0). The only member invariant without the
coset field is (1,1,1,-1), the undressed form, inertia (21,24,0).

**Is equality forced? No.** `I3` and `I4` are as invariant as `I1`. The
so(6)/so(4) split needs only the involution. The su(2)_L/su(2)_R split needs
the four-form `omega_phi`, which is defined on the coset of the identity
component.

**The discrete element (computed).** `r` = reflection in `e0` and `e6` lies in
SO(6,4), fixes the involution `sigma0`, reverses `omega0`, and exchanges the
su(2)_L and su(2)_R forms. Forms invariant under `k` and `r`: **3**. Its spin
lift `S = gamma_0 gamma_6` preserves the 16 and preserves the positive spinor
form `M_S(phi0)` by congruence, while phase640's formula
`M_S = B_S Theta(omega)` evaluated on the reversed four-form gives `-M_S`.
So the spinor dressing as built is a function of the oriented datum and is
equivariant under the identity component only. Imposing `r` is therefore an
additional, optional assumption; a gauge theory needs only the Lie algebra.
The five-form vacuum of phase641 is not `r`-invariant (its mirror lies in a
different block: **recalled**).

**Number of couplings.**

| case | kinetic invariants | massless-vector normalisations | relations among (g_3, g_2, g') |
|---|---|---|---|
| Lie algebra / identity component | 4 | 3 | 0 |
| exchange element imposed (`c_L = c_R`) | 3 | 2 | 1 |
| single form (phase640 as written) | 1 | 1 | 2 |

The coefficient of the non-compact block does not enter any massless-sector
entry and there is no k-p cross entry (**computed**); it only rescales the
shell of the 24 massive vectors (phase640: `xi^2 = f^2/a_p`).

Not counted (**inferred**): operators with the coset derivative, e.g.
`F_k . [P_m, P_n]` with `P = M^-1 D M`, are also two-derivative-per-field
invariants. In unitary gauge they are cubic couplings of two massive vectors
to a compact field strength and do not change the normalisation of the
massless kinetic terms. Their number (three, one per compact ideal) was not
computed. Operators with two powers of the five-form multiplying `F F` would
be `h`-invariant rather than `k`-invariant (9 such forms on so(6,4), 7 on
`k`, 3 on `h`: **computed**) and would split everything; they are of higher
dimension and outside this count.

## 2. Gravity link and parity-odd terms

- **recalled** (phase644, section 1; its code is not linked here): the
  first-order gravity coefficient `c_G`, the unit-insertion coefficient, the
  four gauge coefficients and `f^2` are separately invariant terms; the
  gravity term contains no internal connection at any order and the joined
  quadratic symbol has no gravity-gauge cross entry. **The ratio of the
  gravitational to the gauge coupling(s) is a free parameter. 0 relations.**
- Parity-odd terms `f_ab(phi) eps F^a F^b`: the same form space, **4**
  (**computed**). Exactly **1** combination, the undressed invariant form, is
  field independent; its density is a total derivative (**recalled**). The
  other **3** are field dependent. With the exchange element: 3 in total.
  None was added to the action or analysed.

## 3. Embedding indices and the symmetric-point relations

**computed** from explicit generators (`-tr(T^2)`):

| representation | T_3L | Y | T_colour |
|---|---|---|---|
| vector 10 | 1 | 5/3 | 1 |
| half-spinor 16 | 2 | 10/3 | 2 |
| adjoint 45 | 8 | 40/3 | 8 |

Proportional with the common factors 2 and 8. A diagonal and an off-diagonal
colour generator give the same value.

`Y = T_3R + (1/2)(B-L)` with `T_3R` in su(2)_R (norm 1) and `(B-L)/2` in so(6)
(norm 2/3). The massless abelian field is `A = B Y` (the kernel of the vector
mass form is spanned by the unbroken generator; the massive neutral
combination is orthogonal to it in the kinetic form: **proved**, standard), so

    1/g_3^2 = c_6,   1/g_2^2 = c_L,   1/g'^2 = c_R + (2/3) c_6
    sin^2(theta) = g'^2/(g_2^2 + g'^2) = c_L / (c_L + c_R + (2/3) c_6)

(**computed** with the general family at 4 rational points.)

- Single form, `c_6 = c_L = c_R`: `g_3 = g_2 = g_1`, `g_1^2 = (5/3) g'^2`
  (`Y_normalised^2 = (3/5) Y^2`), **sin^2(theta) = 3/8**. Tree level,
  symmetric point, our construction. Cross-check: `sum T_3L^2 / sum Q^2` over
  the 16 is 2 / (16/3) = 3/8.
- Exchange element imposed: one relation,
  `1/g'^2 = 1/g_2^2 + (2/3)/g_3^2`, `sin^2 = 3 c_L / (6 c_L + 2 c_6)`.
- General family: no relation.

## 4. Effect of the non-compact dressing

- In unitary gauge the coset field sits at the base point and the kinetic
  form is the constant block form. Its fluctuations are the longitudinal
  parts of the 24 massive vectors (phase640). There is no k-p cross entry in
  any `k`-invariant form, and no `h`-invariant pairing between compact and
  non-compact blocks either (**computed**), so there is no tree-level kinetic
  mixing between massless and non-compact vectors.
- Abelian mixing (**computed**). Invariant symmetric forms on `h`: 3. On the
  intermediate algebra `su(3)+su(2)_L+u(1)_R+u(1)_{B-L}` (13): 5, i.e. that
  algebra alone would allow one mixing parameter between the two abelian
  factors. On every one of the four `k`-invariant block forms the entry
  between `T_3R` and `B-L` is exactly 0. **No abelian kinetic mixing at tree
  level in the dressed family.** The centraliser of `h` in so(6,4) is
  2-dimensional, inside `k`, equal to `<T_3R, B-L>`: there is exactly one
  other abelian direction and it is a broken generator.

## 5. Honesty

1. **Not distinctive.** The inputs to 5/3 and 3/8 are the generators of `h`
   inside the compact algebra and one overall normalisation. The coset
   dressing, the non-compact directions, the five-form potential and the
   draft's field content do not enter. Any construction that embeds `h` in a
   simple algebra through this chain with one common normalisation gives the
   same numbers (**proved** by inspection of the inputs; the numbers are
   **recalled** textbook values, reproduced here as arithmetic on our
   tables). What is specific to the construction is the negative statement:
   its own invariance does not select the single form.
2. **Symmetric point, tree level only.** Relating the value to low-energy
   quantities requires scale evolution through the intermediate spectrum.
   That is **not done**. No comparison with measurement is made or implied.
3. **Thresholds (recalled counts from phases 640, 641, 645; no numerics).**

| item | undetermined |
|---|---|
| coupling value(s) at the symmetric point | 1 (single form) or 3 |
| dressing scale `f` (24 massive vectors, one shell) | 1 (+1 normalisation) |
| five-form amplitude `v0` (9 massive vectors) | 1 |
| five-form scalars, 243 non-orbit directions | 34 `h`-invariant curvature parameters (at least 5 inside one block) |
| exotic fermion pairing terms | 2 at full invariance; 6 + 2 under `k`; 40 + 6 under `h` |
| heavy neutral singlets | 3 |
| weak-doublet scalar content beyond one light doublet | not determined |

   In the most degenerate reading: at least 6 undetermined scales, 7 unknowns
   with the coupling, against 3 low-energy gauge couplings and at most 2
   tree-level relations. **Evolution cannot be predictive in principle
   without further input**; with the general family there is no relation
   even before evolution.

## 6. Controls (computed)

- Family sums on our tables: phase643 state table `sum T_3L^2 = 2`,
  `sum Y^2 = 10/3`, `sum Q^2 = 16/3`; phase629 weights give 2, 10/3 on the 16
  and 1, 5/3 on the 10. Ratio **5/3** (known answer).
- Invariant-form counts through the same routine: so(4): 2; so(3,1): 2;
  so(2,2): 2; so(3): 1; su(2)_L inside so(6,4): 1; so(5): 1.
- Phase640's form reproduced from the linked code at the base point, inertia
  (45,0,0); invariant form (21,24,0).

## Predictions

`predictions_before_run.txt` was written before any code. P1-P11 held
(P1 is not independent of phase640). P12 (gravity ratio free) and P13
(honesty expectations) are not tested by computation here; they agree with
what phase644 reports and with the argument in section 5. No prediction was
refuted. Agreement mostly checks the code against hand reasoning.

Disclosure: the first run passed 15/15. One check
(`spinor-dressing-depends-on-orientation`) was added afterwards to settle
whether the exchange element is already excluded by the construction's own
fermion term; its outcome was not predicted. No check was altered.

## What remains

- **unresolved**: whether any principle selects the single form. None was
  found; the construction's symmetry does not.
- **unresolved**: the count and effect of the coset-derivative operators of
  section 1.
- Not done: any loop effect, any scale evolution, the spectrum of the
  five-form scalars, the parity-odd terms' dynamics.

## Files

`Program.cs`, `Helpers.cs`; linked read-only: phase629 `Algebra.cs`, phase633
`Exact.cs`, phase640 `Core.cs` and `Model.cs`, phase643 `Alg.cs` (and their
own dependencies from phases 632, 635, 636, 638, 639). Phase641 and phase644
are used through their reported results only; phase641's vacuum and
stabiliser are rebuilt here from its stated conventions. Outputs:
`output/dressed_gauge_coupling_normalisation_audit.json`,
`output/dressed_gauge_coupling_normalisation_audit_summary.json`.

Run from the repo root:

    dotnet run --no-build -c Release --project studies/phase651_dressed_gauge_coupling_normalisation_audit_001/Phase651DressedGaugeCouplingNormalisationAudit.csproj
