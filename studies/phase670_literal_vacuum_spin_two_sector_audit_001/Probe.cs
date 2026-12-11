using System.Numerics;
using P665;
using P666;
using P667;

namespace P670;

public static class Num
{
    public static BigInteger ISqrt(BigInteger n) { if (n.Sign <= 0) return BigInteger.Zero; var x = (BigInteger)Math.Sqrt((double)n); while (x * x > n) x--; while ((x + 1) * (x + 1) <= n) x++; return x; }
    /// <summary>Smallest t / 2^bits with (t / 2^bits)^2 >= x: a rational upper bound of sqrt(x).</summary>
    public static Q SqrtUp(Q x, int bits = 20) { BigInteger num = x.N << (2 * bits); var t = ISqrt(num / x.D); while (t * t * x.D < num) t++; return new Q(t, BigInteger.One << bits); }
    public static Q FloorTo(Q x, int den) { var sc = x * (Q)den; var fl = BigInteger.Divide(sc.N - (sc.N.Sign < 0 ? sc.D - 1 : 0), sc.D); return new Q(fl, den); }
    public static Q Parse(string s) { var p = s.Split('/'); return p.Length == 1 ? new Q(BigInteger.Parse(p[0]), 1) : new Q(BigInteger.Parse(p[0]), BigInteger.Parse(p[1])); }
    /// <summary>c lowered for a chain step from rho_i to rho_j: c(rho_i) - 360 (q - 1)^2 with q >= sqrt(rho_j / rho_i), rounded down to a multiple of 1/1024.</summary>
    public static Q LoweredC(Sec sec, Q rhoI, Q rhoJ) { var q = SqrtUp(rhoJ / rhoI); if (q * q < rhoJ / rhoI) throw new InvalidOperationException("sqrt bound"); var c = FloorTo(sec.CVal(rhoI) - (Q)360 * (q - 1) * (q - 1), 1024); if (c > sec.CVal(rhoI)) throw new InvalidOperationException("floor"); return c; }
}

/// <summary>Chain points of the first-loss statements and the development tool that found them (argument
/// "probe greedy SECTOR 1/50 LO"): in every sector the single step from rho = 1/50 to the lower bracket end was accepted
/// at the first attempt, so each chain has two points. The normal run only verifies the fixed lists.</summary>
public static class Probe
{
    /// <summary>rho_1 = 1/50 &lt; rho_2 &lt; ... &lt; rho_n = lo for each sector.</summary>
    public static Q[][] Chains(Q[] lo) => new[]
    {
        new[] { Q.F(1, 50), lo[0] },
        new[] { Q.F(1, 50), lo[1] },
        new[] { Q.F(1, 50), lo[2] },
        new[] { Q.F(1, 50), lo[3] },
    };

    static (int pos, int neg, bool ok) Pair(Sec sec, Q rho, Q c)
    {
        var res = new Cert2.Result[2];
        Parallel.For(0, 2, Report.PO, t => { var ix = sec.Sel(i => sec.T3[i] == t); res[t] = Cert2.Inertia(sec.KhatInt(ix, rho, c)); });
        return (res[0].Pos + res[1].Pos, res[0].Neg + res[1].Neg, res[0].Ok && res[1].Ok);
    }
    /// <summary>probe chain s r1 r2 .. rn : certificates of the chain;  probe greedy s rStart rEnd : greedy search of the
    /// largest steps (geometric bisection of the step) from rStart towards rEnd.</summary>
    public static void Run(FormBuilder fb, string[] args)
    {
        int at = Array.IndexOf(args, "probe"); string mode = args[at + 1]; int s = int.Parse(args[at + 2]); var sec = fb.Secs[s];
        if (mode == "chain")
        {
            var ch = args.Skip(at + 3).Select(Num.Parse).ToArray();
            for (int k = 0; k < ch.Length; k++)
            {
                Q c = k + 1 < ch.Length ? Num.LoweredC(sec, ch[k], ch[k + 1]) : sec.CVal(ch[k]);
                var r = Pair(sec, ch[k], c); Console.WriteLine($"sector {s} rho = {ch[k]} c = {c} (true {sec.CVal(ch[k])}): ({r.pos},{r.neg}) ok {r.ok}");
            }
        }
        else
        {
            Q cur = Num.Parse(args[at + 3]), end = Num.Parse(args[at + 4]); var list = new List<Q> { cur };
            while (cur < end)
            {
                Q nxt = end; bool done = false;
                for (int attempt = 0; attempt < 12 && !done; attempt++)
                {
                    var r = Pair(sec, cur, Num.LoweredC(sec, cur, nxt)); bool def = r.ok && (r.pos == 0 || r.neg == 0);
                    Console.WriteLine($"   try {cur} -> {nxt} ({(double)nxt.N / (double)nxt.D:F9}): ({r.pos},{r.neg}) ok {r.ok}");
                    if (def) done = true; else { var mid = (cur + nxt) / 2; nxt = Num.FloorTo(mid, 1 << 26); if (!(nxt > cur)) break; }
                }
                if (!done) { Console.WriteLine("STUCK"); break; }
                cur = nxt; list.Add(cur);
            }
            Console.WriteLine($"sector {s}: chain {string.Join(" ", list)}");
        }
    }
}
