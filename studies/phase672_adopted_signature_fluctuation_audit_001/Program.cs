// Phase672 - fluctuations around the solutions of the displacement equation in the signature the draft adopts.
// OUR analysis of linear algebra on one fixed homogeneous background. Exact arithmetic only in every verdict
// (integers, rationals, exact ranks with certificates, exact inertias, Sturm counts, identities of coefficient tables);
// ranks modulo a prime are used only as LOWER bounds next to a structural upper bound, or are labelled.
// No measured value, no unit, nothing here is a statement about any observed particle.
//
// Optional arguments (diagnostics only): a string of part letters among A B C D E I S to run only those parts, and
// "quick" for a reduced set of covectors and sides. The recorded outputs are written only by a full run.
using System.Diagnostics;
using System.Text.Json;
using P665;
using P666;
using P672;

var rep = new Report();
string only = args.FirstOrDefault(a => a != "quick") ?? ""; bool quick = args.Contains("quick"); bool full = only.Length == 0 && !quick;
bool Do(string part) => only.Length == 0 || only.Contains(part);
string? studyDir = AppContext.BaseDirectory;
while (studyDir != null && !File.Exists(Path.Combine(studyDir, "Phase672AdoptedSignatureFluctuationAudit.csproj"))) studyDir = Path.GetDirectoryName(studyDir.TrimEnd(Path.DirectorySeparatorChar));
if (studyDir == null) throw new InvalidOperationException("study directory not found from " + AppContext.BaseDirectory);
string outDir = Path.Combine(studyDir, "output");

Console.WriteLine("phase672: adopted signature (7,7), fibre parameter 1/2, L = n_E = 1; at most 4 worker threads; this program reads no data file");
var bg = new Background(Q.F(1, 2));
var gdS = new GeoData("S", new[] { 1, -1, -1, -1 }, Q.F(1, 2));
var mech = new Mech(gdS);

// ---- A: the mechanism
if (Do("A"))
{
    mech.Run(rep, bg);
    bool inputs = rep.Checks.All(c => (bool)c["passed"]);
    rep.Check("A7-solution-is-unique-and-algebraic", inputs,
        "PROVED from A2-A5 for ALL displacement fields T (no symmetry assumed, pointwise algebra): write T = T_s + T_0 + T_-s by charge and Upsilon_s(T) = n_E O_s(F_B + d_B T + T^T) + kappa T. (1) O_s never outputs charge -s (A3), so the charge -s part of Upsilon_s is kappa T_-s: T_-s = 0. (2) Now F_B is even (charge 0), d_B T has charges 0 and s (A4), T^T has charges 0 and s (even x even, even x charge s; charge s x charge s vanishes, A5): no input of charge -s is left, and O_s outputs charge 0 only from charge -s (A3), so the charge 0 part of Upsilon_s is kappa T_0: T_0 = 0. (3) With T = T_s: d_B T_s has charge s and is annihilated by O_s (A3), T_s ^ T_s = 0 (A5), and the charge s part reads n_E O_s(F_B) + kappa T_s = 0. For kappa != 0 the solution is UNIQUE, T = -(n_E/kappa) O_s(F_B), fixed algebraically by the background curvature; no boundary condition enters. The argument uses only that B takes values in the even part (true for the spin connection of any metric with Omega^2 > 0; argued, computed here on the literal background). Comparison with phase655 (its recorded verification addendum): the SAME grading; there the background displacement sat in the charge opposite to the operator's and the metric was varied (action-first); here the literal equation forces the opposite-charge component to zero.");
}
// ---- B: background data
if (Do("B")) Parts.BackgroundChecks(rep, bg);
// ---- C: fluctuations of the chiral member on the full space
if (Do("C"))
{
    Parts.FullV(rep, mech, bg.Geo, quick);
    rep.Check("C5-nothing-propagates", rep.Checks.Where(c => ((string)c["checkId"]).StartsWith("C")).All(c => (bool)c["passed"]) && (!Do("A") || rep.Checks.Where(c => ((string)c["checkId"]).StartsWith("A")).All(c => (bool)c["passed"])),
        "PROVED from the grading: the linearised operator at T_s is kappa + N, N = O_s(d_B . + T_s ^ . + . ^ T_s). Give the charges -s, 0, s the levels 0, 1, 2. O_s(d_B .) raises the level by exactly one (A3, A4) and the algebraic term by two (A6); there are only three levels, so N^3 = 0 as a differential operator, on every field. Hence (kappa + N)^-1 = (1/kappa)(1 - N/kappa + N^2/kappa^2) is a differential operator: for kappa != 0 the linearised equation has only the zero solution, without any boundary condition. The displacement sector of the chirally projected members has no dynamics of its own: no characteristic variety, no dispersion relation, no exponent, no finite singular point (C4; I1; S3).");
}
// ---- D: base diffeomorphisms
if (Do("D")) Parts.Diffeomorphisms(rep, bg);
// ---- E: the commutator member at zero displacement
if (Do("E")) Parts.CommutatorFullV(rep, mech, bg.Geo, quick);
// ---- I: the isotropy-invariant (dilation) sector
if (Do("I")) Parts.InvariantSector(rep, mech, bg, quick);
// ---- S: the base-momentum sector, both sides of the ray, both Clifford signs for the commutator member
if (Do("S"))
{
    Parts.BaseMomentumSector(rep, mech, true, quick);
    if (!quick)
    {
        Parts.BaseMomentumSector(rep, new Mech(gdS, -1, false), false, quick); GC.Collect();
        var gdT = new GeoData("T", new[] { -1, -1, -1, 1 }, Q.F(1, 2));
        Parts.BaseMomentumSector(rep, new Mech(gdT), true, quick); GC.Collect();
        Parts.BaseMomentumSector(rep, new Mech(gdT, -1, false), false, quick); GC.Collect();
    }
}

// ================================================================ statements and scope
rep.Table("statement", new Dictionary<string, object>
{
    ["chiralMembers"] = "On the literal background in the adopted signature, for the chirally projected members O_s = (1 + s Omega^) E3A the displacement is completely determined by the background curvature, T = -(n_E/kappa) O_s(F_B), and has no dynamics of its own: the linearised operator is kappa + N with N^3 = 0, invertible for kappa != 0.",
    ["commutatorMember"] = "The commutator member at zero displacement propagates (17 shells in the frozen pencil, 120 exponents in the dilation sector, 2136 in the base-momentum sector per side) but fails the criteria fixed before the exploration: the sign of the shell variable is convention dependent, both signs of the form occur on the shells, the forms of the reduced sectors are indefinite, and the leading coefficient has no finite singular point.",
    ["both"] = "No four-dimensional dispersion relation, no finite singular point and no protected massless helicity-two-type mode appear for either. The linearised-Einstein structure recorded in phase655 does not reappear.",
    ["inferredNotComputed"] = "INFERRED by the exploration, not computed there or here: phase655's branch arose from the action-first multiplier structure together with varying the metric; with the metric of the total space fixed, as the draft's text describes (see the check against the original document recorded in IMPLEMENTATION_P665.md), the chiral displacement sector is simply invertible.",
    ["scope"] = "Pure mathematics of the stated setting. No statement about observation.",
}, true);
rep.Table("notDone", new[]
{
    "fluctuations around the anticommutator-type (E3A) solutions: the exploration found the linearised equation there not to be a symmetric operator for its pairing, so its pre-fixed criteria do not apply; an action-first substitute was started and abandoned without a result; not ported",
    "helicity-carrying unitary sectors (only little-group scalars of the base momentum were treated)",
    "the connection problem between the base-momentum exponents at the two ends of the fibre ray",
    "action-first branches with a non-zero opposite-charge component on the literal background",
    "whether the diffeomorphism-induced variation of the solution is a gauge image (D3)",
    "every floating-point statement of the exploration (types of exponents in the base-momentum sector): not ported as a result",
    "chiral member in the base-momentum sector with the Clifford sign -1 (the exploration did not run it either); s = -1 on V^stab and on the full-space ranks beyond the tables and the rank of the algebraic term",
}, true);
rep.Table("disagreementsWithExploration", new[]
{
    "numbers: none. Every ported number equals the exploration's (including all 4 x 32 inertia values of the base-momentum sector and all null-covector Jordan types)",
    "wording: the exploration's summary says the index of K0 is mixed 'in every non-trivial block' of the dilation sector at kappa = 100; exactly (and in the exploration's own log) two of the eight blocks with exponents are definite, (2,0) and (0,4), and six are mixed; the totals (64,56) agree",
    "status: several items the exploration had modulo two primes are exact here (see STUDY.md, section 6); the symbol identity of the commutator member holds for all covectors, not only the five tested",
}, true);
rep.Table("method", new Dictionary<string, object>
{
    ["operatorTables"] = "operators on V as elements of M_14 (x) Cl (x) Cl^op (left/right multiplications by monomials); Cl(14) is central simple so the expansion is unique and an empty table means the zero operator on all of V; 128-bit checked integer coefficients",
    ["ranksOnV"] = "connected components of the bipartite pattern; per block a verified integer kernel (modular echelon form, rational reconstruction, exact verification) together with the modular rank, else fraction-free big-integer elimination; modular ranks alone only next to a structural upper bound",
    ["modularArithmetic"] = "prime 2147483629 (= 1 mod 4), 64-bit products of residues below 2^31 with Barrett reduction (linked phase667 routine); a rank modulo p is a lower bound for the rank over the rationals (over Q(i) when i is mapped to a square root of -1)",
    ["threads"] = Report.Threads,
}, true);

// ================================================================ output
int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
string status = passed == total
    ? "adopted-signature-fluctuation-audit-complete-chiral-displacement-algebraic-and-non-propagating-commutator-member-fails-prefixed-criteria"
    : "review-required-check-failures";
if (!full) status = "partial-diagnostic-run-not-recorded";
Dictionary<string, object> Doc(Dictionary<string, object> tables) => new()
{
    ["phaseId"] = "phase672-adopted-signature-fluctuation-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = tables,
    ["scope"] = "OUR analysis of the linearised displacement equation on one fixed homogeneous background (total space of Lorentzian metrics over flat four-space, tautological metric, fibre parameter 1/2, signature (7,7)); pure mathematics of the stated setting; no measured value, no unit, nothing validated as a property of any observed particle",
};
if (full)
{
    Directory.CreateDirectory(outDir);
    var jo = new JsonSerializerOptions { WriteIndented = true };
    File.WriteAllText(Path.Combine(outDir, "adopted_signature_fluctuation_audit.json"), JsonSerializer.Serialize(Doc(rep.Tables), jo));
    File.WriteAllText(Path.Combine(outDir, "adopted_signature_fluctuation_audit_summary.json"), JsonSerializer.Serialize(Doc(rep.SummaryTables), jo));
}
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB; worker threads at most {Report.Threads}");
return 0;
