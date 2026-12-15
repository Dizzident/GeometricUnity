namespace P681;

/// <summary>FLOATING POINT ONLY. Eigenvalues of a real square matrix (Householder reduction to Hessenberg form, then
/// the shifted QR iteration with deflation in its classical form) and a dense solver. Everything computed here is a
/// labelled side note: no verdict rests on it. Self-checks: the sum and the sum of squares of the eigenvalues against
/// the traces of the matrix and of its square.</summary>
public static class Eig
{
    public sealed class Result { public double[] Re = Array.Empty<double>(), Im = Array.Empty<double>(); public bool Converged; public double TraceDefect, Trace2Defect; }

    public static double[,] Hessenberg(double[,] a0)
    {
        int n = a0.GetLength(0); var a = (double[,])a0.Clone(); var v = new double[n];
        for (int k = 0; k + 2 < n; k++)
        {
            double alpha = 0; for (int i = k + 1; i < n; i++) alpha += a[i, k] * a[i, k];
            alpha = Math.Sqrt(alpha); if (alpha == 0.0) continue;
            if (a[k + 1, k] > 0) alpha = -alpha;
            for (int i = 0; i < n; i++) v[i] = 0; for (int i = k + 1; i < n; i++) v[i] = a[i, k]; v[k + 1] -= alpha;
            double vn = 0; for (int i = k + 1; i < n; i++) vn += v[i] * v[i]; if (vn == 0.0) continue;
            double beta = 2.0 / vn;
            // A <- (1 - beta v v^t) A
            for (int j = k; j < n; j++) { double s = 0; for (int i = k + 1; i < n; i++) s += v[i] * a[i, j]; s *= beta; if (s != 0.0) for (int i = k + 1; i < n; i++) a[i, j] -= s * v[i]; }
            // A <- A (1 - beta v v^t)
            for (int i = 0; i < n; i++) { double s = 0; for (int j = k + 1; j < n; j++) s += a[i, j] * v[j]; s *= beta; if (s != 0.0) for (int j = k + 1; j < n; j++) a[i, j] -= s * v[j]; }
            a[k + 1, k] = alpha; for (int i = k + 2; i < n; i++) a[i, k] = 0.0;
        }
        return a;
    }

    static double Sign(double a, double b) => b >= 0 ? Math.Abs(a) : -Math.Abs(a);

    /// <summary>Eigenvalues of an upper Hessenberg matrix (destroyed). Indices are shifted by one internally.</summary>
    static bool Hqr(double[,] h, int n, double[] wr, double[] wi)
    {
        var a = new double[n + 1][]; for (int i = 1; i <= n; i++) { a[i] = new double[n + 1]; for (int j = 1; j <= n; j++) a[i][j] = h[i - 1, j - 1]; }
        a[0] = new double[n + 1];
        int nn, m, l, k, j2, its, i2, mmin; double z, y, x, w, v, u, t, s, r, q, p, anorm = 0.0;
        for (i2 = 1; i2 <= n; i2++) for (j2 = Math.Max(i2 - 1, 1); j2 <= n; j2++) anorm += Math.Abs(a[i2][j2]);
        nn = n; t = 0.0; p = q = r = z = 0.0;
        while (nn >= 1)
        {
            its = 0;
            do
            {
                for (l = nn; l >= 2; l--)
                {
                    s = Math.Abs(a[l - 1][l - 1]) + Math.Abs(a[l][l]); if (s == 0.0) s = anorm;
                    if (Math.Abs(a[l][l - 1]) + s == s) { a[l][l - 1] = 0.0; break; }
                }
                x = a[nn][nn];
                if (l == nn) { wr[nn - 1] = x + t; wi[nn - 1] = 0.0; nn--; }
                else
                {
                    y = a[nn - 1][nn - 1]; w = a[nn][nn - 1] * a[nn - 1][nn];
                    if (l == nn - 1)
                    {
                        p = 0.5 * (y - x); q = p * p + w; z = Math.Sqrt(Math.Abs(q)); x += t;
                        if (q >= 0.0)
                        {
                            z = p + Sign(z, p); wr[nn - 2] = wr[nn - 1] = x + z; if (z != 0.0) wr[nn - 1] = x - w / z;
                            wi[nn - 2] = wi[nn - 1] = 0.0;
                        }
                        else { wr[nn - 2] = wr[nn - 1] = x + p; wi[nn - 1] = z; wi[nn - 2] = -z; }
                        nn -= 2;
                    }
                    else
                    {
                        if (its == 120) return false;
                        if (its > 0 && its % 10 == 0)
                        {
                            t += x; for (i2 = 1; i2 <= nn; i2++) a[i2][i2] -= x;
                            s = Math.Abs(a[nn][nn - 1]) + Math.Abs(a[nn - 1][nn - 2]); y = x = 0.75 * s; w = -0.4375 * s * s;
                        }
                        ++its;
                        for (m = nn - 2; m >= l; m--)
                        {
                            z = a[m][m]; r = x - z; s = y - z;
                            p = (r * s - w) / a[m + 1][m] + a[m][m + 1]; q = a[m + 1][m + 1] - z - r - s; r = a[m + 2][m + 1];
                            s = Math.Abs(p) + Math.Abs(q) + Math.Abs(r); p /= s; q /= s; r /= s;
                            if (m == l) break;
                            u = Math.Abs(a[m][m - 1]) * (Math.Abs(q) + Math.Abs(r));
                            v = Math.Abs(p) * (Math.Abs(a[m - 1][m - 1]) + Math.Abs(z) + Math.Abs(a[m + 1][m + 1]));
                            if (u + v == v) break;
                        }
                        for (i2 = m + 2; i2 <= nn; i2++) { a[i2][i2 - 2] = 0.0; if (i2 != m + 2) a[i2][i2 - 3] = 0.0; }
                        for (k = m; k <= nn - 1; k++)
                        {
                            if (k != m)
                            {
                                p = a[k][k - 1]; q = a[k + 1][k - 1]; r = 0.0; if (k != nn - 1) r = a[k + 2][k - 1];
                                if ((x = Math.Abs(p) + Math.Abs(q) + Math.Abs(r)) != 0.0) { p /= x; q /= x; r /= x; }
                            }
                            if ((s = Sign(Math.Sqrt(p * p + q * q + r * r), p)) != 0.0)
                            {
                                if (k == m) { if (l != m) a[k][k - 1] = -a[k][k - 1]; }
                                else a[k][k - 1] = -s * x;
                                p += s; x = p / s; y = q / s; z = r / s; q /= p; r /= p;
                                var ak = a[k]; var ak1 = a[k + 1]; var ak2 = k != nn - 1 ? a[k + 2] : a[0];
                                for (j2 = k; j2 <= nn; j2++)
                                {
                                    p = ak[j2] + q * ak1[j2];
                                    if (k != nn - 1) { p += r * ak2[j2]; ak2[j2] -= p * z; }
                                    ak1[j2] -= p * y; ak[j2] -= p * x;
                                }
                                mmin = nn < k + 3 ? nn : k + 3;
                                for (i2 = l; i2 <= mmin; i2++)
                                {
                                    var ai = a[i2]; p = x * ai[k] + y * ai[k + 1];
                                    if (k != nn - 1) { p += z * ai[k + 2]; ai[k + 2] -= p * r; }
                                    ai[k + 1] -= p * q; ai[k] -= p;
                                }
                            }
                        }
                    }
                }
            } while (l < nn - 1);
        }
        return true;
    }

    public static Result Values(double[,] a)
    {
        int n = a.GetLength(0); var res = new Result { Re = new double[n], Im = new double[n] };
        double tr = 0, tr2 = 0, scale = 0; for (int i = 0; i < n; i++) { tr += a[i, i]; for (int j = 0; j < n; j++) { tr2 += a[i, j] * a[j, i]; scale += a[i, j] * a[i, j]; } }
        var h = Hessenberg(a); res.Converged = Hqr(h, n, res.Re, res.Im);
        double s1 = 0, s2 = 0; for (int i = 0; i < n; i++) { s1 += res.Re[i]; s2 += res.Re[i] * res.Re[i] - res.Im[i] * res.Im[i]; }
        scale = Math.Sqrt(scale) + 1e-300; res.TraceDefect = Math.Abs(s1 - tr) / scale; res.Trace2Defect = Math.Abs(s2 - tr2) / (scale * scale);
        return res;
    }

    /// <summary>Solves A X = B by elimination with partial pivoting (A, B destroyed); returns false if a pivot vanishes.</summary>
    public static bool Solve(double[][] a, double[][] b)
    {
        int n = a.Length, m = b[0].Length;
        for (int c = 0; c < n; c++)
        {
            int pv = c; double best = Math.Abs(a[c][c]); for (int i = c + 1; i < n; i++) { double v = Math.Abs(a[i][c]); if (v > best) { best = v; pv = i; } }
            if (best == 0.0 || !double.IsFinite(best)) return false;
            if (pv != c) { (a[c], a[pv]) = (a[pv], a[c]); (b[c], b[pv]) = (b[pv], b[c]); }
            double inv = 1.0 / a[c][c]; var ac = a[c]; var bc = b[c];
            for (int i = c + 1; i < n; i++)
            {
                double f = a[i][c] * inv; if (f == 0.0) continue; var ai = a[i]; var bi = b[i];
                for (int t = c + 1; t < n; t++) ai[t] -= f * ac[t];
                for (int t = 0; t < m; t++) bi[t] -= f * bc[t];
            }
        }
        for (int i = n - 1; i >= 0; i--)
        {
            var bi = b[i]; var ai = a[i];
            for (int t = i + 1; t < n; t++) { double f = ai[t]; if (f == 0.0) continue; var bt = b[t]; for (int c = 0; c < m; c++) bi[c] -= f * bt[c]; }
            double inv = 1.0 / ai[i]; for (int c = 0; c < m; c++) bi[c] *= inv;
        }
        return true;
    }
}
