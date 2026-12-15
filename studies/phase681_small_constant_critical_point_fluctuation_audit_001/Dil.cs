using System.Numerics;
using P665;
using P666;
using P671;
using P679;
using P680;

namespace P681;

/// <summary>Tables that do not depend on the member or on the point: images of the 59 stable invariants under the 91
/// generators of so(7,7) (integers), for the stabiliser minor.</summary>
public sealed class StabTab
{
    public const int NAX = Ctx.NAX;
    public readonly Dictionary<int, long>[][] Img;      // [generator][stable coordinate]
    public readonly int[] Cols, SubCols; public readonly bool IsotropyKills; public readonly Q VecSum; public readonly long GMax;
    public StabTab(Ctx x, int[] piv)
    {
        var g = x.Geo.G; var inv = x.Inv; GMax = g.Max(Math.Abs);
        var gens = new List<long[,]>(); for (int c = 0; c < NAX; c++) for (int d = c + 1; d < NAX; d++) { var a = new long[NAX, NAX]; a[c, d] = g[d]; a[d, c] = -g[c]; gens.Add(a); }
        Img = new Dictionary<int, long>[gens.Count][];
        Parallel.For(0, gens.Count, Report.PO, gi =>
        {
            var row = new Dictionary<int, long>[piv.Length];
            for (int m = 0; m < piv.Length; m++)
            {
                int i = piv[m]; var r = new Dictionary<int, long>();
                for (int t = 0; t < inv.Idx[i].Length; t++) { long v = inv.Val[i][t]; InvBasis.RhoColumn(gens[gi], inv.Idx[i][t], (rr, xx) => { long nv = checked((r.TryGetValue(rr, out var o) ? o : 0) + v * xx); if (nv == 0) r.Remove(rr); else r[rr] = nv; }); }
                row[m] = r;
            }
            Img[gi] = row;
        });
        Cols = Img.SelectMany(r => r.SelectMany(d => d.Keys)).Distinct().OrderBy(v => v).ToArray();
        int stride = Math.Max(1, Cols.Length / 1500); SubCols = Cols.Where((c, t) => t % stride == 0).ToArray();
        bool kills = true;
        foreach (var ks in x.Geo.K.Select(Geom.IntScaled))
            foreach (int i in piv)
            {
                var r = new Dictionary<int, long>();
                for (int t = 0; t < inv.Idx[i].Length; t++) { long v = inv.Val[i][t]; InvBasis.RhoColumn(ks.A, inv.Idx[i][t], (rr, xx) => { long nv = checked((r.TryGetValue(rr, out var o) ? o : 0) + v * xx); if (nv == 0) r.Remove(rr); else r[rr] = nv; }); }
                if (r.Count != 0) kills = false;
            }
        IsotropyKills = kills; Q vs = Q.Zero; foreach (int i in piv) vs += (Q)inv.Val[i].Sum(Math.Abs); VecSum = vs;
    }
}

/// <summary>One member of the family with everything that does not depend on the critical point, in integer form:
/// per block b of the 216 invariants  P_b = Pn/LP,  P A_I = An/LA,  P (D + A_I/2) = Rn/LR,  and for each stable
/// coordinate m the matrix  Theta_m = P dN(b_m)/3 = ThetaNum/LT  (so K0(T) = Rn/LR + kappa Pn/LP + sum_m T_m Theta_m),
/// the entrywise sums of |Theta_m|, the kernel of An.</summary>
public sealed class MemX
{
    public readonly P679.Member M; public readonly Reduced Red; public readonly int[] Piv; public readonly int[][] BlockIx; public readonly int[] BlockOf, PosIn; public readonly (int Pos, int Neg, int Zero)[] InP;
    public readonly double CNorm; public readonly string RName; public readonly int Index; public readonly Q PairCC;
    public readonly BigInteger LP, LA, LR, LT; public readonly BigInteger[][,] Pn = new BigInteger[4][,], An_ = new BigInteger[4][,], Rn = new BigInteger[4][,], AbsTheta = new BigInteger[4][,];
    public readonly (int row, int col, BigInteger num)[][][] Theta = new (int, int, BigInteger)[4][][];      // [block][stable coordinate]
    public readonly BigInteger[][] RowAbs = new BigInteger[4][]; public readonly int[] RankA = new int[4]; public readonly SecStruct[] Ker = new SecStruct[4];
    public readonly bool PatternOk, SymOk; public readonly Q[] GredRowAbsCo, GredRowAbsM; public readonly Q[,] PA;
    public static readonly (int sec, string name)[] BlockOrder = { (3, "p,P-"), (2, "p,P+"), (0, "k,P+"), (1, "k,P-") };
    public static int SectorOf(Ctx x, int i) => (x.Inv.InK(i) ? 0 : 2) + x.Inv.PPar[i];

    static BigInteger[,] Ints(Q[,] a, BigInteger den) { int n = a.GetLength(0), m = a.GetLength(1); var r = new BigInteger[n, m]; for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) if (!a[i, j].IsZero) r[i, j] = a[i, j].N * (den / a[i, j].D); return r; }
    static BigInteger Den(Q[,] a) { BigInteger d = BigInteger.One; foreach (var q in a) if (!q.IsZero) d = Ar.Lcm(d, q.D); return d; }

    public MemX(Ctx x, P679.Member m, int[] piv, int index)
    {
        M = m; Index = index; Piv = piv; Red = new Reduced(x, m.G, piv); int n = x.N; RName = m.R.ToString();
        BlockIx = BlockOrder.Select(b => Enumerable.Range(0, n).Where(i => SectorOf(x, i) == b.sec).ToArray()).ToArray();
        BlockOf = new int[n]; PosIn = new int[n]; for (int b = 0; b < 4; b++) for (int t = 0; t < BlockIx[b].Length; t++) { BlockOf[BlockIx[b][t]] = b; PosIn[BlockIx[b][t]] = t; }
        double s = 0; foreach (int i in piv) { double v = Fl.D(m.C[i]); s += v * v; }
        CNorm = Math.Sqrt(s); PairCC = x.Pair(m.C, m.C);
        PA = Mx.Mul(x.P, m.AI); var rc = Mx.Comb(Q.One, Mx.Mul(x.P, m.D), Q.F(1, 2), PA);
        bool pattern = true, sym = Mx.IsSym(rc) && Mx.IsAnti(PA);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (BlockOf[i] != BlockOf[j] && (!x.P[i, j].IsZero || !PA[i, j].IsZero || !rc[i, j].IsZero)) pattern = false;
        LP = Den(x.P); LA = Den(PA); LR = Den(rc);
        var pb = new Q[4][,];
        for (int b = 0; b < 4; b++) { var ix = BlockIx[b]; pb[b] = Mx.Sub(x.P, ix, ix); Pn[b] = Ints(pb[b], LP); An_[b] = Ints(Mx.Sub(PA, ix, ix), LA); Rn[b] = Ints(Mx.Sub(rc, ix, ix), LR); }
        InP = pb.Select(XLA.InertiaQ).ToArray();
        // ---- Theta_m = P dQuad(b_m) for the quadratic part N/3 of the gradient
        var pcol = Enumerable.Range(0, n).Select(k => Enumerable.Range(0, n).Where(i => !x.P[i, k].IsZero).Select(i => (i, x.P[i, k])).ToArray()).ToArray();
        var posPiv = new int[n]; Array.Fill(posPiv, -1); for (int a = 0; a < piv.Length; a++) posPiv[piv[a]] = a;
        var acc = new Dictionary<(int, int), Q>[piv.Length]; for (int a = 0; a < piv.Length; a++) acc[a] = new();
        var ql = m.G.Ql;
        // entries (k; a, b, co): d/dT_b gives column a, d/dT_a gives column b
        var perM = new List<(int k, int col, Q co)>[piv.Length]; for (int a = 0; a < piv.Length; a++) perM[a] = new();
        for (int k = 0; k < n; k++) foreach (var (a, b, co) in ql[k]) { if (posPiv[b] >= 0) perM[posPiv[b]].Add((k, a, co)); if (posPiv[a] >= 0) perM[posPiv[a]].Add((k, b, co)); }
        Parallel.For(0, piv.Length, Report.PO, mm =>
        {
            var d = acc[mm];
            foreach (var (k, col, co) in perM[mm]) foreach (var (i, pv) in pcol[k]) { var key = (i, col); var v = pv * co; if (d.TryGetValue(key, out var o)) d[key] = o + v; else d[key] = v; }
        });
        BigInteger lt = BigInteger.One; foreach (var d in acc) foreach (var v in d.Values) if (!v.IsZero) lt = Ar.Lcm(lt, v.D);
        LT = lt;
        for (int b = 0; b < 4; b++) { int nb = BlockIx[b].Length; AbsTheta[b] = new BigInteger[nb, nb]; Theta[b] = new (int, int, BigInteger)[piv.Length][]; RowAbs[b] = new BigInteger[nb]; }
        for (int mm = 0; mm < piv.Length; mm++)
        {
            var lists = new List<(int, int, BigInteger)>[4]; for (int b = 0; b < 4; b++) lists[b] = new();
            foreach (var ((i, j), v) in acc[mm])
            {
                if (v.IsZero) continue; if (BlockOf[i] != BlockOf[j]) { pattern = false; continue; }
                if (!acc[mm].TryGetValue((j, i), out var vt) || vt != v) sym = false;
                int b = BlockOf[i]; var num = v.N * (lt / v.D); lists[b].Add((PosIn[i], PosIn[j], num)); AbsTheta[b][PosIn[i], PosIn[j]] += BigInteger.Abs(num);
            }
            for (int b = 0; b < 4; b++) Theta[b][mm] = lists[b].ToArray();
        }
        for (int b = 0; b < 4; b++) { int nb = BlockIx[b].Length; for (int i = 0; i < nb; i++) { BigInteger rs = BigInteger.Zero; for (int j = 0; j < nb; j++) rs += AbsTheta[b][i, j]; RowAbs[b][i] = rs; } }
        PatternOk = pattern; SymOk = sym;
        // ---- kernel of P A_I per block (does not depend on the point)
        for (int b = 0; b < 4; b++)
        {
            int nb = BlockIx[b].Length; RankA[b] = XLA.RankBig(An_[b]); var ker = XLA.Nullspace(An_[b]); var st = new SecStruct { Dim = nb };
            foreach (var z in ker) { var li = new List<int>(); var lv = new List<long>(); for (int t = 0; t < nb; t++) if (!z[t].IsZero) { li.Add(t); lv.Add((long)z[t]); } st.Z.Add((li.ToArray(), lv.ToArray())); }
            Ker[b] = st;
        }
        // ---- data for the bound of the action density: row sums of |coefficients| of the reduced gradient
        var gr = m.Gred; GredRowAbsCo = new Q[n]; GredRowAbsM = new Q[n];
        for (int k = 0; k < n; k++) { Q sc = Q.Zero; foreach (var (_, _, co) in gr.Ql[k]) sc += Mx.Abs(co); GredRowAbsCo[k] = sc; Q sm = Q.Zero; for (int i = 0; i < n; i++) if (!gr.M[k, i].IsZero) sm += Mx.Abs(gr.M[k, i]); GredRowAbsM[k] = sm; }
    }

    /// <summary>Numerators of K0(T) = Rn/LR + kappa Pn/LP + sum_m T_m Theta_m on block b over the returned
    /// denominator, for T_m = tn[m] / 2^bits; with includeKappa = false the term kappa P is left out (the matrix R_b).</summary>
    public BigInteger[,] K0(int b, BigInteger[] tn, int bits, Q kappa, bool includeKappa, out BigInteger den)
    {
        int nb = BlockIx[b].Length; BigInteger two = BigInteger.One << bits; den = Ar.Lcm(Ar.Lcm(LR, LP * kappa.D), LT * two);
        BigInteger fr = den / LR, fp = kappa.N * (den / (LP * kappa.D)), ft = den / (LT * two); var k = new BigInteger[nb, nb];
        for (int i = 0; i < nb; i++) for (int j = 0; j < nb; j++) { var v = fr * Rn[b][i, j]; if (includeKappa && !fp.IsZero && !Pn[b][i, j].IsZero) v += fp * Pn[b][i, j]; k[i, j] = v; }
        for (int mm = 0; mm < tn.Length; mm++) { if (tn[mm].IsZero) continue; var c = ft * tn[mm]; foreach (var (i, j, num) in Theta[b][mm]) k[i, j] += c * num; }
        return k;
    }
}

/// <summary>A certified critical point of the action of one member, and everything established at it on the 216
/// invariants.</summary>
public sealed class CP
{
    public string Label = "", Origin = ""; public int Id; public MemX Mem = null!; public Q Kappa; public double KappaF; public IntervalCert Pc = null!;
    public Q[] Tc = Array.Empty<Q>(), Wr = Array.Empty<Q>(); public BigInteger[] TwN = Array.Empty<BigInteger>(); public Q WMax; public int FineBits;
    public bool ResidualOk, HInvertible, StabOk, Symmetric; public Q ActionCentre, ActionBound, PairTT, MaxResidual; public double Norm, Ratio; public string StabNote = "";
    public PencilBlock[] Blocks = Array.Empty<PencilBlock>(); public bool[] SquarefreeZ = new bool[4]; public string[] CertNote = new string[4];
    public Dil.Thr?[] Thr = new Dil.Thr?[4]; public (int pos, int neg, bool ok)[] IndexLow = new (int, int, bool)[4];
    /// <summary>Mixed by one-sided bounds (monotonicity of eigenvalues along the sandwich), valid without closure.</summary>
    public bool MixedByBounds(int b) => IndexLow[b].ok && IndexLow[b].pos > 0 && IndexLow[b].neg > 0;
    public bool Certified(int b) => Blocks[b].CertK && Blocks[b].CertZ;
    public bool AllCertified => Blocks.Length == 4 && Enumerable.Range(0, 4).All(Certified);
    /// <summary>F1: the block has exponents, the inertias are certified at the true point (so K0 and its compression are
    /// non-singular there), and the index is definite.</summary>
    public bool Definite(int b) => Certified(b) && Blocks[b].Exponents > 0 && (Blocks[b].KreinPos == 0 || Blocks[b].KreinNeg == 0);
    public bool Mixed(int b) => Certified(b) && Blocks[b].KreinPos > 0 && Blocks[b].KreinNeg > 0;
    public int DefiniteBlocks => Enumerable.Range(0, 4).Count(Definite);
    public int NonReal => Blocks.Sum(b => b.NonReal);
    public int Neg => Blocks.Sum(b => b.Neg);
    public int Pos => Blocks.Sum(b => b.Pos);
    public int MinIndexSum => Blocks.Sum(b => Math.Min(b.KreinPos, b.KreinNeg));
    /// <summary>Certified at the true point: the inertia of K0 on block b differs from the pairing's.</summary>
    public bool InertiaDiffers(int b) => Certified(b) && (Blocks[b].InK.Pos != Mem.InP[b].Pos || Blocks[b].InK.Neg != Mem.InP[b].Neg);
    public bool AnyInertiaDiffers => Enumerable.Range(0, 4).Any(InertiaDiffers);
}

public static class Dil
{
    public static Q Round(Q q, int bits) { var num = q.N << bits; var two = num * 2 + (num.Sign >= 0 ? q.D : -q.D); return new Q(BigInteger.Divide(two, q.D * 2), BigInteger.One << bits); }
    public static string Sci(Q q) => P679.Parts.Sci(q);
    public static Q[,] ToQ(BigInteger[,] a, BigInteger den) { int n = a.GetLength(0), m = a.GetLength(1); var r = new Q[n, m]; for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) r[i, j] = a[i, j].IsZero ? Q.Zero : new Q(a[i, j], den); return r; }

    /// <summary>Diagonal Loewner bound of |K0(T*) - K0(T~)| on block b in units of 1/den, rounded up.</summary>
    public static BigInteger[] DiagBound(MemX mx, int b, Q wmax, BigInteger den)
    {
        var ra = mx.RowAbs[b]; var d = new BigInteger[ra.Length]; Q f = wmax * new Q(den, mx.LT);
        for (int i = 0; i < d.Length; i++) { Q v = f * new Q(ra[i], 1); d[i] = BigInteger.Divide(v.N, v.D) + 1; }
        return d;
    }
    /// <summary>Z^t K Z for the sparse integer kernel basis (sequential).</summary>
    public static BigInteger[,] Compress(SecStruct st, BigInteger[,] k)
    {
        int kz = st.Z.Count, n = st.Dim; var y = new BigInteger[kz][];
        for (int u = 0; u < kz; u++) { var (ix, vl) = st.Z[u]; var row = new BigInteger[n]; for (int j = 0; j < n; j++) { BigInteger sm = BigInteger.Zero; for (int t = 0; t < ix.Length; t++) { var e = k[ix[t], j]; if (!e.IsZero) sm += e * vl[t]; } row[j] = sm; } y[u] = row; }
        var res = new BigInteger[kz, kz];
        for (int v = 0; v < kz; v++) { var (ix, vl) = st.Z[v]; for (int u = 0; u < kz; u++) { BigInteger sm = BigInteger.Zero; var yu = y[u]; for (int t = 0; t < ix.Length; t++) { var e = yu[ix[t]]; if (!e.IsZero) sm += e * vl[t]; } res[u, v] = sm; } }
        return res;
    }

    /// <summary>Everything at one certified point; sequential (called from one parallel loop).</summary>
    public static void Analyse(Ctx x, StabTab stab, CP p, int wbits, bool lean = false)
    {
        int n = x.N; var mx = p.Mem; var m = mx.M; var red = mx.Red; var sys = m.G; var pc = p.Pc; Q kq = p.Kappa = pc.K0; var piv = mx.Piv;
        p.Tc = red.LiftCentre(pc); p.Wr = red.LiftRadius(pc); p.Norm = pc.NormT; p.Ratio = pc.NormT / mx.CNorm; p.PairTT = x.Pair(p.Tc, p.Tc);
        p.MaxResidual = sys.Fx(p.Tc, kq).Aggregate(Q.Zero, (a, v) => Mx.Abs(v) > a ? Mx.Abs(v) : a); p.ResidualOk = p.MaxResidual < new Q(1, BigInteger.Pow(10, 20));
        Q rmax = Q.Zero, tmax = Q.Zero; foreach (int i in piv) { if (p.Wr[i] > rmax) rmax = p.Wr[i]; var a = Mx.Abs(p.Tc[i]); if (a > tmax) tmax = a; }
        // ---- action density: exact value at the certified centre; exact bound of its change over the certified ball:
        //      |I(T*) - I(Tc)| <= sum_i W_i sum_j |P_ij| sup_ball |G_red,j|,
        //      sup |G_red,j| <= |G_red,j(Tc)| + rmax (sum_i |M_ji| + |kappa|) + 2 rmax (tmax + rmax) sum |coefficients of row j|
        {
            p.ActionCentre = m.Action(p.Tc, kq); var f0 = m.Gred.Fx(p.Tc, kq); Q bnd = Q.Zero; Q ak = Mx.Abs(kq);
            foreach (int i in piv)
            {
                Q gi = Q.Zero;
                foreach (var (j, pv) in x.Prow[i]) gi += Mx.Abs(pv) * (Mx.Abs(f0[j]) + rmax * (mx.GredRowAbsM[j] + ak) + rmax * (tmax + rmax) * mx.GredRowAbsCo[j] * 2);
                bnd += gi * p.Wr[i];
            }
            p.ActionBound = bnd;
        }
        // ---- stabiliser in so(7,7): the six isotropy generators annihilate every stable invariant (table, exact);
        //      X -> X.T has rank >= 85 at the true point (invertible 85 x 85 minor over the certified ball)
        if (!lean)
        {
            var tf = piv.Select(i => Fl.D(p.Tc[i])).ToArray(); int[] pr = Array.Empty<int>(), pcs = Array.Empty<int>(); int[] cols = stab.SubCols;
            foreach (var cand in new[] { stab.SubCols, stab.Cols })
            {
                cols = cand; var pos = new Dictionary<int, int>(); for (int c = 0; c < cols.Length; c++) pos[cols[c]] = c;
                var mf = new double[stab.Img.Length, cols.Length];
                for (int g = 0; g < stab.Img.Length; g++) for (int mm = 0; mm < piv.Length; mm++) { double t = tf[mm]; if (t == 0.0) continue; foreach (var (ix, v) in stab.Img[g][mm]) if (pos.TryGetValue(ix, out int c)) mf[g, c] += t * v; }
                (pr, pcs) = Fl.CompletePivots(mf, 85); if (pr.Length == 85) break;
            }
            bool rankOk = false; string info = "fewer than 85 pivots in floating point";
            if (pr.Length == 85)
            {
                var s0 = new Q[85, 85];
                for (int a = 0; a < 85; a++) for (int mm = 0; mm < piv.Length; mm++)
                    {
                        var t = p.Tc[piv[mm]]; if (t.IsZero) continue; var d = stab.Img[pr[a]][mm]; if (d.Count == 0) continue;
                        for (int b = 0; b < 85; b++) if (d.TryGetValue(cols[pcs[b]], out var v)) s0[a, b] += t * (Q)v;
                    }
                Q umax = pc.RhoS * pc.MaxWeight; var mcs = MinorCert.Invertible(s0, umax * (Q)(3 * stab.GMax) * stab.VecSum); rankOk = mcs.Ok; info = $"85 x 85 minor total {Sci(mcs.Total)}";
            }
            p.StabOk = rankOk && stab.IsotropyKills; p.StabNote = info;
        }
        // ---- dilation pencil at the working centre (the certified centre rounded to wbits fractional bits)
        p.TwN = new BigInteger[piv.Length]; Q wmax = Q.Zero; BigInteger two = BigInteger.One << wbits;
        for (int mm = 0; mm < piv.Length; mm++) { var tw = Round(p.Tc[piv[mm]], wbits); p.TwN[mm] = (tw * new Q(two, 1)).N; var w = Mx.Abs(tw - p.Tc[piv[mm]]) + p.Wr[piv[mm]]; if (w > wmax) wmax = w; }
        p.WMax = wmax; p.Blocks = new PencilBlock[4]; bool hOk = true, symOk = true;
        for (int b = 0; b < 4; b++)
        {
            int nb = mx.BlockIx[b].Length; var k = mx.K0(b, p.TwN, wbits, kq, true, out var den); var dB = DiagBound(mx, b, wmax, den); var a = mx.An_[b];
            for (int i = 0; i < nb && symOk; i++) for (int j = 0; j < i; j++) if (k[i, j] != k[j, i]) { symOk = false; break; }
            var blk = new PencilBlock { Label = MemX.BlockOrder[b].name, Size = nb, OffBlockZero = mx.PatternOk, RankA = mx.RankA[b] };
            // inertias at the TRUE point (Loewner sandwich, phase680's routine)
            var ck = An.InertiaBetween(k, dB, null); var kz = Compress(mx.Ker[b], k); var cz = An.InertiaBetween(kz, dB, mx.Ker[b]);
            // if the sandwich does not close at this working centre: the same certificate at a finer rounding of the certified centre
            foreach (int fine in new[] { 52, 64 })
            {
                if (ck.Ok && cz.Ok) break;
                var tn2 = new BigInteger[piv.Length]; Q w2 = Q.Zero; BigInteger two2 = BigInteger.One << fine;
                for (int mm = 0; mm < piv.Length; mm++) { var tw = Round(p.Tc[piv[mm]], fine); tn2[mm] = (tw * new Q(two2, 1)).N; var w = Mx.Abs(tw - p.Tc[piv[mm]]) + p.Wr[piv[mm]]; if (w > w2) w2 = w; }
                var k2 = mx.K0(b, tn2, fine, kq, true, out var den2); var d2 = DiagBound(mx, b, w2, den2);
                if (!ck.Ok) ck = An.InertiaBetween(k2, d2, null);
                if (!cz.Ok) cz = An.InertiaBetween(Compress(mx.Ker[b], k2), d2, mx.Ker[b]);
                p.FineBits = Math.Max(p.FineBits, fine);
            }
            blk.CertK = ck.Ok && ck.Pos + ck.Neg == nb; blk.CertZ = cz.Ok && cz.Pos + cz.Neg == mx.Ker[b].Z.Count;
            blk.InK = (ck.Pos, ck.Neg, ck.Ok ? nb - ck.Pos - ck.Neg : -1); blk.InZ = (cz.Pos, cz.Neg, cz.Ok ? mx.Ker[b].Z.Count - cz.Pos - cz.Neg : -1);
            p.CertNote[b] = blk.CertK && blk.CertZ ? "" : $"K0 {ck}; kernel {cz}";
            if (ck.Lo.Ok && ck.Hi.Ok && cz.Lo.Ok && cz.Hi.Ok) p.IndexLow[b] = (ck.Lo.Pos - cz.Hi.Pos, ck.Hi.Neg - cz.Lo.Neg, true);
            // exact polynomial det(s An + Kn) at the working centre and the root types of q(z), z = s^2
            var co = ModPoly.DetPencil(a, k);
            if (co != null)
            {
                int deg = co.Length - 1; while (deg > 0 && co[deg].IsZero) deg--;
                blk.Even = true; for (int d = 1; d <= deg; d += 2) if (!co[d].IsZero) blk.Even = false;
                var q = Enumerable.Range(0, deg / 2 + 1).Select(d => co[2 * d]).ToArray(); blk.DegQ = q.Length - 1; blk.Exponents = 2 * blk.DegQ;
                if (blk.Even && blk.DegQ > 0)
                {
                    var up = new UPoly(q.Select(c => new Q(c, 1)));
                    if (!q[0].IsZero && ModPoly.SquarefreeCertified(q)) { var st = new UPoly.Sturm(up); blk.Neg = st.CountBelow(Q.Zero); blk.Pos = st.CountAbove(Q.Zero); blk.Zero = 0; blk.NonReal = blk.DegQ - blk.Neg - blk.Pos; blk.MaxMult = 1; p.SquarefreeZ[b] = true; }
                    else { var rc = up.RootCounts(); blk.Neg = rc.Neg; blk.Pos = rc.Pos; blk.Zero = rc.Zero; blk.NonReal = rc.NonReal; blk.MaxMult = rc.MaxMult; p.SquarefreeZ[b] = rc.MaxMult == 1; }
                }
            }
            else blk.Note = "determinant polynomial not obtained";
            // F1: a definite index: phase679's routine with its sign-change certificates at the true point
            if (blk.CertK && blk.CertZ && blk.Exponents > 0 && (blk.KreinPos == 0 || blk.KreinNeg == 0))
            {
                var ek = new Q[nb, nb]; Q f = wmax / new Q(mx.LT, 1); for (int i = 0; i < nb; i++) for (int j = 0; j < nb; j++) ek[i, j] = f * new Q(mx.AbsTheta[b][i, j], 1);
                var full = Pencil.Analyse(blk.Label, ToQ(a, mx.LA), ToQ(k, den), ek, true);
                blk.SepNegTried = full.SepNegTried; blk.SepNegOk = full.SepNegOk; blk.SepPosTried = full.SepPosTried; blk.SepPosOk = full.SepPosOk; blk.SignsAlternate = full.SignsAlternate;
                blk.Note = $"phase679's routine at the same centre: z {full.Neg}/{full.Pos}/{full.NonReal}, index ({full.KreinPos},{full.KreinNeg}), inertias certified {full.CertK && full.CertZ}";
            }
            // the Hessian block: P H = K0 - P A_I / 2 at the CERTIFIED centre, invertible over the certified ball (minor certificate)
            {
                var kc = mx.K0(b, pc.T, pc.PT, kq, true, out var denC); BigInteger l2 = Ar.Lcm(denC, 2 * mx.LA), fk = l2 / denC, fa = l2 / (2 * mx.LA); var ph = new Q[nb, nb];
                for (int i = 0; i < nb; i++) for (int j = 0; j < nb; j++) { var v = fk * kc[i, j] - fa * a[i, j]; ph[i, j] = v.IsZero ? Q.Zero : new Q(v, l2); }
                var mc = MinorCert.Invertible(ph, rmax * new Q(mx.RowAbs[b].Max(), mx.LT)); hOk &= mc.Ok;
            }
            p.Blocks[b] = blk;
        }
        p.HInvertible = hOk && mx.PatternOk; p.Symmetric = symOk && mx.SymOk;
    }

    /// <summary>Largest real root of det(lambda P_b + R_b) with a rational enclosure. Exact certificate, floating point
    /// only proposes the two test values x_lo &lt; x_hi: (i) the polynomial has opposite signs at x_lo and x_hi (a real root
    /// in between); (ii) no real root above x_hi, by Descartes' rule (the polynomial shifted to x_hi has no sign variation)
    /// or, failing that, by an exact Sturm count. Method "sturm": Sturm counts throughout (also the number of distinct
    /// real roots).</summary>
    public sealed class Thr { public bool Ok, Any; public string Method = ""; public UPoly? Monic; public Q Lo, Hi; public int RealRoots = -1, Degree, Shift; public double Mid => Any ? (Fl.D(Lo) + Fl.D(Hi)) / 2 : double.NegativeInfinity; public string Text => !Ok ? "not obtained" : Any ? Mid.ToString("F6", System.Globalization.CultureInfo.InvariantCulture) : "no real root"; }

    /// <summary>Sign variations of the coefficients of p(x + y) as a polynomial in y (x = a / 2^q), and the sign of p(x).</summary>
    static (int variations, int signAt) ShiftedSigns(BigInteger[] c, BigInteger a, int q)
    {
        int n = c.Length - 1; var d = new BigInteger[n + 1]; for (int k = 0; k <= n; k++) d[k] = c[k] << (q * (n - k));
        for (int i = 0; i < n; i++) for (int j = n - 1; j >= i; j--) d[j] += a * d[j + 1];
        int v = 0, last = 0; foreach (var x in d) { int sg = x.Sign; if (sg == 0) continue; if (last != 0 && sg != last) v++; last = sg; }
        return (v, d[0].Sign);
    }

    /// <summary>pn = LP P_b, rn = den R_b. If R_b is singular the polynomial is taken in the shifted variable
    /// (det(s' Pn + (Rn + t Pn)), s = s' + t, t = 1, 2, ...).</summary>
    public static Thr LargestRealRoot(BigInteger[,] pn, BigInteger lp, BigInteger[,] rn, BigInteger den, bool sturmOnly = false, int bisections = 40)
    {
        var res = new Thr(); int nb = pn.GetLength(0); BigInteger[]? co = null; var kk = rn; int shift = 0;
        for (; shift < 6; shift++)
        {
            if (shift > 0) { kk = new BigInteger[nb, nb]; for (int i = 0; i < nb; i++) for (int j = 0; j < nb; j++) kk[i, j] = rn[i, j] + shift * pn[i, j]; }
            co = ModPoly.DetPencil(pn, kk); if (co != null) break;
        }
        if (co == null) return res;
        { int dg = co.Length - 1; while (dg > 0 && co[dg].IsZero) dg--; co = co.Take(dg + 1).ToArray(); }
        var pol = new UPoly(co.Select(c => new Q(c, 1))); res.Ok = true; res.Degree = pol.Deg; res.Shift = shift; if (pol.Deg <= 0) return res;
        if (sturmOnly)
        {
            // the monic polynomial in lambda: s' = lambda den / LP - t
            var lin = UPoly.Linear(new Q(-shift, 1), new Q(den, lp)); var acc = UPoly.Const(Q.Zero);
            for (int j = co.Length - 1; j >= 0; j--) acc = acc * lin + UPoly.Const(new Q(co[j], 1));
            res.Monic = acc.Monic();
        }
        Q lo = Q.Zero, hi = Q.Zero; bool have = false; double best = double.NaN; UPoly.Sturm? st = null;
        // floating-point proposal: largest real eigenvalue of -Pn^-1 K
        {
            var pf = new double[nb][]; var kf = new double[nb][]; for (int i = 0; i < nb; i++) { pf[i] = new double[nb]; kf[i] = new double[nb]; for (int j = 0; j < nb; j++) { pf[i][j] = (double)pn[i, j]; kf[i][j] = -(double)kk[i, j]; } }
            if (Eig.Solve(pf, kf))
            {
                var mm = new double[nb, nb]; for (int i = 0; i < nb; i++) for (int j = 0; j < nb; j++) mm[i, j] = kf[i][j];
                var ev = Eig.Values(mm);
                if (ev.Converged) for (int i = 0; i < nb; i++) { double av = Math.Sqrt(ev.Re[i] * ev.Re[i] + ev.Im[i] * ev.Im[i]); if (Math.Abs(ev.Im[i]) <= 1e-8 * (av + 1e-300) && (double.IsNaN(best) || ev.Re[i] > best)) best = ev.Re[i]; }
            }
        }
        if (!double.IsNaN(best) && double.IsFinite(best))
        {
            double dl = Math.Max(Math.Abs(best), 1e-6) * Math.ScaleB(1.0, -20); int qb = Math.Max(0, 4 - (int)Math.Floor(Math.Log2(dl)));
            BigInteger al = Fl.RoundScaled(best - dl, qb), ah = Fl.RoundScaled(best + dl, qb); Q xl = new Q(al, BigInteger.One << qb), xh = new Q(ah, BigInteger.One << qb);
            if (al < ah)
            {
                if (!sturmOnly)
                {
                    var (vh, sh) = ShiftedSigns(co, ah, qb); var (_, sl) = ShiftedSigns(co, al, qb);
                    if (vh == 0 && sh != 0 && sl == -sh) { lo = xl; hi = xh; have = true; res.Method = "sign change and Descartes' rule at float-proposed test values"; }
                }
                if (!have)
                {
                    st = new UPoly.Sturm(pol);
                    if (!pol.Eval(xl).IsZero && !pol.Eval(xh).IsZero && st.CountAbove(xh) == 0 && st.CountAbove(xl) > 0) { lo = xl; hi = xh; have = true; res.Method = "Sturm counts at float-proposed test values"; }
                }
            }
        }
        if (!have || sturmOnly)
        {
            st ??= new UPoly.Sturm(pol); res.RealRoots = st.VarMinusInf() - st.VarPlusInf();
            if (res.RealRoots == 0) return res;
        }
        if (!have)
        {
            res.Method = "Sturm counts with bisection";
            hi = Q.One; int guard = 0; while ((pol.Eval(hi).IsZero || st!.CountAbove(hi) > 0) && guard++ < 4000) hi = hi * 2;
            Q step = hi; lo = hi - step; guard = 0; while ((pol.Eval(lo).IsZero || st!.CountAbove(lo) == 0) && guard++ < 4000) { step = step * 2; lo = hi - step; }
            for (int it = 0; it < bisections; it++)
            {
                Q mid = (lo + hi) * Q.F(1, 2); if (pol.Eval(mid).IsZero) mid = (lo + mid) * Q.F(1, 2) + (hi - lo) * Q.F(1, 7);
                if (st!.CountAbove(mid) > 0) lo = mid; else hi = mid;
                if (hi - lo < Mx.Abs(hi) * new Q(1, 1L << 30)) break;
            }
        }
        // lambda = (s' + t) LP / den
        Q scale = new Q(lp, den); res.Any = true; res.Lo = (lo + shift) * scale; res.Hi = (hi + shift) * scale;
        return res;
    }
    public static Thr Threshold(CP p, int b, int wbits)
    {
        var mx = p.Mem; var r = mx.K0(b, p.TwN, wbits, p.Kappa, false, out var den); return LargestRealRoot(mx.Pn[b], mx.LP, r, den);
    }
    public static Thr ThresholdAtZero(MemX mx, int b) => LargestRealRoot(mx.Pn[b], mx.LP, mx.Rn[b], mx.LR, true);
}

public static class Scaling
{
    /// <summary>Exact test of m2(lambda) = rho^n m1(lambda / rho) for monic polynomials, given rho^2 (rational, any
    /// sign): coefficient by coefficient m2_k = m1_k rho^(n-k); for odd n - k the squares are compared, which forces both
    /// coefficients to vanish unless rho^(n-k) is rational.</summary>
    public static bool Related(UPoly m1, UPoly m2, Q rho2)
    {
        if (m1.Deg != m2.Deg) return false; int n = m1.Deg; bool square = false; Q root = Q.Zero;
        if (rho2.Sign > 0) { var a = Isqrt(rho2.N); var b = Isqrt(rho2.D); if (a * a == rho2.N && b * b == rho2.D) { square = true; root = new Q(a, b); } }
        for (int k = 0; k <= n; k++)
        {
            int e = n - k; Q a = m1.C[k], b = m2.C[k];
            if (e % 2 == 0) { Q f = Q.One; for (int t = 0; t < e / 2; t++) f = f * rho2; if (b != a * f) return false; }
            else if (square) { Q f = Q.One; for (int t = 0; t < e; t++) f = f * root; if (b != a * f) return false; }
            else if (!a.IsZero || !b.IsZero) return false;
        }
        return true;
    }
    static BigInteger Isqrt(BigInteger v) { if (v.Sign <= 0) return BigInteger.Zero; var x = (BigInteger)Math.Sqrt((double)v); while (x * x > v) x--; while ((x + 1) * (x + 1) <= v) x++; return x; }
}
