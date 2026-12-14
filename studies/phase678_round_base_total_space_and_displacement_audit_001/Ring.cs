// Phase678 - exact coefficient rings. (1) Rq: the rationals. (2) P: the parameter ring
//     Q[s^+-1, d1^+-1, d2^+-1, d3^+-1, d4^+-1, L^+-1, K, lam, W] / (W (4 lam - 1) - 1),
// stored in the normal form "no monomial contains both lam and W" (the monomials lam^k, W^k are a basis of
// Q[lam, 1/(4 lam - 1)] by partial fractions), so that two elements are equal exactly when their difference has
// no term. No fraction field and no polynomial common-divisor computation is needed anywhere.
// (3) Zc: Z[c]/(c^2 - omega), omega = +1 or -1, for the formal normalised volume element.
using System.Numerics;
using System.Text;
using P665;

namespace P678;

public interface IR<T> where T : IR<T>
{
    static abstract T operator +(T a, T b);
    static abstract T operator -(T a, T b);
    static abstract T operator -(T a);
    static abstract T operator *(T a, T b);
    static abstract T Of(Q q);
    bool IsZero { get; }
}

public readonly struct Rq : IR<Rq>, IEquatable<Rq>
{
    public readonly Q V;
    public Rq(Q v) { V = v; }
    public static Rq Of(Q q) => new(q);
    public bool IsZero => V.IsZero;
    public static Rq operator +(Rq a, Rq b) => new(a.V + b.V);
    public static Rq operator -(Rq a, Rq b) => new(a.V - b.V);
    public static Rq operator -(Rq a) => new(-a.V);
    public static Rq operator *(Rq a, Rq b) => new(a.V * b.V);
    public bool Equals(Rq o) => V == o.V;
    public override bool Equals(object? obj) => obj is Rq o && Equals(o);
    public override int GetHashCode() => V.GetHashCode();
    public override string ToString() => V.ToString();
}

public readonly struct P : IR<P>, IEquatable<P>
{
    public const int FS = 0, FD = 1, FL = 5, FK = 6, FLam = 7;   // fields: s, d1..d4 (1..4), L, K, lam (positive exponent) or W (negative)
    public static readonly string[] Names = { "s", "d1", "d2", "d3", "d4", "L", "K" };
    const ulong OffAll = 0x8080808080808080UL, LowMask = 0x00FFFFFFFFFFFFFFUL, OffLow = 0x0080808080808080UL;
    const int MaxRed = 14;
    readonly Dictionary<ulong, Q>? _t;
    P(Dictionary<ulong, Q>? t) { _t = t is { Count: > 0 } ? t : null; }

    /// <summary>lam^a W^b in normal form, from lam W = (1 + W)/4.</summary>
    static readonly (int e, Q c)[,][] RedTable = MakeRed();
    static (int e, Q c)[,][] MakeRed()
    {
        var r = new (int e, Q c)[MaxRed + 1, MaxRed + 1][];
        var quarter = Q.F(1, 4);
        for (int a = 0; a <= MaxRed; a++)
            for (int b = 0; b <= MaxRed; b++)
            {
                if (a == 0) { r[a, b] = new[] { (-b, Q.One) }; continue; }
                if (b == 0) { r[a, b] = new[] { (a, Q.One) }; continue; }
                var acc = new SortedDictionary<int, Q>();
                foreach (var src in new[] { r[a - 1, b - 1], r[a - 1, b] })
                    foreach (var (e, c) in src) { var v = (acc.TryGetValue(e, out var o) ? o : Q.Zero) + quarter * c; if (v.IsZero) acc.Remove(e); else acc[e] = v; }
                r[a, b] = acc.Select(kv => (kv.Key, kv.Value)).ToArray();
            }
        return r;
    }

    public bool IsZero => _t is null;
    public int TermCount => _t?.Count ?? 0;
    public static P Of(Q q) => q.IsZero ? default : new(new Dictionary<ulong, Q> { [OffAll] = q });
    public static implicit operator P(int v) => Of(v);
    public static implicit operator P(Q v) => Of(v);
    static ulong Key(int field, int e) => unchecked(OffAll + (ulong)((long)e << (8 * field)));
    /// <summary>The monomial (variable of the given field)^e; field FLam with e &gt; 0 is lam^e, with e &lt; 0 is W^(-e).</summary>
    public static P Var(int field, int e = 1) => new(new Dictionary<ulong, Q> { [Key(field, e)] = Q.One });
    public static P S => Var(FS); public static P L => Var(FL); public static P K => Var(FK); public static P Lam => Var(FLam); public static P W => Var(FLam, -1);
    public static P D(int i, int e = 1) => Var(FD + i, e);

    static void AddTo(Dictionary<ulong, Q> t, ulong k, Q c)
    {
        if (t.TryGetValue(k, out var o)) { var v = o + c; if (v.IsZero) t.Remove(k); else t[k] = v; }
        else if (!c.IsZero) t[k] = c;
    }
    public static P operator +(P a, P b)
    {
        if (a._t is null) return b; if (b._t is null) return a;
        var t = new Dictionary<ulong, Q>(a._t); foreach (var (k, c) in b._t) AddTo(t, k, c); return new(t);
    }
    public static P operator -(P a)
    {
        if (a._t is null) return a; var t = new Dictionary<ulong, Q>(a._t.Count); foreach (var (k, c) in a._t) t[k] = -c; return new(t);
    }
    public static P operator -(P a, P b)
    {
        if (b._t is null) return a; if (a._t is null) return -b;
        var t = new Dictionary<ulong, Q>(a._t); foreach (var (k, c) in b._t) AddTo(t, k, -c); return new(t);
    }
    public static P operator *(P a, P b)
    {
        if (a._t is null || b._t is null) return default;
        var t = new Dictionary<ulong, Q>();
        foreach (var (ka, ca) in a._t)
            foreach (var (kb, cb) in b._t)
            {
                ulong low = (ka & LowMask) + (kb & LowMask) - OffLow;
                for (int f = 0; f < 7; f++) { int by = (int)((low >> (8 * f)) & 0xFF); if (by < 24 || by > 232) throw new InvalidOperationException("exponent out of the packed range"); }
                int ea = (int)(ka >> 56) - 128, eb = (int)(kb >> 56) - 128; var c = ca * cb;
                if ((ea >= 0 && eb >= 0) || (ea <= 0 && eb <= 0))
                {
                    int e = ea + eb; if (e < -100 || e > 100) throw new InvalidOperationException("exponent out of the packed range");
                    AddTo(t, low | ((ulong)(e + 128) << 56), c);
                }
                else
                {
                    int pl = Math.Max(ea, eb), pw = -Math.Min(ea, eb); if (pl > MaxRed || pw > MaxRed) throw new InvalidOperationException("reduction table too small");
                    foreach (var (e, q) in RedTable[pl, pw]) AddTo(t, low | ((ulong)(e + 128) << 56), c * q);
                }
            }
        return new(t);
    }
    public static bool operator ==(P a, P b) => (a - b).IsZero;
    public static bool operator !=(P a, P b) => !(a == b);
    public bool Equals(P o) => this == o;
    public override bool Equals(object? obj) => obj is P o && this == o;
    public override int GetHashCode() => TermCount;

    public IEnumerable<(int[] e, Q c)> Terms()
    {
        if (_t is null) yield break;
        foreach (var (k, c) in _t) { var e = new int[8]; for (int f = 0; f < 8; f++) e[f] = (int)((k >> (8 * f)) & 0xFF) - 128; yield return (e, c); }
    }
    static Q PowQ(Q x, int e) { if (e < 0) { x = Q.One / x; e = -e; } var r = Q.One; for (int i = 0; i < e; i++) r *= x; return r; }
    /// <summary>Value at rational parameters v = (s, d1, d2, d3, d4, L, K, lam); W is 1/(4 lam - 1).</summary>
    public Q Eval(Q[] v)
    {
        var w = Q.One / ((Q)4 * v[7] - Q.One); var sum = Q.Zero;
        foreach (var (e, c) in Terms())
        {
            var m = c; for (int f = 0; f < 7; f++) if (e[f] != 0) m *= PowQ(v[f], e[f]);
            if (e[7] > 0) m *= PowQ(v[7], e[7]); else if (e[7] < 0) m *= PowQ(w, -e[7]);
            sum += m;
        }
        return sum;
    }
    /// <summary>Substitute a rational value for one of the fields 0..6.</summary>
    public P Sub(int field, Q val)
    {
        if (_t is null) return this; var t = new Dictionary<ulong, Q>();
        foreach (var (k, c) in _t) { int e = (int)((k >> (8 * field)) & 0xFF) - 128; ulong k2 = (k & ~(0xFFUL << (8 * field))) | (0x80UL << (8 * field)); AddTo(t, k2, c * PowQ(val, e)); }
        return new(t);
    }
    /// <summary>Substitute a rational value for lam (and the matching value for W).</summary>
    public P SubLam(Q lam)
    {
        if (_t is null) return this; var w = Q.One / ((Q)4 * lam - Q.One); var t = new Dictionary<ulong, Q>();
        foreach (var (k, c) in _t) { int e = (int)(k >> 56) - 128; ulong k2 = (k & LowMask) | (0x80UL << 56); AddTo(t, k2, c * (e >= 0 ? PowQ(lam, e) : PowQ(w, -e))); }
        return new(t);
    }
    public bool IsConstant(out Q value) { value = Q.Zero; if (_t is null) return true; if (_t.Count == 1 && _t.TryGetValue(OffAll, out var c)) { value = c; return true; } return false; }
    public override string ToString()
    {
        if (_t is null) return "0";
        var sb = new StringBuilder(); bool first = true;
        foreach (var (k, c) in _t.OrderByDescending(kv => kv.Key))
        {
            var mono = new StringBuilder();
            for (int f = 0; f < 8; f++)
            {
                int e = (int)((k >> (8 * f)) & 0xFF) - 128; if (e == 0) continue;
                string name = f < 7 ? Names[f] : e > 0 ? "lam" : "W"; int ae = f < 7 ? e : Math.Abs(e);
                if (mono.Length > 0) mono.Append(' '); mono.Append(ae == 1 ? name : $"{name}^{ae}");
            }
            var ac = c.Sign < 0 ? -c : c; string cs = ac == Q.One && mono.Length > 0 ? "" : ac.D.IsOne ? ac.ToString() : $"({ac})";
            sb.Append(first ? (c.Sign < 0 ? "-" : "") : (c.Sign < 0 ? " - " : " + ")); sb.Append(cs); if (cs.Length > 0 && mono.Length > 0) sb.Append(' '); sb.Append(mono); first = false;
        }
        return sb.ToString();
    }
}

public interface IOmegaSign { static abstract int Omega { get; } }
public readonly struct OmegaPlus : IOmegaSign { public static int Omega => 1; }
public readonly struct OmegaMinus : IOmegaSign { public static int Omega => -1; }

public static class Ints
{
    /// <summary>Exact square root of a non-negative integer, or null if it is not a perfect square.</summary>
    public static BigInteger? ExactSqrt(BigInteger n)
    {
        if (n.Sign < 0) return null; if (n.IsZero) return BigInteger.Zero;
        var x = BigInteger.One << (int)((n.GetBitLength() + 1) / 2);                       // integer Newton iteration from above
        while (true) { var y = (x + n / x) >> 1; if (y >= x) break; x = y; }
        for (var c = x - 2; c <= x + 2; c++) if (c.Sign >= 0 && c * c == n) return c;
        return null;
    }
    public static Q? ExactSqrt(Q q) { var a = ExactSqrt(q.N); var b = ExactSqrt(q.D); return a is null || b is null ? null : new Q(a.Value, b.Value); }
}
