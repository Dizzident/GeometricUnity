// Phase675 - recorded statements: verdict, analysis of the section observer, labels, history of failures.
namespace P675;

public static class Statements
{
    public static void Fill(Dictionary<string, object> t)
    {
        t["verdict"] =
            "Turning values are NOT invariant numbers of the construction. What phase674 computed and called a turning value (D0: a zero eigenvalue of the frozen matrix in the shifted homogeneous frame at second exponent zero) is (1) unchanged by a reparametrisation of the ray, but (2) a CURVE in the second exponent: on all five fermion blocks and the plain spinor 1/32 becomes 1/32 - sig~^2 +- i sqrt(2) sig~/4 (no real value for real sig~ != 0; (tau +- 1/(4 sqrt 2))^2, sweeping [0, infinity), for sig~ = i tau), for the scalar -1/2 becomes tau^2 - 1/2; (3) moved by scalar changes of frame (a power om^c gives (2c +- 1)^2/32; a pure phase turns tau^2 - 1/2 into (3/2) tau^2 - 1/2); (4) REMOVED altogether, together with every change of root type (D2), by the change of frame Psi = om^(M0) Phi, which preserves the flux form exactly (checked here on all 1920 values, both rays, all four forms, and on every block) and leaves om Phi' = y N(om) Phi with N(om) similar to N (on blocks where N and M0 do not commute the transformed coefficient carries powers of om, so this is a change of frame of moderate growth, not one that keeps the first-kind shape at the cone; on the commuting blocks the transformed system has constant coefficients); (5) not a place where anything happens to a solution: 1/32 and 9/32 sit in exact factors ((s~ -+ m)^2 - 8 xi), m = 1/2, 3/2 (real exponents crossing zero), exact censuses on both sides of all thirteen D0 values of the five blocks are equal, the commuting blocks have only elementary solutions, and the regular scalar solution is positive, increasing and convex through xi = -1/2 with its first zero in (-3.30, -3.29). A D0 value is the stationary point of the amplitude om^(-m) e^(sqrt(8) om) in one frame: xi = m^2/8 = (cone exponent)^2 / lambda_infinity^2. The invariants behind it are the cone exponents and lambda_infinity^2 = 8, both already recorded in phase674. The ratios 9 and 1/16 are ratios of squared cone exponents. There is no provable threshold for a section observer. The only invariant locus is the cone xi = 0. What is missing for anything more: a boundary or normalisability principle on the fibre, a rule selecting the second exponent, and closed sectors. The idea 'ratios of turning values as parameter-free numbers of the literal construction' is an artefact of one frame, not a candidate for a rigid dimensionless output. The edge 5/(4L) of phase666 is a different and well-defined object (a spectral parameter of the sector of functions of det g alone, -1/(4 (4 lam - 1)) in general), not a value of the squared base momentum. Nothing here is compared with any measurement.";
        t["sectionObserver"] =
            "[analysis; status of each sentence in brackets] The idea tested: an observer on a section would see a turning value as a threshold in the squared base momentum xi. (a) [exact, F1] the fibre form on the span of the two exponent covectors is indefinite, so the frozen relation between xi and the two fibre exponents is not bounded on the unitary axes. (b) [exact, C4] for the scalar the order of the Bessel-type equation is imaginary for tau^2 > 1/3 and the frame zero (3/2) tau^2 - 1/2 is then positive; as tau runs over the reals it takes every value above -1/2, and tau^2 - 1/2 in the homogeneous frame likewise: every xi > -1/2 is a turning value for some unitary tau. (c) [proved, C5] there is no gap: the regular solution F_reg is entire in xi, positive for xi > 0 and on (-3.29, 0], with isolated zeros only; regular solutions exist for every xi of both signs, and the solution decaying on the evanescent side is singular on the cone. (d) [recalled, standard] the invariants of a linear system under changes of frame of moderate growth are its singular points, the exponents there, the formal data at the irregular point and connection data; an interior regular point is never one. (e) [by scaling] L is a unit: xi enters only as xi L / h, and a translation along the fibre (rescaling of g) absorbs it; a threshold in xi would need a selected point of the fibre. (f) [inferred] a threshold (D3: solutions satisfying a STATED admissibility condition exist on one side only, or a stated self-adjoint operator has spectrum starting there) needs exactly what is missing: an admissibility or normalisability principle on the fibre, a rule fixing the second exponent, and closed sectors. Without them: no provable threshold.";
        t["whatAFrameZeroIs"] = "xi0 = m^2 / lambda_infinity^2 with m a cone exponent of the shifted homogeneous frame at second exponent zero: 1/32 = (1/2)^2/8, 9/32 = (3/2)^2/8, scalar 1/2 = 2^2/8 (on the other side of the cone). Where the block is not of commuting type the same reading holds for the exact factors B_m only; the remaining algebraic D0 values (degrees 7 and 10) are zeros of the frozen determinant with no such closed form and, by B5b, with no change of root type either.";
        t["labels"] = new[]
        {
            "[proved] exact identity plus a stated argument", "[exact] computed in exact arithmetic", "[bracketed] certified by exact counts at rational ends, position not exact",
            "[recalled] standard fact, not rederived", "[inferred] argument without a computation behind it",
        };
        t["disagreementsWithTheExploration"] = new[]
        {
            "Numbers: none. Every multiplicity, degree, factor, root count and decimal position of the exploration x676 that was recomputed is reproduced.",
            "Wording that needed a correction: 'N^2 = 8' is a matrix identity on j = 7/2, 9/2 and the plain spinor only; on j = 1/2, 3/2, 5/2 N^2 - 8 is nilpotent and not zero (the exploration's outcomes file says 'with Jordan blocks on some j'; its script skipped the three large blocks).",
            "Scope that needed a caveat: the change of frame om^(M0) preserves the flux form (confirmed exactly), but on blocks with [N, M0] != 0 the transformed coefficient carries powers of om, negative ones included, so the system is not of the first kind at the cone in appearance. The exploration called the transformation 'regular-singular at the cone, trivial type at infinity'; that is true of the transformation (moderate growth), not of the shape of the transformed system. The conclusion stands as: frame zeros and changes of root type are not invariant under flux-preserving changes of frame of moderate growth.",
            "Extension: the scan for changes of root type finds 6 brackets on j = 1/2 (the exploration followed four: it stopped at the first change in two cells) and 6 on j = 5/2 (it followed three); 9 on j = 3/2 and none on j = 7/2, 9/2 are new.",
            "Decimal positions: the exploration's nine-digit values of the seven algebraic frame zeros are lower ends of intervals of width 1e-8 and differ from the values here in the ninth digit (for example 0.289785396 against 0.289785399066..); they agree to 1e-8.",
        };
        t["upgrades"] = new[]
        {
            "flux-form preservation of om^(M0): from 'inferred from phase674 C6' to exact on the 1920 values (four forms, both rays) and on all five blocks",
            "evenness of the block polynomials in y: from one test point to a proof (transposition symmetry from the induced forms plus evenness in s~ at the nodes)",
            "dependence on the second exponent: from sampled tau on j = 7/2, 1/2 and the plain spinor to exact divisibility as polynomials in (sig~, xi) on all five blocks and the spinor, with the full multiplicity",
            "regular scalar solution: from signs at listed points to positivity, monotonicity and convexity on intervals (Sturm counts with tail bounds), and uniqueness of the zero in [-33/10, 0]",
            "plain spinor: the full bivariate polynomial B_(1/2)^24 B_(3/2)^8 from the commuting structure (proof) instead of interpolation",
            "D0 lists: irreducibility certificates and isolating intervals of width below 1e-13 for the seven algebraic values",
            "changes of root type: brackets of width below 1e-8 on all five blocks (the exploration: about 3e-6, two blocks, first change per cell)",
            "an exact instance of the change of frame on a non-commuting block (j = 7/2, om = 4)",
        };
        t["stillBracketed"] = new[] { "the positions of the changes of root type (D2): 21 brackets of width below 1e-8 with exact censuses at the ends, xi in [1/1000, 2]; not located as algebraic numbers (a certified isolation of the roots of a discriminant of degree several hundred is not cheap); compensating changes inside one grid cell and changes outside the window would be missed", "'no change of root type across a D0 value' is exact at the two rational points of each pair, 1e-7 on either side" };
        t["notPorted"] = new[]
        {
            "the realified determinants at imaginary second exponent on sampled tau (replaced by exact divisibility in (sig~, xi))",
            "the grid profiles of all blocks at 21 values of xi including xi < 0 and xi = 0 (the scan here covers [1/1000, 2] on its own grid)",
            "the trivariate polynomial of j = 9/2 in closed form with the first exponent kept (here: the D0 polynomial in (sig~, xi) and, separately, the polynomial in (s~, xi))",
            "the float displays of the exploration; nothing floating point exists in this program",
            "the chiral member's value 3789/(4 kappa^2): judged by the general argument only, as in the exploration",
        };
        t["notAttempted"] = new[] { "the commutator-type member with 2136 exponents, item H7 of the exploration (neither the exploration nor this port)", "the plain-spinor control as a function of the fibre parameter (lam = 1/2 only)", "any closed sector, any connection problem between the cone and infinity" };
        t["failuresOfTheExploration"] = new[]
        {
            "a1: the first run printed the edge of the sector of functions of det g from s~ = 0 instead of s = 0 (it gave 2 and 1/2); corrected and rerun",
            "an earlier session was interrupted before anything was written; restarted from the predictions file",
            "the j = 3/2 run was block-buffered; a duplicate unbuffered run was started to see progress and stopped by process id after about three minutes",
            "the commutator-type member with 2136 exponents (its item H7) and the spinor control as a function of the fibre parameter were not attempted",
            "the flux-preservation of om^(M0) rested on phase674 C6 as recorded and was not re-verified on the 1920-dimensional forms",
            "a5 prints a positive sign for the first derivative at every listed point; only the statements at xi = -1/2 and -15/32 were used",
        };
        t["failuresOfThePort"] = PortFailures;
        t["inputFiles"] = new[] { "none: the program reads no data file; phase674's reduction code and the helpers of phases 665 and 666 are compiled in (linked source files)" };
        t["method"] = "fermion blocks from phase674's linked reduction; block polynomials by exact determinant polynomials at integer nodes and integer interpolation; exact division by the factors B_m; factor lists with irreducibility certificates; Sturm counts; scalar control by polynomial arithmetic in the ten fibre coordinates with the fibre parameter symbolic through mu = lam/(4 lam - 1); at most four threads, never nested";
    }

    public static readonly string[] PortFailures =
    {
        "the first build failed on one compile error (an ordering operator that the rational type does not define)",
        "one edit script stopped on a wrong occurrence count before writing anything; it was corrected and rerun",
        "one attempt to wait with a sleep command was refused by the harness; no waiter ran",
        "before the first run: a tautological comparison for the curve (3/2) tau^2 - 1/2 was replaced by one derived from the computed symbol; a wrong halving of the multiplicity of q_m at second exponent zero was removed (q_m is already a square there); one grid point of the scan was changed from 4/125 to 63/2000 so that no bisection point can fall on 1/32",
        "the first complete run passed 26 of 26 in 29.5 s; AFTER it, and with its output in view, the following were ADDED or sharpened: the dependence on the second exponent for j = 3/2 and 5/2 and the criterion 'multiplicity of q_m equal to half the multiplicity at second exponent zero' (the first run asserted only 'at least 1' on j = 7/2 and 1/2 and found 2); the scan for changes of root type on all five blocks at width 1e-8 with the moving of non-generic points (first run: j = 1/2 only, width 1e-6); the ratio check D3; the identity order^2 = -8 xi0 in C4; the identification of the scalar's quadratic form with the fibre form in F1; isolating intervals of width 1e-13",
        "the numbers of brackets asserted in D2 (6, 9, 6, 0, 0) are the counts found by the second run, not expectations fixed in advance; the port's own file of expectations said only 'more than four' on j = 1/2",
        "the outputs of all earlier complete runs (26 of 26 once, then 27 of 27; all passing) were overwritten by the final run, which differs from the last of them only in recorded wording; no failing run occurred",
        "the first text of the tail bound printed forty zeros instead of a statement; replaced by an exact comparison with 1e-50",
    };
}
