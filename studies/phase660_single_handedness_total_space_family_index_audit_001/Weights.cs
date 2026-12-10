using System.Numerics;

namespace Phase660;

/// <summary>
/// Weight multisets of so(14,C) in doubled integer coordinates (a spinor weight is (+-1,...), a vector weight +-2 e_k),
/// and exact irreducible multiplicities by the Weyl alternating sum
/// mult(lambda) = sum_w sgn(w) M(lambda + rho - w rho).
/// </summary>
public static class Wt
{
    public const int R = 7;
    private const long Base = 128, Off = 64;
    public static readonly long OffsetAll = Enumerable.Range(0, R).Aggregate(0L, (a, k) => a + Off * Pow(k));
    private static long Pow(int k) { long p = 1; for (int i = 0; i < k; i++) p *= Base; return p; }

    public static long Enc(int[] w)
    {
        long key = 0;
        for (int k = R - 1; k >= 0; k--) { if (w[k] < -60 || w[k] > 60) throw new InvalidOperationException("weight out of range"); key = key * Base + (w[k] + Off); }
        return key;
    }
    public static long EncDelta(int[] d)
    {
        long key = 0;
        for (int k = R - 1; k >= 0; k--) key = key * Base + d[k];
        return key;
    }
    public static int[] Dec(long key)
    {
        var w = new int[R];
        for (int k = 0; k < R; k++) { w[k] = (int)(key % Base) - (int)Off; key /= Base; }
        return w;
    }

    public static Dictionary<long, long> Tensor(Dictionary<long, long> a, Dictionary<long, long> b)
    {
        var r = new Dictionary<long, long>();
        foreach (var (ka, va) in a)
            foreach (var (kb, vb) in b)
            {
                long k = ka + kb - OffsetAll;
                r[k] = r.GetValueOrDefault(k) + va * vb;
            }
        return r;
    }
    public static Dictionary<long, long> Sum(Dictionary<long, long> a, Dictionary<long, long> b, long cb = 1)
    {
        var r = new Dictionary<long, long>(a);
        foreach (var (k, v) in b) { long x = r.GetValueOrDefault(k) + cb * v; if (x == 0) r.Remove(k); else r[k] = x; }
        return r;
    }
    /// <summary>Adams operation psi^2: every weight doubled.</summary>
    public static Dictionary<long, long> Doubled(Dictionary<long, long> a)
    {
        var r = new Dictionary<long, long>();
        foreach (var (k, v) in a) { var w = Dec(k).Select(x => 2 * x).ToArray(); long kk = Enc(w); r[kk] = r.GetValueOrDefault(kk) + v; }
        return r;
    }
    public static Dictionary<long, long> Half(Dictionary<long, long> a)
    {
        var r = new Dictionary<long, long>();
        foreach (var (k, v) in a) { if (v % 2 != 0) throw new InvalidOperationException("odd multiplicity"); if (v != 0) r[k] = v / 2; }
        return r;
    }
    public static Dictionary<long, long> Sym2(Dictionary<long, long> a) => Half(Sum(Tensor(a, a), Doubled(a)));
    public static Dictionary<long, long> Alt2(Dictionary<long, long> a) => Half(Sum(Tensor(a, a), Doubled(a), -1));
    public static long Count(Dictionary<long, long> a) => a.Values.Sum();
}

/// <summary>A product of D_m Weyl groups acting on disjoint index blocks of the 7 coordinates.</summary>
public sealed class WeylGroup
{
    public readonly int[][] Blocks;
    public readonly long[] Delta;   // encoded rho - w rho
    public readonly int[] Sign;
    public readonly int[] Rho = new int[Wt.R];

    public WeylGroup(params int[][] blocks)
    {
        Blocks = blocks;
        var deltas = new List<(int[] D, int S)> { (new int[Wt.R], 1) };
        foreach (var b in blocks)
        {
            int m = b.Length;
            var rho = Enumerable.Range(0, m).Select(i => 2 * (m - 1 - i)).ToArray();
            for (int i = 0; i < m; i++) Rho[b[i]] = rho[i];
            var local = new List<(int[] D, int S)>();
            foreach (var perm in Perms(m))
            {
                int ps = PermSign(perm);
                for (int mask = 0; mask < 1 << m; mask++)
                {
                    if (BitOperations.PopCount((uint)mask) % 2 != 0) continue;
                    var d = new int[Wt.R];
                    for (int i = 0; i < m; i++)
                    {
                        int v = rho[perm[i]] * ((mask >> i & 1) == 1 ? -1 : 1);   // (w rho)_i
                        d[b[i]] = rho[i] - v;
                    }
                    local.Add((d, ps));
                }
            }
            var next = new List<(int[] D, int S)>(deltas.Count * local.Count);
            foreach (var (d0, s0) in deltas)
                foreach (var (d1, s1) in local)
                {
                    var d = new int[Wt.R];
                    for (int k = 0; k < Wt.R; k++) d[k] = d0[k] + d1[k];
                    next.Add((d, s0 * s1));
                }
            deltas = next;
        }
        Delta = deltas.Select(x => Wt.EncDelta(x.D)).ToArray();
        Sign = deltas.Select(x => x.S).ToArray();
    }

    public int Order => Delta.Length;

    private static IEnumerable<int[]> Perms(int m)
    {
        var p = Enumerable.Range(0, m).ToArray();
        while (true)
        {
            yield return (int[])p.Clone();
            int i = m - 2;
            while (i >= 0 && p[i] > p[i + 1]) i--;
            if (i < 0) yield break;
            int j = m - 1;
            while (p[j] < p[i]) j--;
            (p[i], p[j]) = (p[j], p[i]);
            Array.Reverse(p, i + 1, m - i - 1);
        }
    }
    private static int PermSign(int[] p)
    {
        int s = 1;
        for (int i = 0; i < p.Length; i++) for (int j = i + 1; j < p.Length; j++) if (p[i] > p[j]) s = -s;
        return s;
    }

    public bool IsDominant(int[] w)
    {
        foreach (var b in Blocks)
        {
            for (int i = 0; i + 1 < b.Length - 1; i++) if (w[b[i]] < w[b[i + 1]]) return false;
            if (b.Length >= 2 && w[b[^2]] < System.Math.Abs(w[b[^1]])) return false;
        }
        // coordinates outside every block must vanish for the weight to be handled
        return true;
    }

    public long Mult(Dictionary<long, long> m, int[] lambda)
    {
        long key = Wt.Enc(lambda), r = 0;
        for (int i = 0; i < Delta.Length; i++)
            if (m.TryGetValue(key + Delta[i], out long v)) r += Sign[i] * v;
        return r;
    }

    public BigInteger Dim(int[] lambda)
    {
        BigInteger num = 1, den = 1;
        foreach (var b in Blocks)
            for (int i = 0; i < b.Length; i++)
                for (int j = i + 1; j < b.Length; j++)
                {
                    int li = lambda[b[i]] + Rho[b[i]], lj = lambda[b[j]] + Rho[b[j]];
                    num *= (li - lj) * (BigInteger)(li + lj);
                    den *= (Rho[b[i]] - Rho[b[j]]) * (BigInteger)(Rho[b[i]] + Rho[b[j]]);
                }
        if (num % den != 0) throw new InvalidOperationException("non-integral dimension");
        return num / den;
    }

    /// <summary>All irreducible constituents (highest weight, multiplicity, dimension); throws when the dimensions do not add up.</summary>
    public List<(int[] Hw, long Mult, BigInteger Dim)> Decompose(Dictionary<long, long> m)
    {
        var res = new List<(int[], long, BigInteger)>();
        BigInteger total = 0;
        foreach (var key in m.Keys.OrderByDescending(k => k))
        {
            var w = Wt.Dec(key);
            if (!IsDominant(w)) continue;
            long mu = Mult(m, w);
            if (mu == 0) continue;
            if (mu < 0) throw new InvalidOperationException("negative multiplicity");
            var d = Dim(w);
            res.Add((w, mu, d));
            total += mu * d;
        }
        if (total != Wt.Count(m)) throw new InvalidOperationException($"dimension mismatch {total} vs {Wt.Count(m)}");
        return res;
    }
}
