using System.Numerics;

namespace Phase660;

public readonly struct Frac : IEquatable<Frac>
{
    public readonly BigInteger N, D;
    public Frac(BigInteger n, BigInteger d)
    {
        if (d.IsZero) throw new DivideByZeroException();
        if (d.Sign < 0) { n = -n; d = -d; }
        var g = BigInteger.GreatestCommonDivisor(BigInteger.Abs(n), d);
        if (g.IsZero) g = 1;
        N = n / g; D = d / g;
    }
    public static implicit operator Frac(long v) => new(v, 1);
    public static Frac operator +(Frac a, Frac b) => new(a.N * b.D + b.N * a.D, a.D * b.D);
    public static Frac operator -(Frac a, Frac b) => new(a.N * b.D - b.N * a.D, a.D * b.D);
    public static Frac operator *(Frac a, Frac b) => new(a.N * b.N, a.D * b.D);
    public static Frac operator /(Frac a, Frac b) => new(a.N * b.D, a.D * b.N);
    public bool IsZero => N.IsZero;
    public bool Equals(Frac o) => N == o.N && D == o.D;
    public override bool Equals(object? obj) => obj is Frac f && Equals(f);
    public override int GetHashCode() => HashCode.Combine(N, D);
    public override string ToString() => D.IsOne ? N.ToString() : $"{N}/{D}";
}

/// <summary>Polynomials in the power sums P_k = sum_i x_i^(2k), k = 1..Max, truncated at total weight Max.</summary>
public sealed class PPoly
{
    public readonly int Max;
    public readonly Dictionary<string, Frac> C = new();
    public PPoly(int max) { Max = max; }
    private static string Key(int[] e) => string.Join(",", e);
    private static int[] UnKey(string k) => k.Split(',').Select(int.Parse).ToArray();
    private int Weight(int[] e) { int w = 0; for (int i = 0; i < e.Length; i++) w += (i + 1) * e[i]; return w; }
    public static PPoly Const(int max, Frac c) { var p = new PPoly(max); if (!c.IsZero) p.C[Key(new int[max])] = c; return p; }
    public static PPoly Var(int max, int k, Frac c) { var p = new PPoly(max); var e = new int[max]; e[k - 1] = 1; if (!c.IsZero) p.C[Key(e)] = c; return p; }
    public PPoly Add(PPoly b)
    {
        var r = new PPoly(Max);
        foreach (var (k, v) in C) r.C[k] = v;
        foreach (var (k, v) in b.C) { var x = r.C.TryGetValue(k, out var o) ? o + v : v; if (x.IsZero) r.C.Remove(k); else r.C[k] = x; }
        return r;
    }
    public PPoly Scale(Frac c) { var r = new PPoly(Max); if (!c.IsZero) foreach (var (k, v) in C) r.C[k] = v * c; return r; }
    public PPoly Mul(PPoly b)
    {
        var r = new PPoly(Max);
        foreach (var (ka, va) in C)
        {
            var ea = UnKey(ka);
            foreach (var (kb, vb) in b.C)
            {
                var eb = UnKey(kb);
                var e = new int[Max];
                for (int i = 0; i < Max; i++) e[i] = ea[i] + eb[i];
                if (Weight(e) > Max) continue;
                string k = Key(e);
                var x = r.C.TryGetValue(k, out var o) ? o + va * vb : va * vb;
                if (x.IsZero) r.C.Remove(k); else r.C[k] = x;
            }
        }
        return r;
    }
    /// <summary>Coefficients of the weight-w part, in a fixed order of the partitions of w.</summary>
    public (string[] Monomials, Frac[] Coeffs) Part(int w)
    {
        var keys = new List<string>();
        void Rec(int k, int left, int[] e)
        {
            if (k == 0) { if (left == 0) keys.Add(Key(e)); return; }
            for (int c = 0; c * k <= left; c++) { e[k - 1] = c; Rec(k - 1, left - c * k, e); }
            e[k - 1] = 0;
        }
        Rec(Max, w, new int[Max]);
        var names = keys.Select(k => { var e = UnKey(k); return string.Join(" ", Enumerable.Range(0, Max).Where(i => e[i] > 0).Select(i => e[i] == 1 ? $"P{i + 1}" : $"P{i + 1}^{e[i]}")); }).ToArray();
        return (names, keys.Select(k => C.TryGetValue(k, out var v) ? v : (Frac)0).ToArray());
    }
}

public static class IndexDensity
{
    private static Frac Fact(int n) { BigInteger f = 1; for (int i = 2; i <= n; i++) f *= i; return new Frac(f, 1); }

    /// <summary>
    /// Degree-(2*weight) parts of the characteristic polynomials A-hat and A-hat (ch(T_C) - 1), for a real bundle of rank dim,
    /// in power sums of the formal curvature eigenvalues: the index density of a spinor and of a gauge-subtracted one-form spinor.
    /// Recalled formulas (Atiyah-Singer; Alvarez-Gaume and Witten); what is computed here is their expansion.
    /// </summary>
    public static (string[] Monomials, Frac[] Half, Frac[] ThreeHalf, Frac[] OneFormSpinor) Compute(int dim, int weight)
    {
        int n = weight;
        // f(t) = sinh(x/2)/(x/2) with t = x^2: sum t^k / (4^k (2k+1)!);   log A-hat per eigenvalue = -log f
        var f = new Frac[n + 1];
        for (int k = 0; k <= n; k++) f[k] = (Frac)1 / (new Frac(BigInteger.Pow(4, k), 1) * Fact(2 * k + 1));
        var g = new Frac[n + 1];
        g[0] = 0;
        for (int k = 1; k <= n; k++)
        {
            Frac s = (Frac)k * f[k];
            for (int j = 1; j < k; j++) s -= (Frac)j * g[j] * f[k - j];
            g[k] = s / (Frac)k;
        }
        var L = new PPoly(n);
        for (int k = 1; k <= n; k++) L = L.Add(PPoly.Var(n, k, (Frac)0 - g[k]));
        var ahat = PPoly.Const(n, 1);
        var pow = PPoly.Const(n, 1);
        for (int k = 1; k <= n; k++) { pow = pow.Mul(L); ahat = ahat.Add(pow.Scale((Frac)1 / Fact(k))); }
        var ch = PPoly.Const(n, dim);
        for (int k = 1; k <= n; k++) ch = ch.Add(PPoly.Var(n, k, (Frac)2 / Fact(2 * k)));
        var rs = ahat.Mul(ch.Add(PPoly.Const(n, -1)));
        var full = ahat.Mul(ch);
        var (names, h) = ahat.Part(n);
        return (names, h, rs.Part(n).Coeffs, full.Part(n).Coeffs);
    }

    /// <summary>Rank of the 2 x k rational matrix with rows a, b.</summary>
    public static int Rank2(Frac[] a, Frac[] b)
    {
        bool za = a.All(x => x.IsZero), zb = b.All(x => x.IsZero);
        if (za && zb) return 0;
        if (za || zb) return 1;
        for (int i = 0; i < a.Length; i++) for (int j = i + 1; j < a.Length; j++) if (!(a[i] * b[j] - a[j] * b[i]).IsZero) return 2;
        return 1;
    }
}
