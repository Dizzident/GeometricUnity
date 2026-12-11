using System.Numerics;
using P665;
using P666;

namespace P667;

/// <summary>Arithmetic modulo a prime below 2^31 with Barrett reduction, and dense elimination.</summary>
public sealed class Fp
{
    public const ulong P1 = 2147483647UL, P2 = 2147483629UL;
    public readonly ulong P; readonly ulong _m;
    public Fp(ulong p) { P = p; _m = ulong.MaxValue / p; }
    public ulong Red(ulong x) { ulong q = Math.BigMul(x, _m, out _); ulong r = x - q * P; while (r >= P) r -= P; return r; }
    public ulong Mul(ulong a, ulong b) => Red(a * b);
    public ulong Pow(ulong b, ulong e) { ulong r = 1; b = Red(b); while (e > 0) { if ((e & 1) == 1) r = Mul(r, b); b = Mul(b, b); e >>= 1; } return r; }
    public ulong Inv(ulong a) => Pow(a, P - 2);
    public ulong Of(long v) { long r = v % (long)P; if (r < 0) r += (long)P; return (ulong)r; }
    public ulong Of(BigInteger v) { var r = (long)(v % P); if (r < 0) r += (long)P; return (ulong)r; }
    public ulong Of(Q q) => Mul(Of(q.N), Inv(Of(q.D)));
    public ulong Neg(ulong a) => a == 0 ? 0 : P - a;

    /// <summary>Forward elimination; returns the rank; the matrix is destroyed.</summary>
    public int Rank(ulong[][] a, int nc)
    {
        int nr = a.Length, r = 0;
        for (int c = 0; c < nc && r < nr; c++)
        {
            int pi = -1; for (int i = r; i < nr; i++) if (a[i][c] != 0) { pi = i; break; }
            if (pi < 0) continue;
            (a[r], a[pi]) = (a[pi], a[r]);
            var ar = a[r]; ulong inv = Inv(ar[c]);
            for (int i = r + 1; i < nr; i++)
            {
                var ai = a[i]; if (ai[c] == 0) continue;
                ulong f = Neg(Mul(ai[c], inv));
                for (int t = c; t < nc; t++) ai[t] = Red(ai[t] + f * ar[t]);
            }
            r++;
        }
        return r;
    }
    /// <summary>Determinant of a square matrix (destroyed).</summary>
    public ulong Det(ulong[][] a)
    {
        int n = a.Length; ulong det = 1;
        for (int c = 0; c < n; c++)
        {
            int pi = -1; for (int i = c; i < n; i++) if (a[i][c] != 0) { pi = i; break; }
            if (pi < 0) return 0;
            if (pi != c) { (a[c], a[pi]) = (a[pi], a[c]); det = Neg(det); }
            var ac = a[c]; det = Mul(det, ac[c]); ulong inv = Inv(ac[c]);
            for (int i = c + 1; i < n; i++)
            {
                var ai = a[i]; if (ai[c] == 0) continue;
                ulong f = Neg(Mul(ai[c], inv));
                for (int t = c + 1; t < n; t++) ai[t] = Red(ai[t] + f * ac[t]);
            }
        }
        return det;
    }
    /// <summary>Reduced row echelon form; returns the pivot columns; a is replaced by the reduced non-zero rows.</summary>
    public int[] Rref(ref ulong[][] a, int nc)
    {
        int nr = a.Length, r = 0; var piv = new List<int>();
        for (int c = 0; c < nc && r < nr; c++)
        {
            int pi = -1; for (int i = r; i < nr; i++) if (a[i][c] != 0) { pi = i; break; }
            if (pi < 0) continue;
            (a[r], a[pi]) = (a[pi], a[r]);
            var ar = a[r]; ulong inv = Inv(ar[c]);
            for (int t = c; t < nc; t++) ar[t] = Mul(ar[t], inv);
            for (int i = 0; i < nr; i++)
            {
                if (i == r) continue;
                var ai = a[i]; if (ai[c] == 0) continue;
                ulong f = Neg(ai[c]);
                for (int t = c; t < nc; t++) ai[t] = Red(ai[t] + f * ar[t]);
            }
            piv.Add(c); r++;
        }
        a = a.Take(r).ToArray();
        return piv.ToArray();
    }
    /// <summary>Kernel basis (rows) with unit free part of the matrix a (destroyed), and its pivot columns.</summary>
    public (ulong[][] Z, int[] Piv) Nullspace(ulong[][] a, int nc)
    {
        var piv = Rref(ref a, nc); var isPiv = new bool[nc]; foreach (int c in piv) isPiv[c] = true;
        var z = new List<ulong[]>();
        for (int f = 0; f < nc; f++)
        {
            if (isPiv[f]) continue;
            var v = new ulong[nc]; v[f] = 1;
            for (int i = 0; i < piv.Length; i++) v[piv[i]] = Neg(a[i][f]);
            z.Add(v);
        }
        return (z.ToArray(), piv);
    }
    public ulong[][] MatMul(ulong[][] a, ulong[][] b, int bc)
    {
        int n = a.Length; var res = new ulong[n][];
        for (int i = 0; i < n; i++)
        {
            var acc = new ulong[bc]; var ai = a[i];
            for (int k = 0; k < ai.Length; k++) { ulong f = ai[k]; if (f == 0) continue; var bk = b[k]; for (int t = 0; t < bc; t++) acc[t] = Red(acc[t] + f * bk[t]); }
            res[i] = acc;
        }
        return res;
    }
    public static ulong[][] Transpose(ulong[][] a, int nc)
    {
        var t = new ulong[nc][]; for (int j = 0; j < nc; j++) { t[j] = new ulong[a.Length]; for (int i = 0; i < a.Length; i++) t[j][i] = a[i][j]; }
        return t;
    }
}

public static class ExactKernel
{
    /// <summary>Exact right kernel {x : M x = 0} of an integer matrix: nullspace modulo a prime, rational reconstruction,
    /// exact verification of every vector; the dimension is cross-checked against a second prime. The returned vectors
    /// are primitive integer vectors with unit-free-part structure (hence linearly independent). The exact rank of M is
    /// then (columns - returned count): the modular rank is a lower bound for the rank, the verified kernel an upper one.</summary>
    public static List<BigInteger[]>? Kernel(long[,] m, out int rankModP, out string status)
    {
        int nr = m.GetLength(0), nc = m.GetLength(1); rankModP = 0;
        if (nc == 0) { status = "ok"; return new(); }
        var f1 = new Fp(Fp.P1); var f2 = new Fp(Fp.P2);
        ulong[][] Res(Fp f) { var a = new ulong[nr][]; for (int i = 0; i < nr; i++) { a[i] = new ulong[nc]; for (int j = 0; j < nc; j++) a[i][j] = f.Of(m[i, j]); } return a; }
        var (z1, piv1) = f1.Nullspace(Res(f1), nc);
        int r2 = f2.Rank(Res(f2), nc);
        rankModP = piv1.Length;
        if (r2 != piv1.Length) { status = "rank differs between the two primes"; return null; }
        var res = new List<BigInteger[]>();
        foreach (var v in z1)
        {
            var x = new Q[nc]; BigInteger den = BigInteger.One;
            for (int j = 0; j < nc; j++) { var q = XLA.RatRec(v[j], Fp.P1); if (q == null) { status = "rational reconstruction failed"; return null; } x[j] = q.Value; den = den * x[j].D / BigInteger.GreatestCommonDivisor(den, x[j].D); }
            var iv = new BigInteger[nc]; BigInteger g = BigInteger.Zero;
            for (int j = 0; j < nc; j++) { iv[j] = x[j].N * (den / x[j].D); g = BigInteger.GreatestCommonDivisor(g, iv[j]); }
            if (g > 1) for (int j = 0; j < nc; j++) iv[j] /= g;
            for (int i = 0; i < nr; i++) { BigInteger s = BigInteger.Zero; for (int j = 0; j < nc; j++) if (m[i, j] != 0 && !iv[j].IsZero) s += m[i, j] * iv[j]; if (!s.IsZero) { status = "exact verification failed"; return null; } }
            res.Add(iv);
        }
        status = "ok"; return res;
    }
}
