using System.Numerics;
using P665;
using P666;
using P671;

namespace P679;

/// <summary>Everything certified about zeros: reduced systems, boxes, chains, point certificates.</summary>
public sealed class Zeros
{
    public Reduced[] G = Array.Empty<Reduced>();          // per member: the action system on the 59 coordinates
    public Reduced U0 = null!, U0on59 = null!;            // printed equation, r = 0: on its 55 coordinates and on the 59
    public Chain[] X = Array.Empty<Chain>();              // per member: the perturbative curve of the action
    public Chain XU = new(), CA = new(), CB = new(), CC = new();
    public Tail.Result[] BoxW = Array.Empty<Tail.Result>(), BoxFull = Array.Empty<Tail.Result>(); public Tail.Result BoxUW = new(), BoxUFull = new();
    public Q[] KStar = Array.Empty<Q>(); public Q KStarU = Q.F(603, 8);
    public List<string> FollowNotes = new(); public string LowProbe = "not run";
    public Dictionary<string, IntervalCert?> Pts = new();
}

public static partial class Parts
{
    static double[] Desc(params double[] v) => v.OrderByDescending(t => t).ToArray();

    public static Zeros BuildZeros(Ctx x, Member[] mem, int[] wG, int[] wU, Dictionary<double, double[][]> multi, Action<string> log)
    {
        var z = new Zeros();
        z.G = mem.Select(m => new Reduced(x, m.G, wG)).ToArray(); z.U0 = new Reduced(x, mem[0].U, wU); z.U0on59 = new Reduced(x, mem[0].U, wG);
        z.KStar = new[] { Q.F(607, 8), Q.F(679, 8), Q.F(679, 4) };
        // ---- boxes (exact majorant and contraction inequalities, phase671's linked class)
        var boxJobs = new List<Func<Tail.Result>>();
        for (int mi = 0; mi < mem.Length; mi++) { int i = mi; boxJobs.Add(() => Tail.Check(z.G[i].W.C, z.G[i].W.M, z.G[i].W.Qd, z.KStar[i], true)); boxJobs.Add(() => Tail.Check(mem[i].G.C, mem[i].G.M, mem[i].G.Ql, z.KStar[i], true)); }
        boxJobs.Add(() => Tail.Check(z.U0.W.C, z.U0.W.M, z.U0.W.Qd, z.KStarU, true)); boxJobs.Add(() => Tail.Check(mem[0].U.C, mem[0].U.M, mem[0].U.Ql, z.KStarU, true));
        var boxRes = RunJobs(boxJobs);
        z.BoxW = Enumerable.Range(0, mem.Length).Select(i => boxRes[2 * i]).ToArray(); z.BoxFull = Enumerable.Range(0, mem.Length).Select(i => boxRes[2 * i + 1]).ToArray();
        z.BoxUW = boxRes[2 * mem.Length]; z.BoxUFull = boxRes[2 * mem.Length + 1];
        log("boxes done");
        // ---- floating-point continuation (proposals) and the plan of chunks
        var chunks = new List<ChainRunner.Chunk>();
        double[][] xb =
        {
            new[] { XLow0, 7.9134, 7.915, 7.92, 7.93, 7.95, 8.0, 8.1, 8.25, 8.5, 9, 10, 12, 16, 24, 40, 60, 76.375 },
            new[] { XLowHalf, 6.8535, 6.87, 6.9, 7, 7.25, 7.5, 8, 9, 10, 12, 16, 24, 40, 60, 85.375 },
            new[] { XLowTwo, 126.646, 126.7, 127, 128, 130, 135, 145, 160, 170.25 },
        };
        double[] startK = { 120, 120, 400 };
        z.X = new Chain[mem.Length];
        for (int mi = 0; mi < mem.Length; mi++)
        {
            var red = z.G[mi]; var ch = z.X[mi] = new Chain { Name = $"X(r={RName(mem[mi].R)})", Red = red };
            var t0 = red.Perturbative(startK[mi]); if (t0 == null) { z.FollowNotes.Add($"{ch.Name}: no perturbative root at {startK[mi]}"); continue; }
            var targets = Desc(xb[mi]); var seeds = new Dictionary<double, double[]>(); double kCur = startK[mi]; var tCur = t0;
            foreach (double tg in targets)
            {
                var got = red.Follow(tCur, kCur, new[] { tg }, Math.Max(0.002, 0.004 * (tg - xb[mi][0])), out string note);
                if (!got.TryGetValue(tg, out var tt)) { z.FollowNotes.Add($"{ch.Name}: {note}"); break; }
                seeds[tg] = tt; tCur = tt; kCur = tg;
            }
            chunks.AddRange(ChainRunner.Plan(ch, xb[mi], seeds));
            // FLOAT ONLY, a probe: how far below the low end does the continuation in kappa get?
            if (mi == 0 && seeds.TryGetValue(xb[0][0], out var low)) { red.Follow(low, xb[0][0], new[] { 7.9 }, 0.0002, out string pn); z.LowProbe = pn == "ok" ? "reached kappa = 7.9" : pn; }
        }
        {
            var red = z.U0; z.XU = new Chain { Name = "X(printed equation, r=0)", Red = red }; double[] ub = { 8224.0 / 1024, 8.1, 8.25, 8.5, 9, 10, 12, 16, 24, 40, 60, 76 };
            var t0 = red.Perturbative(120); var seeds = new Dictionary<double, double[]>();
            if (t0 != null) { double kCur = 120; var tCur = t0; foreach (double tg in Desc(ub)) { var got = red.Follow(tCur, kCur, new[] { tg }, Math.Max(0.001, 0.004 * (tg - ub[0])), out string note); if (!got.TryGetValue(tg, out var tt)) { z.FollowNotes.Add($"{z.XU.Name}: {note}"); break; } seeds[tg] = tt; tCur = tt; kCur = tg; } }
            chunks.AddRange(ChainRunner.Plan(z.XU, ub, seeds));
        }
        void Side(Chain ch, string name, double kStart, int idx, double[] bounds, double maxStep)
        {
            ch.Name = name; ch.Red = z.G[0]; var seeds = new Dictionary<double, double[]>();
            if (!multi.TryGetValue(kStart, out var zs) || idx >= zs.Length) { z.FollowNotes.Add($"{name}: no starting guess"); return; }
            var up = bounds.Where(b => b >= kStart).OrderBy(b => b).ToArray(); var dn = bounds.Where(b => b < kStart).OrderByDescending(b => b).ToArray();
            var r1 = z.G[0].Follow(zs[idx], kStart, up, maxStep, out string n1); var r2 = z.G[0].Follow(zs[idx], kStart, dn, maxStep, out string n2);
            foreach (var kv in r1) seeds[kv.Key] = kv.Value;
            foreach (var kv in r2) seeds[kv.Key] = kv.Value;
            if (n1 != "ok" || n2 != "ok") z.FollowNotes.Add($"{name}: up {n1}, down {n2}");
            chunks.AddRange(ChainRunner.Plan(ch, bounds, seeds));
        }
        Side(z.CA, "A (through the exploration's zero no. 1 at kappa = 0)", 0.0, 1, BoundsA, 0.0005);
        Side(z.CB, "B (through the exploration's zero no. 2 at kappa = 1)", 1.0, 2, BoundsB, 0.0005);
        Side(z.CC, "C (through the exploration's zero no. 1 at kappa = 1)", 1.0, 1, BoundsC, 0.002);
        log($"floating-point continuation done; {chunks.Count} chunks planned ({chunks.Count(c => c.Seed == null)} without a starting guess); notes: {string.Join(" | ", z.FollowNotes)}");
        ChainRunner.Run(chunks);
        log("interval certificates done");
        var all = z.X.Concat(new[] { z.XU, z.CA, z.CB, z.CC }).ToArray();
        Parallel.ForEach(all, Report.PO, ch => ch.CheckJunctions());
        log("junction checks done");
        return z;
    }
    public const double XLow0 = 7.91328, XLowHalf = 6.85311, XLowTwo = 126.64496;
    public static readonly double[] BoundsA = { -1.0 / 1024, 0.02, 0.05, 0.1, 0.15, 0.2, 0.25, 0.3, 0.36 };
    public static readonly double[] BoundsB = { 0.30, 0.35, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 1.0 };
    public static readonly double[] BoundsC = { 0.85, 1.0, 1.25, 1.5, 2, 2.5, 3, 4, 5, 6, 7, 8.2 };
}
