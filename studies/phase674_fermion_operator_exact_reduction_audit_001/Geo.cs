// Phase674 - exact geometry of Y = Aff(4)/O(1,3) at fibre parameter 1/2 in ONE rational orthonormal frame, integer
// gamma matrices of signature (7,7), the fermionic operator of phase673 ("eq. 9.18 read literally") WITH the
// Levi-Civita connection, and the operators on values of the reduction along a ray p = omega theta^r.
// Frame (slot k carries one vector of square +1 and one of square -1):
//   0: e0, e1    1: u1, v1 from (s12, s02)    2: u2, v2 from (s13, s03)    3: u3, v3 from (d0, s01)
//   4: f1, e2    5: f2, e3                    6: f3, I/4
//   s_ij = S_ij/2, d_k = D_k/2, (u, v) = ((3a + b)/4, (a + 3b)/4), f1 = d1/3 + d2/6, f2 = s23/2 - d1/6 + d2/6,
//   f3 = s23/2 + d1/6 - d2/6. This is the frame of the exploration (a convention); everything else is recomputed.
// Values V = zeta (14 x 128, lower form index) + nu (128); index = b * 128 + alpha, nu block b = 14.
using System.Numerics;
using P665;
using P666;

namespace P674;

/// <summary>Signed permutation matrix on the 128 spinor components: (M psi)[row] = S[row] psi[P[row]].</summary>
public sealed class Mon
{
    public readonly int[] P; public readonly int[] S;
    public Mon(int[] p, int[] s) { P = p; S = s; }
    public static Mon Id() => new(Enumerable.Range(0, 128).ToArray(), Enumerable.Repeat(1, 128).ToArray());
    public static Mon operator *(Mon a, Mon b) { var p = new int[128]; var s = new int[128]; for (int i = 0; i < 128; i++) { p[i] = b.P[a.P[i]]; s[i] = a.S[i] * b.S[a.P[i]]; } return new(p, s); }
    public Mon Scaled(int c) => new(P, S.Select(x => x * c).ToArray());
    public Mon T() { var p = new int[128]; var s = new int[128]; for (int i = 0; i < 128; i++) { p[P[i]] = i; s[P[i]] = S[i]; } return new(p, s); }
    public bool Same(Mon o) => P.SequenceEqual(o.P) && S.SequenceEqual(o.S);
    public bool IsScalar(int c) { for (int i = 0; i < 128; i++) if (P[i] != i || S[i] != c) return false; return true; }
    public bool IsDiagonal => P.Select((x, i) => x == i).All(x => x);
}

public sealed class Geo
{
    public const int NM = 14, NS = 128, NV = 15 * NS;
    public static readonly int[] EtaF = { 1, -1, 1, -1, 1, -1, 1, -1, 1, -1, 1, -1, 1, -1 };
    public static readonly int[] Eta4 = { 1, -1, -1, -1 };
    public static readonly int[] Five = { 0, 1, 9, 11, 13 }, Nine = { 2, 3, 4, 5, 6, 7, 8, 10, 12 }, FrE = { 0, 1, 9, 11 };
    public static readonly (int i, int j)[] KPairs = { (0, 1), (0, 2), (0, 3), (1, 2), (1, 3), (2, 3) };
    public readonly Q[][,] F = new Q[20][,];
    public readonly Q[,,] C = new Q[20, 20, 20];
    public readonly Q[][,] Lam = new Q[NM][,], K = new Q[6][,];
    public readonly bool GramOk = true, DecompositionOk = true, MetricCompatible = true, TorsionFree = true, Reductive = true;
    public readonly Mon[] G = new Mon[NM], Up = new Mon[NM]; public readonly Mon Om;
    public readonly bool CliffordOk = true;
    readonly Dictionary<(int, int), Q[,]> _r = new();

    static Q[,] Z5() { var a = new Q[5, 5]; for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) a[i, j] = Q.Zero; return a; }
    static Q[,] Comb(params (Q c, Q[,] m)[] t) { var a = Z5(); foreach (var (c, m) in t) for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) a[i, j] += c * m[i, j]; return a; }
    /// <summary>The invariant bilinear form on m: eta(b, b') + 4 (tr(S S') - (1/2) tr S tr S').</summary>
    public static Q Form(Q[,] x, Q[,] y)
    {
        Q s = Q.Zero, tx = Q.Zero, ty = Q.Zero, tt = Q.Zero;
        for (int i = 0; i < 4; i++) { s += (Q)Eta4[i] * x[i, 4] * y[i, 4]; tx += x[i, i]; ty += y[i, i]; for (int j = 0; j < 4; j++) tt += x[i, j] * y[j, i]; }
        return s + (Q)4 * (tt - Q.F(1, 2) * tx * ty);
    }
    public Q[] Coords(Q[,] x)
    {
        var sp = Z5(); var kp = new Q[4, 4];
        for (int i = 0; i < 4; i++) { sp[i, 4] = x[i, 4]; for (int j = 0; j < 4; j++) { var t = (Q)(Eta4[i] * Eta4[j]) * x[j, i]; sp[i, j] = (x[i, j] + t) * Q.F(1, 2); kp[i, j] = (x[i, j] - t) * Q.F(1, 2); } }
        var c = new Q[20]; for (int a = 0; a < NM; a++) c[a] = (Q)EtaF[a] * Form(sp, F[a]);
        for (int k = 0; k < 6; k++) c[14 + k] = kp[KPairs[k].i, KPairs[k].j];
        return c;
    }
    public int KIdx(int i, int j) => Array.IndexOf(KPairs, (Math.Min(i, j), Math.Max(i, j)));

    public Geo()
    {
        // standard generators
        Q[,] E(int i) { var a = Z5(); a[i, 4] = 1; return a; }
        Q[,] S(int i, int j) { var a = Z5(); a[i, j] = 1; a[j, i] = Eta4[i] * Eta4[j]; return a; }
        Q[,] Dg(params int[] d) { var a = Z5(); for (int i = 0; i < 4; i++) a[i, i] = d[i]; return a; }
        Q h = Q.F(1, 2);
        Q[,] s(int i, int j) => Comb((h, S(i, j)));
        var d0 = Comb((h, Dg(1, -1, 0, 0))); var d1 = Comb((h, Dg(1, 1, -2, 0))); var d2 = Comb((h, Dg(1, 1, 1, -3)));
        (Q[,], Q[,]) Pair(Q[,] u, Q[,] v) => (Comb((Q.F(3, 4), u), (Q.F(1, 4), v)), Comb((Q.F(1, 4), u), (Q.F(3, 4), v)));
        var (u1, v1) = Pair(s(1, 2), s(0, 2)); var (u2, v2) = Pair(s(1, 3), s(0, 3)); var (u3, v3) = Pair(d0, s(0, 1));
        var x = s(2, 3);
        var f1 = Comb((Q.F(1, 3), d1), (Q.F(1, 6), d2)); var f2 = Comb((h, x), (Q.F(-1, 6), d1), (Q.F(1, 6), d2)); var f3 = Comb((h, x), (Q.F(1, 6), d1), (Q.F(-1, 6), d2));
        var fr = new[] { E(0), E(1), u1, v1, u2, v2, u3, v3, f1, E(2), f2, E(3), f3, Comb((Q.F(1, 4), Dg(1, 1, 1, 1))) };
        for (int a = 0; a < NM; a++) F[a] = fr[a];
        for (int k = 0; k < 6; k++) { var a = Z5(); var (i, j) = KPairs[k]; a[i, j] = 1; a[j, i] = -Eta4[i] * Eta4[j]; F[14 + k] = a; }
        for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++) if (Form(F[a], F[b]) != (Q)(a == b ? EtaF[a] : 0)) GramOk = false;
        for (int a = 0; a < 20; a++) for (int b = 0; b < 20; b++)
            {
                var d = Z5(); for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) { Q t = Q.Zero; for (int k = 0; k < 5; k++) t += F[a][i, k] * F[b][k, j] - F[b][i, k] * F[a][k, j]; d[i, j] = t; }
                var c = Coords(d); var back = Comb(c.Select((cc, k) => (cc, F[k])).ToArray());
                for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) if (back[i, j] != d[i, j]) DecompositionOk = false;
                for (int k = 0; k < 20; k++) C[a, b, k] = c[k];
            }
        for (int a = 0; a < NM; a++)
        {
            Lam[a] = new Q[NM, NM];
            for (int c = 0; c < NM; c++) for (int b = 0; b < NM; b++) Lam[a][c, b] = h * C[a, b, c] + h * (C[c, a, b] * (Q)EtaF[b] + C[c, b, a] * (Q)EtaF[a]) / (Q)EtaF[c];
        }
        for (int k = 0; k < 6; k++) { K[k] = new Q[NM, NM]; for (int c = 0; c < NM; c++) for (int b = 0; b < NM; b++) K[k][c, b] = C[14 + k, b, c]; }
        foreach (var A in K.Concat(Lam)) for (int c = 0; c < NM; c++) for (int b = 0; b < NM; b++) if (!((Q)EtaF[c] * A[c, b] + (Q)EtaF[b] * A[b, c]).IsZero) MetricCompatible = false;
        for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++) if (Lam[a][c, b] - Lam[b][c, a] != C[a, b, c]) TorsionFree = false;
        for (int k = 14; k < 20; k++) for (int b = 0; b < NM; b++) for (int c = 14; c < 20; c++) if (!C[k, b, c].IsZero) Reductive = false;

        // gamma matrices: slot k sits on bit 6 - k; even index: flip (square +1); odd index: flip with sign (square -1)
        for (int k = 0; k < 7; k++)
            for (int ty = 0; ty < 2; ty++)
            {
                var p = new int[128]; var sg = new int[128]; int bit = 6 - k;
                for (int al = 0; al < 128; al++)
                {
                    int str = 1; for (int kk = 0; kk < k; kk++) if (((al >> (6 - kk)) & 1) == 1) str = -str;
                    p[al] = al ^ (1 << bit); sg[al] = str * (ty == 0 ? 1 : (((al >> bit) & 1) == 0 ? 1 : -1));
                }
                G[2 * k + ty] = new Mon(p, sg);
            }
        for (int a = 0; a < NM; a++) Up[a] = G[a].Scaled(EtaF[a]);
        for (int a = 0; a < NM; a++) for (int b = a; b < NM; b++)
            {
                var ab = G[a] * G[b]; var ba = G[b] * G[a];
                if (a == b) { if (!ab.IsScalar(EtaF[a])) CliffordOk = false; } else if (!ab.Same(ba.Scaled(-1))) CliffordOk = false;
            }
        Om = Mon.Id(); for (int a = 0; a < NM; a++) Om = Om * G[a];
        if (!(Om * Om).IsScalar(1) || !Om.IsDiagonal) CliffordOk = false;
        for (int a = 0; a < NM; a++) if (!(Om * G[a]).Same((G[a] * Om).Scaled(-1))) CliffordOk = false;
    }

    public Q[,] Rmat(int a, int b)
    {
        if (_r.TryGetValue((a, b), out var m)) return m;
        m = new Q[NM, NM];
        for (int i = 0; i < NM; i++) for (int j = 0; j < NM; j++)
            {
                Q t = Q.Zero; for (int k = 0; k < NM; k++) t += Lam[a][i, k] * Lam[b][k, j] - Lam[b][i, k] * Lam[a][k, j];
                for (int c = 0; c < NM; c++) if (!C[a, b, c].IsZero) t -= C[a, b, c] * Lam[c][i, j];
                for (int k = 0; k < 6; k++) if (!C[a, b, 14 + k].IsZero) t -= C[a, b, 14 + k] * K[k][i, j];
                m[i, j] = t;
            }
        lock (_r) _r[(a, b)] = m; return m;
    }
    public Q[,] Ricci() { var r = new Q[NM, NM]; for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++) { Q t = Q.Zero; for (int a = 0; a < NM; a++) t += Rmat(a, b)[a, c]; r[b, c] = t; } return r; }

    // ---- spinor matrices as dense 128 x 128 integer arrays
    public static void AddMon(long[] d, Mon m, long c) { if (c == 0) return; for (int i = 0; i < 128; i++) d[i * 128 + m.P[i]] += c * m.S[i]; }
    /// <summary>den * s(A) with s(A) = (1/4) sum A^c_d gamma_c gamma^d, for A[c, d] in so(eta).</summary>
    public long[] SpinOf(Q[,] A, out long den)
    {
        BigInteger l = 1; foreach (var q in A) l = Mp.Lm(l, q.D); long ll = (long)l; var d = new long[128 * 128];
        for (int c = 0; c < NM; c++) for (int e = 0; e < NM; e++) if (c != e && !A[c, e].IsZero) AddMon(d, G[c] * Up[e], (long)(A[c, e].N * (ll / A[c, e].D)));
        den = 4 * ll; return d;
    }

    // ---- operators on V
    public static void AddBlockMon(long[] D, int rb, int cb, Mon m, long c) { if (c == 0) return; for (int i = 0; i < 128; i++) D[(long)(rb * 128 + i) * NV + cb * 128 + m.P[i]] += c * m.S[i]; }
    public static void AddBlockDense(long[] D, int rb, int cb, long[] d, long c) { if (c == 0) return; for (int i = 0; i < 128; i++) for (int j = 0; j < 128; j++) { long v = d[i * 128 + j]; if (v != 0) D[(long)(rb * 128 + i) * NV + cb * 128 + j] += c * v; } }

    /// <summary>sigma(theta^a): E_j = sum over a, b distinct from j and each other of gamma_j gamma^a gamma^b P_a zeta_b + P_j nu; E_nu = P^a zeta_a.</summary>
    public SpM Sigma(int a)
    {
        var D = new long[(long)NV * NV];
        for (int j = 0; j < NM; j++) for (int b = 0; b < NM; b++) if (j != a && b != a && b != j) AddBlockMon(D, j, b, G[j] * Up[a] * Up[b], 1);
        AddBlockMon(D, a, 14, Mon.Id(), 1); AddBlockMon(D, 14, a, Mon.Id(), EtaF[a]);
        return SpM.FromDense(D, 1);
    }
    /// <summary>Zeroth-order operator of T_a = sum of (coefficient, signed permutation): E_j gets gamma_j gamma^a gamma^b T_a zeta_b + T_j nu, E_nu gets -eps_C T^a zeta_a.</summary>
    public SpM Zeroth((long c, Mon m)[][] T, int epsC)
    {
        var D = new long[(long)NV * NV];
        for (int j = 0; j < NM; j++)
        {
            for (int b = 0; b < NM; b++) { if (b == j) continue; for (int a = 0; a < NM; a++) { if (a == j || a == b) continue; var g3 = G[j] * Up[a] * Up[b]; foreach (var (c, m) in T[a]) AddBlockMon(D, j, b, g3 * m, c); } }
            foreach (var (c, m) in T[j]) { AddBlockMon(D, j, 14, m, c); AddBlockMon(D, 14, j, m, -epsC * EtaF[j] * c); }
        }
        return SpM.FromDense(D, 1);
    }
    static long Tau(int a) => Five.Contains(a) ? 21 : 15;
    /// <summary>4 kappa T_s(f_a) = tau_a (1 + s Omega) gamma_a (chiral member, the exact solution of phase671).</summary>
    public (long, Mon)[][] TChiral4(int s) => Enumerable.Range(0, NM).Select(a => new[] { (Tau(a), G[a]), (s * Tau(a), Om * G[a]) }).ToArray();
    /// <summary>The plain link tau_a gamma_a (leading term of the small-displacement root of the anticommutator-type member).</summary>
    public (long, Mon)[][] TPlain4() => Enumerable.Range(0, NM).Select(a => new[] { (Tau(a), G[a]) }).ToArray();

    /// <summary>rho(A) on V: (rho zeta)_c = s(A) zeta_c - A^b_c zeta_b, nu: s(A).</summary>
    public SpM Rho(Q[,] A)
    {
        var s = SpinOf(A, out long den); var D = new long[(long)NV * NV];
        for (int b = 0; b < 15; b++) AddBlockDense(D, b, b, s, 1);
        for (int c = 0; c < NM; c++) for (int b = 0; b < NM; b++) if (!A[b, c].IsZero) { var v = -A[b, c] * (Q)den; if (!v.D.IsOne) throw new InvalidOperationException("rho denominators"); AddBlockMon(D, c, b, Mon.Id(), (long)v.N); }
        return SpM.FromDense(D, den);
    }
    public static Q[,] Generator(int c, int d) { var A = new Q[NM, NM]; for (int i = 0; i < NM; i++) for (int j = 0; j < NM; j++) A[i, j] = Q.Zero; A[c, d] = 1; A[d, c] = -EtaF[c] * EtaF[d]; return A; }
    /// <summary>chi = Omega on zeta, -Omega on nu.</summary>
    public SpM Chi() { var D = new long[(long)NV * NV]; for (int b = 0; b < 15; b++) AddBlockMon(D, b, b, Om, b < 14 ? 1 : -1); return SpM.FromDense(D, 1); }
}

/// <summary>Sparse rational matrix on V: integer entries over one positive denominator.</summary>
public sealed class SpM
{
    public const int N = Geo.NV;
    public readonly int[][] C; public readonly long[][] V; public readonly long Den;
    public SpM(int[][] c, long[][] v, long den) { C = c; V = v; Den = den; }
    public long Nnz => C.Sum(r => (long)r.Length);
    public static SpM FromDense(long[] d, long den)
    {
        var c = new int[N][]; var v = new long[N][];
        for (int i = 0; i < N; i++) { var lc = new List<int>(); var lv = new List<long>(); long o = (long)i * N; for (int j = 0; j < N; j++) if (d[o + j] != 0) { lc.Add(j); lv.Add(d[o + j]); } c[i] = lc.ToArray(); v[i] = lv.ToArray(); }
        return new SpM(c, v, den).Normalised();
    }
    public SpM Normalised()
    {
        long g = Den; foreach (var r in V) { foreach (var x in r) { g = Mp.Gd(g, x); if (g == 1) break; } if (g == 1) break; }
        if (g == 1) return this; return new SpM(C, V.Select(r => r.Select(x => x / g).ToArray()).ToArray(), Den / g);
    }
    public static SpM operator *(SpM a, SpM b)
    {
        var c = new int[N][]; var v = new long[N][]; var acc = new long[N]; var mark = new bool[N]; var touched = new List<int>();
        for (int i = 0; i < N; i++)
        {
            touched.Clear(); var ac = a.C[i]; var av = a.V[i];
            for (int x = 0; x < ac.Length; x++) { var bc = b.C[ac[x]]; var bv = b.V[ac[x]]; long f = av[x]; for (int y = 0; y < bc.Length; y++) { int j = bc[y]; if (!mark[j]) { mark[j] = true; touched.Add(j); } acc[j] = checked(acc[j] + f * bv[y]); } }
            touched.Sort(); var lc = new List<int>(); var lv = new List<long>();
            foreach (int j in touched) { if (acc[j] != 0) { lc.Add(j); lv.Add(acc[j]); } acc[j] = 0; mark[j] = false; }
            c[i] = lc.ToArray(); v[i] = lv.ToArray();
        }
        return new SpM(c, v, checked(a.Den * b.Den)).Normalised();
    }
    public static SpM Lin(params (Q c, SpM m)[] t)
    {
        BigInteger L = 1; foreach (var (c, m) in t) if (!c.IsZero) L = Mp.Lm(L, c.D * m.Den);
        var rows = new Dictionary<int, long>[N]; for (int i = 0; i < N; i++) rows[i] = new();
        foreach (var (c, m) in t)
        {
            if (c.IsZero) continue; long f = (long)(c.N * (L / (c.D * m.Den)));
            for (int i = 0; i < N; i++) { var r = rows[i]; var mc = m.C[i]; var mv = m.V[i]; for (int x = 0; x < mc.Length; x++) { r.TryGetValue(mc[x], out long o); r[mc[x]] = checked(o + f * mv[x]); } }
        }
        var cc = new int[N][]; var vv = new long[N][];
        for (int i = 0; i < N; i++) { var ks = rows[i].Where(kv => kv.Value != 0).OrderBy(kv => kv.Key).ToArray(); cc[i] = ks.Select(kv => kv.Key).ToArray(); vv[i] = ks.Select(kv => kv.Value).ToArray(); }
        return new SpM(cc, vv, (long)L).Normalised();
    }
    public SpM T()
    {
        var lc = new List<int>[N]; var lv = new List<long>[N]; for (int i = 0; i < N; i++) { lc[i] = new(); lv[i] = new(); }
        for (int i = 0; i < N; i++) for (int x = 0; x < C[i].Length; x++) { lc[C[i][x]].Add(i); lv[C[i][x]].Add(V[i][x]); }
        return new SpM(lc.Select(l => l.ToArray()).ToArray(), lv.Select(l => l.ToArray()).ToArray(), Den);
    }
    public bool IsZero => C.All(r => r.Length == 0);
    /// <summary>Equality as rational matrices (both sides are kept in lowest terms).</summary>
    public bool Same(SpM o)
    {
        if (Den != o.Den) return false;
        for (int i = 0; i < N; i++) if (!C[i].AsSpan().SequenceEqual(o.C[i]) || !V[i].AsSpan().SequenceEqual(o.V[i])) return false;
        return true;
    }
    public static SpM Zero() => new(Enumerable.Range(0, N).Select(_ => Array.Empty<int>()).ToArray(), Enumerable.Range(0, N).Select(_ => Array.Empty<long>()).ToArray(), 1);
    public static bool Commute(SpM a, SpM b) => (a * b).Same(b * a);
    public static bool AntiCommute(SpM a, SpM b) => Lin(((Q)1, a * b), ((Q)1, b * a)).IsZero;
    /// <summary>+1 symmetric, -1 antisymmetric, 0 neither (2 for the zero matrix).</summary>
    public int SymType() { if (IsZero) return 2; var t = T().Normalised(); if (Same(t)) return 1; if (Lin(((Q)1, this), ((Q)1, t)).IsZero) return -1; return 0; }
    public ulong[] DenseMod(ulong p, ulong scale)
    {
        var d = new ulong[(long)N * N]; ulong f = scale * Mp.Inv(Mp.Of(Den, p), p) % p;
        for (int i = 0; i < N; i++) for (int x = 0; x < C[i].Length; x++) d[(long)i * N + C[i][x]] = Mp.Of(V[i][x], p) * f % p;
        return d;
    }
}

/// <summary>The operators on values for the ray p = omega theta^r (r = 0: side T, xi &gt; 0; r = 3: side S, xi &lt; 0).</summary>
public sealed class RayOps
{
    public readonly int R; public readonly Q[] Nu = new Q[14], Tr = new Q[14];
    public readonly SpM ANu, AI, B, Conn, CK, K0; public readonly int[] Stab;
    public readonly bool EquivarianceOnCovector = true;
    public static SpM Cov(SpM[] sig, Q[] v) => SpM.Lin(Enumerable.Range(0, 14).Where(a => !v[a].IsZero).Select(a => (v[a], sig[a])).ToArray());
    public RayOps(Geo geo, SpM[] sig, SpM[] rhoLam, SpM[] rhoK, int r)
    {
        R = r; var F = geo.F;
        for (int a = 0; a < 14; a++) { Nu[a] = F[a][r, r]; Q t = Q.Zero; for (int i = 0; i < 4; i++) t += F[a][i, i]; Tr[a] = t; }
        ANu = Cov(sig, Nu); AI = Cov(sig, Tr); B = sig[Geo.FrE[r]];
        Conn = SpM.Lin(Enumerable.Range(0, 14).Select(m => ((Q)1, sig[m] * rhoLam[m])).ToArray());
        var terms = new List<(Q, SpM)>();
        for (int i = 0; i < 4; i++)
        {
            if (i == r) continue; int k = geo.KIdx(i, r); var kri = F[14 + k][r, i]; var nui = Enumerable.Range(0, 14).Select(a => F[a][r, i]).ToArray();
            terms.Add((-(Q.One / kri), Cov(sig, nui) * rhoK[k]));
            // the replacement of the transverse derivative, tested on the covector field Psi(p) = p: -rho(K) theta^r / K^r_i = theta^i
            for (int c = 0; c < 14; c++) { var got = geo.K[k][Geo.FrE[r], c] / kri; if (got != (Q)(c == Geo.FrE[i] ? 1 : 0)) EquivarianceOnCovector = false; }
        }
        CK = SpM.Lin(terms.ToArray()); K0 = SpM.Lin(((Q)1, Conn), ((Q)1, CK));
        Stab = Enumerable.Range(0, 6).Where(k => Geo.KPairs[k].i != r && Geo.KPairs[k].j != r).ToArray();
    }
}
