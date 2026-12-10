using Phase633;
using Phase637;

namespace Phase654;

/// <summary>Known-answer pencils run through the same analyser.</summary>
public static class Controls
{
    private static readonly int[] Eta = Solder.Eta;

    public static Fr[,] FromQuadratic(int n, Func<Fr[], Fr> q)
    {
        var p = new Fr[n, n];
        var diag = new Fr[n];
        Fr[] Unit(int i, int j) { var v = new Fr[n]; for (int k = 0; k < n; k++) v[k] = Fr.Zero; v[i] += Fr.One; if (j != i) v[j] += Fr.One; return v; }
        for (int i = 0; i < n; i++) { diag[i] = q(Unit(i, i)); p[i, i] = diag[i]; }
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++) { var v = Ex.F(1, 2) * (q(Unit(i, j)) - diag[i] - diag[j]); p[i, j] = v; p[j, i] = v; }
        return p;
    }

    private static Fr[,] Sym4(Fr[] h, int off)
    {
        var s = new Fr[4, 4];
        for (int k = 0; k < 10; k++) { var (a, b) = Solder.HPairs[k]; s[a, b] = h[off + k]; s[b, a] = h[off + k]; }
        return s;
    }

    public static Fr USq(Fr[] xi) => xi[0] * xi[0] - xi[1] * xi[1] - xi[2] * xi[2] - xi[3] * xi[3];

    /// <summary>Second-order linearised gravity: u h.h - 2 (xi.h).(xi.h) + 2 (xi.h.xi) tr h - u (tr h)^2 (transverse-traceless part = +u).</summary>
    public static Fr QEh(Fr[] xi, Fr[,] h)
    {
        Fr u = USq(xi), hh = Fr.Zero, vv = Fr.Zero, s = Fr.Zero, tr = Fr.Zero;
        for (int n = 0; n < 4; n++)
        {
            Fr v = Fr.Zero;
            for (int m = 0; m < 4; m++)
            {
                v += (Fr)Eta[m] * xi[m] * h[m, n];
                hh += (Fr)(Eta[m] * Eta[n]) * h[m, n] * h[m, n];
                s += (Fr)(Eta[m] * Eta[n]) * xi[m] * xi[n] * h[m, n];
            }
            vv += (Fr)Eta[n] * v * v;
            tr += (Fr)Eta[n] * h[n, n];
        }
        return u * hh - (Fr)2 * vv + (Fr)2 * s * tr - u * tr * tr;
    }

    public static Fr QFpMass(Fr[,] h)
    {
        Fr hh = Fr.Zero, tr = Fr.Zero;
        for (int n = 0; n < 4; n++) { tr += (Fr)Eta[n] * h[n, n]; for (int m = 0; m < 4; m++) hh += (Fr)(Eta[m] * Eta[n]) * h[m, n] * h[m, n]; }
        return hh - tr * tr;
    }

    public static Fr[,] HRotation(Fr[,] m)
    {
        var l = Mx.Zero(10);
        for (int hc = 0; hc < 10; hc++)
        {
            var (p, q) = Solder.HPairs[hc];
            var hs = Mx.Zero(4); hs[p, q] = Fr.One; hs[q, p] = Fr.One;
            for (int hr = 0; hr < 10; hr++)
            {
                var (b, nu) = Solder.HPairs[hr];
                Fr s = Fr.Zero;
                for (int mu = 0; mu < 4; mu++) s -= m[mu, b] * hs[mu, nu] + m[mu, nu] * hs[b, mu];
                l[hr, hc] = s;
            }
        }
        return l;
    }

    public static Fr[,] BlockDiag(params Fr[][,] blocks)
    {
        int n = blocks.Sum(b => b.GetLength(0));
        var r = Mx.Zero(n);
        int off = 0;
        foreach (var b in blocks) { int k = b.GetLength(0); for (int i = 0; i < k; i++) for (int j = 0; j < k; j++) r[off + i, off + j] = b[i, j]; off += k; }
        return r;
    }

    public static Pencil SecondOrderGravity() => new()
    {
        Name = "control: second-order linearised gravity", N = 10,
        Eval = xi => FromQuadratic(10, h => QEh(xi, Sym4(h, 0))),
        Rot12 = HRotation(Solder.Generator(1, 2)),
    };

    /// <summary>
    /// Auxiliary-field form of a curvature-squared system: L = (1/2)[ q(h+f) - q(f) + mu M(f) ], i.e. the block form
    /// [[E, E], [E, mu M]]; equivalent to a massless spin-2 plus a massive spin-2 of the opposite sign.
    /// </summary>
    public static Pencil CurvatureSquaredAuxiliary(Fr mu)
    {
        var rot = HRotation(Solder.Generator(1, 2));
        return new Pencil
        {
            Name = "control: auxiliary-field form of a curvature-squared system", N = 20,
            Eval = xi => FromQuadratic(20, v =>
            {
                var h = Sym4(v, 0); var f = Sym4(v, 10);
                var sum = new Fr[4, 4];
                for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) sum[a, b] = h[a, b] + f[a, b];
                return QEh(xi, sum) - QEh(xi, f) + mu * QFpMass(f);
            }),
            Rot12 = BlockDiag(rot, rot),
        };
    }

    /// <summary>First-order massive vector: fields F_{mu nu} (6) and A_mu (4); L = -(1/2) F.(dA) + (1/4) F.F + (m2/2) A.A.</summary>
    public static Pencil FirstOrderMassiveVector(Fr m2, int sign = 1)
    {
        var pairs = new List<(int, int)>();
        for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++) pairs.Add((a, b));
        return new Pencil
        {
            Name = sign > 0 ? "control: first-order massive vector" : "control: first-order massive vector, overall sign reversed", N = 10,
            Eval = xi =>
            {
                var p = Mx.Zero(10);
                for (int k = 0; k < 6; k++)
                {
                    var (a, b) = pairs[k];
                    Fr w = (Fr)(Eta[a] * Eta[b] * sign);
                    p[k, k] = w;
                    p[k, 6 + b] += -w * xi[a]; p[6 + b, k] += -w * xi[a];
                    p[k, 6 + a] += w * xi[b]; p[6 + a, k] += w * xi[b];
                }
                for (int a = 0; a < 4; a++) p[6 + a, 6 + a] = (Fr)(sign * Eta[a]) * m2;
                return p;
            },
        };
    }

    /// <summary>Same normalisation rule as phase637/phase644 (the coefficient 1 or -i that makes the term real).</summary>
    private static Term Auto(Alg alg, int m1, int m2, int m3, int[] g, int[] w)
    {
        var raw = new Term(m1, m2, m3, Phase632.Gi.One);
        var inG = new bool[alg.Dim];
        foreach (int j in g) inG[j] = true;
        for (int a = 0; a < w.Length; a++)
            for (int b = a + 1; b < w.Length; b++)
            {
                int j = w[a] ^ w[b] ^ m1 ^ m2 ^ m3;
                if (!inG[j]) continue;
                var v = Member.TermVal(alg, raw, alg.F(w[a]), alg.F(w[b]), alg.F(j)) - Member.TermVal(alg, raw, alg.F(w[b]), alg.F(w[a]), alg.F(j));
                if (v.IsZero) continue;
                return v.Im == 0 ? raw : new Term(m1, m2, m3, new Phase632.Gi(0, -1));
            }
        return raw;
    }

    /// <summary>First-order gravity (frame + Lorentz connection) from the linked phase637 model on Cl(1,3): H(k) = [[Q, C(k)],[C(k)^T, 0]].</summary>
    public static Pencil FirstOrderGravity(int sign)
    {
        var alg = new Alg(1, 3, [0, 1, 2, 3]);
        int[] g13 = alg.Blades(b => Alg.Deg(b) == 2), w13 = alg.Blades(b => Alg.Deg(b) == 1);
        var mem = new Member("EC", alg, [Auto(alg, alg.Full, 0, 0, g13, w13)], g13, w13);
        var qm = new QuadModel(mem);
        var (q, c) = qm.Dense();
        int na = qm.Na, nh = qm.Nh, n = na + nh;
        return new Pencil
        {
            Name = sign > 0 ? "control: first-order gravity (phase637 linked model)" : "control: first-order gravity, overall sign reversed", N = n,
            Eval = xi =>
            {
                var p = Mx.Zero(n);
                for (int i = 0; i < na; i++)
                {
                    for (int j = 0; j < na; j++) p[i, j] = (Fr)(int)(sign * q[i, j]);
                    for (int j = 0; j < nh; j++)
                    {
                        Fr s = Fr.Zero;
                        for (int r = 0; r < 4; r++) if (c[r][i, j] != 0) s += (Fr)(int)(sign * c[r][i, j]) * xi[r];
                        p[i, na + j] = s; p[na + j, i] = s;
                    }
                }
                return p;
            },
        };
    }
}
