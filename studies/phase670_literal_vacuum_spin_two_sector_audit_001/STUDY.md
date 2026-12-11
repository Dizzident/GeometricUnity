# Phase670 - the spin-two-type sector of the fluctuations around the literal vacuum

**Status of this document.** OUR analysis of the quadratic fluctuation
operator around the background of phase665 (displacement T0 = x0 Gamma_a e^a
on the total space Y at lambda = 1/5, metric of Y fixed), at fixed base
momentum k, now for polarisations that carry spin two of the stabiliser of k
(phase667 treated the stabiliser-invariant ones only). It is not the author's
theory and not a prediction. No number here is compared with any measurement,
nothing carries a unit, nothing is validated as a property of any observed
particle; every number is a property of the stated algebraic or geometric
setting. `promotedPhysicalMassClaimCount = 0`. Not wired into the generator,
traversal, package or integrity surfaces; writes only inside its own
directory.

**History.** Explored in Python outside the repository on 2026-12-11 (label
x671; its pre-run file is dated 2026-12-10, its last outputs 2026-12-11;
numpy / scipy / sympy; exact integers and rationals, modular arithmetic, and
floating point for a few cross-checks), then ported and re-derived exactly
here in C# on 2026-12-11. **The question as first posed by the main session
was wrong**: it asked for "the ray-gauge operator of phase667 restricted to
spin two" as if that were a closed sector. The exploration corrected this in
its pre-run file, before any of its scripts existed (items A2-A3 there): that
restriction is only the polarisation-independent diagonal part of every
sector containing spin two; a true sector needs a representation of the
whole stabiliser. The exploration's pre-run file is kept verbatim as
`predictions_before_run_x671.txt` (no word had to be replaced); this phase's
own pre-run file is `predictions_before_run.txt`, written after reading the
exploration and before any source file of this phase existed. The
exploration's scripts are copied unchanged into `exploration_scripts/`
(scripts only, 20 Python files and 4 shell job lists; nothing was changed in
them, no comment needed replacing; they contain scratch paths and are not run
by this phase).

Labels: **[proved]** exact identity or exhaustive finite check plus a short
argument written here; **[computed]** exact computation at the stated member
or coupling; **[sampled]** exact arithmetic at finitely many points
(couplings, test fields, primes), no general statement; **[float-only]**
floating-point statement of the exploration, NOT ported, no verdict rests on
it; **[recalled]** standard fact quoted, not checked here; **[inferred]**
follows through an argument not machine-checked here; **[not ported]**.

Run:

```
cd studies/phase670_literal_vacuum_spin_two_sector_audit_001 && taskset -c 0-3 dotnet build -c Release
taskset -c 0-3 dotnet run --no-build -c Release --project studies/phase670_literal_vacuum_spin_two_sector_audit_001/Phase670LiteralVacuumSpinTwoSectorAudit.csproj
```

About 2 minutes wall; every parallel loop is capped at 4 workers and loops
are never nested; peak resident memory between 6.7 and 8.2 GB in the seven
complete runs made (measured by the program; it varies with the garbage
collector; the managed heap is capped at 9 GiB by a runtime option in the
project file). 32 of 32 checks pass. Outputs: `output/literal_vacuum_spin_two_sector_audit.json`
and `..._summary.json` (both carry the `checks` array). Links read-only
`Exact.cs`, `Hom.cs`, `Cliff.cs` of phase665; `Cl14.cs`, `Curved.cs`,
`ExactLA.cs`, `UPoly.cs`, `Report.cs` of phase666; `Geo.cs`, `ModLA.cs`,
`Cert.cs`, `Inv.cs`, `Fields.cs`, `Checks.cs`, `Analysis.cs` of phase667.

## 0. Verdict, stated plainly

* **No finite singular point and no four-dimensional dispersion relation**,
  neither in the spin-two diagonal block nor in the honest closed sector
  built on Sym^2(W). In both, the coefficient of the highest power of the
  fibre exponent in the determinant does not depend on omega: there are
  N = 1494, 1556, 1560, 1500 exponents per sector in the diagonal block
  (1992, 2136, 2126, 1992 in the closed sector) at every omega, the system
  is a regular first-order system in the fibre variable with singular points
  only at xi = 0 (regular) and at infinity (irregular) (3.C, 3.D).
* **The transverse-traceless degree-one mode is present and dynamical**
  (it lies in U_2, sector (k,P+), and is not in the algebraic part), **but it
  belongs to a continuum**: it is one component of a system with 1494
  exponents, coupled along the Clifford-degree chain 1-2-5-6-9-10-13; its
  leading-order relation contains the fibre derivative and is not an
  equation on the base (3.E).
* **No health verdict is possible for the honest closed sector.** The
  criteria of phase667 (readings I2-I5) presuppose a Hermitian pencil in a
  unitary normalisation. The closed sector on Sym^2(W) is non-unitary: its
  coupling is antisymmetric for the natural form, the pencil is real but not
  symmetric, and no real shift of the exponent is canonical. The criteria are
  NOT APPLICABLE; this was declared by the exploration before its run
  (its reading B2) and is kept. A verdict would need a unitary sector.
* **Out of reach here:** the unitary sectors containing spin two
  (infinite-dimensional polarisation spaces, infinitely many spins coupled
  [recalled]); exact thresholds of the spin-two diagonal block (only
  certified brackets); the connection problem between xi -> 0 and
  xi -> infinity.
* **Sign statements (diagonal block only).** eps = -1, side T: the
  zero-frequency form K0 is definite on all four spin-two sectors for
  0 < rho <= 1/50 (signs -,+,-,+), so the spin-two block does not tighten
  the threshold rho** = 0.0173267... of phase667; it first loses
  definiteness inside four certified brackets (3.F). eps = +1: even and odd
  blocks opposite-definite. Side S: both signs in every sector. These are
  necessary-structure statements about the polarisation-independent part,
  NOT the spectrum of a closed sector.
* **The extra term.** Its sign and normalisation are validated structurally
  (closure, antisymmetry), as in the exploration, and - own addition of this
  phase - directly on four polarised polynomial test fields through
  phase667's general operator (3.A). Four fields are not a proof.
* **Caveats.** Every sign statement depends on the Clifford sign convention
  eps and on x0 > 0. The background is that of phase665 (lambda = 1/5,
  metric of Y fixed, only the displacement equation solved), in the fibre
  signature (8,6) that the draft sets aside. Only H = (2N + N')/3 is treated.

## 1. Setting and conventions

* Everything of phase667, section 1, unchanged: Y of dimension 14, V =
  m* (x) Cl(m) of dimension 229376, {Gamma_a,Gamma_b} = 2 eps g_ab, scaled
  integer frame with Gram (eta_i; 2 eta_i eta_j; 2, 6, 12; 5), ray axis 3,
  side T eta = (-,-,-,+) (xi > 0, stabiliser so(3)), side S eta = (+,-,-,-);
  ray-gauge operator on values
  [A_nu omega d/domega + sig A_I + i omega B + C + C_K + x0 (H - c)],
  c = 312 - eps 15/(2 rho), rho = x0^2; unitary variables s~ = s + 2,
  sig~ = sig - 1; C_s = C + C_K - 2 A_nu + A_I symmetric;
  K0 = C_s + x0 (H - cG); Khat(rho) = [[M_ee, C_s],[C_s^t, rho M_oo]],
  M = H - cG, congruent to K0 for x0 > 0.
* A mode with base momentum k and polarisation in a representation F of
  Stab(k) = GL(3) x| R^3: Psi(A) = |det A|^sig M(kA) F(A)^-1 eps,
  M(p h) = rho(h)^-1 M(p) F(h). On the ray M(omega theta^3) lies in
  Hom_so(3)(F, V), and the reduced operator is
  [ray-gauge operator on values] M - sum_a sigma(theta^a) M F(e_a),
  a over the directions of gl(4) that fix p and are not in so(3).
* Multiplicity space of spin l: U_l = { v in V : rho(K_c) v = 0,
  Cas v = -l(l+1) v }, K_c the compact generator (K_01 on side T, K_12 on
  side S), Cas = sum eta_i eta_j rho(K_ij)^2 over the stabiliser: the REAL
  zero-weight slice. For l = 2: v = M(z), z = diag(1,1,-2). The invariant
  form on Hom(D_2, V) is (5/6) G(v,v') (Schur [recalled]; verified exactly on
  5151 pairs, check B4); on Hom(D_0, V), u = M(delta): G(u,u')/3.
* Sectors: (Clifford part k: degrees 1,2 mod 4; p: degrees 0,3 mod 4) x
  (spatial parity P = parity of the number of indices 0,1,2 carried).
  "Index-3 class" = parity of the number of indices 3 carried; only B
  changes it. Names (k,P+), (k,P-), (p,P+), (p,P-).
* F = Sym^2(W), W = ker k: gl(3) acts by F(X) y = X y + y X^t. Coupling
  (X_0 M)(f) = sum_a sigma(theta^a) M(e_a f + f e_a^t) over the five
  traceless spatial symmetric frame directions; the spatial trace acts by
  the scalar 2 with dual covector (tr - nu)/3, giving -(2/3)(A_I - A_nu):
  s~ = s + 2 + 2/3, sig~ = sig - 1 - 2/3. M(y) for traceless y is obtained
  from v through M(F(K) y) = rho(K) M(y) (five words in the generators).
* Modular statements use the primes 2^31 - 1 and 2147483629.

## 2. What is exact and how

* Bases of U_l: kernel modulo a prime in about 4100-4400 small blocks,
  rational reconstruction, every vector verified in exact integers under
  rho(K_c) and the Casimir; the count is confirmed by a character
  computation.
* Forms: this phase's own builder (128-bit accumulation, checked conversion
  to 64 bits), controlled entry by entry against phase667's linked builder on
  phase667's own basis (22.9 million entries, check B0). Closure: for every
  basis vector and every operator the image is tested for membership in U_l
  in exact integers (operator level, checks C0, C3, A4).
* Ranks: modular rank (lower bound) plus an exactly verified integer kernel
  of complementary dimension (upper bound) = exact rank (phase667's linked
  routine, applied on the blocks of fixed index-3 class).
* Regularity: full rank modulo 2^31 - 1 at a rational point (a non-zero
  residue of an integer proves the integer is non-zero); vectorised
  elimination of this phase.
* Inertia: an integer congruence certificate of this phase (`Cert2.cs`),
  same principle as phase667's: floating point only proposes T (here from a
  symmetric factorisation with diagonal pivoting); Z = T^t K T is computed
  exactly (128-bit under an enforced a-priori bound, then arbitrary
  precision) and scaled strict diagonal dominance of Z is checked in
  integers. A missing certificate is reported as missing, never as an
  inertia. Self-tests: against phase667's certificate and against
  fraction-free elimination on small blocks (F0), and against phase667's
  certificate on one full-size 1416-dimensional indefinite block (F0b).
* Values of the exploration that enter the program as COMPARISON or INPUT
  values only: the eight bracket end points of its bisection (inputs: the
  verdict at each is a certificate of this phase), its 12 non-trivial sector
  inertias at rho = 1/40, 1/10, 1 (comparison, to detect disagreement), and
  the expected ranks and coefficients (comparison).
* Exact rational arithmetic for the transverse-traceless mode (11 x 11 and
  49 x 49 matrices) and for the polynomial test fields (Gaussian rationals).
* NOT exact / not general, and labelled so: regularity and index-one are
  statements at the stated rational points modulo a prime; the test-field
  validation covers four fields; the sign statements for eps = +1 and for
  side S at the sampled rho.

## 3. Results

**A. Structure.**
* [proved] On side T, p = omega theta^3: exactly five frame directions of
  Sym fix p (S01, S02, S12, D0, D1), the kernel of S -> pS on Sym is
  6-dimensional (the sixth is the spatial trace D2 + (6/5) I), and the three
  further directions fixing p are the MIXED X_i = S_i3 + (1/2) K_i3, not
  symmetric, zero on W. **Count: 6 symmetric + 3 mixed.** The hand-over text
  and the exploration's pre-run text say "7"; the formula is unaffected
  (check A2).
* [proved] Commutators of spatial symmetric directions are non-zero elements
  of so(3) ([S01,S02] = (1/4) K12 etc.). So no representation of the
  stabiliser has the spatial symmetric directions acting by zero and so(3)
  acting with spin > 0: the extra term cannot vanish for spin > 0.
* [proved] The diagonal block (ray-gauge operator on values) maps U_l into
  U_l for l = 0, 1, 2 (operator-level membership test of every image, all
  sides and signs used): it commutes with the stabiliser. It is therefore
  NOT on this block that "does not close" can be seen. What is shown
  exactly: (i) the traceless projection of the action on Sym^2(W) is not a
  representation of the spatial symmetric directions (explicit non-zero
  defect); the action on the 6-dimensional Sym^2(W) is one (81 commutators);
  (ii) the coupling X_0 has non-zero blocks U_2 -> U_0 and U_0 -> U_2 in all
  four sectors (23311, 24809, 25029, 23531 non-zero entries each way): the
  true operator of a mode with a spin-two polarisation part does not
  preserve that part; (iii) the corrected construction closes: every image
  of X_0 lies in U_0 resp. U_2 (11264 + 11264 + 3904 membership tests, 0
  failures) (checks C0, A4).
* [recalled + computed] No finite-dimensional representation of gl(3)
  restricts to so(3) as D_2 alone: irreducible dimensions of sl(3) are
  (p+1)(q+1)(p+q+2)/2 [recalled]; those of dimension <= 5 are 1 and 3
  [computed]. Smallest ones containing D_2: Sym^2(W) and its dual
  (D_0 + D_2), traceless End(W) (D_1 + D_2); non-unitary. Unitary ones are
  infinite-dimensional [recalled, not checked] (check A3).
* **Own addition** [sampled: four fields]. phase667's general operator
  sum_A sigma(theta^A) nabla_A, applied to four V-valued equivariant
  polynomial fields of degree two in a constant vector (a polarisation
  eps (x) eps, restricted to the transverse surface p.e = 0), reproduces on
  the ray exactly the reduced operator of the closed sector on
  (u, v) = (M(delta), M(z)): ray-gauge operator on values minus
  (2/3)(A_I - A_nu) minus X_0. Five wrong variants (X_0 with the opposite
  sign, X_0 dropped, trace scalar 0, trace scalar with the opposite sign,
  isotropy term dropped) all fail on each of the four fields. The same
  polynomial routine reproduces the integer forms X02, X22, X20 on all 160
  basis vectors of Clifford degree <= 2 (548384 entries). The v-component of
  the first field is the transverse-traceless vector of 3.E (check A5).

**B. Multiplicities.**
* [proved] m_l = 3904, 9728, 11264, 9024, 5184, 2048, 512, 64 for
  l = 0..7 (character count; sum (2l+1) m_l = 229376), and verified integer
  bases of exactly these dimensions for every l = 0..7 on side T and for
  l = 0, 2 on side S, agreeing with the characters by Clifford degree, by
  sector and by index-3 class (the exploration built l = 0, 1, 2 on T and
  l = 2 on S) (B1, B2).
* [proved] U_2 by sector: 2784, 2856, 2848, 2776; by Clifford degree
  1, 15, 85, 299, 751, 1397, 1979, 2210, 1979, 1397, 751, 299, 85, 15, 1.
  Degree one: 15 = 7 + 4 (P+, index-3 even / odd) + 4 (P-).
* [computed] l = 0 control through the new code path (a different basis of
  phase667's space): sector dimensions 944, 1036, 1008, 916 and
  N = 498, 580, 566, 492, compressions zero, pencil regular (B3).
* [computed] Schur factor 5/6 verified exactly on 5151 pairs (B4); four
  redundant words in the generators reproduce the same M(y) on all 11264
  basis vectors (each generates a copy of D_2 with the stated intertwiner).

**C. Spin-two diagonal block.**
* [proved] N = rank A_nu = 1494, 1556, 1560, 1500 (total 6110; algebraic
  part dim ker A_nu = 5154) as EXACT ranks in all sixteen cases (4 sectors,
  2 sides, 2 signs). The exploration had exact ranks for (T,-1) and (S,-1),
  modular ranks for (T,+1), nothing for (S,+1) (C1, C3).
* [proved] The compressions of B, C_s and A_I to ker A_nu vanish
  identically (exact integers, all sixteen cases). (H - cG) compressed to
  ker A_nu is non-degenerate at x0 = 1/10 and 2 [computed, mod 2^31-1].
  Hence index 1 there, the leading coefficient in s~ independent of omega,
  NO finite singular point [determinant argument of phase667, inferred]
  (C2, C3). The pencil is regular for (T,-1) at two rational points
  [proved]; regularity for the other three cases: not ported.
* [proved] Degree chains of the first-order part: 1-2-5-6-9-10-13 in the k
  sectors, 0-3-4-7-8-11-12 in (p,P+), 3-4-7-8-11-12 in (p,P-). The single
  degree-14 vector of (k,P+) is decoupled (H = 0 on it): a separate
  algebraic 1 x 1 block, as phase667 found for l = 0 (C4).
* [proved] l = 1: N = 1352 + 1276 + 1304 + 1376 = 5308; compressions zero;
  pencil regular (C5).

**D. The closed sector on Sym^2(W)** (side T, eps = -1).
* [proved] Dimensions 3728, 3892, 3856, 3692. For the form
  G(u,u')/3 + (5/6) G(v,v') the coupling is exactly antisymmetric:
  (1/3) X02 = -(5/6) X20^t and X22 = -X22^t in all four sectors (D1).
* [proved] The compression of X_0 to ker A_nu (on U_0 + U_2) vanishes
  identically; N = N_0 + N_2 = 1992, 2136, 2126, 1992; with C: no finite
  singular point (D2).
* [proved] The pencil is regular: full rank modulo 2^31 - 1 at one rational
  point in all four sectors (D3).
* [float-only, NOT ported] the exploration's exponent ranges of this sector
  (at rho = 1/100, sector (k,P+): 1828 of 1992 exponents with real part
  below its tolerance, the rest with |Re s~| <= 0.0028). No claim is made.

**E. The transverse-traceless degree-one mode.**
* [computed] v_TT = sum_{a,b<3} z_ab theta^a (x) Gamma^b lies in U_2,
  sector (k,P+), index-3-even class, Clifford degree one; it is a pure hook
  vector, H v_TT = -48 v_TT; G(v_TT,v_TT) = 6 (eps = -1; -6 for eps = +1);
  A_nu v_TT != 0, so it is dynamical (E1). The degree-one part of (k,P+) has
  dimension 11 (H = -48 seven times, +48 four times); the first-order part
  couples degree one only to degree two (dimension 49; H = -56/3, 112/3, 224
  with multiplicities 37, 11, 1), which is coupled on to degree five.
* [computed] Eliminating degree two at leading order in 1/c, the diagonal
  element on v_TT gives, for both signs,
  xi - s~^2/2 = u_TT = -eps rho (c+48)(c+56/3)/4 - 245/104
                 - (36/13)(c+56/3)/(c-224).
  Coefficients (divided by G(v_TT,v_TT), eps = -1): on -56/3: ss = 2,
  oo = 4, cc = 245/26; on 224: cc = 144/13; nothing on 112/3; the mixed
  terms vanish on the diagonal (E2).
  **Limits of this relation:** it is asymptotic in 1/c (rho -> 0); it
  ignores the coupling of degree two to degree five and the off-diagonal
  couplings of v_TT to the other ten degree-one vectors (present in the cc,
  s and o terms); and it contains the fibre derivative (s~ stands for
  omega d/domega + 2, coefficient 1/2 = g^-1(nu,nu)), so it is a relation on
  the 14-dimensional total space, not an equation on the base.
* [computed] Its second-order part and leading term agree with the hook-1
  shell of phase666, u = -eps rho (mu_1 - c)(mu_2 - c)/4, mu_1 = -48,
  mu_2 = -56/3; the two further terms are curvature corrections (E3).

**F. Signs (diagonal block).**
* [proved] eps = -1, side T: G = s E with E positive definite, s = +1 on
  P+, -1 on P- (sign rule checked on all 229376 monomials); spec(H) on U_2
  and on U_1 lies in phase666's table, least value -48, so sH + 48 E >= 0
  (F1).
* **Argument (own variant of phase667's concavity argument).** With x = x0,
  F(x) := - s x K0(x) = (15/2) E - x s C_s - x^2 (sH + 48E) + 360 x^2 E.
  Replace the convex term by its tangent line at x1:
  R(x) := F(x) - 360 (x - x1)^2 E is concave in x, R(x1) = F(x1) and
  R(0) = (15/2 - 360 rho1) E, positive iff rho1 < 1/48. Hence **if K0 is
  definite at one rho1 < 1/48, it is definite on all of (0, rho1]** [proved].
  For a step [x_i, x_j] beyond 1/48 take the tangent at x_j: one certificate
  at rho_i with c lowered by 360 (sqrt(rho_j/rho_i) - 1)^2 (bounded above by
  a rational, then rounded down to a multiple of 1/1024) plus the direct
  certificate at rho_j prove definiteness on [rho_i, rho_j].
* [proved] K0 is definite on all four spin-two sectors for 0 < rho <= 1/50,
  signs -, +, -, + (one certificate pair per sector at rho = 1/50; the
  exploration used 29-step chains). **No tightening of the phase667
  threshold** (F2).
* [proved] First loss of definiteness, certified brackets (definite on
  (0, lo], not definite at hi; one chain step from 1/50 to lo suffices in
  every sector):
  (p,P+): (0.0226711988, 0.0226712036), inertia (1,2847) at hi;
  (p,P-): (0.0327041625, 0.0327053070), (2774,2);
  (k,P-): (0.0510330200, 0.0510341644), (2854,2);
  (k,P+): (0.0529430389, 0.0529441833), (1,2783).
  The end points are the exploration's (inputs); there they came from a
  sampled bisection. Here "first" is proved (F3). Independent corroboration
  of the argument: every point visited by the exploration's bisections below
  lo, and this phase's direct certificates at 1/40 in three sectors, are
  definite.
* [sampled] Exact inertia of Khat at rho = 1/400, 1/100, 1/64, 1/55, 1/50,
  1/40, 1/10, 1 (64 direct certificates), equal to the exploration's in all
  32 cases; at rho = 1/10: (11,2773), (2844,12), (5,2843), (2774,2); at
  rho = 1: (40,2744), (2808,48), (5,2843), (2774,2); (p,P+) at 1/40:
  (1,2847) (F4).
* [proved, own addition] l = 1 diagonal block: definite on (0, 1/50] in all
  four sectors (F5).
* [sampled / proved] eps = +1, side T: even and odd blocks of M = H - cG
  opposite-definite in every sector at rho = 1/400, 1/100, 1/64, 1/50 (216
  small certificates; M couples neither Clifford degrees nor index-3
  classes). With the sign rule and the spectral table, both checked for
  eps = +1, phase667's argument gives this for every rho < 1/48 [proved
  given those two facts] (F6).
* [sampled] eps = -1, side S: in every sector Khat is negative definite on
  the index-3-even class and positive definite on the odd class at
  rho = 1/400, 1/100, 1/64 (24 certificates): both signs inside every
  sector (F7).

**G. Not ported, no claim made.** Float-only items of the exploration: the
exponent statistics of the Sym^2(W) sector, the invariant-subspace searches
(m11, m11b; no output retained). Not ported: the cone statement at the
irregular point (m10, sampled modulo primes), the end-block determinant
polynomials (m9; the exploration found no invariant end block in the
sectors and at the ends where the first loss of definiteness occurs),
regularity for the cases other than (T,-1), full Khat inertia for eps = +1
(it follows from F6: inertia = (number of even, number of odd) up to order).

## 4. Agreement and disagreement with the exploration

**Reproduced exactly:** all eight multiplicities and the sector and degree
profiles; N for l = 0, 1, 2; the vanishing compressions; index one; the
degree chains with the degree-14 vector decoupled; the antisymmetry of the
coupling with the weights 1/3 and 5/6; the vanishing compression of X_0;
regularity of the closed sector; location, hook value, G-norm and all
coefficients of the transverse-traceless relation; the sign pattern
-,+,-,+; all 32 sampled inertias; the eight bracket end points; the eps = +1
block signs; the side-S pattern.

**Disagreements:** none in any ported number.
1. Wording: "the 7 directions of Sym that fix p (five traceless spatial, the
   spatial trace, and X_i)". Six symmetric directions fix p; the X_i are
   three and not symmetric. No formula depends on it.
2. The exploration's pre-run multiplicities of D_2 in degree one (9 + 6)
   are wrong; its own outputs and this phase give 11 + 4.

**Strengthened:** one certificate instead of a 29-step chain (new argument,
see section 7); proved first-loss brackets instead of sampled ones; exact
ranks for eps = +1 and for (S,+1); bases for all l; the extra term tested
on fields; l = 1 definiteness on (0, 1/50].

**Failures and redefinitions of the exploration** (as visible in its
retained files; anything not retained cannot be listed):
* The question it was given was wrongly framed; it re-formulated it before
  running (A2-A3 of its pre-run file) and declared B2 (no health verdict for
  a non-unitary sector) before running.
* Failed or imprecise pre-run statements: degree-one multiplicities (above);
  total N guessed 6000-6100 (it is 6110); "threshold possibly tighter, 50%"
  (it is not); P8 "exponents generically have non-zero real parts (80%)" -
  its float cross-check found most real parts below tolerance (float-only,
  not ported).
* Its attempt to obtain exact thresholds through invariant end blocks (m9)
  failed in the relevant places (blocks not invariant); the two invariant
  blocks it found (dimension 9, no positive root; dimension 2, root
  0.0463814...) do not govern the first loss of definiteness. Its float
  searches for other invariant subspaces (m11, m11b) left no output.
* Ranks for eps = +1 only modulo primes ("quick" mode); the float exponent
  cross-check only for one sector; the cone statement with two primes for
  one sector and one prime for the others.
* The docstring of m9 still carries the label and usage line of the script
  it was copied from.

## 5. Failures and redefinitions in this phase, before the final run

1. Cost prediction wrong (too pessimistic): I expected 1400-dimensional
   exact certificates to be the bottleneck and planned reductions. With the
   reorganised certificate one costs about 2.4 s; nothing had to be reduced
   and the scope was ENLARGED after the first timings: bases for all l,
   closure tests for every build, all sixteen rank cases, the exploration's
   full sample lists, l = 1, the full-size cross-check F0b, and the
   test-field validation (announced as "not promised").
2. First complete run: 30 of 31. F7 failed through an error of mine: the
   sign rule for side S was coded as (-1)^(index-3 parity) for ALL monomials
   of V; that form holds only on the index classes of U_l. The rule is now
   "product of the Gram signs carried" (side S: number of indices 1,2,3) and
   holds on all 229376 monomials; the 24 certificates were unaffected.
3. F2 first used the certificate at 1/50 with the LOWERED c that also starts
   the chain of F3 (correct but confusing); it now uses the direct
   certificates at 1/50, and F3 keeps the lowered ones.
4. Chain: I expected "a few steps per sector" beyond 1/48; the development
   tool (`probe greedy`) accepted the single step 1/50 -> lo at the first
   attempt in all four sectors. The lists in `Probe.cs` are fixed; each run
   re-certifies them.
5. A check text claimed the exploration had not recorded the closed-sector
   regularity for two sectors; it had (all four, two primes). Text fixed
   before the final run.
6. One build error (a missing using directive); no other.
7. Memory: the peak varied from run to run (6.7 to 8.2 GB) although the
   live data are smaller; large objects are now released and the heap
   compacted at four points, and the managed heap is capped at 9 GiB in the
   project file. The cap was never reached.
8. Prediction P-A (count 6 + 3) confirmed; the side-S pattern for the P-
   sectors, which I had not predicted, is the same as for P+.

## 6. Not claimed

Anything about unitary sectors; any health verdict for the closed sector;
exact thresholds of the spin-two block; the connection problem; any
normalisable or discrete level; anything at non-zero determinant-momentum;
the equation-first operator; the relation of 3.E beyond leading order or as
an equation of a closed sector; the extra term for fields other than the
four tested; sign statements for eps = +1 at rho >= 1/48 or for side S
beyond the three sampled rho; which eps the draft intends; the metric
equation; any relation to observation.

## 7. What an independent verifier should re-derive first

1. **The tangent-line argument of 3.F** (new in this phase, and the reason
   four certificate pairs replace 116): the identity for F(x), the sign of
   the term 360 x^2 E, concavity of R, the end-point value R(0), and the
   translation of "F(x_i) - 360 (x_j - x_i)^2 E" into "c lowered by
   360 (sqrt(rho_j/rho_i) - 1)^2 in Khat(rho_i)", including the direction
   of both roundings.
2. The extra term: the sign of sum_a sigma(theta^a) M F(e_a), the scalar
   2/3 of the spatial trace, and that the mixed directions X_i act
   trivially; then check A5 with a field of one's own.
3. The identification of U_2 with the zero-weight slice, the index classes
   allowed for each l, and the intertwiner M(F(K) y) = rho(K) M(y) (order of
   the words).
4. One 1400-dimensional inertia by a different exact method (F0b compares
   only two certificates of the same kind).
5. The coefficients 245/104 and 36/13 by hand from the 49-dimensional
   degree-two block, and the statement that off-diagonal couplings are
   present.
6. The count 6 + 3 and the commutators [S,S] in so(3).
