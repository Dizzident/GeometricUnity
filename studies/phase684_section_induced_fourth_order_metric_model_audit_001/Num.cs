// Phase684 - exact number types: rationals, polynomials and rational functions in one variable over Q,
// small dense linear algebra over Q (inverse, inertia).  Own code; nothing linked from earlier phases.
using System.Numerics;

namespace Phase684;

public readonly struct Q : IEquatable<Q>, IComparable<Q>
{
    private readonly BigInteger n, d; // d == 0 encodes the default value 0/1
    public BigInteger Num => n;
    public BigInteger Den => d.IsZero ? BigInteger.One : d;

    public Q(BigInteger num, BigInteger den)
    {
        if (den.IsZero) throw new DivideByZeroException("Q: zero denominator");
        if (den.Sign < 0) { num = -num; den = -den; }
        if (!den.IsOne)
        {
            var g = BigInteger.GreatestCommonDivisor(num, den);
            if (!g.IsOne) { num /= g; den /= g; }
        }
        n = num; d = den;
    }

    public static readonly Q Zero = new(0, 1);
    public static readonly Q One = new(1, 1);
    public static implicit operator Q(long v) => new(v, 1);
    public static Q F(long a, long b) => new(a, b);
    public static Q operator +(Q a, Q b) => a.n.IsZero ? b : b.n.IsZero ? a : new(a.n * b.Den + b.n * a.Den, a.Den * b.Den);
    public static Q operator -(Q a, Q b) => b.n.IsZero ? a : new(a.n * b.Den - b.n * a.Den, a.Den * b.Den);
    public static Q operator -(Q a) => new(-a.n, a.Den);
    public static Q operator *(Q a, Q b) => a.n.IsZero || b.n.IsZero ? Zero : new(a.n * b.n, a.Den * b.Den);
    public static Q operator /(Q a, Q b) => new(a.n * b.Den, a.Den * b.n);
    public static bool operator ==(Q a, Q b) => a.n == b.n && a.Den == b.Den;
    public static bool operator !=(Q a, Q b) => !(a == b);
    public static bool operator <(Q a, Q b) => a.CompareTo(b) < 0;
    public static bool operator >(Q a, Q b) => a.CompareTo(b) > 0;
    public int Sign => n.Sign;
    public bool IsZero => n.IsZero;
    public Q Abs() => n.Sign < 0 ? -this : this;
    public int CompareTo(Q o) => (n * o.Den).CompareTo(o.n * Den);
    public bool Equals(Q o) => this == o;
    public override bool Equals(object? o) => o is Q q && this == q;
    public override int GetHashCode() => HashCode.Combine(n, Den);
    public override string ToString() => Den.IsOne ? n.ToString() : $"{n}/{Den}";
    public static string SignName(Q v) => v.Sign > 0 ? "+" : v.Sign < 0 ? "-" : "0";
}

/// <summary>polynomial in one variable (the fibre parameter lam) over Q; coefficients in ascending order</summary>
public sealed class PolyQ
{
    public readonly Q[] C;
    public PolyQ(params Q[] c)
    {
        int k = c.Length;
        while (k > 0 && c[k - 1].IsZero) k--;
        C = new Q[k];
        Array.Copy(c, C, k);
    }
    public int Degree => C.Length - 1; // -1 for the zero polynomial
    public bool IsZero => C.Length == 0;
    public Q this[int i] => i < C.Length ? C[i] : Q.Zero;
    public Q Lead => C.Length == 0 ? Q.Zero : C[^1];
    public static PolyQ Const(Q c) => new(c);
    public static readonly PolyQ X = new(Q.Zero, Q.One);
    public static PolyQ operator +(PolyQ a, PolyQ b)
    {
        var r = new Q[Math.Max(a.C.Length, b.C.Length)];
        for (int i = 0; i < r.Length; i++) r[i] = a[i] + b[i];
        return new PolyQ(r);
    }
    public static PolyQ operator -(PolyQ a)
    {
        var r = new Q[a.C.Length];
        for (int i = 0; i < r.Length; i++) r[i] = -a.C[i];
        return new PolyQ(r);
    }
    public static PolyQ operator -(PolyQ a, PolyQ b) => a + (-b);
    public static PolyQ operator *(PolyQ a, PolyQ b)
    {
        if (a.IsZero || b.IsZero) return new PolyQ();
        var r = new Q[a.C.Length + b.C.Length - 1];
        for (int i = 0; i < a.C.Length; i++)
            for (int j = 0; j < b.C.Length; j++) r[i + j] += a.C[i] * b.C[j];
        return new PolyQ(r);
    }
    public static PolyQ operator *(Q k, PolyQ a) => Const(k) * a;
    public bool Same(PolyQ o) => (this - o).IsZero;
    public Q At(Q x)
    {
        Q r = Q.Zero;
        for (int i = C.Length - 1; i >= 0; i--) r = r * x + C[i];
        return r;
    }
    /// <summary>b^2 - 4ac of a quadratic</summary>
    public Q Discriminant()
    {
        if (Degree != 2) throw new InvalidOperationException("discriminant: not a quadratic");
        return C[1] * C[1] - (Q)4 * C[2] * C[0];
    }
    public static (PolyQ quot, PolyQ rem) DivRem(PolyQ a, PolyQ b)
    {
        if (b.IsZero) throw new DivideByZeroException("PolyQ: division by zero");
        var r = (Q[])a.C.Clone();
        int db = b.Degree;
        if (a.Degree < db) return (new PolyQ(), a);
        var q = new Q[a.Degree - db + 1];
        for (int i = a.Degree; i >= db; i--)
        {
            Q f = r[i] / b.Lead;
            q[i - db] = f;
            if (f.IsZero) continue;
            for (int j = 0; j <= db; j++) r[i - db + j] -= f * b.C[j];
        }
        return (new PolyQ(q), new PolyQ(r));
    }
    public static PolyQ Gcd(PolyQ a, PolyQ b)
    {
        while (!b.IsZero) { var (_, r) = DivRem(a, b); a = b; b = r; }
        return a.IsZero ? a : (Q.One / a.Lead) * a;
    }
    public override string ToString()
    {
        if (IsZero) return "0";
        var parts = new List<string>();
        for (int i = C.Length - 1; i >= 0; i--)
        {
            if (C[i].IsZero) continue;
            string mono = i == 0 ? "" : i == 1 ? "lam" : $"lam^{i}";
            string coef = C[i].Abs().ToString();
            if (coef.Contains('/')) coef = "(" + coef + ")";
            string body = i == 0 ? coef : (C[i].Abs() == Q.One ? mono : coef + " " + mono);
            parts.Add((C[i].Sign < 0 ? "- " : parts.Count > 0 ? "+ " : "") + body);
        }
        return string.Join(" ", parts);
    }
}

/// <summary>rational function of the fibre parameter lam over Q, kept in lowest terms with a monic denominator</summary>
public sealed class RatF
{
    public readonly PolyQ N, D;
    public RatF(PolyQ num, PolyQ den)
    {
        if (den.IsZero) throw new DivideByZeroException("RatF: zero denominator");
        var g = PolyQ.Gcd(num, den);
        if (!g.IsZero && g.Degree > 0) { num = PolyQ.DivRem(num, g).quot; den = PolyQ.DivRem(den, g).quot; }
        Q l = den.Lead;
        N = (Q.One / l) * num; D = (Q.One / l) * den;
    }
    public static implicit operator RatF(Q c) => new(PolyQ.Const(c), PolyQ.Const(Q.One));
    public static implicit operator RatF(long c) => new(PolyQ.Const(c), PolyQ.Const(Q.One));
    public static implicit operator RatF(PolyQ p) => new(p, PolyQ.Const(Q.One));
    public static readonly RatF Lam = new(PolyQ.X, PolyQ.Const(Q.One));
    public static RatF operator +(RatF a, RatF b) => new(a.N * b.D + b.N * a.D, a.D * b.D);
    public static RatF operator -(RatF a, RatF b) => new(a.N * b.D - b.N * a.D, a.D * b.D);
    public static RatF operator -(RatF a) => new(-a.N, a.D);
    public static RatF operator *(RatF a, RatF b) => new(a.N * b.N, a.D * b.D);
    public static RatF operator /(RatF a, RatF b) => new(a.N * b.D, a.D * b.N);
    public bool IsZero => N.IsZero;
    public bool Same(RatF o) => (N * o.D).Same(o.N * D);
    public bool IsConstant => N.Degree <= 0 && D.Degree <= 0;
    public bool DefinedAt(Q x) => !D.At(x).IsZero;
    public Q At(Q x) => N.At(x) / D.At(x);
    public override string ToString() => D.Degree <= 0 ? ((Q.One / D.Lead) * N).ToString() : $"({N}) / ({D})";
}

public static class Lin
{
    public static Q[,] Inverse(Q[,] m)
    {
        int n = m.GetLength(0);
        var a = new Q[n, 2 * n];
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++) a[i, j] = m[i, j];
            a[i, n + i] = Q.One;
        }
        for (int c = 0; c < n; c++)
        {
            int p = -1;
            for (int r = c; r < n; r++) if (!a[r, c].IsZero) { p = r; break; }
            if (p < 0) throw new InvalidOperationException("Lin.Inverse: singular matrix");
            if (p != c) for (int j = 0; j < 2 * n; j++) (a[c, j], a[p, j]) = (a[p, j], a[c, j]);
            Q iv = Q.One / a[c, c];
            for (int j = 0; j < 2 * n; j++) a[c, j] *= iv;
            for (int r = 0; r < n; r++)
            {
                if (r == c || a[r, c].IsZero) continue;
                Q f = a[r, c];
                for (int j = 0; j < 2 * n; j++) if (!a[c, j].IsZero) a[r, j] -= f * a[c, j];
            }
        }
        var res = new Q[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) res[i, j] = a[i, n + j];
        return res;
    }

    public static bool IsSingular(Q[,] m)
    {
        try { Inverse(m); return false; } catch (InvalidOperationException) { return true; }
    }

    public static Q[,] Mul(Q[,] a, Q[,] b)
    {
        int n = a.GetLength(0), k = a.GetLength(1), m = b.GetLength(1);
        var r = new Q[n, m];
        for (int i = 0; i < n; i++)
            for (int l = 0; l < k; l++)
            {
                if (a[i, l].IsZero) continue;
                for (int j = 0; j < m; j++) if (!b[l, j].IsZero) r[i, j] += a[i, l] * b[l, j];
            }
        return r;
    }

    public static Q[,] Transpose(Q[,] a)
    {
        int n = a.GetLength(0), m = a.GetLength(1);
        var r = new Q[m, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) r[j, i] = a[i, j];
        return r;
    }

    public static bool Same(Q[,] a, Q[,] b)
    {
        if (a.GetLength(0) != b.GetLength(0) || a.GetLength(1) != b.GetLength(1)) return false;
        for (int i = 0; i < a.GetLength(0); i++) for (int j = 0; j < a.GetLength(1); j++) if (a[i, j] != b[i, j]) return false;
        return true;
    }

    /// <summary>inertia (number of positive, negative, zero squares) of a symmetric matrix by exact congruence moves</summary>
    public static (int pos, int neg, int zero) Inertia(Q[,] m0)
    {
        int n = m0.GetLength(0);
        var m = (Q[,])m0.Clone();
        int pos = 0, neg = 0, zero = 0;
        for (int c = 0; c < n; c++)
        {
            int p = -1;
            for (int r = c; r < n; r++) if (!m[r, r].IsZero) { p = r; break; }
            if (p < 0)
            {
                // every remaining diagonal entry vanishes: make one nonzero by adding leg j to leg i (a congruence)
                int pi = -1, pj = -1;
                for (int i = c; i < n && pi < 0; i++) for (int j = i + 1; j < n; j++) if (!m[i, j].IsZero) { pi = i; pj = j; break; }
                if (pi < 0) { zero += n - c; break; }
                for (int j = 0; j < n; j++) m[pi, j] += m[pj, j];
                for (int j = 0; j < n; j++) m[j, pi] += m[j, pj];
                p = pi;
            }
            if (p != c)
            {
                for (int j = 0; j < n; j++) (m[c, j], m[p, j]) = (m[p, j], m[c, j]);
                for (int j = 0; j < n; j++) (m[j, c], m[j, p]) = (m[j, p], m[j, c]);
            }
            Q piv = m[c, c];
            if (piv.Sign > 0) pos++; else neg++;
            // Schur complement of the pivot (symmetric)
            var col = new Q[n];
            for (int r = c + 1; r < n; r++) col[r] = m[r, c];
            for (int r = c + 1; r < n; r++)
            {
                if (col[r].IsZero) continue;
                Q f = col[r] / piv;
                for (int j = c + 1; j < n; j++) if (!col[j].IsZero) m[r, j] -= f * col[j];
            }
            for (int r = c + 1; r < n; r++) { m[r, c] = Q.Zero; m[c, r] = Q.Zero; }
        }
        return (pos, neg, zero);
    }
}

/// <summary>deterministic generator (splitmix64); the jets of this study are functions of the seed only</summary>
public sealed class Rng
{
    private ulong s;
    public Rng(ulong seed) { s = seed * 0x9E3779B97F4A7C15UL + 0x632BE59BD9B4E019UL; }
    public ulong Next()
    {
        ulong z = s += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }
    /// <summary>integer in [-m, m]</summary>
    public int Int(int m) => (int)(Next() % (ulong)(2 * m + 1)) - m;
    public Q Frac(int m, int den) => Q.F(Int(m), den);
}
