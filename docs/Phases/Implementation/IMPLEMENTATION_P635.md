# Phase635 implementation: effective chirality coupling classification audit

Study root: `studies/phase635_effective_chirality_coupling_classification_audit_001`.
Recorded terminal:
`audit-completed-decoupling-algebraically-coherent-but-spectrum-vector-like-no-listed-symmetry-protects-families-against-conjugate-partners-chiral-spectrum-requires-unspecified-ingredient`.
Exit 0 means the audit completed; a negative verdict on the draft is a result
carried in the terminal and the checks, not a failure of the phase. Exact
arithmetic only. The audit was written by a delegated agent on 2026-12-09 and
rerun by the main session; the code has not had an independent line-by-line
review.

## Purpose

Phase634 showed the fourteen-dimensional content must be non-chiral. This audit
asks by exact representation theory whether the draft's fields and symmetries can
then leave a net-chiral unpaired spectrum, as its section 12.9 asserts.

## Recorded result (40 checks, all pass; eight predictions recorded before the run, all held)

- The Hermitian form defining U(64,64) pairs each half-spinor only with the
  other. It is itself the pairing between every family and its conjugate partner,
  so no subgroup of the structure group forbids that pairing.
- Across 54 symmetry rows (from the Standard Model group up to Spin(6,4), with
  extra gradings) and a scan of 6 x 1024 sector-sign gradings, unpaired families
  always come with the same number of unpaired conjugate families. No row is
  net-chiral.
- Clifford multiplication by a vector is chirality-odd. When the half-linking
  insertions vanish the equations for the two halves do separate, so the draft's
  decoupling statement is algebraically coherent; but both halves remain, the
  second being the exact conjugate of the first under the same connection.
- One half alone is not three families.
- The representation needed to pair off a conjugate family (a colour-singlet weak
  doublet) occurs in the bosonic content, but the draft specifies no coupling
  that treats the halves differently.

## Limits

No dynamics: "unpaired" means not paired by any allowed bilinear. The printed
fermion operator is damaged in the source; only its derivative pattern is used.

## Wiring

Generator run line (before the closed Phase627 gate), parallel traversal item,
scanner exclusions (phases 207/278/279/281/295/296), Phase101 package block,
Phase202 checklist row, and integrity-verifier asserts that pin the terminal and
the check counts. `promotedPhysicalMassClaimCount = 0`.
