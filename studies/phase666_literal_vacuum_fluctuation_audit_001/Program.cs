using System.Numerics;
using System.Text.Json;
using P665;
using P666;

// Phase666: fluctuation audit of the literal vacuum T0 = x0 Gamma_a e^a at the Einstein point lambda = 1/5.
// Exact arithmetic only. No measured value, no unit, no comparison with observation anywhere.
ThreadPool.SetMaxThreads(Report.Threads, Report.Threads);
var rep = new Report();
string studyDir = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar)))))!;
if (!File.Exists(Path.Combine(studyDir, "Phase666LiteralVacuumFluctuationAudit.csproj"))) studyDir = Path.Combine(Directory.GetCurrentDirectory(), "studies", "phase666_literal_vacuum_fluctuation_audit_001");
string outDir = Path.Combine(studyDir, "output"); Directory.CreateDirectory(outDir);
static Q P(string s) => Frozen.ParseQ(s);
static string Pair((long, long) x) => $"({x.Item1},{x.Item2})";

// ---------------------------------------------------------------- instances
var sig86 = Algebra.Sig86; var sig68 = sig86.Select(x => -x).ToArray(); var sig77 = Enumerable.Range(0, 14).Select(i => i < 7 ? 1L : -1L).ToArray();
var c86p = new Cl(sig86, 1); var c86m = new Cl(sig86, -1); var c68p = new Cl(sig68, 1); var c77p = new Cl(sig77, 1);
foreach (var c in new[] { c86p, c86m, c68p, c77p }) c.Prebuild(Report.Threads, 0, 1);
Console.WriteLine($"operators built ({rep.Clock.Elapsed.TotalSeconds:F1}s)");

// ---------------------------------------------------------------- A, B, C
Algebra.SectionA(rep, c86p, c86m);
var tab = Algebra.SectionB(rep, new[] { (c86p, "signature (8,6) eps=+1"), (c86m, "signature (8,6) eps=-1"), (c68p, "signature (6,8) eps=+1"), (c77p, "signature (7,7) eps=+1") });
Algebra.SectionC(rep, c86p); Algebra.SectionC(rep, c86m);
var spec = new SortedSet<Q>(); var specN = new SortedSet<Q>();
for (int k = 0; k <= 14; k++) { if (Algebra.DimHook(14, k) > 0) { spec.Add(tab.HH(k)); specN.Add(tab.HN[k]); } if (k <= 13) { spec.Add(tab.AH(k)); specN.Add(tab.AN[k]); } if (k >= 1) { spec.Add(tab.BH(k)); specN.Add(tab.BN[k]); } }
// G: N against H
{
    var equalDegrees = new List<int>();
    for (int k = 0; k <= 14; k++)
    {
        bool eq = true;
        if (Algebra.DimHook(14, k) > 0 && tab.HN[k] != tab.HNp[k]) eq = false;
        if (k <= 13 && tab.AN[k] != tab.ANp[k]) eq = false;
        if (k >= 1 && tab.BN[k] != tab.BNp[k]) eq = false;
        if (eq) equalDegrees.Add(k);
    }
    rep.Check("G1-equation-first-equals-action-first-only-on-degrees-0-1-14", equalDegrees.SequenceEqual(new[] { 0, 1, 14 }),
        $"H - N = (N' - N)/3 vanishes on all components of Clifford degree k exactly for k in {{{string.Join(",", equalDegrees)}}}; the two readings have the same principal symbol (both are E3A(d_B t)) and differ at zeroth order on every other degree. [from the table of B]");
}

// ---------------------------------------------------------------- D: reductions
var redP = new[] { Frozen.Reduce(c86p, 0, true, spec), Frozen.Reduce(c86p, 1, true, spec) };
var redM = new[] { Frozen.Reduce(c86m, 0, true, spec), Frozen.Reduce(c86m, 1, true, spec) };
var redII = Frozen.Reduce(c86p, 0, false, specN);
{
    bool struc = redP.Concat(redM).All(r => r.Invariant && r.Consistent && r.NoMixing && r.DetStructure);
    bool cov = true;
    foreach (var rr in new[] { redP, redM })
    {
        if (rr[0].Shells.Count != rr[1].Shells.Count) cov = false;
        else for (int i = 0; i < rr[0].Shells.Count; i++) { var a = rr[0].Shells[i]; var b = rr[1].Shells[i]; if (a.Kind != b.Kind || a.Index != b.Index || a.Sub != b.Sub || !a.A.Same(b.A) || !a.Bu.Same(b.Bu)) cov = false; }
    }
    var sh = redP[0].Shells; long states = sh.Sum(s => s.Mult), statesK = sh.Where(s => s.Sub == "k").Sum(s => s.Mult);
    long nonProp = redP[0].Leftover, algOnly = redP[0].Algebraic.Sum(a => a.Mult);
    rep.Check("D1-reduction-to-stabiliser-types", struc && cov && sh.Count == 30 && states == 61425 && statesK == 30290 && nonProp == 106526 && 2 * states + nonProp == Cl.DIM,
        $"p along a positive axis (56 block types) and along a negative axis (54), eps = +1 and -1: the spans of the (at most 6) form-type vectors and of every hook pair (h, Gamma_p h) are invariant under N, N', sigma(p) ({redP[0].HookPairsChecked}+{redP[1].HookPairsChecked} hook pairs per eps, all pairs of coordinates): {redP.Concat(redM).All(r => r.Invariant)}; reduced matrices depend only on the type index: {redP.Concat(redM).All(r => r.Consistent)}; no k/p mixing: {redP.Concat(redM).All(r => r.NoMixing)}; every sub-block determinant is A(c) + B(c) s^2 exactly: {redP.Concat(redM).All(r => r.DetStructure)}; the two axes give the same A and the same coefficient of u = g(p,p): {cov}. Shells: {sh.Count}; states {states} ({statesK} in k, {states - statesK} in p); non-propagating directions {nonProp} = 229376 - 2*61425. DISAGREEMENT WITH THE EXPLORATION'S PRINTED LINE: it reports 'algebraic directions, total: 90158' (and a sum 213008 that is not dim V); that number counts only the sub-blocks without a shell (here {algOnly}) and omits one leftover direction per form-type state (16368).");
    // closed forms
    bool hookForm = true, expOk = true, minusOk = true; var rows = new List<Dictionary<string, object>>();
    for (int i = 0; i < sh.Count; i++)
    {
        var s = sh[i]; var e = Frozen.Expected[i]; var fac = Frozen.Factor(s, spec.Append(Q.Zero).Distinct());
        var er = e.roots.Split(',').Select(P).ToList(); Q lead = P(e.lead);
        bool ok = fac != null && s.Kind == e.kind && s.Index == e.idx && s.Sub == e.sub && s.Mult == e.mult && fac.Value.lead == lead && fac.Value.pole == er.Count - 2 && fac.Value.roots.OrderBy(x => x).SequenceEqual(er.OrderBy(x => x));
        if (!ok) expOk = false;
        if (s.Kind == "hook")
        {   // u = -eps (mu_k - c)(mu_{k+1} - c)/4
            var mk = tab.HH(s.Index); var mk1 = tab.HH(s.Index + 1);
            var want = UPoly.Linear(mk, -1) * UPoly.Linear(mk1, -1);
            if (!s.A.Same(want) || !s.Bu.Same(UPoly.Const(4))) hookForm = false;
            var sm = redM[0].Shells[i]; if (!sm.A.Same(want) || !sm.Bu.Same(UPoly.Const(-4))) hookForm = false;
        }
        var m = redM[0].Shells[i]; if (!m.A.Same(s.A) || !m.Bu.Same(-s.Bu)) minusOk = false;
        rows.Add(new Dictionary<string, object> { ["sector"] = s.Label, ["algebraPart"] = s.Sub, ["multiplicity"] = s.Mult, ["uOverX0SquaredEpsPlus"] = fac == null ? "?" : Frozen.FormStr(fac.Value), ["epsMinus"] = "the same with the opposite overall sign", ["flatValueEpsPlus"] = s.U(312).ToString() });
    }
    rep.Table("shellTable", rows, true);
    rep.Check("D2-thirty-simple-shells-closed-forms", expOk && hookForm && minusOk,
        $"each of the 30 sub-blocks with a shell has determinant linear in u (a simple root, kernel of dimension one in the multiplicity space, no Jordan chain inside the sub-block: algebraic multiplicity 1) with u/x0^2 a rational function of c with rational zeros and a pole only at c = 0; all 30 agree with the exploration's closed forms (out_s3b_eps1): {expOk}; hook shells k = 1,3,..,11: A = (mu_k - c)(mu_(k+1) - c), coefficient of u = 4 eps, i.e. u/x0^2 = -eps (mu_k - c)(mu_(k+1) - c)/4, multiplicities 90, 2925, 14300, 19305, 7722, 715: {hookForm}; the literal eps = -1 computation gives exactly the opposite sign of every shell function: {minusOk}. [computed for all c; relies on the type reduction D1, cross-checked on full blocks in D4]");
    var hooks = sh.Where(s => s.Kind == "hook").ToList(); var ratios = hooks.Select(h => h.U(312) / hooks[0].U(312)).ToList();
    bool flat = hooks[0].U(312) == -29760 && string.Join(",", ratios) == "1,931/930,4192/4185,559/558,1397/1395,1675/1674";
    long flatPos = sh.Where(s => s.U(312).Sign > 0).Sum(s => s.Mult);
    rep.Check("D3-flat-limit-values", flat && flatPos == 1470,
        $"c = 312 (flat displaced case, where the frozen pencil is exact): hook shells u/x0^2 = -eps * 29760 * {{{string.Join(", ", ratios)}}}; states with u/x0^2 > 0 for eps = +1: {flatPos}, < 0: {61425 - flatPos} (reversed for eps = -1)");

    // non-propagating eigenvalues: tuned couplings with a kernel at every p
    var tuned = redP[0].Algebraic.GroupBy(a => a.Mu).OrderBy(g => g.Key).Select(g => (mu: g.Key, dim: g.Sum(x => x.Mult))).ToList();
    rep.Table("tunedCouplingsFromReduction", tuned.Select(t => new Dictionary<string, object> { ["c"] = t.mu.ToString(), ["kernelDimensionForAllNonNullP"] = t.dim }).ToList());

    // sign charts
    var crit = new SortedSet<Q>(spec) { 0 }; var critList = crit.ToList();
    var samples = new List<(Q c, string interval)>();
    samples.Add((critList[0] - 10, $"(-inf,{critList[0]})"));
    for (int i = 0; i + 1 < critList.Count; i++) samples.Add(((critList[i] + critList[i + 1]) / 2, $"({critList[i]},{critList[i + 1]})"));
    samples.Add((critList[^1] + 10, $"({critList[^1]},+inf)"));
    // every zero and pole of every shell function is a critical value
    bool critOk = sh.All(s => { var f = Frozen.Factor(s, spec.Append(Q.Zero).Distinct()); return f != null && f.Value.roots.All(crit.Contains); });
    var chart = new List<Dictionary<string, object>>(); var allPosPlus = new List<string>(); var allPosMinus = new List<string>();
    foreach (var (c, iv) in samples)
    {
        long pos = sh.Where(s => s.U(c).Sign > 0).Sum(s => s.Mult), neg = sh.Where(s => s.U(c).Sign < 0).Sum(s => s.Mult);
        chart.Add(new Dictionary<string, object> { ["cInterval"] = iv, ["sampleC"] = c.ToString(), ["statesWithUPositiveEpsPlus"] = pos, ["statesWithUNegativeEpsPlus"] = neg, ["scalarShellSignEpsPlus"] = sh[6].U(c).Sign });
        if (neg == 0) allPosPlus.Add(iv); if (pos == 0) allPosMinus.Add(iv);
    }
    // at the critical values themselves: is there one where every shell is present with u > 0 ?
    var critAllPos = new List<string>();
    foreach (int e in new[] { 1, -1 }) foreach (var c in critList) if (sh.All(s => !s.Bu.Eval(c).IsZero && e * s.U(c).Sign > 0)) critAllPos.Add($"eps={e}:c={c}");
    var inRangeMinus = allPosMinus.Where(iv => iv != $"(-inf,{critList[0]})").ToList();
    rep.Table("signChart", chart, true);
    long At(Q c) => sh.Where(s => s.U(c).Sign > 0).Sum(s => s.Mult);
    bool chartNumbers = At(-33) == 51532 && At(300) == 1470 && At(P("-140/3")) == 104 && 61425 - At(320) == 59955 && 61425 - At(600) == 61424;
    rep.Check("D5-signs-of-the-shells", critOk && allPosPlus.Count == 0 && allPosMinus.SequenceEqual(new[] { "(-inf,-48)", "(624,+inf)" }) && inRangeMinus.SequenceEqual(new[] { "(624,+inf)" }) && chartNumbers && critAllPos.Count == 0,
        $"all zeros and poles of the 30 shell functions are among the {critList.Count} critical values (35 eigenvalues of H and 0): {critOk}, so signs are constant on the {samples.Count} open intervals. eps = +1: no interval of c (in or out of the range c < 312) has all u > 0; maximum number of states with u > 0 is {chart.Max(r => (long)r["statesWithUPositiveEpsPlus"])} of 61425. eps = -1 (signs reversed): all u > 0 exactly on {string.Join(" and ", allPosMinus)}; the first interval is outside the range c > 312 of eps = -1 with L > 0, so in range: all u > 0 iff c > 624, i.e. rho = L x0^2 < 15/624 = 5/208 (c = 312 + 15/(2 rho)); at no critical value are all shells present with u > 0 ({critAllPos.Count} exceptions). The same interval c < -48 read for eps = +1 (rho < 1/48): all 61425 states have u < 0 there (one common sign, the opposite one); in the rest of the range c > 312 the O(13)-scalar shell (and up to 1470 states) has u < 0. Spot values equal the exploration's: {chartNumbers}. [proved from the closed forms]");
    // windows of the scalar shell
    var scal = sh[6]; var win = samples.Where(x => scal.U(x.c).Sign > 0).Select(x => x.interval).ToList(); var winM = samples.Where(x => scal.U(x.c).Sign < 0).Select(x => x.interval).ToList();
    rep.Table("scalarShellWindows", new Dictionary<string, object> { ["shell"] = scal.Label, ["uPositiveEpsPlus"] = win, ["uPositiveEpsMinus"] = winM }, true);
}

// ---------------------------------------------------------------- D: full blocks
var b28p = new[] { Frozen.Blocks28(c86p, 0, true), Frozen.Blocks28(c86p, 1, true) };
var b28m = new[] { Frozen.Blocks28(c86m, 0, true), Frozen.Blocks28(c86m, 1, true) };
var b56p = Frozen.Blocks56(c86p); var b56m = Frozen.Blocks56(c86m);
{
    var expTotals = new Dictionary<(int, string), ((long, long) u, (long, long) k)>
    {
        [(1, "-1000")] = ((30712, 30713), (15096, 15194)), [(1, "-30")] = ((30701, 30724), (15111, 15179)), [(1, "100")] = ((30714, 30711), (15194, 15096)),
        [(-1, "313")] = ((30712, 30713), (15160, 15130)), [(-1, "700")] = ((30711, 30714), (15160, 15130)), [(-1, "5000")] = ((30711, 30714), (15160, 15130)),
    };
    var sampleRows = new List<Dictionary<string, object>>(); bool allKernel = true, allComplete = true, allNondeg = true, allTotals = true, allIndef = true, nullOk = true, genOk = true, parity = true; var details = new List<string>();
    foreach (var (eps, cs) in new[] { (1, "-1000"), (1, "-30"), (1, "100"), (-1, "313"), (-1, "700"), (-1, "5000") })
    {
        var cl = eps > 0 ? c86p : c86m; var red = eps > 0 ? redP[0] : redM[0]; var blocks = eps > 0 ? b28p : b28m; Q c = P(cs);
        var smp = Frozen.BruteSample(cl, blocks, red, c);
        long tp = 0, tn = 0, kp = 0, kn = 0; bool kernelOk = true, nondeg = true, indef = true, par = true;
        // shells sharing a value of u in the same class are merged (first of the group carries the counts)
        foreach (var grp in smp.Shells.GroupBy(s => (s.U, red.Shells[s.Shell].Sub)))
        {
            long expMult = grp.Sum(s => red.Shells[s.Shell].Mult); var f = grp.First();
            if (f.KerPos != expMult || f.KerNeg != expMult) kernelOk = false;
            if (f.Zero != 0 || f.Pos + f.Neg != expMult) nondeg = false;
            if (expMult > 1 && (f.Pos == 0 || f.Neg == 0)) indef = false;
            if (!f.ParityRule) par = false;
            tp += f.Pos; tn += f.Neg; if (red.Shells[f.Shell].Sub == "k") { kp += f.Pos; kn += f.Neg; }
            sampleRows.Add(new Dictionary<string, object> { ["eps"] = eps, ["c"] = cs, ["shells"] = string.Join(" + ", grp.Select(s => red.Shells[s.Shell].Label)), ["u"] = f.U.ToString(), ["kernelDimension"] = f.KerPos, ["residueInertiaUForm"] = Pair((f.Pos, f.Neg)), ["algebraPart"] = red.Shells[f.Shell].Sub });
        }
        bool complete = smp.Complete && smp.RankSoe == 61425 && smp.SumKernelAxisPos == 61425;
        bool nul = Frozen.NullConeKernelZero(eps > 0 ? b56p : b56m, c);
        long g1 = Frozen.GenericKernel(blocks[0], c, Q.F(7, 3)), g2 = Frozen.GenericKernel(blocks[1], c, Q.F(5, 7));
        var e = expTotals[(eps, cs)]; bool tot = (tp, tn) == e.u && (kp, kn) == e.k;
        allKernel &= kernelOk; allComplete &= complete; allNondeg &= nondeg; allTotals &= tot; allIndef &= indef; nullOk &= nul; genOk &= g1 == 0 && g2 == 0;
        if (eps < 0 && c > (Q)624) parity &= par;
        details.Add($"eps={eps:+0;-0} c={cs}: residue totals u-form {Pair((tp, tn))}, k part {Pair((kp, kn))}, p part {Pair((tp - kp, tn - kn))}{(eps < 0 && c > (Q)624 ? $", reflection rule {par}" : "")}");
        rep.Table($"residueTotalsEps{(eps > 0 ? "Plus" : "Minus")}C{cs.Replace("-", "Minus")}", new Dictionary<string, object> { ["uForm"] = Pair((tp, tn)), ["kPart"] = Pair((kp, kn)), ["pPartUForm"] = Pair((tp - kp, tn - kn)), ["pPartOppositeRealForm"] = Pair((tn - kn, tp - kp)) }, true);
    }
    rep.Table("shellSamples", sampleRows);
    rep.Check("D4-full-block-kernels-no-kernel-off-shell-no-jordan-chain", allKernel && allComplete && nullOk && genOk && allNondeg,
        $"independent of the type reduction: on one full 28-dimensional block per type (56 + 54 types, k and p parts separately), with the integer pencil H(u) linear in u, at c = -1000, -30, 100 (eps = +1) and 313, 700, 5000 (eps = -1): exact kernel dimension at each of the 30 shell values equals the multiplicity, on both axes: {allKernel}; the kernel dimensions add up to the exact rank of the odd-to-even symbol block in every block (total 61425), which bounds the degree of the determinant in u, so there is no other root, no kernel at any non-null p off the shells, and every root is semisimple: {allComplete}; kernel at p = 0 is ker M = 0; kernel at a null p != 0 (56-dimensional blocks, full rank mod p): zero: {nullOk}; kernel at u = 7/3 and u = -5/7: zero: {genOk}; derivative form nondegenerate on every kernel (no Jordan chain): {allNondeg}. [computed at the six couplings; for other generic c by D2. Blocks of one type are conjugate under signed permutations of equal-sign axes other than the axis of p.]");
    rep.Check("D6-residues-indefinite-on-every-non-singlet-shell", allIndef && allTotals,
        $"inertia of d/du of the Hermitian pencil on the kernel, on the axis where p is real: on every shell of multiplicity > 1 both signs occur, at all six couplings: {allIndef}. {string.Join(" | ", details)}. Totals equal the exploration's (obtained there from reduced blocks and weight counts): {allTotals}. The p-part signs are reversed in the other real form (p-valued fields real instead of imaginary). [sampled at six couplings; the general statement for every generic c is the exploration's Schur argument: the residue form is invariant under a non-compact stabiliser - recalled, not proved here]");
    rep.Check("D7-eps-minus-residue-split-is-the-reflection-of-the-six-negative-directions", parity,
        $"eps = -1: the u-type form G equals the reflection of the six negative directions (G(theta_b e_J) = (-1)^(number of negative axes in J xor b) for every basis vector: {Enumerable.Range(0, Cl.DIM).All(i => c86m.GUp(i, true) == ((Enumerable.Range(0, 14).Count(a => (Cl.ParityClass(i) >> a & 1) == 1 && sig86[a] < 0) & 1) == 0 ? 1 : -1))}); at c = 700 and c = 5000 (> 624, all u > 0) the residue form is positive definite on the kernel in every reflection-even block and negative definite in every reflection-odd block, for all 30 shells: {parity}. [computed at two couplings; constant on c > 624 because no critical value lies there]");

    {
        bool allBlk = true; var dets = new List<string>();
        foreach (var (eps, cs, eu, ek) in new[] { (1, "100", (30714L, 30711L), (15194L, 15096L)), (-1, "700", (30711L, 30714L), (15160L, 15130L)) })
        {
            var cl = eps > 0 ? c86p : c86m; var red = eps > 0 ? redP[0] : redM[0]; Q c = P(cs);
            var all = new[] { Frozen.Blocks28(cl, 0, true, true), Frozen.Blocks28(cl, 1, true, true) };
            var smp = Frozen.BruteSample(cl, all, red, c); long tp = 0, tn = 0, kp = 0, kn = 0; bool ok = smp.Complete && smp.RankSoe == 61425;
            foreach (var grp in smp.Shells.GroupBy(s => (s.U, red.Shells[s.Shell].Sub)))
            {
                long expMult = grp.Sum(s => red.Shells[s.Shell].Mult); var f = grp.First();
                if (f.KerPos != expMult || f.KerNeg != expMult || f.Zero != 0 || f.Pos + f.Neg != expMult) ok = false;
                if (eps < 0 && !f.ParityRule) ok = false;
                tp += f.Pos; tn += f.Neg; if (red.Shells[f.Shell].Sub == "k") { kp += f.Pos; kn += f.Neg; }
            }
            if ((tp, tn) != eu || (kp, kn) != ek) ok = false;
            allBlk &= ok; dets.Add($"eps={eps:+0;-0} c={cs}: {all[0].Count}+{all[1].Count} blocks, residue totals {Pair((tp, tn))}, k part {Pair((kp, kn))}: {ok}");
        }
        rep.Check("D4b-every-block-not-only-type-representatives", allBlk,
            $"the computation of D4, D6, D7 repeated on ALL 8192 + 8192 blocks of size 28 (no use of the conjugacy of blocks of one type) at one coupling per convention: kernel dimensions, completeness, nondegenerate derivative form, totals, and for eps = -1 the reflection rule: {string.Join(" | ", dets)}");
    }
    // tuned couplings: generic kernel at each of the 35 special values, both eps
    var expTuned = new Dictionary<string, long> { ["-136/3"] = 90, ["-128/3"] = 715, ["-40"] = 2925, ["-112/3"] = 7722, ["-104/3"] = 14300, ["-32"] = 19305, ["-88/3"] = 19305, ["-80/3"] = 14300, ["-24"] = 7722, ["-64/3"] = 2925, ["-56/3"] = 715, ["-16"] = 104, ["0"] = 15, ["16"] = 13, ["208"] = 1, ["544"] = 1 };
    var tunedRows = new List<Dictionary<string, object>>(); bool tunedOk = true; int nonzero = 0;
    foreach (var c in spec)
    {
        long ka = Frozen.GenericKernel(b28p[0], c, Q.F(7, 3)), kb = Frozen.GenericKernel(b28p[1], c, Q.F(5, 7));
        long km = Frozen.GenericKernel(b28m[0], c, Q.F(7, 3));
        long want = expTuned.TryGetValue(c.ToString(), out var w) ? w : 0; long fromRed = redP[0].Algebraic.Where(a => a.Mu == c).Sum(a => a.Mult);
        if (ka != want || kb != want || km != want || fromRed != want) tunedOk = false; if (ka > 0) nonzero++;
        tunedRows.Add(new Dictionary<string, object> { ["c"] = c.ToString(), ["kernelAtGenericPositiveU"] = ka, ["kernelAtGenericNegativeU"] = kb, ["sameForEpsMinus"] = km == ka, ["inRangeEpsPlus"] = c < (Q)312, ["inRangeEpsMinus"] = c > (Q)312 });
    }
    rep.Table("tunedCouplings", tunedRows, true);
    rep.Check("F1-no-excess-invariance-at-generic-c-sixteen-tuned-values", tunedOk && nonzero == 16,
        $"exact kernel of the pencil at a generic non-null p (u = 7/3 and u = -5/7) at each of the 35 eigenvalues of H: nonzero at exactly {nonzero} of them, with dimensions {string.Join(", ", tunedRows.Where(r => (long)r["kernelAtGenericPositiveU"] > 0).Select(r => $"{r["c"]}: {r["kernelAtGenericPositiveU"]}"))}; zero at the other 19 and (D4) at generic c; equal to the exploration's list and to the multiplicities of the shell-free sub-blocks: {tunedOk}. Fifteen of the sixteen lie in c < 312 (eps = +1 only); c = 544 lies in c > 312 (eps = -1 only). At generic c there is no kernel, hence no gauge-type or excess invariance of the quadratic operator.");

    // Jordan chains at tuned couplings on the null cone
    var j1 = Frozen.NullConeChains(b56p, P("112/3")); var j2 = Frozen.NullConeChains(b56p, P("48")); var j0 = Frozen.NullConeChains(b56p, 100);
    long gk1 = Frozen.GenericKernel(b28p[0], P("112/3"), Q.F(7, 3)), gk2 = Frozen.GenericKernel(b28p[0], 48, Q.F(7, 3));
    rep.Table("nullConeChains", new[] { ("112/3", j1), ("48", j2), ("100", j0) }.Select(x => new Dictionary<string, object> { ["c"] = x.Item1, ["nullConeKernel"] = x.Item2.Kernel, ["chainLeaders"] = x.Item2.Leaders, ["leadersAnnihilatedBySymbol"] = x.Item2.LeadersAnnihilatedBySymbol }).ToList(), true);
    rep.Check("D8-jordan-chains-only-at-tuned-couplings", j1 == (298, 66, 66, true) && j2 == (79, 12, 0, true) && j0.Kernel == 0 && gk1 == 0 && gk2 == 0,
        $"eps = +1, null p != 0 (48 block types of size 56, exact): c = 112/3: kernel {j1.Kernel}, leaders of chains of length >= 2 (radical of the derivative form on the kernel) {j1.Leaders}, of which annihilated by the principal symbol {j1.LeadersAnnihilatedBySymbol} (constraint type in the sense of K5); c = 48: kernel {j2.Kernel}, leaders {j2.Leaders}, annihilated by the symbol {j2.LeadersAnnihilatedBySymbol} (NOT of constraint type: fails K5); both have zero kernel at generic p ({gk1}, {gk2}); c = 100 (generic): null-cone kernel {j0.Kernel}. Only the leaders were tested against the symbol, as in the exploration.");
}

// ---------------------------------------------------------------- G: norm-square action
{
    bool dip = true; int n = 0; var exceptional = new List<string>();
    foreach (Q c in new Q[] { 101, 250, 100 })
        foreach (var s in redII.Shells)
        {
            Q u = s.U(c); int q = s.M.GetLength(0); var L = new Q[q, q];
            // L(u) = [[M_ee - c, S_eo],[u S_oe, M_oo - c]] is similar to the real pencil at s^2 = u
            for (int i = 0; i < q; i++) for (int j = 0; j < q; j++) L[i, j] = s.M[i, j] - (i == j ? c : Q.Zero) + (s.Par[i] == 1 && s.Par[j] == 0 ? u : Q.One) * s.S[i, j];
            int Rank(Q[,] m) { var e = new Echelon(); for (int i = 0; i < q; i++) e.Add(Enumerable.Range(0, q).Select(j => m[i, j]).ToArray()); return e.Dim; }
            int r1 = Rank(L), r2 = Rank(Lin.Mul(L, L)); bool ok = r1 == q - 1 && r2 == q - 1;
            if (c == (Q)100) { if (!ok) exceptional.Add($"{s.Label}: rank {r1}, rank of square {r2}"); }
            else { if (!ok) dip = false; n++; }
        }
    rep.Check("G2-norm-square-action-every-shell-is-a-dipole", dip && n == 60 && redII.Shells.Count == 30 && redII.Invariant && redII.Consistent && redII.DetStructure && exceptional.Count == 1,
        $"equation-first operator Lambda = i sigma + n_E x0 (N - c): G-self-adjoint (G N symmetric, G sigma antisymmetric), so the quadratic form of |Lambda t|^2 is G Lambda^2. On each of its 30 shells at c = 101 and c = 250: rank Lambda = rank Lambda^2 = size - 1 in the reduced sub-block while det Lambda^2 = (det Lambda)^2 has a double root: one chain of length 2 per state: {dip}. Fails K5 on every shell. [proved for generic c by these two facts; computed at two couplings.] OWN FINDING, not in the exploration: at c = 100 one shell is exceptional ({string.Join("; ", exceptional)}): there c is the midpoint of the two eigenvalues 80 and 120 of N, the reduced 2 x 2 block is nilpotent on the shell and Lambda^2 vanishes on it (a doubled kernel instead of a chain). My first run used c = 100 and failed for this reason.");
    rep.Table("equationFirstShellCount", new Dictionary<string, object> { ["shells"] = redII.Shells.Count, ["states"] = redII.Shells.Sum(s => s.Mult) });
}

// ---------------------------------------------------------------- E: curved sector
var geo = new Curved.Geom();
long[] expGram = { 1, -1, -1, -1, -8, -8, -8, 8, 8, 8, 8, 24, 48, 5 };
var cgp = new Cl(geo.G, 1); var cgm = new Cl(geo.G, -1);
foreach (var c in new[] { cgp, cgm }) c.Prebuild(Report.Threads, 0, 1, 2, 3, 13);
{
    bool refOk = Algebra.ReferenceCheck(cgp, new[] { 0, 2, 13 }, 31) && Algebra.ReferenceCheck(cgm, new[] { 1, 3, 13 }, 32);
    bool t0 = true;
    foreach (var cl in new[] { cgp, cgm })
    {
        // T0 has lower components Gamma_a, upper components Gamma_a / g_a; work with lcm scaling
        long lc = 48 * 5; var acc = new Dictionary<int, long>(); var accP = new Dictionary<int, long>();
        for (int a = 0; a < 14; a++) { long v = lc / geo.G[a]; cl.TildeColumn(Cl.Op.N, -1, a * Cl.NM + (1 << a), (r, x) => acc[r] = (acc.TryGetValue(r, out var o) ? o : 0) + v * x); cl.TildeColumn(Cl.Op.Np, -1, a * Cl.NM + (1 << a), (r, x) => accP[r] = (accP.TryGetValue(r, out var o) ? o : 0) + v * x); }
        foreach (var d in new[] { acc, accP }) for (int a = 0; a < 14; a++) { if ((d.TryGetValue(a * Cl.NM + (1 << a), out var v) ? v : 0) != 624 * lc) t0 = false; }
        if (acc.Count(kv => kv.Value != 0) != 14 || accP.Count(kv => kv.Value != 0) != 14) t0 = false;
    }
    var chk = Curved.CurvatureCheck(geo, cgp); var chkM = Curved.CurvatureCheck(geo, cgm);
    bool curv = chk.alphaB == Q.F(-15, 2) && chkM.alphaB == Q.F(15, 2) && chk.rhoIsCommutator && chkM.rhoIsCommutator && chk.middle.All(x => x) && chk.curvature.All(x => x) && chkM.middle.All(x => x) && chkM.curvature.All(x => x) && chk.nonzero.All(x => x > 0);
    rep.Check("E0-geometry-and-curved-operator-validated-against-curvature", geo.G.SequenceEqual(expGram) && geo.SoOk && refOk && t0 && curv,
        $"adapted frame e0..e3, S01..S23, D0..D2, I' = (5/4) I at lambda = 1/5, L = 1 (Nomizu data of phase665): Gram {{{string.Join(",", geo.G)}}}; connection and isotropy matrices skew for it: {geo.SoOk}; fast operators in this non-orthonormal frame equal the reference algebra: {refOk}; N T0 = N' T0 = 624 T0: {t0}. Validation of C = sum_m sigma(theta^m) rho(Lambda(e_m)) against d_B d_B = F_B, both eps: E3A(F_B)_j = -eps (15/2) Gamma_j ({chk.alphaB}, {chkM.alphaB}); for the invariant test elements Gamma_I', G0 G1 G2 G3, G_I' G0 G1 G2 G3: A (dtau x e) = 0 and C (dtau x e) + A (nabla e) = 0: {chk.middle.All(x => x) && chkM.middle.All(x => x)}; C (nabla e) = E3A([F_B, e]): {chk.curvature.All(x => x) && chkM.curvature.All(x => x)} (nonzero components on the right: {string.Join(", ", chk.nonzero)}); rho on the Clifford factor equals the commutator with the spin lift on random monomials: {chk.rhoIsCommutator}.");
}
var inv = Curved.FindInvariants(geo);
{
    var w13 = new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (2, 0), (-2, 0), (0, 2), (0, -2), (1, 1), (1, -1), (-1, 1), (-1, -1), (0, 0), (0, 0) };
    var c13 = Curved.WeightCount(w13, new[] { ((0, 0), 1), ((1, 1), -1), ((1, -1), -1), ((2, 0), 1) });
    var w23 = new[] { (2, 0), (-2, 0), (0, 2), (0, -2), (1, 1), (1, -1), (-1, 1), (-1, -1), (1, 0), (-1, 0), (0, 1), (0, -1), (0, 0), (0, 0) };
    var c23 = Curved.WeightCount(w23, new[] { ((0, 0), 1), ((0, 1), -1), ((3, 0), -1), ((3, 1), 1), ((1, -1), -1), ((1, 2), 1), ((2, -1), 1), ((2, 2), -1) });
    var expDeg = new[] { 1, 3, 3, 7, 20, 31, 30, 26, 30, 31, 20, 7, 3, 3, 1 };
    rep.Check("E1-invariants-of-the-isotropy-algebra-216", inv.T.Count == 216 && inv.UpperBound == 216 && inv.Failures == 0 && inv.ByDegree.SequenceEqual(expDeg) && c13.SequenceEqual(expDeg) && inv.Class0 == 108 && inv.Class15 == 108 && inv.OtherClass == 0,
        $"dim V^so(1,3) = {inv.T.Count}: kernel of three generators mod p on {inv.BlockCount} weight blocks of the {inv.CandidateDim}-dimensional candidate space (largest block {inv.LargestBlock}) gives the upper bound {inv.UpperBound}; {inv.T.Count} vectors rationally reconstructed and verified exactly under all six generators (failures {inv.Failures}); by Clifford degree {{{string.Join(",", inv.ByDegree)}}}, equal to the weight-formula count [recalled formula]: {c13.SequenceEqual(inv.ByDegree)}; index-parity classes: {inv.Class0} invariant under the reflections, {inv.Class15} odd under both the time and the space reflection, {inv.OtherClass} other.");
    var d23 = new int[15]; foreach (int d in inv.Deg23) d23[d]++;
    rep.Check("E2a-parallel-modes-eight", inv.C23.Count == 8 && inv.UpperBound23 == 8 && inv.Failures23 == 0 && d23.SequenceEqual(c23) && inv.Deg23.OrderBy(x => x).SequenceEqual(new[] { 1, 4, 5, 6, 8, 9, 10, 13 }),
        $"dim V^SO(2,3) = {inv.C23.Count} (kernel of rho(Lambda(e_0)) on V^so(1,3) mod p: {inv.UpperBound23}; verified exactly under all four Lambda(e_m): {inv.C23.Count}); Clifford degrees {{{string.Join(",", inv.Deg23.OrderBy(x => x))}}}; weight-formula count by degree agrees: {d23.SequenceEqual(c23)}");
}
var fP = Curved.BuildForms(geo, inv, cgp); var fM = Curved.BuildForms(geo, inv, cgm);
Console.WriteLine($"restricted forms built ({rep.Clock.Elapsed.TotalSeconds:F1}s)");
{
    bool structOk = true, parOk = true; var det = new List<string>();
    foreach (var f in new[] { fP, fM })
    {
        int n = f.N; bool sym = true, asym = true, rel = true, symS = true, blk = true, par = true;
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
            {
                if (f.Gi[i, j] != f.Gi[j, i] || f.BN[i, j] != f.BN[j, i] || f.BNp[i, j] != f.BNp[j, i]) sym = false;
                if (f.BA[i, j] != -f.BA[j, i]) asym = false;
                if (f.BC[i, j] - f.BC[j, i] != f.Alpha * f.BA[i, j]) rel = false;
                if (f.BCs[i, j] != f.BCs[j, i]) symS = false;
                bool sameBlk = f.Cls[i] == f.Cls[j] && Cl.InK(f.Deg[i]) == Cl.InK(f.Deg[j]); bool samePar = f.Deg[i] % 2 == f.Deg[j] % 2;
                bool nzM = !f.Gi[i, j].IsZero || !f.BH[i, j].IsZero || !f.BN[i, j].IsZero, nzK = !f.BA[i, j].IsZero || !f.BCs[i, j].IsZero;
                if (!sameBlk && (nzM || nzK)) blk = false;
                if (!samePar && nzM || samePar && nzK) par = false;
            }
        structOk &= sym && asym && rel && symS && blk && f.Alpha == -5 && f.GI == 5; parOk &= par;
        det.Add($"eps={f.Eps:+0;-0}: G, B_N, B_N' symmetric {sym}; B_A antisymmetric {asym}; B_C - B_C^T = alpha B_A {rel} with alpha = {f.Alpha}; B_Cs = B_C - (alpha/2) B_A symmetric {symS}; block diagonal in (reflection class, k/p) {blk}; G, M keep the Clifford parity and A, C_s reverse it {par}; blocks (even,odd): {string.Join(" ", f.Blocks.Select(kv => $"[{kv.Key.cls},{(kv.Key.kp == 0 ? "k" : "p")}]=({kv.Value.Count(i => f.Deg[i] % 2 == 0)},{kv.Value.Count(i => f.Deg[i] % 2 == 1)})"))}");
    }
    rep.Check("E3-homogeneous-mode-operator-structure", structOk && parOk,
        $"modes t = f(tau) * (invariant tensor), e_I'(tau) = 1 (tau proportional to log det g): L t = n_E [ f' A + f (C + x0 (H - c)) ] with A = sigma(dtau), restricted to the 216 invariants as bilinear forms. {string.Join(" || ", det)}. Hence with s~ = s + alpha/2 the pencil s~ B_A + B_Cs + x0 B_M is (antisymmetric) * s~ + symmetric, so its determinant is even in s~ = s - 5/2 [proved by transposition]. Box on exp(s tau) is (s^2 + alpha s)/g_I' = (s~^2 - 25/4)/5: s~^2 < 0 (oscillatory profile) iff the eigenvalue of minus box exceeds 5/4 in units 1/L (continuum threshold 5/(4L); the L-scaling is inferred, the run is at L = 1).");
    // parallel modes
    var expMu = new Dictionary<int, string> { [1] = "624", [4] = "96", [5] = "-112/3", [6] = "704/3", [8] = "832/3", [9] = "-80/3", [10] = "160", [13] = "208" };
    bool parOk2 = true; var rows = new List<Dictionary<string, object>>();
    foreach (var f in new[] { fP, fM })
    {
        Q Form(Q[,] B, long[] x, long[] y) { Q s = Q.Zero; for (int i = 0; i < f.N; i++) { if (x[i] == 0) continue; for (int j = 0; j < f.N; j++) if (y[j] != 0 && !B[i, j].IsZero) s += (Q)(x[i] * y[j]) * B[i, j]; } return s; }
        for (int a = 0; a < inv.C23.Count; a++)
        {
            for (int b = 0; b < inv.C23.Count; b++)
            {
                if (!Form(f.BA, inv.C23[a], inv.C23[b]).IsZero) parOk2 = false;            // no kinetic term
                if (a != b && (!Form(f.Gi, inv.C23[a], inv.C23[b]).IsZero || !Form(f.BH, inv.C23[a], inv.C23[b]).IsZero)) parOk2 = false;
            }
            for (int i = 0; i < f.N; i++) { Q s = Q.Zero; for (int j = 0; j < f.N; j++) if (inv.C23[a][j] != 0) s += f.BC[i, j] * (Q)inv.C23[a][j]; if (!s.IsZero) parOk2 = false; }   // C tau = 0
            Q g = Form(f.Gi, inv.C23[a], inv.C23[a]); Q mu = Form(f.BH, inv.C23[a], inv.C23[a]) / g, nu = Form(f.BN, inv.C23[a], inv.C23[a]) / g;
            if (mu.ToString() != expMu[inv.Deg23[a]]) parOk2 = false;
            // the table of B: which component carries the same value in this degree
            int k = inv.Deg23[a]; if (mu != tab.HH(k) && mu != tab.AH(k) && mu != tab.BH(k)) parOk2 = false;
            if (f.Eps > 0) rows.Add(new Dictionary<string, object> { ["cliffordDegree"] = k, ["h"] = mu.ToString(), ["n"] = nu.ToString(), ["signOfGEpsPlus"] = g.Sign, ["reflectionClass"] = f.Cls[Array.FindIndex(inv.C23[a], x => x != 0)] });
        }
    }
    rep.Table("parallelModes", rows.OrderBy(r => (int)r["cliffordDegree"]).ToList(), true);
    rep.Check("E2b-parallel-modes-no-kinetic-term-and-eigenvalues", parOk2,
        $"on the eight parallel tensors (both eps): the kinetic form <tau_i, A tau_j> vanishes identically, C annihilates them, G and H are diagonal, and H takes the values degree 1: 624, 4: 96, 5: -112/3, 6: 704/3, 8: 832/3, 9: -80/3, 10: 160, 13: 208, each an entry of the table of B in its degree: {parOk2}. So phi * (parallel tensor) with constant phi solves the linearised equation only at the tuned c = that value; there is no kinetic term among these eight (derivatives of phi couple them to non-parallel directions, not analysed here beyond the homogeneous sector).");
}
// characteristic polynomials
(int osc, int real, int zero, int nonReal, int deg, int maxMult, int[] degs) Counts(Curved.Forms f, Q rho)
{
    int o = 0, r = 0, z = 0, nr = 0, dg = 0, mm = 1; var degs = new List<int>();
    foreach (var (_, idx) in f.Blocks) { var q = Curved.CharPoly(f, idx, rho); if (q.IsZero) return (-1, -1, -1, -1, -1, -1, Array.Empty<int>()); var c = q.RootCounts(); o += c.Neg; r += c.Pos; z += c.Zero; nr += c.NonReal; dg += q.Deg; mm = Math.Max(mm, c.MaxMult); degs.Add(q.Deg); }
    return (o, r, z, nr, dg, mm, degs.ToArray());
}
{
    var rowsC = new List<Dictionary<string, object>>(); bool okM = true, okP = true; int maxOscP = 0; bool complexP = false, degOk = true;
    var grid = "1/1000,1/400,1/200,1/100,1/80,1/64,1/55,1/50,1/48,3/140,1/45,2/85,1/42,1/40,1/36,1/30,1/25,1/20,1/16,1/12,1/10,1/8,1/6,1/5,1/4,3/10,1/3,2/5,1/2,3/5,3/4,1,3/2,2,3,4,6,9,16,25,100,400,10000".Split(',');
    // the exploration's scan (oscillatory, real exponent, non-real), in grid order
    var expM = new Dictionary<string, (int, int, int)>(); var expP = new Dictionary<string, (int, int, int)>();
    for (int i = 0; i < grid.Length; i++) expM[grid[i]] = i < 7 ? (60, 0, 0) : i < 24 ? (59, 1, 0) : i < 26 ? (55, 3, 2) : (55, 5, 0);
    var pMid = new (int, int, int)[] { (0, 58, 2), (0, 48, 12), (3, 39, 18), (7, 29, 24), (15, 41, 4), (15, 45, 0), (0, 56, 4), (0, 60, 0), (0, 60, 0), (4, 56, 0), (7, 51, 2), (4, 56, 0), (4, 52, 4), (4, 54, 2), (5, 53, 2), (9, 51, 0) };
    for (int i = 0; i < grid.Length; i++) expP[grid[i]] = i < 7 ? (0, 60, 0) : i < 23 ? pMid[i - 7] : (5, 55, 0);
    foreach (var (f, exp) in new[] { (fM, expM), (fP, expP) })
        foreach (var rs in grid)
        {
            var e = exp[rs];
            Q rho = P(rs); var c = Counts(f, rho); bool ok = (c.osc, c.real, c.nonReal) == e && c.zero == 0 && c.deg == 60;
            if (!c.degs.SequenceEqual(new[] { 15, 14, 18, 13 })) degOk = false;
            if (f.Eps < 0) okM &= ok; else { okP &= ok; maxOscP = Math.Max(maxOscP, c.osc); if (c.nonReal > 0) complexP = true; }
            rowsC.Add(new Dictionary<string, object> { ["eps"] = f.Eps, ["rho"] = rs, ["c"] = f.CVal(rho).ToString(), ["degree"] = c.deg, ["oscillatory"] = c.osc, ["realExponent"] = c.real, ["zero"] = c.zero, ["nonReal"] = c.nonReal, ["maxMultiplicity"] = c.maxMult, ["equalsExploration"] = ok });
        }
    rep.Table("homogeneousSectorRootCounts", rowsC, true);
    rep.Check("E4-homogeneous-pencil-regular-degree-60", degOk && okM && okP,
        $"det(s~ B_A + B_Cs + x0 B_M) per block as an exact polynomial in z = s~^2 (determinants by Chinese remaindering under the Hadamard bound, interpolation with two spare nodes): not identically zero, degrees (15, 14, 18, 13), total 60, at all 43 grid values of rho for each eps: {degOk}. Root counts with multiplicity by Sturm sequences on the squarefree parts (oscillatory z<0, real exponent z>0, non-real): eps = -1: (60,0,0) for the 7 grid values up to 1/55, (59,1,0) from 1/50 to 1/5, (55,3,2) at 1/4 and 3/10, (55,5,0) from 1/3 on: all 43 rows equal the exploration's scan: {okM}. eps = +1: {string.Join("; ", rowsC.Where(r => (int)r["eps"] > 0 && (string)r["rho"] != "1/1000" && ((int)r["oscillatory"] != 5 || (int)r["nonReal"] != 0)).Select(r => $"rho={r["rho"]}: ({r["oscillatory"]},{r["realExponent"]},{r["nonReal"]})"))}; (0,60,0) below and (5,55,0) from rho = 1/5 on: all 43 rows equal the exploration's scan: {okP}.");
    rep.Check("E6-eps-plus-few-oscillatory-roots-and-non-real-roots", okP && maxOscP == 15 && complexP,
        $"eps = +1 on the 43-point grid: the number of oscillatory roots is at most {maxOscP} of 60 and non-real roots occur ({string.Join(", ", rowsC.Where(r => (int)r["eps"] > 0 && (int)r["nonReal"] > 0).Select(r => $"rho={r["rho"]}: {r["nonReal"]}"))}). [sampled: 'at most 15' is the maximum over the 43 grid values (the exploration's grid, recomputed here), not a bound proved for all rho]");
}
{
    // eps = -1: definiteness
    var gIn = fM.Blocks.ToDictionary(kv => kv.Key, kv => Curved.GInertia(fM, kv.Value)); var gInP = fP.Blocks.ToDictionary(kv => kv.Key, kv => Curved.GInertia(fP, kv.Value));
    bool gDef = gIn.All(kv => kv.Key.cls == 0 ? kv.Value.Neg == 0 && kv.Value.Zero == 0 : kv.Value.Pos == 0 && kv.Value.Zero == 0);
    string gs = string.Join(" ", gIn.Select(kv => $"[{kv.Key.cls},{(kv.Key.kp == 0 ? "k" : "p")}]={kv.Value}")); string gsP = string.Join(" ", gInP.Select(kv => $"[{kv.Key.cls},{(kv.Key.kp == 0 ? "k" : "p")}]={kv.Value}"));
    var keys = fM.Blocks.Keys.ToArray();
    var polys = keys.Select(k => Curved.MassDetPoly(fM, fM.Blocks[k])).ToArray();
    Console.WriteLine($"mass determinant polynomials built ({rep.Clock.Elapsed.TotalSeconds:F1}s)");
    var quartic = new UPoly(new Q[] { -16875, -816900, 37467520, 2190570496L, 17431265280L });
    var k0 = Array.IndexOf(keys, (0, 0)); var div = UPoly.DivRem(polys[k0], quartic);
    Q rlo = Q.F(194436, 10000000), rhi = Q.F(194437, 10000000), r50 = Q.F(1, 50);
    bool bracket = quartic.Eval(rlo).Sign < 0 && quartic.Eval(rhi).Sign > 0;
    int signChanges = 0; for (int i = 0; i + 1 < quartic.C.Length; i++) if (quartic.C[i].Sign * quartic.C[i + 1].Sign < 0) signChanges++;
    var rootsTo50 = new int[4]; var rootsAll = new int[4]; var inert = new List<string>(); bool endOk = true;
    Parallel.For(0, 4, Report.PO, i => { var st = new UPoly.Sturm(polys[i]); rootsTo50[i] = st.Count(Q.Zero, r50); rootsAll[i] = st.CountAbove(Q.Zero); });
    for (int i = 0; i < 4; i++) if (polys[i].Eval(Q.Zero).IsZero || polys[i].Eval(r50).IsZero || polys[i].Deg > fM.Blocks[keys[i]].Length) endOk = false;
    var sampleRho = new[] { "1/100", "1/50", "3/10" }; var ins = new (int, int, int)[4, 3];
    Parallel.For(0, 12, Report.PO, q => { ins[q / 3, q % 3] = Curved.MassInertia(fM, fM.Blocks[keys[q / 3]], P(sampleRho[q % 3])); });
    bool defSmall = Enumerable.Range(0, 4).All(i => keys[i].cls == 0 ? ins[i, 0] == (0, fM.Blocks[keys[i]].Length, 0) : ins[i, 0] == (fM.Blocks[keys[i]].Length, 0, 0));
    bool beyond = ins[k0, 1] == (1, 58, 0);
    bool thr = div.Rem.IsZero && bracket && signChanges == 1 && endOk && rootsTo50[k0] == 1 && Enumerable.Range(0, 4).Where(i => i != k0).All(i => rootsTo50[i] == 0);
    rep.Table("massFormEpsMinus", new Dictionary<string, object>
    {
        ["blocks"] = keys.Select(k => $"[{k.cls},{(k.kp == 0 ? "k" : "p")}]").ToArray(), ["degreeOfDeterminantInRho"] = polys.Select(p => p.Deg).ToArray(),
        ["positiveRootsUpToOneFiftieth"] = rootsTo50, ["positiveRootsTotal"] = rootsAll,
        ["inertiaAtRho"] = Enumerable.Range(0, 4).Select(i => Enumerable.Range(0, 3).ToDictionary(j => sampleRho[j], j => ins[i, j].ToString())).ToArray(),
        ["quartic"] = "17431265280 rho^4 + 2190570496 rho^3 + 37467520 rho^2 - 816900 rho - 16875", ["rhoStarBracket"] = "0.0194436 < rho* < 0.0194437",
    }, true);
    rep.Check("E5a-eps-minus-invariant-form-definite-on-each-class", gDef,
        $"eps = -1: exact inertia of G on the four blocks: {gs} (positive definite on the reflection-invariant class, 108 dimensions; negative definite on the class odd under both reflections, 108). For comparison eps = +1: {gsP} (indefinite on every block).");
    rep.Check("E5b-eps-minus-mass-form-definite-below-rho-star", defSmall && beyond && thr,
        $"eps = -1, K := B_Cs + x0 B_M (zero-frequency form; congruent to [[M_ee, C],[C^T, rho M_oo]]): det of [[rho M_ee, rho C],[C^T, rho M_oo]] is an exact polynomial in rho of degrees {string.Join(", ", polys.Select(p => p.Deg))}; on block [0,k] it is divisible by 17431265280 rho^4 + 2190570496 rho^3 + 37467520 rho^2 - 816900 rho - 16875 (remainder zero: {div.Rem.IsZero}), which has exactly one positive root rho* (one sign change of coefficients), 0.0194436 < rho* < 0.0194437 (signs at the two rationals: {bracket}); Sturm counts of distinct roots in (0, 1/50]: {string.Join(", ", rootsTo50)} (the single one is rho*); K is definite at rho = 1/100 on all four blocks (inertias {string.Join(" ", Enumerable.Range(0, 4).Select(i => ins[i, 0].ToString()))}: negative on class 0, positive on class 15) and has inertia {ins[k0, 1]} on [0,k] at rho = 1/50. Hence K is definite on every block for all 0 < rho < rho* and not for rho* <= rho <= 1/50 [proved: inertia is constant where the determinant does not vanish]. Positive roots in total per block: {string.Join(", ", rootsAll)}; at rho = 3/10: {string.Join(" ", Enumerable.Range(0, 4).Select(i => ins[i, 2].ToString()))}.");
    // consequence
    int[] rankA = keys.Select(k => { var idx = fM.Blocks[k]; var e = idx.Where(i => fM.Deg[i] % 2 == 0).ToArray(); var o = idx.Where(i => fM.Deg[i] % 2 == 1).ToArray(); var m = new BigInteger[e.Length, o.Length]; for (int a = 0; a < e.Length; a++) for (int b = 0; b < o.Length; b++) m[a, b] = (fM.BA[e[a], o[b]] * (Q)5).N; if (Enumerable.Range(0, e.Length).Any(a => Enumerable.Range(0, o.Length).Any(b => !(fM.BA[e[a], o[b]] * (Q)5).D.IsOne))) throw new InvalidOperationException("B_A scaling"); return XLA.RankBig(m); }).ToArray();
    int cls0 = Enumerable.Range(0, 4).Where(i => keys[i].cls == 0).Sum(i => rankA[i]), cls15 = Enumerable.Range(0, 4).Where(i => keys[i].cls == 15).Sum(i => rankA[i]);
    rep.Check("E5c-eps-minus-all-sixty-roots-oscillatory-semisimple-one-sign-per-class", defSmall && thr && rankA.SequenceEqual(new[] { 15, 14, 18, 13 }) && cls0 == 29 && cls15 == 31,
        $"for K definite the Hermitian problem (i B_A) t = lambda K t is diagonalisable with real lambda, and the roots of the pencil are s~ = -i/lambda for lambda != 0: purely imaginary, semisimple, 2 rank(B_A_eo) of them per block, i.e. rank(B_A_eo) roots in z = s~^2, all negative. Exact ranks of the even-odd block of B_A: {string.Join(", ", rankA)} (sum 60 = degree). At a root with frequency w > 0 the derivative form is t^+ (i B_A) t = -(t^+ K t)/w: sign opposite to that of K, so one sign per reflection class: + on the {cls0} roots of class 0 (K negative), - on the {cls15} roots of class 15 (K positive). [proved by this argument from the exact definiteness for every 0 < rho < rho*; confirmed by the Sturm counts (60,0,0) at rho = 1/100, 1/64, 1/55 in E4. The exploration obtained the signs by inertia jumps at rho = 1/100; that computation is not ported.]");
}

// ---------------------------------------------------------------- verdict
rep.Table("verdict", new Dictionary<string, object>
{
    ["frozenFourteenDimensionalTheoryHealthyByK1toK5"] = false,
    ["reason"] = "K4 fails on every non-singlet shell (indefinite residue forms; the six negative directions act on generic states); for eps = +1 K3 also fails for every c",
    ["sectorsPassing"] = new[] { "the O(13)-scalar shell (multiplicity 1) in windows of c", "the exactly solved homogeneous sector for eps = -1 and rho < rho* (with K3 read as 'oscillatory', a reading adopted after the fact)" },
    ["everyDecisiveSignFlipsWithEps"] = true, ["conventionIntendedByTheDraft"] = "unresolved",
    ["notAnalysed"] = new[] { "modes with non-zero base momentum", "the metric equation (the metric of Y is fixed)", "shell positions at finite rho outside the homogeneous sector" },
}, true);

// ---------------------------------------------------------------- output
int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
string status = passed == total ? "literal-vacuum-fluctuation-audit-complete-frozen-theory-not-healthy-by-prefixed-criteria" : "review-required-check-failures";
Dictionary<string, object> Doc(Dictionary<string, object> tables) => new()
{
    ["phaseId"] = "phase666-literal-vacuum-fluctuation-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnly"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = tables,
    ["scope"] = "OUR analysis of a quadratic fluctuation operator on a fixed background; pure mathematics of the stated setting; no measured value, no unit, nothing validated as a property of any observed particle",
};
var jo = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "literal_vacuum_fluctuation_audit.json"), JsonSerializer.Serialize(Doc(rep.Tables), jo));
File.WriteAllText(Path.Combine(outDir, "literal_vacuum_fluctuation_audit_summary.json"), JsonSerializer.Serialize(Doc(rep.SummaryTables), jo));
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s");
return 0;
