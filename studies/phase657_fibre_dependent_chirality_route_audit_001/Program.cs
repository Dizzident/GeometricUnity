using System.Diagnostics;
using System.Text.Json;
using Phase633;
using Phase657;

// Phase657 - fibre-dependent chirality route audit.
// Exploration under explicitly listed choices (see STUDY.md). Not the author's theory. No prediction.
// Exact arithmetic only (rationals and Gaussian rationals). No measured values. promotedPhysicalMassClaimCount = 0.

var sw = Stopwatch.StartNew();
var checks = new List<Dictionary<string, object>>();
var tables = new Dictionary<string, object>();
var predictions = new List<Dictionary<string, object>>();

void Check(string id, bool passed, string detail)
{
    checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["passed"] = passed, ["detail"] = detail });
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}
void Predict(string id, bool held, string detail) =>
    predictions.Add(new Dictionary<string, object> { ["predictionId"] = id, ["held"] = held, ["detail"] = detail });

// ---------------------------------------------------------------------------------------------------------
// 1. The fibre as a symmetric space: eigenspaces, signs of G_lambda, isotropy characters.
// ---------------------------------------------------------------------------------------------------------
var fibre = SymmetricPair.SlOverSo(1, 3, withCentre: true);
var fibreSl = SymmetricPair.SlOverSo(1, 3);
var definite = SymmetricPair.SlOverSo(4, 0, withCentre: true);
Check("involutions-consistent", fibre.InvolutionsConsistent && fibreSl.InvolutionsConsistent && definite.InvolutionsConsistent,
    "sigma and theta are commuting involutive automorphisms; eigenspace dimensions add up");
bool p1 = fibre.KH.Count == 3 && fibre.KQ.Count == 3 && fibre.PH.Count == 3 && fibre.PQ.Count == 7;
Check("fibre-eigenspace-dimensions", p1,
    $"gl(4,R), sigma fixing o(1,3): k∩h={fibre.KH.Count}, k∩q={fibre.KQ.Count}, p∩h={fibre.PH.Count}, p∩q={fibre.PQ.Count} (retract dimension = k∩q, normal fibre = p∩q)");
Predict("P1", p1, "dimensions 3,3,3,7");
bool defOk = definite.KQ.Count == 0 && definite.PQ.Count == 10 && definite.KH.Count == 6 && definite.PH.Count == 0;
Check("definite-comparator-dimensions", defOk,
    $"gl(4,R), sigma fixing o(4): k∩h={definite.KH.Count}, k∩q={definite.KQ.Count}, p∩h={definite.PH.Count}, p∩q={definite.PQ.Count} (retract is a point: contractible)");

Fr GLam(Fr lam, Fr[,] x, Fr[,] y) => Mx.Tr(Mx.Mul(x, y)) - lam * Mx.Tr(x) * Mx.Tr(y);
Fr[,] Gram(Fr lam, IReadOnlyList<Fr[,]> b)
{
    var g = Mx.Zero(b.Count);
    for (int i = 0; i < b.Count; i++) for (int j = 0; j < b.Count; j++) g[i, j] = GLam(lam, b[i], b[j]);
    return g;
}
var tracelessPQ = Mx.Where(fibre.PQ, x => new[] { Mx.Tr(x) });
var id4 = Mx.Id(4);
var lambdas = new[] { Fr.Zero, Fr.Of(1, 8), Fr.Of(1, 4), Fr.Of(1, 2), Fr.One, (Fr)3 };
var inertiaRows = new List<Dictionary<string, object>>();
bool p2 = tracelessPQ.Count == 6;
foreach (var lam in lambdas)
{
    var all = Mx.Inertia(Gram(lam, fibre.Q));
    var onKQ = Mx.Inertia(Gram(lam, fibre.KQ));
    var onTl = Mx.Inertia(Gram(lam, tracelessPQ));
    var trNorm = GLam(lam, id4, id4);
    bool cross = true;
    foreach (var a in fibre.KQ) foreach (var b in fibre.PQ) cross &= GLam(lam, a, b).IsZero;
    foreach (var b in tracelessPQ) cross &= GLam(lam, id4, b).IsZero;
    int cmp = (lam - Fr.Of(1, 4)).Sign;
    var expected = cmp < 0 ? (7, 3, 0) : cmp == 0 ? (6, 3, 1) : (6, 4, 0);
    p2 &= all == expected && onKQ == (0, 3, 0) && onTl == (6, 0, 0) && cross && trNorm == (Fr)4 * (Fr.One - (Fr)4 * lam);
    inertiaRows.Add(new Dictionary<string, object>
    {
        ["lambda"] = lam.ToString(), ["inertiaOnQ"] = $"({all.pos},{all.neg},{all.zero})",
        ["onCompactDirectionsKQ"] = $"({onKQ.pos},{onKQ.neg},{onKQ.zero})",
        ["onTracelessNonCompactPQ"] = $"({onTl.pos},{onTl.neg},{onTl.zero})",
        ["traceDirectionNorm"] = trNorm.ToString(), ["blocksOrthogonal"] = cross,
    });
}
tables["fibreMetricInertia"] = inertiaRows;
Check("fibre-metric-signs-by-eigenspace", p2,
    "G_lambda is negative definite on k∩q (3 compact directions), positive definite on traceless p∩q (6), trace norm 4(1-4 lambda); inertia (7,3) / degenerate / (6,4) across lambda = 1/4; for lambda > 1/4 the time-like directions are the three compact ones plus the scale");
Predict("P2", p2, "signs by eigenspace and inertia table");

Fr[,] Conj(int[] d, Fr[,] x) { var m = Px.DiagM(d); return Mx.Mul(Mx.Mul(m, x), m); }
var a1 = new[] { -1, -1, 1, 1 };
var a2 = new[] { -1, 1, 1, 1 };
var a3 = new[] { 1, -1, -1, -1 };
var detKQ = Px.Det(Px.Restrict(fibre.KQ, x => Conj(a1, x)));
var detPQ = Px.Det(Px.Restrict(fibre.PQ, x => Conj(a1, x)));
bool trivial2 = fibre.PQ.All(x => Mx.Eq(Conj(a2, x), x)) && fibre.PQ.All(x => Mx.Eq(Conj(a3, x), x));
var detKQodd = Px.Det(Px.Restrict(fibre.KQ, x => Conj(a2, x)));
bool p3 = detKQ == Fr.One && detPQ == Fr.One && trivial2;
Check("isotropy-characters", p3,
    $"Ad(diag(-1,-1,1,1)) in S(O(1)xO(3)): det on k∩q = {detKQ}, det on p∩q = {detPQ}; diag(-1,1,1,1) and diag(1,-1,-1,-1) act trivially on p∩q (det on k∩q of the orientation-reversing element of O(4): {detKQodd}, which is not in SO(4))");
Predict("P3", p3, "isotropy determinants +1; central-type elements trivial on p∩q");

// explicit null vector for lambda > 1/4 and for lambda = 0
{
    var eta = Px.DiagM(new[] { 1, -1, -1, -1 });
    Fr[,] Sym(int i, int j) { var m = Mx.Zero(4); m[i, j] = Fr.One; m[j, i] = Fr.One; return m; }
    var xNull = Mx.Mul(eta, Mx.Add(Sym(0, 1), Sym(2, 3)));
    bool inQ = Mx.Contains(fibre.Q, xNull);
    bool isNull = lambdas.All(l => GLam(l, xNull, xNull).IsZero);
    Check("null-cone-nonempty", inQ && isNull && !Mx.IsZero(xNull),
        "X = eta (S_01 + S_23) lies in q and G_lambda(X,X) = 0 for every lambda: the fibre symbol has real characteristics");
}

// ---------------------------------------------------------------------------------------------------------
// 2. Non-ellipticity: boost weights on q; symbol of the fibre Dirac operator in Cl(6,4).
// ---------------------------------------------------------------------------------------------------------
{
    var boost = Mx.Add(Px.Elem(4, 0, 1), Px.Elem(4, 1, 0));
    bool inPH = Mx.Contains(fibre.PH, boost);
    var ad = Px.Restrict(fibre.Q, x => Mx.Comm(boost, x));
    var cp = Px.CharPoly(ad);
    var expect = new Fr[] { 0, 0, 0, 0, -4, 0, 9, 0, -6, 0, 1 };
    bool p4 = inPH && cp.Length == 11 && cp.Zip(expect).All(z => z.First == z.Second);
    Check("boost-weights-on-q", p4,
        $"characteristic polynomial of ad(boost) on q: [{string.Join(",", cp.Select(c => c.ToString()))}] (t^0..t^10) = t^4 (t^2-1)^2 (t^2-4): real weights 0^4, ±1 (twice), ±2; spinor weights (±2±1±1)/2 include non-zero real values");
    Predict("P4", p4, "ad(boost) characteristic polynomial");
    tables["isotropyBoostOnQ"] = new Dictionary<string, object>
    {
        ["charPolyLowToHigh"] = cp.Select(c => c.ToString()).ToList(),
        ["consequence"] = "proved from the computed weights: the isotropy representation on the spinor module has an element with non-zero real eigenvalues, so it preserves no positive-definite Hermitian form; an invariant L2 norm on spinor sections does not exist (only an indefinite one)",
    };
}
{
    var e = Mono.EuclideanGenerators(5);
    var sgn = new[] { 1, 1, 1, 1, 1, 1, -1, -1, -1, -1 };
    var gam = e.Select((g, i) => g.TimesIPow(sgn[i] > 0 ? 0 : 1).Dense()).ToArray();
    Cq[,] Symbol(int[] xi)
    {
        var m = Cm.Zero(32, 32);
        for (int a = 0; a < 10; a++)
            if (xi[a] != 0)
                for (int i = 0; i < 32; i++) for (int j = 0; j < 32; j++)
                    if (!gam[a][i, j].IsZero) m[i, j] += gam[a][i, j] * Cq.Of(xi[a]);
        return m;
    }
    var samples = new (string name, int[] xi)[]
    {
        ("space-like", new[] { 1, 2, 0, -1, 3, 1, 0, 1, 0, 0 }),
        ("time-like", new[] { 1, 0, 0, 0, 0, 0, 2, 1, -1, 3 }),
        ("null-simple", new[] { 1, 0, 0, 0, 0, 0, 1, 0, 0, 0 }),
        ("null-generic", new[] { 3, 4, 0, 12, 0, 0, 5, 0, 12, 0 }),
        ("null-all-directions", new[] { 1, 1, 1, 1, 2, 2, 1, 1, 1, 3 }),
    };
    bool p5 = true;
    var rows = new List<Dictionary<string, object>>();
    foreach (var (name, xi) in samples)
    {
        int q = 0;
        for (int a = 0; a < 10; a++) q += sgn[a] * xi[a] * xi[a];
        var s = Symbol(xi);
        var s2 = Cm.Mul(s, s);
        bool sqOk = true;
        for (int i = 0; i < 32; i++) for (int j = 0; j < 32; j++) sqOk &= s2[i, j] == (i == j ? Cq.Of(q) : Cq.Zero);
        int rank = Cm.Rank(s);
        bool expectRank = q == 0 ? rank == 16 : rank == 32;
        bool nameOk = name.StartsWith("null") == (q == 0);
        p5 &= sqOk && expectRank && nameOk;
        rows.Add(new Dictionary<string, object> { ["covector"] = name, ["components"] = string.Join(",", xi), ["quadraticForm"] = q, ["symbolSquareIsQTimesIdentity"] = sqOk, ["symbolRank"] = rank, ["kernelDimension"] = 32 - rank });
    }
    tables["fibreDiracSymbol"] = rows;
    Check("fibre-dirac-symbol-not-elliptic", p5,
        "Cl(6,4) on a 32-dimensional module: sigma(xi)^2 = Q(xi) 1 exactly; on non-zero null covectors the symbol has rank 16 (16-dimensional kernel); the operator is not elliptic. Flat-model consequence: u exp(i xi.y) with sigma(xi) u = 0 solves the fibre equation for every null xi (a 9-parameter cone, 16 polarisations each)");
    Predict("P5", p5, "symbol square and ranks 16 / 32");
}

// ---------------------------------------------------------------------------------------------------------
// 3. Rank criterion: rank(G/H) versus rank(K/(K∩H)).
// ---------------------------------------------------------------------------------------------------------
var rankRows = new List<Dictionary<string, object>>();
(int gh, int kk, int split, bool cert) Ranks(SymmetricPair pair, ulong seed)
{
    var (gh, c1, d1) = SymmetricPair.AbelianRank(pair.Q, seed);
    var (kk, c2, d2) = SymmetricPair.AbelianRank(pair.KQ, seed + 1);
    var (sp, c3, d3) = SymmetricPair.AbelianRank(pair.PQ, seed + 2);
    bool cert = c1 && c2 && c3 && pair.InvolutionsConsistent;
    rankRows.Add(new Dictionary<string, object>
    {
        ["space"] = pair.Name, ["dimG"] = pair.G.Count, ["dimGoverH"] = pair.Q.Count,
        ["dimKoverKH"] = pair.KQ.Count, ["rankGoverH"] = gh, ["rankKoverKH"] = kk,
        ["maximalAbelianInNonCompactPartOfQ"] = sp, ["rankConditionMet"] = gh == kk, ["certified"] = cert,
        ["detailQ"] = d1, ["detailKQ"] = d2, ["detailPQ"] = d3,
    });
    return (gh, kk, sp, cert);
}
bool p6 = true;
{
    var r = Ranks(SymmetricPair.SlOverSo(1, 1), 11);
    bool ok = r == (1, 1, 1, true);
    Check("control-sl2-over-so11", ok, $"SL(2,R)/SO(1,1): rank G/H = {r.gh}, rank K/(K∩H) = {r.kk}: condition met (one-sheeted hyperboloid: discrete series exist)");
    p6 &= ok;
    r = Ranks(SymmetricPair.SlOverSo(2, 0), 12);
    ok = r == (1, 0, 1, true);
    Check("control-sl2-over-so2", ok, $"SL(2,R)/SO(2): rank G/H = {r.gh}, rank K/(K∩H) = {r.kk}: condition not met (hyperbolic plane: none)");
    p6 &= ok;
    var hyper = new (int p, int q)[] { (2, 1), (1, 2), (2, 2), (1, 3), (3, 1), (3, 2) };
    bool hok = true;
    var parts = new List<string>();
    foreach (var (p, q) in hyper)
    {
        r = Ranks(SymmetricPair.Hyperboloid(p, q), (ulong)(20 + 10 * p + q));
        hok &= r.cert && r.gh == 1 && r.kk == (p >= 2 ? 1 : 0);
        parts.Add($"({p},{q}): {r.gh} vs {r.kk}");
    }
    Check("control-hyperboloids", hok, "SO(p,q)/SO(p-1,q): rank 1 versus 1 iff p >= 2, else 0 — " + string.Join("; ", parts));
    p6 &= hok;
    bool sok = true;
    parts.Clear();
    for (int n = 3; n <= 5; n++)
        for (int q = 0; q <= n / 2; q++)
        {
            int p = n - q;
            r = Ranks(SymmetricPair.SlOverSo(p, q), (ulong)(100 + 10 * n + q));
            sok &= r.cert && r.gh == n - 1 && r.kk == q && r.split == n - 1;
            parts.Add($"SL({n})/SO({p},{q}): {r.gh} vs {r.kk}");
        }
    Check("control-sln-over-sopq", sok, "SL(n,R)/SO(p,q), n = 3..5: rank n-1 versus min(p,q) — " + string.Join("; ", parts));
    p6 &= sok;
}
var rSl = Ranks(fibreSl, 501);
var rGl = Ranks(fibre, 502);
bool mainRank = rSl == (3, 1, 3, true) && rGl == (4, 1, 4, true);
Check("fibre-rank-condition-fails", mainRank,
    $"SL(4,R)/SO(1,3): rank G/H = {rSl.gh}, rank K/(K∩H) = {rSl.kk}, maximal abelian in p∩q = {rSl.split}; GL(4,R)/O(1,3): {rGl.gh} versus {rGl.kk} (the centre adds one flat non-compact direction). The rank condition is NOT met");
p6 &= mainRank;
Predict("P6", p6, "all ranks as predicted");
{
    // Explicit witnesses, independent of the generic-element method.
    var diag = new List<Fr[,]>();
    for (int i = 0; i < 3; i++) { var m = Mx.Zero(4); m[i, i] = Fr.One; m[i + 1, i + 1] = -Fr.One; diag.Add(m); }
    bool inPQ = diag.All(x => Mx.Contains(fibreSl.PQ, x));
    var cent = Mx.Centralizer(fibreSl.Q, diag);
    bool maxAb = cent.Count == 3 && Mx.SameSpan(cent, diag);
    var rot = Mx.Sub(Px.Elem(4, 0, 1), Px.Elem(4, 1, 0));
    var centK = Mx.Centralizer(fibreSl.KQ, new[] { rot });
    bool w2 = Mx.Contains(fibreSl.KQ, rot) && centK.Count == 1;
    // No 2-dimensional abelian subspace of k∩q at all: [X,Y] = 0 in k∩q forces X parallel to Y.
    // k∩q = { v ∧ e_0 }: [v∧e0, w∧e0] = -(v∧w), zero iff v parallel w. Verified on the basis:
    int commRank = Mx.Rank(new[] { Mx.Comm(fibreSl.KQ[0], fibreSl.KQ[1]), Mx.Comm(fibreSl.KQ[0], fibreSl.KQ[2]), Mx.Comm(fibreSl.KQ[1], fibreSl.KQ[2]) });
    Check("rank-witnesses", inPQ && maxAb && w2 && commRank == 3,
        $"traceless diagonal matrices: a 3-dimensional abelian subspace of p∩q equal to its own centraliser in q (a Cartan subspace with no compact part); in k∩q the centraliser of a rotation generator is 1-dimensional and the three basis brackets are independent (rank {commRank}), so no abelian plane exists in k∩q");
}
tables["rankTable"] = rankRows;
{
    // Positive-definite comparator SL(4,R)/SO(4): rank of g versus rank of k (the equal-rank condition for the
    // Dirac operator on a Riemannian symmetric space of non-compact type; see STUDY.md section 3).
    var defSl = SymmetricPair.SlOverSo(4, 0);
    var (rankG, cG, _) = SymmetricPair.AbelianRank(defSl.G, 601);
    var kAlg = defSl.KH.Concat(defSl.KQ).ToList();
    var (rankK, cK, _) = SymmetricPair.AbelianRank(kAlg, 602);
    Check("definite-comparator-unequal-rank", cG && cK && rankG == 3 && rankK == 2 && kAlg.Count == 6,
        $"sl(4,R): rank {rankG}; so(4): rank {rankK}. rank G > rank K, so even with a positive-definite fibre metric the cited criterion gives no L2 eigen-spinors on SL(4,R)/SO(4)");
    tables["definiteComparator"] = new Dictionary<string, object> { ["rankG"] = rankG, ["rankK"] = rankK, ["equalRank"] = rankG == rankK };
}
tables["sourcesConsulted"] = new[]
{
    "F. Kassel, T. Kobayashi, Spectral analysis on pseudo-Riemannian locally symmetric spaces, Proc. Japan Acad. 96 Ser. A (2020) 69-74 [text read; rank condition (3.2), Fact 4, Remark 7(2) quoted in STUDY.md]",
    "C. Baer, A. Strohmaier, An index theorem for Lorentzian manifolds with compact spacelike Cauchy boundary, Amer. J. Math. 141 (2019) 1421-1455 [abstract read through an automated page reader]",
    "W. Craig, S. Weinstein, On determinism and well-posedness in multiple time dimensions, Proc. R. Soc. A 465 (2009) 3023-3046 [extracts read through an automated page reader]",
    "S. Goette, U. Semmelmann, The point spectrum of the Dirac operator on noncompact symmetric spaces, Proc. Amer. Math. Soc. 130 (2002) 915-923 [extracts read through an automated page reader]",
};

// ---------------------------------------------------------------------------------------------------------
// 4. Flat localisation model.
// ---------------------------------------------------------------------------------------------------------
static int[] Signs(int p, int q) => Enumerable.Repeat(1, p).Concat(Enumerable.Repeat(-1, q)).ToArray();
static int[] Slopes(int d, bool isotropic) => Enumerable.Range(0, d).Select(k => isotropic ? 1 : (k % 2 == 0 ? 1 + k % 3 : -(1 + k % 3))).ToArray();
FlatModel Build(int p, int q, string cls, int[] c, int mu)
{
    var s = Signs(p, q);
    var t = cls switch
    {
        "uniform" => s.Select(_ => -1).ToArray(),
        "matched" => s.Select(x => -x).ToArray(),
        "reversed" => s.Select(x => x).ToArray(),
        _ => throw new ArgumentException(cls),
    };
    return new FlatModel(s, t, c, mu);
}

var signatures = new (int p, int q)[] { (2, 0), (1, 1), (2, 1), (2, 2), (6, 4), (10, 0) };
var classes = new[] { "uniform", "matched", "reversed" };

// 4a. Clifford relations and the operator identity for D^2.
{
    bool relOk = true, sqOk = true;
    var rows = new List<Dictionary<string, object>>();
    foreach (var (p, q) in signatures)
        foreach (var cls in classes)
        {
            int d = p + q;
            var model = Build(p, q, cls, Slopes(d, false), 2);
            bool rel = model.CliffordRelationsHold(out var relDetail);
            relOk &= rel;
            // Operator identity on monomials of degree <= maxDeg times spinor basis vectors. A differential operator of
            // order <= 2 with polynomial coefficients is determined by its action on monomials of degree <= 2.
            int maxDeg = d <= 4 ? 3 : 2;
            var monos = new List<ulong>();
            foreach (var comp in Levels.Compositions(d + 1, maxDeg))
            {
                ulong key = 0;
                for (int k = 0; k < d; k++) key = PolySpinor.Shift(key, k, comp[k]);
                monos.Add(key);
            }
            int step = d <= 4 ? 1 : 16;
            var spin = Enumerable.Range(0, model.N).Where(i => i % step == 0).ToArray();
            int bad = 0;
            Parallel.ForEach(spin, new ParallelOptions { MaxDegreeOfParallelism = 4 }, idx =>
            {
                int localBad = 0;
                foreach (var mono in monos)
                {
                    var psi = new PolySpinor();
                    psi.Add(mono, idx, Cq.One);
                    var lhs = PolySpinor.ApplyD(model, PolySpinor.ApplyD(model, psi));
                    var rhs = PolySpinor.ApplyClaimedSquare(model, psi);
                    if (!PolySpinor.Sub(lhs, rhs).IsZero) localBad++;
                }
                Interlocked.Add(ref bad, localBad);
            });
            sqOk &= bad == 0;
            rows.Add(new Dictionary<string, object>
            {
                ["signature"] = $"({p},{q})", ["coupling"] = cls, ["cliffordRelations"] = rel, ["module"] = relDetail,
                ["monomialsTested"] = monos.Count, ["spinorBasisVectorsTested"] = spin.Length,
                ["spinorBasisComplete"] = step == 1, ["squareIdentityFailures"] = bad,
                ["tauPerDirection"] = string.Join(",", Enumerable.Range(0, d).Select(model.Tau)),
            });
        }
    tables["squareIdentity"] = rows;
    Check("clifford-relations-all-models", relOk, "all 2d generators anticommute, gamma_k^2 = s_k, Gamma_k^2 = t_k, Sigma_k = gamma_k Gamma_k diagonal with square -s_k t_k, Gamma_k = s_k gamma_k Sigma_k, chirality anticommutes with every generator — signatures (2,0),(1,1),(2,1),(2,2),(6,4),(10,0), three couplings");
    Check("square-identity", sqOk, "D^2 = sum_k ( s_k d_k^2 + t_k mu^2 c_k^2 y_k^2 + mu c_k gamma_k Gamma_k ) on all monomials of degree <= 3 times the full spinor basis for d <= 4 (a complete proof there), and on degree <= 2 times every 16th basis vector of the 1024-dimensional module for (6,4) and (10,0) (a sample; the identity follows from the Clifford relations, which are checked in full)");
    Predict("P7", relOk && sqOk, "square identity and tau rule");
}

// 4b. Per-direction first-order equation f' + a y f = 0, a = mu c s eps, eps an eigenvalue of Sigma_k.
var directionRows = new List<Dictionary<string, object>>();
var productCount = new Dictionary<string, int>();
bool odeOk = true;
foreach (var (p, q) in signatures)
    foreach (var cls in classes)
    {
        int d = p + q;
        var model = Build(p, q, cls, Slopes(d, true), 1);
        int gaussianDirections = 0;
        for (int k = 0; k < d; k++)
        {
            var epsValues = new[] { Cq.One.TimesIPow(model.Sig[k].Ph[0]), Cq.One.TimesIPow(model.Sig[k].Ph[1 << k]) };
            int normalisable = 0, unitModulus = 0;
            foreach (var eps in epsValues)
            {
                var a = eps * Cq.Of(model.Mu * model.C[k] * model.S[k]);
                // series f = sum_j f_j y^{2j}, f_j = (-a/2)^j / j!; recurrence (2j+2) f_{j+1} + a f_j = 0
                var f = Cq.One;
                for (int j = 0; j < 12; j++)
                {
                    var next = f * (-a) / Cq.Of(2 * (j + 1));
                    odeOk &= (Cq.Of(2 * j + 2) * next + a * f).IsZero;
                    f = next;
                }
                if (a.Im.IsZero && a.Re.Sign > 0) normalisable++;
                if (a.Re.IsZero && !a.Im.IsZero) unitModulus++;
            }
            odeOk &= normalisable + unitModulus / 2 == 1 && (normalisable == 1) == (model.Tau(k) == 1);
            if (normalisable == 1) gaussianDirections++;
            if (p + q < 10 || k == 0 || k == 6)
                directionRows.Add(new Dictionary<string, object>
                {
                    ["signature"] = $"({p},{q})", ["coupling"] = cls, ["direction"] = k, ["metricSign"] = model.S[k],
                    ["tau"] = model.Tau(k), ["sigmaEigenvalues"] = string.Join(" , ", epsValues.Select(e => e.ToString())),
                    ["solution"] = normalisable == 1
                        ? "exp(-mu|c| y^2/2) for exactly one eigenvalue of Sigma_k (the other gives exp(+mu|c| y^2/2))"
                        : "exp(∓ i mu c y^2/2): modulus one for both eigenvalues, not normalisable",
                });
        }
        productCount[$"({p},{q})|{cls}"] = gaussianDirections == d ? 1 : 0;
    }
tables["perDirectionSolutions"] = directionRows;
Check("per-direction-first-order-solutions", odeOk,
    "in each direction gamma_k (f' + mu c_k s_k Sigma_k y f) = 0; the Gaussian series satisfies the recurrence exactly; exactly one Sigma_k eigenvalue is normalisable iff tau_k = (gamma_k Gamma_k)^2 = +1, otherwise both solutions have modulus one");
bool definiteTen = productCount["(10,0)|uniform"] == 1 && productCount["(10,0)|matched"] == 1;
Check("definite-ten-dimensional-comparator", definiteTen, "with a positive-definite flat 10-dimensional transverse space (a comparator, not the draft's signature) both couplings give exactly one normalisable product zero mode");
bool p8 = productCount["(2,0)|uniform"] == 1 && productCount["(2,1)|uniform"] == 0 && productCount["(2,2)|uniform"] == 0 && productCount["(6,4)|uniform"] == 0 && productCount["(1,1)|uniform"] == 0;
Check("uniform-coupling-counts", p8, "uniform coupling (Gamma_k^2 = -1 for all k): normalisable product zero modes — (2,0): 1; (1,1), (2,1), (2,2), (6,4): 0 (every time-like direction is oscillatory)");
Predict("P8", p8, "uniform coupling counts 1,0,0,0");
bool p11 = signatures.All(sg => productCount[$"({sg.p},{sg.q})|reversed"] == 0);
Check("reversed-coupling-counts", p11, "reversed coupling (Gamma_k^2 = +s_k): no Gaussian in any direction, including definite signature");
Predict("P11", p11, "reversed coupling: none");

// 4c. Matched coupling: ground mode, level structure, kernel counts.
var levelTables = new List<Dictionary<string, object>>();
bool groundOk = true, levelsOk = true, explicitOk = true, halfOk = true;
var cumulative = new Dictionary<string, List<int>>();
var cutoffs = new Dictionary<(int, int), int> { [(2, 0)] = 4, [(1, 1)] = 3, [(2, 1)] = 4, [(2, 2)] = 3, [(6, 4)] = 2, [(10, 0)] = 2 };
foreach (var (p, q) in signatures)
{
    int d = p + q;
    var model = Build(p, q, "matched", Slopes(d, true), 1);
    // ground mode: the constant spinor e_b solves the Gaussian-conjugated equation iff b is the ground index
    int ground = Levels.GroundIndex(model);
    var shift = Enumerable.Range(0, d).Select(k => model.Mu * System.Math.Abs(model.C[k])).ToArray();
    int solving = 0;
    for (int b = 0; b < model.N; b++)
    {
        var psi = new PolySpinor();
        psi.Add(0UL, b, Cq.One);
        if (PolySpinor.ApplyD(model, psi, shift).IsZero) { solving++; groundOk &= b == ground; }
    }
    groundOk &= solving == 1;
    var cum = new List<int>();
    int total = 0, net = 0;
    for (int m = 0; m <= cutoffs[(p, q)]; m++)
    {
        int levels = 0, ker = 0, even = 0, odd = 0;
        foreach (var n in Levels.NullLevels(model, m))
        {
            bool doExplicit = n.Sum() <= (d <= 4 ? 4 : 2);
            var r = Levels.Analyse(model, n, doExplicit);
            levels++; ker += r.Kernel; even += r.KernelEven; odd += r.KernelOdd;
            levelsOk &= r.SquareOk && r.SquareScalar == 0 && r.Kernel == r.KernelEven + r.KernelOdd;
            explicitOk &= r.ExplicitKernelOk;
            if (n.Sum() > 0) halfOk &= 2 * r.Kernel == r.Dim && r.KernelEven == r.KernelOdd;
            else halfOk &= r.Kernel == 1;
        }
        total += ker; net += even - odd;
        cum.Add(total);
        levelTables.Add(new Dictionary<string, object>
        {
            ["signature"] = $"({p},{q})", ["coupling"] = "matched, |c| = 1", ["spaceLevelSum"] = m, ["nullLevels"] = levels,
            ["kernelDimensionAtThisHeight"] = ker, ["kernelEven"] = even, ["kernelOdd"] = odd,
            ["cumulativeKernelDimension"] = total, ["cumulativeNetChirality"] = net,
        });
        levelsOk &= System.Math.Abs(net) == 1;
    }
    cumulative[$"({p},{q})"] = cum;
    // a few non-null levels: D^2 is a non-zero scalar, so no kernel
    foreach (var n in Levels.Compositions(d, 1).Concat(Levels.Compositions(d, 2).Take(12)))
    {
        var r = Levels.Analyse(model, n, false);
        if (r.SquareScalar != 0) levelsOk &= r.SquareOk && r.Kernel == 0;
    }
}
tables["matchedCouplingLevels"] = levelTables;
Check("matched-coupling-ground-mode", groundOk, "matched coupling (Gamma_k^2 = -s_k): among the 2^d constant spinors times the all-direction Gaussian exactly one solves D psi = 0, in every signature including (6,4) (1024 candidates)");
Check("matched-coupling-level-structure", levelsOk && halfOk, "on each level space D^2 = -2 mu sum_k s_k |c_k| n_k exactly; non-null levels have no kernel; every null level other than the ground level has a kernel of exactly half its dimension, split evenly between chiralities; net chirality of the cumulative kernel is ±1 at every cutoff");
Check("matched-coupling-kernel-vectors-explicit", explicitOk, "every kernel vector of the low levels, written out as polynomial times Gaussian, is annihilated by the differential operator itself (independent of the level algebra)");
var expectCum = new Dictionary<string, int[]>
{
    ["(2,0)"] = new[] { 1, 1, 1, 1, 1 }, ["(1,1)"] = new[] { 1, 3, 5, 7 }, ["(2,1)"] = new[] { 1, 5, 13, 25, 41 },
    ["(2,2)"] = new[] { 1, 9, 41, 113 }, ["(6,4)"] = new[] { 1, 49, 1201 }, ["(10,0)"] = new[] { 1, 1, 1 },
};
bool p9 = expectCum.All(kv => cumulative[kv.Key].SequenceEqual(kv.Value)) && groundOk && levelsOk && halfOk;
Check("matched-coupling-kernel-counts", p9, "cumulative L2 kernel dimension by height — " + string.Join("; ", cumulative.Select(kv => $"{kv.Key}: {string.Join(",", kv.Value)}")) + " — constant in definite signature, unbounded growth in every indefinite signature");
Predict("P9", p9, "kernel counts as predicted; infinite kernel in indefinite signature");

// 4d. Arithmetic dependence: |c_time| / |c_space| = 3/2 in (2,1).
{
    var model = new FlatModel(new[] { 1, 1, -1 }, new[] { -1, -1, 1 }, new[] { 2, 2, 3 }, 1);
    var cum = new List<int>();
    int total = 0;
    bool ok = model.CliffordRelationsHold(out _);
    for (int m = 0; m <= 6; m++)
    {
        foreach (var n in Levels.NullLevels(model, m))
        {
            var r = Levels.Analyse(model, n, n.Sum() <= 5);
            ok &= r.SquareOk && r.SquareScalar == 0 && r.ExplicitKernelOk;
            total += r.Kernel;
        }
        cum.Add(total);
    }
    bool p10 = ok && cum.SequenceEqual(new[] { 1, 1, 1, 13, 13, 13, 37 });
    tables["anisotropicSlopes"] = new Dictionary<string, object>
    {
        ["signature"] = "(2,1)", ["slopes"] = "|c_space| = 2, |c_time| = 3", ["cumulativeKernelBySpaceLevelSum"] = cum,
        ["statement"] = "null levels need 2 (n_1 + n_2) = 3 n_3; the kernel is 1-dimensional below space level sum 3. For an irrational slope ratio only the ground level is null (proved from the level formula, not computable in rational arithmetic) while D^2 has eigenvalues accumulating at 0: the kernel dimension jumps between 1 and infinity under arbitrarily small changes of the profile",
    };
    Check("kernel-depends-on-slope-arithmetic", p10, $"(2,1), matched, slopes 2,2,3: cumulative kernel by space level sum 0..6 = {string.Join(",", cum)}");
    Predict("P10", p10, "first non-ground null level at total height 5");
}

// 4e. A wall of codimension one in a 14-dimensional space is 13-dimensional: no chirality grading.
{
    var e = Mono.EuclideanGenerators(7);
    Mono Vol(int count) { var v = Mono.Id(128); for (int a = 0; a < count; a++) v *= e[a]; return v; }
    var v13 = Vol(13);
    var v14 = Vol(14);
    bool central13 = Enumerable.Range(0, 13).All(a => (v13 * e[a]).Same(e[a] * v13));
    bool anti14 = Enumerable.Range(0, 14).All(a => (v14 * e[a]).Same((e[a] * v14).TimesIPow(2)));
    Check("wall-has-no-chirality", central13 && anti14,
        "the volume element of 13 anticommuting generators commutes with all of them (no grading: a 13-dimensional wall carries no chirality), whereas for 14 it anticommutes; a single profile along one space-like normal localises one direction only and leaves a field on a 13-dimensional wall");
    Predict("P12", central13 && anti14, "13-generator volume element central");
}

// ---------------------------------------------------------------------------------------------------------
// Summary tables.
// ---------------------------------------------------------------------------------------------------------
var countRows = new List<Dictionary<string, object>>();
foreach (var (p, q) in new[] { (2, 0), (2, 1), (2, 2), (6, 4), (10, 0) })
{
    bool indefinite = q > 0;
    countRows.Add(new Dictionary<string, object>
    {
        ["signature"] = $"({p},{q})",
        ["uniformCoupling"] = indefinite ? "0 normalisable zero modes (time-like directions oscillatory); net chirality 0" : "1 normalisable zero mode; net chirality ±1",
        ["matchedCouplingIsotropic"] = indefinite
            ? $"infinite-dimensional L2 kernel (cumulative by height: {string.Join(",", cumulative[$"({p},{q})"])}, ...); one all-Gaussian ground mode plus chirality-balanced towers; net chirality undefined as a count, ±1 if graded by level; D^2 unbounded in both directions"
            : "1 normalisable zero mode; net chirality ±1",
        ["matchedCouplingIrrationalSlopeRatio"] = indefinite ? "1-dimensional kernel embedded in dense point spectrum (not isolated; not stable) [proved from the level formula]" : "1",
        ["reversedCoupling"] = "0",
    });
}
tables["normalisableZeroModeCounts"] = countRows;
tables["topology"] = new Dictionary<string, object>
{
    ["status"] = "proved by the short argument in STUDY.md section 1; the dimension, sign and character inputs are computed above",
    ["fibre"] = "GL(4,R)/O(1,3) = space of (1,3) forms on R^4, diffeomorphic to RP^3 x R^7",
    ["retract"] = "O(4)/(O(1)xO(3)) = RP^3 (the time-like eigenline)",
    ["fundamentalGroup"] = "Z/2",
    ["orientable"] = true, ["parallelisable"] = true, ["spin"] = "yes; two spin structures (H^1 with Z/2 coefficients is Z/2)",
    ["eulerCharacteristic"] = 0, ["compactlySupportedEulerCharacteristic"] = 0,
    ["characteristicNumbers"] = "all Stiefel-Whitney and Pontryagin classes vanish (trivial tangent bundle); no characteristic NUMBER is defined (non-compact, no fundamental class); the retract is 3-dimensional, where the A-hat genus and the index of the Dirac operator vanish identically",
    ["definiteComparator"] = "GL(4,R)/O(4) is contractible (R^10)",
};
tables["verdict"] = new Dictionary<string, object>
{
    ["draftPrescription"] = "restriction (pull-back along the section): retains every component, cannot change the representation content; the constant-background obstruction of phase656 applies verbatim [proved, given phase656]",
    ["zeroModeCount"] = "not well defined in signature (6,4): symbol not elliptic [computed], no Fredholm index [literature], scalar rank condition fails 3 versus 1 [computed + literature], flat model gives 0, 1 or infinitely many normalisable modes depending on choices the draft does not make [computed]",
    ["classification"] = "closed for the draft's own prescription; as a zero-mode count the question is ill-posed rather than answered in the negative; reopening needs structure absent from the draft",
};

bool p13 = p8 && p9 && mainRank;
Predict("P13", p13, "route closed as a well-defined count, not by uniform absence of modes; inverted-oscillator expectation holds for the uniform coupling only");

int passed = checks.Count(c => (bool)c["passed"]);
string status = passed == checks.Count
    ? "fibre-dependent-chirality-route-audit-complete-no-well-defined-zero-mode-count"
    : "fibre-dependent-chirality-route-audit-review-required";
double seconds = sw.Elapsed.TotalSeconds;
const string boundary = "exploration under explicitly listed choices; not the author's theory; no prediction; exact statements about a symmetric space, its Lie algebra and a flat model operator; nothing is compared with any measurement";
var full = new Dictionary<string, object>
{
    ["phaseId"] = "phase657-fibre-dependent-chirality-route-audit",
    ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = checks.Count, ["checks"] = checks,
    ["predictions"] = predictions, ["predictionsHeld"] = predictions.Count(x => (bool)x["held"]), ["predictionsTotal"] = predictions.Count,
    ["promotedPhysicalMassClaimCount"] = 0, ["claimBoundary"] = boundary, ["tables"] = tables,
    ["runtimeSeconds"] = System.Math.Round(seconds, 1),
};
var summary = new Dictionary<string, object>
{
    ["phaseId"] = "phase657-fibre-dependent-chirality-route-audit",
    ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = checks.Count, ["checks"] = checks,
    ["predictions"] = predictions, ["verdict"] = tables["verdict"], ["topology"] = tables["topology"],
    ["normalisableZeroModeCounts"] = tables["normalisableZeroModeCounts"],
    ["fibreRanks"] = new Dictionary<string, object>
    {
        ["SL(4,R)/SO(1,3)"] = $"rank G/H = {rSl.gh}, rank K/(K∩H) = {rSl.kk}",
        ["GL(4,R)/O(1,3)"] = $"rank G/H = {rGl.gh}, rank K/(K∩H) = {rGl.kk}",
        ["rankConditionMet"] = false,
    },
    ["promotedPhysicalMassClaimCount"] = 0, ["claimBoundary"] = boundary, ["runtimeSeconds"] = System.Math.Round(seconds, 1),
};
string dir = Path.Combine(FindStudyDir(), "output");
Directory.CreateDirectory(dir);
var opt = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(dir, "fibre_dependent_chirality_route_audit.json"), JsonSerializer.Serialize(full, opt));
File.WriteAllText(Path.Combine(dir, "fibre_dependent_chirality_route_audit_summary.json"), JsonSerializer.Serialize(summary, opt));
Console.WriteLine($"predictions held: {predictions.Count(x => (bool)x["held"])}/{predictions.Count}");
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
Console.WriteLine($"promotedPhysicalMassClaimCount: 0; runtime {seconds:F1} s");
return 0;

static string FindStudyDir()
{
    const string name = "phase657_fibre_dependent_chirality_route_audit_001";
    var d = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (d is not null)
    {
        string c = Path.Combine(d.FullName, "studies", name);
        if (Directory.Exists(c)) return c;
        if (d.Name == name) return d.FullName;
        d = d.Parent;
    }
    return Path.Combine(AppContext.BaseDirectory, "..", "..", "..");
}
