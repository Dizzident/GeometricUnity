using System.Numerics;
using Phase632;

namespace Phase636;

/// <summary>Exact inertia (n+, n-, n0) of integer symmetric matrices by symmetric fraction-free elimination.</summary>
public static class Sym
{
    public static long BigFallbacks;

    /// <summary>Connected components of the nonzero pattern of the given symmetric matrices on the index subset.</summary>
    public static List<int[]> Components(int[] idx, params long[][,] mats)
    {
        int n = idx.Length;
        var parent = new int[n];
        for (int i = 0; i < n; i++) parent[i] = i;
        int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                bool nz = false;
                foreach (var m in mats) if (m[idx[i], idx[j]] != 0) { nz = true; break; }
                if (nz) { int a = Find(i), b = Find(j); if (a != b) parent[a] = b; }
            }
        var groups = new Dictionary<int, List<int>>();
        for (int i = 0; i < n; i++)
        {
            int r = Find(i);
            if (!groups.TryGetValue(r, out var l)) groups[r] = l = [];
            l.Add(idx[i]);
        }
        return groups.Values.Select(l => l.ToArray()).ToList();
    }

    public static (long Pos, long Neg, long Zero) Inertia(long[,] m, int[] idx)
    {
        long pos = 0, neg = 0, zero = 0;
        foreach (var comp in Components(idx, m))
        {
            int n = comp.Length;
            if (n == 1) { long v = m[comp[0], comp[0]]; if (v > 0) pos++; else if (v < 0) neg++; else zero++; continue; }
            var flat = new long[n * n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) flat[i * n + j] = m[comp[i], comp[j]];
            (int p, int q) r;
            try { r = InertiaLong((long[])flat.Clone(), n); }
            catch (OverflowException)
            {
                Interlocked.Increment(ref BigFallbacks);
                var big = new BigInteger[n, n];
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) big[i, j] = flat[i * n + j];
                r = InertiaBig(big);
            }
            pos += r.p; neg += r.q; zero += n - r.p - r.q;
        }
        return (pos, neg, zero);
    }

    public static (long Pos, long Neg, long Zero) Inertia(long[,] m)
        => Inertia(m, Enumerable.Range(0, m.GetLength(0)).ToArray());

    /// <summary>
    /// Congruence elimination. Pivot on a nonzero diagonal entry p; the remaining matrix becomes |p| times the Schur
    /// complement (a positive multiple, so signs are preserved). If every remaining diagonal entry vanishes but an
    /// off-diagonal entry a_ij does not, the congruence e_i -> e_i + e_j makes the (i,i) entry 2 a_ij.
    /// </summary>
    private static (int, int) InertiaLong(long[] m, int n)
    {
        var act = new int[n];
        for (int i = 0; i < n; i++) act[i] = i;
        int cnt = n, pos = 0, neg = 0;
        while (cnt > 0)
        {
            int pi = -1; long best = long.MaxValue;
            for (int t = 0; t < cnt; t++)
            {
                long v = System.Math.Abs(m[act[t] * n + act[t]]);
                if (v != 0 && v < best) { best = v; pi = t; }
            }
            if (pi < 0)
            {
                for (int s = 0; s < cnt && pi < 0; s++)
                    for (int t = s + 1; t < cnt; t++)
                    {
                        int i = act[s], j = act[t];
                        if (m[i * n + j] == 0) continue;
                        for (int u = 0; u < cnt; u++) m[i * n + act[u]] = checked(m[i * n + act[u]] + m[j * n + act[u]]);
                        for (int u = 0; u < cnt; u++) m[act[u] * n + i] = checked(m[act[u] * n + i] + m[act[u] * n + j]);
                        pi = s; break;
                    }
                if (pi < 0) break;
            }
            int k = act[pi];
            long p = m[k * n + k];
            if (p > 0) pos++; else neg++;
            act[pi] = act[--cnt];
            long ap = System.Math.Abs(p), sg = p > 0 ? 1 : -1, max = 0;
            for (int s = 0; s < cnt; s++)
            {
                int r = act[s];
                long x = sg * m[r * n + k];
                for (int t = s; t < cnt; t++)
                {
                    int c = act[t];
                    long v = checked(ap * m[r * n + c] - x * m[k * n + c]);
                    m[r * n + c] = v; m[c * n + r] = v;
                    long av = v < 0 ? -v : v;
                    if (av > max) max = av;
                }
            }
            if (max > (1L << 26))
            {
                long g = 0;
                for (int s = 0; s < cnt && g != 1; s++)
                    for (int t = s; t < cnt; t++) { long v = m[act[s] * n + act[t]]; if (v != 0) { g = Lin.Gcd(g, v); if (g == 1) break; } }
                if (g > 1)
                    for (int s = 0; s < cnt; s++)
                        for (int t = 0; t < cnt; t++) m[act[s] * n + act[t]] /= g;
            }
        }
        return (pos, neg);
    }

    public static (int Pos, int Neg) InertiaBig(BigInteger[,] m)
    {
        int n = m.GetLength(0);
        var act = new int[n];
        for (int i = 0; i < n; i++) act[i] = i;
        int cnt = n, pos = 0, neg = 0;
        while (cnt > 0)
        {
            int pi = -1; BigInteger best = 0;
            for (int t = 0; t < cnt; t++)
            {
                BigInteger v = BigInteger.Abs(m[act[t], act[t]]);
                if (!v.IsZero && (pi < 0 || v < best)) { best = v; pi = t; }
            }
            if (pi < 0)
            {
                for (int s = 0; s < cnt && pi < 0; s++)
                    for (int t = s + 1; t < cnt; t++)
                    {
                        int i = act[s], j = act[t];
                        if (m[i, j].IsZero) continue;
                        for (int u = 0; u < cnt; u++) m[i, act[u]] += m[j, act[u]];
                        for (int u = 0; u < cnt; u++) m[act[u], i] += m[act[u], j];
                        pi = s; break;
                    }
                if (pi < 0) break;
            }
            int k = act[pi];
            BigInteger p = m[k, k];
            if (p.Sign > 0) pos++; else neg++;
            act[pi] = act[--cnt];
            BigInteger ap = BigInteger.Abs(p), g = 0;
            int sg = p.Sign;
            for (int s = 0; s < cnt; s++)
            {
                int r = act[s];
                BigInteger x = sg * m[r, k];
                for (int t = s; t < cnt; t++)
                {
                    int c = act[t];
                    BigInteger v = ap * m[r, c] - x * m[k, c];
                    m[r, c] = v; m[c, r] = v;
                    if (!v.IsZero && !g.IsOne) g = BigInteger.GreatestCommonDivisor(g, v);
                }
            }
            if (g > BigInteger.One)
                for (int s = 0; s < cnt; s++)
                    for (int t = 0; t < cnt; t++) m[act[s], act[t]] /= g;
        }
        return (pos, neg);
    }

    /// <summary>
    /// Independent method: characteristic polynomial by Faddeev-LeVerrier (exact integers), then Descartes' rule,
    /// which is exact for a real symmetric matrix because all roots are real.
    /// </summary>
    public static (int Pos, int Neg, int Zero) InertiaByCharPoly(long[,] a, int[] idx)
    {
        int n = idx.Length;
        var A = new BigInteger[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) A[i, j] = a[idx[i], idx[j]];
        var c = new BigInteger[n + 1]; // p(x) = sum c[k] x^k, c[n] = 1
        c[n] = 1;
        var M = new BigInteger[n, n];
        for (int k = 1; k <= n; k++)
        {
            // M_k = A (M_(k-1) + c[n-k+1] I), with M_0 = 0
            var T = new BigInteger[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) T[i, j] = M[i, j] + (i == j ? c[n - k + 1] : 0);
            var N = new BigInteger[n, n];
            for (int i = 0; i < n; i++)
                for (int l = 0; l < n; l++)
                {
                    if (A[i, l].IsZero) continue;
                    for (int j = 0; j < n; j++) N[i, j] += A[i, l] * T[l, j];
                }
            BigInteger tr = 0;
            for (int i = 0; i < n; i++) tr += N[i, i];
            c[n - k] = BigInteger.Divide(-tr, k);
            if (!(c[n - k] * k + tr).IsZero) throw new InvalidOperationException("Faddeev-LeVerrier division not exact");
            M = N;
        }
        int zero = 0;
        while (zero < n && c[zero].IsZero) zero++;
        int Changes(Func<int, BigInteger> coef)
        {
            int ch = 0, last = 0;
            for (int k = n; k >= 0; k--) { int s = coef(k).Sign; if (s == 0) continue; if (last != 0 && s != last) ch++; last = s; }
            return ch;
        }
        int posRoots = Changes(k => c[k]);
        int negRoots = Changes(k => (k & 1) == 0 ? c[k] : -c[k]);
        if (posRoots + negRoots + zero != n) throw new InvalidOperationException("Descartes counts do not add up");
        return (posRoots, negRoots, zero);
    }

    public static List<BigInteger[]> NullspaceBig(List<long[]> rows, int nc)
    {
        var basis = Lin.Rref(rows.Select(r => r.Select(v => (BigInteger)v).ToArray()), nc);
        var pivCol = new int[basis.Count];
        var isPivot = new bool[nc];
        for (int r = 0; r < basis.Count; r++)
        {
            int c = 0;
            while (basis[r][c].IsZero) c++;
            pivCol[r] = c; isPivot[c] = true;
        }
        var kernel = new List<BigInteger[]>();
        for (int f = 0; f < nc; f++)
        {
            if (isPivot[f]) continue;
            BigInteger l = 1;
            for (int r = 0; r < basis.Count; r++)
                if (!basis[r][f].IsZero) { var d = basis[r][pivCol[r]]; l = l / BigInteger.GreatestCommonDivisor(l, d) * d; }
            var v = new BigInteger[nc];
            v[f] = l;
            for (int r = 0; r < basis.Count; r++)
                if (!basis[r][f].IsZero) v[pivCol[r]] = -basis[r][f] * (l / basis[r][pivCol[r]]);
            kernel.Add(v);
        }
        return kernel;
    }

    /// <summary>
    /// Inertia of the quadratic form r restricted to ker(m0), both restricted to the index subset first.
    /// Returns the inertia on the kernel and the kernel dimension.
    /// </summary>
    public static (long Pos, long Neg, long Zero, long KerDim) OnKernel(long[,] m0, long[,] r, int[] idx)
    {
        long pos = 0, neg = 0, zero = 0, ker = 0;
        foreach (var comp in Components(idx, m0, r))
        {
            int n = comp.Length;
            var rows = new List<long[]>(n);
            for (int i = 0; i < n; i++)
            {
                var row = new long[n];
                bool any = false;
                for (int j = 0; j < n; j++) { row[j] = m0[comp[i], comp[j]]; any |= row[j] != 0; }
                if (any) rows.Add(row);
            }
            List<BigInteger[]> kernel;
            if (rows.Count == 0)
            {
                kernel = [];
                for (int f = 0; f < n; f++) { var v = new BigInteger[n]; v[f] = 1; kernel.Add(v); }
            }
            else
            {
                try { kernel = Lin.Nullspace(rows, n).Select(v => v.Select(x => (BigInteger)x).ToArray()).ToList(); }
                catch (OverflowException) { Interlocked.Increment(ref BigFallbacks); kernel = NullspaceBig(rows, n); }
            }
            int kd = kernel.Count;
            if (kd == 0) continue;
            ker += kd;
            // R v_j
            var rv = new BigInteger[kd][];
            for (int a = 0; a < kd; a++)
            {
                rv[a] = new BigInteger[n];
                for (int i = 0; i < n; i++)
                {
                    BigInteger s = 0;
                    for (int j = 0; j < n; j++) { long e = r[comp[i], comp[j]]; if (e != 0 && !kernel[a][j].IsZero) s += e * kernel[a][j]; }
                    rv[a][i] = s;
                }
            }
            var rk = new BigInteger[kd, kd];
            for (int a = 0; a < kd; a++)
                for (int b = a; b < kd; b++)
                {
                    BigInteger s = 0;
                    for (int i = 0; i < n; i++) if (!kernel[a][i].IsZero) s += kernel[a][i] * rv[b][i];
                    rk[a, b] = s; rk[b, a] = s;
                }
            var (p, q) = InertiaBig(rk);
            pos += p; neg += q; zero += kd - p - q;
        }
        return (pos, neg, zero, ker);
    }
}
