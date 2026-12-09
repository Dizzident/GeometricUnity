# Phase640: coset-dressed positive form completion

**This is our construction "in the spirit of" the April 2021 draft. It is not
the author's theory.** The draft contains no positive form on its non-compact
internal algebra and no field that selects a maximal compact subgroup; it only
remarks (section 4.1) that a reduction to a maximal compact subgroup "with
better stability behavior" might be advantaged, and (footnote 5) recalls an
unrecovered technique "incorporating an endomorphism of the non-compact
complements into the Hodge Star operators". This phase builds the standard
field-dependent version of exactly that endomorphism and tests it in the
draft's algebra.

Exact rational / Gaussian-rational arithmetic only; inertias by exact
congruence; no floating point anywhere. No measured quantity is used or
predicted; "mass" below is a parameter of a quadratic form in arbitrary units.
`promotedPhysicalMassClaimCount = 0`. Not wired into the generator, traversal,
package or integrity surfaces.

Evidence tags: **proved** (short argument given), **computed** (exact, in
code; "full" or "sampled" stated), **recalled** (standard, not re-derived),
**inferred**, **unresolved**.

## The construction

G = SO(6,4) / Spin(6,4), K = S(O(6)xO(4)) / Spin(6)xSpin(4), g = k + p
(21 + 24), eta = diag(+6,-4), basis X_ij = E_ij eta.

A coset point phi is an involution sigma_phi = g eta g^-1 in O(6,4)
(equivalently the Cartan involution theta_phi = Ad(sigma_phi), equivalently
the negative 4-plane, equivalently its unit volume four-form omega_phi).
Dressed forms:

| representation | invariant form (fixed) | dressed form (field dependent) |
|---|---|---|
| vector 10 | eta, inertia (6,4) | M(phi) = eta sigma_phi = g^-T g^-1, (10,0) |
| adjoint 45 | -tr(XY), (21,24) | M_ad(X,Y) = -tr(X sigma_phi Y sigma_phi), (45,0) |
| half-spinor 16 | B_S = gamma_6 gamma_7 gamma_8 gamma_9, (8,8) | M_S(phi) = B_S Theta_phi, Theta_phi = Clifford image of omega_phi, (16,0) |

Action tested (signature (+,-,-,-), D = d + A, delta A = -d lambda + [lambda,A],
delta M = -lambda^T M - M lambda, D M = dM - A^T M - M A):

    L = -1/4 M_ad(phi)(F_mn, F^mn) + (f^2/8) tr(M^-1 D_m M M^-1 D^m M)
        + psi^dagger (sigma-bar^m (x) M_S(phi)) i D_m psi

## Results

### 1. Forms (holds)

- **computed (full)** base-point inertias (10,0), (16,0), (45,0); invariant
  forms (6,4), (8,8), (21,24). The stabiliser algebra of each base-point form
  is exactly k (rank of X -> X.M0 is 24).
- **computed (sampled: 7 exact rational group elements — Cayley transforms of
  generic and of purely non-compact algebra elements, and vector images of
  two products of rational plane rotations/boosts in the spin group)**
  M(g.phi0) = g^-T M0 g^-1, the composition law, the adjoint law
  Ad(g)^-T M0 Ad(g)^-1, the spinor law M_S = S^-dagger S^-1, and positive
  inertia at every point. (That inertia is congruence-invariant is Sylvester's
  law, **recalled**; the computation confirms it.)
- **computed** K-invariant symmetric forms: 2 on the 10, 2 on the 16, **4 on
  the adjoint** (so(6): 1, so(4): 2, p: 1, no cross terms), 1 on p.
  Consequence (**proved** from these counts): the dressed gauge form is a
  four-parameter family a_1 so(6) + a_2 su(2) + a_3 su(2)' + a_4 p; it is
  positive iff all a_i > 0; the undressed invariant form is the member with
  signs (+,+,+,-). The dressing does not relate the couplings of the compact
  factors to each other.

### 2. Gauge sector (holds at the quadratic level)

Linearised at phi = base point, A = 0, M = 1 - 2 pi + ..., pi in p:
D M = -2 (A_p + d pi). Quadratic form on 180 + 24 components, L2 = 1/2 v^T Q(xi) v:

    Q_AA = (-xi^2 g^mn + xi^m xi^n) (x) Gram_ad + f^2 g^mn Gram_p (non-compact block),
    Q_A,pi = f^2 xi^m Gram_p,   Q_pi,pi = f^2 xi^2 Gram_p.

**Criterion and its extension (defined before use).** Phase636: on-shell space
= ker Q(xi0) at a null xi0; residue form = derivative of Q along a transverse
covector, restricted to that kernel. Extension used here: for any covector
xi0 at which ker Q(xi0) exceeds the gauge radical, the residue form is
d/d omega Q(xi0 + omega n), n = (1,0,0,0), computed exactly as
[Q(xi0+n) - Q(xi0-n)]/2 (Q is quadratic in xi), restricted to ker Q(xi0)
(same routine `Sym.OnKernel` of phase636). For future-directed xi0: positive
= healthy, negative = wrong sign, zeros beyond the gauge radical = non-simple
roots; a root at spacelike xi0 is tachyonic whatever the residue sign.
Completeness of the list of shells is established by factoring the
gauge-reduced determinant of every block as an exact polynomial in omega.

Controls through the same code (**computed**):

| control | result |
|---|---|
| massless scalar / wrong-sign scalar | (1,0) / (0,1) |
| massless abelian vector | (2,0) + 1 gauge zero at the null cone; nothing at xi^2 = 16 |
| abelian vector with a compensating scalar (Stueckelberg form of a Proca field) | (3,0) + 1 gauge zero at xi^2 = m^2, rest frame and three moving frames; nothing at the null cone; determinant = c (w^2-k^2-m^2)^3 |
| so(6,4), undressed invariant form | **(42,48)** at the null cone (phase636/637 wrong-sign count 42) |
| so(1,3), so(2,1), so(2,2), so(7,7) undressed | (6,6), (2,4), (4,8), (84,98) |
| so(6,4), fixed positive form, coset field deleted | (90,0), but invariant under k only |

Dressed so(6,4) (**computed**: full quadratic form; residues at 3 null and 4
massive covectors; determinant factorisation at one spatial momentum; Lorentz
covariance of Q extends the shell statement to all covectors, **proved**):

- all 45 linearised gauge directions are in the kernel; the 24 coset scalars
  are pure gauge under the non-compact transformations (delta pi = lambda_p);
- null cone: residue **(42,0)**, 45 zeros = gauge radical;
- shell xi^2 = f^2 (unit gauge coupling): residue **(72,0)**, 45 zeros = gauge
  radical; one common value for all 24 (p is K-irreducible);
- determinant: 21 blocks c (w^2-k^2)^2, 24 blocks c (w^2-k^2-m^2)^3; no other
  roots, none spacelike, none non-simple;
- **114 propagating modes = 2 x 21 massless + 3 x 24 massive, all of one
  sign; 0 wrong-sign.** (Undressed: 90 modes, 42 of the wrong sign. The 24
  extra modes are the absorbed coset scalars.)

Signs (**computed**): each gauge coefficient must be positive and f^2 must be
positive. With f^2 < 0, or with the p coefficient of the gauge form negative
(the sign pattern of the undressed form), there is no timelike massive shell;
the 72 roots sit at spacelike xi^2 = -16. The gauge coefficients and f^2 are
independent G-invariant couplings (**proved**: each term is separately
invariant); the required signs are mutually consistent. Family member
(2,3,4): (42,0) and (72,0) at xi^2 = f^2/a_p.

Non-linear checks (**computed, sampled**: 4 random rational jets at non-base
coset points per group): delta F = [lambda,F], delta(DM) = -lambda^T DM - DM lambda
and delta L = 0 exactly, with first and second derivatives of the gauge
parameter; L is invariant under finite rational group elements including
non-compact ones; M_ad(F,F) > 0. Teeth: with the form frozen the same code
gives delta L != 0. No G-invariant potential for phi exists (**proved**: G
acts transitively on the coset), so nothing has to be minimised.

### 3. Fermions (holds)

Left-handed family (2,1;16), kinetic forms K^m = sigma-bar^m (x) M_S(phi)
(Hermitian inertia through the linked phase638 routine):

- **computed** undressed time density (16,16); dressed **(32,0)** at the base
  point and at a boosted coset point;
- **computed** invariance under the 6 Lorentz generators
  ((L (x) 1)^dagger K^m + K^m (L (x) 1) = c^m_n K^n, c in so(1,3)) and under
  all 45 internal generators with phi transforming
  (rho^dagger M_S + M_S rho + B_S Theta(X.omega) = 0; 360 identities), where
  the variation of M_S is computed independently from the four-form;
- **computed** with phi frozen only 21 internal generators survive (this is
  phase638 item 5);
- **computed** what replaces Lorentz invariance of psi^dagger psi: nothing
  needs to. There is no Spin(1,3)-invariant Hermitian form on the Weyl
  spinor at all (dimension 0) and every invariant Hermitian form on the Dirac
  spinor is off-diagonal with inertia (2,2). The 4D bilinear stays the
  undressed Lorentz vector psi^dagger sigma-bar^m psi; the dressing sits on
  the internal factor only.

Model note: the family is built as (Weyl spinor of Cl(1,3)) (x) (half-spinor
of Cl(6,4)) with the phase633 Jordan-Wigner Clifford class, not inside the
phase638 Cl(7,7) Fock model; only phase638's Hermitian-inertia routine is
reused. The (8,8) of phase638 is reproduced.

### 4. The Lorentz question

**Frame-independent reading** (internal Spin(6,4) commutes with Spin(1,3)):
phi is 24 Lorentz scalars; every vacuum value is Lorentz invariant; nothing
breaks. **computed** (generators commute) + definitional.

**Tied reading** (the internal fibre is literally N = Sym^2(T*), phase639
conventions). **computed**:

- so(1,3) -> so(N) = so(6,4), h -> -(L^T h + h L), is an injective
  homomorphism; with the observer's involution sigma_u (dim k_u = 21,
  dim p_u = 24) the three induced rotations lie in k_u and the three induced
  **boosts lie in p_u** and are hyperbolic (tr X^2 = +12);
- p_u = 1 + 3 + 3 + 5 + 5 + 7 under so(3)_u; p_u is not a representation of
  the induced so(1,3); the 45 decomposes as 6 + 9 + 30 with zero centraliser;
- the so(1,3)-invariant symmetric forms on N are 2-dimensional (the form and
  trace x trace); on the traceless 9 each is a multiple of a (6,3) form.
  **Proved** from this: no positive-definite invariant form, hence **no point
  of the coset is Lorentz invariant**;
- stabiliser of the observer's point: so(3)_u; all 3 boosts broken; a boosted
  observer's point keeps the conjugate so(3); generic points keep nothing.

Sharper statement (**proved**): what matters is whether the *action* uses the
identification N = Sym^2(T*). If it does, the symmetry is only the diagonal
so(1,3) (the stabiliser of the soldering map in so(1,3) + so(6,4)), and any
vacuum value of phi breaks the boosts: **the mechanism then conflicts with
Lorentz invariance.** If the action never uses that identification, internal
SO(6,4) is a separate symmetry, a Lorentz transformation can be compensated
by an internal one, and the tied reading collapses to the frame-independent
one. The draft's Spin(1,3) x Spin(6,4) notation suggests the second; its
construction of the fibre as a bundle of metrics is the first. Which holds for
the draft's action is **unresolved** here.

**Full so(7,7) / u(64,64) dressing.** **computed**: so(7,7) dressed gives
(84,0) + (147,0), all healthy. But R^(7,7) = T(1,3) + N(6,4) has no
Lorentz-invariant positive form (56 invariant forms with Lorentz on T only,
3 in the tied reading; the T block is always a multiple of the indefinite
metric). So whenever the tangent 4 of the 14 is the tangent space — which
the draft's Dirac operator requires — every point of
SO(7,7)/(SO(7)xSO(7)) breaks boosts. Same for U(64,64)/(U(64)xU(64))
(2 x 64 x 64 = **8192** coset scalars): **proved** from the Dirac-spinor
computation. The dressing must be restricted to directions commuting with
Spin(1,3).

### 5. Is the dressing field in the draft? (half)

Draft, quoted: eq 5.9 `(eps1, w1).(eps2, w2) = (eps1 eps2, Aut(eps2^-1, w1) + w2)`;
eq 6.13 `(eps, w).tau(h) = (eps h, h^-1 w h - h^-1 d_A0 h)`; section 8.2: the
operators involve "conjugation by the gauge group element eps ... living
inside the inhomogeneous gauge group G as a non-linear sigma-field of sorts",
always in the pattern `eps^-1 Phi_i eps` with Phi_i Spin(7,7)-invariant.

- **computed** With eps -> eps h (the draft's gauge action) and P = M_S0:
  M(eps) = eps^dagger P eps = B_S (eps^-1 Theta0 eps) -> h^dagger M h, which is
  the dressed form's transformation law; it is inert under the translation
  part (those do not move eps: **read from eq 5.9**). So the dressed form is
  the draft's own conjugation pattern applied to one more element, Theta0.
- **computed** eps -> k eps with k in K leaves M unchanged; a left boost
  changes it; d(eps^dagger P eps) at the identity has rank 24 with kernel k.
  So eps modulo K carries exactly the 24 coset components (of 45 internal).
- **The reference element is extra structure.** Theta0 (equivalently P) is
  K-invariant but not G-invariant; none of the draft's Phi_i is of this kind.
  (eps, P) modulo K is the same data as the field M alone (**proved**: the
  map eps -> eps^dagger P eps is onto the coset with fibres K eps, tangent
  statement computed, global statement recalled). Changing P is a left
  multiplication of eps, a symmetry of eps^-1 d_A0 eps only for
  A0-parallel elements; a base connection with non-compact holonomy admits no
  parallel P (**inferred**), so on a curved background M is a genuinely new
  field, not a function of the draft's fields.
- **Four-form alternative (phase639).** **computed**: the stabiliser of the
  negative-plane four-form is exactly k; sigma_phi = 1 - 2 T(omega),
  T^a_b = omega^(aJ) omega_(bJ), is quadratic in it, and Theta_phi is its
  Clifford image (linear), at all sampled points. So a K-invariant four-form
  determines theta uniquely and polynomially. Caveat: a general four-form has
  210 components and the orbit has 24; decomposability and unit norm must be
  imposed (**unresolved** how).

### 6. What the mechanism does not fix

(a) u(64,64) beyond the spin algebra: the same dressing exists (8192 scalars)
and breaks boosts unless restricted (item 4).
(b) The dressed kinetic term is a curvature-squared term that has to be
added; phase637's first-order sector does not produce it. A curvature-squared
term for the Lorentz connection itself keeps residue (6,6) (undressed so(1,3)
control): it cannot be dressed without breaking boosts.
(c) Hypercharge / complex structure still needs the five-form, now a problem
inside compact K.
(d) Nothing here selects three families.
(e) At least five free coefficients (four gauge, one coset) where the
undressed theory had one. The coset scalar action is non-polynomial
(**recalled**: not power-counting renormalisable in four dimensions).
(f) Only the quadratic level around the trivial background is analysed.

### 7. Small analogues (end to end, before the so(6,4) run)

so(2,1): dressed (2,0) + (6,0), undressed (2,4). so(2,2) with half-spinor and
fermion term: dressed (4,0) + (12,0), undressed (4,8); density (2,2) -> (4,0);
all invariance checks as for so(6,4). Form counts differ where K is abelian
(adjoint 5, half-spinor 4 for so(2,2)).

## Verdict

In the frame-independent reading every claim of the mechanism holds exactly in
this algebra, at the quadratic level: no wrong-sign gauge or fermion mode, no
potential needed, full non-compact invariance. It fails, or is incomplete, at
three points: (i) it conflicts with Lorentz invariance as soon as the internal
group is tied to the frame, and always for the full so(7,7) or u(64,64);
(ii) it needs a K-invariant reference element (or an independent field M)
that the draft does not contain; (iii) it is not unique and adds free
couplings. It does nothing for the Lorentz-connection kinetic sign, the
complex structure, or the family count.

## Predictions

`predictions_before_run.txt` was written before any code. P1-P12 all held on
the first run. They were derived by hand from standard structure theory, so
agreement checks the code against the reasoning; it is not an independent
surprise. Disclosure: after the first run (144/144) two things were added
without changing any existing check or threshold: the frozen-form jet control
and the coefficient-family check (150/150).

## Limitations

- Transformation laws and positivity are sampled (exact) at finitely many
  group elements; local invariance is sampled at jets.
- Residues are computed at representative covectors; completeness of shells at
  one spatial momentum; extension to all covectors by Lorentz covariance.
- The massive-shell extension of the phase636 criterion is our definition,
  validated on two known cases only.
- Classical, flat background, quadratic order. No statement about the quantum
  theory.
- Whether the draft's action uses the Sym^2 identification is not decided.
- Hermitian-form count on the 16 is obtained as the count of real symmetric
  K-invariant forms on the realification.

## Run

```
cd studies/phase640_coset_dressed_positive_form_completion_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase640_coset_dressed_positive_form_completion_001/Phase640CosetDressedPositiveFormCompletion.csproj
```

About 10 s, one core. Outputs:
`output/coset_dressed_positive_form_completion.json`,
`output/coset_dressed_positive_form_completion_summary.json`.
Linked read-only: phase632 `Core.cs`, phase633 `Exact.cs`, phase635
`Clifford.cs`, phase636 `Exact.cs`, phase638 `Kinetic.cs`, phase639
`Common.cs`.
