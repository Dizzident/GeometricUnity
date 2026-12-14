using System.Numerics;
using P665;
using P666;
using P672;

namespace P680;

/// <summary>Structure of one sector for one member r: leading matrix, its exact kernel, the compressions of the
/// lower-order symbol-type matrices to that kernel.</summary>
public sealed class SecStruct
{
    public int S, Dim, NE, NO, RankEO, RankOE, KerE, KerO; public bool Exact, BZero, CsZero, AIZero, CsSym, AntiOk; public long BNon, CsNon, AINon; public string Status = "";
    public int NLead => RankEO + RankOE;
    public int[] E = Array.Empty<int>(), O = Array.Empty<int>();
    public List<(int[] idx, long[] val)> Z = new();          // kernel vectors in sector coordinates (sparse, integer)
    public BigInteger[,] Cs = new BigInteger[0, 0]; public BigInteger CsDen = BigInteger.One;
    public BigInteger[,] Anu = new BigInteger[0, 0], AI = new BigInteger[0, 0], Bm = new BigInteger[0, 0]; public BigInteger AnuDen = BigInteger.One, AIDen = BigInteger.One, BDen = BigInteger.One;
    public long ZMaxAbs, ZNnz; public long[,] ZZ = new long[0, 0];
}

public static class An
{
    public static readonly string[] SecNames = { "(k,0)", "(k,1)", "(p,0)", "(p,1)" };

    /// <summary>(C + C_K) - (C + C_K)^t = al_nu A_nu + al_I A_I: solved from two entries of part 0, verified on all entries
    /// of all sectors for both parts.</summary>
    public static (Q alNu, Q alI, bool ok, long entries) Shifts(Side sd)
    {
        var f = sd.SymForms[0]; var a = f[0].B[0]; var ai = f[1].B[0]; var c = f[3].B[0]; var k = f[4].B[0]; int n0 = sd.SecSize[0];
        Q X(int i, int j) => new Q(c[i, j] - c[j, i], f[3].Den) + new Q(k[i, j] - k[j, i], f[4].Den);
        (Q, Q)? sol = null; var cand = new List<(int, int)>();
        for (int i = 0; i < n0 && cand.Count < 400; i++) for (int j = 0; j < i; j++) if (a[i, j] != 0 || ai[i, j] != 0) { cand.Add((i, j)); if (cand.Count >= 400) break; }
        for (int u = 0; u < cand.Count && sol == null; u++)
            for (int v = u + 1; v < cand.Count && sol == null; v++)
            {
                var (i1, j1) = cand[u]; var (i2, j2) = cand[v];
                Q a11 = new Q(a[i1, j1], f[0].Den), a12 = new Q(ai[i1, j1], f[1].Den), a21 = new Q(a[i2, j2], f[0].Den), a22 = new Q(ai[i2, j2], f[1].Den); var det = a11 * a22 - a12 * a21; if (det.IsZero) continue;
                Q r1 = X(i1, j1), r2 = X(i2, j2); sol = ((r1 * a22 - a12 * r2) / det, (a11 * r2 - a21 * r1) / det);
            }
        if (sol == null) return (Q.Zero, Q.Zero, false, 0);
        var (alNu, alI) = sol.Value; bool ok = true; long cnt = 0;
        for (int p = 0; p < 2; p++)
        {
            var g = sd.SymForms[p]; BigInteger L = Ar.Lcm(Ar.Lcm(g[3].Den, g[4].Den), Ar.Lcm(g[0].Den * alNu.D, g[1].Den * alI.D));
            BigInteger fC = L / g[3].Den, fK = L / g[4].Den, fA = alNu.N * (L / (g[0].Den * alNu.D)), fI = alI.N * (L / (g[1].Den * alI.D));
            for (int s = 0; s < 4; s++)
            {
                int n = sd.SecSize[s]; var A = g[0].B[s]; var AI = g[1].B[s]; var C = g[3].B[s]; var K = g[4].B[s];
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { cnt++; if (!(fC * (C[i, j] - C[j, i]) + fK * (K[i, j] - K[j, i]) - fA * A[i, j] - fI * AI[i, j]).IsZero) ok = false; }
            }
        }
        return (alNu, alI, ok, cnt);
    }

    static long[,] Sub(BigInteger[,] m, int[] r, int[] c) { var x = new long[r.Length, c.Length]; for (int i = 0; i < r.Length; i++) for (int j = 0; j < c.Length; j++) x[i, j] = (long)m[r[i], c[j]]; return x; }

    public static SecStruct Structure(Side sd, int s, Q r, Q alNu, Q alI)
    {
        int n = sd.SecSize[s]; var gl = sd.SecIdx[s]; var par = sd.St.Par; var res = new SecStruct { S = s, Dim = n };
        res.E = Enumerable.Range(0, n).Where(i => par[gl[i]] == 0).ToArray(); res.O = Enumerable.Range(0, n).Where(i => par[gl[i]] == 1).ToArray(); res.NE = res.E.Length; res.NO = res.O.Length;
        res.Anu = sd.Member(s, 0, r, out res.AnuDen); res.AI = sd.Member(s, 1, r, out res.AIDen); res.Bm = sd.Member(s, 2, r, out res.BDen); res.Cs = sd.Cs(s, r, alNu, alI, out res.CsDen);
        bool anti = true, sym = true;
        for (int i = 0; i < n; i++) for (int j = 0; j <= i; j++) { if (res.Anu[i, j] != -res.Anu[j, i] || res.AI[i, j] != -res.AI[j, i] || res.Bm[i, j] != -res.Bm[j, i]) anti = false; if (res.Cs[i, j] != res.Cs[j, i]) sym = false; }
        res.AntiOk = anti; res.CsSym = sym;
        var aeo = Sub(res.Anu, res.E, res.O); var aoe = Sub(res.Anu, res.O, res.E);
        List<BigInteger[]>? zo = null, ze = null; int rk1 = 0, rk2 = 0; string st1 = "", st2 = "";
        Parallel.Invoke(Report.PO, () => zo = P667.ExactKernel.Kernel(aeo, out rk1, out st1), () => ze = P667.ExactKernel.Kernel(aoe, out rk2, out st2));
        if (zo == null || ze == null) { res.Status = $"exact kernel failed ({st1}; {st2})"; return res; }
        res.RankEO = rk1; res.RankOE = rk2; res.KerE = ze.Count; res.KerO = zo.Count; res.Exact = res.NO - zo.Count == rk1 && res.NE - ze.Count == rk2 && rk1 == rk2; res.Status = "ok";
        bool Compress(BigInteger[,] m, out long nonZero)
        {
            long bad = 0; int ne = res.NE, no = res.NO; var E = res.E; var O = res.O;
            var nzr = new List<int>[ne]; for (int i = 0; i < ne; i++) { nzr[i] = new(); for (int j = 0; j < no; j++) if (!m[E[i], O[j]].IsZero) nzr[i].Add(j); }
            Parallel.For(0, zo.Count, Report.PO, v =>
            {
                var w = new BigInteger[ne]; var z = zo[v];
                for (int i = 0; i < ne; i++) { BigInteger sm = BigInteger.Zero; foreach (int j in nzr[i]) if (!z[j].IsZero) sm += m[E[i], O[j]] * z[j]; w[i] = sm; }
                foreach (var y in ze) { BigInteger sm = BigInteger.Zero; for (int i = 0; i < ne; i++) if (!w[i].IsZero && !y[i].IsZero) sm += w[i] * y[i]; if (!sm.IsZero) Interlocked.Increment(ref bad); }
            });
            nonZero = bad; return bad == 0;
        }
        res.BZero = Compress(res.Bm, out res.BNon); res.CsZero = Compress(res.Cs, out res.CsNon); res.AIZero = Compress(res.AI, out res.AINon);
        long zmax = 0, nnz = 0;
        void AddZ(List<BigInteger[]> zs, int[] ix)
        {
            foreach (var z in zs)
            {
                var li = new List<int>(); var lv = new List<long>();
                for (int t = 0; t < z.Length; t++) if (!z[t].IsZero) { li.Add(ix[t]); long v = (long)z[t]; lv.Add(v); zmax = Math.Max(zmax, Math.Abs(v)); nnz++; }
                res.Z.Add((li.ToArray(), lv.ToArray()));
            }
        }
        AddZ(ze, res.E); AddZ(zo, res.O); res.ZMaxAbs = zmax; res.ZNnz = nnz;
        int kz = res.Z.Count; var zz = new long[kz, kz]; var dense = new long[kz][];
        for (int u = 0; u < kz; u++) { dense[u] = new long[n]; var (ix, vl) = res.Z[u]; for (int t = 0; t < ix.Length; t++) dense[u][ix[t]] = vl[t]; }
        Parallel.For(0, kz, Report.PO, u => { var (ix, vl) = res.Z[u]; for (int v = 0; v < kz; v++) { long sm = 0; var dv = dense[v]; checked { for (int t = 0; t < ix.Length; t++) sm += vl[t] * dv[ix[t]]; } zz[u, v] = sm; } });
        res.ZZ = zz;
        return res;
    }

    /// <summary>Z^t K Z for the sparse integer kernel basis.</summary>
    public static BigInteger[,] Compress(SecStruct st, BigInteger[,] k)
    {
        int kz = st.Z.Count, n = st.Dim; var y = new BigInteger[kz][];
        Parallel.For(0, kz, Report.PO, u =>
        {
            var (ix, vl) = st.Z[u]; var row = new BigInteger[n];
            for (int j = 0; j < n; j++) { BigInteger sm = BigInteger.Zero; for (int t = 0; t < ix.Length; t++) { var e = k[ix[t], j]; if (!e.IsZero) sm += e * vl[t]; } row[j] = sm; }
            y[u] = row;
        });
        var res = new BigInteger[kz, kz];
        Parallel.For(0, kz, Report.PO, v => { var (ix, vl) = st.Z[v]; for (int u = 0; u < kz; u++) { BigInteger sm = BigInteger.Zero; var yu = y[u]; for (int t = 0; t < ix.Length; t++) { var e = yu[ix[t]]; if (!e.IsZero) sm += e * vl[t]; } res[u, v] = sm; } });
        return res;
    }

    public sealed class CertPair { public P667.Cert.Result Lo, Hi; public bool Ok => Lo.Ok && Hi.Ok && Lo.Pos == Hi.Pos && Lo.Neg == Hi.Neg; public int Pos => Lo.Pos; public int Neg => Lo.Neg; public string Note = ""; public int TBits; public override string ToString() => Ok ? $"({Pos},{Neg})" : $"no certificate [{Lo} / {Hi}{(Note.Length > 0 ? "; " + Note : "")}]"; }

    /// <summary>Inertia at the TRUE point: K(T*) lies between K - Wm and K + Wm in the Loewner order (Wm positive
    /// semidefinite: a non-negative diagonal, or Z^t D Z); if both have certified inertia (p,q), so has K(T*)
    /// (monotonicity of eigenvalues). The integer matrices are divided by the common content of K (the bound is rounded
    /// up); the number of bits of the proposed congruence matrix is lowered when the entries are large (the certificate
    /// itself stays exact: it either holds or is reported missing).</summary>
    public static CertPair InertiaBetween(BigInteger[,] k, BigInteger[]? d, SecStruct? z)
    {
        int n = k.GetLength(0); var lo = new BigInteger[n, n]; var hi = new BigInteger[n, n]; var res = new CertPair();
        BigInteger g = BigInteger.Zero; foreach (var x in k) { if (x.IsZero) continue; g = Ar.CommonDivisor(g, x); if (g.IsOne) break; }
        if (g.IsZero) g = BigInteger.One;
        // bound in units of g, rounded up entry by entry on the diagonal matrix D (so that D' >= D / g)
        var dq = d?.Select(w => (w + g - 1) / g).ToArray();
        BigInteger W(int i, int j)
        {
            if (dq == null) return BigInteger.Zero;
            if (z == null) return i == j ? dq[i] : BigInteger.Zero;
            var (ix, vl) = z.Z[i]; var (jx, wl) = z.Z[j]; BigInteger sm = BigInteger.Zero; int a = 0, b = 0;
            while (a < ix.Length && b < jx.Length) { if (ix[a] == jx[b]) { sm += dq[ix[a]] * vl[a] * wl[b]; a++; b++; } else if (ix[a] < jx[b]) a++; else b++; }
            return sm;
        }
        BigInteger mx = BigInteger.Zero;
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                var w = W(i, j); var kq = k[i, j] / g; lo[i, j] = kq - w; hi[i, j] = kq + w;
                var av = BigInteger.Abs(lo[i, j]); if (av > mx) mx = av; av = BigInteger.Abs(hi[i, j]); if (av > mx) mx = av;
            }
        int tb = 40; while (tb > 24 && mx * ((BigInteger.One << tb) + 2) * n >= (BigInteger.One << 126)) tb--;
        res.TBits = tb;
        try { res.Lo = P667.Cert.Inertia(lo, tb); res.Hi = d == null ? res.Lo : P667.Cert.Inertia(hi, tb); } catch (InvalidOperationException ex) { res.Note = ex.Message; }
        return res;
    }
    public static long Bits(BigInteger[,] a) { long b = 0; foreach (var x in a) b = Math.Max(b, (long)BigInteger.Abs(x).GetBitLength()); return b; }
}
