using System.Numerics;

namespace P664;

/// <summary>Sparse integer matrix (exact, checked 64-bit arithmetic).</summary>
public sealed class Sp
{
    public readonly int R, C;
    public readonly int[][] Ci;
    public readonly long[][] Vi;
    public Sp(int r, int c, int[][] ci, long[][] vi) { R = r; C = c; Ci = ci; Vi = vi; }

    public static Sp FromRows(int r, int c, Dictionary<int, long>[] rows)
    {
        var ci = new int[r][]; var vi = new long[r][];
        for (int i = 0; i < r; i++)
        {
            var e = rows[i].Where(kv => kv.Value != 0).OrderBy(kv => kv.Key).ToArray();
            ci[i] = e.Select(kv => kv.Key).ToArray(); vi[i] = e.Select(kv => kv.Value).ToArray();
        }
        return new Sp(r, c, ci, vi);
    }
    public static Sp Zero(int r, int c) => new(r, c, Enumerable.Range(0, r).Select(_ => Array.Empty<int>()).ToArray(), Enumerable.Range(0, r).Select(_ => Array.Empty<long>()).ToArray());
    public static Sp Id(int n, long s = 1) => new(n, n, Enumerable.Range(0, n).Select(i => new[] { i }).ToArray(), Enumerable.Range(0, n).Select(_ => new[] { s }).ToArray());
    public bool IsZero => Vi.All(v => v.Length == 0);
    public long Nnz => Vi.Sum(v => (long)v.Length);

    public static Sp operator *(Sp a, Sp b)
    {
        if (a.C != b.R) throw new ArgumentException("shape");
        var ci = new int[a.R][]; var vi = new long[a.R][];
        var acc = new long[b.C]; var mark = new bool[b.C]; var touched = new List<int>();
        for (int i = 0; i < a.R; i++)
        {
            touched.Clear();
            var ac = a.Ci[i]; var av = a.Vi[i];
            for (int t = 0; t < ac.Length; t++)
            {
                int k = ac[t]; long x = av[t];
                var bc = b.Ci[k]; var bv = b.Vi[k];
                for (int u = 0; u < bc.Length; u++)
                {
                    int j = bc[u];
                    if (!mark[j]) { mark[j] = true; touched.Add(j); }
                    acc[j] = checked(acc[j] + x * bv[u]);
                }
            }
            touched.Sort();
            var lc = new List<int>(); var lv = new List<long>();
            foreach (int j in touched)
            {
                if (acc[j] != 0) { lc.Add(j); lv.Add(acc[j]); }
                acc[j] = 0; mark[j] = false;
            }
            ci[i] = lc.ToArray(); vi[i] = lv.ToArray();
        }
        return new Sp(a.R, b.C, ci, vi);
    }
    public static Sp Lin(Sp a, long ca, Sp b, long cb)
    {
        if (a.R != b.R || a.C != b.C) throw new ArgumentException("shape");
        var rows = new Dictionary<int, long>[a.R];
        for (int i = 0; i < a.R; i++)
        {
            var d = new Dictionary<int, long>();
            for (int t = 0; t < a.Ci[i].Length; t++) d[a.Ci[i][t]] = checked(ca * a.Vi[i][t]);
            for (int t = 0; t < b.Ci[i].Length; t++) { d.TryGetValue(b.Ci[i][t], out var o); d[b.Ci[i][t]] = checked(o + cb * b.Vi[i][t]); }
            rows[i] = d;
        }
        return FromRows(a.R, a.C, rows);
    }
    public static Sp operator +(Sp a, Sp b) => Lin(a, 1, b, 1);
    public static Sp operator -(Sp a, Sp b) => Lin(a, 1, b, -1);
    public Sp Scale(long s) => new(R, C, Ci, Vi.Select(v => v.Select(x => checked(x * s)).ToArray()).ToArray());
    public Sp T()
    {
        var rows = Enumerable.Range(0, C).Select(_ => new Dictionary<int, long>()).ToArray();
        for (int i = 0; i < R; i++) for (int t = 0; t < Ci[i].Length; t++) rows[Ci[i][t]][i] = Vi[i][t];
        return FromRows(C, R, rows);
    }
    public bool Same(Sp o) => (this - o).IsZero;
    public long Trace() { long s = 0; for (int i = 0; i < R; i++) { int t = Array.BinarySearch(Ci[i], i); if (t >= 0) s += Vi[i][t]; } return s; }
    public bool IsDiagonal => Enumerable.Range(0, R).All(i => Ci[i].All(j => j == i));
    public long Get(int i, int j) { int t = Array.BinarySearch(Ci[i], j); return t >= 0 ? Vi[i][t] : 0; }
    /// <summary>Submatrix with the listed rows and columns.</summary>
    public Sp Sub(IList<int> rows, IList<int> cols)
    {
        var map = new int[C];
        Array.Fill(map, -1);
        for (int j = 0; j < cols.Count; j++) map[cols[j]] = j;
        var rs = new Dictionary<int, long>[rows.Count];
        for (int i = 0; i < rows.Count; i++)
        {
            var d = new Dictionary<int, long>();
            int r = rows[i];
            for (int t = 0; t < Ci[r].Length; t++) { int j = map[Ci[r][t]]; if (j >= 0) d[j] = Vi[r][t]; }
            rs[i] = d;
        }
        return FromRows(rows.Count, cols.Count, rs);
    }
    /// <summary>Assemble from a grid of equally sized blocks (null = zero block).</summary>
    public static Sp Block(int br, int bc, int r, int c, Func<int, int, Sp?> f)
    {
        var rows = Enumerable.Range(0, br * r).Select(_ => new Dictionary<int, long>()).ToArray();
        for (int a = 0; a < br; a++)
            for (int b = 0; b < bc; b++)
            {
                var m = f(a, b);
                if (m == null) continue;
                if (m.R != r || m.C != c) throw new ArgumentException("block shape");
                for (int i = 0; i < r; i++) for (int t = 0; t < m.Ci[i].Length; t++) rows[a * r + i][b * c + m.Ci[i][t]] = m.Vi[i][t];
            }
        return FromRows(br * r, bc * c, rows);
    }
    public static Sp HStack(params Sp[] ms) => Block(1, ms.Length, ms[0].R, ms[0].C, (_, b) => ms[b]);
    public static Sp VStack(params Sp[] ms) => Block(ms.Length, 1, ms[0].R, ms[0].C, (a, _) => ms[a]);
    /// <summary>Entrywise (Frobenius) dot product.</summary>
    public static BigInteger Dot(Sp a, Sp b)
    {
        BigInteger s = 0;
        for (int i = 0; i < a.R; i++)
        {
            int t = 0, u = 0;
            var ac = a.Ci[i]; var bc = b.Ci[i];
            while (t < ac.Length && u < bc.Length)
            {
                if (ac[t] == bc[u]) { s += (BigInteger)a.Vi[i][t] * b.Vi[i][u]; t++; u++; }
                else if (ac[t] < bc[u]) t++; else u++;
            }
        }
        return s;
    }
    public long[,] Dense()
    {
        var m = new long[R, C];
        for (int i = 0; i < R; i++) for (int t = 0; t < Ci[i].Length; t++) m[i, Ci[i][t]] = Vi[i][t];
        return m;
    }
}

public sealed class RankResult
{
    public int RankModP;            // lower bound for the rational rank
    public int CertifiedKernel;     // dimension of an exactly verified integer kernel (upper bound cols - this)
    public int Cols;
    public bool Exact => RankModP == Cols || RankModP + CertifiedKernel == Cols;
    public int Rank => RankModP;
    public string Note => RankModP == Cols ? "exact: full column rank mod p is a lower bound that meets the upper bound"
        : Exact ? $"exact: rank mod p = {RankModP} (lower bound) and an exactly verified rational kernel of dimension {CertifiedKernel} (upper bound)"
        : $"rank mod p = {RankModP} ONLY (kernel certificate found {CertifiedKernel} of {Cols - RankModP} vectors)";
}

public static class ModRank
{
    public const long P = 2147483647L;
    private static long Inv(long a) { long r = 1, b = ((a % P) + P) % P; long e = P - 2; while (e > 0) { if ((e & 1) == 1) r = r * b % P; b = b * b % P; e >>= 1; } return r; }

    /// <summary>Rank mod p plus an attempt to certify the kernel exactly by rational reconstruction of the reduced echelon form.</summary>
    public static RankResult Rank(Sp src, bool certify = true)
    {
        int rows = src.R, cols = src.C;
        var m = new long[rows][];
        for (int i = 0; i < rows; i++)
        {
            m[i] = new long[cols];
            for (int t = 0; t < src.Ci[i].Length; t++) m[i][src.Ci[i][t]] = ((src.Vi[i][t] % P) + P) % P;
        }
        var piv = new List<int>();
        int r = 0;
        for (int c = 0; c < cols && r < rows; c++)
        {
            int p = -1;
            for (int i = r; i < rows; i++) if (m[i][c] != 0) { p = i; break; }
            if (p < 0) continue;
            (m[r], m[p]) = (m[p], m[r]);
            long inv = Inv(m[r][c]);
            var mr = m[r];
            for (int j = c; j < cols; j++) if (mr[j] != 0) mr[j] = mr[j] * inv % P;
            var nz = new List<int>();
            for (int j = c; j < cols; j++) if (mr[j] != 0) nz.Add(j);
            for (int i = 0; i < rows; i++)
            {
                if (i == r) continue;
                long f = m[i][c];
                if (f == 0) continue;
                var mi = m[i];
                foreach (int j in nz) { long v = mi[j] - f * mr[j] % P; mi[j] = v < 0 ? v + P : v; }
            }
            piv.Add(c); r++;
        }
        var res = new RankResult { RankModP = r, Cols = cols };
        if (r == cols || !certify) return res;
        // kernel certificate
        var isPiv = new bool[cols];
        foreach (int c in piv) isPiv[c] = true;
        int ok = 0;
        for (int f = 0; f < cols; f++)
        {
            if (isPiv[f]) continue;
            var num = new BigInteger[cols]; var den = new BigInteger[cols];
            bool good = true;
            BigInteger lcm = 1;
            for (int j = 0; j < cols; j++) { num[j] = 0; den[j] = 1; }
            num[f] = 1;
            for (int i = 0; i < piv.Count && good; i++)
            {
                long v = m[i][f];
                if (v == 0) continue;
                if (!Reconstruct((P - v) % P, out long nn, out long dd)) { good = false; break; }
                num[piv[i]] = nn; den[piv[i]] = dd;
                lcm = lcm * dd / BigInteger.GreatestCommonDivisor(lcm, dd);
            }
            if (!good) continue;
            var vec = new BigInteger[cols];
            for (int j = 0; j < cols; j++) vec[j] = num[j] * (lcm / den[j]);
            bool zero = true;
            for (int i = 0; i < rows && zero; i++)
            {
                BigInteger s = 0;
                for (int t = 0; t < src.Ci[i].Length; t++) s += src.Vi[i][t] * vec[src.Ci[i][t]];
                if (!s.IsZero) zero = false;
            }
            if (zero) ok++;
        }
        res.CertifiedKernel = ok;
        return res;
    }

    /// <summary>Rational reconstruction a = n/d mod p with |n|, d below sqrt(p/2).</summary>
    private static bool Reconstruct(long a, out long n, out long d)
    {
        long bound = 32767;
        long r0 = P, r1 = a, s0 = 0, s1 = 1;
        while (r1 > bound) { long q = r0 / r1; (r0, r1) = (r1, r0 - q * r1); (s0, s1) = (s1, s0 - q * s1); }
        n = r1; d = s1;
        if (d < 0) { d = -d; n = -n; }
        return d != 0 && d <= bound;
    }
}

/// <summary>Explicit Cl(7,7): 128 x 128 integer gamma matrices (signed permutations), same construction as the exploration.</summary>
public static class Cl14
{
    public const int N = 128, D = 14;
    public static readonly Sp[] G = new Sp[D];      // Gamma_a (lower)
    public static readonly Sp[] Gu = new Sp[D];     // Gamma^a
    public static readonly int[] Eta = new int[D];
    public static readonly Sp Id = Sp.Id(N);
    public static readonly Sp Chi, C;
    public static readonly List<int> Ip = new(), Im = new();
    public static readonly int SC;                  // C Gamma_a = SC Gamma_a^T C

    static Cl14()
    {
        // index bits: factor 0 is the most significant bit
        for (int j = 0; j < 7; j++)
        {
            foreach (bool isEps in new[] { false, true })
            {
                var rows = Enumerable.Range(0, N).Select(_ => new Dictionary<int, long>()).ToArray();
                for (int col = 0; col < N; col++)
                {
                    int sign = 1;
                    for (int i = 0; i < j; i++) if (((col >> (6 - i)) & 1) == 1) sign = -sign;
                    int bj = (col >> (6 - j)) & 1;
                    // sx: |b> -> |1-b> ; eps = [[0,1],[-1,0]]: |0> -> -|1>, |1> -> +|0>
                    if (isEps && bj == 0) sign = -sign;
                    int row = col ^ (1 << (6 - j));
                    rows[row][col] = sign;
                }
                int a = 2 * j + (isEps ? 1 : 0);
                G[a] = Sp.FromRows(N, N, rows);
                Eta[a] = isEps ? -1 : 1;
                Gu[a] = G[a].Scale(Eta[a]);
            }
        }
        var chi = Id;
        foreach (var g in G) chi = chi * g;
        Chi = chi;
        for (int i = 0; i < N; i++) { if (Chi.Get(i, i) == 1) Ip.Add(i); else Im.Add(i); }
        var c = Id;
        for (int a = 0; a < D; a++) if (G[a].Same(G[a].T().Scale(-1))) c = c * G[a];
        C = c;
        SC = (C * G[0]).Same(G[0].T() * C) ? 1 : -1;
    }

    public static List<int> Idx(List<int> ch) { var l = new List<int>(); for (int a = 0; a < D; a++) foreach (int i in ch) l.Add(a * N + i); return l; }
    public static Sp Blk(Func<int, int, Sp?> f) => Sp.Block(D, D, N, N, f);
    /// <summary>pslash = p_a Gamma^a.</summary>
    public static Sp PSlash(long[] p) { var s = Sp.Zero(N, N); for (int a = 0; a < D; a++) if (p[a] != 0) s = Sp.Lin(s, 1, Gu[a], p[a]); return s; }
    public static long PSq(long[] p) { long s = 0; for (int a = 0; a < D; a++) s += Eta[a] * p[a] * p[a]; return s; }
    /// <summary>2 J_ab on Lambda^1 (x) S: vector part plus spinor part (integers).</summary>
    public static Sp TwoJ(int a, int b)
    {
        var s = G[a] * G[b];
        var spin = Blk((x, y) => x == y ? s : null);
        var rows = Enumerable.Range(0, D * N).Select(_ => new Dictionary<int, long>()).ToArray();
        for (int i = 0; i < N; i++) { rows[a * N + i][b * N + i] = 2 * Eta[a]; rows[b * N + i][a * N + i] = -2 * Eta[b]; }
        return spin + Sp.FromRows(D * N, D * N, rows);
    }
}
