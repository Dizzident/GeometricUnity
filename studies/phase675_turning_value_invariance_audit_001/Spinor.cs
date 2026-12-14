// Phase675 - plain-spinor control: the operator D = sum_a gamma^a (X_a + s(Lambda(f_a))) on the 128-component spinors
// of Y (geometry, frame and gamma matrices of phase674, linked), reduced on the ray p = om theta^r, r = 3, exactly as
// the fermionic operator of phase674 was (same replacement of the transverse derivative by equivariance):
//   P_D = s g(nu) + sig g(tr) + y gamma^{e_r} + C_D + C_K,
//   C_D = sum_m gamma^m s(Lambda_m),   C_K = - sum_{i != r} g(nu_i) s(K_ir) / (K_ir)^r_i,   g(v) = sum_a v_a gamma^a.
// All little-group spins together (no decomposition): 128 x 128 rational matrices.
using System.Numerics;
using P665;
using P666;
using P674;

namespace P675;

public sealed class SpinorControl
{
    public const int NS = Geo.NS;
    public readonly RatMat A, AI, B, K0, One; public readonly RatMat[] Stab;
    public static RatMat FromLong(long[] d, long den) { var m = new BigInteger[NS, NS]; for (int i = 0; i < NS; i++) for (int j = 0; j < NS; j++) m[i, j] = d[i * NS + j]; return new RatMat(m, den); }
    public static RatMat FromMon(Mon mon) { var d = new long[NS * NS]; Geo.AddMon(d, mon, 1); return FromLong(d, 1); }
    public static RatMat Cov(Geo geo, Q[] v) => RatMat.Lin(Enumerable.Range(0, 14).Where(a => !v[a].IsZero).Select(a => (v[a], FromMon(geo.Up[a]))).ToArray());
    public static Q? ScalarOf(RatMat m) { var c = new Q(m.Num[0, 0], m.D); for (int i = 0; i < m.N; i++) for (int j = 0; j < m.N; j++) if (new Q(m.Num[i, j], m.D) != (i == j ? c : Q.Zero)) return null; return c; }
    public static Q Trace(RatMat m) { BigInteger t = 0; for (int i = 0; i < m.N; i++) t += m.Num[i, i]; return new Q(t, m.D); }

    public SpinorControl(Geo geo, int r)
    {
        var F = geo.F; var nu = new Q[14]; var tr = new Q[14];
        for (int a = 0; a < 14; a++) { nu[a] = F[a][r, r]; Q t = Q.Zero; for (int i = 0; i < 4; i++) t += F[a][i, i]; tr[a] = t; }
        A = Cov(geo, nu); AI = Cov(geo, tr); B = FromMon(geo.Up[Geo.FrE[r]]);
        var terms = new List<(Q, RatMat)>();
        for (int m = 0; m < 14; m++) { var s = geo.SpinOf(geo.Lam[m], out long den); terms.Add((Q.One, FromMon(geo.Up[m]) * FromLong(s, den))); }
        for (int i = 0; i < 4; i++)
        {
            if (i == r) continue; int k = geo.KIdx(i, r); var kri = F[14 + k][r, i]; var nui = Enumerable.Range(0, 14).Select(a => F[a][r, i]).ToArray();
            var s = geo.SpinOf(geo.K[k], out long den); terms.Add((-(Q.One / kri), Cov(geo, nui) * FromLong(s, den)));
        }
        K0 = RatMat.Lin(terms.ToArray());
        Stab = Enumerable.Range(0, 6).Where(k => Geo.KPairs[k].i != r && Geo.KPairs[k].j != r).Select(k => { var s = geo.SpinOf(geo.K[k], out long den); return FromLong(s, den); }).ToArray();
        var id = new BigInteger[NS, NS]; for (int i = 0; i < NS; i++) id[i, i] = 1; One = new RatMat(id, 1);
    }
}
