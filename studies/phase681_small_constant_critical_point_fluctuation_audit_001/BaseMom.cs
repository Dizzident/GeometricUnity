using System.Numerics;
using P665;
using P666;
using P671;
using P672;
using P679;
using P680;

namespace P681;

using MV = Dictionary<int, Q>;

public sealed class SecRow
{
    public string Side = "", Point = "", Sector = "", R = "", Kappa = ""; public int S, Dim, N, Kz;
    public An.CertPair? K0, Kzz; public bool NonSingular, Regular; public int IdxPos, IdxNeg; public bool Certified, IndexDefinite, IndexMixed, MassDefinite;
    public int GPos, GNeg; public bool GOk; public string RelPert = ""; public int IdxPosLow, IdxNegLow; public bool BoundsOk;
    /// <summary>Certified at the true point without closure of the sandwich: by monotonicity of eigenvalues the index (if it exists) has at least IdxPosLow positive and IdxNegLow negative directions.</summary>
    public bool MixedByBounds => BoundsOk && IdxPosLow > 0 && IdxNegLow > 0;
    public bool FailsCertified => (Certified && IndexMixed) || MixedByBounds;
    public bool InertiaEqualsPairing => Certified && K0!.Pos == GPos && K0.Neg == GNeg;
    // floating point, side note
    public int ExpN, ExpImag, ExpReal, ExpComplex; public bool ExpDone, ExpConverged; public double ExpTraceDefect, ExpMaxAbs, ExpMinAbs, ExpMaxRealPart; public string FailedCriterion = "";
    public double LambdaMaxFloat = double.NaN; public bool LambdaDone;
}

public sealed class ZeroThr
{
    public string Side = "", R = "", Sector = ""; public Q RQ; public int S; public bool Converged; public double LambdaMaxFloat, SpectralRadiusFloat; public int RealPairs;
    public string CertBelow = ""; public bool CertBelowTried, CertBelowOk; public string CertInertia = "";
}

public sealed class BMResult
{
    public List<SecRow> Rows = new(); public List<ZeroThr> Thr = new(); public List<string> Notes = new(); public List<Bg> Bgs = new();
    public bool BasisOk = true, ValidOk = true, FormsOk = true, ShiftOk = true, StructOk = true, ControlOk = true, PairingInertiaOk = true; public List<string> BasisLines = new(), ValidLines = new(), FormLines = new(), StructLines = new(), ControlLines = new(), PairLines = new();
}

/// <summary>The base-momentum reduction of phase680 (its linked classes) at selected certified critical points, with
/// floating-point exponents as a labelled side note and the comparison with the pairing's inertia.</summary>
public static class BaseMom
{
    static readonly Dictionary<string, int[][]> ExpectT0 = new() { ["S"] = new[] { new[] { 474, 470 }, new[] { 518, 518 }, new[] { 506, 502 }, new[] { 458, 458 } }, ["T"] = new[] { new[] { 488, 456 }, new[] { 532, 504 }, new[] { 520, 488 }, new[] { 472, 444 } } };

    public static BMResult Run(Ctx ctx, int[] kPe, MemX[] mems, List<CP> sel, Q[] thrMembers, int qbits, bool floatExponents, int lambdaPoints, Action<string> log)
    {
        int n = ctx.N; var res = new BMResult();
        var bgs = sel.Select(p => { var b = new Bg { Label = p.Label, Mi = p.Mem.Index, Pc = p.Pc }; Points.Finish(ctx, p.Mem.M, p.Mem.Red, b, qbits); return b; }).ToList(); res.Bgs = bgs;
        bool needW = bgs.Any(b => !b.R.IsZero);
        var gdS = new GeoData("S", new[] { 1, -1, -1, -1 }, Q.F(1, 2)); var gdT = new GeoData("T", new[] { -1, -1, -1, 1 }, Q.F(1, 2));
        var forms216S = Enumerable.Range(0, n).Select(i => ctx.SA.Forms[i]).ToList();
        var fp = new P667.Fp(P667.Fp.P2); ulong iota = ModM.SqrtMinusOne(fp);
        foreach (string sideName in new[] { "S", "T" })
        {
            var gd = sideName == "S" ? gdS : gdT; Transport? tr = sideName == "T" ? new Transport(gdS, gdT, new Frame(gdT.G)) : null;
            var sd = new Side(gd, tr?.OmegaSign ?? 1); string tag = "side " + sideName; var st = sd.St; int[] secDim = sd.SecSize;
            bool basis = sd.N == 3904 && st.Failures == 0 && st.UpperBound == sd.N && sd.NotInvariant == 0 && secDim.SequenceEqual(new[] { 944, 1036, 1008, 916 }) && gd.Consistent && gd.GramDiagonal && (sideName != "S" || gd.SameAs(ctx.Geo));
            res.BasisOk &= basis; res.BasisLines.Add($"{tag}: {sd.N} stabiliser invariants, sectors {string.Join(",", secDim)}, frame consistent: {basis}");
            List<MV[]> forms216; bool transportOk = true;
            if (tr != null) { var arr = new MV[n][]; Parallel.For(0, n, Report.PO, i => arr[i] = tr.Apply(forms216S[i])); forms216 = arr.ToList(); transportOk = tr.Isometry && tr.NoIsotropyPart && Math.Abs(tr.OmegaSign) == 1; }
            else forms216 = forms216S;
            var w216 = new VSet(forms216, gd.G);
            var tab = new InvTab(kPe.Select(i => forms216[i]).ToList()); BigInteger ltab = BigInteger.One; foreach (var s in tab.Scale) ltab = Ar.Lcm(ltab, s);
            var absW = tab.Scale.Select(s => (Int128)(ltab / s)).ToArray();
            Int128[] Coef(IEnumerable<BigInteger> nums) => nums.Select((c, m) => (Int128)(c * (ltab / tab.Scale[m]))).ToArray();
            var coefAll = bgs.Select(b => Coef(b.TrNum)).ToArray();
            // ---- validation on the 216 invariants at the working centres of the selected points
            {
                var zero = new int[n]; var loc = Enumerable.Range(0, n).ToArray(); var sz = new[] { n };
                var hA = new HessForms(sd.F, tab, false, w216, zero, loc, sz, coefAll, absW); var hW = needW ? new HessForms(sd.F, tab, true, w216, zero, loc, sz, coefAll, absW, sd.OmegaSign) : null;
                var gm = w216.Form(Side.One(sd.Mech.Id), sd.Pn, out var dg); int badG = 0;
                Q Sc(int i, int j) => new Q(w216.Scale[i] * w216.Scale[j], 1);
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (new Q(gm[i, j], dg) / Sc(i, j) != ctx.P[i, j]) badG++;
                bool ok = badG == 0 && transportOk; var lines = new List<string>();
                for (int ci = 0; ci < bgs.Count; ci++)
                {
                    var b = bgs[ci]; var mm = mems[b.Mi].M; BigInteger two = BigInteger.One << b.QBits; var pdn = Mx.Mul(ctx.P, mm.G.DQuad(b.Tr)); int bad = 0, nz = 0;
                    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
                        {
                            Q mine = new Q((BigInteger)hA.Acc[ci][0][(long)i * n + j], 36 * ltab * two); if (hW != null && !b.R.IsZero) mine += b.R * new Q((BigInteger)hW.Acc[ci][0][(long)i * n + j], 36 * ltab * two * sd.Mech.Root);
                            mine = mine / Sc(i, j); if (mine != pdn[i, j] * 3) bad++; if (!mine.IsZero) nz++;
                        }
                    ok &= bad == 0 && nz > 0; lines.Add($"{b.Label}: {bad} mismatches ({nz} non-zero entries)");
                }
                res.ValidOk &= ok; res.ValidLines.Add($"{tag}: pairing against P: {badG} mismatches; transport {(tr == null ? "not needed" : transportOk.ToString())}; form of dN(T~) from the full-space routine against 3 P dG_quad(T~) of phase679's tables at the working centres: {string.Join("; ", lines)}");
            }
            sd.BuildSymbolForms(); log($"{tag}: symbol forms built");
            var allF = new[] { sd.G }.Concat(sd.SymForms[0]).Concat(sd.SymForms[1]).ToArray();
            bool gSym = true; for (int s = 0; s < 4; s++) { var g = sd.G.B[s]; for (int i = 0; i < secDim[s]; i++) for (int j = 0; j < i; j++) if (g[i, j] != g[j, i]) gSym = false; }
            var (alNu, alI, shiftOk, _) = An.Shifts(sd); res.ShiftOk &= shiftOk && alNu == (Q)4 && alI == (Q)(-2);
            HessForms? hessA = null, hessW = null;
            if (bgs.Count > 0)
            {
                hessA = new HessForms(sd.F, tab, false, sd.W, st.Sector, st.Local, secDim, coefAll, absW); log($"{tag}: second variation, part E3A ({hessA.Combos} monomial triples)");
                if (needW) { hessW = new HessForms(sd.F, tab, true, sd.W, st.Sector, st.Local, secDim, coefAll, absW, sd.OmegaSign); log($"{tag}: second variation, Omega part"); }
            }
            long hSymBad = 0;
            for (int s = 0; s < 4; s++)
            {
                int ns = secDim[s];
                foreach (var h in new[] { hessA, hessW }) { if (h == null) continue; for (int ci = 0; ci < coefAll.Length; ci++) { var a = h.Acc[ci][s]; for (int i = 0; i < ns; i++) for (int j = 0; j < i; j++) if (a[(long)i * ns + j] != a[(long)j * ns + i]) hSymBad++; } }
            }
            bool formsOk = allF.All(f => f.Cross == 0 && f.ParBad == 0 && f.T3Bad == 0) && gSym && (hessA?.Cross ?? 0) == 0 && (hessW?.Cross ?? 0) == 0 && hSymBad == 0;
            res.FormsOk &= formsOk; res.FormLines.Add($"{tag}: entries coupling different sectors: symbol-type forms {allF.Sum(f => f.Cross)}, second variation {(hessA?.Cross ?? 0) + (hessW?.Cross ?? 0)}; parity-rule violations {allF.Sum(f => f.ParBad)}; asymmetric entries of the accumulated second variation {hSymBad}; pairing symmetric {gSym}; shifts al_nu = {alNu}, al_I = {alI} ({shiftOk})");
            // ---- structure per member needed
            var structs = new Dictionary<string, SecStruct[]>();
            foreach (var r in new[] { Q.Zero }.Concat(bgs.Select(b => b.R)).Distinct())
            {
                var arr = new SecStruct[4]; for (int s = 0; s < 4; s++) arr[s] = An.Structure(sd, s, r, alNu, alI); structs[r.ToString()] = arr;
                bool ok = arr.All(x => x.Exact && x.AntiOk && x.CsSym) && arr.Select(x => x.NLead).SequenceEqual(new[] { 498, 580, 566, 492 }) && arr.All(x => x.BZero && x.CsZero && x.AIZero);
                res.StructOk &= ok; res.StructLines.Add($"{tag}, r = {r}: N = {string.Join(",", arr.Select(x => x.NLead))}, kernels {string.Join(",", arr.Select(x => x.Z.Count))}, compressions of B, C_s, A_I to ker A_nu vanish: {arr.All(x => x.BZero && x.CsZero && x.AIZero)}");
                log($"{tag}: structure r = {r} done");
            }
            // ---- certificate jobs
            var jobs = new List<(string kind, string label, int s, BigInteger[,] k, BigInteger[]? d, SecStruct? z)>();
            var kMat = new Dictionary<(string, int), (BigInteger[,] k, BigInteger den, BigInteger[,] kz)>(); var regRank = new Dictionary<(string, int), int>(); var eBound = new Dictionary<(string, int), Q>();
            {
                var arr = structs["0"];
                for (int s = 0; s < 4; s++)
                {
                    var x = arr[s]; int ns = x.Dim; var g = sd.G.B[s]; BigInteger den = Ar.Lcm(x.CsDen, sd.G.Den); var k = new BigInteger[ns, ns]; BigInteger fc = den / x.CsDen, fg = 100 * (den / sd.G.Den); var gb = new BigInteger[ns, ns];
                    for (int i = 0; i < ns; i++) for (int j = 0; j < ns; j++) { k[i, j] = fc * x.Cs[i, j] + fg * g[i, j]; gb[i, j] = g[i, j]; }
                    jobs.Add(("K0", "T=0", s, k, null, null)); jobs.Add(("G", "pairing", s, gb, null, null));
                }
            }
            foreach (var b in bgs)
            {
                int ci = bgs.IndexOf(b); var arr = structs[b.R.ToString()]; BigInteger two = BigInteger.One << b.QBits; long root = sd.Mech.Root;
                for (int s = 0; s < 4; s++)
                {
                    var x = arr[s]; int ns = x.Dim; var g = sd.G.B[s]; var ha = hessA!.Acc[ci][s]; var hw = hessW?.Acc[ci][s]; var aa = hessA.Abs[s]; var aw = hessW?.Abs[s];
                    BigInteger dH = 3 * 36 * ltab * two, dW = dH * root * b.R.D;
                    BigInteger den = Ar.Lcm(Ar.Lcm(x.CsDen, sd.G.Den * b.Kappa.D), b.R.IsZero ? dH : dW);
                    BigInteger fc = den / x.CsDen, fg = b.Kappa.N * (den / (sd.G.Den * b.Kappa.D)), fa = den / dH, fw = b.R.IsZero ? BigInteger.Zero : b.R.N * (den / dW);
                    var k = new BigInteger[ns, ns]; Q maxRel = Q.Zero; var dB = new BigInteger[ns]; Q eUnit = b.WMax * new Q(den, 108 * ltab);
                    for (int i = 0; i < ns; i++)
                    {
                        BigInteger ra = BigInteger.Zero, rw = BigInteger.Zero;
                        for (int j = 0; j < ns; j++)
                        {
                            long p = (long)i * ns + j; var v = fc * x.Cs[i, j] + fg * g[i, j] + fa * (BigInteger)ha[p]; if (!fw.IsZero) v += fw * (BigInteger)hw![p];
                            k[i, j] = v; ra += (BigInteger)aa[p]; if (aw != null) rw += (BigInteger)aw[p];
                        }
                        Q row = (new Q(ra, 1) + Ar.Abs(b.R) * new Q(rw, root)) * eUnit; dB[i] = BigInteger.Divide(row.N, row.D) + 1;
                        if (!k[i, i].IsZero) { var rel = new Q(dB[i], BigInteger.Abs(k[i, i])); if (rel > maxRel) maxRel = rel; }
                    }
                    eBound[(b.Label, s)] = maxRel; var kz = An.Compress(x, k);
                    jobs.Add(("K0", b.Label, s, k, dB, null)); jobs.Add(("Kzz", b.Label, s, kz, dB, x)); kMat[(b.Label, s)] = (k, den, kz);
                    {
                        ulong ca = fp.Mul(fp.Of(Q.F(3, 7)), fp.Inv(fp.Of(x.AnuDen))), cai = fp.Mul(fp.Of(Q.F(2, 5)), fp.Inv(fp.Of(x.AIDen))), cb = fp.Mul(fp.Mul(fp.Of(Q.F(5, 3)), iota), fp.Inv(fp.Of(x.BDen))), ck = fp.Inv(fp.Of(den));
                        var m = new ulong[ns][]; Parallel.For(0, ns, Report.PO, i => { var row = new ulong[ns]; for (int j = 0; j < ns; j++) row[j] = fp.Red(fp.Red(fp.Mul(ca, fp.Of(x.Anu[i, j])) + fp.Mul(cai, fp.Of(x.AI[i, j]))) + fp.Red(fp.Mul(cb, fp.Of(x.Bm[i, j])) + fp.Mul(ck, fp.Of(k[i, j])))); m[i] = row; });
                        regRank[(b.Label, s)] = fp.Rank(m, ns);
                    }
                }
                log($"{tag}: matrices of {b.Label} assembled");
            }
            // ---- floating-point side notes, prepared as jobs of the same parallel loop (never nested)
            var rows = new Dictionary<(string, int), SecRow>();
            foreach (var b in bgs) for (int s = 0; s < 4; s++) rows[(b.Label, s)] = new SecRow { Side = sideName, Point = b.Label, Sector = An.SecNames[s], S = s, R = b.R.ToString(), Kappa = b.Kappa.ToString() };
            var zthr = new List<ZeroThr>(); foreach (var r in thrMembers) for (int s = 0; s < 4; s++) zthr.Add(new ZeroThr { Side = sideName, R = r.ToString(), RQ = r, Sector = An.SecNames[s], S = s });
            var work = new List<(int weight, Action act)>(); var certs = new An.CertPair[jobs.Count];
            for (int t = 0; t < jobs.Count; t++) { int tt = t; work.Add((jobs[t].k.GetLength(0) * (jobs[t].d == null ? 1 : 2), () => certs[tt] = An.InertiaBetween(jobs[tt].k, jobs[tt].d, jobs[tt].z))); }
            if (floatExponents) foreach (var b in bgs) for (int s = 0; s < 4; s++) { var bb = b; int ss = s; work.Add((1200, () => { var x = structs[bb.R.ToString()][ss]; var (k, den, kz) = kMat[(bb.Label, ss)]; FloatExponents(rows[(bb.Label, ss)], x, k, den, kz); })); }
            for (int bi = 0; bi < Math.Min(lambdaPoints, bgs.Count); bi++) for (int s = 0; s < 4; s++) { var bb = bgs[bi]; int ss = s; work.Add((2500, () => { var (k, den, _) = kMat[(bb.Label, ss)]; FloatLambdaMax(rows[(bb.Label, ss)], k, den, sd.G.B[ss], sd.G.Den, bb.Kappa); })); }
            foreach (var z in zthr) { var zz = z; work.Add((600, () => { var cs = sd.Cs(zz.S, zz.RQ, alNu, alI, out var cden); FloatZeroThreshold(zz, sd, zz.S, cs, cden); })); }
            var order = work.OrderByDescending(w => w.weight).Select(w => w.act).ToList();
            Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(order, System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), Report.PO, a => a());
            log($"{tag}: {jobs.Count} certificate jobs and {work.Count - jobs.Count} floating-point side jobs done");
            An.CertPair Get(string kind, string label, int s) => certs[jobs.FindIndex(jb => jb.kind == kind && jb.label == label && jb.s == s)];
            // ---- certified lower bounds of the zero-displacement thresholds: an inertia that differs from the pairing's just below the floating-point value
            {
                var lows = new List<(ZeroThr z, BigInteger[,] k, Q kap)>();
                foreach (var z in zthr)
                {
                    if (!z.Converged || !(z.LambdaMaxFloat > 0) || !double.IsFinite(z.LambdaMaxFloat)) continue;
                    Q kap = new Q((BigInteger)Math.Floor(z.LambdaMaxFloat * 0.995 * 1024), 1024); var cs = sd.Cs(z.S, z.RQ, alNu, alI, out var cden); int ns = secDim[z.S]; var g = sd.G.B[z.S];
                    BigInteger den = Ar.Lcm(cden, sd.G.Den * kap.D); BigInteger fc = den / cden, fg = kap.N * (den / (sd.G.Den * kap.D)); var k = new BigInteger[ns, ns];
                    for (int i = 0; i < ns; i++) for (int j = 0; j < ns; j++) k[i, j] = fc * cs[i, j] + fg * g[i, j];
                    lows.Add((z, k, kap));
                }
                var lc = new An.CertPair[lows.Count];
                Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(Enumerable.Range(0, lows.Count).ToList(), System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), Report.PO, t => lc[t] = An.InertiaBetween(lows[t].k, null, null));
                for (int t = 0; t < lows.Count; t++)
                {
                    var z = lows[t].z; var gI = Get("G", "pairing", z.S); z.CertBelowTried = true; z.CertBelow = lows[t].kap.ToString(); z.CertInertia = lc[t].ToString();
                    z.CertBelowOk = lc[t].Ok && gI.Ok && (lc[t].Pos != gI.Pos || lc[t].Neg != gI.Neg);
                }
                log($"{tag}: {lows.Count} lower-bound certificates for the zero-displacement thresholds done");
            }
            res.Thr.AddRange(zthr);
            {
                var c0 = Enumerable.Range(0, 4).Select(s => Get("K0", "T=0", s)).ToArray(); var gI = Enumerable.Range(0, 4).Select(s => Get("G", "pairing", s)).ToArray();
                bool ok = c0.All(c => c.Ok) && Enumerable.Range(0, 4).All(s => c0[s].Pos == ExpectT0[sideName][s][0] && c0[s].Neg == ExpectT0[sideName][s][1]);
                res.ControlOk &= ok; res.ControlLines.Add($"{tag}: inertia of C_s + 100 G at zero displacement, r = 0: {string.Join(" ", c0.Select(c => c.ToString()))} (phase672/phase680: {string.Join(" ", ExpectT0[sideName].Select(v => $"({v[0]},{v[1]})"))})");
                bool pk = gI.All(c => c.Ok); res.PairingInertiaOk &= pk; res.PairLines.Add($"{tag}: exact inertia of the pairing G per sector: {string.Join(" ", gI.Select(c => c.ToString()))}; equal to that of C_s + 100 G: {Enumerable.Range(0, 4).All(s => gI[s].Ok && c0[s].Ok && gI[s].Pos == c0[s].Pos && gI[s].Neg == c0[s].Neg)}");
            }
            foreach (var b in bgs)
            {
                var arr = structs[b.R.ToString()];
                for (int s = 0; s < 4; s++)
                {
                    var row = rows[(b.Label, s)]; var ck = Get("K0", b.Label, s); var cz = Get("Kzz", b.Label, s); var gI = Get("G", "pairing", s); var x = arr[s];
                    row.Dim = x.Dim; row.N = x.NLead; row.Kz = x.Z.Count; row.K0 = ck; row.Kzz = cz; row.Certified = ck.Ok && cz.Ok; row.NonSingular = cz.Ok && cz.Pos + cz.Neg == x.Z.Count; row.Regular = regRank[(b.Label, s)] == x.Dim;
                    row.GPos = gI.Pos; row.GNeg = gI.Neg; row.GOk = gI.Ok; row.RelPert = P679.Parts.Sci(eBound[(b.Label, s)]);
                    if (ck.Lo.Ok && ck.Hi.Ok && cz.Lo.Ok && cz.Hi.Ok) { row.BoundsOk = true; row.IdxPosLow = ck.Lo.Pos - cz.Hi.Pos; row.IdxNegLow = ck.Hi.Neg - cz.Lo.Neg; }
                    if (row.Certified) { row.IdxPos = ck.Pos - cz.Pos; row.IdxNeg = ck.Neg - cz.Neg; row.IndexDefinite = row.NonSingular && row.N > 0 && (row.IdxPos == 0 || row.IdxNeg == 0); row.IndexMixed = row.IdxPos > 0 && row.IdxNeg > 0; row.MassDefinite = ck.Pos == 0 || ck.Neg == 0; }
                    if (row.Certified && row.IndexMixed) row.FailedCriterion = !row.ExpDone ? "I3-I5 jointly [certified]; which one: not determined" : !row.ExpConverged ? "I3-I5 jointly [certified]; float exponents did not converge" : row.ExpImag < row.ExpN ? $"I3-I5 jointly [certified]; float side note: I3 fails ({row.ExpN - row.ExpImag} of {row.ExpN} exponents are not purely imaginary)" : "I3-I5 jointly [certified]; float side note: all exponents imaginary, so I4 or I5 fails";
                    else if (row.Certified && row.IndexDefinite) row.FailedCriterion = "none of I3-I5";
                    else if (row.MixedByBounds) row.FailedCriterion = $"I3-I5 jointly [certified by one-sided bounds: the sandwich does not close, but the index, where defined, has at least {row.IdxPosLow} positive and {row.IdxNegLow} negative directions]" + (row.ExpDone && row.ExpConverged ? $"; float side note: {row.ExpN - row.ExpImag} of {row.ExpN} exponents are not purely imaginary" : "");
                    else row.FailedCriterion = "no certificate";
                    res.Rows.Add(row);
                }
            }
            GC.Collect();
        }
        return res;
    }

    static double ToD(BigInteger v, double invDen) => (double)v * invDen;

    /// <summary>FLOAT SIDE NOTE. Exponents s~ of det(s~ A_nu + K0) = 0 on one sector: in the basis (kernel Z of A_nu,
    /// coordinate vectors of a complementary index set J) the pencil is [[Kzz, Kzy],[Kyz, s~ A' + Kyy]], so the exponents
    /// are the eigenvalues of -(A')^-1 (Kyy - Kyz Kzz^-1 Kzy).</summary>
    static void FloatExponents(SecRow row, SecStruct x, BigInteger[,] k, BigInteger kden, BigInteger[,] kzz)
    {
        int ns = x.Dim, kz = x.Z.Count, nd = ns - kz; row.ExpDone = true; row.ExpN = nd;
        var zd = new double[kz, ns]; for (int u = 0; u < kz; u++) { var (ix, vl) = x.Z[u]; double mx = vl.Max(v => Math.Abs((double)v)); for (int t = 0; t < ix.Length; t++) zd[u, ix[t]] = vl[t] / mx; }
        var (_, pcols) = Fl.CompletePivots(zd, kz); if (pcols.Length != kz) return;
        var isP = new bool[ns]; foreach (int c in pcols) isP[c] = true; var jc = Enumerable.Range(0, ns).Where(i => !isP[i]).ToArray();
        // scale: work with K0 / kden and A_nu / AnuDen; Z columns with integer entries
        double ik = 1.0 / (double)kden, ia = 1.0 / (double)x.AnuDen;
        var kzzf = new double[kz][]; for (int u = 0; u < kz; u++) { kzzf[u] = new double[kz]; for (int v = 0; v < kz; v++) kzzf[u][v] = ToD(kzz[u, v], ik); }
        var kzy = new double[kz][]; var kzy2 = new double[kz][];
        for (int u = 0; u < kz; u++) { var (ix, vl) = x.Z[u]; var rowv = new double[nd]; for (int c = 0; c < nd; c++) { int j = jc[c]; double sm = 0; for (int t = 0; t < ix.Length; t++) sm += vl[t] * ToD(k[ix[t], j], ik); rowv[c] = sm; } kzy[u] = rowv; kzy2[u] = (double[])rowv.Clone(); }
        if (!Eig.Solve(kzzf, kzy2)) return;                 // kzy2 = Kzz^-1 Kzy  (row order follows the pivoting of both arrays together)
        var sm2 = new double[nd][]; var ap = new double[nd][];
        for (int a = 0; a < nd; a++) { sm2[a] = new double[nd]; ap[a] = new double[nd]; for (int c = 0; c < nd; c++) { sm2[a][c] = -ToD(k[jc[a], jc[c]], ik); ap[a][c] = ToD(x.Anu[jc[a], jc[c]], ia); } }
        // S = Kyy - Kyz X ; store -S in sm2
        for (int u = 0; u < kz; u++) { var ku = kzy[u]; var xu = kzy2[u]; for (int a = 0; a < nd; a++) { double f = ku[a]; if (f == 0.0) continue; var ra = sm2[a]; for (int c = 0; c < nd; c++) ra[c] += f * xu[c]; } }
        if (!Eig.Solve(ap, sm2)) return;                    // sm2 = -(A')^-1 S
        var mm = new double[nd, nd]; for (int a = 0; a < nd; a++) for (int c = 0; c < nd; c++) mm[a, c] = sm2[a][c];
        // diagnostic only (outside the recorded run): the floating-point matrix for an independent eigenvalue routine
        { var dump = Environment.GetEnvironmentVariable("P681_DUMP"); if (!string.IsNullOrEmpty(dump)) { var bytes = new byte[8 * nd * nd]; Buffer.BlockCopy(mm, 0, bytes, 0, bytes.Length); File.WriteAllBytes(Path.Combine(dump, $"m_{row.Side}_{row.Point.Replace('/', '_')}_{row.S}_{nd}.bin"), bytes); } }
        var ev = Eig.Values(mm); row.ExpConverged = ev.Converged; row.ExpTraceDefect = Math.Max(ev.TraceDefect, ev.Trace2Defect); if (!ev.Converged) return;
        double mxA = 0, mnA = double.MaxValue, mxRe = 0; int im = 0, re = 0, cx = 0;
        for (int i = 0; i < nd; i++)
        {
            double a = Math.Sqrt(ev.Re[i] * ev.Re[i] + ev.Im[i] * ev.Im[i]); mxA = Math.Max(mxA, a); mnA = Math.Min(mnA, a); mxRe = Math.Max(mxRe, Math.Abs(ev.Re[i]));
            if (Math.Abs(ev.Re[i]) <= 1e-6 * a && a > 0) im++; else if (Math.Abs(ev.Im[i]) <= 1e-6 * a) re++; else cx++;
        }
        row.ExpImag = im; row.ExpReal = re; row.ExpComplex = cx; row.ExpMaxAbs = mxA; row.ExpMinAbs = mnA; row.ExpMaxRealPart = mxRe;
    }

    /// <summary>FLOAT SIDE NOTE. Largest real root lambda of det(lambda G + R), R = K0 - kappa G, on one sector at a
    /// working centre (full eigenvalue problem of -G^-1 R).</summary>
    static void FloatLambdaMax(SecRow row, BigInteger[,] k, BigInteger kden, long[,] g, BigInteger gden, Q kappa)
    {
        int ns = k.GetLength(0); double ik = 1.0 / (double)kden, ig = 1.0 / (double)gden, kap = Fl.D(kappa);
        var gf = new double[ns][]; var rf = new double[ns][];
        for (int i = 0; i < ns; i++) { gf[i] = new double[ns]; rf[i] = new double[ns]; for (int j = 0; j < ns; j++) { double gv = g[i, j] * ig; gf[i][j] = gv; rf[i][j] = -(ToD(k[i, j], ik) - kap * gv); } }
        if (!Eig.Solve(gf, rf)) return;
        var mm = new double[ns, ns]; for (int i = 0; i < ns; i++) for (int j = 0; j < ns; j++) mm[i, j] = rf[i][j];
        var ev = Eig.Values(mm); if (!ev.Converged) return;
        double best = double.NegativeInfinity; for (int i = 0; i < ns; i++) { double a = Math.Sqrt(ev.Re[i] * ev.Re[i] + ev.Im[i] * ev.Im[i]); if (Math.Abs(ev.Im[i]) <= 1e-7 * a && ev.Re[i] > best) best = ev.Re[i]; }
        row.LambdaMaxFloat = best; row.LambdaDone = true;
    }

    /// <summary>FLOAT SIDE NOTE. Zero displacement: det(lambda G + C_s) = 0 with G even and C_s odd in the Clifford parity,
    /// so lambda^2 runs over the eigenvalues of G_ee^-1 C_eo G_oo^-1 C_oe; the largest real root is the square root of
    /// the largest positive real eigenvalue.</summary>
    static void FloatZeroThreshold(ZeroThr z, Side sd, int s, BigInteger[,] cs, BigInteger cden)
    {
        int ns = sd.SecSize[s]; var gl = sd.SecIdx[s]; var par = sd.St.Par; var E = Enumerable.Range(0, ns).Where(i => par[gl[i]] == 0).ToArray(); var O = Enumerable.Range(0, ns).Where(i => par[gl[i]] == 1).ToArray();
        var g = sd.G.B[s]; double ig = 1.0 / (double)sd.G.Den, ic = 1.0 / (double)cden; int ne = E.Length, no = O.Length;
        var goo = new double[no][]; var coe = new double[no][]; for (int a = 0; a < no; a++) { goo[a] = new double[no]; coe[a] = new double[ne]; for (int b = 0; b < no; b++) goo[a][b] = g[O[a], O[b]] * ig; for (int b = 0; b < ne; b++) coe[a][b] = ToD(cs[O[a], E[b]], ic); }
        if (!Eig.Solve(goo, coe)) return;                   // coe = G_oo^-1 C_oe
        var y = new double[ne][]; var gee = new double[ne][];
        for (int a = 0; a < ne; a++)
        {
            gee[a] = new double[ne]; for (int b = 0; b < ne; b++) gee[a][b] = g[E[a], E[b]] * ig;
            var ya = new double[ne]; for (int t = 0; t < no; t++) { double f = ToD(cs[E[a], O[t]], ic); if (f == 0.0) continue; var ct = coe[t]; for (int b = 0; b < ne; b++) ya[b] += f * ct[b]; }
            y[a] = ya;
        }
        if (!Eig.Solve(gee, y)) return;
        var mm = new double[ne, ne]; for (int a = 0; a < ne; a++) for (int b = 0; b < ne; b++) mm[a, b] = y[a][b];
        var ev = Eig.Values(mm); z.Converged = ev.Converged; if (!ev.Converged) return;
        double best = 0, rad = 0; int real = 0;
        for (int i = 0; i < ne; i++) { double a = Math.Sqrt(ev.Re[i] * ev.Re[i] + ev.Im[i] * ev.Im[i]); rad = Math.Max(rad, a); if (Math.Abs(ev.Im[i]) <= 1e-7 * a && ev.Re[i] > 0) { real++; best = Math.Max(best, ev.Re[i]); } }
        z.LambdaMaxFloat = Math.Sqrt(best); z.SpectralRadiusFloat = Math.Sqrt(rad); z.RealPairs = real;
    }
}
