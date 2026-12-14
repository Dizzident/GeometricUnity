// Phase679 - critical points of the first-order action for the anticommutator-type operator family on the literal
// background in the adopted signature, and the fluctuations around them. OUR analysis of algebraic equations on one
// fixed homogeneous background. Exact arithmetic only in every verdict; floating point only proposes (starting
// points, approximate inverses, weights, steps). No measured value, no unit, no comparison with observation.
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P665;
using P666;
using P671;
using P679;

ThreadPool.SetMinThreads(Report.Threads, Report.Threads); ThreadPool.SetMaxThreads(Report.Threads, Report.Threads);
if (OperatingSystem.IsLinux()) { try { Process.GetCurrentProcess().ProcessorAffinity = (IntPtr)0xF; } catch (Exception) { } }
var rep = new Report();
string only = args.FirstOrDefault() ?? ""; bool full = only.Length == 0;
bool Do(string part) => only.Length == 0 || only.Contains(part);
string? studyDir = AppContext.BaseDirectory;
while (studyDir != null && !File.Exists(Path.Combine(studyDir, "Phase679AnticommutatorActionCriticalPointAudit.csproj"))) studyDir = Path.GetDirectoryName(studyDir.TrimEnd(Path.DirectorySeparatorChar));
if (studyDir == null) throw new InvalidOperationException("study directory not found from " + AppContext.BaseDirectory);
string outDir = Path.Combine(studyDir, "output");
void Log(string s) => Console.WriteLine($"  .. {s} ({rep.Clock.Elapsed.TotalSeconds:F1}s; {Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024)} MiB)");
Console.WriteLine("phase679: adopted signature (7,7), fibre parameter 1/2, L = n_E = 1; at most 4 worker threads; input data: exploration_starting_guesses.json (Newton starting guesses only)");

// ---- input data: starting guesses of the exploration
var seedDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(studyDir, "exploration_starting_guesses.json"))).RootElement;
int[][] explPivots = seedDoc.GetProperty("invariantPivots").EnumerateArray().Select(p => p.EnumerateArray().Select(v => (int)v.GetInt64()).ToArray()).ToArray();
int[] explWG = seedDoc.GetProperty("wIndexG").EnumerateArray().Select(e => e.GetInt32()).ToArray(), explWU = seedDoc.GetProperty("wIndexUpsilon").EnumerateArray().Select(e => e.GetInt32()).ToArray();
var multi = new Dictionary<double, double[][]>();
foreach (var kv in seedDoc.GetProperty("multiStartZeros").EnumerateObject())
    multi[double.Parse(kv.Name, System.Globalization.CultureInfo.InvariantCulture)] = kv.Value.EnumerateArray().Select(p => p.EnumerateArray().Select(v => v.GetDouble()).ToArray()).ToArray();

var ctx = new Ctx(Log);
var members = new[] { new Member(ctx, Q.Zero), new Member(ctx, Q.F(1, 2)), new Member(ctx, (Q)2) };
Log("members r = 0, 1/2, 2 built");

Parts.PartA(rep, ctx, members, explPivots, explWG, explWU, out var wG, out var wU);
Log("part A done");
if (Do("B")) { Parts.PartB(rep, ctx, members); Log("part B done"); }

Zeros? zeros = null; var pts = new Dictionary<string, Pt>();
if (Do("C"))
{
    var z = zeros = Parts.BuildZeros(ctx, members, wG, wU, multi, Log);
    if (Environment.GetEnvironmentVariable("P679_DIAG") != null)
        foreach (var ch in z.X.Concat(new[] { z.XU, z.CA, z.CB, z.CC }))
        {
            Console.WriteLine($"CHAIN {ch.Name}: {ch.Iv.Count} intervals; junctions {ch.Junctions} direct {ch.Direct} bridged {ch.Bridged} failed {ch.Failed} [{string.Join("; ", ch.FailedAt.Take(5))}]; signs {ch.Signs}; radii {ch.RadiiOk}");
            foreach (var ci in ch.ChunkInfo) Console.WriteLine("     " + ci);
        }
    rep.Table("chains", z.X.Concat(new[] { z.XU, z.CA, z.CB, z.CC }).Select(ch => new Dictionary<string, object>
    {
        ["chain"] = ch.Name, ["intervals"] = ch.Iv.Count, ["from"] = ch.Iv.Count > 0 ? Parts.Dec(ch.Iv.Min(c => c.Lo)) : "-", ["to"] = ch.Iv.Count > 0 ? Parts.Dec(ch.Iv.Max(c => c.Hi)) : "-",
        ["junctions"] = ch.Junctions, ["direct"] = ch.Direct, ["bridged"] = ch.Bridged, ["notShown"] = ch.Failed, ["radiiRechecked"] = ch.RadiiOk, ["smallestHalfWidth"] = ch.Iv.Count > 0 ? Parts.Sci(ch.Iv.Min(c => c.H)) : "-",
    }).ToList(), true);
    rep.Table("lowEndProbeFloatOnly", z.LowProbe, true);
    // ---- certified points
    Pt BoxPoint(string label, int mi, double kap, Reduced red, Tail.Result box, bool action)
    {
        var t = red.Perturbative(kap); var pc = t == null ? null : red.Point(kap, t);
        bool ins = pc != null && box.W.Length == red.M && Enumerable.Range(0, red.M).All(k => !(Mx.Abs(pc.Centre(k, pc.K0)) + pc.RhoS * pc.Weight(k) > box.W[k]));
        return new Pt { Label = label, Mi = mi, Red = red, Pc = pc, Action = action, InBox = ins };
    }
    var ptJobs = new List<Func<Pt>>
    {
        () => BoxPoint("X100", 0, 100, z.G[0], z.BoxW[0], true),
        () => new Pt { Label = "X20", Mi = 0, Red = z.G[0], Pc = z.X[0].PointOn(20) },
        () => new Pt { Label = "X8", Mi = 0, Red = z.G[0], Pc = z.X[0].PointOn(8) },
        () => new Pt { Label = "M100", Mi = 0, Red = z.G[0], Pc = multi.TryGetValue(100.0, out var l) && l.Length > 0 ? z.G[0].Point(100, l[0]) : null },
        () => new Pt { Label = "M20", Mi = 0, Red = z.G[0], Pc = multi.TryGetValue(20.0, out var l) && l.Length > 0 ? z.G[0].Point(20, l[0]) : null },
        () => new Pt { Label = "M1", Mi = 0, Red = z.G[0], Pc = multi.TryGetValue(1.0, out var l) && l.Length > 0 ? z.G[0].Point(1, l[0]) : null },
        () => new Pt { Label = "M0", Mi = 0, Red = z.G[0], Pc = multi.TryGetValue(0.0, out var l) && l.Length > 0 ? z.G[0].Point(0, l[0]) : null },
        () => new Pt { Label = "H20", Mi = 1, Red = z.G[1], Pc = z.X[1].PointOn(20) },
        () => BoxPoint("EQ100", 0, 100, z.U0, z.BoxUW, false),
        () => new Pt { Label = "EQ20", Mi = 0, Red = z.U0, Pc = z.XU.PointOn(20), Action = false },
        () => BoxPoint("H100", 1, 100, z.G[1], z.BoxW[1], true),
        () => BoxPoint("T400", 2, 400, z.G[2], z.BoxW[2], true),
        () => BoxPoint("T200", 2, 200, z.G[2], z.BoxW[2], true),
    };
    foreach (var p in Parts.RunJobs(ptJobs)) pts[p.Label] = p;
    Parts.RunJobs(pts.Values.Select(p => (Func<int>)(() => { Parts.Structure(ctx, members, p, p.Action); return 0; })).ToArray());
    Log("structure at the certified points done");
    var pj = pts.Values.Where(p => p.BlockData.Length == 4).SelectMany(p => Enumerable.Range(0, 4).Select(bi => (p, bi))).OrderByDescending(t => t.p.BlockData[t.bi].k0.GetLength(0)).ToList();
    foreach (var p in pts.Values.Where(p => p.BlockData.Length == 4)) p.Blocks = new PencilBlock[4];
    Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(pj, System.Collections.Concurrent.EnumerablePartitionerOptions.NoBuffering), Report.PO, t =>
    {
        var (pa, k0, ek) = t.p.BlockData[t.bi]; t.p.Blocks[t.bi] = Pencil.Analyse(Parts.BlockOrder[t.bi].name, pa, k0, ek, true);
    });
    foreach (var p in pts.Values) p.BlockData = Array.Empty<(Q[,], Q[,], Q[,])>();
    Log("dilation pencils done");
    Parts.PartC(rep, ctx, members, z, multi, pts, wG);
    Parts.PartCD(rep, ctx, members, z, pts);
    Parts.PartF(rep, ctx, members, z, pts);
    Parts.PartG(rep, ctx, members, z, pts);
    Log("parts C, D, F, G done");
}

if (Do("E")) { Parts.PartE(rep, ctx, members, Log); Log("part E done"); }

// ================================================================ H: verdict, scope, records
bool Ok(string prefix) => rep.Checks.Where(c => ((string)c["checkId"]).StartsWith(prefix)).All(c => (bool)c["passed"]);
if (full)
{
    rep.Check("H1-verdict", Ok("A") && Ok("B") && Ok("C") && Ok("D") && Ok("E") && Ok("F") && Ok("G"),
        "(a) EXISTENCE [certified]: invariant critical points of the first-order action exist for EVERY real value of the constant for the anticommutator-type operator (r = 0) on the literal background, in many branches (at least 70 / 53 / 31 / 26 / 22 certified isolated critical points at kappa = 100 / 20 / 5 / 1 / 0), each examined one with stabiliser exactly so(1,3). (b) They are NOT the solutions of the printed equation: the two perturbative roots agree through order kappa^-3 and differ at order kappa^-4 (61/4 on one degree-two coordinate) [exact series], and the printed equation is certified non-zero at the critical points examined. (c) Content propagates around them (120 dilation exponents in four blocks; no zero mode; the frozen pencil at the leading-order background has 122850 finite roots with every symbol-kernel direction auxiliary), but NO sector passes the criteria fixed before the exploration: the index of the dynamical part is MIXED in every block at every point examined (certified at the true critical points), non-real exponents appear at kappa = 20 and 8 and at the non-perturbative point. (d) Neither existence nor health selects a proportion r: r = 1/2 repeats the pattern of r = 0 block by block, r = 2 has only real exponents and index (60,60); none passes. (e) NOT DONE: the full fluctuation space at a true critical point (only the leading-order background -c/kappa was treated), the base-momentum sector (3904 dimensions), the classification of the perturbative curve near kappa = 7.9127, existence at small kappa for r != 0, the form signs on the exact shells. (f) The commissioning brief of the exploration was wrong on two points and the exploration corrected both before running: the Hessian on the invariants is not exactly P-symmetric (its antisymmetric defect is the trace symbol, B1, B2), and symmetric criticality fails (B4); the formal self-adjointness that replaces them is re-derived here from the Nomizu map (B3). Nothing here is compared with any measurement");
}
rep.Table("verdict", new Dictionary<string, object>
{
    ["existence"] = "certified for every real kappa, member r = 0, in the 59-dimensional stable subspace; many branches; stabiliser exactly so(1,3) at every point examined",
    ["relationToPrintedEquation"] = "different theories: perturbative roots separate at order kappa^-4; G - Upsilon is purely quadratic",
    ["health"] = "no sector passes the pre-fixed criteria; index mixed in every block at every point examined",
    ["selectionOfProportion"] = "none: r = 0, 1/2, 2 all fail; the sign of 1 - r^2 changes the type of the exponents (inferred from two sampled values)",
    ["notDone"] = new[] { "full fluctuation space at a true critical point", "base-momentum sector (3904 dimensions)", "classification of the perturbative curve near kappa = 7.9127 (UNRESOLVED; no turning value claimed)", "existence for small kappa at r = 1/2 and r = 2", "form signs on the exact shells; semisimplicity of repeated shell roots inside a block", "zeros outside the stable subspace (the exploration has floating-point ones at kappa = 20; not ported)" },
    ["correctionsOfTheBrief"] = new[] { "the Hessian on the invariants is not P-symmetric: P H - (P H)^t = -P A_I; it is symmetric only at the shifted weight", "symmetric criticality fails: the gradient of the reduced cubic is G + A_I T / 2 and A_I c != 0" },
}, true);
rep.Table("labels", new Dictionary<string, object>
{
    ["proved"] = "exact identity on validated tables or a short argument from exactly computed ingredients",
    ["certified"] = "exact rational inequality of Newton-Kantorovich or majorant type (phase671's linked classes); floating point only proposes",
    ["exactAtCentre"] = "exact computation at the dyadic centre of a certified ball (radius about 1e-22 in the weighted norm)",
    ["certifiedAtTruePoint"] = "carried from the centre to the true zero by an exact invertibility certificate along the segment (inertias, signs of determinants, non-vanishing entries)",
    ["modular"] = "ranks modulo 2147483629 are used only as lower bounds next to a verified kernel of complementary dimension, or as full ranks",
    ["floatSideNote"] = "floating-point statements of the exploration, labelled, not results of this phase",
    ["inferred"] = "the family statement about the sign of 1 - r^2 (two sampled values)",
}, true);
rep.Table("disagreementsWithExploration", new[]
{
    "exact results of the exploration: NONE differs (216, 136751 coefficients of the difference, 59 / 55, 99 and -17, 61/4, 549/64, 549/4, boxes 607/8, 679/8, 679/4, 603/8, all root counts and indices at the points examined, ranks 122850 / 106526 / 49195 / 57331, 69 / 52 / 31 / 26 / 22, 2115/16)",
    "floating-point side numbers of the exploration that are NOT confirmed: the number of distinct shells of the frozen pencil. Exact here: 166 (horizontal and trace directions) and 182 (traceless fibre directions), the same at kappa = 100 and 20; the exploration: 144 / 158 at kappa = 100 and 182 / 199 at kappa = 20 (eigenvalues rounded to a fixed grid of 1e-6: a counting artefact; its stored floating-point values at kappa = 20, clustered by relative gaps, give 166 and 182, side check port_side_check_shell_clusters.py, run once outside the program)",
    "a centre-dependent count: non-zero entries of the symmetry defect of the linearised printed equation at kappa = 100: 10140 at my 100-bit centre, 8164 at the exploration's 60-bit centre (reproduced here by rounding my centre to 60 bits); the generic count is 10140",
    $"method: own interval counts and low ends (chain X {zeros?.X[0].Iv.Count} intervals from {Parts.XLow0}; the exploration 125 from 7.913276); coverage with 3 further curves instead of 12; covectors of the frozen pencil are given in the integral Gram frame (the mixed covector has g(p,p) = 3, the exploration's 5 in its orthonormal frame)",
    "status: several items are stronger here (see the table upgrades)",
}, true);
rep.Table("upgrades", new[]
{
    "formal self-adjointness: recomputed from the Nomizu map (divergence constant, commutator sum, antisymmetries) on non-invariant fields; the exploration had a hand identity plus one matrix identity",
    "stabiliser so(1,3): certified at the true critical points (invertible 85 x 85 minor); the exploration: floating-point singular values",
    "gauge-type directions: exact rank 31 at the centres plus certified invertibility of H; the exploration: floating point",
    "dilation pencil: indices certified AT THE TRUE critical points; all 60 roots certified at the true point where all are real (r = 0 and 1/2 at kappa = 100; r = 2 at 400 and 200); the exploration: exact at the dyadic centre only, no perturbation argument",
    "on-shell action density: certified enclosures; the exploration: floating point",
    "frozen pencil: symbol rank, kernel and both compression ranks EXACT (verified integer kernels); exact inertia of the compression at two covectors; exact shell polynomials on every block: all roots real and on one side of the cone; the exploration: modulo two primes and floating point",
    "printed equation not symmetric at any weight: certified at the true solution by one entry; the exploration: exact at the centre",
    "existence for every real kappa: entirely on this phase's certificates",
}, true);
rep.Table("notPorted", new[]
{
    "floating-point eigenvalues of H and of the linearised printed equation; floating-point dilation exponents of the printed equation (side notes only)",
    "floating-point arclength runs and their turning values (the exploration itself uses them for nothing certified)",
    "multi-start search on the full 216 at kappa = 20 (floating point: 4 zeros with components outside the stable subspace; not certified there, not ported)",
    "the frozen pencil for r = 1/2 and r = 2 and for the linearised printed equation (floating point there)",
    "multi-start zeros of the members r = 1/2 and r = 2",
    "the 9 further cover curves of the exploration (3 suffice here); the range [-0.007176, -1/1024) of its cover",
    "the printed equation's chain between 8.025159 and 8.03125",
    "the reduced functional's own zeros (they are not field-equation solutions)",
}, true);
rep.Table("inputData", new Dictionary<string, object> { ["file"] = "exploration_starting_guesses.json", ["content"] = "the exploration's 200 floating-point multi-start zeros (r = 0, 59 coordinates) at kappa = 100, 20, 5, 1, 0; its two index lists of stable coordinates; the pivot list of the invariant basis (copied from phase671's input file)", ["role"] = "Newton starting guesses and consistency checks of the basis only; no verdict depends on their values" }, true);
rep.Table("method", new Dictionary<string, object> { ["threads"] = Report.Threads, ["linked"] = "phase665 rationals and echelon forms; phase666 exact linear algebra, polynomials with Sturm chains, report class; phase671 geometry, reference Clifford algebra, invariant basis, bilinear tables, certifier, box and minor certificates", ["primes"] = "determinants: the 31-bit primes of the linked table under a row-sum bound; ranks: 2147483629" }, true);

int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
string status = passed == total
    ? "anticommutator-action-critical-point-audit-complete-critical-points-exist-for-every-constant-differ-from-printed-equation-no-sector-passes-prefixed-criteria"
    : "review-required-check-failures";
if (!full) status = "partial-diagnostic-run-not-recorded";
Dictionary<string, object> Doc(Dictionary<string, object> tables) => new()
{
    ["phaseId"] = "phase679-anticommutator-action-critical-point-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = tables,
    ["scope"] = "OUR analysis of the critical points of one first-order action and of the linearisation around them, on one fixed homogeneous background (total space of Lorentzian metrics over flat four-space, tautological metric, fibre parameter 1/2, signature (7,7)), for the operator family (1 + r Omega^) E3A; pure mathematics of the stated setting; no measured value, no unit, nothing validated as a property of any observed particle",
};
if (full)
{
    Directory.CreateDirectory(outDir);
    var jo = new JsonSerializerOptions { WriteIndented = true };
    File.WriteAllText(Path.Combine(outDir, "anticommutator_action_critical_point_audit.json"), JsonSerializer.Serialize(Doc(rep.Tables), jo));
    File.WriteAllText(Path.Combine(outDir, "anticommutator_action_critical_point_audit_summary.json"), JsonSerializer.Serialize(Doc(rep.SummaryTables), jo));
}
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB; worker threads at most {Report.Threads}");
return 0;
