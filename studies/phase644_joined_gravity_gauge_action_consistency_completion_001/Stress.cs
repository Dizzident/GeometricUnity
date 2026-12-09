using Phase633;
using Phase639;
using Phase640;

namespace Phase644;

/// <summary>First jet of the gauge field and of the dressed form at a point. DA[mu][nu] = d_mu A_nu, DM[mu] = d_mu M.</summary>
public sealed class YJet
{
    public Fr[][,] A = new Fr[4][,];
    public Fr[][][,] DA = new Fr[4][][,];
    public Fr[,] M = new Fr[0, 0];
    public Fr[][,] DM = new Fr[4][,];
}

/// <summary>Frame-independent contractions: W = M_ad(F_mn, F_rs), U = tr(M^-1 D_m M M^-1 D_n M).</summary>
public sealed class Tables
{
    public Fr[,,,] W = new Fr[4, 4, 4, 4];
    public Fr[,] U = new Fr[4, 4];
}

/// <summary>
/// The gauge/coset Lagrangian density with a dynamical frame, as a function of the INVERSE frame E^mu_a:
///   L = (1/det E) [ -1/4 a g^{mr} g^{ns} M_ad(F_mn, F_rs) + (f^2/8) g^{mn} tr(M^-1 D_m M M^-1 D_n M) ],
///   g^{mn} = E^m_a eta^{ab} E^n_b,  M_ad(X,Y) = -tr(X sigma Y sigma), sigma = eta_int M,
///   F = dA + [A,A], D M = dM - A^T M - M A   (phase640 conventions).
/// The bracket is a polynomial in E (degree 4), which makes frame derivatives exact by finite stencils.
/// </summary>
public sealed class YModel(CosetModel cm, Fr aYm, Fr f2)
{
    public readonly CosetModel Cm = cm;
    public readonly Fr AYm = aYm, F2 = f2;
    public static readonly int[] Eta = [1, -1, -1, -1];

    public (Fr[][][,] F, Fr[][,] D) Strengths(YJet j, bool abelian = false)
    {
        var f = new Fr[4][][,]; var d = new Fr[4][,];
        for (int mu = 0; mu < 4; mu++)
        {
            f[mu] = new Fr[4][,];
            for (int nu = 0; nu < 4; nu++)
                f[mu][nu] = abelian
                    ? Mx.Sub(j.DA[mu][nu], j.DA[nu][mu])
                    : Mx.Lin((Fr.One, j.DA[mu][nu]), (-Fr.One, j.DA[nu][mu]), (Fr.One, Mx.Comm(j.A[mu], j.A[nu])));
            d[mu] = Mx.Lin((Fr.One, j.DM[mu]), (-Fr.One, Mx.Mul(Mx.T(j.A[mu]), j.M)), (-Fr.One, Mx.Mul(j.M, j.A[mu])));
        }
        return (f, d);
    }

    /// <param name="sigmaOverride">null: dressed (sigma = eta M); identity: the undressed invariant form -tr(XY); any fixed matrix: a frozen form.</param>
    public Tables Contract(Fr[][][,] f, Fr[][,] d, Fr[,] m, Fr[,]? sigmaOverride = null)
    {
        var sigma = sigmaOverride ?? Mx.Mul(Cm.EtaM, m);
        var minv = Lx.Inverse(m);
        var fs = new Fr[4, 4][,];
        for (int mu = 0; mu < 4; mu++) for (int nu = 0; nu < 4; nu++) fs[mu, nu] = Mx.Mul(f[mu][nu], sigma);
        var t = new Tables();
        for (int mu = 0; mu < 4; mu++)
            for (int nu = 0; nu < 4; nu++)
                for (int r = 0; r < 4; r++)
                    for (int s = 0; s < 4; s++)
                        t.W[mu, nu, r, s] = mu == nu || r == s ? Fr.Zero : -Lx.TrMul(fs[mu, nu], fs[r, s]);
        var p = new Fr[4][,];
        for (int mu = 0; mu < 4; mu++) p[mu] = Mx.Mul(minv, d[mu]);
        for (int mu = 0; mu < 4; mu++) for (int nu = 0; nu < 4; nu++) t.U[mu, nu] = Lx.TrMul(p[mu], p[nu]);
        return t;
    }

    public static Fr[,] InverseMetric(Fr[,] e)
    {
        var g = Mx.Zero(4);
        for (int mu = 0; mu < 4; mu++)
            for (int nu = 0; nu < 4; nu++)
            {
                var s = Fr.Zero;
                for (int a = 0; a < 4; a++) s += e[mu, a] * e[nu, a] * (Fr)Eta[a];
                g[mu, nu] = s;
            }
        return g;
    }

    /// <summary>The polynomial bracket (without the 1/det E factor); the two terms separately.</summary>
    public (Fr Ym, Fr Coset) PolyParts(Fr[,] e, Tables t)
    {
        var g = InverseMetric(e);
        Fr ym = Fr.Zero, co = Fr.Zero;
        for (int mu = 0; mu < 4; mu++)
            for (int r = 0; r < 4; r++)
            {
                if (g[mu, r].IsZero) continue;
                co += g[mu, r] * t.U[mu, r];
                for (int nu = 0; nu < 4; nu++)
                    for (int s = 0; s < 4; s++)
                        if (!g[nu, s].IsZero && !t.W[mu, nu, r, s].IsZero) ym += g[mu, r] * g[nu, s] * t.W[mu, nu, r, s];
            }
        return (Q.F(-1, 4) * AYm * ym, F2 * Q.F(1, 8) * co);
    }

    public Fr L(Fr[,] e, Tables t)
    {
        var (ym, co) = PolyParts(e, t);
        return (ym + co) / Q.Det(e);
    }

    /// <summary>
    /// T_{mu nu} := eta_{nu a} dL/dE^mu_a at E = delta, computed as the response to a frame fluctuation: exact
    /// five-point stencil on the polynomial bracket (degree at most 4 in the frame) and the product rule for 1/det E.
    /// Returned separately for the curvature-squared term and the coset term.
    /// </summary>
    public (Fr[,] Ym, Fr[,] Coset) StressByFrameResponse(Tables t)
    {
        var id = Mx.Id(4);
        var (y0, c0) = PolyParts(id, t);
        var ty = Mx.Zero(4); var tc = Mx.Zero(4);
        for (int mu = 0; mu < 4; mu++)
            for (int a = 0; a < 4; a++)
            {
                (Fr, Fr) At(int s) { var e = Mx.Id(4); e[mu, a] += (Fr)s; return PolyParts(e, t); }
                var (p1y, p1c) = At(1); var (m1y, m1c) = At(-1); var (p2y, p2c) = At(2); var (m2y, m2c) = At(-2);
                var dy = ((Fr)8 * (p1y - m1y) - (p2y - m2y)) / (Fr)12;
                var dc = ((Fr)8 * (p1c - m1c) - (p2c - m2c)) / (Fr)12;
                if (mu == a) { dy -= y0; dc -= c0; }
                ty[mu, a] = dy * (Fr)Eta[a]; tc[mu, a] = dc * (Fr)Eta[a];
            }
        return (ty, tc);
    }

    /// <summary>Closed form: T = -a M_ad(F_ma, F_n^a) + (a/4) eta M_ad(F,F) + (f^2/4) U_mn - eta (f^2/8) U^a_a.</summary>
    public (Fr[,] Ym, Fr[,] Coset) StressClosed(Tables t)
    {
        var ty = Mx.Zero(4); var tc = Mx.Zero(4);
        Fr ff = Fr.Zero, uu = Fr.Zero;
        for (int a = 0; a < 4; a++)
        {
            uu += (Fr)Eta[a] * t.U[a, a];
            for (int b = 0; b < 4; b++) ff += (Fr)(Eta[a] * Eta[b]) * t.W[a, b, a, b];
        }
        for (int mu = 0; mu < 4; mu++)
            for (int nu = 0; nu < 4; nu++)
            {
                var s = Fr.Zero;
                for (int b = 0; b < 4; b++) s += (Fr)Eta[b] * t.W[mu, b, nu, b];
                ty[mu, nu] = -AYm * s;
                tc[mu, nu] = F2 * Q.F(1, 4) * t.U[mu, nu];
                if (mu == nu)
                {
                    ty[mu, nu] += AYm * Q.F(1, 4) * (Fr)Eta[mu] * ff;
                    tc[mu, nu] -= (Fr)Eta[mu] * F2 * Q.F(1, 8) * uu;
                }
            }
        return (ty, tc);
    }

    // ------------------------------------------------------------------------------------------ random jets

    public YJet RandomJet(Rng rng, bool basePoint)
    {
        var j = new YJet();
        if (basePoint) j.M = Mx.Id(Cm.N);
        else
        {
            var g = Q.Cayley(Cm.RandomAlgebra(rng, 2, 7));
            var gi = Lx.Inverse(g);
            j.M = Mx.Mul(Mx.T(gi), gi);
        }
        for (int mu = 0; mu < 4; mu++)
        {
            j.A[mu] = Cm.RandomAlgebra(rng, 2, 3);
            j.DA[mu] = new Fr[4][,];
            for (int nu = 0; nu < 4; nu++) j.DA[mu][nu] = Cm.RandomAlgebra(rng, 2, 2);
            var y = Cm.RandomAlgebra(rng, 2, 3);
            j.DM[mu] = Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(Mx.T(y), j.M), Mx.Mul(j.M, y)));
        }
        return j;
    }

    /// <summary>
    /// Finite local gauge transformation with group element h, d_mu h = W_mu h, d_mu W_nu = S_mu nu + 1/2 [W_mu, W_nu]
    /// (S symmetric; this is the integrability condition): A' = h A h^-1 - W, M' = h^-T M h^-1.
    /// </summary>
    public YJet GaugeTransform(YJet j, Fr[,] h, Fr[][,] w, Fr[][][,] s, bool transformForm = true)
    {
        var hi = Lx.Inverse(h); var hit = Mx.T(hi);
        var r = new YJet();
        var ha = new Fr[4][,];
        for (int nu = 0; nu < 4; nu++) { ha[nu] = Q.Mul3(h, j.A[nu], hi); r.A[nu] = Mx.Sub(ha[nu], w[nu]); }
        for (int mu = 0; mu < 4; mu++)
        {
            r.DA[mu] = new Fr[4][,];
            for (int nu = 0; nu < 4; nu++)
                r.DA[mu][nu] = Mx.Lin((Fr.One, Mx.Comm(w[mu], ha[nu])), (Fr.One, Q.Mul3(h, j.DA[mu][nu], hi)),
                    (-Fr.One, s[mu][nu]), (Q.F(-1, 2), Mx.Comm(w[mu], w[nu])));
        }
        if (transformForm)
        {
            r.M = Q.Mul3(hit, j.M, hi);
            for (int mu = 0; mu < 4; mu++)
                r.DM[mu] = Mx.Lin((-Fr.One, Mx.Mul(Mx.T(w[mu]), r.M)), (Fr.One, Q.Mul3(hit, j.DM[mu], hi)), (-Fr.One, Mx.Mul(r.M, w[mu])));
        }
        else { r.M = j.M; r.DM = j.DM; }
        return r;
    }

    /// <summary>
    /// Coordinate change with K = dx/dx' and second derivatives H[nu][rho, mu] = d^2 x^nu / dx'^rho dx'^mu (symmetric):
    /// A'_mu = K^nu_mu A_nu, d'_rho A'_mu = K K dA + H A, d'_rho M = K d M.
    /// </summary>
    public static YJet CoordinateChange(YJet j, Fr[,] k, Fr[][,] h)
    {
        var r = new YJet { M = j.M };
        int n = j.M.GetLength(0);
        for (int mu = 0; mu < 4; mu++)
        {
            r.A[mu] = Mx.Lin(Enumerable.Range(0, 4).Select(nu => (k[nu, mu], j.A[nu])).ToArray());
            r.DM[mu] = Mx.Lin(Enumerable.Range(0, 4).Select(s => (k[s, mu], j.DM[s])).ToArray());
        }
        for (int rho = 0; rho < 4; rho++)
        {
            r.DA[rho] = new Fr[4][,];
            for (int mu = 0; mu < 4; mu++)
            {
                var terms = new List<(Fr, Fr[,])>();
                for (int s = 0; s < 4; s++)
                    for (int nu = 0; nu < 4; nu++) terms.Add((k[s, rho] * k[nu, mu], j.DA[s][nu]));
                for (int nu = 0; nu < 4; nu++) terms.Add((h[nu][rho, mu], j.A[nu]));
                r.DA[rho][mu] = Mx.Lin(terms.ToArray());
            }
        }
        _ = n;
        return r;
    }
}

/// <summary>Linearised gauge/coset fields in coordinates: c[mu,nu] = field-strength components (dim DG), v[mu] = coset covariant derivative (dim DP).</summary>
public sealed class LinJet
{
    public readonly Fr[,][] C = new Fr[4, 4][];
    public readonly Fr[][] V = new Fr[4][];
}

/// <summary>
/// Linearised theory at the base point in coordinates (phase640 conventions: D M -> -2 (C^T A + d pi) in the basis of
/// non-compact generators):  L2 = -1/4 a c_mn.G c^mn + (f^2/2) v_m.Gp v^m.
/// </summary>
public sealed class LinModel(Fr[,] g, Fr[,] gp, long[,] c, Fr a, Fr f2)
{
    public readonly Fr[,] G = g, Gp = gp;
    public readonly long[,] Cc = c;
    public readonly Fr A = a, F2 = f2;
    public readonly int DG = g.GetLength(0), DP = gp.GetLength(0);
    private static readonly int[] Eta = YModel.Eta;

    public static Fr[] Vec(int n) { var v = new Fr[n]; for (int i = 0; i < n; i++) v[i] = Fr.Zero; return v; }

    public LinJet Zero()
    {
        var j = new LinJet();
        for (int mu = 0; mu < 4; mu++) { j.V[mu] = Vec(DP); for (int nu = 0; nu < 4; nu++) j.C[mu, nu] = Vec(DG); }
        return j;
    }

    /// <summary>j(A, dA, dpi): c[mu,nu] = dA[mu][nu] - dA[nu][mu], v[mu] = C^T A[mu] + dpi[mu].</summary>
    public LinJet From(Fr[][] aF, Fr[][][] dA, Fr[][] dPi)
    {
        var j = Zero();
        for (int mu = 0; mu < 4; mu++)
        {
            for (int nu = 0; nu < 4; nu++)
                for (int x = 0; x < DG; x++) j.C[mu, nu][x] = dA[mu][nu][x] - dA[nu][mu][x];
            for (int i = 0; i < DP; i++)
            {
                var s = dPi[mu][i];
                for (int x = 0; x < DG; x++) if (Cc[x, i] != 0 && !aF[mu][x].IsZero) s += Q.F(Cc[x, i]) * aF[mu][x];
                j.V[mu][i] = s;
            }
        }
        return j;
    }

    private static Fr[] Apply(Fr[,] m, Fr[] v)
    {
        int n = v.Length;
        var r = Vec(n);
        for (int j = 0; j < n; j++)
        {
            if (v[j].IsZero) continue;
            for (int i = 0; i < n; i++) if (!m[i, j].IsZero) r[i] += m[i, j] * v[j];
        }
        return r;
    }

    private static Fr Dot(Fr[] x, Fr[] y)
    {
        var s = Fr.Zero;
        for (int i = 0; i < x.Length; i++) if (!x[i].IsZero && !y[i].IsZero) s += x[i] * y[i];
        return s;
    }

    /// <summary>The same jet with G and Gp applied (cached second argument of the bilinear forms).</summary>
    public LinJet Lower(LinJet j)
    {
        var r = new LinJet();
        for (int mu = 0; mu < 4; mu++) { r.V[mu] = Apply(Gp, j.V[mu]); for (int nu = 0; nu < 4; nu++) r.C[mu, nu] = Apply(G, j.C[mu, nu]); }
        return r;
    }

    /// <summary>Polarisation of L2: B(j1, j2) = L2(j1 + j2) - L2(j1) - L2(j2); second argument given lowered.</summary>
    public Fr Bil(LinJet j1, LinJet low2)
    {
        Fr cc = Fr.Zero, vv = Fr.Zero;
        for (int mu = 0; mu < 4; mu++)
        {
            vv += (Fr)Eta[mu] * Dot(j1.V[mu], low2.V[mu]);
            for (int nu = 0; nu < 4; nu++) if (mu != nu) cc += (Fr)(Eta[mu] * Eta[nu]) * Dot(j1.C[mu, nu], low2.C[mu, nu]);
        }
        return Q.F(-1, 2) * A * cc + F2 * vv;
    }

    public Fr L2(LinJet j) => Q.F(1, 2) * Bil(j, Lower(j));

    /// <summary>Bilinear stress tensor (not symmetrised in the two arguments), curvature-squared and coset parts.</summary>
    public (Fr Ym, Fr Coset) StressBil(int mu, int nu, LinJet j1, LinJet low2)
    {
        var ym = Fr.Zero;
        for (int b = 0; b < 4; b++) ym -= A * (Fr)Eta[b] * Dot(j1.C[mu, b], low2.C[nu, b]);
        var co = F2 * Dot(j1.V[mu], low2.V[nu]);
        if (mu == nu)
        {
            Fr cc = Fr.Zero, vv = Fr.Zero;
            for (int x = 0; x < 4; x++)
            {
                vv += (Fr)Eta[x] * Dot(j1.V[x], low2.V[x]);
                for (int y = 0; y < 4; y++) if (x != y) cc += (Fr)(Eta[x] * Eta[y]) * Dot(j1.C[x, y], low2.C[x, y]);
            }
            ym += A * Q.F(1, 4) * (Fr)Eta[mu] * cc;
            co -= (Fr)Eta[mu] * F2 * Q.F(1, 2) * vv;
        }
        return (ym, co);
    }

    public Fr Stress(int mu, int nu, LinJet j)
    {
        var (y, c) = StressBil(mu, nu, j, Lower(j));
        return y + c;
    }

    /// <summary>Second jet: a[nu][x], dA[mu][nu][x], ddA[mu][al][be][x] (symmetric in mu, al), dPi[mu][i], ddPi[mu][al][i] (symmetric).</summary>
    public sealed class Jet2
    {
        public Fr[][] A = [];
        public Fr[][][] DA = [];
        public Fr[][][][] DDA = [];
        public Fr[][] DPi = [];
        public Fr[][][] DDPi = [];
    }

    public Jet2 RandomJet2(Rng rng)
    {
        Fr R() => Q.F(rng.Next(-3, 3), rng.Next(1, 3));
        Fr[] V(int n) { var v = new Fr[n]; for (int i = 0; i < n; i++) v[i] = R(); return v; }
        var j = new Jet2
        {
            A = Enumerable.Range(0, 4).Select(_ => V(DG)).ToArray(),
            DA = Enumerable.Range(0, 4).Select(_ => Enumerable.Range(0, 4).Select(_ => V(DG)).ToArray()).ToArray(),
            DPi = Enumerable.Range(0, 4).Select(_ => V(DP)).ToArray(),
            DDA = new Fr[4][][][], DDPi = new Fr[4][][],
        };
        for (int mu = 0; mu < 4; mu++) { j.DDA[mu] = new Fr[4][][]; j.DDPi[mu] = new Fr[4][]; }
        for (int mu = 0; mu < 4; mu++)
            for (int al = mu; al < 4; al++)
            {
                var block = Enumerable.Range(0, 4).Select(_ => V(DG)).ToArray();
                j.DDA[mu][al] = block; j.DDA[al][mu] = block;
                var p = V(DP);
                j.DDPi[mu][al] = p; j.DDPi[al][mu] = p;
            }
        return j;
    }

    public LinJet Point(Jet2 j) => From(j.A, j.DA, j.DPi);
    /// <summary>d_mu of the first jet.</summary>
    public LinJet Derivative(Jet2 j, int mu) => From(j.DA[mu], j.DDA[mu], j.DDPi[mu]);

    /// <summary>
    /// Euler-Lagrange expressions E = d_mu (dL/d(d_mu u)) - dL/du of L2, computed from the polarisation of L2 only
    /// (no hand-derived field equation is used).
    /// </summary>
    public (Fr[][] EA, Fr[] EPi) EulerLagrange(Jet2 j)
    {
        var low0 = Lower(Point(j));
        var lowD = Enumerable.Range(0, 4).Select(mu => Lower(Derivative(j, mu))).ToArray();
        var zeroA = Enumerable.Range(0, 4).Select(_ => Vec(DG)).ToArray();
        var zeroP = Enumerable.Range(0, 4).Select(_ => Vec(DP)).ToArray();
        Fr[][][] ZeroDA() => Enumerable.Range(0, 4).Select(_ => Enumerable.Range(0, 4).Select(_ => Vec(DG)).ToArray()).ToArray();
        var ea = new Fr[4][];
        for (int nu = 0; nu < 4; nu++)
        {
            ea[nu] = Vec(DG);
            for (int x = 0; x < DG; x++)
            {
                var s = Fr.Zero;
                for (int mu = 0; mu < 4; mu++)
                {
                    var d = ZeroDA(); d[mu][nu][x] = Fr.One;
                    s += Bil(From(zeroA, d, zeroP), lowD[mu]);
                }
                var a1 = Enumerable.Range(0, 4).Select(_ => Vec(DG)).ToArray(); a1[nu][x] = Fr.One;
                s -= Bil(From(a1, ZeroDA(), zeroP), low0);
                ea[nu][x] = s;
            }
        }
        var ep = Vec(DP);
        for (int i = 0; i < DP; i++)
        {
            var s = Fr.Zero;
            for (int mu = 0; mu < 4; mu++)
            {
                var p = Enumerable.Range(0, 4).Select(_ => Vec(DP)).ToArray(); p[mu][i] = Fr.One;
                s += Bil(From(zeroA, ZeroDA(), p), lowD[mu]);
            }
            ep[i] = s;
        }
        return (ea, ep);
    }

    /// <summary>d^mu T_{mu nu} by the product rule on the bilinear stress tensor.</summary>
    public Fr[] Divergence(Jet2 j)
    {
        var p = Point(j); var lp = Lower(p);
        var div = Vec(4);
        for (int mu = 0; mu < 4; mu++)
        {
            var d = Derivative(j, mu); var ld = Lower(d);
            for (int nu = 0; nu < 4; nu++)
            {
                var (y1, c1) = StressBil(mu, nu, d, lp);
                var (y2, c2) = StressBil(mu, nu, p, ld);
                div[nu] += (Fr)Eta[mu] * (y1 + c1 + y2 + c2);
            }
        }
        return div;
    }

    /// <summary>Noether right-hand side E_A^beta . F_{nu beta} + E_pi . V_nu (weights allow a deliberately wrong version).</summary>
    public Fr[] NoetherRhs(Jet2 j, Fr[][] ea, Fr[] ep, int wA = 1, int wPi = 1)
    {
        var p = Point(j);
        var r = Vec(4);
        for (int nu = 0; nu < 4; nu++)
        {
            var s = Fr.Zero;
            for (int b = 0; b < 4; b++) s += (Fr)wA * Dot(ea[b], p.C[nu, b]);
            s += (Fr)wPi * Dot(ep, p.V[nu]);
            r[nu] = s;
        }
        return r;
    }

    /// <summary>Lorentz-index factors of T_00 (or of the trace) on field-strength pairs (6) and on coset covectors (4), for unit Gram matrices.</summary>
    public static (Fr[,] FieldStrength, Fr[,] Coset) LorentzFactors(Fr a, Fr f2, bool trace)
    {
        var unit = new LinModel(Mx.Id(1), Mx.Id(1), new long[1, 1], a, f2);
        var pairs = new List<(int, int)>();
        for (int mu = 0; mu < 4; mu++) for (int nu = mu + 1; nu < 4; nu++) pairs.Add((mu, nu));
        LinJet FBasis(int p) { var j = unit.Zero(); var (m, n) = pairs[p]; j.C[m, n][0] = Fr.One; j.C[n, m][0] = -Fr.One; return j; }
        LinJet VBasis(int m) { var j = unit.Zero(); j.V[m][0] = Fr.One; return j; }
        Fr Form(LinJet j1, LinJet j2, bool ym)
        {
            var s = Fr.Zero;
            for (int mu = 0; mu < 4; mu++)
            {
                if (!trace && mu != 0) continue;
                var (y1, c1) = unit.StressBil(mu, mu, j1, j2);
                var (y2, c2) = unit.StressBil(mu, mu, j2, j1);
                var w = trace ? (Fr)Eta[mu] : Fr.One;
                s += w * Q.F(1, 2) * (ym ? y1 + y2 : c1 + c2);
            }
            return s;
        }
        var lf = Mx.Zero(6); var lv = Mx.Zero(4);
        for (int p = 0; p < 6; p++) for (int q = 0; q < 6; q++) lf[p, q] = Form(FBasis(p), FBasis(q), true);
        for (int m = 0; m < 4; m++) for (int n = 0; n < 4; n++) lv[m, n] = Form(VBasis(m), VBasis(n), false);
        return (lf, lv);
    }
}
