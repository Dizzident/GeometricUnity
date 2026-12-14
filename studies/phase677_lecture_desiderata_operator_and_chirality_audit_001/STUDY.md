# Phase677 - the author's stated requirements on the contraction operator and his chirality assignment, imposed on the operator span and on the two printed fermionic equations

OUR analysis of statements in three texts by the same author (the April 2021 draft, the 2013 lecture, the 2025
lecture). Pure algebra of the stated setting. Exact arithmetic in every verdict. No measured value, no unit, no
comparison with observation; nothing here is a statement about nature and nothing is promoted.

Negative controls: `P677_MUTATE=1..6` (one deliberate error each; no output is written). Expected and actual
failing checks: 1: A4, A5, A6, A7, B1, C2, C3, D2, D3, D4, D5, F2, F3; 2: A2; 3: D1-D5; 4: F2; 5: B2; 6: E1
(plus the verdict check each time).

Terminal status of the recorded run:
`lecture-desiderata-audit-complete-span-narrowed-to-a-two-dimensional-family-ratio-free-nilpotency-alone-selects-nothing-chirality-assignment-favours-eq-9-18`,
27 of 27 checks, about 5 seconds, peak working set about 150 MiB, at most 4 worker threads.

## 1. What is recorded, in one paragraph

The draft does not determine its contraction operator; phase632 found a 16-dimensional span of operators of the
printed shape. The 2013 lecture states requirements the draft does not state: the operator applied to the curvature
should carry the information of Einstein's tensor at zero displacement; it should remove the Weyl part; a remark
that it is "a derivation"; and a structural principle (the fermions sit in a complex whose failure to be nilpotent
should be exactly the generalisation of the Einstein equations). The 2025 lecture states a chirality assignment
(zero-forms in the positive half-spinors, one-forms in the negative ones). This study imposes all of these on the
span and on the draft's eqs. 9.16 and 9.18.

Result, bluntly:

- The nilpotency principle alone selects nothing (three readings, section 5).
- The Weyl requirement and equivariance hold for every member of the span and select nothing.
- The Einstein requirement, read strictly (proportional to Ric - R g/2), excludes the commutator-type members, which
  are ZERO on Riemann-type curvature; the literal derivation remark selects exactly those. The two statements
  exclude each other inside the gauge-perpendicular family.
- Gauge-perpendicularity (16 to 4, known from phase632) and formal self-adjointness (whole span to 2, known from
  phase668) give the two-dimensional real family (alpha + beta Om)E3A. The Einstein requirement lands on the same
  family independently. So relative to the 16-dimensional span the author's requirements narrow the operator
  blocker to two dimensions; relative to phase668 nothing further is narrowed. beta/alpha stays free.
- The chirality assignment supports the pairing of eq. 9.18 read literally and shows that the labels of eq. 9.16
  cannot be read uniformly.
- QUALIFICATION found by the port (section 6.4): in the whole span the literal derivations form a 4-dimensional
  space that also contains the contraction commutator [g^a, F_aj], which returns the Ricci tensor. "Derivation
  contradicts Einstein" is therefore true inside the gauge-perpendicular family and under the strict reading, not in
  the whole span under the weak reading "the Einstein tensor can be recovered".

## 2. History

- 2026-12-14: a source audit read the two lectures (public pages, extracted to local text files outside the
  repository) and the draft's text mirror.
- The same day the question was explored in Python outside the repository (exploration x678: exact Gaussian-rational
  coefficient tensors for the span; integer matrices on the 128-dimensional spinor with modular ranks; one random
  curvature tensor; symbolic block determinants). Its expectations, written before its own run, are copied verbatim
  as `predictions_before_run_x678.txt` (no word had to be replaced); its scripts are in `exploration_scripts/`
  (scripts only; its outputs and notes are not copied).
- This study is the exact port and re-derivation in C#. Its own expectations (`predictions_before_run.txt`) were
  written before the program was built; the items marked [reproduce] there were not blind (the exploration's
  outputs had been read), the items marked [new] were.

## 3. Sources and fragments

Draft: `docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt` (repository). 44 fragments are
machine-checked at their lines by check E4; they are listed in the output table `draftFragmentsMachineChecked`.
The mirror prints the contraction operator as `}`, varpi as `$` and capital omega as the ohm sign.

Lectures: the transcripts are NOT in the repository and are not read by the program. The fragments below are short
verbatim quotations, **as extracted on 2026-12-14; not machine-checked by the program**. Line numbers refer to the
local extraction files

- OX: `/tmp/claude-1000/s/072839315055/scratchpad/sources2/a1/oxford_folded.txt`
  (2013 lecture, edited transcript; public page https://geometricunity.org/2013-oxford-lecture/ )
- UC: `/tmp/claude-1000/s/072839315055/scratchpad/sources2/a3/portal_folded.txt`
  (2025 lecture, machine transcript; public page
  https://theportal.group/from-dark-to-geometric-energy-a-sector-of-geometric-unity/ )

(The second address is given because it was asked for; it contains a word this study otherwise avoids in its own
prose. It appears only here.)

| source:line | fragment (verbatim, as extracted on 2026-12-14; not machine-checked by the program) | used for |
|---|---|---|
| OX:470 | `together with trivially associated invariants that come from using the Hodge star operator on the forms.` | the Hodge-dual invariants |
| OX:470 | `I’m not going to deal with them.` | the Hodge-dual invariants are set aside (reading: beta = 0) |
| OX:478 | `[\text{Ad}(\varepsilon^{-1}, \Phi), \eta]` | the operator as ONE bracket with an invariant (right-hand side of the displayed formula) |
| OX:480 | `In the Lie algebra piece, I can either take a Lie product, or because I’m looking at the unitary group there’s a second possibility` | commutator or anticommutator |
| OX:481 | `using anti-commutators rather than commutators.` | the Jordan product |
| OX:481 | `I’m going to use a “magic bracket” notation` | the bracket type is left open |
| OX:484 | `\Omega^i(ad) \rightarrow \Omega^{d-3+i}(ad)` | degree map: the invariant has degree three |
| OX:497 | `the bracket respects the action of the gauge group` | equivariance |
| OX:516 | `this contains all of the information, when \(\pi\) is zero, in Einstein’s tensor.` | the Einstein requirement |
| OX:517 | `+ *T_{\varepsilon, \pi} = 0` | the displayed equation ends with the star of the displacement |
| OX:519 | `This operator should shear off the analog of the Weyl curvature just the way the Einstein’s projection shears off the Weyl curvature` | the Weyl requirement |
| OX:523 | `These two tensors together should be exact, and this tensor on its own should be exact.` | exactness remark |
| OX:533 | `together with a copy of the 1-forms tensored in the spinors.` | matter content: zero-forms and one-forms in the spinors |
| OX:537 | `the exterior derivative coupled to a connection, but in the case of spinors we’re going to put a slash through it. Let’s make this the identity.` | the identity leg |
| OX:540 | `the obstruction to it being a true complex—to nilpotency—should be exactly the generalization of the Einstein equations` | the nilpotency principle |
| OX:543 | `And if shiab is a derivation, you can start to see that that’s going to be curvature, so you want something like \(F_A\) followed by shiab over here to cancel.` | the derivation remark |
| OX:546 | `So I’m going to take minus the derivative with respect to the connection` | the second derivative operator |
| OX:549 | `The difference between them has been to be a zeroth-order, and it’s going to be precisely the augmented torsion.` | two connections, A - B = T |
| OX:555 | `There are going to be plus and minus signs` | signs |
| OX:555 | `I’m not able to keep that straight.` | signs not kept straight |
| OX:557 | `the differential operators fall out and you’re left with an obstruction term that looks like the Einstein field equation.` | the nilpotency principle |
| OX:564 | `\(\Omega^0(ad)\), \(\Omega^1(ad)\), direct sum \(\Omega^0(ad)\), \(\Omega^{d−1}(ad)\), and it’s almost the same operators.` | the bosonic twin has an extra zero-form summand |
| OX:567 | `You’ve got two somatic complexes, right? One of them is Bose, one of them is Fermi.` | two complexes |
| OX:576 | `*d_A^* \zeta = *\nu` | first fermionic equation: an undifferentiated nu |
| OX:579 | `+ *\zeta = F_A` | second fermionic equation: a star-zeta term on the left |
| OX:580 | `+ *\nu $$` | second fermionic equation ends with a star-nu term (degree-inconsistent if read literally) |
| OX:582 | `I guess I didn’t write them in` | derivatives not written |
| OX:583 | `two of these terms are zeroth-order, three of these terms would be first-order` | orders of the terms |
| OX:585 | `These are two separate equations, right?` | two equations |
| OX:643 | `as long as there were cross terms these two halves would talk to each other.` | cross terms between the halves |
| OX:773 | `I think this would be sort of analogous, if I’m not mistaken, to trying to take the Ricci curvature from the entire Riemann curvature.` | what the displayed example is said to do |
| OX:774 | `you can choose the shiab operator to be bespoke and get the contractions that you need.` | many operators; the choice is left open |
| UC:173 | `zero forms valued in the positive spinors, direct sum one forms valued in the negative spinors` | the chirality assignment |
| UC:179 | `you can take the ordinary de Rham sequence tensored with spinors.` | the rolled sequence |
| UC:180 | `if you can find some way of filling in this middle map` | the middle map |
| UC:184 | `This thing here is the rolling up of what would normally be an elliptic sequence if there is no obstruction` | the rolled sequence |
| UC:185 | `which takes a two form- valued in the spinors and maps it back into one forms valued in the spinors.` | the spinor operator: two-forms to one-forms |
| UC:186 | `then you knock it back from two forms to one forms with this ship-in-a-bottle operator` | the spinor operator |
| UC:187 | `you want a zero in a, um, self-adjoint operator that looks like that in order to get wildly different eigenvalues.` | a zero block is wanted |

Flagged, not repaired, not used: OX:493 ("3 + i", an answer to a question; garbled against OX:484); UC:180 (a
number of dimensions, garbled); OX:517 has "eta" in one subscript where "pi" is expected. The 2013 lecture says
(d-1)-forms where the 2025 lecture says one-forms; the two differ by a Hodge star.

NOT AVAILABLE: the board diagrams of the complex shown in the 2013 lecture. The maps of the complex are
reconstructed from the narration. This is the main unresolved item (section 9).

## 4. Conventions

- n = 14, eta = diag(+1 x 7, -1 x 7); g_a g_b + g_b g_a = 2 eta_ab; Om = g_0 ... g_13, Om^2 = +1, Om anticommutes
  with every generator. Blades e_J are products of generators in increasing order.
- An operator on algebra-valued two-forms is stored as the coefficient tensor of two-sided multiplications,
  O(F)_j = sum over a < b of c e_I F_ab e_K, on the key (j, a, b, I, K). The module is faithful and the algebra is
  the full 128 x 128 matrix algebra (check A1), so the two-sided multiplications are linearly independent: an
  operator is zero exactly when its table is empty. This is what makes "for all F" statements exact.
- L(F)_j = sum over a < b, j not in {a,b}, of g_j g^a g^b F_ab; R(F)_j = F_ab g_j g^a g^b; L' = Om g F; R' = F Om g.
  E3A = -(L+R), E3C = i(L-R), OmE3A = -(L'+R'), OmE3C = i(L'-R') (the names of phase668).
- The 16 two-sided multiplications: c_left[P] = P g^a F_aj, c_right[P] = F_aj P g^a, LL[P] = P g_j g^a g^b F_ab,
  RR[P] = F_ab g^a g^b g_j P, LR[P;Q] = P g_j F_ab Q g^a g^b, RL[P;Q] = Q g^a g^b F_ab P g_j, with P, Q in {1, Om}.
- The 20 raw operators are those of the LINKED phase632 tables (read-only source `Core.cs`); true value = table
  value / 2 on the real basis f_J. They are converted to coefficient tensors and compared with the tables on every
  one of the 417,464,320 (operator, pair, component, basis element) inputs (check A2).
- Real structure of the unitary-type real form: degrees 1, 2 mod 4 real, degrees 0, 3 mod 4 times i (phase632's
  phase rule); the conjugate of c U (x) W is conj(c) eps_U eps_W W (x) U.
- Riemann-type curvature: F_ab = (1/4) R_abcd g^c g^d; Ric_jk = eta^aa R_ajak.
- Pairing for the symbol transpose: B(s,t) = sum_j eta^jj (scalar part of s_j t_j).
- Frozen symbol: d -> p, s = p.p.

## 5. The nilpotency principle in three readings

Readings (ours; the board diagrams were not available):

- **C-A, plain two-step**: Om^0(S) --d_A--> Om^1(S) --O_S o d_A--> Om^(d-1)(S).
- **C-B, identity leg** (OX:537, OX:546, OX:564; draft eqs. 10.3, 10.7-10.9 transferred to spinors):
  delta_1 psi = (d_A psi, c' psi); delta_2(zeta, nu) = O_S(d_A zeta) + k1 *zeta + s F_A ^ O_0(nu) + k2 * d_B nu,
  A - B = T, s = +-1.
- **C-C, rolled** (UC:179-186; draft diagram 11.6): Om^0 --d_A--> Om^1 --O_S o d_A--> Om^13 --d_A--> Om^14.

How a member acts on spinors (check B1) [proved + exact]: a spinor-valued form is a column, so only left
multiplication acts. Left-only members: complex dimension 4, REAL dimension 0. "E3A on a spinor" and "E3C on a
spinor", read as "keep the left part", are both g_j^ab chi_ab up to -1 and i. The intertwiners from spinor-valued
two-forms to spinor-valued one-forms have dimension 4 at n = 14, all chirality-flipping (check B2) [exact by
characters; Weyl's character formula is used, not re-proved; brute force at n = 4 agrees].

- C-A (check C1): the second-order part vanishes for every algebraic operator [proved, antisymmetry]: selects
  nothing. Strict zeroth-order condition delta_2 delta_1 psi = O(F) psi for all F, psi: O must be left-only
  [faithfulness]; with gauge-perpendicularity span_C{L, L'}; in the real span: none.
- C-B (check C2): delta_2 delta_1 psi = O_S(F psi) + s c' F ^ O_0(psi) + (k1 + k2 c') * d_A psi - k2 c' * T psi.
  First-order terms cancel iff k2 = -k1/c'. Left over: L-part(F) psi + s c' R-part(F) psi + k1 * T psi (with c' = 1:
  (L + sR)(F) psi + k1 * T psi). Tied operator: s = +1 gives (alpha + beta Om)E3A, s = -1 gives
  (gamma + delta Om)E3C, real dimension 2 each [exact]; controls s = 0, 2, 1/3 give 0. The identity behind it is
  trivial (Phi(F psi) = {Phi,F} psi - F Phi psi = [Phi,F] psi + F Phi psi): the principle holds by construction
  for the bracket type matching the sign. NOT a selector by itself.
- C-C (check C3): the symbol of the third composite vanishes iff O_S = (a + b Om) g_j^ab: this is the
  gauge-perpendicularity selector of phase632 again. Symbol ranks 128 / 1664 / 128 at non-null covectors, 960 at
  null ones [exact over Q at representatives of the three orbit classes and at four further covectors; all
  covectors by equivariance (machine-checked, all 91 generators) plus the classical transitivity of the identity
  component of SO(7,7) on level sets and on the null cone, which is cited, not machine-checked].

## 6. The desiderata on the span

6.1 Span facts (checks A2-A7) [exact]: rank 16 with 4 identities; equal to the span of the 16 two-sided
multiplications; all 20 raw operators real; gauge-perpendicular part = span{L, R, L', R'} (condition rank 12);
none of the 20 raw two-term blocks is gauge-perpendicular; E3A = first[G,C] - second[G,C;Gamma2,C] +
second[G,A;Gamma2,A] in the linked tables; every member equivariant under all 91 generators; symbol antisymmetric
(formally self-adjoint) exactly on span{E3A, OmE3A}, symmetric exactly on span{E3C, OmE3C} (phase668 P2-10
recomputed on complete coefficient tensors).

6.2 Riemann-type curvature (checks D1, D2) [exact on a spanning set]: all 5565 Kulkarni-Nomizu products of the
symmetric basis tensors, whose exact rank is 3185 = n^2(n^2-1)/12. Every member gives
x Ric_j^k g_k + y R g_j + x' Om Ric g + y' Om R g with fixed (x, y, x', y'); the table is in the output
(`riemannTypeCoefficients`) and equals the exploration's. L and R: (1/2, -1/4, 0, 0); L', R': (0, 0, 1/2, -1/4);
E3A = -(Ric - R g/2) g; E3C = 0 = OmE3C.

6.3 Weyl (check D3) [proved from 6.2 + exact direct check on 696 Weyl parts]: every member removes the Weyl part.

6.4 Derivation readings (check D4) [exact: formal identities (sufficient) and evaluations on 64 basis inputs
(necessary) give the same dimensions]:

- literal, O([F,phi]) = [O(F),phi] + [F ^ O0(phi)]: in the gauge-perpendicular family exactly the commutator type
  (dimension 2), which is zero on Riemann-type curvature;
- mixed bracket, O([F,phi]) = [O(F),phi] + {F ^ O0(phi)}: exactly the anticommutator type (dimension 2);
- WHOLE span: literal derivations have dimension 4: E3C, OmE3C and the contraction commutators [g^a, F_aj],
  [Om g^a, F_aj]. The contraction commutator gives (x, y, x', y') = (1, 0, 0, 0): the Ricci contraction, no scalar
  part. It is not gauge-perpendicular and has neither a symmetric nor an antisymmetric symbol. The lecture says of
  its displayed example that it is "analogous ... to trying to take the Ricci curvature from the entire Riemann
  curvature" (OX:773); the displayed example carries the degree-three invariant (OX:484), whose commutator gives
  zero and whose anticommutator gives the Einstein combination. We record this and do not resolve it.

6.5 Table (check D5). Columns: Einstein-proportional on Riemann-type / zero on Riemann-type / gauge-perpendicular
/ real / literal derivation / mixed-bracket Leibniz / formally self-adjoint. Every row removes Weyl and is
equivariant.

| member | Einstein | zero | gauge-perp. | real | literal derivation | mixed Leibniz | self-adjoint |
|---|---|---|---|---|---|---|---|
| E3A | yes | no | yes | yes | no | yes | yes |
| OmE3A | yes | no | yes | yes | no | yes | yes |
| (1 +- Om)E3A | yes | no | yes | yes | no | yes | yes |
| E3C | no | yes | yes | yes | yes | no | no |
| OmE3C | no | yes | yes | yes | yes | no | no |
| E3A + t E3C (t = 1, 2 computed) | yes | no | yes | yes | no | no | no |
| L alone (complex) | yes | no | yes | no | no | no | no |
| the 16 two-sided multiplications | none | - | none | - | - | - | - |

Accounting of the narrowing [exact]: the Einstein requirement alone (strict) leaves a 14-dimensional subspace of
the span (12 of them zero on Riemann-type curvature); gauge-perpendicularity takes 16 to 4; antisymmetry of the
symbol takes the whole span to 2 with or without the Einstein requirement. Intersection of Einstein +
gauge-perpendicular + formally self-adjoint, or equivalently + the sign reading s = +1: (alpha + beta Om)E3A.
Nothing fixes beta/alpha. The chirally projected members are not singled out. READING: "I'm not going to deal
with them" (OX:470) read as beta = 0 gives plain E3A.

## 7. The fermionic equations against the chirality assignment

- eq. 9.18 read literally closes on {zeta-, nu+}: 960 equations for 960 unknowns (check E1) [exact pattern check
  on the 1920-component symbol at a covector with all components non-zero].
- eq. 9.16 as printed: 16 label conventions; exactly 2 are consistent, both with the nu labels opposite to the zeta
  labels; with a uniform label rule the printed matrix is inconsistent (row 1 applies a chirality-flipping and a
  chirality-keeping operator to zeta- and nu- in the same row). After relabelling, the first-order pairing is that
  of 9.18 and of the upper half of the draft's diagram 11.6 (checks E2, E4).
- The pair of equations of the 2013 lecture (OX:576, OX:579-580): the first-order part is consistent with the
  assignment; the zeroth-order terms (star-zeta, the identity leg, F ^ O_0(nu) for even F) land in the opposite
  chirality: on the chiral half they are extra algebraic equations, in the non-chiral system cross terms (E1).

## 8. The frozen symbol of the identity-leg variant (zero curvature, zero displacement)

M(p) on 1920 components: E_j = g_j^ab p_a zeta_b + k1 zeta_j + k2 p_j nu, E_nu = p^b zeta_b + c nu.

- det M(p) = (k2 s - k1 c)^128 (s - k1^2)^768 (144 s - k1^2)^64, sign +, for all p (checks F1, F2) [exact
  polynomial identity on both axis classes; all covectors by equivariance plus the classical fact that an invariant
  polynomial of one vector is a polynomial in p.p (cited, not machine-checked); exact spot checks at ten integer
  cases off the axes, including a null covector].
- eq. 9.18 literal (k1 = 0 = c, k2 = 1): 144^64 s^960, the value of phase673.
- the lower-right identity alone (k1 = 0): no shell.
- with the star-zeta term: zeros at s = k1 c/k2 (= -c c' with k2 = -k1/c'), s = k1^2, s = k1^2/144; k1, c, c' are
  not fixed by the complex [inferred from reading the texts].
- 144 = (n-2)^2 is the only parameter-free number; the same code gives 4 and 16 for n = 4 and 6 (check F3); the
  pattern for general n is inferred from three cases.

These are frozen-symbol statements. phase674 showed that the frozen shells of phase673 do not survive exact
reduction on the literal background. Nothing here is a statement about a spectrum.

## 9. Verdict, conflicts, what remains our choice, unresolved

The full texts are in the output (`verdict`, `conflicts`, `ourChoices`, `unresolved`). In short:

(a) the nilpotency principle alone selects nothing; (b) the Einstein requirement (strict) excludes the commutator
type; with gauge-perpendicularity and formal self-adjointness (or the sign s = +1) the span is narrowed to
(alpha + beta Om)E3A, which was already the self-adjoint locus of phase668; beta/alpha free; (c) for that family
phases 668, 671 and 672 apply unchanged (symbol kernel larger than gauge; solutions of the displacement equation
for every value of the constant; nothing propagates at beta = +-alpha); (d) the chirality assignment favours the
pairing of 9.18, the reading under which phase673 found frozen shells and phase674 no exact shell; (e) the frozen
determinant above.

Conflicts among the author's own statements: a zero block is wanted (UC:187; draft 2306/2309) versus the identity
leg (OX:537, OX:576; draft 2314-2315); full non-chiral spinors (draft 3363) versus the half-spinor assignment
(UC:173; draft 2606-2650, 3295-3297, 3537/3540); literal derivation (OX:543) versus Einstein (OX:516) inside the
gauge-perpendicular family; the draft's printed two-term shape is not gauge-perpendicular (0 of 20 blocks)
whereas the single bracket with the degree-three invariant (OX:478, OX:484) is.

Our choices: where the identity leg sits; that the operator on zero-forms is tied to the one on two-forms; the
sign s; reading the degree-inconsistent last term of OX:579-580 as "star d nu"; beta/alpha; the label convention
of 9.16; "acts on spinors" = "keep the left part"; the strict reading of the Einstein requirement.

Unresolved: the board diagrams of the 2013 complex were not available; its maps are reconstructed from narration.

## 10. Evidence classes

| class | where |
|---|---|
| proved (argument written here) | second-order part vanishes (C1); only left multiplication acts on a column (B1); faithfulness implies left-only (C1); Weyl removal from linearity in Ricci (D3); triviality of the identity behind C-B (C2) |
| exact, exhaustive | A1-A7, B1, C2, D1, D2, E1, E2, F1; conversion of the linked tables on every input (A2); all 91 generators (A6); all 5565 products (D1, D2) |
| exact at representatives + covariance (classical facts cited) | symbol ranks for all covectors (C3); determinant for all covectors (F2) |
| exact by characters (Weyl's formula cited) | intertwiner count at n = 14 (B2) |
| formal identity (sufficient) matched by evaluation on 64 pseudo-random basis inputs (necessary) | D4 |
| exact direct check on a subset (696 of 5565) in addition to a proof | D3 |
| modular | none |
| sampled in a verdict | none |
| inferred | the pattern (n-2)^2 for general n (three cases); that k1, c, c' are not fixed by the complex; which arrow carries the identity |
| reading | see "our choices" |
| not machine-checked | the 39 lecture fragments; the two classical facts; Weyl's character formula |

Upgrades over the exploration: modular ranks -> exact ranks; one random curvature tensor -> spanning set with exact
rank; 3 generators -> 91; intertwiner count inferred at n = 14 -> computed; derivation identities from one random
input -> formal identities with matching necessary conditions, and extended from the 4-dimensional family to the
whole span; reconstructed raw operators -> the linked phase632 tables themselves.

## 11. Disagreements with the exploration

Numbers, ranks, dimensions, coefficients, factors: none. One qualification (6.4) and three remarks (sign +;
normalisation of E3A in the linked tables; the derivation readings were only tested inside the family there) are
listed in the output table `disagreementsWithTheExploration`.

## 12. Failures and redefinitions

Of the exploration (from its notes): a wrong factor k1^128 in its expectation for the determinant, caught by hand
before output was seen; two symbol runs and two matrix runs killed for slowness (symbolic determinants; a symbolic
simplification; dense modular ranks; dense integer products); one run killed for a labelling-sign bug in R'; two
kill attempts with a wrong PID before the verified PIDs were used; an output file overwritten by a rerun; several
evidence classes not exact (listed in the output table `failuresOfTheExploration`); the board diagrams not
available.

Of this study (full list in `failuresOfThisStudy`): the first run failed E4 (8 fragments typed with the Greek
capital omega instead of the mirror's ohm sign); all computational checks passed on the first run, so six negative
controls were added afterwards (`P677_MUTATE=1..6`, no output written); two of them first crashed the program
instead of failing closed and guards were added; AN INTERMITTENT BUG was then found because the control runs
behaved inconsistently (the coefficient solver of D2 read its solution by position from rows whose order varied
between threads; it could only produce a failed or crashed check, never a wrong number; three complete runs had
passed before it was noticed; fixed, and the recorded run and all controls were then repeated several times with
identical results); a basis-dependent count in D4 was replaced; the commissioned
statements "derivation contradicts Einstein" and "genuine narrowing" were qualified; wording of D4, D5, E4 and the
verdict was changed with output in view; earlier outputs were overwritten.

## 13. Files

- `Program.cs` (checks), `Cl.cs` (Gaussian rationals, Clifford algebra on blades, coefficient tensors, exact
  elimination, polynomials), `Spin.cs` (spinor module, sparse matrices, exact ranks and determinants),
  `Family.cs` (the 16 + 4 operators; conversion of the linked tables), `Parts.cs` (characters, brute force,
  curvature, Leibniz identities), `Statements.cs` (fragment tables and recorded text).
- Linked read-only: phase632 `Core.cs` (operator tables, integer rank), phase665 `Exact.cs` (rationals, echelon
  form), phase666 `Report.cs`.
- Non-code file read by the program: only `docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt`.
- `predictions_before_run.txt` (this study, before the build), `predictions_before_run_x678.txt` (the
  exploration's, verbatim), `exploration_scripts/` (Python scripts of the exploration; not run by the program).
- Output: `output/lecture_desiderata_operator_and_chirality_audit.json` and `..._summary.json`.

Run (from the repository root; the build is of this project only):

    cd studies/phase677_lecture_desiderata_operator_and_chirality_audit_001 && taskset -c 0-3 dotnet build -c Release
    taskset -c 0-3 dotnet run --no-build -c Release --project studies/phase677_lecture_desiderata_operator_and_chirality_audit_001/Phase677LectureDesiderataOperatorAndChiralityAudit.csproj

## 14. What an independent verifier should re-derive first

1. The Riemann-type row of L: L(F)_j = (1/2) Ric_j^k g_k - (1/4) R g_j for F_ab = (1/4) R_abcd g^c g^d, and
   L = R there (so E3C = 0, E3A = -(Ric - R g/2) g). Everything in the verdict's item (b) hangs on it.
2. That the contraction commutator [g^a, F_aj] is a literal derivation and gives exactly Ric_j^k g_k (the
   qualification of section 6.4).
3. conj(L) = R for the unitary-type real form, hence "left-only and real = 0".
4. The 26 x 26 block of the frozen symbol on an axis: det(k1 + x A) = -(x^2 - k1^2)^12 (144 x^2 - k1^2).
5. The intertwiner count 4 at n = 14 by a route that does not use this study's Weyl-group sum (for instance the
   decomposition of S (x) S^* into exterior powers and of Lam^2 (x) Lam^1 into three irreducibles).
6. The transcription of eq. 9.16 (six first-order entries) against the draft page itself, not the text mirror.
