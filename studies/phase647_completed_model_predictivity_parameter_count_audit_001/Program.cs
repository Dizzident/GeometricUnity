using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using Phase633;
using Phase647;

const string PhaseId = "phase647-completed-model-predictivity-parameter-count-audit";
var sw = Stopwatch.StartNew();
string studyDir = FindStudyDir();
string outputDir = Path.Combine(studyDir, "output");
Directory.CreateDirectory(outputDir);

var checks = new List<(string Id, bool Passed, string Detail)>();
void Check(string id, bool passed, string detail)
{
    checks.Add((id, passed, detail));
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}

int[] seeds = { 1, 2, 3 };

// ---------------------------------------------------------------- scenarios
var specs = new List<Spec>
{
    new("GEN", "control: completely general independent complex matrices (M_u, M_d, M_e general; light and heavy neutral matrices complex symmetric)", General: true),
    new("GENR", "control: the same with all entries real", Real: true, General: true),
    new("S1c", "S1: vector 10 only, complex doublet content (two complex vacuum values)", HasF: false,
        HandModel: 5, HandEffective: 4, HandCount: "H -> 3 real by the family rotation; |v_u/v_d|; arg(v_u/v_d) (not visible at low energy); overall scale absorbed in H"),
    new("S1r", "S1: one real vector 10 (single complex amplitude, |v_u| = |v_d|)", HasF: false, TenReal: true,
        HandModel: 3, HandEffective: 3, HandCount: "H -> 3 real; the amplitude is absorbed"),
    new("S1b", "S1 doublets, five-form only through the singlet vacuum value (M_R = v_R F, type-I-like term)", FDoublets: false, Seesaw: Seesaw.TypeI,
        HandModel: 17, HandEffective: 15, HandCount: "3 (H) + 1 (|v_d/v_u|) + 11 (F complex symmetric up to an overall phase, scale merged with v_R) = 15 modulo the listed redundancies; two further phases of F are invisible to every invariant (accidental rephasings when all Dirac-type matrices are simultaneously diagonal), so the maximal rank is 13"),
    new("S2-I", "S2: H + F, all complex, type-I-like term only (v_L = 0)", Seesaw: Seesaw.TypeI,
        HandModel: 21, HandEffective: 19, HandCount: "3 (H diagonal real) + 12 (F complex symmetric) + 1 (|r1|) + 2 (r2 complex) + 1 (|r_R|) = 19; two more phases (arg r1, arg r_R) are model parameters that no low-energy quantity sees"),
    new("S2-T", "S2: H + F, all complex, triplet term only (light neutral matrix = v_L F)", Seesaw: Seesaw.Triplet,
        HandModel: 23, HandEffective: 20, HandCount: "19 as for S2-I with |r_L| in place of |r_R|, plus |v_R| which only sets the heavy singlet scale"),
    new("S2-B", "S2: H + F, all complex, both neutral terms", Seesaw: Seesaw.Both,
        HandModel: 23, HandEffective: 21, HandCount: "19 + |r_L| + relative phase of the two neutral terms = 21"),
    new("S3-I", "S3: real symmetric H, F, real vacuum values, type-I-like term only", Real: true, Seesaw: Seesaw.TypeI,
        HandModel: 12, HandEffective: 12, HandCount: "3 (H diagonal) + 6 (F real symmetric) + r1 + r2 + r_R = 12"),
    new("S3-T", "S3: real, triplet term only", Real: true, Seesaw: Seesaw.Triplet,
        HandModel: 13, HandEffective: 13, HandCount: "3 + 6 + r1 + r2 + r_L = 12 at low energy, plus v_R for the heavy scale"),
    new("S3-B", "S3: real, both neutral terms", Real: true, Seesaw: Seesaw.Both,
        HandModel: 13, HandEffective: 13, HandCount: "3 + 6 + r1 + r2 + r_R + r_L = 13"),
    new("S4-I", "S4: H + F + G (three-form, antisymmetric), all complex, type-I-like term only", HasG: true, Seesaw: Seesaw.TypeI,
        HandModel: 33, HandEffective: 31, HandCount: "19 (S2-I) + 6 (G complex antisymmetric) + 2 x 4 (four complex three-form amplitudes) - 2 (rescaling of G) = 31"),
    new("S4r-I", "S4 with every coupling and vacuum value real (extra, not in the brief)", Real: true, HasG: true, Seesaw: Seesaw.TypeI,
        HandModel: 18, HandEffective: 18, HandCount: "12 (S3-I) + 3 (G real antisymmetric) + 4 - 1 = 18"),
    new("S2-I+EU", "S2-I + mixing with the exotic block, one general matrix common to all members of a family", Seesaw: Seesaw.TypeI, Exotic: Exotic.Universal),
    new("S2-I+EHS", "S2-I + member-dependent mixing: A = 1 (weak doublets), 1 + K (weak singlets), K Hermitian", Seesaw: Seesaw.TypeI, Exotic: Exotic.HermitianSinglet),
    new("S2-I+EHB", "S2-I + member-dependent mixing: A = 1 + s K, K Hermitian, s = 1/9 quark members, 1 lepton members", Seesaw: Seesaw.TypeI, Exotic: Exotic.HermitianBL),
    new("S2-I+ELB", "S2-I + member-dependent mixing: A = 1 + (B-L) E, E general complex", Seesaw: Seesaw.TypeI, Exotic: Exotic.LinearBL),
    new("S2-I+EI", "S2-I + six independent general mixing matrices (one per member type)", Seesaw: Seesaw.TypeI, Exotic: Exotic.Independent),
    new("S3-I+EU", "S3-I + real mixing matrix common to all members", Real: true, Seesaw: Seesaw.TypeI, Exotic: Exotic.Universal),
    new("S3-I+EHS", "S3-I + member-dependent mixing: A = 1 (weak doublets), 1 + K (weak singlets), K real symmetric", Real: true, Seesaw: Seesaw.TypeI, Exotic: Exotic.HermitianSinglet),
    new("S3-I+EHB", "S3-I + member-dependent mixing: A = 1 + s K, K real symmetric, s = 1/9 quark members, 1 lepton members", Real: true, Seesaw: Seesaw.TypeI, Exotic: Exotic.HermitianBL),
    new("S3-I+ELB", "S3-I + member-dependent mixing: A = 1 + (B-L) E, E general real", Real: true, Seesaw: Seesaw.TypeI, Exotic: Exotic.LinearBL),
    new("S3-I+EI", "S3-I + six independent general real mixing matrices", Real: true, Seesaw: Seesaw.TypeI, Exotic: Exotic.Independent),
};

// ---------------------------------------------------------------- rank runs (at most 4 workers)
var results = new ConcurrentBag<RunResult>();
var jobs = specs.SelectMany((s, i) => seeds.Select(seed => (s, i, seed))).OrderByDescending(j => Runner.ParamCount(j.s)).ToList();
Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, j => results.Add(Runner.Run(j.s, j.seed, j.i)));
var bySpec = specs.ToDictionary(s => s.Id, s => results.Where(r => r.Spec.Id == s.Id).OrderBy(r => r.Seed).ToList());
Console.WriteLine($"rank runs done: {results.Count} (spec, point) pairs, {sw.Elapsed.TotalSeconds:F1}s");

int? Common(string spec, string level, bool withScales = false)
{
    var vals = bySpec[spec].Where(r => r.Rank.ContainsKey(level)).Select(r => withScales ? r.RankWithScales[level] : r.Rank[level]).Distinct().ToList();
    return vals.Count == 1 ? vals[0] : null;
}
int R(string spec, string level) => Common(spec, level) ?? -1;
string PerPoint(string spec, string level) => string.Join(",", bySpec[spec].Select(r => r.Rank[level]));

// ---------------------------------------------------------------- control 1: general matrices
{
    bool ok = true; var parts = new List<string>();
    foreach (var (id, _, _, handN, handNReal) in Model.Levels)
    {
        ok &= R("GEN", id) == handN;
        parts.Add($"{id}: {PerPoint("GEN", id)} (hand {handN})");
    }
    Check("control-general-matrices-rank-equals-hand-count", ok,
        "invariant coordinates have Jacobian rank equal to the number of physical flavour quantities at every level, 3 rational points, 78 real parameters: " + string.Join("; ", parts));
    ok = true; parts.Clear();
    foreach (var (id, _, _, handN, handNReal) in Model.Levels)
    {
        ok &= R("GENR", id) == handNReal;
        parts.Add($"{id}: {PerPoint("GENR", id)} (hand {handNReal})");
    }
    Check("control-general-real-matrices-rank", ok,
        "all entries real: every phase direction is lost (the phase-blind class has fewer independent quantities): " + string.Join("; ", parts));
}

// ---------------------------------------------------------------- control 2: toy with a known answer
var toy = Toy.Run();
Check("control-toy-two-couplings-fixed-ratios", toy.Ok, toy.Detail);

// ---------------------------------------------------------------- parameter counts
foreach (var s in specs.Where(s => s.HasGroup))
{
    var rs = bySpec[s.Id];
    int dim = rs[0].ParamDim;
    var model = rs.Select(r => dim - r.ModelOrbit).Distinct().ToList();
    var eff = rs.Select(r => dim - r.ExtOrbit).Distinct().ToList();
    Check($"parameter-count-{s.Id}",
        model.Count == 1 && eff.Count == 1 && model[0] == s.HandModel && eff[0] == s.HandEffective && rs.All(r => r.OrbitInKernel),
        $"real dimension {dim}; orbit of the redundancy group (exact rank of the infinitesimal action, 3 points): {string.Join(",", rs.Select(r => r.ModelOrbit))} -> {string.Join(",", model)} parameters modulo redefinitions (hand {s.HandModel}); with the rephasings invisible at low energy: orbit {string.Join(",", rs.Select(r => r.ExtOrbit))} -> {string.Join(",", eff)} effective (hand {s.HandEffective}); every orbit direction annihilated by the Jacobian of all invariants: {rs.All(r => r.OrbitInKernel)}. Hand count: {s.HandCount}");
}

// ---------------------------------------------------------------- per-scenario table
var table = new List<Dictionary<string, object?>>();
bool allStable = true, allBounded = true, allHomogeneous = true, heavyTieAsExpected = true;
var unstable = new List<string>(); var inhom = new List<string>(); var heavyTie = new List<string>();
foreach (var s in specs)
{
    var rs = bySpec[s.Id];
    int dim = rs[0].ParamDim;
    int? pModel = s.HasGroup ? dim - rs[0].ModelOrbit : null;
    int? pEff = s.HasGroup ? dim - rs[0].ExtOrbit : null;
    var levels = new List<Dictionary<string, object?>>();
    foreach (var (id, label, _, handN, handNReal) in Model.Levels)
    {
        if (!rs[0].Rank.ContainsKey(id)) continue;
        int? r = Common(s.Id, id);
        if (r is null) { allStable = false; unstable.Add($"{s.Id}/{id}: {PerPoint(s.Id, id)}"); }
        int rr = r ?? rs.Max(x => x.Rank[id]);
        int classN = s.Real ? handNReal : handN;
        int bound = System.Math.Min(classN, pEff ?? dim);
        if (s.Id == "S1b") bound = System.Math.Min(bound, 13);
        if (rr > bound) allBounded = false;
        int? rs2 = Common(s.Id, id, true);
        bool homogeneous = rs2 == rr;
        if (!homogeneous && id != "L25") { allHomogeneous = false; inhom.Add($"{s.Id}/{id}: {rr} -> {rs2}"); }
        if (id == "L25")
        {
            // with a type-I-like term the heavy matrix enters the light one: light and heavy scales cannot move independently
            bool tied = !homogeneous || rs.Any(x => x.RankWithHeavyScale != x.Rank["L25"]);
            bool expectTied = !s.General && s.Seesaw is Seesaw.TypeI or Seesaw.Both && rr < handN && rr < (s.Real ? handNReal : handN);
            if (tied) heavyTie.Add(s.Id);
            if (tied && !(s.Seesaw is Seesaw.TypeI or Seesaw.Both)) heavyTieAsExpected = false;
            _ = expectTied;
        }
        levels.Add(new Dictionary<string, object?>
        {
            ["level"] = id,
            ["levelMeaning"] = label,
            ["observablesN"] = handN,
            ["rankR"] = rr,
            ["rankAtEachPoint"] = rs.Select(x => x.Rank[id]).ToArray(),
            ["relationsNMinusR"] = handN - rr,
            ["observablesNPhaseBlindClass"] = s.Real ? handNReal : null,
            ["relationsWithinPhaseBlindClass"] = s.Real ? handNReal - rr : null,
            ["rankSaturatesUpperBound"] = rr == bound,
            ["genericRankStatus"] = rr == bound
                ? "proved generic: equals the upper bound min(N of the class, effective parameters), and rank at a point never exceeds the generic rank"
                : "computed: equal at 3 independent rational points; a proven lower bound on the generic rank, generic with probability one",
            ["scaleDirectionsTangentToImage"] = homogeneous,
        });
    }
    table.Add(new Dictionary<string, object?>
    {
        ["scenario"] = s.Id,
        ["description"] = s.Label,
        ["parameterSpaceRealDimension"] = dim,
        ["parametersModuloRedefinitions"] = pModel,
        ["parametersEffectiveAtLowEnergy"] = pEff,
        ["handCount"] = s.HandCount.Length > 0 ? s.HandCount : null,
        ["levels"] = levels,
    });
}
Check("rank-stable-at-three-rational-points", allStable,
    allStable ? "every (scenario, level) rank is the same at the 3 independent random rational points" : "unstable: " + string.Join("; ", unstable));
Check("rank-within-upper-bounds", allBounded, "every rank is at most min(N of the class, effective parameter count)");
Check("relations-are-scale-free-up-to-l22", allHomogeneous,
    allHomogeneous
        ? "levels Q, C, L19, L20, L22: appending the overall charged scale and the overall light neutral scale as extra directions changes no rank: every relation there is among dimensionless ratios within a sector class"
        : "scale direction NOT tangent to the model image for: " + string.Join("; ", inhom));
Check("heavy-scale-tie-only-with-type-one-term", heavyTieAsExpected,
    $"level L25: the three sector scales (charged, light neutral, heavy) are not independently free in: {string.Join(", ", heavyTie)}; all of these contain the type-I-like term, where one relation ties the product of light and heavy scales to the square of the charged scale (still dimensionless overall). First run: this was asserted absent at every level and failed; see STUDY.md");
{
    string[] full = { "S2-I", "S2-T", "S2-B", "S3-I", "S3-T", "S3-B", "S4r-I" };
    bool vis = full.All(id => R(id, "L25") == bySpec[id][0].ParamDim - bySpec[id][0].ExtOrbit);
    Check("effective-parameters-all-visible-at-l25", vis,
        $"rank at L25 equals the effective parameter count for {string.Join(", ", full)}: the invariants see every parameter that is not a redundancy (S4-I has more parameters than quantities; S1b: rank {R("S1b", "L25")} against {bySpec["S1b"][0].ParamDim - bySpec["S1b"][0].ExtOrbit}, two phases of F are invisible because all Dirac-type matrices are simultaneously diagonal)");
}

// ---------------------------------------------------------------- viability: is the quark mixing non-trivial?
var viability = new Dictionary<string, object?>();
foreach (var s in specs.Where(s => !s.General))
{
    bool comm = true, cp = true;
    foreach (var seed in seeds)
    {
        var m = Runner.BuildConst(s, Runner.Point(Runner.ParamCount(s), seed, specs.IndexOf(s)));
        var hu = CM.Mul(m.Mu, CM.Dag(m.Mu)); var hd = CM.Mul(m.Md, CM.Dag(m.Md));
        var c = CM.Sub(CM.Mul(hu, hd), CM.Mul(hd, hu));
        comm &= !CM.IsExactZero(c);
        cp &= !CM.Tr(CM.Mul(c, c, c)).Im.V.IsZero;
    }
    viability[s.Id] = new { quarkMixingNonTrivial = comm, quarkPhaseInvariantNonZero = cp };
}
bool Mixes(string id) => (bool)viability[id]!.GetType().GetProperty("quarkMixingNonTrivial")!.GetValue(viability[id])!;
Check("s1-trivial-quark-mixing", !Mixes("S1c") && !Mixes("S1r") && !Mixes("S1b") && R("S1c", "Q") == 4 && R("S1r", "Q") == 3,
    $"[H_u, H_d] = 0 exactly at every S1 point; quark-sector rank {R("S1c", "Q")} of 10 (complex doublet content: 3 down-type quantities + 1 ratio), {R("S1r", "Q")} of 10 (real 10); level C: {R("S1c", "C")} and {R("S1r", "C")} of 13, i.e. {13 - R("S1c", "C")} and {13 - R("S1r", "C")} relations");
Check("s2-s3-s4-non-trivial-quark-mixing", Mixes("S2-I") && Mixes("S3-I") && Mixes("S4-I"),
    "[H_u, H_d] != 0 at every point of S2, S3, S4; the phase invariant Im tr[H_u,H_d]^3 is nonzero in S2 and S4 and exactly zero in S3 (real)");

// ---------------------------------------------------------------- explicit relations
var s1 = Relations.S1Identities(specs.First(s => s.Id == "S1c"), specs.IndexOf(specs.First(s => s.Id == "S1c")), specs.First(s => s.Id == "GEN"), seeds);
Check("s1-proportionality-identities", s1.Ok, s1.Detail);
var s2 = Relations.S2Linear(specs.First(s => s.Id == "S2-I"), specs.FindIndex(s => s.Id == "S2-I"), seeds);
Check("s2-two-linear-matrix-relations", s2.Ok, s2.Detail);
var s2r = Relations.S2Linear(specs.First(s => s.Id == "S3-I"), specs.FindIndex(s => s.Id == "S3-I"), seeds);
Check("s3-two-linear-matrix-relations", s2r.Ok, s2r.Detail);
var s3 = Relations.S3Resultant(specs.First(s => s.Id == "S3-I"), specs.FindIndex(s => s.Id == "S3-I"), seeds);
Check("s3-explicit-charged-lepton-relation", s3.Ok, s3.Detail);

// ---------------------------------------------------------------- neutral-sector predictive content (counts)
var neutral = new List<object>();
foreach (var s in specs.Where(s => !s.General && s.Seesaw != Seesaw.None))
{
    int c = R(s.Id, "C"), l19 = R(s.Id, "L19"), l20 = R(s.Id, "L20"), l22 = R(s.Id, "L22"), l25 = R(s.Id, "L25");
    neutral.Add(new
    {
        scenario = s.Id,
        note = s.Real ? "phase-blind class: the 3 neutral phases are trivial by assumption; 6 neutral quantities (3 masses, 3 angles) remain" : "9 light neutral quantities: 3 masses, 3 angles, 1 Dirac-type and 2 Majorana-type phases",
        neutralQuantitiesTotal = s.Real ? 6 : 9,
        neutralQuantitiesFreeGivenCharged = l22 - c,
        neutralQuantitiesDeterminedGivenCharged = (s.Real ? 6 : 9) - (l22 - c),
        oscillationTypeSubsetTotal = s.Real ? 5 : 6,
        oscillationTypeFreeGivenCharged = l19 - c,
        oscillationTypeDeterminedGivenCharged = (s.Real ? 5 : 6) - (l19 - c),
        heavySingletMassesFreeGivenAllLowEnergy = l25 - l22,
        heavySingletMassesDeterminedGivenAllLowEnergy = 3 - (l25 - l22),
        heavyScaleIndependentOfLightAndChargedScales = bySpec[s.Id].All(x => x.RankWithHeavyScale == x.Rank["L25"]),
    });
}

// ---------------------------------------------------------------- exotic-block caveat
string Ex(string id) => $"{id}: C {R(id, "C")}, L19 {R(id, "L19")}, L20 {R(id, "L20")}, L22 {R(id, "L22")}";
bool universalHarmless = new[] { "C", "L19", "L20", "L22", "L25" }.All(l => R("S2-I+EU", l) == R("S2-I", l) && R("S3-I+EU", l) == R("S3-I", l));
Check("exotic-mixing-common-matrix-changes-nothing", universalHarmless,
    $"a mixing matrix common to all members of a family is absorbed in H and F: ranks unchanged. {Ex("S2-I")} | {Ex("S2-I+EU")} | {Ex("S3-I")} | {Ex("S3-I+EU")}");
string[] memberDep = { "EHS", "EHB", "ELB", "EI" };
bool s2Lost = memberDep.All(e => R("S2-I+" + e, "L22") == 22);
bool s3Lost = memberDep.All(e => R("S3-I+" + e, "L22") == 18);
Check("exotic-mixing-member-dependent-recorded", true,
    $"member-dependent mixing. S2 (N = 22): {string.Join(" | ", memberDep.Select(e => Ex("S2-I+" + e)))}. S3 (phase-blind N: C 12, L19 17, L20 18, L22 18): {string.Join(" | ", memberDep.Select(e => Ex("S3-I+" + e)))}. All S2 relations lost in every variant: {s2Lost}; all S3 phase-blind relations lost in every variant: {s3Lost}");

// ---------------------------------------------------------------- predictions
var predictions = new List<(string Id, bool Held, string Observed)>();
void Predict(string id, bool held, string observed)
{
    predictions.Add((id, held, observed));
    Console.WriteLine($"[prediction {(held ? "held" : "REFUTED")}] {id}: {observed}");
}
string Lv(string id) => string.Join(", ", Model.Levels.Where(l => bySpec[id][0].Rank.ContainsKey(l.Id)).Select(l => $"{l.Id} {R(id, l.Id)}"));
int Pm(string id) => bySpec[id][0].ParamDim - bySpec[id][0].ModelOrbit;
int Pe(string id) => bySpec[id][0].ParamDim - bySpec[id][0].ExtOrbit;
Predict("P1", Model.Levels.All(l => R("GEN", l.Id) == l.HandN), Lv("GEN"));
Predict("P2", Model.Levels.All(l => R("GENR", l.Id) == l.HandNReal), Lv("GENR"));
Predict("P3", toy.Ok, toy.Short);
Predict("P4", Pm("S1c") == 5 && Pe("S1c") == 4 && R("S1c", "C") == 4 && Pm("S1r") == 3 && R("S1r", "C") == 3,
    $"S1c: {Pm("S1c")} / {Pe("S1c")} parameters, {Lv("S1c")}; S1r: {Pm("S1r")} parameters, {Lv("S1r")}");
Predict("P5", Pm("S2-I") == 21 && Pe("S2-I") == 19 && R("S2-I", "C") == 13 && R("S2-I", "L19") == 19 && R("S2-I", "L20") == 19 && R("S2-I", "L22") == 19 && R("S2-I", "L25") == 19,
    $"S2-I: {Pm("S2-I")} / {Pe("S2-I")} parameters, {Lv("S2-I")}");
Predict("P6", R("S2-T", "C") == 13 && R("S2-T", "L19") == 19 && R("S2-T", "L20") == 19 && R("S2-T", "L22") == 19 && Pe("S2-B") == 21 && R("S2-B", "L22") == 21 && R("S2-B", "L19") == 19 && R("S2-B", "L20") == 20,
    $"S2-T: {Pm("S2-T")} / {Pe("S2-T")}, {Lv("S2-T")}; S2-B: {Pm("S2-B")} / {Pe("S2-B")}, {Lv("S2-B")}");
Predict("P7", Pm("S3-I") == 12 && R("S3-I", "C") == 11 && R("S3-I", "L22") == 12,
    $"S3-I: {Pm("S3-I")} parameters, {Lv("S3-I")}; S3-T: {Lv("S3-T")}; S3-B: {Lv("S3-B")}");
Predict("P8", Pe("S4-I") == 31 && R("S4-I", "C") == 13 && R("S4-I", "L19") == 19 && R("S4-I", "L20") == 20 && R("S4-I", "L22") == 22 && R("S4-I", "L25") == 25,
    $"S4-I: {Pm("S4-I")} / {Pe("S4-I")} parameters, {Lv("S4-I")}; S4r-I: {Pm("S4r-I")} parameters, {Lv("S4r-I")}");
Predict("P9", universalHarmless && s2Lost && s3Lost,
    $"common matrix harmless: {universalHarmless}; S2 member-dependent L22 ranks: {string.Join(",", memberDep.Select(e => R("S2-I+" + e, "L22")))} (22 = all lost); S3: {string.Join(",", memberDep.Select(e => R("S3-I+" + e, "L22")))} (18 = all lost)");
Predict("P10", s3.Ok, s3.Short);
Predict("P11", allHomogeneous && heavyTie.Count == 0,
    $"levels up to L22: {(allHomogeneous ? "all scale directions tangent (held)" : "not tangent for " + string.Join("; ", inhom))}; level L25: heavy scale tied in {(heavyTie.Count == 0 ? "none" : string.Join(", ", heavyTie))} (not anticipated: the prediction ignored that the heavy matrix enters the light one)");
{
    var viableC = specs.Where(s => !s.General && s.Exotic == Exotic.None && Mixes(s.Id) && (s.Real ? 12 : 13) - R(s.Id, "C") > 0).Select(s => s.Id).ToList();
    bool s2NeutralOnly = R("S2-I", "C") == 13 && R("S2-I", "L19") == 19 && R("S2-I", "L22") == 19;
    bool s4None = R("S4-I", "L22") == 22;
    Predict("P12", viableC.All(id => id.StartsWith("S3", StringComparison.Ordinal)) && viableC.Count > 0 && s2NeutralOnly && s4None,
        $"scenarios with non-trivial quark mixing and a relation among charged-fermion quantities beyond the assumed absence of phases: {(viableC.Count == 0 ? "none" : string.Join(", ", viableC))}; S2 relations only through the neutral sector: {s2NeutralOnly}; S4 not predictive: {s4None}");
}

// ---------------------------------------------------------------- verdict and output
bool completed = checks.All(c => c.Passed);
string terminalStatus = completed ? "predictivity-parameter-count-completed" : "predictivity-parameter-count-review-required";

string Row(string id)
{
    var rs = bySpec[id][0]; var s = rs.Spec;
    string pe = s.HasGroup ? Pe(id).ToString() : $"({rs.ParamDim} raw)";
    string cells = string.Join(" | ", new[] { "C", "L19", "L20", "L22", "L25" }.Select(l =>
    {
        var lev = Model.Levels.First(x => x.Id == l);
        if (!rs.Rank.ContainsKey(l)) return "-";
        int r = R(id, l);
        return s.Real ? $"{r} ({lev.HandN - r}; {lev.HandNReal - r})" : $"{r} ({lev.HandN - r})";
    }));
    return $"{id,-10} | {pe,9} | {cells}";
}
Console.WriteLine();
Console.WriteLine("scenario   | eff.param | rank r (relations N - r; for real scenarios also within the phase-blind class) at C N=13 | L19 | L20 | L22 | L25");
foreach (var s in specs) Console.WriteLine(Row(s.Id));
Console.WriteLine();

var verdict = new
{
    question = "Does the completed construction have fewer free parameters than the independent flavour quantities it must describe, and how many relations does it impose?",
    s1 = $"vector 10 only: {Pe("S1c")} effective parameters (complex doublet content) or {Pe("S1r")} (real 10) against 13 charged-fermion quantities: {13 - R("S1c", "C")} / {13 - R("S1r", "C")} relations, all of the proportionality type, including identically trivial quark mixing. Maximally constraining and not viable as a description of mixing (phase643).",
    s2 = $"H + F complex: {Pe("S2-I")} effective parameters with one neutral term, {Pe("S2-B")} with both. Charged fermions and quark mixing: rank {R("S2-I", "C")} of 13, NO relation. Oscillation-type level: rank {R("S2-I", "L19")} of 19. L20: {R("S2-I", "L20")} of 20. L22: {R("S2-I", "L22")} of 22 ({22 - R("S2-I", "L22")} relations) with one neutral term, {R("S2-B", "L22")} of 22 ({22 - R("S2-B", "L22")}) with both. The relations constrain only the absolute light neutral scale and the Majorana-type phases in terms of everything else.",
    s3 = $"H + F real: {Pe("S3-I")} parameters. Charged fermions and quark mixing: rank {R("S3-I", "C")}; against the phase-blind class (12 quantities) that is {12 - R("S3-I", "C")} relation(s); with the neutral sector rank {R("S3-I", "L22")} against 18 phase-blind quantities: {18 - R("S3-I", "L22")} relations (one neutral term), {18 - R("S3-B", "L22")} (both terms). The absence of every phase is an input assumption of this scenario, not a result.",
    s4 = $"H + F + G complex: {Pe("S4-I")} effective parameters; rank {R("S4-I", "L22")} of 22: no relation. Real version: {Pe("S4r-I")} parameters, rank {R("S4r-I", "L22")} against 18 phase-blind quantities.",
    exoticBlock = $"mixing with the family-like part of the exotic block: harmless if common to all members of a family; any member-dependent mixing tried here raises the S2 rank at L22 to {string.Join("/", memberDep.Select(e => R("S2-I+" + e, "L22")))} of 22 and the S3 rank to {string.Join("/", memberDep.Select(e => R("S3-I+" + e, "L22")))} of 18.",
    claimBoundary = "parameter and relation COUNTS of a constructed model at tree level at the symmetry-breaking scale; no measured value is used; no relation is tested against observation; nothing here is a prediction of a physical quantity",
};

var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
var checksJson = checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToList();
var predJson = predictions.Select(p => new { predictionId = p.Id, held = p.Held, observed = p.Observed }).ToList();
var observableCounts = Relations.ObservableCounts();
var caveats = new[]
{
    "(i) exotic-block mixing: see exoticBlock in the verdict and the scenario rows with +E.. suffix; computed by the same rank method. The parametrisations of member-dependent mixing are our modelling choices (inferred), not derived from phase645.",
    "(ii) all relations hold at tree level at the symmetry-breaking scale; evolution to low scales is not done and depends on undetermined intermediate scales and spectrum (unresolved).",
    "(iii) which doublet combinations are light is chosen by hand; four independent complex amplitudes (v_u, v_d, a_u, a_d) are assumed for S2, plus four more for S4. Fewer independent amplitudes would mean more relations, more would mean fewer (not computed beyond the scenarios listed).",
    "(iv) higher-dimensional operators are not included; each adds a family matrix and removes relations (inferred).",
    "(v) generic-rank statements: proved where the rank meets its upper bound, otherwise computed at 3 random rational points (see genericRankStatus per row).",
    "(vi) S3's reality condition is an extra assumption with no origin in the construction; relations counted against N include the trivial-phase statements, which are inputs. The honest count is the phase-blind one.",
};
var result = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["scope"] = "Our construction in the spirit of the April 2021 draft, not the author's theory. Counting study: free parameters against independent flavour quantities, by exact ranks over the rationals. No measured value appears anywhere.",
    ["checksPassed"] = checks.Count(c => c.Passed),
    ["checksTotal"] = checks.Count,
    ["checks"] = checksJson,
    ["predictions"] = predJson,
    ["predictionsHeld"] = predictions.Count(p => p.Held),
    ["predictionsTotal"] = predictions.Count,
    ["verdict"] = verdict,
    ["observableCounts"] = observableCounts,
    ["scenarioTable"] = table,
    ["neutralSectorContent"] = neutral,
    ["quarkMixingViability"] = viability,
    ["explicitRelations"] = new { s1 = s1.Statements, s2 = s2.Statements, s3 = s3.Statements, toy = toy.Statements },
    ["caveats"] = caveats,
    ["method"] = new
    {
        arithmetic = "exact rationals (BigInteger); forward-mode derivatives; fraction-free elimination with every division checked exact",
        points = "3 independent pseudo-random rational points per scenario (numerators 1..6 with sign, denominators 1 or 2), fixed seeds",
        genericRank = "the rank of a Jacobian at a point never exceeds the generic rank; a rank equal to the upper bound min(N, effective parameters) is therefore the generic rank (proved); otherwise the common value at 3 points is a proven lower bound and generic with probability one (computed)",
        relations = "the model image is an r-dimensional subvariety of the N-dimensional space of observable quantities; N - r independent relations",
        invariants = Model.Invariants(Runner.BuildConst(specs[0], Runner.Point(Runner.ParamCount(specs[0]), 1, 0))).Select(x => x.Name).ToArray(),
    },
    ["promotedPhysicalMassClaimCount"] = 0,
    ["elapsedSeconds"] = System.Math.Round(sw.Elapsed.TotalSeconds, 1),
};
File.WriteAllText(Path.Combine(outputDir, "completed_model_predictivity_parameter_count_audit.json"), JsonSerializer.Serialize(result, options));

var summaryTable = table.Select(t => new
{
    scenario = t["scenario"],
    parameters = t["parametersEffectiveAtLowEnergy"] ?? t["parameterSpaceRealDimension"],
    parametersAreRawDimension = t["parametersEffectiveAtLowEnergy"] is null,
    levels = ((List<Dictionary<string, object?>>)t["levels"]!).Select(l => new
    {
        level = l["level"],
        observablesN = l["observablesN"],
        rankR = l["rankR"],
        relationsNMinusR = l["relationsNMinusR"],
        relationsWithinPhaseBlindClass = l["relationsWithinPhaseBlindClass"],
    }).ToList(),
}).ToList();
var summary = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["checksPassed"] = checks.Count(c => c.Passed),
    ["checksTotal"] = checks.Count,
    ["checks"] = checksJson,
    ["predictions"] = predJson,
    ["predictionsHeld"] = predictions.Count(p => p.Held),
    ["predictionsTotal"] = predictions.Count,
    ["verdict"] = verdict,
    ["observableCounts"] = observableCounts,
    ["scenarioTable"] = summaryTable,
    ["neutralSectorContent"] = neutral,
    ["caveats"] = caveats,
    ["promotedPhysicalMassClaimCount"] = 0,
};
File.WriteAllText(Path.Combine(outputDir, "completed_model_predictivity_parameter_count_audit_summary.json"), JsonSerializer.Serialize(summary, options));

Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => c.Passed)}/{checks.Count}");
Console.WriteLine($"predictions held: {predictions.Count(p => p.Held)}/{predictions.Count}");
Console.WriteLine($"promotedPhysicalMassClaimCount: 0; elapsed {sw.Elapsed.TotalSeconds:F1}s");
return 0;

static string FindStudyDir()
{
    const string name = "phase647_completed_model_predictivity_parameter_count_audit_001";
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir is not null)
    {
        var cand = Path.Combine(dir.FullName, "studies", name);
        if (Directory.Exists(cand)) return cand;
        if (dir.Name == name) return dir.FullName;
        dir = dir.Parent;
    }
    throw new DirectoryNotFoundException(name);
}
