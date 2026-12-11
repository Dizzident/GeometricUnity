# Phase669 — the "odd extension" reading of the draft's fermion fields: document test, algebra, term-by-term comparison

**Status of this document.** OUR test of a READING of the April 2021 draft
(text mirror `docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt`).
It is not the author's theory and nothing here is a validated statement about
nature: no external data are used, no units appear, nothing is compared with
anything outside the draft's own text. `promotedPhysicalMassClaimCount = 0`.
Not wired into the generator, traversal, package or integrity surfaces; writes
only inside its own directory.

**History.** The hypothesis was raised by an independent reviewing agent: the
draft's fermion fields (spinor zero-form nu, spinor-valued one-form zeta)
together with its bosonic fields form a compensator plus connection for an
odd extension of the draft's algebra, with nu a pure compensator. It was
tested in Python outside the repository on 2026-12-10/11 (exploration "x670":
prediction file, scripts, outputs, outcome file). This study PORTS that
exploration into one exact C# program and re-derives the load-bearing
computations with its own code; it does not transcribe the exploration's
numbers. Where it goes beyond the exploration this is said.

Labels: **[proved]** exact computation plus a short argument given here;
**[computed]** exact computation (integers, rationals, Gaussian rationals);
**[mod p]** rank modulo labelled primes (a lower bound for the true rank;
exact whenever it equals the structural maximum); **[sampled]** finitely many
members of a family; **[hand-derived]** argument not machine-checked;
**[recalled]**; **[post hoc]** noticed after the exploration's runs, not
pre-registered; **[not ported]**.

Run (about 5 s wall on 4 threads, peak working set about 830 MiB,
75/75 checks):

```
cd studies/phase669_fermion_odd_extension_reading_audit_001 && dotnet build -c Release
taskset -c 0-3 dotnet run --no-build -c Release --project studies/phase669_fermion_odd_extension_reading_audit_001/Phase669FermionOddExtensionReadingAudit.csproj
```

Outputs: `output/fermion_odd_extension_reading_audit.json` and
`..._summary.json`. Arguments `a` .. `e` run single parts and write nothing;
`-v` prints every check's detail. Own sources: `Exact.cs` (rationals, Gaussian
rationals, exact and modular linear algebra, Hermitian inertia), `Cliff.cs`
(Cl(m,m) as signed permutations), `Grass.cs` (truncated Grassmann algebra,
supermatrices, the action engine), `PartA.cs` .. `PartE.cs`, `Program.cs`.
Nothing is linked from earlier phases. `exploration_scripts/` holds the
exploration's Python (scripts only; see section 8 for the withheld lines);
`predictions_before_run_x670.txt` is its prediction file (one word replaced
and marked); `predictions_before_run.txt` is this study's own, written before
its first build.

## 0. Short answer

1. **The reading is REFUTED as a reading of the printed draft**, by the
   exploration's own pre-declared rule (a text contradiction or a structural
   mismatch that no declared variant repairs, together with a refuted
   supporting computation). The text treats nu as matter, lists no odd
   symmetry, and its printed fermionic block pattern is not invariant under
   the compensated odd shift.
2. **The algebraic skeleton exists, exactly.** Even part u(64,64) in its
   defining action on the 128-dimensional spinor S, odd part one complex
   spinor (S + S*), bracket `{psi, chibar} = psi (x) chibar - (chibar psi) 1`.
   No new even generator is needed. The invariant form is the trace on the
   traceless part and `-128/127` (against `128`) on the centre.
3. **The reviewer's supporting computation is REFUTED as stated.** The
   variation of the minimal vector-spinor kinetic term is one-sided; the
   member of span{L, R} that cancels it is L alone, not the anticommutator
   type; no member cancels both channels.
4. **Conditional consequences** (only IF the literal extension were adopted,
   which is not the draft): nu is pure gauge; for kappa_1 != 0 there is no
   massless mode of any spin at either background (zero massless families);
   in a four-dimensional Lorentzian analogue the two shells have norms of
   opposite sign whenever the kappa_1 term is present.
5. **Disagreements with the exploration: none in any number.** One wording
   point (section 2.4: the string kappa-2 is on two lines, not one) and
   several sharpenings (sections 3, 6).

## 1. Conventions (the exploration's C0-C6, restated)

* Cl(m,m), n = 2m in {4, 6, 14}; `{G_a, G_b} = 2 g_ab`, g = diag(+1 (m times),
  -1 (m times)); real representation on S = R^N, N = 2^m, every generator a
  signed permutation. `G_jab` = product of three distinct generators. n = 6 is
  the faithful small analogue (6 = 14 mod 8); n = 4 is the analogue named in
  the task.
* `L(w)_j = sum_{a<b} G_jab w^ab`, `R(w)_j = sum_{a<b} w^ab G_jab`,
  `E3A = -(L+R)` (anticommutator type), `E3C' = -(L-R)` (commutator type).
  Indices raised with g. This is the phase665/668 convention.
* `p(X,Y) = -tr(XY)/N`, `<T,S> = sum_j g^jj p(T_j,S_j)`,
  `I_B[T] = <T, nE E3A((1/2) d T + (1/3) T^T)> + (kappa/2) <T,T>`,
  `(T^T)_ab = [T_a,T_b]`, unitary gauge, flat reference connection.
* Odd extension: (N|1) supermatrices `[[A, psi],[chibar, a]]`, `str = tr A - a`,
  `p_s = -str(XY)/N`, `Ghat_jab = diag(G_jab, 0)`, the same anticommutator
  with Ghat. `TT = [[T, tau],[taubar, t]]`. Odd entries anticommute (explicit
  Grassmann algebra truncated at degree 2, exact rationals).
* Momentum model on a constant bosonic background: unbarred odd generators
  carry weight +1, barred -1; `d_a` multiplies a monomial by `u_a` times the
  sum of weights (u in Q^n formal; exact, no i needed).
* Operator model of part D: covariant derivative `D_a = M_a` (arbitrary
  integer matrices on S (x) W), `D_a(psibar) = -psibar M_a`, `F_ab = [M_a,M_b]`.
  "Draft setting": M_a generic on S (x) W. "Internal model": `M_a = 1 (x) m_a`.
* kappa_1 is the coefficient called kappa above; nE the overall coefficient of
  the first-order term. Unless said otherwise fermion blocks are quoted in
  units of `-nE/N`.

## 2. Part A — document test

The fragments are in the table of section 9; the program reads them from
there (pinned by SHA-256), normalises fragment and mirror line identically
(NFKC, private-use, control and format characters dropped, blanks collapsed)
and requires each fragment on its stated 1-based line. **92 of 92 found
[computed]. Every line number of the exploration was confirmed; none needed
correction.** The exploration verified 101; this port drops ten fragments
that carry words on the repository's hygiene list and are not load-bearing
(lines 1696, 1697, 1700, 2324, 2705, 2706, 3156, 3157, 3172, 3558) and adds
one (line 2280). Quotations in the prose below are exact up to line breaks and
the hyphens at line ends.

The verdict column (FOR / AGAINST / SILENT) is OUR reading.

### 2.1 FOR the reading

* L2002-2003: the half-integral spin fields give "a sort of super-space like
  version" of the inhomogeneous-group construction.
* L1687-1690: expressions like `(nubar . zeta)` "can be given meaning directly as elements
  of N", while those like `zetabar_a . zeta_b` "do not initially land in the
  proper space N".
* L3158-3159: "the supercharges may already be here in the form of the ν and
  ζ fields".

So the text PERMITS an odd version of the inhomogeneous group and gestures at
nu, zeta as its odd directions. It never states a bracket, an invariance or a
compensator.

### 2.2 AGAINST the reading

* L3392-3393: "The branching rules of ν leads to the appearance of one family
  of Fermions"; L3537: the first generation is located in nu. A pure
  compensator carries no family.
* Eq. 9.16 with L2314-2315: "other versions of the theory exist including one
  with a non-trivial map in the lower right quadrant of the operator". The
  nu-nu slot is a model choice in the draft; in the extension it is fixed.
* L2504: kappa_2 printed in diagram 10.10 as a zeroth-order map (with the
  draft's own caveat at L2507 that the diagram is carried over from an older
  version).
* L2389-2391: the deformation complex lists under "Symmetries:" only `T_e H`,
  the even gauge symmetries.
* L2221-2223: the epsilon-equation is called redundant "by the redundant nature
  of the second equation", while the nu-equation is kept; in the extension the
  nu-equation is the redundant one.

### 2.3 SILENT

* "superalgebra" (also hyphenated): 0 occurrences; "kinetic": 0 occurrences
  (case-insensitive, whole mirror) **[computed]**.
* L2873-2876: the theory of sections is one the draft says it has "not
  entered into".
* L1556: "only one, ε is non-linear": the gauge group acts on nu and
  zeta linearly; no inhomogeneous shift of nu is printed anywhere.

### 2.4 kappa_2

The string kappa-2 occurs on TWO lines, 2280 and 2504 **[computed]**. At 2504
it is a symbol of its own in the label `( ∗κ2 0 )`. At 2280 it is part
of a garbled "kappa 2 1" in eq. 9.13 (an index/exponent of kappa_1). So
"kappa_2 is printed once" is right as a statement about the coupling; the
exploration's occurrence table already showed the count 2, its prose said
"only occurrence".

## 3. Part B — the algebra

**B1 [proved at N = 4, 8; sampled at N = 128].** Abstract graded algebra with
even part gl(N) acting on S by the DEFINING representation, odd part S + S*,
`[A, psi] = A psi`, `[A, chibar] = -chibar A`,
`{psi, chibar} = psi (x) chibar + s (chibar psi) 1`. For s = -1 the graded
Jacobi identity holds on ALL ordered basis triples: 24^3 = 13 824 at N = 4
and 80^3 = 512 000 at N = 8 (zero violations; by trilinearity a proof at
these N). At N = 128: 125 ordered triples of integer samples (two even
elements with non-zero trace, three odd), zero violations. The exploration
used random elements at N = 4, 8 and sparse integers at 128; the full
enumeration is this port's.

**B2 [computed; exhibit].** The bare tensor bracket (s = 0) FAILS, as do
s = 1 and s = -2; every violation is of odd-odd-odd type. Exhibit at N = 4:
`x = chibar[0], y = psi[0], z = psi[0]`, defect `-2 psi[0]`. Hand identity:
the defect on (psi, chibar, psi') is `-(1+s)[(chibar psi) psi' + (chibar psi') psi]`.

**B3 [computed].** `phi(A, psi, chibar) = [[A - trA/(N-1), psi],[chibar, -trA/(N-1)]]`
is an injective homomorphism onto supertraceless (N|1) supermatrices (all
basis pairs, N = 4, 8). So the algebra is sl(N|1) with its even part
identified with gl(N): **no new even generator**; the identity multiple is
already in the draft's algebra (eq. 3.27 at L1158 lists `i Lambda^{4i}`, which
contains `i . 1`).

**B4 [computed].** Invariant form on the even part:
`str(phi(A) phi(B)) = tr(AB) - trA trB/(N-1)`. It equals the trace on the
traceless part; on the centre it is `-N/(N-1)`: **-128/127 against 128**
(explicit 129 x 129 product; also -4/3, -8/7 at N = 4, 8).

**B5 [computed; identification of real forms recalled].** n = 6 and 14, all
2^n monomials: C_- (product of the negative generators) is symmetric with
square 1 and trace 0; C_+ (product of the positive generators) is
antisymmetric. Anti-self-adjoint degrees: 1, 2 mod 4 for C_- (8128 monomials
at n = 14), 2, 3 mod 4 for C_+ (8256). The unitary algebra of C_- is real on
degrees 1, 2 mod 4 and i times degrees 0, 3 mod 4 (the pattern of eq. 3.27),
with 8192 compact directions: u(64,64). Real-form closure with odd elements
`(psi, i psi^dagger h)`, h = C_-: Gaussian-integer samples at n = 6 and 14
**[sampled]**.

**B6 [computed; classification recalled].** Single real spinor,
`{p, q} = (p q^T + q p^T) C`: with the antisymmetric C_+ the odd Jacobi
identity holds on all N^3 basis triples (N = 4, 8, 128) and the bracket lands
in the algebra of C_+, i.e. Clifford degrees 2, 3 mod 4 = sp(128,R) (dimension
8256, 4096 compact directions). That algebra contains neither the generators
G_a nor the centre: it is not the draft's algebra. With the symmetric C_-
(the draft's orthogonal form) the bracket leaves the algebra and Jacobi fails
(168 of 512 basis triples at n = 6, 48 768 of 2 097 152 at n = 14). On the
algebra of C_+ the anticommutator `{G_abc, X}` is C_+-self-adjoint for every
monomial X, hence trace-orthogonal to the algebra: **the anticommutator-type
kinetic form vanishes there** (n = 6 and n = 14, full enumeration). n = 6
analogue of so(64,64): the space of equivariant symmetric maps
R^8 x R^8 -> so(C_-) has 1008 unknowns and constraint rank 1008 modulo
2147483629 and modulo 2147483587 **[mod p, exact because maximal]**: only the
zero map. The statement at n = 14 and the classification statement ("the only
option with a single real spinor has symplectic even part; nothing exists
with so(64,64)") are **[recalled]**.

## 4. Part C — term-by-term comparison

Engine: explicit supermatrices over the truncated Grassmann algebra, n = 4
and 6 **[computed]**; closed formulas at n = 14 **[computed]**.

```
I_F[tau; T, t] = -(nE/N) taubar^J [ G_JAB d^A + (2/3)({T^A, G_JAB} - t^A G_JAB) ] tau^B + (kappa/N) taubar_J tau^J
dressing by g = exp[[0,nu],[nubar,0]]:
  tauhat = zeta - d_A nu
  That   = T + (nu zetabar - zeta nubar) - (1/2)(nu d_A nubar - d_A nu nubar)
on a background solving the bosonic equation:  I2(zeta, nu) = I_F[zeta - d_A nu]  exactly
```

checked on a random dense background (zeta-zeta block, the three parts
separately), at T = 0 and at T0 = x0 G with the on-shell kappa (bosonic
gradient zero in all components, by independent nilpotent infinitesimals),
and seen to FAIL off shell (kappa = 7). True gradient of the bosonic action
at generic constant T: `(2/3) nE [E3A(T^T) + mid] + kappa T`,
`mid_j = -sum T^a G_jab T^b`.

| block | literal extension | draft (eqs. 9.16-9.18, 10.10) | status |
|---|---|---|---|
| zeta-zeta, first order | `G_JAB d^A`, coefficient 1 | "* shiab d" (reading R1; Einstein form checked n = 4, 6, 14) | MATCH |
| zeta-zeta, coupling to the displacement | `(2/3)({T, G} - t G)` | minimal | MISMATCH |
| zeta-zeta, zeroth order | `-(kappa_1/nE) g` (metric type) | absent | MISMATCH |
| zeta-nu | `+(kappa_1/nE) d_A` | `d_A`, coefficient 1 | MATCH in type (coefficient removable) |
| nu-zeta | `+(kappa_1/nE) d_A^*` | `-d_A^*` | MATCH in type, sign UNDETERMINED |
| nu-nu | `-(kappa_1/nE) d_A^* d_A` (second order) | 0; zeroth-order kappa_2 in 10.10 | MISMATCH |
| source, shiab(zeta zetabar) type | 2/3 (true gradient) | 1 | MATCH in type |
| source `(nu zetabar - zeta nubar)` | kappa_1 | 1 | MATCH in type |
| sources with derivatives, nu-nubar sources | present | absent | MISMATCH |

**Decisive exact statement [computed on samples of (c, cbar, u) at n = 4, 6;
structure hand-derived].** Free quadratic forms
`zetabar K zeta + mm zetabar zeta + al zetabar.d nu + be d nubar.zeta + ga d nubar.d nu`
under `delta nu = c eta`, `delta zeta = d eta`: for c, cbar != 0 the invariant
ones are exactly the one-parameter family `mm (1, -1/c, -1/cbar, 1/(c cbar))`,
the complete square. With `mm = ga = 0` (the printed pattern) the two
cross-block variations are linearly independent (also at c = 0 when
u.u != 0): **invariance forces both cross blocks to vanish.**

**kappa_2 is not a parameter of the extension [computed].** Its slot (the
zeroth-order nubar-nu term) is 0 at T = 0 and
`(2/3) n(n-1)(n-2) nE x0^3 / N` at T0 on shell (engine, n = 4, 6); at n = 14:
`sum_JB G^J (a G_JB + b g_JB) G^B = 1456 . 1`, i.e. `(91/8) nE x0^3`
= **-(7/192) kappa_1 x0^2**, in a pure-gauge sector.

**Declared variants [computed].** V1 (no dual): no fermion bilinear at all.
V2 statistics: trace with anticommuting entries and supertrace with commuting
entries give nothing; trace with commuting entries is non-zero (wrong
statistics). V3: left-only and right-only contractions give the same blocks
as the anticommutator type; the commutator type has no kinetic block
(`a Lhat + b Rhat`: kinetic block = `((a+b)/2)` x the anticommutator one).
V4 (t = tr T or t = 0) and V5 (cubic coefficient doubled: 4/3 in place of
2/3) change coefficients only. V1' (single real spinor): kinetic term zero.
None reproduces "non-zero cross blocks with zero nu-nu block and no
zeta-zeta zeroth-order term".

## 5. Part D — the reviewer's supporting computation: REFUTED as stated

Claim tested: the variation of the vector-spinor kinetic term under
`delta zeta = d_A eta` is cancelled, through `delta varpi ~ eta zetabar - zeta etabar`,
by the anticommutator-type bosonic expression and by no other.

* **[computed, explicit Grassmann algebra n = 4, 6; matrices n = 4, 6 and two
  dense integer samples on Cl(7,7)]** the (zetabar, eta) channel of the
  variation of `zetabar^j G_jab D^a zeta^b` is exactly
  `zetabar_j G^{jab} F_ab eta` summed over a<b: one-sided, G left of F.
* **[computed]** L(F) and R(F) are linearly independent in the draft setting,
  and the unique member `a L + b R` equal to that channel is (1, 0): **L
  alone**, an equal mixture `-(1/2)(E3A + E3C')`, NOT the anticommutator type.
* **[computed]** the (etabar, zeta) channel is `-L(F) - sum [T^j, G_jab] M^a`;
  the remainder is non-zero and the channel is not in span{L, R}: **no member
  cancels both channels.**
* **[computed, n = 4, 6]** internal model (F commutes with the Clifford
  algebra): L = R, the remainder vanishes, the anticommutator type does
  cancel, but with the literal normalisations the channel sum is
  `(nE/N) R(F) != 0`: off by a factor 2.
* Part C: for `a L + b R` the fermion kinetic term is proportional to (a + b),
  zero for the commutator type. That, not the cancellation, is what selects
  an anticommutator component.

The exploration used sparse integer samples at n = 14; this port uses dense
ones. **[not ported]**: the symmetrised kinetic variants (K1p, K2, K3), the
post-hoc decomposition for K2, the internal model at n = 14.

## 6. Part E — conditional consequences (CONDITIONAL on adopting the literal extension)

* **[computed]** at T0 = x0 G (flat, on shell: `kappa_1 = -312 nE x0` at
  n = 14, from `E3A(T^T) = 312 x^2 G`, `mid = 156 x^2 G`) the one-form spinor
  has the operator `G_JAB d^A - 16 x0 G_JB + 312 x0 g_JB` (general n:
  `a = -(4/3)(n-2) x0`, `b = 2(n-1)(n-2) x0`; engine at n = 4, 6, contraction
  identities at n = 14; minimal coupling would give -12 x0). Both zeroth-order
  terms pair opposite chiralities of the 14-dimensional spinor: Dirac
  (vector-like) type.
* **[proved along the family u(s); all u by covariance, hand-derived]**
  n = 14, x0 = 9 (homogeneity in (u, a, b) makes x0 general): in a light-cone
  vector basis the 1792 x 1792 matrix splits into 384 blocks of size 2 and 64
  of size 16; the determinant of every small block is proportional to
  `(s - s1)` and of every large block to `(s - s1)^6 (s - s2)`, s = u.u,
  `s1 = (328 x0)^2`, `s2 = (82 x0/9)^2` (identity verified at more points than
  the degree; total degree 832 = 13 x 64). Exact kernels: 768 on the first
  shell, 64 on the second, 0 at u = 0, at null u and at generic u. Trivial
  background: the same structure with shells `kappa'^2` and `(kappa'/12)^2`.
  **No massless mode of any spin at either background for kappa_1 != 0: zero
  massless families.** The exploration had the determinant polynomials only
  at n = 4, 6; at n = 14 it had ranks at sample points. Cross-check without
  any change of basis: rank modulo 2147483629 = 1792, 1792, 1024, 1728 at
  u = 0, null u and the two shells **[mod p]**.
* **[computed]** kappa_1 = 0, T = 0: kernel 128 at generic u (the gauge
  directions), 832 at null u; nu absent.
* **[sampled: 32 non-degenerate samples with b != 0, 3 controls]**
  four-dimensional Lorentzian analogue, Cl(3,1), rest frame,
  `Q(E) = -h K(E)` Hermitian, `det Q(E) = C (E^2 - (b-a)^2)^4 (E^2 - mu^2)^2`,
  `mu = (b-a)(3a+b)/(2b)` (identity verified at 19 rational points). On every
  non-degenerate sample the spin-1/2-type shell (kernel 2) has a definite
  norm of sign opposite to the spin-3/2-type shell (kernel 4); with b = 0
  (tuned control) there is one shell and one sign. Includes the extension's
  values (0, 2) and (-24, 108). The exploration had 7 samples. This is a
  statement about the analogue, not about the 14-dimensional split-signature
  setting.
* **[proved by construction]** nu is pure gauge at every background in the
  extension: the action depends on (Pi, nu) only through the dressed field.
* **[not ported]** the curved Einstein-point coefficient
  (`b = 312 x0 - 15/(2 L x0)`), the floating-point cross-check in a second
  representation.

## 7. Verdict, in the exploration's pre-declared terms

* Supporting computation (D): **REFUTED as stated.**
* Overall: the rule "REFUTED needs a text contradiction or a structural
  mismatch in blocks that no declared variant repairs, together with D
  refuted" is met on both counts. The exploration's own pre-run expectation
  ("partially supported") was softer than its rule; the rule was not changed.
* What stands: the algebraic half (section 3), and that the text permits an
  odd version of the inhomogeneous group.
* **[post hoc, exploration's observation, not pre-registered, not tested
  here]** the printed pattern `[[K, d],[-d^*, 0 or kappa_2]]` is that of a
  gauge-type operator K together with nu acting as a multiplier enforcing
  `d_A^* zeta = 0`.
* The exploration's least-sure items, recorded as such: (i) its reading of the
  garbled eqs. 9.16 and 10.10; (ii) health judged on a four-dimensional
  analogue; (iii) the literature read only through automated summaries
  (Alvarez, Pais, Zanelli 2013, arXiv:1306.1247; Francois, Ravera 2024,
  arXiv:2412.01898, arXiv:2405.04379; Alvarez, Villavicencio, Zanelli 2026,
  arXiv:2606.06221; Troncoso, Zanelli 1997, arXiv:hep-th/9710180; Kallosh,
  Kofman, Linde, Van Proeyen 2000, arXiv:hep-th/0006179; Buchbinder, Snegirev,
  Zinoviev 2014, arXiv:1405.7781). None of it enters a check.

## 8. Failures, redefinitions, departures

**Of the exploration (from its outcome file).** (1) Its real-form closure
test used C_- as Hermitian form at n = 4, where C_- is antisymmetric; replaced
by i C_- there. (2) Its source-coefficient check first compared elements
including the degree-0 part; restricted to the bilinear part. (3) A patch of
its part D aborted on its own assertion and a slow version started; stopped
and patched, no result involved. (4) 12 of 101 fragment checks failed on
Unicode variants until a normalisation was stated. (5) Its first sample
momentum for the invariance test at n = 4 was null; a second was added.
(6) Post-hoc additions: the K2 decomposition, more Lorentzian samples, the
kappa_2 slot, the multiplier reading. No convention, rule or variant list was
changed after its first run.

**Of this port.** (1) The first build failed on a C# name clash in `PartC.cs`;
no result involved. (2) The quote-table pin was a placeholder on the first
run of part A (the check failed by design), then set; it was set a second
time after the topic LABELS of the table (not the fragments) were reworded
for word hygiene, and a third time after three more non-load-bearing
fragments (lines 2705, 2706, 3558) were dropped for the same reason. All
three settings preceded the first full run; no fragment ever failed its line
check. (3) A `-v` flag was added after the first run of part B.
(4) No check was redefined after a result was seen; every check of parts B-E
passed on its first execution. (5) Departures from the exploration, all
declared in `predictions_before_run.txt` before the first build: fragments
read from this file instead of source code; ten fragments dropped, one
added; full Jacobi enumeration; determinant identities at n = 14; dense
samples at n = 14 in part D; larger Lorentzian sample grid; integer (not
rational) samples at N = 128; this port strips Unicode format characters in
its normalisation in addition to the exploration's rules. (6) Word hygiene in
the copies: `predictions_before_run_x670.txt` has ONE word replaced and
marked; `exploration_scripts/A_quotes.py` has ten fragments and one search
pattern withheld and marked, so that copy checks 91 fragments, not 101;
`exploration_scripts/E_consequences.py` has two words of its first comment
line replaced and marked. No other script was edited.

**What an independent verifier should re-derive first.** (a) The invariance
statement of section 4 by hand (four coefficients, four conditions). (b) The
one-sidedness of the kinetic variation in section 5 on paper for abelian-plus-
Clifford-valued M_a. (c) The readings R1/R2 of eqs. 9.16 and 10.10 against
the PDF, since the mirror is garbled there. (d) The determinant exponents
(6, 1) of the 16 x 16 blocks with independent code.

## 9. Draft fragments (machine-checked; one per line: line | role | topic | fragment)

The fragments are verbatim from the text mirror; the roles and topic labels
are ours.

<!-- quote-table-begin -->
```text
L1130 | CONTEXT | eq 3.24 spinor form | < ψ L + ψ R , σ L + σ R >= ψ L (σ R ) + σ L (ψ R )                   (3.24)
L1158 | CONTEXT | u(64,64) contains i Lambda^0 | u(64, 64)“ = ”         Λ4i+2          iΛ4i         Λ4i+1         iΛ4i+3 ⊂ ClR(7,7) ⊗ C (3.27)
L1162 | CONTEXT | adjoint operation | in the Clifford Algebra is given by the operation of composing the canonical
L1519 | CONTEXT | title of section 5 | Unified Field Content: The Inhomogeneous
L1520 | CONTEXT | title of section 5 | Gauge Group and Fermionic Extension
L1540 | CONTEXT | 5.1.2 unified field | There is a single unified field ω native to Y . Here our interpretation of Unified
L1541 | CONTEXT | 5.1.2 unified field | field is interpreted to mean unified in an algebraic sense of indecomposible.
L1542 | CONTEXT | 5.1.2 sub-sectors | With that said, we should say at the outset that ω is comprised of interlock-
L1552 | CONTEXT | eq 5.1 | ω = (β, χ) = ( ( ε , ( $ ), ( ν , ζ ))
L1554 | CONTEXT | eq 5.1 labels | Bosons β          Fermions χ
L1556 | SILENT | only eps non-linear | Of the four sub-component fields, only one, ε is non-linear at the level of
L1558 | CONTEXT | table 5.2 | neatly within the following simple table of tensor products:
L1560 | CONTEXT | table 5.2 header | ⊗           ad    S
L1562 | CONTEXT | table 5.2 row 0 | ε̄   ν   (5.2)
L1563 | CONTEXT | table 5.2 row 1 | $     ζ
L1654 | CONTEXT | 5.5 title | Fermions and SUSY
L1657 | SILENT | 5.5 not a true symmetry | by others. It is not a true symmetry, its ‘integrals’ are not real integrals, and
L1669 | FOR | 5.5 square roots | Galilean transformations gives us an interpretation for super-symmetric charges
L1670 | FOR | 5.5 square roots | as the square roots of affine translations.
L1677 | FOR | 5.5 nu, zeta as square roots of N | appealing to see Fermionic ν and ζ as potential square roots of the as-if Galilean
L1678 | FOR | 5.5 nu, zeta as square roots of N | group N = Ω1 (Y, ad). This is also theoretically appealing as the concept of
L1687 | FOR | 5.5 nubar zeta in N | general rubric here is that expressions like (ν̄ · ζ) can be given meaning directly
L1688 | FOR | 5.5 nubar zeta in N | as elements of N while expressions like ζ̄a · ζb are harder to directly interpret as
L1689 | FOR | 5.5 zetabar zeta | translations without more machinery as they do not initially land in the proper
L1690 | FOR | 5.5 zetabar zeta | space N and would have to be moved in gauge-covariant fashion.
L1691 | SILENT | 5.5 no more said | We may return to this in future work but do not wish to say much more as
L2002 | FOR | 7.2 graded-space-like version | with respect to the integral spin fields. The addition of the half-integral spin
L2003 | FOR | 7.2 graded-space-like version | fields leads to a sort of super-space like version of the above.
L2084 | CONTEXT | 8.2 eps sigma field | the inhomogeneous gauge group G as a non-linear sigma-field of sorts.
L2105 | CONTEXT | 9 Lagrangians: list of topics | ties, cohomological considerations for deformation complexes, so-called Super-
L2221 | AGAINST | eq 9.6 redundancy of eps equation | Ξ = Dω Υω                                           (9.6)
L2223 | AGAINST | eq 9.6 redundancy of eps equation | considered if Υω = 0 by the redundant nature of the second equation.
L2280 | CONTEXT | eq 9.13: second line carrying the kappa-2 string | κ21 Tω
L2296 | AGAINST | 9.3 four distinct fields | In the case of the Fermionic content we can at the classical level take fields
L2297 | AGAINST | 9.3 four distinct fields | ν̄, ζ̄, ν, ζ on Y to be four distinct fields when ultimately we will wish to integrate
L2298 | AGAINST | 9.3 Berezinian | out the Dirac like operator to take a Berezinian ‘integral’ in the quantum theory.
L2299 | CONTEXT | 9.3 bundles | For ν, ν̄ ∈ Ω0 (Y, S
L2300 | CONTEXT | 9.3 bundles | / ) and ζ, ζ̄ ∈ Ω1 (Y, S/ ) we can begin with operators like:
L2302 | CONTEXT | eq 9.16 row 1 | ∗}· $++       ∗} · (d0 + $+− )    $++      d0 + $+−     ζ+
L2303 | CONTEXT | eq 9.16 row 2 | ∗}   · (d0 + $−+ )          ∗}· $−−    d0 + $−+       $−−     ζ− 
L2304 | CONTEXT | eq 9.16 row vector | ζ̄− ζ̄+ ν̄− ν̄+ ρ(ε) ·
L2306 | CONTEXT | eq 9.16 row 3 | −$̄++           −d0 − $̄+−         0            0     ν+ 
L2307 | CONTEXT | eq 9.16 row 4 (first entry) | −d∗0 − $̄−+∗
L2308 | CONTEXT | eq 9.16 row 4 (second entry) | −$̄−−∗
L2309 | CONTEXT | eq 9.16 row 4 (zeros) | 0            0       ν− ρ(ε−1 )
L2314 | AGAINST | eq 9.16 other versions | noting that other versions of the theory exist including one with a non-trivial
L2315 | AGAINST | eq 9.16 other versions | map in the lower right quadrant of the operator. This two can be made to look
L2320 | CONTEXT | eq 9.17 | /ω                  =D / ω χε−1 = 0                  (9.17)
L2323 | AGAINST | after 9.17: chi is matter | where χ contains three generations of observed Fermions as well as Looking-
L2328 | CONTEXT | before 9.18 | Let us compile the Bosonic and Fermionic variations of the Spinorial La-
L2331 | CONTEXT | eq 9.18 row 1 | dAω ν + ∗} · dAω ζ
L2336 | CONTEXT | eq 9.18 row 2 | d Aω ζ
L2339 | CONTEXT | eq 9.18 row 3 | ν̄ζ + ζ̄ν + ·
L2340 | CONTEXT | eq 9.18 row 3 | }ζ̄ζ
L2341 | FOR | after 9.18 one-form on a graded-space-like structure | as a kind of 1-form on some SuperSpace-like structure over A:
L2343 | CONTEXT | eq 9.19 row 1 | Ω (Y, S   /)
L2351 | CONTEXT | eq 9.19 row 3 | Ωd−1 (Y, ad)
L2389 | AGAINST | eq 10.1 symmetries | Symmetries:            Fields:                 Equations:
L2391 | AGAINST | eq 10.1 symmetries | Te H                 Tω G                    Tω∗ Gd−1
L2423 | CONTEXT | eq 10.5 | }ω FAω + ∗kTω + σ(}
L2456 | CONTEXT | eq 10.9 kappa_1 | }ω ◦ dAω (·) + κ1 ∗ (·)                  (10.9)
L2503 | CONTEXT | eq 10.10 symmetry slot | Ω0 (ad)                         / Ω0  ⊕                                           / Ωd (/S)
L2504 | AGAINST | eq 10.10 kappa_2 | ν                              (   ∗κ2       0   )
L2507 | AGAINST | eq 10.10 caveat | [Note: This diagram is carried over from an older version and may contain
L2568 | CONTEXT | 11.1 zeta, nu types | To apply the above to our situation we recognize that ζ represents a spinor
L2569 | CONTEXT | 11.1 zeta, nu types | valued 1-form and ν a spinor on Y with U representing the Horizontal and V
L2603 | CONTEXT | 11.2 rolled up complex | To this, our rolled up Fermionic complex looks quite different under the
L2873 | SILENT | 12 theory of sections not entered | We recall that there is a theory of sections above the infinite dimensional con-
L2874 | SILENT | 12 theory of sections not entered | structions on the right hand side involved with superspaces and so-called ‘in-
L2876 | SILENT | 12 theory of sections not entered | theory and so have not entered into it here and may do so in further work if
L3065 | AGAINST | table 12.9 | 2, 2      ‘Dirac-Rarita-Schwinger’      Lepton and Hadron Fields ν, ζ       1
L3147 | FOR | table 12.11 | Fermionic Extension             Space-Time SUSY        (ν, ζ) ∈ Ω0 (/
L3153 | FOR | 12.8 charges as square roots | then in the context of a ‘superspace’ built not on M 1,3 but on A, supercharges
L3155 | FOR | 12.8 charges as square roots | pear as square roots of operators or gauge potentials. This would also allow a
L3158 | FOR | 12.8 charges as square roots | to materialize at expected energies. In this framework, the supercharges may
L3159 | FOR | 12.8 charges as square roots | already be here in the form of the ν and ζ fields as this would not be space-time
L3245 | CONTEXT | 12.9 mass from gauge potential | playing the role of the fundamental mass for the generalized Dirac equations is
L3246 | CONTEXT | 12.9 mass from gauge potential | actually part of the gauge potential. This sets up a three way linkage:
L3295 | AGAINST | 12.10 zeta second generation | Thus, part of the field ζ ∈ Ω1 (Y, S
L3296 | AGAINST | 12.10 zeta second generation | / R ) is an ordinary second generation spinor
L3297 | AGAINST | 12.10 zeta second generation | in Ω0 (Y, S/ L ) via the Dirac gamma matrix contraction while the complement
L3363 | AGAINST | 12.11 iii | are pullbacks ‫( ∗ג‬ν) and ‫( ∗ג‬ζ) of unadorned non-chiral Dirac spinors
L3364 | AGAINST | 12.11 iii | ν ∈ Ω0 (Y, S/ ) and 1-form valued spinors, ζ ∈ Ω1 (Y, S   / ) on Y . In low
L3372 | FOR | 12.11 iv | light in low gravity regimes. iv) If Super-symmetry is considered,
L3373 | FOR | 12.11 iv | it lives on the inhomogeneous gauge group and not the inhomoge-
L3392 | AGAINST | 12.11 viii | second order theory. viii) The branching rules of ν leads to the ap-
L3393 | AGAINST | 12.11 viii-ix | pearance of one family of Fermions. ix) ζ branches as a second family
L3400 | CONTEXT | 12.11 x elliptic | solutions and Υ = 0 carries an elliptic deformation complex in Eu-
L3462 | CONTEXT | symmetric product on u(n) | {a, b} = i(a · b + b · a)                (12.27)
L3537 | AGAINST | locations table | SM 1st Generation Fermions                    ‫( ∗ג‬νL )
L3540 | AGAINST | locations table | SM 2nd Generation Fermions                     ‫( ∗ג‬ζR )
L3543 | AGAINST | locations table | SM 3rd Generation Fermions                     ‫( ∗ג‬ζR )
```
<!-- quote-table-end -->
