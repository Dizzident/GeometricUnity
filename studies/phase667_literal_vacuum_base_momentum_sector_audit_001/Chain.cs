using System.Numerics;
using P665;
using P666;

namespace P667;

/// <summary>Concavity chain for eps = -1 on side T (see STUDY.md, section 3.D): with G = s E, x = x0, rho = x^2,
///   - s x K0(x) + kappa P = (15/2) E - s x C_s - x^2 E (H + 48) + 360 x^2 E + kappa P ,   E (H + 48) >= 0, P >= 0.
/// On [x_i, x_j] this is >= R(x) := (same with 360 x_i^2), which is concave in x; R(x_i) > 0 is the previous step and
/// R(x_j) > 0 is one certificate (c lowered by 360 (rho_j - rho_i)/rho_j). The chain starts at rho_0 = 0.
/// Chain points are numerators over a fixed power of two.</summary>
public static class Chain
{
    public const int Denominator = 65536, FineDenominator = 4194304;
    public static List<Func<BigInteger[,]>> Jobs(Sec s, int sign, Q[] points, BigInteger[,]? p, Q kappa)
    {
        var jobs = new List<Func<BigInteger[,]>>(); Q prev = Q.Zero;
        foreach (var pt in points)
        {
            Q ri = prev, rj = pt; if (!(rj > ri)) throw new InvalidOperationException("chain points must increase");
            for (int t = 0; t < 2; t++) { int tt = t; var ix = s.Sel(i => s.T3[i] == tt); jobs.Add(() => Ana.ChainMatrix(s, ix, sign, ri, rj, p, kappa)); }
            prev = pt;
        }
        return jobs;
    }
    public static Q[] Points(int[] numerators, int denominator) => numerators.Select(a => Q.F(a, denominator)).ToArray();
}

/// <summary>Development tool (argument "search"): greedy search for chain points. Its output was pasted into
/// Program.cs as fixed lists; the normal run only verifies those lists.</summary>
public static class ChainSearch
{
    static int[] Search(string label, Sec s, int sign, int end, BigInteger[,]? p, Q kappa, Report rep, int den = Chain.Denominator, int start = 0)
    {
        var list = new List<int>(); int cur = start; double step = start == 0 ? end / 4.0 : (end - start) / 3.0; int rejected = 0;
        var blocks = new[] { s.Sel(i => s.T3[i] == 0), s.Sel(i => s.T3[i] == 1) };
        while (cur < end)
        {
            int nxt = Math.Min(end, Math.Max(cur + 1, cur + (int)Math.Floor(step)));
            Q ri = Q.F(cur, den), rj = Q.F(nxt, den); var res = new Cert.Result[2];
            Parallel.For(0, 2, Report.PO, t => res[t] = Cert.Inertia(Ana.ChainMatrix(s, blocks[t], sign, ri, rj, p, kappa)));
            if (res.All(r => r.PositiveDefinite)) { list.Add(nxt); cur = nxt; step *= 1.6; }
            else { rejected++; if (nxt == cur + 1) { Console.WriteLine($"{label}: STUCK at {cur}/{den} ({res[0]} {res[1]})"); break; } step = Math.Max(1.0, (nxt - cur) / 2.0); }
        }
        Console.WriteLine($"{label}: {{ {string.Join(", ", list)} }}  ({list.Count} steps, {rejected} rejected, {rep.Clock.Elapsed.TotalSeconds:F0}s)");
        return list.ToArray();
    }
    public static void Run(Build bt, Report rep, string[] args)
    {
        Q kappa = 4;
        if (args.Contains("s0")) { var eb = Ana.FindEndBlock(bt.Secs[0], true); Console.WriteLine($"end block (k,0) low: dim {eb.DimU}, P bits {eb.PBits}"); Search("(k,0) with P, end 1147", bt.Secs[0], 1, 1147, eb.P, kappa, rep); }
        if (args.Contains("s2"))
        {
            var eb = Ana.FindEndBlock(bt.Secs[2], false); Console.WriteLine($"end block (p,0) high: degrees {eb.D1},{eb.D2},{eb.D3}; dims {eb.Dim1},{eb.Dim2},{eb.Dim3}; W {eb.DimW}; U {eb.DimU}; invariant {eb.Inv1} {eb.Inv2}; P bits {eb.PBits}");
            try { Search("(p,0) with P, kappa 4096, end 1484", bt.Secs[2], 1, 1484, eb.P, 4096, rep); } catch (Exception e) { Console.WriteLine("(p,0) with P failed: " + e.Message); }
        }
        if (args.Contains("s2plain")) Search("(p,0) plain, end 1480", bt.Secs[2], 1, 1480, null, Q.Zero, rep);
        if (args.Contains("s1")) Search("(k,1) plain, end 3440", bt.Secs[1], -1, 3440, null, Q.Zero, rep);
        if (args.Contains("s3")) Search("(p,1) plain, end 4096", bt.Secs[3], -1, 4096, null, Q.Zero, rep);
        if (args.Contains("s1fine")) Search("(k,1) plain, fine grid 2^22, from 3260*64 to 221445", bt.Secs[1], -1, 221445, null, Q.Zero, rep, Chain.FineDenominator, 3260 * 64);   // 221446 is rejected
    }
}
