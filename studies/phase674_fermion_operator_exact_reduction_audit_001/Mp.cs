// Phase674 - modular linear algebra (primes below 2^31), Chinese remaindering, rational reconstruction, and the exact
// tools built on them. Every exact statement produced here is either a residue computation under a proved bound or a
// reconstruction that is verified by an exact identity afterwards; nothing modular enters a verdict unverified unless
// the calling check says "modular" in its text.
using System.Numerics;
using P665;
using P666;

namespace P674;

public static class Mp
{
    public static readonly ulong[] Primes = MakePrimes(1200);
    public const ulong PSqrtMinusOne = 2147483629UL;      // = 1 mod 4
    static ulong[] MakePrimes(int k)
    {
        var l = new List<ulong>(); ulong c = (1UL << 31) - 1;
        while (l.Count < k) { if (IsPrime(c)) l.Add(c); c -= 2; }
        return l.ToArray();
    }
    public static bool IsPrime(ulong c) { if (c < 2) return false; if (c % 2 == 0) return c == 2; for (ulong d = 3; d * d <= c; d += 2) if (c % d == 0) return false; return true; }
    public static ulong Pow(ulong b, ulong e, ulong p) { ulong r = 1; b %= p; while (e > 0) { if ((e & 1) == 1) r = r * b % p; b = b * b % p; e >>= 1; } return r; }
    public static ulong Inv(ulong a, ulong p) => Pow(a, p - 2, p);
    public static ulong Of(long v, ulong p) { long r = v % (long)p; if (r < 0) r += (long)p; return (ulong)r; }
    public static ulong Of(BigInteger v, ulong p) { var r = (long)(v % p); if (r < 0) r += (long)p; return (ulong)r; }
    public static ulong Of(Q q, ulong p) => Of(q.N, p) * Inv(Of(q.D, p), p) % p;

    /// <summary>Greatest divisor of two integers (through the reduction of a fraction).</summary>
    public static BigInteger Gd(BigInteger a, BigInteger b) { if (b.IsZero) return BigInteger.Abs(a); if (a.IsZero) return BigInteger.Abs(b); return BigInteger.Abs(b) / new Q(a, b).D; }
    public static BigInteger Lm(BigInteger a, BigInteger b) => BigInteger.Abs(a * b) / Gd(a, b);
    public static long Gd(long a, long b) { a = Math.Abs(a); b = Math.Abs(b); while (b != 0) { (a, b) = (b, a % b); } return a; }

    /// <summary>Gauss-Jordan reduction in place; pivots are searched in the first pc columns only. Returns the pivot columns; det = product of pivots with sign.</summary>
    public static int[] Rref(ulong[] a, int rows, int cols, int pc, ulong p, out ulong det)
    {
        var piv = new List<int>(); int r = 0; det = 1;
        for (int c = 0; c < pc && r < rows; c++)
        {
            int s = -1; for (int i = r; i < rows; i++) if (a[(long)i * cols + c] != 0) { s = i; break; }
            if (s < 0) continue;
            if (s != r) { for (int k = 0; k < cols; k++) (a[(long)s * cols + k], a[(long)r * cols + k]) = (a[(long)r * cols + k], a[(long)s * cols + k]); det = det == 0 ? 0 : p - det; }
            ulong pv = a[(long)r * cols + c]; det = det * pv % p; ulong inv = Inv(pv, p);
            long ro = (long)r * cols;
            for (int k = c; k < cols; k++) a[ro + k] = a[ro + k] * inv % p;
            for (int i = 0; i < rows; i++)
            {
                if (i == r) continue; long io = (long)i * cols; ulong f = a[io + c]; if (f == 0) continue; f = p - f;
                for (int k = c; k < cols; k++) a[io + k] = (a[io + k] + f * a[ro + k]) % p;
            }
            piv.Add(c); r++;
        }
        if (r < Math.Min(rows, pc) && pc == rows) det = 0;
        return piv.ToArray();
    }
    public static int Rank(ulong[] a, int rows, int cols, ulong p) => Rref((ulong[])a.Clone(), rows, cols, cols, p, out _).Length;

    /// <summary>Determinant of a large matrix (destroys a); rows below the pivot are eliminated on at most four threads.</summary>
    public static ulong DetBig(ulong[] a, int n, ulong p)
    {
        ulong det = 1;
        for (int c = 0; c < n; c++)
        {
            int s = -1; for (int i = c; i < n; i++) if (a[(long)i * n + c] != 0) { s = i; break; }
            if (s < 0) return 0;
            if (s != c) { for (int k = c; k < n; k++) (a[(long)s * n + k], a[(long)c * n + k]) = (a[(long)c * n + k], a[(long)s * n + k]); det = p - det; }
            ulong pv = a[(long)c * n + c]; det = det * pv % p; ulong inv = Inv(pv, p); long ro = (long)c * n; int cc = c;
            for (int k = c + 1; k < n; k++) a[ro + k] = a[ro + k] * inv % p;
            void Row(int i) { long io = (long)i * n; ulong f = a[io + cc]; if (f == 0) return; f = p - f; for (int k = cc + 1; k < n; k++) a[io + k] = (a[io + k] + f * a[ro + k]) % p; }
            if (n - c > 256) Parallel.For(c + 1, n, Report.PO, Row); else for (int i = c + 1; i < n; i++) Row(i);
        }
        return det;
    }

    /// <summary>Monic characteristic polynomial det(x - H) (ascending coefficients) through a Hessenberg form; destroys h.</summary>
    public static ulong[] CharPoly(ulong[] h, int n, ulong p)
    {
        for (int k = 0; k < n - 2; k++)
        {
            int s = -1; for (int i = k + 1; i < n; i++) if (h[i * n + k] != 0) { s = i; break; }
            if (s < 0) continue;
            if (s != k + 1)
            {
                for (int t = 0; t < n; t++) (h[s * n + t], h[(k + 1) * n + t]) = (h[(k + 1) * n + t], h[s * n + t]);
                for (int t = 0; t < n; t++) (h[t * n + s], h[t * n + k + 1]) = (h[t * n + k + 1], h[t * n + s]);
            }
            ulong inv = Inv(h[(k + 1) * n + k], p);
            for (int i = k + 2; i < n; i++)
            {
                ulong f = h[i * n + k]; if (f == 0) continue; f = f * inv % p; ulong nf = p - f;
                for (int t = k; t < n; t++) h[i * n + t] = (h[i * n + t] + nf * h[(k + 1) * n + t]) % p;
                for (int t = 0; t < n; t++) h[t * n + k + 1] = (h[t * n + k + 1] + f * h[t * n + i]) % p;
            }
        }
        var pol = new ulong[n + 1][]; pol[0] = new ulong[n + 1]; pol[0][0] = 1;
        for (int k = 0; k < n; k++)
        {
            var nw = new ulong[n + 1]; ulong hkk = p - h[k * n + k] % p;
            for (int t = 0; t <= k; t++) { nw[t + 1] = (nw[t + 1] + pol[k][t]) % p; nw[t] = (nw[t] + hkk % p * pol[k][t]) % p; }
            ulong tt = 1;
            for (int i = k - 1; i >= 0; i--)
            {
                tt = tt * h[(i + 1) * n + i] % p; if (tt == 0) break;
                ulong cf = h[i * n + k] * tt % p; if (cf == 0) continue; cf = p - cf;
                for (int t = 0; t <= i; t++) nw[t] = (nw[t] + cf * pol[i][t]) % p;
            }
            pol[k + 1] = nw;
        }
        return pol[n];
    }

    public static BigInteger Crt(ulong[] res, ulong[] primes, BigInteger modulus, BigInteger[] cof, ulong[] cofInv)
    {
        BigInteger x = 0; for (int i = 0; i < primes.Length; i++) x += cof[i] * (res[i] * cofInv[i] % primes[i]);
        x %= modulus; if (x * 2 > modulus) x -= modulus; return x;
    }
    public static (BigInteger modulus, BigInteger[] cof, ulong[] cofInv) CrtSetup(ulong[] primes)
    {
        BigInteger m = 1; foreach (var p in primes) m *= p;
        var cof = primes.Select(p => m / p).ToArray(); var ci = primes.Select((p, i) => Inv(Of(cof[i], p), p)).ToArray();
        return (m, cof, ci);
    }
    public static BigInteger ISqrt(BigInteger n) { if (n.Sign <= 0) return 0; var x = BigInteger.One << (int)((n.GetBitLength() + 1) / 2); while (true) { var y = (x + n / x) >> 1; if (y >= x) return x; x = y; } }
    /// <summary>Rational reconstruction: a = num/den modulo m with |num|, den at most sqrt(m/2).</summary>
    public static bool RatRec(BigInteger a, BigInteger m, BigInteger bound, out BigInteger num, out BigInteger den)
    {
        a %= m; if (a.Sign < 0) a += m; num = 0; den = 1; if (a.IsZero) return true;
        BigInteger r0 = m, r1 = a, s0 = 0, s1 = 1;
        while (r1 > bound) { var q = BigInteger.DivRem(r0, r1, out var rr); (r0, r1) = (r1, rr); (s0, s1) = (s1, s0 - q * s1); }
        if (s1.IsZero || BigInteger.Abs(s1) > bound) return false;
        if (s1.Sign < 0) { r1 = -r1; s1 = -s1; }
        if (!Gd(r1, s1).IsOne) return false;
        num = r1; den = s1; return true;
    }

    /// <summary>Exact integer polynomial det(s A + K) (ascending) of integer matrices with A invertible: residues through
    /// N = -A^-1 K and its characteristic polynomial, Chinese remaindering under the bound prod_i (|A_i|_1 + |K_i|_1), which
    /// dominates every coefficient (Cauchy's estimate on the unit circle and Hadamard's inequality).</summary>
    public static BigInteger[] DetPoly(BigInteger[,] A, BigInteger[,] K, out int primesUsed)
    {
        int n = A.GetLength(0); BigInteger bound = 1;
        for (int i = 0; i < n; i++) { BigInteger rs = 0; for (int j = 0; j < n; j++) rs += BigInteger.Abs(A[i, j]) + BigInteger.Abs(K[i, j]); if (rs.IsZero) rs = 1; bound *= rs; }
        int need = (int)((bound.GetBitLength() + 2) / 30) + 2;
        var good = new List<(ulong p, ulong[] q)>(); int next = 0;
        while (good.Count < need)
        {
            int take = need - good.Count; var res = new ulong[take][]; int basePrime = next;
            Parallel.For(0, take, Report.PO, t =>
            {
                ulong p = Primes[basePrime + t]; var m = new ulong[n * 2 * n];
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { m[i * 2 * n + j] = Of(A[i, j], p); m[i * 2 * n + n + j] = Of(K[i, j], p); }
                var piv = Rref(m, n, 2 * n, n, p, out ulong det); if (piv.Length < n) return;
                var h = new ulong[n * n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { ulong v = m[i * 2 * n + n + j]; h[i * n + j] = v == 0 ? 0 : p - v; }
                var cp = CharPoly(h, n, p); for (int i = 0; i <= n; i++) cp[i] = cp[i] * det % p; res[t] = cp;
            });
            for (int t = 0; t < take; t++) if (res[t] != null) good.Add((Primes[basePrime + t], res[t]));
            next += take; if (next > Primes.Length - need - 8) throw new InvalidOperationException("DetPoly: out of primes (A singular?)");
        }
        var ps = good.Select(g => g.p).ToArray(); var (mod, cof, ci) = CrtSetup(ps);
        if (mod <= 2 * bound) throw new InvalidOperationException("DetPoly: modulus below the bound");
        var outp = new BigInteger[n + 1]; var rr = new ulong[ps.Length];
        for (int i = 0; i <= n; i++) { for (int t = 0; t < ps.Length; t++) rr[t] = good[t].q[i]; outp[i] = Crt(rr, ps, mod, cof, ci); }
        primesUsed = ps.Length; return outp;
    }

    /// <summary>X / D = A^-1 K exactly (A square, invertible): modular solutions, rational reconstruction, then the exact check A X = D K.</summary>
    public static (BigInteger[,] X, BigInteger D) ExactSolve(BigInteger[,] A, BigInteger[,] K)
    {
        int n = A.GetLength(0), m = K.GetLength(1); var sols = new List<(ulong p, ulong[] x)>(); int next = 0;
        for (int want = 4; want <= 1024; want *= 2)
        {
            int take = want - sols.Count, b0 = next; var res = new ulong[take][];
            Parallel.For(0, take, Report.PO, t =>
            {
                ulong p = Primes[b0 + t]; int w = n + m; var a = new ulong[n * w];
                for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) a[i * w + j] = Of(A[i, j], p); for (int j = 0; j < m; j++) a[i * w + n + j] = Of(K[i, j], p); }
                if (Rref(a, n, w, n, p, out _).Length < n) return;
                var x = new ulong[n * m]; for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) x[i * m + j] = a[i * w + n + j]; res[t] = x;
            });
            for (int t = 0; t < take; t++) if (res[t] != null) sols.Add((Primes[b0 + t], res[t])); next += take;
            if (sols.Count < 2) continue;
            var ps = sols.Select(s => s.p).ToArray(); var (mod, cof, ci) = CrtSetup(ps); var bound = ISqrt(mod / 2);
            var num = new BigInteger[n, m]; var den = new BigInteger[n, m]; bool ok = true; BigInteger D = 1; var rr = new ulong[ps.Length];
            for (int i = 0; i < n && ok; i++) for (int j = 0; j < m && ok; j++)
                {
                    for (int t = 0; t < ps.Length; t++) rr[t] = sols[t].x[i * m + j];
                    var v = Crt(rr, ps, mod, cof, ci); if (!RatRec(v, mod, bound, out num[i, j], out den[i, j])) ok = false; else D = Lm(D, den[i, j]);
                }
            if (!ok) continue;
            var X = new BigInteger[n, m]; for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) X[i, j] = num[i, j] * (D / den[i, j]);
            int bad = 0;
            Parallel.For(0, n, Report.PO, i => { for (int j = 0; j < m; j++) { BigInteger s = 0; for (int k = 0; k < n; k++) if (!A[i, k].IsZero && !X[k, j].IsZero) s += A[i, k] * X[k, j]; if (s != D * K[i, j]) Interlocked.Increment(ref bad); } });
            if (bad == 0) return (X, D);
        }
        throw new InvalidOperationException("ExactSolve: no verified solution");
    }

    /// <summary>Exact rational kernel of an integer matrix (rows x cols): basis vectors n_b = Ni[b] / Sc[b] with n_b = 1 at
    /// the free column Free[b] and 0 at the other free columns; verified exactly (M Ni[b] = 0). The rank is then exact:
    /// at least the modular rank (a non-zero minor), at most cols minus the number of verified kernel vectors.</summary>
    public static (BigInteger[][] Ni, BigInteger[] Sc, int[] Free, int Rank) ExactKernel(long[,] M)
    {
        int rows = M.GetLength(0), cols = M.GetLength(1); var red = new List<(ulong p, ulong[] a, int[] piv)>(); int next = 0;
        for (int want = 3; want <= 768; want *= 2)
        {
            int take = want - red.Count, b0 = next; var res = new (ulong[] a, int[] piv)[take];
            Parallel.For(0, take, Report.PO, t =>
            {
                ulong p = Primes[b0 + t]; var a = new ulong[rows * cols]; for (int i = 0; i < rows; i++) for (int j = 0; j < cols; j++) a[i * cols + j] = Of(M[i, j], p);
                res[t] = (a, Rref(a, rows, cols, cols, p, out _));
            });
            next += take;
            for (int t = 0; t < take; t++)
            {
                if (red.Count > 0 && res[t].piv.Length < red[0].piv.Length) continue;                      // unlucky prime
                if (red.Count > 0 && res[t].piv.Length > red[0].piv.Length) red.Clear();
                if (red.Count > 0 && !res[t].piv.SequenceEqual(red[0].piv)) continue;
                red.Add((Primes[b0 + t], res[t].a, res[t].piv));
            }
            if (red.Count < 2) continue;
            var piv = red[0].piv; var isPiv = new bool[cols]; foreach (var c in piv) isPiv[c] = true; var free = Enumerable.Range(0, cols).Where(c => !isPiv[c]).ToArray();
            var ps = red.Select(s => s.p).ToArray(); var (mod, cof, ci) = CrtSetup(ps); var bound = ISqrt(mod / 2);
            var Ni = new BigInteger[free.Length][]; var Sc = new BigInteger[free.Length]; int fail = 0;
            Parallel.For(0, free.Length, Report.PO, b =>
            {
                int f = free[b]; var nu = new BigInteger[piv.Length]; var de = new BigInteger[piv.Length]; BigInteger d = 1; var rr = new ulong[ps.Length];
                for (int r = 0; r < piv.Length; r++)
                {
                    for (int t = 0; t < ps.Length; t++) { ulong v = red[t].a[r * cols + f]; rr[t] = v == 0 ? 0 : ps[t] - v; }
                    if (!RatRec(Crt(rr, ps, mod, cof, ci), mod, bound, out nu[r], out de[r])) { Interlocked.Increment(ref fail); return; }
                    d = Lm(d, de[r]);
                }
                var v2 = new BigInteger[cols]; v2[f] = d; for (int r = 0; r < piv.Length; r++) v2[piv[r]] = nu[r] * (d / de[r]);
                for (int i = 0; i < rows; i++) { BigInteger s = 0; for (int j = 0; j < cols; j++) if (M[i, j] != 0 && !v2[j].IsZero) s += M[i, j] * v2[j]; if (!s.IsZero) { Interlocked.Increment(ref fail); return; } }
                Ni[b] = v2; Sc[b] = d;
            });
            if (fail == 0) return (Ni, Sc, free, piv.Length);
        }
        throw new InvalidOperationException("ExactKernel: no verified kernel");
    }

    /// <summary>Exact rank by fraction-free elimination (cheap when the rank is small); every division is checked to be exact.</summary>
    public static int RankExact(BigInteger[,] src)
    {
        var m = (BigInteger[,])src.Clone(); int rows = m.GetLength(0), cols = m.GetLength(1), r = 0; BigInteger prev = 1;
        for (int c = 0; c < cols && r < rows; c++)
        {
            int s = -1; for (int i = r; i < rows; i++) if (!m[i, c].IsZero) { s = i; break; }
            if (s < 0) continue;
            if (s != r) for (int k = 0; k < cols; k++) (m[s, k], m[r, k]) = (m[r, k], m[s, k]);
            var pv = m[r, c]; int rr = r, cc = c; var pr = prev;
            Parallel.For(r + 1, rows, Report.PO, i =>
            {
                var f = m[i, cc];
                for (int k = cc + 1; k < cols; k++)
                {
                    if (f.IsZero && m[i, k].IsZero) continue;
                    var v = BigInteger.DivRem(pv * m[i, k] - f * m[rr, k], pr, out var rem); if (!rem.IsZero) throw new InvalidOperationException("fraction-free division not exact"); m[i, k] = v;
                }
                m[i, cc] = 0;
            });
            prev = pv; r++;
        }
        return r;
    }

    /// <summary>Inertia (positive, negative, null) of a symmetric rational matrix by exact congruence with 1x1 and hyperbolic 2x2 pivots.</summary>
    public static (int Pos, int Neg, int Zero) Inertia(Q[,] src)
    {
        int n = src.GetLength(0); var S = (Q[,])src.Clone(); var act = Enumerable.Range(0, n).ToList(); int pos = 0, neg = 0;
        while (act.Count > 0)
        {
            int p = act.FindIndex(i => !S[i, i].IsZero);
            if (p >= 0)
            {
                int pi = act[p]; var d = S[pi, pi]; if (d.Sign > 0) pos++; else neg++; act.RemoveAt(p);
                var col = act.Where(i => !S[i, pi].IsZero).ToArray(); var cv = col.Select(i => S[i, pi]).ToArray();
                Parallel.For(0, col.Length, Report.PO, x => { var f = cv[x] / d; for (int y = 0; y < col.Length; y++) S[col[x], col[y]] -= f * cv[y]; });
                continue;
            }
            (int, int)? pq = null;
            foreach (int i in act) { foreach (int k in act) if (i < k && !S[i, k].IsZero) { pq = (i, k); break; } if (pq != null) break; }
            if (pq == null) return (pos, neg, act.Count);
            var (i0, k0) = pq.Value; var b = S[i0, k0]; pos++; neg++; act.Remove(i0); act.Remove(k0);
            var idx = act.Where(i => !S[i, i0].IsZero || !S[i, k0].IsZero).ToArray(); var ci = idx.Select(i => S[i, i0]).ToArray(); var ck = idx.Select(i => S[i, k0]).ToArray();
            Parallel.For(0, idx.Length, Report.PO, x => { for (int y = 0; y < idx.Length; y++) S[idx[x], idx[y]] -= (ci[x] * ck[y] + ck[x] * ci[y]) / b; });
        }
        return (pos, neg, 0);
    }
}

/// <summary>Integer polynomials (ascending coefficients): exact division, exact greatest divisor (modular image for the
/// degree, exact division for the proof), squarefree part, Sturm counts, degree patterns modulo primes.</summary>
public static class ZP
{
    public static BigInteger[] Trim(BigInteger[] a) { int n = a.Length; while (n > 0 && a[n - 1].IsZero) n--; return n == a.Length ? a : a.Take(n).ToArray(); }
    public static int Deg(BigInteger[] a) => Trim(a).Length - 1;
    public static BigInteger[] Deriv(BigInteger[] a) => Trim(a.Skip(1).Select((c, i) => c * (i + 1)).ToArray());
    public static BigInteger[] Mul(BigInteger[] a, BigInteger[] b) { if (a.Length == 0 || b.Length == 0) return Array.Empty<BigInteger>(); var r = new BigInteger[a.Length + b.Length - 1]; for (int i = 0; i < a.Length; i++) if (!a[i].IsZero) for (int j = 0; j < b.Length; j++) r[i + j] += a[i] * b[j]; return r; }
    public static BigInteger[] Pow(BigInteger[] a, int e) { var r = new[] { BigInteger.One }; for (int i = 0; i < e; i++) r = Mul(r, a); return r; }
    public static BigInteger[] Scale(BigInteger[] a, BigInteger c) => a.Select(x => x * c).ToArray();
    public static bool Same(BigInteger[] a, BigInteger[] b) { a = Trim(a); b = Trim(b); return a.Length == b.Length && a.Zip(b).All(t => t.First == t.Second); }
    public static BigInteger Content(BigInteger[] a) { BigInteger g = 0; foreach (var x in a) g = Mp.Gd(g, x); return g; }
    public static BigInteger[] Primitive(BigInteger[] a) { a = Trim(a); if (a.Length == 0) return a; var g = Content(a); if (a[^1].Sign < 0) g = -g; return a.Select(x => x / g).ToArray(); }
    public static bool IsEven(BigInteger[] a) { for (int i = 1; i < a.Length; i += 2) if (!a[i].IsZero) return false; return true; }
    public static BigInteger[] Half(BigInteger[] a) => Trim(a.Where((_, i) => i % 2 == 0).ToArray());
    public static Q Eval(BigInteger[] a, Q x) { Q s = Q.Zero; for (int i = a.Length - 1; i >= 0; i--) s = s * x + new Q(a[i], 1); return s; }
    /// <summary>Sign of a(x) at a rational point without rational arithmetic.</summary>
    public static int SignAt(BigInteger[] a, Q x) { BigInteger acc = 0, dp = 1; for (int i = a.Length - 1; i >= 0; i--) { acc = acc * x.N + a[i] * dp; dp *= x.D; } return acc.Sign; }
    public static UPoly ToU(BigInteger[] a) => new(a.Select(x => new Q(x, 1)));
    /// <summary>a(c z) scaled to integers: sum a_i num^i den^(n-i) z^i.</summary>
    public static BigInteger[] Substitute(BigInteger[] a, BigInteger num, BigInteger den) { int n = a.Length - 1; return a.Select((c, i) => c * BigInteger.Pow(num, i) * BigInteger.Pow(den, n - i)).ToArray(); }

    /// <summary>Quotient a / g when g divides a over the integers, otherwise null.</summary>
    public static BigInteger[]? DivExact(BigInteger[] a, BigInteger[] g)
    {
        a = Trim(a); g = Trim(g); int da = a.Length - 1, dg = g.Length - 1; if (dg < 0) return null; if (da < dg) return da < 0 ? Array.Empty<BigInteger>() : null;
        var r = (BigInteger[])a.Clone(); var q = new BigInteger[da - dg + 1];
        for (int i = da - dg; i >= 0; i--)
        {
            var qi = BigInteger.DivRem(r[i + dg], g[dg], out var rem); if (!rem.IsZero) return null; q[i] = qi;
            if (!qi.IsZero) for (int j = 0; j <= dg; j++) r[i + j] -= qi * g[j];
        }
        return r.All(x => x.IsZero) ? q : null;
    }
    public static (int mult, BigInteger[] rest) DivideOut(BigInteger[] a, BigInteger[] g) { int e = 0; while (true) { var q = DivExact(a, g); if (q == null) return (e, a); a = q; e++; } }

    public static ulong[] Red(BigInteger[] a, ulong p) { var r = a.Select(x => Mp.Of(x, p)).ToArray(); int n = r.Length; while (n > 0 && r[n - 1] == 0) n--; return r.Take(n).ToArray(); }
    static ulong[] TrimM(ulong[] r) { int n = r.Length; while (n > 0 && r[n - 1] == 0) n--; return n == r.Length ? r : r.Take(n).ToArray(); }
    public static ulong[] RemM(ulong[] a, ulong[] b, ulong p)
    {
        var r = (ulong[])a.Clone(); int db = b.Length - 1; ulong inv = Mp.Inv(b[db], p);
        for (int d = r.Length - 1; d >= db; d--) { ulong f = r[d] * inv % p; if (f == 0) continue; ulong nf = p - f; for (int j = 0; j <= db; j++) r[d - db + j] = (r[d - db + j] + nf * b[j]) % p; }
        return TrimM(r.Take(Math.Min(r.Length, db)).ToArray());
    }
    public static ulong[] QuoM(ulong[] a, ulong[] b, ulong p)
    {
        var r = (ulong[])a.Clone(); int db = b.Length - 1; ulong inv = Mp.Inv(b[db], p); if (a.Length < b.Length) return Array.Empty<ulong>(); var q = new ulong[a.Length - db];
        for (int d = r.Length - 1; d >= db; d--) { ulong f = r[d] * inv % p; q[d - db] = f; if (f == 0) continue; ulong nf = p - f; for (int j = 0; j <= db; j++) r[d - db + j] = (r[d - db + j] + nf * b[j]) % p; }
        return q;
    }
    public static ulong[] MonicM(ulong[] a, ulong p) { if (a.Length == 0) return a; ulong inv = Mp.Inv(a[^1], p); return a.Select(x => x * inv % p).ToArray(); }
    public static ulong[] GcdM(ulong[] a, ulong[] b, ulong p) { while (b.Length > 0) { var r = RemM(a, b, p); a = b; b = r; } return MonicM(a, p); }
    public static ulong[] MulM(ulong[] a, ulong[] b, ulong p) { if (a.Length == 0 || b.Length == 0) return Array.Empty<ulong>(); var r = new ulong[a.Length + b.Length - 1]; for (int i = 0; i < a.Length; i++) for (int j = 0; j < b.Length; j++) r[i + j] = (r[i + j] + a[i] * b[j]) % p; return r; }
    /// <summary>Degree of the greatest divisor modulo one prime that divides neither leading coefficient: an upper bound for the degree over the rationals.</summary>
    public static int GcdDegreeBound(BigInteger[] a, BigInteger[] b, out ulong prime)
    {
        a = Trim(a); b = Trim(b); int best = int.MaxValue; prime = 0;
        for (int t = 0; t < 6; t++) { ulong p = Mp.Primes[40 + t]; if (Mp.Of(a[^1], p) == 0 || Mp.Of(b[^1], p) == 0) continue; int d = GcdM(Red(a, p), Red(b, p), p).Length - 1; if (d < best) { best = d; prime = p; } }
        return best;
    }

    /// <summary>Primitive greatest divisor of a and b, exact: its degree is the smallest degree of a modular image (upper
    /// bound for the true degree) and it divides both polynomials exactly (lower bound).</summary>
    public static BigInteger[] Gcd(BigInteger[] a, BigInteger[] b)
    {
        a = Trim(a); b = Trim(b); if (a.Length == 0) return Primitive(b); if (b.Length == 0) return Primitive(a);
        var imgs = new List<(ulong p, ulong[] g)>(); int next = 0, minDeg = int.MaxValue;
        for (int want = 4; want <= 1024; want *= 2)
        {
            while (imgs.Count < want && next < Mp.Primes.Length)
            {
                ulong p = Mp.Primes[next++]; if (Mp.Of(a[^1], p) == 0 || Mp.Of(b[^1], p) == 0) continue;
                var g = GcdM(Red(a, p), Red(b, p), p); int d = g.Length - 1;
                if (d > minDeg) continue; if (d < minDeg) { minDeg = d; imgs.Clear(); }
                imgs.Add((p, g));
            }
            if (minDeg == 0) return new[] { BigInteger.One };
            var ps = imgs.Select(s => s.p).ToArray(); var (mod, cof, ci) = Mp.CrtSetup(ps); var bound = Mp.ISqrt(mod / 2);
            var num = new BigInteger[minDeg + 1]; var den = new BigInteger[minDeg + 1]; BigInteger D = 1; bool ok = true; var rr = new ulong[ps.Length];
            for (int i = 0; i <= minDeg && ok; i++) { for (int t = 0; t < ps.Length; t++) rr[t] = imgs[t].g[i]; if (!Mp.RatRec(Mp.Crt(rr, ps, mod, cof, ci), mod, bound, out num[i], out den[i])) ok = false; else D = Mp.Lm(D, den[i]); }
            if (!ok) continue;
            var cand = Primitive(num.Select((x, i) => x * (D / den[i])).ToArray());
            if (DivExact(a, cand) != null && DivExact(b, cand) != null) return cand;
        }
        throw new InvalidOperationException("ZP.Gcd: no verified divisor");
    }
    public static BigInteger[] SqfPart(BigInteger[] a) { a = Primitive(a); if (a.Length <= 2) return a; var g = Gcd(a, Deriv(a)); return g.Length <= 1 ? a : Primitive(DivExact(a, g)!); }

    /// <summary>Exact counts of distinct real roots of a squarefree polynomial with non-zero constant term: (negative, positive).</summary>
    public static (int Neg, int Pos) RealRoots(BigInteger[] sqf) { if (sqf.Length <= 1) return (0, 0); var st = new UPoly.Sturm(ToU(sqf)); return (st.CountBelow(Q.Zero), st.CountAbove(Q.Zero)); }
    public static int RealRootsIn(BigInteger[] sqf, Q lo, Q hi) { if (SignAt(sqf, lo) == 0 || SignAt(sqf, hi) == 0) throw new InvalidOperationException("window end is a root"); return new UPoly.Sturm(ToU(sqf)).Count(lo, hi); }

    // ---- degree patterns modulo a prime (distinct-degree factorisation)
    static ulong[] PowXM(ulong[] basePoly, ulong e, ulong[] f, ulong p) { ulong[] r = { 1 }; var b = RemM(basePoly, f, p); while (e > 0) { if ((e & 1) == 1) r = RemM(MulM(r, b, p), f, p); b = RemM(MulM(b, b, p), f, p); e >>= 1; } return r; }
    /// <summary>Degrees of the irreducible factors modulo p together with the product of those of each degree; null when p divides the leading coefficient or the image is not squarefree.</summary>
    public static (List<int> degs, Dictionary<int, ulong[]> prod)? Pattern(BigInteger[] f, ulong p)
    {
        f = Trim(f); if (Mp.Of(f[^1], p) == 0) return null; var fm = MonicM(Red(f, p), p); var dfm = TrimM(fm.Skip(1).Select((c, i) => c * (ulong)(i + 1) % p).ToArray());
        if (dfm.Length == 0 || GcdM(fm, dfm, p).Length > 1) return null;
        var degs = new List<int>(); var prod = new Dictionary<int, ulong[]>(); var g = fm; ulong[] h = { 0, 1 };
        for (int d = 1; 2 * d <= g.Length - 1; d++)
        {
            h = PowXM(h, p, fm, p); var hx = (ulong[])RemM(h, g, p).Clone(); if (hx.Length < 2) Array.Resize(ref hx, 2); hx[1] = (hx[1] + p - 1) % p; hx = TrimM(hx);
            var t = hx.Length == 0 ? g : GcdM(g, hx, p);
            if (t.Length > 1) { for (int k = 0; k < (t.Length - 1) / d; k++) degs.Add(d); prod[d] = t; g = MonicM(QuoM(g, t, p), p); }
        }
        if (g.Length > 1) { degs.Add(g.Length - 1); prod[g.Length - 1] = g; }
        return (degs, prod);
    }
    static HashSet<int> SubsetSums(List<int> d) { var s = new HashSet<int> { 0 }; foreach (var x in d) foreach (var y in s.ToArray()) s.Add(x + y); return s; }
    /// <summary>Certificate that f has no factor of any degree in 1..maxDeg over the rationals: for each such degree a prime
    /// whose degree pattern has no sub-collection of that total degree. Returns null when no certificate was found.</summary>
    public static string? NoFactorUpTo(BigInteger[] f, int maxDeg)
    {
        var open = new HashSet<int>(Enumerable.Range(1, maxDeg)); var cert = new List<string>();
        for (int t = 100; t < 400 && open.Count > 0; t++)
        {
            ulong p = Mp.Primes[t]; var pat = Pattern(f, p); if (pat == null) continue; var sums = SubsetSums(pat.Value.degs); var closed = open.Where(d => !sums.Contains(d)).ToArray();
            if (closed.Length > 0) { cert.Add($"p = {p}: degrees ({string.Join(",", pat.Value.degs.OrderBy(x => x))}) exclude a factor of degree {string.Join(",", closed)}"); foreach (var d in closed) open.Remove(d); }
        }
        return open.Count == 0 ? string.Join("; ", cert) : null;
    }
    /// <summary>Tries to find a factor of degree d of the squarefree primitive f over the integers: primes at which exactly one
    /// irreducible factor of degree d appears, Chinese remaindering of three to six such images, exact division as the proof.</summary>
    public static BigInteger[]? TryDegree(BigInteger[] f, int d)
    {
        f = Primitive(f); var found = new List<(ulong p, ulong[] g)>();
        for (int t = 400; t < 1150 && found.Count < 8; t++)
        {
            ulong p = Mp.Primes[t]; var pat = Pattern(f, p); if (pat == null) continue;
            if (pat.Value.degs.Count(x => x == d) != 1) continue; found.Add((p, pat.Value.prod[d]));
        }
        var lc = f[^1];
        for (int k = 3; k <= 6; k++)
            for (int mask = 0; mask < (1 << found.Count); mask++)
            {
                if (System.Numerics.BitOperations.PopCount((uint)mask) != k) continue;
                var sel = Enumerable.Range(0, found.Count).Where(x => ((mask >> x) & 1) == 1).Select(x => found[x]).ToArray(); var ps = sel.Select(x => x.p).ToArray(); var (mod, cof, ci) = Mp.CrtSetup(ps); var cand = new BigInteger[d + 1]; var rr = new ulong[k];
                for (int i = 0; i <= d; i++) { for (int t = 0; t < k; t++) rr[t] = (i < sel[t].g.Length ? sel[t].g[i] : 0) * Mp.Of(lc, ps[t]) % ps[t]; cand[i] = Mp.Crt(rr, ps, mod, cof, ci); }
                cand = Primitive(cand); if (cand.Length - 1 == d && DivExact(f, cand) != null) return cand;
            }
        return null;
    }
    /// <summary>Factors of a squarefree integer polynomial of small degree, each with an irreducibility certificate (null when none was found).</summary>
    public static List<(BigInteger[] f, string? cert)> Factor(BigInteger[] f)
    {
        f = Primitive(f); int d = f.Length - 1; var res = new List<(BigInteger[], string?)>();
        if (d <= 1) { res.Add((f, "linear")); return res; }
        var cert = NoFactorUpTo(f, d / 2); if (cert != null) { res.Add((f, cert)); return res; }
        for (int dd = 1; dd <= d / 2; dd++) { var g = TryDegree(f, dd); if (g != null) { res.AddRange(Factor(g)); res.AddRange(Factor(Primitive(DivExact(f, g)!))); return res; } }
        res.Add((f, null)); return res;
    }
}
