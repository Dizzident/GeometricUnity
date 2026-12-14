// Phase678 - the total space of metrics over a ROUND four-sphere (and over a constant-curvature Lorentzian base of
// either sign) with the tautological metric g_tot = g(dx,dx) + L G_lam(Dg,Dg), D the Levi-Civita connection of the
// section: Ricci and Einstein tensors on the conformal slice and off it, the displacement of the chirally projected
// members, and the reduction of the scalar Laplacian. A port and re-derivation of the exploration x679.
// OUR analysis. Exact arithmetic in every verdict (rationals; identities in the parameter ring of Ring.cs).
// No measured value, no unit, no comparison with observation.
using System.Diagnostics;
using System.Numerics;
using System.Text;
using System.Text.Json;
using P665;
using P666;
using P678;

var rep = new Report(); var tables = new Dictionary<string, object>(); var PO = Report.PO;
string? studyDir = AppContext.BaseDirectory;
while (studyDir != null && !File.Exists(Path.Combine(studyDir, "Phase678RoundBaseTotalSpaceAndDisplacementAudit.csproj"))) studyDir = Path.GetDirectoryName(studyDir.TrimEnd(Path.DirectorySeparatorChar));
if (studyDir == null) throw new InvalidOperationException("study directory not found from " + AppContext.BaseDirectory);
string repoRoot = Path.GetFullPath(Path.Combine(studyDir, "..", ".."));
const string DraftRelative = "docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt";
Console.WriteLine("phase678: round-base total space and displacement audit; exact arithmetic; at most 4 worker threads");
int mutate = int.TryParse(Environment.GetEnvironmentVariable("P678_MUTATE"), out var mv) ? mv : 0; bool full = mutate == 0;      // diagnostics only: negative controls
const int n = 4, N = 14;
int[] etaE = { 1, 1, 1, 1 }, etaL = { 1, -1, -1, -1 };
string SigName(int[] eta) => eta[1] > 0 ? "Euclidean base (+,+,+,+)" : "Lorentzian base (+,-,-,-)";
Q half = Q.F(1, 2);

// =====================================================================================================================
// A. what the draft says, machine-checked at its lines
// =====================================================================================================================
{
    var quotes = new (int line, string fragment)[]
    {
        (890, "carries an induced metric g via"),
        (1009, "Chimeric bundle and Tangent are given a natural isomorphism via the Levi-"),
        (1039, "get a train of transmission where a metric choice below on X leads ultimately"),
        (1040, "to the choice of a connection above over Y :"),
        (1048, "The importance of this is that each observation of Y via a choice of metric"),
        (1049, "X actually induces a metric and connection on Y identifying the Topological"),
        (1763, "which determines a connection Aleph"),
        (1764, "on T Y given the metric data"),
        (1765, "already present on the horizontal and vertical tangent sub-bundles HY and VY ."),
    };
    var lines = File.ReadAllText(Path.Combine(repoRoot, DraftRelative), Encoding.UTF8).Split('\n');
    var rows = new List<Dictionary<string, object>>(); bool all = true;
    foreach (var (line, fragment) in quotes)
    {
        bool ok = line <= lines.Length && lines[line - 1].Contains(fragment, StringComparison.Ordinal); all &= ok;
        rows.Add(new Dictionary<string, object> { ["line"] = line, ["fragment"] = fragment, ["foundAtLine"] = ok });
    }
    tables["draftQuotes"] = rows;
    rep.Check("A1-draft-fragments-found-at-their-lines", all,
        $"[machine-checked against the text mirror {DraftRelative}] {rows.Count(r => (bool)r["foundAtLine"])} of {rows.Count} quoted fragments are at the stated lines (table 'draftQuotes'): line 890 (the horizontal bundle carries the metric of the fibre point: the tautological metric), 1009 (the identification with the tangent bundle uses the Levi-Civita connection of the metric chosen below), 1039-1040 and 1048-1049 (a metric below leads to a connection above; each observation induces a metric and connection on the total space), 1763-1765 (the metric determines a connection on the tangent bundle of the base, and the connection determines a metric on the total space from the data on the horizontal and vertical sub-bundles).");
    rep.Check("A2-definition-used-and-the-recorded-choice-of-phase652", true,
        "[recorded; phase652's STUDY.md lines 46-54, read on 2026-12-14, not machine-checked] The draft supplies the Levi-Civita connection of the chosen metric (the section) and is silent about the horizontal distribution off the section. Phase652's choice, kept in every study since: the Levi-Civita connection of the section, acting as a linear connection on symmetric two-tensors, is used on the WHOLE fibre. Metric used here: g_tot(x,g) = g(dx,dx) + L G_lam(Dg,Dg), G_lam(h,k) = tr(g^-1 h g^-1 k) - lam tr(g^-1 h) tr(g^-1 k), D the covariant differential of the section's connection; the section is the round metric of curvature K = 1/r^2 (or a Lorentzian metric of constant curvature K of either sign). Everything below is a property of THIS reading.");
}

// =====================================================================================================================
// the geometry runs: symbolic on the slice, symbolic in the four eigenvalues off it, and rational points
// =====================================================================================================================
P pS = P.S, pK = P.K, pL = P.L, pLam = P.Lam, pW = P.W, pLinv = P.Var(P.FL, -1), pSinv = P.Var(P.FS, -1);
Par<P> SlicePar(int[] eta, int chart) => new(eta.Select(e => (P)e * pS).ToArray(), eta.Select(e => (P)e * pSinv).ToArray(), pK, pL, pLinv, pLam, pW, eta, chart, mutate);
Par<P> OffPar(int[] eta, int chart) => new(Enumerable.Range(0, n).Select(i => P.D(i)).ToArray(), Enumerable.Range(0, n).Select(i => P.D(i, -1)).ToArray(), pK, pL, pLinv, pLam, pW, eta, chart, mutate);
Par<Rq> RatPar(int[] eta, Q[] d, Q K, Q L, Q lam, int chart) => new(d.Select(x => new Rq(x)).ToArray(), d.Select(x => new Rq(Q.One / x)).ToArray(), new Rq(K), new Rq(L), new Rq(Q.One / L), new Rq(lam), new Rq(Q.One / ((Q)4 * lam - Q.One)), eta, chart, mutate);

// the chirally projected member on the computed curvature, where Omega^2 is the square of a rational number
object? Chiral(Geo<Rq> geo, Dictionary<int, Rq>[,] F)
{
    int fullMask = (1 << N) - 1; var om = Cl<Rq>.Mono(fullMask); var om2d = Cl<Rq>.Mul(om, om, geo.Gram);
    Q om2 = om2d.Count == 1 && om2d.ContainsKey(0) ? om2d[0].V : throw new InvalidOperationException("Omega^2 is not a scalar");
    bool anti = true;
    for (int a = 0; a < N; a++) { var l = Cl<Rq>.Mul(om, Cl<Rq>.Mono(1 << a), geo.Gram); var r = Cl<Rq>.Mul(Cl<Rq>.Mono(1 << a), om, geo.Gram); var sum = new Dictionary<int, Rq>(l); Cl<Rq>.AddTo(sum, r, new Rq(Q.One)); if (sum.Count != 0) anti = false; }
    Q? c = om2.Sign > 0 ? Ints.ExactSqrt(om2) : null; bool osOk = true, prodZero = true, tNonZero = true; int members = 0;
    if (c != null)
    {
        Q nE = Q.One, kappa = Q.F(3, 2);
        foreach (int s in new[] { 1, -1 })
        {
            var pre = new Dictionary<int, Rq> { [0] = new Rq(Q.One), [fullMask] = new Rq((Q)s / c.Value) };
            var T = new Dictionary<int, Rq>[N];
            for (int j = 0; j < N; j++)
            {
                var got = Cl<Rq>.E3A(geo, F, j, pre);
                var plain = new Dictionary<int, Rq>(); Rq halfR = new Rq(half) * geo.Scal;
                for (int k = 0; k < N; k++) { Rq ein = geo.RicFrame[j, k]; if (j == k) ein -= halfR * geo.Gram[j]; var cc = -(ein * geo.GramInv[k]); if (!cc.IsZero) plain[1 << k] = cc; }
                var exp = Cl<Rq>.Mul(pre, plain, geo.Gram);                        // -(1 + s Omega^) G_j^k Gamma_k
                if (!Cl<Rq>.Same(got, exp)) osOk = false;
                T[j] = new Dictionary<int, Rq>(); Cl<Rq>.AddTo(T[j], got, new Rq(-nE / kappa));          // T_j = -(n_E/kappa) O_s(F_B)_j
                if (T[j].Count == 0) tNonZero = false;
            }
            for (int a = 0; a < N; a++) for (int b = 0; b < N; b++) if (Cl<Rq>.Mul(T[a], T[b], geo.Gram).Count != 0) prodZero = false;
            members++;
        }
    }
    return (om2, anti, c, osOk, prodZero, tNonZero, members);
}

var jobs = new List<(string key, Func<object> run)>();
foreach (var eta in new[] { etaE, etaL }) foreach (int chart in new[] { 1, 2 })
    {
        var e = eta; int ch = chart;
        jobs.Add(($"off|{(e[1] > 0 ? "E" : "L")}|{ch}", () => An.Run($"symbolic in d1..d4, K, L, lam; {SigName(e)}; chart {ch}", OffPar(e, ch), false, true, true)));
    }
foreach (var eta in new[] { etaE, etaL }) foreach (int chart in new[] { 1, 2 })
    {
        var e = eta; int ch = chart;
        jobs.Add(($"slice|{(e[1] > 0 ? "E" : "L")}|{ch}", () => An.Run($"symbolic in s, K, L, lam; {SigName(e)}; chart {ch}", SlicePar(e, ch), true, true, true)));
    }
// rational slice points (s, K, L, lam): the six of the exploration, then four more (two at the special fibre parameters 4/15 and 2/7)
var slicePts = new (Q s, Q K, Q L, Q lam)[]
{
    (1, Q.F(1, 3), 1, half), (Q.F(5, 7), 2, Q.F(3, 2), half), (2, Q.F(-1, 5), 1, half), (3, half, 1, Q.F(1, 5)), (1, 1, -2, 0), (Q.F(4, 3), 7, 1, Q.F(1, 3)),
    (Q.F(2, 3), Q.F(3, 4), Q.F(5, 2), Q.F(4, 15)), (Q.F(7, 2), -3, Q.F(1, 3), Q.F(2, 7)), (1, Q.F(1, 9), 4, 1), (Q.F(9, 4), Q.F(5, 6), Q.F(2, 9), Q.F(-1, 3)),
};
foreach (var eta in new[] { etaE, etaL })
    for (int i = 0; i < slicePts.Length; i++)
    {
        var e = eta; var pt = slicePts[i]; int ch = i % 2 == 0 ? 1 : 2; int ii = i;
        jobs.Add(($"rslice|{(e[1] > 0 ? "E" : "L")}|{ii}", () => An.Run($"rational slice point s={pt.s}, K={pt.K}, L={pt.L}, lam={pt.lam}; {SigName(e)}; chart {ch}", RatPar(e, e.Select(x => (Q)x * pt.s).ToArray(), pt.K, pt.L, pt.lam, ch), true, true, true, Chiral)));
    }
// rational points off the slice: diag(d) in a section-orthonormal frame
var offPts = new (int[] eta, Q[] d, Q K, Q L, Q lam)[]
{
    (etaE, new Q[] { 1, 2, 3, 5 }, Q.F(1, 3), 1, half), (etaE, new Q[] { 2, 1, 7, Q.F(1, 3) }, Q.F(2, 5), Q.F(3, 2), Q.F(1, 5)), (etaE, new Q[] { Q.F(3, 5), 4, half, 9 }, -2, Q.F(1, 4), Q.F(1, 3)),
    (etaE, new Q[] { 1, 1, 1, Q.F(7, 3) }, 1, 2, 0), (etaE, new Q[] { 5, Q.F(1, 2), Q.F(1, 2), 3 }, Q.F(1, 7), -1, Q.F(2, 3)),
    (etaL, new Q[] { 1, -2, -3, -5 }, Q.F(1, 3), 1, half), (etaL, new Q[] { 2, -1, -7, Q.F(-1, 3) }, Q.F(-2, 5), Q.F(3, 2), half), (etaL, new Q[] { Q.F(3, 5), -4, Q.F(-1, 2), -9 }, 2, Q.F(1, 4), Q.F(1, 3)),
    (etaL, new Q[] { 1, 2, 3, 5 }, Q.F(1, 2), 1, Q.F(1, 5)), (etaL, new Q[] { -3, Q.F(-1, 2), -2, -1 }, Q.F(3, 4), 2, 1),
};
for (int i = 0; i < offPts.Length; i++)
{
    var pt = offPts[i]; int ch = i % 2 == 0 ? 1 : 2; int ii = i;
    jobs.Add(($"roff|{ii}", () => An.Run($"rational point off the slice d=({string.Join(",", pt.d)}), K={pt.K}, L={pt.L}, lam={pt.lam}; {SigName(pt.eta)}; chart {ch}", RatPar(pt.eta, pt.d, pt.K, pt.L, pt.lam, ch), false, true, true, Chiral)));
}
var results = new object[jobs.Count];
Parallel.For(0, jobs.Count, PO, i => { results[i] = jobs[i].run(); });
Out<P> GP(string key) => (Out<P>)results[jobs.FindIndex(j => j.key == key)];
Out<Rq> GR(string key) => (Out<Rq>)results[jobs.FindIndex(j => j.key == key)];
var sliceRuns = new[] { "slice|E|1", "slice|E|2", "slice|L|1", "slice|L|2" }.Select(GP).ToArray();
var offRuns = new[] { "off|E|1", "off|E|2", "off|L|1", "off|L|2" }.Select(GP).ToArray();
var ratSlice = jobs.Where(j => j.key.StartsWith("rslice")).Select(j => GR(j.key)).ToArray();
var ratOff = jobs.Where(j => j.key.StartsWith("roff")).Select(j => GR(j.key)).ToArray();
Console.WriteLine($"geometry runs done ({rep.Clock.Elapsed.TotalSeconds:F1}s): " + string.Join("; ", sliceRuns.Concat(offRuns).Select(o => $"{o.Label.Split(';')[0]}/{(o.Eta[1] > 0 ? "E" : "L")}/chart {o.Chart}: {o.Seconds:F1}s")));
tables["geometryRunSeconds"] = sliceRuns.Concat(offRuns).Select(o => new Dictionary<string, object> { ["run"] = o.Label, ["seconds"] = Math.Round(o.Seconds, 1) }).ToList();

// closed forms in the parameter ring
P u = pK * pL * pSinv;                                             // u = L/rho^2 = K L / s
P Cc = (P)Q.F(-5, 2) * ((P)18 * pLam - 5) * pW;                    // phase652's C(lam) = -5(18 lam - 5)/(2(4 lam - 1))
P aP = (P)Q.F(3, 2) * ((P)15 * pLam - 4) * pW, bP = (P)Q.F(5, 2) * ((P)7 * pLam - 2) * pW;
P flatH = (P)Q.F(1, 4) * pW * pLinv, flat9 = (P)Q.F(-5, 4) * pLinv;
var S0 = sliceRuns[0];
P GH = S0.CH - (P)half * S0.Scal, Gtr = S0.C1 - (P)half * S0.Scal, G9 = S0.C9 - (P)half * S0.Scal;

// =====================================================================================================================
// B. structure
// =====================================================================================================================
{
    bool charts = sliceRuns.Concat(offRuns).All(o => o.BaseConnectionIsLeviCivita && o.BaseCurvatureIsK) && ratSlice.Concat(ratOff).All(o => o.BaseConnectionIsLeviCivita && o.BaseCurvatureIsK);
    rep.Check("B1-the-total-metric-sees-the-section-only-through-its-connection-and-a-rescaled-section-has-the-same-connection", charts,
        $"[proved + machine-checked] (i) By its definition g_tot contains the section only inside D, i.e. only through the connection coefficients; the code builds g_tot from the coefficients alone. (ii) The coefficients used in both charts are the Levi-Civita connection of the chart metric (symmetric; nabla of the metric vanishes to the order that enters the 2-jet) and their curvature at the origin is R^r_smn = K (d^r_m eta_sn - d^r_n eta_sm), for symbolic K, both base signatures, both charts, and at every rational point: {charts}. (iii) nabla(c gimel) = c nabla(gimel) = 0 and the connection stays symmetric, so by uniqueness c gimel has the SAME Levi-Civita connection. Hence the total spaces built from the round metrics of all radii are one and the same pseudo-Riemannian manifold: the radius r is NOT a parameter of (Y, g_tot). The point s * round_r of the fibre is the round metric of squared radius rho^2 = s r^2 = s/K; only rho^2 can appear.");
    bool hom = true; int termsSeen = 0;
    foreach (var o in sliceRuns) foreach (var x in new[] { o.CH, o.C1, o.C9, o.Scal })
            foreach (var (e, _) in (x * pL).Terms()) { termsSeen++; if (e[P.FS] != -e[P.FK] || e[P.FL] != e[P.FK] || e[P.FK] < 0 || Enumerable.Range(1, 4).Any(i => e[i] != 0)) hom = false; }
    bool homOff = true;
    foreach (var o in offRuns) foreach (var x in o.HDiag.Append(o.Scal))
            foreach (var (e, _) in (x * pL).Terms()) { termsSeen++; if (e[P.FL] != e[P.FK] || e[P.FK] < 0 || e[1] + e[2] + e[3] + e[4] != -e[P.FK] || e[P.FS] != 0) homOff = false; }
    rep.Check("B2-only-rho-squared-appears-with-the-single-combination-u-equal-L-over-rho-squared", hom && homOff,
        $"[exact, on the symbolic results; scaling argument by hand] every term of L*(Ric/g on the three blocks) and of L*R on the slice has equal powers of K and L and the opposite power of s, in both charts and both base signatures: {hom}; off the slice every term of L*R and of L*(horizontal Ricci) has equal powers of K and L and total degree -(that power) in the eigenvalues d_i: {homOff} ({termsSeen} terms inspected). So the invariants are (1/L) times functions of u = K L/s = L/rho^2 and lam (on the slice), of K L f^-1 and lam (off it). By hand: the fibre dilation g -> c g pulls g_tot(L) back to c * g_tot(L/c).");
    var dRds = S0.Scal - S0.Scal.Sub(P.FS, 2);
    bool shape = !(offRuns[0].Scal - offRuns[0].Scal.Sub(P.FD, 2)).IsZero;
    rep.Check("B3-the-total-space-is-not-homogeneous-it-is-of-cohomogeneity-four-under-the-rotation-group", !dRds.IsZero && shape,
        $"[exact + standard argument] the scalar curvature is not constant: R(s) - R(2) = {dRds} is not zero, and off the slice R depends on the individual eigenvalues: {shape}. So no group of isometries is transitive (for K != 0). The rotation group SO(5) of the sphere acts by isometries (it preserves the connection); its orbits have dimension 10 = dim SO(5) at a point with four distinct eigenvalues of f (finite stabiliser), so the orbit space has dimension 4, parametrised by the eigenvalues of f relative to the section. [The full isometry group was not determined.] Over the flat base (K = 0) the space is the homogeneous space of phases 665-676.");
    // signatures at rational points
    var sigRows = new List<Dictionary<string, object>>(); bool sigOk = true; var seen = new SortedSet<string>();
    foreach (var o in ratSlice)
    {
        var g0 = new Q[N, N]; for (int A = 0; A < N; A++) for (int B = 0; B < N; B++) g0[A, B] = o.G0[A, B].V;
        var tot = Lin.Inertia(g0); int fp = 0, fn = 0; for (int a2 = n; a2 < N; a2++) { if (o.Gram[a2].V.Sign > 0) fp++; else fn++; }
        int gp = o.Gram.Count(x => x.V.Sign > 0); if (gp != tot.Pos || tot.Zero != 0) sigOk = false;
        var (om2, _, _, _, _, _, _) = ((Q, bool, Q?, bool, bool, bool, int))o.Extra!;
        var pt = slicePts[Array.IndexOf(ratSlice, o) % slicePts.Length];
        bool euclid = o.Eta[1] > 0; bool lamBig = pt.lam > Q.F(1, 4); bool Lpos = pt.L.Sign > 0;
        (int, int) expectFibre = euclid ? (lamBig ? (9, 1) : (10, 0)) : (lamBig ? (6, 4) : (7, 3)); if (!Lpos) expectFibre = (expectFibre.Item2, expectFibre.Item1);
        if ((fp, fn) != expectFibre) sigOk = false;
        if (om2.Sign != (tot.Neg % 2 == 1 ? 1 : -1)) sigOk = false;
        seen.Add($"({tot.Pos},{tot.Neg}): Omega^2 {(om2.Sign > 0 ? "> 0" : "< 0")}");
        sigRows.Add(new Dictionary<string, object> { ["point"] = o.Label, ["fibreSignature"] = $"({fp},{fn})", ["totalSignature"] = $"({tot.Pos},{tot.Neg})", ["omegaSquared"] = om2.ToString(), ["omegaSquaredSign"] = om2.Sign });
    }
    tables["signaturesAndVolumeElementAtRationalSlicePoints"] = sigRows; tables["signatureClassesSeen"] = seen.ToList();
    rep.Check("B4-fibre-and-total-signatures", sigOk && seen.Count == 5,
        $"[exact inertia at {ratSlice.Length} rational slice points] fibre signature at a slice point over the Euclidean base: (10,0) for lam < 1/4 and (9,1) for lam > 1/4 (L > 0), total (14,0) and (13,1); over the Lorentzian base: (7,3) and (6,4), total (8,6) and (7,7); L < 0 exchanges the two fibre entries ((4,10) at lam = 0, L < 0 over either base). The inertia of the 14 x 14 metric agrees with the signs of the orthogonal frame at every point, and the sign of Omega^2 is that of -prod(g) (positive exactly when the number of negative directions is odd): {sigOk}. Classes met: {string.Join("; ", seen)}. Table 'signaturesAndVolumeElementAtRationalSlicePoints'.");
}

// =====================================================================================================================
// C. Ricci and Einstein tensors
// =====================================================================================================================
{
    bool infra = sliceRuns.Concat(offRuns).All(o => o.InverseVerified && o.FrameOrthogonal) && ratSlice.Concat(ratOff).All(o => o.InverseVerified && o.FrameOrthogonal && o.RiemannSymmetries) && sliceRuns.All(o => o.RiemannSymmetries) && offRuns.All(o => o.RiemannSymmetries);
    rep.Check("C0-inverse-metric-orthogonal-frame-and-curvature-symmetries-verified-in-every-run", infra,
        $"[exact] in each of the {jobs.Count} runs the closed-form inverse of the metric at the point multiplies the metric to the identity and the frame (4 horizontal, 6 off-diagonal, 3 traceless diagonal, trace) is orthogonal with the closed-form inverse Gram; the Riemann tensor in the frame has the pair symmetries and satisfies the first Bianchi identity: {infra}.");
    bool blocks = sliceRuns.All(o => o.BlockScalar);
    bool vals = sliceRuns.All(o => o.CH == flatH + (P)3 * pK * pSinv && o.C1 == flatH && o.C9 == flat9);
    bool chartsAgree = sliceRuns[0].CH == sliceRuns[1].CH && sliceRuns[0].C1 == sliceRuns[1].C1 && sliceRuns[0].C9 == sliceRuns[1].C9 && sliceRuns[0].Scal == sliceRuns[1].Scal
        && sliceRuns[2].CH == sliceRuns[3].CH && sliceRuns[2].C1 == sliceRuns[3].C1 && sliceRuns[2].C9 == sliceRuns[3].C9 && sliceRuns[2].Scal == sliceRuns[3].Scal;
    tables["sliceRicci"] = sliceRuns.Select(o => new Dictionary<string, object> { ["run"] = o.Label, ["ricciOverMetricHorizontal4"] = o.CH.ToString(), ["ricciOverMetricTrace"] = o.C1.ToString(), ["ricciOverMetricTraceless9"] = o.C9.ToString(), ["scalarCurvature"] = o.Scal.ToString(), ["blockScalarWithZeroMixedBlocks"] = o.BlockScalar }).ToList();
    rep.Check("C1-ricci-on-the-conformal-slice-is-block-scalar-with-the-stated-eigenvalues", blocks && vals && chartsAgree,
        $"[exact identity in s, K, L, lam (W = 1/(4 lam - 1)); two charts; Euclidean base] at g = s * (section) the mixed Ricci tensor is a multiple of the identity on each of the three blocks 4 + 1 + 9 and all mixed blocks vanish: {blocks}. Eigenvalues Ric/g: horizontal (4): {S0.CH}; trace (1): {S0.C1}; traceless (9): {S0.C9}; i.e. 1/(4L(4 lam - 1)) + 3K/s, 1/(4L(4 lam - 1)), -5/(4L): {vals}. The two charts agree: {chartsAgree}. Horizontal and trace separate by 3K/s = 3/rho^2. Table 'sliceRicci'.");
    bool scal = sliceRuns.All(o => o.Scal == (P)12 * pK * pSinv + Cc * pLinv);
    bool noK2 = sliceRuns.All(o => new[] { o.CH, o.C1, o.C9, o.Scal }.All(x => x.Terms().All(t => t.e[P.FK] <= 1)));
    bool ein = GH * pL == aP - (P)3 * u && Gtr * pL == aP - (P)6 * u && G9 * pL == bP - (P)6 * u;
    bool ab = aP == (P)Q.F(1, 4) * pW - (P)half * Cc && bP == (P)Q.F(-5, 4) - (P)half * Cc && aP == (P)Q.F(45, 8) - (P)Q.F(3, 8) * pW && bP == (P)Q.F(35, 8) - (P)Q.F(5, 8) * pW;
    Q[] At(Q l) => new Q[] { 1, 1, 1, 1, 1, 1, 1, l };
    bool abHalf = aP.Eval(At(half)) == Q.F(21, 4) && bP.Eval(At(half)) == Q.F(15, 4);
    tables["einsteinEigenvaluesOnTheSlice"] = new Dictionary<string, object> { ["G_H"] = GH.ToString(), ["G_tr"] = Gtr.ToString(), ["G_9"] = G9.ToString(), ["a"] = aP.ToString(), ["b"] = bP.ToString(), ["C"] = Cc.ToString(), ["note"] = "W = 1/(4 lam - 1); G = Ric/g - R/2; G_H = (a - 3u)/L, G_tr = (a - 6u)/L, G_9 = (b - 6u)/L, u = K L/s = L/rho^2" };
    rep.Check("C2-scalar-curvature-and-einstein-eigenvalues-on-the-slice", scal && noK2 && ein && ab && abHalf,
        $"[exact identity] R = 12K/s + C(lam)/L with phase652's C = -5(18 lam - 5)/(2(4 lam - 1)) = {Cc}: {scal}; no term quadratic in K anywhere on the slice: {noK2}. Einstein eigenvalues G = Ric/g - R/2: G_H = (a - 3u)/L, G_tr = (a - 6u)/L, G_9 = (b - 6u)/L with u = K L/s = L/rho^2: {ein}; a = 3(15 lam - 4)/(2(4 lam - 1)) = {aP} = 1/(4(4 lam - 1)) - C/2, b = 5(7 lam - 2)/(2(4 lam - 1)) = {bP} = -5/4 - C/2: {ab}; a = 21/4, b = 15/4 at lam = 1/2: {abHalf}.");
    bool flat = sliceRuns.All(o => o.CH.Sub(P.FK, 0) == flatH && o.C1.Sub(P.FK, 0) == flatH && o.C9.Sub(P.FK, 0) == flat9 && o.Scal.Sub(P.FK, 0) == Cc * pLinv)
        && offRuns.All(o => o.HDiag.All(h => h.Sub(P.FK, 0) == flatH) && o.Scal.Sub(P.FK, 0) == Cc * pLinv);
    rep.Check("C3-the-flat-limit-reproduces-phase665", flat,
        $"[exact] at K = 0 the three eigenvalues are 1/(4L(4 lam - 1)), 1/(4L(4 lam - 1)), -5/(4L) and R = C/L, at every fibre point (on the slice and symbolically in the four eigenvalues): {flat}. These are the values recorded in phase665 (its STUDY.md, results item 2: Ric/g = -1/(4Lw) on the horizontal block and the fibre trace direction, -(n+1)/(4L) on the traceless directions, w = 1 - 4 lam, n = 4; scalar curvature C(lam)/L). The comparison is with the recorded formulas; phase665's program is not re-run here.");
    // off the slice: symbolic in the four eigenvalues
    bool offR = true, offH = true, offZero = offRuns.All(o => o.HOffZero && o.MixedZero), offCharts = true; var offRows = new List<Dictionary<string, object>>();
    foreach (var o in offRuns)
    {
        P t1 = default, t2 = default; for (int i = 0; i < n; i++) { t1 += (P)o.Eta[i] * P.D(i, -1); t2 += P.D(i, -2); }
        P expR = Cc * pLinv + (P)3 * pK * t1 - pL * pK * pK * ((P)4 * t2 - t1 * t1);
        if (o.Scal != expR) offR = false;
        for (int i = 0; i < n; i++)
        {
            P sq = default; for (int j = 0; j < n; j++) if (j != i) { P df = (P)o.Eta[i] * P.D(i, -1) - (P)o.Eta[j] * P.D(j, -1); sq += df * df; }
            if (o.HDiag[i] != flatH + (P)3 * pK * (P)o.Eta[i] * P.D(i, -1) - pL * pK * pK * sq) offH = false;
        }
        offRows.Add(new Dictionary<string, object> { ["run"] = o.Label, ["scalarCurvature"] = o.Scal.ToString(), ["horizontalRicciDiagonal"] = o.HDiag.Select(h => h.ToString()).ToArray(), ["verticalBlockTrace"] = o.VerticalTrace.ToString(), ["ricciMixedEigenvaluesInTheFrame"] = o.RicMixedDiag.Select(h => h.ToString()).ToArray(), ["offDiagonalHorizontalAndMixedEntriesZero"] = o.HOffZero && o.MixedZero });
    }
    offCharts = offRuns[0].Scal == offRuns[1].Scal && offRuns[2].Scal == offRuns[3].Scal && Enumerable.Range(0, n).All(i => offRuns[0].HDiag[i] == offRuns[1].HDiag[i] && offRuns[2].HDiag[i] == offRuns[3].HDiag[i]);
    tables["offSliceSymbolic"] = offRows;
    rep.Check("C4-scalar-curvature-off-the-slice-closed-form-as-an-identity-in-the-four-eigenvalues", offR && offCharts,
        $"[exact identity in d_1..d_4, K, L, lam; two charts; both base signatures; with the isotropy argument: PROVED for every fibre point] at the fibre point diag(d_i) in a section-orthonormal frame: R = C/L + 3K tr(f^-1) - L K^2 (4 tr f^-2 - (tr f^-1)^2), with the traces taken with the section metric (tr f^-1 = sum eta_i/d_i, tr f^-2 = sum 1/d_i^2): {offR}; charts agree: {offCharts}. The isometries of the section fixing the base point act on the fibre by conjugation and preserve g_tot; over the Euclidean base every symmetric f is diagonal in some orthonormal frame, so the formula holds at EVERY fibre point; over the Lorentzian base the diagonalisable points contain an open set and both sides are rational functions of f, so it holds wherever both are defined. The term quadratic in K vanishes exactly on the conformal slice (4 tr f^-2 = (tr f^-1)^2 iff all eta_i/d_i are equal, by the Cauchy-Schwarz inequality, for real d_i). The exploration had this formula at one symbolic family and three rational points. Table 'offSliceSymbolic'.");
    // the whole Ricci tensor at diagonal points, in the orthogonal frame
    bool offFull = true, offFrameDiag = offRuns.All(o => o.E3aDone && o.EinsteinFrameDiagonal);
    foreach (var o in offRuns)
    {
        P X(int i) => (P)o.Eta[i] * P.D(i, -1);
        int a = n;
        for (int i = 0; i < n; i++) if (o.RicMixedDiag[i] != o.HDiag[i]) offFull = false;
        for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) { P df = X(i) - X(j); if (o.RicMixedDiag[a++] != flat9 + pL * pK * pK * df * df) offFull = false; }
        for (int k = 0; k < 3; k++) if (o.RicMixedDiag[a++] != flat9) offFull = false;
        if (o.RicMixedDiag[a] != flatH) offFull = false;
    }
    rep.Check("C5-the-whole-ricci-tensor-off-the-slice-in-closed-form", offH && offZero && offFull && offFrameDiag,
        $"[exact identity at diagonal points, both charts, both base signatures; NEW relative to the exploration; by the isotropy argument of C4 this gives the Ricci tensor at every fibre point over the Euclidean base] with x_i = eta_i/d_i: the Ricci tensor at diag(d_i) is diagonal in the orthogonal frame (4 horizontal, 6 off-diagonal fibre directions, 3 traceless diagonal, trace): {offFrameDiag}, with mixed eigenvalues: horizontal i: 1/(4L(4 lam - 1)) + 3K x_i - L K^2 sum_(j != i) (x_i - x_j)^2: {offH}; off-diagonal fibre direction (i,j): -5/(4L) + L K^2 (x_i - x_j)^2; traceless diagonal (3): -5/(4L); trace: 1/(4L(4 lam - 1)): {offFull}; in the coordinate basis the off-diagonal horizontal and all mixed horizontal-vertical entries vanish: {offZero}. So the term quadratic in K sits only in the horizontal directions and in the six fibre directions that rotate the eigenframe of f, and vanishes exactly on the slice. Consequence: at no fibre point over the Euclidean base do all fourteen Einstein eigenvalues vanish when K != 0: equality of the (i,j) and traceless-diagonal eigenvalues forces x_i = x_j for all pairs, i.e. the slice, where G_H - G_tr = 3K/s.");
    // the exploration's family and point
    var RE = offRuns[0].Scal; P q4 = P.D(3), q4i = P.D(3, -1);
    var fam = RE.Sub(P.FD, 1).Sub(P.FD + 1, 1).Sub(P.FD + 2, 1);
    bool famOk = fam == Cc * pLinv + (P)3 * pK * ((P)3 + q4i) - (P)3 * pL * pK * pK * ((P)1 - (P)2 * q4i + q4i * q4i);
    var h0 = offRuns[0].HDiag[0].Sub(P.FD, 1).Sub(P.FD + 1, 1).Sub(P.FD + 2, 1); var h3 = offRuns[0].HDiag[3].Sub(P.FD, 1).Sub(P.FD + 1, 1).Sub(P.FD + 2, 1);
    P qm = ((P)1 - (P)2 * q4i + q4i * q4i);
    bool famH = h0 == flatH + (P)3 * pK - pL * pK * pK * qm && h3 == flatH + (P)3 * pK * q4i - (P)3 * pL * pK * pK * qm;
    var pt1235 = RE.Sub(P.FD, 1).Sub(P.FD + 1, 2).Sub(P.FD + 2, 3).Sub(P.FD + 3, 5);
    bool ptOk = pt1235 == Cc * pLinv + (P)Q.F(61, 10) * pK - (P)Q.F(147, 100) * pL * pK * pK;
    rep.Check("C6-the-exploration-s-off-slice-family-and-point-are-reproduced", famOk && famH && ptOk,
        $"[exact] specialising the symbolic result: at diag(1,1,1,q), R = C/L + 3K(3q + 1)/q - 3 L K^2 (q - 1)^2/q^2: {famOk}; horizontal entries Ric^0_0 and Ric^3_3 equal the exploration's printed expressions (rewritten as 1/(4L(4 lam - 1)) + 3K - L K^2 (q-1)^2/q^2 and 1/(4L(4 lam - 1)) + 3K/q - 3 L K^2 (q-1)^2/q^2): {famH}; at diag(1,2,3,5), R = C/L + (61/10) K - (147/100) L K^2: {ptOk}.");
    // independent rational runs against the symbolic results
    int cmp = 0; bool rs = true;
    for (int i = 0; i < ratSlice.Length; i++)
    {
        var o = ratSlice[i]; var pt = slicePts[i % slicePts.Length]; var sym = sliceRuns.First(x => x.Eta[1] == o.Eta[1] && x.Chart == o.Chart);
        var v = new Q[] { pt.s, 1, 1, 1, 1, pt.L, pt.K, pt.lam };
        if (!o.BlockScalar || sym.CH.Eval(v) != o.CH.V || sym.C1.Eval(v) != o.C1.V || sym.C9.Eval(v) != o.C9.V || sym.Scal.Eval(v) != o.Scal.V) rs = false; cmp += 4;
    }
    for (int i = 0; i < ratOff.Length; i++)
    {
        var o = ratOff[i]; var pt = offPts[i]; var sym = offRuns.First(x => x.Eta[1] == o.Eta[1] && x.Chart == 1);
        var v = new Q[] { 1, pt.d[0], pt.d[1], pt.d[2], pt.d[3], pt.L, pt.K, pt.lam };
        if (sym.Scal.Eval(v) != o.Scal.V || !o.HOffZero || !o.MixedZero) rs = false; cmp++;
        for (int k = 0; k < n; k++) { if (sym.HDiag[k].Eval(v) != o.HDiag[k].V) rs = false; cmp++; }
    }
    // the exploration's printed Einstein eigenvalues at its six slice points
    var printed = new (Q, Q, Q)[] { (Q.F(17, 4), Q.F(13, 4), Q.F(7, 4)), (Q.F(-49, 10), Q.F(-133, 10), Q.F(-143, 10)), (Q.F(111, 20), Q.F(117, 20), Q.F(87, 20)), (7, Q.F(13, 2), Q.F(13, 2)), (-6, -9, Q.F(-17, 2)), (Q.F(-45, 4), -27, -29) };
    bool printedOk = true; var einRows = new List<Dictionary<string, object>>();
    for (int i = 0; i < ratSlice.Length; i++)
    {
        var o = ratSlice[i]; Q r2 = o.Scal.V * half; var g3 = (o.CH.V - r2, o.C1.V - r2, o.C9.V - r2); int pi = i % slicePts.Length;
        if (pi < 6 && g3 != printed[pi]) printedOk = false;
        einRows.Add(new Dictionary<string, object> { ["point"] = o.Label, ["G_H"] = g3.Item1.ToString(), ["G_tr"] = g3.Item2.ToString(), ["G_9"] = g3.Item3.ToString() });
    }
    tables["einsteinEigenvaluesAtRationalSlicePoints"] = einRows;
    rep.Check("C7-independent-rational-runs-agree-with-the-symbolic-identities", rs && printedOk,
        $"[exact; the same construction run over the rationals, which does not use the normal form of the parameter ring] at {ratSlice.Length} rational slice runs ({slicePts.Length} parameter points, two base signatures, charts alternating) and {ratOff.Length} rational points off the slice, the directly computed block eigenvalues, scalar curvature and horizontal Ricci entries equal the symbolic expressions evaluated there ({cmp} comparisons): {rs}. The Einstein eigenvalues at the exploration's six slice points equal its printed values (17/4, 13/4, 7/4; -49/10, -133/10, -143/10; 111/20, 117/20, 87/20; 7, 13/2, 13/2; -6, -9, -17/2; -45/4, -27, -29), in both base signatures: {printedOk}.");
}

// =====================================================================================================================
// D. displacement
// =====================================================================================================================
Q[] Lv(Q l) => new Q[] { 1, 1, 1, 1, 1, 1, 1, l };
{
    bool symE3 = sliceRuns.All(o => o.E3aDone && o.E3aOk && o.EinsteinFrameDiagonal) && offRuns.All(o => o.E3aDone && o.E3aOk);
    bool ratE3 = ratSlice.Concat(ratOff).All(o => o.E3aDone && o.E3aOk); int offDiagEin = ratOff.Count(o => !o.EinsteinFrameDiagonal);
    bool sliceEig = sliceRuns.All(o => Enumerable.Range(0, N).All(j => o.EinsteinMixedDiag[j] == (j < n ? o.CH : j < 13 ? o.C9 : o.C1) - (P)half * o.Scal));
    rep.Check("D1-the-displacement-identity-on-the-computed-curvature", symE3 && ratE3 && sliceEig,
        $"[exact; identity in the parameter ring] with F_ab = (1/4) R_cdab Gamma^c Gamma^d the curvature of the Levi-Civita spin connection of g_tot and E3A(w)_j = - sum_(a<b) {{Gamma_jab, w^ab}}: E3A(F_B)_j = -(Ric - R g/2)_j^k Gamma_k for all 14 legs, (i) as an identity in s, K, L, lam on the slice, two charts and both base signatures, where it reads E3A(F_B)_j = -G_block(j) Gamma_j: {sliceRuns.All(o => o.E3aOk)} and {sliceEig}; (ii) as an identity in d_1..d_4, K, L, lam off the slice (two charts, both base signatures), where the Einstein tensor is diagonal in the frame but not block scalar: {offRuns.All(o => o.E3aOk)}; (iii) at {ratSlice.Length + ratOff.Length} rational points (all five signature classes): {ratE3}. The exploration had 12 rational members.");
}
{
    // the grading argument on the whole algebra, for a unit Gram of each signature class
    var classes = new (string name, int negMask)[]
    {
        ("(13,1)", 1 << 13), ("(7,7)", 0b10_0000_0111_1110), ("(14,0)", 0), ("(8,6)", 0b00_0000_0111_1110), ("(4,10)", 0b11_1111_1111_0000),
    };
    var rows = new List<Dictionary<string, object>>(); bool allOk = true, signs = true; long cases = 0;
    foreach (var (name, negMask) in classes)
    {
        var ch = new Charge(negMask); var r = ch.Verify(PO, 1024); allOk &= r.All; cases += r.TripleMonomialCases;
        if (name != $"({ch.Pos},{ch.Neg})") signs = false;
        bool expectPositive = name is "(13,1)" or "(7,7)"; if ((ch.Omega2 > 0) != expectPositive) signs = false;
        rows.Add(new Dictionary<string, object>
        {
            ["signature"] = name, ["omegaSquared"] = ch.Omega2, ["normalisedVolumeElement"] = ch.Omega2 > 0 ? "real (c = 1)" : "not real (c^2 = -1): the chiral factor 1 + s Omega^ is complex",
            ["omegaGradedCommutation"] = r.OmegaGraded, ["bivectorsCommuteWithOmega"] = r.BivectorsCommute, ["chiralFactorProducts"] = r.NsProducts, ["evenInputGoesToChargeS"] = r.EvenInputGoesToChargeS,
            ["oddInputGoesToEven"] = r.OddInputGoesToEven, ["chargeSInputAnnihilated"] = r.ChargeSInputAnnihilated, ["swapRule"] = r.SwapRule, ["productOfTwoChargeSElementsVanishes"] = r.ProductOfTwoChargeSVanishes,
            ["tripleTimesMonomialCases"] = r.TripleMonomialCases, ["pairProducts"] = r.PairProducts,
        });
    }
    tables["gradingArgumentBySignatureClass"] = rows;
    rep.Check("D2-the-charge-grading-argument-is-algebraic-and-background-independent", allOk && signs,
        $"[exact, on the whole algebra: every one of the 16384 monomials, every one of the 364 index triples, both signs; {cases} cases over five unit Grams; coefficients in Z[c]/(c^2 - Omega^2)] For the Clifford algebra of a unit Gram of signature (13,1), (7,7), (14,0), (8,6), (4,10): (1) Omega e_I = (-1)^|I| e_I Omega, so Omega anticommutes with the generators, commutes with every bivector (hence with any spin connection: Omega is parallel and d_B preserves the grading) and is central on the even part; (2) with N_s = c + s Omega, c^2 = Omega^2: N_s N_-s = 0, Omega N_s = s c N_s, N_s^2 = 2c N_s; (3) for A = N_s Gamma_jab and every monomial e_I: A e_I + e_I A is odd of charge s when I is even, even when I is odd, and A w = w A = 0 for the charge-s input w = N_s e_I; (4) e_I N_s = N_-s e_I for odd I; (5) (N_s e_I)(N_s e_J) = 0 for odd I, J (all 8192 odd I against 1024 pseudo-random odd J per sign; the general statement follows from (2) and (4)). All hold in all five classes: {allOk}. Any real diagonal Gram of a given signature is carried to the unit Gram by rescaling the generators, so these are statements about every metric of that signature: nothing in phase672's argument uses the flat base. Consequence, as in phase672: for kappa != 0 the equation n_E O_s(F_B + d_B T + [T,T]) + kappa T = 0, O_s built with the chiral factor (1 + s Omega^), forces T_(-s) = 0, then T_0 = 0, then T = -(n_E/kappa) O_s(F_B). Omega^2 = -prod(g) is +1 for (13,1) and (7,7) and -1 for (14,0), (8,6), (4,10): {signs}; in the latter three Omega^ = Omega/c is not real, the identities hold only formally with c^2 = -1, and the chirally projected member is a complex equation. The lecture's Euclidean setting with a definite fibre, (14,0), is of that kind. Table 'gradingArgumentBySignatureClass'.");
}
{
    var rows = new List<Dictionary<string, object>>(); bool ok = true; int squarePoints = 0, negPoints = 0, nonSquare = 0;
    foreach (var o in ratSlice.Concat(ratOff))
    {
        var (om2, anti, c, osOk, prodZero, tNonZero, members) = ((Q, bool, Q?, bool, bool, bool, int))o.Extra!;
        if (!anti) ok = false;
        if (c != null) { squarePoints++; if (!osOk || !prodZero || !tNonZero || members != 2) ok = false; } else if (om2.Sign < 0) negPoints++; else nonSquare++;
        rows.Add(new Dictionary<string, object> { ["point"] = o.Label, ["omegaSquared"] = om2.ToString(), ["rationalSquareRoot"] = c?.ToString() ?? (om2.Sign < 0 ? "none (negative)" : "none (not a rational square)"), ["projectedMemberChecked"] = c != null, ["OsOfCurvatureEqualsMinusChiralFactorTimesEinstein"] = c != null && osOk, ["allProductsTaTbVanish"] = c != null && prodZero });
    }
    tables["chirallyProjectedMemberAtRationalPoints"] = rows;
    rep.Check("D3-the-chirally-projected-member-on-the-computed-curvature", ok && squarePoints >= 4,
        $"[exact at the {squarePoints} rational points (of {rows.Count}) where Omega^2 is the square of a positive rational number; both signs s] computed from the definition with the factor (1 + s Omega^) inside both products: O_s(F_B)_j = -(1 + s Omega^) (Ric - R g/2)_j^k Gamma_k; the field T_j = -(n_E/kappa) O_s(F_B)_j (n_E = 1, kappa = 3/2 in the check) is non-zero on every leg and all 196 products T_a T_b vanish, so [T_a,T_b] = 0; with D2 (O_s annihilates the charge-s two-form d_B T) the equation n_E O_s(F_B + d_B T + [T,T]) + kappa T = 0 is solved: {ok}. On the slice: T_j = (n_E/kappa)(1 + s Omega^) G_block(j) Gamma_j. d_B T itself was not computed (it is annihilated in any case, by D2). {negPoints} points have Omega^2 < 0 (no real projector) and {nonSquare} have Omega^2 > 0 not a rational square (the member is real there but was not formed in rational arithmetic). Omega anticommutes with all 14 frame generators at every point. Table 'chirallyProjectedMemberAtRationalPoints'.");
}
{
    // the crux and the zeros
    bool limit = GH.Sub(P.FK, 0) == aP * pLinv && Gtr.Sub(P.FK, 0) == aP * pLinv && G9.Sub(P.FK, 0) == bP * pLinv;
    bool onlyCorrection = (GH - aP * pLinv) == -(P)3 * pK * pSinv && (Gtr - aP * pLinv) == -(P)6 * pK * pSinv && (G9 - bP * pLinv) == -(P)6 * pK * pSinv;
    bool never = (P)5 * aP - (P)3 * bP == (P)15;
    Q a415 = aP.Eval(Lv(Q.F(4, 15))), b415 = bP.Eval(Lv(Q.F(4, 15))), a27 = aP.Eval(Lv(Q.F(2, 7))), b27 = bP.Eval(Lv(Q.F(2, 7)));
    bool special = a415.IsZero && b415 == -5 && b27.IsZero && a27 == 3;
    rep.Check("D4-the-displacement-does-not-vanish-as-the-sphere-is-inflated", limit && onlyCorrection && never && special,
        $"[exact identity + one-line proof] G_H - a/L = -3K/s, G_tr - a/L = -6K/s, G_9 - b/L = -6K/s: {onlyCorrection}. As rho^2 = s/K -> infinity at fixed L and lam the three eigenvalues tend to (a/L, a/L, b/L), the flat-base values of phase665: {limit}; only the correction of order 1/rho^2 vanishes. The limit is never zero on all legs: 5a - 3b = 15 identically in lam: {never}. So the displacement T_j = (n_E/kappa)(1 + s Omega^) G_block(j) Gamma_j of the chirally projected member tends to the flat-base value (n_E/kappa)(1 + s Omega^)(a, a, b)/L Gamma_j and NOT to zero. It could tend to zero only if L -> infinity as well (all three eigenvalues are (1/L) times functions of u = L/rho^2 and lam). ADDITION to the exploration's summary: at the single fibre parameter lam = 4/15 (> 1/4) a = {a415} and the five legs 4 + trace DO tend to zero, while the nine traceless legs stay at b/L = {b415}/L; at lam = 2/7, b = {b27} and a = {a27}: {special}.");
    bool sep = GH - Gtr == (P)3 * pK * pSinv; bool amb = aP - bP == ((P)5 * pLam - 1) * pW;
    var rows = new List<Dictionary<string, object>>(); bool zerosOk = true;
    foreach (var l0 in new[] { half, (Q)0, Q.F(1, 5), Q.F(1, 3), (Q)1, Q.F(-1, 2), Q.F(3, 10), (Q)2, Q.F(4, 15), Q.F(2, 7) })
    {
        Q a0 = aP.Eval(Lv(l0)), b0 = bP.Eval(Lv(l0));
        // G * L at u: (a - 3u, a - 6u, b - 6u); zero of each: u = a/3, a/6, b/6, i.e. rho^2/L = 3/a, 6/a, 6/b; cross-checked on the computed symbolic eigenvalues (s = 1, L = 1, K = u)
        Q?[] zu = { a0.IsZero ? null : a0 / 3, a0.IsZero ? null : a0 / 6, b0.IsZero ? null : b0 / 6 }; var res = new List<string>();
        for (int z = 0; z < 3; z++)
        {
            if (zu[z] is not Q uu) { res.Add("no zero at finite rho (the flat-base value itself vanishes)"); continue; }
            var v = new Q[] { 1, 1, 1, 1, 1, 1, uu, l0 }; Q gh = GH.Eval(v), gt = Gtr.Eval(v), g9 = G9.Eval(v);
            if (!(z == 0 ? gh : z == 1 ? gt : g9).IsZero) zerosOk = false;
            if (gh.IsZero && gt.IsZero) zerosOk = false;
            res.Add($"rho^2/L = {Q.One / uu}: (G_H, G_tr, G_9) L = ({gh}, {gt}, {g9})");
        }
        rows.Add(new Dictionary<string, object> { ["lam"] = l0.ToString(), ["a"] = a0.ToString(), ["b"] = b0.ToString(), ["zeroOfG_H"] = res[0], ["zeroOfG_tr"] = res[1], ["zeroOfG_9"] = res[2] });
    }
    tables["zerosOfTheEinsteinEigenvalues"] = rows;
    Q ah = aP.Eval(Lv(half)), bh = bP.Eval(Lv(half)); bool halfZeros = (Q)3 / ah == Q.F(4, 7) && (Q)6 / ah == Q.F(8, 7) && (Q)6 / bh == Q.F(8, 5);
    Q a5 = aP.Eval(Lv(Q.F(1, 5))), b5 = bP.Eval(Lv(Q.F(1, 5))); var v5 = new Q[] { 1, 1, 1, 1, 1, 1, a5 / 6, Q.F(1, 5) };
    bool fifth = a5 == b5 && (Q)6 / a5 == Q.F(4, 5) && Gtr.Eval(v5).IsZero && G9.Eval(v5).IsZero && GH.Eval(v5) == Q.F(15, 4);
    rep.Check("D5-zeros-of-the-individual-eigenvalues-and-no-common-zero", sep && amb && zerosOk && halfZeros && fifth,
        $"[exact] zeros of the single eigenvalues: G_H at rho^2 = 3L/a, G_tr at 6L/a, G_9 at 6L/b; at lam = 1/2: 4L/7, 8L/7, 8L/5: {halfZeros}. G_H - G_tr = 3K/s = 3/rho^2: {sep}, never zero for a curved base, so the three never vanish together and no section scale is singled out by all components. G_tr - G_9 = (a - b)/L with a - b = (5 lam - 1)/(4 lam - 1): {amb}; only at lam = 1/5 (the Einstein point of the flat-base space, phase665) do G_tr and G_9 vanish together, at rho^2 = 4L/5, leaving G_H = 15/(4L): {fifth}. Table 'zerosOfTheEinsteinEigenvalues' (ten values of lam, residual eigenvalues at each zero, checked on the computed symbolic eigenvalues): {zerosOk}.");
    rep.Check("D6-not-done-the-unprojected-anticommutator-type-member-over-the-sphere", true,
        "[NOT DONE, here or in the exploration] For the unprojected member n_E E3A(F_B + d_B T + [T,T]) + kappa T = 0 the grading argument does not apply; over the flat base phase671 needed a 216-dimensional invariant ansatz and certified root isolation. Over the sphere the isotropy is smaller (cohomogeneity 4 instead of a homogeneous space), the equation is a non-linear system of differential equations on the orbit space, and nothing was attempted. Every statement about the displacement in this study is about the chirally projected members only.");
}

// =====================================================================================================================
// E. scalar reduction
// =====================================================================================================================
{
    var allRuns = sliceRuns.Concat(offRuns).ToArray(); int nTests = allRuns.Sum(o => o.Lap.Count), nRat = ratSlice.Concat(ratOff).Sum(o => o.Lap.Count);
    bool symOk = allRuns.All(o => o.LapAllOk), ratOk = ratSlice.Concat(ratOff).All(o => o.LapAllOk);
    tables["laplacianTests"] = allRuns.Select(o => new Dictionary<string, object> { ["run"] = o.Label, ["tests"] = o.Lap.Select(t => new Dictionary<string, object> { ["function"] = t.name, ["laplacianAtThePoint"] = t.val.ToString(), ["expected"] = t.exp.ToString(), ["equal"] = t.ok }).ToList() }).ToList();
    var failing = allRuns.SelectMany(o => o.Lap.Where(t => !t.ok).Select(t => $"{o.Label}: {t.name}")).Take(6).ToArray();
    rep.Check("E1-the-laplacian-on-product-functions-reduces-as-stated", symOk && ratOk,
        $"[exact identities: symbolic on the slice (s, K, L, lam) and symbolic in d_1..d_4 off it; two charts (in which the test functions have different coordinate expressions); both base signatures; {nTests} symbolic tests, plus {nRat} at rational points] with D = det g/det(section) (D0 its value at the point) and Y an ARBITRARY 2-jet c0 + c_i x_i + c_ij x_i x_j at the base point: Lap(Y D^p) = D0^p [ -(4p^2 + 2p) c0/(L (4 lam - 1)) + sum_a 2 c_aa/d_a ], p = 1, 2 (and p = 3 on the named cases). That is: Lap(Y phi) = phi f^ab nabla_a nabla_b Y + Y (fibre operator) phi for functions phi of det g, the horizontal operator being the Hessian of the section's connection contracted with the inverse of the FIBRE POINT. Named cases: Y = 1; the first harmonic 1 - K x.x/2; x_1; x_0^2 - x_1^2; on the Euclidean base the harmonics Y_ell, ell = 0..6; on the slice also phi = tr(section^-1 g), a function that is not a function of det g: Lap = s(9 - 3W)/L and, with the first harmonic, minus 16 K. All equal: {symOk} (symbolic), {ratOk} (rational points). {(failing.Length > 0 ? "FAILING: " + string.Join(" | ", failing) : "")} Table 'laplacianTests'.");
    // tau operator
    var o1 = offRuns[0]; P D0 = P.D(0) * P.D(1) * P.D(2) * P.D(3); P D0i = P.D(0, -1) * P.D(1, -1) * P.D(2, -1) * P.D(3, -1);
    bool tau = true; var tauVals = new List<string>(); P pw = D0i;
    for (int p = 1; p <= 3; p++)
    {
        var t = o1.Lap.First(x => x.name == $"1 * D^{p}"); int sg = 4 * p;
        // (1/(4 L w)) (sg^2 + 2 sg), w = 1 - 4 lam = -1/W
        if (t.val * pw != -(P)Q.F(sg * sg + 2 * sg, 4) * pW * pLinv) tau = false; tauVals.Add($"p = {p} (exponent {sg} in tau): {t.val * pw}"); pw *= D0i;
    }
    rep.Check("E2-along-the-scale-direction-the-operator-is-second-order-with-constant-coefficients", tau,
        $"[exact on exponentials + elementary algebra] on functions of det g alone, D^p = e^(4 p tau) with tau = log s on the slice: Lap(D^p)/D^p = (sigma^2 + 2 sigma)/(4 L w), sigma = 4p, w = 1 - 4 lam, for p = 1, 2, 3 at every fibre point: {tau} ({string.Join("; ", tauVals)}). So the operator along the scale is (1/(4Lw))(d_tau^2 + 2 d_tau); writing phi = e^(-tau) chi removes the first-order term: (1/(4Lw))(d_tau^2 - 1) chi (since (sigma - 1)^2 + 2(sigma - 1) = sigma^2 - 1). For lam > 1/4, w < 0: the scale direction has the opposite sign to the nine shape directions.");
    var sE = sliceRuns[0]; var sE2 = sliceRuns[1]; bool ell = true; var ellRows = new List<string>(); P fib1 = sE.Lap.First(x => x.name == "1 * D^1").val;
    foreach (var run in new[] { sE, sE2 })
        for (int l = 0; l <= 6; l++)
        {
            var t = run.Lap.First(x => x.name == $"Y_ell({l}) * D"); P baseTerm = (t.val - fib1) * pSinv * pSinv * pSinv * pSinv;
            if (baseTerm != -(P)(l * (l + 3)) * pK * pSinv) ell = false; if (run == sE) ellRows.Add($"ell = {l}: {baseTerm}");
        }
    rep.Check("E3-on-the-slice-the-base-term-is-minus-ell-times-ell-plus-three-over-rho-squared", ell,
        $"[exact, symbolic, ell = 0..6, two charts; Euclidean base] with the exact 2-jets at the pole of the degree-ell harmonics Y_ell = Re(sqrt(K) X_5 + i sqrt(K) X_1)^ell = 1 - (ell/2) K x.x - C(ell,2) K x_1^2 + O(x^3) (restrictions of harmonic polynomials of the embedding space; value 1 at the pole): [Lap(Y_ell D) - Lap(D)]/D0 = -ell(ell+3) K/s = -ell(ell+3)/rho^2 at slice points: {ell} ({string.Join("; ", ellRows)}). The exploration tested ell = 1.");
    // off the slice: ell = 1 potential and the failure of closure for ell >= 2
    bool l1 = true, l2 = true; var cex = new List<string>();
    foreach (var o in offRuns)
    {
        P trinv = default, d0 = (P)o.Eta.Aggregate(1, (x, y) => x * y) * D0; for (int i = 0; i < n; i++) trinv += (P)o.Eta[i] * P.D(i, -1);
        for (int p = 1; p <= 3; p++)
        {
            P d0p = d0; for (int k = 1; k < p; k++) d0p *= d0;
            var t1 = o.Lap.First(x => x.name == $"Y5 * D^{p}"); var t0 = o.Lap.First(x => x.name == $"1 * D^{p}"); if (t1.val - t0.val != -pK * trinv * d0p) l1 = false;
        }
        var tc = o.Lap.First(x => x.name == "(x0^2 - x1^2) * D"); if (tc.val.IsZero || tc.val != (P)2 * (P.D(0, -1) - P.D(1, -1)) * d0) l2 = false;
        if (o.Eta[1] > 0)
            for (int l = 2; l <= 6; l++)
            {
                var t = o.Lap.First(x => x.name == $"Y_ell({l}) * D"); var t0 = o.Lap.First(x => x.name == "1 * D^1"); P pot = (t0.val - t.val) * D0i;
                if (pot != pK * ((P)l * trinv + (P)(l * (l - 1)) * P.D(1, -1))) l2 = false;
                // not symmetric in the eigenvalues: exchanging d_1 and d_2 (fields 2 and 3 of the ring) changes it
                var v1 = pot.Sub(P.FD, 1).Sub(P.FD + 1, 2).Sub(P.FD + 2, 3).Sub(P.FD + 3, 5); var v2 = pot.Sub(P.FD, 1).Sub(P.FD + 1, 3).Sub(P.FD + 2, 2).Sub(P.FD + 3, 5);
                if (v1 == v2) l2 = false; if (o.Chart == 1 && l == 2) cex.Add($"ell = 2 at diag(1,2,3,5): {v1}; at diag(1,3,2,5) (same invariants): {v2}");
            }
    }
    rep.Check("E4-the-ansatz-with-a-function-of-det-g-closes-for-ell-zero-has-the-shape-dependent-potential-K-tr-f-inverse-for-ell-one-and-does-not-close-for-ell-at-least-two", l1 && l2,
        $"[exact, symbolic in d_1..d_4; proof for ell = 1 by the Obata-type identity checked here on the 2-jet] ell = 0: Lap(phi(det g)) is again a function of det g (E2). ell = 1: nabla_a nabla_b Y = -K (section)_ab Y for the first harmonics (checked on the jet: the horizontal term is -K tr(f^-1) Y), so Lap(Y phi) = Y [fibre operator - K tr(f^-1)] phi: the exact potential is K tr(f^-1) = K sum eta_i/d_i, for p = 1, 2, 3, both charts, both base signatures: {l1}. It depends on the shape of f, not only on det f, so even for ell = 1 a function of det g alone is not an eigenfunction ansatz off the slice. ell >= 2: the Hessian of Y_ell is not a multiple of the section metric; counterexample of the exploration reproduced: Lap((x_0^2 - x_1^2) D) = 2(1/d_0 - 1/d_1) D0 at the pole, where the function itself vanishes; and for the harmonics normalised to 1 at the pole the horizontal term is -K (ell tr(f^-1) + ell(ell-1)/d_1) (the direction 1 being the one singled out by the harmonic), which is not a function of the invariants of f: {l2}. {string.Join("; ", cex)}. So for ell >= 2 the shape directions and the base harmonics couple.");
    // bound and Hessian
    P p_ = P.D(0), q_ = P.D(1), r_ = P.D(2), u_ = P.D(3);
    P lhs = p_ * p_ * p_ * p_ + q_ * q_ * q_ * q_ + r_ * r_ * r_ * r_ + u_ * u_ * u_ * u_ - (P)4 * p_ * q_ * r_ * u_;
    P e1 = p_ * p_ - q_ * q_, e2 = r_ * r_ - u_ * u_, e3 = p_ * q_ - r_ * u_; bool amgm = lhs == e1 * e1 + e2 * e2 + (P)2 * e3 * e3;
    // second-order expansion of tr((s exp(h))^-1) in the fibre coordinates h_ij
    bool hess;
    {
        var h = new Jet<P>[n, n]; for (int k = 0; k < Geo<P>.Pairs.Length; k++) { var (i, j) = Geo<P>.Pairs[k]; h[i, j] = Jet<P>.Var(n + k); h[j, i] = h[i, j]; }
        Jet<P>[,] MM(Jet<P>[,] a, Jet<P>[,] b) { var r = new Jet<P>[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { var s = new Jet<P>(); for (int k = 0; k < n; k++) s += a[i, k] * b[k, j]; r[i, j] = s; } return r; }
        var h2 = MM(h, h); var m = new Jet<P>[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[i, j] = h[i, j] + h2[i, j].Scale(half);     // exp(h) - 1 to second order
        var m2 = MM(m, m); var tr = new Jet<P>(); var trh = new Jet<P>(); var trh2 = new Jet<P>();
        for (int i = 0; i < n; i++) { tr += Jet<P>.Const(1) - m[i, i] + m2[i, i]; trh += h[i, i]; trh2 += h2[i, i]; }
        hess = (tr - (Jet<P>.Const(4) - trh + trh2.Scale(half))).IsZeroJet;
    }
    rep.Check("E5-at-fixed-determinant-the-ell-one-potential-is-bounded-below-and-confines-the-nine-shape-directions", amgm && hess,
        $"[proved: exact polynomial identity + exact second-order expansion] p^4 + q^4 + r^4 + u^4 - 4pqru = (p^2 - q^2)^2 + (r^2 - u^2)^2 + 2(pq - ru)^2: {amgm}. With 1/d_i = p_i^4 (positive definite f): tr(f^-1) >= 4 (det f)^(-1/4), with equality exactly on the conformal slice. So at fixed determinant, with rho^2 := (det f)^(1/4)/K, the ell = 1 potential K tr(f^-1) is >= 4/rho^2, its value on the slice. Along fibre geodesics f = s exp(h): tr(f^-1) = (4 - tr h + tr(h^2)/2)/s + O(h^3): {hess}; for traceless h the potential is (4 + |h|^2/2)/rho^2 + O(h^3), |h|^2 = tr(h^2) the G-norm: a harmonic well in the nine shape directions, centred on the slice. NEW relative to the flat base (where the potential is absent). For the Lorentzian base f is indefinite relative to the section and the inequality is not claimed.");
    rep.Check("E6-no-well-along-the-scale-no-finite-singular-point-no-discrete-levels-from-the-base-curvature", ell && tau,
        "[proved from E2-E3 for ell = 0 and for the slice-restricted equation; the statement about the full coupled problem for ell >= 1 is INFERRED] On the slice the reduced equation in tau = log s is (1/(4Lw))(chi'' - chi) - ell(ell+3) K e^(-tau) chi = E chi: the base curvature enters through the single term e^(-tau), which is strictly monotone in tau: its derivative never vanishes, so there is no well and no barrier along the scale direction, the only singular points are tau -> +-infinity, and K is removed by the shift tau -> tau + log K (r is absorbed: B1). By inspection it is of the same modified-Bessel type as the reduced equation of phase676, with ell(ell+3) K standing where the squared base momentum stood there; as there, nothing discrete arises without an added boundary condition (not re-derived here). Since r is not a parameter of the total space, any level produced by any added condition would be a pure number (depending on lam and on the harmonic label) divided by L.");
    rep.Check("E7-hand-estimate-and-inference-labelled", true,
        "[HAND ESTIMATE, not machine-checked] transverse spacing of the shape oscillator for ell = 1: operator -(1/L) Lap_F + (1/(2 rho^2)) |h|^2 gives spacing 2 sqrt((1/L)(1/(2 rho^2))) = sqrt(2/(L rho^2)) per shape direction; it neglects the curvature of the fibre (scale 1/L) and is valid only for rho^2 << L (narrow well). [INFERRED] that the shape directions are confined for every ell >= 1 (the horizontal term -f^ab nabla_a nabla_b grows when any eigenvalue of f tends to zero at fixed determinant); for ell >= 2 the problem does not separate (E4) and nothing was computed. There is confinement in the nine shape directions and none along the scale.");
}

// =====================================================================================================================
// F. Lorentzian base of constant curvature of either sign
// =====================================================================================================================
{
    bool same = sliceRuns[2].CH == sliceRuns[0].CH && sliceRuns[2].C1 == sliceRuns[0].C1 && sliceRuns[2].C9 == sliceRuns[0].C9 && sliceRuns[2].Scal == sliceRuns[0].Scal && sliceRuns[2].BlockScalar && sliceRuns[3].BlockScalar;
    bool lapL = sliceRuns[2].LapAllOk && sliceRuns[3].LapAllOk && offRuns[2].LapAllOk && offRuns[3].LapAllOk;
    bool e3 = sliceRuns[2].E3aOk && sliceRuns[3].E3aOk;
    bool negK = ratSlice.Where((o, i) => slicePts[i % slicePts.Length].K.Sign < 0).All(o => o.BlockScalar && o.E3aOk) && ratSlice.Count(o => o.Eta[1] < 0) == slicePts.Length;
    rep.Check("F1-lorentzian-base-the-same-rational-functions-with-curvature-of-either-sign", same && lapL && e3 && negK,
        $"[exact identity; the same computation with eta = (+,-,-,-); K is a symbol, so both signs are covered; rational points with K < 0 are among the runs] on the slice g = s * (section), over a Lorentzian base of constant curvature K (R^r_smn = K(d^r_m g_sn - d^r_n g_sm)): Ric/g, R and the Einstein eigenvalues are the SAME elements of the parameter ring as over the Euclidean base: {same}; the displacement identity holds: {e3}; the Laplacian tests hold with x.x and the traces taken with the section metric: {lapL}; points with K < 0: {negK}. Total signature (7,7) for lam > 1/4, L > 0 (B4). Off the slice the closed forms of C4-C5 hold with eta_i/d_i in the place of 1/d_i.");
    var rows = new List<string>(); bool signOk = true;
    foreach (var (l0, Kv, Lv2) in new[] { (half, (Q)1, (Q)1), (half, (Q)(-1), (Q)1), (half, (Q)1, (Q)(-1)), (Q.F(3, 10), (Q)1, (Q)1), (Q.F(3, 10), (Q)(-1), (Q)1), (Q.F(13, 50), (Q)1, (Q)1), (Q.F(13, 50), (Q)(-1), (Q)1) })
    {
        Q a0 = aP.Eval(Lv(l0)), b0 = bP.Eval(Lv(l0));
        // zero of G_H = a/L - 3K/s at s = 3 K L/a: positive iff K L a > 0; same for b with 6
        Q sH = (Q)3 * Kv * Lv2 / a0, s9 = (Q)6 * Kv * Lv2 / b0;
        if ((sH.Sign > 0) != ((Kv * Lv2 * a0).Sign > 0) || (s9.Sign > 0) != ((Kv * Lv2 * b0).Sign > 0)) signOk = false;
        if (!GH.Eval(new Q[] { sH, 1, 1, 1, 1, Lv2, Kv, l0 }).IsZero || !G9.Eval(new Q[] { s9, 1, 1, 1, 1, Lv2, Kv, l0 }).IsZero) signOk = false;
        rows.Add($"lam = {l0}, K = {Kv}, L = {Lv2}: a = {a0}, b = {b0}; G_H = 0 at s = {sH} ({(sH.Sign > 0 ? "exists" : "no zero with s > 0")}); G_9 = 0 at s = {s9} ({(s9.Sign > 0 ? "exists" : "no zero with s > 0")})");
    }
    tables["existenceOfSingleEigenvalueZeros"] = rows;
    rep.Check("F2-existence-of-the-single-eigenvalue-zeros-depends-on-the-sign-of-K-L-a-and-K-L-b", signOk,
        $"[exact + sign inspection] G_H = 0 at s = 3KL/a, G_tr = 0 at s = 6KL/a, G_9 = 0 at s = 6KL/b; a slice point has s > 0, so the zero exists iff K L a > 0 (resp. K L b > 0): {signOk}. a = 3(15 lam - 4)/(2(4 lam - 1)) is positive for lam < 1/4 or lam > 4/15 and negative in between; b = 5(7 lam - 2)/(2(4 lam - 1)) is positive for lam < 1/4 or lam > 2/7. Examples: {string.Join(" | ", rows)}.");
}

// =====================================================================================================================
// verdict
// =====================================================================================================================
Statements.Fill(tables);
rep.Check("H1-failures-and-redefinitions-recorded", ((string[])tables["failuresOfTheExploration"]).Length >= 2 && ((string[])tables["failuresOfThisStudy"]).Length >= 1,
    "the exploration's one redefinition and one harness failure (from its outcomes file) are in 'failuresOfTheExploration'; this study's own failures and redefinitions before the final run are in 'failuresOfThisStudy'; disagreements with the exploration are in 'disagreementsWithTheExploration'.");
int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
rep.Check("V1-verdict-the-round-base-does-not-make-the-displacement-small-and-singles-out-no-scale", passed == total, (string)tables["verdict"]);
passed = rep.Checks.Count(c => (bool)c["passed"]); total = rep.Checks.Count;
string status = !full ? "diagnostic-run-with-a-deliberate-error-not-recorded" : passed == total
    ? "round-base-audit-complete-displacement-tends-to-the-flat-base-value-not-to-zero-no-scale-singled-out-unprojected-member-not-done"
    : "review-required-check-failures";
var summaryKeys = new[] { "verdict", "labels", "disagreementsWithTheExploration", "upgrades", "stillSampledHandOrInferred", "notDone", "failuresOfTheExploration", "failuresOfThisStudy", "inputFiles", "method", "einsteinEigenvaluesOnTheSlice", "zerosOfTheEinsteinEigenvalues", "lectureFragmentsNote" };
Dictionary<string, object> Doc(Dictionary<string, object> t) => new()
{
    ["phaseId"] = "phase678-round-base-total-space-and-displacement-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = t,
    ["scope"] = "OUR analysis of the tautological metric on the total space of metrics over a four-dimensional base of constant curvature, for the off-section reading of the horizontal distribution chosen in phase652 (on which the draft is silent); pure mathematics of the stated setting; no measured value, no unit, no comparison with observation, nothing validated as a property of anything observed",
};
if (full)
{
    string outDir = Path.Combine(studyDir, "output"); Directory.CreateDirectory(outDir); var jo = new JsonSerializerOptions { WriteIndented = true };
    File.WriteAllText(Path.Combine(outDir, "round_base_total_space_and_displacement_audit.json"), JsonSerializer.Serialize(Doc(tables), jo));
    File.WriteAllText(Path.Combine(outDir, "round_base_total_space_and_displacement_audit_summary.json"), JsonSerializer.Serialize(Doc(tables.Where(kv => summaryKeys.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value)), jo));
}
else Console.WriteLine($"negative control {mutate}: failing checks: {string.Join(", ", rep.Checks.Where(c => !(bool)c["passed"]).Select(c => ((string)c["checkId"]).Split('-')[0]))}");
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB; worker threads at most {Report.Threads}");
return 0;
