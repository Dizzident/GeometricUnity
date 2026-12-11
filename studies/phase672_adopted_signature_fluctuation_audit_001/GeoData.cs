using System.Numerics;
using P665;
using P671;

namespace P672;

using MV = Dictionary<int, Q>;

/// <summary>Y = Aff(4)/O(eta) with the tautological metric (e_i,e_j) = eta_ij, (S,S') = 4 (tr SS' - lambda tr S tr S'),
/// for a general diagonal eta (own construction; the linked phase671 class fixes eta = (+,-,-,-), the linked phase667
/// class fixes lambda = 1/5). Axis 3 is the distinguished base axis of the ray gauge: side S has eta = (+,-,-,-)
/// (axis 3 of norm -1), side T has eta = (-,-,-,+) (axis 3 of norm +1). Same basis, scales and conventions as phase671:
/// e_0..e_3 ; S_01..S_23 ; D_0, D_1, D_2 ; I ; K_01..K_23; Lambda(X)Y = (1/2)[X,Y]_m + U(X,Y).</summary>
public sealed class GeoData
{
    public const int NM = 14, NG = 20;
    public readonly string Side; public readonly int[] Eta; public readonly Q Lambda; public readonly Q[] Sc = new Q[NM];
    public readonly Q[][,] B5 = new Q[NG][,]; public readonly Q[,,] C = new Q[NG, NG, NG]; public readonly long[] G = new long[NM];
    public readonly Q[][,] Lam = new Q[NM][,], K = new Q[6][,]; public readonly string[] Names = new string[NG]; public readonly int[] FType = new int[NM];
    public readonly bool GramDiagonal = true, Consistent = true;

    public GeoData(string side, int[] eta, Q lambda)
    {
        Side = side; Eta = eta; Lambda = lambda; var raw = new List<Q[,]>(); int q = 0;
        for (int i = 0; i < 4; i++) { var a = new Q[5, 5]; a[i, 4] = 1; raw.Add(a); Names[q] = $"e{i}"; FType[q++] = 0; }
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) { var a = new Q[5, 5]; a[i, j] = 1; a[j, i] = eta[i] * eta[j]; raw.Add(a); Names[q] = $"S{i}{j}"; FType[q++] = 1; }
        for (int k = 0; k < 4; k++) { var a = new Q[5, 5]; for (int i = 0; i < 4; i++) a[i, i] = Geom.Diags[k][i]; raw.Add(a); Names[q] = k < 3 ? $"D{k}" : "I"; FType[q++] = k < 3 ? 1 : 2; }
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) { var a = new Q[5, 5]; a[i, j] = 1; a[j, i] = -eta[i] * eta[j]; raw.Add(a); Names[q++] = $"K{i}{j}"; }
        Q gI0 = (Q)16 * (Q.One - (Q)4 * lambda); if (gI0.IsZero) throw new InvalidOperationException("degenerate fibre metric");
        Q sI = new Q(gI0.D, 1); while ((gI0 * (sI / 2) * (sI / 2)).D.IsOne) sI = sI / 2;
        for (int a = 0; a < NM; a++) Sc[a] = a < 4 ? Q.One : a < 12 ? Q.F(1, 2) : a == 12 ? Q.F(1, 4) : sI;
        Q ScOf(int a) => a < NM ? Sc[a] : Q.One;
        for (int a = 0; a < NG; a++) { B5[a] = new Q[5, 5]; for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) B5[a][i, j] = raw[a][i, j] * ScOf(a); }
        Q[] Coords(Q[,] A)
        {
            var c = new List<Q>(); var half = Q.F(1, 2);
            for (int i = 0; i < 4; i++) c.Add(A[i, 4]);
            Q S(int i, int j) => (A[i, j] + (Q)(eta[i] * eta[j]) * A[j, i]) * half;
            Q Kc(int i, int j) => (A[i, j] - (Q)(eta[i] * eta[j]) * A[j, i]) * half;
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) c.Add(S(i, j));
            foreach (var d in Geom.Diags) { Q s = Q.Zero; int nn = 0; for (int i = 0; i < 4; i++) { s += (Q)d[i] * S(i, i); nn += d[i] * d[i]; } c.Add(s / nn); }
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) c.Add(Kc(i, j));
            return c.ToArray();
        }
        for (int a = 0; a < NG; a++)
            for (int b = 0; b < NG; b++)
            {
                var d = Lin.Comm(B5[a], B5[b]); var c = Coords(d); var rec = new Q[5, 5];
                for (int k = 0; k < NG; k++) if (!c[k].IsZero) for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) rec[i, j] += c[k] * raw[k][i, j];
                if (!Lin.IsZero(Lin.Sub(rec, d))) Consistent = false;
                for (int k = 0; k < NG; k++) C[a, b, k] = c[k] / ScOf(k);
            }
        Q Met(Q[,] x, Q[,] y)
        {
            Q s = Q.Zero; for (int i = 0; i < 4; i++) s += (Q)eta[i] * x[i, 4] * y[i, 4];
            Q txy = Q.Zero, tx = Q.Zero, ty = Q.Zero;
            for (int i = 0; i < 4; i++) { tx += x[i, i]; ty += y[i, i]; for (int j = 0; j < 4; j++) txy += x[i, j] * y[j, i]; }
            return s + (Q)4 * (txy - lambda * tx * ty);
        }
        for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++)
            {
                var g = Met(B5[a], B5[b]);
                if (a != b) { if (!g.IsZero) GramDiagonal = false; } else { if (!g.D.IsOne || g.IsZero) throw new InvalidOperationException("Gram not integral"); G[a] = (long)g.N; }
            }
        var hf = Q.F(1, 2);
        for (int a = 0; a < NM; a++) { Lam[a] = new Q[NM, NM]; for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++) Lam[a][c, b] = hf * C[a, b, c] + hf * (C[c, a, b] * (Q)G[b] + C[c, b, a] * (Q)G[a]) / (Q)G[c]; }
        for (int k = 0; k < 6; k++) { K[k] = new Q[NM, NM]; for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++) K[k][c, b] = C[NM + k, b, c]; }
        // torsion-free, metric, reductive
        for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++) if (Lam[a][c, b] - Lam[b][c, a] != C[a, b, c]) Consistent = false;
        foreach (var A in K.Concat(Lam)) for (int c = 0; c < NM; c++) for (int b = 0; b < NM; b++) if (!((Q)G[c] * A[c, b] + (Q)G[b] * A[b, c]).IsZero) Consistent = false;
    }
    /// <summary>Entry-by-entry agreement with the linked phase671 geometry (same eta).</summary>
    public bool SameAs(Geom g)
    {
        if (!G.SequenceEqual(g.G)) return false;
        for (int a = 0; a < NG; a++) for (int b = 0; b < NG; b++) for (int c = 0; c < NG; c++) if (C[a, b, c] != g.C[a, b, c]) return false;
        for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++) if (Lam[a][b, c] != g.Lam[a][b, c]) return false;
        for (int k = 0; k < 6; k++) for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++) if (K[k][b, c] != g.K[k][b, c]) return false;
        return true;
    }

    // ---------------- curvature of the Levi-Civita spin connection with the tables of a frame (own code)
    public static MV Mul(Frame f, MV x, MV y, Q coef, MV? acc = null)
    {
        acc ??= new MV();
        foreach (var (I, u) in x) foreach (var (J, v) in y) { var c = u * v * coef * (Q)f.Coef(I, J); int k = I ^ J; var s = (acc.TryGetValue(k, out var o) ? o : Q.Zero) + c; if (s.IsZero) acc.Remove(k); else acc[k] = s; }
        return acc;
    }
    public static void AddTo(MV acc, MV x, Q coef) { foreach (var (k, v) in x) { var s = (acc.TryGetValue(k, out var o) ? o : Q.Zero) + v * coef; if (s.IsZero) acc.Remove(k); else acc[k] = s; } }
    /// <summary>s(A) = (1/2) sum_{c&lt;d} (A^c_d / G_d^2) e_cd, so that [s(A), G_f] = G_d A^d_f.</summary>
    public static MV Spin(Frame f, Q[,] A) { var r = new MV(); for (int c = 0; c < NM; c++) for (int d = c + 1; d < NM; d++) if (!A[c, d].IsZero) r[(1 << c) | (1 << d)] = A[c, d] / (Q)(2 * f.Sq[d]); return r; }
    /// <summary>E3A(F_B)_j = - sum_{a&lt;b} g^a g^b {G_j G_a G_b, F_ab}, F_ab = [B_a,B_b] - C_ab^c B_c - C_ab^k s(K_k), B_a = s(Lambda(e_a)).</summary>
    public MV[] OperatorOnBackgroundCurvature(Frame f)
    {
        var B = Lam.Select(a => Spin(f, a)).ToArray(); var sk = K.Select(a => Spin(f, a)).ToArray(); var res = new MV[NM]; for (int j = 0; j < NM; j++) res[j] = new MV();
        for (int a = 0; a < NM; a++)
            for (int b = a + 1; b < NM; b++)
            {
                var F = new MV(); Mul(f, B[a], B[b], Q.One, F); Mul(f, B[b], B[a], -Q.One, F);
                for (int c = 0; c < NM; c++) if (!C[a, b, c].IsZero) AddTo(F, B[c], -C[a, b, c]);
                for (int k = 0; k < 6; k++) if (!C[a, b, NM + k].IsZero) AddTo(F, sk[k], -C[a, b, NM + k]);
                if (F.Count == 0) continue;
                for (int j = 0; j < NM; j++)
                {
                    if (j == a || j == b) continue;
                    var (m, x) = SOp.Gam3(f, j, a, b); var g3 = new MV { [m] = (Q)x }; var w = -Q.One / (Q)(G[a] * G[b]);
                    Mul(f, g3, F, w, res[j]); Mul(f, F, g3, w, res[j]);
                }
            }
        return res;
    }
}
