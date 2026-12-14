// Phase675 - small exact algebra used by the audit: multivariate polynomials over the rationals, Laurent polynomials in
// one variable, the bivariate block polynomials R(Z, W) (Z = 4 s~^2, W = 32 xi), factor lists and isolating intervals.
// Exact arithmetic only (BigInteger / rationals); nothing here uses floating point.
using System.Numerics;
using P665;
using P666;
using P674;

namespace P675;

/// <summary>Polynomials in up to ten variables over Q; a monomial is packed with six bits per exponent.</summary>
public sealed class MPoly
{
    const int Bits = 6;
    public readonly Dictionary<ulong, Q> T;
    public MPoly() { T = new(); }
    MPoly(Dictionary<ulong, Q> t) { T = t; }
    public static MPoly C(Q c) { var p = new MPoly(); if (!c.IsZero) p.T[0] = c; return p; }
    public static MPoly V(int v) { var p = new MPoly(); p.T[1UL << (Bits * v)] = Q.One; return p; }
    public static implicit operator MPoly(int c) => C(c);
    public static implicit operator MPoly(Q c) => C(c);
    static int Exp(ulong k, int v) => (int)((k >> (Bits * v)) & 63UL);
    public bool IsZero => T.Count == 0;
    public static MPoly operator +(MPoly a, MPoly b)
    {
        var t = new Dictionary<ulong, Q>(a.T);
        foreach (var (k, c) in b.T) { var s = t.TryGetValue(k, out var o) ? o + c : c; if (s.IsZero) t.Remove(k); else t[k] = s; }
        return new(t);
    }
    public static MPoly operator *(Q c, MPoly a) { var t = new Dictionary<ulong, Q>(); if (!c.IsZero) foreach (var (k, v) in a.T) t[k] = c * v; return new(t); }
    public static MPoly operator -(MPoly a) => ((Q)(-1)) * a;
    public static MPoly operator -(MPoly a, MPoly b) => a + (-b);
    public static MPoly operator *(MPoly a, MPoly b)
    {
        var t = new Dictionary<ulong, Q>();
        foreach (var (ka, ca) in a.T) foreach (var (kb, cb) in b.T)
            {
                for (int v = 0; v < 10; v++) if (Exp(ka, v) + Exp(kb, v) > 63) throw new InvalidOperationException("exponent overflow");
                ulong k = ka + kb; var s = t.TryGetValue(k, out var o) ? o + ca * cb : ca * cb; if (s.IsZero) t.Remove(k); else t[k] = s;
            }
        return new(t);
    }
    public MPoly Pow(int e) { MPoly r = 1; for (int i = 0; i < e; i++) r = r * this; return r; }
    public MPoly Diff(int v)
    {
        var t = new Dictionary<ulong, Q>();
        foreach (var (k, c) in T) { int e = Exp(k, v); if (e > 0) t[k - (1UL << (Bits * v))] = c * (Q)e; }
        return new(t);
    }
    public Q Eval(Q[] pt)
    {
        Q s = Q.Zero;
        foreach (var (k, c) in T) { var m = c; for (int v = 0; v < pt.Length; v++) { int e = Exp(k, v); for (int i = 0; i < e; i++) m *= pt[v]; } s += m; }
        return s;
    }
    /// <summary>Substitution of polynomials for some of the variables.</summary>
    public MPoly Compose(Dictionary<int, MPoly> map)
    {
        MPoly r = 0;
        foreach (var (k, c) in T)
        {
            MPoly m = C(c);
            for (int v = 0; v < 10; v++) { int e = Exp(k, v); if (e == 0) continue; m = m * (map.TryGetValue(v, out var img) ? img : V(v)).Pow(e); }
            r = r + m;
        }
        return r;
    }
    public bool Same(MPoly o) => (this - o).IsZero;
    public int Deg(int v) => T.Count == 0 ? -1 : T.Keys.Max(k => Exp(k, v));
    /// <summary>Coefficient of (variable v)^e as a polynomial in the other variables.</summary>
    public MPoly Coef(int v, int e)
    {
        var t = new Dictionary<ulong, Q>();
        foreach (var (k, c) in T) if (Exp(k, v) == e) t[k - ((ulong)e << (Bits * v))] = c;
        return new(t);
    }
    public string Str(params string[] names)
    {
        if (IsZero) return "0";
        var parts = new List<string>();
        foreach (var (k, c) in T.OrderByDescending(kv => kv.Key))
        {
            var mono = new List<string>();
            for (int v = 0; v < names.Length; v++) { int e = Exp(k, v); if (e == 1) mono.Add(names[v]); else if (e > 1) mono.Add($"{names[v]}^{e}"); }
            parts.Add(mono.Count == 0 ? $"({c})" : $"({c}) {string.Join(" ", mono)}");
        }
        return string.Join(" + ", parts);
    }
}

/// <summary>Laurent polynomials over Q in one variable w (used with w = z^(1/2)).</summary>
public sealed class Lau
{
    public readonly SortedDictionary<int, Q> T = new();
    public static Lau Mono(Q c, int e) { var l = new Lau(); if (!c.IsZero) l.T[e] = c; return l; }
    public static Lau operator +(Lau a, Lau b) { var r = new Lau(); foreach (var (e, c) in a.T) r.T[e] = c; foreach (var (e, c) in b.T) { var s = r.T.TryGetValue(e, out var o) ? o + c : c; if (s.IsZero) r.T.Remove(e); else r.T[e] = s; } return r; }
    public static Lau operator *(Lau a, Lau b) { var r = new Lau(); foreach (var (ea, ca) in a.T) foreach (var (eb, cb) in b.T) { var s = r.T.TryGetValue(ea + eb, out var o) ? o + ca * cb : ca * cb; if (s.IsZero) r.T.Remove(ea + eb); else r.T[ea + eb] = s; } return r; }
    public static Lau operator -(Lau a, Lau b) => a + Mono(-1, 0) * b;
    public bool IsZero => T.Count == 0;
    /// <summary>d/dz with z = w^2: d(w^e)/dz = (e/2) w^(e-2).</summary>
    public Lau DzOfWSquared() { var r = new Lau(); foreach (var (e, c) in T) if (e != 0) r.T[e - 2] = c * new Q(e, 2); return r; }
}

/// <summary>Integer polynomials in two variables, R = sum C[i][k] Z^i W^k, with the monic divisors
/// B_k = (Z + k^2 - W)^2 - 4 k^2 Z = 16 ((s - k/2)^2 - 8 xi)((s + k/2)^2 - 8 xi) at Z = 4 s^2, W = 32 xi.</summary>
public static class Biv
{
    public static BigInteger[] Add(BigInteger[] a, BigInteger[] b, int sign) { var r = new BigInteger[Math.Max(a.Length, b.Length)]; for (int i = 0; i < a.Length; i++) r[i] = a[i]; for (int i = 0; i < b.Length; i++) r[i] += sign * b[i]; return r; }
    public static BigInteger[][] Shifted(int k)
    {
        BigInteger k2 = k * k;
        return new[] { new BigInteger[] { k2 * k2, -2 * k2, 1 }, new BigInteger[] { -2 * k2, -2 }, new BigInteger[] { 1 } };
    }
    /// <summary>R / B_k when the division is exact, otherwise null.</summary>
    public static BigInteger[][]? DivByShifted(BigInteger[][] R, int k)
    {
        var b = Shifted(k); int dz = R.Length - 1; if (dz < 2) return null;
        var r = R.Select(x => (BigInteger[])x.Clone()).ToArray(); var q = new BigInteger[dz - 1][];
        for (int i = dz; i >= 2; i--)
        {
            var qi = ZP.Trim(r[i]); q[i - 2] = qi; if (qi.Length == 0) continue;
            r[i - 1] = Add(r[i - 1], ZP.Mul(qi, b[1]), -1); r[i - 2] = Add(r[i - 2], ZP.Mul(qi, b[0]), -1); r[i] = Array.Empty<BigInteger>();
        }
        return ZP.Trim(r[0]).Length == 0 && ZP.Trim(r[1]).Length == 0 ? q : null;
    }
    public static BigInteger[][] Mul(BigInteger[][] a, BigInteger[][] b)
    {
        var r = new BigInteger[a.Length + b.Length - 1][]; for (int i = 0; i < r.Length; i++) r[i] = Array.Empty<BigInteger>();
        for (int i = 0; i < a.Length; i++) for (int j = 0; j < b.Length; j++) { if (a[i].Length == 0 || b[j].Length == 0) continue; r[i + j] = Add(r[i + j], ZP.Mul(a[i], b[j]), 1); }
        return r;
    }
    public static BigInteger[][] Pow(BigInteger[][] a, int e) { var r = new[] { new[] { BigInteger.One } }; for (int i = 0; i < e; i++) r = Mul(r, a); return r; }
    public static bool Same(BigInteger[][] a, BigInteger[][] b) { if (a.Length != b.Length) return false; for (int i = 0; i < a.Length; i++) if (!ZP.Same(a[i], b[i])) return false; return true; }
    public static BigInteger[][] Scale(BigInteger[][] a, BigInteger c) => a.Select(x => ZP.Scale(x, c)).ToArray();
    public static BigInteger[][] Primitive(BigInteger[][] a)
    {
        BigInteger g = 0; foreach (var row in a) foreach (var x in row) g = Mp.Gd(g, x);
        int top = a.Length - 1; while (top > 0 && ZP.Trim(a[top]).Length == 0) top--;
        var lead = ZP.Trim(a[top]); if (lead.Length > 0 && lead[^1].Sign < 0) g = -g;
        return a.Take(top + 1).Select(row => ZP.Trim(row).Select(x => x / g).ToArray()).ToArray();
    }
    public static int DegW(BigInteger[][] a) => a.Max(r => ZP.Trim(r).Length - 1);
    /// <summary>The integer polynomial in Z (primitive) at the rational value W = w.</summary>
    public static BigInteger[] AtW(BigInteger[][] R, Q w)
    {
        int dw = DegW(R); var pn = new BigInteger[dw + 1]; var pd = new BigInteger[dw + 1]; pn[0] = 1; pd[0] = 1;
        for (int k = 1; k <= dw; k++) { pn[k] = pn[k - 1] * w.N; pd[k] = pd[k - 1] * w.D; }
        var res = new BigInteger[R.Length];
        for (int i = 0; i < R.Length; i++) { BigInteger s = 0; var row = R[i]; for (int k = 0; k < row.Length; k++) if (!row[k].IsZero) s += row[k] * pn[k] * pd[dw - k]; res[i] = s; }
        return ZP.Primitive(res);
    }
}

public sealed record FactorEntry(BigInteger[] F, int Mult, string? Cert, List<(Q lo, Q hi)> RealRoots);

public static class Roots
{
    static readonly Q Half = Q.F(1, 2);
    /// <summary>Disjoint isolating intervals (lo, hi] of width below eps for the real roots of a squarefree integer polynomial without rational roots at the dyadic points visited.</summary>
    public static List<(Q lo, Q hi)> Isolate(BigInteger[] sqf, Q eps)
    {
        var res = new List<(Q, Q)>(); if (sqf.Length <= 1) return res;
        var st = new UPoly.Sturm(ZP.ToU(sqf));
        BigInteger m = 0; foreach (var c in sqf) m = BigInteger.Max(m, BigInteger.Abs(c));
        Q bound = new Q(m, BigInteger.Abs(sqf[^1])) + (Q)2;
        BigInteger b2 = 1; while (new Q(b2, 1) < bound) b2 *= 2;
        var stack = new Stack<(Q lo, Q hi, int cnt)>(); Q lo0 = new Q(-b2, 1), hi0 = new Q(b2, 1);
        int total = st.Count(lo0, hi0); if (total > 0) stack.Push((lo0, hi0, total));
        while (stack.Count > 0)
        {
            var (lo, hi, cnt) = stack.Pop();
            if (cnt == 1 && hi - lo < eps) { res.Add((lo, hi)); continue; }
            var mid = (lo + hi) * Half; if (ZP.SignAt(sqf, mid) == 0) throw new InvalidOperationException("a bisection point is a root");
            int left = st.Count(lo, mid); if (left > 0) stack.Push((lo, mid, left)); if (cnt - left > 0) stack.Push((mid, hi, cnt - left));
        }
        res.Sort((a, b) => a.Item1.CompareTo(b.Item1)); return res;
    }
    /// <summary>Decimal string of a rational, truncated toward zero to the given number of digits.</summary>
    public static string Dec(Q q, int digits)
    {
        var p = BigInteger.Pow(10, digits); var v = BigInteger.Abs(q.N) * p / q.D; var s = v.ToString().PadLeft(digits + 1, '0');
        return (q.Sign < 0 ? "-" : "") + s[..^digits] + "." + s[^digits..];
    }
    public static string PolyStr(BigInteger[] f, string v) => string.Join(" ", Enumerable.Range(0, f.Length).Reverse().Where(i => !f[i].IsZero).Select(i => $"{(f[i].Sign >= 0 ? "+" : "-")} {BigInteger.Abs(f[i])}{(i == 0 ? "" : i == 1 ? " " + v : $" {v}^{i}")}"));

    /// <summary>Factor list of a non-zero integer polynomial: rational roots k/unit first (|k| up to 64 unit), then the
    /// squarefree part of the rest through certified irreducible factors. allCertified is false when a factor has no certificate.</summary>
    public static List<FactorEntry> FactorList(BigInteger[] p, int unit, Q eps, out bool allCertified)
    {
        var rest = ZP.Primitive(p); var res = new List<FactorEntry>(); allCertified = true;
        for (int k = -64 * unit; k <= 64 * unit; k++)
        {
            var q = new Q(k, unit); if (res.Any(r => r.F.Length == 2 && new Q(-r.F[0], r.F[1]) == q)) continue; if (ZP.SignAt(rest, q) != 0) continue;
            var lin = new[] { -q.N, q.D }; var (m, rr) = ZP.DivideOut(rest, lin); rest = rr; res.Add(new FactorEntry(lin, m, "linear", new List<(Q, Q)> { (q, q) }));
        }
        if (rest.Length > 1)
        {
            var sq = ZP.SqfPart(rest);
            foreach (var (f, cert) in ZP.Factor(sq))
            {
                var (m, rr) = ZP.DivideOut(rest, f); rest = rr; if (cert == null) allCertified = false;
                res.Add(new FactorEntry(f, m, cert, Isolate(f, eps)));
            }
            if (rest.Length > 1) allCertified = false;
        }
        return res;
    }
}
