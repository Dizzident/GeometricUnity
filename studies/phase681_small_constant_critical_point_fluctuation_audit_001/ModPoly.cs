using System.Numerics;
using P666;

namespace P681;

/// <summary>Exact integer polynomial det(s A + K) for integer matrices by residues: modulo each prime p (K invertible
/// mod p) det(s A + K) = det(K) det(1 + s M), M = K^-1 A, and det(1 + s M) is read off the characteristic polynomial
/// of M (Hessenberg form by elementary similarities, then the three-term-type recurrence). The residues are combined
/// by the Chinese remainder theorem under the bound |coefficient| &lt;= prod_i sum_j (|A_ij| + |K_ij|). Primes at which K
/// is singular are skipped (K invertible over the rationals has finitely many).</summary>
public static class ModPoly
{
    static ulong[]? PencilMod(ulong[] a, ulong[] k, int n, ulong p)
    {
        ulong det = 1;
        for (int c = 0; c < n; c++)
        {
            int r = c; while (r < n && k[r * n + c] == 0) r++;
            if (r == n) return null;
            if (r != c) { for (int j = 0; j < n; j++) { (k[c * n + j], k[r * n + j]) = (k[r * n + j], k[c * n + j]); (a[c * n + j], a[r * n + j]) = (a[r * n + j], a[c * n + j]); } det = (p - det) % p; }
            ulong piv = k[c * n + c]; det = det * piv % p; ulong inv = XLA.InvMod(piv, p);
            for (int j = c; j < n; j++) k[c * n + j] = k[c * n + j] * inv % p;
            for (int j = 0; j < n; j++) a[c * n + j] = a[c * n + j] * inv % p;
            for (int i = 0; i < n; i++)
            {
                if (i == c) continue; ulong f = k[i * n + c]; if (f == 0) continue; ulong nf = p - f;
                for (int j = c; j < n; j++) k[i * n + j] = (k[i * n + j] + nf * k[c * n + j]) % p;
                for (int j = 0; j < n; j++) a[i * n + j] = (a[i * n + j] + nf * a[c * n + j]) % p;
            }
        }
        // a = M; Hessenberg form by similarities
        var m = a;
        for (int c = 0; c + 2 < n; c++)
        {
            int r = c + 1; while (r < n && m[r * n + c] == 0) r++;
            if (r == n) continue;
            if (r != c + 1)
            {
                for (int j = 0; j < n; j++) (m[(c + 1) * n + j], m[r * n + j]) = (m[r * n + j], m[(c + 1) * n + j]);
                for (int i = 0; i < n; i++) (m[i * n + c + 1], m[i * n + r]) = (m[i * n + r], m[i * n + c + 1]);
            }
            ulong inv = XLA.InvMod(m[(c + 1) * n + c], p);
            for (int i = c + 2; i < n; i++)
            {
                ulong f = m[i * n + c] * inv % p; if (f == 0) continue; ulong nf = p - f;
                for (int j = c; j < n; j++) m[i * n + j] = (m[i * n + j] + nf * m[(c + 1) * n + j]) % p;
                for (int t = 0; t < n; t++) m[t * n + c + 1] = (m[t * n + c + 1] + f * m[t * n + i]) % p;
            }
        }
        // characteristic polynomial of the Hessenberg matrix
        var pol = new ulong[n + 1][]; pol[0] = new ulong[] { 1 };
        for (int kk = 1; kk <= n; kk++)
        {
            var cur = new ulong[kk + 1]; var prev = pol[kk - 1]; ulong h = m[(kk - 1) * n + kk - 1];
            for (int j = 0; j < kk; j++) { cur[j + 1] = (cur[j + 1] + prev[j]) % p; cur[j] = (cur[j] + (p - h) * prev[j]) % p; }
            ulong prod = 1;
            for (int i = 1; i < kk; i++)
            {
                prod = prod * m[(kk - i) * n + kk - i - 1] % p; if (prod == 0) break;
                ulong co = m[(kk - 1 - i) * n + kk - 1] * prod % p; if (co == 0) continue; ulong nco = p - co; var q = pol[kk - 1 - i];
                for (int j = 0; j < q.Length; j++) cur[j] = (cur[j] + nco * q[j]) % p;
            }
            pol[kk] = cur;
        }
        var ch = pol[n]; var res = new ulong[n + 1];
        for (int e = 0; e <= n; e++) { ulong v = ch[n - e] * det % p; res[e] = (e & 1) == 1 ? (p - v) % p : v; }
        return res;
    }

    /// <summary>Coefficients c[e] of s^e in det(s A + K); null if K is singular modulo too many primes.</summary>
    public static BigInteger[]? DetPencil(BigInteger[,] a, BigInteger[,] k)
    {
        int n = a.GetLength(0); double bits = 2;
        for (int i = 0; i < n; i++) { BigInteger rs = BigInteger.Zero; for (int j = 0; j < n; j++) rs += BigInteger.Abs(a[i, j]) + BigInteger.Abs(k[i, j]); if (rs.IsZero) return new BigInteger[n + 1]; bits += BigInteger.Log(rs, 2.0) + 1e-6; }
        var x = new BigInteger[n + 1]; BigInteger mod = BigInteger.One; int bad = 0; var am = new ulong[n * n]; var km = new ulong[n * n];
        for (int pi = 0; pi < XLA.Primes.Length; pi++)
        {
            uint p = XLA.Primes[pi];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { am[i * n + j] = XLA.ModOf(a[i, j], p); km[i * n + j] = XLA.ModOf(k[i, j], p); }
            var r = PencilMod(am, km, n, p);
            if (r == null) { if (++bad > 12) return null; continue; }
            ulong mm = XLA.ModOf(mod, p), minv = XLA.InvMod(mm, p);
            for (int e = 0; e <= n; e++) { ulong xm = XLA.ModOf(x[e], p); ulong t = (r[e] + p - xm) % p * minv % p; if (t != 0) x[e] += mod * t; }
            mod *= p;
            if (mod.GetBitLength() > bits + 3) { for (int e = 0; e <= n; e++) if (x[e] * 2 > mod) x[e] -= mod; return x; }
        }
        return null;
    }

    /// <summary>True if the greatest common divisor of q and q' is constant modulo some prime that does not divide the leading coefficient: then q is
    /// squarefree over the rationals (a repeated factor would survive the reduction).</summary>
    public static bool SquarefreeCertified(BigInteger[] q)
    {
        int d = q.Length - 1; if (d <= 1) return d >= 0;
        for (int pi = 0; pi < 6; pi++)
        {
            ulong p = XLA.Primes[XLA.Primes.Length - 1 - pi]; if (XLA.ModOf(q[d], (uint)p) == 0) continue;
            var f = q.Select(c => XLA.ModOf(c, (uint)p)).ToList(); var g = new List<ulong>(); for (int i = 1; i <= d; i++) g.Add(f[i] * ((ulong)i % p) % p);
            Trim(g); if (g.Count == 0) continue;
            while (g.Count > 0)
            {
                // f mod g
                var r = new List<ulong>(f); ulong inv = XLA.InvMod(g[^1], p);
                while (r.Count >= g.Count && r.Count > 0)
                {
                    ulong c = r[^1] * inv % p; int sh = r.Count - g.Count;
                    if (c != 0) for (int i = 0; i < g.Count; i++) r[sh + i] = (r[sh + i] + (p - c) * g[i]) % p;
                    r.RemoveAt(r.Count - 1); Trim(r);
                }
                f = g; g = r;
            }
            if (f.Count == 1) return true;
        }
        return false;
    }
    static void Trim(List<ulong> v) { while (v.Count > 0 && v[^1] == 0) v.RemoveAt(v.Count - 1); }
}
