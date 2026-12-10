using Phase633;

namespace Phase657;

/// <summary>Exact polynomial and matrix helpers over the rationals.</summary>
public static class Px
{
    public static Fr[,] Elem(int n, int i, int j)
    {
        var m = Mx.Zero(n);
        m[i, j] = Fr.One;
        return m;
    }

    public static List<Fr[,]> GlBasis(int n)
    {
        var l = new List<Fr[,]>();
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) l.Add(Elem(n, i, j));
        return l;
    }

    public static Fr[,] DiagM(int[] d)
    {
        var m = Mx.Zero(d.Length);
        for (int i = 0; i < d.Length; i++) m[i, i] = d[i];
        return m;
    }

    /// <summary>Characteristic polynomial det(t - A), coefficients c[0..n] of t^0..t^n (Faddeev-LeVerrier).</summary>
    public static Fr[] CharPoly(Fr[,] a)
    {
        int n = a.GetLength(0);
        var c = new Fr[n + 1];
        for (int i = 0; i <= n; i++) c[i] = Fr.Zero;
        c[n] = Fr.One;
        var m = Mx.Zero(n);
        for (int k = 1; k <= n; k++)
        {
            m = Mx.Add(Mx.Mul(a, m), Mx.Scale(c[n - k + 1], Mx.Id(n)));
            c[n - k] = -Mx.Tr(Mx.Mul(a, m)) / (Fr)k;
        }
        return c;
    }

    public static Fr[] Trim(Fr[] p)
    {
        int d = p.Length - 1;
        while (d > 0 && p[d].IsZero) d--;
        return p.Take(d + 1).ToArray();
    }

    public static Fr[] Deriv(Fr[] p)
    {
        if (p.Length <= 1) return new[] { Fr.Zero };
        var r = new Fr[p.Length - 1];
        for (int i = 1; i < p.Length; i++) r[i - 1] = p[i] * (Fr)i;
        return Trim(r);
    }

    public static (Fr[] q, Fr[] r) DivRem(Fr[] a, Fr[] b)
    {
        a = Trim(a); b = Trim(b);
        var r = (Fr[])a.Clone();
        int db = b.Length - 1;
        if (a.Length < b.Length) return (new[] { Fr.Zero }, r);
        var q = new Fr[a.Length - b.Length + 1];
        for (int i = 0; i < q.Length; i++) q[i] = Fr.Zero;
        for (int i = a.Length - 1; i >= db; i--)
        {
            var f = r[i] / b[db];
            q[i - db] = f;
            if (f.IsZero) continue;
            for (int j = 0; j <= db; j++) r[i - db + j] -= f * b[j];
        }
        return (Trim(q), Trim(r));
    }

    public static bool IsZeroPoly(Fr[] p) => p.All(v => v.IsZero);

    public static Fr[] Gcd(Fr[] a, Fr[] b)
    {
        a = Trim(a); b = Trim(b);
        while (!IsZeroPoly(b))
        {
            var (_, r) = DivRem(a, b);
            a = b; b = r;
        }
        return a;
    }

    public static Fr[,] Eval(Fr[] p, Fr[,] a)
    {
        int n = a.GetLength(0);
        var r = Mx.Zero(n);
        for (int i = p.Length - 1; i >= 0; i--)
            r = Mx.Add(Mx.Mul(r, a), Mx.Scale(p[i], Mx.Id(n)));
        return r;
    }

    /// <summary>Semisimple over C iff the square-free part of the characteristic polynomial annihilates the matrix.</summary>
    public static bool IsSemisimple(Fr[,] a)
    {
        var p = CharPoly(a);
        var g = Gcd(p, Deriv(p));
        var (s, rem) = DivRem(p, g);
        if (!IsZeroPoly(rem)) throw new InvalidOperationException("square-free division failed");
        return Mx.IsZero(Eval(s, a));
    }

    public static Fr Det(Fr[,] a)
    {
        int n = a.GetLength(0);
        var m = (Fr[,])a.Clone();
        Fr det = Fr.One;
        for (int c = 0; c < n; c++)
        {
            int p = -1;
            for (int r = c; r < n; r++) if (!m[r, c].IsZero) { p = r; break; }
            if (p < 0) return Fr.Zero;
            if (p != c)
            {
                for (int k = 0; k < n; k++) (m[c, k], m[p, k]) = (m[p, k], m[c, k]);
                det = -det;
            }
            det *= m[c, c];
            for (int r = c + 1; r < n; r++)
            {
                var f = m[r, c] / m[c, c];
                if (f.IsZero) continue;
                for (int k = c; k < n; k++) m[r, k] -= f * m[c, k];
            }
        }
        return det;
    }

    /// <summary>Coordinates of x in the given basis (throws if x is outside the span).</summary>
    public static Fr[] Coordinates(IReadOnlyList<Fr[,]> basis, Fr[,] x)
    {
        int n2 = x.Length;
        var flatB = basis.Select(Mx.Flat).ToArray();
        var fx = Mx.Flat(x);
        // Solve sum_b coeff_b basis_b = x: null vector of [basis | x] with last entry -1.
        var rows = new List<Fr[]>();
        for (int e = 0; e < n2; e++)
        {
            var row = new Fr[basis.Count + 1];
            for (int b = 0; b < basis.Count; b++) row[b] = flatB[b][e];
            row[basis.Count] = fx[e];
            rows.Add(row);
        }
        var ns = Mx.NullSpace(rows, basis.Count + 1);
        var v = ns.FirstOrDefault(w => !w[basis.Count].IsZero) ?? throw new InvalidOperationException("not in span");
        var scale = -Fr.One / v[basis.Count];
        return v.Take(basis.Count).Select(z => z * scale).ToArray();
    }

    /// <summary>Matrix of a linear map restricted to span(basis) (must preserve it).</summary>
    public static Fr[,] Restrict(IReadOnlyList<Fr[,]> basis, Func<Fr[,], Fr[,]> map)
    {
        int d = basis.Count;
        var m = Mx.Zero(d);
        for (int b = 0; b < d; b++)
        {
            var co = Coordinates(basis, map(basis[b]));
            for (int r = 0; r < d; r++) m[r, b] = co[r];
        }
        return m;
    }
}

public sealed class Lcg657
{
    private ulong _s;
    public Lcg657(ulong seed) { _s = seed * 6364136223846793005UL + 1442695040888963407UL; Next(); Next(); }
    public ulong Next() { _s = _s * 6364136223846793005UL + 1442695040888963407UL; return _s >> 33; }
    public int NonZero(int bound) { int v = (int)(Next() % (ulong)(2 * bound)) - bound; return v >= 0 ? v + 1 : v; }
}

/// <summary>A symmetric pair (g, sigma) with a commuting Cartan involution theta, by explicit matrices.</summary>
public sealed class SymmetricPair
{
    public string Name { get; }
    public IReadOnlyList<Fr[,]> G { get; }
    public Func<Fr[,], Fr[,]> Sigma { get; }
    public Func<Fr[,], Fr[,]> Theta { get; }
    public List<Fr[,]> KH { get; }
    public List<Fr[,]> KQ { get; }
    public List<Fr[,]> PH { get; }
    public List<Fr[,]> PQ { get; }
    public List<Fr[,]> Q { get; }
    public bool InvolutionsConsistent { get; }

    public SymmetricPair(string name, IReadOnlyList<Fr[,]> g, Func<Fr[,], Fr[,]> sigma, Func<Fr[,], Fr[,]> theta)
    {
        Name = name; G = g; Sigma = sigma; Theta = theta;
        List<Fr[,]> Eig(IReadOnlyList<Fr[,]> v, Func<Fr[,], Fr[,]> inv, int sign) =>
            Mx.Where(v, x => Mx.Flat(sign > 0 ? Mx.Sub(inv(x), x) : Mx.Add(inv(x), x)));
        var k = Eig(g, theta, +1);
        var p = Eig(g, theta, -1);
        KH = Eig(k, sigma, +1); KQ = Eig(k, sigma, -1);
        PH = Eig(p, sigma, +1); PQ = Eig(p, sigma, -1);
        Q = KQ.Concat(PQ).ToList();
        bool ok = KH.Count + KQ.Count + PH.Count + PQ.Count == g.Count;
        foreach (var x in g)
        {
            ok &= Mx.Contains(g, sigma(x)) && Mx.Contains(g, theta(x));
            ok &= Mx.Eq(sigma(theta(x)), theta(sigma(x)));
            ok &= Mx.Eq(sigma(sigma(x)), x) && Mx.Eq(theta(theta(x)), x);
        }
        // Automorphism property on a sample of brackets.
        for (int a = 0; a < g.Count; a += System.Math.Max(1, g.Count / 5))
            for (int b = 0; b < g.Count; b += System.Math.Max(1, g.Count / 4))
            {
                ok &= Mx.Eq(sigma(Mx.Comm(g[a], g[b])), Mx.Comm(sigma(g[a]), sigma(g[b])));
                ok &= Mx.Eq(theta(Mx.Comm(g[a], g[b])), Mx.Comm(theta(g[a]), theta(g[b])));
            }
        InvolutionsConsistent = ok;
    }

    /// <summary>
    /// Dimension of a maximal abelian subspace of semisimple elements of V, found as the centraliser in V of a
    /// generic rational element. Returned only when, for every seed, the centraliser is abelian, contains the
    /// element, and has a basis of semisimple matrices (commuting semisimple matrices span semisimple elements).
    /// An abelian centraliser of one of its own elements is automatically maximal abelian.
    /// </summary>
    public static (int dim, bool certified, string detail) AbelianRank(IReadOnlyList<Fr[,]> v, ulong seedBase)
    {
        if (v.Count == 0) return (0, true, "empty space");
        var dims = new List<int>();
        bool cert = true;
        int skipped = 0;
        // Non-semisimple elements (e.g. null vectors of a hyperbolic plane) form a proper algebraic subset; the
        // definition of the rank uses semisimple elements only, so such draws are skipped and counted.
        for (ulong seed = 1; seed <= 40 && dims.Count < 3; seed++)
        {
            var rng = new Lcg657(seedBase * 100 + seed);
            var x = Mx.Combo(v, v.Select(_ => (Fr)rng.NonZero(9)).ToArray());
            if (!Px.IsSemisimple(x)) { skipped++; continue; }
            var z = Mx.Centralizer(v, new[] { x });
            bool abelian = true;
            for (int a = 0; a < z.Count && abelian; a++)
                for (int b = a + 1; b < z.Count; b++)
                    if (!Mx.IsZero(Mx.Comm(z[a], z[b]))) { abelian = false; break; }
            bool semis = z.All(Px.IsSemisimple);
            bool contains = z.Count > 0 && Mx.Contains(z, x);
            cert &= abelian && semis && contains;
            dims.Add(z.Count);
        }
        cert &= dims.Count == 3;
        if (dims.Count == 0) return (-1, false, "no semisimple generic element found");
        cert &= dims.Distinct().Count() == 1;
        return (dims.Min(), cert, $"centraliser dimensions over 3 generic semisimple elements: {string.Join(",", dims)}; non-semisimple draws skipped: {skipped}");
    }

    public static SymmetricPair SlOverSo(int p, int q, bool withCentre = false)
    {
        int n = p + q;
        var eta = Px.DiagM(Enumerable.Range(0, n).Select(i => i < p ? 1 : -1).ToArray());
        var gl = Px.GlBasis(n);
        IReadOnlyList<Fr[,]> g = withCentre ? gl : Mx.Where(gl, x => new[] { Mx.Tr(x) });
        string name = withCentre ? $"GL({n},R)/O({p},{q})" : (q == 0 ? $"SL({n},R)/SO({n})" : $"SL({n},R)/SO({p},{q})");
        return new SymmetricPair(name, g,
            x => Mx.Scale(-Fr.One, Mx.Mul(Mx.Mul(eta, Mx.T(x)), eta)),
            x => Mx.Scale(-Fr.One, Mx.T(x)));
    }

    /// <summary>Hyperboloid SO(p,q)/SO(p-1,q): sigma is conjugation by the reflection of the first coordinate.</summary>
    public static SymmetricPair Hyperboloid(int p, int q)
    {
        int n = p + q;
        var eta = Px.DiagM(Enumerable.Range(0, n).Select(i => i < p ? 1 : -1).ToArray());
        var refl = Px.DiagM(Enumerable.Range(0, n).Select(i => i == 0 ? -1 : 1).ToArray());
        var g = Mx.Where(Px.GlBasis(n), x => Mx.Flat(Mx.Add(Mx.Mul(Mx.T(x), eta), Mx.Mul(eta, x))));
        string h = p - 1 == 0 ? $"SO({q})" : $"SO({p - 1},{q})";
        return new SymmetricPair($"SO({p},{q})/{h}", g,
            x => Mx.Mul(Mx.Mul(refl, x), refl),
            x => Mx.Scale(-Fr.One, Mx.T(x)));
    }
}
