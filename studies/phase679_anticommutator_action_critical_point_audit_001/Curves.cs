using System.Diagnostics;
using System.Numerics;
using P665;
using P666;
using P671;

namespace P679;

/// <summary>One quadratic system restricted to a stable coordinate subspace, with phase671's certifier.</summary>
public sealed class Reduced
{
    public readonly QSys Full; public readonly Sys Shell; public readonly WSys W; public readonly Certifier Cert; public readonly int[] Piv; public readonly int M;
    public Reduced(Ctx x, QSys s, int[] piv) { Full = s; Shell = s.Shell(x.Geo, x.Inv); Piv = piv; W = new WSys(Shell, piv); Cert = new Certifier(W); M = piv.Length; }
    public Q[] Lift(Q[] v) { var f = new Q[Full.N]; for (int a = 0; a < M; a++) f[Piv[a]] = v[a]; return f; }
    public Q[] LiftCentre(IntervalCert pc) => Lift(pc.CentreAtK0());
    /// <summary>|T_true - centre|_i &lt;= w_i on the 216 coordinates.</summary>
    public Q[] LiftRadius(IntervalCert pc) { var w = new Q[M]; for (int a = 0; a < M; a++) w[a] = pc.RhoS * pc.Weight(a); return Lift(w); }

    /// <summary>Floating-point root near -c/kappa (the perturbative root), by Newton.</summary>
    public double[]? Perturbative(double kap) { var t = W.Cf.Select(v => -v / kap).ToArray(); return W.Newton(ref t, kap) ? t : null; }

    /// <summary>Floating-point natural continuation from (k0, T0) through the listed targets (monotone); returns the
    /// points reached. Proposals only: every later statement rests on certificates.</summary>
    public Dictionary<double, double[]> Follow(double[] T0, double k0, IEnumerable<double> targets, double maxStep, out string note)
    {
        var res = new Dictionary<double, double[]>(); var T = (double[])T0.Clone(); double k = k0; double[]? prev = null; double kPrev = k0; note = "ok";
        if (!W.Newton(ref T, k)) { note = "no convergence at the start"; return res; }
        foreach (double target in targets)
        {
            double step = maxStep; int guard = 0;
            while (k != target && guard++ < 200000)
            {
                double kn = target > k ? Math.Min(target, k + step) : Math.Max(target, k - step);
                var guess = (double[])T.Clone();
                if (prev != null && k != kPrev) { double f = (kn - k) / (k - kPrev); for (int i = 0; i < M; i++) guess[i] += f * (T[i] - prev[i]); }
                var tn = (double[])guess.Clone(); bool ok = W.Newton(ref tn, kn, 12);
                double dev = 0, tm = 0; if (ok) for (int i = 0; i < M; i++) { dev = Math.Max(dev, Math.Abs(tn[i] - guess[i])); tm = Math.Max(tm, Math.Abs(tn[i])); }
                if (!ok || dev > 0.02 * (tm + 0.01))
                {
                    step *= 0.5; if (step < 1e-9) { note = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"stopped at kappa = {k:F7}"); return res; }
                    continue;
                }
                prev = T; kPrev = k; T = tn; k = kn; step = Math.Min(maxStep, step * 1.5);
            }
            res[target] = (double[])T.Clone();
        }
        return res;
    }
    public IntervalCert? Point(double kap, double[] guess, int pt = 100)
    {
        var pc = Cert.Certify(kap, guess, 1e-11, pt, pt > 60, 0.5, true);
        return pc != null && Certifier.RadiiValid(pc) && pc.K0 == Fl.Exact(kap) ? pc : null;
    }
}

/// <summary>A chain of interval certificates assembled from chunks that are certified in parallel.</summary>
public sealed class Chain
{
    public string Name = ""; public Reduced Red = null!; public List<IntervalCert> Iv = new();
    public int Junctions, Direct, Bridged, Failed; public List<string> FailedAt = new(); public List<string> ChunkInfo = new(); public bool RadiiOk;
    public Q Lo => Iv.Count > 0 ? Iv[0].Lo : Q.Zero;
    public bool OneCurve => Failed == 0 && Iv.Count > 0;
    public string Signs => string.Join(",", Iv.Select(c => c.DetSign).Distinct());

    public (bool ok, Q reached) Covers(Q a, Q b) => Covers(Iv, a, b);
    public static (bool ok, Q reached) Covers(IEnumerable<IntervalCert> ivs, Q a, Q b)
    {
        Q end = a; bool any = false;
        foreach (var c in ivs.OrderBy(c => c.Lo)) { if (c.Lo > end) break; any = true; if (c.Hi > end) end = c.Hi; }
        return (any && !(end < b), end);
    }
    /// <summary>At every junction of consecutive intervals the two certified zeros coincide (small ball of one inside
    /// the uniqueness ball of the other at a common kappa; directly or through a bridging point certificate).</summary>
    public void CheckJunctions()
    {
        RadiiOk = Iv.All(Certifier.RadiiValid);
        for (int i = 0; i + 1 < Iv.Count; i++)
        {
            var a = Iv[i]; var b = Iv[i + 1]; Junctions++;
            Q hiMin = a.Hi < b.Hi ? a.Hi : b.Hi; Q loMax = a.Lo > b.Lo ? a.Lo : b.Lo;
            if (hiMin < loMax) { Failed++; FailedAt.Add(Parts.Dec(a.Hi)); continue; }
            Q mid = (hiMin + loMax) * Q.F(1, 2);
            if (Certifier.SameSolutionAt(a, b, mid) || Certifier.SameSolutionAt(a, b, hiMin) || Certifier.SameSolutionAt(a, b, loMax)) { Direct++; continue; }
            double km = Fl.D(mid); var guess = new double[a.Tf.Length]; for (int k = 0; k < guess.Length; k++) guess[k] = a.Tf[k] + (km - Fl.D(a.K0)) * a.T1f[k];
            var br = Red.Cert.Certify(km, guess, 1e-11, 80, true, 0.5, true);
            if (br != null && Certifier.RadiiValid(br) && !(br.K0 < loMax) && !(br.K0 > hiMin) && Certifier.SameSolutionAt(a, br, br.K0) && Certifier.SameSolutionAt(br, b, br.K0)) { Bridged++; continue; }
            Failed++; FailedAt.Add($"{Parts.Dec(mid)} (det signs {a.DetSign},{b.DetSign}; norms {a.NormT:F4},{b.NormT:F4})");
        }
    }
    /// <summary>Point certificate at kappa (dyadic), tied to the interval certificate of the chain that covers kappa.</summary>
    public IntervalCert? PointOn(double kap, int pt = 100)
    {
        Q kq = Fl.Exact(kap); var c = Iv.FirstOrDefault(v => !(v.Lo > kq) && !(v.Hi < kq)); if (c == null) return null;
        var guess = new double[c.Tf.Length]; for (int i = 0; i < guess.Length; i++) guess[i] = c.Tf[i] + (kap - Fl.D(c.K0)) * c.T1f[i];
        var pc = Red.Point(kap, guess, pt);
        return pc != null && Certifier.SameSolutionAt(pc, c, kq) ? pc : null;
    }
    public static bool Disjoint(IntervalCert a, IntervalCert b)
    {
        if (a.K0 != b.K0) return false;
        for (int k = 0; k < a.T.Length; k++) { var d = a.Centre(k, a.K0) - b.Centre(k, a.K0); if (d.Sign < 0) d = -d; if (d > a.RhoS * a.Weight(k) + b.RhoS * b.Weight(k)) return true; }
        return false;
    }
}

public static class ChainRunner
{
    public sealed class Chunk { public Chain Chain = null!; public double A, B; public double[]? Seed; public List<IntervalCert> List = new(); public string Status = "no seed"; public int Retries; public double Secs; }

    /// <summary>Chunks of a chain between consecutive boundaries; the starting guess of each chunk is the point of a
    /// floating-point continuation at its lower end.</summary>
    public static List<Chunk> Plan(Chain ch, double[] bounds, Dictionary<double, double[]> seeds)
    {
        var l = new List<Chunk>();
        for (int i = 0; i + 1 < bounds.Length; i++) l.Add(new Chunk { Chain = ch, A = bounds[i], B = bounds[i + 1], Seed = seeds.TryGetValue(bounds[i], out var s) ? s : null });
        return l;
    }
    public static void Run(List<Chunk> chunks)
    {
        // longest expected first; dynamic partitioning over at most four workers
        var order = chunks.OrderByDescending(c => (c.B - c.A) / Math.Max(Math.Abs(c.A), 0.05)).ToList();
        Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(order, System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), Report.PO, c =>
        {
            if (c.Seed == null) return; var sw = Stopwatch.StartNew();
            c.List = c.Chain.Red.Cert.Cover(c.A, c.B, c.Seed, out string st, out int retries, out _, null, 0);
            c.Status = st; c.Retries = retries; c.Secs = sw.Elapsed.TotalSeconds;
        });
        foreach (var grp in chunks.GroupBy(c => c.Chain))
        {
            var ch = grp.Key; ch.Iv = grp.SelectMany(c => c.List).OrderBy(c => Fl.D(c.Lo)).ThenBy(c => Fl.D(c.Hi)).ToList();
            ch.ChunkInfo = grp.Select(c => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"[{c.A:G8},{c.B:G8}]: {c.List.Count} intervals, {c.Retries} retries, {c.Status}, {c.Secs:F1}s")).ToList();
        }
    }
}
