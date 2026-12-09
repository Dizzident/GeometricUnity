# Phase635 - Effective Chirality Coupling Classification Audit

## Purpose

The April 2021 draft claims that the chiral low-energy world arises
*effectively*: a non-chiral 14-dimensional theory "decouples" into chiral
halves when certain field values are small (section 11 after eq. 11.6,
section 12.9, section 12.11 item iii). No mechanism is written down. This
phase decides, by exact representation theory, what such a mechanism would
have to do and whether the draft's own field content can supply it.

It is an audit of the draft's claim at the level of representation content
and Clifford block structure. It makes no statement about any measured
quantity and promotes no physical claim (`promotedPhysicalMassClaimCount = 0`).

## The draft's statements (quoted; full list in the output JSON)

- Eq. 9.16 (text layer damaged; the glyphs for the 1-form field, written
  `varpi` here, and for the contraction operator, written `eth` here, print
  as `$` and `}`): a 4x4 block operator on `(zeta+, zeta-, nu+, nu-)` whose
  blocks are either `varpi_++`, `varpi_--` alone (zeroth order) or
  `d_0 + varpi_+-`, `d_0 + varpi_-+` (first order), conjugated by
  `rho(epsilon)`. The lower-right 2x2 quadrant is printed as zero, with the
  remark that "other versions of the theory exist including one with a
  non-trivial map in the lower right quadrant".
- After eq. 11.6: "the full operator depicted decouples effectively into two
  separate Dirac like operators, when there is no vacuum expectation value
  pulling the various sub-fields of [varpi] to values significantly above
  zero. Thus we assert that a non-chiral total theory splits at the emergent
  level into two separate chiral theories ..."; the other half is "currently
  dark to us".
- Section 12.9: a toy system (eq. 12.12-12.17) in which the two Weyl halves
  "are only linked by the scalar curvature term of order zero"; eq. 12.20
  labels one half "Luminous Light Standard Model Family Matter" and the other
  "Dark Decoupled Looking Glass Matter".
- "As a VEV decreases" is a public remark attributed to the author; it is
  *recalled* from the task statement and not verified here.

Bosonic fields that can enter fermion bilinears: `varpi` in Omega^1(ad)
(explicit in eq. 9.16), `epsilon` (only as the conjugation `rho(epsilon)`),
the reference-connection derivative `d_0` and `eth` (metric data). Curvature
and torsion do not appear in the printed fermion operator; scalar curvature
appears only in the toy eq. 12.12; the second fundamental form of X in Y is
not used in any fermion operator of the draft (*unresolved* whether intended).

## Method (exact arithmetic only)

- Weights of so(14,C) in the doubled units and conventions of phase629
  (`Algebra.cs` of phase629 is linked read-only). Standard Model
  decompositions use phase629's Weyl alternating-sum routine, validated by
  character reconstruction. Decompositions under full-rank groups use a new
  generic engine (`RootSystem.cs`): Freudenthal characters and highest-weight
  peeling, which exhausts the multiset exactly or throws.
- Field content: `nu+-` in S+-, `zeta+-` in Omega^1 (x) S+-, split into ten
  sectors (nu, gamma-trace, F, Q, Z for each sign). The draft's halves are
  A = {nu+, zeta-} (above the dashed line of the section 11 diagram) and
  B = {nu-, zeta+}.
- Counting: one left-handed multiplet per conjugate pair of a real carrier
  (phase629 convention; a complex field doubles everything uniformly).
- Mass-type bilinears: two left-handed multiplets of the same Lorentz type can
  be paired exactly when their internal classes are conjugate. The maximal
  rank is `min(N, Nbar)` per conjugate class pair (full rank for a real
  self-conjugate class with its symmetric mass matrix). Each table row is
  cross-checked by the exact rank of an explicit pseudo-random integer
  instance of the most general allowed mass matrix (lower bound = upper
  bound).
- Clifford part (`Clifford.cs`): Cl(7,7) on the 128-dimensional Fock space;
  all 16384 monomials are signed permutation matrices, so every block
  statement is an exact integer check.

## Readings enumerated

1. Continuous group G: Standard Model group; the same plus B-L (rank 5);
   SU(3)xSU(2)xSU(2)xU(1); Spin(6)xSpin(4) (maximal compact subgroup);
   Spin(6,4); Spin(7,7) (14-dimensional level, no Lorentz split); and
   SU(3)xU(1)_em (weak isospin broken) as the comparison case.
2. Extra symmetry: none; Z2 separating the halves; Z2 by spinor chirality;
   Z2 by form degree; both; U(1) on all left-handed multiplets; U(1) with
   opposite charges on the halves; U(1) acting on nu and the gamma-trace only;
   U(1) acting on nu, gamma-trace and F. In addition all 2^10 sign
   assignments on the ten sectors are scanned for every group.
3. Invariant form: both Spin(7,7)-invariant bilinear forms on S are treated
   (they differ by the chirality operator).
4. Block labels of eq. 9.16: the `++/--/+-/-+` labels on `varpi` and the bars
   on the row fields are not defined in the damaged text. The reading used is
   structural only: blocks that carry `d_0` versus blocks that do not.

## Predictions recorded before computing, and outcome

P1 nothing is massless with no extra symmetry, for every G - held.
P2 every massless remainder has empty net index - held.
P3 with the halves separated and the Standard Model group, the remainder is
phase629's net index of half A plus its conjugate - held.
P4 singlet multiplicity among Lorentz scalars of ad is 28 - held.
P5 weak-doublet multiplicity (each sign of Y) there is 20 - held.
P6 four complete family sets per half in the decoupling limit, not uniform,
with exotics - held.
P7 the equations separate when the even-degree 0-form insertions vanish and
the conjugate half stays - held.
P8 (stated as expected, not certain) with weak isospin broken nothing is
protected even with the halves separated - held.

One expectation written into a check (not one of P1-P8) was **wrong** on the
first run: I expected the Z2 by spinor chirality to remove all five
Spin(7,7)-invariant zeroth-order bilinears. It removes three; the two
pairings of nu with the gamma-trace of the same-label zeta survive. The Z2
that removes all five is the one separating the draft's halves. The check was
corrected to the computed values and says so.

## Results

Evidence classes: **proved** (short argument below), **computed** (exact,
by this program), **recalled**, **inferred**, **unresolved**.

1. *Computed.* The full content has 104 left-handed Standard Model multiplets
   (37 distinct spin-1/2 types). With no insertion there are 214 invariant
   mass bilinears of maximal rank 104: nothing is massless. Half A alone
   leaves exactly its net index (155 spin-1/2 + 15 spin-3/2 internal states),
   reproducing phase629 row by row.
2. *Computed.* For every continuous group in the list the invariant bilinears
   pair everything. At the Spin(7,7) level there are exactly five invariant
   zeroth-order bilinears among the six irreducible pieces and all five link
   half A with half B.
3. *Proved.* The Hermitian form defining U(64,64) pairs S+ only with S-
   (computed: each half-spinor space is totally null). It is therefore itself
   the nu+ nu- mass pairing, so no subgroup of the gauge group can forbid the
   family-with-conjugate-family mass. For the same reason any subgroup that
   preserves S+ and S- acts on S- by the conjugate-dual of its action on S+
   and cannot leave S- neutral: the conjugate half cannot be "dark" with
   respect to gauge fields under which the first half is charged.
   *Computed:* the compact chirality rotations (`exp(i theta Gamma)` and the
   four-dimensional chiral rotation) are not in U(64,64); the chirality
   operator itself is a non-compact generator that preserves the pairing.
4. *Computed.* Extra gradings imposed by hand can keep k complete families
   massless (k = 0..4) but always with exactly k complete conjugate families;
   no row and none of the 6 x 1024 scanned gradings gives a net-chiral
   massless spectrum. "k families + k conjugate families and nothing else"
   occurs for k = 0, 1, 2, 3; with gradings that respect the 14-dimensional
   irreducible pieces only k = 0, 1, 2. Exactly three with all exotics lifted
   needs a grading that splits the irreducible 832.
5. *Computed.* A lone conjugate family keeps 15 of 16 states massless for
   every Standard-Model-invariant order parameter; it is fully liftable only
   when weak isospin is broken. The order parameter must have a colour-singlet
   electrically neutral component with non-zero weak isospin (minimally the
   colour-singlet weak doublet, Y = +-1/2). Such representations are present:
   20 + 20 doublets and 28 singlets among the Lorentz scalars of complexified
   ad, 104 + 104 and 112 in Omega^1(ad). *Inferred:* nothing in the draft
   selects a coupling pattern that treats the halves differently.
6. *Computed.* Clifford multiplication by a vector is chirality-odd; kinetic
   terms pair each chirality with itself, bare terms pair opposite
   chiralities. A zeroth-order bilinear with an ad-valued r-form insertion of
   Clifford degree m stays inside a half exactly when r + m is odd (checked
   for all 16384 monomials, both forms, six nu/zeta term types).
   *Proved (index parity):* in a covariantly contracted bilinear with d
   derivatives, k explicit gammas and field form degrees p, q, the number of
   free indices p + q + k + r + d is even; the spinor chiralities are equal
   iff k + m is odd; hence the term stays inside a half iff m + r + d is odd.
7. *Computed + inferred.* The draft's decoupling statement is algebraically
   coherent: when the half-linking insertions vanish the equations for the
   two halves separate. This is **not** a chiral spectrum. Both halves remain,
   both massless, the second the exact conjugate of the first and charged
   under the same connection. Half A alone is not three families either
   (multiplicities 6, 5, 4, 4, 4 plus exotics; phase629).

## What pass / fail means

- `control`: known-answer or internal-consistency checks (toy cases: one 16
  alone leaves 16 / 16 / 15 / 0 states under Spin(6,4) / with B-L / bare
  Standard Model group / SU(3)xU(1)_em; one 16 plus one 16bar leaves 0;
  phase629 counts; rank formula versus explicit matrices; Clifford relations).
  A failure sets `terminalStatus = internal-control-failure`, exit code 2.
- `result`, `draft`, `prediction`, `crossReference`: recorded findings. A
  `false` is a result, not a program error; the program still exits 0.

## Limitations

- Representation theory and algebra only. No action, propagator, dynamics,
  quantisation or stability question is examined. "Massless" means "not
  paired by any allowed mass-type bilinear".
- The spin-3/2 pieces are paired like spin-1/2 fields; no claim about a
  consistent massive spin-3/2 theory.
- The reading of eq. 9.16 rests on a damaged text layer; only its
  with-derivative / without-derivative block pattern is used.
- A mechanism outside the printed fermion operator (a constraint, boundary
  condition or localisation that keeps one half off X^4) is not excluded; the
  draft does not state one. *Unresolved.*
- The index-parity lemma is machine-checked for r = 0, 1 only.
- The note that the toy task expectation "one family alone leaves 16 states"
  holds for groups containing B-L; under the bare Standard Model group the
  known answer is 15 (the singlet has an invariant self-pairing).
- Not wired into the shared validation surfaces (generator script, traversal
  project, scanner exclusion lists, phase101/phase202, integrity verifier,
  implementation doc); that belongs to whoever owns the shared files. The
  text of this directory has not been run through the whole-repo scanners.

## Run

```bash
cd studies/phase635_effective_chirality_coupling_classification_audit_001 && dotnet build -c Release
cd ../.. && dotnet run --no-build -c Release --project studies/phase635_effective_chirality_coupling_classification_audit_001/Phase635EffectiveChiralityCouplingClassificationAudit.csproj
```

Outputs: `output/effective_chirality_coupling_classification_audit.json` and
`output/effective_chirality_coupling_classification_audit_summary.json`.
