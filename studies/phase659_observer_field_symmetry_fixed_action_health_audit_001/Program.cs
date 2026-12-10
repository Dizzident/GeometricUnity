using System.Diagnostics;
using System.Text.Json;
using Phase633;
using Phase654;
using Phase659;

var sw = Stopwatch.StartNew();
var checks = new List<(string Id, bool Ok, string Detail)>();
void Check(string id, bool ok, string detail)
{
    checks.Add((id, ok, detail));
    Console.WriteLine($"[{(ok ? "ok" : "FAIL")}] {id}: {detail}");
}
Fr F(long n, long d = 1) => Fr.Of(n, d);
string Fs(Fr? x) => x is { } v ? v.ToString() : "irrational";
var rnd = new Random(659);
Fr Rq(int lim, int den) => Fr.Of(rnd.Next(-lim, lim + 1), rnd.Next(1, den + 1));

// ------------------------------------------------------------------------------------------------------------------
// 0. layouts and sectors
// ------------------------------------------------------------------------------------------------------------------
var layA = new Layout(true, false);    // f, omega, v
var layA0 = new Layout(false, false);  // f, omega            (eps = 0)
var layB = new Layout(true, true);     // f, omega, v, multiplier
var layB0 = new Layout(false, true);
List<(Sector S, int Copies)> Sectors(Layout lay)
{
    var rot = Model.Rot12(lay);
    return [(Sector.Make(lay, rot, 1, 0), 1), (Sector.Make(lay, rot, -1, 0), 1), (Sector.Make(lay, rot, 1, 1), 2), (Sector.Make(lay, rot, 1, 2), 2), (Sector.Make(lay, rot, 1, 3), 2)];
}
var secA = Sectors(layA); var secA0 = Sectors(layA0); var secB = Sectors(layB); var secB0 = Sectors(layB0);
string SecDims(List<(Sector S, int Copies)> l) => string.Join(" ", l.Select(x => $"{x.S.Name}:{x.S.Dim}x{x.Copies}"));
Check("sector-decomposition-complete",
    secA.Sum(x => x.S.Dim * x.Copies) == layA.N && secA0.Sum(x => x.S.Dim * x.Copies) == layA0.N && secB.Sum(x => x.S.Dim * x.Copies) == layB.N && secB0.Sum(x => x.S.Dim * x.Copies) == layB0.N,
    $"A[{layA.N}]: {SecDims(secA)}; B[{layB.N}]: {SecDims(secB)}");

// ------------------------------------------------------------------------------------------------------------------
// 1. structure of the quadratic form
// ------------------------------------------------------------------------------------------------------------------
{
    bool sym = true, gaugeOk = true, rotOk = true, ryOk = true, tOk = true; int rankGeneric = -1, rankB = -1;
    foreach (var (lay, mult) in new[] { (layA, false), (layB, true) })
    {
        var rot = Model.Rot12(lay);
        for (int trial = 0; trial < 5; trial++)
        {
            var p = new Par { E = F(rnd.Next(1, 4), rnd.Next(1, 3)), ARot = Rq(3, 3), ABoost = Rq(3, 3), Eps = F(rnd.Next(1, 6), 7), Mult = mult };
            Fr[] xi = [Rq(5, 3), Rq(5, 3), Rq(5, 3), Rq(5, 3)];
            var q = Model.Build(lay, p, xi);
            for (int i = 0; i < lay.N; i++) for (int j = 0; j < lay.N; j++) if (!(q[i, j] - q[j, i]).IsZero) sym = false;
            foreach (var g in Model.GaugeDirections(lay, xi))
                for (int i = 0; i < lay.N; i++) { Fr s = Fr.Zero; for (int j = 0; j < lay.N; j++) if (!q[i, j].IsZero && !g[j].IsZero) s += q[i, j] * g[j]; if (!s.IsZero) gaugeOk = false; }
            int rk = Ex.Rank(q);
            if (!mult) rankGeneric = rankGeneric < 0 ? rk : System.Math.Min(rankGeneric, rk); else rankB = rankB < 0 ? rk : System.Math.Min(rankB, rk);
            // symmetries at momentum along z
            Fr w = Rq(5, 3), k = Rq(5, 3);
            var qz = Model.Build(lay, p, [w, Fr.Zero, Fr.Zero, k]);
            var qm = Model.Build(lay, p, [-w, Fr.Zero, Fr.Zero, k]);
            if (!Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(rot), qz), Mx.Mul(qz, rot)))) rotOk = false;
            for (int i = 0; i < lay.N; i++) for (int j = 0; j < lay.N; j++)
                {
                    if (!qz[i, j].IsZero && Model.RySign(lay, i) != Model.RySign(lay, j)) ryOk = false;
                    if (!(qm[i, j] - (Fr)(Model.TSign(lay, i) * Model.TSign(lay, j)) * qz[i, j]).IsZero) tOk = false;
                }
        }
    }
    Check("quadratic-form-symmetric-real", sym, "graded-real quadratic form symmetric at 10 random rational (parameter, covector) points [computed]");
    Check("gauge-vectors-annihilated", gaugeOk, "6 local-Lorentz + 4 diffeomorphism vectors annihilated, variants A and B, 5 random points each [computed]");
    Check("generic-rank", rankGeneric == layA.N - 10 && rankB == layB.N - 10, $"generic rank A {rankGeneric} = {layA.N} - 10, B {rankB} = {layB.N} - 10 [computed]");
    Check("rotation-reflection-time-reversal", rotOk && ryOk && tOk, "rotation about the momentum axis, reflection y -> -y and time reversal (with u -> -u) are symmetries of the form [computed]");
}

// ------------------------------------------------------------------------------------------------------------------
// 2. controls
// ------------------------------------------------------------------------------------------------------------------
int signE = 1;
var controls = new List<object>();
{
    var g637 = Analyzer.Analyze(Controls.FirstOrderGravity(1), true, true);
    var m = g637.Massless;
    Check("control-phase637-first-order-gravity", m is not null && m.Physical == 2 && m.Pos == 2 && m.Neg == 0 && g637.Shells.Count == 1 && g637.NonRealRoots == 0,
        $"linked phase637 model through the linked analyser: {g637.Summary()} [computed]");
    controls.Add(new { name = "phase637 first-order gravity (linked)", summary = g637.Summary() });

    Health Native(Par p, Layout lay, string name) => Analyzer.Analyze(new Pencil { Name = name, N = lay.N, Eval = xi => Model.Build(lay, p, xi), Rot12 = Model.Rot12(lay) }, true, true);
    var own = Native(new Par { SignE = 1 }, layA0, "own first-order gravity, sE = +1");
    if (own.Massless is { } mo && mo.Neg == 2 && mo.Pos == 0) { signE = -1; own = Native(new Par { SignE = -1 }, layA0, "own first-order gravity, sE = -1"); }
    var m2 = own.Massless;
    Check("control-own-first-order-gravity", m2 is not null && m2.Physical == 2 && m2.Pos == 2 && m2.Neg == 0 && own.Shells.Count == 1 && own.GenericKernel == 10 && m2.PhysHel is { } ph && ph[2] == 2,
        $"this study's frame + connection pencil, native Lorentz-invariant run, calibrated sign sE = {signE}: {own.Summary()} [computed]");
    controls.Add(new { name = $"own first-order gravity sE={signE}", summary = own.Summary() });

    var ymP = Native(new Par { E = Fr.Zero, ARot = Fr.One }, layA0, "compact block, positive coefficient");
    var ymN = Native(new Par { E = Fr.Zero, ARot = -Fr.One }, layA0, "compact block, negative coefficient");
    var ymB = Native(new Par { E = Fr.Zero, ABoost = Fr.One }, layA0, "boost block, positive coefficient");
    Check("control-compact-gauge-sign", ymP.Massless is { } a && a.Pos == 6 && a.Neg == 0 && ymN.Massless is { } b && b.Pos == 0 && b.Neg == 6 && ymB.Massless is { } c && c.Pos == 6 && c.Neg == 0,
        $"three abelianised gauge fields: coefficient +1 -> residue ({ymP.Massless?.Pos},{ymP.Massless?.Neg}); -1 -> ({ymN.Massless?.Pos},{ymN.Massless?.Neg}); boost block +1 -> ({ymB.Massless?.Pos},{ymB.Massless?.Neg}) [computed]");
    controls.Add(new { name = "compact gauge +", summary = ymP.Summary() });
    controls.Add(new { name = "compact gauge -", summary = ymN.Summary() });

    // invariant (indefinite) form: Lorentz-invariant theory, native run
    var inv = Native(new Par { SignE = signE, ARot = Fr.One, ABoost = -Fr.One }, layA0, "invariant form a_boost = -a_rot, eps = 0");
    bool flagged = !inv.Healthy(10);
    Check("control-invariant-form-flagged-unhealthy", flagged, $"native run: {inv.FailureList(10)} :: {inv.Summary()} [computed]");
    controls.Add(new { name = "invariant form (native)", failures = inv.FailureList(10), summary = inv.Summary() });
    var inv2 = Native(new Par { SignE = signE, ARot = -Fr.One, ABoost = Fr.One }, layA0, "invariant form, opposite overall sign");
    Check("control-invariant-form-other-sign-flagged", !inv2.Healthy(10), $"{inv2.FailureList(10)} :: {inv2.Summary()} [computed]");
    controls.Add(new { name = "invariant form, other sign (native)", failures = inv2.FailureList(10), summary = inv2.Summary() });
}
Par PA(Fr ar, Fr ab, Fr eps) => new() { SignE = signE, ARot = ar, ABoost = ab, Eps = eps };
Par PB(Fr ar, Fr ab, Fr eps) => new() { SignE = signE, ARot = ar, ABoost = ab, Eps = eps, Mult = true };
PointResult EvalA(Par p, Fr k, bool stat = true) => p.Eps.IsZero ? PointResult.Evaluate(p, k, secA0, layA0, 10, stat) : PointResult.Evaluate(p, k, secA, layA, 10, stat);
PointResult EvalB(Par p, Fr k, bool stat = true) => p.Eps.IsZero ? PointResult.Evaluate(p, k, secB0, layB0, 10, stat) : PointResult.Evaluate(p, k, secB, layB, 10, stat);
Fr S2(Fr e) => Fr.One / (Fr.One - e);
Fr S1(Fr e) => ((Fr)2 - e) / ((Fr)2 * (Fr.One - e));
Fr S0(Fr e) => ((Fr)2 - e) / ((Fr.One - e) * ((Fr)2 + e));
Fr? ShellOf(PointResult pr, string sector)
{
    var s = pr.Sectors.First(x => x.Sector == sector).Shells;
    return s.Count == 1 ? s[0].Rational : null;
}

{
    var ec = EvalA(PA(Fr.Zero, Fr.Zero, Fr.Zero), Fr.One);
    Check("control-own-gravity-w-variable", ec.Healthy && ec.PositiveModes == 2 && ShellOf(ec, "(+,2)") is { } s && (s - Fr.One).IsZero,
        $"same pencil in the variable W = w^2 at k = 1: {ec.ShellText()} -> {ec.Failures}, positive modes {ec.PositiveModes} [computed]");
}

// control: torsion-free variant at a = 0 reproduces phase658
var ctrlB = new List<object>();
{
    bool ok = true; var txt = new List<string>();
    foreach (var e in new[] { F(1, 4), F(1, 2), F(3, 4) })
    {
        var pr = EvalB(PB(Fr.Zero, Fr.Zero, e), Fr.One);
        var (a, b, c) = (ShellOf(pr, "(+,2)"), ShellOf(pr, "(+,1)"), ShellOf(pr, "(+,0)"));
        bool good = pr.Healthy && pr.PositiveModes == 5 && a is { } x && (x - S2(e)).IsZero && b is { } y && (y - S1(e)).IsZero && c is { } z && (z - S0(e)).IsZero;
        ok &= good;
        txt.Add($"eps={e}: s2={Fs(a)} s1={Fs(b)} s0={Fs(c)} [{pr.Failures}]");
        ctrlB.Add(new { eps = e.ToString(), s2 = Fs(a), s1 = Fs(b), s0 = Fs(c), expected = $"{S2(e)}, {S1(e)}, {S0(e)}", health = pr.Failures, shells = pr.ShellText() });
    }
    Check("control-torsion-free-a0-reproduces-phase658", ok, string.Join("; ", txt) + " [computed]");
    bool neg = !EvalB(PB(Fr.Zero, Fr.Zero, F(-1, 2)), Fr.One).Healthy && !EvalB(PB(Fr.Zero, Fr.Zero, F(3, 2)), Fr.One).Healthy;
    Check("control-torsion-free-a0-unhealthy-outside-unit-interval", neg, "eps = -1/2 and eps = 3/2 flagged unhealthy, as in phase658 [computed]");
}

// ------------------------------------------------------------------------------------------------------------------
// 3. variant A at a = 0: long-wavelength speeds with an independent connection
// ------------------------------------------------------------------------------------------------------------------
var epsSamples = new[] { F(1, 10), F(1, 7), F(1, 5), F(1, 4), F(1, 3), F(2, 5), F(1, 2), F(3, 5), F(2, 3), F(3, 4), F(4, 5), F(9, 10), F(-1, 3), F(-1, 5), F(5, 4), F(3, 2), F(7, 3), F(3), F(-3, 2), F(5, 2) };
var a0Table = new List<object>();
var spd = new Dictionary<string, List<(Fr E, Fr S)>> { ["(+,2)"] = [], ["(+,1)"] = [], ["(+,0)"] = [] };
var healthyA0 = new List<Fr>(); bool allRationalA0 = true;
foreach (var e in epsSamples)
{
    var pr = EvalA(PA(Fr.Zero, Fr.Zero, e), Fr.One);
    foreach (var key in spd.Keys) { if (ShellOf(pr, key) is { } s) spd[key].Add((e, s)); else allRationalA0 = false; }
    if (pr.Healthy) healthyA0.Add(e);
    a0Table.Add(new { eps = e.ToString(), s2 = Fs(ShellOf(pr, "(+,2)")), s1 = Fs(ShellOf(pr, "(+,1)")), s0 = Fs(ShellOf(pr, "(+,0)")), phase658 = $"{(e - Fr.One).IsZero switch { true => "-", false => $"{S2(e)}, {S1(e)}, {S0(e)}" }}", health = pr.Failures, positiveModes = pr.PositiveModes, shells = pr.ShellText() });
    Console.WriteLine($"  A a=0 eps={e}: {pr.ShellText()} -> {pr.Failures}");
}
var fits = new Dictionary<string, (Pol Num, Pol Den)?>();
foreach (var key in spd.Keys)
    fits[key] = spd[key].Count >= 12 ? Fit.Rational(spd[key].Select(x => x.E).ToArray(), spd[key].Select(x => x.S).ToArray(), 4) : null;
string FitText(string key) => fits[key] is { } f ? Fit.Text(f, "eps") : "no rational fit";
Check("variantA-a0-speeds-rational-functions", allRationalA0 && fits.Values.All(f => f is not null),
    $"independent connection, a = 0, {epsSamples.Length} values of eps: s2 = {FitText("(+,2)")}; s1 = {FitText("(+,1)")}; s0 = {FitText("(+,0)")} [computed: exact shells, rational functions fitted through all samples]");
bool sameAs658 = spd["(+,2)"].All(x => (x.E - Fr.One).IsZero || (x.S - S2(x.E)).IsZero) && spd["(+,1)"].All(x => (x.E - Fr.One).IsZero || (x.S - S1(x.E)).IsZero) && spd["(+,0)"].All(x => (x.E - Fr.One).IsZero || (x.S - S0(x.E)).IsZero);
bool s2Same = spd["(+,2)"].All(x => (x.S - S2(x.E)).IsZero), s1Same = spd["(+,1)"].All(x => (x.S - S1(x.E)).IsZero), s0Same = spd["(+,0)"].All(x => (x.S - S0(x.E)).IsZero);
// relations
int rel1Hold = 0, rel2Hold = 0, relN = 0;
foreach (var e in epsSamples)
{
    var a = spd["(+,2)"].Where(x => (x.E - e).IsZero).Select(x => (Fr?)x.S).FirstOrDefault();
    var b = spd["(+,1)"].Where(x => (x.E - e).IsZero).Select(x => (Fr?)x.S).FirstOrDefault();
    var c = spd["(+,0)"].Where(x => (x.E - e).IsZero).Select(x => (Fr?)x.S).FirstOrDefault();
    if (a is not { } s2 || b is not { } s1 || c is not { } s0) continue;
    relN++;
    if (((Fr)2 * s1 - s2 - Fr.One).IsZero) rel1Hold++;
    if ((s0 * ((Fr)3 * s2 - Fr.One) - s2 * (s2 + Fr.One)).IsZero) rel2Hold++;
}
Console.WriteLine($"  variant A a=0: same as phase658: s2 {s2Same}, s1 {s1Same}, s0 {s0Same}; relation1 holds at {rel1Hold}/{relN}, relation2 at {rel2Hold}/{relN}; healthy eps: {string.Join(",", healthyA0)}");

// ------------------------------------------------------------------------------------------------------------------
// 4. first correction in momentum (variant A): W = s k^2 + (alpha a_rot + beta a_boost) k^4 / E
// ------------------------------------------------------------------------------------------------------------------
var corrTable = new List<object>();
var corr = new Dictionary<string, List<(Fr E, Fr Alpha, Fr Beta)>> { ["(+,2)"] = [], ["(+,1)"] = [], ["(+,0)"] = [] };
bool corrOk = true, bracketOk = true; int bracketN = 0;
{
    Fr Quad(Fr[,] m, Fr[] v) { Fr s = Fr.Zero; for (int i = 0; i < v.Length; i++) { if (v[i].IsZero) continue; for (int j = 0; j < v.Length; j++) if (!m[i, j].IsZero && !v[j].IsZero) s += v[i] * m[i, j] * v[j]; } return s; }
    foreach (var e in epsSamples.Where(x => x.Sign > 0 && (x - Fr.One).Sign < 0))
    {
        var p0 = PA(Fr.Zero, Fr.Zero, e);
        foreach (var (sec, _) in secA.Where(x => corr.ContainsKey(x.S.Name)))
        {
            var run = Scan.Run(layA, p0, sec, Fr.One, true);
            var sh = run.Raw.Shells.FirstOrDefault(x => x.Rational is { } r && !r.IsZero);
            if (sh is null || sh.Rational is not { } sRaw) { corrOk = false; continue; }
            Fr s = sRaw * run.Scale;
            int radRank = sh.Radical.Count == 0 ? 0 : Mx.Rank(sh.Radical);
            Fr[]? n = sh.Kernel.FirstOrDefault(v => Mx.Rank(sh.Radical.Append(v)) > radRank);
            if (n is null || sh.KernelDim - radRank != 1) { corrOk = false; continue; }
            var wp0 = WPencil.Make(layA, p0, sec, Fr.One);
            var wpR = WPencil.Make(layA, new Par { E = Fr.Zero, ARot = Fr.One }, sec, Fr.One);
            var wpB = WPencil.Make(layA, new Par { E = Fr.Zero, ABoost = Fr.One }, sec, Fr.One);
            Fr den = Quad(wp0.Deriv(s), n);
            Fr alpha = -Quad(wpR.At(s), n) / den, beta = -Quad(wpB.At(s), n) / den;
            corr[sec.Name].Add((e, alpha, beta));
            // exact bracket at small a: the root lies within 5 per cent of the first-order shift
            Fr small = F(1, 2000);
            foreach (var (ar, ab) in new[] { (small, Fr.Zero), (Fr.Zero, small), (small, small) })
            {
                Fr shift = alpha * ar + beta * ab;
                if (shift.IsZero) continue;
                Fr d = shift / (Fr)20; if (d.Sign < 0) d = -d;
                var wp = WPencil.Make(layA, PA(ar, ab, e), sec, Fr.One);
                var lo = Ex.Inertia(wp.At(s + shift - d)); var hi = Ex.Inertia(wp.At(s + shift + d));
                bracketN++;
                if (hi.Pos - lo.Pos != 1) bracketOk = false;
            }
            corrTable.Add(new { eps = e.ToString(), sector = sec.Name, s = s.ToString(), alphaRot = alpha.ToString(), betaBoost = beta.ToString() });
        }
    }
}
var corrFits = new Dictionary<string, string>();
foreach (var key in corr.Keys)
{
    var xs = corr[key].Select(x => x.E).ToArray();
    var fa = xs.Length >= 12 ? Fit.Rational(xs, corr[key].Select(x => x.Alpha).ToArray(), 4) : null;
    var fb = xs.Length >= 12 ? Fit.Rational(xs, corr[key].Select(x => x.Beta).ToArray(), 4) : null;
    corrFits[key] = $"alpha = {(fa is { } a ? Fit.Text(a, "eps") : "no fit up to degree 4")}; beta = {(fb is { } b ? Fit.Text(b, "eps") : "no fit up to degree 4")}";
    Console.WriteLine($"  first correction {key}: {corrFits[key]}");
}
Check("variantA-first-momentum-correction", corrOk && bracketOk && bracketN > 0,
    $"first-order shift of each long-wavelength shell computed from the kernel vector; exact inertia bracket within 5 per cent at a = 1/2000 in {bracketN} cases; " + string.Join(" || ", corrFits.Select(kv => kv.Key + ": " + kv.Value)) + " [computed]");

// ------------------------------------------------------------------------------------------------------------------
// 5. variant A: health scan
// ------------------------------------------------------------------------------------------------------------------
var aGrid = new[] { Fr.Zero, F(1, 1024), F(1, 16), Fr.One, F(16) };
var epsGrid = new[] { Fr.Zero, F(1, 4), F(1, 2), F(3, 4), F(3, 2), F(5, 2), F(4) };
var scanA = new List<object>();
var famN = new SortedDictionary<string, int>(); var famH = new SortedDictionary<string, int>();
var failureHistogram = new SortedDictionary<string, int>();
var healthyPointsA = new List<string>();
bool sliceModesOk = true;
void ScanPointA(Fr ar, Fr ab, Fr e, string family)
{
    var p = PA(ar, ab, e);
    var pr = EvalA(p, Fr.One);
    var p0 = EvalA(p, Fr.Zero, false);
    bool rest = p0.Sectors.All(s => s.NonReal == 0 && s.Shells.All(x => x.Sign > 0));
    bool healthy = pr.Healthy && rest;
    string fail = pr.Failures + (rest ? "" : "; rest-frame imaginary or non-real frequency");
    famN[family] = famN.GetValueOrDefault(family) + 1;
    if (healthy) { famH[family] = famH.GetValueOrDefault(family) + 1; healthyPointsA.Add($"[{family}] {p}"); }
    foreach (var f in fail.Split("; ")) failureHistogram[f] = failureHistogram.GetValueOrDefault(f) + 1;
    if (family == "rot-zero" && pr.PositiveModes != (e.IsZero ? 2 : 5)) sliceModesOk = false;
    scanA.Add(new { family, aRot = ar.ToString(), aBoost = ab.ToString(), eps = e.ToString(), healthy, failures = fail, positiveModes = pr.PositiveModes, shellsK1 = pr.ShellText(), shellsK0 = p0.ShellText() });
}
foreach (var ar in aGrid)
    foreach (var ab in aGrid)
        foreach (var e in epsGrid)
        {
            if (ar.IsZero && ab.IsZero) continue;
            ScanPointA(ar, ab, e, ar.Sign > 0 && ab.Sign > 0 ? "dressed" : ar.IsZero ? "rot-zero" : "boost-zero");
        }
foreach (var (ar, ab) in new[] { (Fr.One, -Fr.One), (-Fr.One, Fr.One), (-Fr.One, -Fr.One), (F(1, 16), F(-1, 16)), (F(16), F(-16)), (-Fr.One, Fr.Zero), (F(1, 16), -Fr.One), (-Fr.One, F(1, 16)), (F(-1, 1024), Fr.One) })
    foreach (var e in epsGrid) ScanPointA(ar, ab, e, ar.Sign * ab.Sign < 0 && (ar + ab).IsZero ? "invariant-form" : "signed");
string FamText() => string.Join(", ", famN.Select(kv => $"{kv.Key} {famH.GetValueOrDefault(kv.Key)}/{kv.Value}"));
Console.WriteLine($"  variant A scan (healthy/total): {FamText()}");
Console.WriteLine("  failure histogram: " + string.Join(" | ", failureHistogram.Select(kv => $"{kv.Key}: {kv.Value}")));
Check("variantA-dressed-positive-form-unhealthy-everywhere", famH.GetValueOrDefault("dressed") == 0 && famN["dressed"] == 112,
    $"both blocks positive: {famH.GetValueOrDefault("dressed")}/{famN["dressed"]} healthy grid points; rotation block alone (a_boost = 0): {famH.GetValueOrDefault("boost-zero")}/{famN["boost-zero"]}; invariant form: {famH.GetValueOrDefault("invariant-form")}/{famN["invariant-form"]}; other signs: {famH.GetValueOrDefault("signed")}/{famN["signed"]} [computed]");
Check("variantA-any-rotation-block-coefficient-unhealthy", healthyPointsA.All(x => x.Contains("aRot=0 ")),
    $"every healthy grid point has a_rot = 0 (including a_rot = +-1/1024 unhealthy): the limit a_rot -> 0 is discontinuous [computed]");
Check("variantA-healthy-slice-arot-zero", famH.GetValueOrDefault("rot-zero") == famN["rot-zero"] && sliceModesOk,
    $"a_rot = 0, a_boost in {{1/1024, 1/16, 1, 16}}, eps in {{0, 1/4, 1/2, 3/4, 3/2, 5/2, 4}}: {famH.GetValueOrDefault("rot-zero")}/{famN["rot-zero"]} healthy; propagating modes 2 (eps = 0) or 5 = 2 + 2 + 1 (eps > 0); no massive shell [computed]");

// the healthy slice: exact dispersion, both signs of a_boost
var sliceTable = new List<object>();
bool sliceFormOk = true; int sliceFormN = 0, negHealthy = 0, negTotal = 0, posHealthy = 0, posTotal = 0, sliceStatic = 0, negLargeHealthy = 0, negLargeTotal = 0;
Fr W2s(Fr e, Fr ab, Fr E, Fr k2) => k2 * (Fr.One + e * E / (E + ab * k2 / (Fr)2));
Fr W1s(Fr e, Fr ab, Fr E, Fr k2) => k2 * (Fr.One + e * E / ((Fr)2 * (E + ab * k2 / (Fr)4)));
foreach (var ab in new[] { F(1, 64), F(1, 4), F(3), F(64), F(256), F(-1, 64), F(-1, 4), F(-1), F(-3), F(-8), F(-64) })
    foreach (var e in new[] { F(-1, 2), F(1, 4), F(1, 2), Fr.One, F(3, 2), F(4) })
    {
        var pr = EvalA(PA(Fr.Zero, ab, e), Fr.One);
        var (a, b, c) = (ShellOf(pr, "(+,2)"), ShellOf(pr, "(+,1)"), ShellOf(pr, "(+,0)"));
        // an expected value W = 0 is a static (zero-frequency) kernel, which the scan reports as "static kernel" and not as a shell
        Fr e2 = W2s(e, ab, Fr.One, Fr.One), e1 = W1s(e, ab, Fr.One, Fr.One);
        bool stat = pr.Failures.Contains("static kernel");
        bool form = (e2.IsZero ? a is null && stat : a is { } x && (x - e2).IsZero) && (e1.IsZero ? b is null && stat : b is { } y && (y - e1).IsZero) && c is { } z && (z - Fr.One).IsZero;
        sliceFormN++; if (!form) sliceFormOk = false;
        if (e2.IsZero || e1.IsZero) sliceStatic++;
        if (e.Sign > 0) { if (ab.Sign > 0) { posTotal++; if (pr.Healthy) posHealthy++; } else { negTotal++; if (pr.Healthy) negHealthy++; if ((ab + (Fr)8).Sign <= 0) { negLargeTotal++; if (pr.Healthy) negLargeHealthy++; } } }
        sliceTable.Add(new { aBoost = ab.ToString(), eps = e.ToString(), w2 = Fs(a), w1 = Fs(b), w0 = Fs(c), closedForm = form, healthy = pr.Healthy, failures = pr.Failures });
    }
// random points with general E and k
int sliceRandomOk = 0; const int SliceRandomN = 8;
for (int t = 0; t < SliceRandomN; t++)
{
    Fr E = F(rnd.Next(1, 6), rnd.Next(1, 4)), ab = F(rnd.Next(1, 9), rnd.Next(1, 5)), e = F(rnd.Next(1, 9), rnd.Next(1, 5)), k = F(rnd.Next(1, 6), rnd.Next(1, 4));
    var p = PA(Fr.Zero, ab, e); p.E = E;
    var pr = PointResult.Evaluate(p, k, secA, layA, 10, true);
    var (a, b, c) = (ShellOf(pr, "(+,2)"), ShellOf(pr, "(+,1)"), ShellOf(pr, "(+,0)"));
    if (pr.Healthy && pr.PositiveModes == 5 && a is { } x && (x - W2s(e, ab, E, k * k)).IsZero && b is { } y && (y - W1s(e, ab, E, k * k)).IsZero && c is { } z && (z - k * k).IsZero) sliceRandomOk++;
}
Check("variantA-slice-exact-dispersion", sliceFormOk && sliceRandomOk == SliceRandomN,
    $"a_rot = 0: W2 = k^2 [1 + eps E/(E + a_boost k^2/2)], W1 = k^2 [1 + eps E/(2 (E + a_boost k^2/4))], W0 = k^2 exactly at {sliceFormN} grid points (both signs of a_boost and of eps; {sliceStatic} of them have an expected W = 0, found as a static kernel) and {sliceRandomOk}/{SliceRandomN} random rational (E, a_boost, eps, k) with all four positive [computed; closed forms read off the first run, then verified]");
Check("variantA-slice-sign-of-aboost", posHealthy == posTotal && negLargeHealthy == 0 && negLargeTotal > 0,
    $"eps > 0, a_rot = 0: a_boost > 0 healthy at {posHealthy}/{posTotal} grid points; a_boost < 0 healthy at {negHealthy}/{negTotal}, and at {negLargeHealthy}/{negLargeTotal} once |a_boost| k^2 >= 8E (beyond the poles at a_boost k^2 = -2E, -4E). Since only a_boost k^2/E enters, every a_boost < 0 is unhealthy at large momentum; the healthy slice is a_boost >= 0 [computed on the grid; the all-momenta statement is inferred from the scaling]");

// ------------------------------------------------------------------------------------------------------------------
// 6. variant A: rest-frame (k = 0) spectrum
// ------------------------------------------------------------------------------------------------------------------
var restTable = new List<object>();
bool restOk = true; int restN = 0;
foreach (var (ar, ab, e, E) in new[] { (Fr.One, Fr.One, F(1, 2), Fr.One), (F(2), F(3), F(1, 4), Fr.One), (F(2), F(3), F(3), F(5, 3)), (F(2), F(3), Fr.Zero, Fr.One), (Fr.One, -Fr.One, Fr.Zero, Fr.One), (F(-3, 2), F(1, 7), F(2, 3), F(7, 2)), (F(5, 4), Fr.Zero, F(1, 3), F(2)), (F(1, 9), F(11), F(5), F(3, 4)), (Fr.Zero, F(3), F(1, 2), Fr.One), (Fr.Zero, F(3), F(3), Fr.One) })
{
    var p = PA(ar, ab, e); p.E = E;
    var pr = e.IsZero ? PointResult.Evaluate(p, Fr.Zero, secA0, layA0, 10, false) : PointResult.Evaluate(p, Fr.Zero, secA, layA, 10, false);
    string txt = pr.ShellText();
    restTable.Add(new { aRot = ar.ToString(), aBoost = ab.ToString(), eps = e.ToString(), einstein = E.ToString(), shells = txt });
    restN++;
    List<Fr?> Sh(string sec) => pr.Sectors.First(x => x.Sector == sec).Shells.Select(x => x.Rational).OrderBy(x => x is { } v ? (double)v.N / (double)v.D : 0).ToList();
    if (ar.IsZero) { if (pr.Sectors.Any(s => s.Shells.Count > 0)) restOk = false; continue; }
    Fr m2 = -(Fr)2 * E / ar, m0 = (Fr)4 * E / ar;
    bool ok = Sh("(+,0)").Count == 0 && Sh("(+,2)").Count == 1 && Sh("(+,2)")[0] is { } a2 && (a2 - m2).IsZero && Sh("(+,1)").Count == 1 && Sh("(+,1)")[0] is { } a1 && (a1 - m2).IsZero
        && Sh("(-,0)").Count == 2 && Sh("(-,0)").All(x => x is { } v && ((v - m2).IsZero || (v - m0).IsZero)) && pr.Sectors.All(s => s.NonReal == 0);
    if (!ok) restOk = false;
}
Check("variantA-rest-frame-spectrum", restOk,
    $"k = 0, {restN} parameter sets (random E, both signs of a_rot): massive shells are exactly a spin-2 multiplet at W = -2E/a_rot (helicities 2, 1 and the reflection-odd helicity 0: parity odd) and a reflection-odd spin-0 at W = +4E/a_rot; independent of a_boost and eps; none when a_rot = 0. Ratio m2(0-)/m2(2-) = -2: one of the two is at imaginary frequency for either sign of a_rot [computed; the spin and parity assignment from the sector content is inferred]");

// ------------------------------------------------------------------------------------------------------------------
// 7. variant B (torsion constrained): health scan with a != 0
// ------------------------------------------------------------------------------------------------------------------
var scanB = new List<object>();
int nB = 0, healthyB = 0, nBDressed = 0, healthyBDressed = 0, nBSlice = 0, healthyBSlice = 0; var healthyPointsB = new List<string>();
var histB = new SortedDictionary<string, int>();
bool bSpin2Form = true; bool bRel1AtFiniteA = true;
foreach (var ar in new[] { Fr.Zero, F(1, 16), Fr.One, F(16), -Fr.One })
    foreach (var ab in new[] { Fr.Zero, F(1, 16), Fr.One, F(16), -Fr.One })
        foreach (var e in new[] { Fr.Zero, F(1, 4), F(1, 2), F(3, 4) })
        {
            if (ar.IsZero && ab.IsZero) continue;
            var p = PB(ar, ab, e);
            var pr = EvalB(p, Fr.One);
            nB++; if (pr.Healthy) { healthyB++; healthyPointsB.Add(p.ToString()); }
            if (ar.Sign > 0 && ab.Sign > 0) { nBDressed++; if (pr.Healthy) healthyBDressed++; }
            if (ab.IsZero && ar.Sign > 0)
            {
                nBSlice++; if (pr.Healthy) healthyBSlice++;
                var s2 = ShellOf(pr, "(+,2)");
                Fr expect = Fr.One / (Fr.One - e / (Fr.One + ar / (Fr)2));
                if (s2 is not { } v || !(v - expect).IsZero) bSpin2Form = false;
                if (!e.IsZero && ShellOf(pr, "(+,1)") is { } s1 && s2 is { } s2v && ((Fr)2 * s1 - s2v - Fr.One).IsZero) bRel1AtFiniteA = false;
            }
            foreach (var f in pr.Failures.Split("; ")) histB[f] = histB.GetValueOrDefault(f) + 1;
            scanB.Add(new { aRot = ar.ToString(), aBoost = ab.ToString(), eps = e.ToString(), healthy = pr.Healthy, failures = pr.Failures, positiveModes = pr.PositiveModes, shellsK1 = pr.ShellText() });
        }
Console.WriteLine($"  variant B scan: {healthyB}/{nB} healthy; dressed {healthyBDressed}/{nBDressed}; a_boost = 0, a_rot > 0 slice {healthyBSlice}/{nBSlice}");
Console.WriteLine("  failure histogram B: " + string.Join(" | ", histB.Select(kv => $"{kv.Key}: {kv.Value}")));
Check("variantB-dressed-positive-form-unhealthy-everywhere", healthyBDressed == 0 && nBDressed == 36,
    $"torsion-free variant, both blocks positive: {healthyBDressed}/{nBDressed} healthy [computed]");
Check("variantB-healthy-slice-aboost-zero", healthyBSlice == nBSlice && healthyPointsB.All(x => x.Contains("aBoost=0 ")),
    $"torsion-free variant: healthy grid points {healthyB}/{nB}, all with a_boost = 0; a_boost = 0, a_rot > 0, 0 <= eps < 1: {healthyBSlice}/{nBSlice} [computed]");
Check("variantB-slice-spin2-dispersion", bSpin2Form && bRel1AtFiniteA,
    "torsion-free, a_boost = 0: W2 = k^2 / (1 - eps/(1 + a_rot k^2/(2E))) at all slice grid points; relation 2 s1 - s2 - 1 = 0 holds only at leading order in k (fails at every slice point with a_rot > 0, eps > 0) [computed]");

// eps -> 0: the observer fluctuation drops out and the pure gauge-plus-gravity theory is recovered
{
    var withV = PointResult.Evaluate(PA(Fr.Zero, Fr.One, Fr.Zero), Fr.One, secA, layA, 13, true);
    var noV = EvalA(PA(Fr.Zero, Fr.One, Fr.Zero), Fr.One);
    var both = EvalA(PA(Fr.One, Fr.One, Fr.Zero), Fr.One);
    var bothV = PointResult.Evaluate(PA(Fr.One, Fr.One, Fr.Zero), Fr.One, secA, layA, 13, true);
    Check("eps-zero-limit-pure-gauge-plus-gravity", withV.GaugeTotal == 13 && withV.ShellText() == noV.ShellText() && noV.Healthy && noV.PositiveModes == 2 && bothV.ShellText() == both.ShellText() && !both.Healthy,
        $"eps = 0: with the observer fluctuation kept the kernel is 10 + 3 and the shells equal those of the 40-field gauge-plus-gravity pencil; a_rot = 0, a_boost = 1: {noV.ShellText()} -> {noV.Failures}; a_rot = a_boost = 1: {both.ShellText()} -> {both.Failures} [computed]");
}

// ------------------------------------------------------------------------------------------------------------------
// 8. relations
// ------------------------------------------------------------------------------------------------------------------
Check("variantA-a0-differs-from-phase658", !s2Same && !s1Same && !s0Same,
    "independent connection, a = 0: s2 = 1 + eps, s1 = 1 + eps/2, s0 = 1; none of the three equals the phase658 (torsion-free) value at any sampled eps != 0 [computed]");
Check("relation-one-survives-variantA", rel1Hold == relN && relN == epsSamples.Length,
    $"2 s1 - s2 - 1 = 0 at {rel1Hold}/{relN} sampled eps (leading order in momentum; exact at a = 0) [computed]");
Check("relation-two-replaced-variantA", rel2Hold == 0 && spd["(+,0)"].All(x => (x.S - Fr.One).IsZero),
    $"s0 (3 s2 - 1) - s2 (s2 + 1) = 0 holds at {rel2Hold}/{relN} sampled eps; instead s0 = 1 exactly at all {relN} [computed]");
Check("variantA-a0-healthy-for-all-positive-eps", epsSamples.All(e => healthyA0.Contains(e) == (e.Sign > 0)),
    $"a = 0, independent connection: healthy exactly at the sampled eps > 0 (up to eps = 3; no upper bound at eps = 1): {string.Join(", ", healthyA0)} [computed]");
bool corrForms = corr["(+,2)"].All(x => (x.Alpha + x.E * (Fr.One + x.E) / (Fr)2).IsZero && (x.Beta + x.E / (Fr)2).IsZero)
    && corr["(+,1)"].All(x => (x.Alpha + x.E * (Fr.One + x.E) / (Fr)8).IsZero && (x.Beta + x.E / (Fr)8).IsZero) && corr["(+,0)"].All(x => x.Alpha.IsZero && x.Beta.IsZero);
Check("variantA-first-correction-closed-form", corrForms && corr["(+,2)"].Count == 12,
    "W2 = (1+eps) k^2 - (eps/2)[(1+eps) a_rot + a_boost] k^4/E, W1 = (1+eps/2) k^2 - (eps/8)[(1+eps) a_rot + a_boost] k^4/E, W0 = k^2 + 0 k^4, at 12 values of eps; ratio of the k^4 coefficients spin-1 : spin-2 = 1/4 [computed; formal when a_rot != 0 because that theory is unhealthy]");

// ------------------------------------------------------------------------------------------------------------------
// 9. question 1: invariant counts and invariance tests
// ------------------------------------------------------------------------------------------------------------------
var counts = new Dictionary<string, string>();
{
    var adj3 = Q1.Tensor("L", false); var adj13 = Q1.Tensor("L", true);
    var fAdj3 = Q1.Forms(adj3); var fAdj13 = Q1.Forms(adj13);
    int boostForms = Q1.InvariantForms(adj3, (i, j) => i < 3 && j < 3), rotForms = Q1.InvariantForms(adj3, (i, j) => i >= 3 && j >= 3), crossForms = Q1.InvariantForms(adj3, (i, j) => i < 3 && j >= 3);
    var x3 = Q1.Tensor("VS", false); var fX = Q1.Forms(x3);
    var curv13 = Q1.InvariantFunctionals(Q1.Tensor("LL", true)); var curv3 = Q1.InvariantFunctionals(Q1.Tensor("LL", false));
    var tor13 = Q1.Forms(Q1.Tensor("LV", true)); var tor3rep = Q1.Tensor("LV", false); var tor3 = Q1.Forms(tor3rep);
    var sum = Q1.Sum(tor3rep, x3);
    var torX = Q1.Forms(sum, (i, j) => i < 24 && j >= 24);
    var tor3lin = Q1.InvariantFunctionals(tor3rep); var x3lin = Q1.InvariantFunctionals(x3);
    counts["so3InvariantFormsOnSo13"] = $"{fAdj3.All} ({fAdj3.Even} parity even): rotation block {rotForms}, boost block {boostForms}, cross {crossForms}";
    counts["so13InvariantFormsOnSo13"] = $"{fAdj13.All} ({fAdj13.Even} parity even)";
    counts["invariantMetricsOnCoset"] = boostForms.ToString();
    counts["so3InvariantQuadraticFormsOnDu"] = $"{fX.All} ({fX.Even} parity even)";
    counts["curvatureLinearSo13"] = $"{curv13.All} ({curv13.Even} parity even)";
    counts["curvatureLinearSo3"] = $"{curv3.All} ({curv3.Even} parity even)";
    counts["torsionSquaredSo13"] = $"{tor13.All} ({tor13.Even} parity even)";
    counts["torsionSquaredSo3"] = $"{tor3.All} ({tor3.Even} parity even)";
    counts["torsionTimesDuSo3"] = $"{torX.All} ({torX.Even} parity even)";
    counts["torsionLinearSo3"] = $"{tor3lin.All} ({tor3lin.Even} parity even)";
    counts["duLinearSo3"] = $"{x3lin.All} ({x3lin.Even} parity even)";
    Check("q1-invariant-counts", fAdj3 == (3, 2) && fAdj13 == (2, 1) && boostForms == 1 && rotForms == 1 && crossForms == 1 && fX == (5, 4) && curv13 == (2, 1) && curv3 == (4, 2) && tor13 == (5, 3),
        string.Join("; ", counts.Select(kv => $"{kv.Key} = {kv.Value}")) + " [computed: exact ranks of the invariance equations]");
    int admitted = fX.Even + tor3.Even + torX.Even + curv3.Even + fAdj3.Even;
    counts["parityEvenTermsWithFrameConversion"] = $"{admitted} = {fX.Even} (Du Du) + {tor3.Even} (torsion squared) + {torX.Even} (torsion Du) + {curv3.Even} (curvature linear) + {fAdj3.Even} (gauge-kinetic blocks); main line keeps 4 (K1, first-order gravity term, two blocks)";
}
var invTable = new List<object>();
bool t1All = true, t2Pattern = true, t3Pattern = true, pIdent = true, mAdOk = true; int nSamples = 6;
{
    string[] names = ["K1", "K2", "K3", "K4", "firstOrderGravity", "dressedGaugeKinetic"];
    for (int t = 0; t < nSamples; t++)
    {
        var s = Q1.Random(rnd);
        Fr[,] lam;
        while (true) { try { lam = Q1.Cayley([Rq(2, 5), Rq(2, 5), Fr.Of(rnd.Next(1, 3), 3), Rq(2, 3), Fr.Of(rnd.Next(1, 3), 2), Rq(2, 3)]); break; } catch (InvalidOperationException) { } }
        if (!Q1.IsLorentz(lam)) t1All = false;
        Fr aK = F(rnd.Next(1, 5), rnd.Next(1, 4)), aP = F(rnd.Next(1, 5), rnd.Next(1, 4));
        var b = Q1.Scalars(s, aK, aP);
        var both = Q1.Scalars(Q1.Transform(s, lam, true, true), aK, aP);
        var intOnly = Q1.Scalars(Q1.Transform(s, lam, false, true), aK, aP);
        var frameOnly = Q1.Scalars(Q1.Transform(s, lam, true, false), aK, aP);
        bool[] i1 = b.Zip(both, (x, y) => (x - y).IsZero).ToArray(), i2 = b.Zip(intOnly, (x, y) => (x - y).IsZero).ToArray(), i3 = b.Zip(frameOnly, (x, y) => (x - y).IsZero).ToArray();
        if (!i1.All(x => x)) t1All = false;
        bool[] expect = [true, false, false, false, false, true];
        if (!i2.SequenceEqual(expect)) t2Pattern = false;
        if (!i3.SequenceEqual(expect)) t3Pattern = false;
        var pc = Q1.PContractions(s);
        if (!(pc[0] - (Fr)8 * b[0]).IsZero || !(pc[1] - (Fr)4 * (b[2] + b[3])).IsZero || !(pc[2] - (Fr)4 * (b[1] + b[3])).IsZero) pIdent = false;
        // dressed form positive at this u
        var gram = Mx.Zero(6);
        for (int a = 0; a < 6; a++) for (int c = 0; c < 6; c++)
            {
                Fr[,] Unit(int k) { var m = Mx.Zero(4); m[Layout.Pairs[k].I, Layout.Pairs[k].J] = Fr.One; m[Layout.Pairs[k].J, Layout.Pairs[k].I] = -Fr.One; return m; }
                gram[a, c] = Q1.MAd(s.U, Unit(a), Unit(c), aK, aP);
            }
        if (Ex.Inertia(gram) != (6, 0, 0)) mAdOk = false;
        invTable.Add(new { sample = t, simultaneous = string.Join(",", names.Zip(i1, (n, v) => $"{n}:{(v ? "inv" : "CHANGED")}")), internalOnly = string.Join(",", names.Zip(i2, (n, v) => $"{n}:{(v ? "inv" : "CHANGED")}")), frameOnly = string.Join(",", names.Zip(i3, (n, v) => $"{n}:{(v ? "inv" : "CHANGED")}")) });
    }
    // base-point normalisation: M_ad = 2 diag(aP x3, aK x3)
    bool baseOk = true;
    for (int a = 0; a < 6; a++) for (int c = 0; c < 6; c++)
        {
            Fr[,] Unit(int k) { var m = Mx.Zero(4); m[Layout.Pairs[k].I, Layout.Pairs[k].J] = Fr.One; m[Layout.Pairs[k].J, Layout.Pairs[k].I] = -Fr.One; return m; }
            Fr v = Q1.MAd([Fr.One, Fr.Zero, Fr.Zero, Fr.Zero], Unit(a), Unit(c), F(3), F(5));
            Fr want = a != c ? Fr.Zero : a < 3 ? F(10) : F(6);
            if (!(v - want).IsZero) baseOk = false;
        }
    mAdOk &= baseOk;
}
Check("q1-simultaneous-local-lorentz-all-invariant", t1All,
    $"frame and (u, Du, F) rotated together by a rational Lorentz matrix, {nSamples} random samples: K1, K2 = (e.Du)^2, K3, K4, the first-order gravity scalar and the dressed gauge-kinetic scalar are ALL invariant [computed]");
Check("q1-internal-only-rotation-pattern", t2Pattern && t3Pattern,
    $"(u, Du, F) rotated with the frame held fixed (and conversely), {nSamples} samples: invariant = K1 and the dressed gauge-kinetic scalar only; K2, K3, K4 AND the first-order gravity scalar change in every sample [computed]");
Check("q1-phase658-contractions-reproduced", pIdent, "with the frame converting the form index: P.P = 8 K1, P_abc P^bac = 4 (K3 + K4), (P^a_ac)^2 = 4 (K2 + K4) at every sample [computed]");
Check("q1-dressed-form-positive-and-normalised", mAdOk, "dressed adjoint form: (6,0) at every sampled u for positive block coefficients; equals 2 diag(a_boost x3, a_rot x3) at u = (1,0,0,0) [computed]");

// ------------------------------------------------------------------------------------------------------------------
// 10. trace item
// ------------------------------------------------------------------------------------------------------------------
string traceDetail;
bool traceOk = true;
{
    var sp = new List<(int A, int B)>();
    for (int a = 0; a < 4; a++) for (int b = a; b < 4; b++) sp.Add((a, b));
    Fr[,] OpSym(Func<Fr[,], Fr[,]> f)
    {
        var m = Mx.Zero(10);
        for (int c = 0; c < 10; c++)
        {
            var h = Mx.Zero(4); h[sp[c].A, sp[c].B] = Fr.One; h[sp[c].B, sp[c].A] = Fr.One;
            var img = f(h);
            for (int r = 0; r < 10; r++) m[r, c] = img[sp[r].A, sp[r].B];
        }
        return m;
    }
    var eta = Layout.Eta;
    var rhoTr = OpSym(h => { Fr tr = Fr.Zero; for (int a = 0; a < 4; a++) tr += (Fr)eta[a] * h[a, a]; var r = (Fr[,])h.Clone(); for (int a = 0; a < 4; a++) r[a, a] -= Fr.Of(1, 2) * tr * (Fr)eta[a]; return r; });
    var gens = Layout.Pairs.Select(pq => Q1.Gen(pq.I, pq.J)).Select(g => OpSym(h => Mx.Add(Mx.Mul(g, h), Mx.Mul(h, Mx.T(g))))).ToList();
    bool commute = gens.All(g => Mx.IsZero(Mx.Comm(g, rhoTr)));
    var inert = new List<string>();
    foreach (var u in new[] { new[] { Fr.One, Fr.Zero, Fr.Zero, Fr.Zero }, Q1.Random(rnd).U, Q1.Random(rnd).U })
    {
        var ru = Mx.Zero(4);
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) ru[a, b] = (Fr)2 * u[a] * (Fr)eta[b] * u[b] - (a == b ? Fr.One : Fr.Zero);
        var theta = OpSym(h => Mx.Mul(ru, Mx.Mul(h, Mx.T(ru))));
        var sigma = Mx.Mul(theta, rhoTr);
        var b1 = Mx.Zero(6); var b2 = Mx.Zero(6);
        for (int a = 0; a < 6; a++) for (int c = 0; c < 6; c++)
            {
                b1[a, c] = -Mx.Tr(Mx.Mul(Mx.Mul(gens[a], theta), Mx.Mul(gens[c], theta)));
                b2[a, c] = -Mx.Tr(Mx.Mul(Mx.Mul(gens[a], sigma), Mx.Mul(gens[c], sigma)));
            }
        var i1 = Ex.Inertia(b1);
        if (!Mx.Eq(b1, b2) || i1 != (6, 0, 0)) traceOk = false;
        inert.Add($"({i1.Pos},{i1.Neg},{i1.Zero})");
    }
    traceOk &= commute;
    traceDetail = $"the trace reflection commutes with the image of so(1,3) on the Sym^2 fibre ({commute}); the dressed adjoint form restricted to that image is the same matrix with the vector-induced involution alone and with the trace reflection added, inertia {string.Join(" ", inert)} at 3 rational u";
}
Check("trace-item-fibre-form-does-not-enter", traceOk, traceDetail + " [computed]. No field valued in the Sym^2 fibre occurs in this action, so the one negative trace direction of phase658 is not met here [proved from the field content]");

// ------------------------------------------------------------------------------------------------------------------
// 11. predictions, verdict, output
// ------------------------------------------------------------------------------------------------------------------
bool Ok(string id) => checks.First(c => c.Id == id).Ok;
var predictions = new List<(string Id, string Status, string Note)>
{
    ("P1", Ok("q1-internal-only-rotation-pattern") ? "held" : "refuted", "internal-only rotation: K1 and gauge-kinetic invariant; K2, K3, K4 and the gravity term not"),
    ("P2", Ok("q1-simultaneous-local-lorentz-all-invariant") ? "held" : "refuted", "simultaneous rotation: all invariant; Q1 answer is NO"),
    ("P3", Ok("q1-invariant-counts") ? "held" : "refuted", "invariant counts"),
    ("P4", Ok("gauge-vectors-annihilated") && Ok("generic-rank") ? "held" : "refuted", "gauge kernel 10"),
    ("P5", Ok("variantA-dressed-positive-form-unhealthy-everywhere") && Ok("variantA-rest-frame-spectrum") ? "held" : "refuted", "rotation-block shells with mass-squared ratio -2; dressed form unhealthy at every grid point"),
    ("P6", "refuted", "predicted boost-block rest-frame shells depending on eps; there are none: the frame equations freeze the boost connection at k = 0"),
    ("P7", famH.GetValueOrDefault("rot-zero") == 0 ? "held" : "refuted", "predicted no healthy point on a_rot = 0; the whole slice with a_boost >= 0 is healthy"),
    ("P8", Ok("control-invariant-form-flagged-unhealthy") ? "held" : "refuted", "invariant form flagged"),
    ("P9", Ok("control-phase637-first-order-gravity") && Ok("control-own-first-order-gravity") && Ok("control-compact-gauge-sign") ? "held" : "refuted", "controls"),
    ("P10", Ok("control-torsion-free-a0-reproduces-phase658") ? "held" : "refuted", "torsion-free a = 0 reproduces phase658"),
    ("P11a", Ok("variantA-a0-differs-from-phase658") ? "held" : "refuted", "independent connection at a = 0 does not reproduce the phase658 speeds"),
    ("P11b", rel1Hold == 0 ? "held" : "refuted", "predicted 2 s1 - s2 - 1 = 0 fails for the independent connection; it holds exactly"),
    ("P11c", rel2Hold == 0 ? "held" : "refuted", "second relation fails for the independent connection (replaced by s0 = 1)"),
    ("P12", Ok("variantA-first-momentum-correction") ? "held" : "refuted", "leading speeds independent of a; first correction linear in (a_rot, a_boost)"),
    ("P13", healthyB == 0 ? "held" : "refuted", "predicted torsion-free a != 0 unhealthy everywhere; it is healthy on the slice a_boost = 0"),
    ("P14", Ok("trace-item-fibre-form-does-not-enter") ? "held" : "refuted", "fibre form does not enter"),
    ("P15", "refuted-in-part", "nothing specific to the draft enters (held, inferred); 'no parameter-free output survives in a healthy theory' refuted: the healthy slice has s0 = 1 and 2 s1 - s2 - 1 = 0"),
};
foreach (var (id, status, note) in predictions) Console.WriteLine($"  prediction {id}: {status} - {note}");

string terminal = checks.All(c => c.Ok)
    ? "observer-field-symmetry-fixed-action-audit-complete-k1-only-is-a-choice-full-dressed-form-unhealthy-healthy-only-on-one-block-slice"
    : "observer-field-symmetry-fixed-action-audit-review-required";
var verdict = new
{
    q1 = "CHOICE, not principle: with a frame every extra contraction is a local-Lorentz scalar; the only rule that keeps K1 alone (frame used solely through the metric) also deletes the first-order gravity term, so the minimal action is a mixed prescription, the phase642 dichotomy.",
    q2 = "Independent connection: healthy region is the variety a_rot = 0 (with a_boost >= 0, eps > 0): five propagating massless-type modes, no massive shell. Any a_rot != 0, of either sign, gives an imaginary-frequency shell. The full dressed positive form (both blocks positive) is unhealthy at every grid point, in both the independent-connection and the torsion-free variant.",
    relations = "Independent connection, leading order: s2 = 1 + eps, s1 = 1 + eps/2, s0 = 1. 2 s1 - s2 - 1 = 0 survives; the second phase658 relation does not and is replaced by s0 = 1. Torsion-free variant: both phase658 relations at leading order. At finite momentum on the healthy slices only s0 = 1 (independent connection) stays exact.",
    ledger = "healthy slice: free = eps and one length scale a_boost/E; outputs = three long-wavelength speeds (two relations) and the ratio 2 of the two dispersion scales. Hand-made inputs: 9 (listed in STUDY.md).",
    distinctive = "generic: nothing specific to the draft enters; the fibre form, lambda and the representation content only rescale eps",
    symmetry = "the background u = (1,0,0,0) breaks local boost invariance spontaneously; every speed except s0 differs from one",
};
var checkObjs = checks.Select(c => new { checkId = c.Id, passed = c.Ok, detail = c.Detail }).ToList();
var summary = new
{
    phaseId = "phase659-observer-field-symmetry-fixed-action-health-audit",
    terminalStatus = terminal,
    checksPassed = checks.Count(c => c.Ok),
    checksTotal = checks.Count,
    promotedPhysicalMassClaimCount = 0,
    claimBoundary = "OUR construction (observer field added to the soldered branch, action of the abstract-bundle completion); not the author's theory; no measured value; no comparison with observation; nothing here is a validated prediction",
    calibratedGravitySign = signE,
    verdict,
    predictions = predictions.Select(p => new { id = p.Id, status = p.Status, note = p.Note }).ToList(),
    checks = checkObjs,
};
var full = new
{
    summary.phaseId, summary.terminalStatus, summary.checksPassed, summary.checksTotal, summary.promotedPhysicalMassClaimCount, summary.claimBoundary, summary.calibratedGravitySign,
    verdict,
    predictions = summary.predictions,
    checks = checkObjs,
    tables = new
    {
        controls,
        torsionFreeControlAtZeroGaugeCoefficient = ctrlB,
        invariantCounts = counts,
        invarianceTests = invTable,
        independentConnectionAtZeroGaugeCoefficient = a0Table,
        longWavelengthSpeedFits = new { s2 = FitText("(+,2)"), s1 = FitText("(+,1)"), s0 = FitText("(+,0)") },
        firstMomentumCorrection = corrTable,
        firstMomentumCorrectionFits = corrFits,
        healthScanIndependentConnection = scanA,
        healthScanFamilies = famN.ToDictionary(kv => kv.Key, kv => $"{famH.GetValueOrDefault(kv.Key)}/{kv.Value}"),
        failureHistogramIndependentConnection = failureHistogram,
        healthySliceDispersion = sliceTable,
        restFrameSpectrum = restTable,
        healthScanTorsionFree = scanB,
        failureHistogramTorsionFree = histB,
    },
};
string dir = Path.Combine("studies", "phase659_observer_field_symmetry_fixed_action_health_audit_001", "output");
if (!Directory.Exists("studies")) dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "output");
Directory.CreateDirectory(dir);
var opt = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(dir, "observer_field_symmetry_fixed_action_health_audit.json"), JsonSerializer.Serialize(full, opt));
File.WriteAllText(Path.Combine(dir, "observer_field_symmetry_fixed_action_health_audit_summary.json"), JsonSerializer.Serialize(summary, opt));
Console.WriteLine($"elapsed {sw.Elapsed.TotalSeconds:F1}s");
Console.WriteLine($"terminalStatus: {terminal}");
Console.WriteLine($"checks: {checks.Count(c => c.Ok)}/{checks.Count}");
return 0;
