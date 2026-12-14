// Phase676 - recorded statements (text only; no computation).
namespace P676;

public static class Statements
{
    public static void Fill(Dictionary<string, object> t)
    {
        t["labels"] = new Dictionary<string, string>
        {
            ["proved"] = "exact identity or exact computation plus a stated argument written out in STUDY.md",
            ["exact / machine-checked"] = "computed here in exact arithmetic (rationals, rational functions, formal identities, rational enclosures)",
            ["literature"] = "a published result; the source and how it was read are stated; not re-proved",
            ["recalled"] = "standard material stated from memory, no source opened",
            ["inferred / argued"] = "a conclusion that is not proved",
            ["unresolved"] = "not decided",
        };
        t["whatADiscreteLevelWouldBe"] =
            "[proved by hand; elementary] Every element A of GL(n) is an isometry of Y and carries functions with base momentum k to functions with base momentum k A^-1; GL(n) is transitive on non-zero covectors, so the fixed-k operators for any two non-zero k are unitarily equivalent. In the sector kappa = 0 this is explicit: diag(1,..,1,c) sends k = e_n^* to a multiple of itself and acts on the chain variables by a translation of t_n by 2 log c; the term (k^2/h) e^(t_n) is the only place where k enters, and a boundary condition 'phase theta in the variable z = 2 sqrt(k^2/(|h| |a|)) e^(t_n/2)' is carried to the same condition, so theta is a number without scale. Consequently a discrete level obtained with ANY added boundary condition that respects the group is the same for every k: it is an eigenvalue E of the operator box on the total space (fourteen-dimensional for n = 4), or a quantised value of a constant added to the equation, in units of the inverse fibre scale 1/L. It is NOT a value of the squared base momentum k^2, and it cannot depend on k^2. To read such a level as anything on the base one would need an additional rule that the draft does not contain: for instance a rule that restricts fields to a section and identifies a fibre eigenvalue with a constant in an equation on the base, together with a rule fixing the second exponent (P5) and the boundary phase. None of the three is in the draft; none is supplied here.";
        t["fieldTypesOtherThanScalars"] =
            "[recorded as stated by the exploration; nothing computed here] finite-dimensional unitary representations of O(1,3) are characters trivial on the identity component, so they give the scalar problem again. For vector- or spinor-valued fields the induced representation is not unitary: a square-integrability condition needs a positive structure, i.e. a reduction of O(1,3) to O(3) at every point (a field of unit vectors of the definite sign: three functions on Y); there is no invariant choice, the norms of two choices are not comparable (the boost factor is unbounded), and the operator is symmetric for the invariant indefinite form, not for the chosen norm. Status: the question 'which solutions are normalisable' is UNDEFINED for these field types before such a structure is added. No literature statement governing this case was found by the exploration.";
        t["latticeAlternativeRemarks"] =
            "[remarks, not results] GL(4,Z) acts ergodically on the Lorentzian fibre (Moore's ergodicity result; recalled by the exploration, not checked): there is no quotient space, so 'the fibre modulo the integral group' is not available. Proper discontinuous quotients need much smaller groups (literature: Kobayashi 2022, arXiv 2204.08854, as read by the exploration); whether compact ones exist for SL(4,R)/SO(1,3) was left unresolved. For a positive-definite fibre the quotient by GL(4,Z) has finite volume and discrete eigenvalues of cusp-form type exist together with a continuum; no closed-form values are known (recalled). Such values would again be numbers of the total space in units of 1/L. The structure is absent from the draft.";
        t["disagreementsWithTheExploration"] = new[]
        {
            "E2: the exploration wrote 'box_(Y,lam) = Casimir restricted - c Z^2'. As differential operators the exact relation is box_lam = box_(1/5) - c (Z^2 - 2 Z), Z = sum d_i d/dd_i; in the half-density picture -c (Z_t^2 - 1). The coefficient c = (1 - 5 lam)/(1 - 4 lam) agrees. A first-order term and a constant were dropped in the exploration's wording; no number of the exploration depends on it (its constants c0 are reproduced).",
            "P4: not a disagreement with the exploration but with the form suggested when this study was commissioned: the levels with an added boundary condition are NOT a geometric sequence; the Bessel orders form an arithmetic progression of step 2.",
            "D1: an addition, not a disagreement: a third regime 1/4 < lam < 1/3 exists (limit-circle side xi > 0, normalisable reduced solutions for E < -a).",
            "D6: an addition: the threshold E > -1/2 at lam = 1/2 belongs to the two-variable sector; in the four-variable kappa = 0 sector every real E is reached at lam = 1/2.",
            "Numbers and signs: none. Gram matrix, determinant, c0 (1 and 5/2), rho = (-2,-1,0,1), signature (6,4), the chamber signs, the reduced measure, nu^2 = 8E + 4 - 12 tau'^2, the integral 1/(2 nu), the embedding at lam = 1/5 and the phase675 symbol are all reproduced.",
        };
        t["failuresOfTheExploration"] = new[]
        {
            "(1) its first derivation dropped the factor |det g|^(1/2) of the base measure; caught by disagreement with phase675's shift (2,1) and fixed before any script ran.",
            "(2) a virial argument ([T, v.d] positive in each chamber, formally excluding square-integrable eigenfunctions) FAILS: boundary terms at the chamber walls and at the limit-circle end do not vanish; its own half-plane example violates the formal identity. Recorded as a failed proof route.",
            "(3) two web fetches returned raw files; the texts were read after conversion.",
            "(4) the 1987 paper it needed was a scan and was not read by the exploration; its key input was a search summary (the statement was read in this study, see P7).",
            "(5) 'settle the scalar case completely' was NOT achieved at lam = 1/2 on the full fibre.",
            "(6) the question was REDEFINED from 'discrete or continuous' to 'is the operator essentially self-adjoint at all'.",
            "(7) its float quadrature of the Bessel integral agreed only to four digits; the exact value came from computer algebra.",
        };
        t["failuresOfThisStudy"] = new[]
        {
            "(1) before the first build two errors were found by reading and removed: a name used twice (a matrix and a function), and a wrong key into the table of exact integrals (orders (d+1)/2 instead of (2d+1)/2), which would have compared the wrong entries.",
            "(2) the first run command named a timing utility that does not exist on this machine; nothing ran.",
            "(3) the first complete run passed 27 of 27 in half a second. Because a first-run full pass is weak evidence, four negative controls were added AFTER it (environment variable P676_MUTATE = 1..4: wrong rho, wrong coefficient of the kappa term, the logarithmic-determinant term dropped, the exact tail dropped); each made the expected checks fail (B2; B2; B2 and E2; D5 and P3). Runs with the variable set write no output.",
            "(4) after the first run, with its output in view, wording was changed in E1, P7, T1 and the verdict; the statement of the 1987 proposition was read only then, and the status of Statement A was changed from 'resting on an unread result' (the expectation E10 written before the run) to 'modulo a published proposition whose statement was read'. No check's logic was changed after the first run.",
            "(5) a web fetch of the 1987 paper returned a scanned file without text; pages 175-177 were read as page images. One float side check failed to start under an isolation flag (module not found) and was rerun without the flag.",
            "(6) REDEFINITIONS: 'the analogue of the author's value' for n = 2 has no clean answer and was replaced by a classification into three regimes; 'deficiency indices in each sector' is answered for the exactly separable sectors (degenerate characters) only; the commissioned expectation of a geometric sequence of levels was not met (the sequence is quadratic in the level number).",
            "(7) the outputs of the earlier complete runs (27 of 27 each) were overwritten by the final run; no failing complete run occurred.",
        };
        t["notAttempted"] = new[]
        {
            "the chain operator for generic characters (all kappa_i non-zero): no end classification is proved there, for any n >= 2",
            "essential self-adjointness or not of box on L^2(Y) at lam = 1/2: inferred only",
            "checking the proof of the 1987 proposition (only its statement and the two lemmas before it were read); reading the two classical papers named in P7",
            "the gluing of chambers across walls for kappa != 0 (which boundary condition smoothness on the fibre selects at a wall)",
            "any field type other than scalars; any lattice quotient",
        };
        t["inputFiles"] = new[] { "none: the program reads no data file. It only looks for its own project file to locate the output folder. Source linked read-only from phases 665, 666, 674, 675 is listed in the project file." };
        t["method"] = "Exact rationals; rational functions of the fibre parameter with own polynomial arithmetic; the Laplace-Beltrami operator at rational points from exact first derivatives of the metric (no computer algebra); formal algebra of sin, cos, sinh, cosh with Laurent coefficients; formal reduction of Gamma quotients; rational interval enclosures. At most four worker threads.";
        t["verdict"] =
            "(a) Square-integrability along the fibre with the invariant measure ALONE does not define a self-adjoint problem. Status: two-dimensional model (n = 2): PROVED in the sector kappa = 0, for each value of the unitary second exponent, for every fibre parameter with a != 0 (deficiency indices (1,1) on the side xi h a < 0, (0,0) on the other); toy n = 1: PROVED for the operator on L^2 of the whole space; n = 4 at lam = 1/5 and at lam = 1/2: PROVED in the exactly separable sectors (kappa = 0; (kappa_1, k); (kappa_2, k)), far end xi -> -infinity limit-circle, deficiency indices (1,1) per value of the unitary exponents; for the operator on L^2(Y) itself: at lam = 1/5 (and for n = 2 at lam = 1/3) the exploration's argument, re-derived by hand, gives non-essential-self-adjointness modulo one published proposition whose statement was read here (its proof was not checked); at lam = 1/2 INFERRED. "
          + "(b) What square-integrability admits, in the reduced sectors: on the side with the limit-circle end a CONTINUUM (every real E > -1/2 at lam = 1/2 in the two-variable sector, every real E in the four-variable kappa = 0 sector and for lam < 1/4), each with infinitely many solutions; on the other side NOTHING (no square-integrable solution at all). Not a discrete set in either case. "
          + "(c) With an added boundary condition at the far end (one phase theta per value of the unitary exponents, a U(1) family there, an infinite-dimensional family overall): at FIXED second exponent discrete levels appear, E_m = (a/4)(nu_0 + 2m)^2 - C_tau, m = 0, 1, 2, ...; FREE: nu_0 in (0, 2], hence the position of every level and every ratio of levels; FIXED: the step 2 of the Bessel order, i.e. the second difference 2a of the levels in units of 1/L (1 at lam = 1/2, 4 at lam = 1/5), which is 8 divided by the invariant lambda_infinity^2 of phases 674-675 and is therefore not a new number. Integrated over the second exponent the levels smear into a continuum again; a phase depending on the second exponent can make any real E an eigenvalue. "
          + "(d) Field types other than scalars: the normalisability question is UNDEFINED without an added positive structure; recorded, nothing computed. "
          + "(e) The lattice alternative: remarks only (ergodic action on the Lorentzian fibre, recalled; no closed-form numbers); not results. "
          + "(f) Overall: as a source of rigid numbers, the route 'boundary or normalisability condition on the fibre' is CLOSED for the scalar operator WITHOUT ADDED STRUCTURE, in the precise sense that the natural condition is either empty (one side) or leaves a continuum (other side) in every sector where the question could be decided exactly, and that any discrete level requires a boundary phase and a rule for the second exponent which the draft does not give, and would in any case be an eigenvalue of the operator on the total space, not a value of the squared base momentum. It is NOT shown that no added structure could produce rigid numbers; the only rigid quantity found under an added boundary condition (the second difference 2a) restates a known invariant. The generic-character sectors and the full operator at lam = 1/2 remain unproved.";
    }
}
