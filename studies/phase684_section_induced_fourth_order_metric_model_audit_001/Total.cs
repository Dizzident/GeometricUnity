// Phase684 - the total space Y^14 = bundle of symmetric 2-tensors over X^4 at a point of a section.
// Coordinates (x^0..x^3, y_pq with p <= q), fibre point g = gamma(0) + y, section gamma(x) a cubic polynomial metric.
//   G = g(dx,dx) + L [ tr(g^-1 Dg g^-1 Dg) - lam (tr g^-1 Dg)^2 ],
//   Dg_ab = dy_ab - (Gam^e_ca(x) g_eb + Gam^e_cb(x) g_ea) dx^c,   Gam = Levi-Civita connection of the section.
// Everything is computed from this definition in exact rational arithmetic: the section's Christoffel symbols by
// differentiation in a degree-3 ring in x, the 14 x 14 metric as a degree-2 truncated polynomial in the 14
// coordinates, the Ricci tensor of Y from the 2-jet of the metric at the point.
namespace Phase684;

public sealed class SectionJet
{
    public readonly Q[,] A = new Q[4, 4];              // value
    public readonly Q[,,] B = new Q[4, 4, 4];          // first derivatives   d_c g_ab
    public readonly Q[,,,] C = new Q[4, 4, 4, 4];      // second derivatives  d_c d_d g_ab
    public readonly Q[,,,,] D = new Q[4, 4, 4, 4, 4];  // third derivatives

    public static SectionJet Random(ulong seed, int[] sig)
    {
        var rng = new Rng(seed);
        var j = new SectionJet();
        while (true)
        {
            var p = new Q[4, 4];
            for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) p[a, b] = (a == b ? Q.One : Q.Zero) + rng.Frac(2, 5);
            if (Lin.IsSingular(p)) continue;
            for (int a = 0; a < 4; a++)
                for (int b = 0; b < 4; b++)
                {
                    Q s = Q.Zero;
                    for (int k = 0; k < 4; k++) s += p[k, a] * (Q)sig[k] * p[k, b];
                    j.A[a, b] = s;
                }
            break;
        }
        for (int a = 0; a < 4; a++)
            for (int b = a; b < 4; b++)
                for (int c = 0; c < 4; c++)
                {
                    Q v = rng.Frac(3, 5);
                    j.B[a, b, c] = v; j.B[b, a, c] = v;
                    for (int d = c; d < 4; d++)
                    {
                        Q w = rng.Frac(3, 6);
                        j.C[a, b, c, d] = w; j.C[b, a, c, d] = w; j.C[a, b, d, c] = w; j.C[b, a, d, c] = w;
                        for (int e = d; e < 4; e++)
                        {
                            Q u = rng.Frac(3, 7);
                            int[] idx = { c, d, e };
                            for (int s1 = 0; s1 < 3; s1++) for (int s2 = 0; s2 < 3; s2++) for (int s3 = 0; s3 < 3; s3++)
                            {
                                if (s1 == s2 || s1 == s3 || s2 == s3) continue;
                                j.D[a, b, idx[s1], idx[s2], idx[s3]] = u; j.D[b, a, idx[s1], idx[s2], idx[s3]] = u;
                            }
                        }
                    }
                }
        return j;
    }

    public SectionJet Negated()
    {
        var j = new SectionJet();
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++)
        {
            j.A[a, b] = -A[a, b];
            for (int c = 0; c < 4; c++)
            {
                j.B[a, b, c] = -B[a, b, c];
                for (int d = 0; d < 4; d++)
                {
                    j.C[a, b, c, d] = -C[a, b, c, d];
                    for (int e = 0; e < 4; e++) j.D[a, b, c, d, e] = -D[a, b, c, d, e];
                }
            }
        }
        return j;
    }
}

public enum Mutation { None, DoubledConnection, FrozenConnection, WrongTraceTerm }

public sealed class TotalReport
{
    public bool FrameBlockDiagonal, RicciSymmetric, Horizontal, Mixed, Vertical, TraceLegNorm, Scalar, NormGeneral, BaseNotEinstein, Ricci4TwoWays, ThirdDerivativesEnter;
    public bool AllBlocks => FrameBlockDiagonal && RicciSymmetric && Horizontal && Mixed && Vertical && TraceLegNorm && Scalar;
    public Q R4, RY, Ric2, Norm;
    public Q[,] G0 = new Q[0, 0];
    public Q[,,] DG = new Q[0, 0, 0];
    public Q[,,,] DDG = new Q[0, 0, 0, 0];
    public Q[,] Ric = new Q[0, 0];
    public Q[,] Ric4 = new Q[0, 0];
    public (int pos, int neg, int zero) Inertia;
}

public static class Total
{
    public const int N = 14;
    public static readonly (int p, int q)[] Pairs = BuildPairs();
    static (int, int)[] BuildPairs()
    {
        var l = new List<(int, int)>();
        for (int a = 0; a < 4; a++) for (int b = a; b < 4; b++) l.Add((a, b));
        return l.ToArray();
    }

    // rings are immutable after construction and shared by all threads
    static readonly TRing RX = new(4, e => e.Sum() <= 3);
    static readonly TRing RY = new(N, e => e.Sum() <= 2);
    static readonly int[] CoordX = { 0, 1, 2, 3 };

    /// <summary>Ricci tensor at a point from the 2-jet of a metric: G0, dG[A,B,C] = d_C G_AB, ddG[A,B,C,D] = d_C d_D G_AB</summary>
    public static Q[,] RicciAtPoint(int n, Q[,] g0, Q[,,] dG, Q[,,,] ddG)
    {
        var gi = Lin.Inverse(g0);
        var s1 = new Q[n, n, n];               // s1[D,B,C] = (1/2)(d_B G_DC + d_C G_DB - d_D G_BC)
        for (int d = 0; d < n; d++) for (int b = 0; b < n; b++) for (int c = 0; c < n; c++)
            s1[d, b, c] = Q.F(1, 2) * (dG[d, c, b] + dG[d, b, c] - dG[b, c, d]);
        var gam = new Q[n, n, n];              // gam[A,B,C] = Gam^A_BC
        for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) for (int c = b; c < n; c++)
        {
            Q s = Q.Zero;
            for (int d = 0; d < n; d++) if (!gi[a, d].IsZero && !s1[d, b, c].IsZero) s += gi[a, d] * s1[d, b, c];
            gam[a, b, c] = s; gam[a, c, b] = s;
        }
        // d_E Gam^A_BC = -G^AP d_E G_PQ Gam^Q_BC + G^AD d_E s1_DBC
        var t = new Q[n, n, n, n];             // t[P,B,C,E] = d_E s1_PBC - d_E G_PQ Gam^Q_BC
        for (int p = 0; p < n; p++) for (int b = 0; b < n; b++) for (int c = b; c < n; c++) for (int e = 0; e < n; e++)
        {
            Q s = Q.F(1, 2) * (ddG[p, c, b, e] + ddG[p, b, c, e] - ddG[b, c, p, e]);
            for (int q = 0; q < n; q++) if (!dG[p, q, e].IsZero && !gam[q, b, c].IsZero) s -= dG[p, q, e] * gam[q, b, c];
            t[p, b, c, e] = s; t[p, c, b, e] = s;
        }
        Q DGam(int a, int b, int c, int e)
        {
            Q s = Q.Zero;
            for (int p = 0; p < n; p++) if (!gi[a, p].IsZero && !t[p, b, c, e].IsZero) s += gi[a, p] * t[p, b, c, e];
            return s;
        }
        var trGam = new Q[n];                  // Gam^A_AF
        for (int f = 0; f < n; f++) for (int a = 0; a < n; a++) trGam[f] += gam[a, a, f];
        var ric = new Q[n, n];
        for (int b = 0; b < n; b++)
            for (int d = 0; d < n; d++)
            {
                Q s = Q.Zero;
                for (int a = 0; a < n; a++) s += DGam(a, d, b, a) - DGam(a, a, b, d);
                for (int f = 0; f < n; f++) s += trGam[f] * gam[f, d, b];
                for (int a = 0; a < n; a++) for (int f = 0; f < n; f++) s -= gam[a, d, f] * gam[f, a, b];
                ric[b, d] = s;
            }
        return ric;
    }

    public static TotalReport Compute(SectionJet jet, Q lam, Q l, Mutation mut = Mutation.None)
    {
        var rep = new TotalReport();
        // ---------------------------------------------------------------- the section in the degree-3 ring in x
        var g0 = RingGeo.NewMat(RX, 4);
        for (int a = 0; a < 4; a++)
            for (int b = 0; b < 4; b++)
            {
                var e = RX.Const(jet.A[a, b]);
                for (int c = 0; c < 4; c++)
                {
                    var xc = RX.Var(c);
                    RX.AddTo(e, RX.Scale(xc, jet.B[a, b, c]));
                    for (int d = 0; d < 4; d++)
                    {
                        var xcd = RX.Mul(xc, RX.Var(d));
                        RX.AddTo(e, RX.Scale(xcd, jet.C[a, b, c, d] * Q.F(1, 2)));
                        for (int f = 0; f < 4; f++) RX.AddTo(e, RX.Scale(RX.Mul(xcd, RX.Var(f)), jet.D[a, b, c, d, f] * Q.F(1, 6)));
                    }
                }
                g0[a, b] = e;
            }
        var g0i = RingGeo.MatInv(RX, g0);
        var gamX = RingGeo.Christoffel(RX, g0, g0i, CoordX);       // reliable to degree 2
        var ric4Ring = RingGeo.ConstPart(RingGeo.Ricci(RX, gamX, CoordX));
        // the same 4D Ricci tensor from the pointwise 2-jet formula
        var ric4 = RicciAtPoint(4, jet.A, jet.B, jet.C);
        rep.Ricci4TwoWays = Lin.Same(ric4, ric4Ring);
        rep.Ric4 = ric4;
        var ai = Lin.Inverse(jet.A);
        Q r4 = Q.Zero, ric2 = Q.Zero;
        var ricUp = Lin.Mul(ai, ric4);
        for (int a = 0; a < 4; a++) { r4 += ricUp[a, a]; for (int b = 0; b < 4; b++) ric2 += ricUp[a, b] * ricUp[b, a]; }
        rep.R4 = r4; rep.Ric2 = ric2;
        bool notEinstein = false;
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) if (ric4[a, b] != jet.A[a, b] * r4 * Q.F(1, 4)) notEinstein = true;
        rep.BaseNotEinstein = notEinstein;

        // ---------------------------------------------------------------- embed the connection into the 14-variable ring
        var gam = new Q[4, 4, 4][];            // gam[e,c,a] = Gam^e_ca(x) to degree 2
        bool thirdEnters = false;
        for (int e = 0; e < 4; e++) for (int c = 0; c < 4; c++) for (int a = 0; a < 4; a++)
        {
            var el = RY.Zero();
            for (int m = 0; m < RX.Count; m++)
            {
                var ex = RX.Exponents(m);
                int deg = ex.Sum();
                if (deg > 2 || gamX[e][c][a][m].IsZero) continue;
                if (mut == Mutation.FrozenConnection && deg > 0) continue;
                if (deg == 2) thirdEnters = true;
                var ey = new int[N];
                Array.Copy(ex, ey, 4);
                el[RY.Index(ey)] = gamX[e][c][a][m] * (mut == Mutation.DoubledConnection ? (Q)2 : Q.One);
            }
            gam[e, c, a] = el;
        }
        rep.ThirdDerivativesEnter = thirdEnters;

        // ---------------------------------------------------------------- fibre point and the metric of Y
        var g = RingGeo.NewMat(RY, 4);
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) g[a, b] = RY.Const(jet.A[a, b]);
        for (int i = 0; i < 10; i++)
        {
            var (p, q) = Pairs[i];
            var y = RY.Var(4 + i);
            RY.AddTo(g[p, q], y);
            if (p != q) RY.AddTo(g[q, p], y);
        }
        var gi = RingGeo.MatInv(RY, g);
        // theta[a,b,c] = Gam^e_ca g_eb + Gam^e_cb g_ea
        var theta = new Q[4, 4, 4][];
        for (int a = 0; a < 4; a++) for (int b = a; b < 4; b++) for (int c = 0; c < 4; c++)
        {
            var el = RY.Zero();
            for (int e = 0; e < 4; e++) { RY.MulInto(el, gam[e, c, a], g[e, b]); RY.MulInto(el, gam[e, c, b], g[e, a]); }
            theta[a, b, c] = el; theta[b, a, c] = el;
        }
        // Dg as a matrix-valued one-form: df[a,b,A]
        var df = new Q[4, 4, N][];
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++)
        {
            for (int c = 0; c < 4; c++) df[a, b, c] = RY.Scale(theta[a, b, c], -Q.One);
            for (int i = 0; i < 10; i++)
            {
                var (p, q) = Pairs[i];
                df[a, b, 4 + i] = RY.Const((a == p && b == q) || (a == q && b == p) ? Q.One : Q.Zero);
            }
        }
        // m[a,c,A] = g^ab Dg_bc(A)
        var m4 = new Q[4, 4, N][];
        var tr = new Q[N][];
        for (int bigA = 0; bigA < N; bigA++)
        {
            tr[bigA] = RY.Zero();
            for (int a = 0; a < 4; a++) for (int c = 0; c < 4; c++)
            {
                var el = RY.Zero();
                for (int b = 0; b < 4; b++) RY.MulInto(el, gi[a, b], df[b, c, bigA]);
                m4[a, c, bigA] = el;
            }
            for (int a = 0; a < 4; a++) RY.AddTo(tr[bigA], m4[a, a, bigA]);
        }
        Q lamUsed = mut == Mutation.WrongTraceTerm ? lam + Q.F(1, 10) : lam;
        var gY = new Q[N, N][];
        for (int bigA = 0; bigA < N; bigA++)
            for (int bigB = bigA; bigB < N; bigB++)
            {
                var t1 = RY.Zero();
                for (int a = 0; a < 4; a++) for (int c = 0; c < 4; c++) RY.MulInto(t1, m4[a, c, bigA], m4[c, a, bigB]);
                var t2 = RY.Mul(tr[bigA], tr[bigB]);
                var el = RY.Scale(RY.Sub(t1, RY.Scale(t2, lamUsed)), l);
                if (bigA < 4 && bigB < 4) RY.AddTo(el, g[bigA, bigB]);
                gY[bigA, bigB] = el; gY[bigB, bigA] = el;
            }

        // ---------------------------------------------------------------- 2-jet at the point and the Ricci tensor of Y
        var gm0 = new Q[N, N];
        var dG = new Q[N, N, N];
        var ddG = new Q[N, N, N, N];
        var expo = new int[N];
        for (int bigA = 0; bigA < N; bigA++) for (int bigB = 0; bigB < N; bigB++)
        {
            var el = gY[bigA, bigB];
            gm0[bigA, bigB] = el[0];
            for (int c = 0; c < N; c++)
            {
                Array.Clear(expo);
                expo[c] = 1;
                dG[bigA, bigB, c] = el[RY.Index(expo)];
                for (int d = c; d < N; d++)
                {
                    Array.Clear(expo);
                    expo[c]++; expo[d]++;
                    Q v = el[RY.Index(expo)] * (c == d ? (Q)2 : Q.One);
                    ddG[bigA, bigB, c, d] = v; ddG[bigA, bigB, d, c] = v;
                }
            }
        }
        rep.G0 = gm0; rep.DG = dG; rep.DDG = ddG;
        var ric = RicciAtPoint(N, gm0, dG, ddG);
        rep.Ric = ric;
        rep.RicciSymmetric = Lin.Same(ric, Lin.Transpose(ric));
        rep.Inertia = Lin.Inertia(gm0);

        // ---------------------------------------------------------------- adapted frame: H_c = d_c + theta_pq,c d_y_pq ; V_i = d_y_i
        var fm = new Q[N, N];
        for (int c = 0; c < 4; c++)
        {
            fm[c, c] = Q.One;
            for (int i = 0; i < 10; i++) fm[4 + i, c] = theta[Pairs[i].p, Pairs[i].q, c][0];
        }
        for (int i = 0; i < 10; i++) fm[4 + i, 4 + i] = Q.One;
        var fmT = Lin.Transpose(fm);
        var gf = Lin.Mul(fmT, Lin.Mul(gm0, fm));
        var rf = Lin.Mul(fmT, Lin.Mul(ric, fm));
        Q w = Q.One / ((Q)4 * lam - Q.One);
        bool okG = true, okH = true, okMix = true, okV = true;
        for (int a = 0; a < 4; a++)
        {
            for (int b = 0; b < 4; b++)
            {
                if (gf[a, b] != jet.A[a, b]) okG = false;
                if (rf[a, b] != ric4[a, b] + jet.A[a, b] * w / ((Q)4 * l)) okH = false;
            }
            for (int i = 4; i < N; i++)
            {
                if (!gf[a, i].IsZero || !gf[i, a].IsZero) okG = false;
                if (!rf[a, i].IsZero || !rf[i, a].IsZero) okMix = false;
            }
        }
        // vertical: Ric_VV = -(5/(4L)) F + ((W+5)/(4L)) F.Pi, Pi = projector onto the trace direction v_i = A_pq
        var pi = new Q[10, 10];
        var vTrace = new Q[10];
        for (int i = 0; i < 10; i++)
        {
            vTrace[i] = jet.A[Pairs[i].p, Pairs[i].q];
            for (int j = 0; j < 10; j++)
                pi[i, j] = jet.A[Pairs[i].p, Pairs[i].q] * ai[Pairs[j].p, Pairs[j].q] * (Pairs[j].p == Pairs[j].q ? Q.One : (Q)2) * Q.F(1, 4);
        }
        var fv = new Q[10, 10];
        for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) fv[i, j] = gf[4 + i, 4 + j];
        var fvPi = Lin.Mul(fv, pi);
        for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++)
            if (rf[4 + i, 4 + j] != fv[i, j] * (-Q.F(5, 4) / l) + fvPi[i, j] * ((w + (Q)5) / ((Q)4 * l))) okV = false;
        Q trNorm = Q.Zero;
        for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) trNorm += vTrace[i] * fv[i, j] * vTrace[j];
        rep.TraceLegNorm = trNorm == -(Q)4 * l * ((Q)4 * lam - Q.One);
        rep.FrameBlockDiagonal = okG; rep.Horizontal = okH; rep.Mixed = okMix; rep.Vertical = okV;

        // ---------------------------------------------------------------- scalars
        var gYi = Lin.Inverse(gm0);
        Q rY = Q.Zero;
        for (int a = 0; a < N; a++) for (int b = 0; b < N; b++) rY += gYi[a, b] * ric[a, b];
        rep.RY = rY;
        Q cl = ((Q)5 * w - (Q)45) * Q.F(1, 4);
        rep.Scalar = rY == r4 + cl / l;
        // Einstein tensor with the natural contraction: tr((G^-1 G_E)^2)
        var ge = new Q[N, N];
        for (int a = 0; a < N; a++) for (int b = 0; b < N; b++) ge[a, b] = ric[a, b] - gm0[a, b] * rY * Q.F(1, 2);
        var mixed = Lin.Mul(gYi, ge);
        Q n2 = Q.Zero;
        for (int a = 0; a < N; a++) for (int b = 0; b < N; b++) n2 += mixed[a, b] * mixed[b, a];
        rep.Norm = n2;
        Q ca = w * Q.F(1, 4) - cl * Q.F(1, 2), cb = -Q.F(5, 4) - cl * Q.F(1, 2);
        Q pred = ric2 + Q.F(5, 2) * r4 * r4 - ((Q)3 * ca + (Q)9 * cb) * r4 / l + ((Q)5 * ca * ca + (Q)9 * cb * cb) / (l * l);
        rep.NormGeneral = n2 == pred;
        return rep;
    }

    /// <summary>
    /// the sign-frame map as a statement about 2-jets: with y -> -y, the metric built from (-jet, L) is minus the one built
    /// from (jet, -L): value, first and second derivatives.
    /// </summary>
    public static bool FlippedJetIsMinus(TotalReport flipped, TotalReport reference)
    {
        int S(int a) => a < 4 ? 1 : -1;
        for (int a = 0; a < N; a++) for (int b = 0; b < N; b++)
        {
            Q s2 = (Q)(-S(a) * S(b));
            if (flipped.G0[a, b] != s2 * reference.G0[a, b]) return false;
            for (int c = 0; c < N; c++)
            {
                if (flipped.DG[a, b, c] != s2 * (Q)S(c) * reference.DG[a, b, c]) return false;
                for (int d = 0; d < N; d++) if (flipped.DDG[a, b, c, d] != s2 * (Q)(S(c) * S(d)) * reference.DDG[a, b, c, d]) return false;
            }
        }
        return true;
    }
}
