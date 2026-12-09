# Phase637: frame-dependent first-order action completion

**Status of this document.** This is a construction made in this repository
"in the spirit of" the April 2021 draft. It is **not** the draft's theory and
the draft does not contain it. It asks one narrow question: if the curvature
contraction is done by a *dynamical* frame field instead of a fixed operator
(as in Einstein-Cartan gravity), does the first-order sector become a
well-defined variational problem on 4D spacetime, and what does it then
contain? No statement is made about any measured quantity.
`promotedPhysicalMassClaimCount = 0`. All verdicts are exact integer or
rational linear algebra; no floating point is used anywhere.

Evidence classes: **[P]** proved here (short argument given); **[F]** computed
exactly on the full Cl(7,7) object; **[A]** computed exactly on a smaller
analogue (Cl(3,3), Cl(1,3)); **[S]** computed exactly at seeded sample points
(polynomial identities tested at random integer points); **[R]** recalled from
the literature; **[I]** inference; **[U]** unresolved.

## 0. Short answer

1. **Control passes.** The Clifford-form Einstein-Cartan action on Cl(1,3)
   reproduces linearised gravity exactly: the connection equation is algebraic
   and uniquely solvable (rank 24 of 24); after elimination the quadratic form
   is exactly 2 x (Phase636 Fierz-Pauli form) on the symmetric part, the
   antisymmetric part is pure local-Lorentz gauge; the Phase636 residue
   criterion gives a definite on-shell form with 2 modes. The joint
   Euler-Lagrange system satisfies the Helmholtz conditions. [A]
2. **With the frame in degree 1 (the vector R^(7,7)) no spin(7,7)-invariant
   member of the family gives gravity.** The only invariant
   theta-theta-F term is the Holst-type one `tr(theta theta F)`; it forces
   torsion to vanish and then imposes nothing: no simple characteristic root,
   no equation on the metric. Every insertion of the 14D volume element
   vanishes identically. The Einstein-Cartan-type term needs the *tangent*
   volume element Gamma_T, which is invariant only under
   spin(1,3)+spin(6,4). [F]
3. **A spin(7,7)-invariant polynomial member that does give gravity exists if
   the frame also has a degree-11 part**: `S = Int Re(-i tr(Omega theta ^ theta ^ F))`
   with theta in degree 1 + degree 11, expanded around
   `theta = dx^mu (gamma_mu + Gamma_N gamma_mu)`. All 91 gauge generators
   (including the 40 mixed tangent-normal ones) are exact symmetries of the
   quadratic action; on configurations pulled back from a 4D metric the
   equations are exactly "torsion = 0 and vacuum Einstein"; the on-shell
   residue form is definite with **2 modes**. Nothing else propagates. [F]
   This member was *not* anticipated in the predictions file (section 9).
4. **Internal gauge fields get no dynamics from any theta-theta-F term.** The
   180 spin(6,4) components either drop out of the quadratic action entirely
   (frame in degree 1) or appear as Lagrange multipliers without derivative
   terms (frame in degree 1 + 11). [F]
5. **Enlarging the connection beyond spin(7,7) brings wrong-sign modes back or
   kills the dynamics.** With g = even part of u(64,64) (8192) the member of
   item 3 stays invariant but its residue is (2304, 2304). With g = W =
   u(64,64) the only invariant member is the unit-insertion one and it has no
   simple root at all. [F]
6. **What is still missing:** any kinetic term for the internal fields. For
   the simplest curvature-squared term every invariant form gives the 21
   compact and the 24 non-compact generators of spin(6,4) opposite signs (the
   space of invariant forms is 1-dimensional); no frame-built insertion
   changes that; a Cartan-involution-type extra field makes both signs equal
   but removes neither part. [F]

So the repair works for the gravitational sector and only for it. It does not
produce the draft's unified bosonic dynamics.

## 1. Construction and conventions

- Clifford algebra Cl(p,q) (x) C with `e_a^2 = +1` for `a < p`, `-1` otherwise;
  `f_J = phase e_J` is the real basis of the H-anti-self-adjoint elements
  (Phase630/632 conventions; phase = i for degrees 0, 3 mod 4). `tr(1) = 1`.
  The real span of all `f_J` is u(2,2), u(4,4), u(64,64) for Cl(1,3), Cl(3,3),
  Cl(7,7); closure with real structure constants is verified on all
  268,439,808 ordered blade pairs. [F]
- Tangent/normal split. Cl(7,7): tangent (1,3) = span(e0; e7, e8, e9), normal
  (6,4) = span(e1..e6; e10..e13). Cl(3,3) analogue: tangent = span(e0; e3, e4,
  e5), normal (2,0) = span(e1, e2). Gamma_T, Gamma_N, Omega are the volume
  elements of the tangent space, the normal space and the whole space.
- Fields on a 4-manifold X: `theta = theta_mu dx^mu` with `theta_mu` in
  span_R{f_K : K in W}; `A = A_mu dx^mu` with `A_mu` in span_R{f_J : J in g};
  `F = dA + A^A`.
- Family: `S = Int d^4x eps^{mu nu rho sigma} Re sum c tr(m1 theta_mu m2 theta_nu m3 F_{rho sigma})`
  with insertions m in {1, Omega, Gamma_T, Gamma_N} at any of the three
  positions and c in {1, i}. Gauge transformations: `delta A = d lambda + [A, lambda]`,
  `delta theta = [theta, lambda]`, lambda in g.
- Background: `theta = dx^mu gamma_mu`, `A = 0` ("plain"), or
  `theta = dx^mu (gamma_mu + f_(N u mu))` where `f_(N u mu)` is the real basis
  element proportional to `Gamma_N gamma_mu` ("dual-frame"). Every such
  background solves the field equations because dtheta = 0, A = 0, F = 0. [P]
  (also confirmed by evaluating the Euler-Lagrange expressions [A])
- Quadratic action: `L2 = (1/2) a^T Q a + h^T c^rho d_rho a` (a = delta A, h =
  delta theta). **No derivative of a multiplies a**: the term
  `theta_bar theta_bar da` is a total derivative. [P] So the connection
  equation is always algebraic. Connection components are classified as
  - *determined*: rank Q;
  - *dropping out*: in ker Q and decoupled from h for every covector;
  - *Lagrange multipliers*: in ker Q but coupled to dh (they impose
    first-order constraints on the frame and have no kinetic term).
- Criterion: the Phase636 residue criterion applied to the symbol pencil
  `H(k) = [[Q, C(k)], [C(k)^T, 0]]`, `C(k) = sum k_rho c^rho`: residue form
  `R = d/dt H(k0 + t n)` restricted to `ker H(k0)` at a null covector k0. When
  Q is invertible this equals the Phase636 residue form of the eliminated
  symbol `M(k) = -C^T Q^-1 C` (Schur complement; checked numerically on the
  control). Inertia order is (n+, n-, n0). Only the unordered pair {n+, n-}
  has meaning (overall sign of the action is free).

## 2. Control: Einstein-Cartan in Clifford form on Cl(1,3) [A]

`S = Int eps tr(Gamma theta theta F)`, g = spin(1,3) (6), theta in degree 1.

| item | result |
|---|---|
| connection equation | algebraic; rank Q = 24 of 24, inertia (12,12,0); unique solution |
| eliminated form | exactly 2 x Fierz-Pauli on symmetric h (800 entries, 8 covectors, rational arithmetic) |
| antisymmetric h | annihilated by M(k) for every tested k (local Lorentz) |
| off shell | timelike (5,1,10), spacelike (3,3,10), null (3,1,12): indefinite, as it must be |
| residue, pencil | (2,0,10) on a kernel of 12, at two different null covectors |
| residue, eliminated form | (2,0,10) on a kernel of 12 |
| Helmholtz conditions | 0 + 0 violations of 4880 entries at a generic seeded jet; negative control (theta-equations x 2): 702 violations |
| Euler-Lagrange cross-check | independently coded EL expressions reproduce Q and c^rho (3648 entries) |
| with Holst-type term, beta = 1, 3 | Q invertible, same eliminated form (factor 2 unchanged) |
| gauge | 6 Lorentz + 4 diffeomorphism vectors annihilated at 4 covectors |
| pencil criterion on first-order Yang-Mills | (2,0,1) per compact generator; (2,4,3) for 1 compact + 2 non-compact, matching the Phase636 second-order controls |

Contrast with Phase596: there the contraction operator was fixed, the equation
`K(F_A) = ...` was a system for A alone and failed the Helmholtz conditions at
cubic order. Here the contraction is a field, the system is (E_theta, E_A)
jointly, and it is variational by construction; the check above confirms the
implementation, not a theorem.

## 3. Which (g, W, P) are consistent

### 3.1 (g, W) pairs: is [g, W] inside W? [F, every basis pair]

| g (dim in Cl(7,7)) | W = degree 1 | deg 1+3 | deg 1+2 | odd part | all | smallest stable W containing degree 1 |
|---|---|---|---|---|---|---|
| spin(1,3)+spin(6,4) (51) | yes | yes | yes | yes | yes | 14 |
| spin(7,7) (91) | yes | yes | yes | yes | yes | 14 |
| degree 1 + degree 2 (105) | **no** | no | yes | no | yes | 105 |
| even part of u(64,64) (8192) | **no** | no | no | yes | yes | 8192 (the odd part) |
| u(64,64) (16384) | **no** | no | no | no | yes | 16383 (all but the centre) |

This is Phase630's statement made quantitative: only the spin algebra (or a
subalgebra) keeps a degree-1 frame. For g = u(64,64) the frame must be
valued in all of su(64,64).

### 3.2 Members (single insertion, wedge-antisymmetrised) [F]

"Invariant" = proved (all insertions commute with g) and, where the count
allowed, also verified on every basis triple; "not invariant" = explicit
witness found.

| (g, W) | non-zero invariant forms | which |
|---|---|---|
| spin(7,7), degree 1 | 1 | `tr(theta theta F)` (real). All Omega insertions are identically zero; Gamma_T insertions are non-zero, real, **not invariant**; Gamma_N insertions zero |
| spin(1,3)+spin(6,4), degree 1 | 2 | `tr(theta theta F)` and `tr(Gamma_T theta theta F)` (three positions proportional) |
| spin(7,7), degree 1 + 3 | 1 | `tr(theta theta F)` |
| spin(7,7), degree 1 + 11 | 2 | `tr(theta theta F)` (real) and `tr(Omega theta theta F)` (imaginary; real after multiplying by i) |
| degree 1+2, degree 1+2 | 1 | `tr(theta theta F)` |
| even part of u, odd part | 2 | `tr(theta theta F)`, `tr(Omega theta theta F)` (invariance sampled: 3,000,000 random triples, plus the commutation proof) |
| u(64,64), u(64,64) | 1 | `tr(theta theta F)`; every insertion has a non-invariance witness |

Cl(3,3) gives the same pattern (with degree 3 = n-3 playing the role of degree
11); Cl(1,3) has two invariant forms for (spin, degree 1) because there
Gamma_T = Omega. [A]

None of the non-zero members is a total derivative: an action
`Int T(theta, theta, F)` with independent theta has vanishing Euler-Lagrange
expressions only if the antisymmetrised T is zero. [P] "Non-trivial" in that
sense does not mean "has dynamics" (section 4).

Why degree 11: `Gamma_T gamma_a = +-Omega Gamma_N gamma_a`, and
`Gamma_N gamma_a` has degree 11. The cross term of
`tr(Omega (theta_1 + theta_11)^2 F)` is `tr(Omega [theta_1, theta_11] F)`,
which on `theta_11 = Gamma_N theta_1` is the Einstein-Cartan term. The
degree-11 part of the frame is an order parameter that carries the normal
volume element; the reduction spin(7,7) -> spin(1,3)+spin(6,4) is then
spontaneous (by the background), not put into the action. [P]

## 4. Quadratic analysis at the flat background

Cl(7,7), all numbers [F]. a = connection components (4 x dim g), h = frame
components (4 x dim W). "gauge" = number of generators of g whose linearised
gauge vector is *not* annihilated by the pencil.

| member | a | determined | drop out | multipliers | h | h absent | gauge | residue | verdict |
|---|---|---|---|---|---|---|---|---|---|
| E: `tr(Gamma_T th th F)`, g = spin(1,3)+spin(6,4), W = deg 1 | 204 | 24 | 180 | 0 | 56 | 40 | 0 | (2,0) | gravity only |
| E, g = spin(7,7), Gamma_T held fixed | 364 | 184 | 180 | 0 | 56 | 40 | 40 mixed | (2,0) | gravity only; not invariant |
| H: `tr(th th F)`, g = spin(1,3)+spin(6,4) | 204 | 24 | 180 | 0 | 56 | 40 | 0 | (0,0) | nothing propagates |
| H, g = spin(7,7) | 364 | 84 | 280 | 0 | 56 | 0 | 0 | (0,0) | nothing propagates |
| E + beta H, reduced algebra | 204 | 24 | 180 | 0 | 56 | 40 | 0 | (2,0) | gravity only |
| E + beta H, g = spin(7,7), Gamma_T fixed (beta = 1, 2, -1) | 364 | 184 | 180 | 0 | 56 | 0 | 40 mixed | (10,12) | **indefinite**; not invariant |
| H, W = degree 1 + 3 | 364 | 84 | 280 | 0 | 1512 | 1456 | 0 | (0,0) | nothing propagates |
| H, g = W = degree 1 + 2 | 420 | 90 | 280 | 50 | 420 | 280 | 0 | (0,0) | nothing propagates |
| H, g = W = u(64,64) | 65536 | 36864 | 14336 | 14336 | 65536 | 14336 | 0 | (0,0) | nothing propagates |
| Om: `tr(Omega th th F)`, g = spin(7,7), W = deg 1 + 11, plain background | 364 | 0 | 0 | 364 | 1512 | 986 | 0 | (0,0) | nothing propagates |
| **Om, dual-frame background** | 364 | 184 | 0 | 180 | 1512 | 986 | **0** | **(0,2)** | **gravity only, invariant** |
| Om + H, dual-frame background | 364 | 184 | 0 | 180 | 1512 | 986 | 0 | (0,2) | gravity only |
| Om, g = even u (8192), W = odd part, dual-frame | 32768 | 22528 | 9216 | 1024 | 32768 | 10752 | 0 | (2304,2304) | **indefinite** |
| hand-linearised Palatini `e E E F`, g = spin(7,7) (outside the family) | 364 | 184 | 180 | 0 | 56 | 0 | 0 | (2,0) | gravity only |

No member has non-simple roots (null kernel = generic kernel + simple roots in
every case). The residue is the same at the two null covectors (1,1,0,0) and
(5,3,4,0) for all 40 analysed cases (three algebras).

By connection type (Cl(7,7)):

| member | spin(1,3) (24) | mixed tangent-normal (160) | internal spin(6,4) (180) | non-spin part |
|---|---|---|---|---|
| E, reduced algebra | 24 determined | not present | 180 drop out | not present |
| E, spin(7,7), Gamma_T fixed | 24 determined | 160 determined (they vanish on shell) | 180 drop out | not present |
| H, spin(7,7) | 24 determined | 60 determined (the part antisymmetric in form index and tangent index), 100 drop out | 180 drop out | not present |
| Om, dual-frame | 24 determined | 160 determined | **180 Lagrange multipliers** | not present |
| H, u(64,64) | 24 determined | 60 determined, 100 drop out | 180 drop out | 65172: 36780 determined, 14056 drop out, 14336 multipliers |
| Om, even u, dual-frame | 24 determined | 160 determined | 180 multipliers | 32404: 22368 determined, 9012 drop out, 1024 multipliers |

In no member does any connection component acquire a derivative term. [P]

Frame perturbation, by part:

- **Tangent-tangent (4x4).** In E (either algebra), in Om on the dual-frame
  background (where the tangent block is 4x4 degree-1 plus 4x4 degree-11
  components, of which one 16-dimensional combination is absent) and in the
  Palatini model, the sector containing spin(1,3) and the tangent frame has
  generic kernel = gauge, 2 simple roots, definite residue: exactly linearised
  gravity. In H it has no root at all: the eliminated form vanishes
  identically (algebraic Bianchi identity). [F]
- **Tangent-normal (4x10).** These 40 components are shifted algebraically by
  the 40 mixed gauge generators: `delta theta_mu = [gamma_mu, lambda]` is a
  normal vector for mixed lambda. In every *invariant* member they are
  therefore pure gauge or absent. [P] + [F] (absent in E reduced and in Om;
  present but inside the generic kernel, alone or in combination with other
  components, in H, Om + H and the Palatini model.)
  They propagate only in the **non-invariant** combination E + beta H with
  Gamma_T held fixed: 20 simple roots with residue (8,12), two per normal
  direction, the sign following the normal metric: the 6 normal directions
  with the same sign as time come out opposite to the 2 gravity roots, the 4
  with the sign of space come out equal to them. In the Cl(3,3) analogue
  (normal (2,0)) the same sector gives (0,4) against gravity's (2,0). [F]/[A]
  So this sector is healthy only for the part of the normal space whose sign
  is that of space, and it exists only when the mixed symmetry is broken by
  hand.
- **Other degrees of theta.** In Om/spin(7,7) the remaining 1440 degree-11
  components are either absent (930) or constrained by the internal
  multipliers and the mixed connection; no root. With g = even u(64,64) the
  non-spin sector contributes (2264,2262) plus (40,40) from the mixed sector:
  balanced wrong-sign roots, the Phase636 pattern again. [F]

Analogue numbers [A]: Cl(3,3): E reduced (2,0); H (0,0); E + beta H with
fixed Gamma_T (2,4); Om dual-frame (0,2); Om with even u (8,10); H with u(4,4)
(0,0); Palatini (2,0). Cl(1,3): EC (2,0); H (0,0); EC + H (2,0); H with
g = W = u(2,2): 36 determined, 14 drop out, 14 multipliers, residue (0,0).

## 5. The Einstein question

Tested on jets pulled back from a 4D metric: theta = e^a gamma_a (plus the
dual frame `Gamma_N e^a gamma_a` for the Om members), A an arbitrary spin(1,3)
connection, torsion-free first jets, curvature either of Riemann type (cyclic
identity holds) or generic. 8 seeded configurations per member; the
Euler-Lagrange expressions are evaluated on *all* components of W and g. [S]

| member | torsion forced to vanish | equations outside the metric sector | frame equation |
|---|---|---|---|
| E (reduced algebra; or spin(7,7) with Gamma_T fixed), Cl(7,7), Cl(3,3), Cl(1,3) | yes (rank 24 of 24) | vanish identically | = 4 det(e) x Einstein tensor, also for generic curvature |
| H with theta in degree 1 | yes (rank 24) | vanish | identically zero given the cyclic identity: **no equation on the metric** |
| H with W = deg 1+3, g = W = deg 1+2, g = W = u | yes (rank 24) | vanish | all components identically zero, including degree 3 |
| Om, dual-frame configuration (spin(7,7) and even u) | yes (rank 24) | vanish | degree-1 component and degree-11 component each = -4 det(e) x Einstein tensor |
| Om, plain configuration (no dual frame) | no (rank 0) | vanish | degree-1 component zero |

So: E and Om (on dual-frame configurations) reduce **exactly** to the vacuum
Einstein equation; H and every unit-insertion member, including the unique
u(64,64)-invariant one, impose torsion = 0 and nothing else.

Cosmological-type terms `eps tr(m theta^4)` [S]; unit insertion [P]:

| insertion | on tangent tetrads | theta in degree 1 | tetrad + independent dual frame |
|---|---|---|---|
| 1 | 0 (cyclicity of the trace against the odd cyclic permutation) | 0 | 0 |
| Omega | 0 | 0 | non-zero (imaginary; real after multiplying by i) |
| Gamma_T | -24 det(e) | non-zero | non-zero |
| Gamma_N | 0 | 0 | 0 |

A cosmological term therefore exists for E (with Gamma_T) and for the Om
member (with Omega, through the dual frame), and for no unit-insertion member.
That its variation is proportional to det(e) E^mu_a is standard [R], not
re-verified here.

Holst-type term: `tr(theta theta F)` (unit insertion) restricted to tangent
frames is `e^a ^ e^b ^ F_ab`. Added to E with real coefficient it changes
neither Q's invertibility nor the reduced quadratic form (control, beta = 1,
3) [A], and it does not change the residue of Om (table above) [F].

## 6. What is missing after this repair

1. **No dynamics for internal gauge fields.** [F] above.
2. **Simplest curvature-squared term**, `Int <F ^ *_theta F>`: at the flat
   background this is Yang-Mills in (1,3) with a form on the algebra. Signs on
   the internal algebra spin(6,4) (45 = 21 compact + 24 non-compact), Cl(7,7)
   [F]:

   | form | compact (21) | non-compact (24) | YM residue (Phase636 engine) |
   |---|---|---|---|
   | trace form -Re tr(XY) | + | - | (48,42): 42 wrong-sign |
   | frame-twisted -Re eta^{mu nu} tr(theta_mu X theta_nu Y) | + | - | same |
   | tr(Omega XY), tr(Gamma_T XY), tr(Gamma_N XY) | 0 | 0 | vanish on spin(6,4) |
   | trace form twisted by tau_N (product of the 4 negative normal directions; extra structure) | + | + | (0,90): definite |

   The space of spin(6,4)-invariant symmetric bilinear forms on spin(6,4) is
   **1-dimensional** (exact signed union-find on the invariance equations; the
   same routine gives 2 for spin(1,3), 1 for spin(7,7), 4 for spin(7,7) under
   spin(1,3)+spin(6,4)). [F] The flat frame background is spin(6,4)-invariant,
   so any insertion built from the background frame, Omega, Gamma_T, Gamma_N
   restricts on spin(6,4) to a multiple of the trace form. [P] Hence **no
   choice of invariant form or frame-built insertion gives the compact part
   the healthy sign without giving the non-compact part the opposite one.**
   On the non-spin part of u(64,64) the frame-twisted form has mixed signs
   irrespective of compactness (4066/4084 on the compact, 4068/4075 on the
   non-compact generators).
3. **Extra order parameter.** A Cartan involution of spin(6,4) = a choice of
   maximal definite subspace of the normal space (a point of
   SO(6,4)/SO(6)xSO(4), 24 parameters per point of X) changes the relative
   sign: both parts then come with the *same* sign. That is not "only the
   compact part propagates": the 24 coset fields are still there, now without
   a gauge symmetry protecting them. To make only the compact part propagate
   one needs, in addition, a term that gives the 24 coset connection
   components a non-derivative quadratic term (for instance the covariant
   gradient of the same order parameter), so that they become auxiliary like
   the mixed components in section 4. Neither the order parameter nor such a
   term is supplied by anything computed here. [I] Whether the draft's fibre
   geometry (the fibre of Y over X is a space of metrics and carries a natural
   metric of indefinite signature) supplies a *definite* one is not examined.
   [U]

## 7. Relation to the draft

| | draft (as printed) | this construction |
|---|---|---|
| contraction of curvature | fixed operator family ("Shiab", eq 9.3), built from the Hodge star of Y and Clifford wedge/bracket operations, conjugated by epsilon | the frame field theta itself: `P(theta, theta)` |
| base space | fields and equations on Y^14, then pulled back | everything on X^4 from the start; Y enters only through the algebra Cl(7,7) of the chimeric bundle and the tangent/normal split |
| first-order equation | Upsilon = Shiab(F) + kappa * T = 0 (eq 9.9), described as Einstein-like; not an Euler derivative of an action of the fixed-operator form (Phase596/632) | Euler-Lagrange equations of an action linear in F; trivially variational |
| role of epsilon | gauge-group-valued field of the inhomogeneous gauge group; conjugates the operator | no counterpart. The nearest object is the frame: the operator's field dependence is carried by theta, not by a group element |
| role of varpi | connection displacement, a dynamical one-form | A (same role), but auxiliary: its equation is algebraic |
| role of Upsilon | swerved curvature minus displaced torsion | the pair (E_theta, E_A): E_A plays the torsion role (it sets D of `P(theta,theta)` to zero), E_theta the contracted-curvature role |
| gauge group | U(64,64), inhomogeneous extension | spin(7,7) at most, if anything is to propagate healthily; u(64,64) admits one invariant member and it is empty |
| second-order theory | norm-square of Upsilon (eq 9.11); wrong-sign modes (Phase636) | none constructed |

Design goals of the draft kept: (i) gauge covariance of the Einstein-type
contraction (the complaint of draft section 2.1 is answered, because the
contracting object transforms); (ii) no metric chosen in advance on X (the
metric is the pull-back through theta); (iii) the Spin(7,7) structure of the
chimeric bundle and its split into tangent (1,3) and normal (6,4). Goals
abandoned: (iv) the unitary group U(64,64) as gauge group of the bosonic
sector; (v) a first-order equation in which the connection itself propagates
(here it is auxiliary, as in Einstein-Cartan); (vi) the 14-dimensional
formulation and the inhomogeneous gauge group with its epsilon field; (vii)
any dynamics for non-gravitational bosons. A composite frame built from the
draft's own fields (for instance the displaced torsion, which is an ad-valued
one-form) was **not** analysed; with it the flat-frame background is not
A = 0. [U]

## 8. Limitations, and what a specialist should check

- Principal/quadratic level at one flat background; classical; no global
  questions; no matter; nothing about quantisation.
- The residue criterion is applied to a first-order pencil with Lagrange
  multipliers. It is validated here on Einstein-Cartan and on first-order
  Yang-Mills, and it agrees with the eliminated-form criterion when Q is
  invertible. For sectors with multipliers (the unit-insertion member with
  u(64,64); the internal sector of Om) the count "no simple root" has not been
  cross-checked by an independent constraint analysis. **Check this.**
- "Nothing else propagates" for the Om member is a statement about simple
  characteristic roots of the quadratic action at the dual-frame background.
  986 of 1512 frame components (and one 16-dimensional tangent combination)
  are absent from the quadratic action: they are undetermined at this order.
  Whether higher orders give them dynamics, or make the background
  non-isolated in a harmful way, is **not** examined. The same holds for the
  280 connection components that drop out of H and the 180 internal ones in E.
- The dual-frame background ties the degree-11 part to the degree-1 part
  (`theta_11 = Gamma_N theta_1`). It is a solution, but it is a choice; the
  plain background of the same action has no dynamics at all.
- The Einstein reduction and the cosmological table are polynomial identities
  tested at seeded integer points, not symbolic proofs.
- The Palatini row is a hand linearisation of a non-polynomial action, with
  one constant (kappa = -4) fixed by a single mixed generator and then
  verified against all 91 generators; it is not derived by the program from an
  action.
- Invariance of the two (even u, odd) members in Cl(7,7) rests on the
  commutation argument plus 3,000,000 sampled triples, and on the exact
  linearised gauge check (8192 generators, 4 covectors).
- Overall and relative signs: the overall sign of each term is free; only
  {n+, n-} within one member is meaningful. The statement that the E + beta H
  normal sector has (8,12) relative to gravity depends on the tangent/normal
  signature assignment (6,4), which follows Phase590-632 conventions.

## 9. Predictions log (written before any code; `predictions_before_run.txt`)

| | prediction | outcome |
|---|---|---|
| P1 | control: Q invertible, Fierz-Pauli, residue definite rank 2, null kernel 12 | held |
| P2 | degree-1 frame, spin: Omega insertions vanish; only the Holst-type member is invariant; E only under the reduced algebra | held |
| P3 | g = u forces W = whole algebra; only the unit insertion is invariant; degree 1+2 does not keep degree 1 | held |
| P4 | H, spin(7,7): 24 + 60 determined, 100 + 180 drop out, eliminated form identically zero | held (84 determined, 280 drop out, residue (0,0)) |
| P5 | E reduced = control + nothing; with spin(7,7) and fixed Gamma_T 160 mixed determined, normal frame drops out | held |
| P6 (guess) | E + beta H, spin(7,7), Gamma_T fixed: normal frame parts become vector-like with signs following the (6,4) normal metric, (2+8, 12) or (2+12, 8) | held: (10,12) for beta = 1, 2, -1 |
| P7 (guess, low) | g = W = u(64,64): residue rank 0, many multipliers | held: (0,0), 14336 multipliers |
| P8 | metric configurations: E gives vacuum Einstein, H nothing; cosmological term only with Gamma_T | held for the degree-1 frame; **incomplete**: it missed the Omega member with a degree-11 frame part |
| P9 | curvature-squared term: 21/24 opposite signs under every invariant form; Cartan involution makes both positive | held |

Not anticipated, found during the run:

- the spin(7,7)-invariant Om member with Einstein reduction (section 0 item 3);
- that it becomes indefinite, (2304,2304), when g is enlarged to the even part
  of u(64,64);
- that in the Om member the 180 internal connection components are Lagrange
  multipliers rather than dropping out.

One mid-run error, kept on record: after the first run I conjectured that for
members whose theta contains degree 3 the tangent degree-3 component would
impose the Einstein equation as a constraint, and wrote a check for it. The
check **failed** (the wedge antisymmetrises, and `[gamma_mu, Gamma gamma_a]`
has degree 4, not 2). The check was replaced by the true statement
(`einstein-reduction-unit-insertion-members-empty`); following up the failure
is what led to the degree-11 member.

## 10. Files and reproduction

- `Alg.cs` (Clifford monomials, sparse elements, rationals), `Model.cs`
  (quadratic model builder, component-wise exact analysis, gauge checks),
  `Jets.cs` (independently coded Euler-Lagrange expressions, Helmholtz test),
  `Family.cs` (classification, invariant-form count), `Program.cs`.
- Linked read-only: Phase632 `Core.cs`; Phase636 `Engine.cs`, `Exact.cs`.
- Outputs: `output/frame_dependent_first_order_action_completion.json`,
  `output/frame_dependent_first_order_action_completion_summary.json`.
- Run from the repository root:
  `dotnet run --no-build -c Release --project studies/phase637_frame_dependent_first_order_action_completion_001/Phase637FrameDependentFirstOrderActionCompletion.csproj`
  (about 17 s on 4 threads, peak working set under 0.5 GB).
- Result of the recorded run: `checks: 25/25`, terminal status
  `completion-study-complete-spin-invariant-frame-completion-gives-gravity-only-no-internal-dynamics`.
