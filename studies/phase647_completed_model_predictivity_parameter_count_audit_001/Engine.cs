using System.Numerics;
using Phase633;

namespace Phase647;

/// <summary>Exact rational forward-mode dual number: value and gradient. A null gradient is a constant.</summary>
public sealed class Du
{
    public readonly Fr V;
    public readonly Fr[]? G;

    public Du(Fr v, Fr[]? g = null) { V = v; G = g; }

    public static readonly Du Zero = new(Fr.Zero);
    public static readonly Du One = new(Fr.One);
    public static Du Const(Fr v) => new(v);
    public static Du Var(Fr v, int index, int n)
    {
        var g = new Fr[n];
        for (int i = 0; i < n; i++) g[i] = Fr.Zero;
        g[index] = Fr.One;
        return new Du(v, g);
    }

    public bool IsConstZero => G is null && V.IsZero;

    public static Du operator +(Du a, Du b)
    {
        if (a.IsConstZero) return b;
        if (b.IsConstZero) return a;
        if (a.G is null && b.G is null) return new Du(a.V + b.V);
        if (a.G is null) return new Du(a.V + b.V, b.G);
        if (b.G is null) return new Du(a.V + b.V, a.G);
        var g = new Fr[a.G.Length];
        for (int i = 0; i < g.Length; i++)
            g[i] = a.G[i].IsZero ? b.G[i] : b.G[i].IsZero ? a.G[i] : a.G[i] + b.G[i];
        return new Du(a.V + b.V, g);
    }

    public static Du operator -(Du a)
    {
        if (a.G is null) return new Du(-a.V);
        var g = new Fr[a.G.Length];
        for (int i = 0; i < g.Length; i++) g[i] = -a.G[i];
        return new Du(-a.V, g);
    }

    public static Du operator -(Du a, Du b) => a + (-b);

    public static Du operator *(Du a, Du b)
    {
        if (a.IsConstZero || b.IsConstZero) return Zero;
        if (a.G is null && b.G is null) return new Du(a.V * b.V);
        int n = (a.G ?? b.G)!.Length;
        var g = new Fr[n];
        for (int i = 0; i < n; i++)
        {
            Fr s = Fr.Zero;
            if (a.G is not null && !a.G[i].IsZero && !b.V.IsZero) s = a.G[i] * b.V;
            if (b.G is not null && !b.G[i].IsZero && !a.V.IsZero)
            {
                var t = b.G[i] * a.V;
                s = s.IsZero ? t : s + t;
            }
            g[i] = s;
        }
        return new Du(a.V * b.V, g);
    }

    public static Du operator *(Fr c, Du a) => Const(c) * a;

    public Du Inv()
    {
        var iv = Fr.One / V;
        if (G is null) return new Du(iv);
        var m = -(iv * iv);
        var g = new Fr[G.Length];
        for (int i = 0; i < g.Length; i++) g[i] = G[i].IsZero ? Fr.Zero : G[i] * m;
        return new Du(iv, g);
    }

    public static Du operator /(Du a, Du b) => a * b.Inv();
}

/// <summary>Complex number with dual-number real and imaginary parts.</summary>
public readonly struct Cx
{
    public readonly Du Re;
    public readonly Du Im;
    public Cx(Du re, Du im) { Re = re; Im = im; }
    public static readonly Cx Zero = new(Du.Zero, Du.Zero);
    public static readonly Cx One = new(Du.One, Du.Zero);
    public static readonly Cx I = new(Du.Zero, Du.One);
    public static Cx Real(Du a) => new(a, Du.Zero);
    public static Cx Real(Fr a) => new(Du.Const(a), Du.Zero);
    public static Cx operator +(Cx a, Cx b) => new(a.Re + b.Re, a.Im + b.Im);
    public static Cx operator -(Cx a, Cx b) => new(a.Re - b.Re, a.Im - b.Im);
    public static Cx operator -(Cx a) => new(-a.Re, -a.Im);
    public static Cx operator *(Cx a, Cx b) => new(a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re);
    public Cx Conj() => new(Re, -Im);
    public Cx Inv()
    {
        var d = (Re * Re + Im * Im).Inv();
        return new Cx(Re * d, -(Im * d));
    }
    public static Cx operator /(Cx a, Cx b) => a * b.Inv();
    public bool IsExactZero => Re.V.IsZero && Im.V.IsZero;
}

/// <summary>Square complex matrices of dual numbers.</summary>
public static class CM
{
    public static Cx[,] New(int n)
    {
        var m = new Cx[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = Cx.Zero;
        return m;
    }

    public static Cx[,] Id(int n)
    {
        var m = New(n);
        for (int i = 0; i < n; i++) m[i, i] = Cx.One;
        return m;
    }

    public static Cx[,] Map(Cx[,] a, Func<int, int, Cx> f)
    {
        int n = a.GetLength(0);
        var m = new Cx[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = f(i, j);
        return m;
    }

    public static Cx[,] Add(Cx[,] a, Cx[,] b) => Map(a, (i, j) => a[i, j] + b[i, j]);
    public static Cx[,] Sub(Cx[,] a, Cx[,] b) => Map(a, (i, j) => a[i, j] - b[i, j]);
    public static Cx[,] Scale(Cx c, Cx[,] a) => Map(a, (i, j) => c * a[i, j]);
    public static Cx[,] T(Cx[,] a) => Map(a, (i, j) => a[j, i]);
    public static Cx[,] Conj(Cx[,] a) => Map(a, (i, j) => a[i, j].Conj());
    public static Cx[,] Dag(Cx[,] a) => Map(a, (i, j) => a[j, i].Conj());

    public static Cx[,] Mul(Cx[,] a, Cx[,] b)
    {
        int n = a.GetLength(0);
        var m = new Cx[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                var s = Cx.Zero;
                for (int k = 0; k < n; k++) s += a[i, k] * b[k, j];
                m[i, j] = s;
            }
        return m;
    }

    public static Cx[,] Mul(params Cx[][,] ms)
    {
        var r = ms[0];
        for (int i = 1; i < ms.Length; i++) r = Mul(r, ms[i]);
        return r;
    }

    public static Cx[,] Lin(params (Cx c, Cx[,] m)[] terms)
    {
        var r = Scale(terms[0].c, terms[0].m);
        for (int i = 1; i < terms.Length; i++) r = Add(r, Scale(terms[i].c, terms[i].m));
        return r;
    }

    public static Cx Tr(Cx[,] a)
    {
        var s = Cx.Zero;
        for (int i = 0; i < a.GetLength(0); i++) s += a[i, i];
        return s;
    }

    /// <summary>tr(A B) without forming the product.</summary>
    public static Cx TrP(Cx[,] a, Cx[,] b)
    {
        int n = a.GetLength(0);
        var s = Cx.Zero;
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) s += a[i, j] * b[j, i];
        return s;
    }

    public static Cx Det3(Cx[,] a) =>
        a[0, 0] * (a[1, 1] * a[2, 2] - a[1, 2] * a[2, 1])
        - a[0, 1] * (a[1, 0] * a[2, 2] - a[1, 2] * a[2, 0])
        + a[0, 2] * (a[1, 0] * a[2, 1] - a[1, 1] * a[2, 0]);

    public static Cx[,] Inv3(Cx[,] a)
    {
        var inv = Det3(a).Inv();
        var m = new Cx[3, 3];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
            {
                int r0 = (j + 1) % 3, r1 = (j + 2) % 3, c0 = (i + 1) % 3, c1 = (i + 2) % 3;
                m[i, j] = (a[r0, c0] * a[r1, c1] - a[r0, c1] * a[r1, c0]) * inv;
            }
        return m;
    }

    public static bool IsExactZero(Cx[,] a)
    {
        foreach (var x in a) if (!x.IsExactZero) return false;
        return true;
    }
}

/// <summary>Exact rank and determinant over the rationals (fraction-free elimination on cleared rows).</summary>
public static class Lin
{
    public static BigInteger[] ClearRow(Fr[] row)
    {
        BigInteger l = BigInteger.One;
        foreach (var x in row)
            if (!x.IsZero) l = l / BigInteger.GreatestCommonDivisor(l, x.D) * x.D;
        var r = new BigInteger[row.Length];
        BigInteger g = BigInteger.Zero;
        for (int i = 0; i < row.Length; i++)
        {
            r[i] = row[i].N * (l / row[i].D);
            g = BigInteger.GreatestCommonDivisor(g, r[i]);
        }
        if (!g.IsZero && !g.IsOne) for (int i = 0; i < r.Length; i++) r[i] /= g;
        return r;
    }

    /// <summary>Exact rank over Q (Bareiss; every division is checked to be exact).</summary>
    public static int Rank(IEnumerable<Fr[]> rows)
    {
        var a = rows.Select(ClearRow).ToList();
        if (a.Count == 0) return 0;
        int ncols = a[0].Length, rank = 0;
        BigInteger prev = BigInteger.One;
        for (int col = 0; col < ncols && rank < a.Count; col++)
        {
            int p = -1;
            for (int r = rank; r < a.Count; r++) if (!a[r][col].IsZero) { p = r; break; }
            if (p < 0) continue;
            (a[rank], a[p]) = (a[p], a[rank]);
            var piv = a[rank][col];
            for (int r = rank + 1; r < a.Count; r++)
            {
                var f = a[r][col];
                for (int c = col + 1; c < ncols; c++)
                {
                    var num = piv * a[r][c] - f * a[rank][c];
                    var q = BigInteger.DivRem(num, prev, out var rem);
                    if (!rem.IsZero) throw new InvalidOperationException("Bareiss division not exact");
                    a[r][c] = q;
                }
                a[r][col] = BigInteger.Zero;
            }
            prev = piv;
            rank++;
        }
        return rank;
    }

    public static Fr Det(Fr[,] m)
    {
        int n = m.GetLength(0);
        var a = (Fr[,])m.Clone();
        Fr det = Fr.One;
        for (int k = 0; k < n; k++)
        {
            int p = -1;
            for (int r = k; r < n; r++) if (!a[r, k].IsZero) { p = r; break; }
            if (p < 0) return Fr.Zero;
            if (p != k)
            {
                for (int c = 0; c < n; c++) (a[k, c], a[p, c]) = (a[p, c], a[k, c]);
                det = -det;
            }
            det *= a[k, k];
            for (int r = k + 1; r < n; r++)
            {
                var f = a[r, k] / a[k, k];
                if (f.IsZero) continue;
                for (int c = k; c < n; c++) a[r, c] -= f * a[k, c];
            }
        }
        return det;
    }
}

/// <summary>Deterministic generator of small nonzero rationals.</summary>
public sealed class Rng
{
    private ulong _s;
    public Rng(ulong seed) { _s = seed * 6364136223846793005UL + 1442695040888963407UL; Next(); Next(); }
    private uint Next()
    {
        _s = _s * 6364136223846793005UL + 1442695040888963407UL;
        return (uint)(_s >> 33);
    }
    public Fr Rational()
    {
        int n = (int)(Next() % 6) + 1;
        if (Next() % 2 == 0) n = -n;
        int d = (int)(Next() % 2) + 1;
        return Fr.Of(n, d);
    }
}
