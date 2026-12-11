using System.Runtime.Intrinsics;
using System.Numerics;

namespace P670;

/// <summary>EXACT inertia of a non-singular symmetric integer matrix K by a congruence certificate; same principle as
/// phase667's Cert, reorganised for blocks of dimension about 1400.
/// Floating point only PROPOSES a congruence: a symmetric factorisation P^t K P ~ L D L^t with diagonal pivoting, and
/// T = P L^-t |D|^-1/2 rounded to integers column by column (column j scaled by 2^s_j). The verdict is integer
/// arithmetic: Z = T^t K T is computed exactly and the scaled strict diagonal dominance
///     |Z_ii| x_i > sum_{j != i} |Z_ij| x_j ,  x_j = 2^-s_j ,
/// is checked in integers. If it holds, Z is non-singular with as many positive eigenvalues as positive diagonal
/// entries (Gershgorin applied to X^-1 Z X); then T and K are non-singular and inertia(K) = inertia(Z) (Sylvester).
/// Ok = false means "no certificate", never a wrong inertia.
/// Exactness of the integer part: W = T^t K is accumulated in 128-bit integers under the enforced a-priori bound
/// max|K| (2^tbits + 2) n &lt; 2^125; each W entry is split as hi 2^62 + lo (0 &lt;= lo &lt; 2^62) and Z = W T is
/// accumulated in two 128-bit sums of 64 x 64 bit products (each sum below 2^(62+tbits+1) n &lt; 2^127).</summary>
public static class Cert2
{
    public readonly record struct Result(int Pos, int Neg, bool Ok, double Margin, int TBits, int Swaps)
    {
        public bool Definite => Ok && (Pos == 0 || Neg == 0);
        public override string ToString() => $"({Pos},{Neg}){(Ok ? "" : "?!")}";
    }

    public static Result Inertia(BigInteger[,] kb, int tbitsMax = 40)
    {
        int n = kb.GetLength(0);
        if (n == 0) return new(0, 0, true, 1, 0, 0);
        BigInteger maxK = BigInteger.Zero;
        for (int i = 0; i < n; i++) for (int j = 0; j <= i; j++) { var v = kb[i, j]; if (v != kb[j, i]) throw new InvalidOperationException("not symmetric"); var av = BigInteger.Abs(v); if (av > maxK) maxK = av; }
        if (maxK.IsZero) return new(0, 0, false, 0, 0, 0);
        int tbits = tbitsMax;
        while (tbits >= 24 && maxK * ((BigInteger.One << tbits) + 2) * n >= (BigInteger.One << 125)) tbits--;
        if (tbits < 24) throw new InvalidOperationException("128-bit bound cannot be met");
        // ---- floating proposal: scaled matrix, LDL^t with diagonal pivoting (lower triangle, row arrays)
        var dsc = new double[n];
        for (int i = 0; i < n; i++) { double d = Math.Abs((double)kb[i, i]); if (d == 0) d = (double)maxK; dsc[i] = Math.ScaleB(1.0, -(int)Math.Round(Math.Log2(Math.Sqrt(d)))); }
        var a = new double[n][]; for (int i = 0; i < n; i++) { a[i] = new double[i + 1]; for (int j = 0; j <= i; j++) a[i][j] = (double)kb[i, j] * dsc[i] * dsc[j]; }
        var perm = new int[n]; for (int i = 0; i < n; i++) perm[i] = i; int swaps = 0;
        var dd = new double[n];
        for (int k = 0; k < n; k++)
        {
            int p = k; double best = Math.Abs(a[k][k]);
            for (int i = k + 1; i < n; i++) { double v = Math.Abs(a[i][i]); if (v > best) { best = v; p = i; } }
            if (!(best > 0) || double.IsNaN(best) || double.IsInfinity(best)) return new(0, 0, false, 0, tbits, swaps);
            if (p != k)
            {
                swaps++; (perm[k], perm[p]) = (perm[p], perm[k]);
                var ak0 = a[k]; var ap0 = a[p];
                for (int j = 0; j < k; j++) (ak0[j], ap0[j]) = (ap0[j], ak0[j]);
                (ak0[k], ap0[p]) = (ap0[p], ak0[k]);
                for (int i = k + 1; i < p; i++) (a[i][k], ap0[i]) = (ap0[i], a[i][k]);
                for (int i = p + 1; i < n; i++) (a[i][k], a[i][p]) = (a[i][p], a[i][k]);
            }
            double dk = a[k][k]; dd[k] = dk;
            // column k below the diagonal holds a_ik; update the trailing lower triangle, then store l_ik = a_ik / d_k
            for (int i = k + 1; i < n; i++)
            {
                var ai = a[i]; double f = ai[k] / dk; if (f == 0) continue;
                for (int j = k + 1; j <= i; j++) ai[j] -= f * a[j][k];
            }
            for (int i = k + 1; i < n; i++) a[i][k] /= dk;
        }
        // rows of M = L^-1 (unit lower): m_i = e_i - sum_{q<i} l_iq m_q ; then Tt_i = m_i / sqrt|d_i| (row i of T^t in pivot order)
        var tt = new double[n][];
        for (int i = 0; i < n; i++)
        {
            var mi = new double[i + 1]; mi[i] = 1.0; var li = a[i];
            for (int q = 0; q < i; q++) { double f = li[q]; if (f == 0) continue; var mq = tt[q]; for (int t = 0; t <= q; t++) mi[t] -= f * mq[t]; }
            tt[i] = mi;
        }
        var s = new int[n]; var ti = new long[n][];
        for (int i = 0; i < n; i++)
        {
            double sc = 1.0 / Math.Sqrt(Math.Abs(dd[i])); var mi = tt[i]; double cm = 0;
            for (int t = 0; t <= i; t++) { mi[t] *= sc * dsc[perm[t]]; cm = Math.Max(cm, Math.Abs(mi[t])); }
            if (cm == 0 || double.IsNaN(cm) || double.IsInfinity(cm)) return new(0, 0, false, 0, tbits, swaps);
            s[i] = tbits - (int)Math.Ceiling(Math.Log2(cm)); var row = new long[i + 1];
            for (int t = 0; t <= i; t++) { double v = Math.Round(Math.ScaleB(mi[t], s[i])); if (Math.Abs(v) > Math.ScaleB(1.0, tbits) + 1) return new(0, 0, false, 0, tbits, swaps); row[t] = (long)v; }
            ti[i] = row; tt[i] = Array.Empty<double>();
        }
        // ---- exact part, in pivot order. Sparse rows of K' = P^t K P.
        var kc = new int[n][]; var kv = new Int128[n][];
        for (int m = 0; m < n; m++)
        {
            var cl = new List<int>(); var vl = new List<Int128>(); int pm = perm[m];
            for (int c = 0; c < n; c++) { var v = kb[pm, perm[c]]; if (!v.IsZero) { cl.Add(c); vl.Add((Int128)v); } }
            kc[m] = cl.ToArray(); kv[m] = vl.ToArray();
        }
        // W[j][c] = sum_{m <= j} T'[m][j] K'[m][c]   (T'[m][j] = ti[j][m])
        var wlo = new long[n][]; var whi = new long[n][]; var acc = new Int128[n];
        Int128 mask = ((Int128)1 << 62) - 1;
        for (int j = 0; j < n; j++)
        {
            Array.Clear(acc); var tj = ti[j];
            for (int m = 0; m <= j; m++) { long tv = tj[m]; if (tv == 0) continue; var cs = kc[m]; var vs = kv[m]; for (int q = 0; q < cs.Length; q++) acc[cs[q]] += vs[q] * tv; }
            var lo = new long[n]; var hi = new long[n];
            for (int c = 0; c < n; c++) { var v = acc[c]; lo[c] = (long)(v & mask); hi[c] = (long)(v >> 62); }
            wlo[j] = lo; whi[j] = hi;
        }
        // Z[i][j] = sum_{m <= i} ti[i][m] W[j][m], for j <= i (Z is symmetric)
        int smax = s.Max(); var diag = new BigInteger[n]; var off = new BigInteger[n]; int pos = 0, neg = 0;
        for (int i = 0; i < n; i++) off[i] = BigInteger.Zero;
        for (int i = 0; i < n; i++)
        {
            var tr = ti[i];
            for (int j = 0; j <= i; j++)
            {
                var lo = wlo[j]; var hi = whi[j]; Int128 aLo = 0, aHi = 0;
                for (int m = 0; m <= i; m++) { long tv = tr[m]; aLo += Math.BigMul(tv, lo[m]); aHi += Math.BigMul(tv, hi[m]); }
                if (aLo == 0 && aHi == 0) { if (j == i) diag[i] = BigInteger.Zero; continue; }
                BigInteger z = ((BigInteger)aHi << 62) + (BigInteger)aLo;
                if (j == i) { diag[i] = BigInteger.Abs(z) << (smax - s[i]); if (z.Sign > 0) pos++; else if (z.Sign < 0) neg++; }
                else { var w = BigInteger.Abs(z); off[i] += w << (smax - s[j]); off[j] += w << (smax - s[i]); }
            }
        }
        bool ok = true; double margin = double.MaxValue;
        for (int i = 0; i < n; i++)
        {
            double mg;
            if (!(diag[i] > off[i])) { ok = false; mg = -1; }
            else mg = Math.Exp(BigInteger.Log(diag[i] - off[i]) - BigInteger.Log(diag[i]));
            margin = Math.Min(margin, mg);
        }
        return new(pos, neg, ok, margin, tbits, swaps);
    }
}

/// <summary>Rank modulo the Mersenne prime 2^31 - 1 by forward elimination (vectorised when AVX2 is available; the
/// scalar path is the same arithmetic). A full rank modulo a prime of an integer matrix proves full rank over Q.</summary>
public static class Mersenne
{
    public const ulong P = 2147483647UL;
    static ulong Red(ulong x) { x = (x & P) + (x >> 31); x = (x & P) + (x >> 31); return x >= P ? x - P : x; }
    static ulong Pow(ulong b, ulong e) { ulong r = 1; while (e > 0) { if ((e & 1) == 1) r = Red(r * b); b = Red(b * b); e >>= 1; } return r; }
    public static int Rank(ulong[][] a, int nc)
    {
        int nr = a.Length, r = 0; bool avx = System.Runtime.Intrinsics.X86.Avx2.IsSupported;
        var vp = System.Runtime.Intrinsics.Vector256.Create(P);
        for (int c = 0; c < nc && r < nr; c++)
        {
            int pi = -1; for (int i = r; i < nr; i++) if (a[i][c] != 0) { pi = i; break; }
            if (pi < 0) continue;
            (a[r], a[pi]) = (a[pi], a[r]);
            var ar = a[r]; ulong inv = Pow(ar[c], P - 2);
            for (int i = r + 1; i < nr; i++)
            {
                var ai = a[i]; if (ai[c] == 0) continue;
                ulong f = P - Red(ai[c] * inv); int t = c;
                if (avx)
                {
                    var vf = System.Runtime.Intrinsics.Vector256.Create(f).AsUInt32();
                    ref ulong ri = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(ai); ref ulong rr = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(ar);
                    for (; t + 4 <= nc; t += 4)
                    {
                        var x = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref rr, (nuint)t); var y = System.Runtime.Intrinsics.Vector256.LoadUnsafe(ref ri, (nuint)t);
                        var z = System.Runtime.Intrinsics.X86.Avx2.Multiply(x.AsUInt32(), vf) + y;                 // < 2^62 + 2^31
                        z = (z & vp) + System.Runtime.Intrinsics.Vector256.ShiftRightLogical(z, 31);                // < 2^32
                        z = (z & vp) + System.Runtime.Intrinsics.Vector256.ShiftRightLogical(z, 31);                // <= P + 1
                        var ge = System.Runtime.Intrinsics.Vector256.GreaterThanOrEqual(z.AsInt64(), vp.AsInt64()).AsUInt64();
                        z -= ge & vp;
                        z.StoreUnsafe(ref ri, (nuint)t);
                    }
                }
                for (; t < nc; t++) ai[t] = Red(ai[t] + f * ar[t]);
            }
            r++;
        }
        return r;
    }
}
