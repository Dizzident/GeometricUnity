using System.Numerics;

namespace P669;

/// <summary>Exact rational number (BigInteger numerator and positive denominator, lowest terms).</summary>
public readonly struct Q : IEquatable<Q>
{
    private readonly BigInteger _n;
    private readonly BigInteger _d; // 0 encodes "1" so that default(Q) == 0

    public BigInteger Num => _n;
    public BigInteger Den => _d.IsZero ? BigInteger.One : _d;

    public Q(BigInteger n)
    {
        _n = n;
        _d = BigInteger.One;
    }

    public Q(BigInteger n, BigInteger d)
    {
        if (d.IsZero) throw new DivideByZeroException();
        if (d.Sign < 0) { n = -n; d = -d; }
        if (!d.IsOne)
        {
            var g = BigInteger.GreatestCommonDivisor(n, d);
            if (!g.IsOne) { n /= g; d /= g; }
        }
        _n = n;
        _d = d;
    }

    public static readonly Q Zero = new(BigInteger.Zero);
    public static readonly Q One = new(BigInteger.One);

    public static implicit operator Q(long v) => new(new BigInteger(v));
    public static Q Of(long n, long d) => new(new BigInteger(n), new BigInteger(d));

    public bool IsZero => _n.IsZero;
    public int Sign => _n.Sign;

    public static Q operator +(Q a, Q b)
    {
        if (a._n.IsZero) return b;
        if (b._n.IsZero) return a;
        var ad = a.Den; var bd = b.Den;
        if (ad.IsOne && bd.IsOne) return new Q(a._n + b._n);
        if (ad == bd) return new Q(a._n + b._n, ad);
        return new Q(a._n * bd + b._n * ad, ad * bd);
    }

    public static Q operator -(Q a) => new(-a._n, a.Den);
    public static Q operator -(Q a, Q b) => a + (-b);

    public static Q operator *(Q a, Q b)
    {
        if (a._n.IsZero || b._n.IsZero) return Zero;
        var ad = a.Den; var bd = b.Den;
        if (ad.IsOne && bd.IsOne) return new Q(a._n * b._n);
        return new Q(a._n * b._n, ad * bd);
    }

    public static Q operator /(Q a, Q b)
    {
        if (b._n.IsZero) throw new DivideByZeroException();
        return new Q(a._n * b.Den, a.Den * b._n);
    }

    public static bool operator ==(Q a, Q b) => a._n == b._n && a.Den == b.Den;
    public static bool operator !=(Q a, Q b) => !(a == b);
    public bool Equals(Q other) => this == other;
    public override bool Equals(object? obj) => obj is Q q && this == q;
    public override int GetHashCode() => HashCode.Combine(_n, Den);
    public override string ToString() => Den.IsOne ? _n.ToString() : _n + "/" + Den;
}

/// <summary>Gaussian rational a + b i.</summary>
public readonly struct GQ : IEquatable<GQ>
{
    public readonly Q Re;
    public readonly Q Im;
    public GQ(Q re, Q im) { Re = re; Im = im; }
    public static readonly GQ Zero = new(Q.Zero, Q.Zero);
    public static readonly GQ One = new(Q.One, Q.Zero);
    public static readonly GQ I = new(Q.Zero, Q.One);
    public bool IsZero => Re.IsZero && Im.IsZero;
    public GQ Conj => new(Re, -Im);
    public Q Norm2 => Re * Re + Im * Im;
    public static implicit operator GQ(Q q) => new(q, Q.Zero);
    public static implicit operator GQ(long q) => new(q, Q.Zero);
    public static GQ operator +(GQ a, GQ b) => new(a.Re + b.Re, a.Im + b.Im);
    public static GQ operator -(GQ a, GQ b) => new(a.Re - b.Re, a.Im - b.Im);
    public static GQ operator -(GQ a) => new(-a.Re, -a.Im);
    public static GQ operator *(GQ a, GQ b) => new(a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re);
    public static GQ operator /(GQ a, GQ b)
    {
        var n2 = b.Norm2;
        var t = a * b.Conj;
        return new GQ(t.Re / n2, t.Im / n2);
    }
    public static bool operator ==(GQ a, GQ b) => a.Re == b.Re && a.Im == b.Im;
    public static bool operator !=(GQ a, GQ b) => !(a == b);
    public bool Equals(GQ other) => this == other;
    public override bool Equals(object? obj) => obj is GQ g && this == g;
    public override int GetHashCode() => HashCode.Combine(Re, Im);
    public override string ToString() => Im.IsZero ? Re.ToString() : "(" + Re + " + " + Im + " i)";
}

/// <summary>Deterministic generator of small integers (linear congruential; same recurrence as the exploration,
/// so that samples can be compared if wanted; nothing depends on that).</summary>
public sealed class Lcg
{
    private long _state;
    public Lcg(long seed) { _state = seed & 0xFFFFFFFFL; }
    public int Next(int lo, int hi)
    {
        _state = (1103515245L * _state + 12345L) & 0x7FFFFFFFL;
        return lo + (int)((_state >> 8) % (hi - lo + 1));
    }
}

public static class Lin
{
    public const long P1 = 2147483629L;
    public const long P2 = 2147483587L;

    /// <summary>Exact rank over Q (fraction elimination). The array is destroyed.</summary>
    public static int RankQ(Q[][] m)
    {
        int rows = m.Length;
        if (rows == 0) return 0;
        int cols = m[0].Length;
        int r = 0;
        for (int c = 0; c < cols && r < rows; c++)
        {
            int piv = -1;
            for (int i = r; i < rows; i++) if (!m[i][c].IsZero) { piv = i; break; }
            if (piv < 0) continue;
            (m[r], m[piv]) = (m[piv], m[r]);
            var pv = m[r][c];
            for (int i = r + 1; i < rows; i++)
            {
                if (m[i][c].IsZero) continue;
                var f = m[i][c] / pv;
                var ri = m[i]; var rr = m[r];
                for (int j = c; j < cols; j++) if (!rr[j].IsZero) ri[j] = ri[j] - f * rr[j];
            }
            r++;
        }
        return r;
    }

    /// <summary>Exact determinant over Q (fraction elimination). The array is destroyed.</summary>
    public static Q DetQ(Q[][] m)
    {
        int n = m.Length;
        Q det = Q.One;
        for (int c = 0; c < n; c++)
        {
            int piv = -1;
            for (int i = c; i < n; i++) if (!m[i][c].IsZero) { piv = i; break; }
            if (piv < 0) return Q.Zero;
            if (piv != c) { (m[c], m[piv]) = (m[piv], m[c]); det = -det; }
            var pv = m[c][c];
            det *= pv;
            for (int i = c + 1; i < n; i++)
            {
                if (m[i][c].IsZero) continue;
                var f = m[i][c] / pv;
                var ri = m[i]; var rr = m[c];
                for (int j = c; j < n; j++) if (!rr[j].IsZero) ri[j] = ri[j] - f * rr[j];
            }
        }
        return det;
    }

    /// <summary>Solve target = sum_k c_k basis_k exactly; null if not in the span. Vectors are long rational lists.</summary>
    public static Q[]? SolveCombo(Q[] target, Q[][] basis)
    {
        int k = basis.Length;
        int len = target.Length;
        // columns = basis vectors and target; eliminate on a (len x (k+1)) system through pivots chosen per basis vector
        var red = new List<(Q[] v, Q[] c, int pi)>();
        for (int i = 0; i < k; i++)
        {
            var v = (Q[])basis[i].Clone();
            var c = new Q[k];
            c[i] = Q.One;
            foreach (var (pv, pc, pi) in red)
            {
                if (v[pi].IsZero) continue;
                var f = v[pi] / pv[pi];
                for (int j = 0; j < len; j++) if (!pv[j].IsZero) v[j] = v[j] - f * pv[j];
                for (int j = 0; j < k; j++) c[j] = c[j] - f * pc[j];
            }
            int p = Array.FindIndex(v, x => !x.IsZero);
            if (p >= 0) red.Add((v, c, p));
        }
        var t = (Q[])target.Clone();
        var sol = new Q[k];
        foreach (var (pv, pc, pi) in red)
        {
            if (t[pi].IsZero) continue;
            var f = t[pi] / pv[pi];
            for (int j = 0; j < len; j++) if (!pv[j].IsZero) t[j] = t[j] - f * pv[j];
            for (int j = 0; j < k; j++) sol[j] = sol[j] + f * pc[j];
        }
        return t.Any(x => !x.IsZero) ? null : sol;
    }

    public static long PowMod(long a, long e, long p)
    {
        long r = 1; a %= p; if (a < 0) a += p;
        while (e > 0)
        {
            if ((e & 1) != 0) r = (long)((UInt128)r * (UInt128)a % (UInt128)p);
            a = (long)((UInt128)a * (UInt128)a % (UInt128)p);
            e >>= 1;
        }
        return r;
    }

    /// <summary>Rank modulo a prime below 2^31 of a dense matrix given as rows (entries already reduced to [0,p)).
    /// The array is destroyed.</summary>
    public static int RankMod(long[][] m, long p)
    {
        int rows = m.Length;
        if (rows == 0) return 0;
        int cols = m[0].Length;
        int r = 0;
        var nzIdx = new int[cols];
        for (int c = 0; c < cols && r < rows; c++)
        {
            int piv = -1;
            for (int i = r; i < rows; i++) if (m[i][c] != 0) { piv = i; break; }
            if (piv < 0) continue;
            (m[r], m[piv]) = (m[piv], m[r]);
            var pr = m[r];
            long inv = PowMod(pr[c], p - 2, p);
            int cnt = 0;
            for (int j = c; j < cols; j++)
            {
                if (pr[j] == 0) continue;
                pr[j] = pr[j] * inv % p;
                nzIdx[cnt++] = j;
            }
            for (int i = r + 1; i < rows; i++)
            {
                var ri = m[i];
                long f = ri[c];
                if (f == 0) continue;
                long nf = p - f;
                for (int q = 0; q < cnt; q++)
                {
                    int j = nzIdx[q];
                    ri[j] = (ri[j] + nf * pr[j]) % p;
                }
            }
            r++;
        }
        return r;
    }

    /// <summary>Incremental row space modulo p: returns true if the row increased the rank.</summary>
    public sealed class ModRowSpace
    {
        private readonly long _p;
        private readonly int _cols;
        private readonly long[]?[] _pivot;
        public int Rank { get; private set; }
        public ModRowSpace(int cols, long p) { _cols = cols; _p = p; _pivot = new long[cols][]; }
        public bool Add(long[] row)
        {
            for (int c = 0; c < _cols; c++)
            {
                long f = row[c];
                if (f == 0) continue;
                var pv = _pivot[c];
                if (pv == null)
                {
                    long inv = PowMod(f, _p - 2, _p);
                    for (int j = c; j < _cols; j++) row[j] = row[j] * inv % _p;
                    _pivot[c] = row;
                    Rank++;
                    return true;
                }
                long nf = _p - f;
                for (int j = c; j < _cols; j++)
                {
                    if (pv[j] != 0) row[j] = (row[j] + nf * pv[j]) % _p;
                }
            }
            return false;
        }
    }

    // ---- Gaussian-rational linear algebra (small matrices) ----

    public static GQ DetG(GQ[,] a)
    {
        int n = a.GetLength(0);
        var m = (GQ[,])a.Clone();
        GQ det = GQ.One;
        for (int c = 0; c < n; c++)
        {
            int piv = -1;
            for (int i = c; i < n; i++) if (!m[i, c].IsZero) { piv = i; break; }
            if (piv < 0) return GQ.Zero;
            if (piv != c)
            {
                for (int j = 0; j < n; j++) (m[c, j], m[piv, j]) = (m[piv, j], m[c, j]);
                det = -det;
            }
            var pv = m[c, c];
            det *= pv;
            for (int i = c + 1; i < n; i++)
            {
                if (m[i, c].IsZero) continue;
                var f = m[i, c] / pv;
                for (int j = c; j < n; j++) if (!m[c, j].IsZero) m[i, j] = m[i, j] - f * m[c, j];
            }
        }
        return det;
    }

    /// <summary>Basis of the right kernel of a (columns of the result).</summary>
    public static List<GQ[]> KernelG(GQ[,] a)
    {
        int rows = a.GetLength(0), cols = a.GetLength(1);
        var m = (GQ[,])a.Clone();
        var pivCols = new List<int>();
        int r = 0;
        for (int c = 0; c < cols && r < rows; c++)
        {
            int piv = -1;
            for (int i = r; i < rows; i++) if (!m[i, c].IsZero) { piv = i; break; }
            if (piv < 0) continue;
            if (piv != r) for (int j = 0; j < cols; j++) (m[r, j], m[piv, j]) = (m[piv, j], m[r, j]);
            var pv = m[r, c];
            for (int j = 0; j < cols; j++) m[r, j] = m[r, j] / pv;
            for (int i = 0; i < rows; i++)
            {
                if (i == r || m[i, c].IsZero) continue;
                var f = m[i, c];
                for (int j = 0; j < cols; j++) if (!m[r, j].IsZero) m[i, j] = m[i, j] - f * m[r, j];
            }
            pivCols.Add(c);
            r++;
        }
        var res = new List<GQ[]>();
        for (int c = 0; c < cols; c++)
        {
            if (pivCols.Contains(c)) continue;
            var v = new GQ[cols];
            v[c] = GQ.One;
            for (int k = 0; k < pivCols.Count; k++) v[pivCols[k]] = -m[k, c];
            res.Add(v);
        }
        return res;
    }

    /// <summary>Exact inertia (positive, negative, zero) of a Hermitian Gaussian-rational matrix by congruence.</summary>
    public static (int pos, int neg, int zero) InertiaHermitian(GQ[,] a)
    {
        int n = a.GetLength(0);
        var m = (GQ[,])a.Clone();
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                if (m[i, j] != m[j, i].Conj) throw new InvalidOperationException("matrix is not Hermitian");
        int pos = 0, neg = 0, zero = 0;
        var active = Enumerable.Range(0, n).ToList();
        while (active.Count > 0)
        {
            int p = -1;
            foreach (var i in active) if (!m[i, i].IsZero) { p = i; break; }
            if (p < 0)
            {
                // all active diagonal entries vanish: look for an off-diagonal entry
                int pi = -1, pj = -1;
                foreach (var i in active)
                {
                    foreach (var j in active) if (i != j && !m[i, j].IsZero) { pi = i; pj = j; break; }
                    if (pi >= 0) break;
                }
                if (pi < 0) { zero += active.Count; break; }
                // basis change e_i -> e_i + conj(m_ij)^* ... choose w = e_i + c e_j with c = conj(m[i,j]) so that
                // w^dagger M w = c m_ij + conj(c m_ij) = 2 |m_ij|^2 > 0
                var c = m[pi, pj].Conj;
                // row_i += conj(c) row_j ; col_i += c col_j   (congruence by the elementary matrix E = 1 + c e_j e_i^T)
                for (int k = 0; k < n; k++) m[pi, k] = m[pi, k] + c.Conj * m[pj, k];
                for (int k = 0; k < n; k++) m[k, pi] = m[k, pi] + c * m[k, pj];
                continue;
            }
            var d = m[p, p];
            if (!d.Im.IsZero) throw new InvalidOperationException("non-real diagonal");
            if (d.Re.Sign > 0) pos++; else neg++;
            active.Remove(p);
            foreach (var i in active)
            {
                if (m[i, p].IsZero) continue;
                var f = m[i, p] / d;
                foreach (var k in active) m[i, k] = m[i, k] - f * m[p, k];
            }
            foreach (var i in active) { m[i, p] = GQ.Zero; m[p, i] = GQ.Zero; }
        }
        return (pos, neg, zero);
    }
}
