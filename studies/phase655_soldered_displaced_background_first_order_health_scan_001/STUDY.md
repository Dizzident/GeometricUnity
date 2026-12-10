# Phase655 — soldered branch: displaced backgrounds of the draft's first-order Lagrangian and their quadratic health

**Status of this document.** An exploration of one branch of the April 2021
draft (fibre = space of metrics, nothing internal independent of
four-dimensional geometry), under the explicitly listed choices of section 2.
It is not the author's theory, it is not a prediction, and no number here is
compared with any measurement. Every number is a property of the stated
construction at quadratic order around the stated background, in arbitrary
units. `promotedPhysicalMassClaimCount = 0`. Not wired into the generator,
traversal, package or integrity surfaces; writes only inside its own directory.

Labels: **[proved]** short argument given here; **[computed]** exact rational
computation (sample stated); **[recalled]**; **[inferred]**; **[unresolved]**.

Run:

```
cd studies/phase655_soldered_displaced_background_first_order_health_scan_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase655_soldered_displaced_background_first_order_health_scan_001/Phase655SolderedDisplacedBackgroundFirstOrderHealthScan.csproj
```

Between 8 and 23 minutes on 4 threads depending on machine load (the final
run took 1353 s; `quick` argument: about 2 minutes, smaller samples); 30/30
checks. Outputs:
`output/soldered_displaced_background_first_order_health_scan.json` and
`..._summary.json`. Linked read-only: phase632 `Core.cs`, phase633 `Exact.cs`,
phase636 `Engine.cs`/`Exact.cs`, phase637 `Alg.cs`/`Model.cs`, phase652
`Geometry.cs`, phase654 `Exact.cs`/`Engine.cs`/`Gu.cs`/`Controls.cs`/`HSector.cs`.
Own sources: `Bg.cs` (bracket, trilinear form, gradient, Hessian, invariant
counts), `Pencils.cs` (displaced pencil builder, Einstein block, exact
elimination), `Ctl.cs` (frame-as-background control), `Program.cs`.

## 0. Short answer

1. **Degrees 1 and 1 + 2 (R3a, R3b): no displaced invariant background has a
   non-zero Einstein-type coefficient**, for any member, kappa or curvature.
   The T equation alone has the structure the draft annotates near eq. 9.10,
   but the metric equation of the same action kills it. **[proved + computed]**
2. **Full algebra (R4-type readings): there is exactly one kind of displaced
   background in the odd sector spanned by theta and Omega.theta that carries
   an Einstein-type term: the null ("chiral") displacement
   `T0 = c theta (1 + s Omega)`, `s = +-1`, `c = kappa / (16 (a(m) + s b(m)))`,
   on FLAT X only.** On it the Einstein-type coefficient is `kappa/16` for
   every member, the constant term is zero, `[T0,T0] = 0` and `<T0,T0> = 0`.
   **[computed in all 65536 components of the T equation, all 20 base operators]**
3. **Health.** A generic member is unhealthy on this branch (spacelike shells,
   residues of both signs, Jordan chains). The healthy members found are
   exactly the **chirally projected** ones: outer soldering element
   `(1 + sigma Omega) gamma` with `sigma = -s`, a linear subspace of effective
   dimension 7 inside the effective family of dimension 14. For those the
   displacement fluctuation is purely algebraic (no shell in any of the 512
   sectors of the full algebra), and after eliminating it the metric sector is
   plain second-order gravity: off-shell kernel 4, null cone only, helicity
   +-2, simple, one sign. **[computed: 77 random members in the tangent
   truncation, 5 in the full algebra]**
4. **Selection verdict: (a).** Only members that are, at this order,
   equivalent to plain gravity are healthy. No new propagating content, no
   mass-squared ratio, no unique member (a 7-parameter set, all giving the
   same quadratic theory), and the one pure number `A/kappa = 1/16` is a
   normalisation of theta and of the trace pairing, not an output.
5. Not done: constant-curvature (K != 0) backgrounds of the full algebra,
   backgrounds involving the other 78 invariants, anything beyond quadratic
   order. See section 8.

## 1. Setting

As phase654 (draft eq. 9.4, eps = 1, forms restricted to X), now keeping the
cubic term:

`I = < T , *( O(F_B + (1/2) d_B T + (1/3)[T,T]) + (kappa/2) T ) >`,

`[T,T]_{mu nu} = 2 [T_mu, T_nu]` in the real basis of the algebra (so that
`F_{B+T} = F_B + d_B T + (1/2)[T,T]`); the same bracket defines the induced
curvature (check A1), which fixes the relative sign of the Einstein-type and
cubic terms. Fields: the metric g and the frame components of T.

Background ansatz: g of constant curvature K (R = 12 K), `T0` a combination of
Lorentz-invariant algebra-valued one-forms. Background equations: the T
equation AND the metric equation. On such configurations the reduced
Lagrangian is

`f = 12 A K + V(T0) + (kappa/2) <T0,T0>`,  `A R = <T0, O(F_B)>`,  `V = (1/3) <T0, O([T0,T0])>`.

**[proved]** The metric equation on a maximally symmetric configuration is
proportional to the metric; its trace is the scaling equation
`4 f - 2 K df/dK = 0`, i.e. `12 A K + 2 V + kappa <T0,T0> = 0`. The T
equations contracted with T0 give `12 A K + 3 V + kappa <T0,T0> = 0`.
Subtracting: **V(T0) = 0 on every solution.** This one identity drives
sections 3 and 4.

## 2. Choices made beyond the draft (13)

C1-C4, C6-C10 of phase654 unchanged (action fundamental; eps = 1; restriction
to X; Levi-Civita plus induced connection; operator = any real combination of
the 20 phase632 base operators; algebra readings; fibre metric; kappa real;
background Hodge star). New or changed: C5' background = maximally symmetric g
and Lorentz-invariant T0; C11 health criteria H1-H5 identical to phase654,
written in `predictions_before_run.txt` before any code; C12 normalisation of
the bracket as above; C13 the metric is varied (the metric equation is
imposed). C13 is decisive: without it result 1 of section 0 would read
differently (section 3).

## 3. Invariant one-forms and the R3a / R3b backgrounds

* **[computed, weight count]** so(1,3)-invariant elements of
  (one-form) x Lambda^d(tangent + Sym^2), d = 0..14:
  `[0,1,2,4,7,9,11,12,11,9,7,4,2,1,0]`, total 80. Degree 1: one, theta =
  e^a gamma_a. Degree 2: two (a trace-type one, norm -4, and a traceless-type
  one, norm 16; theta has norm -4). Checked against the explicit common
  kernel of the six generators on degrees {1,2,12,13}.
* R1/R2 (spin-valued, degree 2 only) contain no odd invariant: theta is not
  available there, and with an even background the parity argument of
  phase654 still gives no Einstein-type term. **[proved from the count]**
* **[computed, all 20 base operators]** `<theta, O(F_B)> = a(m) R`,
  `a(m) = m[first G,C] - 2 m[second G,A; Gamma2,A] + 2 m[second OmegaG,C; iOmegaGamma2,A]`;
  the Sym^2 part of the curvature contributes nothing;
  `<theta, O([theta,theta])> = 96 a(m)`: the Einstein coefficient and the
  cubic self-coupling are locked.
* **[computed]** R3b: `T0 = x theta + r Theta_trace + p Theta_traceless`
  gives `A = a x` and `V = (a x / 3)(96 x^2 + 96 r^2 + 128 p^2)`. The bracket
  is positive definite, so V = 0 forces `A = 0`. **No displaced invariant
  background of R3a or R3b carries an Einstein-type term.**
* Pure theta, T equation only: `a (12 K + 96 x^2) - 4 kappa x = 0`, an
  "Einstein-type tensor = constant x metric" relation with constant fixed by
  kappa and x. This is the structure the draft's annotation near eq. 9.10
  describes (curvature-type side against a cosmological-type term linear in
  the displacement) **[recalled; the draft text was not available to this
  run, so no verbatim quote is given]**. The metric equation then gives
  `64 a x^3 = 0`. The annotation's reading survives only if the metric is not
  varied independently (choice C13) — a different variational principle.
* Remaining R3a/R3b displaced backgrounds have a(m) = 0, no h-h term, and are
  degenerate through the builder (check F1).

## 4. The full algebra: the chiral flat branch

In the full algebra the volume element Omega of the 14 axes supplies a second
odd invariant Omega.theta (degree 13). **[computed]**
`<Omega theta, O(F_B)> = b(m) R`,
`b(m) = -m[first OmegaG,C] - 2 m[second G,C; iOmegaGamma2,A] + 2 m[second OmegaG,A; Gamma2,A]`.
For `T0 = x theta + y Omega.theta`:

`A = a x + b y`,  `V = 32 A (x^2 - y^2)`,  `<T0,T0> = 4 (y^2 - x^2)`.

V = 0 with A != 0 forces `y = s x`. Then the two T equations combine to
`12 K (a + s b) = 0`, so **K = 0**, and `c = x = kappa / (16 (a + s b))`.
On the branch: `A = kappa/16`, `V = 0`, `<T0,T0> = 0`, hence f = 0: no
constant term. `[T0,T0] = 0`: the displaced connection has the same curvature.
Verified in every component of the full T equation for each base operator
(check C5) and for 24 random (a, b, kappa, s) in the reduced equations (C4).

* Scale-free number: `A / kappa = 1/16`. It rescales with the normalisation of
  theta and of the pairing; it is not a ratio of two observables.
* The background is annihilated by the six soldered Lorentz generators (form
  and algebra index rotated together): it breaks neither local Lorentz
  invariance nor diffeomorphisms (check D1).
* **[unresolved]** On K != 0 the term K O(F_1) has components of degree
  3, 5, 9, 11 (through the ten anticommutator-type operators); a K != 0
  background of the full algebra needs the invariants of those degrees. Not
  classified. Mixed backgrounds with even-degree invariants are isolated
  algebraic points and make the pencil complex Hermitian; not analysed.

## 5. Quadratic theory on the chiral branch

Pencil = phase654 kinetic and coupling forms + kappa G + Hessian of the cubic
term at T0 + `(kappa/16) (sqrt(g) R)_2` for h. **[proved]** the cross term
`<T0, O(d t)>` is a total derivative on flat X and the term (h/2) x (T
equation) vanishes on shell.

* **Sectors [computed, all 512].** The 65536 components split into 512 closed
  sectors of 128, `Cl(1,3) x {e_N, e_N^c}`. h reaches 25 of them (N empty and
  24 normal bivectors). Every even-|N| sector is an exact copy of the tangent
  T block with overall sign +1 (128) or -1 (128); odd-|N| sectors (256) are
  not copies.
* **Consequence [proved from the above].** Any shell of the tangent T block
  appears in the full algebra with both residue signs. A member can be healthy
  in the full algebra only if its tangent T block has no shell at all.
* **Generic members [computed].** Named members: none healthy; E3A at
  kappa = 1 (c = -1/16): off-shell kernel 6, spacelike shell, null-cone
  kernel 20 with 6 Jordan chains, residues of both signs. Scan of 1114
  (member, s) cases on the branch: 1078 not chirally projected, **none
  healthy, none with a shell-free T block**.
* **Chirally projected members [computed].** `m[Omega-type] = sigma x
  m[plain partner]` for every operator pair. Then `a + sigma b = 0`
  identically (only the branch s = -sigma exists). All 77 random rational
  members with the branch: kernel 4, tangent T block of characteristic
  degree 0 (no shell), null cone = helicity +-2, simple, no other shell.
  Full algebra, 5 random members (both sigma): all 512 sector T blocks have
  no shell and no kernel; the metric sector after exact elimination of the
  displacement in the 25 coupled sectors equals `(kappa/16) (sqrt(g) R)_2`
  EXACTLY (the correction -C^T K^-1 C vanishes at five generic covectors for
  each of the 5 members): kernel 4, null cone, helicity +-2, simple.
* **Sign.** With kappa > 0 the null-cone residue is (0,2) in the convention
  in which the linked second-order control gives (2,0); kappa < 0 gives
  (2,0). Criterion H5 accepts either when no other shell exists. So the sign
  of kappa is fixed relative to that convention; nothing else is.
* **Non-generic chiral members.** Single operator pairs can fail by extra
  null directions (kernel 12 or 26), and one two-operator member that is
  healthy in the tangent truncation fails in the full algebra (256 sectors
  with a kernel). The healthy set is the chiral subspace minus
  lower-dimensional loci.
* **Leaving the subspace.** A healthy chiral member plus 1/10 or 1/100 of a
  random direction: 8 of 8 unhealthy, T block acquires shells. The healthy
  set is not open in the family.
* **Gauge kernel.** Diffeomorphisms are realised for every member (delta h =
  d xi, delta t = 0). The on-shell kernel is not 4 for every member (6 for
  E3A-type, 10 for the two first-type operators carrying a or b); it is 4 on
  generic chiral members and drops to 4 when c is moved off its equation.
* **Parity.** A degree-1 background gives spin-valued fluctuations a
  mass-type term (288 entries for E3A on degrees 1 + 2) but still no kinetic
  term and no coupling to h. Phase654's vanishing holds only at T0 = 0.

## 6. Selection verdict

**(a).** The healthy members are those for which the displacement does not
propagate and the metric sector is plain second-order gravity. There is no
member with healthy new content among everything scanned, no discrete
selection, and no rigid dimensionless output. The condition picked out
(chiral projection of the outer soldering element) is a 7-dimensional linear
condition, i.e. health narrows the 14-parameter family to 7 parameters that
are all invisible at this order.

Generic versus distinctive. Generic: an auxiliary field with a null
expectation value multiplying the curvature produces an Einstein-type term
with no constant term; a neutral trace form produces sign-reversed copies.
Distinctive to this construction: the lock `96 a`, the positivity that
empties R3a/R3b, the need for the degree-13 partner of theta (so the full
algebra, not the spin algebra), and the fact that the healthy set is a
chirally projected subspace.

## 7. Controls (same code path)

* Phase654 reproduced with the background switched off (E3A, R3a): kernel 4,
  null-cone kernel 9 = 4 + 2 + 3 chains, shells -7/4 and -7/8.
* Plain first-order gravity (linked phase637 model): kernel 10, (2,0).
* Curvature-squared auxiliary toy: flagged (residues of both signs).
* **Frame-as-background** (`Sc(Omega_T T^T^F(w))` on Cl(1,3) about
  T = c theta, built with this study's blade arithmetic): kernel 10 = 6 + 4,
  null cone only, (2,0), simple; reversed overall sign (0,2). When the
  displaced one-form is the frame the mechanism gives plain first-order
  gravity, so the builder is not biased against healthy outcomes.
* Builder with only the background-induced Einstein block: kernel 4, (0,2).

## 8. Honesty section

* 13 choices (section 2). C13 (metric varied) and C12 (bracket normalisation)
  were not needed in phase654 and matter here.
* K != 0 was not analysed at quadratic order, contrary to the task's
  "local only" allowance: no Einstein-carrying K != 0 branch was found in the
  sectors classified, and the K != 0 background variety of the full algebra
  is unclassified. Disclosed deviation.
* Only 2 of the 80 invariants (theta, Omega.theta) and, for R3b, the two of
  degree 2 were used as backgrounds. Other branches may exist.
* Health in the full algebra rests on: the sector decomposition (all 512
  computed), sign-copy lemma, and for chiral members direct computation of
  all sectors for 5 members. The statement "every generic chiral member" is a
  77 + 5 sample, not a proof; no algebraic mechanism for the shell-free
  T block was derived **[unresolved]**.
* Quadratic order only. A null background with `[T0,T0] = 0` and an
  algebraic fluctuation may well behave differently at cubic order (strong
  coupling is not tested).
* The health criteria were not changed. The check originally named "scan
  finds no healthy member" failed on the first quick run because healthy
  members exist; it was replaced by checks E4, E6, E7, E8 that report what
  was found. This is a refuted prediction, not a criterion change.

## 9. Predictions (written before the run)

Held: P1 (lock 96 a), P2 (no pure-theta Einstein branch), P3 for R3a/R3b
(1 and 3 invariants), P8 (parity), P10 (controls). Refuted: P3's guess of
about 300 invariants in the full algebra (80); P4 (a mixed R3b branch with an
Einstein term — none exists); P5 as stated (kernel is 6 or 10 for some
members on shell, 4 off shell — the opposite direction); P6/P7 (healthy
members exist; verdict is (a), not "empty"). P9 partly: at K = 0 the pure
theta background sources only the degree-13 partner; higher degrees enter
only through curvature.

## 10. Failures and redefinitions before the final run

1. Exploration used a hard-coded sign for b(m) opposite to this study's
   normalisation of Omega.theta; b-type members were analysed off shell and
   one looked nearly healthy. Fixed by computing a + s b from the pairing
   directly; the artefact disappeared.
2. First scan design had no chirally projected sub-family; healthy cases
   showed up as "near misses" and failed the then-check E4. Checks rewritten
   as described in section 8.
3. Pair-scan multipliers reduced from four values to two for run time.
4. Health analysis is done in the tangent sector plus h, and extended to the
   full algebra by the sign-copy lemma and, for chiral members, by exact
   elimination; the 3200 + 10 component coupled pencil is never analysed as
   one matrix.
5. Complex-Hermitian doubling (announced in the criteria file) was not
   implemented; no even-degree background was analysed.
6. `predictions_before_run.txt` carries a stray timestamp line at the end.

## 11. What a verifier should re-derive first

1. V(T0) = 0 from the scaling equation (section 1), in particular that the
   metric equation at fixed frame components is `4 f - 2 K df/dK = 0`.
2. `V = 32 A (x^2 - y^2)` and the branch `c = kappa/(16 (a + s b))`,
   `A = kappa/16`; the sign and normalisation of b(m).
3. The sign of the Einstein block ((0,2) at kappa > 0).
4. The chiral members: that the T block truly has no shell (an independent
   determinant at a few covectors), and the exact elimination.
5. The sign-copy lemma for even-|N| sectors.
