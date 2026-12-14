using System.Numerics;
using P665;
using P666;
using P671;
using P679;

namespace P680;

/// <summary>One background: a certified critical point of the action of the member r at kappa, its dyadic centre Tc
/// (216 coordinates, exact), the certified componentwise radius Wr, the centre rounded to QBits fractional bits (Tr), and
/// the componentwise bound Wt &gt;= |T* - Tr|.</summary>
public sealed class Bg
{
    public string Label = "", Branch = ""; public int Mi; public Q R, Kappa; public IntervalCert? Pc; public bool Certified, BranchTied, HInvertible; public string Detail = "";
    public Q[] Tc = Array.Empty<Q>(), Wr = Array.Empty<Q>(), Tr = Array.Empty<Q>(); public Q WMax, RhoS, MaxResidual; public int QBits;
    public BigInteger[] TrNum = Array.Empty<BigInteger>();     // Tr = TrNum / 2^QBits on the stable coordinates (order of the stable list)
}

public static class Points
{
    public static Q Round(Q q, int bits) { var num = q.N << bits; var two = num * 2 + (num.Sign >= 0 ? q.D : -q.D); return new Q(BigInteger.Divide(two, q.D * 2), BigInteger.One << bits); }

    public static void Finish(Ctx x, P679.Member m, Reduced red, Bg b, int qBits)
    {
        if (b.Pc == null) { b.Detail = "NO point certificate"; return; }
        var pc = b.Pc; b.Kappa = pc.K0; b.Tc = red.LiftCentre(pc); b.Wr = red.LiftRadius(pc); b.RhoS = pc.RhoS; b.QBits = qBits; b.R = m.R;
        b.MaxResidual = m.G.Fx(b.Tc, b.Kappa).Aggregate(Q.Zero, (a, v) => Ar.Abs(v) > a ? Ar.Abs(v) : a);
        var h = m.G.Jx(b.Tc, b.Kappa); var e = m.G.JacobianPerturbation(b.Wr); var mc = MinorCert.Invertible(h, Mx.InfNorm(e)); b.HInvertible = mc.Ok;
        b.Tr = b.Tc.Select(q => Round(q, qBits)).ToArray(); Q wm = Q.Zero;
        for (int i = 0; i < b.Tc.Length; i++) { var w = Ar.Abs(b.Tr[i] - b.Tc[i]) + b.Wr[i]; if (w > wm) wm = w; }
        b.WMax = wm; b.TrNum = red.Piv.Select(i => (b.Tr[i] * new Q(BigInteger.One << qBits, 1)).N).ToArray();
        b.Certified = b.MaxResidual < new Q(1, BigInteger.Pow(10, 20)) && Certifier.RadiiValid(pc);
        b.Detail = $"kappa = {b.Kappa}, r = {b.R}: point certificate (exactly one zero of the reduced action system in a ball around a dyadic centre with 100 fractional bits; weighted radius {P679.Parts.Sci(pc.RhoS)}, largest componentwise radius {P679.Parts.Sci(b.Wr.Aggregate(Q.Zero, (a, v) => v > a ? v : a))}); largest exact residual of the full 216-coordinate gradient at the centre {P679.Parts.Sci(b.MaxResidual)}; Hessian on the 216 invertible at the TRUE critical point (minor certificate, total {P679.Parts.Sci(mc.Total)} < 1): {mc.Ok}; coordinate norm {pc.NormT:F4}; working centre rounded to {qBits} fractional bits, |T* - T~| <= {P679.Parts.Sci(wm)} in every coordinate";
    }
    public static bool InBox(IntervalCert? pc, Tail.Result box, int m) => pc != null && box.W.Length == m && Enumerable.Range(0, m).All(k => !(Ar.Abs(pc.Centre(k, pc.K0)) + pc.RhoS * pc.Weight(k) > box.W[k]));
}
