# Phase667 - base-momentum sector of the fluctuations around the literal vacuum

**Status of this document.** OUR analysis of the quadratic fluctuation
operator around the background of phase665 (displacement T0 = x0 Gamma_a e^a
on the total space Y at lambda = 1/5, metric of Y fixed), now for modes that
carry a momentum k along the base. It is not the author's theory and not a
prediction. No number here is compared with any measurement, nothing carries
a unit, nothing is validated as a property of any observed particle; every
number is a property of the stated algebraic or geometric setting.
`promotedPhysicalMassClaimCount = 0`. Not wired into the generator,
traversal, package or integrity surfaces; writes only inside its own
directory.

**History.** Explored in Python outside the repository on 2026-12-10 (label
x668; numpy / scipy / sympy; exact integers and rationals, modular
arithmetic, and floating point for several illustrations), then ported and
re-derived exactly here in C# the same day. The exploration's pre-run file is
kept as `predictions_before_run_x668.txt` (verbatim except ONE word, replaced
and marked in place, to comply with the repository's text rules); this
phase's own pre-run file is `predictions_before_run.txt`, written after
reading the exploration and before any source file of this phase existed.
The exploration's scripts are copied unchanged into `exploration_scripts/`
(scripts only; they contain scratch paths and are not run by this phase).

Labels: **[proved]** exact identity or exhaustive finite check plus a short
argument written here; **[computed]** exact computation at the stated
member or coupling; **[sampled]** exact arithmetic at finitely many points
(couplings, directions, primes), no general statement; **[float-only]**
floating-point statement of the exploration, NOT ported, no verdict rests on
it; **[inferred]** follows through an argument not machine-checked here;
**[not ported]**.

Run:

```
cd studies/phase667_literal_vacuum_base_momentum_sector_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase667_literal_vacuum_base_momentum_sector_audit_001/Phase667LiteralVacuumBaseMomentumSectorAudit.csproj
```

About 60 seconds wall; every parallel loop is capped at 4 workers and loops
are never nested; peak resident memory 3.6 GB (measured; the process shows
15 operating-system threads, at most 4 of them computing). 32 of 32 checks
pass. Outputs: `output/literal_vacuum_base_momentum_sector_audit.json` and
`..._summary.json`. Links read-only `Exact.cs`, `Hom.cs`, `Cliff.cs` of
phase665 and `Cl14.cs`, `Curved.cs`, `ExactLA.cs`, `UPoly.cs`, `Report.cs`
of phase666.

## 0. Verdict, stated plainly

* **In the sectors treated there is NO four-dimensional dispersion
  relation, no finite singular point and no intrinsic discrete level.** The
  reduced equation does not contain k at all: every k != 0 gives the same
  ordinary differential-algebraic system in the single invariant
  xi = g^-1(k,k), with 2136 exponents per k, regular singular at xi = 0 and
  irregular at infinity (sections 3.A-3.C).
* **eps = -1.** For rho < rho** = 0.0173267496389... the side xi > 0
  ("side T") passes the readings I1-I5 of the criteria fixed before the
  exploration ran: all exponents at xi -> 0 oscillatory, semisimple, one
  sign per sector. The side xi < 0 ("side S") does not: both signs occur
  inside every closed sector (3.D).
* **eps = +1.** For rho < 1/48 no exponent is oscillatory and, on side T,
  no solution tends to zero at both ends: the modes are evanescent (3.E).
* **The field pulled back to a section obeys no closed four-dimensional
  equation** [inferred: a general solution is a superposition over k with
  arbitrary amplitudes of fibre profiles; this is a remark, not a check].
* **No symmetry protects a massless helicity-two-type mode on this
  background**: base diffeomorphisms do not lift to symmetries of the
  operator (3.F).
* **Out of reach here:** the helicity-carrying sectors (THE
  HELICITY-TWO PARTS OF h_ab ARE NOT IN THE SECTOR TREATED), the connection
  problem between the two ends xi -> 0 and xi -> infinity, and the unitary
  determinant-momentum mu != 0 (for which the exploration's pre-fixed
  criterion failed as a formulation, section 4).
* **Caveats.** Every sign statement depends on the Clifford sign convention
  eps and on x0 > 0. The metric of Y is fixed; only the displacement
  equation is solved. The criteria reading "oscillatory = passes" is the one
  phase666 adopted after its run; here it was fixed before (by the
  exploration).

## 1. Setting and conventions

* As phase666: Y of dimension 14, signature (8,6), lambda = 1/5, L = 1, B the
  Levi-Civita spin connection; {Gamma_a,Gamma_b} = 2 eps g_ab;
  V = m* (x) Cl(m), dimension 229376; E3A, the pairing and its "u-type" real
  form G as there; sigma(theta) t = E3A(theta ^ t); N, N', H = (2N + N')/3.
  Operator L t = n_E [E3A(d_B t) + x0 (H - c) t], c = 312 - eps 15/(2 rho),
  rho = L x0^2. Only H ("action-first") is treated.
* Own geometry class for a general diagonal eta (phase665 fixes
  eta = (+,-,-,-)): scaled frame e_i; S_ij/2; D_k/2; (5/4) I, integer Gram
  (eta_i; 2 eta_i eta_j; 2, 6, 12; 5). On eta = (+,-,-,-) with phase666's
  scaling it coincides entry by entry with phase666's linked frame (check
  A1b). The ray axis is always 3: side T is eta = (-,-,-,+) (xi > 0,
  stabiliser so(3) on the axes 0,1,2), side S is eta = (+,-,-,-) (xi < 0,
  stabiliser so(1,2)).
* Modes: phi(A,b) = exp(ik.b) |det A|^sig Psi(kA), p = kA the frame
  components of k, Psi(p h) = rho(h)^-1 Psi(p) for h in O(eta). Left-invariant
  fields act by e_m -> i p_m, S -> (pS).d/dp + sig tr S;
  nabla_m = i p_m + rho(Lambda(e_m)), nabla_S = S (Lambda(S) = 0).
* Ray gauge p = omega theta^3, xi = eta_33 omega^2:
  [A_nu omega d/domega + sig A_I + i omega B + C + C_K + x0 (H - c)] Psi = 0
  on V^stab, with A_nu = sigma(nu), nu(S) = S^3_3; A_I = sigma(tr);
  B = sigma(theta^3); C = sum_m sigma(theta^m) rho(Lambda(e_m));
  C_K = (1/2) sum_{i<3} sigma(theta^{S_i3}) rho(K_i3) in the scaled frame.
* Unitary variables: s~ = s + 2, sig~ = sig - 1 (al_nu = 4, al_I = -2);
  C_s = C + C_K - 2 A_nu + A_I is symmetric; K0 = C_s + x0 (H - c);
  Khat(rho) = [[M_ee, C_s],[C_s^t, rho M_oo]] with M = H - c G is congruent
  to K0 for x0 > 0 (even / odd refers to the Clifford degree).
* Sectors: (Clifford part k: degrees 1,2 mod 4; p: degrees 0,3 mod 4) x
  (class b = common parity of the indices 0,1,2). "Index-3 parity" = parity
  of the number of indices 3 carried; only B changes it.
* Modular statements use the primes 2^31 - 1 and 2147483629.

## 2. What is exact and how

* Invariants: kernel modulo a prime in 4096 small blocks, rational
  reconstruction, every vector verified in integers; the count is confirmed
  by a character computation. Forms: exact integers (128-bit accumulation,
  checked conversions) over stated denominators.
* Ranks: modular rank (a lower bound) plus an exactly verified rational
  kernel of complementary dimension (an upper bound) = exact rank.
* Regularity: full rank modulo a prime at a rational point (a non-zero
  residue of an integer is a proof that the integer is not zero).
* Inertia: an integer congruence certificate. Floating point only proposes
  an integer matrix T (from a Cholesky factor or an eigen-decomposition);
  Z = T^t K T is computed exactly (128-bit products with an enforced
  a-priori bound, then arbitrary precision) and scaled strict diagonal
  dominance of Z is checked in integers; then T, K are non-singular and
  inertia(K) = signs of diag(Z) (Gershgorin, Sylvester). A missing
  certificate is reported as missing, never as an inertia. Self-test against
  fraction-free elimination: check D0. The zero-frequency form does not
  couple the two index-3 classes, so every certificate is on a block of
  about half the sector.
* Thresholds: exact determinant polynomials of invariant blocks
  (interpolation over Q of determinants obtained by Chinese remaindering
  under a Hadamard bound), exact division, Sturm counts.
* Values of the exploration that enter the program as COMPARISON inputs
  only (to detect disagreement, never as results): its 52 reported sector
  inertias (D3), the coefficients of its degree-8 and degree-14 polynomials
  (tested for exact divisibility into determinants computed here), and
  phase666's quartic (to locate rho*). Phase666's table of H is an input of
  D2, where it is verified on the invariant sector.
* NOT exact, and labelled so: the cone statement C5 and the two-side
  relation C6 (modulo two primes at finitely many rational points).

## 3. Results

**A. Reduction.**
* [proved by the formulation] The coefficients of the operator on
  Psi(p) depend on A only through p = kA; the sector closes and k drops out.
* [computed, all 229376 components, sparse exact polynomials in p, both
  sides, both eps] d_B d_B = F_B on four equivariant Clifford-valued test
  fields (p-slash, p-slash Gamma_I, Gamma(p.p), xi p-slash); this fixes the
  relative normalisation of the momentum term, the fibre-derivative term and
  the connection term (A4).
* [computed] The isotropy term follows from equivariance: on the ray,
  d Psi/dp_a = - rho(K) Psi / (omega K^3_a), so the coefficient is
  -(S^3_a / K^3_a) = +1/2 in the scaled frame. The ray-gauge operator
  reproduces the general operator on the ray for the four fields above (A5)
  and for four further V-valued fields of this phase that are not d_B images
  (A6); the coefficient times -1, 0 or 2 fails on seven of the eight.
* [proved] dim V^stab = 3904 on both sides, by Clifford degree
  3,14,42,122,285,488,646,704,646,488,285,122,42,14,3: character count and
  verified explicit bases agree (A3).
* [computed] On the 216-dimensional subspace of invariants of the whole
  isotropy algebra C_K vanishes and the monic characteristic polynomials in
  z = s~^2 equal those produced by phase666's own linked code, for both eps,
  on both sides, at rho = 1/100 and 1/4 (A7).

**B. Closed sectors.**
* [computed] Dimensions 944, 1036, 1008, 916 ((k,0), (k,1), (p,0), (p,1));
  no entry of any form couples different sectors; gradings as stated (B1).
* [proved] Clifford degree 1 alone is NOT closed. The first-order part
  couples the degrees of sector (k,0) along the single path
  1-2-5-6-9-10-13. **Correction to the exploration's stated chain
  (..-13-14):** degree 13 and degree 14 are not coupled; in even dimension
  the top-degree element anticommutes with every odd element, so E3A
  annihilates the degree-14 components. The three degree-14 invariants are a
  separate closed block on which the operator is algebraic, x0 (H - c) with
  H = 0. Sector (k,0) is therefore 941 + 3. No number depends on this (B2).
* [computed] Of the 14 degree-one invariants exactly two have both indices
  on the base, both diagonal: h = a (eta on the transverse directions) +
  b (p (x) p). **Only these so(3)-scalar parts of the symmetric degree-one
  field occur. The helicity-two parts are not in the stabiliser-invariant
  sector and are NOT treated.** (B3)

**C. The ordinary differential-algebraic system.**
* [proved] N = rank A_nu = 498, 580, 566, 492, total 2136 exponents per k,
  as exact ranks, in all 16 cases (4 sectors, 2 sides, 2 eps) (C1).
* [proved] The compressions of B and of C_s to ker A_nu vanish identically
  (exact integers, all 16 cases). Hence the coefficient of the highest power
  of s~ in det P(s~, omega) does not depend on omega: index 1 wherever
  (H - c G) compressed to ker A_nu is non-degenerate, and NO finite singular
  point. xi = 0 is a regular singular point, infinity an irregular one (C2).
  Non-degeneracy [computed] at x0 = 1/10 and 2 in all 16 cases (C4).
* [proved] The pencil is regular in all 16 cases: generic kernel 0 (C3).
* [sampled modulo two primes at seven rational directions, as in the
  exploration, same coverage] top-degree part of det P proportional to
  (s~^2 - 2 omega^2)^(N/2) on side T and (s~^2 + 2 omega^2)^(N/2) on side S
  (C5). Not a proof of the polynomial identity.
* [sampled modulo two primes at five points] det P_T(omega -> i omega) /
  det P_S is constant: the two independently built sides are one equation
  (C6).

**D. eps = -1.**
* [proved] G = (positive form) x (parity) on all of V: on the 229376
  monomial basis vectors the sign is the product of the Gram signs carried.
  On the invariant bases G_ij = s_i E_ij with E a positive-definite Gram
  matrix; s = (-1)^b on side T (G definite on every sector), s = (-1)^(index-3
  parity) on side S (indefinite on every sector; signatures 486/458,
  518/518, 490/518, 458/458) (D1).
* [proved] spec(H) on V^stab lies in phase666's table, least value -48:
  for every basis vector the product of (H - value) over the components that
  exist vanishes in the full space. So E (H + 48) >= 0 on side T (D2).
* **Argument** [proved]. If K0 is definite and (s~ A_nu + K0) v = 0, then
  v^+ K0 v = - s~ v^+ A_nu v with the left side real and non-zero and
  v^+ A_nu v imaginary: s~ = i w, w real and non-zero. -K0^-1 A_nu is
  skew-adjoint for the form K0, hence diagonalisable with exactly rank A_nu
  non-zero eigenvalues 1/s~. And sign(w x flux) = sign(K0) with
  flux = v^+ (-i A_nu) v. So all N exponents are oscillatory, semisimple,
  with one sign per sector (D8).
* [sampled] Exact inertia of Khat at the 13 pre-fixed rho on side T: all
  104 certificates obtained, all 52 sector inertias equal to the
  exploration's (table `zeroFrequencyInertiaSideTEpsMinus`) (D3).
* **Interval statements** [proved, using D2]. With G = s E, x = x0:
  - s x K0(x) = (15/2) E - s x C_s - x^2 E (H + 48) + 360 x^2 E.
  On [x_i, x_j] this is >= R(x) := the same with 360 x_i^2, which is concave
  in x; R(x_i) > 0 is the previous step and R(x_j) > 0 is one certificate
  (c lowered by 360 (rho_j - rho_i)/rho_j and then rounded DOWN to a multiple
  of 1/4096, and 1/rho in front of P_ee replaced by its integer part; both
  only weaken the matrix). The chain starts at rho = 0.
  This is the exploration's argument; the chain points here are this
  phase's own fixed lists (found by the search tool in `Chain.cs`, argument
  `search`), and each run re-certifies every step.
* **Sector (k,0): exact threshold** [proved; a strengthening]. The
  43-dimensional end block U = V_1 + W (W = the 29 vectors of V_2 whose C_s
  image has no degree-5 part) is invariant under K0 for every rho.
  rho^29 det(Khat|U) is an exact polynomial of degree 43, divisible by
  3952161938649120768000 rho^8 + 893765489074687180800 rho^7
  + 70008946241191280640 rho^6 + 2520927691801034752 rho^5
  + 37284310521481216 rho^4 - 198507943392000 rho^3 - 14764810005000 rho^2
  - 191795343750 rho - 854296875, which has exactly one positive root
  rho** in (0.01732674963893, 0.01732674963894); the cofactor has no
  positive root (D4). rho** is below phase666's rho* in
  (0.0194436, 0.0194437). On the G-orthogonal complement U' the chain is
  run for - s Khat + kappa [(1/rho) P_ee + P_oo], P = sum_u (E u)(E u)^t
  (zero exactly on U'), 8 steps to 1147/65536. Result: for
  0 < rho <= 0.017502, K0 is definite on (k,0) **if and only if
  rho < rho****; one wrong-sign direction above (D5). The exploration had
  "definite for 0 < rho <= 0.017326749473" and rho** as a root.
* **Sector (p,0): exact threshold** [proved; a strengthening]. The
  83-dimensional high end block (36 + 47 by index-3 parity) is invariant;
  its exact determinant has two roots in (0, 1484/65536]:
  rho_3 = 0.0226362689662... and 0.0226391557777...; the exploration's
  degree-14 polynomial divides it and vanishes at the first. With the chain
  on the complement (13 steps): definite on (p,0) if and only if
  rho < rho_3, for 0 < rho <= 0.022644 (D6). The exploration had
  "<= 0.022636268734".
* **Sector (k,1): bracket only** [proved / computed]. No small invariant
  end block. Plain chain, 59 steps: definite for
  0 < rho <= 221445/4194304 = 0.05279660; exact inertia (1034,2) at
  0.05279827. **The exploration's 0.052797629412 is NOT reproduced to its
  precision** (D7).
* **Sector (p,1)** [proved on (0, 1/16], own addition: plain chain, 5
  steps; sampled beyond]: definite; also at all 13 samples (up to rho = 4).
* **The window** [proved]: for every 0 < rho < rho** all four T-sectors are
  definite (D9), so all 2136 exponents are oscillatory and semisimple with
  one sign per sector on side T.
* **Side S** [ranks exact, signs sampled at rho = 1/400, 1/100, 1/64]: the
  zero-frequency form is negative definite on the first index-3 class and
  positive definite on the second, in every sector; the exponents split
  254/244, 290/290, 276/290, 246/246 between the two signs (D8).

**E. eps = +1, rho < 1/48.**
* [sampled, six rho, 96 certificates] even and odd blocks of M = H - c G
  are definite of opposite signs on every T-sector (E1).
* [proved given D1, D2] c < -48 exactly when rho < 1/48; G = (-1)^b
  (-1)^degree E and H is E-self-adjoint with spectrum >= -48 > c, so the
  statement holds for every rho < 1/48. Consequences: (1) for real w the
  form i w A_nu + C_s + x0 M has no kernel (eliminate the even part: what
  remains is x0 M_oo - X^+ M_ee^-1 X / x0, definite), so no exponent is
  oscillatory; (2) with S = +1 / -1 on even / odd degree, S A_nu and S B are
  real symmetric, S C_s real antisymmetric, S M definite, so along any
  solution omega d/domega (Psi^+ S A_nu Psi) = - 2 x0 Psi^+ S M Psi has one
  strict sign: no non-zero solution tends to zero at both ends on side T
  (E2). The monotone quantity is this phase's own way of writing the
  exploration's "positivity identity"; it is an argument, not a computation.

**F. Base diffeomorphisms.**
* [proved for plane waves with constant polarisation] The lift
  Z = exp(ik.b)[e^a e_a + i Sym_eta(e (x) p)] of eps^mu exp(ik.x) d_mu is
  not a Killing field of the total-space metric: Lie_Z g has 40 non-zero
  components, all base-fibre, all quadratic in k, trace zero; constant
  translations are Killing (F1).
* The induced variation is a pure degree-one hook (H h = -48 h) and
  L(delta T) = (x0/2)[sigma.nabla h - x0 (48 + c) h] with sigma.nabla h
  non-zero of Clifford degree 2: non-zero for every x0 != 0 and every c
  (F2). No gauge-type invariance from base diffeomorphisms.

**G. Float-only items of the exploration: NOT ported, no claim made.**
The confinement statements (no solution decaying at xi -> 0 inside the
window; decomposition of an integrated solution into growing and decaying
parts), the numerical exponent ranges and turning points, the real pair of
exponents at rho = 1/50, the fibre profiles and the remarks on an amplitude
at the section. Also not ported: everything at mu != 0, the second
("equation-first") operator, kernels of B and mixed directions, the sampled
inertia tables for side S and for eps = +1 beyond what D8 and E1 use, and
samples at rho >= 10.

## 4. Agreement and disagreement with the exploration

**Reproduced exactly:** 3904 and the degree profile; sector dimensions;
al_nu = 4, al_I = -2; the coefficient 1/2 of the isotropy term; all four
validation identities; the phase666 comparison; N = 498, 580, 566, 492;
vanishing compressions; regularity in 16 cases; the cone and two-side
statements at the exploration's own coverage; the sign structure of G; all
52 sampled inertias; the 43-dimensional block, its determinant, the degree-8
polynomial and rho**; the degree-14 polynomial as a divisor; the side-S
splits; the opposite-definite blocks for eps = +1; the 40 components and the
hook statement.

**Disagreements / corrections:**

1. The stated degree chain 1-2-5-6-9-10-13-14 is wrong at its last link
   (3.B). A structural correction; no number changes.
2. Sector (k,1): the 12-digit endpoint is reproduced only as the bracket
   (0.05279660, 0.05279828).
3. The spectral bound spec(H) >= -48, on which every interval statement
   rests, was recalled by the exploration; it is checked here in this frame
   (D2).

**Strengthened:** exact ranks instead of modular ones; exact thresholds for
(k,0) and (p,0) instead of rational endpoints below them.

**Failures and redefinitions of the exploration** (from its files and as
reported with the hand-over; items marked * cannot be verified from the
retained logs alone):

* Its first run of the end-block script returned "degree 44, irreducible"
  for the 43-dimensional block (`log_s11_T_-1_I_0_lo.txt` is retained in the
  scratch directory): impossible for a 43 x 43 determinant times rho^29 and
  caused by 64-bit integer overflow in the matrix assembly*; after the fix
  the determinant has degree 43 and factorises.
* A 64-bit overflow had produced a false result before being caught*; the
  final scripts carry explicit overflow guards. This phase uses checked
  128-bit accumulation and arbitrary precision throughout.
* Failed or imprecise pre-run statements: total N guessed about 2090 (it is
  2136); al_nu predicted -4 (it is +4; only |al_nu| was hedged); "class
  b = 0 larger than b = 1" (false for the part k: 944 against 1036); the
  degree chain (above).
* **The pre-fixed criterion for mu != 0 (reading I2) failed as a
  formulation** (as reported with the hand-over*). What the retained output
  shows: the Hermitian zero-frequency form with the term i mu A_I loses
  definiteness at mu of order one inside the window (inertia (1,943) on
  (k,0) at rho = 1/100, mu = 1). Nothing at mu != 0 is ported or claimed
  here.
* The reading "oscillatory = passes" (I3) was fixed before the exploration's
  run, but it is the reading phase666 adopted after its own run.
* A brief breach of the four-core limit during the exploration*. This phase
  caps every parallel loop at 4 workers and never nests loops.

## 5. Failures and redefinitions in this phase, before the final run

1. First run: 19 of 22. (a) My own check A6 ("the ray operator preserves
   stabiliser invariance, and only with the right coefficient") passed for
   EVERY coefficient: C and C_K preserve the invariants separately. My
   pre-run expectation was wrong. I then tried a second whole-sector
   condition (the antisymmetric part of C + C_K lies in the span of A_nu,
   A_I only for the right coefficient): also non-discriminating, because the
   antisymmetric part of C_K alone lies in that span. A6 was redefined to
   four additional test fields; both negative findings are recorded in its
   text. (b) B2 asserted the exploration's chain; the computation disagrees
   and the check now asserts what is found. (c) D2 failed through a bug of
   mine (a work list with duplicates applied one column twice); fixed.
2. D2, second defect, found on reading my own output: the product used all
   three table values for every degree, including a value for a component
   that does not exist at degree 14 and lies below -48; the bound would not
   have been proved. Now only existing components are used.
3. A6, first form, required the general operator to be non-zero on the ray
   for every field; it vanishes for one of them (p (x) 1). Requirement
   removed; the comparison itself was never wrong.
4. Chains. With weight kappa = 4 the chain for (p,0) stopped below the
   threshold; kappa = 4096 is used there. c was first rounded down to an
   integer, which stopped the (k,1) chain at 0.0524; it is now rounded down
   to multiples of 1/4096 on a finer grid, and the certificate was extended
   to 128-bit matrix entries. These are parameters of the proof, not of the
   statement; the reached end point of (k,1) changed from 0.0500 (planned)
   to 0.0527966.
5. Scope enlarged after the first timings: the cone and two-side tests at
   the exploration's full coverage (I had predicted a reduction), the
   certificate self-test D0, the exact threshold for (p,0) (predicted), and
   the check on all 229376 monomials in D1.
6. Text: one word replaced in the copied pre-run file of the exploration;
   one table key renamed.

## 6. Not claimed

Anything about helicity-carrying sectors; the connection problem (which
solutions regular at one end are regular at the other); any normalisable or
discrete level; anything at mu != 0; anything for eps = +1 with
rho >= 1/48 or on side S; the cone identity as a polynomial identity; a
threshold for (p,1) or its definiteness for all rho; thresholds for the equation-first operator; which eps
the draft intends; the metric equation; any relation to observation.

## 7. What an independent verifier should re-derive first

1. The coefficient and sign of the isotropy term C_K (from the equivariance
   law Psi(p h) = rho(h)^-1 Psi(p)) and the normalisation of nu; every later
   number depends on them. Only eight polynomial test fields support them.
2. The sign identity G = s E and the definition of the two real forms; then
   the sign of K0 at small rho by hand on the two base-base degree-one
   vectors.
3. The concavity-chain inequality, including the direction of every
   rounding (c down, 1/rho down) and the claim that P vanishes exactly on
   the complement of the end block.
4. The 43-dimensional block by another route (for instance its two index-3
   parts separately) and the divisibility by the degree-8 polynomial.
5. The decoupling of degree 14 (it contradicts the exploration's text).
6. The monotone quantity of 3.E, in particular that S C_s is antisymmetric.
7. The certificate itself: redo one 500-dimensional inertia with a different
   exact method.
