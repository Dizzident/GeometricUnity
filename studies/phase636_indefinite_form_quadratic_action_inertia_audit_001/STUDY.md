# Phase636: inertia of the quadratic part of the second-order bosonic action

Exact-algebra audit of the April 2021 draft's second-order bosonic Lagrangian
`||Upsilon||^2` (eq 9.11) at principal-symbol level, around the trivial
background. No physical prediction is made or implied;
`promotedPhysicalMassClaimCount = 0`. Everything is integer linear algebra;
no floating point enters any verdict.

Evidence classes: **[P]** proved here; **[F]** computed exactly on the full
space; **[A]** computed exactly on a smaller exact analogue; **[R]** recalled
from the literature, not re-proved; **[I]** inference of this audit;
**[U]** unresolved.

## 0. Short answer

1. The negative directions of the invariant form on u(64,64) are **not**
   removed by gauge symmetry. Gauge directions `xi (x) lambda` are 16384 of
   229376 dimensions per covector; they lie in the radical of the symbol form
   and account for none of the negative directions. [F]
2. With the criterion defined in section 3 (residue form on the on-shell
   kernel at a null covector), validated on three known cases, **every
   reading evaluated has on-shell characteristic roots of both signs**, in
   almost exactly equal numbers. For the gauge-perpendicular member E3A:
   53237 simple roots per null covector with inertia (26619, 26618), plus
   4094 non-simple (even-order, "double") roots (2048, 2046). [F]
3. In signature (7,7) two things are indefinite at once: the metric on form
   indices and the form on the algebra. Plain Yang-Mills with *any* algebra
   already has half its transverse polarisations of each sign in (7,7)
   (98304/98304 for u(64,64)). So the (7,7) count alone cannot blame the
   algebra. The algebra is isolated in two ways:
   - exact Lorentzian analogue, signature (1,3), algebra u(2,2), same
     operator family: E3A has residue (7,4) plus 2 double roots with the true
     form, and (0,8) with no double roots when the algebra form is replaced by
     a positive one. The 4 wrong-sign simple roots come from the algebra. [A]
   - inside (7,7), polarisations whose form index is tangent to an
     X^(1,3) and momentum in X: E3A has (5632, 5630) with the true form;
     (4096, 0) when restricted to u(64)+u(64); (0, 3912) with a positive
     algebra form (the last two are formal, see section 6). [F]
4. "Shielded by maximal compact subgroups", read as "restrict the connection
   to u(64)+u(64)", does not work as stated: the restriction is not preserved
   by the quadratic form for any reading of the contraction operator (millions
   of non-zero cross entries; it *is* preserved for plain Yang-Mills) [F]; it
   removes the boost part of the spin connection and so breaks Lorentz
   covariance [P]; in (7,7) it leaves the form-index indefiniteness untouched
   ((14305, 14304) for E3A) [F]; and for the chiral readings it does not even
   cure the X-tangent sector ((1942, 1944)) [F]. The draft's own section 4.1
   speaks of reducing the *normal-bundle* group only; under one concrete
   reading of that (section 7) the count stays indefinite ((3072, 2558) for
   E3A in the X-tangent sector) [F].
5. No member of the family, no constant epsilon, and no restriction stated in
   the draft gives a zero wrong-sign count. What the draft would need is a
   mechanism of the kind linearised gravity has (control iii: indefinite off
   shell, definite on shell). The computation shows the opposite here: the
   indefiniteness is on shell. [F] for the listed readings, [U] beyond them.
6. Scope: principal part only (equivalently kappa_1 = 0 or high momentum),
   flat background, epsilon = 1, classical. See Limitations.

## 1. What the draft says (quoted)

Eq 9.3 (the contraction operator, "Shiab"), eq 9.7-9.9:

    dI_1/ds = < alpha, Shiab_omega F_{A_omega} + * kappa_1 T_omega > = < alpha, Upsilon_omega >
    Upsilon_omega = S_omega - T_omega = 0                                  (9.9)

Section 9.2:

    I_2((epsilon, varpi), gimel) = || Upsilon_omega ||^2                    (9.11)
    dI_2/ds = < alpha, 2 (d*_{A_omega} Shiab*_omega + kappa_1 Id) Upsilon_omega >   (9.12)
    D*_omega Upsilon_omega = 0                                              (9.15)

Eq 6.22: `A_omega = nabla_0 + varpi`, `B_omega = nabla_0 + epsilon^-1 (nabla_0 epsilon)`;
`T_omega = varpi - epsilon^-1 d_0 epsilon`. Eq 10.9 gives the linearisation the
draft itself uses: `delta_{2,a} = Shiab_omega o d_{A_omega}(.) + kappa_1 * (.)`.

On the pairing the draft writes only `< , >` and, in eq 9.4,
`Integral Tr( ... ^ * ...)`. On non-compactness it says (section 4.1) that
"the structure group breaking to a maximal compact subgroup with better
stability behavior" might be "advantaged", that we would then be
"anthropically screened", and elsewhere that non-compact groups "are
difficult to accommodate in unitary Bosonic theories with bounded energy".
No remedy is given. Footnote 5 mentions an unrecovered technique of
"incorporating an endomorphism of the non-compact complements into the Hodge
Star operators".

### What the draft does not specify (the question is partly ill-posed)

- The sign and normalisation of `< , >`, and whether `|| ||^2` means the
  invariant pairing or something positive. Answered under both: the invariant
  pairing (main result) and two formal positive replacements (controls). A
  positive pairing that is also gauge invariant does not exist on u(64,64)
  (Phase631), so "positive" means "not invariant".
- Which contraction operator. Seven readings are evaluated (section 4).
- The value of kappa_1 (not needed for the principal part).
- Which reduction, if any, to a compact subgroup is intended, and of which
  group. Three readings are evaluated (section 7).
- How fields on Y^(7,7) are to be read on X^(1,3). Not addressed here.

## 2. The quadratic form

Vacuum: flat Y, epsilon = 1, varpi = 0, so F = 0, T = 0, Upsilon = 0. With
`epsilon = exp(eta)`, `alpha = delta varpi`:

    delta Upsilon = S(d alpha) + kappa * (alpha - d eta) = S(d tau) + kappa * tau,
    tau = alpha - d eta       (S(d d eta) = 0 on the flat background).   [P]

So eta is pure Stueckelberg and the principal symbol at covector xi is

    sigma(xi) alpha = S(xi ^ alpha),      Lambda^1 (x) ad -> Lambda^1 (x) ad

(Phase632 convention: the (d-1)-form output is mapped back by the Hodge star).
The kinetic quadratic form is

    Q_xi(alpha) = G(sigma(xi) alpha, sigma(xi) alpha),   M(xi) = sigma(xi)^T G sigma(xi),
    G = (metric on one-forms) (x) B,     B(X,Y) = -Re Tr(XY)/128.

Conventions: signature (7,7), sigma_a = +1 for a = 0..6 and -1 for 7..13
(Phases 590-632). In the real basis f_J of u(64,64) the form B is diagonal
with `B(f_J) = (-1)^|J cap positive axes|` (check `ad-form-(7,7)`): +1 on
8192 generators, which are the fixed algebra of the involution
`Ad(gamma_7...gamma_13)`, i.e. u(64)+u(64), and -1 on the other 8192. The
pairing on Lambda^13 differs from the one on Lambda^1 by the global factor
(-1)^7. The draft fixes no overall sign, and in (7,7) there is no preferred
one. **Only the unordered pair {n+, n-} is meaningful**; "wrong-sign count"
below always means min(n+, n-), the most favourable choice.

Two sources of indefiniteness, kept apart throughout:

- (form) the (7,7) metric on form indices, present for any field on Y;
- (algebra) the (8192, 8192) form on u(64,64).

## 3. Criterion for "propagating", and its validation

Off-shell inertia of M(xi) at xi^2 != 0 is **not** a valid criterion: it
would condemn general relativity (control iii). The criterion used:

> Let xi0 be a null covector and n a covector with n.xi0 != 0. The on-shell
> space is ker M(xi0). The **residue form** is
> `R = d/dt M(xi0 + t n) at t = 0`, restricted to ker M(xi0); because M is
> quadratic in xi, `R = M(xi0+n) - M(xi0) - M(n)` exactly.
> The rank of R is the number of simple characteristic roots (polarisations
> with a simple pole); its inertia gives their relative signs. Healthy means
> R is definite.

Why [P]: along `xi0 + t n` the eigenvalues of the symmetric analytic family
are analytic; those vanishing at t = 0 start as `t x (eigenvalues of R on
ker M(xi0))`. R vanishes on gauge directions and on the limit of the generic
kernel (differentiate `M(t) v(t) = 0`). Eigenvalues that vanish to higher
order are counted separately: because the invariant pairing makes the inertia
of M constant on each orbit (xi^2 > 0, xi^2 < 0, null), the jump of inertia
from the null covector to either side is known exactly, and

    jump(xi^2 > 0 side) = inertia(R) + H,    jump(xi^2 < 0 side) = swap(inertia(R)) + H'.

`H = H'` with non-negative entries is what even-order (double) roots give;
the program checks this in every invariant case. A double root is a
`1/(xi^2)^2`-type pole; it is reported separately and is not healthy either.

Orbit representatives: Spin(7,7) acts transitively on each of the three
covector classes up to scale, sigma is equivariant, and G is invariant, so
e0, e7 and e0+e7 suffice [P]; verified [F] on e3, e11, e3+e11, 2e0+e7,
e0+2e7, e1, e5, e1+e5, e8, e12, ... for three readings (check
`orbit-independence-(7,7)`). This argument does **not** apply once the
pairing or the algebra is restricted non-invariantly; those rows are labelled
"formal" and are reported at five covectors.

### Controls (run first; the draft cases are not evaluated unless all pass)

All in (1,3), eta = (+,-,-,-), through the same inertia and residue routines.
Hand values were recorded before the first run (see Prediction log).

| control | timelike | spacelike | null | residue on ker M(null) | verdict |
|---|---|---|---|---|---|
| (i) Yang-Mills su(2) | (0,9,3) | (6,3,3) | (0,3,9) | (0,6,3) | definite, 2 per generator: healthy |
| (i) Yang-Mills u(2) | (0,12,4) | (8,4,4) | (0,4,12) | (0,8,4) | healthy |
| (ii) Yang-Mills u(1,1) | (6,6,4) | (6,6,4) | (2,2,12) | (4,4,4) | 4 wrong-sign = 2 x 2 non-compact generators |
| (ii) Yang-Mills sl(2,R) | (6,3,3) | (4,5,3) | (2,1,9) | (4,2,3) | 2 wrong-sign |
| (iii) linearised gravity | (5,1,4) | (3,3,4) | (3,1,6) | (2,0,4) | **indefinite off shell, definite on shell** |

(iii) is the Fierz-Pauli symbol form on symmetric h (10 components), gauge
invariance verified exactly. The conformal factor makes the timelike form
(5,1); the residue form sees only the two transverse-traceless polarisations
and is definite. So the criterion separates "wrong sign but constrained" from
"wrong sign and propagating", and reproduces the known answers for compact
and non-compact Yang-Mills. Every inertia value in the controls and in all
four-dimensional analogues is confirmed by a second method (characteristic
polynomial by Faddeev-LeVerrier, then Descartes' rule, exact for symmetric
matrices). Gravity written as a Lorentz-group gauge theory was not done.

## 4. Readings of S evaluated

Coefficient vectors over the 20 Phase632 base operators; the Phase632 sources
`Core.cs`, `Pipeline.cs`, `Literal.cs` are linked read-only.

| id | definition |
|---|---|
| canonical-tied-CCA | eq 9.3, Phi1 = G, Phi2 = Gamma2, brackets (C,C,A) |
| E3A | gauge-perpendicular, principal-Helmholtz member of Phase632: bracket_A(i gamma_jab, F^ab) |
| chiral-einstein-match-CCA | Phase592 member: Phi1 = (1-Omega)G, Phi2 = (2+i Omega)Gamma2, (C,C,A) |
| first-term-only | first term of eq 9.3 alone |
| canonical-untied-CAA | Phi1 = G, Phi2 = Gamma2, brackets (C,A,A) |
| E3A-minus-OmegaE3A | (1-Omega) E3A |
| 2E3A-plus-OmegaE3A | (2+Omega) E3A |
| yang-mills | comparison: sigma(xi) alpha = xi ^ alpha, pairing on Lambda^2 (x) ad |

## 5. Block structure (why the (7,7) computation is complete)

Give `theta^j (x) f_J` the multi-parity `K = {j} xor J`. For xi in
span(e_a, e_b) every output of an input with parity in
`{K, K^c, K^ab, K^abc}` lies in the output group
`{K^a, K^ac, K^b, K^bc}`; this is checked for every input, member and
covector (`block-decomposition-closed-(7,7)`). G is diagonal in this basis.
Hence M(xi) is exactly block diagonal with 4096 blocks of size 56, and
inertia adds over blocks [P given the check]. No sampling and no permutation
symmetry is used. In the small signatures the same block path is compared
key by key with a dense path (384 x 384 in (3,3)) whose blocks are found
from the matrix itself.

## 6. Results in (7,7), u(64,64) [F]

Dimension 229376, gauge 16384. Inertia as (n+, n-, n0); on the quotient by
gauge directions subtract 16384 from n0.

| reading | rank sigma (xi^2 != 0 / null) | ker sigma beyond gauge | M at xi^2 > 0 | M at null | simple roots (residue) | even-order roots |
|---|---|---|---|---|---|---|
| yang-mills | 212992 / 212992 | 0 | (106496,106496,16384) | (8192,8192,212992) | (98304,98304) | (0,0) |
| canonical-tied-CCA | 122878 / 118783 | 90114 / 94209 | (61439,61439,106498) | (32772,32764,163840) | (26624,26623) | (2043,2052) |
| E3A | 122850 / 122850 | 90142 | (61425,61425,106526) | (32758,32761,163857) | (26619,26618) | (2048,2046) |
| chiral-einstein-match-CCA | 110592 / 87040 | 102400 / 125952 | (26616,26632,176128) | (8192,8192,212992) | (12280,12296) | (6144,6144) |
| first-term-only | 114687 / 114687 | 98305 | (57343,57344,114689) | (30689,30685,168002) | (24642,24642) | (2012,2017) |
| canonical-untied-CAA | 122864 / 122864 | 90128 | (61432,61432,106512) | (30719,30720,167937) | (30713,30712) | (0,0) |
| E3A-minus-OmegaE3A | 106496 / 86016 | 106496 / 126976 | (26645,26603,176128) | (8192,8192,212992) | (12309,12267) | (6144,6144) |
| 2E3A-plus-OmegaE3A | as E3A | as E3A | as E3A | as E3A | (26619,26618) | (2048,2046) |

Readings:

- **Kernel versus gauge.** For plain Yang-Mills ker sigma(xi) is exactly the
  gauge directions. For every reading of S it is far larger: about 90000 to
  127000 further directions per covector have no second-order kinetic term at
  all. Gauge symmetry does not explain them; their dynamics, if any, come
  from the lower-order (kappa) terms, which this audit does not analyse.
- **Not removed by gauge.** n+ and n- are unchanged on the gauge quotient.
- **Wrong-sign simple roots under the best overall sign**: 26623, 26618,
  12280, 24642, 30712, 12267, 26618 for the seven readings; plain
  Yang-Mills 98304.
- n+ and n- differ by at most 42. They are not exactly equal.

### Decomposition by source

Formal controls at fixed basis (they break Spin(7,7) invariance, so the
residue rows are formal and the off-shell rows are given at e0 and e7):

| reading | positive ad form: M(e0), M(e7) | positive ad form: residue | positive form metric, true ad form: M(e0) | residue |
|---|---|---|---|---|
| yang-mills | (98304,114688), same | (98304,98304) | (106496,106496) | (0,0) |
| canonical-tied-CCA | (62103,57343), (57343,62103) | (0,0) | (59743,59703) | (23653,23653) |
| E3A | (53900,65520), (65520,53900) | (0,13196) | (59710,59710) | (22055,22067) |
| chiral-einstein-match-CCA | (54859,55726), (55726,54859) | (1958,2432) | (26608,26633) | (9779,9779) |
| canonical-untied-CAA | (59717,61432), (61432,59717) | (0,4083) | (60557,60592) | (28658,28672) |

Restriction of the connection to the compact subalgebra and to its
complement, true pairing (formal: not invariant, and not a consistent
truncation, section 7):

| reading | residue on Lambda^1 (x) k | residue on Lambda^1 (x) p |
|---|---|---|
| yang-mills | (49152,49152) | (49152,49152) |
| canonical-tied-CCA | (14306,14302) | (14242,14238) |
| E3A | (14305,14304) | (14235,14234) |
| chiral-einstein-match-CCA | (12280,12296) | (12280,12296) |
| canonical-untied-CAA | (15124,15098) | (15096,15070) |

What can and cannot be concluded:

- Off shell, each source alone suffices: with a positive ad form the symbol
  form is still indefinite (form source), and with a positive form metric it
  is still indefinite (algebra source). [F]
- On shell in (7,7) the sources are entangled; restricting to compact or to
  non-compact generators leaves both signs because the form indices supply
  them. The formal positive-ad residue is semidefinite for five readings.
  I do not rely on that row: with a non-invariant pairing the null cone is no
  longer the characteristic variety.
- The clean separation comes from removing the form source instead.

**X-tangent sector inside (7,7).** Take X^(1,3) spanned by axes {0; 7,8,9}
(mirror choice {7; 0,1,2} gives the mirrored numbers), momentum in X, and
polarisations whose form index is tangent to X. This restriction is
invariant under Spin(1,3) x Spin(6,4), so the orbit argument and the
even-order check still apply; it is not a consistent truncation for S
(non-zero cross entries with normal-index components), so it is a probe, not
a reduced theory.

| reading | true form | even-order | compact-restricted (formal) | positive ad form (formal) | normal-compact stabiliser |
|---|---|---|---|---|---|
| yang-mills | (16384,16384) | (0,0) | (0,16384) | (0,32768) | (8192,8192) |
| canonical-tied-CCA | (5632,5632) | (1536,1536) | (3584,0) | (252,0) | (3072,2560) |
| E3A | (5632,5630) | (1537,1535) | (4096,0) | (0,3912) | (3072,2558) |
| chiral-einstein-match-CCA | (1942,1944) | (818,810) | (1942,1944) | (0,1234) | (1174,768) |
| first-term-only | (5120,5120) | (1024,1024) | (4608,0) | (0,0) | (2560,2560) |
| canonical-untied-CAA | (5635,5633) | (1535,1534) | (5636,0) | (714,210) | (3075,2561) |
| E3A-minus-OmegaE3A | (1966,1920) | (824,804) | (1966,1920) | (0,4818) | (1310,632) |
| 2E3A-plus-OmegaE3A | (5632,5630) | (1537,1535) | (4088,521) | (0,3912) | (3072,2558) |

For plain Yang-Mills this sector reproduces control (ii) exactly: 16384 =
2 x 8192 wrong-sign polarisations, all from the non-compact generators, none
after compact restriction or with a positive ad form. For the Omega-free
readings of S the pattern is the same in kind: both signs with the true
form, one sign after compact restriction. For readings containing Omega
(including the Phase592 Einstein-matching chiral member) both signs survive
compact restriction, because left multiplication by Omega exchanges compact
and non-compact generators.

**Lorentzian analogue** [A]: signature (1,3) (and (3,1)), algebra u(2,2)
(8 compact + 8 non-compact generators), same coefficient tables (verified
against the independent literal chain in this signature, 36864 entries),
Omega-free readings only (the Omega operators are not real in four
dimensions). Dimension 64, gauge 16.

| reading, (1,3) | M(e0) true | M(e0) positive ad | residue true | even-order | residue positive ad | residue compact-restricted |
|---|---|---|---|---|---|---|
| yang-mills | (24,24,16) | (0,48,16) | (16,16) | (0,0) | (0,32) | (0,16) |
| E3A | (15,15,34) | (0,30,34) | (7,4) | (2,0) | (0,8) | (5,0) |
| canonical-tied-CCA | (19,19,26) | (11,24,29) | (6,5) | (1,2) | (0,0) | (5,0) |
| first-term-only | (15,16,33) | (11,17,36) | (5,5) | (0,2) | (0,0) | (4,0) |
| canonical-untied-CAA | (18,16,30) | (7,27,30) | (9,6) | (0,0) | (0,1) | (10,0) |

For E3A the picture is unambiguous: with a positive algebra form the symbol
form is definite off shell at the rest-frame covector and on shell, with no
double roots; with the true u(2,2) form it is (15,15) off shell, split
exactly as compact (15,0) and non-compact (0,15), and on shell it has 4
wrong-sign simple roots out of 11 and 2 double roots. Here the form index
contributes nothing; the algebra form is the only source. In (3,1) the
residue is again (7,4).

Signatures (3,3)/u(4,4) and (2,2)/u(2,2) are in the output file. In (2,2)
the gauge-perpendicular combination has the opposite second-term signs
(the Hodge-star signs change when det(metric) = +1); the program finds the
unique gauge-perpendicular, G-antisymmetric sign combination in each
signature and uses it. All small-signature residues are indefinite.

## 7. The "maximal compact" remark, concretely

Three readings, none of them stated in the draft as an equation.

**(a) Restrict the connection to k = u(64)+u(64).**

- Consistency: for plain Yang-Mills the quadratic form has no k-p cross
  entries (0 of them), so the truncation is consistent at this order. For
  every reading of S it has cross entries at every covector tested (summed
  over the five covectors: 4513092 canonical, 2397072 E3A, 4238888 chiral
  Einstein-matching, 1081344 first term, 2128008 CAA). A k-valued
  perturbation sources p-valued components; the restriction is **not** a
  consistent truncation at quadratic order. [F] Reason: S multiplies the
  algebra index by gamma matrices, and gamma_a for a < 7 maps k to p.
- Covariance: gamma_a gamma_b with a < 7 <= b has B = -1, so k contains no
  boost of spin(7,7); `spin(7,7) cap k = spin(7)+spin(7)`. Restricting to k
  deletes the non-compact part of the spin connection, in four-dimensional
  terms the boost components. [P]
- Inertia if imposed anyway: full (7,7) still indefinite, e.g. E3A
  (14305,14304), because of the form indices. In the X-tangent sector it is
  one-signed for the Omega-free readings ((4096,0) for E3A) and still
  two-signed for the chiral ones ((1942,1944)). [F] The same happens in the
  (1,3) analogue: (5,0) for E3A, and there the cross entries vanish at the
  rest-frame covector e0 and are non-zero at the four other covectors
  tested.

**(b) Reduce only the normal-bundle group Spin(6,4) to Spin(6) x Spin(4)**
(the literal content of section 4.1), keeping Spin(1,3). One concrete
algebra-level version: keep the generators commuting with
gamma_10 gamma_11 gamma_12 gamma_13, a u(32,32)+u(32,32) containing
spin(1,3). It has 4096 compact and 4096 non-compact generators, so it is
still non-compact. Residue in the X-tangent sector: (3072,2558) with
even-order roots (1025,511) for E3A; indefinite for every reading; and again
not a consistent truncation. [F] The other Cartan-involution choice
(the six positive normal axes) was not run.

**(c) "Anthropic screening"** as a statement about which solutions are
observed: not a statement about the action, cannot be tested here. [U]

## 8. Other escape routes the draft offers

- **epsilon-conjugation.** For constant epsilon, `S_epsilon = Ad(epsilon)^-1 S Ad(epsilon)`
  and G is Ad-invariant, so M(xi) changes by a congruence: no inertia
  changes. Around epsilon = 1 the variation of the conjugated Phi multiplies
  F = 0. [P]
- **Inhomogeneous gauge group.** Its translation part is the field varpi
  itself. The invariance group of the action is H; its directions are the
  16384 already divided out. [P]
- **Upsilon = 0 as a constraint.** `dI_2 = 2 <D alpha, Upsilon>`, so
  Upsilon = 0 is a critical point of I_2 for any pairing. It is an absolute
  minimum only if the pairing is definite. Here the Hessian at Upsilon = 0
  is the pull-back of G through the linearisation L, and its negative index
  per covector is the n- column above (principal part): Upsilon = 0
  solutions are saddle points of I_2, with as many descending as ascending
  directions to within 42. [P] + [F]. With kappa != 0 the full symbol
  `i sigma(xi) + kappa` is invertible for all but finitely many kappa at each
  xi, and there the off-shell Hermitian form has exactly the inertia of G,
  (114688,114688,0), with no gauge direction left over. [P] (Off-shell
  statement; by control iii not a pathology by itself.)
- **Another member of the family.** Seven readings, including the
  gauge-perpendicular and the Einstein-matching ones: none is definite. The
  16-dimensional span was not searched exhaustively. [U] beyond the seven;
  [I] that no member can be definite in (7,7), since the form source alone
  already gives both signs for the simplest symbol.
- **Footnote 5** (an endomorphism of the non-compact complement inserted into
  the Hodge star): this would replace B by a positive, non-invariant form.
  The positive-ad rows above are that replacement at the trivial background.
  In (1,3) it makes E3A definite; it gives up gauge invariance of the
  pairing under the non-compact part of H. The draft does not construct it.

## 9. Prediction log (recorded before any code was written)

File `predictions_before_run.txt` in this directory (verbatim copy of the
scratch note, with its timestamp).

| prediction | outcome |
|---|---|
| Control values for Yang-Mills su(2), u(1,1), sl(2,R) and Fierz-Pauli (hand calculation) | all held |
| P1 Yang-Mills (7,7): residue (98304,98304) | held |
| P2 every reading indefinite with n+ = n- exactly | indefinite: held; exact equality: refuted (differences up to 42) |
| P3 residue stays indefinite with a positive ad form, and with a positive form metric | second half held; first half **refuted** for the formal residue (semidefinite in 5 of 7 readings), although the positive-ad off-shell form is indefinite in every reading |
| P4 compact restriction inconsistent for S, consistent for Yang-Mills | held |
| P5 compact-restricted (7,7) residue still indefinite | held |
| P6 (1,3) analogue: E3A indefinite, definite after compact restriction | held: (7,4) and (5,0) |
| P7 ker sigma larger than gauge for every reading of S | held |

Not predicted: the even-order (double) roots; the fact that the chiral
readings stay indefinite under compact restriction; the sign change of the
gauge-perpendicular combination in (2,2). The X-tangent probe and the
normal-compact stabiliser were added after the first (7,7) run, when it was
clear that the full (7,7) residue could not separate the two sources; they
are post hoc.

## 10. What each verdict string means

- `inertia-audit-complete-wrong-sign-on-shell-modes-in-every-reading`: all
  controls and consistency checks passed, and the residue form with the
  invariant pairing is indefinite for every reading evaluated.
- `inertia-audit-complete-mixed-see-verdicts`: controls passed, at least one
  reading has a definite residue form.
- `internal-control-failed` (non-zero exit): a control or consistency check
  failed; the (7,7) verdicts are not produced.
- `checks` are controls and internal consistency only; the scientific
  outcomes are in `verdicts`, `smallSignatureAnalogues`, `controls`.

## 11. Limitations

- Principal symbol only. With kappa_1 != 0 the characteristic variety is not
  the null cone and the mode content at the true dispersion relation was not
  computed; the principal part governs the high-momentum behaviour. The
  roughly 90000+ directions per covector in ker sigma beyond gauge are
  outside what this audit can classify.
- Flat background, epsilon = 1, varpi = 0. Curvature, torsion and
  non-constant epsilon change lower-order terms and, away from the vacuum,
  possibly the constraint structure.
- Classical and algebraic. No statement about quantisation, and none about
  what an observer on X^(1,3) would see.
- "Simple root with both signs" is the standard symbol-level signature of an
  indefinite kinetic term [R]; it is not a full Hamiltonian analysis. A
  Dirac-constraint analysis of the full first-order/second-order pair could
  in principle remove modes that the symbol-level criterion counts. The
  criterion did classify the gravity control correctly, but that is one
  control.
- The first-order action I_1 alone was not analysed.
- Non-invariant rows (positive forms, compact restriction) are evaluated at
  five covectors in one plane, not on all orbits of the smaller symmetry
  group.
- Seven readings, not the whole span; Phi1, Phi2 as in Phase632.
- The (2,2) case uses a sign combination found by the program, not one taken
  from Phase632.
- Not wired into the generator, traversal, scanners or integrity scripts;
  this study writes only inside its own directory.

## 12. Resources

About 18 s wall on 4 threads (about 60 CPU s), peak working set about
230 MiB. 1233 blocks fell back from 64-bit to arbitrary-precision integers.
Outputs: `output/indefinite_form_quadratic_action_inertia_audit.json` (all
cases, every covector, every pairing and restriction) and
`..._summary.json`.
