# Phase682 - off-shell definite index of a dilation block, its sign symmetry, and how close the definite set comes to criticality

Recorded port of the scratch exploration x682 (Python, floating point with
rational spot checks) into an exact C# program. Parent study: phase681
(`studies/phase681_small_constant_critical_point_fluctuation_audit_001/`),
whose integer tables are linked read-only.

This is OUR analysis of algebraic equations and linear algebra on one fixed
homogeneous background. No measured value, no unit, no comparison with
observation, no physical claim. `promotedPhysicalMassClaimCount = 0`.

## 0. Results in one page

Setting (phases 679-681): family O_r = (1 + r Omega^) E3A, signature (7,7),
fibre parameter 1/2; G(T) = c + D T + N(T)/3 + kappa T on the 216 invariants;
T in the 59-dimensional stable subspace; four dilation blocks (p,P-), (p,P+),
(k,P+), (k,P-) of sizes 45, 49, 59, 63; mass form
K0(T) = P (D + A_I/2) + kappa P + sum_m T_m Theta_m; index of a block =
inertia(K0 on the block) - inertia(K0 compressed to ker(P A_I) on the block).
Phase681 found the index mixed in all 1280 blocks at 320 certified critical
points, with smallest minority count 8.

1. **Definite-index configurations exist off-shell [exact].** At 16 stored
   rational points (T, kappa) that are NOT critical points, one block has a
   definite index, (rank,0) or (0,rank), with K0 and its kernel compression
   both non-singular. Members r = 0, 1/2, 2, 3. So the mass form itself
   carries no structural floor on the minority count of a single block.
2. **Sign symmetry [proved].** With eps = (-1)^degree,
   K0(-T_odd, T_even, -kappa) = -eps K0(T_odd, T_even, kappa) eps and
   eps (P A_I) eps = -(P A_I), as identities on every entry of the integer
   tables of the four members. The map reverses the index of every block and
   sends zeros of G at kappa to zeros of G at -kappa (section 2).
3. **No critical point with a definite block was found [float search of the
   exploration; a lower bound on what exists, not a proof of absence].**
   The smallest residual max|G_k| reached with a block still definite is
   0.0466 (value at T = 0: 5.25), re-evaluated exactly at the stored iterate;
   along 106 continuation branches of critical points (member r = 0) the
   smallest minority counts seen were 8, 8, 9, 11.
4. **One block at a time, dilation sector only.** At each of the 16 points
   the other three blocks are mixed [exact]. No point with two or more
   definite blocks is in the list; a point with all four definite was neither
   found nor sought. The base-momentum sectors were not examined.

Checks 11/11. Terminal status:
`off-shell-definite-index-exists-exact-sign-symmetry-proved-no-definite-critical-point-found-by-float-search`.
Run time 48 s, peak working set about 550 MiB, at most 4 worker threads.

## 1. The off-shell points (checks A1, A2, B1-B3)

Each point is the exact rational value of the doubles stored by the
exploration. K0 is assembled from phase681's integer tables (`MemX.K0`), its
inertia and the inertia of the compression to the integer kernel basis of
P A_I are computed by exact fraction-free elimination (`XLA.Inertia`, phase
666), and non-singularity is confirmed a second time by a non-zero determinant
modulo a prime.

Index pairs are (index+, index-). "Search block number" is the exploration's
numbering 0..3 = (p,P+), (p,P-), (k,P+), (k,P-).

| r | block | kappa (double) | inertia K0 | inertia on kernel | index | (p,P-) | (p,P+) | (k,P+) | (k,P-) | max\|G_k\| |
|---|---|---|---|---|---|---|---|---|---|---|
| 0 | p,P+ | -0.505880 | (29,20) | (1,20) | **(28,0)** | (4,22) | def | (10,20) | (24,12) | 3.60 |
| 0 | p,P+ | 0.296637 | (20,29) | (20,1) | **(0,28)** | (21,5) | def | (18,12) | (12,24) | 3.28 |
| 0 | p,P- | 0.414844 | (26,19) | (0,19) | **(26,0)** | def | (6,22) | (17,13) | (12,24) | 5.19 |
| 0 | p,P- | -1.186702 | (16,29) | (16,3) | **(0,26)** | def | (22,6) | (14,16) | (20,16) | 4.92 |
| 0 | k,P+ | -5.630427 | (34,25) | (4,25) | **(30,0)** | (17,9) | (8,20) | def | (7,29) | 23.4 |
| 0 | k,P+ | 0.850683 | (25,34) | (25,4) | **(0,30)** | (9,17) | (21,7) | def | (28,8) | 5.81 |
| 0 | k,P- | 6.299509 | (40,23) | (4,23) | **(36,0)** | (8,18) | (22,6) | (4,26) | def | 11.9 |
| 1/2 | p,P+ | -1.035122 | (29,20) | (1,20) | **(28,0)** | (5,21) | def | (10,20) | (23,13) | 5.78 |
| 1/2 | p,P+ | 1.042987 | (18,31) | (18,3) | **(0,28)** | (22,4) | def | (19,11) | (11,25) | 5.32 |
| 1/2 | p,P- | 0.377008 | (27,18) | (1,18) | **(26,0)** | def | (3,25) | (18,12) | (14,22) | 5.46 |
| 1/2 | p,P- | -0.690205 | (19,26) | (19,0) | **(0,26)** | def | (24,4) | (11,19) | (23,13) | 4.36 |
| 1/2 | k,P+ | -0.843042 | (34,25) | (4,25) | **(30,0)** | (17,9) | (9,19) | def | (7,29) | 4.71 |
| 1/2 | k,P+ | 1.078977 | (25,34) | (25,4) | **(0,30)** | (8,18) | (20,8) | def | (28,8) | 5.99 |
| 2 | p,P- | -0.475851 | (15,30) | (15,4) | **(0,26)** | def | (16,12) | (17,13) | (15,21) | 5.43 |
| 3 | p,P- | 1.558633 | (30,15) | (4,15) | **(26,0)** | def | (12,16) | (15,15) | (20,16) | 4.74 |
| 3 | p,P- | -1.859112 | (15,30) | (15,4) | **(0,26)** | def | (16,12) | (14,16) | (16,20) | 4.95 |

* All 16 definite [exact]; all 16 inertia triples equal those of the
  exploration's own rational run, which used different tables (pickles of
  phase679's exploration) and a different elimination (B2).
* The other three blocks: 48 of 48 non-singular and mixed. Points with two or
  more definite blocks: **0**. Smallest minority count of a non-target block:
  3 (r = 1/2, block (p,P+) at the point definite on (p,P-)).
* Coverage. r = 0: all four blocks; r = 1/2: three blocks (none on (k,P-));
  r = 2 and r = 3: block (p,P-) only. Missing combinations were either not
  searched or not reached by the float search; nothing is claimed for them.
  With the symmetry of section 2 every row has an exact partner of the
  opposite sign, so e.g. (0,36) on (k,P-) for r = 0 also exists [proved from
  the row and the symmetry; verified exactly in C3].
* max|G_k| (last column, exact, rounded here) shows these are far from zeros
  of G: the value at T = 0 is 5.25.
* A2: the integer assembly equals P J(T) + P A_I/2 computed by phase679's
  rational routines on all 216 x 216 entries at one off-shell point per
  member (phase681 had checked this only at critical points).

## 2. The sign symmetry (checks C1-C3)

Let eps_i = (-1)^deg(i) on the 216 invariants and s_m = eps on the stable
coordinates (32 of odd degree, 27 of even degree).

**Table identities [checked on every non-zero entry, all four members;
528142 entries].** Within each block:
(a) P joins equal degree parity: eps P eps = P;
(b) R = P (D + A_I/2) joins opposite parity: eps R eps = -R;
(c) P A_I joins opposite parity: eps (P A_I) eps = -(P A_I);
(d) every entry (i,j) of Theta_m has deg(i) + deg(j) + deg(b_m) odd:
    eps Theta_m eps = +Theta_m for odd deg(b_m), -Theta_m for even deg(b_m).

**Consequence [proved].** Write T' = (-T_odd, T_even), kappa' = -kappa. Then
K0(T', kappa') = R - kappa P - sum_odd T_m Theta_m + sum_even T_m Theta_m
= -eps (R + kappa P + sum_m T_m Theta_m) eps = -eps K0(T, kappa) eps.
eps is diagonal, so it preserves each block. From (c), eps maps
Z = ker(P A_I) onto itself. Hence inertia(K0') is the reversed pair of
inertia(K0), and Z^t K0' Z = -(eps Z)^t K0 (eps Z) has the reversed inertia of
the compression of K0 to the same subspace Z (inertia does not depend on the
basis of Z). Non-singularity is preserved. The index of every block at
(T', kappa') is the reversed pair of the index at (T, kappa).

**Critical-point equations [checked on every non-zero entry of the tables
restricted to the stable subspace].** c has odd-degree components only, D
joins opposite parity, every quadratic coefficient (k; a, b) has
deg(k) + deg(a) + deg(b) odd, and the stable subspace is closed under G.
Hence G(T', -kappa) = -s G(T, kappa): zeros at kappa go to zeros at -kappa.
(The exploration had tested this only up to an overall sign in float.)

**At the 16 points [exact].** The matrix assembled at the mirrored point
equals -eps K0 eps entry by entry on all four blocks, and the inertias and
indices are the reversed pairs in 64 of 64 block evaluations.

Consequences for the reading of earlier results [inferred]: an index
statement at kappa and its reversed statement at -kappa are the same
statement; the on-shell search at kappa >= 0 already covers kappa <= 0.

## 3. Control against phase681 (check D1)

At phase681's points r0-k1-00 and r2-k0-00 (its stored starting guess,
polished by a float Newton iteration; the polished doubles taken as exact
rationals; exact residual 1.1e-15 and 1.5e-15) this program's routine gives
the index, the inertia of K0 and the inertia of the kernel compression of all
four blocks exactly as phase681 recorded them: (13,13), (13,15), (14,16),
(17,19) and (13,13), (14,14), (15,15), (19,17). Phase681's statement is
certified at the true point; this one is exact at a nearby double point.

## 4. On-shell: nothing definite found (checks E1, F1; float search)

Everything in this section is about points produced by a FLOAT SEARCH. The
program evaluates the stored points exactly; it does not repeat or certify
the search.

**Continuation sample [exact at the stored point, not carried to a true
critical point].** 40 different points on 5 continuation branches (member
r = 0): the branches on which the exploration saw its smallest minority
counts, at the points of the smallest count of each block and at evenly
spaced positions. Exact residual max|G_k| <= 5.3e-13 at every point (these
are near-zeros, not zeros; no interval certificate was attempted). 160 of 160
block evaluations non-singular, **0 definite**, exact indices equal to the
float ones in 160 of 160. Smallest minority count over the sample: 8 on
(p,P-), 8 on (p,P+), 9 on (k,P+), 11 on (k,P-).

**Stored exploration data [float; not checked here].** 106 branches
(22 + 22 + 22 + 22 + 18, starts at kappa = 0, 1, 1, 5, 5, followed in both
directions to |kappa| = 25 or 6000 steps): smallest minority count per block
8, 8, 9, 11; definite hits 0. Continuation was run for r = 0 only.

**Definite iterates closest to criticality [exact at the stored point].** 24
stored iterates of the penalty descent, its feasible-descent stage and the
constrained least-squares runs. All 24 have the named block definite with the
stored sign; exact max|G_k| equals the stored float value to 1e-6 relative.

| r | block | index | smallest exact max\|G_k\| with the block definite | kappa | found by |
|---|---|---|---|---|---|
| 0 | p,P- | (0,26) | 0.04662 | -2.83208 | penalty descent |
| 0 | p,P- | (26,0) | 0.12794 | 1.09786 | penalty descent |
| 0 | p,P+ | (28,0) | 0.07711 | -0.43652 | penalty descent |
| 0 | p,P+ | (0,28) | 0.14887 | 1.18014 | penalty descent |
| 0 | k,P+ | (0,30) | 0.96410 | 3.90564 | constrained least squares |
| 1/2 | p,P- | (0,26) | 0.04909 | -1.06002 | penalty descent |

Reference: max|G_k| at T = 0 is 5.25 for every member. The searches stalled
at these values with the block still definite. Stored exploration data
[float]: in the logs read while porting (r = 0, block (p,P+)), the least-norm Newton
correction at the constrained end points is between about 2 and 20 in
equilibrated norm, and Newton from the best penalty iterates either does not
converge or lands on a zero with all blocks mixed. For r = 3,
block (p,P-), no definite iterate survived the residual penalty. Whether a
zero of G with a definite block exists is NOT decided.

## 5. What is what

| statement | status |
|---|---|
| sign symmetry of K0, P A_I and G; index reversal | proved (table identities on every entry + argument of section 2) |
| 16 off-shell definite points, other blocks at them | exact at the stored rational points |
| integer assembly = rational route at 4 off-shell points | exact |
| control at two points of phase681 | exact at a polished double point |
| 40 continuation points: residual bound, indices | exact at the stored point; not a true critical point |
| 24 definite iterates: residual, index | exact at the stored point |
| the points themselves; 106 branches; stalling of the descents; Newton corrections | float search, stored exploration data |
| "no structural floor on the minority count of one block" | follows from the 16 exact points |
| "no definite critical point exists" | NOT claimed; not established |
| all four blocks definite at one point | not found, not sought |
| base-momentum sectors at any of these points | not done |
| interval certificates at true critical points | not done (phase681 has them for its own 320 points) |
| members other than r = 0 on-shell | continuation not done; two descent runs for r = 1/2 and r = 3 only |

## 6. Inherited from the exploration

* All points (T, kappa): `input_points_from_exploration.json`, built once
  from the exploration's pickles by
  `exploration_scripts/make_input_from_exploration.py`.
* The exploration's rational inertias at the 16 points (compared in B2), its
  float indices and residuals (compared in E1, F1), its branch summaries.
* Its scripts and its pre-computation expectations file, copied unchanged
  into `exploration_scripts/` (pickles and logs are not copied). The scripts
  refer to scratch paths and to the verifier library of phase681's
  independent verification; they are kept as a record and are not runnable
  from the repository alone.
* The exploration's expectations against its outcome: it gave about 30 % to a
  definite block existing off-shell (it does, on all four blocks for r = 0),
  expected members with |r| > 1 to be harder (only (p,P-) was reached for
  r = 2, 3), and gave under 10 % to a definite critical point (none found).

## 7. Non-code input files read by the program

1. `input_points_from_exploration.json` (this directory).
2. `../phase681_small_constant_critical_point_fluctuation_audit_001/input_starting_guesses_r0.json` (control D1).
3. `../phase681_small_constant_critical_point_fluctuation_audit_001/input_starting_guesses_family.json` (control D1).
4. `../phase681_small_constant_critical_point_fluctuation_audit_001/output/small_constant_critical_point_fluctuation_audit.json` (control D1: phase681's recorded index and inertias).

Source files linked read-only: those of phases 665-680 that phase681 links,
and phase681's `Dil.cs`, `BaseMom.cs`, `Eig.cs`, `ModPoly.cs`.

## 8. Failures, redefinitions and departures while porting

1. **16 points, not 15.** The brief counted 15 off-shell instances; the
   exploration's `*_exact.pkl` files and `log_v1_*` logs hold 16. All 16 are
   used.
2. **Continuation points were not stored by the exploration.** Its b2
   pickles keep per-branch summaries only. The 40 sample points were
   REGENERATED by re-running the exploration's continuation loop (copied into
   the porting script with its arithmetic unchanged) on five chosen branches.
   The start file of each run is not recorded in the logs; it was identified
   by reproduction. Each re-run reproduced the stored summary exactly (steps,
   smallest minority counts, the constants where they occur); the program
   fails E1 if the input says otherwise. The sample therefore depends on the
   same machine arithmetic as the exploration.
3. **Sample choice.** The five branches are those with the smallest minority
   counts, not a random sample; the sample is biased towards the points
   nearest to definite, which is the purpose.
4. **Block order.** The exploration numbers blocks (p,P+), (p,P-), (k,P+),
   (k,P-); phase681 orders them (p,P-), (p,P+), (k,P+), (k,P-). The input
   carries names and the program maps by name. The brief's "8, 8, 9, 11 per
   block" is in the exploration's order; by name it reads the same for the
   first two.
5. **Build.** First compile failed on a duplicate local name (CS0136);
   renamed before the first run. No other compile problem; 0 warnings.
6. **First run** passed 11/11. After it, two sentences of output text were
   reworded (the phrase calling the stalled residuals "not close to a zero"
   was replaced by a statement that the searches stalled and existence is
   undecided). No computed value changed; the two run logs differ only in
   that line and the timing line.
7. **Prediction missed.** F1 was expected to give about 1.2 as the smallest
   residual on (k,P+) for r = 0; the stored constrained least-squares end
   point with the smallest max|G_k| has 0.964. All other predictions held.
8. **Scaled residual.** The exploration's |G/sc| was re-expressed as
   sqrt(sum_k |P_kk| G_k^2) on the stable coordinates (exact square, float
   square root); it agrees at 17 of 17 end points. For the penalty iterates
   the exploration stored a different scaled quantity, which is not compared.
9. **Inherited failure of the exploration.** Its constrained least-squares
   run for r = 3, block (p,P-), ended with an index error because the penalty
   stage had left no definite start; recorded as "no definite iterate
   survived", not as a result about r = 3.
10. **Cross-phase reads.** The control reads phase681's two guess files and
    its recorded output (section 7); the wiring must list them in the
    read-set.
11. **Peak memory** is the program's own figure (peak working set); the
    external timing tool was not available on the machine.
12. **Not wired.** Nothing outside this directory was written.

## 9. What an independent verifier should re-derive first

1. One row of the table of section 1 by a different route: build K0 from
   tables not taken from phase681 (e.g. the exploration's pickles or a fresh
   derivation), and obtain the index as the inertia of the Schur complement
   or from high-precision eigenvalues, not from the two eliminations used
   here. Start with r = 0, (k,P-), kappa 6.2995: it has the largest block.
2. The symmetry from the definitions rather than from the tables: why P
   preserves and D, A_I reverse degree parity, why the quadratic part is odd
   in total degree. The table check proves the identities for these four
   members only; a structural argument would cover every r.
3. That the stored rationals are the pickled doubles (A1 checks the JSON
   against itself only), and that the block names in the input match the
   exploration's block numbers.
4. The regenerated continuation points: re-run one branch independently and
   carry one of its points to a certified critical point with phase681's
   certifier, to turn "exact at the stored point" into "certified".
5. The reading of section 4: that the stalling of the descents is not an
   artefact of the equilibration, the penalty schedule or the margins used
   to keep the block definite. This is the weakest part of the record.
