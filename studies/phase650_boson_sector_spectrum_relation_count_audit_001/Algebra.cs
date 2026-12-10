using System.Numerics;
using Phase633;
using Phase639;
using S641 = Phase641.Study;
using F5 = Phase641.F5;

namespace Phase650;

/// <summary>
/// so(6,4) at the base point of the coset (dressed forms = Euclidean forms), in a basis adapted to
/// k = so(6) + su(2)_L + su(2)_R and p = (6;2,2), with its action on R^10 and on Lambda^5(R^10).
/// Compact generators are antisymmetric 10x10 matrices, non-compact ones are symmetric.
/// </summary>
public static class Alg
{
    public static Fr Q(long n, long d = 1) => Fr.Of(n, d);

    public const int NG = 45;
    public static readonly string[] BlockNames = { "so(6)", "su(2)_L", "su(2)_R", "p" };
    public static readonly List<Fr[,]> Gen = new();
    public static readonly List<string> GenName = new();
    public static readonly List<int> GenBlock = new();
    public static Fr[] GenNorm = Array.Empty<Fr>();      // tr(X^T X)
    public static readonly List<Fr[,]> Ad = new();       // ad(Gen[a]) in the Gen basis
    public static Fr[,] J6 = Mx.Zero(10), J4 = Mx.Zero(10), Yg = Mx.Zero(10), T3L = Mx.Zero(10), Qem = Mx.Zero(10);
    public static List<Fr[,]> TauL = new();              // su(2)_L generators with unit-charge normalisation

    private static (int row, int col, int sign)[]?[,] _e = new (int, int, int)[]?[10, 10];

    public static Fr[,] Lm(params (int a, int b, int c)[] terms)
    {
        var m = Mx.Zero(10);
        foreach (var (a, b, c) in terms) { m[a, b] += Q(c); m[b, a] -= Q(c); }
        return m;
    }

    public static Fr[,] Sm(int a, int b)
    {
        var m = Mx.Zero(10);
        m[a, b] = Fr.One; m[b, a] = Fr.One;
        return m;
    }

    public static void Init()
    {
        for (int i = 0; i < 10; i++)
            for (int j = 0; j < 10; j++)
            {
                if (i == j) continue;
                var list = new List<(int, int, int)>();
                for (int col = 0; col < F5.Dim; col++)
                {
                    int m = F5.Masks[col];
                    if (((m >> j) & 1) == 0 || ((m >> i) & 1) != 0) continue;
                    int lo = System.Math.Min(i, j), hi = System.Math.Max(i, j);
                    int between = BitOperations.PopCount((uint)(m & ((1 << hi) - 1) & ~((1 << (lo + 1)) - 1)));
                    list.Add((F5.IndexOf[m ^ (1 << i) ^ (1 << j)], col, between % 2 == 0 ? 1 : -1));
                }
                _e[i, j] = list.ToArray();
            }

        for (int a = 0; a < 6; a++) for (int b = a + 1; b < 6; b++) Add($"L{a}{b}", Lm((a, b, 1)), 0);
        var sd = new[] { Lm((6, 7, 1), (8, 9, 1)), Lm((6, 8, 1), (7, 9, -1)), Lm((6, 9, 1), (7, 8, 1)) };
        var asd = new[] { Lm((6, 7, 1), (8, 9, -1)), Lm((6, 8, 1), (7, 9, 1)), Lm((6, 9, 1), (7, 8, -1)) };
        for (int i = 0; i < 3; i++) Add($"SD{i}", sd[i], 1);
        for (int i = 0; i < 3; i++) Add($"ASD{i}", asd[i], 2);
        for (int a = 0; a < 6; a++) for (int b = 6; b < 10; b++) Add($"S{a}{b}", Sm(a, b), 3);
        GenNorm = Gen.Select(g => Lx.TrMul(Mx.T(g), g)).ToArray();
        foreach (var x in Gen)
        {
            var ad = Mx.Zero(NG);
            for (int b = 0; b < NG; b++)
            {
                var c = Coords(Mx.Comm(x, Gen[b]));
                for (int a = 0; a < NG; a++) ad[a, b] = c[a];
            }
            Ad.Add(ad);
        }
        J6 = Lm((0, 1, 1), (2, 3, 1), (4, 5, 1));
        J4 = Lm((6, 7, 1), (8, 9, -1));
        T3L = Mx.Scale(Q(1, 2), Lm((6, 7, 1), (8, 9, 1)));
        Yg = Mx.Add(Mx.Scale(Q(-1, 3), J6), Mx.Scale(Q(1, 2), J4));
        Qem = Mx.Add(T3L, Yg);
        TauL = new[] { sd[1], sd[2], sd[0] }.Select(x => Mx.Scale(Q(1, 2), x)).ToList();   // (tau1, tau2, tau3 = T3L)
    }

    private static void Add(string name, Fr[,] m, int block) { Gen.Add(m); GenName.Add(name); GenBlock.Add(block); }

    /// <summary>Coordinates in the (trace-orthogonal) generator basis; throws if outside the span.</summary>
    public static Fr[] Coords(Fr[,] z)
    {
        var c = new Fr[NG];
        var back = Mx.Zero(10);
        for (int a = 0; a < NG; a++)
        {
            c[a] = Lx.TrMul(Mx.T(Gen[a]), z) / GenNorm[a];
            if (!c[a].IsZero) back = Mx.Add(back, Mx.Scale(c[a], Gen[a]));
        }
        if (!Mx.Eq(back, z)) throw new InvalidOperationException("matrix outside so(6,4)");
        return c;
    }

    public static Fr[,] FromCoords(Fr[] c)
    {
        var m = Mx.Zero(10);
        for (int a = 0; a < NG; a++) if (!c[a].IsZero) m = Mx.Add(m, Mx.Scale(c[a], Gen[a]));
        return m;
    }

    public static Fr[,] AdOf(Fr[,] x)
    {
        var c = Coords(x);
        var m = Mx.Zero(NG);
        for (int a = 0; a < NG; a++) if (!c[a].IsZero) m = Mx.Add(m, Mx.Scale(c[a], Ad[a]));
        return m;
    }

    /// <summary>Derivation action of an arbitrary traceless-diagonal-free 10x10 matrix on a five-form.</summary>
    public static Fr[] Act5(Fr[,] x, Fr[] v)
    {
        var r = Zeros(F5.Dim);
        for (int i = 0; i < 10; i++)
            for (int j = 0; j < 10; j++)
            {
                var c = x[i, j];
                if (c.IsZero) continue;
                if (i == j) throw new InvalidOperationException("diagonal entries not supported");
                foreach (var (row, col, s) in _e[i, j]!)
                {
                    if (v[col].IsZero) continue;
                    var t = c * v[col];
                    r[row] += s > 0 ? t : -t;
                }
            }
        return r;
    }

    public static long[] Act5L(Fr[,] x, long[] v)
    {
        var r = new long[F5.Dim];
        for (int i = 0; i < 10; i++)
            for (int j = 0; j < 10; j++)
            {
                var c = x[i, j];
                if (c.IsZero) continue;
                if (!c.D.IsOne) throw new InvalidOperationException("integer generator expected");
                long cl = (long)c.N;
                foreach (var (row, col, s) in _e[i, j]!)
                    if (v[col] != 0) r[row] += s * cl * v[col];
            }
        return r;
    }

    public static Fr[] Zeros(int n) { var r = new Fr[n]; for (int i = 0; i < n; i++) r[i] = Fr.Zero; return r; }
    public static Fr[] Unit(int n, int k) { var r = Zeros(n); r[k] = Fr.One; return r; }
    public static Fr[] ToFr(long[] v) => v.Select(x => Q(x)).ToArray();

    public static long[] ToIntegerVector(Fr[] v)
    {
        BigInteger l = BigInteger.One;
        foreach (var x in v) if (!x.IsZero) l = l / BigInteger.GreatestCommonDivisor(l, x.D) * x.D;
        var r = v.Select(x => x.N * (l / x.D)).ToArray();
        BigInteger g = BigInteger.Zero;
        foreach (var x in r) g = BigInteger.GreatestCommonDivisor(g, x);
        if (g.IsZero) throw new InvalidOperationException("zero vector");
        return r.Select(x => (long)(x / g)).ToArray();
    }

    public static Fr[,] MatMul(Fr[,] a, Fr[,] b)
    {
        int n = a.GetLength(0), m = b.GetLength(1), k = a.GetLength(1);
        var r = new Fr[n, m];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < m; j++)
            {
                var t = Fr.Zero;
                for (int l = 0; l < k; l++) if (!a[i, l].IsZero && !b[l, j].IsZero) t += a[i, l] * b[l, j];
                r[i, j] = t;
            }
        return r;
    }

    public static Fr[,] Transpose(Fr[,] a)
    {
        int n = a.GetLength(0), m = a.GetLength(1);
        var r = new Fr[m, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) r[j, i] = a[i, j];
        return r;
    }

    public static Fr[,] Columns(IReadOnlyList<Fr[]> vs)
    {
        int n = vs[0].Length;
        var m = new Fr[n, vs.Count];
        for (int j = 0; j < vs.Count; j++) for (int i = 0; i < n; i++) m[i, j] = vs[j][i];
        return m;
    }

    /// <summary>Joint kernel of a set of operators inside span(space).</summary>
    public static List<Fr[]> KernelIn(IReadOnlyList<Fr[]> space, IEnumerable<Func<Fr[], Fr[]>> ops)
    {
        var cur = space.ToList();
        foreach (var op in ops)
        {
            if (cur.Count == 0) break;
            cur = S641.KernelIn(cur, cur.Select(op).ToList());
        }
        return cur;
    }

    /// <summary>Orthogonal complement of span(sub) inside span(space) for the standard inner product.</summary>
    public static List<Fr[]> ComplementIn(IReadOnlyList<Fr[]> space, IReadOnlyList<Fr[]> sub)
    {
        if (sub.Count == 0) return space.ToList();
        var images = space.Select(v => sub.Select(s => Lx.Dot(v, s)).ToArray()).ToList();
        return S641.KernelIn(space, images);
    }

    public static string Str(Fr[] v) => "(" + string.Join(", ", v.Select(x => x.ToString())) + ")";
}

/// <summary>Exact fit of a homogeneous polynomial with rational coefficients to a black-box rational function.</summary>
public static class Fit
{
    public static List<int[]> Monomials(int nvars, int degree)
    {
        var list = new List<int[]>();
        void Rec(int k, int left, int[] cur)
        {
            if (k == nvars - 1) { cur[k] = left; list.Add((int[])cur.Clone()); return; }
            for (int e = left; e >= 0; e--) { cur[k] = e; Rec(k + 1, left - e, cur); }
        }
        Rec(0, degree, new int[nvars]);
        return list;
    }

    public static Fr Eval(List<int[]> monos, Fr[] coef, Fr[] x)
    {
        var t = Fr.Zero;
        for (int m = 0; m < monos.Count; m++)
        {
            if (coef[m].IsZero) continue;
            var p = coef[m];
            for (int k = 0; k < x.Length; k++) for (int e = 0; e < monos[m][k]; e++) p *= x[k];
            t += p;
        }
        return t;
    }

    /// <summary>Returns the coefficients, or null when no homogeneous polynomial of that degree fits all sample points.</summary>
    public static Fr[]? Homogeneous(Func<Fr[], Fr> f, int nvars, int degree, Phase647.Rng rng, int extra = 5)
    {
        var monos = Monomials(nvars, degree);
        var pts = Enumerable.Range(0, monos.Count + extra).Select(_ => Enumerable.Range(0, nvars).Select(_ => rng.Rational()).ToArray()).ToList();
        var rows = pts.Select(p => monos.Select(m => Eval(new List<int[]> { m }, new[] { Fr.One }, p)).Append(-f(p)).ToArray()).ToList();
        var ns = Mx.NullSpace(rows, monos.Count + 1);
        if (ns.Count != 1 || ns[0][^1].IsZero) return null;
        return ns[0].Take(monos.Count).Select(c => c / ns[0][^1]).ToArray();
    }

    public static string Show(List<int[]> monos, Fr[] coef, string[] names)
    {
        var parts = new List<string>();
        for (int m = 0; m < monos.Count; m++)
        {
            if (coef[m].IsZero) continue;
            var mono = string.Join("*", Enumerable.Range(0, names.Length).Where(k => monos[m][k] > 0).Select(k => monos[m][k] == 1 ? names[k] : $"{names[k]}^{monos[m][k]}"));
            parts.Add(mono.Length == 0 ? $"({coef[m]})" : $"({coef[m]})*{mono}");
        }
        return parts.Count == 0 ? "0" : string.Join(" + ", parts);
    }
}
