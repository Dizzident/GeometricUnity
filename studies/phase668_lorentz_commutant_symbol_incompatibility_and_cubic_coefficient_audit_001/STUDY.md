# Phase668 — Lorentz commutant, symbol rank versus formal self-adjointness, and the cubic coefficient

**Status of this document.** OUR analysis of three mathematical claims about
constructions built in this repository from the April 2021 draft. It is not
the author's theory and nothing here is a validated statement about nature:
no external data are used, no units appear, nothing is compared with anything
outside the draft's own text. `promotedPhysicalMassClaimCount = 0`. Not wired
into the generator, traversal, package or integrity surfaces; writes only
inside its own directory.

**History.** Three claims were raised by an independent reviewing agent. They
were first tested independently in Python outside the repository on
2026-12-10 (exploration "x669": its predictions, scripts and outcome file).
This study PORTS that exploration into one exact C# program and re-derives
the load-bearing computations with its own code; it does not transcribe the
exploration's numbers. Where it goes beyond the exploration this is said.

Labels: **[proved]** exact computation plus a short argument given here;
**[computed]** exact computation (integers, rationals, characters);
**[mod p]** rank modulo two labelled primes (a lower bound for the true rank;
exact whenever it equals the structural maximum); **[sampled]** finitely many
members of a family; **[hand-derived]** argument not machine-checked;
**[inferred]**; **[recalled]**; **[not ported]**.

Run (112 s wall on 4 threads, peak working set about 1 GB, 37/37 checks):

```
cd studies/phase668_lorentz_commutant_symbol_incompatibility_and_cubic_coefficient_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase668_lorentz_commutant_symbol_incompatibility_and_cubic_coefficient_audit_001/Phase668LorentzCommutantSymbolIncompatibilityAndCubicCoefficientAudit.csproj
```

Outputs: `output/lorentz_commutant_symbol_incompatibility_and_cubic_coefficient_audit.json`
and `..._summary.json`. Arguments `part1`, `part2`, `part3` run one part and
write nothing. Own sources: `Cl.cs` (Clifford signs, modular and fraction-free
linear algebra), `Part1.cs`, `Part2.cs`, `Span.cs`, `Part3.cs`, `Program.cs`.
Linked read-only: phase632 `Core.cs` (the 20 base operators), phase633
`Exact.cs`, phase636 `Engine.cs`/`Exact.cs`, phase637 `Alg.cs`/`Model.cs`,
phase652 `Geometry.cs`, phase654 `Exact.cs`/`Engine.cs`/`Gu.cs`/`Controls.cs`/
`HSector.cs`, phase655 `Bg.cs`/`Pencils.cs`. Nothing linked was modified.
`exploration_scripts/` holds the exploration's Python (scripts only);
`predictions_before_run_x669.txt` is its prediction file verbatim;
`predictions_before_run.txt` is this study's own, written before its first run.

## 0. Short answer

1. **Commutant.** The diagonal so(1,3) inside so(7,7) (acting on the tangent 4
   and on Sym^2) has commutant of dimension 32 in End(128), with real
   structure M_2(C)^4; its Lie algebra is gl(2,C)^4. **No real form of a
   complex simple Lie algebra of rank >= 2 commutes with it on the 128.**
   **[proved]** Limits in section 2.
2. **Symbols.** Inside the 16-dimensional span of the shape of draft eq. 9.3,
   the operators with a formally self-adjoint first-order part are exactly
   the 2-dimensional family (alpha + beta Omega)E3A, and EVERY member of it
   has a symbol kernel strictly larger than gauge, in definite and in
   indefinite signature. "Formally self-adjoint AND symbol kernel = gauge" is
   empty in the span. **[proved at the covector e0; ranks elsewhere computed
   / mod p]** The exploration had this as sampled plus a hand lemma; the
   proof here does not use the lemma.
3. **Cubic coefficient.** Phase655 used `(1/3)[T,T]` with the graded bracket
   `[T,T] = 2 T^T`, i.e. `(2/3) T^T`, twice the transgression value
   `(1/3) T^T`. **[computed with the linked phase655 code]** Rerun of its
   chiral branch with the coefficient as a parameter: the lemma `V(T0) = 0`,
   `K = 0`, the T-block pencils, the healthy set and the on-shell kernels are
   unchanged; the amplitude and the Einstein-type coefficient change from
   `kappa/16` to `kappa/8`; shell positions of the non-chiral members move
   and one shell of the first-type single operators disappears.
4. **Disagreements with the exploration: none in any number.** Additions and
   sharpenings: sections 2.4, 3.5, 3.6, 4.4, 4.6.

## 1. Conventions

* Clifford monomials `e_J`, J a bit mask, generators in increasing order;
  `e_I e_J = Sign(I,J) e_(I xor J)`. Part 1 uses generators with squares
  `q = [1,-1,-1,-1 | -2,-2,-2, 2,2,2, 2, 6, 12, 4 - 16 lambda]` (tangent, then
  the Sym^2 basis `h01,h02,h03,h12,h13,h23,d1,d2,d3,eta`); Parts 2 and 3 use
  unit squares in the stated signature.
* so(1,3) acts on the tangent 4 by `v -> A v`, on Sym^2 by
  `h -> -(A^T h + h A)`; `G_lambda(h,k) = tr(eta h eta k) - lambda tr(eta h) tr(eta k)`.
* Characters: so(1,3)_C = sl2 + sl2, irreducibles `(j1, j2)`.
* Symbols on `V = R^14 (x) Cl`, index `(b, J)`, covector p with lower
  components: `(L t)_j = sum sigma_a sigma_b p_a Gamma_jab t_b`,
  `(R t)_j = sum sigma_a sigma_b p_a t_b Gamma_jab`; `L', R'` the same with
  `Omega Gamma_jab` (Omega the volume monomial). `E3A = -(L+R)`,
  `E3C = i(L-R)` on the u-type real form, `OmegaE3A = -(L'+R')`,
  `OmegaE3C = i(L'-R')`. Pairing `<s,t> = sum_j g^{jj} (-scalar part of s_j t_j)`.
  Gauge directions: `p (x) X`. `dim V = 229376`, gauge 16384, largest possible
  rank 212992.
* Part 3: `T^T` is the wedge with the matrix product, `(T^T)_{mu nu} = [T_mu, T_nu]`;
  the graded bracket of one-forms is `[T,T] = 2 T^T`; `F_{B+T} = F_B + d_B T + T^T`.
  `c3` always denotes the coefficient of the GRADED bracket: recorded 1/3,
  transgression 1/6.

## 2. Part 1 — commutant of the diagonal Lorentz algebra

### 2.1 Embedding **[computed]**
`G_lambda` is invariant as a polynomial in lambda (both coefficients vanish
for all six generators on all pairs of basis tensors). The fibre basis is
orthogonal for every lambda with norms `-2,-2,-2,2,2,2,2,6,12, 4 - 16 lambda`.
The six 14 x 14 matrices contain no lambda, preserve `diag(q(lambda))`
identically in lambda and close with the structure constants of the 4 x 4
matrices. The spin lift `S(M) = (1/4) M^r_c gamma_r gamma^c` satisfies
`[S(M), gamma_c] = M gamma_c` exactly.

### 2.2 Characters **[computed, exact weight multiplicities]**
* `128 = 2 x [(2,1/2)+(3/2,1)+(3/2,0)+(1,3/2)+(1,1/2)+(1/2,2)+(1/2,1)+(0,3/2)]`;
  each half-spinor 64 contains each of the eight once.
* Internal 32 (spinor of the fibre so(10)) `= 2 x [(3/2,1/2)+(1/2,3/2)]`.
* Invariants in `Lambda^d(14)`, d = 0..14: `[1,1,0,0,4,7,3,0,3,7,4,0,0,1,1]`, total 32.
* Tangent-only Lorentz algebra (trivial on the other ten axes):
  `128 = 32 x (1/2,0) + 32 x (0,1/2)`, commutant dimension 2048.
* Larger field spaces (max multiplicity, sum of squared multiplicities):
  `14 (x) 128`: (16, 1840); `4 (x) 128`: (6, 240); `14 (x) 16384`: (968, 8144192).

### 2.3 Explicit commutant, lambda = 1/2, signature (7,7) **[computed]**
The common kernel of the six `ad(S)` on the degree-d monomials is found by
exact elimination modulo `p = 2147483629` (components of the sparsest
generator first, then the other five restricted to the running kernel); the
mod-p dimension is an upper bound for the rational one. Each basis vector is
lifted by rational reconstruction and verified in integers against all six
generators. Result: 32 independent exact invariants, by degree
`[1,1,0,0,4,7,3,0,3,7,4,0,0,1,1]` = the character count.
* The 32 close under Clifford multiplication (every product reconstructed).
* Trace form (scalar part of `x y`): inertia (16,16).
* Centre: dimension 8, trace inertia (4,4).
* Derived Lie algebra: dimension 24; Killing form on it: inertia (12,12).
* **[proved from these]** a semisimple real algebra of dimension 32 whose
  centre is commutative semisimple of dimension 8 with inertia (4,4) (so
  C^4) and whose derived algebra has dimension 24 is M_2(C)^4.
* Even invariants: 16, pairwise commuting; the volume element squares to
  `192^2 > 0`; the two half-spinor projectors split them 8 + 8, each with
  trace inertia (4,4): on a single half-spinor 64 the commutant is abelian of
  dimension 8, C^4. (The exploration had this item from characters only.)
* Invariants commuting also with `gamma(p)` for all p in the tangent 4:
  dimension 8, derived dimension 6 (gl(2,C)); for all p in R^14: dimension 1.
* lambda = 1/5 (signature (8,6), q_eta rescaled to 20): the same counts and
  inertias for the invariant subalgebra (reported as such; in that signature
  the Clifford algebra is not a real matrix algebra on a 128).

### 2.4 The proved statement and its limits
**Proved.** The Lie algebra of the commutant of the diagonal Lorentz algebra
in End(128) is gl(2,C)^4. A simple real Lie subalgebra projects injectively
into one sl(2,C) factor, so it is su(2), sl(2,R) or sl(2,C) regarded as real.
Hence no rank-two-or-higher simple internal factor (no real form of a complex
simple Lie algebra of rank >= 2, all of which have dimension >= 8) commutes
with the diagonal Lorentz algebra on the 128. Wording note: the exploration's
"no simple Lie algebra of rank >= 2" needs this reading, because sl(2,C) as a
REAL Lie algebra is simple and is present.

**Limits.** (i) On reducible field spaces Lorentz covariance alone does NOT
exclude larger commutants: multiplicities reach 16, 6 and 968 in the tables
above, so gl(m) with m >= 3 survives there; excluding it needs invariance of
the kinetic operator, which is computed here only for the 128 (commuting with
the Dirac-type symbol). (ii) The premise that the unbroken algebra is the
diagonal one is geometric, taken from the earlier study of the literal
connection; it is not computed here.

## 3. Part 2 — symbol ranks versus formal self-adjointness

### 3.1 Ranks
The symbol matrices split into equal dense blocks (13 x 13 for an axis
covector without the volume-element operators, 26 with them; 56 and 112 for
covectors with two and three components). 95 (signature, covector, member)
cases **[mod p, two primes `2147483629`, `2147483549`, i -> a root of -1]**:

| covector | members | rank | kernel beyond gauge |
|---|---|---|---|
| non-null, (7,7) (8,6) (14,0) (0,14) | E3A, E3C, OmegaE3A, OmegaE3C, (2+Omega)E3A | 122850 | 90142 |
| non-null, same | E3A + r E3C, r in {1, 2, 1/2, -1, 5/3, 7, 1/100} | 212992 | 0 |
| non-null, (7,7) | (1 +- Omega)E3A | 106496 | 106496 |
| null e0+e13, (7,7) (8,6) | E3A, E3C, (2+Omega)E3A | 122850 | 90142 |
| null, same | mixtures, "L alone" | 122880 | 90112 |
| null, (7,7) | (1 +- Omega)E3A | 86016 | 126976 |

Oblique covectors `2e0+e13` in (7,7) and `2e0+e1-3e5` in (14,0) give the
non-null values. Every value 212992 is exact (a mod-p rank cannot exceed the
true one and 212992 is the structural maximum).

**[computed, exact over Z]** fraction-free elimination on all blocks: at e0 in
each of the four signatures E3A, E3C/i, OmegaE3A, OmegaE3C/i, (2+Omega)E3A
have rank exactly 122850 and "L alone" exactly 212992; (1 +- Omega)E3A in
(7,7) exactly 106496; at the null covector in (7,7) E3A exactly 122850, "L
alone" and `L + 2R` exactly 122880.

**Consequence.** No member is elliptic modulo gauge in (7,7) or (8,6) in the
strict sense (every non-zero real covector); generic mixtures are so only in
definite signature. **[mod p for the complex mixtures at the null covector,
exact for the real members]**

### 3.2 Exact exceptional locus of the pure pencil **[computed]**
`det(L_b + z R_b)` on all 16384 blocks of size 13 (exact integer determinants
at 14 points, exact interpolation and division), (7,7) at e0 and e13, (8,6)
and (14,0) at e0: every determinant is a constant times `(z-1)^a (z+1)^b`
times at most one of

`z^2 +- 12 z + 1,  3 z^2 +- 34 z + 3,  z^2 +- 10 z + 1,  z^2 +- 8 z + 1,  3 z^2 +- 16 z + 3`,

all palindromic with positive non-square discriminant. `L` alone and `R`
alone are invertible on every block. For a real Cl member
`a {Gamma,.} + b [Gamma,.]` this gives the further exceptional ratios
`(b/a)^2 in {5/7, 7/10, 2/3, 3/5, 5/11}` and reciprocals. For the u-type
family `z = conj(c)/c` is unimodular, so only `z = +-1` (E3A, E3C) occur.

### 3.3 The u-type family **[sampled; lemma hand-derived]**
`alpha E3A + beta OmegaE3A + gamma E3C + delta OmegaE3C` at e0: (7,7), all
170 members of `{-1,0,1,2}^4` up to sign, two primes; (8,6), 79 members, one
prime (not in the exploration): the kernel exceeds gauge exactly when
`alpha gamma = Omega^2 beta delta` (`Omega^2 = +1` in (7,7), `-1` in (8,6));
122850 on the locus, 106496 on its chiral sub-locus, 212992 off it. Fifteen
zero patterns of the chiral coefficients confirm that the rank drops to
106496 exactly when `N_L = N_R = 0`. The statement that the rank depends only
on `N_L : N_R` is the exploration's hand-derived lemma.

### 3.4 Other counts **[computed, exact]**
* Covector-independent part of the kernel (common kernel of `sigma(e_a)`,
  a = 0..13): E3A 119, E3C 119; `L + 2R`, `L` alone and the u-type mixture
  `E3A + 2 E3C`: 0; (7,7), (8,6), (14,0).
* Coefficient algebra k (degrees 1, 2 mod 4): E3A preserves k and its
  complement p; every entry of `L - R` exchanges them, so only E3A-type
  members exist on k. Rank on `R^14 (x) k`: 60580 of 113792 (gauge 8128,
  kernel beyond gauge 45084); on p: 62270 of 115584 (gauge 8256, 45058).

### 3.5 The 16-dimensional span, from phase632's own tables
The exploration rebuilt the 20 raw operators from their verbal definitions.
Here the linked phase632 tables are used directly, as symbols
`sigma(e_a) t = O(e_a ^ t)` on the real basis, in (7,7) and (14,0).
* **[computed]** exactly 4 linear relations, each verified on ALL 229376
  columns and all 14 axis covectors; span dimension 16.
* **[computed]** `L^T = -R` and `L'^T = -R'` under the pairing, entry by
  entry at all 14 axes, in (7,7), (8,6), (14,0).
* **[proved: sample gives the upper bound, verified members the lower]**
  symbols antisymmetric under the pairing (formally self-adjoint first-order
  operator): exactly 2 dimensions, `(alpha + beta Omega)E3A`; symmetric:
  exactly 2, `(gamma + delta Omega)E3C`; gauge-perpendicular: exactly 4.
* In (7,7) this study's `E3A, E3C, OmegaE3A, OmegaE3C` equal, with factor 1,
  the members phase655 names so. **New:** in (14,0) the same operators lie in
  the span with DIFFERENT coefficients; the named coefficient vectors are
  specific to (7,7).

### 3.6 The incompatibility **[proved at e0]**
On each of 24 blocks (size 26) at e0, in each of the four signatures, the
integer matrices `(L+R) + t (L'+R')` and `(L-R) + t (L'-R')` are singular
(exact rank; deficiency 11) at t = 0..26 and at t = infinity. A determinant
of degree <= 26 in t with 27 zeros vanishes identically. So every
`(alpha + beta Omega)E3A` and every `(gamma + delta Omega)E3C`, real or
complex parameters, has a symbol kernel strictly larger than gauge at e0.
With 3.5: **within the span, "formally self-adjoint AND kernel = gauge" is
empty.** The exact value 122850 for every member of the family remains
sampled plus the hand lemma; the emptiness statement does not need it.

### 3.7 Comparison with the draft's text
Verified lines of the text mirror: 2212–2213 "By the calculus of variations
we obtain Euler-Lagrange Equations of the form:"; 2231–2232, eq. 9.7,
`dI/ds = < alpha, Shiab F_A + * kappa1 T > = < alpha, Upsilon >`; 3399–3402,
summary item x, "...Upsilon = 0 carries an elliptic deformation complex in
Euclidean signature once the redundant Euler-Lagrange equations are
discarded".

Statement (about this computation and those lines only): for every operator
in the span of the shape of eq. 9.3 the two assertions are incompatible at
principal-symbol level. **Caveats, the exploration's own:** whether the
draft's deformation complex, with the group-valued field included, has
exactly this symbol is not settled; the ratio lemma is hand-derived.

## 4. Part 3 — the cubic coefficient

### 4.1 Text **[verified line by line]**
`(1/3)[T,T]`-type prints: eq. 9.4 (lines 2170–2173), its expanded form
(2186/2190), and before eq. 12.4 (2962–2965). `(1/3) T ^ T`: eq. 12.4
(2994–2996), aligned under `(1/2) < A, dA + (2/3) A ^ A >` (2990–2991). The
only bracket the draft defines is the commutator of algebra elements (3457,
eq. 12.26). `kappa1/2` at 2170–2173 against `kappa1` at 2192.

### 4.2 Algebra **[computed on constant forms; derivative part hand-derived]**
For constant 3 x 3 integer-matrix-valued one-forms on a 3-dimensional base
with the trace pairing: `int_0^1 <T, F_{B+sT}> ds = <T, F_B + (1/2) d_B T + (1/3) T^T>`
`= <T, ... + (1/6)[T,T]>`; and for `I_c = <T, F_B + (1/2) d_B T + c T^T>`,
`dI_c[t] = <t, F_{B+T}> + (3c - 1) <t, T^T>`: the variation is the curvature
of the displaced connection only at `c = 1/3`. Constant forms do not
represent the derivative in `d_B`.

### 4.3 What phase655 used **[computed with its linked code]**
Its bracket gives `[theta,theta]_{mu nu} = 2 [theta_mu, theta_nu]` and
`[theta,theta] = 8 x` (tangent part of its unit-curvature two-form); its
cubic functional is `V = (1/3) Phi(T;T,T)` (Euler contraction of its gradient
with theta equals Phi for all 20 base operators; source lines 12, 136, 168
read back). `<theta, O(F_1)> = 12 a`, `Phi(theta;theta,theta) = 96 a`,
`a(E3A) = -1`. Own Clifford code in Cl(1,3): `theta^theta = 2 Gamma2`,
`[theta,theta] = 4 Gamma2`, `F_B = (K/2) Gamma2`, `<theta, E3A(Gamma2)> = -24`,
reproducing `12 a K` and `96 a`. `V_655(theta)` for E3A is `-32 = (2/3) x (-48)`
with `-48` the own value of `<theta, E3A(theta^theta)>`: coefficient 2/3 of
`T^T`, twice the transgression value.

### 4.4 The check
`F_{B + x theta}`: tangent part `(K + 4 x^2) F_1`, zero iff `K = -4 x^2`.
Phase655's displacement equation at kappa = 0: `12 K + 288 c3 x^2 = 0`:
`K = -8 x^2` at the recorded `c3 = 1/3`, `K = -4 x^2` at `c3 = 1/6`.
**Beyond the exploration** (which worked in Cl(1,3)): the Sym^2 part of the
induced curvature (42 components of `F_1`) is not cancelled by any x; "flat"
holds for the tangent part only. `d_B theta = 0` is **[recalled]**; the
exploration checked it symbolically, that calculus is **[not ported]**.

### 4.5 Rerun of the chiral branch with `c3` as a parameter
The exploration used a scaling argument only. Here phase655's `Bg.cs` and
`Pencils.cs` are linked and the cubic term is rebuilt as `c3 Phi`.

| item | recorded `c3 = 1/3` | transgression `c3 = 1/6` | status |
|---|---|---|---|
| `V(T0)`, `[T0,T0]`, `<T0,T0>` | 0 | 0 | unchanged **[computed]** |
| curvature | K = 0 forced | K = 0 forced | unchanged |
| amplitude c | `kappa/(16(a+sb))` | `kappa/(8(a+sb))` | changes |
| Einstein-type coefficient | `kappa/16` | `kappa/8` | changes |
| T block, t–h coupling | — | identical | unchanged **[computed]** |
| h–h block | `(kappa/16) E` | `(kappa/8) E` | changes |
| chirally projected members (6 random) | healthy | healthy | unchanged |
| on-shell kernel, E3A-type / first-type singles | 6 / 10 | 6 / 10 | unchanged |
| kernel with amplitude x 3/2 | 4 | 4 | unchanged |
| null cone of the 8 named cases | — | same kernel, inertia, chains | unchanged |

The exploration's statement "kappa/16 becomes kappa/8 for both c and the
Einstein-type coefficient" is **confirmed**: the linked gradient at
`theta (1 + s Omega)` is `-16 (a_op + s b_op)` times the metric dual of the
background in all 65536 components, so the T equation is
`-48 c3 c^2 (a + s b) + kappa c = 0`; the amplitude of one coefficient does
not solve the other's equations. The Hessian identity
`Hess(c3 Phi)(c that) = 3 c3 c x Hess((1/3) Phi)(that)` is checked against a
direct trilinear Taylor expansion; on shell `3 c3 c = kappa/(16 (a + s b))`
at both coefficients.

### 4.6 What changes for non-chiral members **[computed; not in the exploration]**
Eight named (member, s) cases, linked analyser at both coefficients, plus a
direct cross-check that does not use the analyser (exact kernel dimension at
every rational shell value found at either coefficient). None is healthy at
either coefficient. Structure:
* E3A: shells `u = -125/144` (unchanged), `u = 0` (kernel 20, 6 chains,
  unchanged), and `u = 125/336 -> 125/96` (same kernel and residue inertia).
* OmegaE3A: `u = -125/336 -> -125/96`; `125/144` and the null cone unchanged.
* first[G,C] alone: `u = -17/48 -> -17/24`; `-3/16`, `-9/16` and the null
  cone unchanged; **the shell at `u = 3/16` (kernel 15) is absent at the
  transgression value** (kernel there equals the generic 10; characteristic
  degree 37 -> 32). first[OmegaG,C] alone: mirror image.
So "kernel and Jordan counts" at the null cone survive, the shell SET does not.

### 4.7 Not recomputed
Phase655's 512-sector full-algebra analysis (5 members) and its special
two-operator counter-example; its scan of 1114 cases and its perturbation
test; its R3a/R3b statements with the halved coefficient; its controls. For
the full algebra: the T blocks are identical at both coefficients by the
identity of 4.5, which holds sector by sector, and the elimination does not
involve the h–h coefficient **[inferred, not rerun]**. The chiral rerun here
is the tangent Clifford sector only.

### 4.8 Verdict
Phase655 used twice the transgression value of the cubic coefficient. The
draft's print is ambiguous between two notations (`(1/3)[T,T]` and
`(1/3) T^T` differ by a factor 2 if the bracket of forms is the graded one,
and the draft defines no bracket of forms), but only the transgression value
is consistent with its eq. 9.7 and with the alignment in its eq. 12.4.
Phase655's recorded numbers `kappa/16`, `1/16`, `K = -8 x^2` and its shell
tables for non-chiral members are properties of the doubled coefficient.

## 5. Failures and redefinitions

**Of the exploration (recorded as it reported them).** Two refuted
predictions: P2.2 in part (the exceptional set of the pure pencil is not only
ratio 1; the ten quadratics of 3.2 also occur, and they affect the real Cl
family) and P2.4 (mixtures do NOT keep full rank at null covectors). One
mis-stated stratum: its first label said the rank drops when any single
chiral coefficient vanishes; correct is `N_L = N_R = 0` (its output file
`out_run2a.txt` still carries the superseded label). Redefinitions: a sanity
check that built the volume-element operators by default; three Part 2 runs
added after the null-covector result.

**Of this study, before the final run.**
1. Check P2-10 failed on the first Part 2 run: it demanded that in (14,0) the
   own operators equal the coefficient vectors phase655 names. They do not
   (3.5). The requirement was restricted to (7,7) and the (14,0) finding is
   reported. A redefinition of a check, disclosed.
2. The first Part 3 run crashed: a random chirally projected member had
   `a(m) = b(m) = 0`, hence no branch. Such draws are now redrawn (one was).
3. Run time: the first complete Part 3 run took 284 s because kernels were
   computed at phase655's fractional covectors by rational row reduction.
   Kernels are now taken at five integer non-null covectors with
   fraction-free elimination, and the eliminated-metric check uses an exact
   rank criterion at five covectors plus the linked elimination at one. The
   covectors therefore differ from phase655's.
4. Own prediction Q3.7 (same shell positions for non-chiral members)
   **refuted**: section 4.6. All other own predictions held.
5. Reductions against the exploration: null-covector grid 15 members instead
   of 80; no (3,3) span run; the zero-pattern table at the null covector
   (ranks 61440 / 86014 / 86016) and the Dirac-bilinear invariance algebras
   of its Part 1 are **[not ported]**; exact integer ranks of complex
   mixtures at the null covector are **[not ported]** (mod p only).
6. One process mishap (a kill command that also ended its own shell) cost a
   run and changed nothing.

## 6. What a verifier should re-derive first

1. The adjoint relations `L^T = -R`, `L'^T = -R'` and the 2-dimensional
   antisymmetric locus in the span, with operators NOT taken from this code.
2. The singular 26 x 26 blocks of `(L+R) + t (L'+R')` (section 3.6): one
   block, 27 values of t, any exact tool.
3. The factor 2: `[theta,theta] = 4 Gamma2` against `theta^theta = 2 Gamma2`,
   and that phase655's `V` is `(1/3) Phi` with that bracket.
4. Section 4.6: that the `u = 3/16` shell of first[G,C] is really absent at
   the transgression value (a determinant near `u = 3/16` at both values).
5. The inertia (4,4) of the centre, which is what separates M_2(C)^4 from
   M_2(R)^8.
