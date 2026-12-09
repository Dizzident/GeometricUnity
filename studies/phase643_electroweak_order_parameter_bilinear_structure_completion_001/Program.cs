using System.Diagnostics;
using System.Text.Json;
using Phase639;
using Phase643;

// Phase643: electroweak order parameter and fermion bilinear structure.
// OUR construction in the spirit of the April 2021 draft; not the author's theory.
// Exact integer / rational arithmetic only. Structural, dimensionless relations only.

const string PhaseId = "phase643-electroweak-order-parameter-bilinear-structure-completion";
const string StudyDir = "studies/phase643_electroweak_order_parameter_bilinear_structure_completion_001";
string outputDir = Path.Combine(Directory.Exists(StudyDir) ? StudyDir : AppContext.BaseDirectory, "output");
Directory.CreateDirectory(outputDir);

var sw = Stopwatch.StartNew();
var rep = new Report();
void Timed(string name, Action a) { var t = Stopwatch.StartNew(); a(); Console.WriteLine($"-- {name}: {t.Elapsed.TotalSeconds:F1}s"); }
try
{
    Timed("part0 Clifford controls and charges", () => Study.Part0(rep));
    Timed("part1 doublet inventory", () => Study.Part1(rep));
    Timed("part2a stabilisers", () => Study.Part2a(rep));
    Timed("part2b potential and Hessians", () => Study.Part2b(rep));
    Timed("part3 fermion bilinears", () => Study.Part3(rep));
    Timed("part4 structural consequences", () => Study.Part4(rep));
    Timed("part5 mediators", () => Study.Part5(rep));
}
catch (Exception ex)
{
    Console.WriteLine($"INTERNAL FAILURE: {ex}");
    return 1;
}

bool Passed(string id) => rep.Checks.Single(c => c.Id == id).Passed;
string Lq(string k) => Study.LeptonOverQuark.GetValueOrDefault(k, "?");
string I(string k) => Study.Inertias.TryGetValue(k, out var v) ? Lx.I3(v) : "?";
rep.Predict("P1", Passed("doublet-inventory-under-h"), $"doublets per degree 0..5: {string.Join(",", Study.DoubletCounts)}; a real 10 holds one complex doublet");
rep.Predict("P2", Passed("electroweak-vacuum-stabiliser"), "real 10: always dimension 9; complex 10: dimension 9 exactly on parallel doublets (neutral family contains Q), generic value dimension 8");
rep.Predict("P3", Study.GIdentityOk, "G(v0;phi1,phi2) = 4 |omega(phi1,phi2)|^2 at all sample pairs");
rep.Predict("P4", Passed("control-phase641-hessian-reproduced") && Study.VacuumOk, $"inertias: phase641 {I("phase641")}, real-10 {I("real-10")}, complex tau>0 {I("complex-10-tau-positive")}, tau=0 {I("complex-10-tau-zero")}, tau<0 {I("complex-10-tau-negative")}");
rep.Predict("P5", Study.SymmetryOk, "symmetric / antisymmetric / symmetric; ranks 10, 120, 126; total 256");
rep.Predict("P6", Study.RatiosOk && Lq("B2/up") == "-3" && Lq("B2/down") == "-3" && Lq("B4/up") == "-3" && Lq("B4/down") == "-3" && Lq("120a/up") == "1" && Lq("120a/down") == "1" && Lq("120b/up") == "-3" && Lq("120b/down") == "-3",
    "lepton/quark relative to the 10: " + string.Join(", ", Study.LeptonOverQuark.Select(kv => $"{kv.Key}: {kv.Value}")));
rep.Predict("P7", Study.MajoranaOk && Study.TripletOk, "v0 -> single entry [N,N]; zbar0..zbar4 -> single entry [nu,nu]");
rep.Predict("P8", Study.NoMixingOk && Study.TwoMatrixOk, "10 only: proportional matrices, commutator zero; second matrix: commutator nonzero; wrong-symmetry contractions vanish");
rep.Predict("P9", Study.InducedOk && !Study.InducedUpOnly, "partly: the derivative is nonzero, lies in B2+B4 and its pairing has lepton/quark = -3 as predicted, but the so(10)-invariant quartic sources ONLY the up-type doublet (down-type entries exactly zero; not anticipated). Both types arise from K-invariant variants. Counted as refuted in part.");
bool p10 = Study.MediatorsOk
    && Study.BaryonViolatingMediators.Any(s => s.StartsWith("Lambda^1"))
    && Study.BaryonViolatingMediators.Any(s => s.Contains("[A1]")) && Study.BaryonViolatingMediators.Any(s => s.Contains("[A5]"))
    && !Study.BaryonViolatingMediators.Any(s => s.Contains("(15;2,2)"))
    && !Study.BaryonViolatingMediators.Any(s => s.Contains("[CL]"));
rep.Predict("P10", p10, "violating: " + string.Join("; ", Study.BaryonViolatingMediators) + " | not violating: " + string.Join("; ", Study.SafeTriplets));
rep.Predict("P11", Study.ChargesOk && Study.CliffordOk, "charges standard; C and equivariance identities hold");

bool allChecks = rep.Checks.All(c => c.Passed);
string terminalStatus = allChecks
    ? "construction-complete-electroweak-vacuum-stable-with-su3-u1em-ten-only-coupling-gives-no-quark-mixing-second-matrix-from-five-form-required-colour-triplet-scalars-violate-baryon-number-no-physical-claim"
    : "construction-internal-check-failed-review-required";

var verdict = new
{
    question = "Does a doublet value in the vector 10 on top of the five-form vacuum give a stable charge-preserving vacuum, and what structure do the fermion bilinears 16x16x(10, 120-type, 126-type) impose on the four sectors?",
    electroweakVacuum = "yes: stabiliser su(3)+u(1)_em with Q = T3L + Y; strict local minimum modulo symmetry at an explicit rational coupling point (exact Hessian, kernel = 12 orbit directions). A real 10 holds one doublet and cannot break charge; a complex 10 holds two and needs a positive alignment coupling.",
    tenOnly = "all four Dirac-type sector matrices are multiples of one symmetric family matrix: equal eigenvalue ratios in every sector and NO quark mixing. Structural failure of the minimal coupling.",
    secondMatrix = "the five-form (already present, and required for the Majorana-type pairing) has its own doublet in (15;2,2) with lepton/quark = -3, sourced linearly by an invariant quartic; with it mixing is generic and two matrix relations survive.",
    neutralSector = "M_L - M_D M_R^-1 M_D^T with M_R = v_R F from the five-form vacuum; structure only.",
    mediators = "broken vector fields: no Delta B = 1 four-fermion term by single exchange. Scalar colour triplets (su(2)_L singlets with |Y| = 1/3) of the 10 and of the five-form: Delta B = 1; they must be heavy or decoupled. See table.",
    claimBoundary = "dimensionless group-theory relations of a constructed model; no quantity in physical units; nothing compared with measurement; not a prediction",
};

var checks = rep.Checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToList();
var predictions = rep.Predictions.OrderBy(kv => int.Parse(kv.Key[1..])).Select(kv => new { predictionId = kv.Key, held = kv.Value.Held, observed = kv.Value.Observed }).ToList();
var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

var ratioTables = new
{
    leptonOverQuarkRelativeToTheTen = Study.LeptonOverQuark,
    tenMagnitudes = Study.TenMagnitudes,
    fiveFormUpDownIndependence = Study.FiveFormIndependence,
};

var result = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["scope"] = "Our construction in the spirit of the April 2021 draft, not the author's theory. ASSUMES the compact reduction to so(6)+so(4) (phase640) and the five-form vacuum of phase641. Exact Lie-algebra and Clifford-algebra computations only. Structural, dimensionless relations; no measured quantity is used, compared or predicted.",
    ["checksPassed"] = checks.Count(c => c.passed),
    ["checksTotal"] = checks.Count,
    ["checks"] = checks,
    ["predictions"] = predictions,
    ["predictionsHeld"] = predictions.Count(p => p.held),
    ["predictionsTotal"] = predictions.Count,
    ["verdict"] = verdict,
    ["ratioTables"] = ratioTables,
    ["tables"] = rep.Tables,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["elapsedSeconds"] = Math.Round(sw.Elapsed.TotalSeconds, 1),
};
File.WriteAllText(Path.Combine(outputDir, "electroweak_order_parameter_bilinear_structure_completion.json"), JsonSerializer.Serialize(result, options));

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
    ["ratioTables"] = ratioTables,
    ["promotedPhysicalMassClaimCount"] = 0,
};
File.WriteAllText(Path.Combine(outputDir, "electroweak_order_parameter_bilinear_structure_completion_summary.json"), JsonSerializer.Serialize(summary, options));

Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => c.passed)}/{checks.Count}");
Console.WriteLine($"predictions held: {predictions.Count(p => p.held)}/{predictions.Count}");
Console.WriteLine($"promotedPhysicalMassClaimCount: 0; elapsed {sw.Elapsed.TotalSeconds:F1}s");
return 0;
