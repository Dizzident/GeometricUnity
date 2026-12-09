# Phase646: what role can the rest of u(64,64) have?

**This is our construction "in the spirit of" the April 2021 draft. It is not
the author's theory and the draft does not contain it.** The joined action of
phase644 uses 51 of the 16384 dimensions of the draft's structure algebra
u(64,64): spin(1,3) (first-order gravity) and so(6,4) (curvature-squared term
with a coset-dressed positive form). This phase asks whether any larger part
can be gauged consistently in that 4D construction (no wrong-sign modes,
positive energy, Lorentz invariance, no gauge anomaly with chiral fermion
content), and what happens to the parts that cannot.

Exact integer / Gaussian-integer arithmetic only; ranks and inertias by exact
elimination; no floating point. No measured quantity is used or predicted;
"massive shell" refers to a parameter of a quadratic form in arbitrary units.
`promotedPhysicalMassClaimCount = 0`. Not wired into the generator, traversal,
package or integrity surfaces.

Evidence tags: **proved** (short argument given), **computed** (exact; "full"
or "sampled"), **recalled** (standard, not re-derived), **inferred**,
**unresolved**.

## Conventions

Cl(7,7) with the phase637/644 split: tangent (1,3) = e0; e7, e8, e9, internal
(6,4) = e1..e6; e10..e13. Basis f_J = phase(|J|) e_J of u(64,64) (factor i
for degree 0, 3 mod 4: phase630). Block (p,q) = blades with p tangent and q
internal axes = Lambda^p(R^(1,3)) (x) Lambda^q(R^(6,4)); the graded tensor
product is handled by never factorising: every sign is taken from the Cl(7,7)
multiplication law. omega4, omega10 = tangent and internal volume elements.

Besides the linked blade arithmetic (phase637 `Alg`), this phase builds an
explicit 128-dimensional representation by monomial matrices (entries in
{0, +-1, +-i}), checked against the multiplication law on all 16384 x 14
blade-generator products. "Compact" = anti-Hermitian in it; theta0 = minus
Hermitian adjoint. "Family" = the left-handed multiplet (2,1) (x) S_int+ of
phase640 (S_int+ = 16-dimensional internal half-spinor).

## Results

### 1. Decomposition and the centraliser of Lorentz (computed, full; identification proved)

- Block table for all 55 pairs (p,q) in the output: dimension C(4,p) C(10,q),
  factor of i, compact / non-compact split, parity. Total 16384, 8192 compact.
- The centraliser g_int of spin(1,3) in u(64,64) is exactly the span of the
  blocks p = 0 and p = 4: **dimension 2048**. (ad of a tangent bivector maps
  blades to 0 or injectively to other blades, so the centraliser is spanned by
  blades: proved; the blade test is computed.)
- **g_int = gl(32,C) regarded as a real Lie algebra.** Computed: multiplication
  by omega4 preserves g_int with real coefficients, squares to -1 and is
  central; the centre is 2-dimensional, spanned by i (compact) and i omega4
  (non-compact, eigenvalues +-1 on the two 4D chiralities); derived algebra =
  the other 2046 blades; H exchanges the two chiralities. Proved from these:
  restriction to one chirality is a real-linear isomorphism of g_int onto the
  complexified internal Clifford algebra M(32,C). It is not u(16,16)+u(16,16)
  (that has a compact 2-dimensional centre).
- The p = 0 half is even under a spatial reflection and is u(16,16)
  (dimension 1024, compact 512, centre 1; a^2 + b^2 = 512 with a + b = 32
  forces a = b). The p = 4 half is odd (pseudoscalar generators).

### 2. Compact part, coset, dressing (computed, full on the structural identities)

- k_int = u(32), 1024; coset 1024. so(6,4) = block (0,2) lies in g_int; its 21
  compact generators lie in k_int.
- theta0 maps every f_J to +-f_J. [k,k] in k, [k,p] in p, [p,p] in k on all
  2048^2 pairs (and on all 16384^2 pairs of the whole algebra). Trace form on
  g_int (1024,1024,0), negative exactly on k; dressed form -tr(X theta0 Y)
  **(2048,0,0)**; Killing form (1023,1023,2), positive on p, negative on k.
- Lorentz acts trivially on g_int, so theta0 on g_int commutes with it and
  the 1024 coset fields are Lorentz scalars (proved).
- phase640 gauge engine: the dressed and coset forms are diagonal in the
  blade basis, so the symbol is a direct sum of single-generator blocks
  (proved from the computed diagonality). Per block: compact (2,0) at the
  null cone; non-compact with its coset scalar (3,0) at the massive shell;
  determinants c (w^2-k^2)^2 and c (w^2-k^2-m^2)^3. Totals for g_int:
  **2048 massless + 3072 massive polarisations, none of the wrong sign**;
  undressed (2048,2048). The full engine (405 variables) on the 90-dimensional
  algebra of item 3: (90,0) and (135,0).
- Not recomputed: non-linear invariance of the dressed action for g_int
  (phase640 did so(6,4); the construction uses only G, K and theta:
  **inferred**).

So at the level of the bosonic quadratic action alone, all 2048 dimensions
of g_int could be gauged. The obstruction is the fermions.

### 3. Action on fermions and the anomaly (computed, full; classification proved modulo one recalled fact)

- Even internal degree (1024 dimensions) preserves the family; odd internal
  degree (1024) exchanges S_int+ and S_int-. Image on the family: real
  dimension 512 = **gl(16,C)**; compact part 256 = u(16); parity-even part
  256 with 128 compact = u(8,8).
- Cubic invariant D = tr(X{Y,Z}) on the family: **non-zero** on u(16)
  (132096 of 262656 selection-rule-allowed basis triples), on every scalar or
  volume-element generator (trace non-zero: mixed gravitational), and on
  spin + centre (mixed abelian-spin-spin). Gauging the unitary algebra with
  one family is anomalous.
- D and the trace vanish identically on so(6,4) and on
  **(0,2) + (4,2) = so(6,4) + omega4 so(6,4) = so(10,C) as a real Lie
  algebra, dimension 90**, which is closed, acts faithfully on the family,
  has 45 compact generators (a compact so(10): the 21 of so(6)+so(4) plus 24
  from block (4,2)) and 45 non-compact ones. Monomial path cross-checked
  against dense 32x32 matrices on all 368550 triples.
- Extension table (algebra generated by so(6,4) and one more even block of
  g_int): only (4,2) gives a larger anomaly-free image. (0,8) and (4,8) act
  on the family exactly as (0,2), (4,2) (they differ only on S_int-). Every
  other block is anomalous.
- **Classification (proved from computed ingredients).** D is a complex
  polynomial for the complex structure omega4, so it vanishes on a real
  subalgebra h iff it vanishes on h + omega4 h, a complex subalgebra
  containing so(10,C). Computed: End(S_int+) = 1 + 45 + 210 under so(10,C),
  each irreducible (sign characters of the 45 bivector conjugations separate
  all 256 blade classes; brackets with bivectors act transitively on each
  degree class). So the complex subalgebras containing so(10,C) are
  so(10,C), so(10,C)+C, sl(16,C), gl(16,C), and only the first has D = 0 and
  zero trace. Real subalgebras between so(6,4) and so(6,4) (x) C are the two
  ends only (the adjoint of so(6,4) is absolutely irreducible: **recalled**).
  Hence **the anomaly-free gauge algebras acting on one chiral family and
  containing so(6,4) are exactly so(6,4) (45) and so(10,C)_R (90)**; if the
  generators must be even under spatial reflection, so(6,4) alone.
- Full spinor C^128 (both internal chiralities): D and the trace vanish
  identically on all of g_int (8392704 triples). The conjugate half cancels
  everything and makes the content non-chiral (32 + dual 32).
- 14D chiral half (two left-handed 16s): the even part is anomalous; blocks
  (0,2),(4,2),(0,8),(4,8) (180) are anomaly-free, and so is
  (0,2)+(4,2)+centre (92). Whether 180 is the largest there: **unresolved**.

Criterion used: the full cubic invariant must vanish, with no compensating
counterterm built from the coset scalars. With such terms only the
anomaly of the unbroken compact part would be an obstruction (**recalled**);
that weaker criterion is not analysed (**unresolved**).

### 4. Mixed blocks, p = 1, 2, 3 (computed + proved)

- Lorentz-invariant symmetric forms on Lambda^p(R^(1,3)): 1, 2, 1 dimensional
  for p = 1, 2, 3; inertia {1,3}, (3,3), {1,3}; for p = 2 every invariant
  form satisfies J^T S J = -S with J = omega4, J^2 = -1. On all 16 tangent
  blades: 8 symmetric, 2 antisymmetric invariants. Every block (p,S') is the
  same Lorentz representation as (p, empty) (98304 cases).
- Proved: a positive-semidefinite Lorentz-invariant form on u(64,64) has all
  14336 dimensions with p = 1, 2, 3 in its radical. **No block with a Lorentz
  index can have a positive curvature-squared term**, alone or in combination.
- Proved: no Cartan involution of any subalgebra containing spin(1,3)
  commutes with the Lorentz action (boosts have real ad-spectrum +-2:
  computed), so no coset dressing can repair this without breaking boosts.
- Closures (all finite-dimensional, fibrewise): with spin(1,3)+so(6,4), block
  (1,0) generates 45 + 10 (so(1,4) type), (3,0) 45 + 10 (so(2,3) type), (1,1)
  so(7,7); with g_int, any block with odd p generates all 16384, any with
  p = 2 the 8192 of even tangent degree. Table in the output.

### 5. First-order roles (computed, full, phase637 quadratic model)

Member E of phase637/644 with the connection valued in the core, the core
plus one of (1,0), (1,1), (2,2), (3,1), (3,0), and all of u(64,64)
(65536 components), frame tangent or tangent + normal:

- g_int (p = 0, 4): 0 entries in Q, 0 derivative couplings in every run. It
  drops out; the first-order term puts no constraint on the internal sector
  (unlike phase644's Omega member).
- Every component of every block with p = 1, 2, 3 is **algebraically
  determined** (rank Q = 57344 = 4 x 14336, kernel 0 on each block), there
  are **0 multipliers**, only (2,0) has a derivative coupling to the frame,
  and the residue stays (2,0). The mixed connections are auxiliary fields
  that vanish at this order; with sources they would give contact terms
  (**inferred**). They carry no degrees of freedom.
- Adding the unit-insertion (Holst-type) term: same with a tangent frame;
  with the 40 normal frame components kept, block (1,1) couples to them with
  a derivative and the residue becomes (10,12), modes of both signs.

### 6. Verdict for the 16384 dimensions

| part | dim | role |
|---|---|---|
| Lorentz (2,0) | 6 | first-order gravity; no positive curvature-squared form |
| so(6,4), block (0,2) | 45 | dressed gauge fields, anomaly-free with a chiral family |
| omega4 so(6,4), block (4,2) | 45 | optional: completes so(10,C)_R, anomaly-free, positive dressed form; generators are pseudoscalar |
| blocks (0,8), (4,8) | 90 | coincide with the two rows above on a family; independent only on S_int- |
| other even internal blocks | 844 | anomalous with chiral content |
| odd internal degree | 1024 | do not preserve a chiral multiplet |
| mixed, p = 1, 2, 3 | 14330 | no positive form; algebraic auxiliaries or absent |

**Plainly:** in a chiral 4D completion of this type, 51 dimensions of
u(64,64) survive as gauge symmetry if generators must be parity-even, 96 if
the pseudoscalar partners of so(6,4) are admitted. The remaining 1958
internal dimensions can be gauged only with the full spinor, which is
non-chiral; the 14330 mixed dimensions never. U(64,64) as a gauge group has
no consistent role here.

### 7. Controls (computed)

- Dense cubic invariant: non-zero for su(3), su(4), su(5) fundamental and the
  spin(6) half-spinor; zero for su(2), spin(4), spin(7), spin(8), spin(10).
- Cl(1,3) (x) Cl(2,0) and Cl(1,3) (x) Cl(3,1), end to end, plus brute-force
  dense linear algebra: centraliser in the unitary algebra 8 and 32 (= blade
  count), commutant in the full matrix algebra 2 m^2 complex (m = 2, 4, the
  Schur value for gl(m,C)+gl(m,C)), restriction to one chirality of real rank
  2 m^2: the unitary real form is gl(m,C).
- Cl(1,3) (x) Cl(4,2) and (x) Cl(6,0) through the monomial path: the internal
  spin algebra has a non-zero cubic invariant on its 4-dimensional
  half-spinor, as it must; (3,1): zero; (2,0): abelian, non-zero.

## Predictions

Written before any code (`predictions_before_run.txt`). P1-P4, P6, P9, P10
held. P5 held for the full spinor and for the 180-dimensional algebra; its
guess that nothing larger exists on the 14D chiral half is untested, and a
92-dimensional alternative not contained in it was found. P7 held (10 =
so(1,4) type, 91, 16384 / 8192). P8: g_int absent, full rank, no multipliers,
residue (2,0) held; the guess that block (3,1) couples to the normal frame in
member E was **refuted** (nothing couples; the normal frame drops out); a
coupling appears only for block (1,1) with the unit-insertion term, with the
guessed indefinite outcome.

Disclosure of changes after the first run (58/60): two control expectations
of mine were wrong and were corrected, not the computation: so(2) in
Cl(2,0) is abelian and has a non-zero cubic value; and for internal
signature (3,1) the parity-even part already acts on the half-spinor as
gl(2,C), so the "half the image" test applies to (6,4) only. The first-order
and closure numbers were observed on that run and then asserted.

## Limitations

- Classical, quadratic level, flat background. Anomaly = vanishing of the
  cubic invariant and trace on the stated fermion content; global anomalies,
  such compensation and the quantum status of the non-polynomial coset
  action are not addressed.
- "Family" is put in by hand as in phase640. Which eigenvalue is called left
  or S_int+ is a labelling; the computation uses one choice.
- The dressed action for so(10,C)_R is tested only through the structural
  identities and the quadratic symbol, not through sampled non-linear jets.
- Mixed-block statements concern forms on the adjoint. A mixed block could
  still appear through other first-order terms not in the phase637 family.

## Run

```
cd studies/phase646_large_unitary_algebra_role_completion_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase646_large_unitary_algebra_role_completion_001/Phase646LargeUnitaryAlgebraRoleCompletion.csproj
```

About 5 s, 4 threads, well under 1 GB. Outputs:
`output/large_unitary_algebra_role_completion.json`,
`output/large_unitary_algebra_role_completion_summary.json`.
Linked read-only: the phase644 link set plus phase644 `Gravity.cs`.
