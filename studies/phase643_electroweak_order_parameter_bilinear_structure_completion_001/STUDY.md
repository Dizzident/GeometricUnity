# Phase643: Electroweak Order Parameter and Fermion Bilinear Structure

**This is our construction "in the spirit of" the April 2021 draft. It is not
the author's theory.** The draft lists form degrees 0..10 on the normal fibre
among its bosonic fields and places a family in the 16; it gives no potential,
no vacuum, no reduction to a compact group and no fermion coupling matrices.
Everything below is built on our earlier assumptions: the compact reduction
to `k = so(6)+so(4)` (phase640, assumed) and the five-form vacuum `v0` with
stabiliser `h = su(3)+su(2)_L+u(1)_Y` (phase641).

**Claim boundary.** The study derives structural, dimensionless relations
among coupling coefficients of a constructed model. No quantity is in
physical units, nothing is compared with measurement in the program or its
outputs, and no relation is a validated prediction.
`promotedPhysicalMassClaimCount = 0`. Exact integer / rational arithmetic
only. Not wired into the generator, traversal, package or integrity surfaces.

Evidence tags: **computed** (exact, in code), **proved** (short argument from
computed ingredients), **recalled**, **inferred**, **unresolved**.

## Conventions

- `R^10 = R^6 + R^4`, `z_k = e_{2k} + i e_{2k+1}`; weights `w = (w0..w4)`.
  `B-L = -(2/3)(w0+w1+w2)`, `T3L = (w3+w4)/2`, `T3R = (w3-w4)/2`,
  `Y = (B-L)/2 + T3R`, `Q = T3L + Y`. As 10x10 generators:
  `Q = -(1/3)(L01+L23+L45) + L67`.
- Euclidean `Cl(10)` in Jordan-Wigner form, `C = g1 g3 g5 g7 g9`,
  `C g_a = -g_a^T C`. The bilinear is `psi^T C Gamma(phi) chi` on the 16
  (`S+`). All 16 states are left-handed fields: `u, d, nu, e` and the
  conjugates `u^c, d^c, e^c, N`.
- `v0 = Re(z0 z1 z2 z3 zbar4)` (phase641).
- "Doublet" = colour singlet, `su(2)_L` doublet, `|Y| = 1/2`. "Up-type"
  doublet: `Y = +1/2`, neutral component of weight `-e4`, pairs `u` with
  `u^c` and `nu` with `N`. "Down-type": the conjugate.

## 1. Doublet inventory (computed)

Complex doublets carried by one **real** form field of degree `k`
(= number of `(1,2,+1/2)` in the complexification; equal to the number of
`(1,2,-1/2)`); `Lambda^(10-k)` is isomorphic to `Lambda^k`:

| k | doublets | where |
|---|---|---|
| 0 | 0 | |
| 1 | 1 | `(1;2,2)` |
| 2 | 0 | |
| 3 | 2 | `(1;2,2)` and `(15;2,2)` |
| 4 | 1 | `(10;2,2)+conj` |
| 5 | 2 | `B2` and `B4`, both `(15;2,2)`; none in `W, CL, A1, A5` |

Counting, stated carefully: the bidoublet of a **real** 10 is 4 real
dimensions = **one** complex doublet. "Two doublets" is true only of a
complex 10 (two real 10s). The complex 126 has one doublet of each sign of
`Y`, in `(15;2,2)`; the real five-form (126 + conjugate) therefore has two.

Colour-triplet partners in the same `k`-pieces: `(6;1,1)` of the 10:
`(3,1,-1/3)` + conjugate. `(15;2,2)`: `(3,2,1/6)`, `(3,2,7/6)` + conjugates
(and `(8,2,+-1/2)`). Three-form `(6;3,1)+(6;1,3)`: `(3,3,-1/3)`,
`(3,1,-4/3)`, `(3,1,-1/3)`, `(3,1,2/3)` + conjugates. Five-form `A1, A5`:
`(3,1,-1/3)` + conjugate each. Full `h`-decompositions are in the output
table `doubletInventory`.

## 2. Electroweak vacuum

**(a) Stabiliser (computed at rational points; if-and-only-if proved by
transitivity).**

- Real 10: every nonzero value in the bidoublet has stabiliser
  `su(3)+u(1)` of dimension 9; in the neutral plane `span(e8,e9)` it is
  `su(3)+u(1)_em` with `Q = T3L + Y` exactly. **No charge-breaking alignment
  exists** for one doublet.
- Complex 10 (8 real dimensions): the neutral family (two magnitudes and a
  relative phase; also one doublet zero; also zero phase) has stabiliser
  `su(3)+u(1)_em`, dimension 9. A **generic** value of the 8-dimensional
  space has stabiliser `su(3)` only (dimension 8): electric charge is broken.
  The task statement's "dimension 9 for generic values" holds only inside
  the aligned family. Condition: the two doublets parallel, i.e.
  `omega(phi1,phi2) = 0` with `omega = z3 ^ zbar4`.
- The `so(10)`-invariant quartic `G = |i_phi1 i_phi2 w|^2` equals
  `4 |omega(phi1,phi2)|^2` at `w = v0` (computed at 5 sample pairs): the sign
  of its coefficient decides the alignment.

**(b) Stability (computed).** Potential
`V = V641(w) + m6 sum|phi_i on R^6|^2 + lam[(|phi1|^2-a0)^2 + (|phi2|^2-b0)^2
+ 2(phi1.phi2-c0)^2] + kappa (q(w)-16)(|phi1|^2+|phi2|^2-a0-b0) + tau G`,
at the phase641 point `(32,2,1,64)`, `m6 = lam = 1`, `kappa = 1/2`, vacuum
`w = v0`, `phi1 = 2 e8`, `phi2 = e8 + e9`. Exact Hessian inertia:

| case | dimension | inertia | bidoublet block | reading |
|---|---|---|---|---|
| phase641 alone (control) | 252 | (243,0,9) | | reproduced |
| one real 10 | 262 | (250,0,12) | (1,0,3) | strict minimum mod symmetry; 1 physical scalar |
| complex 10, `tau = 1` | 272 | (260,0,12) | (5,0,3) | strict minimum mod symmetry; 5 physical scalars (1 + 4) |
| complex 10, `tau = 0` | 272 | (258,0,14) | (3,0,5) | two flat charged directions that are not orbit directions |
| complex 10, `tau = -1/64` | 272 | (258,2,12) | (3,2,3) | saddle: charge-breaking preferred |

In the two minimum cases the kernel is exactly the 12 orbit directions of
`k -> su(3)+u(1)_em` (9 from the five-form stage, 3 from
`su(2)_L+u(1)_Y -> u(1)_em`).

Scope: this is an explicit family, **not** the general quartic potential.
Only norm-type couplings between the five-form and the 10, plus `G`, are
included. Other mixed quartics (section 4b gives one) displace the vacuum
inside the `su(3)+u(1)_em`-fixed subspace. A strict minimum modulo symmetry
persists with conjugate stabiliser under small invariant perturbations
(**recalled**: stability of nondegenerate critical orbits), so the result
holds on an open coupling region; the region is **unresolved**.

## 3. Fermion bilinears (computed)

`16 x 16`: blocks of `C Gamma_I` on `S+ x S+` vanish for even degree; degree
1 and 5 are symmetric, degree 3 antisymmetric; exact ranks 10, 120, 126
(from 252), symmetric part 136, total 256.

Pairing matrices at the doublet values. Raw entries depend on the phase
convention of the basis states; the entries relative to the 10 and the
lepton/quark ratio do not.

| piece | type | relative to the 10: quark (3 colours) | lepton | lepton/quark |
|---|---|---|---|---|
| 10 | up, down | 1 | 1 | **1** |
| three-form `(1;2,2)` | up, down | -2 | -2 | **1** |
| three-form `(15;2,2)` | up / down | 2 / -2 | -6 / 6 | **-3** |
| five-form `B2` | up / down | -4 / 4 | 12 / -12 | **-3** |
| five-form `B4` | up / down | -4 / -4 | 12 / 12 | **-3** |

(Overall factors per piece are vector normalisations.) Each matrix is
nonzero exactly on its four pairs.

- 10: `|M|^2` is the same (4) for `u`, `nu`-Dirac, `d`, `e` at conjugate
  unit doublet vectors. A real 10 has one amplitude, so all four sectors
  have **equal** magnitude; two independent magnitudes need a complex 10.
- `B2` and `B4` give proportional blocks on the 16 (ratio +1 up-type, -1
  down-type): one 126-type doublet per sign. For a real five-form the
  up-type and down-type amplitudes are independent (determinant 128).
- Majorana-type: `C Gamma(v0)` has one nonzero entry, `[N,N]` (phase641
  reproduced). Triplet-type: the monomial `zbar0..zbar4` (in `CL`, lowest
  component of an `su(2)_L` triplet, `Y = 1`, `Q = 0`) has one nonzero
  entry, `[nu,nu]`. Both carry the five-form's family matrix `F`.

## 4. Structural consequences

**(a) The 10 alone (computed + proved).** With family matrix `H` (symmetric):
`M_u = M_nuD = v_u H`, `M_d = M_e = v_d H`. The four matrices span one
dimension; `[M_u M_u^T, M_d M_d^T] = 0`. Up-type and down-type matrices are
diagonalised by the same family rotation, so **the quark mixing matrix is
the identity. The minimal construction gives no quark mixing.** Likewise no
Dirac-type lepton mixing. Parameter count for three families: `H` reduces to
3 real numbers by a family rotation, plus 2 doublet magnitudes (1 for a
real 10); these must describe 12 Dirac-type eigenvalues and the mixing
matrices. The three eigenvalue ratios are forced equal in all four sectors.
A symmetric family matrix with the three-form tensor (or an antisymmetric
one with a symmetric tensor) gives zero identically.

**(b) Second ingredient (computed).** A second fermion-coupled
representation with a doublet is needed: the five-form `(15;2,2)` (symmetric
`F`) or the three-form (antisymmetric `G`). The five-form is already
required for the Majorana-type pairing. The `so(10)`-invariant quartic
`Re tr(A^dag A A^dag gamma(phi))` has a nonzero first derivative at
`(v0, doublet value)` along `B2+B4`: the five-form's doublet is sourced
linearly. This invariant sources **only the up-type** doublet (down-type
entries exactly zero; not anticipated); `K`-invariant variants (third factor
projected on `B2` or `B4`), allowed once the symmetry is only
`so(6)+so(4)`, source both. Then

```
M_u   = v_u H + a_u F        M_d = v_d H + a_d F
M_nuD = v_u H - 3 a_u F      M_e = v_d H - 3 a_d F
M_R   = v_R F                M_L = v_L F
```

The commutator is nonzero at the sample point: mixing is generic. Two
matrix relations survive: `M_d - M_e` and `M_u - M_nuD` are multiples of `F`
(hence of `M_R`); `3 M_d + M_e` and `3 M_u + M_nuD` are multiples of `H`.
With the three-form instead: two doublets (lepton/quark 1 and -3), mixing
nonzero, needs at least two families.

**(c) Neutral sector (computed identity).** In the basis `(nu, N)` the
matrix `[[M_L, M_D],[M_D^T, M_R]]` is congruent exactly to
`diag(M_L - M_D M_R^-1 M_D^T, M_R)`. `M_D` is tied to the up-type matrix
(`M_D = M_u` for the 10 alone; `M_D = M_u - 4 a_u F` with the five-form
doublet); `M_R = v_R F` from `v0`. Formula only; rational sample matrices.

## 5. Stability of matter (computed)

Criterion: single exchange through `T T*` gives four-fermion terms with
`(Delta B, Delta L)` in `S(T) + S(T*)`, the sets of `(B,L)` of the fermion
pairs each component couples to.

- **Broken vector fields**: the `su(4)` colour triplet (`|Y| = 2/3`,
  `|B-L| = 4/3`) couples only to quark-lepton currents `(B,L) = -+(1/3,-1)`;
  the `su(2)_R` charged pair to `(0,0)`. Single exchange gives only
  `(0,0)`: **no Delta B = 1 term**.
- **Scalar triplets that do mediate Delta B = 1** (couple to quark-quark and
  quark-lepton pairs): `(3,1,-1/3)` of the 10; `(3,1,-1/3)` of `A1` and of
  `A5` in the five-form; all triplets of the three-form `(6;3,1)+(6;1,3)`.
- **Not mediating by themselves**: all triplets in `(15;2,2)` (they carry
  `|B-L| = 4/3`); the triplets of `W` and `CL` (each lies in one duality
  half and has a single vertex type); `(10;1,1)` of the three-form.

Fields with equal `h`-charges in different pieces mix after `v0`, so the
"not mediating" entries with `|Y| = 1/3` are safe only unmixed. Structural
constraint: the mediating components must be heavy or decoupled. The
doublet and its triplet partner lie in the same `k`-multiplet only for the
10 as an `so(10)` vector; under `k` they are separate irreducibles
(`(1;2,2)` and `(6;1,1)`), so `k`-invariant quadratic terms can split them
(**inferred** from the decomposition; not computed as a potential).

## 6. Controls (computed)

`{g_a,g_b} = 2 delta`; `C g_a = -g_a^T C`; form equivariance for all 45
generators and all monomials of degree 1, 3, 5 (17190 cases); the 16
electric charges; phase641 stabiliser (dimension 12), Hessian inertia
(243,0,9), radial curvature 128 and rank-one singlet pairing.

## Predictions

`predictions_before_run.txt` was written before any code was compiled.
10 of 11 held on the first execution.

- **P9 refuted in part.** The induced doublet exists, lies in `B2+B4` and
  has ratio -3 as predicted; not anticipated: the `so(10)`-invariant quartic
  sources only the up-type doublet. On the first run the check
  `induced-five-form-doublet` demanded -3 for both types and **failed**
  (15/16). The check was then restated to assert what is computed (up-type
  only for the `so(10)` invariant; both types for the `K`-invariant
  variants) and now passes; P9 stays recorded as refuted.
- P10 held as coded. Its guesses for the three-form were incomplete: the
  `(3,3,-1/3)` and `(3,1,2/3)` triplets also mediate, the `(10;1,1)` triplet
  does not.
- The task's expectations that were wrong and are corrected above: "bidoublet
  = two complex doublets" (true only for a complex 10) and "dimension 9 for
  generic values" (true only for aligned values).

## Recalled context, not a result of this study

Relations of the type in 4(a) are known, qualitatively, not to describe
observation: quark mixing exists, and the eigenvalue ratios of the four
sectors are not equal. Equality of down-type and charged-lepton entries is
known to be at best a rough property of the heaviest family, and a relative
factor of -3 in a second coupling is the standard device in the literature
for the lighter families. Whether the two-matrix structure of 4(b),
especially with a real 10, can describe observation is a quantitative
question that this study does not examine. Baryon-number-violating exchange
is known to be very strongly constrained, which is why section 5 is a
constraint on the construction.

## Limitations

- The compact reduction and the five-form vacuum are assumed (phases 640,
  641). Complexifying the 10 is a further assumption; the draft's one-forms
  on the real fibre are real.
- The potential is an explicit family, not the general one; the stable
  region is not mapped. Tree level, degree 4, no gradient terms.
- Induced doublet: the first derivative is computed; the induced value
  itself (and the shifted vacuum) is not. Whether another `so(10)`-invariant
  quartic sources the down-type doublet is unresolved.
- Coupling matrices `H, F, G` are free; the study gives group-theory
  coefficients only. Running of couplings between scales is not considered.
- Mediator verdicts are per unmixed highest-weight vector, single exchange,
  tree level.

## Run

```
cd studies/phase643_electroweak_order_parameter_bilinear_structure_completion_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase643_electroweak_order_parameter_bilinear_structure_completion_001/Phase643ElectroweakOrderParameterBilinearStructureCompletion.csproj
```

Under one second. Outputs:
`output/electroweak_order_parameter_bilinear_structure_completion.json`,
`output/electroweak_order_parameter_bilinear_structure_completion_summary.json`.
Linked read-only: phase633 `Exact.cs`, phase639 `Common.cs`.
