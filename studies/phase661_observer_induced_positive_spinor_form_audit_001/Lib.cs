using System.Numerics;
using Phase660;

namespace Phase661;

/// <summary>Exact rational number. default(Q) is zero.</summary>
public readonly struct Q : IEquatable<Q>
{
    private readonly BigInteger _n, _d;
    public BigInteger Num => _n;
    public BigInteger Den => _d.IsZero ? BigInteger.One : _d;
    public Q(BigInteger n, BigInteger d)
    {
        if (d.IsZero) throw new DivideByZeroException();
        if (d.Sign < 0) { n = -n; d = -d; }
        var g = BigInteger.GreatestCommonDivisor(BigInteger.Abs(n), d);
        if (!g.IsOne) { n /= g; d /= g; }
        _n = n; _d = d;
    }
    public static implicit operator Q(long v) => new(v, 1);
    public static Q F(long n, long d) => new(n, d);
    public bool IsZero => _n.IsZero;
    public int Sign => _n.Sign;
    public static Q operator +(Q a, Q b) => new(a.Num * b.Den + b.Num * a.Den, a.Den * b.Den);
    public static Q operator -(Q a, Q b) => new(a.Num * b.Den - b.Num * a.Den, a.Den * b.Den);
    public static Q operator -(Q a) => new(-a.Num, a.Den);
    public static Q operator *(Q a, Q b) => new(a.Num * b.Num, a.Den * b.Den);
    public static Q operator /(Q a, Q b) => new(a.Num * b.Den, a.Den * b.Num);
    public static bool operator ==(Q a, Q b) => a.Equals(b);
    public static bool operator !=(Q a, Q b) => !a.Equals(b);
    public bool Equals(Q o) => Num == o.Num && Den == o.Den;
    public override bool Equals(object? o) => o is Q q && Equals(q);
    public override int GetHashCode() => HashCode.Combine(Num, Den);
    public override string ToString() => Den.IsOne ? Num.ToString() : $"{Num}/{Den}";
}

/// <summary>Exact rational linear algebra on small dense matrices.</summary>
public static class QM
{
    public static Q[,] Zero(int n, int m) => new Q[n, m];
    public static Q[,] Id(int n) { var a = new Q[n, n]; for (int i = 0; i < n; i++) a[i, i] = 1; return a; }
    public static Q[,] Mul(Q[,] a, Q[,] b)
    {
        int n = a.GetLength(0), k = a.GetLength(1), m = b.GetLength(1);
        var c = new Q[n, m];
        for (int i = 0; i < n; i++)
            for (int l = 0; l < k; l++)
            {
                if (a[i, l].IsZero) continue;
                for (int j = 0; j < m; j++) if (!b[l, j].IsZero) c[i, j] = c[i, j] + a[i, l] * b[l, j];
            }
        return c;
    }
    public static Q[,] T(Q[,] a)
    {
        int n = a.GetLength(0), m = a.GetLength(1);
        var c = new Q[m, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) c[j, i] = a[i, j];
        return c;
    }
    public static Q[,] Add(Q[,] a, Q[,] b, long sb = 1)
    {
        int n = a.GetLength(0), m = a.GetLength(1);
        var c = new Q[n, m];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) c[i, j] = a[i, j] + (Q)sb * b[i, j];
        return c;
    }
    public static Q[,] Scale(Q[,] a, Q s)
    {
        int n = a.GetLength(0), m = a.GetLength(1);
        var c = new Q[n, m];
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) c[i, j] = a[i, j] * s;
        return c;
    }
    public static bool Eq(Q[,] a, Q[,] b)
    {
        int n = a.GetLength(0), m = a.GetLength(1);
        if (b.GetLength(0) != n || b.GetLength(1) != m) return false;
        for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) if (a[i, j] != b[i, j]) return false;
        return true;
    }
    public static bool IsZero(Q[,] a) { foreach (var x in a) if (!x.IsZero) return false; return true; }

    /// <summary>Reduced row echelon form in place; returns the pivot columns.</summary>
    public static List<int> Rref(Q[,] a)
    {
        int n = a.GetLength(0), m = a.GetLength(1), r = 0;
        var piv = new List<int>();
        for (int c = 0; c < m && r < n; c++)
        {
            int p = -1;
            for (int i = r; i < n; i++) if (!a[i, c].IsZero) { p = i; break; }
            if (p < 0) continue;
            if (p != r) for (int j = 0; j < m; j++) (a[p, j], a[r, j]) = (a[r, j], a[p, j]);
            var inv = (Q)1 / a[r, c];
            for (int j = c; j < m; j++) if (!a[r, j].IsZero) a[r, j] = a[r, j] * inv;
            for (int i = 0; i < n; i++)
            {
                if (i == r || a[i, c].IsZero) continue;
                var f = a[i, c];
                for (int j = c; j < m; j++) if (!a[r, j].IsZero) a[i, j] = a[i, j] - f * a[r, j];
            }
            piv.Add(c); r++;
        }
        return piv;
    }
    public static int Rank(Q[,] a) => Rref((Q[,])a.Clone()).Count;

    /// <summary>Basis of the null space {x : a x = 0}.</summary>
    public static List<Q[]> Null(Q[,] a)
    {
        var w = (Q[,])a.Clone();
        var piv = Rref(w);
        int m = a.GetLength(1);
        var res = new List<Q[]>();
        var isPiv = new bool[m];
        foreach (int c in piv) isPiv[c] = true;
        for (int free = 0; free < m; free++)
        {
            if (isPiv[free]) continue;
            var x = new Q[m];
            x[free] = 1;
            for (int r = 0; r < piv.Count; r++) x[piv[r]] = -w[r, free];
            res.Add(x);
        }
        return res;
    }

    public static Q[,] Rows(IReadOnlyList<Q[]> v)
    {
        int m = v.Count == 0 ? 0 : v[0].Length;
        var a = new Q[v.Count, m];
        for (int i = 0; i < v.Count; i++) for (int j = 0; j < m; j++) a[i, j] = v[i][j];
        return a;
    }

    /// <summary>Exact inertia (positive, negative, zero) of a symmetric rational matrix by congruence diagonalisation.</summary>
    public static (int Pos, int Neg, int Zero) Inertia(Q[,] s)
    {
        int n = s.GetLength(0);
        var a = (Q[,])s.Clone();
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (a[i, j] != a[j, i]) throw new ArgumentException("not symmetric");
        int pos = 0, neg = 0, zero = 0;
        for (int k = 0; k < n; k++)
        {
            int p = -1;
            for (int i = k; i < n; i++) if (!a[i, i].IsZero) { p = i; break; }
            if (p < 0)
            {
                int pi = -1, pj = -1;
                for (int i = k; i < n && pi < 0; i++) for (int j = i + 1; j < n; j++) if (!a[i, j].IsZero) { pi = i; pj = j; break; }
                if (pi < 0) { zero += n - k; break; }
                // congruence: row_pi += row_pj, col_pi += col_pj; new diagonal entry 2 a[pi,pj] != 0
                for (int j = 0; j < n; j++) a[pi, j] = a[pi, j] + a[pj, j];
                for (int i = 0; i < n; i++) a[i, pi] = a[i, pi] + a[i, pj];
                p = pi;
            }
            if (p != k)
            {
                for (int j = 0; j < n; j++) (a[p, j], a[k, j]) = (a[k, j], a[p, j]);
                for (int i = 0; i < n; i++) (a[i, p], a[i, k]) = (a[i, k], a[i, p]);
            }
            var d = a[k, k];
            if (d.Sign > 0) pos++; else neg++;
            var col = new Q[n];
            for (int i = k + 1; i < n; i++) col[i] = a[i, k];
            for (int i = k + 1; i < n; i++)
            {
                if (col[i].IsZero) continue;
                var f = col[i] / d;
                for (int j = k + 1; j < n; j++) if (!col[j].IsZero) a[i, j] = a[i, j] - f * col[j];
            }
            for (int i = k + 1; i < n; i++) { a[i, k] = 0; a[k, i] = 0; }
        }
        return (pos, neg, zero);
    }
}

/// <summary>Sym^2 of the cotangent space of R^{1,3}, g = diag(-1,1,1,1), coordinates h_ab (a &lt;= b), and the fibre metric G_lambda.</summary>
public static class Sym2
{
    public static readonly (int A, int B)[] Idx =
        (from a in Enumerable.Range(0, 4) from b in Enumerable.Range(a, 4 - a) select (a, b)).ToArray();
    public static readonly long[] Gd = { -1, 1, 1, 1 };

    public static Q[] Vec(Q[,] h) => Idx.Select(p => h[p.A, p.B]).ToArray();
    public static Q[,] Mat(Q[] v)
    {
        var h = new Q[4, 4];
        for (int i = 0; i < 10; i++) { h[Idx[i].A, Idx[i].B] = v[i]; h[Idx[i].B, Idx[i].A] = v[i]; }
        return h;
    }
    public static Q[,] MetricG() { var g = new Q[4, 4]; for (int a = 0; a < 4; a++) g[a, a] = Gd[a]; return g; }
    public static Q Trace(Q[,] h) { Q t = 0; for (int a = 0; a < 4; a++) t = t + (Q)Gd[a] * h[a, a]; return t; }
    public static Q A(Q[,] h, Q[,] k)
    {
        Q s = 0;
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) s = s + (Q)(Gd[a] * Gd[b]) * h[a, b] * k[a, b];
        return s;
    }
    public static Q B(Q[,] h, Q[,] k) => Trace(h) * Trace(k);
    public static Q G(Q[] h, Q[] k, Q lam) { var H = Mat(h); var K = Mat(k); return A(H, K) - lam * B(H, K); }

    /// <summary>10 x 10 Gram matrices of A and B in the coordinate basis (unit symmetric tensors).</summary>
    public static (Q[,] A, Q[,] B) GramAB()
    {
        var a = new Q[10, 10]; var b = new Q[10, 10];
        for (int i = 0; i < 10; i++)
            for (int j = 0; j < 10; j++)
            {
                var ei = new Q[10]; ei[i] = 1; var ej = new Q[10]; ej[j] = 1;
                a[i, j] = A(Mat(ei), Mat(ej)); b[i, j] = B(Mat(ei), Mat(ej));
            }
        return (a, b);
    }
    public static Q[,] GramG(Q lam) { var (a, b) = GramAB(); return QM.Add(a, QM.Scale(b, -lam)); }

    /// <summary>Gram matrix of a list of vectors with respect to a 10 x 10 form.</summary>
    public static Q[,] Gram(IReadOnlyList<Q[]> v, Q[,] form)
    {
        var r = QM.Rows(v);
        return QM.Mul(QM.Mul(r, form), QM.T(r));
    }

    /// <summary>Matrix on coordinates of the linear map h -> f(h).</summary>
    public static Q[,] Op(Func<Q[,], Q[,]> f)
    {
        var m = new Q[10, 10];
        for (int j = 0; j < 10; j++)
        {
            var e = new Q[10]; e[j] = 1;
            var img = Vec(f(Mat(e)));
            for (int i = 0; i < 10; i++) m[i, j] = img[i];
        }
        return m;
    }
    /// <summary>Lie algebra action on covariant symmetric tensors: delta h = -(X^T h + h X) for X acting on vectors.</summary>
    public static Q[,] D(Q[,] x) => Op(h => QM.Scale(QM.Add(QM.Mul(QM.T(x), h), QM.Mul(h, x)), -1));
    /// <summary>Finite action h -> L^-T h L^-1 with L^-1 = g L^T g.</summary>
    public static Q[,] DFinite(Q[,] l)
    {
        var g = MetricG();
        var inv = QM.Mul(QM.Mul(g, QM.T(l)), g);
        return Op(h => QM.Mul(QM.Mul(QM.T(inv), h), inv));
    }
    public static Q[] Lower(Q[] u) => Enumerable.Range(0, 4).Select(a => (Q)Gd[a] * u[a]).ToArray();
    public static Q Dot(Q[] u, Q[] v) { Q s = 0; for (int a = 0; a < 4; a++) s = s + (Q)Gd[a] * u[a] * v[a]; return s; }
    /// <summary>u(.)v as a covariant symmetric tensor.</summary>
    public static Q[] SymProd(Q[] u, Q[] v)
    {
        var ul = Lower(u); var vl = Lower(v);
        var h = new Q[4, 4];
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) h[a, b] = ul[a] * vl[b] + vl[a] * ul[b];
        return Vec(h);
    }
    /// <summary>N_u from its definition: span{u(.)v : v perp u} + R g, with u-perp obtained as a null space.</summary>
    public static List<Q[]> NegativePlane(Q[] u)
    {
        var row = new Q[1, 4];
        var ul = Lower(u);
        for (int a = 0; a < 4; a++) row[0, a] = ul[a];
        var perp = QM.Null(row);
        var res = perp.Select(v => SymProd(u, v)).ToList();
        res.Add(Vec(MetricG()));
        return res;
    }
    /// <summary>G-orthogonal complement of a span.</summary>
    public static List<Q[]> OrthoComplement(IReadOnlyList<Q[]> span, Q[,] gram) => QM.Null(QM.Mul(QM.Rows(span), gram));
    /// <summary>Involution -1 on N, +1 on its G-orthogonal complement, as a 10 x 10 matrix (N must be G-nondegenerate).</summary>
    public static Q[,] Involution(IReadOnlyList<Q[]> n, Q[,] gram)
    {
        // projector onto N: P = N^T (N G N^T)^-1 N G; computed by solving through the complement basis instead of inverting
        var comp = OrthoComplement(n, gram);
        var basis = n.Concat(comp).ToList();
        var bm = QM.T(QM.Rows(basis));            // columns = basis vectors
        // theta * bm = bm * diag(-1.., +1..)  =>  theta = bm * D * bm^-1 ; solve via augmented elimination
        int d = 10;
        var aug = new Q[d, 2 * d];
        for (int i = 0; i < d; i++) { for (int j = 0; j < d; j++) aug[i, j] = bm[i, j]; aug[i, d + i] = 1; }
        var piv = QM.Rref(aug);
        if (piv.Count != d || piv[d - 1] != d - 1) throw new InvalidOperationException("degenerate splitting");
        var inv = new Q[d, d];
        for (int i = 0; i < d; i++) for (int j = 0; j < d; j++) inv[i, j] = aug[i, d + j];
        var dg = new Q[d, d];
        for (int i = 0; i < d; i++) dg[i, i] = i < n.Count ? -1 : 1;
        return QM.Mul(QM.Mul(bm, dg), inv);
    }
}

/// <summary>Dense integer matrix.</summary>
public sealed class IM
{
    public readonly int N;
    public readonly long[,] A;
    public IM(int n) { N = n; A = new long[n, n]; }
    public static IM Scalar(int n, long c) { var m = new IM(n); for (int i = 0; i < n; i++) m.A[i, i] = c; return m; }
    /// <summary>Add w * P into block (bi, bj) of block size bs; map sends a Fock state to its index inside the block or -1.</summary>
    public IM AddSP(SP p, long w, int[]? map = null, int bi = 0, int bj = 0, int bs = SP.N)
    {
        for (int j = 0; j < SP.N; j++)
        {
            int c = map == null ? j : map[j];
            int r = map == null ? p.T[j] : map[p.T[j]];
            if (c < 0 || r < 0) continue;
            A[bi * bs + r, bj * bs + c] += w * p.S[j];
        }
        return this;
    }
    public IM Mul(IM b)
    {
        var c = new IM(N);
        for (int i = 0; i < N; i++)
            for (int k = 0; k < N; k++)
            {
                long x = A[i, k];
                if (x == 0) continue;
                for (int j = 0; j < N; j++) c.A[i, j] = checked(c.A[i, j] + x * b.A[k, j]);
            }
        return c;
    }
    public IM Lin(long a, IM b, long sb)
    {
        var c = new IM(N);
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) c.A[i, j] = a * A[i, j] + sb * b.A[i, j];
        return c;
    }
    public bool IsZero() { foreach (long x in A) if (x != 0) return false; return true; }
    public bool IsScalar(long c)
    {
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) if (A[i, j] != (i == j ? c : 0)) return false;
        return true;
    }
    public bool IsSymmetric(int sign = 1)
    {
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) if (A[i, j] != sign * A[j, i]) return false;
        return true;
    }
    public long Trace() { long t = 0; for (int i = 0; i < N; i++) t += A[i, i]; return t; }
    public Q[,] ToQ() { var q = new Q[N, N]; for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) if (A[i, j] != 0) q[i, j] = A[i, j]; return q; }

    /// <summary>Exact rank over Q by fraction-free (Bareiss) elimination with BigInteger entries.</summary>
    public int RankExact()
    {
        var a = new BigInteger[N, N];
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) a[i, j] = A[i, j];
        int rank = 0; BigInteger prev = BigInteger.One;
        for (int c = 0; c < N && rank < N; c++)
        {
            int p = -1;
            for (int i = rank; i < N; i++) if (!a[i, c].IsZero) { p = i; break; }
            if (p < 0) continue;
            if (p != rank) for (int j = 0; j < N; j++) (a[p, j], a[rank, j]) = (a[rank, j], a[p, j]);
            var piv = a[rank, c];
            for (int i = rank + 1; i < N; i++)
            {
                var f = a[i, c];
                for (int j = c + 1; j < N; j++)
                {
                    if (f.IsZero && a[i, j].IsZero) continue;
                    a[i, j] = (a[i, j] * piv - f * a[rank, j]) / prev;
                }
                a[i, c] = BigInteger.Zero;
            }
            prev = piv; rank++;
        }
        return rank;
    }
}

/// <summary>Formal characters of sl2 and sl2 x sl2 (weights stored doubled as integers).</summary>
public static class Chars
{
    /// <summary>Multiplicities by dimension (2j+1) from a multiset of doubled weights 2m.</summary>
    public static SortedDictionary<int, long> Sl2(Dictionary<int, long> w)
    {
        var m = new Dictionary<int, long>(w);
        var res = new SortedDictionary<int, long>();
        while (m.Count > 0)
        {
            int top = m.Keys.Max();
            long mult = m[top];
            if (top < 0 || mult < 0) throw new InvalidOperationException("not a character");
            res[top + 1] = mult;
            for (int k = -top; k <= top; k += 2)
            {
                long v = m.GetValueOrDefault(k) - mult;
                if (v == 0) m.Remove(k); else m[k] = v;
            }
        }
        return res;
    }
    /// <summary>Multiplicities by (dimL, dimR) from a multiset of doubled weights (2 jL3, 2 jR3).</summary>
    public static SortedDictionary<(int, int), long> Sl2Sl2(Dictionary<(int, int), long> w)
    {
        var m = new Dictionary<(int, int), long>(w);
        var res = new SortedDictionary<(int, int), long>();
        while (m.Count > 0)
        {
            var top = m.Keys.OrderByDescending(k => k.Item1 + k.Item2).ThenByDescending(k => k.Item1).First();
            long mult = m[top];
            if (top.Item1 < 0 || top.Item2 < 0 || mult < 0) throw new InvalidOperationException("not a character");
            res[(top.Item1 + 1, top.Item2 + 1)] = mult;
            for (int a = -top.Item1; a <= top.Item1; a += 2)
                for (int b = -top.Item2; b <= top.Item2; b += 2)
                {
                    long v = m.GetValueOrDefault((a, b)) - mult;
                    if (v == 0) m.Remove((a, b)); else m[(a, b)] = v;
                }
        }
        return res;
    }
}
