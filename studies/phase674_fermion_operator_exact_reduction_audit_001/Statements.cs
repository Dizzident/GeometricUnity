// Phase674 - recorded wording: verdict, labels, failures, what was upgraded and what was not ported.
namespace P674;

public static class Statements
{
    public static void Fill(Dictionary<string, object> t)
    {
        t["verdict"] =
            "On all three backgrounds (chirally projected member with its exact solution, commutator-type member with T = 0, anticommutator-type member through the plain-link stand-in) "
            + "the exact reduction of the fermionic operator ('eq. 9.18 read literally') to modes with base momentum has NO exact mass-shell-type structure: the coefficient of the radial derivative is invertible "
            + "(g^-1(nu,nu) = 1/8), so there is no finite singular point for any kappa; the base momentum drops out (only xi = p.p remains, and it can be scaled away up to its sign); the problem is a continuum on both sides. "
            + "Neither the frozen shell ratio 33 : 35 of phase673 nor the chiral member's numbers 3789 and 4005 survive in any exponent, any singular point or any exact factor found here. "
            + "The frozen shells are the top-weight (principal) part of the exact characteristic polynomial: for the chiral member the combination 8226 = 3 * 4005 - 3789 appears only in the leading coefficients C(r_j, k) 131616^k, "
            + "and the frozen horizontal shell value reappears only as clusters of turning values of the diagonal blocks j = 1/2, 3/2, 5/2 (4, 8, 4 of them) at small kappa (kappa = 1/4, 1, 4), never exactly, and is gone at kappa = 16 and 100; "
            + "for the plain-link stand-in of the anticommutator-type member (kappa = 100 and 603/8) the frozen shells have no counterpart at all. "
            + "No health verdict is possible: every flux form is exactly neutral, the diagonal block is not a sector, and the chiral pencil has Jordan blocks (logarithmic solutions) and admits no invariant form of Hermitian type. "
            + "Out of reach here: every true sector (all are infinite-dimensional), the connection problem between xi = 0 and infinity, discrete levels. "
            + "All of this is a statement about OUR reduction on one fixed background; it is not a statement about nature, and nothing is promoted.";
        t["supersedes"] =
            "This SUPERSEDES any reading of the shell ratio 33 : 35 of phase673 as more than a number of the frozen-coefficient approximation: with the connection kept, that ratio is not a property of the operator. "
            + "Phase673's results as statements about the frozen symbol stand (its determinants are reproduced here exactly in another frame); phase673's own limit 2 (the frozen approximation is not controlled where the plain link applies) is confirmed and sharpened.";
        t["labels"] = new Dictionary<string, string>
        {
            ["proved"] = "exact identity plus a stated argument (A9 for all momenta, C2, C3, C4, the degree bound of E1, non-semisimplicity in E3 through a non-zero residue)",
            ["exact"] = "exact integer or rational computation (A1-A8, A10 on three lines, A11, B1, B2, C1, C5, C6, D1-D4, E1, E2, E4, E5, F1)",
            ["modular"] = "X1 only (one prime, labelled)",
            ["floatOnly"] = "nothing computed here; the exploration's floating-point numbers are quoted in the table floatSideNoteFromExploration and enter no check",
            ["recalled"] = "the representation-theoretic statement of B3 (no finite-dimensional genuine representation), the completeness of the ten-dimensional family of forms (C6a), the first fundamental theorem used in A6/A9",
            ["inferred"] = "that the operator on values is the canonical diagonal block of every infinite-dimensional sector (hand argument of the exploration, not machine-checked); the reading of side T through the same polynomials rests on X1 (modular)",
        };
        t["method"] = new[]
        {
            "one rational orthonormal frame (the exploration's, a convention); integer gamma matrices as signed permutations; operators on the 1920 values as sparse integer matrices over a denominator",
            "side S: weight spaces of the boost, highest-weight spaces as exact rational kernels (modular elimination, rational reconstruction, exact verification), exact closure of every operator",
            "block polynomials det(s A + K) as exact integers: residues of a Hessenberg characteristic polynomial modulo primes below 2^31, Chinese remaindering under the row-sum bound",
            "greatest divisors: degree from a modular image (upper bound), explicit divisor verified by exact division (lower bound); Sturm chains over the integers; irreducibility by degree patterns modulo primes",
            "exact ranks by fraction-free elimination; exact inertia by rational congruence; exact rank of the frozen plain-link operator through the connected components of its zero pattern",
        };
        t["upgrades"] = new[]
        {
            "det(s A_nu + y B) = 144^64 (P.P)^960: modular at one point -> exact polynomial identity on side S plus exact covariance under all 91 generators (all momenta)",
            "chiral closed form of phase673: modular at one point -> exact polynomial identity in s on three lines (y, t), all four sign choices at one line",
            "plain-link shell coranks 192 and 512 on side T: modulo one prime -> exact",
            "invariant forms: sampled equations and 5 generators -> all equations and all 91 generators; uniqueness of the shift argued and checked",
            "Jordan structure on the cone: ranks modulo two primes containing a square root of 2 -> exact ((N^2 - 8)^2 = 0 and exact rank of N^2 - 8)",
            "degree bound of the chiral polynomials in t^2: interpolation with two spare points -> proved bound from the exact rank of M_T on the smaller chirality half, then interpolation",
            "semisimplicity of the control exponent matrix: not tested by the exploration -> exact",
            "kappa-independent exponents: degree of a symbolic gcd at t = 0, 1, 2 -> an explicit exact common factor of every computed X_j(.; t), hence for every kappa",
            "turning values of the chiral member near the frozen shell value: floating-point positions -> exact Sturm counts inside windows around 3789/(4 kappa^2), for ALL blocks (the exploration had exact counts for j = 1/2 only and gave the others up for cost)",
            "plain link: exact absence of real turning values on all five blocks (the exploration: exact for j = 1/2, floating point otherwise)",
            "irreducibility of the non-rational factors of the control polynomials: computer-algebra factorisation -> explicit degree-pattern certificates",
        };
        t["stillModularOrFloat"] = new[]
        {
            "MODULAR (one prime): the full 1920-dimensional determinants of X1 (side S decomposition check; side T against the side-S block polynomials)",
            "FLOAT (not recomputed, quoted from the exploration): positions of the turning values inside their windows, signs of the flux form on oscillatory exponents, everything about the true root of the anticommutator-type member",
        };
        t["notPorted"] = new[]
        {
            "the true (floating-point) root of the anticommutator-type member and the comparison 'frozen pencil singular, exact pencil not': it needs a large table of phase671-type data that is not part of this folder and is floating point; quoted as a labelled side note only",
            "floating-point signs of the flux form on oscillatory exponents (the exploration's 8/8, 16/16, 8/8)",
            "floating-point formal exponents at infinity (moot: the cone pencil has Jordan blocks, C5)",
                        "the plain link at other kappa; the Clifford sign -1 (the exploration did not run it either); the exploration's float census of exponents on all 1920 values",
        };
        t["outOfReach"] = new[] { "every true sector (all are infinite-dimensional)", "the connection problem between the regular singular point xi = 0 and the irregular point at infinity", "discrete levels (criterion C3)", "any statement about the spectrum of a closed sector" };
        t["failuresOfTheExploration"] = new[]
        {
            "first launch of its validation script killed by process id after about 9 minutes (integer matrix products without an optimised library: 2548 products of 1920 x 1920 matrices); the block script launched with it was killed too; no result lost",
            "first launch of its forms script reached 12.3 GiB resident (280 dense integer products kept alive plus verification arrays), above the 12 GB limit then in force (the limit was raised later); flagged by the coordinator and killed by process id before it wrote its result; redone leg by leg",
            "second launch of the forms script exited at once (no timing utility on the machine); replaced by a small wrapper that prints the peak memory",
            "first batch of the polynomial script: exact real-root counting of the turning polynomial on the 160-dimensional block ran more than 7 minutes per job; four jobs and the batch driver stopped by process id; REDEFINED: exact root census of the turning polynomial only for j = 1/2, floating point for j >= 3/2",
            "first launch of the floating-point script for the anticommutator-type member crashed after its first census line (minimum of an empty list: there is no real turning value); guard added, rerun",
            "exact factorisation of the chiral polynomials did not finish in 7 minutes and was stopped by process id (replaced by a floating-point table); a floating-point check script was stopped by process id after part of its output",
            "two polling waiters were used against its brief (as stated in its report; relayed to the port in the porting brief)",
        };
        t["leastSureItemsOfTheExploration"] = new[]
        {
            "the operator on values as the canonical diagonal block of an infinite-dimensional sector rests on a hand argument",
            "the floating-point signs of the flux form on oscillatory exponents",
            "the identification of the floating-point root with the certified chain of phase671",
            "the adjoint convention in the nu-row for the true root",
        };
        t["failedExpectationsOfTheExploration"] = new[]
        {
            "its P3 'the unitary shift is not predicted': it is (4, -2), as in phase667",
            "its P5 guess of a clean power exponent at infinity is moot: the principal pencil on the cone has Jordan blocks",
            "not expected by it: largely rational control exponents; kappa-independent exponents of the chiral member; the chiral exponent matrix is not semisimple",
        };
        t["failuresOfThePort"] = PortFailures;
        t["disagreementsWithTheExploration"] = Disagreements;
        t["inputFiles"] = new[] { "exploration_float_side_notes.json (floating-point numbers of the exploration, quoted as a labelled side note; enters no check)" };
    }
    public static readonly string[] PortFailures =
    {
        "first build failed on one compile error (a duplicated local name)",
        "first complete launch hung in the control part: the integer square root used for rational reconstruction started from a floating-point seed and corrected by unit steps, which does not terminate in practice for a modulus of several hundred bits; the process ran single-threaded for about four minutes (170 MB), was stopped by process id (the harness had moved the foreground command to the background after three minutes), and the routine was replaced by a Newton iteration; no result was lost or changed",
        "one attempt to wait for that run with a sleep command was refused by the harness; no polling waiter ran",
        "ADDED AFTER THE FIRST COMPLETE RUN (which passed 35 of 35 in 23 s and so left time): the turning-value counts of the blocks j >= 3/2 for the chiral member (E5), the real-root counts on all blocks for the plain link (in F1), the two degenerate forms in D4, the control for the sign of C_K in C6c, and the general small-degree factor search. Their expected values were taken from the exploration's printed (floating-point or exact) outputs, not fixed in predictions_before_run.txt",
        "the window [0.8, 1.2] x 3789/(4 kappa^2) of E5 was chosen from the exploration's floating-point positions (at kappa = 4 the j = 3/2 cluster leaves [0.9, 1.1], the window fixed beforehand for j = 1/2)",
        "criterion error in the extension of D4: for the two degenerate forms the induced form vanishes identically on U_(7/2) and U_(9/2); the first version of the criterion counted the zero matrix as a failure (36 checks, 34 passed); corrected after seeing the result (the exploration's output shows the same zeros)",
        "failed expectation: the control for the sign of C_K was written expecting that no unitary shift exists with the opposite sign; a shift exists for either sign in all eight cases, so the symmetry of the pencil does not test that sign; the wording was corrected and the item is recorded, not asserted",
        "the first version of the factor search combined images from exactly three primes and missed the degree-7 factor of the j = 3/2 control turning polynomial (coefficients larger than the modulus); extended to three to six primes",
        "port expectation E10 (run time, memory) and E6 (semisimplicity of the control, given 60%) held; no numerical expectation of the port failed",
    };
    public static readonly string[] Disagreements =
    {
        "none in any number: every multiplicity, rank, degree, leading coefficient, root count, inertia and corank printed by the exploration is reproduced",
        "status changes only: several of its modular, sampled or floating-point statements are exact here (table 'upgrades'); its statement that the control exponents are semisimple had no test behind it and is now exact",
        "new here, not in the exploration: exact turning-value counts for the blocks j >= 3/2 (chiral member) and for all blocks (plain link); the kappa-independent factor as an explicit divisor for every kappa; the observation that the symmetry of the pencil does not test the sign of C_K",
    };
}
