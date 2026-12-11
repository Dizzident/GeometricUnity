namespace P673;

/// <summary>Verdict, limits, labels and bookkeeping tables written to both output files.</summary>
public static class Statements
{
    public static void Fill(Dictionary<string, object> t)
    {
        t["verdict"] = new Dictionary<string, object>
        {
            ["mechanism"] = "The mechanism the draft describes in words - a zeroth-order term linking the two chiral halves of the fermionic operator, set by curvature - EXISTS on the literal background in the adopted signature for the chirally projected members and for the anticommutator-type member of the displacement equation (none for the commutator-type member, whose displacement is zero). Its strength is (n_E/kappa) times the EINSTEIN TENSOR of the total space (eigenvalues 21/4 on five legs, 15/4 on nine), not the scalar curvature of the draft's stylised sketch (section 12.9).",
            ["shellOrNoShell"] = "Whether the link produces a shell of the frozen symbol depends on which printed form of the fermionic equation is used: eq. 9.18 read literally gives, for the chiral members, a moved factor (64 of 960 light-cone factors, direction dependent); the block pattern of the labels printed in eq. 9.16 gives none. For the plain two-way link (leading structure of the anticommutator-type root as kappa -> infinity) eq. 9.18 read literally gives two exact momentum-independent shells.",
            ["shellRatio"] = "The shell ratio 33 : 35 (= 198 : 210 = (3 G_h + 9 G_f)/(5 G_h + 7 G_f)) is a parameter-free number of OUR frozen analysis of ONE member under ONE reading at LEADING order in 1/kappa, in a regime where that approximation is not controlled. It is NOT promoted, it is not a four-dimensional statement and it is not a statement about nature.",
            ["vocabulary"] = "All shell values are mass-type shell values of the frozen symbol on the fourteen-dimensional space, in units m = n_E/(4 kappa) with L = 1; the ratio is the shell ratio of the construction.",
            ["promotedPhysicalMassClaimCount"] = 0,
        };
        t["limits"] = new[]
        {
            "G1 (proved, C1-C2): the symbol sigma(P) is invertible if and only if P.P is non-zero; every statement about sigma^-1 M is a statement off the null cone.",
            "G2 (exact comparisons, check G2; orders of magnitude inferred): the frozen-coefficient approximation is NOT controlled in the regime where the plain link applies. The shell value squared is about 2450 (n_E/kappa)^2 against curvature of order 1 to 10 (R = -10, Ric/g = 1/4 and -5/4, Ric_ab Ric^ab = 115/8, and the Ricci tensor is not parallel: |nabla Ric|^2 = 81/8). It dominates the curvature only for kappa sqrt(L)/n_E below roughly 15 to 30, while the small-displacement root is certified only from kappa >= 603/8 (phase671), where the shell value squared is at most (44/67)^2, far below the curvature scale. The chirally projected solution is exact for all kappa and can be placed at small kappa, but its moved factor is direction dependent.",
            "G3: every shell here is a statement about FOURTEEN-dimensional momentum in signature (7,7) with a 5 | 9 split of the legs (four horizontal legs together with the fibre trace | nine traceless fibre legs), not a four-dimensional statement. Earlier phases found no dispersion relation on the base (phase672 and its predecessors, recalled).",
            "G4 (exact, D7): everything depends on the reading of the zeta-nu slot: eq. 9.18 literal versus the block pattern of the labels of eq. 9.16 - shell versus none. The pairing of the halves of the literal operator ({zeta_+, nu_-}, {zeta_-, nu_+}) is not the pairing of the labels printed in eq. 9.16 (C3, Q2).",
            "G5 (exact for the mechanism, E7; float for the numbers): at finite kappa the true root's coefficients on the horizontal legs and on the trace leg differ. Then the trace leg drops out of the 198-type shell (exact, with three distinct integer coefficients) and the ratio drifts: 0.9351 at kappa = 100 from the exploration's FLOAT coefficients, against 33/35 = 0.942857 at leading order.",
            "G6 (exact, E4): in the plain-link case the cofactor of the two shells has non-real roots or roots of the opposite sign: 256 of 1920 roots (2/15) at every direction examined; the cofactor as a whole is 512 of 1920 (4/15) at single-class momentum and 640 (1/3) at generic mixed momentum. For eps_C = -1 the cofactor also meets each shell at one further isolated value of the invariants (E3).",
            "G7: the moved factor of the chiral member has, for formal real momentum, the opposite sign to the plain-link shells, and every sign flips with the Clifford sign convention (D8, E6); no sign is called admissible here (signature (7,7), no time orientation chosen).",
        };
        t["labels"] = new Dictionary<string, object>
        {
            ["proved"] = new[]
            {
                "det sigma(P) = 144^64 (P.P)^960 for all P (exact covariance on 1920 dimensions + invariant theory + exact constant)",
                "det(sigma(P) + m M^) = 144^64 (P.P)^832 [(P.P)^2 + 4 m^2 (3789 P_h.P_h + 4005 P_f.P_f)]^64 for the chiral members, all P, both s, both eps_C (exact polynomial identity on families covering a Zariski-dense set of the two invariants + exact covariance under so(1,4) + so(6,3))",
                "the plain-link determinant 144^64 [(198^2 m^2 - P.P)^3 (210^2 m^2 - P.P)^7 C]^64 with the recorded cofactor C(P_h.P_h, P_f.P_f), all P, both eps_C (same argument)",
                "the leg-by-leg reduction of the plain-link operator (exact identity on a basis of momenta and coefficients; the operator is linear in both)",
                "the no-shell statement for the block pattern of the labels of eq. 9.16 (square of sigma^-1 M vanishes; also exact polynomial identity)",
                "invariance of the shell ratio under L (homogeneity)",
            },
            ["exact"] = new[]
            {
                "curvature data at seven fibre parameters; E3A and E3C of the background curvature for both Clifford signs; |nabla Ric|^2",
                "chirality blocks, ranks 896 / 64 / 64 / 960, patterns on the halves",
                "direct determinants at momenta with up to nine non-zero components (blocks up to dimension 480; Chinese remaindering under Hadamard bounds)",
                "which-blocks table, invariance table, degeneracy table (polynomial identities on one two-axis family each)",
                "cofactor polynomials and Sturm root counts; the endomorphism spectrum",
            },
            ["exactOnSamplesOnly"] = new[] { "the closed form of W for fourteen distinct coefficients (seven two-axis families, one momentum of support (3,3))", "root types of the mixed-direction quintics (five directions per eps_C)" },
            ["modular"] = new[] { "check X1 only: full-support momentum, two 31-bit primes" },
            ["floatOnly"] = new[] { "the coefficients of the true root at kappa = 100 and the ratio 0.9351 derived from them (exploration; table floatOnlyFiniteKappa)" },
            ["inferred"] = new[] { "the closed form of the Einstein eigenvalues in the fibre parameter BETWEEN the seven computed values", "the range 'roughly 15 to 30' in limit G2", "that the plain link is the leading structure of the anticommutator-type root (from the equation and A2; the root itself is not recomputed here)" },
            ["recalled"] = new[] { "phase671: existence of the small-displacement root for kappa >= 603/8; the chiral solutions are exact for every kappa", "phase672 and its predecessors: no dispersion relation on the base", "phase669 and its implementation note: transcription of eq. 9.16 and its check against the original PDF" },
        };
        t["disagreements"] = new[]
        {
            "NUMBERS: none. Every number of the exploration and of the verifier that is ported here is reproduced exactly: 21/4, 15/4, -10, 81/8, 115/8; ranks 896/64/64/960; 3789, 4005 (15156, 16020); the which-blocks table; shells 198^2, 210^2 with 384/512 and 1024/896 roots; both horizontal quartics and both nine-leg quartics digit for digit; the verifier's reconstructed quintic at 'mixed1'; the invariance and degeneracy tables; the endomorphism spectrum and its doubled version.",
            "REFINEMENT (new, neither source): for eps_C = -1 the cofactor of the plain-link determinant vanishes on each shell at ONE further isolated value of the invariants besides P_f.P_f = 0 (resp. P_h.P_h = 0); the verifier's statement '1408 only when P_f.P_f = 0 or P_h.P_h = 0' is exact for eps_C = +1 and has this one exception per shell for eps_C = -1 (check E3).",
            "CORRECTION of the exploration (already made by the verifier, confirmed): '1408 roots on the two shells' holds only at single-class or class-null momentum; at generic mixed momentum the count is 1280.",
            "WORDING: 'a quarter of the roots complex or of opposite sign' (summary of the verification) - the exact share of non-real or opposite-sign roots is 2/15 (256 of 1920); 4/15 is the share of the whole cofactor at single-class momentum (check E4).",
            "WORDING: the exploration's '896 of 960 factors stay null' is exact for single-class momenta; for mixed momenta the 64 quartics are irreducible in the two invariants and only 832 null factors can be split off as polynomial factors (along each ray the pencil still has 1792 zero roots) (check D6).",
            "STATUS: what both sources had modulo primes or on samples is exact or proved here (table upgradesFromModularToExact).",
        };
        t["upgradesFromModularToExact"] = new[]
        {
            "det sigma(P) = c (P.P)^960: exploration modulo one prime at 5 momenta, verifier modulo one prime at 3 -> PROVED for all P with the exact constant 144^64",
            "chiral determinant identity: verifier modulo one prime at about 20 momenta, exploration exact characteristic polynomials at 6 momenta plus a hand derivation -> exact polynomial identity, proved for all momenta, plus 13 direct exact determinants",
            "ranks of the zeroth-order blocks: modular in both sources -> exact",
            "which-blocks table: modular (verifier), traces at one momentum (exploration) -> exact polynomial identities",
            "plain link: characteristic polynomials at single momenta (exploration exact at 6, verifier modulo four primes with rational reconstruction) -> one closed form in the two invariants for each eps_C, proved for all momenta; multiplicity loci exact",
            "E3A(F) = -(Einstein tensor) Gamma: verifier on two random curvature tensors of Kulkarni-Nomizu type -> exact on the actual background curvature at fibre parameter 1/2, both Clifford signs",
            "invariance and degeneracy tables: modulo four primes -> exact",
            "endomorphism spectrum: verifier modulo one prime -> exact (the exploration had it exact as well)",
        };
        t["stillModularOrFloat"] = new[]
        {
            "MODULAR: momenta with all fourteen components non-zero (check X1): for the two-valued coefficients the closed forms are proved there by covariance; for fourteen distinct coefficients the modular agreement is the only evidence at full support",
            "FLOAT: everything about the true root at finite kappa (coefficients, the ratio 0.9351); nothing of it enters a check",
        };
        t["notDone"] = new[]
        {
            "Jordan structure of sigma^-1 M (ranks of its powers, the identity N^2 (N^2 + w) = 0, traces of the spectral projector by chirality): in the exploration, not ported",
            "the exploration's part on the coupled system with a bilinear source (charge rules, slaved solution): not ported",
            "the non-invariant transpose reading and the spectra with the true root at kappa = 100 (float in the exploration): not ported as results",
            "anything beyond frozen coefficients: connection terms and curvature of the background in the fermionic operator, the reduction to base momentum on the curved fibre, residues or norms of any branch",
            "factorisation over the rationals of the mixed-direction quintics and of the degree-15 cofactor with fourteen distinct coefficients",
            "the Einstein eigenvalues as rational functions of the fibre parameter (only seven values computed)",
            "the interview transcript of 2025: not quoted, not analysed here (the author's stated mechanism: see the IMPLEMENTATION notes of this phase)",
        };
        t["failuresAndRedefinitions"] = new[]
        {
            "PORT 1: first build failed with two compile errors (a name clash and an out-parameter used in a lambda); nothing had run.",
            "PORT 2: the first run of part E stopped with an exception in the invariance table (fibre parameter 1/3): the cofactor was normalised by dividing by its leading coefficient, which is not an integer division for other coefficient pairs. REDEFINED: the cofactor is the primitive integer polynomial with positive top coefficient. Checks E1-E5 had passed before the stop and were unaffected.",
            "PORT 3 (criterion changed after seeing a result): the first form of check E4 required every mixed-direction quintic to have exactly two non-real roots; at the direction e0 + 2 S01 with eps_C = +1 the pair is real and negative instead. The criterion now reads 'three positive real roots and a pair that is non-real or negative', and the directions with a negative pair are listed.",
            "PORT 4 (criterion sharpened after seeing a result): check E3 first only required the cofactor to vanish on each shell at the special locus; after the run showed one further root per shell for eps_C = -1 the check now asserts the exact structure found (order one at the special locus; no further root for eps_C = +1, exactly one for eps_C = -1).",
            "PORT 5: the first reading of the line numbers of the draft passages was off by one (a display offset); corrected before the quote check was first run. The table was then generated from the mirror itself.",
            "PORT 6: the wording of D6 was corrected after the first run (an unproved remark on factorisation over the rationals was replaced by the proved irreducibility in the two invariants).",
            "PORT expectations that failed: 'no further locus where the cofactor meets a shell' (given 75% before the run) is false for eps_C = -1.",
            "EXPLORATION (from its own record): first launch exited at once (a missing timing utility); second launch correct but far too slow and stopped by its process id; criterion C4 evaluated through traces of an oblique projector instead of dimensions (redefinition); cases 'printed' and 'endo' and the Clifford-sign switch added after first results; the hand derivation of W done after the float run; its expectation of real shells throughout for the plain link failed (non-real or opposite-sign roots).",
            "VERIFICATION (from its outputs): rational reconstruction of several cofactor polynomials from three versus four primes disagreed and was flagged in its own output (the four-prime values are confirmed here where compared); its first pass over mixed momenta did not find a perfect 64th power and was repeated with a corrected procedure.",
        };
        t["inputFiles"] = new[]
        {
            "STUDY.md (study folder): the quote table between the two markers",
            "exploration_float_coefficients_kappa100.json (study folder): three float coefficients of the exploration, used only for the labelled float table",
            "docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt (repo, outside the study folder): the text mirror of the draft, read only to check each quoted fragment at its line",
        };
        t["method"] = new Dictionary<string, object>
        {
            ["operator"] = "E_j = cnorm gamma_j gamma^a gamma^b X_a zeta_b (j, a, b distinct) + X_j nu, E_nu = Y^a zeta_a; symbol: X_a = P_a, Y^a = P^a; zeroth order: X_a = T_a, Y^a = -eps_C T^a; gamma^a = cs eta_a gamma_a; eta = (+,-,-,-,-,-,-,+,+,+,+,+,+,-) on (e0..e3, S01, S02, S03, S12, S13, S23, D0, D1, D2, I); 1920 = 14*128 + 128 components",
            ["representation"] = "real signed-permutation gamma matrices on seven two-dimensional slots, each slot carrying one generator of square +1 and one of square -1; the axes of the support of the momentum are placed in the first slots, so that the pi-rotations in the planes of the remaining slots are diagonal and the operator is block diagonal after a permutation of the index set (blocks = connected components of the zero pattern). All such assignments are equivalent representations of the same simple algebra, so determinants do not depend on the assignment.",
            ["determinants"] = "exact integer determinants: residues modulo primes just below 2^31, Chinese remaindering with as many primes as the Hadamard bound of the block requires",
            ["polynomialIdentities"] = "on a family x e_p + y e_q every block determinant is a polynomial of total degree at most 30 in (x, y); it is recovered from its exact values at the 496 integer nodes i + j <= 30 (Newton form) and compared as a polynomial",
            ["allMomenta"] = "exact infinitesimal covariance of the operator on the 1920-dimensional space (so(7,7) for the symbol, so(1,4) + so(6,3) for the zeroth-order operators) and the first fundamental theorem of invariant theory",
            ["threads"] = 4,
        };
    }
}
