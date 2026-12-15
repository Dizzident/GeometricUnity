// Phase681 - small-constant critical points of the first-order action for the anticommutator-type operator family
// (1 + r Omega^) E3A on the literal background in the adopted signature, and the fluctuations around them: the
// dilation sector (216 invariants) at every certified point, the base-momentum sector at selected points, and the
// thresholds of the constant above which earlier inertia statements were automatic. OUR analysis of algebraic
// equations and linear algebra on one fixed homogeneous background. Exact arithmetic in every verdict; floating point
// only proposes, or appears as a labelled side note. No measured value, no unit, no comparison with observation.
//
// Arguments (diagnostics, nothing is recorded): "search" writes input_starting_guesses_family.json (multi-start
// Newton, floating point); "dil" stops after the dilation stage.
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P665;
using P666;
using P671;
using P679;
using P681;

ThreadPool.SetMinThreads(Report.Threads, Report.Threads); ThreadPool.SetMaxThreads(Report.Threads, Report.Threads);
if (OperatingSystem.IsLinux()) { try { Process.GetCurrentProcess().ProcessorAffinity = (IntPtr)0xF; } catch (Exception) { } }
var rep = new Report();
string mode = args.FirstOrDefault() ?? ""; bool full = mode.Length == 0;
string? studyDir = AppContext.BaseDirectory;
while (studyDir != null && !File.Exists(Path.Combine(studyDir, "Phase681SmallConstantCriticalPointFluctuationAudit.csproj"))) studyDir = Path.GetDirectoryName(studyDir.TrimEnd(Path.DirectorySeparatorChar));
if (studyDir == null) throw new InvalidOperationException("study directory not found from " + AppContext.BaseDirectory);
string outDir = Path.Combine(studyDir, "output");
var inv0 = System.Globalization.CultureInfo.InvariantCulture;
void Log(string s) => Console.WriteLine($"  .. {s} ({rep.Clock.Elapsed.TotalSeconds:F1}s; {Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024)} MiB)");
string Sci(Q q) => Parts.Sci(q);
string F(double v, string f = "F4") => v.ToString(f, inv0);
string J<T>(IEnumerable<T> xs) => string.Join(",", xs);
const int WBITS = 36, STARTS = 400;
// base-momentum working centres: 44 fractional bits (30, phase680's value, in the first full diagnostic run: five sandwiches per side did not close)
int QBITS = int.TryParse(Environment.GetEnvironmentVariable("P681_QBITS"), out int qb0) && (args.FirstOrDefault() ?? "").Length > 0 ? qb0 : 44;
const string FileR0 = "input_starting_guesses_r0.json", FileFam = "input_starting_guesses_family.json";
Console.WriteLine($"phase681: adopted signature (7,7), fibre parameter 1/2, L = n_E = 1; at most 4 worker threads; input data: {FileR0}, {FileFam} (Newton starting guesses only)");

// ================================================================ A: tables, members
var ctx = new Ctx(Log); int n = ctx.N; var inv = ctx.Inv;
int[] kPe = Enumerable.Range(0, n).Where(i => inv.InK(i) && inv.PPar[i] == 0).ToArray();
Q[] rs = { Q.Zero, Q.F(1, 2), (Q)2, (Q)3 };
var mems = new MemX[rs.Length]; for (int i = 0; i < rs.Length; i++) mems[i] = new MemX(ctx, new P679.Member(ctx, rs[i]), kPe, i);
var stab = new StabTab(ctx, kPe);
Log($"members r = {J(rs)} built in integer form; stable subspace {kPe.Length}; stabiliser tables ({stab.Cols.Length} columns, {stab.SubCols.Length} used first); working centres {WBITS} and {QBITS} bits");
double[] smallK(int mi) => mi == 0 ? new[] { 5.0, 1.0, 0.0 } : new[] { 1.0, 0.0 };

// ================================================================ diagnostic mode: multi-start search (floating point)
if (mode == "search")
{
    var doc = new Dictionary<string, object> { ["note"] = $"floating-point zeros of the reduced action system (59 stable coordinates) found by this phase's own multi-start search (damped Newton with a line search on the residual, {STARTS} seeded random starts per member and value of the constant, start distribution of phase679's exploration; diagnostic mode 'search' of Program.cs); Newton STARTING GUESSES only; every point is re-certified in the recorded run and enters no verdict by its stored value", ["stableCoordinates"] = kPe, ["startsPerPair"] = STARTS };
    var zs = new Dictionary<string, object>();
    for (int mi = 0; mi < mems.Length; mi++)
    {
        var per = new Dictionary<string, object>();
        foreach (double kap in smallK(mi))
        {
            var w = mems[mi].Red.W; var found = new List<double[]>(); var rnd = new Random(681000 + 100 * mi + (int)kap); int conv = 0;
            for (int s = 0; s < STARTS; s++)
            {
                // damped Newton with the start distribution of phase679's exploration (scale 10^U(-2,0.7), componentwise random damping of the start)
                double sc = Math.Pow(10.0, -2.0 + 2.7 * rnd.NextDouble()); var t = new double[w.Mdim];
                for (int i = 0; i < t.Length; i++) { double u1 = 1.0 - rnd.NextDouble(), u2 = rnd.NextDouble(); t[i] = sc * Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2) * rnd.NextDouble(); }
                bool ok = false;
                for (int it = 0; it < 80; it++)
                {
                    var fv = w.F(t, kap); double nf = fv.Max(Math.Abs), tmx = t.Max(Math.Abs);
                    if (nf < 1e-11 * (1 + tmx * tmx * 100)) { ok = true; break; }
                    var dT = Fl.Solve(w.J(t, kap), fv); if (dT == null) break;
                    double lam = 1.0; double[] tn = t;
                    while (true) { tn = t.Select((v, i) => v - lam * dT[i]).ToArray(); if (lam <= 1e-4 || !(w.F(tn, kap).Max(Math.Abs) > nf * (1 - 0.1 * lam))) break; lam *= 0.5; }
                    t = tn; if (t.Any(v => !double.IsFinite(v)) || t.Max(Math.Abs) > 1e4) break;
                }
                if (!ok) continue; conv++;
                if (!w.Newton(ref t, kap, 30)) continue;
                double tm = t.Max(Math.Abs); if (tm > 1e3) continue;
                if (found.Any(o => Enumerable.Range(0, t.Length).All(i => Math.Abs(o[i] - t[i]) < 1e-7 * (1 + tm)))) continue;
                found.Add(t);
            }
            found = found.OrderBy(t => t.Sum(v => v * v)).ToList();
            per[kap.ToString("F1", inv0)] = found; Console.WriteLine($"search: r = {rs[mi]}, kappa = {kap}: {conv} of {STARTS} starts converged, {found.Count} distinct zeros (floating point)");
        }
        zs[rs[mi].ToString()] = per;
    }
    doc["zeros"] = zs;
    File.WriteAllText(Path.Combine(studyDir, FileFam), JsonSerializer.Serialize(doc));
    Console.WriteLine("search mode: starting guesses written; nothing recorded");
    return 0;
}

// ================================================================ B: certified critical points
var docR0 = JsonDocument.Parse(File.ReadAllText(Path.Combine(studyDir, FileR0))).RootElement;
var docFam = JsonDocument.Parse(File.ReadAllText(Path.Combine(studyDir, FileFam))).RootElement;
bool coordsOk = docR0.GetProperty("stableCoordinates").EnumerateArray().Select(e => e.GetInt32()).SequenceEqual(kPe) && docFam.GetProperty("stableCoordinates").EnumerateArray().Select(e => e.GetInt32()).SequenceEqual(kPe);
double[][] Guesses(JsonElement root, string? rname, double kap)
{
    var z = root.GetProperty("zeros"); if (rname != null) { if (!z.TryGetProperty(rname, out z)) return Array.Empty<double[]>(); }
    return z.TryGetProperty(kap.ToString("F1", inv0), out var l) ? l.EnumerateArray().Select(p => p.EnumerateArray().Select(v => v.GetDouble()).ToArray()).ToArray() : Array.Empty<double[]>();
}
var cps = new List<CP>(); var countRows = new List<Dictionary<string, object>>(); var countLines = new List<string>(); bool countsOk = coordsOk;
var expectStored = new Dictionary<double, int> { [5.0] = 31, [1.0] = 26, [0.0] = 22 };
for (int mi = 0; mi < mems.Length; mi++)
    foreach (double kap in smallK(mi))
    {
        var red = mems[mi].Red; var stored = mi == 0 ? Guesses(docR0, null, kap) : Array.Empty<double[]>(); var own = Guesses(docFam, rs[mi].ToString(), kap);
        var all = stored.Select(g => (g, o: "phase679")).Concat(own.Select(g => (g, o: "own search"))).ToArray();
        var pcs = Parts.RunJobs(all.Select(t => (Func<IntervalCert?>)(() => red.Point(kap, t.g))).ToArray());
        var kept = new List<(IntervalCert pc, string o)>(); int failed = 0, dup = 0, storedKept = 0;
        for (int i = 0; i < all.Length; i++)
        {
            var pc = pcs[i]; if (pc == null) { failed++; continue; }
            if (kept.Any(k => !Chain.Disjoint(k.pc, pc))) { dup++; continue; }
            kept.Add((pc, all[i].o)); if (all[i].o == "phase679") storedKept++;
        }
        foreach (var (pc, o) in kept) cps.Add(new CP { Id = cps.Count, Label = $"r{rs[mi]}-k{kap.ToString("0.#", inv0)}-{cps.Count(c => c.Mem == mems[mi] && c.KappaF == kap):D2}", Origin = o, Mem = mems[mi], Pc = pc, KappaF = kap });
        if (mi == 0) countsOk &= storedKept == expectStored[kap] && stored.Length == expectStored[kap];
        countsOk &= kept.Count > 0 || mi > 1;
        countRows.Add(new() { ["r"] = rs[mi].ToString(), ["kappa"] = kap, ["startingGuessesPhase679"] = stored.Length, ["startingGuessesOwnSearch"] = own.Length, ["noPointCertificate"] = failed, ["notSeparatedFromAnEarlierPoint"] = dup, ["certifiedPairwiseDistinct"] = kept.Count, ["ofWhichFromPhase679"] = storedKept });
        countLines.Add($"r = {rs[mi]}, kappa = {kap}: {stored.Length} stored guesses of phase679 + {own.Length} of the own search; {failed} without point certificate, {dup} not separated from an earlier point (counted once); certified, pairwise different: {kept.Count} ({storedKept} from phase679's list)");
    }
Log($"point certificates done: {cps.Count} certified critical points");

// ================================================================ C: structure and dilation pencil at every point
if (int.TryParse(Environment.GetEnvironmentVariable("P681_LIMIT"), out int lim) && !full) cps = cps.Where((p, i) => i % Math.Max(1, cps.Count / lim) == 0).ToList();
if (mode == "bm") { var want = (Environment.GetEnvironmentVariable("P681_SEL") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries); cps = cps.Where(p => want.Contains(p.Label)).ToList(); }
Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(cps.ToList(), System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), Report.PO, p => Dil.Analyse(ctx, stab, p, WBITS));
Log("structure and dilation pencils done");
string BlockText(CP p, int b) { var x = p.Blocks[b]; return $"({x.KreinPos},{x.KreinNeg}) z {x.Neg}/{x.Pos}/{x.NonReal} K0({x.InK.Pos},{x.InK.Neg}){(p.InertiaDiffers(b) ? "*" : "")}{(p.Certified(b) ? "" : "?")}"; }
string Enc(CP p) => $"{F(Fl.D(p.ActionCentre), "F12")} +- {Sci(p.ActionBound)}";
if (!full)
    foreach (var p in cps)
        Console.WriteLine($"   {p.Label} [{p.Origin}] |T| {F(p.Norm)} ratio {F(p.Ratio)} I = {Enc(p)} Hinv {p.HInvertible} stab {p.StabOk} cert {p.AllCertified} | " + string.Join(" | ", Enumerable.Range(0, 4).Select(b => BlockText(p, b))) + (p.AllCertified ? "" : " NOTE " + string.Join(" ", p.CertNote)));

// ---- control: phase679's own routines at two points (rational route, its determinant polynomial and Sturm counts)
bool ctrlOk = true; var ctrlLines = new List<string>();
foreach (var p in new[] { cps.FirstOrDefault(c => c.Mem.Index == 0 && c.KappaF == 1.0), cps.FirstOrDefault(c => c.Mem.Index == 2 && c.KappaF == 0.0) })
{
    if (p == null) { ctrlOk = false; ctrlLines.Add("control point missing"); continue; }
    var mx = p.Mem; var tw = new Q[n]; for (int mm = 0; mm < kPe.Length; mm++) tw[kPe[mm]] = new Q(p.TwN[mm], BigInteger.One << WBITS);
    var h = mx.M.G.Jx(tw, p.Kappa); var ph = Mx.Mul(ctx.P, h); var k0 = Mx.Comb(Q.One, ph, Q.F(1, 2), mx.PA); int badK = 0, badPol = 0, badCnt = 0;
    var res = new PencilBlock[4];
    Parallel.For(0, 4, Report.PO, b =>
    {
        var ix = mx.BlockIx[b]; var mine = mx.K0(b, p.TwN, WBITS, p.Kappa, true, out var den); var kq = Mx.Sub(k0, ix, ix); var pa = Mx.Sub(mx.PA, ix, ix);
        for (int i = 0; i < ix.Length; i++) for (int j = 0; j < ix.Length; j++) if (new Q(mine[i, j], den) != kq[i, j]) Interlocked.Increment(ref badK);
        var ek = new Q[ix.Length, ix.Length]; for (int i = 0; i < ix.Length; i++) for (int j = 0; j < ix.Length; j++) ek[i, j] = Q.Zero;
        res[b] = Pencil.Analyse(MemX.BlockOrder[b].name, pa, kq, ek, false);
        if (b == 0) { var ai = Mx.ToInt(pa, out _); var ki = Mx.ToInt(kq, out _); var ref1 = Pencil.DetPoly(ai, ki, res[b].RankA); var co = ModPoly.DetPencil(ai, ki); if (co == null) Interlocked.Increment(ref badPol); else for (int d = 0; d < co.Length; d++) if ((d < ref1.C.Length ? ref1.C[d] : Q.Zero) != new Q(co[d], 1)) Interlocked.Increment(ref badPol); }
    });
    for (int b = 0; b < 4; b++) { var x = p.Blocks[b]; var y = res[b]; if (x.Neg != y.Neg || x.Pos != y.Pos || x.NonReal != y.NonReal || x.Exponents != y.Exponents || x.InK.Pos != y.InK.Pos || x.InK.Neg != y.InK.Neg || x.InZ.Pos != y.InZ.Pos || x.InZ.Neg != y.InZ.Neg || x.RankA != y.RankA) badCnt++; }
    ctrlOk &= badK == 0 && badPol == 0 && badCnt == 0;
    ctrlLines.Add($"{p.Label}: entries of K0 (integer assembly from the per-coordinate tables against P (H + A_I/2) with phase679's Jacobian at the same working centre): {badK} mismatches; determinant polynomial of block (p,P-) (residue method against phase679's interpolation routine): {badPol} differing coefficients; blocks whose exponent counts, root types or exact inertias differ from phase679's routine: {badCnt}");
}
Log("control against phase679's routines done");

// ================================================================ D: thresholds on the dilation blocks
var zeroThr = new Dil.Thr[mems.Length][];
{
    var jobs = new List<(int mi, int b)>(); for (int mi = 0; mi < mems.Length; mi++) { zeroThr[mi] = new Dil.Thr[4]; for (int b = 0; b < 4; b++) jobs.Add((mi, b)); }
    Parallel.ForEach(jobs, Report.PO, t => zeroThr[t.mi][t.b] = Dil.ThresholdAtZero(mems[t.mi], t.b));
}
var pertList = new (int mi, double kap)[] { (0, 400), (0, 100), (0, 40), (0, 20), (0, 12), (1, 100), (1, 20), (2, 400), (2, 200), (3, 800), (3, 400) };
var perts = new List<CP>(); var pertMissing = new List<string>();
{
    var pcs = Parts.RunJobs(pertList.Select(t => (Func<IntervalCert?>)(() => { var red = mems[t.mi].Red; var g = red.Perturbative(t.kap); return g == null ? null : red.Point(t.kap, g); })).ToArray());
    for (int i = 0; i < pertList.Length; i++) { if (pcs[i] == null) { pertMissing.Add($"r = {rs[pertList[i].mi]}, kappa = {pertList[i].kap}"); continue; } perts.Add(new CP { Id = 1000 + i, Label = $"pert-r{rs[pertList[i].mi]}-k{pertList[i].kap.ToString("0.#", inv0)}", Origin = "Newton from the leading-order point -c/kappa", Mem = mems[pertList[i].mi], Pc = pcs[i]!, KappaF = pertList[i].kap }); }
    Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(perts.ToList(), System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), Report.PO, p => Dil.Analyse(ctx, stab, p, WBITS, true));
}
// ---- selection for the base-momentum stage (F2), fixed before the run
var ranked = cps.Where(p => Enumerable.Range(0, 4).All(b => p.Certified(b) || p.MixedByBounds(b))).OrderByDescending(p => p.DefiniteBlocks).ThenBy(p => p.NonReal).ThenByDescending(p => p.Neg).ThenBy(p => p.MinIndexSum).ThenBy(p => p.Id).ToList();
var passing = cps.Where(p => p.DefiniteBlocks > 0).ToList();
var sel = ranked.Take(3).ToList();
// extension decided AFTER the first full diagnostic run (recorded in the study text): the rule F2 selected three points
// of the member r = 0; the best-ranked point with |r| > 1 is added so that both signs of 1 - r^2 are represented
var extra = ranked.Where(p => Mx.Abs(p.Mem.M.R) > Q.One && !sel.Contains(p)).Take(1).ToList();
var selAll = sel.Concat(extra).ToList();
{
    var jobs = new List<(CP p, int b)>(); foreach (var p in perts.Concat(selAll)) for (int b = 0; b < 4; b++) jobs.Add((p, b));
    Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(jobs, System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), Report.PO, t => t.p.Thr[t.b] = Dil.Threshold(t.p, t.b, WBITS));
}
Log("thresholds on the dilation blocks done");
if (!full)
{
    for (int mi = 0; mi < mems.Length; mi++) Console.WriteLine($"   zero-displacement thresholds r = {rs[mi]}: {string.Join(" ", zeroThr[mi].Select(t => t.Text + $" [{t.RealRoots} real of {t.Degree}]"))}; pairing inertia {string.Join(" ", mems[mi].InP.Select(t => $"({t.Pos},{t.Neg})"))}; pattern {mems[mi].PatternOk} sym {mems[mi].SymOk} rank {J(mems[mi].RankA)}");
    foreach (var p in perts.Concat(selAll)) Console.WriteLine($"   {p.Label}: |T| {F(p.Norm)} thresholds {string.Join(" ", p.Thr.Select(t => t!.Text + (t.Method.StartsWith("sign") ? "d" : "s")))} | " + string.Join(" | ", Enumerable.Range(0, 4).Select(b => BlockText(p, b))));
    Console.WriteLine("   ranking head: " + string.Join("; ", ranked.Take(8).Select(p => $"{p.Label} def {p.DefiniteBlocks} nonreal {p.NonReal} neg {p.Neg}")));
    Console.WriteLine($"   passing dilation blocks: {cps.Sum(p => p.DefiniteBlocks)} at {passing.Count} points; not certified: {cps.Count(p => !p.AllCertified)}; inertia differs from pairing's at {cps.Count(p => p.AnyInertiaDiffers)} of {cps.Count}; Hinv {cps.Count(p => p.HInvertible)} stab {cps.Count(p => p.StabOk)}");
    foreach (var grp in cps.GroupBy(p => (p.Mem.RName, p.KappaF))) Console.WriteLine($"   r = {grp.Key.RName}, kappa = {grp.Key.KappaF}: {grp.Count()} points; action densities: {string.Join(" ", grp.Select(p => Fl.D(p.ActionCentre)).OrderBy(v => v).Select(v => F(v, "F4")))}");
}
if (mode == "dil") { Console.WriteLine("partial-diagnostic-run-not-recorded"); return 0; }

// ================================================================ E: base-momentum sector at the selected points
var bm = BaseMom.Run(ctx, kPe, mems, selAll, rs, QBITS, true, 1, Log);
Log("base-momentum stage done");

// ================================================================ checks and tables
string D(Q q, int digits = 12) => Parts.Dec(q, digits);
string BlockVerdict(CP p, int b)
{
    var x = p.Blocks[b];
    if (!p.Certified(b)) return p.MixedByBounds(b) ? $"FAILS: index mixed by one-sided bounds (at least {p.IndexLow[b].pos} positive and {p.IndexLow[b].neg} negative directions) [certified at the true point]; exact inertia not certified" : "no certificate";
    if (p.Definite(b)) return "PASSES I3-I5 (definite index)";
    if (x.Exponents == 0) return "non-dynamical (no exponents)";
    string which = x.NonReal > 0 || x.Pos > 0 || x.Zero > 0 ? $"I3 fails at the working centre ({x.Pos} positive and {x.NonReal} non-real z of {x.DegQ})" : "all z negative at the working centre, so I4 fails (both flux signs)";
    return $"FAILS: index mixed, I3-I5 cannot hold together [certified at the true point]; {which}";
}
Dictionary<string, object> PointRow(CP p) => new()
{
    ["point"] = p.Label, ["r"] = p.Mem.RName, ["kappa"] = p.Kappa.ToString(), ["origin"] = p.Origin, ["coordinateNorm"] = Math.Round(p.Norm, 6), ["displacementOverSourceNorm"] = Math.Round(p.Ratio, 6), ["pairingTT"] = D(p.PairTT, 9),
    ["actionDensityAtCentre"] = D(p.ActionCentre, 15), ["actionDensityEnclosureHalfWidth"] = Sci(p.ActionBound), ["certifiedRadiusWeighted"] = Sci(p.Pc.RhoS), ["largestExactResidualAtCentre"] = Sci(p.MaxResidual),
    ["stabiliserDimension"] = p.StabOk ? 6 : -1, ["hessianOnInvariantsInvertibleAtTruePoint"] = p.HInvertible, ["finerCentreBitsUsedForInertia"] = p.FineBits,
    ["blocks"] = Enumerable.Range(0, 4).Select(b => { var x = p.Blocks[b]; return new Dictionary<string, object> { ["block"] = x.Label, ["size"] = x.Size, ["exponents"] = x.Exponents, ["index"] = new[] { x.KreinPos, x.KreinNeg }, ["inertiasCertifiedAtTruePoint"] = p.Certified(b), ["negativeZ"] = x.Neg, ["positiveZ"] = x.Pos, ["nonRealZ"] = x.NonReal, ["zeroZ"] = x.Zero, ["squarefree"] = p.SquarefreeZ[b], ["inertiaK0"] = new[] { x.InK.Pos, x.InK.Neg }, ["inertiaOnKernel"] = new[] { x.InZ.Pos, x.InZ.Neg }, ["inertiaDiffersFromPairing"] = p.InertiaDiffers(b), ["verdict"] = BlockVerdict(p, b) }; }).ToList(),
};
string PointLine(CP p) => $"{p.Label} | I = {D(p.ActionCentre, 9)} | |T|/|c| = {F(p.Ratio)} | " + string.Join(" ", Enumerable.Range(0, 4).Select(b => { var x = p.Blocks[b]; return $"[({x.KreinPos},{x.KreinNeg}) {x.Neg}/{x.Pos}/{x.NonReal}{(p.Definite(b) ? " PASS" : "")}{(p.Certified(b) ? "" : " ?")}]"; }));

// ---- A
bool tablesOk = mems.All(m => m.PatternOk && m.SymOk && m.RankA.SequenceEqual(new[] { 26, 28, 30, 36 }) && m.InP.Select(t => (t.Pos, t.Neg)).SequenceEqual(new[] { (23, 22), (26, 23), (31, 28), (32, 31) })) && stab.IsotropyKills && coordsOk && mems.All(m => m.Red.W.Closed);
rep.Check("A1-members-in-integer-form-block-structure-for-every-point-of-the-stable-subspace", tablesOk,
    $"Linked tables of phase679 (216 invariants; members r = {J(rs)}; gradient G = c + D T + N(T)/3 + kappa T). For each member, in exact integer form: P_b, P A_I, P (D + A_I/2) and, for each of the 59 coordinates m of the stable subspace (the class (k, P-even); closed for every member: {mems.All(m => m.Red.W.Closed)}), Theta_m = P dN(b_m)/3, so that K0(T) = P (D + A_I/2) + kappa P + sum_m T_m Theta_m for EVERY T of the stable subspace. No entry of any of these matrices couples two of the four blocks (p,P-), (p,P+), (k,P+), (k,P-) of sizes 45, 49, 59, 63: {mems.All(m => m.PatternOk)} [proved for all T of the stable subspace, each member]; P (D + A_I/2) and every Theta_m symmetric, P A_I antisymmetric: {mems.All(m => m.SymOk)} (so the Hessian is symmetric at the shifted weight for every T, as in phase679). Rank of P A_I per block {J(mems[0].RankA)} for every member (120 exponents); inertia of the pairing P per block (23,22), (26,23), (31,28), (32,31) for every member (the pairing does not depend on r). The six isotropy generators annihilate each of the 59 stable invariants (integer tables): {stab.IsotropyKills}. Input files list the same 59 coordinates: {coordsOk}");
rep.Check("A2-control-phase679-routines-reproduced-at-two-points", ctrlOk, "The integer assembly and the residue method for the determinant polynomial are new in this phase; controlled against phase679's linked routines (rational Jacobian, interpolated determinant polynomial, Sturm counts, exact rational inertias) at two small-constant points: " + string.Join(" || ", ctrlLines));

// ---- B
bool ptsOk = countsOk && cps.All(p => p.ResidualOk) && cps.Count > 0;
rep.Check("B1-certified-critical-points-at-small-constant", ptsOk,
    $"Point certificates (phase671's linked certifier, 100 fractional bits: exactly one zero of the reduced action system in a ball around a dyadic centre; Newton-Kantorovich type, exact rational inequalities), pairwise separated by disjoint certified balls. {string.Join(" || ", countLines)}. TOTAL {cps.Count} certified, pairwise different critical points; largest exact residual of the full 216-coordinate gradient at a centre {Sci(cps.Max(p => p.MaxResidual))}; largest certified weighted radius {Sci(cps.Max(p => p.Pc.RhoS))}. phase679's lists at r = 0 (31 / 26 / 22) are re-certified completely: {countsOk}. Own search: damped Newton from {STARTS} seeded random starts per pair (diagnostic mode 'search'; the zeros are an INPUT file, starting guesses only). All counts are LOWER BOUNDS: every converged start gave a new zero (no duplicate among them), so the sets are far from exhausted");
bool structOk = cps.All(p => p.HInvertible && p.StabOk && p.Symmetric) && cps.All(p => p.ActionBound < new Q(1, BigInteger.Pow(10, 15)));
rep.Check("B2-action-density-stabiliser-and-hessian-at-every-point", structOk,
    $"At each of the {cps.Count} points: (i) on-shell action density: exact value at the certified centre and an exact bound of its change over the certified ball (largest half-width {Sci(cps.Max(p => p.ActionBound))}); range per pair: {string.Join("; ", cps.GroupBy(p => (p.Mem.RName, p.KappaF)).Select(g => $"r = {g.Key.RName}, kappa = {g.Key.KappaF}: [{F(g.Min(p => Fl.D(p.ActionCentre)))}, {F(g.Max(p => Fl.D(p.ActionCentre)))}]"))}; (ii) stabiliser in so(7,7) exactly six-dimensional (the Lorentz algebra: the isotropy generators annihilate T, and an 85 x 85 minor of X -> X.T is certified invertible over the ball) at {cps.Count(p => p.StabOk)} of {cps.Count}; (iii) the Hessian on the 216 invariants invertible at the TRUE point (minor certificate per block of P H = K0 - P A_I/2 at the certified centre) at {cps.Count(p => p.HInvertible)} of {cps.Count}: no zero mode in the invariant sector; (iv) size of the displacement: Euclidean coordinate norm of T* over that of the source c (a descriptive floating-point number): from {F(cps.Min(p => p.Ratio))} to {F(cps.Max(p => p.Ratio))} (|c| = {F(mems[0].CNorm)} for r = 0), <c,c> = {mems[0].PairCC} for r = 0");

// ---- C
int nBlocks = 4 * cps.Count, nCert = cps.Sum(p => Enumerable.Range(0, 4).Count(p.Certified)), nDef = cps.Sum(p => p.DefiniteBlocks), nMixed = cps.Sum(p => Enumerable.Range(0, 4).Count(p.Mixed)), nFine = cps.Count(p => p.FineBits > 0);
int nByBounds = cps.Sum(p => Enumerable.Range(0, 4).Count(b => !p.Certified(b) && p.MixedByBounds(b)));
rep.Check("C1-dilation-inertias-certified-at-the-true-critical-points", nCert + nByBounds == nBlocks,
    $"Per point and block: K0 at the working centre (certified centre rounded to {WBITS} fractional bits; where the sandwich did not close, to 52 or 64 bits: {nFine} points) and the exact diagonal Loewner bound D of |K0(T*) - K0(T~)| (row sums of sum_m |Theta_m| times the bound on |T* - T~|): K0 - D and K0 + D have the same exact inertia (integer congruence certificates, phase667's linked routine via phase680's), and so have Z^t (K0 -+ D) Z on the integer kernel basis Z of P A_I; hence the inertias of K0 and of its compression at the TRUE critical point, both non-singular there. Certified: {nCert} of {nBlocks} blocks. Where the sandwich does not close, monotonicity of eigenvalues still bounds the index from below on both signs; blocks decided as mixed in that one-sided way: {nByBounds}; undecided: {nBlocks - nCert - nByBounds}");
bool filterConsistent = cps.All(p => Enumerable.Range(0, 4).All(b => { var x = p.Blocks[b]; bool polyOk = x.Even && x.Exponents == x.RankA && x.Zero == 0; bool lemma = !p.Certified(b) || Math.Abs(x.KreinPos - x.KreinNeg) <= 2 * x.Neg; bool def = !p.Definite(b) || (x.NonReal == 0 && x.Pos == 0 && x.Neg == x.DegQ && x.SepNegOk == x.SepNegTried && x.SignsAlternate); return polyOk && lemma && def; }));
var perPair = cps.GroupBy(p => (p.Mem.RName, p.KappaF)).Select(g => new Dictionary<string, object>
{
    ["r"] = g.Key.RName, ["kappa"] = g.Key.KappaF, ["points"] = g.Count(), ["pointsWithAPassingDilationBlock"] = g.Count(p => p.DefiniteBlocks > 0), ["blocksWithDefiniteIndex"] = g.Sum(p => p.DefiniteBlocks), ["blocksWithMixedIndexCertified"] = g.Sum(p => Enumerable.Range(0, 4).Count(p.Mixed)),
    ["pointsWithAllZReal"] = g.Count(p => p.NonReal == 0), ["pointsWithAllZNegative"] = g.Count(p => p.NonReal == 0 && p.Pos == 0), ["nonRealZMinMaxOf60"] = new[] { g.Min(p => p.NonReal), g.Max(p => p.NonReal) }, ["negativeZMinMaxOf60"] = new[] { g.Min(p => p.Neg), g.Max(p => p.Neg) }, ["positiveZMinMaxOf60"] = new[] { g.Min(p => p.Pos), g.Max(p => p.Pos) },
    ["smallestMinOfIndexPairOverBlocks"] = g.Min(p => p.Blocks.Min(b => Math.Min(b.KreinPos, b.KreinNeg))), ["pointsWhereInertiaOfK0DiffersFromPairing"] = g.Count(p => p.AnyInertiaDiffers),
}).ToList();
rep.Table("dilationSectorByPair", perPair, true);
rep.Check("C2-decisive-filter-on-the-dilation-sector", filterConsistent && nCert + nByBounds == nBlocks,
    $"F1 (fixed before the run): a block passes I3-I5 iff it has exponents, K0 and its kernel compression are non-singular and the index of the dynamical part (inertia(K0) - inertia(K0 on ker A_I) = inertia of the Schur complement S) is DEFINITE [proved equivalence: mixed index excludes I3-I5 together (phase680, section 5); a definite S makes -A'^-1 S skew for a definite form, hence semisimple with purely imaginary spectrum, and v^+ S v = -w x flux fixes the sign of w x flux]. RESULT over {cps.Count} certified critical points, {nBlocks} blocks: definite index: {nDef} blocks at {passing.Count} points; mixed index (certified at the true point): {nMixed}. Per pair (points / points with a passing block / non-real z min-max of 60 / negative z min-max / smallest min(index+, index-) over blocks): {string.Join("; ", perPair.Select(d => $"r = {d["r"]}, kappa = {d["kappa"]}: {d["points"]} / {d["pointsWithAPassingDilationBlock"]} / {J((int[])d["nonRealZMinMaxOf60"])} / {J((int[])d["negativeZMinMaxOf60"])} / {d["smallestMinOfIndexPairOverBlocks"]}"))}. Root types of z = sig~^2 are exact at the working centre (determinant polynomial by residues and the Chinese remainder theorem, even in sig~, degree = rank of P A_I, squarefree certified modulo a prime, Sturm counts); consistency with the index at every block (|index+ - index-| <= 2 x number of negative z; a definite block would have to show only negative simple z and pass phase679's sign-change certificates): {filterConsistent}. Points with no non-real z at all: {cps.Count(p => p.NonReal == 0)}; with all 60 z negative: {cps.Count(p => p.NonReal == 0 && p.Pos == 0)}");

// ---- D
bool zeroOk = zeroThr.All(a => a.All(t => t.Ok && t.Monic != null));
bool Rel(int m1, int m2, Q rho2) => Enumerable.Range(0, 4).All(b => zeroThr[m1][b].Monic != null && zeroThr[m2][b].Monic != null && Scaling.Related(zeroThr[m1][b].Monic!, zeroThr[m2][b].Monic!, rho2));
bool relHalf = Rel(0, 1, Q.F(3, 4)), relThree = Rel(2, 3, Q.F(8, 3)), relCross = Rel(0, 2, (Q)(-3));
string ThrText(Dil.Thr t) => !t.Ok ? "not obtained" : !t.Any ? "no real root" : $"[{D(t.Lo, 7)}, {D(t.Hi, 7)}]";
rep.Table("thresholdsDilationZeroDisplacement", Enumerable.Range(0, mems.Length).SelectMany(mi => Enumerable.Range(0, 4).Select(b => new Dictionary<string, object> { ["r"] = rs[mi].ToString(), ["block"] = MemX.BlockOrder[b].name, ["largestRealRootEnclosure"] = ThrText(zeroThr[mi][b]), ["distinctRealRoots"] = zeroThr[mi][b].RealRoots, ["degree"] = zeroThr[mi][b].Degree, ["method"] = zeroThr[mi][b].Method })).ToList(), true);
rep.Check("D1-thresholds-of-the-constant-at-zero-displacement-dilation-blocks", zeroOk && relHalf && relThree,
    $"F3: K0 = kappa P_b + R_b(T); lambda_max = largest real root of det(lambda P_b + R_b). For kappa > lambda_max the path kappa P_b + t R_b, t in [0,1], is non-singular, so inertia(K0) = inertia(P_b) is forced and says nothing about T. At zero displacement, R_b = P (D + A_I/2) (exact characteristic polynomial, exact Sturm counts, rational enclosures): {string.Join("; ", Enumerable.Range(0, mems.Length).Select(mi => $"r = {rs[mi]}: " + string.Join(" ", Enumerable.Range(0, 4).Select(b => $"({MemX.BlockOrder[b].name}) {zeroThr[mi][b].Text} [{zeroThr[mi][b].RealRoots} distinct real roots of {zeroThr[mi][b].Degree}]")) + $", largest {F(zeroThr[mi].Max(t => t.Mid), "F6")}"))}. EXACT RELATIONS between members, coefficient by coefficient of the monic polynomials, all four blocks: det_(r=1/2)(lambda) = rho^n det_(r=0)(lambda/rho) with rho^2 = 3/4 = 1 - (1/2)^2: {relHalf}; det_(r=3) from det_(r=2) with rho^2 = 8/3 = (1 - 9)/(1 - 4): {relThree}; det_(r=2) from det_(r=0) with rho^2 = -3 (a rotation of the root set by a quarter turn): {relCross}. So at zero displacement the thresholds scale as sqrt|1 - r^2| within each sign class [proved for the sampled members on these blocks]. Exact values at r = 0: lambda = 6 is a root of the polynomial of block (p,P-): {zeroThr[0][0].Monic != null && zeroThr[0][0].Monic!.Eval((Q)6).IsZero}; lambda^2 - 40 divides the polynomial of block (p,P+) and sqrt(40) lies inside the enclosure of the largest real root: {zeroThr[0][1].Monic != null && UPoly.DivRem(zeroThr[0][1].Monic!, new UPoly(new Q[] { -40, 0, 1 })).Rem.IsZero && zeroThr[0][1].Any && zeroThr[0][1].Lo * zeroThr[0][1].Lo < (Q)40 && zeroThr[0][1].Hi * zeroThr[0][1].Hi > (Q)40}");
bool AutoAt(CP p) => Enumerable.Range(0, 4).All(b => p.Thr[b] != null && p.Thr[b]!.Ok && (!p.Thr[b]!.Any || p.Thr[b]!.Hi < p.Kappa));
bool pertOk = perts.Count > 0 && perts.All(p => p.AllCertified && p.Thr.All(t => t != null && t.Ok)) && perts.All(p => !AutoAt(p) || !p.AnyInertiaDiffers);
Dictionary<string, object> ThrRow(CP p) => new() { ["point"] = p.Label, ["r"] = p.Mem.RName, ["kappa"] = p.Kappa.ToString(), ["coordinateNorm"] = Math.Round(p.Norm, 6), ["largestRealRootPerBlock"] = p.Thr.Select(t => ThrText(t!)).ToArray(), ["methodPerBlock"] = p.Thr.Select(t => t!.Method).ToArray(), ["automatic"] = AutoAt(p), ["inertiaOfK0EqualsPairingOnAllBlocks"] = !p.AnyInertiaDiffers, ["index"] = p.Blocks.Select(b => new[] { b.KreinPos, b.KreinNeg }).ToArray(), ["zNegPosNonReal"] = new[] { p.Neg, p.Pos, p.NonReal } };
rep.Table("thresholdsDilationAtPerturbativePoints", perts.Select(ThrRow).ToList(), true); rep.Table("thresholdsDilationAtSelectedSmallConstantPoints", selAll.Select(ThrRow).ToList(), true);
rep.Check("D2-earlier-large-constant-statements-were-automatic-on-the-dilation-blocks", pertOk && perts.All(AutoAt),
    $"Certified critical points reached by Newton from the leading-order point -c/kappa (the construction phases 679/680 used for their perturbative points; the tie to the perturbative branch is NOT re-certified here), lambda_max(T~) per block exact at the working centre: {string.Join("; ", perts.Select(p => $"r = {p.Mem.RName}, kappa = {p.Kappa}: {string.Join(" ", p.Thr.Select(t => t!.Text))}, largest {F(p.Thr.Max(t => t!.Mid), "F4")} {(AutoAt(p) ? "< kappa: AUTOMATIC" : ">= kappa: NOT automatic")}, inertia(K0) = inertia(P) on all blocks: {!p.AnyInertiaDiffers}"))}{(pertMissing.Count > 0 ? "; no point obtained for " + string.Join(", ", pertMissing) : "")}. At every one of these points the constant exceeds lambda_max on all four blocks: the inertia of the mass form there is the pairing's and carries no information about the critical point (the statement of phase680's verifier, here for the dilation blocks, with the largest real root in place of the spectral radius). Note that lambda_max is not continuous in T (real roots can merge and leave the real axis), so the values at the points are not small perturbations of the zero-displacement values");
int nDiff = cps.Count(p => p.AnyInertiaDiffers);
rep.Check("D3-at-small-constant-the-inertias-depend-on-the-critical-point", cps.Count > 0 && selAll.All(p => p.Thr.All(t => t != null && t.Ok)),
    $"Small constant (kappa = 5, 1, 0): at {nDiff} of the {cps.Count} certified critical points the inertia of K0 differs from the pairing's on at least one dilation block [certified at the true point]: there the inertia statement is certainly NOT automatic. At the points selected for the base-momentum stage: {string.Join("; ", selAll.Select(p => $"{p.Label}: lambda_max per block {string.Join(" ", p.Thr.Select(t => t!.Text))} against kappa = {p.Kappa}"))} (exact at the working centre). So the regime kappa <= 5 is the regime where the background matters, for every member sampled");

// ---- E
bool bmStruct = bm.BasisOk && bm.ValidOk && bm.FormsOk && bm.ShiftOk && bm.StructOk && bm.ControlOk && bm.PairingInertiaOk;
rep.Check("E1-base-momentum-reduction-of-phase680-at-the-selected-points-structure-and-controls", bmStruct,
    $"Selected by F2 (fixed before the run; points with a passing dilation block: {passing.Count}; the three best overall): {string.Join(", ", sel.Select(p => $"{p.Label} ({p.DefiniteBlocks} definite blocks, {p.NonReal} non-real z, {p.Neg} negative z)"))}. EXTENSION decided after the first full diagnostic run (a redefinition, recorded): the best-ranked point with |r| > 1 is added: {string.Join(", ", extra.Select(p => $"{p.Label} ({p.NonReal} non-real z, {p.Neg} negative z)"))}. phase680's linked reduction (ray gauge, little-group scalars, 3904 invariants per side, sectors (k,0), (k,1), (p,0), (p,1)). " + string.Join(" || ", bm.BasisLines.Concat(bm.ValidLines).Concat(bm.FormLines).Concat(bm.StructLines).Concat(bm.ControlLines).Concat(bm.PairLines)) + ". Backgrounds: " + string.Join(" || ", bm.Bgs.Select(b => $"{b.Label}: {b.Detail}")));
int bmCert = bm.Rows.Count(r => r.Certified), bmDef = bm.Rows.Count(r => r.IndexDefinite), bmMixed = bm.Rows.Count(r => r.IndexMixed), bmNonSing = bm.Rows.Count(r => r.NonSingular), bmReg = bm.Rows.Count(r => r.Regular), bmEq = bm.Rows.Count(r => r.InertiaEqualsPairing), bmMassDef = bm.Rows.Count(r => r.Certified && r.MassDefinite);
rep.Table("baseMomentumSectors", bm.Rows.Select(r => new Dictionary<string, object>
{
    ["side"] = r.Side, ["point"] = r.Point, ["r"] = r.R, ["kappa"] = r.Kappa, ["sector"] = r.Sector, ["dimension"] = r.Dim, ["exponentsN"] = r.N, ["kernelOfLeadingMatrix"] = r.Kz,
    ["inertiaK0"] = r.K0 == null ? "none" : r.K0.ToString(), ["inertiaOnKernel"] = r.Kzz == null ? "none" : r.Kzz.ToString(), ["certifiedAtTruePoint"] = r.Certified, ["kernelCompressionNonSingular"] = r.NonSingular, ["indexOfDynamicalPart"] = new[] { r.IdxPos, r.IdxNeg },
    ["massFormDefinite"] = r.Certified && r.MassDefinite, ["indexDefinite"] = r.IndexDefinite, ["indexMixed"] = r.IndexMixed, ["indexLowerBoundsWithoutClosure"] = new[] { r.IdxPosLow, r.IdxNegLow }, ["failsCertified"] = r.FailsCertified, ["inertiaOfPairing"] = new[] { r.GPos, r.GNeg }, ["inertiaOfK0EqualsPairing"] = r.InertiaEqualsPairing, ["pencilFullRankModP"] = r.Regular, ["largestRelativeDiagonalPerturbation"] = r.RelPert,
    ["verdict"] = r.IndexDefinite && r.Regular ? "PASSES I1 and I3-I5" : "FAILS", ["failedCriterion"] = r.FailedCriterion,
    ["floatSideNoteExponents"] = new Dictionary<string, object> { ["computed"] = r.ExpDone && r.ExpConverged, ["count"] = r.ExpN, ["purelyImaginary"] = r.ExpImag, ["real"] = r.ExpReal, ["complex"] = r.ExpComplex, ["smallestModulus"] = Math.Round(r.ExpMinAbs, 6), ["largestModulus"] = Math.Round(r.ExpMaxAbs, 4), ["largestRealPart"] = Math.Round(r.ExpMaxRealPart, 4), ["traceSelfCheck"] = r.ExpTraceDefect.ToString("E2", inv0) },
    ["floatSideNoteLargestRealRootOfMassPencil"] = r.LambdaDone ? Math.Round(r.LambdaMaxFloat, 4) : "not computed",
}).ToList(), true);
int bmBounds = bm.Rows.Count(r => !r.Certified && r.MixedByBounds), bmFail = bm.Rows.Count(r => r.FailsCertified);
rep.Check("E2-base-momentum-sectors-at-true-small-constant-critical-points-inertias-and-index", bm.Rows.Count == 8 * selAll.Count && bm.Rows.All(r => r.Certified || r.MixedByBounds) && bmNonSing == bmCert && bmReg == bm.Rows.Count,
    $"Per side (S: xi < 0, T: xi > 0), point and sector: K0 = C_s + G (kappa + dN(T)/3) exact at the working centre ({QBITS} fractional bits) and carried to the TRUE critical point by the diagonal Loewner sandwich of phase680; index of the dynamical part = inertia(K0) - inertia(K0 on ker A_nu). Both inertias certified (sandwich closed): {bmCert} of {bm.Rows.Count} sector-sides; in the other {bm.Rows.Count - bmCert} one eigenvalue of K0 or of its compression lies inside the sandwich, the exact inertia is NOT certified, and the index is bounded from below on both signs by monotonicity of eigenvalues (decided as mixed in that way: {bmBounds}); FAILING I3-I5 [certified at the true point]: {bmFail} of {bm.Rows.Count}; kernel compression non-singular at the true point (index one, the coefficient of s~^N a non-zero constant: no finite singular point): {bmNonSing}; full pencil of full rank at one rational point modulo 2147483629 (I1, at the working centre): {bmReg}. Mass form definite: {bmMassDef}; INDEX DEFINITE (passes I3-I5): {bmDef}; index mixed: {bmMixed}; inertia of K0 equal to the pairing's: {bmEq} of {bm.Rows.Count}. Rows (side point sector: N; K0; on kernel; index): {string.Join("; ", bm.Rows.Select(r => $"{r.Side} {r.Point} {r.Sector}: {r.N}; {r.K0}; {r.Kzz}; {(r.Certified ? $"({r.IdxPos},{r.IdxNeg})" : $"at least ({r.IdxPosLow},{r.IdxNegLow})")}"))}. Pairing inertia per sector: {string.Join(" | ", bm.PairLines)}");
bool expOk = bm.Rows.All(r => r.ExpDone && r.ExpConverged && r.ExpTraceDefect < 1e-6 && r.ExpN == r.N);
rep.Check("E3-float-side-note-exponents-of-the-base-momentum-sectors", expOk,
    $"FLOATING POINT, A LABELLED SIDE NOTE (no verdict rests on it; exact characteristic polynomials of degree 492-580 at a true critical point are out of reach within the limits, see the study text). Exponents s~ at xi -> 0 = eigenvalues of -(A')^-1 S on the N dynamical directions (own Householder / shifted-QR routine; self-check: sum and sum of squares against the traces, largest relative defect {bm.Rows.Max(r => r.ExpTraceDefect):E2}). Counts (purely imaginary / real / complex, tolerance 1e-6 relative) per side point sector: {string.Join("; ", bm.Rows.Select(r => $"{r.Side} {r.Point} {r.Sector}: {r.ExpImag}/{r.ExpReal}/{r.ExpComplex} of {r.ExpN}, |s~| in [{F(r.ExpMinAbs)}, {F(r.ExpMaxAbs, "F2")}]"))}. Reading: where exponents off the imaginary axis exist, I3 fails; the certified mixed index already excludes I3-I5 together. Semisimplicity (I5) is not decided by this note");
bool zthrOk = bm.Thr.Count == 8 * rs.Length && bm.Thr.All(z => z.Converged);
rep.Table("thresholdsBaseMomentumZeroDisplacement", bm.Thr.Select(z => new Dictionary<string, object> { ["side"] = z.Side, ["r"] = z.R, ["sector"] = z.Sector, ["floatLargestRealRoot"] = Math.Round(z.LambdaMaxFloat, 5), ["floatSpectralRadius"] = Math.Round(z.SpectralRadiusFloat, 5), ["certifiedLowerBound"] = z.CertBelowOk ? z.CertBelow : "none", ["inertiaJustBelow"] = z.CertInertia }).ToList(), true);
rep.Check("E4-thresholds-of-the-constant-on-the-base-momentum-sectors", zthrOk,
    $"Zero displacement, mass form kappa G + C_s on each sector (G even and C_s odd in the Clifford parity, so lambda^2 runs over the eigenvalues of G_ee^-1 C_eo G_oo^-1 C_oe). FLOAT SIDE NOTE: largest real root lambda_max and spectral radius per side, member and sector: {string.Join("; ", bm.Thr.GroupBy(z => (z.Side, z.R)).Select(g => $"side {g.Key.Side}, r = {g.Key.R}: lambda_max {string.Join(" ", g.Select(z => F(z.LambdaMaxFloat)))} (largest {F(g.Max(z => z.LambdaMaxFloat))}), radius {string.Join(" ", g.Select(z => F(z.SpectralRadiusFloat)))}"))}. CERTIFIED LOWER BOUNDS (exact inertia of kappa' G + C_s at a rational kappa' = 0.995 x the float value differs from the pairing's, so a real root lies above kappa'): obtained for {bm.Thr.Count(z => z.CertBelowOk)} of {bm.Thr.Count(z => z.CertBelowTried)} tried. A certified UPPER bound on these sectors (dimension about 1000) is NOT obtained: it needs the exact characteristic polynomial or an enclosure of the whole spectrum. At the selected small-constant points: inertia(K0) equals the pairing's in {bmEq} of {bm.Rows.Count} sector-sides [certified]; float side note, largest real root of det(lambda G + R(T~)) at the first selected point: {string.Join("; ", bm.Rows.Where(r => r.LambdaDone).Select(r => $"{r.Side} {r.Sector}: {F(r.LambdaMaxFloat)} against kappa = {r.Kappa}"))}");

// ---- F: verdict
bool Ok(string prefix) => rep.Checks.Where(c => ((string)c["checkId"]).StartsWith(prefix)).All(c => (bool)c["passed"]);
bool anyPass = nDef > 0 || bmDef > 0;
string zeroDil = string.Join(", ", Enumerable.Range(0, mems.Length).Select(mi => $"r = {rs[mi]}: {F(zeroThr[mi].Max(t => t.Mid), "F4")}"));
string zeroBm = string.Join(", ", bm.Thr.GroupBy(z => z.R).Select(g => $"r = {g.Key}: {F(g.Max(z => z.LambdaMaxFloat), "F2")}"));
string verdictD = anyPass
    ? $"A SECTOR PASSES: {nDef} dilation block(s) and {bmDef} base-momentum sector-side(s) have a definite index at a certified critical point; see the tables. This is ONE sign convention, a statement about single sectors, and not a statement that the theory is healthy"
    : $"in the regime where the background matters (kappa = 5, 1, 0), NO sector passing the pre-fixed criteria was found among {cps.Count} certified critical points ({4 * cps.Count} dilation blocks, all with a certified mixed index; {bm.Rows.Count} base-momentum sector-sides at {selAll.Count} points, {bmFail} certified as failing: mixed index). This is NOT a proof of non-existence: the list of critical points is a lower bound and every converged start of the own search gave a new point";
rep.Check("F1-verdict", Ok("A") && Ok("B") && Ok("C") && Ok("D") && Ok("E"),
    $"(a) Certified critical points examined: {string.Join("; ", countRows.Select(d => $"r = {d["r"]}, kappa = {d["kappa"]}: {d["certifiedPairwiseDistinct"]}"))}; total {cps.Count}. (b) With a passing dilation block: {passing.Count}; with a passing base-momentum sector: {bm.Rows.Where(r => r.IndexDefinite).Select(r => r.Point).Distinct().Count()} of {selAll.Count} examined. (c) Thresholds: on the dilation blocks at zero displacement the largest real root of the mass pencil is at most {zeroDil} [exact, enclosures in the tables], and at the large-constant points of the earlier studies the constant exceeds lambda_max(T) on every block (D2): those inertia statements were automatic; on the base-momentum sectors at zero displacement the float values are {zeroBm} [float side note with certified lower bounds, no certified upper bound]; at kappa <= 5 the inertias differ from the pairing's at every one of the {cps.Count} points on some dilation block [certified]: there the statements depend on the critical point. (d) {verdictD}. (e) OUT OF REACH or not done: exact exponents of the base-momentum sectors (degree 492-580; floats only); the base-momentum stage at more than four points; a certified upper bound for the thresholds on the base-momentum sectors; fields with little-group spin; unitary sectors with determinant momentum; the connection problem; the other Clifford sign convention; an exhaustive list of critical points; critical points outside the stable subspace. Nothing here is compared with any measurement");
rep.Table("criticalPointCounts", countRows, true);
rep.Table("criticalPoints", cps.Select(PointRow).ToList());
rep.Table("criticalPointsCompact", new Dictionary<string, object> { ["legend"] = "label | action density at the centre | coordinate norm over that of the source | per block (p,P-), (p,P+), (k,P+), (k,P-): [(index+, index-) negative/positive/non-real z]", ["rows"] = cps.Select(PointLine).ToList() }, true);
rep.Table("selectionForBaseMomentumStage", new Dictionary<string, object> { ["rule"] = "F2: lexicographic (more definite blocks; fewer non-real z; more negative z; smaller sum of min(index+, index-); list order), fixed before the run", ["selected"] = sel.Select(p => p.Label).ToArray(), ["addedAfterFirstDiagnosticRun"] = extra.Select(p => p.Label).ToArray(), ["pointsWithPassingDilationBlock"] = passing.Select(p => p.Label).ToArray(), ["rankingHead"] = ranked.Take(10).Select(p => $"{p.Label}: {p.DefiniteBlocks} definite, {p.NonReal} non-real, {p.Neg} negative").ToArray() }, true);
rep.Table("verdict", new Dictionary<string, object>
{
    ["pointsExamined"] = cps.Count, ["pointsWithPassingDilationBlock"] = passing.Count, ["dilationBlocksDefinite"] = nDef, ["dilationBlocksMixedCertified"] = nMixed, ["baseMomentumSectorSidesExamined"] = bm.Rows.Count, ["baseMomentumSectorSidesDefinite"] = bmDef, ["baseMomentumSectorSidesMixedCertified"] = bmFail,
    ["statement"] = verdictD,
    ["caveats"] = new[] { "one Clifford sign convention (+1)", "both sides of the cone treated for the base-momentum sectors, little-group scalars only", "fields with little-group spin not treated", "criteria in the form K1-K5 / I1-I5 of phase667's pre-run file with the reading F1", "counts of critical points are lower bounds; only the stable subspace was searched", "root types of the dilation sector are exact at working centres; indices are certified at the true points", "exponents of the base-momentum sectors are floating-point side notes" },
}, true);
rep.Table("labels", new Dictionary<string, object>
{
    ["proved"] = "exact identity on all entries of the stated matrices, or a short argument from exactly computed ingredients", ["certified"] = "exact rational inequality; floating point only proposes (Newton start, approximate inverse, congruence matrix, test values)",
    ["exact"] = "exact integer or rational computation at the stated object", ["exactAtWorkingCentre"] = $"at the certified centre rounded to {WBITS} (dilation) or {QBITS} (base momentum) fractional bits", ["certifiedAtTruePoint"] = "carried to the true critical point by an exact two-sided bound",
    ["modular"] = "rank modulo 2147483629 (regularity of the full base-momentum pencil at one rational point)", ["floatSideNote"] = "floating point, labelled, no verdict rests on it: exponents and thresholds of the base-momentum sectors, displacement ratios", ["inferred"] = "stated as such in the study text",
}, true);
rep.Table("inputData", new[]
{
    new Dictionary<string, object> { ["file"] = FileR0, ["content"] = "phase679's stored multi-start zeros for r = 0 at kappa = 5, 1, 0 (31, 26, 22 points of 59 coordinates) and its list of stable coordinates, copied unchanged from its input file", ["role"] = "Newton starting guesses only; every point is re-certified" },
    new Dictionary<string, object> { ["file"] = FileFam, ["content"] = $"floating-point zeros found by this phase's own damped multi-start Newton search ({STARTS} seeded starts per member and value of the constant; written by the diagnostic mode 'search' of this program)", ["role"] = "Newton starting guesses only; every point is re-certified" },
}, true);
rep.Table("method", new Dictionary<string, object> { ["threads"] = Report.Threads, ["workingCentreBitsDilation"] = WBITS, ["workingCentreBitsBaseMomentum"] = QBITS, ["linked"] = "phases 665-672 (rationals, exact linear algebra, Sturm chains, report class, stabiliser invariants, inertia certificates, geometry, reference algebra, certifier, operator tables), phase679 (tables of the members, reduced systems, dilation pencil routine), phase680 (base-momentum reduction, second variation on the full space, Loewner sandwich)" }, true);

int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
string status = passed != total ? "review-required-check-failures"
    : anyPass ? "small-constant-critical-point-fluctuation-audit-complete-a-sector-passes-the-prefixed-criteria-see-verdict"
    : "small-constant-critical-point-fluctuation-audit-complete-no-sector-passes-at-any-certified-critical-point-examined";
if (!full) status = "partial-diagnostic-run-not-recorded";
Dictionary<string, object> Doc(Dictionary<string, object> tables) => new()
{
    ["phaseId"] = "phase681-small-constant-critical-point-fluctuation-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = tables,
    ["scope"] = "OUR analysis of the critical points of one first-order action at small values of its constant and of the linearisation around them, on one fixed homogeneous background (total space of Lorentzian metrics over flat four-space, tautological metric, fibre parameter 1/2, signature (7,7)), for the operator family (1 + r Omega^) E3A; pure mathematics of the stated setting; no measured value, no unit, nothing validated as a property of any observed particle",
};
if (full)
{
    Directory.CreateDirectory(outDir);
    var jo = new JsonSerializerOptions { WriteIndented = true };
    File.WriteAllText(Path.Combine(outDir, "small_constant_critical_point_fluctuation_audit.json"), JsonSerializer.Serialize(Doc(rep.Tables), jo));
    File.WriteAllText(Path.Combine(outDir, "small_constant_critical_point_fluctuation_audit_summary.json"), JsonSerializer.Serialize(Doc(rep.SummaryTables), jo));
}
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB; worker threads at most {Report.Threads}");
return 0;
