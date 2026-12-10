using System.Numerics;
using Phase633;

namespace Phase656;

/// <summary>Gaussian integer with arbitrary precision.</summary>
public readonly struct Gz
{
    public readonly BigInteger Re, Im;
    public Gz(BigInteger re, BigInteger im) { Re = re; Im = im; }
    public static readonly Gz Zero = new(0, 0);
    public static readonly Gz One = new(1, 0);
    public static readonly Gz I = new(0, 1);
    public bool IsZero => Re.IsZero && Im.IsZero;
    public static Gz operator +(Gz a, Gz b) => new(a.Re + b.Re, a.Im + b.Im);
    public static Gz operator -(Gz a, Gz b) => new(a.Re - b.Re, a.Im - b.Im);
    public static Gz operator -(Gz a) => new(-a.Re, -a.Im);
    public static Gz operator *(Gz a, Gz b) => new(a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re);
    public static Gz operator *(BigInteger k, Gz a) => new(k * a.Re, k * a.Im);
    public Gz Conj() => new(Re, -Im);
    public BigInteger Norm() => Re * Re + Im * Im;
    public override string ToString() => Im.IsZero ? Re.ToString() : $"({Re}{(Im.Sign >= 0 ? "+" : "")}{Im}i)";
}

/// <summary>Exact linear algebra over the Gaussian rationals, done fraction-free on Gaussian integers.</summary>
public static class Lin
{
    private static void Normalise(Gz[] row)
    {
        BigInteger g = BigInteger.Zero;
        foreach (var x in row)
        {
            if (!x.Re.IsZero) g = BigInteger.GreatestCommonDivisor(g, x.Re);
            if (!x.Im.IsZero) g = BigInteger.GreatestCommonDivisor(g, x.Im);
            if (g.IsOne) return;
        }
        if (g.IsZero || g.IsOne) return;
        for (int j = 0; j < row.Length; j++) if (!row[j].IsZero) row[j] = new Gz(row[j].Re / g, row[j].Im / g);
    }

    /// <summary>Gauss-Jordan in place (rows are rescaled by non-zero Gaussian integers only). Returns the pivot columns.</summary>
    public static List<int> Reduce(Gz[][] a, int cols)
    {
        var piv = new List<int>();
        int r = 0, rows = a.Length;
        for (int c = 0; c < cols && r < rows; c++)
        {
            int p = -1;
            for (int i = r; i < rows; i++) if (!a[i][c].IsZero) { p = i; break; }
            if (p < 0) continue;
            (a[r], a[p]) = (a[p], a[r]);
            Normalise(a[r]);
            var pr = a[r];
            var pv = pr[c];
            var nz = new List<int>();
            for (int j = 0; j < cols; j++) if (!pr[j].IsZero) nz.Add(j);
            for (int i = 0; i < rows; i++)
            {
                if (i == r) continue;
                var f = a[i][c];
                if (f.IsZero) continue;
                var row = a[i];
                for (int j = 0; j < cols; j++) if (!row[j].IsZero) row[j] = pv * row[j];
                foreach (int j in nz) row[j] = row[j] - f * pr[j];
                Normalise(row);
            }
            piv.Add(c); r++;
        }
        return piv;
    }

    public static int Rank(Gz[][] rows, int cols)
    {
        if (rows.Length == 0) return 0;
        var a = rows.Select(x => (Gz[])x.Clone()).ToArray();
        return Reduce(a, cols).Count;
    }

    /// <summary>Rank and a basis of the null space {v : rows . v = 0}, with Gaussian-integer entries.</summary>
    public static (int Rank, List<Gz[]> Null) Solve(Gz[][] rows, int cols)
    {
        var a = rows.Select(x => (Gz[])x.Clone()).ToArray();
        var piv = Reduce(a, cols);
        var isPiv = new bool[cols];
        foreach (int c in piv) isPiv[c] = true;
        var basis = new List<Gz[]>();
        for (int f = 0; f < cols; f++)
        {
            if (isPiv[f]) continue;
            BigInteger l = BigInteger.One;
            for (int i = 0; i < piv.Count; i++)
            {
                if (a[i][f].IsZero) continue;
                var n = a[i][piv[i]].Norm();
                l = l * n / BigInteger.GreatestCommonDivisor(l, n);
            }
            var v = new Gz[cols];
            v[f] = new Gz(l, 0);
            for (int i = 0; i < piv.Count; i++)
            {
                if (a[i][f].IsZero) continue;
                var pv = a[i][piv[i]];
                v[piv[i]] = -((l / pv.Norm()) * (a[i][f] * pv.Conj()));
            }
            Normalise(v);
            basis.Add(v);
        }
        return (piv.Count, basis);
    }

    public static Gz[] Apply(Gz[,] m, Gz[] v)
    {
        int n = m.GetLength(0), c = m.GetLength(1);
        var r = new Gz[n];
        for (int i = 0; i < n; i++)
        {
            Gz s = Gz.Zero;
            for (int j = 0; j < c; j++) if (!m[i, j].IsZero && !v[j].IsZero) s += m[i, j] * v[j];
            r[i] = s;
        }
        return r;
    }

    public static Gz[][] Rows(Gz[,] m)
    {
        int n = m.GetLength(0), c = m.GetLength(1);
        var r = new Gz[n][];
        for (int i = 0; i < n; i++) { r[i] = new Gz[c]; for (int j = 0; j < c; j++) r[i][j] = m[i, j]; }
        return r;
    }

    /// <summary>Sub-basis of `basis` spanning {v in span : (x - mu) v = 0}; x must preserve the span.</summary>
    public static List<Gz[]> Eigen(List<Gz[]> basis, Gz[,] x, Gz[,] gram, Gz mu)
    {
        int k = basis.Count;
        if (k == 0) return basis;
        int n = basis[0].Length;
        // columns: (x - mu gram) b_l ; unknown coefficient vector c of length k
        var img = basis.Select(b => { var y = Apply(x, b); var gb = Apply(gram, b); for (int i = 0; i < n; i++) y[i] -= mu * gb[i]; return y; }).ToArray();
        var rows = new Gz[n][];
        for (int i = 0; i < n; i++) { rows[i] = new Gz[k]; for (int l = 0; l < k; l++) rows[i][l] = img[l][i]; }
        var (_, nul) = Solve(rows, k);
        var res = new List<Gz[]>();
        foreach (var c in nul)
        {
            var v = new Gz[n];
            for (int l = 0; l < k; l++) if (!c[l].IsZero) for (int i = 0; i < n; i++) if (!basis[l][i].IsZero) v[i] += c[l] * basis[l][i];
            res.Add(v);
        }
        return res;
    }

    /// <summary>Inertia of the Hermitian form v^dagger S w restricted to span(basis).</summary>
    public static (int Pos, int Neg, int Zero) HermitianInertia(List<Gz[]> basis, Gz[,] s)
    {
        int k = basis.Count;
        if (k == 0) return (0, 0, 0);
        var sb = basis.Select(b => Apply(s, b)).ToArray();
        var g = Mx.Zero(2 * k);
        for (int x = 0; x < k; x++)
            for (int y = 0; y < k; y++)
            {
                Gz t = Gz.Zero;
                for (int i = 0; i < basis[x].Length; i++) if (!basis[x][i].IsZero && !sb[y][i].IsZero) t += basis[x][i].Conj() * sb[y][i];
                // complex h = a + i b  ->  real symmetric [[a, -b], [b, a]]
                g[x, y] = Fr.Of(t.Re, 1); g[k + x, k + y] = Fr.Of(t.Re, 1);
                g[k + x, y] = Fr.Of(t.Im, 1); g[x, k + y] = Fr.Of(-t.Im, 1);
            }
        for (int x = 0; x < 2 * k; x++) for (int y = 0; y < 2 * k; y++) if (g[x, y] != g[y, x]) throw new InvalidOperationException("form is not Hermitian");
        var (p, n, z) = Mx.Inertia(g);
        if (p % 2 != 0 || n % 2 != 0 || z % 2 != 0) throw new InvalidOperationException("odd inertia of a doubled form");
        return (p / 2, n / 2, z / 2);
    }
}

/// <summary>Determinant polynomials det(E S + M) with Gaussian-integer S, M: evaluation in F_p[i], interpolation, CRT against a Hadamard-type bound.</summary>
public static class DetPoly
{
    // primes congruent to 3 mod 4 just below 2^31 (so that F_p[i] is a field and products fit in 64 bits)
    private static readonly long[] Primes = MakePrimes(40);

    private static long[] MakePrimes(int count)
    {
        var l = new List<long>();
        for (long c = (1L << 31) - 1; l.Count < count; c -= 2)
        {
            if (c % 4 != 3) continue;
            bool prime = true;
            for (long d = 3; d * d <= c; d += 2) if (c % d == 0) { prime = false; break; }
            if (prime) l.Add(c);
        }
        return l.ToArray();
    }

    private static long Inv(long a, long p)
    {
        long r = 1, b = ((a % p) + p) % p, e = p - 2;
        while (e > 0) { if ((e & 1) == 1) r = r * b % p; b = b * b % p; e >>= 1; }
        return r;
    }

    private static long Mod(BigInteger x, long p) { long r = (long)(x % p); return r < 0 ? r + p : r; }

    private static (long, long) DetMod(long[,] re, long[,] im, int n, long p)
    {
        long dr = 1, di = 0;
        for (int c = 0; c < n; c++)
        {
            int piv = -1;
            for (int i = c; i < n; i++) if (re[i, c] != 0 || im[i, c] != 0) { piv = i; break; }
            if (piv < 0) return (0, 0);
            if (piv != c)
            {
                for (int j = c; j < n; j++) { (re[c, j], re[piv, j]) = (re[piv, j], re[c, j]); (im[c, j], im[piv, j]) = (im[piv, j], im[c, j]); }
                dr = (p - dr) % p; di = (p - di) % p;
            }
            long a = re[c, c], b = im[c, c];
            long ndr = (dr * a % p - di * b % p + p) % p, ndi = (dr * b % p + di * a % p) % p;
            dr = ndr; di = ndi;
            long nrmInv = Inv((a * a % p + b * b % p) % p, p);
            long ia = a * nrmInv % p, ib = (p - b) % p * nrmInv % p;
            for (int i = c + 1; i < n; i++)
            {
                long x = re[i, c], y = im[i, c];
                if (x == 0 && y == 0) continue;
                long fr = (x * ia % p - y * ib % p + p) % p, fi = (x * ib % p + y * ia % p) % p;
                for (int j = c + 1; j < n; j++)
                {
                    long u = re[c, j], v = im[c, j];
                    if (u == 0 && v == 0) continue;
                    re[i, j] = (re[i, j] - (fr * u % p - fi * v % p) % p + 2 * p) % p;
                    im[i, j] = (im[i, j] - (fr * v % p + fi * u % p) % p + 2 * p) % p;
                }
            }
        }
        return (dr, di);
    }

    /// <summary>Coefficients (ascending, real and imaginary parts) of det(E s + m).</summary>
    public static (BigInteger[] Re, BigInteger[] Im) Compute(Gz[,] s, Gz[,] m)
    {
        int n = s.GetLength(0);
        if (n == 0) return (new[] { BigInteger.One }, new[] { BigInteger.Zero });
        // bound on every coefficient: max over |E| = 1 of |det| <= prod_i sum_j (|s_ij| + |m_ij|), with |z| <= |Re| + |Im|
        BigInteger bound = BigInteger.One;
        for (int i = 0; i < n; i++)
        {
            BigInteger rs = BigInteger.Zero;
            for (int j = 0; j < n; j++) rs += BigInteger.Abs(s[i, j].Re) + BigInteger.Abs(s[i, j].Im) + BigInteger.Abs(m[i, j].Re) + BigInteger.Abs(m[i, j].Im);
            bound *= BigInteger.Max(rs, 1);
        }
        bound = 2 * bound + 1;
        BigInteger modulus = BigInteger.One;
        var cre = new BigInteger[n + 1]; var cim = new BigInteger[n + 1];
        int used = 0;
        while (modulus <= bound)
        {
            if (used >= Primes.Length) throw new InvalidOperationException("not enough primes");
            long p = Primes[used++];
            var sr = new long[n, n]; var si = new long[n, n]; var mr = new long[n, n]; var mi = new long[n, n];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { sr[i, j] = Mod(s[i, j].Re, p); si[i, j] = Mod(s[i, j].Im, p); mr[i, j] = Mod(m[i, j].Re, p); mi[i, j] = Mod(m[i, j].Im, p); }
            var vr = new long[n + 1]; var vi = new long[n + 1];
            var wr = new long[n, n]; var wi = new long[n, n];
            for (int e = 0; e <= n; e++)
            {
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { wr[i, j] = (e * sr[i, j] + mr[i, j]) % p; wi[i, j] = (e * si[i, j] + mi[i, j]) % p; }
                (vr[e], vi[e]) = DetMod(wr, wi, n, p);
            }
            var pr = Interpolate(vr, p); var pi = Interpolate(vi, p);
            // CRT
            long mInv = Inv(Mod(modulus, p), p);
            for (int k = 0; k <= n; k++)
            {
                long tr = (pr[k] - Mod(cre[k], p) + p) % p * mInv % p; cre[k] += modulus * tr;
                long ti = (pi[k] - Mod(cim[k], p) + p) % p * mInv % p; cim[k] += modulus * ti;
            }
            modulus *= p;
        }
        for (int k = 0; k <= n; k++)
        {
            if (cre[k] > modulus / 2) cre[k] -= modulus;
            if (cim[k] > modulus / 2) cim[k] -= modulus;
        }
        return (cre, cim);
    }

    /// <summary>Newton interpolation through the points (0, v0), (1, v1), ... modulo p; ascending coefficients.</summary>
    private static long[] Interpolate(long[] v, long p)
    {
        int n = v.Length;
        var dd = (long[])v.Clone();
        for (int k = 1; k < n; k++)
        {
            long inv = Inv(k, p);
            for (int i = n - 1; i >= k; i--) dd[i] = (dd[i] - dd[i - 1] + p) % p * inv % p;
        }
        // p(x) = sum_k dd[k] x (x-1) ... (x-k+1)
        var res = new long[n];
        var basis = new long[n]; basis[0] = 1; int deg = 0;
        for (int k = 0; k < n; k++)
        {
            for (int i = 0; i <= deg; i++) res[i] = (res[i] + dd[k] * basis[i]) % p;
            if (k == n - 1) break;
            // basis *= (x - k)
            for (int i = deg + 1; i >= 0; i--)
            {
                long hi = i > 0 ? basis[i - 1] : 0;
                long lo = i <= deg ? basis[i] : 0;
                basis[i] = (hi - lo * k % p + p) % p;
            }
            deg++;
        }
        return res;
    }
}

/// <summary>Univariate polynomials over the rationals (ascending coefficients, no trailing zero leading term).</summary>
public sealed class Poly
{
    public readonly Fr[] C;
    public Poly(IEnumerable<Fr> c)
    {
        var l = c.ToList();
        while (l.Count > 0 && l[^1].IsZero) l.RemoveAt(l.Count - 1);
        C = l.ToArray();
    }
    public static Poly FromInts(IEnumerable<BigInteger> c) => new(c.Select(x => Fr.Of(x, 1)));
    public static readonly Poly One = new(new[] { Fr.One });
    public int Deg => C.Length - 1;
    public bool IsZero => C.Length == 0;
    public Fr Lead => C[^1];

    public Poly Monic() { if (IsZero) return this; var l = Lead; return new Poly(C.Select(x => x / l)); }

    public static Poly operator *(Poly a, Poly b)
    {
        if (a.IsZero || b.IsZero) return new Poly(Array.Empty<Fr>());
        var r = new Fr[a.Deg + b.Deg + 1];
        for (int i = 0; i < r.Length; i++) r[i] = Fr.Zero;
        for (int i = 0; i <= a.Deg; i++) if (!a.C[i].IsZero) for (int j = 0; j <= b.Deg; j++) r[i + j] += a.C[i] * b.C[j];
        return new Poly(r);
    }

    public static (Poly Q, Poly R) DivRem(Poly a, Poly b)
    {
        if (b.IsZero) throw new DivideByZeroException();
        var r = a.C.ToList();
        var q = new Fr[Math.Max(a.Deg - b.Deg + 1, 0)];
        for (int i = 0; i < q.Length; i++) q[i] = Fr.Zero;
        for (int d = a.Deg; d >= b.Deg; d--)
        {
            var f = r[d] / b.Lead;
            if (f.IsZero) continue;
            q[d - b.Deg] = f;
            for (int j = 0; j <= b.Deg; j++) r[d - b.Deg + j] -= f * b.C[j];
        }
        return (new Poly(q), new Poly(r.Take(Math.Max(b.Deg, 0))));
    }

    public static Poly Gcd(Poly a, Poly b)
    {
        while (!b.IsZero) { var (_, r) = DivRem(a, b); a = b; b = r.Monic(); }
        return a.Monic();
    }

    public Poly Derivative() => new(C.Skip(1).Select((x, i) => x * Fr.Of(i + 1, 1)));

    public Poly SquareFree() { if (Deg <= 0) return Monic(); var g = Gcd(this, Derivative()); return DivRem(this, g).Q.Monic(); }

    public Fr Eval(Fr x) { Fr s = Fr.Zero; for (int i = Deg; i >= 0; i--) s = s * x + C[i]; return s; }

    /// <summary>Multiplicity of the root x.</summary>
    public int Multiplicity(Fr x)
    {
        int m = 0; var p = this; var lin = new Poly(new[] { -x, Fr.One });
        while (!p.IsZero && p.Eval(x).IsZero) { p = DivRem(p, lin).Q; m++; }
        return m;
    }

    /// <summary>Removes the factor E^k; returns k.</summary>
    public (int K, Poly Stripped) StripZeroRoot()
    {
        int k = 0;
        while (k < C.Length && C[k].IsZero) k++;
        return (k, new Poly(C.Skip(k)));
    }

    private static int SignChanges(List<Poly> seq, Fr x)
    {
        int ch = 0, last = 0;
        foreach (var p in seq) { int s = p.Eval(x).Sign; if (s == 0) continue; if (last != 0 && s != last) ch++; last = s; }
        return ch;
    }

    private static int SignChangesAtInfinity(List<Poly> seq, bool plus)
    {
        int ch = 0, last = 0;
        foreach (var p in seq)
        {
            if (p.IsZero) continue;
            int s = p.Lead.Sign * (plus || p.Deg % 2 == 0 ? 1 : -1);
            if (last != 0 && s != last) ch++;
            last = s;
        }
        return ch;
    }

    private List<Poly> Sturm()
    {
        var seq = new List<Poly> { this, Derivative() };
        while (!seq[^1].IsZero && seq[^1].Deg > 0)
        {
            var (_, r) = DivRem(seq[^2], seq[^1]);
            if (r.IsZero) break;
            seq.Add(new Poly(r.C.Select(x => -x)));
        }
        return seq;
    }

    /// <summary>Number of distinct real roots (the polynomial must be square-free).</summary>
    public int RealRootCount() { if (Deg <= 0) return 0; var s = Sturm(); return SignChangesAtInfinity(s, false) - SignChangesAtInfinity(s, true); }

    /// <summary>Isolating intervals (a, b] of the real roots of a square-free polynomial, refined to the given width.</summary>
    public List<(Fr Lo, Fr Hi)> IsolateRealRoots(Fr width)
    {
        var res = new List<(Fr, Fr)>();
        if (Deg <= 0) return res;
        var s = Sturm();
        // Cauchy bound
        Fr bnd = Fr.One;
        foreach (var c in C.Take(Deg)) { var q = c / Lead; if (q.Sign < 0) q = -q; if ((q - bnd).Sign > 0) bnd = q; }
        bnd = bnd + Fr.One;
        var stack = new Stack<(Fr, Fr)>();
        stack.Push((-bnd, bnd));
        while (stack.Count > 0)
        {
            var (lo, hi) = stack.Pop();
            int n = SignChanges(s, lo) - SignChanges(s, hi);
            if (n == 0) continue;
            if (n == 1 && ((hi - lo) - width).Sign <= 0) { res.Add((lo, hi)); continue; }
            var mid = (lo + hi) / Fr.Of(2, 1);
            stack.Push((mid, hi)); stack.Push((lo, mid));
        }
        res.Sort((a, b) => (a.Item1 - b.Item1).Sign);
        return res;
    }

    /// <summary>Simplest rational in the closed interval [lo, hi] (Stern-Brocot).</summary>
    public static Fr Simplest(Fr lo, Fr hi)
    {
        if (lo.Sign <= 0 && hi.Sign >= 0) return Fr.Zero;
        if (hi.Sign < 0) return -Simplest(-hi, -lo);
        var fl = BigInteger.Divide(lo.N, lo.D);
        if (Fr.Of(fl, 1) == lo) return lo;
        if ((Fr.Of(fl + 1, 1) - hi).Sign <= 0) return Fr.Of(fl + 1, 1);
        var a = lo - Fr.Of(fl, 1); var b = hi - Fr.Of(fl, 1);
        return Fr.Of(fl, 1) + Fr.One / Simplest(Fr.One / b, Fr.One / a);
    }

    public override string ToString()
    {
        if (IsZero) return "0";
        var parts = new List<string>();
        for (int i = Deg; i >= 0; i--) if (!C[i].IsZero) parts.Add(i == 0 ? $"({C[i]})" : i == 1 ? $"({C[i]}) E" : $"({C[i]}) E^{i}");
        return string.Join(" + ", parts);
    }
}
