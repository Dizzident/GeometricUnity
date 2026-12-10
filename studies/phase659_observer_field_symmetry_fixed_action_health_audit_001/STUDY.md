# Phase659 — observer field: is the minimal action forced, and is the resulting first-order theory healthy?

**Status of this document.** This is OUR construction: phase658's unit
time-like "observer" vector `u`, added by us to the soldered branch of the
April 2021 draft, with the action of the abstract-bundle completion
(phase640/644). The draft contains no such field. It is not the author's
theory, it is not a prediction, and no number here is compared with any
measurement. Every number is a dimensionless property of the stated
construction under the choices listed in section 8, at quadratic order about
flat space, classically. `promotedPhysicalMassClaimCount = 0`. Not wired into
the generator, traversal, package or integrity surfaces.

Labels: **[proved]** short argument given; **[computed]** exact rational
computation by the program; **[recalled]**; **[inferred]**; **[unresolved]**.

Run: `dotnet run --no-build -c Release --project studies/phase659_observer_field_symmetry_fixed_action_health_audit_001/Phase659ObserverFieldSymmetryFixedActionHealthAudit.csproj`
(about ten seconds; 36/36 checks). Linked read-only: phase654 pencil/residue
analyser and controls, phase637 first-order gravity model, phase633/636 exact
arithmetic.

## 0. Blunt summary

1. **Q1: "K1 only" is a choice, not a principle.** With a frame present every
   extra contraction is a legitimate local-Lorentz scalar. The only rule that
   keeps K1 alone also deletes the first-order gravity term.
2. **Q2: the full dressed positive form is unhealthy.** With an independent
   connection, any non-zero coefficient of the rotation block (either sign)
   gives a shell at imaginary frequency. Healthy region: the variety
   `a_rot = 0`, `a_boost >= 0`, `eps > 0` — a semi-definite form, not the
   positive one. In the torsion-free variant the healthy slice is the opposite
   one, `a_boost = 0`. Both blocks positive: 0 healthy grid points in either
   variant.
3. **Relations.** With an independent connection the long-wavelength speeds
   are `s2 = 1 + eps`, `s1 = 1 + eps/2`, `s0 = 1`: phase658's first relation
   `2 s1 - s2 - 1 = 0` survives, the second does not and is replaced by
   `s0 = 1`. The phase658 speeds themselves are reproduced only when torsion
   is constrained to zero.
4. Nothing specific to the draft enters. Local boost invariance is broken
   spontaneously by the background `u`.

## 1. Set-up

Signature (+,-,-,-) on coordinate and internal indices. Fields about
`e = 1, omega = 0, u = (1,0,0,0)`: frame fluctuation `f^I_mu` (16), Lorentz
connection `omega_mu^{IJ}` (24), observer fluctuation `v^i` (3; `v^0 = 0` by
the internal unit constraint). Lagrangian

    L = sE E e e^mu_I e^nu_J R_mu nu^{IJ}(omega)
        - (1/4) sum_AB m_AB F^A_mu nu F^B mu nu      (m = a_rot on 12,13,23; a_boost on 01,02,03; cross term 0)
        + eps E eta^{mu nu} sum_i D_mu u^i D_nu u^i  (= -eps E g^{mu nu} eta_IJ D u^I D u^J; c1 = eps of phase658)

with `D_mu u^I = d_mu u^I + omega_mu^I_J u^J`. The sign `sE` is not assumed:
it is calibrated by the control "first-order gravity alone has a positive
massless helicity-2 pair" and comes out `sE = -1` in these conventions
[computed]. Dressed positive form: `a_rot > 0, a_boost > 0`; at
`u = (1,0,0,0)` the covariant form of phase658 equals
`2 diag(a_boost x3, a_rot x3)` and it is (6,0) at every sampled `u`
[computed]. Invariant (indefinite) form: `a_boost = -a_rot`.

* **Variant A (main line):** `omega` independent, 43 fields.
* **Variant B (comparison):** torsion set to zero by a multiplier, 67 fields.

Method. Momentum along z. The form is real symmetric after multiplying the
connection (and the multiplier) by `i`. Rotation about z, the reflection
`y -> -y` and time reversal combined with `u -> -u` are exact symmetries
[computed], so the form splits into sectors (reflection sign, helicity):
(+,0) 10, (-,0) 5, (+,1) 11, (+,2) 3 for variant A; helicity >= 1 sectors
occur twice. Because the background `u` breaks Lorentz invariance the shells
are not functions of `xi^2`; the analysis variable is `W = w^2` at fixed `k`.
The pencil is made polynomial in `W` by rescaling the time-reversal-odd
fields by `w`; the spurious `W = 0` kernel this introduces is discarded and
the true `w = 0` kernel is tested directly. The linked phase654 analyser then
gives the gauge kernel, the shells, the residue inertia and Jordan data.
Only `a k^2 / E` enters, so `k = 1` with a grid in `a` covers all momenta;
`k = 0` is run separately.

Structure checks [computed]: symmetric; the 6 local-Lorentz and 4
diffeomorphism vectors are annihilated at random rational points; generic
rank 43 - 10 (A) and 67 - 10 (B).

Health criteria (fixed in `predictions_before_run.txt`, unchanged): H1 gauge
kernel exactly 10; H2 no `W < 0` and no non-real root, at `k = 1` for every
grid `a` and at `k = 0`; H3 every `W > 0` shell has positive residue (sign
anchored by the controls); H4 no Jordan chain and no static physical kernel.
Speeds above 1 are recorded, not counted as unhealthy.

## 2. Q1 — is the minimal action forced?

### 2.1 Invariant counts [computed, exact ranks]

| object | so(3)-invariant (parity even) | so(1,3)-invariant (parity even) |
|---|---|---|
| symmetric forms on so(1,3) (gauge-kinetic) | 3 (2): rotation block, boost block; cross odd | 2 (1) |
| metrics on the 3-dim coset (sigma model) | 1 | - |
| linear functionals of a general curvature on Lambda^2 x Lambda^2 | 4 (2) | 2 (1) |
| quadratic forms on `D_a u^i` (12 components) | 5 (4) | - |
| quadratic forms on torsion (24 components) | 16 (10) | 5 (3) |
| bilinear torsion x `D u` | 12 (6) | - |
| linear in `D u` / linear in torsion | 1 (1) / 2 (1) | - |

So the abstract-bundle action restricted to so(1,3) and SO(1,3)/SO(3) has:
gauge-kinetic 2 parity-even coefficients (+1 parity odd), sigma model 1,
first-order gravity 1 (+1 parity-odd dual partner). Once `u` is available
there is a second parity-even curvature-linear scalar (the `u`-`u` component
of the contracted curvature), so even the gravity sector is not unique.

### 2.2 Invariance tests [computed, 6 random rational samples]

Scalars built from a generic frame `e`, unit `u`, `X = D u` with `u.X = 0`,
and a generic curvature `F`: `K1 = g^{mu nu} eta(X_mu, X_nu)`,
`K2 = (e^mu_I X_mu^I)^2`, `K3 = e^mu_I e^nu_J X_mu^J X_nu^I`,
`K4 = eta(u.X, u.X)`, the first-order gravity scalar `e e F`, and the dressed
gauge-kinetic scalar.

| transformation | K1 | K2 | K3 | K4 | e e F | dressed F F |
|---|---|---|---|---|---|---|
| frame and (u, X, F) rotated together | inv | inv | inv | inv | inv | inv |
| (u, X, F) rotated, frame fixed | inv | changed | changed | changed | **changed** | inv |
| frame rotated, (u, X, F) fixed | inv | changed | changed | changed | **changed** | inv |

Phase658's contractions are reproduced with the frame converting the form
index: `P.P = 8 K1`, `P_abc P^bac = 4 (K3 + K4)`, `(P^a_ac)^2 = 4 (K2 + K4)`.

### 2.3 Answer

* The principle as posed ("soldering introduces no new invariants") does
  **not** exclude the extra contractions: on the soldered branch the frame is
  a field, and `(e^mu_I D_mu u^I)^2` etc. are invariant under the actual
  gauge symmetry (simultaneous local Lorentz) **[computed]**.
* The rule that does single out K1 is: *the frame may enter the matter terms
  only through the metric* (the sigma-model pull-back form
  `G_coset(d phi, d phi)` contracted with `g`). That rule is equivalent to
  invariance under internal rotations independent of the frame, and under it
  the first-order gravity term is **not** invariant either (table, bold).
  So the minimal action is a mixed prescription: frame-as-converter allowed
  in the gravity term, forbidden in the matter terms. This is the phase642
  dichotomy again **[proved from the table]**.
* Status: **a choice** (it can be named "minimal coupling", but nothing
  derived forces it). Cost, counting parity-even so(3)-invariant terms of at
  most two derivatives that the frame makes available: 4 (`Du Du`) + 10
  (torsion squared) + 6 (torsion x `Du`) + 2 (curvature linear) = 22, before
  identities (one known: the `u`-`u` curvature term equals `K2 - K3` plus
  torsion terms and a total derivative); the main line keeps 2 of them.
  There is in addition a one-derivative scalar `e^mu_I D_mu u^I`, which with
  an independent connection is not a total derivative and would be a term
  linear in the fluctuations; it is set to zero **[inferred]**.

## 3. Controls [computed]

| control | result |
|---|---|
| linked phase637 first-order gravity, native Lorentz-invariant run | one shell, null cone, residue (2,0) |
| this study's frame + connection pencil, native run | gauge kernel 10, null cone, helicity 2 only, (2,0) (fixes `sE = -1`) |
| same pencil in the variable `W` at `k = 1` | one shell `W = 1` in (+,2), positive, 2 modes |
| three abelianised gauge fields, coefficient +1 / -1 | residue (6,0) / (0,6); boost block with +1: (6,0) |
| invariant form `a_boost = -a_rot`, `eps = 0`, native run | **flagged**: spin-2 shell at `xi^2 = -2E/a_rot` with residue (2,3) and a spin-0 shell at `+4E/a_rot`; opposite overall sign: spin-0 at negative `xi^2`, spin-2 with residue (0,5) |
| variant B at `a = 0`, `eps = 1/4, 1/2, 3/4` | phase658 speeds exactly (4/3, 7/6, 28/27; 2, 3/2, 6/5; 4, 5/2, 20/11), healthy; `eps = -1/2, 3/2` unhealthy |
| `eps = 0` with `v` kept | kernel 10 + 3, shells equal the 40-field gauge-plus-gravity pencil |

## 4. Q2 — variant A (independent connection)

### 4.1 Rest-frame spectrum [computed, 10 parameter sets, random E, both signs of a_rot]

The only massive shells are

* a spin-2 multiplet (helicities 2, 1 and a reflection-odd helicity 0, hence
  parity odd) at `W = -2 E / a_rot`;
* a reflection-odd spin-0 at `W = +4 E / a_rot`;

independent of `a_boost` and `eps`; none when `a_rot = 0`. The spin/parity
labels are read off the sector content **[inferred]**. The boost block has
no rest-frame shell: the frame equations freeze it.

**Consequence [proved from the two values].** The ratio is `-2`, so for
either sign of `a_rot` one of the two shells is at imaginary frequency. The
dressed form makes the *kinetic* sign of both blocks positive; what fails is
the indefinite algebraic (connection-squared) part of the first-order gravity
term, which the dressing does not touch. The only parameter-free number of
the massive sector is this ratio, and its sign is the pathology.

### 4.2 Health scan [computed]

Grid `a in {0, 1/1024, 1/16, 1, 16}` for each block,
`eps in {0, 1/4, 1/2, 3/4, 3/2, 5/2, 4}`, plus signed combinations.

| family | healthy / total |
|---|---|
| dressed positive form, both blocks > 0 | **0 / 112** |
| rotation block only (`a_boost = 0`, `a_rot > 0`) | 0 / 28 |
| invariant form (`a_boost = -a_rot`) | 0 / 28 |
| other sign combinations with `a_rot != 0` | 0 / 35 |
| `a_rot = 0`, `a_boost > 0` | **28 / 28** |

Failure types over the grid: imaginary frequency 196, wrong-sign residue 52,
non-real roots 22, Jordan chains 3, static kernel 2. `a_rot = +-1/1024` is
unhealthy: the limit `a_rot -> 0` is discontinuous (the bad shell goes to
infinite imaginary frequency).

### 4.3 The healthy slice `a_rot = 0` [computed]

Content: 5 propagating modes (helicity 2 x2, helicity 1 x2, helicity 0 x1)
for `eps > 0`, 2 for `eps = 0`; no massive shell; all residues positive.
Exact dispersion (read off the first run, then verified at 66 grid points of
both signs and at 8 random rational `(E, a_boost, eps, k)`):

    W2 = k^2 [ 1 + eps E / (E + a_boost k^2 / 2) ]
    W1 = k^2 [ 1 + eps E / (2 (E + a_boost k^2 / 4)) ]
    W0 = k^2

* `a_boost > 0`, `eps > 0`: healthy at 25/25 further grid points.
* `a_boost < 0`: healthy only at small `|a_boost| k^2`; 0/10 once
  `|a_boost| k^2 >= 8E` (poles at `-2E`, `-4E`). Since only `a_boost k^2/E`
  enters, every negative `a_boost` is unhealthy at large momentum
  **[inferred from the scaling]**. Healthy slice: `a_boost >= 0`.
* `eps < 0`: wrong-sign residues. No upper bound on `eps` (unlike phase658).
* All speeds are `>= 1`; spin-0 is exactly on the null cone of `g`.

The slice is a semi-definite form (the rotation block has no kinetic term).
It is not what "dressed positive form" means, and nothing in the principle
selects it: it is one more hand-made choice.

## 5. Q2 — variant B (torsion constrained to zero)

Grid `a in {0, 1/16, 1, 16, -1}` per block, `eps in {0, 1/4, 1/2, 3/4}`
[computed]: healthy 15/96, **all** with `a_boost = 0`; both blocks positive
0/36; slice `a_boost = 0, a_rot > 0`: 12/12, with
`W2 = k^2 / (1 - eps / (1 + a_rot k^2 / (2E)))` exactly. Here the boost block
is the one that fails (it contains second time derivatives of the metric).
The two formulations select opposite blocks; in neither is the positive form
with both blocks healthy.

## 6. Survival of the phase658 relations

* **Variant A, `a = 0` [computed, 20 values of eps, exact shells, rational
  functions fitted through all samples]:**
  `s2 = 1 + eps`, `s1 = 1 + eps/2`, `s0 = 1`. These are **not** the phase658
  speeds: with an independent connection the observer field sources torsion,
  and eliminating the connection changes the effective coefficients. Healthy
  for every sampled `eps > 0`.
  - `2 s1 - s2 - 1 = 0`: **holds** (20/20).
  - `s0 (3 s2 - 1) - s2 (s2 + 1) = 0`: **fails** (0/20); replaced by `s0 = 1`.
* **Leading order is independent of `a_rot`, `a_boost`** [proved by power
  counting; computed]. First correction, from the kernel vector of each shell
  and confirmed by an exact inertia bracket at `a = 1/2000` (72 cases):

      W2 = (1+eps) k^2 - (eps/2) [(1+eps) a_rot + a_boost] k^4 / E
      W1 = (1+eps/2) k^2 - (eps/8) [(1+eps) a_rot + a_boost] k^4 / E
      W0 = k^2 + 0

  (12 values of eps). Ratio of the `k^4` coefficients spin-1 : spin-2 = 1/4.
  With `a_rot != 0` this expansion is formal, the theory being unhealthy.
* On the healthy slice the first relation holds only at leading order in
  `k`; `s0 = 1` is exact at all `k`; the two dispersion scales are in the
  fixed ratio 2 (`2E/a_boost` and `4E/a_boost`).
* **Variant B:** both phase658 relations at leading order (control above); at
  finite `a_rot k^2` on its healthy slice the first relation fails at every
  grid point.

Parameter-free outputs of the healthy slice of variant A (properties of this
construction, not of nature): `(s1 - 1)/(s2 - 1) = 1/2`, `s0 = 1`, scale
ratio 2, `k^4`-coefficient ratio 1/4.

## 7. The trace problem of phase658

In this construction the gauge algebra is so(1,3) and no field takes values
in the Sym^2 fibre, so the fibre form `G_lambda` does not appear in the
bosonic quadratic action **[proved from the field content]**. The dressed
adjoint form restricted to the image of so(1,3) in the fibre representation
is the same matrix with the vector-induced involution alone and with the
trace reflection added, inertia (6,0) at 3 rational `u`, because the trace
reflection commutes with that image **[computed]**. The one negative trace
direction is therefore not met here. It returns as soon as a field valued in
the fibre (or in its spinors) is kept with its own kinetic form.

## 8. Ledger

Free parameters on the healthy slice: `eps` (dimensionless) and the length
scale `a_boost / E`. Outputs: three long-wavelength speeds (two relations)
plus the two momentum-dependence numbers above.

Hand-made inputs (10):
1. the observer field itself;
2. K1 only, i.e. the frame enters matter terms through the metric only;
3. the first-order gravity term kept although it violates rule 2;
4. independent connection in `D u` (variant A) rather than torsion-free;
5. `a_rot = 0` (variant A) — or `a_boost = 0` (variant B);
6. parity-odd terms (rotation-boost cross pairing, dual gravity partner) zero;
7. no second curvature-linear term, no torsion-squared, no torsion x `Du`;
8. the one-derivative scalar and the cosmological term zero, flat background;
9. signs `E > 0`, `eps > 0`, `a_boost >= 0`;
10. no potential, unit constraint imposed.

Distinctive or generic: **generic**. The fibre, `lambda`, so(6,4) and the
representation content enter only through the rescaling of `eps` found in
phase658 **[inferred]**.

Symmetry: the background `u = (1,0,0,0)` breaks local boost invariance
spontaneously; the boost components of the connection acquire the algebraic
term `eps E B.B`, and every speed except `s0` differs from one.

## 9. Predictions

Held: P1, P2, P3, P4, P5, P8, P9, P10, P11a, P11c, P12, P14.
Refuted: **P6** (boost-block rest-frame shells: there are none), **P7**
(no healthy point at `a_rot = 0`: the slice is healthy), **P11b** (first
relation fails for the independent connection: it holds), **P13**
(torsion-free variant unhealthy everywhere: healthy on `a_boost = 0`),
**P15** in part (a healthy slice with parameter-free relations exists).
The brief's expectation that `a -> 0` reproduces phase658 holds for variant B
only (predicted, P10/P11a).

## 10. Process record (every failure and redefinition before the final run)

1. First complete run: dynamics part only (15/15). The slice dispersion, the
   rest-frame masses and the correction coefficients were read off this run
   and then written as checks; they are verified at further points but were
   not predicted.
2. Second run: 29/35. Four Q1 checks failed because of a bug in this study's
   matrix-inverse helper (the elimination was called with the wrong column
   count, so the augmented half was not reduced). Fixed; no criterion changed.
3. Same run: one slice grid point (`a_boost = 1/4`, `eps = 3/2`) was flagged
   "structure": its shell `W = 7/3` coincides exactly with one of the linked
   analyser's three fixed generic sample points. The wrapper now repeats the
   analysis with the variable rescaled when that happens. Wrapper change, not
   a criterion change.
4. Same run: the closed-form check did not allow an expected value `W = 0`
   (3 grid points with negative parameters, found as a static kernel); the
   check now treats that case explicitly. The check on the sign of `a_boost`
   was restated with an explicit threshold.
5. Between runs 1 and 2 the grid was enlarged (`a = +-1/1024`, the
   negative-`a_boost` slice scan); nothing was removed except that the single
   point family (`a_rot = 0`, `a_boost = -1`) moved into the slice scan.
6. Cosmetic: decimal locators of irrational shells, one helper renamed.
7. `sE = -1` is a calibration by the gravity control, declared beforehand.
8. Health criteria H1-H4 were not changed. Note on H2: negative `a_boost`
   on the slice passes at individual small-`|a|` grid points and is classed
   unhealthy because H2 quantifies over all grid values (all momenta).

## 11. Least sure; what to re-derive first

1. The second-order expansion of the first-order gravity term and the
   graded-real bookkeeping in `Core.cs` (`Model.Build`, `Lin.AddProd`).
   Cross-checks: gauge invariance, the phase637 control, exact reproduction
   of phase658 in variant B. A hand elimination of the connection at `a = 0`
   giving `s2 = 1 + eps`, `s1 = 1 + eps/2`, `s0 = 1` would be independent —
   **do this first**.
2. The rest-frame values `-2E/a_rot`, `+4E/a_rot` (a short 3+1 computation).
3. The `W`-variable construction (time-reversal rescaling) and the residue
   sign convention for a Lorentz-violating background; irrational shells are
   classified by inertia jump only.
4. All-momenta statements rest on the scaling `a k^2/E` plus the grid, not on
   a symbolic proof.
5. Not analysed **[unresolved]**: parity-odd coefficients (they break the
   reflection used for the sector split), non-flat backgrounds, non-linear
   order, the other frame-enabled terms of section 2.3.
