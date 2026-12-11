// Phase674 - small helpers shared by the parts of the program.
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using P665;
using P666;

namespace P674;

public static class Tl
{
    public static long[] MonTimesDense(Mon m, long[] d) { var r = new long[128 * 128]; for (int i = 0; i < 128; i++) { int s = m.S[i], o = m.P[i] * 128; for (int j = 0; j < 128; j++) r[i * 128 + j] = s * d[o + j]; } return r; }
    public static long[] DenseTimesMon(long[] d, Mon m) { var r = new long[128 * 128]; for (int i = 0; i < 128; i++) for (int k = 0; k < 128; k++) { long v = d[i * 128 + k]; if (v != 0) r[i * 128 + m.P[k]] += v * m.S[k]; } return r; }
    public static string Sha(BigInteger[] a) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(",", a.Select(x => x.ToString()))))).ToLowerInvariant()[..16];
    public static string J(int j2) => $"{j2}/2";

    /// <summary>Exact integer polynomial q(s) = D^n det(s A + K) of two rational block matrices.</summary>
    public static BigInteger[] Poly(RatMat a, RatMat k, out BigInteger d, out int primes) { var (ai, ki, dd) = RatMat.IntPair(a, k); d = dd; return Mp.DetPoly(ai, ki, out primes); }
    public static BigInteger[] Poly(RatMat a, RatMat k) => Poly(a, k, out _, out _);

    /// <summary>Exact census of a polynomial in z: multiplicity of z = 0, distinct negative and positive real roots, degree of the squarefree part.</summary>
    public static (int zero, int neg, int pos, int sqfDeg, int deg, BigInteger[] sqf) Census(BigInteger[] r)
    {
        r = ZP.Trim(r); int z = 0; while (r[z].IsZero) z++; var r1 = r.Skip(z).ToArray(); var sq = ZP.SqfPart(r1); var (neg, pos) = ZP.RealRoots(sq);
        return (z, neg, pos, sq.Length - 1, r.Length - 1, sq);
    }

    /// <summary>Is the pencil matrix N = -A^-1 K annihilated by sqf(N^2)? Exact: N as a verified rational matrix, Horner over the integers.</summary>
    public static bool SemisimpleExact(BigInteger[,] ai, BigInteger[,] ki, BigInteger[] sqfZ, out string note)
    {
        int n = ai.GetLength(0); var (x, d) = Mp.ExactSolve(ai, ki); var s = RatMat.MulInt(x, x); var d2 = d * d; int dg = sqfZ.Length - 1;
        var m = new BigInteger[n, n]; for (int i = 0; i < n; i++) m[i, i] = sqfZ[dg];
        for (int k = dg - 1; k >= 0; k--) { m = RatMat.MulInt(m, s); var c = sqfZ[k] * BigInteger.Pow(d2, dg - k); for (int i = 0; i < n; i++) m[i, i] += c; }
        long maxBits = 0; bool zero = true; foreach (var v in m) if (!v.IsZero) { zero = false; maxBits = Math.Max(maxBits, v.GetBitLength()); }
        note = $"N = -X/D with a verified denominator D of {d.GetBitLength()} bits"; return zero;
    }
    /// <summary>sqf(N^2) modulo one prime at which A is invertible; a non-zero image proves that the rational matrix is not zero.</summary>
    public static bool NonZeroModP(BigInteger[,] ai, BigInteger[,] ki, BigInteger[] sqfZ, ulong p)
    {
        int n = ai.GetLength(0); var m = new ulong[n * 2 * n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { m[i * 2 * n + j] = Mp.Of(ai[i, j], p); m[i * 2 * n + n + j] = Mp.Of(ki[i, j], p); }
        if (Mp.Rref(m, n, 2 * n, n, p, out _).Length < n) throw new InvalidOperationException("prime divides det A");
        var nm = new ulong[n * n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) nm[i * n + j] = m[i * 2 * n + n + j];
        var s = MulM(nm, nm, n, p); int dg = sqfZ.Length - 1; var acc = new ulong[n * n]; for (int i = 0; i < n; i++) acc[i * n + i] = Mp.Of(sqfZ[dg], p);
        for (int k = dg - 1; k >= 0; k--) { acc = MulM(acc, s, n, p); ulong c = Mp.Of(sqfZ[k], p); for (int i = 0; i < n; i++) acc[i * n + i] = (acc[i * n + i] + c) % p; }
        return acc.Any(v => v != 0);
    }
    public static ulong[] MulM(ulong[] a, ulong[] b, int n, ulong p)
    {
        var r = new ulong[n * n];
        for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) { ulong f = a[i * n + k]; if (f == 0) continue; for (int j = 0; j < n; j++) r[i * n + j] = (r[i * n + j] + f * b[k * n + j]) % p; }
        return r;
    }

    /// <summary>Null space (integer basis vectors) of a list of integer rows with nc columns, by exact elimination.</summary>
    public static List<BigInteger[]> NullSpace(IEnumerable<long[]> rows, int nc, out int rank)
    {
        var ech = new Echelon(); foreach (var r in rows) ech.Add(r.Select(v => (Q)v).ToArray());
        rank = ech.Dim; var piv = ech.Piv.ToArray(); var free = Enumerable.Range(0, nc).Where(c => !piv.Contains(c)).ToArray(); var res = new List<BigInteger[]>();
        // reduce to reduced echelon form by back substitution through the helper itself
        var red = new Q[rank][]; for (int i = 0; i < rank; i++) red[i] = ech.Rows[i].ToArray();
        for (int i = 0; i < rank; i++) { var pv = red[i][piv[i]]; for (int c = 0; c < nc; c++) red[i][c] = red[i][c] / pv; for (int k = 0; k < rank; k++) if (k != i && !red[k][piv[i]].IsZero) { var f = red[k][piv[i]]; for (int c = 0; c < nc; c++) red[k][c] -= f * red[i][c]; } }
        foreach (int f in free)
        {
            var v = new Q[nc]; for (int c = 0; c < nc; c++) v[c] = Q.Zero; v[f] = 1; for (int i = 0; i < rank; i++) v[piv[i]] = -red[i][f];
            BigInteger l = 1; foreach (var q in v) l = Mp.Lm(l, q.D); res.Add(v.Select(q => q.N * (l / q.D)).ToArray());
        }
        return res;
    }

    /// <summary>Exact rank of a sparse integer matrix through the connected components of its zero pattern (rows and columns as the two sides of a graph).</summary>
    public static (int rank, int components, int maxRows) RankByComponents(SpM x)
    {
        int n = SpM.N; var par = Enumerable.Range(0, 2 * n).ToArray();
        int Find(int a) { while (par[a] != a) { par[a] = par[par[a]]; a = par[a]; } return a; }
        for (int i = 0; i < n; i++) foreach (int c in x.C[i]) { int a = Find(i), b = Find(n + c); if (a != b) par[a] = b; }
        var comp = new Dictionary<int, (List<int> rows, List<int> cols)>();
        for (int i = 0; i < n; i++) { if (x.C[i].Length == 0) continue; int r = Find(i); if (!comp.TryGetValue(r, out var e)) comp[r] = e = (new(), new()); e.rows.Add(i); }
        for (int c = 0; c < n; c++) { int r = Find(n + c); if (comp.TryGetValue(r, out var e)) e.cols.Add(c); }
        var list = comp.Values.ToArray(); var ranks = new int[list.Length];
        Parallel.For(0, list.Length, Report.PO, t =>
        {
            var (rows, cols) = list[t]; var cpos = new Dictionary<int, int>(); for (int k = 0; k < cols.Count; k++) cpos[cols[k]] = k;
            var m = new Q[rows.Count, cols.Count]; for (int i = 0; i < rows.Count; i++) for (int k = 0; k < cols.Count; k++) m[i, k] = Q.Zero;
            for (int i = 0; i < rows.Count; i++) for (int xx = 0; xx < x.C[rows[i]].Length; xx++) m[i, cpos[x.C[rows[i]][xx]]] = x.V[rows[i]][xx];
            int rk = 0;
            for (int c = 0; c < cols.Count && rk < rows.Count; c++)
            {
                int s = -1; for (int i = rk; i < rows.Count; i++) if (!m[i, c].IsZero) { s = i; break; }
                if (s < 0) continue; if (s != rk) for (int k = 0; k < cols.Count; k++) (m[s, k], m[rk, k]) = (m[rk, k], m[s, k]);
                for (int i = rk + 1; i < rows.Count; i++) { if (m[i, c].IsZero) continue; var f = m[i, c] / m[rk, c]; for (int k = c; k < cols.Count; k++) if (!m[rk, k].IsZero) m[i, k] -= f * m[rk, k]; }
                rk++;
            }
            ranks[t] = rk;
        });
        return (ranks.Sum(), list.Length, list.Length == 0 ? 0 : list.Max(e => e.rows.Count));
    }
    public static void AddMod(ulong[] d, SpM m, Q coef, ulong p, ulong extra = 1)
    {
        ulong f = Mp.Of(coef, p) * Mp.Inv(Mp.Of(m.Den, p), p) % p * extra % p; if (f == 0) return;
        for (int i = 0; i < SpM.N; i++) for (int x = 0; x < m.C[i].Length; x++) { long o = (long)i * SpM.N + m.C[i][x]; d[o] = (d[o] + Mp.Of(m.V[i][x], p) * f) % p; }
    }
    public static ulong BlockDetMod(Block b, (Q c, string op, ulong extra)[] terms, ulong p)
    {
        int n = b.Dim; var m = new ulong[n * n];
        foreach (var (c, op, extra) in terms) { var o = b.Op[op].Mod(p); ulong f = Mp.Of(c, p) * extra % p; for (int i = 0; i < n * n; i++) m[i] = (m[i] + f * o[i]) % p; }
        Mp.Rref(m, n, n, n, p, out ulong det); return det;
    }
}
