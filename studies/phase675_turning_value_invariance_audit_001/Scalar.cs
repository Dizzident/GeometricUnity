// Phase675 - scalar control: the Laplace-Beltrami operator of the tautological metric on Y (points: a Lorentzian
// metric g at a point of flat four-space) on modes e^{ik.b} |det g|^(sig/2) F(xi), xi = g^-1(k,k), with the fibre
// parameter lam kept symbolic through mu = lam / (4 lam - 1) (the dual fibre metric is linear in mu).
//   metric on Y:      h g(db, db) + L [ tr(g^-1 dg g^-1 dg) - lam (tr g^-1 dg)^2 ]            (h = L = 1 below)
//   dual on the fibre: <df, df'> = tr(g p g p') - mu tr(g p) tr(g p'),  p = symmetric matrix of derivatives, df = tr(p dg)
//   box f = (1/w) d_i ( w G^{ij} d_j f ) + g^{mu nu} d_mu d_nu f,   w = |det g|^(1/2) x fibre volume = const |det g|^(-2)
// Second derivation by code: polynomial arithmetic in the ten fibre coordinates g_ab (a <= b), exact quotient-rule
// derivatives at rational Lorentzian points. A number c0 - mu c1 is carried as the pair (c0, c1).
using System.Numerics;
using P665;
using P666;
using P674;

namespace P675;

public static class Scalar
{
    public const int SV = 0, GV = 1, XV = 2, MU = 3, TV = 4, MV = 5;       // variables of the symbol: s, sig, xi, mu, tau, m
    static readonly (int a, int b)[] Pairs = { (0, 0), (0, 1), (0, 2), (0, 3), (1, 1), (1, 2), (1, 3), (2, 2), (2, 3), (3, 3) };
    static int Idx(int a, int b) => Array.IndexOf(Pairs, (Math.Min(a, b), Math.Max(a, b)));
    static readonly int[][] Perm4 = MakePerms();
    static int[][] MakePerms()
    {
        var l = new List<int[]>();
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) for (int c = 0; c < 4; c++) for (int d = 0; d < 4; d++) if (new[] { a, b, c, d }.Distinct().Count() == 4) l.Add(new[] { a, b, c, d });
        return l.ToArray();
    }
    static int Sign(int[] p) { int s = 1; for (int i = 0; i < p.Length; i++) for (int j = i + 1; j < p.Length; j++) if (p[i] > p[j]) s = -s; return s; }
    static MPoly Det(MPoly[,] m, int[] rows, int[] cols)
    {
        int n = rows.Length; MPoly d = 0;
        foreach (var p in Perm4.Select(pp => pp.Where(x => x < n).ToArray()).Where(pp => pp.Length == n).Select(pp => string.Join(",", pp)).Distinct().Select(s => s.Split(',').Select(int.Parse).ToArray()))
        { MPoly t = Sign(p); for (int i = 0; i < n; i++) t = t * m[rows[i], cols[p[i]]]; d = d + t; }
        return d;
    }

    public sealed class Result
    {
        public bool DualMetricOk = true, VolumeOk = true, ConstantsSame = true, HandAgrees = true, CovectorIndependent = true;
        public (Q c0, Q c1)[] Consts = new (Q, Q)[5]; public List<string> Lines = new(); public string VolumeConstant = "";
    }

    /// <summary>The five structure constants by the coordinate Laplace-Beltrami operator, at several rational Lorentzian points.</summary>
    public static Result StructureConstants(int nPoints)
    {
        var res = new Result();
        var g = new MPoly[4, 4]; for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) g[a, b] = MPoly.V(Idx(a, b));
        var all = new[] { 0, 1, 2, 3 }; var D = Det(g, all, all);
        var cof = new MPoly[4, 4];
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) { var rows = all.Where(x => x != a).ToArray(); var cols = all.Where(x => x != b).ToArray(); cof[a, b] = (Q)((a + b) % 2 == 0 ? 1 : -1) * Det(g, rows, cols); }
        // dual metric components as polynomials: Ga - mu Gb
        Q[,] Pm(int p) { var m = new Q[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) m[i, j] = Q.Zero; var (a, b) = Pairs[p]; if (a == b) m[a, a] = 1; else { m[a, b] = Q.F(1, 2); m[b, a] = Q.F(1, 2); } return m; }
        Q[,] Em(int p) { var m = new Q[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) m[i, j] = Q.Zero; var (a, b) = Pairs[p]; m[a, b] = 1; m[b, a] = 1; return m; }
        var gP = new MPoly[10][,];
        for (int p = 0; p < 10; p++) { var pm = Pm(p); gP[p] = new MPoly[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { MPoly t = 0; for (int k = 0; k < 4; k++) if (!pm[k, j].IsZero) t = t + pm[k, j] * g[i, k]; gP[p][i, j] = t; } }
        var Ga = new MPoly[10, 10]; var Gb = new MPoly[10, 10]; var tr = new MPoly[10];
        for (int p = 0; p < 10; p++) { MPoly t = 0; for (int i = 0; i < 4; i++) t = t + gP[p][i, i]; tr[p] = t; }
        for (int p = 0; p < 10; p++) for (int q = 0; q < 10; q++) { MPoly t = 0; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) t = t + gP[p][i, j] * gP[q][j, i]; Ga[p, q] = t; Gb[p, q] = tr[p] * tr[q]; }
        var divA = new MPoly[10]; var divB = new MPoly[10];
        for (int j = 0; j < 10; j++) { MPoly ta = 0, tb = 0; for (int i = 0; i < 10; i++) { ta = ta + Ga[i, j].Diff(i); tb = tb + Gb[i, j].Diff(i); } divA[j] = ta; divB[j] = tb; }
        var D1 = Enumerable.Range(0, 10).Select(i => D.Diff(i)).ToArray(); var D2 = new MPoly[10, 10]; for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) D2[i, j] = D1[i].Diff(j);
        var covs = new[] { new Q[] { 1, 2, -1, 3 }, new Q[] { 0, 1, 5, -2 } };
        var Nk = covs.Select(k => { MPoly t = 0; for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) t = t + (k[a] * k[b]) * cof[a, b]; return t; }).ToArray();
        var N1 = Nk.Select(n => Enumerable.Range(0, 10).Select(i => n.Diff(i)).ToArray()).ToArray();

        ulong seed = 675; int Rnd(int lo, int hi) { seed = seed * 6364136223846793005UL + 1442695040888963407UL; return lo + (int)((seed >> 33) % (ulong)(hi - lo + 1)); }
        var eta = new Q[] { 1, -1, -1, -1 }; var names = new[] { "|d xi|^2 / xi^2", "<du, d xi> / xi", "|du|^2", "box_F(xi) / xi", "box_F(u)" };
        var hand = new (Q, Q)[] { (1, 1), (-1, -4), (4, 16), (2, -1), (2, 8) };
        for (int pt = 0; pt < nPoints; pt++)
        {
            Q[,] A; Q[,] g0;
            while (true)
            {
                A = new Q[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) A[i, j] = Q.F(Rnd(-3, 3), Rnd(1, 3));
                if (Lin.Det(A).IsZero) continue;
                g0 = new Q[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { Q t = Q.Zero; for (int k = 0; k < 4; k++) t += A[i, k] * eta[k] * A[j, k]; g0[i, j] = t; }
                break;
            }
            var x = Pairs.Select(p => g0[p.a, p.b]).ToArray(); var gi = Lin.Inverse(g0); var d0 = D.Eval(x);
            // fibre metric at the point: G0 - lam G1, and the dual Ga - mu Gb
            var G0 = new Q[10, 10]; var G1 = new Q[10, 10]; var ga = new Q[10, 10]; var gb = new Q[10, 10];
            var giE = Enumerable.Range(0, 10).Select(p => Lin.Mul(gi, Em(p))).ToArray();
            for (int p = 0; p < 10; p++) for (int q = 0; q < 10; q++) { G0[p, q] = Lin.Tr(Lin.Mul(giE[p], giE[q])); G1[p, q] = Lin.Tr(giE[p]) * Lin.Tr(giE[q]); ga[p, q] = Ga[p, q].Eval(x); gb[p, q] = Gb[p, q].Eval(x); }
            // (G0 - lam G1)((4 lam - 1) ga - lam gb) = (4 lam - 1) 1 as a polynomial identity in lam:
            var i1 = Lin.Mul(G0, ga); bool id1 = true; for (int p = 0; p < 10; p++) for (int q = 0; q < 10; q++) if (i1[p, q] != (Q)(p == q ? 1 : 0)) id1 = false;
            bool id2 = Lin.IsZero(Lin.Sub(Lin.Mul(G1, ga), Lin.Mul(G0, gb)));
            var g1b = Lin.Mul(G1, gb); var g1a = Lin.Mul(G1, ga); bool id3 = true; for (int p = 0; p < 10; p++) for (int q = 0; q < 10; q++) if (g1b[p, q] != (Q)4 * g1a[p, q]) id3 = false;
            if (!(id1 && id2 && id3)) res.DualMetricOk = false;
            // det(G0 - lam G1) (det g)^5 = -64 (4 lam - 1): a polynomial of degree at most 10 in lam, tested at 11 values
            var d5 = d0.Pow(5);
            for (int l = 0; l <= 10; l++) { var m = new Q[10, 10]; for (int p = 0; p < 10; p++) for (int q = 0; q < 10; q++) m[p, q] = G0[p, q] - (Q)l * G1[p, q]; if (Lin.Det(m) * d5 != (Q)(-64 * (4 * l - 1))) res.VolumeOk = false; }
            // derivatives of u = log |det g| and of xi = N / D
            var dD = D1.Select(p => p.Eval(x)).ToArray(); var ddD = new Q[10, 10]; for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) ddD[i, j] = D2[i, j].Eval(x);
            var u1 = dD.Select(v => v / d0).ToArray(); var u2 = new Q[10, 10]; for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) u2[i, j] = ddD[i, j] / d0 - dD[i] * dD[j] / (d0 * d0);
            var dva = divA.Select(p => p.Eval(x)).ToArray(); var dvb = divB.Select(p => p.Eval(x)).ToArray();
            (Q, Q) Ip(Q[] f, Q[] h) { Q a = Q.Zero, b = Q.Zero; for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) { var t = f[i] * h[j]; a += t * ga[i, j]; b += t * gb[i, j]; } return (a, b); }
            (Q, Q) Box(Q[] f1, Q[,] f2)
            {
                Q a = Q.Zero, b = Q.Zero;
                for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) { a += ga[i, j] * f2[i, j]; b += gb[i, j] * f2[i, j]; var t = (Q)(-2) * u1[i] * f1[j]; a += t * ga[i, j]; b += t * gb[i, j]; }
                for (int j = 0; j < 10; j++) { a += dva[j] * f1[j]; b += dvb[j] * f1[j]; }
                return (a, b);
            }
            for (int kc = 0; kc < covs.Length; kc++)
            {
                var n0 = Nk[kc].Eval(x); if (n0.IsZero) throw new InvalidOperationException("covector on the cone at a test point");
                var dN = N1[kc].Select(p => p.Eval(x)).ToArray(); var xi = n0 / d0;
                var x1 = new Q[10]; var x2 = new Q[10, 10];
                for (int i = 0; i < 10; i++) x1[i] = (dN[i] * d0 - n0 * dD[i]) / (d0 * d0);
                for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++)
                    {
                        var nij = N1[kc][i].Diff(j).Eval(x);
                        x2[i, j] = nij / d0 - (dN[i] * dD[j] + dN[j] * dD[i]) / (d0 * d0) - n0 * ddD[i, j] / (d0 * d0) + (Q)2 * n0 * dD[i] * dD[j] / (d0 * d0 * d0);
                    }
                var c = new (Q, Q)[5]; var t1 = Ip(x1, x1); c[0] = (t1.Item1 / (xi * xi), t1.Item2 / (xi * xi)); var t2 = Ip(u1, x1); c[1] = (t2.Item1 / xi, t2.Item2 / xi); c[2] = Ip(u1, u1);
                var t4 = Box(x1, x2); c[3] = (t4.Item1 / xi, t4.Item2 / xi); c[4] = Box(u1, u2);
                if (pt == 0 && kc == 0) res.Consts = c;
                for (int i = 0; i < 5; i++) { if (c[i] != res.Consts[i]) { if (kc == 0) res.ConstantsSame = false; else res.CovectorIndependent = false; } if (c[i] != hand[i]) res.HandAgrees = false; }
                if (kc == 0) res.Lines.Add($"point {pt + 1} (det g = {d0}, xi = {xi}): dual-metric identities {id1 && id2 && id3}; " + string.Join("; ", Enumerable.Range(0, 5).Select(i => $"{names[i]} = {Pair(c[i])}")));
            }
        }
        res.VolumeConstant = "-64 (4 lam - 1)";
        return res;
    }
    public static string Pair((Q c0, Q c1) c) => c.c1.IsZero ? c.c0.ToString() : $"({c.c0}) - ({c.c1}) mu";
    /// <summary>c0 - c1 mu as a rational function of lam: ((4 c0 - c1) lam - c0) / (4 lam - 1); returns the numerator (constant term, coefficient of lam).</summary>
    public static (Q n0, Q n1) LamNumerator((Q c0, Q c1) c) => (-c.c0, (Q)4 * c.c0 - c.c1);
    public static string LamStr((Q c0, Q c1) c) { var (n0, n1) = LamNumerator(c); return $"(({n1}) lam + ({n0})) / (4 lam - 1)"; }
    public static Q AtLam((Q c0, Q c1) c, Q lam) { var (n0, n1) = LamNumerator(c); return (n1 * lam + n0) / ((Q)4 * lam - Q.One); }
    static MPoly Lin2((Q c0, Q c1) c) => MPoly.C(c.c0) - c.c1 * MPoly.V(MU);

    /// <summary>The symbol of box on |det g|^(sig/2) xi^(s/2) e^{ik.b} from the five constants (chain rule): a polynomial in (s, sig, xi, mu).</summary>
    public static MPoly Symbol((Q, Q)[] c)
    {
        var s = MPoly.V(SV); var sg = MPoly.V(GV); var h = Q.F(1, 2); var hs = h * s; var a = h * sg;
        return Lin2(c[0]) * hs * (hs - 1) + Lin2(c[3]) * hs + (Q)2 * (a * Lin2(c[1]) * hs) + a * a * Lin2(c[2]) + a * Lin2(c[4]) - MPoly.V(XV);
    }

    // ---- the regular solution F(xi) = sum_m (2 xi)^m / (m! (m+2)!) and its derivatives: F^(d)(xi) = 2^d sum_j x^j / (j! (j+2+d)!), x = 2 xi
    static BigInteger Fact(int n) { BigInteger r = 1; for (int i = 2; i <= n; i++) r *= i; return r; }
    static Q Term(int d, int j, Q x) => x.Pow(j) / new Q(Fact(j) * Fact(j + 2 + d), 1);
    /// <summary>Rational enclosure of F^(d)(xi) / 2^d: partial sum of J terms, tail bounded by twice the first omitted term (ratio of consecutive terms at most 1/2 from there on).</summary>
    public static (Q lo, Q hi) Enclose(int d, Q xi, int J = 60)
    {
        var x = (Q)2 * xi; var ax = x.Sign < 0 ? -x : x;
        if (ax * (Q)2 > (Q)((J + 1) * (J + 3 + d))) throw new InvalidOperationException("too few terms");
        Q s = Q.Zero; for (int j = 0; j < J; j++) s += Term(d, j, x);
        var t = Term(d, J, ax) * (Q)2; return (s - t, s + t);
    }
    /// <summary>Proof that F^(d) is positive on [xiLow, 0]: the truncation minus its tail bound is positive at 0 and has no root in (2 xiLow, 0].</summary>
    public static bool PositiveOn(int d, Q xiLow, int J, out string detail)
    {
        var xl = (Q)2 * xiLow; var ax = -xl;
        if (ax * (Q)2 > (Q)((J + 1) * (J + 3 + d))) throw new InvalidOperationException("too few terms");
        var delta = Term(d, J, ax) * (Q)2; var co = new Q[J]; for (int j = 0; j < J; j++) co[j] = Q.One / new Q(Fact(j) * Fact(j + 2 + d), 1); co[0] -= delta;
        var ip = new UPoly(co).IntCoeffs(); var sq = ZP.SqfPart(ip); var st = new UPoly.Sturm(ZP.ToU(sq));
        var lo = xl - Q.F(1, 1000); bool endsOk = ZP.SignAt(sq, lo) != 0 && ZP.SignAt(sq, Q.F(1, 1000)) != 0; int roots = endsOk ? st.Count(lo, Q.F(1, 1000)) : -1;
        bool pos0 = co[0].Sign > 0;
        bool small = delta < new Q(1, BigInteger.Pow(10, 50));
        detail = $"derivative order {d}: truncation at {J} terms minus the tail bound (below 1e-50: {small}) is positive at 0: {pos0}; its real roots in ({lo}, 1/1000]: {roots}";
        return pos0 && roots == 0 && small;
    }
}
