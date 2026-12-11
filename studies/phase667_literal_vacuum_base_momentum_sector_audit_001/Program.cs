using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P665;
using P666;
using P667;

// Phase667: base-momentum sector of the fluctuation operator around the literal vacuum T0 = x0 Gamma_a e^a at the
// Einstein point lambda = 1/5 (ray-gauge reduction on the stabiliser-invariant sector).
// Exact arithmetic only in every verdict. No measured value, no unit, no comparison with observation anywhere.
ThreadPool.SetMinThreads(Report.Threads, Report.Threads); ThreadPool.SetMaxThreads(Report.Threads, Report.Threads);
if (OperatingSystem.IsLinux()) { try { Process.GetCurrentProcess().ProcessorAffinity = (IntPtr)0xF; } catch (Exception) { } }
var rep = new Report();
string studyDir = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar)))))!;
if (!File.Exists(Path.Combine(studyDir, "Phase667LiteralVacuumBaseMomentumSectorAudit.csproj"))) studyDir = Path.Combine(Directory.GetCurrentDirectory(), "studies", "phase667_literal_vacuum_base_momentum_sector_audit_001");
string outDir = Path.Combine(studyDir, "output"); Directory.CreateDirectory(outDir);
bool searchMode = args.Contains("search");
static T[] RunJobs<T>(IReadOnlyList<Func<T>> jobs) { var r = new T[jobs.Count]; Parallel.For(0, jobs.Count, Report.PO, i => r[i] = jobs[i]()); return r; }
static string J<T>(IEnumerable<T> xs) => string.Join(",", xs);
void Log(string s) => Console.WriteLine($"  .. {s} ({rep.Clock.Elapsed.TotalSeconds:F1}s)");
string[] secNames = Build.SecNames;

// ================================================================ A1: geometry
var geoT = new Geo("T", new[] { -1, -1, -1, 1 }); var geoS = new Geo("S", new[] { 1, -1, -1, -1 });
var half = Q.F(1, 2);
{
    bool ok = true; var det = new List<string>();
    foreach (var g in new[] { geoT, geoS })
    {
        int posG = g.G.Count(x => x > 0), negG = g.G.Count(x => x < 0); var ein = g.EinsteinConstant();
        bool lamS = Enumerable.Range(4, 10).All(a => Lin.IsZero(g.Lam[a]));
        bool gok = g.BasisOk && g.GramDiagonal && posG == 8 && negG == 6 && g.TorsionFree() && g.MetricCompatible() && ein != null && ein.Value == Q.F(-5, 4) && lamS && g.NormInv(g.Nu, g.Nu) == half;
        ok &= gok;
        det.Add($"side {g.Side}: eta ({J(g.Eta)}), Gram ({J(g.G)}), signature ({posG},{negG}), torsion-free and metric: {g.TorsionFree() && g.MetricCompatible()}, Ric = ({ein}) g, Lambda(S) = 0 for the ten fibre directions: {lamS}, g^-1(nu,nu) = {g.NormInv(g.Nu, g.Nu)}, g^-1(nu,tr) = {g.NormInv(g.Nu, g.Tr)}, g^-1(tr,tr) = {g.NormInv(g.Tr, g.Tr)}");
    }
    rep.Check("A1-two-geometries-einstein-point", ok, "own geometry class for a general diagonal eta, scaled integer frame (S, D halved, I times 5/4); ray axis 3; nu = d log omega (nu(S) = S^3_3), tr = d log|det A|. " + string.Join(" | ", det) + ". Since g^-1(nu,nu) = 1/2 > 0 for both signs of xi and xi = eta^33 omega^2, |d xi|^2 = 2 xi^2: the level set xi = 0 is a null hypersurface of the fibre metric [inferred from the computed norm].");
    // cross-check against phase666's adapted frame (eta = (+,-,-,-), only I rescaled)
    var g666 = new Curved.Geom(); var sc666 = Enumerable.Range(0, 14).Select(a => a == 13 ? Q.F(5, 4) : Q.One).ToArray();
    var mine = new Geo("S", new[] { 1, -1, -1, -1 }, sc666);
    bool same = mine.G.SequenceEqual(g666.G);
    for (int a = 0; a < 14 && same; a++) for (int c = 0; c < 14; c++) for (int b = 0; b < 14; b++) if (mine.Lam[a][c, b] != g666.Lam[a][c, b]) same = false;
    for (int k = 0; k < 6 && same; k++) for (int c = 0; c < 14; c++) for (int b = 0; b < 14; b++) if (mine.K[k][c, b] != g666.K[k][c, b]) same = false;
    for (int a = 0; a < 14 && same; a++) for (int b = 0; b < 14 && same; b++) { var r = mine.Rmat(a, b); for (int c = 0; c < 14; c++) for (int d = 0; d < 14; d++) if (r[c, d] != g666.R[a, b][c, d]) same = false; }
    rep.Check("A1b-geometry-equals-phase666-frame-on-its-eta", same, $"on eta = (+,-,-,-) with phase666's scaling the Gram ({J(mine.G)}), all 14 Nomizu maps, the 6 isotropy maps and all 196 curvature operators of this phase's geometry class coincide entry by entry with phase666's linked Curved.Geom (which wraps phase665's Hom): {same}");
}

// ================================================================ builds
var invT = new StabInv(geoT); Log("invariants T"); var invS = new StabInv(geoS); Log("invariants S");
var builds = new Dictionary<(string side, int eps), Build>(); var calcs = new Dictionary<(string side, int eps), Calc>();
foreach (var (geo, inv) in new[] { (geoT, invT), (geoS, invS) })
    foreach (int eps in new[] { -1, 1 })
    {
        var cl = new Cl(geo.G, eps); cl.Prebuild(Report.Threads, Enumerable.Range(0, 14).ToArray());
        var calc = new Calc(geo, cl); calcs[(geo.Side, eps)] = calc; builds[(geo.Side, eps)] = new Build(geo, cl, inv, calc);
        Log($"forms {geo.Side} eps {eps}");
    }
var allKeys = new[] { ("T", -1), ("T", 1), ("S", -1), ("S", 1) };
Build BT = builds[("T", -1)], BTp = builds[("T", 1)], BS = builds[("S", -1)], BSp = builds[("S", 1)];
string KeyStr((string side, int eps) k) => $"{k.side} eps={(k.eps > 0 ? "+1" : "-1")}";

// ================================================================ A3: invariants
{
    var chr = StabInv.CharacterCount(); bool ok = true; var det = new List<string>();
    foreach (var inv in new[] { invT, invS })
    {
        bool o = inv.T.Count == 3904 && inv.UpperBound == 3904 && inv.Failures == 0 && inv.ByDegree.SequenceEqual(chr) && inv.C13.Count == 216 && inv.C13Failures == 0;
        ok &= o;
        det.Add($"side {inv.Geo.Side}: candidate subspace (indices 0,1,2 of equal parity) {inv.CandidateDim} in {inv.BlockCount} blocks (largest {inv.LargestBlock}); kernel of rho(K_01), rho(K_12) mod p: {inv.UpperBound}; rationally reconstructed and verified exactly under K_01, K_02, K_12: {inv.T.Count}; failures {inv.Failures}; by Clifford degree ({J(inv.ByDegree)}); max |entry| {inv.MaxEntry}; inside it the invariants of the whole isotropy algebra (kernel of rho(K_03), verified under all six generators): {inv.C13.Count} (upper bound {inv.C13UpperBound})");
    }
    rep.Check("A3-stabiliser-invariants-3904-both-sides", ok && chr.Sum() == 3904, $"character count (multiplicity of weight 0 minus weight 1 of the complexified so(3) in m* (x) Lambda^k m): ({J(chr)}), total {chr.Sum()}. " + string.Join(" | ", det) + ". The explicit bases are verified vector by vector (lower bound); the character count is the exact dimension, so nothing is missing [proved].");
    rep.Table("invariantsByDegree", chr, true);
}

// ================================================================ A2, A4, A5, A6, F: whole-space validations (one job per geometry and sign)
var valJobs = allKeys.Select(k => (Func<Dictionary<string, object>>)(() =>
{
    var calc = calcs[k]; var b = builds[k]; var geo = calc.Geo; var res = new Dictionary<string, object>(); const int NMc = Cl.NM;
    // T0 controls
    var t0 = new PF(); for (int a = 0; a < 14; a++) t0.Add(0, a * NMc + (1 << a), Q.F(1, geo.G[a]));
    bool t0ok = calc.TildeN(t0, false).Same(calc.Lower(t0).Scale(624)) && calc.TildeN(t0, true).Same(calc.Lower(t0).Scale(624));
    for (int q = 0; q < 6; q++) t0ok &= calc.RhoV(geo.K[q], t0).IsZero;
    for (int m = 0; m < 4; m++) t0ok &= calc.RhoV(geo.Lam[m], t0).IsZero;
    res["t0"] = t0ok;
    var rows = new List<string>(); bool allAB = true, allC = true, wrongAllFail = true;
    foreach (var (name, e0) in calc.TestFields())
    {
        bool eq = calc.EquivariantC(e0); var t = calc.DB(e0); var lhs = calc.SigmaNabla(t); var rhs = calc.E3ACurv(e0); bool okB = lhs.Same(rhs) && !lhs.IsZero;
        allAB &= eq && okB;
        var ray = t.RestrictRay(); bool inv = new[] { 0, 1, 3 }.All(q => calc.RhoV(geo.K[q], ray).IsZero);
        var gen = lhs.RestrictRay();
        bool okHalf = calc.RayOperator(ray, Q.One).Same(gen);
        bool[] wrong = { calc.RayOperator(ray, -Q.One).Same(gen), calc.RayOperator(ray, Q.Zero).Same(gen), calc.RayOperator(ray, 2).Same(gen) };
        allC &= inv && okHalf; wrongAllFail &= wrong.All(x => !x);
        rows.Add($"{name}: equivariant {eq}; d_B eps0 has {t.TermCount} coefficients; sigma.nabla(d_B eps0) = E3A(rho(R) eps0): {okB} ({lhs.TermCount} coefficients); ray value stabiliser-invariant {inv}; ray-gauge operator reproduces it with the derived isotropy coefficient: {okHalf}; with that coefficient times -1, 0, 2: {J(wrong)}");
    }
    res["ab"] = allAB; res["c"] = allC; res["wrongFail"] = wrongAllFail; res["rows"] = rows;
    res["isotropy"] = string.Join("; ", calc.IsotropyTerms().Select(t => $"({t.coef}) sigma(theta^{geo.Names[t.axis]}) rho({geo.Names[14 + t.k]})"));
    res["invViol"] = new[] { Whole.RayOperatorInvarianceViolations(b, calc, Q.One), Whole.RayOperatorInvarianceViolations(b, calc, Q.Zero) };
    var vrows = new List<string>(); bool vAll = true; int discriminating = 0;
    foreach (var (name, psi) in calc.VTestFields())
    {
        bool eq = calc.EquivariantV(psi); var gen = calc.SigmaNabla(psi).RestrictRay(); var ray = psi.RestrictRay();
        bool okOne = calc.RayOperator(ray, Q.One).Same(gen);
        bool[] wrong = { calc.RayOperator(ray, -Q.One).Same(gen), calc.RayOperator(ray, Q.Zero).Same(gen), calc.RayOperator(ray, 2).Same(gen) };
        vAll &= eq && okOne; if (wrong.All(x => !x)) discriminating++;
        vrows.Add($"{name}: equivariant {eq}, {psi.TermCount} coefficients, general operator on the ray has {gen.TermCount} coefficients, ray-gauge operator reproduces it: {okOne}; with the coefficient times -1, 0, 2: {J(wrong)}");
    }
    res["vAll"] = vAll; res["vRows"] = vrows; res["vDisc"] = discriminating;
    res["diffeo"] = Whole.LiftedField(calc);
    return res;
})).ToArray();
var val = RunJobs(valJobs); Log("validations");
{
    bool t0 = val.All(v => (bool)v["t0"]), ab = val.All(v => (bool)v["ab"]), c = val.All(v => (bool)v["c"]), wf = val.All(v => (bool)v["wrongFail"]);
    rep.Check("A2-background-controls", t0, $"in the scaled frame, both sides and both signs: N T0 = 624 T0, N' T0 = 624 T0, rho(K) T0 = 0 for the six isotropy generators, rho(Lambda(e_m)) T0 = 0 (T0 parallel): {t0}");
    rep.Check("A4-dB-squared-equals-curvature-on-momentum-dependent-fields", ab, "modes exp(ik.b) Psi(kA): e_m -> i p_m, S -> (pS).d/dp, nabla_m = i p_m + rho(Lambda_m), nabla_S = (pS).d/dp. Exact polynomial identity in p on the whole 229376-component space (sparse; the test fields have few hundred non-zero coefficients), for the four equivariant Clifford-valued test fields, both sides, both signs. " + string.Join(" || ", allKeys.Select((k, i) => KeyStr(k) + ": " + string.Join(" | ", ((List<string>)val[i]["rows"]).Select(r => r.Split("; ray value")[0])))));
    rep.Check("A5-ray-gauge-operator-and-isotropy-term", c && wf, $"on the ray p = omega theta^3 the transverse derivatives follow from equivariance, giving C_K = {val[0]["isotropy"]} (side T; side S: {val[2]["isotropy"]}); the general operator restricted to the ray equals A_nu omega d/domega + i omega B + C + C_K on the ray function for all four test fields, both sides, both signs: {c}; it fails for the coefficient multiplied by -1, 0 or 2 in every case: {wf}. Limitation: the test functions are images d_B eps0 of four fields only.");
    var iv = val.Select(v => (int[])v["invViol"]).ToArray();
    bool spanAlone = allKeys.All(k => builds[k].IsotropyAloneInSpan); bool vAllOk = val.All(v => (bool)v["vAll"]); int minDisc = val.Min(v => (int)v["vDisc"]);
    rep.Check("A6-own-additional-tests-of-the-ray-gauge-operator", vAllOk && minDisc >= 1 && iv.All(x => x[0] == 0),
        "OWN checks, not in the exploration. (i) Four V-valued equivariant polynomial fields that are NOT of the form d_B eps0: the general operator sum_A sigma(theta^A) nabla_A restricted to the ray equals the ray-gauge operator with the derived isotropy term, both sides, both signs: " + vAllOk + $"; in every case at least {minDisc} of the four fields reject the coefficient times -1, 0 and 2. Side T, eps = -1: " + string.Join(" | ", (List<string>)val[0]["vRows"]) + ". (ii) Recorded negative findings about two whole-sector conditions I expected to fix the coefficient: for every one of the 3904 invariant basis vectors the covector (C + C_K) T_j is stabiliser-invariant, but so is C T_j alone (violations with / without C_K: " + string.Join(" ; ", allKeys.Select((k, i) => $"{KeyStr(k)}: {iv[i][0]} / {iv[i][1]}")) + $"); and the antisymmetric part of C_K alone is itself a combination of A_nu and A_I ({spanAlone}), so the symmetry identity of check C7 holds for any multiple of C_K with a different shift. Neither condition discriminates; the coefficient rests on the derivation from equivariance and on the eight test fields.");
}

// ================================================================ B: sectors
{
    int[] dims = { 944, 1036, 1008, 916 }; bool ok = true; var det = new List<string>();
    foreach (var k in allKeys)
    {
        var b = builds[k]; bool o = b.Secs.Select(s => s.N).SequenceEqual(dims) && b.CrossSector.Values.All(x => x == 0) && b.ParityViolations.Values.All(x => x == 0) && b.T3Violations.Values.All(x => x == 0) && b.Symmetries && b.ShiftsExact;
        ok &= o;
        det.Add($"{KeyStr(k)}: dims ({J(b.Secs.Select(s => s.N))}); entries coupling different sectors {b.CrossSector.Values.Sum()}; entries violating the Clifford-parity grading (G, N, N' even; A_nu, A_I, B, C, C_K odd) {b.ParityViolations.Values.Sum()}; entries violating the index-3 grading (only B flips it) {b.T3Violations.Values.Sum()}; G, N, H symmetric and A_nu, A_I, B antisymmetric: {b.Symmetries}");
    }
    rep.Check("B1-four-closed-sectors-944-1036-1008-916", ok, "sectors = (Clifford part k: degrees 1,2 mod 4 / p: degrees 0,3 mod 4) x (class b = common parity of the indices 0,1,2); each contains both parities of the index 3. " + string.Join(" | ", det));
    rep.Table("sectorTable", BT.Secs.Select(s => new Dictionary<string, object> { ["sector"] = secNames[s.S], ["dimension"] = s.N, ["cliffordEven"] = s.E.Length, ["cliffordOdd"] = s.O.Length, ["index3Even"] = s.T3.Count(x => x == 0), ["index3Odd"] = s.T3.Count(x => x == 1), ["byDegree"] = Enumerable.Range(0, 15).Select(d => s.Deg.Count(x => x == d)).ToArray() }).ToList(), true);
    // degree chain
    SortedSet<(int, int)> Edges(Sec s) { var e = new SortedSet<(int, int)>(); for (int i = 0; i < s.N; i++) for (int j = 0; j < s.N; j++) if (s.Deg[i] < s.Deg[j] && (s.An[i, j] != 0 || s.AIn[i, j] != 0 || s.Bn[i, j] != 0 || s.Cn[i, j] != 0 || s.CKn[i, j] != 0)) e.Add((s.Deg[i], s.Deg[j])); return e; }
    var e0 = Edges(BT.Secs[0]); var want = new SortedSet<(int, int)> { (1, 2), (2, 5), (5, 6), (6, 9), (9, 10), (10, 13) };
    bool chainOk = true; var chains = allKeys.SelectMany(k => builds[k].Secs.Select(s => $"{s.Name}: {string.Join(" ", Edges(s).Select(x => $"{x.Item1}-{x.Item2}"))}")).ToList();
    foreach (var k in allKeys) chainOk &= Edges(builds[k].Secs[0]).SetEquals(want);
    int dim14 = BT.Secs[0].Deg.Count(d => d == 14);
    rep.Check("B2-clifford-degree-one-is-not-closed", chainOk && dim14 == 3, $"degrees coupled by the first-order part (A_nu, A_I, B, C, C_K) in sector (k,0): {string.Join(" ", e0.Select(x => $"{x.Item1}-{x.Item2}"))}, a single path; G, N, N' preserve the degree. Hence the degree-one space (which contains the components h_ab theta^a Gamma^b) is NOT closed; the smallest closed sum of degree components containing it is the chain 1-2-5-6-9-10-13 (dimension {BT.Secs[0].N - dim14}), on both sides and for both signs. DISAGREEMENT WITH THE EXPLORATION'S STATED CHAIN: it lists 1-2-5-6-9-10-13-14, but no entry of the first-order part couples degree 13 to degree 14 (the top-degree element anticommutes with every odd element in even dimension, so E3A annihilates the degree-14 components): the {dim14} degree-14 invariants form a separate closed block on which the operator is purely algebraic, x0 (H - c). The sector (k,0) of dimension 944 is closed but is the sum of these two closed pieces; no number of the exploration depends on this. Other sectors: " + string.Join(" | ", chains.Where(c => c.StartsWith("T eps=-1") && !c.Contains("(k,0)"))));
    // degree-one invariants
    var d1 = Enumerable.Range(0, invT.T.Count).Where(i => invT.T[i].Deg == 1).ToArray(); var kinds = new List<string>(); int baseBase = 0; bool diag = true;
    foreach (int i in d1)
    {
        var v = invT.T[i]; int fa = v.Idx[0] / Cl.NM; int ca = BitOperations.TrailingZeroCount(v.Idx[0] % Cl.NM);
        bool bb = v.Idx.All(ix => ix / Cl.NM < 4 && BitOperations.TrailingZeroCount(ix % Cl.NM) < 4);
        if (bb) { baseBase++; if (!v.Idx.All(ix => ix / Cl.NM == BitOperations.TrailingZeroCount(ix % Cl.NM))) diag = false; }
        kinds.Add($"{(Geo.Piece[fa])}x{Geo.Piece[ca]}{(bb ? "*" : "")}");
    }
    rep.Check("B3-only-two-scalar-parts-of-the-symmetric-degree-one-field", d1.Length == 14 && baseBase == 2 && diag && d1.All(i => invT.Sector[i] == 0),
        $"the stabiliser-invariant sector contains 14 degree-one vectors, all in sector (k,0); exactly {baseBase} of them have both the form index and the Clifford index on the base (marked * in the list of isotypic pieces (form piece x Clifford piece): {J(kinds)}), and both are diagonal: theta^3 (x) Gamma_3 and sum_(i<3) theta^i (x) Gamma_i up to frame weights, i.e. h = a (eta restricted to the transverse directions) + b (p (x) p). THE HELICITY-TWO (TRANSVERSE-TRACELESS) PARTS OF h_ab ARE NOT IN THIS SECTOR AND ARE NOT TREATED IN THIS PHASE: they need covariants with values in a tensor representation of the stabiliser.");
}

// ================================================================ C7 / D1: shifts and the sign of G
{
    bool sh = allKeys.All(k => builds[k].AlNu == (Q)4 && builds[k].AlI == (Q)(-2) && builds[k].ShiftsExact);
    rep.Check("C7-unitary-shifts", sh, $"(C + C_K) - (C + C_K)^t = al_nu A_nu + al_I A_I holds on every entry of every sector with al_nu = {BT.AlNu}, al_I = {BT.AlI} (solved from two entries, then verified on all; both sides, both signs): {sh}. Unitary variables s~ = s + al_nu/2, sig~ = sig + al_I/2; C_s = C + C_K - (al_nu/2) A_nu - (al_I/2) A_I is symmetric. Denominators: A_nu {BT.Secs[0].Ad}, A_I {BT.Secs[0].AId}, B {BT.Secs[0].Bd}, C {BT.Secs[0].Cd}, C_K {BT.Secs[0].CKd}, C_s {BT.Secs[0].Csd}.");
    bool g = allKeys.All(k => builds[k].GIsSignedGram);
    // on all of V: the u-form is diagonal on the monomial basis with sign = product of the Gram signs (times (-1)^degree for eps = +1)
    bool gV = true;
    foreach (var k in allKeys)
    {
        var b = builds[k];
        for (int idx = 0; idx < Cl.DIM; idx++)
        {
            int fb = idx / Cl.NM, mJ = idx % Cl.NM; int sgn = b.Geo.G[fb] > 0 ? 1 : -1;
            for (int a = 0; a < 14; a++) if ((mJ >> a & 1) == 1 && b.Geo.G[a] < 0) sgn = -sgn;
            if (k.Item2 == 1 && (Cl.Pop(mJ) & 1) == 1) sgn = -sgn;
            if (Math.Sign(b.Cl.GUp(idx, true)) != sgn) { gV = false; break; }
        }
    }
    g &= gV;
    string Sig(Build b) => string.Join(" ", b.Secs.Select(s => $"{secNames[s.S]}:({Enumerable.Range(0, s.N).Count(i => b.SignOf(s, i) > 0)},{Enumerable.Range(0, s.N).Count(i => b.SignOf(s, i) < 0)})"));
    rep.Check("D1-G-is-a-sign-times-a-positive-gram-matrix", g, $"G_ij = s_i E_ij exactly on every entry, and E_ij = 0 whenever s_i != s_j, where E is the Gram matrix of the (linearly independent, verified) invariant basis in the positive diagonal monomial form (hence positive definite) and s = {BT.GSignRule} on side T, s = {BS.GSignRule} on side S for eps = -1 (times (-1)^degree for eps = +1): {g}. On ALL 229376 monomial basis vectors of V the form is diagonal with sign equal to the product of the Gram signs of the indices carried (times (-1)^degree for eps = +1), i.e. for eps = -1 it is (positive form) x (parity under reflection of the negative-norm frame directions): {gV}. Signatures (+,-) per sector, eps = -1: side T {Sig(BT)} (definite on every sector); side S {Sig(BS)} (indefinite on every sector). eps = +1: side T {Sig(BTp)}; side S {Sig(BSp)}. [proved: exact identity on all entries]");
}

// ================================================================ D2: spectrum of H on the invariant sector
{
    int v1 = Whole.SpectrumViolations(BT), v2 = Whole.SpectrumViolations(BTp), v3 = Whole.SpectrumViolations(BS);
    var all3 = Enumerable.Range(0, 15).SelectMany(Whole.ThreeH).ToArray(); long min3 = all3.Min();
    rep.Check("D2-spectrum-of-H-on-the-invariant-sector-is-at-least-minus-48", v1 == 0 && v2 == 0 && v3 == 0 && min3 == -144,
        $"for every invariant basis vector T_j of Clifford degree k, (H - h_k)(H - a_k)(H - b_k) T_j = 0 exactly in the full 229376-dimensional space, with the values of phase666's table for the components that exist (hook, Lambda^(k+1), Lambda^(k-1); a single factor for k = 0 and k = 14); violations: side T eps=-1 {v1}, side T eps=+1 {v2}, side S eps=-1 {v3}. The least table value is {Q.F(min3, 3)} (the degree-one hook) and the largest {Q.F(all3.Max(), 3)}. On side T, eps = -1, G = s E with E positive definite and G H symmetric, so H is E-self-adjoint, diagonalisable with spectrum inside the table: E (H + 48) is positive semi-definite on every T-sector [proved]. This bound is what the interval statements D5-D7 and the all-rho statement E2 rest on; the exploration recalled it from the earlier phase.");
    Log("spectrum");
}

// ================================================================ A7: agreement with phase666's homogeneous sector
{
    var g666 = new Curved.Geom(); var inv666 = Curved.FindInvariants(g666); bool ok = true; var det = new List<string>(); var polyRows = new List<Dictionary<string, object>>();
    Q[] rhos = { Q.F(1, 100), Q.F(1, 4) };
    foreach (int eps in new[] { -1, 1 })
    {
        var cl = new Cl(g666.G, eps); cl.Prebuild(Report.Threads, 0, 1, 2, 3, 13); var f = Curved.BuildForms(g666, inv666, cl);
        var refPoly = new Dictionary<(int s, int r), UPoly>(); var refDim = new int[4];
        foreach (var (key, idx) in f.Blocks) { int s = key.kp * 2 + (key.cls == 15 ? 1 : 0); refDim[s] = idx.Length; for (int r = 0; r < 2; r++) refPoly[(s, r)] = Curved.CharPoly(f, idx, rhos[r]).Monic(); }
        foreach (string side in new[] { "T", "S" })
        {
            var b = builds[(side, eps)]; var inv = b.Inv;
            for (int s = 0; s < 4; s++)
            {
                var sec = b.Secs[s]; var cols = Enumerable.Range(0, inv.C13.Count).Where(q => inv.SecIdx[s].Any(gi => inv.C13[q][gi] != 0)).ToArray(); int m = cols.Length;
                bool pure = cols.All(q => Enumerable.Range(0, inv.T.Count).All(gi => inv.C13[q][gi] == 0 || inv.Sector[gi] == s));
                var cv = cols.Select(q => sec.Glob.Select(gi => inv.C13[q][gi]).ToArray()).ToArray();
                BigInteger[,] R(long[,] mat)
                {
                    var r = new BigInteger[m, m]; var mv = new BigInteger[m][];
                    for (int bq = 0; bq < m; bq++) { var col = new BigInteger[sec.N]; for (int j = 0; j < sec.N; j++) if (cv[bq][j] != 0) for (int i = 0; i < sec.N; i++) if (mat[i, j] != 0) col[i] += (BigInteger)mat[i, j] * cv[bq][j]; mv[bq] = col; }
                    for (int a = 0; a < m; a++) for (int bq = 0; bq < m; bq++) { BigInteger acc = BigInteger.Zero; for (int i = 0; i < sec.N; i++) if (cv[a][i] != 0) acc += cv[a][i] * mv[bq][i]; r[a, bq] = acc; }
                    return r;
                }
                var g13 = R(sec.G); var h13 = R(sec.Hn); var ai13 = R(sec.AIn); var c13 = R(sec.Cn); var ck13 = R(sec.CKn);
                bool ckZero = true; foreach (var x in ck13) if (!x.IsZero) ckZero = false;
                bool antis = true; for (int a = 0; a < m; a++) for (int bq = 0; bq < m; bq++) if (new Q(c13[a, bq] - c13[bq, a], sec.Cd) != -new Q(ai13[a, bq], sec.AId)) antis = false;
                var par = cols.Select(q => inv.C13Deg[q] % 2).ToArray(); int ne = par.Count(x => x == 0), no = m - ne; var okPoly = new bool[2];
                for (int r = 0; r < 2; r++)
                {
                    Q rho = rhos[r], c = sec.CVal(rho); var xs = new List<Q>(); var ys = new List<Q>();
                    for (int sv = 0; sv <= Math.Min(ne, no) + 2; sv++)
                    {
                        Q svq = sv;
                        Q Entry(int a, int bq)
                        {
                            if (par[a] == par[bq]) return (new Q(h13[a, bq], 3) - c * new Q(g13[a, bq], 1)) * (par[a] == 0 ? Q.One : rho);
                            return svq * new Q(ai13[a, bq], sec.AId * 5) + new Q(c13[a, bq] + c13[bq, a], 2 * sec.Cd);
                        }
                        xs.Add((Q)(sv * sv)); ys.Add(XLA.DetCombination(m, Entry, Report.Threads));
                    }
                    var poly = UPoly.Interpolate(xs, ys).Monic(); okPoly[r] = poly.Same(refPoly[(s, r)]);
                    if (side == "T") polyRows.Add(new Dictionary<string, object> { ["eps"] = eps, ["sector"] = secNames[s], ["rho"] = rho.ToString(), ["degreeInZ"] = poly.Deg, ["equalsPhase666"] = okPoly[r] });
                }
                bool o = pure && m == refDim[s] && ckZero && antis && okPoly.All(x => x); ok &= o;
                det.Add($"{side} eps={eps} {secNames[s]}: dim {m} (phase666 block {refDim[s]}), C_K = 0 {ckZero}, C - C^t = -A_I {antis}, characteristic polynomial in z = s~^2 equal at rho = 1/100, 1/4: {J(okPoly)} (degree {refPoly[(s, 0)].Deg})");
            }
        }
    }
    rep.Check("A7-homogeneous-sector-reproduces-phase666", ok, "inside V^stab sits the 216-dimensional space of invariants of the whole isotropy algebra; on it C_K = 0, A_nu restricts to A_I/4, and the pencil at s = 0 is sig A_I + C + x0 (H - c G) with A_I = 5 x (phase666's A). The monic characteristic polynomials in z = s~^2 are compared with those computed by phase666's OWN linked code (its frame, its Gram, its basis) at rho = 1/100 and 1/4: " + string.Join(" | ", det));
    rep.Table("homogeneousSectorComparison", polyRows);
    Log("phase666 comparison");
}

// ================================================================ C: structure, regularity, cone
var pts = new[] { (Q.F(3, 7), Q.F(2, 5), Q.F(5, 3), Q.F(1, 10)), (Q.F(-11, 4), Q.F(1, 3), Q.F(7, 2), (Q)2) };
var structJobs = allKeys.SelectMany(k => builds[k].Secs.Select(s => (Func<Ana.Struct>)(() => Ana.Structure(s, pts)))).ToArray();
var structs = RunJobs(structJobs); Log("structure");
Ana.Struct St((string, int) k, int s) => structs[Array.IndexOf(allKeys, k) * 4 + s];
{
    int[] wantN = { 498, 580, 566, 492 }; bool okN = true, okZ = true, okReg = true, okIdx = true; var det = new List<string>();
    foreach (var k in allKeys) for (int s = 0; s < 4; s++)
        {
            var st = St(k, s); var sec = builds[k].Secs[s];
            okN &= st.Ok && st.N == wantN[s] && st.Ze.Count + st.Zo.Count == sec.N - st.N; okZ &= st.Ok && st.BzzNonZero == 0 && st.CzzNonZero == 0; okReg &= st.RegularP1a && st.RegularP1b && st.RegularP2; okIdx &= st.Index1a && st.Index1b;
            if (k == ("T", -1) || k == ("S", -1)) det.Add($"{sec.Name}: N = {st.N} (index-3 classes {st.RankByT3[0]}/{st.RankByT3[1]}), ker A_nu = {st.Ze.Count} even + {st.Zo.Count} odd, max |entry| {st.MaxEntry}, compressions of B / C_s: {st.BzzNonZero} / {st.CzzNonZero} non-zero of {st.CzzSize}");
        }
    rep.Check("C1-number-of-exponents-is-the-exact-rank-of-A-nu", okN, $"N = rank A_nu = 498, 580, 566, 492 (sum {wantN.Sum()} per k) in all 16 cases, as EXACT ranks: the rank modulo two primes is a lower bound, and a kernel of the complementary dimension is reconstructed over Q and verified in integers against the full A_nu (upper bound): {okN}. " + string.Join(" | ", det));
    rep.Check("C2-compressions-of-B-and-Cs-to-ker-A-nu-vanish", okZ, $"Z_e^t B Z_o = 0 and Z_e^t C_s Z_o = 0 identically (exact integers) for the verified kernel bases, all 16 cases: {okZ}. Consequence [proved from the block form]: the coefficient of the highest power of s~ in det P(s~, omega) is det(A_nu on a complement) x det(x0 (H - c G) compressed to ker A_nu), independent of omega: the differential-algebraic system has index 1 wherever that compression is non-degenerate, and there is NO finite singular point xi*; the only singular points are xi = 0 (regular: omega d/domega with coefficients polynomial in omega) and xi = infinity (irregular).");
    rep.Check("C3-pencil-regular-in-all-16-cases", okReg, $"rank of P(s~, sig~, omega; x0) = dimension modulo 2^31 - 1 at (s~, sig~, omega, x0) = (3/7, 2/5, 5/3, 1/10) and (-11/4, 1/3, 7/2, 2), and modulo 2147483629 at the first point, for the 4 sectors x 2 sides x 2 signs: {okReg}. Full rank modulo a prime at a rational point proves det P is not identically zero: generic kernel 0, no unexplained invariance (K1 passes) [proved].");
    rep.Check("C4-index-one-at-the-sampled-couplings", okIdx, $"det of (H - c G) compressed to ker A_nu is non-zero modulo 2^31 - 1 at x0 = 1/10 and x0 = 2 in all 16 cases (hence non-zero): {okIdx} [computed at these two couplings; for eps = -1 on side T it follows for all rho from D1-D2 only where H - c is definite].");
    rep.Table("exponentCounts", allKeys.Select(k => new Dictionary<string, object> { ["case"] = KeyStr(k), ["rankAnu"] = Enumerable.Range(0, 4).Select(s => St(k, s).N).ToArray(), ["rankByIndex3Class"] = Enumerable.Range(0, 4).Select(s => $"{St(k, s).RankByT3[0]}/{St(k, s).RankByT3[1]}").ToArray(), ["total"] = Enumerable.Range(0, 4).Sum(s => St(k, s).N) }).ToList(), true);
}
// cone
(long a, long b)[] dirs = { (1, 0), (3, 5), (7, -2), (1, 1), (2, 1), (0, 1), (10, 7), (17, 12) };
{
    var cases = new List<((string, int) k, int s, ulong p, Q x0)>();
    foreach (var k in allKeys) for (int s = 0; s < 4; s++) foreach (ulong p in new[] { Fp.P1, Fp.P2 }) cases.Add((k, s, p, Q.F(1, 10)));
    foreach (var k in new[] { ("T", -1), ("S", -1) }) for (int s = 0; s < 4; s++) foreach (ulong p in new[] { Fp.P1, Fp.P2 }) cases.Add((k, s, p, 2));
    var jobs = cases.SelectMany(c => dirs.Select(d => (Func<(int, ulong, ulong)>)(() => Ana.ConeCoefficient(builds[c.k].Secs[c.s], new Fp(c.p), d.a, d.b, c.x0)))).ToArray();
    var r = RunJobs(jobs); bool ok = true; int nOk = 0;
    for (int ci = 0; ci < cases.Count; ci++)
    {
        var c = cases[ci]; var f = new Fp(c.p); var (n0, c0, dk0) = r[ci * dirs.Length]; int eta3 = builds[c.k].Geo.Eta[3]; bool o = dk0 != 0 && c0 != 0 && n0 == St(c.k, c.s).N;
        for (int di = 1; di < dirs.Length; di++)
        {
            var (n, cab, _) = r[ci * dirs.Length + di]; long q = dirs[di].a * dirs[di].a - 2 * eta3 * dirs[di].b * dirs[di].b;
            o &= n == n0 && cab != 0 && cab == f.Mul(c0, f.Pow(f.Of(q), (ulong)(n0 / 2)));
        }
        ok &= o; if (o) nOk++;
    }
    rep.Check("C5-top-degree-part-of-det-P-sampled-modulo-primes", ok, $"along rays (s~, omega) = Lambda (a, b) the coefficient c(a,b) of Lambda^N in det P satisfies c(a,b) = c(1,0) (a^2 - 2 eta_33 b^2)^(N/2) with c(1,0) != 0, i.e. top part proportional to (s~^2 - 2 omega^2)^(N/2) on side T and (s~^2 + 2 omega^2)^(N/2) on side S, at the 7 rational directions {string.Join(" ", dirs.Skip(1).Select(d => $"({d.a},{d.b})"))}: {nOk} of {cases.Count} (case, prime) combinations pass. Cases as in the exploration: x0 = 1/10: 4 sectors x 2 sides x 2 signs; x0 = 2: 4 sectors x 2 sides, eps = -1; each modulo 2^31 - 1 and modulo 2147483629. STATUS: [sampled modulo two primes at seven directions], exactly as the exploration has it; NOT a proof of the polynomial identity. (2 g^-1(P,P) = a^2 - 2 eta_33 b^2 for P = a nu + i b theta^3, so the statement says that the cone at infinity is the undeformed one.)");
    Log("cone");
}
// T <-> S
{
    var tsPts = new[] { (Q.F(3, 7), Q.F(2, 5), Q.F(5, 3)), (Q.F(-11, 4), Q.F(1, 3), Q.F(7, 2)), ((Q)2, Q.Zero, Q.F(1, 9)), (Q.F(1, 6), (Q)(-3), (Q)4), ((Q)5, Q.F(7, 3), Q.Zero) };
    var cases = new List<(int eps, int s, ulong p, Q x0)>();
    foreach (int eps in new[] { -1, 1 }) foreach (var x0 in new[] { Q.F(1, 10), (Q)2 }) for (int s = 0; s < 4; s++) foreach (ulong p in new[] { Fp.P1, Fp.P2 }) cases.Add((eps, s, p, x0));
    var jobs = cases.SelectMany(c => tsPts.Select(pt => (Func<(ulong, ulong)>)(() =>
    {
        var f = new Fp(c.p); var sT = builds[("T", c.eps)].Secs[c.s]; var sS = builds[("S", c.eps)].Secs[c.s]; var cv = sT.CVal(c.x0 * c.x0);
        return (f.Det(sT.PencilMod(f, pt.Item1, pt.Item2, pt.Item3, c.x0, cv, 2)), f.Det(sS.PencilMod(f, pt.Item1, pt.Item2, pt.Item3, c.x0, cv, 1)));
    }))).ToArray();
    var r = RunJobs(jobs); bool ok = true;
    for (int ci = 0; ci < cases.Count; ci++)
    {
        var f = new Fp(cases[ci].p); var ratios = Enumerable.Range(0, tsPts.Length).Select(q => { var (dT, dS) = r[ci * tsPts.Length + q]; return dS == 0 ? 0UL : f.Mul(dT, f.Inv(dS)); }).ToArray();
        ok &= ratios[0] != 0 && ratios.All(x => x == ratios[0]);
    }
    rep.Check("C6-two-sides-are-one-equation-sampled", ok, $"det P_T(s~, sig~, omega -> i omega) / det P_S(s~, sig~, omega) takes one and the same non-zero value at 5 rational points, for x0 = 1/10 and x0 = 2, all 4 sectors, both signs, modulo 2^31 - 1 and modulo 2147483629 ({cases.Count} cases): {ok}. The two sides were built from two geometries (eta = (-,-,-,+) and (+,-,-,-)) and two invariant bases. STATUS: [sampled modulo primes], as in the exploration.");
    Log("T-S continuation");
}

// ================================================================ certificates: helper
int[] T3Sel(Sec s, int t) => s.Sel(i => s.T3[i] == t);
Cert.Result[] Certs(IReadOnlyList<Func<BigInteger[,]>> mats) => RunJobs(mats.Select(m => (Func<Cert.Result>)(() => Cert.Inertia(m()))).ToArray());
Q[] sampleRho = { Q.F(1, 400), Q.F(1, 100), Q.F(1, 64), Q.F(1, 55), Q.F(1, 52), Q.F(1, 50), Q.F(1, 48), Q.F(1, 40), Q.F(1, 30), Q.F(1, 10), Q.F(1, 4), 1, 4 };

if (searchMode) { ChainSearch.Run(BT, rep, args); return 0; }

// ================================================================ D0: self-test of the certificate against fraction-free elimination
{
    var sec = BT.Secs[0]; bool ok = true; var det = new List<string>();
    foreach (var (rho, size) in new[] { (Q.F(1, 100), 80), (Q.F(1, 55), 100), (Q.F(1, 4), 120) })
    {
        var ix = T3Sel(sec, 0).Take(size).ToArray();
        var m = sec.KhatInt(ix, rho, sec.CVal(rho)); var c = Cert.Inertia(m); var e = XLA.Inertia(m);
        ok &= c.Ok && c.Pos == e.Pos && c.Neg == e.Neg && e.Zero == 0; det.Add($"rho = {rho}, leading {ix.Length} x {ix.Length} block of the first index-3 class: certificate {c} [{c.Method}], elimination ({e.Pos},{e.Neg})");
    }
    var q = eb0Early(); var qm = q.Khat(Q.F(7, 400)); BigInteger den = BigInteger.One; foreach (var x in qm) den = den * x.D / BigInteger.GreatestCommonDivisor(den, x.D);
    var im = new BigInteger[q.DimU, q.DimU]; for (int a2 = 0; a2 < q.DimU; a2++) for (int b2 = 0; b2 < q.DimU; b2++) im[a2, b2] = qm[a2, b2].N * (den / qm[a2, b2].D);
    Cert.Result cu; try { cu = Cert.Inertia(im); } catch (InvalidOperationException) { cu = new Cert.Result(0, 0, false, 0, "entries above 62 bits"); }
    var eu = XLA.Inertia(im); det.Add($"end block at rho = 7/400: certificate {cu} [{cu.Method}], elimination ({eu.Pos},{eu.Neg})"); ok &= !cu.Ok || (cu.Pos == eu.Pos && cu.Neg == eu.Neg);
    rep.Check("D0-certificate-self-test", ok, "the congruence certificate (floating proposal, integer verdict) against exact fraction-free elimination on blocks small enough for the latter: " + string.Join(" | ", det) + ". A certificate that is not obtained is reported as such and never as an inertia.");
}

// ================================================================ D3: sampled inertia table, side T, eps = -1
var tableT = new (int pos, int neg, bool ok)[sampleRho.Length, 4];
{
    var jobs = new List<Func<BigInteger[,]>>();
    foreach (var rho in sampleRho) for (int s = 0; s < 4; s++) for (int t = 0; t < 2; t++) { var sec = BT.Secs[s]; var ix = T3Sel(sec, t); var r = rho; jobs.Add(() => sec.KhatInt(ix, r, sec.CVal(r))); }
    var res = Certs(jobs); bool allCert = res.All(x => x.Ok); Log($"least dominance margin {res.Min(x => x.Margin):E2}");
    for (int ri = 0; ri < sampleRho.Length; ri++) for (int s = 0; s < 4; s++) { var a = res[(ri * 4 + s) * 2]; var b = res[(ri * 4 + s) * 2 + 1]; tableT[ri, s] = (a.Pos + b.Pos, a.Neg + b.Neg, a.Ok && b.Ok); }
    // the exploration's reported inertias (out_s7_inertia_T_eps-1_I.txt), used only to detect disagreement
    string[] reported =
    {
        "0,944 1036,0 0,1008 916,0", "0,944 1036,0 0,1008 916,0", "0,944 1036,0 0,1008 916,0", "1,943 1036,0 0,1008 916,0", "1,943 1036,0 0,1008 916,0", "1,943 1036,0 0,1008 916,0", "1,943 1036,0 0,1008 916,0",
        "1,943 1036,0 2,1006 916,0", "1,943 1036,0 5,1003 916,0", "6,938 1030,6 7,1001 916,0", "13,931 1014,22 7,1001 916,0", "16,928 1008,28 7,1001 916,0", "16,928 1008,28 7,1001 916,0",
    };
    bool agree = true; var rows = new List<Dictionary<string, object>>();
    for (int ri = 0; ri < sampleRho.Length; ri++)
    {
        string mine = string.Join(" ", Enumerable.Range(0, 4).Select(s => $"{tableT[ri, s].pos},{tableT[ri, s].neg}")); if (mine != reported[ri]) agree = false;
        rows.Add(new Dictionary<string, object> { ["rho"] = sampleRho[ri].ToString(), ["c"] = BT.Secs[0].CVal(sampleRho[ri]).ToString(), ["inertiaPosNegBySector"] = mine, ["explorationReported"] = reported[ri], ["certified"] = Enumerable.Range(0, 4).All(s => tableT[ri, s].ok) });
    }
    rep.Table("zeroFrequencyInertiaSideTEpsMinus", rows, true);
    rep.Check("D3-zero-frequency-form-sampled-inertia-side-T-eps-minus", allCert && agree, $"exact inertia (integer congruence certificate, on the two index-3 classes of each sector, which decouple at zero frequency) of Khat(rho) = [[M_ee, C_s],[C_s^t, rho M_oo]], congruent to K0 = C_s + x0 (H - c) for x0 > 0, at the 13 pre-fixed rho: all {res.Length} certificates obtained: {allCert}; agreement with all 52 inertias reported by the exploration: {agree}. Sector (p,1) is definite at all 13 samples; (k,0) is definite at 1/400, 1/100, 1/64 and has one wrong-sign direction from 1/55 on; (p,0) is definite up to 1/48; (k,1) up to 1/30. [sampled]");
    Log("inertia table");
}

// ================================================================ D4-D7: end blocks, thresholds
BigInteger[] p8c = { BigInteger.Parse("-854296875"), BigInteger.Parse("-191795343750"), BigInteger.Parse("-14764810005000"), BigInteger.Parse("-198507943392000"), BigInteger.Parse("37284310521481216"), BigInteger.Parse("2520927691801034752"), BigInteger.Parse("70008946241191280640"), BigInteger.Parse("893765489074687180800"), BigInteger.Parse("3952161938649120768000") };
var p8 = new UPoly(p8c.Select(x => new Q(x, 1)));
var eb0 = Ana.FindEndBlock(BT.Secs[0], true);
UPoly det0;
{
    var all = Enumerable.Range(0, eb0.DimU).ToArray(); det0 = Ana.EndBlockDetPoly(eb0, all);
    var (quo, rem) = UPoly.DivRem(det0, p8); var st8 = new UPoly.Sturm(p8); int pos8 = st8.CountAbove(Q.Zero); var rc = quo.RootCounts();
    Q lo = new Q(BigInteger.Parse("1732674963893"), BigInteger.Pow(10, 14)), hi = new Q(BigInteger.Parse("1732674963894"), BigInteger.Pow(10, 14));
    bool bracket = p8.Eval(lo).Sign * p8.Eval(hi).Sign < 0;
    var quartic = new UPoly(new Q[] { -16875, -816900, 37467520, 2190570496L, 17431265280L });
    bool starBracket = quartic.Eval(Q.F(194436, 10000000)).Sign * quartic.Eval(Q.F(194437, 10000000)).Sign < 0 && new UPoly.Sturm(quartic).CountAbove(Q.Zero) == 1;
    var i100 = XLA.InertiaQ(eb0.Khat(Q.F(1, 100))); var iEnd = XLA.InertiaQ(eb0.Khat(Q.F(7, 400)));
    var t3dims = new[] { eb0.UT3.Count(x => x == 0), eb0.UT3.Count(x => x == 1) };
    bool ok = eb0.D1 == 1 && eb0.D2 == 2 && eb0.D3 == 5 && eb0.Dim1 == 14 && eb0.Dim2 == 32 && eb0.DimW == 29 && eb0.DimU == 43 && eb0.Inv1 && eb0.Inv2 && det0.Deg == 43 && rem.IsZero && pos8 == 1 && rc.Pos == 0 && bracket && starBracket && i100.Pos == 0 && i100.Zero == 0 && iEnd.Pos == 1 && iEnd.Zero == 0;
    rep.Check("D4-end-block-of-dimension-43-and-the-degree-8-polynomial", ok,
        $"sector (k,0), side T, eps = -1, low end of the degree chain: V_1 (dim {eb0.Dim1}), V_2 (dim {eb0.Dim2}), V_5 (dim {eb0.Dim3}); W = {{v in V_2 : (C_s v)_5 = 0}} has dimension {eb0.DimW}; (C_s V_1)_2 inside W: {eb0.Inv1}; H W inside W: {eb0.Inv2}; so U = V_1 + W (dimension {eb0.DimU}, index-3 classes {t3dims[0]} + {t3dims[1]}) is invariant under K0 for every rho. rho^{eb0.EvenCount} det(Khat|U) is an exact polynomial of degree {det0.Deg} (interpolated over Q from {eb0.DimU + 3} exact determinants); it is divisible by the degree-8 integer polynomial 3952161938649120768000 rho^8 + ... - 854296875 (remainder zero: {rem.IsZero}); that polynomial has exactly {pos8} positive root (Sturm), rho** in (0.01732674963893, 0.01732674963894): {bracket}; the cofactor of degree {quo.Deg} has {rc.Pos} positive roots (Sturm on its squarefree parts; {rc.Neg} negative, {rc.NonReal} non-real, counted with multiplicity). Inertia of Khat|U: {i100} at rho = 1/100, {iEnd} at rho = 7/400. rho** lies below phase666's rho* (root of its quartic in (0.0194436, 0.0194437): {starBracket}). [proved]");
    rep.Table("thresholdPolynomialDegree8", new Dictionary<string, object> { ["coefficientsLowToHigh"] = p8c.Select(x => x.ToString()).ToArray(), ["positiveRoots"] = pos8, ["rootInterval"] = new[] { lo.ToString(), hi.ToString() }, ["dividesEndBlockDeterminant"] = rem.IsZero, ["endBlockDeterminant"] = det0.Primitive().C.Select(x => x.N.ToString()).ToArray() }, true);
    Log("end block 43");
}

// ================================================================ remaining certificates in one batch
int[] chain0 = { 286, 515, 698, 844, 960, 1053, 1100, 1147 };
int[] chain2 = { 371, 667, 904, 1093, 1244, 1304, 1352, 1390, 1420, 1444, 1463, 1473, 1484 };
int[] chain1 = { 430, 1118, 1393, 1833, 2009, 2290, 2515, 2695, 2839, 2954, 3046, 3119, 3177, 3223, 3260 };
int[] chain1Fine = { 210774, 212481, 213846, 214938, 215811, 216509, 217067, 217960, 218674, 219245, 219702, 220067, 220359, 220475, 220661, 220810, 220929, 221024, 221100, 221160, 221208, 221246, 221276, 221300, 221319, 221334, 221358, 221377, 221392, 221404, 221413, 221420, 221426, 221430, 221433, 221435, 221437, 221438, 221440, 221441, 221442, 221443, 221444, 221445 };
Q[] chain1Pts = Chain.Points(chain1, Chain.Denominator).Concat(Chain.Points(chain1Fine, Chain.FineDenominator)).ToArray(); Q end1 = chain1Pts[^1];
int[] chain3 = { 1024, 1843, 2498, 3546, 4096 };
bool okK0 = false, okP0 = false, okK1 = false, okP1 = false;
Q kappa0 = 4, kappa2 = 4096; Q above1 = Q.F(221452, Chain.FineDenominator);
var eb2 = Ana.FindEndBlock(BT.Secs[2], false);
Q[] epsPlusRho = { Q.F(1, 400), Q.F(1, 100), Q.F(1, 64), Q.F(1, 55), Q.F(1, 52), Q.F(1, 50) }; Q[] sideSRho = { Q.F(1, 400), Q.F(1, 100), Q.F(1, 64) };
var batch = new List<Func<BigInteger[,]>>(); var mark = new Dictionary<string, (int start, int count)>();
void AddJobs(string name, IEnumerable<Func<BigInteger[,]>> jobs) { int s0 = batch.Count; batch.AddRange(jobs); mark[name] = (s0, batch.Count - s0); }
AddJobs("chain0", Chain.Jobs(BT.Secs[0], 1, Chain.Points(chain0, Chain.Denominator), eb0.P, kappa0));
AddJobs("chain2", Chain.Jobs(BT.Secs[2], 1, Chain.Points(chain2, Chain.Denominator), eb2.P, kappa2));
AddJobs("chain1", Chain.Jobs(BT.Secs[1], -1, chain1Pts, null, Q.Zero));
AddJobs("chain3", Chain.Jobs(BT.Secs[3], -1, Chain.Points(chain3, Chain.Denominator), null, Q.Zero));
AddJobs("above1", Enumerable.Range(0, 2).Select(t => (Func<BigInteger[,]>)(() => BT.Secs[1].KhatInt(T3Sel(BT.Secs[1], t), above1, BT.Secs[1].CVal(above1)))));
{
    var l = new List<Func<BigInteger[,]>>();
    foreach (var rho in epsPlusRho) for (int s = 0; s < 4; s++) for (int par = 0; par < 2; par++) for (int t = 0; t < 2; t++) { var sec = BTp.Secs[s]; int pp = par, tt = t; var r = rho; var ix = sec.Sel(i => sec.Par[i] == pp && sec.T3[i] == tt); l.Add(() => sec.KhatInt(ix, r, sec.CVal(r))); }
    AddJobs("epsPlus", l);
    var l2 = new List<Func<BigInteger[,]>>();
    foreach (var rho in sideSRho) for (int s = 0; s < 4; s++) for (int t = 0; t < 2; t++) { var sec = BS.Secs[s]; var ix = T3Sel(sec, t); var r = rho; l2.Add(() => sec.KhatInt(ix, r, sec.CVal(r))); }
    AddJobs("sideS", l2);
}
var bres = Certs(batch); Log($"certificate batch ({batch.Count}); least dominance margin among certified {bres.Where(x => x.Ok).Min(x => x.Margin):E2}");
Cert.Result[] Res(string name) => bres.Skip(mark[name].start).Take(mark[name].count).ToArray();
string Frac(int a) => $"{a}/{Chain.Denominator}";

// ---------------- D5: sector (k,0): definite exactly for rho < rho**
{
    var r = Res("chain0"); bool chainOk = r.All(x => x.PositiveDefinite); Q end = Q.F(chain0[^1], Chain.Denominator);
    var st = new UPoly.Sturm(DivSquareFree(det0)); int rootsToEnd = st.Count(Q.Zero, end); bool below = p8.Eval(end).Sign == p8.Eval(Q.F(1, 10)).Sign;
    var iEnd = XLA.InertiaQ(eb0.Khat(end));
    bool ok = chainOk && rootsToEnd == 1 && below && iEnd.Pos == 1 && iEnd.Zero == 0 && tableT[1, 0].pos == 0 && tableT[1, 0].ok;
    okK0 = ok;
    rep.Check("D5-sector-k0-definite-exactly-below-the-degree-8-root", ok,
        $"STRENGTHENING of the exploration (which proved definiteness for 0 < rho <= 0.017326749473 by a 37-step chain and located rho** as a root). With G = +E on this sector and U the 43-dimensional invariant block, K0 is block-diagonal on U + U' (U' the G-orthogonal complement) for every rho. (a) On U: Khat|U is negative definite at rho = 1/100 (D4) and rho^29 det(Khat|U) has exactly {rootsToEnd} root in (0, {Frac(chain0[^1])}] (Sturm), namely rho**; inertia at the end point {iEnd}. (b) On U': the concavity chain is run for - Khat + kappa [(1/rho) P_ee + P_oo], P = sum over a basis of U of (E u)(E u)^t (positive semi-definite, zero exactly on U'), kappa = {kappa0}: {chain0.Length} steps 0 -> {string.Join(" -> ", chain0.Select(Frac))}, each one exact positive-definiteness certificate on each index-3 class ({r.Length} certificates, all positive definite: {chainOk}). Hence, for 0 < rho <= {Frac(chain0[^1])} = 0.017502...: K0 is definite on sector (k,0) if and only if rho < rho** = 0.01732674963893...; it is singular at rho** and has exactly one wrong-sign direction above. Uses E (H + 48) >= 0 (check D2). [proved]");
}
// ---------------- D6: sector (p,0)
BigInteger[] p14c = new[] { "-9308590679915771484375", "-4766246657201672753906250", "-1094427600811699473632812500", "-147118675444747224890551875000", "-12562543532501218106772156000000", "-672793126757832979309478873472000", "-18065277807587092378297382790574080", "284946695063240545780204181252603904", "51042628290650106938332510619635286016", "2473847578126652935862185487062636953600", "70893052255257878011897240063731302400000", "1306255573918995481488716601281740800000000", "15117990424617057294948087575347200000000000", "98670272536801110854997324595200000000000000", "267666867787859183505558732800000000000000000" }.Select(BigInteger.Parse).ToArray();
{
    var p14 = new UPoly(p14c.Select(x => new Q(x, 1))); var r = Res("chain2"); bool chainOk = r.All(x => x.PositiveDefinite); Q end = Q.F(chain2[^1], Chain.Denominator);
    var sel = new[] { Enumerable.Range(0, eb2.DimU).Where(i => eb2.UT3[i] == 0).ToArray(), Enumerable.Range(0, eb2.DimU).Where(i => eb2.UT3[i] == 1).ToArray() };
    var dets = sel.Select(sl => Ana.EndBlockDetPoly(eb2, sl)).ToArray(); var detAll = dets[0] * dets[1];
    bool cross = true; { var m = eb2.Khat(Q.F(1, 100)); for (int a = 0; a < eb2.DimU; a++) for (int b = 0; b < eb2.DimU; b++) if (eb2.UT3[a] != eb2.UT3[b] && !m[a, b].IsZero) cross = false; }
    var st = new UPoly.Sturm(DivSquareFree(detAll)); int rootsToEnd = st.Count(Q.Zero, end);
    // isolate the smallest positive root by bisection with Sturm counts
    Q lo = Q.Zero, hi = end; for (int it = 0; it < 60; it++) { var mid = (lo + hi) / 2; if (st.Count(Q.Zero, mid) >= 1) hi = mid; else lo = mid; }
    bool divides = UPoly.DivRem(detAll, p14).Rem.IsZero; bool p14Root = p14.Eval(lo).Sign * p14.Eval(hi).Sign < 0; int p14Pos = new UPoly.Sturm(p14).CountAbove(Q.Zero);
    var i100 = XLA.InertiaQ(eb2.Khat(Q.F(1, 100))); var iEnd = XLA.InertiaQ(eb2.Khat(end));
    Q lo2 = hi, hi2 = end; for (int it = 0; it < 60; it++) { var mid = (lo2 + hi2) / 2; if (st.Count(Q.Zero, mid) >= 2) hi2 = mid; else lo2 = mid; }
    Q between = (hi + lo2) / 2; var iBetween = XLA.InertiaQ(eb2.Khat(between));
    string Dec(Q q) => ((double)q.N / (double)q.D).ToString("F13", System.Globalization.CultureInfo.InvariantCulture);
    bool ok = eb2.Inv1 && eb2.Inv2 && eb2.DimU == 83 && cross && chainOk && rootsToEnd == 2 && divides && p14Root && p14Pos == 1 && i100.Pos == 0 && i100.Zero == 0 && iBetween.Pos == 1 && iBetween.Zero == 0 && iEnd.Pos == 2 && iEnd.Zero == 0 && tableT[1, 2].pos == 0 && tableT[1, 2].ok
        && lo > Q.F(22636268, 1000000000) && hi < Q.F(22636269, 1000000000);
    okP0 = ok;
    rep.Check("D6-sector-p0-definite-exactly-below-the-degree-14-root", ok,
        $"STRENGTHENING of the exploration (definite for 0 < rho <= 0.022636268734 by a 37-step chain). High end of the chain of sector (p,0): V_{eb2.D1} (dim {eb2.Dim1}), V_{eb2.D2} (dim {eb2.Dim2}), V_{eb2.D3} (dim {eb2.Dim3}); W of dimension {eb2.DimW}; U = V_{eb2.D1} + W of dimension {eb2.DimU} is invariant ({eb2.Inv1}, {eb2.Inv2}) and splits by the index-3 parity into {sel[0].Length} + {sel[1].Length} ({cross}). The exact polynomial rho^e det(Khat|U) = (degree {dets[0].Deg}) x (degree {dets[1].Deg}) has exactly {rootsToEnd} roots in (0, {Frac(chain2[^1])}] (Sturm): the smaller rho_3 = {Dec(lo)}..., the larger {Dec(lo2)}... (13 decimals of exact rational brackets of relative width 2^-60 obtained by bisection on Sturm counts). The exploration's degree-14 integer polynomial divides the determinant ({divides}), changes sign in the first bracket ({p14Root}) and has {p14Pos} positive root. Inertia of Khat|U: {i100} at 1/100, {iBetween} between the two roots, {iEnd} at the end point. Chain on the complement with kappa = {kappa2}: {chain2.Length} steps to {Frac(chain2[^1])} = 0.022644..., {r.Length} certificates, all positive definite: {chainOk}. Hence for 0 < rho <= {Frac(chain2[^1])}: K0 is definite on sector (p,0) if and only if rho < rho_3 = 0.0226362689...; above it there are one, then two wrong-sign directions. [proved]");
    rep.Table("thresholds", new Dictionary<string, object>
    {
        ["sectorK0"] = "definite iff rho < rho** on (0, 1147/65536]; rho** = unique positive root of the degree-8 polynomial, in (0.01732674963893, 0.01732674963894) [proved]",
        ["sectorP0"] = $"definite iff rho < rho_3 on (0, 1484/65536]; rho_3 = smallest positive root of the end-block determinant = positive root of the degree-14 polynomial, = {Dec(lo)}... [proved]",
        ["sectorK1"] = $"definite on (0, {end1}] = (0, 0.05279660...] [proved]; not definite at {above1} = 0.05279827... [computed]; the exploration's value 0.052797629412 lies in between and is NOT reproduced to its precision",
        ["sectorP1"] = "definite on (0, 1/16] [proved]; definite at the sampled rho up to 4 [sampled]; no threshold found",
        ["degree14CoefficientsLowToHigh"] = p14c.Select(x => x.ToString()).ToArray(),
    }, true);
    Log("end block 83");
}
// ---------------- D7: sector (k,1) bracket, sector (p,1) samples
{
    var r = Res("chain1"); bool chainOk = r.All(x => x.PositiveDefinite); var ab = Res("above1"); bool notDef = ab.All(x => x.Ok) && ab.Sum(x => x.Neg) > 0 && ab.Sum(x => x.Pos) > 0;
    bool p1 = Enumerable.Range(0, sampleRho.Length).All(ri => tableT[ri, 3].ok && tableT[ri, 3].neg == 0);
    var r3 = Res("chain3"); bool chain3Ok = r3.All(x => x.PositiveDefinite);
    okK1 = chainOk; okP1 = chain3Ok;
    rep.Check("D7-sector-k1-bracket-and-sector-p1-interval", chainOk && notDef && p1 && chain3Ok,
        $"sector (k,1) (G = -E): plain concavity chain, {chain1Pts.Length} steps from 0 to {end1} = 0.05279660... (the first {chain1.Length} points on the grid 1/65536, the rest on the grid 1/4194304), {r.Length} certificates, all positive definite: {chainOk}: K0 is definite for all 0 < rho <= {end1} [proved]. At rho = {above1} = 0.05279827... the exact inertia is ({ab.Sum(x => x.Pos)},{ab.Sum(x => x.Neg)}): not definite [computed]. SHORTFALL: the exploration's statement 'definite for 0 < rho <= 0.052797629412' is reproduced only up to 0.0527966 (the grid and the downward rounding of c to multiples of 1/4096 stop the chain there; the next grid point is rejected); the threshold is bracketed in ({end1}, {above1}), i.e. 0.05279660 < threshold < 0.05279828, consistent with the exploration's 0.0527976. No small invariant end block exists for this sector (the exploration found the low end not invariant and the high end of dimension 438), so no exact threshold polynomial is obtained. Sector (p,1) (G = -E): plain chain, {chain3.Length} steps 0 -> {string.Join(" -> ", chain3.Select(Frac))}, {r3.Length} certificates, all positive definite: {chain3Ok}: definite for all 0 < rho <= 1/16 [proved; own addition]; beyond that, definite at the sampled rho up to 4 (D3): {p1} [sampled].");
}
// ---------------- D9: the window
{
    rep.Check("D9-all-four-T-sectors-definite-exactly-below-rho-double-star", okK0 && okP0 && okK1 && okP1,
        $"eps = -1, side T: for every 0 < rho < rho** = 0.0173267496389... the zero-frequency form K0 is definite on all four sectors (negative on (k,0), (p,0); positive on (k,1), (p,1)): (k,0) by D5 ({okK0}); (p,0) by D6, since rho** < rho_3 ({okP0}); (k,1) and (p,1) by D7 ({okK1}, {okP1}). At rho** definiteness is lost first in sector (k,0). With the argument of D8: for 0 < rho < rho** all 2136 exponents at xi -> 0 are oscillatory and semisimple with one sign per sector on side T, i.e. the readings I1-I5 of the pre-fixed criteria hold on side T [proved, given the spectral bound D2 and x0 > 0].");
}
// ---------------- D8: the argument, and side S
{
    var r = Res("sideS"); bool ok = true; var det = new List<string>();
    for (int s = 0; s < 4; s++)
    {
        var sec = BS.Secs[s]; bool o = true;
        for (int ri = 0; ri < sideSRho.Length; ri++) { var a = r[(ri * 4 + s) * 2]; var b = r[(ri * 4 + s) * 2 + 1]; o &= a.NegativeDefinite && b.PositiveDefinite; }
        var st = St(("S", -1), s); ok &= o;
        det.Add($"{secNames[s]}: index-3 classes of dimension {sec.T3.Count(x => x == 0)}/{sec.T3.Count(x => x == 1)}, Khat negative definite on the first and positive definite on the second at rho = 1/400, 1/100, 1/64: {o}; exact rank of A_nu on the classes {st.RankByT3[0]}/{st.RankByT3[1]}");
    }
    int[][] want = { new[] { 254, 244 }, new[] { 290, 290 }, new[] { 276, 290 }, new[] { 246, 246 } };
    bool split = Enumerable.Range(0, 4).All(s => St(("S", -1), s).RankByT3.SequenceEqual(want[s]));
    rep.Check("D8-oscillatory-exponents-one-sign-on-side-T-both-signs-on-side-S", ok && split,
        "ARGUMENT [proved, STUDY.md 3.D]: at xi -> 0 the exponents are the roots of det(s~ A_nu + K0); if K0 is definite, then for a root with vector v: v^+ K0 v = - s~ v^+ A_nu v, the left side is real and non-zero and v^+ A_nu v is imaginary, so s~ = i w is imaginary and non-zero, - K0^-1 A_nu is skew-adjoint for K0 (diagonalisable), the number of exponents is rank A_nu = N, and sign(w x flux) = sign(K0) with flux = v^+ (-i A_nu) v: all N exponents oscillatory, semisimple, one sign per sector. HYPOTHESIS VERIFIED EXACTLY on side T for eps = -1 by D3 (samples) and D5-D7, D9 (intervals; D9 is checked after this entry). Side S, eps = -1: G = E x (-1)^(index-3 parity) is indefinite on every sector; the zero-frequency form does not couple the two index-3 classes (only B does) and is definite with OPPOSITE signs on them: " + string.Join(" | ", det) + $". So on side S all exponents are oscillatory but both signs occur inside every closed sector, in the numbers 254/244, 290/290, 276/290, 246/246 ({split}): criterion I4 fails on side S. [sampled at three rho for the signs; the ranks are exact]");
}
// ---------------- E: eps = +1
{
    var r = Res("epsPlus"); bool ok = true; var rows = new List<Dictionary<string, object>>();
    for (int ri = 0; ri < epsPlusRho.Length; ri++)
    {
        var line = new List<string>();
        for (int s = 0; s < 4; s++)
        {
            Cert.Result At(int par, int t) => r[((ri * 4 + s) * 2 + par) * 2 + t];
            int sg = s % 2 == 0 ? 1 : -1; bool o = true;
            for (int t = 0; t < 2; t++) { var e = At(0, t); var od = At(1, t); o &= sg > 0 ? e.PositiveDefinite && od.NegativeDefinite : e.NegativeDefinite && od.PositiveDefinite; }
            ok &= o; line.Add($"{secNames[s]}: M_ee ({At(0, 0).Pos + At(0, 1).Pos},{At(0, 0).Neg + At(0, 1).Neg}) M_oo ({At(1, 0).Pos + At(1, 1).Pos},{At(1, 0).Neg + At(1, 1).Neg})");
        }
        rows.Add(new Dictionary<string, object> { ["rho"] = epsPlusRho[ri].ToString(), ["c"] = BTp.Secs[0].CVal(epsPlusRho[ri]).ToString(), ["inertiaPosNeg"] = string.Join(" ; ", line) });
    }
    rep.Table("zerothOrderBlocksEpsPlusSideT", rows, true);
    rep.Check("E1-eps-plus-even-and-odd-mass-blocks-opposite-definite-sampled", ok, $"side T, eps = +1, the six sampled rho < 1/48 (1/400 ... 1/50): on every sector the even block of M = H - c G is definite of sign (-1)^b and the odd block definite of the opposite sign ({r.Length} exact certificates on the (Clifford parity) x (index-3 parity) blocks): {ok} [sampled]");
    bool hyp = BTp.GIsSignedGram && Enumerable.Range(0, 15).SelectMany(Whole.ThreeH).Min() == -144;
    rep.Check("E2-eps-plus-below-one-forty-eighth-evanescent-for-all-rho", hyp && ok,
        "ARGUMENT [proved given D1, D2]: for eps = +1, c = 312 - 15/(2 rho) < -48 exactly when rho < 1/48. On side T, G = (-1)^b (-1)^degree E with E positive definite, H is E-self-adjoint with spectrum >= -48 > c, so E (H - c) is positive definite and M = G (H - c) is definite of sign (-1)^b on even and of the opposite sign on odd Clifford degree, for EVERY rho < 1/48. Consequences: (1) for real w the form i w A_nu + C_s + x0 M has no kernel: eliminating the even part leaves x0 M_oo - X^+ M_ee^-1 X / x0 with X the even-odd block, which is definite; so no exponent at xi -> 0 is oscillatory (I3 fails) and K0 is non-singular. (2) With S = +1 on even, -1 on odd degree: S A_nu and S B are real symmetric, S C_s real antisymmetric, S M definite, hence along any solution of the ray equation omega d/domega (Psi^+ S A_nu Psi) = - 2 x0 Psi^+ S M Psi has one strict sign: a non-zero solution cannot tend to zero at both ends. There is no solution decaying at both ends on side T. The sampled check E1 confirms the hypothesis at six rho. Not claimed: anything for rho >= 1/48, and the corresponding statement on side S (where G is indefinite on each parity class).");
}
// ---------------- F: lifted base vector fields
{
    var d = val.Select(v => (Whole.Diffeo)v["diffeo"]).ToArray();
    bool f1 = d.All(x => x.TranslationKilling && x.NonZero == 40 && x.AllBaseFibre && x.QuadraticOnly && x.Traceless);
    bool f2 = d.All(x => x.Equivariant && x.PureHook && x.KineticTerms > 0 && x.KineticDegrees.SequenceEqual(new[] { 2 }));
    rep.Check("F1-lifted-base-vector-field-is-not-a-killing-field", f1, $"Z = exp(ik.b) [e^a e_a + i Sym_eta(e (x) p)], the lift of eps^mu exp(ik.x) d_mu (p = kA, e = A^-1 eps), exact polynomials in p and e: h = Lie_Z g_tot has {d[0].NonZero} non-zero components (A <= B) on side T and {d[2].NonZero} on side S, all of base-fibre type, all homogeneous of degree 2 in the momentum (no term of first order: the affine part is Killing), trace zero; control: constant translations (k = 0) give h = 0: {f1}. On the ray: {J(d[0].RayComponents)}.");
    rep.Check("F2-no-gauge-type-invariance-from-base-diffeomorphisms", f2, $"the induced variation delta T = (x0/2) h_AB theta^A Gamma^B is equivariant, of Clifford degree 1 and a pure hook: H h = -48 h exactly; sum_A sigma(theta^A) nabla_A h is non-zero ({d[0].KineticTerms} coefficients on side T) and of Clifford degree 2 only; both sides, both signs: {f2}. Therefore L(delta T) = (x0/2) [ sigma.nabla h - x0 (48 + c) h ] has a non-zero degree-2 part for every x0 != 0 and every c: the lifted base diffeomorphisms are NOT symmetries of the fluctuation operator on this fixed background, and no symmetry of this kind protects a massless helicity-two-type mode. [proved for plane-wave fields with constant polarisation]");
}

// ================================================================ verdict
rep.Table("verdict", new Dictionary<string, object>
{
    ["fourDimensionalDispersionRelationInTheSectorsTreated"] = false,
    ["finiteSingularPoint"] = false,
    ["intrinsicDiscreteLevel"] = "none found: no finite singular point exists (exact); the confinement statements of the exploration are floating-point only and are not ported",
    ["reason"] = "the reduced equation does not contain k: every k != 0 gives the same ordinary differential-algebraic system in xi = g^-1(k,k) (regular singular at 0, irregular at infinity); 2136 exponents per k",
    ["epsMinus"] = "for rho < rho** (sector (k,0); the other sectors have larger or no thresholds) the side xi > 0 passes the pre-fixed readings I1-I5; the side xi < 0 fails I4 (both signs in every sector)",
    ["epsPlus"] = "for rho < 1/48 no exponent is oscillatory and no solution decays at both ends on the side xi > 0: evanescent",
    ["pulledBackFieldOnASection"] = "obeys no closed four-dimensional equation [inferred: a general solution is a superposition over k with arbitrary amplitudes; not a machine check]",
    ["symmetryProtectingAMasslessHelicityTwoTypeMode"] = "none: base diffeomorphisms do not lift to symmetries on this background (F1, F2)",
    ["outOfReach"] = new[] { "helicity-carrying sectors (not in the stabiliser-invariant sector)", "the connection problem between xi -> 0 and xi -> infinity", "unitary determinant-momentum mu != 0 (the exploration's pre-fixed criterion failed as a formulation)" },
    ["caveats"] = new[] { "every sign statement depends on the Clifford sign convention eps and on x0 > 0", "the metric of the total space is fixed; only the displacement equation is solved", "the cone statement C5 and the two-side relation C6 are sampled modulo primes" },
    ["disagreementsWithTheExploration"] = new[] { "degree chain: 13 and 14 are NOT coupled by the first-order part; the three degree-14 invariants form a separate closed algebraic block (B2)", "none in a number; the second-sector threshold is reproduced only as a bracket of relative width 3e-5 (D7)" },
    ["strengthenings"] = new[] { "ranks of A_nu are exact, not modular (C1)", "sector (k,0) and sector (p,0) thresholds proved as exact roots (D5, D6)", "spectral bound checked in this frame (D2)" },
}, true);

// ================================================================ output
int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
string status = passed == total ? "literal-vacuum-base-momentum-sector-audit-complete-no-four-dimensional-dispersion-relation" : "review-required-check-failures";
Dictionary<string, object> Doc(Dictionary<string, object> tables) => new()
{
    ["phaseId"] = "phase667-literal-vacuum-base-momentum-sector-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = tables,
    ["scope"] = "OUR analysis of a quadratic fluctuation operator on a fixed background, restricted to the stabiliser-invariant base-momentum sector; pure mathematics of the stated setting; no measured value, no unit, nothing validated as a property of any observed particle",
};
var jo = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "literal_vacuum_base_momentum_sector_audit.json"), JsonSerializer.Serialize(Doc(rep.Tables), jo));
File.WriteAllText(Path.Combine(outDir, "literal_vacuum_base_momentum_sector_audit_summary.json"), JsonSerializer.Serialize(Doc(rep.SummaryTables), jo));
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB");
return 0;

Ana.EndBlock eb0Early() => Ana.FindEndBlock(BT.Secs[0], true);
static UPoly DivSquareFree(UPoly p) { var g = UPoly.Gcd(p, p.Deriv()); return g.Deg <= 0 ? p : UPoly.DivRem(p, g).Quo; }
