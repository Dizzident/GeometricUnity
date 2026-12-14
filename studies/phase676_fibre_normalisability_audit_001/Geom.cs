// Phase676 - the total space Y_n = Aff(n)/O(p,q) in the coordinates gamma = g^-1 = n d n^T, b: the metric
// L[tr(gamma^-1 d gamma)^2 - lam (tr gamma^-1 d gamma)^2] + h gamma^-1(db, db) (L = 1), its first derivatives and its
// Laplace-Beltrami operator at one rational point, all exact. Coordinates: d_1..d_n, n_ij (i < j, row order), b_1..b_n.
using P665;

namespace P676;

public sealed class YPoint
{
    public readonly int Dim, NF, N; public readonly (int i, int j)[] Pairs; public readonly Q[] D; public readonly Q[,] Nm; public readonly Q H;
    public readonly Q[,] Gam, Gi, M0; public readonly Q[] W; public readonly Q[][,] DM0; public readonly Q[][] DW;
    readonly Q[][,] dN, dD;
    /// <summary>Diagnostics only (negative controls): a non-zero value inserts one deliberate error; such a run is never recorded.</summary>
    public static int Mut;

    public static Q[,] Zero(int r, int c) { var m = new Q[r, c]; for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) m[i, j] = Q.Zero; return m; }
    public static Q[,] Unit(int n, int i, int j) { var m = Zero(n, n); m[i, j] = Q.One; return m; }
    public static Q[,] Add(params Q[][,] ms) { int r = ms[0].GetLength(0), c = ms[0].GetLength(1); var s = Zero(r, c); foreach (var m in ms) for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) s[i, j] += m[i, j]; return s; }
    public static Q[,] Diag(Q[] d) { var m = Zero(d.Length, d.Length); for (int i = 0; i < d.Length; i++) m[i, i] = d[i]; return m; }
    public static Q[,] Mul(params Q[][,] ms) { var p = ms[0]; for (int i = 1; i < ms.Length; i++) p = Lin.Mul(p, ms[i]); return p; }
    public static Q TrProd(Q[,] a, Q[,] b) { Q s = Q.Zero; int n = a.GetLength(0); for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) s += a[i, j] * b[j, i]; return s; }
    public static bool Same(Q[,] a, Q[,] b) { for (int i = 0; i < a.GetLength(0); i++) for (int j = 0; j < a.GetLength(1); j++) if (a[i, j] != b[i, j]) return false; return true; }
    public static (int i, int j)[] MakePairs(int n) { var l = new List<(int, int)>(); for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) l.Add((i, j)); return l.ToArray(); }
    public static Q[,] Unipotent(int n, Q[] offDiag) { var p = MakePairs(n); var m = Zero(n, n); for (int i = 0; i < n; i++) m[i, i] = Q.One; for (int k = 0; k < p.Length; k++) m[p[k].i, p[k].j] = offDiag[k]; return m; }

    public YPoint(Q[] d, Q[] offDiag, Q h)
    {
        Dim = d.Length; Pairs = MakePairs(Dim); NF = Dim + Pairs.Length; N = NF + Dim; D = d; H = h; int n = Dim;
        Nm = Unipotent(n, offDiag); var dm = Diag(d); var nT = Lin.Transpose(Nm);
        Gam = Mul(Nm, dm, nT); Gi = Lin.Inverse(Gam);
        dN = new Q[NF][,]; dD = new Q[NF][,];
        for (int a = 0; a < NF; a++) { dN[a] = a < n ? Zero(n, n) : Unit(n, Pairs[a - n].i, Pairs[a - n].j); dD[a] = a < n ? Unit(n, a, a) : Zero(n, n); }
        var g1 = new Q[NF][,]; var P = new Q[NF][,];
        for (int a = 0; a < NF; a++) { g1[a] = Add(Mul(dN[a], dm, nT), Mul(Nm, dD[a], nT), Mul(Nm, dm, Lin.Transpose(dN[a]))); P[a] = Lin.Mul(Gi, g1[a]); }
        var dP = new Q[NF, NF][,];                                               // dP[c, a] = d_c (gamma^-1 d_a gamma)
        for (int c = 0; c < NF; c++) for (int a = 0; a < NF; a++)
        {
            var g2 = Add(Mul(dN[a], dD[c], nT), Mul(dN[a], dm, Lin.Transpose(dN[c])), Mul(dN[c], dD[a], nT), Mul(Nm, dD[a], Lin.Transpose(dN[c])), Mul(dN[c], dm, Lin.Transpose(dN[a])), Mul(Nm, dD[c], Lin.Transpose(dN[a])));
            dP[c, a] = Lin.Sub(Lin.Mul(Gi, g2), Lin.Mul(P[c], P[a]));
        }
        M0 = Zero(N, N); W = new Q[N]; DM0 = new Q[N][,]; DW = new Q[N][];
        for (int a = 0; a < N; a++) W[a] = a < NF ? Lin.Tr(P[a]) : Q.Zero;
        for (int a = 0; a < NF; a++) for (int b = 0; b < NF; b++) M0[a, b] = TrProd(P[a], P[b]);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) M0[NF + i, NF + j] = h * Gi[i, j];
        for (int c = 0; c < N; c++)
        {
            DM0[c] = Zero(N, N); DW[c] = new Q[N]; for (int a = 0; a < N; a++) DW[c][a] = Q.Zero;
            if (c >= NF) continue;
            for (int a = 0; a < NF; a++) { DW[c][a] = Lin.Tr(dP[c, a]); for (int b = 0; b < NF; b++) DM0[c][a, b] = TrProd(dP[c, a], P[b]) + TrProd(P[a], dP[c, b]); }
            var pg = Lin.Mul(P[c], Gi);
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) DM0[c][NF + i, NF + j] = -h * pg[i, j];
        }
    }

    public Q[,] Metric(Q lam) { var m = Zero(N, N); for (int a = 0; a < N; a++) for (int b = 0; b < N; b++) m[a, b] = M0[a, b] - lam * W[a] * W[b]; return m; }

    /// <summary>The metric from the frame formula sum (dd_i/d_i)^2 - lam (sum dd_i/d_i)^2 + 2 sum_{i&lt;j} (d_j/d_i) theta_ij^2 + h sum beta_i^2/d_i, theta = n^-1 dn, beta = n^-1 db.</summary>
    public bool FrameFormulaHolds()
    {
        int n = Dim; var nInv = Lin.Inverse(Nm); var th = new Q[N][,]; var be = new Q[N][]; var l = new Q[N][];
        for (int a = 0; a < N; a++)
        {
            th[a] = a < NF ? Lin.Mul(nInv, dN[a]) : Zero(n, n); be[a] = new Q[n]; l[a] = new Q[n];
            for (int i = 0; i < n; i++) { be[a][i] = a >= NF ? nInv[i, a - NF] : Q.Zero; l[a][i] = a == i ? Q.One / D[i] : Q.Zero; }
        }
        for (int a = 0; a < N; a++)
        {
            Q tr = Q.Zero; for (int i = 0; i < n; i++) tr += l[a][i]; if (tr != W[a]) return false;
            for (int b = 0; b < N; b++)
            {
                Q v = Q.Zero;
                for (int i = 0; i < n; i++) v += l[a][i] * l[b][i] + H * be[a][i] * be[b][i] / D[i];
                foreach (var (i, j) in Pairs) v += (Q)2 * D[j] / D[i] * th[a][i, j] * th[b][i, j];
                if (v != M0[a, b]) return false;
            }
        }
        return true;
    }

    /// <summary>det of the metric in the coordinates (d, n, b) against (1 - n lam) 2^(n(n-1)/2) prod_{i&lt;j} (d_j/d_i) h^n prod d_i^(-3).</summary>
    public bool DeterminantFormulaHolds(Q lam)
    {
        int n = Dim; Q e = Q.One - (Q)n * lam;
        foreach (var (i, j) in Pairs) e *= (Q)2 * D[j] / D[i];
        for (int i = 0; i < n; i++) e *= H / (D[i] * D[i] * D[i]);
        return Lin.Det(Metric(lam)) == e;
    }

    /// <summary>Inverse metric G and the first-order vector V of box f = G^{ab} f_ab + V^b f_b, V^b = d_a G^{ab} + (1/2) G^{ab} d_a log|det|.</summary>
    public (Q[,] G, Q[] V) Laplace(Q lam)
    {
        var G = Lin.Inverse(Metric(lam)); var V = new Q[N]; var L = new Q[N]; for (int b = 0; b < N; b++) { V[b] = Q.Zero; L[b] = Q.Zero; }
        for (int c = 0; c < NF; c++)
        {
            var dM = Zero(N, N); for (int a = 0; a < N; a++) for (int b = 0; b < N; b++) dM[a, b] = DM0[c][a, b] - lam * (DW[c][a] * W[b] + W[a] * DW[c][b]);
            var gd = Lin.Mul(G, dM); L[c] = Lin.Tr(gd);
            for (int b = 0; b < N; b++) { Q s = Q.Zero; for (int q = 0; q < N; q++) s += gd[c, q] * G[q, b]; V[b] -= s; }      // d_c G^{cb} = -(G dM_c G)^{cb}
        }
        if (Mut != 3) for (int b = 0; b < N; b++) { Q s = Q.Zero; for (int a = 0; a < N; a++) s += G[a, b] * L[a]; V[b] += s / (Q)2; }
        return (G, V);
    }

    /// <summary>(box f)/f for f = exp(i (sum kappa_i n_{i,i+1} + k b_n)) prod |d_i|^{c_i}: real and imaginary parts.</summary>
    public (Q re, Q im) Symbol(Q[,] G, Q[] V, Q[] c, Q[] kappa, Q k)
    {
        int n = Dim; var r = new Q[N]; var th = new Q[N]; for (int a = 0; a < N; a++) { r[a] = Q.Zero; th[a] = Q.Zero; }
        for (int i = 0; i < n; i++) r[i] = c[i] / D[i];
        for (int p = 0; p < Pairs.Length; p++) if (Pairs[p].j == Pairs[p].i + 1) th[n + p] = kappa[Pairs[p].i];
        th[NF + n - 1] = k;
        Q re = Q.Zero, im = Q.Zero;
        for (int a = 0; a < N; a++)
        {
            re += V[a] * r[a]; im += V[a] * th[a];
            for (int b = 0; b < N; b++) { re += G[a, b] * (r[a] * r[b] - th[a] * th[b]); im += (Q)2 * G[a, b] * th[a] * r[b]; }
        }
        for (int i = 0; i < n; i++) re -= G[i, i] * c[i] / (D[i] * D[i]);
        return (re, im);
    }

    /// <summary>The chain symbol c.G.c + rho.G.c - (1/2) sum kappa_i^2 d_i/d_{i+1} - (k^2/h) d_n, G = 1 + mu' 1 1^T.</summary>
    public Q ChainSymbol(Q lam, Q[] c, Q[] kappa, Q k)
    {
        int n = Dim; Q mu = lam / (Q.One - (Q)n * lam); Q cc = Q.Zero, c1 = Q.Zero, rc = Q.Zero, r1 = Q.Zero;
        for (int i = 0; i < n; i++) { var rho = new Q(2 * (i + 1) - 2 - n + (Mut == 1 ? 1 : 0), 2); cc += c[i] * c[i]; c1 += c[i]; rc += rho * c[i]; r1 += rho; }
        Q s = cc + mu * c1 * c1 + rc + mu * r1 * c1;
        for (int i = 0; i + 1 < n; i++) s -= kappa[i] * kappa[i] * D[i] / (D[i + 1] * (Q)(Mut == 2 ? 1 : 2));
        return s - k * k * D[n - 1] / H;
    }

    /// <summary>Gamma = [[gamma + b b^T, b], [b^T, 1]] = N D N^T with N = [[n, b], [0, 1]], D = diag(d, 1): the form tr(Gamma^-1 dGamma)^2 and the
    /// trace covector, in the coordinates (d, n, b), compared with this point's fibre-plus-base data (which must have h = 2).</summary>
    public (bool sameForm, bool sameTrace, bool tracelessIdentity, (int Pos, int Neg, int Zero) inertiaBig, (int Pos, int Neg, int Zero) inertiaSmall, bool sameDet) Embedding(Q[] b)
    {
        int n = Dim, m = n + 1; var big = Zero(m, m); for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) big[i, j] = Nm[i, j]; big[i, n] = b[i]; }
        big[n, n] = Q.One; var dd = new Q[m]; for (int i = 0; i < n; i++) dd[i] = D[i]; dd[n] = Q.One; var dm = Diag(dd); var bT = Lin.Transpose(big);
        var Ga = Mul(big, dm, bT); var GaI = Lin.Inverse(Ga); var Qa = new Q[N][,];
        for (int a = 0; a < N; a++)
        {
            var dn = a < n ? Zero(m, m) : a < NF ? Unit(m, Pairs[a - n].i, Pairs[a - n].j) : Unit(m, a - NF, n);
            var d1 = a < n ? Unit(m, a, a) : Zero(m, m);
            Qa[a] = Lin.Mul(GaI, Add(Mul(dn, dm, bT), Mul(big, d1, bT), Mul(big, dm, Lin.Transpose(dn))));
        }
        bool sameForm = true, sameTrace = true, traceless = true; var inv = new Q(1, m);
        for (int a = 0; a < N; a++)
        {
            var ta = Lin.Tr(Qa[a]); if (ta != W[a]) sameTrace = false;
            for (int c = 0; c < N; c++)
            {
                var f = TrProd(Qa[a], Qa[c]); if (f != M0[a, c]) sameForm = false;
                var tc = Lin.Tr(Qa[c]); var A0 = (Q[,])Qa[a].Clone(); var C0 = (Q[,])Qa[c].Clone(); for (int i = 0; i < m; i++) { A0[i, i] -= ta * inv; C0[i, i] -= tc * inv; }
                if (TrProd(A0, C0) != f - inv * ta * tc) traceless = false;
            }
        }
        return (sameForm, sameTrace, traceless, Lin.Inertia(Ga), Lin.Inertia(Gam), Lin.Det(Ga) == Lin.Det(Gam));
    }
}

public static class Rnd
{
    /// <summary>Deterministic small rationals.</summary>
    public sealed class Gen
    {
        ulong _s; public Gen(ulong seed) { _s = seed; }
        public int Next(int lo, int hi) { _s = _s * 6364136223846793005UL + 1442695040888963407UL; return lo + (int)((_s >> 33) % (ulong)(hi - lo + 1)); }
        public Q Pos() => new Q(Next(1, 9), Next(1, 9));
        public Q Any() => new Q(Next(-9, 9), Next(1, 5));
        public Q NonZero() { var q = Any(); return q.IsZero ? Q.One : q; }
    }
}
