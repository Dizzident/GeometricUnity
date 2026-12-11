using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P665;
using P666;
using P671;

// Phase671: Aff(4)-invariant solutions of the displacement equation Upsilon(T) = n_E E3A(F_B + d_B T + T^T) + kappa T = 0
// on Y^14 = bundle of Lorentzian metrics over flat R^4 with the tautological metric, in the signature sector the draft
// adopts (fibre parameter lambda > 1/4; main value lambda = 1/2, L = n_E = 1). Invariant connections are Wang maps
// A = B + T, so Upsilon is an exactly quadratic polynomial map on the 216-dimensional space of invariants.
// Exact arithmetic only in every verdict; floating point only proposes. No measured value, no unit, no comparison with
// observation anywhere.
ThreadPool.SetMinThreads(Report.Threads, Report.Threads); ThreadPool.SetMaxThreads(Report.Threads, Report.Threads);
if (OperatingSystem.IsLinux()) { try { Process.GetCurrentProcess().ProcessorAffinity = (IntPtr)0xF; } catch (Exception) { } }
var rep = new Report();
string studyDir = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar)))))!;
if (!File.Exists(Path.Combine(studyDir, "Phase671AdoptedSignatureHomogeneousSolutionAudit.csproj"))) studyDir = Path.Combine(Directory.GetCurrentDirectory(), "studies", "phase671_adopted_signature_homogeneous_solution_audit_001");
string outDir = Path.Combine(studyDir, "output"); Directory.CreateDirectory(outDir);
static T[] RunJobs<T>(IReadOnlyList<Func<T>> jobs) { var r = new T[jobs.Count]; Parallel.For(0, jobs.Count, Report.PO, i => r[i] = jobs[i]()); return r; }
static string J<T>(IEnumerable<T> xs) => string.Join(",", xs);
void Log(string s) => Console.WriteLine($"  .. {s} ({rep.Clock.Elapsed.TotalSeconds:F1}s; {Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024)} MiB)");
static string Dec(Q q, int digits = 8) { var sc = BigInteger.Pow(10, digits); var v = BigInteger.Divide(q.N * sc, q.D); var s = BigInteger.Abs(v).ToString().PadLeft(digits + 1, '0'); return (v.Sign < 0 ? "-" : "") + s[..^digits] + "." + s[^digits..]; }
static string Sci(Q q) => Fl.D(q).ToString("E3", System.Globalization.CultureInfo.InvariantCulture);
static Q F(long n, long d) => Q.F(n, d);
static Q QAbs(Q q) => q.Sign < 0 ? -q : q;
const int NAX = 14, NM = 1 << 14;

// ================================================================ A1: geometry at four fibre parameters
Q[] lams = { F(1, 5), F(1, 3), F(1, 2), F(1, 1) }; string[] lamName = { "1/5", "1/3", "1/2", "1" };
var geos = lams.Select(l => new Geom(l)).ToArray();
var cls = geos.Select(g => new Cliff<Q>(g)).ToArray();
const int MAIN = 2;
var ricRatio = new Q[4][]; var scal = new Q[4];
{
    bool ok = true; var det = new List<string>();
    for (int li = 0; li < 4; li++)
    {
        var g = geos[li]; var ric = g.Ricci(out _);
        bool diag = true; for (int b = 0; b < NAX; b++) for (int c = 0; c < NAX; c++) if (b != c && !ric[b, c].IsZero) diag = false;
        ricRatio[li] = Enumerable.Range(0, NAX).Select(b => ric[b, b] / (Q)g.G[b]).ToArray(); scal[li] = ricRatio[li].Aggregate(Q.Zero, (s, x) => s + x);
        Q r1 = Q.One / ((Q)4 * ((Q)4 * lams[li] - Q.One)), r2 = F(-5, 4);
        bool blocks = Enumerable.Range(0, NAX).All(b => ricRatio[li][b] == (b < 4 || b == 13 ? r1 : r2));
        bool sig = li == 0 ? (g.Pos == 8 && g.Neg == 6) : (g.Pos == 7 && g.Neg == 7);
        // sigma covariance on the 6 isotropy and 14 Nomizu matrices
        bool cov = true;
        foreach (var A in g.K.Concat(g.Lam))
        {
            var s = cls[li].Sigma(A);
            for (int f = 0; f < NAX; f++)
            {
                var lhs = cls[li].Comm(s, cls[li].Mono(1 << f, Q.One)); var rhs = new Dictionary<int, Q>();
                for (int d = 0; d < NAX; d++) if (!A[d, f].IsZero) rhs[1 << d] = A[d, f];
                if (!Cliff<Q>.Same(lhs, rhs)) cov = false;
            }
        }
        bool gok = g.BasisOk && g.GramDiagonal && g.TorsionFree() && g.MetricCompatible() && g.Reductive() && g.NoTraceComponentInBrackets() && diag && blocks && sig && cov;
        ok &= gok;
        det.Add($"lambda = {lamName[li]}: Gram ({J(g.G)}), signature ({g.Pos},{g.Neg}), scale of the trace axis {g.Sc[13]}, Ric/g = {r1} on the 4 horizontal legs and the trace leg, {r2} on the 9 traceless fibre legs, R = {scal[li]}{(gok ? "" : " [FAILED]")}");
    }
    ok &= scal[MAIN] == (Q)(-10) && ricRatio[MAIN][0] == F(1, 4) && scal[0] == F(-35, 2);
    rep.Check("A1-geometry-at-four-fibre-parameters", ok, "own geometry class with lambda as an argument: integral diagonal Gram frame, structure constants of aff(4) reconstructed exactly, Nomizu map torsion-free and metric, [h,m] in m, no trace component in [m,m], [sigma(A),G_f] = G_d A^d_f on the 6 isotropy and 14 Nomizu matrices, Ricci diagonal with the block values of phase665. " + string.Join(" | ", det));
}

// ================================================================ A2: the 216 invariants
var inv = new InvBasis(geos[MAIN]);
Parallel.For(0, inv.Blocks, Report.PO, gi => inv.SolveBlock(gi));
inv.Finish();
int n = inv.N;
Log($"invariants: {n}");
int[] byDeg = new int[15]; for (int i = 0; i < n; i++) byDeg[inv.Deg[i]]++;
bool[] inK = Enumerable.Range(0, n).Select(inv.InK).ToArray();
int Sector(int i) => (inK[i] ? 0 : 2) + inv.PPar[i];          // 0: k,P-even  1: k,P-odd  2: p,P-even  3: p,P-odd
{
    var (wt, wf) = InvBasis.WeightCount();
    int[] expectDeg = { 1, 3, 3, 7, 20, 31, 30, 26, 30, 31, 20, 7, 3, 3, 1 };
    int tLeg = Enumerable.Range(0, n).Count(i => inv.Leg[i] == 0), fLeg = Enumerable.Range(0, n).Count(i => inv.Leg[i] == 1), trLeg = Enumerable.Range(0, n).Count(i => inv.Leg[i] == 2);
    int c00 = Enumerable.Range(0, n).Count(i => inv.TPar[i] == 0 && inv.PPar[i] == 0), c11 = Enumerable.Range(0, n).Count(i => inv.TPar[i] == 1 && inv.PPar[i] == 1);
    int kCount = inK.Count(x => x), odd = Enumerable.Range(0, n).Count(i => inv.Deg[i] % 2 == 1);
    int kPe = Enumerable.Range(0, n).Count(i => Sector(i) == 0), kPo = Enumerable.Range(0, n).Count(i => Sector(i) == 1);
    bool sameK = true; foreach (var g in geos) for (int k = 0; k < 6; k++) for (int a = 0; a < NAX; a++) for (int b = 0; b < NAX; b++) if (g.K[k][a, b] != geos[MAIN].K[k][a, b]) sameK = false;
    bool byLegDeg = true; for (int d = 0; d < 15; d++) { int t = Enumerable.Range(0, n).Count(i => inv.Deg[i] == d && inv.Leg[i] == 0); if (t != wt[d] || byDeg[d] - t != wf[d]) byLegDeg = false; }
    // the sparse action rho used for the basis agrees with the reference action (k.T)_c = [sigma(K), T_c] - K^b_c T_b:
    // every basis vector is annihilated by all six isotropy generators in the reference algebra
    var eqv = new bool[n]; var clM = cls[MAIN];
    Parallel.For(0, n, Report.PO, i =>
    {
        var f = Cliff<Q>.NewForm(); for (int t = 0; t < inv.Idx[i].Length; t++) { int ix = inv.Idx[i][t]; f[ix / NM][ix % NM] = (Q)(inv.Val[i][t] * geos[MAIN].G[ix / NM]); }
        eqv[i] = clM.Equivariant(f);
    });
    int eqvCount = eqv.Count(x => x);
    bool ok = eqvCount == 216 && n == 216 && inv.UpperBound == 216 && inv.Failures == 0 && byDeg.SequenceEqual(expectDeg) && wt.Sum() == 80 && wf.Sum() == 136 && byLegDeg && tLeg == 80 && fLeg + trLeg == 136
              && c00 == 108 && c11 == 108 && kCount == 122 && n - kCount == 94 && odd == 108 && kPe == 59 && kPo == 63 && sameK;
    rep.Check("A2-invariants-216-with-splits-80-136-108-108-122-94", ok,
        $"so(1,3)-invariants in m (x) Cl(m): kernel dimension mod p (an upper bound for the candidate classes) {inv.UpperBound}, exactly verified under all six generators {n}, lifting failures {inv.Failures}; candidate dimension {inv.CandidateDim}, {inv.BlockCount} blocks (largest {inv.LargestBlock}); by Clifford degree ({J(byDeg)}); weight formula tangent leg ({J(wt)}) = {wt.Sum()}, fibre leg ({J(wf)}) = {wf.Sum()}, agreeing with the basis degree by degree and leg by leg: {byLegDeg}; legs: tangent {tLeg}, traceless fibre {fLeg}, trace {trLeg}; parity classes (T,P) = (0,0): {c00}, (1,1): {c11}; k-part (degree 1,2 mod 4) {kCount}, p-part {n - kCount} (NOT 108/108); odd degree {odd}; k and P-even {kPe}, k and P-odd {kPo}; nonzero entries {inv.Nnz}, largest entry {inv.MaxEntry}. Cross-check of the two implementations of the isotropy action: {eqvCount} of 216 basis vectors are equivariant in the dictionary reference algebra ([sigma(K), T_c] - K^b_c T_b = 0 for the six K). The isotropy matrices are identical at the four lambda ({sameK}), so this basis is the basis of invariants for each of them. The count 216 rests on the weight formula (classes outside the candidate set contain no invariant: rotation by pi, not re-proved) [computed + recalled]");
}

// ---------------------------------------------------------------- starting guesses exported from the exploration
var seedDoc = JsonDocument.Parse(File.ReadAllText(Path.Combine(studyDir, "exploration_starting_guesses.json"))).RootElement;
var explWIndex = seedDoc.GetProperty("wIndex").EnumerateArray().Select(e => e.GetInt32()).ToArray();
var seedBranches = new Dictionary<string, (double k, double[] T)[]>();
foreach (var br in seedDoc.GetProperty("branches").EnumerateObject())
    seedBranches[br.Name] = br.Value.EnumerateArray().Select(p => { var a = p.EnumerateArray().Select(x => x.GetDouble()).ToArray(); return (a[0], a.Skip(1).ToArray()); }).ToArray();
var seedKappaZero = seedDoc.GetProperty("kappaZero").EnumerateArray().Select(p => p.EnumerateArray().Select(x => x.GetDouble()).ToArray()).ToArray();
double[] SeedAt(string br, double kap) => seedBranches[br].OrderBy(p => Math.Abs(p.k - kap)).First().T;
{
    var piv = seedDoc.GetProperty("invariantPivots").EnumerateArray().Select(p => p.EnumerateArray().Select(x => x.GetInt64()).ToArray()).ToArray();
    int same = 0;
    if (piv.Length == n) for (int i = 0; i < n; i++) if (piv[i][0] == inv.PivIdx[i] / NM && piv[i][1] == inv.PivIdx[i] % NM && piv[i][2] == inv.PivVal[i] && piv[i][3] == inv.Deg[i] && piv[i][4] == inv.Leg[i]) same++;
    rep.Check("A3-own-basis-coincides-with-the-exploration-basis", same == 216, $"pivot (leg, monomial), pivot value, Clifford degree and leg type of my basis vector i equal those recorded by the exploration for {same} of 216 vectors: the exploration's branch points can be used as Newton STARTING GUESSES in my coordinates (they enter no verdict)");
}

// ================================================================ tables for lambda = 1/3, 1/2, 1 (operator E3A)
int[] sysLam = { 1, 2, 3 };
var syss = sysLam.Select(li => new Sys(geos[li], inv)).ToArray();
Sys sys = syss[1];
Parallel.For(0, 3 * n, Report.PO, t => syss[t / n].BuildQRow(t % n));
Log("bilinear tables built");
var rnd = new Random(671);
int[] sampleBasis = Enumerable.Range(0, 6).Select(_ => rnd.Next(n)).ToArray();
var triples = new List<(int, int, int)>(); for (int a = 0; a < NAX; a++) for (int b = a + 1; b < NAX; b++) for (int c = b + 1; c < NAX; c++) triples.Add((a, b, c));
var sampleTriples = sampleBasis.Select(_ => Enumerable.Range(0, 25).Select(__ => triples[rnd.Next(triples.Count)]).Concat(new[] { (0, 1, 13), (0, 4, 7), (0, 1, 4), (4, 7, 10) }).ToArray()).ToArray();
var qTrials = Enumerable.Range(0, 10).Select(_ => (ids: Enumerable.Range(0, 4).Select(__ => rnd.Next(n)).ToArray(), cs: Enumerable.Range(0, 4).Select(__ => (Q)rnd.Next(-3, 4)).ToArray())).ToArray();
var fullTrials = Enumerable.Range(0, 3).Select(_ => (ids: Enumerable.Range(0, 3).Select(__ => rnd.Next(n)).ToArray(), cs: Enumerable.Range(0, 3).Select(__ => { int v = rnd.Next(-2, 3); return v == 0 ? Q.One : F(v, 3); }).ToArray())).ToArray();

// ---- jobs: linear parts (3), calculus identities at lambda = 1/2 and 1/5, the spanning-set identity for E3C (4 Grams)
var FBs = new Dictionary<(int, int), Dictionary<int, Q>>[4]; var Bfs = new Dictionary<int, Q>[4][];
for (int li = 0; li < 4; li++) { Bfs[li] = cls[li].Bform(); FBs[li] = cls[li].Curv(Bfs[li]); }
(bool ok, string detail) CalculusJob(int li, int which)
{
    var cl = cls[li]; var Bf = Bfs[li]; var FB = FBs[li];
    Dictionary<int, Q> Fc(int a, int b, out bool neg) { neg = a > b; return FB.TryGetValue(a < b ? (a, b) : (b, a), out var v) ? v : new Dictionary<int, Q>(); }
    if (which < 6)
    {
        // d_B d_B T = [F_B ^ T] on sampled triples for one basis invariant
        int i = sampleBasis[which]; var T = syss[1].Forms[i]; var d1 = cl.DB(T, Bf); int bad = 0;
        foreach (var (a, b, c) in sampleTriples[which])
        {
            if (a == b || b == c || a == c) continue;
            var lhs = cl.DB3(d1, Bf, a, b, c); var rhs = new Dictionary<int, Q>();
            foreach (var (x, y, z) in new[] { (a, b, c), (b, c, a), (c, a, b) })
            {
                var f = Fc(x, y, out bool neg); if (f.Count == 0 || T[z].Count == 0) continue;
                cl.AddMul(rhs, f, T[z], neg ? -Q.One : Q.One); cl.AddMul(rhs, T[z], f, neg ? Q.One : -Q.One);
            }
            if (!Cliff<Q>.Same(lhs, rhs)) bad++;
        }
        return (bad == 0, $"basis invariant {i} (degree {inv.Deg[i]}): {sampleTriples[which].Length} triples, failures {bad}");
    }
    if (which == 6)
    {
        int bad = 0; foreach (var (a, b, c) in triples) if (cl.DB3(FB, Bf, a, b, c).Count != 0) bad++;
        return (bad == 0, $"Bianchi d_B F_B = 0 on all {triples.Count} triples, failures {bad}");
    }
    {
        // Wang curvature of B + T equals F_B + d_B T + T^T, and equals sigma(R) at T = 0
        var T = Cliff<Q>.FormAdd(syss[1].Forms[sampleBasis[0]], syss[1].Forms[sampleBasis[1]], (Q)2);
        if (li != MAIN) T = Enumerable.Range(0, NAX).Select(a => cl.Mono(1 << a, Q.One)).ToArray();
        var lhs = cl.Curv(Cliff<Q>.FormAdd(Bf, T, Q.One));
        var rhs = Cliff<Q>.TwoAdd(Cliff<Q>.TwoAdd(FB, cl.DB(T, Bf), Q.One), cl.Wedge(T), Q.One);
        bool wang = Cliff<Q>.Same(lhs, rhs);
        geos[li].Ricci(out var riem); bool sig = true; int nzc = 0;
        for (int a = 0; a < NAX; a++) for (int b = a + 1; b < NAX; b++)
            {
                var x = cl.Sigma(riem[a * NAX + b]); var y = FB.TryGetValue((a, b), out var v) ? v : new Dictionary<int, Q>();
                if (!Cliff<Q>.Same(x, y)) sig = false; if (y.Count != 0) nzc++;
            }
        return (wang && sig && cl.Equivariant(Bf), $"Wang curvature of B+T = F_B + d_B T + T^T: {wang}; Wang curvature of B = sigma(R(e_a,e_b)): {sig} ({nzc} nonzero components); B equivariant");
    }
}
(int bad, int count) SpanningJob(int li)
{
    // E3C(F) = sum_{a<b} [G_jab, F^ab] on all Kulkarni-Nomizu products of elementary symmetric tensors
    var cl = cls[li]; var g = geos[li].G;
    var sym = new List<(int i, int j)>(); for (int i = 0; i < NAX; i++) for (int j = i; j < NAX; j++) sym.Add((i, j));
    int bad = 0, count = 0;
    for (int p = 0; p < sym.Count; p++) for (int q = p; q < sym.Count; q++)
        {
            count++;
            var R = new Dictionary<(int c, int d, int a, int b), int>();
            void Add(int c, int d, int a, int b, int v) { var k = (c, d, a, b); R[k] = (R.TryGetValue(k, out var u) ? u : 0) + v; }
            var s1 = sym[p].i == sym[p].j ? new[] { sym[p] } : new[] { sym[p], (sym[p].j, sym[p].i) };
            var s2 = sym[q].i == sym[q].j ? new[] { sym[q] } : new[] { sym[q], (sym[q].j, sym[q].i) };
            foreach (var (pp, qq) in s1) foreach (var (rr, ss) in s2) { Add(pp, rr, qq, ss, 1); Add(rr, pp, ss, qq, 1); Add(pp, rr, ss, qq, -1); Add(rr, pp, qq, ss, -1); }
            var w = new Dictionary<(int, int), Dictionary<int, Q>>();
            foreach (var ((c, d, a, b), v) in R)
            {
                if (v == 0 || !(a < b) || !(c < d)) continue;
                // F_ab = (1/4) R_cdab G^c G^d = (1/2) sum_{c<d} R_cdab / (g_c g_d) e_cd
                if (!w.TryGetValue((a, b), out var mv)) w[(a, b)] = mv = new();
                Cliff<Q>.Acc(mv, (1 << c) | (1 << d), F(v, 2 * g[c] * g[d]));
            }
            if (!Cliff<Q>.IsZero(cl.E3(w, 1, -1))) bad++;
        }
    return (bad, count);
}
var jobsA = new List<Func<(bool, string)>>();
for (int s = 0; s < 3; s++) { int ss = s; jobsA.Add(() => { syss[ss].BuildLinearParts(); syss[ss].Assemble(); return (syss[ss].LinearPartsInSpan, $"lambda = {lamName[sysLam[ss]]}: {syss[ss].LinearPartsVerified} full span checks"); }); }
for (int w = 0; w < 8; w++) { int ww = w; jobsA.Add(() => CalculusJob(MAIN, ww)); }
jobsA.Add(() => CalculusJob(0, 6)); jobsA.Add(() => CalculusJob(0, 7));
for (int li = 0; li < 4; li++) { int l2 = li; jobsA.Add(() => { var (bad, count) = SpanningJob(l2); return (bad == 0 && count == 5565, $"lambda = {lamName[l2]}: {count} products, failures {bad}"); }); }
var resA = RunJobs(jobsA);
Log("linear parts, calculus identities, spanning set done");
rep.Check("A4-homogeneous-calculus-validated", resA.Skip(3).Take(8).All(r => r.Item1),
    "lambda = 1/2, exact, dictionary reference implementation: d_B d_B T = [F_B ^ T] on sampled (basis invariant, triple) pairs: " + string.Join("; ", resA.Skip(3).Take(6).Select(r => r.Item2)) + $" | {resA[9].Item2} | {resA[10].Item2} (T = basis invariant {sampleBasis[0]} + 2 x basis invariant {sampleBasis[1]})");
{
    // lambda = 1/5 control
    var cl = cls[0]; var T0 = Enumerable.Range(0, NAX).Select(a => cl.Mono(1 << a, Q.One)).ToArray();
    bool eq = cl.Equivariant(T0), closed = Cliff<Q>.IsZero(cl.DB(T0, Bfs[0]));
    var e2 = cl.E3(cl.Wedge(T0), -1, -1); var ef = cl.E3(FBs[0], -1, -1);
    bool q312 = Enumerable.Range(0, NAX).All(j => e2[j].Count == 1 && e2[j].TryGetValue(1 << j, out var v) && v == (Q)312);
    bool c152 = Enumerable.Range(0, NAX).All(j => ef[j].Count == 1 && ef[j].TryGetValue(1 << j, out var v) && v == F(-15, 2));
    rep.Check("A5-control-at-the-einstein-point-lambda-one-fifth", eq && closed && q312 && c152 && resA[11].Item1 && resA[12].Item1,
        $"lambda = 1/5 (the Einstein point of phase665), T0 = G_a e^a: equivariant {eq}; d_B T0 = 0: {closed}; E3A(F_B)_j = -(15/2) G_j on all 14 legs: {c152}; E3A(T0^T0)_j = 312 G_j on all 14 legs: {q312}; {resA[11].Item2}; {resA[12].Item2}");
}

// ================================================================ table validation against the reference implementation
var jobsB = new List<Func<bool>>();
for (int s = 0; s < 3; s++)
{
    int ss = s; var sy = syss[s];
    for (int t = 0; t < (s == 1 ? 6 : 2); t++)
    {
        var (ids, cs) = qTrials[s == 1 ? t : 6 + (s / 2) * 2 + t];
        jobsB.Add(() =>
        {
            var c = new Q[n]; for (int u = 0; u < 4; u++) c[ids[u]] += cs[u];
            var T = sy.FromCoords(c); var y = sy.Cl.E3(sy.Cl.Wedge(T), -1, -1);
            return Cliff<Q>.Same(sy.FromCoords(sy.QuadCoords(c)), y);
        });
    }
    var (fid, fcs) = fullTrials[s];
    jobsB.Add(() =>
    {
        var c = new Q[n]; for (int u = 0; u < 3; u++) c[fid[u]] += fcs[u];
        var T = sy.FromCoords(c); var y = sy.Cl.E3(sy.Cl.Curv(Cliff<Q>.FormAdd(sy.Bf, T, Q.One)), -1, -1);
        var viaRaw = sy.CurvCoordsFromRawTables(c); var viaSys = sy.Fx(c, Q.Zero);
        return Cliff<Q>.Same(sy.FromCoords(viaRaw), y) && Enumerable.Range(0, n).All(k => viaRaw[k] == viaSys[k]);
    });
}
var resB = RunJobs(jobsB);
Log("tables validated");
rep.Check("A6-tables-reproduce-the-reference-operator", resB.All(x => x) && resA.Take(3).All(r => r.Item1),
    $"Upsilon(T) = c + M T + Q(T,T) + kappa T on the 216 coordinates, tables built in checked 64-bit integer arithmetic. Full 14 x Cl comparisons with the dictionary reference: Q table = E3A(T^T) on 4-term invariant T with integer coefficients: lambda = 1/2: {resB.Skip(3).Take(6).Count(x => x)}/6, lambda = 1/3: {resB.Take(2).Count(x => x)}/2, lambda = 1: {resB.Skip(10).Take(2).Count(x => x)}/2; tables reproduce E3A(F_(B+T)) for a 3-term T with rational coefficients (through the raw tables and through c, M, Q): {resB[2]}, {resB[9]}, {resB[12]} (lambda = 1/3, 1/2, 1). B, the constant part and sampled columns of the linear part lie in the span of the basis (full checks): " + string.Join("; ", resA.Take(3).Select(r => r.Item2)) + $". Nonzero entries of the raw bilinear table at lambda = 1/2: {sys.QNnzRaw} of {(long)n * n * n}; nonzero b0 {sys.B0.Count(x => !x.IsZero)}, constant part {sys.Ch.Count(x => !x.IsZero)}");

// ================================================================ B: the constant term at lambda = 1/2
int[] deg1 = Enumerable.Range(0, n).Where(i => inv.Deg[i] == 1).ToArray();
{
    var ef = cls[MAIN].E3(FBs[MAIN], -1, -1); bool prop = true, vals = true, pred = true;
    for (int j = 0; j < NAX; j++)
    {
        if (ef[j].Count != 1 || !ef[j].TryGetValue(1 << j, out var v)) { prop = false; continue; }
        if (v != (j < 4 || j == 13 ? F(-21, 4) : F(-15, 4))) vals = false;
        if (v != -(ricRatio[MAIN][j] - scal[MAIN] * F(1, 2))) pred = false;
    }
    var cDirect = sys.CoordsVerified(ef);
    bool same = cDirect != null && Enumerable.Range(0, n).All(k => cDirect[k] == sys.C[k]);
    int[] nzc = Enumerable.Range(0, n).Where(k => !sys.C[k].IsZero).ToArray();
    bool onDeg1 = nzc.SequenceEqual(deg1) && deg1.Length == 3;
    rep.Check("B1-constant-term-at-lambda-one-half", prop && vals && pred && same && onDeg1,
        $"E3A(F_B)_j = -(21/4) G_j on the 4 horizontal legs and the trace leg, -(15/4) G_j on the 9 traceless fibre legs: {prop && vals}; equal to -(Ric_j/g_j - R/2) with Ric/g = +1/4, -5/4 and R = -10: {pred}; the constant of the table equals the coordinates of E3A(F_B): {same}; it is nonzero exactly on the three degree-one invariants (indices {J(deg1)}, legs {J(deg1.Select(i => inv.Leg[i]))}; values {J(nzc.Select(k => sys.C[k]))}): {onDeg1}. T = 0 is therefore not a solution of the E3A member for any kappa");
}

// ================================================================ C: gradings, stable sectors, the minimal stable subspace W
bool gradingOk;
{
    int badC = 0, badM = 0, badQ = 0;
    for (int k = 0; k < n; k++)
    {
        if (!sys.C[k].IsZero && Sector(k) != 0) badC++;
        for (int i = 0; i < n; i++) if (!sys.M[k, i].IsZero && Sector(k) != Sector(i)) badM++;
        foreach (var (a, b, _) in sys.Qlist[k]) if (Sector(k) != (Sector(a) ^ Sector(b))) badQ++;
    }
    gradingOk = badC == 0 && badM == 0 && badQ == 0;
    var secSets = new[] { ("k", Enumerable.Range(0, n).Where(i => inK[i]).ToArray()), ("P-even", Enumerable.Range(0, n).Where(i => inv.PPar[i] == 0).ToArray()), ("k and P-even", Enumerable.Range(0, n).Where(i => Sector(i) == 0).ToArray()) };
    var closedFlags = secSets.Select(s => new WSys(sys, s.Item2).Closed).ToArray();
    rep.Check("C1-stable-sectors-122-108-59", gradingOk && closedFlags.All(x => x) && secSets[0].Item2.Length == 122 && secSets[1].Item2.Length == 108 && secSets[2].Item2.Length == 59,
        $"exact on the tables at lambda = 1/2: the two Z2 labels (k/p by Clifford degree mod 4; spatial parity class P) are gradings of the system: c lies in (k, P-even), M preserves both labels, Q adds them (violations: c {badC}, M {badM}, Q {badQ}). Hence the coordinate subspaces k ({secSets[0].Item2.Length}), P-even ({secSets[1].Item2.Length}) and k and P-even ({secSets[2].Item2.Length}) are stable under Upsilon (direct closure test of c, M, Q on each: {J(closedFlags)}), and for T in (k, P-even) the Jacobian is block diagonal in the four sectors of dimensions {J(Enumerable.Range(0, 4).Select(s => Enumerable.Range(0, n).Count(i => Sector(i) == s)))}");
}
(int[] support, int dim, WSys ws) BuildW(Sys s)
{
    var inS = new bool[s.N]; for (int k = 0; k < s.N; k++) if (!s.C[k].IsZero) inS[k] = true;
    bool grew = true;
    while (grew)
    {
        grew = false;
        for (int k = 0; k < s.N; k++)
        {
            if (inS[k]) continue; bool hit = false;
            for (int i = 0; i < s.N && !hit; i++) if (inS[i] && !s.M[k, i].IsZero) hit = true;
            if (!hit) foreach (var (a, b, _) in s.Qlist[k]) if (inS[a] && inS[b]) { hit = true; break; }
            if (hit) { inS[k] = true; grew = true; }
        }
    }
    var support = Enumerable.Range(0, s.N).Where(k => inS[k]).ToArray(); var ws = new WSys(s, support); int m = support.Length;
    // exact closure inside the coordinate subspace: the span of c under v -> M v and (u,v) -> Q(u,v)
    var ech = new Echelon(); var vecs = new List<Q[]>();
    bool Add(Q[] v) { if (v.All(x => x.IsZero)) return false; if (ech.Add(v)) { vecs.Add(v); return true; } return false; }
    Add(ws.C); int doneLin = 0; var donePairs = new HashSet<(int, int)>();
    while (ech.Dim < m)
    {
        int cnt = vecs.Count; bool g2 = false;
        for (int a = doneLin; a < cnt; a++) g2 |= Add(ws.Mapply(vecs[a]));
        doneLin = cnt;
        for (int a = 0; a < cnt && ech.Dim < m; a++) for (int b = a; b < cnt && ech.Dim < m; b++) { if (!donePairs.Add((a, b))) continue; g2 |= Add(ws.Qsym(vecs[a], vecs[b])); }
        if (!g2) break;
    }
    return (support, ech.Dim, ws);
}
var wRes = RunJobs(syss.Select(s => (Func<(int[], int, WSys)>)(() => BuildW(s))).ToArray());
Log("W built");
var (wSupport, wDim, wsMain) = wRes[1];
{
    var degCount = wSupport.GroupBy(i => inv.Deg[i]).OrderBy(g => g.Key).Select(g => $"{g.Key}:{g.Count()}").ToArray();
    var degLeg = wSupport.GroupBy(i => (inv.Deg[i], inv.Leg[i])).OrderBy(g => g.Key).Select(g => $"({g.Key.Item1},{g.Key.Item2}):{g.Count()}").ToArray();
    bool inSec0 = wSupport.All(i => Sector(i) == 0); bool sameAsExpl = wSupport.SequenceEqual(explWIndex);
    bool ok = wDim == 55 && wSupport.Length == 55 && wsMain.Closed && inSec0 && string.Join(" ", degCount) == "1:3 2:3 5:13 6:16 9:13 10:7";
    rep.Check("C2-minimal-stable-subspace-W-has-dimension-55", ok,
        $"lambda = 1/2. Upper bound: the support closure of c under the sparsity patterns of M and Q is a coordinate subspace of dimension {wSupport.Length}, and the system restricted to it is closed (no component of c, M, Q leaves it: {wsMain.Closed}); W lies inside it. Lower bound: the exact rational echelon closure of c under v -> M v and (u,v) -> Q(u,v) inside it reaches dimension {wDim}. So W is this coordinate subspace, dim W = {wDim}; Clifford degrees {string.Join(" ", degCount)}; by (degree, leg) {string.Join(" ", degLeg)}; W lies in (k, P-even): {inSec0}; same 55 coordinates as the exploration's W: {sameAsExpl}; reduced system: nonzero c {wsMain.NnzC}, M {wsMain.NnzM}, Q {wsMain.NnzQ}. Method differs from the exploration (which ran the echelon closure in all 216 coordinates)");
}

// ================================================================ D: structural facts
int[] highRows = Enumerable.Range(0, n).Where(i => inv.Deg[i] >= 13).ToArray(); int k0idx = Enumerable.Range(0, n).First(i => inv.Deg[i] == 0);
{
    bool cOdd = Enumerable.Range(0, n).All(k => sys.C[k].IsZero || inv.Deg[k] % 2 == 1); int badM = 0, badQ = 0;
    for (int k = 0; k < n; k++)
    {
        for (int i = 0; i < n; i++) if (!sys.M[k, i].IsZero && inv.Deg[k] % 2 == inv.Deg[i] % 2) badM++;
        foreach (var (a, b, _) in sys.Qlist[k]) if ((inv.Deg[a] + inv.Deg[b] + inv.Deg[k]) % 2 != 1) badQ++;
    }
    rep.Check("D1-grade-involution-makes-the-sign-of-kappa-immaterial", cOdd && badM == 0 && badQ == 0,
        $"exact on the tables at lambda = 1/2: c has odd Clifford degree ({cOdd}), M flips the degree parity (violations {badM}), every nonzero Q entry has parity(i) + parity(l) + parity(k) odd (violations {badQ}). With alpha = (-1)^degree this gives Upsilon_kappa(alpha T) = -alpha Upsilon_(-kappa)(T): the solution sets at kappa and -kappa are in bijection [proved]");
}
{
    bool rowsZero = highRows.All(k => sys.C[k].IsZero && sys.Ch[k].IsZero && sys.Qx[k].Count == 0 && Enumerable.Range(0, n).All(i => sys.M[k, i].IsZero && sys.L1[k, i].IsZero));
    int otherZeroRows = Enumerable.Range(0, n).Count(k => !highRows.Contains(k) && sys.C[k].IsZero && sys.Qx[k].Count == 0 && Enumerable.Range(0, n).All(i => sys.M[k, i].IsZero));
    rep.Check("D2-no-component-of-the-operator-on-the-degree-13-14-invariants", rowsZero && highRows.Length == 4,
        $"the {highRows.Length} invariants of Clifford degree 13 and 14 (indices {J(highRows)}, sectors {J(highRows.Select(Sector))}): the rows of the constant part, of the linear part and of the bilinear table vanish identically: {rowsZero}. So E3A(F_A) has no component on them for ANY invariant A; for kappa != 0 the equation forces these four coordinates of every solution to vanish, and at kappa = 0 there are 212 equations in 216 unknowns (other identically vanishing rows: {otherZeroRows}) [proved, lambda = 1/2]");
}
{
    bool colZero = Enumerable.Range(0, n).All(k => sys.M[k, k0idx].IsZero && sys.L1[k, k0idx].IsZero && sys.Qx[k].Keys.All(key => key.Item1 != k0idx && key.Item2 != k0idx));
    var c = new Q[n]; c[sampleBasis[2]] = F(2, 3); c[sampleBasis[3]] = -Q.One; var T = sys.FromCoords(c);
    var c2 = (Q[])c.Clone(); c2[k0idx] += F(7, 5); var T2 = sys.FromCoords(c2);
    bool sameF = Cliff<Q>.Same(sys.Cl.Curv(Cliff<Q>.FormAdd(sys.Bf, T, Q.One)), sys.Cl.Curv(Cliff<Q>.FormAdd(sys.Bf, T2, Q.One)));
    bool isCentral = Enumerable.Range(0, NAX).All(a => sys.Forms[k0idx][a].Count == (a == 13 ? 1 : 0)) && sys.Forms[k0idx][13].ContainsKey(0);
    rep.Check("D3-central-shift-leaves-the-curvature-unchanged", colZero && sameF && isCentral && geos[MAIN].NoTraceComponentInBrackets(),
        $"the degree-0 invariant (index {k0idx}, sector {Sector(k0idx)}) is theta^I (x) 1 ({isCentral}); [m,m] has no component along I; its column is absent from the linear part and from the bilinear table ({colZero}); the Wang curvature of B + T and of B + T + (7/5) theta^I (x) 1 coincide for a sample T ({sameF}). So Upsilon(T + t theta^I (x) 1) = Upsilon(T) + kappa t theta^I (x) 1. Its own equation (row {k0idx}): constant {sys.C[k0idx]}, linear entries {Enumerable.Range(0, n).Count(i => !sys.M[k0idx, i].IsZero)}, bilinear entries {sys.Qlist[k0idx].Length}");
}

// ================================================================ E(i): the large-|kappa| box
Q kStarMain = F(603, 8);
var tailJobs = new List<Func<Tail.Result>>();
Q[] kStars = { F(553, 8), F(603, 8), F(155, 2) };
for (int s = 0; s < 3; s++) { int ss = s; tailJobs.Add(() => Tail.Check(wRes[ss].Item3.C, wRes[ss].Item3.M, wRes[ss].Item3.Qd, kStars[ss], false)); tailJobs.Add(() => Tail.Check(syss[ss].C, syss[ss].M, syss[ss].Qlist, kStars[ss], true)); }
double thresholdFloat = 0; var tailRes = new Tail.Result[6];
{
    var thr = new double[1];
    var all = new List<Func<int>>(); for (int t = 0; t < 6; t++) { int tt = t; all.Add(() => { tailRes[tt] = tailJobs[tt](); return 0; }); }
    all.Add(() => { thr[0] = Tail.MajorantThreshold(wsMain.C, wsMain.M, wsMain.Qd); return 0; });
    RunJobs(all); thresholdFloat = thr[0];
}
Log("tail boxes done");
var tailW = tailRes[2]; var tailFull = tailRes[3];
{
    bool contained = tailW.W.Length == 55 && tailFull.W.Length == n && Enumerable.Range(0, 55).All(a => !(tailW.W[a] > tailFull.W[wSupport[a]]));
    bool ok = tailW.SelfMap && tailW.Contraction && tailFull.SelfMap && tailFull.Contraction;
    rep.Check("E1-perturbative-root-unique-in-an-explicit-box-for-kappa-at-least-603-over-8", ok,
        $"lambda = 1/2, kappa* = 603/8 = 75.375. Reduced system on W (55): self-map |c| + |M| w + |Q|(w,w) <= kappa* w: {tailW.SelfMap}; contraction |M| v + |Q|(w,v) + |Q|(v,w) < kappa* v: {tailW.Contraction} (both componentwise, rational arithmetic; box max w = {tailW.MaxW:F5}). Full system (216, box of positive width in all coordinates): self-map {tailFull.SelfMap}, contraction {tailFull.Contraction} (max w = {tailFull.MaxW:F5}). The W-box lies inside the full box: {contained}. Hence for every real kappa with |kappa| >= 603/8 there is exactly one solution in the full box; it lies in W and is the perturbative root T = -E3A(F_B)/kappa + O(kappa^-2) [certified]. Float only: the majorant iteration on W first converges near kappa = {thresholdFloat:F4}");
}

// ================================================================ E(ii), E(iii): certified continuation
// Four chains of interval certificates. A chain never changes the sign of the determinant of the reduced Jacobian
// silently: on X, Y and C1 a certificate with the other sign is rejected; on C2 a change of curve ("hop") is allowed
// and recorded.
//   X  : the perturbative curve, from 8224/1024 = 8.03125 up to 76
//   Y  : the curve on which the exploration's low-kappa "perturbative" intervals lie, from 7830/1024 up to 9.25
//   C1 : the low curve, from -1/1024 up to 3/2
//   C2 : the exploration's "second branch", from 3/2 up to 76 (with hops)
var certifier = new Certifier(wsMain);
double D1024(int k) => k / 1024.0;
string descendNote;
double[] xSeedLow;
{
    // own starting guess on X at 8.03125: natural continuation downward from kappa = 9 in steps of 1/1024 (float)
    var T = (double[])SeedAt("P", 9.0).Clone(); bool okD = wsMain.Newton(ref T, 9.0); int sign9 = Fl.DetSign(wsMain.J(T, 9.0)); double maxStep = 0; int signChanges = 0;
    for (int k = 9216 - 1; k >= 8224 && okD; k--)
    {
        double kap = D1024(k); var Tn = (double[])T.Clone(); okD = wsMain.Newton(ref Tn, kap);
        double dv = 0; for (int i = 0; i < 55; i++) dv = Math.Max(dv, Math.Abs(Tn[i] - T[i])); maxStep = Math.Max(maxStep, dv);
        if (Fl.DetSign(wsMain.J(Tn, kap)) != sign9) signChanges++;
        T = Tn;
    }
    xSeedLow = T; descendNote = $"float descent from kappa = 9 to 8.03125 in 992 steps: converged {okD}, determinant sign {sign9} throughout (changes: {signChanges}), largest coordinate step {maxStep:E2}";
}
var chunkDefs = new List<(string chain, double a, double b, string seedBranch)>();
{
    double[] c1 = { D1024(-1), 0.0625, 0.125, 0.1875, 0.25, 0.3125, 0.375, 0.4375, 0.5, 0.5625, 0.625, 0.6875, 0.75, 0.8125, 0.875, 0.9375, 1.0, 1.125, 1.25, 1.375, 1.5 };
    double[] c2 = { 1.5, 2.5, 5, 8.25, 11, 12.5, 16, 20, 24, 30, 45, 60, 76 };
    double[] xb = { D1024(8224), 9, 12, 20, 40, 76 };
    double[] yb = { D1024(7830), D1024(7831), D1024(7832), D1024(7836), D1024(7840), D1024(7848), D1024(7856), D1024(7872), 7.75, 8, 9.25 };
    for (int i = 0; i + 1 < c1.Length; i++) chunkDefs.Add(("C1", c1[i], c1[i + 1], "C1"));
    for (int i = 0; i + 1 < c2.Length; i++) chunkDefs.Add(("C2", c2[i], c2[i + 1], "C2"));
    for (int i = 0; i + 1 < xb.Length; i++) chunkDefs.Add(("X", xb[i], xb[i + 1], i == 0 ? "own" : "P"));
    for (int i = 0; i + 1 < yb.Length; i++) chunkDefs.Add(("Y", yb[i], yb[i + 1], "P"));
}
IEnumerable<double[]> AltSeeds(string br, double kap)
{
    var pts = seedBranches[br];
    foreach (var p in pts.Where(p => p.k > kap).OrderBy(p => p.k).Take(4)) yield return p.T;
    foreach (var p in pts.Where(p => p.k <= kap).OrderByDescending(p => p.k).Take(2)) yield return p.T;
}
var chunkRes = new (List<IntervalCert> list, string status, int retries, double secs, List<string> hops)[chunkDefs.Count];
Parallel.For(0, chunkDefs.Count, Report.PO, ci =>
{
    var (chain, a, b, sb) = chunkDefs[ci]; var sw = Stopwatch.StartNew();
    var seed = sb == "own" ? xSeedLow : SeedAt(sb, a);
    var l = certifier.Cover(a, b, seed, out string st, out int retries, out var hops, chain == "C2" ? k => AltSeeds("C2", k) : null, chain == "X" ? 1 : chain == "Y" ? -1 : 0);
    chunkRes[ci] = (l, st, retries, sw.Elapsed.TotalSeconds, hops);
});
Log("continuation certificates done");
var chainIv = new Dictionary<string, List<IntervalCert>>();
foreach (string ch in new[] { "C1", "C2", "X", "Y" })
    chainIv[ch] = Enumerable.Range(0, chunkDefs.Count).Where(ci => chunkDefs[ci].chain == ch).SelectMany(ci => chunkRes[ci].list).OrderBy(c => Fl.D(c.Lo)).ThenBy(c => Fl.D(c.Hi)).ToList();
// pseudo-arclength follower (floating point): accepted points (kappa, norm, det sign of the reduced Jacobian) and turning points
(List<(double k, double nrm, int sgn)> pts, List<(double k, double nrm)> turns) ArcFollow(double[] T0, double kap0, int dir, double hMax, int maxSteps, double kLo, double kHi, int maxTurns)
{
    int m = wsMain.Mdim; var pts = new List<(double, double, int)>(); var turns = new List<(double, double)>();
    var z = T0.Append(kap0).ToArray();
    double[]? Tangent(double[] zz, double[] prev)
    {
        var a = new double[m + 1, m + 1]; var jm = wsMain.J(zz.Take(m).ToArray(), zz[m]);
        for (int i = 0; i < m; i++) { for (int j = 0; j < m; j++) a[i, j] = jm[i, j]; a[i, m] = zz[i]; }
        for (int j = 0; j <= m; j++) a[m, j] = prev[j];
        var rhs = new double[m + 1]; rhs[m] = 1; var t = Fl.Solve(a, rhs); if (t == null) return null;
        double nr = Math.Sqrt(t.Sum(x => x * x)); return t.Select(x => x / nr).ToArray();
    }
    var t0 = new double[m + 1]; t0[m] = dir; var tan = Tangent(z, t0) ?? t0; double h = Math.Min(1e-3, hMax);
    for (int step = 0; step < maxSteps && h > 1e-12; step++)
    {
        var zp = z.Zip(tan, (x, y) => x + h * y).ToArray(); var zc = (double[])zp.Clone(); bool conv = false;
        for (int it = 0; it < 10; it++)
        {
            var f = wsMain.F(zc.Take(m).ToArray(), zc[m]); double arc = 0; for (int j = 0; j <= m; j++) arc += tan[j] * (zc[j] - zp[j]);
            var r = f.Append(arc).ToArray(); if (r.Max(Math.Abs) < 1e-13) { conv = true; break; }
            var a = new double[m + 1, m + 1]; var jm = wsMain.J(zc.Take(m).ToArray(), zc[m]);
            for (int i = 0; i < m; i++) { for (int j = 0; j < m; j++) a[i, j] = jm[i, j]; a[i, m] = zc[i]; }
            for (int j = 0; j <= m; j++) a[m, j] = tan[j];
            var d = Fl.Solve(a, r); if (d == null) break; for (int j = 0; j <= m; j++) zc[j] -= d[j];
        }
        var tn = conv ? Tangent(zc, tan) : null;
        double cos = 0; if (tn != null) for (int j = 0; j <= m; j++) cos += tn[j] * tan[j];
        if (tn == null || cos < 0.95) { h *= 0.5; continue; }
        // a turning point lies inside this step: shrink the step until it is located, then pass it
        if (tn[m] * tan[m] < 0 && h > 1e-9) { h *= 0.5; continue; }
        if (tn[m] * tan[m] < 0) turns.Add((0.5 * (z[m] + zc[m]), Math.Sqrt(zc.Take(m).Sum(x => x * x))));
        z = zc; tan = tn; h = Math.Min(h * 1.3, hMax);
        pts.Add((z[m], Math.Sqrt(z.Take(m).Sum(x => x * x)), Fl.DetSign(wsMain.J(z.Take(m).ToArray(), z[m]))));
        if (z[m] > kHi || z[m] < kLo || turns.Count >= maxTurns) break;
    }
    return (pts, turns);
}
if (Environment.GetEnvironmentVariable("P671_ARC") is string arcSpec)
{
    // diagnostic only: P671_ARC=chain,kappaStart,detSign,direction,hMax,maxSteps,kLo,kHi,maxTurns
    var ps = arcSpec.Split(','); var cu = System.Globalization.CultureInfo.InvariantCulture; double ks = double.Parse(ps[1], cu); int wantSign = int.Parse(ps[2]);
    var c0 = chainIv[ps[0]].Where(c => c.DetSign == wantSign).OrderBy(c => Math.Abs(Fl.D(c.K0) - ks)).First();
    var (pts, turns) = ArcFollow(c0.Tf, Fl.D(c0.K0), int.Parse(ps[3]), double.Parse(ps[4], cu), int.Parse(ps[5]), double.Parse(ps[6], cu), double.Parse(ps[7], cu), int.Parse(ps[8]));
    Console.WriteLine($"arc start kappa {Fl.D(c0.K0):F6} |T| {c0.NormT:F6} sign {c0.DetSign}; {pts.Count} points");
    int every = Math.Max(1, pts.Count / 60); for (int i = 0; i < pts.Count; i++) if (i % every == 0 || i == pts.Count - 1 || (i > 0 && pts[i].sgn != pts[i - 1].sgn)) Console.WriteLine($"arc {i} kappa {pts[i].k:F7} |T| {pts[i].nrm:F6} det sign {pts[i].sgn}");
    foreach (var (k, nrm) in turns) Console.WriteLine($"arc TURN kappa {k:F7} |T| {nrm:F6}");
    return 0;
}
if (Environment.GetEnvironmentVariable("P671_DUMP") is string dumpPath)
    File.WriteAllLines(dumpPath, chainIv.SelectMany(kv => kv.Value.Select(c => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{kv.Key} {Fl.D(c.K0):F9} {Fl.D(c.H):E3} {c.DetSign} {Fl.D(c.Quality):F3} {c.NormT:F6} {Fl.D(c.RhoS):E2} {Fl.D(c.RhoU):E2}"))));
static (bool ok, Q reached) Covers(IEnumerable<IntervalCert> ivs, Q a, Q b)
{
    Q end = a; bool any = false;
    foreach (var c in ivs.OrderBy(c => c.Lo)) { if (c.Lo > end) break; any = true; if (c.Hi > end) end = c.Hi; }
    return (any && !(end < b), end);
}
(int junctions, int direct, int bridged, int failed, List<string> failedAt) Junctions(List<IntervalCert> ivs)
{
    int direct = 0, bridged = 0, failed = 0, cnt = 0; var where = new List<string>();
    for (int i = 0; i + 1 < ivs.Count; i++)
    {
        var a = ivs[i]; var b = ivs[i + 1]; cnt++;
        Q hiMin = a.Hi < b.Hi ? a.Hi : b.Hi; Q loMax = a.Lo > b.Lo ? a.Lo : b.Lo;
        if (hiMin < loMax) { failed++; where.Add(Dec(a.Hi, 6)); continue; }
        Q mid = (hiMin + loMax) * F(1, 2);
        if (Certifier.SameSolutionAt(a, b, mid) || Certifier.SameSolutionAt(a, b, hiMin) || Certifier.SameSolutionAt(a, b, loMax)) { direct++; continue; }
        // bridging point certificate inside the overlap
        double km = Fl.D(mid); var guess = new double[a.Tf.Length]; for (int k = 0; k < guess.Length; k++) guess[k] = a.Tf[k] + (km - Fl.D(a.K0)) * a.T1f[k];
        var br = certifier.Certify(km, guess, 1e-11, 80, true, 0.5, true);
        if (br != null && Certifier.RadiiValid(br) && !(br.K0 < loMax) && !(br.K0 > hiMin) && Certifier.SameSolutionAt(a, br, br.K0) && Certifier.SameSolutionAt(br, b, br.K0)) { bridged++; continue; }
        failed++; where.Add($"{Dec(mid, 6)} (det signs {a.DetSign},{b.DetSign}; norms {a.NormT:F4},{b.NormT:F4})");
    }
    return (cnt, direct, bridged, failed, where);
}
var junc = new Dictionary<string, (int junctions, int direct, int bridged, int failed, List<string> failedAt)>();
{
    var names = new[] { "C1", "C2", "X", "Y" };
    var jr = RunJobs(names.Select(nm => (Func<(int, int, int, int, List<string>)>)(() => Junctions(chainIv[nm]))).ToArray());
    for (int i = 0; i < names.Length; i++) junc[names[i]] = jr[i];
}
Log("junction checks done");
bool radiiAll = chainIv.Values.SelectMany(l => l).All(Certifier.RadiiValid);
string ChunkInfo(string ch) => string.Join("; ", Enumerable.Range(0, chunkDefs.Count).Where(ci => chunkDefs[ci].chain == ch).Select(ci => $"[{chunkDefs[ci].a:G8},{chunkDefs[ci].b:G8}]: {chunkRes[ci].list.Count} intervals, {chunkRes[ci].retries} retries, {chunkRes[ci].status}{(chunkRes[ci].hops.Count > 0 ? ", hops: " + string.Join(", ", chunkRes[ci].hops) : "")}"));
string SignInfo(string ch) => string.Join(",", chainIv[ch].Select(c => c.DetSign).Distinct());
// point certificate (100 fractional bits, exact Newton polish) tied to the interval certificate of a chain covering kappa
IntervalCert? PointCert(string chain, double kap)
{
    Q kq = Fl.Exact(kap); var c = chainIv[chain].FirstOrDefault(x => !(x.Lo > kq) && !(x.Hi < kq)); if (c == null) return null;
    var guess = new double[55]; for (int i = 0; i < 55; i++) guess[i] = c.Tf[i] + (kap - Fl.D(c.K0)) * c.T1f[i];
    var pc = certifier.Certify(kap, guess, 1e-11, 100, true, 0.5, true);
    if (pc == null || !Certifier.RadiiValid(pc) || pc.K0 != kq) return null;
    // the point certificate is on the same curve: its small ball lies in the uniqueness ball of the interval certificate
    return Certifier.SameSolutionAt(pc, c, kq) ? pc : null;
}
static bool Disjoint(IntervalCert a, IntervalCert b)
{
    // two point certificates at the same kappa whose small balls are disjoint in some coordinate (exact)
    if (a.K0 != b.K0) return false;
    for (int k = 0; k < a.T.Length; k++) { var d = a.Centre(k, a.K0) - b.Centre(k, a.K0); if (d.Sign < 0) d = -d; if (d > a.RhoS * a.Weight(k) + b.RhoS * b.Weight(k)) return true; }
    return false;
}
Q xLo = new Q(8224, 1024), xHi = (Q)76, yLo = new Q(7830, 1024), yHi = F(37, 4);
var covX = Covers(chainIv["X"], xLo, xHi); var covY = Covers(chainIv["Y"], yLo, yHi);
bool xContinuous = covX.ok && junc["X"].failed == 0, yContinuous = covY.ok && junc["Y"].failed == 0;
{
    // the chain X is the perturbative root: at kappa = 603/8, 303/4, 76 a point certificate on the chain lies inside the box of E1
    var inside = new List<string>(); bool allInside = true;
    foreach (double kd in new[] { 75.375, 75.75, 76.0 })
    {
        var pc = PointCert("X", kd);
        bool ins = pc != null && tailW.W.Length == 55 && Enumerable.Range(0, 55).All(k => !(QAbs(pc.Centre(k, pc.K0)) + pc.RhoS * pc.Weight(k) > tailW.W[k]));
        allInside &= ins; inside.Add($"kappa = {kd}: {ins}");
    }
    var jx = junc["X"]; var ivs = chainIv["X"];
    bool ok = covX.ok && allInside && radiiAll && jx.failed == 0 && SignInfo("X") == "1";
    rep.Check("E2-perturbative-branch-one-certified-curve-from-8224-over-1024-to-the-box", ok,
        $"lambda = 1/2, reduced system on W. Chain X: {ivs.Count} exact interval certificates of my own cover [8224/1024 = 8.03125, 76] contiguously (exact: {covX.ok}; reached {Dec(covX.reached, 6)}); smallest half-width {(ivs.Count > 0 ? Sci(ivs.Min(c => c.H)) : "-")}. Every certificate: exactly one solution in a ball around a dyadic centre line for EVERY kappa of its interval, and the Jacobian is invertible there (radii re-checked from the stored exact data on all certificates of all chains: {radiiAll}). ONE continuous curve: at each of the {jx.junctions} junctions of consecutive intervals the two certified solutions coincide (small ball of one inside the uniqueness ball of the other at a common kappa; exact): {jx.direct} directly, {jx.bridged} through a bridging point certificate, {jx.failed} not shown. It IS the perturbative root: point certificates on the chain lie inside the box of E1 at {string.Join(", ", inside)}. Determinant sign of the reduced Jacobian at the centres (float): {SignInfo("X")}. Starting guess at the lower end: {descendNote}. Chunks: {ChunkInfo("X")}. The lower end 8.03125 is a choice of mine just above the first turning point of this curve (E6, float)");
}
IntervalCert? xAt85 = PointCert("X", 8.5), yAt85 = PointCert("Y", 8.5), xAt9 = PointCert("X", 9.0), yAt9 = PointCert("Y", 9.0), xAtLow = PointCert("X", D1024(8224)), yAtLow = PointCert("Y", D1024(8224)), yAt8 = PointCert("Y", 8.0);
{
    bool d85 = xAt85 != null && yAt85 != null && Disjoint(xAt85, yAt85), d9 = xAt9 != null && yAt9 != null && Disjoint(xAt9, yAt9), dLow = xAtLow != null && yAtLow != null && Disjoint(xAtLow, yAtLow);
    var jy = junc["Y"]; var ivs = chainIv["Y"];
    bool ok = covY.ok && jy.failed == 0 && d85 && d9 && dLow && xContinuous && SignInfo("Y") == "-1" && yAt8 != null;
    rep.Check("E3-low-kappa-intervals-of-the-exploration-lie-on-a-different-curve-DISAGREEMENT", ok,
        $"DISAGREEMENT WITH THE EXPLORATION (its item 'certified continuation of the perturbative branch down to kappa = 7.6484, ending in a fold near 7.6471'). Chain Y: {ivs.Count} interval certificates cover [7830/1024 = 7.646484, 37/4] contiguously (exact: {covY.ok}), ONE continuous curve ({jy.junctions} junctions: {jy.direct} direct, {jy.bridged} bridged, {jy.failed} not shown); determinant sign (float) {SignInfo("Y")}. On the common range [8.03125, 9.25] the curves X and Y are DIFFERENT: certified balls disjoint at kappa = 8.03125: {dLow}, 8.5: {d85}, 9: {d9} (coordinate norms X/Y at 8.5: {xAt85?.NormT:F5}/{yAt85?.NormT:F5}; at 9: {xAt9?.NormT:F5}/{yAt9?.NormT:F5}). Both are continuous curves of regular solutions, so they coincide nowhere on that range. The solution the exploration lists as 'perturbative branch, kappa = 8' (coordinate norm 0.63849) is the point of Y at kappa = 8 (norm {yAt8?.NormT:F5}); the perturbative root at kappa = 20 lies on X. Hence the exploration's chain of intervals from 7.6484 to 78 is NOT a continuation of one branch: it changes curve somewhere between kappa = 8 and 20 (consecutive certificates were never compared; its same-branch check was made near kappa = 76 only). Comparing the norms stored in its certificate files with my two chains places the change between its centres 8.03287 (on Y) and 8.03567 (on X), where the two curves differ by less than 1e-4 in norm [inferred, done outside this program]. What stands: its intervals certify EXISTENCE for each kappa. What does not: 'the perturbative branch continues down to 7.6484' and 'ends in a fold near 7.6471'. Chunks Y: {ChunkInfo("Y")}");
}
Q zeroQ = Q.Zero;
var covC1 = Covers(chainIv["C1"], new Q(-1, 1024), F(3, 2)); var covC2a = Covers(chainIv["C2"].Where(c => !(c.Lo > F(33, 4))), F(3, 2), F(33, 4)); var covC2 = Covers(chainIv["C2"], F(3, 2), (Q)76);
var covMain = Covers(chainIv["C1"].Concat(chainIv["C2"].Where(c => !(c.Lo > F(33, 4)))).Concat(chainIv["X"]), zeroQ, kStarMain);
var covSecond = Covers(chainIv["C1"].Concat(chainIv["C2"]), zeroQ, kStarMain);
int c2Hops = Enumerable.Range(0, chunkDefs.Count).Where(ci => chunkDefs[ci].chain == "C2").Sum(ci => chunkRes[ci].hops.Count);
{
    int nC1 = chainIv["C1"].Count, nC2 = chainIv["C2"].Count; var j1 = junc["C1"]; var j2 = junc["C2"];
    bool ok = covC1.ok && covC2a.ok && covMain.ok && tailW.SelfMap && tailW.Contraction && radiiAll && j1.failed == 0;
    rep.Check("E4-a-real-solution-in-W-exists-for-every-real-kappa", ok,
        $"lambda = 1/2. My own certificates: chain C1 (the low curve): {nC1} intervals cover [-1/1024, 3/2] (exact: {covC1.ok}; one continuous curve: {j1.junctions} junctions, {j1.direct} direct, {j1.bridged} bridged, {j1.failed} not shown; determinant sign {SignInfo("C1")}); chain C2 covers [3/2, 33/4] (exact: {covC2a.ok}); chain X covers [8.03125, 76]. Together they cover [0, 603/8] contiguously (exact: {covMain.ok}; reached {Dec(covMain.reached, 6)}) and overlap the box of E1, which holds from 603/8 on. With D1 (kappa -> -kappa): for EVERY real kappa the displacement equation has a real Aff(4)-invariant solution in W [certified; no part of this statement rests on the exploration's certificates]. Second cover as in the exploration (C1 and C2 only, up to 603/8): {covSecond.ok} (reached {Dec(covSecond.reached, 6)}); chain C2 has {nC2} intervals on [3/2, 76] (contiguous: {covC2.ok}) and is NOT one curve: {c2Hops} recorded changes of curve inside chunks, {j2.failed} junctions where the two certified solutions are not shown to coincide{(j2.failed > 0 ? " (near kappa = " + string.Join("; ", j2.failedAt.Take(12)) + ")" : "")}, determinant signs {SignInfo("C2")}. For existence a change of curve is harmless. Chunks C1: {ChunkInfo("C1")}. Chunks C2: {ChunkInfo("C2")}. The exploration used 1048 intervals on C1 and C2");
}
// ---- spot audit of the interval certificates (a falsification test of the certificate arithmetic, not a proof)
{
    var sample = new List<(string ch, IntervalCert c)>(); var r2 = new Random(1671);
    foreach (string ch in new[] { "C1", "C2", "X", "Y" }) { var l = chainIv[ch]; for (int t = 0; t < 12 && l.Count > 0; t++) sample.Add((ch, l[r2.Next(l.Count)])); foreach (var c in l.OrderBy(c => c.H).Take(3)) sample.Add((ch, c)); foreach (var c in l.OrderByDescending(c => c.Quality).Take(3)) sample.Add((ch, c)); }
    var res = RunJobs(sample.Select(sc => (Func<(int tested, int ok)>)(() =>
    {
        int tested = 0, ok = 0; var c = sc.c; BigInteger grid = BigInteger.One << 30;
        foreach (int side in new[] { -1, 1 })
        {
            // a kappa on the 2^-30 grid inside the interval, as close to the end as the grid allows
            Q end = side < 0 ? c.Lo : c.Hi; var scaled = end * new Q(grid, 1);
            BigInteger fl = BigInteger.Divide(scaled.N - (scaled.N.Sign < 0 ? scaled.D - 1 : 0), scaled.D); BigInteger kk = side < 0 ? (new Q(fl, 1) == scaled ? fl : fl + 1) : fl;
            Q kq = new Q(kk, grid); if (kq < c.Lo || kq > c.Hi) continue;
            double kd = Fl.D(kq); var guess = new double[55]; for (int i = 0; i < 55; i++) guess[i] = c.Tf[i] + (kd - Fl.D(c.K0)) * c.T1f[i];
            var pc = certifier.Certify(kd, guess, 1e-11, 100, true, 0.5, true); tested++;
            if (pc != null && Certifier.RadiiValid(pc) && pc.K0 == kq && Certifier.SmallInsideSmall(pc, c, kq)) ok++;
        }
        return (tested, ok);
    })).ToArray());
    int tested = res.Sum(x => x.tested), good = res.Sum(x => x.ok);
    rep.Check("E5-spot-audit-of-interval-certificates-at-their-ends", tested > 100 && good == tested,
        $"falsification test, not a proof: for {sample.Count} certificates (12 random, the 3 narrowest and the 3 with the largest quality number q on each chain) an independent point certificate with 100 fractional bits was computed at the grid points nearest to both ends of the interval; its certified ball must lie inside the SMALL ball of the interval certificate at that kappa (exact): {good} of {tested}. A wrong radius or a wrong second-order term in the interval certificate would show here first");
}
// ---- turning points (float only)
double xTurn1 = double.NaN, xTurn2 = double.NaN, xTurn3 = double.NaN, yTurn = double.NaN, yTurnNorm = double.NaN; string turnNorms = "";
{
    var cx = chainIv["X"].FirstOrDefault(c => !(c.Lo > F(33, 4)) && !(c.Hi < F(33, 4)));
    if (cx != null)
    {
        var (_, turns) = ArcFollow(cx.Tf, Fl.D(cx.K0), -1, 0.002, 20000, 7.5, 9.0, 3);
        if (turns.Count > 0) xTurn1 = turns[0].k; if (turns.Count > 1) xTurn2 = turns[1].k; if (turns.Count > 2) xTurn3 = turns[2].k;
        turnNorms = string.Join(", ", turns.Select(t => $"{t.nrm:F4}"));
    }
    var cy = chainIv["Y"].FirstOrDefault(c => !(c.Lo > F(31, 4)) && !(c.Hi < F(31, 4)));
    if (cy != null) { var (_, turns) = ArcFollow(cy.Tf, Fl.D(cy.K0), -1, 0.002, 20000, 7.5, 9.0, 1); if (turns.Count > 0) { yTurn = turns[0].k; yTurnNorm = turns[0].nrm; } }
    bool ok = !double.IsNaN(xTurn1) && !double.IsNaN(yTurn) && xTurn1 < 8.03125 && xTurn1 > 7.9 && yTurn < D1024(7830) && yTurn > 7.6;
    rep.Check("E6-turning-points-FLOAT-ONLY", ok,
        $"FLOAT ONLY, no certificate (pseudo-arclength following inside W, step at most 0.002, turning points located by step halving). The perturbative curve X, followed downward from kappa = 8.25, first turns back at kappa ~ {xTurn1:F6}, turns again at ~ {xTurn2:F6}, and then runs down to a third turning point at ~ {xTurn3:F6} (coordinate norms there {turnNorms}): as a function of kappa the perturbative branch ends at ~ {xTurn1:F4}. The curve Y, followed downward from 7.75, turns back at ~ {yTurn:F6} (norm {yTurnNorm:F4}). The exploration's 'fold at 7.647061' (norm 0.879) is neither: it is consistent with the first accepted point AFTER the turning point of Y in a run with arclength steps up to 0.02 (norm above {yTurnNorm:F4}) [inferred]; such steps also pass over the first two turning points of X (with a step bound of 0.004 my follower already misses them). Chain Y is certified to exist at 7830/1024 = 7.646484 < 7.6471 (E3), so 7.6471 is not a turning point of the curve the exploration's low intervals lie on. Consistency required here: the float turning points lie below the certified lower ends of X and Y. DISAGREEMENT with the exploration in a float-only item");
}

// ================================================================ F: structure of the solutions
var pointDefs = new (string label, string br, double kap)[] { ("perturbative curve X, kappa = 20", "X", 20), ("curve Y, kappa = 8 (the exploration's 'perturbative branch, kappa = 8')", "Y", 8), ("second branch C2, kappa = 5", "C2", 5), ("second branch C2, kappa = 20", "C2", 20), ("low curve C1, kappa = 0", "C1", 0) };
var points = new List<(string label, double kap, IntervalCert? pc)>();
foreach (var (label, br, kap) in pointDefs) points.Add((label, kap, PointCert(br, kap)));
{
    var t0 = (double[])seedKappaZero[0].Clone(); var pc = certifier.Certify(0.0, t0, 1e-11, 100, true, 0.5, true);
    points.Add(("second solution in W at kappa = 0 (starting guess from the exploration's multi-start)", 0.0, pc != null && Certifier.RadiiValid(pc) && pc.K0.IsZero ? pc : null));
}
Q[] Full(IntervalCert pc) { var t = new Q[n]; var c = pc.CentreAtK0(); for (int a = 0; a < 55; a++) t[wSupport[a]] = c[a]; return t; }
Q qnFull = Enumerable.Range(0, n).Select(k => sys.Qlist[k].Aggregate(Q.Zero, (s, e) => s + QAbs(e.co))).Max();
Q[] gaugeEps = Array.Empty<Q>();
(bool ok, string detail, Dictionary<string, object> data) StructureJob(int pi)
{
    var (label, kap, pc) = points[pi]; var data = new Dictionary<string, object> { ["solution"] = label };
    if (pc == null) return (false, $"{label}: NO point certificate", data);
    var Tt = Full(pc); Q kq = pc.K0; Q umax = pc.RhoS * pc.MaxWeight; Q pert = (Q)2 * qnFull * umax;
    var jx = sys.Jx(Tt, kq); var sb = new List<string>(); bool ok = true;
    // exact residual of the FULL 216-variable system at the dyadic centre (guards against a reduced system that is not the restriction)
    Q maxRes = sys.Fx(Tt, kq).Aggregate(Q.Zero, (a, x) => QAbs(x) > a ? QAbs(x) : a); bool resOk = maxRes < new Q(1, BigInteger.Pow(10, 20)); ok &= resOk;
    sb.Add($"largest exact residual of the full 216-variable system at the dyadic centre: {Sci(maxRes)} ({resOk})");
    data["kappa"] = kq.ToString(); data["certifiedRadiusWeighted"] = Sci(pc.RhoS); data["coordinateNormOfT"] = pc.NormT;
    // ---- Jacobian
    if (!kq.IsZero)
    {
        var mc = MinorCert.Invertible(jx, pert); ok &= mc.Ok;
        sb.Add($"216 x 216 Jacobian at the true solution invertible: {mc.Ok} (|1 - Y J|_inf = {Sci(mc.Delta)}, |Y|_inf = {Sci(mc.YNorm)}, perturbation bound {Sci(pert)}, total {Sci(mc.Total)} < 1)");
        data["jacobianInvertible"] = mc.Ok;
    }
    else
    {
        // structural upper bound 211 for T in W; certified lower bound by an invertible 211 x 211 minor
        var rowsNz = Enumerable.Range(0, n).Where(k => !highRows.Contains(k)).ToArray(); var colsNz = Enumerable.Range(0, n).Where(i => i != k0idx).ToArray();
        bool zeroRows = highRows.All(k => Enumerable.Range(0, n).All(i => jx[k, i].IsZero)), zeroCol = Enumerable.Range(0, n).All(k => jx[k, k0idx].IsZero);
        bool blockDiag = true; for (int k = 0; k < n; k++) for (int i = 0; i < n; i++) if (!jx[k, i].IsZero && Sector(k) != Sector(i)) blockDiag = false;
        bool differentSectors = highRows.All(k => Sector(k) == 0) && Sector(k0idx) == 2;
        var jf = new double[rowsNz.Length, colsNz.Length]; for (int a = 0; a < rowsNz.Length; a++) for (int b = 0; b < colsNz.Length; b++) jf[a, b] = Fl.D(jx[rowsNz[a], colsNz[b]]);
        var (pr, pcs) = Fl.CompletePivots(jf, 211);
        bool minorOk = false; string minorInfo = "no 211 pivots in floating point";
        if (pr.Length == 211)
        {
            var s0 = new Q[211, 211]; for (int a = 0; a < 211; a++) for (int b = 0; b < 211; b++) s0[a, b] = jx[rowsNz[pr[a]], colsNz[pcs[b]]];
            var mc = MinorCert.Invertible(s0, pert); minorOk = mc.Ok;
            minorInfo = $"|1 - Y S|_inf = {Sci(mc.Delta)}, |Y|_inf = {Sci(mc.YNorm)}, perturbation bound {Sci(pert)}, total {Sci(mc.Total)} < 1: {mc.Ok}";
        }
        bool structural = zeroRows && zeroCol && blockDiag && differentSectors && gradingOk;
        ok &= structural && minorOk;
        sb.Add($"kappa = 0: rank of the 216 x 216 Jacobian at the true solution is EXACTLY 211, corank 5. Upper bound [proved for every T in W]: block diagonal in the four sectors ({blockDiag}), four identically vanishing rows in the sector (k, P-even) and the vanishing column of the central direction in the sector (p, P-even) ({zeroRows}, {zeroCol}, in different sectors: {differentSectors}): rank <= 55 + 63 + 48 + 45. Lower bound [certified]: an invertible 211 x 211 minor at the true solution ({minorInfo})");
        data["jacobianRankAtKappaZero"] = structural && minorOk ? 211 : -1;
        // gauge directions [A, eps] at the rational centre
        var A = Cliff<Q>.FormAdd(sys.Bf, sys.FromCoords(Tt), Q.One); var ech = new Echelon(); int epsCount = 0; bool noScalar = true, inSpan = true;
        foreach (int k in Enumerable.Range(0, n).Where(i => inv.Leg[i] == 2))
        {
            epsCount++; var eps = sys.Forms[k][13]; var dl = Enumerable.Range(0, NAX).Select(a => sys.Cl.Comm(A[a], eps)).ToArray();
            var gc = sys.Coords(dl); if (pi == points.Count - 1 && epsCount <= 3 && !Cliff<Q>.Same(sys.FromCoords(gc), dl)) inSpan = false;
            if (!gc[k0idx].IsZero || dl.Any(mv => mv.ContainsKey(0))) noScalar = false;
            ech.Add(gc);
        }
        ok &= noScalar && inSpan && ech.Dim == 31 && epsCount == 32;
        sb.Add($"directions [A, eps] for the {epsCount} Lorentz-invariant constants eps, at the rational centre of the certified ball: span of dimension {ech.Dim} (exact rational rank at the centre; at most 31 always, since eps = 1 gives 0); none has a scalar part ({noScalar}; a commutator never has one), while the central direction theta^I (x) 1, which lies in the kernel of the Jacobian at kappa = 0 for every T, is purely scalar: the kernel is NOT contained in the span of these directions [proved]");
        data["gaugeSpanDimensionAtCentre"] = ech.Dim;
    }
    // ---- stabiliser of T in so(7,7)
    {
        var g = geos[MAIN].G; var up = new Dictionary<int, Q>();
        for (int a = 0; a < 55; a++) { int i = wSupport[a]; var c = Tt[i]; if (c.IsZero) continue; for (int t = 0; t < inv.Idx[i].Length; t++) Cliff<Q>.Acc(up, inv.Idx[i][t], c * (Q)inv.Val[i][t]); }
        var gens = new List<long[,]>(); for (int c = 0; c < NAX; c++) for (int d = c + 1; d < NAX; d++) { var a = new long[NAX, NAX]; a[c, d] = g[d]; a[d, c] = -g[c]; gens.Add(a); }
        var images = gens.Select(a => { var r = new Dictionary<int, Q>(); foreach (var (ix, v) in up) InvBasis.RhoColumn(a, ix, (row, x) => Cliff<Q>.Acc(r, row, v * (Q)x)); return r; }).ToArray();
        var colList = images.SelectMany(d => d.Keys).Distinct().OrderBy(x => x).ToArray(); var colPos = new Dictionary<int, int>(); for (int c = 0; c < colList.Length; c++) colPos[colList[c]] = c;
        var mf = new double[91, colList.Length]; for (int r = 0; r < 91; r++) foreach (var (ix, v) in images[r]) mf[r, colPos[ix]] = Fl.D(v);
        var (pr, pcs) = Fl.CompletePivots(mf, 85);
        // the six isotropy generators annihilate T exactly (T is invariant)
        bool isoKills = geos[MAIN].K.Select(Geom.IntScaled).All(ks => { var r = new Dictionary<int, Q>(); foreach (var (ix, v) in up) InvBasis.RhoColumn(ks.A, ix, (row, x) => Cliff<Q>.Acc(r, row, v * (Q)x)); return r.Count == 0; });
        bool rankOk = false; string info = "fewer than 85 pivots in floating point";
        if (pr.Length == 85)
        {
            var s0 = new Q[85, 85]; for (int a = 0; a < 85; a++) for (int b = 0; b < 85; b++) s0[a, b] = images[pr[a]].TryGetValue(colList[pcs[b]], out var v) ? v : Q.Zero;
            // |S(T*) - S(Tt)|_inf <= |u|_inf * (max column 1-norm of rho(X)) * sum_i |vec_i|_1, column 1-norm <= 3 max|g|
            Q vecSum = Q.Zero; foreach (int i in wSupport) vecSum += (Q)inv.Val[i].Sum(Math.Abs);
            Q pertS = umax * (Q)(3 * g.Max(Math.Abs)) * vecSum;
            var mc = MinorCert.Invertible(s0, pertS); rankOk = mc.Ok;
            info = $"invertible 85 x 85 minor of X -> X.T at the true solution: total {Sci(mc.Total)} < 1: {mc.Ok}";
        }
        ok &= rankOk && isoKills;
        sb.Add($"stabiliser of T in so(7,7) (acting on m and on Cl): dimension EXACTLY 6 = so(1,3): the six isotropy generators annihilate T ({isoKills}), and the map X -> X.T has rank >= 85 at the true solution [certified: {info}]");
        data["stabiliserDimension"] = rankOk && isoKills ? 6 : -1;
    }
    // ---- curvature
    {
        var fp = new Cliff<Fp>(geos[MAIN]); var Ap = Cliff<Fp>.NewForm();
        for (int a = 0; a < NAX; a++) foreach (var (Jm, v) in sys.Bf[a]) Ap[a][Jm] = Fp.FromQ(v);
        for (int a = 0; a < 55; a++) { int i = wSupport[a]; if (Tt[i].IsZero) continue; var c = Fp.FromQ(Tt[i]); for (int t = 0; t < inv.Idx[i].Length; t++) { int ix = inv.Idx[i][t]; Cliff<Fp>.Acc(Ap[ix / NM], ix % NM, c * Fp.FromQ((Q)(inv.Val[i][t] * geos[MAIN].G[ix / NM]))); } }
        var fpc = fp.Curv(Ap); var cols = fpc.Values.SelectMany(d => d.Keys).Distinct().OrderBy(x => x).Take(3000).ToArray(); var cp = new Dictionary<int, int>(); for (int c = 0; c < cols.Length; c++) cp[cols[c]] = c;
        var rows = fpc.Values.Select(d => { var r = new Fp[cols.Length]; foreach (var (Jm, v) in d) if (cp.TryGetValue(Jm, out int c)) r[c] = v; return r; }).ToList();
        int rank = 0;
        for (int c = 0; c < cols.Length && rank < rows.Count; c++)
        {
            int p = -1; for (int r = rank; r < rows.Count; r++) if (!rows[r][c].IsZero) { p = r; break; }
            if (p < 0) continue; (rows[rank], rows[p]) = (rows[p], rows[rank]); var inv0 = rows[rank][c].Inv();
            for (int r = rank + 1; r < rows.Count; r++) { var f = rows[r][c]; if (f.IsZero) continue; f = f * inv0; for (int t = c; t < cols.Length; t++) if (!rows[rank][t].IsZero) rows[r][t] = rows[r][t] - f * rows[rank][t]; }
            rank++;
        }
        ok &= rank == 91;
        string flat;
        if (!kq.IsZero) flat = "not flat [proved for EVERY solution with kappa != 0: F = 0 would give kappa T = 0, and T = 0 is not a solution since E3A(F_B) != 0]";
        else
        {
            // exact component F_01 at the centre and a crude exact Lipschitz bound
            var A = Cliff<Q>.FormAdd(sys.Bf, sys.FromCoords(Tt), Q.One); var f01 = sys.Cl.CurvComponent(A, 0, 1);
            Q best = Q.Zero; foreach (var v in f01.Values) if (QAbs(v) > best) best = QAbs(v);
            Q L1n(Dictionary<int, Q> mv) { Q s = Q.Zero; foreach (var v in mv.Values) s += QAbs(v); return s; }
            Q Linf(Dictionary<int, Q> mv) { Q s = Q.Zero; foreach (var v in mv.Values) if (QAbs(v) > s) s = QAbs(v); return s; }
            var U = new Q[NAX]; for (int a = 0; a < NAX; a++) { Q s = Q.Zero; foreach (int i in wSupport) s += L1n(sys.Forms[i][a]); U[a] = s * umax; }
            Q gpMax = (Q)sys.Cl.GPl.Max(Math.Abs); Q bound = (Q)2 * gpMax * (U[0] * Linf(A[1]) + U[1] * Linf(A[0]) + U[0] * U[1]);
            for (int c = 0; c < NAX; c++) bound += QAbs(geos[MAIN].C[0, 1, c]) * U[c];
            bool nonflat = best > bound; ok &= nonflat;
            flat = $"not flat [certified: the largest coefficient of F_01 at the centre is {Sci(best)}, the exact bound on its change inside the certified ball is {Sci(bound)}: {nonflat}]";
        }
        sb.Add($"curvature F_(B+T): {flat}; rank of span{{F_ab}} at the rational centre = {rank} of 91 (full rank mod p = 2^61 - 1 on {cols.Length} monomial columns, hence over Q, at the centre)");
        data["curvatureSpanRankAtCentre"] = rank;
    }
    return (ok, $"{label} (|T| ~ {pc.NormT:F5}, certified radius {Sci(pc.RhoS)} in the weighted norm): " + string.Join("; ", sb), data);
}
var structRes = RunJobs(Enumerable.Range(0, points.Count).Select(pi => (Func<(bool, string, Dictionary<string, object>)>)(() => StructureJob(pi))).ToArray());
Log("structure jobs done");
rep.Check("F1-jacobian-invertible-at-four-certified-solutions-isolated", structRes.Take(4).All(r => r.Item1),
    "lambda = 1/2, exact (certified ball in W around a dyadic centre with 100 fractional bits, exact Jacobian at the centre, exact perturbation bound 2 |Y| Qn |T* - T~|): " + string.Join(" || ", structRes.Take(4).Select(r => r.Item2)) + ". Each of these four solutions is an isolated zero of Upsilon in the full 216-dimensional space of invariants, has stabiliser exactly so(1,3), and is not flat");
rep.Check("F2-kappa-zero-solutions-corank-five-kernel-not-gauge", structRes.Skip(4).All(r => r.Item1),
    "lambda = 1/2, two certified solutions in W at kappa = 0: " + string.Join(" || ", structRes.Skip(4).Select(r => r.Item2)) + ". General statement [proved]: at kappa = 0 the corank is at least 4 at every T (four vanishing rows) and at least 5 at every T in W. The exploration reports (float) corank 4 at solutions outside W and 6 at one large solution in (k, P-even); those are NOT ported");
{
    // F_B: rank of the span of its components; lambda = 1/5 stabiliser of T0
    var ech = new Echelon(); var bivIdx = new Dictionary<int, int>(); for (int c = 0; c < NAX; c++) for (int d = c + 1; d < NAX; d++) bivIdx[(1 << c) | (1 << d)] = bivIdx.Count;
    bool biv = true;
    foreach (var mv in FBs[MAIN].Values) { var v = new Q[91]; foreach (var (Jm, x) in mv) { if (!bivIdx.TryGetValue(Jm, out int p)) { biv = false; continue; } v[p] = x; } ech.Add(v); }
    var g5 = geos[0].G; var up0 = new Dictionary<int, Q>(); for (int a = 0; a < NAX; a++) up0[a * NM + (1 << a)] = F(1, g5[a]);
    int killers = 0;
    for (int c = 0; c < NAX; c++) for (int d = c + 1; d < NAX; d++)
        {
            var a = new long[NAX, NAX]; a[c, d] = g5[d]; a[d, c] = -g5[c]; var r = new Dictionary<int, Q>();
            foreach (var (ix, v) in up0) InvBasis.RhoColumn(a, ix, (row, x) => Cliff<Q>.Acc(r, row, v * (Q)x));
            if (r.Count == 0) killers++;
        }
    // the sparse action of so(7,7) generators agrees with the reference action [sigma(X), T_c] - X^b_c T_b (lower components)
    bool actionOk = true; int actionTests = 0;
    {
        var gm = geos[MAIN].G; var clm = sys.Cl;
        foreach (var (c, d) in new[] { (0, 1), (0, 5), (2, 13), (4, 11), (7, 12), (3, 9), (10, 13), (1, 2) })
            foreach (int i in new[] { sampleBasis[0], sampleBasis[4], deg1[1], wSupport[20] })
            {
                actionTests++;
                var a = new long[NAX, NAX]; a[c, d] = gm[d]; a[d, c] = -gm[c]; var aq = new Q[NAX, NAX]; aq[c, d] = (Q)gm[d]; aq[d, c] = (Q)(-gm[c]);
                var viaRho = Cliff<Q>.NewForm();
                foreach (var (row, x) in InvBasis.Rho(a, inv.Idx[i], inv.Val[i])) viaRho[row / NM][row % NM] = (Q)(x * gm[row / NM]);
                var sg = clm.Sigma(aq); var viaRef = Cliff<Q>.NewForm(); var T = sys.Forms[i];
                for (int cc = 0; cc < NAX; cc++)
                {
                    if (T[cc].Count != 0) { clm.AddMul(viaRef[cc], sg, T[cc], Q.One); clm.AddMul(viaRef[cc], T[cc], sg, -Q.One); }
                    for (int bb = 0; bb < NAX; bb++) if (!aq[bb, cc].IsZero && T[bb].Count != 0) Cliff<Q>.AddTo(viaRef[cc], T[bb], -aq[bb, cc]);
                }
                if (!Cliff<Q>.Same(viaRho, viaRef)) actionOk = false;
            }
    }
    bool all6 = actionOk && structRes.All(r => r.Item3.TryGetValue("stabiliserDimension", out var sd) && (int)sd == 6) && structRes.All(r => r.Item3.TryGetValue("curvatureSpanRankAtCentre", out var cr) && (int)cr == 91);
    rep.Check("F3-stabiliser-so13-and-curvature-rank-91-versus-91-and-16", all6 && ech.Dim == 16 && biv && killers == 91,
        $"at all {structRes.Length} certified solutions examined (X at 20, Y at 8, C2 at 5 and 20, two at kappa = 0): stabiliser of T in so(7,7) exactly so(1,3), dimension 6 [certified], and span{{F_ab}} of full rank 91 at the rational centre: {all6}. For comparison: at lambda = 1/5 the form T0 = G_a e^a is annihilated by all {killers} of 91 generators of so(8,6) (stabiliser of dimension 91, exact); the components of F_B at lambda = 1/2 are bivectors ({biv}) spanning a space of dimension {ech.Dim} (exact rational rank). The sparse action of the so(7,7) generators used for the stabiliser equals the reference action [sigma(X), T_c] - X^b_c T_b on {actionTests} (generator, invariant) samples: {actionOk}");
}
{
    // pairing <T,S> = sum_b sum_J -s(J,J) GP[J] g_b t^b_J s^b_J on the invariant basis
    var g = geos[MAIN].G; var gram = new BigInteger[n, n]; var byIdx = new Dictionary<int, List<(int i, long v)>>();
    for (int i = 0; i < n; i++) for (int t = 0; t < inv.Idx[i].Length; t++) { if (!byIdx.TryGetValue(inv.Idx[i][t], out var l)) byIdx[inv.Idx[i][t]] = l = new(); l.Add((i, inv.Val[i][t])); }
    foreach (var (ix, l) in byIdx)
    {
        int Jm = ix % NM; BigInteger d = -(BigInteger)(Cliff<Q>.Sgn(Jm, Jm) * sys.Cl.GPl[Jm]) * g[ix / NM];
        foreach (var (i, v) in l) foreach (var (i2, v2) in l) gram[i, i2] += d * v * v2;
    }
    bool symm = true; for (int i = 0; i < n; i++) for (int j = 0; j < i; j++) if (gram[i, j] != gram[j, i]) symm = false;
    (int, int, int) InertiaOf(int[] idx)
    {
        // connected components of the sparsity graph, exact inertia of each
        var seen = new bool[idx.Length]; int pos = 0, neg = 0, zero = 0;
        for (int s = 0; s < idx.Length; s++)
        {
            if (seen[s]) continue; var comp = new List<int> { s }; seen[s] = true;
            for (int q = 0; q < comp.Count; q++) for (int t = 0; t < idx.Length; t++) if (!seen[t] && !gram[idx[comp[q]], idx[t]].IsZero) { seen[t] = true; comp.Add(t); }
            var b = new BigInteger[comp.Count, comp.Count]; for (int a = 0; a < comp.Count; a++) for (int c = 0; c < comp.Count; c++) b[a, c] = gram[idx[comp[a]], idx[comp[c]]];
            var (p, ng, z) = XLA.Inertia(b); pos += p; neg += ng; zero += z;
        }
        return (pos, neg, zero);
    }
    var all = InertiaOf(Enumerable.Range(0, n).ToArray()); var kk = InertiaOf(Enumerable.Range(0, n).Where(i => inK[i]).ToArray()); var pp = InertiaOf(Enumerable.Range(0, n).Where(i => !inK[i]).ToArray()); var oo = InertiaOf(Enumerable.Range(0, n).Where(i => inv.Deg[i] % 2 == 1).ToArray());
    rep.Check("F4-pairing-inertia-on-the-invariants-112-104", symm && all == (112, 104, 0) && kk == (63, 59, 0) && pp == (49, 45, 0),
        $"pairing <T,S> = sum_j g^jj p(T_j,S_j), p(X,Y) = -scalar part of XY, on the 216 invariants at lambda = 1/2: exact integer Gram, symmetric {symm}; EXACT inertia (fraction-free congruence on the connected blocks): {all}; restricted to k: {kk}; to p: {pp}; to odd degree: {oo}. The exploration had these from floating-point spectra; here they are exact");
}

// ================================================================ G: other members of the operator family, other lambda
{
    bool span = resA.Skip(13).Take(4).All(r => r.Item1);
    bool fbZero = Enumerable.Range(0, 4).All(li => Cliff<Q>.IsZero(cls[li].E3(FBs[li], 1, -1)));
    rep.Check("G1-commutator-type-member-zero-displacement-solves-it", span && fbZero,
        $"E3C(w)_j = sum_(a<b) [G_jab, w^ab]. E3C(F) = 0 for F_ab = (1/4) R_cdab G^c G^d on ALL Kulkarni-Nomizu products of elementary symmetric tensors, in each of the four Gram frames: " + string.Join("; ", resA.Skip(13).Take(4).Select(r => r.Item2)) + $". These products span the algebraic curvature tensors [recalled], so by linearity E3C(F) = 0 for every Riemann-type curvature of these four metrics [proved]; directly, E3C(F_B) = 0 at lambda = 1/5, 1/3, 1/2, 1: {fbZero}. Hence T = 0 solves n_E E3C(F_B + d_B T + T^T) + kappa T = 0 for every kappa: whether the solution must be displaced from the background DEPENDS ON THE MEMBER of the operator family. The exploration had this at four lambda only; the spanning-set statement is an addition of this phase");
}
{
    var cl = cls[MAIN]; var vol = cl.Mono(NM - 1, Q.One); var vol2 = cl.Mul(vol, vol);
    bool sq = vol2.Count == 1 && vol2.TryGetValue(0, out var w2) && w2 == (Q)2304;
    var det = new List<string>(); bool ok = sq;
    var ea = cl.E3(FBs[MAIN], -1, -1); var eo = cl.E3(FBs[MAIN], -1, -1, vol);
    foreach (int s in new[] { 1, -1 })
    {
        // O(w) = E3A(w) + s (1/48) (Omega E3A)(w), (Omega E3A)(w)_j = - sum g^a g^b { Omega G_jab, w_ab }
        Dictionary<int, Q>[] O(Dictionary<(int, int), Dictionary<int, Q>> w) => Cliff<Q>.FormAdd(cl.E3(w, -1, -1), cl.E3(w, -1, -1, vol), F(s, 48));
        var c = Cliff<Q>.FormAdd(ea, eo, F(s, 48));
        bool nonzero = !Cliff<Q>.IsZero(c), eq = cl.Equivariant(c);
        bool lin = Cliff<Q>.IsZero(O(cl.DB(c, Bfs[MAIN]))), quad = Cliff<Q>.IsZero(O(cl.Wedge(c)));
        // direct: T = -c/kappa at kappa = 3/7 and -5
        bool direct = true;
        foreach (Q kap in new[] { F(3, 7), (Q)(-5) })
        {
            var T = c.Select(mv => { var r = new Dictionary<int, Q>(); Cliff<Q>.AddTo(r, mv, -Q.One / kap); return r; }).ToArray();
            var ups = Cliff<Q>.FormAdd(O(cl.Curv(Cliff<Q>.FormAdd(Bfs[MAIN], T, Q.One))), T, kap);
            if (!Cliff<Q>.IsZero(ups)) direct = false;
        }
        var degs = c.SelectMany(mv => mv.Keys).Select(Jm => BitOperations.PopCount((uint)Jm)).Distinct().OrderBy(x => x).ToArray();
        ok &= nonzero && eq && lin && quad && direct;
        det.Add($"(1 {(s > 0 ? "+" : "-")} Omega^) E3A: c = O(F_B) != 0 ({nonzero}; Clifford degrees {J(degs)}), so T = 0 is not a solution; O(d_B c) = 0: {lin}; O(c ^ c) = 0: {quad}; hence T = -(n_E/kappa) c solves the equation exactly for every kappa != 0 (also verified directly on the Wang curvature at kappa = 3/7 and -5: {direct})");
    }
    rep.Check("G2-chirally-projected-members-exact-solution-for-every-nonzero-kappa", ok,
        $"lambda = 1/2: Omega = G_0...G_13, Omega^2 = 2304 = 48^2 ({sq}), Omega^ = Omega/48, members O = -(sum over a<b) g^a g^b {{(1 +- Omega^) G_jab, w_ab}}. Checked in the Clifford algebra directly (not through tables): " + string.Join(" | ", det) + " [proved]. The exploration's Brouwer boxes and multi-start searches for these members are not ported (superseded by the exact solution)");
}
{
    var det = new List<string>(); bool ok = true;
    foreach (int s in new[] { 0, 2 })
    {
        var (sup, dim, ws) = wRes[s]; var tw = tailRes[2 * s]; var tf = tailRes[2 * s + 1];
        bool good = dim == 55 && sup.Length == 55 && ws.Closed && sup.SequenceEqual(wSupport) && tw.SelfMap && tw.Contraction && tf.SelfMap && tf.Contraction;
        ok &= good;
        det.Add($"lambda = {lamName[sysLam[s]]}: W has dimension {dim} (support {sup.Length}, same coordinates as at lambda = 1/2: {sup.SequenceEqual(wSupport)}); box at kappa* = {kStars[s]}: W-system self-map {tw.SelfMap}, contraction {tw.Contraction}; full system self-map {tf.SelfMap}, contraction {tf.Contraction}");
    }
    rep.Check("G3-other-fibre-parameters-one-third-and-one", ok, string.Join(" | ", det) + ". Existence for small kappa at these two values is NOT ported (the exploration has pointwise certificates at kappa = 0, 1, 5, 20 only)");
}

// ================================================================ summary tables
string covRange = "[0, +infinity) and, by the grade involution, every real kappa";
Dictionary<string, object> ChainRow(string ch, string from, string to, bool cov) => new()
{
    ["intervals"] = chainIv[ch].Count, ["from"] = from, ["to"] = to, ["contiguousExact"] = cov, ["junctions"] = junc[ch].junctions, ["junctionsDirect"] = junc[ch].direct, ["junctionsBridged"] = junc[ch].bridged,
    ["junctionsNotShown"] = junc[ch].failed, ["junctionsNotShownNear"] = junc[ch].failedAt.ToArray(), ["determinantSignsFloat"] = SignInfo(ch), ["smallestHalfWidth"] = chainIv[ch].Count > 0 ? Fl.D(chainIv[ch].Min(c => c.H)) : 0.0,
};
rep.Table("continuation", new Dictionary<string, object>
{
    ["chainX_perturbativeCurve"] = ChainRow("X", "8224/1024", "76", covX.ok), ["chainY_curveOfTheExplorationsLowKappaIntervals"] = ChainRow("Y", "7830/1024", "37/4", covY.ok),
    ["chainC1_lowCurve"] = ChainRow("C1", "-1/1024", "3/2", covC1.ok), ["chainC2_secondBranchWithChangesOfCurve"] = ChainRow("C2", "3/2", "76", covC2.ok),
    ["existenceCover_C1_C2upTo33Over4_X"] = covMain.ok, ["secondCover_C1_C2"] = covSecond.ok, ["tailFrom"] = "603/8",
    ["kappaRangeCoveredByThisPhasesCertificates"] = covMain.ok && tailW.SelfMap && tailW.Contraction ? covRange : "INCOMPLETE - see checks E1-E4",
    ["turningPointsFloatOnly"] = new Dictionary<string, object> { ["perturbativeCurveFirst"] = xTurn1, ["perturbativeCurveSecond"] = xTurn2, ["perturbativeCurveThird"] = xTurn3, ["curveY"] = yTurn, ["explorationValue"] = "7.647061 (not a turning point of either curve)" },
    ["explorationIntervalCounts"] = "296 ('perturbative'), 1048 (two other branches)",
    ["chunks"] = Enumerable.Range(0, chunkDefs.Count).Select(ci => new Dictionary<string, object> { ["chain"] = chunkDefs[ci].chain, ["from"] = chunkDefs[ci].a, ["to"] = chunkDefs[ci].b, ["intervals"] = chunkRes[ci].list.Count, ["retries"] = chunkRes[ci].retries, ["status"] = chunkRes[ci].status, ["changesOfCurve"] = chunkRes[ci].hops.ToArray(), ["seconds"] = Math.Round(chunkRes[ci].secs, 1) }).ToArray(),
}, true);
rep.Table("structureOfCertifiedSolutions", structRes.Select(r => r.Item3).ToArray(), true);
rep.Table("invariants", new Dictionary<string, object> { ["total"] = n, ["byCliffordDegree"] = byDeg, ["kPart"] = inK.Count(x => x), ["pPart"] = n - inK.Count(x => x), ["sectorDimensions"] = Enumerable.Range(0, 4).Select(s => Enumerable.Range(0, n).Count(i => Sector(i) == s)).ToArray(), ["dimW"] = wDim, ["wCoordinates"] = wSupport, ["wDegrees"] = wSupport.Select(i => inv.Deg[i]).ToArray() }, true);
rep.Table("constantTermLambdaOneHalf", new Dictionary<string, object> { ["horizontalAndTraceLegs"] = "-21/4", ["tracelessFibreLegs"] = "-15/4", ["ricciOverG"] = "+1/4 and -5/4", ["scalarCurvature"] = "-10" }, true);
rep.Table("verdict", new Dictionary<string, object>
{
    ["correctionOfEarlierShorthand"] = "This CORRECTS the earlier shorthand 'the signature the draft adopts has no symmetric solution'. What is true: in the adopted sector (lambda > 1/4) the tautological metric has no MAXIMALLY symmetric solution (no Einstein point; phase665). Aff(4)-invariant solutions of the displacement equation DO exist there, for every real kappa (certified here at lambda = 1/2).",
    ["existence"] = "lambda = 1/2, L = n_E = 1: for every real kappa there is a real Aff(4)-invariant T in the 55-dimensional stable subspace W with Upsilon(T) = 0: unique root in an explicit box for |kappa| >= 603/8; certified intervals of this phase (low curve C1 on [0, 3/2], second branch C2 on [3/2, 33/4], perturbative curve X on [8.03125, 76]) cover [0, 603/8]; kappa -> -kappa by the grade involution",
    ["perturbativeBranch"] = "the perturbative root is ONE certified continuous curve of regular solutions from the box down to kappa = 8.03125; in floating point it turns back at kappa ~ 8.0252. It does NOT continue to 7.6484 as a function of kappa: the exploration's intervals below about 8.03 lie on a different curve Y (certified distinct from X on [8.03125, 9.25])",
    ["structure"] = "at the solutions examined: isolated for kappa != 0 (216 x 216 Jacobian invertible at four certified solutions); stabiliser in so(7,7) exactly so(1,3) (only the Lorentz stabiliser; 91 at the Einstein point lambda = 1/5); not flat (proved for every solution with kappa != 0; certified at two kappa = 0 solutions); at kappa = 0 inside W the corank is exactly 5 and the kernel is not made of the directions [A, eps]",
    ["notKnown"] = new[] { "the complete solution set (numerical search in the exploration has a low hit rate; nothing here bounds the number of solutions)", "solutions outside W for kappa != 0: neither found nor excluded", "what propagates on these solutions: no fluctuation analysis of any kind was done", "existence for small kappa at lambda = 1/3 and 1 (not ported)", "anything at general lambda > 1/4 (three values only)" },
    ["memberDependence"] = "whether zero displacement is a solution depends on the operator member: T = 0 solves the commutator-type member E3C for every kappa (E3C vanishes on every Riemann-type curvature); it does not solve E3A; the chirally projected members (1 +- Omega^) E3A have the exact solution T = -(n_E/kappa) O(F_B) for every kappa != 0",
    ["scope"] = "only the displacement equation (the T-equation) is solved, with the metric of Y FIXED; the metric equation is not considered; a solution of this one equation is not a ground state in any dynamical sense",
    ["floatOnly"] = new[] { "the turning points of the curves X and Y (E6)", "the majorant threshold quoted in E1", "the determinant signs quoted for the chains (labels; no verdict rests on them: the distinctness of X and Y is certified by disjoint balls)" },
    ["notPorted"] = new[] { "multi-start searches (W, (k,P-even), full system) and their solution counts", "floating-point spectra of the Jacobian, block singular values, inertia of P.J", "the on-shell value of the action density", "solutions outside W at kappa = 0 (corank 4) and the large-norm solution with corank 6", "the 'stabiliser of A = B + T' variant (B is not a tensor); the stabiliser of T is ported", "the Noether-type test at random T (s17)", "pointwise certificates at lambda = 1/3 and 1", "Brouwer boxes and searches for the chirally projected members (superseded by the exact solution)", "the further folds 2-6 of the exploration's arclength run" },
    ["explorationFailedFirstRun"] = "the exploration's first run used a helper for the symmetric bilinear form that halved the diagonal terms Q_k,ii; its reduced 55-variable system was not the restriction of the true system; detected by a residual check against the 216-variable system (residual of order one); everything computed from it was discarded and redone. Kept on record (exploration_scripts/failed_run1/README.txt)",
    ["explorationFailedPredictions"] = new[] { "P6: dim W guessed 6..40; it is 55", "P8: flat invariant connections at kappa = 0 were guessed; none of the kappa = 0 solutions examined is flat, and the solutions examined inside W are isolated up to the central shift rather than forming the guessed positive-dimensional families under conjugation", "P7: the 50/50 guess on the persistence of the perturbative branch: as a function of kappa it stops at a turning point (float: ~ 8.0252 here; the exploration said 7.6471)", "P9's remark 'to be checked' on the degree-1 and degree-5 parts: settled here by the spanning-set computation" },
    ["ownFailedPredictions"] = new[] { "P-E: I expected the perturbative branch to be certified from about 7.65 upward: it is one curve only from about 8.03", "P-E: I expected to reproduce the fold 7.6471 to three or four digits: the float turning points are ~ 8.0252 (perturbative curve) and ~ 7.6459 (curve Y)", "P-E: I guessed the junction check would need a few bridging intervals: on X, Y and C1 every junction is shown directly; on C2 it FAILS at genuine changes of curve", "P-H: I expected no disagreement with the exploration" },
    ["disagreementsWithTheExploration"] = new[]
    {
        "E(ii) of the exploration is WRONG as stated: its 296 'perturbative branch' intervals from 7.6484 to 78 are not one branch. The perturbative root is a continuous certified curve only down to about 8.03 (first turning point ~ 8.0252, float); the intervals below lie on another curve Y, certified different from the perturbative curve at kappa = 8.03125, 8.5 and 9. The exploration compared its chain with the box near kappa = 76 only and never compared consecutive certificates. Existence is not affected",
        "the 'fold near kappa_c = 7.6471' (float) is not a turning point of the perturbative curve (~ 8.0252) nor of the curve Y (~ 7.6459; Y is certified to exist at 7.646484 < 7.6471)",
        "consequently the exploration's 'perturbative branch, kappa = 8' solution (isolation, stabiliser, curvature) is a solution on Y, not on the perturbative curve; the statements about it hold for that solution",
        "the exploration's 'second branch' C2 is not one curve either: my chain changes curve at recorded places (determinant sign changes; junctions not shown), see E4. Its coverage statement (iii) is unaffected and is reproduced",
        "no disagreement in any other ported number",
    },
}, true);

// ================================================================ output
int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
string status = passed == total ? "adopted-signature-homogeneous-solution-audit-complete-invariant-solutions-exist-for-every-real-kappa-certified" : "review-required-check-failures";
Dictionary<string, object> Doc(Dictionary<string, object> tables) => new()
{
    ["phaseId"] = "phase671-adopted-signature-homogeneous-solution-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = tables,
    ["scope"] = "OUR analysis of one algebraic equation (the displacement equation) on the invariant ansatz over a fixed homogeneous background; pure mathematics of the stated setting; no measured value, no unit, nothing validated as a property of any observed particle",
};
var jo = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "adopted_signature_homogeneous_solution_audit.json"), JsonSerializer.Serialize(Doc(rep.Tables), jo));
File.WriteAllText(Path.Combine(outDir, "adopted_signature_homogeneous_solution_audit_summary.json"), JsonSerializer.Serialize(Doc(rep.SummaryTables), jo));
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB");
return 0;
