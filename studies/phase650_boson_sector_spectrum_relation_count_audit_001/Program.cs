using System.Diagnostics;
using System.Text.Json;
using Phase633;
using Phase639;
using Phase650;
using Du = Phase647.Du;
using Rng = Phase647.Rng;
using S641 = Phase641.Study;
using F5 = Phase641.F5;
using WeylCounter = Phase641.WeylCounter;

// Phase650: boson-sector spectrum and relation count of the completed construction.
// OUR construction in the spirit of the April 2021 draft; not the author's theory.
// Exact rational arithmetic only. Tree level, abstract units; no measured value is used or predicted.

const string PhaseId = "phase650-boson-sector-spectrum-relation-count-audit";
const string StudyDir = "studies/phase650_boson_sector_spectrum_relation_count_audit_001";
string outputDir = Path.Combine(Directory.Exists(StudyDir) ? StudyDir : AppContext.BaseDirectory, "output");
Directory.CreateDirectory(outputDir);

var sw = Stopwatch.StartNew();
var rep = new Report();
var tables = rep.Tables;
Fr Q(long n, long d = 1) => Fr.Of(n, d);
string S(Fr x) => x.ToString();
string Sc5Types() => "(3,2)|Y|=1/6 and (3,2)|Y|=7/6 only";
void Stamp(string what) => Console.WriteLine($"-- {what}: {sw.Elapsed.TotalSeconds:F1}s");

try
{
    // =====================================================================================================
    // 0. Linked setup: phase641 parts 1-4 (decomposition, stabiliser, invariant counts, quartics, Hessians)
    // =====================================================================================================
    var rep641 = new Report();
    var savedOut = Console.Out;
    Console.SetOut(TextWriter.Null);
    try
    {
        S641.Part1(rep641); S641.Part2(rep641); S641.Part3(rep641); S641.Part4(rep641);
    }
    finally { Console.SetOut(savedOut); }
    Alg.Init();
    Stamp("linked phase641 setup");

    rep.Check("control-phase641-stabiliser-and-linked-checks-reproduced",
        rep641.Checks.All(c => c.Passed) && S641.Stab.Count == 12 && S641.RankOf(S641.OrbitV0) == 9 && S641.RankCurv == 5 && S641.RelationCount == 2,
        $"linked phase641 parts 1-4 re-executed: {rep641.Checks.Count(c => c.Passed)}/{rep641.Checks.Count} of its checks pass; stabiliser of v0 in k has dimension {S641.Stab.Count} (su(3)+su(2)_L+u(1)_Y), orbit dimension {S641.RankOf(S641.OrbitV0)}; W-block curvature map rank {S641.RankCurv} with {S641.RelationCount} relations");

    var cm = new Phase640.CosetModel(6, 4);
    var inInv = Mx.Inertia(cm.GramInv);
    var inAd0 = Mx.Inertia(cm.GramAd0);
    bool genIn = Alg.Gen.All(cm.InAlgebra) && Mx.Rank(Alg.Gen.Select(Mx.Flat)) == 45;
    int[] blockDims = Enumerable.Range(0, 4).Select(b => Alg.GenBlock.Count(x => x == b)).ToArray();
    bool sym = Enumerable.Range(0, 45).All(a => Alg.GenBlock[a] == 3 ? Mx.Eq(Alg.Gen[a], Mx.T(Alg.Gen[a])) : Mx.Eq(Alg.Gen[a], Mx.Scale(Q(-1), Mx.T(Alg.Gen[a]))));
    rep.Check("control-phase640-compact-noncompact-split-21-plus-24-reproduced",
        cm.CompactIdx.Length == 21 && cm.NonCompactIdx.Length == 24 && inInv == (21, 24, 0) && inAd0 == (45, 0, 0) && genIn && sym && blockDims.SequenceEqual(new[] { 15, 3, 3, 24 }),
        $"linked phase640 CosetModel(6,4): compact {cm.CompactIdx.Length}, non-compact {cm.NonCompactIdx.Length}; invariant form inertia {Lx.I3(inInv)}, dressed form at the base point {Lx.I3(inAd0)}; the 45 adapted generators used here lie in the phase640 algebra and span it ({genIn}); blocks so(6), su(2)_L, su(2)_R, p = {string.Join(",", blockDims)}; compact generators antisymmetric, non-compact symmetric ({sym})");

    // representation property of the Lambda^5 action including non-compact generators
    {
        var probe = Alg.ToFr(new Phase641.Lcg(650).Vector(F5.Dim, -2, 2));
        var probe2 = Alg.ToFr(new Phase641.Lcg(651).Vector(F5.Dim, -2, 2));
        bool repOk = true, agree = true, symAct = true;
        var pairs = new List<(int, int)>();
        for (int i = 0; i < 45; i += 4) for (int j = i + 1; j < 45; j += 5) pairs.Add((i, j));
        foreach (var (i, j) in pairs)
        {
            var lhs = Alg.Act5(Mx.Comm(Alg.Gen[i], Alg.Gen[j]), probe);
            var x = Alg.Act5(Alg.Gen[i], Alg.Act5(Alg.Gen[j], probe));
            var y = Alg.Act5(Alg.Gen[j], Alg.Act5(Alg.Gen[i], probe));
            for (int e = 0; e < F5.Dim; e++) repOk &= (lhs[e] - x[e] + y[e]).IsZero;
        }
        for (int a = 0; a < 45; a++)
        {
            var xu = Alg.Act5(Alg.Gen[a], probe);
            if (Alg.GenBlock[a] != 3) agree &= xu.SequenceEqual(S641.Apply(Alg.Gen[a], probe));
            var lhs = Lx.Dot(xu, probe2);
            var rhs = Lx.Dot(probe, Alg.Act5(Alg.Gen[a], probe2));
            symAct &= Alg.GenBlock[a] == 3 ? lhs == rhs : lhs == -rhs;
        }
        rep.Check("lambda5-action-of-so64-is-a-representation-with-euclidean-dressed-form", repOk && agree && symAct,
            $"rho([X,Y]) = [rho(X),rho(Y)] on Lambda^5 for {pairs.Count} generator pairs covering k-k, k-p and p-p ({repOk}); agrees with the linked phase641 action on the 21 compact generators ({agree}); with the dressed (Euclidean) form compact generators act antisymmetrically and non-compact ones symmetrically ({symAct})");
    }

    // =====================================================================================================
    // 1. Invariant counts (exact character counting with the linked phase641 Weyl counter)
    // =====================================================================================================
    var kc = S641.KCounter;
    var hc = S641.HCounter;
    var wFive = S641.WedgeWeightsAll();
    var wTen = new List<int[]>();
    for (int k = 0; k < 5; k++) foreach (int s in new[] { 1, -1 }) { var w = new int[5]; w[k] = s; wTen.Add(w); }
    var wTen4 = wTen.Where(w => w[3] != 0 || w[4] != 0).ToList();
    var wP = new List<int[]>();
    var wAdj = new List<int[]>();
    for (int i = 0; i < 5; i++)
        for (int j = i + 1; j < 5; j++)
            foreach (int si in new[] { 1, -1 })
                foreach (int sj in new[] { 1, -1 })
                {
                    var w = new int[5]; w[i] = si; w[j] = sj;
                    wAdj.Add(w);
                    if (i < 3 && j >= 3) wP.Add(w);
                }
    for (int i = 0; i < 5; i++) wAdj.Add(new int[5]);
    var wW = S641.Components.Single(c => c.Name == "W").Weights;
    var wCL = S641.Components.Single(c => c.Name == "CL").Weights;
    var symCache = new Dictionary<string, Dictionary<long, long>[]>();
    Dictionary<long, long> Sym(string key, List<int[]> w, int deg)
    {
        if (!symCache.TryGetValue(key, out var arr) || arr.Length <= deg) { arr = kc.SymPowers(w, System.Math.Max(deg, key == "F" ? 4 : deg)); symCache[key] = arr; }
        return arr[deg];
    }
    long Inv(params (string key, List<int[]> w, int deg)[] f)
    {
        Dictionary<long, long>? acc = null;
        foreach (var (key, w, deg) in f.Where(x => x.deg > 0))
        {
            var s = Sym(key, w, deg);
            acc = acc == null ? s : WeylCounter.Tensor(acc, s);
        }
        return kc.CountInvariants(acc!);
    }
    var wTT = wTen.Concat(wTen).ToList();
    long adj2 = Inv(("adj", wAdj, 2)), p2 = Inv(("p", wP, 2));
    long t2 = Inv(("T", wTen, 2)), t3 = Inv(("T", wTen, 3)), t4 = Inv(("T", wTen, 4));
    long tt2 = Inv(("TT", wTT, 2)), tt3 = Inv(("TT", wTT, 3)), tt4 = Inv(("TT", wTT, 4));
    long f2 = Inv(("F", wFive, 2)), f3 = Inv(("F", wFive, 3)), f4 = Inv(("F", wFive, 4));
    long ft = Inv(("F", wFive, 1), ("T", wTen, 1)), f2t = Inv(("F", wFive, 2), ("T", wTen, 1)), ft2 = Inv(("F", wFive, 1), ("T", wTen, 2));
    long f3t = Inv(("F", wFive, 3), ("T", wTen, 1)), f2t2 = Inv(("F", wFive, 2), ("T", wTen, 2)), ft3 = Inv(("F", wFive, 1), ("T", wTen, 3));
    long f3tt = Inv(("F", wFive, 3), ("TT", wTT, 1)), f2tt2 = Inv(("F", wFive, 2), ("TT", wTT, 2)), ftt3 = Inv(("F", wFive, 1), ("TT", wTT, 3));
    long f2tt = Inv(("F", wFive, 2), ("TT", wTT, 1)), ftt2 = Inv(("F", wFive, 1), ("TT", wTT, 2)), ftt1 = Inv(("F", wFive, 1), ("TT", wTT, 1));
    long wclT2 = Inv(("W", wW, 1), ("CL", wCL, 1), ("T4", wTen4, 2));
    long w2T2 = Inv(("W", wW, 2), ("T4", wTen4, 2));
    long p2w2 = Inv(("p", wP, 2), ("W", wW, 2));
    long p2t2 = Inv(("p", wP, 2), ("T", wTen, 2));
    long hOnP = hc.CountInvariants(hc.SymPowers(wP, 2)[2]);
    long hOnAdj = hc.CountInvariants(hc.SymPowers(wAdj, 2)[2]);
    int quarticOneTen = (int)(f4 + f3t + f2t2 + ft3 + t4), quarticTwoTen = (int)(f4 + f3tt + f2tt2 + ftt3 + tt4);
    bool noCubic = f3 == 0 && t3 == 0 && tt3 == 0 && f2t == 0 && ft2 == 0 && f2tt == 0 && ftt2 == 0;
    rep.Check("invariant-counts-by-exact-character-counting",
        adj2 == 4 && p2 == 1 && t2 == 2 && t4 == 3 && f2 == 8 && f4 == 253 && noCubic && ft == 2 && ftt1 == 4 && hOnP == 2,
        $"K-invariant symmetric forms on the adjoint 45: {adj2} (independent gauge normalisations), on p: {p2} (one dressing-kinetic invariant); h-invariant forms on p: {hOnP}, on the 45: {hOnAdj}. " +
        $"Potential invariants (degree 2/3/4): five-form {f2}/{f3}/{f4}; one real 10: {t2}/{t3}/{t4}; two real 10s: {tt2}/{tt3}/{tt4}; mixed quadratic F.T: {ft}; mixed cubic F^2T, FT^2: {f2t}, {ft2} (two 10s: {f2tt}, {ftt2}); " +
        $"mixed quartic with one 10: F^3T {f3t}, F^2T^2 {f2t2}, FT^3 {ft3} (total quartic {quarticOneTen}); with two 10s: {f3tt}, {f2tt2}, {ftt3} (total quartic {quarticTwoTen}). " +
        $"Invariants of type W.CL.(bidoublet)^2: {wclT2}; W^2.(bidoublet)^2: {w2T2}; two-derivative couplings p.p.W.W: {p2w2}, p.p.T.T: {p2t2}");
    tables["invariantCounts"] = new
    {
        method = "multiplicity of the trivial representation of k = so(6)+so(4) from weight multisets (linked phase641 WeylCounter); G-invariant functions of (coset field, matter fields) correspond one-to-one to K-invariant functions of the matter fields in the gauge where the coset field sits at the base point (proved: G acts transitively on the coset with stabiliser K)",
        gaugeKineticForms = new { onAdjoint45 = adj2, meaning = "so(6), su(2)_L, su(2)_R and p normalisations are independent G-invariant couplings (phase640 statement reproduced by an independent count)" },
        dressingKineticForms = new { onP = p2 },
        matterKineticForms = new { fiveForm = f2, oneRealTen = t2, twoRealTens = tt2 },
        cubic = new { fiveForm = f3, oneTen = t3, mixedOneTen = f2t + ft2, mixedTwoTens = f2tt + ftt2 + tt3, reason = "-1 lies in K and every field is odd (proved); the count confirms it" },
        quadratic = new { fiveForm = f2, oneRealTen = t2, twoRealTens = tt2, mixed = ft },
        quartic = new { fiveForm = f4, oneRealTen = t4, twoRealTens = tt4, mixedOneTen = new { F3T = f3t, F2T2 = f2t2, FT3 = ft3 }, mixedTwoTens = new { F3T = f3tt, F2T2 = f2tt2, FT3 = ftt3 }, totalWithOneTen = quarticOneTen, totalWithTwoTens = quarticTwoTen },
        generalPotentialCouplings = new { fiveFormAlone = f2 + f4, withOneRealTen = f2 + t2 + ft + quarticOneTen, withTwoRealTens = f2 + tt2 + ftt1 + quarticTwoTen },
        tripletSource = new { W_CL_bidoubletSquared = wclT2, meaning = "an invariant linear in the su(2)_L-triplet component CL exists once v0 (in W) and a doublet value are present, so a triplet-type value is induced by the general potential" },
        nonCompactVectorMassCouplings = new { hInvariantFormsOnP = hOnP, twoDerivativeInvariants_ppWW = p2w2, ppTT = p2t2 },
        evidence = "computed (exact)",
    };
    Stamp("invariant counts");

    // =====================================================================================================
    // 2. Vectors
    // =====================================================================================================
    Vec.Init();
    Stamp("vector setup");
    var rngPts = new Rng(6501);
    Fr[] Rand(params int[] idx)
    {
        var p = Vec.ZeroParams();
        foreach (int k in idx) { var r = rngPts.Rational(); p[k] = k <= Vec.F2 ? r * r : r; }
        return p;
    }
    int[] Range(int a, int n) => Enumerable.Range(a, n).ToArray();
    var tieS = new[] { (Vec.G4, Vec.GL), (Vec.G4, Vec.GR), (Vec.G4, Vec.GP) };
    var noTie = Array.Empty<(int, int)>();
    int[] gAll = { Vec.G4, Vec.GL, Vec.GR, Vec.GP };
    Model MS(string name, string desc, params int[] rest) => new(name, new[] { Vec.G4 }.Concat(rest).ToArray(), tieS, desc);
    Model MG(string name, string desc, params int[] rest) => new(name, gAll.Concat(rest).ToArray(), noTie, desc);
    const int Points = 5;

    // ---- stage A ----
    Fr cA;
    {
        var m = Vec.MassOperatorFr(Vec.Point((Vec.GP, Fr.One), (Vec.F2, Fr.One)));
        var sc = Vec.StageA.ScalarOn(1, m);
        var sk = Vec.StageA.ScalarOn(0, m);
        cA = sc ?? Fr.Zero;
        bool ok = sc != null && sk is { } z && z.IsZero && Vec.RankOf(m) == 24;
        bool formula = true;
        for (int t = 0; t < Points; t++)
        {
            var p = Rand(Vec.G4, Vec.GL, Vec.GR, Vec.GP, Vec.F2);
            var mm = Vec.MassOperatorFr(p);
            formula &= Vec.StageA.ScalarOn(1, mm) is { } v && v == cA * p[Vec.GP] * p[Vec.F2] && Vec.RankOf(mm) == 24;
        }
        var rS = Vec.JacobianRank(MS("A-single", "single coupling, f", Vec.F2), Vec.ObsA, Points, 11);
        var rG = Vec.JacobianRank(MG("A-four", "four couplings, f", Vec.F2), Vec.ObsA, Points, 12);
        rep.Check("stage-a-noncompact-vectors-one-common-mass", ok && formula && cA == Fr.One && rS.rank == 1 && rG.rank == 1 && p2 == 1,
            $"dressing vacuum only: the mass-squared operator is a scalar on p ({sc != null}) with m^2 = {S(cA)} gp^2 f^2 (verified at {Points} random rational points), zero on k; rank 24; exactly {p2} K-invariant form on p so no splitting and one dressing-kinetic invariant; Jacobian rank {rS.rank} (single coupling) / {rG.rank} (four couplings): N = 1, r = 1, N - r = 0");
        tables["stageA"] = new
        {
            unbroken = "k = so(6)+so(4) (21 massless vectors)",
            multiplets = new[] { new { multiplet = "non-compact vectors", kRepresentation = "(6;2,2)", realDimension = 24, massSquared = $"{S(cA)} gp^2 f^2", status = "computed (operator is a scalar on p); proved (p is K-irreducible: 1 invariant form)" } },
            scalars = "24 coset directions: all would-be Goldstone modes, absorbed by the 24 vectors; no physical scalar and no potential (G acts transitively on the coset)",
            count = new { N = 1, rSingleCoupling = rS.rank, rFourCouplings = rG.rank, relations = 0, ranksPerPoint = rS.perPoint },
        };
    }

    // ---- stage B ----
    string[] secB = Vec.StageB.Names;
    var coefF = new Fr[6, 4]; var coefV = new Fr[6, 4];
    Fr[] PredictB(Fr[] p)
    {
        var r = new Fr[5];
        int[] order = { 1, 2, 3, 4, 5 };
        var v2 = p[Vec.Th5] * p[Vec.Th5] * Q(16);
        for (int o = 0; o < 5; o++)
        {
            var t = Fr.Zero;
            for (int k = 0; k < 4; k++) t += p[k] * (coefF[order[o], k] * p[Vec.F2] + coefV[order[o], k] * v2);
            r[o] = t;
        }
        return r;
    }
    int rBS, rBG; int[] rBSpts, rBGpts;
    Fr[] zRel;
    {
        for (int k = 0; k < 4; k++)
        {
            var mf = Vec.MassOperatorFr(Vec.Point((k, Fr.One), (Vec.F2, Fr.One)));
            var mv = Vec.MassOperatorFr(Vec.Point((k, Fr.One), (Vec.Th5, Fr.One)));
            for (int s = 0; s < 6; s++)
            {
                Fr Tr(Fr[,] m) { var pm = Alg.MatMul(Vec.StageB.Proj[s], m); var t = Fr.Zero; for (int i = 0; i < 45; i++) t += pm[i, i]; return t; }
                var norm = s == 1 ? Fr.One : Q(Vec.StageB.Dims[s]);
                coefF[s, k] = Tr(mf) / norm;
                coefV[s, k] = Tr(mv) / norm / Q(16);
            }
        }
        bool formula = true, scalarOn = true, commute = true, noKP = true, rank33 = true, hMassless = true, zRankOne = true;
        var stabCoords = S641.Stab.Select(Alg.Coords).ToList();
        var bModel = MG("B-four", "", Vec.F2, Vec.Th5);
        var rngB = new Rng(21);
        for (int t = 0; t < Points; t++)
        {
            var (du, val) = Vec.RandomPoint(bModel, rngB);
            var m = Vec.MassOperatorFr(val);
            var obs = Vec.ObsB(Vec.Consts(val)).Select(o => o.V).ToArray();
            formula &= obs.SequenceEqual(PredictB(val));
            for (int s = 2; s < 6; s++) scalarOn &= Vec.StageB.ScalarOn(s, m) != null;
            scalarOn &= Vec.StageB.ScalarOn(0, m) is { } z0 && z0.IsZero;
            commute &= Vec.StageB.Commutes(m);
            for (int a = 0; a < 45; a++) for (int b = 0; b < 45; b++) if ((Alg.GenBlock[a] == 3) != (Alg.GenBlock[b] == 3) && !m[a, b].IsZero) noKP = false;
            rank33 &= Vec.RankOf(m) == 33;
            hMassless &= stabCoords.All(c => Lx.MulVec(m, c).All(x => x.IsZero));
            zRankOne &= Vec.RankOf(Alg.MatMul(Vec.StageB.Proj[1], m)) == 1;
        }
        (rBS, rBSpts) = Vec.JacobianRank(MS("B-single", "", Vec.F2, Vec.Th5), Vec.ObsB, Points, 22);
        (rBG, rBGpts) = Vec.JacobianRank(bModel, Vec.ObsB, Points, 23);
        // Z' sum rule for arbitrary couplings
        var rows = new List<Fr[]>();
        var rngZ = new Rng(24);
        for (int t = 0; t < 6; t++)
        {
            var (_, val) = Vec.RandomPoint(bModel, rngZ);
            var o = Vec.ObsB(Vec.Consts(val)).Select(x => x.V).ToArray();
            rows.Add(new[] { o[0], o[2], o[1] });
        }
        var ns = Mx.NullSpace(rows, 3);
        zRel = ns.Count == 1 ? ns[0].Select(x => x / ns[0][0]).ToArray() : new[] { Fr.Zero, Fr.Zero, Fr.Zero };
        bool zOk = ns.Count == 1 && zRel.SequenceEqual(new[] { Fr.One, Q(-3), Q(-2) });
        // hand formulas
        Fr cX = coefV[3, 0], cWR = coefV[2, 2], cZ4 = coefV[1, 0], cZR = coefV[1, 2];
        Fr cP1f = coefF[4, 3], cP5f = coefF[5, 3], cP1v = coefV[4, 3], cP5v = coefV[5, 3];
        bool pattern = cX == cWR && cZ4 == Q(3) * cX && cZR == Q(2) * cWR && cP1f == Fr.One && cP5f == Fr.One;
        // only the listed coefficients are nonzero
        bool sparse = true;
        for (int s = 0; s < 6; s++) for (int k = 0; k < 4; k++)
        {
            bool allowedV = (s == 1 && (k == 0 || k == 2)) || (s == 2 && k == 2) || (s == 3 && k == 0) || ((s == 4 || s == 5) && k == 3);
            bool allowedF = (s == 4 || s == 5) && k == 3;
            if (!allowedV && !coefV[s, k].IsZero) sparse = false;
            if (!allowedF && !coefF[s, k].IsZero) sparse = false;
        }
        rep.Check("stage-b-vector-spectrum-by-h-multiplet", formula && scalarOn && commute && noKP && rank33 && hMassless && zRankOne && sparse && Vec.StageB.Dims.SequenceEqual(new[] { 8, 5, 2, 6, 12, 12 }),
            $"with v0: sectors {string.Join("; ", secB.Select((n, i) => $"{n} [{Vec.StageB.Dims[i]}]"))}. Closed forms (|v0|^2 = squared norm): m_X^2 = {S(cX)} g4^2 |v0|^2; m_WR^2 = {S(cWR)} gR^2 |v0|^2; m_Z'^2 = ({S(cZ4)} g4^2 + {S(cZR)} gR^2) |v0|^2; " +
            $"m_P1^2 = gp^2 ({S(cP1f)} f^2 + {S(cP1v)} |v0|^2); m_P5^2 = gp^2 ({S(cP5f)} f^2 + {S(cP5v)} |v0|^2); all verified at {Points} random rational points ({formula}); the operator is a scalar on each irreducible sector ({scalarOn}); " +
            $"no entry connects the 21 compact and the 24 non-compact generators ({noKP}); rank 33 = 45 - 12 ({rank33}); h is exactly massless ({hMassless}); the Y=0 singlet sector has exactly one massive direction ({zRankOne})");
        rep.Check("stage-b-jacobian-ranks-and-z-prime-sum-rule", rBS == 2 && rBG == 4 && zOk && pattern,
            $"N = 5 multiplet masses. Single coupling (g, f, v0): rank {rBS} (per point {string.Join(",", rBSpts)}), N - r = {5 - rBS}. Four couplings: rank {rBG} (per point {string.Join(",", rBGpts)}), N - r = {5 - rBG}. " +
            $"The one relation with arbitrary couplings, found as the exact null vector of 6 random points: m_Z'^2 + ({S(zRel[1])}) m_X^2 + ({S(zRel[2])}) m_WR^2 = 0. Coefficient pattern c_X = c_WR, c_Z' = 3 c_X g4^2 + 2 c_WR gR^2: {pattern}");
        tables["stageB"] = new
        {
            unbroken = "h = su(3)+su(2)_L+u(1)_Y (12 massless vectors)",
            vacuumValues = "v0 only: the h-fixed subspace of Lambda^5 is the plane (Re Omega, Im Omega), one k-orbit direction, so the phase641 vacuum needs no further vacuum value (phase641, re-executed)",
            multiplets = new object[]
            {
                new { multiplet = "X", hRepresentation = "(3,1,|Y|=2/3) complex", realDimension = 6, origin = "so(6)/su(3)+u(1)", massSquared = $"{S(cX)} g4^2 |v0|^2" },
                new { multiplet = "W_R", hRepresentation = "(1,1,|Y|=1) complex", realDimension = 2, origin = "su(2)_R", massSquared = $"{S(cWR)} gR^2 |v0|^2" },
                new { multiplet = "Z'", hRepresentation = "(1,1,0) real", realDimension = 1, origin = "combination of B-L and T3R orthogonal to Y", massSquared = $"({S(cZ4)} g4^2 + {S(cZR)} gR^2) |v0|^2" },
                new { multiplet = "P1", hRepresentation = "(3,2,|Y|=1/6) complex", realDimension = 12, origin = "p", massSquared = $"gp^2 ({S(cP1f)} f^2 + {S(cP1v)} |v0|^2)" },
                new { multiplet = "P5", hRepresentation = "(3,2,|Y|=5/6) complex", realDimension = 12, origin = "p", massSquared = $"gp^2 ({S(cP5f)} f^2 + {S(cP5v)} |v0|^2)" },
            },
            mixingBetweenThe24AndThe9 = "none: computed (all 21 x 24 entries vanish at every sampled point) and proved (the 24 are su(2)_L doublets, the 9 are su(2)_L singlets)",
            caveatNonCompact = $"P5 receives nothing from v0 because Lambda^5 contains no (3,2,|Y|=5/6) (present h-types of that kind: {Sc5Types()}), so rho(X) v0 = 0 on P5 for every K-invariant kinetic normalisation; the |v0|^2 coefficient of P1 is that of the canonical Euclidean dressed kinetic term of the five-form; the general dressed action has {f2} kinetic forms on the five-form and {p2w2} two-derivative couplings of type p.p.W.W, and symmetry allows {hOnP} independent masses on p, so with general normalisations m_P1^2 and m_P5^2 are independent",
            count = new { N = 5, rSingleCoupling = rBS, relationsSingleCoupling = 5 - rBS, rFourCouplings = rBG, relationsFourCouplings = 5 - rBG, ranksPerPointSingle = rBSpts, ranksPerPointFour = rBGpts },
        };
        rep.Predict("P1", cA == Fr.One && p2 == 1, $"stage A: one common mass-squared {S(cA)} gp^2 f^2, one invariant form on p, N - r = 0");
        rep.Predict("P2", noKP && Vec.StageB.Dims.SequenceEqual(new[] { 8, 5, 2, 6, 12, 12 }), "broken compact vectors 6 + 2 + 1, no mixing with the 24, which split into (3,2,1/6) + (3,2,5/6)");
        rep.Predict("P3", pattern && zOk && cP1v != cP5v, $"c_X = c_WR = {S(cX)}; m_Z'^2 = 3 m_X^2 + 2 m_WR^2: {zOk}; non-compact |v0|^2 coefficients {S(cP1v)} and {S(cP5v)} (unequal predicted: {cP1v != cP5v})");
        rep.Predict("P4", rBS == 2 && rBG == 4, $"stage B: single coupling r = {rBS}, four couplings r = {rBG} (predicted 2 and 4)");
    }
    Stamp("stages A and B (vectors)");

    // ---- stage C: light sector at the level of h ----
    Fr wD, wT, zD, zT, yA, yB;
    bool rhoDoublets = true, rhoTriplet = true, v0Absent = true, lightStructure = true, lightFormula = true;
    {
        // coefficient extraction at unit points
        var pd = Vec.Point((0, Fr.One), (1, Fr.One), (2, Fr.One), (3, Fr.One), (Vec.Th10, Fr.One));
        var pt = Vec.Point((0, Fr.One), (1, Fr.One), (2, Fr.One), (3, Fr.One), (Vec.Th5 + 2, Fr.One));
        var ld = Vec.LightSector(pd); var lt = Vec.LightSector(pt);
        // 1/gY^2 = yA/g4^2 + yB/gR^2
        var yc = Alg.Coords(Alg.Yg);
        yA = Fr.Zero; yB = Fr.Zero;
        for (int a = 0; a < 45; a++) { if (Alg.GenBlock[a] == 0) yA += yc[a] * yc[a] * Alg.GenNorm[a]; if (Alg.GenBlock[a] == 2) yB += yc[a] * yc[a] * Alg.GenNorm[a]; }
        Fr GY2(Fr[] p) => Fr.One / (yA / p[Vec.G4] + yB / p[Vec.GR]);
        wD = ld.MW2 / ld.D; wT = lt.MW2 / lt.T;
        zD = ld.MZ2 / ld.D / (Fr.One + GY2(pd)); zT = lt.MZ2 / lt.T / (Fr.One + GY2(pt));
        int[] dbl = { Vec.Th10, Vec.Th10 + 1, Vec.Th10 + 2, Vec.Th10 + 3, Vec.Th5 + 4, Vec.Th5 + 5, Vec.Th5 + 6, Vec.Th5 + 7 };
        int[] trip = { Vec.Th5 + 2, Vec.Th5 + 3 };
        for (int t = 0; t < 2 * Points; t++)
        {
            // doublets of every type, plus v0 and Im Omega, general couplings
            var p = Rand(gAll.Concat(new[] { Vec.F2, Vec.Th5, Vec.Th5 + 1 }).Concat(t < Points ? dbl : dbl.Concat(trip)).ToArray());
            var l = Vec.LightSector(p);
            lightStructure &= l.Structure;
            var cos2 = p[Vec.GL] / (p[Vec.GL] + GY2(p));
            lightFormula &= l.Cos2 == cos2 && l.MW2 == p[Vec.GL] * (wD * l.D + wT * l.T) && l.MZ2 == (p[Vec.GL] + GY2(p)) * (zD * l.D + zT * l.T);
            if (t < Points) rhoDoublets &= l.Rho == Fr.One && l.T.IsZero;
            else rhoTriplet &= l.Rho == (l.D + Q(2) * l.T) / (l.D + Q(4) * l.T);
        }
        // each doublet type alone
        var single = new List<string>();
        foreach (int k in dbl.Concat(trip))
        {
            var p = Vec.Point((0, Q(3)), (1, Q(2)), (2, Q(5)), (3, Fr.One), (Vec.Th5, Q(7)), (k, Q(3)));
            var l = Vec.LightSector(p);
            single.Add($"{Vec.ParamNames[k]}: rho = {S(l.Rho)}");
            if (dbl.Contains(k)) rhoDoublets &= l.Rho == Fr.One; else rhoTriplet &= l.Rho == Q(1, 2);
        }
        // v0 and Im Omega alone give nothing
        var pv = Vec.Point((0, Q(3)), (1, Q(2)), (2, Q(5)), (3, Fr.One), (Vec.Th5, Q(7)), (Vec.Th5 + 1, Q(-2)));
        var lv = Vec.LightSector(pv);
        v0Absent = lv.MW2.IsZero && lv.MZ2.IsZero;
        var cos2Single = Vec.LightSector(pd).Cos2;
        rep.Check("stage-c-light-sector-rho-parameter-exact", rhoDoublets && rhoTriplet && v0Absent && lightStructure && lightFormula && Vec.FixedDimFive == 8 && Vec.FixedDimTen == 2 && cos2Single == Q(5, 8),
            $"su(3)+u(1)_em-fixed subspace: dimension {Vec.FixedDimFive} in Lambda^5 (2 each in W, CL, B2, B4) and {Vec.FixedDimTen} per real 10. On span(su(2)_L, Y): charged block scalar, neutral block of rank 1 ({lightStructure}). " +
            $"m_W^2 = gL^2 ({S(wD)} D + {S(wT)} T), m_Z^2 = (gL^2 + gY^2)({S(zD)} D + {S(zT)} T), 1/gY^2 = {S(yA)}/g4^2 + {S(yB)}/gR^2, cos^2 = gL^2/(gL^2+gY^2) (all verified at {2 * Points} random points with four couplings: {lightFormula}); " +
            $"rho = 1 for every doublet-type value ({rhoDoublets}); rho = (D + 2T)/(D + 4T) with the CL triplet-type value ({rhoTriplet}); v0 and Im Omega do not enter ({v0Absent}); single coupling: cos^2 = {S(cos2Single)}. Per type: {string.Join("; ", single)}");
        tables["stageCLight"] = new
        {
            level = "leading order in (electroweak values)/|v0|: mass operator on the unbroken algebra h of stage B",
            definitions = "D = sum of squared norms of doublet-type values (bidoublet of each real 10; (1;2,2) inside B2 and B4); T = squared norm of the su(2)_L-triplet value in CL; real fields with kinetic term 1/2 |D w|^2",
            mW2 = $"gL^2 ({S(wD)} D + {S(wT)} T)",
            mZ2 = $"(gL^2 + gY^2) ({S(zD)} D + {S(zT)} T)",
            hyperchargeCoupling = $"1/gY^2 = {S(yA)}/g4^2 + {S(yB)}/gR^2",
            cos2 = "gL^2/(gL^2 + gY^2)",
            rho = "m_W^2/(m_Z^2 cos^2) = (D + 2T)/(D + 4T); = 1 for doublets only; = 1/2 for the triplet alone",
            neutralToCharged = "m_Z^2/m_W^2 = (1/cos^2) (D + 4T)/(D + 2T)",
            vRType = "v0 (the su(2)_R-triplet, su(2)_L-singlet value) is h-invariant and does not enter at this order",
            singleCoupling = $"cos^2 = {S(cos2Single)} at g4 = gL = gR (tree level, no scale evolution; not enforced by the dressed action)",
            perType = single,
            evidence = "computed (exact, random rational points); the doublet statement is the standard one (recalled) and is reproduced",
        };
        rep.Predict("P5", rhoDoublets && rhoTriplet && v0Absent && cos2Single == Q(5, 8), $"rho = 1 for doublets, (D+2T)/(D+4T) with the triplet, v0 absent, cos^2 = {S(cos2Single)} at a single coupling");
    }
    Stamp("stage C light sector");

    // ---- stage C: full matrix ----
    int[] five = Range(Vec.Th5, 8), ten = Range(Vec.Th10, 4);
    var modelsC = new (Model m, string content)[]
    {
        (MS("C-single-real10", "", Vec.F2, Vec.Th5, Vec.Th10), "single coupling; f, v0, one real 10 doublet value"),
        (MS("C-single-complex10", "", Vec.F2, Vec.Th5, Vec.Th10, Vec.Th10 + 2, Vec.Th10 + 3), "single coupling; f, v0, complex 10 (two magnitudes and a relative phase)"),
        (MS("C-single-full", "", new[] { Vec.F2 }.Concat(five).Concat(ten).ToArray()), "single coupling; f and every su(3)+u(1)_em-fixed value (8 five-form + 4 ten)"),
        (MG("C-four-real10", "", Vec.F2, Vec.Th5, Vec.Th10), "four couplings; f, v0, one real 10 doublet value"),
        (MG("C-four-complex10", "", Vec.F2, Vec.Th5, Vec.Th10, Vec.Th10 + 2, Vec.Th10 + 3), "four couplings; f, v0, complex 10"),
        (MG("C-four-full", "", new[] { Vec.F2 }.Concat(five).Concat(ten).ToArray()), "four couplings; f and every fixed value"),
    };
    var cRows = new List<object>();
    var cRanks = new Dictionary<string, int>();
    bool cStructure = true, cDistinct = true;
    {
        var su3c = Vec.Su3Coords; var qc = Alg.Coords(Alg.Qem);
        foreach (var (model, content) in modelsC)
        {
            var rngC = new Rng(31);
            var (_, val) = Vec.RandomPoint(model, rngC);
            var m = Vec.MassOperatorFr(val);
            int rank = Vec.RankOf(m);
            bool kernel = su3c.Append(qc).All(c => Lx.MulVec(m, c).All(x => x.IsZero));
            bool commute = Vec.StageC.Commutes(m);
            var o = Vec.ObsC(Vec.Consts(val)).Select(x => x.V).ToArray();
            // distinct nonzero eigenvalues: discriminants and products
            bool distinct = !o[8].IsZero;
            for (int s = 0; s < 4; s++)
            {
                var disc = Q(2) * o[2 * s + 1] - o[2 * s] * o[2 * s];
                var prod = (o[2 * s] * o[2 * s] - o[2 * s + 1]) / Q(2);
                distinct &= !disc.IsZero && !prod.IsZero;
            }
            var (r, per) = Vec.JacobianRank(model, Vec.ObsC, Points, 32);
            cRanks[model.Name] = r;
            cStructure &= rank == 36 && kernel && commute;
            cDistinct &= distinct;
            cRows.Add(new { model = model.Name, content, freeParameters = model.Free.Select(k => Vec.ParamNames[k]).ToArray(), rankOfMassOperator = rank, kernelIsSu3PlusQ = kernel, sectorsInvariant = commute, nineDistinctNonzeroMasses = distinct, N = 9, r, relations = 9 - r, ranksPerPoint = per });
            Console.WriteLine($"   {model.Name}: rank(M) {rank}, N 9, r {r} ({string.Join(",", per)}), N - r {9 - r}");
        }
        rep.Check("stage-c-full-matrix-structure-and-jacobian-ranks", cStructure && cDistinct,
            $"full 45x45 operator at generic rational points of six models: rank 36 = 45 - 9, kernel = su(3)+u(1)_em, sectors (colour, |Q|) invariant ({cStructure}); 9 distinct nonzero masses ({cDistinct}): 2 neutral singlets, 2 charged singlets, colour triplets |Q|=2/3 (2), 1/3 (2), 4/3 (1). " +
            "Jacobian ranks r (N - r): " + string.Join("; ", cRanks.Select(kv => $"{kv.Key}: {kv.Value} ({9 - kv.Value})")));
        tables["stageCFull"] = new
        {
            unbroken = "su(3)+u(1)_em (9 massless vectors)",
            sectors = Vec.StageC.Names.Select((n, i) => new { sector = n, realDimension = Vec.StageC.Dims[i] }).ToList(),
            observables = Vec.ObsCNames,
            note = "sectors with two distinct eigenvalues are represented by their power sums p1, p2 (equivalent to the eigenvalues wherever these are distinct, which is checked at each sampled point)",
            models = cRows,
        };
    }
    Stamp("stage C full matrix ranks");

    // ---- stage C: exact closed forms at a single coupling with one real 10; trace sum rules ----
    string[] fitNames = { "f", "u", "t" };
    string[] sixRelations =
    {
        "(1) the |Q|=2/3 pair is (m_X^2, m_X^2 + m_43^2), m_43^2 = g^2 f^2 the |Q|=4/3 mass",
        "(2,3) the |Q|=1/3 pair is (m_43^2 + m_W^2, m_43^2 + m_WR^2)",
        "(4) m_Z^2 + m_Z'^2 - m_W^2 - m_WR^2 = 4 m_X^2",
        "(5) m_Z^2 m_Z'^2 = 8 m_W^2 m_WR^2",
        "(6) 2 m_W^2 m_WR^2 = m_X^2 (m_W^2 + m_WR^2 - m_X^2)",
    };
    var fitForms = new List<object>();
    var traceRules = new List<string>();
    bool fitOk = true, traceOk = true, sixOk = true;
    {
        Fr[] P(Fr[] x) => Vec.Point((0, Fr.One), (1, Fr.One), (2, Fr.One), (3, Fr.One), (Vec.F2, x[0] * x[0]), (Vec.Th5, x[1]), (Vec.Th10, x[2]));
        var rngF = new Rng(41);
        var cache = new Dictionary<string, Fr[]>();
        Fr[] Obs(Fr[] x)
        {
            string key = string.Join(",", x.Select(S));
            if (!cache.TryGetValue(key, out var o)) { o = Vec.ObsC(Vec.Consts(P(x))).Select(v => v.V).ToArray(); cache[key] = o; }
            return o;
        }
        var m2 = Fit.Monomials(3, 2); var m4 = Fit.Monomials(3, 4);
        var p1Rows = new List<Fr[]>();
        string[] secNames = { "neutral singlets (Z, Z')", "charged singlets (W, W_R)", "triplets |Q|=2/3", "triplets |Q|=1/3" };
        for (int s = 0; s < 4; s++)
        {
            int i1 = 2 * s, i2 = 2 * s + 1;
            var c1 = Fit.Homogeneous(x => Obs(x)[i1], 3, 2, new Rng(42 + (ulong)s));
            var c2 = Fit.Homogeneous(x => (Obs(x)[i1] * Obs(x)[i1] - Obs(x)[i2]) / Q(2), 3, 4, new Rng(52 + (ulong)s));
            if (c1 == null || c2 == null) { fitOk = false; continue; }
            p1Rows.Add(c1);
            fitForms.Add(new { sector = secNames[s], sumOfTheTwoMassSquared = Fit.Show(m2, c1, fitNames), productOfTheTwoMassSquared = Fit.Show(m4, c2, fitNames) });
        }
        var c43 = Fit.Homogeneous(x => Obs(x)[8], 3, 2, new Rng(61));
        if (c43 == null) fitOk = false;
        else { p1Rows.Add(c43); fitForms.Add(new { sector = "triplet |Q|=4/3", sumOfTheTwoMassSquared = Fit.Show(m2, c43, fitNames), productOfTheTwoMassSquared = "n/a (one multiplet)" }); }
        if (fitOk)
        {
            // linear relations among the five traces: null vectors of the 3-column coefficient matrix (columns f^2, u^2, t^2 only)
            int[] cols = { m2.FindIndex(e => e[0] == 2), m2.FindIndex(e => e[1] == 2), m2.FindIndex(e => e[2] == 2) };
            bool onlySquares = p1Rows.All(r => Enumerable.Range(0, m2.Count).All(k => cols.Contains(k) || r[k].IsZero));
            var ns = Mx.NullSpace(cols.Select(c => p1Rows.Select(r => r[c]).ToArray()), 5);
            string[] tn = { "(m_Z^2+m_Z'^2)", "(m_W^2+m_WR^2)", "(sum |Q|=2/3)", "(sum |Q|=1/3)", "m^2[|Q|=4/3]" };
            foreach (var v in ns) traceRules.Add(string.Join(" + ", v.Select((x, i) => (x, i)).Where(z => !z.x.IsZero).Select(z => $"({S(z.x)})*{tn[z.i]}")) + " = 0");
            // verify at fresh random points
            for (int t = 0; t < Points; t++)
            {
                var x = new[] { rngF.Rational(), rngF.Rational(), rngF.Rational() };
                var o = Obs(x);
                var tr = new[] { o[0], o[2], o[4], o[6], o[8] };
                foreach (var v in ns) traceOk &= v.Select((c, i) => c * tr[i]).Aggregate(Fr.Zero, (a, b) => a + b).IsZero;
            }
            traceOk &= onlySquares && ns.Count == 2;
        }
        // six explicit relations among the nine masses (single coupling, one real 10)
        {
            var rng6 = new Rng(43);
            for (int tt = 0; tt < Points; tt++)
            {
                var x = new[] { rng6.Rational(), rng6.Rational(), rng6.Rational() };
                var o = Obs(x);
                Fr sZ = o[0], pZ = (o[0] * o[0] - o[1]) / Q(2), sW = o[2], pW = (o[2] * o[2] - o[3]) / Q(2);
                Fr s23 = o[4], p23 = (o[4] * o[4] - o[5]) / Q(2), s13 = o[6], p13 = (o[6] * o[6] - o[7]) / Q(2), m43 = o[8];
                var mX = (s23 - m43) / Q(2);
                sixOk &= p23 == mX * (mX + m43);                      // (1) |Q|=2/3 pair = (m_X^2, m_X^2 + m_43^2)
                sixOk &= s13 == Q(2) * m43 + sW;                      // (2) |Q|=1/3 pair = m_43^2 + (m_W^2, m_WR^2): sum
                sixOk &= p13 == m43 * m43 + m43 * sW + pW;            // (3) ... product
                sixOk &= sZ - sW == Q(4) * mX;                        // (4)
                sixOk &= pZ == Q(8) * pW;                             // (5)
                sixOk &= Q(2) * pW == mX * (sW - mX);                 // (6)
            }
        }
        rep.Check("stage-c-single-coupling-real-10-closed-forms-and-trace-sum-rules", fitOk && traceOk && sixOk,
            $"single coupling g = 1, one real 10 with value t e8, v0 = u Re Omega (|v0|^2 = 16 u^2): every sector's sum and product of mass-squared is an exact homogeneous polynomial in (f, u, t), fitted and verified at 5 further points ({fitOk}); the five traces depend on three combinations, giving {traceRules.Count} exact linear sum rules, verified at {Points} fresh points ({traceOk}): {string.Join(" ; ", traceRules)}. The six relations among the nine masses, verified at {Points} random points ({sixOk}): {string.Join(" ; ", sixRelations)}");
        tables["stageCSingleCouplingRealTen"] = new
        {
            conventions = "g = 1 (multiply every mass-squared by g^2), f = dressing scale, u = |v0|/4, t = |doublet value of the real 10|",
            closedForms = fitForms,
            traceSumRules = traceRules,
            sixRelationsAmongTheNineMasses = sixRelations,
            count = new { N = 9, r = cRanks["C-single-real10"], relations = 9 - cRanks["C-single-real10"] },
            evidence = "computed (exact polynomial fit with verification points)",
        };
    }
    Stamp("stage C closed forms");

    // ---- stage C: explicit relations with four couplings (one real 10) and trace relations for larger content ----
    string[] fourRelations =
    {
        "(F1) m_Z^2 m_Z'^2 = 2 m_W^2 m_WR^2 + 3 m_X^2 (2 (m_W^2 + m_WR^2) - (m_Z^2 + m_Z'^2) + 3 m_X^2)",
        "(F2) (sum of the |Q|=1/3 pair) = 2 m_43^2 + E + 2 G",
        "(F3) (product of the |Q|=1/3 pair) = m_43^4 + m_43^2 (E + 2 G) + E G",
        "with m_X^2 the |Q|=2/3 mass that does not involve gp or f, m_P^2 the other one, E = m_P^2 - m_43^2, C = m_Z^2 + m_Z'^2 - m_W^2 - m_WR^2 - 3 m_X^2, G = E (m_W^2 + m_WR^2 - C - m_W^2 m_WR^2 / C) / C",
    };
    bool fourOk = true;
    var traceRelLarge = new Dictionary<string, List<string>>();
    bool traceLargeOk = true;
    {
        var model = modelsC[3].m;
        var rng4 = new Rng(45);
        for (int tt = 0; tt < Points; tt++)
        {
            var (_, val) = Vec.RandomPoint(model, rng4);
            var o = Vec.ObsC(Vec.Consts(val)).Select(x => x.V).ToArray();
            Fr sZ = o[0], pZ = (o[0] * o[0] - o[1]) / Q(2), sW = o[2], pW = (o[2] * o[2] - o[3]) / Q(2);
            Fr s23 = o[4], p23 = (o[4] * o[4] - o[5]) / Q(2), s13 = o[6], p13 = (o[6] * o[6] - o[7]) / Q(2), m43 = o[8];
            var mX = val[Vec.G4] * Q(8) * val[Vec.Th5] * val[Vec.Th5];
            fourOk &= (mX * mX - s23 * mX + p23).IsZero;                       // m_X^2 = g4^2 |v0|^2 / 2 is an exact eigenvalue
            var mP = s23 - mX;
            var e = mP - m43;
            var c = sZ - sW - Q(3) * mX;
            var g = e * (sW - c - pW / c) / c;
            fourOk &= pZ == Q(2) * pW + Q(3) * mX * (Q(2) * sW - sZ + Q(3) * mX);
            fourOk &= s13 == Q(2) * m43 + e + Q(2) * g;
            fourOk &= p13 == m43 * m43 + m43 * (e + Q(2) * g) + e * g;
        }
        string[] tn = { "(m_Z^2+m_Z'^2)", "(m_W^2+m_WR^2)", "(sum |Q|=2/3)", "(sum |Q|=1/3)", "m^2[|Q|=4/3]" };
        foreach (int mi in new[] { 1, 2 })
        {
            var mdl = modelsC[mi].m;
            var rngT = new Rng(46 + (ulong)mi);
            var rows = new List<Fr[]>();
            for (int tt = 0; tt < 10; tt++)
            {
                var (_, val) = Vec.RandomPoint(mdl, rngT);
                var o = Vec.ObsC(Vec.Consts(val)).Select(x => x.V).ToArray();
                rows.Add(new[] { o[0], o[2], o[4], o[6], o[8] });
            }
            var ns = Mx.NullSpace(rows.Take(7), 5);
            foreach (var v in ns) foreach (var r in rows.Skip(7)) traceLargeOk &= v.Select((x, i) => x * r[i]).Aggregate(Fr.Zero, (a, b) => a + b).IsZero;
            traceRelLarge[mdl.Name] = ns.Select(v => string.Join(" + ", v.Select((x, i) => (x, i)).Where(z => !z.x.IsZero).Select(z => $"({S(z.x)})*{tn[z.i]}")) + " = 0").ToList();
        }
        rep.Check("stage-c-explicit-relations-with-four-couplings-and-trace-relations", fourOk && traceLargeOk,
            $"four couplings, one real 10 (N - r = 3): the three relations {string.Join(" ; ", fourRelations)} hold exactly at {Points} random rational points ({fourOk}). " +
            $"Linear trace relations at a single coupling (null space over 7 random points, verified at 3 more: {traceLargeOk}): complex 10: {(traceRelLarge["C-single-complex10"].Count == 0 ? "none" : string.Join(" ; ", traceRelLarge["C-single-complex10"]))}; all fixed values: {(traceRelLarge["C-single-full"].Count == 0 ? "none" : string.Join(" ; ", traceRelLarge["C-single-full"]))}");
        tables["stageCFurtherRelations"] = new
        {
            fourCouplingsOneRealTen = new { N = 9, r = cRanks["C-four-real10"], relations = fourRelations, verified = fourOk },
            singleCouplingComplexTen = new { N = 9, r = cRanks["C-single-complex10"], linearTraceRelations = traceRelLarge["C-single-complex10"], note = "the remaining relations are non-linear in the masses and were not extracted in closed form" },
            singleCouplingAllFixedValues = new { N = 9, r = cRanks["C-single-full"], linearTraceRelations = traceRelLarge["C-single-full"] },
            fourCouplingsComplexTen = new { N = 9, r = cRanks["C-four-complex10"], note = "two relations by count; not extracted in closed form" },
            fourCouplingsAllFixedValues = new { N = 9, r = cRanks["C-four-full"], note = "no relation" },
        };
    }
    // ---- stage C: search for polynomial relations of weighted degree 2 and 3 in (sums: weight 1, products: weight 2) ----
    var polyRelations = new List<object>();
    {
        string[] xn = { "sZ", "sW", "s23", "s13", "m43" }; string[] yn = { "pZ", "pW", "p23", "p13" };
        (List<string> names, Func<Fr[], Fr[], Fr[]> eval) Monos(int degree)
        {
            var names = new List<string>(); var fs = new List<Func<Fr[], Fr[], Fr>>();
            if (degree == 2)
            {
                for (int i = 0; i < 5; i++) for (int j = i; j < 5; j++) { int a = i, b = j; names.Add($"{xn[a]}*{xn[b]}"); fs.Add((x, y) => x[a] * x[b]); }
                for (int k = 0; k < 4; k++) { int c = k; names.Add(yn[c]); fs.Add((x, y) => y[c]); }
            }
            else
            {
                for (int i = 0; i < 5; i++) for (int j = i; j < 5; j++) for (int l = j; l < 5; l++) { int a = i, b = j, c = l; names.Add($"{xn[a]}*{xn[b]}*{xn[c]}"); fs.Add((x, y) => x[a] * x[b] * x[c]); }
                for (int i = 0; i < 5; i++) for (int k = 0; k < 4; k++) { int a = i, c = k; names.Add($"{xn[a]}*{yn[c]}"); fs.Add((x, y) => x[a] * y[c]); }
            }
            return (names, (x, y) => fs.Select(f => f(x, y)).ToArray());
        }
        foreach (var (mi, degree) in new[] { (1, 2), (2, 2), (2, 3), (4, 2), (4, 3) })
        {
            var mdl = modelsC[mi].m;
            var (names, eval) = Monos(degree);
            var rngP = new Rng(60 + (ulong)mi);
            var rows = new List<Fr[]>();
            for (int tt = 0; tt < names.Count + 6; tt++)
            {
                var (_, val) = Vec.RandomPoint(mdl, rngP);
                var o = Vec.ObsC(Vec.Consts(val)).Select(v => v.V).ToArray();
                var x = new[] { o[0], o[2], o[4], o[6], o[8] };
                var y = new[] { (o[0] * o[0] - o[1]) / Q(2), (o[2] * o[2] - o[3]) / Q(2), (o[4] * o[4] - o[5]) / Q(2), (o[6] * o[6] - o[7]) / Q(2) };
                rows.Add(eval(x, y));
            }
            var ns = Mx.NullSpace(rows, names.Count);
            var shown = ns.Count <= 2 ? ns.Select(v => string.Join(" + ", v.Select((c, i) => (c, i)).Where(z => !z.c.IsZero).Select(z => $"({S(z.c)})*{names[z.i]}")) + " = 0").ToList() : new List<string>();
            polyRelations.Add(new { model = mdl.Name, weightedDegree = degree, monomials = names.Count, samplePoints = rows.Count, relationSpaceDimension = ns.Count, relations = shown });
            Console.WriteLine($"   polynomial relations {mdl.Name} degree {degree}: dimension {ns.Count}" + (shown.Count > 0 ? ": " + string.Join(" ; ", shown) : ""));
        }
        tables["stageCPolynomialRelationSearch"] = new { variables = "sZ, sW, s23, s13 = sums of the two mass-squared of each sector, m43; pZ, pW, p23, p13 = products", results = polyRelations };
    }
    Stamp("stage C further relations");

    // ---- stage C: second-order correction to the light sector ----
    Fr rhoCoef = Fr.Zero; bool rhoCoefConst = true, secondOrderOk = true, bothDown = true;
    var rhoSamples = new List<object>();
    {
        var pts = new (Fr f2, Fr u, Fr t, Fr g)[] { (Q(1), Q(3), Q(1), Q(1)), (Q(4), Q(5), Q(2), Q(2)), (Q(1, 4), Q(7), Q(-3, 2), Q(1, 3)), (Q(9), Q(2), Q(1, 5), Q(5)) };
        for (int i = 0; i < pts.Length; i++)
        {
            var (f2v, u, t, g) = pts[i];
            var p = Vec.Point((0, g), (1, g), (2, g), (3, g), (Vec.F2, f2v), (Vec.Th5, u), (Vec.Th10, t));
            var r = Vec.LightSecondOrder(p);
            secondOrderOk &= r.leadingAgrees && r.photonExact;
            bothDown &= (r.dmw / r.mw0).Sign < 0 && (r.dmz / r.mz0).Sign < 0;
            var c = (r.dmw / r.mw0 - r.dmz / r.mz0) * (Q(16) * u * u) / (t * t);
            if (i == 0) rhoCoef = c; else rhoCoefConst &= c == rhoCoef;
            rhoSamples.Add(new { g2 = S(g), f2 = S(f2v), v0Norm2 = S(Q(16) * u * u), doubletNorm2 = S(t * t), relativeShiftW = S(r.dmw / r.mw0), relativeShiftZ = S(r.dmz / r.mz0), rhoShiftTimesV0Norm2OverDoubletNorm2 = S(c) });
        }
        // a four-coupling complex-10 sample, to show the coefficient is not universal
        var pg = Vec.Point((0, Q(2)), (1, Q(3)), (2, Q(5)), (3, Q(1)), (Vec.F2, Q(1)), (Vec.Th5, Q(4)), (Vec.Th10, Q(1)), (Vec.Th10 + 2, Q(2)), (Vec.Th10 + 3, Q(1)));
        var rg = Vec.LightSecondOrder(pg);
        secondOrderOk &= rg.leadingAgrees && rg.photonExact;
        var dn = Q(1) + Q(4) + Q(1);
        var cg = (rg.dmw / rg.mw0 - rg.dmz / rg.mz0) * (Q(16) * Q(16)) / dn;
        rep.Check("stage-c-second-order-shift-of-the-light-sector", secondOrderOk && rhoCoefConst && !rhoCoef.IsZero,
            $"exact second-order operator on the unbroken algebra of stage B (kernel against range of the stage-B operator): its first-order part equals the light-sector operator of the previous check ({secondOrderOk}), the photon direction is exactly massless in the full matrix. " +
            $"Single coupling, one real 10: (delta m_W^2/m_W^2 - delta m_Z^2/m_Z^2) |v0|^2/|phi|^2 = {S(rhoCoef)}, the same exact number at 4 points with different g, f, v0, phi ({rhoCoefConst}). Four couplings (2,3,5,1), complex 10 sample: {S(cg)} (not universal)");
        tables["stageCSecondOrder"] = new
        {
            statement = "beyond leading order the ratio m_W^2/(m_Z^2 cos^2) deviates from its leading value by a relative amount (coefficient) x |doublet value|^2/|v0|^2; the non-compact vectors do not contribute (they are colour triplets)",
            singleCouplingOneRealTenCoefficient = S(rhoCoef),
            samples = rhoSamples,
            fourCouplingComplexTenSampleCoefficient = S(cg),
            evidence = "computed (exact Schur complement); coefficient constancy checked at 4 rational points",
        };
        rep.Predict("P7", !rhoCoef.IsZero && rhoCoefConst && bothDown, $"second-order shift coefficient {S(rhoCoef)}: nonzero and constant ({!rhoCoef.IsZero && rhoCoefConst}); both light masses pushed down ({bothDown})");
    }
    rep.Predict("P6", cStructure && cDistinct && cRanks["C-single-real10"] == 3 && cRanks["C-four-full"] == 9,
        $"rank 36 and 9 distinct masses: {cStructure && cDistinct}; r(single, real 10) = {cRanks["C-single-real10"]} (predicted 3); r(four couplings, full content) = {cRanks["C-four-full"]} (predicted 9)");
    Stamp("stage C second order");

    // =====================================================================================================
    // 3. Scalars
    // =====================================================================================================
    Sc.Init();
    Stamp("scalar setup (h-types, unit Hessians)");
    int nS = Sc.Types.Sum(t => t.Physical);
    int gold5 = Sc.Types.Sum(t => t.Goldstone * t.IrrepRealDim);
    Fr[] StablePoint() => Vec.Point((0, Fr.One), (1, Fr.One), (2, Fr.One), (3, Fr.One), (Vec.F2, Fr.One), (Vec.Th5, Fr.One), (Vec.L1, Q(2)), (Vec.L2, Fr.One), (Vec.M2, Q(64)));
    var typeRows = new List<object>();
    var eigAtStable = new Dictionary<string, List<Fr>?>();
    bool inertiaOk;
    {
        var pst = Vec.Consts(StablePoint());
        foreach (var t in Sc.Types)
        {
            List<Fr>? roots = null; List<Fr>? rootsMix = null;
            string poly = "n/a", polyMix = "n/a";
            if (t.Physical > 0)
            {
                var ps = Sc.PowerSums(t, pst, true).Select(x => x.V).ToArray();
                var cp = Sc.CharPoly(ps);
                roots = Sc.RationalRoots(cp);
                poly = string.Join(", ", cp.Select(S));
                if (t.HasR)
                {
                    var psm = Sc.PowerSums(t, pst, false).Select(x => x.V).ToArray();
                    var cpm = Sc.CharPoly(psm);
                    rootsMix = Sc.RationalRoots(cpm);
                    polyMix = string.Join(", ", cpm.Select(S));
                }
            }
            eigAtStable[t.Label] = roots;
            typeRows.Add(new
            {
                hType = t.Label, components = t.Components, irreducibleRealDimension = t.IrrepRealDim, complexType = t.ComplexType, multiplicity = t.Mult, absorbed = t.Goldstone, physicalMultiplets = t.Physical,
                mixesWithNonCompactVectors = t.HasR,
                massSquaredAtStablePointNoMixing = roots == null ? (t.Physical == 0 ? "none" : $"roots of monic polynomial with coefficients (low to high) [{poly}]") : string.Join(", ", roots.Select(S)),
                massSquaredAtStablePointWithMixingFSquaredEqualsOne = !t.HasR ? "same" : rootsMix == null ? $"roots of [{polyMix}]" : string.Join(", ", rootsMix.Select(S)),
            });
        }
        var inert = Phase643.Rf.Inertia(Sc.HStable);
        inertiaOk = inert == (243, 0, 9);
        rep.Check("stage-b-scalar-h-types-and-goldstone-count",
            Sc.Types.Sum(t => t.Vectors.Count) == 252 && gold5 == 9 && Sc.FormsOnSlice == 34 && Sc.BlocksInvariant && Sc.LinearityOk && inertiaOk,
            $"Lambda^5 at v0 splits into {Sc.Types.Count} h-types (real irreducible types, triality-refined), total dimension {Sc.Types.Sum(t => t.Vectors.Count)}; absorbed directions {gold5} = 9 broken compact generators; physical multiplets N_s = {nS}; " +
            $"h-invariant forms on the 243-dimensional slice counted from the types: {Sc.FormsOnSlice} (phase641 character count: 34); every unit Hessian and the non-compact mixing form preserve each type block ({Sc.BlocksInvariant}); " +
            $"on shell H = s l1 H1 + s l2 H2 + m2 H3 exactly, checked at the phase641 stable point and at a second point with s = 1/4 ({Sc.LinearityOk}); stable-point Hessian inertia {Lx.I3(inert)}");
    }
    Stamp("scalar types and stable-point spectrum");

    // W-block sum rule for the general quartic potential
    string sumRule = "not found"; bool sumRuleOk = false, sumRuleOnFamily = false; var sumRuleCoefs = new List<(string label, Fr c)>();
    {
        var curv = S641.CurvRows;
        int nq = curv[0].kappa.Length;
        var rel = Mx.NullSpace(Enumerable.Range(0, nq).Select(a => curv.Select(c => c.kappa[a]).ToArray()), curv.Count);
        int mixIdx = curv.FindIndex(c => c.label == "(3,1)|Y|=1/3");
        // combinations of the relations with zero coefficient on the (3,1)1/3 block
        var comb = Mx.NullSpace(new[] { rel.Select(r => r[mixIdx]).ToArray() }, rel.Count);
        if (rel.Count == 2 && mixIdx >= 0 && comb.Count == 1)
        {
            var v = Alg.Zeros(curv.Count);
            for (int k = 0; k < rel.Count; k++) for (int i = 0; i < curv.Count; i++) v[i] += comb[0][k] * rel[k][i];
            int norm = curv.FindIndex(c => c.label == "(1,1)|Y|=2");
            v = v.Select(x => -x / v[norm]).ToArray();
            for (int i = 0; i < curv.Count; i++) if (!v[i].IsZero) sumRuleCoefs.Add((curv[i].label, v[i]));
            sumRule = string.Join(" + ", sumRuleCoefs.Select(z => $"({S(z.c)})*m^2[{z.label}]")) + " = 0";
            // every block in the rule is a type of multiplicity one that lives in W only
            bool unmixed = true;
            Fr OnFamily(Fr[] point)
            {
                var t = Fr.Zero;
                foreach (var (label, c) in sumRuleCoefs)
                {
                    var ty = Sc.Types.Where(x => x.Label.StartsWith(label + " ") || x.Label == label).ToList();
                    if (ty.Count != 1 || ty[0].Mult != 1 || ty[0].Components != "W" || ty[0].Goldstone != 0) { unmixed = false; continue; }
                    t += c * Sc.PowerSums(ty[0], Vec.Consts(point), false)[0].V;
                }
                return t;
            }
            var a1 = OnFamily(StablePoint());
            var a2 = OnFamily(Vec.Point((Vec.F2, Q(3)), (Vec.Th5, Q(1, 2)), (Vec.L1, Q(3)), (Vec.L2, Q(1, 2)), (Vec.M2, Q(5))));
            sumRuleOnFamily = unmixed && a1.IsZero && a2.IsZero;
            var mixType = Sc.Types.Where(x => x.Label.StartsWith("(3,1)|Y|=1/3")).ToList();
            sumRuleOk = sumRuleCoefs.Count == 4 && mixType.Any(x => x.Mult > 1 && x.Components.Contains("W"));
        }
        rep.Check("general-five-form-potential-forces-one-scalar-sum-rule", sumRuleOk && sumRuleOnFamily,
            $"the linked phase641 curvature map (7 quartic invariants on W -> 7 block curvatures, rank 5) has a 2-dimensional relation space; the (3,1)|Y|=1/3 block also occurs in A1 and A5 and mixes through the 4 invariants of type W^3X, so its W-W entry is not a mass. Eliminating it leaves exactly one relation among multiplets that occur once in Lambda^5: {sumRule}. " +
            $"It holds for every quartic K-invariant potential of the five-form (W-W block of the Hessian receives contributions only from the 7 W quartics and the radial equation: proved from the invariant types) and is verified on the explicit family at two points ({sumRuleOnFamily})");
    }

    // enlarged family: lower bound on the rank for the general potential
    var gen = Sc.GeneralPotentialRank(3, 81);
    bool generalResolved = gen.MassRanks.Max() == nS - 1;
    Stamp("enlarged invariant family");
    rep.Check("general-potential-rank-lower-bound-from-an-enlarged-invariant-family", gen.AllRadial && gen.AllGoldstone && gen.FormRankWW == S641.RankCurv && gen.MassRanks.Max() <= nS - 1,
        $"{gen.Forms} quartic K-invariants (three families: Re tr(A(E_a w) A(E_b w)^dag A(E_c w) A(E_d w)^dag) with the 12 K-equivariant endomorphisms E of Lambda^5 and A the 16x16 bilinear matrix; the 7 phase641 quartics on W; moment-map and exchange quartics built from the k-action) plus the 7 quadratic invariants other than the W norm: every gradient at v0 is radial ({gen.AllRadial}); every on-shell Hessian annihilates the 9 orbit directions ({gen.AllGoldstone}); " +
        $"their Hessians span {gen.FormRank} of the {Sc.FormsOnSlice} h-invariant forms on the slice (at most {Sc.FormsOnSlice - 2} possible because of the two W-W relations); on the W-only blocks they span {gen.FormRankWW} (phase641: {S641.RankCurv}); " +
        $"Jacobian rank of the {gen.Multiplets} multiplet masses with respect to the {gen.Parameters} couplings at 3 random base points: {string.Join(",", gen.MassRanks)}. " +
        (generalResolved ? $"Lower bound {nS - 1} meets the upper bound from the proved sum rule: the general potential forces EXACTLY ONE relation among the scalar multiplet masses at stage B" : $"lower bound {gen.MassRanks.Max()} < {nS - 1}: the number of forced relations is between 1 and {nS - gen.MassRanks.Max()} (unresolved)"));

    // explicit phase641 family: Jacobian ranks
    int rScalNoMix, rScalMix, rJointS, rJointG; int[] rScalMixPts, rJointSPts, rJointGPts;
    {
        (rScalNoMix, _) = Vec.JacobianRank(new Model("B-scalars-f-infinite", new[] { Vec.Th5, Vec.L1, Vec.L2, Vec.M2 }, noTie, ""), p => Sc.AllPowerSums(p, true), Points, 71);
        Stamp("scalar Jacobian (no mixing)");
        (rScalMix, rScalMixPts) = Vec.JacobianRank(new Model("B-scalars", new[] { Vec.F2, Vec.Th5, Vec.L1, Vec.L2, Vec.M2 }, noTie, ""), p => Sc.AllPowerSums(p, false), Points, 72);
        Stamp("scalar Jacobian (with mixing)");
        Du[] Joint(Du[] p) => Vec.ObsB(p).Concat(Sc.AllPowerSums(p, false)).ToArray();
        (rJointS, rJointSPts) = Vec.JacobianRank(MS("B-joint-single", "", Vec.F2, Vec.Th5, Vec.L1, Vec.L2, Vec.M2), Joint, Points, 73);
        (rJointG, rJointGPts) = Vec.JacobianRank(MG("B-joint-four", "", Vec.F2, Vec.Th5, Vec.L1, Vec.L2, Vec.M2), Joint, Points, 74);
        Stamp("joint Jacobians");
        rep.Check("stage-b-explicit-family-jacobian-ranks", rScalNoMix <= 3 && rScalMix <= 4 && rJointS <= 6 && rJointG <= 9,
            $"explicit phase641 family (s = |v0|^2/16, l1, l2, m2; mu2 eliminated by the radial equation) with the canonical coupling to the non-compact vectors: N_s = {nS} scalar multiplets; Jacobian rank {rScalNoMix} without the non-compact mixing (f -> infinity) and {rScalMix} with it (per point {string.Join(",", rScalMixPts)}). " +
            $"Vectors + scalars: N = {5 + nS}; single coupling r = {rJointS} (N - r = {5 + nS - rJointS}); four couplings r = {rJointG} (N - r = {5 + nS - rJointG})");
    }

    // stage C scalars: phase643 explicit family
    (int, int, int) inReal, inComplex; int orbReal, orbComplex; bool annReal, annComplex;
    {
        Fr[] V10(params (int i, long v)[] e) { var v = Alg.Zeros(10); foreach (var (i, x) in e) v[i] = Q(x); return v; }
        var (h1, o1) = Sc.Family643(new[] { V10((8, 2)) }, Fr.One, Q(1, 2), Fr.One, Fr.Zero);
        inReal = Phase643.Rf.Inertia(h1); orbReal = Mx.Rank(o1); annReal = o1.All(o => Lx.MulVec(h1, o).All(x => x.IsZero));
        var (h2, o2) = Sc.Family643(new[] { V10((8, 2)), V10((8, 1), (9, 1)) }, Fr.One, Q(1, 2), Fr.One, Fr.One);
        inComplex = Phase643.Rf.Inertia(h2); orbComplex = Mx.Rank(o2); annComplex = o2.All(o => Lx.MulVec(h2, o).All(x => x.IsZero));
        rep.Check("stage-c-scalars-phase643-family-reproduced-and-goldstone-count",
            inReal == (250, 0, 12) && inComplex == (260, 0, 12) && orbReal == 12 && orbComplex == 12 && annReal && annComplex,
            $"phase643 explicit family rebuilt on the linked phase641 Hessian (its Hessian routine is a local function and cannot be linked): one real 10: inertia {Lx.I3(inReal)}, k-orbit rank {orbReal}, annihilated {annReal}; complex 10 with alignment coupling: {Lx.I3(inComplex)}, orbit rank {orbComplex}, annihilated {annComplex}. " +
            "Absorbed scalars 12 from the matter fields + 24 coset directions = 36 = broken generators; physical scalars in the bidoublet sector: 1 (real 10) or 5 (complex 10)");
    }
    Stamp("stage C scalars");

    // Goldstone counting against broken generators at every stage
    {
        int orbA = Alg.Gen.Count(g => !Mx.IsZero(Mx.Add(g, Mx.T(g))));
        var v0f = Alg.ToFr(S641.V0);
        List<Fr[]> Orbit(Fr[][] tens) => Alg.Gen.Select(g =>
        {
            var symPart = Mx.Flat(Mx.Add(g, Mx.T(g)));
            IEnumerable<Fr> v = symPart.Concat(Alg.Act5(g, v0f));
            foreach (var t in tens) v = v.Concat(Lx.MulVec(g, t));
            return v.ToArray();
        }).ToList();
        int orbB = Mx.Rank(Orbit(Array.Empty<Fr[]>()));
        var e8 = Alg.Unit(10, 8);
        int orbC = Mx.Rank(Orbit(new[] { e8 }));
        int rankA = Vec.RankOf(Vec.MassOperatorFr(Vec.Point((0, Fr.One), (1, Fr.One), (2, Fr.One), (3, Fr.One), (Vec.F2, Fr.One))));
        int rankB = Vec.RankOf(Vec.MassOperatorFr(Vec.Point((0, Fr.One), (1, Fr.One), (2, Fr.One), (3, Fr.One), (Vec.F2, Fr.One), (Vec.Th5, Fr.One))));
        int rankC = Vec.RankOf(Vec.MassOperatorFr(Vec.Point((0, Fr.One), (1, Fr.One), (2, Fr.One), (3, Fr.One), (Vec.F2, Fr.One), (Vec.Th5, Fr.One), (Vec.Th10, Fr.One))));
        int scalarZeroB = 24 + gold5, scalarZeroC = 24 + inReal.Item3;
        bool ok = orbA == 24 && orbB == 33 && orbC == 36 && rankA == 24 && rankB == 33 && rankC == 36 && scalarZeroB == 33 && scalarZeroC == 36;
        rep.Check("goldstone-counting-matches-broken-generators-at-every-stage", ok,
            $"dimension of the G-orbit of the vacuum (coset point, v0, doublet value) = broken generators = rank of the vector mass operator = absorbed scalars: stage A {orbA} / {rankA} / 24; stage B {orbB} / {rankB} / {scalarZeroB}; stage C {orbC} / {rankC} / {scalarZeroC}");
        tables["goldstoneCounting"] = new
        {
            stageA = new { brokenGenerators = orbA, massiveVectors = rankA, absorbedScalars = 24, physicalScalars = 0 },
            stageB = new { brokenGenerators = orbB, massiveVectors = rankB, absorbedScalars = scalarZeroB, physicalScalars = 243, physicalScalarMultiplets = nS },
            stageC = new { brokenGenerators = orbC, massiveVectors = rankC, absorbedScalars = scalarZeroC, physicalScalarsRealTen = 250, physicalScalarsComplexTen = 260 },
        };
        rep.Predict("P8", ok, $"Goldstone counts 24 / 33 / 36 at stages A / B / C; 243 physical five-form scalars at stage B");
    }

    int forcedOnW = 2;
    tables["scalarsStageB"] = new
    {
        dressingScalars = "24 coset directions, all absorbed; in the gauge where the coset field sits at the base point the 24 non-compact Goldstone directions are combinations of the coset field and the five-form directions rho(p).v0 (in B2+B4); the physical scalar mass operator is H (1 + (s/f^2) R0), R0 = sum over p of rho(X)v0 rho(X)v0^T / tr(X^T X) (proved; implemented exactly)",
        explicitFamily = "V = -mu2 q + l1 q^2 - l2 Fhat + m2 (q - q_W) (phase641); on shell mu2 = 32 s (l1 - l2), H = s l1 H1 + s l2 H2 + m2 H3 with H1 = 8 v0 v0^T (radial only)",
        stablePoint = "s = 1, l1 = 2, l2 = 1, m2 = 64 (phase641), f^2 = 1 where mixing is shown",
        hTypes = typeRows,
        physicalMultiplets = nS,
        hInvariantFormsOnSlice = Sc.FormsOnSlice,
        generalPotential = new
        {
            couplings = new { quadratic = f2, cubic = f3, quartic = f4 },
            forcedRelationAmongMultiplets = sumRule,
            formsOnWWBlock = new { allowedBySymmetry = 7, reachedByTheSevenQuartics = S641.RankCurv, forcedFormRelations = forcedOnW },
            outsideW = generalResolved
                ? $"resolved by an explicit enlarged family ({gen.Forms} quartics: bilinear-matrix traces with equivariant insertions, the 7 W quartics, moment-map and exchange quartics; plus 7 quadratic invariants): its Hessians span {gen.FormRank} of the {Sc.FormsOnSlice} allowed forms and the Jacobian rank of the {nS} multiplet masses is {gen.MassRanks.Max()} = N_s - 1, so no relation beyond the sum rule is forced"
                : $"an explicit enlarged family reaches Jacobian rank {gen.MassRanks.Max()} of {nS}; whether relations beyond the sum rule are forced is UNRESOLVED",
            enlargedFamily = new { quartics = gen.Forms, parameters = gen.Parameters, formRank = gen.FormRank, formRankOnWOnlyBlocks = gen.FormRankWW, massJacobianRanksAtThreeBasePoints = gen.MassRanks, forms = gen.FormNames },
        },
        explicitFamilyCount = new { N = nS, rWithoutMixing = rScalNoMix, rWithMixing = rScalMix, relations = nS - rScalMix, nature = "artefacts of the four-coupling family (class c)" },
        evidence = generalResolved ? "computed (exact)" : "computed (exact); the general-potential statement outside W is unresolved",
    };
    tables["scalarsStageC"] = new
    {
        explicitFamily = "phase643 family: V641 + m6 |phi on R^6|^2 + lam[...] + kappa (q-16)(...) + tau |i_phi1 i_phi2 w|^2 at (32,2,1,64), m6 = lam = 1, kappa = 1/2",
        realTen = new { inertia = Lx.I3(inReal), absorbed = 12, physicalBidoubletScalars = 1 },
        complexTen = new { inertia = Lx.I3(inComplex), absorbed = 12, physicalBidoubletScalars = 5 },
        generalPotentialCouplings = new { withOneRealTen = f2 + t2 + ft + quarticOneTen, withTwoRealTens = f2 + tt2 + ftt1 + quarticTwoTen },
        count = "explicit family: at most 3 + 4 potential couplings and 4 vacuum values for more than 40 scalar multiplets, so nearly all scalar masses are tied (artefacts, class c; Jacobian not computed at stage C); general potential: couplings far outnumber multiplets, no scalar relation is expected beyond the stage-B sum rule (which receives corrections of relative order |doublet value|^2/|v0|^2); in particular the single physical bidoublet scalar of the real 10 has a free quartic coupling and its mass is not tied to the vector masses",
        evidence = "computed (inertia, Goldstone count); inferred (general count, by inequality of counts only)",
    };

    rep.Predict("P9", rScalNoMix <= 3 && rScalMix <= 4 && sumRuleOk && sumRuleOnFamily && sumRuleCoefs.Select(z => z.c).OrderBy(x => (double)x.N / (double)x.D).SequenceEqual(new[] { Q(-2), Q(-1), Q(1), Q(2) }),
        $"explicit-family ranks {rScalNoMix} / {rScalMix} (predicted <= 3 / <= 4); general-potential sum rule: {sumRule}");
    rep.Predict("P10", noCubic && t2 == 2 && t4 == 3 && f2 == 8 && f4 == 253 && f2t2 >= 3 && wclT2 >= 1,
        $"no cubic invariants; one real 10: {t2}, {t4}; five-form {f2}, {f4}; F^2T^2: {f2t2} (>= 3 predicted); W.CL.(bidoublet)^2: {wclT2} (>= 1 predicted)");
    rep.Predict("P11", adj2 == 4, $"K-invariant forms on the adjoint: {adj2}");

    // =====================================================================================================
    // 4. Controls: known-answer toys through the same mass-operator code path
    // =====================================================================================================
    bool toyOk;
    var toyRows = new List<object>();
    {
        Fr[,] MassOp(IReadOnlyList<Fr[,]> gens, Func<Fr[,], Fr[]> onVev)
        {
            int n = gens.Count;
            var imgs = gens.Select(onVev).ToList();
            var mu = new Fr[n, n]; var kap = new Fr[n, n];
            for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) { mu[a, b] = Lx.Dot(imgs[a], imgs[b]); kap[a, b] = Lx.TrMul(Mx.T(gens[a]), gens[b]); }
            return Alg.MatMul(Lx.Inverse(kap), mu);
        }
        // su(2) on a complex doublet (real 4-vector)
        var sdGens = Alg.Gen.Where((_, a) => Alg.GenBlock[a] == 1).ToList();
        var e8 = Alg.Unit(10, 8);
        var m1 = MassOp(sdGens, x => Lx.MulVec(x, e8));
        bool toy1 = Vec.Multiplicity(m1, Q(1, 4)) == 3;
        toyRows.Add(new { toy = "su(2) with a doublet of unit norm (real 4-vector)", expected = "three equal masses g^2/4", found = $"eigenvalue 1/4 with multiplicity {Vec.Multiplicity(m1, Q(1, 4))}", ok = toy1 });
        // so(3) on a real triplet
        var so3 = new List<Fr[,]> { Mx.E(3, 0, 1), Mx.E(3, 0, 2), Mx.E(3, 1, 2) };
        var e2 = Alg.Unit(3, 2);
        var m2 = MassOp(so3, x => Lx.MulVec(x, e2));
        bool toy2 = Vec.Multiplicity(m2, Q(1, 2)) == 2 && Vec.Multiplicity(m2, Fr.Zero) == 1;
        toyRows.Add(new { toy = "su(2) with a real triplet of unit norm", expected = "two equal massive, one massless", found = $"eigenvalue 1/2 x {Vec.Multiplicity(m2, Q(1, 2))}, zero x {Vec.Multiplicity(m2, Fr.Zero)}", ok = toy2 });
        // su(3) adjoint values
        var su3 = S641.Su3;
        Fr[,] H(int a, int b, int c) => Alg.Lm((0, 1, a), (2, 3, b), (4, 5, c));
        bool inSu3 = Mx.Contains(su3, H(1, 1, -2)) && Mx.Contains(su3, H(1, 2, -3));
        var m3 = MassOp(su3, x => Mx.Flat(Mx.Comm(x, H(1, 1, -2))));
        var m4 = MassOp(su3, x => Mx.Flat(Mx.Comm(x, H(1, 2, -3))));
        bool toy3 = inSu3 && Vec.Multiplicity(m3, Fr.Zero) == 4 && Vec.Multiplicity(m3, Q(9)) == 4;
        bool toy4 = Vec.Multiplicity(m4, Fr.Zero) == 2 && Vec.Multiplicity(m4, Q(1)) == 2 && Vec.Multiplicity(m4, Q(25)) == 2 && Vec.Multiplicity(m4, Q(16)) == 2;
        toyRows.Add(new { toy = "su(3) with adjoint value diag(1,1,-2)", expected = "4 massless (su(2)+u(1)) + 4 equal, mass-squared (a-c)^2 = 9", found = $"zero x {Vec.Multiplicity(m3, Fr.Zero)}, 9 x {Vec.Multiplicity(m3, Q(9))}", ok = toy3 });
        toyRows.Add(new { toy = "su(3) with adjoint value diag(1,2,-3)", expected = "2 massless + pairs at (a-b)^2 = 1, (b-c)^2 = 25, (a-c)^2 = 16", found = $"zero x {Vec.Multiplicity(m4, Fr.Zero)}, 1 x {Vec.Multiplicity(m4, Q(1))}, 25 x {Vec.Multiplicity(m4, Q(25))}, 16 x {Vec.Multiplicity(m4, Q(16))}", ok = toy4 });
        // su(2) x u(1) with a doublet, and with a Y = 1 triplet, in the actual representations (light-sector routine)
        var pdoub = Vec.Point((0, Q(7)), (1, Q(2)), (2, Q(3)), (3, Fr.One), (Vec.Th10, Fr.One));
        var ptrip = Vec.Point((0, Q(7)), (1, Q(2)), (2, Q(3)), (3, Fr.One), (Vec.Th5 + 2, Fr.One));
        var ld = Vec.LightSector(pdoub); var lt = Vec.LightSector(ptrip);
        bool toy5 = ld.Rho == Fr.One && ld.MW2 == Q(2) * Q(1, 4) && lt.Rho == Q(1, 2);
        toyRows.Add(new { toy = "su(2)_L x u(1)_Y with a doublet / with a Y = 1 triplet (actual representations)", expected = "rho = 1, m_W^2 = gL^2 |phi|^2/4; rho = 1/2", found = $"rho = {S(ld.Rho)}, m_W^2/gL^2 = {S(ld.MW2 / Q(2))}; rho = {S(lt.Rho)}", ok = toy5 });
        toyOk = toy1 && toy2 && toy3 && toy4 && toy5;
        rep.Check("controls-known-answer-toys", toyOk, string.Join("; ", toyRows.Select(r => r.ToString())));
        tables["controls"] = toyRows;
        rep.Predict("P12", toyOk, "all five known-answer toys reproduce the hand values");
    }
    Stamp("controls");

    // =====================================================================================================
    // 5. Relations, classified
    // =====================================================================================================
    {
        Fr cX = coefV[3, 0], cWR = coefV[2, 2], cZ4 = coefV[1, 0], cZR = coefV[1, 2], cP1v = coefV[4, 3], cP5v = coefV[5, 3];
        // verify the single-coupling relations at random points
        bool relOk = true;
        var rngR = new Rng(91);
        var modelBS = MS("B-single", "", Vec.F2, Vec.Th5);
        for (int t = 0; t < Points; t++)
        {
            var (_, val) = Vec.RandomPoint(modelBS, rngR);
            var o = Vec.ObsB(Vec.Consts(val)).Select(x => x.V).ToArray();
            relOk &= o[1] == o[2] * cWR / cX && o[0] == o[2] * (cZ4 + cZR) / cX && o[3] - o[4] == o[2] * (cP1v - cP5v) / cX;
        }
        var modelBG = MG("B-four", "", Vec.F2, Vec.Th5);
        for (int t = 0; t < Points; t++)
        {
            var (_, val) = Vec.RandomPoint(modelBG, rngR);
            var o = Vec.ObsB(Vec.Consts(val)).Select(x => x.V).ToArray();
            relOk &= (o[0] - Q(3) * o[2] - Q(2) * o[1]).IsZero;
        }
        rep.Check("explicit-relations-verified-at-random-rational-points", relOk,
            $"stage B, single coupling: m_WR^2/m_X^2 = {S(cWR / cX)}, m_Z'^2/m_X^2 = {S((cZ4 + cZR) / cX)}, (m_P1^2 - m_P5^2)/m_X^2 = {S((cP1v - cP5v) / cX)}; four couplings: m_Z'^2 = 3 m_X^2 + 2 m_WR^2; each verified at {Points} random rational points");
        tables["relations"] = new object[]
        {
            new { id = "R1", stage = "B", scale = "superheavy", identity = "m_Z'^2 = 3 m_X^2 + 2 m_WR^2", holdsFor = "arbitrary g4, gR, f, |v0|", relationClass = "(b) minimal order-parameter content",
                uses = "only that the order parameter breaking k to h is the single component W = (10;1,3)+conj; an additional order parameter with an su(2)_R doublet, an (1;1,3) or a (15;1,1) vacuum value would break it",
                distinctive = "no: the same identity holds in any construction with gauge algebra su(4)+su(2)+su(2) broken by a (10,1,3)", evidence = "computed (exact null vector, verified at random points)" },
            new { id = "R2", stage = "B", scale = "superheavy", identity = $"m_WR^2 = {S(cWR / cX)} m_X^2 and m_Z'^2 = {S((cZ4 + cZR) / cX)} m_X^2", holdsFor = "single coupling only (g4 = gR)", relationClass = "(a) pure group theory GIVEN the single-coupling choice; that choice is not enforced (4 independent gauge normalisations)",
                uses = "equal normalisation of the so(6) and su(2)_R blocks plus R1", distinctive = "no: generic for a simple compact parent algebra so(10) with the same order parameter", evidence = "computed" },
            new { id = "R3", stage = "B", scale = "superheavy", identity = $"m_P5^2 = gp^2 f^2 and m_P1^2 - m_P5^2 = gp^2 ({S(cP1v - cP5v)}) |v0|^2; at a single coupling m_P1^2 - m_P5^2 = {S((cP1v - cP5v) / cX)} m_X^2", holdsFor = "canonical Euclidean dressed kinetic term of the five-form",
                relationClass = "(b)/(c): the first statement uses only that Lambda^5 has no (3,2,5/6) component and a kinetic term of the form |D w|^2; the fixed number in the second needs the canonical normalisation and the single coupling. Two-derivative couplings of type p.p.W.W (4 invariants) make the two masses independent", uses = "canonical dressing", distinctive = "these multiplets exist only because the algebra is non-compact; the fixed number is a normalisation artefact", evidence = "computed" },
            new { id = "R4", stage = "C", scale = "electroweak", identity = "m_W^2/(m_Z^2 cos^2 theta) = 1 with doublet-type values only; = (D + 2T)/(D + 4T) with a triplet-type value T", holdsFor = "arbitrary couplings, leading order in |doublet value|^2/|v0|^2",
                relationClass = "(b) representation content (doublets); standard", uses = "only su(2)_L x u(1)_Y quantum numbers of the vacuum values", distinctive = "no: identical to the doublet statement of the Standard Model itself; here it is moreover not protected, because the general potential induces a triplet-type value (W.CL.doublet^2 invariants exist) and the heavy vectors shift it at relative order |doublet|^2/|v0|^2",
                evidence = "computed (exact)" },
            new { id = "R5", stage = "C", scale = "electroweak", identity = "m_Z^2/m_W^2 = 1/cos^2 theta = 8/5 at a single coupling with doublets only", holdsFor = "single coupling, tree level, no scale evolution",
                relationClass = "(a) pure group theory GIVEN the single-coupling choice (not enforced); normalisation question is the subject of phase651", uses = "embedding of Y in so(6)+su(2)_R and equal block normalisations", distinctive = "no: the standard value for any simple parent algebra containing so(10)-type hypercharge embedding", evidence = "computed" },
            new { id = "R6", stage = "C", scale = "mixed (superheavy and light states together)", identity = "six exact relations among the nine vector masses (single coupling, one real 10): " + string.Join(" ; ", sixRelations) + "; equivalently two linear trace sum rules: " + string.Join(" ; ", traceRules), holdsFor = "single coupling, canonical kinetic terms, one real 10",
                relationClass = "(a)+(b): group theory GIVEN the single-coupling choice, the canonical dressed kinetic terms and the minimal doublet content; a second doublet or general normalisations break them (four couplings with all fixed values: N - r = 0)", uses = "the mass operator depends on three combinations g^2 f^2, g^2 |v0|^2, g^2 |phi|^2 only", distinctive = "no; relations (1)-(3) say the non-compact vectors sit at f^2 above the compact ones, an artefact of the canonical normalisation", evidence = "computed (exact fit; verified at random points)" },
            new { id = "R6b", stage = "C", scale = "mixed", identity = "three exact relations among the nine vector masses with four couplings and one real 10: " + string.Join(" ; ", fourRelations), holdsFor = "arbitrary g4, gL, gR, gp; canonical kinetic terms; one real 10",
                relationClass = "(b): minimal doublet content (one real 10, whose two doublet amplitudes are tied) and, for F2-F3, the canonical dressed kinetic terms; a complex 10 leaves 2, the full vacuum content 0", uses = "F1 is the stage-C continuation of R1; F2, F3 tie the non-compact vectors to the compact ones through the common vacuum values", distinctive = "no", evidence = "computed (verified at random points)" },
            new { id = "R7", stage = "B", scale = "superheavy scalars", identity = sumRule, holdsFor = "every quartic K-invariant potential of the five-form at v0",
                relationClass = "(b) minimal order-parameter content with a renormalisable potential", uses = "only 5 of the 7 symmetry-allowed curvature forms on W are generated by quartic invariants", distinctive = "specific to a (10;1,3)-type order parameter of so(6)+so(4) with a quartic potential; not specific to the non-compact completion", evidence = "computed (phase641 curvature map) + proved (which invariants reach the W-W block)" },
            new { id = "R8", stage = "B/C", scale = "superheavy scalars", identity = $"{nS - rScalMix} relations among the {nS} scalar multiplet masses of the explicit phase641 family (rank {rScalMix})", holdsFor = "explicit four-coupling family only",
                relationClass = "(c) artefact of the explicit family", uses = "the family has 3 effective couplings plus s/f^2", distinctive = "no", evidence = "computed" },
        };
    }

    // =====================================================================================================
    // 6. Count summary
    // =====================================================================================================
    int nGeneralOneTen = (int)(f2 + t2 + ft) + quarticOneTen;
    tables["countSummary"] = new
    {
        method = "phase647 Jacobian-rank method: exact dual-number Jacobian of (parameters -> multiplet mass-squared or their power sums) at 5 random rational points per model; generic rank = maximum attained; relations = N - r",
        gaugeCouplings = new { independentNormalisations = adj2, used = "both the single-coupling member and the general four-coupling family are counted; the dressed action does not enforce the former (phase640; recounted here); phase651 analyses the normalisation in depth" },
        vectorsOnly = new object[]
        {
            new { stage = "A", model = "single or four couplings", N = 1, r = 1, relations = 0 },
            new { stage = "B", model = "single coupling", N = 5, r = rBS, relations = 5 - rBS },
            new { stage = "B", model = "four couplings (canonical matter kinetic terms)", N = 5, r = rBG, relations = 5 - rBG },
            new { stage = "C", model = "single coupling, one real 10", N = 9, r = cRanks["C-single-real10"], relations = 9 - cRanks["C-single-real10"] },
            new { stage = "C", model = "single coupling, complex 10", N = 9, r = cRanks["C-single-complex10"], relations = 9 - cRanks["C-single-complex10"] },
            new { stage = "C", model = "single coupling, all fixed values", N = 9, r = cRanks["C-single-full"], relations = 9 - cRanks["C-single-full"] },
            new { stage = "C", model = "four couplings, one real 10", N = 9, r = cRanks["C-four-real10"], relations = 9 - cRanks["C-four-real10"] },
            new { stage = "C", model = "four couplings, complex 10", N = 9, r = cRanks["C-four-complex10"], relations = 9 - cRanks["C-four-complex10"] },
            new { stage = "C", model = "four couplings, all fixed values", N = 9, r = cRanks["C-four-full"], relations = 9 - cRanks["C-four-full"] },
        },
        vectorsPlusScalarsExplicitFamilies = new object[]
        {
            new { stage = "B", model = "single coupling + phase641 family", N = 5 + nS, r = rJointS, relations = 5 + nS - rJointS, ranksPerPoint = rJointSPts },
            new { stage = "B", model = "four couplings + phase641 family", N = 5 + nS, r = rJointG, relations = 5 + nS - rJointG, ranksPerPoint = rJointGPts },
            new { stage = "C", model = "phase643 family", N = "more than 9 + 40", r = "at most the number of parameters (not computed)", relations = "nearly all scalar masses tied; artefacts" },
        },
        vectorsPlusScalarsGeneralPotential = new
        {
            stageB = new { scalarMultiplets = nS, potentialCouplings = f2 + f4, formsAllowedBySymmetry = Sc.FormsOnSlice, N = nS, rLowerBoundFromEnlargedFamily = gen.MassRanks.Max(), rUpperBoundFromSumRule = nS - 1, forcedScalarRelations = generalResolved ? "exactly 1" : $"between 1 and {nS - gen.MassRanks.Max()}", vectorRelations = 5 - rBG },
            stageC = new { potentialCouplingsWithOneRealTen = nGeneralOneTen, statement = "#couplings >= #scalar multiplets: no scalar relation in general beyond the stage-B sum rule; vector relations as in the four-coupling rows; with general kinetic normalisations the non-compact vector masses are free as well" },
        },
    };

    bool nothingNew = rhoDoublets && rhoTriplet && adj2 == 4 && cRanks["C-four-full"] == 9 && wclT2 >= 1;
    rep.Predict("P13", nothingNew, "every fixed-number relation is superheavy-only or the standard doublet statement or needs the single-coupling choice; see the relations table");

    tables["robustness"] = new
    {
        superheavyOnly = "R1, R2, R3, R7, R8 (stages A-B): all states at the dressing scale f or the scale |v0|",
        electroweakScale = "R4, R5 and the light part of R6",
        beyondStandardDoubletResult = "nothing. R4 is the doublet statement itself; R5 is the tree-level value of the mixing angle at the single-coupling point, which this construction does not enforce and which is not a statement at the electroweak scale without scale evolution (not done here)",
        notProtected = $"rho-type ratio: (i) triplet-type value T in CL is induced by the general potential ({wclT2} invariants of type W.CL.doublet^2), giving (D+2T)/(D+4T); (ii) heavy-vector mixing shifts it at relative order |doublet|^2/|v0|^2 with coefficient {S(rhoCoef)} at a single coupling with one real 10",
        distinctiveness = "none of the relations is distinctive: each uses only (i) the breaking chain so(6)+so(4) -> h -> su(3)+u(1)_em, (ii) the representation of the order parameter, (iii) for fixed numbers, equal block normalisations. The non-compact completion adds the 24 vectors P1, P5 but no relation that survives general kinetic normalisations",
        treeLevelOnly = "all statements are tree level in abstract units; no scale evolution, no comparison with any measured quantity",
    };
}
catch (Exception ex)
{
    Console.WriteLine($"INTERNAL FAILURE: {ex}");
    return 1;
}

bool allChecks = rep.Checks.All(c => c.Passed);
string terminalStatus = allChecks
    ? "audit-complete-boson-sector-relations-are-superheavy-or-standard-doublet-or-need-unenforced-single-coupling-nothing-distinctive"
    : "audit-internal-check-failed-review-required";

var checks = rep.Checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToList();
var predictions = rep.Predictions.OrderBy(kv => int.Parse(kv.Key[1..])).Select(kv => new { predictionId = kv.Key, held = kv.Value.Held, observed = kv.Value.Observed }).ToList();
var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
var verdict = new
{
    question = "Does the boson sector of the completed construction impose relations among tree-level boson masses?",
    answer = "Only of three kinds: (1) relations among superheavy states that follow from the breaking chain and the order-parameter representation; (2) the standard doublet statement for the light vectors; (3) fixed numbers that need the single-coupling choice, which the dressed action does not enforce. With four independent gauge normalisations and the full vacuum content the vector count closes with no relation.",
    electroweakScaleBeyondStandard = "none",
    distinctive = "none",
};
var result = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["scope"] = "Our construction in the spirit of the April 2021 draft, not the author's theory. Tree level, abstract units, exact rational arithmetic. Ratios are ratios among states of this construction; none is identified with an observed particle and no measured value is used or predicted.",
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
File.WriteAllText(Path.Combine(outputDir, "boson_sector_spectrum_relation_count_audit.json"), JsonSerializer.Serialize(result, options));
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
    ["countSummary"] = rep.Tables.GetValueOrDefault("countSummary"),
    ["relations"] = rep.Tables.GetValueOrDefault("relations"),
    ["promotedPhysicalMassClaimCount"] = 0,
};
File.WriteAllText(Path.Combine(outputDir, "boson_sector_spectrum_relation_count_audit_summary.json"), JsonSerializer.Serialize(summary, options));

Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => c.passed)}/{checks.Count}");
Console.WriteLine($"predictions held: {predictions.Count(p => p.held)}/{predictions.Count}");
Console.WriteLine($"promotedPhysicalMassClaimCount: 0; elapsed {sw.Elapsed.TotalSeconds:F1}s");
return 0;
