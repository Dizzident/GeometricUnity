using System.Numerics;
using P665;

namespace P673;

/// <summary>Real 128-dimensional representation of the Clifford algebra of the orthonormal frame of the total space,
/// G_a G_b + G_b G_a = 2 cs eta_ab, by signed permutations. Seven "slots" (tensor factors); slot k carries one generator
/// of square +1 (Z..Z X 1..1) and one of square -1 (Z..Z J 1..1). The product of the two generators of one slot is
/// DIAGONAL, so a pi-rotation in a plane made of the two axes of one slot is a diagonal sign matrix: an operator that
/// commutes with it has no entries between its two eigenspaces, which are spanned by basis vectors.
/// Axis order (frame of phase671, normalised): e0..e3, S01,S02,S03,S12,S13,S23, D0,D1,D2, I.</summary>
public sealed class Rep
{
    public const int NS = 128, NL = 14, NV = 15 * NS;
    public static readonly int[] Eta = { 1, -1, -1, -1, -1, -1, -1, 1, 1, 1, 1, 1, 1, -1 };
    public static readonly int[] Five = { 0, 1, 2, 3, 13 }, Nine = { 4, 5, 6, 7, 8, 9, 10, 11, 12 };
    public static readonly string[] Names = { "e0", "e1", "e2", "e3", "S01", "S02", "S03", "S12", "S13", "S23", "D0", "D1", "D2", "I" };
    public readonly int Cs; public readonly Mono[] G = new Mono[NL], Up = new Mono[NL]; public readonly Mono Om;
    public readonly int[] Slot = new int[NL]; public readonly int[] Chi = new int[NS]; public readonly bool OmDiagonal;

    /// <summary>first: axes to be placed in the first slots (in this order, separately for the two square signs).</summary>
    public Rep(int cs, params int[] first)
    {
        Cs = cs;
        var order = first.Concat(Enumerable.Range(0, NL).Where(a => !first.Contains(a))).ToArray();
        int ip = 0, im = 0;
        foreach (int a in order)
        {
            bool plus = cs * Eta[a] > 0; int k = plus ? ip++ : im++; Slot[a] = k;
            var perm = new int[NS]; var sgn = new int[NS];
            for (int i = 0; i < NS; i++)
            {
                int s = 1;
                for (int l = 0; l < k; l++) if ((i >> (6 - l) & 1) == 1) s = -s;
                if (!plus && (i >> (6 - k) & 1) == 1) s = -s;
                perm[i] = i ^ (1 << (6 - k)); sgn[i] = s;
            }
            G[a] = new Mono(perm, sgn);
        }
        if (ip != 7 || im != 7) throw new InvalidOperationException("signature is not (7,7)");
        for (int a = 0; a < NL; a++) Up[a] = G[a].Scaled(cs * Eta[a]);
        Om = Mono.Identity(NS); for (int a = 0; a < NL; a++) Om *= G[a];
        OmDiagonal = true;
        for (int i = 0; i < NS; i++) { if (Om.Perm[i] != i) OmDiagonal = false; Chi[i] = Om.Sgn[i]; }
    }
    public bool CliffordRelations()
    {
        for (int a = 0; a < NL; a++) for (int b = a; b < NL; b++)
            {
                var ab = G[a] * G[b]; var ba = G[b] * G[a];
                if (a == b) { if (!ab.IsScalar(Cs * Eta[a])) return false; }
                else if (!ab.Same(ba.Scaled(-1))) return false;
            }
        for (int a = 0; a < NL; a++) if (!(G[a] * Up[a]).IsScalar(1)) return false;
        return true;
    }
    public static Dense Scalar(long c) { var d = new Dense(); for (int i = 0; i < NS; i++) d.V[i * NS + i] = c; return d; }
    /// <summary>tau_a (1 + s Omega^) G_a.</summary>
    public Dense[] ChiralLink(long[] tau, int s) => Enumerable.Range(0, NL).Select(a => { var d = Dense.FromMono(G[a], tau[a]); d.AddMono(Om * G[a], s * tau[a]); return d; }).ToArray();
    /// <summary>t_a G_a.</summary>
    public Dense[] PlainLink(long[] t) => Enumerable.Range(0, NL).Select(a => Dense.FromMono(G[a], t[a])).ToArray();
    public static Dense?[] Scaled(Dense?[] x, Func<int, long> f) => x.Select((d, a) => { if (d is null || f(a) == 0) return null; var r = new Dense(); r.AddScaled(d, f(a)); return r; }).ToArray();
}

/// <summary>The frozen operator on V = (R^14 (x) S) + S, 1920 = 14*128 + 128 components (zeta_b, nu), as a flat integer matrix:
///   E_j  = cnorm * sum_{a,b ; j,a,b distinct} G_j G^a G^b Xzz_a zeta_b + Xzn_j nu ,      E_nu = sum_b Nuz_b zeta_b ,
/// G^a = cs eta_a G_a (the inverse of G_a). Symbol sigma(P): Xzz_a = Xzn_a = P_a, Nuz_a = eta_a P_a (lower-index
/// components P_a; E_nu = d^a zeta_a). Zeroth-order part M(T, epsC): Xzz_a = Xzn_a = T_a, Nuz_a = -epsC eta_a T_a.</summary>
public static class Op
{
    public const int NS = Rep.NS, NL = Rep.NL, NV = Rep.NV;
    public static long[] Build(Rep r, Dense?[]? xzz, Dense?[]? xzn, Dense?[]? nuz, long cnorm = 1)
    {
        var m = new long[(long)NV * NV];
        if (xzz != null)
            for (int j = 0; j < NL; j++)
                for (int a = 0; a < NL; a++)
                {
                    if (a == j || xzz[a] is null) continue;
                    var ja = r.G[j] * r.Up[a]; var x = xzz[a]!.V;
                    for (int b = 0; b < NL; b++)
                    {
                        if (b == j || b == a) continue;
                        var mo = ja * r.Up[b];
                        for (int i = 0; i < NS; i++)
                        {
                            long s = cnorm * mo.Sgn[i]; int src = mo.Perm[i] * NS; long dst = (long)(j * NS + i) * NV + b * NS;
                            for (int c = 0; c < NS; c++) { long v = x[src + c]; if (v != 0) m[dst + c] = checked(m[dst + c] + s * v); }
                        }
                    }
                }
        for (int j = 0; j < NL; j++)
        {
            if (xzn?[j] is { } xn) for (int i = 0; i < NS; i++) for (int c = 0; c < NS; c++) { long v = xn.V[i * NS + c]; if (v != 0) m[(long)(j * NS + i) * NV + NL * NS + c] = v; }
            if (nuz?[j] is { } nz) for (int i = 0; i < NS; i++) for (int c = 0; c < NS; c++) { long v = nz.V[i * NS + c]; if (v != 0) m[(long)(NL * NS + i) * NV + j * NS + c] = v; }
        }
        return m;
    }
    public static long[] Symbol(Rep r, long[] p, long cnorm = 1)
    {
        var x = p.Select(v => v == 0 ? null : Rep.Scalar(v)).ToArray();
        var n = p.Select((v, a) => v == 0 ? null : Rep.Scalar(Rep.Eta[a] * v)).ToArray();
        return Build(r, x, x, n, cnorm);
    }
    public static long[] Zeroth(Rep r, Dense[] t, int epsC, long cnorm = 1, bool zz = true, bool zn = true, bool nz = true)
        => Build(r, zz ? t : null, zn ? t : null, nz ? Rep.Scaled(t, a => -epsC * Rep.Eta[a]) : null, cnorm);
    public static long[] Add(long[] a, long[] b, long cb = 1) { var r = new long[a.Length]; for (int i = 0; i < r.Length; i++) r[i] = checked(a[i] + cb * b[i]); return r; }
    public static bool Same(long[] a, long[] b) => a.AsSpan().SequenceEqual(b);
    public static bool IsZero(long[] a) { foreach (var x in a) if (x != 0) return false; return true; }

    /// <summary>Connected components of the union of the zero patterns (i ~ k when some matrix has an entry (i,k)).
    /// After the corresponding simultaneous permutation of rows and columns every matrix is block diagonal, so the
    /// determinant of any linear combination is the product of the determinants of its diagonal blocks.</summary>
    public static int[][] Components(params long[][] mats)
    {
        var par = Enumerable.Range(0, NV).ToArray();
        int Find(int x) { while (par[x] != x) { par[x] = par[par[x]]; x = par[x]; } return x; }
        foreach (var m in mats)
            for (int i = 0; i < NV; i++)
            {
                long o = (long)i * NV;
                for (int k = 0; k < NV; k++) if (m[o + k] != 0) { int a = Find(i), b = Find(k); if (a != b) par[a] = b; }
            }
        return Enumerable.Range(0, NV).GroupBy(Find).Select(g => g.OrderBy(x => x).ToArray()).OrderBy(g => g[0]).ToArray();
    }
    public static long[,] Sub(long[] m, int[] idx)
    {
        int n = idx.Length; var s = new long[n, n];
        for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) s[i, k] = m[(long)idx[i] * NV + idx[k]];
        return s;
    }
    /// <summary>Row lists (column, value) of a flat matrix.</summary>
    public static (int c, long v)[][] Rows(long[] m)
    {
        var rows = new (int, long)[NV][];
        var tmp = new List<(int, long)>();
        for (int i = 0; i < NV; i++) { tmp.Clear(); long o = (long)i * NV; for (int k = 0; k < NV; k++) if (m[o + k] != 0) tmp.Add((k, m[o + k])); rows[i] = tmp.ToArray(); }
        return rows;
    }
}

/// <summary>Exact determinants of integer matrices: residues modulo primes just below 2^31 (Barrett reduction), lifted by
/// the Chinese remainder theorem under the Hadamard bound of the matrix. The result is the exact integer determinant.</summary>
public static class Mod
{
    public static readonly uint[] Primes = MakePrimes(900);
    static uint[] MakePrimes(int count)
    {
        var res = new List<uint>(); uint c = 2147483647;
        while (res.Count < count)
        {
            bool prime = true;
            for (uint d = 3; (ulong)d * d <= c; d += 2) if (c % d == 0) { prime = false; break; }
            if (prime) res.Add(c);
            c -= 2;
        }
        return res.ToArray();
    }
    public static ulong PowMod(ulong b, ulong e, ulong p) { ulong r = 1; b %= p; while (e > 0) { if ((e & 1) == 1) r = r * b % p; b = b * b % p; e >>= 1; } return r; }
    public static ulong Of(long v, ulong p) { long r = v % (long)p; if (r < 0) r += (long)p; return (ulong)r; }
    public static ulong Of(BigInteger v, ulong p) { var r = (long)(v % p); if (r < 0) r += (long)p; return (ulong)r; }

    /// <summary>Determinant modulo p of the n x n matrix a (row-major residues; destroyed).</summary>
    public static ulong Det(ulong[] a, int n, ulong p)
    {
        ulong bm = ulong.MaxValue / p; ulong det = 1;
        for (int k = 0; k < n; k++)
        {
            int piv = -1;
            for (int r = k; r < n; r++) if (a[r * n + k] != 0) { piv = r; break; }
            if (piv < 0) return 0;
            if (piv != k) { for (int c = k; c < n; c++) (a[k * n + c], a[piv * n + c]) = (a[piv * n + c], a[k * n + c]); det = det == 0 ? 0 : p - det; }
            ulong d = a[k * n + k]; det = det * d % p; ulong inv = PowMod(d, p - 2, p);
            int ko = k * n;
            for (int r = k + 1; r < n; r++)
            {
                int ro = r * n; ulong f = a[ro + k];
                if (f == 0) continue;
                ulong nf = p - f * inv % p;
                for (int c = k + 1; c < n; c++)
                {
                    ulong y = a[ko + c];
                    if (y == 0) continue;
                    ulong x = a[ro + c] + nf * y; ulong q = Math.BigMul(x, bm, out _); x -= q * p; while (x >= p) x -= p;
                    a[ro + c] = x;
                }
            }
        }
        return det;
    }
    public static BigInteger ISqrtCeil(BigInteger n)
    {
        if (n.Sign <= 0) return BigInteger.Zero;
        var r = (BigInteger)Math.Sqrt((double)n);
        while (r * r > n) r--;
        while (r * r < n) r++;
        return r;
    }
    public static BigInteger Hadamard(long[,] m)
    {
        int n = m.GetLength(0); BigInteger b = BigInteger.One;
        for (int i = 0; i < n; i++) { BigInteger s = BigInteger.Zero; for (int k = 0; k < n; k++) s += (BigInteger)m[i, k] * m[i, k]; b *= ISqrtCeil(s); }
        return b;
    }
    /// <summary>Number of primes whose product exceeds 2 * bound + 1.</summary>
    public static int PrimesFor(BigInteger bound)
    {
        var need = 2 * bound + 1; BigInteger prod = BigInteger.One; int k = 0;
        while (prod <= need) { prod *= Primes[k++]; }
        return k;
    }
    public static BigInteger Crt(ulong[] res, int count)
    {
        BigInteger x = BigInteger.Zero, m = BigInteger.One;
        for (int i = 0; i < count; i++)
        {
            ulong p = Primes[i]; ulong xm = Of(x, p), mm = Of(m, p);
            ulong t = (res[i] + p - xm) % p * PowMod(mm, p - 2, p) % p;
            x += m * t; m *= p;
        }
        if (x > m / 2) x -= m;
        return x;
    }
    /// <summary>Exact determinant; threads > 1 runs the primes in parallel (never call this from a parallel region).</summary>
    public static BigInteger DetExact(long[,] m, int threads = 1)
    {
        int n = m.GetLength(0); if (n == 0) return BigInteger.One;
        int np = PrimesFor(Hadamard(m)); var res = new ulong[np];
        void One(int i)
        {
            ulong p = Primes[i]; var a = new ulong[n * n];
            for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) a[r * n + c] = Of(m[r, c], p);
            res[i] = Det(a, n, p);
        }
        if (threads > 1) Parallel.For(0, np, new ParallelOptions { MaxDegreeOfParallelism = threads }, One);
        else for (int i = 0; i < np; i++) One(i);
        return Crt(res, np);
    }
}

/// <summary>Polynomials in two variables with integer coefficients.</summary>
public sealed class BiPoly : IEquatable<BiPoly>
{
    public readonly SortedDictionary<(int i, int j), BigInteger> T = new();
    public static BiPoly Const(BigInteger c) { var p = new BiPoly(); if (!c.IsZero) p.T[(0, 0)] = c; return p; }
    public static BiPoly Mono(int i, int j, BigInteger c) { var p = new BiPoly(); if (!c.IsZero) p.T[(i, j)] = c; return p; }
    public static BiPoly X => Mono(1, 0, 1);
    public static BiPoly Y => Mono(0, 1, 1);
    public bool IsZero => T.Count == 0;
    public int Deg => T.Count == 0 ? -1 : T.Keys.Max(k => k.i + k.j);
    void Add(int i, int j, BigInteger c)
    {
        if (c.IsZero) return;
        if (T.TryGetValue((i, j), out var u)) { var s = u + c; if (s.IsZero) T.Remove((i, j)); else T[(i, j)] = s; } else T[(i, j)] = c;
    }
    public static BiPoly operator +(BiPoly a, BiPoly b) { var p = new BiPoly(); foreach (var (k, v) in a.T) p.T[k] = v; foreach (var (k, v) in b.T) p.Add(k.i, k.j, v); return p; }
    public static BiPoly operator -(BiPoly a, BiPoly b) { var p = new BiPoly(); foreach (var (k, v) in a.T) p.T[k] = v; foreach (var (k, v) in b.T) p.Add(k.i, k.j, -v); return p; }
    public static BiPoly operator -(BiPoly a) { var p = new BiPoly(); foreach (var (k, v) in a.T) p.T[k] = -v; return p; }
    public static BiPoly operator *(BiPoly a, BiPoly b) { var p = new BiPoly(); foreach (var (k1, v1) in a.T) foreach (var (k2, v2) in b.T) p.Add(k1.i + k2.i, k1.j + k2.j, v1 * v2); return p; }
    public static BiPoly operator *(BigInteger c, BiPoly a) { var p = new BiPoly(); if (c.IsZero) return p; foreach (var (k, v) in a.T) p.T[k] = c * v; return p; }
    public static BiPoly operator +(BiPoly a, BigInteger c) => a + Const(c);
    public static BiPoly operator -(BiPoly a, BigInteger c) => a - Const(c);
    public static BiPoly operator -(BigInteger c, BiPoly a) => Const(c) - a;
    public BiPoly Pow(int e) { var r = Const(1); for (int i = 0; i < e; i++) r *= this; return r; }
    public bool Equals(BiPoly? o) => o is not null && T.Count == o.T.Count && T.All(kv => o.T.TryGetValue(kv.Key, out var v) && v == kv.Value);
    public override bool Equals(object? obj) => Equals(obj as BiPoly);
    public override int GetHashCode() { var h = new HashCode(); foreach (var (k, v) in T) { h.Add(k); h.Add(v); } return h.ToHashCode(); }
    public BigInteger Eval(BigInteger x, BigInteger y) { BigInteger s = 0; foreach (var (k, v) in T) s += v * BigInteger.Pow(x, k.i) * BigInteger.Pow(y, k.j); return s; }
    (int i, int j) Lead => T.Keys.Last();     // lexicographic, first variable major
    /// <summary>Exact division (null if d does not divide this over the integers).</summary>
    public BiPoly? DivideExact(BiPoly d)
    {
        if (d.IsZero) return null;
        var (di, dj) = d.Lead; var lc = d.T[(di, dj)]; var r = new BiPoly(); foreach (var (k, v) in T) r.T[k] = v; var q = new BiPoly();
        while (!r.IsZero)
        {
            var (ri, rj) = r.Lead; var c = r.T[(ri, rj)];
            if (ri < di || rj < dj) return null;
            var f = BigInteger.DivRem(c, lc, out var rem); if (!rem.IsZero) return null;
            q.Add(ri - di, rj - dj, f);
            foreach (var (k, v) in d.T) r.Add(k.i + ri - di, k.j + rj - dj, -f * v);
        }
        return q;
    }
    /// <summary>Largest e with d^e dividing this, and the quotient.</summary>
    public (int e, BiPoly q) DivideOut(BiPoly d) { int e = 0; var cur = this; while (true) { var n = cur.DivideExact(d); if (n is null) return (e, cur); cur = n; e++; } }
    /// <summary>this(a(x,y), b(x,y)).</summary>
    public BiPoly Compose(BiPoly a, BiPoly b)
    {
        var pa = new List<BiPoly> { Const(1) }; var pb = new List<BiPoly> { Const(1) }; var r = new BiPoly();
        foreach (var (k, v) in T)
        {
            while (pa.Count <= k.i) pa.Add(pa[^1] * a);
            while (pb.Count <= k.j) pb.Add(pb[^1] * b);
            r += v * (pa[k.i] * pb[k.j]);
        }
        return r;
    }
    /// <summary>For a polynomial in x^2 and y^2: the polynomial C with this = C(ea x^2, eb y^2); null if odd powers occur.</summary>
    public BiPoly? ToSquares(int ea, int eb)
    {
        var r = new BiPoly();
        foreach (var (k, v) in T)
        {
            if ((k.i & 1) != 0 || (k.j & 1) != 0) return null;
            int s = ((k.i / 2 & 1) == 1 ? ea : 1) * ((k.j / 2 & 1) == 1 ? eb : 1);
            r.Add(k.i / 2, k.j / 2, s * v);
        }
        return r;
    }
    public P666.UPoly? AsUnivariateInFirst() { if (T.Keys.Any(k => k.j != 0)) return null; int d = T.Count == 0 ? 0 : T.Keys.Max(k => k.i); var c = new Q[d + 1]; foreach (var (k, v) in T) c[k.i] = new Q(v, 1); return new P666.UPoly(c); }
    public P666.UPoly? AsUnivariateInSecond() { if (T.Keys.Any(k => k.i != 0)) return null; int d = T.Count == 0 ? 0 : T.Keys.Max(k => k.j); var c = new Q[d + 1]; foreach (var (k, v) in T) c[k.j] = new Q(v, 1); return new P666.UPoly(c); }
    /// <summary>Positive greatest common factor of the coefficients (Euclid).</summary>
    public BigInteger Content()
    {
        BigInteger g = 0;
        foreach (var v in T.Values) { var x = BigInteger.Abs(v); while (!x.IsZero) { var r = g % x; g = x; x = r; } }
        return g;
    }
    public string Str(string x = "x", string y = "y")
    {
        if (IsZero) return "0";
        return string.Join(" + ", T.Reverse().Select(kv => $"({kv.Value})" + (kv.Key.i > 0 ? $"*{x}" + (kv.Key.i > 1 ? $"^{kv.Key.i}" : "") : "") + (kv.Key.j > 0 ? $"*{y}" + (kv.Key.j > 1 ? $"^{kv.Key.j}" : "") : "")));
    }

    /// <summary>The polynomial of total degree at most d with the given values at the integer nodes (i, j), i + j at most d
    /// (Newton form in falling factorials, then expansion; every division is checked to be exact).</summary>
    public static BiPoly Interpolate(BigInteger[][] f, int d)
    {
        // forward differences
        var D = new BigInteger[d + 1][];
        for (int j = 0; j <= d; j++)
        {
            var col = new BigInteger[d - j + 1]; for (int i = 0; i <= d - j; i++) col[i] = f[i][j];
            for (int s = 1; s <= d - j; s++) for (int i = d - j; i >= s; i--) col[i] -= col[i - 1];
            D[j] = col;                               // D[j][i] = Delta_x^i f(0, j)
        }
        for (int i = 0; i <= d; i++)
            for (int s = 1; s <= d - i; s++) for (int j = d - i; j >= s; j--) D[j][i] -= D[j - 1][i];   // now D[j][i] = Delta_x^i Delta_y^j f(0,0)
        // signed Stirling numbers of the first kind: x(x-1)...(x-i+1) = sum_k s[i][k] x^k
        var st = new BigInteger[d + 1][]; st[0] = new BigInteger[] { 1 };
        for (int i = 1; i <= d; i++) { st[i] = new BigInteger[i + 1]; for (int k = 0; k <= i; k++) st[i][k] = (k > 0 ? st[i - 1][k - 1] : 0) - (k < i ? (i - 1) * st[i - 1][k] : 0); }
        var fact = new BigInteger[d + 1]; fact[0] = 1; for (int i = 1; i <= d; i++) fact[i] = fact[i - 1] * i;
        var fd = fact[d];
        var E = new BigInteger[d + 1, d + 1];     // E[k, j] = sum_i D[j][i] (d!/i!) s[i][k]
        for (int j = 0; j <= d; j++) for (int i = 0; i <= d - j; i++) { if (D[j][i].IsZero) continue; var w = D[j][i] * (fd / fact[i]); for (int k = 0; k <= i; k++) E[k, j] += w * st[i][k]; }
        var p = new BiPoly();
        for (int k = 0; k <= d; k++)
        {
            var acc = new BigInteger[d + 1];
            for (int j = 0; j <= d - k; j++) { if (E[k, j].IsZero) continue; var w = E[k, j] * (fd / fact[j]); for (int l = 0; l <= j; l++) acc[l] += w * st[j][l]; }
            for (int l = 0; l <= d; l++)
            {
                if (acc[l].IsZero) continue;
                var q = BigInteger.DivRem(acc[l], fd * fd, out var rem);
                if (!rem.IsZero) throw new InvalidOperationException("interpolation: non-integral coefficient");
                p.T[(k, l)] = q;
            }
        }
        return p;
    }
}

/// <summary>A two-parameter family x S1 + y S2 + M of operators on V, decomposed into the blocks of the common zero
/// pattern, with the exact polynomial det(x S1b + y S2b + Mb) of every block.</summary>
public sealed class Family
{
    public readonly int[][] Blocks; public readonly long[][,] B1, B2, BM; public BiPoly[] Poly = Array.Empty<BiPoly>();
    public int NBlocks => Blocks.Length;
    public int MaxBlock => Blocks.Max(b => b.Length);
    public int MinBlock => Blocks.Min(b => b.Length);
    public Family(long[] s1, long[]? s2, long[]? m)
    {
        var list = new List<long[]> { s1 }; if (s2 != null) list.Add(s2); if (m != null) list.Add(m);
        Blocks = Op.Components(list.ToArray());
        B1 = Blocks.Select(b => Op.Sub(s1, b)).ToArray();
        B2 = Blocks.Select(b => s2 is null ? new long[b.Length, b.Length] : Op.Sub(s2, b)).ToArray();
        BM = Blocks.Select(b => m is null ? new long[b.Length, b.Length] : Op.Sub(m, b)).ToArray();
    }
    public long[,] At(int blk, long x, long y, long mm = 1)
    {
        int n = Blocks[blk].Length; var a = new long[n, n]; var p = B1[blk]; var q = B2[blk]; var r = BM[blk];
        for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) a[i, k] = checked(x * p[i, k] + y * q[i, k] + mm * r[i, k]);
        return a;
    }
    /// <summary>Exact determinant of x S1 + y S2 + mm M on all of V (product over the blocks).</summary>
    public BigInteger Det(long x, long y, long mm, ParallelOptions po)
    {
        var d = new BigInteger[NBlocks];
        if (MaxBlock >= 200) for (int b = 0; b < NBlocks; b++) d[b] = Mod.DetExact(At(b, x, y, mm), po.MaxDegreeOfParallelism);
        else Parallel.For(0, NBlocks, po, b => d[b] = Mod.DetExact(At(b, x, y, mm)));
        BigInteger r = 1; foreach (var v in d) r *= v; return r;
    }
    /// <summary>Block polynomials in (x, y) at mm = 1 (degree at most the block size), exact.</summary>
    public void ComputePolys(ParallelOptions po)
    {
        Poly = new BiPoly[NBlocks];
        Parallel.For(0, NBlocks, po, b =>
        {
            int d = Blocks[b].Length; var f = new BigInteger[d + 1][];
            for (int i = 0; i <= d; i++) { f[i] = new BigInteger[d - i + 1]; for (int j = 0; j <= d - i; j++) f[i][j] = Mod.DetExact(At(b, i, j)); }
            Poly[b] = BiPoly.Interpolate(f, d);
        });
    }
    public List<(BiPoly p, int mult)> Distinct() => Poly.GroupBy(p => p).Select(g => (g.Key, g.Count())).ToList();
}
