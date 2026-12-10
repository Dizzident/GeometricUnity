using System.Numerics;

namespace P662;

/// <summary>Exact rational.</summary>
public readonly struct Q : IEquatable<Q>
{
    private readonly BigInteger _n;
    private readonly BigInteger _d;
    public BigInteger N => _n;
    public BigInteger D => _d.IsZero ? BigInteger.One : _d;

    public Q(BigInteger n, BigInteger d)
    {
        if (d.IsZero) throw new DivideByZeroException();
        if (d.Sign < 0) { n = -n; d = -d; }
        var g = BigInteger.GreatestCommonDivisor(BigInteger.Abs(n), d);
        if (!g.IsOne) { n /= g; d /= g; }
        _n = n; _d = d;
    }

    public static readonly Q Zero = new(0, 1);
    public static readonly Q One = new(1, 1);
    public static implicit operator Q(int v) => new(v, 1);
    public static implicit operator Q(long v) => new(v, 1);
    public bool IsZero => _n.IsZero;
    public int Sign => _n.Sign;
    public static Q operator +(Q a, Q b) => new(a.N * b.D + b.N * a.D, a.D * b.D);
    public static Q operator -(Q a, Q b) => new(a.N * b.D - b.N * a.D, a.D * b.D);
    public static Q operator -(Q a) => new(-a.N, a.D);
    public static Q operator *(Q a, Q b) => new(a.N * b.N, a.D * b.D);
    public static Q operator /(Q a, Q b) => new(a.N * b.D, a.D * b.N);
    public static bool operator ==(Q a, Q b) => a.N == b.N && a.D == b.D;
    public static bool operator !=(Q a, Q b) => !(a == b);
    public bool Equals(Q other) => this == other;
    public override bool Equals(object? obj) => obj is Q q && this == q;
    public override int GetHashCode() => HashCode.Combine(N, D);
    public override string ToString() => D.IsOne ? N.ToString() : $"{N}/{D}";
}

/// <summary>Exact Gaussian rational.</summary>
public readonly struct GQ : IEquatable<GQ>
{
    public readonly Q Re;
    public readonly Q Im;
    public GQ(Q re, Q im) { Re = re; Im = im; }
    public static readonly GQ Zero = new(Q.Zero, Q.Zero);
    public static readonly GQ One = new(Q.One, Q.Zero);
    public static readonly GQ I = new(Q.Zero, Q.One);
    public static implicit operator GQ(int v) => new(v, Q.Zero);
    public static implicit operator GQ(Q v) => new(v, Q.Zero);
    public bool IsZero => Re.IsZero && Im.IsZero;
    public bool IsReal => Im.IsZero;
    public GQ Conj => new(Re, -Im);
    public Q NormSq => Re * Re + Im * Im;
    public static GQ operator +(GQ a, GQ b) => new(a.Re + b.Re, a.Im + b.Im);
    public static GQ operator -(GQ a, GQ b) => new(a.Re - b.Re, a.Im - b.Im);
    public static GQ operator -(GQ a) => new(-a.Re, -a.Im);
    public static GQ operator *(GQ a, GQ b) => new(a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re);
    public static GQ operator /(GQ a, GQ b)
    {
        var n = b.NormSq;
        var c = a * b.Conj;
        return new GQ(c.Re / n, c.Im / n);
    }
    public static bool operator ==(GQ a, GQ b) => a.Re == b.Re && a.Im == b.Im;
    public static bool operator !=(GQ a, GQ b) => !(a == b);
    public bool Equals(GQ other) => this == other;
    public override bool Equals(object? obj) => obj is GQ q && this == q;
    public override int GetHashCode() => HashCode.Combine(Re, Im);
    public override string ToString() => Im.IsZero ? Re.ToString() : Re.IsZero ? $"{Im}i" : $"({Re}+{Im}i)";
}

/// <summary>Dense exact linear algebra over the Gaussian rationals.</summary>
public static class LA
{
    public static GQ[,] Zero(int r, int c)
    {
        var m = new GQ[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = GQ.Zero;
        return m;
    }

    public static GQ[,] Id(int n)
    {
        var m = Zero(n, n);
        for (int i = 0; i < n; i++) m[i, i] = GQ.One;
        return m;
    }

    public static GQ[,] Mul(GQ[,] a, GQ[,] b)
    {
        int r = a.GetLength(0), k = a.GetLength(1), c = b.GetLength(1);
        if (b.GetLength(0) != k) throw new ArgumentException("shape");
        var m = Zero(r, c);
        for (int i = 0; i < r; i++)
            for (int l = 0; l < k; l++)
            {
                var x = a[i, l];
                if (x.IsZero) continue;
                for (int j = 0; j < c; j++)
                {
                    var y = b[l, j];
                    if (y.IsZero) continue;
                    m[i, j] = m[i, j] + x * y;
                }
            }
        return m;
    }

    public static GQ[,] Mul(GQ[,] a, GQ[,] b, GQ[,] c) => Mul(Mul(a, b), c);

    public static GQ[,] Add(GQ[,] a, GQ[,] b)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new GQ[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = a[i, j] + b[i, j];
        return m;
    }

    public static GQ[,] Sub(GQ[,] a, GQ[,] b) => Add(a, Scale(b, -GQ.One));

    public static GQ[,] Scale(GQ[,] a, GQ s)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new GQ[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = a[i, j] * s;
        return m;
    }

    public static GQ[,] Dagger(GQ[,] a)
    {
        int r = a.GetLength(0), c = a.GetLength(1);
        var m = new GQ[c, r];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[j, i] = a[i, j].Conj;
        return m;
    }

    public static bool IsZero(GQ[,] a)
    {
        foreach (var x in a) if (!x.IsZero) return false;
        return true;
    }

    public static bool Equal(GQ[,] a, GQ[,] b) => IsZero(Sub(a, b));

    public static bool IsHermitian(GQ[,] a) => Equal(a, Dagger(a));

    /// <summary>Reduced row echelon form; returns pivot columns.</summary>
    public static (GQ[,] R, List<int> Pivots) Rref(GQ[,] src)
    {
        int r = src.GetLength(0), c = src.GetLength(1);
        var m = (GQ[,])src.Clone();
        var piv = new List<int>();
        int row = 0;
        for (int col = 0; col < c && row < r; col++)
        {
            int p = -1;
            for (int i = row; i < r; i++) if (!m[i, col].IsZero) { p = i; break; }
            if (p < 0) continue;
            if (p != row) for (int j = 0; j < c; j++) (m[p, j], m[row, j]) = (m[row, j], m[p, j]);
            var inv = GQ.One / m[row, col];
            for (int j = col; j < c; j++) m[row, j] = m[row, j] * inv;
            for (int i = 0; i < r; i++)
            {
                if (i == row) continue;
                var f = m[i, col];
                if (f.IsZero) continue;
                for (int j = col; j < c; j++) if (!m[row, j].IsZero) m[i, j] = m[i, j] - f * m[row, j];
            }
            piv.Add(col);
            row++;
        }
        return (m, piv);
    }

    public static int Rank(GQ[,] a) => a.GetLength(0) == 0 || a.GetLength(1) == 0 ? 0 : Rref(a).Pivots.Count;

    /// <summary>Basis of {v : M v = 0} as the columns of the returned matrix.</summary>
    public static GQ[,] NullSpace(GQ[,] m)
    {
        int c = m.GetLength(1);
        if (m.GetLength(0) == 0) return Id(c);
        var (r, piv) = Rref(m);
        var free = Enumerable.Range(0, c).Where(j => !piv.Contains(j)).ToList();
        var ns = Zero(c, free.Count);
        for (int k = 0; k < free.Count; k++)
        {
            ns[free[k], k] = GQ.One;
            for (int i = 0; i < piv.Count; i++) ns[piv[i], k] = -r[i, free[k]];
        }
        return ns;
    }

    public static GQ[,] VStack(params GQ[][,] ms)
    {
        int c = ms[0].GetLength(1), r = ms.Sum(x => x.GetLength(0));
        var m = Zero(r, c);
        int o = 0;
        foreach (var x in ms)
        {
            for (int i = 0; i < x.GetLength(0); i++) for (int j = 0; j < c; j++) m[o + i, j] = x[i, j];
            o += x.GetLength(0);
        }
        return m;
    }

    public static GQ[,] HStack(params GQ[][,] ms)
    {
        int r = ms[0].GetLength(0), c = ms.Sum(x => x.GetLength(1));
        var m = Zero(r, c);
        int o = 0;
        foreach (var x in ms)
        {
            for (int i = 0; i < r; i++) for (int j = 0; j < x.GetLength(1); j++) m[i, o + j] = x[i, j];
            o += x.GetLength(1);
        }
        return m;
    }

    public static GQ[,] Cols(GQ[,] m, IEnumerable<int> cols)
    {
        var list = cols.ToList();
        int r = m.GetLength(0);
        var o = Zero(r, list.Count);
        for (int k = 0; k < list.Count; k++) for (int i = 0; i < r; i++) o[i, k] = m[i, list[k]];
        return o;
    }

    public static GQ Det(GQ[,] src)
    {
        int n = src.GetLength(0);
        if (n == 0) return GQ.One;
        var m = (GQ[,])src.Clone();
        GQ det = GQ.One;
        for (int col = 0; col < n; col++)
        {
            int p = -1;
            for (int i = col; i < n; i++) if (!m[i, col].IsZero) { p = i; break; }
            if (p < 0) return GQ.Zero;
            if (p != col)
            {
                for (int j = 0; j < n; j++) (m[p, j], m[col, j]) = (m[col, j], m[p, j]);
                det = -det;
            }
            det = det * m[col, col];
            var inv = GQ.One / m[col, col];
            for (int i = col + 1; i < n; i++)
            {
                var f = m[i, col] * inv;
                if (f.IsZero) continue;
                for (int j = col; j < n; j++) m[i, j] = m[i, j] - f * m[col, j];
            }
        }
        return det;
    }

    /// <summary>Exact inertia (positive, negative, zero) of a Hermitian matrix by congruence.</summary>
    public static (int Pos, int Neg, int Zero) Inertia(GQ[,] src)
    {
        int n = src.GetLength(0);
        if (n == 0) return (0, 0, 0);
        if (!IsHermitian(src)) throw new ArgumentException("not Hermitian");
        var h = (GQ[,])src.Clone();
        int pos = 0, neg = 0;
        for (int k = 0; k < n; k++)
        {
            int p = -1;
            for (int i = k; i < n; i++) if (!h[i, i].IsZero) { p = i; break; }
            if (p < 0)
            {
                int pj = -1, pk = -1;
                for (int i = k; i < n && pj < 0; i++)
                    for (int j = i + 1; j < n; j++)
                        if (!h[i, j].IsZero) { pj = i; pk = j; break; }
                if (pj < 0) return (pos, neg, n - k);
                // e_pj -> e_pj + t e_pk with t = conj(h[pj,pk]) gives diagonal 2|h|^2 > 0
                var t = h[pj, pk].Conj;
                for (int i = 0; i < n; i++) h[i, pj] = h[i, pj] + t * h[i, pk];
                for (int j = 0; j < n; j++) h[pj, j] = h[pj, j] + t.Conj * h[pk, j];
                p = pj;
            }
            if (p != k)
            {
                for (int j = 0; j < n; j++) (h[p, j], h[k, j]) = (h[k, j], h[p, j]);
                for (int i = 0; i < n; i++) (h[i, p], h[i, k]) = (h[i, k], h[i, p]);
            }
            var d = h[k, k];
            if (!d.IsReal) throw new InvalidOperationException("non-real pivot");
            if (d.Re.Sign > 0) pos++; else neg++;
            for (int i = k + 1; i < n; i++)
            {
                var f = h[i, k] / d;
                if (f.IsZero) continue;
                for (int j = k; j < n; j++) h[i, j] = h[i, j] - f * h[k, j];
            }
            for (int i = k + 1; i < n; i++) { h[i, k] = GQ.Zero; h[k, i] = GQ.Zero; }
        }
        return (pos, neg, 0);
    }

    /// <summary>Coefficients (ascending) of the polynomial through the given points.</summary>
    public static Q[] Interpolate(Q[] xs, Q[] ys)
    {
        int n = xs.Length;
        var m = Zero(n, n + 1);
        for (int i = 0; i < n; i++)
        {
            Q pw = Q.One;
            for (int j = 0; j < n; j++) { m[i, j] = pw; pw = pw * xs[i]; }
            m[i, n] = ys[i];
        }
        var (r, piv) = Rref(m);
        if (piv.Count != n || piv[^1] == n) throw new InvalidOperationException("interpolation");
        return Enumerable.Range(0, n).Select(i => r[i, n].Re).ToArray();
    }

    public static Q PolyEval(Q[] c, Q x)
    {
        Q s = Q.Zero;
        for (int i = c.Length - 1; i >= 0; i--) s = s * x + c[i];
        return s;
    }

    /// <summary>Divide by (x - root); the remainder must vanish.</summary>
    public static Q[] DivideByRoot(Q[] c, Q root)
    {
        int n = c.Length - 1;
        var q = new Q[n];
        Q carry = Q.Zero;
        for (int i = n; i >= 1; i--) { carry = c[i] + carry * root; q[i - 1] = carry; }
        return q;
    }

    public static int Degree(Q[] c)
    {
        for (int i = c.Length - 1; i >= 0; i--) if (!c[i].IsZero) return i;
        return -1;
    }
}
