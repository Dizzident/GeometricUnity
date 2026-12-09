using Phase632;

namespace Phase637;

/// <summary>First jet of (theta, A) at a point. DTh[rho, mu] = d_rho theta_mu, DA[rho, sigma] = d_rho A_sigma.</summary>
public sealed class Jet
{
    public Cl[] Th = new Cl[4];
    public Cl[,] DTh = new Cl[4, 4];
    public Cl[] A = new Cl[4];
    public Cl[,] DA = new Cl[4, 4];
    public Cl[,]? FOverride;

    public static Jet Empty()
    {
        var j = new Jet();
        for (int m = 0; m < 4; m++) { j.Th[m] = Cl.Zero(); j.A[m] = Cl.Zero(); for (int r = 0; r < 4; r++) { j.DTh[r, m] = Cl.Zero(); j.DA[r, m] = Cl.Zero(); } }
        return j;
    }

    public Cl[,] Curvature(Alg alg)
    {
        if (FOverride is not null) return FOverride;
        var f = new Cl[4, 4];
        for (int r = 0; r < 4; r++) for (int s = 0; s < 4; s++) f[r, s] = DA[r, s].Add(DA[s, r], -1).Add(A[r].Comm(alg, A[s]));
        return f;
    }
}

/// <summary>
/// Euler-Lagrange expressions of a Member, written out directly (independently of the quadratic-model builder):
///   E_theta[mu K] = Re tr(f_K X^mu),  X^mu = sum_t c_t eps^{mu nu rho sigma} (m2 theta_nu m3 F_{rho sigma} m1 - m3 F_{rho sigma} m1 theta_nu m2)
///   E_A[sigma J]  = Re tr(f_J Y^sigma), Y^sigma = sum_t c_t 2 eps^{mu nu rho sigma} ( -Pi(d_rho theta_mu, theta_nu) - Pi(theta_mu, d_rho theta_nu) + [Pi(theta_mu, theta_nu), A_rho] )
/// with Pi(X, Y) = m1 X m2 Y m3.
/// </summary>
public static class EL
{
    private static Cl Pi(Alg alg, Term t, Cl x, Cl y)
        => x.MulBlade(alg, t.M1, true).MulBlade(alg, t.M2, false).Mul(alg, y).MulBlade(alg, t.M3, false);

    public static (Cl[] X, Cl[] Y) Elements(Member m, Jet jet)
    {
        var alg = m.A;
        var f = jet.Curvature(alg);
        var x = new Cl[4]; var y = new Cl[4];
        for (int i = 0; i < 4; i++) { x[i] = Cl.Zero(); y[i] = Cl.Zero(); }
        for (int mu = 0; mu < 4; mu++) for (int nu = 0; nu < 4; nu++) for (int rho = 0; rho < 4; rho++) for (int sigma = 0; sigma < 4; sigma++)
        {
            int e = QuadModel.Eps[mu, nu, rho, sigma];
            if (e == 0) continue;
            foreach (var t in m.Terms)
            {
                // X^mu
                var p1 = jet.Th[nu].MulBlade(alg, t.M2, true).MulBlade(alg, t.M3, false).Mul(alg, f[rho, sigma]).MulBlade(alg, t.M1, false);
                var p2 = f[rho, sigma].MulBlade(alg, t.M3, true).MulBlade(alg, t.M1, false).Mul(alg, jet.Th[nu]).MulBlade(alg, t.M2, false);
                x[mu] = x[mu].Add(p1.Add(p2, -1).Scale(t.Coef), e);
                // Y^sigma
                var pi = Pi(alg, t, jet.Th[mu], jet.Th[nu]);
                var d = Pi(alg, t, jet.DTh[rho, mu], jet.Th[nu]).Add(Pi(alg, t, jet.Th[mu], jet.DTh[rho, nu]));
                var term = pi.Comm(alg, jet.A[rho]).Add(d, -1);
                y[sigma] = y[sigma].Add(term.Scale(t.Coef), 2 * e);
            }
        }
        return (x, y);
    }

    /// <summary>(E_theta[mu*Nw + w], E_A[sigma*Ng + g]) concatenated.</summary>
    public static long[] Eval(Member m, Jet jet)
    {
        var (x, y) = Elements(m, jet);
        int nw = m.WBl.Length, ng = m.GBl.Length;
        var e = new long[4 * nw + 4 * ng];
        for (int mu = 0; mu < 4; mu++)
        {
            foreach (var kv in x[mu].C) { int w = m.WIdx[kv.Key]; if (w >= 0) e[mu * nw + w] = x[mu].ReTraceWithF(m.A, kv.Key); }
            foreach (var kv in y[mu].C) { int g = m.GIdx[kv.Key]; if (g >= 0) e[4 * nw + mu * ng + g] = y[mu].ReTraceWithF(m.A, kv.Key); }
        }
        return e;
    }

    public static Jet FromVectors(Member m, long[] u, long[][] du)
    {
        int nw = m.WBl.Length, ng = m.GBl.Length;
        var jet = Jet.Empty();
        Cl Build(long[] v, int offset, int count, int[] blades)
        {
            var c = new Cl();
            for (int i = 0; i < count; i++) if (v[offset + i] != 0) c.AddTo(blades[i], Alg.Unit(m.A.F(blades[i]).Ph) * v[offset + i]);
            return c;
        }
        for (int mu = 0; mu < 4; mu++)
        {
            jet.Th[mu] = Build(u, mu * nw, nw, m.WBl);
            jet.A[mu] = Build(u, 4 * nw + mu * ng, ng, m.GBl);
            for (int rho = 0; rho < 4; rho++)
            {
                jet.DTh[rho, mu] = Build(du[rho], mu * nw, nw, m.WBl);
                jet.DA[rho, mu] = Build(du[rho], 4 * nw + mu * ng, ng, m.GBl);
            }
        }
        return jet;
    }

    /// <summary>
    /// Helmholtz conditions for a system E_i(u, du) that is first order and affine in du, at one integer jet:
    ///   (H1) dE_i/du_{j,rho} + dE_j/du_{i,rho} = 0
    ///   (H2) dE_i/du_j - dE_j/du_i + D_rho (dE_j/du_{i,rho}) = 0
    /// All derivatives are exact (polynomial degree at most 3 in u; exact difference stencils).
    /// scaleTheta != 1 multiplies the theta-equations (a deliberately non-variational system used as negative control).
    /// </summary>
    public static (long H1Violations, long H2Violations, long Entries) Helmholtz(Member m, long[] u, long[][] du, long scaleTheta)
    {
        int nw = m.WBl.Length, n = u.Length;
        long[] E(long[] uu, long[][] dd)
        {
            var e = Eval(m, FromVectors(m, uu, dd));
            if (scaleTheta != 1) for (int i = 0; i < 4 * nw; i++) e[i] *= scaleTheta;
            return e;
        }
        long[][,] B(long[] uu)
        {
            var b = new long[4][,];
            var zero = new long[4][];
            for (int r = 0; r < 4; r++) zero[r] = new long[n];
            var e0 = E(uu, zero);
            for (int r = 0; r < 4; r++)
            {
                b[r] = new long[n, n];
                for (int j = 0; j < n; j++)
                {
                    zero[r][j] = 1;
                    var e1 = E(uu, zero);
                    zero[r][j] = 0;
                    for (int i = 0; i < n; i++) b[r][i, j] = e1[i] - e0[i];
                }
            }
            return b;
        }
        long[] Shift(long[] uu, long[] d, long s) { var r = (long[])uu.Clone(); for (int i = 0; i < n; i++) r[i] += s * d[i]; return r; }
        var b0 = B(u);
        long h1 = 0, h2 = 0, entries = 0;
        for (int r = 0; r < 4; r++) for (int i = 0; i < n; i++) for (int j = i; j < n; j++) { entries++; if (b0[r][i, j] + b0[r][j, i] != 0) h1++; }
        var jac = new long[n, n];
        for (int j = 0; j < n; j++)
        {
            var d = new long[n]; d[j] = 1;
            var p1 = E(Shift(u, d, 1), du); var m1 = E(Shift(u, d, -1), du); var p2 = E(Shift(u, d, 2), du); var m2 = E(Shift(u, d, -2), du);
            for (int i = 0; i < n; i++)
            {
                long num = 8 * (p1[i] - m1[i]) - (p2[i] - m2[i]);
                if (num % 12 != 0) throw new InvalidOperationException("stencil not exact");
                jac[i, j] = num / 12;
            }
        }
        var db = new long[n, n];
        for (int r = 0; r < 4; r++)
        {
            var bp = B(Shift(u, du[r], 1)); var bm = B(Shift(u, du[r], -1));
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                long num = bp[r][i, j] - bm[r][i, j];
                if ((num & 1) != 0) throw new InvalidOperationException("central difference not exact");
                db[i, j] += num / 2;
            }
        }
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { entries++; if (jac[i, j] - jac[j, i] + db[j, i] != 0) h2++; }
        return (h1, h2, entries);
    }
}
