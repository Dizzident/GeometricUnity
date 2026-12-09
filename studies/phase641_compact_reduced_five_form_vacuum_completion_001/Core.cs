using System.Numerics;
using Phase633;

namespace Phase641;

/// <summary>Five-forms on R^10 in the monomial basis e_I (|I| = 5), Euclidean inner product.</summary>
public static class F5
{
    public const int N = 10;
    public static readonly int[] Masks = Enumerable.Range(0, 1 << N).Where(m => BitOperations.PopCount((uint)m) == 5).ToArray();
    public static readonly int[] IndexOf = BuildIndex();
    public const int Dim = 252;

    private static int[] BuildIndex()
    {
        var ix = Enumerable.Repeat(-1, 1 << N).ToArray();
        for (int i = 0; i < Masks.Length; i++) ix[Masks[i]] = i;
        return ix;
    }

    public static int MaskOf(IEnumerable<int> idx) => idx.Aggregate(0, (m, i) => m | (1 << i));

    public static int[] Bits(int mask) => Enumerable.Range(0, N).Where(i => ((mask >> i) & 1) != 0).ToArray();

    /// <summary>Sign of the permutation sorting a sequence of distinct indices; 0 if an index repeats.</summary>
    public static int SortSign(IReadOnlyList<int> seq)
    {
        int inv = 0;
        for (int i = 0; i < seq.Count; i++)
            for (int j = i + 1; j < seq.Count; j++)
            {
                if (seq[i] == seq[j]) return 0;
                if (seq[i] > seq[j]) inv++;
            }
        return inv % 2 == 0 ? 1 : -1;
    }

    /// <summary>v += coef * e_{seq[0]} ^ ... ^ e_{seq[4]}.</summary>
    public static void AddWedge(long[] v, IReadOnlyList<int> seq, long coef)
    {
        int s = SortSign(seq);
        if (s == 0) return;
        v[IndexOf[MaskOf(seq)]] += s * coef;
    }

    public static long[] Wedge(params int[] seq)
    {
        var v = new long[Dim];
        AddWedge(v, seq, 1);
        return v;
    }

    /// <summary>
    /// Sparse action on Lambda^5 of L_ab = E_ab - E_ba (e_b -> e_a, e_a -> -e_b), as (row, col, sign).
    /// </summary>
    public static (int r, int c, int s)[] L(int a, int b)
    {
        var list = new List<(int, int, int)>();
        for (int col = 0; col < Dim; col++)
        {
            int m = Masks[col];
            bool ha = ((m >> a) & 1) != 0, hb = ((m >> b) & 1) != 0;
            if (ha == hb) continue;
            int lo = System.Math.Min(a, b), hi = System.Math.Max(a, b);
            int between = BitOperations.PopCount((uint)(m & ((1 << hi) - 1) & ~((1 << (lo + 1)) - 1)));
            int sign = between % 2 == 0 ? 1 : -1;
            int m2 = m ^ (1 << a) ^ (1 << b);
            // hb: replace b by a (+);  ha: replace a by b (-)
            list.Add((IndexOf[m2], col, hb ? sign : -sign));
        }
        return list.ToArray();
    }

    public static long Dot(long[] a, long[] b)
    {
        long t = 0;
        for (int i = 0; i < a.Length; i++) t += a[i] * b[i];
        return t;
    }

    /// <summary>
    /// Real and imaginary parts of the wedge product of complex one-forms; each factor is a list of
    /// (index, coefficient) terms.
    /// </summary>
    public static (long[] re, long[] im) ComplexProduct(IReadOnlyList<(int idx, Gi coef)[]> factors)
    {
        var re = new long[Dim];
        var im = new long[Dim];
        var seq = new int[factors.Count];
        void Rec(int k, Gi c)
        {
            if (k == factors.Count)
            {
                AddWedge(re, seq, c.Re);
                AddWedge(im, seq, c.Im);
                return;
            }
            foreach (var (idx, coef) in factors[k]) { seq[k] = idx; Rec(k + 1, c * coef); }
        }
        Rec(0, Gi.One);
        return (re, im);
    }

    /// <summary>The factor e_{2k} + i s e_{2k+1}.</summary>
    public static (int, Gi)[] Z(int k, int s) => new[] { (2 * k, Gi.One), (2 * k + 1, new Gi(0, s)) };

    /// <summary>Hodge star of R^6 applied to the R^6 three-form factor of a (3,2)-type five-form.</summary>
    public static long[] Star6(long[] v)
    {
        var r = new long[Dim];
        for (int i = 0; i < Dim; i++)
        {
            if (v[i] == 0) continue;
            int m = Masks[i], a = m & 63, b = m & ~63;
            if (BitOperations.PopCount((uint)a) != 3) throw new InvalidOperationException("Star6 needs a (3,2)-type form");
            int ac = 63 & ~a;
            int s = SortSign(Bits(a).Concat(Bits(ac)).ToArray());
            r[IndexOf[ac | b]] += s * v[i];
        }
        return r;
    }

    /// <summary>Hodge star of R^10 on five-forms (Euclidean).</summary>
    public static long[] Star10(long[] v)
    {
        var r = new long[Dim];
        for (int i = 0; i < Dim; i++)
        {
            if (v[i] == 0) continue;
            int m = Masks[i], mc = 1023 & ~m;
            int s = SortSign(Bits(m).Concat(Bits(mc)).ToArray());
            r[IndexOf[mc]] += s * v[i];
        }
        return r;
    }
}

/// <summary>Rectangular complex matrix with 64-bit integer entries.</summary>
public sealed class CM
{
    public readonly int R, C;
    public readonly long[] Re, Im;

    public CM(int r, int c) { R = r; C = c; Re = new long[r * c]; Im = new long[r * c]; }

    public static CM Mul(CM a, CM b)
    {
        if (a.C != b.R) throw new ArgumentException("shape");
        var r = new CM(a.R, b.C);
        for (int i = 0; i < a.R; i++)
            for (int k = 0; k < a.C; k++)
            {
                long ar = a.Re[i * a.C + k], ai = a.Im[i * a.C + k];
                if (ar == 0 && ai == 0) continue;
                int bo = k * b.C, ro = i * b.C;
                for (int j = 0; j < b.C; j++)
                {
                    long br = b.Re[bo + j], bi = b.Im[bo + j];
                    r.Re[ro + j] += ar * br - ai * bi;
                    r.Im[ro + j] += ar * bi + ai * br;
                }
            }
        return r;
    }

    public CM Adj()
    {
        var r = new CM(C, R);
        for (int i = 0; i < R; i++)
            for (int j = 0; j < C; j++) { r.Re[j * R + i] = Re[i * C + j]; r.Im[j * R + i] = -Im[i * C + j]; }
        return r;
    }

    public static CM MulAdj(CM a, CM b) => Mul(a, b.Adj());
    public static CM AdjMul(CM a, CM b) => Mul(a.Adj(), b);

    /// <summary>Re sum x conj(u) = Re tr(x u^dagger).</summary>
    public static long ReInner(CM x, CM u)
    {
        if (x.R != u.R || x.C != u.C) throw new ArgumentException("shape");
        long t = 0;
        for (int i = 0; i < x.Re.Length; i++) t += x.Re[i] * u.Re[i] + x.Im[i] * u.Im[i];
        return t;
    }

    public static CM Combo(long[] coef, CM[] mats)
    {
        var r = new CM(mats[0].R, mats[0].C);
        for (int m = 0; m < coef.Length; m++)
        {
            long c = coef[m];
            if (c == 0) continue;
            var a = mats[m];
            for (int i = 0; i < r.Re.Length; i++) { r.Re[i] += c * a.Re[i]; r.Im[i] += c * a.Im[i]; }
        }
        return r;
    }

    public bool IsZero => Re.All(v => v == 0) && Im.All(v => v == 0);
}

/// <summary>
/// The quartic form Q(w) = Re tr(A0(w) A1(w)^dagger A2(w) A3(w)^dagger), with A_p real-linear in w,
/// given by the matrices of the basis vectors.  Exact gradient and Hessian.
/// </summary>
public sealed class QuarticForm
{
    public static int Parallelism = 4;
    public string Name { get; }
    public int Dim { get; }
    public CM[][] Slot { get; }

    public QuarticForm(string name, CM[] s0, CM[] s1, CM[] s2, CM[] s3)
    {
        Name = name;
        Slot = new[] { s0, s1, s2, s3 };
        Dim = s0.Length;
    }

    private CM[] V(long[] v) => Slot.Select(s => CM.Combo(v, s)).ToArray();

    public long Multi(long[] a0, long[] a1, long[] a2, long[] a3) =>
        CM.ReInner(CM.Mul(CM.MulAdj(CM.Combo(a0, Slot[0]), CM.Combo(a1, Slot[1])), CM.Combo(a2, Slot[2])), CM.Combo(a3, Slot[3]));

    public long Eval(long[] v) => Multi(v, v, v, v);

    public long[] Gradient(long[] v)
    {
        var w = V(v);
        var u = new[]
        {
            CM.Mul(CM.MulAdj(w[3], w[2]), w[1]),
            CM.Mul(CM.MulAdj(w[2], w[3]), w[0]),
            CM.Mul(CM.MulAdj(w[1], w[0]), w[3]),
            CM.Mul(CM.MulAdj(w[0], w[1]), w[2]),
        };
        var g = new long[Dim];
        for (int m = 0; m < Dim; m++)
            for (int p = 0; p < 4; p++) g[m] += CM.ReInner(Slot[p][m], u[p]);
        return g;
    }

    public long[,] Hessian(long[] v)
    {
        var w = V(v);
        var h = new long[Dim, Dim];
        var p32 = CM.MulAdj(w[3], w[2]);
        var a21 = CM.AdjMul(w[2], w[1]);
        var a30 = CM.AdjMul(w[3], w[0]);
        var p10 = CM.MulAdj(w[1], w[0]);
        // (p, r, U(Y)) with X = Slot[p][m], Y = Slot[r][n]; contribution Re<X, U(Y)>
        var pairs = new (int p, int r, Func<CM, CM> u)[]
        {
            (0, 1, y => CM.Mul(p32, y)),
            (0, 2, y => CM.Mul(CM.MulAdj(w[3], y), w[1])),
            (0, 3, y => CM.Mul(y, a21)),
            (1, 2, y => CM.Mul(y, a30)),
            (1, 3, y => CM.Mul(CM.MulAdj(w[2], y), w[0])),
            (2, 3, y => CM.Mul(p10, y)),
        };
        foreach (var (p, r, uf) in pairs)
        {
            var us = new CM[Dim];
            Parallel.For(0, Dim, new ParallelOptions { MaxDegreeOfParallelism = Parallelism }, n => us[n] = uf(Slot[r][n]));
            var t = new long[Dim, Dim];
            Parallel.For(0, Dim, new ParallelOptions { MaxDegreeOfParallelism = Parallelism }, m =>
            {
                for (int n = 0; n < Dim; n++) t[m, n] = CM.ReInner(Slot[p][m], us[n]);
            });
            for (int m = 0; m < Dim; m++)
                for (int n = 0; n < Dim; n++) h[m, n] += t[m, n] + t[n, m];
        }
        return h;
    }
}

/// <summary>
/// Weyl-group counting of invariants and irreducible multiplicities from weight multisets:
/// mult(lambda) = sum_w sgn(w) m(lambda + rho - w rho).
/// </summary>
public sealed class WeylCounter
{
    public int Dim { get; }
    public int[][] Simple { get; }
    public List<int[]> PositiveRoots { get; } = new();
    public int[] TwoRho { get; }
    public List<(int[] shift, int sign)> Shifts { get; } = new();
    public int GroupOrder => Shifts.Count;
    private readonly Func<int[], int[]> _proj;

    public WeylCounter(int dim, int[][] simple, Func<int[], int[]>? proj = null)
    {
        Dim = dim;
        Simple = simple;
        _proj = proj ?? (v => v);
        // roots with their simple-root coefficients
        var seen = new Dictionary<string, (int[] v, int[] c)>();
        var queue = new Queue<(int[] v, int[] c)>();
        for (int i = 0; i < simple.Length; i++)
        {
            var c = new int[simple.Length]; c[i] = 1;
            seen[Key(simple[i])] = (simple[i], c);
            queue.Enqueue((simple[i], c));
        }
        while (queue.Count > 0)
        {
            var (v, c) = queue.Dequeue();
            for (int j = 0; j < simple.Length; j++)
            {
                int k = Cartan(v, simple[j]);
                var v2 = v.Select((x, i) => x - k * simple[j][i]).ToArray();
                var c2 = (int[])c.Clone(); c2[j] -= k;
                if (seen.ContainsKey(Key(v2))) continue;
                seen[Key(v2)] = (v2, c2);
                queue.Enqueue((v2, c2));
            }
        }
        TwoRho = new int[dim];
        foreach (var (v, c) in seen.Values)
            if (c.All(x => x >= 0)) { PositiveRoots.Add(v); for (int i = 0; i < dim; i++) TwoRho[i] += v[i]; }
        if (2 * PositiveRoots.Count != seen.Count) throw new InvalidOperationException("root system closure failed");
        var orbit = new Dictionary<string, (int[] v, int sign)> { [Key(TwoRho)] = (TwoRho, 1) };
        var q2 = new Queue<(int[] v, int sign)>();
        q2.Enqueue((TwoRho, 1));
        while (q2.Count > 0)
        {
            var (v, s) = q2.Dequeue();
            foreach (var a in simple)
            {
                int k = Cartan(v, a);
                var v2 = v.Select((x, i) => x - k * a[i]).ToArray();
                if (orbit.ContainsKey(Key(v2))) continue;
                orbit[Key(v2)] = (v2, -s);
                q2.Enqueue((v2, -s));
            }
        }
        foreach (var (v, s) in orbit.Values)
        {
            var d = new int[dim];
            for (int i = 0; i < dim; i++)
            {
                int x = TwoRho[i] - v[i];
                if (x % 2 != 0) throw new InvalidOperationException("rho - w rho not integral");
                d[i] = x / 2;
            }
            Shifts.Add((d, s));
        }
    }

    private static string Key(int[] v) => string.Join(",", v);
    private static int DotI(int[] a, int[] b) { int t = 0; for (int i = 0; i < a.Length; i++) t += a[i] * b[i]; return t; }

    private static int Cartan(int[] x, int[] a)
    {
        int num = 2 * DotI(x, a), den = DotI(a, a);
        if (num % den != 0) throw new InvalidOperationException("non-integral reflection");
        return num / den;
    }

    public long Enc(int[] v)
    {
        var p = _proj(v);
        long k = 0;
        for (int i = p.Length - 1; i >= 0; i--)
        {
            if (System.Math.Abs(p[i]) >= 500) throw new InvalidOperationException("weight out of encoding range");
            k = k * 1024 + p[i];
        }
        return k;
    }

    public long CountInvariants(Dictionary<long, long> mult) => Multiplicity(mult, new int[Dim]);

    public long Multiplicity(Dictionary<long, long> mult, int[] lambda)
    {
        long t = 0;
        foreach (var (shift, sign) in Shifts)
            if (mult.TryGetValue(Enc(lambda.Select((x, i) => x + shift[i]).ToArray()), out long m)) t += sign * m;
        return t;
    }

    public bool IsDominant(int[] v) => Simple.All(a => DotI(v, a) >= 0);

    public BigInteger WeylDimension(int[] lambda)
    {
        BigInteger num = 1, den = 1;
        foreach (var a in PositiveRoots)
        {
            num *= 2 * DotI(lambda, a) + DotI(TwoRho, a);
            den *= DotI(TwoRho, a);
        }
        return num / den;
    }

    public Dictionary<long, long> Multiset(IEnumerable<int[]> weights)
    {
        var d = new Dictionary<long, long>();
        foreach (var w in weights) Add(d, Enc(w), 1);
        return d;
    }

    public static void Add(Dictionary<long, long> d, long k, long v)
    {
        d.TryGetValue(k, out long old);
        d[k] = old + v;
    }

    /// <summary>Weight multiplicities of Sym^0..Sym^maxDeg of a weight multiset.</summary>
    public Dictionary<long, long>[] SymPowers(IEnumerable<int[]> weights, int maxDeg)
    {
        var p = new Dictionary<long, long>[maxDeg + 1];
        for (int d = 0; d <= maxDeg; d++) p[d] = new Dictionary<long, long>();
        p[0][0] = 1;
        foreach (var w in weights)
        {
            long k = Enc(w);
            for (int d = 1; d <= maxDeg; d++)
                foreach (var kv in p[d - 1]) Add(p[d], kv.Key + k, kv.Value);
        }
        return p;
    }

    public static Dictionary<long, long> Tensor(Dictionary<long, long> a, Dictionary<long, long> b)
    {
        var r = new Dictionary<long, long>();
        foreach (var x in a)
            foreach (var y in b) Add(r, x.Key + y.Key, x.Value * y.Value);
        return r;
    }
}

/// <summary>Deterministic small-integer generator (no dependence on runtime Random).</summary>
public sealed class Lcg
{
    private ulong _s;
    public Lcg(ulong seed) { _s = seed; }
    public int Next(int lo, int hi)
    {
        _s = _s * 6364136223846793005UL + 1442695040888963407UL;
        return lo + (int)((_s >> 33) % (ulong)(hi - lo + 1));
    }
    public long[] Vector(int n, int lo, int hi) => Enumerable.Range(0, n).Select(_ => (long)Next(lo, hi)).ToArray();
}
