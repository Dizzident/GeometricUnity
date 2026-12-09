# Phase633: Draft Standard Model Group Intersection Audit

Exact Lie-algebra (and torus/centre-level group) audit of one claim of the
April 2021 draft: that the maximal compact reduction of Spin(6,4), intersected
with a unitary reduction U(3,2), gives the Standard Model group.

This is representation theory of the draft's own statement. It uses and
predicts no measured quantity. `promotedPhysicalMassClaimCount = 0`.

## Source passages (quoted)

Mirror: `docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt`.
The Hebrew letter used by the draft for the observation map is written
`[gimel]` below; nothing else is altered.

Section 4.1 (mirror lines 1392-1406):

> Given any normal bundle that is even dimensional, there is a natural question
> as to whether it admits a complex or quaternionic structure. Here the dimen-
> sion 10 being equal to 2 mod 4 suggests seeking a complex structure through
> reduction of structure group to U(3, 2) ⊂ Spin(6, 4).
> Conversely, given the non-compact nature of Spin(6, 4) it is natural to won-
> der whether the structure group breaking to a maximal compact subgroup with
> better stability behavior is advantaged. [...]
> To this end, we might also consider both reductions simultaneously and ask
> how a reduction to a maximal compact subgroup would appear if it were accom-
> panied by a simultaneous reduction to accommodate a 5 complex dimensional
> normal bundle.

Eq 4.6 is a diagram whose right-hand column reads, top to bottom:
`Spin(1, 3) × Spin(6, 4)` ∪ `Spin(1, 3) × Spin(6) × Spin(4)` ("Maximal
Compact") ≅ `Sl(2, C) × SU(4) × (SU(2) × SU(2))` ("Pati-Salam (Via Low
Dimensional Isomorphism)") ∪ `Sl(2, C) × SU(3) × SU(2) × U(1)` ("GR",
"Standard Model"). The sentence after it (mirror lines 1436-1438):

> where the Standard Model group is found within the intersection of the simul-
> taneous reductions up to a reductive factor of U(1) if the special unitary group
> SU(3, 2) is not privileged over the full unitary group U(3, 2) to begin with.

Eq 4.8 (section 4.2) gives an explicit map
`(h_SU(3)QCD, g_WI, α_WH) −→` ( `diag(α·h, α^−3)` in SU(4), `g` in SU(2)_L,
`diag(α^3, α^−3)` in SU(2)_R ), under the brace "Pati-Salam Grand Unified
Group", with SU(4) labelled Spin(6) and SU(2)_L × SU(2)_R labelled Spin(4).

Eq 4.9 is a diagram with `Spin(10, C)` above `Spin(6, 4)` and `Spin(10)`;
below them `SU(3, 2)`, `Spin(6) × Spin(4)` ("Pati-Salam") and `SU(5)`
("Georgi-Glashow"); all arrows meet at `SU(3) × SU(2) × U(1)`. The text
after it (mirror lines 1510-1513):

> Further, by privileging both a compact structure group within Spin(6, 4) and
> a complex structure on the phantom 10-dimensional representation, the Stan-
> dard Model group appears to be very close to being at the intersection of those
> requirements.

Section 11.4 (mirror lines 2816-2821):

> 2. Second to a Maximal Compact Subgroup of structure group of the Normal
>    bundle N[gimel] from Spin(6, 4) to Spin(6) × Spin(4) ≅ SU(4) × SU(2) × SU(2)
>    in accordance with the Pati-Salam theory.
> 3. Lastly to a complex structure on the Normal bundle from Spin(6)×Spin(4)
>    to U(3) × U(2) where a final reductive factor may be removed or not by
>    privileging a complex volume form.

No other passage of the draft constructs the complex structure. The only
motivation given is "the dimension 10 being equal to 2 mod 4 suggests seeking"
one.

## Conventions

- `eta = diag(+,+,+,+,+,+,-,-,-,-)`; `so(6,4) = {X : X^T eta + eta X = 0}`,
  45 explicit generators. Cartan involution `theta(X) = eta X eta`.
- Planes `(e0,e1),(e2,e3),(e4,e5)` in R^6 and `(e6,e7),(e8,e9)` in R^4.
  `E_ij` has +1 at (i,j), -1 at (j,i).
- Colour and weak generators are the phase467 ones (copied; they are local
  functions there): `J6 = E01+E23+E45`, su(3) = derived centralizer of J6 in
  so(6); `su(2)_L = span(E67+E89, E68-E79, E69+E78)`;
  `su(2)_R = span(E67-E89, E68+E79, E69-E78)`.
- Spinors: Jordan-Wigner Cl(6,4) on 32 dimensions with Gaussian-integer
  entries; `rho(X) = (1/4)(X eta)_ij gamma_i gamma_j`, verified to be a Lie
  homomorphism covering the vector action. The 16 is the chirality-plus block.
- Charges are eigenvalues of `-i rho(G)`. `B-L = (2/3)(-i rho(J6))`,
  `T3_L = (1/2)(-i rho(E67+E89))`, `T3_R = (1/2)(-i rho(E67-E89))`. `n` is the
  primitive integer multiple of the charge.
- Target pattern: `n = 6Y = 1, -4, 2, -3, 6, 0` on
  `(3,2), (3bar,1), (3bar,1), (1,2), (1,1), (1,1)`. A match is reported up to
  overall sign and 3 <-> 3bar relabelling (both are automorphisms of the
  abstract group; which half-spinor is called "16" and which triplet is called
  "3" are conventions). The raw table is always written out.

## Readings enumerated

The source is ambiguous in three places. Every combination is computed.

Complex structure J (must satisfy `J^2 = -1`, `J^T eta J = eta`):

- **split J** (commutes with theta, i.e. J = J|R^6 + J|R^4). All 32 torus
  representatives are run at the vector level; four representatives are run on
  spinors: `JR+`, `JR-` (J|R^4 = ±(E67-E89), inside su(2)_R) and `JL+`, `JL-`
  (J|R^4 = ±(E67+E89), inside su(2)_L).
- **non-split J** (`g J g^-1` for a boost g): sampled, to test whether the
  "simultaneous reductions" need a compatibility assumption.

Removal of one u(1):

- `full-unitary`: nothing removed (the draft's "up to a reductive factor of
  U(1)").
- `special-unitary`: `tr_C X = 0` for the same J, i.e. SU(3,2) / a complex
  volume form on C^{3,2}.
- `separate-volume-forms`: volume forms on C^3 and C^2 separately.
- controls: keep the centre J of u(3,2) instead; keep only the R^6 block u(1);
  keep only the R^4 block u(1).

## Results

All statements below are exact computations by `Program.cs` unless tagged.

1. `so(6,4)` has maximal compact `so(6)+so(4)` (21 = 15 + 6; trace form
   negative there, positive on the 24-dimensional complement). `so(6)` acts on
   the Cl(6) half-spinor as all of su(4); `so(4) = su(2)_L + su(2)_R`; the 16
   is `(4,2,1) + (4bar,1,2)`.
2. For every split J: the centralizer in so(6,4) is 25-dimensional with 13
   compact and 12 noncompact directions (u(3,2)); its intersection with
   `so(6)+so(4)` is 13-dimensional, derived part 11 = su(3) (8) + su(2) (3),
   centre 2 = span(J|R^6, J|R^4). **Two u(1) factors.**
3. Which su(2) survives is fixed by the orientation (Pfaffian sign) of J on
   R^4: J|R^4 in su(2)_R leaves su(2)_L unbroken and vice versa. The
   orientation on R^6 is irrelevant.
4. `special-unitary` reading: the single remaining u(1) is `2 J6 ∓ 3 J4`,
   i.e. `n = 3(B-L) ∓ 6 T3` of the broken su(2). On the 16 it is the
   hypercharge pattern for all four representatives. The two signs are the
   only two rays in the u(1) plane that give the pattern (scan of all coprime
   `a J6 + b J4`, |a|,|b| <= 12) and they are conjugate by the Weyl reflection
   of the broken su(2). Draft eq 4.8 is exactly this generator, with su(2)_L
   unbroken.
5. `full-unitary` reading: `su(3)+su(2)+u(1)+u(1)`; no hypercharge direction
   is selected (a projective line of rays).
6. `separate-volume-forms` reading: `su(3)+su(2)` only, no u(1).
7. Controls: the centre J, B-L alone, and T3 alone are not the pattern.
8. Non-split J: still an eta-compatible complex structure with a 25-dim
   u(3,2), but the intersection with `so(6)+so(4)` drops to 6 or 3 in the
   samples and contains no su(3)+su(2). A boost inside U(3,2) leaves J fixed
   (control).
9. Compact control: the same code path in so(10) gives u(5) (25), su(5) (24),
   intersection 13, special intersection 12, u(1) generator
   `i diag(2,2,2,-3,-3)` on C^5. The intersections are **the same matrices** as
   in the (6,4) case, with the same charges on the 16.
10. Anomaly sums (sum n, sum n^3, SU(3)^2-U(1), SU(2)^2-U(1), doublet parity)
    vanish for the hypercharge generator. They also vanish for every other
    u(1) tested, so they are a consistency control and select nothing.
11. Group level (torus/centre data exact): the kernel of
    SU(3) x SU(2) x U(1) on the 10 and on the 16 is the same cyclic group of
    order 6, so the image is `S(U(3) x U(2)) = (SU(3) x SU(2) x U(1))/Z_6` in
    SO(6,4) and lifts isomorphically to Spin(6,4) (full preimage: times Z_2).
    U(3) x U(2) does not lift: its preimage is a connected double cover. The
    draft's "U(3, 2) ⊂ Spin(6, 4)" is therefore literally true only in
    SO(6,4) or for the double cover. The eq 4.8 map has kernel Z_3 into
    SU(4) x SU(2) x SU(2) and Z_6 on the 16.
12. On `Sym^2(R^{1,3})` (the fibre of metrics; trace-reversed Frobenius form
    of inertia (6,4), plain Frobenius form (7,3)) the commutant of the induced
    so(1,3) is span(1, trace projector), which contains no J; after reduction
    to so(3) the Casimir eigenspaces have dimensions 2, 3, 5 and the odd ones
    forbid an invariant J.

## Derived versus chosen

Derived, given the signature (6,4): the maximal compact subalgebra and its
`su(4)+su(2)+su(2)` form, up to conjugation.

Chosen (not supplied by anything in the quoted draft):

- J itself. All eta-compatible J form `O(6,4)/U(3,2)`, dimension 20.
- Compatibility of J with the maximal compact reduction. Split J form
  `(O(6)/U(3)) x (O(4)/U(2))`, dimension 8, four components. Without it the
  intersection is not the Standard Model algebra (result 8).
- The determinant condition. The draft itself says it is "not privileged" and
  "may be removed or not".
- The L/R label. A discrete choice; the two options are exchanged by
  `diag(e5 -> -e5, e9 -> -e9)`, whose even Clifford lift preserves the 16.

Uniqueness: once a split J and the determinant condition for that J are
granted, the result is unique up to conjugation in the maximal compact
subgroup of SO(6,4) (two classes under its identity component, exchanged by
the element above; two conjugate hypercharge rays per intersection). There is
no continuous family of inequivalent answers.

Comparison with the compact statement: the claim is the textbook fact
`u(5) ∩ (so(6)+so(4)) = su(3)+su(2)+u(1)+u(1)` and
`su(5) ∩ (so(6)+so(4)) = su(3)+su(2)+u(1)` transported to the real form
(6,4); the matrices are identical. What the real form adds is that
`so(6)+so(4)` is the maximal compact subalgebra rather than one of several
maximal subalgebras. It does not derive J or the determinant condition, so
hypercharge remains chosen in the sense of phase397/phase467; the choice is
repackaged as "a compatible complex structure plus a complex volume form".

## Verdict meanings

- `draft-intersection-claim-reproduced-as-textbook-fact-conditional-on-chosen-compatible-complex-structure-and-determinant-condition`:
  all checks passed; the draft's algebra is correct under the stated extra
  choices and is not a derivation of those choices.
- `audit-internal-check-failed-review-required`: some check failed (exit 1).

## Status tags

- Computed (exact, in code): results 1-12 as stated; conjugating elements;
  kernels; freedom dimensions as differences of computed dimensions.
- Recalled (standard, not recomputed): every split orthogonal complex
  structure is conjugate to a torus representative; the Pfaffian sign is an
  SO invariant; discrete normal subgroups are central; U(3,2) is connected
  with maximal compact U(3) x U(2); component counts of the homogeneous
  spaces.
- Inferred: that the L/R choice is a labelling convention (rests on the
  computed exchange element plus the convention that "16" and "3" are names);
  that a 13-dimensional intersection forces J to be split (argued, not coded;
  only sampled).

## Limitations

- Non-split J are sampled, not classified.
- Group-level results are exact for maximal tori and centres only.
- Result 12 assumes the normal bundle carries the Sym^2 action of the tangent
  frames. It rules out a canonical (invariant) J, not a J supplied as extra
  data.
- Nothing here concerns dynamics, symmetry breaking, couplings or masses.
- Not wired into the generator, traversal, package or integrity surfaces.

## Run

```
cd studies/phase633_draft_standard_model_group_intersection_audit_001 && dotnet build -c Release
dotnet run --no-build -c Release --project studies/phase633_draft_standard_model_group_intersection_audit_001/Phase633DraftStandardModelGroupIntersectionAudit.csproj
```

Outputs: `output/draft_standard_model_group_intersection_audit.json`,
`output/draft_standard_model_group_intersection_audit_summary.json`.
