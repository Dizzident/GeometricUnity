# Phase666 - fluctuation audit of the literal vacuum T0 = x0 Gamma_a e^a at the Einstein point

**Status of this document.** OUR analysis of the quadratic fluctuation
operator around the background found in phase665 (the displacement
T0 = x0 Gamma_a e^a on the total space Y at lambda = 1/5, metric of Y fixed).
It is not the author's theory and not a prediction. No number here is
compared with any measurement, nothing carries a unit, nothing is validated
as a property of any observed particle; every number is a property of the
stated algebraic or geometric setting. `promotedPhysicalMassClaimCount = 0`.
Not wired into the generator, traversal, package or integrity surfaces;
writes only inside its own directory.

**History.** Explored in Python outside the repository on 2026-12-10 (label
x667; numpy / scipy / sympy, exact integer and rational arithmetic, floats
only for cross-checks and for printing non-real roots), then ported and
re-derived exactly here in C# the same day. The exploration's pre-run file
is kept verbatim (`predictions_before_run_x667.txt`, with the criteria
K1-K5 used below); this phase's own pre-run file is
`predictions_before_run.txt`, written after reading the exploration and
before any C# code existed. The exploration's scripts are copied unchanged
into `exploration_scripts/` (scripts only; they contain scratch paths and are
not run by this phase).

Labels: **[proved]** exact identity or exhaustive finite check plus a short
argument; **[computed]** exact computation at the stated member or coupling;
**[sampled]** exact arithmetic at finitely many couplings, no general
statement; **[inferred]** follows through an argument not machine-checked
here; **[recalled]** standard fact not re-derived; **[not ported]**.

Run:

```
cd studies/phase666_literal_vacuum_fluctuation_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase666_literal_vacuum_fluctuation_audit_001/Phase666LiteralVacuumFluctuationAudit.csproj
```

About 40 seconds wall, at most 4 threads, under 2 GB. 35 of 35 checks pass.
Outputs: `output/literal_vacuum_fluctuation_audit.json` and
`..._summary.json`. Links read-only `Exact.cs`, `Hom.cs`, `Cliff.cs` of
phase665.

## 0. Verdict, stated plainly

* **The fourteen-dimensional frozen theory is NOT healthy by the criteria
  fixed before the exploration ran (K1-K5).** K4 fails on every shell of
  multiplicity greater than one: the residue form is indefinite there, at
  all six sampled couplings and both sign conventions. The six negative
  directions of the (8,6) metric act on generic states; for eps = -1 and
  c > 624 the residue sign of a state IS its parity under reflection of
  those six directions. For eps = +1, K3 also fails for every c.
* **The only sectors that pass** are (i) the O(13)-scalar shell
  (multiplicity one, so K4 is empty), in windows of c: for eps = +1
  c in (-48,0) or (224,312), for eps = -1 c > 624; and (ii) the exactly
  solved homogeneous sector for eps = -1 and rho < rho* = 0.0194436...,
  where all 60 roots are oscillatory, semisimple, with one residue sign per
  reflection class.
* **Every decisive sign flips with the Clifford convention eps.** Which eps
  the draft intends is unresolved. For eps = +1 on signature (8,6) the
  algebra is M(128,R); for eps = -1 it is of quaternionic type [recalled].
* **Disclosure.** Criterion K3 was fixed as "u > 0" for the frozen pencil.
  In the curved homogeneous sector the exploration read K3 as "oscillatory
  profile" (s~^2 < 0). That reading was adopted AFTER the fact, by the
  exploration, and is inherited here. Under it, sector (ii) passes; no
  claim is made under any other reading.
* **Scope limits.** Only the homogeneous sector is exact on the curved
  background. The metric of Y is fixed; only the displacement equation is
  linearised. Modes with non-zero base momentum are NOT analysed. The
  frozen pencil is exact only where section 2 says so.

## 1. Setting and conventions

* Y of dimension 14, signature (8,6), lambda = 1/5, L > 0, B the Levi-Civita
  spin connection (phase665). Clifford relation
  {Gamma_a,Gamma_b} = 2 eps g_ab, eps = +1 or -1.
  (T^T)_ab = [T_a,T_b]; E3A(w)_j = - sum_{a<b} {Gamma_jab, w^ab}; pairing
  <s,t> = sum_j g^jj p(s_j,t_j), p(X,Y) = minus the scalar part of XY.
* Action density <T, n_E E3A(F_B + (1/2) d_B T + (1/3) T^T) + (kappa/2) T>;
  background T0 = x0 Gamma_a e^a with
  n_E (312 x0^2 - eps 15/(2L)) + kappa x0 = 0.
* rho := L x0^2, c := -kappa/(n_E x0) = 312 - eps 15/(2 rho). So eps = +1
  means c < 312 and eps = -1 means c > 312 (for L > 0).
* Fluctuation space V = (R^14)* (x) Cl, dimension 229376.
  N t = E3A(T0^t + t^T0)/x0 (linearised printed equation, "equation-first");
  <s,N't> = <T0,E3A(s^t+t^s)>/x0; H = (2N + N')/3 (second variation of the
  cubic term, "action-first"). Operator
  L t = n_E [ E3A(d_B t) + x0 (H - c) t ]; M := n_E x0 (H - c);
  sigma(p) t = E3A(p ^ t).
* Splitting: k = Clifford degrees 1,2 mod 4, p = degrees 0,3 mod 4.
  Two real forms of the pairing are reported: the "u-type" form (the p-part
  taken imaginary, k + i p) and the form of the real algebra k + p. They
  differ only by the overall sign on the p-part.
* Frozen pencil: i sigma(p) + M, made real by multiplying odd Clifford
  degrees by i; u := g(p,p), in units x0 = n_E = 1.
* Curved sector: adapted frame of phase665 with I' = (5/4) I, integer Gram
  (1,-1,-1,-1,-8,-8,-8,8,8,8,8,24,48,5), L = 1; x0 > 0 is assumed where a
  sign of the zero-frequency form is quoted (x0 < 0 reverses it).

## 2. What the frozen pencil is

It is **exact** for the principal symbol, for M on parallel modes, and for
the flat displaced case c = 312 (L to infinity at fixed x0). On the Einstein
point it is the **leading order in 1/rho** at shells u ~ x0^2 and the
principal part at large u. It does NOT determine shell positions at finite
rho: the curvature enters through commutators of covariant derivatives.
Everything in section 3.D is a statement about this frozen pencil.

## 3. Results

**A. Algebra.** [proved by exhaustion over all (degree, degree, overlap)
triples] [k,k] in k, [k,p] in p, [p,p] in k; anticommutation with a
degree-3 monomial keeps the class, so E3A respects the splitting;
dim k = 8128, dim p = 8256. [computed, eps = +1, all 16384 monomials as real
128 x 128 signed permutation matrices] the product C of the 8 positive
generators is symmetric, C^2 = 1, trace 0, and X^T C + C X = 0 exactly on
k, X^T C - C X = 0 exactly on p: k = so(64,64). T0 is in k; N, N' preserve
the Clifford degree and sigma preserves the class (every entry checked, both
eps), so the k-valued theory is a consistent truncation. **For eps = -1 the
identification with so(64,64) is not made** (no real 128-dimensional
representation); only the degree splitting is verified there.

**B. Algebraic operators.** [computed exactly on the full 229376-dimensional
space, for signatures (8,6) with eps = +1 and -1, (6,8), (7,7)] N and N'
are scalar on the images of the two intertwiners (all 16384 monomials), and
the identity "scalar on the hook, on Lambda^(k+1), on Lambda^(k-1)" holds on
every basis vector; the hook value follows from the vanishing trace (N and
N' have no diagonal entries). No equivariance or multiplicity-one argument
is needed. Table:

    hook H_k        : N = -24 + 4(-1)^k (7-k),                      N' = -48
    Lambda^(k+1)    : N = 4k(k-1) (k even), 4k(13-k) (k odd),       N' = 48k
    Lambda^(k-1)    : N = 4(k-1)(14-k) (even), 4(13-k)(14-k) (odd), N' = 48(14-k)

H on hooks k = 1..13 = (8/3) * {-18,-7,-16,-9,-14,-11,-12,-13,-10,-15,-8,
-17,-6}; scalar mode 624. Identical for all four conventions. G N and G N'
are symmetric. M is invertible unless c is one of 35 rationals:
-48, -136/3, -128/3, -40, -112/3, -104/3, -32, -88/3, -80/3, -24, -64/3,
-56/3, -16, 0, 16, 112/3, 48, 64, 272/3, 96, 128, 400/3, 160, 176, 560/3,
208, 224, 704/3, 240, 832/3, 336, 400, 1408/3, 544, 624.
The gauge images [T0, e_J] are eigenvectors of M with H-values in
{0, 48, 272/3, 128, 160, 560/3, 208, 224, 704/3, 240}; they are in ker M
only at those tuned c (all below 312). "Never in the kernel" is true for
generic c and for all of eps = -1, not unconditionally.

**C. Symbol.** [computed exactly on ALL blocks] G sigma(p) antisymmetric;
rank 122850 for p of positive norm, negative norm and null; kernel 106526,
of which 16384 pure gradients p (x) e_J, 90142 beyond them. Both eps.

**D. Frozen pencil.**
* [computed for all c; reduction to stabiliser types, every hook pair
  checked] the determinant depends on p only through u; 30 sub-blocks carry
  a shell, each with determinant A(c) + B(c) u linear in u (simple root).
  61425 states (30290 in k, 31135 in p); 106526 non-propagating directions.
* Hook shells k = 1,3,..,11: u/x0^2 = -eps (mu_k - c)(mu_{k+1} - c)/4,
  multiplicities 90, 2925, 14300, 19305, 7722, 715. Flat limit:
  -eps * 29760 * {1, 931/930, 4192/4185, 559/558, 1397/1395, 1675/1674}.
* The 24 form-type shells agree with the exploration's closed forms (table
  `shellTable` in the output; rational in c, zeros at eigenvalues of H, pole
  only at c = 0). eps = -1 gives exactly the opposite sign of every shell.
* [computed at c = -1000, -30, 100 (eps = +1), 313, 700, 5000 (eps = -1), on
  full blocks, by a route independent of the reduction] kernel dimension at
  every shell equals its multiplicity; the dimensions add up to the exact
  rank of the odd-to-even symbol block, which bounds the degree in u, so
  there is no other root: no kernel at any non-null p off the shells, none
  at a null p, none at p = 0; the derivative form is nondegenerate on every
  kernel, so there is no Jordan chain. At c = 100 and c = 700 this was
  repeated on all 16384 blocks.
* Signs [proved from the closed forms]: eps = +1: on no interval of c are
  all u > 0 (at most 51532 of 61425 states have u > 0; for c < -48, i.e.
  rho < 1/48, all 61425 have u < 0). eps = -1: in the range c > 312, all
  u > 0 iff c > 624, i.e. rho < 5/208.
* Residues [sampled at the six couplings]: indefinite on every shell of
  multiplicity > 1; totals in `residueTotals*`. That this holds for every
  generic c rests on the exploration's argument (an invariant form on a
  non-trivial representation of a non-compact stabiliser is indefinite)
  [recalled, not proved here].
* [computed at c = 700, 5000] for eps = -1 the u-type form G is exactly the
  reflection of the six negative directions, and the residue form is
  positive on reflection-even and negative on reflection-odd states, for
  all 30 shells (30711 against 30714). In the other real form the p-part
  assignment is reversed.
* Jordan chains at tuned c, null p [computed]: c = 112/3: kernel 298, 66
  chain leaders, all 66 annihilated by the symbol (constraint type in the
  sense of K5); c = 48: kernel 79, 12 leaders, none annihilated by the
  symbol (not of constraint type).

**E. Exact curved-background sector.**
* [computed; upper bound mod p, lower bound verified exactly]
  dim V^so(1,3) = 216 = 108 + 108 (invariant / odd under both reflections);
  dim V^SO(2,3) = 8, Clifford degrees 1,4,5,6,8,9,10,13 with
  H = 624, 96, -112/3, 704/3, 832/3, -80/3, 160, 208; no kinetic term
  among them and the curvature-type term annihilates them.
* The curved operator C = sum_m sigma(theta^m) rho(Lambda(e_m)) is validated
  against d_B d_B = F_B on three invariant test elements, both eps
  [computed].
* Modes t = f(log det g) * (invariant tensor): with s~ = s + alpha/2,
  alpha = -5, the pencil is s~ B_A + B_Cs + x0 B_M with B_A antisymmetric
  and the rest symmetric, hence even in s~ [proved]. Regular, degree 60 in
  s~^2 (15 + 14 + 18 + 13) at all 43 + 43 grid values [computed]. Oscillatory
  profiles correspond to an eigenvalue of minus box above 5/4 (L = 1);
  5/(4L) by scaling [inferred].
* eps = -1 [proved]: G is definite on each class ((59,0),(49,0) and
  (0,63),(0,45)). The determinant of the zero-frequency form is an exact
  polynomial in rho on each block; on the block (class 0, k) it is divisible
  by 17431265280 rho^4 + 2190570496 rho^3 + 37467520 rho^2 - 816900 rho
  - 16875, whose only positive root is rho*, 0.0194436 < rho* < 0.0194437;
  Sturm counts in (0, 1/50] are 1, 0, 0, 0; the form is definite at
  rho = 1/100 and has inertia (1,58,0) at 1/50. So it is definite for
  0 < rho < rho*. Then all roots are purely imaginary in s~ and semisimple,
  their number is the rank of B_A (15,14,18,13), and the residue sign is
  minus the sign of the form: + on 29, - on 31. The residue signs are
  obtained from this argument; the exploration's inertia-jump computation
  is **not ported**.
* eps = +1 [sampled, 43 grid values]: at most 15 oscillatory roots and
  non-real roots occur at 10 grid values. "At most 15" is a maximum over
  a grid, not a bound.

**F. Symmetry accounting.** [computed at all 35 special values, generic c by
D] the pencil has a kernel at generic p only at 16 tuned c:
-136/3: 90, -128/3: 715, -40: 2925, -112/3: 7722, -104/3: 14300,
-32: 19305, -88/3: 19305, -80/3: 14300, -24: 7722, -64/3: 2925,
-56/3: 715, -16: 104, 0: 15, 16: 13, 208: 1, 544: 1. No excess invariance
at generic c.

**G. Equation-first against action-first.** Same symbol. N = H exactly on
Clifford degrees 0, 1, 14. For the norm-square action the operator is
G Lambda^2 with Lambda G-self-adjoint, so every shell is a dipole (checked
on all 30 shells at c = 101 and 250).

## 4. Agreement and disagreement with the exploration

**Reproduced exactly:** everything in section 3 that the exploration also
has, including all 30 closed forms, the six residue totals, the 16 tuned
values, the null-cone chain counts, 216 / 8, the eight H-values, all 86 rows
of its two rho-scans, the quartic and rho*.

**Disagreements / corrections:**

1. The exploration's printed line "algebraic (non-propagating) directions,
   total: 90158" (with a sum 213008) is an undercount. It omits one leftover
   direction per form-type state (16368). The correct number is 106526.
   No other number depends on it.
2. "Gauge images never in the kernel of M" needs the qualifier "for generic
   c" (see B).
3. Own finding: at c = 100 the equation-first shell Lambda^7(W) [degrees
   6,9] is not a dipole; the reduced block squares to zero there (c is the
   midpoint of the eigenvalues 80 and 120). The dipole statement holds for
   generic c only.
4. The identification k = so(64,64) is established for eps = +1 only.

**Failed or revised expectations of the exploration** (from its own pre-run
file): dim V^SO(2,3) was guessed between 10 and 30 (it is 8);
dim V^so(1,3) was guessed near 300 (it is 216); "a generic kernel appears
at every eigenvalue of H" holds at 16 of the 35 only; the K3 reading in the
curved sector was adopted after the run (section 0).

## 5. Failures and redefinitions in this phase, before the final run

1. First run: 32 of 34. Check D5 failed because I asserted "all u > 0 for
   eps = -1 only on c > 624" over all real c; the interval c < -48 also has
   that property but lies outside the range of eps = -1. The check now
   states both and restricts the "iff" to the range. No number changed.
2. First run: check G2 failed at my sample c = 100 for the reason in 4.3.
   Samples changed to 101 and 250; the c = 100 exception is kept as a
   recorded result.
3. After the first run took 11 seconds I ADDED two things my pre-run file
   said I would not port: the full 43-point rho scans, and the repetition
   of D on all 16384 blocks. Scope was enlarged, no criterion changed.
4. Two identifiers and one table key were renamed after a text-hygiene
   grep (accidental letter sequences). Table names made camelCase.
5. My pre-run expectation that the so(64,64) totals might not match was
   wrong; they matched at first attempt.

## 6. Not ported, not claimed

* Not ported: inertia-jump residue computations (frozen and curved), the
  comparison of exact against frozen roots in the homogeneous sector, the
  tuned-coupling table of the homogeneous sector, the so(3) dimension count,
  threshold polynomials for the equation-first reading, the equation-first
  shell table (computed here, used only for the dipole check, not compared
  line by line), signatures (6,8) and (7,7) beyond section B.
* Not claimed: anything about modes with base momentum; anything with the
  metric varied; shell positions at finite rho; a bound for all rho in the
  eps = +1 homogeneous sector; which eps the draft intends; any relation to
  observation.

## 7. What an independent verifier should re-derive first

1. The sign of the hook shells, u/x0^2 = -eps (mu_k - c)(mu_{k+1} - c)/4,
   by hand on H_1: every sign statement hangs on it.
2. The table of N on hooks and the factor (2N + N')/3.
3. The residue inertia on one small shell (Lambda^1(W), multiplicity 13) by
   a route using neither the type reduction nor my linear-in-u pencil.
4. The normalisation of the curved term C and alpha = -5; then the
   divisibility by the quartic and the definiteness at rho = 1/100.
5. The argument of E for eps = -1 (definite zero-frequency form implies
   oscillatory, semisimple, one sign), including the assumption x0 > 0.
