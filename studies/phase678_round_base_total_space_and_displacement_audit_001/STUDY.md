# Phase678 - the total space of metrics over a round base: curvature, displacement, scalar reduction

**Status of this document.** OUR analysis of one geometric setting: the
tautological metric on the bundle of metrics over a four-dimensional base of
constant curvature, for the reading of the horizontal distribution chosen in
phase652. It is not the author's theory, it is not a prediction, and no number
here is compared with any measurement. Every number is a property of the
stated geometric or algebraic setting. `promotedPhysicalMassClaimCount = 0`.
Not wired into the generator, traversal, package or integrity surfaces; writes
only inside its own directory.

**History.** All studies from phase665 on used a FLAT base, where an affine
symmetry removes the base momentum. A source audit on 2026-12-14 found that
the author's own 2013 scenario for scales uses a round sphere as base (the
lecture fragments are tabulated in section 1). The scenario was explored in
Python outside the repository on the same day (label x679: exact 2-jets with
a computer-algebra fraction field), then ported and re-derived exactly here
in C#, with a different method (section 3). The exploration's pre-run file is
kept as `predictions_before_run_x679.txt` (verbatim except ONE marked word
replacement); this study's own pre-run file is `predictions_before_run.txt`,
written before any C# of this study was compiled (after reading the
exploration, so it is not blind). The exploration's scripts are copied
unchanged into `exploration_scripts/` (scripts only; not run by this study).

Labels: **[proved]** an exact identity in the parameter ring (or a polynomial
identity) plus a short argument written here; **[exact]** computed in exact
arithmetic; **[sampled]** exact at finitely many rational points only;
**[hand estimate]**; **[inferred]**; **[not done]**. Nothing in the program is
floating point.

Run:

```
cd studies/phase678_round_base_total_space_and_displacement_audit_001 && taskset -c 0-3 dotnet build -c Release
taskset -c 0-3 dotnet run --no-build -c Release --project studies/phase678_round_base_total_space_and_displacement_audit_001/Phase678RoundBaseTotalSpaceAndDisplacementAudit.csproj
```

About 4 seconds, at most 4 threads (never nested), peak working set about
150 MiB. 31 of 31 checks pass. Outputs:
`output/round_base_total_space_and_displacement_audit.json` and
`..._summary.json` (both carry the `checks` array). The environment variable
`P678_MUTATE` = 1, 2, 3 runs a negative control (a wrong connection
coefficient in chart 1; the trace term of the fibre metric dropped; a wrong
factor in the expected displacement) and writes no output: 16, 20 and 3
checks fail respectively.

**Input files.** The program reads one file: the text mirror of the draft,
`docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt` (outside
the study folder), only to check the quoted fragments at their lines. Linked
read-only source: phase665 `Exact.cs` (rationals, inertia), phase666
`Report.cs`. No other data.

## 0. Results in one page

Setting: Y = bundle of metrics over a base X^4 of constant curvature K (round
sphere of radius r: K = 1/r^2); section = that metric;
`g_tot(x,g) = g(dx,dx) + L G_lam(Dg,Dg)`,
`G_lam(h,k) = tr(g^-1 h g^-1 k) - lam tr(g^-1 h) tr(g^-1 k)`, D the
covariant differential of the section's Levi-Civita connection.
W := 1/(4 lam - 1). Conformal slice: g = s * (section). rho^2 := s r^2 = s/K.

1. **Structure [proved].** g_tot contains the section only through its
   connection, and a rescaled section has the same connection. So the total
   spaces built from spheres of all radii are one and the same manifold with
   one and the same metric: **the radius r is not a parameter**. Only rho^2,
   the squared radius measured by the fibre point, appears, in the single
   dimensionless combination u = L/rho^2. The space is not homogeneous
   (the scalar curvature is not constant); the rotation group acts with
   cohomogeneity 4.
2. **Ricci tensor [proved: identities in s, K, L, lam, two charts].** On the
   slice Ric/g is 1/(4L(4 lam - 1)) + 3K/s on the 4 horizontal directions,
   1/(4L(4 lam - 1)) on the fibre trace direction, -5/(4L) on the 9 traceless
   directions; mixed blocks vanish; R = 12K/s + C(lam)/L with phase652's
   C = -5(18 lam - 5)/(2(4 lam - 1)); no K^2 term on the slice; K = 0 gives
   phase665. Einstein eigenvalues: G_H = (a - 3u)/L, G_tr = (a - 6u)/L,
   G_9 = (b - 6u)/L, a = 3(15 lam - 4)/(2(4 lam - 1)),
   b = 5(7 lam - 2)/(2(4 lam - 1)) (21/4 and 15/4 at lam = 1/2).
3. **Off the slice [proved: identities in the four eigenvalues; new].** At the
   fibre point diag(d_i), x_i := eta_i/d_i, the Ricci tensor is diagonal in
   the adapted frame: horizontal i: W/(4L) + 3K x_i - L K^2 sum_(j != i)
   (x_i - x_j)^2; fibre direction (i,j): -5/(4L) + L K^2 (x_i - x_j)^2; three
   traceless diagonal: -5/(4L); trace: W/(4L).
   R = C/L + 3K tr(f^-1) - L K^2 (4 tr f^-2 - (tr f^-1)^2).
4. **Displacement [proved for the chirally projected members].** E3A(F_B)_j =
   -(Ric - R g/2)_j^k Gamma_k on the computed curvature; phase672's grading
   argument is purely algebraic (checked on the whole Clifford algebra in five
   signature classes); so T_j = (n_E/kappa)(1 + s Omega^) G_block(j) Gamma_j.
   **As rho -> infinity the displacement tends to the flat-base value
   (a, a, b)/L and not to zero** (5a - 3b = 15, so the limit never vanishes
   on all legs). The three eigenvalues vanish at rho^2 = 3L/a, 6L/a, 6L/b,
   never together.
5. **Scalar reduction [proved on product functions].** Lap(Y phi) = phi
   f^ab nabla_a nabla_b Y + Y (fibre operator) phi for phi a function of
   det g; along tau = log s the operator is (1/(4Lw))(d_tau^2 + 2 d_tau),
   w = 1 - 4 lam; on the slice the base term is -ell(ell+3)/rho^2, a single
   monotone exponential in tau. For ell = 1 the exact potential is
   K tr(f^-1) >= 4/rho^2 at fixed determinant: it confines the nine shape
   directions. For ell >= 2 the ansatz does not close.
6. **Verdict.** Section 9.

**Disagreements with the exploration: none in any number or formula.**

## 1. Sources

### 1.1 The draft (machine-checked at these lines by check A1)

| line | fragment |
|---|---|
| 890 | "carries an induced metric g via" |
| 1009 | "Chimeric bundle and Tangent are given a natural isomorphism via the Levi-" |
| 1039-1040 | "get a train of transmission where a metric choice below on X leads ultimately" / "to the choice of a connection above over Y :" |
| 1048-1049 | "The importance of this is that each observation of Y via a choice of metric" / "X actually induces a metric and connection on Y identifying the Topological" |
| 1763 | "which determines a connection Aleph" |
| 1764 | "on T Y given the metric data" |
| 1765 | "already present on the horizontal and vertical tangent sub-bundles HY and VY ." |

Reading: a metric below determines a connection on the tangent bundle of the
base; the connection determines a metric on the total space from the data on
the horizontal and vertical sub-bundles; each observation induces a metric
and connection on the total space.

### 1.2 Phase652's recorded choice (quoted from its STUDY.md, lines 46-54; read 2026-12-14; not machine-checked)

"The draft supplies the Levi-Civita connection of the chosen metric (the
section) and is silent about anything else off the section. **Choice made
here:** the Levi-Civita connection of the section, acting as a linear
connection on Sym^2 T*X, is used on the whole fibre."

Everything in this study is a property of that reading.

### 1.3 The 2013 Oxford lecture

The transcript is NOT in the repository. Local extraction (not copied):
line numbers refer to that extraction; public page:
https://geometricunity.org/2013-oxford-lecture/ . **As extracted on
2026-12-14; not machine-checked by the program.** Fragments are verbatim
unless marked.

| line | fragment |
|---|---|
| 400 | "a structure group of \(U(128)\), at least in Euclidean signature" |
| 517 | (paraphrase of a displayed equation) a curvature term acted on by the contraction operator, plus a bracket of two displacement-type terms, plus the dual of a displacement-type term, equals zero; no free constant is printed |
| 647 | "if you put these equations on a sphere, they wouldn’t be satisfied if the \(T\) term had a zero expectation" |
| 648 | "it’s fundamentally the scalar curvature that would coax the VEV (vacuum expectation value) on the augmented torsion out of the vacuum to have a non-zero level" |
| 648 | "if you pumped up that sphere and it smeared out the curvature" |
| 649 | "you would have a very diffuse, very small term" |
| 649 | (paraphrase) that small term would play the role of the constant term of the gravitational field equations |
| 651 | "So in a large universe, you’d have a curvature that was spread out, and things would be very light" |
| 658 | "we seem to be off by a sign somewhere, or I could be mistaken" |
| 658 | "the propagation in 14 dimensions has to be worked out so that we would be fooled into thinking we were on a four-dimensional world" |

Our reading of the scenario: base = round sphere; the displacement is forced
to be non-zero by the curvature of the base; it becomes small as the sphere
is inflated. The study tests exactly these three statements for the geometry
of section 0.

## 2. Conventions

* Coordinates x^0..x^3 and y_ij (i <= j), g = diag(d) + y; point (x = 0,
  y = 0). Slice: d_i = s eta_i. eta = (+,+,+,+) or (+,-,-,-).
* Constant curvature K means R^r_smn = K (d^r_m g_sn - d^r_n g_sm) (checked).
  For the Lorentzian base K may have either sign ("constant-curvature
  Lorentzian base of either sign").
* Chart 1: section = eta/(1 + K x.x/4)^2,
  Gam^r_sm = -(K/2)(d^r_s x_m + d^r_m x_s - eta_sm x^r). Chart 2 (embedding
  coordinates): section = eta + K x x^T/(1 - K x.x), Gam^r_sm = K x^r eta_sm.
  The connection is odd in x, so these 1-jets are its 2-jets.
* Adapted orthogonal frame at diag(d): 4 horizontal; 6 fibre directions
  E_ij + E_ji (i < j); 3 traceless diagonal (patterns (1,-1,0,0), (1,1,-2,0),
  (1,1,1,-3) times d_i); the trace direction g itself. Gram: d_i;
  2L/(d_i d_j); 2L, 6L, 12L; -4L(4 lam - 1).
* Clifford relation G_a G_b + G_b G_a = 2 g_ab. F_ab = (1/4) R_cdab G^c G^d.
  E3A(w)_j = - sum_(a<b) {G_jab, w^ab} (phase665). Omega = G_0...G_13,
  Omega^ = Omega/c with c^2 = Omega^2 = -prod(g). O_s: G_jab replaced by
  (1 + s Omega^) G_jab in both products (phase672). Equation:
  n_E O_s(F_B + d_B T + [T,T]) + kappa T = 0.

## 3. Method (differs from the exploration)

The exploration used a fraction field in a computer-algebra system. Here all
symbolic work is done in the ring

    Q[s^+-1, d_1^+-1, .., d_4^+-1, L^+-1, K, lam, W] / (W (4 lam - 1) - 1)

kept in the normal form "no monomial contains both lam and W" (lam W =
(1 + W)/4; the monomials lam^k, W^k are a basis of Q[lam, 1/(4 lam - 1)]).
Equality is a zero test; no fraction field and no polynomial common-divisor
computation is needed, because the only denominators that occur are powers
of s, d_i, L and 4 lam - 1: the inverse metric at the point is known in closed
form (and is verified by multiplication in every run). The same generic code
is run over the rationals at 30 points; those runs do not use the normal form
and are compared with the symbolic results (check C7).

From the 2-jet of the 14 x 14 metric: Christoffel symbols and their first
derivatives, the full Riemann tensor (symmetries and first Bianchi identity
verified in the frame), Ricci, the Laplace-Beltrami operator on 2-jets.

## 4. Structure (checks B1-B4)

* **B1 [proved].** (i) g_tot contains the section only inside D. (ii) Both
  charts carry the Levi-Civita connection of a metric of curvature K
  (machine-checked). (iii) nabla(c gimel) = c nabla gimel = 0, so c gimel has
  the same Levi-Civita connection. Hence (Y, g_tot) does not know r. The
  point s * round_r is the round metric of squared radius rho^2 = s r^2.
* **B2 [exact + scaling].** Every computed invariant times L is a function of
  u = K L/s and lam (slice), of K L f^-1 and lam (off the slice). By hand: the
  fibre dilation g -> c g pulls g_tot(L) back to c g_tot(L/c).
* **B3.** R is not constant, so the space is not homogeneous for K != 0;
  SO(5) orbits have dimension 10, the orbit space dimension 4. The full
  isometry group was not determined.
* **B4 [sampled: inertia at 20 rational slice runs].** Fibre signature over
  the Euclidean base (10,0) for lam < 1/4, (9,1) for lam > 1/4 (L > 0); total
  (14,0), (13,1). Lorentzian base: (8,6), (7,7). L < 0, lam = 0: (4,10).

## 5. Ricci and Einstein tensors (checks C0-C7)

Section 0, items 2 and 3. Proof that the off-slice formulas hold at every
fibre point: the isometries of the section fixing the base point act on the
fibre by conjugation and preserve g_tot; over the Euclidean base every
symmetric f is diagonal in some orthonormal frame. Over the Lorentzian base
the diagonalisable points contain an open set and both sides are rational
functions of f. The exploration had the scalar-curvature formula at one
symbolic family and a few rational points; its family diag(1,1,1,q) and its
point diag(1,2,3,5) are reproduced (C6), as are its six printed triples of
Einstein eigenvalues (C7).

Consequence of the closed form: over the Euclidean base, for K != 0, at no
fibre point do all fourteen Einstein eigenvalues vanish (equality of the
(i,j) and traceless-diagonal eigenvalues forces the slice, where
G_H - G_tr = 3K/s).

## 6. Displacement (checks D1-D6)

* **D1 [proved as identities].** E3A(F_B)_j = -(Ric - R g/2)_j^k Gamma_k on
  the computed Riemann tensor: symbolic on the slice and in d_1..d_4, two
  charts, both base signatures; and at 30 rational points.
* **D2 [exact on the whole algebra].** For a unit Gram of signature (13,1),
  (7,7), (14,0), (8,6), (4,10), with coefficients in Z[c]/(c^2 - Omega^2):
  Omega e_I = (-1)^|I| e_I Omega for all 16384 monomials; N_s := c + s Omega
  satisfies N_s N_-s = 0, Omega N_s = s c N_s; for every index triple (364),
  every monomial input and both signs, the member built with N_s sends even
  input to odd output of charge s, odd input to even output, and annihilates
  charge-s input from both sides; e_I N_s = N_-s e_I for odd I; products of
  two charge-s elements vanish. A real diagonal Gram of a given signature is
  carried to the unit Gram by rescaling generators, so nothing depends on the
  background: phase672's argument (T_(-s) = 0, then T_0 = 0, then
  T = -(n_E/kappa) O_s(F_B), for kappa != 0) holds over any base.
  Omega^2 > 0 in (13,1) and (7,7); Omega^2 < 0 in (14,0), (8,6), (4,10),
  where Omega^ is not real and the chiral factor is complex. The lecture's
  Euclidean setting with a definite fibre is (14,0).
* **D3 [sampled: 9 rational points with Omega^2 a rational square].** O_s(F_B)
  formed from the definition; T non-zero on every leg; all products T_a T_b
  vanish. d_B T itself was not computed (annihilated by D2).
* **D4 [proved]. THE CRUX.** G_H - a/L = -3K/s, G_tr - a/L = -6K/s,
  G_9 - b/L = -6K/s. As rho -> infinity at fixed L, lam the displacement
  tends to (n_E/kappa)(1 + s Omega^)(a, a, b)/L Gamma_j. 5a - 3b = 15, so the
  limit is never zero on all legs. Addition to the exploration: at
  lam = 4/15 (> 1/4), a = 0: the five legs 4 + trace do tend to zero, the nine
  traceless legs stay at -5/L. At lam = 2/7: b = 0, a = 3.
* **D5 [exact].** Zeros at rho^2 = 3L/a, 6L/a, 6L/b (4L/7, 8L/7, 8L/5 at
  lam = 1/2); G_H - G_tr = 3/rho^2: no common zero. Only at lam = 1/5 do G_tr
  and G_9 vanish together (rho^2 = 4L/5, G_H = 15/(4L)). Table of ten values
  of lam in the output.
* **D6 [not done].** The unprojected anticommutator-type member over the
  sphere.

## 7. Scalar reduction (checks E1-E7)

* **E1 [proved on the stated function class].** For Y an arbitrary 2-jet
  c0 + c_i x_i + c_ij x_i x_j and D = det g/det(section):
  Lap(Y D^p) = D0^p [ -(4p^2 + 2p) c0 W/L + sum_a 2 c_aa/d_a ]. Symbolic in
  d_1..d_4, two charts (the test functions have different coordinate
  expressions in the two), both base signatures; 132 symbolic tests.
* **E2.** Along the scale: (1/(4Lw))(d_tau^2 + 2 d_tau); with
  phi = e^(-tau) chi: (1/(4Lw))(d_tau^2 - 1).
* **E3 [exact, ell = 0..6].** Exact 2-jets of the degree-ell harmonics
  Re(sqrt(K) X_5 + i sqrt(K) X_1)^ell = 1 - (ell/2) K x.x - C(ell,2) K x_1^2:
  base term -ell(ell+3) K/s on the slice.
* **E4.** ell = 0 closes. ell = 1: potential K tr(f^-1), shape-dependent.
  ell >= 2: does not close; the exploration's counterexample
  Lap((x_0^2 - x_1^2) D) = 2(1/d_0 - 1/d_1) D0 is reproduced, and the
  horizontal term for Y_ell is -K(ell tr f^-1 + ell(ell-1)/d_1).
* **E5 [proved].** p^4 + q^4 + r^4 + u^4 - 4pqru = (p^2 - q^2)^2 +
  (r^2 - u^2)^2 + 2(pq - ru)^2, hence tr(f^-1) >= 4 (det f)^(-1/4) for
  positive f, with equality on the slice; along fibre geodesics
  f = s exp(h): tr f^-1 = (4 - tr h + tr h^2/2)/s + O(h^3). New relative to
  the flat base: a well in the nine shape directions.
* **E6.** On the slice the base term is ell(ell+3) K e^(-tau): strictly
  monotone; no well, no finite singular point; r absorbed by a shift of tau.
  Proved for ell = 0 and for the slice-restricted equation; for the coupled
  problem with ell >= 1 **inferred**. Any level from an added condition would
  be a pure number over L.
* **E7.** **[hand estimate]** transverse spacing sqrt(2/(L rho^2)), valid for
  rho^2 << L. **[inferred]** confinement of the shape directions for
  ell >= 2.

## 8. Lorentzian base (checks F1-F2)

The same elements of the parameter ring are obtained with eta = (+,-,-,-);
K is a symbol, so both signs are covered. Total signature (7,7) for
lam > 1/4, L > 0. A single-eigenvalue zero exists at s > 0 iff K L a > 0
(resp. K L b > 0); a > 0 iff lam < 1/4 or lam > 4/15; b > 0 iff lam < 1/4 or
lam > 2/7.

## 9. Verdict

(a) The statement that a sphere forces a non-zero displacement is true for
this geometry, but the sphere is not what forces it: the displacement is
already forced over a flat base by the curvature of the fibre.
(b) The displacement does NOT vanish as the sphere is inflated: it tends to
the flat-base value. The lecture's picture would also need the fibre scale L
to go to infinity. The radius of the section is not even a parameter of the
total space.
(c) No section scale is singled out by all components.
(d) Base curvature restores no relation between base harmonic labels and
anything of mass type: the label enters only through ell(ell+3)/rho^2, which
is absorbed along the fibre. There is confinement in the shape directions
and none along the scale.
(e) All of this is for the off-section reading of the horizontal distribution
chosen in phase652, on which the draft is silent. In the lecture's (14,0)
setting the chiral factor is not real.
(f) Not done: the unprojected member over the sphere.

No statement here is about observation.

## 10. What is proved, exact, sampled, estimated, inferred

* Proved / exact identities: sections 4 (B1-B3), 5, 6 (D1, D2, D4, D5), 7
  (E1-E5), 8.
* Sampled: signatures (B4); the explicit chiral member (D3).
* Hand estimate: the transverse spacing (E7).
* Inferred: confinement for ell >= 2; absence of discrete levels in the
  coupled problem for ell >= 1.
* Not machine-checked: the lecture fragments; phase652's quoted choice.
* Not determined: the full isometry group.
* Not done: the unprojected member; Lorentzian versions of the harmonics
  with ell >= 2 and of the lower bound; any spectral analysis of the coupled
  scale-shape problem.

## 11. Upgrades relative to the exploration

Off-slice scalar curvature from sampled to an identity (proved); the whole
Ricci tensor off the slice (new); the displacement identity from 12 rational
members to symbolic identities; the grading argument from a hand
re-derivation to an exhaustive machine check; the Laplacian reduction from 30
point checks to symbolic identities with an arbitrary base 2-jet, in two
charts and both base signatures; harmonics ell = 0..6; the lower bound by an
explicit sum of squares; 5a - 3b = 15 and the exceptional parameters 4/15,
2/7.

## 12. Failures and redefinitions

Exploration (from its outcomes file): its jet code was generalised from the
slice point to diag(d_i) after its first script had run (results unaffected);
the system timing tool was absent and peak memory was taken from the
process's own counters.

This study, before the final run:

1. First run: 29 of 31. Check D4 failed because of a wrong HAND value in
   this study's own expectations (item E6 of `predictions_before_run.txt`
   and the expected value coded in the check): a(2/7) was written as 3/2; the
   machine value is 3 (consistent with 5a - 3b = 15). The expected value was
   corrected; the expectations file is left as written.
2. Redefinition: the first version formed the frame Riemann tensor only in
   chart 1 for the runs symbolic in d_1..d_4 (cost unknown); now both charts.
3. Addition: the frame-diagonal Ricci entries off the slice were printed once
   (diagnostic run, no output), the closed form of the six fibre eigenvalues
   was read off and added as check C5. Expectation E3 had guessed only the
   horizontal part (it held).
4. The number of pseudo-random partners in D2's product test was raised from
   96 to 1024.
5. The run-time guess (under two minutes) was far too high.

The other expectations E1-E12 held.

## 13. What an independent verifier should re-derive first

1. The coefficient 3 in G_H - a/L = -3K/s and 6 in the two fibre blocks
   (D4): they carry the whole verdict (b). A check by hand: the horizontal
   Ricci eigenvalue gains 3K/s, the Ricci curvature of a round four-sphere
   of squared radius rho^2; R gains 12K/s.
2. B1: that the off-section horizontal distribution really is the one the
   program uses (the definition of D), since everything depends on it.
3. The flat values a, b (phase665) and 5a - 3b = 15.
4. The closed-form inverse metric and the frame Gram (section 2).
5. The sign and index conventions of E3A (section 2) against phases 665 and
   672.
