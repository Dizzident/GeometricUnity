# Phase683 implementation: curved base fermion slice audit

Study root: `studies/phase683_curved_base_fermion_slice_audit_001`.
Recorded terminal: `curved-base-fermion-slice-audit-all-checks-passed`.
OUR analysis of a TRUNCATED MODEL. No statement about nature, no comparison
with observation, and no number here is a property of the full theory.
Ported on 2026-12-15 by a delegated agent from a scratch exploration by a
different agent; rerun by the main session (32 of 32 checks). The program
reads no input file and derives everything. Independent verification is
recorded in an addendum when available.

## Why this study

A fresh close-out review found that the author's own scenario for scales, a
curved base, had been computed only for a scalar field and for the chirally
projected operator (Phase678), that the flat-base symmetry argument does not
exist there, and that combining Phase673 with Phase678 gives a frozen link
between the chiral halves that changes sign along the scale direction of the
fibre. Phase657 had stated that the draft specifies no background with such
a zero; after Phase678 that statement is out of date for the scale
direction. The two studies had never been connected.

## Recorded result

- LINK OVER A CONSTANT-CURVATURE BASE, on the conformal slice, plain member
  at leading order in the inverse constant [exact; the leg formula is
  inherited from Phase673]: with u the ratio of the fibre length squared to
  the squared curvature radius of the observed metric, the leg values are
  99/2 - 66u (four horizontal legs), 99/2 - 60u (trace leg) and 105/2 - 60u
  (nine traceless legs), with zeros at u = 3/4, 33/40, 7/8.
- THE SIGN CHANGE NEEDS ONE SIGN OF BASE CURVATURE. In the adopted total
  signature it exists only over the so(2,3)-type base; over the constant
  positive curvature Lorentzian base there is none. In the other total
  signature the roles swap.
- CHIRALLY PROJECTED MEMBER [exact]: nothing vanishes at any curvature
  radius; in the reduced system the link is nilpotent and the exponents do
  not depend on the constant.
- REDUCED SYSTEM [exact, derived]: for the lowest harmonic over the sphere
  the slice-truncated operator is a 12-dimensional ordinary system in the
  scale variable, four 3 x 3 blocks of two mirror types.
- RECORDED CLIFFORD SIGN (that of Phases 673 and 674) [proved]: an invariant
  definite form exists on each block, the flow is unitary, and no solution
  is normalisable at either end, for every value of the constant. This
  fails in the next harmonic.
- OTHER CLIFFORD SIGN: below a threshold of the dimensionless constant
  (1/sqrt(3465), exact; the exploration's value was slightly off) a solution
  normalisable at both ends exists only on a DISCRETE SET OF VALUES OF THE
  CONSTANT. Six are located by certified sign changes to 1e-34 (inverse
  values 67.386, 125.459, 183.322, 242.362, 301.851, 361.528); uniqueness in
  each interval is not certified. They are values of the theory's free
  constant, not of a base label and not of mass type; the solutions are not
  concentrated at the sign change (2 to 5 per cent of the weight there,
  floating point); the first lies outside the certified range of the
  leading-order link. All four blocks carry such a solution, not two.
- TRANSVERSE DIRECTIONS [exact expansions on Phase678's closed forms; the
  conclusion is inferred]: at first order the four horizontal legs split, so
  the zero locus is a hypersurface of the fibre, not a point; at second
  order the scalar-type coefficient multiplies a quadratic form of signature
  (6,3) on the nine shape directions over a Lorentzian base, so no
  normalisable transverse profile is expected there. Over the sphere the
  form is definite.
- LOW-CURVATURE LIMIT [exact]: as the curvature radius grows the link tends
  to its flat value, not to zero. The halves do not decouple in the
  low-curvature regime, contrary to the draft's qualitative statement, in
  this frozen reading.

## What this is not

The slice truncation sets the normal first jet to zero and is NOT a
consistent truncation of the full operator: the dropped term is of the same
order as what is kept. The discrete set arises only for the Clifford sign
the earlier fermion studies did not use, only at leading order, only in the
lowest harmonic, only over the sphere (the complexified problem), and is a
condition on a constant the draft leaves free. Nothing here is a prediction.

## Departures and corrections while porting

The exploration's bracket formula is not a Riemann tensor away from zero
curvature (only its Ricci contraction and connection map are used); at
u = 7/8 the trace value is a frozen shell; one check was redefined after a
first run (listed in the study text).

## Not done

The full four-variable problem with normal derivatives; any harmonic of a
Lorentzian base; the next harmonic beyond its dimension and loss of
unitarity; the wall-type solutions above the threshold and the limiting
spacing (exploration floats only); the true link at finite constant; the
other total signature beyond the sign table.

## Independent verification (2026-12-15)

A separate agent rebuilt the geometry, the operator and the reduction from
the written definitions with its own code, without reading this study's
source (scripts under `independent_verification/`; inherited: the
curved-base Ricci tensor of Phase678 and the link rule of Phase673). No
disagreement in any exact or certified number; the six special values match
to all recorded digits by a different method, and a scan found no further
value between them. Its findings take precedence where they differ:

- THE OTHER CLIFFORD SIGN IS NOT A NEUTRAL CONVENTION. It is the recorded
  convention on the total metric with the opposite overall sign (which is
  again of signature (7,7)), and on the reduced system it replaces the
  dimensionless constant by the imaginary unit times itself. The two are
  inequivalent at the same real constant. The draft calls the overall sign
  cosmetic and fixes no Clifford sign, so it does not choose between them;
  the earlier fermion studies chose one by convention.
- THE DISCRETE SET WAS DERIVED OVER THE SPHERE, i.e. in total signature
  (13,1), NOT IN THE ADOPTED SIGNATURE. In (7,7) the sign change of the link
  needs the so(2,3)-type base, where the corresponding harmonic is a
  finite-dimensional non-unitary multiplet and no reduction was done.
- EXISTENCE IS NOT PURELY DISCRETE: above the threshold a solution
  normalisable at both ends exists for every value of the constant
  (continuum above, discrete set below).
- THE DISCRETE SET IS FRAGILE. It rests on a decay margin proportional to
  the small constant, arising only from the difference of two curvature
  eigenvalues. A normal first-jet term of relative size about one part in a
  thousand to five parts in a thousand either removes the decaying pair or
  gives a solution for every value of the constant; at fibre parameter 1/5
  the margin vanishes; it survives only for the natural measure; the values
  move in proportion to the leg coefficients, and by an estimated ten per
  cent with the true link in place of the leading-order one (inferred). The
  many-digit enclosures describe the leading-order truncated model only.
- CORRECTED SIDE NOTE: the weight of the solutions near the sign change is
  about 2 to 3 per cent, and the far tail carries 45 to 67 per cent, not the
  figures recorded by the study, whose tail estimate sampled an oscillating
  density near a minimum. "Not concentrated at the sign change" stands.
- THE TRANSVERSE STATEMENT IS ONLY SUGGESTIVE. Signature (6,3) is kinematic:
  it is the signature of the only invariant quadratic form on the nine shape
  directions, so every invariant scalar has it; "no normalisable transverse
  profile" does not follow from it.
- THE LOW-CURVATURE STATEMENT BEARS ON THE DRAFT ONLY THROUGH OUR
  IDENTIFICATIONS. It is true of this link; the draft's sentence concerns a
  stylised link given by the scalar curvature of the total space and does
  not define its "low" regime as a large base radius.

Reading after verification: the discrete set is most probably an artefact of
the truncation, by inference from its fragility and not by a computation of
the full problem. What would decide it is the regular end without
truncation (the flat-base problem at vanishing base momentum on the
ten-dimensional fibre with shape dependence kept). NOT DONE.

Not checked by the verifier: this study's interval certification and cone
lemma, the frozen shells, the projected member, the negative controls, the
special values in the next harmonic.

## Follow-up exploration: the regular end without the truncation (2026-12-15)

Scripts, logs, the expectations written before computing and the notes are
in `studies/phase683_curved_base_fermion_slice_audit_001/followup_exploration/`.
This is an exploration in floating point with sampling. It has NOT been
independently re-derived and is not part of the study's checks.

Setting: sphere version only, flat base, zero base momentum, total signature
(13,1), fibre parameter 1/2, the full 1920-dimensional value space, all ten
fibre directions kept, plain member with the leading-order link, both
Clifford signs. The tool is an exact plane-wave reduction on the fibre
(verified on the operator by finite differences to a relative defect of
about 1e-12), which turns the equation into a 1920 x 1920 matrix depending
on a shape parameter.

Findings:

- The value space contains no vector invariant under the fibre isotropy
  group, so no section independent of the fibre shape exists. The slice
  truncation of the study is therefore never exact.
- With the shape part deleted the reduction reproduces the study's
  exponents for both signs.
- With the shape part kept, every complex scaling weight admits solutions
  (1920 shape parameters each; checked at six targets).
- Other sign: over the sampled shape parameters the real parts of the
  exponents fill an interval about zero; decay rates accumulate at zero
  (proportional to the constant and inversely to the shape parameter at
  large values of it); the number of decaying modes varies between 448 and
  704 of 1920.
- Recorded sign: exponents off the imaginary axis exist when the constant
  is below a threshold (eps about 0.00574 at vanishing shape parameter) and
  none was found above it. "Nothing normalisable" is thus not protected
  either.
- First-jet system: the truncated exponents remain only on modes with no
  value part; on exact solutions the dropped normal-derivative term has the
  size of the kept term (median ratio 1.0 to 2.9).

Reading: the two-ended condition of the study is not a finite matching
problem once shape dependence is kept, and it does not select the discrete
set. On this evidence the discrete set is an artefact of the truncation.
Whether the full equation has normalisable solutions is undecided.

Not done: the Lorentzian fibre, the other series of shape dependence, higher
jets, exact arithmetic, non-zero curvature, the irregular end, the
next-to-leading link, other fibre parameters.
