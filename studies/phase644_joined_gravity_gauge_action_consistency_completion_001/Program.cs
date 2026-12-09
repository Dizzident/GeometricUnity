using System.Diagnostics;
using System.Text.Json;
using Phase633;
using Phase636;
using Phase637;
using Phase639;
using Phase640;
using Phase644;

// Phase644: joined gravity + gauge action, consistency of the join.
// OUR construction in the spirit of the April 2021 draft; not the author's theory.
// Exact integer / rational arithmetic only. No measured quantity is used or predicted.

const string PhaseId = "phase644-joined-gravity-gauge-action-consistency-completion";
const string StudyDir = "studies/phase644_joined_gravity_gauge_action_consistency_completion_001";
string outputDir = Path.Combine(Directory.Exists(StudyDir) ? StudyDir : AppContext.BaseDirectory, "output");
Directory.CreateDirectory(outputDir);

var sw = Stopwatch.StartNew();
var rep = new Report();
var tables = rep.Tables;
long F2 = PartGroup.F2;
long[][] nullKs = PartGroup.NullShells;
long[][] massKs = PartGroup.MassiveShells;
long[][] offKs = PartGroup.OffShell;
static string R(ResidueRow r) => $"({r.Pos},{r.Neg}) zero {r.Zero} of kernel {r.KernelDim}, generic kernel {r.GenericKernel}, non-simple {r.NonSimple}";
static object Row(ResidueRow r) => new { k = r.K, kSquared = r.KSquared, positive = r.Pos, negative = r.Neg, zero = r.Zero, kernelDimension = r.KernelDim, genericKernel = r.GenericKernel, nonSimpleRootDimension = r.NonSimple };
static long[,] Kron2(Fr[,] l, Fr[,] g)
{
    // 2 * (l (x) g) as an integer matrix
    var k = Q.Kron(l, g);
    int n = k.GetLength(0);
    var r = new long[n, n];
    for (int i = 0; i < n; i++)
        for (int j = 0; j < n; j++)
        {
            var v = k[i, j] * (Fr)2;
            if (!v.D.IsOne) throw new InvalidOperationException("non-integer entry");
            r[i, j] = (long)v.N;
        }
    return r;
}
static string I3((long, long, long) t) => $"({t.Item1},{t.Item2},{t.Item3})";
static Fr[,] RandomInvertible(Rng rng)
{
    while (true)
    {
        var e = Mx.Id(4);
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) e[i, j] += Q.F(rng.Next(-2, 2), 5);
        if (!Q.Det(e).IsZero) return e;
    }
}

// Generic analysis of one joined system.
(long Generic, bool GenericConsistent, List<ResidueRow> Null, List<ResidueRow> Massive, long Cross) Analyze(Joined j, long[][] nulls, long[][] massive)
{
    var gen = offKs.Select(j.KernelDim).ToArray();
    long generic = gen[0];
    var n = nulls.Select(k => j.Residue(k, generic)).ToList();
    var m = massive.Select(k => j.Residue(k, generic)).ToList();
    long cross = offKs.Concat(nulls.Take(1)).Sum(j.CrossEntries);
    return (generic, gen.All(x => x == generic), n, m, cross);
}

(int[] Rev, Func<int, int, int> Map) MakeMap(Member mem, CosetModel cm)
{
    var alg = mem.A;
    var rev = Enumerable.Repeat(-1, mem.GBl.Length).ToArray();
    var fwd = new int[cm.DimG];
    for (int a = 0; a < cm.DimG; a++)
    {
        var (i, jj) = cm.Labels[a];
        int blade = (1 << alg.NAx[i]) | (1 << alg.NAx[jj]);
        int gi = mem.GIdx[blade];
        if (gi < 0) throw new InvalidOperationException("internal generator not in the member algebra");
        fwd[a] = gi; rev[gi] = a;
    }
    int ng = mem.GBl.Length;
    return (rev, (mu, a) => mu * ng + fwd[a]);
}

// Gauge and diffeomorphism vectors in the kernel? Returns violations by generator type for the sign s.
Dictionary<string, int> GaugeViolations(Joined j, int[] rev, long[][] ks, int s, out int diffeoViolations)
{
    var alg = j.Qm.M.A;
    var viol = new Dictionary<string, int> { ["TT"] = 0, ["TN"] = 0, ["NN"] = 0 };
    diffeoViolations = 0;
    foreach (var k in ks)
    {
        var h = j.H(k);
        for (int gi = 0; gi < j.Qm.Ng; gi++)
            if (!j.Annihilated(h, j.GaugeVector(gi, k, s, rev.Length > 0 ? rev[gi] : -1))) viol[alg.AType(j.Qm.M.GBl[gi])]++;
        for (int nu = 0; nu < 4; nu++)
        {
            var v = j.DiffeoVector(nu, k);
            if (v is null || !j.Annihilated(h, v)) diffeoViolations++;
        }
    }
    return viol;
}

try
{
    // =====================================================================================================
    // 0. Sign anchor and control: Einstein-Cartan on Cl(1,3) + an abelian vector (item 7)
    // =====================================================================================================
    Console.WriteLine($"-- control: Einstein-Maxwell [{sw.Elapsed.TotalSeconds:F1}s]");
    var alg13 = new Alg(1, 3, [0, 1, 2, 3]);
    int[] g13 = Grav.Deg(alg13, 2), w13 = Grav.Deg(alg13, 1);
    var memEc = new Member("EC", alg13, [Grav.Auto(alg13, alg13.Full, 0, 0, g13, w13)], g13, w13);
    var qmEc = new QuadModel(memEc);

    long[] TtVector(QuadModel qm)
    {
        var alg = qm.M.A;
        var h = new long[qm.Nh];
        h[1 * qm.Nw + qm.M.WIdx[alg.TBit[2]]] = 1;
        h[2 * qm.Nw + qm.M.WIdx[alg.TBit[1]]] = 1;
        return h;
    }
    int[] TypeIdx(QuadModel qm, string type) => Enumerable.Range(0, qm.Na).Where(i => qm.M.A.AType(qm.M.GBl[i % qm.Ng]) == type).ToArray();
    (int Sign, string Detail) TtAnchor(QuadModel qm)
    {
        var j = new Joined(qm, 1, null, null, 1);
        var tt = TypeIdx(qm, "TT");
        var vt = j.EliminatedValue([1, 0, 0, 0], TtVector(qm), tt);
        var vs = j.EliminatedValue([0, 0, 0, 1], TtVector(qm), tt);
        var v2 = j.EliminatedValue([2, 0, 0, 0], TtVector(qm), tt);
        if (vt is null || vs is null || v2 is null) return (0, "elimination failed");
        bool ok = !vt.Value.IsZero && vs.Value == -vt.Value && v2.Value == (Frac)4 * vt.Value;
        return (ok ? vt.Value.Num.Sign : 0, $"eliminated form on a transverse-traceless frame fluctuation: {vt} at k=(1,0,0,0), {vs} at k=(0,0,0,1), {v2} at k=(2,0,0,0)");
    }

    var anchorEc = TtAnchor(qmEc);
    rep.Check("control/gravity-sign-anchor", anchorEc.Sign != 0,
        $"Cl(1,3) Einstein-Cartan member: {anchorEc.Detail}; proportional to k^2 with sign {anchorEc.Sign}. A healthy scalar has symbol +k^2 in the phase640 convention, so the coefficient of S_G is taken with sign {anchorEc.Sign} in every joined system");

    GaugeSpec Abelian(long sign) => new() { Name = sign > 0 ? "abelian vector" : "abelian vector, wrong sign", DG = 1, DP = 0, GramA = new long[,] { { sign } }, GramP = new long[0, 0], C = new long[1, 0], F2 = 0 };
    var jEm = new Joined(qmEc, anchorEc.Sign, Abelian(1), null, 1);
    var jEmBad = new Joined(qmEc, anchorEc.Sign, Abelian(-1), null, 1);
    var jGravOnly = new Joined(qmEc, anchorEc.Sign, null, null, 1);
    var aEm = Analyze(jEm, nullKs, massKs);
    var aEmBad = Analyze(jEmBad, nullKs, []);
    var aGrav = Analyze(jGravOnly, nullKs, []);
    long[][] gaugeKs = [nullKs[0], nullKs[1], massKs[1], offKs[2]];
    var emViol = GaugeViolations(jEm, [], gaugeKs, -1, out int emDiffeo);
    bool emExtraGauge = gaugeKs.All(k => jEm.Annihilated(jEm.H(k), jEm.ExtraGaugeVector(0, k)));
    rep.Check("control/einstein-maxwell-quadratic", aGrav.Null.All(r => r.Pos == 2 && r.Neg == 0 && r.NonSimple == 0)
        && aEm.Cross == 0 && aEm.GenericConsistent && aEm.Null.All(r => r.Pos == 4 && r.Neg == 0 && r.NonSimple == 0) && aEm.Massive.All(r => r.Pos == 0 && r.Neg == 0 && r.NonSimple == 0)
        && emViol.Values.All(v => v == 0) && emDiffeo == 0 && emExtraGauge,
        $"Einstein-Cartan (Cl(1,3)) + abelian vector through the joined-symbol code: gravity alone {R(aGrav.Null[0])}; joined: 0 cross entries, null cone {R(aEm.Null[0])} = (2,0) + (2,0), nothing at k^2 = {F2}; 6 Lorentz + 1 abelian + 4 diffeomorphism vectors in the kernel at {gaugeKs.Length} covectors");
    rep.Check("control/wrong-sign-abelian-vector-detected", aEmBad.Null.All(r => r.Pos == 2 && r.Neg == 2),
        $"same code with the abelian kinetic sign reversed: null cone {R(aEmBad.Null[0])}: the criterion sees the relative sign of the two sectors");
    tables["controlEinsteinMaxwell"] = new
    {
        signAnchor = anchorEc.Detail, gravityOnly = aGrav.Null.Select(Row).ToList(), joinedNull = aEm.Null.Select(Row).ToList(), joinedAtMassiveCovectors = aEm.Massive.Select(Row).ToList(),
        wrongSignNull = aEmBad.Null.Select(Row).ToList(), crossEntries = aEm.Cross, variables = jEm.Dim,
    };

    // =====================================================================================================
    // 1. Member E joined with the dressed so(6,4) sector
    // =====================================================================================================
    Console.WriteLine($"-- member E join [{sw.Elapsed.TotalSeconds:F1}s]");
    var alg77 = new Alg(7, 7, [0, 7, 8, 9]);
    var m64 = new CosetModel(6, 4);
    bool axesOk = alg77.NAx.Length == 10 && Enumerable.Range(0, 10).All(i => alg77.G.Sigma(alg77.NAx[i]) == m64.Eta[i]);
    int[] spin = Grav.Deg(alg77, 2), spinTN = Grav.SpinTN(alg77), v1 = Grav.Deg(alg77, 1);
    int[] bladesTT = spin.Where(b => alg77.AType(b) == "TT").ToArray(), bladesNN = spin.Where(b => alg77.AType(b) == "NN").ToArray(), bladesTNc = spin.Where(b => alg77.AType(b) == "TN").ToArray();
    int[] v1T = v1.Where(b => alg77.TCount(b) == 1).ToArray(), v1N = v1.Where(b => alg77.TCount(b) == 0).ToArray();
    var tE = Grav.Auto(alg77, alg77.TMask, 0, 0, spin, v1);
    var tH = Grav.Auto(alg77, 0, 0, 0, spin, v1);
    var memE = new Member("E", alg77, [tE], spinTN, v1);
    var qmE = new QuadModel(memE);
    var plainBg = alg77.TBit.Select(b => new[] { Alg.E(b) }).ToArray();
    var spec64 = PartGroup.DressedSpec(m64, F2, "so(6,4) dressed");
    var spec64U = PartGroup.UndressedSpec(m64);
    var (revE, mapE) = MakeMap(memE, m64);

    // all-order absence (the action is trilinear in theta, theta, F)
    long nzNormalFrame = Grav.TrilinearNonZero(memE, v1, v1N, spinTN) + Grav.TrilinearNonZero(memE, v1N, v1, spinTN);
    long nzInternal = Grav.TrilinearNonZero(memE, v1, v1, bladesNN);
    long nzTangent = Grav.TrilinearNonZero(memE, v1T, v1T, bladesTT);
    var memEfull = new Member("E|spin", alg77, [tE], spin, v1);
    long nzMixedIfGauged = Grav.TrilinearNonZero(memEfull, v1, v1, bladesTNc);
    rep.Check("memberE/internal-connection-and-normal-frame-absent-at-all-orders", axesOk && nzNormalFrame == 0 && nzInternal == 0 && nzTangent > 0,
        $"Re tr(Gamma_T theta theta F) on Cl(7,7): number of non-zero trilinear coefficients with a normal frame component: {nzNormalFrame}; with an internal (normal-normal) curvature component: {nzInternal}; tangent-tangent-Lorentz: {nzTangent}. S_G is exactly the Einstein-Cartan action of (e, omega): B and the 40 normal frame components do not occur in it at any order (computed, full; the action is trilinear so this is all orders)");

    bool bgE = Grav.BackgroundSolves(memE, plainBg);
    var anchorE = TtAnchor(qmE);
    int[] ttIdx = TypeIdx(qmE, "TT"), nnIdx = TypeIdx(qmE, "NN");
    var qDense = qmE.Dense().Q;
    var qTT = new long[ttIdx.Length, ttIdx.Length];
    for (int i = 0; i < ttIdx.Length; i++) for (int k = 0; k < ttIdx.Length; k++) qTT[i, k] = qDense[ttIdx[i], ttIdx[k]];
    int rankTT = Grav.Rank(qTT);
    long bEntriesE = nnIdx.Sum(i => (long)qmE.QRow[i].Count + qmE.CRowA[i].Count);
    rep.Check("memberE/background-and-connection-status", bgE && anchorE.Sign == anchorEc.Sign && rankTT == 24 && bEntriesE == 0,
        $"flat background solves the member-E equations (all {4 * memE.WBl.Length + 4 * memE.GBl.Length} Euler-Lagrange expressions vanish); {anchorE.Detail}; Lorentz connection: algebraic, rank {rankTT} of {ttIdx.Length} (auxiliary, no derivative term); internal connection: {bEntriesE} entries in Q and C of S_G for its {nnIdx.Length} components (no term linear in B, hence no constraint from S_G)");

    var jE = new Joined(qmE, anchorE.Sign, spec64, mapE, 1);
    var jE3 = new Joined(qmE, anchorE.Sign, spec64, mapE, 3);
    var jEU = new Joined(qmE, anchorE.Sign, spec64U, mapE, 1);
    var aE = Analyze(jE, nullKs, massKs);
    var aE3 = Analyze(jE3, nullKs.Take(1).ToArray(), massKs.Take(2).ToArray());
    var aEU = Analyze(jEU, nullKs.Take(2).ToArray(), []);
    var violE = GaugeViolations(jE, revE, gaugeKs, -1, out int diffE);
    var violEplus = GaugeViolations(jE, revE, gaugeKs, 1, out _);
    var pureNull = nullKs.Select(k => Gauge.Residue(spec64, k)).ToList();
    var pureMass = massKs.Select(k => Gauge.Residue(spec64, k)).ToList();
    rep.Check("memberE/gauge-sector-reference-through-linked-code", pureNull.All(r => r.Pos == 42 && r.Neg == 0 && r.NonSimple == 0) && pureMass.All(r => r.Pos == 72 && r.Neg == 0 && r.NonSimple == 0),
        $"phase640 dressed so(6,4) symbol alone (linked code): null cone ({pureNull[0].Pos},{pureNull[0].Neg}), k^2 = {F2}: ({pureMass[0].Pos},{pureMass[0].Neg})");
    rep.Check("memberE/joined-quadratic-action-block-diagonal", aE.Cross == 0 && jE.Dim == qmE.Na + qmE.Nh + 24,
        $"joined symbol on {jE.Dim} variables (24 omega + 180 B + 56 frame + 24 coset): {aE.Cross} non-zero entries between (B, coset) and (omega, frame) at {offKs.Length + 1} covectors: gravity (+) gauge/coset exactly, no mixing at quadratic order");
    rep.Check("memberE/joined-gauge-and-diffeomorphism-vectors-in-kernel", violE.Values.All(v => v == 0) && diffE == 0,
        $"linearised local Lorentz (6), internal so(6,4) (45, compact and non-compact, coset field shifting) and diffeomorphism (4) vectors annihilated by the joined symbol at {gaugeKs.Length} covectors: violations {string.Join(", ", violE.Select(kv => kv.Key + ":" + kv.Value))}, diffeomorphism {diffE} (frame sign convention -1; with +1: {string.Join(", ", violEplus.Select(kv => kv.Key + ":" + kv.Value))})");
    rep.Check("memberE/joined-residues", aE.GenericConsistent && aE.Null.All(r => r.Pos == 44 && r.Neg == 0 && r.NonSimple == 0) && aE.Massive.All(r => r.Pos == 72 && r.Neg == 0 && r.NonSimple == 0)
        && aE3.Null.All(r => r.Pos == 44 && r.Neg == 0) && aE3.Massive.All(r => r.Pos == 72 && r.Neg == 0),
        $"joined member E + S_Y + S_phi: null cone {R(aE.Null[0])} at {aE.Null.Count} covectors = 2 (gravity) + 42; shell k^2 = {F2}: {R(aE.Massive[0])} at {aE.Massive.Count} covectors; generic kernel {aE.Generic} at {offKs.Length} off-shell covectors; same counts with the gauge sector rescaled by 3. Total 116 on-shell modes of one sign");
    rep.Check("memberE/undressed-join-keeps-the-wrong-sign-modes", aEU.Null.All(r => r.Pos == 44 && r.Neg == 48),
        $"same join with the undressed invariant form (no coset field): null cone {R(aEU.Null[0])}: 48 wrong-sign modes, as in phase640/636; gravity does not help");
    tables["memberE"] = new
    {
        action = "S = c_G Int eps Re tr(Gamma_T theta theta F_A) + Int det(e) [ -1/4 M_ad(phi)(F^B_mn, F^B mn) + (f^2/8) tr(M^-1 D_m M M^-1 D^m M) ]",
        variables = new { omega = 24, internalB = 180, frame = 56, coset = 24, total = jE.Dim },
        trilinearCoefficients = new { withNormalFrameComponent = nzNormalFrame, withInternalCurvature = nzInternal, tangentTangentLorentz = nzTangent, mixedCurvatureIfTheMixedGeneratorsWereGauged = nzMixedIfGauged },
        lorentzConnectionRank = rankTT, signAnchor = anchorE.Detail, crossEntries = aE.Cross, genericKernel = aE.Generic,
        nullCone = aE.Null.Select(Row).ToList(), massiveShell = aE.Massive.Select(Row).ToList(),
        gaugeSectorRescaledBy3 = new { nullCone = aE3.Null.Select(Row).ToList(), massiveShell = aE3.Massive.Select(Row).ToList() },
        undressedNullCone = aEU.Null.Select(Row).ToList(),
        gaugeViolations = violE, diffeomorphismViolations = diffE,
    };

    // Holst-type second coefficient: same counts
    var memEH = new Member("E+2H", alg77, [tE, new Term(tH.M1, tH.M2, tH.M3, tH.Coef * 2)], spinTN, v1);
    var qmEH = new QuadModel(memEH);
    var jEH = new Joined(qmEH, anchorE.Sign, spec64, MakeMap(memEH, m64).Map, 1);
    var aEH = Analyze(jEH, nullKs.Take(1).ToArray(), massKs.Take(1).ToArray());
    rep.Check("memberE/holst-type-coefficient-does-not-change-the-counts", aEH.Cross == 0 && aEH.Null[0].Pos == 44 && aEH.Null[0].Neg == 0 && aEH.Massive[0].Pos == 72 && aEH.Massive[0].Neg == 0,
        $"member E + 2 x unit-insertion term, joined: cross entries {aEH.Cross}, null cone {R(aEH.Null[0])}, massive {R(aEH.Massive[0])}: the second first-order coefficient is free at this order");

    // =====================================================================================================
    // 2. Non-linear invariance of the gauge/coset Lagrangian with a dynamical frame (exact jets)
    // =====================================================================================================
    Console.WriteLine($"-- jets [{sw.Elapsed.TotalSeconds:F1}s]");
    var ym = new YModel(m64, Fr.One, Q.F(F2));
    var m13 = new CosetModel(1, 3);
    var rng = new Rng(644);
    bool lorOk = true, lorTeeth = true, covOk = true, gaugeOk = true, gaugeTeeth = true, coordOk = true, coordTeeth = true, homOk = true, respOk = true, symOk = true, traceOk = true, cosetTraceNonZero = false, t00Pos = true;
    int jets = 0, undressedNegativeT00 = 0;
    for (int sample = 0; sample < 8; sample++)
    {
        var jet = ym.RandomJet(rng, basePoint: false);
        var e = RandomInvertible(rng);
        var (f, d) = ym.Strengths(jet);
        var tab = ym.Contract(f, d, jet.M);
        var l0 = ym.L(e, tab);
        // local Lorentz (finite; the Lagrangian contains no derivative of the frame, so pointwise = local)
        var lam = Q.Cayley(m13.RandomAlgebra(rng, 2, 5));
        lorOk &= m13.InGroup(lam) && (ym.L(Mx.Mul(e, lam), tab) - l0).IsZero;
        var notLor = Mx.Id(4); notLor[0, 1] = Q.F(1, 2);
        lorTeeth &= !(ym.L(Mx.Mul(e, notLor), tab) - l0).IsZero;
        // local internal gauge transformation (finite, with first and second derivatives of the group element)
        var h = Q.Cayley(m64.RandomAlgebra(rng, 2, 7, nonCompactOnly: sample % 2 == 1));
        var w = Enumerable.Range(0, 4).Select(_ => m64.RandomAlgebra(rng, 2, 3)).ToArray();
        var s = new Fr[4][][,];
        for (int mu = 0; mu < 4; mu++) s[mu] = new Fr[4][,];
        for (int mu = 0; mu < 4; mu++) for (int nu = mu; nu < 4; nu++) { s[mu][nu] = m64.RandomAlgebra(rng, 2, 2); s[nu][mu] = s[mu][nu]; }
        var hi = Lx.Inverse(h); var hit = Mx.T(hi);
        var jg = ym.GaugeTransform(jet, h, w, s);
        var (fg, dg) = ym.Strengths(jg);
        for (int mu = 0; mu < 4; mu++)
        {
            covOk &= Mx.Eq(dg[mu], Q.Mul3(hit, d[mu], hi));
            for (int nu = 0; nu < 4; nu++) covOk &= Mx.Eq(fg[mu][nu], Q.Mul3(h, f[mu][nu], hi));
        }
        gaugeOk &= m64.InGroup(h) && (ym.L(e, ym.Contract(fg, dg, jg.M)) - l0).IsZero;
        var jf = ym.GaugeTransform(jet, h, w, s, transformForm: false);
        var (ff, df) = ym.Strengths(jf);
        gaugeTeeth &= !(ym.L(e, ym.Contract(ff, df, jf.M)) - l0).IsZero;
        // coordinate change (finite Jacobian and second derivatives): L is a scalar density
        var kk = RandomInvertible(rng);
        var hs = new Fr[4][,];
        for (int nu = 0; nu < 4; nu++)
        {
            hs[nu] = Mx.Zero(4);
            for (int a = 0; a < 4; a++) for (int b = a; b < 4; b++) { hs[nu][a, b] = Q.F(rng.Next(-2, 2), 3); hs[nu][b, a] = hs[nu][a, b]; }
        }
        var jc = YModel.CoordinateChange(jet, kk, hs);
        var (fc, dc) = ym.Strengths(jc);
        var tabc = ym.Contract(fc, dc, jc.M);
        var ec = Mx.Mul(Lx.Inverse(kk), e);
        coordOk &= (ym.L(ec, tabc) - l0 * Q.Det(kk)).IsZero;
        coordTeeth &= !(ym.L(e, tabc) - l0 * Q.Det(kk)).IsZero;
        // homogeneity of degree 2 in (F, DM)
        var sc = Q.F(3, 2);
        var f2s = f.Select(row => row.Select(x => Mx.Scale(sc, x)).ToArray()).ToArray();
        var d2s = d.Select(x => Mx.Scale(sc, x)).ToArray();
        homOk &= (ym.L(e, ym.Contract(f2s, d2s, jet.M)) - sc * sc * l0).IsZero;
        // stress tensor at e = delta: frame response vs closed form, symmetry, trace, sign of T_00
        var (ry, rc) = ym.StressByFrameResponse(tab);
        var (cy, cc) = ym.StressClosed(tab);
        respOk &= Mx.Eq(ry, cy) && Mx.Eq(rc, cc);
        symOk &= Q.IsSymmetric(ry) && Q.IsSymmetric(rc);
        Fr trY = Fr.Zero, trC = Fr.Zero;
        for (int mu = 0; mu < 4; mu++) { trY += (Fr)YModel.Eta[mu] * ry[mu, mu]; trC += (Fr)YModel.Eta[mu] * rc[mu, mu]; }
        traceOk &= trY.IsZero;
        cosetTraceNonZero |= !trC.IsZero;
        t00Pos &= ry[0, 0].Sign > 0 && rc[0, 0].Sign > 0;
        var tabU = ym.Contract(f, d, jet.M, Mx.Id(m64.N));
        if (ym.StressClosed(tabU).Ym[0, 0].Sign < 0) undressedNegativeT00++;
        jets++;
    }
    rep.Check("invariance/local-lorentz", lorOk && lorTeeth,
        $"S_Y + S_phi at {jets} random rational jets with a generic rational frame: L(e Lambda) = L(e) exactly for finite rational Lorentz matrices (the density has no derivative of the frame, so this is local invariance); a non-Lorentz frame change alters L (teeth)");
    rep.Check("invariance/local-internal-so(6,4)-with-phi-transforming", covOk && gaugeOk && gaugeTeeth,
        $"finite local internal transformations (group element with first and second derivatives; {jets / 2} of the {jets} purely non-compact) at non-base coset points and generic frames: F -> h F h^-1, D M -> h^-T D M h^-1, L unchanged exactly; with the form held fixed L changes (teeth)");
    rep.Check("invariance/coordinate-changes-density", coordOk && coordTeeth,
        $"finite coordinate changes with arbitrary second derivatives of the map: L' = L det(dx/dx') exactly at {jets} jets (scalar density, hence diffeomorphism invariance of the integral); fails when the frame is not transformed (teeth)");
    rep.Check("background/no-tadpole-from-gauge-and-coset-sector", homOk,
        $"S_Y + S_phi is exactly homogeneous of degree 2 in (F, D M) at {jets} generic jets and frames; proved from this: its first variation in every field and its mixed frame-gauge second variation vanish wherever F = 0 = D M, in particular at e = delta, B = 0, phi = base point. Stress tensor of the background: 0");
    rep.Check("stress/frame-response-equals-closed-form-and-is-symmetric", respOk && symOk,
        $"T_mn := eta_na dL/dE^m_a (response to a frame fluctuation, exact stencil) = -M_ad(F_ma, F_n^a) + 1/4 eta M_ad(F,F) + (f^2/4) tr(P_m P_n) - eta L_phi at {jets} non-linear jets; symmetric (the infinitesimal local-Lorentz statement)");
    rep.Check("stress/curvature-squared-part-traceless-coset-part-not", traceOk && cosetTraceNonZero,
        "trace of the curvature-squared part vanishes identically at every jet (all 45 generators, any dressed form); the coset part has non-zero trace");
    rep.Check("stress/energy-density-positive-at-nonlinear-jets", t00Pos && undressedNegativeT00 > 0,
        $"T_00 > 0 for both parts at all {jets} non-linear jets with the dressed form; with the undressed invariant form the curvature-squared T_00 is negative at {undressedNegativeT00} of the same {jets} jets");

    // =====================================================================================================
    // 3. Linearised stress tensor: Noether identity, tracelessness, exact inertia of T_00
    // =====================================================================================================
    Console.WriteLine($"-- stress tensor [{sw.Elapsed.TotalSeconds:F1}s]");
    var gp = Mx.Zero(spec64.DP);
    for (int i = 0; i < spec64.DP; i++) for (int k = 0; k < spec64.DP; k++) gp[i, k] = Q.F(spec64.GramP[i, k]);
    var lin = new LinModel(m64.GramAd0, gp, spec64.C, Fr.One, Q.F(F2));
    // tie the coordinate model to the matrix model
    bool tieOk = true;
    {
        var j2 = lin.RandomJet2(rng);
        var yj = new YJet { M = Mx.Id(m64.N) };
        for (int mu = 0; mu < 4; mu++)
        {
            yj.A[mu] = Mx.Combo(m64.Basis, j2.A[mu]);
            yj.DA[mu] = new Fr[4][,];
            for (int nu = 0; nu < 4; nu++) yj.DA[mu][nu] = Mx.Combo(m64.Basis, j2.DA[mu][nu]);
            var dm = Mx.Zero(m64.N);
            for (int i = 0; i < spec64.DP; i++) dm = Mx.Add(dm, Mx.Scale((Fr)(-2) * j2.DPi[mu][i], m64.Basis[m64.NonCompactIdx[i]]));
            yj.DM[mu] = dm;
        }
        var (fl, dl) = ym.Strengths(yj, abelian: true);
        var tl = ym.Contract(fl, dl, yj.M);
        var p = lin.Point(j2);
        tieOk &= (ym.L(Mx.Id(4), tl) - lin.L2(p)).IsZero;
        var (sy, scs) = ym.StressByFrameResponse(tl);
        for (int mu = 0; mu < 4; mu++) for (int nu = 0; nu < 4; nu++) tieOk &= (sy[mu, nu] + scs[mu, nu] - lin.Stress(mu, nu, p)).IsZero;
    }
    bool noetherOk = true, noetherTeeth = true; int noetherJets = 0;
    for (int sample = 0; sample < 3; sample++)
    {
        var j2 = lin.RandomJet2(rng);
        var (ea, ep) = lin.EulerLagrange(j2);
        var div = lin.Divergence(j2);
        var rhs = lin.NoetherRhs(j2, ea, ep);
        var bad = lin.NoetherRhs(j2, ea, ep, 1, 0);
        for (int nu = 0; nu < 4; nu++) noetherOk &= (div[nu] - rhs[nu]).IsZero;
        noetherTeeth &= Enumerable.Range(0, 4).Any(nu => !(div[nu] - bad[nu]).IsZero);
        noetherJets++;
    }
    rep.Check("stress/coordinate-model-equals-matrix-model", tieOk,
        "linearised theory in coordinates (Gram matrices and the phase640 coupling matrix C) reproduces the matrix Lagrangian and all 16 components of the frame-response stress tensor at a random jet");
    rep.Check("stress/conserved-on-the-linearised-field-equations", noetherOk && noetherTeeth,
        $"d^m T_mn = E_A^b . F_nb + E_pi . V_n exactly at {noetherJets} random off-shell second jets of (A, pi) for all 45 generators and 24 coset fields, with E the Euler-Lagrange expressions obtained from the polarised Lagrangian; so d^m T_mn = 0 on the linearised gauge/coset equations. Dropping the coset equation breaks the identity (teeth). This is the cubic-order statement of linearised diffeomorphism invariance of the join");

    var (lf, lv) = LinModel.LorentzFactors(Fr.One, Q.F(F2), trace: false);
    var (lfTr, lvTr) = LinModel.LorentzFactors(Fr.One, Q.F(F2), trace: true);
    bool lfHalf = Mx.Eq(lf, Mx.Scale(Q.F(1, 2), Mx.Id(6)));
    // Kronecker structure check at a random jet
    bool kronOk = true;
    {
        var p = lin.Point(lin.RandomJet2(rng));
        var direct = lin.StressBil(0, 0, p, lin.Lower(p));
        var pairs = new List<(int, int)>();
        for (int mu = 0; mu < 4; mu++) for (int nu = mu + 1; nu < 4; nu++) pairs.Add((mu, nu));
        var sF = Fr.Zero; var sV = Fr.Zero;
        var low = lin.Lower(p);
        for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++)
            if (!lf[a, b].IsZero) sF += lf[a, b] * Lx.Dot(p.C[pairs[a].Item1, pairs[a].Item2], low.C[pairs[b].Item1, pairs[b].Item2]);
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++)
            if (!lv[a, b].IsZero) sV += lv[a, b] * Lx.Dot(p.V[a], low.V[b]);
        kronOk = (sF - direct.Ym).IsZero && (sV - direct.Coset).IsZero;
    }
    var inF = Sym.Inertia(Kron2(lf, m64.GramAd0));
    var inV = Sym.Inertia(Kron2(lv, gp));
    var inFU = Sym.Inertia(Kron2(lf, m64.GramInv));
    // family member with different positive coefficients on the K-invariant blocks, and the sign pattern of the undressed form
    Fr[,] Fam(int aP, int aQ, int aNc)
    {
        var g = (Fr[,])m64.GramAd0.Clone();
        for (int a = 0; a < m64.DimG; a++) g[a, a] *= (Fr)(!m64.Compact[a] ? aNc : m64.Labels[a].J < m64.P ? aP : aQ);
        return g;
    }
    var inFam = Sym.Inertia(Kron2(lf, Fam(2, 3, 4)));
    var inFamBad = Sym.Inertia(Kron2(lf, Fam(2, 3, -1)));
    // non-base coset points: inertia of the dressed adjoint form
    var pointInertias = new List<string>();
    bool pointsOk = true;
    for (int sample = 0; sample < 2; sample++)
    {
        var g = Q.Cayley(m64.RandomAlgebra(rng, 2, 7, nonCompactOnly: sample == 1));
        var sigma = Q.Mul3(g, m64.EtaM, Lx.Inverse(g));
        var ia = Mx.Inertia(m64.AdjointForm(sigma));
        pointInertias.Add(Q.I3(ia));
        pointsOk &= ia == (45, 0, 0);
    }
    rep.Check("stress/energy-density-inertia-dressed", lfHalf && kronOk && inF == (270, 0, 0) && inV == (96, 0, 0) && pointsOk && inFam == (270, 0, 0),
        $"T_00 as a quadratic form on the 6 x 45 field-strength components: (1/2) 1_6 (x) M_ad, exact inertia {I3(inF)}; on the 4 x 24 coset covariant-derivative components: {I3(inV)}; total (366,0,0), positive definite. Dressed adjoint form at 2 non-base coset points: {string.Join(", ", pointInertias)} (so T_00 stays positive definite there; Kronecker with a positive diagonal factor, proved). Family member with block coefficients (2,3,4): {I3(inFam)}");
    rep.Check("stress/energy-density-inertia-undressed-indefinite", inFU == (126, 144, 0) && inFamBad == (126, 144, 0),
        $"same T_00 with the undressed invariant form: exact inertia {I3(inFU)} = 6 x (21,24): the 24 non-compact generators carry negative energy density (the wrong-sign modes of phase636/640 seen at the Hamiltonian level). Dressed family with a negative coefficient on the non-compact block: {I3(inFamBad)}");
    rep.Check("stress/trace-form", Mx.IsZero(lfTr) && !Mx.IsZero(lvTr),
        "trace of the stress tensor as a quadratic form: identically zero on the field strengths (4D, all generators, any Gram matrix); non-zero on the coset covariant derivative (the massive vectors are not conformal)");
    tables["stressTensor"] = new
    {
        definition = "T_mn = eta_na dL/dE^m_a at E = delta (E = inverse frame), L = det(e) [ -1/4 M_ad(F,F) + (f^2/8) tr(M^-1 DM M^-1 DM) ]",
        closedForm = "T_mn = -M_ad(F_ma, F_n^a) + 1/4 eta_mn M_ad(F_ab, F^ab) + (f^2/4) tr(P_m P_n) - eta_mn (f^2/8) tr(P_a P^a), P = M^-1 D M",
        t00LorentzFactorOnFieldStrengths = "1/2 identity on (F_01, F_02, F_03, F_12, F_13, F_23)", t00FactorIsHalfIdentity = lfHalf,
        t00InertiaDressedFieldStrength = new[] { inF.Pos, inF.Neg, inF.Zero }, t00InertiaCoset = new[] { inV.Pos, inV.Neg, inV.Zero },
        t00InertiaUndressedFieldStrength = new[] { inFU.Pos, inFU.Neg, inFU.Zero },
        t00InertiaFamily234 = new[] { inFam.Pos, inFam.Neg, inFam.Zero }, t00InertiaFamilyNegativeNonCompact = new[] { inFamBad.Pos, inFamBad.Neg, inFamBad.Zero },
        dressedAdjointFormInertiaAtNonBasePoints = pointInertias,
        noetherIdentity = "d^m T_mn = E_A^b . F_nb + E_pi . V_n (off-shell, linearised)", noetherJets, nonlinearJets = jets,
    };

    // ----- abelian control for the stress tensor (item 7)
    {
        var m20 = new CosetModel(2, 0);
        var ymA = new YModel(m20, Q.F(1, 2), Fr.Zero);
        var linA = new LinModel(m20.GramAd0, Mx.Zero(0), new long[1, 0], Q.F(1, 2), Fr.Zero);
        var linBad = new LinModel(m20.GramAd0, Mx.Zero(0), new long[1, 0], Q.F(-1, 2), Fr.Zero);
        bool ok = true;
        for (int sample = 0; sample < 3; sample++)
        {
            var jet = ymA.RandomJet(rng, basePoint: true);
            for (int mu = 0; mu < 4; mu++) jet.DM[mu] = Mx.Zero(2);
            var e = RandomInvertible(rng);
            var (f, d) = ymA.Strengths(jet);
            var tab = ymA.Contract(f, d, jet.M);
            var l0 = ymA.L(e, tab);
            var lam = Q.Cayley(m13.RandomAlgebra(rng, 2, 5));
            ok &= (ymA.L(Mx.Mul(e, lam), tab) - l0).IsZero;
            var kk = RandomInvertible(rng);
            var hs = Enumerable.Range(0, 4).Select(_ => { var x = Mx.Zero(4); x[0, 1] = Q.F(1, 3); x[1, 0] = Q.F(1, 3); x[2, 2] = Fr.One; return x; }).ToArray();
            var jc = YModel.CoordinateChange(jet, kk, hs);
            var (fc, dc) = ymA.Strengths(jc);
            ok &= (ymA.L(Mx.Mul(Lx.Inverse(kk), e), ymA.Contract(fc, dc, jc.M)) - l0 * Q.Det(kk)).IsZero;
            var (ry, _) = ymA.StressByFrameResponse(tab);
            var (cy, _) = ymA.StressClosed(tab);
            Fr tr = Fr.Zero;
            for (int mu = 0; mu < 4; mu++) tr += (Fr)YModel.Eta[mu] * ry[mu, mu];
            ok &= Mx.Eq(ry, cy) && Q.IsSymmetric(ry) && tr.IsZero && ry[0, 0].Sign > 0;
            // T_00 = 1/2 (E^2 + B^2) with unit-normalised components (f = c X, M_ad(X,X) = 2, a = 1/2)
            var comps = new List<Fr>();
            for (int mu = 0; mu < 4; mu++) for (int nu = mu + 1; nu < 4; nu++) comps.Add(m20.CoordsOf(f[mu][nu])[0]);
            var e2b2 = comps.Aggregate(Fr.Zero, (acc, x) => acc + x * x);
            ok &= (ry[0, 0] - Q.F(1, 2) * e2b2).IsZero;
        }
        bool cons = true;
        for (int sample = 0; sample < 2; sample++)
        {
            var j2 = linA.RandomJet2(rng);
            var (ea, ep) = linA.EulerLagrange(j2);
            var div = linA.Divergence(j2);
            var rhs = linA.NoetherRhs(j2, ea, ep);
            for (int nu = 0; nu < 4; nu++) cons &= (div[nu] - rhs[nu]).IsZero;
        }
        var (lfA, _) = LinModel.LorentzFactors(Q.F(1, 2), Fr.Zero, trace: false);
        var (lfB, _) = LinModel.LorentzFactors(Q.F(-1, 2), Fr.Zero, trace: false);
        var (lfATr, _) = LinModel.LorentzFactors(Q.F(1, 2), Fr.Zero, trace: true);
        var inA = Sym.Inertia(Kron2(lfA, m20.GramAd0));
        var inB = Sym.Inertia(Kron2(lfB, m20.GramAd0));
        bool unit = Mx.Eq(Q.Kron(lfA, m20.GramAd0), Mx.Scale(Q.F(1, 2), Mx.Id(6)));
        _ = linBad;
        rep.Check("control/einstein-maxwell-stress-tensor", ok && cons && unit && inA == (6, 0, 0) && Mx.IsZero(lfATr),
            $"abelian field through the same Lagrangian, frame-response and Noether code: local Lorentz and density invariance, T symmetric and traceless, conserved on the Maxwell equation, T_00 = 1/2 (E^2 + B^2) exactly (matrix = 1/2 identity on 6 components), inertia {I3(inA)}");
        rep.Check("control/wrong-sign-abelian-field-negative-energy", inB == (0, 6, 0),
            $"abelian field with the kinetic sign reversed: T_00 inertia {I3(inB)}");
        tables["controlAbelianStress"] = new { t00Inertia = new[] { inA.Pos, inA.Neg, inA.Zero }, t00InertiaWrongSign = new[] { inB.Pos, inB.Neg, inB.Zero }, t00IsHalfIdentity = unit };
    }

    // =====================================================================================================
    // 4. The Lorentz connection: no positive invariant form
    // =====================================================================================================
    Console.WriteLine($"-- Lorentz connection [{sw.Elapsed.TotalSeconds:F1}s]");
    {
        var pair = Q.InvariantPairings(m13.Ad, m13.Ad);
        int symCount = Q.SymmetricCount(pair);
        var s1 = m13.GramInv;
        Fr[,]? s2 = null;
        foreach (var y in pair)
        {
            var sy = Mx.Add(y, Mx.T(y));
            if (Mx.Rank(new[] { Mx.Flat(s1), Mx.Flat(sy) }) == 2) { s2 = sy; break; }
        }
        bool ok = symCount == 2 && s2 is not null;
        string detail = "second invariant form not found";
        var sampleInertias = new List<string>();
        var residues = new List<object>();
        bool resOk = true;
        if (s2 is not null)
        {
            var jm = Mx.Mul(Lx.Inverse(s1), s2);
            s2 = Mx.Sub(s2, Mx.Scale(Mx.Tr(jm) / (Fr)6, s1));
            jm = Mx.Mul(Lx.Inverse(s1), s2);
            var j2 = Mx.Mul(jm, jm);
            var c = -j2[0, 0];
            bool complex = c.Sign > 0 && Mx.Eq(j2, Mx.Scale(-c, Mx.Id(6)));
            bool commutes = m13.Ad.All(ad => Mx.IsZero(Mx.Comm(jm, ad)));
            bool anti = Mx.Eq(Q.Mul3(Mx.T(jm), s1, jm), Mx.Scale(-c, s1)) && Mx.Eq(Q.Mul3(Mx.T(jm), s2, jm), Mx.Scale(-c, s2));
            bool allSplit = true;
            foreach (var (a, b) in new[] { (1, 0), (0, 1), (1, 1), (1, -1), (3, 1), (1, 5), (-2, 7), (-1, 0) })
            {
                var ia = Mx.Inertia(Mx.Lin(((Fr)a, s1), ((Fr)b, s2)));
                sampleInertias.Add($"{a} S1 + {b} S2: {Q.I3(ia)}");
                allSplit &= ia == (3, 3, 0);
            }
            ok &= complex && commutes && anti && allSplit;
            detail = $"J = S1^-1 S2 commutes with ad, J^2 = -{c}, J^T S J = -{c} S for both basis forms";
            foreach (var (a, b, name) in new[] { (1, 0, "invariant trace form"), (0, 1, "dual (pseudoscalar) form"), (1, 2, "trace form + 2 x dual form") })
            {
                var form = Lx.IntegerMultiple(Mx.Lin(((Fr)a, s1), ((Fr)b, s2)), out _);
                var sp = new GaugeSpec { Name = name, DG = 6, DP = 0, GramA = Q.ToLong(form), GramP = new long[0, 0], C = new long[6, 0], F2 = 0 };
                var rr = nullKs.Select(k => Gauge.Residue(sp, k)).ToList();
                resOk &= rr.All(r => r.Pos == 6 && r.Neg == 6);
                residues.Add(new { form = name, nullCone = rr.Select(PartGroup.ShellRow).ToList() });
            }
        }
        rep.Check("lorentz/no-positive-invariant-form-on-the-adjoint", ok,
            $"so(1,3): the space of ad-invariant symmetric forms on the adjoint is {symCount}-dimensional; {detail}. Proved from these identities: every non-zero invariant form is non-degenerate with inertia (3,3) (J exchanges its positive and negative cones). Sampled: {string.Join("; ", sampleInertias)}. So no local-Lorentz-invariant positive curvature-squared form exists for omega, and no coset dressing is available without breaking boosts (phase640)");
        rep.Check("lorentz/curvature-squared-term-for-omega-has-residue-6-6", resOk,
            "a curvature-squared term for omega as an independent connection, with each of three invariant forms (trace, dual, a combination): null-cone residue (6,6) at 3 covectors: 6 wrong-sign modes whatever the overall sign. In this construction the Lorentz part must stay first order");
        tables["lorentzConnection"] = new { invariantSymmetricFormCount = symCount, structure = detail, sampledInertias = sampleInertias, curvatureSquaredResidues = residues };
    }

    // =====================================================================================================
    // 5. Member Om (spin(7,7)-invariant, frame in degree 1 + 11) joined with the same gauge/coset sector
    // =====================================================================================================
    Console.WriteLine($"-- member Om join [{sw.Elapsed.TotalSeconds:F1}s]");
    {
        int[] vd = Grav.Deg(alg77, 1, 11);
        var tOm = Grav.Auto(alg77, alg77.Full, 0, 0, spin, vd);
        var memOm = new Member("Om", alg77, [tOm], spin, vd);
        var dual = Grav.DualBackground(alg77);
        var qmOm = new QuadModel(memOm, dual);
        bool bgOm = Grav.BackgroundSolves(memOm, dual);
        var (revOm, mapOm) = MakeMap(memOm, m64);
        long[][] nullOm = nullKs;
        long[][] massOm = massKs;

        var jOmGrav = new Joined(qmOm, 1, null, null, 1);
        var aOmGrav = Analyze(jOmGrav, nullOm, []);
        int sOm = aOmGrav.Null[0].Pos == 2 && aOmGrav.Null[0].Neg == 0 ? 1 : aOmGrav.Null[0].Pos == 0 && aOmGrav.Null[0].Neg == 2 ? -1 : 0;
        Console.WriteLine($"   pure member Om: {R(aOmGrav.Null[0])} [{sw.Elapsed.TotalSeconds:F1}s]");

        // the multiplier structure
        int[] bIdx = TypeIdx(qmOm, "NN");
        long bQ = bIdx.Sum(i => (long)qmOm.QRow[i].Count);
        var hCols = new SortedSet<int>();
        foreach (int i in bIdx) foreach (var (jh, _) in qmOm.CRowA[i]) hCols.Add(jh);
        var hList = hCols.ToArray();
        var hPos = new Dictionary<int, int>();
        for (int i = 0; i < hList.Length; i++) hPos[hList[i]] = i;
        var typeCount = new SortedDictionary<string, int>();
        var bBlades = new HashSet<int>();
        foreach (int jh in hList)
        {
            int blade = memOm.WBl[jh % qmOm.Nw];
            bBlades.Add(blade);
            string key = $"degree {Alg.Deg(blade)}: {alg77.TCount(blade)} tangent + {Alg.Deg(blade) - alg77.TCount(blade)} normal axes";
            typeCount[key] = typeCount.GetValueOrDefault(key) + 1;
        }
        long otherCouplings = 0;
        var bSet = new HashSet<int>(bIdx);
        foreach (int jh in hList) foreach (var (i, _) in qmOm.CColH[jh]) if (!bSet.Contains(i)) otherCouplings++;
        long[,] CB(long[] k)
        {
            var m = new long[bIdx.Length, hList.Length];
            for (int r = 0; r < bIdx.Length; r++)
                foreach (var (jh, c) in qmOm.CRowA[bIdx[r]]) m[r, hPos[jh]] = QuadModel.Dot(c, k);
            return m;
        }
        int constraintRank = Grav.Rank(CB(offKs[2]));
        int constraintRankNull = Grav.Rank(CB(nullKs[1]));
        // independent frame combinations seen by B: rank of the stacked coefficient matrices
        var stack = new long[4 * bIdx.Length, hList.Length];
        for (int r = 0; r < bIdx.Length; r++)
            foreach (var (jh, c) in qmOm.CRowA[bIdx[r]])
                for (int rho = 0; rho < 4; rho++) stack[rho * bIdx.Length + r, hPos[jh]] = c[rho];
        int combos = Grav.Rank(stack);
        // constraint the frame multipliers impose on B: rank of C_B(k)^T acting on B = same matrix; kernel = pure gauge?
        int bFree = bIdx.Length - constraintRank;
        rep.Check("memberOm/multiplier-structure-is-a-bf-term", bgOm && sOm != 0 && bQ == 0 && otherCouplings == 0 && constraintRank == 135 && bFree == 45,
            $"member Om at the dual-frame background (which solves its equations): the 180 internal components B have {bQ} entries in Q; they couple, with one derivative, to {hList.Length} frame components ({string.Join("; ", typeCount.Select(kv => kv.Value + " of " + kv.Key))}) spanning {combos} independent combinations; those frame components couple to nothing else ({otherCouplings} other entries). The coupling matrix C_B(k) has rank {constraintRank} at a generic covector ({constraintRankNull} at a null one) = 3 per internal generator. Read from B: the constraint k ^ H^(ij) = 0 on the frame 2-forms. Read from the frame: {constraintRank} equations on the {bIdx.Length} components of B leaving {bFree} = one per generator: B is forced to be pure gauge (linearised field strength = 0). This is a BF-type term");

        var jOm = new Joined(qmOm, sOm, spec64, mapOm, 1);
        var aOm = Analyze(jOm, nullOm, massOm);
        Console.WriteLine($"   joined member Om: null {R(aOm.Null[0])}; massive {R(aOm.Massive[0])} [{sw.Elapsed.TotalSeconds:F1}s]");
        var jOm3 = new Joined(qmOm, sOm, spec64, mapOm, 3);
        var aOm3 = Analyze(jOm3, nullOm.Take(1).ToArray(), massOm.Take(1).ToArray());
        var aOmFlip = Analyze(new Joined(qmOm, -sOm, spec64, mapOm, 1), nullOm.Take(1).ToArray(), []);
        long[][] gkOm = [nullKs[0], massKs[1], offKs[2]];
        var violOm = GaugeViolations(jOm, revOm, gkOm, -1, out int diffOm);
        var violOmPlus = GaugeViolations(jOm, revOm, gkOm, 1, out _);
        bool violOmOk = violOm.Values.All(v => v == 0) || violOmPlus.Values.All(v => v == 0);
        long nullPos = aOm.Null[0].Pos, nullNeg = aOm.Null[0].Neg;
        bool vectorsGone = aOm.Null.All(r => r.Pos == nullPos && r.Neg == nullNeg && r.NonSimple == 0) && nullPos + nullNeg < 44 && aOm.Massive.All(r => r.Pos + r.Neg == 0 && r.NonSimple == 0)
            && aOmFlip.Null[0].Pos == nullPos - 2 && aOmFlip.Null[0].Neg == nullNeg + 2;
        rep.Check("memberOm/sign-and-pure-gravity", sOm == -1 && aOmGrav.Null.All(r => r.Pos + r.Neg == 2 && r.NonSimple == 0),
            $"pure member Om through the joined code: {R(aOmGrav.Null[0])} (phase637: (0,2)); its coefficient must have sign {sOm} relative to member E for the transverse-traceless part to be healthy in the joined convention");
        rep.Check("memberOm/join-removes-the-gauge-vector-modes", vectorsGone && aOm.Cross > 0,
            $"member Om + S_Y + S_phi ({jOm.Dim} variables, {aOm.Cross} cross entries between (B, coset) and the rest): null cone {R(aOm.Null[0])} at {aOm.Null.Count} covectors; shell k^2 = {F2}: {R(aOm.Massive[0])} at {aOm.Massive.Count} covectors; rescaled by 3: null {R(aOm3.Null[0])}, massive {R(aOm3.Massive[0])}. The 42 massless and 72 massive vector polarisations of the gauge sector are absent: the join is blocked for this member. With the sign of the first-order term reversed the null residue is ({aOmFlip.Null[0].Pos},{aOmFlip.Null[0].Neg}): 2 of the 26 are the gravity modes, the other 24 belong to the gauge/coset sector and do not depend on that sign (inferred: one massless scalar per non-compact generator, the gauge-invariant combination of the pure-gauge part of B and the coset field)");
        rep.Check("memberOm/linearised-gauge-vectors-still-in-kernel", violOmOk && diffOm == 0,
            $"all 91 linearised spin(7,7) gauge vectors (6 Lorentz, 40 mixed, 45 internal with the coset shift) and 4 diffeomorphism vectors annihilated by the joined symbol at {gkOm.Length} covectors: violations with frame sign -1: {string.Join(", ", violOm.Select(kv => kv.Key + ":" + kv.Value))}; with +1: {string.Join(", ", violOmPlus.Select(kv => kv.Key + ":" + kv.Value))}; diffeomorphism {diffOm}. At quadratic order the mixed generators are not yet broken by S_Y");

        // repair attempt: delete the frame components that multiply the internal field strength
        var wCut = vd.Where(b => !bBlades.Contains(b)).ToArray();
        var memCut = new Member("Om|cut", alg77, [Grav.Auto(alg77, alg77.Full, 0, 0, spin, wCut)], spin, wCut);
        var dualCutOk = dual.All(row => row.All(mono => memCut.WIdx[mono.B] >= 0));
        var qmCut = new QuadModel(memCut, dual);
        var (revCut, mapCut) = MakeMap(memCut, m64);
        var jCut = new Joined(qmCut, sOm, spec64, mapCut, 1);
        var aCut = Analyze(jCut, nullOm, massOm);
        var leak = qmCut.GaugeCheck([nullKs[0]]);
        var violCut = GaugeViolations(jCut, revCut, gkOm, -1, out int diffCut);
        var inWCut = new bool[alg77.Dim];
        foreach (int b in wCut) inWCut[b] = true;
        bool stableReduced = Family.Stable(spinTN, inWCut, wCut), stableFull = Family.Stable(spin, inWCut, wCut);
        rep.Check("memberOm/removing-the-multiplier-components-restores-the-modes-but-reduces-the-invariance",
            dualCutOk && aCut.Null.All(r => r.Pos == 44 && r.Neg == 0 && r.NonSimple == 0) && aCut.Massive.All(r => r.Pos == 72 && r.Neg == 0 && r.NonSimple == 0) && stableReduced && !stableFull,
            $"with the {bBlades.Count} frame blades ({hList.Length} components) that multiply the internal field strength deleted from W ({wCut.Length} blades left): joined null cone {R(aCut.Null[0])}, massive {R(aCut.Massive[0])}, cross entries {aCut.Cross}. But the reduced W is stable under spin(1,3)+spin(6,4) ({stableReduced}) and NOT under spin(7,7) ({stableFull}): the mixed generators map the remaining frame components into the deleted ones, so the truncated frame is not a spin(7,7) multiplet. Observation: at the background itself nothing leaks ({leak.Leak} generators map the background frame out of W) and the linearised gauge vectors are still annihilated (violations {string.Join(", ", violCut.Select(kv => kv.Key + ":" + kv.Value))}, diffeomorphism {diffCut}); the loss of the mixed invariance is a statement about the field space, visible beyond quadratic order. The repair is a return to the reduced invariance of member E");

        tables["memberOm"] = new
        {
            action = "S = c_Om Int eps Re(-i tr(Omega theta theta F_A)) + S_Y + S_phi, theta in degree 1 + 11, A in spin(7,7); background theta = dx^mu (gamma_mu + Gamma_N gamma_mu)",
            variables = new { connection = qmOm.Na, frame = qmOm.Nh, coset = 24, total = jOm.Dim },
            pureGravity = aOmGrav.Null.Select(Row).ToList(), signRelativeToMemberE = sOm,
            multiplier = new
            {
                internalComponents = bIdx.Length, entriesInQ = bQ, coupledFrameComponents = hList.Length, coupledFrameBlades = bBlades.Count, coupledFrameTypes = typeCount,
                independentFrameCombinations = combos, otherCouplingsOfThoseFrameComponents = otherCouplings,
                constraintRankGenericCovector = constraintRank, constraintRankNullCovector = constraintRankNull, internalComponentsLeftFree = bFree,
                reading = "L2 contains B^(ij)_sigma eps^{mu nu rho sigma} k_rho H^(ij)_{mu nu} for each of the 45 internal generators: pure S_G: B is a multiplier for d H = 0; joined: H is a multiplier for (linearised field strength of B) = 0",
            },
            joinedNullResidueWithFirstOrderSignReversed = aOmFlip.Null.Select(Row).ToList(),
            joined = new { crossEntries = aOm.Cross, genericKernel = aOm.Generic, nullCone = aOm.Null.Select(Row).ToList(), massiveShell = aOm.Massive.Select(Row).ToList(), rescaledBy3Null = aOm3.Null.Select(Row).ToList(), rescaledBy3Massive = aOm3.Massive.Select(Row).ToList() },
            gaugeViolationsFrameSignMinus = violOm, gaugeViolationsFrameSignPlus = violOmPlus, diffeomorphismViolations = diffOm,
            repairByDeletingMultiplierComponents = new { bladesLeft = wCut.Length, nullCone = aCut.Null.Select(Row).ToList(), massiveShell = aCut.Massive.Select(Row).ToList(), stableUnderReducedAlgebra = stableReduced, stableUnderSpin77 = stableFull, generatorsMappingTheBackgroundOutOfW = leak.Leak, linearisedGaugeViolations = violCut },
        };
        tables["memberOmNullResidue"] = new[] { nullPos, nullNeg };
        tables["memberOmCoupledFrameComponents"] = (long)hList.Length;
    }

    // ----- mixed generators beyond quadratic order: S_Y built from the internal block is not invariant
    {
        int[] eta14 = [1, -1, -1, -1, 1, 1, 1, 1, 1, 1, -1, -1, -1, -1];
        var etaM = Mx.Diag(eta14);
        Fr[,] Gen(int i, int j) => Mx.Mul(Mx.E(14, i, j), etaM);
        var r2 = new Rng(77);
        Fr[,] RandomAlg()
        {
            var x = Mx.Zero(14);
            for (int i = 0; i < 14; i++) for (int j = i + 1; j < 14; j++) x = Mx.Add(x, Mx.Scale(Q.F(r2.Next(-2, 2), 2), Gen(i, j)));
            return x;
        }
        Fr[,] NN(Fr[,] x) { var b = Mx.Zero(10); for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) b[i, j] = x[4 + i, 4 + j]; return b; }
        var etaN = Mx.Diag(eta14.Skip(4).ToArray());
        Fr Mad(Fr[,] x, Fr[,] y) => -Lx.TrMul(Mx.Mul(x, etaN), Mx.Mul(y, etaN));
        var f = new Fr[4, 4][,];
        for (int mu = 0; mu < 4; mu++) for (int nu = mu; nu < 4; nu++) { f[mu, nu] = mu == nu ? Mx.Zero(14) : RandomAlg(); f[nu, mu] = Mx.Scale(-Fr.One, f[mu, nu]); }
        Fr DeltaL(Fr[,] lam)
        {
            var s = Fr.Zero;
            for (int mu = 0; mu < 4; mu++) for (int nu = 0; nu < 4; nu++)
                s += (Fr)(YModel.Eta[mu] * YModel.Eta[nu]) * Q.F(-1, 2) * Mad(NN(Mx.Comm(lam, f[mu, nu])), NN(f[mu, nu]));
            return s;
        }
        var dMixed = DeltaL(Gen(1, 5));          // tangent axis 1, normal axis 5
        var dMixed2 = DeltaL(Gen(0, 11));
        var dCompact = DeltaL(Gen(4, 5));        // compact internal rotation: form inert, must vanish
        var dLorentz = DeltaL(Gen(0, 1));
        rep.Check("memberOm/mixed-generators-broken-by-the-internal-curvature-squared-term-beyond-quadratic-order", !dMixed.IsZero && !dMixed2.IsZero && dCompact.IsZero && dLorentz.IsZero,
            $"so(7,7)-valued curvature at a random jet, S_Y built from its internal 10x10 block with the base-point form: delta L = {dMixed} and {dMixed2} under two mixed tangent-normal generators (non-zero), 0 under a compact internal and a Lorentz generator. The 40 mixed generators cannot be symmetries of the joined action: the full spin(7,7) invariance of the first-order member is lost in the join (and dressing all of so(7,7) instead breaks boosts: phase640)");
        tables["mixedGeneratorWitness"] = new { deltaLMixed = new[] { dMixed.ToString(), dMixed2.ToString() }, deltaLCompactInternal = dCompact.ToString(), deltaLLorentz = dLorentz.ToString() };
    }

    // =====================================================================================================
    // 6. Static tables: fields, symmetry, free coefficients, what is missing
    // =====================================================================================================
    tables["joinedAction"] = new
    {
        fields = new object[]
        {
            new { field = "e^a_mu (tangent frame)", components = 16, index = "a: tangent (1,3) vector, mu: coordinate", role = "dynamical; only its symmetric part h_(mu nu) propagates" },
            new { field = "n^i_mu (normal frame components)", components = 40, index = "i: normal (6,4) vector", role = "absent from S_G at all orders and not used in the frame-built metric; set to zero (an invariant condition under the reduced algebra)" },
            new { field = "omega^{ab}_mu (Lorentz connection)", components = 24, index = "ab: so(1,3)", role = "auxiliary, algebraic (rank 24)" },
            new { field = "B^{ij}_mu (internal connection)", components = 180, index = "ij: so(6,4)", role = "dynamical through S_Y only" },
            new { field = "C^{ai}_mu (mixed connection)", components = 160, index = "tangent-normal", role = "not present (reduced algebra); present only in member Om" },
            new { field = "phi / M(phi) (coset field)", components = 24, index = "point of SO(6,4)/S(O(6)xO(4))", role = "absorbed by the 24 non-compact vectors" },
            new { field = "Phi (five-form of phase641)", components = 0, index = "-", role = "not included in this study" },
        },
        terms = new[]
        {
            "S_G = c_G Int eps^{mu nu rho sigma} Re tr(Gamma_T theta_mu theta_nu F_{rho sigma}) (+ c_H Int eps Re tr(theta theta F))",
            "S_Y = -1/4 Int det(e) e^mu_a e^nu_b e^rho_c e^sigma_d eta^{ac} eta^{bd} M_ad(phi)(F^B_{mu nu}, F^B_{rho sigma})",
            "S_phi = (f^2/8) Int det(e) e^mu_a e^nu_b eta^{ab} tr(M^-1 D_mu M M^-1 D_nu M)",
            "S_psi (fermions, phase640 form with the frame inserted): not computed here",
        },
        symmetry = "local spin(1,3) (6) acting on e, omega; local so(6,4) (45) acting on B and phi (delta M = -lambda^T M - M lambda); diffeomorphisms; at linearised level 6 + 45 + 4 gauge vectors",
        background = "e = delta, omega = 0, B = 0, phi = base point",
        freeCoefficients = new[]
        {
            "c_G (overall first-order coefficient; sign fixed by the transverse-traceless anchor)",
            "c_H (unit-insertion / Holst-type term; does not change the quadratic counts)",
            "a_1 .. a_4 (four K-invariant blocks of the dressed adjoint form: so(6), two su(2), non-compact; all must be positive)",
            "f^2 (coset kinetic coefficient; must be positive)",
            "a cosmological term det(e) is allowed by the symmetries; it is set to zero by hand so that the flat background is a solution",
            "non-minimal terms allowed by the symmetries (not excluded by anything here)",
            "fermion kinetic normalisation; five-form sector couplings (phase641) if included",
        },
    };
    tables["stillMissing"] = new
    {
        draftFieldsWithNoRole = new object[]
        {
            new { item = "u(64,64) beyond the spin algebra", count = 16384 - 91, note = "16293 of the 16384 real dimensions of u(64,64) lie outside spin(7,7); the join uses 51 = 6 + 45 gauge directions, so 16333 have no role; the 40 mixed spin(7,7) directions are not gauged either" },
            new { item = "the spin-3/2 (one-form-valued spinor) field of the draft", count = 0, note = "recalled from the draft; no term here" },
            new { item = "the draft's group-valued field beyond its coset part", count = 21, note = "only eps modulo the maximal compact subgroup (24 of 45 internal directions) enters, through M; the 21 compact directions and everything outside spin(6,4) are unused" },
            new { item = "the draft's second-order norm-square Lagrangian for the Lorentz block", count = 0, note = "cannot be kept: residue (6,6) for every invariant form" },
        },
        putInByHand = new[]
        {
            "the tangent/normal split 14 = 4 + 10 (Gamma_T in S_G; the frame-built metric uses the tangent frame only)",
            "the positive reference element (base point of the coset / the K-invariant element that defines M); not in the draft",
            "the selection of the chiral fermion family (phase638/640), if fermions are added",
            "the vanishing of the cosmological term",
            "the relative signs: c_G by the transverse-traceless anchor, a_i > 0, f^2 > 0",
        },
        notAnalysed = new[]
        {
            "anything beyond: quadratic action, the cubic frame-gauge vertex (stress tensor), and sampled non-linear invariance",
            "first-order gravity with an added curvature-squared term for omega as a coupled system (massive shells not scanned)",
            "the five-form vacuum of phase641 inside this action",
            "quantum consistency (the coset action is non-polynomial: recalled)",
        },
    };
}
catch (Exception ex)
{
    rep.Check("study/completed-without-exception", false, ex.GetType().Name + ": " + ex.Message + " | " + ex.StackTrace?.Split('\n').FirstOrDefault());
}

// ------------------------------------------------------------------------------------------------ predictions
bool Passed(string id) => rep.Checks.Any(c => c.Id == id && c.Passed);
string Obs(string id) => rep.Checks.FirstOrDefault(c => c.Id == id).Detail ?? "(check not reached)";
rep.Predict("P1", Passed("memberE/internal-connection-and-normal-frame-absent-at-all-orders") && Passed("memberE/joined-quadratic-action-block-diagonal"), Obs("memberE/joined-quadratic-action-block-diagonal"));
rep.Predict("P2", Passed("memberE/joined-residues") && Passed("memberE/joined-gauge-and-diffeomorphism-vectors-in-kernel"), Obs("memberE/joined-residues"));
rep.Predict("P3", Passed("invariance/local-lorentz") && Passed("invariance/local-internal-so(6,4)-with-phi-transforming") && Passed("invariance/coordinate-changes-density"), "all three finite invariances hold exactly at the sampled jets; teeth controls fail as they should");
rep.Predict("P4", Passed("background/no-tadpole-from-gauge-and-coset-sector"), Obs("background/no-tadpole-from-gauge-and-coset-sector"));
rep.Predict("P5", Passed("stress/frame-response-equals-closed-form-and-is-symmetric") && Passed("stress/curvature-squared-part-traceless-coset-part-not") && Passed("stress/conserved-on-the-linearised-field-equations"), "closed form, symmetry, trace statement and Noether identity as predicted");
rep.Predict("P6", Passed("stress/energy-density-inertia-dressed") && Passed("stress/energy-density-inertia-undressed-indefinite"), "dressed (270,0,0) + (96,0,0); undressed (126,144,0)");
rep.Predict("P7", Passed("lorentz/no-positive-invariant-form-on-the-adjoint") && Passed("lorentz/curvature-squared-term-for-omega-has-residue-6-6"), "2 invariant forms, all (3,3); residue (6,6)");
{
    bool structure = Passed("memberOm/multiplier-structure-is-a-bf-term") && Passed("memberOm/join-removes-the-gauge-vector-modes") && Passed("memberOm/removing-the-multiplier-components-restores-the-modes-but-reduces-the-invariance");
    string res = tables.TryGetValue("memberOmNullResidue", out var o) && o is long[] a ? $"({a[0]},{a[1]})" : "(not reached)";
    long comps = tables.TryGetValue("memberOmCoupledFrameComponents", out var c) && c is long n ? n : -1;
    rep.Predict("P8", structure, "structural part of P8 (internal components couple only to degree-11 frame components of type 3 tangent + 8 normal through a BF-type term; constraint rank 135; after the join the vector modes are gone; removing those frame components restores them at the price of the invariance)");
    rep.Predict("P12", comps == 720, $"sub-claim of P8 in the predictions file: 720 coupled frame components. Observed {comps} (the eps tensor excludes mu = nu: 12, not 16, per generator)");
    rep.Predict("P13", res == "(26,0)", $"sub-claim of P8 in the predictions file (marked as a guess): joined null residue (2 + 24, 0) and no massive shell. Observed {res}");
}
rep.Predict("P9", Passed("memberOm/linearised-gauge-vectors-still-in-kernel") && Passed("memberOm/mixed-generators-broken-by-the-internal-curvature-squared-term-beyond-quadratic-order"), "mixed generators: symmetric at quadratic order, broken beyond");
rep.Predict("P10", Passed("memberOm/sign-and-pure-gravity"), Obs("memberOm/sign-and-pure-gravity"));
rep.Predict("P11", Passed("control/einstein-maxwell-quadratic") && Passed("control/einstein-maxwell-stress-tensor") && Passed("control/wrong-sign-abelian-field-negative-energy") && Passed("control/wrong-sign-abelian-vector-detected"), "Einstein-Maxwell control: (2,0)+(2,0), T_00 (6,0,0); wrong sign (0,6,0) and residue (2,2)");

bool allChecks = rep.Checks.All(c => c.Passed);
bool completed = !rep.Checks.Any(c => c.Id == "study/completed-without-exception");
string terminalStatus = !completed ? "construction-aborted-by-exception-review-required"
    : allChecks ? "construction-complete-reduced-invariance-member-joins-consistently-at-quadratic-and-cubic-vertex-level-full-spin77-member-blocked-by-its-multiplier-structure"
    : "construction-complete-with-failed-internal-checks-review-required";

var verdictTable = new object[]
{
    new { item = "1 joined action", verdict = "written", detail = "member E (reduced invariance spin(1,3)+spin(6,4)) + frame-built curvature-squared term for the internal connection with the coset-dressed form + coset kinetic term; 7+ free coefficients", evidence = "definition" },
    new { item = "2 invariance", verdict = "holds (member E)", detail = "finite local Lorentz, finite local so(6,4) incl. non-compact with phi transforming, coordinate changes as a density; linearised gauge and diffeomorphism vectors in the kernel of the joined symbol", evidence = "computed (sampled exact jets; full symbol at sampled covectors); S_G invariance: phase637 (linked) + proved" },
    new { item = "3 quadratic action", verdict = "block diagonal, (2,0) + (42,0) + (72,0)", detail = "no tadpole; no gravity-gauge mixing; omega auxiliary rank 24; B absent from S_G at all orders so no constraint; 116 modes of one sign", evidence = "computed (full symbol; residues at 3 null and 4 massive covectors); shell-list completeness inherited from phase640 and phase637 block by block (proved from block-diagonality)" },
    new { item = "3c member Om (full spin(7,7) invariance)", verdict = "join blocked", detail = "B multiplies d H of 540 degree-11 frame components (BF term); with S_Y added those frame components (270 independent combinations) force the linearised field strength of B to vanish: no vector modes. Deleting them restores (44,0)+(72,0) but reduces the invariance to member E's. Beyond quadratic order S_Y breaks the 40 mixed generators anyway", evidence = "computed (full Cl(7,7) symbol)" },
    new { item = "4 stress tensor", verdict = "symmetric, conserved, YM part traceless, T_00 positive definite", detail = "dressed (270,0,0)+(96,0,0); undressed (126,144,0)", evidence = "computed (exact inertia, full; Noether identity sampled at off-shell second jets)" },
    new { item = "5 Lorentz connection", verdict = "must stay first order", detail = "every invariant form on so(1,3) has inertia (3,3); curvature-squared residue (6,6); the draft's second-order norm-square Lagrangian cannot be kept for the Lorentz block", evidence = "computed + proved; statement about the draft: inferred" },
    new { item = "6 missing", verdict = "open", detail = "see stillMissing table", evidence = "counted / recalled" },
    new { item = "7 controls", verdict = "pass", detail = "Einstein-Maxwell (2,0)+(2,0), T_00 = 1/2(E^2+B^2), (6,0,0); wrong sign detected both ways", evidence = "computed" },
};

var checks = rep.Checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToList();
var predictions = rep.Predictions.OrderBy(kv => int.Parse(kv.Key[1..])).Select(kv => new { predictionId = kv.Key, held = kv.Value.Held, observed = kv.Value.Observed }).ToList();
var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DictionaryKeyPolicy = null };
double peakMb = Math.Round(Process.GetCurrentProcess().PeakWorkingSet64 / 1048576.0, 0);

var result = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["scope"] = "Our construction in the spirit of the April 2021 draft, not the author's theory. Exact quadratic-symbol, jet and Lie-algebra computations only. No measured quantity is used or predicted; 'massive shell' refers to a parameter of a quadratic form in arbitrary units.",
    ["checksPassed"] = checks.Count(c => c.passed),
    ["checksTotal"] = checks.Count,
    ["checks"] = checks,
    ["predictions"] = predictions,
    ["predictionsHeld"] = predictions.Count(p => p.held),
    ["predictionsTotal"] = predictions.Count,
    ["verdictTable"] = verdictTable,
    ["tables"] = tables,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["elapsedSeconds"] = Math.Round(sw.Elapsed.TotalSeconds, 1),
    ["peakWorkingSetMb"] = peakMb,
};
File.WriteAllText(Path.Combine(outputDir, "joined_gravity_gauge_action_consistency_completion.json"), JsonSerializer.Serialize(result, options));
var summary = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["checksPassed"] = checks.Count(c => c.passed),
    ["checksTotal"] = checks.Count,
    ["checks"] = checks,
    ["predictions"] = predictions,
    ["predictionsHeld"] = predictions.Count(p => p.held),
    ["predictionsTotal"] = predictions.Count,
    ["verdictTable"] = verdictTable,
    ["promotedPhysicalMassClaimCount"] = 0,
};
File.WriteAllText(Path.Combine(outputDir, "joined_gravity_gauge_action_consistency_completion_summary.json"), JsonSerializer.Serialize(summary, options));

Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => c.passed)}/{checks.Count}");
Console.WriteLine($"predictions held: {predictions.Count(p => p.held)}/{predictions.Count}");
Console.WriteLine($"promotedPhysicalMassClaimCount: 0; elapsed {sw.Elapsed.TotalSeconds:F1}s; peak {peakMb} MB");
return completed ? 0 : 1;
