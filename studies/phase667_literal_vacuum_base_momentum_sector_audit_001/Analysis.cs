using System.Numerics;
using P665;
using P666;

namespace P667;

public static class Ana
{
    // ------------------------------------------------------------------ structure of the differential-algebraic system
    public sealed class Struct
    {
        public bool Ok = true; public string Status = "ok"; public int N; public int[] RankByT3 = new int[2];
        public List<long[]> Ze = new(), Zo = new(); public long MaxEntry; public long BzzNonZero, CzzNonZero, CzzSize;
        public bool RegularP1a, RegularP1b, RegularP2; public bool Index1a, Index1b;
    }
    static long[,] Sub(long[,] m, int[] r, int[] c) { var s = new long[r.Length, c.Length]; for (int i = 0; i < r.Length; i++) for (int j = 0; j < c.Length; j++) s[i, j] = m[r[i], c[j]]; return s; }
    static long[,] Tr(long[,] m) { int r = m.GetLength(0), c = m.GetLength(1); var t = new long[c, r]; for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) t[j, i] = m[i, j]; return t; }

    public static Struct Structure(Sec s, (Q st, Q sgt, Q om, Q x0)[] pts)
    {
        var res = new Struct();
        for (int t = 0; t < 2; t++)
        {
            var e = s.Sel(i => s.Par[i] == 0 && s.T3[i] == t); var o = s.Sel(i => s.Par[i] == 1 && s.T3[i] == t);
            var x = Sub(s.An, e, o);
            var ko = ExactKernel.Kernel(x, out int r1, out string st1); var ke = ExactKernel.Kernel(Tr(x), out int r2, out string st2);
            if (ko == null || ke == null || r1 != r2 || ko.Count != o.Length - r1 || ke.Count != e.Length - r1) { res.Ok = false; res.Status = $"{st1}/{st2}"; return res; }
            res.RankByT3[t] = 2 * r1; res.N += 2 * r1;
            foreach (var v in ko) { var full = new long[s.N]; for (int q = 0; q < o.Length; q++) { full[o[q]] = (long)v[q]; res.MaxEntry = Math.Max(res.MaxEntry, Math.Abs(full[o[q]])); } res.Zo.Add(full); }
            foreach (var v in ke) { var full = new long[s.N]; for (int q = 0; q < e.Length; q++) { full[e[q]] = (long)v[q]; res.MaxEntry = Math.Max(res.MaxEntry, Math.Abs(full[e[q]])); } res.Ze.Add(full); }
        }
        // exact verification of the whole kernel against the full A_nu, then the compressions of B and C_s
        foreach (var z in res.Ze.Concat(res.Zo)) for (int i = 0; i < s.N; i++) { Int128 acc = 0; for (int j = 0; j < s.N; j++) if (z[j] != 0 && s.An[i, j] != 0) acc += (Int128)s.An[i, j] * z[j]; if (acc != 0) { res.Ok = false; res.Status = "kernel verification"; return res; } }
        foreach (var ze in res.Ze)
        {
            var wb = new Int128[s.N]; var wc = new Int128[s.N];
            for (int i = 0; i < s.N; i++) { long zi = ze[i]; if (zi == 0) continue; for (int j = 0; j < s.N; j++) { if (s.Bn[i, j] != 0) wb[j] = checked(wb[j] + (Int128)zi * s.Bn[i, j]); if (s.Csn[i, j] != 0) wc[j] = checked(wc[j] + (Int128)zi * s.Csn[i, j]); } }
            foreach (var zo in res.Zo)
            {
                Int128 b = 0, c = 0; for (int j = 0; j < s.N; j++) if (zo[j] != 0) { b = checked(b + wb[j] * zo[j]); c = checked(c + wc[j] * zo[j]); }
                if (b != 0) res.BzzNonZero++; if (c != 0) res.CzzNonZero++; res.CzzSize++;
            }
        }
        // regularity: full rank of the pencil at rational points, modulo primes (a non-zero residue is a proof)
        var f1 = new Fp(Fp.P1); var f2 = new Fp(Fp.P2);
        bool Reg(Fp f, int k) { var (st, sgt, om, x0) = pts[k]; return f.Rank(s.PencilMod(f, st, sgt, om, x0, s.CVal(x0 * x0), 1), s.N) == s.N; }
        res.RegularP1a = Reg(f1, 0); res.RegularP1b = Reg(f1, 1); res.RegularP2 = Reg(f2, 0);
        // index one: (H - c G) compressed to ker A_nu is non-degenerate (determinant non-zero modulo a prime), at the two couplings
        bool Idx(int k)
        {
            var x0 = pts[k].x0; var c = s.CVal(x0 * x0); var z = res.Ze.Concat(res.Zo).ToArray(); int m = z.Length; if (m == 0) return true;
            ulong ch = f1.Inv(3), cg = f1.Neg(f1.Of(c));
            var mm = new ulong[s.N][]; for (int i = 0; i < s.N; i++) { mm[i] = new ulong[s.N]; for (int j = 0; j < s.N; j++) mm[i][j] = f1.Red(f1.Mul(ch, f1.Of(s.Hn[i, j])) + f1.Mul(cg, f1.Of(s.G[i, j]))); }
            var zm = z.Select(v => v.Select(f1.Of).ToArray()).ToArray();
            var kz = f1.MatMul(f1.MatMul(zm, mm, s.N), Fp.Transpose(zm, s.N), m);
            return f1.Det(kz) != 0;
        }
        res.Index1a = Idx(0); res.Index1b = Idx(1);
        return res;
    }

    // ------------------------------------------------------------------ top-degree part of det P along rays
    /// <summary>c(a,b) = coefficient of Lambda^N in det(Lambda (a A_nu + i b B) + K0), real form, modulo the prime:
    /// det(X_RJ)^2 det(Z K0' Z^t), X = even-odd block of a A' - b B', R / J independent rows / columns, Z kernel basis
    /// with unit free part. Returns (N, c, det of the compression of K0).</summary>
    public static (int N, ulong C, ulong DK) ConeCoefficient(Sec s, Fp f, long a, long b, Q x0)
    {
        var e = s.E; var o = s.O; int ne = e.Length, no = o.Length;
        ulong ca = f.Mul(f.Of(a), f.Inv(f.Of(s.Ad))), cb = f.Mul(f.Of(b), f.Inv(f.Of(s.Bd)));
        var x = new ulong[ne][];
        for (int i = 0; i < ne; i++)
        {
            x[i] = new ulong[no];
            for (int j = 0; j < no; j++)
            {
                int ii = e[i], jj = o[j];
                if (s.T3[ii] == s.T3[jj]) { ulong v = f.Mul(ca, f.Of(s.An[ii, jj])); x[i][j] = s.T3[ii] == 1 ? f.Neg(v) : v; }
                else x[i][j] = f.Neg(f.Mul(cb, f.Of(s.Bn[ii, jj])));
            }
        }
        var xc = x.Select(r => (ulong[])r.Clone()).ToArray();
        var (zo, pivO) = f.Nullspace(xc, no);
        var (ze, pivE) = f.Nullspace(Fp.Transpose(x, no), ne);
        if (pivO.Length != pivE.Length) throw new InvalidOperationException("row rank differs from column rank");
        int r = pivO.Length;
        var sub = new ulong[r][]; for (int i = 0; i < r; i++) { sub[i] = new ulong[r]; for (int j = 0; j < r; j++) sub[i][j] = x[pivE[i]][pivO[j]]; }
        ulong d = f.Det(sub); ulong dS = f.Mul(d, d);
        var c = s.CVal(x0 * x0);
        var all = e.Concat(o).ToArray();
        var k0 = s.PencilMod(f, Q.Zero, Q.Zero, Q.Zero, x0, c, 1, all, all);
        int nz = ze.Length + zo.Length; var zfull = new ulong[nz][];
        for (int i = 0; i < ze.Length; i++) { zfull[i] = new ulong[ne + no]; Array.Copy(ze[i], 0, zfull[i], 0, ne); }
        for (int i = 0; i < zo.Length; i++) { zfull[ze.Length + i] = new ulong[ne + no]; Array.Copy(zo[i], 0, zfull[ze.Length + i], ne, no); }
        var kz = f.MatMul(f.MatMul(zfull, k0, ne + no), Fp.Transpose(zfull, ne + no), nz);
        ulong dK = f.Det(kz);
        return (2 * r, f.Mul(dS, dK), dK);
    }

    // ------------------------------------------------------------------ end-of-chain invariant block
    public sealed class EndBlock
    {
        public int D1, D2, D3, Dim1, Dim2, Dim3, DimW, DimU; public bool Inv1, Inv2; public List<BigInteger[]> U = new(); public int[] UPar = Array.Empty<int>(), UT3 = Array.Empty<int>();
        public Q[,] GU = new Q[0, 0], HU = new Q[0, 0], CU = new Q[0, 0]; public int EvenCount;
        public BigInteger[,] P = new BigInteger[0, 0]; public int PBits;
        public Sec S = new();
        public Q[,] Khat(Q rho, int[]? sel = null)
        {
            sel ??= Enumerable.Range(0, DimU).ToArray(); int n = sel.Length; var c = S.CVal(rho); var m = new Q[n, n];
            for (int a = 0; a < n; a++) for (int b = 0; b < n; b++)
                {
                    int i = sel[a], j = sel[b];
                    if (UPar[i] != UPar[j]) m[a, b] = CU[i, j];
                    else m[a, b] = (HU[i, j] - c * GU[i, j]) * (UPar[i] == 0 ? Q.One : rho);
                }
            return m;
        }
    }
    /// <summary>U = V_d1 (+) W, W = { v in V_d2 : (C_s v)_d3 = 0 }, at the low or high end of the Clifford-degree chain.
    /// U is invariant under G^-1 C_s and G^-1 H (hence under K0 for every rho) iff (C_s V_d1)_d2 lies in W and H W lies
    /// in W; both are checked exactly at operator level.</summary>
    public static EndBlock FindEndBlock(Sec s, bool lowEnd)
    {
        var degs = s.Deg.Distinct().OrderBy(d => d).ToArray(); if (!lowEnd) Array.Reverse(degs);
        var eb = new EndBlock { S = s, D1 = degs[0], D2 = degs[1], D3 = degs[2] };
        var i1 = s.Sel(i => s.Deg[i] == eb.D1); var i2 = s.Sel(i => s.Deg[i] == eb.D2); var i3 = s.Sel(i => s.Deg[i] == eb.D3);
        eb.Dim1 = i1.Length; eb.Dim2 = i2.Length; eb.Dim3 = i3.Length;
        var wvecs = new List<BigInteger[]>();      // sector-local vectors supported in V_d2
        for (int t = 0; t < 2; t++)
        {
            var c2 = i2.Where(i => s.T3[i] == t).ToArray(); var r3 = i3.Where(i => s.T3[i] == t).ToArray();
            if (c2.Length == 0) continue;
            var ker = ExactKernel.Kernel(Sub(s.Csn, r3, c2), out _, out string st) ?? throw new InvalidOperationException("end block kernel: " + st);
            foreach (var v in ker) { var full = new BigInteger[s.N]; for (int q = 0; q < c2.Length; q++) full[c2[q]] = v[q]; wvecs.Add(full); }
        }
        eb.DimW = wvecs.Count;
        // the block of C_s from the other index-3 class must vanish (C_s preserves the class)
        foreach (int a in i3) foreach (int b in i2) if (s.T3[a] != s.T3[b] && s.Csn[a, b] != 0) throw new InvalidOperationException("C_s mixes index-3 classes");
        // invariance at operator level
        int n2 = i2.Length; var g22 = new Q[n2, n2]; for (int a = 0; a < n2; a++) for (int b = 0; b < n2; b++) g22[a, b] = s.G[i2[a], i2[b]];
        var g22i = Lin.Inverse(g22);
        Q[] Op(Func<int, Q> col) { var v = new Q[n2]; for (int a = 0; a < n2; a++) { Q acc = Q.Zero; for (int b = 0; b < n2; b++) { var x = col(b); if (!x.IsZero && !g22i[a, b].IsZero) acc += g22i[a, b] * x; } v[a] = acc; } return v; }
        bool Leak(Q[] v) { foreach (int r in i3) { Q acc = Q.Zero; for (int b = 0; b < n2; b++) if (!v[b].IsZero && s.Csn[r, i2[b]] != 0) acc += (Q)s.Csn[r, i2[b]] * v[b]; if (!acc.IsZero) return true; } return false; }
        eb.Inv1 = true; foreach (int j in i1) { int jj = j; if (Leak(Op(b => (Q)s.Csn[i2[b], jj]))) eb.Inv1 = false; }
        eb.Inv2 = true; foreach (var w in wvecs) { var hw = new Q[n2]; for (int b = 0; b < n2; b++) { BigInteger acc = BigInteger.Zero; for (int q = 0; q < n2; q++) if (!w[i2[q]].IsZero) acc += s.Hn[i2[b], i2[q]] * w[i2[q]]; hw[b] = new Q(acc, 1); } if (Leak(Op(b => hw[b]))) eb.Inv2 = false; }
        foreach (int j in i1) { var u = new BigInteger[s.N]; u[j] = BigInteger.One; eb.U.Add(u); }
        eb.U.AddRange(wvecs); eb.DimU = eb.U.Count;
        eb.UPar = eb.U.Select(u => s.Par[Enumerable.Range(0, s.N).First(i => !u[i].IsZero)]).ToArray();
        eb.UT3 = eb.U.Select(u => s.T3[Enumerable.Range(0, s.N).First(i => !u[i].IsZero)]).ToArray();
        eb.EvenCount = eb.UPar.Count(x => x == 0);
        Q[,] Restrict(long[,] m, Q den)
        {
            int nu = eb.DimU; var r = new Q[nu, nu]; var mu = new BigInteger[nu][];
            for (int b = 0; b < nu; b++) { var col = new BigInteger[s.N]; var u = eb.U[b]; for (int j = 0; j < s.N; j++) if (!u[j].IsZero) for (int i = 0; i < s.N; i++) if (m[i, j] != 0) col[i] += m[i, j] * u[j]; mu[b] = col; }
            for (int a = 0; a < nu; a++) for (int b = 0; b < nu; b++) { BigInteger acc = BigInteger.Zero; var u = eb.U[a]; for (int i = 0; i < s.N; i++) if (!u[i].IsZero) acc += u[i] * mu[b][i]; r[a, b] = new Q(acc, 1) / den; }
            return r;
        }
        eb.GU = Restrict(s.G, Q.One); eb.HU = Restrict(s.Hn, 3); eb.CU = Restrict(s.Csn, s.Csd);
        // P = sum_u (E u)(E u)^t, E = Gabs: positive semi-definite, vanishes exactly on the G-orthogonal complement of U
        var eu = eb.U.Select(u => { var v = new BigInteger[s.N]; for (int j = 0; j < s.N; j++) if (!u[j].IsZero) for (int i = 0; i < s.N; i++) if (s.Gabs[i, j] != 0) v[i] += s.Gabs[i, j] * u[j]; return v; }).ToList();
        foreach (var v in eu) { BigInteger g = BigInteger.Zero; foreach (var x in v) g = BigInteger.GreatestCommonDivisor(g, x); if (g > 1) for (int i = 0; i < v.Length; i++) v[i] /= g; }   // primitive multiples
        eb.P = new BigInteger[s.N, s.N];
        foreach (var v in eu) { var nz = Enumerable.Range(0, s.N).Where(i => !v[i].IsZero).ToArray(); foreach (int i in nz) foreach (int j in nz) eb.P[i, j] += v[i] * v[j]; }
        foreach (var x in eb.P) eb.PBits = Math.Max(eb.PBits, (int)(x.IsZero ? 0 : BigInteger.Log(BigInteger.Abs(x), 2) + 1));
        return eb;
    }
    /// <summary>rho^(number of even basis vectors) * det(Khat restricted to U) as an exact polynomial in rho.</summary>
    public static UPoly EndBlockDetPoly(EndBlock eb, int[] sel)
    {
        int n = sel.Length; int ne = sel.Count(i => eb.UPar[i] == 0); var xs = new List<Q>(); var ys = new List<Q>();
        for (int k = 1; xs.Count < n + 3; k++)
        {
            Q rho = Q.F(k, 101); var m = eb.Khat(rho, sel);
            xs.Add(rho); ys.Add(XLA.DetCombination(n, (a, b) => m[a, b], Report.Threads) * rho.Pow(ne));
        }
        return UPoly.Interpolate(xs, ys);
    }

    // ------------------------------------------------------------------ concavity chain (eps = -1, side T)
    /// <summary>The certificate matrix of one chain step from rho_i to rho_j on the index list ix:
    ///   - s Khat(rho_j; c~) + kappa [ beta P_ee (+) P_oo ],  c~ = c(rho_j) - 360 (rho_j - rho_i)/rho_j rounded DOWN to a multiple of 1/4096,
    ///   beta = floor(1/rho_j); it is a lower bound (Loewner order) of the congruent form of R(x_j) in STUDY.md.</summary>
    public const int CFloorDenominator = 4096;
    public static BigInteger[,] ChainMatrix(Sec s, int[] ix, int sign, Q rhoI, Q rhoJ, BigInteger[,]? p, Q kappa)
    {
        var c2 = s.CVal(rhoJ) - (Q)360 * (rhoJ - rhoI) / rhoJ;
        var sc = c2 * (Q)CFloorDenominator; var fl = BigInteger.Divide(sc.N - (sc.N.Sign < 0 ? sc.D - 1 : 0), sc.D);
        Q ct = new Q(fl, CFloorDenominator);
        if (ct > c2) throw new InvalidOperationException("floor");
        var inv = Q.One / rhoJ; Q beta = new Q(BigInteger.Divide(inv.N, inv.D), 1);
        return s.KhatInt(ix, rhoJ, ct, -sign, p == null ? null : new[] { (kappa * beta, kappa, p) });
    }
}
