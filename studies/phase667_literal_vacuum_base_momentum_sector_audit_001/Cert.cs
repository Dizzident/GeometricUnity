using System.Numerics;

namespace P667;

/// <summary>EXACT inertia of a non-singular symmetric integer matrix K by a congruence certificate.
/// Floating point is used only to PROPOSE an integer matrix T (from a Cholesky factor when K or -K looks definite, from
/// an eigen-decomposition otherwise). The verdict is integer arithmetic: Z = T^t K T is computed exactly and the scaled
/// strict diagonal dominance |Z_ii| x_i > sum_{j != i} |Z_ij| x_j (x_j = 2^-s_j) is checked in integers. If it holds,
/// X^-1 Z X is strictly diagonally dominant, so Z is non-singular with as many positive eigenvalues as positive diagonal
/// entries (Gershgorin); then T and K are non-singular and inertia(K) = inertia(Z) (Sylvester).
/// ok = false means "no certificate" (never a wrong inertia). Entries of K up to 2^62 use 64 x 64 -> 128 bit products,
/// larger ones 128-bit entries; in both cases the a-priori bound max|K| (2^tbits + 2) n &lt; 2^126 is enforced, so no
/// intermediate result can wrap.</summary>
public static class Cert
{
    public readonly record struct Result(int Pos, int Neg, bool Ok, double Margin, string Method)
    {
        public bool PositiveDefinite => Ok && Neg == 0;
        public bool NegativeDefinite => Ok && Pos == 0;
        public bool Definite => Ok && (Pos == 0 || Neg == 0);
        public override string ToString() => $"({Pos},{Neg}){(Ok ? "" : "?!")}";
    }

    public static Result Inertia(BigInteger[,] kb, int tbits = 40)
    {
        int n = kb.GetLength(0);
        if (n == 0) return new(0, 0, true, 1, "empty");
        var k = new long[n][]; Int128[][]? kw = null; BigInteger maxK = BigInteger.Zero;
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { var v = kb[i, j]; if (v != kb[j, i]) throw new InvalidOperationException("not symmetric"); var av = BigInteger.Abs(v); if (av > maxK) maxK = av; }
        bool wide = maxK >= (BigInteger.One << 62);
        if (maxK * ((BigInteger.One << tbits) + 2) * n >= (BigInteger.One << 126)) throw new InvalidOperationException("128-bit bound exceeded");
        if (wide) { kw = new Int128[n][]; for (int i = 0; i < n; i++) { kw[i] = new Int128[n]; for (int j = 0; j < n; j++) kw[i][j] = (Int128)kb[i, j]; } }
        for (int i = 0; i < n; i++) { k[i] = new long[n]; if (!wide) for (int j = 0; j < n; j++) k[i][j] = (long)kb[i, j]; }
        // ---- floating proposal
        var dsc = new double[n];
        for (int i = 0; i < n; i++) { double d = Math.Abs((double)kb[i, i]); if (d == 0) d = 1; dsc[i] = Math.ScaleB(1.0, -(int)Math.Round(Math.Log2(Math.Sqrt(d)))); }
        var kp = new double[n][]; for (int i = 0; i < n; i++) { kp[i] = new double[n]; for (int j = 0; j < n; j++) kp[i][j] = (double)kb[i, j] * dsc[i] * dsc[j]; }
        double[][]? tf = null; string method = "cholesky";
        foreach (int sgn in new[] { 1, -1 })
        {
            var l = Cholesky(kp, sgn); if (l == null) continue;
            tf = InverseTransposeLower(l); break;
        }
        if (tf == null)
        {
            method = "eigen";
            var (lam, u) = SymEig(kp);
            for (int j = 0; j < n; j++) if (lam[j] == 0 || double.IsNaN(lam[j])) return new(0, 0, false, 0, method);
            tf = new double[n][]; for (int i = 0; i < n; i++) { tf[i] = new double[n]; for (int j = 0; j < n; j++) tf[i][j] = u[i][j] / Math.Sqrt(Math.Abs(lam[j])); }
        }
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) tf[i][j] *= dsc[i];
        var s = new int[n]; var t = new long[n][]; for (int i = 0; i < n; i++) t[i] = new long[n];
        for (int j = 0; j < n; j++)
        {
            double cm = 0; for (int i = 0; i < n; i++) cm = Math.Max(cm, Math.Abs(tf[i][j]));
            if (cm == 0 || double.IsNaN(cm) || double.IsInfinity(cm)) return new(0, 0, false, 0, method);
            s[j] = tbits - (int)Math.Ceiling(Math.Log2(cm));
            for (int i = 0; i < n; i++) { double v = Math.Round(Math.ScaleB(tf[i][j], s[j])); if (Math.Abs(v) > Math.ScaleB(1.0, tbits) + 1) return new(0, 0, false, 0, method); t[i][j] = (long)v; }
        }
        // ---- exact part: Y = K T (Int128), Z = T^t Y (two 128-bit accumulators per entry, then BigInteger)
        var y = new Int128[n][];
        for (int i = 0; i < n; i++)
        {
            var acc = new Int128[n];
            if (kw == null) { var ki = k[i]; for (int m = 0; m < n; m++) { long kv = ki[m]; if (kv == 0) continue; var tm = t[m]; for (int j = 0; j < n; j++) { long tv = tm[j]; if (tv != 0) acc[j] += Math.BigMul(kv, tv); } } }
            else { var ki = kw[i]; for (int m = 0; m < n; m++) { Int128 kv = ki[m]; if (kv == 0) continue; var tm = t[m]; for (int j = 0; j < n; j++) { long tv = tm[j]; if (tv != 0) acc[j] += kv * tv; } } }
            y[i] = acc;
        }
        var ylo = new ulong[n][]; var yhi = new long[n][];
        for (int i = 0; i < n; i++) { ylo[i] = new ulong[n]; yhi[i] = new long[n]; for (int j = 0; j < n; j++) { ylo[i][j] = (ulong)y[i][j]; yhi[i][j] = (long)(y[i][j] >> 64); } }
        int smax = s.Max(); var one = BigInteger.One;
        var diag = new BigInteger[n]; var off = new BigInteger[n]; var accLo = new Int128[n]; var accHi = new Int128[n];
        int pos = 0, neg = 0;
        for (int i = 0; i < n; i++)
        {
            Array.Clear(accLo); Array.Clear(accHi);
            for (int m = 0; m < n; m++)
            {
                long tv = t[m][i]; if (tv == 0) continue;
                var lo = ylo[m]; var hi = yhi[m]; Int128 tv128 = tv;
                for (int j = 0; j < n; j++) { accLo[j] += tv128 * (Int128)(UInt128)lo[j]; accHi[j] += Math.BigMul(tv, hi[j]); }
            }
            BigInteger o = BigInteger.Zero;
            for (int j = 0; j < n; j++)
            {
                BigInteger z = ((BigInteger)accHi[j] << 64) + (BigInteger)accLo[j];
                var w = BigInteger.Abs(z) << (smax - s[j]);
                if (j == i) { diag[i] = w; if (z.Sign > 0) pos++; else if (z.Sign < 0) neg++; } else o += w;
            }
            off[i] = o;
        }
        bool ok = true; double margin = double.MaxValue;
        for (int i = 0; i < n; i++)
        {
            if (!(diag[i] > off[i])) ok = false;
            double mg = diag[i].IsZero ? -1 : Math.Exp(BigInteger.Log(BigInteger.Max(diag[i] - off[i], one)) - BigInteger.Log(diag[i]));
            if (diag[i] <= off[i]) mg = -1;
            margin = Math.Min(margin, mg);
        }
        return new(pos, neg, ok, margin, method);
    }

    static double[][]? Cholesky(double[][] a, int sgn)
    {
        int n = a.Length; var l = new double[n][];
        for (int i = 0; i < n; i++)
        {
            l[i] = new double[i + 1]; var li = l[i];
            for (int j = 0; j <= i; j++)
            {
                double sum = sgn * a[i][j]; var lj = l[j];
                for (int q = 0; q < j; q++) sum -= li[q] * lj[q];
                if (i == j) { if (!(sum > 0)) return null; li[j] = Math.Sqrt(sum); }
                else li[j] = sum / lj[j];
            }
        }
        return l;
    }
    /// <summary>T = L^-t (upper triangular), so that T^t (L L^t) T = 1.</summary>
    static double[][] InverseTransposeLower(double[][] l)
    {
        int n = l.Length; var inv = new double[n][]; // inv = L^-1, lower triangular
        for (int i = 0; i < n; i++) inv[i] = new double[n];
        for (int j = 0; j < n; j++)
        {
            inv[j][j] = 1.0 / l[j][j];
            for (int i = j + 1; i < n; i++) { double sum = 0; var li = l[i]; for (int q = j; q < i; q++) sum += li[q] * inv[q][j]; inv[i][j] = -sum / li[i]; }
        }
        var t = new double[n][]; for (int i = 0; i < n; i++) { t[i] = new double[n]; for (int j = i; j < n; j++) t[i][j] = inv[j][i]; }
        return t;
    }

    /// <summary>Symmetric eigen-decomposition (Householder tridiagonalisation and implicit QL, the classical EISPACK
    /// tred2 / tql2 scheme). Proposal only; nothing exact depends on its accuracy.</summary>
    public static (double[] d, double[][] v) SymEig(double[][] a)
    {
        int n = a.Length; var V = new double[n][]; for (int i = 0; i < n; i++) V[i] = (double[])a[i].Clone();
        var d = new double[n]; var e = new double[n];
        for (int j = 0; j < n; j++) d[j] = V[n - 1][j];
        for (int i = n - 1; i > 0; i--)
        {
            double scale = 0.0, h = 0.0;
            for (int k = 0; k < i; k++) scale += Math.Abs(d[k]);
            if (scale == 0.0)
            {
                e[i] = d[i - 1];
                for (int j = 0; j < i; j++) { d[j] = V[i - 1][j]; V[i][j] = 0.0; V[j][i] = 0.0; }
            }
            else
            {
                for (int k = 0; k < i; k++) { d[k] /= scale; h += d[k] * d[k]; }
                double f = d[i - 1]; double g = Math.Sqrt(h); if (f > 0) g = -g;
                e[i] = scale * g; h -= f * g; d[i - 1] = f - g;
                for (int j = 0; j < i; j++) e[j] = 0.0;
                for (int j = 0; j < i; j++)
                {
                    f = d[j]; V[j][i] = f; g = e[j] + V[j][j] * f;
                    for (int k = j + 1; k <= i - 1; k++) { g += V[k][j] * d[k]; e[k] += V[k][j] * f; }
                    e[j] = g;
                }
                f = 0.0;
                for (int j = 0; j < i; j++) { e[j] /= h; f += e[j] * d[j]; }
                double hh = f / (h + h);
                for (int j = 0; j < i; j++) e[j] -= hh * d[j];
                for (int j = 0; j < i; j++)
                {
                    f = d[j]; g = e[j];
                    for (int k = j; k <= i - 1; k++) V[k][j] -= f * e[k] + g * d[k];
                    d[j] = V[i - 1][j]; V[i][j] = 0.0;
                }
            }
            d[i] = h;
        }
        for (int i = 0; i < n - 1; i++)
        {
            V[n - 1][i] = V[i][i]; V[i][i] = 1.0; double h = d[i + 1];
            if (h != 0.0)
            {
                for (int k = 0; k <= i; k++) d[k] = V[k][i + 1] / h;
                for (int j = 0; j <= i; j++)
                {
                    double g = 0.0;
                    for (int k = 0; k <= i; k++) g += V[k][i + 1] * V[k][j];
                    for (int k = 0; k <= i; k++) V[k][j] -= g * d[k];
                }
            }
            for (int k = 0; k <= i; k++) V[k][i + 1] = 0.0;
        }
        for (int j = 0; j < n; j++) { d[j] = V[n - 1][j]; V[n - 1][j] = 0.0; }
        V[n - 1][n - 1] = 1.0; e[0] = 0.0;
        // implicit QL
        for (int i = 1; i < n; i++) e[i - 1] = e[i];
        e[n - 1] = 0.0;
        double ff = 0.0, tst1 = 0.0, eps = Math.Pow(2.0, -52.0);
        for (int l = 0; l < n; l++)
        {
            tst1 = Math.Max(tst1, Math.Abs(d[l]) + Math.Abs(e[l]));
            int m = l; while (m < n) { if (Math.Abs(e[m]) <= eps * tst1) break; m++; }
            if (m >= n) m = n - 1;
            if (m > l)
            {
                int iter = 0;
                do
                {
                    if (++iter > 200) break;
                    double g = d[l]; double p = (d[l + 1] - g) / (2.0 * e[l]); double r = Hypot(p, 1.0); if (p < 0) r = -r;
                    d[l] = e[l] / (p + r); d[l + 1] = e[l] * (p + r);
                    double dl1 = d[l + 1]; double h = g - d[l];
                    for (int i = l + 2; i < n; i++) d[i] -= h;
                    ff += h;
                    p = d[m]; double c = 1.0, c2 = c, c3 = c; double el1 = e[l + 1]; double s = 0.0, s2 = 0.0;
                    for (int i = m - 1; i >= l; i--)
                    {
                        c3 = c2; c2 = c; s2 = s;
                        g = c * e[i]; h = c * p; r = Hypot(p, e[i]);
                        e[i + 1] = s * r; s = e[i] / r; c = p / r;
                        p = c * d[i] - s * g; d[i + 1] = h + s * (c * g + s * d[i]);
                        for (int k = 0; k < n; k++) { var vk = V[k]; h = vk[i + 1]; vk[i + 1] = s * vk[i] + c * h; vk[i] = c * vk[i] - s * h; }
                    }
                    p = -s * s2 * c3 * el1 * e[l] / dl1; e[l] = s * p; d[l] = c * p;
                } while (Math.Abs(e[l]) > eps * tst1);
            }
            d[l] += ff; e[l] = 0.0;
        }
        return (d, V);
    }
    static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);
}
