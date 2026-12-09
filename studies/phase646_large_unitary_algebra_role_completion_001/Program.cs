using System.Diagnostics;
using System.Text.Json;
using Phase637;
using Phase644;
using Phase646;

var sw = Stopwatch.StartNew();
var rep = new Report();
string here = Path.GetDirectoryName(Environment.ProcessPath ?? "") ?? ".";
string studyDir = FindStudyDir();
static string FindStudyDir()
{
    foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
    {
        var dir = new DirectoryInfo(start);
        while (dir is not null)
        {
            string cand = Path.Combine(dir.FullName, "studies", "phase646_large_unitary_algebra_role_completion_001");
            if (Directory.Exists(cand)) return cand;
            if (dir.Name == "phase646_large_unitary_algebra_role_completion_001") return dir.FullName;
            dir = dir.Parent;
        }
    }
    throw new InvalidOperationException("study directory not found");
}

// ---------------------------------------------------------------- controls: cubic invariant, dense path
Console.WriteLine("controls: cubic invariant");
var cubicRows = new List<object>();
bool cubicOk = true;
void Cubic(string name, List<Cz[,]> gens, bool expectNonZero)
{
    var r = Dn.CubicCount(gens);
    bool ok = (r.Cubic > 0) == expectNonZero && r.Linear == 0;
    cubicOk &= ok;
    cubicRows.Add(new { representation = name, generators = gens.Count, dimension = gens[0].GetLength(0), triples = r.Triples, cubicNonZero = r.Cubic, linearNonZero = r.Linear, expectedNonZero = expectNonZero, ok });
}
Cubic("su(3) fundamental", Dn.SuFundamental(3), true);
Cubic("su(4) fundamental", Dn.SuFundamental(4), true);
Cubic("su(5) fundamental", Dn.SuFundamental(5), true);
Cubic("su(2) fundamental", Dn.SuFundamental(2), false);
Cubic("spin(4) half-spinor", Dn.SpinHalfSpinor(4, 4), false);
Cubic("spin(6) half-spinor (= su(4) fundamental)", Dn.SpinHalfSpinor(6, 6), true);
Cubic("spin(7) spinor", Dn.SpinHalfSpinor(8, 7), false);
Cubic("spin(8) half-spinor", Dn.SpinHalfSpinor(8, 8), false);
Cubic("spin(10) half-spinor", Dn.SpinHalfSpinor(10, 10), false);
rep.Check("control/cubic-invariant-dense", cubicOk, "tr(T{T,T}) through the dense routine: non-zero for su(3), su(4), su(5) fundamental and the spin(6) half-spinor; identically zero for su(2), spin(4), spin(7), spin(8), spin(10) spinors; all traceless");

// ---------------------------------------------------------------- controls: small analogues end to end
var smallRows = new List<object>();
foreach (var (p, q, tan, label, brute, soAnomalous, soTrace) in new[]
{
    (3, 3, new[] { 0, 3, 4, 5 }, "Cl(1,3) (x) Cl(2,0)", true, true, true),
    (4, 4, new[] { 0, 4, 5, 6 }, "Cl(1,3) (x) Cl(3,1)", true, false, false),
    (5, 5, new[] { 0, 5, 6, 7 }, "Cl(1,3) (x) Cl(4,2)", false, true, false),
    (7, 3, new[] { 0, 7, 8, 9 }, "Cl(1,3) (x) Cl(6,0)", false, true, false),
})
{
    Console.WriteLine($"control: {label}");
    var ca = new Ctx(new Alg(p, q, tan));
    string tag = $"control-{p}-{q}";
    var (cd, cj) = Parts.Structure(ca, rep, tag, false);
    int m = 1 << (ca.NInt / 2);
    object? bruteJson = null;
    if (brute)
    {
        var b = Parts.BruteCentraliser(ca, cd);
        rep.Check($"{tag}/brute-force-centraliser", b.InUnitary == 2 * m * m && b.InUnitary == cd.GInt.Length && b.FullComplex == 2 * m * m && b.Restricted == 2 * m * m,
            $"dense linear algebra, no blade argument: centraliser of the six Lorentz generators in the unitary algebra has real dimension {b.InUnitary} (blade count {cd.GInt.Length}; contains the blade span, so equal); commutant in the full matrix algebra has complex dimension {b.FullComplex} = 2 m^2 with m = {m} (Schur: gl(m,C)+gl(m,C)); restriction of the unitary centraliser to one chirality has real rank {b.Restricted} = dim_R gl({m},C): the H-anti-self-adjoint real form of gl(m,C)+gl(m,C) is gl(m,C)");
        bruteJson = new { centraliserInUnitaryAlgebra = b.InUnitary, commutantComplexDimension = b.FullComplex, restrictedRealRank = b.Restricted, schurPrediction = 2 * m * m };
    }
    var an = Parts.Anomaly(ca, cd, rep, tag, false);
    rep.Check($"{tag}/internal-spin-cubic", (an.SoCubic > 0) == soAnomalous && (an.SoLinear > 0) == soTrace && (an.CompactCubic > 0 || an.CompactLinear > 0),
        $"monomial trace path: internal spin algebra on the family: {an.SoCubic} non-zero cubic values and {an.SoLinear} non-zero traces (expected {(soTrace ? "non-zero: so(2) is abelian and acts by a charge" : soAnomalous ? "non-zero cubic, zero trace: the so(6)-type half-spinor is the su(4)-type fundamental" : "zero")}); full compact part: cubic {an.CompactCubic}, linear {an.CompactLinear}");
    smallRows.Add(new { label, structure = cj, bruteForce = bruteJson, anomaly = an.Json });
}

// ---------------------------------------------------------------- main: Cl(7,7)
Console.WriteLine("main: Cl(7,7)");
var alg = new Alg(7, 7, [0, 7, 8, 9]);
var c = new Ctx(alg);
var (d, structJson) = Parts.Structure(c, rep, "main", true);
Console.WriteLine($"  structure done {sw.Elapsed.TotalSeconds:F1}s");
var gaugeJson = Parts.GaugeEngine(c, d, rep, "main");
Console.WriteLine($"  gauge engine done {sw.Elapsed.TotalSeconds:F1}s");
var anom = Parts.Anomaly(c, d, rep, "main", true);
var maxJson = Parts.Maximality(c, d, rep, "main");
Console.WriteLine($"  anomaly done {sw.Elapsed.TotalSeconds:F1}s");
dynamic mixedJson = Parts.Mixed(c, d, rep, "main");
Console.WriteLine($"  mixed blocks done {sw.Elapsed.TotalSeconds:F1}s");

// extension table expectations
{
    var e = anom.Ext;
    bool free42 = e["(4,2)"] is { Dim: 90, Image: 90, CubicA: 0, LinearA: 0 };
    bool dup = e["(0,8)"] is { Dim: 90, Image: 45, CubicA: 0, LinearA: 0, CubicB: 0, LinearB: 0 } && e["(4,8)"] is { Dim: 90, Image: 90, CubicA: 0, LinearA: 0 };
    string[] others = ["(0,0)", "(4,0)", "(0,4)", "(4,4)", "(0,6)", "(4,6)", "(0,10)", "(4,10)"];
    bool rest = others.All(k => e[k].CubicA > 0 || e[k].LinearA > 0);
    rep.Check("main/extension-table", free42 && dup && rest,
        "algebra generated by so(6,4) and one further even block of g_int, one family: " + string.Join("; ", e.Select(kv => $"{kv.Key}: dim {kv.Value.Dim}, image {kv.Value.Image}, cubic {kv.Value.CubicA}, linear {kv.Value.LinearA}")) +
        ". Only (4,2) enlarges the anomaly-free image (to 90); (0,8) and (4,8) act on the family as (0,2) and (4,2) do; every other block is anomalous");
}

// first-order roles
Console.WriteLine("  first-order members");
int[] spin = Grav.Deg(alg, 2);
int[] v1 = Grav.Deg(alg, 1);
int[] wT = v1.Where(b => c.P[b] == 1).ToArray();
var tE = Grav.Auto(alg, alg.TMask, 0, 0, spin, v1);
var tH = Grav.Auto(alg, 0, 0, 0, spin, v1);
int[] core = d.Lorentz.Concat(d.SoInt).OrderBy(x => x).ToArray();
int[] Blk(int p, int q) => Enumerable.Range(0, c.Dim).Where(b => c.P[b] == p && c.Qd[b] == q).ToArray();
int[] allBl = Enumerable.Range(0, c.Dim).ToArray();
var foRuns = new List<Parts.FoResult>();
foreach (var (nm, g) in new (string, int[])[]
{
    ("core spin(1,3)+so(6,4)", core),
    ("core + (1,0)", core.Concat(Blk(1, 0)).ToArray()),
    ("core + (1,1)", core.Concat(Blk(1, 1)).ToArray()),
    ("core + (2,2)", core.Concat(Blk(2, 2)).ToArray()),
    ("core + (3,1)", core.Concat(Blk(3, 1)).ToArray()),
    ("core + (3,0)", core.Concat(Blk(3, 0)).ToArray()),
    ("core + (1,0) + (3,0)", core.Concat(Blk(1, 0)).Concat(Blk(3, 0)).ToArray()),
    ("all of u(64,64)", allBl),
})
{
    foRuns.Add(Parts.FirstOrder(c, $"E | {nm} | tangent frame", [tE], g, wT));
    foRuns.Add(Parts.FirstOrder(c, $"E | {nm} | tangent + normal frame", [tE], g, v1));
}
foRuns.Add(Parts.FirstOrder(c, "E + 2H | all of u(64,64) | tangent frame", [tE, new Term(tH.M1, tH.M2, tH.M3, tH.Coef * 2)], allBl, wT));
foRuns.Add(Parts.FirstOrder(c, "E + 2H | all of u(64,64) | tangent + normal frame", [tE, new Term(tH.M1, tH.M2, tH.M3, tH.Coef * 2)], allBl, v1));
foreach (var r in foRuns)
    Console.WriteLine($"    {r.Name}: Na {r.Na} rankQ {r.RankQ} drop {r.ADrop} mult {r.AMult} hDrop {r.HDrop}/{r.Nh} res1 ({r.Res1[0]},{r.Res1[1]},{r.Res1[2]}|{r.Res1[3]}) res2 ({r.Res2[0]},{r.Res2[1]},{r.Res2[2]}|{r.Res2[3]}) intQ {r.InternalQEntries} intC {r.InternalCEntries}");
Console.WriteLine($"  first-order done {sw.Elapsed.TotalSeconds:F1}s");
if (Environment.GetEnvironmentVariable("P646_DUMP") == "1")
{
    foreach (var r in foRuns.Where(r => r.Name.Contains("all of")))
    {
        Console.WriteLine(r.Name);
        foreach (var kv in r.AType) Console.WriteLine($"   {kv.Key}: n {kv.Value[0]} det {kv.Value[1]} ker {kv.Value[2]} drop {kv.Value[3]} coupled {kv.Value[4]}");
        foreach (var kv in r.HType) Console.WriteLine($"   {kv.Key}: n {kv.Value[0]} drop {kv.Value[1]}");
    }
    foreach (var kv in (Dictionary<string, int[]>)mixedJson.closureMap) Console.WriteLine($"   closure {kv.Key}: {string.Join(",", kv.Value)}");
}
FirstOrderChecks.Run(rep, foRuns, mixedJson.closureMap);

// ---------------------------------------------------------------- partition and verdict
long dimLor = d.Lorentz.Length, dimInt = d.GInt.Length, dimMixed = c.Dim - dimLor - dimInt;
long so = d.SoInt.Length, partner = Blk(4, 2).Length, dupes = Blk(0, 8).Length + Blk(4, 8).Length;
long evenRest = d.GEven.Length - so - partner - dupes, oddInt = dimInt - d.GEven.Length;
var partition = new object[]
{
    new { part = "Lorentz, block (2,0)", dimension = dimLor, role = "first-order gravity (phase637/644); no positive curvature-squared form" },
    new { part = "internal spin algebra so(6,4), block (0,2)", dimension = so, role = "dressed gauge fields (phase640/644); anomaly-free with one chiral family" },
    new { part = "pseudoscalar partner omega4 x so(6,4), block (4,2)", dimension = partner, role = "may be gauged together with (0,2): so(10,C) as a real algebra, anomaly-free with one chiral family, dressed form positive; generators odd under spatial reflection" },
    new { part = "blocks (0,8) and (4,8)", dimension = dupes, role = "act on one family exactly as (0,2) and (4,2); independent only on the opposite internal chirality (anomaly-free together with them on the 14D chiral half)" },
    new { part = "remaining even internal blocks (0,q),(4,q), q = 0,4,6,10", dimension = evenRest, role = "anomalous with chiral content (non-zero cubic invariant or trace); gaugeable only with the full, non-chiral spinor" },
    new { part = "odd internal degree, (0,q),(4,q), q odd", dimension = oddInt, role = "exchange the two internal chiralities: do not act on a chiral multiplet; gaugeable only with the full, non-chiral spinor" },
    new { part = "mixed blocks, p = 1,2,3 except (2,0)", dimension = dimMixed, role = "no Lorentz-invariant positive form: no curvature-squared term; in the first-order member they are algebraic auxiliaries or absent (see firstOrder)" },
};
long sum = dimLor + so + partner + dupes + evenRest + oddInt + dimMixed;
rep.Check("main/partition", sum == 16384 && dimLor == 6 && so == 45 && partner == 45 && dupes == 90 && evenRest == 844 && oddInt == 1024 && dimMixed == 14330,
    $"16384 = {dimLor} + {so} + {partner} + {dupes} + {evenRest} + {oddInt} + {dimMixed}");

int passed = rep.Checks.Count(x => x.Passed), totalChecks = rep.Checks.Count;
bool allOk = passed == totalChecks;
string status = allOk
    ? "lorentz-centraliser-is-gl32c-of-which-only-so64-or-its-complexification-so10c-is-anomaly-free-on-a-chiral-family-all-mixed-blocks-without-positive-form"
    : "internal-check-failed";

var opts = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
var checks = rep.Checks.Select(x => new { checkId = x.Id, passed = x.Passed, detail = x.Detail }).ToList();
var conclusion = new
{
    centraliserOfLorentz = "g_int = blocks p = 0 and p = 4 = gl(32,C) as a real Lie algebra, dimension 2048 (parity-even part u(16,16), 1024)",
    maximalCompact = "u(32), 1024; coset 1024 Lorentz scalars; dressed form positive; no wrong-sign modes at the quadratic level",
    actionOnFamily = "even internal degree part (1024) acts on (2,1) x S_int+ as gl(16,C) (512); compact part u(16); parity-even part u(8,8)",
    anomaly = "cubic invariant non-zero on u(16) and on every extension of so(6,4) other than so(10,C) = (0,2)+(4,2); trace non-zero on the abelian factors",
    maximalConsistentChiralGaugeAlgebra = "so(6,4) (45) if generators must be even under spatial reflection; so(10,C) regarded as a real Lie algebra (90) otherwise. Together with Lorentz: 51 or 96 of 16384",
    mixedBlocks = "14330 dimensions: no positive Lorentz-invariant form, no Lorentz-commuting Cartan involution; first-order member: algebraic auxiliaries or absent",
    evidence = "computed (full) for all blade-level statements; proved where marked in the check text; the classification of anomaly-free subalgebras uses the standard complete reducibility and the computed irreducibility of 1, 45, 210",
};
var summary = new
{
    phaseId = "phase646-large-unitary-algebra-role-completion",
    terminalStatus = status,
    checksPassed = passed, checksTotal = totalChecks,
    promotedPhysicalMassClaimCount = 0,
    ourConstructionNotTheDraft = true,
    conclusion, partition, checks,
    elapsedSeconds = Math.Round(sw.Elapsed.TotalSeconds, 1),
};
var full = new
{
    phaseId = "phase646-large-unitary-algebra-role-completion",
    terminalStatus = status,
    checksPassed = passed, checksTotal = totalChecks,
    promotedPhysicalMassClaimCount = 0,
    ourConstructionNotTheDraft = true,
    conclusion, partition,
    structure = structJson,
    gaugeEngine = gaugeJson,
    fermions = anom.Json,
    maximality = maxJson,
    mixedBlocks = (object)mixedJson,
    firstOrder = foRuns.Select(r => r.Json).ToList(),
    controls = new { cubicInvariant = cubicRows, smallAnalogues = smallRows },
    checks,
};
string outDir = Path.Combine(studyDir, "output");
Directory.CreateDirectory(outDir);
File.WriteAllText(Path.Combine(outDir, "large_unitary_algebra_role_completion.json"), JsonSerializer.Serialize(full, opts));
File.WriteAllText(Path.Combine(outDir, "large_unitary_algebra_role_completion_summary.json"), JsonSerializer.Serialize(summary, opts));
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{totalChecks}");
Console.WriteLine($"elapsed: {sw.Elapsed.TotalSeconds:F1}s");
return allOk ? 0 : 1;

public static class FirstOrderChecks
{
    public static void Run(Report rep, List<Parts.FoResult> runs, Dictionary<string, int[]> closures)
    {
        bool intAbsent = runs.All(r => r.InternalQEntries == 0 && r.InternalCEntries == 0);
        rep.Check("main/first-order-centraliser-absent", intAbsent,
            $"in all {runs.Count} first-order runs (member E, and E + 2 x unit-insertion term; connection in the core algebra, the core plus one mixed block, or all of u(64,64); frame tangent or tangent + normal) the rows of the p = 0 and p = 4 components have 0 entries in Q and 0 derivative couplings: g_int drops out of the first-order term at quadratic order, so nothing in it constrains the internal gauge sector");
        var core = runs[0];
        rep.Check("main/first-order-core-baseline", core.Res1[0] + core.Res1[1] == 2 && core.Res1[0] * core.Res1[1] == 0 && core.Res2[0] + core.Res2[1] == 2 && core.RankQ == 24,
            $"baseline (phase644 member E): rank Q {core.RankQ}, residue ({core.Res1[0]},{core.Res1[1]}) and ({core.Res2[0]},{core.Res2[1]}) at two null covectors");
        var allE = runs.Where(r => r.Name.StartsWith("E | all of")).ToList();
        bool mixedDetermined = allE.Count == 2 && allE.All(r => r.RankQ == 57344 && r.ADrop == 8192 && r.AMult == 0 && r.Res1[0] + r.Res1[1] == 2 && r.Res1[0] * r.Res1[1] == 0 && r.Res2[0] + r.Res2[1] == 2
            && r.AType.All(kv => (kv.Key.StartsWith("(0,") || kv.Key.StartsWith("(4,")) ? kv.Value[3] == kv.Value[0] : kv.Value[1] == kv.Value[0] && kv.Value[2] == 0)
            && r.AType.Where(kv => kv.Key != "(2,0)").All(kv => kv.Value[4] == 0)
            && (!r.HType.ContainsKey("hN") || r.HType["hN"][1] == r.HType["hN"][0]));
        rep.Check("main/first-order-mixed-blocks-are-auxiliary", mixedDetermined,
            $"member E with the connection in all of u(64,64): rank Q = {allE[0].RankQ} = 4 x 14336 (every component of every block with p = 1, 2, 3 is algebraically determined: kernel of Q supported on such a block = 0), {allE[0].ADrop} = 4 x 2048 components (g_int) drop out, 0 multipliers, no block other than (2,0) has a derivative coupling to the frame, the 40 normal frame components drop out, residue ({allE[0].Res1[0]},{allE[0].Res1[1]}) at two null covectors. Values observed on the first run and then asserted");
        var sub = runs.Where(r => r.Name.StartsWith("E | core +")).ToList();
        rep.Check("main/first-order-lowest-blocks", sub.All(r => r.AMult == 0 && r.ADrop == 180 && r.RankQ == r.Na - 180 && r.Res1[0] + r.Res1[1] == 2 && r.Res1[0] * r.Res1[1] == 0),
            "core plus one of (1,0), (1,1), (2,2), (3,1), (3,0), (1,0)+(3,0), each with tangent and with tangent + normal frame: the added components are all algebraically determined (rank Q = all but the 180 internal components), 0 multipliers, residue {2,0}: " + string.Join("; ", sub.Select(r => $"{r.Name}: rank {r.RankQ}/{r.Na}")));
        var holstN = runs.Last();
        var holstT = runs[^2];
        rep.Check("main/first-order-unit-insertion-variant", holstT.RankQ == 57344 && holstT.AMult == 0 && holstT.Res1[0] + holstT.Res1[1] == 2 && holstN.Res1[0] > 0 && holstN.Res1[1] > 0 && holstN.AType["(1,1)"][4] > 0,
            $"E + 2 x unit-insertion (Holst-type) term: tangent frame: same classification, residue ({holstT.Res1[0]},{holstT.Res1[1]}). With the 40 normal frame components kept, block (1,1) (the mixed spin(7,7) generators) acquires a derivative coupling to them ({holstN.AType["(1,1)"][4]} components) and the residue becomes ({holstN.Res1[0]},{holstN.Res1[1]}) / ({holstN.Res2[0]},{holstN.Res2[1]}): modes of both signs. Observed, then asserted");
        bool cl = closures["(1,0)"][0] == 55 && closures["(1,0)"][1] == 27 && closures["(3,0)"][0] == 55 && closures["(3,0)"][1] == 25 && closures["(1,1)"][0] == 91 && closures["(1,1)"][1] == 42
                  && closures.All(kv => kv.Value[2] == (kv.Key.StartsWith("(2,") ? 8192 : 16384));
        rep.Check("main/closures", cl,
            $"algebra generated with spin(1,3)+so(6,4): block (1,0): 55 = 45 + 10 with 6 compact of the 10 (so(1,4) type); (3,0): 45 + 10 with 4 compact (so(2,3) type); (1,1): 91 = so(7,7); other blocks: {string.Join(", ", closures.Where(kv => kv.Key is not ("(1,0)" or "(3,0)" or "(1,1)")).Select(kv => $"{kv.Key}:{kv.Value[0]}"))}. With spin(1,3)+g_int every mixed block with odd p generates all 16384, every block with p = 2 the 8192 of even tangent degree. All are finite-dimensional fibrewise algebras; none admits a Lorentz-invariant positive form");
    }
}
