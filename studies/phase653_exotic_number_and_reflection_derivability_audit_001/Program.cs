using System.Diagnostics;
using System.Text.Json;
using Phase653;

// Phase653: exotic number and reflection symmetry - derivable or imposed?
// OUR construction in the spirit of the April 2021 draft; not the author's theory.
// Exact integer / rational arithmetic only. Counting and structure only: no quantity in physical units, no
// comparison with any measured value, nothing here is a validated prediction.

const string PhaseId = "phase653-exotic-number-and-reflection-derivability-audit";
const string StudyDir = "studies/phase653_exotic_number_and_reflection_derivability_audit_001";
string outputDir = Path.Combine(Directory.Exists(StudyDir) ? StudyDir : AppContext.BaseDirectory, "output");
Directory.CreateDirectory(outputDir);
var sw = Stopwatch.StartNew();
var log = new Log();
string only = args.Length > 0 ? args[0] : "all";
bool Want(string part) => only == "all" || only.Contains(part);

var model = new RealModel();
if (Want("1")) { Part1.Run(log, model); Console.WriteLine($"-- part 1 done at {sw.Elapsed.TotalSeconds:F1}s"); }
var kinetic = new KineticModel(model);
if (Want("2")) { Part2.Run(log, model, kinetic); Console.WriteLine($"-- part 2 done at {sw.Elapsed.TotalSeconds:F1}s"); }
if (Want("3")) { Part3.Run(log, model, kinetic); Console.WriteLine($"-- part 3 done at {sw.Elapsed.TotalSeconds:F1}s"); }

if (Want("4"))
{
    bool zfOnly = log.Tables.TryGetValue("kineticVerdict", out var kv) && ((Dictionary<string, object>)kv)["membersWithNuTNAllPropagatingAndHealthy"] is List<string> l && l.Count == 1 && l[0] == "M-zf-comp";
    string rOdd = "not computed in this partial run";
    if (log.Tables.TryGetValue("reflectionOddCounts", out var ro))
    {
        var d = (Dictionary<string, object>)ro;
        rOdd = $"five-form alone: {d["fiveFormQuadratic_R6"]} of 8 quadratic and {d["fiveFormQuartic_R6"]} of 253 quartic invariants are R-odd; with one vector {d["withOneVector_quartic_R6_sameType_oppositeType"]} quartic; with two {d["withTwoVectors_quartic_R6_equalTypes_oppositeTypes"]}";
    }
    bool breaks = log.Tables.TryGetValue("vacuumReflectionParity", out var vr)
        && !(bool)((List<Dictionary<string, object>>)((Dictionary<string, object>)vr)["points"]).Single(r => (string)r["point"] == "two-vectors-phase643")["reflectionR6PreservedByTheVacuum"];
    Part4.Run(log, zfOnly, rOdd, breaks);
    Console.WriteLine($"-- part 4 done at {sw.Elapsed.TotalSeconds:F1}s");
}

int passed = log.Checks.Count(c => (bool)c["passed"]);
bool complete = only == "all";
string terminalStatus = !complete ? "partial-run"
    : passed == log.Checks.Count ? "exotic-symmetry-and-reflection-are-imposed-inputs-not-derived-closure-holds-conditionally"
    : "review-required";
int held = log.Predictions.Count(p => ((string)p["outcome"]).StartsWith("held", StringComparison.Ordinal) && !((string)p["outcome"]).StartsWith("held in part", StringComparison.Ordinal));
var answers = new Dictionary<string, object>
{
    ["Q1_exoticSymmetryDerivable"] = new Dictionary<string, object>
    {
        ["verdict"] = "NOT DERIVABLE. Imposed input.",
        ["from14DCovariance"] = "computed: the reduced sector projectors are not so(7,7)-covariant (commutant of so(7,7) on the vector-spinor has dimension 2: the 14D trace split only, with weights 4 : 10 on tangent and normal traces). The 14D-invariant non-derivative bilinears tie the family block to the family-exotic block: the combinations that respect the exotic symmetry are 3 of the independent ones in degree 1, 1 in degree 3, 4 in degree 5, and in degrees 1 and 3 they are exactly the trace-only ones. 14D covariance is in tension with the symmetry, it does not supply it. phase649's prediction P13 holds in degrees 1 and 3 and fails in degree 5 (one extra conserving combination)",
        ["fromKineticHealth"] = "computed on explicit members: NOT derivable, and the phase649 form (Z and Q both of charge +1) is EXCLUDED by kinetic health: the spin-3/2 sector alone has non-simple roots (zero-norm on-shell solutions beyond the gauge kernel), it is healthy only with the fermionic gauge invariance, whose first-order cross term couples Q to a compensator of a different charge. Healthy members exist for the Z-number (compensator T or nu; two family-type multiplets propagate) and for the exotic parity / the modified number Z +1, Q -1 (compensator = family-like part of Z; three propagate). Kinetic health constrains the symmetry but selects none",
        ["doTraceTypeFamiliesPropagateHealthily"] = "nu and N: yes in every healthy member tested. T: only if something else is the compensator. In each healthy member exactly one (L;16)-type K-multiplet of {nu, T, N, family-like part of Z} is pure gauge; a member with Dirac terms for all of nu, T, N and no gauge invariance has wrong-sign modes. Before the reduction the so(7,7)-covariant first-order terms propagate nothing at all",
    },
    ["Q2_reflection"] = new Dictionary<string, object>
    {
        ["verdict"] = "NOT a symmetry of the bosonic action as it stands; imposing it is a real restriction there too. Vacuum parity depends on the member.",
        ["bosonicAction"] = "computed: the four dressed gauge kinetic forms are R-even (6-block type). The five-form potential is not: 2 of 8 quadratic and 100 of 253 quartic K-invariants are R-odd; with vectors more (see table). The epsilon-tensor partners of the gauge terms are R-odd (recalled)",
        ["vacua"] = "computed: v0 alone and v0 + one real vector preserve an R of the 6-block type (no R-odd flat or unstable direction beyond the orbit). Every 4-block reflection is broken by v0. The two-vector point used in phase643 BREAKS R spontaneously (two invariants of opposite R-parity are both nonzero there); the member with perpendicular one-forms preserves it and has Hessian inertia (260,0,12) with a positive R-odd block modulo the orbit",
        ["compatibilityWithTheExoticSymmetry"] = "computed: R commutes with the sector projectors and anticommutes with J: it inverts the U(1) and commutes with the parity; the two are compatible (semidirect product)",
    },
    ["Q3_closure"] = new Dictionary<string, object>
    {
        ["verdict"] = "CONDITIONALLY CLOSED at tree level for the non-derivative terms; what is left is exactly the real two-matrix form (S-CP: 12 parameters, or S-CP-1: 11).",
        ["conditions"] = "the exotic symmetry must be one the healthy kinetic terms respect (not the phase649 form); the R-odd bosonic coefficients must be set to zero; the vacuum member must preserve R; the three-family count needs the kinetic member whose compensator is the family-like part of Z",
        ["ledger"] = "see tables.ledger: 11 hand-made inputs against 1 (two locked vectors) or 2 (single vector) relations among charged-fermion quantities",
    },
};
var record = new[]
{
    "part 1, first run: the null space of the 'family-exotic blocks vanish' condition came out 5 / 6 / 5 instead of 3: the eight structures are not independent as bilinears of anticommuting fields; fixed by quotienting by the identically-vanishing combinations (not by changing the question). Result after the fix: 3 of 6 / 1 of 3 / 4 of 7",
    "part 2, first run: 3 of 8 checks. (a) Sign convention: the vector-spinor operator was written with the overall sign opposite to the Dirac terms (the Lorentz metric gives the spatial components a minus sign), so the control read (0,32,64) and the standard member (352,32,64); corrected by writing the operator with the sign that makes the helicity-3/2 modes positive, both signs are reported in the control. (b) The check on the so(7,7)-covariant kinetic terms expected 'unhealthy'; they are degenerate instead (same kernel at null and generic momentum, nothing propagates); the check was rewritten to state what is observed. (c) The expectation 'Q-only operator has wrong-sign residues' was wrong: the residues are one-signed and the defect is 32 zero-norm on-shell solutions beyond the gauge kernel (non-simple roots)",
    "part 2: prediction P10 (no member with three healthy family-type multiplets, healthy Q and a conserved exotic number) is refuted by M-zf-comp for the parity and the modified number; the check was NOT tuned: the refutation is reported",
    "one RespectsBlocks helper wrongly rejected entries on wrong-parity states (a guard bug, no effect on any reported number)",
};
var full = new Dictionary<string, object>
{
    ["phaseId"] = PhaseId, ["terminalStatus"] = terminalStatus, ["checksPassed"] = passed, ["checksTotal"] = log.Checks.Count, ["checks"] = log.Checks,
    ["predictions"] = log.Predictions, ["predictionsHeld"] = held, ["predictionsTotal"] = log.Predictions.Count,
    ["answers"] = answers,
    ["construction"] = "OUR construction in the spirit of the April 2021 draft (phases 629-651); not the author's theory",
    ["claimBoundary"] = "exact algebra and counting only. No quantity in physical units, no comparison with any measured value, nothing here is a validated prediction. Statements tagged in each check: control / computed; in the tables: proved / recalled / inferred / unresolved",
    ["failuresBeforeTheFinalRun"] = record,
    ["promotedPhysicalMassClaimCount"] = 0, ["elapsedSeconds"] = System.Math.Round(sw.Elapsed.TotalSeconds, 1), ["tables"] = log.Tables,
};
var summary = new Dictionary<string, object>
{
    ["phaseId"] = PhaseId, ["terminalStatus"] = terminalStatus, ["checksPassed"] = passed, ["checksTotal"] = log.Checks.Count,
    ["checks"] = log.Checks.Select(c => new Dictionary<string, object> { ["checkId"] = c["checkId"], ["passed"] = c["passed"], ["detail"] = ((string)c["detail"]).Length > 400 ? ((string)c["detail"])[..400] + " ..." : c["detail"] }).ToList(),
    ["predictions"] = log.Predictions.Select(p => new Dictionary<string, object> { ["predictionId"] = p["predictionId"], ["outcome"] = p["outcome"] }).ToList(),
    ["predictionsHeld"] = held, ["predictionsTotal"] = log.Predictions.Count,
    ["answers"] = answers.ToDictionary(kv => kv.Key, kv => ((Dictionary<string, object>)kv.Value)["verdict"]),
    ["ledger"] = log.Tables.TryGetValue("ledger", out var lg) ? lg : "not computed",
    ["promotedPhysicalMassClaimCount"] = 0,
};
if (complete)
{
    var jo = new JsonSerializerOptions { WriteIndented = true };
    File.WriteAllText(Path.Combine(outputDir, "exotic_number_and_reflection_derivability_audit.json"), JsonSerializer.Serialize(full, jo));
    File.WriteAllText(Path.Combine(outputDir, "exotic_number_and_reflection_derivability_audit_summary.json"), JsonSerializer.Serialize(summary, jo));
}
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"predictions held outright: {held}/{log.Predictions.Count}");
Console.WriteLine($"{PhaseId} checks: {passed}/{log.Checks.Count}");
return 0;
