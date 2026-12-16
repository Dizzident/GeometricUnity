// Phase684 - second variation of  S = int sqrt|g| (al Ric^2 + be R^2 + ga R + de)  on an explicit
// constant-curvature metric, derived from the definition of curvature by truncated polynomial arithmetic over Q.
// No field equation is used and no computer algebra: the metric is expanded around a point of the half-space chart
//     gbar = (1/(k z^2)) diag(sz, s1, s2, sw),   coordinates (z, x1, x2, w),   z = z0 + t,
// to degree 4 in (t, w); two nilpotent parameters eps, eta (eps^2 = eta^2 = 0) carry the perturbation F and a test
// function G, so the coefficient of eps*eta of the density is 2 B(F, G), B the polar form of the second-order
// Lagrangian.  Pairing with the six test monomials of degree <= 2 gives the Euler-Lagrange expression at the point.
namespace Phase684;

public sealed class FluctCase
{
    public readonly int Sz, S1, S2, Sw;
    public readonly Q K0, Z0;
    public readonly string Label;
    public FluctCase(int sz, int s1, int s2, int sw, Q k0, Q z0, string label) { Sz = sz; S1 = s1; S2 = s2; Sw = sw; K0 = k0; Z0 = z0; Label = label; }
}

public enum Family { TransverseTraceless, Conformal }

public sealed class Fluct
{
    // ring variables: 0 = t (z - z0), 1 = w, 2 = eps, 3 = eta
    public static readonly TRing R = new(4, e => e[0] + e[1] <= 4 && e[2] <= 1 && e[3] <= 1);
    static readonly int[] Coord = { 0, -1, -1, 1 };
    public const int Components = 4;       // Ric^2, R^2, R, 1  (each times the volume density)

    public readonly FluctCase Case;
    public readonly Q K;                   // Ric = 3 K g, checked in BackgroundIsConstantCurvature
    readonly Q[] a0;
    readonly Q[,][] gbar, gbarInv;
    readonly Q[][][][] gam0;
    readonly Q vol0;
    readonly int[] signs;

    public Fluct(FluctCase c)
    {
        Case = c;
        signs = new[] { c.Sz, c.S1, c.S2, c.Sw };
        K = -(Q)c.Sz * c.K0;
        var z = R.Add(R.Const(c.Z0), R.Var(0));
        a0 = R.Inv(R.Scale(R.Mul(z, z), c.K0));
        gbar = RingGeo.NewMat(R, 4);
        for (int i = 0; i < 4; i++) gbar[i, i] = R.Scale(a0, (Q)signs[i]);
        gbarInv = RingGeo.MatInv(R, gbar);
        gam0 = RingGeo.Christoffel(R, gbar, gbarInv, Coord);
        vol0 = Q.One / (c.K0 * c.K0 * c.Z0 * c.Z0 * c.Z0 * c.Z0);
    }

    public Q VolumeAtPoint => vol0;
    public Q InverseMetricAtPoint(int i) => gbarInv[i, i][0];

    static int SpaceDegree(int mono) { var e = R.Exponents(mono); return e[0] + e[1]; }
    static bool ZeroUpTo(Q[] el, int deg)
    {
        for (int m = 0; m < R.Count; m++) if (SpaceDegree(m) <= deg && !el[m].IsZero) return false;
        return true;
    }

    /// <summary>Ric = 3 K g and R = 12 K on the background (reliable to degree 2 in the expansion variables)</summary>
    public bool BackgroundIsConstantCurvature()
    {
        var ric = RingGeo.Ricci(R, gam0, Coord);
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++)
            if (!ZeroUpTo(R.Sub(ric[a, b], R.Scale(gbar[a, b], (Q)3 * K)), 2)) return false;
        var rs = R.Zero();
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) R.MulInto(rs, gbarInv[a, b], ric[a, b]);
        return ZeroUpTo(R.Sub(rs, R.Const((Q)12 * K)), 2);
    }

    /// <summary>the four densities sqrt|g| Ric^2, sqrt|g| R^2, sqrt|g| R, sqrt|g| of a metric with ring-valued components</summary>
    Q[][] Densities(Q[,][] g)
    {
        var gi = RingGeo.MatInv(R, g);
        var det = RingGeo.Det4(R, g);
        int sgn = signs[0] * signs[1] * signs[2] * signs[3];
        var vol = R.Sqrt(R.Scale(det, (Q)sgn), vol0);
        var gam = RingGeo.Christoffel(R, g, gi, Coord);
        var ric = RingGeo.Ricci(R, gam, Coord);
        var up = RingGeo.MatMul(R, gi, ric);
        var rs = R.Zero();
        var ric2 = R.Zero();
        for (int a = 0; a < 4; a++)
        {
            R.AddTo(rs, up[a, a]);
            for (int b = 0; b < 4; b++) R.MulInto(ric2, up[a, b], up[b, a]);
        }
        return new[] { R.Mul(vol, ric2), R.Mul(vol, R.Mul(rs, rs)), R.Mul(vol, rs), vol };
    }

    Q[,][] Perturbed(Family fam, Q[] pert)
    {
        var g = RingGeo.NewMat(R, 4);
        if (fam == Family.TransverseTraceless)
        {
            for (int i = 0; i < 4; i++) g[i, i] = (Q[])gbar[i, i].Clone();
            g[1, 2] = (Q[])pert.Clone();
            g[2, 1] = (Q[])pert.Clone();
        }
        else
        {
            var fac = R.Add(R.Const(Q.One), pert);
            for (int i = 0; i < 4; i++) g[i, i] = R.Mul(gbar[i, i], fac);
        }
        return g;
    }

    /// <summary>polynomial in (t, w) times eps^e times eta^h, from coefficients c[i,j] of t^i w^j</summary>
    public static Q[] Poly(Q[,] c, int e, int h)
    {
        var el = R.Zero();
        for (int i = 0; i < c.GetLength(0); i++) for (int j = 0; j < c.GetLength(1); j++)
            if (!c[i, j].IsZero && i + j <= 4) el[R.Index(i, j, e, h)] = c[i, j];
        return el;
    }

    // the six test functions 1, t, w, t^2/2, t w, w^2/2
    static readonly (int i, int j, Q c)[] Tests = { (0, 0, Q.One), (1, 0, Q.One), (0, 1, Q.One), (2, 0, Q.F(1, 2)), (1, 1, Q.One), (0, 2, Q.F(1, 2)) };

    /// <summary>
    /// Given, for each test function G_m, the (t, w)-polynomial  sum_J P_J(x) d^J G_m(x)  (J over derivatives of order
    /// at most 2), returns  sum_J (-1)^|J| d^J P_J  at the point: the Euler-Lagrange expression.
    /// </summary>
    public static Q EulerLagrangeAtPoint(Q[][] b)
    {
        var t = R.Var(0); var w = R.Var(1);
        var p00 = b[0];
        var p10 = R.Sub(b[1], R.Mul(t, p00));
        var p01 = R.Sub(b[2], R.Mul(w, p00));
        var p20 = R.Sub(R.Sub(b[3], R.Scale(R.Mul(R.Mul(t, t), p00), Q.F(1, 2))), R.Mul(t, p10));
        var p11 = R.Sub(R.Sub(R.Sub(b[4], R.Mul(R.Mul(t, w), p00)), R.Mul(w, p10)), R.Mul(t, p01));
        var p02 = R.Sub(R.Sub(b[5], R.Scale(R.Mul(R.Mul(w, w), p00), Q.F(1, 2))), R.Mul(w, p01));
        return p00[0] - R.D(p10, 0)[0] - R.D(p01, 1)[0] + R.D(R.D(p20, 0), 0)[0] + R.D(R.D(p11, 0), 1)[0] + R.D(R.D(p02, 1), 1)[0];
    }

    static Q[] Slice(Q[] el, int e, int h)
    {
        // the (t, w)-polynomial multiplying eps^e eta^h, truncated at degree 2 (the reliable part), as an eps-free element
        var r = R.Zero();
        for (int i = 0; i <= 2; i++) for (int j = 0; i + j <= 2; j++) r[R.Index(i, j, 0, 0)] = el[R.Index(i, j, e, h)];
        return r;
    }

    /// <summary>
    /// Euler-Lagrange expressions at the point for a perturbation f (coefficients of t^i w^j), per density:
    /// second[c] from the second-order Lagrangian, first[c] from the first-order one (the latter does not depend on f).
    /// </summary>
    public (Q[] second, Q[] first) EulerLagrange(Family fam, Q[,] f)
    {
        var b2 = new Q[Components][][];
        var b1 = new Q[Components][][];
        for (int c = 0; c < Components; c++) { b2[c] = new Q[6][]; b1[c] = new Q[6][]; }
        for (int m = 0; m < 6; m++)
        {
            var pert = Poly(f, 1, 0);
            pert[R.Index(Tests[m].i, Tests[m].j, 0, 1)] += Tests[m].c;
            var dens = Densities(Perturbed(fam, pert));
            for (int c = 0; c < Components; c++) { b2[c][m] = Slice(dens[c], 1, 1); b1[c][m] = Slice(dens[c], 0, 1); }
        }
        var second = new Q[Components];
        var first = new Q[Components];
        for (int c = 0; c < Components; c++) { second[c] = EulerLagrangeAtPoint(b2[c]); first[c] = EulerLagrangeAtPoint(b1[c]); }
        return (second, first);
    }

    // ------------------------------------------------------------------ covariant operators on the background
    Q[][] CovD(Q[][] ten, int rank)
    {
        int size = ten.Length;
        var res = new Q[size * 4][];
        var idx = new int[rank];
        for (int flat = 0; flat < size; flat++)
        {
            int rem = flat;
            for (int p = rank - 1; p >= 0; p--) { idx[p] = rem % 4; rem /= 4; }
            for (int c = 0; c < 4; c++)
            {
                var e = R.D(ten[flat], Coord[c]);
                int stride = size;
                for (int pos = 0; pos < rank; pos++)
                {
                    stride /= 4;
                    for (int fI = 0; fI < 4; fI++)
                    {
                        var gm = gam0[fI][c][idx[pos]];
                        if (R.IsZero(gm)) continue;
                        int other = flat + (fI - idx[pos]) * stride;
                        if (R.IsZero(ten[other])) continue;
                        var prod = R.Mul(gm, ten[other]);
                        R.SubFrom(e, prod);
                    }
                }
                res[flat * 4 + c] = e;
            }
        }
        return res;
    }

    /// <summary>box = gbar^{cd} nabla_c nabla_d on a (0, rank) tensor</summary>
    Q[][] Box(Q[][] ten, int rank)
    {
        var d2 = CovD(CovD(ten, rank), rank + 1);
        var res = new Q[ten.Length][];
        for (int flat = 0; flat < ten.Length; flat++)
        {
            var e = R.Zero();
            for (int c = 0; c < 4; c++) for (int d = 0; d < 4; d++)
                if (!R.IsZero(gbarInv[c, d])) R.MulInto(e, gbarInv[c, d], d2[(flat * 4 + c) * 4 + d]);
            res[flat] = e;
        }
        return res;
    }

    static Q[][] Shift(Q[][] boxed, Q[][] ten, Q k)
    {
        var res = new Q[ten.Length][];
        for (int i = 0; i < ten.Length; i++) res[i] = R.Add(boxed[i], R.Scale(ten[i], k));
        return res;
    }

    Q[][] TensorOf(Q[,] f)
    {
        var h = new Q[16][];
        for (int i = 0; i < 16; i++) h[i] = R.Zero();
        h[1 * 4 + 2] = Poly(f, 0, 0);
        h[2 * 4 + 1] = Poly(f, 0, 0);
        return h;
    }

    /// <summary>trace and divergence of the tensor family h = F (dx1 dx2 + dx2 dx1), to the reliable degree 3</summary>
    public bool FamilyIsTransverseTraceless(Q[,] f)
    {
        var h = TensorOf(f);
        var tr = R.Zero();
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) R.MulInto(tr, gbarInv[a, b], h[a * 4 + b]);
        if (!R.IsZero(tr)) return false;
        var dh = CovD(h, 2);                // dh[(a,b),c] = nabla_c h_ab
        for (int b = 0; b < 4; b++)
        {
            var div = R.Zero();
            for (int a = 0; a < 4; a++) for (int c = 0; c < 4; c++) R.MulInto(div, gbarInv[a, c], dh[(a * 4 + b) * 4 + c]);
            if (!ZeroUpTo(div, 3)) return false;
        }
        return true;
    }

    /// <summary>
    /// values at the point of the candidate operators applied to h = F (dx1 dx2 + dx2 dx1):
    /// [0] (box - 2K) h, [1] (box - 2K)(box + shift K) h  (component 12); offDiagonalOnly reports that every other component vanishes
    /// </summary>
    public (Q first, Q second, bool offDiagonalOnly) TensorOperators(Q[,] f, Q shift)
    {
        var h = TensorOf(f);
        var u = Shift(Box(h, 2), h, -(Q)2 * K);               // (box - 2K) h, reliable to degree 2
        var v = Shift(Box(h, 2), h, shift * K);                // (box + shift K) h
        var uv = Shift(Box(v, 2), v, -(Q)2 * K);              // (box - 2K)(box + shift K) h, reliable at the point
        bool only = true;
        for (int i = 0; i < 16; i++)
        {
            if (i == 6 || i == 9) continue;
            if (!ZeroUpTo(u[i], 2) || !uv[i][0].IsZero) only = false;
        }
        if (!R.Same(u[6], u[9]) || uv[6][0] != uv[9][0]) only = false;
        return (u[6][0], uv[6][0], only);
    }

    /// <summary>values at the point of (box + 4K) psi and box (box + 4K) psi for a scalar psi</summary>
    public (Q first, Q second) ScalarOperators(Q[,] f)
    {
        var s = new[] { Poly(f, 0, 0) };
        var u = Shift(Box(s, 0), s, (Q)4 * K);
        var bu = Box(u, 0);
        return (u[0][0], bu[0][0]);
    }
}
