# Phase 673 - the link between the two chirality halves of the fermionic operator, and the frozen-symbol shells

**Status of every statement in this file:** OUR frozen-coefficient analysis of ONE
reading of the fermionic operator of the April 2021 draft on ONE fixed
background. Pure mathematics on the fourteen-dimensional total space in
signature (7,7). No measured value, no unit, no comparison with observation.
Nothing here is a statement about nature. `promotedPhysicalMassClaimCount = 0`.

Vocabulary used throughout: *mass-type shell value of the frozen symbol on the
fourteen-dimensional space* (in units `m = n_E/(4 kappa)`, `L = 1`) and *shell
ratio of the construction*.

## 0. Verdict (recorded wording)

1. The mechanism the draft describes in words - a zeroth-order term linking the
   two chiral halves, set by curvature - EXISTS on the literal background for
   the chirally projected members and for the anticommutator-type member of
   the displacement equation (none for the commutator-type member), with
   strength `(n_E/kappa)` times the EINSTEIN TENSOR of the total space, not the
   scalar curvature of the draft's stylised sketch.
2. Whether it produces a shell depends on which printed form of the fermionic
   equation is used (eq. 9.18 read literally: yes; block pattern of the labels
   printed in eq. 9.16: no).
3. The shell ratio `33 : 35` is a parameter-free number of OUR frozen analysis
   of one member under one reading at leading order in `1/kappa`, in a regime
   where that approximation is not controlled. It is NOT promoted, it is not a
   four-dimensional statement and it is not a statement about nature.

## 1. History

* Explored outside the repository on 2026-12-11 (exploration "x674": Python,
  integer matrices, modular linear algebra, Chinese remaindering for
  characteristic polynomials at six momenta, a hand derivation of the chiral
  closed form, floating point for the true root at `kappa = 100`).
* Independently verified the same day by a second agent with its own code
  written from the written definitions (own gamma matrices, own modular
  routines, own geometry by the Nomizu construction).
* Ported EXACTLY here (C#, this folder). The port is a re-implementation with
  a different method (section 3); no number was transcribed as a result. The
  sources' numbers appear in the program only as comparison targets.
* `predictions_before_run_x674.txt` is the exploration's file, verbatim (no
  word needed replacing). `predictions_before_run.txt` is the port's own,
  written before the C# program existed.
* `exploration_scripts/` and `independent_verification/` hold the Python
  scripts of the two sources, copied unchanged (scripts only, no outputs, no
  binary tables; no word needed replacing in them). They are not run by the
  program. `exploration_scripts/e3a_root.py` loads a large table of
  phase671-type data that is NOT part of this folder; it cannot be rerun from
  here and is kept as a record only.

## 2. Setting and conventions (those of phases 665, 671, 672)

* Total space `Y^14` of Lorentzian metrics over flat `R^4`, tautological
  metric, fibre parameter `lambda = 1/2`, `L = n_E = 1`, signature (7,7).
* Orthonormal frame, axis order `e0..e3, S01, S02, S03, S12, S13, S23, D0, D1,
  D2, I`, `eta = (+,-,-,-,-,-,-,+,+,+,+,+,+,-)`.
  **The legs split 5 | 9, not 4 | 10:** the "five" are the four horizontal
  legs TOGETHER WITH the fibre trace `I` (signature (1,4)); the "nine" are the
  traceless fibre legs (signature (6,3)).
* `gamma_a gamma_b + gamma_b gamma_a = 2 cs eta_ab` with Clifford sign
  `cs = +1` unless stated; `gamma^a = cs eta_a gamma_a`;
  `Omega^ = gamma_0 ... gamma_13`, `Omega^2 = 1`.
* Fermionic operator, "eq. 9.18 read literally" with `A = B + T`, frozen at a
  point, on `psi = (zeta_b, nu)`, `1920 = 14*128 + 128` components:

      E_j  = gamma_j^{ab} (d_a + T_a) zeta_b + (d_j + T_j) nu
      E_nu = d^a zeta_a - eps_C T^a zeta_a

  with `gamma_j^{ab} = gamma_j gamma^a gamma^b` for `j, a, b` distinct (the
  totally antisymmetric triple product, coefficient 1: "contraction
  normalisation 1"), `T_a` acting on spinors by matrix multiplication,
  `eps_C = +-1` for the two invariant bilinear forms (both are run),
  `d^a = eta^{aa} d_a`. Symbol `sigma(P)`: `d -> P` (formal real momentum, no
  factor i). Zeroth-order part `M`: the `T` terms. The even background
  connection `B` is dropped (frozen coefficients).
* Displacement solutions (phase671/672, recalled; the coefficients are
  recomputed here, check A2):
  chiral members `T(e^_a) = (n_E/kappa) G_a (1 + s Omega^) gamma_a`
  `= m tau_a (1 + s Omega^) gamma_a`, `m = n_E/(4 kappa)`, `tau = 4G = 21` on
  the five, `15` on the nine; commutator-type member `T = 0`;
  anticommutator-type member, small-displacement root:
  `T_a = t_a gamma_a + O(1/kappa^2)`, `t_a = G_a n_E/kappa` (the "plain link").
* Halves of the link-off operator: inputs `I = {zeta_+, nu_-}`,
  `II = {zeta_-, nu_+}`; outputs `I' = {E_zeta,-, E_nu,+}`,
  `II' = {E_zeta,+, E_nu,-}` (signs = `Omega^`-chirality).
* Invariants of a momentum: `a = P_h.P_h` (five legs), `b = P_f.P_f` (nine
  legs), `P.P = a + b`.

## 3. Method of the port (differs from both sources)

* Gamma matrices are real signed permutations on seven two-dimensional
  "slots"; each slot carries one generator of square +1 and one of square -1.
  For a given momentum the axes of its support are put in the first slots.
  The pi-rotation in the plane of the two axes of an unused slot is then a
  DIAGONAL sign matrix commuting with the operator, so the operator is block
  diagonal after a permutation of the index set: the blocks are the connected
  components of its zero pattern. 64 blocks of dimension 30 for a momentum on
  one axis of each sign; 128 blocks of 15 for the zeroth-order operator alone;
  32 x 60, 16 x 120, 8 x 240, 4 x 480 for larger supports.
* Every block determinant is an exact integer: residues modulo primes just
  below 2^31, Chinese remaindering with as many primes as the Hadamard bound
  of the block requires.
* Polynomial identities: on a family `x e_p + y e_q` each block determinant is
  a polynomial of total degree at most 30 in `(x, y)`; it is recovered from its
  exact values at the 496 integer nodes `i + j <= 30` and compared as a
  polynomial. `m` is restored by homogeneity.
* Passage to ALL momenta: the operator is shown to commute exactly, on the
  1920-dimensional space, with the generators of `so(7,7)` (symbol) and of
  `so(1,4) + so(6,3)` (zeroth-order operators), in the form
  `A(P) u - u A(P) = A(l P)`. The determinant is then a polynomial in the
  invariants `(a, b)` (first fundamental theorem of invariant theory), and the
  two-axis families cover a Zariski-dense set of `(a, b)`.
* Independent of that argument, determinants are computed directly at momenta
  with up to nine non-zero components.
* Different slot assignments are equivalent representations of the same
  simple algebra (unique irreducible module), so determinants do not depend
  on the assignment. This is a standard fact, not machine-checked beyond the
  agreement of all direct determinants with the closed forms.

## 4. The draft passages

Each fragment below is checked by the program at its 1-based line of the text
mirror `docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt`
(normalisation of phase669). The mirror renders the draft's letter for the
connection-type field as `$` and the contraction symbol as `}`.

<!-- quote-table-begin -->
```
L2296 | CONTEXT | fields of the fermionic sector | In the case of the Fermionic content we can at the classical level take fields
L2297 | CONTEXT | fields of the fermionic sector | ν̄, ζ̄, ν, ζ on Y to be four distinct fields when ultimately we will wish to integrate
L2302 | EQ916 | eq 9.16 row 1 | ∗}· $++ ∗} · (d0 + $+− ) $++ d0 + $+− ζ+
L2303 | EQ916 | eq 9.16 row 2 | ∗} · (d0 + $−+ ) ∗}· $−− d0 + $−+ $−− ζ−
L2306 | EQ916 | eq 9.16 row 3 | −$̄++ −d0 − $̄+− 0 0 ν+
L2309 | EQ916 | eq 9.16 row 4 | 0 0 ν− ρ(ε−1 )
L2314 | EQ916 | other versions | noting that other versions of the theory exist including one with a non-trivial
L2315 | EQ916 | other versions | map in the lower right quadrant of the operator.
L2331 | EQ918 | eq 9.18 row 1 | dAω ν + ∗} · dAω ζ
L2336 | EQ918 | eq 9.18 row 2 | d Aω ζ
L2705 | MECHANISM | decoupling | depicted decouples effectively into two separate Dirac like operators, when there
L2706 | MECHANISM | decoupling | is no vacuum expectation value pulling the various sub-fields of $ to values
L2707 | MECHANISM | decoupling | significantly above zero. Thus we assert that a non-chiral total theory splits
L2708 | MECHANISM | decoupling | at the emergent level into two separate chiral theories
L3162 | STYLISED | section 12.9 title | 12.9 Chirality Is Merely Effective and Results From De-
L3163 | STYLISED | section 12.9 title | coupling a Fundamentally Non-Chiral Theory
L3164 | STYLISED | stylised system | Consider a stylized system of equations for a world Y with metric g, having
L3165 | STYLISED | stylised system | scalar curvature R(y), and endowed with a non-chiral Dirac operator operating
L3166 | STYLISED | stylised system | on full Dirac Spinors,
L3171 | STYLISED | eq 12.12 label | (12.12)
L3189 | STYLISED | stylised first-order equation | leading to a stylized massive Dirac Equation with mass m = R(y)
L3191 | STYLISED | stylised first-order equation | background metric for which the scalar curvature R(y) is approximately con-
L3192 | STYLISED | stylised first-order equation | stant in a region under study.
L3193 | STYLISED | decoupling at zero scalar curvature | However, in any region where the scalar curvature was zero or sufficiently
L3194 | STYLISED | decoupling at zero scalar curvature | close to zero,
L3196 | STYLISED | decoupling at zero scalar curvature | the differential equations would decouple as they are only linked by the scalar
L3197 | STYLISED | decoupling at zero scalar curvature | curvature term of order zero.
L3241 | MECHANISM | spinless part of the one-form | Thus, for example, our bundle Ω1 (Y, ad) of ad-valued 1-forms has naive spin
L3242 | MECHANISM | spinless part of the one-form | one, but this disguises the fact that it also contains an invariant subspace that
L3243 | MECHANISM | spinless part of the one-form | derives from Λ1 ⊗ Λ1 ⊂ Λ1 ⊗ Λ∗ . This space of naive spin 1 would appear to
L3244 | MECHANISM | spinless part of the one-form | be truly spinless from the point of view of Y . Thus, in some sense, the field
L3245 | MECHANISM | spinless part of the one-form | playing the role of the fundamental mass for the generalized Dirac equations is
L3246 | MECHANISM | spinless part of the one-form | actually part of the gauge potential.
L3252 | STYLISED | effective chirality | In essence here, a fundamentally non-chiral world of Dirac Spinors in this
L3253 | STYLISED | effective chirality | simplified example would appear chiral in regions of low scalar gravity.
L3365 | MECHANISM | summary item | gravitational regimes, the equations governing the fractional spin
L3366 | MECHANISM | summary item | fields decouple leading to emergent effective chirality that disguises
L3367 | MECHANISM | summary item | the non-chiral fundamental theory
L3370 | MECHANISM | summary item | tually the Vacuum Expectation Value (VEV) of a Field which plays
L3371 | MECHANISM | summary item | the role of a fundamental mass, leading to the light Fermions being
L3372 | MECHANISM | summary item | light in low gravity regimes.
```
<!-- quote-table-end -->

What the text says, and what it does not:

* L2705-2708: the full operator "decouples effectively into two separate Dirac
  like operators" when no sub-field of the connection-type field is pulled away
  from zero.
* Section 12.9 (L3162-3197): a STYLISED two-by-two system in which the two
  halves are linked by a zeroth-order term equal to a quarter of the scalar
  curvature, entering symmetrically. The draft calls it stylised; it does not
  derive it from eq. 9.16.
* L3241-3246: the field playing that role "is actually part of the gauge
  potential": the part of the ad-valued one-form that is spinless from the
  point of view of `Y`.
* L3365-3372: summary item. The subject of the sentence continued on L3370 is
  a named constant of the gravitational equations on L3369, which this study
  does not name; L3368-3369 and the three-way linkage (12.21) at L3248 are
  deliberately not quoted (repository text hygiene). The fragments quoted say
  that the field "plays the role of a fundamental mass" and that the
  equations decouple "in low gravitational regimes".
* The interview transcript of 2025 is NOT quoted here (auto-generated,
  speaker attribution by context). For the author's stated mechanism see the
  IMPLEMENTATION notes of this phase.
* Eq. 9.16 (L2302-2309): in each printed row the derivative `d_0` stands in
  the same column in the one-form block and in the zero-form block; with the
  right-hand vector `(zeta_+, zeta_-, nu_+, nu_-)` the PRINTED labels pair
  `zeta_-` with `nu_-` and `zeta_+` with `nu_+` (check Q2; the same reading is
  in the transcription table of `studies/phase669_*/STUDY.md` and in the check
  against the original PDF recorded in
  `docs/Phases/Implementation/IMPLEMENTATION_P669.md`, both read by the
  porting agent).

## 5. Results

Labels: **[proved]** exact identity plus a stated argument; **[exact]** exact
integer/rational computation; **[exact, samples]**; **[modular]**;
**[float]**; **[inferred]**; **[recalled]**.

### A. Background curvature

* A1 **[exact]** `Ric/g = +1/4` on the five legs, `-5/4` on the nine,
  `R = -10`; Einstein-tensor eigenvalues `G = 21/4` and `15/4`.
* A2 **[exact, on the actual curvature]** `E3A(F_B)_j = -(Ric - R/2 g)_j^k
  Gamma_k` for Clifford sign +1 and `+(...)` for Clifford sign -1;
  `E3C(F_B) = 0` for both.
* A3 **[exact]** the Ricci tensor is not parallel at `lambda = 1/2`:
  `|nabla Ric|^2 = 81/8` against `Ric_ab Ric^ab = 115/8` (contractions with an
  indefinite metric, not norms); both sources agree; at `lambda = 1/5` it is
  parallel (`0` against `175/8`). This is what limits the frozen approximation.
* A4 **[exact at seven values, closed form inferred]** with
  `u = 1/(4 lambda - 1)`: `G_h = (45 - 3u)/8`, `G_f = (35 - 5u)/8`; the trace
  leg stays with the horizontal legs at every value computed.

### B. Chirality blocks of the displacement solutions

* B1 **[exact]** chiral member: `T_s = P_s T P_-s` only, rank 64 per leg, all
  196 products `T_a T_b = 0`: a one-way map.
* B3 **[exact on the background; phase671 proved it on a spanning set]**
  commutator-type member: `E3C(F_B) = 0`, so `T = 0`: no link.
* B2 **[exact]** plain link `t_a gamma_a`: both off-diagonal chirality blocks
  with equal weight, nothing on the diagonal: two-way.

### C. Link off

* C1/C2 **[proved]** `det sigma(P) = 144^64 (P.P)^960` for all `P`; `sigma(P)`
  is invertible iff `P.P != 0`.
* C3 **[exact]** `sigma` has entries only in `I -> I'` and `II -> II'`: two
  decoupled first-order operators whose characteristic set is the null cone.
  **This pairing is NOT the pairing of the labels printed in eq. 9.16.**

### D. Chiral member, link on (reading 9.18-literal)

* D1 **[exact]** `M^` has rank 960 (blocks 896 / 64 / 64) and kills all
  chirality-`s` inputs. The zeta-zeta and nu-zeta blocks map `II -> I'`, the
  zeta-nu block maps `I -> II'` (for `s = +1`): `T_s` is one-way on spinors,
  `M` is NOT one-way on the halves.
* D2/D3 **[proved]**, D4 **[exact, 13 direct momenta]**

      det(sigma(P) + m M^) = 144^64 (P.P)^832 [ (P.P)^2 + 4 m^2 W(P) ]^64
      W(P) = 3789 P_h.P_h + 4005 P_f.P_f ,  3789 = 4*21^2 + 9*15^2 , 4005 = 5*21^2 + 8*15^2

  for both `s` and both `eps_C`; every one of the 64 blocks carries exactly
  one quartic. It vanishes at null momenta.
* D5 **[exact, samples]** for fourteen distinct coefficients
  `W(P) = sum_j (sum_{a != j} tau_a^2) eta_j P_j^2`.
* D6 **[exact]** 64 of the 960 light-cone factors move, 896 stay null (for
  single-class momentum; for mixed momentum the quartic is irreducible in the
  two invariants). **The moved factor is NOT invariant under the orthogonal
  group of the (7,7) metric:** its shell value depends on the direction of the
  momentum between the 3789-type and 4005-type values.
* D7 **[exact; the last line also proved]** only the product of the zeta-zeta
  and zeta-nu blocks gives the moved factor. With all three T-blocks oriented
  as in the pattern of the labels printed in eq. 9.16 the determinant is
  `144^64 (P.P)^960`: no shell. (Trivial, as the verifier remarked: the
  square of `sigma^-1 M` then vanishes.)
* D8 **[exact]** independent of `s`, `eps_C`, contraction normalisation; the
  sign flips with the Clifford sign.

### E. Plain link (reading 9.18-literal)

* E1 **[proved]** leg-by-leg reduction: on `nu = 0`, `gamma^b zeta_b = 0`,
  `sum t_b gamma^b zeta_b = 0`, `P.zeta = 0` the operator is
  `(Pslash + mu_j) zeta_j`, `mu_j = sum t - 2 t_j`; `det_S(Pslash + mu) =
  (mu^2 - cs P.P)^64`. With two-valued coefficients: `mu_5 = 198`,
  `mu_9 = 210` (units `m`), momentum independent.
* E2 **[proved]**

      det(sigma(P) + m M^) = 144^64 [ (198^2 m^2 - P.P)^3 (210^2 m^2 - P.P)^7 C(a, b) ]^64

  with a cofactor `C` of degree 5 in the two invariants, different for
  `eps_C = +1` and `-1` (both recorded in the output, 21 terms each).
* E3 **[exact]** multiplicities (roots of the pencil): `384 + 896 = 1280` at
  generic mixed momentum; `1408` when `P_f.P_f = 0` or `P_h.P_h = 0`. The
  exploration's "1408" was direction-special (the verifier's correction).
  **New in the port:** for `eps_C = -1` the cofactor meets each shell at one
  further isolated value of the invariants: on `P.P = 210^2` at
  `P_f.P_f = -1871541225/6874`, on `P.P = 198^2` at
  `P_h.P_h = -8862327133/47534`. For `eps_C = +1` there is none.
* E4 **[exact, Sturm]** horizontal momentum, `eps_C = +1`:
  `z^4 - 83970 z^3 + 1733961249 z^2 + 646386731100 z + 61478144640000`
  (two positive real roots, two non-real); `eps_C = -1`:
  `z^4 - 68814 z^3 + 1216937601 z^2 - 565816630500 z + 61478144640000`
  (two positive real, two non-real). Nine-leg quartics and five mixed
  quintics per `eps_C` in the output; at `e0 + 2 S01`, `eps_C = +1`, the pair
  is real and NEGATIVE instead of non-real.
* E5 **[exact, 13 direct momenta]**; `sigma^-1 M` is invertible off the null
  cone.
* E6 invariance table **[exact; L by homogeneity]**: the shell ratio of the
  construction `198 : 210 = 33 : 35 = (3 G_h + 9 G_f)/(5 G_h + 7 G_f)
  = (27u - 225)/(25u - 235)` survives the Clifford sign (all shell values flip
  sign), `eps_C`, the contraction normalisation and `L`; it does NOT survive a
  change of the fibre parameter (`9/10` at `1/3`, `81/85` at `1`, `1` at
  `1/5`) nor finite `kappa`.
* E7 **[exact]** with three distinct coefficients (horizontal, trace,
  traceless) the trace-leg shell is absent and the horizontal shell loses one
  power; with fourteen distinct coefficients there is no exact shell; with a
  uniform coefficient one shell.

### F. Endomorphism spectrum

* F1 **[exact]** `x^1024 (x - 396)^256 (x - 420)^512 (x^2 + 4944 x -
  2168640)^64` (units `m`). It is the spectrum of the zeta-zeta block ALONE,
  it depends on identifying outputs with inputs and on the contraction
  normalisation (doubling the contraction doubles every root), and it is NOT a
  shell statement. Only `det(sigma + M)` is basis independent.

### X. Modular cross-check

* X1 **[modular]** full-support momentum, two primes: agreement with the
  closed forms.

## 6. Limits (state these with any use of the results)

1. `sigma(P)` is invertible iff `P.P != 0`.
2. **The frozen-coefficient approximation is NOT controlled where the plain
   link applies.** Shell value squared about `2450 (n_E/kappa)^2` against
   curvature of order 1 to 10; it dominates only for `kappa sqrt(L)/n_E` below
   roughly 15 to 30, while the small-displacement root is certified only from
   `kappa >= 603/8` (phase671), where the shell value squared is at most
   `(44/67)^2`, far below the curvature scale. The chiral solution is exact
   for all `kappa` and can be placed at small `kappa`, but its moved factor is
   direction dependent.
3. The shell is a statement about fourteen-dimensional momentum in signature
   (7,7) with a 5 | 9 split, not a four-dimensional statement; earlier phases
   found no dispersion relation on the base.
4. Everything depends on the reading of the zeta-nu slot (eq. 9.18 literal
   versus the block pattern of eq. 9.16: shell versus none).
5. At finite `kappa` the true root's coefficients on horizontal and trace
   legs differ; the ratio drifts (`0.9351` at `kappa = 100` from the
   exploration's coefficients, **float**) and the 198-type shell loses the
   trace leg (**exact** with three distinct coefficients).
6. In the plain-link case the cofactor has non-real or opposite-sign roots:
   256 of 1920 (2/15) at every direction examined; the cofactor as a whole is
   4/15 of the roots at single-class momentum, 1/3 at generic momentum.
7. Signs of all shell values depend on the Clifford sign convention; the
   chiral moved factor and the plain-link shells have opposite signs.

## 7. Disagreements, corrections, upgrades

* Numbers: **none** between the port and either source.
* New: the extra multiplicity locus for `eps_C = -1` (E3). A float side check
  with the verifier's own gamma construction is recorded in
  `port_side_check_extra_locus.py` (not run by the program; its printed result
  is quoted in the file header).
* Wording: "a quarter of the roots complex or of opposite sign" -> exactly
  2/15; "896 of 960 stay null" is exact for single-class momenta only.
* Upgrades from modular or sampled to exact or proved: `det sigma`; the chiral
  identity; the ranks; the which-blocks table; the plain-link closed form and
  multiplicities; the invariance and degeneracy tables; `E3A(F_B)` on the
  actual curvature. Remaining modular: X1. Remaining float: finite `kappa`.

## 8. Failures and redefinitions

Port: (1) first build failed on two compile errors; (2) first run of part E
stopped with an exception: the cofactor had been normalised by an integer
division that is not exact for other coefficient pairs; redefined as the
primitive integer polynomial; (3) the criterion of E4 ("two non-real roots at
every mixed direction") was false at one direction and was changed to "a pair
that is non-real or negative" after seeing the result; (4) the criterion of
E3 was sharpened after the run showed the extra locus; (5) line numbers of
the passages were first read off by one and corrected before the quote check
ran; (6) the wording of D6 was corrected after the first run; (7) the port's
expectation "no further locus" (75%) failed.

Exploration (its own record): first launch exited at once (missing timing
utility); second launch too slow, stopped by process id; one criterion
evaluated through traces instead of dimensions; cases added after first
results; hand derivation of `W` done after the float run; its expectation of
real shells throughout the plain link failed.

Verification (from its outputs): three-prime and four-prime rational
reconstructions of several cofactors disagreed and were flagged; a first pass
over mixed momenta was repeated with a corrected procedure.

## 9. Not done

Jordan structure of `sigma^-1 M`; the exploration's part on the coupled
system with a bilinear source; the non-invariant transpose reading; spectra
with the true root at finite `kappa`; anything beyond frozen coefficients;
factorisation of the mixed quintics; the Einstein eigenvalues as rational
functions of the fibre parameter; the 2025 transcript.

## 10. Files

* `Program.cs`, `Alg.cs`, `Tools.cs`, `PartsABC.cs`, `PartD.cs`, `PartE.cs`,
  `Extra.cs`, `Statements.cs`, `Phase673FermionChiralLinkAndFrozenShellAudit.csproj`
  (links read-only helpers of phases 665, 666, 671).
* Non-code files the program READS: this `STUDY.md` (quote table);
  `exploration_float_coefficients_kappa100.json` (three float numbers, table
  only); the text mirror of the draft under `docs/Reference/` (quote check
  only).
* `predictions_before_run.txt`, `predictions_before_run_x674.txt`,
  `exploration_scripts/`, `independent_verification/`,
  `port_side_check_extra_locus.py`: records, not read by the program.
* Outputs: `output/fermion_chiral_link_and_frozen_shell_audit.json`,
  `output/fermion_chiral_link_and_frozen_shell_audit_summary.json`.

## 11. What an independent verifier should re-derive first

1. The extra locus of E3 for `eps_C = -1` (new, found only here).
2. The cofactor `C(a, b)` for both `eps_C` from scratch at a mixed momentum
   not used here.
3. The covariance argument (section 3): that the determinant depends on the
   momentum only through `(a, b)`.
4. The coefficients 21/4 and 15/4 and their sign for the Clifford sign -1.
