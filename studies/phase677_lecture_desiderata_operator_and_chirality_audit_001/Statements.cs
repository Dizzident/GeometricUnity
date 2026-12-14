// Phase677 - recorded statements (text only; no computation): the fragment tables, labels, verdict, conflicts,
// failures and redefinitions.
namespace P677;

public static class Statements
{
    /// <summary>Fragments of the draft's text mirror, machine-checked at their lines by check E4 (the mirror prints capital omega as the ohm sign, U+2126).</summary>
    public static readonly (int Line, string Text, string Use)[] DraftFragments =
    [
        (2302, "∗} · (d0 + $+− )    $++      d0 + $+−     ζ+", "eq. 9.16 row 1 (the mirror prints the contraction operator as '}' and varpi as '$')"),
        (2303, "∗}   · (d0 + $−+ )          ∗}· $−−    d0 + $−+       $−−", "eq. 9.16 row 2"),
        (2303, "ζ−", "eq. 9.16 column label 2"),
        (2304, "ρ(ε) ·", "eq. 9.16 row vector line"),
        (2306, "0            0", "eq. 9.16 row 3: zero lower-right block"),
        (2306, "ν+", "eq. 9.16 column label 3"),
        (2309, "0            0       ν− ρ(ε−1 )", "eq. 9.16 row 4: zero lower-right block, column label 4"),
        (2313, "(9.16)", "equation number"),
        (2314, "noting that other versions of the theory exist including one with a non-trivial", "variant with a lower-right map"),
        (2315, "map in the lower right quadrant of the operator.", "variant with a lower-right map"),
        (2331, "dAω ν + ∗} · dAω ζ", "eq. 9.18 first row"),
        (2336, "d Aω ζ", "eq. 9.18 second row (the adjoint mark is on the line above)"),
        (2337, "(9.18)", "equation number"),
        (2362, "actually the obstruction term for a cohomology theory.", "the nilpotency principle in the draft"),
        (2369, "Υω = (δ ω )2 = δ2ω ◦ δ1ω = 0", "eq. 9.22"),
        (2394, "square root of the of the curvature as dA ◦ dA φ = [FA ∧ φ].", "the curvature as a square"),
        (2400, "δ1ω : \u21260 (ad) −→", "eq. 10.3"),
        (2400, "−→ \u2126d−1 (ad)      (10.3)", "eq. 10.3"),
        (2422, "δ2ω ◦ δ1ω = Υω =", "eq. 10.5"),
        (2423, "}ω FAω + ∗kTω + σ(}", "eq. 10.5: operator of the curvature plus star of the displacement"),
        (2446, "δ1,b     DLεω", "eq. 10.7: the identity-type leg"),
        (2456, "}ω ◦ dAω (·) + κ1 ∗ (·)", "eq. 10.9 first component of delta_2"),
        (2458, "δ2,b = FAω ∧ ·", "eq. 10.9 second component of delta_2"),
        (2459, "}(·) − κ1 ∗ dBω (·)", "eq. 10.9 second component of delta_2"),
        (2603, "To this, our rolled up Fermionic complex looks quite different under the", "diagram 11.6"),
        (2606, "\u2126 (/S − ,Y )", "diagram 11.6 upper half: one-forms in the negative half-spinors"),
        (2642, "ζ−", "diagram 11.6 upper half"),
        (2645, "\u21260 (/S + ,Y 14 )", "diagram 11.6 upper half: zero-forms in the positive half-spinors"),
        (2650, "ν+", "diagram 11.6 upper half"),
        (2652, "\u21260 (/S − ,Y 14 )", "diagram 11.6 lower half"),
        (2657, "ν−", "diagram 11.6 lower half"),
        (2660, "\u21261 (/S + ,Y 14 )", "diagram 11.6 lower half"),
        (2703, "(11.6)", "equation number"),
        (2705, "depicted decouples effectively into two separate Dirac like operators, when there", "decoupling remark"),
        (3295, "Thus, part of the field ζ ∈ \u21261 (Y, S", "zeta in the R-type half-spinors"),
        (3296, "/ R ) is an ordinary second generation spinor", "zeta in the R-type half-spinors"),
        (3297, "in \u21260 (Y, S/ L ) via the Dirac gamma matrix contraction", "contraction to the L-type half-spinors"),
        (3363, "of unadorned non-chiral Dirac spinors", "the draft's summary: full spinors"),
        (3385, "obstruction δω2 = Υ combining elements of Einstein-Grossman, Dirac", "the nilpotency principle in the draft's summary"),
        (3400, "solutions and Υ = 0 carries an elliptic deformation complex in Eu-", "deformation complex"),
        (3537, "SM 1st Generation Fermions", "table row: nu with index L"),
        (3537, "νL )", "table row: nu with index L"),
        (3540, "SM 2nd Generation Fermions", "table row: zeta with index R"),
        (3540, "ζR )", "table row: zeta with index R"),
    ];

    /// <summary>
    /// Short verbatim fragments of the two lectures, as extracted on 2026-12-14 from the public pages; NOT machine-checked
    /// (the transcripts are not in the repository). OX = the 2013 lecture, UC = the 2025 lecture; the public page
    /// addresses and the local extraction files to which the line numbers refer are given in STUDY.md.
    /// </summary>
    public static readonly (string Source, int Line, string Text, string Use)[] LectureFragments =
    [
        ("OX", 470, "together with trivially associated invariants that come from using the Hodge star operator on the forms.", "the Hodge-dual invariants"),
        ("OX", 470, "I’m not going to deal with them.", "the Hodge-dual invariants are set aside (reading: beta = 0)"),
        ("OX", 478, "[\\text{Ad}(\\varepsilon^{-1}, \\Phi), \\eta]", "the operator as ONE bracket with an invariant (right-hand side of the displayed formula)"),
        ("OX", 480, "In the Lie algebra piece, I can either take a Lie product, or because I’m looking at the unitary group there’s a second possibility", "commutator or anticommutator"),
        ("OX", 481, "using anti-commutators rather than commutators.", "the Jordan product"),
        ("OX", 481, "I’m going to use a “magic bracket” notation", "the bracket type is left open"),
        ("OX", 484, "\\Omega^i(ad) \\rightarrow \\Omega^{d-3+i}(ad)", "degree map: the invariant has degree three"),
        ("OX", 497, "the bracket respects the action of the gauge group", "equivariance"),
        ("OX", 516, "this contains all of the information, when \\(\\pi\\) is zero, in Einstein’s tensor.", "the Einstein requirement"),
        ("OX", 517, "+ *T_{\\varepsilon, \\pi} = 0", "the displayed equation ends with the star of the displacement"),
        ("OX", 519, "This operator should shear off the analog of the Weyl curvature just the way the Einstein’s projection shears off the Weyl curvature", "the Weyl requirement"),
        ("OX", 523, "These two tensors together should be exact, and this tensor on its own should be exact.", "exactness remark"),
        ("OX", 533, "together with a copy of the 1-forms tensored in the spinors.", "matter content: zero-forms and one-forms in the spinors"),
        ("OX", 537, "the exterior derivative coupled to a connection, but in the case of spinors we’re going to put a slash through it. Let’s make this the identity.", "the identity leg"),
        ("OX", 540, "the obstruction to it being a true complex—to nilpotency—should be exactly the generalization of the Einstein equations", "the nilpotency principle"),
        ("OX", 543, "And if shiab is a derivation, you can start to see that that’s going to be curvature, so you want something like \\(F_A\\) followed by shiab over here to cancel.", "the derivation remark"),
        ("OX", 546, "So I’m going to take minus the derivative with respect to the connection", "the second derivative operator"),
        ("OX", 549, "The difference between them has been to be a zeroth-order, and it’s going to be precisely the augmented torsion.", "two connections, A - B = T"),
        ("OX", 555, "There are going to be plus and minus signs", "signs"),
        ("OX", 555, "I’m not able to keep that straight.", "signs not kept straight"),
        ("OX", 557, "the differential operators fall out and you’re left with an obstruction term that looks like the Einstein field equation.", "the nilpotency principle"),
        ("OX", 564, "\\(\\Omega^0(ad)\\), \\(\\Omega^1(ad)\\), direct sum \\(\\Omega^0(ad)\\), \\(\\Omega^{d−1}(ad)\\), and it’s almost the same operators.", "the bosonic twin has an extra zero-form summand"),
        ("OX", 567, "You’ve got two somatic complexes, right? One of them is Bose, one of them is Fermi.", "two complexes"),
        ("OX", 576, "*d_A^* \\zeta = *\\nu", "first fermionic equation: an undifferentiated nu"),
        ("OX", 579, "+ *\\zeta = F_A", "second fermionic equation: a star-zeta term on the left"),
        ("OX", 580, "+ *\\nu $$", "second fermionic equation ends with a star-nu term (degree-inconsistent if read literally)"),
        ("OX", 582, "I guess I didn’t write them in", "derivatives not written"),
        ("OX", 583, "two of these terms are zeroth-order, three of these terms would be first-order", "orders of the terms"),
        ("OX", 585, "These are two separate equations, right?", "two equations"),
        ("OX", 643, "as long as there were cross terms these two halves would talk to each other.", "cross terms between the halves"),
        ("OX", 773, "I think this would be sort of analogous, if I’m not mistaken, to trying to take the Ricci curvature from the entire Riemann curvature.", "what the displayed example is said to do"),
        ("OX", 774, "you can choose the shiab operator to be bespoke and get the contractions that you need.", "many operators; the choice is left open"),
        ("UC", 173, "zero forms valued in the positive spinors, direct sum one forms valued in the negative spinors", "the chirality assignment"),
        ("UC", 179, "you can take the ordinary de Rham sequence tensored with spinors.", "the rolled sequence"),
        ("UC", 180, "if you can find some way of filling in this middle map", "the middle map"),
        ("UC", 184, "This thing here is the rolling up of what would normally be an elliptic sequence if there is no obstruction", "the rolled sequence"),
        ("UC", 185, "which takes a two form- valued in the spinors and maps it back into one forms valued in the spinors.", "the spinor operator: two-forms to one-forms"),
        ("UC", 186, "then you knock it back from two forms to one forms with this ship-in-a-bottle operator", "the spinor operator"),
        ("UC", 187, "you want a zero in a, um, self-adjoint operator that looks like that in order to get wildly different eigenvalues.", "a zero block is wanted"),
    ];

    public static void Fill(Dictionary<string, object> t)
    {
        t["labels"] = new Dictionary<string, string>
        {
            ["proved"] = "exact identity or exact computation plus a stated argument written out in STUDY.md",
            ["exact"] = "computed here in exact arithmetic (Gaussian rationals, integer ranks, exact polynomial identities); exhaustive where stated",
            ["exact + covariance"] = "exact at representatives; extended to all covectors by equivariance (machine-checked infinitesimally, all 91 generators) and a classical fact that is cited, not machine-checked",
            ["exact by characters"] = "an exact finite sum whose meaning rests on Weyl's character formula (classical; not re-proved)",
            ["modular"] = "none: no modular rank is used in this study",
            ["sampled"] = "none in a verdict; pseudo-random basis inputs are used only as NECESSARY conditions that are matched by formal identities (D4) and as a sample for a consequence of verified relations (A1)",
            ["inferred"] = "a conclusion that is not proved (stated where it occurs)",
            ["reading"] = "a choice of how to read a text; ours, and it could be made differently",
        };
        t["verdict"] =
            "(a) The nilpotency principle ALONE selects nothing. Plain two-step reading: the second-order part vanishes for every algebraic operator, and the strict zeroth-order condition has the complex solutions span{L, L'} and NO solution in the real span (C1). Identity-leg reading: the principle holds by construction for the bracket type that matches a sign, because the underlying identity is trivial (C2). Rolled reading: the vanishing of the third composite is the gauge-perpendicularity selector already known from phase632 (C3). "
          + "(b) What the author's requirements do. The Weyl requirement and equivariance hold for every member of the span and select nothing (D3, A6). The Einstein requirement, read strictly as 'proportional to Ric - R g/2 at zero displacement', by itself leaves a 14-dimensional subspace of the span (D5); inside the gauge-perpendicular family (4 dimensions, A4) it EXCLUDES the commutator-type plane (gamma + delta Om)E3C, on which the output is ZERO (D2, D5), whereas the literal derivation remark selects exactly that plane (D4). With one pure bracket type (the sign reading s = +1 of the identity-leg complex, C2) or, independently, with formal self-adjointness (A7; phase668), what remains is the TWO-dimensional real family (alpha + beta Om)E3A. Relative to the 16-dimensional span this is a narrowing of the operator blocker from the author's own stated requirements. Relative to phase668 it is NOT a further narrowing: that family already was the formally self-adjoint locus of the span. What is new is that the author's Einstein requirement lands on the same family independently and decides the bracket type (anticommutator) against the literal derivation remark. The ratio beta/alpha is left FREE by every stated requirement; the chirally projected members beta = +-alpha are not singled out; 'beta = 0' is a reading of one remark. "
          + "(c) For that family the earlier phases apply unchanged: every member is formally self-adjoint with a symbol kernel strictly larger than gauge (phase668); real solutions of the displacement equation exist for every value of the constant on the literal background (phase671); at the two chirally projected points beta = +-alpha nothing propagates (phase672). The narrowing does not remove any of these findings. "
          + "(d) The 2025 chirality assignment (nu in the positive, zeta in the negative half-spinors) supports the pairing of eq. 9.18 read literally, which closes on {zeta-, nu+} (E1), and shows that the labels of eq. 9.16 cannot be read uniformly: 2 of 16 conventions are consistent, both with the nu labels opposite to the zeta labels, and then 9.16 has the same first-order pairing as 9.18 and as the draft's diagram 11.6 (E2, E4). This REDUCES the ambiguity recorded in phase673 (which printed form) in favour of 9.18, i.e. of the reading under which phase673 found frozen shells and phase674 found no exact shell. "
          + "(e) Frozen symbol of the identity-leg variant: det = (k2 s - k1 c)^128 (s - k1^2)^768 (144 s - k1^2)^64 for all covectors (F1, F2); the lower-right identity alone gives no shell; with the star-zeta term shells appear at values set by k1, c, c', which the complex does not fix; 144 = (n-2)^2 is the only parameter-free number (F3, F4). These are frozen-symbol statements; phase674 showed that frozen shells do not survive exact reduction on the literal background. "
          + "Nothing here is a statement about nature; no measured value enters; nothing is promoted.";
        t["conflicts"] =
            "CONFLICTS among the author's own statements (each with fragments in the tables): (1) a zero block is wanted (UC:187 'you want a zero in a ... self-adjoint operator'; draft 2306/2309, zero lower-right block of 9.16) versus the 2013 identity leg (OX:537 'Let's make this the identity'; OX:576 with an undifferentiated nu; draft 2314-2315 'one with a non-trivial map in the lower right quadrant'). (2) the draft's full non-chiral spinors (3363 'unadorned non-chiral Dirac spinors') versus the 2025 half-spinor assignment (UC:173); the draft's own table and diagram already carry the half-spinor labels (3295-3297, 3537/3540, 2606-2650). (3) the literal derivation (OX:543 'if shiab is a derivation') versus the Einstein requirement (OX:516): inside the gauge-perpendicular family the literal derivations are exactly the commutator type, which is zero on Riemann-type curvature; the Einstein-carrying type is the anticommutator, which is not a derivation but satisfies the mixed-bracket identity (D4, D5; for the whole span see 'qualificationOfTheDerivationConflict'). (4) the draft's printed operator shape is a sum of two-term building blocks none of which is gauge-perpendicular (A4: 0 of 20), whereas the 2013 single bracket with the degree-three invariant (OX:478, OX:484) is gauge-perpendicular (it is the E3 family).";
        t["ourChoices"] =
            "(1) where the identity leg sits (on zero-forms to zero-forms; the board diagrams were not available); (2) that the operator on zero-forms is TIED to the operator on two-forms (one invariant); (3) the sign s; (4) the reading of the degree-inconsistent last term of OX:579-580 ('*nu' read as '* d nu'; the literal reading is a top-degree term in an equation of degree d-1 and was not computed); (5) beta/alpha; (6) the label convention of eq. 9.16; (7) reading 'a member acts on spinors' as 'keep its left-multiplication part'; (8) reading the Einstein requirement as proportionality to Ric - R g/2 (not merely as injectivity on the Ricci tensor).";
        t["unresolved"] =
            "the four board diagrams of the complex in the 2013 lecture were not available to the exploration; its maps are reconstructed from the narration. Which arrow 'Let's make this the identity' labels cannot be decided without them. Two garbled transcript passages (OX:493 '3 + i'; UC:180 a number of dimensions) are flagged and not used.";
        t["disagreementsWithTheExploration"] = new[]
        {
            "Numbers, ranks, dimensions, coefficients and factors: NONE. Every figure of the exploration's outcome file is reproduced: rank 16 with 4 identities; gauge-perpendicular rank 12 / dimension 4; left-only 4 / real 0; identity-leg family 6 / real meet 4; tied operator 2 and 2; rolled constraint rank 2; symbol ranks 128 / 1664 / 128 and 960; all 20 Riemann-type coefficient rows; the two consistent label conventions of 9.16; the determinant with exponents 128, 768, 64 and the factor 144.",
            "QUALIFICATION (an addition, see 'qualificationOfTheDerivationConflict'): the exploration tested the derivation readings only inside the gauge-perpendicular family. In the whole 16-dimensional span the literal derivations form a larger space; the result is recorded in check D4.",
            "Sign: the exploration wrote the determinant with +-; in this study's conventions the sign is + on both axis classes and at every spot check.",
            "Normalisation: the exploration reconstructed the 20 raw operators 'up to Hodge signs and normalisation' and found E3A = -first[G,C] - (1/2) second[CC] + (1/2) second[AA] in ITS normalisation; with the linked phase632 tables themselves E3A = first[G,C] - second[G,C;Gamma2,C] + second[G,A;Gamma2,A] (A5). Only spans were compared in the exploration, so this is not a contradiction.",
        };
        t["failuresOfTheExploration"] = new[]
        {
            "(1) its expectation P10 contained a wrong factor k1^128 in the frozen determinant; it was caught by a hand re-derivation while the first symbol run was still computing and before any output was seen; the expectation file was left unchanged and the failed comparison kept.",
            "(2) symbol script, run 1: symbolic determinants on symbolic blocks did not finish in about 9 minutes; killed by PID; rewritten with exact domain matrices after a speed test.",
            "(3) symbol script, run 2: a symbolic simplification of a ratio of degree-1920 products did not return in about 5 minutes; killed by PID; run 3 compares exponent tables of factor lists.",
            "(4) matrix script, run 1: 32 dense modular ranks of size 1792 were too slow and the output was unflushed; killed after 6 minutes; the rank list was reduced (L with two primes at four covectors; the others with one prime at two covectors).",
            "(5) matrix script, run 2: dense integer matrix products were too slow; killed after about 12 minutes; replaced by block sums and elementwise signs.",
            "(6) matrix script, run 3: a CONVENTION BUG was seen in its output (R' defined with Om on the other side, a labelling sign); killed; run 4 uses R'(F) = F Om g_jab throughout.",
            "(7) process handling: the first kill attempts for two runs used a PID that was not the script; both were then killed by their verified PIDs; for about 4 minutes up to three script processes ran, all pinned to cores 0-3.",
            "(8) the first output of the span script was overwritten by a rerun after a section was appended (earlier lines identical).",
            "(9) evidence classes in the exploration that were NOT exact: symbol ranks modulo primes; Riemann-type coefficients, Weyl annihilation and the derivation identities from ONE random input each; equivariance on 3 generators; the intertwiner count at n = 14 inferred from n = 4; the all-covector determinant by 'invariance, standard'.",
            "(10) not available to it: the board diagrams of the complex; the maps were reconstructed from narration.",
        };
        t["failuresOfThisStudy"] = new[]
        {
            "(1) first complete run: 25 of 27. Check E4 failed: 8 of the 44 draft fragments were not found because they were typed with the Greek capital omega while the text mirror prints the ohm sign (U+2126); the fragments were corrected to the mirror's code point (the lines were right). The verdict check failed as a consequence.",
            "(2) every computational check passed on that first run, in under five seconds. Because a first-run full pass is weak evidence, six negative controls were added AFTER it (environment variable P677_MUTATE = 1..6: one term of L dropped; one linked table value misread; one sign of the Kulkarni-Nomizu product reversed; the index of the divergence not raised; odd sign changes admitted in the Weyl-group sum; zeta assigned to the other half-spinor). Runs with the variable set write no output.",
            "(3) negative controls 1 and 3 first CRASHED the program (a missing table key; a member no longer in the span) instead of failing closed; two guards were added, after which they fail the expected checks (1: A4, A5, A6, A7, B1, C2, C3, D2, D3, D4, D5, F2, F3; 2: A2; 3: D1-D5; 4: F2; 5: B2; 6: E1; the verdict check fails in each). Control 1 does not touch F1 or C1: the dropped term does not enter at the axis covectors or at the input used there.",
            "(3b) AN INTERMITTENT BUG, found only because the negative-control runs behaved inconsistently (control 5 crashed once and ran cleanly twice; control 2 once failed D2-D5, which it cannot touch): the routine that solves for the Riemann-type coefficients read the solution off the echelon form BY POSITION, while its rows came from a hash set filled by several threads in varying order; when the first row had a zero first entry the routine reported 'no solution'. The failure direction was closed (a failed or crashed check, never a wrong number), and three complete runs had passed before it was noticed. Fixed: rows sorted, solution read by pivot column. After the fix the recorded run and all six controls were repeated several times with identical results.",
            "(4) check D4, first version, reported 'of this basis 0 are gauge-perpendicular' for the literal derivations of the whole span: a basis-dependent and misleading count. It was replaced by the dimension of the intersection with the gauge-perpendicular family (2), the rank of the Riemann-type image (2) and explicit membership tests.",
            "(5) REDEFINITION / QUALIFICATION: the commissioned statement 'the literal derivation requirement contradicts the Einstein requirement' was found to hold inside the gauge-perpendicular family and under the strict reading of the Einstein requirement, but NOT in the whole span under the weak reading (the contraction commutator is a literal derivation returning the Ricci tensor). This had been written down as an expectation (N6) before the run.",
            "(6) REDEFINITION: the commissioned wording 'a genuine narrowing' was kept only relative to the 16-dimensional span; the accounting in D5 records that formal self-adjointness alone already gives the same two-dimensional family (phase668), so the Einstein requirement adds a choice of bracket type, not a further dimension count.",
            "(7) after the first run, with its output in view, wording was changed in D4, D5, E4 and the verdict, and three derived quantities were added (the rank of the Riemann-type coefficient map on the span and the dimensions 12 and 14 in D5; the image and intersection dimensions in D4). The condition 'dimension 14' in D5 was reasoned before the second run but is NOT in the expectations file. No other check's logic was changed after the first run.",
            "(8) the outputs of the earlier complete runs were overwritten by the final run; the console logs of all runs are kept outside the repository only.",
            "(9) a wording conflict in the commission could not be met exactly: the public address of the 2025 lecture contains a word that this study was told to avoid in its own prose; the address is given once, in STUDY.md, and nowhere in the program or its output.",
        };
        t["notAttempted"] = new[]
        {
            "the degree-inconsistent literal reading of the last term of OX:579-580",
            "the frozen symbol with curvature or displacement switched on; any exact reduction of the identity-leg variant on a background (phase674 did this for eq. 9.18 read literally)",
            "a proof for general n of the pattern (n-2)^2 (three cases computed: n = 4, 6, 14)",
            "re-proving the two classical facts used: transitivity of the identity component of SO(7,7) on level sets and on the null cone; invariant polynomials of one vector are polynomials in p.p; and Weyl's character formula",
            "any statement about solutions, spectra or anything observed",
        };
        t["inputFiles"] = new[]
        {
            "docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt (repository, outside the study folder): the text mirror of the draft, read only to check each quoted fragment at its line (check E4)",
            "no other data file is read. The program looks for its own project file to locate the output folder. Source code linked read-only from phases 632, 665 and 666 is listed in the project file. The lecture transcripts are NOT read by the program and are not in the repository.",
        };
        t["method"] = "Operators on algebra-valued two-forms as coefficient tensors of two-sided multiplications (a faithful representation); exact elimination over Q(i) with checked 64-bit Gaussian rationals; the 20 raw operators from the linked phase632 tables, converted and compared on every basis input; the spinor module as signed permutations; exact integer ranks and determinants block by block; characteristic polynomials by an exact recursion; a Weyl-group sum for the intertwiner count. At most four worker threads.";
    }
}
