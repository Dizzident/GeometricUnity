using System.Diagnostics;
using System.Text.Json;
using Phase639;
using Phase641;

// Phase641: compact-reduced five-form vacuum completion.
// OUR construction in the spirit of the April 2021 draft; not the author's theory.
// Exact integer / rational arithmetic only.

const string PhaseId = "phase641-compact-reduced-five-form-vacuum-completion";
const string StudyDir = "studies/phase641_compact_reduced_five_form_vacuum_completion_001";
string outputDir = Path.Combine(Directory.Exists(StudyDir) ? StudyDir : AppContext.BaseDirectory, "output");
Directory.CreateDirectory(outputDir);

var sw = Stopwatch.StartNew();
var rep = new Report();
void Timed(string name, Action a) { var t = Stopwatch.StartNew(); a(); Console.WriteLine($"-- {name}: {t.Elapsed.TotalSeconds:F1}s"); }
try
{
    Timed("part1 decomposition and stabiliser", () => Study.Part1(rep));
    Timed("part2 fixed space", () => Study.Part2(rep));
    Timed("part3 invariant counts", () => Study.Part3(rep));
    Timed("part4 quartics, Hessians, stability", () => Study.Part4(rep));
    Timed("part5 competing strata", () => Study.Part5(rep));
    Timed("part6 fermion bilinear, broken generators, electroweak", () => Study.Part6(rep));
    Timed("part7 toy control", () => Study.Part7(rep));
}
catch (Exception ex)
{
    Console.WriteLine($"INTERNAL FAILURE: {ex}");
    return 1;
}

bool Passed(string id) => rep.Checks.Single(c => c.Id == id).Passed;
var dims = Study.CurvRows.Select(c => c.dim).OrderBy(d => d).ToArray();
rep.Predict("P1", Passed("decomposition-six-real-irreducible-components-total-252"), "six real irreducible components 6,6,60,60,60,60; commutant 12; 8 quadratic invariants");
rep.Predict("P2", Passed("v0-lies-in-the-single-component-w"), "v0 lies entirely in W = [(10;1,3)]_R");
rep.Predict("P3", Passed("stabiliser-of-v0-is-su3-su2-u1y-dimension-12-orbit-dimension-9"), "stabiliser dimension 12 = su(3)+su(2)+u(1)_Y; orbit dimension 9 (not 33)");
rep.Predict("P4", Passed("h-fixed-subspace-is-two-dimensional-and-slice-fixed-space-is-the-line-of-v0"), "d_h = 2, slice-fixed line; automatically critical");
rep.Predict("P5", Passed("invariant-counts-degree-2-3-4") && Study.N4W == 7 && Study.N4Phase == 5 && Study.N4All > 100,
    $"no cubic invariants; quartics on W: {Study.N4W} (phase-invariant {Study.N4Phase}); on Lambda^5: {Study.N4All}");
rep.Predict("P6", dims.SequenceEqual(new[] { 1, 2, 6, 6, 12, 12, 12 }) && Study.RankCurv == 5 && Study.RelationCount == 2,
    $"block dimensions {string.Join(",", dims)}; curvature-map rank {Study.RankCurv}; relations {Study.RelationCount}");
rep.Predict("P7", Passed("explicit-stable-coupling-point-hessian-positive-with-kernel-exactly-the-orbit") && Passed("spinor-quartic-f16-is-invariant-and-saturated-exactly-at-rank-one"), "stable point exists; Hessian inertia (243,0,9); global-minimum inequality ingredients verified");
rep.Predict("P8", Passed("reversed-sign-point-is-unstable"), "reversed sign of l2: v0 unstable");
rep.Predict("P9", Study.FermionRankOne, "fermion bilinear at v0 has rank 1 and pairs only the singlet with itself");
rep.Predict("P10", Study.BrokenOk && Study.EwOk && Study.DoubletsInFive > 0, $"broken generators 6+2+1 with |Y| ratio 2/3; su(2)_L+u(1)_Y unbroken; doublet in the vector 10 and inside Lambda^5 (real dimension {Study.DoubletsInFive})");
rep.Predict("P11", Passed("control-invariant-counting-method-reproduces-known-cases") && Study.ToyOk, "SO(3) counts 1,1,1 and toy uniaxial inertia (3,0,2) / saddle");
rep.Predict("P12", Study.WrongU1Above && Passed("competing-strata-examined-and-compared") && Study.Competitors[2].stabDim == 12, $"wrong-u(1) direction has a 12-dimensional stabiliser and lies above v0; {Study.MirrorNote}; no fixed vectors for su(4), so(6)+so(3), su(3)+su(2)+su(2)+u(1)");

bool allChecks = rep.Checks.All(c => c.Passed);
string terminalStatus = allChecks
    ? "construction-complete-stable-five-form-vacuum-with-standard-model-stabiliser-exists-as-global-minimum-on-an-open-coupling-region-not-forced-electroweak-breaking-not-supplied"
    : "construction-internal-check-failed-review-required";

var verdict = new
{
    question = "With compact symmetry k = so(6)+so(4), does a five-form order parameter have a stable vacuum with stabiliser exactly su(3)+su(2)+u(1)_Y, and is it forced?",
    automaticallyCritical = "yes (computed d_h = 2, slice-fixed line; proved by symmetric criticality)",
    stable = "yes: explicit rational coupling point with exact Hessian inertia (243,0,9) on Lambda^5 and kernel exactly the 9 orbit directions; for that family the orbit of v0 is the unique global minimum (proved by hand from computed ingredients)",
    forced = "no: one of several. It is selected by (i) which of the six components has the negative quadratic coefficient (W, not its mirror CL nor A/B), and (ii) the sign of one quartic combination; with the sign reversed v0 is a saddle",
    orbitDimensionCorrection = "the orbit has dimension 9 = 21 - 12 (dim k = 21); the task statement's 33 = 45 - 12 used dim so(10)",
    notSupplied = "electroweak breaking (su(2)_L + u(1)_Y stays unbroken); masses for the 15 non-singlet states of a family",
    scopeOfCompleteness = "the quartic invariants on W are enumerated completely (7, basis verified against the exact character count); the couplings of W to the other five components are only counted, and only the trivial portal family (component norms) is used, which suffices for the positive answer",
};

var checks = rep.Checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToList();
var predictions = rep.Predictions.OrderBy(kv => int.Parse(kv.Key[1..])).Select(kv => new { predictionId = kv.Key, held = kv.Value.Held, observed = kv.Value.Observed }).ToList();
var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

var result = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["scope"] = "Our construction in the spirit of the April 2021 draft, not the author's theory. ASSUMES the reduction of the internal symmetry to the compact algebra so(6)+so(4) with positive-definite invariant forms (tested separately in phase640). Exact Lie-algebra and invariant-theory computations only. No measured quantity is used or predicted.",
    ["checksPassed"] = checks.Count(c => c.passed),
    ["checksTotal"] = checks.Count,
    ["checks"] = checks,
    ["predictions"] = predictions,
    ["predictionsHeld"] = predictions.Count(p => p.held),
    ["predictionsTotal"] = predictions.Count,
    ["verdict"] = verdict,
    ["tables"] = rep.Tables,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["elapsedSeconds"] = Math.Round(sw.Elapsed.TotalSeconds, 1),
};
File.WriteAllText(Path.Combine(outputDir, "compact_reduced_five_form_vacuum_completion.json"), JsonSerializer.Serialize(result, options));

var summary = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["checksPassed"] = checks.Count(c => c.passed),
    ["checksTotal"] = checks.Count,
    ["checks"] = checks,
    ["predictions"] = predictions,
    ["predictionsHeld"] = predictions.Count(p => p.held),
    ["predictionsTotal"] = predictions.Count,
    ["verdict"] = verdict,
    ["promotedPhysicalMassClaimCount"] = 0,
};
File.WriteAllText(Path.Combine(outputDir, "compact_reduced_five_form_vacuum_completion_summary.json"), JsonSerializer.Serialize(summary, options));

Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => c.passed)}/{checks.Count}");
Console.WriteLine($"predictions held: {predictions.Count(p => p.held)}/{predictions.Count}");
Console.WriteLine($"promotedPhysicalMassClaimCount: 0; elapsed {sw.Elapsed.TotalSeconds:F1}s");
return 0;
