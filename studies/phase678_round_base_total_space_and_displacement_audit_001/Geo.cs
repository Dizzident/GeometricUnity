// Phase678 - exact 2-jets in fourteen coordinates and the curvature of the tautological metric
//     g_tot = g(dx,dx) + L G_lam(Dg, Dg),   G_lam(h,k) = tr(g^-1 h g^-1 k) - lam tr(g^-1 h) tr(g^-1 k),
//     (Dg)_mn = dg_mn - (Gam^r_sm g_rn + Gam^r_sn g_mr) dx^s,   Gam = Levi-Civita connection of the FIXED section,
// at the point (x = 0, g = diag(d_1..d_4)) over a base of constant curvature K, generic over the coefficient ring.
// Charts (the connection is odd in x, so its 1-jet is its 2-jet):
//   chart 1 (conformally flat, section = eta/(1 + K x.x/4)^2):  Gam^r_sm = -(K/2)(d^r_s x_m + d^r_m x_s - eta_sm x^r)
//   chart 2 (embedding coordinates, section = eta + K x x^T/(1 - K x.x)):  Gam^r_sm = K x^r eta_sm
// Coordinates: x^0..x^3, then y_ij (i <= j) with g = diag(d) + y.
using P665;

namespace P678;

public sealed class Jet<T> where T : IR<T>
{
    public const int NV = 14, NM = 120;
    public static readonly int[,] QI = MakeQI();
    static int[,] MakeQI() { var q = new int[NV, NV]; int k = 1 + NV; for (int i = 0; i < NV; i++) for (int j = i; j < NV; j++) { q[i, j] = k; q[j, i] = k; k++; } return q; }
    public readonly T[] C = new T[NM];
    public static T One => T.Of(Q.One);
    public static Jet<T> Const(T c) { var r = new Jet<T>(); r.C[0] = c; return r; }
    public static Jet<T> Var(int i) { var r = new Jet<T>(); r.C[1 + i] = One; return r; }
    public static Jet<T> operator +(Jet<T> a, Jet<T> b) { var r = new Jet<T>(); for (int i = 0; i < NM; i++) r.C[i] = a.C[i].IsZero ? b.C[i] : b.C[i].IsZero ? a.C[i] : a.C[i] + b.C[i]; return r; }
    public static Jet<T> operator -(Jet<T> a, Jet<T> b) { var r = new Jet<T>(); for (int i = 0; i < NM; i++) r.C[i] = b.C[i].IsZero ? a.C[i] : a.C[i] - b.C[i]; return r; }
    public static Jet<T> operator -(Jet<T> a) { var r = new Jet<T>(); for (int i = 0; i < NM; i++) if (!a.C[i].IsZero) r.C[i] = -a.C[i]; return r; }
    public Jet<T> Scale(T c) { var r = new Jet<T>(); if (c.IsZero) return r; for (int i = 0; i < NM; i++) if (!C[i].IsZero) r.C[i] = c * C[i]; return r; }
    /// <summary>Product truncated at total degree two.</summary>
    public static Jet<T> operator *(Jet<T> a, Jet<T> b)
    {
        var r = new Jet<T>(); T a0 = a.C[0], b0 = b.C[0];
        if (!a0.IsZero) for (int i = 0; i < NM; i++) if (!b.C[i].IsZero) r.C[i] = a0 * b.C[i];
        if (!b0.IsZero) for (int i = 1; i < NM; i++) if (!a.C[i].IsZero) r.C[i] = r.C[i].IsZero ? a.C[i] * b0 : r.C[i] + a.C[i] * b0;
        for (int i = 0; i < NV; i++)
        {
            var ai = a.C[1 + i]; if (ai.IsZero) continue;
            for (int j = 0; j < NV; j++) { var bj = b.C[1 + j]; if (bj.IsZero) continue; int q = QI[i, j]; var p = ai * bj; r.C[q] = r.C[q].IsZero ? p : r.C[q] + p; }
        }
        return r;
    }
    public T Value => C[0];
    public T D1(int i) => C[1 + i];
    public T D2(int i, int j) => i == j ? C[QI[i, j]] + C[QI[i, j]] : C[QI[i, j]];
    public bool IsZeroJet { get { foreach (var c in C) if (!c.IsZero) return false; return true; } }
}

/// <summary>Parameters of one computation: the fibre point diag(d), the base curvature K, the fibre scale L, the fibre parameter lam, W = 1/(4 lam - 1).</summary>
public sealed class Par<T> where T : IR<T>
{
    public readonly T[] D, Dinv; public readonly T K, L, Linv, Lam, W; public readonly int[] Eta; public readonly int Chart; public readonly int Mutate;
    public Par(T[] d, T[] dinv, T k, T l, T linv, T lam, T w, int[] eta, int chart, int mutate = 0) { D = d; Dinv = dinv; K = k; L = l; Linv = linv; Lam = lam; W = w; Eta = eta; Chart = chart; Mutate = mutate; }
}

public sealed class Geo<T> where T : IR<T>
{
    public const int n = 4, N = 14;
    public static readonly (int i, int j)[] Pairs = MakePairs();
    static (int, int)[] MakePairs() { var l = new List<(int, int)>(); for (int i = 0; i < n; i++) for (int j = i; j < n; j++) l.Add((i, j)); return l.ToArray(); }
    public static int PairIndex(int i, int j) { if (i > j) (i, j) = (j, i); return Array.IndexOf(Pairs, (i, j)); }
    static T Q_(long a, long b = 1) => T.Of(Q.F(a, b));
    static readonly T One = T.Of(Q.One);

    public readonly Par<T> Par;
    public readonly Jet<T>[] X = new Jet<T>[n];
    public readonly Jet<T>[,] G = new Jet<T>[n, n], Ginv = new Jet<T>[n, n];
    public readonly Jet<T>[,] Gt = new Jet<T>[N, N];
    public readonly T[,] G0 = new T[N, N], Gi = new T[N, N];
    public readonly T[,,] Gu = new T[N, N, N];
    public readonly T[,,,] Riem = new T[N, N, N, N];
    public readonly T[,] Ric = new T[N, N], RicUp = new T[N, N];
    public T Scal = default!;
    public bool InverseVerified, RiemannSymmetriesVerified;
    // orthogonal frame: 4 horizontal, 6 off-diagonal fibre directions, 3 traceless diagonal, 1 trace
    public readonly T[,] Frame = new T[N, N];
    public readonly T[] Gram = new T[N], GramInv = new T[N];
    public bool FrameOrthogonal;
    public T[,,,]? Rl;                     // R_abcd in the orthogonal frame
    public readonly T[,] RicFrame = new T[N, N];

    static Jet<T>[,] MMul(Jet<T>[,] a, Jet<T>[,] b)
    {
        var r = new Jet<T>[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { var s = new Jet<T>(); for (int k = 0; k < n; k++) s += a[i, k] * b[k, j]; r[i, j] = s; }
        return r;
    }
    static Jet<T> Tr(Jet<T>[,] a) { var s = new Jet<T>(); for (int i = 0; i < n; i++) s += a[i, i]; return s; }
    static Jet<T> TrProd(Jet<T>[,] a, Jet<T>[,] b) { var s = new Jet<T>(); for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) s += a[i, k] * b[k, i]; return s; }

    /// <summary>The connection coefficient Gam^r_{sg m} of the section as a jet (linear in x).</summary>
    public Jet<T> Gam(int r, int sg, int m)
    {
        var p = Par; var z = new Jet<T>();
        if (p.Chart == 1)
        {
            if (r == sg) z += X[m].Scale(Q_(p.Eta[m]));
            if (r == m) z += X[sg].Scale(Q_(p.Eta[sg]));
            if (sg == m) z -= X[r].Scale(Q_(p.Eta[sg]));
            return z.Scale((p.Mutate == 1 ? Q_(-1, 3) : Q_(-1, 2)) * p.K);
        }
        return sg == m ? X[r].Scale(Q_(p.Eta[sg]) * p.K) : z;
    }

    public Geo(Par<T> par, bool withFrameRiemann)
    {
        Par = par; var p = par;
        for (int i = 0; i < n; i++) X[i] = Jet<T>.Var(i);
        var y = new Jet<T>[n, n];
        for (int k = 0; k < Pairs.Length; k++) { var (i, j) = Pairs[k]; y[i, j] = Jet<T>.Var(n + k); y[j, i] = y[i, j]; }
        var a = new Jet<T>[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { G[i, j] = i == j ? Jet<T>.Const(p.D[i]) + y[i, j] : y[i, j]; a[i, j] = y[i, j].Scale(p.Dinv[i]); }
        var a2 = MMul(a, a);
        // g^-1 = (1 - a + a^2) g0^-1 to second order, a = g0^-1 y
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) Ginv[i, j] = ((i == j ? Jet<T>.Const(One) : new Jet<T>()) - a[i, j] + a2[i, j]).Scale(p.Dinv[j]);
        // M_A = g^-1 (Dg)_A
        var M = new Jet<T>[N][,];
        for (int sg = 0; sg < n; sg++)
        {
            var Gg = new Jet<T>[n, n];
            for (int m = 0; m < n; m++) for (int nn = 0; nn < n; nn++) { var s = new Jet<T>(); for (int r = 0; r < n; r++) s += Gam(r, sg, m) * G[r, nn]; Gg[m, nn] = s; }
            var Dm = new Jet<T>[n, n];
            for (int m = 0; m < n; m++) for (int nn = 0; nn < n; nn++) Dm[m, nn] = -(Gg[m, nn] + Gg[nn, m]);
            M[sg] = MMul(Ginv, Dm);
        }
        for (int k = 0; k < Pairs.Length; k++)
        {
            var (i, j) = Pairs[k]; var E = new Jet<T>[n, n];
            for (int u = 0; u < n; u++) for (int v = 0; v < n; v++) E[u, v] = (u == i && v == j) || (u == j && v == i) ? Jet<T>.Const(One) : new Jet<T>();
            M[n + k] = MMul(Ginv, E);
        }
        var trM = M.Select(Tr).ToArray();
        for (int A = 0; A < N; A++)
            for (int B = A; B < N; B++)
            {
                var v = TrProd(M[A], M[B]); if (p.Mutate != 2) v -= (trM[A] * trM[B]).Scale(p.Lam);
                v = v.Scale(p.L); if (A < n && B < n) v += G[A, B];
                Gt[A, B] = v; Gt[B, A] = v;
            }
        Curvature();
        BuildFrame();
        if (withFrameRiemann) FrameRiemann();
    }

    void Curvature()
    {
        var p = Par; T half = Q_(1, 2);
        var d1 = new T[N, N, N]; var d2 = new T[N, N, N, N];
        for (int A = 0; A < N; A++) for (int B = 0; B < N; B++)
            {
                var j = Gt[A, B]; G0[A, B] = j.Value;
                for (int C = 0; C < N; C++) { d1[A, B, C] = j.D1(C); for (int D = 0; D < N; D++) d2[A, B, C, D] = j.D2(C, D); }
            }
        // inverse metric at the point, in closed form, then verified by multiplication
        T lamW = p.Lam * p.W;
        for (int i = 0; i < n; i++) Gi[i, i] = p.Dinv[i];
        for (int k = 0; k < Pairs.Length; k++)
            for (int k2 = 0; k2 < Pairs.Length; k2++)
            {
                var (i, j) = Pairs[k]; var (i2, j2) = Pairs[k2];
                if (i != j) { if (k == k2) Gi[n + k, n + k] = half * p.D[i] * p.D[j] * p.Linv; }
                else if (i2 == j2) Gi[n + k, n + k2] = p.D[i] * p.D[i2] * ((i == i2 ? One : default(T)!) - lamW) * p.Linv;
            }
        InverseVerified = true;
        for (int A = 0; A < N; A++) for (int B = 0; B < N; B++)
            {
                T s = default!; for (int C = 0; C < N; C++) if (!G0[A, C].IsZero && !Gi[C, B].IsZero) s += G0[A, C] * Gi[C, B];
                if (!(s - (A == B ? One : default(T)!)).IsZero) InverseVerified = false;
            }
        var giNz = new List<(int A, int D)>(); for (int A = 0; A < N; A++) for (int D = 0; D < N; D++) if (!Gi[A, D].IsZero) giNz.Add((A, D));
        // Gl[D,B,C] = Gamma_{D,BC} = (d_B g_DC + d_C g_DB - d_D g_BC)/2, with d1[A,B,C] = d_C g_AB
        var Gl = new T[N, N, N]; var dGl = new T[N, N, N, N];
        for (int D = 0; D < N; D++) for (int B = 0; B < N; B++) for (int C = B; C < N; C++)
                {
                    var v = half * (d1[D, C, B] + d1[D, B, C] - d1[B, C, D]); Gl[D, B, C] = v; Gl[D, C, B] = v;
                    for (int E = 0; E < N; E++) { var w = half * (d2[D, C, B, E] + d2[D, B, C, E] - d2[B, C, D, E]); dGl[D, B, C, E] = w; dGl[D, C, B, E] = w; }
                }
        foreach (var (A, D) in giNz) for (int B = 0; B < N; B++) for (int C = 0; C < N; C++) if (!Gl[D, B, C].IsZero) Gu[A, B, C] += Gi[A, D] * Gl[D, B, C];
        // d_E Gamma^A_BC = gi[A,D] dGl[D,B,C,E] - gi[A,P] (d_E g_PQ) Gamma^Q_BC
        var dGu = new T[N, N, N, N];
        foreach (var (A, D) in giNz) for (int B = 0; B < N; B++) for (int C = 0; C < N; C++) for (int E = 0; E < N; E++) if (!dGl[D, B, C, E].IsZero) dGu[A, B, C, E] += Gi[A, D] * dGl[D, B, C, E];
        var H = new T[N, N, N];
        foreach (var (A, Pp) in giNz) for (int Qq = 0; Qq < N; Qq++) for (int E = 0; E < N; E++) if (!d1[Pp, Qq, E].IsZero) H[A, Qq, E] += Gi[A, Pp] * d1[Pp, Qq, E];
        for (int A = 0; A < N; A++) for (int Qq = 0; Qq < N; Qq++) for (int E = 0; E < N; E++)
                {
                    var h = H[A, Qq, E]; if (h.IsZero) continue;
                    for (int B = 0; B < N; B++) for (int C = 0; C < N; C++) if (!Gu[Qq, B, C].IsZero) dGu[A, B, C, E] -= h * Gu[Qq, B, C];
                }
        // Riem^A_{BCD} = d_C Gam^A_DB - d_D Gam^A_CB + Gam^A_CE Gam^E_DB - Gam^A_DE Gam^E_CB
        for (int A = 0; A < N; A++) for (int B = 0; B < N; B++) for (int C = 0; C < N; C++) for (int D = C + 1; D < N; D++)
                    {
                        T v = dGu[A, D, B, C] - dGu[A, C, B, D];
                        for (int E = 0; E < N; E++)
                        {
                            if (!Gu[A, C, E].IsZero && !Gu[E, D, B].IsZero) v += Gu[A, C, E] * Gu[E, D, B];
                            if (!Gu[A, D, E].IsZero && !Gu[E, C, B].IsZero) v -= Gu[A, D, E] * Gu[E, C, B];
                        }
                        Riem[A, B, C, D] = v; Riem[A, B, D, C] = -v;
                    }
        for (int B = 0; B < N; B++) for (int D = 0; D < N; D++) { T s = default!; for (int A = 0; A < N; A++) s += Riem[A, B, A, D]; Ric[B, D] = s; }
        Scal = default!;
        for (int A = 0; A < N; A++) for (int B = 0; B < N; B++) { T s = default!; for (int C = 0; C < N; C++) if (!Gi[A, C].IsZero) s += Gi[A, C] * Ric[C, B]; RicUp[A, B] = s; if (A == B) Scal += s; }
    }

    static readonly int[][] DiagPatterns = { new[] { 1, -1, 0, 0 }, new[] { 1, 1, -2, 0 }, new[] { 1, 1, 1, -3 }, new[] { 1, 1, 1, 1 } };
    void BuildFrame()
    {
        var p = Par; int col = 0;
        for (int i = 0; i < n; i++) Frame[i, col++] = One;
        for (int k = 0; k < Pairs.Length; k++) if (Pairs[k].i != Pairs[k].j) Frame[n + k, col++] = One;
        foreach (var c in DiagPatterns) { for (int i = 0; i < n; i++) if (c[i] != 0) Frame[n + PairIndex(i, i), col] = Q_(c[i]) * p.D[i]; col++; }
        FrameOrthogonal = true;
        for (int a = 0; a < N; a++) for (int b = a; b < N; b++)
            {
                T s = default!;
                for (int A = 0; A < N; A++) { if (Frame[A, a].IsZero) continue; for (int B = 0; B < N; B++) if (!Frame[B, b].IsZero && !G0[A, B].IsZero) s += Frame[A, a] * G0[A, B] * Frame[B, b]; }
                if (a == b) Gram[a] = s; else if (!s.IsZero) FrameOrthogonal = false;
            }
        // inverse Gram in closed form, verified
        int q = 0;
        for (int i = 0; i < n; i++) GramInv[q++] = p.Dinv[i];
        for (int k = 0; k < Pairs.Length; k++) if (Pairs[k].i != Pairs[k].j) GramInv[q++] = Q_(1, 2) * p.D[Pairs[k].i] * p.D[Pairs[k].j] * p.Linv;
        GramInv[q++] = Q_(1, 2) * p.Linv; GramInv[q++] = Q_(1, 6) * p.Linv; GramInv[q++] = Q_(1, 12) * p.Linv; GramInv[q++] = Q_(-1, 4) * p.W * p.Linv;
        for (int a = 0; a < N; a++) if (!(Gram[a] * GramInv[a] - One).IsZero) FrameOrthogonal = false;
    }

    void FrameRiemann()
    {
        var R = new T[N, N, N, N];
        for (int A = 0; A < N; A++) for (int E = 0; E < N; E++)
            {
                var g = G0[A, E]; if (g.IsZero) continue;
                for (int B = 0; B < N; B++) for (int C = 0; C < N; C++) for (int D = 0; D < N; D++) if (!Riem[E, B, C, D].IsZero) R[A, B, C, D] += g * Riem[E, B, C, D];
            }
        for (int ax = 0; ax < 4; ax++)
        {
            var S = new T[N, N, N, N]; var idx = new int[4];
            for (idx[0] = 0; idx[0] < N; idx[0]++) for (idx[1] = 0; idx[1] < N; idx[1]++) for (idx[2] = 0; idx[2] < N; idx[2]++) for (idx[3] = 0; idx[3] < N; idx[3]++)
                        {
                            var v = R[idx[0], idx[1], idx[2], idx[3]]; if (v.IsZero) continue;
                            int A = idx[ax];
                            for (int a = 0; a < N; a++)
                            {
                                var f = Frame[A, a]; if (f.IsZero) continue;
                                var t = f * v;
                                switch (ax)
                                {
                                    case 0: S[a, idx[1], idx[2], idx[3]] += t; break;
                                    case 1: S[idx[0], a, idx[2], idx[3]] += t; break;
                                    case 2: S[idx[0], idx[1], a, idx[3]] += t; break;
                                    default: S[idx[0], idx[1], idx[2], a] += t; break;
                                }
                            }
                        }
            R = S;
        }
        Rl = R;
        RiemannSymmetriesVerified = true;
        for (int a = 0; a < N; a++) for (int b = 0; b < N; b++) for (int c = 0; c < N; c++) for (int d = 0; d < N; d++)
                    {
                        if (!(R[a, b, c, d] + R[b, a, c, d]).IsZero || !(R[a, b, c, d] - R[c, d, a, b]).IsZero) RiemannSymmetriesVerified = false;
                        if (b < c && c < d && !(R[a, b, c, d] + R[a, c, d, b] + R[a, d, b, c]).IsZero) RiemannSymmetriesVerified = false;
                    }
        for (int b = 0; b < N; b++) for (int d = 0; d < N; d++) { T s = default!; for (int a = 0; a < N; a++) if (!R[a, b, a, d].IsZero) s += GramInv[a] * R[a, b, a, d]; RicFrame[b, d] = s; }
    }

    /// <summary>Laplace-Beltrami operator of g_tot applied to a 2-jet, evaluated at the point.</summary>
    public T Laplace(Jet<T> psi)
    {
        T t = default!;
        for (int A = 0; A < N; A++) for (int B = 0; B < N; B++)
            {
                var g = Gi[A, B]; if (g.IsZero) continue;
                T inner = psi.D2(A, B);
                for (int C = 0; C < N; C++) if (!Gu[C, A, B].IsZero && !psi.D1(C).IsZero) inner -= Gu[C, A, B] * psi.D1(C);
                if (!inner.IsZero) t += g * inner;
            }
        return t;
    }

    public Jet<T> Det4(Jet<T>[,] m)
    {
        var tot = new Jet<T>(); var perm = new int[4];
        for (perm[0] = 0; perm[0] < 4; perm[0]++) for (perm[1] = 0; perm[1] < 4; perm[1]++) for (perm[2] = 0; perm[2] < 4; perm[2]++) for (perm[3] = 0; perm[3] < 4; perm[3]++)
                    {
                        if (perm.Distinct().Count() != 4) continue;
                        int sg = 1; for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) if (perm[i] > perm[j]) sg = -sg;
                        var t = m[0, perm[0]]; for (int i = 1; i < 4; i++) t *= m[i, perm[i]];
                        tot = sg > 0 ? tot + t : tot - t;
                    }
        return tot;
    }
}
