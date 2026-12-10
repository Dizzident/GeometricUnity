# Phase657 — can dependence on the fibre coordinates give a net-chiral four-dimensional fermion spectrum?

**Status of this document.** An exploration of one question about the April 2021
draft, under the explicitly listed choices of section 7. It is not the author's
theory, it is not a prediction, and nothing here is compared with any
measurement. Every number is a property of a symmetric space, of its Lie
algebra, or of a flat model operator. `promotedPhysicalMassClaimCount = 0`.
Not wired into the generator, traversal, package or integrity surfaces, and not
registered with the whole-repo text scanners; writes only inside its own
directory.

Labels used on every statement: **[proved]** short argument given here;
**[computed]** exact computation by the program (rationals / Gaussian
rationals); **[literature, read]** statement taken from a source consulted in
this session (listed in section 8, with how it was read); **[recalled,
unconfirmed]** standard statement not confirmed from a source read in this
session; **[inferred]**; **[unresolved]**.

Run:

```
cd studies/phase657_fibre_dependent_chirality_route_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase657_fibre_dependent_chirality_route_audit_001/Phase657FibreDependentChiralityRouteAudit.csproj
```

About 1.5 s; 27/27 checks; 13/13 predictions held; terminal status
`fibre-dependent-chirality-route-audit-complete-no-well-defined-zero-mode-count`.
Outputs: `output/fibre_dependent_chirality_route_audit.json` and
`..._summary.json`. Linked read-only: phase633 `Exact.cs`. Own sources:
`Lie.cs` (symmetric pairs, ranks), `Cliff.cs` (Clifford modules, flat model,
level spaces), `Program.cs`.

## 0. Short answer

1. **Under the draft's own prescription the route is closed.** The draft
   relates fields on the 14-dimensional space to four dimensions by pull-back
   along the section (restriction), not by projecting onto zero modes.
   Restriction keeps every component, so the restricted field has the same
   representation content as the original; jets in the normal directions only
   tensor it with real representations. The content stays self-conjugate and
   the phase656 obstruction applies verbatim. **[proved, given phase656]**
2. **A zero-mode count is not a well-posed question in the draft's setting.**
   The fibre operator is not elliptic **[computed]**, so there is no Fredholm
   index **[recalled, unconfirmed as to theorem number]**; the scalar
   square-integrability criterion fails, rank 3 against rank 1
   **[computed + literature, read]**; there is not even an invariant positive
   norm on spinor sections of the fibre **[proved from computed weights]**; and
   on the flat model the number of normalisable zero modes of a point-like
   profile is 0, 1 or infinite depending on choices the draft does not make
   **[computed]**.
3. The route is therefore closed for what the draft states, and **ill-posed
   rather than answered "no"** for the zero-mode reading. It is not correct to
   say "no normalisable zero mode exists": for one coupling type a unique
   all-direction Gaussian mode with definite chirality does exist in signature
   (6,4); what fails is that it sits inside an infinite-dimensional kernel (or,
   for irrational slope ratios, inside dense point spectrum), so no stable
   finite count exists. **[computed]**
4. The topology of the fibre does not help: it is RP^3 x R^7, with trivial
   tangent bundle; every characteristic class vanishes and no characteristic
   number is defined. **[proved]**

## 1. Topology of the fibre

F = GL(4,R)/O(1,3) is the space of non-degenerate symmetric forms of signature
(1,3) on R^4.

* **Homotopy type [proved].** Fix a Euclidean reference form. A (1,3) form is
  a symmetric matrix with exactly one positive eigenvalue; it is the same as a
  triple (L, a, B): the positive eigenline L in RP^3, the eigenvalue a > 0, and
  a positive-definite form B on the orthogonal complement of L. So F is a
  bundle over RP^3 with fibre R x PosDef(3), contractible of dimension 7, and
  F deformation-retracts onto RP^3 = O(4)/(O(1)xO(3)). **[computed]** inputs:
  the eigenspaces of gl(4,R) under the Cartan involution and the involution
  fixing o(1,3) have dimensions k∩h = 3, k∩q = 3, p∩h = 3, p∩q = 7 (retract
  dimension 3, normal fibre 7).
* **The normal bundle is trivial [proved].** It is R + Sym^2(L-perp). Since
  T(RP^3) = L (x) L-perp is trivial, L-perp = 3L, and Sym^2(3L) = Sym^2(R^3)
  (x) L (x) L is trivial. Hence **F is diffeomorphic to RP^3 x R^7**, and its
  tangent bundle is trivial.
* **Consequences [proved].** Fundamental group Z/2. Orientable (also
  **[computed]**: the isotropy element diag(-1,-1,1,1) has determinant +1 on
  k∩q and on p∩q). Parallelisable, hence spin, with two spin structures
  (H^1 with Z/2 coefficients is Z/2). The positive and negative sub-bundles of
  the fibre metric are each trivial, so F is also space- and time-orientable.
  Euler characteristic 0; compactly supported Euler characteristic 0.
* **Characteristic numbers.** All Stiefel-Whitney and Pontryagin classes
  vanish. No characteristic *number* is defined: F is non-compact and has no
  fundamental class; the Â-class is 1 and there is nothing to integrate it
  over. The compact retract is 3-dimensional, where the Â-genus and the index
  of a Dirac operator vanish identically (odd dimension). **[proved]** What
  remains in odd dimension is a spectral (eta-type) invariant depending on the
  spin structure; it is not an index and counts nothing. **[recalled,
  unconfirmed]**
* **Which directions are time-like [computed].** With
  `G_lambda(X,Y) = tr(XY) - lambda trX trY` on q: negative definite on k∩q
  (the three compact directions, tangent to RP^3), positive definite on the
  traceless part of p∩q (six), and `4(1 - 4 lambda)` on the trace direction.
  Inertia (7,3) for lambda < 1/4, degenerate at 1/4, (6,4) for lambda > 1/4
  (agreeing with phase652). So for lambda > 1/4 the four directions of one
  sign are **the compact RP^3 directions plus the scale**: the fibre has closed
  curves of definite causal type and is not globally hyperbolic in any sense.
  (An overall sign of the fibre metric exchanges the roles; nothing below
  depends on it.)
* **Comparison [computed + proved].** GL(4,R)/O(4): k∩q = 0, p∩q = 10; the
  space of positive-definite forms is contractible (R^10).

## 2. Is a zero-mode count well posed?

* **The symbol [computed].** In Cl(6,4) on a 32-dimensional module,
  `sigma(xi)^2 = Q(xi) 1` exactly; for non-zero null covectors the symbol has
  rank 16, kernel 16. An explicit null vector of G_lambda in q is exhibited
  for every lambda. The fibre Dirac operator is not elliptic. The source read
  for section 3 says the same of the scalar operator: "The Laplacian is not an
  elliptic differential operator if p, q > 0" (Kassel-Kobayashi)
  **[literature, read]**. The draft itself says its choice "ensures the
  existence of hyperbolic PDE dynamics unspoiled by ellipticity" and claims an
  elliptic complex only "in Euclidean signature".
* **Infinite-dimensional solution space on the flat model [proved from the
  computed rank].** For every null covector xi, `u exp(i xi.y)` with
  `sigma(xi) u = 0` solves the fibre equation: a 9-parameter cone of
  covectors with 16 polarisations each.
* **No Fredholm index.** On a closed manifold an operator of this type is
  Fredholm between Sobolev spaces only if elliptic **[recalled, unconfirmed:
  the statement was seen only in search summaries; no theorem text was
  read]**. The fibre is in addition non-compact, where even elliptic operators
  need conditions at infinity.
* **What exists in the literature for indefinite signature.**
  - One time direction: Bär-Strohmaier prove that "the Dirac operator on a
    compact globally hyperbolic Lorentzian spacetime with spacelike Cauchy
    boundary is a Fredholm operator if appropriate boundary conditions are
    imposed", with the same index expression as for Riemannian manifolds with
    boundary **[literature, read: abstract]**. The hypotheses are one time
    direction, global hyperbolicity, compact space-like boundary. None holds
    for the fibre (four time-like directions, three of them compact).
  - Several time directions: Craig-Weinstein show that for the ultrahyperbolic
    equation the Cauchy problem on a codimension-one hypersurface is
    "ill-posed in general" and becomes well posed "under a nonlocal
    constraint"; data on higher-codimension surfaces fail uniqueness
    **[literature, read: extracts]**. So solutions are parametrised by
    constrained data on a hypersurface: an infinite-dimensional space, with no
    counting attached.
  - A generic search for an index theorem for Dirac operators in signature
    (p,q) with q > 1 found nothing **[search result; absence of evidence, not
    a proof of non-existence]**.
  - Square-integrable eigen-sections (discrete series of the symmetric space):
    section 3.
* **No invariant positive norm on spinor sections [proved from computed
  weights].** The isotropy algebra o(1,3) acts on q (10-dimensional) with a
  boost having characteristic polynomial `t^4 (t^2-1)^2 (t^2-4)`
  **[computed]**: three hyperbolic planes with weights 2, 1, 1. On the spinor
  module the boost then has eigenvalues `(±2 ±1 ±1)/2`, which include
  non-zero real numbers. A one-parameter group preserving a positive-definite
  Hermitian form has purely imaginary generator eigenvalues. Hence the spinor
  bundle of the fibre carries no invariant positive-definite Hermitian
  structure; "square-integrable spinor on the fibre" is not an invariant
  notion (the invariant pairing is indefinite). Any L^2 space of spinors on
  the fibre requires an extra choice (a reduction to the maximal compact
  subgroup, i.e. a positive-definite reference metric).
* **What the draft prescribes [read from the text mirror].**
  - Summary item: "Fermions on X^4 are pullbacks ... of unadorned non-chiral
    Dirac spinors ... and 1-form valued spinors ... on Y."
  - Section 11: "The principal means of doing this is via the pull back
    operation. To interpret differential equations governing fields native to
    Y back on X means pulling back not only bundles but so-called Jets or
    Sprays of sections on Y. But, to begin with, we can simply analyze the
    zeroth order of the activity on Y by pulling back bundles".
  - Eq. 4.1: a spinor under observation appears in
    `S(T_x X) (x) S(N_x)`, "Space-Time Spinors" times "'Internal' Quantum
    Numbers".
  - A search of the mirror for zero modes, harmonic sections, normalisability,
    L^2 conditions or any compactifying identification of the fibre finds
    nothing. The draft gives no prescription for fields off the section other
    than "jets".
* **What restriction implies [proved, given phase656].** Pull-back is
  restriction: it is a pointwise isomorphism of the 14-dimensional spinor with
  `S(TX) (x) S(N)`, keeps all components, and commutes with the structure
  group. The content of the restricted field under the Lorentz and internal
  algebras is the content of the full Dirac spinor, which phase656 (verified)
  found self-conjugate. The k-th normal jet adds `Sym^k(N*) (x)` (the same
  content); `Sym^k(N*)` is a real representation, and a self-conjugate
  representation tensored with a real one is self-conjugate. A background that
  depends on the fibre coordinates enters an operator on restricted fields only
  through its value and normal jets at the section, i.e. through constant
  tensors; these break the symmetry to a subalgebra, under which
  self-conjugate content stays self-conjugate. **So under the draft's
  prescription fibre dependence changes nothing: no healthy net-chiral
  spectrum.** The only way out is to replace restriction by a genuine
  normal-mode analysis, which the draft does not do and which the remaining
  sections show is not well defined here.

## 3. Square-integrable modes through harmonic analysis

**The criterion, as read** (F. Kassel, T. Kobayashi, *Spectral analysis on
pseudo-Riemannian locally symmetric spaces*, 2020, section 3; scalar functions:
`L^2(X; M_lambda)` is "the space of square-integrable functions ... satisfying
(M_lambda) in the weak sense", joint eigenfunctions of the invariant
differential operators):

> "Let X = G/H be a semisimple symmetric space. Let j be a maximal semisimple
> abelian subspace in the orthogonal complement of h in g with respect to the
> Killing form ... The dimension of j is called the rank of the symmetric space
> X = G/H. Let K be a maximal compact subgroup of G such that H ∩ K is a
> maximal compact subgroup of H. Assume that G is connected without compact
> factor and that the following rank condition is satisfied:
> (3.2) rank G/H = rank K/(H ∩ K). Then we can take j as a subspace of k."
>
> "Fact 4 (Flensted-Jensen). If the rank condition (3.2) holds, then there
> exists C > 0 such that L^2(X; M_lambda) ≠ {0} for all lambda in Lambda_C."
>
> "The rank condition (3.2) is necessary for Spec_d(X) to be nonempty (see
> Matsuki-Oshima), in which case Fact 4 applies. On the other hand,
> Spec_d(X_Gamma) may be nonempty even if (3.2) fails."

The original papers of Flensted-Jensen (1980) and Matsuki-Ōshima (1984) were
**not** read; the attribution is as given by this source.

**Ranks [computed].** Method: for a subspace V (q, k∩q, or p∩q), the
centraliser in V of a generic rational semisimple element; accepted only if it
is abelian, contains the element, and has a basis of semisimple matrices
(square-free part of the characteristic polynomial annihilates the matrix),
for three independent draws. An abelian centraliser of one of its own elements
is maximal abelian. That all such subspaces of q have the same dimension is
**[recalled, unconfirmed]**; the program's draws agree in every case.

| space | rank G/H | rank K/(K∩H) | condition (3.2) |
|---|---|---|---|
| SL(2,R)/SO(1,1) (control) | 1 | 1 | met |
| SL(2,R)/SO(2) (control) | 1 | 0 | not met |
| SO(p,q)/SO(p-1,q), (p,q) = (2,1), (2,2), (3,1), (3,2) (controls) | 1 | 1 | met |
| SO(1,q)/SO(q), q = 2, 3 (controls) | 1 | 0 | not met |
| SL(n,R)/SO(p,q), n = 3, 4, 5, all p >= q (controls) | n-1 | q = min(p,q) | not met |
| **SL(4,R)/SO(1,3)** | **3** | **1** | **not met** |
| **GL(4,R)/O(1,3)** | **4** | **1** | **not met** |

All controls agree with the standard answers (recalled: one-sheeted
hyperboloid has discrete series, hyperbolic plane has none, hyperboloids have
them iff the compact factor is at least a circle).

Independent witnesses for the fibre **[computed]**: the traceless diagonal
matrices are a 3-dimensional abelian subspace of p∩q equal to its own
centraliser in q (a Cartan subspace with no compact part at all); in k∩q the
three basis brackets are linearly independent, so k∩q contains no abelian
plane.

**Conclusions.**

* Scalar functions on SL(4,R)/SO(1,3): no discrete series; no
  square-integrable joint eigenfunction for any eigenvalue.
  **[literature, read + computed ranks]**
* The centre **[proved]**: GL(4,R)/O(1,3) is isometric to a line times
  SL(4,R)/SO(1,3) (the trace direction is orthogonal to the rest, of constant
  norm `4(1-4 lambda)`, and the curvature vanishes on it — phase652). The
  scale derivative is an invariant operator; it has no square-integrable
  eigenfunction on a line. So the centre contributes continuous spectrum only,
  unless something confines the scale direction. The criterion is stated for
  semisimple G; applying it to the reductive group through this product
  decomposition is **[inferred]**.
* Transfer to spinor sections: **[unresolved]**. The source read covers scalar
  functions only. No source covering sections of bundles induced from a
  non-unitary representation of a non-compact isotropy group was read. By the
  weight computation of section 2 the spinor bundle has no invariant positive
  norm, so the question "L^2 spinor zero modes" is not even invariantly
  posed; the scalar result transfers only as a strong indication
  **[inferred]**.
* Even where the rank condition holds, the L^2 eigenspaces are
  infinite-dimensional representations, not finite sets of modes. For the
  Riemannian case the source read states that when the Dirac operator has
  point spectrum, its kernel "is irreducible as a G-module and isomorphic to
  the discrete series representation" (Goette-Semmelmann)
  **[literature, read: extracts]**. A finite count would need a further
  quotient or a formal-dimension convention.
* Positive-definite comparator: "On a noncompact symmetric space G/K with
  rk(G) > rk(K), the point spectrum of the Dirac operator D is empty"
  (Goette-Semmelmann) **[literature, read: extracts]**; for SL(4,R)/SO(4) the
  ranks are 3 and 2 **[computed]**. So even with a positive-definite invariant
  fibre metric (elliptic operator) there are no square-integrable harmonic
  spinors on the fibre. A positive-definite reference metric alone would not
  reopen the route.

## 4. Fibre-dependent backgrounds: the localisation alternative

Flat model on R^{p,q}, coordinates y_k, metric signs s_k (+1 on the p
"space-like" directions, -1 on the q "time-like" ones):

`D = sum_k ( gamma_k d_k + mu c_k y_k Gamma_k )`, `gamma_k^2 = s_k`,
`Gamma_k^2 = t_k`, all 2d generators anticommuting. `Sigma_k = gamma_k Gamma_k`
are commuting and diagonal in the basis used.

**Square [computed; complete proof for d <= 4, sampled for d = 10; Clifford
relations checked in full in every case].**

`D^2 = sum_k ( s_k d_k^2 + t_k mu^2 c_k^2 y_k^2 + mu c_k Sigma_k )`,
`Sigma_k^2 = -s_k t_k =: tau_k`.

**Per direction [proved; series recurrence computed].** On an eigenvector of
`Sigma_k` with eigenvalue eps: `f' + mu c_k s_k eps y f = 0`,
`f = exp(-mu c_k s_k eps y^2/2)`.

* tau_k = +1 (eps = ±1): a Gaussian for exactly one sign of eps, i.e. one
  chirality under Sigma_k; the square in that direction is
  `s_k (d^2 - mu^2 c^2 y^2) + ...`, an ordinary oscillator **times the metric
  sign**.
* tau_k = -1 (eps = ±i): `exp(∓ i mu c y^2/2)`, modulus one for both: no
  normalisable solution; the square is `s_k (d^2 + mu^2 c^2 y^2) + ...`, an
  inverted oscillator.

Three coupling types, by the signs t_k:

| coupling | t_k | tau_k | meaning |
|---|---|---|---|
| uniform | -1 for all k | s_k | profile coupled through a definite set of matrices |
| matched | -s_k | +1 for all k | profile coupled through matrices of the opposite signature |
| reversed | +s_k | -1 for all k | wrong reality type; nothing localises |

**Single profile along one space-like normal [proved + computed].** One
direction is localised with definite chirality under gamma_n; the other nine
transverse directions stay non-compact. The mode is a field on a
13-dimensional wall, and a 13-dimensional space has no chirality: the volume
element of 13 anticommuting generators is central **[computed]**. Along a
time-like normal nothing localises for the scalar or uniform coupling.

**Point-like profile: counts of normalisable zero modes [computed].**

| signature | uniform | matched, equal slopes | reversed |
|---|---|---|---|
| (2,0) | 1, chirality ±1 | 1, chirality ±1 | 0 |
| (2,1) | 0 | infinite: 1, 5, 13, 25, 41, ... | 0 |
| (2,2) | 0 | infinite: 1, 9, 41, 113, ... | 0 |
| (6,4) | 0 | infinite: 1, 49, 1201, ... | 0 |
| (10,0) comparator | 1, chirality ±1 | 1, chirality ±1 | 0 |

(Sequences: cumulative dimension of the square-integrable kernel by level
height. "1 mode" means one per irreducible module of the 2d generators.)

How the matched column is obtained **[computed, exact]**. With
`L = d + w y`, `R = d - w y`, `w = mu |c_k|`, and `phi_N = R^N exp(-w y^2/2)`
one has `L phi_N = -2 w N phi_{N-1}`; the operator preserves finite-dimensional
level spaces labelled by n in N^d, and on each

`D^2 = -2 mu sum_k s_k |c_k| n_k`.

In definite signature only n = 0 is null: one mode. In indefinite signature
every n with `sum_space |c| n = sum_time |c| n` is null. The program builds D
on each null level exactly and finds: the kernel is exactly half the level
(except the ground level, kernel 1), split **evenly** between the two
chiralities. Every low-level kernel vector was also written out as a
polynomial times a Gaussian and checked against the differential operator
itself. Hence:

* the unique all-direction Gaussian mode exists in every signature, including
  (6,4) (checked against all 1024 constant spinors), with chirality
  `prod_k sign(s_k c_k mu)`;
* in indefinite signature it lies in an infinite-dimensional kernel; the net
  chirality is "infinity minus infinity" as a count, and ±1 only if one
  *chooses* to grade by level and cancel level by level;
* `D^2` is unbounded in both directions with every eigenvalue infinitely
  degenerate (equal slopes): there is no gap around zero.

**The count is not stable [computed + proved].** With slopes 2, 2 (space) and
3 (time) in (2,1) the cumulative kernel is 1, 1, 1, 13, 13, 13, 37: null
levels need `2(n_1+n_2) = 3 n_3`. For an irrational slope ratio only the
ground level is null (immediate from the level formula; not computable in
rational arithmetic), so the kernel is 1-dimensional, but the eigenvalues of
`D^2` are then dense around 0. An arbitrarily small change of the profile
moves the kernel dimension between 1 and infinity. That is the failure of the
Fredholm property seen concretely; a deformation-invariant index does not
exist for this operator.

**Uniform coupling in indefinite signature.** No product solution is
normalisable **[computed]**. That the full L^2 kernel is empty follows if the
inverted oscillator has purely continuous spectrum **[recalled, unconfirmed:
seen in search summaries only]**.

**Correction to the expectation in the task statement.** "Time-like directions
give inverted oscillators" holds for the uniform coupling only. For the
matched coupling each time-like direction is an ordinary oscillator entering
`D^2` with the opposite sign; the obstruction there is infinite degeneracy,
not absence.

## 5. Conclusion

* **(i) closed, for the draft as written.** Structural fact: *the draft passes
  from Y to X by restriction, and restriction (with any finite jet) preserves
  the self-conjugate representation content, so no fibre-dependent background
  can make the restricted spectrum net chiral.* Status: **proved**, given
  phase656's verified statement about the content.
* **(iii) undetermined as a zero-mode count, because the question is ill-posed
  there, not because a count came out zero.** The fibre operator is
  non-elliptic **[computed]**; no index theory covering signature (6,4) was
  found **[search]**; the scalar discrete-series condition fails 3 against 1
  **[computed + literature, read]**; no invariant L^2 norm on fibre spinors
  exists **[proved from computed weights]**; the flat model gives 0, 1 or
  infinitely many normalisable modes according to the coupling type and the
  arithmetic of the slopes **[computed]**. The draft supplies none of the
  missing choices.
* It is **not** option (ii): no specific well-defined open form was found.
  The nearest thing — a level-graded net chirality ±1 for the matched point
  profile — is a regularisation choice, not a count, and comes with a
  spectrum unbounded in both directions.

**What additional structure, absent from the draft, would make a count
meaningful.**

1. A positive-definite reference metric on the fibre (a reduction of the
   fibre's structure group to its maximal compact subgroup), to make the
   transverse operator elliptic and to define an L^2 norm on spinors.
   Phase640 is reported to have found that the same kind of reference element
   is needed for positivity elsewhere and is absent from the draft (as stated
   in this study's brief; phase640 was not re-read here). **By itself this is not enough**:
   the cited unequal-rank statement gives no L^2 harmonic spinors on
   SL(4,R)/SO(4).
2. In addition, a confining background with an isolated zero in the fibre (a
   point-like profile). The definite 10-dimensional flat comparator then gives
   exactly one mode of definite chirality **[computed]**. The draft specifies
   no such background, and it would single out a point of the fibre, i.e. a
   preferred metric at each point of X, beyond the section.
3. Or a compactifying identification of the fibre (a discrete group acting on
   it). The source read notes that discrete spectrum "may be nonempty even if
   (3.2) fails" on quotients. Nothing of the kind is in the draft, and the
   operator would remain non-elliptic.
4. Or boundary/asymptotic conditions of the kind used in the one-time index
   theory, for four time-like directions; no such theory was found.

## 6. Honesty section

* **Rests on literature actually read:** the rank criterion and its necessity
  (one survey article, read as text; the original papers not read); the
  one-time index theorem (abstract only); the multiple-time Cauchy problem
  (extracts); the Riemannian point-spectrum statements (extracts). Three of
  the four were read through an automated page reader that returns extracts
  and summaries; quotations from those are as returned by that reader and
  could not be checked against the full text.
* **Recalled, unconfirmed:** Fredholm implies elliptic on closed manifolds;
  spectrum of the inverted oscillator; equal dimension of all Cartan subspaces
  of q; the eta-type invariant remark; the standard answers used for the
  controls.
* **Own computation:** eigenspace dimensions, signs and inertia of the fibre
  metric, isotropy characters, boost weights, the Cl(6,4) symbol and its
  ranks, all ranks in the table, the Clifford relations, the square identity,
  per-direction solutions, level structure and kernel counts.
* **Proved here by short arguments (not machine-checked):** the
  diffeomorphism with RP^3 x R^7 and its consequences; the absence of an
  invariant positive Hermitian form on spinors; the restriction argument;
  the flat line factor.
* **Inferred:** applying the semisimple criterion to the reductive group via
  the product with a line; the bearing of the scalar criterion on spinors.
* **Limits of the flat model.** It is local: R^{6,4} with a linear profile is
  the tangent approximation at a point of the fibre. It does not see the
  curvature (sectional curvatures unbounded of both signs, phase652), the
  compact time-like RP^3 directions, the two spin structures, or the behaviour
  at infinity. It can support: the per-direction mechanism, the dependence on
  coupling type, and the instability of the count. It cannot support any
  statement about the actual kernel on the curved fibre, in either direction.
  In particular the compactness of three of the four time-like directions
  would discretise their spectrum; whether that removes or reorganises the
  infinite degeneracy was not examined. **[unresolved]**
* The symbol and solution-space statements of section 2 are exact at a point
  and on the flat model; the claim that the curved-fibre solution space is
  infinite-dimensional is **[inferred]** from them and from the cited
  multiple-time analysis of the scalar flat equation.
* The search for index theory in signature (6,4) was a handful of generic
  queries. A negative search is weak evidence.
* Not independently verified.

## 7. Choices made here

1. Fibre metric family `G_lambda` of phase652, lambda > 1/4, with the sign
   convention in which the six traceless non-compact directions are positive.
2. "Fibre Dirac operator" means the Dirac operator of the fibre's own
   pseudo-Riemannian metric; the draft's actual fermion operator on Y (its
   eq. 9.16) mixes base and fibre and includes the one-form spinor; only its
   principal symbol type is used.
3. The flat model's second set of matrices `Gamma_k` stands for whatever the
   background couples through; three sign patterns were examined, none taken
   from the draft.
4. Linear profiles only; one module of the 2d generators; mu > 0.
5. "Normalisable" means square-integrable in the positive norm of the chosen
   basis — exactly the non-invariant choice section 2 says is needed.
6. Discrete series taken in the sense of the source read (scalar, joint
   eigenfunctions of the invariant operators).
7. The self-conjugacy of the content is taken from phase656 and its
   independent verification, not recomputed.

## 8. Sources consulted

Read in this session:

* F. Kassel, T. Kobayashi, "Spectral analysis on pseudo-Riemannian locally
  symmetric spaces", Proc. Japan Acad. 96, Ser. A (2020). Text extracted from
  the PDF and read directly (sections 1-4).
* C. Bär, A. Strohmaier, "An index theorem for Lorentzian manifolds with
  compact spacelike Cauchy boundary", Amer. J. Math. 141 (2019). Abstract,
  through an automated page reader.
* W. Craig, S. Weinstein, "On determinism and well-posedness in multiple time
  dimensions", Proc. R. Soc. A 465 (2009). Extracts, through an automated page
  reader.
* S. Goette, U. Semmelmann, "The point spectrum of the Dirac operator on
  noncompact symmetric spaces", Proc. Amer. Math. Soc. 130 (2002). Extracts,
  through an automated page reader.
* The draft's text mirror (sections 3, 4, 11, 12 and the summary).

Named but not read: M. Flensted-Jensen, "Discrete series for semisimple
symmetric spaces", Ann. of Math. 111 (1980); T. Matsuki, T. Ōshima, "A
description of discrete series for semisimple symmetric spaces" (1984);
S. Mehdi, R. Zierau, "Harmonic spinors on semisimple symmetric spaces",
J. Funct. Anal. 198 (2003) (title seen in a search listing only; contents
unknown — it may bear directly on the unresolved spinor transfer).

## 9. Predictions and failures

`predictions_before_run.txt` was written before any code was compiled. 13/13
held, including P13 (the route is closed as a well-defined count, not by
uniform absence of modes; the inverted-oscillator picture holds for the
uniform coupling only).

Failures before the final run:

1. First run: 24/25 checks. The control SO(2,1)/SO(1,1) reported the right
   ranks (1 and 1) but failed certification: one of the three random elements
   of q was a null vector of the hyperbolic plane, hence nilpotent, not
   semisimple. The check was right to refuse. Fix: non-semisimple draws are
   skipped and counted (the rank is defined through semisimple elements); the
   output records one skipped draw for that space and none elsewhere.
2. No other failure. Two checks (unequal rank of the definite comparator; the
   definite 10-dimensional flat comparator) were added after the first run.
