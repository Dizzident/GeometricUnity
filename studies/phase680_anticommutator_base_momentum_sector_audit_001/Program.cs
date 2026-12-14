// Phase680 - the base-momentum sector of the fluctuations around TRUE certified critical points of the first-order
// action for the anticommutator-type operator family (1 + r Omega^) E3A, on the literal background in the adopted
// signature. OUR analysis of linear algebra on one fixed homogeneous background. Exact arithmetic only in every verdict
// (integers, rationals, exact kernels, exact inertia certificates); ranks modulo a prime are labelled; floating point
// only proposes (Newton starting points, congruence matrices). No measured value, no unit, no comparison with observation.
//
// Optional argument (diagnostics only, nothing is recorded): "S" or "T" to run one side only.
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P665;
using P666;
using P671;
using P672;
using P679;
using P680;
using MV = System.Collections.Generic.Dictionary<int, P665.Q>;

ThreadPool.SetMinThreads(Report.Threads, Report.Threads); ThreadPool.SetMaxThreads(Report.Threads, Report.Threads);
if (OperatingSystem.IsLinux()) { try { Process.GetCurrentProcess().ProcessorAffinity = (IntPtr)0xF; } catch (Exception) { } }
var rep = new Report();
string only = args.FirstOrDefault() ?? ""; bool full = only.Length == 0;
string? studyDir = AppContext.BaseDirectory;
while (studyDir != null && !File.Exists(Path.Combine(studyDir, "Phase680AnticommutatorBaseMomentumSectorAudit.csproj"))) studyDir = Path.GetDirectoryName(studyDir.TrimEnd(Path.DirectorySeparatorChar));
if (studyDir == null) throw new InvalidOperationException("study directory not found from " + AppContext.BaseDirectory);
string outDir = Path.Combine(studyDir, "output");
void Log(string s) => Console.WriteLine($"  .. {s} ({rep.Clock.Elapsed.TotalSeconds:F1}s; {Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024)} MiB)");
string Sci(Q q) => P679.Parts.Sci(q);
string J<T>(IEnumerable<T> xs) => string.Join(",", xs);
const int QBITS = 30;
Console.WriteLine("phase680: adopted signature (7,7), fibre parameter 1/2, L = n_E = 1; at most 4 worker threads; input data: input_starting_guess_m100.json (one Newton starting guess)");

// ================================================================ A: tables and certified critical points
var ctx = new Ctx(Log); int n = ctx.N; var inv = ctx.Inv;
int[] kPe = Enumerable.Range(0, n).Where(i => inv.InK(i) && inv.PPar[i] == 0).ToArray();
var seedDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(studyDir, "input_starting_guess_m100.json"))).RootElement;
int[] inW = seedDoc.GetProperty("stableCoordinates").EnumerateArray().Select(e => e.GetInt32()).ToArray(); double[] guessM = seedDoc.GetProperty("startingGuess").EnumerateArray().Select(e => e.GetDouble()).ToArray();
var mem0 = new P679.Member(ctx, Q.Zero); var mem2 = new P679.Member(ctx, (Q)2); var memH = new P679.Member(ctx, Q.F(1, 2)); var mems = new[] { mem0, mem2, memH };
var red0 = new Reduced(ctx, mem0.G, kPe); var red2 = new Reduced(ctx, mem2.G, kPe); var redH = new Reduced(ctx, memH.G, kPe);
var box0 = Tail.Check(red0.W.C, red0.W.M, red0.W.Qd, Q.F(607, 8), true); var box2 = Tail.Check(red2.W.C, red2.W.M, red2.W.Qd, Q.F(679, 4), true); var boxH = Tail.Check(redH.W.C, redH.W.M, redH.W.Qd, Q.F(679, 8), true);
var bgs = new List<Bg>();
{
    var t = red0.Perturbative(100); var pc = t == null ? null : red0.Point(100, t);
    var b = new Bg { Label = "X100", Mi = 0, Pc = pc, BranchTied = Points.InBox(pc, box0, 59), Branch = "perturbative: inside the box of uniqueness (kappa >= 607/8)" }; Points.Finish(ctx, mem0, red0, b, QBITS); bgs.Add(b);
    var ch = new Chain { Name = "X(r=0) on [20, 76.375]", Red = red0 }; double[] bounds = { 20, 24, 40, 60, 76.375 }; var seeds = new Dictionary<double, double[]>();
    var t0 = red0.Perturbative(120); double kCur = 120; var tCur = t0;
    if (tCur != null) foreach (double tg in bounds.OrderByDescending(v => v)) { var got = red0.Follow(tCur, kCur, new[] { tg }, 0.5, out _); if (!got.TryGetValue(tg, out var tt)) break; seeds[tg] = tt; tCur = tt; kCur = tg; }
    var chunks = ChainRunner.Plan(ch, bounds, seeds); ChainRunner.Run(chunks); ch.CheckJunctions();
    var cov = ch.Covers((Q)20, Fl.Exact(76.375)); var p76 = ch.PointOn(76); var p20 = ch.PointOn(20);
    var b20 = new Bg { Label = "X20", Mi = 0, Pc = p20, BranchTied = cov.ok && ch.OneCurve && ch.RadiiOk && Points.InBox(p76, box0, 59), Branch = $"perturbative: own certified chain of {ch.Iv.Count} interval certificates covering [20, 76.375] ({ch.Junctions} junctions: {ch.Direct} direct, {ch.Bridged} bridged, {ch.Failed} not shown), its point at kappa = 76 inside the box of uniqueness" }; Points.Finish(ctx, mem0, red0, b20, QBITS); bgs.Add(b20);
    var pcm = inW.SequenceEqual(kPe) ? red0.Point(100, guessM) : null;
    var bm = new Bg { Label = "M100", Mi = 0, Pc = pcm, BranchTied = pcm != null && pc != null && Chain.Disjoint(pcm, pc), Branch = "non-perturbative: certified ball disjoint from that of X100 at the same kappa" }; Points.Finish(ctx, mem0, red0, bm, QBITS); bgs.Add(bm);
    var t2 = red2.Perturbative(400); var pc2 = t2 == null ? null : red2.Point(400, t2);
    var b2 = new Bg { Label = "T400", Mi = 1, Pc = pc2, BranchTied = Points.InBox(pc2, box2, 59), Branch = "perturbative: inside the box of uniqueness (kappa >= 679/4)" }; Points.Finish(ctx, mem2, red2, b2, QBITS); bgs.Add(b2);
    var tH = redH.Perturbative(100); var pcH = tH == null ? null : redH.Point(100, tH);
    var bH = new Bg { Label = "H100", Mi = 2, Pc = pcH, BranchTied = Points.InBox(pcH, boxH, 59), Branch = "perturbative: inside the box of uniqueness (kappa >= 679/8)" }; Points.Finish(ctx, memH, redH, bH, QBITS); bgs.Add(bH);
}
bool ptsOk = bgs.All(b => b.Certified && b.BranchTied && b.HInvertible) && box0.SelfMap && box0.Contraction && box2.SelfMap && box2.Contraction && boxH.SelfMap && boxH.Contraction;
rep.Check("A1-certified-critical-points-of-the-action", ptsOk,
    $"Tables of phase679 (linked code: 216 invariants, members r = 0, r = 2 and r = 1/2, gradient G = c + D T + N(T)/3 + kappa T on the 59 stable coordinates = the class (k, P-even)); boxes of uniqueness re-checked here (r = 0: kappa >= 607/8, r = 2: kappa >= 679/4, r = 1/2: kappa >= 679/8; self-map and contraction: {box0.SelfMap && box0.Contraction}, {box2.SelfMap && box2.Contraction}, {boxH.SelfMap && boxH.Contraction}). " + string.Join(" || ", bgs.Select(b => $"{b.Label} [{b.Branch}: {b.BranchTied}]: {b.Detail}")) + ". All later 'at the true point' statements use |T* - T~| <= the stated bound");
rep.Table("backgrounds", bgs.Select(b => new Dictionary<string, object> { ["label"] = b.Label, ["r"] = b.R.ToString(), ["kappa"] = b.Kappa.ToString(), ["branch"] = b.Branch, ["certifiedWeightedRadius"] = Sci(b.RhoS), ["boundTrueMinusWorkingCentre"] = Sci(b.WMax), ["workingCentreFractionalBits"] = b.QBits, ["hessianOnInvariantsInvertibleAtTruePoint"] = b.HInvertible, ["coordinateNorm"] = b.Pc?.NormT ?? double.NaN }).ToList(), true);
Log("critical points done");

// ================================================================ frames, transport, invariants in both frames
var gdS = new GeoData("S", new[] { 1, -1, -1, -1 }, Q.F(1, 2)); var gdT = new GeoData("T", new[] { -1, -1, -1, 1 }, Q.F(1, 2));
var forms216S = Enumerable.Range(0, n).Select(i => ctx.SA.Forms[i]).ToList();
var fp = new P667.Fp(P667.Fp.P2); ulong iota = ModM.SqrtMinusOne(fp);
var blockOrder = new (int sec, string name)[] { (3, "p,P-"), (2, "p,P+"), (0, "k,P+"), (1, "k,P-") };
int SectorOf216(int i) => (inv.InK(i) ? 0 : 2) + inv.PPar[i];
var expectT0 = new Dictionary<string, int[][]> { ["S"] = new[] { new[] { 474, 470 }, new[] { 518, 518 }, new[] { 506, 502 }, new[] { 458, 458 } }, ["T"] = new[] { new[] { 488, 456 }, new[] { 532, 504 }, new[] { 520, 488 }, new[] { 472, 444 } } };
var sideRows = new List<Dictionary<string, object>>(); var bgRows = new List<Dictionary<string, object>>(); var structRows = new List<Dictionary<string, object>>(); var pencilRows = new List<Dictionary<string, object>>();
int definiteSectors = 0, certifiedSectors = 0, totalSectors = 0, mixedIndex = 0, singularCompression = 0, neutralIndex = 0; bool anyFiniteSingular = false;

foreach (string sideName in new[] { "S", "T" })
{
    if (!full && !only.Contains(sideName)) continue;
    var gd = sideName == "S" ? gdS : gdT; Transport? tr = sideName == "T" ? new Transport(gdS, gdT, new Frame(gdT.G)) : null;
    var sd = new Side(gd, tr?.OmegaSign ?? 1); string tag = "side" + sideName; var st = sd.St;
    int[] secDim = sd.SecSize;
    rep.Check($"S0-stabiliser-invariant-basis-{tag}", sd.N == 3904 && st.Failures == 0 && st.UpperBound == sd.N && sd.NotInvariant == 0 && secDim.SequenceEqual(new[] { 944, 1036, 1008, 916 }) && gd.Consistent && gd.GramDiagonal && (sideName != "S" || gd.SameAs(ctx.Geo)),
        $"side {sideName} (eta = ({J(gd.Eta)}), ray along the base axis 3 of norm {gd.G[3]}: xi {(gd.G[3] > 0 ? "> 0, stabiliser so(3)" : "< 0, stabiliser so(1,2)")}), Clifford sign +1, Gram ({J(gd.G)}): {sd.N} stabiliser invariants (linked phase667 construction; modular upper bound {st.UpperBound}, failures {st.Failures}), re-verified exactly in this frame under K_01, K_02, K_12 ({sd.NotInvariant} exceptions); candidate sectors (Clifford part k/p, spatial class b): {J(secDim)}; geometry tables torsion-free and metric: {gd.Consistent}" + (sideName == "S" ? $"; identical to phase671's linked geometry entry by entry: {gd.SameAs(ctx.Geo)}" : ""));
    // ---- the invariants and the critical points in this frame
    List<MV[]> forms216; string transportNote = "frame of phase671 (no transport)"; bool transportOk = true;
    if (tr != null)
    {
        var arr = new MV[n][]; Parallel.For(0, n, Report.PO, i => arr[i] = tr.Apply(forms216S[i])); forms216 = arr.ToList();
        transportOk = tr.Isometry && tr.NoIsotropyPart && Math.Abs(tr.OmegaSign) == 1;
        transportNote = $"transport from the frame of phase671 by the exchange of the base axes 0 and 3 (conjugation by a permutation matrix): maps m to m without isotropy part: {tr.NoIsotropyPart}; isometry of the two Gram forms: {tr.Isometry}; frame vectors e_i, S_ij, I are permuted up to sign, the three traceless diagonals are mixed by a rational 3 x 3 block; the volume element Omega of the reference frame is mapped to ({tr.OmegaSign}) x the top monomial of this frame, and the Omega^ part of every operator on this side is built with that sign (the member r is defined with the reference Omega)";
    }
    else forms216 = forms216S;
    var w216 = new VSet(forms216, gd.G);
    int notInv216 = 0; { var aps = sd.Mech.RhoK.Select(o => new Applier(o)).ToArray(); Parallel.For(0, n, Report.PO, () => new Scratch(), (i, _, s) => { foreach (var ap in aps) { var (ix, _) = ap.Apply(s, w216.Idx[i], w216.Low[i]); if (ix.Length != 0) Interlocked.Increment(ref notInv216); } return s; }, _ => { }); }
    var tab = new InvTab(kPe.Select(i => forms216[i]).ToList()); BigInteger ltab = BigInteger.One; foreach (var s in tab.Scale) ltab = Ar.Lcm(ltab, s);
    var absW = tab.Scale.Select(s => (Int128)(ltab / s)).ToArray();
    var rnd = new Random(680); var tcRand = new Q[n]; var cRand = new long[59]; for (int m = 0; m < 59; m++) { cRand[m] = rnd.Next(-3, 4); tcRand[kPe[m]] = (Q)cRand[m]; }
    Int128[] Coef(IEnumerable<BigInteger> nums) => nums.Select((c, m) => (Int128)(c * (ltab / tab.Scale[m]))).ToArray();
    var coefAll = new List<Int128[]> { Coef(cRand.Select(c => (BigInteger)c)) }; coefAll.AddRange(bgs.Select(b => Coef(b.TrNum)));
    // ---- B: validation on the 216 invariants (zero base momentum)
    {
        var zero = new int[n]; var loc = Enumerable.Range(0, n).ToArray(); var sz = new[] { n };
        var hA = new HessForms(sd.F, tab, false, w216, zero, loc, sz, coefAll.ToArray(), absW); var hW = new HessForms(sd.F, tab, true, w216, zero, loc, sz, coefAll.ToArray(), absW, sd.OmegaSign);
        Q Sc(int i, int j) => new Q(w216.Scale[i] * w216.Scale[j], 1);
        Q HessAt(int ci, Q r, int i, int j, BigInteger den2) => (new Q((BigInteger)hA.Acc[ci][0][(long)i * n + j], 36 * ltab * den2) + r * new Q((BigInteger)hW.Acc[ci][0][(long)i * n + j], 36 * ltab * den2 * sd.Mech.Root)) / Sc(i, j);
        var bad = new List<string>(); bool okB = true;
        foreach (var mm in mems) { var pdn = Mx.Mul(ctx.P, mm.G.DQuad(tcRand)); int b0 = 0, nz = 0; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { var mine = HessAt(0, mm.R, i, j, 1); if (mine != pdn[i, j] * 3) b0++; if (!mine.IsZero) nz++; } okB &= b0 == 0 && nz > 0; bad.Add($"r = {mm.R}: form of dN(T) against 3 P dG_quad(T) of phase679's tables at a random integer T in the stable subspace: {b0} mismatches on 216 x 216 entries ({nz} non-zero)"); }
        var fm = new (BigInteger[,] m, BigInteger d)[2][];
        for (int p = 0; p < 2; p++) { var aps = sd.Appliers(p); fm[p] = aps.Select(ap => { var m = w216.Form(ap, sd.Pn, out var d); return (m, d); }).ToArray(); }
        var gm = w216.Form(Side.One(sd.Mech.Id), sd.Pn, out var dg);
        Q At(int p, int o, int i, int j) => new Q(fm[p][o].m[i, j], fm[p][o].d) / Sc(i, j);
        int badG = 0, badNu = 0, badK = 0, badI = 0, badD = 0;
        var pa0 = Mx.Mul(ctx.P, mem0.AI); var pd0 = Mx.Mul(ctx.P, mem0.D); var pa2 = Mx.Mul(ctx.P, mem2.AI); var pd2 = Mx.Mul(ctx.P, mem2.D);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                if (new Q(gm[i, j], dg) / Sc(i, j) != ctx.P[i, j]) badG++;
                for (int p = 0; p < 2; p++) { if (At(p, 0, i, j) * 4 != At(p, 1, i, j)) badNu++; if (!fm[p][4].m[i, j].IsZero) badK++; }
                if (At(0, 1, i, j) != pa0[i, j] || At(0, 1, i, j) + At(1, 1, i, j) * 2 != pa2[i, j]) badI++;
                if (At(0, 3, i, j) != pd0[i, j] || At(0, 3, i, j) + At(1, 3, i, j) * 2 != pd2[i, j]) badD++;
            }
        okB &= badG == 0 && badNu == 0 && badK == 0 && badI == 0 && badD == 0 && notInv216 == 0 && transportOk;
        rep.Check($"B1-full-space-operators-reproduce-phase679-on-the-216-invariants-{tag}", okB,
            $"side {sideName}: the 216 invariants in this frame: {transportNote}; all six isotropy generators of this frame annihilate every one of them ({notInv216} exceptions). My operators act on the FULL space (table calculus of phase672 for the symbols and the connection; own routine for the second variation of the cubic, (dN(T) t)_j = -2 sum g^a g^b (Gam T_a t_b - Gam t_b T_a + T_a t_b Gam - t_b T_a Gam + T_a Gam t_b - t_b Gam T_a), Gam = (1 + r Omega^) G_jab). Restricted to the 216 and compared entry by entry with phase679's tables (which were built by a different route: bilinear tables and the pairing-gradient): pairing = P: {badG} mismatches; form of sigma_r(tr) = P A_I for r = 0 and r = 2: {badI}; form of C = sum_m sigma_r(theta^m) rho(Lambda(e_m)) = P D for r = 0 and r = 2: {badD}; {string.Join("; ", bad)}. Zero base momentum inside the reduction: form of A_nu = (1/4) form of A_I on the invariants (both parts): {badNu} mismatches; C_K vanishes there: {badK} non-zero entries. So on the invariants s~ A_nu + sig~ A_I + K0 is phase679's dilation pencil with sig~ + s~/4 in place of sig~");
        // dilation pencil from my own forms, at the working centres
        {
            var jobs = new List<(Bg b, int bi)>(); foreach (var b in bgs.Where(b => b.Label == "X100" || b.Label == "T400")) for (int bi = 0; bi < 4; bi++) jobs.Add((b, bi));
            var res = new PencilBlock[jobs.Count];
            Parallel.For(0, jobs.Count, Report.PO, t =>
            {
                var (b, bi) = jobs[t]; int ci = 1 + bgs.IndexOf(b); var ix = Enumerable.Range(0, n).Where(i => SectorOf216(i) == blockOrder[bi].sec).ToArray(); int m = ix.Length;
                var pa = new Q[m, m]; var k0 = new Q[m, m]; var ek = new Q[m, m]; BigInteger two = BigInteger.One << b.QBits;
                for (int u = 0; u < m; u++) for (int v = 0; v < m; v++)
                    {
                        int i = ix[u], j = ix[v]; Q ai = At(0, 1, i, j) + b.R * At(1, 1, i, j); Q c = At(0, 3, i, j) + b.R * At(1, 3, i, j);
                        pa[u, v] = ai; k0[u, v] = c + ai * Q.F(1, 2) + b.Kappa * ctx.P[i, j] + HessAt(ci, b.R, i, j, two) * Q.F(1, 3); ek[u, v] = Q.Zero;
                    }
                res[t] = Pencil.Analyse(blockOrder[bi].name, pa, k0, ek, false);
            });
            bool okP = true; var lines = new List<string>();
            foreach (var b in bgs.Where(b => b.Label == "X100" || b.Label == "T400"))
            {
                var bl = Enumerable.Range(0, jobs.Count).Where(t => jobs[t].b == b).Select(t => res[t]).ToArray();
                int[][] expIdx = b.Label == "X100" ? new[] { new[] { 8, 18 }, new[] { 22, 6 }, new[] { 6, 24 }, new[] { 28, 8 } } : new[] { new[] { 13, 13 }, new[] { 14, 14 }, new[] { 15, 15 }, new[] { 18, 18 } };
                int neg = bl.Sum(x => x.Neg), pos = bl.Sum(x => x.Pos), nr = bl.Sum(x => x.NonReal), ex = bl.Sum(x => x.Exponents);
                bool o = bl.Select(x => x.Size).SequenceEqual(new[] { 45, 49, 59, 63 }) && ex == 120 && bl.All(x => x.Even) && (b.Label == "X100" ? neg == 60 && pos == 0 : pos == 60 && neg == 0) && nr == 0 && Enumerable.Range(0, 4).All(t => bl[t].KreinPos == expIdx[t][0] && bl[t].KreinNeg == expIdx[t][1]);
                okP &= o; lines.Add($"{b.Label}: " + string.Join("; ", bl.Select(x => $"block ({x.Label}) size {x.Size}: {x.Exponents} exponents, z {x.Neg} negative / {x.Pos} positive / {x.NonReal} non-real, index ({x.KreinPos},{x.KreinNeg})")) + $"; total {ex} exponents");
                pencilRows.Add(new() { ["background"] = b.Label, ["blocks"] = bl.Select(x => new Dictionary<string, object> { ["block"] = x.Label, ["size"] = x.Size, ["exponents"] = x.Exponents, ["negativeZ"] = x.Neg, ["positiveZ"] = x.Pos, ["nonRealZ"] = x.NonReal, ["index"] = new[] { x.KreinPos, x.KreinNeg } }).ToList() });
            }
            rep.Check($"B2-dilation-pencil-of-phase679-reproduced-from-the-full-space-forms-{tag}", okP,
                $"side {sideName}, zero base momentum, pencil sig~ P A_I + K0 with K0 = form of (C + A_I/2 + kappa + dN(T~)/3) assembled from MY full-space forms on the 216 at the working centres T~ (exact at T~; linked phase679 polynomial and Sturm routine): " + string.Join(" | ", lines) + ". Expected from phase679: 120 exponents in blocks 45, 49, 59, 63; X(100): 60 negative z, index (8,18), (22,6), (6,24), (28,8); r = 2 at kappa = 400: 60 positive z, index (13,13), (14,14), (15,15), (18,18)");
        }
        Log($"{tag}: validation on the 216 done");
    }
    // ---- C: forms of the reduced operator on V^stab
    sd.BuildSymbolForms(); Log($"{tag}: symbol forms built");
    var allF = new[] { sd.G }.Concat(sd.SymForms[0]).Concat(sd.SymForms[1]).ToArray();
    bool gSym = true; for (int s = 0; s < 4; s++) { var g = sd.G.B[s]; for (int i = 0; i < secDim[s]; i++) for (int j = 0; j < i; j++) if (g[i, j] != g[j, i]) gSym = false; }
    var (alNu, alI, shiftOk, shiftCnt) = An.Shifts(sd);
    var hessA = new HessForms(sd.F, tab, false, sd.W, st.Sector, st.Local, secDim, coefAll.ToArray(), absW); Log($"{tag}: second variation, part E3A ({hessA.Combos} monomial triples)");
    var hessW = new HessForms(sd.F, tab, true, sd.W, st.Sector, st.Local, secDim, coefAll.ToArray(), absW, sd.OmegaSign); Log($"{tag}: second variation, Omega part ({hessW.Combos} monomial triples)");
    long hSymBad = 0, hParMix = 0, hT3Bad = 0, hNon = 0;
    for (int s = 0; s < 4; s++)
    {
        int ns = secDim[s]; var gl = sd.SecIdx[s];
        foreach (var h in new[] { hessA, hessW }) for (int ci = 0; ci < coefAll.Count; ci++) { var a = h.Acc[ci][s]; for (int i = 0; i < ns; i++) for (int j = 0; j < i; j++) if (a[(long)i * ns + j] != a[(long)j * ns + i]) hSymBad++; }
        var x = hessA.Acc[1][s]; for (int i = 0; i < ns; i++) for (int j = 0; j < ns; j++) { if (x[(long)i * ns + j] == 0) continue; hNon++; if (st.Par[gl[i]] != st.Par[gl[j]]) hParMix++; if (st.T3[gl[i]] != st.T3[gl[j]]) hT3Bad++; }
    }
    bool formsOk = allF.All(f => f.Cross == 0 && f.ParBad == 0 && f.T3Bad == 0) && gSym && hessA.Cross == 0 && hessW.Cross == 0 && hSymBad == 0 && hT3Bad == 0 && hParMix > 0;
    rep.Check($"C1-closure-and-sector-structure-at-the-true-background-{tag}", formsOk,
        $"side {sideName}. Forms on the {sd.N} stabiliser invariants: pairing G symmetric: {gSym}; for both parts of the symbol (E3A and the Omega^ part) the forms of A_nu = sigma(nu), A_I = sigma(tr), B = sigma(theta^3), C, C_K: entries coupling different candidate sectors: {allF.Sum(f => f.Cross)}; violations of the Clifford-parity rule (G even, the others odd): {allF.Sum(f => f.ParBad)}; of the index-3 parity rule (only B flips it): {allF.Sum(f => f.T3Bad)}. Second variation of the cubic, form of dN(b_m) for EACH of the 59 invariants spanning the stable subspace, both parts (so for every T in that subspace and every r): entries coupling different candidate sectors: {hessA.Cross} + {hessW.Cross} = 0 means the four sectors (k,0), (k,1), (p,0), (p,1) of dimensions {J(secDim)} STAY CLOSED at every critical point of the stable subspace [proved for the listed forms]; all accumulated forms symmetric ({hSymBad} violations); index-3 parity preserved by the algebraic part ({hT3Bad} violations at X100). NEW relative to phases 667/672: the algebraic part no longer respects the Clifford parity: at X100, {hParMix} of its {hNon} non-zero entries couple even to odd degree (T* has components of even Clifford degree); the sectors do not split further, but the block structure (parity-diagonal algebraic part, parity-flipping first-order part) of the earlier cases is lost");
    rep.Check($"C2-unitary-shift-{tag}", shiftOk && alNu == (Q)4 && alI == (Q)(-2),
        $"side {sideName}: (C + C_K) - (C + C_K)^t = al_nu A_nu + al_I A_I solved from two entries and verified on all {shiftCnt} entries of the four sectors for BOTH parts of the symbol (hence for every r): {shiftOk}, al_nu = {alNu}, al_I = {alI}; shifted exponents s~ = s + {alNu / 2}, sig~ = sig + ({alI / 2}). The form of the algebraic part G (kappa + dN(T)/3) is symmetric (C1), so the non-unimodular weight enters this sector only through these two shifts; at the shifted exponents A_nu, A_I, B are antisymmetric and C_s + G (kappa + dN/3) =: K0 symmetric: the pencil s~ A_nu + sig~ A_I + i omega B + K0 is Hermitian for imaginary s~, sig~ and real omega");
    // ---- D: structure per member
    var structs = new Dictionary<string, SecStruct[]>(); bool structOk = true; var dLines = new List<string>();
    foreach (var r in new[] { Q.Zero, (Q)2, Q.F(1, 2) })
    {
        var arr = new SecStruct[4]; for (int s = 0; s < 4; s++) arr[s] = An.Structure(sd, s, r, alNu, alI); structs[r.ToString()] = arr;
        // generic rank of s A_nu + i omega B modulo p (top-degree part) at one rational point
        var topRank = new int[4];
        Parallel.For(0, 4, Report.PO, s =>
        {
            var x = arr[s]; int ns = x.Dim; ulong ca = fp.Mul(fp.Of(Q.F(3, 7)), fp.Inv(fp.Of(x.AnuDen))), cb = fp.Mul(fp.Mul(fp.Of(Q.F(5, 3)), iota), fp.Inv(fp.Of(x.BDen)));
            var m = new ulong[ns][]; for (int i = 0; i < ns; i++) { var row = new ulong[ns]; for (int j = 0; j < ns; j++) row[j] = fp.Red(fp.Mul(ca, fp.Of(x.Anu[i, j])) + fp.Mul(cb, fp.Of(x.Bm[i, j]))); m[i] = row; }
            topRank[s] = fp.Rank(m, ns);
        });
        bool ok = arr.All(x => x.Exact && x.AntiOk && x.CsSym) && arr.Select(x => x.NLead).SequenceEqual(new[] { 498, 580, 566, 492 }) && arr.All(x => x.BZero && x.CsZero && x.AIZero);
        structOk &= ok;
        dLines.Add($"r = {r}: " + string.Join("; ", arr.Select((x, s) => $"{An.SecNames[s]} dim {x.Dim} (even {x.NE}, odd {x.NO}): rank A_nu = {x.RankEO} + {x.RankOE} = {x.NLead} exact ({x.Exact}; verified integer kernels {x.KerE} + {x.KerO}, largest entry {x.ZMaxAbs}); compressions to ker A_nu: B {(x.BZero ? "0" : x.BNon + " non-zero")}, C_s {(x.CsZero ? "0" : x.CsNon + " non-zero")}, A_I {(x.AIZero ? "0" : x.AINon + " non-zero")}; rank of s A_nu + i omega B modulo p at (s, omega) = (3/7, 5/3): {topRank[s]}")) + $"; N = {J(arr.Select(x => x.NLead))}, total {arr.Sum(x => x.NLead)}");
        foreach (var x in arr) structRows.Add(new() { ["side"] = sideName, ["r"] = r.ToString(), ["sector"] = An.SecNames[x.S], ["dimension"] = x.Dim, ["exponents"] = x.NLead, ["algebraicPart"] = x.Dim - x.NLead, ["kernelEven"] = x.KerE, ["kernelOdd"] = x.KerO, ["compressionBZero"] = x.BZero, ["compressionCsZero"] = x.CsZero, ["compressionTraceSymbolZero"] = x.AIZero, ["rankTopDegreePartModP"] = topRank[x.S] });
        Log($"{tag}: structure r = {r} done");
    }
    rep.Check($"D1-leading-matrix-kernel-and-compressions-{tag}", structOk,
        $"side {sideName}. The leading matrix A_nu, the matrices A_I, B and C_s do not depend on the background T* (only the algebraic part does). " + string.Join(" || ", dLines) + ". Hence for all three members the compression of s~ A_nu + sig~ A_I + i omega B + K0 to ker A_nu equals the compression of the algebraic part G (kappa + dN(T*)/3) alone, for all (s~, sig~, omega): wherever that compression is non-singular (E-checks) the system has index one, exactly N exponents per sector, and the coefficient of s~^N in the determinant is a non-zero CONSTANT, independent of omega: no finite singular point. [exact; the rank of the top-degree part is modular, a lower bound that meets the upper bound N]");
    // ---- E: T = 0 control and the backgrounds
    var jobsE = new List<(string kind, string label, int s, BigInteger[,] k, BigInteger[]? d, SecStruct? z)>();
    var regRank = new Dictionary<(string, int), int>();
    {
        var arr = structs["0"];
        for (int s = 0; s < 4; s++)
        {
            var x = arr[s]; int ns = x.Dim; var g = sd.G.B[s]; BigInteger den = Ar.Lcm(x.CsDen, sd.G.Den); var k = new BigInteger[ns, ns]; BigInteger fc = den / x.CsDen, fg = 100 * (den / sd.G.Den);
            for (int i = 0; i < ns; i++) for (int j = 0; j < ns; j++) k[i, j] = fc * x.Cs[i, j] + fg * g[i, j];
            jobsE.Add(("K0", "T=0", s, k, null, null)); jobsE.Add(("Kzz", "T=0", s, An.Compress(x, k), null, null));
        }
    }
    var eBound = new Dictionary<(string, int), Q>(); var bits = new Dictionary<(string, string, int), long>();
    foreach (var b in bgs)
    {
        int ci = 1 + bgs.IndexOf(b); var arr = structs[b.R.ToString()]; BigInteger two = BigInteger.One << b.QBits; long root = sd.Mech.Root;
        for (int s = 0; s < 4; s++)
        {
            var x = arr[s]; int ns = x.Dim; var g = sd.G.B[s]; var ha = hessA.Acc[ci][s]; var hw = hessW.Acc[ci][s]; var aa = hessA.Abs[s]; var aw = hessW.Abs[s];
            BigInteger dH = 3 * 36 * ltab * two, dW = dH * root * b.R.D;
            BigInteger den = Ar.Lcm(Ar.Lcm(x.CsDen, sd.G.Den * b.Kappa.D), b.R.IsZero ? dH : dW);
            BigInteger fc = den / x.CsDen, fg = b.Kappa.N * (den / (sd.G.Den * b.Kappa.D)), fa = den / dH, fw = b.R.IsZero ? BigInteger.Zero : b.R.N * (den / dW);
            var k = new BigInteger[ns, ns]; Q maxRel = Q.Zero; var dB = new BigInteger[ns]; Q eUnit = b.WMax * new Q(den, 108 * ltab);
            for (int i = 0; i < ns; i++)
            {
                BigInteger ra = BigInteger.Zero, rw = BigInteger.Zero;
                for (int j = 0; j < ns; j++)
                {
                    long p = (long)i * ns + j; var v = fc * x.Cs[i, j] + fg * g[i, j] + fa * (BigInteger)ha[p]; if (!fw.IsZero) v += fw * (BigInteger)hw[p];
                    k[i, j] = v; ra += (BigInteger)aa[p]; rw += (BigInteger)aw[p];
                }
                Q row = (new Q(ra, 1) + Ar.Abs(b.R) * new Q(rw, root)) * eUnit; dB[i] = BigInteger.Divide(row.N, row.D) + 1;
                if (!k[i, i].IsZero) { var rel = new Q(dB[i], BigInteger.Abs(k[i, i])); if (rel > maxRel) maxRel = rel; }
            }
            eBound[(b.Label, s)] = maxRel;
            jobsE.Add(("K0", b.Label, s, k, dB, null));
            var kz = An.Compress(x, k); jobsE.Add(("Kzz", b.Label, s, kz, dB, x));
            bits[("K0", b.Label, s)] = An.Bits(k); bits[("Kzz", b.Label, s)] = An.Bits(kz);
            // regularity of the full pencil modulo p at one rational point (at the working centre)
            {
                ulong ca = fp.Mul(fp.Of(Q.F(3, 7)), fp.Inv(fp.Of(x.AnuDen))), cai = fp.Mul(fp.Of(Q.F(2, 5)), fp.Inv(fp.Of(x.AIDen))), cb = fp.Mul(fp.Mul(fp.Of(Q.F(5, 3)), iota), fp.Inv(fp.Of(x.BDen))), ck = fp.Inv(fp.Of(den));
                var m = new ulong[ns][]; Parallel.For(0, ns, Report.PO, i => { var row = new ulong[ns]; for (int j = 0; j < ns; j++) row[j] = fp.Red(fp.Red(fp.Mul(ca, fp.Of(x.Anu[i, j])) + fp.Mul(cai, fp.Of(x.AI[i, j]))) + fp.Red(fp.Mul(cb, fp.Of(x.Bm[i, j])) + fp.Mul(ck, fp.Of(k[i, j])))); m[i] = row; });
                regRank[(b.Label, s)] = fp.Rank(m, ns);
            }
        }
        Log($"{tag}: matrices of {b.Label} assembled (bits K0 {Enumerable.Range(0, 4).Max(s => bits[("K0", b.Label, s)])}, compression {Enumerable.Range(0, 4).Max(s => bits[("Kzz", b.Label, s)])})");
    }
    var certs = new An.CertPair[jobsE.Count];
    Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(Enumerable.Range(0, jobsE.Count).OrderByDescending(t => jobsE[t].k.GetLength(0)).ToList(), System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), Report.PO, t =>
    {
        var jb = jobsE[t]; certs[t] = An.InertiaBetween(jb.k, jb.d, jb.z);
    });
    Log($"{tag}: {jobsE.Count} certificate pairs done");
    An.CertPair Get(string kind, string label, int s) => certs[jobsE.FindIndex(jb => jb.kind == kind && jb.label == label && jb.s == s)];
    {
        var c0 = Enumerable.Range(0, 4).Select(s => Get("K0", "T=0", s)).ToArray(); var z0 = Enumerable.Range(0, 4).Select(s => Get("Kzz", "T=0", s)).ToArray(); var arr = structs["0"];
        for (int s = 0; s < 4; s++) bgRows.Add(new() { ["side"] = sideName, ["background"] = "zero displacement (control)", ["r"] = "0", ["kappa"] = "100", ["sector"] = An.SecNames[s], ["dimension"] = arr[s].Dim, ["exponents"] = arr[s].NLead, ["inertiaK0"] = new[] { c0[s].Pos, c0[s].Neg }, ["inertiaK0Certified"] = c0[s].Ok, ["inertiaOnKernelOfLeadingMatrix"] = new[] { z0[s].Pos, z0[s].Neg }, ["inertiaOnKernelCertified"] = z0[s].Ok, ["indexOfDynamicalPart"] = new[] { c0[s].Pos - z0[s].Pos, c0[s].Neg - z0[s].Neg }, ["oscillatoryPairsLowerBound"] = Math.Abs(c0[s].Pos - z0[s].Pos - c0[s].Neg + z0[s].Neg) / 2 });
        bool ok = c0.All(c => c.Ok) && z0.All(c => c.Ok) && Enumerable.Range(0, 4).All(s => c0[s].Pos == expectT0[sideName][s][0] && c0[s].Neg == expectT0[sideName][s][1]) && arr.Select(x => x.NLead).SequenceEqual(new[] { 498, 580, 566, 492 }) && arr.All(x => x.BZero && x.CsZero && x.AIZero);
        rep.Check($"C3-control-at-zero-displacement-reproduces-phase672-{tag}", ok,
            $"side {sideName}, r = 0, algebraic part kappa alone (the commutator-type member at zero displacement of phase672 is conjugate to this operator): N = {J(arr.Select(x => x.NLead))} = {arr.Sum(x => x.NLead)} (phase672: 498 + 580 + 566 + 492 = 2136); compressions of B, C_s, A_I to ker A_nu vanish: {arr.All(x => x.BZero && x.CsZero && x.AIZero)}; exact inertia of K0 = C_s + 100 G per sector: {string.Join(" ", c0.Select((c, s) => $"{An.SecNames[s]} {c}"))}; phase672's values for its pairing (which is minus mine on the two p-sectors), translated: {string.Join(" ", expectT0[sideName].Select(v => $"({v[0]},{v[1]})"))}. Not in phase672: inertia on ker A_nu {string.Join(" ", z0.Select(c => c.ToString()))}, index of the dynamical part {string.Join(" ", Enumerable.Range(0, 4).Select(s => $"({c0[s].Pos - z0[s].Pos},{c0[s].Neg - z0[s].Neg})"))}. The tables of the symbol and of the connection are phase672's linked ones; what this checks is my assembly (forms, shifts, C_s, kernels, pairing)");
    }
    bool eOk = true; var eLines = new List<string>();
    foreach (var b in bgs)
    {
        var arr = structs[b.R.ToString()]; var parts = new List<string>();
        for (int s = 0; s < 4; s++)
        {
            var ck = Get("K0", b.Label, s); var cz = Get("Kzz", b.Label, s); var x = arr[s]; int reg = regRank[(b.Label, s)];
            totalSectors++; bool cert = ck.Ok && cz.Ok; if (cert) certifiedSectors++; else eOk = false;
            bool definite = ck.Ok && (ck.Pos == 0 || ck.Neg == 0); if (definite) definiteSectors++;
            bool nonSing = cz.Ok && cz.Pos + cz.Neg == x.Z.Count; if (!nonSing) { singularCompression++; }
            int kp = ck.Pos - cz.Pos, kn = ck.Neg - cz.Neg; bool mixed = cert && kp > 0 && kn > 0; if (mixed) mixedIndex++; int oscLow = cert ? Math.Abs(kp - kn) / 2 : 0; if (cert && kp == kn) neutralIndex++;
            if (reg != x.Dim) eOk = false;
            parts.Add($"{An.SecNames[s]}: K0 {ck}, on ker A_nu {cz} (kernel dimension {x.Z.Count}: non-singular {nonSing}), index of the dynamical part ({kp},{kn}) [at least {oscLow} oscillatory pairs], pencil rank modulo p at one rational point {reg} of {x.Dim}");
            bgRows.Add(new() { ["side"] = sideName, ["background"] = b.Label, ["r"] = b.R.ToString(), ["kappa"] = b.Kappa.ToString(), ["sector"] = An.SecNames[s], ["dimension"] = x.Dim, ["exponents"] = x.NLead,
                ["inertiaK0"] = new[] { ck.Pos, ck.Neg }, ["inertiaK0Certified"] = ck.Ok, ["inertiaOnKernelOfLeadingMatrix"] = new[] { cz.Pos, cz.Neg }, ["inertiaOnKernelCertified"] = cz.Ok, ["compressionNonSingularAtTruePoint"] = nonSing,
                ["indexOfDynamicalPart"] = new[] { kp, kn }, ["massFormDefinite"] = definite, ["indexMixed"] = mixed, ["oscillatoryPairsLowerBound"] = oscLow, ["largestRelativeDiagonalPerturbation"] = Sci(eBound[(b.Label, s)]), ["certificateBits"] = new[] { ck.TBits, cz.TBits }, ["pencilFullRankModP"] = reg == x.Dim });
        }
        eLines.Add($"{b.Label} (r = {b.R}, kappa = {b.Kappa}): " + string.Join("; ", parts));
    }
    rep.Check($"E1-mass-form-and-index-at-the-true-critical-points-{tag}", eOk,
        $"side {sideName}. K0 = C_s + G (kappa + dN(T)/3) per sector. Exact at the working centre T~ ({QBITS} fractional bits); carried to the TRUE critical point T*: entrywise |K0(T*) - K0(T~)|_ij <= E_ij := (bound on |T* - T~|) x (sum_m |form of dN(b_m)|_ij)/3, exact; with the diagonal matrix D of the row sums of E, K0(T~) - D <= K0(T*) <= K0(T~) + D in the Loewner order (x^t Delta x <= sum_ij |Delta_ij| (x_i^2 + x_j^2)/2) and, on the kernel basis Z, Z^t K0(T~) Z - Z^t D Z <= Z^t K0(T*) Z <= Z^t K0(T~) Z + Z^t D Z; both ends have the SAME exact inertia (integer congruence certificates of phase667's linked routine), hence so has the matrix at T* (monotonicity of eigenvalues). Index of the dynamical part := inertia(K0) - inertia(K0 on ker A_nu) = inertia of the Schur complement S (K0 on the kernel is non-singular), the form of the reduced pencil s~ A' + S on the N dynamical directions (A' antisymmetric, non-singular). -A'^-1 S is skew for S; real pairs and complex quadruples of exponents span S-neutral spaces, so the number of purely imaginary (oscillatory) pairs is at least |p - q|/2 [proved], and all exponents oscillatory, semisimple and of one flux sign (readings I3-I5) would force S definite: a MIXED index means the sector fails I3-I5 [proved]. " + string.Join(" || ", eLines));
    sideRows.Add(new() { ["side"] = sideName, ["invariants"] = sd.N, ["sectors"] = secDim, ["shiftNu"] = alNu.ToString(), ["shiftTrace"] = alI.ToString(), ["parityMixingEntriesOfAlgebraicPartAtX100"] = hParMix, ["nonZeroEntriesOfSecondVariationAtX100"] = hNon });
    GC.Collect();
}
anyFiniteSingular = singularCompression > 0;

// ================================================================ verdict and records
bool Ok(string prefix) => rep.Checks.Where(c => ((string)c["checkId"]).StartsWith(prefix)).All(c => (bool)c["passed"]);
if (full)
{
    bool noSing = singularCompression == 0 && certifiedSectors == totalSectors;
    rep.Check("F1-verdict", Ok("A") && Ok("B") && Ok("C") && Ok("D") && Ok("E") && Ok("S"),
        $"(a) FINITE SINGULAR POINT: {(noSing ? "NO" : "NOT DECIDED EVERYWHERE")}. At {totalSectors - singularCompression} of the {totalSectors} sector-backgrounds treated (5 backgrounds x 4 sectors x 2 sides) the compression of the algebraic part to ker A_nu is certified non-singular at the TRUE critical point, and the compressions of B, A_I and C_s vanish exactly: index one, N = 498 + 580 + 566 + 492 = 2136 exponents per side for r = 0, 1/2 and 2, the coefficient of s~^N is a non-zero constant, independent of omega; xi = 0 is a regular singular point, infinity an irregular one. Since there is no finite singular point, the question of its invariance does not arise; the absence itself is invariant (the index and the vanishing of the leading coefficient are unchanged by regular changes of variables). (b) THE BASE MOMENTUM DROPS OUT [proved by the formulation]: the coefficients of the reduced operator depend on the group element only through p = kA and the ray gauge leaves the single invariant xi; every k != 0 gives the same ordinary differential-algebraic system. (c) SECTORS WITH A DEFINITE MASS FORM: {definiteSectors} of {totalSectors}; index of the dynamical part mixed in {mixedIndex} of {totalSectors} (all certified at the true point: {certifiedSectors}); a mixed index excludes the readings I3-I5 together [proved], so NO sector passes the pre-fixed criteria, for any r, kappa, side treated (Clifford sign +1 only). (d) NEW: the reduction at a TRUE critical point with a non-scalar algebraic part; the four sectors stay closed for every T in the stable subspace and every r, while the Clifford-parity grading of the algebraic part is lost; the unitary shifts (4, -2), the leading matrix rank and the vanishing compressions do not depend on r; the index of the dynamical part is exactly neutral (N/2, N/2) in {neutralIndex} of the {totalSectors} sector-backgrounds: in ALL sectors at the perturbative points of r = 0 and r = 1/2 on both sides (as at the zero-displacement control), and only in some sectors at the non-perturbative point and for r = 2; where it is not neutral a certified minimum number of oscillatory exponent pairs exists (table massFormPerBackground). (e) OUT OF REACH / NOT DONE: the exponents themselves (2136 per side; only inertias), sectors with little-group spin, unitary sectors with determinant momentum, the connection problem between the two ends, the Clifford sign -1. Nothing here is compared with any measurement");
}
rep.Table("sides", sideRows, true); rep.Table("structurePerMember", structRows, true); rep.Table("massFormPerBackground", bgRows, true); rep.Table("dilationPencilFromFullSpaceForms", pencilRows, true);
rep.Table("verdict", new Dictionary<string, object>
{
    ["finiteSingularPoint"] = anyFiniteSingular ? "REOPENED: a compression is singular or uncertified, see massFormPerBackground" : "no (index one, leading coefficient independent of omega) at every background, sector and side treated",
    ["baseMomentumDropsOut"] = "yes, by the formulation (affine transitivity on non-zero covectors); the reduced system depends on xi only",
    ["sectorsWithDefiniteMassForm"] = definiteSectors, ["sectorBackgroundsTreated"] = totalSectors, ["sectorBackgroundsCertifiedAtTruePoint"] = certifiedSectors, ["sectorBackgroundsWithMixedIndex"] = mixedIndex, ["sectorBackgroundsWithNeutralIndex"] = neutralIndex,
    ["notDone"] = new[] { "the exponents at xi -> 0 themselves (characteristic polynomials of degree about 500 per sector)", "little-group spin; unitary sectors with determinant momentum; the connection problem", "Clifford sign -1 (phase672: it exchanges the sides for the commutator-type member at zero displacement; not recomputed here)", "further non-perturbative critical points; r = 1/2 and r = 2 at other values of kappa", "an explanation of the exactly neutral index at the perturbative points of r = 0 and r = 1/2 (certified, not derived)" },
}, true);
rep.Table("inputData", new Dictionary<string, object> { ["file"] = "input_starting_guess_m100.json", ["content"] = "one floating-point Newton starting guess (59 coordinates, kappa = 100, member r = 0) copied from phase679's input file, with its coordinate list", ["role"] = "starting guess only; the point is re-certified by an exact point certificate" }, true);
rep.Table("method", new Dictionary<string, object> { ["threads"] = Report.Threads, ["workingCentreFractionalBits"] = QBITS, ["prime"] = P667.Fp.P2.ToString(), ["linked"] = "phase665 rationals; phase666 exact linear algebra, polynomials, report class; phase667 stabiliser invariants, modular arithmetic, exact kernels, inertia certificates; phase671 geometry, reference algebra, invariant basis, certifier; phase672 operator tables, general-signature geometry, stabiliser sector; phase679 tables of the members, reduced systems, chains, dilation pencil" }, true);

int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
string status = passed == total
    ? (definiteSectors == 0 && !anyFiniteSingular && certifiedSectors == totalSectors
        ? "anticommutator-base-momentum-sector-audit-complete-no-finite-singular-point-no-definite-sector-index-mixed-everywhere"
        : "anticommutator-base-momentum-sector-audit-complete-see-verdict-table")
    : "review-required-check-failures";
if (!full) status = "partial-diagnostic-run-not-recorded";
Dictionary<string, object> Doc(Dictionary<string, object> tables) => new()
{
    ["phaseId"] = "phase680-anticommutator-base-momentum-sector-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = tables,
    ["scope"] = "OUR analysis of the linearisation of one first-order action around certified critical points, restricted to modes with base momentum and trivial little-group representation, on one fixed homogeneous background (total space of Lorentzian metrics over flat four-space, tautological metric, fibre parameter 1/2, signature (7,7)), for the operator family (1 + r Omega^) E3A; pure mathematics of the stated setting; no measured value, no unit, nothing validated as a property of any observed particle",
};
if (full)
{
    Directory.CreateDirectory(outDir);
    var jo = new JsonSerializerOptions { WriteIndented = true };
    File.WriteAllText(Path.Combine(outDir, "anticommutator_base_momentum_sector_audit.json"), JsonSerializer.Serialize(Doc(rep.Tables), jo));
    File.WriteAllText(Path.Combine(outDir, "anticommutator_base_momentum_sector_audit_summary.json"), JsonSerializer.Serialize(Doc(rep.SummaryTables), jo));
}
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB; worker threads at most {Report.Threads}");
return 0;
