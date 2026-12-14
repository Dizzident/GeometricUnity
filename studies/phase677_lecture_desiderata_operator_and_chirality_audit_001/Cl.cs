// Phase677 - own exact algebra: Gaussian rationals, the abstract Clifford algebra on blades, operators on algebra-valued
// two-forms as coefficient tensors of two-sided multiplications, and exact elimination over Q(i).
using System.Numerics;

namespace P677;

/// <summary>Diagnostics only: a deliberate error (negative control), selected by the environment variable P677_MUTATE; 0 = none.</summary>
public static class Mut { public static int Level; }

public static class Num
{
    /// <summary>Greatest common divisor (own code, Euclid), non-negative.</summary>
    public static long Gcd(long a, long b)
    {
        if (a < 0) a = checked(-a);
        if (b < 0) b = checked(-b);
        while (b != 0) { long r = a % b; a = b; b = r; }
        return a;
    }
}

/// <summary>Gaussian rational (Re + i Im)/Den with checked 64-bit arithmetic, always reduced, Den positive.</summary>
public readonly struct Gq : IEquatable<Gq>
{
    public readonly long Re, Im; private readonly long _d;
    public long Den => _d == 0 ? 1 : _d;
    public Gq(long re, long im, long den = 1)
    {
        if (den == 0) throw new DivideByZeroException();
        if (den < 0) { re = checked(-re); im = checked(-im); den = checked(-den); }
        long g = Num.Gcd(Num.Gcd(re, im), den);
        if (g > 1) { re /= g; im /= g; den /= g; }
        Re = re; Im = im; _d = den;
    }
    public static readonly Gq Zero = new(0, 0), One = new(1, 0), I = new(0, 1);
    public static implicit operator Gq(long v) => new(v, 0);
    public static implicit operator Gq(int v) => new(v, 0);
    public bool IsZero => Re == 0 && Im == 0;
    public bool IsReal => Im == 0;
    public static Gq operator +(Gq a, Gq b) => new(checked(a.Re * b.Den + b.Re * a.Den), checked(a.Im * b.Den + b.Im * a.Den), checked(a.Den * b.Den));
    public static Gq operator -(Gq a) => new(checked(-a.Re), checked(-a.Im), a.Den);
    public static Gq operator -(Gq a, Gq b) => a + (-b);
    public static Gq operator *(Gq a, Gq b) => new(checked(a.Re * b.Re - a.Im * b.Im), checked(a.Re * b.Im + a.Im * b.Re), checked(a.Den * b.Den));
    public Gq Inv() { long m = checked(Re * Re + Im * Im); return new Gq(checked(Re * Den), checked(-Im * Den), m); }
    public static Gq operator /(Gq a, Gq b) => a * b.Inv();
    public Gq Conj() => new(Re, checked(-Im), Den);
    public bool Equals(Gq o) => Re == o.Re && Im == o.Im && Den == o.Den;
    public override bool Equals(object? o) => o is Gq g && Equals(g);
    public override int GetHashCode() => HashCode.Combine(Re, Im, Den);
    public static bool operator ==(Gq a, Gq b) => a.Equals(b);
    public static bool operator !=(Gq a, Gq b) => !a.Equals(b);
    public override string ToString()
    {
        static string F(long n, long d) => d == 1 ? n.ToString() : $"{n}/{d}";
        if (Im == 0) return F(Re, Den);
        if (Re == 0) return Im == 1 && Den == 1 ? "i" : Im == -1 && Den == 1 ? "-i" : F(Im, Den) + "i";
        return $"({F(Re, Den)}{(Im < 0 ? "-" : "+")}{F(System.Math.Abs(Im), Den)}i)";
    }
}

/// <summary>A signed blade: S e_B, S = +1 or -1.</summary>
public readonly struct SB(int b, int s)
{
    public readonly int B = b, S = s;
}

/// <summary>
/// Clifford algebra of signature (p,q) on blades e_J (J a bit mask, generators multiplied in increasing order):
/// e_I e_J = Sgn(I,J) e_(I xor J). Own code; the linked phase632 sign routines are not used here.
/// </summary>
public sealed class Ca
{
    public readonly int N, Full, Neg, P;
    private readonly int[] _pre;
    public Ca(int p, int q)
    {
        N = p + q; P = p; Full = (1 << N) - 1; Neg = Full & ~((1 << p) - 1);
        _pre = new int[1 << N];
        for (int i = 1; i <= Full; i++) { int t = BitOperations.TrailingZeroCount(i); _pre[i] = _pre[i & (i - 1)] ^ ((1 << t) - 1); }
    }
    public int Eta(int a) => ((Neg >> a) & 1) == 0 ? 1 : -1;
    public static int Deg(int m) => BitOperations.PopCount((uint)m);
    /// <summary>Number of pairs (i in I, j in J, i greater than j) plus the number of common negative generators, mod 2.</summary>
    public int Sgn(int i, int j) => ((BitOperations.PopCount((uint)(j & _pre[i])) + BitOperations.PopCount((uint)(i & j & Neg))) & 1) == 0 ? 1 : -1;
    public SB Mul(SB x, SB y) => new(x.B ^ y.B, x.S * y.S * Sgn(x.B, y.B));
    public SB G(int a) => new(1 << a, 1);
    public SB Gu(int a) => new(1 << a, Eta(a));
    public SB Om => new(Full, 1);
    public static readonly SB Id = new(0, 1);
    public SB Prod(params SB[] f) { var r = Id; foreach (var x in f) r = Mul(r, x); return r; }
    /// <summary>g_j g^a g^b.</summary>
    public SB Tri(int j, int a, int b) => Prod(G(j), Gu(a), Gu(b));
}

/// <summary>
/// Sparse vectors with Gaussian-rational coefficients on 64-bit keys, and the operators O(F)_j = sum_{a&lt;b} c e_I F_ab e_K
/// stored on the key (j,a,b,I,K). Because the algebra is a full matrix algebra, the two-sided multiplications
/// X -> e_I X e_K are linearly independent, so an operator is zero exactly when its coefficient table is empty.
/// </summary>
public static class Tv
{
    public static long Key(int j, int a, int b, int i, int k) => ((long)((j << 8) | (a << 4) | b) << 28) | ((long)i << 14) | (uint)k;
    public static (int J, int A, int B, int I, int K) Un(long key)
    {
        int head = (int)(key >> 28);
        return (head >> 8, (head >> 4) & 15, head & 15, (int)((key >> 14) & 0x3FFF), (int)(key & 0x3FFF));
    }
    public static void Add(Dictionary<long, Gq> d, long key, Gq c)
    {
        if (c.IsZero) return;
        if (d.TryGetValue(key, out var cur)) { cur += c; if (cur.IsZero) d.Remove(key); else d[key] = cur; }
        else d[key] = c;
    }
    /// <summary>Adds c U F_ab W to component j; F_ba = -F_ab, F_aa = 0.</summary>
    public static void Term(Dictionary<long, Gq> d, int j, int a, int b, SB u, SB w, Gq c)
    {
        if (a == b) return;
        int s = u.S * w.S;
        if (a > b) { (a, b) = (b, a); s = -s; }
        Add(d, Key(j, a, b, u.B, w.B), c * s);
    }
    public static void Axpy(Dictionary<long, Gq> u, Dictionary<long, Gq> v, Gq c) { foreach (var kv in v) Add(u, kv.Key, kv.Value * c); }
    public static Dictionary<long, Gq> Comb(params (Gq C, Dictionary<long, Gq> V)[] parts)
    {
        var r = new Dictionary<long, Gq>();
        foreach (var (c, v) in parts) Axpy(r, v, c);
        return r;
    }
    public static bool Same(Dictionary<long, Gq> u, Dictionary<long, Gq> v)
    {
        if (u.Count != v.Count) return false;
        foreach (var kv in u) if (!v.TryGetValue(kv.Key, out var x) || x != kv.Value) return false;
        return true;
    }

    /// <summary>
    /// Elimination over Q(i) (pivot = smallest key). Returns the rank and a basis of the linear relations
    /// sum_k c_k vecs[k] = 0 (on the filtered keys, if a filter is given).
    /// </summary>
    public static (int Rank, List<Dictionary<int, Gq>> Rels) Reduce(IReadOnlyList<Dictionary<long, Gq>> vecs, Func<long, bool>? keep = null)
    {
        var piv = new Dictionary<long, (Dictionary<long, Gq> V, Dictionary<int, Gq> Tag)>();
        var rels = new List<Dictionary<int, Gq>>();
        for (int idx = 0; idx < vecs.Count; idx++)
        {
            var w = new Dictionary<long, Gq>();
            foreach (var kv in vecs[idx]) if (keep == null || keep(kv.Key)) w[kv.Key] = kv.Value;
            var tag = new Dictionary<int, Gq> { [idx] = Gq.One };
            bool placed = false;
            while (w.Count > 0)
            {
                long k0 = long.MaxValue;
                foreach (var k in w.Keys) if (k < k0) k0 = k;
                if (piv.TryGetValue(k0, out var pv))
                {
                    Gq f = -(w[k0] / pv.V[k0]);
                    foreach (var kv in pv.V) Add(w, kv.Key, kv.Value * f);
                    foreach (var kv in pv.Tag) { var c = kv.Value * f; if (tag.TryGetValue(kv.Key, out var cur)) { cur += c; if (cur.IsZero) tag.Remove(kv.Key); else tag[kv.Key] = cur; } else if (!c.IsZero) tag[kv.Key] = c; }
                }
                else { piv[k0] = (w, tag); placed = true; break; }
            }
            if (!placed) rels.Add(tag);
        }
        return (piv.Count, rels);
    }
    public static int Rank(IReadOnlyList<Dictionary<long, Gq>> vecs, Func<long, bool>? keep = null) => Reduce(vecs, keep).Rank;

    /// <summary>Coordinates of v in the (independent) basis, or null if v is not in its span.</summary>
    public static Gq[]? Express(Dictionary<long, Gq> v, IReadOnlyList<Dictionary<long, Gq>> basis)
    {
        var all = basis.Concat(new[] { v }).ToList();
        var (_, rels) = Reduce(all);
        foreach (var t in rels)
            if (t.TryGetValue(basis.Count, out var c0))
            {
                var r = new Gq[basis.Count];
                foreach (var kv in t) if (kv.Key != basis.Count) r[kv.Key] = -(kv.Value / c0);
                return r;
            }
        return null;
    }

    /// <summary>Splits every coefficient into its real and imaginary part on doubled keys (for real-linear questions).</summary>
    public static Dictionary<long, Gq> Realify(Dictionary<long, Gq> v, Func<long, bool>? keep = null)
    {
        var r = new Dictionary<long, Gq>();
        foreach (var kv in v)
        {
            if (keep != null && !keep(kv.Key)) continue;
            if (kv.Value.Re != 0) r[kv.Key * 2] = new Gq(kv.Value.Re, 0, kv.Value.Den);
            if (kv.Value.Im != 0) r[kv.Key * 2 + 1] = new Gq(kv.Value.Im, 0, kv.Value.Den);
        }
        return r;
    }

    /// <summary>The real structure of the unitary-type real form (real basis: degrees 1, 2 mod 4 real, degrees 0, 3 mod 4 times i):
    /// conjugate of the operator c U (x) W is conj(c) eps_U eps_W W (x) U with eps = -1 on degrees 0, 3 mod 4.</summary>
    public static Dictionary<long, Gq> Conj(Dictionary<long, Gq> v)
    {
        static int Eps(int blade) => Phase632.Geo.PhaseIsI(Ca.Deg(blade)) ? -1 : 1;
        var r = new Dictionary<long, Gq>();
        foreach (var kv in v) { var (j, a, b, i, k) = Un(kv.Key); Add(r, Key(j, a, b, k, i), kv.Value.Conj() * (Eps(i) * Eps(k))); }
        return r;
    }

    /// <summary>Gauge-perpendicularity functional: eta^jj T_j^{ab} + eta^aa T_a^{jb} (T antisymmetric in ab), on the slot ({j,a}, b).</summary>
    public static Dictionary<long, Gq> Gperp(Ca ca, Dictionary<long, Gq> v)
    {
        var r = new Dictionary<long, Gq>();
        foreach (var kv in v)
        {
            var (j, a, b, i, k) = Un(kv.Key);
            Add(r, Key(System.Math.Min(j, a), System.Math.Max(j, a), b, i, k), kv.Value * ca.Eta(j));
            Add(r, Key(System.Math.Min(j, b), System.Math.Max(j, b), a, i, k), -(kv.Value * ca.Eta(j)));
        }
        return r;
    }

    /// <summary>The ordered (antisymmetric in ab) form of the tensor.</summary>
    public static Dictionary<long, Gq> Full(Dictionary<long, Gq> v)
    {
        var r = new Dictionary<long, Gq>();
        foreach (var kv in v) { var (j, a, b, i, k) = Un(kv.Key); r[Key(j, a, b, i, k)] = kv.Value; r[Key(j, b, a, i, k)] = -kv.Value; }
        return r;
    }

    /// <summary>
    /// Symbol transpose under the pairing B(s,t) = sum_j eta^jj (scalar part of s_j t_j):
    /// (T^T)_j^{ab}(I,K) = eta_j eta_b T_b^{aj}(K,I). Returns T^T + sign * T on ordered keys.
    /// </summary>
    public static Dictionary<long, Gq> TransposePlus(Ca ca, Dictionary<long, Gq> v, int sign)
    {
        var full = Full(v);
        var r = new Dictionary<long, Gq>();
        foreach (var kv in full)
        {
            var (j, a, b, i, k) = Un(kv.Key);
            Add(r, Key(b, a, j, k, i), kv.Value * (ca.Eta(j) * ca.Eta(b)));
            Add(r, kv.Key, kv.Value * sign);
        }
        return r;
    }

    /// <summary>
    /// Defect of equivariance under the generator 2 S_cd = g_c g_d (c less than d): O(delta F) - delta(O(F)), where
    /// delta acts by the commutator with g_c g_d on the algebra and by rho on each lower index,
    /// (rho t)_d = -2 eta_d t_c, (rho t)_c = +2 eta_c t_d (the action that leaves the tensor g_j invariant).
    /// vsign = -1 reverses rho (negative control).
    /// </summary>
    public static Dictionary<long, Gq> EquivDefect(Ca ca, Dictionary<long, Gq> v, int c, int d, int vsign = 1)
    {
        int bl = (1 << c) | (1 << d);
        long vdc = -2 * ca.Eta(d) * vsign, vcd = 2 * ca.Eta(c) * vsign;      // V[d,c], V[c,d]
        var r = new Dictionary<long, Gq>();
        foreach (var kv in v)
        {
            var (j, a, b, i, k) = Un(kv.Key); Gq x = kv.Value;
            int s1 = ca.Sgn(bl, i) - ca.Sgn(i, bl);          // [B, e_I] = s1 e_(B^I)
            if (s1 != 0) Add(r, Key(j, a, b, bl ^ i, k), x * (-s1));
            int s2 = ca.Sgn(k, bl) - ca.Sgn(bl, k);          // [e_K, B] = s2 e_(K^B)
            if (s2 != 0) Add(r, Key(j, a, b, i, k ^ bl), x * s2);
            // O(rho F)_j: (rho F)_ab = V[a,l] F_lb + V[b,l] F_al
            var u = new SB(i, 1); var w = new SB(k, 1);
            if (a == d) Term(r, j, c, b, u, w, x * vdc);
            if (a == c) Term(r, j, d, b, u, w, x * vcd);
            if (b == d) Term(r, j, a, c, u, w, x * vdc);
            if (b == c) Term(r, j, a, d, u, w, x * vcd);
            // -(rho T)_j: component d receives -V[d,c] T_c, component c receives -V[c,d] T_d
            if (j == c) Add(r, Key(d, a, b, i, k), x * (-vdc));
            if (j == d) Add(r, Key(c, a, b, i, k), x * (-vcd));
        }
        return r;
    }
}

/// <summary>Univariate polynomials with BigInteger coefficients (index = power).</summary>
public static class Up
{
    public static BigInteger[] Mul(BigInteger[] a, BigInteger[] b)
    {
        var r = new BigInteger[a.Length + b.Length - 1];
        for (int i = 0; i < a.Length; i++) { if (a[i].IsZero) continue; for (int j = 0; j < b.Length; j++) r[i + j] += a[i] * b[j]; }
        return r;
    }
    public static BigInteger[] Pow(BigInteger[] a, int e)
    {
        BigInteger[] r = [BigInteger.One]; var b = a;
        while (e > 0) { if ((e & 1) != 0) r = Mul(r, b); e >>= 1; if (e > 0) b = Mul(b, b); }
        return r;
    }
    public static bool Same(BigInteger[] a, BigInteger[] b)
    {
        int n = System.Math.Max(a.Length, b.Length);
        for (int i = 0; i < n; i++) if ((i < a.Length ? a[i] : BigInteger.Zero) != (i < b.Length ? b[i] : BigInteger.Zero)) return false;
        return true;
    }
    public static BigInteger[] Neg(BigInteger[] a) => a.Select(x => -x).ToArray();

    /// <summary>det(t I + A) for an integer matrix, by the Faddeev-LeVerrier recursion (exact; every division is exact).</summary>
    public static BigInteger[] CharPlus(BigInteger[,] a)
    {
        int n = a.GetLength(0);
        // det(t I - B) = sum_k c_k t^(n-k), c_0 = 1, M_1 = I, c_k = -(1/k) tr(B M_k), M_(k+1) = B M_k + c_k I; here B = -A
        var bm = new BigInteger[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) bm[i, j] = -a[i, j];
        var m = new BigInteger[n, n];
        for (int i = 0; i < n; i++) m[i, i] = BigInteger.One;
        var coef = new BigInteger[n + 1]; coef[n] = BigInteger.One;
        for (int k = 1; k <= n; k++)
        {
            var bmk = new BigInteger[n, n];
            for (int i = 0; i < n; i++)
                for (int l = 0; l < n; l++)
                {
                    var f = bm[i, l]; if (f.IsZero) continue;
                    for (int j = 0; j < n; j++) if (!m[l, j].IsZero) bmk[i, j] += f * m[l, j];
                }
            BigInteger tr = BigInteger.Zero;
            for (int i = 0; i < n; i++) tr += bmk[i, i];
            var ck = BigInteger.DivRem(-tr, k, out var rem);
            if (!rem.IsZero) throw new InvalidOperationException("inexact division in the characteristic polynomial");
            coef[n - k] = ck;
            for (int i = 0; i < n; i++) bmk[i, i] += ck;
            m = bmk;
        }
        return coef;
    }

    /// <summary>Exact determinant of an integer matrix (fraction-free elimination).</summary>
    public static BigInteger Det(BigInteger[,] src)
    {
        int n = src.GetLength(0);
        var a = (BigInteger[,])src.Clone();
        BigInteger prev = BigInteger.One; int sign = 1;
        for (int k = 0; k < n - 1; k++)
        {
            if (a[k, k].IsZero)
            {
                int p = -1;
                for (int i = k + 1; i < n; i++) if (!a[i, k].IsZero) { p = i; break; }
                if (p < 0) return BigInteger.Zero;
                for (int j = 0; j < n; j++) (a[k, j], a[p, j]) = (a[p, j], a[k, j]);
                sign = -sign;
            }
            for (int i = k + 1; i < n; i++)
                for (int j = k + 1; j < n; j++)
                    a[i, j] = (a[i, j] * a[k, k] - a[i, k] * a[k, j]) / prev;
            prev = a[k, k];
        }
        return sign * a[n - 1, n - 1];
    }
}
