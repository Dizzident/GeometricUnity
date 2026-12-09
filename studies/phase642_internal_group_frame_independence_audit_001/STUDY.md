# Phase642: internal group frame independence audit

Source analysis of the April 2021 draft plus exact Lie-algebra computations,
answering one question: **does the internal Spin(6,4) of the normal fibre act
independently of the spacetime tangent frame, or is the fibre soldered to
Sym^2(T*X) so that a Lorentz transformation of the frame necessarily acts on
it through the induced representation?** Asked twice: for the draft as
written, and for our completion (phases 637, 640, 641).

No measured quantity is used or predicted. `promotedPhysicalMassClaimCount = 0`.
Exact rational arithmetic only. Not wired into the generator, traversal,
package or integrity surfaces.

Evidence classes: **(S)** the source says it (quoted, mirror line numbers);
**(P)** proved here, argument given; **(C)** computed exactly in `Program.cs`;
**(L)** recalled standard fact; **(I)** inference; **(U)** unresolved.

Mirror: `docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt`.
The draft's Hebrew letter for the observation map is written `[gimel]`, the
Levi-Civita connection symbol `[aleph]`, the translation field `[varpi]`.
Model names inside quotations are replaced by `[model name]`; nothing else is
altered.

## 0. Short answer

**The draft.** Both structures are present, at different places, and the
draft does not notice that they pull against each other.

- The *gauge group* is the full automorphism group of a U(64,64) bundle and
  the *varied fields* are arbitrary. Formally the internal Spin(6,4) is a
  subgroup of that gauge group and acts independently of anything on X. (S)
- The *bundle* is not arbitrary: it is associated to the frame bundle of the
  chimeric bundle, which is built from the tangent bundle of X. (S)
- The *distinguished connection* A0, which enters the action explicitly, is
  the Levi-Civita connection of a metric on Y built from the bundle-of-metrics
  structure. It carries the soldering. (S) + (P) + (C): along the fibre its
  curvature is the induced so(1,3) inside so(6,4), whose centraliser in
  so(6,4) is **zero**; under the literal reading of the horizontal metric its
  tangent-normal block along the observed section **is** the soldering tensor
  (times -1/2), already for a flat metric on X.
- The soldering never appears as an explicit tensor in an operator. The
  contraction elements Phi_i are Spin(7,7) invariants; the fibre metric is
  used to fix the signature and to build the metric on Y. (S)
- Local Lorentz transformations of X are not a separate symmetry: there is no
  frame field on X; Spin(1,3) appears only as a factor of the structure group
  after observation. (S)

So: independent as a gauge redundancy, soldered through the background.
Which one governs the physics is decided by whether A0 is kept as written.

**The dichotomy (C).** Stabiliser of the soldering tensor in so(1,3)+so(6,4):
the diagonal so(1,3), dimension 6, internal part 0. Centraliser of the
induced Lorentz algebra in so(6,4): 0. Centraliser of the diagonal Lorentz
algebra in so(7,7): 0; of the tangent-only Lorentz algebra: 45.

- soldering used => no internal symmetry at all; a 12-dimensional internal
  gauge algebra has no room; any compact reduction breaks boosts;
- soldering not used => so(1,3)+so(6,4), internal factor Lorentz-inert,
  phase640's mechanism is Lorentz-safe;
- only the trace line used => so(1,3)+so(6,3); Lorentz-safe; but the
  12-dimensional algebra is cut to 9.

**Our completion.** Every structure it uses (frame, tangent/normal volume
elements, coset form, five-form) is stabilised by the full split algebra or
by a subalgebra containing all of so(1,3). None uses the soldering. (C) It is
Lorentz-invariant **provided the normal bundle is treated as an abstract
(6,4) bundle with its own connection that merely happens to be isomorphic to
Sym^2(T*X)**. That is a departure from the draft's distinguished connection.

## 1. Source analysis

### 1.1 The space Y and its vertical bundle

(S) 794-797: "EINSTEINIAN: The manifold Y = Met(X) is the bundle of
point-wise metric tensors over X and the maps [iota] = g under scrutiny are
sections of this bundle".

(S) 807-810: "Note that in this case, Y doesn't usually have a pre-existing
metric. Instead the choice of a section [iota] of the metric bundle induces a
metric on Y in the portion of Y that lies above U".

(S) 893-894: "the total space Y carries a vertical sub-bundle V ⊂ T(Y) as the
subspace of vectors pointing along the fibers of Y over X."

(S) 899-907: "let two symmetric two tensors A, B ∈ T_y^V(X) represent a
random choice of two elements in the vertical tangent space [...] the
Frobenius inner product is defined by the double contraction against the
metric represented by the point y [...] <A, B>_y = Tr_y(A^T · B)".

(S) 888-892: "H* = π*(T*(X)) [...] which at the point g ∈ Y carries an
induced metric g [...] as the pull back of the push-forward metric."

(P) The vertical space at y over x is Sym^2(T*_x X), canonically: Y is an
open subset of the vector bundle Sym^2(T*X). The identification
V_y = Sym^2(H*_y) -- the soldering tensor sigma -- is therefore part of the
definition of Y. It is not a choice and not a field.

(S) Use of the fibre metric for the signature only, 1070-1087: "This
recognition, forces a (3, 6) signature on the space of traceless symmetric
two tensors which, when combined with the trace portion seen as either a
(0, 1) or (1, 0) space, can become either a (3, 7) or the (4, 6) metric
[...] we will assume that the metric on Y is split with signature (7, 7)".

### 1.2 The chimeric bundle and the maps to TY

(S) 929-932: "We now define two metric bundles [...] C(Y) = C = V ⊕ H*,
C*(Y) = C* = V* ⊕ H".

(S) 954-958: "Because the fibers at a point g ∈ Y impart metrics to to the
vertical V_g and horizontal sub-bundles H*_g, taking those sub-spaces to be
orthogonal to each other allows for two different choices of metric to be
inherited by their direct sum according to choices of sign."

(S) 1005-1018: "When a metric is chosen below on X compatibly with V and H,
the Chimeric bundle and Tangent are given a natural isomorphism via the
Levi-Civita connection [...] telling us how the Horizontal bundle H maps into
TY."

(S) 1060-1065: "most possible metric on Y are never in play. The subset of
metrics that we are considering are incredibly tightly constrained and are
equivalent to the space of connections that can arrise on X as Levi-Civita
connections, as opposed to the space of all metrics over Y."

(S) 2940-2945 (section 12.3): "In this work we have not been considering
unrestricted metrics on Y. In fact, almost all of the 'metric' information is
built into the construction of Y".

### 1.3 The principal bundle, gauge group and fields

(S) 1204-1208: "P_H = P_Fr~(C^{7,7}) ×_{ρD} H [...] where P_Fr~(C^{7,7}) is
the double cover of the frame bundle of the Chimeric bundle."

(S) 1230-1232: "while it looks geometric in nature due to the presence of
Spin groups and representations, it is in fact purely Topological as no
metric has been chosen."

(S) 1586-1594: "H = Γ∞(P_H ×_Ad H) (5.3) where the space of connections for
P_H, A = Conn(P_H) (5.4) is an affine space modeled on the right H-module
N = Ω^1(Y, ad(P_H)) (5.5)".

(S) 1534-1540: "There is a single primary field [gimel] native to X which is
a section of the metric bundle Y(X) as well as a derived field [aleph]
representing the Levi-Civita connection across all bundles on which it is
induced from the metric [gimel]. [...] There is a single unified field ω
native to Y."

(S) 1760-1771: "In our case, we begin with a metric [gimel], which determines
a connection [aleph] on the bundle TX. At that point, the connection [aleph]
determines a metric g_[aleph] on TY given the metric data already present on
the horizontal and vertical tangent sub-bundles H_Y and V_Y. This, in turn,
determines a Levi-Civita connection [...] which, by abuse of notation, we
will consider as determining a spin connection on the structure bundle P_H of
Dirac spinors over Y."

**(a) Structure group and bundle.** Structure group H = U(64,64), containing
Spin(7,7) through the Dirac representation (S 1197-1201). The bundle is
**associated to the frame bundle of C = V ⊕ H***, and both summands are
natural bundles of X pulled back to Y, so its transition functions are
induced from GL(4,R) acting on R^4 ⊕ Sym^2(R^4) (I, from 1.1 and 1.2). It is
not an arbitrary Spin(7,7) or U(64,64) bundle. (L) This restricts the
isomorphism class of the bundle, not its gauge group: (5.3) takes all
sections of the Ad bundle.

**(b) Connections.** The varied fields are arbitrary: ω = (ε, [varpi]) in
G = H ⋉ N, with [varpi] any ad-valued one-form (S 1540-1552, 1619-1622). They
are not constrained to be induced from metric data. But the action is not a
function of A = A0 + [varpi] alone: it contains the fixed A0 through
T = [varpi] − ε^-1 d_A0 ε (S 1970), B = A0·ε, and the curvature of A0
(S 2196-2198: "R [...] is the Spinor bundle's Riemannian curvature induced
from the Levi-Civita connection."). The action is declared a function on
G × MET(X^{1,3}) (S 2117).

**(c) Where the geometry of Sym^2 enters.**

1. the signature (6,4) of the fibre form (S 1070-1087) -- form only;
2. the transition functions of the bundle -- (I) from (a);
3. the metric g_[aleph] on TY and with it A0, its curvature, and the Hodge
   star on Y (S 1760-1771, 2172-2198) -- **this is where the soldering
   enters the action** (section 2 below);
4. it does **not** enter the contraction operators: (S) 2073-2077
   "Definition 8.1 Let {Φ_i} be a basis for the invariant subspaces of
   [Λ^i(R^{7,7}) ⊗ u(64,64)]^{Spin(7,7)}". These are invariants of the full
   Spin(7,7); they use the 14-dimensional identification of form indices with
   the chimeric fibre, not the 4-to-10 soldering;
5. it does not enter the structure-group discussion of section 4, which only
   uses Spin(1,3) × Spin(6,4) (S 1411-1435).

**(d) Pull-back.** (S) 1259-1263: "When it pulls back the Tangent Bundle TY
as an embedding, it splits via: [iota]*(TY) = TU ⊕ N_ι [...] where N_ι is
the normal bundle of the observation." (S) 1291-1293: "Isomorphism generator:
C = C* = TY = T*Y, V = V* = N_ι = N_ι*, H = H* = TX = T*X". (S) 1308-1315:
a topological spinor "will appear as" an element of S(T_xX) ⊗ S(N), the
second factor labelled "'Internal' Quantum Numbers". (S) 2849: the piece
Λ^1(TX) ⊗ Λ^2(N) of the pulled-back field is labelled "Spin(6,4) [...] Gauge
Potentials". So after observation the vertical directions are treated as a
normal bundle with a (6,4) form and Λ^2(N) as an internal gauge algebra --
the abstract-bundle treatment. How derivatives in the normal directions are
handled is left open: (S) 2516-2518 "means pulling back not only bundles but
so-called Jets or Sprays of sections on Y". (U)

**(e) Local Lorentz transformations.** X carries only the metric [gimel]; no
frame field on X appears anywhere. Spin(1,3) occurs as a factor of the
structure group after observation: (S) 1411-1418 "Starting from
Spin(1,3) × Spin(6,4) [...] Spin(1,3) × Spin(6,3) × Spin(0,1) −→
Spin(1,3) × Spin(6,4) −→ Spin(7,7)" with braces "Space-Time", "Traceless",
"Trace", "Horizontal", "Vertical", "Chimeric". Local Lorentz transformations
are therefore a **subgroup of the H gauge transformations**, not a separate
symmetry. The geometric symmetry of the construction is Diff(X) acting
naturally on Y. (P) A diffeomorphism fixing x with differential L acts on the
fibre over x by congruence, hence on V = Sym^2(T*) through the induced
representation: the isotropy of the natural symmetry is the *diagonal*
so(1,3).

### 1.4 What the draft says about internal symmetry

(S) 1696: "In a theory such as GU, there is no internal symmetry."

(S) 1317-1321: "While the topological spinor under observation is not
generated by any algebraic auxiliary data unconnected to X, it is quite
likely to appear as if it contains auxiliary internal quantum numbers if the
observer is unaware of the Observerse structure".

(S) 2581-2582: "We have had to restrict ourselves to a world without
auxiliary internal quantum numbers as essentially everything has been
generated endogenously from X^4."

(S) 3358-3359: "with structure bundle P_H for H a real form of U, with no
internal symmetry groups."

(S) 420-422 (the advantage the draft wants to keep): "the freedom to choose
the internal symmetries of a physical theory without being confined to
symmetries tied to the tangent bundle of Space-time."

## 2. The soldering inside the distinguished connection

Flat metric on X, Cartesian coordinates x^m; fibre coordinate h (a symmetric
matrix); the horizontal distribution of the induced connection is d/dx^m at
fixed components of h.

**Reading A (literal: 890, 954-955 -- the horizontal metric at the point h is
h itself).** g_[aleph] = h_mn dx^m dx^n + <dh,dh>_h. It does not depend on x,
the blocks are orthogonal, and d/dh_l (h_mn) = (E_l)_mn. Koszul formula (P):

    Gamma_{mn,l} = -(1/2) d/dh_l (h_mn) = -(1/2) (E_l)_mn,
    Gamma_{mn,r} = 0,  Gamma_{m l,l'} = 0.

So the pulled-back connection along the section is omega_m = X_m with only a
tangent-normal block, and the second fundamental form of the observed section
is

    <II(X,Z), U> = -(1/2) U(X,Z)      (U a vertical vector = a symmetric form).

**II is the inverse soldering tensor times -1/2.** The section of a flat
metric is not totally geodesic in Y. (C) stabiliser of II in
so(1,3)+so(6,4): 6, the diagonal; centraliser of the four X_m in so(7,7): 0;
the X_m generate all of so(7,7) (91; this was a guess in the predictions
file and held); [X_m,X_n] has rank 6 and lies in the so(1,3)+so(6,4) block,
so the pulled-back background has non-zero constant curvature there.

**Reading B (horizontal metric = pull-back of the chosen metric on X,
constant along the fibre).** Then for flat X the metric on Y is a product,
the section is totally geodesic and the tangent-normal block vanishes. The
soldering survives in the fibre part: (C) at the point g the fibre is
GL(4)/O(1,3) with p = g-symmetric matrices, [p,p] spans so(1,3) (rank 6) and
acts on p = Sym^2(T*) exactly through the induced representation; (L) the
curvature of the invariant metric of a symmetric space is given by these
brackets. So the curvature of A0 in fibre directions takes values in
iota(so(1,3)) ⊂ so(6,4), and (C) the centraliser of that algebra in so(6,4)
is 0. On a curved X the normal-bundle connection along the section is the
connection induced from the Levi-Civita connection (S 1534-1537: "across all
bundles on which it is induced"), i.e. iota of the spin connection (I).

**Consequence for the draft's symmetry (I).** The gauge transformations act
on ε by right multiplication (S 1850: "(ε,[varpi])·τ(h) = (ε·h, ...)"), so
no non-trivial gauge transformation fixes any configuration: as an *unbroken*
symmetry of a solution only (i) natural transformations and (ii) constant
elements k commuting with A0 (left multiplication of ε, compensated on the
right) can survive. By the computations above the so(6,4) part of (ii) is
zero-dimensional in both readings. In the draft as written the internal
Spin(6,4) is therefore a compensated (non-linearly realised) redundancy, not
an unbroken internal symmetry -- which is what line 1696 says in words.
Limits of this inference: the draft's sign conventions in section 6 are
inconsistent by its own account (S 1808-1811), the 4D reduction is not
specified (1.3 (d)), and nothing here is a statement about the quantum
theory.

## 3. Exact algebra (all (C); 20/20 checks)

Conventions: T = R^(1,3), g = diag(+,-,-,-); N = Sym^2(T*) in the coordinate
basis h_ab (a <= b); <h,k> = tr(g^-1 h g^-1 k) - (1/2) tr(g^-1 h) tr(g^-1 k),
inertia (6,4); iota(L)h = -(L^T h + h L); sigma = the identification of an
abstract (6,4) space with Sym^2(T*), a tensor in N* ⊗ T* ⊗ T*. Observer
involution as in phase640.

| object | ambient algebra | stabiliser / centraliser |
|---|---|---|
| elements of gl(4) preserving the fibre form | gl(4) | 6 = so(1,3); up to scale 7 |
| iota(so(1,3)) | so(6,4) | dim 6 = 3 compact (rotations) + 3 non-compact (boosts) |
| centraliser of iota(so(1,3)) | so(6,4) | **0** |
| commutant of iota(so(1,3)) | gl(10) | 2 (identity, trace projector); no complex structure |
| so(6,4) under iota(so(1,3)) | -- | 6 + 9 + 30, no invariant |
| soldering sigma | so(1,3)+so(6,4) (51) | **6, the diagonal; internal part 0** |
| sigma | gl(4)+gl(10) | 16 (graph of gl(4)) |
| the two forms alone | gl(4)+gl(10) | 51 = so(1,3)+so(6,4) |
| trace line (norm -4, complement (6,3)) | so(1,3)+so(6,4) | 42 = so(1,3)+so(6,3) |
| trace part of sigma only | so(1,3)+so(6,4) | 42 |
| traceless part of sigma only | so(1,3)+so(6,4) | 6 |
| Lorentz on T only | so(7,7) | centraliser 45 = so(6,4) |
| Lorentz diagonal on T + Sym^2(T*) | so(7,7) | centraliser **0** |

Standard Model algebra, meaning the 12-dimensional
{X in so(6)+so(4): [X,J] = 0, tr(JX) = 0} of phase633/639 on an abstract
R^(6,4):

- it fixes **no** vector of the 10, so it lies in the stabiliser of no
  non-null line, wherever the line sits (P from C);
- negative line in the reference 4-plane: stabiliser so(6,3) (36), compact
  part so(6)+so(3) (18), intersection with the 12: **9** (derived algebra 8:
  su(3) plus one abelian generator; the su(2) factor is not inside);
- positive line: so(5,4), compact part 16, intersection 7; negative line
  tilted by a boost: intersection 4;
- the centraliser of the induced Lorentz algebra has dimension 0 < 12: the
  algebra cannot fit there.

**Dichotomy.** If sigma (or anything equivalent to it: II, the traceless
part of sigma, a connection of the form iota(spin connection)) enters the
action as a fixed structure, the symmetry of the tangent-plus-fibre data is
the diagonal so(1,3) and nothing else; there is no room for the Standard
Model algebra as an internal gauge symmetry of the normal bundle, and (phase
640, reproduced: stabiliser of a coset point 3) every compact reduction
breaks all boosts. If sigma is not used, the internal so(6,4) is the
centraliser of the Lorentz algebra and phase640's mechanism is Lorentz-safe.

Soldered reading, five-forms: the space of Lorentz-invariant five-forms on
N is 2-dimensional (stabilisers in so(6,4): 6, 6, 6). None is of the
Re(Omega_J) type, because the stabiliser of such a form commutes with J and
no invariant complex structure exists (P from C). So in the soldered reading
phase641's order parameter also breaks Lorentz invariance.

## 4. The draft's Standard Model claim (section 4.1-4.2, 11.4)

(S) 1392-1402: "Given any normal bundle that is even dimensional [...]
suggests seeking a complex structure through reduction of structure group to
U(3,2) ⊂ Spin(6,4). Conversely, given the non-compact nature of Spin(6,4) it
is natural to wonder whether the structure group breaking to a maximal
compact subgroup with better stability behavior is advantaged."

(S) 2813-2821: reductions "First: to a splitting of T*Y to T*X together with
the normal bundle [...] Second to a Maximal Compact Subgroup of structure
group of the Normal bundle [...] Lastly to a complex structure on the Normal
bundle".

For these reductions to give an internal gauge group while local Lorentz
invariance is kept, the draft must be assuming all of the following:

1. Spin(6,4) acts on the normal fibre **without** acting on the tangent
   frame, i.e. the normal bundle enters only as a rank-10 bundle with a (6,4)
   form (item (d) above is written this way);
2. the reducing data (a positive form, a complex structure) are sections of
   bundles associated to P_H, free to be rotated by the internal gauge group
   -- they cannot be natural tensors of X, because (C) Sym^2(T*) carries no
   Lorentz-invariant positive form and no Lorentz-invariant complex
   structure;
3. the connection on the normal bundle that survives at low energy is an
   independent gauge field, not the one induced from the Levi-Civita
   connection.

Support in the text: the gauge group (5.3) and the field space (5.4, 5.5)
are unrestricted; diagram (4.6) and line 2849 treat Spin(6,4) as an ordinary
structure/gauge group.

Against it in the text: lines 1696, 2581, 3359 ("no internal symmetry");
1317-1321 (the internal quantum numbers are not auxiliary data unconnected
to X); the distinguished connection A0 of 1760-1771, which is induced and
(section 2) has zero centraliser in so(6,4); 1060-1065 and 2940-2945 (the
geometry of Y is tightly constrained by its construction).

**Verdict (I).** Section 4.2 makes sense only under the frame-independent
treatment of the normal bundle. The draft's gauge-theoretic setup permits
that treatment; its distinguished connection and its repeated statement that
there is no internal symmetry contradict it. The text does not resolve the
tension, and no passage states assumption 2 or 3. If the soldering carried
by A0 is physically active, (C) nothing of so(6,4) commutes with it and the
Standard Model algebra cannot be an unbroken internal symmetry of the
draft's own background.

## 5. Our completion

| phase | structure used | stabiliser (C) | uses sigma? |
|---|---|---|---|
| 637 | frame theta = dx^a ⊗ e_a in T*_X ⊗ R^(7,7) (tangent components) | diagonal so(1,3) + so(6,4), 51 of 97; all 45 internal generators fix it | no |
| 637 | tangent / normal volume elements (tangent projector) | so(1,3)+so(6,4), 51 of 91 | no |
| 637 | degree-11 part Gamma_N gamma_a | same (L: Gamma_N is so(6,4)-invariant) | no |
| 640 | coset form M on N | so(1,3) + so(6)+so(4), 27; all six Lorentz generators | no |
| 641 | five-form Re(Omega_J) on N | in so(6,4): 24; with M: the 12-dim algebra | no |

Each uses only the split R^(7,7) = R^(1,3) ⊕ R^(6,4) and structures living
on one summand. The connection in these phases is an independent
so(7,7)-valued (or larger) field; no A0 appears.

**Verdict.** The combined completion is Lorentz-invariant at the level
examined (flat background, the algebraic structures listed). Adding the
soldering to the same data gives stabiliser 3 (C): it would break all boosts.

What has to be true of the geometry, in plain terms: **the normal bundle is
an abstract rank-10 bundle with a (6,4) form and its own gauge connection; it
merely happens to be isomorphic to Sym^2(T*X).** No term may contain sigma,
the second fundamental form of the section, or an internal connection of the
form iota(spin connection). On a curved background this is an extra
requirement on the background internal connection, not examined here. (U)

What is lost from the draft's idea: the link between internal space and the
space of metrics becomes kinematic (it explains why the rank is 10 and the
signature (6,4), and fixes the topological type of the bundle) and stops
being dynamical. Locally nothing distinguishes the theory from one with an
auxiliary (6,4) bundle chosen by hand; "no internal symmetry" (1696) is given
up.

What the trace line would give: the draft itself singles it out
("Traceless", "Trace", 1416-1418). Keeping only the trace direction as a
fixed structure is Lorentz-safe (the trace is Lorentz-invariant), leaves
so(1,3)+so(6,3), still admits a compact reduction (to so(6)+so(3), coset
dimension 18), and retains one dynamical link to the metric (its conformal
direction). The price is exact: the 12-dimensional algebra is cut to 9; the
su(2) factor is not a symmetry. A fixed trace line therefore cannot coexist
with the full 12-dimensional algebra as unbroken gauge symmetry. (C)

## 6. Controls

- Sym^2(R^(1,1)), Frobenius form (the trace-reversed one is degenerate in two
  dimensions, inertia (1,1,1)): induced so(1,1) dim 1 in so(2,1), centraliser
  1, soldering stabiliser 1.
- Sym^2(R^3): inertia (5,1); commutant 2 (Schur: 1 + 5); centraliser in
  so(5,1) 0; so(5,1) = 3 + 5 + 7; soldering stabiliser 3; trace line 13.
- phase640: p_u = 1 + 3 + 3 + 5 + 5 + 7 reproduced through this phase's code.
- phase633/639: 12-dimensional algebra, derived 11, centre 1; five-form
  stabilisers 24 and 12 reproduced.
- teeth: a soldering precomposed with a non-isometric map has stabiliser 3.

## 7. Predictions and disclosure

`predictions_before_run.txt` was written before any code. P1-P12 all held on
the first run, including the one item marked as a guess. They were derived
by hand, so agreement tests the code against the reasoning. After the first
run one reported quantity was added (rank of [X_m,X_n]); no check or
threshold changed.

## 8. Limitations and what remains

- The classification of the draft is a reading of an informal text; the
  decisive geometric statement (section 2) is given under two readings of
  the horizontal metric. The code verifies the algebra of the resulting
  tensors, not the differential geometry.
- "Unbroken symmetry of the draft's background" (end of section 2) is an
  inference about a classical configuration.
- (U) Whether the author intends A0's soldering to be physically active; how
  normal derivatives are treated under pull-back; the u(64,64) extension
  (phase640 showed its coset breaks boosts regardless).
- (U) Our completion on a curved background: which internal background
  connection is allowed.
- Lie-algebra level only; no global or discrete questions.

## Run

```
cd studies/phase642_internal_group_frame_independence_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase642_internal_group_frame_independence_audit_001/Phase642InternalGroupFrameIndependenceAudit.csproj
```

About 1 s, one core. Outputs:
`output/internal_group_frame_independence_audit.json`,
`output/internal_group_frame_independence_audit_summary.json`.
Linked read-only: phase633 `Exact.cs`, phase639 `Common.cs`.
