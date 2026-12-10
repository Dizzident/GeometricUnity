using System.Numerics;
using System.Text;
using Phase633;

namespace Phase658;

/// <summary>Multivariate polynomial over Q in at most 6 variables (exponents below 32).</summary>
public sealed class MP
{
    public readonly Dictionary<int, Fr> T = new();
    public static readonly string[] Names = ["c1", "c2", "c3", "c4", "w"];

    public static MP Const(Fr c)
    {
        var p = new MP();
        if (!c.IsZero) p.T[0] = c;
        return p;
    }

    public static MP Var(int v)
    {
        var p = new MP();
        p.T[1 << (5 * v)] = Fr.One;
        return p;
    }

    public bool IsZero => T.Count == 0;

    private void Add(int k, Fr c)
    {
        if (c.IsZero) return;
        if (T.TryGetValue(k, out var old))
        {
            var s = old + c;
            if (s.IsZero) T.Remove(k); else T[k] = s;
        }
        else T[k] = c;
    }

    public static MP operator +(MP a, MP b)
    {
        var r = new MP();
        foreach (var (k, c) in a.T) r.Add(k, c);
        foreach (var (k, c) in b.T) r.Add(k, c);
        return r;
    }

    public static MP operator *(Fr s, MP a)
    {
        var r = new MP();
        foreach (var (k, c) in a.T) r.Add(k, s * c);
        return r;
    }

    public static MP operator -(MP a, MP b) => a + (-Fr.One) * b;

    public static MP operator *(MP a, MP b)
    {
        var r = new MP();
        foreach (var (k, c) in a.T)
            foreach (var (l, d) in b.T) r.Add(k + l, c * d);
        return r;
    }

    public static int Exp(int key, int v) => (key >> (5 * v)) & 31;

    public Fr Eval(Fr[] x)
    {
        Fr s = Fr.Zero;
        foreach (var (k, c) in T)
        {
            Fr t = c;
            for (int v = 0; v < x.Length; v++)
                for (int e = Exp(k, v); e > 0; e--) t *= x[v];
            s += t;
        }
        return s;
    }

    public MP Deriv(int v)
    {
        var r = new MP();
        foreach (var (k, c) in T)
        {
            int e = Exp(k, v);
            if (e > 0) r.Add(k - (1 << (5 * v)), (Fr)e * c);
        }
        return r;
    }

    /// <summary>Coefficients (polynomials in the other variables) by power of variable v.</summary>
    public SortedDictionary<int, MP> ByPower(int v)
    {
        var r = new SortedDictionary<int, MP>();
        foreach (var (k, c) in T)
        {
            int e = Exp(k, v);
            if (!r.TryGetValue(e, out var p)) r[e] = p = new MP();
            p.Add(k - (e << (5 * v)), c);
        }
        return r;
    }

    public override string ToString()
    {
        if (IsZero) return "0";
        var sb = new StringBuilder();
        foreach (var (k, c) in T.OrderBy(t => t.Key))
        {
            sb.Append(c.Sign > 0 ? (sb.Length == 0 ? "" : " + ") : (sb.Length == 0 ? "-" : " - "));
            Fr a = c.Sign > 0 ? c : -c;
            var mono = new List<string>();
            for (int v = 0; v < Names.Length; v++)
            {
                int e = Exp(k, v);
                if (e == 1) mono.Add(Names[v]); else if (e > 1) mono.Add($"{Names[v]}^{e}");
            }
            bool one = a.N.IsOne && a.D.IsOne;
            if (!one || mono.Count == 0) sb.Append(a);
            if (!one && mono.Count > 0) sb.Append('*');
            sb.Append(string.Join("*", mono));
        }
        return sb.ToString();
    }

    public static MP Det(MP[,] m)
    {
        int n = m.GetLength(0);
        if (n == 1) return m[0, 0];
        if (n == 2) return m[0, 0] * m[1, 1] - m[0, 1] * m[1, 0];
        var r = new MP();
        for (int j = 0; j < n; j++)
        {
            var minor = new MP[n - 1, n - 1];
            for (int a = 1; a < n; a++)
                for (int b = 0, bb = 0; b < n; b++)
                {
                    if (b == j) continue;
                    minor[a - 1, bb++] = m[a, b];
                }
            var term = m[0, j] * Det(minor);
            r = j % 2 == 0 ? r + term : r - term;
        }
        return r;
    }
}

/// <summary>A first-order field expression in momentum space: coefficients on (h_ab [10], v^a [4]) and derivative degree.</summary>
public sealed class Lin
{
    public const int NV = 14;
    public readonly Fr[] C = new Fr[NV];
    public int Deg;

    public Lin(int deg)
    {
        Deg = deg;
        for (int i = 0; i < NV; i++) C[i] = Fr.Zero;
    }

    public static readonly int[,] Pair =
    {
        { 0, 1, 2, 3 }, { 1, 4, 5, 6 }, { 2, 5, 7, 8 }, { 3, 6, 8, 9 },
    };

    public static Lin H(int a, int b)
    {
        var l = new Lin(0);
        l.C[Pair[a, b]] = Fr.One;
        return l;
    }

    public static Lin V(int a)
    {
        var l = new Lin(0);
        l.C[10 + a] = Fr.One;
        return l;
    }

    public static Lin operator +(Lin a, Lin b)
    {
        bool az = a.C.All(c => c.IsZero), bz = b.C.All(c => c.IsZero);
        if (!az && !bz && a.Deg != b.Deg) throw new InvalidOperationException("degree mismatch");
        var r = new Lin(az ? b.Deg : a.Deg);
        for (int i = 0; i < NV; i++) r.C[i] = a.C[i] + b.C[i];
        return r;
    }

    public static Lin operator *(Fr s, Lin a)
    {
        var r = new Lin(a.Deg);
        for (int i = 0; i < NV; i++) r.C[i] = s * a.C[i];
        return r;
    }

    public static Lin operator -(Lin a, Lin b) => a + (-Fr.One) * b;

    /// <summary>Apply one derivative: multiply by the momentum component and raise the degree.</summary>
    public Lin D(Fr p)
    {
        var r = p * this;
        r.Deg = Deg + 1;
        return r;
    }

    /// <summary>Add coef * (integral of X*Y) to the quadratic form q (phi^T q phi), total derivative degree 2.</summary>
    public static void AddProd(Fr[,] q, Fr coef, Lin x, Lin y)
    {
        if (x.C.All(c => c.IsZero) || y.C.All(c => c.IsZero)) return;
        if (x.Deg + y.Deg != 2) throw new InvalidOperationException("not a two-derivative term");
        Fr sign = x.Deg == 1 ? Fr.One : -Fr.One;
        Fr half = Fr.Of(1, 2);
        for (int i = 0; i < NV; i++)
        {
            if (x.C[i].IsZero) continue;
            for (int j = 0; j < NV; j++)
            {
                if (y.C[j].IsZero) continue;
                Fr t = coef * sign * half * x.C[i] * y.C[j];
                q[i, j] += t;
                q[j, i] += t;
            }
        }
    }
}

/// <summary>Quadratic forms of the linearised vector-tensor theory about flat space with u = (1,0,0,0).</summary>
public static class Quad
{
    public static readonly int[] Eta = [1, -1, -1, -1];

    /// <summary>First-order Christoffel symbol Gamma^a_{bc}.</summary>
    public static Lin[,,] Gamma(Fr[] p)
    {
        var g = new Lin[4, 4, 4];
        Fr half = Fr.Of(1, 2);
        for (int a = 0; a < 4; a++)
            for (int b = 0; b < 4; b++)
                for (int c = 0; c < 4; c++)
                    g[a, b, c] = ((Fr)Eta[a] * half) * (Lin.H(a, c).D(p[b]) + Lin.H(a, b).D(p[c]) - Lin.H(b, c).D(p[a]));
        return g;
    }

    /// <summary>W[a,b] = first-order covariant derivative nabla_a u^b about u = (1,0,0,0).</summary>
    public static Lin[,] CovD(Fr[] p)
    {
        var g = Gamma(p);
        var w = new Lin[4, 4];
        for (int a = 0; a < 4; a++)
            for (int b = 0; b < 4; b++) w[a, b] = Lin.V(b).D(p[a]) + g[b, a, 0];
        return w;
    }

    public static Fr[,] K(int which, Fr[] p)
    {
        var w = CovD(p);
        var q = Mx.Zero(Lin.NV);
        switch (which)
        {
            case 1:
                for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) Lin.AddProd(q, (Fr)(Eta[a] * Eta[b]), w[a, b], w[a, b]);
                break;
            case 2:
                var t = w[0, 0] + w[1, 1] + w[2, 2] + w[3, 3];
                Lin.AddProd(q, Fr.One, t, t);
                break;
            case 3:
                for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) Lin.AddProd(q, Fr.One, w[a, b], w[b, a]);
                break;
            case 4:
                for (int b = 0; b < 4; b++) Lin.AddProd(q, (Fr)Eta[b], w[0, b], w[0, b]);
                break;
            default: throw new ArgumentException("which");
        }
        return q;
    }

    public static Lin[,] Ricci1(Fr[] p, Lin[,,] g)
    {
        var r = new Lin[4, 4];
        for (int b = 0; b < 4; b++)
            for (int d = 0; d < 4; d++)
            {
                var s = new Lin(2);
                for (int a = 0; a < 4; a++) s = s + g[a, b, d].D(p[a]) - g[a, b, a].D(p[d]);
                r[b, d] = s;
            }
        return r;
    }

    private static void AddGammaGamma(Fr[,] q, Fr coef, Lin[,,] g, int b, int d)
    {
        for (int a = 0; a < 4; a++)
            for (int e = 0; e < 4; e++)
            {
                Lin.AddProd(q, coef, g[a, a, e], g[e, b, d]);
                Lin.AddProd(q, -coef, g[a, d, e], g[e, b, a]);
            }
    }

    /// <summary>Second-order part of sqrt(-g) R (total derivatives dropped).</summary>
    public static Fr[,] ScalarCurvature(Fr[] p)
    {
        var g = Gamma(p);
        var ric = Ricci1(p, g);
        var q = Mx.Zero(Lin.NV);
        var tr = new Lin(0);
        for (int a = 0; a < 4; a++) tr = tr + (Fr)Eta[a] * Lin.H(a, a);
        for (int b = 0; b < 4; b++)
        {
            Lin.AddProd(q, Fr.Of(Eta[b], 2), tr, ric[b, b]);
            for (int d = 0; d < 4; d++) Lin.AddProd(q, -(Fr)(Eta[b] * Eta[d]), Lin.H(b, d), ric[b, d]);
            AddGammaGamma(q, (Fr)Eta[b], g, b, b);
        }
        return q;
    }

    /// <summary>Second-order part of sqrt(-g) R_ab u^a u^b (total derivatives dropped).</summary>
    public static Fr[,] RicciUU(Fr[] p)
    {
        var g = Gamma(p);
        var ric = Ricci1(p, g);
        var q = Mx.Zero(Lin.NV);
        var tr = new Lin(0);
        for (int a = 0; a < 4; a++) tr = tr + (Fr)Eta[a] * Lin.H(a, a);
        Lin.AddProd(q, Fr.Of(1, 2), tr, ric[0, 0]);
        for (int b = 0; b < 4; b++) Lin.AddProd(q, (Fr)2, Lin.V(b), ric[b, 0]);
        AddGammaGamma(q, Fr.One, g, 0, 0);
        return q;
    }

    /// <summary>The four Lorentz-invariant two-derivative quadratic forms of h alone.</summary>
    public static Fr[,] HForm(int which, Fr[] p)
    {
        var q = Mx.Zero(Lin.NV);
        var tr = new Lin(0);
        for (int a = 0; a < 4; a++) tr = tr + (Fr)Eta[a] * Lin.H(a, a);
        var div = new Lin[4]; // d_a h^a_b
        for (int b = 0; b < 4; b++)
        {
            var s = new Lin(1);
            for (int a = 0; a < 4; a++) s = s + (Fr)Eta[a] * Lin.H(a, b).D(p[a]);
            div[b] = s;
        }
        switch (which)
        {
            case 0:
                for (int c = 0; c < 4; c++) for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++)
                    Lin.AddProd(q, (Fr)(Eta[a] * Eta[b] * Eta[c]), Lin.H(a, b).D(p[c]), Lin.H(a, b).D(p[c]));
                break;
            case 1:
                for (int b = 0; b < 4; b++) Lin.AddProd(q, (Fr)Eta[b], div[b], div[b]);
                break;
            case 2:
                for (int b = 0; b < 4; b++) Lin.AddProd(q, (Fr)Eta[b], div[b], tr.D(p[b]));
                break;
            case 3:
                for (int c = 0; c < 4; c++) Lin.AddProd(q, (Fr)Eta[c], tr.D(p[c]), tr.D(p[c]));
                break;
        }
        return q;
    }

    /// <summary>14 x 13 map imposing the linearised unit constraint v^0 = -h_00/2. Columns: h (10), v^1..v^3.</summary>
    public static Fr[,] ConstraintMap()
    {
        var b = new Fr[14, 13];
        for (int i = 0; i < 14; i++) for (int j = 0; j < 13; j++) b[i, j] = Fr.Zero;
        for (int i = 0; i < 10; i++) b[i, i] = Fr.One;
        b[10, 0] = Fr.Of(-1, 2);
        for (int i = 1; i < 4; i++) b[10 + i, 9 + i] = Fr.One;
        return b;
    }

    public static Fr[,] Restrict(Fr[,] q, Fr[,] b)
    {
        int n = b.GetLength(0), m = b.GetLength(1);
        var r = new Fr[m, m];
        for (int i = 0; i < m; i++)
            for (int j = 0; j < m; j++)
            {
                Fr s = Fr.Zero;
                for (int k = 0; k < n; k++)
                {
                    if (b[k, i].IsZero) continue;
                    for (int l = 0; l < n; l++)
                        if (!b[l, j].IsZero && !q[k, l].IsZero) s += b[k, i] * q[k, l] * b[l, j];
                }
                r[i, j] = s;
            }
        return r;
    }

    /// <summary>Gauge vector (14 components) of the diffeomorphism with lower-index parameter xi.</summary>
    public static Fr[] Gauge(Fr[] p, Fr[] xi)
    {
        var v = new Fr[14];
        for (int i = 0; i < 14; i++) v[i] = Fr.Zero;
        for (int a = 0; a < 4; a++)
            for (int b = a; b < 4; b++) v[Lin.Pair[a, b]] = p[a] * xi[b] + p[b] * xi[a];
        for (int a = 0; a < 4; a++) v[10 + a] = -p[0] * (Fr)Eta[a] * xi[a];
        return v;
    }
}

public static class Util
{
    public static Fr[] Apply(Fr[,] m, Fr[] v)
    {
        int n = m.GetLength(0), k = m.GetLength(1);
        var r = new Fr[n];
        for (int i = 0; i < n; i++)
        {
            Fr s = Fr.Zero;
            for (int j = 0; j < k; j++) if (!m[i, j].IsZero && !v[j].IsZero) s += m[i, j] * v[j];
            r[i] = s;
        }
        return r;
    }

    public static Fr[,] Columns(int n, params Fr[][] cols)
    {
        var b = new Fr[n, cols.Length];
        for (int j = 0; j < cols.Length; j++) for (int i = 0; i < n; i++) b[i, j] = cols[j][i];
        return b;
    }

    public static Fr[] Unit(int n, params (int i, int c)[] e)
    {
        var v = new Fr[n];
        for (int i = 0; i < n; i++) v[i] = Fr.Zero;
        foreach (var (i, c) in e) v[i] = c;
        return v;
    }

    public static BigInteger ISqrt(BigInteger n)
    {
        if (n.Sign <= 0) return BigInteger.Zero;
        BigInteger x = (BigInteger)System.Math.Sqrt((double)n);
        while (x * x > n) x--;
        while ((x + 1) * (x + 1) <= n) x++;
        return x;
    }

    /// <summary>Rational brackets lo &lt; sqrt(s) &lt; hi for rational s &gt; 0 (no square root is evaluated inexactly).</summary>
    public static (Fr lo, Fr hi) Bracket(Fr s)
    {
        BigInteger scale = BigInteger.Pow(10, 8);
        BigInteger n = s.N * scale * scale / s.D;
        BigInteger r = ISqrt(n);
        Fr lo = Fr.Of(r - 1, scale), hi = Fr.Of(r + 2, scale);
        if (lo.Sign <= 0) lo = Fr.Of(r, 2 * scale);
        if ((lo * lo - s).Sign >= 0 || (hi * hi - s).Sign <= 0 || lo.Sign <= 0) throw new InvalidOperationException("bracket failed");
        return (lo, hi);
    }
}
