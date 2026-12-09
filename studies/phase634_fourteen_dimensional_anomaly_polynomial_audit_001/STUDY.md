# Phase634: exact D = 14 anomaly-polynomial data for the draft's fermion content

Exact rational computation plus analysis. No physical prediction is made or
implied; `promotedPhysicalMassClaimCount = 0`. This is a formal
characteristic-class computation. It is **not** a statement that any quantum
theory exists, is anomalous, or is anomaly-free.

It extends the phase631 audit (gauge-anomaly objection transfer), which did
not compute the vector-spinor contribution or the gravitational and mixed
polynomials.

Evidence classes:

- **(P)** proved in this document;
- **(C)** computed exactly in `Program.cs` (check ids `Knn` controls, `Rnn` results);
- **(L)** literature result recalled from memory, with confidence, and the
  control that would catch a mis-recollection;
- **(I)** inference of this audit;
- **(U)** unresolved.

Run: `dotnet run --no-build -c Release --project studies/phase634_fourteen_dimensional_anomaly_polynomial_audit_001/Phase634FourteenDimensionalAnomalyPolynomialAudit.csproj`
Result: `checks: 23/23`, 16 controls and 7 result checks.

## 0. Short answer

| Reading | Verdict (formal polynomial) |
|---|---|
| R1 non-chiral (Dirac nu, Dirac zeta), the draft's stated content | **vanishes identically** for no gauge field, compact central U(1), and spin group identified with spacetime (C, P) |
| R2 nu in S+, zeta in Omega^1 x S- | **non-zero, not factorizable**, in every gauge case and every spin-3/2 convention (C, P) |
| R3 nu and zeta in the same half | **non-zero, not factorizable**, likewise (C, P) |
| any reading, on a signature (7,7) base, read as a statement about a quantum theory | **not well-defined**: no established anomaly notion in split signature (I, U); the entries above are formal obstructions only |

R1 has two counterfactual exceptions recorded in section 5 (non-compact
directions of `gl(64,C)`), which reproduce and extend the phase631 finding.

## 1. Conventions and formulas

Weight `k` means a `2k`-form. The anomaly polynomial of a `D`-dimensional
theory is the weight `(D+2)/2` part; `D = 14` gives weight 8 (a 16-form).
Factors `i/2pi` are absorbed in the curvatures. The overall sign is the
chirality convention (positive chirality counts `+`).

| Object | Formula used | Class |
|---|---|---|
| A-roof genus | `Ahat = prod (x_i/2)/sinh(x_i/2)`, `p_j = e_j(x^2)` | L, high; controls K01, K03, K04 |
| L genus | `L = prod x_i/tanh(x_i)`, same roots | L, high; controls K02, K03 |
| spin-1/2 Weyl in representation r | `I_1/2 = [Ahat(R) ch_r(F)]` | L, high; controls K04, K06, K07 |
| vector-spinor, no gauge invariance | `[Ahat(R) tr(e^R) ch_r(F)]`, trace over the rank-`D` tangent bundle (`tr 1 = D`) | L, high; control K05 |
| gauge-fixed spin-3/2 | `[Ahat(R) (tr e^R - 1) ch_r(F)]` (ghost subtraction) | L, high; controls K08-K13 |
| gamma-traceless irreducible part | `[Ahat(R) (tr e^R + 1) ch_r(F)]` | P as a character identity, I as an operator statement |
| self-dual `(D/2)`-form field strength | `I_A = -L/8` | L, high; controls K09-K13 |

Generation of the expansions (C): `log` of the generating series, power sums
`P_k = sum x_i^(2k)`, Newton identities to `p_1..p_4`, exponential truncated
at weight 8. Every coefficient is an exact rational.

**What `zeta in Omega^1 x S` is.** Three conventions are carried throughout,
labelled by `delta` in `G = tr e^R + delta`:

- `delta = 0` **full vector-spinor.** The draft gives zeta no local fermionic
  gauge invariance, so this is the default reading: the index density of the
  tangent-twisted Dirac operator.
- `delta = -1` **gauge-fixed spin-3/2**, the standard gravitino polynomial.
  Applies only if zeta had a gauge invariance; the draft states none.
- `delta = +1` **gamma-traceless part only.** `Omega^1 x S(s)` splits as
  (gamma-traceless, chirality `s`) + (gamma-trace, a spin-1/2 field of
  chirality `-s`). As virtual representations the graded character of the
  traceless part is `(tr e^R + 1)(ch S+ - ch S-)` (P). `R01` checks
  `I_full = I_traceless - I_1/2 = I_gauge-fixed + I_1/2` (C).

The three conventions differ by multiples of `I_1/2`; no verdict depends on
the choice.

**Gauge character.** `ch(r+) = A + Dd`, `ch(r-) = A - Dd`. With
`G = tr e^R + delta`:

- R1 = `2 Ahat (1+G) Dd`
- R2 = `Ahat (1-G) A + Ahat (1+G) Dd`
- R3 = `Ahat (1+G) (A + Dd)`

## 2. Controls

All through the same code path as the D = 14 computation.

| Check | Content | Kind of known answer | Result |
|---|---|---|---|
| K01 | `Ahat_1..Ahat_4` equal recalled closed forms | L | pass |
| K02 | `L_1..L_4` equal recalled closed forms | L | pass |
| K03 | signature of `CP^n` = 1 (n = 2,4,6,8); `Ahat[CP^n] = binom(n-(n+1)/2, n)`, e.g. `35/32768` for n = 8 | theorem | pass |
| K04 | `[Ahat e^f]_n` on `CP^n` = `binom(n + f - (n+1)/2, n)` identically in f, n = 1..8 | theorem (Riemann-Roch) | pass |
| K05 | `[Ahat tr(e^R) e^f]_n` on `CP^n` = `(n+1)[binom(n+k+1,n) + binom(n+k-1,n)] - 2 binom(n+k,n)`, `k = f-(n+1)/2`, n = 1..8 | theorem (Riemann-Roch + Euler sequence) | pass |
| K06 | D = 2 charged Weyl: `(q^2/2) f^2 - p1/24`; charges {3,4 / 5} cancel the gauge term only | L | pass |
| K07 | D = 4 charged Weyl: `f^3/6 - p1 f/24`; one Standard Model generation's hypercharges cancel both terms | L | pass |
| K08 | D = 10: irreducible `p3` term of `I_3/2 - I_1/2 + n I_1/2` vanishes iff `n = 496` | L | pass |
| K09 | D = 10: `I_3/2 - I_1/2 + I_A = 0` in all three coefficients | L | pass |
| K10 | D = 10: null space of the gravitational polynomial is one-dimensional, `(-1, 1, 1)` | L | pass |
| K11 | D = 6: irreducible `p2` units 245 (gravitino), 28 (self-dual tensor): `n_H - n_V + 29 n_T = 273` | L | pass |
| K12 | D = 6: remainder is `(-1/32)(9 - n_T) p1^2`, zero iff `n_T = 9` | L | pass |
| K13 | D = 6: null space `(21, -1, 8)`, the 21-tensor-multiplet chiral solution | L | pass |
| K14 | so(14) half-spinor characters to degree 8 vs brute-force sum over the 128 weights | C | pass |
| K15 | `8![ch_8(f+g) - ch_8(f-g)] = 16 f^7 g + 112 f^5 g^3 + 112 f^3 g^5 + 16 f g^7` (phase631 control) | C | pass |
| K16 | dimension count: the vector lies in the antisymmetric square of a 14-dimensional half-spinor (and in the symmetric square for so(10), known) | C given L | pass |

Controls involving the spin-3/2 / tangent-twisted polynomial: K05 (theorem
level, includes mixed terms, runs the exact weight-8 path at n = 8), K08,
K09, K10, K11, K12, K13. Seven pass; the task required two.

What the controls do and do not pin down:

- The convention `tr 1 = D` with `-1` ghost subtraction is fixed by K08
  (495 = 504 - 9) and independently confirmed by K11 (245 = 240 + 5) and by
  K09, K12, K13.
- The sign and normalisation `I_A = -L/8` is fixed consistently by D = 6 and
  D = 10 together (five independent coefficient equations).
- K04/K05 validate all mixed gravitational-abelian coefficients without any
  physics recollection.
- **Not independently validated:** the gamma-traceless convention as an
  operator statement; the claim that a field on a (7,7) base has an anomaly
  at all (section 6). No D = 14 literature value was available to compare
  against; the D = 14 numbers are extrapolations of a code path validated at
  D = 2, 4, 6, 10 and at weight 8 by K03-K05.

## 3. D = 14 gravitational building blocks (C)

Coefficients on `(p1^4, p1^2 p2, p2^2, p1 p3, p4)`:

| Field | p1^4 | p1^2 p2 | p2^2 | p1 p3 | p4 |
|---|---|---|---|---|---|
| spin-1/2 | 127/154828800 | -113/58060800 | 13/29030400 | 1/907200 | -1/2419200 |
| full vector-spinor | 1129/77414400 | -2711/29030400 | 3211/14515200 | -17/113400 | -247/1209600 |
| gauge-fixed spin-3/2 | 2131/154828800 | -5309/58060800 | 6409/29030400 | -137/907200 | -493/2419200 |
| gamma-traceless | 53/3440640 | -41/430080 | 143/645120 | -1/6720 | -11/53760 |
| self-dual 7-form | 1/37800 | -11/56700 | 19/113400 | 71/113400 | -127/37800 |

Irreducible (`p4`, i.e. `tr R^8`) coefficient in units of the spin-1/2 one:
full vector-spinor **494**, gauge-fixed **493**, gamma-traceless **495**,
self-dual form **8128**. All have the same sign as spin-1/2 (unlike D = 10,
where the gravitino is -495).

Can anything cancel? (C, `R02`, `R03`)

- The three polynomials are linearly independent: **no** multiplicities of
  spin-1/2, vector-spinor and self-dual-form fields, of any chiralities,
  cancel the pure gravitational polynomial in D = 14. (In D = 6 and D = 10
  the same computation finds the known one-dimensional solution spaces.)
- Factorization requires the `p4` coefficient to vanish (P: `p4` has weight 8
  and cannot occur in a product of two positive-weight classes). With `p4`
  cancelled, a class in `p1, p2, p3` factorizes iff the `p2^2` coefficient
  vanishes (then `p1` divides it) or the `p1 p3` coefficient vanishes (then
  it is a binary quadratic form in `p1^2, p2`) (P). Exactly two rays of
  multiplicities `(n_1/2, n_vector-spinor, n_A)` satisfy this:
  - `(-494, 1, 0)`: polynomial `p1 (-p1^3/2560 + p1 p2/1152 - p3/1440)`.
    That is one vector-spinor with 494 opposite-chirality spin-1/2 fields
    (493 if gauge-fixed, 495 if gamma-traceless).
  - `(-2200, -12, 1)`: polynomial `-(1/512)(p1^2 - (4/3) p2)^2`.
- R2 is the ray `(1, -1, 0)` and R3 is `(1, 1, 0)`. Neither is on a
  factorizable ray. R2 has the right relative chirality but the wrong
  multiplicity by a factor of 494. This is reported as algebra only; the
  draft contains no cancellation mechanism and none is proposed here.

## 4. Readings on the single spinor bundle (the draft's actual structure)

In the draft `S` *is* the spinor bundle and `H = U(64,64)` acts on the spinor
index itself. A half `S+` is therefore **one** Weyl spinor, not 64.

How the gauge cases are treated:

- **(i) trivial.** `A = 1`, `Dd = 0`.
- **(ii) compact central U(1).** Acts by the same phase on `S+` and `S-`
  (phase631: on `S-` the group acts by the inverse conjugate transpose, which
  for a phase is the same phase). A genuine line-bundle twist: `A = e^f`.
- **(iii) spin group identified with spacetime.** Under the chimeric
  identification the connection on `S` induced from the spin group is the
  gravitational spin connection. Its curvature is already inside `Ahat(R)`
  and `tr e^R`. There is no separate gauge trace: identical to (i). (I)

Results (C; R2/R3 shown for the full vector-spinor, others in the JSON):

- **R1** = 0 in (i), (ii), (iii) for every `delta` (`R04`). Reason (P): both
  chiralities carry the same twist, so `Dd = 0`.
- **R2**, pure gravitational: `-2131/154828800 p1^4 + 5309/58060800 p1^2 p2
  - 6409/29030400 p2^2 + 137/907200 p1 p3 + 493/2419200 p4`.
  With the central U(1): pure gauge `-(13/40320) f^8`; mixed
  `-(11/17280) p1 f^6 - (331/138240) p1^2 f^4 + (253/34560) p2 f^4
  - (101/1935360) p1^3 f^2 + (361/483840) p1 p2 f^2 - (491/120960) p3 f^2`.
- **R3**, pure gravitational: `53/3440640 p1^4 - 41/430080 p1^2 p2
  + 143/645120 p2^2 - 1/6720 p1 p3 - 11/53760 p4`.
  With the central U(1): pure gauge `(1/2688) f^8`; mixed
  `(1/1920) p1 f^6 + (23/9216) p1^2 f^4 - (17/2304) p2 f^4
  + (13/645120) p1^3 f^2 - (113/161280) p1 p2 f^2 + (163/40320) p3 f^2`.
- R2 and R3 are **not factorizable** in every case and convention (`R05`):
  the `p4` coefficient is `(1 - 494 - delta)` resp. `(1 + 494 + delta)` units,
  never zero (C), and adding gauge classes cannot remove it (P).

## 5. Counterfactual multiplet readings

For a general `gl(64,C)` element the connection on `S` is not a Clifford
connection and does not commute with Clifford multiplication (phase631), so
no index formula applies to it. The only formal object available is the
"decoupled" one: pretend the fermions are (spacetime spinor) x (internal
representation `S+` or `S-`). **This is 64 times the draft's field content
and is not the draft's theory.** It is included because the task asked for it
and because it is the reading under which phase631's degree-8 invariant
lives.

- **(ii') full centre GL(1,C).** Compact root `f`, non-compact formal root
  `g` (`S+`: `f+g`, `S-`: `f-g`). R1 = `15 [ch(f+g) - ch(f-g)]` plus mixed
  terms; pure gauge part `(1/168)(f^7 g + f g^7) + (1/24)(f^5 g^3 + f^3 g^5)`
  (full vector-spinor). Non-zero; factorizable in the trivial sense that an
  abelian class divides it. `g` is a non-compact direction: formal only.
- **(iii') internal so(14), decoupled.** `ch(S+) - ch(S-) = E` (Pfaffian) at
  weight 7 and nothing else through weight 8 (K14). R1 = 0 without the
  central U(1); with it R1 = `(15 + delta) f E`: non-zero, factorizable as
  `f` times `E`. R2/R3 non-zero, not factorizable.
- **(iv) gl(64,C) Cartan.** `S+` roots `rho_j = t_j - i s_j`, `S-` roots the
  complex conjugates; `a_k = Re sum rho^k/k!`, `d_k = i Im sum rho^k/k!`.
  R1 = `2 (15 + delta) d_8 + (3/4) p1 d_6 + (23/192) p1^2 d_4 - (17/48) p2 d_4
  + ...` (full: `30 d_8`). This is phase631's `2i Im Tr_+ X^8` times the
  component count `1 + 14 + delta`, now with its gravitational companions
  (`R07`). Vanishes on the compact `u(64)` (`d_k = 0`); non-zero in mixed
  compact/non-compact directions; **not factorizable** (`d_8` is an
  independent generator). R2 pure gauge `-13 a_8 + 15 d_8`; R3 `15 a_8 + 15 d_8`.

## 6. Signature: (1,13) versus the draft's (7,7)

- **(1,13)**, `s - t = 4 mod 8` (L, high). Weyl spinors exist; complex
  conjugation preserves chirality (`D = 2 mod 4`), so single-chirality
  content is possible and gravitational anomalies exist; the degree-16
  polynomial is the standard object. Half-spinors are quaternionic: no
  Majorana and no Majorana-Weyl condition, only symplectic (paired) reality
  conditions. A self-dual 7-form field strength exists.
- **(7,7)**, `s - t = 0 mod 8` (L, high; consistent with phase631's explicit
  real representation). `Gamma^2 = +1`, `S+` and `S-` are real
  64-dimensional representations, mutually dual, each null for the invariant
  (64,64) form. Majorana-Weyl spinors exist. But the vector lies in the
  antisymmetric square of a half-spinor (K16), so a single real half-spinor
  Grassmann field has **no** first-order kinetic term (P given the recalled
  decomposition); a complex half-spinor has one, via the form pairing `S+`
  with `S-`.
- **Does the anomaly notion apply in (7,7)?** Plainly: not in any
  established sense (I). The standard derivation continues a Lorentzian
  theory to a Euclidean elliptic operator and reads the anomaly from a family
  index. With seven time directions there is no such continuation, the
  first-order operator is ultrahyperbolic and has no index, and there is no
  Hamiltonian or unitarity statement for an anomaly to threaten. What
  survives is algebra: the invariant polynomials of `so(7,7)` and `so(14)`
  agree after complexification, and the descent construction is
  signature-blind. So everything above is a **formal characteristic-class
  obstruction**. Whether a quantisation on a (7,7) base would generate it is
  unresolved (U), and the draft supplies no quantisation.
- The draft's physical fields are pulled back to a four-dimensional `X`.
  Nothing here addresses a four-dimensional anomaly after pull-back (U).

## 7. Verdicts

| Reading | Gauge case | Verdict |
|---|---|---|
| R1 | trivial / compact central U(1) / spin identified | vanishes identically |
| R1 | full centre GL(1,C) (counterfactual, non-compact) | non-zero, factorizable (abelian factor) |
| R1 | internal so(14), decoupled | vanishes identically |
| R1 | internal so(14) x central U(1), decoupled | non-zero, factorizable (`f E`) |
| R1 | gl(64,C) Cartan (counterfactual) | non-zero, not factorizable; zero on u(64) |
| R2 | all seven cases, all three conventions | non-zero, not factorizable |
| R3 | all seven cases, all three conventions | non-zero, not factorizable |
| all | read as a quantum statement on a (7,7) base | not well-defined: no anomaly notion in split signature |

## 8. Limitations

- Local polynomial data only: no global anomalies, no eta-invariant or
  bordism analysis.
- "Not factorizable" is an algebraic statement in the ring of independent
  invariant generators. It does not exclude mechanisms outside that form,
  and no mechanism is assessed.
- All (L) formulas were validated by controls, but the controls validate the
  formulas in D = 2, 4, 6, 10 and on projective spaces; their applicability
  to the draft's fields rests on reading those fields as standard spin-1/2
  and vector-spinor fields with a first-order operator, which the damaged
  operator (9.16) of the draft does not let this audit confirm (U).
- The identification in case (iii) is an inference from the draft's
  construction, not a statement in the draft.
- Readings R2 and R3 contradict the draft's own statement that its fermions
  are non-chiral. They are hypotheticals.
- This study is not wired into the generator, traversal, scanner exclusion
  lists, prediction package, checklist or integrity verifier; that is left to
  the coordinating session.
