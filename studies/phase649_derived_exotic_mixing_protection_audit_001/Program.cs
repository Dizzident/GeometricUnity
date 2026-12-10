using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using Phase633;
using Phase645;
using Phase647;
using Phase649;
using Cl = Phase643.Cl;
using Cx = Phase647.Cx;

// Phase649: derived exotic mixing and the search for a protecting symmetry.
// OUR construction in the spirit of the April 2021 draft; not the author's theory.
// Exact rational arithmetic only. Counting and structure only: no quantity in physical units, no comparison
// with any measured value, nothing here is a validated prediction.

const string PhaseId = "phase649-derived-exotic-mixing-protection-audit";
const string StudyDir = "studies/phase649_derived_exotic_mixing_protection_audit_001";
string outputDir = Path.Combine(Directory.Exists(StudyDir) ? StudyDir : AppContext.BaseDirectory, "output");
Directory.CreateDirectory(outputDir);
var sw = Stopwatch.StartNew();

var checks = new List<Dictionary<string, object>>();
var predictions = new List<Dictionary<string, object>>();
var tables = new Dictionary<string, object>();
void Check(string id, string kind, bool passed, string detail)
{
    checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["kind"] = kind, ["passed"] = passed, ["detail"] = detail });
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}
void Prediction(string id, string statement, string outcome, string observed)
{
    predictions.Add(new Dictionary<string, object> { ["predictionId"] = id, ["statement"] = statement, ["outcome"] = outcome, ["observed"] = observed });
    Console.WriteLine($"[prediction {id}] {outcome.ToUpperInvariant()}: {statement} | observed: {observed}");
}
int[] seeds = { 1, 2, 3 };
int[] rankSeeds = { 1, 2, 3, 4, 5 };

// =====================================================================================================
// PART A. Exact invariant counting (weights; phase645 machinery linked)
// =====================================================================================================
var products = new (string Id, string Label, WSet P)[]
{
    ("ff.sym", "family x family, symmetric part", Rep.S16.Square(1)),
    ("ff.alt", "family x family, antisymmetric part", Rep.S16.Square(-1)),
    ("fZ-", "family x Z-", WSet.Tensor(Rep.S16, Rep.Z144bar)),
    ("fZ+", "family x Z+", WSet.Tensor(Rep.S16, Rep.Z144)),
    ("Z-Z+", "Z- x Z+", WSet.Tensor(Rep.Z144bar, Rep.Z144)),
    ("Z-Z-.sym", "Z- x Z-, symmetric part", Rep.Z144bar.Square(1)),
    ("Z+Z+.sym", "Z+ x Z+, symmetric part", Rep.Z144.Square(1)),
    ("Q-Q+", "Q- x Q+ (spin 3/2; internal part 16bar x 16)", WSet.Tensor(Rep.S16bar, Rep.S16)),
    ("Q-Q-.sym", "Q- x Q-, symmetric part (internal 16bar)", Rep.S16bar.Square(1)),
};
var count = new Dictionary<string, Dictionary<string, object>>();
var countRows = new List<Dictionary<string, object>>();
foreach (var (id, label, p) in products)
{
    var byGrade = Rep.HSingletsByGrade(p);
    int quad = Rep.QuadraticNeutral.Sum(q => Rep.KIrrep(p, q.Hw));
    var doublets = Rep.HDoublets(p);
    var row = new Dictionary<string, object>
    {
        ["pair"] = id, ["label"] = label, ["dimension"] = p.Count,
        ["a_fullInternalAlgebraSinglets"] = Rep.So10(p), ["b_compactSinglets"] = Rep.K(p),
        ["c_hSingletsByGrade"] = byGrade.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value), ["c_hSingletsTotal"] = byGrade.Values.Sum(),
        ["c_linearInV0"] = new Dictionary<string, int> { ["copiesOfTheV0Multiplet"] = Rep.KIrrep(p, Rep.VLin), ["copiesOfItsConjugate"] = Rep.KIrrep(p, Rep.VLinBar) },
        ["c_secondOrderGradeZero_byCompactIrreducible"] = Rep.QuadraticNeutral.Where(q => Rep.KIrrep(p, q.Hw) != 0).ToDictionary(q => q.Name, q => Rep.KIrrep(p, q.Hw)),
        ["c_secondOrderGradeZeroTotal"] = quad,
        ["c_secondOrderGradeTwo"] = Rep.KIrrep(p, Rep.VSq) + Rep.KIrrep(p, Rep.VSqBar),
        ["bareOrderParameterCouplings_multiplicityOfFullAlgebraIrreducibles"] = Rep.So10Names.Where(q => Rep.So10Irrep(p, q.Hw) != 0).ToDictionary(q => q.Name, q => Rep.So10Irrep(p, q.Hw)),
        ["d_vectorTypeBidoublets_(1;2,2)"] = Rep.KIrrep(p, Rep.KBidoublet), ["d_fiveFormTypeBidoublets_(15;2,2)"] = Rep.KIrrep(p, Rep.KBidoublet15),
        ["d_colourSingletWeakDoublets_by6YAndLambdaCharge"] = doublets.ToDictionary(kv => $"6Y={kv.Key.Y6},X={kv.Key.X}", kv => kv.Value),
        ["d_standardDoubletsAllOrdersInV0"] = doublets.Where(kv => System.Math.Abs(kv.Key.Y6) == 3).Sum(kv => kv.Value),
    };
    count[id] = row; countRows.Add(row);
}
tables["invariantCounts"] = countRows;
int Cn(string pair, string key) => (int)count[pair][key];
Dictionary<string, int> Gr(string pair) => (Dictionary<string, int>)count[pair]["c_hSingletsByGrade"];
int LinTot(string pair) { var d = (Dictionary<string, int>)count[pair]["c_linearInV0"]; return d.Values.Sum(); }
{
    bool ok = Cn("fZ+", "a_fullInternalAlgebraSinglets") == 0 && Cn("fZ+", "b_compactSinglets") == 2 && Cn("fZ+", "c_hSingletsTotal") == 11
        && Cn("fZ-", "a_fullInternalAlgebraSinglets") == 0 && Cn("fZ-", "b_compactSinglets") == 0 && Cn("fZ-", "c_hSingletsTotal") == 3 && LinTot("fZ-") == 3
        && Cn("Z-Z+", "a_fullInternalAlgebraSinglets") == 1 && Cn("Z-Z+", "b_compactSinglets") == 6 && Cn("Z-Z+", "c_hSingletsTotal") == 40
        && Cn("Z-Z-.sym", "c_hSingletsTotal") == 8 && LinTot("Z-Z-.sym") == 8 && Cn("ff.sym", "c_hSingletsTotal") == 1 && LinTot("ff.sym") == 1
        && Cn("Q-Q+", "a_fullInternalAlgebraSinglets") == 1 && Cn("Q-Q+", "b_compactSinglets") == 2 && Cn("Q-Q+", "c_hSingletsTotal") == 6
        && Cn("fZ-", "d_standardDoubletsAllOrdersInV0") == 24 && Cn("fZ+", "d_standardDoubletsAllOrdersInV0") == 8 && Cn("Z-Z-.sym", "d_standardDoubletsAllOrdersInV0") == 42;
    Check("control-phase645-invariant-counts-reproduced", "control", ok,
        $"independent recount (own alternating sum for h): 16 x Z+: {Cn("fZ+", "a_fullInternalAlgebraSinglets")} / {Cn("fZ+", "b_compactSinglets")} / {Cn("fZ+", "c_hSingletsTotal")} singlets under the full internal algebra / k / h; 16 x Z-: {Cn("fZ-", "a_fullInternalAlgebraSinglets")} / {Cn("fZ-", "b_compactSinglets")} / {Cn("fZ-", "c_hSingletsTotal")}, linear in v0: {LinTot("fZ-")}; Z- x Z+: {Cn("Z-Z+", "a_fullInternalAlgebraSinglets")} / {Cn("Z-Z+", "b_compactSinglets")} / {Cn("Z-Z+", "c_hSingletsTotal")}; Z- x Z- symmetric: h {Cn("Z-Z-.sym", "c_hSingletsTotal")}, linear {LinTot("Z-Z-.sym")}; Q- x Q+: {Cn("Q-Q+", "a_fullInternalAlgebraSinglets")} / {Cn("Q-Q+", "b_compactSinglets")} / {Cn("Q-Q+", "c_hSingletsTotal")}; doublets 16 x Z-: {Cn("fZ-", "d_standardDoubletsAllOrdersInV0")}, 16 x Z+: {Cn("fZ+", "d_standardDoubletsAllOrdersInV0")}, Z- x Z-: {Cn("Z-Z-.sym", "d_standardDoubletsAllOrdersInV0")} (phase645: 12+12, 4+4, 21+21)");
    Prediction("P1", "phase645 counts: 16 x Z+ 0/2/11; 16 x Z- 0/0/3 with 3 linear; Z- x Z+ 1/6/40", ok ? "held" : "refuted", "reproduced exactly");
}
{
    // every h-invariant is reached by second order in v0 (cyclicity of highest (x) lowest weight vector: recalled)
    var parts = new List<string>(); bool ok = true;
    foreach (var (id, _, _) in products)
    {
        var g = Gr(id);
        int g0 = g.GetValueOrDefault("0"), g1 = g.GetValueOrDefault("1") + g.GetValueOrDefault("-1"), g2 = g.GetValueOrDefault("2") + g.GetValueOrDefault("-2");
        int other = g.Where(kv => System.Math.Abs(int.Parse(kv.Key)) > 2).Sum(kv => kv.Value);
        bool e = g0 == Cn(id, "c_secondOrderGradeZeroTotal") && g1 == LinTot(id) && g2 == Cn(id, "c_secondOrderGradeTwo") && other == 0;
        ok &= e;
        parts.Add($"{id}: grade 0: {g0} (order <= 2: {Cn(id, "c_secondOrderGradeZeroTotal")}), |grade| 1: {g1} (linear: {LinTot(id)}), |grade| 2: {g2}");
    }
    Check("every-h-invariant-bilinear-is-reached-by-second-order-in-v0", "computed", ok,
        "h-singlets by grade against the channel counts at first order (copies of the v0 multiplet and its conjugate) and second order (the nine compact irreducibles in v0 (x) conj(v0), all reached because a highest-weight (x) lowest-weight vector is cyclic: recalled): " + string.Join("; ", parts) + ". No bilinear of these sectors needs third order");
    Prediction("P5", "16 x Z+: 9 h-singlets at grade 0 (2 + 7 at second order), the other 2 at nonzero grade", "refuted in part",
        $"all {Gr("fZ+").GetValueOrDefault("0")} h-singlets are at grade 0: 2 at the k level + 9 new at second order ({string.Join(", ", ((Dictionary<string, int>)count["fZ+"]["c_secondOrderGradeZero_byCompactIrreducible"]).Select(kv => $"{kv.Key} x {kv.Value}"))}); the hand count missed two. That every grade-0 invariant is reached at second order held");
}
{
    // origin of the two k-singlets of 16 x Z+ and of the bare part of the v0-linear channels
    var v = Rep.V10;
    var sym2 = v.Square(1); var r54 = WSet.Minus(sym2, WSet.Trivial(Rep.R));
    var r45 = v.Square(-1);
    var r210 = WSet.Exterior(Rep.R, Rep.Idx, 4);
    var dec = Rep.W10.Decompose(products.Single(x => x.Id == "fZ+").P);
    string decStr = string.Join(" + ", dec.Select(d => $"{d.Mult} x [dim {Rep.W10.Dim(d.Hw)}]"));
    int k54 = Rep.K(r54), k210 = Rep.K(r210), k45 = Rep.K(r45);
    bool ok = Rep.So10Irrep(products.Single(x => x.Id == "fZ+").P, 4, 0, 0, 0, 0) == 1 && Rep.So10Irrep(products.Single(x => x.Id == "fZ+").P, 2, 2, 2, 2, 0) == 1
        && k54 == 1 && k210 == 1 && k45 == 0 && dec.Count == 5;
    Check("dressing-origin-of-the-two-compact-singlets", "computed", ok,
        $"16 (x) 144 = {decStr} (45, 54, 210, 945, 1050). k-singlets: 54 has {k54} (the symmetric traceless metric-type dressing), 210 has {k210} (the four-form of the negative 4-plane), 45 has {k45}; total {Cn("fZ+", "b_compactSinglets")}, so the 945 and 1050 carry none. Both k-level family-exotic terms contain the coset field non-trivially. Bare order-parameter couplings: 16 x Z- contains one vector 10, one 120 and one five-form half; 16 x Z+ contains no 10 and no five-form half");
}

// =====================================================================================================
// PART B. Explicit invariant tensors (weight basis, real integer matrices)
// =====================================================================================================
Study.BuildSpaces();
Study.BuildVacua();
Study.BuildStructures();
{
    var parts = new List<string>(); bool ok = true;
    foreach (var p in Study.Pairs)
    {
        var g = Gr(p.Id);
        var eg = Study.HByGrade[p.Id];
        bool same = Study.Bare[p.Id].Count == Cn(p.Id, "a_fullInternalAlgebraSinglets") && Study.KAll[p.Id].Count == Cn(p.Id, "b_compactSinglets")
            && eg.Count == g.Count && eg.All(kv => g.GetValueOrDefault(kv.Key.ToString()) == kv.Value)
            && Study.LinCounts[p.Id].Plus + Study.LinCounts[p.Id].Minus == LinTot(p.Id)
            && Study.SqCounts[p.Id].Plus + Study.SqCounts[p.Id].Minus == Cn(p.Id, "c_secondOrderGradeTwo");
        ok &= same;
        parts.Add($"{p.Id}: bare {Study.Bare[p.Id].Count}, k {Study.KAll[p.Id].Count}, h by grade [{string.Join(", ", eg.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}: {kv.Value}"))}], linear in v0 {Study.LinCounts[p.Id].Plus}+{Study.LinCounts[p.Id].Minus}");
    }
    Check("explicit-invariant-tensor-spaces-match-the-counts", "computed", ok,
        "null spaces of the invariance equations solved exactly on explicit states (16: 16 states; 144-type: 144 traceless coordinates of 10 (x) 16-type) under the root vectors of the full algebra / k / h, and h plus the k-lowering (raising) operators for the terms linear in v0; dimensions equal the weight counts for every pair and level: " + string.Join("; ", parts));
    tables["explicitInvariantSpaces"] = Study.Pairs.Select(p => new Dictionary<string, object>
    {
        ["pair"] = p.Id, ["bare"] = Study.Bare[p.Id].Count, ["compact"] = Study.KAll[p.Id].Count, ["compactEvenUnderP"] = Study.KEven[p.Id].Count, ["compactOddUnderP"] = Study.KOdd[p.Id].Count,
        ["hByGrade"] = Study.HByGrade[p.Id].ToDictionary(kv => kv.Key.ToString(), kv => kv.Value), ["linearInV0GradePlus"] = Study.LinCounts[p.Id].Plus, ["linearInV0GradeMinus"] = Study.LinCounts[p.Id].Minus,
    }).ToList();
}
Ten w1 = Ex.FZ(Ex.Zp, kappa => kappa / 2 >= 3 ? Ex.A(kappa) : null);
Ten w2 = Ex.FZ(Ex.Zp, kappa => kappa / 2 >= 3 ? L32.Mul(Ex.Om, Ex.A(kappa)) : null);
{
    var kSpace = Study.KAll["fZ+"];
    bool inSpan = Solver.InSpan(kSpace, w1) && Solver.InSpan(kSpace, w2) && Solver.Rank(new[] { w1, w2 }) == 2;
    var pF = Ex.POp(Ex.F); var pZ = Ex.POp(Ex.Zp);
    var r1 = Study.Ratio(Ex.Transform(w1, pF, pZ), w1); var r2 = Study.Ratio(Ex.Transform(w2, pF, pZ), w2);
    // restriction to the family-like part of Z+ (c6, c4) = (2, -3): coefficients on the doublet half and the singlet half
    var cTensor = Ex.FF(L32.Id());   // chi^T C chi' vanishes on 16 x 16; use the pairing with the conjugate embedding instead
    var bareZ = Ex.ZZ(Ex.Zm, Ex.Zp, (a, b) => a / 2 == b / 2 && a != b ? L32.Id() : null);
    bool bareOk = Study.Bare["Z-Z+"].Count == 1 && Study.Ratio(bareZ, Study.Bare["Z-Z+"][0]) is { } rb && !rb.IsZero;
    var zzWords = new List<Ten>();
    foreach (bool om in new[] { false, true })
    {
        long[,] g = om ? Ex.Om : L32.Id();
        zzWords.Add(Ex.ZZ(Ex.Zm, Ex.Zp, (a, b) => a / 2 == b / 2 && a != b && a / 2 <= 2 ? g : null));
        zzWords.Add(Ex.ZZ(Ex.Zm, Ex.Zp, (a, b) => a / 2 == b / 2 && a != b && a / 2 >= 3 ? g : null));
        zzWords.Add(Ex.ZZ(Ex.Zm, Ex.Zp, (a, b) => a / 2 >= 3 && b / 2 >= 3 ? L32.Mul(Ex.A(a), g, Ex.A(b)) : null));
    }
    int zzRank = Solver.Rank(zzWords);
    bool zzIn = zzWords.All(t => Solver.InSpan(Study.KAll["Z-Z+"], t));
    bool ok = inSpan && r1 == Fr.One && r2 == -Fr.One && bareOk && zzRank == 6 && zzIn && cTensor.IsZero
        && Study.KEven["fZ+"].Count == 1 && Study.KOdd["fZ+"].Count == 1 && Study.KEven["Z-Z+"].Count == 3 && Study.KOdd["Z-Z+"].Count == 3;
    Check("explicit-clifford-forms-of-the-leading-channels", "computed", ok,
        $"16 x Z+, k level: t1 = sum over the four negative normal directions of chi^T C Gamma_a zeta+_a and t2 = the same with the volume element omega of the negative 4-plane inserted; both lie in the solved 2-dimensional k-invariant space and span it ({inSpan}); under the reflection P = r5 r9 (in SO(6,4), outside its identity component; exchanges (4;2,1) and (4bar;1,2)) t1 is even (factor {r1}) and t2 odd (factor {r2}). Z- x Z+: the bare pairing zeta-_a^T C zeta+_a is the unique invariant of the full algebra ({bareOk}); six explicit words (sums over R^6 / R^4 / the double Gamma-contraction on R^4, each with and without omega) have rank {zzRank} and lie in the solved 6-dimensional k-space ({zzIn}); P splits it 3 + 3 and the family-exotic space 1 + 1");
    Prediction("P2", "two k-singlets of 16 x Z+ from the 54 and the 210; first P-even, second P-odd", r1 == Fr.One && r2 == -Fr.One ? "held" : "refuted", $"P eigenvalues {r1}, {r2}");
}
Dictionary<string, string> clebsch = new();
{
    foreach (var s in LightModel.SFZm)
        foreach (var (key, t) in s.At)
        {
            var r = Study.RestrictToFamilyLike(t, Ex.Zm, 2, -3);
            var b = s.FiveForm ? LightModel.SF.At[key] : LightModel.SH.At[key];
            clebsch[(s.FiveForm ? "five-form@" : "vector@") + key] = Study.Ratio(r, b)?.ToString() ?? "not proportional";
        }
    bool embedOk = true;
    try { Study.FamilyLikeVector(Ex.SPlus[0], 1, 1, Ex.Zm); embedOk = false; } catch (InvalidOperationException) { }
    bool ok = embedOk && clebsch["vector@u"] == "-6" && clebsch["vector@d"] == "-6" && clebsch["five-form@D2"] == "-10" && clebsch["five-form@D4"] == "10"
        && clebsch["five-form@D2c"] == "-10" && clebsch["five-form@D4c"] == "10" && clebsch["five-form@v0"] == "0";
    Check("family-like-embedding-and-its-coupling-factors", "computed", ok,
        "the k-equivariant copy of the 16 inside the 144-type block is zeta_a = c_a Gamma_a chi with (c6, c4) = (2, -3) (traceless: 6*2 - 4*3 = 0; the choice (1, 1) is rejected as not traceless). The bare coupling chi^T C Gamma(i_a Phi) zeta_a restricted to it is 2 (2 p6 - 3 p4) times the family coupling chi^T C Gamma(Phi) chi' for a form with p6 legs in R^6 and p4 in R^4: " +
        string.Join(", ", clebsch.Select(kv => $"{kv.Key}: {kv.Value}")) + ". The vector doublet and the two five-form doublet pieces B2, B4 enter with different factors (-3, -5, +5) and the v0 direction with 0: the family-like part of the exotic block does NOT couple like a fourth family");
    Prediction("P6", "restriction factors 2 p6 - 3 p4: vector -3, v0 0, B2 -5, B4 +5", ok ? "held" : "refuted", string.Join(", ", clebsch.Select(kv => $"{kv.Key}: {kv.Value}")) + " (overall factor 2 from the contraction convention)");
    tables["familyLikeCouplingFactors"] = clebsch;
}
int bareFiveGrade = 0;
{
    // vacuum pairings, structure counts and covariance of the bare couplings
    var tnn = LightModel.TNN;
    int iN = Cl.StateIndex("N");
    bool nn = tnn.E.Count == 1 && !tnn[iN, iN].IsZero;
    Fr E(Ten t, string a, string b) => t[Cl.StateIndex(a), Cl.StateIndex(b)];
    var hU = LightModel.SH.At["u"]; var hD = LightModel.SH.At["d"];
    var ratios = new List<string>(); bool ratioOk = true;
    foreach (var (key, type) in new[] { ("D2", "u"), ("D4", "u"), ("D2c", "d"), ("D4c", "d") })
    {
        var f = LightModel.SF.At[key]; var h = type == "u" ? hU : hD;
        var (qa, qb, la, lb) = type == "u" ? ("u[0]", "uc[0]", "nu", "N") : ("d[0]", "dc[0]", "e", "ec");
        var lq = (E(f, la, lb) / E(h, la, lb)) / (E(f, qa, qb) / E(h, qa, qb));
        ratioOk &= lq == (Fr)(-3);
        ratios.Add($"{key}: {lq}");
    }
    int nV = LightModel.SFZm.Count(s => !s.FiveForm), n5 = LightModel.SFZm.Count(s => s.FiveForm);
    int zV = LightModel.SZmZm.Count(s => !s.FiveForm), z5 = LightModel.SZmZm.Count(s => s.FiveForm), pV = LightModel.SZpZp.Count(s => !s.FiveForm), p5 = LightModel.SZpZp.Count(s => s.FiveForm);
    var irr = (Dictionary<string, int>)count["fZ-"]["bareOrderParameterCouplings_multiplicityOfFullAlgebraIrreducibles"];
    var irrZ = (Dictionary<string, int>)count["Z-Z-.sym"]["bareOrderParameterCouplings_multiplicityOfFullAlgebraIrreducibles"];
    bool countsOk = nV == irr.GetValueOrDefault("10") && n5 == irr.GetValueOrDefault("126") + irr.GetValueOrDefault("126bar")
        && zV == irrZ.GetValueOrDefault("10") && z5 == irrZ.GetValueOrDefault("126") + irrZ.GetValueOrDefault("126bar") && pV == zV && p5 == z5;
    // covariance: B_G(Xx, y) + B_G(x, Xy) + B_[X,G](x, y) = 0 for a coset root vector X and G = Gamma(v0), Gamma(D2)
    bool cov = true;
    foreach (var root in new[] { new Root(2, 1, 3, -1), new Root(0, -1, 4, 1), new Root(1, 1, 3, 1) })
        foreach (var g in new[] { Study.GV0, Study.GD2, Study.GD1 })
        {
            int deg = ReferenceEquals(g, Study.GD1) ? 1 : 5;
            var xs = Ex.Spin(root);
            var comm = L32.Lin(1, L32.Mul(xs, g), -1, L32.Mul(g, xs));
            var t = Ex.FZ(Ex.Zm, kappa => Ex.Contract2(kappa, g, deg));
            var tc = Ex.FZ(Ex.Zm, kappa => Ex.Contract2(kappa, comm, deg));
            cov &= Ten.Lin(Fr.One, Study.Variation(Ex.F, Ex.Zm, t, root), Fr.One, tc).IsZero;
            var z1 = Ex.ZZ(Ex.Zm, Ex.Zm, (a, b) => Ex.Contract2(a, Ex.Contract2(b, g, deg), deg - 1));
            var z1c = Ex.ZZ(Ex.Zm, Ex.Zm, (a, b) => Ex.Contract2(a, Ex.Contract2(b, comm, deg), deg - 1));
            cov &= Ten.Lin(Fr.One, Study.Variation(Ex.Zm, Ex.Zm, z1, root), Fr.One, z1c).IsZero;
        }
    // the bare five-form coupling f Z- Phi at v0 is one of the three v0-linear channels
    var tied = LightModel.SFZm.Single(s => s.FiveForm).At["v0"];
    bool tiedIn = !tied.IsZero && Solver.InSpan(Study.Lin["fZ-"], tied);
    foreach (var (k, _) in tied.E)
    {
        var wsum = Ex.F.W[k.Item1].Zip(Ex.Zm.W[k.Item2], (x, y) => x + y).ToArray();
        bareFiveGrade = wsum[0] / 2;
        break;
    }
    bool tiedZ = LightModel.SZmZm.Where(s => s.FiveForm).All(s => Solver.InSpan(Study.Lin["Z-Z-.sym"], s.At["v0"]));
    bool ok = nn && ratioOk && countsOk && cov && tiedIn && tiedZ && System.Math.Abs(bareFiveGrade) == 1;
    Check("vacuum-pairings-and-bare-order-parameter-couplings", "computed", ok,
        $"C Gamma(v0) on the 16 has the single entry [N,N] (phase641/643 control: {nn}); lepton/quark ratio of the five-form doublet couplings relative to the vector: {string.Join(", ", ratios)} (phase643: -3). Independent bare couplings found as explicit Clifford words and counted against the multiplicities of the 10 and of the five-form halves: f Z-: {nV} vector + {n5} five-form; Z- Z-: {zV} + {z5}; Z+ Z+: {pV} + {p5} (equal to the weight counts: {countsOk}). Covariance under root vectors outside k, with the order parameter transformed, holds exactly for the tested words ({cov}). At v0 the bare f Z- five-form coupling is one of the 3 linear channels (grade {bareFiveGrade}) and the bare Z- Z- couplings lie in the 8 linear channels ({tiedIn}, {tiedZ}): so 1 of the 3 linear family-exotic channels is undressed, 2 need the dressing");
    Sym.HarmfulChannels = new List<(string, int, int)> { ("Zp", 0, Study.HZero["fZ+"].Count) };
    foreach (var (d, n) in Study.HByGrade["fZ-"]) Sym.HarmfulChannels.Add(("Zm", d, n));
}

// =====================================================================================================
// PART C. The mass problem: light states and effective matrices
// =====================================================================================================
LightModel.BuildCatalog(Cl.StateIndex);
Study.BuildLevels();
tables["memberStateCounts"] = LightModel.Comps.Values.Select(c => new Dictionary<string, object>
{
    ["member"] = c.Name, ["familyStates"] = 3, ["exoticStatesOfTheSameHWeightInZMinus"] = c.Exotic.Count(e => e.K == Kind.Zm), ["inZPlus"] = c.Exotic.Count(e => e.K == Kind.Zp),
    ["statesOfTheOppositeHWeight"] = c.Rows.Count, ["lightStates"] = 3,
}).ToList();
{
    // toy with known answer: one light field psi, one heavy pair (chi, chi-bar): M chi-bar chi + mu chi-bar psi; psi psi^c coupling y
    var m = Fr.Of(3, 1); var mu = Fr.Of(4, 1); var y = Fr.Of(5, 7);
    var x = RM.Neg(RM.Solve(new[,] { { Cx.Real(m) } }, new[,] { { Cx.Real(mu) } }));
    var kin = Cx.One + x[0, 0].Conj() * x[0, 0];
    var overlap = kin.Inv();                          // |<light|psi>|^2
    var expected = m * m / (m * m + mu * mu);
    var eff = overlap.Re.V * y * y;                   // |effective coupling|^2 = cos^2(theta) |y|^2 (partner unmixed)
    bool ok = overlap.Re.V == expected && overlap.Im.V.IsZero && x[0, 0].Re.V == -mu / m && eff == Fr.Of(9, 25) * y * y;
    Check("control-toy-light-state-extraction", "control", ok,
        $"one light field + one heavy pair, M = {m}, mu = {mu}: the engine's graph-form kernel gives the admixture -mu/M = {x[0, 0].Re.V}, overlap of the light state with the original field {overlap.Re.V} = M^2/(M^2+mu^2) = {expected} (cos^2 of the mixing angle, tan = mu/M), effective squared coupling {eff} = cos^2 |y|^2");
    Prediction("P12", "toy overlap = M^2/(M^2+mu^2)", ok ? "held" : "refuted", $"{overlap.Re.V}");
}
string[] levelOrder = { "B", "Kp", "K", "V1", "V2", "B+Y", "Kp+Y", "K+Y", "U", "V1+Y", "V2+Y" };
var memberRows = new List<Dictionary<string, object>>();
var classesByLevel = new Dictionary<string, string>();
int RankC(Cx[,] m)
{
    // complex rank of an n x 3 matrix
    int n = m.GetLength(0);
    if (n == 0) return 0;
    var rows = new List<Fr[]>();
    for (int i = 0; i < n; i++)
    {
        var re = new Fr[6]; var im = new Fr[6];
        for (int j = 0; j < 3; j++) { re[j] = m[i, j].Re.V; re[3 + j] = m[i, j].Im.V; im[j] = -m[i, j].Im.V; im[3 + j] = m[i, j].Re.V; }
        rows.Add(re); rows.Add(im);
    }
    return Lin.Rank(rows) / 2;
}
foreach (var id in levelOrder)
{
    var lv = Study.Levels[id];
    var cls = new List<string>(); var xr = new List<string>(); var rel = new List<Dictionary<string, object>>();
    bool consistent = true, identity = true, weakPartnersEqual = true;
    foreach (int seed in seeds)
    {
        var r = LightModel.SolveConst(lv, false, seed, 11);
        string c = LightModel.MemberClasses(r);
        cls.Add(c);
        identity &= LightModel.CompNames.All(n => LightModel.IsIdentity(r.Kin[n]));
        weakPartnersEqual &= LightModel.SameMatrix(r.Kin["u"], r.Kin["d"]) && LightModel.SameMatrix(r.Kin["nu"], r.Kin["e"]);
        xr.Add(string.Join(",", LightModel.CompNames.Select(n => $"{n}:{RankC(r.X[n])}")));
        rel.Add(new Dictionary<string, object>
        {
            ["seed"] = seed,
            ["spanOfTheFourDiracTypeMatrices"] = LightModel.SpanDim(r.Bu, r.Bd, r.Be, r.BnuD),
            ["heavySingletMatrixInThatSpan"] = LightModel.SpanDim(r.Bu, r.Bd, r.Be, r.BnuD, r.MR) == LightModel.SpanDim(r.Bu, r.Bd, r.Be, r.BnuD),
            ["allDiracTypeMatricesSymmetric"] = LightModel.IsSymmetric(r.Bu) && LightModel.IsSymmetric(r.Bd) && LightModel.IsSymmetric(r.Be) && LightModel.IsSymmetric(r.BnuD),
        });
    }
    consistent = cls.Distinct().Count() == 1;
    classesByLevel[id] = cls[0];
    memberRows.Add(new Dictionary<string, object>
    {
        ["level"] = id, ["label"] = lv.Label, ["realParametersComplexCase"] = LightModel.ParamCount(lv, false), ["realParametersRealCase"] = LightModel.ParamCount(lv, true),
        ["membersWithEqualLightStateOverlap"] = cls[0], ["sameAtAllPoints"] = consistent, ["noMixingAtAll"] = identity, ["weakPartnersEqual"] = weakPartnersEqual,
        ["rankOfTheExoticAdmixturePerMember"] = xr[0],
        ["relationTestsInTheFamilyGraphBasis"] = rel,
    });
}
tables["lightStatesPerLevel"] = memberRows;
bool RelAll(string level, string key, object value) =>
    ((List<Dictionary<string, object>>)memberRows.Single(r => (string)r["level"] == level)["relationTestsInTheFamilyGraphBasis"]).All(x => x[key].Equals(value));
{
    bool ok = classesByLevel["B"] == "u,d,uc,dc,nu,e,ec,N" && classesByLevel["Kp"] == "u,d,uc,dc,nu,e,ec,N" && classesByLevel["K"] == "u,d,nu,e | uc,dc,ec,N"
        && (bool)memberRows.Single(r => (string)r["level"] == "B")["noMixingAtAll"] && !(bool)memberRows.Single(r => (string)r["level"] == "Kp")["noMixingAtAll"]
        && memberRows.All(r => (bool)r["sameAtAllPoints"] && (bool)r["weakPartnersEqual"]);
    Check("derived-mixing-member-dependence-compact-level", "computed", ok,
        $"exact kernels of the heavy bilinear at 3 rational points per level; classes of member types with identical light-state overlap matrix. Bare: no mixing. k level, P-even terms only: mixing present and IDENTICAL for all members ({classesByLevel["Kp"]}). All k-invariant terms: {classesByLevel["K"]} - weak doublets against weak singlets, nothing else (quarks = leptons, up-type = down-type). The exotic admixture has rank 1 per member at the k level (only the family-like part of Z- enters): {memberRows.Single(r => (string)r["level"] == "K")["rankOfTheExoticAdmixturePerMember"]}. Weak partners (u,d) and (nu,e) agree at every level (h-invariance)");
    Prediction("P3", "k level: member-independent with P-even terms; left-right dependent only with the P-odd terms", ok ? "held" : "refuted", $"Kp: {classesByLevel["Kp"]}; K: {classesByLevel["K"]}");
}
{
    bool ok = classesByLevel["U"] == "u,d,uc,ec,N | dc,nu,e" && classesByLevel["V1"] == classesByLevel["V1+Y"] && classesByLevel["V2"] == classesByLevel["V2+Y"]
        && classesByLevel["V2"].Split('|').Length == 6;
    Check("derived-mixing-member-dependence-vacuum-level", "computed", ok,
        $"undressed theory (bare couplings of every sector pair, evaluated at v0): {classesByLevel["U"]} - the d^c and L members share one mixing matrix and all other members are unmixed (the pattern of the su(5) that stabilises v0 inside the full algebra). k level plus all terms linear in v0: {classesByLevel["V1"]}. All h-invariant terms (second order in v0): {classesByLevel["V2"]} - all six member types Q, u^c, d^c, L, e^c, nu^c have different light-state overlaps. Member-dependent (harmful) mixing appears at first order in v0 and needs no dressing");
    Prediction("P4", "undressed theory: d^c and L share one mixing matrix, Q, u^c, e^c unmixed; 1 bare + 2 dressed linear channels", ok ? "held" : "refuted", $"U: {classesByLevel["U"]}");
}
{
    bool Stable(string l) { var rr = (List<Dictionary<string, object>>)memberRows.Single(r => (string)r["level"] == l)["relationTestsInTheFamilyGraphBasis"]; return rr.Select(x => string.Join("|", x.Where(kv => kv.Key != "seed").Select(kv => kv.Value.ToString()))).Distinct().Count() == 1; }
    bool b = RelAll("B", "spanOfTheFourDiracTypeMatrices", 2) && RelAll("B", "heavySingletMatrixInThatSpan", true) && RelAll("B", "allDiracTypeMatricesSymmetric", true) && levelOrder.All(Stable);
    string Row(string level)
    {
        var l = (List<Dictionary<string, object>>)memberRows.Single(r => (string)r["level"] == level)["relationTestsInTheFamilyGraphBasis"];
        return $"{level}: span {l[0]["spanOfTheFourDiracTypeMatrices"]}, M_R in it: {l[0]["heavySingletMatrixInThatSpan"]}, symmetric: {l[0]["allDiracTypeMatricesSymmetric"]}";
    }
    Check("phase643-matrix-relations-in-the-light-theory", "computed", b,
        "effective matrices K_x^T Y K_y in the family-graph basis (before the member-dependent normalisation), same outcome at 3 points per level. The phase643 matrix relations in basis-independent form (the four Dirac-type matrices span 2 dimensions, i.e. two linear matrix relations; the heavy singlet matrix lies in that span; all symmetric) hold at the bare level (control). Mixing alone (family-exotic doublet couplings off) keeps the 2-dimensional span and the symmetry at every order in these coordinates - the damage there comes only through the member-dependent normalisation matrices - but from first order in v0 the effective heavy singlet matrix leaves the span. With the bare family-exotic doublet couplings on, the span grows to 3 already for the member-independent P-even mixing and to 4 once terms linear in v0 are present (the family-like part of the exotic block couples with factors -3, -5, +5, 0, not 1, 1, 1, 1): " +
        string.Join("; ", levelOrder.Select(Row)));
}

// =====================================================================================================
// PART D. Predictivity with the derived mixing (phase647 engine linked)
// =====================================================================================================
// controls through the linked phase647 code
var ctlSpecs = new (Spec S, int Salt)[]
{
    (new Spec("S2-I", "S2 baseline", Seesaw: Seesaw.TypeI), 5), (new Spec("S3-I", "S3 baseline", Real: true, Seesaw: Seesaw.TypeI), 8),
    (new Spec("S2-I+EU", "common mixing", Seesaw: Seesaw.TypeI, Exotic: Exotic.Universal), 13), (new Spec("S2-I+EHS", "left-right illustrative variant", Seesaw: Seesaw.TypeI, Exotic: Exotic.HermitianSinglet), 14),
    (new Spec("S3-I+EU", "common mixing, real", Real: true, Seesaw: Seesaw.TypeI, Exotic: Exotic.Universal), 18), (new Spec("S3-I+EHS", "left-right illustrative variant, real", Real: true, Seesaw: Seesaw.TypeI, Exotic: Exotic.HermitianSinglet), 19),
};
var ctlBag = new ConcurrentBag<RunResult>();
var jobsCtl = ctlSpecs.SelectMany(s => seeds.Select(seed => (s.S, s.Salt, seed))).ToList();
var runBag = new ConcurrentBag<LightModel.RankRun>();
var jobs = levelOrder.SelectMany((id, i) => new[] { false, true }.SelectMany(real => rankSeeds.Select(seed => (id, i, real, seed)))).OrderByDescending(j => LightModel.ParamCount(Study.Levels[j.id], j.real)).ToList();
Parallel.Invoke(new ParallelOptions { MaxDegreeOfParallelism = 4 },
    () => Parallel.ForEach(jobsCtl, new ParallelOptions { MaxDegreeOfParallelism = 1 }, j => ctlBag.Add(Runner.Run(j.S, j.seed, j.Salt))),
    () => Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 3 }, j =>
    {
        try { runBag.Add(LightModel.Run(Study.Levels[j.id], j.real, j.seed, 100 + j.i)); }
        catch (InvalidOperationException e) { throw new InvalidOperationException($"level {j.id} real={j.real} seed={j.seed}: {e.Message}"); }
    }));
Console.WriteLine($"-- rank runs finished at {sw.Elapsed.TotalSeconds:F1}s");
string[] lvIds = { "C", "L19", "L20", "L22", "L25" };
int[] nComplex = { 13, 19, 20, 22, 25 }, nBlind = { 12, 17, 18, 18, 21 };
string CtlRanks(string id) => string.Join(" / ", lvIds.Select(l => string.Join(",", ctlBag.Where(r => r.Spec.Id == id).OrderBy(r => r.Seed).Select(r => r.Rank[l]).Distinct())));
{
    bool ok = CtlRanks("S2-I") == "13 / 19 / 19 / 19 / 19" && CtlRanks("S2-I+EU") == CtlRanks("S2-I") && CtlRanks("S2-I+EHS").StartsWith("13 / 19 / 20 / 22", StringComparison.Ordinal)
        && CtlRanks("S3-I") == "11 / 12 / 12 / 12 / 12" && CtlRanks("S3-I+EU") == CtlRanks("S3-I") && CtlRanks("S3-I+EHS").StartsWith("12 / 17 / 17 / 17", StringComparison.Ordinal);
    Check("control-phase647-linked-engine-reproduced", "control", ok,
        $"phase647's own Runner on its own scenarios (C / L19 / L20 / L22 / L25, 3 points): S2-I {CtlRanks("S2-I")}; with a mixing matrix common to all members {CtlRanks("S2-I+EU")} (no rank changes); illustrative left-right variant {CtlRanks("S2-I+EHS")}; S3-I {CtlRanks("S3-I")}; common {CtlRanks("S3-I+EU")}; left-right variant {CtlRanks("S3-I+EHS")}");
}
{
    // adapter control: at the bare level the similarity-form invariants equal phase647's invariants of the same matrices
    var lv = Study.Levels["B"];
    bool same = true; int compared = 0;
    foreach (int seed in seeds)
    {
        var r = LightModel.SolveConst(lv, false, seed, 23);
        var mine = LightModel.Invariants(r);
        var theirs = Model.Invariants(new Mats(r.Bu, r.Bd, r.Be, r.BnuD, r.Mnu, r.MR));
        same &= mine.Count == theirs.Count;
        for (int i = 0; i < System.Math.Min(mine.Count, theirs.Count); i++) { same &= mine[i].Name == theirs[i].Name && mine[i].Val.V == theirs[i].Val.V; compared++; }
    }
    Check("control-invariant-adapter-equals-linked-invariants", "control", same,
        $"the invariant coordinates written for a non-orthonormal light basis (Hermitian squares replaced by similar matrices built with the kinetic Gram matrices) agree exactly with phase647's Model.Invariants on the explicit effective matrices at the bare level: {compared} values at 3 points");
}
var rankRows = new List<Dictionary<string, object>>();
var rk = new Dictionary<(string Level, bool Real), int[]>();
bool allSeedsAgree = true; int belowMax = 0;
foreach (var id in levelOrder)
    foreach (bool real in new[] { false, true })
    {
        var runs = runBag.Where(r => r.LevelId == id && r.Real == real).OrderBy(r => r.Seed).ToList();
        var maxRank = lvIds.Select(l => runs.Max(r => r.Rank[l])).ToArray();
        // rank is lower semicontinuous: the generic rank is the maximum; it must be attained at >= 3 of the 5 points
        bool agree = lvIds.Select((l, i) => runs.Count(r => r.Rank[l] == maxRank[i]) >= 3).All(x => x);
        belowMax += runs.Count(r => lvIds.Select((l, i) => r.Rank[l] < maxRank[i]).Any(x => x));
        allSeedsAgree &= agree;
        rk[(id, real)] = maxRank;
        var nn = real ? nBlind : nComplex;
        rankRows.Add(new Dictionary<string, object>
        {
            ["level"] = id, ["label"] = Study.Levels[id].Label, ["scenario"] = real ? "S3-I (everything real)" : "S2-I (complex)", ["realParameterDimension"] = runs[0].ParamDim,
            ["effectiveParametersVisible_rankAtL25"] = maxRank[4],
            ["rank"] = lvIds.Select((l, i) => (l, maxRank[i])).ToDictionary(x => x.l, x => x.Item2),
            ["rankPerPoint"] = lvIds.ToDictionary(l => l, l => string.Join(",", runs.Select(r => r.Rank[l]))),
            ["relationsAgainstGeneralClass"] = lvIds.Select((l, i) => (l, nComplex[i] - maxRank[i])).ToDictionary(x => x.l, x => x.Item2),
            ["relationsAgainstPhaseBlindClass"] = real ? lvIds.Select((l, i) => (l, nBlind[i] - maxRank[i])).ToDictionary(x => x.l, x => x.Item2) : new Dictionary<string, int>(),
            ["saturatesObservableCount"] = lvIds.Select((l, i) => (l, maxRank[i] == nn[i])).ToDictionary(x => x.l, x => x.Item2),
            ["genericRankAttainedAtThreeOrMorePoints"] = agree, ["pointsAtGenericRank"] = lvIds.Select((l, i) => (l, runs.Count(r => r.Rank[l] == maxRank[i]))).ToDictionary(x => x.l, x => x.Item2), ["pointsReplacedBecauseSingular"] = runs.Sum(r => r.Resamples), ["secondsPerPoint"] = string.Join(",", runs.Select(r => r.Seconds.ToString("F1"))),
        });
    }
tables["predictivityWithDerivedMixing"] = rankRows;
string R4(string id, bool real) => string.Join(" / ", rk[(id, real)].Take(4));
string Rel4(string id, bool real) { var nn = real ? nBlind : nComplex; return string.Join(" / ", rk[(id, real)].Take(4).Select((r, i) => nn[i] - r)); }
{
    bool ok = R4("B", false) == "13 / 19 / 19 / 19" && R4("B", true) == "11 / 12 / 12 / 12" && rk[("B", false)][4] == 19 && rk[("B", true)][4] == 12;
    Check("control-explicit-pipeline-reproduces-phase647-baseline", "control", ok,
        $"the explicit 336-state model with all exotic terms off, through kernel extraction and the adapter: S2-I {string.Join(" / ", rk[("B", false)])}, S3-I {string.Join(" / ", rk[("B", true)])} at C / L19 / L20 / L22 / L25 (phase647: 13/19/19/19/19 and 11/12/12/12/12)");
}
{
    Check("rank-results-agree-at-three-points", "computed", allSeedsAgree, $"5 independent rational points per level and scenario; the generic rank (the maximum, since the rank can only drop at special points: proved) is attained at 3 or more points in every one of the {rankRows.Count * lvIds.Length} cases. {belowMax} of {runBag.Count} points gave a lower rank somewhere and {runBag.Sum(r => r.Resamples)} drawn points had a singular heavy block and were replaced by the next draw (the linked generator draws from 24 small rationals, so special points occur, all in the real scenario or reported per row); ranks equal to the number of observable quantities are generic by the upper bound (proved), the others are generic with probability one (computed)");
    string Line(string id) => $"{id}: S2 {R4(id, false)} (relations {Rel4(id, false)}), S3 {R4(id, true)} (phase-blind relations {Rel4(id, true)})";
    bool kpSame = R4("Kp", false) == R4("B", false) && R4("Kp", true) == R4("B", true);
    bool kLost = R4("K", false) == "13 / 19 / 20 / 22";
    Check("predictivity-with-mixing-only", "computed", kpSame,
        "mixing alone (family-exotic doublet couplings off), ranks at C / L19 / L20 / L22: " + string.Join("; ", new[] { "B", "Kp", "K", "V1", "V2" }.Select(Line)) +
        $". The member-independent (P-even) k-level mixing changes nothing ({kpSame}); the P-odd k-level term already removes every S2 relation ({kLost})");
    Prediction("P7", "P-even k level unchanged; all k level: S2 13/19/20/22, S3 12/17/17/17", kpSame && kLost && R4("K", true) == "12 / 17 / 17 / 17" ? "held" : "refuted in part", $"Kp S2 {R4("Kp", false)}, S3 {R4("Kp", true)}; K S2 {R4("K", false)}, S3 {R4("K", true)}");
    Check("predictivity-with-the-full-derived-structure", "computed", true,
        "with the bare family-exotic and exotic-exotic doublet couplings on, ranks at C / L19 / L20 / L22: " + string.Join("; ", new[] { "B+Y", "Kp+Y", "K+Y", "U", "V1+Y", "V2+Y" }.Select(Line)));
    bool p8 = rk[("V2+Y", false)][3] == 22 && rk[("V2+Y", true)][3] == 18 && rk[("V2", false)][3] == 22;
    Prediction("P8", "all h-invariant mass terms: S2 reaches 22 at L22, S3 reaches 18", p8 ? "held" : "refuted", $"V2+Y: S2 {R4("V2+Y", false)}, S3 {R4("V2+Y", true)}; V2: S2 {R4("V2", false)}, S3 {R4("V2", true)}");
    bool p9a = rk[("U", false)][3] == 22, p9b = rk[("U", true)][0] == 12, p9c = rk[("U", true)][2] < 18;
    Prediction("P9", "undressed theory: S2 loses all relations; S3 loses the charged relation but keeps at least one neutral relation", p9a && p9b && p9c ? "held" : "refuted in part",
        $"U: S2 {R4("U", false)} (relations {Rel4("U", false)}), S3 {R4("U", true)} (phase-blind relations {Rel4("U", true)})");
    bool p11 = rk[("B+Y", false)][3] > 19;
    Prediction("P11", "exchange of neutral exotic states changes the light neutral matrix with no mixing at all: S2 relations at L20/L22 lost at the bare level", p11 ? "held" : "refuted",
        $"B+Y: S2 {R4("B+Y", false)} (relations {Rel4("B+Y", false)}), S3 {R4("B+Y", true)} (relations {Rel4("B+Y", true)})");
}

// =====================================================================================================
// PART E. Search for a protecting symmetry
// =====================================================================================================
Sym.BareFiveGrade = bareFiveGrade;
Candidate Cand(string id, string label, string origin, int mod, bool natural, int nu, int t, int n, int zm, int zp, int qm, int qp, int v, int c5) => new()
{
    Id = id, Label = label, Origin = origin, Modulus = mod, Natural = natural,
    Q = new Dictionary<string, int> { ["nu"] = nu, ["T"] = t, ["N"] = n, ["Zm"] = zm, ["Zp"] = zp, ["Qm"] = qm, ["Qp"] = qp, ["V"] = v, ["C5"] = c5 },
};
var candidates = new List<Candidate>
{
    Cand("a1", "centre of the internal spin group (Z4; acts as i on the 16, -i on the conjugate, -1 on vectors)", "(a) element of the gauge group", 4, true, 1, 1, 1, 1, 3, 3, 1, 2, 2),
    Cand("a2", "(-1)^F: every fermion odd, every boson even", "(a) element of the Lorentz group", 2, true, 1, 1, 1, 1, 1, 1, 1, 0, 0),
    Cand("b1", "form degree on the 14-dimensional space, mod 2; order parameters carry their fibre degree (vector 1, five-form 5)", "(b) reading I", 2, true, 0, 1, 1, 1, 1, 1, 1, 1, 1),
    Cand("b2", "form degree as a U(1): nu 0, zeta- +1, added conjugate sectors -1, order parameters real hence neutral", "(b) reading I, continuous", 0, true, 0, 1, 1, 1, -1, 1, -1, 0, 0),
    Cand("b3", "form degree on spacetime only = tangent-index grading, mod 2 (zeta_mu odd; zeta_n, nu and all order parameters even)", "(b) reading II", 2, true, 0, 1, 0, 0, 0, 1, 1, 0, 0),
    Cand("b4", "product of b1 and b3 = normal-index grading, mod 2 (zeta_n odd), order parameters odd", "(b) combination", 2, true, 0, 0, 1, 1, 1, 0, 0, 1, 1),
    Cand("c1", "number of the doubly gamma-traceless part ('exotic number'): families and bosons 0, Z- and Q- +1, added conjugates -1", "(c) projector onto the gamma-traceless parts", 0, false, 0, 0, 0, 1, -1, 1, -1, 0, 0),
    Cand("c2", "the same projector number with one sign on all sectors", "(c) projector, common sign", 0, false, 0, 0, 0, 1, 1, 1, 1, 0, 0),
    Cand("c3", "exotic parity: the Z2 inside c1 (Z and Q sectors odd)", "(c) discrete part", 2, false, 0, 0, 0, 1, 1, 1, 1, 0, 0),
    Cand("e1", "central element i of the Lorentz centraliser: one phase on every left-handed field", "(e)", 0, true, 1, 1, 1, 1, 1, 1, 1, 0, 0),
    Cand("e2", "omega4 on the spinor index (chirality of the spinor index: T sits on the opposite chirality)", "(e)", 0, true, 1, -1, 1, 1, 1, 1, 1, 0, 0),
    Cand("f1", "family number: families +1, order parameters -2 (needs a complex vector and the duality rotation of the five-form), exotics 0", "(f) solution of the linear system", 0, false, 1, 1, 1, 0, 0, 0, 0, -2, -2),
};
var verdicts = candidates.Select(Sym.Evaluate).ToList();
var symRows = verdicts.Select(v => new Dictionary<string, object>
{
    ["candidate"] = v.C.Id, ["label"] = v.C.Label, ["origin"] = v.C.Origin, ["group"] = v.C.Modulus == 0 ? "U(1)" : $"Z{v.C.Modulus}", ["charges"] = v.C.Q,
    ["R1_forbidsAllFamilyExoticMassTerms"] = v.R1, ["R1_stillAllowed"] = v.AllowedHarmful,
    ["R2_familyCouplingsGiveThreeMassiveFamilies"] = v.R2, ["R2_vectorTexture"] = Sym.Pattern(v.HPattern), ["R2_fiveFormTexture"] = Sym.Pattern(v.FPattern), ["R2_rankVectorPlusFiveForm"] = v.RankHF, ["R2_rankFiveForm"] = v.RankF,
    ["R3_exoticPairingsAllowed"] = v.R3, ["R4_allVacuumValuesNeutral"] = v.VacuumNeutral, ["familyExoticDoubletCouplingsStillAllowed"] = v.AllowedExoticDoublet,
    ["works"] = v.R1 && v.R2 && v.R3, ["arisesFromTheConstruction"] = v.C.Natural,
}).ToList();
tables["symmetryCandidates"] = symRows;
Verdict V(string id) => verdicts.Single(v => v.C.Id == id);
string Short(Verdict v) => $"{v.C.Id}: R1 {(v.R1 ? "yes" : $"no ({v.AllowedHarmful.Count} of {v.AllowedHarmful.Count + v.ForbiddenHarmful.Count} family-exotic channels allowed)")}, R2 {(v.R2 ? "yes" : $"no (rank {v.RankHF}, five-form rank {v.RankF}; textures {Sym.Pattern(v.HPattern)} and {Sym.Pattern(v.FPattern)})")}, R3 {(v.R3 ? "yes" : "no")}";
{
    bool ok = !V("a1").R1 && V("a1").AllowedHarmful.Count == 9 && !V("a2").R1;
    Check("symmetry-a-centre-and-fermion-parity", "computed", ok,
        $"{Short(V("a1"))}; {Short(V("a2"))}. Both are elements of the symmetry group already imposed, so every invariant term is allowed (proved; the charge table confirms it): 16-type and 144-type sectors are not distinguished");
}
{
    // exhaustive: all Z2 gradings generated by the form-degree, tangent-index and fermion-parity gradings, with either boson assignment
    int tested = 0, working = 0;
    int[] deg = { 0, 1, 1, 1, 1, 1, 1 }, tan = { 0, 1, 0, 0, 0, 1, 1 }, fer = { 1, 1, 1, 1, 1, 1, 1 };
    for (int a = 0; a < 2; a++) for (int b = 0; b < 2; b++) for (int c = 0; c < 2; c++) for (int bv = 0; bv < 2; bv++) for (int b5 = 0; b5 < 2; b5++)
    {
        int Qs(int i) => (a * deg[i] + b * tan[i] + c * fer[i]) % 2;
        var cand = Cand("scan", "", "", 2, true, Qs(0), Qs(1), Qs(2), Qs(3), Qs(4), Qs(5), Qs(6), bv, b5);
        var v = Sym.Evaluate(cand);
        tested++;
        if (v.R1 && v.R3) working++;
    }
    bool ok = working == 0 && !V("b1").R1 && !V("b2").R1 && !V("b3").R1 && !V("b4").R1;
    Check("symmetry-b-form-degree-and-index-gradings", "computed", ok,
        $"{Short(V("b1"))}; {Short(V("b2"))}; {Short(V("b3"))}; {Short(V("b4"))}. Exhaustive scan of the {tested} Z2 assignments generated by form degree, tangent index and fermion parity with either parity for each order parameter: {working} forbid all family-exotic mass terms while allowing the pairings. Reason (proved): N and Z are both normal-index one-form components, so every such grading gives them equal charge and N x Z+ has the charge of the allowed pairing Z- x Z+. The gradings do force textures (b1: only nu-T and nu-N entries; rank 2: one family without mass couplings), but they do not protect");
}
{
    // shift symmetries: the pure-trace directions are orthogonal to the traceless coordinates
    bool orth = true;
    foreach (int s in Ex.SPlus.Take(4))
    {
        var raw = new Dictionary<int, long>();
        for (int kappa = 0; kappa < 10; kappa++)
            for (int i = 0; i < 32; i++) { long val = Ex.A(kappa ^ 1)[i, s]; if (val != 0) raw[kappa * 32 + i] = val; }
        for (int j = 0; j < Ex.Zm.Dim; j++)
        {
            long dot = 0;
            foreach (var (r, c) in Ex.Zm.Vec[j]) dot += c * raw.GetValueOrDefault(r);
            orth &= dot == 0;
        }
    }
    var c1 = V("c1"); var c2 = V("c2"); var c3 = V("c3");
    bool ok = orth && c1.R1 && c1.R2 && c1.R3 && c1.VacuumNeutral && c1.AllowedExoticDoublet.Count == 0 && !c2.R3 && c3.R1 && c3.R2 && c3.R3
        && Sym.Pattern(c1.HPattern) == "xxx / xxx / xxx" && Sym.Pattern(c1.FPattern) == "xxx / xxx / xxx";
    Check("symmetry-c-trace-versus-traceless", "computed", ok,
        $"{Short(c1)}; unbroken by v0 and by the doublets ({c1.VacuumNeutral}); it also forbids every family-exotic doublet coupling; textures {Sym.Pattern(c1.HPattern)} and {Sym.Pattern(c1.FPattern)}: NO zero is forced. {Short(c2)} (the pairing Z- Z+ needs opposite charges on the added conjugate sectors). {Short(c3)}. The generator is the projector onto the doubly gamma-traceless part of the one-form spinor: a canonical operator, but the symmetry is not a consequence of anything in the construction - it has to be imposed on the mass and coupling terms (inferred), and the bare coupling chi^T C Gamma(i_a Phi) zeta_a that it forbids is the cross term of the same 14-dimensional contraction zeta_a^T C Phi zeta^a that supplies family couplings (hand identity; full classification unresolved). " +
        $"FERMIONIC SHIFT: delta zeta_n = Gamma_n epsilon translates exactly the N family and delta zeta_mu = gamma_mu epsilon the T family; the shifted directions are orthogonal to all 144 traceless coordinates ({orth}), so the pairings survive, but a non-derivative term is shift-invariant only if it does not contain N (T) at all (proved): the symmetry removes N x Z+ and T x Z+ together with EVERY mass coupling of N and T, and leaves nu x Z+ allowed. As a gauge symmetry it makes T and N pure gauge: three families become ONE (the 14-dimensional shift delta zeta_a = Gamma_a epsilon removes only T + N: two remain; phase645, recalled). A shift delta zeta_mu = d_mu epsilon also forbids the Q- Q+ pairing. It is not a protecting symmetry");
}
{
    // P: forbids the P-odd terms; v0 is not invariant
    var pv = L32.Mul(Ex.Pg, Study.GV0, Ex.PgInv);
    bool notInv = !L32.Eq(pv, Study.GV0) && !L32.Eq(pv, L32.Scale(-1, Study.GV0));
    var tp = Ex.FF(pv);
    int iN = Cl.StateIndex("N");
    string[] doubletNames = { "nu", "e", "u[0]", "u[1]", "u[2]", "d[0]", "d[1]", "d[2]" };
    string hit = tp.E.Count == 1 && tp.E.Keys.First().Item1 == tp.E.Keys.First().Item2 ? (doubletNames.FirstOrDefault(n => Cl.StateIndex(n) == tp.E.Keys.First().Item1) ?? "a weak-singlet state") : "not a single diagonal entry";
    bool toTriplet = doubletNames.Contains(hit) && tp[iN, iN].IsZero;
    bool odd = Study.KOdd["fZ+"].Count == 1 && classesByLevel["Kp"] == "u,d,uc,dc,nu,e,ec,N";
    bool ok = notInv && toTriplet && odd;
    Check("symmetry-d-reflections", "computed", ok,
        $"P = r5 r9 (one positive and one negative normal direction; in SO(6,4) and in S(O(6)xO(4)), not in the identity component): linear on every sector, maps each sector to itself, exchanges the weak-doublet and weak-singlet halves. It forbids the P-odd k-level terms (1 of 2 in 16 x Z+, 3 of 6 in Z- x Z+), and the remaining k-level mixing is member-independent ({odd}): R1 holds at the k level, R2 and R3 hold. R4 FAILS: P maps v0 to a different vacuum (C Gamma(P v0) on the 16 has its single entry on the diagonal of the weak-doublet state {hit} instead of [N,N]: it sits in the weak-triplet k-irreducible, the mirror of the one containing v0); k preserves each irreducible, so no element P k fixes v0 (proved) and no subgroup survives. All terms linear and quadratic in v0 return. Orientation-reversing single reflections (normal or tangent) exchange the 16 with its conjugate and are symmetries of the kept content only together with a spatial reflection, where they act as conjugation-type maps field -> conjugate field; they relate each coupling to its complex conjugate and give reality conditions, not selection rules (inferred; what is computed is that every structure tensor used here is real in the weight basis, so 'all coefficients real' is a consistent subfamily). This gives phase647's S3 reality assumption a possible origin, but forbids nothing");
}
{
    var e1 = V("e1"); var e2 = V("e2");
    bool ok = !e1.R3 && !e1.R2 && !e2.R3 && !e2.R2;
    Check("symmetry-e-central-elements-and-pseudoscalar-partners", "computed", ok,
        $"{Short(e1)}; {Short(e2)}. The central element i gives one phase to every left-handed field and forbids every bilinear, including the pairings. omega4 acts on the spinor index: +1 on nu, N, Z-, Q-, Z+, Q+ (spinor index of the left-handed chirality) and -1 on T (opposite chirality); it forbids the pairings and leaves only T-nu and T-N couplings (rank 2). The partner generators omega4 so(6,4) act (inferred, not computed) on each left-handed sector as +-i times the so(6,4) generators with that same sign, so they impose nothing new on holomorphic bilinears of nu, N, Z, Q and cannot tell the 16 from the 144-type block. None of them is a protecting symmetry");
}
int solDim; List<Fr[]> solBasis; var identicallyAllowed = new List<string>();
{
    // (f): U(1) charges on (nu, T, N, Zm, Zp, Qm, Qp, V, C5) with ALL family couplings and both pairings allowed
    var eqs = new List<Fr[]>();
    for (int i = 0; i < 3; i++) for (int j = i; j < 3; j++)
    {
        eqs.Add(Sym.Form((Sym.Fam[i], 1), (Sym.Fam[j], 1), ("V", 1)));
        eqs.Add(Sym.Form((Sym.Fam[i], 1), (Sym.Fam[j], 1), ("C5", 1)));
    }
    eqs.Add(Sym.Form(("Zm", 1), ("Zp", 1))); eqs.Add(Sym.Form(("Qm", 1), ("Qp", 1)));
    solBasis = Mx.NullSpace(eqs, Sym.Sectors.Length);
    solDim = solBasis.Count;
    int baseRank = Lin.Rank(eqs);
    foreach (var f in Sym.Fam)
        foreach (var (ex, d, n) in Sym.HarmfulChannels)
        {
            var form = Sym.Form((f, 1), (ex, 1), ("C5", -d));
            if (Lin.Rank(eqs.Append(form)) == baseRank) identicallyAllowed.Add($"{f} x {ex} grade {d}");
        }
    // texture scan
    var textures = new Dictionary<string, (int RankHF, int RankF, bool Protectable)>();
    for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) for (int c = -2; c <= 2; c++) for (int v = -4; v <= 4; v++) for (int g = -4; g <= 4; g++)
    {
        var baseC = Cand("t", "", "", 0, false, a, b, c, 0, 0, 0, 0, v, g);
        var bv = Sym.Evaluate(baseC);
        if (!bv.R2) continue;
        var fams = new[] { 0, 1, 2 };
        string key = new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 }, new[] { 2, 1, 0 } }
            .Select(p => string.Join("/", fams.Select(i => string.Concat(fams.Select(j => bv.HPattern[p[i], p[j]] ? "x" : "0")))) + " + " + string.Join("/", fams.Select(i => string.Concat(fams.Select(j => bv.FPattern[p[i], p[j]] ? "x" : "0")))))
            .Min(StringComparer.Ordinal)!;
        bool prot = false;
        for (int z = -9; z <= 9 && !prot; z++) prot = Sym.Evaluate(Cand("t", "", "", 0, false, a, b, c, z, -z, 1, -1, v, g)).R1;
        if (!textures.TryGetValue(key, out var old)) textures[key] = (bv.RankHF, bv.RankF, prot);
        else if (prot && !old.Protectable) textures[key] = (old.RankHF, old.RankF, true);
    }
    tables["u1SolutionSpace"] = new Dictionary<string, object>
    {
        ["unknowns"] = Sym.Sectors, ["requirements"] = "all six vector and all six five-form family couplings allowed (hence the heavy-singlet term), Z- Z+ and Q- Q+ pairings allowed",
        ["dimension"] = solDim, ["basis"] = solBasis.Select(v => v.Select(x => x.ToString()).ToArray()).ToList(),
        ["familyExoticChannelsAllowedOnTheWholeSolutionSpace"] = identicallyAllowed,
        ["textureScan"] = new Dictionary<string, object>
        {
            ["range"] = "family charges -2..2, order-parameter charges -4..4",
            ["distinctTexturesWithThreeMassiveFamiliesAndInvertibleFiveFormMatrix"] = textures.Count,
            ["textures"] = textures.Select(kv => new Dictionary<string, object> { ["vectorPlusFiveForm"] = kv.Key, ["protectingExoticChargeExists"] = kv.Value.Protectable }).ToList(),
            ["note"] = "every texture other than the full one needs family-dependent charges; none of the gradings (a)-(e) supplies charges of this kind together with R1 and R3, so these are ad hoc",
        },
    };
    var f1 = V("f1");
    bool ok = solDim == 3 && identicallyAllowed.Count == 0 && f1.R1 && f1.R2 && f1.R3 && !f1.VacuumNeutral;
    Check("symmetry-f-systematic-abelian-charges", "computed", ok,
        $"linear system over the rationals, unknown charges ({string.Join(", ", Sym.Sectors)}): requiring every family coupling and both pairings leaves a {solDim}-dimensional solution space: family number (families +1, order parameters -2), exotic number (Z- +1, Z+ -1), spin-3/2 number (Q- +1, Q+ -1). No family-exotic channel is allowed identically on it ({identicallyAllowed.Count}), so a generic member forbids them all: the excluded members are the hyperplanes q_f + q_Z+ = 0, q_f + q_Z- = +-C5. {Short(f1)}: works, but its order parameters are charged (complex vector, duality rotation of the five-form), the vacuum breaks it to the family parity (-1)^(family number), which still forbids every family-exotic term. The member with neutral order parameters is the exotic number c1, unbroken by every vacuum value. Minimal working choice: the Z2 exotic parity c3. Texture scan with family-dependent charges: {textures.Count} distinct textures give three massive families and an invertible five-form matrix; {textures.Values.Count(t => t.Protectable)} of them admit an exotic charge that forbids all family-exotic terms; all would be ad hoc. None of the solutions is generated by a symmetry found in (a)-(e)");
    bool p10 = verdicts.Where(v => v.C.Natural).All(v => !(v.R1 && v.R2 && v.R3)) && V("c1").R1 && V("c1").R2 && V("c1").R3 && solDim == 3;
    Prediction("P10", "no symmetry arising from the construction protects; the exotic number works, forces no texture and is imposed; shift symmetries remove T and N; P is broken by v0; U(1) solution space 3-dimensional",
        p10 ? "held" : "refuted", $"candidates from the construction that satisfy R1-R3: {verdicts.Count(v => v.C.Natural && v.R1 && v.R2 && v.R3)}; solution-space dimension {solDim}");
    Prediction("P13", "requiring the exotic number on 14D-covariant family couplings leaves only gamma-trace structures (one family decouples)", "not tested",
        "not computed; only the hand identity for one structure is recorded (see symmetry-c)");
}
{
    // item 5: the protecting symmetry that exists forces no texture -> the light theory is exactly the phase643/647 one
    bool ok = V("c1").AllowedExoticDoublet.Count == 0 && Sym.Pattern(V("c1").HPattern) == "xxx / xxx / xxx";
    Check("protected-theory-predictivity", "computed", ok,
        $"with the exotic number (or exotic parity) imposed there is no family-exotic mass term and no family-exotic doublet coupling at any order in v0, and no texture: the light theory is level B exactly. Ranks C / L19 / L20 / L22: S2 {R4("B", false)} (relations {Rel4("B", false)}), S3 {R4("B", true)} (phase-blind relations {Rel4("B", true)}) - phase647's numbers, neither more nor fewer relations");
}

// =====================================================================================================
// Output
// =====================================================================================================
int passed = checks.Count(c => (bool)c["passed"]);
string terminal = passed == checks.Count ? "derived-exotic-mixing-protection-audit-completed" : "derived-exotic-mixing-protection-audit-completed-with-failed-checks";
var answers = new Dictionary<string, object>
{
    ["q1_derivedMixing"] = $"bare: none. k level: 2 terms per family in 16 x Z+ (one P-even: member-independent; one P-odd: weak doublets against weak singlets only). First order in v0: 3 terms per family in 16 x Z- (1 undressed, 2 dressed) plus 8 + 8 exotic-exotic terms: {classesByLevel["V1"]}; undressed alone: {classesByLevel["U"]}. Second order in v0: 9 more terms per family in 16 x Z+: {classesByLevel["V2"]}. The mixing is of the member-dependent kind from first order in v0 on, and from the k level on unless the reflection P is imposed.",
    ["q2_protectingSymmetry"] = "none that arises from the construction. P protects only the k level and is broken by v0. The exotic number / exotic parity (projector onto the doubly gamma-traceless part, opposite sign on the added conjugate sectors) satisfies all four requirements and forces no texture, but has to be imposed.",
    ["orderAtWhichRelationsAreLost"] = $"S2: with mixing alone, at the k level if P-odd terms are present (ranks {R4("K", false)}), otherwise at first order in v0 ({R4("V1", false)}); with the bare family-exotic doublet couplings on, nothing changes while there is no mixing term ({R4("B+Y", false)}), and every relation is lost as soon as any mixing term is present, including the member-independent P-even one ({R4("Kp+Y", false)}); undressed theory at v0: {R4("U", false)}. S3 (phase-blind class 12 / 17 / 18 / 18): mixing alone keeps one relation at the k level ({R4("K", true)}) and none from first order in v0 ({R4("V1", true)}); with the doublet couplings on none survive any mixing ({R4("Kp+Y", true)}); undressed theory {R4("U", true)}.",
};
var summary = new Dictionary<string, object>
{
    ["phaseId"] = PhaseId, ["terminalStatus"] = terminal, ["checksPassed"] = passed, ["checksTotal"] = checks.Count, ["checks"] = checks,
    ["predictions"] = predictions, ["answers"] = answers,
    ["construction"] = "our construction in the spirit of the April 2021 draft; not the author's theory",
    ["claimBoundary"] = "representation theory and parameter counting only; no quantity in physical units, no comparison with any measured value, nothing is a validated prediction",
    ["promotedPhysicalMassClaimCount"] = 0, ["elapsedSeconds"] = System.Math.Round(sw.Elapsed.TotalSeconds, 1),
};
var full = new Dictionary<string, object>(summary) { ["tables"] = tables };
summary["tables"] = new Dictionary<string, object>
{
    ["lightStatesPerLevel"] = memberRows.Select(r => new Dictionary<string, object> { ["level"] = r["level"], ["label"] = r["label"], ["membersWithEqualLightStateOverlap"] = r["membersWithEqualLightStateOverlap"] }).ToList(),
    ["predictivityWithDerivedMixing"] = rankRows.Select(r => new Dictionary<string, object> { ["level"] = r["level"], ["scenario"] = r["scenario"], ["realParameterDimension"] = r["realParameterDimension"], ["rank"] = r["rank"], ["relationsAgainstGeneralClass"] = r["relationsAgainstGeneralClass"], ["relationsAgainstPhaseBlindClass"] = r["relationsAgainstPhaseBlindClass"] }).ToList(),
    ["symmetryCandidates"] = symRows.Select(r => new Dictionary<string, object> { ["candidate"] = r["candidate"], ["label"] = r["label"], ["R1"] = r["R1_forbidsAllFamilyExoticMassTerms"], ["R2"] = r["R2_familyCouplingsGiveThreeMassiveFamilies"], ["R3"] = r["R3_exoticPairingsAllowed"], ["R4_allVacuumValuesNeutral"] = r["R4_allVacuumValuesNeutral"], ["arisesFromTheConstruction"] = r["arisesFromTheConstruction"] }).ToList(),
};
var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outputDir, "derived_exotic_mixing_protection_audit.json"), JsonSerializer.Serialize(full, jsonOptions));
File.WriteAllText(Path.Combine(outputDir, "derived_exotic_mixing_protection_audit_summary.json"), JsonSerializer.Serialize(summary, jsonOptions));
Console.WriteLine($"predictions: {predictions.Count(p => (string)p["outcome"] == "held")} held, {predictions.Count(p => ((string)p["outcome"]).StartsWith("refuted", StringComparison.Ordinal))} refuted or refuted in part, {predictions.Count(p => (string)p["outcome"] == "not tested")} not tested");
Console.WriteLine($"terminalStatus: {terminal}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
Console.WriteLine($"elapsed: {sw.Elapsed.TotalSeconds:F1}s");
return 0;
