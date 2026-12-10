# Phase664 - mixed-handedness content: is "two" a consequence of anything?

**Status of this document.** OUR construction: the one-form spinor fields
`zeta-` (in `Lambda^1 x S-`) and `zeta+` (in `Lambda^1 x S+`) together with a
0-form spinor `nu+`, at free level, base momentum only, internal 16 treated as
a label. It is not the author's theory, it is not a prediction, and no number
here is compared with any measurement. Every integer is a property of the
stated representation-theoretic or free-field setting.
`promotedPhysicalMassClaimCount = 0`. Not wired into the generator, traversal,
package or integrity surfaces; writes only inside its own directory.

**Origin of the results.** The results were first obtained in two exploratory Python
computations (labelled x664 and x665; sympy / numpy, exact but ad hoc). This
phase is an exact C# port and re-derivation of their load-bearing parts. The
exploration's own pre-run predictions are kept verbatim
(`predictions_before_run_x664.txt`, `predictions_before_run_x665.txt`); the
port's prediction ("the exploration will be reproduced", with the list) is
`predictions_before_run.txt`, written before the C# program was built. The
exploration scripts are copied unchanged into `exploration_scripts/` (scripts
only; they contain a scratch path and are not run by this phase).

Labels: **[proved]** exact identity or short argument from computed
ingredients; **[computed]** exact computation in this phase; **[sampled]**
exact arithmetic at finitely many points, no general statement; **[inherited]**
assumption taken over from the exploration, not checked here;
**[unresolved]**.

Run:

```
cd studies/phase664_mixed_handedness_content_and_mechanism_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase664_mixed_handedness_content_and_mechanism_audit_001/Phase664MixedHandednessContentAndMechanismAudit.csproj
```

About 5 s on four cores; 31/31 checks; terminal status
`mixed-handedness-content-and-mechanism-audit-complete-exploration-reproduced-two-family-content-only-by-choice-on-tuned-locus-draft-type-operator-gives-one-no-mechanism-forces-two`.
Outputs: `output/mixed_handedness_content_and_mechanism_audit.json` and
`..._summary.json`. Linked read-only: `Exact.cs` of phase662. Own files:
`Poly.cs` (multivariate polynomials over the Gaussian rationals, exact
determinants, Sturm and Sturm-Tarski root counting), `Cliff14.cs` (sparse
integer matrices, explicit Cl(7,7), rank certificates), `VS4.cs`
(four-dimensional vector-spinor quadratic forms, helicity blocks, the health
test, the model builders), `Program.cs`.

## 0. Short answer

1. **Disagreements with the exploration: none in any result.** Every
   determinant factorisation, rank, count, Gram value and health outcome
   listed below came out as recorded. Two record-level notes: (a) the
   exploration's log labels one run "kap=7/3" but its printed mass covector
   `(-2, 4/5, 0)` is that of `kap = 2` (its script truncates 7/3 to an
   integer); computed exactly here, `kap = 7/3` gives `(-7/3, 14/15, 0)`, and
   both values meet the target, so nothing changes; (b) counting convention
   for "other" roots differs (roots here, irreducible factors there).
2. **Content [computed].** `Lambda^1 x S- = S+ + 832`; the mixed-handedness
   content `{nu+, tau, 832, 832'}` has net spin-1/2 16 index `+2`, spin-3/2 16
   index `0`, 144 index `0`.
3. **Health [proved necessity, sampled sufficiency].** With the internal-trace
   field `chi` the healthy set with that content is non-empty but sits on a
   real codimension-2 locus (one chiral kinetic sector on its gauge-type
   hypersurface plus one real mass tuning). Without `chi` it is empty.
4. **Mechanisms.** A trace-shift symmetry on `zeta+` protects the masslessness
   of `nu` and `tau` but is the decree restated and enforces neither tuning;
   compensator readings fail; a multiplier restates the decree; no involution
   fixes the kept content; the draft-type operator, read in its healthy form,
   gives ONE massless family.
5. **Verdict.** The two-family content is realisable at free level only by
   choice (a decree or its equivalent) on a tuned locus; the draft-type
   operator gives one; no mechanism examined makes two a consequence.

## 1. Method and what "healthy" means

Per helicity block of the Hermitian pencil `K(E) = E A - H` at fixed `k > 0`
(here `k = 3`, and `k = 5` in two controls), healthy means: regular; every root
real; no root with `E^2 < k^2`; the inverse pencil has only simple poles; every
residue positive semidefinite (its rank then equals the multiplicity). This is
an equivalent restatement of the exploration's criteria (kernel dimension =
multiplicity, positive definite kernel Gram). It is tested here without root
finding: the determinant and adjugate are obtained by exact interpolation, the
squarefree part by gcd, simple poles by divisibility of the adjugate, and the
signs of the elementary symmetric functions of the residues at all roots by
Sturm-Tarski counts. **Redefinition relative to the exploration**, checked
against it: on all 1052 analysed blocks whose roots are all rational, the
exploration's kernel-and-Gram test was also run and the two agree (check
`M1`).

Symbolic statements (determinant factorisations with symbols `E, k, mu` and
kinetic parameters) are exact polynomial identities over the Gaussian
rationals, valid up to the stated non-zero constant, which depends on the
choice of helicity basis. Helicity bases are explicit. Field combinations that
are identically absent (zero rows, constant null vectors) are removed.

Ranks in fourteen dimensions are exact: the rank modulo the prime
`2147483647` is a lower bound; the upper bound is either full column rank or
an exactly verified integer kernel of complementary dimension obtained by
rational reconstruction. All ranks quoted below are certified this way.

**[inherited]** The four-dimensional reduction uses a uniform bar rule
`bar(Gamma_a e) = bar(e) Gamma_a` for base and internal gammas and treats the
internal 16 as a label. Given that rule, the reduction coefficients `9/10`,
`1`, `-1/10` are exact 128 x 128 matrix identities **[computed, check A6]**.
The rule itself is not checked.

## 2. Fourteen dimensions (explicit Cl(7,7), 128 x 128 integer gammas)

* **[computed]** Clifford relations of signature (7,7); `C Gamma_a = -Gamma_a^T C`;
  `C` pairs `S+` with `S-` only and is invariant under all 91 generators.
* **[computed]** `P = (1/14) Gamma_a Gamma^b` is an equivariant idempotent on
  `Lambda^1 x S-` of rank 64 (trace), complement 832. The Weyl dimension of the
  highest weight `(3/2, 1/2^6)` is 832, so the complement is irreducible
  **[proved]**.
* **[computed + Schur]** Invariant bilinears on
  `(Lambda^1 x S-) x (Lambda^1 x S+)`: exactly 2 (`B1(1-P)` and `B1 P`, with
  `B1 = eta x C`). traceless x traceless: 1, non-degenerate (rank 832);
  trace x traceless: 0; trace x trace: 1 (rank 64). Self-pairings of
  `Lambda^1 x S-`: 0 (no pair of opposite weights) **[proved by weights]**.
* **[computed]** `nu^T C Gamma.zeta` is invariant and non-zero exactly on
  `nu (S+) x zeta+`: `nu` pairs with the trace of `zeta+`. So `nu` and `tau`
  stay unpaired only because the trace of `zeta+` is removed by hand.
* **[computed, weights]** `832 = (L;16) + (L;144') + (RS_L;16') + conjugates`;
  `832'` is the mirror. Content `{nu+, tau, 832, 832'}`: three `(L;16)`, one
  `(L;16')`; indices `+2 / 0 / 0`.
* **[computed]** Base/internal map: the trace embedding `Gamma_a eps` has base
  trace `4 eps` and internal trace `10 eps`; on traceless `zeta+` the invariant
  pairing is `hat.hat' + rho.rho' - (lambda/4 - chi/10) C lambda'`. `lambda'`
  pairs with the 832-type combination; `tau = lambda + chi` and `nu` have no
  mass term.

## 3. Four dimensions: health of the content (port of x664)

* **Control [computed].** The standard massive vector-like vector-spinor is
  healthy; determinants `4 (u - M^2)` (helicity 3/2) and `36 M^4 (u - M^2)`
  (helicity 1/2), `u = E^2 - k^2`: spin-3/2 poles only. Gamma-trace and
  divergence vanish on shell; `M = 0` has the gauge-type null vector; the
  overall sign is fixed by helicity 3/2.
* **Minimal set without `chi` [proved in its normal form].** Helicity-1/2
  determinant `(-9/2)(E+k)(u-mu^2)(-(2 alpha_R+3) u + 8 alpha_R mu^2)` for
  `b_lambda = 1`, and `9 alpha_R (E+k)(u-mu^2)(u-4mu^2)` for `b_lambda = 0`.
  The extra pole is absent only on the gauge-type hypersurface
  `alpha_R = -3/2`, and there `det'(E) tr adj K(E)` at the massless root is
  `-(729/2) mu^8 - 1944 k^2 mu^6 < 0`: the massless trace mode has negative
  residue. Healthy set: EMPTY. Added here beyond the exploration: the
  sub-case with `nu` coupled to the divergence, health-tested on its own
  hypersurface at 6 points, none healthy **[sampled]**.
* **With `chi` [proved].** Helicity-1/2 determinant
  `4 (E+k)(u-mu^2)(c u^2 - d u + e)`,
  `c = (2 alpha_L+3)(2 alpha_R+3+3 alpha_R b2^2)`,
  `d = 16 alpha_L alpha_R mu^2 + 24 mu x + (4+6 b2^2)(x^2+y^2)`,
  `e = 16 mu^2 (x^2+y^2)`; strata `b_R = 0`, `b_L = 0` and the flipped massless
  sign likewise (formulas in check B4). The target content requires
  `c = d = 0`: real codimension 2. Completeness of the normal-form strata is
  **[inherited]**.
* **Health on the locus [sampled].** 52 exact locus points (both branches,
  three strata) plus the standard point: all healthy with the target content.
  Massless kinetic sign flipped: 0 of 32. Generic members: 0 of 12. Positivity
  on the whole locus is not proved.
* **[computed]** Healthy members are not all of the decoupled standard form: a
  chirally asymmetric locus point with `b2 = 1` is healthy and its massless
  mode involves `psi^L` (this refuted a prediction of the exploration).
* **Natural 14D-contracted kinetic term [computed].** The unique shift-invariant
  14D word on traceless `zeta+` is `(a, b, alpha) = (-1, -1/2, 9/40)`, i.e.
  `alpha_L = 9/10` in the normal form, not `-3/2`; with the full contraction on
  both fields the system is NOT healthy.

## 4. Mechanisms (port of x665)

**C1 trace-shift symmetry on `zeta+`.** Invariant mass words 3 -> 1 (only the
832-832' pairing survives) **[computed]**. Kinetic words on `zeta+`: 4 -> 1,
combination `(-49, -7, 7, 4)`, proved for all covectors by linearity; the
gauge-type-invariant combination is `(-1, -1, 1, 1)`; none is invariant under
both **[proved]**. An algebraic local shift is the same as omitting the field,
so the family of section 3 is already the invariant family: 0 of 2 tunings
enforced. Index by choice of shifted field (none / `zeta+` / `zeta-` / both):
`1 / 2 / 0 / 1`. With 14D-covariant kinetic words the helicity-1/2 determinant
is `(-4/25)(E+k)^2 (u-mu^2)^2 (-A u + B mu^2)`,
`A = 39 c2^2 - 6 c2 + 36 c4 + 3`, `B = 7 c2 + 49 c4 + 3` **[proved]**: the mass
tuning becomes automatic. The massless trace-mode Gram (unit `chi`
normalisation) is `B/25` at all 81 grid points **[sampled identity]**; on
`A = 0`, `B = -(39/36)(7 c2 - 1)^2` **[proved]**. Exact scan of 361 points:
0 healthy **[sampled]**.

**C2 compensator readings.** (B) `tau'` compensating the gauge-type map on
`zeta-` with a first-order requirement is exactly the point `(c2, c4) = (1,-1)`
of the C1 family **[proved]**; trace-mode Gram `-39/25`: negative norm
**[computed]**. (A) `nu` compensating on `zeta+`: rank deficiency 2, `nu` is
removed; unitary-gauge form unhealthy with 0 massless families. (C) mirror:
signed count 0, unhealthy.

**C3 the draft's own operator.** Document comparison only. Draft section 9.3,
eq. (9.16), is a 4 x 4 block operator between `(zeta-bar-, zeta-bar+, nu-bar-,
nu-bar+)` and `(zeta+, zeta-, nu+, nu-)` whose first-order entries are of the
form `d_0 + ...` and (Clifford contraction) `. (d_0 + ...)`, with the lower
right 2 x 2 quadrant printed as zero, followed by the sentence "noting that
other versions of the theory exist including one with a non-trivial map in the
lower right quadrant of the operator". Eq. (9.18) collects
`d_A nu + * (contraction) . d_A zeta`, `d_A zeta` and the bilinears
`nu-bar zeta + zeta-bar nu + (contraction) zeta-bar zeta`. Section 11.1,
eq. (11.1), states that the tensor product of the defining representation with
spinors "breaks into a piece representing the action of gamma matrices as
spinor endomorphisms and a second piece giving the pure Rarita-Schwinger spin
3/2 representation corresponding to the sum of the highest weights of the
factors"; eqs. (11.2)-(11.3) give its behaviour under direct sums. Section
12.10, eq. (12.22), applies this to the pull-back and says that "part of the
field zeta ... is an ordinary second generation spinor ... via the Dirac gamma
matrix contraction". (Quotations transcribed from the repository's text
extraction of the draft, where the special symbols are garbled.)
Reading at symbol level, `(zeta, nu) -> (R(p ^ zeta) + p nu, -p.zeta)` with a
two-parameter contraction `R(al, be)`: `p.R = (al + be) X` with `X` non-zero,
so only the gauge-map-type contraction `(1,-1)` has the complex property
**[proved]**. It annihilates neither trace embedding and its image is not
traceless: neither `tau` nor `tau'` is projected out **[computed]**. Symbol
ranks, exact: on `(zeta-, nu+)` 960 of 960 at a generic and at a base-timelike
covector, 512 at a null covector; the gauge-type block alone 832 and 480. In
four dimensions: the `(zeta-, nu+)` block alone has non-diagonalisable roots;
`zeta+` alone is a gauge-type field; both handednesses with the invariant mass
`m2 = -m1` are healthy with 0 massless modes; adding `nu` with its own kinetic
term, decoupled, is healthy with ONE massless family, whose kernel is `nu`
alone: both trace parts are auxiliary. The vacuum values of the bosonic entries
of (9.16) were not analysed **[unresolved]**.

**C4 multiplier.** A multiplier enforcing `tau' = 0` reproduces the decree
(also with `tau'` kinetic and mass terms present): 2. The multiplier may
acquire a kinetic term (count stays 2 for positive sign). `nu` as the
multiplier: 1. No decree, `nu`-`tau'` mass term: 1. No `tau'` mass term at all:
signed 1, unsigned 3. Tunings enforced: 0 of 2.

**C5 involutions.** None of the 16 signed products of chirality, form parity
and trace grading fixes exactly `{nu+, tau, 832, 832'}`.

## 5. Verdict table

| mechanism | massless L-type 16-families | protected | tunings enforced (of 2) | what stays hand-made |
|---|---|---|---|---|
| decree on the tuned locus | 2 | no | 0 | removal of `tau'`, one gauge-type hypersurface, one real mass tuning |
| C1 trace-shift on `zeta+` | 2 (index 1/2/0/1 by choice of shifted field) | masslessness yes, handedness of the shift no | 0 | which field is shifted; both tunings |
| C1 with 14D-covariant kinetic words | no healthy member (0 of 361 sampled) | mass tuning automatic | 1, at the price of health | - |
| C2 (A) `nu` compensates `zeta+` | 0, unhealthy | - | 0 | - |
| C2 (B) `tau'` compensates `zeta-` | negative norm (Gram -39/25) | forbidden masses yes | 1 | - |
| C2 (C) mirror | signed 0, unhealthy | - | 0 | - |
| C3 draft-type operator, healthy reading | 1 | both trace parts auxiliary | n/a | `nu` kinetic term, `m2 = -m1` |
| C4 multiplier | 2 | no | 0 | the multiplier; both tunings |
| C4 `nu` as multiplier / no decree | 1 / 1 | no | 0 | - |
| C5 involution | none exists among 16 | - | 0 | everything |

## 6. Proved versus sampled

Proved (exact identities or certified ranks): all of section 2; every
determinant factorisation; necessity of `c = d = 0`; negativity of the massless
residue in the minimal set; word counts and their validity for all covectors;
uniqueness of the contraction with the complex property; symbol ranks; the
identity of compensator model (B) with a point of the C1 family.

Sampled (exact arithmetic, finitely many points): health on the codimension-2
locus (53 points); absence of healthy members with flipped sign (32) and among
generic members (12); the C1 scan (361); the Gram formula `B/25` (81); all
single-point model evaluations in C2, C3, C4 (fixed `mu`, `k`; each model is
one exact computation at `k = 3`, some repeated at `k = 5`).

## 7. Failures and redefinitions

Recorded in the x664 exploration report:

1. Prediction refuted: "every solution is the decoupled standard form, needs
   both hypersurfaces and a complex mass tuning, and no coupling of the
   massless field to the divergence". Chirally asymmetric members and members
   with that coupling are healthy.
2. A perturbation test expected "removable mixing" to stay healthy; it failed
   because the condition sits on the Schur complement. Test corrected, both
   versions kept (both reproduced here, check B8).
3. First minimal-set run gave a singular pencil: an absent field combination
   had not been removed. Fixed by removing constant null vectors.
4. Slow dense/symbolic routines replaced by sparse matrices and exact
   interpolation; results unchanged.

Recorded in the x665 exploration report:

1. Expected gauge rank 8 for the massless four-dimensional gauge-type word on
   both handednesses; it is 4 (reproduced here, check B10).
2. "Sum of residue signs = signature of dK/dE" as an emptiness proof: INVALID
   for constrained pencils. Not ported.
3. Symbolic sign of the extra pole: no clean factor; emptiness rests on scans.
   Not ported; still sampled only.
4. Predicted that the draft's `nu` coupling makes `nu` a compensator with any
   mass: true only for a B1-only mass.
5. Prediction "14D-covariant shift family healthy at codimension 2" refuted:
   none found; the mass tuning is automatic there and positivity fails
   instead.

In this port, before the final run:

1. First build failed (an unused local function; warnings are errors).
2. First run: 30/31. Check B3 failed because my sign test for the symbolic
   residue polynomial assumed a single monomial; the polynomial has two
   negative terms. The test was corrected (all coefficients negative, all
   exponents even); the computed polynomial did not change.
3. A build failed on a variable-name clash after adding checks.
4. A diagnostic for the other sign of the trace mass first printed "unexpected
   form": at `(c2, c4) = (1,-1)` the remaining factor has degree one in `u`,
   not two. Generalised; it reports the single root `u = -104`.
5. Redefinitions: the health test (section 1); the "other" count (roots, not
   factors); own deterministic sample points instead of the exploration's.
6. Additions beyond the port: check A6; all-covector proofs of the word
   invariances; the `nu`-mixed minimal sub-case; the two-method agreement
   check M1; exact rank certificates instead of ranks modulo two primes.
7. Identifiers and comments were renamed for repository text hygiene; no
   computation changed.

Not ported: the invalid inertia shortcut; the symbolic extra-pole remainder;
the minimal-set determinants with `lambda'` kept (exploration's T5b, T5c); the
ranks for the three other contraction readings (only their failure of the
complex property is covered, by linearity); the exploration's `nu`-coupled
Gram examples on the curve `A = 0`.

## 8. Least sure

The uniform bar rule and the label treatment of the internal 16 (inherited);
positivity on the whole locus and emptiness of the C1 family (sampled only);
completeness of the normal-form strata (inherited); the reading of eq. (9.16).
Interactions, and the stability of the removal of the trace of `zeta+`, are
outside this phase.
