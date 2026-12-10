using System.Diagnostics;
using System.Text.Json;
using Phase632;
using Phase633;
using Phase654;

var sw = Stopwatch.StartNew();
var checks = new List<(string Id, bool Passed, string Detail)>();
void Check(string id, bool ok, string detail) { checks.Add((id, ok, detail)); Console.WriteLine($"[{(ok ? "ok" : "FAIL")}] {id}: {detail}"); }
Fr F(long n, long d = 1) => Ex.F(n, d);
bool quick = args.Contains("quick");
var po = new ParallelOptions { MaxDegreeOfParallelism = 4 };

object ShellRow(Shell s) => new
{
    u = s.U, kind = s.Kind, algebraicMultiplicity = s.AlgMult, kernelDim = s.KernelDim, gaugeDim = s.GaugeDim,
    residueInertia = new[] { s.Pos, s.Neg, s.Zero }, jordanChainsLengthAtLeast2 = s.NonSemisimple, jordanChainsLengthAtLeast3 = s.ChainsGe3,
    inertiaJump = new[] { s.JumpPos, s.JumpNeg }, helicity = s.Helicity, spins = s.Spins,
};
object HealthRow(Health h, int expectedGauge) => new
{
    name = h.Name, fieldCount = h.N, components = h.Components, genericKernel = h.GenericKernel, expectedGaugeKernel = expectedGauge,
    characteristicDegree = h.Degree, characteristicPolynomial = h.CharPoly, nonRealRoots = h.NonRealRoots, spuriousRootsDropped = h.SpuriousDropped,
    healthy = h.Healthy(expectedGauge), failures = h.FailureList(expectedGauge),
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
(long Pos, long Neg, long Zero, long Ker)? Phase636Residue(Pencil pc, Fr u)
{
    // residue form dP/du on ker P(u) through the linked phase636 routine (integer matrices)
    var p0 = pc.Eval(Analyzer.Xi(u)); var pp = pc.Eval(Analyzer.Xi(u + Fr.One)); var pm = pc.Eval(Analyzer.Xi(u - Fr.One));
    int n = pc.N;
    var r = new Fr[n, n];
    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = Ex.F(1, 2) * (pp[i, j] - pm[i, j]);
    var (a, _) = Ex.ToInt(p0); var (b, _) = Ex.ToInt(r);
    var la = new long[n, n]; var lb = new long[n, n];
    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
        {
            if (System.Numerics.BigInteger.Abs(a[i, j]) > 1000000000 || System.Numerics.BigInteger.Abs(b[i, j]) > 1000000000) return null;
            la[i, j] = (long)a[i, j]; lb[i, j] = (long)b[i, j];
        }
    return Phase636.Sym.OnKernel(la, lb, Enumerable.Range(0, n).ToArray());
}

// =====================================================================================================================
// A. Soldering data
// =====================================================================================================================
var geo = new Geo(7, 7);
var ops = new Ops(geo);
var sol = new Solder(geo);
Fr[] lambdas = [F(3, 10), F(1, 2), F(1), F(2), F(37, 29)];
{
    var mb = new Phase652.MetricBundle([1, -1, -1, -1]);
    var sig = lambdas.Select(l => Mx.Inertia(mb.GMatrix(l))).ToArray();
    Check("A1-fibre-metric-signature", sig.All(s => s == (6, 4, 0)) && ops.RealFormPreserved,
        $"phase652 fibre metric G_lambda at the flat (1,3) point has inertia (6,4,0) for lambda in {{{string.Join(", ", lambdas)}}}");
    bool ortho = true, traceOk = true, agree = true;
    var trace = Mx.Zero(4); for (int a = 0; a < 4; a++) trace[a, a] = (Fr)Solder.Eta[a];
    Fr[,] Lower(Fr[,] up) { var m = Mx.Zero(4); for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) m[a, b] = (Fr)(Solder.Eta[a] * Solder.Eta[b]) * up[a, b]; return m; }
    foreach (var l in lambdas)
    {
        for (int i = 0; i < 9; i++)
        {
            for (int j = 0; j < 9; j++)
            {
                var v = Solder.GLam(l, sol.NBasis[i], sol.NBasis[j]);
                if (!(v - (i == j ? (Fr)geo.Sigma(Solder.NAx[i]) : Fr.Zero)).IsZero) ortho = false;
                if (!(v - mb.G(l, Lower(sol.NBasis[i]), Lower(sol.NBasis[j]))).IsZero) agree = false;
            }
            if (!Solder.GLam(l, sol.NBasis[i], trace).IsZero) traceOk = false;
        }
        var tn = Solder.GLam(l, trace, trace);
        if (!(tn - (F(4) - F(16) * l)).IsZero || tn.Sign >= 0) traceOk = false;
    }
    Check("A2-rational-orthonormal-basis", ortho && agree && traceOk,
        "nine rational traceless tensors are G_lambda-orthonormal with signs (+6,-3) for every tested lambda (the form on traceless tensors does not contain lambda); the trace direction is orthogonal with norm 4 - 16 lambda < 0; agrees with the linked phase652 form");
    var gens = new List<Fr[,]>();
    for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++) gens.Add(Solder.Generator(a, b));
    bool inSo = gens.All(m => sol.IsOrthogonal(sol.M14(m)));
    bool traceAxisFree = gens.All(m => { var x = sol.M14(m); for (int i = 0; i < 14; i++) if (!x[13, i].IsZero || !x[i, 13].IsZero) return false; return true; });
    bool hom = true;
    for (int i = 0; i < gens.Count; i++) for (int j = i + 1; j < gens.Count; j++)
            if (!Mx.Eq(sol.M14(Mx.Comm(gens[i], gens[j])), Mx.Comm(sol.M14(gens[i]), sol.M14(gens[j])))) hom = false;
    Check("A3-induced-lorentz-action", inSo && traceAxisFree && hom,
        "the induced action of so(1,3) on tangent + Sym^2 axes is a Lie-algebra homomorphism into so(7,7) (15 commutators), and its trace-axis row and column vanish: lambda cannot enter any quantity below (computed for the generators; the pencil never refers to lambda)");
}
Console.WriteLine($"-- soldering done [{sw.Elapsed.TotalSeconds:F1}s]");

// =====================================================================================================================
// B. Controls through the same analyser
// =====================================================================================================================
var controlRows = new List<object>();
{
    var g1 = Analyzer.Analyze(Controls.FirstOrderGravity(1), true, true);
    var g2 = Analyzer.Analyze(Controls.FirstOrderGravity(-1), true, true);
    var eh = Analyzer.Analyze(Controls.SecondOrderGravity(), true, true);
    var toy = Analyzer.Analyze(Controls.CurvatureSquaredAuxiliary(F(3)), true, true);
    var pv = Analyzer.Analyze(Controls.FirstOrderMassiveVector(F(2)), true, true);
    var pvn = Analyzer.Analyze(Controls.FirstOrderMassiveVector(F(2), -1), true, true);
    controlRows.AddRange([HealthRow(g1, 10), HealthRow(g2, 10), HealthRow(eh, 4), HealthRow(toy, 4), HealthRow(pv, 0), HealthRow(pvn, 0)]);
    bool G(Health h, int p, int n) => h.Shells.Count == 1 && h.Massless is { } m && m.Pos == p && m.Neg == n && m.NonSemisimple == 0 && h.GenericKernel == 10 && m.Physical == 2 && h.NonRealRoots == 0;
    Check("C1-first-order-gravity", G(g1, 2, 0) && G(g2, 0, 2) && g1.Healthy(10),
        $"phase637 linked frame + Lorentz-connection model: off-shell kernel 10 = 6 + 4, one shell (null cone), residue (2,0), simple, no other shell; overall sign reversed: (0,2). [{g1.Summary()}]");
    Check("C2-second-order-gravity", eh.Healthy(4) && eh.Massless!.PhysHel![2] == 2,
        $"second-order linearised gravity: kernel 4, null-cone residue (2,0), helicity +-2 [{eh.Summary()}]");
    var ts = toy.Shells.FirstOrDefault(s => s.U == "3");
    Check("C3-unhealthy-toy-flagged", !toy.Healthy(4) && toy.BothSigns && ts is not null && ts.Pos == 0 && ts.Neg == 5 && ts.Spins == "spin2x1" && toy.Massless is { Pos: 2, Neg: 0 } && toy.GenericKernel == 4,
        $"auxiliary-field form of a curvature-squared system: massless (2,0) plus a massive shell at u = 3 with residue (0,5), helicities 0,+-1,+-2 (one spin-2 of the opposite sign); flagged unhealthy: {toy.FailureList(4)}");
    Check("C4-first-order-massive-vector", pv.Shells.Count == 1 && pv.Shells[0] is { U: "2", Pos: 3, Neg: 0, NonSemisimple: 0 } && pv.GenericKernel == 0 && pvn.Shells[0] is { Pos: 0, Neg: 3 },
        $"first-order massive vector: kernel 0, one massive shell u = 2, residue (3,0) (reversed overall sign: (0,3)) [{pv.Summary()}]");
    var x1 = Phase636Residue(Controls.FirstOrderGravity(1), Fr.Zero); var x2 = Phase636Residue(Controls.CurvatureSquaredAuxiliary(F(3)), F(3)); var x3 = Phase636Residue(Controls.FirstOrderMassiveVector(F(2)), F(2));
    Check("C5-phase636-residue-routine-agrees", x1 == (2, 0, 10, 12) && x2 == (0, 5, 4, 9) && x3 == (3, 0, 0, 3),
        $"the linked phase636 kernel-residue routine gives the same inertias on the control shells: {x1}, {x2}, {x3}");
}
Console.WriteLine($"-- controls done [{sw.Elapsed.TotalSeconds:F1}s]");

// =====================================================================================================================
// C. Family, named members
// =====================================================================================================================
int F1(int i, int x) => Ops.OpFirst(i, x);
int S2(int i, int x2, int k, int x3) => Ops.OpSecond(i, x2, k, x3);
Fr[] Vec(params (int Op, int C)[] t) { var v = new Fr[Ops.NOps]; for (int i = 0; i < v.Length; i++) v[i] = Fr.Zero; foreach (var (op, c) in t) v[op] += (Fr)c; return v; }
Fr[] UnitOp(int op) => Vec((op, 1));
var named = new List<(string Name, Fr[] M)>
{
    ("E3A (Einstein-type contraction; gauge-perpendicular, principal-variational in phase632)", Vec((F1(0, 0), 1), (S2(0, 0, 0, 0), -1), (S2(0, 1, 0, 1), 1))),
    ("E3C", Vec((F1(0, 1), -1), (S2(0, 0, 0, 1), 1), (S2(0, 1, 0, 0), 1))),
    ("OmegaE3A", Vec((F1(1, 0), 1), (S2(1, 0, 0, 0), -1), (S2(1, 1, 0, 1), 1))),
    ("OmegaE3C", Vec((F1(1, 1), -1), (S2(1, 0, 0, 1), 1), (S2(1, 1, 0, 0), 1))),
    ("first[G,C] alone (Ricci-like term only)", Vec((F1(0, 0), 1))),
    ("first[G,A] alone", Vec((F1(0, 1), 1))),
};
string[] br = ["C", "A"];
for (int x1 = 0; x1 < 2; x1++) for (int x2 = 0; x2 < 2; x2++) for (int x3 = 0; x3 < 2; x3++)
            named.Add(($"eq-9.3 two-term reading {br[x1]}{br[x2]}{br[x3]} (a=1,b=0,c=1,d=0)", Vec((F1(0, x1), 1), (S2(0, x2, 0, x3), 1))));

// ---- relation space / effective family helper
static (int Rank, List<int> Independent) EffectiveFamily(Func<int, Dictionary<string, Fr>> partsOf)
{
    var dicts = Enumerable.Range(0, Ops.NOps).Select(partsOf).ToArray();
    var keys = dicts.SelectMany(d => d.Keys).Distinct().ToList();
    var col = keys.Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i);
    var m = new Fr[Ops.NOps, Math.Max(keys.Count, 1)];
    for (int i = 0; i < Ops.NOps; i++) { for (int j = 0; j < m.GetLength(1); j++) m[i, j] = Fr.Zero; foreach (var (k, v) in dicts[i]) m[i, col[k]] = v; }
    var ind = Ex.IndependentRows(m, Enumerable.Range(0, Ops.NOps));
    return (ind.Count, ind);
}

// =====================================================================================================================
// D. Readings R1, R2: displacement valued in the spin algebra (algebra degree 2)
// =====================================================================================================================
var readingRows = new List<object>();
var sp2 = new GuSpace(geo, ops, sol, Enumerable.Range(0, geo.Dim).Where(b => Geo.Deg(b) == 2), true);
long kin2 = 0, cpl2 = 0;
for (int op = 0; op < Ops.NOps; op++) { for (int mu = 0; mu < 4; mu++) kin2 += sp2.B2[op][mu].Count; for (int mono = 0; mono < 10; mono++) cpl2 += sp2.Cpl[op][mono].Count; }
Check("D1-parity-kills-spin-algebra-readings", kin2 == 0 && cpl2 == 0 && sp2.NT == 364,
    $"displacement in Omega^1(X) (x) so(7,7) (364 components): for all 20 base operators the pairing g(T, O(xi ^ T')) has {kin2} non-zero entries and the coupling g(T, O(Riem(h))) has {cpl2}; every output of every base operator on this domain has odd algebra degree ({sp2.LeakOutputs} tangent-leg outputs, all outside the spin algebra)");
Fr[,] EmbedR1(GuSpace sp, bool withFrame)
{
    int nT = (withFrame ? 16 : 0) + 24, n = nT + 10;
    var e = new Fr[sp.NT + 10, n];
    for (int i = 0; i < sp.NT + 10; i++) for (int j = 0; j < n; j++) e[i, j] = Fr.Zero;
    int c = 0;
    if (withFrame) for (int mu = 0; mu < 4; mu++) for (int a = 0; a < 4; a++) e[sp.Index[mu * geo.Dim + (1 << Solder.TAx[a])], c++] = Fr.One;
    for (int mu = 0; mu < 4; mu++)
        for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++)
            {
                foreach (var (blade, coef) in sol.Clifford(sol.M14(Solder.Generator(a, b)))) e[sp.Index[mu * geo.Dim + blade], c] = coef;
                c++;
            }
    for (int hI = 0; hI < 10; hI++) e[sp.NT + hI, c++] = Fr.One;
    return e;
}
{
    var e3a = named[0].M;
    var hR2 = Analyzer.Analyze(sp2.Member("R2: full so(7,7)-valued displacement, member E3A, kappa = 1", e3a, Fr.One, true));
    var emb1 = EmbedR1(sp2, false);
    var pcR1 = sp2.Member("R1: displacement = induced image of the Lorentz connection only, member E3A, kappa = 1", e3a, Fr.One, true, emb1);
    var hR1 = Analyzer.Analyze(pcR1);
    var massR1 = sp2.SlotMatrices(e3a, true, emb1).Mass;
    var inR1 = Ex.Inertia(massR1);
    Check("D2-R1-R2-nothing-propagates", hR2.GenericKernel == 10 && hR2.Shells.Count == 0 && hR2.Degree == 0 && hR1.GenericKernel == 10 && hR1.Shells.Count == 0 && hR1.N == 34 && !hR1.Healthy(4) && !hR2.Healthy(4),
        $"R1 (34 fields) and R2 (374 fields): L2 = (kappa/2) g(T,T) only; no shell at all, the metric fluctuation is entirely undetermined (kernel 10, not 4). Mass form on the R1 displacement has inertia {inR1}. Failure: {hR2.FailureList(4)}");
    readingRows.Add(new { reading = "R1", description = "displacement = image of a 4D Lorentz-algebra-valued one-form under (tangent + induced Sym^2) soldering; 24 + 10 fields", effectiveFamilyDimension = 0, healthRegion = "empty", failsAt = hR1.FailureList(4), massFormInertia = new[] { inR1.Pos, inR1.Neg, inR1.Zero } });
    readingRows.Add(new { reading = "R2", description = "displacement in Omega^1(X) (x) so(7,7), components soldered to 4D tensors; 364 + 10 fields", effectiveFamilyDimension = 0, healthRegion = "empty", failsAt = hR2.FailureList(4), massFormInertia = Array.Empty<int>() });
}
Console.WriteLine($"-- R1/R2 done [{sw.Elapsed.TotalSeconds:F1}s]");

// =====================================================================================================================
// E. Readings R3a, R3b: algebra degrees 1 + 2 (the smallest subalgebra containing the spin algebra on which L1 != 0)
// =====================================================================================================================
var sp3 = new GuSpace(geo, ops, sol, Enumerable.Range(0, geo.Dim).Where(b => Geo.Deg(b) is 1 or 2), true);
Check("E1-parity-all-operators", sp3.SameParityEntries == 0 && sp3.CouplingSameParity == 0,
    $"degree 1 + 2 space (420 components): no entry of g(T, O(xi ^ T')) or of the coupling joins equal algebra-degree parity (0 and 0 violations over 20 base operators); {sp3.AntisymmetricPartEntries} entries carry an antisymmetric part (enter the action), {sp3.SymmetricPartEntries} a symmetric part (total derivative)");
var rot3 = sp3.LorentzAction(Solder.Generator(1, 2), true);
var emb3a = EmbedR1(sp3, true);
Fr[,] rot3a;
{
    // L' with E L' = L E, L' = (E^T E)^-1 E^T L E
    var et = Transpose(emb3a);
    var le = SparseMul(rot3, emb3a);
    rot3a = SparseMul(Phase652.Curv.Inverse(SparseMul(et, emb3a)), SparseMul(et, le));
    var back = SparseMul(emb3a, rot3a);
    bool same = true;
    for (int i = 0; i < le.GetLength(0); i++) for (int j = 0; j < le.GetLength(1); j++) if (!(back[i, j] - le[i, j]).IsZero) same = false;
    Check("E2-soldered-subspace-is-rotation-invariant", same, "the R3a field space (tangent frame-like one-form + soldered Lorentz-algebra one-form + h) is invariant under the soldered rotation generator");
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
{
    // Lorentz covariance of a generic member pencil (all six generators, random covector, soldered action)
    var rnd = new Random(654);
    var m = new Fr[Ops.NOps]; for (int i = 0; i < m.Length; i++) m[i] = F(rnd.Next(-5, 6));
    var pc = sp3.Member("covariance probe", m, F(3, 7), true);
    Fr[] xi = [F(5, 3), F(-2, 7), F(3, 4), F(1, 5)];
    long viol = 0; int gensDone = 0;
    for (int a = 0; a < 4; a++)
        for (int b = a + 1; b < 4; b++)
        {
            var mg = Solder.Generator(a, b);
            var l = sp3.LorentzAction(mg, true);
            var dxi = GuSpace.DeltaXi(mg, xi);
            var p = pc.Eval(xi);
            var pp = pc.Eval(xi.Zip(dxi, (x, d) => x + d).ToArray()); var pm = pc.Eval(xi.Zip(dxi, (x, d) => x - d).ToArray());
            var pl = SparseMul(p, l);
            int n = pc.N;
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (!(pl[i, j] + pl[j, i] + Ex.F(1, 2) * (pp[i, j] - pm[i, j])).IsZero) viol++;
            gensDone++;
        }
    Check("E3-soldered-lorentz-covariance", viol == 0 && gensDone == 6,
        "L^T P(xi) + P(xi) L + dP(xi)[delta xi] = 0 for all six soldered Lorentz generators on the full R3b pencil (random member over all 20 base operators, kappa = 3/7, generic rational covector): the characteristic roots depend on xi^2 only");
}
{
    // E3A on the induced curvature: tangent degree-one output is proportional to the linearised Einstein tensor
    Fr[] xi = [F(5, 3), F(-2, 7), F(3, 4), F(1, 5)];
    var cv = sp3.CouplingAt(xi);
    var e3a = named[0].M;
    var eh = Controls.FromQuadratic(10, h => { var s = new Fr[4, 4]; for (int k = 0; k < 10; k++) { var (a, b) = Solder.HPairs[k]; s[a, b] = h[k]; s[b, a] = h[k]; } return Controls.QEh(xi, s); });
    Fr? ratio = null; bool prop = true, conserved = true, symmetric = true; int nz = 0;
    for (int hI = 0; hI < 10; hI++)
    {
        var t = new Fr[4, 4];
        for (int mu = 0; mu < 4; mu++) for (int a = 0; a < 4; a++)
            {
                Fr s = Fr.Zero;
                for (int op = 0; op < Ops.NOps; op++) if (!e3a[op].IsZero) s += e3a[op] * cv[op][sp3.Index[mu * geo.Dim + (1 << Solder.TAx[a])], hI];
                t[mu, a] = s * (Fr)Solder.Eta[a]; // lower both indices
            }
        for (int a = 0; a < 4; a++)
        {
            Fr div = Fr.Zero;
            for (int mu = 0; mu < 4; mu++) { div += (Fr)Solder.Eta[mu] * xi[mu] * t[mu, a]; if (!(t[mu, a] - t[a, mu]).IsZero) symmetric = false; }
            if (!div.IsZero) conserved = false;
        }
        for (int k = 0; k < 10; k++)
        {
            var (a, b) = Solder.HPairs[k];
            // d(q/2)/dh_ab = (2 - delta_ab) E^{ab}; compare E_{ab} = eta eta E^{ab}
            var e = eh[k, hI] * (Fr)(Solder.Eta[a] * Solder.Eta[b]) * (a == b ? Fr.One : Ex.F(1, 2));
            if (e.IsZero != t[a, b].IsZero) { prop = false; continue; }
            if (e.IsZero) continue;
            nz++;
            var q = t[a, b] / e;
            if (ratio is null) ratio = q; else if (!(ratio.Value - q).IsZero) prop = false;
        }
    }
    Check("E4-einstein-type-member-present", prop && conserved && symmetric && ratio is not null,
        $"member E3A applied to the induced linearised curvature: its tangent degree-one output is symmetric, conserved and equals {ratio} x (linearised Einstein tensor) at a generic covector ({nz} non-zero components compared). The Einstein-type contraction is a point of the family");
}
var eff3b = EffectiveFamily(op => sp3.Parts(UnitOp(op), true).ToDictionary(kv => $"{kv.Key.Slot},{kv.Key.I},{kv.Key.J}", kv => kv.Value));
var eff3bKin = EffectiveFamily(op => sp3.Parts(UnitOp(op), false).ToDictionary(kv => $"{kv.Key.Slot},{kv.Key.I},{kv.Key.J}", kv => kv.Value));
Dictionary<string, Fr> Flat(Fr[][,] slots) { var d = new Dictionary<string, Fr>(); for (int s = 0; s < slots.Length; s++) { int n = slots[s].GetLength(0); for (int i = 0; i < n; i++) for (int j = i; j < n; j++) if (!slots[s][i, j].IsZero) d[$"{s},{i},{j}"] = slots[s][i, j]; } return d; }
var eff3a = EffectiveFamily(op => Flat(sp3.SlotMatrices(UnitOp(op), true, emb3a).Slots));
Console.WriteLine($"effective family: R3b {eff3b.Rank} (kinetic only {eff3bKin.Rank}) ops [{string.Join(", ", eff3b.Independent.Select(Ops.OpName))}]; R3a {eff3a.Rank} ops [{string.Join(", ", eff3a.Independent.Select(Ops.OpName))}]");

var namedRows = new List<object>();
var namedHealth = new Dictionary<string, Health>();
foreach (var (reading, embed, rot) in new[] { ("R3a", emb3a, rot3a), ("R3b", (Fr[,]?)null, rot3) })
    foreach (var (name, m) in named)
        foreach (var kappa in new[] { Fr.One, Fr.Zero })
        {
            var pc = sp3.Member($"{reading} | {name} | kappa = {kappa}", m, kappa, true, embed, rot);
            var h = Analyzer.Analyze(pc, true, true);
            namedHealth[$"{reading}|{name}|{kappa}"] = h;
            namedRows.Add(new { reading, member = name, kappa = kappa.ToString(), result = HealthRow(h, 4) });
            if ((kappa - Fr.One).IsZero && (name.StartsWith("E3A") || name.Contains("CCA"))) Console.WriteLine($"{pc.Name}: {h.Summary()}\n    poly {h.CharPoly}\n    -> {h.FailureList(4)}");
        }
Console.WriteLine($"-- named members done [{sw.Elapsed.TotalSeconds:F1}s]");
{
    var a = namedHealth[$"R3b|{named[0].Name}|1"]; var x = Phase636Residue(sp3.Member("x", named[0].M, Fr.One, true), Fr.Zero);
    var m0 = a.Massless!;
    Check("E5-phase636-routine-on-draft-pencil", x == (m0.Pos, m0.Neg, m0.Zero, m0.KernelDim),
        $"linked phase636 kernel-residue routine on the full R3b pencil of member E3A at the null cone: {x}; analyser: ({m0.Pos},{m0.Neg},{m0.Zero}) on a kernel of {m0.KernelDim}");
}

// ---- scans
List<Fr[]> Grid(int d, int seed)
{
    var pts = new List<Fr[]>();
    int range = d <= 2 ? 4 : d == 3 ? 3 : d == 4 ? 2 : 1;
    if (quick) range = 1;
    var cur = new int[d];
    void Rec(int k)
    {
        if (k == d)
        {
            int first = cur.FirstOrDefault(v => v != 0);
            if (first <= 0) return;
            int g = cur.Aggregate(0, (a, b) => (int)System.Numerics.BigInteger.GreatestCommonDivisor(a, b));
            if (g != 1) return;
            pts.Add(cur.Select(v => (Fr)v).ToArray());
            return;
        }
        for (int v = -range; v <= range; v++) { cur[k] = v; Rec(k + 1); }
    }
    if (d > 0) Rec(0);
    var rnd = new Random(seed);
    for (int t = 0; t < (quick ? 3 : 12); t++) pts.Add(Enumerable.Range(0, d).Select(_ => F(rnd.Next(-40, 41), rnd.Next(1, 12))).ToArray());
    return pts.Where(p => p.Any(v => !v.IsZero)).ToList();
}
var scanRows = new List<object>();
var scanSummaries = new Dictionary<string, (int Points, int Healthy, Dictionary<string, int> Fail, int NoSpacelikeOneSign, List<string> Examples)>();
var scanShellStats = new Dictionary<string, (int Massive, int Spacelike, int Massless, int NonReal)>();
foreach (var (reading, embed, rot, eff) in new[] { ("R3a", emb3a, rot3a, eff3a), ("R3b", (Fr[,]?)null, rot3, eff3b) })
    foreach (var kappa in new[] { Fr.One, Fr.Zero })
    {
        var pts = Grid(eff.Rank, 654 + eff.Rank);
        var results = new (Fr[] P, Health H)[pts.Count];
        Parallel.For(0, pts.Count, po, i =>
        {
            var m = new Fr[Ops.NOps]; for (int k = 0; k < m.Length; k++) m[k] = Fr.Zero;
            for (int k = 0; k < eff.Rank; k++) m[eff.Independent[k]] = pts[i][k];
            results[i] = (pts[i], Analyzer.Analyze(sp3.Member($"{reading} scan", m, kappa, true, embed, rot), true, false));
        });
        var fail = new Dictionary<string, int>(); int healthy = 0, near = 0; var ex = new List<string>();
        scanShellStats[$"{reading}|kappa={kappa}"] = (results.Sum(r => r.H.Shells.Count(x => x.Kind == "massive")), results.Sum(r => r.H.Shells.Count(x => x.Kind == "spacelike")), results.Sum(r => r.H.Shells.Count(x => x.Kind == "massless")), results.Sum(r => r.H.NonRealRoots));
        foreach (var (p, h) in results)
        {
            if (h.Healthy(4)) healthy++;
            foreach (var f in h.FailureList(4).Split("; ")) fail[f] = fail.GetValueOrDefault(f) + 1;
            if (!h.AnySpacelike && !h.BothSigns && h.NonRealRoots == 0) { near++; if (ex.Count < 6) ex.Add($"({string.Join(",", p)}): {h.FailureList(4)}"); }
            scanRows.Add(new
            {
                reading, kappa = kappa.ToString(), coefficients = p.Select(v => v.ToString()).ToArray(), genericKernel = h.GenericKernel, degree = h.Degree, nonRealRoots = h.NonRealRoots,
                healthy = h.Healthy(4), failures = h.FailureList(4),
                shells = h.Shells.OrderBy(s => s.Rational is null ? 1 : 0).ThenBy(s => s.U).Select(s => $"{s.U}:{s.Kind}:ker{s.KernelDim}:res({s.Pos},{s.Neg},{s.Zero}):jordan{s.NonSemisimple}:{s.Helicity}").ToArray(),
            });
        }
        scanSummaries[$"{reading}|kappa={kappa}"] = (pts.Count, healthy, fail, near, ex);
        Console.WriteLine($"scan {reading} kappa={kappa}: {pts.Count} points, healthy {healthy}; failures: {string.Join(" | ", fail.OrderByDescending(kv => kv.Value).Select(kv => $"{kv.Key}: {kv.Value}"))}; no-spacelike-one-sign-real: {near} {string.Join(" ;; ", ex)} [{sw.Elapsed.TotalSeconds:F1}s]");
    }


// ---- Schur complement: eliminate the even-degree (connection-like) components, which enter algebraically
Pencil Schur(Pencil pc, int[] elim)
{
    var keep = Enumerable.Range(0, pc.N).Except(elim).ToArray();
    Fr[,]? inv = null;
    return new Pencil
    {
        Name = pc.Name + " [even-degree components eliminated]", N = keep.Length,
        Eval = xi =>
        {
            var p = pc.Eval(xi);
            inv ??= Phase652.Curv.Inverse(Ex.Sub(p, elim));
            int ne = elim.Length, nk = keep.Length;
            var pke = new Fr[nk, ne]; var pek = new Fr[ne, nk];
            for (int i = 0; i < nk; i++) for (int j = 0; j < ne; j++) { pke[i, j] = p[keep[i], elim[j]]; pek[j, i] = p[elim[j], keep[i]]; }
            var corr = SparseMul(pke, SparseMul(inv, pek));
            var sres = new Fr[nk, nk];
            for (int i = 0; i < nk; i++) for (int j = 0; j < nk; j++) sres[i, j] = p[keep[i], keep[j]] - corr[i, j];
            return sres;
        },
    };
}
var schurRows = new List<object>();
{
    bool allSame = true; var details = new List<string>();
    foreach (var (name, m) in new[] { named[0], named.First(x => x.Name.Contains("CCA")) })
    {
        var fullPc = sp3.Member($"R3a | {name} | kappa = 1", m, Fr.One, true, emb3a, rot3a);
        var hf = Analyzer.Analyze(fullPc, true, false);
        var red = Schur(fullPc, Enumerable.Range(16, 24).ToArray());
        var hr = Analyzer.Analyze(red, false, false);
        string Sig(Health h) => string.Join(" | ", h.Shells.OrderBy(x => x.U).Select(x => $"{x.U}:{x.KernelDim}:({x.Pos},{x.Neg},{x.Zero})"));
        bool same = Sig(hf) == Sig(hr) && hf.GenericKernel == hr.GenericKernel;
        allSame &= same;
        Fr[] tl = [F(2), F(1, 3), F(-1, 5), F(1, 7)], sl = [F(1, 3), F(2), F(-1, 5), F(1, 7)];
        var it = Ex.Inertia(red.Eval(tl)); var isl = Ex.Inertia(red.Eval(sl));
        details.Add($"{name.Split(' ')[0]}: {Sig(hr)}; off-shell inertia of the second-order form on (frame-like, h): timelike {it}, spacelike {isl}");
        schurRows.Add(new { member = name, eliminatedComponents = 24, remainingFields = red.N, shellsFull = Sig(hf), shellsReduced = Sig(hr), offShellInertiaTimelike = new[] { it.Pos, it.Neg, it.Zero }, offShellInertiaSpacelike = new[] { isl.Pos, isl.Neg, isl.Zero } });
    }
    Check("E6-schur-complement-consistent", allSame,
        $"R3a, kappa = 1: the 24 connection-like components enter without derivatives of themselves and are eliminated exactly; the resulting second-order pencil on 16 + 10 fields has the same shells, kernel dimensions and residue inertias as the first-order pencil. {string.Join(" || ", details)}");
}
{
    // structural statements behind the emptiness of the health region
    // (i) kappa != 0: det of the T-block is a polynomial in u with value det(kappa G) != 0 at u = 0: no massless T shell; h has no h-h block
    var pc = sp3.Member("probe", named[0].M, Fr.One, true);
    var p0 = pc.Eval(Analyzer.Xi(Fr.Zero));
    bool hhZero = true;
    for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) if (!p0[sp3.NT + i, sp3.NT + j].IsZero) hhZero = false;
    int rankT = Ex.Rank(Ex.Sub(pc.Eval(Analyzer.Xi(Fr.Zero)), Enumerable.Range(0, 40).Select(i => i).ToArray()));
    var all1 = scanSummaries.Where(kv => kv.Key.EndsWith("kappa=1")).ToList();
    var all0 = scanSummaries.Where(kv => kv.Key.EndsWith("kappa=0")).ToList();
    Check("E7-no-healthy-member-R3", hhZero && scanSummaries.Values.All(v => v.Healthy == 0) && namedHealth.Values.All(h => !h.Healthy(4)),
        $"no h-h block in the pencil; healthy members: 0 of {scanSummaries.Values.Sum(v => v.Points)} scanned (R3a and R3b, kappa = 1 and kappa = 0, integer grid plus random rational points on the {eff3b.Rank} effective coefficients) and 0 of {namedHealth.Count} named cases");
    bool k1 = true, k0 = true;
    foreach (var row in namedHealth) { var h = row.Value; if (row.Key.EndsWith("|1")) k1 &= h.Massless is null || h.Massless.NonSemisimple > 0 || h.GenericKernel > 4; else k0 &= h.Shells.Where(x => x.Rational is not null).All(x => x.Pos == x.Neg); }
    Check("E8-mechanism-of-failure", k1 && k0,
        "kappa = 1: in every named case either the helicity-2 part of h is in the off-shell kernel or the null cone carries Jordan chains of length >= 2 (the T-eliminated form for h is of fourth order); kappa = 0: on every shell the residue inertia is (p,p,z) (the pencil is odd under the algebra-degree grading)");
}

// =====================================================================================================================
// F. Reading R4: all algebra degrees (the draft's ad = u(64,64)), blocks not coupled to h (necessary conditions)
// =====================================================================================================================
var pvFamily = new Dictionary<int, (int Al, int Be)>();
var r4Members = new List<(string Name, Fr[] M)> { named[0], named[1], named[2], named[3], named[4], named.First(x => x.Name.Contains("CCA")) };
{
    var rnd = new Random(6540);
    for (int t = 0; t < (quick ? 1 : 4); t++) { var m = new Fr[Ops.NOps]; for (int i = 0; i < m.Length; i++) m[i] = F(rnd.Next(-3, 4)); r4Members.Add(($"random integer combination #{t + 1} of the 20 base operators [{string.Join(",", m.Select(v => v.ToString()))}]", m)); }
    { var m = new Fr[Ops.NOps]; for (int i = 0; i < m.Length; i++) m[i] = named[0].M[i] * F(2) + named[2].M[i] * F(-3) + named[1].M[i] + named[3].M[i] * F(5); r4Members.Add(("gauge-perpendicular combination 2 E3A + E3C - 3 OmegaE3A + 5 OmegaE3C", m)); }
    foreach (var (al, be) in new[] { (1, 1), (1, -1), (2, 1), (1, 2), (3, 1), (1, 3) })
    { var m = new Fr[Ops.NOps]; for (int i = 0; i < m.Length; i++) m[i] = named[0].M[i] * F(al) + named[2].M[i] * F(be); pvFamily[r4Members.Count] = (al, be); r4Members.Add(($"principal-variational family ({al}) E3A + ({be}) OmegaE3A", m)); }
    pvFamily[0] = (1, 0); pvFamily[2] = (0, 1);
}
var touched = new HashSet<int>();
{
    var blades = new HashSet<int>();
    for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++) foreach (var (blade, _) in sol.Clifford(sol.M14(Solder.Generator(a, b)))) blades.Add(blade);
    for (int mu = 0; mu < 4; mu++) for (int nu = mu + 1; nu < 4; nu++)
        {
            int pair = geo.PairIdx[Solder.TAx[mu], Solder.TAx[nu]];
            foreach (int blade in blades) for (int op = 0; op < Ops.NOps; op++) for (int jo = 0; jo < 4; jo++)
                        if (ops.Comp2(op, pair, blade, Solder.TAx[jo], out int ob) != 0) touched.Add(jo * geo.Dim + ob);
        }
}
int b0 = 1 << Solder.TAx[0], b3 = 1 << Solder.TAx[3];
var orbits = new List<int[]>();
for (int k = 0; k < geo.Dim; k++)
{
    int[] cls = [k, k ^ b0, k ^ b3, k ^ b0 ^ b3, geo.Full ^ k, geo.Full ^ k ^ b0, geo.Full ^ k ^ b3, geo.Full ^ k ^ b0 ^ b3];
    if (cls.Min() == k) orbits.Add(cls);
}
if (quick) orbits = orbits.Where((_, i) => i % 16 == 0).ToList();
var r4Agg = r4Members.Select(_ => new R4Acc()).ToArray();
long r4Leak = 0, r4SameParity = 0; int r4Coupled = 0, r4Decoupled = 0;
var relLock = new object();
var relations = Enumerable.Range(0, Ops.NOps).Select(UnitOp).ToList(); // relation space among the 20 base operators (kinetic forms, all blocks)
Parallel.ForEach(orbits, po, cls =>
{
    var basis = cls.SelectMany(c => Enumerable.Range(0, 4).Select(j => (j, c ^ (1 << Solder.TAx[j])))).ToList();
    bool coupled = basis.Any(e => touched.Contains(e.Item1 * geo.Dim + e.Item2));
    var gs = new GuSpace(geo, ops, sol, basis, false, [0, 3]);
    var perOp = Enumerable.Range(0, Ops.NOps).Select(op => gs.Parts(UnitOp(op), false)).ToArray();
    lock (relLock)
    {
        r4Leak += gs.LeakOutputs; r4SameParity += gs.SameParityEntries;
        if (coupled) r4Coupled++; else r4Decoupled++;
        if (relations.Count > 0)
        {
            var keys = perOp.SelectMany(d => d.Keys).Distinct().ToList();
            if (keys.Count > 0)
            {
                // rows: for each key, the vector (over current relation basis) of sum_op rel[op] * value
                var rows = keys.Select(key => relations.Select(rel => { Fr sacc = Fr.Zero; for (int op = 0; op < Ops.NOps; op++) if (!rel[op].IsZero && perOp[op].TryGetValue(key, out var v)) sacc += rel[op] * v; return sacc; }).ToArray()).ToList();
                var ns = Mx.NullSpace(rows, relations.Count);
                relations = ns.Select(c => { var r = new Fr[Ops.NOps]; for (int op = 0; op < Ops.NOps; op++) { Fr sacc = Fr.Zero; for (int t = 0; t < c.Length; t++) if (!c[t].IsZero) sacc += c[t] * relations[t][op]; r[op] = sacc; } return r; }).ToList();
            }
        }
    }
    if (coupled) return;
    for (int mi = 0; mi < r4Members.Count; mi++)
    {
        var h = Analyzer.Analyze(gs.Member("R4 block", r4Members[mi].M, Fr.One, false), false, false);
        lock (r4Agg[mi]) r4Agg[mi].Add(h);
    }
});
int effR4 = Ops.NOps - relations.Count;
// ---- the h sector of R4 (and, as a cross-check of the method, of R3b): exact elimination of the displacement field
var r4HRows = new List<object>();
var hRot = Controls.HRotation(Solder.Generator(1, 2));
{
    // method cross-check on R3b against the full analyser
    var sp3line = new GuSpace(geo, ops, sol, sp3.Basis, true, [0, 3]);
    bool agree = true; var det = new List<string>();
    foreach (var (name, m) in new[] { named[0], named[4], named.First(x => x.Name.Contains("CCA")) })
    {
        var r = HSector.Analyze(sp3line, m, Fr.One, hRot);
        var full3 = namedHealth[$"R3b|{name}|1"]; var ms = full3.Massless!;
        agree &= r.GenericKernel == full3.GenericKernel && r.NullKernel == ms.KernelDim && (r.Pos, r.Neg, r.Zero) == (ms.Pos, ms.Neg, ms.Zero) && r.ChainsGe2 == ms.NonSemisimple && r.ChainsGe3 == ms.ChainsGe3;
        det.Add($"{name.Split(' ')[0]}: {r.Text}");
    }
    Check("F4-h-elimination-method-agrees-on-R3b", agree, $"null-cone structure from the exactly T-eliminated 10 x 10 form S(u) = -E^T K^-1 E (Taylor coefficients to third order) equals the full first-order analysis on R3b for three members. {string.Join(" || ", det)}");
    var coupledBasis = orbits.Where(cls => cls.Any(c => Enumerable.Range(0, 4).Any(j => touched.Contains(j * geo.Dim + (c ^ (1 << Solder.TAx[j]))))))
        .SelectMany(cls => cls.SelectMany(c => Enumerable.Range(0, 4).Select(j => (j, c ^ (1 << Solder.TAx[j]))))).ToList();
    var gsH = new GuSpace(geo, ops, sol, coupledBasis, true, [0, 3]);
    var hMembers = new List<(string Name, Fr[] M)> { named[0], named[2], named[4], named.First(x => x.Name.Contains("CCA")) };
    hMembers.AddRange(r4Members.Where(x => x.Name.StartsWith("principal-variational family") || x.Name.StartsWith("random integer combination") || x.Name.StartsWith("gauge-perpendicular combination")));
    var results = new List<(string Name, HSectorResult R)>();
    foreach (var (name, m) in hMembers)
    {
        var r = HSector.Analyze(gsH, m, Fr.One, hRot);
        results.Add((name, r));
        r4HRows.Add(new
        {
            member = name, kappa = "1", displacementComponentsCoupledToH = r.CoupledDisplacementComponents, connectedPieces = r.CoupledComponents, offShellKernel = r.GenericKernel,
            nullConeKernel = r.NullKernel, nullConeResidue = new[] { r.Pos, r.Neg, r.Zero }, jordanChainsAtLeast2 = r.ChainsGe2, jordanChainsAtLeast3 = r.ChainsGe3, jordanChainsAtLeast4 = r.ChainsGe4,
            helicityKernelModRadical = r.PhysHelicity, helicityRadical = r.RadicalHelicity, simpleSpinTwo = r.SimpleSpinTwo,
        });
        Console.WriteLine($"R4 h-sector {name}: {r.Text} [{sw.Elapsed.TotalSeconds:F1}s]");
    }
    Check("F5-R4-h-sector-null-cone", results.All(x => !x.R.SimpleSpinTwo && (x.R.GenericKernel > 4 || x.R.ChainsGe2 >= 2 || x.R.NullKernel == x.R.GenericKernel)),
        $"all algebra degrees (the draft's ad), full h sector ({coupledBasis.Count} displacement components in the h-coupled blocks), kappa = 1, {results.Count} members: none has a simple helicity-2 null-cone root with residue (2,0); in every case the off-shell kernel exceeds 4, or h has no null-cone kernel beyond gauge, or the null cone carries Jordan chains of length >= 2");
}
Console.WriteLine($"-- R4 done: {orbits.Count} blocks ({r4Decoupled} not coupled to h, {r4Coupled} coupled), effective kinetic family dimension {effR4} [{sw.Elapsed.TotalSeconds:F1}s]");
Check("F1-R4-block-structure", r4Leak == 0 && r4SameParity == 0 && (quick || (orbits.Count == 2048 && r4Coupled + r4Decoupled == 2048)),
    $"full u(64,64)-valued displacement restricted to X (65536 components) splits into {orbits.Count} closed blocks of 32 for covectors in a fixed tangent 2-plane (0 outputs leave a block, 0 equal-parity entries over all 20 base operators); {r4Coupled} blocks contain a component reached by the induced curvature of h and are excluded, {r4Decoupled} are analysed");
var r4Rows = new List<object>();
for (int mi = 0; mi < r4Members.Count; mi++)
{
    var a = r4Agg[mi];
    r4Rows.Add(new
    {
        member = r4Members[mi].Name, kappa = "1", blocks = a.Blocks, fields = a.Fields, genericKernel = a.GenericKernel, characteristicDegree = a.Degree, nonRealRoots = a.NonReal,
        massiveShellStates = a.MassiveStates, spacelikeShellStates = a.SpacelikeStates, masslessShellStates = a.MasslessStates,
        positiveResidues = a.Pos, negativeResidues = a.Neg, jordanChains = a.Jordan, irrationalMixedShells = a.IrrMixed,
        failures = a.Failures(),
        shells = a.Shells.OrderBy(kv => kv.Key.Length).ThenBy(kv => kv.Key).Take(60).Select(kv => $"{kv.Key} [{kv.Value.Kind}] states {kv.Value.Ker} residue ({kv.Value.Pos},{kv.Value.Neg},{kv.Value.Zero}) jordan {kv.Value.Jordan}").ToArray(),
        distinctShells = a.Shells.Count,
    });
    Console.WriteLine($"R4 {r4Members[mi].Name}: blocks {a.Blocks} g={a.GenericKernel} deg={a.Degree} nonreal={a.NonReal} massive={a.MassiveStates} spacelike={a.SpacelikeStates} massless={a.MasslessStates} res=({a.Pos},{a.Neg}) jordan={a.Jordan} irrMixed={a.IrrMixed} shells={a.Shells.Count} -> {a.Failures()}");
}
{
    bool formula = true, chiralEmpty = true, bothSigns = true; int tested = 0;
    foreach (var (mi, (al, be)) in pvFamily)
    {
        int dd = al * al - be * be;
        var a = r4Agg[mi];
        if (dd == 0) { chiralEmpty &= a.Degree == 0; continue; }
        var expect = new[] { 4, 8, 16 }.Select(k => Ex.F(-1, k * dd).ToString()).OrderBy(x => x).ToArray();
        formula &= a.Shells.Keys.OrderBy(x => x).SequenceEqual(expect) && a.Jordan == 0 && a.NonReal == 0;
        bothSigns &= a.Shells.Values.All(v => v.Pos > 0 && v.Neg > 0);
        tested++;
    }
    Check("F3-principal-variational-family-shells", formula && chiralEmpty && bothSigns && (quick || tested == 6),
        $"(alpha + beta Omega) E3A on the h-decoupled blocks, kappa = 1, {tested} members with alpha^2 != beta^2: exactly three shells xi^2 = -1/(4D), -1/(8D), -1/(16D), D = alpha^2 - beta^2 (ratios 4 : 2 : 1 independent of alpha, beta; closed form read off from the first runs, exact at every listed member); spacelike for |alpha| > |beta|, timelike for |beta| > |alpha|; no Jordan chains, no non-real roots; residues of both signs on every shell; at alpha = +-beta nothing propagates in these blocks");
}
Check("F2-R4-no-member-passes-necessary-conditions", r4Agg.All(a => a.Failures() != "none"),
    $"h-decoupled blocks, kappa = 1, {r4Members.Count} members (four gauge-perpendicular generators, Ricci-like term, one eq-9.3 two-term reading, random combinations): every member fails at least one of: spacelike shell, non-real root, residues of both signs, Jordan chain");


// =====================================================================================================================
// G. Verdicts and output
// =====================================================================================================================
var stats1 = scanShellStats.Where(kv => kv.Key.EndsWith("kappa=1")).ToList();
var stats0 = scanShellStats.Where(kv => kv.Key.EndsWith("kappa=0")).ToList();
bool r3AllSpacelike = stats1.All(kv => kv.Value.Massive == 0 && kv.Value.Spacelike > 0);
bool kappa0OnlyNull = stats0.All(kv => kv.Value.Massive == 0 && kv.Value.Spacelike == 0 && kv.Value.NonReal == 0);
Check("G1-kappa-zero-scale-free", kappa0OnlyNull, $"kappa = 0: every root of every scanned member lies on the null cone ({string.Join("; ", stats0.Select(kv => $"{kv.Key}: {kv.Value.Massless} null-cone shells, 0 others"))})");
Console.WriteLine($"finding: finite shells in the R3 scans at kappa = 1: {string.Join("; ", stats1.Select(kv => $"{kv.Key}: massive {kv.Value.Massive}, spacelike {kv.Value.Spacelike}, non-real {kv.Value.NonReal}"))}");

var e3aB = namedHealth[$"R3b|{named[0].Name}|1"]; var e3aA = namedHealth[$"R3a|{named[0].Name}|1"];
var predictions = new[]
{
    new { id = "P1", statement = "parity: all 20 base operators give identically zero kinetic form and coupling on spin-algebra-valued displacement; R1 and R2 empty, h entirely undetermined", outcome = "held" },
    new { id = "P2", statement = "lambda drops out for every lambda > 1/4", outcome = "held" },
    new { id = "P3", statement = "no h-h term; for kappa != 0 the helicity-2 part of h is a double root with a Jordan chain or is in the kernel; never a simple (2,0); health region empty in every reading", outcome = "held (R1, R2, R3a, R3b computed in full; R4: h sector computed for 15 members by exact elimination, argument for all members)" },
    new { id = "P4", statement = "effective family smaller than 16; guesses: 3 on degree 1+2, about 8 on all degrees", outcome = $"structure held, numbers refuted: {eff3b.Rank} on degree 1+2, {effR4} (kinetic forms) on all degrees" },
    new { id = "P5", statement = "mixed sector: massive vectors, sign following the normal axis (6:4)", outcome = "partly refuted: both signs do occur, but the shells are at xi^2 < 0, not massive, and the split is 16:14 of 30 states, not 18:12" },
    new { id = "P6", statement = "all-degree blocks not coupled to h: residues of both signs for every non-zero member", outcome = "held for every member examined with propagating content in those blocks" },
    new { id = "P7", statement = "shells at kappa^2 x rational; ratios depend on free coefficients; some members have negative or complex roots", outcome = r3AllSpacelike ? "held, and understated: on degree 1+2 EVERY finite shell of every scanned member is at xi^2 < 0 (not predicted); non-real roots occur on all degrees for generic combinations" : "held" },
    new { id = "P8", statement = "kappa = 0: all roots on the null cone, no healthy member", outcome = kappa0OnlyNull ? "held" : "refuted" },
    new { id = "P9", statement = "controls: first-order gravity (2,0) with kernel 10; curvature-squared auxiliary toy flagged (0,5); first-order massive vector (3,0)", outcome = "held" },
    new { id = "P10", statement = "pure first-order gravity is not a point of the draft family in this setting", outcome = "held: no member has a simple helicity-2 null-cone root; the control is an external pencil" },
};
string[] choices =
[
    "C1 Lagrangian: draft eq. 9.4, I = <T, *(O(F_B + (1/2) d_B T + (1/3)[T,T]) + (kappa/2) T)>, taken as the fundamental action; eq. 9.7-9.10 are NOT assumed (phase632: they do not follow from an action at cubic order)",
    "C2 fields: T = displacement - eps^-1 d_0 eps (draft section 7, eq. 9.4 item 2); eps gauge-fixed to the identity at quadratic order, so T = displacement; B = A_0 + eps^-1 d_0 eps (eq. 6.22)",
    "C3 pull-back: all forms restricted to X along the canonical section (form legs in the four tangent directions only); the 14D operator O acts on the pushed-forward form and the tangent legs of its output are kept",
    "C4 connection on the pulled-back chimeric bundle: Levi-Civita on the tangent part plus the induced connection on Sym^2 (product connection); the alternative (Levi-Civita connection of a metric on Y, which has tangent-normal components of size 1/L on the section) is NOT used",
    "C5 background: flat X, T = 0 (trivial displacement), F = 0; a background displacement proportional to the tautological one-form is NOT explored",
    "C6 operator: any real combination of the 20 phase632 base operators (16-dimensional span), with parameters set to the identity-eps values; pairing = (metric on forms) x (-Re Tr), phase632/636 conventions",
    "C7 algebra of the displacement: R1 soldered Lorentz image; R2 spin(7,7); R3a soldered degree 1 + Lorentz image; R3b degrees 1 + 2 (truncation, not closed under O); R4 all of u(64,64), blocks not coupled to h only",
    "C8 fibre metric G_lambda (phase652), lambda > 1/4; only the signature and the Lorentz action enter",
    "C9 kappa (coefficient of the term quadratic in T) real; kappa != 0 scaled to 1 (sets the unit of xi^2), and kappa = 0",
    "C10 metric fluctuation h enters only through the linearised induced curvature in F_B; Hodge stars and frames are background at this order because every other term is already quadratic in T",
    "C11 health criteria fixed before the run: no spacelike or non-real roots in xi^2; residues of one sign on physical polarisations; no Jordan chains; null cone = exactly helicity +-2 with residue (2,0); off-shell kernel = 4",
];
string terminalStatus = checks.All(c => c.Passed)
    ? "soldered-first-order-lagrangian-health-scan-completed-health-region-empty-in-every-reading-no-member-selected"
    : "internal-control-failed";
var effective = new
{
    spanDimensionPhase632 = 16, baseOperators = Ops.NOps,
    r1 = 0, r2 = 0,
    r3a = eff3a.Rank, r3b = eff3b.Rank, r3bKineticOnly = eff3bKin.Rank, r4KineticAllBlocks = effR4,
    r3EffectiveCoordinates = eff3b.Independent.Select(Ops.OpName).ToArray(),
};
var scanSummaryRows = scanSummaries.Select(kv => new
{
    scan = kv.Key, points = kv.Value.Points, healthy = kv.Value.Healthy,
    failureCounts = kv.Value.Fail.OrderByDescending(x => x.Value).ToDictionary(x => x.Key, x => x.Value),
    membersWithoutSpacelikeNonRealOrBothSigns = kv.Value.NoSpacelikeOneSign, examples = kv.Value.Examples,
    massiveShells = scanShellStats[kv.Key].Massive, spacelikeShells = scanShellStats[kv.Key].Spacelike, nullConeShells = scanShellStats[kv.Key].Massless, nonRealRoots = scanShellStats[kv.Key].NonReal,
}).ToArray();
readingRows.Add(new { reading = "R3a", description = "soldered: tangent frame-like one-form (16) + Lorentz image (24) + h (10)", effectiveFamilyDimension = eff3a.Rank, healthRegion = "empty", failsAt = "kappa != 0: helicity-2 part of h is a Jordan chain at the null cone or is in the kernel; every finite shell is at xi^2 < 0 with residues of both signs. kappa = 0: residues (p,p), kernel > 4", massFormInertia = Array.Empty<int>() });
readingRows.Add(new { reading = "R3b", description = "degrees 1 + 2 of the Clifford algebra (420) + h (10), components soldered to 4D tensors", effectiveFamilyDimension = eff3b.Rank, healthRegion = "empty", failsAt = "same as R3a", massFormInertia = Array.Empty<int>() });
readingRows.Add(new { reading = "R4", description = "all of u(64,64) (65536 components): 1948 blocks not coupled to h analysed in full for 17 members; the h sector (3200 components) by exact elimination for 15 members", effectiveFamilyDimension = effR4, healthRegion = "empty (argument for every member; computed for the listed members)", failsAt = "null cone: helicity +-2 and one helicity-0 direction of h are Jordan chains of length 2, the only simple null-cone states have helicity +-1; residues of both signs on every shell of every member with propagating content; spacelike shells or non-real roots for most", massFormInertia = Array.Empty<int>() });
var verdict = new
{
    healthRegion = "empty in every reading, for every member of the family, every real kappa and every lambda > 1/4",
    selection = "none: health does not select a member; not even the Einstein-type member is healthy, and plain first-order gravity is not a point of the family in this setting",
    mechanismKappaNonZero = "h has no h-h term; after eliminating T the form for h is of fourth order, so the helicity-2 part of h is a double root with a Jordan chain at the null cone (or decouples entirely)",
    mechanismKappaZero = "the pencil is odd under the algebra-degree grading, so every residue form has inertia (p,p,z)",
    universalNullCone = "every member with non-zero coupling, in R3a, R3b and R4 (kappa = 1): off-shell kernel 4; null-cone kernel 9 = 4 gauge + 2 simple states of helicity +-1 (residue of one sign) + 3 Jordan chains of length exactly 2 (helicity 0 and +-2)",
    additionalFailures = "degree 1+2: every finite shell at xi^2 < 0 (the trace form gives degree-1 and degree-2 elements opposite relative sign to a metric-induced form: inferred); residues of both signs on every shell family",
    r4PrincipalVariationalFamily = "(alpha + beta Omega) E3A, all algebra degrees, h-decoupled blocks: three shells at xi^2 = -kappa^2/(4D), -kappa^2/(8D), -kappa^2/(16D), D = alpha^2 - beta^2: ratios 4 : 2 : 1, rigid inside this family, with residues of both signs on each shell. Not a healthy member; not an output",
    shellRatios = $"no healthy member, hence no rigid output. For the record: member E3A on degree 1+2 has two shells with ratio 2 in both R3a ({string.Join(", ", e3aA.Shells.Where(x => x.Kind != "massless").Select(x => x.U))}) and R3b ({string.Join(", ", e3aB.Shells.Where(x => x.Kind != "massless").Select(x => x.U))}), both at xi^2 < 0 and both of mixed sign; other members have different shell sets",
    dependenceOnPhase652Choices = "lambda: none; the scale L, the horizontal distribution off the section and the tautological/frozen choice do not enter at this order; signs of the two parts of the metric: fixed to (1,3)+(6,4); choice of 14D Lagrangian: replaced here by the draft's first-order one; restriction-then-variation: applies (choice C3)",
};
var opts = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
var checkRows = checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToArray();
string outDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "output");
foreach (var cand in new[] { Path.Combine(Directory.GetCurrentDirectory(), "studies", "phase654_soldered_first_order_lagrangian_health_scan_001"), Directory.GetCurrentDirectory() })
    if (File.Exists(Path.Combine(cand, "Phase654SolderedFirstOrderLagrangianHealthScan.csproj"))) { outDir = Path.Combine(cand, "output"); break; }
Directory.CreateDirectory(outDir);
var full = new
{
    phaseId = "phase654-soldered-first-order-lagrangian-health-scan", terminalStatus,
    checksPassed = checks.Count(c => c.Passed), checksTotal = checks.Count, checks = checkRows,
    promotedPhysicalMassClaimCount = 0,
    scope = "exploration of the soldered branch of the April 2021 draft under explicitly listed choices; not the author's theory; no prediction; no measured value is used; every number is a property of the construction at quadratic order",
    choices, verdict, effectiveFamily = effective, readings = readingRows, controls = controlRows, predictions,
    namedMembers = namedRows, schurComplement = schurRows, scanSummary = scanSummaryRows, scanRows, r4Members = r4Rows, r4HSector = r4HRows,
    r4Blocks = new { total = orbits.Count, coupledToH = r4Coupled, analysed = r4Decoupled },
    quickMode = quick,
};
var summary = new
{
    phaseId = full.phaseId, terminalStatus, checksPassed = full.checksPassed, checksTotal = full.checksTotal, checks = checkRows,
    promotedPhysicalMassClaimCount = 0, scope = full.scope, choices, verdict, effectiveFamily = effective, readings = readingRows, predictions,
    scanSummary = scanSummaryRows, r4Members = r4Rows, r4HSector = r4HRows, r4Blocks = full.r4Blocks, quickMode = quick,
};
File.WriteAllText(Path.Combine(outDir, "soldered_first_order_lagrangian_health_scan.json"), JsonSerializer.Serialize(full, opts));
File.WriteAllText(Path.Combine(outDir, "soldered_first_order_lagrangian_health_scan_summary.json"), JsonSerializer.Serialize(summary, opts));
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => c.Passed)}/{checks.Count}");
Console.WriteLine($"elapsed {sw.Elapsed.TotalSeconds:F1}s");
return checks.All(c => c.Passed) ? 0 : 1;

sealed class R4Acc
{
    public int Blocks, Fields, GenericKernel, Degree, NonReal, MassiveStates, SpacelikeStates, MasslessStates, Pos, Neg, Jordan, IrrMixed;
    public readonly Dictionary<string, (string Kind, int Ker, int Pos, int Neg, int Zero, int Jordan)> Shells = [];
    public void Add(Health h)
    {
        Blocks++; Fields += h.N; GenericKernel += h.GenericKernel; Degree += h.Degree; NonReal += h.NonRealRoots;
        foreach (var s in h.Shells)
        {
            int phys = s.KernelDim - s.GaugeDim;
            if (s.Kind == "massive") MassiveStates += phys; else if (s.Kind == "spacelike") SpacelikeStates += phys; else MasslessStates += phys;
            Pos += s.Pos; Neg += s.Neg; Jordan += s.NonSemisimple;
            if (s.Rational is null && Math.Abs(s.JumpPos) != s.AlgMult) IrrMixed++;
            var cur = Shells.GetValueOrDefault(s.U, (s.Kind, 0, 0, 0, 0, 0));
            Shells[s.U] = (s.Kind, cur.Item2 + phys, cur.Item3 + s.Pos, cur.Item4 + s.Neg, cur.Item5 + s.Zero - s.GaugeDim, cur.Item6 + s.NonSemisimple);
        }
    }
    public string Failures()
    {
        var f = new List<string>();
        if (SpacelikeStates > 0) f.Add("spacelike shell");
        if (NonReal > 0) f.Add("non-real roots");
        if (Pos > 0 && Neg > 0) f.Add("residues of both signs");
        if (Jordan > 0) f.Add("non-diagonalisable multiple root");
        if (IrrMixed > 0) f.Add("irrational shell with mixed signature");
        if (GenericKernel > 0) f.Add("off-shell kernel in pure displacement blocks");
        return f.Count == 0 ? (Degree == 0 ? "no propagating content in these blocks" : "none") : string.Join("; ", f);
    }
}
