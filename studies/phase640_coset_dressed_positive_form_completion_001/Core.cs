using System.Numerics;
using Phase633;
using Phase639;

namespace Phase640;

/// <summary>Deterministic small-integer generator (no System.Random, so runs are reproducible everywhere).</summary>
public sealed class Rng(ulong seed)
{
    private ulong _s = seed;
    public int Next(int lo, int hi)
    {
        _s = unchecked(_s * 6364136223846793005UL + 1442695040888963407UL);
        return lo + (int)((_s >> 33) % (ulong)(hi - lo + 1));
    }
}

/// <summary>Exact rational helpers on top of the linked phase633 Mx/Fr and phase639 Lx.</summary>
public static class Q
{
    public static Fr F(long n, long d = 1) => Fr.Of(n, d);

    public static Fr[,] Cayley(Fr[,] x)
    {
        int n = x.GetLength(0);
        return Mx.Mul(Lx.Inverse(Mx.Sub(Mx.Id(n), x)), Mx.Add(Mx.Id(n), x));
    }

    public static bool IsSymmetric(Fr[,] a) => Mx.Eq(a, Mx.T(a));

    public static Fr[,] Mul3(Fr[,] a, Fr[,] b, Fr[,] c) => Mx.Mul(Mx.Mul(a, b), c);

    public static Fr[,] FromLong(long[,] a)
    {
        int n = a.GetLength(0);
        var m = Mx.Zero(n);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = new Fr(a[i, j], 1);
        return m;
    }

    public static long[,] ToLong(Fr[,] a)
    {
        int n = a.GetLength(0);
        var m = new long[n, n];
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                if (!a[i, j].D.IsOne) throw new InvalidOperationException("integer matrix expected");
                m[i, j] = (long)a[i, j].N;
            }
        return m;
    }

    public static Fr[,] Kron(Fr[,] a, Fr[,] b)
    {
        int n = a.GetLength(0), m = b.GetLength(0);
        var r = Mx.Zero(n * m);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                if (a[i, j].IsZero) continue;
                for (int k = 0; k < m; k++)
                    for (int l = 0; l < m; l++)
                        if (!b[k, l].IsZero) r[i * m + k, j * m + l] = a[i, j] * b[k, l];
            }
        return r;
    }

    public static Fr[,] BlockDiag(Fr[,] a, Fr[,] b)
    {
        int n = a.GetLength(0), m = b.GetLength(0);
        var r = Mx.Zero(n + m);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = a[i, j];
        for (int i = 0; i < m; i++) for (int j = 0; j < m; j++) r[n + i, n + j] = b[i, j];
        return r;
    }

    public static Fr Det(Fr[,] a)
    {
        int n = a.GetLength(0);
        var m = (Fr[,])a.Clone();
        var det = Fr.One;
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
                if (m[r, c].IsZero) continue;
                var f = m[r, c] / m[c, c];
                for (int k = c; k < n; k++) if (!m[c, k].IsZero) m[r, k] -= f * m[c, k];
            }
        }
        return det;
    }

    /// <summary>
    /// Dimension data of the space of bilinear pairings Y (dU x dV) with U_g^T Y + Y V_g = 0 for every generator,
    /// computed as a joint kernel. Returns the solution basis as dU x dV coefficient arrays.
    /// </summary>
    public static List<Fr[,]> InvariantPairings(IReadOnlyList<Fr[,]> repU, IReadOnlyList<Fr[,]> repV)
    {
        int du = repU[0].GetLength(0), dv = repV[0].GetLength(0), dim = du * dv;
        var ops = new List<Fr[,]>();
        for (int g = 0; g < repU.Count; g++)
        {
            var op = Mx.Zero(dim);
            var u = repU[g]; var v = repV[g];
            // (U^T Y + Y V)[i,j] = sum_k U[k,i] Y[k,j] + sum_l Y[i,l] V[l,j]
            for (int i = 0; i < du; i++)
                for (int j = 0; j < dv; j++)
                {
                    int row = i * dv + j;
                    for (int k = 0; k < du; k++) if (!u[k, i].IsZero) op[row, k * dv + j] += u[k, i];
                    for (int l = 0; l < dv; l++) if (!v[l, j].IsZero) op[row, i * dv + l] += v[l, j];
                }
            ops.Add(op);
        }
        var sols = Lx.Invariants(ops, dim);
        var result = new List<Fr[,]>();
        foreach (var s in sols)
        {
            var y = new Fr[du, dv];
            for (int i = 0; i < du; i++) for (int j = 0; j < dv; j++) y[i, j] = s[i * dv + j];
            result.Add(y);
        }
        return result;
    }

    public static int SymmetricCount(List<Fr[,]> pairings)
    {
        if (pairings.Count == 0) return 0;
        return Mx.Rank(pairings.Select(y => Mx.Flat(Mx.Add(y, Mx.T(y)))));
    }

    /// <summary>Coordinates of v in the span of the given (independent) vectors, or null when v is outside.</summary>
    public static Fr[]? Coords(IReadOnlyList<Fr[]> basis, Fr[] v)
    {
        int m = basis.Count, len = v.Length;
        var rows = new List<Fr[]>();
        for (int e = 0; e < len; e++)
        {
            var row = new Fr[m + 1];
            bool any = !v[e].IsZero;
            for (int b = 0; b < m; b++) { row[b] = basis[b][e]; any |= !row[b].IsZero; }
            row[m] = v[e];
            if (any) rows.Add(row);
        }
        var (red, piv) = Mx.Rref(rows, m + 1);
        if (piv.Contains(m)) return null;
        var c = new Fr[m];
        for (int b = 0; b < m; b++) c[b] = Fr.Zero;
        for (int r = 0; r < red.Count; r++) c[piv[r]] = red[r][m];
        if (piv.Count != m) throw new InvalidOperationException("basis not independent");
        return c;
    }

    public static string I3((int pos, int neg, int zero) t) => $"({t.pos},{t.neg},{t.zero})";
}

/// <summary>Square matrix over Q(i), exact.</summary>
public sealed class CM
{
    public readonly int N;
    public readonly Fr[,] Re;
    public readonly Fr[,] Im;

    public CM(int n) { N = n; Re = Mx.Zero(n); Im = Mx.Zero(n); }
    public CM(Fr[,] re, Fr[,] im) { N = re.GetLength(0); Re = re; Im = im; }

    public static CM Id(int n) => new(Mx.Id(n), Mx.Zero(n));

    public static CM FromGi(Gi[,] g)
    {
        int n = g.GetLength(0);
        var m = new CM(n);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++) { m.Re[i, j] = new Fr(g[i, j].Re, 1); m.Im[i, j] = new Fr(g[i, j].Im, 1); }
        return m;
    }

    public CM Add(CM b) => new(Mx.Add(Re, b.Re), Mx.Add(Im, b.Im));
    public CM Sub(CM b) => new(Mx.Sub(Re, b.Re), Mx.Sub(Im, b.Im));
    public CM Mul(CM b) => new(Mx.Sub(Mx.Mul(Re, b.Re), Mx.Mul(Im, b.Im)), Mx.Add(Mx.Mul(Re, b.Im), Mx.Mul(Im, b.Re)));
    public CM Scale(Fr re, Fr im) => new(
        Mx.Lin((re, Re), (-im, Im)),
        Mx.Lin((re, Im), (im, Re)));
    public CM Scale(Fr re) => Scale(re, Fr.Zero);
    public CM Dagger() => new(Mx.T(Re), Mx.Scale(-Fr.One, Mx.T(Im)));
    public bool IsZero() => Mx.IsZero(Re) && Mx.IsZero(Im);
    public bool Eq(CM b) => Sub(b).IsZero();
    public bool IsHermitian() => Eq(Dagger());
    public (Fr Re, Fr Im) Tr() => (Mx.Tr(Re), Mx.Tr(Im));

    public CM Restrict(int[] idx)
    {
        var m = new CM(idx.Length);
        for (int i = 0; i < idx.Length; i++)
            for (int j = 0; j < idx.Length; j++) { m.Re[i, j] = Re[idx[i], idx[j]]; m.Im[i, j] = Im[idx[i], idx[j]]; }
        return m;
    }

    public bool Preserves(int[] idx)
    {
        var inSet = new bool[N];
        foreach (int i in idx) inSet[i] = true;
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
                if (inSet[i] != inSet[j] && (!Re[i, j].IsZero || !Im[i, j].IsZero)) return false;
        return true;
    }

    public static CM Kron(CM a, CM b)
    {
        // (a.Re + i a.Im) (x) (b.Re + i b.Im)
        var re = Mx.Sub(Q.Kron(a.Re, b.Re), Q.Kron(a.Im, b.Im));
        var im = Mx.Add(Q.Kron(a.Re, b.Im), Q.Kron(a.Im, b.Re));
        return new CM(re, im);
    }

    /// <summary>Real 2N x 2N matrix [[Re,-Im],[Im,Re]] of the same real-linear map.</summary>
    public Fr[,] Realify()
    {
        var r = Mx.Zero(2 * N);
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
            {
                r[i, j] = Re[i, j]; r[N + i, N + j] = Re[i, j];
                r[i, N + j] = -Im[i, j]; r[N + i, j] = Im[i, j];
            }
        return r;
    }

    /// <summary>Exact inertia of a Hermitian matrix (half the inertia of its realification).</summary>
    public (int pos, int neg, int zero) Inertia()
    {
        if (!IsHermitian()) throw new InvalidOperationException("Hermitian matrix expected");
        var (p, n, z) = Mx.Inertia(Realify());
        if (p % 2 != 0 || n % 2 != 0 || z % 2 != 0) throw new InvalidOperationException("realified inertia not even");
        return (p / 2, n / 2, z / 2);
    }

    public CM Inverse()
    {
        // inverse through the realification
        var inv = Lx.Inverse(Realify());
        var m = new CM(N);
        for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) { m.Re[i, j] = inv[i, j]; m.Im[i, j] = inv[N + i, j]; }
        return m;
    }

    /// <summary>Common integer multiple as a phase638 Gaussian-integer matrix (for the linked inertia routine).</summary>
    public Phase638.GMat ToGMat()
    {
        BigInteger scale = BigInteger.One;
        foreach (var v in Re) scale = scale * v.D / BigInteger.GreatestCommonDivisor(scale, v.D);
        foreach (var v in Im) scale = scale * v.D / BigInteger.GreatestCommonDivisor(scale, v.D);
        var g = new Phase638.GMat(N);
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
            {
                g.Re[i, j] = (long)(Re[i, j].N * (scale / Re[i, j].D));
                g.Im[i, j] = (long)(Im[i, j].N * (scale / Im[i, j].D));
            }
        return g;
    }
}

/// <summary>Exterior forms on R^n as dictionaries from index bitmasks (increasing order) to coefficients.</summary>
public static class Ext
{
    private static int BitsBelow(int mask, int k) => BitOperations.PopCount((uint)(mask & ((1 << k) - 1)));
    private static int BitsAbove(int mask, int k) => BitOperations.PopCount((uint)(mask >> (k + 1)));

    public static Dictionary<int, Fr> WedgeVector(Dictionary<int, Fr> form, Fr[] v)
    {
        var r = new Dictionary<int, Fr>();
        foreach (var (mask, c) in form)
            for (int k = 0; k < v.Length; k++)
            {
                if (v[k].IsZero || (mask & (1 << k)) != 0) continue;
                var term = c * v[k];
                if (BitsAbove(mask, k) % 2 != 0) term = -term;
                int m2 = mask | (1 << k);
                r[m2] = r.TryGetValue(m2, out var old) ? old + term : term;
            }
        return Clean(r);
    }

    public static Dictionary<int, Fr> Wedge(IEnumerable<Fr[]> vectors)
    {
        var f = new Dictionary<int, Fr> { [0] = Fr.One };
        foreach (var v in vectors) f = WedgeVector(f, v);
        return f;
    }

    private static Dictionary<int, Fr> Clean(Dictionary<int, Fr> f)
    {
        var r = new Dictionary<int, Fr>();
        foreach (var (k, v) in f) if (!v.IsZero) r[k] = v;
        return r;
    }

    /// <summary>Lie-algebra action X.omega (derivation extending the action on vectors).</summary>
    public static Dictionary<int, Fr> Act(Fr[,] x, Dictionary<int, Fr> form)
    {
        int n = x.GetLength(0);
        var r = new Dictionary<int, Fr>();
        foreach (var (mask, c) in form)
            for (int i = 0; i < n; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                int rest = mask & ~(1 << i);
                int s1 = BitsBelow(mask, i);
                for (int j = 0; j < n; j++)
                {
                    if (x[j, i].IsZero || (rest & (1 << j)) != 0) continue;
                    var term = c * x[j, i];
                    if ((s1 + BitsBelow(rest, j)) % 2 != 0) term = -term;
                    int m2 = rest | (1 << j);
                    r[m2] = r.TryGetValue(m2, out var old) ? old + term : term;
                }
            }
        return Clean(r);
    }

    public static bool Eq(Dictionary<int, Fr> a, Dictionary<int, Fr> b)
    {
        foreach (var (k, v) in a) { var w = b.TryGetValue(k, out var t) ? t : Fr.Zero; if (!(v - w).IsZero) return false; }
        foreach (var (k, v) in b) if (!a.ContainsKey(k) && !v.IsZero) return false;
        return true;
    }

    /// <summary>
    /// T(omega)^a_b = sum over increasing (q-1)-subsets J of omega^{aJ} omega_{bJ}, indices lowered with eta.
    /// For the unit volume form of a negative q-plane, (-1)^q T is the orthogonal projector onto that plane.
    /// </summary>
    public static Fr[,] Contraction(Dictionary<int, Fr> form, int[] eta)
    {
        int n = eta.Length;
        var t = Mx.Zero(n);
        var byRest = new Dictionary<int, List<(int a, Fr val)>>();
        foreach (var (mask, c) in form)
            for (int a = 0; a < n; a++)
            {
                if ((mask & (1 << a)) == 0) continue;
                int rest = mask & ~(1 << a);
                var val = BitsBelow(rest, a) % 2 == 0 ? c : -c;
                if (!byRest.TryGetValue(rest, out var l)) byRest[rest] = l = [];
                l.Add((a, val));
            }
        foreach (var (rest, list) in byRest)
        {
            int sign = 1;
            for (int j = 0; j < n; j++) if ((rest & (1 << j)) != 0) sign *= eta[j];
            foreach (var (a, va) in list)
                foreach (var (b, vb) in list)
                    t[a, b] += va * vb * (Fr)(sign * eta[b]);
        }
        return t;
    }
}
