using System.Diagnostics;
using System.Text.Json;
using Phase632;
using Phase636;

// Phase636: exact inertia audit of the quadratic part of the draft's second-order bosonic action ||Upsilon||^2
// (eq 9.11) at principal-symbol level. See STUDY.md. No physical claim; promotedPhysicalMassClaimCount = 0.

var sw = Stopwatch.StartNew();
var checks = new List<(string Id, bool Passed, string Detail)>();
void Check(string id, bool passed, string detail)
{
    checks.Add((id, passed, detail));
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}
static string Tri(long[] v) => $"({v[0]},{v[1]},{v[2]})";
static bool Eq3(long[] v, long p, long n, long z) => v[0] == p && v[1] == n && v[2] == z;
int threads = 4;

// ---------------------------------------------------------------------------------------------------------------
// 0. Inertia routine self-tests
// ---------------------------------------------------------------------------------------------------------------
{
    bool ok = true; int handCases = 0;
    void T(long[,] m, long p, long n, long z)
    {
        handCases++;
        var r = Sym.Inertia(m);
        var c = Sym.InertiaByCharPoly(m, Enumerable.Range(0, m.GetLength(0)).ToArray());
        if (r.Pos != p || r.Neg != n || r.Zero != z || c.Pos != p || c.Neg != n || c.Zero != z) ok = false;
    }
    T(new long[,] { { 0, 1 }, { 1, 0 } }, 1, 1, 0);
    T(new long[,] { { 0, 1, 1 }, { 1, 0, -1 }, { 1, -1, 0 } }, 2, 1, 0);
    T(new long[,] { { 0, 0, 0 }, { 0, 0, 0 }, { 0, 0, 0 } }, 0, 0, 3);
    T(new long[,] { { 1, 2, 3 }, { 2, 4, 6 }, { 3, 6, 9 } }, 1, 0, 2);
    T(new long[,] { { 2, -1, 0, 0 }, { -1, 2, -1, 0 }, { 0, -1, 2, -1 }, { 0, 0, -1, 2 } }, 4, 0, 0);
    T(new long[,] { { 0, 1, 0, 0 }, { 1, 0, 1, 0 }, { 0, 1, 0, 1 }, { 0, 0, 1, 0 } }, 2, 2, 0);
    T(new long[,] { { -3, 1, 0 }, { 1, -3, 1 }, { 0, 1, -3 } }, 0, 3, 0);
    // pseudo-random symmetric matrices, fixed seed, elimination against characteristic polynomial
    var rng = new Random(636);
    int agree = 0, total = 0;
    for (int t = 0; t < 400; t++)
    {
        int n = 2 + rng.Next(9);
        var m = new long[n, n];
        for (int i = 0; i < n; i++) for (int j = i; j < n; j++) { long v = rng.Next(4) == 0 ? rng.Next(-3, 4) : 0; m[i, j] = v; m[j, i] = v; }
        if (rng.Next(3) == 0) // force a rank deficiency
            for (int j = 0; j < n; j++) { m[0, j] = j == 0 ? m[1, 1] : m[1, j]; m[j, 0] = m[0, j]; }
        if (rng.Next(3) == 0) { for (int j = 0; j < n; j++) { m[0, j] = 0; m[j, 0] = 0; } for (int j = 1; j < n; j++) { m[0, j] = m[j, 0] = m[1, j]; } m[0, 1] = m[1, 0] = m[1, 1]; m[0, 0] = m[1, 1]; }
        var r = Sym.Inertia(m);
        var c = Sym.InertiaByCharPoly(m, Enumerable.Range(0, n).ToArray());
        total++;
        if (r.Pos == c.Pos && r.Neg == c.Neg && r.Zero == c.Zero) agree++;
    }
    Check("inertia-routine-self-test", ok && agree == total,
        $"{handCases} hand-known matrices (including zero-diagonal and rank-deficient cases) and {agree}/{total} seeded pseudo-random integer symmetric matrices: congruence elimination agrees with the independent Faddeev-LeVerrier/Descartes count");
}

// ---------------------------------------------------------------------------------------------------------------
// 1. Control Lie algebras: diagonal invariant forms computed from explicit 2x2 matrices
// ---------------------------------------------------------------------------------------------------------------
Gi[,] Mat(Gi a, Gi b, Gi c, Gi d) => new[,] { { a, b }, { c, d } };
Gi[,] Mul(Gi[,] x, Gi[,] y)
{
    var r = new Gi[2, 2];
    for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) r[i, j] = x[i, 0] * y[0, j] + x[i, 1] * y[1, j];
    return r;
}
Gi Z = Gi.Zero, O = Gi.One, I = Gi.I, mI = new Gi(0, -1), mO = new Gi(-1, 0);
var id2 = Mat(O, Z, Z, O); var s1 = Mat(Z, O, O, Z); var s2 = Mat(Z, mI, I, Z); var s3 = Mat(O, Z, Z, mO);
Gi[,] Scale(Gi c, Gi[,] x) => new[,] { { c * x[0, 0], c * x[0, 1] }, { c * x[1, 0], c * x[1, 1] } };
var algebras = new Dictionary<string, Gi[][,]>
{
    ["su(2)"] = [Scale(I, s1), Scale(I, s2), Scale(I, s3)],
    ["u(2)"] = [Scale(I, id2), Scale(I, s1), Scale(I, s2), Scale(I, s3)],
    ["u(1,1)"] = [Scale(I, id2), Scale(I, s3), s1, s2],
    ["sl(2,R)"] = [Scale(I, s2), s1, s3],
};
var algebraSigns = new Dictionary<string, int[]>();
{
    bool diag = true; var desc = new List<string>();
    foreach (var (name, basis) in algebras)
    {
        var signs = new int[basis.Length];
        for (int i = 0; i < basis.Length; i++)
            for (int j = 0; j < basis.Length; j++)
            {
                var p = Mul(basis[i], basis[j]);
                long b = -(p[0, 0].Re + p[1, 1].Re); // -Re Tr(XY)
                if (i == j) signs[i] = System.Math.Sign(b); else if (b != 0) diag = false;
            }
        if (signs.Any(s => s == 0)) diag = false;
        algebraSigns[name] = signs;
        desc.Add($"{name}: ({signs.Count(s => s > 0)},{signs.Count(s => s < 0)})");
    }
    bool expected = algebraSigns["su(2)"].SequenceEqual(new[] { 1, 1, 1 }) && algebraSigns["u(2)"].SequenceEqual(new[] { 1, 1, 1, 1 })
        && algebraSigns["u(1,1)"].SequenceEqual(new[] { 1, 1, -1, -1 }) && algebraSigns["sl(2,R)"].SequenceEqual(new[] { 1, -1, -1 });
    Check("control-algebra-forms", diag && expected,
        "-Re Tr(XY) on explicit 2x2 bases is diagonal with (compact,non-compact) counts " + string.Join(", ", desc));
}

// ---------------------------------------------------------------------------------------------------------------
// helpers
// ---------------------------------------------------------------------------------------------------------------
var cases = new List<object>();
var caseIndex = new Dictionary<string, (Acc Acc, Plan Plan, Geo Geo, int A, int B)>();

string XiName((long X, long Y) xi, int a, int b)
{
    static string T(long c, int ax) => c == 0 ? "" : (c == 1 ? "" : c.ToString()) + $"e{ax}";
    string l = T(xi.X, a), r = T(xi.Y, b);
    return l.Length > 0 && r.Length > 0 ? l + "+" + r : l + r;
}
long NormSq(Geo g, (long X, long Y) xi, int a, int b) => xi.X * xi.X * g.Sigma(a) + xi.Y * xi.Y * g.Sigma(b);

object Report(string caseId, string note, Geo geo, int a, int b, Plan plan, Acc acc)
{
    caseIndex[caseId] = (acc, plan, geo, a, b);
    long nIn = acc.One("nIn"), gauge = acc.One("gaugeDim");
    var covs = new List<object>();
    for (int xi = 0; xi < plan.Xis.Length; xi++)
    {
        long nsq = NormSq(geo, plan.Xis[xi], a, b);
        long rank = acc.One($"rank|{xi}");
        var inertia = new SortedDictionary<string, long[]>();
        var onQuotient = new SortedDictionary<string, long[]>();
        foreach (var (f, r) in plan.Combos)
        {
            string key = $"{plan.Forms[f]}|{plan.Restrs[r]}";
            var v = acc.Get($"M|{xi}|{key}");
            inertia[key] = v;
        }
        var full = acc.Get($"M|{xi}|actual|all");
        var cross = new SortedDictionary<string, long>();
        for (int r = 1; r < plan.Restrs.Length; r++) cross[plan.Restrs[r]] = acc.One($"cross|{xi}|{plan.Restrs[r]}");
        covs.Add(new
        {
            xi = XiName(plan.Xis[xi], a, b), normSquared = nsq, orbit = nsq > 0 ? "xi^2>0" : nsq < 0 ? "xi^2<0" : "null",
            rankSigma = rank, kernelSigma = nIn - rank, gaugeDirections = gauge, kernelExcessOverGauge = nIn - rank - gauge,
            kernelVersusGauge = nIn - rank == gauge ? "exactly-gauge" : nIn - rank > gauge ? "larger-than-gauge" : "smaller-than-gauge",
            gaugeDirectionsAnnihilated = acc.One($"gaugeViol|{xi}") == 0,
            inertiaPosNegZero = inertia,
            inertiaOnGaugeQuotientActual = new[] { full[0], full[1], full[2] - gauge },
            nonzeroCrossEntriesBetweenRestrictionAndComplement = cross,
        });
    }
    object? residue = null;
    if (plan.Residue)
    {
        var entries = new SortedDictionary<string, object>();
        foreach (var (f, r) in plan.Combos)
        {
            string key = $"{plan.Forms[f]}|{plan.Restrs[r]}";
            var v = acc.Get($"R|{key}");
            long ker = acc.One($"kerM0|{key}");
            long[] m0 = acc.Get($"M|2|{key}"), mp = acc.Get($"M|3|{key}"), mn = acc.Get($"M|4|{key}");
            long[] mp0 = acc.Get($"M|0|{key}"), mn0 = acc.Get($"M|1|{key}");
            entries[key] = new
            {
                kernelOfNullSymbolForm = ker,
                residueInertiaOnKernelPosNegZero = v,
                propagatingRank = v[0] + v[1],
                wrongSignUnderBestOverallSign = System.Math.Min(v[0], v[1]),
                definite = v[0] == 0 || v[1] == 0,
                differenceTowardFirstAxis = new[] { mp[0] - m0[0], mp[1] - m0[1] },
                differenceTowardSecondAxis = new[] { mn[0] - m0[0], mn[1] - m0[1] },
                genericRankFirstAxisSide = mp0[0] + mp0[1], genericRankSecondAxisSide = mn0[0] + mn0[1], nullRank = m0[0] + m0[1],
                differenceMatchesDirect = mp[0] - m0[0] == v[0] && mp[1] - m0[1] == v[1] && mn[0] - m0[0] == v[1] && mn[1] - m0[1] == v[0],
                orbitArgumentApplies = key == "actual|all",
                higherOrderBranchesFirstAxisSide = new[] { mp[0] - m0[0] - v[0], mp[1] - m0[1] - v[1] },
                higherOrderBranchesSecondAxisSide = new[] { mn[0] - m0[0] - v[1], mn[1] - m0[1] - v[0] },
            };
        }
        residue = new
        {
            nullCovector = XiName(plan.Xis[2], a, b), transverseDirection = XiName(plan.Xis[0], a, b),
            definition = "R = M(xi0+n) - M(xi0) - M(n) restricted to ker M(xi0); its radical contains gauge directions and the limit of the generic kernel",
            entries,
        };
    }
    var dims = new SortedDictionary<string, long>();
    foreach (var r in plan.Restrs) dims[r] = acc.One($"dim|{r}");
    var o = new
    {
        caseId, note, signature = $"({geo.P},{geo.N - geo.P})", axes = new[] { a, b }, dimension = nIn, gaugeDimension = gauge,
        groups = acc.One("groups"), outputsOutsideGroup = acc.One("notClosed"), restrictionDimensions = dims,
        covectors = covs, nullResidue = residue,
    };
    cases.Add(o);
    return o;
}

Acc RunSingle(GroupData g, Plan plan) { var acc = new Acc(); Engine.Analyze(g, plan, acc); return acc; }

Acc RunBlocks(ShiabBuilder builder, Geo geo, int a, int b, Plan plan, Func<int, int, bool>[] extra)
{
    var total = new Acc();
    var reps = ShiabBuilder.GroupRepresentatives(geo, a, b);
    Parallel.ForEach(reps, new ParallelOptions { MaxDegreeOfParallelism = threads }, () => new Acc(),
        (k, _, local) => { Engine.Analyze(builder.BuildBlock(k, a, b, extra), plan, local); return local; },
        local => { lock (total) total.Merge(local); });
    return total;
}

bool SameAcc(Acc x, Acc y, Func<string, bool> keys)
{
    foreach (var k in x.V.Keys.Concat(y.V.Keys).Distinct().Where(keys))
        if (!x.Get(k, 3).Take(3).SequenceEqual(y.Get(k, 3).Take(3)) && !(x.V.ContainsKey(k) && y.V.ContainsKey(k) && x.V[k].SequenceEqual(y.V[k]))) return false;
    return true;
}

/// Tensor rule for sigma = s (x) 1 and G = g (x) diag(signs): inertia of m (x) diag(k plus, p minus).
/// restr[r] = (restriction of the one-generator model to read, compact count, non-compact count).
Acc Tensor(Acc one, Plan plan, (string Src, long K, long P)[] restr)
{
    var t = new Acc();
    long nk = restr[0].K, np = restr[0].P;
    t.Add("nIn", one.One("nIn") * (nk + np)); t.Add("gaugeDim", one.One("gaugeDim") * (nk + np)); t.Add("notClosed", 0); t.Add("groups", one.One("groups"));
    for (int r = 0; r < plan.Restrs.Length; r++) t.Add($"dim|{plan.Restrs[r]}", one.One($"dim|{restr[r].Src}") * (restr[r].K + restr[r].P));
    long[] Mix(long[] eta, long k, long p) => [k * eta[0] + p * eta[1], k * eta[1] + p * eta[0], (k + p) * eta[2]];
    for (int xi = 0; xi < plan.Xis.Length; xi++)
    {
        t.Add($"rank|{xi}", one.One($"rank|{xi}") * (nk + np)); t.Add($"gaugeViol|{xi}", one.One($"gaugeViol|{xi}"));
        for (int r = 1; r < plan.Restrs.Length; r++) t.Add($"cross|{xi}|{plan.Restrs[r]}", one.One($"cross|{xi}|{restr[r].Src}") * (restr[r].K + restr[r].P));
        foreach (var (f, r) in plan.Combos)
        {
            var (srcR, k, p) = restr[r];
            var src = one.Get($"M|{xi}|{(f == 2 ? "posForm" : "actual")}|{srcR}");
            t.Add($"M|{xi}|{plan.Forms[f]}|{plan.Restrs[r]}", f == 1 ? Mix(src, k + p, 0) : Mix(src, k, p));
        }
    }
    foreach (var (f, r) in plan.Combos)
    {
        var (srcR, k, p) = restr[r];
        string srcKey = $"{(f == 2 ? "posForm" : "actual")}|{srcR}";
        var src = one.Get($"R|{srcKey}");
        t.Add($"R|{plan.Forms[f]}|{plan.Restrs[r]}", f == 1 ? Mix(src, k + p, 0) : Mix(src, k, p));
        t.Add($"kerM0|{plan.Forms[f]}|{plan.Restrs[r]}", one.One($"kerM0|{srcKey}") * (k + p));
    }
    return t;
}

long[] L(params (int Op, long C)[] terms) { var l = new long[Ops.NOps]; foreach (var (op, c) in terms) l[op] += c; return l; }
long[] Add(long ca, long[] x, long cb, long[] y) => x.Zip(y, (u, v) => ca * u + cb * v).ToArray();
long[] E3A = L((Ops.OpFirst(0, 0), 1), (Ops.OpSecond(0, 0, 0, 0), -1), (Ops.OpSecond(0, 1, 0, 1), 1));
long[] OmegaE3A = L((Ops.OpFirst(1, 0), 1), (Ops.OpSecond(1, 0, 0, 0), -1), (Ops.OpSecond(1, 1, 0, 1), 1));
long[] MemberL(int x1, int x2, int x3, long a, long b, long c, long d) => new Member { X1 = x1, X2 = x2, X3 = x3, A = a, B = b, A2 = a, B2 = b, C = c, D = d }.Lambda();
var allMembers = new List<(string Id, string Note, long[] Lambda, bool UsesOmega)>
{
    ("canonical-tied-CCA", "eq 9.3 two-term member, Phi1 = G, Phi2 = Gamma2, brackets (C,C,A) (Phase591/632 canonical-c1)", MemberL(0, 0, 1, 1, 0, 1, 0), false),
    ("E3A", "gauge-perpendicular, principal-Helmholtz member of Phase632: bracket_A(i gamma_jab, F^ab)", E3A, false),
    ("chiral-einstein-match-CCA", "Phase592 Einstein-matching chiral member: tied CCA, Phi1 = (1-Omega)G, Phi2 = (2+i Omega)Gamma2", MemberL(0, 0, 1, 1, -1, 2, 1), true),
    ("first-term-only", "first (Ricci-like) term of eq 9.3 alone, Phi1 = G, commutator", MemberL(0, 0, 0, 1, 0, 0, 0), false),
    ("canonical-untied-CAA", "Phi1 = G, Phi2 = Gamma2, brackets (C,A,A): Einstein-like on Riemann-type inputs for every Phi1 (Phase632)", MemberL(0, 1, 1, 1, 0, 1, 0), false),
    ("E3A-minus-OmegaE3A", "chiral gauge-perpendicular member (1-Omega)E3A", Add(1, E3A, -1, OmegaE3A), true),
    ("2E3A-plus-OmegaE3A", "invertible-P gauge-perpendicular member (2+Omega)E3A", Add(2, E3A, 1, OmegaE3A), true),
};

// ---------------------------------------------------------------------------------------------------------------
// 2. Controls in Lorentzian signature (1,3), eta = (+,-,-,-): known healthy / unhealthy / constrained cases
// ---------------------------------------------------------------------------------------------------------------
var geo13 = new Geo(1, 3);
var controlPlan = new Plan { CharPolyCheck = true };
var controlSummaries = new List<object>();
{
    // per generator with B = +1 (derived by hand in STUDY.md): timelike (0,3,1), spacelike (2,1,1), null (0,1,3), residue (0,2,1)
    var expected = new Dictionary<string, (int K, int P)> { ["su(2)"] = (3, 0), ["u(2)"] = (4, 0), ["u(1,1)"] = (2, 2), ["sl(2,R)"] = (1, 2) };
    foreach (var (name, signs) in algebraSigns)
    {
        var acc = RunSingle(YangMills.Build(geo13, signs, 0, 1), controlPlan);
        Report($"control-yang-mills-(1,3)-{name}", $"plain Yang-Mills symbol xi^alpha with the trace form of {name}; axis 0 timelike, axis 1 spacelike", geo13, 0, 1, controlPlan, acc);
        var (k, p) = expected[name];
        long g = k + p;
        bool ok = Eq3(acc.Get("M|0|actual|all"), 3 * p, 3 * k, g) && Eq3(acc.Get("M|1|actual|all"), 2 * k + p, k + 2 * p, g)
            && Eq3(acc.Get("M|2|actual|all"), p, k, 3 * g) && Eq3(acc.Get("R|actual|all"), 2 * p, 2 * k, g)
            && acc.One("kerM0|actual|all") == 3 * g && acc.One("rank|0") == 3 * g && acc.One("rank|2") == 3 * g
            && Eq3(acc.Get("M|3|actual|all"), 3 * p, 3 * k, g) && Eq3(acc.Get("M|4|actual|all"), 2 * k + p, k + 2 * p, g)
            && acc.One("charPolyMismatch") == 0 && acc.One("gaugeViol|2") == 0;
        var res = acc.Get("R|actual|all");
        long wrong = System.Math.Min(res[0], res[1]);
        bool healthyExpected = p == 0;
        Check($"control-yang-mills-(1,3)-{name}", ok && (wrong == 0) == healthyExpected && wrong == 2 * System.Math.Min(k, p),
            $"timelike {Tri(acc.Get("M|0|actual|all"))}, spacelike {Tri(acc.Get("M|1|actual|all"))}, null {Tri(acc.Get("M|2|actual|all"))}; residue form on ker M(null) {Tri(res)} -> {wrong} wrong-sign transverse directions ({(healthyExpected ? "healthy" : "unhealthy")} as known); kernel of sigma = gauge at every covector; {acc.One("charPolyCompared")} inertia values confirmed by the independent method");
        controlSummaries.Add(new { control = $"yang-mills-(1,3)-{name}", compactGenerators = k, nonCompactGenerators = p, timelike = acc.Get("M|0|actual|all"), spacelike = acc.Get("M|1|actual|all"), nullCovector = acc.Get("M|2|actual|all"), residueOnShell = res, wrongSignPropagating = wrong, offShellTimelikeDefinite = acc.Get("M|0|actual|all")[0] == 0 || acc.Get("M|0|actual|all")[1] == 0 });
    }
}

// Fierz-Pauli / linearized Einstein-Hilbert quadratic form in (1,3)
{
    int n = 4; int[] eta = [1, -1, -1, -1];
    var basis = new List<long[,]>();
    for (int mu = 0; mu < n; mu++) for (int nu = mu; nu < n; nu++) { var h = new long[n, n]; h[mu, nu] = 1; h[nu, mu] = 1; basis.Add(h); }
    long Bil(long[,] h, long[,] k, long[] xi)
    {
        long xi2 = 0, hk = 0, xhxk = 0, trh = 0, trk = 0, xxh = 0, xxk = 0;
        for (int m = 0; m < n; m++) xi2 += eta[m] * xi[m] * xi[m];
        for (int m = 0; m < n; m++) { trh += eta[m] * h[m, m]; trk += eta[m] * k[m, m]; }
        for (int m = 0; m < n; m++) for (int v = 0; v < n; v++) { hk += eta[m] * eta[v] * h[m, v] * k[m, v]; xxh += eta[m] * eta[v] * xi[m] * xi[v] * h[m, v]; xxk += eta[m] * eta[v] * xi[m] * xi[v] * k[m, v]; }
        for (int v = 0; v < n; v++)
        {
            long a = 0, b = 0;
            for (int m = 0; m < n; m++) { a += eta[m] * xi[m] * h[m, v]; b += eta[m] * xi[m] * k[m, v]; }
            xhxk += eta[v] * a * b;
        }
        return xi2 * hk - 2 * xhxk + xxh * trk + xxk * trh - xi2 * trh * trk;
    }
    long[,] M(long[] xi)
    {
        var m = new long[10, 10];
        for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) m[i, j] = Bil(basis[i], basis[j], xi);
        return m;
    }
    long GaugeViolations(long[] xi)
    {
        var m = M(xi); long viol = 0;
        for (int rho = 0; rho < n; rho++)
        {
            var h = new long[n, n];
            for (int mu = 0; mu < n; mu++) { h[mu, rho] += xi[mu]; h[rho, mu] += xi[mu]; }
            var coords = new long[10]; int c = 0;
            for (int mu = 0; mu < n; mu++) for (int nu = mu; nu < n; nu++) coords[c++] = h[mu, nu];
            for (int i = 0; i < 10; i++) { long s = 0; for (int j = 0; j < 10; j++) s += m[i, j] * coords[j]; if (s != 0) viol++; }
        }
        return viol;
    }
    long[] t = [1, 0, 0, 0], sp = [0, 1, 0, 0], nul = [1, 1, 0, 0], nulT = [2, 1, 0, 0], nulS = [1, 2, 0, 0];
    var all = Enumerable.Range(0, 10).ToArray();
    var it = Sym.Inertia(M(t)); var isp = Sym.Inertia(M(sp)); var inu = Sym.Inertia(M(nul)); var i3 = Sym.Inertia(M(nulT)); var i4 = Sym.Inertia(M(nulS));
    long[,] m0 = M(nul), m3 = M(nulT), m1 = M(t);
    var res = new long[10, 10];
    for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) res[i, j] = m3[i, j] - m0[i, j] - m1[i, j];
    var r = Sym.OnKernel(m0, res, all);
    long viol = GaugeViolations(t) + GaugeViolations(sp) + GaugeViolations(nul) + GaugeViolations(nulT);
    bool cp = new[] { M(t), M(sp), M(nul), M(nulT), M(nulS) }.Zip(new[] { it, isp, inu, i3, i4 }, (m, x) => { var c = Sym.InertiaByCharPoly(m, all); return c.Pos == x.Pos && c.Neg == x.Neg && c.Zero == x.Zero; }).All(b => b);
    bool offShellIndefinite = it.Pos > 0 && it.Neg > 0;
    bool ok = viol == 0 && cp && it.Zero == 4 && System.Math.Min(it.Pos, it.Neg) == 1 && System.Math.Max(it.Pos, it.Neg) == 5
        && isp == (3, 3, 4) && inu.Pos + inu.Neg == 4 && r.KerDim == 6 && r.Pos + r.Neg == 2 && System.Math.Min(r.Pos, r.Neg) == 0
        && i3 == it && i4 == isp && i3.Pos - inu.Pos == r.Pos && i3.Neg - inu.Neg == r.Neg && i4.Pos - inu.Pos == r.Neg && i4.Neg - inu.Neg == r.Pos;
    Check("control-linearized-gravity-(1,3)", ok && offShellIndefinite,
        $"Fierz-Pauli symbol form on symmetric h (10 components, 4 gauge): timelike {it}, spacelike {isp}, null {inu}; residue form on ker M(null) (dim {r.KerDim}) = ({r.Pos},{r.Neg},{r.Zero}): off shell the timelike form is INDEFINITE (conformal mode) while the on-shell residue is definite of rank 2; gauge invariance verified exactly");
    controlSummaries.Add(new { control = "linearized-gravity-(1,3)", timelike = new[] { it.Pos, it.Neg, it.Zero }, spacelike = new[] { isp.Pos, isp.Neg, isp.Zero }, nullCovector = new[] { inu.Pos, inu.Neg, inu.Zero }, residueOnShell = new[] { r.Pos, r.Neg, r.Zero }, wrongSignPropagating = System.Math.Min(r.Pos, r.Neg), offShellTimelikeDefinite = !offShellIndefinite });
}
bool controlsOk = checks.All(c => c.Passed);

// ---------------------------------------------------------------------------------------------------------------
// 3. Small signatures: the same family through the block path and through a dense path
// ---------------------------------------------------------------------------------------------------------------
(long K, long P) AdCounts(Geo g, Func<int, bool> pred)
{
    long k = 0, p = 0;
    for (int j = 0; j < g.Dim; j++) { if (!pred(j)) continue; if (ShiabBuilder.AdSign(g, j) > 0) k++; else p++; }
    return (k, p);
}
bool AdSignRule(Geo g)
{
    int posMask = (1 << g.P) - 1;
    for (int j = 0; j < g.Dim; j++) if (ShiabBuilder.AdSign(g, j) != ((Geo.Deg(j & posMask) & 1) == 0 ? 1 : -1)) return false;
    return true;
}
/// i_xi sigma(xi) = 0 and G-antisymmetry of sigma(xi) on the dense problem.
(long GaugePerpViol, long AntiViol, long SymViol) SymbolIdentities(GroupData g, Geo geo, int a, int b, (long X, long Y)[] xis)
{
    long gp = 0, anti = 0, symv = 0; int dim = geo.Dim;
    foreach (var (x, y) in xis)
    {
        var s = Engine.SymbolAt(g, x, y);
        for (int i = 0; i < g.NIn; i++)
        {
            for (int blade = 0; blade < dim; blade++)
                if (x * geo.Sigma(a) * s[a * dim + blade, i] + y * geo.Sigma(b) * s[b * dim + blade, i] != 0) gp++;
            for (int o = 0; o < g.NOut; o++)
            {
                long l = g.GOut[0][o] * s[o, i], r = g.GOut[0][i] * s[i, o];
                if (l + r != 0) anti++;
                if (l - r != 0) symv++;
            }
        }
    }
    return (gp, anti, symv);
}

var smallSummaries = new List<object>();
bool smallOk = true;
foreach (var (p, q, a, b) in new[] { (1, 3, 0, 1), (3, 1, 0, 3), (2, 2, 0, 2), (3, 3, 0, 3) })
{
    var geo = new Geo(p, q);
    var ops = new Ops(geo);
    string sig = $"({p},{q})";
    var counts = AdCounts(geo, _ => true);
    bool rule = AdSignRule(geo);
    bool omegaReal = ops.RealFormPreserved;
    var plan = new Plan { CharPolyCheck = geo.N == 4 };
    var none = Array.Empty<Func<int, int, bool>>();
    // Yang-Mills with the whole Clifford real form as algebra: dense against the tensor rule
    var signs = Enumerable.Range(0, geo.Dim).Select(j => ShiabBuilder.AdSign(geo, j)).ToArray();
    var ymDense = RunSingle(YangMills.Build(geo, signs, a, b), plan);
    var ymOne = RunSingle(YangMills.Build(geo, [1], a, b), plan);
    var ymTensor = Tensor(ymOne, plan, [("all", counts.K, counts.P), ("all", counts.K, 0), ("all", 0, counts.P)]);
    bool tensorOk = SameAcc(ymDense, ymTensor, k => k.StartsWith("M|") || k.StartsWith("R|") || k.StartsWith("kerM0|") || k.StartsWith("rank|") || k.StartsWith("cross|"));
    Report($"yang-mills-{sig}", $"plain Yang-Mills symbol with the Clifford real form u({counts.K}+{counts.P} generators) and its trace form, dense", geo, a, b, plan, ymDense);
    // Phase632 coefficient tables against the independent literal star/bracket chain in this signature
    var literalDense = new Literal(geo).DenseOps(out bool literalReal);
    bool tablesMatch = true; long tableEntries = 0;
    for (int op = 0; op < Ops.NOps; op++)
    {
        bool usesOmega = op < 4 ? op >= 2 : ((op - 4) >> 2) >= 2 || ((op - 4) & 3) >= 2;
        if (usesOmega && !(literalReal && omegaReal)) continue;
        for (int pair = 0; pair < geo.NPairs; pair++)
            for (int blade = 0; blade < geo.Dim; blade++)
            {
                var column = new long[geo.N * geo.Dim];
                for (int j = 0; j < geo.N; j++) { int v = ops.Comp2(op, pair, blade, j, out int ob); if (v != 0) column[j * geo.Dim + ob] += v; }
                for (int r = 0; r < column.Length; r++) { tablesMatch &= column[r] == literalDense[op][r, pair * geo.Dim + blade]; tableEntries++; }
            }
    }
    // the gauge-perpendicular G-antisymmetric combination of first[G,C], second[G,C;Gamma2,C], second[G,A;Gamma2,A]
    var e3Candidates = new List<(long SC, long SA)>();
    foreach (long sc in new long[] { 1, -1 })
        foreach (long sa in new long[] { 1, -1 })
        {
            var lam = L((Ops.OpFirst(0, 0), 1), (Ops.OpSecond(0, 0, 0, 0), sc), (Ops.OpSecond(0, 1, 0, 1), sa));
            var (gp0, anti0, _) = SymbolIdentities(new ShiabBuilder(ops, lam).BuildDense(a, b, none), geo, a, b, plan.Xis);
            if (gp0 == 0 && anti0 == 0) e3Candidates.Add((sc, sa));
        }
    bool e3Unique = e3Candidates.Count == 1;
    bool e3IsPhase632 = e3Unique && e3Candidates[0] == (-1, 1);
    long[] e3Here = e3Unique ? L((Ops.OpFirst(0, 0), 1), (Ops.OpSecond(0, 0, 0, 0), e3Candidates[0].SC), (Ops.OpSecond(0, 1, 0, 1), e3Candidates[0].SA)) : E3A;
    bool blockDense = true, ident = e3Unique && (e3IsPhase632 || (q & 1) == 0); var perMember = new List<string>();
    foreach (var m0 in allMembers)
    {
        var m = m0;
        if (m.UsesOmega && !omegaReal) continue;
        if (m.Id == "E3A") m = (m.Id, m.Note + (e3IsPhase632 ? "" : $"; in this signature the gauge-perpendicular combination has second-term signs ({e3Candidates.FirstOrDefault().SC},{e3Candidates.FirstOrDefault().SA}) instead of (-1,+1): Hodge-star signs differ when det(metric) = +1"), e3Here, false);
        else if (m.Id.Contains("E3A") && !e3IsPhase632) continue;
        var builder = new ShiabBuilder(ops, m.Lambda);
        var blocks = RunBlocks(builder, geo, a, b, plan, none);
        var denseData = builder.BuildDense(a, b, none);
        var dense = RunSingle(denseData, plan);
        bool same = SameAcc(blocks, dense, k => !k.StartsWith("groups") && !k.StartsWith("charPoly")) && blocks.One("notClosed") == 0 && blocks.One("charPolyMismatch") == 0;
        blockDense &= same;
        var (gp, anti, symv) = SymbolIdentities(denseData, geo, a, b, plan.Xis);
        if (m.Id.Contains("E3A") && (gp != 0 || anti != 0)) ident = false;
        if (m.Id == "canonical-tied-CCA" && gp == 0) ident = false;
        Report($"shiab-{sig}-{m.Id}", m.Note + $"; gauge-perpendicular at symbol level: {gp == 0}; sigma G-antisymmetric: {anti == 0}; G-symmetric: {symv == 0}", geo, a, b, plan, blocks);
        var res = blocks.Get("R|actual|all"); var resK = blocks.Get("R|actual|compact");
        long[] mNull = blocks.Get("M|2|actual|all"), mA = blocks.Get("M|3|actual|all"), mB = blocks.Get("M|4|actual|all");
        long[] hi1 = [mA[0] - mNull[0] - res[0], mA[1] - mNull[1] - res[1]], hi2 = [mB[0] - mNull[0] - res[1], mB[1] - mNull[1] - res[0]];
        perMember.Add($"{m.Id}: simple-root residue {Tri(res)}, higher-order branches ({hi1[0]},{hi1[1]})/({hi2[0]},{hi2[1]}), compact-restricted {Tri(resK)}, positive-ad control {Tri(blocks.Get("R|posAd|all"))}");
        smallSummaries.Add(new
        {
            signature = sig, member = m.Id, gaugePerpendicular = gp == 0, sigmaAntisymmetric = anti == 0,
            rankSigmaGeneric = blocks.One("rank|0"), rankSigmaNull = blocks.One("rank|2"), gauge = blocks.One("gaugeDim"), dimension = blocks.One("nIn"),
            offShellFirstAxis = blocks.Get("M|0|actual|all"), offShellSecondAxis = blocks.Get("M|1|actual|all"), offShellNull = mNull,
            offShellFirstAxisPositiveAdControl = blocks.Get("M|0|posAd|all"), offShellSecondAxisPositiveAdControl = blocks.Get("M|1|posAd|all"),
            offShellFirstAxisCompactRestricted = blocks.Get("M|0|actual|compact"), offShellFirstAxisNonCompactRestricted = blocks.Get("M|0|actual|noncompact"),
            residueActual = res, wrongSignSimpleRoots = System.Math.Min(res[0], res[1]),
            higherOrderBranchesFirstAxisSide = hi1, higherOrderBranchesSecondAxisSide = hi2,
            residuePositiveAdControl = blocks.Get("R|posAd|all"), residuePositiveFormControl = blocks.Get("R|posForm|all"),
            residueCompactRestricted = resK, residueNonCompactRestricted = blocks.Get("R|actual|noncompact"),
            compactTruncationCrossEntries = Enumerable.Range(0, plan.Xis.Length).Sum(x => blocks.One($"cross|{x}|compact")),
        });
    }
    ident &= tablesMatch;
    bool ok = rule && tensorOk && blockDense && ident && counts.K == counts.P;
    smallOk &= ok;
    Check($"small-signature-{sig}", ok,
        $"ad sign rule B(f_J) = (-1)^|J cap positive axes| holds, compact/non-compact = {counts.K}/{counts.P}; Omega operators real in this signature: {omegaReal}; dense Yang-Mills equals the tensor rule: {tensorOk}; block path equals dense path for every member (all keys): {blockDense}; Phase632 tables equal the literal chain on {tableEntries} entries: {tablesMatch}; unique gauge-perpendicular G-antisymmetric sign combination {(e3Unique ? $"({e3Candidates[0].SC},{e3Candidates[0].SA})" : "NOT unique")}, canonical member not gauge-perpendicular: {ident}. " + string.Join("; ", perMember));
}
controlsOk &= smallOk;

// ---------------------------------------------------------------------------------------------------------------
// 4. Signature (7,7), u(64,64): complete computation over all 4096 groups
// ---------------------------------------------------------------------------------------------------------------
var geo77 = new Geo(7, 7);
var ops77 = new Ops(geo77);
int normalNegMask = (1 << 10) | (1 << 11) | (1 << 12) | (1 << 13);
Func<int, bool> normalCompact = j => (Geo.Deg(j & normalNegMask) & 1) == 0;
var counts77 = AdCounts(geo77, _ => true);
var countsR2 = AdCounts(geo77, normalCompact);
Check("ad-form-(7,7)", AdSignRule(geo77) && counts77 == (8192, 8192) && ops77.RealFormPreserved,
    $"trace form on the f_J basis of u(64,64) is diagonal with B(f_J) = (-1)^|J cap positive axes| (so the positive part is the fixed algebra of an involutive automorphism, u(64)+u(64), and the negative part its complement); counts {counts77.K}/{counts77.P}; all Phase632 table coefficients real; stabiliser of the normal-bundle Cartan involution (one reading, see STUDY.md) has {countsR2.K} compact and {countsR2.P} non-compact generators");
controlsOk &= checks.Last().Passed;

// X^(1,3) inside Y^(7,7), two mirror assignments: A = time axis 0 (positive), space axes 7,8,9; B = time axis 7, space axes 0,1,2
int xMaskA = (1 << 0) | (1 << 7) | (1 << 8) | (1 << 9), xMaskB = (1 << 7) | (1 << 0) | (1 << 1) | (1 << 2);
bool Compact77(int blade) => ShiabBuilder.AdSign(geo77, blade) > 0;
var plan77 = new Plan
{
    Restrs = ["all", "compact", "noncompact", "normalCompactStabiliser", "xTangentA", "xTangentA-compact", "xTangentA-normalCompactStabiliser", "normalIndexA", "xTangentB", "xTangentB-compact"],
    Combos = [(0, 0), (1, 0), (2, 0), (0, 1), (0, 2), (0, 3), (0, 4), (1, 4), (0, 5), (0, 6), (0, 7), (0, 8), (1, 8), (0, 9)],
};
var extra77 = new Func<int, int, bool>[]
{
    (_, blade) => normalCompact(blade),
    (j, _) => (xMaskA >> j & 1) != 0,
    (j, blade) => (xMaskA >> j & 1) != 0 && Compact77(blade),
    (j, blade) => (xMaskA >> j & 1) != 0 && normalCompact(blade),
    (j, _) => (xMaskA >> j & 1) == 0,
    (j, _) => (xMaskB >> j & 1) != 0,
    (j, blade) => (xMaskB >> j & 1) != 0 && Compact77(blade),
};
// restrictions for which the restricted form is still invariant under a group acting transitively on each covector class in span(e0,e7)
var invariantKeys = new HashSet<string> { "actual|all", "actual|xTangentA", "actual|xTangentB", "actual|xTangentA-normalCompactStabiliser", "actual|normalIndexA" };
var verdicts = new List<object>();
var mainSummaries = new Dictionary<string, Acc>();
if (controlsOk)
{
    // Yang-Mills comparison by the tensor rule (validated above against dense computations)
    var onePlan = new Plan { Restrs = ["all", "compact", "noncompact", "xA", "nA", "xB"], Combos = [(0, 0), (2, 0), (0, 3), (2, 3), (0, 4), (2, 4), (0, 5), (2, 5)] };
    var ymOne = RunSingle(YangMills.Build(geo77, [1], 0, 7, [j => (xMaskA >> j & 1) != 0, j => (xMaskA >> j & 1) == 0, j => (xMaskB >> j & 1) != 0]), onePlan);
    var ym = Tensor(ymOne, plan77,
    [
        ("all", counts77.K, counts77.P), ("all", counts77.K, 0), ("all", 0, counts77.P), ("all", countsR2.K, countsR2.P),
        ("xA", counts77.K, counts77.P), ("xA", counts77.K, 0), ("xA", countsR2.K, countsR2.P), ("nA", counts77.K, counts77.P),
        ("xB", counts77.K, counts77.P), ("xB", counts77.K, 0),
    ]);
    Report("yang-mills-(7,7)-u(64,64)", "plain Yang-Mills symbol xi^alpha, pairing on Lambda^2 (x) ad; form part computed exactly on Lambda^1 -> Lambda^2, algebra part by the proved tensor rule", geo77, 0, 7, plan77, ym);
    mainSummaries["yang-mills"] = ym;
    foreach (var m in allMembers)
    {
        var t0 = sw.Elapsed;
        var acc = RunBlocks(new ShiabBuilder(ops77, m.Lambda), geo77, 0, 7, plan77, extra77);
        Report($"shiab-(7,7)-{m.Id}", m.Note, geo77, 0, 7, plan77, acc);
        mainSummaries[m.Id] = acc;
        Console.WriteLine($"  (7,7) {m.Id}: {(sw.Elapsed - t0).TotalSeconds:F1}s; residue actual {Tri(acc.Get("R|actual|all"))}");
    }
    // equivariance spot checks with other axis choices
    var eqPlan = new Plan { Residue = false, Combos = [(0, 0)], Restrs = ["all", "compact", "noncompact"] };
    bool eqOk = true; var eqDetail = new List<string>();
    foreach (string id in new[] { "E3A", "canonical-tied-CCA", "chiral-einstein-match-CCA" })
    {
        var m = allMembers.First(x => x.Id == id);
        var main = mainSummaries[id];
        long[] pos = main.Get("M|0|actual|all"), neg = main.Get("M|1|actual|all"), nul = main.Get("M|2|actual|all");
        eqOk &= pos.SequenceEqual(main.Get("M|3|actual|all")) && neg.SequenceEqual(main.Get("M|4|actual|all"));
        var b2 = new ShiabBuilder(ops77, m.Lambda);
        var mixed = RunBlocks(b2, geo77, 3, 11, eqPlan, []);
        eqOk &= pos.SequenceEqual(mixed.Get("M|0|actual|all")) && neg.SequenceEqual(mixed.Get("M|1|actual|all")) && nul.SequenceEqual(mixed.Get("M|2|actual|all"))
            && pos.SequenceEqual(mixed.Get("M|3|actual|all")) && neg.SequenceEqual(mixed.Get("M|4|actual|all"));
        var pp = RunBlocks(b2, geo77, 1, 5, eqPlan, []);
        var nn = RunBlocks(b2, geo77, 8, 12, eqPlan, []);
        for (int xi = 0; xi < 5; xi++) eqOk &= pos.SequenceEqual(pp.Get($"M|{xi}|actual|all")) && neg.SequenceEqual(nn.Get($"M|{xi}|actual|all"));
        eqOk &= mixed.One("notClosed") + pp.One("notClosed") + nn.One("notClosed") == 0;
        eqDetail.Add($"{id}: xi^2>0 {Tri(pos)}, xi^2<0 {Tri(neg)}, null {Tri(nul)}");
    }
    // the same for the restrictions that keep a transitive symmetry: inertia at e0 = at 2e0+e7, at e7 = at e0+2e7
    foreach (var acc in mainSummaries.Values)
        foreach (string key in invariantKeys)
            eqOk &= acc.Get($"M|0|{key}").SequenceEqual(acc.Get($"M|3|{key}")) && acc.Get($"M|1|{key}").SequenceEqual(acc.Get($"M|4|{key}"));
    foreach (var acc in mainSummaries.Values)
        foreach (string key in invariantKeys)
        {
            long[] res = acc.Get($"R|{key}"), m0 = acc.Get($"M|2|{key}"), mA = acc.Get($"M|3|{key}"), mB = acc.Get($"M|4|{key}");
            long h1p = mA[0] - m0[0] - res[0], h1n = mA[1] - m0[1] - res[1], h2p = mB[0] - m0[0] - res[1], h2n = mB[1] - m0[1] - res[0];
            eqOk &= h1p >= 0 && h1n >= 0 && h1p == h2p && h1n == h2n;
        }
    Check("orbit-independence-(7,7)", eqOk,
        "with the invariant pairing the inertia depends only on the orbit of xi: e0, 2e0+e7, e3, 2e3+e11, e1, e5, e1+e5, 2e1+e5, e1+2e5 agree (xi^2>0); e7, e0+2e7, e11, e3+2e11, e8, e12, e8+e12, ... agree (xi^2<0); e0+e7 and e3+e11 agree (null); on both sides of the cone the inertia jump minus the first-order residue is the same non-negative pair (even-order branches); the same holds at e0/2e0+e7 and e7/e0+2e7 for the Lorentz-invariant restrictions (form index tangent to X, normal form index, normal-compact stabiliser). " + string.Join("; ", eqDetail));
    bool closed = mainSummaries.Values.All(a => a.One("notClosed") == 0);
    bool gaugeOk = mainSummaries.Values.All(a => Enumerable.Range(0, 5).All(x => a.One($"gaugeViol|{x}") == 0));
    Check("block-decomposition-closed-(7,7)", closed && mainSummaries.Values.Skip(1).All(a => a.One("groups") == 4096 && a.One("nIn") == 229376 && a.One("gaugeDim") == 16384),
        "for every member and every covector in span(e0,e7), every output of every basis input lies in the output group of its multi-parity group {K,K^c,K^(07),K^(07)c}; 4096 groups x 56 inputs = 229376; the output pairing is diagonal, so the symbol form is exactly block diagonal");
    Check("gauge-directions-in-kernel-(7,7)", gaugeOk, "sigma(xi)(xi (x) lambda) = 0 exactly for all 16384 lambda, every member and covector");

    foreach (var (id, acc) in mainSummaries)
    {
        var table = new SortedDictionary<string, object>();
        foreach (var (f, r) in plan77.Combos)
        {
            string key = $"{plan77.Forms[f]}|{plan77.Restrs[r]}";
            long[] res = acc.Get($"R|{key}"), mNull = acc.Get($"M|2|{key}"), mA = acc.Get($"M|3|{key}"), mB = acc.Get($"M|4|{key}");
            bool inv = invariantKeys.Contains(key);
            long[] hi1 = [mA[0] - mNull[0] - res[0], mA[1] - mNull[1] - res[1]], hi2 = [mB[0] - mNull[0] - res[1], mB[1] - mNull[1] - res[0]];
            long cross = r == 0 ? 0 : Enumerable.Range(0, 5).Sum(x => acc.One($"cross|{x}|{plan77.Restrs[r]}"));
            table[key] = new
            {
                dimension = acc.One($"dim|{plan77.Restrs[r]}"),
                offShellE0 = acc.Get($"M|0|{key}"), offShellE7 = acc.Get($"M|1|{key}"), offShellNull = mNull, offShellTwoE0PlusE7 = mA, offShellE0PlusTwoE7 = mB,
                kernelOfNullForm = acc.One($"kerM0|{key}"),
                simpleRootResidueInertia = res, simpleRootCount = res[0] + res[1],
                wrongSignSimpleRootsUnderBestOverallSign = System.Math.Min(res[0], res[1]), residueDefinite = res[0] == 0 || res[1] == 0,
                lorentzInvariantRestriction = inv,
                higherOrderBranchesPositiveSide = inv ? hi1 : null, higherOrderBranchesNegativeSide = inv ? hi2 : null,
                higherOrderConsistentWithEvenOrder = inv ? hi1.SequenceEqual(hi2) : (bool?)null,
                crossEntriesWithComplementSummedOverFiveCovectors = f == 0 ? cross : (long?)null,
                consistentTruncationAtQuadraticOrder = f == 0 ? cross == 0 : (bool?)null,
            };
        }
        verdicts.Add(new
        {
            reading = id,
            dimension = acc.One("nIn"), gaugeDimension = acc.One("gaugeDim"),
            rankSigma = new { xiSquaredPositive = acc.One("rank|0"), xiSquaredNegative = acc.One("rank|1"), nullCovector = acc.One("rank|2") },
            kernelSigmaExcessOverGauge = new { xiSquaredPositive = acc.One("nIn") - acc.One("rank|0") - acc.One("gaugeDim"), xiSquaredNegative = acc.One("nIn") - acc.One("rank|1") - acc.One("gaugeDim"), nullCovector = acc.One("nIn") - acc.One("rank|2") - acc.One("gaugeDim") },
            byPairingAndRestriction = table,
        });
    }
}

// ---------------------------------------------------------------------------------------------------------------
// 5. Verdict and output
// ---------------------------------------------------------------------------------------------------------------
bool allPassed = checks.All(c => c.Passed);
bool anyDefinite = false, allIndefinite = true;
if (controlsOk)
    foreach (var (id, acc) in mainSummaries)
    {
        var r = acc.Get("R|actual|all");
        bool def = r[0] == 0 || r[1] == 0;
        anyDefinite |= def; allIndefinite &= !def;
    }
string terminalStatus = !allPassed ? "internal-control-failed"
    : allIndefinite ? "inertia-audit-complete-wrong-sign-on-shell-modes-in-every-reading"
    : "inertia-audit-complete-mixed-see-verdicts";

var predictionLog = BuildPredictions();
object BuildPredictions()
{
    if (!controlsOk || mainSummaries.Count == 0) return new { note = "not evaluated" };
    bool Indef(long[] v) => v[0] > 0 && v[1] > 0;
    var shiab = mainSummaries.Where(kv => kv.Key != "yang-mills").ToList();
    var e13 = caseIndex.TryGetValue("shiab-(1,3)-E3A", out var c13) ? c13.Acc : null;
    return new object[]
    {
        new { prediction = "P1 plain Yang-Mills in (7,7), u(64,64): residue inertia (98304,98304)", recordedBeforeFirstRun = true, outcome = Eq3(mainSummaries["yang-mills"].Get("R|actual|all"), 98304, 98304, mainSummaries["yang-mills"].Get("R|actual|all")[2]) ? "held" : "refuted" },
        new { prediction = "P2 every Shiab reading has an indefinite residue form with n+ = n- exactly", recordedBeforeFirstRun = true, outcome = shiab.All(kv => Indef(kv.Value.Get("R|actual|all")) && kv.Value.Get("R|actual|all")[0] == kv.Value.Get("R|actual|all")[1]) ? "held" : shiab.All(kv => Indef(kv.Value.Get("R|actual|all"))) ? "partly: indefinite in every reading, but n+ != n- in at least one" : "refuted" },
        new { prediction = "P3 residue stays indefinite with a positive ad form (form-index source alone) and with a positive form metric (algebra source alone)", recordedBeforeFirstRun = true, outcome = $"positive-form half held in every reading: {shiab.All(kv => Indef(kv.Value.Get("R|posForm|all")))}; positive-ad half REFUTED for the formal residue: it is semidefinite or zero in {shiab.Count(kv => !Indef(kv.Value.Get("R|posAd|all")))} of {shiab.Count} readings (indefinite only in: {string.Join(", ", shiab.Where(kv => Indef(kv.Value.Get("R|posAd|all"))).Select(kv => kv.Key))}); the positive-ad OFF-shell form at e0 is nevertheless indefinite in every reading: {shiab.All(kv => Indef(kv.Value.Get("M|0|posAd|all")))}" },
        new { prediction = "P4 restriction to u(64)+u(64) is not a consistent quadratic truncation for any Shiab reading, but is for Yang-Mills", recordedBeforeFirstRun = true, outcome = shiab.All(kv => Enumerable.Range(0, 5).Sum(x => kv.Value.One($"cross|{x}|compact")) > 0) ? "held" : "refuted in at least one reading: see verdicts" },
        new { prediction = "P5 restricted to u(64)+u(64) the (7,7) residue is still indefinite", recordedBeforeFirstRun = true, outcome = shiab.All(kv => Indef(kv.Value.Get("R|actual|compact"))) ? "held" : "refuted in at least one reading: see verdicts" },
        new { prediction = "P6 Lorentzian (1,3) analogue with u(2,2): E3A residue indefinite; restricted to the compact subalgebra definite", recordedBeforeFirstRun = true, outcome = e13 is null ? "not evaluated" : $"full {Tri(e13.Get("R|actual|all"))}, compact-restricted {Tri(e13.Get("R|actual|compact"))}: " + (Indef(e13.Get("R|actual|all")) && !Indef(e13.Get("R|actual|compact")) ? "held" : "refuted or partly refuted") },
        new { prediction = "P7 ker sigma(xi) strictly larger than gauge for every Shiab reading at every nonzero xi", recordedBeforeFirstRun = true, outcome = shiab.All(kv => Enumerable.Range(0, 3).All(x => kv.Value.One("nIn") - kv.Value.One($"rank|{x}") > kv.Value.One("gaugeDim"))) ? "held" : "refuted in at least one reading: see verdicts" },
    };
}

var proc = Process.GetCurrentProcess();
var common = new
{
    phaseId = "phase636-indefinite-form-quadratic-action-inertia-audit",
    terminalStatus,
    checksPassed = checks.Count(c => c.Passed),
    checksTotal = checks.Count,
    promotedPhysicalMassClaimCount = 0,
    question = "Does the indefinite invariant form on u(64,64) give wrong-sign on-shell modes in the principal part of the draft's second-order bosonic action ||Upsilon||^2 (eq 9.11), or are they removed by gauge symmetry?",
    criterion = "Symbol form M(xi) = sigma(xi)^T G sigma(xi). On-shell space at a null covector xi0: ker M(xi0). Residue form R = d/dt M(xi0 + t n) at t = 0 restricted to ker M(xi0) (n any covector with n.xi0 != 0). R vanishes on gauge directions and on the limit of the generic kernel; its rank counts simple characteristic roots (propagating polarisations) and its inertia their relative signs. Healthy = definite. Off-shell inertia at xi^2 != 0 is reported but is NOT the criterion (linearised gravity is indefinite off shell and definite on shell).",
    conventions = new
    {
        signature = "(7,7): sigma_a = +1 for a = 0..6, -1 for a = 7..13 (Phase590-632)",
        adPairing = "B(X,Y) = -Re Tr(XY)/128 on u(64,64), diagonal +-1 in the f_J basis; +1 exactly on u(64)+u(64)",
        outputPairing = "G = (metric on one-forms) x B on Lambda^1 (x) ad, the Phase632 output convention (star^-1 applied); the Lambda^13 pairing differs by the global factor (-1)^7 = -1, and the draft fixes no overall sign: only the unordered pair {n+, n-} is meaningful",
        inertiaOrder = "(n+, n-, n0)",
        controlsCompleteBeforeDraftCases = true,
    },
    generalStatements = new object[]
    {
        new { evidence = "proved", statement = "The Hessian of ||Upsilon||^2 at any configuration with Upsilon = 0 is the pull-back of the pairing G through the linearisation L of Upsilon (draft eq 10.9: L = S d_A + kappa *). Its negative index is the negative index of G on the image of L. Upsilon = 0 gives an absolute minimum only for a definite G; here it gives a critical point whose index per covector is the n- column reported for M(xi) (principal part)." },
        new { evidence = "proved", statement = "With kappa != 0 the linearised field is tau = varpi - d eta (the epsilon fluctuation is pure Stueckelberg), the full symbol is i sigma(xi) + kappa, and for every covector xi it is invertible for all but finitely many kappa; there the off-shell Hermitian form has exactly the inertia of G: (114688,114688,0). No gauge direction remains to be divided out. This is an off-shell statement and by the gravity control it is not by itself a pathology." },
        new { evidence = "proved", statement = "Conjugation by a constant epsilon replaces M(xi) by a congruent matrix (G is Ad-invariant), so no inertia changes; around epsilon = 1, F = 0 the variation of epsilon^-1 Phi epsilon multiplies F and drops out of the quadratic form." },
        new { evidence = "proved", statement = "u(64)+u(64) does not contain the boost generators gamma_a gamma_b (a < 7 <= b) of spin(7,7): restricting the connection to the maximal compact subalgebra removes the non-compact part of the spin connection and breaks Spin(7,7) (and Spin(1,3)) covariance." },
        new { evidence = "computed-full", statement = "All (7,7) inertia values are computed on all 4096 multi-parity groups, i.e. on the whole of Lambda^1 (x) u(64,64) for each listed covector; orbit representatives suffice only for the invariant pairing and for the restrictions marked lorentzInvariantRestriction." },
        new { evidence = "unresolved", statement = "The mass-shell structure for kappa != 0, lower-order terms, non-flat backgrounds, the pull-back to X^(1,3), and any quantisation are not addressed. The draft does not say which pairing sign, which Shiab member, or which reduction (if any) it intends." },
    },
    controls = controlSummaries,
    verdicts,
    smallSignatureAnalogues = smallSummaries,
    predictionLog,
    bigIntegerFallbacks = Sym.BigFallbacks,
    runtimeSeconds = System.Math.Round(sw.Elapsed.TotalSeconds, 1),
    peakWorkingSetMiB = proc.PeakWorkingSet64 / (1024 * 1024),
    checks = checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToArray(),
};
string outDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "output");
if (!Directory.Exists(Path.Combine(outDir, ".."))) outDir = Path.Combine(Directory.GetCurrentDirectory(), "output");
outDir = Path.GetFullPath(outDir);
Directory.CreateDirectory(outDir);
var jsonOpts = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
File.WriteAllText(Path.Combine(outDir, "indefinite_form_quadratic_action_inertia_audit_summary.json"), JsonSerializer.Serialize(common, jsonOpts));
File.WriteAllText(Path.Combine(outDir, "indefinite_form_quadratic_action_inertia_audit.json"), JsonSerializer.Serialize(new { summary = common, cases }, jsonOpts));

Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => c.Passed)}/{checks.Count}");
Console.WriteLine($"runtime {sw.Elapsed.TotalSeconds:F1}s, peak working set {proc.PeakWorkingSet64 / (1024 * 1024)} MiB, BigInteger fallbacks {Sym.BigFallbacks}");
return allPassed ? 0 : 1;
