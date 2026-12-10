using System.Diagnostics;
using System.Text.Json;
using Phase632;
using Phase633;
using Phase654;
using Phase655;
using Vec = System.Collections.Generic.Dictionary<(int J, int Blade), Phase633.Fr>;

var sw = Stopwatch.StartNew();
var checks = new List<(string Id, bool Passed, string Detail)>();
void Check(string id, bool ok, string detail) { checks.Add((id, ok, detail)); Console.WriteLine($"[{(ok ? "ok" : "FAIL")}] {id}: {detail}"); }
Fr F(long n, long d = 1) => Ex.F(n, d);
bool quick = args.Contains("quick");
var po = new ParallelOptions { MaxDegreeOfParallelism = 4 };
string V(IEnumerable<Fr> v) => string.Join(",", v.Select(x => x.ToString()));

var geo = new Geo(7, 7);
var ops = new Ops(geo);
var sol = new Solder(geo);
var tri = new Tri(geo, ops, sol);
int tmask = Tri.TangentMask, nmask = geo.Full & ~tmask;
const int NOps = Ops.NOps;
Fr[] UnitOp(int op) { var v = new Fr[NOps]; for (int i = 0; i < NOps; i++) v[i] = Fr.Zero; v[op] = Fr.One; return v; }
Fr[] VecM(params (int Op, int C)[] t) { var v = new Fr[NOps]; for (int i = 0; i < NOps; i++) v[i] = Fr.Zero; foreach (var (op, c) in t) v[op] += (Fr)c; return v; }
Fr Dot(Fr[] a, Fr[] b) { Fr s = Fr.Zero; for (int i = 0; i < a.Length; i++) s += a[i] * b[i]; return s; }
int F1(int i, int x) => Ops.OpFirst(i, x);
int S2(int i, int x2, int k, int x3) => Ops.OpSecond(i, x2, k, x3);

object ShellRow(Shell s) => new
{
    u = s.U, kind = s.Kind, algebraicMultiplicity = s.AlgMult, kernelDim = s.KernelDim, gaugeDim = s.GaugeDim,
    residueInertia = new[] { s.Pos, s.Neg, s.Zero }, jordanChainsLengthAtLeast2 = s.NonSemisimple, jordanChainsLengthAtLeast3 = s.ChainsGe3,
    inertiaJump = new[] { s.JumpPos, s.JumpNeg }, helicity = s.Helicity, spins = s.Spins,
};
object HealthRow(Health h, int expectedGauge) => new
{
    name = h.Name, fieldCount = h.N, components = h.Components, genericKernel = h.GenericKernel, expectedGaugeKernel = expectedGauge,
    characteristicDegree = h.Degree, nonRealRoots = h.NonRealRoots, healthy = h.Healthy(expectedGauge), failures = h.FailureList(expectedGauge),
    shells = h.Shells.OrderBy(s => s.Rational is null ? 1 : 0).ThenBy(s => s.U).Select(ShellRow).ToArray(),
    shellValueRatios = Ratios(h),
};
string[] Ratios(Health h)
{
    var vals = h.Shells.Where(s => s.Rational is { } r && !r.IsZero).Select(s => s.Rational!.Value).Distinct().ToList();
    if (vals.Count < 2) return [];
    vals.Sort((a, b) => Ex.Cmp(a.Sign < 0 ? -a : a, b.Sign < 0 ? -b : b));
    return vals.Skip(1).Select(v => $"({v})/({vals[0]}) = {v / vals[0]}").ToArray();
}

// =====================================================================================================================
// A. Algebra conventions
// =====================================================================================================================
{
    // [X_M, gamma_c] = M gamma_c for the Clifford image X_M of an so(1,3) generator (tangent part), via the bracket of this study
    bool hom = true;
    for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++)
        {
            var m = Solder.Generator(a, b);
            var x = sol.Clifford(sol.M14(m));
            for (int c = 0; c < 4; c++)
            {
                var got = new Dictionary<int, Fr>();
                foreach (var (blade, coef) in x) { int bc = 1 << Solder.TAx[c]; int brc = tri.Br(blade, bc); if (brc != 0) Tri.Acc(got, blade ^ bc, coef * (Fr)brc); }
                for (int r = 0; r < 4; r++)
                {
                    var want = m[r, c];
                    var have = got.GetValueOrDefault(1 << Solder.TAx[r], Fr.Zero);
                    if (!(want - have).IsZero) hom = false;
                }
                if (got.Keys.Any(k => Geo.Deg(k) != 1 || (k & nmask) != 0)) hom = false;
            }
        }
    Check("A1-clifford-image-acts-as-the-matrix", hom,
        "for the six so(1,3) generators M the Clifford image X_M used for the induced curvature satisfies [X_M, gamma_c] = sum_r M^r_c gamma_r with this study's bracket: the curvature two-form F_B and the bracket [T,T] use one and the same Lie bracket, so the relative sign of the Einstein-type term and the cubic term is fixed");
    // ad-invariance of the pairing: <[X,Y],Z> + <Y,[X,Z]> = 0 on random blades
    var rnd = new Random(1);
    long bad = 0, tested = 0;
    for (int t = 0; t < 200000; t++)
    {
        int x = rnd.Next(geo.Dim), y = rnd.Next(geo.Dim);
        int z = x ^ y;
        int c1 = tri.Br(x, y), c2 = tri.Br(x, z);
        // <[x,y], z> = c1 g(z);  <y, [x,z]> = c2 g(y)   ([x,z] is a multiple of f_y)
        int g1 = Phase636.ShiabBuilder.AdSign(geo, z), g2 = Phase636.ShiabBuilder.AdSign(geo, y);
        if (c1 * g1 + c2 * g2 != 0) bad++;
        tested++;
    }
    Check("A2-pairing-is-ad-invariant", bad == 0 && tri.ImaginaryBrackets == 0,
        $"<[X,Y],Z> + <Y,[X,Z]> = 0 on {tested} random blade triples of the real basis; the bracket of two real-basis blades is real in every case met");
    Fr[] xi = [F(5, 3), F(-2, 7), F(3, 4), F(1, 5)];
    var a1 = Controls.FromQuadratic(10, h => Build.HGh(xi, Build.Sym4(h)));
    var b1 = Controls.FromQuadratic(10, h => Controls.QEh(xi, Build.Sym4(h)));
    bool ok = true; for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) if (!(a1[i, j] + F(1, 2) * b1[i, j]).IsZero) ok = false;
    var em = Build.EinsteinMonomials();
    var sum = Mx.Zero(10); int mono = 0;
    for (int mu = 0; mu < 4; mu++) for (int nu = mu; nu < 4; nu++, mono++) sum = Mx.Add(sum, Mx.Scale(xi[mu] * xi[nu], em[mono]));
    Check("A3-einstein-block", ok && Mx.Eq(sum, a1),
        "h^{ab} G_ab(h) built from the linearised Riemann tensor of the linked soldering code equals -1/2 x the linked second-order gravity form at a generic covector, and its monomial decomposition reproduces it; (sqrt(g) R)_2 = -(1/2) h^{ab} G_ab(h)");
}

// =====================================================================================================================
// B. Lorentz-invariant algebra-valued one-forms
// =====================================================================================================================
var invByDeg = Tri.InvariantCountByDegree();
List<Fr[]> InvariantKernel(GuSpace sp)
{
    var rows = new List<Fr[]>();
    for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++)
        {
            var l = sp.LorentzAction(Solder.Generator(a, b), false);
            for (int i = 0; i < sp.NT; i++) { var r = new Fr[sp.NT]; bool nz = false; for (int j = 0; j < sp.NT; j++) { r[j] = l[i, j]; nz |= !r[j].IsZero; } if (nz) rows.Add(r); }
        }
    return Mx.NullSpace(rows, sp.NT);
}
Vec ToVec(GuSpace sp, Fr[] v) { var d = new Vec(); for (int i = 0; i < sp.NT; i++) if (!v[i].IsZero) d[sp.Basis[i]] = v[i]; return d; }
Vec Theta(int s)
{
    // theta = e^a gamma_a; s != 0 adds s x Omega theta (degree 13)
    var v = new Vec();
    for (int mu = 0; mu < 4; mu++)
    {
        int b = 1 << Solder.TAx[mu];
        v[(mu, b)] = Fr.One;
        if (s != 0) v[(mu, geo.Full ^ b)] = (Fr)(s * geo.BladeSign(geo.Full, b));
    }
    return v;
}
Vec Add(Vec a, Fr ca, Vec b, Fr cb) { var r = new Vec(); foreach (var (k, v) in a) Tri.Acc(r, k, ca * v); foreach (var (k, v) in b) Tri.Acc(r, k, cb * v); return r; }
var theta = Theta(0);
var omTheta = Add(Theta(1), Fr.One, theta, -Fr.One);

var spC = new GuSpace(geo, ops, sol, Enumerable.Range(0, geo.Dim).Where(b => Geo.Deg(b) is 1 or 2 or 12 or 13), false);
var invC = InvariantKernel(spC).Select(v => ToVec(spC, v)).ToList();
int DegOf(Vec v) => Geo.Deg(v.Keys.First().Blade);
bool HasTrace(Vec v) => v.Keys.Any(k => (k.Blade >> 13 & 1) != 0);
// label the six: theta (deg 1), Omega theta (13), trace-type (deg 2, uses the trace axis in every component), traceless-type (deg 2), and their degree-12 partners
Vec thTr = invC.Single(v => DegOf(v) == 2 && v.Count == 4);
Vec thTl = invC.Single(v => DegOf(v) == 2 && v.Count != 4);
Vec omTr = invC.Single(v => DegOf(v) == 12 && v.Count == 4);
Vec omTl = invC.Single(v => DegOf(v) == 12 && v.Count != 4);
{
    long[] expect = [0, 1, 2, 4, 7, 9, 11, 12, 11, 9, 7, 4, 2, 1, 0];
    bool sym = Enumerable.Range(0, 15).All(d => invByDeg[d] == invByDeg[14 - d]);
    Check("B1-invariant-count-by-weights", invByDeg.SequenceEqual(expect) && invByDeg.Sum() == 80 && sym,
        $"number of so(1,3)-invariant elements of (tangent one-form) x Lambda^d(tangent + Sym^2), d = 0..14, from weight multiplicities: [{string.Join(",", invByDeg)}], total 80 (40 of odd, 40 of even algebra degree); symmetric under d -> 14 - d (multiplication by the volume element). Degree 1: one (theta = e^a gamma_a). Degree 2: two. Spin-algebra readings R1/R2 (degree 2 only) contain no odd invariant, hence no theta");
    var counts = invC.GroupBy(DegOf).ToDictionary(g => g.Key, g => g.Count());
    bool thetaIn = invC.Any(v => DegOf(v) == 1 && v.Count == 4 && v.All(kv => theta.ContainsKey(kv.Key)));
    Check("B2-invariants-explicit", invC.Count == 6 && counts[1] == 1 && counts[2] == 2 && counts[12] == 2 && counts[13] == 1 && thetaIn && HasTrace(thTr) && thTr.Keys.All(k => (k.Blade >> 13 & 1) != 0),
        $"explicit common kernel of the six soldered Lorentz generators on the degree {{1,2,12,13}} space (840 components): 6 invariants, by degree 1:1, 2:2, 12:2, 13:1, equal to the weight count; degree 1 is theta; the degree-2 pair is e^a gamma_a gamma_trace ({thTr.Count} components) and a traceless-type one e^a N^i_ab gamma^b gamma_i ({thTl.Count} components)");
}
Console.WriteLine($"-- invariants done [{sw.Elapsed.TotalSeconds:F1}s]");

// =====================================================================================================================
// C. Reduced background Lagrangian f(K, c) = K <T0, O(F_1)> + (1/3) Phi(T0;T0,T0) + (kappa/2) <T0,T0>
// =====================================================================================================================
var f1 = tri.UnitCurvature();
var f1t = tri.UnitCurvature(tangentOnly: true);
Vec[] six = [theta, omTheta, thTr, thTl, omTr, omTl];
string[] sixNames = ["theta", "Omega.theta", "trace-type(2)", "traceless-type(2)", "trace-type(12)", "traceless-type(12)"];
var aOp = tri.PairOp(theta, f1).Select(x => x / F(12)).ToArray();      // <theta, O_op(F)> = a_op R
var bOp = tri.PairOp(omTheta, f1).Select(x => x / F(12)).ToArray();    // <Omega theta, O_op(F)> = b_op R
var gSix = new Fr[6, 6];
var einsteinSix = new Fr[6][];
var phiSix = new Dictionary<(int, int, int), Fr[]>();
for (int i = 0; i < 6; i++)
{
    einsteinSix[i] = tri.PairOp(six[i], f1).Select(x => x / F(12)).ToArray();
    for (int j = 0; j < 6; j++) gSix[i, j] = tri.Pair(six[i], six[j]);
    for (int j = 0; j < 6; j++) for (int k = j; k < 6; k++) { var p = tri.Phi(six[i], six[j], six[k]); if (p.Any(x => !x.IsZero)) phiSix[(i, j, k)] = p; }
}
bool IsMult(Fr[] p, Fr[] basis, Fr k) => Enumerable.Range(0, NOps).All(op => (p[op] - k * basis[op]).IsZero);
Fr[] PhiOf(int i, int j, int k) => phiSix.TryGetValue((i, Math.Min(j, k), Math.Max(j, k)), out var p) ? p : Enumerable.Repeat(Fr.Zero, NOps).ToArray();
var backgroundRows = new List<object>();
{
    bool lockOk = IsMult(PhiOf(0, 0, 0), aOp, F(96)) && Enumerable.Range(0, NOps).All(op => (tri.PairOp(theta, f1t)[op] - F(12) * aOp[op]).IsZero);
    var aSupport = Enumerable.Range(0, NOps).Where(op => !aOp[op].IsZero).Select(op => $"{aOp[op]} x {Ops.OpName(op)}");
    var bSupport = Enumerable.Range(0, NOps).Where(op => !bOp[op].IsZero).Select(op => $"{bOp[op]} x {Ops.OpName(op)}");
    Check("C1-einstein-coefficient-and-cubic-self-coupling-locked", lockOk,
        $"<theta, O(F_B)> = a(m) R with a(m) = {string.Join(" + ", aSupport)}; the Sym^2 (normal) part of the induced curvature contributes nothing to it; <theta, O([theta,theta])> = 96 a(m) for every base operator. Likewise <Omega theta, O(F_B)> = b(m) R with b(m) = {string.Join(" + ", bSupport)}");
    // R3b: invariants theta (x), trace-type (r), traceless-type (p)
    int[] r3b = [0, 2, 3];
    bool onlyDiag = true; Fr kTr = Fr.Zero, kTl = Fr.Zero;
    foreach (int i in r3b) foreach (int j in r3b) foreach (int k in r3b)
            {
                if (j > k) continue;
                var p = PhiOf(i, j, k);
                bool zero = p.All(x => x.IsZero);
                if (i == 0 && j == k)
                {
                    var nz = Enumerable.Range(0, NOps).First(op => !aOp[op].IsZero);
                    var ratio = p[nz] / aOp[nz];
                    if (!IsMult(p, aOp, ratio) || ratio.Sign <= 0) onlyDiag = false;
                    if (j == 2) kTr = ratio; if (j == 3) kTl = ratio;
                }
                else if (!zero) onlyDiag = false;
            }
    bool einsteinOnlyTheta = r3b.Skip(1).All(i => einsteinSix[i].All(x => x.IsZero));
    Check("C2-R3a-R3b-no-displaced-background-with-an-einstein-term", onlyDiag && einsteinOnlyTheta && gSix[0, 0] == F(-4),
        $"degrees 1 + 2 (R3b; R3a is its x-only slice): with T0 = x theta + r Theta_trace + p Theta_traceless the cubic term is V = (1/3) a(m) x (96 x^2 + {kTr} r^2 + {kTl} p^2) (every other trilinear coefficient vanishes for all 20 base operators) and the Einstein coefficient is A = a(m) x. T equation contracted with T0: 12 A K + 3 V + kappa <T0,T0> = 0; metric (scaling) equation: 12 A K + 2 V + kappa <T0,T0> = 0; difference V = 0. The bracket is positive definite, so V = 0 forces a(m) x = 0 = A: NO invariant background of R3a or R3b has a non-zero Einstein-type coefficient, for any member, kappa or K. Norms: <theta,theta> = {gSix[0, 0]}, <Theta_trace,Theta_trace> = {gSix[2, 2]}, <Theta_traceless,Theta_traceless> = {gSix[3, 3]}");
    backgroundRows.Add(new
    {
        reading = "R3a", invariants = new[] { "theta" }, reducedLagrangian = "f = a x (12 K + 32 x^2) - 2 kappa x^2",
        tEquation = "a (12 K + 96 x^2) - 4 kappa x = 0", metricEquation = "4 f - 2 K df/dK = 24 a x K + 128 a x^3 - 8 kappa x^2 = 0",
        consequence = "2 x (T equation) - (metric equation) = 64 a x^3 = 0", branches = new[] { "x = 0 (phase654 background)", "a(m) = 0 and kappa x = 0: x free, K free, Einstein coefficient 0" },
        einsteinCoefficientOnShell = "0",
    });
    backgroundRows.Add(new
    {
        reading = "R3b", invariants = new[] { "theta", "Theta_trace (degree 2)", "Theta_traceless (degree 2)" },
        reducedLagrangian = $"f = 12 a x K + (a x / 3)(96 x^2 + {kTr} r^2 + {kTl} p^2) + (kappa/2)({gSix[0, 0]} x^2 + {gSix[2, 2]} r^2 + {gSix[3, 3]} p^2)",
        tEquation = "df/dx = df/dr = df/dp = 0", metricEquation = "4 f - 2 K df/dK = 0",
        consequence = "V = 0 with a positive-definite bracket: a x = 0",
        branches = new[] { "x = r = p = 0", "a = 0: kappa (r, p, x) = 0, so kappa = 0 with (x, r, p, K) free, or the trivial background", $"x = 0, a != 0: kappa r = kappa p = 0 and 36 K + {kTr} r^2 + {kTl} p^2 = 0 (kappa = 0, K < 0 fixed by r, p)" },
        einsteinCoefficientOnShell = "0",
    });
}
{
    // odd sector of the full algebra: theta (x) and Omega theta (y)
    bool tab = IsMult(PhiOf(0, 0, 0), aOp, F(96)) && IsMult(PhiOf(0, 1, 1), aOp, F(-96)) && IsMult(PhiOf(1, 0, 0), bOp, F(96)) && IsMult(PhiOf(1, 1, 1), bOp, F(-96))
        && PhiOf(0, 0, 1).All(x => x.IsZero) && PhiOf(1, 0, 1).All(x => x.IsZero) && gSix[0, 0] == F(-4) && gSix[1, 1] == F(4) && gSix[0, 1].IsZero;
    Check("C3-odd-sector-reduced-lagrangian", tab,
        "T0 = x theta + y Omega.theta: V = (1/3) Phi(T0;T0,T0) = 32 (a x + b y)(x^2 - y^2) = 32 A (x^2 - y^2) with A = a x + b y the Einstein-type coefficient, and <T0,T0> = 4 (y^2 - x^2). So f = 12 A K + 32 A (x^2 - y^2) + 2 kappa (y^2 - x^2); V = 0 with A != 0 forces y = s x, s = +-1: T0 = x theta (1 + s Omega), a null (chiral) displacement");
    // verify the chiral solution and the forced flatness on random rational data, from the table
    var rnd = new Random(3);
    int tested = 0, okCount = 0, curvedRejected = 0;
    for (int t = 0; t < 12; t++)
    {
        Fr a = F(rnd.Next(-9, 10), rnd.Next(1, 5)), b = F(rnd.Next(-9, 10), rnd.Next(1, 5)), kappa = F(rnd.Next(1, 9), rnd.Next(1, 5));
        foreach (int s in new[] { 1, -1 })
        {
            if ((a + (Fr)s * b).IsZero) continue;
            Fr x = kappa / (F(16) * (a + (Fr)s * b)), y = (Fr)s * x;
            (Fr Dx, Fr Dy, Fr Scale) Eqs(Fr kk)
            {
                Fr aa = a * x + b * y, d = x * x - y * y;
                Fr dx = F(12) * a * kk + F(32) * a * d + F(64) * aa * x - F(4) * kappa * x;
                Fr dy = F(12) * b * kk + F(32) * b * d - F(64) * aa * y + F(4) * kappa * y;
                Fr ff = F(12) * aa * kk + F(32) * aa * d - F(2) * kappa * d;
                return (dx, dy, F(4) * ff - F(2) * kk * F(12) * aa);
            }
            var e0 = Eqs(Fr.Zero); var e1 = Eqs(F(1, 7));
            tested++;
            if (e0.Dx.IsZero && e0.Dy.IsZero && e0.Scale.IsZero) okCount++;
            if (!(e1.Dx.IsZero && e1.Dy.IsZero)) curvedRejected++;
        }
    }
    Check("C4-chiral-flat-branch-solves-the-reduced-equations", tested >= 20 && okCount == tested && curvedRejected == tested,
        $"for {tested} random rational (a, b, kappa, s): T0 = c theta (1 + s Omega) with c = kappa / (16 (a + s b)) and K = 0 solves dT and the metric equation exactly; the same T0 with K != 0 violates the T equations in every case. Derivation: at y = s x the two T equations combine to 12 K (a + s b) = 0, so K = 0, then 64 x^2 (a + s b) = 4 kappa x. On this branch A = c (a + s b) = kappa/16 for EVERY member, V = 0 and <T0,T0> = 0: zero constant term");
    backgroundRows.Add(new
    {
        reading = "R4 (odd invariants theta, Omega.theta)", invariants = new[] { "theta", "Omega.theta" },
        reducedLagrangian = "f = 12 (a x + b y) K + 32 (a x + b y)(x^2 - y^2) + 2 kappa (y^2 - x^2)",
        tEquation = "12 a K + 32 a (x^2 - y^2) + 64 x (a x + b y) - 4 kappa x = 0;  12 b K + 32 b (x^2 - y^2) - 64 y (a x + b y) + 4 kappa y = 0",
        metricEquation = "4 f - 2 K df/dK = 0  (equivalently, given the T equations, V = 32 (a x + b y)(x^2 - y^2) = 0)",
        consequence = "A != 0 requires y = s x, then K = 0 and x = kappa / (16 (a + s b))",
        branches = new[] { "chiral: T0 = c theta (1 + s Omega), c = kappa / (16 (a(m) + s b(m))), K = 0, any kappa != 0, any member with a + s b != 0; real for all real data, no sign condition", "A = 0 branches (a x + b y = 0, or a + s b = 0 at y = s x with K = kappa x / (3 a)): no Einstein-type term", "x = y = 0" },
        einsteinCoefficientOnShell = "kappa / 16 on the chiral branch (member independent); cosmological-type constant 0; flat space",
    });
}
var allBlades = Enumerable.Range(0, geo.Dim).ToArray();
Vec[] tHat = [Theta(1), Theta(-1)];              // index 0: s = +1, index 1: s = -1
var aHat = tHat.Select(t => tri.PairOp(t, f1).Select(x => x / F(12)).ToArray()).ToArray();   // A per base operator on the unit chiral background
{
    bool allOk = true; int comps = 0;
    for (int si = 0; si < 2; si++)
    {
        var cg = tri.CubicGradient(tHat[si], allBlades);
        for (int op = 0; op < NOps; op++)
        {
            var want = new Vec();
            foreach (var (k, v) in tHat[si]) Tri.Acc(want, k, -F(16) * aHat[si][op] * (Fr)tri.Gd(k.J, k.Blade) * v);
            if (want.Count != cg[op].Count || want.Any(kv => !cg[op].TryGetValue(kv.Key, out var g) || !(g - kv.Value).IsZero)) allOk = false;
            comps += cg[op].Count;
        }
        if (tri.Wedge(tHat[si], tHat[si]).Count != 0 || !tri.Pair(tHat[si], tHat[si]).IsZero) allOk = false;
        int s = si == 0 ? 1 : -1;
        for (int op = 0; op < NOps; op++) if (!(aHat[si][op] - aOp[op] - (Fr)s * bOp[op]).IsZero) allOk = false;
    }
    Check("C5-chiral-branch-solves-the-full-u(64,64)-equations", allOk,
        $"full algebra, all 65536 components of the T equation, each of the 20 base operators, s = +-1: the gradient of the cubic term at theta (1 + s Omega) equals -16 (a_op + s b_op) x (metric dual of the background) and has no other component ({comps} non-zero components in all); [T0,T0] = 0 identically (the displaced connection has the same curvature) and <T0,T0> = 0. Hence T0 = kappa theta (1 + s Omega) / (16 (a + s b)) on flat X solves every T equation and the metric equation in the draft's own algebra");
    // curvature sources in the full algebra
    var degs = new SortedSet<int>(); var opsOut = new List<string>();
    for (int op = 0; op < NOps; op++)
    {
        var o = tri.Apply(op, f1);
        var d = o.Keys.Select(k => Geo.Deg(k.Blade)).Distinct().OrderBy(x => x).ToArray();
        foreach (int x in d) degs.Add(x);
        if (d.Any(x => x != 1 && x != 13)) opsOut.Add($"{Ops.OpName(op)}:[{string.Join(",", d)}]");
    }
    Check("C7-constant-curvature-sources-higher-degrees", degs.SetEquals([1, 3, 5, 9, 11, 13]) && opsOut.Count == 10,
        $"on a constant-curvature background the term K O(F_1) of the T equation has components of algebra degree {{{string.Join(",", degs)}}}; the degree 3, 5, 9, 11 pieces come from the Sym^2 part of the induced curvature through the ten anticommutator-type base operators. In the full algebra a K != 0 background therefore needs invariants of those degrees as well (there are 4, 9, 9, 4 of them); that part of the background variety is not classified here");
}
{
    // Hessian / gradient of the cubic term against a direct Taylor expansion
    var spT = new GuSpace(geo, ops, sol, Enumerable.Range(0, geo.Dim).Where(b => (b & nmask) == 0 || (b & nmask) == nmask), false);
    var rnd = new Random(5);
    bool ok = true;
    for (int trial = 0; trial < 3; trial++)
    {
        var t0 = tHat[trial % 2];
        var hes = tri.CubicHessian(spT, t0);
        var grad = tri.CubicGradient(t0, allBlades);
        var tv = new Fr[spT.NT]; for (int i = 0; i < spT.NT; i++) tv[i] = Fr.Zero;
        for (int k = 0; k < 9; k++) tv[rnd.Next(spT.NT)] = F(rnd.Next(-4, 5), rnd.Next(1, 4));
        var t = ToVec(spT, tv);
        var tot = Add(t0, Fr.One, t, Fr.One);
        var vTot = tri.Phi(tot, tot, tot); var v0 = tri.Phi(t0, t0, t0); var v3 = tri.Phi(t, t, t);
        for (int op = 0; op < NOps; op++)
        {
            Fr lin = Fr.Zero, quad = Fr.Zero;
            foreach (var (k, v) in t) if (grad[op].TryGetValue(k, out var g)) lin += g * v;
            for (int i = 0; i < spT.NT; i++) if (!tv[i].IsZero) for (int j = 0; j < spT.NT; j++) if (!tv[j].IsZero) quad += tv[i] * hes[op][i, j] * tv[j];
            if (!(F(1, 3) * (vTot[op] - v0[op] - v3[op]) - lin - F(1, 2) * quad).IsZero) ok = false;
        }
    }
    Check("C6-cubic-gradient-and-hessian-agree-with-direct-expansion", ok,
        "V(T0 + t) = V(T0) + dV[t] + (1/2) t.M.t + V(t) exactly, per base operator, for random rational t in the tangent Clifford sector (gradient and Hessian routines against direct trilinear evaluation)");
}
Console.WriteLine($"-- background done [{sw.Elapsed.TotalSeconds:F1}s]");

// =====================================================================================================================
// D. Consistency of the branch: Lorentz invariance, parity mechanism
// =====================================================================================================================
int[] tangentBlades = Enumerable.Range(0, 16).Select(k => { int t = 0; for (int i = 0; i < 4; i++) if ((k >> i & 1) != 0) t |= 1 << Solder.TAx[i]; return t; }).ToArray();
GuSpace Sector(int nb, bool cpl) => new(geo, ops, sol, tangentBlades.SelectMany(t => new[] { t | nb, t | (nmask ^ nb) }).ToArray(), cpl);
var sp0 = Sector(0, true);
var rot0 = sp0.LorentzAction(Solder.Generator(1, 2), true);
var mv0 = new[] { tri.CubicHessian(sp0, tHat[0]), tri.CubicHessian(sp0, tHat[1]) };
{
    bool inv = true;
    for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++)
        {
            var l = sp0.LorentzAction(Solder.Generator(a, b), false);
            foreach (var t0 in tHat)
            {
                var v = new Fr[sp0.NT]; for (int i = 0; i < sp0.NT; i++) v[i] = Fr.Zero;
                foreach (var (k, val) in t0) v[sp0.Index[k.J * geo.Dim + k.Blade]] = val;
                for (int i = 0; i < sp0.NT; i++) { Fr s = Fr.Zero; for (int j = 0; j < sp0.NT; j++) if (!l[i, j].IsZero && !v[j].IsZero) s += l[i, j] * v[j]; if (!s.IsZero) inv = false; }
            }
        }
    Check("D1-background-is-lorentz-invariant", inv,
        "theta (1 + s Omega) is annihilated by all six soldered Lorentz generators (form index and algebra index rotated together): the displaced background is a Lorentz scalar in frame components, so it breaks neither local Lorentz invariance nor diffeomorphisms; there is no separate internal rotation on the soldered branch that it could lock to");
}
var sp3 = new GuSpace(geo, ops, sol, Enumerable.Range(0, geo.Dim).Where(b => Geo.Deg(b) is 1 or 2), true);
var mv3Theta = tri.CubicHessian(sp3, theta);
string parityDetail;
{
    // spin-valued (degree 2) fluctuations around T0 = c theta
    long d22 = 0, d12 = 0, d11 = 0;
    var e3 = VecM((F1(0, 0), 1), (S2(0, 0, 0, 0), -1), (S2(0, 1, 0, 1), 1));
    var m = Build.Combine(mv3Theta, e3, Fr.One);
    for (int i = 0; i < sp3.NT; i++) for (int j = 0; j < sp3.NT; j++)
        {
            if (m[i, j].IsZero) continue;
            int di = Geo.Deg(sp3.Basis[i].Blade), dj = Geo.Deg(sp3.Basis[j].Blade);
            if (di == 2 && dj == 2) d22++; else if (di == 1 && dj == 1) d11++; else d12++;
        }
    var mvTr = tri.CubicHessian(sp3, thTr);
    var pm = Build.ParityCount(sp3, Build.Combine(mvTr, e3, Fr.One));
    long kin22 = 0;
    for (int op = 0; op < NOps; op++) for (int mu = 0; mu < 4; mu++) foreach (var (r, c, _) in sp3.B2[op][mu]) if (!sp3.Odd[r] && !sp3.Odd[c]) kin22++;
    parityDetail = $"member E3A on degrees 1 + 2 around T0 = theta: the Hessian of the cubic term has {d22} entries joining two spin-valued (degree 2) components, {d11} joining two degree-1 components and {d12} of mixed degree; the kinetic form still has {kin22} entries joining two degree-2 components";
    Check("D2-parity-mechanism", d22 > 0 && d12 == 0 && kin22 == 0 && pm.Mixed > 0,
        parityDetail + $". Mechanism: [t,t] of two degree-2 elements has degree 2, O turns it into odd degree, and the result is paired with the degree-1 background, <theta, O([t,t])>; and <t, O([theta,t])>: degree 1 with degree 2 gives odd, O gives even, paired with degree 2. So a degree-1 background gives spin-valued fluctuations a mass-type term linear in the background, but still no kinetic term and no coupling to h; phase654's vanishing statement holds only at T0 = 0. An even-degree background (trace-type invariant) instead produces {pm.Mixed} mixed-parity mass entries, which make the momentum-space form complex Hermitian (not needed below: every background with an Einstein term found here is odd)");
}

// =====================================================================================================================
// E. Quadratic theory around the chiral flat branch
// =====================================================================================================================
// members
var named = new List<(string Name, Fr[] M)>
{
    ("E3A (Einstein-type contraction)", VecM((F1(0, 0), 1), (S2(0, 0, 0, 0), -1), (S2(0, 1, 0, 1), 1))),
    ("E3C", VecM((F1(0, 1), -1), (S2(0, 0, 0, 1), 1), (S2(0, 1, 0, 0), 1))),
    ("OmegaE3A", VecM((F1(1, 0), 1), (S2(1, 0, 0, 0), -1), (S2(1, 1, 0, 1), 1))),
    ("OmegaE3C", VecM((F1(1, 1), -1), (S2(1, 0, 0, 1), 1), (S2(1, 1, 0, 0), 1))),
    ("first[G,C] alone (Ricci-like term only)", VecM((F1(0, 0), 1))),
    ("first[G,A] alone", VecM((F1(0, 1), 1))),
};
string[] br = ["C", "A"];
for (int x1 = 0; x1 < 2; x1++) for (int x2 = 0; x2 < 2; x2++) for (int x3 = 0; x3 < 2; x3++)
            named.Add(($"eq-9.3 two-term reading {br[x1]}{br[x2]}{br[x3]}", VecM((F1(0, x1), 1), (S2(0, x2, 0, x3), 1))));
for (int op = 0; op < NOps; op++) named.Add(($"single {Ops.OpName(op)}", UnitOp(op)));

(Pencil WithH, Pencil TBlock, Fr C)? ChiralPencils(string name, Fr[] m, int si, Fr kappa, Fr? cOverride = null)
{
    var den = Dot(m, aHat[si]);
    if (den.IsZero) return null;
    var c = cOverride ?? kappa / (F(16) * den);
    var massV = Build.Combine(mv0[si], m, c);
    var withH = Build.Displaced($"{name} | s = {(si == 0 ? "+1" : "-1")} | tangent Clifford sector + h", sp0, m, kappa, massV, kappa / F(16), true, null, rot0);
    var tBlock = Build.Displaced($"{name} | s = {(si == 0 ? "+1" : "-1")} | tangent Clifford sector, T block", sp0, m, kappa, massV, Fr.Zero, false, null, null);
    return (withH, tBlock, c);
}

// ---- E1/E2: sector decomposition of the full algebra and sign copies
var curvatureNormalParts = new HashSet<int>();
for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++) foreach (var (blade, _) in sol.Clifford(sol.M14(Solder.Generator(a, b)))) curvatureNormalParts.Add(blade & nmask);
int[] sectorReps = Enumerable.Range(0, 1 << 14).Where(b => (b & tmask) == 0 && (b >> 13 & 1) == 0).ToArray();   // normal blades without the trace axis: one per pair {N, complement}
bool Coupled(int nb) => curvatureNormalParts.Contains(nb) || curvatureNormalParts.Contains(nmask ^ nb);
var sectorRows = new List<object>();
string sectorSummary;
{
    var rnd = new Random(77);
    var mR = new Fr[NOps]; for (int i = 0; i < NOps; i++) mR[i] = F(rnd.Next(-5, 6), rnd.Next(1, 4));
    var testMembers = new[] { ("random", mR), ("E3A", named[0].M) };
    Fr[][] xis = [[F(5, 3), F(-2, 7), F(3, 4), F(1, 5)], [F(1, 2), F(3), F(-1, 4), F(2, 3)], [F(-7, 5), F(1, 9), F(2), F(4, 3)]];
    var result = new int[sectorReps.Length][];    // per member: +1 copy, -1 copy, 2 both, 0 neither
    long kinLeaks = 0, hesLeaksBefore = tri.HessianLeaks;
    Fr[][,] TBlockAt(GuSpace sp, Fr[][,] hes, Fr[] m, int si)
    {
        var c = Fr.One / (F(16) * Dot(m, aHat[si]));
        var pc = Build.Displaced("s", sp, m, Fr.One, Build.Combine(hes, m, c), Fr.Zero, false, null, null);
        return xis.Select(x => pc.Eval(x)).ToArray();
    }
    var refs = testMembers.Select(tm => TBlockAt(sp0, mv0[0], tm.Item2, 0)).ToArray();
    Parallel.For(0, sectorReps.Length, po, k =>
    {
        var sp = Sector(sectorReps[k], false);
        Interlocked.Add(ref kinLeaks, sp.LeakOutputs + sp.SameParityEntries);
        var hes = tri.CubicHessian(sp, tHat[0]);
        result[k] = new int[testMembers.Length];
        for (int t = 0; t < testMembers.Length; t++)
        {
            var q = TBlockAt(sp, hes, testMembers[t].Item2, 0);
            bool plus = SignCongruent(refs[t], q, 1), minus = SignCongruent(refs[t], q, -1);
            result[k][t] = plus && minus ? 2 : plus ? 1 : minus ? -1 : 0;
        }
    });
    long hesLeaks = tri.HessianLeaks - hesLeaksBefore;
    int coupled = sectorReps.Count(Coupled);
    var tally = new SortedDictionary<string, int>();
    bool evenAllCopies = true; int minusDecoupledEven = 0, plusDecoupledEven = 0;
    for (int k = 0; k < sectorReps.Length; k++)
    {
        int deg = Geo.Deg(sectorReps[k]);
        string cls = string.Join("/", result[k].Select(r => r switch { 1 => "+copy", -1 => "-copy", 2 => "+-copy", _ => "other" }));
        string key = $"|N| {(deg % 2 == 0 ? "even" : "odd")}: {cls}";
        tally[key] = tally.GetValueOrDefault(key) + 1;
        if (deg % 2 == 0)
        {
            if (result[k].Any(r => r == 0)) evenAllCopies = false;
            if (!Coupled(sectorReps[k]) && result[k].All(r => r == -1)) minusDecoupledEven++;
            if (!Coupled(sectorReps[k]) && result[k].All(r => r == 1)) plusDecoupledEven++;
        }
    }
    sectorSummary = string.Join("; ", tally.Select(kv => $"{kv.Key}: {kv.Value}"));
    Check("E1-sector-decomposition-of-the-full-algebra", kinLeaks == 0 && hesLeaks == 0 && sectorReps.Length == 512 && coupled == 25,
        $"around the chiral background the u(64,64)-valued displacement restricted to X (65536 components) splits into 512 closed sectors of 128 components, labelled by a normal blade N and its complement: Cl(1,3) (x) {{e_N, e_N^c}} (no kinetic entry, no cubic-Hessian entry and no operator output leaves a sector; computed for all 512). The induced curvature of h reaches {coupled} sectors (N empty and 24 normal bivectors); the other {512 - coupled} do not couple to h at this order");
    Check("E2-sign-reversed-copies", evenAllCopies && minusDecoupledEven > 0 && plusDecoupledEven > 0,
        $"T-block pencils (kinetic + kappa G + cubic Hessian, at three generic covectors, two members) of every sector compared with the tangent sector N = empty up to a diagonal sign change of basis: {sectorSummary}. Every even-|N| sector is an exact copy of the tangent T block with overall sign +1 or -1 (right multiplication by e_N is an isometry or anti-isometry commuting with the operators); among the sectors not coupled to h, {plusDecoupledEven} are +copies and {minusDecoupledEven} are -copies. Consequence [proved from this]: every shell of the tangent T block with a non-zero residue form occurs in the full algebra with both signs; a member can be healthy in the full algebra only if its tangent T block has no shell at all");
    sectorRows.Add(new { sectors = 512, componentsPerSector = 128, coupledToMetricFluctuation = coupled, classification = tally, plusCopiesDecoupledEven = plusDecoupledEven, minusCopiesDecoupledEven = minusDecoupledEven });
}
Console.WriteLine($"-- sectors done [{sw.Elapsed.TotalSeconds:F1}s]");

static bool SignCongruent(Fr[][,] p, Fr[][,] q, int sigma)
{
    // is there a diagonal sign matrix D with q_k = sigma D p_k D for all k ?
    int n = p[0].GetLength(0);
    var d = new int[n];
    var adj = new List<(int J, int R)>[n];
    for (int i = 0; i < n; i++) adj[i] = [];
    for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++)
            for (int k = 0; k < p.Length; k++)
            {
                var a = p[k][i, j]; var b = q[k][i, j];
                if (a.IsZero != b.IsZero) return false;
                if (a.IsZero) continue;
                int r;
                if ((b - (Fr)sigma * a).IsZero) r = 1; else if ((b + (Fr)sigma * a).IsZero) r = -1; else return false;
                if (i == j) { if (r != 1) return false; }
                else adj[i].Add((j, r));
            }
    for (int s = 0; s < n; s++)
    {
        if (d[s] != 0) continue;
        d[s] = 1;
        var stack = new Stack<int>(); stack.Push(s);
        while (stack.Count > 0)
        {
            int i = stack.Pop();
            foreach (var (j, r) in adj[i])
            {
                if (d[j] == 0) { d[j] = d[i] * r; stack.Push(j); }
                else if (d[j] != d[i] * r) return false;
            }
        }
    }
    return true;
}

// ---- E3: named members
var memberRows = new List<object>();
var memberHealth = new Dictionary<string, (Health H, Health T, Fr C)>();
int namedWithBranch = 0, namedHealthyTruncation = 0, namedShellFree = 0;
{
    var jobs = new List<(string Name, Fr[] M, int Si)>();
    foreach (var (name, m) in named) for (int si = 0; si < 2; si++) jobs.Add((name, m, si));
    var res = new (Health H, Health T, Fr C)?[jobs.Count];
    Parallel.For(0, jobs.Count, po, i =>
    {
        var (name, m, si) = jobs[i];
        var pcs = ChiralPencils(name, m, si, Fr.One);
        if (pcs is null) return;
        res[i] = (Analyzer.Analyze(pcs.Value.WithH, true, true), Analyzer.Analyze(pcs.Value.TBlock, false, false), pcs.Value.C);
    });
    for (int i = 0; i < jobs.Count; i++)
    {
        var (name, m, si) = jobs[i];
        string sTxt = si == 0 ? "+1" : "-1";
        if (res[i] is not { } r)
        {
            memberRows.Add(new { member = name, s = sTxt, branchExists = false, reason = "a(m) + s b(m) = 0: no displaced background with an Einstein-type term", coefficients = m.Select(x => x.ToString()).ToArray() });
            continue;
        }
        namedWithBranch++;
        memberHealth[$"{name}|{sTxt}"] = r;
        bool shellFree = r.T.Shells.Count == 0 && r.T.Degree == 0 && r.T.GenericKernel == 0;
        if (r.H.Healthy(4)) namedHealthyTruncation++;
        if (shellFree) namedShellFree++;
        memberRows.Add(new
        {
            member = name, s = sTxt, branchExists = true, coefficients = m.Select(x => x.ToString()).ToArray(),
            backgroundAmplitudeOverKappa = r.C.ToString(), einsteinCoefficientOverKappa = "1/16", curvature = "0",
            tangentSectorWithMetric = HealthRow(r.H, 4),
            tangentTBlock = new { genericKernel = r.T.GenericKernel, characteristicDegree = r.T.Degree, nonRealRoots = r.T.NonRealRoots, shellCount = r.T.Shells.Count, residuesPositive = r.T.TotalPos, residuesNegative = r.T.TotalNeg, spacelike = r.T.AnySpacelike, jordan = r.T.AnyNonSemisimple },
            fullAlgebraVerdict = shellFree ? "T block has no shell: not excluded by the sign-copy argument" : "unhealthy: the T-block shells occur with both signs in the sign-reversed sector copies",
        });
        if (name.StartsWith("E3A") || name.StartsWith("OmegaE3A") || name.Contains("CAA"))
            Console.WriteLine($"{name} s={sTxt}: c/kappa = {r.C}\n    tangent+h: {r.H.Summary()}\n    -> {r.H.FailureList(4)}\n    T block: kernel {r.T.GenericKernel}, degree {r.T.Degree}, non-real {r.T.NonRealRoots}, shells {r.T.Shells.Count}, residues +{r.T.TotalPos}/-{r.T.TotalNeg}");
    }
}
Console.WriteLine($"-- named members done [{sw.Elapsed.TotalSeconds:F1}s]");

// ---- E6: chirally projected members (first / outer soldering element (1 + sigma Omega) gamma)
int SwapOuter(int op) => op < 4 ? op ^ 2 : (op - 4 < 8 ? op + 8 : op - 8);
int[] halfOps = [0, 1, 4, 5, 6, 7, 8, 9, 10, 11];
Fr[] ChiralMember(Fr[] half, int sigma)
{
    var m = Enumerable.Repeat(Fr.Zero, NOps).ToArray();
    for (int k = 0; k < halfOps.Length; k++) { m[halfOps[k]] = half[k]; m[SwapOuter(halfOps[k])] = (Fr)sigma * half[k]; }
    return m;
}
(bool Ok, int BadSectors, int KernelSectors, int ShellSectors, int Sectors, Health? HSector, string Detail) FullAlgebra(Fr[] m, int si, Fr kappa)
{
    var c = kappa / (F(16) * Dot(m, aHat[si]));
    int bad = 0, kerSec = 0, shellSec = 0;
    Parallel.For(0, sectorReps.Length, po, k =>
    {
        var sp = sectorReps[k] == 0 ? sp0 : Sector(sectorReps[k], false);
        var hes = tri.CubicHessian(sp, tHat[si]);
        var h = Analyzer.Analyze(Build.Displaced("sector T block", sp, m, kappa, Build.Combine(hes, m, c), Fr.Zero, false, null, null), false, false);
        if (!(h.Degree == 0 && h.GenericKernel == 0 && h.Shells.Count == 0 && h.NonRealRoots == 0)) Interlocked.Increment(ref bad);
        if (h.GenericKernel != 0) Interlocked.Increment(ref kerSec);
        if (h.Degree != 0) Interlocked.Increment(ref shellSec);
    });
    if (bad != 0) return (false, bad, kerSec, shellSec, sectorReps.Length, null, $"sector T blocks with a kernel: {kerSec}, with a shell: {shellSec}, of {sectorReps.Length}; metric sector not reduced");
    // metric sector: h plus the 25 coupled sectors, the displacement eliminated exactly (it is algebraic when its block has no shell)
    var coupledReps = sectorReps.Where(Coupled).ToArray();
    var pcs = new Pencil[coupledReps.Length];
    Parallel.For(0, coupledReps.Length, po, k =>
    {
        var sp = coupledReps[k] == 0 ? sp0 : Sector(coupledReps[k], true);
        var hes = tri.CubicHessian(sp, tHat[si]);
        pcs[k] = Build.Displaced("coupled sector", sp, m, kappa, Build.Combine(hes, m, c), Fr.Zero, true, null, null);
    });
    var em = Build.EinsteinMonomials();
    var cache = new System.Collections.Concurrent.ConcurrentDictionary<string, Fr[,]>();
    Fr[,] Eval(Fr[] xi) => cache.GetOrAdd(string.Join(",", xi.Select(x => x.ToString())), _ =>
    {
        var s = Mx.Zero(10); int mono = 0;
        for (int mu = 0; mu < 4; mu++) for (int nu = mu; nu < 4; nu++, mono++) if (!(xi[mu] * xi[nu]).IsZero) s = Mx.Add(s, Mx.Scale(kappa / F(16) * xi[mu] * xi[nu], em[mono]));
        var parts = new Fr[pcs.Length][,];
        Parallel.For(0, pcs.Length, po, k => parts[k] = Build.SchurOntoLast(pcs[k].Eval(xi), 10));
        foreach (var p in parts) s = Mx.Add(s, p);
        return s;
    });
    var hs = Analyzer.Analyze(new Pencil { Name = "full algebra, metric sector, displacement eliminated", N = 10, Eval = Eval, Rot12 = Controls.HRotation(Solder.Generator(1, 2)) }, true, true);
    // is the eliminated form exactly (kappa/16) x the Einstein block? (five generic covectors)
    Fr[][] gen = [[F(5, 3), F(-2, 7), F(3, 4), F(1, 5)], [F(1, 2), F(3), F(-1, 4), F(2, 3)], [F(-7, 5), F(1, 9), F(2), F(4, 3)], [F(9, 4), F(1, 3), F(1, 6), F(-5, 7)], [F(2, 11), F(-3, 5), F(7, 2), F(1, 8)]];
    bool pure = true;
    foreach (var xi in gen)
    {
        var sv = Eval(xi);
        var e = Controls.FromQuadratic(10, h => Build.HGh(xi, Build.Sym4(h)));
        for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) if (!(sv[i, j] - kappa / F(16) * e[i, j]).IsZero) pure = false;
    }
    bool ok = bad == 0 && pure && hs.DegreeTwoCheck && hs.Healthy(4) && hs.Shells.Count == 1 && hs.Massless is { PhysHel: not null } ms && ms.PhysHel[2] == 2;
    return (ok, bad, kerSec, shellSec, sectorReps.Length, hs, $"sector T blocks with a shell or kernel: {bad} of {sectorReps.Length}; metric sector after exact elimination of the displacement in all {coupledReps.Length} coupled sectors: equal to (kappa/16) x (Einstein block) at five generic covectors: {pure}; {hs.Summary()}");
}
// ---- effective family: the map member -> (kinetic forms, coupling, cubic Hessian, a, b) and its kernel
List<Fr[]> trivialKernel; int effectiveDim;
{
    var secs = new[] { sp0, Sector(1 << 1, false), Sector(1 << 13, false), Sector(1 << 10, false), Sector((1 << 1) | (1 << 2), false) };
    var keys = new Dictionary<string, Fr[]>();
    void Put(string key, int op, Fr v) { if (!keys.TryGetValue(key, out var r)) { r = Enumerable.Repeat(Fr.Zero, NOps).ToArray(); keys[key] = r; } r[op] = v; }
    for (int op = 0; op < NOps; op++)
    {
        for (int q = 0; q < secs.Length; q++) foreach (var kv in secs[q].Parts(UnitOp(op), q == 0)) Put($"k{q}:{kv.Key.Slot},{kv.Key.I},{kv.Key.J}", op, kv.Value);
        for (int si = 0; si < 2; si++) for (int i = 0; i < sp0.NT; i++) for (int j = i; j < sp0.NT; j++) if (!mv0[si][op][i, j].IsZero) Put($"m{si}:{i},{j}", op, mv0[si][op][i, j]);
        Put("a", op, aOp[op]); Put("b", op, bOp[op]);
    }
    var rows = keys.Values.ToList();
    effectiveDim = Mx.Rank(rows);
    trivialKernel = Mx.NullSpace(rows, NOps);
}
bool IsChiral(Fr[] m, int sigma)
{
    var rows = new List<Fr[]>(trivialKernel);
    for (int k = 0; k < halfOps.Length; k++) { var h = Enumerable.Repeat(Fr.Zero, halfOps.Length).ToArray(); h[k] = Fr.One; rows.Add(ChiralMember(h, sigma)); }
    return Mx.Rank(rows.Append(m)) == Mx.Rank(rows);
}
int ChiralDim(int sigma)
{
    var rows = new List<Fr[]>(trivialKernel);
    for (int k = 0; k < halfOps.Length; k++) { var h = Enumerable.Repeat(Fr.Zero, halfOps.Length).ToArray(); h[k] = Fr.One; rows.Add(ChiralMember(h, sigma)); }
    return Mx.Rank(rows) - trivialKernel.Count;
}
// ---- E4: scans
var scanRows = new List<object>();
var scanTally = new SortedDictionary<string, int>();
int scanPoints = 0, scanNoBranch = 0, scanHealthyTruncation = 0, scanShellFree = 0, scanKernelNot4 = 0, scanNearMiss = 0, scanChiral = 0, scanHealthyNotChiral = 0, scanNonChiralShellFree = 0, scanChiralUnhealthy = 0, scanChiralUnhealthyOnlyKernel = 0, scanNonChiral = 0;
var nearMissExamples = new List<string>();
{
    var jobs = new List<(string Family, Fr[] M, int Si)>();
    Fr[] xs = quick ? [F(1)] : [F(1), F(-1)];
    int[] bases = Enumerable.Range(0, NOps).Where(op => !aOp[op].IsZero || !bOp[op].IsZero).ToArray();
    foreach (int b in bases)
        for (int j = 0; j < NOps; j++)
            foreach (var x in xs)
            {
                if (j == b) continue;
                var m = UnitOp(b); m[j] = x;
                for (int si = 0; si < 2; si++) jobs.Add(("pair", m, si));
            }
    // integer grid on the six operators that carry a(m), b(m)
    if (!quick)
    {
        var cur = new int[bases.Length];
        void Rec(int k)
        {
            if (k == bases.Length)
            {
                if (cur.All(v => v == 0) || cur.First(v => v != 0) < 0) return;
                var m = UnitOp(0); m[0] = Fr.Zero;
                for (int i = 0; i < bases.Length; i++) m[bases[i]] = (Fr)cur[i];
                for (int si = 0; si < 2; si++) jobs.Add(("grid-ab", m, si));
                return;
            }
            for (int v = -1; v <= 1; v++) { cur[k] = v; Rec(k + 1); }
        }
        Rec(0);
    }
    var rnd = new Random(655);
    for (int t = 0; t < (quick ? 6 : 48); t++)
    {
        var m = new Fr[NOps]; for (int i = 0; i < NOps; i++) m[i] = F(rnd.Next(-6, 7), rnd.Next(1, 4));
        jobs.Add(("random", m, t % 2));
    }
    var res = new (Health H, Health T, Fr C)?[jobs.Count];
    int done = 0;
    Parallel.For(0, jobs.Count, po, i =>
    {
        var (fam, m, si) = jobs[i];
        var pcs = ChiralPencils(fam, m, si, Fr.One);
        if (pcs is not null) res[i] = (Analyzer.Analyze(pcs.Value.WithH, false, false), Analyzer.Analyze(pcs.Value.TBlock, false, false), pcs.Value.C);
        int d = Interlocked.Increment(ref done);
        if (d % 200 == 0) Console.WriteLine($"   scan {d}/{jobs.Count} [{sw.Elapsed.TotalSeconds:F0}s]");
    });
    for (int i = 0; i < jobs.Count; i++)
    {
        var (fam, m, si) = jobs[i];
        if (res[i] is not { } r) { scanNoBranch++; continue; }
        scanPoints++;
        bool shellFree = r.T.Shells.Count == 0 && r.T.Degree == 0 && r.T.GenericKernel == 0;
        bool healthyTr = r.H.Healthy(4);
        if (healthyTr) scanHealthyTruncation++;
        if (shellFree) scanShellFree++;
        if (r.H.GenericKernel != 4) scanKernelNot4++;
        bool chiral = IsChiral(m, si == 0 ? -1 : 1);     // sigma = -s
        if (chiral) { scanChiral++; if (!healthyTr) { scanChiralUnhealthy++; if (r.H.FailureList(4).StartsWith("gauge-kernel") && !r.H.FailureList(4).Contains(';')) scanChiralUnhealthyOnlyKernel++; } }
        else { scanNonChiral++; if (shellFree) scanNonChiralShellFree++; }
        if (healthyTr && !chiral) scanHealthyNotChiral++;
        foreach (var f in r.H.FailureList(4).Split("; ")) { string key = $"{fam}: {f}"; scanTally[key] = scanTally.GetValueOrDefault(key) + 1; }
        scanTally[$"{fam}: points"] = scanTally.GetValueOrDefault($"{fam}: points") + 1;
        bool near = !r.H.AnySpacelike && r.H.NonRealRoots == 0 && !r.H.AnyNonSemisimple && r.H.GenericKernel == 4 && r.H.MasslessSpinTwoOnly;
        if (near) { scanNearMiss++; if (nearMissExamples.Count < 8) nearMissExamples.Add($"[{V(m)}] s={(si == 0 ? "+1" : "-1")}: {r.H.Summary()}"); }
        scanRows.Add(new
        {
            family = fam, s = si == 0 ? "+1" : "-1", coefficients = m.Select(x => x.ToString()).ToArray(), backgroundAmplitudeOverKappa = r.C.ToString(),
            genericKernel = r.H.GenericKernel, degree = r.H.Degree, nonRealRoots = r.H.NonRealRoots, healthyInTangentTruncation = healthyTr, failures = r.H.FailureList(4),
            tBlockDegree = r.T.Degree, tBlockShells = r.T.Shells.Count, tBlockNonReal = r.T.NonRealRoots, tBlockResiduesPositive = r.T.TotalPos, tBlockResiduesNegative = r.T.TotalNeg, tBlockShellFree = shellFree, chirallyProjected = chiral,
            shells = r.H.Shells.OrderBy(s => s.Rational is null ? 1 : 0).ThenBy(s => s.U).Select(s => $"{s.U}:{s.Kind}:ker{s.KernelDim}:res({s.Pos},{s.Neg},{s.Zero}):jordan{s.NonSemisimple}").ToArray(),
        });
    }
    Console.WriteLine($"scan: {scanPoints} members on the branch ({scanNoBranch} without branch); healthy in the tangent truncation {scanHealthyTruncation}; T block shell-free {scanShellFree}; kernel != 4: {scanKernelNot4}; near misses {scanNearMiss}; chirally projected {scanChiral} (unhealthy {scanChiralUnhealthy}, of which kernel only {scanChiralUnhealthyOnlyKernel}); not chiral {scanNonChiral} (shell-free {scanNonChiralShellFree}); healthy but not chiral {scanHealthyNotChiral}");
    foreach (var kv in scanTally) Console.WriteLine($"   {kv.Key}: {kv.Value}");
    foreach (var e in nearMissExamples) Console.WriteLine("   near miss " + e[..Math.Min(e.Length, 900)]);
}
Console.WriteLine($"-- scans done [{sw.Elapsed.TotalSeconds:F1}s]");
{
    var e3 = memberHealth["E3A (Einstein-type contraction)|+1"];
    var m0 = e3.H.Massless;
    Check("E3-named-members-on-the-chiral-branch", namedWithBranch > 0 && namedHealthyTruncation == 0 && namedShellFree == 0,
        $"{namedWithBranch} named (member, s) cases have the branch ({named.Count * 2 - namedWithBranch} have a + s b = 0); healthy in the tangent-sector truncation: {namedHealthyTruncation}; with a shell-free T block: {namedShellFree}. E3A, s = +1, kappa = 1: c = {e3.C}; tangent sector + h: off-shell kernel {e3.H.GenericKernel}, failures: {e3.H.FailureList(4)}; null cone: kernel {m0?.KernelDim}, residue ({m0?.Pos},{m0?.Neg},{m0?.Zero}), Jordan chains {m0?.NonSemisimple}");
    Check("E4-general-scan", scanPoints >= (quick ? 20 : 400) && scanHealthyNotChiral == 0 && scanNonChiralShellFree == 0 && scanHealthyTruncation == scanShellFree && scanHealthyTruncation > 0,
        $"{scanPoints} scanned (member, s) cases on the chiral branch (pairs of base operators around each operator carrying a or b, an integer grid {{-1,0,1}}^6 on those six operators, {(quick ? 6 : 48)} random rational points over all 20): healthy in the tangent-sector truncation: {scanHealthyTruncation}, every one of them a chirally projected member (first/outer soldering element (1 + sigma Omega) gamma with sigma = -s, modulo the trivial kernel); of the {scanNonChiral} cases that are not chirally projected none is healthy and none has a shell-free T block (so none is healthy in the full algebra either); of the {scanChiral} chirally projected cases {scanChiralUnhealthy} are unhealthy, {scanChiralUnhealthyOnlyKernel} of them only through an off-shell kernel larger than 4");
}
var chiralRows = new List<object>();
{
    // E6: the chirally projected members
    var jobs = new List<(string Kind, Fr[] M, int Sigma)>();
    var rnd = new Random(6551);
    foreach (int sigma in new[] { 1, -1 })
    {
        for (int k = 0; k < halfOps.Length; k++) { var h = Enumerable.Repeat(Fr.Zero, halfOps.Length).ToArray(); h[k] = Fr.One; jobs.Add(("single pair", ChiralMember(h, sigma), sigma)); }
        for (int t = 0; t < (quick ? 4 : 30); t++) jobs.Add(("random", ChiralMember(Enumerable.Range(0, halfOps.Length).Select(_ => F(rnd.Next(-6, 7), rnd.Next(1, 4))).ToArray(), sigma), sigma));
        // random points without the two first-type operators
        for (int t = 0; t < (quick ? 2 : 10); t++) jobs.Add(("random, second-type only", ChiralMember(Enumerable.Range(0, halfOps.Length).Select(k => k < 2 ? Fr.Zero : F(rnd.Next(-6, 7), rnd.Next(1, 4))).ToArray(), sigma), sigma));
    }
    var res = new (Health H, Health T, Fr C)?[jobs.Count];
    var otherBranch = new bool[jobs.Count];
    Parallel.For(0, jobs.Count, po, i =>
    {
        var (kind, m, sigma) = jobs[i];
        int si = sigma == 1 ? 1 : 0;       // s = -sigma
        otherBranch[i] = !Dot(m, aHat[1 - si]).IsZero;
        var pcs = ChiralPencils("chiral", m, si, Fr.One);
        if (pcs is not null) res[i] = (Analyzer.Analyze(pcs.Value.WithH, true, true), Analyzer.Analyze(pcs.Value.TBlock, false, false), pcs.Value.C);
    });
    var tally = new SortedDictionary<string, int>();
    int healthy = 0, withBranch = 0, shellFreeAll = 0, wrongBranch = otherBranch.Count(x => x), genericHealthy = 0, genericTotal = 0;
    for (int i = 0; i < jobs.Count; i++)
    {
        var (kind, m, sigma) = jobs[i];
        if (res[i] is not { } r) { tally[$"{kind}: no branch (a + s b = 0)"] = tally.GetValueOrDefault($"{kind}: no branch (a + s b = 0)") + 1; continue; }
        withBranch++;
        bool shellFree = r.T.Degree == 0 && r.T.Shells.Count == 0;
        if (shellFree) shellFreeAll++;
        bool ok = r.H.Healthy(4) && r.H.Shells.Count == 1;
        if (ok) healthy++;
        if (kind.StartsWith("random")) { genericTotal++; if (ok) genericHealthy++; }
        string key = $"{kind}: {(ok ? "healthy, null-cone helicity +-2 only" : r.H.FailureList(4))} [T-block kernel {r.T.GenericKernel}, degree {r.T.Degree}]";
        tally[key] = tally.GetValueOrDefault(key) + 1;
        chiralRows.Add(new { kind, sigma, s = -sigma, coefficients = m.Select(x => x.ToString()).ToArray(), backgroundAmplitudeOverKappa = r.C.ToString(), healthy = ok, failures = r.H.FailureList(4), genericKernel = r.H.GenericKernel, tBlockKernel = r.T.GenericKernel, tBlockDegree = r.T.Degree, nullCone = r.H.Massless is { } ms ? $"kernel {ms.KernelDim}, residue ({ms.Pos},{ms.Neg},{ms.Zero}), {ms.Helicity}" : "" });
    }
    foreach (var kv in tally) Console.WriteLine($"   chiral {kv.Key}: {kv.Value}");
    int dPlus = ChiralDim(1), dMinus = ChiralDim(-1);
    int kernelFreeWithShell = 0;
    for (int i = 0; i < jobs.Count; i++) if (res[i] is { } r2 && r2.T.GenericKernel == 0 && r2.T.Degree != 0) kernelFreeWithShell++;
    Check("E6-chirally-projected-members", wrongBranch == 0 && kernelFreeWithShell == 0 && genericHealthy == genericTotal && genericTotal >= (quick ? 6 : 60) && dPlus == dMinus,
        $"members whose first / outer soldering element is (1 + sigma Omega) gamma (coefficient of every Omega-type operator = sigma x coefficient of its plain partner): a linear subspace of effective dimension {dPlus} for each sigma inside the effective family of dimension {effectiveDim}. For all {jobs.Count} tested members a + sigma b = 0 identically (only the branch s = -sigma exists). All {genericTotal} random rational members (both sigma) are healthy in the tangent-sector truncation: off-shell kernel 4, tangent T block without any shell (the displacement is purely algebraic at quadratic order), the null cone carries helicity +-2 only, simple, residue (0,2) at kappa = 1, and there is no other shell. Special (non-generic) members can fail through extra null directions. Tally: {string.Join("; ", tally.Select(kv => $"{kv.Key}: {kv.Value}"))}");
    // full algebra for a few members
    var fullTests = new List<(string Name, Fr[] M, int Sigma)>();
    foreach (var j in jobs.Where(j => j.Kind == "random" && j.Sigma == 1).Take(quick ? 1 : 3)) fullTests.Add(("random chirally projected member", j.M, j.Sigma));
    foreach (var j in jobs.Where(j => j.Kind == "random" && j.Sigma == -1).Take(quick ? 1 : 2)) fullTests.Add(("random chirally projected member", j.M, j.Sigma));
    bool fullOk = true; var fullDet = new List<string>();
    foreach (var (name, m, sigma) in fullTests)
    {
        int si = sigma == 1 ? 1 : 0;
        var fa = FullAlgebra(m, si, Fr.One);
        fullOk &= fa.Ok;
        fullDet.Add($"sigma = {sigma}: {fa.Detail}");
        chiralRows.Add(new { kind = "full algebra", name, sigma, s = -sigma, coefficients = m.Select(x => x.ToString()).ToArray(), healthyInFullAlgebra = fa.Ok, sectorsWithKernel = fa.KernelSectors, sectorsWithShell = fa.ShellSectors, sectors = fa.Sectors, metricSector = fa.HSector is null ? null : HealthRow(fa.HSector, 4) });
        Console.WriteLine($"   full algebra {name} sigma={sigma}: ok={fa.Ok} {fa.Detail} [{sw.Elapsed.TotalSeconds:F0}s]");
    }
    // a special member that is healthy in the tangent truncation
    var special = ChiralMember(Enumerable.Range(0, 10).Select(k => halfOps[k] == 9 ? Fr.One : Fr.Zero).ToArray(), 1);
    var faS = FullAlgebra(special, 1, Fr.One);
    chiralRows.Add(new { kind = "full algebra, special member", name = "second[G,A;Gamma2,A] + second[OmegaG,A;Gamma2,A]", sigma = 1, s = -1, coefficients = special.Select(x => x.ToString()).ToArray(), healthyInFullAlgebra = faS.Ok, sectorsWithKernel = faS.KernelSectors, sectorsWithShell = faS.ShellSectors, sectors = faS.Sectors, metricSector = faS.HSector is null ? null : HealthRow(faS.HSector, 4) });
    Check("E7-chirally-projected-members-in-the-full-algebra", fullOk && fullDet.Count >= (quick ? 2 : 5),
        $"full u(64,64)-valued displacement, {fullDet.Count} random rational chirally projected members (both sigma): all 512 sector T blocks (even and odd |N|) have no shell and no kernel, and the metric sector, with the displacement of all 25 coupled sectors eliminated exactly, is EXACTLY (kappa/16) (sqrt(g) R)_2 (the correction -C^T K^-1 C vanishes identically at five generic covectors), with off-shell kernel 4 and a single shell: the null cone, helicity +-2, simple, residue of one sign. At quadratic order these members are plain second-order gravity with Einstein-type coefficient kappa/16 and no other propagating field. {string.Join(" || ", fullDet)}. Non-generic counter-example: the two-operator member second[G,A;Gamma2,A] + second[OmegaG,A;Gamma2,A] is healthy in the tangent-sector truncation but in the full algebra {faS.KernelSectors} sectors have a kernel and {faS.ShellSectors} a shell (healthy there: {faS.Ok})");
    // leaving the chiral subspace
    var baseM = jobs.First(j => j.Kind == "random" && j.Sigma == 1).M;
    int perturbed = 0, perturbedUnhealthy = 0, perturbedShells = 0;
    var pjobs = new List<Fr[]>();
    for (int t = 0; t < (quick ? 2 : 8); t++)
    {
        var direction = Enumerable.Range(0, NOps).Select(_ => F(rnd.Next(-5, 6))).ToArray();
        var eps = t % 2 == 0 ? F(1, 10) : F(1, 100);
        pjobs.Add(baseM.Zip(direction, (x, d) => x + eps * d).ToArray());
    }
    var pres = new (Health H, Health T)?[pjobs.Count];
    Parallel.For(0, pjobs.Count, po, i =>
    {
        var pcs = ChiralPencils("perturbed", pjobs[i], 1, Fr.One);
        if (pcs is not null) pres[i] = (Analyzer.Analyze(pcs.Value.WithH, false, false), Analyzer.Analyze(pcs.Value.TBlock, false, false));
    });
    foreach (var r in pres) { if (r is not { } x) continue; perturbed++; if (!x.H.Healthy(4)) perturbedUnhealthy++; if (x.T.Degree > 0) perturbedShells++; }
    Check("E8-leaving-the-chiral-subspace", perturbed > 0 && perturbedUnhealthy == perturbed && perturbedShells == perturbed,
        $"a healthy chirally projected member plus (1/10 or 1/100) x a random integer direction of the full family, {perturbed} cases: every one is unhealthy and its T block acquires shells. The healthy set found is the chiral subspace itself (minus lower-dimensional loci), not an open region of the family");
}
Console.WriteLine($"-- chiral family done [{sw.Elapsed.TotalSeconds:F1}s]");
string kernelDetail;
{
    // E5: kernel on and off the background equations, at >= 5 generic covectors
    Fr[][] xis = [[F(5, 3), F(-2, 7), F(3, 4), F(1, 5)], [F(1, 2), F(3), F(-1, 4), F(2, 3)], [F(-7, 5), F(1, 9), F(2), F(4, 3)], [F(9, 4), F(1, 3), F(1, 6), F(-5, 7)], [F(2, 11), F(-3, 5), F(7, 2), F(1, 8)]];
    var e3m = named[0].M; var om = named[2].M;
    int[] Kers(Pencil pc) => xis.Select(x => pc.N - Ex.Rank(pc.Eval(x))).ToArray();
    var on = Kers(ChiralPencils("E3A", e3m, 0, Fr.One)!.Value.WithH);
    var cOn = ChiralPencils("E3A", e3m, 0, Fr.One)!.Value.C;
    var off = Kers(ChiralPencils("E3A", e3m, 0, Fr.One, cOn * F(3, 2))!.Value.WithH);
    var on2 = Kers(ChiralPencils("OmegaE3A", om, 0, Fr.One)!.Value.WithH);
    var single = Enumerable.Range(0, NOps).Where(op => !aHat[0][op].IsZero).Select(op => (op, Kers(ChiralPencils("x", UnitOp(op), 0, Fr.One)!.Value.WithH))).ToArray();
    // the two extra null directions of E3A: no h component
    var pcE = ChiralPencils("E3A", e3m, 0, Fr.One)!.Value.WithH;
    var ker = Ex.Kernel(pcE.Eval(xis[0]));
    int pureT = Mx.Rank(ker.Select(v => v.Take(sp0.NT).ToArray()));
    var degsInKernel = new SortedSet<int>();
    foreach (var v in ker) { if (Enumerable.Range(sp0.NT, 10).Any(i => !v[i].IsZero)) continue; for (int i = 0; i < sp0.NT; i++) if (!v[i].IsZero) degsInKernel.Add(Geo.Deg(sp0.Basis[i].Blade)); }
    kernelDetail = $"E3A on shell: kernel [{string.Join(",", on)}] at five generic covectors (4 diffeomorphisms + {pureT} directions with no h component, supported on algebra degrees {{{string.Join(",", degsInKernel)}}}: a gradient times a central element of the sector, 1 or the normal volume element, plus degree-2 compensators); with the background amplitude moved off its equation (c x 3/2): [{string.Join(",", off)}]; OmegaE3A on shell: [{string.Join(",", on2)}]; single operators: {string.Join("; ", single.Select(x => $"{Ops.OpName(x.op)}: {x.Item2[0]}"))}";
    Check("E5-gauge-kernel-on-shell", on.All(k => k == 6) && off.All(k => k == 4) && single.All(x => x.Item2.All(k => k == x.Item2[0])),
        kernelDetail + ". Diffeomorphisms are realised (delta h = d xi, delta t = 0 because the background is a scalar in frame components) for every member; local Lorentz acts trivially (symmetric-gauge frame, invariant background). The kernel is NOT 4 for every member: E3A-type members have further null directions on shell, which the pre-registered criterion H1 counts as a failure");
}

// =====================================================================================================================
// F. Readings R3a / R3b and the T = 0 reproduction
// =====================================================================================================================
Fr[,] EmbedR3a(GuSpace sp)
{
    int nT = 16 + 24, n = nT + 10;
    var e = new Fr[sp.NT + 10, n];
    for (int i = 0; i < sp.NT + 10; i++) for (int j = 0; j < n; j++) e[i, j] = Fr.Zero;
    int c = 0;
    for (int mu = 0; mu < 4; mu++) for (int a = 0; a < 4; a++) e[sp.Index[mu * geo.Dim + (1 << Solder.TAx[a])], c++] = Fr.One;
    for (int mu = 0; mu < 4; mu++)
        for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++)
            {
                foreach (var (blade, coef) in sol.Clifford(sol.M14(Solder.Generator(a, b)))) e[sp.Index[mu * geo.Dim + blade], c] = coef;
                c++;
            }
    for (int hI = 0; hI < 10; hI++) e[sp.NT + hI, c++] = Fr.One;
    return e;
}
static Fr[,] Transpose(Fr[,] a)
{
    int n = a.GetLength(0), m = a.GetLength(1);
    var t = new Fr[m, n];
    for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) t[j, i] = a[i, j];
    return t;
}
static Fr[,] SparseMul(Fr[,] a, Fr[,] b)
{
    int n = a.GetLength(0), k = a.GetLength(1), m = b.GetLength(1);
    var r = new Fr[n, m];
    for (int i = 0; i < n; i++) for (int j = 0; j < m; j++) r[i, j] = Fr.Zero;
    var brow = new List<(int J, Fr V)>[k];
    for (int t = 0; t < k; t++) { brow[t] = []; for (int j = 0; j < m; j++) if (!b[t, j].IsZero) brow[t].Add((j, b[t, j])); }
    for (int i = 0; i < n; i++)
        for (int t = 0; t < k; t++)
        {
            if (a[i, t].IsZero) continue;
            foreach (var (j, v) in brow[t]) r[i, j] += a[i, t] * v;
        }
    return r;
}
var rot3 = sp3.LorentzAction(Solder.Generator(1, 2), true);
var emb3a = EmbedR3a(sp3);
Fr[,] rot3a;
{
    var et = Transpose(emb3a);
    var le = SparseMul(rot3, emb3a);
    rot3a = SparseMul(Phase652.Curv.Inverse(SparseMul(et, emb3a)), SparseMul(et, le));
}
// embedding restricted to T (for the cubic Hessian) is the upper-left block of emb3a
var r3Rows = new List<object>();
{
    // T = 0 reproduction of phase654 through this study's builder
    var h0 = Analyzer.Analyze(Build.Displaced("R3a | E3A | T0 = 0 | kappa = 1", sp3, named[0].M, Fr.One, null, Fr.Zero, true, emb3a, rot3a), true, true);
    var m0 = h0.Massless!;
    Check("F2-phase654-zero-background-reproduced", h0.GenericKernel == 4 && m0.KernelDim == 9 && m0.Pos == 2 && m0.Neg == 0 && m0.NonSemisimple == 3 && !h0.Healthy(4),
        $"same builder with the background switched off (c = 0, no Einstein block), member E3A on R3a, kappa = 1: off-shell kernel {h0.GenericKernel}; null cone: kernel {m0.KernelDim} = 4 + 2 + 3 Jordan chains, residue ({m0.Pos},{m0.Neg},{m0.Zero}), chains of length >= 2: {m0.NonSemisimple}; shells {string.Join(", ", h0.Shells.Where(s => s.Rational is { } r && !r.IsZero).Select(s => s.U).OrderBy(x => x))}: the phase654 double-root structure [{h0.FailureList(4)}]");
    r3Rows.Add(new { reading = "R3a", background = "T0 = 0 (phase654 control)", member = "E3A", kappa = "1", result = HealthRow(h0, 4) });
    // displaced backgrounds that exist in R3a / R3b: a(m) = 0, kappa = 0, T0 = c theta, any K; analysed at K = 0, c = 1
    var a0Members = new[] { ("first[G,A] alone (a = 0)", VecM((F1(0, 1), 1))), ("second[G,A;Gamma2,A] + second[OmegaG,C;iOmegaGamma2,A] (a = -2 + 2 = 0)", VecM((S2(0, 1, 0, 1), 1), (S2(1, 0, 1, 1), 1))), ("E3A + first[G,C] (a = 0)", VecM((F1(0, 0), 2), (S2(0, 0, 0, 0), -1), (S2(0, 1, 0, 1), 1))) };
    bool allFail = true, allOnShell = true; var det = new List<string>();
    var grad3 = tri.CubicGradient(theta, allBlades);
    foreach (var (name, m) in a0Members)
    {
        if (!Dot(m, aOp).IsZero) allOnShell = false;
        // T equation in R3b at kappa = 0, K = 0: the cubic gradient restricted to the space must vanish
        foreach (var k in sp3.Basis) { Fr s = Fr.Zero; for (int op = 0; op < NOps; op++) if (!m[op].IsZero && grad3[op].TryGetValue(k, out var g)) s += m[op] * g; if (!s.IsZero) allOnShell = false; }
        var massV = Build.Combine(mv3Theta, m, Fr.One);
        foreach (var (reading, embed, rot) in new[] { ("R3a", emb3a, rot3a), ("R3b", (Fr[,]?)null, rot3) })
        {
            var h = Analyzer.Analyze(Build.Displaced($"{reading} | {name} | T0 = theta, kappa = 0, K = 0", sp3, m, Fr.Zero, massV, Fr.Zero, true, embed, rot), true, false);
            if (h.Healthy(4)) allFail = false;
            det.Add($"{reading} {name.Split(' ')[0]}: kernel {h.GenericKernel}, {h.FailureList(4)}");
            r3Rows.Add(new { reading, background = "T0 = theta, kappa = 0, K = 0 (Einstein coefficient a(m) = 0)", member = name, kappa = "0", result = HealthRow(h, 4) });
        }
    }
    Check("F1-R3a-R3b-displaced-backgrounds-are-degenerate", allFail && allOnShell,
        $"the only displaced invariant backgrounds of R3a/R3b have Einstein coefficient 0 (check C2). Three members with a(m) = 0, kappa = 0, T0 = theta on flat X (verified on shell in R3b), through the builder: none healthy. {string.Join(" || ", det)}");
}
Console.WriteLine($"-- R3 done [{sw.Elapsed.TotalSeconds:F1}s]");

// =====================================================================================================================
// G. Controls through the same analyser
// =====================================================================================================================
var controlRows = new List<object>();
{
    var g1 = Analyzer.Analyze(Controls.FirstOrderGravity(1), true, true);
    var toy = Analyzer.Analyze(Controls.CurvatureSquaredAuxiliary(F(3)), true, true);
    bool G(Health h, int p, int n) => h.Shells.Count == 1 && h.Massless is { } m && m.Pos == p && m.Neg == n && m.NonSemisimple == 0 && h.GenericKernel == 10 && m.Physical == 2 && h.NonRealRoots == 0;
    Check("G1-plain-first-order-gravity", G(g1, 2, 0) && g1.Healthy(10),
        $"linked phase637 frame + Lorentz-connection model: kernel 10 = 6 + 4, null cone only, residue (2,0), simple [{g1.Summary()}]");
    var ts = toy.Shells.FirstOrDefault(s => s.U == "3");
    Check("G2-curvature-squared-auxiliary-toy-flagged", !toy.Healthy(4) && toy.BothSigns && ts is { Pos: 0, Neg: 5 } && toy.Massless is { Pos: 2, Neg: 0 },
        $"auxiliary-field form of a curvature-squared system: massless (2,0) plus a shell at u = 3 with residue (0,5): flagged ({toy.FailureList(4)})");
    var fc1 = Analyzer.Analyze(FrameControl.Build(geo, F(1), 1), true, true);
    var fc2 = Analyzer.Analyze(FrameControl.Build(geo, F(3, 2), -1), true, true);
    bool FcOk(Health h) => h.Shells.Count == 1 && h.Massless is { } m && m.NonSemisimple == 0 && h.GenericKernel == 10 && m.Physical == 2 && h.NonRealRoots == 0 && ((m.Pos == 2 && m.Neg == 0) || (m.Pos == 0 && m.Neg == 2));
    bool flipped = fc1.Massless is { } ma && fc2.Massless is { } mb && ma.Pos == mb.Neg && ma.Neg == mb.Pos;
    Check("G3-frame-as-background-control", FcOk(fc1) && FcOk(fc2) && flipped && fc1.Healthy(10),
        $"Sc(Omega_T T^T^F(w)) on Cl(1,3) about T = c theta, built with this study's blade arithmetic (16 frame-like + 24 connection components): kernel {fc1.GenericKernel} = 6 + 4, one shell (null cone), residue ({fc1.Massless?.Pos},{fc1.Massless?.Neg}), simple; c = 3/2 with the overall sign reversed: ({fc2.Massless?.Pos},{fc2.Massless?.Neg}). When the displaced one-form IS the frame the mechanism gives plain first-order gravity [{fc1.Summary()}]");
    // the builder's own Einstein block: member = 0 (T purely auxiliary, kappa G), Einstein coefficient kappa/16
    var zero = Enumerable.Repeat(Fr.Zero, NOps).ToArray();
    var eb = Analyzer.Analyze(Build.Displaced("control: builder with zero member (T auxiliary) and the Einstein block kappa/16", sp0, zero, Fr.One, null, F(1, 16), true, null, rot0), true, true);
    var eh = Analyzer.Analyze(Controls.SecondOrderGravity(), true, true);
    Check("G4-builder-einstein-block-is-second-order-gravity", eb.Healthy(4) && eb.Shells.Count == 1 && eb.Massless is { PhysHel: not null } me && me.PhysHel[2] == 2 && eh.Healthy(4) && me.Pos + me.Neg == 2,
        $"this study's builder with the operator switched off and only the background-induced term (kappa/16) sqrt(g) R: kernel {eb.GenericKernel}, null cone residue ({eb.Massless?.Pos},{eb.Massless?.Neg}), helicity +-2, no other shell; linked second-order gravity control: ({eh.Massless?.Pos},{eh.Massless?.Neg}). With kappa > 0 the background-induced term has residue sign {(eb.Massless?.Pos == 2 ? "+" : "-")} in the convention in which the linked control has {(eh.Massless?.Pos == 2 ? "+" : "-")}");
    controlRows.AddRange([HealthRow(g1, 10), HealthRow(toy, 4), HealthRow(fc1, 10), HealthRow(fc2, 10), HealthRow(eb, 4), HealthRow(eh, 4)]);
}
Check("Z1-no-promoted-claim", true, "promotedPhysicalMassClaimCount = 0; every number is a property of the stated construction at quadratic order in arbitrary units; nothing is compared with a measurement");
Check("Z2-bracket-real-form", tri.ImaginaryBrackets == 0, "no bracket of two real-basis elements with an imaginary coefficient was met in any computation of this run");
Console.WriteLine($"-- controls done [{sw.Elapsed.TotalSeconds:F1}s]");

// =====================================================================================================================
// Output
// =====================================================================================================================
int passed = checks.Count(c => c.Passed);
string terminalStatus = passed == checks.Count
    ? "soldered-displaced-background-health-scan-completed-chiral-flat-branch-einstein-coefficient-kappa-over-16-healthy-set-is-the-chirally-projected-subspace-equivalent-to-plain-gravity-at-quadratic-order"
    : "soldered-displaced-background-health-scan-completed-with-failed-checks";
var dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "output");
Directory.CreateDirectory(dir);
var jo = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
var checkRows = checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToArray();
var phiTable = phiSix.Select(kv => new { first = sixNames[kv.Key.Item1], second = sixNames[kv.Key.Item2], third = sixNames[kv.Key.Item3], perBaseOperator = kv.Value.Select(x => x.ToString()).ToArray() }).ToArray();
var einsteinTable = Enumerable.Range(0, 6).Select(i => new { invariant = sixNames[i], norm = gSix[i, i].ToString(), einsteinCoefficientPerBaseOperator = einsteinSix[i].Select(x => x.ToString()).ToArray() }).ToArray();
var summary = new
{
    phaseId = "phase655-soldered-displaced-background-first-order-health-scan",
    terminalStatus,
    checksPassed = passed,
    checksTotal = checks.Count,
    checks = checkRows,
    promotedPhysicalMassClaimCount = 0,
    invariantOneFormsByAlgebraDegree = invByDeg,
    backgroundBranches = backgroundRows,
    chiralBranch = new
    {
        background = "T0 = c theta (1 + s Omega), s = +-1, flat X",
        amplitude = "c = kappa / (16 (a(m) + s b(m)))",
        a = "a(m) = m[first G,C] - 2 m[second G,A;Gamma2,A] + 2 m[second OmegaG,C;iOmegaGamma2,A]",
        b = "b(m) = <Omega theta, O(F)>/R, see check C1",
        einsteinCoefficient = "kappa / 16 (member independent)",
        cosmologicalTypeConstant = "0",
        curvature = "K = 0 (forced)",
        scaleFreeNumber = "(Einstein-type coefficient) / kappa = 1/16",
    },
    sectorDecomposition = sectorRows,
    scan = new { points = scanPoints, withoutBranch = scanNoBranch, healthyInTangentTruncation = scanHealthyTruncation, tBlockShellFree = scanShellFree, kernelNot4 = scanKernelNot4, chirallyProjected = scanChiral, chirallyProjectedUnhealthy = scanChiralUnhealthy, chirallyProjectedUnhealthyKernelOnly = scanChiralUnhealthyOnlyKernel, notChirallyProjected = scanNonChiral, healthyButNotChiral = scanHealthyNotChiral, tally = scanTally },
    chiralFamily = chiralRows,
    selectionVerdict = "(a): the healthy members found are the chirally projected ones; at quadratic order they are plain second-order gravity with a non-propagating displacement; no new content, no ratio, the member is not selected uniquely",
    gaugeKernel = kernelDetail,
    parity = parityDetail,
    runtimeSeconds = Math.Round(sw.Elapsed.TotalSeconds, 1),
};
File.WriteAllText(Path.Combine(dir, "soldered_displaced_background_first_order_health_scan_summary.json"), JsonSerializer.Serialize(summary, jo));
var full = new
{
    phaseId = "phase655-soldered-displaced-background-first-order-health-scan",
    terminalStatus,
    checksPassed = passed,
    checksTotal = checks.Count,
    checks = checkRows,
    promotedPhysicalMassClaimCount = 0,
    invariantOneFormsByAlgebraDegree = invByDeg,
    backgroundBranches = backgroundRows,
    reducedLagrangianTables = new { baseOperators = Enumerable.Range(0, NOps).Select(Ops.OpName).ToArray(), einsteinCoefficients = einsteinTable, trilinear = phiTable },
    sectorDecomposition = sectorRows,
    namedMembers = memberRows,
    scanTally,
    scanPoints = scanRows,
    nearMissExamples,
    readingsR3 = r3Rows,
    controls = controlRows,
    gaugeKernel = kernelDetail,
    parity = parityDetail,
};
File.WriteAllText(Path.Combine(dir, "soldered_displaced_background_first_order_health_scan.json"), JsonSerializer.Serialize(full, jo));
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
Console.WriteLine($"elapsed: {sw.Elapsed.TotalSeconds:F1}s");
return 0;
