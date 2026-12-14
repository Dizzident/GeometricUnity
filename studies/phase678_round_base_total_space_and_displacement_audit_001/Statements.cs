// Phase678 - recorded statements (text only; no computation).
namespace P678;

public static class Statements
{
    public static void Fill(Dictionary<string, object> t)
    {
        t["labels"] = new Dictionary<string, string>
        {
            ["proved"] = "an exact identity in the parameter ring (or a polynomial identity) together with a short argument written out in STUDY.md",
            ["exact"] = "computed here in exact arithmetic (rationals; identities in s, K, L, lam, or in d_1..d_4, K, L, lam)",
            ["sampled"] = "exact at finitely many rational points only",
            ["hand estimate"] = "a formula obtained by hand under a stated approximation; not machine-checked",
            ["inferred"] = "a conclusion that is not proved",
            ["not done"] = "not attempted",
        };
        t["verdict"] =
            "For the tautological metric on the total space of metrics over a round four-sphere, with the horizontal distribution of the section's Levi-Civita connection used on the whole fibre (phase652's reading; the draft is silent off the section), and for the chirally projected members of the displacement equation: " +
            "(a) The lecture's statement that on a sphere the equations force a non-zero displacement is TRUE for this geometry, but the sphere is not what forces it: the displacement T_j = (n_E/kappa)(1 + s Omega^) G_block(j) Gamma_j is already non-zero over a FLAT base, where it is forced by the curvature of the fibre (Einstein eigenvalues a/L, a/L, b/L; 5a - 3b = 15, so never all zero). " +
            "(b) The displacement does NOT vanish as the sphere is inflated: the eigenvalues are (a - 3u)/L, (a - 6u)/L, (b - 6u)/L with u = L/rho^2, and tend to the flat-base values; only the correction of order 1/rho^2 vanishes. For the lecture's picture (a small displacement on a large sphere) the fibre scale L would have to go to infinity as well. Moreover the radius of the section is not a parameter of the total space at all: only rho^2 = s r^2, the squared radius measured by the fibre point, appears. (At the one fibre parameter lam = 4/15 the five legs 4 + trace do tend to zero and the nine traceless legs do not.) " +
            "(c) No section scale is singled out by all components: the three eigenvalues vanish at three different values of rho^2 (3L/a, 6L/a, 6L/b) and never together (G_H - G_tr = 3/rho^2); only at lam = 1/5 do two of them vanish together. " +
            "(d) The base curvature restores no relation between base harmonic labels and anything of mass type: on the slice the label enters only as ell(ell+3)/rho^2 = ell(ell+3) K e^(-tau), a single monotone exponential in the scale variable that is absorbed by a shift along the fibre; there is no well along the scale, no finite singular point, no discrete level; any level obtained from an added condition would be a pure number over L. What is new relative to the flat base is a confinement of the nine SHAPE directions toward the slice (exact for ell = 1: potential K tr(f^-1) >= 4/rho^2; inferred for ell >= 2), none along the scale. " +
            "(e) All of this is for the off-section reading of the horizontal distribution chosen in phase652, on which the draft is silent; in the (14,0) setting of the lecture (Euclidean base, definite fibre) the chiral factor is not real. " +
            "(f) NOT DONE: the unprojected anticommutator-type member over the sphere. " +
            "No statement here is about observation; nothing is a value of anything measured.";
        t["disagreementsWithTheExploration"] = new[]
        {
            "none in any number or formula: every value printed by the exploration that was recomputed here is reproduced exactly",
        };
        t["upgrades"] = new[]
        {
            "off-slice scalar curvature: from one symbolic family and three rational points to an identity in the four eigenvalues d_1..d_4 (two charts, both base signatures), which with the isotropy of the base is a proof for every fibre point",
            "the whole Ricci tensor off the slice in closed form at diagonal points (new): diagonal in the adapted frame; the term quadratic in K sits in the four horizontal and the six eigenframe-rotating fibre directions only; hence at no fibre point over the Euclidean base do all fourteen Einstein eigenvalues vanish",
            "E3A(F_B)_j = -(Ric - R g/2)_j^k Gamma_k: from 12 rational members to an identity in s, K, L, lam on the slice and in d_1..d_4, K, L, lam off it, plus 30 rational points",
            "the grading argument of phase672: from a hand re-derivation to an exhaustive machine check on the whole Clifford algebra for a unit Gram of each of the five signature classes",
            "Laplacian reduction: from 30 checks at four fibre points (one chart, Euclidean base) to identities symbolic in the eigenvalues, with an arbitrary 2-jet in the base variables, in two charts and both base signatures; harmonics ell = 0..6 instead of ell = 1",
            "the lower bound of the ell = 1 potential: proved by an explicit sum-of-squares identity",
            "the flat-base limit is never zero on all legs: 5a - 3b = 15; the exceptional fibre parameters 4/15 and 2/7 recorded",
        };
        t["stillSampledHandOrInferred"] = new[]
        {
            "sampled: the chirally projected member formed explicitly only at the rational points where Omega^2 is a rational square (its general form follows from the two identities D1 and D2)",
            "sampled: fibre and total signatures (inertia at rational points; the general statement is phase652's)",
            "hand estimate: transverse spacing sqrt(2/(L rho^2)) of the shape oscillator, valid for rho^2 << L",
            "inferred: confinement of the shape directions for ell >= 2; absence of discrete levels in the full coupled problem for ell >= 1 (proved only for the slice-restricted equation and for ell = 0)",
            "not machine-checked: the Oxford lecture fragments (the transcript is not in the repository); phase652's recorded choice (quoted from its STUDY.md)",
            "not determined: the full isometry group of the total space (only that it contains the rotation group and is not transitive)",
        };
        t["notDone"] = new[]
        {
            "the unprojected anticommutator-type member over the sphere (non-linear; the grading argument does not apply)",
            "any spectral analysis of the coupled scale-shape problem",
            "Lorentzian-base versions of the harmonics with ell >= 2 and of the lower bound on the potential",
        };
        t["failuresOfTheExploration"] = new[]
        {
            "redefinition (from its outcomes file): the jet code's base point was generalised from s*eta to diag(d_i) after the first script had run; the first script's results were unaffected and were re-exercised by the later scripts",
            "harness failure (from its outcomes file): the system timing tool was absent; peak memory was taken from the process's own resource counters instead",
        };
        t["failuresOfThisStudy"] = new[]
        {
            "first run (29 of 31 checks): check D4 failed because of a wrong HAND value in this study's own expectations (item E6 of predictions_before_run.txt and the expected value coded in the check): a(2/7) was written as 3/2; the machine value is 3 (consistent with 5a - 3b = 15 at b = 0). The expected value in the check was corrected to 3; the expectations file is left as written. No computed quantity changed",
            "redefinition after the first run: the first version formed the frame Riemann tensor and the displacement identity only in chart 1 for the runs symbolic in d_1..d_4, because the cost was unknown; the first run took three seconds in all, so both charts are now used everywhere",
            "addition after the first run: the diagonal of the Ricci tensor in the frame was printed once for the run symbolic in d_1..d_4 (diagnostic run, no output written), the closed form of the six off-diagonal fibre eigenvalues was read off, and it was then added as a check (C5); expectation E3 had guessed only the horizontal part (that guess held)",
            "the number of pseudo-random partners in the product test of check D2 was raised from 96 to 1024 after the first run (cost only)",
            "the run-time guess of the expectations file (under two minutes) was far too high: the program takes a few seconds",
        };
        t["inputFiles"] = new[]
        {
            "docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt (repo, outside the study folder): the text mirror of the draft, read only to check each quoted fragment at its line (check A1)",
            "no other data file is read. The program looks for its own project file to locate the output folder. Source linked read-only: phase665 Exact.cs (rationals, inertia), phase666 Report.cs (check list).",
        };
        t["lectureFragmentsNote"] = "The 2013 Oxford lecture fragments relied on are tabulated in STUDY.md with line numbers in a local extraction and the public page address; as extracted on 2026-12-14; not machine-checked by the program; the transcript is not in the repository.";
        t["method"] = new[]
        {
            "coordinates x^0..x^3, y_ij on the total space; exact 2-jets of the fourteen-dimensional metric at (x = 0, g = diag(d)); Christoffel symbols, Riemann, Ricci from the jets",
            "two independent charts of the base (conformally flat; embedding coordinates), verified to carry the Levi-Civita connection of a metric of constant curvature K",
            "coefficient ring Q[s^+-1, d_i^+-1, L^+-1, K, lam, W]/(W(4 lam - 1) - 1) in the normal form without products lam*W: equality is a zero test; no fraction field",
            "the same generic code run over the rationals at 30 points as an independent check of the ring arithmetic",
            "Clifford algebra on monomials (bit masks) with a diagonal Gram matrix over the parameter ring; the grading identities on all 16384 monomials with integer coefficients extended by a formal square root of Omega^2",
        };
    }
}
