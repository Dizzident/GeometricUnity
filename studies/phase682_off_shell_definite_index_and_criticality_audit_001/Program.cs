// Phase682 - off-shell configurations with a definite index of one dilation block, the sign symmetry of the mass
// form, and how close the definite set comes to criticality in a float search. Setting of phases 679-681: the
// first-order action for the operator family (1 + r Omega^) E3A on the literal background in the adopted signature,
// G(T) = c + D T + N(T)/3 + kappa T on the 216 invariants, T in the 59-dimensional stable subspace, the four
// dilation blocks, K0(T) = P (D + A_I/2) + kappa P + sum_m T_m Theta_m, index of a block = inertia(K0 on the block)
// minus inertia(K0 compressed to the kernel of P A_I on the block).
//
// OUR analysis of algebraic equations and linear algebra on one fixed homogeneous background. Every statement of the
// program is exact (integer / rational arithmetic) AT THE STORED POINT it is made for. The points themselves come
// from a float search (scratch exploration x682) and are read from input_points_from_exploration.json; what the
// search did NOT find is recorded as stored exploration data and is no result of this program.
// No measured value, no unit, no comparison with observation.
using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Text.Json;
using P665;
using P666;
using P671;
using P679;
using P681;

ThreadPool.SetMinThreads(Report.Threads, Report.Threads); ThreadPool.SetMaxThreads(Report.Threads, Report.Threads);
var clock = Stopwatch.StartNew(); var inv0 = CultureInfo.InvariantCulture;
var checks = new List<Dictionary<string, object>>();
var tablesFull = new Dictionary<string, object>(); var tablesSummary = new Dictionary<string, object>();
void Check(string id, bool passed, string detail)
{
    checks.Add(new Dictionary<string, object> { ["id"] = id, ["passed"] = passed, ["detail"] = detail });
    Console.WriteLine($"[{(passed ? "PASS" : "FAIL")}] {id} ({clock.Elapsed.TotalSeconds:F1}s): {detail}");
}
void Log(string s) => Console.WriteLine($"  .. {s} ({clock.Elapsed.TotalSeconds:F1}s; {Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024)} MiB)");
string? studyDir = AppContext.BaseDirectory;
while (studyDir != null && !File.Exists(Path.Combine(studyDir, "Phase682OffShellDefiniteIndexAndCriticalityAudit.csproj"))) studyDir = Path.GetDirectoryName(studyDir.TrimEnd(Path.DirectorySeparatorChar));
if (studyDir == null) throw new InvalidOperationException("study directory not found from " + AppContext.BaseDirectory);
string outDir = Path.Combine(studyDir, "output");
const string FilePoints = "input_points_from_exploration.json";
string dir681 = Path.Combine(Path.GetDirectoryName(studyDir.TrimEnd(Path.DirectorySeparatorChar))!, "phase681_small_constant_critical_point_fluctuation_audit_001");
string file681R0 = Path.Combine(dir681, "input_starting_guesses_r0.json"), file681Fam = Path.Combine(dir681, "input_starting_guesses_family.json");
string file681Out = Path.Combine(dir681, "output", "small_constant_critical_point_fluctuation_audit.json");
Console.WriteLine($"phase682: adopted signature (7,7), fibre parameter 1/2, L = n_E = 1; at most {Report.Threads} worker threads; input data: {FilePoints} (points of a float search), phase681's starting guesses and recorded output (control only)");

// ================================================================ tables, members (phase681's integer form, linked)
var ctx = new Ctx(Log); int n = ctx.N; var inv = ctx.Inv; var deg = ctx.Deg;
int[] kPe = Enumerable.Range(0, n).Where(i => inv.InK(i) && inv.PPar[i] == 0).ToArray(); int m59 = kPe.Length;
Q[] rs = { Q.Zero, Q.F(1, 2), (Q)2, (Q)3 };
var mems = new MemX[rs.Length]; for (int i = 0; i < rs.Length; i++) mems[i] = new MemX(ctx, new P679.Member(ctx, rs[i]), kPe, i);
Log($"members r = {string.Join(",", rs)} built in integer form; stable subspace {m59}");
string[] blockNames = MemX.BlockOrder.Select(b => b.name).ToArray();
int BlockByName(string name) { int b = Array.IndexOf(blockNames, name); if (b < 0) throw new InvalidOperationException("unknown block " + name); return b; }
MemX MemByName(string r) => mems.First(mm => mm.RName == r);
int[] sgnW = kPe.Select(i => deg[i] % 2 == 1 ? -1 : 1).ToArray();          // the map T -> (-T_odd, T_even) on the stable coordinates

static Q ParseQ(string s) { int p = s.IndexOf('/'); return p < 0 ? new Q(BigInteger.Parse(s), BigInteger.One) : new Q(BigInteger.Parse(s[..p]), BigInteger.Parse(s[(p + 1)..])); }
static string Idx((int p, int q) v) => $"({v.p},{v.q})";
string Sci(Q q) => q.IsZero ? "0" : Dil.Sci(q);

// ---- exact evaluation of the four blocks at one rational point
BlockRes[] EvalBlocks(MemX mx, Q[] t, Q kq, bool keep)
{
    int bits = 0; foreach (var q in t) if (!q.IsZero) { int e = (int)q.D.GetBitLength() - 1; if (q.D != BigInteger.One << e) throw new InvalidOperationException("coordinate not dyadic"); bits = Math.Max(bits, e); }
    var tn = new BigInteger[t.Length]; for (int a = 0; a < t.Length; a++) if (!t[a].IsZero) tn[a] = t[a].N << (bits - ((int)t[a].D.GetBitLength() - 1));
    var res = new BlockRes[4];
    for (int b = 0; b < 4; b++)
    {
        int nb = mx.BlockIx[b].Length; var k = mx.K0(b, tn, bits, kq, true, out var den); if (den.Sign <= 0) throw new InvalidOperationException("denominator not positive");
        bool sym = true; for (int i = 0; i < nb && sym; i++) for (int j = 0; j < i; j++) if (k[i, j] != k[j, i]) { sym = false; break; }
        var r = new BlockRes { Name = blockNames[b], Size = nb, Rank = mx.RankA[b], KerDim = mx.Ker[b].Z.Count, Sym = sym, Den = den };
        if (sym)
        {
            var kz = Dil.Compress(mx.Ker[b], k);
            r.InK = XLA.Inertia(k); r.InZ = XLA.Inertia(kz); r.DetK = DetNonZeroModPrime(k); r.DetZ = DetNonZeroModPrime(kz);
        }
        if (keep) r.K = k;
        res[b] = r;
    }
    return res;
}
// a non-zero determinant modulo one prime proves non-singularity over the rationals (second, independent certificate)
static bool DetNonZeroModPrime(BigInteger[,] a)
{
    int nn = a.GetLength(0); if (nn == 0) return true;
    for (int t = 0; t < 3; t++)
    {
        uint p = XLA.Primes[t]; var f = new ulong[nn * nn]; for (int i = 0; i < nn; i++) for (int j = 0; j < nn; j++) f[i * nn + j] = XLA.ModOf(a[i, j], p);
        if (XLA.DetMod(f, nn, p) != 0) return true;
    }
    return false;
}
// ---- exact residual of the critical-point equations at a point of the stable subspace
(Q maxW, Q maxOff, Q scaled2) Resid(MemX mx, Q[] t, Q kq)
{
    var g = mx.M.G.Fx(mx.Red.Lift(t), kq); var inW = new bool[n]; foreach (int i in kPe) inW[i] = true; Q mw = Q.Zero, mo = Q.Zero, s2 = Q.Zero;
    for (int k = 0; k < n; k++) { var a = Mx.Abs(g[k]); if (inW[k]) { if (a > mw) mw = a; s2 += Mx.Abs(ctx.P[k, k]) * g[k] * g[k]; } else if (a > mo) mo = a; }
    return (mw, mo, s2);
}
PRes Analyse(MemX mx, Q[] t, Q kq, bool mirror)
{
    var r = new PRes { B = EvalBlocks(mx, t, kq, mirror) }; (r.MaxW, r.MaxOff, r.Scaled2) = Resid(mx, t, kq);
    if (mirror)
    {
        var t2 = new Q[t.Length]; for (int a = 0; a < t.Length; a++) t2[a] = sgnW[a] < 0 ? -t[a] : t[a];
        r.Mb = EvalBlocks(mx, t2, -kq, true); bool ent = true;
        for (int b = 0; b < 4 && ent; b++)
        {
            var k1 = r.B[b].K!; var k2 = r.Mb[b].K!; var ix = mx.BlockIx[b]; if (r.B[b].Den != r.Mb[b].Den) { ent = false; break; }
            for (int i = 0; i < ix.Length && ent; i++) for (int j = 0; j < ix.Length; j++) { bool same = (deg[ix[i]] + deg[ix[j]]) % 2 == 0; if (k2[i, j] != (same ? -k1[i, j] : k1[i, j])) { ent = false; break; } }
        }
        r.MirrorEntries = ent; foreach (var x in r.B) x.K = null; foreach (var x in r.Mb) x.K = null;
        (r.MirrorMaxW, _, _) = Resid(mx, t2, -kq);
    }
    return r;
}

// ================================================================ input
var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(studyDir, FilePoints))).RootElement;
Q[] ReadT(JsonElement e) => e.GetProperty("T").EnumerateArray().Select(v => ParseQ(v.GetString()!)).ToArray();
Q ReadK(JsonElement e) => ParseQ(e.GetProperty("kappa").GetString()!);
(int, int) ReadPair(JsonElement e) { var a = e.EnumerateArray().Select(v => v.GetInt32()).ToArray(); return (a[0], a[1]); }
var offE = doc.GetProperty("offShell").EnumerateArray().ToArray(); var nearE = doc.GetProperty("nearCritical").EnumerateArray().ToArray(); var onE = doc.GetProperty("onShell").EnumerateArray().ToArray();
var explNames = Enumerable.Range(0, 4).Select(b => doc.GetProperty("blockNames").GetProperty(b.ToString(inv0)).GetString()!).ToArray();
bool coordsOk = doc.GetProperty("stableCoordinates").EnumerateArray().Select(e => e.GetInt32()).SequenceEqual(kPe);
// every stored rational is the stored double (the decimal rendering in the file is for the reader only)
bool rationalsAreTheDoubles = true;
foreach (var e in offE.Concat(nearE).Concat(onE))
{
    var tq = ReadT(e); var tf = e.GetProperty("TFloat").EnumerateArray().Select(v => v.GetDouble()).ToArray();
    if (tq.Length != m59 || tf.Length != m59) { rationalsAreTheDoubles = false; continue; }
    for (int a = 0; a < m59; a++) if (Fl.Exact(tf[a]) != tq[a]) rationalsAreTheDoubles = false;
    if (Fl.Exact(e.GetProperty("kappaFloat").GetDouble()) != ReadK(e)) rationalsAreTheDoubles = false;
}

// ================================================================ A1: tables and block structure
{
    int[] sizes = mems[0].BlockIx.Select(x => x.Length).ToArray(); bool sizesOk = sizes.SequenceEqual(new[] { 45, 49, 59, 63 });
    bool ranksOk = mems.All(mx => mx.RankA.SequenceEqual(new[] { 26, 28, 30, 36 })) && mems.All(mx => Enumerable.Range(0, 4).All(b => mx.Ker[b].Z.Count == mx.BlockIx[b].Length - mx.RankA[b]));
    bool structOk = mems.All(mx => mx.PatternOk && mx.SymOk); bool closed = mems.All(mx => mx.Red.W.Closed); bool stableIsBlock = mems[0].BlockIx[2].SequenceEqual(kPe) && blockNames[2] == "k,P+";
    bool namesOk = explNames.OrderBy(s => s, StringComparer.Ordinal).SequenceEqual(blockNames.OrderBy(s => s, StringComparer.Ordinal));
    Check("A1-tables-and-block-structure", sizesOk && ranksOk && structOk && closed && stableIsBlock && coordsOk && namesOk && rationalsAreTheDoubles && m59 == 59 && n == 216,
        $"{n} invariants, stable subspace {m59}; blocks {string.Join(", ", blockNames.Select((s, b) => $"({s}) size {sizes[b]} rank of P A_I {mems[0].RankA[b]}"))}; no entry of P, P A_I, P(D + A_I/2) or of a Theta_m couples two blocks and the symmetry types hold for all four members: {structOk}; the stable subspace is closed under G for all four members: {closed}; it is the block (k,P+): {stableIsBlock}; stable coordinates of the input file equal the program's: {coordsOk}; block names of the input file known: {namesOk}; every stored rational equals the stored double exactly: {rationalsAreTheDoubles}; input: {offE.Length} off-shell points, {nearE.Length} near-critical iterates, {onE.Length} continuation points");
}

// ================================================================ all point evaluations (exact; one parallel loop)
var jobs = new List<(string grp, int i, MemX mx, Q[] t, Q k, bool mirror)>();
for (int i = 0; i < offE.Length; i++) jobs.Add(("off", i, MemByName(offE[i].GetProperty("member").GetString()!), ReadT(offE[i]), ReadK(offE[i]), true));
for (int i = 0; i < nearE.Length; i++) jobs.Add(("near", i, MemByName(nearE[i].GetProperty("member").GetString()!), ReadT(nearE[i]), ReadK(nearE[i]), false));
for (int i = 0; i < onE.Length; i++) jobs.Add(("on", i, MemByName(onE[i].GetProperty("member").GetString()!), ReadT(onE[i]), ReadK(onE[i]), false));
// control points: phase681's stored starting guesses, polished by a float Newton iteration; the polished doubles are taken as exact rationals
var ctrlSpec = new[] { (label: "r0-k1-00", mi: 0, kap: 1.0, file: file681R0, rkey: (string?)null), (label: "r2-k0-00", mi: 2, kap: 0.0, file: file681Fam, rkey: (string?)"2") };
var ctrlNewton = new bool[ctrlSpec.Length];
for (int c = 0; c < ctrlSpec.Length; c++)
{
    var s = ctrlSpec[c]; var z = JsonDocument.Parse(File.ReadAllText(s.file)).RootElement.GetProperty("zeros"); if (s.rkey != null) z = z.GetProperty(s.rkey);
    var t = z.GetProperty(s.kap.ToString("F1", inv0))[0].EnumerateArray().Select(v => v.GetDouble()).ToArray();
    ctrlNewton[c] = mems[s.mi].Red.W.Newton(ref t, s.kap, 30);
    jobs.Add(("ctrl", c, mems[s.mi], t.Select(Fl.Exact).ToArray(), Fl.Exact(s.kap), false));
}
var results = new PRes[jobs.Count];
Parallel.For(0, jobs.Count, Report.PO, j => { var jb = jobs[j]; results[j] = Analyse(jb.mx, jb.t, jb.k, jb.mirror); });
PRes Res(string grp, int i) => results[jobs.FindIndex(jb => jb.grp == grp && jb.i == i)];
Log($"{jobs.Count} points evaluated exactly (four blocks each; the {offE.Length} off-shell points also at the mirrored point)");

// ================================================================ A2: integer assembly against the rational route (P J + P A_I / 2)
{
    int bad = 0, offBlock = 0, tested = 0; bool symAll = true; var lines = new List<string>();
    var firsts = mems.Select(mx => jobs.First(jb => jb.grp == "off" && jb.mx == mx)).ToArray(); var oks = new bool[firsts.Length];
    Parallel.For(0, firsts.Length, Report.PO, f =>
    {
        var jb = firsts[f]; var mx = jb.mx; var full = mx.Red.Lift(jb.t); for (int i = 0; i < n; i++) if (full[i].IsZero) full[i] = Q.Zero;
        var h = mx.M.G.Jx(full, jb.k); var k0 = Mx.Comb(Q.One, Mx.Mul(ctx.P, h), Q.F(1, 2), mx.PA); var blk = EvalBlocks(mx, jb.t, jb.k, true); int b1 = 0, o1 = 0; bool s1 = Mx.IsSym(k0);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                if (mx.BlockOf[i] != mx.BlockOf[j]) { if (!k0[i, j].IsZero) o1++; continue; }
                var kb = blk[mx.BlockOf[i]]; var v = kb.K![mx.PosIn[i], mx.PosIn[j]]; var q = v.IsZero ? Q.Zero : new Q(v, kb.Den); if (q != k0[i, j]) b1++;
            }
        lock (lines) { bad += b1; offBlock += o1; symAll &= s1; tested++; lines.Add($"r = {mx.RName}: {b1} differing entries, {o1} non-zero entries between blocks"); }
        oks[f] = b1 == 0 && o1 == 0 && s1;
    });
    Check("A2-integer-assembly-against-rational-route", oks.All(x => x) && tested == 4,
        $"at the first off-shell point of each member, K0 assembled from the integer tables equals P J(T) + P A_I / 2 computed with phase679's rational routines entry by entry on all 216 x 216 entries, the rational matrix is symmetric ({symAll}) and has no entry between two blocks: {string.Join("; ", lines.OrderBy(s => s, StringComparer.Ordinal))}");
}

// ================================================================ B: off-shell points with a definite index
var offRows = new List<Dictionary<string, object>>(); var offLines = new List<string>();
int offDefinite = 0, offAgree = 0, offNonSing = 0, offOtherNonSing = 0, offOtherTotal = 0, pointsMultiDefinite = 0, pointsAllFour = 0, mirrorOk = 0, mirrorTotal = 0, mirrorEntriesOk = 0;
var multiNotes = new List<string>();
for (int i = 0; i < offE.Length; i++)
{
    var e = offE[i]; var r = Res("off", i); int b = BlockByName(e.GetProperty("block").GetString()!); var x = r.B[b]; var want = ReadPair(e.GetProperty("explorationIndex"));
    var wK = ReadPair(e.GetProperty("explorationInertiaK0")); var wZ = ReadPair(e.GetProperty("explorationInertiaOnKernel"));
    bool ns = x.NonSingular; bool def = ns && x.Definite && x.Index == want && (x.Index == (x.Rank, 0) || x.Index == (0, x.Rank)); if (ns) offNonSing++; if (def) offDefinite++;
    bool agree = x.Sym && (x.InK.Pos, x.InK.Neg) == wK && (x.InZ.Pos, x.InZ.Neg) == wZ && x.InK.Zero == 0 && x.InZ.Zero == 0; if (agree) offAgree++;
    int defBlocks = r.B.Count(y => y.NonSingular && y.Definite); if (defBlocks >= 2) { pointsMultiDefinite++; multiNotes.Add($"r = {e.GetProperty("member").GetString()} point {i}: {defBlocks} blocks definite: {string.Join(" ", r.B.Select(y => $"({y.Name}) {Idx(y.Index)}"))}"); }
    if (defBlocks == 4) pointsAllFour++;
    for (int bb = 0; bb < 4; bb++) { if (bb != b) { offOtherTotal++; if (r.B[bb].NonSingular) offOtherNonSing++; } mirrorTotal++; var y = r.B[bb]; var z = r.Mb![bb]; if (y.NonSingular && z.NonSingular && (z.InK.Pos, z.InK.Neg) == (y.InK.Neg, y.InK.Pos) && (z.InZ.Pos, z.InZ.Neg) == (y.InZ.Neg, y.InZ.Pos) && z.Index == (y.Index.n, y.Index.p)) mirrorOk++; }
    if (r.MirrorEntries) mirrorEntriesOk++;
    double tmax = jobs.First(jb => jb.grp == "off" && jb.i == i).t.Max(q => Math.Abs(Fl.D(q)));
    offRows.Add(new Dictionary<string, object>
    {
        ["member"] = e.GetProperty("member").GetString()!, ["block"] = x.Name, ["blockNumberInExploration"] = e.GetProperty("blockExploration").GetInt32(), ["pushSignOfTheSearch"] = e.GetProperty("push").GetInt32(), ["kappaFloat"] = e.GetProperty("kappaFloat").GetDouble(), ["kappaExact"] = e.GetProperty("kappa").GetString()!,
        ["largestCoordinateAbs"] = tmax, ["blockSize"] = x.Size, ["rankOfAntisymmetricPart"] = x.Rank,
        ["inertiaK0"] = new[] { x.InK.Pos, x.InK.Neg, x.InK.Zero }, ["inertiaOnKernel"] = new[] { x.InZ.Pos, x.InZ.Neg, x.InZ.Zero }, ["determinantsNonZeroModPrime"] = x.DetK && x.DetZ, ["index"] = new[] { x.Index.p, x.Index.n }, ["definiteExact"] = def,
        ["agreesWithExplorationRationalInertias"] = agree, ["indexOfEveryBlock"] = r.B.ToDictionary(y => y.Name, y => (object)(y.NonSingular ? Idx(y.Index) : "singular: index not defined")), ["definiteBlocksAtThisPoint"] = defBlocks,
        ["mirroredPointIndexOfEveryBlock"] = r.Mb!.ToDictionary(y => y.Name, y => (object)(y.NonSingular ? Idx(y.Index) : "singular: index not defined")), ["mirroredMatrixIsMinusEpsK0EpsEntrywise"] = r.MirrorEntries,
        ["exactResidualMaxAbsG"] = Sci(r.MaxW), ["exactResidualMaxAbsGAtMirroredPoint"] = Sci(r.MirrorMaxW), ["source"] = e.GetProperty("source").GetString()!,
    });
    offLines.Add($"r = {e.GetProperty("member").GetString()}, ({x.Name}), kappa {e.GetProperty("kappaFloat").GetDouble().ToString("F6", inv0)}: K0 ({x.InK.Pos},{x.InK.Neg},{x.InK.Zero}), kernel compression ({x.InZ.Pos},{x.InZ.Neg},{x.InZ.Zero}), index {Idx(x.Index)}; other blocks {string.Join(" ", r.B.Where((y, bb) => bb != b).Select(y => $"({y.Name}) {(y.NonSingular ? Idx(y.Index) : "singular")}"))}; max|G_k| {Sci(r.MaxW)}");
}
foreach (var l in offLines) Console.WriteLine("   " + l);
Check("B1-off-shell-definite-index-exact", offDefinite == offE.Length && offE.Length > 0,
    $"[exact at the stored rational points] {offDefinite} of {offE.Length} points: K0 on the named block and its compression to the kernel of P A_I are non-singular (exact inertia without zero count and a non-zero determinant modulo a prime; {offNonSing} of {offE.Length}) and the index is definite, (rank,0) or (0,rank), with the stored sign. Members covered: {string.Join(", ", offE.Select(e => e.GetProperty("member").GetString()).Distinct())}. These points are NOT critical points (max|G_k| between {offE.Select((e, i) => Fl.D(Res("off", i).MaxW)).Min().ToString("E2", inv0)} and {offE.Select((e, i) => Fl.D(Res("off", i).MaxW)).Max().ToString("E2", inv0)})");
Check("B2-exploration-rational-inertias-reproduced", offAgree == offE.Length,
    $"the inertia triples of K0 and of the kernel compression computed here from phase681's integer tables equal those of the exploration's rational run (its own tables and elimination) at {offAgree} of {offE.Length} points");
Check("B3-other-blocks-at-the-off-shell-points", offOtherNonSing == offOtherTotal,
    $"[exact at the stored points] the other three blocks at each of the {offE.Length} points: {offOtherNonSing} of {offOtherTotal} evaluations non-singular (index defined). Points with two or more definite blocks: {pointsMultiDefinite}; points with all four blocks definite: {pointsAllFour}{(multiNotes.Count > 0 ? " -- " + string.Join(" | ", multiNotes) : "")}. The search pushed one block at a time; a point with several definite blocks was not sought");

// ================================================================ C: the sign symmetry
// eps = (-1)^degree on the invariants. Table identities (all members): eps P eps = P, eps R eps = -R (R = P(D + A_I/2)),
// eps (P A_I) eps = -(P A_I), eps Theta_m eps = +Theta_m for odd deg(b_m) and -Theta_m for even deg(b_m). They give, for every T of
// the stable subspace and every kappa,  K0(-T_odd, T_even, -kappa) = -eps K0(T_odd, T_even, kappa) eps.
{
    var lines = new List<string>(); bool all = true; long entriesAll = 0;
    foreach (var mx in mems)
    {
        long eP = 0, eR = 0, eA = 0, eT = 0, viol = 0;
        for (int b = 0; b < 4; b++)
        {
            var ix = mx.BlockIx[b]; int nb = ix.Length;
            for (int i = 0; i < nb; i++) for (int j = 0; j < nb; j++)
                {
                    int par = (deg[ix[i]] + deg[ix[j]]) % 2;
                    if (!mx.Pn[b][i, j].IsZero) { eP++; if (par != 0) viol++; }
                    if (!mx.Rn[b][i, j].IsZero) { eR++; if (par != 1) viol++; }
                    if (!mx.An_[b][i, j].IsZero) { eA++; if (par != 1) viol++; }
                }
            for (int mm = 0; mm < m59; mm++) foreach (var (i, j, num) in mx.Theta[b][mm]) { if (num.IsZero) continue; eT++; if ((deg[ix[i]] + deg[ix[j]] + deg[kPe[mm]]) % 2 != 1) viol++; }
        }
        all &= viol == 0 && eP > 0 && eR > 0 && eA > 0 && eT > 0; entriesAll += eP + eR + eA + eT;
        lines.Add($"r = {mx.RName}: {eP} entries of P, {eR} of P(D + A_I/2), {eA} of P A_I, {eT} of the 59 Theta_m, violations {viol}");
    }
    Check("C1-sign-symmetry-table-identities", all,
        $"[proved: identity on every table entry] with eps = (-1)^degree: every non-zero entry of P joins invariants of equal degree parity, every non-zero entry of P(D + A_I/2) and of P A_I joins opposite parity, every non-zero entry (i,j) of Theta_m has deg(i) + deg(j) + deg(b_m) odd; hence K0(-T_odd, T_even, -kappa) = -eps K0(T_odd, T_even, kappa) eps and eps (P A_I) eps = -(P A_I) for all T of the stable subspace and all kappa, and the map reverses the index of every block (STUDY.md section 2). {string.Join("; ", lines)}; {entriesAll} entries in all");
}
{
    var lines = new List<string>(); bool all = true;
    foreach (var mx in mems)
    {
        var w = mx.Red.W; long eC = 0, eD = 0, eQ = 0, viol = 0;
        for (int k = 0; k < m59; k++)
        {
            int dk = deg[kPe[k]] % 2;
            if (!w.C[k].IsZero) { eC++; if (dk != 1) viol++; }
            for (int i = 0; i < m59; i++) if (!w.M[k, i].IsZero) { eD++; if ((dk + deg[kPe[i]]) % 2 != 1) viol++; }
            foreach (var (a, b, co) in w.Qd[k]) { if (co.IsZero) continue; eQ++; if ((dk + deg[kPe[a]] + deg[kPe[b]]) % 2 != 1) viol++; }
        }
        all &= viol == 0 && w.Closed && eC > 0 && eD > 0 && eQ > 0;
        lines.Add($"r = {mx.RName}: {eC} entries of c, {eD} of D, {eQ} quadratic coefficients, violations {viol}, subspace closed {w.Closed}");
    }
    int odd = sgnW.Count(s => s < 0);
    Check("C2-sign-symmetry-of-the-critical-point-equations", all,
        $"[proved: identity on every table entry, restricted to the stable subspace] c has components of odd degree only, D joins opposite degree parity, every quadratic coefficient (k; a, b) has deg(k) + deg(a) + deg(b) odd; hence G(-T_odd, T_even, -kappa) = -eps G(T_odd, T_even, kappa) on the stable subspace: zeros of G at kappa are mapped to zeros of G at -kappa. Stable coordinates of odd / even degree: {odd} / {m59 - odd}. {string.Join("; ", lines)}");
}
Check("C3-mirrored-points-reverse-the-index", mirrorOk == mirrorTotal && mirrorEntriesOk == offE.Length,
    $"[exact at the stored points] at the mirrored point (-T_odd, T_even, -kappa) of each of the {offE.Length} off-shell points: the assembled matrix equals -eps K0 eps entry by entry on all four blocks at {mirrorEntriesOk} of {offE.Length} points; inertia of K0, inertia of the kernel compression and index are the reversed pairs in {mirrorOk} of {mirrorTotal} block evaluations. So every listed definite point has an exact partner of the opposite definite sign at the opposite constant");

// ================================================================ D: control against phase681's recorded output
{
    var rows681 = JsonDocument.Parse(File.ReadAllText(file681Out)).RootElement.GetProperty("tables").GetProperty("criticalPoints").EnumerateArray().ToArray();
    bool all = true; var lines = new List<string>(); var ctrlRows = new List<Dictionary<string, object>>();
    for (int c = 0; c < ctrlSpec.Length; c++)
    {
        var s = ctrlSpec[c]; var r = Res("ctrl", c); var row = rows681.FirstOrDefault(x => x.GetProperty("point").GetString() == s.label); int same = 0;
        if (row.ValueKind != JsonValueKind.Object) { all = false; lines.Add($"{s.label}: not in phase681's output"); continue; }
        bool memOk = row.GetProperty("r").GetString() == mems[s.mi].RName;
        foreach (var blk in row.GetProperty("blocks").EnumerateArray())
        {
            var x = r.B[BlockByName(blk.GetProperty("block").GetString()!)];
            if (x.NonSingular && x.Index == ReadPair(blk.GetProperty("index")) && (x.InK.Pos, x.InK.Neg) == ReadPair(blk.GetProperty("inertiaK0")) && (x.InZ.Pos, x.InZ.Neg) == ReadPair(blk.GetProperty("inertiaOnKernel")) && blk.GetProperty("inertiasCertifiedAtTruePoint").GetBoolean()) same++;
        }
        bool resOk = r.MaxW < new Q(1, 1_000_000_000) && r.MaxOff.IsZero; bool ok = same == 4 && resOk && ctrlNewton[c] && memOk; all &= ok;
        lines.Add($"{s.label} (r = {mems[s.mi].RName}, kappa = {s.kap.ToString("0.#", inv0)}): float Newton converged {ctrlNewton[c]}, exact residual max|G_k| at the polished double point {Sci(r.MaxW)}, blocks agreeing with phase681's certified index and inertias {same} of 4: {string.Join(" ", r.B.Select(y => $"({y.Name}) {Idx(y.Index)}"))}");
        ctrlRows.Add(new Dictionary<string, object> { ["point"] = s.label, ["r"] = mems[s.mi].RName, ["kappa"] = s.kap, ["exactResidualMaxAbsGAtPolishedDoublePoint"] = Sci(r.MaxW), ["blocksAgreeingWithPhase681"] = same, ["indexOfEveryBlock"] = r.B.ToDictionary(y => y.Name, y => (object)Idx(y.Index)) });
    }
    Check("D1-control-two-certified-points-of-phase681", all,
        $"[exact at the polished double point; phase681's statement is certified at the true point] the index, the inertia of K0 and the inertia of the kernel compression of all four blocks, computed by this program's routine at phase681's stored starting guess after a float Newton polish, equal phase681's recorded values: {string.Join("; ", lines)}");
    tablesFull["controlAgainstPhase681"] = ctrlRows; tablesSummary["controlAgainstPhase681"] = ctrlRows;
}

// ================================================================ E: stored on-shell continuation points (float search; exact evaluation at the stored point)
int[] onMinMinority = { 99, 99, 99, 99 }; Q onMaxRes = Q.Zero; int onNonSing = 0, onDefinite = 0, onFloatAgree = 0, onBlocks = 0; var onRows = new List<Dictionary<string, object>>(); var onAt = new string[4];
Q onBound = new Q(1, 1_000_000_000);
for (int i = 0; i < onE.Length; i++)
{
    var e = onE[i]; var r = Res("on", i); if (r.MaxW > onMaxRes) onMaxRes = r.MaxW; if (r.MaxOff > onMaxRes) onMaxRes = r.MaxOff;
    var fl = e.GetProperty("floatIndexPerExplorationBlock").EnumerateArray().Select(ReadPair).ToArray();
    for (int b = 0; b < 4; b++)
    {
        var x = r.B[b]; onBlocks++; if (x.NonSingular) onNonSing++; else continue; if (x.Definite) onDefinite++;
        if (x.Minority < onMinMinority[b]) { onMinMinority[b] = x.Minority; onAt[b] = $"branch {e.GetProperty("branch").GetString()} kappa {e.GetProperty("kappaFloat").GetDouble().ToString("F4", inv0)} index {Idx(x.Index)}"; }
        if (x.Index == fl[Array.IndexOf(explNames, x.Name)]) onFloatAgree++;
    }
    onRows.Add(new Dictionary<string, object>
    {
        ["member"] = e.GetProperty("member").GetString()!, ["branch"] = e.GetProperty("branch").GetString()!, ["positionOnBranch"] = e.GetProperty("positionOnBranch").GetInt32(), ["why"] = e.GetProperty("why").GetString()!, ["kappaFloat"] = e.GetProperty("kappaFloat").GetDouble(), ["kappaExact"] = e.GetProperty("kappa").GetString()!,
        ["exactResidualMaxAbsG"] = Sci(r.MaxW), ["indexOfEveryBlock"] = r.B.ToDictionary(y => y.Name, y => (object)(y.NonSingular ? Idx(y.Index) : "singular: index not defined")), ["smallestMinorityCountOverBlocks"] = r.B.Where(y => y.NonSingular).Select(y => y.Minority).DefaultIfEmpty(-1).Min(),
    });
}
int onDistinct = onE.Select(e => e.GetProperty("kappa").GetString() + "|" + e.GetProperty("T")[0].GetString() + "|" + e.GetProperty("T")[1].GetString()).Distinct().Count();
var regen = doc.GetProperty("onShellRegeneration").EnumerateArray().ToArray(); bool regenOk = regen.All(x => x.GetProperty("reproducedStoredSummary").GetBoolean());
Check("E1-on-shell-sample-exact-at-stored-points", onE.Length > 0 && onMaxRes < onBound && onNonSing == onBlocks && onDefinite == 0 && onFloatAgree == onBlocks && regenOk,
    $"[exact at the stored point, not carried to a true critical point] {onE.Length} stored continuation points ({onDistinct} different) of the member r = 0 on {regen.Length} branches of the float search (each branch re-run reproduced the exploration's stored summary: {regenOk}): exact residual max|G_k| <= {Sci(onMaxRes)} at every point (bound required: 1e-9; these are near-zeros of G, not zeros); {onNonSing} of {onBlocks} block evaluations non-singular; blocks with a definite index: {onDefinite}; exact indices equal to the stored float indices in {onFloatAgree} of {onBlocks}; smallest minority count per block over the sample: {string.Join(", ", blockNames.Select((s, b) => $"({s}) {onMinMinority[b]}"))}");

// ================================================================ F: definite iterates closest to criticality in the float search (exact at the stored point)
int nearDefinite = 0, nearResAgree = 0, nearScaledAgree = 0, nearScaledTotal = 0; var nearRows = new List<Dictionary<string, object>>(); var best = new SortedDictionary<string, (double maxG, double scaled, string kind, double kap)>(StringComparer.Ordinal);
for (int i = 0; i < nearE.Length; i++)
{
    var e = nearE[i]; var r = Res("near", i); int b = BlockByName(e.GetProperty("block").GetString()!); var x = r.B[b]; var want = ReadPair(e.GetProperty("explorationIndex"));
    bool def = x.NonSingular && x.Definite && x.Index == want; if (def) nearDefinite++;
    double mg = Fl.D(r.MaxW), fmg = e.GetProperty("explorationMaxAbsG").GetDouble(); bool ra = Math.Abs(mg - fmg) <= 1e-6 * Math.Abs(fmg); if (ra) nearResAgree++;
    double sc = Math.Sqrt(Fl.D(r.Scaled2)); string kind = e.GetProperty("kind").GetString()!; bool cmp = !kind.StartsWith("penalty", StringComparison.Ordinal); bool sa = true;
    if (cmp) { nearScaledTotal++; double fs = e.GetProperty("explorationScaledResidual").GetDouble(); sa = Math.Abs(sc - fs) <= 1e-6 * Math.Abs(fs); if (sa) nearScaledAgree++; }
    string key = $"r = {e.GetProperty("member").GetString()}, ({x.Name}), index {Idx(want)}";
    if (def && (!best.TryGetValue(key, out var o) || mg < o.maxG)) best[key] = (mg, sc, kind, e.GetProperty("kappaFloat").GetDouble());
    nearRows.Add(new Dictionary<string, object>
    {
        ["member"] = e.GetProperty("member").GetString()!, ["block"] = x.Name, ["pushSignOfTheSearch"] = e.GetProperty("push").GetInt32(), ["kind"] = kind, ["source"] = e.GetProperty("source").GetString()!, ["kappaFloat"] = e.GetProperty("kappaFloat").GetDouble(), ["kappaExact"] = e.GetProperty("kappa").GetString()!,
        ["inertiaK0"] = new[] { x.InK.Pos, x.InK.Neg, x.InK.Zero }, ["inertiaOnKernel"] = new[] { x.InZ.Pos, x.InZ.Neg, x.InZ.Zero }, ["index"] = new[] { x.Index.p, x.Index.n }, ["definiteExactWithStoredSign"] = def,
        ["exactResidualMaxAbsG"] = Sci(r.MaxW), ["exactResidualMaxAbsGAsDouble"] = mg, ["explorationFloatMaxAbsG"] = fmg, ["scaledResidualFromExactSquare"] = sc, ["scaledResidualComparedWithExploration"] = cmp, ["scaledResidualAgrees"] = sa,
        ["indexOfEveryBlock"] = r.B.ToDictionary(y => y.Name, y => (object)(y.NonSingular ? Idx(y.Index) : "singular: index not defined")),
    });
}
var refRes = mems.ToDictionary(mx => mx.RName, mx => kPe.Select(i => Math.Abs(Fl.D(mx.M.C[i]))).Max());
var bestRows = best.Select(kv => new Dictionary<string, object> { ["memberBlockIndex"] = kv.Key, ["smallestExactMaxAbsGWithTheBlockDefinite"] = kv.Value.maxG, ["scaledResidualThere"] = kv.Value.scaled, ["kappaFloat"] = kv.Value.kap, ["foundBy"] = kv.Value.kind }).ToList();
foreach (var kv in best) Console.WriteLine($"   closest definite iterate: {kv.Key}: max|G_k| {kv.Value.maxG.ToString("E4", inv0)} at kappa {kv.Value.kap.ToString("F5", inv0)} ({kv.Value.kind})");
double bestOverall = best.Count > 0 ? best.Values.Min(v => v.maxG) : double.NaN;
Check("F1-near-critical-definite-iterates-exact", nearDefinite == nearE.Length && nearResAgree == nearE.Length && nearScaledAgree == nearScaledTotal && nearE.Length > 0,
    $"[exact at the stored point; the points are iterates of a float search] {nearDefinite} of {nearE.Length} stored iterates have the named block definite with the stored sign (both matrices non-singular); the exact max|G_k| equals the stored float value to 1e-6 relative at {nearResAgree} of {nearE.Length}; the scaled residual sqrt(sum_k |P_kk| G_k^2) agrees for {nearScaledAgree} of {nearScaledTotal} end points of the two descent methods. Smallest exact max|G_k| with a definite block: {bestOverall.ToString("E4", inv0)} (reference: max|G_k| at T = 0 is {string.Join(", ", refRes.Select(kv => $"{kv.Value.ToString("F4", inv0)} for r = {kv.Key}"))}); per member, block and sign: {string.Join("; ", best.Select(kv => $"{kv.Key}: {kv.Value.maxG.ToString("E3", inv0)}"))}. The float searches stalled at these values with the block still definite; whether a zero of G with a definite block exists is not decided by them");

// ================================================================ verdict, output
int passed = checks.Count(c => (bool)c["passed"]), total = checks.Count;
bool anyOnShellDefinite = onDefinite > 0;
string status = passed != total ? "review-required-check-failures"
    : pointsAllFour > 0 ? "off-shell-point-with-all-four-blocks-definite-present-exact-see-verdict"
    : anyOnShellDefinite ? "stored-near-critical-point-with-a-definite-block-present-see-verdict"
    : "off-shell-definite-index-exists-exact-sign-symmetry-proved-no-definite-critical-point-found-by-float-search";
var summ = doc.GetProperty("onShellExplorationSummary");
var verdict = new Dictionary<string, object>
{
    ["statement"] = $"Definite-index configurations exist off-shell [exact]: at {offDefinite} stored rational points (members r = {string.Join(", ", offE.Select(e => e.GetProperty("member").GetString()).Distinct())}) one dilation block has a definite index, and by the sign symmetry [proved] each has a partner of the opposite sign at the opposite constant. So the mass form itself carries no structural floor on the minority count of a single block. No critical point with a definite block was found [float search of the exploration; a lower bound on what exists, not a proof of absence]: the smallest residual max|G_k| reached with a block still definite was {bestOverall.ToString("E3", inv0)} (the value at zero displacement is {refRes.Values.Max().ToString("F2", inv0)}; the searches stalled there), and along {summ.GetProperty("branches").GetInt32()} continuation branches of critical points (member r = 0) the smallest minority count seen was {string.Join(", ", summ.GetProperty("smallestMinorityPerExplorationBlock").EnumerateArray().Select((v, b) => $"{v.GetInt32()} on ({explNames[b]})"))}.",
    ["offShellPointsDefiniteExact"] = offDefinite, ["offShellPointsExamined"] = offE.Length,
    ["pointsWithTwoOrMoreDefiniteBlocks"] = pointsMultiDefinite, ["pointsWithAllFourBlocksDefinite"] = pointsAllFour,
    ["signSymmetryProved"] = checks.Where(c => ((string)c["id"]).StartsWith("C", StringComparison.Ordinal)).All(c => (bool)c["passed"]),
    ["onShellSamplePointsExaminedExactly"] = onE.Length, ["onShellSampleBlocksDefinite"] = onDefinite, ["onShellSampleSmallestMinorityPerBlock"] = blockNames.Select((s, b) => new Dictionary<string, object> { ["block"] = s, ["smallestMinorityCount"] = onMinMinority[b], ["where"] = onAt[b] ?? "" }).ToList(),
    ["smallestExactResidualWithADefiniteBlock"] = bestOverall,
    ["caveats"] = new[]
    {
        "one block at a time: at every listed point the definite index is that of ONE dilation block; the other three blocks at the same point are recorded next to it",
        pointsAllFour > 0 ? "A POINT WITH ALL FOUR BLOCKS DEFINITE IS PRESENT in the list (see the table offShellDefinitePoints); it was not sought" : "no point with all four blocks definite was found; none was sought (the search pushed one block at a time)",
        "dilation sector only: the base-momentum sectors were not examined at any of these points",
        "the off-shell points are not critical points of the action; the filter of phase681 (definite index <=> its criteria I3-I5 jointly) is a statement about linearisations at critical points and is not applied to them",
        "the on-shell statements are float-search results of the exploration (penalty descent, constrained least squares, continuation in the constant along 106 branches, member r = 0 only for the continuation); they bound from below what exists and prove no absence; this program re-evaluates stored points exactly and does not repeat the search",
        "exact at the stored point is not certified at a true critical point: the continuation sample points are near-zeros of G with the exact residual stated, and no interval certificate was attempted",
        "nothing is compared with any measurement; no unit; no statement about any observed particle; no physical claim",
    },
};
var labels = new Dictionary<string, object>
{
    ["proved"] = "identity on every entry of exact tables plus a written argument (STUDY.md section 2)",
    ["exact"] = "integer / rational arithmetic at the stored rational point (every stored double is taken as the rational it is)",
    ["exactAtStoredPoint"] = "exact evaluation at a stored near-zero of G; not carried to a true critical point",
    ["floatSearch"] = "stored exploration data (scratch, floating point); not a result of this program; a lower bound on what exists",
    ["certifiedAtTruePoint"] = "phase681's label for its own points; used here only in the control D1",
};
var inputData = new[]
{
    new Dictionary<string, object> { ["file"] = FilePoints, ["content"] = "points of the x682 float search as exact rationals of the stored doubles (off-shell definite points, definite iterates closest to criticality, regenerated continuation points) with the exploration's own results at them", ["role"] = "the points evaluated; the exploration's results are compared, never trusted" },
    new Dictionary<string, object> { ["file"] = "../phase681_small_constant_critical_point_fluctuation_audit_001/input_starting_guesses_r0.json", ["content"] = "phase681's float starting guesses, member r = 0", ["role"] = "control D1: first guess at kappa = 1 (point r0-k1-00)" },
    new Dictionary<string, object> { ["file"] = "../phase681_small_constant_critical_point_fluctuation_audit_001/input_starting_guesses_family.json", ["content"] = "phase681's float starting guesses, other members", ["role"] = "control D1: first guess of r = 2 at kappa = 0 (point r2-k0-00)" },
    new Dictionary<string, object> { ["file"] = "../phase681_small_constant_critical_point_fluctuation_audit_001/output/small_constant_critical_point_fluctuation_audit.json", ["content"] = "phase681's recorded output", ["role"] = "control D1: its certified index and inertias at the two points" },
};
var exploration = new Dictionary<string, object>
{
    ["label"] = "STORED EXPLORATION DATA [float search]; not re-run and not checked by this program beyond the re-evaluated sample",
    ["continuationSummary"] = JsonSerializer.Deserialize<Dictionary<string, object>>(summ.GetRawText())!,
    ["continuationBranchesRegeneratedForTheSample"] = regen.Select(x => JsonSerializer.Deserialize<Dictionary<string, object>>(x.GetRawText())!).ToList(),
    ["penaltyDescentAndConstrainedLeastSquares"] = "per member, block and sign the searches stall away from criticality; the definite iterates with the smallest residual are the table nearCriticalDefiniteIterates (re-evaluated exactly); for r = 3, block (p,P-), no definite iterate survived the residual penalty (exploration log log_b1_r3_b1_p.txt)",
};
tablesFull["offShellDefinitePoints"] = offRows; tablesSummary["offShellDefinitePoints"] = offRows;
tablesFull["nearCriticalDefiniteIterates"] = nearRows; tablesSummary["closestDefiniteIteratePerMemberBlockSign"] = bestRows; tablesFull["closestDefiniteIteratePerMemberBlockSign"] = bestRows;
tablesFull["onShellContinuationSample"] = onRows;
foreach (var t in new[] { tablesFull, tablesSummary }) { t["verdict"] = verdict; t["labels"] = labels; t["inputData"] = inputData; t["storedExplorationData"] = exploration; t["referenceResidualAtZeroDisplacement"] = refRes; }
Dictionary<string, object> Doc(Dictionary<string, object> tables) => new()
{
    ["phaseId"] = "phase682-off-shell-definite-index-and-criticality-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = checks, ["tables"] = tables,
    ["scope"] = "OUR analysis of one family of symmetric matrices (the mass form of the linearised first-order action on the dilation blocks) at points of the stable subspace that are in general NOT critical points, of an exact sign symmetry of that family, and an exact re-evaluation of stored points of a float search for critical points; one fixed homogeneous background (total space of Lorentzian metrics over flat four-space, tautological metric, fibre parameter 1/2, signature (7,7)), operator family (1 + r Omega^) E3A; pure mathematics of the stated setting; no measured value, no unit, nothing validated as a property of any observed particle",
};
Directory.CreateDirectory(outDir);
var jo = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "off_shell_definite_index_and_criticality_audit.json"), JsonSerializer.Serialize(Doc(tablesFull), jo));
File.WriteAllText(Path.Combine(outDir, "off_shell_definite_index_and_criticality_audit_summary.json"), JsonSerializer.Serialize(Doc(tablesSummary), jo));
Console.WriteLine($"elapsed: {clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB; worker threads at most {Report.Threads}");
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
return 0;

/// <summary>Exact data of one block at one rational point.</summary>
public sealed class BlockRes
{
    public string Name = ""; public int Size, Rank, KerDim; public bool Sym, DetK, DetZ; public (int Pos, int Neg, int Zero) InK, InZ; public BigInteger[,]? K; public BigInteger Den;
    /// <summary>K0 on the block and its compression to the kernel of P A_I are both non-singular: exact inertia without a
    /// zero count, confirmed by a non-zero determinant modulo a prime.</summary>
    public bool NonSingular => Sym && InK.Zero == 0 && InZ.Zero == 0 && InK.Pos + InK.Neg == Size && InZ.Pos + InZ.Neg == KerDim && DetK && DetZ;
    public (int p, int n) Index => (InK.Pos - InZ.Pos, InK.Neg - InZ.Neg);
    public bool Definite => Index.p + Index.n == Rank && (Index.p == 0 || Index.n == 0);
    public int Minority => Math.Min(Index.p, Index.n);
}
/// <summary>One point: the four blocks, optionally the mirrored point, the exact residual of the critical-point equations.</summary>
public sealed class PRes
{
    public BlockRes[] B = Array.Empty<BlockRes>(); public BlockRes[]? Mb; public bool MirrorEntries; public Q MaxW, MaxOff, Scaled2, MirrorMaxW;
}
