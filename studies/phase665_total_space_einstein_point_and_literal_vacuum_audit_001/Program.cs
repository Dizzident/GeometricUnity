using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P665;

// Phase665 - the draft-literal background: Levi-Civita connection of the tautological metric on the bundle of
// Lorentzian metrics over flat R^4; its unique Einstein point; the displacement equation on the invariant ansatz.
// Exact port and re-derivation of an exploratory Python computation (x666). OUR analysis; not the author's theory;
// no prediction; no comparison with observation. Criteria: predictions_before_run.txt.

var sw = Stopwatch.StartNew();
var checks = new List<Dictionary<string, object>>();
var tables = new Dictionary<string, object>();
var disagreements = new List<string>();
var recordNotes = new List<string>();
void Check(string id, bool passed, string detail)
{
    checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["passed"] = passed, ["detail"] = detail });
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}
var po = new ParallelOptions { MaxDegreeOfParallelism = 4 };
ulong seed = 665665665UL;
int RandInt(int lo, int hi)
{
    seed = seed * 6364136223846793005UL + 1442695040888963407UL;
    return lo + (int)((seed >> 33) % (ulong)(hi - lo + 1));
}
Q F(long n, long d = 1) => Q.F(n, d);
string repoRoot = AppContext.BaseDirectory;
while (!Directory.Exists(Path.Combine(repoRoot, "docs", "Reference")) && Path.GetDirectoryName(repoRoot) is { } parent) repoRoot = parent;

// =====================================================================================================
// A. Hypersurface model  Q = P^T diag(g, s) P
// =====================================================================================================
// ---- A1: n = 2, symbolic in (x1, x2, a, b, c, s, mu)
Rat x1 = Rat.V(Rat.X1), x2 = Rat.V(Rat.X2), ra = Rat.V(Rat.A), rb = Rat.V(Rat.B), rc = Rat.V(Rat.C), rs = Rat.V(Rat.S), rmu = Rat.V(Rat.LAM);
Rat R0 = Rat.Zero, R1 = Rat.One;
var g2 = new[,] { { ra, rb }, { rb, rc } };
var gi2 = new[,] { { rc.InvDet(), (-rb).InvDet() }, { (-rb).InvDet(), ra.InvDet() } };
var Pm2 = new[,] { { R1, R0, -x1 }, { R0, R1, -x2 }, { R0, R0, R1 } };
var Dm2 = new[,] { { ra, rb, R0 }, { rb, rc, R0 }, { R0, R0, rs } };
var Q2 = Rat.MatMul(Rat.MatMul(Rat.Transpose(Pm2), Dm2), Pm2);
var Pinv2 = new[,] { { R1, R0, x1 }, { R0, R1, x2 }, { R0, R0, R1 } };
var Dinv2 = new[,] { { gi2[0, 0], gi2[0, 1], R0 }, { gi2[1, 0], gi2[1, 1], R0 }, { R0, R0, R1.InvS() } };
var Qi2 = Rat.MatMul(Rat.MatMul(Pinv2, Dinv2), Rat.Transpose(Pinv2));
bool IsIdentity(Rat[,] m) { for (int i = 0; i < m.GetLength(0); i++) for (int j = 0; j < m.GetLength(1); j++) if (!(m[i, j] - (i == j ? R1 : R0)).IsZero) return false; return true; }
bool a1Inv = IsIdentity(Rat.MatMul(Q2, Qi2));
// block form of Q: Q_ij = g_ij, Q_i3 = -(g x)_i, Q_33 = x g x + s
var xr = new[] { x1, x2 };
bool a1Block = true;
for (int i = 0; i < 2; i++)
{
    for (int j = 0; j < 2; j++) if (!(Q2[i, j] - g2[i, j]).IsZero) a1Block = false;
    if (!(Q2[i, 2] + g2[i, 0] * x1 + g2[i, 1] * x2).IsZero) a1Block = false;
}
{
    var xgx = R0; for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) xgx += xr[i] * g2[i, j] * xr[j];
    if (!(Q2[2, 2] - xgx - rs).IsZero) a1Block = false;
}
bool a1Inv33 = (Qi2[2, 2] - R1.InvS()).IsZero;
Rat Det3(Rat[,] m) => m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1]) - m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0]) + m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);
bool a1Det = (Det3(Q2) - rs * new Rat(Rat.Det)).IsZero;
int[] coordVars = { Rat.X1, Rat.X2, Rat.A, Rat.B, Rat.C };
Rat[,] DerivM(Rat[,] m, int v) { int r = m.GetLength(0), c = m.GetLength(1); var d = new Rat[r, c]; for (int i = 0; i < r; i++) for (int j = 0; j < c; j++) d[i, j] = m[i, j].Deriv(v); return d; }
var W2 = coordVars.Select(v => Rat.MatMul(Qi2, DerivM(Q2, v))).ToArray();
var E2 = new[] { new[,] { { R1, R0 }, { R0, R0 } }, new[,] { { R0, R1 }, { R1, R0 } }, new[,] { { R0, R0 }, { R0, R1 } } };
var gE2 = E2.Select(e => Rat.MatMul(gi2, e)).ToArray();
Rat[,] FibreMetric2(Rat lamR)
{
    var m = new Rat[3, 3];
    for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) m[i, j] = (Rat.Trace(Rat.MatMul(gE2[i], gE2[j])) - lamR * Rat.Trace(gE2[i]) * Rat.Trace(gE2[j])).Reduced();
    return m;
}
var fib2 = FibreMetric2(rmu);
bool a1Induced = true;
for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++)
    {
        var ind = Rat.Trace(Rat.MatMul(W2[i], W2[j])) - rmu * Rat.Trace(W2[i]) * Rat.Trace(W2[j]);
        Rat tgt = i < 2 && j < 2 ? (F(2) * g2[i, j]).InvS() : i >= 2 && j >= 2 ? fib2[i - 2, j - 2] : R0;
        if (!(ind - tgt).IsZero) a1Induced = false;
    }
Check("A1-hypersurface-model-n2-symbolic", a1Inv && a1Block && a1Inv33 && a1Det && a1Induced,
    $"n = 2, symbolic in x, g, s, mu (polynomial identities): Q = P^T diag(g,s) P has blocks (g, -g x, x g x + s): {a1Block}; explicit inverse verified: {a1Inv}; (Q^-1)_33 = 1/s: {a1Inv33}; det Q = s det g: {a1Det}; induced form of tr(Q^-1 dQ Q^-1 dQ) - mu tr(Q^-1 dQ)^2 equals (2/s) g(dx,dx) + G_mu(dg,dg) on all 25 components: {a1Induced}");

// ---- A2: n = 4, exact at rational points; the two trace parts separately (hence every mu)
{
    var eta = new Q[] { 1, -1, -1, -1 };
    var sVals = new[] { F(1), F(-2), F(3, 5), F(-7, 4), F(5), F(-1, 3) };
    bool ok = true; int pts = 0; var rows = new List<Dictionary<string, object>>();
    for (int trial = 0; trial < 6; trial++)
    {
        Q[,] Am;
        while (true) { Am = new Q[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) Am[i, j] = RandInt(-3, 3); if (!Lin.Det(Am).IsZero) break; }
        var etaM = new Q[4, 4]; for (int i = 0; i < 4; i++) etaM[i, i] = eta[i];
        var g0 = Lin.Mul(Lin.Mul(Lin.Transpose(Am), etaM), Am);
        var xv = Enumerable.Range(0, 4).Select(_ => F(RandInt(-5, 5), RandInt(1, 3))).ToArray();
        var s = sVals[trial];
        var P = new Q[5, 5]; for (int i = 0; i < 5; i++) P[i, i] = 1; for (int i = 0; i < 4; i++) P[i, 4] = -xv[i];
        var D = new Q[5, 5]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) D[i, j] = g0[i, j]; D[4, 4] = s;
        var Pt = Lin.Transpose(P);
        var Qm = Lin.Mul(Lin.Mul(Pt, D), P); var Qi = Lin.Inverse(Qm);
        var dQ = new List<Q[,]>(); var Es = new List<Q[,]>();
        for (int i = 0; i < 4; i++)
        {
            var dP = new Q[5, 5]; dP[i, 4] = -1;
            var t1 = Lin.Mul(Lin.Mul(Lin.Transpose(dP), D), P); var t2 = Lin.Mul(Lin.Mul(Pt, D), dP);
            var d = new Q[5, 5]; for (int r = 0; r < 5; r++) for (int c = 0; c < 5; c++) d[r, c] = t1[r, c] + t2[r, c];
            dQ.Add(d);
        }
        for (int i = 0; i < 4; i++) for (int j = i; j < 4; j++)
            {
                var E = new Q[4, 4]; E[i, j] = 1; E[j, i] = 1; Es.Add(E);
                var E5 = new Q[5, 5]; E5[i, j] = 1; E5[j, i] = 1;
                dQ.Add(Lin.Mul(Lin.Mul(Pt, E5), P));
            }
        var W = dQ.Select(d => Lin.Mul(Qi, d)).ToArray();
        var gi = Lin.Inverse(g0); var gE = Es.Select(e => Lin.Mul(gi, e)).ToArray();
        bool here = true;
        for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++)
            {
                var tr1 = Lin.Tr(Lin.Mul(W[a], W[b])); var tr2 = Lin.Tr(W[a]) * Lin.Tr(W[b]);
                Q e1 = a < 4 && b < 4 ? F(2) * g0[a, b] / s : a >= 4 && b >= 4 ? Lin.Tr(Lin.Mul(gE[a - 4], gE[b - 4])) : Q.Zero;
                Q e2 = a >= 4 && b >= 4 ? Lin.Tr(gE[a - 4]) * Lin.Tr(gE[b - 4]) : Q.Zero;
                if (tr1 != e1 || tr2 != e2) here = false;
            }
        bool inv55 = Qi[4, 4] == Q.One / s; bool det = Lin.Det(Qm) == s * Lin.Det(g0);
        ok &= here && inv55 && det && Lin.Det(g0).Sign < 0; pts++;
        rows.Add(new Dictionary<string, object> { ["point"] = trial, ["s"] = s.ToString(), ["detG"] = Lin.Det(g0).ToString(), ["inducedMatches"] = here, ["inverseLastEntryIsOneOverS"] = inv55, ["detQEqualsSDetG"] = det });
    }
    tables["hypersurfaceModelN4Points"] = rows;
    Check("A2-hypersurface-model-n4-rational-points", ok && pts == 6,
        $"n = 4: at {pts} random rational points (x, Lorentzian g = A^T eta A), s in {{1, -2, 3/5, -7/4, 5, -1/3}}: tr(W_a W_b) = (2/s) g(dx,dx) (+) tr(g^-1 h g^-1 k) and tr W_a tr W_b = 0 (+) tr(g^-1 h) tr(g^-1 k) on all 196 components (so the identity holds for every mu, L = s/2); (Q^-1)_55 = 1/s; det Q = s det g: {ok}. [sampled in the point; the general-point statement at n = 4 rests on the exploration's hand derivation]");
}

// =====================================================================================================
// B. Nomizu construction, symbolic in (L, w = 1 - n lambda, h)
// =====================================================================================================
bool GramMatches(Aff aff, Q lam, Q L, Q h)
{
    int n = aff.n; var hq = new Hom<Q>(aff, L, Q.One - (Q)n * lam, h);
    var tb = new Q[aff.Ng][]; var tu = new Q[aff.Ng][,];
    for (int a = 0; a < aff.Ng; a++)
    {
        tb[a] = Enumerable.Range(0, n).Select(i => aff.Basis[a][i, n]).ToArray();
        var u = new Q[n, n];   // eta * dg with dg = -(M^T eta + eta M): the orbit of g under exp(-tM)^T g exp(-tM) at g = eta
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) u[i, j] = -(Q)aff.Eta[i] * (aff.Basis[a][j, i] * (Q)aff.Eta[j] + (Q)aff.Eta[i] * aff.Basis[a][i, j]);
        tu[a] = u;
    }
    for (int a = 0; a < aff.Ng; a++) for (int b = 0; b < aff.Ng; b++)
        {
            Q hor = Q.Zero; for (int i = 0; i < n; i++) hor += (Q)aff.Eta[i] * tb[a][i] * tb[b][i];
            Q val = h * hor + L * (Lin.Tr(Lin.Mul(tu[a], tu[b])) - lam * Lin.Tr(tu[a]) * Lin.Tr(tu[b]));
            Q exp = a == b && a < aff.Nm ? hq.G[a] : Q.Zero;
            if (val != exp) return false;
        }
    return true;
}
var affs = new Dictionary<int, Aff> { [2] = new Aff(2), [3] = new Aff(3), [4] = new Aff(4) };
{
    bool ok = true; int cnt = 0;
    foreach (int n in new[] { 2, 3, 4 })
        foreach (var (lam, L, h) in new[] { (F(1, 5), F(1), F(1)), (F(0), F(-1), F(1)), (F(3, 5), F(3, 2), F(2)), (F(-2, 3), F(-5, 7), F(1, 3)), (F(13, 50), F(2), F(1)) })
        { ok &= GramMatches(affs[n], lam, L, h) && affs[n].Reductive(); cnt++; }
    Check("B0-nomizu-gram-equals-tautological-metric-on-orbit-fields", ok,
        $"n = 2, 3, 4, {cnt} rational (lambda, L, h): the metric h g(dx,dx) + L G_lambda(dg,dg) evaluated on the fundamental fields (b, dg = -(M^T eta + eta M)) of the basis of aff(n) at (x = 0, g = eta) is diagonal with the Gram entries used below (h eta; 8 L eta_i eta_j; 4 L |d|^2; 4 L n (1 - n lambda)), the so(1,n-1) generators give the zero tangent vector, and [h,m] in m: {ok}");
}

var symRows = new List<Dictionary<string, object>>();
var symScalar = new Dictionary<int, Lp>();
bool b1All = true, b2All = true;
foreach (int n in new[] { 2, 3, 4 })
{
    var aff = affs[n];
    var hs = new Hom<Lp>(aff, Lp.Mono(1, 1, 0, 0), Lp.Mono(1, 0, 1, 0), Lp.Mono(1, 0, 0, 1));
    bool lamSo = hs.LambdaInSo(), torsion = hs.TorsionFree(), rSo = hs.CurvatureInSo(), bianchi = hs.FirstBianchi(), pairSym = hs.PairSymmetry(), offDiag = hs.RicciOffDiagonalZero();
    var rH = Lp.Mono(F(-1, 4), -1, -1, 0); var rS = Lp.Mono(F(-(n + 1), 4), -1, 0, 0);
    bool blocks = true; var scalar = default(Lp);
    var seen = new Dictionary<char, HashSet<string>>();
    for (int a = 0; a < aff.Nm; a++)
    {
        var ratio = hs.Ric[a, a] * hs.G[a].Inv(); scalar += ratio;
        if (!seen.TryGetValue(aff.Kind[a], out var set)) seen[aff.Kind[a]] = set = new HashSet<string>();
        set.Add(ratio.ToString());
        var expect = aff.Kind[a] is 'e' or 'I' ? rH : rS;
        if (!ratio.Equals(expect)) blocks = false;
    }
    symScalar[n] = scalar;
    // Einstein condition: (rH - rS) * 4 L w = (n+1) w - 1
    var diff = (rH - rS) * Lp.Mono(4, 1, 1, 0);
    bool einsteinCond = diff.Equals(Lp.Mono(n + 1, 0, 1, 0) - Lp.FromQ(1));
    var wE = F(1, n + 1);
    Q ricE_H = rH.Eval(1, wE, 1), ricE_S = rS.Eval(1, wE, 1), scalE = scalar.Eval(1, wE, 1);
    bool einsteinPoint = ricE_H == ricE_S && ricE_H == F(-(n + 1), 4);
    int nTraceless = n * (n + 1) / 2 - 1;
    bool scalarForm = scalar.Equals(Lp.Mono(F(-(n + 1), 4), -1, -1, 0) + Lp.Mono(F(-(n + 1) * nTraceless, 4), -1, 0, 0));
    bool ok1 = lamSo && torsion && rSo && bianchi && pairSym && offDiag && blocks;
    bool ok2 = einsteinCond && einsteinPoint && scalarForm;
    b1All &= ok1; b2All &= ok2;
    symRows.Add(new Dictionary<string, object>
    {
        ["n"] = n, ["dimM"] = aff.Nm, ["lambdaInSo"] = lamSo, ["torsionFree"] = torsion, ["curvatureInSo"] = rSo, ["firstBianchi"] = bianchi, ["pairSymmetry"] = pairSym,
        ["ricciOffDiagonalZero"] = offDiag,
        ["ricciOverMetricByBlock"] = seen.ToDictionary(k => k.Key.ToString(), k => (object)string.Join(" ; ", k.Value)),
        ["scalarCurvature"] = scalar.ToString(),
        ["einsteinConditionTimes4Lw"] = diff.ToString(),
        ["einsteinLambda"] = F(1, n + 1).ToString(), ["einsteinConstantTimesL"] = ricE_H.ToString(), ["scalarCurvatureTimesLAtEinsteinPoint"] = scalE.ToString(),
    });
    Check($"B1-nomizu-symbolic-ricci-blocks-n{n}", ok1,
        $"n = {n}, dim {aff.Nm}, symbolic in L, w = 1 - {n} lambda, h (Laurent polynomial identities): Lambda(X) skew: {lamSo}; torsion-free: {torsion}; R(X,Y) skew: {rSo}; first Bianchi: {bianchi}; pair symmetry: {pairSym}; Ricci diagonal in the adapted basis (mixed block 0): {offDiag}; Ric/g = -1/(4 L w) on the {n} horizontal directions and the fibre trace direction, = -{n + 1}/(4 L) on the {nTraceless} traceless fibre directions, h drops out: {blocks}");
    Check($"B2-einstein-iff-lambda-one-over-n-plus-one-n{n}", ok2,
        $"n = {n}: (r_H - r_S) * 4 L w = {n + 1} w - 1 identically: {einsteinCond}, so Einstein iff w = 1/{n + 1}, i.e. lambda = 1/{n + 1}, for every L != 0 of either sign; w < 0 (lambda > 1/{n}) gives r_H / r_S = 1/({n + 1} w) < 0, so no Einstein point there for any L. At lambda = 1/{n + 1}: Ric = {ricE_H}/L g, R = {scalE}/L; scalar curvature in general = -{n + 1}/(4 L w) - {(n + 1) * nTraceless}/(4 L): {scalarForm}");
}
tables["nomizuSymbolic"] = symRows;
{
    // B3: phase652 cross-check (n = 4): R = C(lambda)/L, C = -(25 - 90 lambda)/(2 (1 - 4 lambda))
    var lams = new[] { F(0), F(1, 5), F(6, 25), F(13, 50), F(1, 2), F(1), F(-1), F(5, 18), F(1, 3), F(1, 6), F(3, 10), F(2, 5), F(2), F(1, 7) };
    bool ok = true; var rows = new List<Dictionary<string, object>>();
    foreach (var lam in lams)
        foreach (var L in new[] { F(1), F(-3, 2) })
        {
            var mine = symScalar[4].Eval(L, Q.One - F(4) * lam, 1);
            var c652 = -(F(25) - F(90) * lam) / (F(2) * (Q.One - F(4) * lam));
            ok &= mine == c652 / L;
            if (L == Q.One) rows.Add(new Dictionary<string, object> { ["lambda"] = lam.ToString(), ["scalarCurvatureTimesL"] = mine.ToString(), ["phase652C"] = c652.ToString() });
        }
    // the exploration's general-n extrapolation of the phase652 pieces
    bool gen = true;
    foreach (int n in new[] { 2, 3, 4 })
        foreach (var lam in lams)
        {
            if (lam == F(1, n)) continue;
            var c = lam / (Q.One - (Q)n * lam);
            var cn = F(n * (n - 1), 4) * (F(1, 2) - c) - F(n * (n - 1) * (n + 2), 8) - (F(n * (n + 1), 2) + c * (Q)n) / F(2);
            gen &= symScalar[n].Eval(1, Q.One - (Q)n * lam, 1) == cn;
        }
    string p652 = Path.Combine(repoRoot, "studies", "phase652_soldered_branch_induced_gravity_ratio_audit_001", "STUDY.md");
    bool textFound = File.Exists(p652) && File.ReadAllText(p652).Contains("C = -(25 - 90 lambda) / (2 (1 - 4 lambda))");
    bool einsteinVals = symScalar[4].Eval(1, F(1, 5), 1) == F(-35, 2) && symScalar[2].Eval(1, F(1, 3), 1) == F(-15, 4) && symScalar[4].Eval(1, Q.One - F(4) * F(5, 18), 1).IsZero;
    tables["scalarCurvatureVersusPhase652"] = rows;
    Check("B3-scalar-curvature-equals-phase652-constant", ok && gen && textFound && einsteinVals,
        $"n = 4: scalar curvature of the Nomizu computation equals C(lambda)/L with phase652's C = -(25 - 90 lambda)/(2(1 - 4 lambda)) at {lams.Length} rational lambda and L = 1, -3/2 (two Moebius functions of lambda agreeing at more than 3 points are equal): {ok}; phase652 STUDY.md contains that formula verbatim: {textFound}; the exploration's general-n form of the same pieces agrees for n = 2, 3, 4: {gen}; R L = -35/2 at lambda = 1/5 (n = 4), -15/4 at lambda = 1/3 (n = 2), 0 at lambda = 5/18 (n = 4, Ricci-scalar-flat but not Einstein): {einsteinVals}");
}

// =====================================================================================================
// C / D. Members of the n = 4 family: exact rational analysis
// =====================================================================================================
bool primeOk = ModP.PrimeVerified();
var lamList = new[] { F(1, 5), F(0), F(6, 25), F(13, 50), F(1, 2), F(1), F(-1), F(5, 18), F(1, 3), F(1, 6), F(3, 10), F(2, 5), F(2), F(1, 7) };
var memberSpecs = new List<(Q lam, Q L)>();
foreach (var L in new[] { F(1), F(-1) }) foreach (var lam in lamList) memberSpecs.Add((lam, L));
memberSpecs.Add((F(1, 5), F(3, 2))); memberSpecs.Add((F(1, 5), F(-2, 7)));
var memberRes = new MemberResult[memberSpecs.Count];
Parallel.For(0, memberSpecs.Count, po, i => { memberRes[i] = Analysis.Run(affs[4], memberSpecs[i].lam, memberSpecs[i].L); });
{
    // cross-check: direct rational Nomizu equals the evaluation of the symbolic one
    var hs = new Hom<Lp>(affs[4], Lp.Mono(1, 1, 0, 0), Lp.Mono(1, 0, 1, 0), Lp.Mono(1, 0, 0, 1));
    bool ok = true; int cmp = 0;
    foreach (var (lam, L) in new[] { (F(1, 5), F(1)), (F(13, 50), F(-1)), (F(2), F(3, 2)) })
    {
        var hq = new Hom<Q>(affs[4], L, Q.One - F(4) * lam, 1);
        for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++) for (int c = 0; c < 14; c++) for (int d = 0; d < 14; d++)
                    { if (hs.R[a, b][c, d].Eval(L, Q.One - F(4) * lam, 1) != hq.R[a, b][c, d]) ok = false; cmp++; }
    }
    Check("B4-symbolic-curvature-evaluates-to-direct-rational-curvature", ok, $"n = 4: all {cmp} Riemann components of the symbolic computation evaluated at 3 rational (lambda, L) equal the direct rational computation: {ok}");
}
var memberRows = new List<Dictionary<string, object>>();
foreach (var r in memberRes)
{
    var row = new Dictionary<string, object>
    {
        ["lambda"] = r.Lam.ToString(), ["L"] = r.L.ToString(), ["signature"] = $"({r.Sig.Pos},{r.Sig.Neg})", ["fibreSignature"] = $"({r.FibreSig.Pos},{r.FibreSig.Neg})",
        ["ricciOverMetric"] = r.RicRatio, ["einstein"] = r.Einstein, ["connectionMatricesTangentNormalOnly"] = r.XmTangentNormal,
        ["nablaRiemNonzeroComponents"] = r.NablaNonzero, ["dimSpanCurvatureOperators"] = r.DimSpanR,
        ["dimAlgebraGeneratedByFourConnectionMatrices"] = r.DimLieX, ["dimAlgebraGeneratedByCurvatureOperators"] = r.DimLieR, ["dimHolonomyAlgebra"] = r.DimHol,
        ["dimensionCertificate"] = r.ClosuresExact ? "exact rational closure" : "rank 91 mod p = full dimension of so(T) (exact certificate)",
        ["stabiliserOfRiemDimension"] = r.StabUpper, ["isotropyStabilisesRiem"] = r.IsotropyStabilises,
    };
    if (r.HasSmall)
    {
        row["killingFormInertia"] = $"({r.Killing.Pos},{r.Killing.Neg},{r.Killing.Zero})"; row["traceFormInertia"] = $"({r.TraceForm.Pos},{r.TraceForm.Neg},{r.TraceForm.Zero})";
        row["commutantDimension"] = r.CommutantUpper; row["holonomyStabilisesRiem"] = r.HolStabilises; row["holonomyClosed"] = r.HolClosed;
        row["dimSumWithConnectionAlgebra"] = r.DimSum; row["dimHolonomyPlusIsotropy"] = r.DimHolPlusIsotropy; row["spanOfCurvatureOperatorsIsTheHolonomyAlgebra"] = r.SpanREqualsHol;
    }
    memberRows.Add(row);
}
tables["members"] = memberRows;
var ein = memberRes.Where(r => r.Lam == F(1, 5)).ToList();
var non = memberRes.Where(r => r.Lam != F(1, 5)).ToList();
{
    (int, int) ExpSig(Q lam, Q L) => (lam < F(1, 4), L.Sign > 0) switch { (true, true) => (8, 6), (true, false) => (4, 10), (false, true) => (7, 7), (false, false) => (5, 9) };
    (int, int) ExpFib(Q lam, Q L) => (lam < F(1, 4), L.Sign > 0) switch { (true, true) => (7, 3), (true, false) => (3, 7), (false, true) => (6, 4), (false, false) => (4, 6) };
    bool sigOk = memberRes.All(r => r.Sig == ExpSig(r.Lam, r.L) && r.FibreSig == ExpFib(r.Lam, r.L));
    var e1 = ein.First(r => r.L == Q.One);
    Check("C1-signatures", sigOk && e1.Sig == (8, 6) && e1.FibreSig == (7, 3),
        $"all {memberRes.Length} members: lambda < 1/4: fibre (7,3), total (8,6) for L > 0 and (3,7), (4,10) for L < 0; lambda > 1/4: fibre (6,4), total (7,7) for L > 0 and (4,6), (5,9) for L < 0: {sigOk}. At lambda = 1/5, L = 1: fibre ({e1.FibreSig.Pos},{e1.FibreSig.Neg}), total ({e1.Sig.Pos},{e1.Sig.Neg})");

    bool einOk = ein.Count == 4 && ein.All(r => r.Einstein && r.NablaNonzero == 0 && r.DimSpanR == 10 && r.HasSmall && r.ClosuresExact && r.DimLieR == 10 && r.DimHol == 10 && r.HolClosed && r.SpanREqualsHol
        && r.HolStabilises && r.IsotropyStabilises && r.StabUpper == 10 && r.CommutantUpper == 1 && r.DimHolPlusIsotropy == 10
        && r.Killing == (r.L.Sign > 0 ? (6, 4, 0) : (4, 6, 0)));
    Check("C2-locally-symmetric-at-lambda-one-fifth", einOk && primeOk,
        $"lambda = 1/5, L in {{1, -1, 3/2, -2/7}}: Einstein: {ein.All(r => r.Einstein)}; nabla Riem = Lambda(Z).Riem = 0 for all 14 Z (exact): {ein.All(r => r.NablaNonzero == 0)}; span of the 91 curvature operators has dimension {string.Join("/", ein.Select(r => r.DimSpanR))}, is closed under brackets and under ad Lambda(Z) (holonomy algebra, exact rational closure): {ein.All(r => r.HolClosed && r.SpanREqualsHol && r.DimHol == 10)}; Killing form inertia {string.Join(" ", ein.Select(r => $"L={r.L}:({r.Killing.Pos},{r.Killing.Neg},{r.Killing.Zero})"))} [(6,4): so(2,3); (4,6): so(1,4)]; trace form of the 14-dim representation {string.Join(" ", ein.Select(r => $"({r.TraceForm.Pos},{r.TraceForm.Neg},{r.TraceForm.Zero})"))}; commutant in gl(14): dimension {string.Join("/", ein.Select(r => r.CommutantUpper))} (upper bound 196 - rank mod p, lower bound the identity) so the action is irreducible; stabiliser of Riem in so(T): dimension {string.Join("/", ein.Select(r => r.StabUpper))} (upper bound 91 - rank mod p; lower bound: the 10 holonomy elements annihilate Riem exactly: {ein.All(r => r.HolStabilises)}); the isotropy so(1,3) lies inside the holonomy algebra: {ein.All(r => r.DimHolPlusIsotropy == 10)}; modulus {ModP.P} prime: {primeOk}");

    bool nonOk = non.Count == 26 && non.All(r => !r.Einstein && r.NablaNonzero > 0 && r.DimLieR == 91 && r.DimHol == 91 && r.StabUpper == 6 && r.IsotropyStabilises && !r.HasSmall);
    var nzCounts = non.Select(r => r.NablaNonzero).Distinct().OrderBy(x => x).ToList();
    var spanCounts = non.Select(r => r.DimSpanR).Distinct().OrderBy(x => x).ToList();
    Check("C3-other-members-sampled-not-locally-symmetric", nonOk,
        $"SAMPLED: {non.Count} members (13 rational lambda != 1/5, L = +1 and -1): none Einstein; nabla Riem != 0 (nonzero components in the adapted basis: {string.Join(",", nzCounts)}); span of curvature operators of dimension {string.Join(",", spanCounts)}; the Lie algebra they generate has rank 91 mod p, hence is all of so(T) (dimension 91, holonomy algebra 91); stabiliser of Riem in so(T): dimension 6 exactly (the isotropy so(1,3) annihilates Riem exactly; rank mod p of A -> A.Riem is 85): {nonOk}");
    if (nzCounts.Count != 1 || nzCounts[0] != 688) recordNotes.Add($"nabla Riem nonzero-component counts here: {string.Join(",", nzCounts)}; the exploration printed 688 for every non-Einstein member.");
    if (spanCounts.Count != 1 || spanCounts[0] != 16) recordNotes.Add($"span of curvature operators here: {string.Join(",", spanCounts)}; the exploration printed 16 for every non-Einstein member.");

    bool dOk = memberRes.All(r => r.XmTangentNormal) && ein.All(r => r.DimLieX == 10 && r.DimSum == 10) && non.All(r => r.DimLieX == 91);
    Check("D1-algebra-generated-by-the-four-connection-matrices", dOk,
        $"X_m = Lambda(e_m), m = 0..3, has only tangent-normal blocks at all {memberRes.Length} members: {memberRes.All(r => r.XmTangentNormal)}; generated Lie algebra: dimension 10 at lambda = 1/5 (exact closure; equal to the holonomy algebra: {ein.All(r => r.DimSum == 10)}); dimension 91 at the 26 SAMPLED other members (rank 91 mod p = full): {non.All(r => r.DimLieX == 91)}");
}

// ---- C5: n = 2 Killing fields, symbolic
{
    Rat lamR = Rat.V(Rat.LAM);
    var fibL = FibreMetric2(lamR);
    var M = new Rat[5, 5];
    for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++)
            M[i, j] = i < 2 && j < 2 ? g2[i, j] : i >= 2 && j >= 2 ? (F(1, 2) * rs * fibL[i - 2, j - 2]).Reduced() : R0;   // L = s/2
    var fields = new List<((int i, int j) gen, Rat[] V)>(); bool tangent = true;
    for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++)
        {
            var dq = new Rat[3, 3];
            for (int r = 0; r < 3; r++) for (int c = 0; c < 3; c++) dq[r, c] = (r == j ? Q2[i, c] : R0) + (c == j ? Q2[r, i] : R0);   // A^T Q + Q A, A = E_ij
            var qdq = Rat.MatMul(Rat.MatMul(Qi2, dq), Qi2);
            var mm = -(rs * qdq[2, 2]);                                 // keeps (Q^-1)_33 = 1/s
            for (int r = 0; r < 3; r++) for (int c = 0; c < 3; c++) dq[r, c] = (dq[r, c] + mm * Q2[r, c]).Reduced();
            var dg = new[,] { { dq[0, 0], dq[0, 1] }, { dq[1, 0], dq[1, 1] } };
            var dx = new Rat[2];
            for (int k = 0; k < 2; k++)
            {
                var acc = R0;
                for (int l = 0; l < 2; l++) acc += gi2[k, l] * (dq[l, 2] + dg[l, 0] * x1 + dg[l, 1] * x2);
                dx[k] = (-acc).Reduced();
            }
            // tangency: delta Q_33 = 2 x g dx + x dg x
            var t33 = R0;
            for (int k = 0; k < 2; k++) for (int l = 0; l < 2; l++) t33 += F(2) * xr[k] * g2[k, l] * dx[l] + xr[k] * dg[k, l] * xr[l];
            if (!(dq[2, 2] - t33).IsZero || !(dq[0, 1] - dq[1, 0]).IsZero) tangent = false;
            fields.Add(((i, j), new[] { dx[0], dx[1], dg[0, 0], dg[0, 1], dg[1, 1] }));
        }
    Rat[,] LieDeriv(Rat[] V)
    {
        var Lm = new Rat[5, 5];
        for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++)
            {
                var e = R0;
                for (int k = 0; k < 5; k++)
                {
                    if (!V[k].IsZero) e += V[k] * M[i, j].Deriv(coordVars[k]);
                    if (!M[k, j].IsZero) e += M[k, j] * V[k].Deriv(coordVars[i]);
                    if (!M[i, k].IsZero) e += M[i, k] * V[k].Deriv(coordVars[j]);
                }
                Lm[i, j] = e.Reduced();
            }
        return Lm;
    }
    bool AllZero(Rat[,] m) { foreach (var x in m) if (!x.IsZero) return false; return true; }
    var oneMinus3Lam = Poly.Const(1) - F(3) * Poly.Var(Rat.LAM);
    var killRows = new List<Dictionary<string, object>>();
    int killingAllLam = 0, killingAtThird = 0, failAtZero = 0; bool projProp = true; var failing = new List<string>();
    foreach (var (gen, V) in fields)
    {
        var ld = LieDeriv(V);
        bool allLam = AllZero(ld);
        bool atThird = true, atZero = true, prop = true;
        foreach (var x in ld) { if (!x.SubsLam(F(1, 3)).IsZero) atThird = false; if (!x.SubsLam(0).IsZero) atZero = false; if (!x.IsZero && x.Num.DivExact(oneMinus3Lam) == null) prop = false; }
        if (allLam) killingAllLam++; if (atThird) killingAtThird++; if (!atZero) { failAtZero++; failing.Add($"({gen.i},{gen.j})"); }
        if (!allLam) projProp &= prop;
        killRows.Add(new Dictionary<string, object>
        {
            ["generator"] = $"E_{gen.i}{gen.j}", ["field(dx1,dx2,da,db,dc)"] = V.Select(v => v.ToString()).ToArray(),
            ["killingForEveryLambda"] = allLam, ["killingAtLambdaOneThird"] = atThird, ["killingAtLambdaZero"] = atZero, ["lieDerivativeProportionalToOneMinusThreeLambda"] = allLam ? "n/a (zero)" : prop.ToString(),
        });
    }
    // span of the 9 fields: sum of the three diagonal ones vanishes identically; rank 8 at rational points
    bool traceZero = Enumerable.Range(0, 5).All(k => (fields[0].V[k] + fields[4].V[k] + fields[8].V[k]).IsZero);
    var ech = new Echelon();
    var pts = new List<Q[]>();
    for (int p = 0; p < 8; p++) pts.Add(new Q[] { RandInt(-3, 3), RandInt(-3, 3), RandInt(1, 4), RandInt(-2, 2), -RandInt(1, 4), F(RandInt(1, 3)), 0 });
    Q EvalRat(Rat r, Q[] v) { var red = r.Reduced(); return red.Num.Eval(v) / (Rat.Det.Eval(v).Pow(red.Kd) * v[Rat.S].Pow(red.Ks)); }
    int rank = 0;
    foreach (var (_, V) in fields) if (ech.Add(pts.SelectMany(p => V.Select(v => EvalRat(v, p))).ToArray())) rank++;
    tables["killingFieldsN2"] = killRows;
    bool ok = tangent && killingAtThird == 9 && killingAllLam == 7 && failAtZero == 2 && failing.SequenceEqual(new[] { "(2,0)", "(2,1)" }) && projProp && traceZero && rank == 8;
    Check("C5-n2-killing-fields-of-sl3-symbolic", ok,
        $"n = 2, symbolic in (x, g, s, lambda), L = s/2: the 9 generators of gl(3) acting on Q (compensated to stay on the hypersurface) give vector fields tangent to it: {tangent}; the identity generator gives the zero field: {traceZero}; span of the 9 fields has rank {rank} (at 8 rational points; at most 8 by the previous statement); Lie derivative of g_tot vanishes identically in lambda for {killingAllLam} of 9 (the affine ones and the dilation); at lambda = 1/3 for {killingAtThird} of 9 (8 independent Killing fields, sl(3)); at lambda = 0 it fails for exactly {failAtZero}: {string.Join(" ", failing)} (the two projective ones); their Lie derivative is divisible by (1 - 3 lambda): {projProp}");
}

// =====================================================================================================
// E. The displacement equation on the invariant ansatz (Clifford algebra of the Gram form; no square roots)
// =====================================================================================================
ClE?[,] CurvatureTwoForm(ClAlg alg, Hom<Q> h) { var f = new ClE?[14, 14]; for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++) f[a, b] = alg.Sigma(h.R[a, b]); return f; }
bool Covariant(ClAlg alg, Hom<Q> h)
{
    // all 91 generators of so(T, g): A[i,j] = 1/g_i, A[j,i] = -1/g_j
    for (int i = 0; i < 14; i++) for (int j = i + 1; j < 14; j++)
        {
            var A = new Q[14, 14]; A[i, j] = Q.One / h.G[i]; A[j, i] = -(Q.One / h.G[j]);
            var sA = alg.Sigma(A);
            for (int c = 0; c < 14; c++) if (!alg.Comm(sA, alg.Gam[c]).Same(alg.GammaA(A, c))) return false;
        }
    return true;
}
// (nabla_Z T)_b = [sigma(Lambda(Z)), T_b] - T_c Lambda(Z)^c_b ;  (d_B T)_ab = (nabla_a T)_b - (nabla_b T)_a
ClE[][] NablaT(ClAlg alg, Hom<Q> h, ClE[] T)
{
    var res = new ClE[14][];
    for (int z = 0; z < 14; z++)
    {
        var sL = alg.Sigma(h.Lam[z]); res[z] = new ClE[14];
        for (int b = 0; b < 14; b++)
        {
            var acc = alg.Comm(sL, T[b]);
            for (int c = 0; c < 14; c++) if (!h.Lam[z][c, b].IsZero && !T[c].IsZero) acc = acc - h.Lam[z][c, b] * T[c];
            res[z][b] = acc;
        }
    }
    return res;
}
ClE?[,] DB(ClE[][] nab) { var w = new ClE?[14, 14]; for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++) w[a, b] = nab[a][b] - nab[b][a]; return w; }
bool TwoFormZero(ClE?[,] w) { foreach (var x in w) if (x is not null && !x.IsZero) return false; return true; }

var eRows = new List<Dictionary<string, object>>();
var alphaByCase = new Dictionary<(Q L, int eps), Q?>(); var betaByCase = new Dictionary<(Q L, int eps), Q?>();
bool eCov = true, eDB = true, eWedge = true, eAdj = true, eGrad = true, eAdjParallel = true, ePairings = true;
var eLs = new[] { F(1), F(2), F(1, 3), F(-1) };
var eCases = new List<(Q L, int eps)>(); foreach (var L in eLs) foreach (int eps in new[] { 1, -1 }) eCases.Add((L, eps));
var eOut = new (Q? alpha, Q? beta, Q? grad, Q? adj, bool cov, bool db, bool wedge, bool adjPar, Q pF, Q pW, Q pT)[eCases.Count];
Parallel.For(0, eCases.Count, po, idx =>
{
    var (L, eps) = eCases[idx];
    var h = new Hom<Q>(affs[4], L, F(1, 5), 1);        // w = 1 - 4/5
    var alg = new ClAlg(h.G, eps);
    bool cov = Covariant(alg, h);
    var T0 = alg.Gam.ToArray();
    var nab = NablaT(alg, h, T0);
    bool db = nab.All(row => row.All(x => x.IsZero)) && TwoFormZero(DB(nab));
    var w0 = alg.Wedge(T0);
    bool wedge = true;
    for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++) if (!w0[a, b]!.Same(F(2) * alg.G2(a, b))) wedge = false;
    var FB = CurvatureTwoForm(alg, h);
    var oF = alg.E3A(FB); var oW = alg.E3A(w0);
    var alpha = alg.PropToGamma(oF); var beta = alg.PropToGamma(oW);
    var grad = alg.PropToGamma(alg.Grad3(T0));
    var Mab = alg.AdjointM(T0);
    Q? adj = null; bool adjProp = true;
    for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++)
        {
            var g2ab = alg.G2(a, b); int mask = (1 << a) | (1 << b);
            Q c = Mab[a, b].T.TryGetValue(mask, out var v) ? v / g2ab.T[mask] : Q.Zero;
            if (!Mab[a, b].Same(c * g2ab)) adjProp = false;
            if (adj == null) adj = c; else if (adj.Value != c) adjProp = false;
        }
    if (!adjProp) adj = null;
    // the two-form M_ab e^a e^b is parallel: [sigma(Lambda_Z), M_ab] - M_cb Lambda^c_a - M_ac Lambda^c_b = 0
    bool adjPar = true;
    for (int z = 0; z < 14 && adjPar; z++)
    {
        var sL = alg.Sigma(h.Lam[z]);
        for (int a = 0; a < 14 && adjPar; a++) for (int b = a + 1; b < 14; b++)
            {
                var acc = alg.Comm(sL, Mab[a, b]);
                for (int c = 0; c < 14; c++)
                {
                    if (!h.Lam[z][c, a].IsZero && c != b) acc = acc - h.Lam[z][c, a] * Mab[c, b];
                    if (!h.Lam[z][c, b].IsZero && c != a) acc = acc - h.Lam[z][c, b] * Mab[a, c];
                }
                if (!acc.IsZero) { adjPar = false; break; }
            }
    }
    eOut[idx] = (alpha, beta, grad, adj, cov, db, wedge, adjPar, alg.Pair(T0, oF), alg.Pair(T0, oW), alg.Pair(T0, T0));
});
for (int idx = 0; idx < eCases.Count; idx++)
{
    var (L, eps) = eCases[idx]; var o = eOut[idx];
    alphaByCase[(L, eps)] = o.alpha; betaByCase[(L, eps)] = o.beta;
    eCov &= o.cov; eDB &= o.db; eWedge &= o.wedge; eAdjParallel &= o.adjPar;
    eAdj &= o.adj == F(-24 * eps);
    eGrad &= o.grad != null && o.beta != null && o.grad.Value == F(3) * o.beta.Value;
    ePairings &= o.alpha != null && o.beta != null && o.pF == F(-14 * eps) * o.alpha.Value && o.pW == F(-14 * eps) * o.beta.Value && o.pT == F(-14 * eps);
    eRows.Add(new Dictionary<string, object>
    {
        ["L"] = L.ToString(), ["cliffordSign"] = eps, ["signature"] = L.Sign > 0 ? "(8,6)" : "(4,10)",
        ["e3aOfBackgroundCurvatureCoefficient"] = o.alpha?.ToString() ?? "not proportional", ["e3aOfTWedgeTCoefficient"] = o.beta?.ToString() ?? "not proportional",
        ["trueCubicGradientCoefficient"] = o.grad?.ToString() ?? "not proportional", ["adjointCoefficient"] = o.adj?.ToString() ?? "not proportional",
        ["pairingTWithE3aF"] = o.pF.ToString(), ["pairingTWithE3aTT"] = o.pW.ToString(), ["pairingTT"] = o.pT.ToString(),
    });
}
tables["displacementEquationIngredients"] = eRows;
Check("E1-covariance-and-closed-ansatz", eCov && eDB && eWedge,
    $"lambda = 1/5, L in {{1, 2, 1/3, -1}}, both Clifford signs, in the non-normalised Nomizu frame (Clifford algebra of the rational Gram form, no square roots): [sigma(A), Gamma_c] = Gamma_d A^d_c for all 91 generators of so(T), sigma(A) = (1/(4 eps)) A_de Gamma^d Gamma^e: {eCov}; hence F_ab = (1/(4 eps)) R_cdab Gamma^c Gamma^d is the curvature of the spin lift; (nabla_Z T)_b = [sigma(Lambda(Z)), T_b] - T_c Lambda(Z)^c_b = 0 for T = Gamma_a e^a and all 14 Z, so d_B T = 0: {eDB}; (T^T)_ab = [T_a, T_b] = 2 x^2 Gamma_a Gamma_b: {eWedge}");
{
    bool plusOk = eLs.All(L => alphaByCase[(L, 1)] == F(-15, 2) / L && betaByCase[(L, 1)] == F(312));
    string minusA = string.Join(" ", eLs.Select(L => $"L={L}:{alphaByCase[(L, -1)]?.ToString() ?? "none"}"));
    string minusB = string.Join(" ", eLs.Select(L => $"L={L}:{betaByCase[(L, -1)]?.ToString() ?? "none"}"));
    bool minusPred = eLs.All(L => alphaByCase[(L, -1)] == F(15, 2) / L && betaByCase[(L, -1)] == F(312));
    Check("E2-e3a-of-background-curvature-and-of-the-quadratic-term", plusOk,
        $"convention {{Gamma_a,Gamma_b}} = 2 g_ab: E3A(F_B)_j = -(15/(2L)) Gamma_j and E3A(T^T)_j = 312 x^2 Gamma_j at L = 1, 2, 1/3, -1: {plusOk} (values {string.Join(" ", eLs.Select(L => $"L={L}:{alphaByCase[(L, 1)]}"))}; the 1/L law for every L follows from the symbolic Ricci tensor of B1 and the identity of E3)");
    Check("E2b-opposite-clifford-sign-literal-formulas", minusPred,
        $"convention {{Gamma_a,Gamma_b}} = -2 g_ab (COMPUTED here; the exploration only argued it), same literal formulas: E3A(F_B)_j = c Gamma_j with c: {minusA}; E3A(T^T)_j = c x^2 Gamma_j with c: {minusB}; i.e. n_E(312 x^2 + 15/(2L)) + kappa x = 0, which is the exploration's printed form -312 x^2 - 15/(2L) + kappa x/n_E = 0 after an overall sign and kappa -> -kappa (a normalisation of the operator): {minusPred}");
    if (!minusPred) disagreements.Add($"opposite Clifford sign: literal coefficients alpha: {minusA}; beta: {minusB}; expected +15/(2L) and +312.");
    Check("E4-true-cubic-gradient-on-the-ansatz-and-adjoint-term", eGrad && eAdj && eAdjParallel,
        $"V3(T) = sum_j g^jj Sc(T_j E3A(T^T)_j): its gradient on T = x Gamma is 3 x E3A(T^T) (936 = 3 * 312 for both Clifford signs): {eGrad}; adjoint E3A^*(T0)_ab = -24 eps x Gamma_a Gamma_b: {eAdj}; that two-form is parallel (explicitly, all Z, a, b): {eAdjParallel}, so the d_B term contributes nothing to the equation on the ansatz (d_B T = 0 and the divergence of a parallel form vanishes)");
}

// ---- E3: E3A = -(Ric - R g/2).Gamma on all Kulkarni-Nomizu products of elementary symmetric tensors (a spanning set)
ClAlg algE; Hom<Q> homE;
{
    homE = new Hom<Q>(affs[4], 1, F(1, 5), 1); algE = new ClAlg(homE.G, 1);
    var up = algE.Up;
    var sym = new List<(int i, int j)>(); for (int i = 0; i < 14; i++) for (int j = i; j < 14; j++) sym.Add((i, j));
    var pairs = new List<(int p, int q)>(); for (int p = 0; p < sym.Count; p++) for (int q = p; q < sym.Count; q++) pairs.Add((p, q));
    int bad = 0, nonzeroEinstein = 0;
    Parallel.For(0, pairs.Count, po, () => (bad: 0, nz: 0), (idx, _, loc) =>
    {
        var (p, q) = pairs[idx];
        var R = new Dictionary<(int c, int d, int a, int b), Q>();
        void Add(int c, int d, int a, int b, int v) { var k = (c, d, a, b); R[k] = (R.TryGetValue(k, out var u) ? u : Q.Zero) + (Q)v; }
        var s1 = sym[p].i == sym[p].j ? new[] { sym[p] } : new[] { sym[p], (sym[p].j, sym[p].i) };
        var s2 = sym[q].i == sym[q].j ? new[] { sym[q] } : new[] { sym[q], (sym[q].j, sym[q].i) };
        foreach (var (pp, qq) in s1) foreach (var (rr, ss) in s2)
            {
                // (h1 KN h2)_{cdab} = h1_ca h2_db + h1_db h2_ca - h1_cb h2_da - h1_da h2_cb
                Add(pp, rr, qq, ss, 1); Add(rr, pp, ss, qq, 1); Add(pp, rr, ss, qq, -1); Add(rr, pp, qq, ss, -1);
            }
        var Fw = new ClE?[14, 14];
        var ric = new Q[14, 14];
        foreach (var ((c, d, a, b), v) in R)
        {
            if (v.IsZero) continue;
            if (a < b && c != d)
            {
                Fw[a, b] ??= new ClE();
                var (mask, cc) = algE.MonoMul(1 << c, 1 << d);
                Fw[a, b]!.AddTerm(mask, F(1, 4) * v * cc * up[c] * up[d]);
            }
            if (c == a) ric[b, d] += up[a] * v;       // Ric_bd = sum_a g^aa R_{adab}
        }
        Q scal = Q.Zero; for (int b = 0; b < 14; b++) scal += up[b] * ric[b, b];
        var O = algE.E3A(Fw);
        bool okHere = true, nzHere = false;
        for (int j = 0; j < 14; j++)
        {
            var expect = new ClE();
            for (int c = 0; c < 14; c++)
            {
                var gt = ric[j, c] - (j == c ? F(1, 2) * scal * homE.G[j] : Q.Zero);
                if (!gt.IsZero) { expect.AddTerm(1 << c, -gt * up[c]); nzHere = true; }
            }
            if (!O[j].Same(expect)) okHere = false;
        }
        return (loc.bad + (okHere ? 0 : 1), loc.nz + (nzHere ? 1 : 0));
    }, loc => { lock (pairs) { bad += loc.bad; nonzeroEinstein += loc.nz; } });
    Check("E3-e3a-equals-minus-einstein-tensor-on-a-spanning-set", bad == 0 && pairs.Count == 5565,
        $"E3A(F)_j = -(Ric_jc - R g_jc/2) Gamma^c for F_ab = (1/4) R_cdab Gamma^c Gamma^d, verified exactly on all {pairs.Count} Kulkarni-Nomizu products of elementary symmetric tensors in the Gram frame of lambda = 1/5, L = 1 (failures: {bad}; products with a nonzero Einstein tensor: {nonzeroEinstein}). These products span the algebraic curvature tensors [recalled], so by linearity the identity holds for every algebraic curvature tensor of this metric signature");
}

// ---- E5: gradient formula versus exact polynomial derivative; a generic counterexample to 'gradient = 3 x naive'
int[] sig86 = homE.G.Select(x => x.Sign).ToArray();
var algO = new ClAlg(sig86.Select(x => (Q)x).ToArray(), 1);      // orthonormal-frame algebra of signature (8,6), integer structure constants
ClE RandomEl(int terms)
{
    var e = new ClE();
    for (int t = 0; t < terms; t++)
    {
        // low Clifford degree (1 to 3) so that pairings with the gradient are not trivially zero
        int mask = 0, deg = RandInt(1, 3);
        while (BitOperations.PopCount((uint)mask) < deg) mask |= 1 << RandInt(0, 13);
        e.AddTerm(mask, RandInt(0, 1) == 0 ? 1 : -1);
    }
    return e;
}
ClE[] RandomDir(int nonzero, int terms)
{
    var d = Enumerable.Range(0, 14).Select(_ => new ClE()).ToArray();
    for (int k = 0; k < nonzero; k++) d[RandInt(0, 13)] = RandomEl(terms);
    return d;
}
Q DirDerivPoly(ClAlg alg, ClE[] T, ClE[] dT)
{
    Q V(int t) => alg.V3(Enumerable.Range(0, 14).Select(a => T[a] + (Q)t * dT[a]).ToArray());
    return (F(8) * (V(1) - V(-1)) - (V(2) - V(-2))) / F(12);
}
string DescribeForm(ClE[] T) => string.Join("; ", Enumerable.Range(0, 14).Where(a => !T[a].IsZero).Select(a => $"[{a}] {T[a].Str()}"));
Dictionary<string, object>? counterexample = null; ClE[]? ceT = null, ceD = null;
{
    var T0 = algO.Gam.ToArray(); var g30 = algO.Grad3(T0); var o20 = algO.E3A(algO.Wedge(T0));
    bool onAnsatz = true; var dirRows = new List<Dictionary<string, object>>();
    for (int trial = 0; trial < 4; trial++)
    {
        var dT = RandomDir(6, 2);
        // make sure the direction sees the gradient: add a multiple of Gamma itself on one slot
        dT[trial] = dT[trial] + algO.Gam[trial];
        var poly = DirDerivPoly(algO, T0, dT); var pred = algO.TrPair(dT, g30); var naive3 = F(3) * algO.TrPair(dT, o20);
        onAnsatz &= poly == pred && pred == naive3;
        dirRows.Add(new Dictionary<string, object> { ["direction"] = trial, ["polynomialDerivative"] = poly.ToString(), ["gradientFormula"] = pred.ToString(), ["threeTimesNaive"] = naive3.ToString() });
    }
    bool found = false; int tries = 0, differing = 0; const int maxTries = 12;
    while (tries < maxTries)
    {
        tries++;
        var pert = RandomDir(3, 1);
        var T = Enumerable.Range(0, 14).Select(a => T0[a] + pert[a]).ToArray();
        var g3 = algO.Grad3(T); var o2 = algO.E3A(algO.Wedge(T));
        // difference of the two Clifford-valued one-forms: true gradient minus 3 x naive
        var diff = Enumerable.Range(0, 14).Select(a => g3[a] - F(3) * o2[a]).ToArray();
        int slot = Array.FindIndex(diff, x => !x.IsZero);
        if (slot < 0) continue;
        differing++;
        if (found) continue;
        // direction: one monomial on which the difference is supported, plus a random low-degree part
        var dT = RandomDir(4, 1);
        dT[slot] = dT[slot] + ClAlg.Monomial(diff[slot].T.Keys.Min(), 1);
        var pred = algO.TrPair(dT, g3); var naive3 = F(3) * algO.TrPair(dT, o2);
        if (pred == naive3) continue;
        var poly = DirDerivPoly(algO, T, dT);
        if (poly != pred) { onAnsatz = false; break; }
        found = true; ceT = T; ceD = dT;
        counterexample = new Dictionary<string, object>
        {
            ["T"] = "Gamma_a e^a plus: " + DescribeForm(pert), ["direction"] = DescribeForm(dT),
            ["polynomialDerivative"] = poly.ToString(), ["gradientFormula"] = pred.ToString(), ["threeTimesNaive"] = naive3.ToString(), ["foundAtTry"] = tries,
            ["slotsWhereTheOneFormsDiffer"] = diff.Count(x => !x.IsZero),
        };
    }
    if (counterexample != null) counterexample["perturbationsWithDifferingOneForms"] = $"{differing} of {tries}";
    tables["cubicGradientOnAnsatzDirections"] = dirRows;
    if (counterexample != null) tables["cubicGradientGenericCounterexample"] = counterexample;
    Check("E5-cubic-gradient-not-three-times-naive-at-a-generic-point", onAnsatz && found,
        $"orthonormal-frame algebra of signature (8,6): at T = Gamma the exact derivative of t -> V3(T + t dT) (cubic polynomial, 4 evaluations) equals the gradient formula and 3 x naive in 4 directions: {onAnsatz}; for {differing} of {tries} perturbations T = Gamma + (three random monomials of degree 1 to 3) the one-forms 'true gradient' and '3 x naive' differ; at one explicit such T the exact derivative equals the gradient formula but NOT 3 x naive: {(counterexample == null ? "not found" : $"T = {counterexample["T"]}; direction {counterexample["direction"]}; derivative {counterexample["polynomialDerivative"]}, gradient formula {counterexample["gradientFormula"]}, 3 x naive {counterexample["threeTimesNaive"]}")}");
}

// ---- E6: the equation, roots, on-shell density, shape of F_A
{
    Q beta = F(312);
    bool ok = true; var rows = new List<Dictionary<string, object>>();
    foreach (var L in new[] { F(1), F(2), F(1, 3) })
    {
        Q alpha = alphaByCase[(L, 1)] ?? Q.Zero;
        // n_E (alpha + beta x^2) + kappa x = 0: discriminant kappa^2 - 4 beta alpha n_E^2 = kappa^2 + (9360/L) n_E^2
        ok &= -F(4) * beta * alpha == F(9360) / L;
        ok &= (alpha / beta).Sign < 0;                 // product of the roots < 0: two real roots of opposite sign for every real kappa
        // on-shell density: -14 x (n_E alpha + n_E beta x^2/3 + kappa x/2) with kappa x = -n_E (alpha + beta x^2)
        var o = eOut[eCases.IndexOf((L, 1))];
        for (int t = 0; t < 6; t++)
        {
            Q x = F(RandInt(1, 9) * (RandInt(0, 1) == 0 ? 1 : -1), RandInt(1, 5)), nE = F(RandInt(1, 7), RandInt(1, 3));
            Q kappa = -nE * (alpha + beta * x * x) / x;
            Q dens = nE * x * o.pF + nE * x * x * x * o.pW / F(3) + kappa * x * x * o.pT / F(2);
            Q closed = F(7) * nE * x * (F(208) * L * x * x + F(15)) / (F(2) * L);
            ok &= dens == closed && !dens.IsZero && (nE * (alpha + beta * x * x) + kappa * x).IsZero;
        }
        rows.Add(new Dictionary<string, object> { ["L"] = L.ToString(), ["alpha"] = alpha.ToString(), ["beta"] = beta.ToString(), ["discriminantCoefficientOfNESquared"] = (-F(4) * beta * alpha).ToString(), ["productOfRoots"] = (alpha / beta).ToString() });
    }
    // an exact rational instance: L = 1, n_E = 1, kappa = 48: kappa^2 + 9360 = 108^2, roots 5/52 and -1/4
    Q[] roots = { F(5, 52), F(-1, 4) };
    bool inst = roots.All(x => (F(312) * x * x - F(15, 2) + F(48) * x).IsZero) && F(48) * F(48) + F(9360) == F(108) * F(108) && roots[0] == (F(-48) + F(108)) / F(624) && roots[1] == (F(-48) - F(108)) / F(624);
    // opposite Clifford sign: n_E (312 x^2 + 15/(2L)) + kappa x = 0: discriminant kappa^2 - (9360/L) n_E^2
    Q am = alphaByCase[(F(1), -1)] ?? Q.Zero, bm = betaByCase[(F(1), -1)] ?? Q.Zero;
    bool opp = -F(4) * bm * am == F(-9360) && (am / bm).Sign > 0;
    // L < 0 with the first convention
    Q an = alphaByCase[(F(-1), 1)] ?? Q.Zero;
    bool neg = -F(4) * beta * an == F(-9360);
    tables["displacementEquation"] = new Dictionary<string, object>
    {
        ["conventionPlus"] = "n_E (312 x^2 - 15/(2L)) + kappa x = 0; x = (-kappa +- sqrt(kappa^2 + 9360 n_E^2/L)) / (624 n_E); L > 0: two real roots of opposite sign for every real kappa",
        ["conventionMinus"] = "n_E (312 x^2 + 15/(2L)) + kappa x = 0 (literal); equivalently -312 x^2 - 15/(2L) + kappa x/n_E = 0 after an overall sign and kappa -> -kappa; real roots iff kappa^2 >= 9360 n_E^2/L",
        ["statement"] = "whether the displacement equation on the invariant ansatz has real solutions for every kappa depends on the real-form (Clifford sign) convention",
        ["rows"] = rows,
        ["exactInstance"] = "L = 1, n_E = 1, kappa = 48: roots 5/52 and -1/4",
        ["onShellActionDensity"] = "7 n_E x (208 L x^2 + 15) / (2 L), nonzero for L > 0 and real x != 0 (x = 0 is not a root)",
    };
    Check("E6-quadratic-equation-roots-and-on-shell-density", ok && inst && opp && neg,
        $"convention +: n_E(312 x^2 - 15/(2L)) + kappa x = 0; discriminant kappa^2 + 9360 n_E^2/L (coefficient -4 alpha beta = 9360/L at L = 1, 2, 1/3) and product of roots alpha/beta = -5/(208 L) < 0, so two real roots of opposite sign for L > 0 and every real kappa: {ok}; exact instance L = 1, n_E = 1, kappa = 48: roots 5/52, -1/4: {inst}; on-shell density from the computed pairings equals 7 n_E x (208 L x^2 + 15)/(2L) != 0 at 18 rational (x, n_E): {ok}. Convention -: discriminant kappa^2 - 9360 n_E^2/L, real roots only if kappa^2 >= 9360 n_E^2/L: {opp}. Convention + with L = -1 (signature (4,10)): discriminant kappa^2 - 9360 n_E^2: {neg}. Reality of the solution depends on the real-form convention.");

    // curvature operator: rank 10; F_A = F_B + 2 x^2 Gamma_ab corresponds to curvR + 4 x^2 (g wedge g)
    var m = new Member(homE); var ech = new Echelon(); bool offPair = false;
    for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++) ech.Add(m.SoVec(homE.R[a, b]));
    for (int a = 0; a < 14 && !offPair; a++) for (int b = a + 1; b < 14 && !offPair; b++) for (int c = 0; c < 14 && !offPair; c++) for (int d = c + 1; d < 14; d++)
                    if ((c != a || d != b) && !homE.R[a, b][c, d].IsZero) { offPair = true; break; }
    // the shift: [T_a,T_b] = 2 x^2 Gamma_a Gamma_b = sigma(A) with A_cd = 4 x^2 (g_ca g_db - g_cb g_da)
    bool shift = true;
    for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++)
        {
            var A = new Q[14, 14]; A[a, b] = F(4) * homE.G[b]; A[b, a] = -F(4) * homE.G[a];   // A^c_d = g^cc A_cd
            if (!algE.Sigma(A).Same(F(2) * algE.G2(a, b))) shift = false;
        }
    Check("E7-curvature-at-the-solution-neither-flat-nor-constant-curvature-type", ech.Dim == 10 && offPair && shift,
        $"F_A = F_B + T^T on the ansatz; T^T is the spin lift of the constant-curvature-type tensor 4 x^2 (g_ca g_db - g_cb g_da): {shift}; the curvature operator of the background has rank {ech.Dim} on the 91-dimensional space of two-forms (exact), neither 0 nor 91, and has components off the diagonal pairing: {offPair}; so background + c * identity is never zero and never a multiple of the identity: F_A is neither flat nor of constant-curvature type for any real x");
}

// ---- E8: lambda != 1/5
{
    var lams = new[] { F(0), F(1, 2), F(13, 50), F(1) };
    var rows = new Dictionary<string, object>[lams.Length]; var oks = new bool[lams.Length];
    Parallel.For(0, lams.Length, po, i =>
    {
        var lam = lams[i];
        var h = new Hom<Q>(affs[4], 1, Q.One - F(4) * lam, 1); var alg = new ClAlg(h.G, 1);
        var T0 = alg.Gam.ToArray();
        bool closedUniform = NablaT(alg, h, T0).All(r => r.All(x => x.IsZero));
        var oF = alg.DiagToGamma(alg.E3A(CurvatureTwoForm(alg, h)));
        var oW = alg.PropToGamma(alg.E3A(alg.Wedge(T0)));
        var vals = oF == null ? new List<Q>() : oF.Distinct().ToList();
        // expected from the Ricci blocks: -(r - R/2)
        Q rH = F(-1, 4) / (Q.One - F(4) * lam), rS = F(-5, 4), scal = F(5) * rH + F(9) * rS;
        bool match = oF != null && Enumerable.Range(0, 14).All(j => oF[j] == -((affs[4].Kind[j] is 'e' or 'I' ? rH : rS) - scal / F(2)));
        // block ansatz
        var blocks = new[] { "e", "SD", "I" };
        var dvec = new List<Dictionary<(int, int, int), Q>>(); var evec = new List<Dictionary<(int, int), Q>>();
        foreach (var blk in blocks)
        {
            var T = Enumerable.Range(0, 14).Select(a => blk.Contains(affs[4].Kind[a]) ? alg.Gam[a] : new ClE()).ToArray();
            var w = DB(NablaT(alg, h, T));
            var dv = new Dictionary<(int, int, int), Q>();
            for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++) foreach (var (k, v) in w[a, b]!.T) dv[(a, b, k)] = v;
            dvec.Add(dv);
            var o = alg.E3A(w); var ev = new Dictionary<(int, int), Q>();
            for (int j = 0; j < 14; j++) foreach (var (k, v) in o[j].T) ev[(j, k)] = v;
            evec.Add(ev);
        }
        int RankOf<TK>(List<Dictionary<TK, Q>> vs) where TK : notnull
        {
            var keys = vs.SelectMany(v => v.Keys).Distinct().ToList(); var e = new Echelon();
            foreach (var v in vs) e.Add(keys.Select(k => v.TryGetValue(k, out var q) ? q : Q.Zero).ToArray());
            return e.Dim;
        }
        int rkD = RankOf(dvec), rkE = RankOf(evec);
        bool degTwo = true;   // E3A(d_B T) has Clifford degree 2 only
        foreach (var ev in evec) foreach (var k in ev.Keys) if (BitOperations.PopCount((uint)k.Item2) != 2) degTwo = false;
        oks[i] = closedUniform && match && vals.Count == 2 && oW == F(312) && rkD == 2 && rkE == 2 && degTwo;
        rows[i] = new Dictionary<string, object>
        {
            ["lambda"] = lam.ToString(), ["uniformAnsatzClosed"] = closedUniform, ["e3aOfBackgroundCurvatureCoefficients"] = vals.Select(v => v.ToString()).ToArray(),
            ["e3aOfTWedgeTCoefficient"] = oW?.ToString() ?? "not proportional", ["rankOfDBOnThreeBlockAnsatz"] = rkD, ["rankOfE3aOfDBOnThreeBlockAnsatz"] = rkE, ["e3aOfDBHasCliffordDegreeTwoOnly"] = degTwo,
        };
    });
    tables["otherLambdaAnsatz"] = rows;
    // the same block computation at lambda = 1/5 for comparison (the rank is 2 there as well; what changes is the Einstein tensor)
    Check("E8-other-lambda-invariant-degree-one-ansatz-does-not-close", oks.All(x => x),
        $"SAMPLED lambda = 0, 1/2, 13/50, 1 (L = 1): T = x Gamma_a e^a is still d_B-closed, but E3A(F_B)_j = c_j Gamma_j takes two distinct values (c = -(r - R/2) on the two Ricci blocks) while E3A(T^T) = 312 x^2 Gamma_j is uniform, so no x solves the equation; on the three-parameter invariant ansatz T = sum_blocks x_k P_k Gamma, d_B T has rank 2 in (x_e, x_0, x_I) and E3A(d_B T) (Clifford degree 2 only, so it cannot cancel against the degree-1 terms) also has rank 2: it vanishes only for the uniform ansatz. Hence the draft-form equation E3A(F_A) + kappa T = 0 has no solution on the invariant degree-one ansatz at these lambda: {oks.All(x => x)}. [The true Euler-Lagrange equation on the non-uniform block ansatz was not analysed.]");
}

// ---- E9: the real 128 x 128 integer matrices of Cl(8,6) (orthonormal frame), as in the exploration
{
    var rep = new Rep128(sig86);
    bool cliff = rep.CliffordRelations();
    int badTrace = rep.MonomialsWithNonzeroTrace();
    // the abstract multiplication rule against the matrices
    bool hom = true;
    for (int t = 0; t < 20000; t++)
    {
        int s = RandInt(0, (1 << 14) - 1), u = RandInt(0, (1 << 14) - 1);
        var (mask, c) = algO.MonoMul(s, u);
        if (!(rep.MonoOf(s) * rep.MonoOf(u)).Same(rep.MonoOf(mask).Scaled((int)c.N))) { hom = false; break; }
    }
    // covariance on the 91 generators: 2 [Gamma^c Gamma^e, Gamma_f] = 4 (delta_fe Gamma^c ... ) in lower-index form
    bool cov = true;
    for (int c = 0; c < 14; c++) for (int e = c + 1; e < 14; e++)
        {
            var X = Dense.FromMono(rep.Up(c) * rep.Up(e), 2);
            for (int f = 0; f < 14; f++)
            {
                var lhs = Dense.Sub(X.RightMono(rep.G[f]), X.LeftMono(rep.G[f]));
                var rhs = new Dense();
                if (f == e) rhs.AddMono(rep.G[c], 4 * sig86[c]);
                if (f == c) rhs.AddMono(rep.G[e], -4 * sig86[e]);
                if (!lhs.Same(rhs)) cov = false;
            }
        }
    Dense[] E3AMat(Dense?[,] w)
    {
        var res = new Dense[14];
        for (int j = 0; j < 14; j++)
        {
            var acc = new Dense();
            for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++)
                {
                    var wab = w[a, b];
                    if (wab is null || a == j || b == j) continue;
                    var g3 = rep.G[j] * rep.G[a] * rep.G[b]; long sgn = -sig86[a] * sig86[b];
                    acc.AddScaled(wab.LeftMono(g3), sgn); acc.AddScaled(wab.RightMono(g3), sgn);
                }
            res[j] = acc;
        }
        return res;
    }
    // T^T and E3A(T^T)
    var w0 = new Dense?[14, 14]; bool wedge = true;
    for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++)
        {
            var ab = rep.G[a] * rep.G[b]; var ba = rep.G[b] * rep.G[a];
            var d = Dense.FromMono(ab); d.AddMono(ba, -1);
            if (!d.SameScaled(Dense.FromMono(ab), 2)) wedge = false;
            w0[a, b] = d;
        }
    var o2 = E3AMat(w0);
    bool beta312 = Enumerable.Range(0, 14).All(j => o2[j].SameScaled(Dense.FromMono(rep.G[j]), 312));
    // F_B by square classes: Rhat_{cdab} = R_{cdab} / (s_a s_b s_c s_d), s_a = sqrt|g_a| = r_a sqrt(m_a)
    (Q r, long m) SqFree(Q q)
    {
        var nn = BigInteger.Abs(q.N) * q.D; Q r = Q.One / new Q(q.D, 1); long m = 1;
        long n_ = (long)nn;
        for (long f = 2; f * f <= n_; f++)
        {
            int cnt = 0; while (n_ % f == 0) { n_ /= f; cnt++; }
            for (int i = 0; i < cnt / 2; i++) r *= (Q)f;
            if (cnt % 2 == 1) m *= f;
        }
        m *= n_;
        return (r, m);
    }
    var rsq = homE.G.Select(SqFree).ToArray();
    bool sqOk = Enumerable.Range(0, 14).All(a => rsq[a].r * rsq[a].r * (Q)rsq[a].m == (homE.G[a].Sign > 0 ? homE.G[a] : -homE.G[a]));
    var classes = new SortedDictionary<long, Dictionary<(int c, int d, int a, int b), Q>>();
    for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++) for (int c = 0; c < 14; c++) for (int d = 0; d < 14; d++)
                {
                    var v = homE.G[c] * homE.R[a, b][c, d];
                    if (v.IsZero) continue;
                    var rr = rsq[a].r * rsq[b].r * rsq[c].r * rsq[d].r;
                    var (r2, k) = SqFree((Q)(rsq[a].m * rsq[b].m * rsq[c].m * rsq[d].m));
                    if (!classes.TryGetValue(k, out var dict)) classes[k] = dict = new();
                    dict[(c, d, a, b)] = v / (rr * r2 * (Q)k);       // v / (rr sqrt(mm)) = sqrt(k) * v / (rr r2 k)
                }
    var classRows = new List<Dictionary<string, object>>(); bool classOk = true; Q? alphaMat = null;
    foreach (var (k, comp) in classes)
    {
        BigInteger den = 4;
        foreach (var v in comp.Values) den = den * v.D / BigInteger.GreatestCommonDivisor(den, v.D);
        den *= 4;
        var Fm = new Dense?[14, 14];
        foreach (var ((c, d, a, b), v) in comp)
        {
            if (!(a < b) || c == d) continue;
            Fm[a, b] ??= new Dense();
            var coeff = v * new Q(den, 4);
            if (!coeff.D.IsOne) throw new InvalidOperationException("class scaling");
            Fm[a, b]!.AddMono(rep.Up(c) * rep.Up(d), (long)coeff.N);
        }
        var O = E3AMat(Fm);
        bool zero = O.All(x => x.IsZero);
        string res;
        if (zero) res = "0";
        else
        {
            // O_j = alpha * den * Gamma_j ?
            Q? al = null; bool prop = true;
            for (int j = 0; j < 14; j++)
            {
                long entry = O[j].V[0 * Dense.D + rep.G[j].Perm[0]] * rep.G[j].Sgn[0];
                if (!O[j].SameScaled(Dense.FromMono(rep.G[j]), entry)) prop = false;
                var cand = new Q(entry, den);
                if (al == null) al = cand; else if (al.Value != cand) prop = false;
            }
            res = prop ? al!.Value.ToString() + " * Gamma_j" : "not proportional";
            if (k == 1 && prop) alphaMat = al;
        }
        if (k == 1 ? alphaMat != F(-15, 2) : !zero) classOk = false;
        classRows.Add(new Dictionary<string, object> { ["squareClass"] = k, ["components"] = comp.Count, ["e3aResult"] = res });
    }
    tables["matrixRouteSquareClasses"] = classRows;
    // control on random algebraic curvature tensors (sums of Kulkarni-Nomizu products of random symmetric integer matrices)
    bool control = true;
    for (int trial = 0; trial < 2; trial++)
    {
        var R = new long[14, 14, 14, 14];
        for (int rep3 = 0; rep3 < 3; rep3++)
        {
            var h1 = new long[14, 14]; var h2 = new long[14, 14];
            for (int i = 0; i < 14; i++) for (int j = i; j < 14; j++) { long v1 = RandInt(-2, 2), v2 = RandInt(-2, 2); h1[i, j] += v1; h1[j, i] += v1; h2[i, j] += v2; h2[j, i] += v2; }
            for (int c = 0; c < 14; c++) for (int d = 0; d < 14; d++) for (int a = 0; a < 14; a++) for (int b = 0; b < 14; b++)
                            R[c, d, a, b] += h1[c, a] * h2[d, b] + h1[d, b] * h2[c, a] - h1[c, b] * h2[d, a] - h1[d, a] * h2[c, b];
        }
        var Fm = new Dense?[14, 14];   // 4 F_ab
        for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++)
            {
                var acc = new Dense();
                for (int c = 0; c < 14; c++) for (int d = 0; d < 14; d++) if (c != d && R[c, d, a, b] != 0) acc.AddMono(rep.Up(c) * rep.Up(d), R[c, d, a, b]);
                Fm[a, b] = acc;
            }
        var O = E3AMat(Fm);
        var ric = new long[14, 14]; long scal = 0;
        for (int b = 0; b < 14; b++) for (int d = 0; d < 14; d++) for (int a = 0; a < 14; a++) ric[b, d] += sig86[a] * R[a, d, a, b];
        for (int b = 0; b < 14; b++) scal += sig86[b] * ric[b, b];
        for (int j = 0; j < 14; j++)
        {
            var expect = new Dense();   // -4 (Ric_jc - R g_jc/2) Gamma^c, times 2 to stay integral
            for (int c = 0; c < 14; c++) { long gt2 = 2 * ric[j, c] - (j == c ? scal * sig86[j] : 0); if (gt2 != 0) expect.AddMono(rep.Up(c), -4 * gt2); }
            if (!expect.SameScaled(O[j], 2)) control = false;
        }
    }
    // gradient on the ansatz and the generic counterexample, evaluated with matrices
    Dense[] Grad3Mat(Dense[] T, Dense[] oOfWedge)
    {
        var g = new Dense[14];
        var Mab = new Dense[14, 14];
        for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++)
            {
                var acc = new Dense();
                for (int j = 0; j < 14; j++)
                {
                    if (j == a || j == b) continue;
                    var g3 = rep.G[j] * rep.G[a] * rep.G[b];
                    acc.AddScaled(T[j].RightMono(g3), -sig86[j]); acc.AddScaled(T[j].LeftMono(g3), -sig86[j]);
                }
                Mab[a, b] = acc; var neg = new Dense(); neg.AddScaled(acc, -1); Mab[b, a] = neg;
            }
        for (int a = 0; a < 14; a++)
        {
            var acc = new Dense(); acc.AddScaled(oOfWedge[a], 1);
            for (int b = 0; b < 14; b++)
            {
                if (b == a) continue;
                acc.AddScaled(Dense.Mul(T[b], Mab[a, b]), sig86[b]); acc.AddScaled(Dense.Mul(Mab[a, b], T[b]), -sig86[b]);
            }
            g[a] = acc;
        }
        return g;
    }
    Dense?[,] WedgeMat(Dense[] T) { var w = new Dense?[14, 14]; for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++) w[a, b] = Dense.Sub(Dense.Mul(T[a], T[b]), Dense.Mul(T[b], T[a])); return w; }
    var T0m = rep.G.Select(g => Dense.FromMono(g)).ToArray();
    var g3m = Grad3Mat(T0m, o2);
    bool grad936 = Enumerable.Range(0, 14).All(a => g3m[a].SameScaled(T0m[a], 936));
    bool ceMat = false; string ceMatText = "no counterexample to evaluate";
    if (ceT != null && ceD != null && counterexample != null)
    {
        var Tm = ceT.Select(t => rep.Image(t)).ToArray(); var Dm = ceD.Select(t => rep.Image(t)).ToArray();
        var oW = E3AMat(WedgeMat(Tm)); var gM = Grad3Mat(Tm, oW);
        long pred = 0, naive = 0;
        for (int a = 0; a < 14; a++) { pred += sig86[a] * Dense.TraceProd(Dm[a], gM[a]); naive += sig86[a] * Dense.TraceProd(Dm[a], oW[a]); }
        Q predQ = new Q(pred, 128), naive3Q = new Q(3 * naive, 128);
        ceMat = predQ.ToString() == (string)counterexample["gradientFormula"] && naive3Q.ToString() == (string)counterexample["threeTimesNaive"] && predQ != naive3Q;
        ceMatText = $"gradient formula {predQ}, 3 x naive {naive3Q}";
    }
    Check("E9-real-128-matrix-route", cliff && badTrace == 0 && hom && cov && wedge && beta312 && sqOk && classOk && control && grad936 && ceMat,
        $"real integer 128 x 128 signed-permutation gammas of signature (8,6) (orthonormal frame of lambda = 1/5, L = 1): Clifford relations: {cliff}; nonempty ordered monomials with nonzero trace: {badTrace} of 16383 (so the 2^14 monomials are trace-orthogonal: the representation is faithful, Cl(8,6) = M(128,R), and tr/128 is the scalar part); abstract product rule equals the matrix product on 20000 random monomial pairs: {hom}; covariance on the 91 generators: {cov}; [Gamma_a,Gamma_b] = 2 Gamma_a Gamma_b: {wedge}; E3A(T^T)_j = 312 Gamma_j: {beta312}; E3A(F_B) by square classes of the frame normalisations {{{string.Join(",", classes.Keys)}}}: class 1 gives {alphaMat?.ToString() ?? "?"} Gamma_j, the irrational classes give 0 exactly: {classOk}; E3A = -(Ric - R g/2).Gamma on 2 random integer algebraic curvature tensors: {control}; true cubic gradient at the ansatz = 936 Gamma_a: {grad936}; generic counterexample re-evaluated with matrices ({ceMatText}) agrees with the abstract computation: {ceMat}");
    tables["cliffordMinusRealForm"] = "With {Gamma_a,Gamma_b} = -2 g_ab on signature (8,6) the algebra is Cl(6,8), of quaternionic type M(64,H) [recalled classification]; it has no real 128-dimensional representation, so that convention was computed only in the abstract Clifford algebra of the Gram form. The exploration described it as T = i x Gamma in the real representation.";
}

// =====================================================================================================
// F. The draft's text
// =====================================================================================================
{
    string draftPath = Path.Combine(repoRoot, "docs", "Reference", "ExperimentReferences", "texts", "GU-DRAFT-2021-TEXT.txt");
    var lines = File.Exists(draftPath) ? File.ReadAllLines(draftPath) : Array.Empty<string>();
    var quotes = new (int line, string text, string topic)[]
    {
        (913, "with a freedom to assign either a (0,1)", "trace sign"),
        (914, "or (1,0) signature to the trace component. In this exposition we choose the later", "trace sign"),
        (917, "= (4, 6)      for i = 1, n = 4", "eq 3.9"),
        (1074, "a (3, 6) signature on the space of traceless symmetric two tensors which, when", "signature discussion"),
        (1076, "become either a (3, 7) or the (4, 6) metric respectively. Here again, we make an", "signature discussion"),
        (1077, "anthropic choice and select the latter of the two for two reasons.", "signature discussion"),
        (1084, "could lead to (4, 10) or (8, 6) in the discarded former cases of (7, 3) or (3, 7),", "signature discussion"),
        (1085, "or (5, 9) or (7, 7) in the case of the latter (4, 6) or (6, 4). We do not know how", "signature discussion"),
        (1086, "to choose between these however as this is one of the few places in the model", "signature discussion"),
        (1087, "where choices are made that are not yet forced.", "signature discussion"),
        (1088, "To begin with, we will assume that the metric on Y is split with signature", "signature discussion"),
        (1089, "(7, 7) (rather than (9, 5) which can be worked out by the interested reader) as", "signature discussion"),
        (1764, "determines a metric g", "distinguished connection"),
        (1764, "on T Y given the metric data", "distinguished connection"),
        (1765, "already present on the horizontal and vertical tangent sub-bundles HY and VY .", "distinguished connection"),
        (1766, "This, in turn, determines a Levi-Civita connection", "distinguished connection"),
        (1767, "of notation, we will consider as determining a spin connection on the structure", "distinguished connection"),
        (2236, "(9.8)", "eq 9.8"),
        (2249, "= T\u03c9                 (9.10)", "eq 9.10"),
        (2251, "R\u00b5\u03bd \u2212 2s g\u00b5\u03bd      \u039bg\u00b5\u03bd", "annotation under eq 9.10"),
        (2253, "T\u00b5\u03bd", "annotation under eq 9.10"),
        (2994, "(FB       +   1   dB       T\u03c9     1", "eq 12.4 (the coefficients 1/2 and 1/3 are printed as stacked fractions)"),
        (2995, "+ T\u03c9 \u2227 T\u03c9 )   > 14", "eq 12.4"),
        (2996, "\u03c9        2        \u03c9          3             Yg", "eq 12.4: denominators 2 and 3"),
        (3000, "(12.4)", "eq 12.4"),
    };
    var qRows = new List<Dictionary<string, object>>(); bool all = lines.Length > 0;
    foreach (var (ln, text, topic) in quotes)
    {
        // line numbers are 1-based (as printed by grep -n)
        bool ok = ln <= lines.Length && lines[ln - 1].Contains(text);
        int found = ok ? ln : Array.FindIndex(lines, l => l.Contains(text)) + 1;
        all &= ok;
        qRows.Add(new Dictionary<string, object> { ["line"] = ln, ["topic"] = topic, ["quotedText"] = text, ["foundAtStatedLine"] = ok, ["firstLineContainingText"] = found, ["fullLine"] = ln <= lines.Length ? lines[ln - 1].Trim() : "" });
    }
    tables["draftQuotes"] = qRows;
    tables["structuralConclusion"] = "Statement about OUR computation and the draft's text: writing the draft's freedom in the sign of the trace direction as the one-parameter family G_lambda, the tautological total-space metric over flat X is Einstein for exactly one value, lambda = 1/5 (either sign of L). That value has lambda < 1/4, i.e. fibre signature (7,3) or (3,7) and total signature (8,6) or (4,10): the trace-sign sector that the draft's text sets aside (lines 1084-1085). In the sector the draft adopts (lambda > 1/4: fibre (6,4)/(4,6), total (7,7) or (5,9)) the family has no Einstein point. In our parametrisation the Frobenius form as printed in eq 3.8 is lambda = 0 and the same form with the sign of the trace component reversed at unchanged size is lambda = 1/2 [our reading]; both are among the sampled members and neither is Einstein.";
    Check("F1-draft-text-quotes", all,
        $"all {quotes.Length} quoted fragments found at the stated 1-based line numbers of the draft text mirror (trace sign 913-917; signature discussion 1074-1089; Levi-Civita connection of the metric on TY 1764-1767; eq 9.8, eq 9.10 and its annotation 2236-2253; eq 12.4 with denominators 2 and 3, 2994-3000): {all}{(all ? "" : " -- misses: " + string.Join(", ", qRows.Where(r => !(bool)r["foundAtStatedLine"]).Select(r => $"{r["line"]}->{r["firstLineContainingText"]}")))}");
}

// =====================================================================================================
tables["inferredNotComputed"] = new[]
{
    "Killing algebra of dimension 24 at lambda = 1/5 (n = 4): INFERRED from nabla Riem = 0 (computed) and the 10-dimensional stabiliser of Riem (computed) through the recalled theorem that on a locally symmetric space every skew endomorphism preserving the curvature integrates to a local isometry fixing the point (14 + 10 = 24 = dim sl(5)). Not computed at n = 4. At n = 2 the 8 Killing fields are exhibited symbolically (check C5).",
    "Identification of the 10-dimensional holonomy algebra with so(2,3) (L > 0) or so(1,4) (L < 0): from the computed Killing-form inertia and the recalled classification of real forms of the unique 10-dimensional simple type.",
    "Irreducibility from the one-dimensional commutant uses complete reducibility of representations of a semisimple algebra [recalled].",
    "At the sampled lambda != 1/5 the Killing algebra has dimension exactly 20 = dim aff(4): the isotropy of any Killing algebra embeds in the stabiliser of Riem (dimension 6, computed) [recalled standard fact]; aff(4) realises 20.",
    "Local isometry of the lambda = 1/5 member with an open subset of a symmetric space of sl(5) type: follows from the hypersurface model (check A) by the exploration's hand argument; not computed here beyond A, B, C.",
    "The 1/L law for L > 0 also follows from the dilation x -> c x, which maps (h, L) to (c^2 h, L); h was kept symbolic in B and drops out of Ric/g.",
};
tables["notPorted"] = new[]
{
    "The exploration's n = 2 coordinate (Christoffel) curvature computation: replaced by the symbolic Nomizu computation at n = 2, 3, 4, the Gram check B0, the phase652 cross-check and the symbolic Killing computation at n = 2.",
    "The exploration's scalar-mode fluctuation side note (item 5): omitted. It is not a consistent truncation and no spectrum is claimed.",
    "The exploration's floating-point singular-value rank of the span of F_B: replaced by the exact rank 10 of the curvature operator.",
};
int passed = checks.Count(c => (bool)c["passed"]);
bool allOk = passed == checks.Count && disagreements.Count == 0;
string terminal = allOk
    ? "total-space-einstein-point-and-literal-vacuum-audit-complete-exploration-reproduced-unique-einstein-point-in-the-signature-sector-the-draft-sets-aside-displacement-equation-solved-on-the-ansatz-reality-convention-dependent"
    : "total-space-einstein-point-and-literal-vacuum-audit-complete-review-required-port-disagrees-with-exploration-or-check-failed";
tables["disagreementsWithExploration"] = disagreements;
tables["explorationRecordNotes"] = recordNotes;
string scope = "OUR analysis of the draft-literal background (Levi-Civita connection of the tautological metric on the bundle of Lorentzian metrics over flat R^4). Not the author's theory. No prediction. No comparison with observation. The solution of the displacement equation on the invariant ansatz is not claimed to be healthy or meaningful; no fluctuation spectrum is computed.";
var summaryTables = new Dictionary<string, object>();
foreach (var k in new[] { "nomizuSymbolic", "displacementEquationIngredients", "displacementEquation", "otherLambdaAnsatz", "structuralConclusion", "inferredNotComputed", "notPorted", "disagreementsWithExploration", "explorationRecordNotes" })
    if (tables.TryGetValue(k, out var v)) summaryTables[k] = v;
summaryTables["membersEinsteinPoint"] = memberRows.Where(r => (string)r["lambda"] == "1/5").ToList();
Dictionary<string, object> Doc(Dictionary<string, object> t) => new()
{
    ["phaseId"] = "phase665-total-space-einstein-point-and-literal-vacuum-audit",
    ["terminalStatus"] = terminal,
    ["scope"] = scope,
    ["checks"] = checks, ["checksPassed"] = passed, ["checksTotal"] = checks.Count,
    ["tables"] = t,
    ["promotedPhysicalMassClaimCount"] = 0,
};
var full = Doc(tables); full["elapsedSeconds"] = System.Math.Round(sw.Elapsed.TotalSeconds, 1);
string outDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "output"));
Directory.CreateDirectory(outDir);
var jo = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "total_space_einstein_point_and_literal_vacuum_audit.json"), JsonSerializer.Serialize(full, jo));
File.WriteAllText(Path.Combine(outDir, "total_space_einstein_point_and_literal_vacuum_audit_summary.json"), JsonSerializer.Serialize(Doc(summaryTables), jo));
Console.WriteLine($"disagreements with the exploration: {(disagreements.Count == 0 ? "none" : string.Join(" | ", disagreements))}");
foreach (var note in recordNotes) Console.WriteLine($"record note: {note}");
Console.WriteLine($"terminalStatus: {terminal}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
Console.WriteLine($"elapsed: {sw.Elapsed.TotalSeconds:F1}s");
return 0;
