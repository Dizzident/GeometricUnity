using Phase632;
using Phase633;
using Phase654;

namespace Phase655;

/// <summary>
/// Control for the mechanism under test: a first-order action whose Einstein-type term comes from a background
/// one-form. S[T, w] = Sc( Omega_T T ^ T ^ F(w) ) on Cl(1,3), F = dw + w ^ w, T a Clifford-vector-valued one-form,
/// w a Clifford-bivector-valued one-form; expanded to quadratic order about T = c theta, w = 0. With T read as the
/// frame this is first-order gravity. Built with this study's blade arithmetic, not with the linked phase637 model.
/// </summary>
public static class FrameControl
{
    private static Dictionary<int, Fr> Mul(Geo g, Dictionary<int, Fr> a, Dictionary<int, Fr> b)
    {
        var r = new Dictionary<int, Fr>();
        foreach (var (ba, va) in a) foreach (var (bb, vb) in b) Tri.Acc(r, ba ^ bb, (Fr)g.BladeSign(ba, bb) * va * vb);
        return r;
    }

    private static readonly int[][] Perms = BuildPerms();
    private static int[][] BuildPerms()
    {
        var res = new List<int[]>();
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) for (int c = 0; c < 4; c++) for (int d = 0; d < 4; d++)
                    {
                        if (a == b || a == c || a == d || b == c || b == d || c == d) continue;
                        int[] p = [a, b, c, d];
                        int inv = 0;
                        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) if (p[i] > p[j]) inv++;
                        res.Add([a, b, c, d, (inv & 1) == 0 ? 1 : -1]);
                    }
        return res.ToArray();
    }

    public static Pencil Build(Geo g, Fr c, int sign)
    {
        var pairs = new List<(int, int)>();
        for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++) pairs.Add((a, b));
        var omegaT = new Dictionary<int, Fr> { [Tri.TangentMask] = Fr.One };
        Dictionary<int, Fr> Vecd(int a) => new() { [1 << Solder.TAx[a]] = Fr.One };
        Fr Quad(Fr[] xi, Fr[] v)
        {
            var theta = new Dictionary<int, Fr>[4]; var t = new Dictionary<int, Fr>[4]; var w = new Dictionary<int, Fr>[4];
            for (int mu = 0; mu < 4; mu++)
            {
                theta[mu] = Vecd(mu);
                t[mu] = []; w[mu] = [];
                for (int a = 0; a < 4; a++) Tri.Acc(t[mu], 1 << Solder.TAx[a], v[mu * 4 + a]);
                for (int p = 0; p < 6; p++) Tri.Acc(w[mu], (1 << Solder.TAx[pairs[p].Item1]) | (1 << Solder.TAx[pairs[p].Item2]), v[16 + mu * 6 + p]);
            }
            Fr total = Fr.Zero;
            foreach (var p in Perms)
            {
                Fr sg = (Fr)p[4];
                // 2 c Sc(Omega (theta t + t theta) xi w) + c^2 Sc(Omega theta theta w w)
                if (!xi[p[2]].IsZero && t[p[0]].Count + t[p[1]].Count > 0 && w[p[3]].Count > 0)
                {
                    var tt = Mul(g, theta[p[0]], t[p[1]]);
                    foreach (var (k, val) in Mul(g, t[p[0]], theta[p[1]])) Tri.Acc(tt, k, val);
                    var prod = Mul(g, Mul(g, omegaT, tt), w[p[3]]);
                    if (prod.TryGetValue(0, out var sc)) total += sg * c * xi[p[2]] * sc;
                }
                if (w[p[2]].Count > 0 && w[p[3]].Count > 0)
                {
                    var prod = Mul(g, Mul(g, Mul(g, omegaT, Mul(g, theta[p[0]], theta[p[1]])), w[p[2]]), w[p[3]]);
                    if (prod.TryGetValue(0, out var sc)) total += sg * c * c * sc;
                }
            }
            return (Fr)sign * total;
        }
        return new Pencil
        {
            Name = "control: frame-as-background first-order action Sc(Omega T^T^F(w)) about T = c theta" + (sign < 0 ? ", overall sign reversed" : ""),
            N = 40,
            Eval = xi => Controls.FromQuadratic(40, v => Quad(xi, v)),
        };
    }
}
