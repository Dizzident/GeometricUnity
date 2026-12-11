// Phase674 - side S (ray along the third space axis, stabiliser so(1,2) on the axes 0, 1, 2): weights of the boost K_01
// (diagonal after a rational light-cone change of the form index), highest-weight spaces U_j as exact rational kernels
// of the raising operator, exact restriction of operators that commute with the stabiliser, and the forms induced on U_j.
using System.Numerics;
using P665;
using P666;

namespace P674;

/// <summary>Dense rational matrix: integer numerators over one positive denominator.</summary>
public sealed class RatMat
{
    public readonly int N; public readonly BigInteger[,] Num; public readonly BigInteger D;
    public RatMat(BigInteger[,] num, BigInteger d) { Num = num; D = d; N = num.GetLength(0); }
    public BigInteger[,] Scaled(BigInteger dc) { var f = BigInteger.DivRem(dc, D, out var rem); if (!rem.IsZero) throw new InvalidOperationException("scale"); var r = new BigInteger[N, N]; for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) r[i, j] = Num[i, j] * f; return r; }
    public static RatMat Lin(params (Q c, RatMat m)[] t)
    {
        BigInteger L = 1; foreach (var (c, m) in t) if (!c.IsZero) L = Mp.Lm(L, c.D * m.D);
        int n = t[0].m.N; var r = new BigInteger[n, n];
        foreach (var (c, m) in t) { if (c.IsZero) continue; var f = c.N * (L / (c.D * m.D)); for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!m.Num[i, j].IsZero) r[i, j] += f * m.Num[i, j]; }
        return new RatMat(r, L);
    }
    /// <summary>Matrix product; rows on at most four threads (never called from inside a parallel loop).</summary>
    public static BigInteger[,] MulInt(BigInteger[,] a, BigInteger[,] b)
    {
        int n = a.GetLength(0), m = b.GetLength(1), l = b.GetLength(0); var r = new BigInteger[n, m];
        Parallel.For(0, n, Report.PO, i => { var acc = new BigInteger[m]; for (int k = 0; k < l; k++) { var f = a[i, k]; if (f.IsZero) continue; for (int j = 0; j < m; j++) if (!b[k, j].IsZero) acc[j] += f * b[k, j]; } for (int j = 0; j < m; j++) r[i, j] = acc[j]; });
        return r;
    }
    public static RatMat operator *(RatMat a, RatMat b) => new(MulInt(a.Num, b.Num), a.D * b.D);
    public bool IsZero { get { foreach (var x in Num) if (!x.IsZero) return false; return true; } }
    public bool Same(RatMat o) { for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) if (Num[i, j] * o.D != o.Num[i, j] * D) return false; return true; }
    public int SymType() { bool s = true, a = true; for (int i = 0; i < N; i++) for (int j = 0; j <= i; j++) { if (Num[i, j] != Num[j, i]) s = false; if (Num[i, j] != -Num[j, i]) a = false; } return s && a ? 2 : s ? 1 : a ? -1 : 0; }
    public Q[,] ToQ() { var q = new Q[N, N]; for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) q[i, j] = new Q(Num[i, j], D); return q; }
    public ulong[] Mod(ulong p) { var r = new ulong[N * N]; ulong inv = Mp.Inv(Mp.Of(D, p), p); for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) r[i * N + j] = Mp.Of(Num[i, j], p) * inv % p; return r; }
    public static (BigInteger[,] A, BigInteger[,] K, BigInteger D) IntPair(RatMat a, RatMat k) { var d = Mp.Lm(a.D, k.D); return (a.Scaled(d), k.Scaled(d), d); }
}

public sealed class Block
{
    public int J2, Dim, WeightDim, RankEp; public int[] Idx = Array.Empty<int>(), Free = Array.Empty<int>(), Pos = Array.Empty<int>();
    public BigInteger[][] Ni = Array.Empty<BigInteger[]>(); public BigInteger[] Sc = Array.Empty<BigInteger>(); public BigInteger L = 1;
    public (int a, BigInteger v)[][] ColLists = Array.Empty<(int, BigInteger)[]>();      // per weight-space position: the (a, Ni[a][pos] L / Sc[a]) that do not vanish
    public readonly Dictionary<string, RatMat> Op = new();
    public string JName => $"{J2}/2";
}

public sealed class SideS
{
    const int NV = Geo.NV, NS = Geo.NS;
    public readonly int[] W2 = new int[NV]; public readonly SpM Tm, T2, EP, EM;
    public readonly Dictionary<int, int[]> Idx = new(); public readonly SortedDictionary<int, Block> Blocks = new();
    public readonly bool SlotStructureOk = true, BoostDiagonalOk, LadderOk = true, RaisingOk = true, HalfOdd = true;
    public readonly Q[] WForm = new Q[14]; public readonly Q LadderY;
    public readonly Dictionary<string, SortedDictionary<int, int>> Mult = new();
    public readonly SortedDictionary<int, int> WeightDims = new(), SpinorWeights = new();

    public SpM Adapt(SpM x) => SpM.Lin((Q.F(1, 2), T2 * x * Tm));
    public bool PreservesWeight(SpM adapted) { for (int i = 0; i < NV; i++) foreach (int c in adapted.C[i]) if (W2[c] != W2[i]) return false; return true; }

    public SideS(Geo geo)
    {
        int k01 = geo.KIdx(0, 1), k02 = geo.KIdx(0, 2), k12 = geo.KIdx(1, 2); var A = geo.K[k01];
        var wb = new long[14, 14]; var wi2 = new long[14, 14];
        for (int k = 0; k < 7; k++)
        {
            int u = 2 * k, v = 2 * k + 1; var w = A[u, v];
            if (A[v, u] != w) SlotStructureOk = false;
            for (int c = 0; c < 14; c++) { if (c != v && !A[u, c].IsZero) SlotStructureOk = false; if (c != u && !A[v, c].IsZero) SlotStructureOk = false; }
            if (!w.IsZero) { wb[u, u] = 1; wb[v, u] = 1; wb[u, v] = 1; wb[v, v] = -1; WForm[u] = -w; WForm[v] = w; wi2[u, u] = 1; wi2[u, v] = 1; wi2[v, u] = 1; wi2[v, v] = -1; }
            else { wb[u, u] = 1; wb[v, v] = 1; WForm[u] = Q.Zero; WForm[v] = Q.Zero; wi2[u, u] = 2; wi2[v, v] = 2; }
        }
        // eigenvector property of the light-cone columns for the form-index action N[c, b] = -A[b, c]
        for (int c = 0; c < 14; c++) for (int r = 0; r < 14; r++) { Q t = Q.Zero; for (int b = 0; b < 14; b++) t += -A[b, r] * (Q)wb[b, c]; if (t != WForm[c] * (Q)wb[r, c]) SlotStructureOk = false; }
        var sA = geo.SpinOf(A, out long den); var sdiag = new Q[NS]; bool diag = true;
        for (int i = 0; i < NS; i++) { for (int j = 0; j < NS; j++) if (i != j && sA[i * NS + j] != 0) diag = false; sdiag[i] = Q.F(sA[i * NS + i], den); }
        for (int i = 0; i < NV; i++) { var w = (i < 14 * NS ? WForm[i / NS] : Q.Zero) + sdiag[i % NS]; var w2 = w * (Q)2; if (!w2.D.IsOne || w2.N.IsEven) HalfOdd = false; W2[i] = (int)w2.N; }
        foreach (var sd in sdiag) { int k = (int)(sd * (Q)2).N; SpinorWeights[k] = SpinorWeights.GetValueOrDefault(k) + 1; }
        var dT = new long[(long)NV * NV]; var dT2 = new long[(long)NV * NV];
        for (int u = 0; u < 14; u++) for (int c = 0; c < 14; c++) { if (wb[u, c] != 0) Geo.AddBlockMon(dT, u, c, Mon.Id(), wb[u, c]); if (wi2[u, c] != 0) Geo.AddBlockMon(dT2, u, c, Mon.Id(), wi2[u, c]); }
        Geo.AddBlockMon(dT, 14, 14, Mon.Id(), 1); Geo.AddBlockMon(dT2, 14, 14, Mon.Id(), 2);
        Tm = SpM.FromDense(dT, 1); T2 = SpM.FromDense(dT2, 1);
        var J = Adapt(geo.Rho(A)); BoostDiagonalOk = diag;
        for (int i = 0; i < NV; i++) { if (J.C[i].Length != 1 || J.C[i][0] != i || new Q(J.V[i][0], J.Den) != Q.F(W2[i], 2)) BoostDiagonalOk = false; }
        for (int i = 0; i < NV; i++) WeightDims[W2[i]] = WeightDims.GetValueOrDefault(W2[i]) + 1;
        foreach (var w in WeightDims.Keys) Idx[w] = Enumerable.Range(0, NV).Where(i => W2[i] == w).ToArray();
        foreach (var (nm, lo, hi) in new[] { ("nu", 14 * NS, NV), ("zeta", 0, 14 * NS), ("all", 0, NV) })
        {
            var cnt = new Dictionary<int, int>(); for (int i = lo; i < hi; i++) cnt[W2[i]] = cnt.GetValueOrDefault(W2[i]) + 1;
            var m = new SortedDictionary<int, int>(); foreach (var w in cnt.Keys.Where(w => w > 0).OrderBy(w => w)) m[w] = cnt[w] - cnt.GetValueOrDefault(w + 2); Mult[nm] = m;
        }
        // ladder: ad(K_01) on span(K_02, K_12)
        Q Ad(int b, int a) => geo.C[14 + k01, 14 + a, 14 + b];
        Q x = 1, y = (x - Ad(k02, k02) * x) / Ad(k02, k12); if (Ad(k12, k02) * x + Ad(k12, k12) * y != y) LadderOk = false; LadderY = y;
        Q[,] Combo(Q cy) { var m = new Q[14, 14]; for (int c = 0; c < 14; c++) for (int b = 0; b < 14; b++) m[c, b] = geo.K[k02][c, b] + cy * geo.K[k12][c, b]; return m; }
        EP = Adapt(geo.Rho(Combo(y))); EM = Adapt(geo.Rho(Combo(-y)));
        for (int i = 0; i < NV; i++) { foreach (int c in EP.C[i]) if (W2[i] != W2[c] + 2) RaisingOk = false; foreach (int c in EM.C[i]) if (W2[i] != W2[c] - 2) RaisingOk = false; }
        // highest-weight spaces (sequential: the kernel routine is itself parallel)
        foreach (int j2 in WeightDims.Keys.Where(w => w > 0))
        {
            var ij = Idx[j2]; var blk = new Block { J2 = j2, Idx = ij, WeightDim = ij.Length, Pos = Enumerable.Repeat(-1, NV).ToArray() };
            for (int t = 0; t < ij.Length; t++) blk.Pos[ij[t]] = t;
            if (Idx.TryGetValue(j2 + 2, out var up))
            {
                var M = new long[up.Length, ij.Length];
                for (int r = 0; r < up.Length; r++) for (int xx = 0; xx < EP.C[up[r]].Length; xx++) M[r, blk.Pos[EP.C[up[r]][xx]]] = EP.V[up[r]][xx];
                var (ni, sc, free, rank) = Mp.ExactKernel(M); blk.Ni = ni; blk.Sc = sc; blk.Free = free; blk.RankEp = rank;
            }
            else { blk.Ni = Enumerable.Range(0, ij.Length).Select(a => Enumerable.Range(0, ij.Length).Select(t => t == a ? BigInteger.One : BigInteger.Zero).ToArray()).ToArray(); blk.Sc = Enumerable.Repeat(BigInteger.One, ij.Length).ToArray(); blk.Free = Enumerable.Range(0, ij.Length).ToArray(); }
            blk.Dim = blk.Ni.Length; foreach (var s in blk.Sc) blk.L = Mp.Lm(blk.L, s);
            blk.ColLists = Enumerable.Range(0, ij.Length).Select(t => Enumerable.Range(0, blk.Dim).Where(a => !blk.Ni[a][t].IsZero).Select(a => (a, blk.Ni[a][t] * (blk.L / blk.Sc[a]))).ToArray()).ToArray();
            Blocks[j2] = blk;
        }
    }

    /// <summary>Restriction of a weight-preserving operator (adapted basis) to U_j in the basis n_b; closure X n_b = sum_a X_r[a, b] n_a is verified exactly at every position.</summary>
    public RatMat Restrict(Block blk, SpM X, out bool closure)
    {
        int n = blk.Dim, dw = blk.WeightDim; var num = new BigInteger[n, n]; int bad = 0;
        Parallel.For(0, n, Report.PO, b =>
        {
            var y = new BigInteger[dw]; var nb = blk.Ni[b];
            for (int rp = 0; rp < dw; rp++)
            {
                int i = blk.Idx[rp]; BigInteger s = 0;
                for (int x = 0; x < X.C[i].Length; x++) { int cp = blk.Pos[X.C[i][x]]; if (cp < 0) { Interlocked.Increment(ref bad); continue; } if (!nb[cp].IsZero) s += X.V[i][x] * nb[cp]; }
                y[rp] = s;
            }
            for (int a = 0; a < n; a++) num[a, b] = y[blk.Free[a]] * (blk.L / blk.Sc[b]);
            for (int rp = 0; rp < dw; rp++) { BigInteger s = 0; foreach (var (a, v) in blk.ColLists[rp]) if (!y[blk.Free[a]].IsZero) s += y[blk.Free[a]] * v; if (s != y[rp] * blk.L) { Interlocked.Increment(ref bad); break; } }
        });
        closure = bad == 0; return new RatMat(num, X.Den * blk.L);
    }

    /// <summary>g_j(n_a, n_b) = n_a^T G' E_-^(2j) n_b up to one positive constant (G' = T^T G T in the adapted basis).</summary>
    public Q[,] FormOn(Block blk, SpM gAdapted)
    {
        int n = blk.Dim; var g = new Q[n, n];
        Parallel.For(0, n, Report.PO, b =>
        {
            var vec = new BigInteger[NV]; for (int t = 0; t < blk.WeightDim; t++) vec[blk.Idx[t]] = blk.Ni[b][t];
            int w = blk.J2;
            for (int step = 0; step < blk.J2; step++)
            {
                var nx = new BigInteger[NV];
                foreach (int i in Idx[w - 2]) { BigInteger s = 0; for (int x = 0; x < EM.C[i].Length; x++) { var f = vec[EM.C[i][x]]; if (!f.IsZero) s += EM.V[i][x] * f; } nx[i] = s; }
                vec = nx; w -= 2;
            }
            var gv = new BigInteger[blk.WeightDim];
            for (int t = 0; t < blk.WeightDim; t++) { int i = blk.Idx[t]; BigInteger s = 0; for (int x = 0; x < gAdapted.C[i].Length; x++) { var f = vec[gAdapted.C[i][x]]; if (!f.IsZero) s += gAdapted.V[i][x] * f; } gv[t] = s; }
            for (int a = 0; a < n; a++) { BigInteger s = 0; var na = blk.Ni[a]; for (int t = 0; t < blk.WeightDim; t++) if (!na[t].IsZero && !gv[t].IsZero) s += na[t] * gv[t]; g[a, b] = new Q(s, blk.Sc[a] * blk.Sc[b]); }
        });
        return g;
    }
}
