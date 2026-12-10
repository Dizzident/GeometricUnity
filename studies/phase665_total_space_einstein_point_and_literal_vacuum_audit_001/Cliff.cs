using System.Numerics;

namespace P665;

/// <summary>Element of a Clifford algebra: rational combination of ordered monomials e_S (S a bitmask).</summary>
public sealed class ClE
{
    public readonly Dictionary<int, Q> T = new();
    public bool IsZero => T.Count == 0;
    public void AddTerm(int k, Q c)
    {
        if (c.IsZero) return;
        if (T.TryGetValue(k, out var u)) { var s = u + c; if (s.IsZero) T.Remove(k); else T[k] = s; }
        else T[k] = c;
    }
    public static ClE operator +(ClE a, ClE b) { var p = new ClE(); foreach (var (k, v) in a.T) p.T[k] = v; foreach (var (k, v) in b.T) p.AddTerm(k, v); return p; }
    public static ClE operator -(ClE a) { var p = new ClE(); foreach (var (k, v) in a.T) p.T[k] = -v; return p; }
    public static ClE operator -(ClE a, ClE b) { var p = new ClE(); foreach (var (k, v) in a.T) p.T[k] = v; foreach (var (k, v) in b.T) p.AddTerm(k, -v); return p; }
    public static ClE operator *(Q c, ClE a) { var p = new ClE(); if (c.IsZero) return p; foreach (var (k, v) in a.T) p.T[k] = c * v; return p; }
    public Q Scalar => T.TryGetValue(0, out var v) ? v : Q.Zero;
    public bool Same(ClE o) => (this - o).IsZero;
    public int MaxDegree => T.Count == 0 ? -1 : T.Keys.Max(k => BitOperations.PopCount((uint)k));
    public int MinDegree => T.Count == 0 ? -1 : T.Keys.Min(k => BitOperations.PopCount((uint)k));
    public string Str()
    {
        if (IsZero) return "0";
        return string.Join(" + ", T.OrderBy(x => x.Key).Select(x => $"({x.Value})*G[{string.Join(",", Enumerable.Range(0, 14).Where(i => (x.Key >> i & 1) == 1))}]"));
    }
}

/// <summary>Clifford algebra of a diagonal rational quadratic form: e_a^2 = Quad[a], e_a e_b = -e_b e_a.
/// The metric Met[a] = g_a (used for raising indices) and Quad[a] = eps * g_a, so {Gamma_a,Gamma_b} = 2 eps g_ab.
/// No square roots: the frame is the non-normalised orthogonal Nomizu basis with its Gram entries.</summary>
public sealed class ClAlg
{
    public readonly int N; public readonly Q[] Met; public readonly Q[] Quad; public readonly int Eps;
    public readonly ClE[] Gam, GamUp;
    public ClAlg(Q[] met, int eps)
    {
        N = met.Length; Met = met; Eps = eps; Quad = met.Select(g => (Q)eps * g).ToArray();
        Gam = new ClE[N]; GamUp = new ClE[N];
        for (int a = 0; a < N; a++) { Gam[a] = Monomial(1 << a, Q.One); GamUp[a] = Monomial(1 << a, Q.One / met[a]); }
    }
    public static ClE Monomial(int mask, Q c) { var e = new ClE(); e.AddTerm(mask, c); return e; }
    public static ClE Zero => new();
    public (int mask, Q c) MonoMul(int s, int t)
    {
        int par = 0; int ss = s;
        while (ss != 0) { int i = BitOperations.TrailingZeroCount(ss); ss &= ss - 1; par += BitOperations.PopCount((uint)(t & ((1 << i) - 1))); }
        Q c = (par & 1) == 0 ? Q.One : -Q.One;
        int common = s & t;
        while (common != 0) { int i = BitOperations.TrailingZeroCount(common); common &= common - 1; c *= Quad[i]; }
        return (s ^ t, c);
    }
    public ClE Mul(ClE a, ClE b)
    {
        var p = new ClE();
        foreach (var (k1, v1) in a.T) foreach (var (k2, v2) in b.T) { var (m, c) = MonoMul(k1, k2); p.AddTerm(m, v1 * v2 * c); }
        return p;
    }
    public ClE Mul(ClE a, ClE b, ClE c) => Mul(Mul(a, b), c);
    public ClE Comm(ClE a, ClE b) => Mul(a, b) - Mul(b, a);
    public ClE AComm(ClE a, ClE b) => Mul(a, b) + Mul(b, a);
    /// <summary>Scalar part of a b (equals tr(ab)/128 in the real 128-dimensional representation when one exists).</summary>
    public Q Sc(ClE a, ClE b)
    {
        Q s = Q.Zero;
        var (small, big) = a.T.Count <= b.T.Count ? (a, b) : (b, a);
        foreach (var (k, v) in small.T) if (big.T.TryGetValue(k, out var u)) s += v * u * MonoMul(k, k).c;
        return s;
    }
    public Q[] Up => Met.Select(g => Q.One / g).ToArray();

    /// <summary>Spin lift sigma(A) = (1/(4 eps)) A_de Gamma^d Gamma^e = (1/(4 eps)) sum A[d,e] Gamma_d Gamma^e, A[d,e] = A^d_e.</summary>
    public ClE Sigma(Q[,] A)
    {
        var s = new ClE(); var f = Q.F(Eps, 4);
        for (int d = 0; d < N; d++) for (int e = 0; e < N; e++)
            {
                if (A[d, e].IsZero) continue;
                var (m, c) = MonoMul(1 << d, 1 << e);
                s.AddTerm(m, f * A[d, e] * c / Met[e]);
            }
        return s;
    }
    /// <summary>Gamma_d A^d_c.</summary>
    public ClE GammaA(Q[,] A, int c)
    {
        var s = new ClE();
        for (int d = 0; d < N; d++) s.AddTerm(1 << d, A[d, c]);
        return s;
    }
    public ClE G2(int a, int b) => Mul(Gam[a], Gam[b]);
    public ClE G3(int j, int a, int b) => Mul(Gam[j], Gam[a], Gam[b]);

    /// <summary>E3A(w)_j = - sum_{a&lt;b} { Gamma_jab , w^ab } (indices raised with Met); w[a,b] given for a &lt; b (lower).</summary>
    public ClE[] E3A(ClE?[,] w)
    {
        var up = Up; var res = new ClE[N];
        for (int j = 0; j < N; j++)
        {
            var acc = new ClE();
            for (int a = 0; a < N; a++)
                for (int b = a + 1; b < N; b++)
                {
                    var wab = w[a, b];
                    if (wab is null || wab.IsZero || a == j || b == j) continue;
                    var g3 = G3(j, a, b);
                    acc = acc - (up[a] * up[b]) * AComm(g3, wab);
                }
            res[j] = acc;
        }
        return res;
    }
    public ClE?[,] Wedge(ClE[] T, ClE[]? S = null)
    {
        S ??= T; var w = new ClE?[N, N];
        for (int a = 0; a < N; a++) for (int b = a + 1; b < N; b++) w[a, b] = Comm(T[a], S[b]);
        return w;
    }
    /// <summary>sum_j g^jj Sc(T_j S_j).</summary>
    public Q TrPair(ClE[] T, ClE[] S) { var up = Up; Q s = Q.Zero; for (int j = 0; j < N; j++) s += up[j] * Sc(T[j], S[j]); return s; }
    /// <summary>Pairing &lt;T,S&gt; = sum_j g^jj p(T_j,S_j), p(X,Y) = -Sc(XY) (= -tr(XY)/128).</summary>
    public Q Pair(ClE[] T, ClE[] S) => -TrPair(T, S);
    /// <summary>V3(T) = sum_j g^jj Sc(T_j E3A(T^T)_j).</summary>
    public Q V3(ClE[] T) => TrPair(T, E3A(Wedge(T)));
    /// <summary>M_ab (a&lt;b) with sum_j g^jj Sc(T_j E3A(w)_j) = sum_{a&lt;b} g^aa g^bb Sc(M_ab w_ab).</summary>
    public ClE[,] AdjointM(ClE[] T)
    {
        var up = Up; var m = new ClE[N, N];
        for (int a = 0; a < N; a++) for (int b = a + 1; b < N; b++)
            {
                var acc = new ClE();
                for (int j = 0; j < N; j++) { if (j == a || j == b || T[j].IsZero) continue; acc = acc - up[j] * AComm(T[j], G3(j, a, b)); }
                m[a, b] = acc; m[b, a] = -acc;
            }
        return m;
    }
    /// <summary>G3_a with dV3(T)[dT] = sum_a g^aa Sc(dT_a G3_a).</summary>
    public ClE[] Grad3(ClE[] T)
    {
        var up = Up; var o = E3A(Wedge(T)); var m = AdjointM(T); var g = new ClE[N];
        for (int a = 0; a < N; a++)
        {
            var acc = o[a];
            for (int b = 0; b < N; b++) { if (b == a || T[b].IsZero) continue; acc = acc + up[b] * Comm(T[b], m[a, b]); }
            g[a] = acc;
        }
        return g;
    }
    /// <summary>alpha with O_j = alpha Gamma_j for every j, or null.</summary>
    public Q? PropToGamma(ClE[] O)
    {
        Q? al = null;
        for (int j = 0; j < N; j++)
        {
            Q c = O[j].T.TryGetValue(1 << j, out var v) ? v : Q.Zero;
            if (!O[j].Same(c * Gam[j])) return null;
            if (al == null) al = c; else if (al.Value != c) return null;
        }
        return al;
    }
    /// <summary>per-index coefficients c_j with O_j = c_j Gamma_j, or null.</summary>
    public Q[]? DiagToGamma(ClE[] O)
    {
        var r = new Q[N];
        for (int j = 0; j < N; j++)
        {
            Q c = O[j].T.TryGetValue(1 << j, out var v) ? v : Q.Zero;
            if (!O[j].Same(c * Gam[j])) return null;
            r[j] = c;
        }
        return r;
    }
}

/// <summary>Signed permutation matrix (one entry +1/-1 per row): M[i, Perm[i]] = Sgn[i].</summary>
public sealed class Mono
{
    public readonly int[] Perm; public readonly int[] Sgn;
    public Mono(int[] perm, int[] sgn) { Perm = perm; Sgn = sgn; }
    public int Dim => Perm.Length;
    public static Mono Identity(int d) => new(Enumerable.Range(0, d).ToArray(), Enumerable.Repeat(1, d).ToArray());
    public static Mono operator *(Mono a, Mono b)
    {
        int d = a.Dim; var p = new int[d]; var s = new int[d];
        for (int i = 0; i < d; i++) { p[i] = b.Perm[a.Perm[i]]; s[i] = a.Sgn[i] * b.Sgn[a.Perm[i]]; }
        return new Mono(p, s);
    }
    public Mono Scaled(int c) => new(Perm, Sgn.Select(x => x * c).ToArray());
    public long Trace() { long t = 0; for (int i = 0; i < Dim; i++) if (Perm[i] == i) t += Sgn[i]; return t; }
    public bool Same(Mono o) => Perm.SequenceEqual(o.Perm) && Sgn.SequenceEqual(o.Sgn);
    public bool IsScalar(int c) { for (int i = 0; i < Dim; i++) if (Perm[i] != i || Sgn[i] != c) return false; return true; }
    public static Mono FromDense(long[,] m)
    {
        int d = m.GetLength(0); var p = new int[d]; var s = new int[d];
        for (int i = 0; i < d; i++)
        {
            int cnt = 0;
            for (int j = 0; j < d; j++) if (m[i, j] != 0) { cnt++; p[i] = j; s[i] = (int)m[i, j]; }
            if (cnt != 1 || System.Math.Abs(s[i]) != 1) throw new InvalidOperationException("not a signed permutation");
        }
        return new Mono(p, s);
    }
}

/// <summary>Dense 128 x 128 integer matrix (checked 64-bit arithmetic: an overflow throws).</summary>
public sealed class Dense
{
    public const int D = 128;
    public readonly long[] V = new long[D * D];
    public static Dense FromMono(Mono m, long c = 1) { var r = new Dense(); for (int i = 0; i < D; i++) r.V[i * D + m.Perm[i]] = c * m.Sgn[i]; return r; }
    public void AddMono(Mono m, long c) { checked { for (int i = 0; i < D; i++) V[i * D + m.Perm[i]] += c * m.Sgn[i]; } }
    public void AddScaled(Dense o, long c) { checked { for (int i = 0; i < V.Length; i++) if (o.V[i] != 0) V[i] += c * o.V[i]; } }
    public bool IsZero => V.All(x => x == 0);
    public bool Same(Dense o) => V.AsSpan().SequenceEqual(o.V);
    public bool SameScaled(Dense o, long c) { checked { for (int i = 0; i < V.Length; i++) if (V[i] != c * o.V[i]) return false; } return true; }
    /// <summary>(m * this): row i of the product is Sgn[i] * row Perm[i] of this.</summary>
    public Dense LeftMono(Mono m)
    {
        var r = new Dense();
        for (int i = 0; i < D; i++) { int src = m.Perm[i] * D, dst = i * D; long s = m.Sgn[i]; for (int j = 0; j < D; j++) r.V[dst + j] = s * V[src + j]; }
        return r;
    }
    /// <summary>(this * m): entry (i, Perm[k]) += this[i,k] * Sgn[k].</summary>
    public Dense RightMono(Mono m)
    {
        var r = new Dense();
        for (int i = 0; i < D; i++) for (int k = 0; k < D; k++) { long x = V[i * D + k]; if (x != 0) r.V[i * D + m.Perm[k]] = x * m.Sgn[k]; }
        return r;
    }
    public static Dense Mul(Dense a, Dense b)
    {
        var r = new Dense();
        checked
        {
            for (int i = 0; i < D; i++)
                for (int k = 0; k < D; k++)
                {
                    long x = a.V[i * D + k];
                    if (x == 0) continue;
                    int bo = k * D, ro = i * D;
                    for (int j = 0; j < D; j++) { long y = b.V[bo + j]; if (y != 0) r.V[ro + j] += x * y; }
                }
        }
        return r;
    }
    public static Dense Sub(Dense a, Dense b) { var r = new Dense(); checked { for (int i = 0; i < r.V.Length; i++) r.V[i] = a.V[i] - b.V[i]; } return r; }
    public static Dense Add(Dense a, Dense b) { var r = new Dense(); checked { for (int i = 0; i < r.V.Length; i++) r.V[i] = a.V[i] + b.V[i]; } return r; }
    public long Trace() { long t = 0; checked { for (int i = 0; i < D; i++) t += V[i * D + i]; } return t; }
    public static long TraceProd(Dense a, Dense b)
    {
        long t = 0;
        checked { for (int i = 0; i < D; i++) for (int k = 0; k < D; k++) { long x = a.V[i * D + k]; if (x != 0) t += x * b.V[k * D + i]; } }
        return t;
    }
}

/// <summary>Real 128 x 128 integer gamma matrices for a signature given by signs sig[a] (orthonormal frame):
/// Gamma_a Gamma_b + Gamma_b Gamma_a = 2 sig[a] delta_ab. Kronecker construction of the exploration.</summary>
public sealed class Rep128
{
    public readonly int N; public readonly int[] Sig; public readonly Mono[] G;
    public Rep128(int[] sig)
    {
        N = sig.Length; Sig = sig;
        int np = sig.Count(s => s > 0), nm = sig.Count(s => s < 0);
        long[,] s1 = { { 0, 1 }, { 1, 0 } }, s3 = { { 1, 0 }, { 0, -1 } }, ep = { { 0, 1 }, { -1, 0 } };
        var plus = new List<long[,]> { s1, s3 }; var minus = new List<long[,]>();
        while (plus[0].GetLength(0) < 128)
        {
            int dim = plus[0].GetLength(0);
            plus = plus.Select(m => Kron(m, s3)).ToList(); minus = minus.Select(m => Kron(m, s3)).ToList();
            plus.Add(Kron(Eye(dim), s1)); minus.Add(Kron(Eye(dim), ep));
        }
        // this yields 8 symmetric (+) and 6 antisymmetric (-) generators; other real signatures are obtained below
        if (plus.Count < np || minus.Count < nm) throw new InvalidOperationException($"signature ({np},{nm}) is not produced by this construction");
        G = new Mono[N]; int ip = 0, im = 0;
        for (int a = 0; a < N; a++) G[a] = Mono.FromDense(sig[a] > 0 ? plus[ip++] : minus[im++]);
    }
    static long[,] Eye(int d) { var m = new long[d, d]; for (int i = 0; i < d; i++) m[i, i] = 1; return m; }
    static long[,] Kron(long[,] a, long[,] b)
    {
        int ra = a.GetLength(0), rb = b.GetLength(0); var m = new long[ra * rb, ra * rb];
        for (int i = 0; i < ra; i++) for (int j = 0; j < ra; j++) if (a[i, j] != 0) for (int k = 0; k < rb; k++) for (int l = 0; l < rb; l++) m[i * rb + k, j * rb + l] = a[i, j] * b[k, l];
        return m;
    }
    public Mono MonoOf(int mask)
    {
        var m = Mono.Identity(128);
        for (int a = 0; a < N; a++) if ((mask >> a & 1) == 1) m *= G[a];
        return m;
    }
    public Mono Up(int a) => G[a].Scaled(Sig[a]);
    public bool CliffordRelations()
    {
        for (int a = 0; a < N; a++) for (int b = a; b < N; b++)
            {
                var ab = G[a] * G[b]; var ba = G[b] * G[a];
                if (a == b) { if (!ab.IsScalar(Sig[a])) return false; }
                else if (!ab.Same(ba.Scaled(-1))) return false;
            }
        return true;
    }
    /// <summary>Number of the 2^14 - 1 nonempty ordered monomials with nonzero trace (0 means: the monomials are
    /// trace-orthogonal, so the representation is faithful and tr(X)/128 is the scalar part).</summary>
    public int MonomialsWithNonzeroTrace()
    {
        int bad = 0;
        // Gray-code walk is unnecessary: build by lowest set bit from a cache of the higher part
        var cache = new Mono?[1 << N];
        cache[0] = Mono.Identity(128);
        for (int mask = 1; mask < 1 << N; mask++)
        {
            int low = BitOperations.TrailingZeroCount(mask);
            var m = G[low] * cache[mask & (mask - 1)]!;
            cache[mask] = m;
            if (m.Trace() != 0) bad++;
        }
        return bad;
    }
    /// <summary>Image of a Clifford element with integer coefficients (orthonormal frame algebra with Quad = Sig).</summary>
    public Dense Image(ClE e, long scale = 1)
    {
        var r = new Dense();
        foreach (var (k, v) in e.T)
        {
            var c = v * (Q)scale;
            if (!c.D.IsOne) throw new InvalidOperationException("non-integer coefficient");
            r.AddMono(MonoOf(k), (long)c.N);
        }
        return r;
    }
}
