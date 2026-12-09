# Phase644: joined gravity + gauge action, consistency of the join

**This is our construction "in the spirit of" the April 2021 draft. It is not
the author's theory and the draft does not contain it.** Phase637 built a
first-order frame action that gives linearised gravity; phase640 built a
coset-dressed positive form that gives the internal gauge fields a healthy
quadratic action in flat space. They had never been put into one action. This
phase writes the joined action, and tests whether the join is consistent.

Exact integer / rational arithmetic only; inertias by exact elimination; no
floating point. No measured quantity is used or predicted; "massive shell"
refers to a parameter of a quadratic form in arbitrary units.
`promotedPhysicalMassClaimCount = 0`. Not wired into the generator, traversal,
package or integrity surfaces.

Evidence tags: **proved** (short argument given), **computed** (exact; "full"
or "sampled" stated), **recalled** (standard, not re-derived), **inferred**,
**unresolved**.

## 1. The joined action

Fields on a 4-manifold X (signature (+,-,-,-)):

| field | components | index types | status |
|---|---|---|---|
| tangent frame e^a_mu (theta_mu = e^a_mu gamma_a) | 16 | a: (1,3) vector; mu: coordinate | dynamical |
| normal frame components n^i_mu | 40 | i: (6,4) vector | **set to zero**: absent from S_G at all orders (computed, full), not used in the frame-built metric; n = 0 is an invariant condition under the reduced algebra |
| Lorentz connection omega^{ab}_mu | 24 | so(1,3) | auxiliary, algebraic |
| internal connection B^{ij}_mu | 180 | so(6,4) | dynamical through S_Y only |
| mixed connection C^{ai}_mu | 160 | tangent-normal | **not present** (member E); present only in the spin(7,7) member, section 5 |
| coset field phi, M(phi) = g^-T g^-1 | 24 | SO(6,4)/S(O(6)xO(4)) | absorbed by the 24 non-compact vectors |
| five-form of phase641 | - | - | not included |

    S = S_G + S_Y + S_phi (+ S_psi, not computed here)

    S_G   = c_G Int eps^{mu nu rho sigma} Re tr(Gamma_T theta_mu theta_nu F_{rho sigma}(omega, B))      [phase637 member E]
            (+ c_H Int eps Re tr(theta theta F))
    S_Y   = -1/4 Int det(e) e^mu_a e^nu_b e^rho_c e^sigma_d eta^{ac} eta^{bd} M_ad(phi)(F^B_{mu nu}, F^B_{rho sigma})
    S_phi = (f^2/8) Int det(e) e^mu_a e^nu_b eta^{ab} tr(M^-1 D_mu M  M^-1 D_nu M)

with F^B = dB + [B,B], D M = dM - B^T M - M B, M_ad(X,Y) = -tr(X sigma Y sigma),
sigma = eta_int M (phase640 conventions), e^mu_a the inverse tangent frame.

**Symmetry algebra.** Local spin(1,3) (6): e, omega. Local so(6,4) (45): B and
phi, delta M = -lambda^T M - M lambda. Diffeomorphisms. At the linearised
level around e = delta, omega = B = 0, phi = base point: 6 + 45 + 4 gauge
vectors.

**Free coefficients.** c_G (sign fixed below); c_H (unit-insertion /
Holst-type, changes no count); four coefficients of the K-invariant blocks of
the dressed adjoint form (phase640), all must be positive; f^2 > 0. A
cosmological term det(e) is allowed by the symmetries and is set to zero by
hand so that flat space is a solution. Non-minimal terms are not excluded by
anything here.

## 2. Results

### 2.1 S_G is exactly Einstein-Cartan for (e, omega) (computed, full; all orders)

S_G is trilinear in (theta, theta, F). On Cl(7,7): the number of non-zero
trilinear coefficients with a normal frame component is 0; with an internal
curvature component, 0; tangent-tangent-Lorentz, 12. So **B and the 40 normal
frame components do not occur in S_G at any order**, not only at quadratic
order. There is no term linear in B and therefore no constraint from S_G on
the gauge fields. omega has rank 24 of 24 in Q, no derivative term: auxiliary
and algebraic (with fermions, torsion = spin current: recalled).

### 2.2 Invariance (computed, sampled exact jets)

For S_Y + S_phi at 8 random rational jets, non-base coset points, generic
rational frames:

- finite local Lorentz transformations of the frame: L unchanged (no
  derivative of the frame occurs, so pointwise = local); a non-Lorentz frame
  change alters L;
- finite local so(6,4) transformations, with first and second derivatives of
  the group element, half of them purely non-compact, phi transforming:
  F -> h F h^-1, D M -> h^-T D M h^-1, L unchanged; with the form frozen L
  changes;
- finite coordinate changes with arbitrary second derivatives of the map:
  L' = L det(dx/dx') (scalar density); fails if the frame is not transformed.

For the joined quadratic symbol (computed, full symbol at 4 covectors): the
6 + 45 linearised gauge vectors (coset field shifting under the non-compact
ones) and the 4 linearised diffeomorphism vectors are annihilated. No term
fails. Non-linear invariance of S_G: phase637 (linked code, not re-run here).

### 2.3 Background and quadratic action (computed)

- All 260 Euler-Lagrange expressions of member E vanish at the flat
  background. S_Y + S_phi is homogeneous of degree 2 in (F, D M) (checked at
  8 jets), so its first variation and its mixed frame-gauge second variation
  vanish wherever F = 0 = D M (**proved** from homogeneity). No tadpole; the
  stress tensor of the background is 0.
- Joined symbol on 284 variables (24 + 180 + 56 + 24): **0** entries between
  (B, coset) and (omega, frame). Gravity (+) gauge/coset, no mixing.
- Sign anchor: the eliminated gravity form on a transverse-traceless frame
  fluctuation is 4 k^2 (4, -4, 16 at three covectors), the sign of a healthy
  scalar in the phase640 convention. This fixes the sign of c_G.
- Residues (phase636 criterion with the phase640 massive-shell extension):

| system | null cone | shell k^2 = f^2 (= 16) |
|---|---|---|
| member E + S_Y + S_phi | **(44,0)** = 2 + 42, 3 covectors | **(72,0)**, 4 covectors |
| same, gauge sector rescaled by 3 | (44,0) | (72,0) |
| same with c_H = 2 c_G | (44,0) | (72,0) |
| same with the undressed invariant form | (44,48) | - |

  No non-simple roots; generic kernel 95 at 3 off-shell covectors. **116
  on-shell modes of one sign.** Completeness of the shell list is inherited
  block by block from phase640 (determinant factorisation) and phase637
  (**proved** from block-diagonality; not recomputed).

### 2.4 Stress tensor: the cubic frame-gauge vertex (computed)

T_mn := eta_na dL/dE^m_a at E = delta (exact five-point stencil on the
polynomial part of L, product rule for 1/det E). At 8 non-linear jets:

    T_mn = -M_ad(F_ma, F_n^a) + 1/4 eta_mn M_ad(F,F) + (f^2/4) tr(P_m P_n) - eta_mn L_phi,   P = M^-1 D M

- symmetric at every jet (the infinitesimal local-Lorentz statement);
- **conserved on the linearised field equations**: d^m T_mn = E_A^b . F_nb +
  E_pi . V_n exactly at 3 random off-shell second jets (all 45 generators,
  24 coset fields), E being the Euler-Lagrange expressions obtained from the
  polarised Lagrangian only. Dropping the coset equation breaks the identity.
  This is the cubic-order content of linearised diffeomorphism invariance;
- the curvature-squared part is traceless identically (trace form = zero
  matrix); the coset part is not;
- **energy density, exact inertia (full)**: on the 6 x 45 field-strength
  components T_00 = (1/2) 1_6 (x) M_ad: **(270,0,0)**; on the 4 x 24 coset
  components **(96,0,0)**; with the **undressed** invariant form
  **(126,144,0)** = 6 x (21,24). Dressed form at two non-base coset points:
  (45,0,0). Dressed family with a negative non-compact coefficient:
  (126,144,0). This is the Hamiltonian-level form of phase640's symbol-level
  result: undressed, the 24 non-compact generators carry negative energy.

### 2.5 The Lorentz connection (computed + proved)

The ad-invariant symmetric forms on so(1,3) are 2-dimensional. J = S1^-1 S2
commutes with ad, J^2 = -1 and J^T S J = -S for both basis forms; hence every
non-zero invariant form has inertia (3,3) (**proved** from these identities;
8 sampled combinations confirm). A curvature-squared term for omega as an
independent connection has null residue (6,6) for the trace form, the dual
form and a combination. Phase640 showed a coset dressing of the Lorentz block
breaks boosts. **So no curvature-squared term for omega can be added with a
positive form and local Lorentz invariance; gravity must stay first order.**
For the draft (**inferred**): its second-order norm-square Lagrangian cannot
be kept for the Lorentz block of the connection in this construction.
**Unresolved:** the coupled system "first-order term + curvature-squared term
for omega" (massive shells not scanned).

### 2.6 The spin(7,7)-invariant member: the join is blocked (computed, full Cl(7,7))

Member Om = Re(-i tr(Omega theta theta F)), frame in degree 1 + 11, dual-frame
background (1900 joined variables).

- Pure member through this code: (0,2), as phase637. Its coefficient needs
  the opposite sign to member E.
- The 180 internal components B have no entry in Q. They couple, with one
  derivative, to 540 frame components of one type (degree 11: 3 tangent + 8
  normal axes), 270 independent combinations, which couple to nothing else:
  `B^(ij)_sigma eps^{mu nu rho sigma} d_rho H^(ij)_{mu nu}`, a BF-type term.
  The coupling matrix has rank 135 = 3 per generator.
  - In pure S_G, B is a multiplier imposing d H^(ij) = 0.
  - **After adding S_Y, B has a kinetic term and a source, but the same 270
    frame combinations now act as multipliers forcing the linearised field
    strength of B to vanish.** B is pure gauge (45 of 180 components left).
- Joined residues: null cone **(26,0)** at 3 covectors, **nothing** at
  k^2 = f^2 at 4 covectors, no non-simple roots; unchanged when the gauge
  sector is rescaled by 3. With the first-order sign reversed: (24,2). So 2
  gravity modes plus 24 that belong to the gauge/coset sector (**inferred**:
  one massless scalar per non-compact generator, the gauge-invariant
  combination of the pure-gauge part of B and the coset field). **The 42
  massless and 72 massive vector polarisations are gone.**
- Repair: deleting those 180 frame blades from W restores (44,0) and (72,0)
  with 0 cross entries. But the truncated W is stable under
  spin(1,3)+spin(6,4) and **not** under spin(7,7). That is member E's
  invariance again.
- Independently, S_Y built from the internal block of an so(7,7) curvature is
  not invariant under the 40 mixed generators (delta L = 11/2 and -1 at a
  random jet; 0 under compact internal and Lorentz generators), although at
  quadratic order the mixed linearised gauge vectors are still annihilated.
  Dressing all of so(7,7) instead breaks boosts (phase640).

**Verdict for the two members.** Member E (reduced invariance): the join is
consistent at every level tested. Member Om (full spin(7,7)): the sectors
cannot be joined, because its internal connection sits in a BF-type term whose
frame partner kills the gauge field strength, and because the frame-built
curvature-squared term cannot respect the mixed generators.

### 2.7 Controls (computed)

Einstein-Cartan on Cl(1,3) + abelian vector through the same code: 0 cross
entries, gravity alone (2,0), joined (4,0) = (2,0) + (2,0), nothing at
k^2 = 16, all 6 + 1 + 4 gauge vectors in the kernel. Stress tensor symmetric,
traceless, conserved; T_00 = (1/2)(E^2 + B^2) exactly, inertia (6,0,0). Wrong
sign abelian field: residue (2,2), T_00 inertia (0,6,0).

## 3. What the joined theory still lacks

Draft fields with no role:

- u(64,64) beyond the spin algebra: 16384 - 91 = **16293** dimensions outside
  spin(7,7); the join gauges 51 = 6 + 45, so 16333 are unused, including the
  40 mixed spin(7,7) directions;
- the spin-3/2 (one-form-valued spinor) field (**recalled** from the draft);
- the draft's group-valued field beyond its coset part: only 24 of the 45
  internal directions enter (through M);
- the second-order norm-square Lagrangian for the Lorentz block.

Put in by hand: the tangent/normal split (Gamma_T, tangent-only metric); the
positive reference element defining M (not in the draft); the chiral fermion
selection if fermions are added; the vanishing cosmological term; the signs
of c_G, the four gauge coefficients and f^2.

Not analysed: anything beyond the quadratic action, the cubic frame-gauge
vertex and sampled non-linear invariance; the five-form vacuum of phase641
inside this action; fermions with a dynamical frame; quantum consistency (the
coset action is non-polynomial: recalled).

## 4. Predictions

`predictions_before_run.txt` was written before any code. P1-P7, P9-P11 held.
P8 is reported in three parts: its structural part held (BF term, rank 135,
vector modes removed, repair reduces invariance); its component count **720
was wrong: 540** (the eps tensor excludes mu = nu; recorded as P12, refuted);
its guessed residue (2 + 24, 0) with no massive shell held (P13). Agreement
mostly checks the code against hand reasoning.

Disclosure of changes after the first run (32/33): one check expected 40
mixed generators to map the *background* frame out of the truncated W; the
observed number is 0, and the linearised gauge vectors are still annihilated.
The expectation was wrong, not the computation: the loss of invariance is that
the truncated W is not a spin(7,7) multiplet (computed: not stable), which is
what the check now asserts, with the observation recorded in its text. In the
same edit: jet samples 4 -> 8, Noether jets 2 -> 3, all covectors for member
Om, and the reversed-sign control (24,2). No threshold was changed.

## 5. Limitations

- Invariance and the Noether identity are sampled at exact jets; residues at
  representative covectors. Flat background, classical.
- The massive-shell extension of the residue criterion is phase640's
  definition.
- Signs of the B <-> so(6,4) basis identification are not tracked; they are a
  diagonal +-1 congruence of the joined symbol when S_G has no B-B term (true
  for both members: 0 entries in Q), so inertias do not depend on them
  (**proved**).
- The "24 massless scalars" reading of the member-Om remnant is inferred from
  counts, not from an explicit mode basis.
- S_G's own non-linear gauge invariance is taken from phase637.

## Run

```
cd studies/phase644_joined_gravity_gauge_action_consistency_completion_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase644_joined_gravity_gauge_action_consistency_completion_001/Phase644JoinedGravityGaugeActionConsistencyCompletion.csproj
```

About 4 s, one core, 0.5 GB. Outputs:
`output/joined_gravity_gauge_action_consistency_completion.json`,
`output/joined_gravity_gauge_action_consistency_completion_summary.json`.
Linked read-only: phase632 `Core.cs`; phase633 `Exact.cs`; phase635
`Clifford.cs`; phase636 `Engine.cs`, `Exact.cs`; phase637 `Alg.cs`, `Jets.cs`,
`Model.cs`, `Family.cs`; phase638 `Kinetic.cs`; phase639 `Common.cs`; phase640
`Core.cs`, `Gauge.cs`, `Model.cs`, `PartFermion.cs`, `PartGroup.cs`,
`PartLorentz.cs`.
