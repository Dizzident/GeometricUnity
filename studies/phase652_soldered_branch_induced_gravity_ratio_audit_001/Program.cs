using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using Phase633;
using Phase652;

const string PhaseId = "phase652-soldered-branch-induced-gravity-ratio-audit";
var sw = Stopwatch.StartNew();
string studyDir = FindStudyDir();
string outputDir = Path.Combine(studyDir, "output");
Directory.CreateDirectory(outputDir);

var checks = new List<(string Id, bool Passed, string Detail)>();
void Check(string id, bool passed, string detail)
{
    checks.Add((id, passed, detail));
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}
var predictions = new List<(string Id, bool Held, string Observed)>();
void Predict(string id, bool held, string observed)
{
    predictions.Add((id, held, observed));
    Console.WriteLine($"[prediction {(held ? "held" : "REFUTED")}] {id}: {observed}");
}

Fr F(int a, int b = 1) => Fr.Of(a, b);
var quarter = F(1, 4);
int[] etaL = { 1, -1, -1, -1 };
int[] etaE = { 1, 1, 1, 1 };
var mb = new MetricBundle(etaL);

// ================================================================ A. signature of the fibre metric
var sigTable = new List<Dictionary<string, object?>>();
{
    Fr[] lams = { F(-3), F(-1), F(0), F(1, 8), F(1, 5), F(6, 25), quarter, F(13, 50), F(5, 18), F(3, 10), F(1, 3), F(1, 2), F(1), F(2), F(7, 3), F(100) };
    bool ok = true;
    foreach (var lam in lams)
    {
        var (p, ng, z) = Mx.Inertia(mb.GMatrix(lam));
        var want = lam.Equals(quarter) ? (6, 3, 1) : (lam - quarter).Sign < 0 ? (7, 3, 0) : (6, 4, 0);
        ok &= (p, ng, z) == want;
        sigTable.Add(new() { ["lambda"] = lam.ToString(), ["fibreSignature"] = $"({p},{ng})" + (z > 0 ? $" + {z} null" : ""), ["totalWithBase13"] = z > 0 ? "degenerate" : $"({p + 1},{ng + 3})" });
    }
    Check("A1-signature-vs-lambda", ok, "inertia of G_lambda at a (1,3) point for 16 rational lambda: (7,3) for lambda < 1/4, (6,3)+1 null at lambda = 1/4, (6,4) for lambda > 1/4");

    // traceless block and the trace direction
    var tl = new List<Fr[,]>();
    for (int a = 0; a < mb.m; a++)
    {
        var e = mb.BasisMatrix(a);
        var tr = Mx.Tr(mb.Endo(e));
        var h = Mx.Zero(4);
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) h[i, j] = e[i, j] - (i == j ? tr * F(1, 4) * (Fr)etaL[i] : Fr.Zero);
        tl.Add(h);
    }
    var tlBasis = Mx.SpanBasis(tl);
    var etaM = Mx.Diag(etaL);
    bool tlOk = tlBasis.Count == 9, orth = true, normOk = true, lamIndep = true;
    foreach (var lam in new[] { F(0), F(1, 2), F(-2), F(5, 18), F(7, 3) })
    {
        var gram = new Fr[9, 9];
        for (int i = 0; i < 9; i++) for (int j = 0; j < 9; j++) gram[i, j] = mb.G(lam, tlBasis[i], tlBasis[j]);
        tlOk &= Mx.Inertia(gram) == (6, 3, 0);
        for (int i = 0; i < 9; i++) { orth &= mb.G(lam, etaM, tlBasis[i]).IsZero; lamIndep &= mb.G(lam, tlBasis[i], tlBasis[i]).Equals(mb.G(F(0), tlBasis[i], tlBasis[i])); }
        normOk &= mb.G(lam, etaM, etaM).Equals(F(4) * (F(1) - F(4) * lam));
    }
    Check("A2-traceless-6-3-and-trace-norm", tlOk && orth && normOk && lamIndep, "traceless part has signature (6,3) independent of lambda; trace direction is orthogonal to it with norm 4(1-4 lambda)");
    var pdB = new MetricBundle(etaE);
    Check("A3-positive-definite-analogue", Mx.Inertia(pdB.GMatrix(F(0))) == (10, 0, 0) && Mx.Inertia(pdB.GMatrix(F(1, 2))) == (9, 1, 0),
        "positive-definite base point: (10,0) at lambda = 0 and (9,1) at lambda = 1/2 (the one negative direction is the trace)");
    Predict("P1", ok && tlOk && orth && normOk, "(7,3) below 1/4, degenerate at 1/4, (6,4) above; traceless (6,3); literal Frobenius (lambda=0) gives (7,3), the case the draft discards");
}

// ================================================================ B. the fibre as a symmetric space
var fibreTable = new List<Dictionary<string, object?>>();
Fr FibreScalarExpected(int n) => F(-n * (n - 1) * (n + 2), 8);
{
    var cases = new (string name, int[] eta)[]
    {
        ("n=4 (1,3)", etaL), ("n=4 (4,0)", etaE), ("n=3 (3,0)", new[] { 1, 1, 1 }), ("n=3 (1,2)", new[] { 1, -1, -1 }), ("n=2 (2,0)", new[] { 1, 1 }), ("n=2 (1,1)", new[] { 1, -1 }),
    };
    Fr[] lams = { F(0), F(1, 2), F(5, 18), F(1, 3), F(1), F(-1), F(2, 7) };
    bool formulaOk = true, ricOk = true, scalOk = true;
    var jobs = (from c in cases from lam in lams where !(F(1) - F(c.eta.Length) * lam).IsZero select (c, lam)).ToList();
    var res = new ConcurrentDictionary<(string, Fr), (bool f, bool r, Fr s)>();
    Parallel.ForEach(jobs, new ParallelOptions { MaxDegreeOfParallelism = 4 }, job =>
    {
        var b = new MetricBundle(job.c.eta);
        int n = b.n, m = b.m;
        var cv = Curv.Compute(b.FibreMetricSeries(job.lam), false);
        var xs = Enumerable.Range(0, m).Select(a => b.Endo(b.BasisMatrix(a))).ToArray();
        bool f = true, r = true;
        var mq = F(-1, 4);
        for (int a = 0; a < m; a++) for (int bb = 0; bb < m; bb++) for (int c = 0; c < m; c++) for (int d = c + 1; d < m; d++)
        {
            var z = Mx.Scale(mq, Mx.Comm(Mx.Comm(xs[c], xs[d]), xs[bb]));
            var want = Mx.Tr(Mx.Mul(xs[a], z)) - job.lam * Mx.Tr(xs[a]) * Mx.Tr(z);
            if (!want.Equals(cv.Riem[a, bb, c, d])) f = false;
        }
        var invN = Fr.Of(1, n);
        for (int a = 0; a < m; a++) for (int bb = 0; bb < m; bb++)
        {
            var want = F(-n, 4) * (Mx.Tr(Mx.Mul(xs[a], xs[bb])) - invN * Mx.Tr(xs[a]) * Mx.Tr(xs[bb]));
            if (!want.Equals(cv.Ric[a, bb])) r = false;
        }
        res[(job.c.name, job.lam)] = (f, r, cv.Scalar);
    });
    foreach (var job in jobs)
    {
        var (f, r, s) = res[(job.c.name, job.lam)];
        formulaOk &= f; ricOk &= r; scalOk &= s.Equals(FibreScalarExpected(job.c.eta.Length));
        fibreTable.Add(new() { ["case"] = job.c.name, ["lambda"] = job.lam.ToString(), ["riemannEqualsMinusQuarterDoubleBracket"] = f, ["ricciEqualsMinusNOver4TracelessForm"] = r, ["scalarCurvature"] = s.ToString() });
    }
    Check("B1-fibre-riemann-double-bracket", formulaOk, $"jet computation of the Riemann tensor of G_lambda equals G_lambda(.,-(1/4)[[X,Y],Z]) in {jobs.Count} (dimension, signature, lambda) cases");
    Check("B2-fibre-ricci", ricOk, "Ricci = -(n/4)(tr(XY) - (1/n) trX trY) in every case: proportional to the traceless form only, zero on the trace direction, independent of lambda");
    Check("B3-fibre-scalar-curvature", scalOk, "scalar curvature = -n(n-1)(n+2)/8 in every case: -9 (n=4), -15/4 (n=3), -1 (n=2), for every lambda != 1/n and both signatures");

    // n = 2 control: hyperbolic plane times a line
    var b2 = new MetricBundle(new[] { 1, 1 });
    var hx = b2.Endo(new Fr[,] { { F(1), F(0) }, { F(0), F(-1) } });
    var hy = b2.Endo(new Fr[,] { { F(0), F(1) }, { F(1), F(0) } });
    var k2 = Sectional(b2, F(0), hx, hy);
    Check("B4-control-n2-gauss-curvature", k2.HasValue && k2.Value.Equals(F(-1, 2)), $"Gaussian curvature of the traceless (SL(2)/SO(2)) factor in the tr(g^-1 h g^-1 k) normalisation = {k2}; the trace line is flat");

    // sectional curvatures on coordinate planes
    var rnd = new Random(6521);
    Fr[,] RandSym(MetricBundle b)
    {
        var h = Mx.Zero(b.n);
        for (int i = 0; i < b.n; i++) for (int j = i; j < b.n; j++) { h[i, j] = F(rnd.Next(-4, 5), rnd.Next(1, 4)); h[j, i] = h[i, j]; }
        return h;
    }
    var pd4 = new MetricBundle(etaE);
    bool pdRange = true; int pdCount = 0;
    Fr pdMin = F(0), pdMax = F(-1);
    foreach (var lam in new[] { F(0), F(1, 8), F(-1) })
        for (int t = 0; t < 200; t++)
        {
            var k = Sectional(pd4, lam, pd4.Endo(RandSym(pd4)), pd4.Endo(RandSym(pd4)));
            if (!k.HasValue) continue;
            pdCount++;
            if ((k.Value - pdMin).Sign < 0) pdMin = k.Value;
            if ((k.Value - pdMax).Sign > 0) pdMax = k.Value;
            pdRange &= k.Value.Sign <= 0 && (k.Value + F(1, 2)).Sign >= 0;
        }
    Check("B5-positive-definite-sectional-range", pdRange, $"{pdCount} random rational planes, positive-definite point, lambda in {{0, 1/8, -1}} (fibre metric positive definite): all sectional curvatures in [-1/2, 0]");

    var coordValues = new SortedSet<string>();
    foreach (var lam in new[] { F(0), F(1, 2) })
        for (int a = 0; a < mb.m; a++) for (int bb = a + 1; bb < mb.m; bb++)
        {
            var k = Sectional(mb, lam, mb.Endo(mb.BasisMatrix(a)), mb.Endo(mb.BasisMatrix(bb)));
            if (k.HasValue) coordValues.Add($"lambda={lam}: {k.Value}");
        }
    // unboundedness witness: a rational pencil of planes through a degenerate plane
    string witness = "none";
    bool unbounded = false;
    for (int a = 0; a < mb.m && !unbounded; a++) for (int b0 = 0; b0 < mb.m && !unbounded; b0++) for (int b1 = 0; b1 < mb.m && !unbounded; b1++)
    {
        if (a == b0 || a == b1 || b0 == b1) continue;
        var x = mb.Endo(mb.BasisMatrix(a));
        Fr? At(Fr t) => Sectional(mb, F(1, 2), x, Mx.Add(mb.Endo(mb.BasisMatrix(b0)), Mx.Scale(t, mb.Endo(mb.BasisMatrix(b1)))));
        var lo = At(F(1) - F(1, 1000000));
        var hi = At(F(1) + F(1, 1000000));
        var at1 = At(F(1));
        if (at1.HasValue || !lo.HasValue || !hi.HasValue) continue;
        if (lo.Value.Sign * hi.Value.Sign < 0 && (Abs(lo.Value) - F(10000)).Sign > 0 && (Abs(hi.Value) - F(10000)).Sign > 0)
        {
            unbounded = true;
            witness = $"X = e_{mb.Pairs[a]}, Y_t = e_{mb.Pairs[b0]} + t e_{mb.Pairs[b1]}, lambda = 1/2: plane degenerate at t = 1; K(1 - 1e-6) = {Approx(lo.Value)}, K(1 + 1e-6) = {Approx(hi.Value)}";
        }
    }
    Check("B6-lorentzian-sectional-unbounded", unbounded, "(1,3) point: sectional curvature is unbounded of both signs (exact rational witness): " + witness);
    fibreTable.Add(new() { ["case"] = "n=4 (1,3) coordinate planes", ["sectionalCurvatureValues"] = coordValues.ToList() });
    Predict("P2", formulaOk && ricOk && scalOk && (k2?.Equals(F(-1, 2)) ?? false) && pdRange && unbounded,
        "R = -(1/4)[[X,Y],Z]; Ricci = -(n/4) traceless form; scalar curvature -9 / -15/4 / -1 independent of lambda and signature; K(SL2/SO2) = -1/2; unbounded sectional curvature at a (1,3) point");
}

// ================================================================ sample data
var rng = new Random(652);
Fr[,,,] RandomQ(int n, Random r)
{
    var q = new Fr[n, n, n, n];
    for (int mu = 0; mu < n; mu++) for (int nu = mu; nu < n; nu++) for (int a = 0; a < n; a++) for (int b = a; b < n; b++)
    {
        var v = F(r.Next(-2, 3));
        q[mu, nu, a, b] = v; q[nu, mu, a, b] = v; q[mu, nu, b, a] = v; q[nu, mu, b, a] = v;
    }
    return q;
}
Fr[,,,] BlockCurvatureQ(int[] eta, (int[] idx, Fr k)[] blocks)
{
    int n = eta.Length;
    var q = new Fr[n, n, n, n];
    for (int mu = 0; mu < n; mu++) for (int nu = 0; nu < n; nu++) for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) q[mu, nu, a, b] = Fr.Zero;
    Fr E(int i, int j) => i == j ? (Fr)eta[i] : Fr.Zero;
    foreach (var (idx, k) in blocks)
        foreach (int mu in idx) foreach (int nu in idx) foreach (int a in idx) foreach (int b in idx)
            q[mu, nu, a, b] = -(k * F(1, 3)) * (E(mu, nu) * E(a, b) - F(1, 2) * (E(mu, a) * E(nu, b) + E(mu, b) * E(nu, a)));
    return q;
}

// 4D invariants of the section from its jet
(Fr R, Fr Ric2, Fr Riem2, Curv cv) BaseInvariants(int[] eta, Fr[,,,] q)
{
    var b = new MetricBundle(eta);
    var cv = Curv.Compute(b.SectionSeries(b.n, q), true);
    return (cv.Scalar, cv.RicSq, cv.Kretschmann, cv);
}

// ================================================================ C. the section
{
    var q = RandomQ(4, rng);
    int nv = 4 + mb.m;
    var section = mb.SectionSeries(nv, q);
    var gam = mb.Christoffel(section);
    var gPoint = mb.FibrePoint(nv, 4);
    var om = mb.Omega(gam, gPoint);
    // vertical derivative of the section: d_sigma(section) - omega_sigma(x, section(x)), through degree 1
    bool horizontal = true;
    for (int s = 0; s < 4; s++) for (int mu = 0; mu < 4; mu++) for (int nu = 0; nu < 4; nu++)
    {
        var d = section[mu, nu].Deriv(s);
        // omega evaluated on the section through degree 1: only the terms linear in x with g = eta
        for (int a = 0; a < 4; a++) horizontal &= d.C1[a].Equals(om[s][mu, nu].C1[a]);
        horizontal &= d.C0.IsZero && om[s][mu, nu].C0.IsZero;
    }
    Check("C1-section-is-horizontal", horizontal, "the vertical derivative D(section) = d(section) - omega(section) vanishes (jet check through first order for a random rational 2-jet); it is the identity nabla g = 0, so every first-derivative invariant of the pull-back built from the section's own connection is zero and the induced metric on the graph is the section metric itself");
    // curvature of the horizontal distribution on and off the section
    var (_, _, _, cv4) = BaseInvariants(etaL, q);
    bool flatOnSection = true, matchesRiemann = true, nonzeroOff = false;
    for (int s = 0; s < 4; s++) for (int t = 0; t < 4; t++) for (int mu = 0; mu < 4; mu++) for (int nu = 0; nu < 4; nu++)
    {
        var bracket = om[t][mu, nu].D1(s) - om[s][mu, nu].D1(t);
        flatOnSection &= bracket.IsZero;
        for (int a = 0; a < mb.m; a++)
        {
            var dBr = om[t][mu, nu].D2(s, 4 + a) - om[s][mu, nu].D2(t, 4 + a);
            // expected: (R_{st} . e_a)_{mu nu} = R^rho_{mu s t} e_{rho nu} + R^rho_{nu s t} e_{mu rho}
            var e = mb.BasisMatrix(a);
            var want = Fr.Zero;
            for (int rho = 0; rho < 4; rho++)
                want += (Fr)etaL[rho] * (cv4.Riem[rho, mu, s, t] * e[rho, nu] + cv4.Riem[rho, nu, s, t] * e[mu, rho]);
            matchesRiemann &= dBr.Equals(want);
            nonzeroOff |= !dBr.IsZero;
        }
    }
    Check("C2-horizontal-curvature-vanishes-on-section", flatOnSection && matchesRiemann && nonzeroOff,
        "vertical part of [E_s, E_t] at a fibre point g is the 4D Riemann tensor acting on g; it vanishes at g = section (the curvature annihilates its own metric) and is non-zero in every direction off the section (derivative = Riemann acting on Sym^2, checked against the 4D Riemann tensor computed from the same jet)");
    Predict("P3", horizontal && flatOnSection && matchesRiemann, "section horizontal; the antisymmetric (O'Neill A) tensor vanishes on the section");
}

// ================================================================ D/E. total space
Fr Cconst(int n, Fr lam)
{
    var c = lam / (F(1) - F(n) * lam);
    return F(n * (n - 1), 4) * (F(1, 2) - c) - F(n * (n - 1) * (n + 2), 8) - F(1, 2) * (F(n * (n + 1), 2) + c * F(n));
}

Fr[] gridLams = { F(0), F(1, 2), F(5, 18), F(1, 3), F(1), F(2), F(-1), F(3, 10), F(1, 8), F(7, 3), F(-1, 2), F(3, 4) };
Fr[] sampleL = { F(1), F(2), F(-1), F(1, 2), F(3), F(-2, 3), F(5, 2), F(-3) };
const int PerLam = 6;
var qs = Enumerable.Range(0, PerLam).Select(_ => RandomQ(4, rng)).ToArray();
var qInv = qs.Select(q => BaseInvariants(etaL, q)).ToArray();

var jobList = new List<TJob>();
foreach (var lam in gridLams)
    for (int k = 0; k < PerLam; k++)
        jobList.Add(new TJob($"grid", etaL, qs[k], lam, sampleL[k], true, true));
// fresh points for the closed forms
Fr[] freshLams = { F(2, 5), F(-3, 2), F(4, 7), F(9, 10), F(3), F(1, 6), F(7, 20), F(-2, 3) };
Fr[] freshL = { F(3, 2), F(-1, 2), F(4), F(1, 3), F(-5), F(2), F(-1), F(7, 2) };
for (int k = 0; k < freshLams.Length; k++) jobList.Add(new TJob("fresh", etaL, RandomQ(4, rng), freshLams[k], freshL[k], true, true));
// named examples
var named = new (string name, int[] eta, Fr[,,,] q)[]
{
    ("constant curvature K=2/3, (1,3)", etaL, BlockCurvatureQ(etaL, new[] { (new[] { 0, 1, 2, 3 }, F(2, 3)) })),
    ("constant curvature K=-5/4, (1,3)", etaL, BlockCurvatureQ(etaL, new[] { (new[] { 0, 1, 2, 3 }, F(-5, 4)) })),
    ("sphere-type K=3/2, (4,0)", etaE, BlockCurvatureQ(etaE, new[] { (new[] { 0, 1, 2, 3 }, F(3, 2)) })),
    ("product of two surfaces K1=2, K2=-1/3, (1,1)x(0,2)", etaL, BlockCurvatureQ(etaL, new[] { (new[] { 0, 1 }, F(2)), (new[] { 2, 3 }, F(-1, 3)) })),
    ("product: 3D constant curvature K=1/2 times a line", etaL, BlockCurvatureQ(etaL, new[] { (new[] { 1, 2, 3 }, F(1, 2)) })),
};
foreach (var nm in named)
    foreach (var (lam, L) in new[] { (F(1, 2), F(1)), (F(0), F(3, 2)) })
        jobList.Add(new TJob("named:" + nm.name, nm.eta, nm.q, lam, L, true, true));
// Euclidean generic, frozen-horizontal variant, other dimensions
jobList.Add(new TJob("euclid", etaE, RandomQ(4, rng), F(1, 2), F(2), true, true));
jobList.Add(new TJob("euclid", etaE, RandomQ(4, rng), F(0), F(-1, 3), true, true));
foreach (var (lam, L) in new[] { (F(0), F(1)), (F(1, 2), F(2)), (F(5, 18), F(-1, 2)), (F(3), F(3, 4)) })
    jobList.Add(new TJob("frozen", etaL, RandomQ(4, rng), lam, L, false, false));
foreach (var eta in new[] { new[] { 1, 1 }, new[] { 1, -1 }, new[] { 1, 1, 1 }, new[] { 1, -1, -1 } })
    foreach (var (lam, L) in new[] { (F(0), F(1)), (F(3, 4), F(-2)), (F(-2, 5), F(1, 3)) })
        jobList.Add(new TJob("dim" + eta.Length, eta, RandomQ(eta.Length, rng), lam, L, true, false));

var jobRes = new TRes[jobList.Count];
Parallel.For(0, jobList.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
{
    var j = jobList[i];
    var b = new MetricBundle(j.Eta);
    int n = b.n;
    var cv = Curv.Compute(b.TotalMetricSeries(j.Q, j.Lam, j.L, j.Taut), j.Quad);
    bool blockDiag = true;
    for (int s = 0; s < n; s++) for (int a = n; a < cv.N; a++) blockDiag &= cv.G0[s, a].IsZero;
    var hh = cv.BlockSum(x => x < n, x => x < n);
    var vv = cv.BlockSum(x => x >= n, x => x >= n);
    var mix = cv.BlockSum(x => x < n, x => x >= n);
    var bi = BaseInvariants(j.Eta, j.Q);
    jobRes[i] = new TRes(cv.Scalar, hh, vv, mix, cv.RicSq, j.Quad ? cv.Kretschmann : Fr.Zero, bi.R, bi.Ric2, bi.Riem2, blockDiag);
});
Console.WriteLine($"total-space curvature jobs done: {jobList.Count}, {sw.Elapsed.TotalSeconds:F1}s");

// named-example sanity of the base jets
{
    bool ok = true;
    var i1 = BaseInvariants(etaL, named[0].q); ok &= i1.R.Equals(F(12) * F(2, 3)) && i1.Riem2.Equals(F(24) * F(4, 9)) && i1.Ric2.Equals(F(36) * F(4, 9));
    var i3 = BaseInvariants(etaE, named[2].q); ok &= i3.R.Equals(F(18)) && i3.Riem2.Equals(F(54));
    var i4 = BaseInvariants(etaL, named[3].q); ok &= i4.R.Equals(F(2) * (F(2) - F(1, 3))) && i4.Riem2.Equals(F(4) * (F(4) + F(1, 9))) && i4.Ric2.Equals(F(2) * (F(4) + F(1, 9)));
    var i5 = BaseInvariants(etaL, named[4].q); ok &= i5.R.Equals(F(3)) && i5.Riem2.Equals(F(3)) && i5.Ric2.Equals(F(3));
    Check("D0-named-base-examples", ok, "the constant-curvature, sphere-type and product jets have the intended exact 4D invariants (R = 12K, Riem^2 = 24K^2, Ric^2 = 36K^2; products accordingly)");
}

// D1: scalar curvature formula
var scalarRows = new List<Dictionary<string, object?>>();
{
    bool all = true, pieces = true, frozen = true, dims = true, blockDiag = true;
    int count = 0, frozenCount = 0, dimCount = 0;
    for (int i = 0; i < jobList.Count; i++)
    {
        var j = jobList[i]; var r = jobRes[i];
        int n = j.Eta.Length;
        var c = j.Lam / (F(1) - F(n) * j.Lam);
        blockDiag &= r.BlockDiag;
        Fr want;
        bool pc;
        if (j.Taut)
        {
            want = r.RX + Cconst(n, j.Lam) / j.L;
            pc = r.HH.Equals(r.RX + F(n * (n - 1), 4) * (F(1, 2) - c) / j.L)
                 && r.VV.Equals(FibreScalarExpected(n) / j.L)
                 && r.Mix.Equals(-(F(n * (n + 1), 2) + c * F(n)) / (F(4) * j.L));
        }
        else
        {
            want = r.RX + FibreScalarExpected(n) / j.L;
            pc = r.HH.Equals(r.RX) && r.VV.Equals(FibreScalarExpected(n) / j.L) && r.Mix.IsZero;
        }
        bool ok = r.Scalar.Equals(want) && r.Scalar.Equals(r.HH + r.VV + F(2) * r.Mix);
        if (j.Tag == "frozen") { frozen &= ok && pc; frozenCount++; }
        else if (j.Tag.StartsWith("dim")) { dims &= ok && pc; dimCount++; }
        else { all &= ok; pieces &= pc; count++; }
        if (!j.Tag.Equals("grid") || j.Lam.Equals(F(1, 2)))
            scalarRows.Add(new() { ["sample"] = j.Tag, ["signature"] = string.Join(",", j.Eta), ["lambda"] = j.Lam.ToString(), ["l2"] = j.L.ToString(), ["tautologicalHorizontalMetric"] = j.Taut,
                ["baseScalar"] = r.RX.ToString(), ["totalScalarOnSection"] = r.Scalar.ToString(), ["formula"] = want.ToString(), ["matches"] = ok && pc });
    }
    Check("D1-scalar-curvature-on-section", all && blockDiag, $"R_Y|section = R_X + C(lambda)/L with C = -(25-90 lambda)/(2(1-4 lambda)), NO term quadratic in the 4D curvature: exact at {count} points (random rational 2-jets of a (1,3) section, 20 values of lambda, positive and negative L, the named constant-curvature / sphere-type / product examples, and positive-definite base points)");
    Check("D2-scalar-curvature-pieces", pieces, "block decomposition: horizontal-horizontal = R_X + 3(1/2 - c)/L, vertical-vertical = -9/L (fibres totally geodesic), mixed (counted once) = -(10 + 4c)/(4L), c = lambda/(1-4 lambda)");
    Check("D3-frozen-horizontal-variant", frozen, $"variant with the horizontal metric frozen to the section metric (a Riemannian submersion): R_Y|section = R_X - 9/L, mixed part zero, lambda-independent ({frozenCount} points)");
    Check("D4-other-dimensions", dims, $"same closed formula for n = 2 and n = 3 (both signatures), C(n,lambda) = n(n-1)/4 (1/2 - c) - n(n-1)(n+2)/8 - (n(n+1)/2 + c n)/2, c = lambda/(1 - n lambda) ({dimCount} points)");
    Predict("P4", all && pieces && dims, "a = 1, b1 = b2 = b3 = 0, C = -(25 - 90 lambda)/(2(1 - 4 lambda)) with the three predicted pieces");
    Predict("P5", frozen, "frozen-horizontal variant: R_X - 9/L");
}

// E: quadratic 14D invariants restricted to the section
var quadTable = new List<Dictionary<string, object?>>();
var closedForms = new Dictionary<string, string>();
var coeffByLam = new Dictionary<(string inv, Fr lam), Fr[]>();
var ratFits = new Dictionary<(string inv, int coeff), RatFn?>();
string[] coeffNames = { "alpha (1/L^2)", "beta (R_X/L)", "b1 (Riem^2)", "b2 (Ric^2)", "b3 (R^2)" };
{
    bool fitOk = true, holdOut = true;
    foreach (var inv in new[] { "RicY2", "RiemY2" })
    {
        foreach (var lam in gridLams)
        {
            var idx = Enumerable.Range(0, jobList.Count).Where(i => jobList[i].Tag == "grid" && jobList[i].Lam.Equals(lam)).ToList();
            Fr[] Row(int i) { var r = jobRes[i]; var L = jobList[i].L; return new[] { F(1) / (L * L), r.RX / L, r.Riem2X, r.Ric2X, r.RX * r.RX }; }
            Fr Val(int i) => inv == "RicY2" ? jobRes[i].RicSq : jobRes[i].Kr;
            var sol = Solve(idx.Take(5).Select(Row).ToArray(), idx.Take(5).Select(Val).ToArray());
            if (sol == null) { fitOk = false; continue; }
            coeffByLam[(inv, lam)] = sol;
            foreach (int i in idx.Skip(5)) holdOut &= Dot(Row(i), sol).Equals(Val(i));
        }
        for (int c = 0; c < 5; c++)
        {
            var pts = gridLams.Where(l => coeffByLam.ContainsKey((inv, l))).Select(l => (l, coeffByLam[(inv, l)][c])).ToList();
            var fit = RatFn.Fit(pts, quarter);
            ratFits[(inv, c)] = fit;
            closedForms[$"{inv}:{coeffNames[c]}"] = fit?.ToString() ?? "NOT FOUND";
        }
    }
    Check("E1-quadratic-invariants-structure", fitOk && holdOut, "|Ric_Y|^2 and |Riem_Y|^2 on the section are each alpha/L^2 + beta R_X/L + b1 Riem^2 + b2 Ric^2 + b3 R^2 (no cubic or higher term): solved from 5 random jets per lambda and exact on the held-out jet, at 12 values of lambda");
    bool allFound = ratFits.Values.All(f => f != null);
    Check("E2-closed-forms-in-lambda", allFound, "each of the 10 coefficients is a rational function of lambda with denominator a power of (1-4 lambda), fitted on part of the lambda grid and exact on at least 5 further grid values: " + string.Join("; ", closedForms.Select(kv => kv.Key + " = " + kv.Value)));
    // fresh and named verification of the complete closed formulas (and of R_Y^2 trivially)
    bool freshOk = allFound; int freshCount = 0;
    if (allFound)
        for (int i = 0; i < jobList.Count; i++)
        {
            var j = jobList[i];
            if (!(j.Tag == "fresh" || j.Tag.StartsWith("named") || j.Tag == "euclid")) continue;
            var r = jobRes[i];
            Fr[] row = { F(1) / (j.L * j.L), r.RX / j.L, r.Riem2X, r.Ric2X, r.RX * r.RX };
            foreach (var inv in new[] { "RicY2", "RiemY2" })
            {
                var co = Enumerable.Range(0, 5).Select(c => ratFits[(inv, c)]!.Eval(j.Lam)).ToArray();
                freshOk &= Dot(row, co).Equals(inv == "RicY2" ? r.RicSq : r.Kr);
            }
            freshCount++;
        }
    Check("E3-closed-forms-fresh-points", freshOk, $"the complete closed formulas reproduce |Ric_Y|^2 and |Riem_Y|^2 exactly at {freshCount} further points (8 fresh random (lambda, jet, L), the named examples, positive-definite base points)");
    Predict("P7-structure", fitOk && holdOut, "quadratic invariants restricted to the section are quadratic polynomials in the 4D curvature with pure-number coefficients");
}

// decomposition and the mass-squared ratio
Dictionary<string, object?> Decompose(string action, Fr lam, Fr alpha, Fr beta, Fr b1, Fr b2, Fr b3)
{
    var aW = F(2) * b1 + b2 / F(2);
    var gb = -b1 - b2 / F(2);
    var bR = (b1 + b2) / F(3) + b3;
    string ratio = aW.IsZero ? (bR.IsZero ? "undefined (no quadratic terms)" : "undefined (no Weyl^2 term)") : (-(F(3) * bR) / aW).ToString();
    return new()
    {
        ["action"] = action, ["lambda"] = lam.ToString(), ["constantTimesL2"] = alpha.ToString(), ["linearCoefficientTimesL"] = beta.ToString(),
        ["b1Riem2"] = b1.ToString(), ["b2Ric2"] = b2.ToString(), ["b3R2"] = b3.ToString(),
        ["weylSquaredCoefficient"] = aW.ToString(), ["gaussBonnetTypeCoefficient"] = gb.ToString(), ["rSquaredCoefficient"] = bR.ToString(),
        ["weylSquaredSign"] = aW.Sign, ["rSquaredSign"] = bR.Sign, ["linearCoefficientSign"] = beta.Sign,
        ["massSquaredRatioSpin2OverScalar"] = ratio,
        ["scaleFreeConstantTimesWeylOverLinearSquared"] = beta.IsZero ? "undefined (linear coefficient zero)" : (alpha * aW / (beta * beta)).ToString(),
        ["scaleFreeConstantTimesRSquaredOverLinearSquared"] = beta.IsZero ? "undefined (linear coefficient zero)" : (alpha * bR / (beta * beta)).ToString(),
    };
}
Fr[] distinguished = { F(0), F(5, 18), F(1, 3), F(1, 2), F(1) };
foreach (var lam in distinguished)
{
    var C = Cconst(4, lam);
    quadTable.Add(Decompose("R_Y (scalar curvature; coefficients are C/L, 1, then L*b)", lam, C, F(1), F(0), F(0), F(0)));
    quadTable.Add(Decompose("R_Y^2", lam, C * C, F(2) * C, F(0), F(0), F(1)));
    foreach (var inv in new[] { "RicY2", "RiemY2" })
        if (coeffByLam.TryGetValue((inv, lam), out var co))
            quadTable.Add(Decompose(inv == "RicY2" ? "|Ric_Y|^2" : "|Riem_Y|^2", lam, co[0], co[1], co[2], co[3], co[4]));
}

// sign analysis over the (6,4) range lambda > 1/4, exact via Sturm sequences on the numerators
var signTable = new List<Dictionary<string, object?>>();
foreach (var inv in new[] { "RicY2", "RiemY2" })
{
    if (!Enumerable.Range(0, 5).All(c => ratFits[(inv, c)] != null)) continue;
    var b1 = ratFits[(inv, 2)]!; var b2 = ratFits[(inv, 3)]!; var b3 = ratFits[(inv, 4)]!;
    var entries = new (string name, RatFn f)[]
    {
        ("constant alpha", ratFits[(inv, 0)]!), ("linear beta", ratFits[(inv, 1)]!),
        ("Weyl^2 coefficient 2 b1 + b2/2", RatFn.Lin(quarter, (F(2), b1), (F(1, 2), b2))),
        ("Gauss-Bonnet-type coefficient -b1 - b2/2", RatFn.Lin(quarter, (F(-1), b1), (F(-1, 2), b2))),
        ("R^2 coefficient (b1+b2)/3 + b3", RatFn.Lin(quarter, (F(1, 3), b1), (F(1, 3), b2), (F(1), b3))),
    };
    foreach (var (name, f) in entries)
    {
        int roots = f.IsZeroFn ? -1 : Sturm.CountRootsAbove(f.Num, quarter);
        var rr = f.IsZeroFn ? new List<Fr>() : Sturm.RationalRoots(f.Num).Where(x => (x - quarter).Sign > 0).ToList();
        signTable.Add(new()
        {
            ["invariant"] = inv == "RicY2" ? "|Ric_Y|^2" : "|Riem_Y|^2", ["quantity"] = name, ["closedForm"] = f.ToString(),
            ["identicallyZero"] = f.IsZeroFn,
            ["distinctRealRootsForLambdaAboveQuarter"] = roots, ["rationalRootsAboveQuarter"] = rr.Select(x => x.ToString()).ToList(),
            ["signJustAboveQuarter"] = f.IsZeroFn ? 0 : f.Eval(quarter + F(1, 1000000)).Sign, ["signAtLargeLambda"] = f.IsZeroFn ? 0 : f.Eval(F(1000000)).Sign,
            ["valueAtHalf"] = f.Eval(F(1, 2)).ToString(),
        });
    }
}

// ================================================================ F. controls of the curvature engine
{
    bool ok = true; var details = new List<string>();
    foreach (var (K, B) in new[] { (F(0), F(1)), (F(4), F(2)), (F(-3, 2), F(5, 3)), (F(7, 5), F(0)) })
    {
        var g = new Ser[3, 3];
        var f = Ser.Const(3, F(1));
        f.AddMonomial2(0, 0, -K / F(2)); f.AddMonomial2(1, 1, -K / F(2));
        var b2 = B * B / F(4);
        var gxx = new Ser(3); gxx.AddMonomial2(1, 1, b2);
        var gyy = new Ser(3); gyy.AddMonomial2(0, 0, b2);
        var gxy = new Ser(3); gxy.AddMonomial2(0, 1, -b2);
        g[0, 0] = f + gxx; g[1, 1] = f + gyy; g[0, 1] = gxy; g[1, 0] = gxy;
        g[0, 2] = (-B / F(2)) * Ser.Var(3, 1); g[2, 0] = g[0, 2];
        g[1, 2] = (B / F(2)) * Ser.Var(3, 0); g[2, 1] = g[1, 2];
        g[2, 2] = Ser.Const(3, F(1));
        var cv = Curv.Compute(g, true);
        var kh = cv.Riem[0, 1, 0, 1]; var km1 = cv.Riem[0, 2, 0, 2]; var km2 = cv.Riem[1, 2, 1, 2];
        bool one = cv.Scalar.Equals(F(2) * K - B * B / F(2)) && kh.Equals(K - F(3, 4) * B * B) && km1.Equals(B * B / F(4)) && km2.Equals(B * B / F(4));
        ok &= one;
        details.Add($"K={K},B={B}: R={cv.Scalar}, K_hor={kh}, K_mixed={km1}");
        if (K.Equals(F(4)) && B.Equals(F(2))) ok &= cv.Scalar.Equals(F(6)) && cv.Kretschmann.Equals(F(12)) && kh.Equals(F(1));
    }
    Check("F1-control-circle-bundle-submersion-formulas", ok, "circle bundle with constant field strength B over a surface of curvature K: R = 2K - B^2/2, horizontal sectional K - 3B^2/4, mixed B^2/4 (Riemannian-submersion formulas); K=4, B=2 gives the unit three-sphere (all sectional curvatures 1, R = 6, |Riem|^2 = 12): " + string.Join("; ", details));
    Predict("P8", ok, "circle-bundle / Hopf control values");
}

// ================================================================ rigid outputs and scaling
var cHalf = Cconst(4, F(1, 2));
var cZero = Cconst(4, F(0));
var cRoot = Cconst(4, F(5, 18));
Check("G1-constant-values", cZero.Equals(F(-25, 2)) && cHalf.Equals(F(-10)) && cRoot.IsZero && Cconst(4, F(1, 3)).Equals(F(-15, 2)) && Cconst(4, F(1)).Equals(F(-65, 6)),
    $"C(0) = {cZero}, C(5/18) = {cRoot}, C(1/3) = {Cconst(4, F(1, 3))}, C(1/2) = {cHalf}, C(1) = {Cconst(4, F(1))}; C > 0 exactly for 1/4 < lambda < 5/18, C < 0 for lambda > 5/18 (limit -45/4) and for lambda < 1/4");
{
    // sign pattern of C on the (6,4) range by exact evaluation on a grid plus the closed form
    bool pattern = true;
    for (int k = 1; k <= 400; k++)
    {
        var lam = quarter + F(k, 400) * F(k, 40);
        var v = Cconst(4, lam);
        int want = (lam - F(5, 18)).Sign < 0 ? 1 : (lam - F(5, 18)).Sign == 0 ? 0 : -1;
        pattern &= v.Sign == want;
    }
    Check("G2-constant-sign-pattern", pattern, "sign of C(lambda) on 400 rational points of (1/4, 41/4]: positive below 5/18, negative above (C is a Moebius function of lambda with single zero 5/18 and pole 1/4, so this is the full pattern)");
}
Predict("P6", jobRes.Length > 0 && checks.First(c => c.Id == "D1-scalar-curvature-on-section").Passed, "scalar-curvature choice: no quadratic terms, so no b1:b2:b3, no Weyl^2 / R^2 sign, no extra excitation and no mass-squared ratio; the only pure number is C(lambda)");
{
    bool p7b = coeffByLam.TryGetValue(("RiemY2", F(1, 2)), out var co) && (co[2] - F(1)).Sign >= 0 && !(F(2) * co[2] + co[3] / F(2)).IsZero;
    Predict("P7-kretschmann-b1-at-least-1-and-weyl-nonzero", p7b, coeffByLam.TryGetValue(("RiemY2", F(1, 2)), out var co2) ? $"lambda=1/2: b1 = {co2[2]}, Weyl^2 coefficient = {F(2) * co2[2] + co2[3] / F(2)}" : "not computed");
    bool deg2 = ratFits.Values.All(f => f != null && f.K <= 2 && f.Num.Length - 1 <= f.K + 0) ;
    Predict("P7-guess-degree-at-most-2-in-c", deg2, "closed forms: " + string.Join("; ", closedForms.Select(kv => kv.Key + " = " + kv.Value)));
}

// ================================================================ verdict and output
bool completed = checks.All(c => c.Passed);
string terminalStatus = completed
    ? "soldered-branch-induced-gravity-audit-completed-scalar-curvature-restriction-has-no-quadratic-terms"
    : "soldered-branch-induced-gravity-audit-review-required";

Console.WriteLine();
Console.WriteLine("action restricted to the section | lambda | const*L^2 | linear*L | b1 | b2 | b3 | Weyl^2 | GB-type | R^2 | m2^2/m0^2 | const*Weyl/lin^2 | const*R2/lin^2");
foreach (var r in quadTable)
    Console.WriteLine($"{r["action"]} | {r["lambda"]} | {r["constantTimesL2"]} | {r["linearCoefficientTimesL"]} | {r["b1Riem2"]} | {r["b2Ric2"]} | {r["b3R2"]} | {r["weylSquaredCoefficient"]} | {r["gaussBonnetTypeCoefficient"]} | {r["rSquaredCoefficient"]} | {r["massSquaredRatioSpin2OverScalar"]} | {r["scaleFreeConstantTimesWeylOverLinearSquared"]} | {r["scaleFreeConstantTimesRSquaredOverLinearSquared"]}");
Console.WriteLine();
foreach (var r in signTable)
    Console.WriteLine($"{r["invariant"]} {r["quantity"]}: {r["closedForm"]}; roots above 1/4: {r["distinctRealRootsForLambdaAboveQuarter"]} (rational: {string.Join(",", (List<string>)r["rationalRootsAboveQuarter"]!)}); sign just above 1/4: {r["signJustAboveQuarter"]}, at large lambda: {r["signAtLargeLambda"]}");
Console.WriteLine();

var unfixedChoices = new[]
{
    "lambda: the draft fixes only the sign of the trace direction (equivalently lambda > 1/4), not its value",
    "the overall sign of the fibre metric ((6,4) versus (4,6)) and of the horizontal part ((7,7) versus (5,9) total): stated in the draft as not forced",
    "the relative length scale L between horizontal and vertical parts: G_lambda is scale-free, so a dimensionful constant is needed and the draft gives none",
    "the horizontal metric: tautological (the fibre point's own metric, draft eq. 3.7) versus frozen to the section metric",
    "the horizontal distribution away from the section: here the Levi-Civita connection of the section is used on the whole fibre (draft: 'when a metric is chosen ... via the Levi-Civita connection'); the draft does not say what is used off the section",
    "the 14-dimensional Lagrangian: scalar curvature is NOT the draft's Lagrangian (its second-order operator was found undetermined in phase632); any mixture of R_Y, R_Y^2, |Ric_Y|^2, |Riem_Y|^2 adds free relative coefficients",
    "restriction of the Lagrangian to the section followed by variation of the section is itself a choice: it is not the 14-dimensional field equation evaluated on the section",
};

var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
var checkObjs = checks.Select(c => new Dictionary<string, object?> { ["checkId"] = c.Id, ["passed"] = c.Passed, ["detail"] = c.Detail }).ToList();
var predObjs = predictions.Select(p => new Dictionary<string, object?> { ["predictionId"] = p.Id, ["held"] = p.Held, ["observed"] = p.Observed }).ToList();
var headline = new Dictionary<string, object?>
{
    ["fibreSignature"] = "(7,3) for lambda < 1/4; degenerate at 1/4; (6,4) for lambda > 1/4; traceless part (6,3), trace norm 4(1-4 lambda)",
    ["draftFixesLambda"] = "no: only the trace sign (lambda > 1/4 in this parametrisation); literal Frobenius lambda = 0 gives the discarded (7,3)",
    ["fibreScalarCurvature"] = "-9 for every lambda != 1/4 (n = 4), any signature",
    ["fibreRicci"] = "-(tr(XY) - (1/4) trX trY): traceless form only, zero on the trace direction",
    ["scalarCurvatureOnSection"] = "R_Y = R_X + C(lambda)/L, C = -(25 - 90 lambda)/(2(1 - 4 lambda))",
    ["a"] = "1",
    ["b1"] = "0", ["b2"] = "0", ["b3"] = "0",
    ["ratioB1B2B3"] = "undefined (all three vanish identically on the section)",
    ["massSquaredRatioForScalarCurvatureChoice"] = "undefined (no quadratic terms, no extra excitation at this order)",
    ["scaleFreeCombination"] = "none for the scalar-curvature choice: under g -> c g the constant term is invariant, R_X scales as 1/c, and there is no quadratic term; L is free, so only C(lambda) = (constant term) * L is a pure number. For the quadratic 14D invariants the L-independent combination (constant)*(quadratic coefficient)/(linear coefficient)^2 exists and is tabulated; it depends on lambda and on the choice of invariant",
    ["kretschmannMultiplier"] = "|Riem_Y|^2 restricted to the section contains exactly 19 Riem_X^2 = (1 + 3(n+2)) Riem_X^2 for n = 4, independent of lambda; |Ric_Y|^2 contains exactly 1 Ric_X^2; R_Y^2 contains exactly 1 R_X^2",
    ["massSquaredRatiosForQuadraticChoices"] = "-2 for |Ric_Y|^2 alone, -1/2 for |Riem_Y|^2 alone, undefined for R_Y^2 alone: these equal the values of the plain 4D invariants Ric^2 and Riem^2 and are not specific to the bundle; a negative ratio means exactly one of the two extra excitations has negative mass-squared at formal quadratic order",
    ["constantVanishesAt"] = "lambda = 5/18 (inside the (6,4) range)",
};
var result = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["scope"] = "exploration of the soldered branch of the draft under explicitly listed choices; properties of the construction at the stated order only; not the author's theory, not a prediction, never compared with observation",
    ["checks"] = checkObjs,
    ["checksPassed"] = checks.Count(c => c.Passed),
    ["checksTotal"] = checks.Count,
    ["predictions"] = predObjs,
    ["predictionsHeld"] = predictions.Count(p => p.Held),
    ["predictionsTotal"] = predictions.Count,
    ["headline"] = headline,
    ["signatureTable"] = sigTable,
    ["fibreCurvatureTable"] = fibreTable,
    ["scalarCurvatureSamples"] = scalarRows,
    ["quadraticInvariantClosedForms"] = closedForms,
    ["restrictedActionTable"] = quadTable,
    ["signTableOverSixFourRange"] = signTable,
    ["unfixedChoices"] = unfixedChoices,
    ["unfixedChoiceCount"] = unfixedChoices.Length,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["elapsedSeconds"] = sw.Elapsed.TotalSeconds,
};
File.WriteAllText(Path.Combine(outputDir, "soldered_branch_induced_gravity_ratio_audit.json"), JsonSerializer.Serialize(result, options));
var summary = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["checksPassed"] = checks.Count(c => c.Passed),
    ["checksTotal"] = checks.Count,
    ["checks"] = checkObjs,
    ["predictionsHeld"] = predictions.Count(p => p.Held),
    ["predictionsTotal"] = predictions.Count,
    ["headline"] = headline,
    ["restrictedActionTable"] = quadTable,
    ["unfixedChoiceCount"] = unfixedChoices.Length,
    ["promotedPhysicalMassClaimCount"] = 0,
};
File.WriteAllText(Path.Combine(outputDir, "soldered_branch_induced_gravity_ratio_audit_summary.json"), JsonSerializer.Serialize(summary, options));

Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => c.Passed)}/{checks.Count}");
Console.WriteLine($"predictions held: {predictions.Count(p => p.Held)}/{predictions.Count}");
Console.WriteLine($"promotedPhysicalMassClaimCount: 0; elapsed {sw.Elapsed.TotalSeconds:F1}s");
return 0;

// ---------------------------------------------------------------- helpers
static Fr Abs(Fr x) => x.Sign < 0 ? -x : x;
static string Approx(Fr x) => ((double)x.N / (double)x.D).ToString("G6", System.Globalization.CultureInfo.InvariantCulture);
static Fr Dot(Fr[] a, Fr[] b) { var s = Fr.Zero; for (int i = 0; i < a.Length; i++) s += a[i] * b[i]; return s; }

static Fr? Sectional(MetricBundle b, Fr lam, Fr[,] x, Fr[,] y)
{
    Fr G(Fr[,] u, Fr[,] v) => Mx.Tr(Mx.Mul(u, v)) - lam * Mx.Tr(u) * Mx.Tr(v);
    var q = G(x, x) * G(y, y) - G(x, y) * G(x, y);
    if (q.IsZero) return null;
    var c = Mx.Comm(x, y);
    return Fr.Of(1, 4) * Mx.Tr(Mx.Mul(c, c)) / q;
}

static Fr[]? Solve(Fr[][] rows, Fr[] rhs)
{
    int n = rhs.Length;
    var a = new Fr[n, n + 1];
    for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) a[i, j] = rows[i][j]; a[i, n] = rhs[i]; }
    for (int c = 0; c < n; c++)
    {
        int p = -1;
        for (int r = c; r < n; r++) if (!a[r, c].IsZero) { p = r; break; }
        if (p < 0) return null;
        if (p != c) for (int j = 0; j <= n; j++) (a[p, j], a[c, j]) = (a[c, j], a[p, j]);
        var d = a[c, c];
        for (int j = 0; j <= n; j++) a[c, j] = a[c, j] / d;
        for (int r = 0; r < n; r++)
        {
            if (r == c || a[r, c].IsZero) continue;
            var f = a[r, c];
            for (int j = 0; j <= n; j++) a[r, j] -= f * a[c, j];
        }
    }
    return Enumerable.Range(0, n).Select(i => a[i, n]).ToArray();
}

static string FindStudyDir()
{
    const string name = "phase652_soldered_branch_induced_gravity_ratio_audit_001";
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir != null)
    {
        var candidate = Path.Combine(dir.FullName, "studies", name);
        if (Directory.Exists(candidate)) return candidate;
        if (dir.Name == name) return dir.FullName;
        dir = dir.Parent;
    }
    throw new DirectoryNotFoundException(name);
}

record TJob(string Tag, int[] Eta, Fr[,,,] Q, Fr Lam, Fr L, bool Taut, bool Quad);
record TRes(Fr Scalar, Fr HH, Fr VV, Fr Mix, Fr RicSq, Fr Kr, Fr RX, Fr Ric2X, Fr Riem2X, bool BlockDiag);

/// <summary>Rational function Num(lambda) / (1 - 4 lambda)^K with exact coefficients.</summary>
sealed class RatFn
{
    public Fr[] Num = Array.Empty<Fr>();
    public int K;
    public Fr Pole;
    public bool IsZeroFn => Num.All(c => c.IsZero);

    public Fr Eval(Fr x)
    {
        var s = Fr.Zero;
        for (int i = Num.Length - 1; i >= 0; i--) s = s * x + Num[i];
        var d = Fr.One - x / Pole;
        for (int i = 0; i < K; i++) s = s / d;
        return s;
    }

    public override string ToString()
    {
        var terms = new List<string>();
        for (int i = 0; i < Num.Length; i++)
            if (!Num[i].IsZero) terms.Add(i == 0 ? $"{Num[i]}" : i == 1 ? $"({Num[i]}) lambda" : $"({Num[i]}) lambda^{i}");
        string num = terms.Count == 0 ? "0" : string.Join(" + ", terms);
        return K == 0 ? num : $"[{num}] / (1 - 4 lambda)^{K}";
    }

    /// <summary>Smallest (K + degree) form reproducing all points, fitted on the first degree+1 points and exact on at least 5 others.</summary>
    public static RatFn? Fit(List<(Fr x, Fr v)> pts, Fr pole)
    {
        for (int total = 0; total <= 8; total++)
            for (int k = 0; k <= Math.Min(total, 4); k++)
            {
                int deg = total - k;
                if (pts.Count - (deg + 1) < 5) continue;
                Fr Scale(Fr x) { var d = Fr.One - x / pole; var s = Fr.One; for (int i = 0; i < k; i++) s *= d; return s; }
                var rows = new Fr[deg + 1][];
                var rhs = new Fr[deg + 1];
                for (int i = 0; i <= deg; i++)
                {
                    rows[i] = new Fr[deg + 1];
                    var p = Fr.One;
                    for (int j = 0; j <= deg; j++) { rows[i][j] = p; p *= pts[i].x; }
                    rhs[i] = pts[i].v * Scale(pts[i].x);
                }
                var sol = SolveLocal(rows, rhs);
                if (sol == null) continue;
                var f = new RatFn { Num = sol, K = k, Pole = pole };
                if (pts.All(p => f.Eval(p.x).Equals(p.v))) return f;
            }
        return null;
    }

    public static RatFn Lin(Fr pole, params (Fr c, RatFn f)[] terms)
    {
        int k = terms.Max(t => t.f.K);
        // bring all to the common power: multiply numerator by (1 - 4 lambda)^(k - K)
        Fr[] acc = { Fr.Zero };
        foreach (var (c, f) in terms)
        {
            var num = f.Num.Select(x => c * x).ToArray();
            for (int i = f.K; i < k; i++) num = PolyMul(num, new[] { Fr.One, -Fr.One / pole });
            acc = PolyAdd(acc, num);
        }
        int len = acc.Length;
        while (len > 1 && acc[len - 1].IsZero) len--;
        return new RatFn { Num = acc.Take(len).ToArray(), K = k, Pole = pole };
    }

    static Fr[] PolyMul(Fr[] a, Fr[] b)
    {
        var r = new Fr[a.Length + b.Length - 1];
        Array.Fill(r, Fr.Zero);
        for (int i = 0; i < a.Length; i++) for (int j = 0; j < b.Length; j++) r[i + j] += a[i] * b[j];
        return r;
    }

    static Fr[] PolyAdd(Fr[] a, Fr[] b)
    {
        var r = new Fr[Math.Max(a.Length, b.Length)];
        for (int i = 0; i < r.Length; i++) r[i] = (i < a.Length ? a[i] : Fr.Zero) + (i < b.Length ? b[i] : Fr.Zero);
        return r;
    }

    static Fr[]? SolveLocal(Fr[][] rows, Fr[] rhs)
    {
        int n = rhs.Length;
        var a = new Fr[n, n + 1];
        for (int i = 0; i < n; i++) { for (int j = 0; j < n; j++) a[i, j] = rows[i][j]; a[i, n] = rhs[i]; }
        for (int c = 0; c < n; c++)
        {
            int p = -1;
            for (int r = c; r < n; r++) if (!a[r, c].IsZero) { p = r; break; }
            if (p < 0) return null;
            if (p != c) for (int j = 0; j <= n; j++) (a[p, j], a[c, j]) = (a[c, j], a[p, j]);
            var d = a[c, c];
            for (int j = 0; j <= n; j++) a[c, j] = a[c, j] / d;
            for (int r = 0; r < n; r++)
            {
                if (r == c || a[r, c].IsZero) continue;
                var f = a[r, c];
                for (int j = 0; j <= n; j++) a[r, j] -= f * a[c, j];
            }
        }
        return Enumerable.Range(0, n).Select(i => a[i, n]).ToArray();
    }
}

/// <summary>Exact real-root counting for rational polynomials (coefficients low to high).</summary>
static class Sturm
{
    static Fr[] Trim(Fr[] p)
    {
        int len = p.Length;
        while (len > 1 && p[len - 1].IsZero) len--;
        return p.Take(len).ToArray();
    }

    static Fr[] Rem(Fr[] a, Fr[] b)
    {
        a = (Fr[])a.Clone();
        int db = b.Length - 1;
        for (int i = a.Length - 1; i >= db; i--)
        {
            var f = a[i] / b[db];
            if (f.IsZero) continue;
            for (int j = 0; j <= db; j++) a[i - db + j] -= f * b[j];
        }
        return Trim(a.Take(Math.Max(db, 1)).ToArray());
    }

    static Fr Eval(Fr[] p, Fr x)
    {
        var s = Fr.Zero;
        for (int i = p.Length - 1; i >= 0; i--) s = s * x + p[i];
        return s;
    }

    /// <summary>Number of distinct real roots in (a, +infinity).</summary>
    public static int CountRootsAbove(Fr[] poly, Fr a)
    {
        var p0 = Trim(poly);
        if (p0.Length == 1) return 0;
        var seq = new List<Fr[]> { p0 };
        var d = new Fr[p0.Length - 1];
        for (int i = 1; i < p0.Length; i++) d[i - 1] = (Fr)i * p0[i];
        seq.Add(Trim(d));
        while (true)
        {
            var last = seq[^1];
            if (last.Length == 1) break;
            var r = Rem(seq[^2], last);
            if (r.All(c => c.IsZero)) break;
            seq.Add(r.Select(c => -c).ToArray());
        }
        // if p0 vanishes at a, divide out is not needed for counting in the open interval when using the gcd-free count below
        int Var(Func<Fr[], int> sign)
        {
            int v = 0, prev = 0;
            foreach (var p in seq)
            {
                int s = sign(p);
                if (s == 0) continue;
                if (prev != 0 && s != prev) v++;
                prev = s;
            }
            return v;
        }
        int atA = Var(p => Eval(p, a).Sign);
        int atInf = Var(p => p[^1].Sign);
        return atA - atInf;
    }

    public static List<Fr> RationalRoots(Fr[] poly)
    {
        var p = Trim(poly);
        var roots = new List<Fr>();
        if (p.Length == 1) return roots;
        // clear denominators
        System.Numerics.BigInteger lcm = 1;
        foreach (var c in p) lcm = lcm / System.Numerics.BigInteger.GreatestCommonDivisor(lcm, c.D) * c.D;
        var ints = p.Select(c => c.N * (lcm / c.D)).ToArray();
        int low = 0;
        while (ints[low].IsZero) low++;
        if (low > 0) roots.Add(Fr.Zero);
        var a0 = System.Numerics.BigInteger.Abs(ints[low]);
        var an = System.Numerics.BigInteger.Abs(ints[^1]);
        if (a0 > 100000000 || an > 100000000) return roots;
        IEnumerable<long> Divs(long v) { for (long i = 1; i * i <= v; i++) if (v % i == 0) { yield return i; if (i != v / i) yield return v / i; } }
        foreach (long pn in Divs((long)a0))
            foreach (long qd in Divs((long)an))
                foreach (int sg in new[] { 1, -1 })
                {
                    var x = Fr.Of(sg * pn, qd);
                    if (Eval(p, x).IsZero && !roots.Contains(x)) roots.Add(x);
                }
        return roots;
    }
}
