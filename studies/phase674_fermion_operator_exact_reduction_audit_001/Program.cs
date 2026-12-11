// Phase674 - the fermionic operator of the April 2021 draft ("eq. 9.18 read literally", conventions of phase673) on the
// literal background in the adopted signature WITHOUT freezing the coefficients: exact reduction of the modes with base
// momentum to an operator on values, and what is left of the frozen-symbol shells of phase673.
// OUR analysis of one reading on one fixed background. Exact arithmetic in every verdict; anything modular says so in
// its check text; floating point appears only as a quoted side note of the exploration and enters nothing.
// No measured value, no unit, no comparison with observation; nothing here is a statement about any observed particle.
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P665;
using P666;
using P674;

var rep = new Report(); var tables = new Dictionary<string, object>(); var PO = Report.PO;
string? studyDir = AppContext.BaseDirectory;
while (studyDir != null && !File.Exists(Path.Combine(studyDir, "Phase674FermionOperatorExactReductionAudit.csproj"))) studyDir = Path.GetDirectoryName(studyDir.TrimEnd(Path.DirectorySeparatorChar));
if (studyDir == null) throw new InvalidOperationException("study directory not found from " + AppContext.BaseDirectory);
string skip = Environment.GetEnvironmentVariable("P674_SKIP") ?? ""; bool full = skip.Length == 0;       // diagnostics only: letters of parts to skip
Console.WriteLine("phase674: adopted signature (7,7), fibre parameter 1/2, L = n_E = 1; at most 4 worker threads");
const int NM = 14, NS = 128, NV = 1920;
string Str(Q q) => q.ToString();
bool trace = Environment.GetEnvironmentVariable("P674_TRACE") is { Length: > 0 };
void Tr(string m) { if (trace) Console.WriteLine($"  .. {rep.Clock.Elapsed.TotalSeconds:F1}s {m}"); }

// =====================================================================================================================
// A. geometry, spin representation, symbol
// =====================================================================================================================
var geo = new Geo();
rep.Check("A1-rational-orthonormal-frame-levi-civita-data-and-gamma-matrices", geo.GramOk && geo.DecompositionOk && geo.MetricCompatible && geo.TorsionFree && geo.Reductive && geo.CliffordOk,
    $"one rational frame of m (14 vectors, entries with denominators 2, 3, 4, 6, 12): Gram matrix of the invariant form eta(b,b') + 4(tr SS' - (1/2) tr S tr S') equal to diag(+1,-1) x 7: {geo.GramOk}; every bracket of the 20 generators decomposes exactly in frame + isotropy: {geo.DecompositionOk}; Nomizu map of the Levi-Civita connection metric: {geo.MetricCompatible}, torsion-free: {geo.TorsionFree}; [h, m] in m: {geo.Reductive}; integer gamma matrices (signed permutations), gamma_a gamma_b + gamma_b gamma_a = 2 eta_ab, chirality element diagonal with square 1 and anticommuting with every gamma: {geo.CliffordOk}");
var ric = geo.Ricci(); bool ricDiag = true; Q scal = Q.Zero; var ricFive = new HashSet<Q>(); var ricNine = new HashSet<Q>();
for (int a = 0; a < NM; a++) { for (int b = 0; b < NM; b++) if (a != b && !ric[a, b].IsZero) ricDiag = false; var d = ric[a, a] * (Q)Geo.EtaF[a]; scal += d; (Geo.Five.Contains(a) ? ricFive : ricNine).Add(d); }
rep.Check("A2-ricci-one-quarter-and-minus-five-quarters-scalar-minus-ten", ricDiag && ricFive.SetEquals(new[] { Q.F(1, 4) }) && ricNine.SetEquals(new[] { Q.F(-5, 4) }) && scal == (Q)(-10),
    $"Ricci diagonal in the frame: {ricDiag}; Ric/g on the five legs (four horizontal + fibre trace): {{{string.Join(",", ricFive)}}}; on the nine traceless fibre legs: {{{string.Join(",", ricNine)}}}; scalar curvature {scal}");
{
    bool bi = true;
    for (int a = 0; a < NM; a++) for (int b = 0; b < a; b++) for (int c = 0; c < b; c++) { var rab = geo.Rmat(a, b); var rbc = geo.Rmat(b, c); var rca = geo.Rmat(c, a); for (int d = 0; d < NM; d++) if (!(rab[d, c] + rbc[d, a] + rca[d, b]).IsZero) bi = false; }
    rep.Check("A3-first-bianchi-identity", bi, $"R(a,b)c + R(b,c)a + R(c,a)b = 0 on all 364 triples of frame vectors, exactly: {bi}");
}
var pairs = new List<(int c, int d)>(); for (int c = 0; c < NM; c++) for (int d = 0; d < c; d++) pairs.Add((c, d));
{
    bool ok = true;
    foreach (var (c, d) in pairs)
    {
        var A = Geo.Generator(c, d); var s = geo.SpinOf(A, out long den);
        for (int f = 0; f < NM; f++)
        {
            var l1 = Tl.DenseTimesMon(s, geo.G[f]); var l2 = Tl.MonTimesDense(geo.G[f], s); var rhs = new long[NS * NS];
            for (int dd = 0; dd < NM; dd++) if (!A[dd, f].IsZero) Geo.AddMon(rhs, geo.G[dd], (long)(A[dd, f] * (Q)den).N);
            for (int i = 0; i < rhs.Length; i++) if (l1[i] - l2[i] != rhs[i]) { ok = false; break; }
        }
    }
    rep.Check("A4-spin-representation-of-all-91-generators", ok, $"[s(A), gamma_f] = gamma_d A^d_f with s(A) = (1/4) A^c_d gamma_c gamma^d for all 91 generators of so(7,7) and all 14 f (1274 identities of 128 x 128 integer matrices): {ok}");
}
// spin curvature contraction
{
    var sR = new Dictionary<(int, int), (long[] m, long den)>(); long L = 1;
    for (int a = 0; a < NM; a++) for (int b = 0; b < a; b++) { var m = geo.SpinOf(geo.Rmat(a, b), out long den); sR[(a, b)] = (m, den); sR[(b, a)] = (m.Select(x => -x).ToArray(), den); L = L / Mp.Gd(L, den) * den; }
    var cj = new Q[NM]; bool prop = true;
    Parallel.For(0, NM, PO, j =>
    {
        var acc = new long[NS * NS];
        for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++)
            {
                if (a == b || a == j || b == j) continue; var (m, den) = sR[(a, b)]; var t = Tl.MonTimesDense(geo.G[j] * geo.Up[a] * geo.Up[b], m); long f = L / den;
                for (int i = 0; i < acc.Length; i++) acc[i] += f * t[i];
            }
        var g = geo.G[j]; var c = Q.F(acc[g.P[0]], g.S[0] * L); cj[j] = c; var want = new long[NS * NS]; Geo.AddMon(want, g, 1);
        for (int i = 0; i < acc.Length; i++) if ((Q)acc[i] != c * (Q)(want[i] * L)) { prop = false; break; }
    });
    var c5 = Geo.Five.Select(a => cj[a]).Distinct().ToArray(); var c9 = Geo.Nine.Select(a => cj[a]).Distinct().ToArray();
    rep.Check("A5-spin-curvature-contraction-is-21-over-4-and-15-over-4-times-gamma", prop && c5.Length == 1 && c5[0] == Q.F(21, 4) && c9.Length == 1 && c9[0] == Q.F(15, 4),
        $"sum over a, b (distinct, distinct from j) of gamma_j gamma^a gamma^b s(R(f_a, f_b)) = c_j gamma_j exactly: {prop}; c_j on the five legs: {{{string.Join(",", c5.Select(Str))}}}, on the nine: {{{string.Join(",", c9.Select(Str))}}} (the Einstein eigenvalues 21/4 and 15/4 of phase673, so the coefficients tau = 21, 15 of the displacement solutions are those of this frame)");
}

// symbol, invariant-form candidates, covariance under all 91 generators
var sig = new SpM[NM]; Parallel.For(0, NM, PO, a => sig[a] = geo.Sigma(a));
Mon? FindC(int sign)
{
    var sym = geo.G.Select(g => g.T().Same(g)).ToArray();
    foreach (var cand in new[] { Enumerable.Range(0, NM).Where(a => !sym[a]).ToArray(), Enumerable.Range(0, NM).Where(a => sym[a]).ToArray() })
    {
        var cm = Mon.Id(); foreach (int a in cand) cm = cm * geo.G[a];
        if (Enumerable.Range(0, NM).All(a => (cm * geo.G[a]).Same((geo.G[a].T() * cm).Scaled(sign)))) return cm;
    }
    return null;
}
var cP = FindC(1); var cM = FindC(-1); if (cP == null || cM == null) throw new InvalidOperationException("charge conjugation matrices not found");
var candNames = new List<string>(); var cands = new List<SpM>();
foreach (var (sg, cm) in new[] { (1, cP), (-1, cM) })
{
    string tag = sg == 1 ? "C+" : "C-";
    var D = new long[(long)NV * NV]; Geo.AddBlockMon(D, 14, 14, cm, 1); cands.Add(SpM.FromDense(D, 1)); candNames.Add($"nu.nu {tag}");
    D = new long[(long)NV * NV]; for (int a = 0; a < NM; a++) Geo.AddBlockMon(D, a, a, cm, Geo.EtaF[a]); cands.Add(SpM.FromDense(D, 1)); candNames.Add($"zeta.zeta eta {tag}");
    D = new long[(long)NV * NV]; for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++) Geo.AddBlockMon(D, a, b, geo.Up[a].T() * cm * geo.Up[b], 1); cands.Add(SpM.FromDense(D, 1)); candNames.Add($"(g.zeta)(g.zeta) {tag}");
    D = new long[(long)NV * NV]; for (int a = 0; a < NM; a++) Geo.AddBlockMon(D, a, 14, geo.Up[a].T() * cm, 1); cands.Add(SpM.FromDense(D, 1)); candNames.Add($"(g.zeta) nu {tag}");
    D = new long[(long)NV * NV]; for (int a = 0; a < NM; a++) Geo.AddBlockMon(D, 14, a, cm * geo.Up[a], 1); cands.Add(SpM.FromDense(D, 1)); candNames.Add($"nu (g.zeta) {tag}");
}
var candT = cands.Select(g => g.T()).ToArray();
{
    int badCov = 0, badInv = 0;
    Parallel.For(0, pairs.Count, PO, g =>
    {
        var (c, d) = pairs[g]; var A = Geo.Generator(c, d); var R = geo.Rho(A);
        for (int P = 0; P < NM; P++)
        {
            var lhs = SpM.Lin(((Q)1, R * sig[P]), ((Q)(-1), sig[P] * R));
            var terms = Enumerable.Range(0, NM).Where(cc => !A[P, cc].IsZero).Select(cc => (-A[P, cc], sig[cc])).ToArray();
            var rhs = terms.Length == 0 ? SpM.Zero() : SpM.Lin(terms);
            if (!lhs.Same(rhs)) Interlocked.Increment(ref badCov);
        }
        var Rt = R.T();
        for (int k = 0; k < cands.Count; k++) if (!SpM.Lin(((Q)1, Rt * cands[k]), ((Q)1, cands[k] * R)).IsZero) Interlocked.Increment(ref badInv);
    });
    rep.Check("A6-symbol-covariance-under-all-91-generators", badCov == 0, $"rho(A) sigma(P) - sigma(P) rho(A) = sigma(A.P) on the 1920 values for all 91 generators and all 14 frame covectors (1274 exact identities; failures: {badCov}). With it det sigma(P) is a polynomial in P.P alone (first fundamental theorem), which carries every exact statement about the symbol from side S to all momenta.");
    rep.Check("C6a-ten-candidate-forms-are-invariant", badInv == 0, $"the ten bilinear forms [{string.Join("; ", candNames)}] satisfy rho(A)^T G + G rho(A) = 0 for all 91 generators (910 exact identities; failures: {badInv}). [recalled] They span all invariant bilinear forms on the values: 2 on the spinor, and zeta = (gamma-trace part) + (gamma-traceless part) gives 2 + 2 + 2 + 2 more.");
}
// the form index needs the Levi-Civita connection
{
    bool anti = true;
    for (int j = 0; j < NM; j++) for (int a = 0; a < NM; a++) for (int b = 0; b < a; b++) if (a != j && b != j && !(geo.G[j] * geo.Up[a] * geo.Up[b]).Same((geo.G[j] * geo.Up[b] * geo.Up[a]).Scaled(-1))) anti = false;
    // a torsion-free change of the connection on the form index: Gamma^b_{mc} -> Gamma^b_{mc} + S^b_{mc}, S symmetric in (m, c)
    var S = new long[NM, NM, NM]; ulong seed = 20261211; long Rnd() { seed = seed * 6364136223846793005UL + 1442695040888963407UL; return (long)((seed >> 33) % 7) - 3; }
    for (int b = 0; b < NM; b++) for (int m = 0; m < NM; m++) for (int c = 0; c <= m; c++) { S[b, m, c] = Rnd(); S[b, c, m] = S[b, m, c]; }
    var terms = new (Q, SpM)[NM];
    Parallel.For(0, NM, PO, m => { var D = new long[(long)NV * NV]; for (int c = 0; c < NM; c++) for (int b = 0; b < NM; b++) Geo.AddBlockMon(D, c, b, Mon.Id(), -S[b, m, c]); terms[m] = ((Q)1, sig[m] * SpM.FromDense(D, 1)); });
    var delta = SpM.Lin(terms); bool zetaRowsUntouched = Enumerable.Range(0, 14 * NS).All(i => delta.C[i].Length == 0); bool nuRowChanges = Enumerable.Range(14 * NS, NS).Any(i => delta.C[i].Length != 0);
    rep.Check("A7-levi-civita-connection-on-the-form-index-is-forced", anti && zetaRowsUntouched && nuRowChanges,
        $"gamma_j gamma^a gamma^b is antisymmetric in (a, b) for all distinct triples: {anti}; adding a symmetric tensor S^b_(mc) (a pseudo-random integer one; any two torsion-free connections differ by such a tensor) to the connection on the form index leaves every E_j row of the operator unchanged: {zetaRowsUntouched}; the E_nu row (the divergence) changes: {nuRowChanges}. So E_j sees only the exterior covariant derivative, and E_nu, the divergence, needs the metric connection: Levi-Civita on the form index is forced, not chosen. [the last sentence is an argument; the two facts before it are exact]");
}

// =====================================================================================================================
// operators on values for both rays; stabiliser
// =====================================================================================================================
var rhoLam = new SpM[NM]; Parallel.For(0, NM, PO, m => rhoLam[m] = geo.Rho(geo.Lam[m]));
var rhoK = new SpM[6]; Parallel.For(0, 6, PO, k => rhoK[k] = geo.Rho(geo.K[k]));
var rayS = new RayOps(geo, sig, rhoLam, rhoK, 3); var rayT = new RayOps(geo, sig, rhoLam, rhoK, 0);
var mOps = new Dictionary<string, SpM>();
foreach (int s in new[] { 1, -1 }) foreach (int e in new[] { 1, -1 }) mOps[$"Mc{(s > 0 ? '+' : '-')}{(e > 0 ? '+' : '-')}"] = geo.Zeroth(geo.TChiral4(s), e);
foreach (int e in new[] { 1, -1 }) mOps[$"Mp{(e > 0 ? '+' : '-')}"] = geo.Zeroth(geo.TPlain4(), e);
Q Dot(Q[] x, Q[] y, int[]? only = null) { Q t = Q.Zero; for (int a = 0; a < NM; a++) if (only == null || only.Contains(a)) t += (Q)Geo.EtaF[a] * x[a] * y[a]; return t; }
{
    bool ok = true; var txt = new List<string>();
    foreach (var ray in new[] { rayS, rayT })
    {
        var nn = Dot(ray.Nu, ray.Nu); var tt = Dot(ray.Tr, ray.Tr); var nt = Dot(ray.Nu, ray.Tr); var a5 = Dot(ray.Nu, ray.Nu, Geo.Five); var b9 = Dot(ray.Nu, ray.Nu, Geo.Nine);
        if (nn != Q.F(1, 8) || tt != (Q)(-1) || nt != Q.F(-1, 4) || a5 != Q.F(-1, 16) || b9 != Q.F(3, 16) || !ray.EquivarianceOnCovector) ok = false;
        txt.Add($"ray along axis {ray.R} (side {(ray.R == 3 ? "S" : "T")}): g^-1(nu,nu) = {nn}, g^-1(tr,tr) = {tt}, g^-1(nu,tr) = {nt}, nu.nu on the five / nine legs = {a5} / {b9}; replacement of the transverse derivative tested on the covector field Psi(p) = p: {ray.EquivarianceOnCovector}; denominators of C, C_K: {ray.Conn.Den}, {ray.CK.Den}");
    }
    rep.Check("C1-norm-of-the-radial-covector-is-one-eighth", ok, string.Join(" | ", txt) + ". Since d(xi) = 2 xi nu on the group directions, g^-1(d xi, d xi) = 4 xi^2 g^-1(nu,nu) = xi^2/2.");
}
if (!skip.Contains('A'))
{
    var jobs = new List<(string name, Func<bool> f)>();
    foreach (var ray in new[] { rayS, rayT })
        foreach (int k in ray.Stab)
        {
            var rk = rhoK[k]; var r0 = ray;
            jobs.Add(($"A_nu r{ray.R}", () => SpM.Commute(rk, r0.ANu))); jobs.Add(($"A_I r{ray.R}", () => SpM.Commute(rk, r0.AI))); jobs.Add(($"B r{ray.R}", () => SpM.Commute(rk, r0.B))); jobs.Add(($"C+C_K r{ray.R}", () => SpM.Commute(rk, r0.K0)));
        }
    for (int k = 0; k < 6; k++) { var rk = rhoK[k]; jobs.Add(("C all h", () => SpM.Commute(rk, rayS.Conn))); foreach (var (nm, m) in mOps) { var mm = m; jobs.Add(($"{nm} all h", () => SpM.Commute(rk, mm))); } }
    var res = new bool[jobs.Count]; Parallel.For(0, jobs.Count, PO, t => res[t] = jobs[t].f());
    var failed = jobs.Where((j, t) => !res[t]).Select(j => j.name).Distinct().ToArray();
    rep.Check("A8-operators-on-values-commute-with-the-stabiliser-on-both-rays", failed.Length == 0,
        $"A_nu, A_I, B and C + C_K commute with the three stabiliser generators of each ray (so(1,2) on side S, so(3) on side T); the connection term C and the six zeroth-order operators M_T (chiral member: both chirality signs and both eps_C; plain link: both eps_C) commute with all six generators of so(1,3): {jobs.Count} exact commutators, failures: [{string.Join(", ", failed)}]");
}

// =====================================================================================================================
// B. side S: weights, highest-weight spaces, restriction
// =====================================================================================================================
var sS = new SideS(geo);
string MultStr(string k) => string.Join(", ", sS.Mult[k].Select(kv => $"j={Tl.J(kv.Key)}: {kv.Value}"));
{
    var mn = sS.Mult["nu"]; var ma = sS.Mult["all"];
    bool ok = sS.SlotStructureOk && sS.BoostDiagonalOk && sS.HalfOdd && mn.Count == 3 && mn[1] == 8 && mn[3] == 16 && mn[5] == 8 && ma.Count == 5 && ma[1] == 104 && ma[3] == 160 && ma[5] == 112 && ma[7] == 40 && ma[9] == 8;
    rep.Check("B1-little-group-spin-multiplicities-by-exact-characters", ok,
        $"boost K_01 of the side-S stabiliser: acts inside each slot: {sS.SlotStructureOk}; diagonal on the values after the rational light-cone change of the form index: {sS.BoostDiagonalOk}; form-index weights [{string.Join(",", sS.WForm.Select(Str))}]; spinor weights (twice the weight: count) {{{string.Join(", ", sS.SpinorWeights.Select(kv => $"{kv.Key}: {kv.Value}"))}}}; weight multiplicities on the values {{{string.Join(", ", sS.WeightDims.Select(kv => $"{kv.Key}/2: {kv.Value}"))}}}; all weights half-odd: {sS.HalfOdd}; multiplicities m_j = dim W_j - dim W_(j+1): nu: {MultStr("nu")}; zeta: {MultStr("zeta")}; zeta + nu: {MultStr("all")}");
}
var blocks = sS.Blocks;
var opS = new Dictionary<string, SpM> { ["A"] = rayS.ANu, ["AI"] = rayS.AI, ["B"] = rayS.B, ["K0"] = rayS.K0, ["chi"] = geo.Chi() };
foreach (var (nm, m) in mOps) opS[nm] = m;
{
    var adapted = new Dictionary<string, SpM>(); var names = opS.Keys.ToArray(); var ad = new SpM[names.Length];
    Parallel.For(0, names.Length, PO, t => ad[t] = sS.Adapt(opS[names[t]]));
    bool weightOk = true, closureOk = true;
    for (int t = 0; t < names.Length; t++) { if (!sS.PreservesWeight(ad[t])) weightOk = false; foreach (var b in blocks.Values) { b.Op[names[t]] = sS.Restrict(b, ad[t], out bool cl); if (!cl) closureOk = false; } }
    int totalDim = blocks.Values.Sum(b => (b.J2 + 1) * b.Dim); var dims = blocks.Values.Select(b => b.Dim).ToArray();
    rep.Check("B2-highest-weight-spaces-and-exact-restriction-of-all-operators", sS.LadderOk && sS.RaisingOk && weightOk && closureOk && dims.SequenceEqual(new[] { 104, 160, 112, 40, 8 }) && totalDim == 1920,
        $"E+ = K_02 + ({sS.LadderY}) K_12 raises the boost weight by one and E- lowers it: {sS.LadderOk && sS.RaisingOk}; U_j = kernel of E+ on the weight-j space as an exact rational kernel (modular elimination, rational reconstruction, every kernel vector verified exactly; the rank is then exact): {string.Join("; ", blocks.Values.Select(b => $"j={b.JName}: weight space {b.WeightDim}, rank of E+ {b.RankEp}, dim U_j = {b.Dim}"))}; sum of (2j+1) dim U_j = {totalDim}; all {names.Length} operators [{string.Join(", ", names)}] preserve the weight: {weightOk}, and restrict to every U_j with the closure X n_b = sum_a X_r[a,b] n_a verified exactly at every position: {closureOk}");
    foreach (var b in blocks.Values) b.Op["Kt"] = RatMat.Lin(((Q)1, b.Op["K0"]), ((Q)(-2), b.Op["A"]), ((Q)1, b.Op["AI"]));
}
rep.Check("B3-no-finite-closed-sector-only-the-operator-on-values-is-computed", sS.HalfOdd && sS.WForm.All(w => w.D.IsOne),
    $"[recalled, standard] a closed sector of modes with base momentum k needs a representation F of the stabiliser of k in the general linear group, GL(3) semidirect R^3, with a non-zero intertwiner into the values over the point stabiliser; every finite-dimensional representation of gl(3) restricts to the rotation (here: so(1,2)) subalgebra with INTEGER spins only (irreducibles sit in tensor powers of the three-dimensional representation and its dual; the double cover of GL(3,R) has no faithful finite-dimensional representation). [verified here] every weight of the boost on the 1920 values is half-odd ({sS.HalfOdd}) while the weights on the vector index are integers ({sS.WForm.All(w => w.D.IsOne)}). Consequence: NO finite-dimensional closed sector exists for these fields; every true sector is infinite-dimensional. What is computed below is ONLY the operator on values P = s A_nu + sig A_I + y B + C + C_K + M_T on the multiplicity spaces U_j (the diagonal block common to every sector containing spin j). EVERY EXPONENT STATEMENT BELOW IS A STATEMENT ABOUT THAT BLOCK, NOT THE SPECTRUM OF A CLOSED SECTOR. [inferred, by hand] that this block is the canonical diagonal part for infinite-dimensional sectors.");

// =====================================================================================================================
// C6. invariant forms, unitary shift
// =====================================================================================================================
List<long[]> Equations(SpM[] mats)
{
    int w = mats.Length; var set = new HashSet<(long, long, long, long, long, long, long, long, long, long)>(); var cur = new Dictionary<int, long[]>();
    for (int i = 0; i < NV; i++)
    {
        cur.Clear();
        for (int k = 0; k < w; k++) { if (mats[k].Den != 1) throw new InvalidOperationException("integer matrices expected"); for (int x = 0; x < mats[k].C[i].Length; x++) { if (!cur.TryGetValue(mats[k].C[i][x], out var row)) cur[mats[k].C[i][x]] = row = new long[10]; row[k] = mats[k].V[i][x]; } }
        foreach (var r in cur.Values) set.Add((r[0], r[1], r[2], r[3], r[4], r[5], r[6], r[7], r[8], r[9]));
    }
    return set.Select(t => new[] { t.Item1, t.Item2, t.Item3, t.Item4, t.Item5, t.Item6, t.Item7, t.Item8, t.Item9, t.Item10 }).ToList();
}
SpM Form(BigInteger[] x) => SpM.Lin(Enumerable.Range(0, 10).Where(k => !x[k].IsZero).Select(k => (new Q(x[k], 1), cands[k])).ToArray());
var formVecs = new List<BigInteger[]>(); var forms = new List<SpM>(); int dimSym = -1, dimAnti = -1; bool explorationBasis = false;
if (!skip.Contains('F'))
{
    var solDims = new Dictionary<int, int>();
    foreach (int eps in new[] { 1, -1 })
    {
        var eqs = new List<long[]>[NM];
        Parallel.For(0, NM, PO, a => { var dk = cands.Select(g => { var x = g * sig[a]; return SpM.Lin(((Q)1, x), ((Q)(-eps), x.T())); }).ToArray(); eqs[a] = Equations(dk); });
        var ns = Tl.NullSpace(eqs.SelectMany(e => e), 10, out int rank); solDims[eps] = ns.Count;
        if (eps == -1)
        {
            // the basis used by the exploration, if it spans the same space
            var xb = new[] { new long[] { 1, 1, 0, 0, 0, 0, 0, 0, 0, 0 }, new long[] { 12, 0, 12, 144, 1, 0, 0, 0, 0, 0 }, new long[] { 0, 0, 0, 0, 0, -1, 1, 0, 0, 0 }, new long[] { 0, 0, 0, 0, 0, 12, 0, 12, 144, 1 } };
            bool inSpace = xb.All(v => eqs.SelectMany(e => e).All(r => Enumerable.Range(0, 10).Sum(k => r[k] * v[k]) == 0));
            explorationBasis = inSpace && ns.Count == 4; formVecs = explorationBasis ? xb.Select(v => v.Select(t => (BigInteger)t).ToArray()).ToList() : ns;
        }
    }
    dimSym = solDims[1]; dimAnti = solDims[-1]; forms = formVecs.Select(Form).ToList();
    string FormStr(BigInteger[] x) => string.Join(" + ", Enumerable.Range(0, 10).Where(k => !x[k].IsZero).Select(k => $"{x[k]} [{candNames[k]}]"));
    rep.Check("C6b-no-form-makes-G-sigma-symmetric-a-four-dimensional-family-makes-it-antisymmetric", dimSym == 0 && dimAnti == 4,
        $"in the ten-dimensional family: forms with G sigma(theta^a) symmetric for all 14 a: dimension {dimSym}; antisymmetric for all a: dimension {dimAnti} (ALL entry equations of the 14 conditions were used, by exact elimination). Basis used{(explorationBasis ? " (that of the exploration; it solves all equations)" : " (own basis; the exploration's four vectors do NOT solve the equations here)")}: {string.Join(" | ", formVecs.Select(FormStr))}");
    // shift and symmetry types
    var lines = new string[forms.Count * 2]; var okShift = new bool[forms.Count * 2]; var flipped = new bool[forms.Count * 2];
    Parallel.For(0, forms.Count * 2, PO, t =>
    {
        var G = forms[t / 2]; var ray = t % 2 == 0 ? rayS : rayT; var ga = G * ray.ANu; var gi = G * ray.AI; var gk = G * ray.K0;
        int sa = ga.SymType(), sb = (G * ray.B).SymType(), sk = SpM.Lin(((Q)1, gk), ((Q)(-2), ga), ((Q)1, gi)).SymType(), sk0 = gk.SymType();
        // uniqueness: G A_nu and G A_I are not proportional
        bool indep = true; int ii = Array.FindIndex(ga.C, r => r.Length > 0);
        if (ii < 0) indep = false; else { int cc = ga.C[ii][0]; long va = ga.V[ii][0]; int px = Array.IndexOf(gi.C[ii], cc); long vi = px < 0 ? 0 : gi.V[ii][px]; indep = !SpM.Lin((new Q(vi, gi.Den), ga), (new Q(-va, ga.Den), gi)).IsZero; }
        // negative control: with the opposite sign of C_K, is the wrong-symmetry part of G(C - C_K) still a combination of G A_nu and G A_I?
        var gkm = G * SpM.Lin(((Q)1, ray.Conn), ((Q)(-1), ray.CK)); var wm = SpM.Lin(((Q)1, gkm), ((Q)(-1), gkm.T()));
        var asInt = new[] { wm, ga, gi }.Select(x => new SpM(x.C, x.V, 1)).ToArray();
        bool flippedSolvable = wm.IsZero || Tl.NullSpace(Equations(asInt).Select(r => r.Take(3).ToArray()), 3, out _).Any(v => !v[0].IsZero);
        flipped[t] = flippedSolvable;
        okShift[t] = sa == -1 && sb == -1 && sk == 1 && indep;
        lines[t] = $"form {t / 2}, side {(ray.R == 3 ? "S" : "T")}: (G A_nu)^T = {sa} G A_nu, (G B)^T = {sb} G B, G(C + C_K) has type {sk0}, G(C + C_K - 2 A_nu + A_I) has type {sk}; G A_nu, G A_I independent: {indep}";
    });
    var gsym = forms.Select(g => g.SymType()).ToArray();
    rep.Check("C6c-unitary-shift-s-plus-two-sigma-minus-one", okShift.All(v => v),
        $"for each of the four forms and both rays, G (C + C_K - 2 A_nu + A_I) is exactly symmetric while G A_nu, G A_I, G B are antisymmetric; since a symmetric combination a G A_nu + b G A_I must vanish and the two are independent, the shift is unique: s~ = s + 2, sig~ = sig - 1 (al_nu = 4, al_I = -2). Symmetry types of the forms themselves (1 symmetric, -1 antisymmetric, 0 neither): [{string.Join(", ", gsym)}]. Control for the sign of C_K (the item the exploration was least sure of before running): with C - C_K in place of C + C_K the wrong-symmetry part is again a combination of G A_nu and G A_I in [{string.Join(", ", flipped)}] of the eight (form, ray) cases. Where this is True a shift exists for EITHER sign: the symmetry of the pencil does NOT test the sign or the normalisation of C_K. They rest on the derivation of the transverse-derivative replacement, on its exact test in the vector representation (C1) and on the tie between the spinor and vector representations (A4). [recorded, not asserted] {string.Join(" | ", lines)}");
    // symmetry of G M_T inside the family
    var mnames = mOps.Keys.ToArray(); var dimsS = new int[mnames.Length]; var dimsA = new int[mnames.Length];
    Parallel.For(0, mnames.Length, PO, t =>
    {
        var gm = forms.Select(g => g * mOps[mnames[t]]).ToArray();
        foreach (int want in new[] { 1, -1 }) { var dk = gm.Select(x => SpM.Lin(((Q)1, x), ((Q)(-want), x.T()))).ToArray(); int nul = Tl.NullSpace(Equations(dk).Select(r => r.Take(forms.Count).ToArray()), forms.Count, out _).Count; if (want == 1) dimsS[t] = nul; else dimsA[t] = nul; }
    });
    bool expect = Enumerable.Range(0, mnames.Length).All(t => mnames[t] == "Mp-" ? dimsS[t] == 1 && dimsA[t] == 1 : dimsS[t] == 0 && dimsA[t] == 0);
    rep.Check("C6d-no-form-of-the-family-makes-the-chiral-zeroth-order-term-symmetric", expect,
        $"dimension of the subspace of the four-dimensional family on which G M_T is symmetric (what a pencil of Hermitian type needs) / antisymmetric: {string.Join("; ", mnames.Select((n, t) => $"{n}: {dimsS[t]} / {dimsA[t]}"))} (Mc = chiral member with chirality sign and eps_C, Mp = plain link with eps_C). For the chiral member and for the plain link with eps_C = +1 NO invariant form gives a pencil of Hermitian type; readings that need one (reality of z~, signs of the flux form on oscillatory exponents) are not applicable there.");
}

// =====================================================================================================================
// polynomials of the diagonal blocks
// =====================================================================================================================
var blockTable = new Dictionary<string, object>(); var rj = new Dictionary<int, int>();
BigInteger[] P8(int e) => ZP.Pow(new BigInteger[] { -8, 0, 1 }, e);
string FactorText(BigInteger[] R, int unit, string var, out bool allCertified, out List<(Q root, int mult)> roots, out int restDeg)
{
    // rational roots k/unit, then the squarefree part of what is left and its uniform multiplicity, then irreducibility certificates
    var rest = ZP.Primitive(R); roots = new(); allCertified = true; var parts = new List<string>();
    for (int k = -64 * unit; k <= 64 * unit; k++) { if (k == 0) continue; var q = new Q(k, unit); if (ZP.SignAt(rest, q) != 0) continue; if (roots.Any(r => r.root == q)) continue; var (m, rr) = ZP.DivideOut(rest, new[] { -q.N, q.D }); rest = rr; roots.Add((q, m)); parts.Add($"({var} - {q})^{m}"); }
    restDeg = rest.Length - 1;
    if (rest.Length > 1)
    {
        var sq = ZP.SqfPart(rest); var (e, rem) = ZP.DivideOut(rest, sq);
        if (rem.Length > 1) { parts.Add($"[remaining factor of degree {rest.Length - 1} with non-uniform multiplicities, squarefree part of degree {sq.Length - 1}]"); allCertified = false; }
        else
        {
            var fl = ZP.Factor(sq);
            foreach (var (f, cert) in fl)
            {
                int d = f.Length - 1; if (cert == null) allCertified = false;
                var (ng, ps) = ZP.RealRoots(f);
                parts.Add($"[{(cert != null ? "irreducible" : "NOT certified irreducible")} factor of degree {d}]^{e} with {ng} negative, {ps} positive, {d - ng - ps} non-real roots{(d <= 6 ? ": " + string.Join(" ", f.Select((c, i) => $"{(c.Sign >= 0 ? "+" : "")}{c}{(i == 0 ? "" : var + "^" + i)}")) : "")}{(cert != null && d > 1 ? " {certificate: " + cert + "}" : "")}");
            }
        }
    }
    return string.Join(" ", parts);
}
(int zero, int neg, int pos, int sqfDeg, int deg, int win) CensusW(BigInteger[] r, Q? lo = null, Q? hi = null)
{
    r = ZP.Trim(r); int z = 0; while (r[z].IsZero) z++; var sq = ZP.SqfPart(r.Skip(z).ToArray()); if (sq.Length <= 1) return (z, 0, 0, 0, r.Length - 1, 0);
    var st = new UPoly.Sturm(ZP.ToU(sq)); int win = 0;
    if (lo != null && hi != null) { if (ZP.SignAt(sq, lo.Value) == 0 || ZP.SignAt(sq, hi.Value) == 0) throw new InvalidOperationException("window end is a root"); win = st.Count(lo.Value, hi.Value); }
    return (z, st.CountBelow(Q.Zero), st.CountAbove(Q.Zero), sq.Length - 1, r.Length - 1, win);
}

if (!skip.Contains('P'))
{
    // ---- C/D: principal part, control exponents, turning polynomial, cone, semisimplicity
    Q prodLead = Q.One; bool princOk = true, evenOk = true, leadOk = true, tpEven = true, root132 = true, root932 = false, coneOk = true, semisimple = true, factorCert = true, ratRootsOk = true;
    var expCounts = new Dictionary<int, (int, int, int)>(); var tpCounts = new Dictionary<int, (int, int)>(); var coneRanks = new Dictionary<int, int>(); var ctrlLines = new List<string>(); var semiNotes = new List<string>();
    var allowedRoots = new HashSet<Q> { Q.F(1, 4), Q.F(9, 4), Q.F(25, 4), Q.F(49, 4), Q.F(41, 4) }; var allowedMult = new HashSet<int> { 4, 8, 16 };
    var ctrlR = new Dictionary<int, BigInteger[]>(); var ctrlSqf = new Dictionary<int, BigInteger[]>();
    foreach (var b in blocks.Values)
    {
        int n = b.Dim; var A = b.Op["A"]; var Bm = b.Op["B"]; var Kt = b.Op["Kt"]; var row = new Dictionary<string, object>();
        Tr("block start"); var qP = Tl.Poly(A, Bm, out var dP, out _); if (!ZP.Same(qP, ZP.Scale(P8(n / 2), qP[n]))) princOk = false;
        prodLead *= new Q(qP[n], BigInteger.Pow(dP, n)).Pow(b.J2 + 1);
        Tr("principal done"); var qI = Tl.Poly(A, Kt, out _, out int prI); if (qI[n].IsZero) leadOk = false; if (!ZP.IsEven(qI)) evenOk = false;
        Tr("ind poly done"); var Rz = ZP.Primitive(ZP.Half(qI)); ctrlR[b.J2] = Rz; var cen = Tl.Census(Rz); ctrlSqf[b.J2] = cen.sqf; expCounts[b.J2] = (cen.neg, cen.pos, cen.sqfDeg - cen.neg - cen.pos);
        Tr("census done"); string ft = FactorText(Rz, 4, "z", out bool cert, out var roots, out int restDeg); if (!cert) factorCert = false;
        if (roots.Any(r => !allowedRoots.Contains(r.root) || !allowedMult.Contains(r.mult))) ratRootsOk = false;
        Tr("factortext done"); var qT = Tl.Poly(Bm, Kt, out _, out int prT); if (!ZP.IsEven(qT)) tpEven = false; var Rx = ZP.Primitive(ZP.Half(qT)); var cenT = Tl.Census(Rx); tpCounts[b.J2] = (cenT.neg, cenT.pos);
        if (ZP.SignAt(Rx, Q.F(1, 32)) != 0) root132 = false; if (b.J2 == 3 && ZP.SignAt(Rx, Q.F(9, 32)) == 0) root932 = true;
        Tr("tp census done"); string ftT = FactorText(Rx, 32, "xi", out _, out var rootsT, out _);
        // cone: N = A_nu^-1 B, N^2 - 8 nilpotent of order two, exact rank
        Tr("tp factortext done"); var (ai, bi, _) = RatMat.IntPair(A, Bm); var (X, D) = Mp.ExactSolve(ai, bi); var Sm = RatMat.MulInt(X, X); for (int i = 0; i < n; i++) Sm[i, i] -= 8 * D * D;
        Tr("cone solve done"); bool nil = true; foreach (var v in RatMat.MulInt(Sm, Sm)) if (!v.IsZero) { nil = false; break; }
        Tr("cone square done"); int rkCone = Mp.RankExact(Sm); coneRanks[b.J2] = rkCone; if (!nil) coneOk = false;
        // semisimplicity of the control exponent matrix, exact
        Tr("cone rank done"); var (ai2, ki2, _) = RatMat.IntPair(A, Kt); bool semi = Tl.SemisimpleExact(ai2, ki2, cen.sqf, out string note); if (!semi) semisimple = false; semiNotes.Add($"j={b.JName}: {semi} ({note})");
        Tr("semisimple done"); ctrlLines.Add($"j={b.JName} (dim {n}): exponents: degree {n} in s~ ({prI} primes), z~ = s~^2: {ft}; distinct z~: {cen.neg} negative, {cen.pos} positive, {cen.sqfDeg - cen.neg - cen.pos} non-real | turning polynomial in xi = y^2 ({prT} primes): {ftT}; distinct real xi: {cenT.neg} negative, {cenT.pos} positive");
        row["dim"] = n; row["controlExponentFactorisationInZ"] = ft; row["controlTurningFactorisationInXi"] = ftT; row["controlExponentPolynomialSha"] = Tl.Sha(Rz); row["controlTurningPolynomialSha"] = Tl.Sha(Rx);
        row["distinctZ"] = new Dictionary<string, int> { ["negative"] = cen.neg, ["positive"] = cen.pos, ["nonReal"] = cen.sqfDeg - cen.neg - cen.pos }; row["coneRankOfNSquaredMinusEight"] = rkCone; row["controlSemisimple"] = semi;
        blockTable[b.JName] = row;
    }
    var wantLead = ((Q)144).Pow(64) / ((Q)8).Pow(960);
    rep.Check("A9-frozen-limit-principal-determinant-is-144^64-times-(P.P)^960", princOk && prodLead == wantLead,
        $"on every U_j, det(s A_nu + y B) = det(A_nu) (s^2 - 8 y^2)^(m_j/2) as an exact polynomial identity (computed at y = 1, homogeneous of degree m_j): {princOk}; product over j of det_(U_j)(A_nu)^(2j+1) = 144^64 / 8^960 exactly: {prodLead == wantLead}. With the stabiliser decomposition V = sum_j U_j (x) D_j (B2) this is det(s A_nu + y B) = 144^64 (s^2/8 - y^2)^960 = 144^64 (P.P)^960 at P = s nu + y theta^3 on side S, and by covariance (A6) det sigma(P) = 144^64 (P.P)^960 for ALL P, side T included [proved; phase673 C1 reproduced in another frame and by another method].");
    rep.Check("C2-A-nu-invertible-1920-exponents-no-algebraic-part-index-zero", leadOk && prodLead.Sign != 0,
        $"det A_nu = 144^64 / 8^960 on the values, non-zero on every U_j: the reduced system om dPsi/dom = -A_nu^-1 (...) Psi is an explicit ordinary differential system with N_j = m_j = 104, 160, 112, 40, 8 exponents on values (N = 1920 = dim, no algebraic part, no constraint and no gauge-type component, index 0). A_nu does not contain T, so this holds for all three backgrounds and every kappa.");
    rep.Check("C3-no-finite-singular-point-for-any-kappa-and-xi-constant-is-non-characteristic", leadOk && princOk,
        "[proved from C1, C2, A9] the coefficient of the radial derivative is A_nu, invertible and independent of xi and of kappa: the only singular points are xi = 0 (regular) and infinity (irregular); there is NO finite singular point, for the control, the chiral member (every kappa) and the anticommutator-type member, and in every sector (a sector adds terms without radial derivative). At the level of the partial differential operator: det sigma(d xi) = 144^64 (xi^2/2)^960 is non-zero for xi != 0, so the hypersurfaces xi = const != 0 are non-characteristic. Criterion C1 (a mass-type shell as a finite singular point) fails.");
    rep.Check("C4-at-infinity-lambda-squared-is-eight", princOk, "the principal pencil s A_nu + y B has determinant proportional to (s^2 - 8 y^2)^(m_j/2) on every block: formal solutions at infinity behave like exp(lambda y) with lambda^2 = 8 (growing and decaying on side T, oscillatory on side S), unchanged by T (order zero).");
    bool coneExp = coneRanks[1] == 8 && coneRanks[3] == 16 && coneRanks[5] == 8 && coneRanks[7] == 0 && coneRanks[9] == 0;
    rep.Check("C5-cone-pencil-is-not-semisimple", coneOk && coneExp,
        $"N = A_nu^-1 B (exact rational inverse, verified): (N^2 - 8)^2 = 0 exactly on every block: {coneOk}; exact rank of N^2 - 8 (= number of Jordan blocks of size two, both signs of lambda together; no larger block occurs): {string.Join(", ", coneRanks.Select(kv => $"j={Tl.J(kv.Key)}: {kv.Value}"))}. The two signs are exchanged by the conjugation of the square root of 2, so there are 4, 8, 4 blocks of size two per sign for j = 1/2, 3/2, 5/2 and none for j = 7/2, 9/2; dim ker(lambda A_nu + B) = 48, 72, 52, 20, 4 per sign. The formal solutions at infinity are ramified; not analysed further.");
    bool cntOk = expCounts[1] == (2, 7, 0) && expCounts[3] == (4, 10, 2) && expCounts[5] == (2, 5, 2) && expCounts[7].Item1 == 0 && expCounts[7].Item3 == 0 && expCounts[9].Item1 == 0 && expCounts[9].Item3 == 0;
    rep.Check("D1-control-exponents-even-rational-part-and-irreducible-sextics", evenOk && ratRootsOk && factorCert && cntOk,
        $"T = 0: det(s~ A_nu + K~) is even in s~ on every block: {evenOk}; rational roots only in {{1/4, 9/4, 25/4, 49/4, 41/4}} with multiplicities in {{4, 8, 16}}: {ratRootsOk}; every remaining factor certified irreducible over the rationals by degree patterns modulo primes: {factorCert}; exact Sturm counts of distinct z~ (negative / positive / non-real): {string.Join("; ", expCounts.Select(kv => $"j={Tl.J(kv.Key)}: {kv.Value.Item1}/{kv.Value.Item2}/{kv.Value.Item3}"))}. {string.Join(" || ", ctrlLines)}");
    rep.Check("D2-control-exponent-matrix-is-semisimple", semisimple, $"sqf(N^2) = 0 exactly, N = -A_nu^-1 K~, sqf = squarefree part of the exponent polynomial in z~ (N as a verified rational matrix, Horner over the integers): {string.Join("; ", semiNotes)}. (The exploration stated semisimplicity for the control without a test; here it is exact.)");
    rep.Check("D3-control-turning-values-one-over-32-in-every-block-and-nine-over-32-for-three-halves", tpEven && root132 && root932 && tpCounts.Values.All(v => v.Item1 == 0),
        $"det(y B + K~) is even in y on every block: {tpEven}; xi = 1/32 is an exact root on every block: {root132}; xi = 9/32 is an exact root for j = 3/2: {root932}; exact counts of distinct real turning values (xi < 0 / xi > 0): {string.Join("; ", tpCounts.Select(kv => $"j={Tl.J(kv.Key)}: {kv.Value.Item1}/{kv.Value.Item2}"))}. A turning value is a property of the diagonal block in the unitary normalisation (X_j(s~ = 0; xi) = 0), NOT a singular point and not a shell.");
    tables["controlBlockLines"] = ctrlLines;

    // ---- flux forms on U_j
    if (forms.Count == 4)
    {
        var fl = new List<string>(); bool neutral = true;
        foreach (int fi in new[] { 0, 1, 2, 3 })
        {
            var gAd = sS.Tm.T() * forms[fi] * sS.Tm;
            foreach (var b in blocks.Values)
            {
                var g = sS.FormOn(b, gAd); var gm = new RatMat(ToNum(g, b), 1); var fa = gm * b.Op["A"]; var fb = gm * b.Op["B"]; var fk = gm * b.Op["Kt"];
                int sg = gm.SymType(), sa = fa.SymType(), sb = fb.SymType(), sk = fk.SymType(); var ine = sa == 1 ? Mp.Inertia(fa.ToQ()) : sa == 2 ? (0, 0, b.Dim) : (-1, -1, -1);
                if ((sa != 1 && sa != 2) || ine.Item1 != ine.Item2 || (fi % 2 == 0 && (ine != (b.Dim / 2, b.Dim / 2, 0) || sb != 1 || sk != -1))) neutral = false;
                fl.Add($"form {fi}, j={b.JName}: g^T = {sg} g, (g A_nu)^T = {sa}, (g B)^T = {sb}, (g K~)^T = {sk}, inertia of the flux form g A_nu = {ine}");
            }
        }
        rep.Check("D4-flux-forms-are-exactly-neutral", neutral, $"g_j(v, v') = v^T G E_-^(2j) v' on U_j for the four basis forms of the family, flux form g_j A_nu: exact inertia (positive, negative, null) by rational congruence: {string.Join("; ", fl)}. For the two non-degenerate forms (0 and 2) the flux form is neutral, (m_j/2, m_j/2, 0); for the two degenerate ones (1 and 3) it has equal positive and negative index and a kernel, and it vanishes identically on U_(7/2) and U_(9/2) (symmetry type 2 = zero matrix). No sign-definite statement is available on any block.");
        tables["fluxForms"] = fl;
    }

    // ---- E: chiral member
    {
        bool chiOk = true, evenT = true, degOk = true, leadFrozen = true, extraOk = true, evenS = true, indepOk = true, noScale = true, closedForm = true, frozenExpAbsent = true; var lines = new List<string>(); var semiLines = new List<string>(); bool notSemi = true;
        var indep = new Dictionary<int, int>(); ulong pw = Mp.Primes[60];
        foreach (var b in blocks.Values)
        {
            int n = b.Dim; var A = b.Op["A"]; var Kt = b.Op["Kt"]; var chi = b.Op["chi"]; var one = (chi * chi);
            for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) if (one.Num[i, k] != (i == k ? one.D : 0)) chiOk = false;
            foreach (var nm in new[] { "A", "AI", "B", "K0" }) if (!RatMat.Lin(((Q)1, chi * b.Op[nm]), ((Q)1, b.Op[nm] * chi)).IsZero) chiOk = false;
            foreach (var nm in mOps.Keys.Where(k => k.StartsWith("Mc"))) if (!RatMat.Lin(((Q)1, chi * b.Op[nm]), ((Q)(-1), b.Op[nm] * chi)).IsZero) chiOk = false;
            var M = b.Op["Mc++"]; var mchi = M * chi; int rp = Mp.RankExact(RatMat.Lin(((Q)1, M), ((Q)1, mchi)).Num), rm = Mp.RankExact(RatMat.Lin(((Q)1, M), ((Q)(-1), mchi)).Num); int r = Math.Min(rp, rm); rj[b.J2] = r;
            var combos = b.J2 == 1 ? new[] { "Mc++", "Mc-+", "Mc+-", "Mc--" } : new[] { "Mc++" };
            foreach (var cmb in combos)
            {
                var Mx = b.Op[cmb]; var dc = Mp.Lm(Mp.Lm(A.D, Kt.D), Mx.D); var ai = A.Scaled(dc); var ki = Kt.Scaled(dc); var mi = Mx.Scaled(dc);
                BigInteger[,] KT(BigInteger num, BigInteger den) { var k = new BigInteger[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) k[i, j] = den * ki[i, j] + num * mi[i, j]; return k; }
                BigInteger[,] AT(BigInteger den) { var k = new BigInteger[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) k[i, j] = den * ai[i, j]; return k; }
                var q = new Dictionary<int, BigInteger[]>(); for (int t = -1; t <= r + 2; t++) q[t] = Mp.DetPoly(ai, KT(t, 1), out _);
                if (!ZP.Same(q[1], q[-1])) evenT = false;
                // interpolation in u = t^2 on t = 0..r (degree at most r in u by the rank argument), then two more points
                var us = Enumerable.Range(0, r + 1).Select(t => (Q)(t * t)).ToArray(); var coefk = new Q[r + 1][]; for (int k = 0; k <= r; k++) coefk[k] = new Q[n + 1];
                for (int i = 0; i <= n; i++) { var ip = UPoly.Interpolate(us, Enumerable.Range(0, r + 1).Select(t => new Q(q[t][i], 1)).ToArray()); for (int k = 0; k <= r; k++) coefk[k][i] = k < ip.C.Length ? ip.C[k] : Q.Zero; }
                foreach (int t in new[] { r + 1, r + 2 }) for (int i = 0; i <= n; i++) { Q v = Q.Zero; for (int k = r; k >= 0; k--) v = v * (Q)(t * t) + coefk[k][i]; if (v != new Q(q[t][i], 1)) extraOk = false; }
                var detA = new Q(q[0][n], 1); var leads = new List<string>();
                for (int k = 0; k <= r; k++)
                {
                    int dg = -1; for (int i = n; i >= 0; i--) if (!coefk[k][i].IsZero) { dg = i; break; }
                    var want = detA * new Q(Binom(r, k) * BigInteger.Pow(131616, k), 1);
                    if (dg != n - 2 * k) degOk = false; else if (coefk[k][dg] != want) leadFrozen = false;
                    for (int i = 0; i <= n; i++) if ((n - i) % 2 == 1 && !coefk[k][i].IsZero) evenS = false;
                    if (dg >= 0) leads.Add((coefk[k][dg] / detA).ToString());
                }
                // kappa-independent exponents: an explicit common factor of all computed X_j(.; t)
                var R0 = ZP.Primitive(ZP.Half(q[0])); var R1 = ZP.Primitive(ZP.Half(q[1])); var R2 = ZP.Primitive(ZP.Half(q[2])); var Gc = ZP.Gcd(R0, R1); int dgG = Gc.Length - 1;
                bool dividesAll = q.Values.All(p => Gc.Length <= 1 || ZP.DivExact(ZP.Primitive(ZP.Half(p)), Gc) != null); int bound12 = ZP.GcdDegreeBound(R1, R2, out _);
                if (!dividesAll || bound12 != dgG) indepOk = false; if (cmb == "Mc++") indep[b.J2] = 2 * dgG;
                int sc = r == 0 ? 0 : ZP.GcdDegreeBound(R1, ZP.Substitute(R2, 4, 1), out _); if (sc != 0) noScale = false;
                // the frozen value z~ = -131616 t^2 is not an exponent (t = 1, 2)
                if (r > 0 && (ZP.SignAt(R1, (Q)(-131616)) == 0 || ZP.SignAt(R2, (Q)(-4 * 131616)) == 0)) frozenExpAbsent = false;
                lines.Add($"j={b.JName} {cmb}: ranks of M_T on the two chirality halves of U_j: {rp}, {rm} (r_j = {r}); X_j(s~; t = -1) = X_j(s~; t = 1): {ZP.Same(q[1], q[-1])}; leading coefficients of X_(j,k) / det A_nu, k = 0..r: [{string.Join(", ", leads)}]; common factor of all X_j(.; t): degree {2 * dgG} in s~ (modular bound for gcd(X(.;1), X(.;2)): {2 * bound12}); gcd(X(s;1), X(2s;2)) of degree {sc}{(cmb == "Mc++" && r > 0 ? "; the kappa-independent factor in z~: " + FactorText(Gc, 4, "z", out _, out _, out _) : "")}");
                // semisimplicity at kappa = 1/4 (t = 1) and kappa = 1 (t = 1/4)
                if (cmb == "Mc++")
                    foreach (var (kname, num, den) in new[] { ("1/4", 1, 1), ("1", 1, 4) })
                    {
                        var at = AT(den); var kt = KT(num, den); var pol = den == 1 ? q[1] : Mp.DetPoly(at, kt, out _); var sq = ZP.SqfPart(ZP.Primitive(ZP.Half(pol)));
                        if (den != 1 && r > 0 && ZP.SignAt(ZP.Primitive(ZP.Half(pol)), Q.F(-131616, 16)) == 0) frozenExpAbsent = false;
                        bool nz = Tl.NonZeroModP(at, kt, sq, pw); string how = "sqf(N^2) != 0 modulo " + pw + " [proved: a non-zero residue]"; bool semi = false;
                        if (!nz) { semi = Tl.SemisimpleExact(at, kt, sq, out _); how = semi ? "sqf(N^2) = 0 exactly" : "sqf(N^2) != 0 exactly"; }
                        if (b.J2 <= 7 && semi) notSemi = false;
                        semiLines.Add($"kappa={kname}, j={b.JName}: {(semi ? "semisimple" : "NOT semisimple")} ({how})");
                    }
                // the frozen limit on this block: connection dropped, exact identity in s on three lines (y, t)
                foreach (var (y, t) in cmb == "Mc++" ? new[] { (1, 1), (2, 1), (1, 3) } : new[] { (1, 1) })
                {
                    var bi = b.Op["B"]; var d2 = Mp.Lm(Mp.Lm(A.D, bi.D), Mx.D); var a2 = A.Scaled(d2); var b2 = bi.Scaled(d2); var m2 = Mx.Scaled(d2); var kk = new BigInteger[n, n];
                    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) kk[i, j] = y * b2[i, j] + t * m2[i, j];
                    var qf = Mp.DetPoly(a2, kk, out _); BigInteger y2 = y * y, t2 = t * t;
                    var quartic = new BigInteger[] { 64 * y2 * y2 - 969984 * t2 * y2, 0, -16 * y2 + 131616 * t2, 0, 1 };
                    var want = ZP.Scale(ZP.Mul(ZP.Pow(new BigInteger[] { -8 * y2, 0, 1 }, n / 2 - 2 * r), ZP.Pow(quartic, r)), qf[n]);
                    if (!ZP.Same(qf, want)) closedForm = false;
                }
            }
        }
        bool rOk = rj[1] == 4 && rj[3] == 8 && rj[5] == 4 && rj[7] == 0 && rj[9] == 0;
        rep.Check("A10-frozen-limit-chiral-closed-form-of-phase673", closedForm && rOk,
            $"connection dropped: on every U_j, det(s A_nu + y B + t M4) = det(A_nu) (s^2 - 8 y^2)^(m_j/2 - 2 r_j) [ (s^2 - 8y^2)^2 + 16 t^2 (8226 s^2 - 60624 y^2) ]^(r_j) as exact polynomial identities in s on the lines (y, t) = (1,1), (2,1), (1,3) (chirality +, eps_C +) and at (1,1) for the other three sign choices (j = 1/2): {closedForm}; r_j = {string.Join(", ", rj.Values)} with sum (2j+1) r_j = {rj.Sum(kv => (kv.Key + 1) * kv.Value)} = 64. With P = s nu + y theta^3, P.P = s^2/8 - y^2, a = -s^2/16 - y^2, b = 3 s^2/16 this is 144^64 (P.P)^832 [(P.P)^2 + 4 t^2 (3789 a + 4005 b)]^64, the closed form of phase673 (there proved for all momenta), reproduced here in another frame. [exact on these lines]");
        rep.Check("E1-chiral-member-exact-kappa-structure", chiOk && rOk && evenT && degOk && extraOk && evenS && leadFrozen,
            $"chi = (chirality on zeta, minus chirality on nu) has square 1, anticommutes with A_nu, A_I, B, C + C_K and commutes with M_T on every U_j: {chiOk}. Then det(s~ A_nu + K~ + t M4) is even in t with degree in t^2 at most the rank of M_T on the smaller chirality half of U_j [proved: Laplace expansion in the chi-eigenbasis]; these exact ranks are r_j = {string.Join(", ", rj.Select(kv => $"j={Tl.J(kv.Key)}: {kv.Value}"))} (= number of nu components of chirality -s in each block: half of 8, 16, 8). So X_j = sum over k <= r_j of t^(2k) X_(j,k)(s~), t = m = 1/(4 kappa), recovered by exact interpolation on t = 0..r_j and confirmed at t = r_j + 1, r_j + 2: {extraOk}; even in t directly: {evenT}; deg X_(j,k) = m_j - 2k: {degOk}; every X_(j,k) even in s~: {evenS}; leading coefficient of X_(j,k) equal to det(A_nu) C(r_j, k) 131616^k: {leadFrozen}, with 131616 = 16 * 8226 and 8226 = 3 * 4005 - 3789. The top-weight part of X_j is det(A_nu) s~^(m_j - 2 r_j) (s~^2 + 131616 t^2)^(r_j), the frozen principal part: this is the ONLY place where the frozen numbers 3789 and 4005 enter the exact polynomial. X_(j,k) != 0 for k = 1..r_j, so the dependence on kappa is neither absent nor of the form 'constant plus nilpotent', and the operator is not triangular with respect to the link. {string.Join(" || ", lines)}");
        bool indExp = indep[1] == 48 && indep[3] == 48 && indep[5] == 56;
        rep.Check("E2-chiral-member-kappa-independent-exponents-and-no-exponent-scaling-like-one-over-kappa", indepOk && indExp && noScale && frozenExpAbsent,
            $"an explicit common factor (found by modular images, verified by exact division) divides X_j(.; t) for every computed t, hence every X_(j,k), hence X_j for EVERY kappa; its degree equals the modular upper bound for gcd(X_j(.;1), X_j(.;2)), so it is the full kappa-independent part: {string.Join(", ", indep.Select(kv => $"j={Tl.J(kv.Key)}: {kv.Value}"))} exponents (in s~) do not depend on kappa: {indepOk && indExp}. gcd(X_j(s~; 1), X_j(2 s~; 2)) = 1 (modular image of degree 0 proves it): no exponent scales exactly like 1/kappa: {noScale}. The frozen value z~ = -131616 t^2 = -8226/kappa^2 is not a root of the exponent polynomial at t = 1, 2, 1/4: {frozenExpAbsent}.");
        rep.Check("E3-chiral-exponent-matrix-is-not-semisimple-at-kappa-one-quarter-and-one", notSemi, $"{string.Join("; ", semiLines)}. Jordan blocks at the regular singular point xi = 0: logarithmic solutions. (Chirality +, eps_C +.)");
        tables["chiralLines"] = lines; tables["chiralSemisimplicity"] = semiLines;

        // turning values of the j = 1/2 block
        var b1 = blocks[1]; var tl = new List<string>(); bool tOk = true; var kap = new[] { (Q.F(1, 4), 4, 4), ((Q)1, 4, 4), ((Q)4, 4, 4), ((Q)16, 0, 0), ((Q)100, 0, 0) };
        {
            var A = b1.Op["A"]; var Bm = b1.Op["B"]; var Kt = b1.Op["Kt"]; var Mx = b1.Op["Mc++"];
            foreach (var (kp, wantPos, wantWin) in kap)
            {
                var t = Q.One / ((Q)4 * kp); var kk = RatMat.Lin(((Q)1, Kt), (t, Mx)); var qT = Tl.Poly(Bm, kk); bool ev = ZP.IsEven(qT); var Rx = ZP.Primitive(ZP.Half(qT)); var c = (Q)(3789 * 4) * t * t;
                var cen = CensusW(Rx, Q.F(9, 10) * c, Q.F(11, 10) * c); bool shellRoot = ZP.SignAt(Rx, c) == 0;
                if (!ev || cen.neg != 0 || cen.pos != wantPos || cen.win != wantWin || shellRoot) tOk = false;
                tl.Add($"kappa = {kp}: even in y: {ev}; degree {cen.deg} in xi, squarefree degree {cen.sqfDeg}; distinct real turning values: {cen.neg} with xi < 0, {cen.pos} with xi > 0; of these inside [0.9, 1.1] x 3789/(4 kappa^2): {cen.win}; xi = 3789/(4 kappa^2) itself is a root: {shellRoot}");
            }
        }
        rep.Check("E4-chiral-turning-values-of-the-block-one-half", tOk, $"exact Sturm counts for the turning polynomial det(y B + K~ + t M4) of the j = 1/2 block (chirality +, eps_C +): {string.Join(" | ", tl)}. So the frozen horizontal shell value 3789/(4 kappa^2) reappears only as a cluster of four turning values near it at small kappa (never exactly at it), and is gone at kappa = 16 and 100. [new: the windows are exact here; the exploration had the positions in floating point only]");
        tables["chiralTurning"] = tl;
        // the other blocks (the exploration gave these counts up for cost and reported floating-point positions only)
        {
            var jobs = new List<(int j2, Q kp, BigInteger[] rx, Q c, bool even)>();
            foreach (var b in blocks.Values.Where(b => b.J2 > 1))
                foreach (var (kp, _, _) in kap)
                { var t = Q.One / ((Q)4 * kp); var kk = RatMat.Lin(((Q)1, b.Op["Kt"]), (t, b.Op["Mc++"])); var qT = Tl.Poly(b.Op["B"], kk); jobs.Add((b.J2, kp, ZP.Primitive(ZP.Half(qT)), (Q)(3789 * 4) * t * t, ZP.IsEven(qT))); }
            var cens = new (int zero, int neg, int pos, int sqfDeg, int deg, int win)[jobs.Count];
            Parallel.For(0, jobs.Count, PO, x => cens[x] = CensusW(jobs[x].rx, Q.F(8, 10) * jobs[x].c, Q.F(12, 10) * jobs[x].c));
            var el = new List<string>(); bool eOk = true;
            for (int x = 0; x < jobs.Count; x++)
            {
                var (j2, kp, rx, c, even) = jobs[x]; bool small = kp == Q.F(1, 4) || kp == (Q)1 || kp == (Q)4; int near = !small ? 0 : j2 == 3 ? 8 : j2 == 5 ? 4 : 0;
                bool r132 = ZP.SignAt(rx, Q.F(1, 32)) == 0, shellRoot = ZP.SignAt(rx, c) == 0;
                if (!even || cens[x].neg != 0 || cens[x].pos != near + 1 || cens[x].win != near || !r132 || shellRoot) eOk = false;
                el.Add($"j={Tl.J(j2)}, kappa = {kp}: squarefree degree {cens[x].sqfDeg} of {cens[x].deg}; distinct real turning values: {cens[x].neg} with xi < 0, {cens[x].pos} with xi > 0, of these {cens[x].win} inside [0.8, 1.2] x 3789/(4 kappa^2); xi = 1/32 is a root: {r132}; xi = 3789/(4 kappa^2) is a root: {shellRoot}");
            }
            rep.Check("E5-chiral-turning-values-of-the-other-blocks", eOk, $"exact Sturm counts for the turning polynomials of the blocks j = 3/2, 5/2, 7/2, 9/2 (chirality +, eps_C +): the control value xi = 1/32 stays an exact root at every kappa; besides it there are 8 (j = 3/2) and 4 (j = 5/2) real turning values, all inside [0.8, 1.2] x 3789/(4 kappa^2), at kappa = 1/4, 1, 4, and none at kappa = 16, 100; none for j = 7/2, 9/2; never a root at the frozen value itself; none with xi < 0. {string.Join(" | ", el)}. [new: exact; the exploration had floating-point positions only for these blocks]");
            tables["chiralTurningOtherBlocks"] = el;
        }
    }

    // ---- F: plain link as the exact stand-in for the anticommutator-type member
    {
        var pl = new List<string>(); bool noReal = true, noShell = true; var plJobs = new List<(BigInteger[] rx, bool even)>();
        foreach (var (kname, num, den) in new[] { ("100", 1, 400), ("603/8", 2, 603) })
            foreach (var e in new[] { "Mp+", "Mp-" })
                foreach (var b in blocks.Values)
                {
                    int n = b.Dim; var t = Q.F(num, den); var kk = RatMat.Lin(((Q)1, b.Op["Kt"]), (t, b.Op[e])); var qI = Tl.Poly(b.Op["A"], kk); var qT = Tl.Poly(b.Op["B"], kk);
                    bool evI = ZP.IsEven(qI), evT = ZP.IsEven(qT);
                    foreach (int mu in new[] { 198, 210 })
                    {
                        var xs = (Q)(mu * mu) * t * t; var zs = (Q)8 * xs;
                        if (!evT || ZP.SignAt(ZP.Half(qT), xs) == 0) noShell = false;
                        var ev = ZP.Trim(qI.Where((_, i) => i % 2 == 0).ToArray()); var od = ZP.Trim(qI.Where((_, i) => i % 2 == 1).ToArray());
                        if (ZP.SignAt(ev, zs) == 0 && (od.Length == 0 || ZP.SignAt(od, zs) == 0)) noShell = false;
                    }
                    plJobs.Add((ZP.Primitive(ZP.Half(qT)), evT));
                    pl.Add($"kappa={kname} {e} j={b.JName}: exponent polynomial even in s~: {evI}; turning polynomial even in y: {evT}; distinct real turning values: ");
                }
        {
            var cens = new (int zero, int neg, int pos, int sqfDeg, int deg, int win)[plJobs.Count];
            Parallel.For(0, plJobs.Count, PO, x => { if (plJobs[x].even) cens[x] = CensusW(plJobs[x].rx); });
            for (int x = 0; x < plJobs.Count; x++) { if (!plJobs[x].even || cens[x].neg != 0 || cens[x].pos != 0) noReal = false; pl[x] += $"{cens[x].neg} with xi < 0, {cens[x].pos} with xi > 0 (squarefree degree {cens[x].sqfDeg} of {cens[x].deg})"; }
        }
        rep.Check("F1-plain-link-stand-in-no-real-turning-value-and-nothing-at-the-frozen-shell-values", noReal && noShell,
            $"plain link t_a gamma_a with t = (21, 15)/(4 kappa) as the exact stand-in for the anticommutator-type member, kappa = 100 and 603/8, both eps_C (Mp+ / Mp-): the turning polynomial has NO real root on ANY of the five blocks (exact Sturm counts; the exploration had this exactly for j = 1/2 only): {noReal}; on all five blocks the turning polynomial does not vanish at xi = (198 t)^2 and (210 t)^2 and the exponent polynomial does not vanish at s~^2 = 8 (198 t)^2, 8 (210 t)^2 (exact evaluation; for a polynomial that is not even, both its even and odd parts would have to vanish): {noShell}. {string.Join(" | ", pl)}");
        tables["plainLinkLines"] = pl;
    }
}
tables["blocks"] = blockTable;

// =====================================================================================================================
// plain-link shell coranks on side T, exact
// =====================================================================================================================
{
    var res = new List<string>(); var cor = new Dictionary<string, int>();
    foreach (var e in new[] { "Mp+", "Mp-" }) foreach (int mu in new[] { 198, 210 })
        {
            var x = SpM.Lin(((Q)mu, rayT.B), ((Q)1, mOps[e])); var (rank, comps, maxRows) = Tl.RankByComponents(x); cor[$"{e}{mu}"] = NV - rank;
            res.Add($"{e}, P = ({mu} m) theta^0: {comps} components of at most {maxRows} rows, exact rank {rank}, corank {NV - rank}");
        }
    rep.Check("A11-frozen-limit-plain-link-shell-coranks-192-and-512", cor["Mp+198"] == 192 && cor["Mp+210"] == 512,
        $"side T, connection dropped: sigma(P) + m M at P = (mu m) theta^0, i.e. the integer matrix mu B + M4, decomposed into the connected components of its zero pattern and reduced exactly over the rationals: {string.Join("; ", res)}. eps_C = +1: coranks 192 at mu = 198 and 512 at mu = 210 (phase673: shell multiplicities 3 x 64 and 7 x 64, the cofactor adds 64 at this single-class momentum). [exact; the exploration had these modulo one prime] The eps_C = -1 values are recorded, not asserted.");
    tables["plainLinkShellCoranks"] = res;
}

// =====================================================================================================================
// modular cross-checks: one full determinant on side S, side T against the side-S block polynomials
// =====================================================================================================================
if (!skip.Contains('M'))
{
    ulong p = Mp.PSqrtMinusOne; ulong im = Mp.Pow(2, (p - 1) / 4, p); bool imOk = im * im % p == p - 1; var ml = new List<string>(); bool allOk = imOk;
    var pts = new[] { (side: "S", s: 2, om: 3, sg: 7, m: "Mc++", mv: Q.F(1, 8)), (side: "T", s: 3, om: 5, sg: 0, m: "", mv: Q.Zero), (side: "T", s: 11, om: 7, sg: 2, m: "Mc++", mv: Q.F(1, 8)), (side: "T", s: 4, om: 9, sg: 1, m: "Mc--", mv: Q.F(3, 4)), (side: "T", s: 6, om: 5, sg: 0, m: "Mp+", mv: Q.F(1, 400)) };
    foreach (var pt in pts)
    {
        var ray = pt.side == "S" ? rayS : rayT; var d = new ulong[(long)NV * NV];
        Tl.AddMod(d, ray.ANu, pt.s, p); Tl.AddMod(d, ray.AI, pt.sg, p); Tl.AddMod(d, ray.K0, 1, p); Tl.AddMod(d, ray.B, pt.om, p, pt.side == "T" ? im : 1UL); if (pt.m.Length > 0) Tl.AddMod(d, mOps[pt.m], pt.mv, p);
        ulong dv = Mp.DetBig(d, NV, p); var prods = new List<ulong>();
        foreach (int ys in new[] { 1, -1 })
        {
            ulong prod = 1;
            foreach (var b in blocks.Values)
            {
                var terms = new List<(Q, string, ulong)> { (pt.s, "A", 1UL), (pt.sg, "AI", 1UL), (1, "K0", 1UL), (ys * pt.om, "B", 1UL) }; if (pt.m.Length > 0) terms.Add((pt.mv, pt.m, 1UL));
                prod = prod * Mp.Pow(Tl.BlockDetMod(b, terms.ToArray(), p), (ulong)(b.J2 + 1), p) % p;
            }
            prods.Add(prod);
        }
        bool ok = dv != 0 && dv == prods[0] && dv == prods[1]; if (!ok) allOk = false;
        ml.Add($"side {pt.side}, (s, om, sig) = ({pt.s}, {pt.om}, {pt.sg}), M = {(pt.m.Length > 0 ? pt.m + " x " + pt.mv : "none")}: det on the 1920 values == product over j of X_j(s, y = +om)^(2j+1): {dv == prods[0]}; with y = -om: {dv == prods[1]}; non-zero: {dv != 0}");
    }
    rep.Check("X1-modular-full-determinants-against-the-block-polynomials", allOk,
        $"[MODULAR, one prime p = {p}, which contains a square root of -1: {imOk}] the determinant of the full operator on the 1920 values equals the product of the side-S block determinants with powers 2j+1: on side S at a rational point (a check of the decomposition), and on side T with the coefficient i om of B against the side-S blocks at the REAL coefficient y = om (one polynomial X_j(s, y) with y^2 = xi serves both sides, and it is even in y): {string.Join(" | ", ml)}. This is the only evidence here that the side-T operator on values has the same block polynomials; it is modular and labelled as such.");
    tables["modularLines"] = ml;
}

// =====================================================================================================================
// statements, verdict, output
// =====================================================================================================================
var floatNotePath = Path.Combine(studyDir, "exploration_float_side_notes.json");
tables["floatSideNoteFromExploration"] = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(floatNotePath));
Statements.Fill(tables);
rep.Check("H1-exploration-failures-and-least-sure-items-recorded", ((string[])tables["failuresOfTheExploration"]).Length == 7 && ((string[])tables["leastSureItemsOfTheExploration"]).Length == 4,
    "the seven failures of the exploration x675 (from its failures_log.txt and report) and its four least-sure items are recorded in the tables 'failuresOfTheExploration' and 'leastSureItemsOfTheExploration' and in STUDY.md; the port's own failures and redefinitions are in 'failuresOfThePort'.");
int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
rep.Check("G1-verdict-no-exact-shell-structure-frozen-ratio-does-not-survive", passed == total && full,
    full ? (string)tables["verdict"] : "partial diagnostic run: the verdict is recorded only by a full run");
passed = rep.Checks.Count(c => (bool)c["passed"]); total = rep.Checks.Count;
string status = !full ? "partial-diagnostic-run-not-recorded" : passed == total
    ? "fermion-operator-exact-reduction-audit-complete-no-exact-shell-structure-frozen-ratio-does-not-survive"
    : "review-required-check-failures";
var summaryKeys = new[] { "verdict", "supersedes", "labels", "disagreementsWithTheExploration", "upgrades", "stillModularOrFloat", "notPorted", "outOfReach", "failuresOfTheExploration", "failuresOfThePort", "leastSureItemsOfTheExploration", "inputFiles", "method" };
Dictionary<string, object> Doc(Dictionary<string, object> t) => new()
{
    ["phaseId"] = "phase674-fermion-operator-exact-reduction-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = t,
    ["scope"] = "OUR exact reduction of one reading of the fermionic operator of the April 2021 draft on one fixed homogeneous background (total space of Lorentzian metrics over flat four-space, tautological metric, fibre parameter 1/2, signature (7,7)); pure mathematics of the stated setting; statements about exponents are statements about the operator on values (a diagonal block), not about the spectrum of a closed sector; no measured value, no unit, no comparison with observation, nothing validated as a property of any observed particle",
};
if (full)
{
    string outDir = Path.Combine(studyDir, "output"); Directory.CreateDirectory(outDir); var jo = new JsonSerializerOptions { WriteIndented = true };
    File.WriteAllText(Path.Combine(outDir, "fermion_operator_exact_reduction_audit.json"), JsonSerializer.Serialize(Doc(tables), jo));
    File.WriteAllText(Path.Combine(outDir, "fermion_operator_exact_reduction_audit_summary.json"), JsonSerializer.Serialize(Doc(tables.Where(kv => summaryKeys.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value)), jo));
}
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB; worker threads at most {Report.Threads}");
return 0;

static BigInteger Binom(int n, int k) { BigInteger r = 1; for (int i = 1; i <= k; i++) r = r * (n - k + i) / i; return r; }
static BigInteger[,] ToNum(Q[,] g, Block b)
{
    // one positive denominator for the whole form: L^2 (L = least multiple of the scale factors of the kernel vectors)
    int n = b.Dim; var r = new BigInteger[n, n]; var l2 = b.L * b.L;
    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { var v = g[i, j] * new Q(l2, 1); if (!v.D.IsOne) throw new InvalidOperationException("form denominator"); r[i, j] = v.N; }
    return r;
}
