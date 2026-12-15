// Phase683 - the real 3x3 block of the reduced slice system for the non-recorded Clifford sign, block type sigma = +1:
//     Phi' = N1(tau) Phi,  N1 = [[a1, r3, 0], [-r3, -a9, 2 z], [0, -2 z, a9]],
//     a1 = eps (99 - 132 u), a9 = eps (105 - 120 u), r3 = sqrt 3, u = e^{-tau}, z = sqrt u.
// The adjoint system Psi' = -N1^T Psi is the block of type sigma = -1 (exact identity -N1(eps)^T = N1(-eps)).
// In the variable z the adjoint system has a regular singular point at z = 0 and polynomial coefficients, so its
// Frobenius solution with the real exponent 210 eps is z^(210 eps) times an ENTIRE power series.  That series is
// summed here in interval arithmetic (fixed-point, outward rounding) with a rigorous tail bound.
// Rationalised variables: Y = (sqrt3 psi_1, psi_2, psi_3),  z Y' = (A0 + z A1 + z^2 A2) Y,
//     A0 = [[198 eps, -6, 0], [2, -210 eps, 0], [0, 0, 210 eps]], A1 = [[0,0,0],[0,0,-4],[0,4,0]], A2 = eps diag(-264, 240, -240).
using System.Numerics;

namespace Phase683;

public readonly struct Iv
{
    public readonly BigInteger Lo, Hi;
    public Iv(BigInteger lo, BigInteger hi) { Lo = lo; Hi = hi; }
    public static Iv operator +(Iv a, Iv b) => new(a.Lo + b.Lo, a.Hi + b.Hi);
    public static Iv operator -(Iv a, Iv b) => new(a.Lo - b.Hi, a.Hi - b.Lo);
    public static Iv operator -(Iv a) => new(-a.Hi, -a.Lo);
    public BigInteger AbsUp => BigInteger.Max(BigInteger.Abs(Lo), BigInteger.Abs(Hi));
    public BigInteger AbsLow => Lo.Sign > 0 ? Lo : Hi.Sign < 0 ? -Hi : BigInteger.Zero;
    public int SignCertain => Lo.Sign > 0 ? 1 : Hi.Sign < 0 ? -1 : 0;
    public BigInteger Mid => (Lo + Hi) >> 1;
    public BigInteger Width => Hi - Lo;
}

/// <summary>interval arithmetic on fixed-point numbers m 2^-P</summary>
public sealed class IA
{
    public readonly int P;
    public IA(int p) { P = p; }
    static BigInteger FloorDiv(BigInteger a, BigInteger b) { var q = BigInteger.DivRem(a, b, out var r); return (!r.IsZero && (r.Sign < 0) != (b.Sign < 0)) ? q - 1 : q; }
    static BigInteger CeilDiv(BigInteger a, BigInteger b) => -FloorDiv(-a, b);
    BigInteger ShF(BigInteger x) => x >> P;
    BigInteger ShC(BigInteger x) => -((-x) >> P);
    public Iv FromQ(Q q) => new(FloorDiv(q.Num << P, q.Den), CeilDiv(q.Num << P, q.Den));
    public Iv Mul(Iv a, Iv b)
    {
        BigInteger p1 = a.Lo * b.Lo, p2 = a.Lo * b.Hi, p3 = a.Hi * b.Lo, p4 = a.Hi * b.Hi;
        BigInteger lo = BigInteger.Min(BigInteger.Min(p1, p2), BigInteger.Min(p3, p4));
        BigInteger hi = BigInteger.Max(BigInteger.Max(p1, p2), BigInteger.Max(p3, p4));
        return new Iv(ShF(lo), ShC(hi));
    }
    public static Iv MulInt(Iv a, long k) => k >= 0 ? new Iv(a.Lo * k, a.Hi * k) : new Iv(a.Hi * k, a.Lo * k);
    public static Iv DivInt(Iv a, long k) => new(FloorDiv(a.Lo, k), CeilDiv(a.Hi, k));   // k > 0
}

public static class Ode
{
    public sealed class Series
    {
        public Iv Y1, Y2, Y3;        // enclosure of sum_n y_n z1^n (the positive factor z1^(210 eps) is dropped)
        public int Terms, P, Z1;
        public bool Ok;
    }

    /// <summary>encloses the entire part of the adjoint Frobenius solution at z = z1 for a rational eps > 0</summary>
    public static Series AdjointSeries(Q eps, int z1, int p)
    {
        var ia = new IA(p);
        var res = new Series { P = p, Z1 = z1 };
        Q u1 = (Q)z1 * (Q)z1;
        Iv cA = ia.FromQ((Q)264 * eps * u1), cB = ia.FromQ((Q)240 * eps * u1);
        long fz = 4L * z1;
        BigInteger one = BigInteger.One << p;
        var zero = new Iv(BigInteger.Zero, BigInteger.Zero);
        Iv[] t2 = { zero, zero, zero }, t1 = { zero, zero, new Iv(one, one) };
        Iv s1 = t1[0], s2 = t1[1], s3 = t1[2];
        BigInteger Norm(Iv[] t) => BigInteger.Max(t[0].AbsUp, BigInteger.Max(t[1].AbsUp, t[2].AbsUp));
        BigInteger small = BigInteger.One << (p / 2);
        Q growth = (Q)fz + (Q)264 * eps * u1;      // 4 z1 ||t'|| + 264 eps z1^2 ||t''||  bounds the right-hand side
        for (int n = 1; n < 400000; n++)
        {
            Iv rhs1 = -ia.Mul(cA, t2[0]);
            Iv rhs2 = ia.Mul(cB, t2[1]) - IA.MulInt(t1[2], fz);
            Iv rhs3 = IA.MulInt(t1[1], fz) - ia.Mul(cB, t2[2]);
            Q a = (Q)n + (Q)12 * eps, b = (Q)n + (Q)420 * eps;
            Q det = a * b + (Q)12;
            Iv k11 = ia.FromQ(b / det), k12 = ia.FromQ((Q)6 / det), k21 = ia.FromQ((Q)2 / det), k22 = ia.FromQ(a / det);
            var t = new Iv[3];
            t[0] = ia.Mul(k11, rhs1) - ia.Mul(k12, rhs2);
            t[1] = ia.Mul(k21, rhs1) + ia.Mul(k22, rhs2);
            t[2] = IA.DivInt(rhs3, n);
            s1 += t[0]; s2 += t[1]; s3 += t[2];
            t2 = t1; t1 = t;
            // tail: for m > n, ||t_m|| <= q max(||t_(m-1)||, ||t_(m-2)||) with q = (m + 420 eps + 6)(4 z1 + 264 eps z1^2)/m^2, decreasing in m
            Q m1 = (Q)(n + 1);
            bool qHalf = (Q)2 * (m1 + (Q)420 * eps + (Q)6) * growth <= m1 * m1;
            if (qHalf)
            {
                BigInteger s = BigInteger.Max(Norm(t1), Norm(t2));
                if (s <= small)
                {
                    BigInteger tail = 2 * s + 1;        // sum over m > n of ||t_m|| <= 2 s q / (1 - q) <= 2 s
                    var tv = new Iv(-tail, tail);
                    res.Y1 = s1 + tv; res.Y2 = s2 + tv; res.Y3 = s3 + tv; res.Terms = n; res.Ok = true;
                    return res;
                }
            }
        }
        res.Y1 = s1; res.Y2 = s2; res.Y3 = s3; res.Ok = false;
        return res;
    }

    public static int Z1For(Q eps, double e) => (int)Math.Ceiling(Math.Sqrt(e / eps.ToDouble()));
    public static int PFor(double e) => (int)(364.0 * e) + 1100;

    public sealed class Cert
    {
        public int Sign;            // certified sign of the matching function (0: not certified)
        public Q KappaSq = Q.Zero;
        public int Z1, P, Terms;
        public bool ConeOk, SeriesOk;
        public double LogDominance;
        public double Log2SignalOverWidth;   // log2 of |psi_2| / (width of its enclosure)  // log10 of (psi_2^2 lower bound) / (kappa^2 (psi_1^2 + psi_3^2) upper bound)
    }

    /// <summary>certified sign of Delta(eps) = Psi(z1) . Phi_minus(z1) (Phi_minus normalised to second component +1).
    /// Cone lemma (STUDY.md section 4.3): for u >= u1 with sqrt(3 + 4u) &lt;= kappa eps (120 u - 105), kappa &lt;= 1, the solution
    /// decaying towards tau -> -infinity satisfies x^2 + w^2 &lt;= kappa^2 y^2 at u1.  Hence sign Delta = sign psi_2 when
    /// psi_2^2 > kappa^2 (psi_1^2 + psi_3^2).</summary>
    public static Cert Certify(Q eps, double e)
    {
        var c = new Cert();
        int z1 = Z1For(eps, e); int p = PFor(e);
        c.Z1 = z1; c.P = p;
        Q u1 = (Q)z1 * (Q)z1;
        Q m = eps * ((Q)120 * u1 - (Q)105);
        if (m.Sign <= 0 || u1 <= Q.F(7, 8)) return c;
        c.KappaSq = ((Q)3 + (Q)4 * u1) / (m * m);
        c.ConeOk = c.KappaSq <= Q.One;
        var s = AdjointSeries(eps, z1, p);
        c.SeriesOk = s.Ok; c.Terms = s.Terms;
        if (!c.ConeOk || !s.Ok) return c;
        int sg = s.Y2.SignCertain;
        if (sg == 0) return c;
        c.Log2SignalOverWidth = BigInteger.Log(s.Y2.AbsLow, 2.0) - BigInteger.Log(s.Y2.Width + 1, 2.0);
        // psi_1 = Y1 / sqrt3 :  psi_2^2 > kappa^2 (Y1^2 / 3 + Y3^2)   <=>   3 den psi_2^2 > num (Y1^2 + 3 Y3^2)
        BigInteger lhs = 3 * c.KappaSq.Den * s.Y2.AbsLow * s.Y2.AbsLow;
        BigInteger rhs = c.KappaSq.Num * (s.Y1.AbsUp * s.Y1.AbsUp + 3 * s.Y3.AbsUp * s.Y3.AbsUp);
        if (lhs > rhs) c.Sign = sg;
        c.LogDominance = rhs.IsZero ? double.PositiveInfinity : (BigInteger.Log10(lhs) - BigInteger.Log10(rhs));
        return c;
    }

    /// <summary>midpoint of the enclosure of psi_2 at fixed z1 (used only to locate the zeros)</summary>
    public static Q Psi2Mid(Q eps, int z1, int p)
    {
        var s = AdjointSeries(eps, z1, p);
        if (!s.Ok) throw new InvalidOperationException("series did not terminate");
        return new Q(s.Y2.Mid, BigInteger.One << p);
    }

    static Q RoundDyadic(Q x, int bits) { BigInteger d = BigInteger.One << bits; return new Q((x.Num * d) / x.Den, d); }

    /// <summary>refines a sign change of psi_2(z1; eps) between a and b (regula falsi with the Illinois modification)</summary>
    public static Q Refine(Q a, Q b, int z1, int p, out int iterations)
    {
        Q fa = Psi2Mid(a, z1, p), fb = Psi2Mid(b, z1, p);
        if (fa.Sign * fb.Sign >= 0) throw new InvalidOperationException("Refine: no sign change");
        Q tol = new(BigInteger.One, BigInteger.One << 150);
        int side = 0; Q best = a;
        for (iterations = 0; iterations < 200; iterations++)
        {
            Q c = RoundDyadic((a * fb - b * fa) / (fb - fa), 220);
            if (c <= Q.Min(a, b) || c >= Q.Max(a, b)) c = RoundDyadic((a + b) / (Q)2, 220);
            Q fc = Psi2Mid(c, z1, p);
            best = c;
            if (fc.IsZero) break;
            if (fc.Sign == fb.Sign) { b = c; fb = fc; if (side == -1) fa = fa / (Q)2; side = -1; }
            else { a = c; fa = fc; if (side == 1) fb = fb / (Q)2; side = 1; }
            if ((b - a).Abs() < tol) break;
        }
        return best;
    }

    static double[] Rhs(double tau, double eps, double[] y)
    {
        double u = Math.Exp(-tau), z = Math.Exp(-tau / 2), r3 = Math.Sqrt(3.0);
        double a1 = eps * (99 - 132 * u), a9 = eps * (105 - 120 * u);
        return new[] { a1 * y[0] + r3 * y[1], -r3 * y[0] - a9 * y[1] + 2 * z * y[2], -2 * z * y[1] + a9 * y[2] };
    }

    /// <summary>FLOAT side note: weight |Phi|^2 dtau of the solution decaying at tau -> -infinity, shot forward from large u
    /// (classical fourth-order steps); returns the fraction of the weight with 0.5 &lt; u &lt; 1.2, the fraction in the far tail
    /// u &lt; e^-9 (estimated from the decay rate 3 eps of the complex pair) and the position of the maximum of the density.</summary>
    public static (double window, double tail, double peakU) Profile(double eps)
    {
        double umax = Math.Max(Math.Max(40.0 / (120 * eps), 4.0 * Math.Pow(2 / (120 * eps), 2)), 30.0);
        double t = -Math.Log(umax), tEnd = 9.0, h = 2.5e-4;
        double[] y = { 0, 1, 0 };
        double tot = 0, win = 0, wPrev = 1, peak = 0, peakU = umax;
        double lo = -Math.Log(1.2), hi = -Math.Log(0.5);
        while (t < tEnd)
        {
            var k1 = Rhs(t, eps, y);
            var k2 = Rhs(t + h / 2, eps, new[] { y[0] + h / 2 * k1[0], y[1] + h / 2 * k1[1], y[2] + h / 2 * k1[2] });
            var k3 = Rhs(t + h / 2, eps, new[] { y[0] + h / 2 * k2[0], y[1] + h / 2 * k2[1], y[2] + h / 2 * k2[2] });
            var k4 = Rhs(t + h, eps, new[] { y[0] + h * k3[0], y[1] + h * k3[1], y[2] + h * k3[2] });
            for (int i = 0; i < 3; i++) y[i] += h / 6 * (k1[i] + 2 * k2[i] + 2 * k3[i] + k4[i]);
            t += h;
            double w = y[0] * y[0] + y[1] * y[1] + y[2] * y[2];
            double seg = 0.5 * (w + wPrev) * h;
            tot += seg;
            if (t > lo && t <= hi) win += seg;
            if (w > peak) { peak = w; peakU = Math.Exp(-t); }
            wPrev = w;
        }
        double tail = wPrev / (6 * eps);
        return (win / (tot + tail), tail / (tot + tail), peakU);
    }
}
