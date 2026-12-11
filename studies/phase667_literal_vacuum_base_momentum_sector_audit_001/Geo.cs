using System.Numerics;
using P665;

namespace P667;

/// <summary>Y = Aff(4)/O(eta) at lambda = 1/5, L = 1, for a GENERAL diagonal eta (phase665 fixes eta = (+,-,-,-)).
/// aff(4) as 5x5 matrices [[M,b],[0,0]]. Basis of m: e_0..e_3 ; S_01,S_02,S_03,S_12,S_13,S_23 ; D_0,D_1,D_2 ; I, with
/// S_ij = E_ij + eta_i eta_j E_ji, D_0 = diag(1,-1,0,0), D_1 = diag(1,1,-2,0), D_2 = diag(1,1,1,-3); then
/// K_ij = E_ij - eta_i eta_j E_ji (order 01,02,03,12,13,23). Every basis element is multiplied by a scale sc_a.
/// Metric: (e_i,e_j) = eta_ij, (S,S') = 4 (tr SS' - (1/5) tr S tr S').
/// Lambda(X)Y = (1/2)[X,Y]_m + U(X,Y); R(X,Y) = [Lambda X, Lambda Y] - Lambda([X,Y]_m) - ad([X,Y]_h).
/// Axis 3 is the distinguished axis (ray p = omega theta^3).</summary>
public sealed class Geo
{
    public const int NM = 14, NG = 20;
    public static readonly int[][] Diags = { new[] { 1, -1, 0, 0 }, new[] { 1, 1, -2, 0 }, new[] { 1, 1, 1, -3 }, new[] { 1, 1, 1, 1 } };
    public static readonly Q[] DefaultScale = Enumerable.Range(0, NM).Select(a => a < 4 ? Q.One : a < 13 ? Q.F(1, 2) : Q.F(5, 4)).ToArray();
    public readonly string Side; public readonly int[] Eta; public readonly Q[] Sc;
    public readonly Q[][,] B5 = new Q[NG][,];
    public readonly string[] Names = new string[NG];
    public readonly Q[,,] C = new Q[NG, NG, NG];
    public readonly long[] G = new long[NM];
    public readonly Q[][,] Lam = new Q[NM][,], K = new Q[6][,];
    public readonly int[] W = new int[NM];
    public static readonly int[] Piece = { 0, 0, 0, 1, 2, 2, 3, 2, 3, 3, 2, 2, 4, 5 };
    public readonly Q[] Nu = new Q[NM], Tr = new Q[NM];
    public readonly bool GramDiagonal = true, BasisOk = true;

    public Geo(string side, int[] eta, Q[]? scale = null)
    {
        Side = side; Eta = eta; Sc = scale ?? DefaultScale;
        var raw = new List<Q[,]>(); int q = 0;
        for (int i = 0; i < 4; i++) { var a = new Q[5, 5]; a[i, 4] = 1; raw.Add(a); Names[q++] = $"e{i}"; W[q - 1] = 1 << i; }
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) { var a = new Q[5, 5]; a[i, j] = 1; a[j, i] = eta[i] * eta[j]; raw.Add(a); Names[q++] = $"S{i}{j}"; W[q - 1] = (1 << i) | (1 << j); }
        for (int k = 0; k < 4; k++) { var a = new Q[5, 5]; for (int i = 0; i < 4; i++) a[i, i] = Diags[k][i]; raw.Add(a); Names[q++] = k < 3 ? $"D{k}" : "I"; }
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) { var a = new Q[5, 5]; a[i, j] = 1; a[j, i] = -eta[i] * eta[j]; raw.Add(a); Names[q++] = $"K{i}{j}"; }
        Q ScOf(int a) => a < NM ? Sc[a] : Q.One;
        for (int a = 0; a < NG; a++) { B5[a] = new Q[5, 5]; for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) B5[a][i, j] = raw[a][i, j] * ScOf(a); }
        for (int a = 0; a < NG; a++)
            for (int b = 0; b < NG; b++)
            {
                var d = Lin.Comm(B5[a], B5[b]); var c = Coords(d);
                var rec = new Q[5, 5];
                for (int k = 0; k < NG; k++) if (!c[k].IsZero) for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) rec[i, j] += c[k] * raw[k][i, j];
                if (!Lin.IsZero(Lin.Sub(rec, d))) BasisOk = false;
                for (int k = 0; k < NG; k++) C[a, b, k] = c[k] / ScOf(k);
            }
        // Gram from the definition of the metric
        Q Met(Q[,] x, Q[,] y)
        {
            Q s = Q.Zero; for (int i = 0; i < 4; i++) s += (Q)eta[i] * x[i, 4] * y[i, 4];
            Q txy = Q.Zero, tx = Q.Zero, ty = Q.Zero;
            for (int i = 0; i < 4; i++) { tx += x[i, i]; ty += y[i, i]; for (int j = 0; j < 4; j++) txy += x[i, j] * y[j, i]; }
            return s + (Q)4 * (txy - Q.F(1, 5) * tx * ty);
        }
        for (int a = 0; a < NM; a++)
            for (int b = 0; b < NM; b++)
            {
                var g = Met(B5[a], B5[b]);
                if (a != b) { if (!g.IsZero) GramDiagonal = false; }
                else { if (!g.D.IsOne || g.IsZero) throw new InvalidOperationException("Gram not integral"); G[a] = (long)g.N; }
            }
        var half = Q.F(1, 2);
        for (int a = 0; a < NM; a++)
        {
            Lam[a] = new Q[NM, NM];
            for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++)
                    Lam[a][c, b] = half * C[a, b, c] + half * (C[c, a, b] * (Q)G[b] + C[c, b, a] * (Q)G[a]) / (Q)G[c];
        }
        for (int k = 0; k < 6; k++) { K[k] = new Q[NM, NM]; for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++) K[k][c, b] = C[NM + k, b, c]; }
        for (int a = 0; a < NM; a++) { Nu[a] = B5[a][3, 3]; Q t = Q.Zero; for (int i = 0; i < 4; i++) t += B5[a][i, i]; Tr[a] = t; }
    }

    public Q[] Coords(Q[,] A)
    {
        var c = new List<Q>(); var half = Q.F(1, 2);
        for (int i = 0; i < 4; i++) c.Add(A[i, 4]);
        Q S(int i, int j) => (A[i, j] + (Q)(Eta[i] * Eta[j]) * A[j, i]) * half;
        Q Kc(int i, int j) => (A[i, j] - (Q)(Eta[i] * Eta[j]) * A[j, i]) * half;
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) c.Add(S(i, j));
        foreach (var d in Diags) { Q s = Q.Zero; int nn = 0; for (int i = 0; i < 4; i++) { s += (Q)d[i] * S(i, i); nn += d[i] * d[i]; } c.Add(s / nn); }
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) c.Add(Kc(i, j));
        return c.ToArray();
    }
    /// <summary>The 4x4 linear block of the scaled basis element a.</summary>
    public Q[,] M4(int a) { var m = new Q[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) m[i, j] = B5[a][i, j]; return m; }

    public Q[,] Rmat(int a, int b)
    {
        var m = Lin.Comm(Lam[a], Lam[b]);
        for (int c = 0; c < NM; c++) { var f = C[a, b, c]; if (!f.IsZero) for (int i = 0; i < NM; i++) for (int j = 0; j < NM; j++) m[i, j] -= f * Lam[c][i, j]; }
        for (int k = 0; k < 6; k++) { var f = C[a, b, NM + k]; if (!f.IsZero) for (int i = 0; i < NM; i++) for (int j = 0; j < NM; j++) m[i, j] -= f * K[k][i, j]; }
        return m;
    }
    public bool TorsionFree()
    {
        for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++) if (Lam[a][c, b] - Lam[b][c, a] != C[a, b, c]) return false;
        return true;
    }
    public bool MetricCompatible()
    {
        foreach (var A in K.Concat(Lam)) for (int c = 0; c < NM; c++) for (int b = 0; b < NM; b++) if (!((Q)G[c] * A[c, b] + (Q)G[b] * A[b, c]).IsZero) return false;
        return true;
    }
    /// <summary>Ricci tensor Ric[b,c] = sum_a R(e_a,e_b)^a_c; returns the common ratio Ric/g if it is Einstein, else null.</summary>
    public Q? EinsteinConstant()
    {
        var ric = new Q[NM, NM];
        for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++) { var r = Rmat(a, b); for (int c = 0; c < NM; c++) ric[b, c] += r[a, c]; }
        Q? k = null;
        for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++)
            {
                if (b != c) { if (!ric[b, c].IsZero) return null; continue; }
                var v = ric[b, b] / (Q)G[b]; if (k == null) k = v; else if (k.Value != v) return null;
            }
        return k;
    }
    public Q NormInv(Q[] cov1, Q[] cov2) { Q s = Q.Zero; for (int a = 0; a < NM; a++) s += cov1[a] * cov2[a] / (Q)G[a]; return s; }
    public static (long[,] A, long D) IntScaled(Q[,] A)
    {
        BigInteger d = BigInteger.One; foreach (var x in A) d = d * x.D / BigInteger.GreatestCommonDivisor(d, x.D);
        int n = A.GetLength(0); var m = new long[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = (long)(A[i, j].N * (d / A[i, j].D));
        return (m, (long)d);
    }
}
