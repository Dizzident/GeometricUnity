# Phase 674 - the fermionic operator with the connection kept: exact reduction, and what is left of the frozen shells

**Status of every statement in this file:** OUR exact reduction of ONE reading of
the fermionic operator of the April 2021 draft ("eq. 9.18 read literally",
conventions of phase673) on ONE fixed background. Pure mathematics on the
fourteen-dimensional total space in signature (7,7). No measured value, no
unit, no comparison with observation. Nothing here is a statement about nature.
`promotedPhysicalMassClaimCount = 0`.

Vocabulary: *mass-type shell of the frozen symbol*, *turning value*, *exponent*,
*shell ratio of the frozen analysis*.

**Read this first.** For these fields NO finite-dimensional closed sector of
modes with base momentum exists (section 5 B). What is computed is ONLY the
*operator on values* (the diagonal block common to every sector containing a
given little-group spin). **Every exponent statement below is a statement
about that block, not the spectrum of a closed sector.**

## 0. Verdict (recorded wording)

On all three backgrounds - (I) the chirally projected member with its exact
solution `T_s`, (II) the commutator-type member, `T = 0`, (III) the
anticommutator-type member through the exact "plain link" stand-in - the
reduction has **no exact mass-shell-type structure**:

1. the coefficient of the radial derivative is invertible
   (`g^-1(nu,nu) = 1/8`), so there is **no finite singular point for any
   kappa**; the base momentum drops out (only the sign of `xi = p.p` is left);
   the problem is a continuum on both sides;
2. neither the frozen shell ratio `33 : 35` of phase673 nor the chiral
   member's `3789` and `4005` survive in any exponent, any singular point or
   any exact factor found here;
3. the frozen shells are the **top-weight (principal) part** of the exact
   characteristic polynomial. For the chiral member the combination
   `8226 = 3*4005 - 3789` appears only in leading coefficients; the frozen
   horizontal shell value reappears only as clusters of *turning values* of
   the diagonal blocks at small kappa (1/4, 1, 4), never exactly, and is gone
   at kappa = 16 and 100. For the stand-in of the anticommutator-type member
   the frozen shells have no counterpart at all;
4. no health verdict is possible: every flux form is exactly neutral, the
   diagonal block is not a sector, the chiral pencil has Jordan blocks and
   admits no invariant form of Hermitian type;
5. out of reach: every true sector (all infinite-dimensional), the connection
   problem between `xi = 0` and infinity, discrete levels.

**This supersedes any reading of phase673's ratio `33 : 35` as more than a
number of the frozen-coefficient approximation.** Phase673's statements about
the frozen symbol stand (its determinants are reproduced here in another
frame); its own limit 2 is confirmed and sharpened.

## 1. History

* Explored in Python outside the repository on 2026-12-11 (exploration "x675":
  integer matrices, modular linear algebra, a computer-algebra system for
  polynomials, floating point for the true root of member III).
* Ported EXACTLY here the same day (C#, this folder). The port is a
  re-implementation with different methods (section 3); no number was
  transcribed as a result. The exploration's numbers appear only as
  comparison targets.
* `predictions_before_run_x675.txt`: the exploration's file, verbatim (no word
  needed replacing). `predictions_before_run.txt`: the port's own, written
  before the C# program existed.
* `exploration_scripts/`: the exploration's Python scripts, copied unchanged
  (scripts only; no word needed replacing in comments or code), plus
  `runjobs.sh` and `hom_x666.py`, which is the module `hom` that `core.py`
  imports from an earlier exploration (renamed on copy, content unchanged).
  They are not run by the program and cannot be rerun from here as they are:
  they import from scratch directories and load binary tables that are not
  part of this folder.

## 2. Setting and conventions

* `Y = Aff(4)/O(1,3)`, tautological metric, fibre parameter `1/2`,
  `L = n_E = 1`, total signature (7,7). Base `eta = (+,-,-,-)`.
* ONE rational orthonormal frame of `m` (the exploration's; a convention):
  slots `(e0,e1)`, `(u1,v1)`, `(u2,v2)`, `(u3,v3)`, `(f1,e2)`, `(f2,e3)`,
  `(f3,I/4)` with `s_ij = S_ij/2`, `d_k = D_k/2`,
  `(u,v) = ((3a+b)/4, (a+3b)/4)` for `(a,b) = (s12,s02), (s13,s03), (d0,s01)`,
  `f1 = d1/3 + d2/6`, `f2 = s23/2 - d1/6 + d2/6`, `f3 = s23/2 + d1/6 - d2/6`.
  Signs `(+,-)` in every slot. The "five" legs are `e0..e3` and `I`; the
  "nine" are the traceless fibre legs.
* `gamma_a gamma_b + gamma_b gamma_a = 2 eta_ab` (Clifford sign +1 only),
  integer signed permutations; chirality element `Omega` diagonal.
* Values `V = zeta (14 x 128) + nu (128)`, 1920 components. Operator:

      E_j  = gamma_j^{ab} (nabla_a + T_a) zeta_b + (nabla_j + T_j) nu
      E_nu = nabla^a zeta_a - eps_C T^a zeta_a

  `gamma_j^{ab} = gamma_j gamma^a gamma^b` for `j, a, b` distinct;
  `nabla = X^L + rho(Lambda(X))` with the Nomizu map `Lambda` of the
  Levi-Civita connection, `rho` = spin representation on the spinor index and
  the dual vector representation on the form index.
* Modes `e^{ik.b} |det A|^sig Psi(kA)`, `p = kA`. On the ray
  `p = om theta^r` (r = 3: side S, `xi = -om^2`; r = 0: side T, `xi = +om^2`):

      P = s A_nu + sig A_I + y B + C + C_K + M_T ,   y^2 = xi

  `A_nu = sigma(nu)`, `nu(S) = S^r_r`; `A_I = sigma(tr)`; `B = sigma(theta^r)`;
  `C = sum_m sigma(theta^m) rho(Lambda(f_m))`;
  `C_K = - sum_{i != r} sigma(nu_i) rho(K_ir) / (K_ir)^r_i`, `nu_i(S) = S^r_i`
  (replacement of the transverse derivative by equivariance);
  `M_T` the zeroth-order operator of `T`. `s` replaces `om d/d om`.
* Backgrounds: (I) `4 kappa T_s(f_a) = tau_a (1 + s Omega) gamma_a`,
  `tau = 21` on the five, `15` on the nine; `t = m = 1/(4 kappa)`.
  (II) `T = 0`. (III) plain link `tau_a gamma_a / (4 kappa)`, the leading term
  of the small-displacement root; the true root is known only in floating
  point (not used here).
* Unitary normalisation: `s~ = s + 2`, `sig~ = sig - 1`,
  `K~ = C + C_K - 2 A_nu + A_I`; exponent polynomial
  `X_j(s~) = det(s~ A_nu + K~ + M_T)` at `sig~ = 0`; `z~ = s~^2`; turning
  polynomial `det(y B + K~ + M_T)`, a polynomial in `xi = y^2`.

## 3. Method of the port (differs from the exploration)

* Operators on the 1920 values as sparse integer matrices over a denominator.
* Side S: weight spaces of the boost `K_01` (diagonal after a rational
  light-cone change of the form index); highest-weight spaces `U_j` as exact
  rational kernels of the raising operator (modular elimination, rational
  reconstruction, every kernel vector verified exactly); closure of every
  operator on `U_j` verified exactly at every position.
* Every block polynomial `det(s A + K)` is an exact integer polynomial:
  residues modulo primes below 2^31 (Hessenberg characteristic polynomial),
  Chinese remaindering under the bound `prod_i (|A_i|_1 + |K_i|_1)`.
* Greatest divisors of polynomials: the degree of a modular image bounds the
  degree from above; an explicit divisor verified by exact division bounds it
  from below. Squarefree parts through that. Sturm chains over the integers.
  Irreducibility: degree patterns modulo primes exclude every possible factor
  degree; factors are found from images modulo three to six primes and proved
  by exact division.
* Exact ranks by fraction-free elimination; exact inertia by rational
  congruence; exact rank of the frozen plain-link operator on side T through
  the connected components of its zero pattern (64 components of 30).
* At most four threads, never nested; run time about one minute; peak memory
  about 0.45 GB.

## 4. Draft passages

None is quoted here. The reading of the operator is that of phase673; its
quote table (checked there against the text mirror) applies.

## 5. Results

Labels: **[proved]** exact identity plus a stated argument; **[exact]**;
**[modular]**; **[float]**; **[recalled]**; **[inferred]**.

### A. Reduction and validation

* A1 **[exact]** frame Gram `diag(+,-) x 7`; Nomizu map metric and
  torsion-free; Clifford relations.
* A2/A3 **[exact]** `Ric/g = 1/4` on the five, `-5/4` on the nine,
  `R = -10`; first Bianchi identity on all triples.
* A4/A6 **[exact]** spin representation of all 91 generators; symbol
  covariance `rho(A) sigma(P) - sigma(P) rho(A) = sigma(A.P)` for all 91
  generators and 14 covectors.
* A5 **[exact]** spin-curvature contraction `= (21/4, 15/4) gamma_j`.
* A7 **[exact facts + argument]** the Levi-Civita connection on the form
  index is forced: `gamma_j^{ab}` is antisymmetric in `(a,b)`, so a symmetric
  change of the connection on the form index leaves every `E_j` row
  unchanged, while the `E_nu` row (a divergence) changes.
* A8 **[exact]** `A_nu, A_I, B, C + C_K` commute with the stabiliser on both
  rays; `C` and all six `M_T` commute with all of `so(1,3)`.
* A9 **[proved]** `det(s A_nu + y B) = 144^64 (P.P)^960`: exact polynomial
  identity on every `U_j` of side S, product of leading coefficients
  `= 144^64 / 8^960`, covariance for all momenta.
* A10 **[exact on three lines]** frozen limit, chiral member: on every `U_j`
  the closed form of phase673,
  `144^64 (P.P)^832 [(P.P)^2 + 4 t^2 (3789 a + 4005 b)]^64` on `V`, as
  polynomial identities in `s` at `(y,t) = (1,1), (2,1), (1,3)`, and at
  `(1,1)` for all four sign choices.
* A11 **[exact]** frozen limit, plain link, side T: coranks 192 (shell
  `198 m`) and 512 (shell `210 m`) for `eps_C = +1`; the same two numbers are
  found for `eps_C = -1` (recorded, not asserted).

### B. Sector structure

* B1 **[exact]** little-group spin multiplicities by characters:
  `nu`: 8, 16, 8 for `j = 1/2, 3/2, 5/2`; `zeta + nu`: 104, 160, 112, 40, 8
  for `j = 1/2 .. 9/2`; all weights half-odd.
* B2 **[exact]** `dim U_j = 104, 160, 112, 40, 8`; `sum (2j+1) dim U_j =
  1920`; all eleven operators restrict exactly.
* B3 **[recalled]** no finite-dimensional closed sector: a closed sector
  needs a finite-dimensional representation of the stabiliser `GL(3) x| R^3`
  of the momentum that meets the values over the point stabiliser;
  finite-dimensional representations of `gl(3)` restrict to integer spin
  only. **[verified]** all weights on the values are half-odd, those on the
  vector index are integers. **[inferred, hand argument of the exploration]**
  the operator on values is the canonical diagonal block of every
  infinite-dimensional sector.

### C. Common to the three backgrounds

* C1 **[exact]** `g^-1(nu,nu) = 1/8`, `g^-1(tr,tr) = -1`,
  `g^-1(nu,tr) = -1/4` on both rays; hence `|d xi|^2 = xi^2/2`.
* C2/C3 **[proved]** `A_nu` invertible: `N = 1920` exponents on values, no
  algebraic part, no constraint or gauge component, index 0; no finite
  singular point for any kappa; `xi = const != 0` is non-characteristic.
* C4 **[exact]** at infinity `lambda^2 = 8`.
* C5 **[exact]** the cone pencil is not semisimple: `(N^2 - 8)^2 = 0`,
  `rank(N^2 - 8) = 8, 16, 8, 0, 0`, i.e. 4, 8, 4 Jordan blocks of size two
  per sign for `j = 1/2, 3/2, 5/2`.
* C6 **[exact; completeness of the family recalled]** in the ten-dimensional
  family of invariant forms none makes `G sigma` symmetric; a
  four-dimensional family makes it antisymmetric; for each of them and both
  rays `G K~` is symmetric, uniquely with the shift `s~ = s + 2`,
  `sig~ = sig - 1`. No form makes `G M_T` symmetric for the chiral member or
  for the plain link with `eps_C = +1` (one does for `eps_C = -1`).
  **Recorded, not asserted:** a unitary shift exists for either sign of
  `C_K`, so the symmetry of the pencil does not test that sign; it rests on
  the derivation, on its exact test in the vector representation (C1) and on
  A4.

### D. Control (II)

* D1 **[exact]** exponents even in `s~`; `z~` rational roots only in
  `{1/4, 9/4, 25/4, 49/4, 41/4}` with multiplicities 4, 8, 16; the rest are
  irreducible sextics to the fourth power (one for `j = 1/2`, two for
  `j = 3/2`, one for `j = 5/2`; certificates in the output). Distinct `z~`
  (negative / positive / non-real): `2/7/0`, `4/10/2`, `2/5/2`, `0/2/0`,
  `0/1/0`.
* D2 **[exact]** the exponent matrix is semisimple on every block.
* D3 **[exact]** turning values: `xi = 1/32` on every block, `xi = 9/32` for
  `j = 3/2`; distinct real turning values `0` negative and `3, 5, 3, 1, 1`
  positive. Factorisations in the output (the quadratics
  `1024 xi^2 + 448 xi + 625`, `1024 xi^2 + 1472 xi + 625`, a septic and
  degree-ten factors, all to the fourth power).
* D4 **[exact]** flux forms: `(52,52)`, `(80,80)`, `(56,56)`, `(20,20)`,
  `(4,4)` for the two non-degenerate forms; `(4,4,96)`, `(8,8,144)`,
  `(4,4,104)` and zero for the two degenerate ones.

### E. Chiral member (I)

* E1 **[proved + exact]** `chi = (Omega on zeta, -Omega on nu)` anticommutes
  with the connection part and commutes with `M_T`; hence `X_j` is even in
  `t` with degree in `t^2` at most the rank of `M_T` on the smaller chirality
  half of `U_j`: `r_j = 4, 8, 4, 0, 0`.
  `X_j = sum_{k <= r_j} t^(2k) X_(j,k)(s~)`, `deg X_(j,k) = m_j - 2k`, leading
  coefficient `det(A_nu) C(r_j,k) 131616^k`, `131616 = 16 * 8226`,
  `8226 = 3*4005 - 3789`: the only place where the frozen numbers enter.
  Same for both chirality signs and both `eps_C` (`j = 1/2`).
* E2 **[exact]** kappa-independent exponents: 48, 48, 56 (in `s~`) for
  `j = 1/2, 3/2, 5/2`, as explicit factors `(z - 25/4)^8 (z - 41/4)^16`,
  `(z - 1/4)^4 (z - 41/4)^16 (z - 49/4)^4`,
  `(z - 1/4)^4 (z - 25/4)^8 (z - 41/4)^16`, valid for every kappa. No
  exponent scales exactly like `1/kappa`. The frozen value
  `z~ = -8226/kappa^2` is not an exponent at `t = 1, 2, 1/4`.
* E3 **[proved]** the exponent matrix is NOT semisimple at `kappa = 1/4` and
  `1` for `j = 1/2 .. 7/2` (non-zero residue); semisimple for `j = 9/2`
  (exact).
* E4 **[exact]** `j = 1/2`: 4 positive real turning values at
  `kappa = 1/4, 1, 4`, all inside `[0.9, 1.1] x 3789/(4 kappa^2)`, none equal
  to it; none at `kappa = 16, 100`; never one with `xi < 0`.
* E5 **[exact, new]** `j = 3/2`: `1/32` plus 8, `j = 5/2`: `1/32` plus 4, all
  inside `[0.8, 1.2] x 3789/(4 kappa^2)` at `kappa = 1/4, 1, 4`; only `1/32`
  at `kappa = 16, 100`; `j = 7/2, 9/2`: only `1/32`.

### F. Anticommutator-type member (III), plain-link stand-in

* F1 **[exact]** `kappa = 100` and `603/8`, both `eps_C`: the turning
  polynomial has no real root on ANY block; turning and exponent polynomials
  do not vanish at the frozen shell values on any block. The exponent
  polynomial is not even in `s~` for `eps_C = +1` (`j <= 5/2`).
* **[float, quoted, not recomputed]** with the true root the exploration
  found the frozen pencil singular at the frozen leg values while the exact
  pencil is not (`exploration_float_side_notes.json`).

### X. Modular cross-check

* X1 **[modular, one prime]** full 1920-dimensional determinants equal the
  products of block determinants with powers `2j+1`: one point on side S,
  four on side T with `i om B` against the side-S blocks at real `y = om`.
  This is the only evidence here that side T has the same block polynomials.

## 6. Limits

1. Diagonal block only (see the box at the top).
2. Side T rests on X1 (modular) plus the covariance of the symbol.
3. The sign and normalisation of `C_K` are not tested by any symmetry of the
   pencil (C6).
4. Member III is represented by its leading term; nothing exact is known
   here about the true root.
5. Turning values are normalisation dependent and are not shells.
6. Clifford sign +1 only; kappa at the listed values only for turning
   values; the kappa-structure (E1, E2) is for all kappa.

## 7. Disagreements, upgrades

* Numbers: **none**. Every multiplicity, rank, degree, leading coefficient,
  root count, inertia and corank of the exploration is reproduced.
* Upgraded to exact or proved: A9, A10, A11, C5, C6 (all equations, all
  generators), the degree bound of E1, D2 (untested in the exploration), E2
  (explicit factor), E4/E5 (windows; all blocks), F1 (all blocks),
  irreducibility certificates.
* Still modular: X1. Still float (quoted only): positions inside the
  windows, signs of the flux form on oscillatory exponents, the true root.

## 8. Failures and redefinitions

Port: (1) first build failed on one compile error; (2) first complete launch
hung: an integer square root corrected by unit steps does not terminate in
practice for large moduli; the process ran single-threaded about four
minutes, was stopped by process id, the routine was replaced; (3) one attempt
to wait with a sleep command was refused by the harness, no waiter ran;
(4) E5, the all-block counts in F1, the degenerate forms in D4, the `C_K`
control and the general factor search were ADDED after the first complete run
(35 of 35 in 23 s), with expected values taken from the exploration's
outputs, not from the port's predictions file; (5) the window `[0.8, 1.2]` of
E5 was chosen from the exploration's floating-point positions; (6) the first
criterion for the degenerate forms counted a zero form as a failure (34 of
36) and was corrected after seeing the result; (7) the `C_K` control was
written expecting "no shift with the opposite sign"; that expectation failed
and the wording was corrected; (8) the first factor search (three primes)
missed a degree-seven factor and was extended.

Exploration (its own record): (1) first validation launch killed by process
id after about nine minutes (slow integer products); (2) forms script reached
12.3 GiB, above the 12 GB limit then in force (raised later), killed by
process id; (3) relaunch exited at once (missing timing utility); (4) exact
real-root counting on the 160-dimensional block ran over seven minutes per
job, stopped, REDEFINED to `j = 1/2` only; (5) floating-point script crashed
on an empty list; (6) factorisation of the chiral polynomials did not finish
and was replaced by a floating-point table; (7) two polling waiters against
its brief. Failed expectations of the exploration: the shift "not predicted"
(it is `(4,-2)`); a clean power exponent at infinity (moot, C5).

Least-sure items of the exploration: the operator on values as canonical
diagonal block (hand argument); floating-point signs of the flux form; the
identification of the floating-point root with the certified chain of
phase671; the adjoint convention in the nu-row for the true root.

## 9. Not ported

The true root of member III and everything floating point; the
exploration's census of exponents on all 1920 values; the Clifford sign -1;
other kappa for the plain link.

## 10. Files

* `Program.cs`, `Geo.cs`, `Blocks.cs`, `Mp.cs`, `Tools.cs`, `Statements.cs`,
  `Phase674FermionOperatorExactReductionAudit.csproj` (links read-only
  helpers of phases 665 and 666).
* Non-code file the program READS: `exploration_float_side_notes.json`
  (quoted side note; enters no check). Nothing outside this folder is read.
* Records, not read: `predictions_before_run.txt`,
  `predictions_before_run_x675.txt`, `exploration_scripts/`, this file.
* Outputs: `output/fermion_operator_exact_reduction_audit.json`,
  `output/fermion_operator_exact_reduction_audit_summary.json`.
* Diagnostics only: environment variables `P674_SKIP` (letters A, F, P, M;
  a run with it set is not recorded) and `P674_TRACE`.

## 11. What an independent verifier should re-derive first

1. The reduction itself: `C_K` (sign and normalisation of the
   transverse-derivative replacement) and the term `sig A_I`; no symmetry
   test here distinguishes the sign of `C_K`.
2. The hand argument that the operator on values is the diagonal block of
   every infinite-dimensional sector.
3. Side T exactly (here: modular only).
4. The leading coefficients `C(r_j,k) 131616^k` and the kappa-independent
   factors from own block matrices.
5. One turning-value count for `j = 3/2` (new here, no second source).
