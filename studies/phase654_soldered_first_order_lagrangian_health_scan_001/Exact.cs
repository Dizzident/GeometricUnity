using System.Numerics;
using Phase633;

namespace Phase654;

/// <summary>Exact rational linear algebra (fraction-free where it matters) and univariate polynomials over Q.</summary>
public static class Ex
{
    public static Fr F(long n, long d = 1) => Fr.Of(n, d);

    public static (BigInteger[,] M, BigInteger Scale) ToInt(Fr[,] m)
    {
        int r = m.GetLength(0), c = m.GetLength(1);
        BigInteger l = 1;
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) { var d = m[i, j].D; if (!d.IsOne) l = l / BigInteger.GreatestCommonDivisor(l, d) * d; }
        var a = new BigInteger[r, c];
        for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) a[i, j] = m[i, j].N * (l / m[i, j].D);
        return (a, l);
    }

    /// <summary>Determinant by Bareiss elimination on an integer copy.</summary>
    public static Fr Det(Fr[,] m)
    {
        int n = m.GetLength(0);
        if (n == 0) return Fr.One;
        var (a, scale) = ToInt(m);
        BigInteger prev = 1; int sign = 1;
        for (int k = 0; k < n - 1; k++)
        {
            if (a[k, k].IsZero)
            {
                int p = -1;
                for (int i = k + 1; i < n; i++) if (!a[i, k].IsZero) { p = i; break; }
                if (p < 0) return Fr.Zero;
                for (int j = 0; j < n; j++) (a[k, j], a[p, j]) = (a[p, j], a[k, j]);
                sign = -sign;
            }
            for (int i = k + 1; i < n; i++)
                for (int j = k + 1; j < n; j++)
                    a[i, j] = (a[i, j] * a[k, k] - a[i, k] * a[k, j]) / prev;
            prev = a[k, k];
        }
        return Fr.Of(sign * a[n - 1, n - 1], BigInteger.Pow(scale, n));
    }

    public static Fr[][] Rows(Fr[,] m)
    {
        int r = m.GetLength(0), c = m.GetLength(1);
        var rows = new Fr[r][];
        for (int i = 0; i < r; i++) { rows[i] = new Fr[c]; for (int j = 0; j < c; j++) rows[i][j] = m[i, j]; }
        return rows;
    }

    public static List<Fr[]> Kernel(Fr[,] m) => Mx.NullSpace(Rows(m), m.GetLength(1));

    public static int Rank(Fr[,] m) => Mx.Rref(Rows(m), m.GetLength(1)).rows.Count;

    /// <summary>Inertia through the phase636 integer engine (exact congruence diagonalisation).</summary>
    public static (int Pos, int Neg, int Zero) Inertia(Fr[,] sym)
    {
        int n = sym.GetLength(0);
        if (n == 0) return (0, 0, 0);
        var (a, _) = ToInt(sym);
        var (p, q) = Phase636.Sym.InertiaBig(a);
        return (p, q, n - p - q);
    }

    /// <summary>Indices of a maximal set of linearly independent rows, scanning in the given order.</summary>
    public static List<int> IndependentRows(Fr[,] m, IEnumerable<int> order)
    {
        int c = m.GetLength(1);
        var kept = new List<int>();
        var red = new List<(Fr[] Row, int Piv)>();
        foreach (int i in order)
        {
            var row = new Fr[c];
            for (int j = 0; j < c; j++) row[j] = m[i, j];
            foreach (var (pr, piv) in red)
            {
                var f = row[piv];
                if (f.IsZero) continue;
                for (int j = 0; j < c; j++) if (!pr[j].IsZero) row[j] -= f * pr[j];
            }
            int p = -1;
            for (int j = 0; j < c; j++) if (!row[j].IsZero) { p = j; break; }
            if (p < 0) continue;
            var inv = Fr.One / row[p];
            for (int j = 0; j < c; j++) row[j] *= inv;
            red.Add((row, p));
            kept.Add(i);
        }
        return kept;
    }

    public static Fr[,] Sub(Fr[,] m, IReadOnlyList<int> idx)
    {
        int n = idx.Count;
        var s = new Fr[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) s[i, j] = m[idx[i], idx[j]];
        return s;
    }

    public static Fr[,] Lin3(Fr[,] a0, Fr[,] a1, Fr[,] a2, Fr u)
    {
        int n = a0.GetLength(0);
        var m = new Fr[n, n];
        var u2 = u * u;
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var v = a0[i, j];
                if (!a1[i, j].IsZero) v += u * a1[i, j];
                if (!a2[i, j].IsZero) v += u2 * a2[i, j];
                m[i, j] = v;
            }
        return m;
    }

    /// <summary>Quadratic form v^T R w restricted to span of the given vectors.</summary>
    public static Fr[,] Restrict(Fr[,] r, List<Fr[]> vecs)
    {
        int k = vecs.Count, n = r.GetLength(0);
        var rv = new Fr[k][];
        for (int a = 0; a < k; a++)
        {
            rv[a] = new Fr[n];
            for (int i = 0; i < n; i++)
            {
                Fr s = Fr.Zero;
                for (int j = 0; j < n; j++) if (!r[i, j].IsZero && !vecs[a][j].IsZero) s += r[i, j] * vecs[a][j];
                rv[a][i] = s;
            }
        }
        var m = new Fr[k, k];
        for (int a = 0; a < k; a++)
            for (int b = 0; b < k; b++)
            {
                Fr s = Fr.Zero;
                for (int i = 0; i < n; i++) if (!vecs[a][i].IsZero && !rv[b][i].IsZero) s += vecs[a][i] * rv[b][i];
                m[a, b] = s;
            }
        return m;
    }

    public static int Cmp(Fr a, Fr b) => (a - b).Sign;
}

/// <summary>Univariate polynomial over Q, coefficients in increasing degree, no trailing zeros.</summary>
public sealed class Pol
{
    public readonly Fr[] C;
    public Pol(IEnumerable<Fr> c)
    {
        var l = c.ToList();
        while (l.Count > 0 && l[^1].IsZero) l.RemoveAt(l.Count - 1);
        C = l.ToArray();
    }
    public static Pol Const(Fr v) => new([v]);
    public static readonly Pol X = new([Fr.Zero, Fr.One]);
    public int Deg => C.Length - 1;
    public bool IsZero => C.Length == 0;
    public Fr Lead => C[^1];
    public Fr Eval(Fr x) { Fr s = Fr.Zero; for (int i = C.Length - 1; i >= 0; i--) s = s * x + C[i]; return s; }
    public static Pol operator +(Pol a, Pol b)
    {
        int n = Math.Max(a.C.Length, b.C.Length);
        var c = new Fr[n];
        for (int i = 0; i < n; i++) c[i] = (i < a.C.Length ? a.C[i] : Fr.Zero) + (i < b.C.Length ? b.C[i] : Fr.Zero);
        return new Pol(c);
    }
    public static Pol operator *(Fr s, Pol a) => new(a.C.Select(v => s * v));
    public static Pol operator -(Pol a, Pol b) => a + (-Fr.One) * b;
    public static Pol operator *(Pol a, Pol b)
    {
        if (a.IsZero || b.IsZero) return new Pol([]);
        var c = new Fr[a.C.Length + b.C.Length - 1];
        for (int i = 0; i < c.Length; i++) c[i] = Fr.Zero;
        for (int i = 0; i < a.C.Length; i++) if (!a.C[i].IsZero) for (int j = 0; j < b.C.Length; j++) c[i + j] += a.C[i] * b.C[j];
        return new Pol(c);
    }
    public Pol Monic() => IsZero ? this : (Fr.One / Lead) * this;
    public Pol Deriv() => new(C.Skip(1).Select((v, i) => (Fr)(i + 1) * v));
    public static (Pol Q, Pol R) DivRem(Pol a, Pol b)
    {
        if (b.IsZero) throw new DivideByZeroException();
        var r = a.C.ToArray();
        int db = b.Deg;
        if (a.Deg < db) return (new Pol([]), a);
        var q = new Fr[a.Deg - db + 1];
        for (int i = 0; i < q.Length; i++) q[i] = Fr.Zero;
        for (int d = a.Deg; d >= db; d--)
        {
            var f = r[d] / b.Lead;
            if (f.IsZero) continue;
            q[d - db] = f;
            for (int j = 0; j <= db; j++) r[d - db + j] -= f * b.C[j];
        }
        return (new Pol(q), new Pol(r));
    }
    public static Pol Gcd(Pol a, Pol b)
    {
        while (!b.IsZero) { var r = DivRem(a, b).R; a = b; b = r; }
        return a.Monic();
    }
    public static Pol Interpolate(Fr[] xs, Fr[] ys)
    {
        int n = xs.Length;
        var dd = ys.ToArray();
        for (int k = 1; k < n; k++) for (int i = n - 1; i >= k; i--) dd[i] = (dd[i] - dd[i - 1]) / (xs[i] - xs[i - k]);
        var p = new Pol([]);
        for (int i = n - 1; i >= 0; i--) p = p * new Pol([-xs[i], Fr.One]) + Const(dd[i]);
        return p;
    }
    /// <summary>Square-free decomposition (Yun): returns (factor, multiplicity) with monic square-free coprime factors.</summary>
    public List<(Pol F, int M)> SquareFree()
    {
        var res = new List<(Pol, int)>();
        if (Deg <= 0) return res;
        var f = Monic();
        var g = Gcd(f, f.Deriv());
        var w = DivRem(f, g).Q;
        int i = 1;
        while (w.Deg > 0)
        {
            var y = Gcd(w, g);
            var fi = DivRem(w, y).Q;
            if (fi.Deg > 0) res.Add((fi.Monic(), i));
            w = y; g = DivRem(g, y).Q; i++;
        }
        return res;
    }
    public List<Pol> Sturm()
    {
        var s = new List<Pol> { this, Deriv() };
        while (!s[^1].IsZero && s[^1].Deg > 0) { var r = DivRem(s[^2], s[^1]).R; if (r.IsZero) break; s.Add((-Fr.One) * r); }
        return s;
    }
    private static int Variations(List<Pol> st, Fr x)
    {
        int v = 0, last = 0;
        foreach (var p in st) { int sg = p.Eval(x).Sign; if (sg == 0) continue; if (last != 0 && sg != last) v++; last = sg; }
        return v;
    }
    /// <summary>Number of distinct real roots in (a,b] of a square-free polynomial with given Sturm chain; a, b must not be roots.</summary>
    public static int CountRoots(List<Pol> st, Fr a, Fr b) => Variations(st, a) - Variations(st, b);
    public Fr CauchyBound()
    {
        Fr m = Fr.Zero;
        for (int i = 0; i < Deg; i++) { var v = C[i] / Lead; if (v.Sign < 0) v = -v; if (Ex.Cmp(v, m) > 0) m = v; }
        return m + Fr.One;
    }
    /// <summary>Rational roots of a polynomial (found by the rational-root theorem with bounded trial factoring).</summary>
    public List<Fr> RationalRoots(out bool complete)
    {
        complete = true;
        var roots = new List<Fr>();
        if (Deg <= 0) return roots;
        // integer primitive coefficients
        BigInteger l = 1;
        foreach (var c in C) l = l / BigInteger.GreatestCommonDivisor(l, c.D) * c.D;
        var ic = C.Select(c => c.N * (l / c.D)).ToArray();
        int low = 0;
        while (ic[low].IsZero) low++;
        if (low > 0) roots.Add(Fr.Zero);
        var a0 = BigInteger.Abs(ic[low]); var an = BigInteger.Abs(ic[^1]);
        var d0 = Divisors(a0, ref complete); var dn = Divisors(an, ref complete);
        if ((long)d0.Count * dn.Count > 400000) { complete = false; return roots; }
        var seen = new HashSet<Fr>();
        foreach (var p in d0)
            foreach (var q in dn)
            {
                if (!BigInteger.GreatestCommonDivisor(p, q).IsOne) continue;
                foreach (int s in new[] { 1, -1 })
                {
                    var x = Fr.Of(s * p, q);
                    if (seen.Add(x) && Eval(x).IsZero) roots.Add(x);
                }
            }
        return roots;
    }
    private static List<BigInteger> Divisors(BigInteger n, ref bool complete)
    {
        var divs = new List<BigInteger> { 1 };
        if (n.IsZero || n.IsOne) return divs;
        for (long p = 2; p <= 200000 && !n.IsOne; p++)
        {
            if (!(n % p).IsZero) continue;
            int cnt = divs.Count; BigInteger pk = 1;
            while ((n % p).IsZero)
            {
                n /= p; pk *= p;
                for (int i = 0; i < cnt; i++) divs.Add(divs[i] * pk);
                if (divs.Count > 200000) { complete = false; return divs; }
            }
        }
        if (!n.IsOne)
        {
            // remaining cofactor: prime if below the square of the trial bound, otherwise treated as one unit
            if (n > 40000000000) complete = false;
            int cnt = divs.Count;
            for (int i = 0; i < cnt; i++) divs.Add(divs[i] * n);
        }
        return divs;
    }
    public override string ToString()
    {
        if (IsZero) return "0";
        var parts = new List<string>();
        for (int i = Deg; i >= 0; i--)
        {
            if (C[i].IsZero) continue;
            string c = C[i].ToString();
            parts.Add(i == 0 ? c : (c == "1" ? "" : c == "-1" ? "-" : c.Contains('/') ? $"({c})" : c) + (i == 1 ? "u" : $"u^{i}"));
        }
        return string.Join(" + ", parts).Replace("+ -", "- ");
    }
}
