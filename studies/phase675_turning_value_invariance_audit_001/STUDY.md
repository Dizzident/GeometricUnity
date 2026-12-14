# Phase 675 - are "turning values" invariant numbers of the construction? (They are not.)

**Status of every statement in this file:** OUR analysis of numbers left over
by OUR OWN exact reductions (phases 666, 667, 670, 674) of readings of the
April 2021 draft on one fixed homogeneous background. Pure mathematics on the
fourteen-dimensional total space. No measured value, no unit, no comparison
with observation. Nothing here is a statement about nature or about any
observed particle. `promotedPhysicalMassClaimCount = 0`.

Vocabulary: *turning value*, *frame-dependent zero of the frozen matrix*,
*cone exponent*, *threshold of a sector*.

## 0. Verdict (recorded wording)

The idea tested: in the exact reductions the only scale-type numbers left
were "turning values" of the fibre variable `xi = g^-1(k,k)` (for example
`1/32` and `9/32` for the zero-displacement fermion control); an observer on
a section would see such a value as a threshold in the squared base momentum,
and ratios of thresholds would be parameter-free numbers of the literal
construction.

**Answer: no.** Turning values are NOT invariant numbers of the construction.

1. What phase674 computed and called a turning value is only a **zero
   eigenvalue of the frozen matrix in one frame** (definition D0 below). It
   is unchanged by a reparametrisation of the ray - and by nothing else.
2. It is a **curve in the second exponent**: on all five fermion blocks and
   on the plain spinor, `1/32` becomes
   `1/32 - sig~^2 +- i sqrt(2) sig~ / 4`: no real value for real
   `sig~ != 0`; for `sig~ = i tau` it is `(tau +- 1/(4 sqrt 2))^2`, sweeping
   `[0, infinity)`. For the scalar, `-1/2` becomes `tau^2 - 1/2`.
3. It is **moved by scalar changes of frame**: a power `om^c` gives
   `(2c +- 1)^2 / 32`; a pure phase `om^(2 i tau)` turns the scalar's
   `tau^2 - 1/2` into `(3/2) tau^2 - 1/2`.
4. It is **removed altogether**, together with every change of root type,
   by the change of frame `Psi = om^(M0) Phi`, which preserves the flux form
   EXACTLY (checked here; section 5, B4c) and leaves
   `om Phi' = y N(om) Phi` with `N(om)` similar to `N`.
5. **Nothing happens to a solution there**: `1/32` and `9/32` sit in exact
   factors `((s~ -+ m)^2 - 8 xi)`, `m = 1/2, 3/2` - real exponents crossing
   zero; exact root counts on both sides of all thirteen values are equal;
   the commuting blocks have only elementary solutions; the regular scalar
   solution is positive, increasing and convex through `xi = -1/2`.

A D0 value is the stationary point of the amplitude
`om^(-m) e^(sqrt(8) om)` in one frame: `xi = m^2 / 8 =
(cone exponent)^2 / lambda_infinity^2`. The invariants behind it are the cone
exponents and `lambda_infinity^2 = 8`, both already recorded in phase674. The
ratios `9` and `1/16` are ratios of squared cone exponents.

There is **no provable threshold for a section observer**. The only invariant
locus is the cone `xi = 0`. What is missing for anything more: a boundary or
normalisability principle on the fibre, a rule selecting the second exponent,
and closed sectors. The idea is an **artefact of one frame**, not a candidate
for a rigid dimensionless output.

The edge `5/(4L)` of phase666 is a different, well-defined object (section 5,
E): a spectral parameter of one sector, not a value of `xi`.

## 1. History

* Explored in Python outside the repository on 2026-12-14 (exploration
  "x676"), after a first attempt that was interrupted before anything was
  written. Computer algebra for polynomials; block matrices taken from the
  binary tables of the earlier exploration x675.
* Ported EXACTLY here the same day (C#, this folder). The port is a
  re-implementation: the fermion blocks are rebuilt from phase674's linked
  reduction code, nothing is read from the exploration's tables, and no
  number is transcribed as a result. The exploration's decimals appear only
  as comparison targets.
* `predictions_before_run_x676.txt`: the exploration's file, verbatim (no
  word was replaced). `predictions_before_run.txt`: the
  port's own, written before the C# program existed - but AFTER reading the
  exploration's outcomes, so they are informed expectations, not blind ones.
* `exploration_scripts/`: the exploration's eight Python scripts
  (`a1` .. `a6`, `q0`, `q1_forms`), copied unchanged (no word needed
  replacing). They are not run by the program and cannot be rerun from here:
  they import from scratch directories and load binary tables that are not
  part of this folder.

## 2. Setting, conventions, definitions

* `Y = Aff(4)/O(1,3)`, tautological metric
  `h g(db,db) + L [tr(g^-1 dg g^-1 dg) - lam (tr g^-1 dg)^2]`, `h = L = 1`
  unless said; every `xi` is `xi L / h`. Fibre parameter `lam = 1/2` for the
  fermion blocks and the plain spinor (signature (7,7)); symbolic for the
  scalar. `mu = lam/(4 lam - 1)`.
* Modes `e^{ik.b} |det A|^sig Psi(kA)` (fermions, phase674) or
  `e^{ik.b} |det g|^(sig/2) F(xi)` (scalar; its second exponent is minus the
  fermions'). On a ray `p = om theta^r`: `xi = +-om^2`, `s = om d/d om`.
* On a block of phase674 (`T = 0`, the control):
  `(s~ A_nu + sig~ A_I + y B + K~) Psi = 0`, `y^2 = xi`,
  `K~ = C + C_K - 2 A_nu + A_I` (`s~ = s + 2`, `sig~ = sig - 1`). At
  `sig~ = 0`: `om Psi' = M Psi`, `M = y N + M0`, `N = -A_nu^-1 B`,
  `M0 = -A_nu^-1 K~`.
* **D0** (what phase674 computed): a real `xi0 != 0` with
  `det(y B + K~) = 0` at `s~ = sig~ = 0`: the frozen matrix has the
  eigenvalue 0 in the shifted homogeneous frame.
* **D2** (a turning value proper): a real `xi0 != 0` where the number of
  real, or of imaginary, roots `s~` of `det(s~ A_nu + y B + K~)` changes.
* **D3** (a threshold): solutions satisfying a STATED admissibility condition
  exist on one side only, or a stated self-adjoint operator has spectrum
  starting there. Without the stated condition or operator: not defined.
* Transformation rules: under `x = x(om)`, `M -> (d log om / dx) M`; under
  `Psi = S Phi`, `M -> S^-1 M S - om S^-1 S'`.
* Internal variables of the program: `Z = 4 s~^2`, `W = 32 xi`; then
  `B_m = ((s~ - m)^2 - 8 xi)((s~ + m)^2 - 8 xi)` is, up to 1/16, the monic
  integer polynomial `(Z + k^2 - W)^2 - 4 k^2 Z`, `k = 2m`.

## 3. Method of the port (differs from the exploration)

* Fermion blocks: phase674's `Geo.cs`, `Blocks.cs`, `Mp.cs`, `Tools.cs` are
  compiled in (linked, read-only).
* `R_j(z~, xi)`: exact determinant polynomials in `s~` at the integer nodes
  `y = 0 .. m_j/2 + 1`; integer Newton interpolation on the symmetric nodes
  `-m_j/2 .. m_j/2`. **Evenness in y is proved**, not sampled: the induced
  forms of phase674 give `P(s, y) = P(-s, -y)` (transpose), evenness in `s~`
  holds at every node, so `P(s, y) - P(s, -y)` (odd in `y`, degree below
  `m_j`) vanishes at `m_j + 3` points.
* Exact division by the monic `B_m` over the integers; factor lists with
  irreducibility certificates (degree patterns modulo primes); isolating
  intervals by Sturm bisection (width below 1e-13).
* Second exponent: `det(sig~ A_I + y B + K~)` at the `dim + 1` integer values
  `sig~ = 0 .. dim`; exact division by the quadratic `q_m`. The remainder of
  the division by a power of `q_m` in `Q[sig~][xi]` has degree at most `dim`
  in `sig~` (the leading coefficient of `q_m` in `xi` is constant, so the
  division respects the weighted degree with weights 1 for `sig~`, 2 for
  `xi`); vanishing at `dim + 1` values proves divisibility as polynomials.
* Commuting blocks: no interpolation; the polynomial follows from
  `[N, M0] = 0`, `N^2 = 8`, the spectrum of `M0`, and the remark that
  `tr(P_m N)` is rational, which forces equal joint multiplicities for
  `+sqrt 8` and `-sqrt 8`.
* Scalar: polynomial arithmetic in the ten coordinates `g_ab`; the dual
  metric is linear in `mu`; derivatives of `xi = N/D` and `log|D|` by the
  quotient rule at three rational Lorentzian points.
* At most four threads, never nested; run time about 100 s; peak memory about
  0.45 GB.

## 4. Draft passages

None is quoted. The readings are those of phases 666, 673, 674; their quote
tables apply.

## 5. Results

Labels: **[proved]** exact identity plus a stated argument; **[exact]**;
**[bracketed]** certified by exact counts at rational ends, position not
exact; **[recalled]**; **[inferred]**.

### A. Definitions and block algebra

* A0 **[exact]** blocks rebuilt: `dim U_j = 104, 160, 112, 40, 8`, exact
  closure of every operator.
* A1 **[exact]** `(N^2 - 8)^2 = 0` on every block; `N^2 = 8` as a matrix
  identity on `j = 7/2, 9/2` ONLY (rank of `N^2 - 8`: 8, 16, 8, 0, 0);
  `[N, M0] = 0` on `j = 9/2` only; `M0^2 = 1/4` on `j = 9/2`.
* A2 **[proved]** `R_j` exact and even in both variables (method above);
  `R_j(0, xi)` equals the D0 polynomial computed independently.
* A3 definitions and rules (recorded). The second rule is verified as an
  exact identity in three cases (B3, B4a, B4b).

### B. Invariance analysis (the decisive part)

* B1 **[proved, one line]** reparametrisation: the frozen matrix is
  multiplied by one positive function; D0 and D2 keep their place. This is
  the only test they pass.
* B2 **[proved]** second exponent. With
  `q_m(xi; sig~) = (xi + sig~^2 - m^2/8)^2 + m^2 sig~^2 / 2`
  (roots `m^2/8 - sig~^2 +- i m sig~ / sqrt 2`; for `sig~ = i tau`:
  `(tau +- m / sqrt 8)^2`): the `sig~`-dependent D0 polynomial is divisible
  by `q_(1/2)^e` with `e = 2, 4, 4, 2, 2` on `j = 1/2 .. 9/2`, by
  `q_(3/2)^2` on `j = 3/2`, and equals `q_(1/2)^24 q_(3/2)^8` on the plain
  spinor (`q_(1/2)^2` is everything on `j = 9/2`). `e` is half the
  multiplicity of `1/32` at `sig~ = 0`: the WHOLE factor moves. **[exact]**
  at `sig~ = 1/10` and `1/2` no block has any real D0 value at all (Sturm
  counts; the algebraic values have gone too). Scalar: `xi0 = tau^2 - 1/2`.
* B3 **[exact]** scalar changes of frame: `om^c` gives `(2c +- 1)^2/32` on
  `j = 9/2`; the phase `om^(2 i tau)` gives `(3/2) tau^2 - 1/2` instead of
  `tau^2 - 1/2` in the scalar.
* B4a **[proved; exact instance]** `Psi = om^(M0) Phi`: `S = om^(M0)`
  commutes with `M0` and `om S' = M0 S`, so the transformed matrix is
  `y N(om)`, `N(om) = om^(-M0) N om^(M0)`, similar to `N`; its
  characteristic polynomial is `(s^2 - 8 xi)^(m_j/2)` (principal part,
  recomputed exactly on every block). No D0 and no D2 value survives on any
  block of this pencil type. Exact instance on `j = 7/2` (where
  `[N, M0] != 0`): `M0` semisimple with spectrum `-5/2, -1/2, 1/2, 5/2`
  (projector ranks 16, 4, 4, 16); `N(om)` has pieces at the powers
  `om^-5, om^0, om^5`; at `om = 4`: `N(4)^2 = 8`, `N(4) != N`.
* **B4c - the flux-form check [exact; the exploration had this only as an
  inference].** On the 1920 values, for all four forms `G` of phase674's
  family and both rays: `G A_nu` and `G B` antisymmetric, `G K~` symmetric.
  With `W = G A_nu`: `W M0 = -G K~`, `M0^T W = +G K~`, so
  `M0^T W + W M0 = 0` and `om^(M0)` preserves `W` for every `om > 0`. The
  same directly on every block with the induced forms and `M0` as a verified
  rational matrix. **Outcome: the transformation DOES preserve the flux
  form.**
  **Caveat (ours).** Preserving the flux form is not preserving the shape of
  the system. Where `[N, M0] != 0` the transformed coefficient carries
  powers of `om` (negative ones included; irrational and complex ones on
  `j = 1/2, 3/2, 5/2`), so the system is no longer of the first kind at the
  cone in appearance. The transformation has moderate growth at both ends
  and maps solutions to solutions one to one. **The conclusion that stands:**
  D0 and D2 are not invariant under flux-preserving changes of frame of
  moderate growth; on the commuting blocks (`j = 9/2`, plain spinor) the
  transformed system has constant coefficients and nothing at all is left.
* B4b **[exact]** one scalar equation, two flux-normalised first-order
  forms: `(H, z H_z)` against `log z` gives `-1/2`; `(u, u_z)`,
  `u = z^(1/2) H`, against `z` gives `-15/32`. The rule
  `A_u S = S A_H + S_z` holds as an identity of Laurent polynomials in
  `z^(1/2)`; `det S = 1`.
* B5a **[exact]** factors `B_m`: multiplicities `[2]`, `[4, 2]`, `[4]`,
  `[2]`, `[2]` for `m = 1/2 (, 3/2)` on `j = 1/2 .. 9/2`; none for
  `m = 5/2, 7/2, 9/2`; the cofactor does not vanish at `(0, 1/32)` or
  `(0, 9/32)`. So `1/32`, `9/32` come only from the exponents
  `s~ = +-m +- sqrt(8 xi)`: real for `xi > 0`, one crossing zero at
  `m^2/8`.
* B5b **[exact at two rational points per value]** counts of distinct
  `z~ < 0`, `z~ > 0`, non-real `z~` at `xi0 -+ 1e-7` are equal for all
  thirteen real D0 values. Reading **[inferred]**: at every D0 value a pair
  of real exponents `s~, -s~` cross each other through zero (even
  multiplicity, no negative `z~` appears).
* B5c **[proved]** commuting blocks: `om^(M0) exp(y N)` is a fundamental
  matrix; every solution is `om^(+-m) e^(+-sqrt(8) y) v`; no change of
  character anywhere. The plain spinor's charge-conjugation forms have the
  same symmetry types, so the flux statement holds there too.

### C. Scalar control (fibre parameter symbolic)

Hand derivation. With `df = tr(p dg)`: `p_u = g^-1` for `u = log|det g|`,
`p_xi = -g^-1 k k^T g^-1`. Hence `|du|^2 = 4 - 16 mu`,
`<du, d xi> = (4 mu - 1) xi`, `|d xi|^2 = (1 - mu) xi^2`; with the weight
`|det g|^(-2)`: `box_F xi = (2 + mu) xi`, `box_F u = 2 - 8 mu`. Symbol on
`|det g|^(sig/2) xi^(s/2) e^{ik.b}`:

    (1 - mu) s^2/4 + (1 + 2 mu) s/2 + (4 mu - 1) s sig/2 + (1 - 4 mu)(sig^2 + sig) - xi
    = (1 - mu)(s~^2/4 - 1) + (4 mu - 1) s~ sig~/2 + (1 - 4 mu) sig~^2 - xi,   s~ = s + 2, sig~ = sig + 1.

* C1 **[exact]** the five constants by the coordinate Laplace-Beltrami
  operator at three rational Lorentzian points, two covectors, `lam`
  symbolic: equal to the hand values. `det G_F (det g)^5 = -64 (4 lam - 1)`.
* C2 **[exact]** the symbol and its shifted form; at `lam = 1/2`:
  `s~^2/8 + s~ sig~/2 - sig~^2 - 1/2 - xi`.
* C3 **[exact]** for every `lam`: cone exponents `+-2`;
  `xi0 = -(3 lam - 1)/(4 lam - 1)`; `lambda_infinity^2 =
  4 (4 lam - 1)/(3 lam - 1)`.
* C4 **[exact + chain rule]** `(1/8)(s~ + 2 sig~)^2 - (3/2) sig~^2 - 1/2 -
  xi`: Bessel-type solutions of order^2 `= 4 + 12 sig~^2` in
  `z = sqrt(8 |xi|)`. For `sig~ = i tau`: order^2 `= 4 - 12 tau^2 =
  -8 xi0`, imaginary exactly when the frame zero `(3/2) tau^2 - 1/2` is
  positive.
* C5 **[proved]** `F_reg = sum (2 xi)^m / (m! (m+2)!)` is entire; `F > 0`
  and `F'' > 0` on `[-1, 0]`, `F' > 0` on `[-33/10, 0]` (Sturm counts on
  truncations with the tail bound subtracted); `F(-3.29) > 0 > F(-3.30)`:
  exactly one zero in `[-3.3, 0]`, inside `(-3.30, -3.29)`. Nothing happens
  at `xi = -1/2`.

### D. The D0 list at second exponent zero (frame numbers, NOT thresholds)

| block | real D0 values (multiplicity in the block polynomial) |
|---|---|
| `j = 1/2` | `1/32` (4); `0.289785399066..`, `0.830844049597..` (one irreducible factor of degree 10, to the fourth power) |
| `j = 3/2` | `0.016972116906..` (degree 7, 4); `1/32` (8); `9/32` (4); `0.302971868239..`, `0.843857367060..` (degree 10, 4) |
| `j = 5/2` | `1/32` (8); `0.331471280444..`, `0.870929663285..` (degree 10, 4) |
| `j = 7/2` | `1/32` (4) |
| `j = 9/2` | `1/32` (4) |
| plain spinor | `1/32` (48); `9/32` (16); nothing else |
| scalar | `-1/2` (general: `-(3 lam - 1)/(4 lam - 1)`), other side of the cone |

Minimal polynomials, irreducibility certificates and isolating intervals
(width below 1e-13) are in the output table `frameZerosAtSecondExponentZero`.
No D0 value is negative on any fermion block. D3: `9/32 : 1/32 = 9 =
(3/2 : 1/2)^2`; `(1/32) : (1/2) = 1/16 = (1/2 : 2)^2`.

Noticed, not asserted: the factors without real roots,
`1024 xi^2 + 448 xi + 625` and `1024 xi^2 + 1472 xi + 625`, have the roots
`(3 +- 4i)^2/32` and `(1 +- 2 sqrt(6) i)^2/32`, again of the form `m^2/8`.

**D2 [bracketed].** Changes of root type do occur, elsewhere: 6, 9, 6, 0, 0
brackets of width below 1e-8 for `j = 1/2 .. 9/2` in `xi in [1/1000, 2]`
(for `j = 1/2` near 0.005075, 0.015383, 0.015524, 0.030921, 0.254252,
0.679215). None is at a D0 value. They are not located as algebraic numbers.

### E. The other object: `5/(4L)` of phase666

**[exact]** On functions of `det g` alone, `box |det g|^(sig/2) =
(1 - 4 mu)((sig + 1/2)^2 - 1/4) |det g|^(sig/2)`; on `sig = -1/2 + i tau`:
`-box = (1 - 4 mu)(tau^2 + 1/4)`. Edge `(1 - 4 mu)/4 = |d log det g|^2/16 =
-1/(4 (4 lam - 1))`: `5/4` at `lam = 1/5`, continuum `[5/4, infinity)`;
`-1/4` at `lam = 1/2`, continuum `(-infinity, -1/4]`, running the other way.
A spectral parameter of ONE sector; not a value of the squared base momentum.

### F. Section observer (analysis; status per sentence)

* F1 **[exact]** `g^-1(nu,nu) = 1/8`, `g^-1(tr,tr) = -1`,
  `g^-1(nu,tr) = -1/4`: the fibre form on `span(nu, tr)` is indefinite; the
  quadratic part of the scalar symbol is this same form.
* **[exact]** for `tau^2 > 1/3` the scalar's order is imaginary and the
  frame zero is positive; every `xi > -1/2` is a frame zero for some unitary
  `tau`.
* **[proved]** no gap: the regular solution is non-zero for almost every
  `xi` of both signs.
* **[by scaling]** `L` is a unit; moving along the fibre absorbs it.
* **[recalled]** the invariants of a linear system under changes of frame of
  moderate growth are its singular points, the exponents there, the formal
  data at the irregular point and connection data; an interior regular point
  is never one.
* **[inferred]** a threshold needs a stated admissibility condition; none
  is available.

## 6. Limits

1. Everything on the fermion side inherits phase674's limits: operator on
   values only (a diagonal block, not a closed sector); sign and
   normalisation of `C_K` untested by any symmetry.
2. `T = 0` control only. The chiral member's value `3789/(4 kappa^2)` is
   judged by the general argument (B4a applies to any `K~`), not recomputed.
3. D2 positions are brackets. "No change across a D0 value" is exact at two
   rational points per value, not on an interval.
4. Plain spinor at `lam = 1/2` only.
5. The class of admissible changes of frame is a choice. If a principle
   restricted frames further, B4a could be excluded; B2 (dependence on the
   second exponent) and B5 (nothing happens to solutions) would remain.

## 7. Disagreements with the exploration, upgrades

* **Numbers: none.** Every multiplicity, degree, factor, root count and
  decimal position that was recomputed is reproduced (decimals to 1e-8: the
  exploration's nine-digit values are lower ends of intervals of width 1e-8
  and differ here in the ninth digit).
* **Wording corrected:** "`N^2 = 8`" is a matrix identity on `j = 7/2, 9/2`
  and the plain spinor only (A1).
* **Scope corrected:** the caveat of B4c.
* **Extension:** more D2 brackets than the exploration followed (6 against
  4 on `j = 1/2`, 6 against 3 on `j = 5/2`; `j = 3/2` is new).
* Upgraded to exact or proved: B4c (flux form), A2 (evenness in `y`), B2
  (all blocks, full multiplicity), C5 (intervals), the spinor's bivariate
  polynomial, D0 certificates and intervals, the instance in B4a.
* Still bracketed: D2.

## 8. Failures and redefinitions

Port: (1) the first build failed on one compile error; (2) one edit script
stopped on a wrong occurrence count before writing anything; (3) one attempt
to wait with a sleep command was refused by the harness, no waiter ran;
(4) before the first run a tautological comparison and a wrong halving of a
multiplicity were found by reading and removed, and one grid point was
changed; (5) the first complete run passed 26 of 26 in 29.5 s; AFTER it, with
its output in view, B2 was extended to `j = 3/2, 5/2` and sharpened to the
full multiplicity, the D2 scan was extended to all blocks at width 1e-8, and
D3, the order identity in C4 and the form identification in F1 were added;
(6) the bracket counts asserted in D2 are the counts found by the second run,
not expectations fixed in advance; (7) the outputs of all earlier complete
runs (26 of 26 once, then 27 of 27; all passing) were overwritten by the
final run, which differs from the last of them only in recorded wording; no
failing run occurred.

Exploration (its own record): (1) a1 printed the edge of the `det g` sector
from `s~ = 0` instead of `s = 0`, corrected; (2) an earlier session was
interrupted; (3) a duplicate run was started to see progress and stopped by
process id; (4) the commutator-type member with 2136 exponents and the
spinor control as a function of `lam` were not attempted; (5) the
flux-preservation was not re-verified; (6) a5 prints one sign uniformly at
all listed points, only two of which were used.

## 9. Not ported, not attempted

Not ported: the realified determinants at sampled imaginary second exponent
(replaced by B2); the grid profiles at 21 values of `xi` including `xi <= 0`;
the trivariate closed form on `j = 9/2`; every float display.
Not attempted by either: the commutator-type member with 2136 exponents
(item H7 of the exploration); the plain spinor as a function of `lam`; any
closed sector or connection problem.

## 10. Files

* `Program.cs`, `Alg.cs`, `Scalar.cs`, `Spinor.cs`, `Statements.cs`,
  `Phase675TurningValueInvarianceAudit.csproj` (links read-only source of
  phases 665, 666, 674).
* Non-code files the program READS: **none**. (It only looks for its own
  project file to find the output folder.)
* Records, not read: `predictions_before_run.txt`,
  `predictions_before_run_x676.txt`, `exploration_scripts/`, this file.
* Outputs: `output/turning_value_invariance_audit.json`,
  `output/turning_value_invariance_audit_summary.json` (both carry the
  `checks` array).
* Diagnostics only: environment variables `P675_SKIP` (letters F, B, P, S,
  D; a run with it set is not recorded) and `P675_TRACE`.

## 11. What an independent verifier should re-derive first

1. B2 from own block matrices on one small block (`j = 9/2`, 8 x 8): the
   quadratic `q_(1/2)` and its motion with the second exponent. This leg of
   the verdict needs no judgement about admissible frames.
2. The scalar's five structure constants and the half-density shift `(2, 1)`
   (both derivations here are by one author).
3. B4c: the three symmetry types of `G A_nu`, `G B`, `G K~`, and the caveat -
   whether a principle exists that excludes changes of frame of the type
   `om^(M0)` (limit 5).
4. The plain-spinor reduction (`C_K` for a spinor; first C# version here; the
   only second source is the exploration).
5. One D2 bracket on `j = 3/2` (new here, no second source).
