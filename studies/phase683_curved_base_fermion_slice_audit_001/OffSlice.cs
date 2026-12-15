// Phase683 - link legs off the conformal slice, second-order expansion in diagonal traceless shape deviations.
// INHERITED input (proved in phase678, STUDY.md section 0 item 3, units L = 1, fibre parameter 1/2): at the fibre point
// diag(d_i) with x_i = eta_i / d_i the Ricci tensor is diagonal in the adapted frame,
//   horizontal i: 1/4 + 3 X_i - sum_(j != i) (X_i - X_j)^2,  fibre (i,j): -5/4 + (X_i - X_j)^2,  traceless diagonal: -5/4,
//   trace: 1/4,  X_i := K x_i = u exp(-h_i) for d_i = s eta_i exp(h_i), sum h_i = 0, u = K/s.
// Truncated power series in (h_1, h_2, h_3) with h_4 = -(h_1 + h_2 + h_3); coefficients are polynomials in u.
namespace Phase683;

public sealed class Ser
{
    public PolyQ C0 = PolyQ.Zero;
    public PolyQ[] C1 = { PolyQ.Zero, PolyQ.Zero, PolyQ.Zero };
    public PolyQ[,] C2 = new PolyQ[3, 3];     // sum over i <= j of C2[i,j] h_i h_j
    public Ser() { for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) C2[i, j] = PolyQ.Zero; }
    public static Ser Const(PolyQ c) => new() { C0 = c };
    public static Ser Const(Q c) => new() { C0 = PolyQ.Const(c) };
    public static Ser H(int i)
    {
        var s = new Ser();
        if (i < 3) s.C1[i] = PolyQ.Const(Q.One);
        else for (int k = 0; k < 3; k++) s.C1[k] = PolyQ.Const(-Q.One);
        return s;
    }
    public static Ser operator +(Ser a, Ser b)
    {
        var r = new Ser { C0 = a.C0 + b.C0 };
        for (int i = 0; i < 3; i++) { r.C1[i] = a.C1[i] + b.C1[i]; for (int j = i; j < 3; j++) r.C2[i, j] = a.C2[i, j] + b.C2[i, j]; }
        return r;
    }
    public static Ser operator *(PolyQ k, Ser a)
    {
        var r = new Ser { C0 = k * a.C0 };
        for (int i = 0; i < 3; i++) { r.C1[i] = k * a.C1[i]; for (int j = i; j < 3; j++) r.C2[i, j] = k * a.C2[i, j]; }
        return r;
    }
    public static Ser operator *(Q k, Ser a) => PolyQ.Const(k) * a;
    public static Ser operator -(Ser a, Ser b) => a + (-Q.One) * b;
    public static Ser operator *(Ser a, Ser b)
    {
        var r = new Ser { C0 = a.C0 * b.C0 };
        for (int i = 0; i < 3; i++) r.C1[i] = a.C0 * b.C1[i] + a.C1[i] * b.C0;
        for (int i = 0; i < 3; i++)
            for (int j = i; j < 3; j++)
            {
                var v = a.C0 * b.C2[i, j] + a.C2[i, j] * b.C0 + a.C1[i] * b.C1[j];
                if (i != j) v += a.C1[j] * b.C1[i];
                r.C2[i, j] = v;
            }
        return r;
    }
    public bool IsZero()
    {
        if (!C0.IsZero) return false;
        for (int i = 0; i < 3; i++) { if (!C1[i].IsZero) return false; for (int j = i; j < 3; j++) if (!C2[i, j].IsZero) return false; }
        return true;
    }
    public bool Same(Ser o) => (this - o).IsZero();
}

public static class OffSlice
{
    public sealed class Result
    {
        public bool TraceIdentity, RExp, MuTr, MuDiag, MuFibre, MuH, SliceValues;
        public string FirstOrder = "", Hessian = "";
        public Q HessAtH = Q.Zero, HessAtTr = Q.Zero, HessAt9 = Q.Zero, SplitAtH = Q.Zero;
        public bool All => TraceIdentity && RExp && MuTr && MuDiag && MuFibre && MuH && SliceValues;
    }

    public static Result Run()
    {
        var res = new Result();
        PolyQ u = PolyQ.X;
        Q half = Q.F(1, 2);
        var h = new Ser[4];
        for (int i = 0; i < 4; i++) h[i] = Ser.H(i);
        // X_i = u exp(-h_i) to second order
        var x = new Ser[4];
        for (int i = 0; i < 4; i++) x[i] = u * (Ser.Const(Q.One) - h[i] + half * (h[i] * h[i]));
        Ser Sq(Ser a) => a * a;
        var ricH = new Ser[4];
        for (int i = 0; i < 4; i++)
        {
            Ser s = Ser.Const(Q.F(1, 4)) + (Q)3 * x[i];
            for (int j = 0; j < 4; j++) if (j != i) s = s - Sq(x[i] - x[j]);
            ricH[i] = s;
        }
        var ricF = new Dictionary<(int, int), Ser>();
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) ricF[(i, j)] = Ser.Const(Q.F(-5, 4)) + Sq(x[i] - x[j]);
        Ser sumX = x[0] + x[1] + x[2] + x[3];
        Ser sumX2 = Sq(x[0]) + Sq(x[1]) + Sq(x[2]) + Sq(x[3]);
        Ser r = Ser.Const((Q)(-10)) + (Q)3 * sumX - ((Q)4 * sumX2 - Sq(sumX));
        Ser tot = Ser.Const(Q.F(-15, 4) + Q.F(1, 4));
        for (int i = 0; i < 4; i++) tot += ricH[i];
        foreach (var v in ricF.Values) tot += v;
        res.TraceIdentity = tot.Same(r);
        // mu_j = sum_a G_a - 2 G_j with G = Ric - R/2 on 14 legs: sum_a G_a = -6 R, so mu_j = -5 R - 2 Ric_j
        Ser Mu(Ser ric) => (Q)(-5) * r - (Q)2 * ric;
        var muH = ricH.Select(Mu).ToArray();
        Ser muTr = Mu(Ser.Const(Q.F(1, 4))), muD = Mu(Ser.Const(Q.F(-5, 4)));
        Ser s2 = Sq(h[0]) + Sq(h[1]) + Sq(h[2]) + Sq(h[3]);
        PolyQ c(Q a) => PolyQ.Const(a);
        PolyQ q2 = u * (c(Q.F(3, 2)) - (Q)4 * u);            // u (3/2 - 4u)
        res.RExp = r.Same(Ser.Const(c(-10) + (Q)12 * u) + q2 * s2);
        Ser common = (Q)(-5) * (q2 * s2);                     // -5 u (3/2 - 4u) tr h^2 = 5 u (4u - 3/2) tr h^2
        res.MuTr = muTr.Same(Ser.Const(c(Q.F(99, 2)) - (Q)60 * u) + common);
        res.MuDiag = muD.Same(Ser.Const(c(Q.F(105, 2)) - (Q)60 * u) + common);
        bool mf = true;
        foreach (var ((i, j), ric) in ricF)
            mf &= Mu(ric).Same(Ser.Const(c(Q.F(105, 2)) - (Q)60 * u) + common - ((Q)2 * (u * u)) * Sq(h[i] - h[j]));
        res.MuFibre = mf;
        bool mh = true;
        for (int i = 0; i < 4; i++)
        {
            Ser hi2 = Sq(h[i]);
            Ser guess = Ser.Const(c(Q.F(99, 2)) - (Q)66 * u) + ((Q)6 * u) * h[i] - ((Q)3 * u) * hi2 + ((Q)2 * (u * u)) * ((Q)4 * hi2 + s2) + common;
            mh &= muH[i].Same(guess);
        }
        res.MuH = mh;
        res.SliceValues = muH[0].C0.Same(c(Q.F(99, 2)) - (Q)66 * u) && muTr.C0.Same(c(Q.F(99, 2)) - (Q)60 * u) && muD.C0.Same(c(Q.F(105, 2)) - (Q)60 * u);
        res.FirstOrder = $"coefficient of h_1 in mu_H,1: {muH[0].C1[0]}";
        PolyQ hess = (Q)(-5) * q2;
        res.Hessian = $"coefficient of tr h^2 in the trace and traceless-diagonal legs: {hess}";
        res.HessAtH = hess.At(Q.F(3, 4)); res.HessAtTr = hess.At(Q.F(33, 40)); res.HessAt9 = hess.At(Q.F(7, 8));
        res.SplitAtH = ((Q)6 * u).At(Q.F(3, 4));
        return res;
    }

    /// <summary>signature of tr(X Y) on the nine traceless eta-symmetric directions</summary>
    public static (int pos, int neg) ShapeSignature(int[] eta4)
    {
        // pairs E_ij + eta_i eta_j E_ji: tr X^2 = 2 eta_i eta_j ; three traceless diagonal directions: positive; all mutually orthogonal
        int pos = 3, neg = 0;
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) { if (eta4[i] * eta4[j] > 0) pos++; else neg++; }
        return (pos, neg);
    }
}
