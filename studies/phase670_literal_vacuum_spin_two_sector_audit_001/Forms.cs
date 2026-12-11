using System.Numerics;
using P665;
using P666;
using P667;

namespace P670;

/// <summary>Bilinear (G-lowered) forms of the ray-gauge operator of phase667 on a multiplicity space U_l, per sector
/// (Clifford part k/p) x (spatial parity P), stored in phase667's sector container:
///   G ; Hn/3 (H = (2N + N')/3) ; An/Ad (A_nu = sigma(nu)) ; AIn/AId (A_I = sigma(tr)) ; Bn/Bd (B = sigma(theta^3)) ;
///   Csn/Csd (C_s = C + C_K - 2 A_nu + A_I, i.e. al_nu = 4, al_I = -2 fixed by phase667; symmetry is CHECKED here).
/// Optionally every image X T_j is tested exactly for membership in U_l (operator level).</summary>
public sealed class FormBuilder
{
    const int NAX = Cl.NAX, NM = Cl.NM, DIM = Cl.DIM;
    public readonly Sec[] Secs = new Sec[4];
    public readonly long[] CrossSector = new long[6], ParityViolations = new long[6], T3Violations = new long[6], ClosureFailures = new long[6], DegreeChanging = new long[2];
    public bool Symmetries = true, CsSymmetric = true, ClosureTested; public long Ad, AId, Bd, Csd;
    public static readonly string[] OpNames = { "G", "H", "A_nu", "A_I", "B", "C_s" };
    public readonly MultSpace Ms; public readonly Cl Cl; public readonly Geo Geo;

    static long Lcd(IEnumerable<Q> qs) { BigInteger d = BigInteger.One; foreach (var q in qs) d = d * q.D / BigInteger.GreatestCommonDivisor(d, q.D); return (long)d; }
    public static long LcmGram(Geo geo) { long lg = 1; foreach (long g in geo.G) lg = lg * Math.Abs(g) / (long)BigInteger.GreatestCommonDivisor(lg, Math.Abs(g)); return lg; }

    sealed class Local { public Buf B = new(), Tmp = new(), W1 = new(), W2 = new(), Tot = new(), Up = new(); public Int128[] Acc = Array.Empty<Int128>(); public List<int> Hit = new(); public bool[] InHit = Array.Empty<bool>(); }

    /// <param name="onlyA">compute G and A_nu only (rank statements)</param>
    public FormBuilder(MultSpace ms, Cl cl, Calc calc, bool testClosure, bool onlyA = false)
    {
        Ms = ms; Cl = cl; var geo = ms.Geo; Geo = geo; int nT = ms.T.Count; ClosureTested = testClosure;
        Q[] nuq = Enumerable.Range(0, NAX).Select(c => geo.Nu[c] / (Q)geo.G[c]).ToArray(), trq = Enumerable.Range(0, NAX).Select(c => geo.Tr[c] / (Q)geo.G[c]).ToArray();
        long ad = Lcd(nuq), aid = Lcd(trq), bd = Math.Abs(geo.G[3]);
        var lam = Enumerable.Range(0, 4).Select(m => Geo.IntScaled(geo.Lam[m])).ToArray();
        var connTerms = Enumerable.Range(0, 4).Select(m => (axis: m, rho: new RhoMat(lam[m].A), coef: Q.F(1, geo.G[m] * lam[m].D))).ToList();
        foreach (var t in calc.IsotropyTerms()) { var (a, d) = Geo.IntScaled(geo.K[t.k]); connTerms.Add((t.axis, new RhoMat(a), t.coef / (Q)(geo.G[t.axis] * d))); }
        long csd = Lcd(connTerms.Select(t => t.coef).Concat(nuq.Select(q => q * 2)).Concat(trq));
        Ad = ad; AId = aid; Bd = bd; Csd = csd;
        long lg = LcmGram(geo); var cls = MultSpace.ClassOfIndex(geo);
        var mats = new long[6][][,];
        for (int o = 0; o < 6; o++) { mats[o] = new long[4][,]; for (int s = 0; s < 4; s++) mats[o][s] = (onlyA && o != 0 && o != 2) ? new long[0, 0] : new long[ms.SecIdx[s].Length, ms.SecIdx[s].Length]; }
        Parallel.For(0, nT, Report.PO, () => new Local { Acc = new Int128[nT], InHit = new bool[nT] }, (j, _, st) =>
        {
            var tj = ms.T[j]; int sj = ms.Sector[j], lj = ms.Local[j]; var buf = st.B;
            void Finish(int o)
            {
                if (testClosure && o != 0)
                {
                    // upper components: (lg / g_r) x (lower component); sector label of every non-zero row; membership in U_l
                    st.Up.Clear(); bool leak = false;
                    foreach (int r in buf.Touched) { var y = buf.A[r]; if (y == 0) continue; st.Up.Add(r, y * (lg / geo.G[r / NM])); if (MultSpace.SectorOf(Cl.DegOf(r), cls[r]) != sj) leak = true; }
                    if (leak || !ms.Contains(st.Up, st.W1, st.W2, st.Tot)) Interlocked.Increment(ref ClosureFailures[o]);
                    st.Up.Clear();
                }
                foreach (int r in buf.Touched)
                {
                    var y = buf.A[r]; if (y == 0) continue; Int128 yp = y * cl.PnU[r % NM];
                    for (int q = ms.RowStart[r]; q < ms.RowStart[r + 1]; q++) { int i = ms.RowInv[q]; if (!st.InHit[i]) { st.InHit[i] = true; st.Hit.Add(i); } st.Acc[i] += ms.RowVal[q] * yp; }
                }
                buf.Clear();
                foreach (int i in st.Hit)
                {
                    var v = st.Acc[i]; st.Acc[i] = 0; st.InHit[i] = false; if (v == 0) continue;
                    if (ms.Sector[i] != sj) { Interlocked.Increment(ref CrossSector[o]); continue; }
                    bool flipPar = ms.Par[i] != ms.Par[j], flipT3 = ms.T3[i] != ms.T3[j];
                    if ((o <= 1) == flipPar) Interlocked.Increment(ref ParityViolations[o]);
                    if ((o == 4) != flipT3) Interlocked.Increment(ref T3Violations[o]);
                    if (o <= 1 && ms.Deg[i] != ms.Deg[j]) Interlocked.Increment(ref DegreeChanging[o]);
                    mats[o][sj][ms.Local[i], lj] = checked((long)v);
                }
                st.Hit.Clear();
            }
            void Cov(Q[] q, long den, long extra)
            {
                for (int c = 0; c < NAX; c++) { if (q[c].IsZero) continue; long f = checked((long)(q[c] * (Q)den).N * extra); for (int t = 0; t < tj.Idx.Length; t++) Tilde.S(cl, c, tj.Idx[t], (Int128)tj.Val[t] * f, buf); }
            }
            for (int t = 0; t < tj.Idx.Length; t++) buf.Add(tj.Idx[t], (Int128)geo.G[tj.Idx[t] / NM] * tj.Val[t]);
            Finish(0);
            Cov(nuq, ad, 1); Finish(2);
            if (onlyA) return st;
            for (int t = 0; t < tj.Idx.Length; t++) Tilde.H(cl, tj.Idx[t], tj.Val[t], buf);
            Finish(1);
            Cov(trq, aid, 1); Finish(3);
            for (int t = 0; t < tj.Idx.Length; t++) Tilde.S(cl, 3, tj.Idx[t], (Int128)tj.Val[t] * (bd / geo.G[3]), buf);
            Finish(4);
            foreach (var (axis, rho, coef) in connTerms)
            {
                long f = (long)(coef * (Q)csd).N; st.Tmp.Clear();
                for (int t = 0; t < tj.Idx.Length; t++) rho.Column(tj.Idx[t], tj.Val[t], st.Tmp);
                foreach (int r in st.Tmp.Touched) { var v = st.Tmp.A[r]; if (v != 0) Tilde.S(cl, axis, r, v * f, buf); }
                st.Tmp.Clear();
            }
            Cov(nuq, csd, -2); Cov(trq, csd, 1);
            Finish(5);
            return st;
        }, _ => { });
        for (int s = 0; s < 4; s++)
        {
            var gl = ms.SecIdx[s]; int n = gl.Length;
            var sec = new Sec { Side = geo.Side, Eps = cl.Eps, S = s, N = n, Name = $"{geo.Side} eps={(cl.Eps > 0 ? "+1" : "-1")} l={ms.L} {MultSpace.SecNames[s]}", Glob = gl,
                Deg = gl.Select(i => ms.Deg[i]).ToArray(), T3 = gl.Select(i => ms.T3[i]).ToArray(), Par = gl.Select(i => ms.Par[i]).ToArray(),
                G = mats[0][s], Hn = mats[1][s], An = mats[2][s], AIn = mats[3][s], Bn = mats[4][s], Csn = mats[5][s], Ad = ad, AId = aid, Bd = bd, Csd = csd, AlNu = 4, AlI = -2 };
            Secs[s] = sec;
            for (int i = 0; i < n; i++) for (int j = 0; j < i; j++)
                {
                    if (sec.G[i, j] != sec.G[j, i] || sec.An[i, j] != -sec.An[j, i]) Symmetries = false;
                    if (onlyA) continue;
                    if (sec.Hn[i, j] != sec.Hn[j, i] || sec.AIn[i, j] != -sec.AIn[j, i] || sec.Bn[i, j] != -sec.Bn[j, i]) Symmetries = false;
                    if (sec.Csn[i, j] != sec.Csn[j, i]) CsSymmetric = false;
                }
        }
    }

    /// <summary>Sign of the form G on a monomial theta_b (x) e_J predicted by the rule of phase667 (D1): the product of
    /// the Gram signs carried, i.e. (-1)^(number of indices with eta = -1 carried); for eps = +1 times (-1)^(Clifford
    /// degree). On the index classes of U_l this is (-1)^(spatial parity) on side T and (-1)^(index-3 parity) on side S.</summary>
    public static int RuleSign(Geo geo, int eps, int cls, int deg)
    {
        int neg = 0; for (int i = 0; i < 4; i++) if (geo.Eta[i] < 0) neg |= 1 << i;
        int s = (Cl.Pop(cls & neg) & 1) == 0 ? 1 : -1;
        if (eps == 1 && (deg & 1) == 1) s = -s;
        return s;
    }
    /// <summary>Number of monomials of V on which sign(G) differs from the rule (0 means G = s x positive form on V).</summary>
    public static int SignRuleViolations(Geo geo, Cl cl)
    {
        var cls = MultSpace.ClassOfIndex(geo); int bad = 0;
        for (int idx = 0; idx < DIM; idx++) { long g = cl.GUp(idx, true); if (g == 0 || Math.Sign(g) != RuleSign(geo, cl.Eps, cls[idx], Cl.DegOf(idx))) bad++; }
        return bad;
    }
    public int SignOf(Sec sec, int i)
    {
        int s = Geo.Side == "T" ? (sec.S % 2 == 0 ? 1 : -1) : (sec.T3[i] == 0 ? 1 : -1);
        if (Cl.Eps == 1 && sec.Par[i] == 1) s = -s;
        return s;
    }

    /// <summary>prod_mu (H_op - mu) T_j = 0 for every basis vector, mu over the table values of phase666 for its Clifford
    /// degree (existing components only; phase667's table function). Returns the number of violating basis vectors.</summary>
    public int SpectrumViolations()
    {
        var ms = Ms; var cl = Cl; var geo = Geo; long lg = LcmGram(geo); int viol = 0;
        Parallel.For(0, ms.T.Count, Report.PO, () => (a: new Buf(), b: new Buf()), (j, _, st) =>
        {
            var tj = ms.T[j]; var cur = st.a; var nxt = st.b; cur.Clear(); nxt.Clear();
            for (int t = 0; t < tj.Idx.Length; t++) cur.Add(tj.Idx[t], tj.Val[t]);
            foreach (long mu3 in Whole.ThreeH(tj.Deg))
            {
                foreach (int ix in cur.Touched)
                {
                    var v = cur.A[ix]; if (v == 0) continue;
                    nxt.Add(ix, checked(-v * lg * mu3));
                    int b = ix / NM, J = ix % NM;
                    for (int jj = 0; jj < NAX; jj++) { if (jj == b) continue; long x = 2 * cl.Nt(jj, b)[J] + cl.Npt(jj, b)[J]; if (x != 0) nxt.Add(jj * NM + (J ^ (1 << jj) ^ (1 << b)), checked(v * (x * (lg / geo.G[jj])))); }
                }
                cur.Clear(); (cur, nxt) = (nxt, cur);
            }
            if (!cur.IsZero()) Interlocked.Increment(ref viol);
            cur.Clear(); nxt.Clear();
            return st;
        }, _ => { });
        return viol;
    }
}
