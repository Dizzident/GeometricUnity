using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using Phase632;
using Phase636;
using Phase637;

// Phase637: frame-dependent first-order action completion (a construction of this repository "in the spirit of"
// the April 2021 draft, NOT the draft's theory). Exact integer / rational algebra only. See STUDY.md.
// No physical claim; promotedPhysicalMassClaimCount = 0.

var sw = Stopwatch.StartNew();
var checks = new List<(string Id, bool Passed, string Detail)>();
void Check(string id, bool passed, string detail)
{
    checks.Add((id, passed, detail));
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}
static string Tri(long[] v) => $"({string.Join(",", v)})";
int threads = 4;
long[][] gaugeKs = [[1, 0, 0, 0], [0, 1, 0, 0], [1, 1, 0, 0], [3, 1, 2, 1]];

var alg13 = new Alg(1, 3, [0, 1, 2, 3]);
var alg33 = new Alg(3, 3, [0, 3, 4, 5]);
var alg77 = new Alg(7, 7, [0, 7, 8, 9]);

// blade sets
static int[] Deg(Alg a, params int[] degs) => a.Blades(b => degs.Contains(Alg.Deg(b)));
static int[] SpinTN(Alg a) => a.Blades(b => Alg.Deg(b) == 2 && a.TCount(b) != 1);
static int[] All(Alg a) => a.Blades(_ => true);
static int[] Even(Alg a) => a.Blades(b => (Alg.Deg(b) & 1) == 0);
static int[] Odd(Alg a) => a.Blades(b => (Alg.Deg(b) & 1) == 1);

static Term Auto(Alg alg, int m1, int m2, int m3, int[] g, int[] w)
{
    var raw = new Term(m1, m2, m3, Gi.One);
    var inG = new bool[alg.Dim];
    foreach (int j in g) inG[j] = true;
    for (int a = 0; a < w.Length; a++)
        for (int b = a + 1; b < w.Length; b++)
        {
            int j = w[a] ^ w[b] ^ m1 ^ m2 ^ m3;
            if (!inG[j]) continue;
            var v = Member.TermVal(alg, raw, alg.F(w[a]), alg.F(w[b]), alg.F(j)) - Member.TermVal(alg, raw, alg.F(w[b]), alg.F(w[a]), alg.F(j));
            if (v.IsZero) continue;
            return v.Im == 0 ? raw : new Term(m1, m2, m3, new Gi(0, -1));
        }
    return raw;
}
static Term Times(Term t, long s) => new(t.M1, t.M2, t.M3, t.Coef * s);

// ---------------------------------------------------------------------------------------------------------------
// 0. Algebra self-tests
// ---------------------------------------------------------------------------------------------------------------
{
    long mism = 0, tested = 0;
    foreach (var alg in new[] { alg13, alg33 })
        for (int a = 0; a < alg.Dim; a++) for (int b = 0; b < alg.Dim; b++) { tested++; if (alg.Sign(a, b) != alg.G.BladeSign(a, b)) mism++; }
    var rng = new Random(637);
    for (int t = 0; t < 2_000_000; t++) { int a = rng.Next(alg77.Dim), b = rng.Next(alg77.Dim); tested++; if (alg77.Sign(a, b) != alg77.G.BladeSign(a, b)) mism++; }
    Check("fast-blade-sign-matches-phase632", mism == 0, $"{tested} blade pairs (all of Cl(1,3), Cl(3,3); 2,000,000 seeded pairs of Cl(7,7)) agree with Phase632 Geo.BladeSign");

    long notReal = 0, pairs = 0, commMismatch = 0;
    foreach (var alg in new[] { alg13, alg33, alg77 })
    {
        long nr = 0, cm = 0, pc = 0;
        Parallel.For(0, alg.Dim, new ParallelOptions { MaxDegreeOfParallelism = threads }, () => (0L, 0L, 0L), (a, _, loc) =>
        {
            var fa = alg.F(a);
            for (int b = 0; b < alg.Dim; b++)
            {
                loc.Item3++;
                var ab = alg.Mul(fa, alg.F(b)); var ba = alg.Mul(alg.F(b), fa);
                bool commute = ab.Ph == ba.Ph;
                if (commute != Alg.Commute(a, b)) loc.Item2++;
                if (!commute && (((ab.Ph - alg.F(ab.B).Ph) & 1) != 0)) loc.Item1++;
            }
            return loc;
        }, loc => { Interlocked.Add(ref nr, loc.Item1); Interlocked.Add(ref cm, loc.Item2); Interlocked.Add(ref pc, loc.Item3); });
        notReal += nr; commMismatch += cm; pairs += pc;
    }
    Check("real-form-closed-under-commutator", notReal == 0 && commMismatch == 0,
        $"for all {pairs} ordered blade pairs of Cl(1,3), Cl(3,3), Cl(7,7): [f_I, f_J] is 0 or +-2 f_(I xor J) (real structure constants: span_R f is a real Lie algebra, u(2,2)/u(4,4)/u(64,64)), and the parity rule used for commutation is exact");
}

// ---------------------------------------------------------------------------------------------------------------
// 1. CONTROL: Einstein-Cartan in Clifford form on Cl(1,3)
// ---------------------------------------------------------------------------------------------------------------
static long FpBil(long[,] h, long[,] k, long[] xi)
{
    // Fierz-Pauli symbol form, copied verbatim from the Phase636 control (eta = diag(+,-,-,-)).
    int n = 4; int[] eta = [1, -1, -1, -1];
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

// eliminated symbol form M(k) = -C^T Q^-1 C for an invertible Q
static Frac[,]? Eliminated(long[,] q, long[][,] c, long[] k)
{
    int na = q.GetLength(0), nh = c[0].GetLength(1);
    var qf = new Frac[na, na]; var cf = new Frac[na, nh];
    for (int i = 0; i < na; i++)
    {
        for (int j = 0; j < na; j++) qf[i, j] = q[i, j];
        for (int j = 0; j < nh; j++) cf[i, j] = k[0] * c[0][i, j] + k[1] * c[1][i, j] + k[2] * c[2][i, j] + k[3] * c[3][i, j];
    }
    var x = Frac.Solve(qf, cf);
    if (x is null) return null;
    var m = new Frac[nh, nh];
    for (int a = 0; a < nh; a++)
        for (int b = 0; b < nh; b++)
        {
            Frac s = 0;
            for (int i = 0; i < na; i++) if (!cf[i, a].IsZero && !x[i, b].IsZero) s += cf[i, a] * x[i, b];
            m[a, b] = -s;
        }
    return m;
}

var controlTable = new Dictionary<string, object>();
bool controlsOk;
Frac lambdaEc = 0;
{
    var alg = alg13;
    int[] g = Deg(alg, 2), w = Deg(alg, 1);
    var tEc = Auto(alg, alg.Full, 0, 0, g, w);
    var tHolst = Auto(alg, 0, 0, 0, g, w);
    var ec = new Member("EC", alg, [tEc], g, w);
    var qm = new QuadModel(ec);
    var (q, c) = qm.Dense();
    var acc = qm.Analyze(threads);

    // (a) connection equation algebraic and uniquely solvable
    var iq = acc.Get("all|inQ");
    bool a1 = acc.One("all|rankQ") == 24 && qm.Na == 24;
    Check("control-ec-connection-equation-algebraic-unique", a1,
        $"Cl(1,3), S = Int eps tr(Gamma theta theta F), g = spin(1,3) (6), theta in degree 1 (4): the connection perturbation enters only through the constant form Q (no derivative of a multiplies a); rank Q = {acc.One("all|rankQ")} of {qm.Na}, inertia {Tri(iq)}: Q a = -C(d) h has exactly one solution (the torsion-free connection of the frame perturbation)");

    // symmetric / antisymmetric bases for h (index h[mu*4 + a], h_{mu nu} = h_mu^a eta_{a nu})
    int[] eta = [1, -1, -1, -1];
    var symBasis = new List<long[,]>(); var symVec = new List<long[]>(); var asymVec = new List<long[]>();
    for (int mu = 0; mu < 4; mu++) for (int nu = mu; nu < 4; nu++)
    {
        var h = new long[4, 4]; h[mu, nu] = 1; h[nu, mu] = 1; symBasis.Add(h);
        var v = new long[16]; v[mu * 4 + nu] = eta[nu]; v[nu * 4 + mu] = eta[mu]; symVec.Add(v);
    }
    for (int mu = 0; mu < 4; mu++) for (int nu = mu + 1; nu < 4; nu++) { var v = new long[16]; v[mu * 4 + nu] = eta[nu]; v[nu * 4 + mu] = -eta[mu]; asymVec.Add(v); }

    long[][] ks = [[1, 0, 0, 0], [0, 1, 0, 0], [1, 1, 0, 0], [2, 1, 0, 0], [1, 2, 0, 0], [3, 1, 2, 1], [5, 3, 4, 0], [1, -2, 3, 5]];
    (bool Ok, Frac Lambda, long AsymViol, long Compared) CompareFp(long[,] qq, long[][,] cc)
    {
        Frac lambda = 0; bool have = false, ok = true; long asym = 0, cmp = 0;
        foreach (var k in ks)
        {
            var m = Eliminated(qq, cc, k);
            if (m is null) return (false, 0, -1, 0);
            Frac Quad(long[] x, long[] y) { Frac s = 0; for (int i = 0; i < 16; i++) if (x[i] != 0) for (int j = 0; j < 16; j++) if (y[j] != 0) s += m[i, j] * (Frac)(x[i] * y[j]); return s; }
            for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++)
            {
                long fp = FpBil(symBasis[i], symBasis[j], k);
                var val = Quad(symVec[i], symVec[j]);
                cmp++;
                if (!have && fp != 0) { lambda = val / (Frac)fp; have = true; }
                if (val != lambda * (Frac)fp) ok = false;
            }
            foreach (var n in asymVec)
                for (int i = 0; i < 16; i++) { Frac s = 0; for (int j = 0; j < 16; j++) if (n[j] != 0) s += m[i, j] * (Frac)n[j]; if (!s.IsZero) asym++; }
        }
        return (ok && have && !lambda.IsZero, lambda, asym, cmp);
    }
    var fp0 = CompareFp(q, c);
    lambdaEc = fp0.Lambda;
    Check("control-ec-eliminated-form-is-fierz-pauli", fp0.Ok && fp0.AsymViol == 0,
        $"after eliminating the connection, M(k) = -C(k)^T Q^-1 C(k) on the symmetric part of h equals {fp0.Lambda} x (Phase636 Fierz-Pauli symbol form) entry by entry ({fp0.Compared} entries over {ks.Length} covectors, rational arithmetic), and M(k) annihilates all 6 antisymmetric (local-Lorentz) directions for every tested k");

    // (c) residue criterion, two ways
    long[] res = acc.Get("all|res"), res2 = acc.Get("all|res2");
    long ker = acc.One("all|res|ker");
    var eff0 = acc.Get("all|eff|0"); var eff1 = acc.Get("all|eff|1"); var eff2 = acc.Get("all|eff|2");
    // via the eliminated form (Phase636 procedure)
    Frac[,] m0f = Eliminated(q, c, [1, 1, 0, 0])!, m3f = Eliminated(q, c, [2, 1, 0, 0])!, m1f = Eliminated(q, c, [1, 0, 0, 0])!;
    BigInteger den = 1;
    foreach (var mm in new[] { m0f, m3f, m1f }) foreach (var f in mm) den = den / BigInteger.GreatestCommonDivisor(den, f.Den) * f.Den;
    long[,] ToLong(Frac[,] m) { var r = new long[16, 16]; for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++) r[i, j] = (long)(m[i, j].Num * (den / m[i, j].Den)); return r; }
    long[,] m0 = ToLong(m0f), m3 = ToLong(m3f), m1 = ToLong(m1f);
    var rr = new long[16, 16];
    for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++) rr[i, j] = m3[i, j] - m0[i, j] - m1[i, j];
    var viaM = Sym.OnKernel(m0, rr, Enumerable.Range(0, 16).ToArray());
    bool cOk = res[0] + res[1] == 2 && System.Math.Min(res[0], res[1]) == 0 && ker == 12 && viaM.KerDim == 12 && viaM.Pos == res[0] && viaM.Neg == res[1]
        && res2[0] == res[0] && res2[1] == res[1]
        && System.Math.Min(eff0[0], eff0[1]) == 1 && System.Math.Max(eff0[0], eff0[1]) == 5 && eff1[0] == 3 && eff1[1] == 3;
    Check("control-ec-residue-criterion-gravity-verdict", cOk,
        $"Phase636 residue criterion: first-order pencil [[Q,C],[C^T,0]] gives residue {Tri(res)} on a kernel of dimension {ker} at the null covector (1,1,0,0) and {Tri(res2)} at (5,3,4,0); the eliminated form gives ({viaM.Pos},{viaM.Neg},{viaM.Zero}) on a kernel of {viaM.KerDim}: definite, 2 modes. Off shell M is indefinite: timelike {Tri(eff0)}, spacelike {Tri(eff1)}, null {Tri(eff2)} (16 frame components; 6 Lorentz + 4 diffeomorphism directions in the generic kernel)");

    // (d) Helmholtz
    var rng = new Random(6371);
    int nVar = 4 * w.Length + 4 * g.Length;
    var u = new long[nVar]; var du = new long[4][];
    for (int i = 0; i < nVar; i++) u[i] = rng.Next(-2, 3);
    for (int r = 0; r < 4; r++) { du[r] = new long[nVar]; for (int i = 0; i < nVar; i++) du[r][i] = rng.Next(-2, 3); }
    var hz = EL.Helmholtz(ec, u, du, 1);
    var hzBad = EL.Helmholtz(ec, u, du, 2);
    Check("control-ec-helmholtz-conditions-hold", hz.H1Violations == 0 && hz.H2Violations == 0 && hzBad.H1Violations + hzBad.H2Violations > 0,
        $"joint Euler-Lagrange system (E_theta, E_A) written out independently of the action, at a seeded generic integer jet with 40 field components: Helmholtz violations {hz.H1Violations} + {hz.H2Violations} of {hz.Entries} entries (exact derivatives). Negative control (theta-equations multiplied by 2): {hzBad.H1Violations} + {hzBad.H2Violations} violations. The frame-dependent system is variational by construction, in contrast to the fixed-operator equation of Phase596");

    // (e) EL expressions reproduce Q and C at the background
    long elMism = 0, elCompared = 0;
    {
        var u0 = new long[nVar];
        for (int mu = 0; mu < 4; mu++) u0[mu * 4 + mu] = 1;
        var zero = new long[4][]; for (int r = 0; r < 4; r++) zero[r] = new long[nVar];
        var e0 = EL.Eval(ec, EL.FromVectors(ec, u0, zero));
        if (e0.Any(v => v != 0)) elMism++;
        for (int j = 0; j < 24; j++)
        {
            var u1 = (long[])u0.Clone(); u1[16 + j] = 1;
            var e1 = EL.Eval(ec, EL.FromVectors(ec, u1, zero));
            for (int i = 0; i < 24; i++) { elCompared++; if (e1[16 + i] != q[i, j]) elMism++; }
            for (int r = 0; r < 4; r++)
            {
                zero[r][16 + j] = 1;
                var e2 = EL.Eval(ec, EL.FromVectors(ec, u0, zero));
                zero[r][16 + j] = 0;
                for (int hI = 0; hI < 16; hI++) { elCompared++; if (e2[hI] != c[r][j, hI]) elMism++; }
            }
        }
        for (int hI = 0; hI < 16; hI++)
            for (int r = 0; r < 4; r++)
            {
                zero[r][hI] = 1;
                var e2 = EL.Eval(ec, EL.FromVectors(ec, u0, zero));
                zero[r][hI] = 0;
                for (int i = 0; i < 24; i++) { elCompared++; if (e2[16 + i] != -c[r][i, hI]) elMism++; }
            }
    }
    Check("control-el-expressions-reproduce-quadratic-model", elMism == 0,
        $"linearising the independently coded Euler-Lagrange expressions at theta = dx^mu gamma_mu, A = 0 reproduces Q and c^rho of the quadratic-model builder: {elCompared} entries compared, {elMism} mismatches; the background solves the equations");

    // (f) pencil criterion on first-order Yang-Mills (auxiliary two-form b, potential A): known answer 2 modes per generator
    (long[] Res, long Ker) YmPencil(int[] signs)
    {
        int ng = signs.Length, nb = 6 * ng, nA = 4 * ng, n = nb + nA;
        var pr = new List<(int, int)>();
        for (int mu = 0; mu < 4; mu++) for (int nu2 = mu + 1; nu2 < 4; nu2++) pr.Add((mu, nu2));
        long[,] H(long[] k)
        {
            var h = new long[n, n];
            for (int gi = 0; gi < ng; gi++)
                for (int p = 0; p < 6; p++)
                {
                    var (mu, nu2) = pr[p];
                    int i = gi * 6 + p;
                    h[i, i] = 2L * signs[gi] * eta[mu] * eta[nu2];
                    int jn = nb + gi * 4 + nu2, jm = nb + gi * 4 + mu;
                    h[i, jn] += k[mu]; h[jn, i] += k[mu];
                    h[i, jm] -= k[nu2]; h[jm, i] -= k[nu2];
                }
            return h;
        }
        long[,] h0 = H([1, 1, 0, 0]), h1 = H([2, 1, 0, 0]);
        var r = new long[n, n];
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = h1[i, j] - h0[i, j];
        var o = Sym.OnKernel(h0, r, Enumerable.Range(0, n).ToArray());
        return ([o.Pos, o.Neg, o.Zero], o.KerDim);
    }
    var ym1 = YmPencil([1]); var ym3 = YmPencil([1, 1, 1]); var ymMixed = YmPencil([1, -1, -1]);
    bool ymOk = ym1.Res[0] + ym1.Res[1] == 2 && System.Math.Min(ym1.Res[0], ym1.Res[1]) == 0 && ym1.Ker == 3
        && ym3.Res[0] + ym3.Res[1] == 6 && System.Math.Min(ym3.Res[0], ym3.Res[1]) == 0
        && System.Math.Min(ymMixed.Res[0], ymMixed.Res[1]) == 2 && System.Math.Max(ymMixed.Res[0], ymMixed.Res[1]) == 4;
    Check("control-pencil-criterion-first-order-yang-mills", ymOk,
        $"the same pencil criterion applied to first-order Yang-Mills (L = s b.b + b.dA): one compact generator {Tri(ym1.Res)} on a kernel of {ym1.Ker} (Phase636 second-order control: (0,2,1) on 3); three compact {Tri(ym3.Res)}; one compact + two non-compact {Tri(ymMixed.Res)} (Phase636: (4,2,3) up to overall sign)");

    // (g) Einstein-Cartan plus Holst-type term
    var ecH = new Member("EC+Holst", alg, [tEc, tHolst], g, w);
    var qmH = new QuadModel(ecH);
    var (qh, ch) = qmH.Dense();
    var fpH = CompareFp(qh, ch);
    var ecH2 = new Member("EC+3Holst", alg, [tEc, Times(tHolst, 3)], g, w);
    var (qh2, ch2) = new QuadModel(ecH2).Dense();
    var fpH2 = CompareFp(qh2, ch2);
    Check("control-ec-plus-holst-same-reduced-form", fpH.Ok && fpH.AsymViol == 0 && fpH.Lambda == fp0.Lambda && fpH2.Ok && fpH2.Lambda == fp0.Lambda,
        $"adding beta x tr(theta theta F) (Holst-type, no insertion) for beta = 1, 3: Q stays invertible and the eliminated form is the same multiple of Fierz-Pauli ({fpH.Lambda}, {fpH2.Lambda} vs {fp0.Lambda}); the Holst-type term does not change the reduced quadratic action (real beta)");

    // (h) gauge invariance
    var gc = qm.GaugeCheck(gaugeKs);
    long dv = qm.DiffeoViolations(gaugeKs);
    Check("control-ec-linearised-gauge-invariance", gc.ViolMinus == 0 && gc.Leak == 0 && dv == 0,
        $"H(k) annihilates the 6 local-Lorentz vectors (a = k lambda, h = -[gamma, lambda]) and the 4 diffeomorphism vectors (h_mu = k_mu xi) at 4 covectors; violations {gc.ViolMinus}, {dv} (opposite sign convention: {gc.ViolPlus} violations)");

    controlsOk = checks.All(x => x.Passed);
    controlTable["einsteinCartanCl13"] = new
    {
        action = "Int eps^{mu nu rho sigma} tr(Gamma theta_mu theta_nu F_{rho sigma}), Gamma = e0 e1 e2 e3",
        coefficientPhaseForReality = tEc.Coef.ToString(),
        connectionComponents = qm.Na, frameComponents = qm.Nh, rankQ = acc.One("all|rankQ"), inertiaQ = iq,
        eliminatedEqualsFierzPauliTimes = fp0.Lambda.ToString(),
        antisymmetricDirectionsInKernel = fp0.AsymViol == 0,
        offShellTimelike = eff0, offShellSpacelike = eff1, offShellNull = eff2,
        residuePencil = res, residueEliminated = new[] { viaM.Pos, viaM.Neg, viaM.Zero }, nullKernel = ker,
        residueSecondNullCovector = res2,
        helmholtz = new { h1Violations = hz.H1Violations, h2Violations = hz.H2Violations, entries = hz.Entries, negativeControlViolations = hzBad.H1Violations + hzBad.H2Violations },
        withHolstTerm = new { beta1 = fpH.Lambda.ToString(), beta3 = fpH2.Lambda.ToString() },
        firstOrderYangMillsPencil = new { oneCompact = ym1.Res, threeCompact = ym3.Res, oneCompactTwoNonCompact = ymMixed.Res },
    };
}

// ---------------------------------------------------------------------------------------------------------------
// 2. Classification: consistent (g, W) pairs and the single-insertion family
// ---------------------------------------------------------------------------------------------------------------
var pairTables = new List<object>();
var familyTables = new List<object>();
var familyIndex = new Dictionary<string, TermReport[]>();
if (controlsOk)
{
    foreach (var alg in new[] { alg13, alg33, alg77 })
    {
        var gs = new (string Name, int[] Bl)[] { ("spin(T)+spin(N)", SpinTN(alg)), ("spin (degree 2)", Deg(alg, 2)), ("degree 1 + degree 2", Deg(alg, 1, 2)), ("even part of u", Even(alg)), ("u (all degrees)", All(alg)) };
        var ws = new (string Name, int[] Bl)[] { ("degree 1 (V)", Deg(alg, 1)), ("degree 1 + degree 3", Deg(alg, 1, 3)), ("degree 1 + degree 2", Deg(alg, 1, 2)), ("odd part", Odd(alg)), ("all degrees >= 1", alg.Blades(b => b != 0)), ("all degrees", All(alg)) };
        var rows = new List<object>();
        foreach (var (gn, gb) in gs)
        {
            var inG = new bool[alg.Dim]; foreach (int b in gb) inG[b] = true;
            bool gClosed = Family.Stable(gb, inG, gb);
            var clo = Family.Closure(alg.Dim, gb, Deg(alg, 1));
            var cloDegs = Enumerable.Range(0, alg.N + 1).Where(d => Enumerable.Range(0, alg.Dim).Any(b => clo[b] && Alg.Deg(b) == d)).ToArray();
            var stable = new SortedDictionary<string, bool>();
            foreach (var (wn, wb) in ws) { var inW = new bool[alg.Dim]; foreach (int b in wb) inW[b] = true; stable[wn] = Family.Stable(gb, inW, wb); }
            rows.Add(new { g = gn, dimG = gb.Length, gClosedUnderCommutator = gClosed, wStable = stable, smallestStableWContainingDegree1 = new { dim = clo.Count(x => x), degrees = cloDegs } });
        }
        pairTables.Add(new { algebra = alg.Name, evidence = "computed-full (every basis pair)", rows });

        // family
        var ins = new List<(string, int)> { ("Omega", alg.Full) };
        if (alg.TMask != alg.Full) { ins.Add(("Gamma_T", alg.TMask)); ins.Add(("Gamma_N", alg.NMask)); }
        var terms = new List<(string Name, Term T)> { ("tr(theta theta F)", new Term(0, 0, 0, Gi.One)) };
        foreach (var (n, m) in ins)
        {
            terms.Add(($"tr({n} theta theta F)", new Term(m, 0, 0, Gi.One)));
            terms.Add(($"tr(theta {n} theta F)", new Term(0, m, 0, Gi.One)));
            terms.Add(($"tr(theta theta {n} F)", new Term(0, 0, m, Gi.One)));
        }
        var famPairs = new (string Id, string GName, int[] G, string WName, int[] W)[]
        {
            ("spinTN|V", "spin(T)+spin(N)", SpinTN(alg), "degree 1", Deg(alg, 1)),
            ("spin|V", "spin", Deg(alg, 2), "degree 1", Deg(alg, 1)),
            ("spin|V13", "spin", Deg(alg, 2), "degree 1 + degree 3", Deg(alg, 1, 3)),
            ("d12|d12", "degree 1 + degree 2", Deg(alg, 1, 2), "degree 1 + degree 2", Deg(alg, 1, 2)),
            ("u|u", "u (all degrees)", All(alg), "all degrees", All(alg)),
            ("spin|V+Vd", "spin", Deg(alg, 2), $"degree 1 + degree {alg.N - 3}", Deg(alg, 1, alg.N - 3)),
            ("even|odd", "even part of u", Even(alg), "odd part", Odd(alg)),
        };
        foreach (var fp in famPairs)
        {
            var rep = Family.Classify(alg, terms.ToArray(), fp.G, fp.W, threads, 30_000_000, 637);
            familyIndex[$"{alg.Name}|{fp.Id}"] = rep;
            int invClasses = rep.Where(r => !r.IsZero && r.Invariant).Select(r => r.ProportionalityClass).Distinct().Count();
            familyTables.Add(new
            {
                algebra = alg.Name, g = fp.GName, dimG = fp.G.Length, w = fp.WName, dimW = fp.W.Length,
                members = rep.Select(r => new
                {
                    term = r.Name, phase = r.Phase, realAfterMultiplyingBy = r.Phase == "imaginary" ? "i" : r.Phase == "real" ? "1" : null,
                    nonZeroBasisTriples = r.NonZero, identicallyZero = r.IsZero,
                    insertionsCommuteWithG = r.InsertionsCommuteWithG,
                    invariant = r.IsZero ? (bool?)null : r.Invariant,
                    invarianceEvidence = r.IsZero ? "n/a" : r.InsertionsCommuteWithG ? (r.BruteForceInvariant == true ? "proved (insertions commute with g) and computed-full" : "proved (insertions commute with g); computed-sampled") : r.BruteForceInvariant == false ? "computed: explicit non-invariance witness" : "no witness found in sample",
                    invarianceEvaluations = r.InvarianceEvaluations, nonInvarianceWitness = r.NonInvarianceWitness,
                    proportionalityClass = r.IsZero ? (int?)null : r.ProportionalityClass,
                }).ToArray(),
                distinctNonZeroInvariantFormsUpToProportionality = invClasses,
            });
        }
    }
    TermReport R(string key, string term) => familyIndex[key].First(r => r.Name == term);
    bool omegaZero = new[] { "Cl(3,3)", "Cl(7,7)" }.All(a => familyIndex[$"{a}|spin|V"].Where(r => r.Name.Contains("Omega")).All(r => r.IsZero));
    bool oneInv = new[] { "Cl(3,3)", "Cl(7,7)" }.All(a => familyIndex[$"{a}|spin|V"].Where(r => !r.IsZero && r.Invariant).Select(r => r.ProportionalityClass).Distinct().Count() == 1
        && R($"{a}|spin|V", "tr(theta theta F)").Invariant && !R($"{a}|spin|V", "tr(Gamma_T theta theta F)").Invariant && !R($"{a}|spin|V", "tr(Gamma_T theta theta F)").IsZero
        && R($"{a}|spinTN|V", "tr(Gamma_T theta theta F)").Invariant);
    int cl13Inv = familyIndex["Cl(1,3)|spin|V"].Where(r => !r.IsZero && r.Invariant).Select(r => r.ProportionalityClass).Distinct().Count();
    Check("family-spin-degree1-only-holst-type-invariant", omegaZero && oneInv && cl13Inv == 2,
        $"theta in degree 1, g = spin: in Cl(3,3) and Cl(7,7) every insertion of the full volume element Omega vanishes identically and exactly one form (tr(theta theta F), Holst-type) is spin-invariant; tr(Gamma_T theta theta F) is non-zero but invariant only under spin(T)+spin(N) (explicit witness for a mixed generator). In Cl(1,3), where Gamma_T = Omega, there are {cl13Inv} invariant forms (Einstein-Cartan and Holst)");
    bool uOne = new[] { "Cl(1,3)", "Cl(3,3)", "Cl(7,7)" }.All(a => familyIndex[$"{a}|u|u"].Where(r => !r.IsZero && r.Invariant).Select(r => r.ProportionalityClass).Distinct().Count() == 1
        && R($"{a}|u|u", "tr(theta theta F)").Phase == "real" && familyIndex[$"{a}|u|u"].Where(r => r.Name != "tr(theta theta F)" && !r.IsZero).All(r => r.BruteForceInvariant == false));
    Check("family-unitary-only-unit-insertion-invariant", uOne,
        "g = W = u (all degrees): tr(theta theta F) is real on the real form and invariant; every member with an insertion (Omega, Gamma_T, Gamma_N at any position) has an explicit non-invariance witness: exactly one invariant member");
}

// ---------------------------------------------------------------------------------------------------------------
// 3. Quadratic analysis of members at the flat (1,3) frame background
// ---------------------------------------------------------------------------------------------------------------
var memberTables = new List<object>();
var memberBrief = new List<object>();
var memberAcc = new Dictionary<string, (Acc Acc, QuadModel Qm, long GaugeViol, long Leak, long Diffeo, bool ExpectInvariant, bool OnlyMixedViolate)>();
var memberDefs = new Dictionary<string, Member>();
var memberDual = new HashSet<string>();
object? palatiniNote = null;
if (controlsOk)
{
    void RunMember(Alg alg, string id, string note, Member mem, QuadModel qm, bool expectInvariant, string background)
    {
        memberDefs[id] = mem;
        var acc = qm.Analyze(threads);
        var gc = qm.GaugeCheck(gaugeKs);
        long dv = qm.DiffeoViolations(gaugeKs);
        memberAcc[id] = (acc, qm, gc.ViolMinus, gc.Leak, dv, expectInvariant, gc.ViolatingBlades.All(b => alg.AType(b) == "TN"));
        long[] res = acc.Get("all|res"), res2 = acc.Get("all|res2");
        long generic = acc.Get("all|inH|3")[2];
        bool genericConsistent = new[] { 0, 1, 4 }.All(x => acc.Get($"all|inH|{x}")[2] == generic);
        long nullKer = acc.One("all|res|ker");
        var aTypes = new SortedDictionary<string, object>();
        foreach (var ty in new[] { "TT", "TN", "NN", "X" })
        {
            var t = acc.Get($"all|a|{ty}", 4);
            if (t[0] == 0) continue;
            aTypes[ty] = new { components = t[0], rankOfQRestrictedToType = t[1], determined = t[0] - t[2], inKernelOfQ = t[2], dropOutEntirely = t[3], lagrangeMultipliers = t[2] - t[3] };
        }
        var hTypes = new SortedDictionary<string, object>();
        foreach (var ty in new[] { "hT", "hN", "hD", "hX" })
        {
            var t = acc.Get($"all|h|{ty}", 2);
            if (t[0] == 0) continue;
            hTypes[ty] = new { components = t[0], absentFromQuadraticAction = t[1] };
        }
        var sectors = new SortedDictionary<string, object>();
        foreach (var key in acc.V.Keys.Where(k => k.StartsWith("sec:") && k.EndsWith("|components")))
        {
            string p = key[..^"components".Length];
            long[] sr = acc.Get(p + "res");
            long sGen = acc.Get(p + "inH|3")[2], sKer = acc.One(p + "res|ker");
            sectors[p[4..^1]] = new
            {
                blocks = acc.One(key), connectionComponents = acc.One(p + "na"), frameComponents = acc.One(p + "nh"),
                rankQ = acc.One(p + "rankQ"), dropOut = acc.One(p + "aDrop"), lagrangeMultipliers = acc.One(p + "aMultiplier"), frameAbsent = acc.One(p + "hDrop"),
                genericKernel = sGen, nullKernel = sKer, residue = sr, simpleRoots = sr[0] + sr[1], nonSimpleRootDimension = sKer - sGen - sr[0] - sr[1],
            };
        }
        string verdict = res[0] + res[1] == 0 ? "no simple characteristic root: nothing propagates at quadratic order"
            : System.Math.Min(res[0], res[1]) == 0 ? $"definite on shell: {res[0] + res[1]} simple roots of one sign"
            : $"indefinite on shell: residue ({res[0]},{res[1]}), {System.Math.Min(res[0], res[1])} wrong-sign under the best overall sign";
        memberTables.Add(new
        {
            id, algebra = alg.Name, note, background,
            terms = mem.Terms.Select(t => $"({t.Coef}) tr(e_{t.M1} theta e_{t.M2} theta e_{t.M3} F)").ToArray(),
            dimG = mem.GBl.Length, dimW = mem.WBl.Length,
            backgroundIsSolution = true,
            connectionComponents = qm.Na, frameComponents = qm.Nh, blocks = acc.One("all|components"),
            connection = new
            {
                equationAlgebraic = true, withDerivativeTerms = 0,
                determinedAuxiliary = acc.One("all|rankQ"), dropOutEntirely = acc.One("all|aDrop"), lagrangeMultipliers = acc.One("all|aMultiplier"),
                inertiaQ = acc.Get("all|inQ"), crossTypeEntriesOfQ = acc.One("all|qCrossTypeEntries"), byType = aTypes,
            },
            frame = new { absentFromQuadraticAction = acc.One("all|hDrop"), byType = hTypes },
            pencilInertia = Enumerable.Range(0, 5).ToDictionary(x => QuadModel.CovectorNames[x], x => acc.Get($"all|inH|{x}")),
            pencilMinusQInertia = Enumerable.Range(0, 5).ToDictionary(x => QuadModel.CovectorNames[x], x => acc.Get($"all|eff|{x}")),
            genericKernel = generic, genericKernelSameAtAllNonNullCovectors = genericConsistent,
            nullKernel = nullKer, residue = res, residueSecondNullCovector = res2,
            simpleRoots = res[0] + res[1], wrongSignUnderBestOverallSign = System.Math.Min(res[0], res[1]),
            nonSimpleRootDimension = nullKer - generic - res[0] - res[1],
            gauge = new { generators = mem.GBl.Length, generatorsViolatingLinearisedInvariance = gc.ViolMinus, violatingByType = gc.ViolatingBlades.GroupBy(alg.AType).ToDictionary(x => x.Key, x => x.Count()), generatorsLeavingW = gc.Leak, diffeomorphismViolations = dv, expectedInvariant = expectInvariant },
            sectors, verdict,
        });
        memberBrief.Add(new
        {
            id, verdict, residue = res, simpleRoots = res[0] + res[1], wrongSignUnderBestOverallSign = System.Math.Min(res[0], res[1]),
            connectionComponents = qm.Na, determinedAuxiliary = acc.One("all|rankQ"), dropOutEntirely = acc.One("all|aDrop"), lagrangeMultipliers = acc.One("all|aMultiplier"), connectionComponentsWithDerivativeTerms = 0,
            frameComponents = qm.Nh, frameComponentsAbsentFromQuadraticAction = acc.One("all|hDrop"), genericKernel = generic,
            gaugeGeneratorsViolatingInvariance = gc.ViolMinus, expectedInvariant = expectInvariant,
        });
        Console.WriteLine($"  member {id}: a={qm.Na} h={qm.Nh} rankQ={acc.One("all|rankQ")} drop={acc.One("all|aDrop")} mult={acc.One("all|aMultiplier")} hAbsent={acc.One("all|hDrop")} generic={generic} nullKer={nullKer} res={Tri(res)} res2={Tri(res2)} gaugeViol={gc.ViolMinus} diffeoViol={dv} [{sw.Elapsed.TotalSeconds:F0}s]");
    }

    foreach (var alg in new[] { alg13, alg33, alg77 })
    {
        int[] spin = Deg(alg, 2), spinTN = SpinTN(alg), v = Deg(alg, 1), v13 = Deg(alg, 1, 3), d12 = Deg(alg, 1, 2), all = All(alg);
        var tE = Auto(alg, alg.TMask, 0, 0, spin, v);
        var tH = Auto(alg, 0, 0, 0, spin, v);
        var tHu = Auto(alg, 0, 0, 0, all, all);
        var defs = new List<(string Id, Term[] T, int[] G, int[] W, bool ExpectInvariant, string Note)>
        {
            ("E|spinTN|V", [tE], spinTN, v, true, "Einstein-Cartan-type term with the tangent volume element; structure algebra reduced to spin(1,3)+spin(N)"),
            ("E|spin|V", [tE], spin, v, false, "same term with the full spin connection and Gamma_T held fixed: unitary gauge of an order-parameter field in the orbit of Gamma_T; NOT invariant under the mixed generators"),
            ("H|spinTN|V", [tH], spinTN, v, true, "Holst-type term, reduced algebra"),
            ("H|spin|V", [tH], spin, v, true, "the unique spin-invariant theta-theta-F term with theta in degree 1"),
            ("E+H|spinTN|V", [tE, tH], spinTN, v, true, "sum, reduced algebra"),
            ("E+H|spin|V", [tE, tH], spin, v, false, "sum with the full spin connection, Gamma_T fixed"),
            ("E+2H|spin|V", [tE, Times(tH, 2)], spin, v, false, "beta = 2"),
            ("E-H|spin|V", [tE, Times(tH, -1)], spin, v, false, "beta = -1"),
            ("H|spin|V13", [tH], spin, v13, true, "theta in degree 1 + degree 3, spin connection"),
            ("H|d12|d12", [tH], d12, d12, true, "g = W = degree 1 + degree 2"),
            ("H|u|u", [tHu], all, all, true, "g = W = u (all degrees): the unique invariant member"),
        };
        foreach (var d in defs)
        {
            if (alg == alg13 && (d.Id.Contains("spinTN") || d.Id == "E-H|spin|V" || d.Id == "E+2H|spin|V")) continue;
            string id = $"{alg.Name}|{d.Id}";
            var mem = new Member(id, alg, d.T, d.G, d.W);
            RunMember(alg, id, d.Note, mem, new QuadModel(mem), d.ExpectInvariant || alg == alg13, "theta = dx^mu gamma_mu");
        }
        if (alg == alg13) continue;

        // Members with the full volume element Omega and theta in degree 1 + degree (n-3); background with the dual frame
        int dd = alg.N - 3;
        int[] vd = Deg(alg, 1, dd), even = Even(alg), odd = Odd(alg);
        var dual = Enumerable.Range(0, 4).Select(mu => new[] { Alg.E(alg.TBit[mu]), alg.DualFrame(mu) }).ToArray();
        var tOm = Auto(alg, alg.Full, 0, 0, spin, vd);
        var tOmEo = Auto(alg, alg.Full, 0, 0, even, odd);
        var tHeo = Auto(alg, 0, 0, 0, even, odd);
        string dualBg = $"theta = dx^mu (gamma_mu + f), f the real basis element proportional to Gamma_N gamma_mu (degree {dd})";
        var defs2 = new List<(string Id, Term[] T, int[] G, int[] W, Mono[][]? Bg, string Note)>
        {
            ("Om|spin|V+Vd@plain", [tOm], spin, vd, null, $"tr(Omega theta theta F), theta in degree 1 + degree {dd}, spin-invariant; plain background (no dual-frame part)"),
            ("Om|spin|V+Vd@dual", [tOm], spin, vd, dual, $"tr(Omega theta theta F), theta in degree 1 + degree {dd}, spin-invariant; the degree-{dd} part of the background carries the normal volume element (spontaneous reduction to spin(1,3)+spin(N))"),
            ("Om+H|spin|V+Vd@dual", [tOm, tH], spin, vd, dual, "the same plus the unit-insertion term"),
            ("Om|even|odd@dual", [tOmEo], even, odd, dual, "g = even part of u, theta in the odd part: Omega commutes with g"),
            ("Om+H|even|odd@dual", [tOmEo, tHeo], even, odd, dual, "the same plus the unit-insertion term"),
        };
        foreach (var d in defs2)
        {
            string id = $"{alg.Name}|{d.Id}";
            var mem = new Member(id, alg, d.T, d.G, d.W);
            if (d.Bg is not null) memberDual.Add(id);
            RunMember(alg, id, d.Note, mem, new QuadModel(mem, d.Bg), true, d.Bg is null ? "theta = dx^mu gamma_mu" : dualBg);
        }

        // Hand-linearised Palatini action  Int e E^mu_A E^nu_B F^{AB}_{mu nu}  (non-polynomial in theta, fully spin-invariant):
        // Q and the tangent couplings are those of E|spin|V; the normal frame components couple to the mixed connection by
        //   kappa * sum eta^{mu mu} eta^{nu nu} phi^i_mu B(gamma_i gamma_nu, d_mu a_nu - d_nu a_mu).
        // kappa is fixed by demanding invariance under one mixed generator and then verified on all generators.
        {
            var memE = new Member($"{alg.Name}|Pal|spin|V", alg, [tE], spin, v);
            var qb = new QuadModel(memE);
            int ng = spin.Length, nw = v.Length;
            List<(int, int, int, long)> Extra(long kappa)
            {
                var list = new List<(int, int, int, long)>();
                foreach (int ax in alg.NAx)
                    for (int mu = 0; mu < 4; mu++)
                        for (int nu = 0; nu < 4; nu++)
                        {
                            if (mu == nu) continue;
                            int bj = (1 << ax) | alg.TBit[nu];
                            long sgn = alg.Sign(1 << ax, alg.TBit[nu]) * -alg.Sign(bj, bj) * alg.EtaT(mu) * alg.EtaT(nu);
                            int j = mu * nw + memE.WIdx[1 << ax];
                            list.Add((nu * ng + memE.GIdx[bj], j, mu, kappa * sgn));
                            list.Add((mu * ng + memE.GIdx[bj], j, nu, -kappa * sgn));
                        }
                return list;
            }
            // kappa from one mixed generator at k = (3,1,2,1)
            long[] k = [3, 1, 2, 1];
            int gMixed = Enumerable.Range(0, ng).First(gi => alg.AType(spin[gi]) == "TN");
            var u = new Dictionary<int, long>(); var wv = new Dictionary<int, long>();
            for (int sigma = 0; sigma < 4; sigma++)
                foreach (var (i, val) in qb.QRow[sigma * ng + gMixed]) u[i] = u.GetValueOrDefault(i) + val * k[sigma];
            var hp = qb.GaugeHPart(gMixed).ToDictionary(x => x.J, x => -x.V);
            foreach (var (i, j, rho, val) in Extra(1)) if (hp.TryGetValue(j, out long hv)) wv[i] = wv.GetValueOrDefault(i) + val * k[rho] * hv;
            Frac? kappa = null; bool consistent = true;
            foreach (var (i, uv) in u)
            {
                long w2 = wv.GetValueOrDefault(i);
                if (w2 == 0) { if (uv != 0) consistent = false; continue; }
                var r = new Frac(-uv, w2);
                if (kappa is null) kappa = r; else if (kappa.Value != r) consistent = false;
            }
            if (kappa is not null && consistent && !kappa.Value.IsZero)
            {
                long num = (long)kappa.Value.Num, den = (long)kappa.Value.Den;
                var qm = new QuadModel(memE, null, Extra(num), den);
                string id = $"{alg.Name}|Pal|spin|V";
                RunMember(alg, id, $"hand-linearised Palatini action e E E F (non-polynomial, outside the bilinear family); kappa = {kappa.Value} fixed by one mixed generator; validated only if generatorsViolatingLinearisedInvariance = 0", memE, qm, true, "theta = dx^mu gamma_mu");
                var x = memberAcc[id];
                palatiniNote ??= new List<object>();
                ((List<object>)palatiniNote).Add(new { algebra = alg.Name, kappa = kappa.Value.ToString(), validatedByFullLinearisedGaugeInvariance = x.GaugeViol == 0 && x.Diffeo == 0, residue = x.Acc.Get("all|res") });
            }
            else
            {
                palatiniNote ??= new List<object>();
                ((List<object>)palatiniNote).Add(new { algebra = alg.Name, kappa = "none", validatedByFullLinearisedGaugeInvariance = false, residue = new long[] { 0, 0, 0 } });
            }
        }
    }
    // independent cross-check of the quadratic-model builder (including the dual-frame background) against the EL expressions
    {
        long mism = 0, compared = 0; var ids = new[] { "Cl(3,3)|E+H|spin|V", "Cl(3,3)|Om+H|spin|V+Vd@dual", "Cl(3,3)|H|u|u", "Cl(3,3)|Om+H|even|odd@dual" };
        foreach (var id in ids)
        {
            var mem = memberDefs[id]; var qm = memberAcc[id].Qm;
            int nw = mem.WBl.Length, ng = mem.GBl.Length, nh = 4 * nw, na = 4 * ng, nv = nh + na;
            var u0 = new long[nv];
            for (int mu = 0; mu < 4; mu++) foreach (var gm in qm.Bg[mu]) u0[mu * nw + mem.WIdx[gm.B]] = ((gm.Ph - mem.A.F(gm.B).Ph) & 3) == 0 ? 1 : -1;
            var zero = new long[4][]; for (int r = 0; r < 4; r++) zero[r] = new long[nv];
            if (EL.Eval(mem, EL.FromVectors(mem, u0, zero)).Any(x => x != 0)) mism++;
            var (q, c) = qm.Dense();
            for (int j = 0; j < na; j++)
            {
                var u1 = (long[])u0.Clone(); u1[nh + j] = 1;
                var e1 = EL.Eval(mem, EL.FromVectors(mem, u1, zero));
                for (int i = 0; i < na; i++) { compared++; if (e1[nh + i] != q[i, j]) mism++; }
                for (int r = 0; r < 4; r++)
                {
                    zero[r][nh + j] = 1;
                    var e2 = EL.Eval(mem, EL.FromVectors(mem, u0, zero));
                    zero[r][nh + j] = 0;
                    for (int hI = 0; hI < nh; hI++) { compared++; if (e2[hI] != c[r][j, hI]) mism++; }
                }
            }
        }
        Check("el-expressions-reproduce-quadratic-model-analogue", mism == 0,
            $"Cl(3,3): Q and c^rho of the builder equal the linearisation of the independently coded Euler-Lagrange expressions for [{string.Join(", ", ids)}] (plain and dual-frame backgrounds): {compared} entries, {mism} mismatches; each background solves the equations");
    }
    bool gaugeOk = true; var gaugeNotes = new List<string>();
    foreach (var (id, x) in memberAcc)
    {
        if (id.Contains("|Pal|")) continue;
        bool ok = x.ExpectInvariant ? x.GaugeViol == 0 && x.Leak == 0 && x.Diffeo == 0 : x.GaugeViol > 0 && x.OnlyMixedViolate && x.Diffeo == 0;
        if (!ok) { gaugeOk = false; gaugeNotes.Add(id); }
    }
    Check("members-linearised-gauge-invariance-as-classified", gaugeOk,
        $"for every analysed member of the bilinear family ({memberAcc.Count(x => !x.Key.Contains("|Pal|"))} cases) the pencil annihilates all gauge vectors of g and the 4 diffeomorphism vectors exactly when the member is classified invariant; the members with Gamma_T and the full spin connection fail only on mixed tangent-normal generators (as expected for a gauge-fixed order parameter). Failures: [{string.Join(", ", gaugeNotes)}]");
    bool res2Ok = memberAcc.Values.All(x => x.Acc.Get("all|res").Take(2).SequenceEqual(x.Acc.Get("all|res2").Take(2)));
    Check("residue-independent-of-null-covector", res2Ok, "residue inertia at the null covectors (1,1,0,0) and (5,3,4,0) agree for every member");
}

// ---------------------------------------------------------------------------------------------------------------
// 4. Einstein reduction on configurations pulled back from a 4D metric; cosmological and Holst-type terms
// ---------------------------------------------------------------------------------------------------------------
var einsteinTables = new List<object>();
var einsteinIndex = new Dictionary<string, (bool TorsionFreeSolves, bool OtherClassesVanish, int TorsionRank, Dictionary<string, string> Classes)>();
var cosmoTables = new List<object>();
if (controlsOk)
{
    (bool, bool, int, Dictionary<string, string>, object) EinsteinTest(Member m, int seed, bool withDual)
    {
        var alg = m.A; var rng = new Random(seed);
        int nw = m.WBl.Length, ng = m.GBl.Length;
        int[] eta = [1, -1, -1, -1];
        var pairs = new List<(int, int)>();
        for (int c = 0; c < 4; c++) for (int d = c + 1; d < 4; d++) pairs.Add((c, d));
        Cl Vec(long[] comp)
        {
            var x = new Cl();
            for (int a = 0; a < 4; a++)
            {
                if (comp[a] == 0) continue;
                x.AddTo(alg.TBit[a], new Gi(comp[a], 0));
                if (withDual) { var dm = alg.DualFrame(a); x.AddTo(dm.B, Alg.Unit(dm.Ph) * comp[a]); }
            }
            return x;
        }
        bool torsionFreeSolves = true, otherVanish = true;
        var lam = new Dictionary<string, Frac>(); var bad = new HashSet<string>(); var nonzero = new HashSet<string>(); var seen = new HashSet<string>();
        var otherNonzero = new HashSet<string>();
        var genericStatus = new Dictionary<string, bool>();
        long[,] lastE = new long[4, 4];
        for (int s = 0; s < 8; s++)
        {
            bool bianchi = s < 5;
            long[,] e; Frac det;
            do
            {
                e = new long[4, 4];
                for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) e[i, j] = rng.Next(-3, 4);
                var ef = new Frac[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) ef[i, j] = e[i, j];
                det = Frac.Det(ef);
            } while (det.IsZero);
            lastE = e;
            var jet = Jet.Empty();
            for (int mu = 0; mu < 4; mu++) jet.Th[mu] = Vec([e[mu, 0], e[mu, 1], e[mu, 2], e[mu, 3]]);
            for (int rho = 0; rho < 4; rho++) foreach (var (c, d) in pairs) jet.A[rho].AddTo(alg.TBit[c] | alg.TBit[d], new Gi(rng.Next(-2, 3), 0));
            var sym = new Cl[4, 4];
            for (int rho = 0; rho < 4; rho++) for (int mu = rho; mu < 4; mu++) { sym[rho, mu] = Vec([rng.Next(-2, 3), rng.Next(-2, 3), rng.Next(-2, 3), rng.Next(-2, 3)]); sym[mu, rho] = sym[rho, mu]; }
            for (int rho = 0; rho < 4; rho++) for (int mu = 0; mu < 4; mu++) jet.DTh[rho, mu] = sym[rho, mu].Add(jet.A[rho].Comm(alg, jet.Th[mu]), -1);
            // frame components R^{cd}_{rs}
            var rup = new long[4, 4, 4, 4];
            if (bianchi)
            {
                for (int t = 0; t < 2; t++)
                {
                    var ss = new long[4, 4];
                    for (int i = 0; i < 4; i++) for (int j = i; j < 4; j++) { ss[i, j] = rng.Next(-2, 3); ss[j, i] = ss[i, j]; }
                    for (int c = 0; c < 4; c++) for (int d = 0; d < 4; d++) for (int r = 0; r < 4; r++) for (int q2 = 0; q2 < 4; q2++)
                        rup[c, d, r, q2] += eta[c] * eta[d] * (ss[c, r] * ss[d, q2] - ss[c, q2] * ss[d, r]);
                }
            }
            else
            {
                foreach (var (c, d) in pairs) foreach (var (r, q2) in pairs) { long val = rng.Next(-2, 3); rup[c, d, r, q2] = val; rup[d, c, r, q2] = -val; rup[c, d, q2, r] = -val; rup[d, c, q2, r] = val; }
            }
            var f = new Cl[4, 4];
            for (int rho = 0; rho < 4; rho++) for (int sg = 0; sg < 4; sg++)
            {
                f[rho, sg] = new Cl();
                foreach (var (c, d) in pairs)
                {
                    long val = 0;
                    for (int r = 0; r < 4; r++) for (int q2 = 0; q2 < 4; q2++) val += rup[c, d, r, q2] * e[rho, r] * e[sg, q2];
                    f[rho, sg].AddTo(alg.TBit[c] | alg.TBit[d], new Gi(val, 0));
                }
            }
            jet.FOverride = f;
            var el = EL.Eval(m, jet);
            for (int i = 4 * nw; i < el.Length; i++) if (el[i] != 0) torsionFreeSolves = false;
            // Einstein tensor side
            var ric = new long[4, 4]; long scal = 0;
            for (int mm = 0; mm < 4; mm++) for (int a = 0; a < 4; a++) for (int q2 = 0; q2 < 4; q2++) ric[mm, a] += rup[mm, q2, a, q2];
            for (int mm = 0; mm < 4; mm++) scal += ric[mm, mm];
            var ef2 = new Frac[4, 4]; var id = new Frac[4, 4];
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { ef2[i, j] = e[i, j]; id[i, j] = i == j ? 1 : 0; }
            var inv = Frac.Solve(ef2, id)!; // inv[a, mu]
            var rhs = new Frac[4, 4];
            for (int mu = 0; mu < 4; mu++) for (int a = 0; a < 4; a++)
            {
                Frac sum = 0;
                for (int mm = 0; mm < 4; mm++) sum += inv[mm, mu] * (new Frac(2 * ric[mm, a] - (mm == a ? scal : 0), 2));
                rhs[mu, a] = det * sum;
            }
            for (int wI = 0; wI < nw; wI++)
            {
                int k = m.WBl[wI];
                string cls = $"degree{Alg.Deg(k)}-tangent{alg.TCount(k)}";
                int aIdx = -1;
                for (int a = 0; a < 4; a++) if (k == alg.TBit[a] || k == (alg.TMask ^ alg.TBit[a]) || (alg.NMask != 0 && k == (alg.NMask | alg.TBit[a]))) aIdx = a;
                for (int mu = 0; mu < 4; mu++)
                {
                    long val = el[mu * nw + wI];
                    if (aIdx < 0) { if (val != 0) { if (bianchi) { otherVanish = false; otherNonzero.Add(cls); } } continue; }
                    string key = (bianchi ? "" : "generic:") + cls;
                    seen.Add(key);
                    if (val != 0) nonzero.Add(key);
                    string lk = $"{key}|{aIdx}";
                    if (rhs[mu, aIdx].IsZero) { if (val != 0) bad.Add(key); continue; }
                    var ratio = (Frac)val / rhs[mu, aIdx];
                    if (!lam.TryGetValue(lk, out var cur)) lam[lk] = ratio; else if (cur != ratio) bad.Add(key);
                }
            }
        }
        var classes = new Dictionary<string, string>();
        foreach (var key in seen)
        {
            if (!nonzero.Contains(key)) classes[key] = "identically zero on all samples";
            else if (bad.Contains(key)) classes[key] = "non-zero, not proportional to the Einstein tensor";
            else classes[key] = "equals det(e) E^mu_m (Ric^m_a - (1/2) delta^m_a R) times [" + string.Join(", ", Enumerable.Range(0, 4).Select(a => lam.TryGetValue($"{key}|{a}", out var l) ? l.ToString() : "?")) + "] for a = 0..3";
        }
        // torsion rank: A = 0, F = 0, d theta = one antisymmetric basis element
        var rowsT = new List<long[]>(); long symViol = 0;
        {
            var baseJet = Jet.Empty();
            for (int mu = 0; mu < 4; mu++) baseJet.Th[mu] = Vec([lastE[mu, 0], lastE[mu, 1], lastE[mu, 2], lastE[mu, 3]]);
            var zf = new Cl[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) zf[i, j] = new Cl();
            baseJet.FOverride = zf;
            for (int rho = 0; rho < 4; rho++) for (int mu = rho; mu < 4; mu++) for (int a = 0; a < 4; a++)
            {
                var unit = new long[4]; unit[a] = 1;
                foreach (int sgn in rho == mu ? new[] { 1 } : new[] { 1, -1 })
                {
                    for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) baseJet.DTh[i, j] = new Cl();
                    baseJet.DTh[rho, mu] = Vec(unit);
                    if (rho != mu) baseJet.DTh[mu, rho] = Vec(unit).Scale(new Gi(sgn, 0));
                    var el = EL.Eval(m, baseJet);
                    var row = el.Skip(4 * nw).ToArray();
                    if (rho == mu || sgn == 1) { if (row.Any(x => x != 0)) symViol++; }
                    else rowsT.Add(row);
                }
            }
        }
        var cols = Enumerable.Range(0, 4 * ng).Where(cI => rowsT.Any(r => r[cI] != 0)).ToArray();
        var flat = new long[rowsT.Count * System.Math.Max(cols.Length, 1)];
        for (int r = 0; r < rowsT.Count; r++) for (int cI = 0; cI < cols.Length; cI++) flat[r * cols.Length + cI] = rowsT[r][cols[cI]];
        int torsionRank = cols.Length == 0 ? 0 : Lin.Rank(flat, rowsT.Count, cols.Length, new long[flat.Length]);
        if (symViol != 0) torsionFreeSolves = false;
        var report = new
        {
            member = m.Name, configuration = withDual ? "theta = (1 + phase Gamma_N) e^a gamma_a (tetrad and its dual frame), A in spin(1,3)" : "theta = e^a gamma_a, A in spin(1,3)", samples = "5 seeded configurations with a curvature of Riemann type (algebraic Bianchi identity holds) and 3 with a generic spin(1,3)-valued curvature; random invertible integer tetrads, random spin(1,3) connection, torsion-free first jets",
            connectionEquationsVanishOnTorsionFreeJets = torsionFreeSolves,
            torsionComponents = 24, rankOfTorsionToConnectionEquationMap = torsionRank, torsionFreeIsForced = torsionRank == 24,
            frameEquationsOutsideTangentDegree1And3VanishOnMetricConfigurations = otherVanish, nonVanishingOtherClasses = otherNonzero.ToArray(),
            frameEquationClasses = new SortedDictionary<string, string>(classes),
        };
        return (torsionFreeSolves, otherVanish, torsionRank, classes, report);
    }
    int seedCounter = 63700;
    foreach (var id in new[] { "Cl(1,3)|E|spin|V", "Cl(1,3)|H|spin|V", "Cl(1,3)|H|u|u", "Cl(3,3)|E|spinTN|V", "Cl(3,3)|E|spin|V", "Cl(3,3)|H|spin|V", "Cl(3,3)|E+H|spin|V", "Cl(3,3)|H|spin|V13", "Cl(3,3)|H|d12|d12", "Cl(3,3)|H|u|u",
        "Cl(7,7)|E|spinTN|V", "Cl(7,7)|E|spin|V", "Cl(7,7)|H|spin|V", "Cl(7,7)|E+H|spin|V", "Cl(7,7)|H|spin|V13", "Cl(7,7)|H|d12|d12", "Cl(7,7)|H|u|u",
        "Cl(3,3)|Om|spin|V+Vd@dual", "Cl(3,3)|Om+H|spin|V+Vd@dual", "Cl(3,3)|Om|even|odd@dual", "Cl(7,7)|Om|spin|V+Vd@plain", "Cl(7,7)|Om|spin|V+Vd@dual", "Cl(7,7)|Om+H|spin|V+Vd@dual", "Cl(7,7)|Om|even|odd@dual", "Cl(7,7)|Om+H|even|odd@dual" })
    {
        var (tf, ov, tr, cls, rep) = EinsteinTest(memberDefs[id], seedCounter++, memberDual.Contains(id));
        einsteinIndex[id] = (tf, ov, tr, cls);
        einsteinTables.Add(rep);
    }
    bool Einstein(string id, string cls) => einsteinIndex[id].Classes.TryGetValue(cls, out var s) && s.StartsWith("equals");
    bool ZeroCls(string id, string cls) => einsteinIndex[id].Classes.TryGetValue(cls, out var s) && s.StartsWith("identically zero");
    bool eOk = new[] { "Cl(1,3)|E|spin|V", "Cl(3,3)|E|spinTN|V", "Cl(3,3)|E|spin|V", "Cl(7,7)|E|spinTN|V", "Cl(7,7)|E|spin|V" }.All(id =>
        einsteinIndex[id].TorsionFreeSolves && einsteinIndex[id].OtherClassesVanish && einsteinIndex[id].TorsionRank == 24 && Einstein(id, "degree1-tangent1") && Einstein(id, "generic:degree1-tangent1"));
    Check("einstein-reduction-E-members", eOk,
        "members with the tangent volume element (reduced algebra, or full spin algebra with Gamma_T fixed): on configurations pulled back from a 4D metric the connection equations hold iff the torsion vanishes (rank 24 of 24), all normal/mixed/internal components of the equations vanish identically, and the frame equation equals a non-zero constant times det(e) x Einstein tensor (also for a generic curvature): exactly the vacuum Einstein equation");
    bool hOk = new[] { "Cl(1,3)|H|spin|V", "Cl(3,3)|H|spin|V", "Cl(7,7)|H|spin|V" }.All(id =>
        einsteinIndex[id].TorsionFreeSolves && einsteinIndex[id].OtherClassesVanish && einsteinIndex[id].TorsionRank == 24 && ZeroCls(id, "degree1-tangent1"));
    Check("einstein-reduction-H-degree1-is-empty", hOk,
        "the spin-invariant Holst-type member with theta in degree 1: torsion is still forced to vanish (rank 24), but on torsion-free metric configurations the frame equation vanishes identically (algebraic Bianchi identity): no equation on the metric at all");
    bool uOk = new[] { "Cl(1,3)|H|u|u", "Cl(3,3)|H|u|u", "Cl(7,7)|H|u|u", "Cl(3,3)|H|spin|V13", "Cl(7,7)|H|spin|V13", "Cl(3,3)|H|d12|d12", "Cl(7,7)|H|d12|d12" }.All(id =>
        einsteinIndex[id].TorsionFreeSolves && einsteinIndex[id].OtherClassesVanish && einsteinIndex[id].TorsionRank == 24 && ZeroCls(id, "degree1-tangent1")
        && einsteinIndex[id].Classes.Where(kv => !kv.Key.StartsWith("generic:")).All(kv => kv.Value.StartsWith("identically zero")));
    Check("einstein-reduction-unit-insertion-members-empty", uOk,
        "every member with the unit insertion (W = degree 1 + 3 with spin; g = W = degree 1 + 2; g = W = u): on metric configurations torsion is forced to vanish (rank 24) and then ALL frame equations vanish identically, including the degree-3 component: no equation on the metric. (A mid-run conjecture that the degree-3 component would impose the Einstein equation was wrong: the wedge antisymmetrises, and [gamma_mu, Gamma gamma_a] has degree 4, not 2.)");
    string dcls3 = "degree3-tangent1", dcls7 = "degree11-tangent1";
    bool omOk = new[] { ("Cl(3,3)|Om|spin|V+Vd@dual", dcls3), ("Cl(3,3)|Om|even|odd@dual", dcls3), ("Cl(7,7)|Om|spin|V+Vd@dual", dcls7), ("Cl(7,7)|Om|even|odd@dual", dcls7) }.All(x =>
        einsteinIndex[x.Item1].TorsionFreeSolves && einsteinIndex[x.Item1].OtherClassesVanish && einsteinIndex[x.Item1].TorsionRank == 24 && Einstein(x.Item1, "degree1-tangent1") && Einstein(x.Item1, x.Item2)
        && Einstein(x.Item1, "generic:degree1-tangent1"));
    bool omPlain = ZeroCls("Cl(7,7)|Om|spin|V+Vd@plain", "degree1-tangent1") && einsteinIndex["Cl(7,7)|Om|spin|V+Vd@plain"].TorsionRank == 0;
    Check("einstein-reduction-Omega-dual-frame-members", omOk && omPlain,
        "members tr(Omega theta theta F) with theta in degree 1 + degree (n-3) (spin-invariant; also invariant under the even part of u with theta odd): on configurations theta = (1 + phase Gamma_N) e^a gamma_a pulled back from a 4D metric, torsion is forced to vanish (rank 24), the degree-1 and the dual-frame components of the frame equation each equal a non-zero constant times det(e) x Einstein tensor (also for generic curvature), and every other component vanishes: exactly the vacuum Einstein equation. Without the dual-frame part (plain theta = e) the same action imposes nothing (torsion map rank 0)");

    // cosmological-type terms
    foreach (var alg in new[] { alg13, alg33, alg77 })
    {
        var rng = new Random(63790 + alg.N);
        var ins = new List<(string, int)> { ("1", 0), ("Omega", alg.Full) };
        if (alg.TMask != alg.Full) { ins.Add(("Gamma_T", alg.TMask)); ins.Add(("Gamma_N", alg.NMask)); }
        Cl Quartic(Cl[] th)
        {
            var p = new Cl();
            for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) for (int c = 0; c < 4; c++) for (int d = 0; d < 4; d++)
            {
                int e = QuadModel.Eps[a, b, c, d];
                if (e != 0) p = p.Add(th[a].Mul(alg, th[b]).Mul(alg, th[c]).Mul(alg, th[d]), e);
            }
            return p;
        }
        var rows = new List<object>();
        var tangentVals = new List<(Cl P, long Det)>(); var vVals = new List<Cl>(); var uVals = new List<Cl>(); var dVals = new List<Cl>();
        for (int s = 0; s < 5; s++)
        {
            var e = new long[4, 4]; var ef = new Frac[4, 4];
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { e[i, j] = rng.Next(-3, 4); ef[i, j] = e[i, j]; }
            var th = new Cl[4];
            for (int mu = 0; mu < 4; mu++) { th[mu] = new Cl(); for (int a = 0; a < 4; a++) th[mu].AddTo(alg.TBit[a], new Gi(e[mu, a], 0)); }
            tangentVals.Add((Quartic(th), (long)Frac.Det(ef).Num));
            var thV = new Cl[4];
            for (int mu = 0; mu < 4; mu++) { thV[mu] = new Cl(); for (int a = 0; a < alg.N; a++) thV[mu].AddTo(1 << a, new Gi(rng.Next(-3, 4), 0)); }
            vVals.Add(Quartic(thV));
            // tetrad plus an independent dual frame
            var thD = new Cl[4];
            for (int mu = 0; mu < 4; mu++)
            {
                thD[mu] = new Cl();
                for (int a = 0; a < 4; a++) { thD[mu].AddTo(alg.TBit[a], new Gi(e[mu, a], 0)); if (alg.NMask != 0) { var dm = alg.DualFrame(a); thD[mu].AddTo(dm.B, Alg.Unit(dm.Ph) * rng.Next(-3, 4)); } }
            }
            dVals.Add(Quartic(thD));
            if (alg.Dim <= 64)
            {
                var thU = new Cl[4];
                for (int mu = 0; mu < 4; mu++) { thU[mu] = new Cl(); for (int b = 0; b < alg.Dim; b++) thU[mu].AddTo(b, Alg.Unit(alg.F(b).Ph) * rng.Next(-2, 3)); }
                uVals.Add(Quartic(thU));
            }
        }
        foreach (var (name, mask) in ins)
        {
            Gi Tr(Cl p) => p.C.TryGetValue(mask, out var x) ? x * alg.Sign(mask, mask) : Gi.Zero;
            var tv = tangentVals.Select(x => (Tr(x.P), x.Det)).ToArray();
            string onTangent;
            if (tv.All(x => x.Item1.IsZero)) onTangent = "zero";
            else
            {
                var first = tv.First(x => x.Det != 0);
                var kRe = new Frac(first.Item1.Re, first.Det); var kIm = new Frac(first.Item1.Im, first.Det);
                bool prop = tv.All(x => (Frac)x.Item1.Re == kRe * (Frac)x.Det && (Frac)x.Item1.Im == kIm * (Frac)x.Det);
                onTangent = prop ? $"({kRe}) + ({kIm}) i times det(e)" : "non-zero, not proportional to det(e)";
            }
            rows.Add(new
            {
                insertion = name, term = $"eps tr({name} theta theta theta theta)",
                onTangentTetrads = onTangent,
                zeroOnDegree1ThetaSamples = vVals.All(p => Tr(p).IsZero),
                zeroOnTetradPlusIndependentDualFrameSamples = dVals.All(p => Tr(p).IsZero),
                valuesOnTetradPlusDualFrameAreReal = dVals.All(p => Tr(p).Im == 0), valuesOnTetradPlusDualFrameAreImaginary = dVals.All(p => Tr(p).Re == 0),
                zeroOnDenseRandomUnitaryThetaSamples = uVals.Count == 0 ? (bool?)null : uVals.All(p => Tr(p).IsZero),
            });
        }
        cosmoTables.Add(new { algebra = alg.Name, evidence = "computed-sampled (5 seeded configurations of each kind)", rows });
    }
}

// ---------------------------------------------------------------------------------------------------------------
// 5. What is missing: kinetic terms for the internal fields. Signs of the simplest F^F term.
// ---------------------------------------------------------------------------------------------------------------
var ffTables = new List<object>();
var ffIndex = new Dictionary<string, long[]>();
var invariantFormCounts = new List<object>();
if (controlsOk)
{
    var geo13 = new Geo(1, 3);
    long[] YmResidue(int[] signs)
    {
        if (signs.Length == 0) return [0, 0, 0];
        var gd = YangMills.Build(geo13, signs, 0, 1);
        var acc = new Acc();
        Engine.Analyze(gd, new Plan(), acc);
        return acc.Get("R|actual|all");
    }
    foreach (var alg in new[] { alg33, alg77 })
    {
        int tauN = alg.NAx.Where(a => alg.G.Sigma(a) < 0).Aggregate(0, (x, a) => x | (1 << a));
        int tauNpos = alg.NAx.Where(a => alg.G.Sigma(a) > 0).Aggregate(0, (x, a) => x | (1 << a));
        int tauFull = alg.G.NegMask;
        long B0(int j) { var f = alg.F(j); var p = alg.Mul(f, f); return -Alg.Unit(p.Ph).Re; }
        long BTheta(int j)
        {
            var f = alg.F(j); long s = 0;
            for (int mu = 0; mu < 4; mu++) { var g = Alg.E(alg.TBit[mu]); var p = alg.Mul(alg.Mul(alg.Mul(g, f), g), f); s += -alg.EtaT(mu) * Alg.Unit(p.Ph).Re; }
            return s;
        }
        long BTau(int j, int tau)
        {
            if (tau == 0) return B0(j);
            var f = alg.F(j); var t = Alg.E(tau);
            var p = alg.Mul(alg.Mul(alg.Mul(f, t), f), t); // tau^-1 = sign(tau,tau) tau
            return -Alg.Unit(p.Ph).Re * alg.Sign(tau, tau);
        }
        var forms = new (string Name, Func<int, long> F)[]
        {
            ("trace form B0 = -Re tr(XY)", B0),
            ("frame-twisted form -Re eta^{mu nu} tr(theta_mu X theta_nu Y) at the background", BTheta),
            ("B0(X, tau_N- Y tau_N-^-1), tau_N- = product of the negative normal directions (extra structure)", j => BTau(j, tauN)),
            ("B0(X, tau_N+ Y tau_N+^-1), tau_N+ = product of the positive normal directions (extra structure)", j => BTau(j, tauNpos)),
            ("B0(X, tau Y tau^-1), tau = product of all negative directions (Cartan involution of u, extra structure)", j => BTau(j, tauFull)),
        };
        var rows = new List<object>();
        foreach (var (cls, pred) in new (string, Func<int, bool>)[] { ("TT spin(1,3)", j => alg.AType(j) == "TT"), ("TN mixed", j => alg.AType(j) == "TN"), ("NN internal spin(N)", j => alg.AType(j) == "NN"), ("non-spin part of u", j => alg.AType(j) == "X") })
            foreach (bool compact in new[] { true, false })
            {
                var bl = alg.Blades(j => pred(j) && (B0(j) > 0) == compact);
                var counts = new SortedDictionary<string, long[]>();
                for (int fi = 0; fi < forms.Length; fi++)
                {
                    var f = forms[fi].F;
                    long[] c = [bl.LongCount(j => f(j) > 0), bl.LongCount(j => f(j) < 0), bl.LongCount(j => f(j) == 0)];
                    counts[forms[fi].Name] = c;
                    ffIndex[$"{alg.Name}|{cls}|{(compact ? "c" : "nc")}|{fi}"] = c;
                }
                rows.Add(new { generatorClass = cls, compactUnderTraceForm = compact, generators = bl.Length, signCountsPlusMinusZero = counts });
            }
        // off-diagonal insertion forms on the internal algebra
        var nn = alg.Blades(j => alg.AType(j) == "NN");
        long offDiag = 0;
        foreach (int m in new[] { alg.Full, alg.TMask, alg.NMask })
            foreach (int x in nn) foreach (int y in nn) if ((x ^ y ^ m) == 0) offDiag++;
        var nnSigns = nn.Select(j => (int)B0(j)).ToArray();
        var nnTau = nn.Select(j => (int)BTau(j, tauN)).ToArray();
        long[] r0 = YmResidue(nnSigns), rTau = YmResidue(nnTau);
        ffIndex[$"{alg.Name}|ymNN|B0"] = r0; ffIndex[$"{alg.Name}|ymNN|tau"] = rTau;
        ffIndex[$"{alg.Name}|offdiag"] = [offDiag];
        ffTables.Add(new
        {
            algebra = alg.Name, normalSignature = $"({alg.NAx.Count(a => alg.G.Sigma(a) > 0)},{alg.NAx.Count(a => alg.G.Sigma(a) < 0)})",
            simplestTerm = "Int <F ^ *F> with * the Hodge star of the frame metric; at the flat background this is Yang-Mills in (1,3) with the chosen form on the algebra",
            signTable = rows,
            insertionFormsOnInternalAlgebra = new { insertions = "Omega, Gamma_T, Gamma_N", nonZeroEntriesOfTrInsertionXY = offDiag },
            internalYangMillsResidue = new { traceForm = r0, wrongSignTraceForm = System.Math.Min(r0[0], r0[1]), cartanTwistedForm = rTau, wrongSignCartanTwisted = System.Math.Min(rTau[0], rTau[1]), engine = "Phase636 YangMills.Build + Engine.Analyze, signature (1,3)" },
        });
        int[] tt = alg.Blades(j => alg.AType(j) == "TT"), spin = Deg(alg, 2);
        int cNN = nn.Length == 0 ? 0 : Family.InvariantSymmetricFormCount(alg, nn, nn);
        int cTT = Family.InvariantSymmetricFormCount(alg, tt, tt);
        int cSpin = Family.InvariantSymmetricFormCount(alg, spin, spin);
        int cSpinUnderTN = Family.InvariantSymmetricFormCount(alg, spin, tt.Concat(nn).ToArray());
        ffIndex[$"{alg.Name}|forms"] = [cNN, cTT, cSpin, cSpinUnderTN];
        invariantFormCounts.Add(new { algebra = alg.Name, evidence = "computed-full (signed union-find on the invariance equations, exact)", onInternalSpinN_underSpinN = cNN, onSpinT_underSpinT = cTT, onSpin_underSpin = cSpin, onSpin_underSpinTplusSpinN = cSpinUnderTN });
    }
    long[] c77 = ffIndex["Cl(7,7)|NN internal spin(N)|c|0"], nc77 = ffIndex["Cl(7,7)|NN internal spin(N)|nc|0"];
    long[] c77th = ffIndex["Cl(7,7)|NN internal spin(N)|c|1"], nc77th = ffIndex["Cl(7,7)|NN internal spin(N)|nc|1"];
    long[] c77tau = ffIndex["Cl(7,7)|NN internal spin(N)|c|2"], nc77tau = ffIndex["Cl(7,7)|NN internal spin(N)|nc|2"];
    long[] fc = ffIndex["Cl(7,7)|forms"];
    long[] ymB0 = ffIndex["Cl(7,7)|ymNN|B0"], ymTau = ffIndex["Cl(7,7)|ymNN|tau"];
    bool ffOk = c77[0] == 21 && nc77[1] == 24 && c77th[0] == 21 && nc77th[1] == 24 && fc[0] == 1 && fc[1] == 2 && fc[2] == 1
        && System.Math.Min(ymB0[0], ymB0[1]) == 42 && System.Math.Max(ymB0[0], ymB0[1]) == 48 && System.Math.Min(ymTau[0], ymTau[1]) == 0 && ymTau[0] + ymTau[1] == 90
        && ffIndex["Cl(7,7)|offdiag"][0] == 0 && c77tau[0] == 21 && nc77tau[0] == 24;
    Check("ff-term-internal-signs", ffOk,
        $"internal spin(6,4): 21 compact generators (trace form +) and 24 non-compact (-); the frame-twisted form gives the same signs; tr(Omega/Gamma_T/Gamma_N X Y) vanishes on it; the space of spin(6,4)-invariant symmetric forms on spin(6,4) is {fc[0]}-dimensional (spin(1,3): {fc[1]}; spin(7,7): {fc[2]}; spin(7,7) under spin(1,3)+spin(6,4): {fc[3]}), so every invariant F^F term gives the compact and non-compact internal parts opposite signs: Yang-Mills residue {Tri(ymB0)} (42 wrong-sign under the best overall sign). With a Cartan-involution twist (extra structure) the residue is {Tri(ymTau)}: both parts get the same sign, none is removed");
}

// ---------------------------------------------------------------------------------------------------------------
// 6. Verdicts, predictions, output
// ---------------------------------------------------------------------------------------------------------------
long[] Res(string id) => memberAcc.TryGetValue(id, out var x) ? x.Acc.Get("all|res") : [0, 0, 0];
long One(string id, string key) => memberAcc.TryGetValue(id, out var x) ? x.Acc.One("all|" + key) : -1;
long[] AT(string id, string ty) => memberAcc.TryGetValue(id, out var x) ? x.Acc.Get($"all|a|{ty}", 4) : [0, 0, 0, 0];
long[] HT(string id, string ty) => memberAcc.TryGetValue(id, out var x) ? x.Acc.Get($"all|h|{ty}", 2) : [0, 0];
bool Def2(long[] r) => r[0] + r[1] == 2 && System.Math.Min(r[0], r[1]) == 0;

if (controlsOk)
{
    // structural checks on the Cl(7,7) members (these record what was found; they are not tuned)
    var e1 = "Cl(7,7)|E|spinTN|V";
    Check("gu-E-reduced-algebra-is-gravity-plus-nothing", Def2(Res(e1)) && AT(e1, "TT")[0] - AT(e1, "TT")[2] == 24 && AT(e1, "NN")[3] == 180 && HT(e1, "hN")[1] == 40,
        $"Cl(7,7), E term, g = spin(1,3)+spin(6,4), theta in R^(7,7): 24 spin(1,3) components determined, 180 internal components drop out, 40 tangent-normal frame components absent, residue {Tri(Res(e1))}: linearised gravity and nothing else");
    var h1 = "Cl(7,7)|H|spin|V";
    Check("gu-H-spin-invariant-member-has-no-dynamics", Res(h1)[0] + Res(h1)[1] == 0,
        $"Cl(7,7), unique spin(7,7)-invariant member: residue {Tri(Res(h1))}; connection: {One(h1, "rankQ")} determined, {One(h1, "aDrop")} drop out, {One(h1, "aMultiplier")} multipliers; frame components absent from the quadratic action: {One(h1, "hDrop")} of 56; generic kernel {memberAcc[h1].Acc.Get("all|inH|3")[2]} of {memberAcc[h1].Qm.Na + memberAcc[h1].Qm.Nh}");
}

if (controlsOk)
{
    var om = "Cl(7,7)|Om|spin|V+Vd@dual"; var omE = "Cl(7,7)|Om|even|odd@dual"; var pal = "Cl(7,7)|Pal|spin|V";
    Check("gu-Omega-dual-frame-spin77-invariant-member-is-gravity-only",
        Def2(Res(om)) && memberAcc[om].GaugeViol == 0 && memberAcc[om].Diffeo == 0 && AT(om, "TT")[0] - AT(om, "TT")[2] == 24 && AT(om, "TN")[0] - AT(om, "TN")[2] == 160 && AT(om, "NN")[2] - AT(om, "NN")[3] == 180,
        $"Cl(7,7), S = Int eps Re(-i tr(Omega theta theta F)), g = spin(7,7) (91), theta in degree 1 + degree 11 (378), background theta = dx^mu (gamma_mu + f_(N u mu)): all 91 gauge generators (including the 40 mixed ones) and 4 diffeomorphisms annihilated; 24 spin(1,3) + 160 mixed connection components determined, 180 internal spin(6,4) components are Lagrange multipliers (algebraic constraints on degree-11 frame components, no kinetic term); frame components absent from the quadratic action {One(om, "hDrop")} of 1512; residue {Tri(Res(om))}: definite, 2 modes (linearised gravity), nothing else propagates");
    Check("gu-even-unitary-extension-is-indefinite", System.Math.Min(Res(omE)[0], Res(omE)[1]) > 0 && memberAcc[omE].GaugeViol == 0,
        $"Cl(7,7), same term with g = even part of u(64,64) (8192) and theta in the odd part (8192): invariant (0 violations over 8192 generators), residue {Tri(Res(omE))}: wrong-sign simple roots return as soon as the connection leaves spin(7,7)");
    bool palOk = memberAcc.ContainsKey(pal) && memberAcc[pal].GaugeViol == 0 && memberAcc[pal].Diffeo == 0 && Def2(Res(pal)) && HT(pal, "hN")[1] == 0;
    Check("palatini-hand-linearisation-validated-gravity-only", palOk,
        $"hand-linearised non-polynomial Palatini action e E E F with the full spin(7,7) connection: with the one free constant fixed by a single mixed generator the model is annihilated by all 91 gauge generators and the diffeomorphisms; residue {Tri(Res(pal))}: gravity only; the 40 tangent-normal frame components enter the quadratic action but only as pure gauge (generic kernel {(memberAcc.ContainsKey(pal) ? memberAcc[pal].Acc.Get("all|inH|3")[2] : -1)})");
}

bool allPassed = checks.All(c => c.Passed);
string terminalStatus = !controlsOk ? "internal-control-failed"
    : !allPassed ? "completion-study-complete-with-failed-checks-see-output"
    : "completion-study-complete-spin-invariant-frame-completion-gives-gravity-only-no-internal-dynamics";

object predictions = !controlsOk ? new { note = "not evaluated" } : BuildPredictions();
object BuildPredictions()
{
    string Held(bool b) => b ? "held" : "refuted";
    var h = "Cl(7,7)|H|spin|V"; var e1 = "Cl(7,7)|E|spinTN|V"; var e2 = "Cl(7,7)|E|spin|V"; var eh = "Cl(7,7)|E+H|spin|V"; var ehR = "Cl(7,7)|E+H|spinTN|V"; var u = "Cl(7,7)|H|u|u";
    bool p4 = AT(h, "TT")[0] - AT(h, "TT")[2] == 24 && AT(h, "TN")[0] - AT(h, "TN")[2] == 60 && AT(h, "TN")[3] == 100 && AT(h, "NN")[3] == 180 && Res(h)[0] + Res(h)[1] == 0;
    bool p5 = Def2(Res(e1)) && HT(e1, "hN")[1] == 40 && AT(e1, "NN")[3] == 180 && AT(e2, "TN")[0] - AT(e2, "TN")[2] == 160 && HT(e2, "hN")[1] == 40;
    long[] reh = Res(eh);
    bool p6a = (reh[0] == 14 && reh[1] == 8) || (reh[0] == 8 && reh[1] == 14) || (reh[0] == 10 && reh[1] == 12) || (reh[0] == 12 && reh[1] == 10);
    bool p6b = Def2(Res(ehR));
    return new object[]
    {
        new { prediction = "P1 control: Q invertible on 24; eliminated form = Fierz-Pauli; antisymmetric part in the kernel; residue definite rank 2; null kernel 12", outcome = Held(checks.Where(c => c.Id.StartsWith("control-ec")).All(c => c.Passed)) },
        new { prediction = "P2 theta in degree 1, g = spin(p,q), p+q > 4: Omega insertions vanish, the only invariant member is the Holst-type one, E invariant only under spin(T)+spin(N)", outcome = Held(checks.First(c => c.Id == "family-spin-degree1-only-holst-type-invariant").Passed) },
        new { prediction = "P3 g = u: W must be the whole algebra; only the unit insertion is invariant; g = degree 1+2 does not preserve degree 1", outcome = Held(checks.First(c => c.Id == "family-unitary-only-unit-insertion-invariant").Passed) },
        new { prediction = "P4 H with spin(7,7): 24 TT determined, mixed 60 determined + 100 dropping out, 180 internal dropping out, eliminated form identically zero (residue rank 0)", outcome = Held(p4) + $": TT determined {AT(h, "TT")[0] - AT(h, "TT")[2]}, TN determined {AT(h, "TN")[0] - AT(h, "TN")[2]} / drop {AT(h, "TN")[3]}, NN drop {AT(h, "NN")[3]}, residue {Tri(Res(h))}" },
        new { prediction = "P5 E with reduced algebra = control + nothing; with spin(7,7) and Gamma_T fixed the 160 mixed components are determined and normal theta drops out", outcome = Held(p5) + $": residue {Tri(Res(e1))}; mixed determined {AT(e2, "TN")[0] - AT(e2, "TN")[2]}; normal frame absent {HT(e2, "hN")[1]}" },
        new { prediction = "P6 (guess) E + beta H with spin(7,7), Gamma_T fixed: tangent-normal frame components become Maxwell-like with signs following the (6,4) normal metric, residue (2+12, 8) or (2+8, 12) up to sign pattern; with the reduced algebra just gravity", outcome = (p6a && p6b ? "held" : p6b ? "first half refuted, second half held" : "refuted") + $": E+H spin(7,7) residue {Tri(reh)}, E+2H {Tri(Res("Cl(7,7)|E+2H|spin|V"))}, E-H {Tri(Res("Cl(7,7)|E-H|spin|V"))}; reduced algebra {Tri(Res(ehR))}" },
        new { prediction = "P7 (guess, low) g = W = u(64,64): residue rank 0, many Lagrange multipliers", outcome = (Res(u)[0] + Res(u)[1] == 0 && One(u, "aMultiplier") > 0 ? "held" : Res(u)[0] + Res(u)[1] == 0 ? "partly: residue rank 0 but no multipliers" : "refuted") + $": residue {Tri(Res(u))}, multipliers {One(u, "aMultiplier")}, determined {One(u, "rankQ")}, drop out {One(u, "aDrop")}" },
        new { prediction = "P8 on metric configurations E gives exactly vacuum Einstein, H gives no metric equation; cosmological term only with Gamma_T", outcome = Held(checks.First(c => c.Id == "einstein-reduction-E-members").Passed && checks.First(c => c.Id == "einstein-reduction-H-degree1-is-empty").Passed) + " for theta in degree 1 (cosmological table in output). Not covered by the prediction: with theta in degree 1 + degree 11 and the dual-frame background, tr(Omega theta theta F) and tr(Omega theta^4) are spin(7,7)-invariant and non-zero (see notAnticipatedBeforeRun)" },
        new { prediction = "P9 F^F term: compact 21 / non-compact 24 internal generators get opposite signs under every invariant form (1-dimensional space); a Cartan involution makes both positive", outcome = Held(checks.First(c => c.Id == "ff-term-internal-signs").Passed) },
    };
}

var proc = Process.GetCurrentProcess();
var common = new
{
    phaseId = "phase637-frame-dependent-first-order-action-completion",
    terminalStatus,
    checksPassed = checks.Count(c => c.Passed),
    checksTotal = checks.Count,
    promotedPhysicalMassClaimCount = 0,
    nature = "A construction of this repository in the spirit of the April 2021 draft (dynamical frame doing the curvature contraction, on 4D spacetime). It is NOT the draft's theory and makes no claim about measured quantities.",
    conventions = new
    {
        clifford = "Cl(p,q): e_a^2 = +1 for a < p, -1 otherwise; f_J = phase e_J real basis of the H-anti-self-adjoint elements (Phase630/632); tr(1) = 1",
        tangent = "Cl(7,7): tangent (1,3) = span(e0; e7, e8, e9), normal (6,4) = span(e1..e6; e10..e13). Cl(3,3): tangent = span(e0; e3, e4, e5), normal (2,0) = span(e1, e2). Cl(1,3): all four",
        action = "S = Int d^4x eps^{mu nu rho sigma} Re sum c tr(m1 theta_mu m2 theta_nu m3 F_{rho sigma}), F = dA + A^A, gauge: delta A = d lambda + [A, lambda], delta theta = [theta, lambda]",
        background = "theta = dx^mu gamma_mu, A = 0",
        quadratic = "L2 = (1/2) a^T Q a + h^T c^rho d_rho a; pencil H(k) = [[Q, C(k)], [C(k)^T, 0]]",
        criterion = "Phase636 residue criterion applied to the pencil: R = d/dt H(k0 + t n) restricted to ker H(k0), k0 null; equal to the Phase636 residue form of the eliminated symbol form when Q is invertible (verified on the control)",
        inertiaOrder = "(n+, n-, n0)",
    },
    predictions,
    notAnticipatedBeforeRun = new[]
    {
        "A spin(7,7)-invariant polynomial member with Einstein reduction exists: tr(Omega theta theta F) with theta in degree 1 + degree 11 and a background whose degree-11 part carries the normal volume element (found only after a wrong mid-run conjecture about the degree-3 component failed its check; no prediction was recorded for it).",
        "With g enlarged to the even part of u(64,64) that member is still invariant but its residue is indefinite (2304, 2304).",
        "In the spin-invariant member the 180 internal spin(6,4) connection components are Lagrange multipliers rather than dropping out (P4/P5 expected them to drop out, which holds only for theta in degree 1).",
    },
    elapsedSeconds = sw.Elapsed.TotalSeconds,
    peakWorkingSetMb = proc.PeakWorkingSet64 / (1024.0 * 1024.0),
};
var full = new
{
    common.phaseId, common.terminalStatus, common.checksPassed, common.checksTotal, common.promotedPhysicalMassClaimCount, common.nature, common.conventions,
    checks = checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToArray(),
    control = controlTable,
    consistentPairs = pairTables,
    family = familyTables,
    members = memberTables,
    palatiniHandModel = palatiniNote,
    einsteinReduction = einsteinTables,
    cosmologicalTerms = cosmoTables,
    quadraticCurvatureTerm = new { signTables = ffTables, invariantFormCounts },
    common.predictions, common.notAnticipatedBeforeRun, common.elapsedSeconds, common.peakWorkingSetMb,
};
var summary = new
{
    common.phaseId, common.terminalStatus, common.checksPassed, common.checksTotal, common.promotedPhysicalMassClaimCount, common.nature,
    checks = checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToArray(),
    memberVerdicts = memberBrief,
    palatiniHandModel = palatiniNote,
    common.predictions, common.notAnticipatedBeforeRun, common.elapsedSeconds, common.peakWorkingSetMb,
};
string outDir = Path.Combine("studies", "phase637_frame_dependent_first_order_action_completion_001", "output");
if (!Directory.Exists("studies")) outDir = "output";
Directory.CreateDirectory(outDir);
var opts = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
File.WriteAllText(Path.Combine(outDir, "frame_dependent_first_order_action_completion.json"), JsonSerializer.Serialize(full, opts));
File.WriteAllText(Path.Combine(outDir, "frame_dependent_first_order_action_completion_summary.json"), JsonSerializer.Serialize(summary, opts));
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => c.Passed)}/{checks.Count}");
return controlsOk ? 0 : 1;
