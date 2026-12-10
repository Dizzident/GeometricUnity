using System.Numerics;
using P665;

namespace P666;

/// <summary>Exact linear algebra: fraction-free elimination over the integers, modular elimination with exact
/// certificates (full rank mod p is full rank over Q; determinants by Chinese remaindering under a Hadamard bound).</summary>
public static class XLA
{
    // ---------------- small integer matrices (long, with overflow fallback)
    /// <summary>Exact rank over Q of an integer matrix. Row operations with gcd normalisation in checked 64-bit
    /// arithmetic; on overflow the computation is redone with arbitrary precision.</summary>
    public static int RankExact(long[,] src)
    {
        try { return RankLong(src); }
        catch (OverflowException) { return RankBig(ToBig(src)); }
    }
    static int RankLong(long[,] src)
    {
        int nr = src.GetLength(0), nc = src.GetLength(1);
        var a = new long[nr][];
        for (int i = 0; i < nr; i++) { a[i] = new long[nc]; for (int j = 0; j < nc; j++) a[i][j] = src[i, j]; }
        int r = 0;
        checked
        {
            for (int c = 0; c < nc && r < nr; c++)
            {
                int p = -1; long best = long.MaxValue;
                for (int i = r; i < nr; i++) { long v = Math.Abs(a[i][c]); if (v != 0 && v < best) { best = v; p = i; } }
                if (p < 0) continue;
                (a[r], a[p]) = (a[p], a[r]);
                long pv = a[r][c]; var ar = a[r];
                for (int i = r + 1; i < nr; i++)
                {
                    var ai = a[i]; long f = ai[c];
                    if (f == 0) continue;
                    long g = Gcd(Math.Abs(pv), Math.Abs(f)); long m1 = pv / g, m2 = f / g; long cg = 0;
                    for (int t = c; t < nc; t++) { long v = ai[t] * m1 - ar[t] * m2; ai[t] = v; if (v != 0) cg = cg == 0 ? Math.Abs(v) : Gcd(cg, Math.Abs(v)); }
                    if (cg > 1) for (int t = c; t < nc; t++) ai[t] /= cg;
                }
                r++;
            }
        }
        return r;
    }
    static long Gcd(long a, long b) { while (b != 0) { (a, b) = (b, a % b); } return a; }
    public static BigInteger[,] ToBig(long[,] s)
    {
        int nr = s.GetLength(0), nc = s.GetLength(1); var m = new BigInteger[nr, nc];
        for (int i = 0; i < nr; i++) for (int j = 0; j < nc; j++) m[i, j] = s[i, j];
        return m;
    }

    // ---------------- arbitrary precision
    /// <summary>Exact rank (Bareiss).</summary>
    public static int RankBig(BigInteger[,] src) => Echelon(src, out _, out _).Length;

    /// <summary>Fraction-free row echelon form. Returns pivot columns; rows[i] is the i-th pivot row.</summary>
    static int[] Echelon(BigInteger[,] src, out BigInteger[][] rows, out BigInteger lastPivot)
    {
        int nr = src.GetLength(0), nc = src.GetLength(1);
        var a = new BigInteger[nr][];
        for (int i = 0; i < nr; i++) { a[i] = new BigInteger[nc]; for (int j = 0; j < nc; j++) a[i][j] = src[i, j]; }
        var piv = new List<int>(); int r = 0; BigInteger prev = BigInteger.One;
        for (int c = 0; c < nc && r < nr; c++)
        {
            int p = -1;
            for (int i = r; i < nr; i++) if (!a[i][c].IsZero) { p = i; break; }
            if (p < 0) continue;
            (a[r], a[p]) = (a[p], a[r]);
            var pv = a[r][c]; var ar = a[r];
            for (int i = r + 1; i < nr; i++)
            {
                var ai = a[i]; var f = ai[c];
                for (int t = c + 1; t < nc; t++) ai[t] = (ai[t] * pv - f * ar[t]) / prev;
                ai[c] = BigInteger.Zero;
            }
            prev = pv; piv.Add(c); r++;
        }
        rows = a.Take(r).ToArray(); lastPivot = prev;
        return piv.ToArray();
    }

    /// <summary>Integer basis of the right kernel {x : M x = 0}, exact.</summary>
    public static List<BigInteger[]> Nullspace(BigInteger[,] src)
    {
        int nc = src.GetLength(1);
        var piv = Echelon(src, out var rows, out _);
        int r = piv.Length; var isPiv = new bool[nc]; foreach (int c in piv) isPiv[c] = true;
        var basis = new List<BigInteger[]>();
        for (int f = 0; f < nc; f++)
        {
            if (isPiv[f]) continue;
            // back substitution with rationals represented as (num, common den)
            var x = new Q[nc]; x[f] = Q.One;
            for (int i = r - 1; i >= 0; i--)
            {
                Q s = Q.Zero; var row = rows[i];
                for (int t = piv[i] + 1; t < nc; t++) if (!row[t].IsZero && !x[t].IsZero) s += new Q(row[t], 1) * x[t];
                x[piv[i]] = -s / new Q(row[piv[i]], 1);
            }
            BigInteger den = BigInteger.One;
            foreach (var q in x) den = den * q.D / BigInteger.GreatestCommonDivisor(den, q.D);
            var v = new BigInteger[nc]; BigInteger g = BigInteger.Zero;
            for (int t = 0; t < nc; t++) { v[t] = x[t].N * (den / x[t].D); g = BigInteger.GreatestCommonDivisor(g, v[t]); }
            if (g > 1) for (int t = 0; t < nc; t++) v[t] /= g;
            basis.Add(v);
        }
        return basis;
    }

    /// <summary>Exact inertia (pos, neg, zero) of a symmetric integer matrix: fraction-free elimination with
    /// symmetric pivoting; when the remaining diagonal vanishes a unimodular congruence is applied.</summary>
    public static (int Pos, int Neg, int Zero) Inertia(BigInteger[,] src)
    {
        int n = src.GetLength(0);
        var a = new BigInteger[n][];
        for (int i = 0; i < n; i++) { a[i] = new BigInteger[n]; for (int j = 0; j < n; j++) a[i][j] = src[i, j]; }
        for (int i = 0; i < n; i++) for (int j = 0; j < i; j++) if (a[i][j] != a[j][i]) throw new InvalidOperationException("not symmetric");
        int pos = 0, neg = 0; BigInteger prev = BigInteger.One; int k = 0;
        while (k < n)
        {
            int p = -1;
            for (int i = k; i < n; i++) if (!a[i][i].IsZero) { p = i; break; }
            if (p < 0)
            {
                int pi = -1, pj = -1;
                for (int i = k; i < n && pi < 0; i++) for (int j = i + 1; j < n; j++) if (!a[i][j].IsZero) { pi = i; pj = j; break; }
                if (pi < 0) break;
                for (int t = k; t < n; t++) a[pi][t] += a[pj][t];
                for (int t = k; t < n; t++) a[t][pi] += a[t][pj];
                continue;
            }
            if (p != k)
            {
                (a[k], a[p]) = (a[p], a[k]);
                for (int t = 0; t < n; t++) (a[t][k], a[t][p]) = (a[t][p], a[t][k]);
            }
            var pv = a[k][k];
            if (pv.Sign * prev.Sign > 0) pos++; else neg++;
            for (int i = k + 1; i < n; i++)
            {
                var f = a[i][k];
                for (int t = k + 1; t < n; t++) a[i][t] = (a[i][t] * pv - f * a[k][t]) / prev;
                a[i][k] = BigInteger.Zero;
            }
            prev = pv; k++;
        }
        return (pos, neg, n - pos - neg);
    }
    public static (int Pos, int Neg, int Zero) InertiaQ(Q[,] m)
    {
        int n = m.GetLength(0); var b = new BigInteger[n, n];
        BigInteger den = BigInteger.One;
        foreach (var q in m) den = den * q.D / BigInteger.GreatestCommonDivisor(den, q.D);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) b[i, j] = m[i, j].N * (den / m[i, j].D);
        return Inertia(b);
    }

    // ---------------- modular
    public static readonly uint[] Primes = MakePrimes(420);
    static uint[] MakePrimes(int count)
    {
        var small = new List<uint>();
        for (uint x = 2; x < 46400; x++) { bool pr = true; foreach (uint q in small) { if (q * q > x) break; if (x % q == 0) { pr = false; break; } } if (pr) small.Add(x); }
        var res = new List<uint>(); uint c = 2147483647;
        while (res.Count < count)
        {
            bool pr = true;
            foreach (uint q in small) { if ((ulong)q * q > c) break; if (c % q == 0) { pr = false; break; } }
            if (pr) res.Add(c);
            c -= 2;
        }
        return res.ToArray();
    }
    public static ulong PowMod(ulong b, ulong e, ulong p) { ulong r = 1; b %= p; while (e > 0) { if ((e & 1) == 1) r = r * b % p; b = b * b % p; e >>= 1; } return r; }
    public static ulong InvMod(ulong a, ulong p) => PowMod(a, p - 2, p);
    public static ulong ModOf(BigInteger x, uint p) { var r = (long)(x % p); if (r < 0) r += p; return (ulong)r; }
    public static ulong ModOf(Q x, uint p) => ModOf(x.N, p) * InvMod(ModOf(x.D, p), p) % p;

    /// <summary>Rank mod p (a lower bound for the rank over Q); the matrix is destroyed.</summary>
    public static int RankMod(ulong[][] a, int nc, ulong p)
    {
        int nr = a.Length, r = 0;
        for (int c = 0; c < nc && r < nr; c++)
        {
            int pi = -1;
            for (int i = r; i < nr; i++) if (a[i][c] != 0) { pi = i; break; }
            if (pi < 0) continue;
            (a[r], a[pi]) = (a[pi], a[r]);
            var ar = a[r]; ulong inv = InvMod(ar[c], p);
            for (int i = r + 1; i < nr; i++)
            {
                var ai = a[i]; if (ai[c] == 0) continue;
                ulong f = p - ai[c] * inv % p;
                for (int t = c; t < nc; t++) ai[t] = (ai[t] + f * ar[t]) % p;
            }
            r++;
        }
        return r;
    }
    /// <summary>Reduced row echelon form mod p; returns pivot columns, a is replaced by the reduced rows.</summary>
    public static int[] RrefMod(ref ulong[][] a, int nc, ulong p)
    {
        int nr = a.Length, r = 0; var piv = new List<int>();
        for (int c = 0; c < nc && r < nr; c++)
        {
            int pi = -1;
            for (int i = r; i < nr; i++) if (a[i][c] != 0) { pi = i; break; }
            if (pi < 0) continue;
            (a[r], a[pi]) = (a[pi], a[r]);
            var ar = a[r]; ulong inv = InvMod(ar[c], p);
            for (int t = c; t < nc; t++) ar[t] = ar[t] * inv % p;
            for (int i = 0; i < nr; i++)
            {
                if (i == r) continue;
                var ai = a[i]; if (ai[c] == 0) continue;
                ulong f = p - ai[c];
                for (int t = c; t < nc; t++) ai[t] = (ai[t] + f * ar[t]) % p;
            }
            piv.Add(c); r++;
        }
        a = a.Take(r).ToArray();
        return piv.ToArray();
    }
    public static ulong DetMod(ulong[] a, int n, ulong p)
    {
        ulong det = 1;
        for (int c = 0; c < n; c++)
        {
            int pi = -1;
            for (int i = c; i < n; i++) if (a[i * n + c] != 0) { pi = i; break; }
            if (pi < 0) return 0;
            if (pi != c) { for (int t = c; t < n; t++) (a[c * n + t], a[pi * n + t]) = (a[pi * n + t], a[c * n + t]); det = (p - det) % p; }
            ulong pv = a[c * n + c]; det = det * pv % p; ulong inv = InvMod(pv, p);
            for (int i = c + 1; i < n; i++)
            {
                ulong f = a[i * n + c]; if (f == 0) continue;
                f = p - f * inv % p;
                int ro = i * n, co = c * n;
                for (int t = c + 1; t < n; t++) a[ro + t] = (a[ro + t] + f * a[co + t]) % p;
            }
        }
        return det;
    }
    /// <summary>Rational reconstruction of a mod p with |num|, den at most sqrt(p/2); null if none.</summary>
    public static Q? RatRec(ulong a, ulong p)
    {
        if (a == 0) return Q.Zero;
        long bound = (long)Math.Floor(Math.Sqrt(p / 2.0));
        long r0 = (long)p, r1 = (long)a, s0 = 0, s1 = 1;
        while (r1 > bound) { long q = r0 / r1; (r0, r1) = (r1, r0 - q * r1); (s0, s1) = (s1, s0 - q * s1); }
        if (s1 == 0 || Math.Abs(s1) > bound) return null;
        if (s1 < 0) { r1 = -r1; s1 = -s1; }
        if (BigInteger.GreatestCommonDivisor(r1, s1) != 1) return null;
        return Q.F(r1, s1);
    }

    /// <summary>Exact determinant of a matrix that is a rational combination sum_k coef[k] * baseMats[k] of integer
    /// matrices, with independent rational row scales making it integral: computed mod many primes and lifted by
    /// the Chinese remainder theorem under the Hadamard bound of the integral matrix.</summary>
    public static Q DetCombination(int n, Func<int, int, Q> entry, int threads)
    {
        // integral scaling per row
        var rowDen = new BigInteger[n]; var ent = new Q[n, n];
        for (int i = 0; i < n; i++)
        {
            BigInteger d = BigInteger.One;
            for (int j = 0; j < n; j++) { var q = entry(i, j); ent[i, j] = q; d = d * q.D / BigInteger.GreatestCommonDivisor(d, q.D); }
            rowDen[i] = d;
        }
        var im = new BigInteger[n, n]; double bits = 0;
        for (int i = 0; i < n; i++)
        {
            BigInteger nrm = BigInteger.Zero;
            for (int j = 0; j < n; j++) { im[i, j] = ent[i, j].N * (rowDen[i] / ent[i, j].D); nrm += im[i, j] * im[i, j]; }
            if (nrm.IsZero) return Q.Zero;
            bits += BigInteger.Log(nrm, 2.0) / 2 + 0.01;
        }
        int np = (int)Math.Ceiling((bits + 3) / 30.99) + 1;
        if (np > Primes.Length) throw new InvalidOperationException($"not enough primes ({np})");
        var res = new ulong[np];
        Parallel.For(0, np, new ParallelOptions { MaxDegreeOfParallelism = threads }, k =>
        {
            uint p = Primes[k]; var a = new ulong[n * n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) a[i * n + j] = ModOf(im[i, j], p);
            res[k] = DetMod(a, n, p);
        });
        // Garner / incremental CRT
        BigInteger x = BigInteger.Zero, mod = BigInteger.One;
        for (int k = 0; k < np; k++)
        {
            ulong p = Primes[k];
            ulong xm = ModOf(x, (uint)p), mm = ModOf(mod, (uint)p);
            ulong t = (res[k] + p - xm) % p * InvMod(mm, p) % p;
            x += mod * t; mod *= p;
        }
        if (x * 2 > mod) x -= mod;
        BigInteger scale = BigInteger.One; foreach (var d in rowDen) scale *= d;
        return new Q(x, scale);
    }
}
