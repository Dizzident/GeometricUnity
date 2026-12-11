# Phase672 - the signature sector the draft adopts: fluctuations around the solutions of the displacement equation

**Status of this document.** OUR analysis of the linearised displacement
equation on one fixed homogeneous background. It is not the author's theory,
it is not a prediction, and no number here is compared with any measurement.
Every number is a property of the stated geometric or algebraic setting.
`promotedPhysicalMassClaimCount = 0`. Not wired into the generator, traversal,
package or integrity surfaces; writes only inside its own directory.

**History.** Explored in Python outside the repository on 2026-12-11 (label
x673; exact integers and rationals, ranks modulo two primes, floating point
in labelled places), then ported and re-derived exactly here in C#. The
exploration's pre-run predictions are kept verbatim
(`predictions_before_run_x673.txt`, no word replaced); this phase's own
pre-run file is `predictions_before_run.txt`, written before any C# code of
this phase existed (after reading the exploration, so it predicts the port,
not the results). The exploration's scripts are copied unchanged into
`exploration_scripts/` (scripts only; they contain scratch paths, depend on
pickled tables of earlier explorations and are not run by this phase).

**The program reads no data file.** Everything is rebuilt from the definitions
(the invariant bases included). Linked read-only C# helpers of earlier phases
(compiled in, not copied): phase665 `Exact.cs`, `Hom.cs`, `Cliff.cs`;
phase666 `Cl14.cs`, `Curved.cs`, `ExactLA.cs`, `UPoly.cs`, `Report.cs`;
phase667 `Geo.cs`, `Inv.cs`, `Fields.cs`, `ModLA.cs`, `Cert.cs`; phase671
`Core.cs`, `Inv.cs`. Used from them: the rational type, exact and modular
linear algebra, Sturm sequences, the exact kernel and inertia-certificate
routines, the dictionary reference implementation of the Clifford algebra and
of the Wang curvature (phase671), the invariant-basis constructions (216
isotropy invariants: phase671; 3904 stabiliser invariants: phase667). Own
code of this phase: the operator-table calculus (`Vop.cs`), the geometry for
a general base signature (`GeoData.cs`), all analyses.

Labels: **[proved]** an identity of coefficient tables (see section 1) or a
short argument from such identities; **[computed]** exact computation at the
stated member, covector or point; **[exact rank]** a rank over the rationals
closed by a verified kernel or by a modular lower bound meeting a structural
upper bound; **[mod p]** modular statement, labelled; **[sampled]** exact at
finitely many points; **[inferred]**; **[not ported]**. Nothing in this phase
is floating point except proposals inside the linked inertia-certificate
routine (its verdict is integer arithmetic).

Run:

```
cd studies/phase672_adopted_signature_fluctuation_audit_001 && taskset -c 0-3 dotnet build -c Release
taskset -c 0-3 dotnet run --no-build -c Release --project studies/phase672_adopted_signature_fluctuation_audit_001/Phase672AdoptedSignatureFluctuationAudit.csproj
```

About 105 seconds, at most 4 threads (never nested), peak working set about
2.2 GiB. 54 of 54 checks pass. Outputs:
`output/adopted_signature_fluctuation_audit.json` and
`..._summary.json` (both carry the `checks` array). Optional arguments (part
letters, `quick`) run a subset for diagnosis and then write no output.

## 0. Results in one page

Setting: Y^14 = bundle of Lorentzian metrics over flat R^4, tautological
metric, fibre parameter lambda = 1/2 (total signature (7,7)), L = n_E = 1,
B = Levi-Civita spin connection, conventions of phases 665 and 671.
Operators on Clifford-valued two-forms: E3A (anticommutator type), E3C
(commutator type), and the chirally projected O_s = (1 + s Omega^) E3A,
s = +-1, Omega^ = Omega/48.

1. **Mechanism [proved].** Omega^2 = 2304; Omega anticommutes with every
   generator. Grade the algebra by (1/2) ad Omega^: charge 0 = even degree,
   charge +-1 = odd with Omega^ X = +-X. O_s annihilates charge-s input, maps
   charge -s to 0 and 0 to s, and never outputs charge -s. d_B preserves
   charge. A product of two charge-s elements vanishes. Consequence, for ALL
   displacement fields T: Upsilon_s(T) = n_E O_s(F_B + d_B T + T^T) + kappa T
   = 0 with kappa != 0 gives T_-s = 0, then T_0 = 0, then
   T_s = -(n_E/kappa) O_s(F_B). The solution is unique and is fixed
   algebraically by the background curvature.
2. **Chiral members: nothing propagates [proved].** The linearised operator
   is kappa + N with N^3 = 0 as a differential operator; it is invertible for
   kappa != 0 without any boundary condition. Every determinant is a power of
   kappa: no shell, no exponent, no finite singular point.
3. **Base diffeomorphisms [computed + proved].** For a non-affine base vector
   field the induced variation of the solution is non-zero (coefficients
   -9/8, -15/8, -21/8 times the metric variation, by block) and the
   fluctuation operator maps it to kappa times itself: no invariance, no
   protected mode.
4. **Commutator member at zero displacement [proved conjugation, computed
   spectra].** kappa + E3C d_B is conjugate to kappa - E3A d_B by right
   multiplication with Omega^. It propagates (17 shells; 120 dilation
   exponents; 2136 base-momentum exponents per side) and fails the criteria
   fixed before the exploration (section 5).
5. **Plain statement.** On the literal background in the adopted signature,
   for the chirally projected members the displacement is completely
   determined by the background curvature and has no dynamics of its own; the
   commutator member propagates but fails the pre-fixed criteria; no
   four-dimensional dispersion relation, no finite singular point and no
   protected massless helicity-two-type mode appear for either; the
   linearised-Einstein structure of phase655 does not reappear. The
   exploration INFERS (not computed, there or here) that phase655's branch
   arose from the action-first multiplier structure together with varying the
   metric; with the metric of the total space fixed, as the draft's text
   describes (see "Check against the original document" in
   `docs/Phases/Implementation/IMPLEMENTATION_P665.md`), the chiral
   displacement sector is simply invertible. No statement about observation.

**Disagreements with the exploration: none in any number.** One wording item
(section 7).

## 1. Conventions and method

Frame of phase671: e_0..e_3, S_01..S_23, D_0, D_1, D_2, I with Gram
(1,-1,-1,-1,-2,-2,-2,2,2,2,2,6,3,-1). Clifford relation
G_a G_b + G_b G_a = 2 g_ab (sign +1; the other sign is used only where
stated). V = m* (x) Cl(m), dim 229376, one-form components lower.
Pairing <s,t> = sum_j g^jj (-scal(s_j t_j)); in the base-momentum sector of
the commutator member the "u-type" pairing of phase667 (degrees 0, 3 mod 4
with the opposite sign).

E3A(w)_j = -sum_{a<b} g^a g^b {G_j G_a G_b, w_ab};
E3C(w)_j = +sum_{a<b} g^a g^b [G_j G_a G_b, w_ab];
O_s: G_j G_a G_b replaced by (1 + s Omega^) G_j G_a G_b in both products.
T^T denotes [T_a, T_b]; F_(B+T) = F_B + d_B T + T^T.

**Operator tables.** Every operator on V used here is written as an element
of M_14 (x) Cl (x) Cl^op: a sum of maps (t_b = X) -> (t_j = e_L X e_R) with
rational coefficients. Cl(14) is central simple, so the maps X -> e_L X e_R
are a basis of End(Cl): the expansion is unique, and an operator is zero on
all of V exactly when its table is empty. All structural identities below are
tested as empty tables (128-bit checked integers over one denominator); this
is a test on the whole space, not on samples.

**Ranks on V.** The matrix on the monomial basis is cut into the connected
components of its bipartite pattern (blocks up to 136 x 136). Per block:
modular echelon form, rational reconstruction of a kernel basis, exact
verification of every kernel vector; kernel (upper bound on the rank) and
modular rank (lower bound) agree, or the block is eliminated fraction-free in
big integers (3573 blocks needed that). Where a structural upper bound
exists, the modular rank alone closes the count.

**Cross-validation.** The table calculus is compared with the dictionary
reference implementation of phase671 on the background (A0: geometry and
O_s(F_B)) and on six of the 216 invariants for all five operator types used
(I0), exactly, component by component.

## 2. The mechanism (checks A0-A7) [proved]

- A1: Omega^2 = 2304 = 48^2; L_Omega anticommutes with every L_a.
- A2: the three charge projectors Pi_+, Pi_0, Pi_- are complete orthogonal
  idempotents, (1/2) ad Omega^ = Pi_+ - Pi_-; dimensions on V
  57344 + 114688 + 57344.
- A3: for both s and all 14 axes a, Pi_c' sigma_s(theta^a) Pi_c = 0 unless
  c' = c + s (196 empty tables), and the two allowed blocks are non-zero.
  This is the statement about O_s on arbitrary two-forms.
- A4: rho(Lambda(e_a)) and rho(K_k) commute with left and right
  multiplication by Omega and with the projectors: d_B preserves charge.
- A5: Pi_s X = (1 + s Omega^) X_odd/2 = X_odd (1 - s Omega^)/2 and
  (1 - s Omega^)(1 + s Omega^) = 0: products of equal non-zero charge vanish.
- A6: the algebraic term A = O_s(T_s ^ . + . ^ T_s) satisfies
  A = Pi_s A Pi_-s, A^2 = 0, A sigma_s = sigma_s A = 0; sigma_s is
  anti-self-adjoint, A self-adjoint, Pi_+ adjoint = Pi_-.
- A7 (argument): the uniqueness statement of section 0, item 1. The only
  input beyond A2-A5 is that B is even-valued, which holds for the spin
  connection of any metric with Omega^2 > 0 (argued; computed only on the
  literal background).

Comparison with phase655 (its recorded verification addendum): the same
grading. There the background displacement sat in the charge opposite to the
operator's and the metric was varied; here the literal equation forces that
component to zero.

## 3. Background data (checks B1-B5) [computed]

O_s(F_B)_j = (1 + s Omega^) c_j Gamma_j, c = -21/4 on the four horizontal
legs and the trace leg, -15/4 on the nine traceless fibre legs (Clifford
degrees 1 and 13, pure charge s). d_B T_s != 0: 21 components, horizontal x
traceless fibre, charge s. T^T = 0 and every product T_a T_b = 0.
F_(B+T) = F_B + d_B T exactly at kappa = 3/7, -5, 100 with the full Wang
curvature (a shift by a piece all of whose products vanish). <T,T> = 0.
First-order action functional used:
S(T) = <T,O_s(F_B)> + (1/2)<T,O_s(d_B T)> + (1/3)<T,O_s(T^T)> + (kappa/2)<T,T>;
every term vanishes on the solution, the density is 0.
Stabiliser of T_s in so(7,7): dimension 46; exactly the generators that
preserve the splitting 5 + 9, with metric signatures (1,4) and (6,3):
so(1,4) + so(6,3). Same structure at lambda = 5/16 and 5/4 with
c = (-33/8, -15/8) and (-177/32, -135/32). At lambda = 1/5 (signature (8,6))
Omega^2 = -11520 < 0: no real projector.

## 4. Fluctuations of the chiral member

**Full space (C1-C5), s = +1.**
- Algebraic part kappa + A: A is an isomorphism V_- -> V_+, rank 57344
  [exact rank: modular lower bound = dimension] (both signs s); 57344 Jordan
  blocks of size 2.
- Eight non-null covectors (both signs of the norm; horizontal, trace,
  traceless fibre, two mixed, the ray-gauge covector): rank sigma = 106496 =
  53248 + 53248, rank sigma^2 = 53248, kernel beyond gauge 106496
  [exact rank: gauge kernel as a table identity + modular lower bound +
  adjointness; cross-checked by verified kernels at one covector];
  rank(sigma + A) = 106496 [exact rank: verified kernels]; Jordan type of the
  frozen nilpotent (sizes 3, 2, 1) = (53248, 0, 69632) for every one.
- Four null covectors [exact rank: verified kernels]: rank sigma = 86016,
  rank sigma^2 = 16384; Jordan types (16384, 53248, 73728) for null covectors
  inside the 5 or inside the 9 and (16384, 63488, 53248) for the two mixed
  ones. The mixed null covectors are written in the integer frame
  (e0 + S01 + S02, e1 + S12 + S13) and are not the exploration's; the types
  agree with its two mixed ones.
- Frozen pencil: sigma^3 = 0 as a table for all twelve covectors and
  A sigma = sigma A = A^2 = 0, so det(kappa + i sigma(p) + A) = kappa^229376:
  no shell [proved].
- C5 (argument): N raises the level (charge -s, 0, s = levels 0, 1, 2) by
  one through d_B and by two through the background; three levels only;
  N^3 = 0; (kappa + N)^-1 = (1 - N/kappa + N^2/kappa^2)/kappa is a
  differential operator.

**Isotropy-invariant sector, 216 dims (I1).** Charges 54 + 108 + 54;
N^3 = 0 exactly at three rational points (1/kappa, sig) [sampled; an identity
by C5]; exact ranks D 107, kappa A 54, A_I 92, generic N 108, N^2 54.

**Base-momentum sector, 3904 dims per side (S0-S3), both sides of the ray.**
V^stab = 976 + 1952 + 976 by charge [exact: modular lower bounds adding up to
the whole]. Leading matrix A_nu: rank 1760 [exact rank, upgraded: the kernel
on V_- contains nu (x) X for the 96 charge -1 stabiliser invariants X of the
algebra, a table identity; the modular rank meets this bound]. A_nu^2 rank
880, A_nu^3 = 0 [mod p]. Generic N: rank 1952, N^2 rank 976 [exact rank:
modular lower bound = structural upper bound], N^3 = 0 [mod p at three
points; an identity by C5]. det = kappa^3904: zero exponents, no finite
singular point, constraint chain t_- = 0 -> t_0 = 0 -> t_+ = 0. At
(s, sig, omega) = (0, 0, 0) the ranks are 1951 and 975 (as in the
exploration). The modular products are 64-bit products of residues below 2^31
with Barrett reduction: the exploration's overflow cannot occur.

## 5. Base diffeomorphisms (D1-D3)

Z = lift of eps^mu e^(ik.x) d_mu (frame variables p = kA, e = A^-1 eps),
exact polynomial algebra over the Gaussian rationals. h = Lie_Z g_tot is
purely horizontal x fibre (36 traceless + 4 trace components), quadratic in
the momentum, traceless; h[mu, a] = g_a (i p_mu) Z^a, and Z^a on the fibre
legs are the components of i Sym_eta(e (x) p): h != 0 for every non-affine
field of this family [computed + two-line argument]. Lie_Z Pi =
Pi h^sharp (1 - Pi). With E_AB = c_A g_AB: dE = Lie_Z E - (1/2) E g^-1 h =
r h with r = -9/8 (horizontal form leg, fibre Clifford leg), -15/8 (fibre,
horizontal), -21/8 (horizontal-trace, both orders) [computed, polynomial
identities]. delta T = -(1/kappa)(1 + s Omega^) dE_AB theta^A Gamma^B has
charge s, so N delta T = 0 and L(delta T) = kappa delta T != 0 [proved from
A3, A6]. Reading of the variation (symmetric frame gauge) as fixed by the
exploration before its run. **Not tested** (neither there nor here): whether
delta T is a gauge image.

## 6. The commutator member at zero displacement

- E1 [proved]: with U t = t Omega^, sigma_C(theta^a) U = -U sigma_A(theta^a)
  for all 14 axes (the exploration: five covectors); U commutes with
  rho(Lambda), rho(K), hence with d_B. sigma_C is antisymmetric only for the
  pairing twisted by the grade involution.
- E2 [exact rank]: rank 122850 at two non-null axes of opposite norm, one
  mixed and two null covectors.
- E3 [computed, exact]: orthonormal frame; on every block of sigma^2 the
  verified kernels of sigma^2 - k (k integer) add up to the block:
  semisimple, integer eigenvalues only. Eigenvalues mu u,
  mu = 4 x {1, 4, 9, 12, 16, 22, 25, 30, 36, 40, 42, 49, 64, 81, 100, 121,
  144}, pair multiplicities (45135, 286, 715, 26, 1287, 156, 1716, 572, 3146,
  2574, 3432, 1287, 715, 286, 78, 13, 1), sum 61425; kernel 106526 = ker
  sigma. 17 shells u = -kappa^2/mu. The same on an axis of norm +1, on an
  axis of norm -1 and at a mixed covector with u = 3: a function of u only
  (covariance under O(7,7) [argument]). Candidate eigenvalues come from the
  characteristic polynomial modulo a prime (a proposal); the verdict is the
  exact kernel count.
- E4 [computed]: with the Clifford sign -1 the eigenvalues are -mu u: the
  sign of u on the shells flips with the convention.
- E5 [computed, exact inertia]: on the axis of norm -1 both signs of the
  pairing occur on every shell except mu = 576 (one pair), e.g.
  (22539, 22596) pairs on mu = 4.
- I2, I3, dilation sector (216) [computed, exact]: twisted form; shift
  sig~ = sig - 1/2; determinant by exact determinants at integer nodes and
  interpolation per block, even in sig~; Sturm counts of q(z), z = sig~^2:
  120 exponents; (negative, positive, non-real) = (60, 0, 0) at kappa = 100,
  (52, 6, 2) at 5, (47, 11, 2) at 1; index of K0 on the dynamical part
  (64,56), (62,58), (63,57).
- S4-S6, base-momentum sector, both sides, both Clifford signs [computed]:
  shifts al_nu = 4, al_I = -2; N = 498 + 580 + 566 + 492 = 2136
  [exact rank: verified integer kernels]; compressions of B, C_s and (new
  here) A_I to ker A_nu vanish exactly and kappa G is non-singular there:
  index one, leading coefficient independent of omega and sig~, no finite
  singular point; G and K0 = C_s + kappa G at kappa = 1, 5, 100 indefinite in
  every sector, with exact inertia certificates, all 128 numbers equal to the
  exploration's logs (e.g. side T, sign +1, sector (k,0): G (488,456)).

Criteria of the exploration (fixed before its run, adopted from the earlier
phases): the sign of u on the shells is convention dependent and negative for
the sign +1; both signs of the form occur on the shells; the reduced forms
are indefinite; no finite singular point. The member fails them.

## 7. Exact now / disagreements

Upgraded from "modulo two primes" to exact: all full-space ranks (sigma,
sigma^2, sigma + A, A; symbol rank 122850); the charge dimensions of V^stab;
the leading-matrix rank 1760; generic rank N = 1952 and N^2 = 976 on V^stab.
Upgraded from "five covectors" to all covectors: the conjugation identity.
Upgraded from "computed on V" to table identities valid as operator
identities: everything in section 2. Still modular (labelled): N^3 = 0 and
A_nu^3 = 0 on V^stab as numerical confirmations of identities proved
otherwise; the ranks of sigma_s(tr), sigma_s(theta^3), C + C_K on V^stab
(1760, 1760, 1951); regularity of the commutator pencils at two points.

Disagreements with the exploration:
- numbers: none.
- wording: its summary says the index of K0 in the dilation sector at
  kappa = 100 is mixed "in every non-trivial block". Exactly (and in its own
  log) two of the eight blocks with exponents are definite, (2,0) and (0,4);
  six are mixed; totals (64,56) agree.

## 8. Not done

- Fluctuations around the anticommutator-type (E3A) solutions: the
  exploration found the linearised equation there not symmetric for its
  pairing, so its criteria do not apply; an action-first substitute was
  started and abandoned without a result. Not ported.
- Helicity-carrying unitary sectors; the connection problem along the fibre
  ray; action-first branches with a non-zero opposite-charge component on the
  literal background.
- Whether the diffeomorphism-induced variation is a gauge image.
- Every floating-point statement of the exploration (types of the
  base-momentum exponents): not ported as a result.
- Chiral member on V^stab with the Clifford sign -1 (not run by the
  exploration either); s = -1 beyond the tables, the background data and the
  rank of A.

## 9. Failures and redefinitions

Of the exploration (from its record; eight items and one process incident):
1. so(7,7) generators built with g_b/g_a instead of g_a/g_b (stabiliser 31);
   fixed to 46. A vacuous "all commutators zero" test fixed.
2. Three runs meant for other fibre parameters silently ran lambda = 1/2;
   rerun with explicit arguments.
3. A block extraction wrote out-of-block entries into the last block (ranks
   106505, rank A above the dimension); replaced by a checked extraction.
4. A spectrum on rectangular bipartite blocks was meaningless; redone on
   square blocks.
5. Irreducible quadratic factors were assumed; rational eigenvalues +-24
   broke it; switched to the characteristic polynomial of sigma^2. The
   inertia column on the positive-norm axis is not a shell sign.
6. First run of the chiral base-momentum script: a 64-bit overflow (a factor
   reduced modulo p before a product) gave N^3 != 0 and prime-dependent
   ranks. A FALSE result; the output is kept by the exploration
   (`failed_s8_run1_overflow.txt`, not copied: outputs are not copied); fixed.
7. "G A_T symmetric" failed for E3A at its root; redefined after seeing it
   (action-first Hessian), then not completed.
8. A sign-pattern line of an older script is false at lambda = 1/2 and was
   ignored.
9. A process-kill command killed its own shell once.

Of this port, before the final run:
1. The first version of the rational combination of operator tables had a
   wrong common-denominator formula; found on reading before the first
   build, fixed before any run.
2. The first full run aborted before computing anything: the lookup of the
   study directory assumed a fixed number of path levels; replaced by a walk
   up to the project file. No result affected.
3. Prediction Q4 failed: the verified-kernel route needed the big-integer
   fallback on 3573 blocks.
4. Redefinition of scope: the pre-run file fixed "side S, Clifford sign +1
   only" for the base-momentum sector; after the timings both sides and, for
   the commutator member, both signs were added (own geometry class for a
   general base signature).
5. Redefinition of an argument: the upper bound for the leading-matrix rank
   first referred to the full-space rank at the covector nu; it now uses only
   the gauge identity in the sector's own frame (needed for side T).
6. The null mixed covectors and one mixed non-null covector are not the
   exploration's (integer frame instead of an orthonormal one).
No check ever failed in a completed run.

## 10. What an independent verifier should re-derive first

1. A3 by hand for one axis: with X of charge c, (1 + s Omega^) G_j G_a G_b X
   + X (1 + s Omega^) G_j G_a G_b has charge c + s or vanishes. Everything in
   sections 0.1 and 0.2 follows from this, A4 and A5.
2. That d_B T_s != 0 while O_s(d_B T_s) = 0 (B2), with the Wang curvature of
   B + T_s written out independently.
3. The uniqueness-of-expansion claim behind the tables (Cl(14) central
   simple) and one table identity checked on explicit vectors.
4. The shell list of E3 at one covector by any other method.
