# Fresh review before close-out (2026-12-15)

The unedited two-part report of an independent reviewer agent, run at maximum effort, with no stake in the earlier narrative. It read the draft, both lecture transcripts and the implementation notes of Phases 629-682. Line references of the form OX:n and UC:n are to scratch copies of the two lecture transcripts, which are not in the repository. Paths under a scratch directory refer to the session that produced the report; the two check scripts it mentions are not stored. OUR material; nothing here is compared with any measurement.

---

Close-out review, part 1 of 2 (bottom line and section A): the scoped negative is sound, but the close-out as narrated is wider than the computations, and REPORT.md could not be written.

FILE NOTE. The harness refused the Write of closeout_review/REPORT.md ("Subagents should return findings as text, not write report files"). I did not work around it. The full report is in these two messages; please save it yourself if you want the file. My two check scripts and their outputs are in /tmp/claude-1000/s/072839315055/scratchpad/closeout_review/calc/ (frozen_link.py, out_frozen_link.txt, e3_check.py, out_e3_check.txt). Nothing was written in the repo, no git, no dotnet, no web.

Labels: [draft] = April 2021 draft, line numbers of the text mirror. [author later] = OX:n (2013 lecture, oxford_folded.txt) or UC:n (2025 lecture, portal_folded.txt). [records] = implementation notes, STUDY.md, journal, restart prompt. [mine] = my inference; [mine, computed] = I ran it. No measured value appears anywhere and nothing is compared with observation.

# 0. Bottom line

1. I found no route that is both faithful to the draft and already able to give a rigid number. The central negative (flat base, backgrounds invariant under the affine group: no value of the squared base momentum is distinguished) is a symmetry statement and is sound. I re-derived the group action and two load-bearing algebraic facts independently.
2. Five things are not covered and must either be computed or be named as exclusions. In order of weight:
   - A1: the author's own scenario (a curved base) for anything but a scalar field and the chirally projected operator. There is no affine argument there, the coefficients depend on the scale direction, and the records' own formulas give parameter-free special values of the section's curvature radius. I computed the frozen fermion shells there: they pass through zero at (curvature radius)^2 = 4L/3 and 8L/7. Nobody examined the fermion operator around those loci.
   - A2: the only things the draft itself calls predictions (the quantum-number tables) are verified as arithmetic but never adjudicated as predictions.
   - A3: every background ever examined is invariant under the full affine group. "Base momentum drops out" is a theorem about those backgrounds, not about the theory.
   - A4: the other total signature is not "closed by the same argument" in every respect: by Phase676's own formula the side of the cone that admits fibre-normalisable modes swaps.
   - A5: the base metric is an argument of the draft's action and was never varied on the literal background; under the reading adopted the theory places no equation at all on the four-dimensional metric.
3. Several recorded sentences are stronger than what was computed (section C), and a few later results contradict earlier ones without a note (section D). None reverses a conclusion.
4. Positivity is not what blocks a number. Frozen shells exist with either sign of norm. What blocks a number is the absence of an exact four-dimensional dispersion relation. Phase682's undecided question can stay open without weakening "no prediction".

Judgement: closable as "no valid prediction has been obtained from the draft as written, and none is obtainable from it without adding structure it does not contain", provided the statement carries its scope and addresses the tables. Not closable as "the theory produces no prediction" unqualified, and it cannot say the curved-base scenario was tested.

# A. Untested or under-tested routes, ranked

## A1. Curved base: the author's own scenario, beyond the scalar field and the projected operator

What the sources say.
- [author later] OX:647-649: "if you put these equations on a sphere, they wouldn't be satisfied if the T term had a zero expectation value ... it's fundamentally the scalar curvature that would coax the VEV ... on the augmented torsion out of the vacuum". OX:651: "in a large universe, you'd have a curvature that was spread out, and things would be very light".
- [author later] UC:222: "three families of chiral fermions if you have a decreased VEV in the total space taking a Dirac equation into two Weyl equations because the mass is actually a variable".
- [draft] 3189-3192: "a stylized massive Dirac Equation with mass m = R(y)/4 for any fixed background metric for which the scalar curvature R(y) is approximately constant in a region under study"; 3370-3372: the field "plays the role of a fundamental mass, leading to the light Fermions being light in low gravity regimes".

What the records did. Phase678 only. It proved: the radius is not a parameter of the total space; the Ricci and Einstein tensors on and off the conformal slice in closed form (STUDY.md section 0, items 2-3); the displacement of the chirally projected member (for which Phase672 shows nothing propagates); the scalar Laplacian along the scale direction (one monotone exponential) and its confinement in the nine shape directions for the first harmonic. Its own "not done": "The unprojected anticommutator-type member over the sphere, which is the lecture's own equation" (STUDY.md D6). Nothing fermionic was computed over a curved base; Phases 673-674 are flat-base only.

Why this is the main gap.
1. Over a curved base there is no affine symmetry (Phase678 B3: not homogeneous, cohomogeneity 4). Every "momentum drops out" statement in the records is a flat-base statement.
2. Phase678 verdict (d), "the label enters only through ell(ell+3)/rho^2, which is absorbed along the fibre", is proved for the scalar Laplacian, whose fibre part has constant coefficients in tau = log s. For the displacement field and the fermions the coefficients depend on u = L/rho^2 explicitly, so a shift of tau no longer absorbs the label. That step does not generalise and nothing replaces it. [mine]
3. Phase678 D5: the three Einstein eigenvalues vanish at rho^2 = 4L/7, 8L/7, 8L/5 at fibre parameter 1/2. rho is what a section observer measures: the curvature radius of the observed metric. Over a flat base Phase675 concluded "the only invariant locus is the cone"; over a curved base parameter-free loci exist, one per block.
4. [mine, computed] Combine Phase673 E1 (on the constrained subspace the frozen operator is (Pslash + mu_j) zeta_j, mu_j = sum t - 2 t_j, t_a = G_a n_E/kappa) with Phase678 item 2 (G_H = (a - 3u)/L, G_tr = (a - 6u)/L, G_9 = (b - 6u)/L, a = 21/4, b = 15/4). In units n_E/(kappa L):
   - horizontal legs (4): mu = 99/2 - 66u, zero at u = 3/4, i.e. rho^2 = 4L/3;
   - fibre trace leg (1): mu = 99/2 - 60u, zero at u = 33/40 (this shell is absent, as Phase673 E7 says);
   - traceless fibre legs (9): mu = 105/2 - 60u, zero at u = 7/8, i.e. rho^2 = 8L/7.
   I built the 1920 x 1920 frozen symbol of "eq. 9.18 read literally" from the written definition in Phase673 STUDY.md section 2 with my own gamma matrices (calc/frozen_link.py). At the flat values it reproduces the two shells at 198^2 and 210^2 (multiplicities 384 and 1024 for a horizontal momentum, 1408 in all, as Phase673 E3 states) and the quartic of E4 (root sum 83970). With the three curved-base leg values it gives shells at exactly mu_H^2 (x256) and mu_9^2 (x1024); they collapse onto the cone at u = 3/4 and u = 7/8. So in the frozen approximation the fermion mass is "a variable" in the author's sense, changes sign along the scale direction, and does so at pure-number values of rho^2/L that do not depend on the constant at leading order in its inverse. The flat ratio 33 : 35 is the u -> 0 limit of (198 - 264u) : (210 - 240u). These are frozen-coefficient numbers with the same lack of control Phase673 records for 33 : 35. They are not predictions.
5. A mass term that changes sign along a non-compact direction is the standard localisation mechanism. Phase657 section 4 analysed such profiles in flat models and listed "a confining background with an isolated zero in the fibre" as something "The draft specifies no such background" for (STUDY.md lines 412-416). After Phase678 that sentence is out of date for the scale direction. The two studies were never connected. Phase656's verifier had named "position-dependent backgrounds in the normal directions" as the one unexamined escape from the no-net-chirality result.
6. The same formulas show the draft's qualitative claim fails on the literal geometry in the frozen reading: as rho -> infinity the link tends to its flat value, not to zero, so the halves do not decouple "in low gravity regimes"; they decouple only at rho^2 of order L. Phase678 records the bosonic version; the fermionic corollary is not recorded.

What I expect. Phase657's flat models say a single wall along one space-like normal localises onto a 13-dimensional wall with no chirality selection, and that in fibre signature (6,4) a point-like profile is non-Fredholm. In (7,7) the scale direction is space-like relative to base time but six shape directions are time-like relative to it. So I expect no clean discrete problem. That is an expectation from flat models with linear profiles; the actual background is known in closed form and was not used. Also [mine]: the theory has one length, so anything localised at rho^2 of order L would tie every mass-type output to the same length as the section's curvature radius. I draw no conclusion from that.

Computation that would settle it. (i) Record the frozen zeros (done here). (ii) On the conformal slice over a constant-curvature base of each sign and both base signatures, reduce the fermionic operator (eq. 9.18 pairing) for the lowest base harmonics to an ordinary system in tau, with (a) the exact displacement of the projected member (known over any base, Phase678 D2) and (b) the leading-order plain link; classify both ends; decide whether any normalisable solution concentrates near u = 3/4 or 7/8. (iii) With Phase678's off-slice formulas decide whether the shape directions confine or reproduce Phase657's non-Fredholm pattern.
Feasibility. (ii) moderate, about one study: the closed forms exist and the slice problem is an ODE. (iii) harder; exact treatment is a four-variable problem. A bounded negative would be enough to close.

## A2. The predictions the draft itself claims are never adjudicated as predictions

What the sources say.
- [draft] 2712-2714: "we can now predict what the internal quantum numbers will likely be if GU is correct"; 2731-2734: "Another surprise would be a new cousin spin-3/2 'generation'".
- [draft] 3503-3506: "The author is proud to be able to offer algebraic predictions as to the 'internal quantum numbers' of new particles but would need the help of Quantum Field Theorists to see whether these can be sharpened further to include energy scales."
- [author later] UC:197-200: "there's one family of sixteen flipped chiral spin three-halves particles ... you can say exactly what these things are ... people who don't read things say, 'Well, this makes no new predictions.'"

What the records did. Phase629 reproduces all three tables (23/23 rows of the 144 under one of four readings of the starred rows) and finds the rows labelled as the third family have internal dimension 28, not 16. The journal says "The 2021 draft contains no numerical prediction. Its checkable content is structural". Lines 3503-3512 and UC:197-200 are quoted nowhere in the records; the quote ledger omits UC:197-200.

Why it matters. Charges and multiplicities are anchor-free dimensionless numbers about four-dimensional physics, and they are the author's stated predictions. The honest status from the records:
- correct as branching arithmetic, with a labelling defect in the third table;
- the standard branching of the spinor, its conjugate and the vector-spinor of the rank-five orthogonal algebra, identical in the compact real form (Phase633);
- conditional on three chosen inputs (complex structure, its compatibility with the compact reduction, determinant condition); no complex structure invariant under the tangent-frame action exists (Phase633);
- "three" is a multiplicity in one chosen half, not a net index, and comes with a spin-3/2 conjugate multiplet and a chiral 144-type block in the same half (Phase645 and its verification);
- on the draft's own background and on every solution found the stabiliser is the Lorentz algebra alone (Phases 671, 679) and the commutant of the diagonal Lorentz algebra on the spinor has no rank-two factor (Phase668). [mine] Checked by hand a second way: under the diagonal Lorentz algebra the fibre spinor is two copies of (3/2,1/2)+(1/2,3/2), so the 128 is eight inequivalent irreducibles each twice, commutant dimension 32, as Phase668 reports. With respect to the symmetry the literal background has, the pulled-back "spinor" is a set of Lorentz multiplets of spin up to 5/2, and the labels of section 11.3 are not symmetry labels there;
- no scale, no statement of which states are light, no dynamics putting any of them on a mass shell.
No computation needed; wording needed.

## A3. Backgrounds that are not invariant under the affine group

Sources: nothing selects a vacuum. [draft] 832-833: "Different observations via different sections would pull back different quantized values"; 3382-3383.
Records: every background from Phase665 on lies in the 216-dimensional space of affine-invariant configurations (Phase671; Phase679). Phase671's "neither found nor excluded" refers to other invariant solutions.
The point. [mine] The total space over a flat base is Aff(4)/O(1,3); I re-checked that (x,g) -> (Ax+b, A^-T g A^-1) preserves the horizontal part, the fibre part and the flat horizontal distribution and is transitive. The geometry depends on the section only through its Levi-Civita connection, and a flat connection does not know which flat metric produced it. So for a background invariant under any group transitive on non-zero covectors the linearised problem is the same at every non-zero momentum. That says nothing about a solution invariant under translations and the Lorentz group of one particular metric but not under the rest: around such a solution the fluctuation operator contains that metric and eta(k,k) can appear. In ordinary gravity that is how a vacuum selects a light cone. Nothing excludes such solutions: at zero base momentum the linearised equation is a differential equation on the ten-dimensional fibre with a large solution space, and the dilation-sector exponents of Phases 679-681 are already examples of x-independent, fibre-dependent solutions (those still preserve the unimodular affine group). There is no selection principle, so I do not think this route can give a rigid number. But "base momentum drops out of every exact equation" is true of the backgrounds chosen, not of the theory.
Computation: at a certified invariant critical point, restrict the Hessian to x-independent perturbations transforming under a small finite-dimensional representation of GL(4) that contains a Lorentz-fixed vector (the symmetric square first) and test for a kernel. Finite exact linear algebra of the kind Phases 679-681 already do. Feasibility: moderate. Neither outcome produces a prediction.

## A4. The other total signature

Sources. [draft] 1085-1091: "(5, 9) or (7, 7) ... We do not know how to choose between these however as this is one of the few places in the model where choices are made that are not yet forced. To begin with, we will assume ... (7, 7) (rather than (9, 5) which can be worked out by the interested reader)"; 955-958. Neither lecture chooses.
Records: nothing in (9,5). The Phase676 journal entry assesses it as "closed by the same symmetry argument".
The point. [mine] The two candidates differ by the relative sign of the horizontal and fibre parts. The absence of a distinguished momentum is signature-independent. But:
- Phase676 P2/P6: the far end is limit-circle iff eps a < 0, with eps = sign(xi h) and a = (1 - 3 lam)/(1 - 4 lam) = 1/2. I re-derived a by hand (the squared norm of d log xi in the fibre metric). In the adopted signature (h > 0) the limit-circle side is xi < 0, and with that study's conventions (stabiliser O(3) for xi > 0) this means: square-integrability along the fibre admits a continuum for space-like base momenta and nothing for time-like ones. The records never say which side is which. In the other signature the sides swap.
- In (7,7) the scale direction is space-like relative to base time, and the intrinsic geometry of the five "horizontal plus trace" directions is a Poincare-type patch of constant curvature of radius 4 sqrt(L) (its Ricci eigenvalue 1/(4L) matches Phase665's formula at 1/2; the slice is not totally geodesic, so this is a remark about the intrinsic metric only). In (9,5) the scale direction is a second time.
- Spinors are real in (7,7), quaternionic in (9,5); the draft's chain (3.19)-(3.31) is written for (7,7) only.
- All index and inertia statements (Phases 672, 679-682) are (7,7) statements.
Computation: flip the sign of h in the Phase676 end classification and the Phase680/681 inertia tables. Feasibility: cheap. It cannot produce a mass shell over a flat base; it changes which statements about sides and signs the close-out may make.
On the fibre parameter: 1/2 rests on the 2025 lecture's words (UC:213 "trace reverse the Frobenius metric along the fibers"; UC:223 "reverse the trace"). The draft fixes only the sign (911-917) and calls it non-forced (footnote, 948). In four dimensions both natural readings of "reverse the trace" give 1/2.

## A5. The base metric as a variable of the action

Sources. [draft] 2117: "I1B : G x MET(X^{1,3}) -> R"; 2159-2160: the action is "for only the Bosonic fields of integral spin (epsilon, varpi on Y and gimel on X)"; 2218: the displayed equations are "dI(gimel, omega)|_{Y^14}", the restriction to the Y part; 1296: gimel is "the only primary field in the theory that is truly native to X"; 1060-1065: "most possible metric on Y are never in play ... the space of relevant fields is downstairs on X". [author later] OX:822 "it's the main field in this version of GU"; OX:785-786, 811: the Einstein replacement "must be pulled back to X"; OX:362, 368: in 2013 the connection on X is the fundamental field and it and the section are two separate fields.
Records: from Phase665 on the total-space metric is "fixed by the section" and "No metric equation is imposed". Lines 1060-1065 are cited as support. Phase672 lists "action-first branches on the literal background" as not done. Phase655 varied the metric in a setting later withdrawn. The paused Phase627 line was about the full mixed variation.
The point. Lines 1060-1065 say the upstairs metric is not an independent field; they do not say the downstairs metric is not varied.
1. [mine] Under the reading adopted the theory places no equation on the four-dimensional metric. For a projected member the displacement is a fixed multiple of the Einstein tensor of the total space over any base (Phase678 D2), so the annotated eq. 9.10 defines the displacement and does not constrain the metric. No record states this plainly. The close-out must not say gravity is reproduced on the literal background.
2. [mine, hand argument] Under the other reading, on an affine-invariant background, nothing can come out either. The section enters only through its connection; the response to a connection perturbation is an affine-covariant tensor function of k with four upper and two lower indices, symmetric in each upper pair; no such tensor can be built from a covector, the Kronecker tensor and the alternating tensor; so the induced quadratic form for the metric fluctuation vanishes if the fibre integrals converge and is undefined if they do not (the pointwise densities are built from the fibre point's metric and are not integrable over the non-compact fibre). Phase654's "metric fluctuation is undetermined" is the same fact. Phase655's linearised Einstein form arose because that study restricted to the base point of the section, which anchors the metric by hand.
Computation: a short analytic note exhibiting the non-integrable invariant density for one term. Feasibility: easy. It closes by argument; it gives no number.

## A6. The Euclidean, compact formulation of the 2013 lecture, and other positivity readings

[author later] OX:395-400: "U(128), at least in Euclidean signature - we can get to mixed signatures later"; OX:658: "when we moved from Euclidean metric to Minkowski metric, we seem to be off by a sign somewhere". [draft] 3399-3402: "an elliptic deformation complex in Euclidean signature".
[records] All dynamics and positivity statements are in (7,7) or (8,6) with the indefinite form. Phase668 part 2 (self-adjoint members never have a gauge-only symbol kernel, "in every signature") removes the index route. Phase678 notes the chiral factor is not real in (14,0).
[mine] In the Euclidean setting with the compact group the second-order action is a sum of squares and the positivity problem as posed in Phases 636 and 679-682 does not arise. "No cure for the indefinite pairing" is a statement about the draft's version, which the author concedes (UC:218-219), not about the lecture's. The same affine symmetry exists there, so nothing of mass type follows. Of the other candidates: the group-valued field is pure gauge under the tilted group and as a dressing field was tried (Phase640, needs a reference element); a real form of the group does not help (still non-compact); an indefinite-metric quantisation prescription is not in the draft and would be an addition. Not worth a test unless the close-out wants to speak about the lecture's version.

## A7. Particles as representations of the inhomogeneous gauge group

[draft] 2873-2877: "there is a theory of sections above the infinite dimensional constructions ... 'induced representations', but at this point cannot remember even the standard theory and so have not entered into it here". [author later] OX:436-447: "that's what the fermions are going to be ... Wigner's classification ... we may be able to play the same games here, up to the issue of infinite-dimensionality."
[records] Not mentioned in any implementation note or journal entry of 629-682.
[mine] The only place where the author says what a particle would be. Undeveloped by his own statement; nothing to compute. List it as an unexamined element, with that reason.

## A8. What is exact in the flat-base theory

The only exact invariant numbers in the base-momentum reductions are the exponents at the cone (Phases 674-675) and at the critical points (Phases 679-681). They describe a scale-covariant continuum, not particle properties, and for the lecture's operator there are thousands of critical points with no selection (Phase681 verification). [mine] They become statements about what a section observer sees only with a state on the total space, which is out of reach. One sentence in the close-out is enough.

## Routes I checked and consider covered

- The literal lecture operator (single bracket, degree-three invariant, anticommutator type) is the "plain member" of Phases 679-682, treated action-first as the lecture's exactness requirement implies. [mine, computed] calc/e3_check.py: on Riemann-type curvature the anticommutator contraction equals (Ric - R g/2) with coefficient exactly 1 and the commutator contraction vanishes, in four signatures. That is the fact behind "the Einstein requirement excludes the commutator type".
- "Pull back the equation / zeroth jets" is Phase675 (zeros of the fibre-derivative-free matrix; frame- and weight-dependent). Sound.
- A product reading of the total-space metric, flagged as an "identification ambiguity" in Phase621: the 2013 lecture settles it (OX:340-351, 369: "U, which now has a metric depending on theta"). [mine] Even in a product reading the flat non-compact trace direction gives a continuum.
- Compactification: the 2025 abstract says "when compactification is imposed" (UC:52-53), the talk says "You don't have to compactify" (UC:172-173). Phase676's assessment of a lattice quotient is reasonable.
- Coupling ratios at the symmetric point (Phase651): with the draft's single trace form the textbook relation would hold, but there is no four-dimensional gauge dynamics to attach it to and no internal symmetry on the literal background. Grounds sound.

Part 2 follows: sections B to E and the appendix.


Close-out review, part 2 of 2: which negatives are solid, which are worded too strongly, contradictions found, and what the close-out must say and not say.

# B. Negative conclusions solid enough to close on

1. No distinguished base momentum over a flat base for invariant backgrounds. A symmetry statement, independent of operator, signature, fibre parameter and field type; re-derived here. The concrete reductions (Phases 667, 670, 672, 674, 680) add "no finite singular point" in the finite sectors computed.
2. The draft gives no rule turning equations on the total space into equations on the base. [draft] 2516-2520 names pull-back of jets and then analyses only bundles "at zero-level"; [author later] OX:658 "the propagation in 14 dimensions has to be worked out so that we would be fooled into thinking we were on a four-dimensional world"; UC:171.
3. The contraction operator is not determined by the draft ([draft] 2085-2096 and footnote 10). The lecture's literal operator lies in the family examined.
4. The printed field equation is not the Euler-Lagrange equation of the printed action beyond linear order for the members examined (Phases 632, 679); formal self-adjointness is incompatible with a gauge-only symbol kernel (Phase668 part 2).
5. Every invariant form on the draft's algebra is indefinite and the draft has no remedy; the author concedes it (UC:218-219; [draft] 1506-1508). The device footnote 5 points to (1455-1458) was tried (Phase640) and needs a reference element the draft lacks.
6. On the literal background there is no internal non-abelian symmetry (Phases 642, 668 part 1; checked here by hand).
7. For chirally projected members nothing propagates (Phase672; a charge-grading identity, background-independent per Phase678 D2).
8. The frozen ratio 33 : 35 is a number of the frozen symbol only. I reproduced the frozen number independently; Phase674's exact flat-base reduction does not contain it.
9. Square-integrability along the fibre gives no discrete set for the scalar field in the sectors treated, and any level would be an eigenvalue of the total-space operator, not a squared base momentum (Phase676 section 7; the last part is the symmetry statement again).
10. The quantum-number tables are correct arithmetic, with chosen inputs and a labelling defect (Phases 629, 633).

# C. Negative conclusions weaker than their wording, with corrected wording

C1. "base momentum drops out of every exact equation" (narrative; journal, Phase675 entry: "The affine symmetry removes the base momentum from every exact equation"). Computed: flat base, affine-invariant backgrounds, finite sectors. Corrected: "Over a flat base, about any background invariant under the affine group (all backgrounds examined are), the linearised equations at any two non-zero base momenta are equivalent, so the equations distinguish no value of the squared base momentum. Backgrounds without that invariance, and curved bases for non-scalar fields, were not examined."

C2. "a curved (sphere) base does not help"; "the lecture's sphere scenario does not hold" (restart prompt); "Base curvature restores no relation between base harmonic labels and anything of mass type" (Phase678 verdict d). Computed: scalar Laplacian (slice; ell = 0 exact, ell = 1 potential, beyond that inferred); displacement of the projected member only. Corrected: "Over a round base the radius is not a parameter and, for the chirally projected member, the displacement tends to its flat value. For the scalar field the harmonic label is absorbed along the scale direction. The lecture's own operator and the fermions were not computed over a curved base; there the coefficients depend on the scale direction and the absorption argument does not apply."

C3. "No scale of the section is singled out" (Phase678 implementation note; the qualification "never all together" follows it). Corrected: "No scale is common to all components; each block of the Einstein tensor vanishes at its own parameter-free value of rho^2/L (4/7, 8/7, 8/5 at fibre parameter 1/2)."

C4. "a definite single block exists only away from critical points" (narrative). Phase682: exhibited off critical points, searches stalled, "NOT DECIDED". Corrected: "A definite block has been exhibited at non-critical configurations; none has been found at a critical point; whether one exists is undecided."

C5. "fluctuations carry both signs of norm at every point examined"; "anticommutator family, dynamics of mixed sign". Keep "at every point examined" and add: "the sample is negligible (Phase681 verification: 1,595 further points in 16,030 starts, none repeated); this is not evidence of absence". The base-momentum sector was taken through at four points only.

C6. "each operator of the family that the author's requirements allow has been examined" (journal, Phase680 entry). Computed: proportions 0, 1/2, 2 (later 3) of a one-parameter family; frozen pencil only for proportion 0 at the leading-order background. Corrected: "Four members of the one-parameter family were examined."

C7. "The operator is now narrowed, by requirements the author states, to the anticommutator-type family" (journal, Phases 677-678 entry; restart prompt). Phase677's own qualification (1): formal self-adjointness alone reduces the span to this family; the lecture adds the bracket type. Corrected: "Within the sixteen-dimensional span of readings of eq. 9.3, formal self-adjointness for the draft's pairing (which the draft's variational claim implies) leaves a two-dimensional family; the author's Einstein requirement is consistent with it and independently excludes the commutator type. The lecture's literal single bracket with the degree-three invariant is the plain member." Note also that the span is ours: it is generated by one-sided brackets with the first two invariants and does not contain every equivariant map; the lecture's operator is inside it.

C8. "fermion equation resolved to 9.18" (narrative). Phase677 says "favours". Corrected: "The 2025 chirality assignment favours the pairing of eq. 9.18; eq. 9.16 is consistent only in two of sixteen label conventions, where it coincides with it. The 2013 lecture writes different equations."

C9. "The boundary-condition route is closed" (restart prompt; Phase676). Computed: scalar field; separable sectors, a null set of the decomposition; the full operator inferred at 1/2; one cited result read as an abstract only. Corrected: "For the scalar field, in the separable sectors, square-integrability alone is not a self-adjoint condition and an added condition brings a free phase. Other field types are undefined without a positive structure." Add which side admits the continuum (A4).

C10. "no cure for the indefinite pairing" (narrative). Corrected: "No cure exists within the draft's ingredients; the device the draft's footnote 5 points to needs a reference element the draft does not supply." Say that this concerns the (7,7) version with the non-compact group.

C11. "kinematics of the draft verified" (narrative). Corrected: "The draft's algebra reproduces under one reading of its tables; its third-family labelling is not one family; the hypercharge assignment rests on three chosen inputs."

C12. "The Phase673 shell ratio appears in no exact quantity" (Phase674). Computed: exponents, singular points and factors of the value-block pencil over the flat base; Phase674 itself says the value block "is not a sector" and rests on a hand argument. Corrected: "... appears in none of the exact quantities computed over the flat base."

C13. "The field restricted to a section obeys no closed four-dimensional equation" (Phase667 implementation note, stated flatly). Phase667 STUDY.md section 0 labels it "[inferred ... a remark, not a check]". Keep the label.

C14. "(the other candidate signature) is closed by the same symmetry argument" (journal, Phase676 entry). An assessment. Corrected: "The absence of a distinguished momentum carries over; nothing else was computed, and the side of the cone admitting fibre-normalisable modes swaps."

C15. "the fibre parameter is fixed by the author" (restart prompt). Corrected: "fixed by the author's 2025 lecture ('trace reverse'); the draft fixes only the sign."

C16. "supports treating the total-space metric as fixed by the section" (Phase665 implementation note, on lines 1060-1065). Corrected: "supports treating the total-space metric as determined by the section; whether the section is varied is not stated by the draft."

# D. Errors or contradictions found in the records

1. Phase657 against Phase678, no cross-reference. Phase657 STUDY.md lines 412-416 says of a confining background with a zero in the fibre: "The draft specifies no such background". Phase678 D4-D5 shows the literal equations over a curved base produce a position-dependent displacement with zeros along the scale direction. Neither mentions the other (A1).
2. Phase675 against Phase678, scope not updated. "The only invariant locus is the cone" and "no mass-type number can be defined" (journal, Phase675 entry) are flat-base statements; Phase678 D5 exhibits parameter-free loci in the section's own curvature radius over a curved base.
3. Phase676's own formula against the journal's assessment of the other signature: eps = sign(xi h) and "limit-circle iff eps a < 0" imply the sides swap when h changes sign. And nowhere do the records state that in the adopted signature the side with normalisable modes is the space-like one.
4. Journal against Phase677 on what narrows the operator (C7).
5. Narrative against Phase682 (C4).
6. Superseded wording left in place. The restart-prompt entries for Phases 655 ("First positive structural result on the draft's own branch"), 656 ("the branch is plain gravity"), 657 ("closed for the draft as written ... No untested route"), 662 ("rigid") and 663 ("absorbing one family-equivalent") still read as written; the corrections sit in other entries above them. The journal entries "Soldered branch closed" and "Literal background: Phases 667-668" ("has no symmetric solution") are corrected only by later entries. A reader who lands on the old entry sees no pointer.
7. Weak sourcing presented as recalled fact. Phase676 A3, "L^2(Y) is a multiple of one irreducible representation", rests on an abstract as read by an exploration. [mine] By induction in stages it is right on the time-like-type orbits, where the isotropy is compact and the little group is again an affine group; on the space-like-type orbits the isotropy is non-compact and I could not confirm it. Not load-bearing. Likewise "no finite closed sector exists for half-odd spin" (Phase674) and "no finite closed sector contains spin two alone" (Phase670) are recalled.
8. Phase657's description of the draft's passage to four dimensions ("by pull-back along a section, i.e. restriction") omits the draft's own statement that interpreting equations needs jets (2516-2518). The addendum narrows the claim but does not add this.
9. No record states that the adopted reading leaves the base metric unconstrained (A5), although several rely on "the metric is fixed".
10. Elements of the sources the records never quote: draft 3503-3512 (the author's claim of algebraic predictions); UC:197-200; draft 2873-2877 with OX:436-447 (induced representations); draft 2516-2518 (jets) outside a quotation in Phase642; OX:362/368 (in 2013 the connection and the section are two separate base fields).
11. I found no arithmetic error. Where I recomputed, the records are right: the frozen shells of Phase673; the Einstein and commutator identities of Phase677; the commutant of Phase668; the Ricci eigenvalues of Phase665 at 1/2 (through the five-dimensional slice) and at 1/5 (through the embedding of Phase676 E1); the constant a of Phase676; the curved-base Ricci terms of Phase678 item 2 on the slice.

# E. Overall judgement, and what the close-out must say and not say

Can it be closed as "produces no valid prediction as written"? Yes, in a scoped form. I would not sign the unscoped form. Why it can be closed: the draft omits the operator, the constant, the total signature, the rule for four dimensions, the status of the base metric and any cure for the indefinite form; the author's later statements narrow two of these and concede two others; under every reading computed the exact equations distinguish no four-dimensional mass scale; and the only numbers that appear are properties of an approximation. Why it cannot be closed unscoped: A1 to A5.

If the owner wants the close-out without the A1 exclusion, the bounded study under A1 (ii)-(iii) is the one computation I would require first. The A4 sign flip is cheap and worth doing with it. Everything else can be handled in wording.

The close-out statement should say:
1. What was tested: the April 2021 draft read with the 2013 and 2025 lectures; adopted total signature (7,7); fibre parameter 1/2 (from the 2025 lecture); flat base, and a round base for the scalar field and the projected operator only; the group-valued field gauge-fixed; the section's metric not varied; backgrounds invariant under the affine group; the operator span of readings of eq. 9.3, including the lecture's literal operator; the constant at 0, 1, 5 and several large values.
2. What the draft itself offers as predictions (the tables), that they reproduce as arithmetic, and the qualifications listed under A2.
3. The central result with its scope (C1), and that it is a symmetry statement.
4. That numbers do appear in frozen-coefficient approximations (33 : 35; the shell sets of Phases 666, 672, 679; the 144 of Phase677 section 8) and are not properties of the exact equations over a flat base.
5. That over a curved base only the scalar field and the projected operator were computed; that the geometry there has parameter-free special values of the section's curvature radius; that what the fermion operator does there is not known.
6. That the adopted reading places no equation on the four-dimensional metric, and that varying the section was not computed on the literal background.
7. Positivity as a separate finding: mixed index at every critical point examined, a negligible sample, existence of a definite critical point undecided; and that this does not bear on the absence of a prediction.
8. What the author concedes in his own words (OX:658; UC:218-219; UC:204-206).
9. What was not examined at all: the other total signature; non-invariant backgrounds; the induced-representation programme; anything quantum.

It should not say:
- that the theory is refuted, or that no completion could be predictive (Phases 637-653 are a separate, also negative, line about our constructions);
- "every", "never", "closed" or "excluded" without the scope in the same sentence;
- that the curved-base or sphere scenario was tested and fails;
- that a definite block exists only off critical points;
- that gravity is recovered on the literal background (Phase655 is a different setting);
- that the fermion equation is resolved, or that the operator is fixed by the author;
- that 33 : 35, the Einstein eigenvalues 21/4 and 15/4, the special radii of A1, or any other number in these records is a prediction or a property of any particle;
- anything comparing any of these numbers with a measured value.

# Appendix: what I read and what I did not

Read in full: the draft's text mirror (all 3598 lines); both lecture transcripts (both files were present); the quote ledger; CLAUDE.md; IMPLEMENTATION_P629 to P682 with all addenda; journal lines 29440 to 30989; restart prompt lines 1 to 330; registry rows 620 to 682; STUDY.md of Phase676. Read in large part: STUDY.md of Phases 667 (sections 0-3), 673 (sections 2-6), 677 (sections 1-10), 678 (sections 0-9), 679 (section 0), 657 (sections 3-5), 621 (sections 1-3). Not read: the other STUDY.md files, any source code, any output JSON. I reviewed no C# program and re-ran no study. The quote-ledger entries I cross-checked against the transcripts are accurate.

My computations, both in /tmp/claude-1000/s/072839315055/scratchpad/closeout_review/calc/:
- frozen_link.py and out_frozen_link.txt: frozen symbol of eq. 9.18 with a plain link, at the flat leg values and at three-valued curved-base leg values. Floating point, 1920-dimensional eigenproblem, multiplicities by clustering.
- e3_check.py and out_e3_check.txt: the degree-three contraction on Riemann-type curvature, anticommutator and commutator, four signatures.
Everything else marked [mine] is a hand argument and should be treated as one.
