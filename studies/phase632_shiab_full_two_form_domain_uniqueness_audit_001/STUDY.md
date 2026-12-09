# Phase632: the eq-9.3 Shiab family on the full two-form domain

Exact-algebra audit. It tests the 2021 draft's own statements about its
contraction operator (Section 8, eq 8.1, Definition 8.1, eq 9.2-9.3 and the
remarks around footnote 10) and the earlier partial repo results of
Phases 590/591/592/595, all of which restricted the input to Riemann-type
curvature. Here the input is a general ad-valued two-form:

    Lambda^2(R^{7,7}) (x) u(64,64),   real dimension 91 * 16384 = 1490944,

and the output is Lambda^1 (x) u(64,64) (the (d-1)-form of eq 9.2 mapped back
by the inverse Hodge star), real dimension 229376.

No operator is selected, no source law is promoted and no physical claim
follows. Mismatches and non-uniqueness are results. Everything is pointwise
algebra at epsilon = identity.

## Conventions (unchanged from Phases 590-592)

Signature (7,7), sigma_a = +1 for a = 0..6 and -1 for a = 7..13;
gamma_a gamma_b + gamma_b gamma_a = 2 sigma_a delta_ab; increasing-order blades
e_J; Omega = gamma_0...gamma_13, Omega^2 = 1; Hodge star
star(theta^I) = shuffle(I,Ic) prod_(i in I) sigma_i theta^Ic. Brackets
C(X,Y) = XY - YX and A(X,Y) = i(XY + YX) with the ordinary wedge.

The real form u(64,64) is spanned by f_J = phase(|J|) e_J with phase 1 for
grades 1,2 mod 4 and i for grades 0,3 mod 4 (Phase590, draft eq 8.5-8.6).
The program builds every coefficient in this basis and checks that all of
them are real. Hence the complexified operator is the real operator tensored
with C and every rank below is a REAL rank on Lambda^2 (x) u(64,64).

## The family and all readings

Phase595 certified that Definition 8.1's invariant spaces are exactly
two-dimensional in degrees one and two:

    Phi1 = (a + b Omega) G,        G      = sum_a theta^a gamma_a,
    Phi2 = (c + i d Omega) Gamma2, Gamma2 = sum_(a<b) theta^ab gamma_a gamma_b,

a,b,c,d real. The eq 9.3 shape, mapped to one-forms, is

    S(F) = star^-1( [Phi1 ^ star F]_X1
                    - (1/2) star [Phi1' ^ star [Phi2 ^ star F]_X3 ]_X2 ).

Readings taken from the Phase591/592 studies:

- bracket occurrence choices (X1,X2,X3) in {C,A}^3: eight readings. The four
  with X1 = X2 (CCC, CCA, AAC, AAA) are the "tied" primary family of
  Phase591/592; the other four are the "untied" enlarged diagnostic.
- Phi1 occurrences: tied parameters (Phi1' = Phi1) or untied parameters
  (Phi1' = (a' + b' Omega) G independent of Phi1).

Every such member is a linear combination of 20 base operators:

- first[G or Omega G; C or A]                                 (4),
- second[outer G or Omega G, C or A; inner Gamma2 or
  i Omega Gamma2, C or A]                                    (16),

with coefficient vector (a, b, a'c, a'd, b'c, b'd) placed on the six base
operators of the reading. A "two-term member" is one reading with one
parameter choice. Eq 8.1 also says "or perhaps a sum of such terms"; the
"span" is therefore reported separately: all linear combinations of the 20
base operators. Statements about two-term members and about the span are
never mixed.

Linear properties of S are linear in the 20 coefficients. For each property
the program accumulates, over the full domain, the row space of constraints
on the 20-vector (exact rational row reduction). The solutions are the
orthogonal complement. Inside one reading the constraints become a linear
system A(c,d) x = 0 in x = (a,b) or (a,b,a',b') whose solvability is decided
by exact polynomial minors in (c,d).

## Why the computation covers the whole domain (no sampling)

Give theta^I (x) e_J the multi-parity K = I xor J (a subset of the 14
axes). Each term of the literal chain (wedge with theta^a gamma_a or
theta^ab gamma_a gamma_b, Hodge stars, Clifford brackets, left
multiplication by Omega) either preserves K or replaces it by its
complement. Therefore every base operator maps the span of the 182 inputs
with multi-parity in {K, K^c} into the span of the 28 outputs with
multi-parity in {K, K^c}. Domain and codomain are the direct sums of these
8192 block pairs, so

    rank S = sum over block pairs of rank(S restricted to the pair),

and the same holds for any subspace that is itself a sum of block pieces
(each ad-degree sector Lambda^2 (x) Lambda^k is one).

This is not assumed: while building each block the program checks, for all
1490944 basis inputs and all 20 base operators, that every output term lands
in the block (check `block-decomposition-closed`). All ranks, kernels and
selector row spaces are then computed on all 8192 block pairs, i.e. on the
complete domain. No permutation symmetry is used; the program only observes
(and checks) that block ranks depend on min(|K|, 14 - |K|) alone.

The same pipeline runs unchanged in signature (3,3) (same real-form phase
pattern, Omega^2 = 1), where a dense 384 x 960 brute force built from an
independently coded literal star/bracket chain reproduces every rank and
every selector row space.

## Decomposition of the domain

ad = u(64,64) = sum_k (degree-k part), k = 0..14. For the orthogonal group

    Lambda^2 (x) Lambda^k = [2,2,1^(k-2)]            Cartan ("Weyl analogue")
                          + [2,1^k] + [2,1^(k-2)]    hooks H_(k+1), H_(k-1)
                          + Lambda^(k+2) + Lambda^k + Lambda^(k-2),

and Lambda^1 (x) Lambda^m = H_m + Lambda^(m+1) + Lambda^(m-1). The Cartan
type does not occur in the codomain, so by Schur's lemma EVERY equivariant
map kills it. For k = 2 it is the Weyl tensor (dimension 3080); the
Riemann-type subspace is [2,2] + [2] + [0] (3185).

The program computes ker(contraction) intersect ker(wedge) blockwise (the two
grade-changing parts of the left Clifford contraction
theta^ab (x) Y -> theta^b (x) gamma^a Y - theta^a (x) gamma^b Y), checks that
its dimension in every sector equals the so(14) Weyl dimension formula, and
checks that all 20 base operators annihilate it. For real u(64,64)-valued
forms the left-Clifford-trace-free condition is the same space (apply the
anti-involution), so this is the only reading of "Weyl analogue" that is an
invariant subspace killed for structural reasons.

For each member and sector the table lists rank, kernel dimension, the rank
on each of the three form-type components (explicit invariant lines in each
block, from the metric adjoints of the Clifford maps) and the remaining hook
rank. Because distinct isotypic types have independent images, sector rank
= form-type rank + hook rank, and the hook rank must be a sum of hook
dimensions (halves allowed only for the self-dual type); this is checked.

## Selectors (candidate "natural properties")

1. killsCartan: S kills ker(contraction) intersect ker(wedge). Prediction:
   automatic.
2. killsKerContraction: S kills everything whose metric contractions vanish,
   i.e. S factors through the Ricci-like contraction (the literal reading of
   "preserves only the analogues of Ricci and scalar").
3. killsKerWedge: the same with the dual (wedge-type) contraction.
4. gaugePerpSymbol: i_xi S(xi ^ alpha) = 0 for all covectors xi and all
   alpha in Lambda^1 (x) ad. Since ker(xi ^ .) on two-forms is {xi ^ alpha},
   this is exactly the condition that the symbol of F -> d_A^* S(F) factors
   through the symbol of the Bianchi operator: the principal part of
   "the Bianchi identity guarantees gauge perpendicularity" (draft 8.2).
5. helmholtzPrincipalAnti: g(beta, S(xi ^ alpha)) = -g(alpha, S(xi ^ beta))
   with the Phase592 pairing (metric on forms times -ReTr(XY)/128). This is
   Phase596's principal condition for K(F_A) to be an Euler derivative, which
   eq 9.7 needs. The opposite sign is recorded as helmholtzPrincipalSym.
6. cubic Helmholtz rows: g(alpha, S([beta,gamma])) symmetric under
   alpha <-> beta, on a declared finite sample of triples. These are
   NECESSARY conditions only, so "no common solution" is a proof while a
   surviving solution would not be.
7. einsteinMatchOnRiemann: S = -P(J - R G/2) on the 3185-dimensional
   algebraic Riemann space (the Phase592 target), P = a + b Omega.

## Known-answer controls

- Sign conventions against the frozen Phase592 `ExactAlgebra.cs` (linked
  read-only), including word-insertion products.
- Coefficient tables against the Phase592 literal Star/BracketWedge chain on
  every 211th basis input in (7,7) (sample) and against an independent
  literal chain on all inputs in (3,3) (exhaustive).
- Phase591's four component results and all twenty Phase591/592 slot
  formulas on all 3185 Riemann basis tensors; Phase591's two off-subspace
  decoys.
- Phase592's parameter constraint: for tied CCA the reproduced rows are
  a + b d = 0, b + a d = 0, minor d^2 - 1, kernels b = -a (d = 1) and
  b = a (d = -1).
- bracket(i gamma_jab, F^ab) is gauge-perpendicular by antisymmetry in
  (j,a); its anticommutator form is principal-Helmholtz antisymmetric and its
  commutator form symmetric. The selectors reproduce all three and reject the
  canonical first term alone.
- Cubic machinery: on coefficients commuting with gamma_012 the
  anticommutator contraction is an ad-invariant trace form, so its cubic
  rows must vanish there (with nonzero values); they do, and they fail on the
  general sample.

## Results (signature (7,7), full domain unless stated)

Evidence classes: [P] proved for the whole space; [F] computed exactly on
the full domain; [R] computed on the full Riemann subspace; [S] sample.

- [F] The 20 base operators span a 16-dimensional space; four linear
  identities relate second-term operators with Omega in both slots to those
  with Omega in neither.
- [P][F] Cartan components are annihilated by every member:
  1048812 of 1490944 dimensions, per ad-degree
  0,0,3080,18200,58968,128128,200200,231660,200200,128128,58968,18200,3080,0,0.
  This is the analogue of "Weyl is annihilated". It selects nothing.
- [F] No two-term member evaluated is surjective. Total ranks (of 229376):
  first term alone 229257; canonical tied CCA 229258; canonical untied CAA
  229271 (the largest seen); every chiral member 167922. A generic
  combination of the degree-three operators below is surjective (229376).
- [F] The canonical commutator first term is the metric contraction only on
  even ad-degree; on odd ad-degree it is the wedge-type map. At ad-degree 2
  the canonical tied CCA member has rank 1197 of 8281 = H_1 (104) +
  Lambda^2 (91) + Lambda^0 (1) + Lambda^4 (1001): it also keeps the
  antisymmetric and four-form parts that vanish on Riemann-type curvature.
- [F] killsKerContraction: 5-dimensional solution space,
  first[Omega G, C] plus the four second terms with inner [Gamma2, C]. In
  two-term form: commutator-first readings with a = 0 (Phi1 = b Omega G)
  and d = 0 in CCC/CAC, c = d = 0 in CCA/CAA. On Riemann-type curvature
  that is -b Omega J with no scalar term: not Einstein-like. It meets the gauge-perpendicular space only in zero.
- [F] gaugePerpSymbol: constraint rank 12 of 16, solution dimension 4.
  NO two-term member satisfies it, in any of the eight bracket readings,
  with tied or untied Phi1 parameters; this already holds on ad-degree-2
  inputs alone. The solution space is spanned by

      E3A      =  first[G,C]  - second[G,C;Gamma2,C] + second[G,A;Gamma2,A]
      E3C      = -first[G,A]  + second[G,C;Gamma2,A] + second[G,A;Gamma2,C]
      OmegaE3A, OmegaE3C  (the same with Omega G in the Phi1 slots),

  and the program verifies on every basis input and component that these
  equal bracket_A(i gamma_jab, F^ab), bracket_C(i gamma_jab, F^ab) and their
  Omega companions: single contractions with the degree-three invariant
  (equivalently its degree-eleven Hodge dual), expanded by
  gamma_jab = gamma_j gamma_a gamma_b - eta_ja gamma_b + eta_jb gamma_a.
- [R] On Riemann-type curvature E3A = -(J - R G/2), OmegaE3A =
  -Omega (J - R G/2), E3C = OmegaE3C = 0. So the gauge-perpendicular family
  is Einstein-like there for every P = alpha + beta Omega.
- [F] helmholtzPrincipalAnti: solution dimension 2, exactly
  (alpha + beta Omega) E3A. [S, necessary rows] the cubic rows have rank 16:
  no nonzero operator in the span satisfies the cubic condition, in
  agreement with the Phase596 theorem (which needs an ad-invariant bilinear
  times an invariant three-form).
- [R] einsteinMatchOnRiemann with P != 0: tied CCA only at d = +-1 with
  b = -d a (Phase592); CAA with c = 1 for EVERY (a,b); with untied Phi1
  parameters also CCA with (a',b') = -(b,a)/d and CAA with (a',b') = (a,b)/c.

### Answers

(a) Kill: the Cartan parts, always. Keep: member dependent; the image is
    never all of Lambda^1 (x) ad for a two-term member, and "Ricci and
    scalar analogues only" is false as stated off Riemann-type inputs.
(b) Not forced and not unique. Gauge perpendicularity excludes every
    two-term member and leaves a four-parameter family of three-term
    (degree-three) operators; principal Helmholtz leaves the two-parameter
    family (alpha + beta Omega) E3A, a continuous family, not a finite set;
    the cubic condition leaves nothing.
(c) Phase592's "chiral, non-invertible Phi1" weakens. It is forced only by
    the tied two-term restriction on Riemann-type inputs. On the full domain
    that member is not gauge-perpendicular, loses about 27% of the image
    (229258 -> 167922), and
    the operators that are gauge-perpendicular are Einstein-like for every
    P, invertible included.
(d) The Einstein-like form of eq 9.8-9.10 holds on Riemann-type inputs for
    the gauge-perpendicular family. First-order consistency in the sense of
    eq 9.7 holds only at principal order (E3A type) and fails at cubic order
    for the whole span. No two-term member has either property.

## Prediction log

Recorded before the first (7,7) execution: Cartan annihilation automatic
(confirmed); rank independent of invertible Phi1 (confirmed); chiral rank
drop (confirmed); contraction factoring forces a = 0 for commutator-first
readings (confirmed); principal Helmholtz has no solution in the span
(REFUTED: dimension 2; I had misread Phase596, whose theorem also uses the
cubic condition). A guess made after the (3,3) exploration, that canonical
CAA is gauge-perpendicular, was also refuted (the inner commutator term is
needed off Riemann-type inputs). The operator names E3A etc. and the
degree-three identification were found from the first computed solution
space and then verified exactly; they are post hoc, not prospective.

One check was corrected after its first run: the closed dimension count
91C(14,k) - 14C(14,k+1) - 14C(14,k-1) + C(14,k) for the Cartan part was
applied at k = 0 and 14, where the sector is a single form-type component
and the count does not apply. The independent Weyl-formula comparison had
passed at every k. The first output with the failing check was not kept as a
file; this note is its record.

## What each verdict means

- `terminalStatus` beginning `full-domain-audit-complete-einstein-member-not-forced`:
  all controls passed and the findings are as described above; the suffix
  carries the computed dimensions (gauge-perpendicular, plus principal
  Helmholtz, plus cubic).
- `...-findings-differ-from-recorded-narrative-...`: controls passed but a
  computed finding no longer matches the prose answers; read `findings`.
- `internal-control-failed` (non-zero exit): a known-answer or consistency
  control failed; no result should be used.
- `checks` contains controls and internal consistency only. Scientific
  outcomes are in `findings`, `derived`, `selectors` and the rank table.

## Limitations

- Pointwise algebra at epsilon = identity. Conjugation by epsilon, the
  non-parallel Phi under a general connection and the torsion terms change
  the lower-order parts of d_A^* S(F_A); only the principal symbol is
  tested. Symbol-level gauge perpendicularity is necessary, not sufficient.
- Phi1 and Phi2 range over the complete invariant spaces of Phase595. The
  degree-three (eleven) invariant space is not classified here; only the
  four elements generated by the family are identified.
- Ranks are exact at the listed members (20 parameter points in each of 8
  readings, one untied-parameter member, 8 span members). For tied members
  with a^2 != b^2 the total rank should not depend on (a,b): decomposing ad
  into its four chirality blocks Hom(S_e', S_e), the member is the a=1, b=0
  member composed with invertible block rescalings by a-b and a+b. This
  sketch was recorded before the run and confirmed at the listed points; it
  is not machine-proved. Special values of (c,d) beyond the listed points
  are not excluded.
- The cubic Helmholtz rows are a sample (5 axes, 64 blades, 24192000
  triples). They suffice for the negative conclusion only.
- "Natural property" is a choice. Four are evaluated; a different property
  could select differently.
- Not wired into the generator, traversal, scanners or integrity scripts;
  this study only writes inside its own directory.

## Resources

About 40 s wall on 4 threads (about 125 CPU s), peak working set under
0.5 GiB. Outputs: `output/shiab_full_two_form_domain_uniqueness_audit.json`
(full tables, per-reading solution analysis, small-signature results) and
`..._summary.json`. `promotedPhysicalMassClaimCount` = 0.
