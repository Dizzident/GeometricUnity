// Phase676 - Bessel functions of half-integer order as elementary functions: g_nu(z) = sqrt(pi z / 2) J_nu(z)
// = A(1/z) sin z + B(1/z) cos z, the exact Lommel-type identity for their products, and rigorous rational enclosures of
// int_0^inf g_mu g_nu dz / z^2 (Taylor polynomial with remainder bound on [0, R], explicit tail with bounded oscillating part).
using System.Numerics;
using P665;
using P675;

namespace P676;

public static class Bes
{
    /// <summary>g_nu for nu = twoNu / 2, twoNu odd and at least -1: g_{-1/2} = cos, g_{1/2} = sin, g_{nu+1} = (2 nu / z) g_nu - g_{nu-1}.</summary>
    public static Tg G(int twoNu)
    {
        var prev = new Tg(new Lau(), Tg.L(1)); var cur = new Tg(Tg.L(1), new Lau());
        if (twoNu == -1) return prev;
        for (int t = 1; t < twoNu; t += 2) { var next = cur.Mul(Tg.L(t, -1)) - prev; prev = cur; cur = next; }
        return cur;
    }

    /// <summary>W = g_nu g_mu' - g_mu g_nu'; exact identity dW/dz = (mu^2 - nu^2) g_mu g_nu / z^2; the limit of W at infinity.</summary>
    public static (bool identity, bool limitExists, Q limit) Lommel(int twoMu, int twoNu)
    {
        var gm = G(twoMu); var gn = G(twoNu);
        var w = Q3.Prod(gn, gm.Dz()) - Q3.Prod(gm, gn.Dz());
        var rhs = Q3.Prod(gm, gn).Mul(Tg.L(new Q(twoMu * twoMu - twoNu * twoNu, 4), -2));
        bool id = (w.Dz() - rhs).IsZero;
        bool lim = Tg.MaxExp(w.U) <= 0 && Tg.MaxExp(w.Cc) < 0 && Tg.MaxExp(w.Ss) < 0;
        return (id, lim, Tg.Coef(w.U, 0));
    }

    /// <summary>Exact Taylor coefficients of g (degrees 0 .. count-1) times scale; the negative powers must cancel.</summary>
    static BigInteger[] ScaledTaylor(Tg g, int count, int pole, BigInteger factorial, int factorialOf, out bool polesCancel)
    {
        // coefficient of z^m in z^e sin z is s_{m-e}; s_k = (-1)^((k-1)/2)/k! for odd k >= 1, c_k = (-1)^(k/2)/k! for even k >= 0
        BigInteger Sk(int k) => k < 1 || k % 2 == 0 ? BigInteger.Zero : (((k - 1) / 2) % 2 == 0 ? 1 : -1) * FallingQuot(factorial, factorialOf, k);
        BigInteger Ck(int k) => k < 0 || k % 2 == 1 ? BigInteger.Zero : ((k / 2) % 2 == 0 ? 1 : -1) * FallingQuot(factorial, factorialOf, k);
        BigInteger At(int m)
        {
            BigInteger s = 0;
            foreach (var (e, c) in g.A.T) { if (!c.D.IsOne) throw new InvalidOperationException(); s += c.N * Sk(m - e); }
            foreach (var (e, c) in g.B.T) { if (!c.D.IsOne) throw new InvalidOperationException(); s += c.N * Ck(m - e); }
            return s;
        }
        polesCancel = true; for (int m = -pole; m < 0; m++) if (!At(m).IsZero) polesCancel = false;
        var r = new BigInteger[count]; for (int m = 0; m < count; m++) r[m] = At(m);
        return r;
    }
    static readonly Dictionary<int, BigInteger> FactCache = new();
    static BigInteger FallingQuot(BigInteger factorial, int of, int k)             // of! / k!
    {
        lock (FactCache) { if (!FactCache.TryGetValue(k, out var f)) { f = Num.Fact(k); FactCache[k] = f; } return factorial / f; }
    }

    public sealed record Enclosure(Q Lo, Q Hi, bool Valid, string Detail);

    /// <summary>Rigorous enclosure of int_0^inf g_mu(z) g_nu(z) dz / z^2 with rational end points.</summary>
    public static Enclosure Integral(int twoMu, int twoNu, int R, int M)
    {
        var gm = G(twoMu); var gn = G(twoNu);
        int pole = Math.Max(-Math.Min(Tg.MinExp(gm.A), Tg.MinExp(gm.B)), -Math.Min(Tg.MinExp(gn.A), Tg.MinExp(gn.B)));
        int cnt = M - pole;                                                       // Taylor degrees 0 .. cnt-1 are exact from sine and cosine series of degree below M
        var F = Num.Fact(M); bool pc1, pc2;
        var tm = ScaledTaylor(gm, cnt, pole, F, M, out pc1); var tn = ScaledTaylor(gn, cnt, pole, F, M, out pc2);
        bool valid = pc1 && pc2 && tm[0].IsZero && tn[0].IsZero && 2 * R <= cnt + 1;
        // polynomial part: (1 / F^2) sum_k p_k R^(k-1) / (k-1), p_k = sum_i tm_i tn_{k-i}, k >= 2
        var Rp = new BigInteger[2 * cnt]; Rp[0] = 1; for (int i = 1; i < Rp.Length; i++) Rp[i] = Rp[i - 1] * R;
        var am = new BigInteger[cnt]; var an = new BigInteger[cnt]; for (int i = 0; i < cnt; i++) { am[i] = tm[i] * Rp[i]; an[i] = tn[i] * Rp[i]; }
        Q poly = Q.Zero;
        for (int k = 2; k <= 2 * cnt - 2; k++)
        {
            BigInteger p = 0; for (int i = Math.Max(0, k - cnt + 1); i <= Math.Min(k, cnt - 1); i++) p += am[i] * an[k - i];
            if (!p.IsZero) poly += new Q(p, (BigInteger)(k - 1));
        }
        poly = poly / new Q(F * F * R, 1);
        // remainder of each Taylor polynomial on [0, R]: |g - g_N|(z) <= 2 W z^cnt / cnt!, W = sum of |coefficients| of A and B (needs 2R <= cnt + 1)
        Q Wsum(Tg g) { Q s = Q.Zero; foreach (var c in g.A.T.Values) s += Num.Abs(c); foreach (var c in g.B.T.Values) s += Num.Abs(c); return s; }
        Q Bound(BigInteger[] a) { BigInteger s = 0; foreach (var x in a) s += BigInteger.Abs(x); return new Q(s, F); }   // sup of |g_N| on [0, R]
        Q dm = (Q)2 * Wsum(gm) * new Q(Rp[cnt], Num.Fact(cnt)), dn = (Q)2 * Wsum(gn) * new Q(Rp[cnt], Num.Fact(cnt));
        Q bm = Bound(am), bn = Bound(an);
        Q truncErr = (dm * (bn + dn) + dn * bm) / new Q((BigInteger)R * (cnt - 1), 1);
        // tail: g_mu g_nu = U + Cc cos 2z + Ss sin 2z; int_R^inf z^(-p) dz = R^(1-p)/(p-1); |int_R^inf z^(-p) cos or sin (2z) dz| <= R^(-p), p >= 2
        var q3 = Q3.Prod(gm, gn); Q tail = Q.Zero, tailErr = Q.Zero; var Rq = (Q)R;
        if (Tg.MaxExp(q3.U) > 0 || Tg.MaxExp(q3.Cc) > 0 || Tg.MaxExp(q3.Ss) > 0) valid = false;
        foreach (var (e, c) in q3.U.T) tail += c / (Rq.Pow(1 - e) * (Q)(1 - e));       // term c z^(e-2), p = 2 - e
        foreach (var l in new[] { q3.Cc, q3.Ss }) foreach (var (e, c) in l.T) tailErr += Num.Abs(c) / Rq.Pow(2 - e);
        if (YPoint.Mut == 4) tail = Q.Zero;
        Q mid = poly + tail, err = truncErr + tailErr;
        return new Enclosure(mid - err, mid + err, valid, $"R = {R}, sine and cosine series below degree {M}; polynomial part {Num.Dec(poly, 9)}, exact part of the tail {Num.Dec(tail, 9)}, bound on the oscillating tail {Num.Dec(tailErr, 9)}, truncation bound below 10^-{DigitsBelow(truncErr)}");
    }
    static int DigitsBelow(Q x) { if (x.IsZero) return 999; int d = 0; var t = x; while (t < Q.One && d < 400) { t *= (Q)10; d++; } return d - 1; }
}
