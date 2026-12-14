// Phase676 - small exact algebra: univariate polynomials and rational functions over Q (one symbol: the fibre
// parameter, or a Bessel order), formal combinations A(z) S + B(z) C of (sin, cos) or (sinh, cosh) with Laurent
// coefficients, their products, and formal quotients of Gamma functions reduced by the functional equation.
using System.Numerics;
using P665;
using P675;

namespace P676;

public static class Pl
{
    public static Q[] Trim(Q[] a) { int n = a.Length; while (n > 0 && a[n - 1].IsZero) n--; return n == a.Length ? a : a[..n]; }
    public static Q[] Add(Q[] a, Q[] b) { var r = new Q[Math.Max(a.Length, b.Length)]; for (int i = 0; i < r.Length; i++) r[i] = (i < a.Length ? a[i] : Q.Zero) + (i < b.Length ? b[i] : Q.Zero); return Trim(r); }
    public static Q[] Scale(Q[] a, Q c) => Trim(a.Select(x => x * c).ToArray());
    public static Q[] Mul(Q[] a, Q[] b)
    {
        if (a.Length == 0 || b.Length == 0) return Array.Empty<Q>();
        var r = new Q[a.Length + b.Length - 1]; for (int i = 0; i < r.Length; i++) r[i] = Q.Zero;
        for (int i = 0; i < a.Length; i++) for (int j = 0; j < b.Length; j++) r[i + j] += a[i] * b[j];
        return Trim(r);
    }
    public static (Q[] q, Q[] r) DivRem(Q[] a, Q[] b)
    {
        b = Trim(b); if (b.Length == 0) throw new DivideByZeroException();
        var r = (Q[])Trim(a).Clone(); if (r.Length < b.Length) return (Array.Empty<Q>(), r);
        var q = new Q[r.Length - b.Length + 1]; for (int i = 0; i < q.Length; i++) q[i] = Q.Zero;
        for (int k = r.Length - b.Length; k >= 0; k--)
        {
            var c = r[k + b.Length - 1] / b[^1]; q[k] = c;
            if (!c.IsZero) for (int j = 0; j < b.Length; j++) r[k + j] -= c * b[j];
        }
        return (Trim(q), Trim(r));
    }
    /// <summary>Monic common factor of highest degree (Euclid over Q).</summary>
    public static Q[] CommonFactor(Q[] a, Q[] b)
    {
        a = Trim(a); b = Trim(b);
        while (b.Length > 0) { var r = DivRem(a, b).r; a = b; b = r; }
        return a.Length == 0 ? a : Scale(a, Q.One / a[^1]);
    }
    public static Q Eval(Q[] a, Q x) { Q s = Q.Zero; for (int i = a.Length - 1; i >= 0; i--) s = s * x + a[i]; return s; }
    public static string Str(Q[] a, string v)
    {
        if (a.Length == 0) return "0";
        var parts = new List<string>();
        for (int i = a.Length - 1; i >= 0; i--) if (!a[i].IsZero) parts.Add(i == 0 ? $"({a[i]})" : i == 1 ? $"({a[i]}) {v}" : $"({a[i]}) {v}^{i}");
        return string.Join(" + ", parts);
    }
}

/// <summary>Rational function of one symbol over Q, reduced, denominator monic.</summary>
public readonly struct RF : IEquatable<RF>
{
    public readonly Q[] N, D;
    public RF(Q[] n, Q[] d)
    {
        n = Pl.Trim(n); d = Pl.Trim(d); if (d.Length == 0) throw new DivideByZeroException();
        if (n.Length == 0) { N = Array.Empty<Q>(); D = new[] { Q.One }; return; }
        var g = Pl.CommonFactor(n, d); if (g.Length > 1) { n = Pl.DivRem(n, g).q; d = Pl.DivRem(d, g).q; }
        var lc = Q.One / d[^1]; N = Pl.Scale(n, lc); D = Pl.Scale(d, lc);
    }
    public static RF C(Q c) => new(new[] { c }, new[] { Q.One });
    public static readonly RF X = new(new[] { Q.Zero, Q.One }, new[] { Q.One });
    public static implicit operator RF(int c) => C(c);
    public static implicit operator RF(Q c) => C(c);
    public bool IsZero => N.Length == 0;
    public static RF operator +(RF a, RF b) => new(Pl.Add(Pl.Mul(a.N, b.D), Pl.Mul(b.N, a.D)), Pl.Mul(a.D, b.D));
    public static RF operator -(RF a) => new(Pl.Scale(a.N, -1), a.D);
    public static RF operator -(RF a, RF b) => a + (-b);
    public static RF operator *(RF a, RF b) => new(Pl.Mul(a.N, b.N), Pl.Mul(a.D, b.D));
    public static RF operator /(RF a, RF b) => new(Pl.Mul(a.N, b.D), Pl.Mul(a.D, b.N));
    public static bool operator ==(RF a, RF b) => (a - b).IsZero;
    public static bool operator !=(RF a, RF b) => !(a == b);
    public bool Equals(RF o) => this == o;
    public override bool Equals(object? o) => o is RF r && this == r;
    public override int GetHashCode() => N.Length * 31 + D.Length;
    public Q At(Q x) => Pl.Eval(N, x) / Pl.Eval(D, x);
    public string Str(string v) => D.Length == 1 ? Pl.Str(N, v) : $"[{Pl.Str(N, v)}] / [{Pl.Str(D, v)}]";
    /// <summary>Real points where the sign can change: rational zeros of numerator and denominator when both are of degree at most one.</summary>
    public List<Q> LinearBreaks()
    {
        var l = new List<Q>(); foreach (var p in new[] { N, D }) { if (p.Length > 2) throw new InvalidOperationException("degree above one"); if (p.Length == 2) l.Add(-p[0] / p[1]); }
        return l.Distinct().OrderBy(x => x).ToList();
    }
}

public static class RM
{
    public static RF Bil(RF[,] g, RF[] u, RF[] v) { RF s = 0; int n = u.Length; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) s += u[i] * g[i, j] * v[j]; return s; }
    public static RF[] V(params int[] c) => c.Select(x => (RF)x).ToArray();
    public static RF Det(RF[,] src)
    {
        int n = src.GetLength(0); var a = (RF[,])src.Clone(); RF det = 1;
        for (int c = 0; c < n; c++)
        {
            int p = -1; for (int r = c; r < n; r++) if (!a[r, c].IsZero) { p = r; break; }
            if (p < 0) return 0;
            if (p != c) { for (int j = 0; j < n; j++) (a[p, j], a[c, j]) = (a[c, j], a[p, j]); det = -det; }
            det *= a[c, c];
            for (int r = c + 1; r < n; r++) { var f = a[r, c] / a[c, c]; if (f.IsZero) continue; for (int j = c; j < n; j++) a[r, j] -= f * a[c, j]; }
        }
        return det;
    }
    /// <summary>Inverse fibre form on the exponents: G = 1 + mu' 1 1^T, mu' = lam / (1 - n lam).</summary>
    public static RF[,] G(int n) { var mu = RF.X / (1 - (RF)n * RF.X); var g = new RF[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) g[i, j] = (i == j ? (RF)1 : (RF)0) + mu; return g; }
    public static RF[] Rho(int n) => Enumerable.Range(1, n).Select(i => (RF)new Q(2 * i - 2 - n, 2)).ToArray();
    public static RF[][] Alpha(int n) => Enumerable.Range(0, n).Select(i => Enumerable.Range(0, n).Select(j => (RF)(j == i ? 1 : j == i + 1 ? -1 : 0)).ToArray()).ToArray();
}

/// <summary>A(z) S + B(z) C with Laurent polynomials A, B; (S, C) = (sin z, cos z) or, if Hyp, (sinh z, cosh z).</summary>
public sealed class Tg
{
    public readonly Lau A, B; public readonly bool Hyp;
    public Tg(Lau a, Lau b, bool hyp = false) { A = a; B = b; Hyp = hyp; }
    public static Lau L(Q c, int e = 0) => Lau.Mono(c, e);
    public static Lau Neg(Lau a) => L(-1) * a;
    public static Lau DL(Lau a) { var r = new Lau(); foreach (var (e, c) in a.T) if (e != 0) r.T[e - 1] = c * (Q)e; return r; }
    public static Tg operator +(Tg x, Tg y) => new(x.A + y.A, x.B + y.B, x.Hyp);
    public static Tg operator -(Tg x, Tg y) => new(x.A - y.A, x.B - y.B, x.Hyp);
    public Tg Mul(Lau l) => new(l * A, l * B, Hyp);
    public Tg Dz() => new(DL(A) + (Hyp ? B : Neg(B)), DL(B) + A, Hyp);
    public Tg Theta() => Dz().Mul(L(1, 1));                                    // z d/dz
    public bool IsZero => A.IsZero && B.IsZero;
    /// <summary>((z d/dz - 1/2)^2 - nu^2 + sgn z^2) g: zero iff z^(-1/2) g solves (z d_z)^2 f = (nu^2 - sgn z^2) f.</summary>
    public Tg BesselDefect(Q nuSquared, int sgn)
    {
        Tg Step(Tg x) => x.Theta() - x.Mul(L(Q.F(1, 2)));
        return Step(Step(this)) - Mul(L(nuSquared)) + Mul(L(sgn, 2));
    }
    public static int MaxExp(Lau a) => a.T.Count == 0 ? int.MinValue : a.T.Keys.Max();
    public static int MinExp(Lau a) => a.T.Count == 0 ? int.MaxValue : a.T.Keys.Min();
    public static Q Coef(Lau a, int e) => a.T.TryGetValue(e, out var c) ? c : Q.Zero;
}

/// <summary>U + Cc cos 2z + Ss sin 2z with Laurent coefficients: products of two oscillating combinations.</summary>
public sealed class Q3
{
    public readonly Lau U, Cc, Ss;
    public Q3(Lau u, Lau c, Lau s) { U = u; Cc = c; Ss = s; }
    public static Q3 Prod(Tg x, Tg y)
    {
        if (x.Hyp || y.Hyp) throw new InvalidOperationException();
        var h = Tg.L(Q.F(1, 2));
        return new(h * (x.A * y.A + x.B * y.B), h * (x.B * y.B - x.A * y.A), h * (x.A * y.B + x.B * y.A));
    }
    public static Q3 operator -(Q3 a, Q3 b) => new(a.U - b.U, a.Cc - b.Cc, a.Ss - b.Ss);
    public Q3 Mul(Lau l) => new(l * U, l * Cc, l * Ss);
    public Q3 Dz() => new(Tg.DL(U), Tg.DL(Cc) + Tg.L(2) * Ss, Tg.DL(Ss) - Tg.L(2) * Cc);
    public bool IsZero => U.IsZero && Cc.IsZero && Ss.IsZero;
}

/// <summary>Formal product of Gamma(nu + beta)^e and Gamma(beta)^e (beta rational), reduced by Gamma(x + 1) = x Gamma(x) to
/// prefactor(nu) * Gamma(1/2)^h * prod Gamma(nu + beta0)^e with beta0 in (0, 1]. A pole in a denominator gives the value zero.</summary>
public sealed class GammaQuot
{
    public RF Pref = 1; public int HalfPow; public bool Zero; public readonly Dictionary<Q, int> Open = new();
    public GammaQuot Times(Q c, int e = 1) { Pref = e > 0 ? Pref * (RF)c : Pref / (RF)c; return this; }
    public GammaQuot GammaNuPlus(Q beta, int e)
    {
        var one = Q.One;
        while (beta > one) { beta -= one; var f = RF.X + (RF)beta; Pref = e > 0 ? Pref * f : Pref / f; }
        while (!(beta > Q.Zero)) { var f = RF.X + (RF)beta; Pref = e > 0 ? Pref / f : Pref * f; beta += one; }
        Open[beta] = (Open.TryGetValue(beta, out var o) ? o : 0) + e; if (Open[beta] == 0) Open.Remove(beta);
        return this;
    }
    public GammaQuot GammaConst(Q beta, int e)
    {
        var one = Q.One;
        if (beta.D.IsOne)
        {
            if (!(beta > Q.Zero)) { if (e < 0) { Zero = true; return this; } throw new InvalidOperationException("pole in a numerator"); }
            while (beta > one) { beta -= one; Pref = e > 0 ? Pref * (RF)beta : Pref / (RF)beta; }
            return this;                                                         // Gamma(1) = 1
        }
        if (beta.D != new BigInteger(2)) throw new InvalidOperationException("only integers and half-integers");
        var half = Q.F(1, 2);
        while (beta > half) { beta -= one; Pref = e > 0 ? Pref * (RF)beta : Pref / (RF)beta; }
        while (beta < half) { Pref = e > 0 ? Pref / (RF)beta : Pref * (RF)beta; beta += one; }
        HalfPow += e; return this;
    }
    /// <summary>The closed form of int_0^inf J_{nu+delta}(z) J_nu(z) dz / z (the classical evaluation at power one), reduced.</summary>
    public static GammaQuot WeberSchafheitlinAtPowerOne(Q delta)
    {
        var h = delta / (Q)2; var q = new GammaQuot();
        q.GammaNuPlus(h, 1); q.Times(2, -1); q.GammaConst(Q.One + h, -1); q.GammaNuPlus(Q.One + h, -1); q.GammaConst(Q.One - h, -1);
        return q;
    }
}

public static class Num
{
    /// <summary>Own Euclid on integers (the framework routine is not called from this study's files).</summary>
    public static BigInteger Euclid(BigInteger a, BigInteger b) { a = BigInteger.Abs(a); b = BigInteger.Abs(b); while (!b.IsZero) { var r = a % b; a = b; b = r; } return a; }
    public static BigInteger Fact(int n) { BigInteger r = 1; for (int i = 2; i <= n; i++) r *= i; return r; }
    public static Q Abs(Q x) => x.Sign < 0 ? -x : x;
    public static string Dec(Q q, int digits)
    {
        var scale = BigInteger.Pow(10, digits); var v = BigInteger.Divide(q.N * scale, q.D); if (q.Sign < 0 && !(q.N * scale % q.D).IsZero) v -= 1;   // floor
        var s = BigInteger.Abs(v).ToString().PadLeft(digits + 1, '0'); return (v.Sign < 0 ? "-" : "") + s[..^digits] + "." + s[^digits..];
    }
    /// <summary>Rational enclosure of pi (Machin's formula, alternating series, consecutive partial sums).</summary>
    public static (Q lo, Q hi) Pi(int terms)
    {
        (Q lo, Q hi) Atan(int x)
        {
            Q s = Q.Zero, prev = Q.Zero; var xx = new Q(1, x); var p = xx; var x2 = xx * xx;
            for (int k = 0; k < terms; k++) { prev = s; s += (k % 2 == 0 ? p : -p) / (Q)(2 * k + 1); p *= x2; }
            return prev < s ? (prev, s) : (s, prev);
        }
        var a = Atan(5); var b = Atan(239);
        return ((Q)16 * a.lo - (Q)4 * b.hi, (Q)16 * a.hi - (Q)4 * b.lo);
    }
}
