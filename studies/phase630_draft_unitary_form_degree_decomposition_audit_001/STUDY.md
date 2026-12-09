# Phase630: draft unitary / form-degree decomposition audit

Exact-algebra audit of statements the April 2021 draft makes about its own
split-signature Clifford algebra, and of one published objection to them.
This is algebra about the draft's text. It produces no observable, no
calibration and no claim about nature. `promotedPhysicalMassClaimCount = 0`.

## What is tested

Source: `docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt`.

- Eq 3.18: the real Clifford algebra of signature (7,7) is R(128).
- Eq 3.26: so(64,64) "=" degrees 2,6,10,14 plus degrees 1,5,9,13 inside the
  real Clifford algebra.
- Eq 3.27: u(64,64) "=" Lambda^(4i+2) + i Lambda^(4i) + Lambda^(4i+1) +
  i Lambda^(4i+3) inside the complexified algebra, with the adjoint described
  in words as "composing the canonical automorphism with the reversal of
  order of all basis vectors". The draft's footnote 3 says this decomposition
  "was taken from a decades old file and should be checked".
- Eqs 3.21, 3.22, 3.24 are checked as by-products (closure, dimension, and
  nullity of the two chirality halves).
- The published response to the draft, section 3.1, states for definite
  signature that the adjoint bundle (fiber u(128)) is not isomorphic to the
  real exterior algebra bundle without complexifying, "from the fact that
  there is no natural vector space isomorphism between u(128) and the real
  Clifford algebra in dimension 14 (which is the algebra of 128x128 real
  matrices)". The audit asks what happens in signature (7,7), and reruns the
  identical code in both definite 14-dimensional sign conventions.

## Conventions

- Cl(p,q): generators 0..p-1 square to +1, p..n-1 square to -1.
- Representation: Jordan-Wigner on n/2 two-state factors. A positive
  generator is paired with a negative one where possible (X slot and i*Y
  slot, both real matrices); leftover equal-sign generators are paired as
  (X, Y), times i when the square must be -1. For (7,7) every generator, and
  therefore every blade, is a real signed permutation matrix (verified).
- Every matrix that occurs is monomial with entries in {0, +-1, +-i}. It is
  stored as a flip mask plus a phase exponent modulo 4 per column. Products,
  transposes, adjoints and comparisons are integer operations. No floating
  point, no tolerance, no eigen-decomposition.
- Blade e_I is the ascending ordered product of the generators in I. For an
  orthogonal basis this equals the antisymmetrized product, i.e. the image
  of the basis k-form under the Chevalley identification of the exterior
  algebra with the Clifford algebra.
- "H_minus" is the Hermitian form with e_a^dagger H = -H e_a for every
  generator; "H_plus" has e_a^dagger H = +H e_a. Both make every bivector
  anti-Hermitian. Each is found by exhaustive search over all blades (the
  blade with the required commutation pattern is unique).

## What the program verifies, per case

1. Clifford relations on full matrices; all blade-times-generator products
   against the signed multiplication law.
2. Linear independence of all 2^n blades, two ways. (a) Trace argument: if
   sum c_I e_I = 0, multiply by e_J^-1 and take the trace; e_I e_J^-1 is
   +-e_(I xor J) by the verified relations and every non-scalar blade is
   traceless (verified for all of them), so c_J = 0. (b) Direct: blades with
   the same flip mask have exactly orthogonal phase vectors (all pairs
   checked), blades with different masks have disjoint supports. Count 2^n =
   N^2, so the blades are a basis of the N x N matrices; if the
   representation is real, of R(N).
3. Real type. conj(e_a) = +-e_a; the unique blade C undoing those signs
   gives the antilinear structure J = C conj commuting with the algebra;
   J^2 = +1 means R(N), J^2 = -1 means H(N/2).
4. Spin commutant: the blades commuting with all bivectors are exactly 1 and
   omega. Since conjugation by a bivector maps each blade to +-itself, the
   commutant is span{1, omega}, so the invariant sesquilinear forms are
   H_minus times that span: two real dimensions of Hermitian forms, spanned
   by H_minus and H_plus.
5. Signature of each form from Hermitian, H^2 = 1 and the exact trace.
6. Degree table: for every blade, e_I^dagger H = eps H e_I with eps
   depending only on |I|; and that the H_minus adjoint is literally the
   matrix product "negate every generator and reverse the order", the
   H_plus adjoint literally "reverse the order".
7. Real Lie algebra of H-skew real blades, named from the form's
   compatibility with J (symmetric: so(p,q); antisymmetric: sp(N,R);
   quaternionic cases: sp(p,q) or so*(N)), with the dimension asserted.
   For literally real representations the same thing is redone directly
   with real bilinear forms and transposes and must agree.
8. Unitary algebra u(H): blades times 1 (eps = -1) or times i (eps = +1);
   each checked anti-Hermitian on full matrices; count N^2.
9. Which of the period-4 assignments "degree -> 1 or i" give a real span
   closed under the commutator (all ordered blade pairs), and the signature
   of tr(XY) on the traceless part of each closed span. That form is a
   positive multiple of the Killing form of the derived algebra, so its
   signature is an isomorphism invariant.
10. Equivariance of k-forms -> u(H), e_I -> phase(k) e_I, against an
    independently coded derivation action of so(p,q) on the exterior
    algebra (M_ab e_c = eta_bc e_a - eta_ac e_b extended as a derivation),
    for all bivectors and all blades on full matrices; and against
    conjugation by each generator (exterior power of minus a reflection),
    which covers all components of the spin group.

## Readings of the draft

- R1 (adopted): the four sums in eq 3.27 have upper limits 3,3,3,2 as
  typeset, they are direct sums, and the adjoint is the one the draft names
  (canonical automorphism composed with reversal). This is H_minus.
- R2 (recorded, not adopted): adjoint read as reversal alone. This is
  H_plus, a different invariant Hermitian form, also of signature (64,64).
  Its unitary algebra has real degrees 2,3 mod 4, so eq 3.27 would be wrong
  at every odd degree. The draft's wording does not support R2, and eq 3.26
  (which needs a symmetric form) is only consistent with R1.
- R3: fourth upper limit 3 instead of 2 adds only degree 15, which is
  empty. Same as R1.

No convention was changed after seeing a result. One engine assertion of my
own was wrong on the first run and is recorded here: I had asserted that
H_minus and H_plus always anticommute. That holds when the form blades are
odd (all split cases with odd half-dimension, including (7,7)); in the
definite controls and in (2,2) they are even blades and commute. The check
now asserts "anticommute exactly when the form blade is odd". This concerned
only the side remark about combinations of the two forms; no draft verdict
depended on it.

## Verdict meanings

- `draft-eq-3.26-3.27-confirmed-all-degrees...`: under R1 every degree
  0..14 agrees with the computation, dimension totals are 8128 and 16384.
- `...mismatch-recorded...`: at least one degree disagrees; the per-degree
  table names them. A mismatch is a result, exit code still 0.
- `...-real-spin-equivariant-identification-with-exterior-algebra-exists`:
  the map of item 10 is an exact equivariant real-linear bijection onto
  u(64,64).
- `internal-check-failed` (exit 1): a structural or known-answer check
  failed; nothing about the draft may be concluded.

## Argument for the objection (proof level)

The H-adjoint X -> H^-1 X^dagger H is an antilinear anti-involution of the
complexified algebra. It maps real blades to +-themselves, so it preserves
the real algebra and each form degree. Therefore
u(H) = {anti-self-adjoint real elements} + i {self-adjoint real elements},
and X -> X_anti + i X_self is a real-linear bijection from the real Clifford
algebra onto u(H). It needs no basis. It commutes with conjugation by any
product of vectors, because that conjugation commutes with the adjoint and
with multiplication by i. Composed with the Chevalley identification it is
an equivariant real-linear bijection from the real exterior algebra onto
u(H). Nothing in this argument uses the signature. The computation confirms
it on every basis element for (7,7), (0,14) and (14,0).

What genuinely fails, in every signature: the bijection is not a Lie
algebra or associative algebra map (Killing signatures differ; u(64,64) is
not a subalgebra of R(128) at all), and it is equivariant only for the spin
group: the full unitary adjoint action does not preserve form degree (exact
witness in the output).

## Limitations

- The objection's final conclusion, that a specific operator of the draft's
  section 8 cannot be defined without complexifying, is NOT settled. Only
  its stated premise is tested. Whether a given contraction maps the real
  form u(64,64) to itself is a separate computation.
- The underbrace labels of eq 3.26 are checked by dimension only.
- Statements about forms strictly between H_minus and H_plus, and the
  remark that the group in R(128) is the orthogonal group rather than its
  spin double cover, are inferences recorded in the output notes, not
  computed checks.
- Equivariance is a statement about fibers (representations). The bundle
  statement follows because the draft's principal bundle is induced from
  the spin frame bundle (eq 3.32); no global topology is examined.
- Definite-signature controls use a complex representation, so their real
  forms are obtained through the real structure J rather than by a direct
  real-matrix computation.

## Run

    dotnet build -c Release            (in this directory)
    dotnet run --no-build -c Release --project studies/phase630_draft_unitary_form_degree_decomposition_audit_001/Phase630DraftUnitaryFormDegreeDecompositionAudit.csproj

Outputs: `output/draft_unitary_form_degree_decomposition_audit.json` and
`output/draft_unitary_form_degree_decomposition_audit_summary.json`.
Runtime is a few seconds on one core.
