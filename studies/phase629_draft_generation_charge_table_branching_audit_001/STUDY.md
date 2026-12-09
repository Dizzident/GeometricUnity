# Phase629 - Draft Generation / Charge Table Branching Audit

## Purpose

Test the particle-content tables of section 11 of the April 2021 draft
(section 11.3, eq. 11.1-11.6, and the related eq. 12.22 / section 12.9
statements) against exact branching of the representations the draft itself
names. This is an audit of the draft's own claims at the level of
representation bookkeeping. It makes no statement about any measured quantity
and promotes no physical claim (`promotedPhysicalMassClaimCount = 0`).

## Method (exact integer arithmetic only)

- Weights of so(14,C) in doubled units `H1..H7`; `H1..H5` are the internal
  so(10), `H6,H7` the Lorentz so(4,C). Half-spinors are sign patterns of fixed
  minus-parity, vectors are `+-2 e_i`.
- The gamma-trace maps `4 x 2 -> 2`, `10 x 16 -> 16`, `14 x 64 -> 64` are built
  in the Fock (creation/annihilation) model with entries `0, +-1`; their ranks
  are computed by exact integer elimination and each entry is checked to be
  weight-preserving. The kernels (6, 144, 832) therefore have weight multisets
  equal to exact multiset differences. The Weyl dimension formula confirms each
  kernel is a single irreducible representation.
- Irreducible content under Lorentz x SU(3) x SU(2) x U(1) is extracted with
  the Weyl alternating-sum multiplicity formula and then validated by
  rebuilding the weight multiset from independently generated characters.

## Conventions (standard choice)

- Colour: Dynkin labels `a1=(H1-H2)/2`, `a2=(H2-H3)/2`; `3 = (1,0)`.
- Weak isospin `2*T3_L = (H4+H5)/2`; the other factor `2*T3_R = (H4-H5)/2`.
- `Y = (B-L)/2 + T3_R`, `B-L = -(1/3)(H1+H2+H3)`, `Q = T3_L + Y`,
  `n = 6Y = -(H1+H2+H3) + 3(H4-H5)/2`.
- `16` = even number of minus signs; `64_even = (1/2,0) x 16 + (0,1/2) x 16bar`.
- Left-handed inventory: keep `(j1,j2)` with `j1 > j2`, replace `j1 < j2` by the
  conjugate; one multiplet per conjugate pair (real-spinor counting; a complex
  field doubles everything uniformly). "L-type" spin-3/2 means `(1,1/2)`.
- The compact SM labels are read through the maximal compact subgroup, so the
  result is the same for the compact form and for the draft's (6,4) form
  (cf. phase413).

## Readings enumerated (nothing is chosen silently)

1. **Label conventions (16):** spinor parity x which su(2) of so(4) is weak x
   sign of Y x colour naming. Relational statements are checked in all 16.
2. **Pairing of nu and zeta:** P1 = zeta valued in the half-spinor of chirality
   opposite to nu (the reading of the sentence after eq. 12.22); P2 = same
   chirality. Both are computed and reported.
3. **Starred multiplicities in the third table** (rows 20 and 21 are printed
   twice, with `*1`/`*2` and `*1`/`*1`): A = sum the printed numbers;
   B = each starred line is one copy; C = duplicate print, take the maximum;
   D = first printed line only. Reading A is primary because it is the only
   one whose total dimension is 144; all four are reported row by row.
4. **Names in eq. 11.6** (`2-/2+`, `6-/6+`, `144+/144-`): all 8 namings tested.
5. **"Imposter":** eq. 12.22 attaches the word to the spin-1/2
   `S(TX) x S(N)` term of the 832; the third table attaches it to lines of
   the 144. Both objects are evaluated separately.

## What pass / fail means

- `kind = control` checks are known-answer or internal-consistency checks
  (ranks, dimensions 16/160/144/64/192/576/832, anomaly sum rules of one
  family from the computed 16, character reconstruction, convention sweep).
  Any failure is an internal failure: `terminalStatus =
  internal-control-failure`, exit code 2.
- `kind = draft` checks compare with the draft. A `false` there is a recorded
  result about the draft (or about a rejected reading), not a program error;
  the program still exits 0 and encodes the outcome in `terminalStatus`.
- `kind = crossReference` compares with phase417's recorded `|Y|`-only blocks
  (recorded decimals are rounded to integer keys before comparison).

## Limitations

- Bookkeeping only. No operator, action, coupling, mass term, or decoupling
  mechanism is examined, so "effective chirality" is tested only as a
  statement about representation content.
- The draft does not fix its sign/name conventions; agreement is "there is a
  consistent reading", established by enumeration.
- Electric-charge fractions of the third table were reconstructed from the
  stacked-fraction PDF text layer.
- This phase is not wired into the shared validation surfaces (generator
  script, traversal project, scanner exclusion lists, phase101/phase202,
  integrity verifier, implementation doc); that must be done in a checkpoint
  by whoever owns the shared files.

## Run

```bash
cd studies/phase629_draft_generation_charge_table_branching_audit_001 && dotnet build -c Release
cd ../.. && dotnet run --no-build -c Release --project studies/phase629_draft_generation_charge_table_branching_audit_001/Phase629DraftGenerationChargeTableBranchingAudit.csproj
```

Outputs: `output/draft_generation_charge_table_branching_audit.json` and
`output/draft_generation_charge_table_branching_audit_summary.json`.
