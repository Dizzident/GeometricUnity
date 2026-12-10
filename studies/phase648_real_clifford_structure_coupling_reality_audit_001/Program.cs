using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using Phase633;
using Phase647;
using Phase648;

// Phase648: does the REAL Clifford structure of the draft force the family coupling matrices to be real?
// OUR construction in the spirit of the April 2021 draft; not the author's theory.
// Exact arithmetic only (signed permutations, integers, rationals, Gaussian integers). Counting / structure only.

const string PhaseId = "phase648-real-clifford-structure-coupling-reality-audit";
var sw = Stopwatch.StartNew();
string studyDir = FindStudyDir();
string outputDir = Path.Combine(studyDir, "output");
Directory.CreateDirectory(outputDir);

var log = new Log();
void Check(string id, bool passed, string detail) => log.Check(id, passed, detail);

// ---------------------------------------------------------------- items 1-3, 7 (structure), toy control
try
{
    RealStructure.Run(log);
    Console.WriteLine($"-- real structure: {sw.Elapsed.TotalSeconds:F1}s");
    Vacuum.Run(log);
    Console.WriteLine($"-- vacuum: {sw.Elapsed.TotalSeconds:F1}s");
}
catch (Exception ex)
{
    Console.WriteLine($"INTERNAL FAILURE: {ex}");
    return 1;
}

// ---------------------------------------------------------------- items 5-8: scenarios through the phase647 rank engine
int[] seeds = { 1, 2, 3 };          // the phase647 points (linked controls)
int[] seeds5 = { 1, 2, 3, 4, 5 };   // this study's scenarios: generic rank = maximum, required at >= 3 points, every deficient point explained
var linked = new (Spec Spec, int Salt, int Model, int Eff, int[] Ranks)[]
{
    (new Spec("S2-I", "phase647 S2: H + F complex, type-I-like term", Seesaw: Seesaw.TypeI), 5, 21, 19, new[] { 13, 19, 19, 19, 19 }),
    (new Spec("S3-I", "phase647 S3: H + F real, real vacuum values", Real: true, Seesaw: Seesaw.TypeI), 8, 12, 12, new[] { 11, 12, 12, 12, 12 }),
    (new Spec("S4-I", "phase647 S4: H + F + G complex", HasG: true, Seesaw: Seesaw.TypeI), 11, 33, 31, new[] { 13, 19, 20, 22, 25 }),
    (new Spec("S4r-I", "phase647 S4 all real", Real: true, HasG: true, Seesaw: Seesaw.TypeI), 12, 18, 18, new[] { 12, 17, 18, 18, 18 }),
};
var opts = new (Opt Opt, int Salt)[]
{
    (new Opt("S-real", "what the real structure gives with the field content of phase643/647: H, F free complex symmetric (two real invariants per entry), vacuum amplitudes complex", "real structure alone",
        HandModel: 21, HandEffective: 19, Hand: "identical to S2-I: 3 + 12 + 1 + 2 + 1"), 5),
    (new Opt("S-real-1", "the same with a single real one-form, as in the draft: v_d = conj(v_u)", "real structure alone, real one-form not doubled", TenReal: true,
        HandModel: 20, HandEffective: 18, Hand: "S2-I minus |v_d / v_u|: 32 - 9 (family) - 1 (real rescaling of H) - 2 (rescaling of F) = 20; gauge phase and phase of v_R invisible: 18"), 21),
    (new Opt("S-real-2", "two real one-forms and nothing else: each has its own free complex symmetric family matrix (H1, H2); S-real is the sublocus H2 = i H1", "real structure alone, without the extra phase symmetry that locks the two one-forms into one complex one-form", TenReal: true, SecondH: true,
        HandModel: 31, HandEffective: 29, Hand: "36 (H1, H2, F) + 4 (w1, w2) + 4 (a_u, a_d) + 2 (v_R) = 46; - 9 (family) - 4 (real mixing of the two one-forms) - 2 (rescaling of F) = 31; gauge phase and phase of v_R: 29"), 30),
    (new Opt("S-CP", "reflection (CP-type) symmetry imposed and unbroken by the vacuum: H, F real, amplitudes real", "ADDED discrete symmetry", CoupReal: true, VevReal: true,
        HandModel: 12, HandEffective: 12, Hand: "identical to S3-I"), 8),
    (new Opt("S-CP-1", "S-CP with a single real one-form (v_u = v_d)", "ADDED discrete symmetry, real one-form not doubled", CoupReal: true, TenReal: true, VevReal: true,
        HandModel: 11, HandEffective: 11, Hand: "3 (H diagonal) + 6 (F) + a_u/w + a_d/w + r_R = 11"), 22),
    (new Opt("S-CP-2", "reflection symmetry unbroken, two real one-forms of OPPOSITE reflection type with independent real family matrices: M_u = X - Y + a_u F, M_d = X + Y + a_d F; S-CP is the sublocus where Y is a multiple of X", "ADDED discrete symmetry, without the locking of the two one-forms", CoupReal: true, TenReal: true, VevReal: true, SecondH: true, SecondOpposite: true,
        HandModel: 17, HandEffective: 17, Hand: "18 (three real symmetric matrices) + 5 amplitudes - 3 (family) - 3 (rescalings) = 17"), 31),
    (new Opt("S-CPv", "reflection-symmetric couplings (H, F real), complex vacuum amplitudes (symmetry broken by the vacuum)", "ADDED discrete symmetry, spontaneously broken", CoupReal: true,
        HandModel: 17, HandEffective: 14, Hand: "3 + 6 + |v_d/v_u| + a_u/v_u (2) + a_d/v_d (2) + |r_R| - 1 (F rescaling) = 14"), 23),
    (new Opt("S-CPv-1", "S-CPv with a single real one-form", "ADDED discrete symmetry, spontaneously broken", CoupReal: true, TenReal: true,
        HandModel: 15, HandEffective: 13, Hand: "3 + 6 + a_u/w (2) + a_d w (2) + |r_R| - 1 = 13"), 24),
    (new Opt("S-K", "illustrative mixed case: orientation-free couplings (real h, f) with general kinetic mixing; canonical basis H = A^T A, F = A^T D A (A complex, D real diagonal)", "not a consistent principle (see the kinetic check); shown for comparison", Kin: true,
        HandModel: 19, HandEffective: 17, Hand: "S2-I (34 raw, orbit 15) with three real conditions on (H, F) (real generalised eigenvalues) and with the rescaling of F reduced from complex to real: 31 raw, orbit 14: 17. (The value 16 written before the run forgot the lost phase of the F rescaling.)"), 25),
    (new Opt("S-real+G", "S-real with the three-form coupling: G free complex antisymmetric", "real structure alone", HasG: true,
        HandModel: 33, HandEffective: 31, Hand: "identical to S4-I"), 11),
    (new Opt("S-real-1+G", "S-real-1 with G complex", "real structure alone, real one-form not doubled", TenReal: true, HasG: true,
        HandModel: 32, HandEffective: 30, Hand: "S4-I minus |v_d / v_u|"), 26),
    (new Opt("S-CP+G", "S-CP with G real", "ADDED discrete symmetry", CoupReal: true, VevReal: true, HasG: true,
        HandModel: 18, HandEffective: 18, Hand: "identical to S4r-I"), 12),
    (new Opt("S-CP-1+G", "S-CP-1 with G real", "ADDED discrete symmetry, real one-form not doubled", CoupReal: true, TenReal: true, VevReal: true, HasG: true,
        HandModel: 17, HandEffective: 17, Hand: "S4r-I minus v_d / v_u"), 27),
    (new Opt("S-CPv+G", "S-CPv with G real and complex three-form amplitudes", "ADDED discrete symmetry, spontaneously broken", CoupReal: true, HasG: true,
        HandModel: 27, HandEffective: 24, Hand: "12 + 3 + 18 - 3 (family) - 3 (rescalings) = 27; three invisible phases: 24"), 28),
    (new Opt("S-H+G", "Hermitian pattern: H, F real, G imaginary, all amplitudes real (the standard pattern of a Hermiticity-type condition)", "NOT derived from anything in this study; for comparison only", CoupReal: true, VevReal: true, HasG: true, GImag: true,
        HandModel: 18, HandEffective: 18, Hand: "12 + 3 + 9 - 3 - 3 = 18"), 29),
};

var linkedRes = new ConcurrentBag<RunResult>();
var optRes = new ConcurrentBag<GResult>();
var jobs = new List<Action>();
foreach (var l in linked) foreach (int seed in seeds) { var ll = l; int sd = seed; jobs.Add(() => linkedRes.Add(Runner.Run(ll.Spec, sd, ll.Salt))); }
foreach (var o in opts) foreach (int seed in seeds5) { var oo = o; int sd = seed; jobs.Add(() => optRes.Add(Scen.Run(oo.Opt, sd, oo.Salt))); }
try
{
    Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, j => j());
}
catch (Exception ex)
{
    Console.WriteLine($"INTERNAL FAILURE: {ex}");
    return 1;
}
Console.WriteLine($"-- rank runs: {sw.Elapsed.TotalSeconds:F1}s");
string[] lv = { "C", "L19", "L20", "L22", "L25" };
var byLinked = linked.ToDictionary(l => l.Spec.Id, l => linkedRes.Where(r => r.Spec.Id == l.Spec.Id).OrderBy(r => r.Seed).ToList());
var byOpt = opts.ToDictionary(o => o.Opt.Id, o => optRes.Where(r => r.Opt.Id == o.Opt.Id).OrderBy(r => r.Seed).ToList());
int R(string id, string level) => byOpt[id].Max(r => r.Rank[level]);
// a point is special when the up-type and down-type hermitian squares commute there (trivial mixing): exact test
bool SpecialPoint(Opt o, int salt, int seed)
{
    var m = Scen.BuildConst(o, Scen.Point(o, seed, salt));
    var hu = CM.Mul(m.Mu, CM.Dag(m.Mu)); var hd = CM.Mul(m.Md, CM.Dag(m.Md));
    return CM.IsExactZero(CM.Sub(CM.Mul(hu, hd), CM.Mul(hd, hu)));
}
int Pm(string id) => byOpt[id][0].ParamDim - byOpt[id][0].ModelOrbit;
int Pe(string id) => byOpt[id][0].ParamDim - byOpt[id][0].ExtOrbit;
int NGen(string level) => Model.Levels.First(x => x.Id == level).HandN;
int NReal(string level) => Model.Levels.First(x => x.Id == level).HandNReal;

// controls: phase647 rows through the linked engine
{
    bool ok = true; var parts = new List<string>();
    foreach (var l in linked)
    {
        var rs = byLinked[l.Spec.Id];
        int dim = rs[0].ParamDim;
        bool rowOk = rs.All(r => dim - r.ModelOrbit == l.Model && dim - r.ExtOrbit == l.Eff && r.OrbitInKernel && lv.Select((x, i) => r.Rank[x] == l.Ranks[i]).All(b => b));
        ok &= rowOk;
        parts.Add($"{l.Spec.Id}: {dim - rs[0].ModelOrbit} / {dim - rs[0].ExtOrbit} parameters, ranks {string.Join(",", lv.Select(x => string.Join("|", rs.Select(r => r.Rank[x]).Distinct())))}");
    }
    Check("control-phase647-rows-reproduced-through-linked-engine", ok,
        "phase647's scenarios run through the linked Engine/Model at its own points (3 rational points each); expected from phase647: S2-I 21/19, 13,19,19,19,19; S3-I 12/12, 11,12,12,12,12; S4-I 33/31, 13,19,20,22,25; S4r-I 18/18, 12,17,18,18,18. Obtained: " + string.Join("; ", parts));
}
// the generalised runner of this study against the linked one
{
    bool ok = true; var parts = new List<string>();
    foreach (var (mine, theirs) in new[] { ("S-real", "S2-I"), ("S-CP", "S3-I"), ("S-real+G", "S4-I"), ("S-CP+G", "S4r-I") })
    {
        var a = byOpt[mine]; var b = byLinked[theirs];
        var o = opts.First(x => x.Opt.Id == mine); var l = linked.First(x => x.Spec.Id == theirs);
        bool same;
        bool same3 = b.Count == seeds.Length && a.Count == seeds5.Length;
        same = same3;
        for (int i = 0; i < b.Count && same; i++)
        {
            same &= a[i].ParamDim == b[i].ParamDim && a[i].ModelOrbit == b[i].ModelOrbit && a[i].ExtOrbit == b[i].ExtOrbit;
            foreach (var kv in a[i].Rank) same &= b[i].Rank[kv.Key] == kv.Value;
            same &= a[i].PointShift == 0;
            var v = Runner.Point(a[i].ParamDim, a[i].Seed, o.Salt);
            var m1 = Scen.BuildConst(o.Opt, v); var m2 = Runner.BuildConst(l.Spec, v);
            same &= CM.IsExactZero(CM.Sub(m1.Mu, m2.Mu)) && CM.IsExactZero(CM.Sub(m1.Md, m2.Md)) && CM.IsExactZero(CM.Sub(m1.Me, m2.Me))
                 && CM.IsExactZero(CM.Sub(m1.Mnu!, m2.Mnu!)) && CM.IsExactZero(CM.Sub(m1.MR!, m2.MR!));
        }
        ok &= same;
        parts.Add($"{mine} = {theirs}: {same}");
    }
    Check("control-generalised-runner-equals-linked-runner", ok,
        "this study's scenario runner (needed for the constrained variants) against phase647's own runner at identical points: same sector matrices, same parameter dimension, same orbit ranks, same Jacobian ranks at all six levels and all 3 points: " + string.Join("; ", parts));
}

// parameter counts and the scenario table
var table = new List<Dictionary<string, object?>>();
bool stable = true, bounded = true, scaleFree = true;
var unstable = new List<string>();
foreach (var (o, _) in opts)
{
    var rs = byOpt[o.Id];
    int dim = rs[0].ParamDim;
    var model = rs.Select(r => dim - r.ModelOrbit).Distinct().ToList();
    var eff = rs.Select(r => dim - r.ExtOrbit).Distinct().ToList();
    Check($"parameter-count-{o.Id}",
        model.Count == 1 && eff.Count == 1 && model[0] == o.HandModel && eff[0] == o.HandEffective && rs.All(r => r.OrbitInKernel && r.FamilyPreserved),
        $"real dimension {dim}; orbit rank of family rotation + rescalings (5 points): {string.Join(",", rs.Select(r => r.ModelOrbit))} -> {string.Join(",", model)} parameters modulo redefinitions (hand {o.HandModel}); with the invisible rephasings: orbit {string.Join(",", rs.Select(r => r.ExtOrbit))} -> {string.Join(",", eff)} effective (hand {o.HandEffective}); redundancy stays inside the scenario: {rs.All(r => r.FamilyPreserved)}; every orbit direction annihilated by the Jacobian of all invariants: {rs.All(r => r.OrbitInKernel)}. Hand count: {o.Hand}");
    var levels = new List<Dictionary<string, object?>>();
    foreach (string id in lv)
    {
        int r = R(o.Id, id);
        var deficient = rs.Where(x => x.Rank[id] != r).ToList();
        if (deficient.Count > 0)
        {
            bool explained = deficient.All(x => SpecialPoint(o, opts.First(q => q.Opt.Id == o.Id).Salt, x.Seed));
            string note = $"{o.Id}/{id}: ranks {string.Join(",", rs.Select(x => x.Rank[id]))}; deficient seed(s) {string.Join(",", deficient.Select(x => x.Seed))}: {(explained ? "special point, [H_u, H_d] = 0 exactly there (M_u proportional to M_d)" : "UNEXPLAINED")}";
            unstable.Add(note);
            if (!explained || rs.Count - deficient.Count < 3) stable = false;
        }
        int nGen = NGen(id), nReal = NReal(id);
        // the amplitude of the heavy matrix does not enter the charged sector: one parameter fewer at level C
        int bound = System.Math.Min(o.PhaseBlind ? nReal : nGen, id == "C" ? eff[0] - 1 : eff[0]);
        if (r > bound) bounded = false;
        if (id != "L25" && rs.Any(x => x.Rank[id] == r && x.RankWithScales[id] != r)) scaleFree = false;
        levels.Add(new Dictionary<string, object?>
        {
            ["level"] = id,
            ["observablesN"] = nGen,
            ["rankR"] = r,
            ["rankAtEachPoint"] = rs.Select(x => x.Rank[id]).ToArray(),
            ["relationsNMinusR"] = nGen - r,
            ["observablesNPhaseBlindClass"] = o.PhaseBlind ? nReal : null,
            ["relationsWithinPhaseBlindClass"] = o.PhaseBlind ? nReal - r : null,
            ["rankSaturatesUpperBound"] = r == bound,
            ["genericRankStatus"] = r == bound ? "proved generic (equals the upper bound)" : "computed: the maximum over 5 independent rational points, attained at >= 3 (proven lower bound, generic with probability one)",
        });
    }
    table.Add(new Dictionary<string, object?>
    {
        ["scenario"] = o.Id, ["description"] = o.Label, ["origin"] = o.Origin,
        ["parameterSpaceRealDimension"] = dim, ["parametersModuloRedefinitions"] = model[0], ["parametersEffectiveAtLowEnergy"] = eff[0],
        ["handCount"] = o.Hand, ["levels"] = levels,
    });
}
{
    var shifted = optRes.Where(r => r.PointShift != 0).OrderBy(r => r.Opt.Id).ThenBy(r => r.Seed).Select(r => $"{r.Opt.Id} seed {r.Seed} (salt shifted {r.PointShift} time(s))").ToList();
    log.Tables["specialPointsReplaced"] = shifted;
    Check("special-points-recorded", optRes.All(r => r.PointShift <= 1),
        "a random rational point where the heavy matrix v_R F is exactly singular has no type-I-like term (the first execution of this study stopped there with a division by zero); such a point is replaced by the next one of the same generator and listed, not silently dropped: " + (shifted.Count == 0 ? "none" : string.Join("; ", shifted)));
}
log.Tables["deficientPoints"] = unstable;
Check("generic-rank-attained-at-three-or-more-points", stable,
    "5 independent random rational points per scenario; the generic rank is the maximum, attained at >= 3 points in every (scenario, level); every deficient point is listed and must be an identified special point: " + (unstable.Count == 0 ? "no deficient point" : string.Join("; ", unstable)));
Check("rank-within-upper-bounds", bounded, "every rank is at most min(N of the class, effective parameter count)");
Check("relations-are-scale-free-up-to-l22", scaleFree, "appending the overall charged scale and the overall light neutral scale as extra directions changes no rank at C, L19, L20, L22: every relation counted there is among dimensionless ratios");

// item 5: where S-real sits
bool realStructureFree = new[] { 1, 3, 5 }.All(k => log.I($"realInvariants{k}") == 2 && log.I($"familyRankDirect{k}") == log.I($"familyEntries{k}") && log.I($"familyRankDual{k}") == log.I($"familyEntries{k}"));
bool sRealIsS2 = realStructureFree && Pm("S-real") == 21 && Pe("S-real") == 19 && lv.Select((x, i) => R("S-real", x) == linked[0].Ranks[i]).All(b => b);
Check("s-real-coincides-with-s2", sRealIsS2,
    $"the real structure leaves two real invariants per family entry and per form degree ({realStructureFree}), i.e. free complex symmetric H and F: with the field content of phase643/647 the parameter set of S-real IS that of S2. {Pm("S-real")} / {Pe("S-real")} parameters; ranks C {R("S-real", "C")} of 13, L19 {R("S-real", "L19")}, L20 {R("S-real", "L20")}, L22 {R("S-real", "L22")}, L25 {R("S-real", "L25")}: no relation among charged-fermion quantities; {22 - R("S-real", "L22")} relations at L22, all in the neutral sector. S3's reality condition is NOT a consequence of the real structure");
bool sCpIsS3 = Pe("S-CP") == 12 && lv.Select((x, i) => R("S-CP", x) == linked[1].Ranks[i]).All(b => b);
Check("s-cp-coincides-with-s3", sCpIsS3,
    $"with the reflection symmetry imposed and unbroken: {Pe("S-CP")} parameters; ranks C {R("S-CP", "C")} (phase-blind N = 12: {12 - R("S-CP", "C")} relation), L22 {R("S-CP", "L22")} (phase-blind N = 18: {18 - R("S-CP", "L22")} relations) = S3 exactly. The condition that S3 put in by hand is equivalent to this added discrete symmetry together with a vacuum that respects it");

// item 6: explicit relations
{
    var oCp = opts.First(x => x.Opt.Id == "S-CP"); var oCp1 = opts.First(x => x.Opt.Id == "S-CP-1"); var oReal = opts.First(x => x.Opt.Id == "S-real"); var oCpv = opts.First(x => x.Opt.Id == "S-CPv");
    bool vanish = true, vanish1 = true, extra1 = true, extraNotOnCp = true, nonVacuous = true, realMats = true, complexElsewhere = true;
    int extra1Defined = 0, extraCpGeneric = 0;
    var notes = new List<string>();
    var pts = seeds5.Select(s => Scen.Point(oCp.Opt, s, oCp.Salt)).ToList();
    var built = pts.Select(v => Scen.BuildConst(oCp.Opt, v)).ToList();
    for (int i = 0; i < built.Count; i++)
    {
        var mu = Scen.RealPart(built[i].Mu, out bool r1); var md = Scen.RealPart(built[i].Md, out bool r2); var me = Scen.RealPart(built[i].Me, out bool r3);
        realMats &= r1 && r2 && r3;
        var res = Scen.Resultant(mu, md, me);
        if (res is null) notes.Add($"S-CP seed {seeds5[i]}: tr M_d = 0, resultant form not defined"); else vanish &= res.Value.IsZero;
        // parameter order of S-CP: H (6), F (6), v_u, v_d, a_u, a_d, v_R
        bool equalAmplitudes = (pts[i][12] - pts[i][13]).IsZero;
        var rel0 = Scen.SingleFormRelations(mu, md, me);
        if (rel0 is null) notes.Add($"S-CP seed {seeds5[i]}: t_u = t_d, alpha not fixed by the traces");
        else if (equalAmplitudes) { notes.Add($"S-CP seed {seeds5[i]}: v_u = v_d at this point, so it lies on S-CP-1 (single-form relations vanish: {rel0.Value.Quad.IsZero && rel0.Value.Cub.IsZero})"); extraNotOnCp &= rel0.Value.Quad.IsZero && rel0.Value.Cub.IsZero; }
        else { extraCpGeneric++; extraNotOnCp &= !rel0.Value.Quad.IsZero && !rel0.Value.Cub.IsZero; }
        var md2 = Scen.RealPart(built[(i + 1) % built.Count].Md, out _); var me2 = Scen.RealPart(built[(i + 2) % built.Count].Me, out _);
        var resMixed = Scen.Resultant(mu, md2, me2);
        if (resMixed is not null) nonVacuous &= !resMixed.Value.IsZero;
        var v1 = Scen.Point(oCp1.Opt, seeds5[i], oCp1.Salt);
        // parameter order of S-CP-1: H (6), F (6), w, a_u, a_d, v_R
        bool equalFive = (v1[13] - v1[14]).IsZero;
        var m1 = Scen.BuildConst(oCp1.Opt, v1);
        var mu1 = Scen.RealPart(m1.Mu, out bool s1); var md1 = Scen.RealPart(m1.Md, out bool s2); var me1 = Scen.RealPart(m1.Me, out bool s3);
        realMats &= s1 && s2 && s3;
        var res1 = Scen.Resultant(mu1, md1, me1);
        if (res1 is null) notes.Add($"S-CP-1 seed {seeds5[i]}: tr M_d = 0"); else vanish1 &= res1.Value.IsZero;
        var rel1 = Scen.SingleFormRelations(mu1, md1, me1);
        if (rel1 is null) notes.Add($"S-CP-1 seed {seeds5[i]}: t_u = t_d, alpha not fixed by the traces (a_u = a_d at this point, i.e. M_u = M_d: {equalFive})");
        else { extra1Defined++; extra1 &= rel1.Value.Quad.IsZero && rel1.Value.Cub.IsZero; }
        Scen.RealPart(Scen.BuildConst(oReal.Opt, Scen.Point(oReal.Opt, seeds5[i], oReal.Salt)).Mu, out bool cr);
        Scen.RealPart(Scen.BuildConst(oCpv.Opt, Scen.Point(oCpv.Opt, seeds5[i], oCpv.Salt)).Mu, out bool cv);
        complexElsewhere &= !cr && !cv;
    }
    var linkedRel = Relations.S3Resultant(linked[1].Spec, linked[1].Salt, seeds);
    log.Tables["explicitRelations"] = new
    {
        appliesTo = "S-CP and S-CP-1 only (reflection symmetry imposed and unbroken). S-real, S-real-1 and S-CPv impose NO relation among charged-fermion quantities; S-CPv-1 imposes one (by count; its explicit form, which involves the mixing phase, is not derived here)",
        kind = "a relation among the nine charged-fermion masses and the quark mixing quantities (the mixing phase being trivial in this class), at tree level at the symmetry-breaking scale; it involves the unobservable signs of the nine real eigenvalues and holds for one sign assignment. Nothing here is evaluated on data",
        sCp = linkedRel.Statements,
        sCpSingleOneForm = new[]
        {
            "M_e = alpha M_u + (1 - alpha) M_d with alpha = (t_e - t_d) / (t_u - t_d)",
            "q(alpha) = s_uu alpha^2 + 2 s_ud alpha (1 - alpha) + s_dd (1 - alpha)^2 - s_ee = 0",
            "c(alpha) = c_uuu alpha^3 + 3 c_uud alpha^2 (1 - alpha) + 3 c_udd alpha (1 - alpha)^2 + c_ddd (1 - alpha)^3 - c_eee = 0",
            "two relations (the resultant relation of S-CP is a consequence)",
        },
        specialPoints = notes,
    };
    Check("explicit-charged-fermion-relation-on-s-cp", vanish && vanish1 && extra1 && extra1Defined >= 3 && extraNotOnCp && extraCpGeneric >= 3 && nonVacuous && realMats && complexElsewhere && linkedRel.Ok,
        $"phase647's resultant relation (signed traces; Resultant_alpha(q, c) = 0): vanishes exactly at the 5 rational S-CP points ({vanish}) and at the 5 S-CP-1 points ({vanish1}); is nonzero for unrelated real symmetric matrices ({nonVacuous}); phase647's own check through the linked code: {linkedRel.Ok}. With a single real one-form the two sharper relations q(alpha) = c(alpha) = 0 at alpha = (t_e - t_d)/(t_u - t_d) hold exactly ({extra1}, at {extra1Defined} of 5 points where alpha is defined) and are nonzero at the {extraCpGeneric} S-CP points with v_u != v_d ({extraNotOnCp}). Special points, listed not dropped: {(notes.Count == 0 ? "none" : string.Join("; ", notes))}. On S-real and S-CPv the sector matrices are complex ({complexElsewhere}) and no charged-fermion relation exists (rank 13 of 13)");
}

// ---------------------------------------------------------------- predictions
var predictions = new List<(string Id, bool Held, string Observed)>();
void Predict(string id, bool held, string observed)
{
    predictions.Add((id, held, observed));
    Console.WriteLine($"[prediction {(held ? "held" : "REFUTED")}] {id}: {observed}");
}
bool Passed(string id) => log.Checks.Single(c => c.Id == id).Passed;
string Lv(string id) => string.Join(", ", lv.Select(x => $"{x} {R(id, x)}"));
bool Ranks(string id, params int[] r) => lv.Select((x, i) => R(id, x) == r[i]).All(b => b);
Predict("P1", Passed("complex-structure-is-the-tangent-volume-element") && Passed("commutant-dimensions-on-real-half-spinor"), "J = tangent volume element; commutants 1 / 2 / 512 / 8; no equivariant antilinear map");
Predict("P2", Passed("invariant-bilinear-forms-on-real-half-spinor"), "no invariant bilinear; so(6,4)-invariant: 8 = antisymmetric C gamma^mu + symmetric C gamma^mu J");
Predict("P3", Passed("lorentz-scalar-bilinears-count") && Passed("lorentz-scalar-bilinears-are-the-odd-normal-monomials") && Passed("two-real-trilinear-invariants-per-form-degree") && Passed("j-twist-equals-hodge-dual-coupling"),
    $"Lorentz-scalar bilinears {log.I("lorentzScalarBilinears")}; real trilinear invariants k = 1, 3, 5: {log.I("realInvariants1")}, {log.I("realInvariants3")}, {log.I("realInvariants5")}");
Predict("P4", Passed("form-field-endomorphisms"), "End = 1, 1, 2");
Predict("P5", Passed("family-entries-real-or-complex"), $"direct ranks {log.I("familyRankDirect1")}/{log.I("familyRankDirect3")}/{log.I("familyRankDirect5")}, dual ranks {log.I("familyRankDual1")}/{log.I("familyRankDual3")}/{log.I("familyRankDual5")}");
Predict("P6", Passed("orientation-free-kinetic-structures-cannot-carry-three-families"), $"all blocks are exact multiples of C gamma^mu, so every orientation-free kinetic family matrix is real antisymmetric 3x3: matrix rank at most 2, as predicted. (The SPAN of the eight structures in the space of antisymmetric matrices has dimension {log.I("kineticOrientationFreeRank")}: all three antisymmetric entries are reachable.)");
Predict("P7", Passed("reflection-elements-are-antilinear-and-select-one-invariant"), $"{log.I("reflectionsSquarePlus")} reflections square to +1; B_I odd / B_I J even (relative to the tensor reflection)");
Predict("P8", Passed("vacuum-phases-removable-and-physical") && Passed("five-form-neutral-doublet-directions-are-massive-at-the-stable-point") && Passed("induced-doublet-phase-follows-the-orientation-type-of-the-source"),
    $"physical phases {log.I("physicalPhasesTwoOneForms")} (two one-forms) / {log.I("physicalPhasesOneOneForm")} (one); doublet block positive: {log.B("fiveFormDoubletBlockPositive")}; Re-source real: {log.B("sourceRealPartReal")}; Im-source imaginary: {log.B("sourceImaginaryPartImaginary")}");
Predict("P9", sRealIsS2 && Pm("S-real-1") == 20 && Pe("S-real-1") == 18 && Ranks("S-real-1", 13, 18, 18, 18, 18),
    $"S-real: {Pm("S-real")}/{Pe("S-real")}, {Lv("S-real")}; S-real-1: {Pm("S-real-1")}/{Pe("S-real-1")}, {Lv("S-real-1")}");
Predict("P10", sCpIsS3 && Pe("S-CP-1") == 11 && Ranks("S-CP-1", 10, 11, 11, 11, 11), $"S-CP: {Pe("S-CP")}, {Lv("S-CP")}; S-CP-1: {Pe("S-CP-1")}, {Lv("S-CP-1")}");
Predict("P11", Pe("S-CPv") == 14 && Ranks("S-CPv", 13, 14, 14, 14, 14) && Pe("S-CPv-1") == 13 && R("S-CPv-1", "C") == 13,
    $"S-CPv: {Pm("S-CPv")}/{Pe("S-CPv")}, {Lv("S-CPv")}; S-CPv-1: {Pm("S-CPv-1")}/{Pe("S-CPv-1")}, {Lv("S-CPv-1")}");
Predict("P12", Ranks("S-real+G", 13, 19, 20, 22, 25) && Pe("S-real+G") == 31 && Pe("S-CP+G") == 18 && R("S-CP+G", "C") == 12 && Pe("S-H+G") == 18 && R("S-H+G", "C") == 13 && R("S-H+G", "L22") == 18,
    $"S-real+G: {Pe("S-real+G")}, {Lv("S-real+G")}; S-CP+G: {Pe("S-CP+G")}, {Lv("S-CP+G")}; S-H+G: {Pe("S-H+G")}, {Lv("S-H+G")}");
Predict("P13", Pe("S-K") == 16 && R("S-K", "C") == 13 && R("S-K", "L22") == 16, $"S-K: {Pm("S-K")}/{Pe("S-K")}, {Lv("S-K")}");
Predict("P14", log.B("toyOk"), "toy counts 4 / 4 (1+3) and 2 / 2 (1+1) / 0; union-find = dense elimination");
Predict("P15", Passed("explicit-charged-fermion-relation-on-s-cp"), "resultant vanishes on S-CP and S-CP-1, two sharper relations on S-CP-1, non-vacuous");

// ---------------------------------------------------------------- verdict and output
bool completed = log.Checks.All(c => c.Passed);
string terminalStatus = completed
    ? "real-structure-does-not-force-real-couplings-s-real-equals-s2-reality-requires-added-reflection-symmetry-no-physical-claim"
    : "real-structure-coupling-reality-audit-review-required";

string Row(string id)
{
    var o = opts.First(x => x.Opt.Id == id).Opt;
    string cells = string.Join(" | ", lv.Select(l =>
    {
        int r = R(id, l);
        return o.PhaseBlind ? $"{r} ({NGen(l) - r}; {NReal(l) - r})" : $"{r} ({NGen(l) - r})";
    }));
    return $"{id,-11} | {Pe(id),9} | {cells}";
}
Console.WriteLine();
Console.WriteLine("scenario    | eff.param | rank r (relations N - r; for all-real scenarios also within the phase-blind class) at C N=13 | L19 | L20 | L22 | L25");
foreach (var (o, _) in opts) Console.WriteLine(Row(o.Id));
Console.WriteLine();

var verdict = new
{
    question = "If the fundamental fields are real spinors and real form fields and the action is a real polynomial built with the real Clifford structure, are the family coupling matrices forced real (turning S3's assumption into a consequence)?",
    answer = "No. The real structure does not force the condition.",
    realField = "one real S+ (64 real dimensions) is exactly one unconstrained complex left-handed (2,1;16) (32 complex dimensions): commutant = span(1, J) with J the tangent volume element; no equivariant antilinear map exists. Reality of the field imposes nothing.",
    realCouplings = $"real trilinear invariants per form degree: {log.I("realInvariants1")} (k=1), {log.I("realInvariants3")} (k=3), {log.I("realInvariants5")} (k=5): the direct coupling and its J-twist (the coupling through the Hodge-dual form). The complex coupling is an arbitrary complex number; per family entry a free complex number.",
    whatWouldForceReality = "invariance under a reflection element R = G_t G_n (antilinear, CP type), with each form field of definite reflection type: exactly one of the two invariants per form degree survives, H, F, G become real up to one factor i per form degree, and the family-antisymmetric kinetic mixing is forbidden. This is an ADDED discrete symmetry. 'Do not use the orientation' is not available as a principle because the kinetic term of a real half-spinor itself contains the tangent volume element.",
    threeForm = "G is neither forced imaginary nor absent: free complex antisymmetric under the real structure; real (of its own reflection type) under the reflection symmetry. The Hermitian pattern (G imaginary) is not derived here.",
    vacuum = $"gauge-invariant phases of the neutral order parameters: {log.I("physicalPhasesTwoOneForms")} of 5 (two real one-forms), {log.I("physicalPhasesOneOneForm")} of 4 (single real one-form). At the phase643 stable point the five-form doublets vanish (positive definite block) and the relative orientation of two real one-forms is a free potential parameter that drops out of all flavour quantities. An induced five-form doublet has the phase of its quartic source: real for the orientation-even invariant, imaginary for the orientation-odd one, arbitrary for a real combination. With the reflection symmetry the induced vacuum is real; without it the phases are free.",
    sReal = $"with the field content assumed in phase643/647 (two real one-forms locked into one complex one-form with a single H) S-real = S2 exactly: {Pe("S-real")} effective parameters, rank {R("S-real", "C")} of 13 at C (no charged-fermion relation), {22 - R("S-real", "L22")} relations at L22 (neutral sector only). With a single real one-form (the draft's content): {Pe("S-real-1")} parameters, still rank {R("S-real-1", "C")} at C, {22 - R("S-real-1", "L22")} relations at L22. With two real one-forms and no locking (two free matrices H1, H2): {Pe("S-real-2")} parameters, rank {R("S-real-2", "L22")} of 22 at L22 and {R("S-real-2", "L25")} of 25 at L25: no relation at all.",
    sCp = $"S-CP = S3: {Pe("S-CP")} parameters, {12 - R("S-CP", "C")} charged-fermion relation and {18 - R("S-CP", "L22")} in total within the phase-blind class; with a single real one-form {Pe("S-CP-1")} parameters, {12 - R("S-CP-1", "C")} charged-fermion relations, {18 - R("S-CP-1", "L22")} in total; with two one-forms of opposite reflection type and independent matrices (S-CP-2) {Pe("S-CP-2")} parameters, {12 - R("S-CP-2", "C")} charged-fermion relations, {18 - R("S-CP-2", "L22")} in total. If the vacuum breaks the reflection symmetry (S-CPv): {Pe("S-CPv")} parameters, rank {R("S-CPv", "C")} of 13 at C (no charged-fermion relation), {22 - R("S-CPv", "L22")} relations at L22; with a single real one-form (S-CPv-1): {Pe("S-CPv-1")} parameters, rank {R("S-CPv-1", "C")} of 13 at C ({13 - R("S-CPv-1", "C")} charged-fermion relation), {22 - R("S-CPv-1", "L22")} at L22.",
    claimBoundary = "structure and counting of a constructed model, tree level, at the symmetry-breaking scale; no measured value is used; no relation is tested against observation; nothing here is a prediction of a physical quantity",
};

var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
var checksJson = log.Checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToList();
var predJson = predictions.Select(p => new { predictionId = p.Id, held = p.Held, observed = p.Observed }).ToList();
var linkedTable = linked.Select(l => new
{
    scenario = l.Spec.Id, description = l.Spec.Label,
    parametersModuloRedefinitions = byLinked[l.Spec.Id][0].ParamDim - byLinked[l.Spec.Id][0].ModelOrbit,
    parametersEffectiveAtLowEnergy = byLinked[l.Spec.Id][0].ParamDim - byLinked[l.Spec.Id][0].ExtOrbit,
    ranks = lv.ToDictionary(x => x, x => byLinked[l.Spec.Id].Select(r => r.Rank[x]).ToArray()),
}).ToList();
var caveats = new[]
{
    "All assumptions of phases 638, 640, 641, 643, 645, 647 are inherited: reduction to Spin(1,3) x Spin(6,4) by hand, fields on four-dimensional spacetime, three origin sectors, the two-matrix sector formulas, tree level.",
    "The trilinear invariant count is for so(6,4)-covariant couplings. With only the compact algebra so(6)+so(4) required there are more invariants per form field (table realTrilinearInvariants); that relaxes the structure further and is not followed up.",
    "The reflection symmetry is one candidate added principle; this study does not show that the draft contains it, and the chiral selection of phase638/645 is itself made by hand.",
    "Vacuum phases: the statement 'real vacuum' is established only at the order where the five-form doublet is induced linearly (unique minimum because the block is positive definite). Whether a reflection-symmetric potential with a large five-form doublet value can break the symmetry spontaneously is unresolved. The Hessian of the reflection-symmetric member (c0 = 0) of the phase643 family is not recomputed.",
    "S-CPv / S-CPv-1 show what a vacuum that breaks the reflection symmetry costs: with two real one-forms no charged-fermion relation survives; with a single real one-form exactly one does (12 charged-sector parameters against 13 quantities).",
    "S-K and S-H+G are comparison rows without a derivation.",
    "S2 (= S-real) itself contains an assumption beyond the real structure: the two real one-forms couple through ONE matrix H (H2 = i H1), which needs an extra phase symmetry. Without it (S-real-2) there is no relation at any level; with a single real one-form (S-real-1) there is one more neutral-sector relation than in S2 and still none among charged fermions. Two one-forms of the SAME reflection type with a real vacuum reduce to S-CP-1 (proved: up-type and down-type sectors then receive the same combination of the two matrices).",
    "Rank counts equalities only; they do not say whether any scenario can describe observation. Exotic-block mixing (phase647 caveat) is not repeated here and would remove relations in every row.",
};
var result = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["scope"] = "Our construction in the spirit of the April 2021 draft, not the author's theory. Exact algebra in the explicit real model of Cl(7,7) and exact rank counting. No measured value appears anywhere.",
    ["checksPassed"] = log.Checks.Count(c => c.Passed),
    ["checksTotal"] = log.Checks.Count,
    ["checks"] = checksJson,
    ["predictions"] = predJson,
    ["predictionsHeld"] = predictions.Count(p => p.Held),
    ["predictionsTotal"] = predictions.Count,
    ["verdict"] = verdict,
    ["scenarioTable"] = table,
    ["linkedPhase647Controls"] = linkedTable,
    ["tables"] = log.Tables,
    ["caveats"] = caveats,
    ["method"] = new
    {
        realStructure = "explicit Cl(7,7) on R^128 (phase635 Fock model): every Clifford monomial is a signed permutation. Commutation and invariance equations for signed-permutation generators have at most two terms each and are solved exactly by union-find with signs; controlled against dense rational elimination on the toy.",
        trilinears = "Lorentz-scalar bilinears on S+ are spanned by C Gamma_A (A odd normal subset; basis verified); so(6,4) acts on them as on forms with signs read off the matrices; equivariant maps from Lambda^k solved exactly.",
        ranks = "phase647 engine (linked): exact forward-mode derivatives over the rationals, fraction-free elimination, 3 independent rational points per scenario; parameter counts by the rank of the infinitesimal redundancy action.",
        vacuum = "phase643 sources linked; weights, exact Hessian block, exact first derivatives of the two real quartic invariants (Gaussian integers).",
    },
    ["promotedPhysicalMassClaimCount"] = 0,
    ["elapsedSeconds"] = System.Math.Round(sw.Elapsed.TotalSeconds, 1),
};
File.WriteAllText(Path.Combine(outputDir, "real_clifford_structure_coupling_reality_audit.json"), JsonSerializer.Serialize(result, options));

var summaryTable = table.Select(t => new
{
    scenario = t["scenario"], origin = t["origin"],
    parametersModuloRedefinitions = t["parametersModuloRedefinitions"],
    parametersEffectiveAtLowEnergy = t["parametersEffectiveAtLowEnergy"],
    levels = ((List<Dictionary<string, object?>>)t["levels"]!).Select(l => new
    {
        level = l["level"], observablesN = l["observablesN"], rankR = l["rankR"], relationsNMinusR = l["relationsNMinusR"],
        relationsWithinPhaseBlindClass = l["relationsWithinPhaseBlindClass"],
    }).ToList(),
}).ToList();
var summary = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["checksPassed"] = log.Checks.Count(c => c.Passed),
    ["checksTotal"] = log.Checks.Count,
    ["checks"] = checksJson,
    ["predictions"] = predJson,
    ["predictionsHeld"] = predictions.Count(p => p.Held),
    ["predictionsTotal"] = predictions.Count,
    ["verdict"] = verdict,
    ["scenarioTable"] = summaryTable,
    ["realTrilinearInvariants"] = log.Tables.GetValueOrDefault("realTrilinearInvariants"),
    ["vacuumPhaseBookkeeping"] = log.Tables.GetValueOrDefault("vacuumPhaseBookkeeping"),
    ["explicitRelations"] = log.Tables.GetValueOrDefault("explicitRelations"),
    ["caveats"] = caveats,
    ["promotedPhysicalMassClaimCount"] = 0,
};
File.WriteAllText(Path.Combine(outputDir, "real_clifford_structure_coupling_reality_audit_summary.json"), JsonSerializer.Serialize(summary, options));

Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {log.Checks.Count(c => c.Passed)}/{log.Checks.Count}");
Console.WriteLine($"predictions held: {predictions.Count(p => p.Held)}/{predictions.Count}");
Console.WriteLine($"promotedPhysicalMassClaimCount: 0; elapsed {sw.Elapsed.TotalSeconds:F1}s");
return 0;

static string FindStudyDir()
{
    const string name = "phase648_real_clifford_structure_coupling_reality_audit_001";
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
