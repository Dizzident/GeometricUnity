using System.Numerics;

namespace P665;

/// <summary>Minimal ring interface so the Nomizu construction runs both on rationals and on Laurent polynomials.</summary>
public interface INum<T> where T : INum<T>
{
    static abstract T operator +(T a, T b);
    static abstract T operator -(T a, T b);
    static abstract T operator -(T a);
    static abstract T operator *(T a, T b);
    static abstract T FromQ(Q q);
    bool IsZero { get; }
    T Inv();
}

/// <summary>Exact rational (BigInteger numerator / positive denominator, reduced).</summary>
public readonly struct Q : IEquatable<Q>, IComparable<Q>, INum<Q>
{
    private readonly BigInteger _n;
    private readonly BigInteger _d;
    public BigInteger N => _n;
    public BigInteger D => _d.IsZero ? BigInteger.One : _d;

    public Q(BigInteger n, BigInteger d)
    {
        if (d.IsZero) throw new DivideByZeroException();
        if (d.Sign < 0) { n = -n; d = -d; }
        if (!d.IsOne)
        {
            var g = BigInteger.GreatestCommonDivisor(BigInteger.Abs(n), d);
            if (!g.IsOne) { n /= g; d /= g; }
        }
        _n = n; _d = d;
    }

    public static readonly Q Zero = new(0, 1);
    public static readonly Q One = new(1, 1);
    public static implicit operator Q(int v) => new(v, 1);
    public static implicit operator Q(long v) => new(v, 1);
    public static Q F(long n, long d) => new(n, d);
    public bool IsZero => _n.IsZero;
    public int Sign => _n.Sign;
    public static Q operator +(Q a, Q b) => a._n.IsZero ? b : b._n.IsZero ? a : new(a.N * b.D + b.N * a.D, a.D * b.D);
    public static Q operator -(Q a, Q b) => b._n.IsZero ? a : new(a.N * b.D - b.N * a.D, a.D * b.D);
    public static Q operator -(Q a) => new(-a.N, a.D);
    public static Q operator *(Q a, Q b) => a._n.IsZero || b._n.IsZero ? Zero : new(a.N * b.N, a.D * b.D);
    public static Q operator /(Q a, Q b) => new(a.N * b.D, a.D * b.N);
    public static bool operator ==(Q a, Q b) => a.N == b.N && a.D == b.D;
    public static bool operator !=(Q a, Q b) => !(a == b);
    public static bool operator <(Q a, Q b) => (a - b).Sign < 0;
    public static bool operator >(Q a, Q b) => (a - b).Sign > 0;
    public static Q FromQ(Q q) => q;
    public Q Inv() => One / this;
    public Q Pow(int e)
    {
        if (e < 0) return Inv().Pow(-e);
        var r = One; for (int i = 0; i < e; i++) r *= this; return r;
    }
    public int CompareTo(Q other) => (this - other).Sign;
    public bool Equals(Q other) => this == other;
    public override bool Equals(object? obj) => obj is Q q && this == q;
    public override int GetHashCode() => HashCode.Combine(N, D);
    public override string ToString() => D.IsOne ? N.ToString() : $"{N}/{D}";
}

/// <summary>Laurent polynomial in (L, w, h) with rational coefficients. w = 1 - n*lambda. Only monomials are inverted.</summary>
public readonly struct Lp : INum<Lp>, IEquatable<Lp>
{
    private readonly Dictionary<(int l, int w, int h), Q>? _t;
    private Lp(Dictionary<(int, int, int), Q>? t) { _t = t is { Count: > 0 } ? t : null; }
    public IEnumerable<KeyValuePair<(int l, int w, int h), Q>> Terms => _t is null ? Enumerable.Empty<KeyValuePair<(int l, int w, int h), Q>>() : _t;
    public int TermCount => _t?.Count ?? 0;
    public bool IsZero => _t is null;
    public static Lp FromQ(Q q) => q.IsZero ? default : new(new Dictionary<(int, int, int), Q> { [(0, 0, 0)] = q });
    public static Lp Mono(Q c, int l, int w, int h) => c.IsZero ? default : new(new Dictionary<(int, int, int), Q> { [(l, w, h)] = c });
    public static Lp operator +(Lp a, Lp b)
    {
        if (a._t is null) return b;
        if (b._t is null) return a;
        var d = new Dictionary<(int, int, int), Q>(a._t);
        foreach (var (k, v) in b._t)
        {
            if (d.TryGetValue(k, out var u)) { var s = u + v; if (s.IsZero) d.Remove(k); else d[k] = s; }
            else d[k] = v;
        }
        return new(d);
    }
    public static Lp operator -(Lp a)
    {
        if (a._t is null) return a;
        var d = new Dictionary<(int, int, int), Q>();
        foreach (var (k, v) in a._t) d[k] = -v;
        return new(d);
    }
    public static Lp operator -(Lp a, Lp b) => a + (-b);
    public static Lp operator *(Lp a, Lp b)
    {
        if (a._t is null || b._t is null) return default;
        var d = new Dictionary<(int, int, int), Q>();
        foreach (var (k1, v1) in a._t)
            foreach (var (k2, v2) in b._t)
            {
                var k = (k1.l + k2.l, k1.w + k2.w, k1.h + k2.h);
                var p = v1 * v2;
                if (d.TryGetValue(k, out var u)) { var s = u + p; if (s.IsZero) d.Remove(k); else d[k] = s; }
                else d[k] = p;
            }
        return new(d);
    }
    public Lp Inv()
    {
        if (_t is null || _t.Count != 1) throw new InvalidOperationException("only Laurent monomials are inverted");
        var (k, v) = _t.First();
        return Mono(Q.One / v, -k.l, -k.w, -k.h);
    }
    public Q Eval(Q L, Q w, Q h)
    {
        var s = Q.Zero;
        foreach (var (k, v) in Terms) s += v * L.Pow(k.l) * w.Pow(k.w) * h.Pow(k.h);
        return s;
    }
    public bool Equals(Lp other) => (this - other).IsZero;
    public override bool Equals(object? obj) => obj is Lp o && Equals(o);
    public override int GetHashCode() => TermCount;
    public override string ToString()
    {
        if (_t is null) return "0";
        string P(string n, int e) => e == 0 ? "" : e == 1 ? $"*{n}" : $"*{n}^{e}";
        return string.Join(" + ", _t.OrderBy(k => k.Key).Select(kv => $"({kv.Value}){P("L", kv.Key.l)}{P("w", kv.Key.w)}{P("h", kv.Key.h)}"));
    }
}

/// <summary>Incremental exact row echelon basis over the rationals.</summary>
public sealed class Echelon
{
    public readonly List<Q[]> Rows = new();
    public readonly List<int> Piv = new();
    public int Dim => Rows.Count;
    public Q[] Reduce(Q[] src)
    {
        var v = (Q[])src.Clone();
        for (int r = 0; r < Rows.Count; r++)
        {
            var f = v[Piv[r]];
            if (f.IsZero) continue;
            var row = Rows[r];
            for (int i = 0; i < v.Length; i++) if (!row[i].IsZero) v[i] -= f * row[i];
        }
        return v;
    }
    public bool Add(Q[] src)
    {
        var v = Reduce(src);
        int p = Array.FindIndex(v, x => !x.IsZero);
        if (p < 0) return false;
        var inv = Q.One / v[p];
        for (int i = 0; i < v.Length; i++) v[i] *= inv;
        for (int r = 0; r < Rows.Count; r++)
        {
            var f = Rows[r][p];
            if (f.IsZero) continue;
            for (int i = 0; i < v.Length; i++) if (!v[i].IsZero) Rows[r][i] -= f * v[i];
        }
        Rows.Add(v); Piv.Add(p);
        return true;
    }
    public bool Contains(Q[] v) => Reduce(v).All(x => x.IsZero);
}

public static class Lin
{
    /// <summary>Coordinates of v in the (independent) list basis, or null if v is not in the span. Exact.</summary>
    public static Q[]? Coordinates(IReadOnlyList<Q[]> basis, Q[] v)
    {
        int nb = basis.Count, len = v.Length;
        var m = new Q[len, nb + 1];
        for (int i = 0; i < len; i++) { for (int j = 0; j < nb; j++) m[i, j] = basis[j][i]; m[i, nb] = v[i]; }
        int row = 0; var piv = new List<int>();
        for (int col = 0; col < nb && row < len; col++)
        {
            int p = -1;
            for (int i = row; i < len; i++) if (!m[i, col].IsZero) { p = i; break; }
            if (p < 0) return null; // basis not independent
            if (p != row) for (int j = 0; j <= nb; j++) (m[p, j], m[row, j]) = (m[row, j], m[p, j]);
            var inv = Q.One / m[row, col];
            for (int j = col; j <= nb; j++) m[row, j] *= inv;
            for (int i = 0; i < len; i++)
            {
                if (i == row) continue;
                var f = m[i, col];
                if (f.IsZero) continue;
                for (int j = col; j <= nb; j++) if (!m[row, j].IsZero) m[i, j] -= f * m[row, j];
            }
            piv.Add(col); row++;
        }
        if (piv.Count != nb) return null;
        for (int i = nb; i < len; i++) if (!m[i, nb].IsZero) return null;
        var c = new Q[nb];
        for (int j = 0; j < nb; j++) c[j] = m[j, nb];
        return c;
    }

    /// <summary>Inertia (pos, neg, zero) of a symmetric rational matrix by exact congruence diagonalisation.</summary>
    public static (int Pos, int Neg, int Zero) Inertia(Q[,] src)
    {
        int n = src.GetLength(0);
        var a = (Q[,])src.Clone();
        int pos = 0, neg = 0, zero = 0;
        var idx = Enumerable.Range(0, n).ToList();
        while (idx.Count > 0)
        {
            int p = idx.FindIndex(i => !a[i, i].IsZero);
            if (p < 0)
            {
                (int i, int j)? pq = null;
                foreach (int i in idx) { foreach (int j in idx) if (i < j && !a[i, j].IsZero) { pq = (i, j); break; } if (pq != null) break; }
                if (pq == null) { zero += idx.Count; break; }
                var (ii, jj) = pq.Value;
                for (int t = 0; t < n; t++) a[ii, t] += a[jj, t];
                for (int t = 0; t < n; t++) a[t, ii] += a[t, jj];
                continue;
            }
            int pi = idx[p];
            var d = a[pi, pi];
            if (d.Sign > 0) pos++; else neg++;
            idx.RemoveAt(p);
            foreach (int i in idx)
            {
                var f = a[i, pi] / d;
                if (f.IsZero) continue;
                for (int t = 0; t < n; t++) a[i, t] -= f * a[pi, t];
                for (int t = 0; t < n; t++) a[t, i] -= f * a[t, pi];
            }
        }
        return (pos, neg, zero);
    }

    public static Q[,] Mul(Q[,] a, Q[,] b)
    {
        int r = a.GetLength(0), k = a.GetLength(1), c = b.GetLength(1);
        var m = new Q[r, c];
        for (int i = 0; i < r; i++)
            for (int l = 0; l < k; l++)
            {
                var x = a[i, l];
                if (x.IsZero) continue;
                for (int j = 0; j < c; j++) if (!b[l, j].IsZero) m[i, j] += x * b[l, j];
            }
        return m;
    }
    public static Q[,] Sub(Q[,] a, Q[,] b)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Q[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = a[i, j] - b[i, j];
        return m;
    }
    public static Q[,] Comm(Q[,] a, Q[,] b) => Sub(Mul(a, b), Mul(b, a));
    public static Q Tr(Q[,] a) { var s = Q.Zero; for (int i = 0; i < a.GetLength(0); i++) s += a[i, i]; return s; }
    public static bool IsZero(Q[,] a) { foreach (var x in a) if (!x.IsZero) return false; return true; }
    public static Q[,] Transpose(Q[,] a)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new Q[c, r];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[j, i] = a[i, j];
        return m;
    }
    public static Q[,] Inverse(Q[,] src)
    {
        int n = src.GetLength(0);
        var m = new Q[n, 2 * n];
        for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) m[i, j] = src[i, j]; m[i, n + i] = Q.One; }
        for (int col = 0; col < n; col++)
        {
            int p = -1;
            for (int i = col; i < n; i++) if (!m[i, col].IsZero) { p = i; break; }
            if (p < 0) throw new InvalidOperationException("singular");
            if (p != col) for (int j = 0; j < 2 * n; j++) (m[p, j], m[col, j]) = (m[col, j], m[p, j]);
            var inv = Q.One / m[col, col];
            for (int j = 0; j < 2 * n; j++) m[col, j] *= inv;
            for (int i = 0; i < n; i++)
            {
                if (i == col) continue;
                var f = m[i, col];
                if (f.IsZero) continue;
                for (int j = 0; j < 2 * n; j++) if (!m[col, j].IsZero) m[i, j] -= f * m[col, j];
            }
        }
        var r = new Q[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = m[i, n + j];
        return r;
    }
    public static Q Det(Q[,] src)
    {
        int n = src.GetLength(0);
        var m = (Q[,])src.Clone();
        var det = Q.One;
        for (int col = 0; col < n; col++)
        {
            int p = -1;
            for (int i = col; i < n; i++) if (!m[i, col].IsZero) { p = i; break; }
            if (p < 0) return Q.Zero;
            if (p != col) { for (int j = 0; j < n; j++) (m[p, j], m[col, j]) = (m[col, j], m[p, j]); det = -det; }
            det *= m[col, col];
            for (int i = col + 1; i < n; i++)
            {
                var f = m[i, col] / m[col, col];
                if (f.IsZero) continue;
                for (int j = col; j < n; j++) m[i, j] -= f * m[col, j];
            }
        }
        return det;
    }
}

/// <summary>Arithmetic modulo one fixed prime. A rank computed here is a LOWER bound on the rational rank
/// (a minor that is nonzero mod p is nonzero), so "full rank mod p" certifies full rank exactly.</summary>
public static class ModP
{
    public const long P = 2147483629L;
    public static bool PrimeVerified()
    {
        for (long f = 2; f * f <= P; f++) if (P % f == 0) return false;
        return true;
    }
    public static long Pow(long b, long e)
    {
        long r = 1; b %= P; if (b < 0) b += P;
        while (e > 0) { if ((e & 1) == 1) r = r * b % P; b = b * b % P; e >>= 1; }
        return r;
    }
    public static long Inv(long a) => Pow(a, P - 2);
    public static long Of(Q q)
    {
        long d = (long)(q.D % P);
        if (d == 0) throw new InvalidOperationException("denominator divisible by the modulus");
        long n = (long)(q.N % P); if (n < 0) n += P;
        return n * Inv(d) % P;
    }
    public static long[,] Of(Q[,] a)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new long[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = Of(a[i, j]);
        return m;
    }
    public static long[,] Mul(long[,] a, long[,] b)
    {
        int n = a.GetLength(0);
        var m = new long[n, n];
        for (int i = 0; i < n; i++)
            for (int l = 0; l < n; l++)
            {
                long x = a[i, l];
                if (x == 0) continue;
                for (int j = 0; j < n; j++) { long y = b[l, j]; if (y != 0) m[i, j] = (m[i, j] + x * y) % P; }
            }
        return m;
    }
    public static long[,] Comm(long[,] a, long[,] b)
    {
        var ab = Mul(a, b); var ba = Mul(b, a);
        int n = a.GetLength(0);
        var m = new long[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { long v = ab[i, j] - ba[i, j]; m[i, j] = v < 0 ? v + P : v; }
        return m;
    }

    /// <summary>Incremental echelon basis mod p.</summary>
    public sealed class Ech
    {
        public readonly List<long[]> Rows = new();
        public readonly List<int> Piv = new();
        public int Dim => Rows.Count;
        public bool Add(long[] src)
        {
            var v = (long[])src.Clone();
            for (int r = 0; r < Rows.Count; r++)
            {
                long f = v[Piv[r]];
                if (f == 0) continue;
                var row = Rows[r];
                for (int i = Piv[r]; i < v.Length; i++) if (row[i] != 0) { long t = (v[i] - f * row[i]) % P; v[i] = t < 0 ? t + P : t; }
            }
            int p = Array.FindIndex(v, x => x != 0);
            if (p < 0) return false;
            long inv = Inv(v[p]);
            for (int i = p; i < v.Length; i++) v[i] = v[i] * inv % P;
            Rows.Add(v); Piv.Add(p);
            return true;
        }
    }
    public static int Rank(IEnumerable<long[]> rows)
    {
        var e = new Ech();
        foreach (var r in rows) e.Add(r);
        return e.Dim;
    }
}
