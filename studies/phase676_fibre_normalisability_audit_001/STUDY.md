# Phase 676 - is square-integrability along the fibre a well-posed selection rule? (It is not.)

**Status of every statement in this file:** OUR analysis of the scalar
Laplace-Beltrami operator of the tautological metric on the total space
`Y = Aff(4)/O(1,3)` of Lorentzian metrics over flat four-space, and on its
two smaller analogues. Pure mathematics of the stated setting. No measured
value, no unit, no comparison with observation. Nothing here is a statement
about nature. `promotedPhysicalMassClaimCount = 0`.

## 0. Verdict (recorded wording)

The April 2021 draft gives no boundary or normalisability condition along the
fibre. The most natural one - square-integrability along the fibre with the
invariant measure - was tested.

* **(a)** It does **not** define a self-adjoint problem.
  * two-dimensional model (`n = 2`), sector `kappa = 0`, each unitary second
    exponent: **proved** (deficiency indices `(1,1)` on the side
    `xi h a < 0`, `(0,0)` on the other);
  * toy `n = 1`: **proved** for the operator on `L^2` of the whole space;
  * `n = 4`, fibre parameter `1/5` and `1/2`: **proved in the exactly
    separable sectors** (far end `xi -> -infinity` limit-circle);
  * the operator on `L^2(Y)` itself: at `1/5` a theorem **modulo one
    published proposition whose statement we read** (proof not checked) plus
    a hand argument; at `1/2` **inferred**.
* **(b)** What it admits in the reduced sectors: a **continuum** on the side
  with the limit-circle end, **nothing** on the other side. Never a discrete
  set.
* **(c)** With an added boundary condition (a phase `theta`, a `U(1)` family
  per value of the unitary exponents): at fixed second exponent discrete
  levels `E_m = (a/4)(nu_0 + 2m)^2 - C_tau`. **Free:** `nu_0 in (0,2]`, so
  every level and every ratio. **Fixed:** the step 2 of the Bessel order,
  i.e. the second difference `2a` of the levels (1 at `lam = 1/2`, 4 at
  `lam = 1/5`), which equals `8/lambda_infinity^2` of phases 674-675: not a
  new number. Integrated over the second exponent the levels smear into a
  continuum again.
* **(d)** Field types other than scalars: undefined without an added positive
  structure. Recorded; nothing computed.
* **(e)** Lattice alternative: remarks of the exploration only, not results.
* **(f)** The route "boundary or normalisability condition on the fibre" is
  **closed as a source of rigid numbers without added structure**, in the
  sense of (a)-(c). It is **not** shown that no added structure could work.
  Generic-character sectors and the full operator at `1/2` remain unproved.

A level obtained with any added boundary condition would be an eigenvalue of
the operator on the total space in units of `1/L`, never a value of the
squared base momentum (section 7).

## 1. History

* Explored outside the repository on 2026-12-14 ("x677": hand derivation,
  two Python scripts with computer algebra, literature reading).
* Re-derived and extended here the same day in exact C#. Nothing is read
  from the exploration's files by the program. Part 2 (end classification,
  deficiency indices, extensions) is new.
* `predictions_before_run_x677.txt`: the exploration's file, verbatim.
  `exploration_notes_x677.txt`: its notes with two marked replacements (one
  title removed, one word replaced). `exploration_scripts/`: its two scripts,
  unchanged; not run by the program.
* `predictions_before_run.txt`: ours, written before any C# existed, but
  after reading the exploration's outcomes: informed, not blind.

## 2. Conventions

* `gamma = g^-1 = n d n^T`, `n` upper unipotent, `t_i = log|d_i|`,
  `s_i = sign d_i`. Base momentum `k = e_n^*`, `xi = gamma(k,k) = d_n`.
* Metric `L[tr(gamma^-1 d gamma)^2 - lam (tr gamma^-1 d gamma)^2]
  + h gamma^-1(db,db)`, `L = 1`. `g` has one positive direction and `h > 0`
  (total signature (7,7) at `lam = 1/2`, as in phase675).
* `mu' = lam/(1 - n lam)`; `G = 1 + mu' 1 1^T` (inverse form on exponents);
  `rho_i = i - 1 - n/2`; `a = (1 - (n-1) lam)/(1 - n lam)`; `q = k^2/|h|`;
  `eps = sign(xi h)`.
* A *chamber* is a sign pattern of `d`. A *wall* is an end
  `t_i - t_(i+1) -> +infinity` with `s_i s_(i+1) = -1`: an interior locus of
  the fibre. The *far end* is `t_n -> +infinity`; the *cone end* is
  `t_n -> -infinity`.
* *Sector*: functions equivariant under the maximal unipotent subgroup of
  `Aff(n)` with one character `(kappa_1, .., kappa_(n-1), k)`.

## 3. Method

Exact rationals; rational functions of `lam` (own polynomial arithmetic);
the coordinate Laplace-Beltrami operator at rational points from exact first
derivatives of the metric (no computer algebra); a formal algebra of
`sin, cos, sinh, cosh` with Laurent coefficients; formal reduction of Gamma
quotients; rational interval enclosures. Run time under one second; peak
memory about 0.11 GB; at most four threads.

## 4. Part 1 - re-derivation

Labels: **[proved]**, **[exact]** (machine-checked), **[literature]**,
**[recalled]**, **[inferred]**.

### A. Orbits

* A1 **[exact]** stabiliser `P` of `k`: last row `(0,..,0,1)`. `xi` is
  invariant; `diag(2,1,1,1)` is in `P` and changes `det g`.
* A2 **[exact + Sylvester]** `P`-orbits in `xi != 0` are the level sets of
  `xi`; each is `Aff(n-1)/O(q')`, `q'` the Schur complement: `Aff(3)/O(3)`
  for `xi > 0`, `Aff(3)/O(1,2)` for `xi < 0`. With rescalings of `k`: three
  orbits (two open, and the cone).
* A3 **[recalled; literature: Milad and Taylor 2021, arXiv 2112.10839,
  abstract only, as read by the exploration]** `L^2(Y)` is a multiple of one
  irreducible representation; no spectral label from the group.

### B. Chain operator

* B1 **[exact]** frame formula of the metric, determinant, signatures
  (fibre (6,4), total (7,7)), `rho = (-2,-1,0,1)`.
* B2 **[exact; direct on the fourteen-dimensional space]**
  `box = G d d + rho.G.d - (1/2) sum eps_i kappa_i^2 e^(t_i - t_(i+1))
  - eps_n q e^(t_n)`, 12306 evaluations, seven values of `lam` per point
  (enough for an identity in `lam`, by degree). The exploration had this
  symbolically for `n = 2` only.
* B3 **[exact in lam]** Gram matrix tridiagonal `(2,2,2,a)`, off-diagonal
  `-1`, determinant `1/(1 - 4 lam)`; `c0 = (3 - 10 lam)/(2(1 - 4 lam))`
  (1 at `1/2`, `5/2` at `1/5`); kinetic signature (3,1) at `1/2`.
* B4 **[exact]** equal to phase675's symbol (its own code, other
  coordinates); unitary shift `(2,1)`.

### C. Reduced measure

* C1 **[exact, three routes]** `xi^2 |det g| dlog|xi| dlog|det g|`.
* C2 **[proved]** phase675's modes are constant on 8-dimensional
  non-compact orbits of infinite volume: never square-integrable on the
  fibre.

### D. Reduced two-variable sector

* D1 **[exact]** `(z d_z)^2 G = (nu^2 + sign(eps a) z^2) G`,
  `nu^2 = (4/a) E + 4 + (4b/a) tau_u^2`, `b = 3/(1 - 3 lam)`. At `1/2`:
  `8E + 4 - 12 tau'^2`. Three regimes: `lam < 1/4` (all real `E`);
  `1/4 < lam < 1/3` (limit-circle side `xi > 0`, `E < -a`) - **not stated
  by the exploration**; `lam > 1/3` (`E > -a`; `-1/2` at `1/2`).
* D2 **[exact]** elementary solutions at half-integer orders.
* D3 **[proved]** `int_0^inf J_mu J_nu dz/z = (2/pi) sin((mu-nu) pi/2)
  /(mu^2 - nu^2)` at half-integer orders, by an exact Lommel-type identity.
* D4 **[literature formula (Watson 1944, section 13.41; recalled), reduced
  exactly]** diagonal value `1/(2 nu)`; zero iff the orders differ by a
  non-zero even integer; agrees with D3.
* D5 **[machine-checked enclosures]** widths below `1e-3`; contain
  `pi/2, pi/6, pi/10`, `1/2`, `0`.
* D6 **[proved from the above + classical asymptotics]** continuum of
  normalisable reduced solutions; in the four-variable `kappa = 0` sector
  every real `E` at `lam = 1/2`.
* Side check (floats, not in any verdict): `side_checks/`, agreement to
  about `2e-5` at non-half-integer orders.

### E. The Einstein point

* E1 **[exact]** `Gamma = [[gamma + b b^T, b],[b^T, 1]]` embeds `Y` as an
  open orbit of `SL(5,R)/SO(2,3)` at `lam = 1/5`, `h = 2L`.
* E2 **[exact] CORRECTION:** `box_lam = box_(1/5) - c (Z^2 - 2Z)`,
  `c = (1 - 5 lam)/(1 - 4 lam)` (`3/2` at `1/2`), `Z = sum d_i d/dd_i`. The
  exploration wrote `- c Z^2`; the first-order term is present.

## 5. Part 2 - limit-circle or limit-point (new)

### (i) smallest models

* P1 **[exact]** `n = 2`: Gram `((2,-1),(-1,a))`, `a = (1-lam)/(1-2 lam)`;
  never separable for `kappa != 0`. Sector `kappa = 0`: `x = t2`,
  `u = (1-lam) t1 - lam t2`. Einstein point `1/3`. **Analogue of the
  author's value: none is clean.** The literal `1/2 = 1/n` is degenerate;
  the involutive `2/n = 1` makes the momentum exponent null. The regime
  sharing the two properties of `1/2` at `n = 4` (indefinite kinetic form,
  `a > 0`) is `lam > 1`.
* P2 **[proved]** `T = -a l - a/4 - (1-lam) tau^2`,
  `l = -d_x^2 + (eps q/a) e^x` on `L^2(R, dx)`. Cone end: limit-point. Far
  end: limit-circle iff `eps a < 0` (both solutions `z^(-1/2) cos z`,
  `z^(-1/2) sin z` at order `1/2`; `int_1^inf |f|^2 dz/z <= 1`).
* P3 **[proved, elementary]** deficiency indices `(1,1)` / `(0,0)`.
  Direct proof: `J_(1/2)` and `J_(3/2)` are square-integrable
  eigenfunctions of the maximal operator with distinct real eigenvalues and
  inner product exactly 1 (not 0).
* P4 **[proved at half-integer orders; general order via the classical
  large-argument form, recalled]** extensions: phase `theta`; levels
  `Lambda_m = -(nu_0 + 2m)^2/4`, `nu_0 = 2 theta/pi - 1/2` mod 2. An
  **arithmetic** progression of orders, **not** a geometric sequence of
  levels.
* P5 **[proved by hand]** integrated over `tau`: continuum again; a
  `tau`-dependent phase can make any `E` an eigenvalue.

### (ii) four-dimensional base

* P6 **[exact separation]** `alpha_1`, `alpha_2` are orthogonal to
  `alpha_4`; three exactly separable families of sectors. `a = 1/2` and
  `a = 2`: far end limit-circle for `xi < 0`, limit-point for `xi > 0`, at
  both parameters. Walls with `eps_i = -1`: limit-circle ends of the chamber
  problem, interior loci. Generic characters: **asymptotic statement only,
  not proved**.

### (iii) Statement A of the exploration

* P7: **not refuted.** Confirmed directly in the reduced sectors; those are
  a null set of the decomposition, so this alone proves nothing about
  `L^2(Y)`. The literature input (van den Ban 1987, Ark. Mat. 25, 175-187:
  Lemmas 1.1, 1.2, Proposition 1.4) was **read here as page images** (the
  exploration had a search summary); the proofs were not checked. The other
  steps were re-derived by hand. So: a theorem modulo that proposition.

## 6. Literature (how read)

* van den Ban 1987, Ark. Mat. 25, 175-187: pages 175-177 read here.
* Milad and Taylor 2021, arXiv 2112.10839; Kobayashi 2022, arXiv 2204.08854;
  van den Ban, lecture slides 2021: as read by the exploration.
* Nelson and Stinespring 1959, Amer. J. Math. 81; Poulsen 1972, J. Funct.
  Anal. 9; Watson 1944; Weyl's alternative; Moore's ergodicity result:
  recalled, not opened.

## 7. Part 3 - what a discrete level would be

Table `whatADiscreteLevelWouldBe` (check T1). The group is transitive on
non-zero base momenta; the fixed-`k` operators are unitarily equivalent; the
boundary phase has no scale. A level is an eigenvalue of the operator on the
total space, in units of `1/L`; it cannot depend on `k^2`. Reading it on the
base needs a rule the draft does not contain.

## 8. Failures and redefinitions

Ours: see table `failuresOfThisStudy` (seven items: two errors caught by
reading; a non-existent timing utility; a first-run full pass followed by
four negative controls; wording changed after the first run and the status
of Statement A upgraded when the 1987 statement was read; a scanned file; a
side check restarted; three redefinitions; overwritten earlier outputs).

Exploration's (its own record, table `failuresOfTheExploration`): a dropped
measure factor caught before any script ran; a failed virial argument; raw
files from two fetches; an unread scan; the scalar case not settled at
`1/2`; the question redefined to essential self-adjointness; float
quadrature good to four digits only.

## 9. Limits

1. Everything in Part 2 is for sectors with degenerate characters. They
   carry their own reduced measures.
2. Chambers are glued across walls; chamber-by-chamber indices over-count at
   walls.
3. The general-order level formula rests on a recalled asymptotic form.
4. The hand argument for Statement A is not machine-checked.
5. Checks at rational points are identities at those points; B2 is an
   identity in `lam` there, not in the point.

## 10. Files

* Code: `Program.cs`, `Sym.cs`, `Geom.cs`, `Bessel.cs`, `Statements.cs`,
  `Phase676FibreNormalisabilityAudit.csproj` (links read-only source of
  phases 665, 666, 674, 675).
* Non-code files the program READS: **none**.
* Records, not read: both expectation files, `exploration_notes_x677.txt`,
  `exploration_scripts/`, `side_checks/`, this file.
* Outputs: `output/fibre_normalisability_audit.json`,
  `output/fibre_normalisability_audit_summary.json` (both with `checks`).
* Diagnostics only: `P676_MUTATE` (1..4), negative controls; no output is
  written.

## 11. What an independent verifier should re-derive first

1. P3: the inner product of `z^(-1/2) g_(1/2)` and `z^(-1/2) g_(3/2)` in
   `L^2(dx)`; it carries the non-self-adjointness without any theory.
2. B2 at `n = 2` with `kappa != 0` from own code (sign and factor `1/2`).
3. The sign of `a` and the side of the limit-circle end (which sign of `xi`).
4. P4: the boundary form and `nu_0 = 2 theta/pi - 1/2`.
5. E2: the first-order term `+2cZ`.
6. The hand argument of P7, and the proof of the 1987 proposition.
