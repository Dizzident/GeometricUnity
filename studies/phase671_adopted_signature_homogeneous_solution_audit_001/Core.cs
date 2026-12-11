using System.Numerics;
using P665;

namespace P671;

/// <summary>Y = Aff(4)/O(1,3) with the tautological metric g(dx,dx) + L G_lambda(dg,dg), L = 1, for a general fibre
/// parameter lambda (the linked phase667 class is fixed at lambda = 1/5). aff(4) as 5x5 matrices [[M,b],[0,0]].
/// Basis of m: e_0..e_3 ; S_01,S_02,S_03,S_12,S_13,S_23 ; D_0,D_1,D_2 ; I, then K_01,K_02,K_03,K_12,K_13,K_23, with
/// S_ij = E_ij + eta_i eta_j E_ji, D_0 = diag(1,-1,0,0), D_1 = diag(1,1,-2,0), D_2 = diag(1,1,1,-3), I = identity,
/// K_ij = E_ij - eta_i eta_j E_ji, eta = (+,-,-,-). Every basis element of m is multiplied by a rational scale so that
/// the Gram is integral and small: (1,-1,-1,-1,-2,-2,-2,2,2,2,2,6,3,g_I), g_I = 16 (1 - 4 lambda) s_I^2.
/// Metric: (e_i,e_j) = eta_ij, (S,S') = 4 (tr SS' - lambda tr S tr S').
/// Lambda(X)Y = (1/2)[X,Y]_m + U(X,Y); R(X,Y) = [Lambda X, Lambda Y] - Lambda([X,Y]_m) - ad([X,Y]_h).</summary>
public sealed class Geom
{
    public const int NM = 14, NG = 20;
    public static readonly int[] Eta = { 1, -1, -1, -1 };
    public static readonly int[][] Diags = { new[] { 1, -1, 0, 0 }, new[] { 1, 1, -2, 0 }, new[] { 1, 1, 1, -3 }, new[] { 1, 1, 1, 1 } };
    public readonly Q Lambda; public readonly Q[] Sc = new Q[NM];
    public readonly Q[][,] B5 = new Q[NG][,];
    public readonly string[] Names = new string[NG];
    public readonly Q[,,] C = new Q[NG, NG, NG];
    public readonly long[] G = new long[NM];
    public readonly Q[][,] Lam = new Q[NM][,], K = new Q[6][,];
    public readonly int[] W = new int[NM], FType = new int[NM];     // weight class of the axis; leg type 0 tangent, 1 traceless fibre, 2 trace
    public readonly bool GramDiagonal = true, BasisOk = true;
    public int Pos => G.Count(x => x > 0);
    public int Neg => G.Count(x => x < 0);

    public Geom(Q lambda)
    {
        Lambda = lambda;
        var raw = new List<Q[,]>(); int q = 0;
        for (int i = 0; i < 4; i++) { var a = new Q[5, 5]; a[i, 4] = 1; raw.Add(a); Names[q] = $"e{i}"; W[q] = 1 << i; FType[q] = 0; q++; }
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) { var a = new Q[5, 5]; a[i, j] = 1; a[j, i] = Eta[i] * Eta[j]; raw.Add(a); Names[q] = $"S{i}{j}"; W[q] = (1 << i) | (1 << j); FType[q] = 1; q++; }
        for (int k = 0; k < 4; k++) { var a = new Q[5, 5]; for (int i = 0; i < 4; i++) a[i, i] = Diags[k][i]; raw.Add(a); Names[q] = k < 3 ? $"D{k}" : "I"; W[q] = 0; FType[q] = k < 3 ? 1 : 2; q++; }
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) { var a = new Q[5, 5]; a[i, j] = 1; a[j, i] = -Eta[i] * Eta[j]; raw.Add(a); Names[q++] = $"K{i}{j}"; }
        // scale of the trace direction: the smallest s = denominator / 2^k keeping the Gram entry integral
        Q gI0 = (Q)16 * (Q.One - (Q)4 * lambda);
        if (gI0.IsZero) throw new InvalidOperationException("degenerate fibre metric (lambda = 1/4)");
        Q sI = new Q(gI0.D, 1);
        while ((gI0 * (sI / 2) * (sI / 2)).D.IsOne) sI = sI / 2;
        for (int a = 0; a < NM; a++) Sc[a] = a < 4 ? Q.One : a < 12 ? Q.F(1, 2) : a == 12 ? Q.F(1, 4) : sI;
        Q ScOf(int a) => a < NM ? Sc[a] : Q.One;
        for (int a = 0; a < NG; a++) { B5[a] = new Q[5, 5]; for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) B5[a][i, j] = raw[a][i, j] * ScOf(a); }
        for (int a = 0; a < NG; a++)
            for (int b = 0; b < NG; b++)
            {
                var d = Lin.Comm(B5[a], B5[b]); var c = Coords(d);
                var rec = new Q[5, 5];
                for (int k = 0; k < NG; k++) if (!c[k].IsZero) for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) rec[i, j] += c[k] * raw[k][i, j];
                if (!Lin.IsZero(Lin.Sub(rec, d))) BasisOk = false;
                for (int k = 0; k < NG; k++) C[a, b, k] = c[k] / ScOf(k);
            }
        Q Met(Q[,] x, Q[,] y)
        {
            Q s = Q.Zero; for (int i = 0; i < 4; i++) s += (Q)Eta[i] * x[i, 4] * y[i, 4];
            Q txy = Q.Zero, tx = Q.Zero, ty = Q.Zero;
            for (int i = 0; i < 4; i++) { tx += x[i, i]; ty += y[i, i]; for (int j = 0; j < 4; j++) txy += x[i, j] * y[j, i]; }
            return s + (Q)4 * (txy - lambda * tx * ty);
        }
        for (int a = 0; a < NM; a++)
            for (int b = 0; b < NM; b++)
            {
                var g = Met(B5[a], B5[b]);
                if (a != b) { if (!g.IsZero) GramDiagonal = false; }
                else { if (!g.D.IsOne || g.IsZero) throw new InvalidOperationException("Gram not integral"); G[a] = (long)g.N; }
            }
        var half = Q.F(1, 2);
        for (int a = 0; a < NM; a++)
        {
            Lam[a] = new Q[NM, NM];
            for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++)
                    Lam[a][c, b] = half * C[a, b, c] + half * (C[c, a, b] * (Q)G[b] + C[c, b, a] * (Q)G[a]) / (Q)G[c];
        }
        for (int k = 0; k < 6; k++) { K[k] = new Q[NM, NM]; for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++) K[k][c, b] = C[NM + k, b, c]; }
    }

    public static Q[] Coords(Q[,] A)
    {
        var c = new List<Q>(); var half = Q.F(1, 2);
        for (int i = 0; i < 4; i++) c.Add(A[i, 4]);
        Q S(int i, int j) => (A[i, j] + (Q)(Eta[i] * Eta[j]) * A[j, i]) * half;
        Q Kc(int i, int j) => (A[i, j] - (Q)(Eta[i] * Eta[j]) * A[j, i]) * half;
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) c.Add(S(i, j));
        foreach (var d in Diags) { Q s = Q.Zero; int nn = 0; for (int i = 0; i < 4; i++) { s += (Q)d[i] * S(i, i); nn += d[i] * d[i]; } c.Add(s / nn); }
        for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++) c.Add(Kc(i, j));
        return c.ToArray();
    }
    public Q[,] Rmat(int a, int b)
    {
        var m = Lin.Comm(Lam[a], Lam[b]);
        for (int c = 0; c < NM; c++) { var f = C[a, b, c]; if (!f.IsZero) for (int i = 0; i < NM; i++) for (int j = 0; j < NM; j++) m[i, j] -= f * Lam[c][i, j]; }
        for (int k = 0; k < 6; k++) { var f = C[a, b, NM + k]; if (!f.IsZero) for (int i = 0; i < NM; i++) for (int j = 0; j < NM; j++) m[i, j] -= f * K[k][i, j]; }
        return m;
    }
    public bool TorsionFree()
    {
        for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++) for (int c = 0; c < NM; c++) if (Lam[a][c, b] - Lam[b][c, a] != C[a, b, c]) return false;
        return true;
    }
    public bool MetricCompatible()
    {
        foreach (var A in K.Concat(Lam)) for (int c = 0; c < NM; c++) for (int b = 0; b < NM; b++) if (!((Q)G[c] * A[c, b] + (Q)G[b] * A[b, c]).IsZero) return false;
        return true;
    }
    /// <summary>[m,m] has no component along the trace direction I, [h,m] lies in m, and [m,m] lies in m + h by construction.</summary>
    public bool Reductive()
    {
        for (int k = NM; k < NG; k++) for (int b = 0; b < NM; b++) for (int c = NM; c < NG; c++) if (!C[k, b, c].IsZero) return false;
        return true;
    }
    public bool NoTraceComponentInBrackets()
    {
        for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++) if (!C[a, b, 13].IsZero) return false;
        return true;
    }
    /// <summary>Ricci tensor Ric[b,c] = sum_a R(e_a,e_b)^a_c.</summary>
    public Q[,] Ricci(out Q[][,] riem)
    {
        var ric = new Q[NM, NM]; riem = new Q[NM * NM][,];
        for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++) { var r = Rmat(a, b); riem[a * NM + b] = r; for (int c = 0; c < NM; c++) ric[b, c] += r[a, c]; }
        return ric;
    }
    public static (long[,] A, long D) IntScaled(Q[,] A)
    {
        BigInteger d = BigInteger.One; foreach (var x in A) d = d * x.D / BigInteger.GreatestCommonDivisor(d, x.D);
        int n = A.GetLength(0); var m = new long[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = (long)(A[i, j].N * (d / A[i, j].D));
        return (m, (long)d);
    }
}

/// <summary>Prime field with p = 2^61 - 1, used only for ranks that are full (a full rank mod p is a full rank over Q).</summary>
public readonly struct Fp : INum<Fp>
{
    public const ulong P = (1UL << 61) - 1;
    public readonly ulong V;
    public Fp(ulong v) { V = v; }
    static ulong MulU(ulong a, ulong b) { UInt128 x = (UInt128)a * b; ulong lo = (ulong)(x & P), hi = (ulong)(x >> 61); ulong r = lo + hi; if (r >= P) r -= P; return r; }
    public static Fp operator +(Fp a, Fp b) { ulong r = a.V + b.V; if (r >= P) r -= P; return new(r); }
    public static Fp operator -(Fp a, Fp b) => new(a.V >= b.V ? a.V - b.V : a.V + P - b.V);
    public static Fp operator -(Fp a) => new(a.V == 0 ? 0 : P - a.V);
    public static Fp operator *(Fp a, Fp b) => new(MulU(a.V, b.V));
    public static Fp Of(BigInteger x) { var r = x % P; if (r.Sign < 0) r += P; return new((ulong)r); }
    public static Fp FromQ(Q q) => Of(q.N) * Of(q.D).Inv();
    public bool IsZero => V == 0;
    public Fp Inv() { ulong r = 1, b = V, e = P - 2; while (e > 0) { if ((e & 1) == 1) r = MulU(r, b); b = MulU(b, b); e >>= 1; } return new(r); }
}

/// <summary>Reference Clifford algebra on 14 axes with the diagonal Gram g of the geometry: G_a G_b + G_b G_a = 2 g_ab,
/// monomial basis e_J (bitmask, increasing order), e_I e_J = s(I,J) GP[I and J] e_{I xor J}. Multivectors are
/// dictionaries; one-forms are arrays of 14 multivectors T_a = T(e_a) (LOWER index); two-forms are dictionaries (a,b),
/// a &lt; b. Generic in the coefficient ring (rationals for every statement; the prime field only for full ranks).</summary>
public sealed class Cliff<T> where T : struct, INum<T>
{
    public const int NAX = 14, NM = 1 << NAX;
    public readonly Geom Geo; public readonly T[] GP = new T[NM]; public readonly long[] GPl = new long[NM];
    public readonly T One, Zero; readonly T[] _gInv = new T[NAX]; readonly T[,,] _c = new T[Geom.NG, Geom.NG, Geom.NG];
    readonly T[][,] _k = new T[6][,];
    public readonly Dictionary<int, T>[] SigmaK = new Dictionary<int, T>[6];

    public Cliff(Geom geo)
    {
        Geo = geo; One = T.FromQ(Q.One); Zero = T.FromQ(Q.Zero);
        for (int J = 0; J < NM; J++) { long p = 1; for (int a = 0; a < NAX; a++) if ((J >> a & 1) == 1) p = checked(p * geo.G[a]); GPl[J] = p; GP[J] = T.FromQ((Q)p); }
        for (int a = 0; a < NAX; a++) _gInv[a] = T.FromQ(Q.F(1, geo.G[a]));
        for (int a = 0; a < Geom.NG; a++) for (int b = 0; b < Geom.NG; b++) for (int c = 0; c < Geom.NG; c++) _c[a, b, c] = T.FromQ(geo.C[a, b, c]);
        for (int k = 0; k < 6; k++) { _k[k] = new T[NAX, NAX]; for (int i = 0; i < NAX; i++) for (int j = 0; j < NAX; j++) _k[k][i, j] = T.FromQ(geo.K[k][i, j]); SigmaK[k] = Sigma(geo.K[k]); }
    }

    /// <summary>s(I,J) = (-1)^#{(i in I, j in J): i > j}.</summary>
    public static int Sgn(int I, int J)
    {
        int s = 0, t = I >> 1;
        while (t != 0) { s += BitOperations.PopCount((uint)(t & J)); t >>= 1; }
        return (s & 1) == 0 ? 1 : -1;
    }
    public static void Acc(Dictionary<int, T> acc, int key, T v)
    {
        if (v.IsZero) return;
        if (acc.TryGetValue(key, out var o)) { var s = o + v; if (s.IsZero) acc.Remove(key); else acc[key] = s; }
        else acc[key] = v;
    }
    /// <summary>acc += coef X Y.</summary>
    public void AddMul(Dictionary<int, T> acc, Dictionary<int, T> X, Dictionary<int, T> Y, T coef)
    {
        foreach (var (I, u0) in X)
        {
            var u = u0 * coef;
            foreach (var (J, v) in Y)
            {
                var c = u * v; int m = I & J;
                if (m != 0) c *= GP[m];
                if (Sgn(I, J) < 0) c = -c;
                Acc(acc, I ^ J, c);
            }
        }
    }
    public static void AddTo(Dictionary<int, T> acc, Dictionary<int, T> X, T coef) { foreach (var (J, v) in X) Acc(acc, J, v * coef); }
    public Dictionary<int, T> Mul(Dictionary<int, T> X, Dictionary<int, T> Y) { var r = new Dictionary<int, T>(); AddMul(r, X, Y, One); return r; }
    public Dictionary<int, T> Comm(Dictionary<int, T> X, Dictionary<int, T> Y) { var r = new Dictionary<int, T>(); AddMul(r, X, Y, One); AddMul(r, Y, X, -One); return r; }
    public static bool Same(Dictionary<int, T> X, Dictionary<int, T> Y)
    {
        if (X.Count != Y.Count) return false;
        foreach (var (J, v) in X) { if (!Y.TryGetValue(J, out var w) || !(v - w).IsZero) return false; }
        return true;
    }
    public static bool Same(Dictionary<int, T>[] X, Dictionary<int, T>[] Y) { for (int a = 0; a < NAX; a++) if (!Same(X[a], Y[a])) return false; return true; }
    public static bool Same(Dictionary<(int, int), Dictionary<int, T>> X, Dictionary<(int, int), Dictionary<int, T>> Y)
    {
        foreach (var (k, v) in X) { if (v.Count == 0) continue; if (!Y.TryGetValue(k, out var w) || !Same(v, w)) return false; }
        foreach (var (k, v) in Y) { if (v.Count == 0) continue; if (!X.ContainsKey(k)) return false; }
        return true;
    }
    public static Dictionary<int, T>[] NewForm() { var r = new Dictionary<int, T>[NAX]; for (int a = 0; a < NAX; a++) r[a] = new(); return r; }
    public static Dictionary<int, T>[] FormAdd(Dictionary<int, T>[] X, Dictionary<int, T>[] Y, T coef)
    {
        var r = NewForm(); for (int a = 0; a < NAX; a++) { AddTo(r[a], X[a], T.FromQ(Q.One)); AddTo(r[a], Y[a], coef); }
        return r;
    }
    public static Dictionary<(int, int), Dictionary<int, T>> TwoAdd(Dictionary<(int, int), Dictionary<int, T>> X, Dictionary<(int, int), Dictionary<int, T>> Y, T coef)
    {
        var r = new Dictionary<(int, int), Dictionary<int, T>>();
        foreach (var (k, v) in X) { r[k] = new Dictionary<int, T>(v); }
        foreach (var (k, v) in Y) { if (!r.TryGetValue(k, out var d)) r[k] = d = new(); AddTo(d, v, coef); }
        return r;
    }

    /// <summary>A[c,d] = A^c_d, g-antisymmetric. sigma(A) = (1/2) sum_{c&lt;d} (A^c_d / g_d) e_cd; [sigma(A), G_f] = G_d A^d_f.</summary>
    public Dictionary<int, T> Sigma(Q[,] A)
    {
        var r = new Dictionary<int, T>();
        for (int c = 0; c < NAX; c++) for (int d = c + 1; d < NAX; d++) if (!A[c, d].IsZero) r[(1 << c) | (1 << d)] = T.FromQ(A[c, d] / (Q)(2 * Geo.G[d]));
        return r;
    }
    public Dictionary<int, T> Mono(int mask, T coef) => new() { [mask] = coef };
    /// <summary>G_j G_a G_b for distinct j, a, b: (mask, sign).</summary>
    public static (int mask, int sign) Gam3(int j, int a, int b)
    {
        int m = (1 << j) | (1 << a); int x = Sgn(1 << j, 1 << a); x *= Sgn(m, 1 << b); m |= 1 << b;
        return (m, x);
    }
    /// <summary>O(w)_j = sum_{a&lt;b} g^a g^b ( cL M G_jab w_ab + cR w_ab M G_jab ), M = pre or 1.
    /// E3A: cL = cR = -1. E3C: cL = +1, cR = -1.</summary>
    public Dictionary<int, T>[] E3(Dictionary<(int, int), Dictionary<int, T>> w, int cL, int cR, Dictionary<int, T>? pre = null)
    {
        var res = NewForm();
        for (int j = 0; j < NAX; j++)
            foreach (var ((a, b), W) in w)
            {
                if (a == j || b == j || W.Count == 0) continue;
                var (m, x) = Gam3(j, a, b);
                Dictionary<int, T> g3 = Mono(m, x > 0 ? One : -One);
                if (pre != null) g3 = Mul(pre, g3);
                T f = _gInv[a] * _gInv[b];
                if (cL != 0) AddMul(res[j], g3, W, cL > 0 ? f : -f);
                if (cR != 0) AddMul(res[j], W, g3, cR > 0 ? f : -f);
            }
        return res;
    }
    public Dictionary<(int, int), Dictionary<int, T>> Wedge(Dictionary<int, T>[] X, Dictionary<int, T>[]? Y = null)
    {
        Y ??= X; var r = new Dictionary<(int, int), Dictionary<int, T>>();
        for (int a = 0; a < NAX; a++) for (int b = a + 1; b < NAX; b++)
            {
                if (X[a].Count == 0 || Y[b].Count == 0) continue;
                var c = Comm(X[a], Y[b]); if (c.Count != 0) r[(a, b)] = c;
            }
        return r;
    }
    public Dictionary<int, T>[] Bform() { var r = new Dictionary<int, T>[NAX]; for (int a = 0; a < NAX; a++) r[a] = Sigma(Geo.Lam[a]); return r; }
    /// <summary>One component of the Wang curvature: F(A)_ab = [A_a,A_b] - C_ab^c A_c - C_ab^k sigma(ad k).</summary>
    public Dictionary<int, T> CurvComponent(Dictionary<int, T>[] A, int a, int b)
    {
        var x = new Dictionary<int, T>();
        if (A[a].Count != 0 && A[b].Count != 0) { AddMul(x, A[a], A[b], One); AddMul(x, A[b], A[a], -One); }
        for (int c = 0; c < NAX; c++) { var f = _c[a, b, c]; if (!f.IsZero && A[c].Count != 0) AddTo(x, A[c], -f); }
        for (int k = 0; k < 6; k++) { var f = _c[a, b, NAX + k]; if (!f.IsZero) AddTo(x, SigmaK[k], -f); }
        return x;
    }
    public Dictionary<(int, int), Dictionary<int, T>> Curv(Dictionary<int, T>[] A)
    {
        var r = new Dictionary<(int, int), Dictionary<int, T>>();
        for (int a = 0; a < NAX; a++) for (int b = a + 1; b < NAX; b++) { var x = CurvComponent(A, a, b); if (x.Count != 0) r[(a, b)] = x; }
        return r;
    }
    /// <summary>(d_B T)_ab = [B_a,T_b] - [B_b,T_a] - C_ab^c T_c.</summary>
    public Dictionary<(int, int), Dictionary<int, T>> DB(Dictionary<int, T>[] X, Dictionary<int, T>[] Bf)
    {
        var r = new Dictionary<(int, int), Dictionary<int, T>>();
        for (int a = 0; a < NAX; a++) for (int b = a + 1; b < NAX; b++)
            {
                var x = new Dictionary<int, T>();
                if (Bf[a].Count != 0 && X[b].Count != 0) { AddMul(x, Bf[a], X[b], One); AddMul(x, X[b], Bf[a], -One); }
                if (Bf[b].Count != 0 && X[a].Count != 0) { AddMul(x, Bf[b], X[a], -One); AddMul(x, X[a], Bf[b], One); }
                for (int c = 0; c < NAX; c++) { var f = _c[a, b, c]; if (!f.IsZero && X[c].Count != 0) AddTo(x, X[c], -f); }
                if (x.Count != 0) r[(a, b)] = x;
            }
        return r;
    }
    /// <summary>The two-form w_ab = - C_ab^c A_c (the part of the Wang curvature linear in A).</summary>
    public Dictionary<(int, int), Dictionary<int, T>> StructureTerm(Dictionary<int, T>[] A)
    {
        var r = new Dictionary<(int, int), Dictionary<int, T>>();
        for (int a = 0; a < NAX; a++) for (int b = a + 1; b < NAX; b++)
            {
                var x = new Dictionary<int, T>();
                for (int c = 0; c < NAX; c++) { var f = _c[a, b, c]; if (!f.IsZero && A[c].Count != 0) AddTo(x, A[c], -f); }
                if (x.Count != 0) r[(a, b)] = x;
            }
        return r;
    }
    /// <summary>The two-form w_ab = - C_ab^k sigma(ad k) (the constant part of the Wang curvature).</summary>
    public Dictionary<(int, int), Dictionary<int, T>> IsotropyTerm()
    {
        var r = new Dictionary<(int, int), Dictionary<int, T>>();
        for (int a = 0; a < NAX; a++) for (int b = a + 1; b < NAX; b++)
            {
                var x = new Dictionary<int, T>();
                for (int k = 0; k < 6; k++) { var f = _c[a, b, NAX + k]; if (!f.IsZero) AddTo(x, SigmaK[k], -f); }
                if (x.Count != 0) r[(a, b)] = x;
            }
        return r;
    }
    /// <summary>(k.T)_c = [sigma(K_k), T_c] - sum_b K^b_c T_b; zero iff T is equivariant.</summary>
    public Dictionary<int, T>[] Hact(int k, Dictionary<int, T>[] X)
    {
        var r = NewForm();
        for (int c = 0; c < NAX; c++)
        {
            if (X[c].Count != 0) { AddMul(r[c], SigmaK[k], X[c], One); AddMul(r[c], X[c], SigmaK[k], -One); }
            for (int b = 0; b < NAX; b++) { var f = _k[k][b, c]; if (!f.IsZero && X[b].Count != 0) AddTo(r[c], X[b], -f); }
        }
        return r;
    }
    public bool Equivariant(Dictionary<int, T>[] X) { for (int k = 0; k < 6; k++) if (Hact(k, X).Any(m => m.Count != 0)) return false; return true; }
    public static bool IsZero(Dictionary<int, T>[] X) => X.All(m => m.Count == 0);
    public static bool IsZero(Dictionary<(int, int), Dictionary<int, T>> X) => X.Values.All(m => m.Count == 0);
    /// <summary>Cyclic exterior covariant derivative of a two-form on a triple a &lt; b &lt; c:
    /// (d_B w)_abc = cyc( [B_a, w_bc] - C_ab^d w_dc ).</summary>
    public Dictionary<int, T> DB3(Dictionary<(int, int), Dictionary<int, T>> w, Dictionary<int, T>[] Bf, int a, int b, int c)
    {
        Dictionary<int, T>? Wc(int p, int q, out bool neg) { neg = p > q; if (p == q) return null; return w.TryGetValue(p < q ? (p, q) : (q, p), out var v) ? v : null; }
        var x = new Dictionary<int, T>();
        foreach (var (p, q, s) in new[] { (a, b, c), (b, c, a), (c, a, b) })
        {
            var wqs = Wc(q, s, out bool n1);
            if (Bf[p].Count != 0 && wqs != null) { AddMul(x, Bf[p], wqs, n1 ? -One : One); AddMul(x, wqs, Bf[p], n1 ? One : -One); }
            for (int d = 0; d < NAX; d++)
            {
                var f = _c[p, q, d]; if (f.IsZero) continue;
                var wds = Wc(d, s, out bool n2); if (wds != null) AddTo(x, wds, n2 ? f : -f);
            }
        }
        return x;
    }
}
