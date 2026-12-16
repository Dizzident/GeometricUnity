# Phase684 implementation: section-induced fourth-order metric model audit

Study root: `studies/phase684_section_induced_fourth_order_metric_model_audit_001`.
Recorded terminal: `section-induced-fourth-order-model-rigid-numbers-opposite-weight-spin-two-mode-no-go`.
A CONSTRUCTION OF OURS, not the draft's (see `docs/OWN_COMPLETION_LINE.md`).
No statement about nature, no comparison with observation. The numbers are
properties of a model that FAILED its own go criterion. Ported on
2026-12-15 by a delegated agent from a scratch exploration by a different
agent, with an independent re-derivation by a third; rerun by the main
session (33 of 33 checks). The program reads no input file.

## Why this study

The close-out of the draft assessment found that base momentum drops out
about every background invariant under the affine group of the base. The
first route of our own line leaves that class by making the section (the
four-dimensional metric) the dynamical field. A scoping agent ranked six
routes and proposed this one first, expecting it to fail.

## Assumptions of ours, stated before use

- A-684-1: the four-dimensional action is the total-space density
  evaluated on the section, with the four-dimensional volume. Not in the
  records.
- A-684-2: the section metric is varied at all. In the earlier records it
  is a fixed background.
- A-684-3: the total space is rebuilt from the section's own connection for
  each section, with the off-section rule of Phase652.
- A-684-4: the density is the leading order in the inverse constant for the
  first-order action of the two-parameter family, which the records give as
  a multiple of the squared Einstein tensor of the total space on the flat
  base at vanishing proportion. Its extension to a curved section and the
  overall factor one minus the squared proportion are hand steps.

## Recorded result

- BLOCKS [exact, sampled jets]: on the section, for a generic metric jet,
  the Ricci tensor of the total space is the Ricci tensor of the section
  plus W g/(4L) on horizontal legs (W = 1/(4 lam - 1)), zero on mixed legs,
  and W/(4L) and -5/(4L) on the trace and the nine traceless vertical legs.
  No term in the Weyl tensor or in gradients of curvature. This holds on
  the section only; off it Phase678's further terms enter.
- LAGRANGIAN [exact]: at fibre parameter 1/2 the squared Einstein tensor on
  the section is Ric^2 + (5/2) R^2 - (99/(2L)) R + 2115/(8 L^2), equal up to
  the Euler density to (1/2) Weyl^2 + (17/6) R^2 and the same lower terms.
  No free coefficient. The two fourth-order coefficients do not depend on
  the fibre parameter.
- CRITICAL POINT AND FLUCTUATIONS [exact operators; weights by hand]: a
  constant-curvature critical point at K L = 235/264; a massive spin-two
  mode with M^2 L = -37/4 and a scalar mode with m0^2 L = -99/34 in the
  frame where the base part enters with a plus sign and L > 0; ratio of the
  two squares 198 : 629.
- FRAME [exact]: the repo convention, base (+,-,-,-) with L > 0 and total
  signature (7,7), is that frame with L replaced by -L. There K < 0 and
  both squares are positive. The scoping agent's "both squares negative"
  holds for the other sign.
- THE FAILURE: the two spin-two factors always carry opposite weights. The
  Weyl coefficient is 1/2 for every fibre parameter, scale and signature
  and the massive square never vanishes for real fibre parameter, so no
  choice inside this route removes it.
- RIGIDITY: the numbers do not depend on the proportion or the constant at
  leading order. They depend on the fibre parameter through recorded closed
  forms, and on A-684-1 to A-684-4. The two second-order variants (scalar
  curvature of the total space alone; horizontal legs of the equation) have
  one massless mode and no ratio, and the equation variant has no solution
  on all legs.

Verdict: NO-GO. The ratio 198 : 629 is not a prediction of anything.

## Independent verification

A third agent re-derived the blocks, the Lagrangian, the fluctuation
operators (from the definition of curvature, six sign cases), the numbers,
the frame map and the closed forms with its own code before reading the
exploration: no discrepancy. It found the support of A-684-4 in the records
only partial, as stated above. Its scripts are in the study's
`independent_verification/`.

## Follow-up exploration: the total space held fixed (not re-derived)

Recorded in the study's `followup_exploration/`. One agent, several hand
steps, some floating point; NOT independently re-derived and not part of
the checks. If the total space is built once from a background section and
the section moves in it as a submanifold, the model is second order and
coordinate changes of the base are no longer a symmetry, so all ten
components propagate. For the squared-Einstein density over a
constant-curvature background in the repo convention every square is
positive and the ratios are fixed given the fibre parameter, but four of
the ten components have the opposite kinetic sign. In total signature
(13,1) two cone-type critical sections of the flat total space have
one-signed kinetic terms and negative squares. Restrictions that would
remove the opposite-sign components are decrees. Reading: NO-GO.

## Follow-up exploration: total signature with a single time (re-derived)

Recorded in the study's `followup_exploration_single_time/`, with an
independent re-derivation beside it. Not part of the checks. This reading
uses a signature the draft does not adopt and leaves the close-out
unchanged.

With a positive-definite base and a positive fibre scale the total space
has signature (13,1) when the fibre parameter exceeds 1/4, and its one
time-like direction is the overall scale of the fibre. At vanishing base
momentum, on the minimal principal series of waves on the space of
unimodular metrics, each field obeys an exact relation of the form
frequency squared equals shape momentum squared plus a constant [exact,
both agents]: in units of the inverse fibre scale at fibre parameter 1/2,
the constant is 1 for the scalar, 5/16 for the plain spinor, 1 and 17/8 for
the fibre and base legs of the one-form under the Hodge operator. The
scalar, plain spinor and one-form have positive pairings there.

The re-derivation removes the reading of these as rigid ratios:

- Other tempered series lie lower. For the plain spinor the constants are
  5/16, 9/32, 1/4, 1/32 and 0, so it has no gap [float, predicted before
  computing]. The exploration's "one constant per polarisation type" was
  wrong.
- The numbers are representation data of the shape space with the same
  pattern for base dimension 2, 3 and 4 [exact].
- The one-form constants differ between the Hodge and the rough operator;
  the scalar constant changes sign with the fibre parameter.
- Boosts of the flat four-dimensional arena are not isometries of the total
  space, and the arena itself is a decree of ours.
- Base momentum still drops out; it enters as a moving wall and the
  relation above describes late scale-time only [hand].
- The recorded 1920-component fermion system has no definite conserved form
  in this signature either [float, one agent, within a block ansatz; not
  re-derived].

Reading: NO-GO as a source of a rigid ratio. A single time removes the
several-times problem, not the indefinite pairing of the recorded system.

## Follow-up exploration: a gauge principle for the vector-spinor (re-derived)

Recorded in the study's `followup_exploration_vector_spinor_pairing/`, with
an independent re-derivation beside it. Not part of the checks.

Principle of ours, stated before use: the fermion operator must have the
fermionic gauge invariance that removes the opposite-sign components of the
vector-spinor. Result: NO-GO. The invariance needs an Einstein background;
on the homogeneous total space that holds only at fibre parameter 1/5, which
is not the adopted value and where no signature with a single time exists.
The recorded 1920-component operator has a symbol of full rank off the null
cone in every signature [exact]; it is the gauge-fixed form of the standard
vector-spinor operator with the extra spinor as multiplier, one symbol
coefficient away from the invariant family. Without a naturality
restriction the principle is empty.

Side finding, under a further assumption of ours (A-689-1: the extra spinor
does not couple to the vector-spinor, contrary to the recorded reading), in
the single-time signature:

- The vector-spinor alone has 1536 propagating components and a conserved
  form that is definite exactly when w = G_T/2 minus the sum over distinct
  spatial legs of the products of the algebraic coefficients is negative
  [exact on the minimal series, for every shape momentum; supported by an
  exact operator identity elsewhere; unproved with base momentum]. At fibre
  parameter 1/2 the thresholds are c^2 = 7/416 for a uniform term and
  tau^2 = 7/7362 for the leading link shape, in units of the fibre scale.
  Between fibre parameter 1/4 and 4/15 no algebraic term is needed.
- This is the standard positivity bound for a vector-spinor with an
  algebraic term, evaluated with the time-leg Einstein eigenvalue. It is an
  inequality and fixes no number. The recorded leading link shape is
  certified only on the other side of it.
- The verifier found a further defect the exploration had not looked for:
  128 of the 1536 components propagate along fibre shape directions faster
  than the cone of the total metric, for every coefficient above threshold
  [hand prediction confirmed in floating point].
- Which sign of the coefficient is "real" depends on the Clifford sign
  convention.

Reading: a sector with a definite conserved form exists in a model of ours
with two added assumptions; it is not causal with respect to the total
metric and it selects no coefficient and no ratio. NO-GO.

## Follow-up exploration: the compact dual of the fibre (explored once, not re-derived)

Assumptions of ours, written before use. A-690-1: the fibre is replaced by
its compact dual U(4)/O(4) with the same quadratic form on symmetric
matrices. A-690-2: the total space is a metric product with a fixed flat
base, so the fibre point no longer measures base lengths. A-690-3: a real
scalar, one-forms and (where a spin structure exists) a spinor, with the
fibre eigenvalue read as the base shell.

- The 9 traceless directions are positive for every fibre parameter; the
  trace direction has norm 4(1 - 4 lam). Below 1/4 the fibre is
  positive-definite; at the adopted 1/2 the circle is a closed direction of
  the opposite sign [exact].
- Scalar spectrum [exact, normalisation cross-checked on explicit
  eigenfunctions]: E L = sum mu_i^2 + (3 mu_1 + mu_2 - mu_3 - 3 mu_4)/2
  + (sum mu_i)^2 lam/(1 - 4 lam). Modes of zero circle charge do not depend
  on lam: 5, 8, 11, 14, 17, 18, ... (ratios 8/5, 11/5, ...).
- At the adopted 1/2 the squares are unbounded below (the k-th power of the
  determinant has -4 k^2) and there are infinitely many zero multiplets;
  the circle component of one-forms has the opposite kinetic sign.
- The compact dual is not orientable, so it carries no spin structure. With
  the circle dropped, SU(4)/SO(4) is spin and Einstein (constant 1/L), and
  the squared spinor operator starts at 57/16.
- Genericity: for U(n)/O(n) the first zero-charge values are n+1 and 2n;
  the n = 4 numbers are the n = 4 instance of a Casimir formula and nothing
  singles them out. Only the symmetric pair and lam are inherited; the
  compact real form, the product structure, the field content and the shell
  rule are ours.

Reading: a healthy free tower exists only below fibre parameter 1/4 or
after truncating away the direction that carries the fibre parameter; what
remains is ratios of quadratic Casimirs with large degenerate multiplets and
no selection rule. NO-GO.

## Not done

Vector and remaining scalar sectors of the second variation; the next order
in the inverse constant; integration over the fibre; a symbolic block
identity; critical points that are not Einstein; verification of the
follow-up.
