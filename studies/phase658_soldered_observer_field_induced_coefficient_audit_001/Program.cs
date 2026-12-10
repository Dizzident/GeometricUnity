using System.Diagnostics;
using System.Text.Json;
using Phase633;
using Phase652;
using Phase658;

// Phase658: soldered branch + unit time-like "observer field" u. OUR construction; not the author's theory; no prediction.
// Signature (+,-,-,-), u.u = +1. Exact rational arithmetic only.

var sw = Stopwatch.StartNew();
var checks = new List<Dictionary<string, object>>();
var predictions = new List<Dictionary<string, object>>();
var tables = new Dictionary<string, object>();
var rng = new Random(658);

void Check(string id, bool ok, string detail)
{
    checks.Add(new() { ["checkId"] = id, ["passed"] = ok, ["detail"] = detail });
    Console.WriteLine($"[{(ok ? "ok" : "FAIL")}] {id}: {detail}");
}
void Predict(string id, bool held, string detail)
{
    predictions.Add(new() { ["predictionId"] = id, ["held"] = held, ["detail"] = detail });
    Console.WriteLine($"   prediction {id}: {(held ? "held" : "REFUTED")} - {detail}");
}
Fr F(long n, long d = 1) => Fr.Of(n, d);
Fr Rnd() => Fr.Of(rng.Next(-12, 13), rng.Next(1, 5));
string In((int pos, int neg, int zero) t) => t.zero == 0 ? $"({t.pos},{t.neg})" : $"({t.pos},{t.neg},{t.zero})";

int[] eta = [1, -1, -1, -1];
var etaM = Mx.Diag(1, -1, -1, -1);
var mb = new MetricBundle(eta);
Fr Dot(Fr[] a, Fr[] b) { Fr s = Fr.Zero; for (int i = 0; i < 4; i++) s += (Fr)eta[i] * a[i] * b[i]; return s; }
Fr[][] us =
[
    [1, 0, 0, 0], [F(5, 4), F(3, 4), 0, 0], [3, 2, 2, 0], [2, 1, 1, 1], [7, 4, 4, 4],
];
bool unitOk = us.All(u => (Dot(u, u) - Fr.One).IsZero);

// R_u = 2 u u^flat - 1 as an endomorphism (polynomial in u, also evaluated off the unit hyperboloid for derivatives).
Fr[,] Refl(Fr[] u)
{
    var r = Mx.Zero(4);
    for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) r[a, b] = (Fr)2 * u[a] * (Fr)eta[b] * u[b] - (a == b ? Fr.One : Fr.Zero);
    return r;
}
Fr[] SymCoords(Fr[,] h) => mb.Pairs.Select(p => h[p.mu, p.nu]).ToArray();
Fr[,] SymOp(Func<Fr[,], Fr[,]> f)
{
    var m = Mx.Zero(10);
    for (int a = 0; a < 10; a++)
    {
        var c = SymCoords(f(mb.BasisMatrix(a)));
        for (int i = 0; i < 10; i++) m[i, a] = c[i];
    }
    return m;
}
Fr[,] Theta(Fr[] u) { var r = Refl(u); return SymOp(h => Mx.Mul(Mx.T(r), Mx.Mul(h, r))); }
var rhoTr = SymOp(h =>
{
    Fr t = Fr.Zero;
    for (int i = 0; i < 4; i++) t += (Fr)eta[i] * h[i, i];
    return Mx.Sub(h, Mx.Scale(t * F(1, 2), etaM));
});
bool IsSym(Fr[,] m) => Mx.Eq(m, Mx.T(m));
Fr[,] Mul3(Fr[,] a, Fr[,] b, Fr[,] c) => Mx.Mul(a, Mx.Mul(b, c));

// ===================================================================== 1. The collapse
Console.WriteLine("== 1. collapse ==");
Fr[] lambdas = [F(-1), F(0), F(1, 8), F(1, 4), F(1, 3), F(1, 2), F(1), F(3)];
{
    bool allOk = unitOk, symOk = true, sigmaOk = true;
    var rows = new List<object>();
    foreach (var lam in lambdas)
    {
        var g = mb.GMatrix(lam);
        var inG = Mx.Inertia(g);
        var seenTheta = new HashSet<string>();
        var seenSigma = new HashSet<string>();
        foreach (var u in us)
        {
            var th = Theta(u);
            var a = Mx.Mul(g, th);
            var b = Mul3(g, th, rhoTr);
            symOk &= IsSym(a) && IsSym(b) && Mx.Eq(Mx.Mul(th, th), Mx.Id(10)) && Mx.Eq(Mx.Mul(th, rhoTr), Mx.Mul(rhoTr, th))
                     && Mx.Eq(Mul3(Mx.T(th), g, th), g) && Mx.Eq(Mul3(Mx.T(rhoTr), g, rhoTr), g);
            seenTheta.Add(In(Mx.Inertia(a)));
            seenSigma.Add(In(Mx.Inertia(b)));
        }
        int cmp = (lam - F(1, 4)).Sign;
        string expG = cmp < 0 ? "(7,3)" : cmp == 0 ? "(6,3,1)" : "(6,4)";
        string expTheta = cmp < 0 ? "(10,0)" : cmp == 0 ? "(9,0,1)" : "(9,1)";
        string expSigma = cmp < 0 ? "(9,1)" : cmp == 0 ? "(9,0,1)" : "(10,0)";
        allOk &= In(inG) == expG && seenTheta.SetEquals(new[] { expTheta });
        sigmaOk &= seenSigma.SetEquals(new[] { expSigma });
        rows.Add(new Dictionary<string, object>
        {
            ["lambda"] = lam.ToString(), ["inertiaGLambda"] = In(inG),
            ["inertiaOfGLambdaThetaU"] = string.Join("|", seenTheta), ["inertiaOfGLambdaThetaURhoTrace"] = string.Join("|", seenSigma),
        });
    }
    tables["fibreFormInertiaVersusLambda"] = rows;
    Check("C01-theta-u-form-inertia-vs-lambda", allOk && symOk,
        "G_lambda(h, theta_u k): (10,0) for lambda<1/4, (9,0,1) at 1/4, (9,1) for lambda>1/4, at 5 rational unit time-like u and 8 lambda; theta_u is a G_lambda-isometric involution commuting with the trace reflection [computed]");
    Check("C02-trace-reflection-needed-on-6-4-branch", sigmaOk,
        "G_lambda(h, theta_u rho_tr k): (10,0) for lambda>1/4 and (9,1) for lambda<1/4: on the (6,4) branch positivity needs the u-independent trace reflection in addition to u [computed]");
    Predict("P1", allOk && symOk && sigmaOk, "observer field alone is positive on the fibre only for lambda<1/4; (9,1) on the draft's (6,4) branch");
}

// so(G_lambda), Cartan property
{
    bool ok = true;
    var rows = new List<object>();
    foreach (var lam in new[] { F(1, 2), F(3) })
    {
        var g = mb.GMatrix(lam);
        var gi = Curv.Inverse(g);
        var alg = new List<Fr[,]>();
        for (int i = 0; i < 10; i++)
            for (int j = i + 1; j < 10; j++)
            {
                var a = Mx.Zero(10);
                a[i, j] = Fr.One; a[j, i] = -Fr.One;
                alg.Add(Mx.Mul(gi, a));
            }
        foreach (var u in new[] { us[0], us[3] })
        {
            var th = Theta(u);
            foreach (var (name, sg) in new[] { ("theta_u", th), ("sigma_u = theta_u rho_tr", Mx.Mul(th, rhoTr)) })
            {
                var conj = alg.Select(x => Mul3(sg, x, sg)).ToList();
                int moved = Mx.Rank(alg.Select((x, i) => Mx.Sub(conj[i], x)));
                var gram = Mx.Zero(45);
                for (int i = 0; i < 45; i++)
                    for (int j = i; j < 45; j++)
                    {
                        Fr s = Fr.Zero;
                        for (int p = 0; p < 10; p++) for (int q = 0; q < 10; q++) if (!alg[i][p, q].IsZero && !conj[j][q, p].IsZero) s += alg[i][p, q] * conj[j][q, p];
                        gram[i, j] = -s; gram[j, i] = -s;
                    }
                var inr = Mx.Inertia(gram);
                bool theta = name == "theta_u";
                ok &= theta ? (45 - moved == 24 && In(inr) == "(36,9)") : (45 - moved == 21 && In(inr) == "(45,0)");
                rows.Add(new Dictionary<string, object>
                {
                    ["lambda"] = lam.ToString(), ["u"] = string.Join(",", u.Select(x => x.ToString())), ["involution"] = name,
                    ["fixedSubalgebraDim"] = 45 - moved, ["dressedAdjointFormInertia"] = In(inr), ["isCartanInvolution"] = In(inr) == "(45,0)",
                });
            }
        }
    }
    tables["cartanInvolutionOfFibreAlgebra"] = rows;
    Check("C03-cartan-involution-of-so-6-4", ok,
        "on so(G_lambda) (45-dim, lambda = 1/2 and 3, two u): Ad(theta_u) fixes 24 dims with dressed form (36,9) - not Cartan; Ad(theta_u rho_tr) fixes 21 = so(6)+so(4) with dressed form (45,0) - Cartan [computed]");
    Predict("P2", ok, "theta_u alone is not a Cartan involution of so(6,4); with the trace reflection it is");
}

// Lorentz generators and the embedding
var lor = new List<Fr[,]>();   // order: boosts 01,02,03 then rotations 12,13,23
var lorPairs = new List<(int a, int b)> { (0, 1), (0, 2), (0, 3), (1, 2), (1, 3), (2, 3) };
foreach (var (a, b) in lorPairs)
{
    var m = Mx.Zero(4);
    m[a, b] = (Fr)eta[a]; m[b, a] = -(Fr)eta[b];
    lor.Add(m);
}
Fr[,] RhoSym(Fr[,] l) => SymOp(h => Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(Mx.T(l), h), Mx.Mul(h, l))));
{
    bool ok = true;
    int imgDim = 0, stabDim = 0, tangentRank = 0;
    foreach (var lam in new[] { F(1, 2), F(3) })
    {
        var g = mb.GMatrix(lam);
        var rho = lor.Select(RhoSym).ToList();
        ok &= rho.All(r => Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(r), g), Mx.Mul(g, r)))) && rho.All(r => Mx.Eq(Mx.Mul(r, rhoTr), Mx.Mul(rhoTr, r)));
        imgDim = Mx.Rank(rho);
        ok &= imgDim == 6;
        foreach (var u in us)
        {
            var sg = Mx.Mul(Theta(u), rhoTr);
            var moved = rho.Select(r => Mx.Sub(Mul3(sg, r, sg), r)).ToList();
            var ker = Mx.NullSpace(Enumerable.Range(0, 100).Select(e => moved.Select(m => m[e / 10, e % 10]).ToArray()), 6);
            stabDim = ker.Count;
            bool killsU = ker.All(k => Util.Apply(Mx.Combo(lor, k), u).All(x => x.IsZero));
            tangentRank = Mx.Rank(rho.Select(r => Mx.Comm(r, sg)));
            ok &= stabDim == 3 && killsU && tangentRank == 3;
        }
    }
    tables["collapseCounts"] = new Dictionary<string, object>
    {
        ["fibreAlgebraDim"] = 45, ["maximalCompactDim"] = 21, ["cosetDimAbstract"] = 24,
        ["solderedLorentzImageDim"] = imgDim, ["stabiliserOfInducedStructureInSolderedImage"] = stabDim,
        ["reachableReferenceStructuresDim"] = tangentRank,
        ["alternativeFullPositiveMetricOnXDim"] = 10,
        ["note"] = "24 -> 3: the reachable structures are SO(1,3)/SO(3); a full positive-definite metric on X instead of u would have 10 components (GL(4)/O(4)); u and -u give the same structure",
    };
    Check("C04-collapse-24-to-3", ok,
        $"image of so(1,3) in so(G_lambda) has dim {imgDim} and commutes with the trace reflection; stabiliser of sigma_u in it is the so(3) fixing u (dim {stabDim}); tangent of u -> sigma_u has rank {tangentRank}; abstract coset dim 45-21 = 24 [computed, 2 lambda x 5 u]");
    Predict("P3", ok, "collapse 24 -> 3 with stabiliser so(3)");
}

// alternative reference: positive metric q on X (here q = g_E) acting through the Frobenius-type family
{
    bool ok = true;
    foreach (var u in us)
    {
        var r = Refl(u);
        var qi = Mx.Mul(r, etaM); // g_E^{-1} = 2 u u - eta^{-1}
        Fr[,] Gq(Fr mu)
        {
            var m = Mx.Zero(10);
            for (int a = 0; a < 10; a++) for (int b = 0; b < 10; b++)
            {
                var x = Mx.Mul(qi, mb.BasisMatrix(a)); var y = Mx.Mul(qi, mb.BasisMatrix(b));
                m[a, b] = Mx.Tr(Mx.Mul(x, y)) - mu * Mx.Tr(x) * Mx.Tr(y);
            }
            return m;
        }
        ok &= Mx.Eq(Gq(F(0)), Mx.Mul(mb.GMatrix(F(0)), Theta(u)));
        ok &= In(Mx.Inertia(Gq(F(1, 8)))) == "(10,0)" && In(Mx.Inertia(Gq(F(1, 2)))) == "(9,1)";
    }
    Check("C05-alternative-positive-metric-reference", ok,
        "the Frobenius-type form built from g_E alone equals G_0(h, theta_u k); its trace-modified family is positive for mu<1/4 [computed]; a general positive metric on X would be a 10-component reference field [noted, not pursued]");
}

// ===================================================================== 2. Representations and the sigma-model term
Console.WriteLine("== 2. induced action ==");
Fr[,] Kron(Fr[,] a, Fr[,] b)
{
    int n = a.GetLength(0), m = b.GetLength(0);
    var r = Mx.Zero(n * m);
    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) for (int k = 0; k < m; k++) for (int l = 0; l < m; l++) r[i * m + k, j * m + l] = a[i, j] * b[k, l];
    return r;
}
Fr[,] M2(int a, int b, int c, int d) { var m = Mx.Zero(2); m[0, 0] = a; m[0, 1] = b; m[1, 0] = c; m[1, 1] = d; return m; }
var eps2 = M2(0, 1, -1, 0); var s1m = M2(0, 1, 1, 0); var s3m = M2(1, 0, 0, -1); var id2 = Mx.Id(2);
// real (Majorana) generators with {G_a,G_b} = 2 diag(-1,1,1,1): Cl(3,1) = M_4(R); the Dirac representation is its complexification.
Fr[][,] gam = [Kron(eps2, id2), Kron(s1m, id2), Kron(s3m, s1m), Kron(s3m, s3m)];
var cMat = gam[0];
bool cliffOk = true;
for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++)
    cliffOk &= Mx.Eq(Mx.Add(Mx.Mul(gam[a], gam[b]), Mx.Mul(gam[b], gam[a])), Mx.Scale(a == b ? (Fr)(-2 * eta[a]) : Fr.Zero, Mx.Id(4)));
Fr[,] Slash(Fr[] u) => Mx.Lin((u[0], gam[0]), (u[1], gam[1]), (u[2], gam[2]), (u[3], gam[3]));

Fr[,] MVec(Fr[] u, Fr al, Fr be)
{
    var m = Mx.Zero(4);
    for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) m[a, b] = (al + be) * (Fr)(eta[a] * eta[b]) * u[a] * u[b] - (a == b ? be * (Fr)eta[a] : Fr.Zero);
    return m;
}
Fr[,] MSym(Fr[] u, Fr lam) => Mul3(mb.GMatrix(lam), Theta(u), rhoTr);
Fr[,] MAd(Fr[] u, Fr ak, Fr ap)
{
    var r = Refl(u);
    var m = Mx.Zero(6);
    for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++)
        m[a, b] = -(ak - ap) * F(1, 2) * Mx.Tr(Mx.Mul(lor[a], lor[b])) - (ak + ap) * F(1, 2) * Mx.Tr(Mx.Mul(Mx.Mul(lor[a], r), Mx.Mul(lor[b], r)));
    return m;
}
Fr[,] MSpin(Fr[] u) => Mx.Scale(-Fr.One, Mx.Mul(cMat, Slash(u)));

Fr[] AddV(Fr[] a, Fr t, Fr[] b) => a.Select((x, i) => x + t * b[i]).ToArray();
// exact first derivative along w of a matrix polynomial of degree <= 4 in u (five-point formula)
Fr[,] DerivAlong(Func<Fr[], Fr[,]> m, Fr[] u, Fr[] w) =>
    Mx.Lin((F(8, 12), m(AddV(u, F(1), w))), (F(-8, 12), m(AddV(u, F(-1), w))), (F(-1, 12), m(AddV(u, F(2), w))), (F(1, 12), m(AddV(u, F(-2), w))));
Fr[] Tangent(Fr[] u) { Fr[] r = [Rnd(), Rnd(), Rnd(), Rnd()]; return AddV(r, -Dot(r, u), u); }
Fr TraceForm(Func<Fr[], Fr[,]> m, Fr[] u, Fr[] w1, Fr[] w2)
{
    var mi = Curv.Inverse(m(u));
    return Mx.Tr(Mx.Mul(Mx.Mul(mi, DerivAlong(m, u, w1)), Mx.Mul(mi, DerivAlong(m, u, w2))));
}

{
    // positivity of every dressed form at every u
    bool pos = cliffOk;
    foreach (var u in us)
    {
        pos &= In(Mx.Inertia(MVec(u, 1, 1))) == "(4,0)" && In(Mx.Inertia(MVec(u, 3, F(2, 5)))) == "(4,0)";
        pos &= In(Mx.Inertia(MSym(u, F(1, 2)))) == "(10,0)" && In(Mx.Inertia(MSym(u, 3))) == "(10,0)";
        pos &= In(Mx.Inertia(MAd(u, 1, 1))) == "(6,0)" && In(Mx.Inertia(MAd(u, F(2, 3), 5))) == "(6,0)";
        var ms = MSpin(u);
        pos &= IsSym(ms) && In(Mx.Inertia(ms)) == "(4,0)";
    }
    pos &= Mx.Eq(MVec(us[0], 1, 1), Mx.Id(4)) && Mx.Eq(MSpin(us[0]), Mx.Id(4)) && Mx.Eq(MAd(us[0], 1, 1), Mx.Scale(2, Mx.Id(6)));
    Check("C06-positivity-of-dressed-forms", pos,
        "vector g_E (4,0), fibre G_lambda sigma_u (10,0), adjoint Cartan form (6,0), Majorana spinor form -C u-slash (4,0) at 5 rational unit time-like u, including unequal block weights; identity matrices at u = (1,0,0,0) [computed]");
}

// covariance under rational Lorentz transformations built from rational spin-group elements
{
    Fr[,] Sp(Fr a, Fr b, int i, int j) => Mx.Lin((a, Mx.Id(4)), (b, Mx.Mul(gam[i], gam[j])));
    var sA = Sp(F(5, 4), F(3, 4), 0, 1);                       // boost, half-rapidity cosh 5/4
    var sB = Mul3(sA, Sp(F(4, 5), F(3, 5), 1, 2), Sp(F(13, 12), F(5, 12), 0, 3)); // boost.rotation.boost
    bool ok = true;
    var lams = new List<string>();
    foreach (var s in new[] { sA, sB })
    {
        var si = Curv.Inverse(s);
        var lam = Mx.Zero(4);
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++)
            lam[a, b] = -(Fr)eta[a] * Mx.Tr(Mx.Mul(gam[a], Mul3(s, gam[b], si))) * F(1, 4);
        for (int b = 0; b < 4; b++)
            ok &= Mx.Eq(Mul3(s, gam[b], si), Mx.Lin((lam[0, b], gam[0]), (lam[1, b], gam[1]), (lam[2, b], gam[2]), (lam[3, b], gam[3])));
        ok &= Mx.Eq(Mul3(Mx.T(lam), etaM, lam), etaM) && Mx.Eq(Mul3(Mx.T(s), cMat, s), cMat);
        var li = Curv.Inverse(lam);
        var rhoS = SymOp(h => Mul3(Mx.T(li), h, li));
        var rhoA = Mx.Zero(6);
        for (int b = 0; b < 6; b++)
        {
            var img = Mx.Mul(etaM, Mul3(lam, lor[b], li));
            for (int a = 0; a < 6; a++) rhoA[a, b] = img[lorPairs[a].a, lorPairs[a].b];
        }
        foreach (var u in us)
        {
            var v = Util.Apply(lam, u);
            ok &= (Dot(v, v) - Fr.One).IsZero;
            ok &= Mx.Eq(Mul3(Mx.T(lam), MVec(v, 3, F(2, 5)), lam), MVec(u, 3, F(2, 5)));
            ok &= Mx.Eq(Mul3(Mx.T(rhoS), MSym(v, F(1, 2)), rhoS), MSym(u, F(1, 2)));
            ok &= Mx.Eq(Mul3(Mx.T(rhoA), MAd(v, F(2, 3), 5), rhoA), MAd(u, F(2, 3), 5));
            ok &= Mx.Eq(Mul3(Mx.T(s), MSpin(v), s), MSpin(u));
            ok &= In(Mx.Inertia(MSym(v, F(1, 2)))) == "(10,0)" && In(Mx.Inertia(MSpin(v))) == "(4,0)";
        }
        lams.Add(string.Join(" ; ", Enumerable.Range(0, 4).Select(a => string.Join(",", Enumerable.Range(0, 4).Select(b => lam[a, b].ToString())))));
    }
    tables["rationalLorentzTransformationsUsed"] = lams;
    Check("C07-covariance-under-rational-boosts", ok,
        "rho(L)^T M(L u) rho(L) = M(u) for vector, fibre, adjoint and spinor forms under a rational boost and a rational boost.rotation.boost, at 5 u; L derived from a rational spin-group element [computed]");
}

// sigma-model traces
var kappa = new Dictionary<string, Fr> { ["vector"] = 1, ["fibreSym2"] = 6, ["adjoint"] = 2, ["spinor"] = F(1, 2) };
{
    bool ok = true, lamIndep = true, weightOk = true;
    int samples = 0;
    foreach (var u in us)
        for (int rep = 0; rep < 2; rep++)
        {
            var w1 = Tangent(u); var w2 = Tangent(u);
            foreach (var (a, b) in new[] { (w1, w1), (w1, w2), (w2, w2) })
            {
                Fr g12 = Dot(a, b);
                ok &= (TraceForm(x => MVec(x, 1, 1), u, a, b) + (Fr)8 * g12).IsZero;
                ok &= (TraceForm(x => MAd(x, 1, 1), u, a, b) + (Fr)16 * g12).IsZero;
                ok &= (TraceForm(MSpin, u, a, b) + (Fr)4 * g12).IsZero;
                foreach (var lam in new[] { F(1, 2), F(3), F(1, 3) })
                    lamIndep &= (TraceForm(x => MSym(x, lam), u, a, b) + (Fr)48 * g12).IsZero;
                Fr al = F(3), be = F(2, 5), ak = F(2, 3), ap = F(5);
                weightOk &= (TraceForm(x => MVec(x, al, be), u, a, b) + (Fr)8 * (al + be) * (al + be) / ((Fr)4 * al * be) * g12).IsZero;
                weightOk &= (TraceForm(x => MAd(x, ak, ap), u, a, b) + (Fr)16 * (ak + ap) * (ak + ap) / ((Fr)4 * ak * ap) * g12).IsZero;
                samples++;
            }
        }
    tables["sigmaModelTermPerRepresentation"] = new Dictionary<string, object>
    {
        ["statement"] = "tr_rho(M^-1 D_c M M^-1 D_d M) = -8 kappa_rho g(D_c u, D_d u); with (f^2/8) and derivative index contracted with g this is -kappa_rho f^2 K1",
        ["kappa"] = kappa.ToDictionary(k => k.Key, k => (object)k.Value.ToString()),
        ["lambdaDependence"] = "none (lambda = 1/3, 1/2, 3 give the same value)",
        ["unequalBlockWeights"] = "multiply by (a+b)^2/(4ab) >= 1; still pure K1",
        ["inducedCoefficients"] = "c1 = eps := f_eff^2/E with f_eff^2 = sum over representations of kappa_rho * weight factor * f_rho^2; c2 = c3 = c4 = 0",
        ["samples"] = samples,
    };
    Check("C08-sigma-term-is-pure-K1-all-representations", ok && lamIndep,
        $"tr(M^-1 D_c M M^-1 D_d M) = -8 kappa g(D_c u, D_d u), kappa = 1 (vector), 6 (fibre, lambda-independent), 2 (adjoint), 1/2 (spinor): {samples} exact samples at 5 u [computed]");
    Check("C09-unequal-block-weights-only-rescale", weightOk,
        "vector form a u u + b (u u - g) and adjoint form a_k (rotations) + a_p (boosts): same invariant times (a+b)^2/(4ab) [computed]");
    Predict("P5", ok && lamIndep && weightOk, "phase640-form kinetic term is pure K1 with weights 1 : 6 : 2 : 1/2; lambda drops out");
}

// soldered contractions
{
    bool ok = true;
    for (int trial = 0; trial < 6; trial++)
    {
        var u = us[trial % us.Length];
        var w = Mx.Zero(4); // w[a,b] = nabla_a u_b with w_ab u^b = 0
        for (int a = 0; a < 4; a++)
        {
            Fr[] row = [Rnd(), Rnd(), Rnd(), Rnd()];
            Fr proj = Fr.Zero;
            for (int b = 0; b < 4; b++) proj += row[b] * u[b];
            for (int b = 0; b < 4; b++) w[a, b] = row[b] - proj * (Fr)eta[b] * u[b];
        }
        var r = Refl(u);
        var p = new Fr[4][,];
        for (int a = 0; a < 4; a++)
        {
            Fr[] wa = Enumerable.Range(0, 4).Select(b => (Fr)eta[b] * w[a, b]).ToArray();
            p[a] = Mx.Mul(r, DerivAlong(Refl, u, wa));
        }
        Fr Pl(int a, int b, int c) => (Fr)eta[b] * p[a][b, c];
        Fr i1 = Fr.Zero, i2 = Fr.Zero, i3 = Fr.Zero, k1 = Fr.Zero, k2 = Fr.Zero, k3 = Fr.Zero, k4 = Fr.Zero, trg = Fr.Zero, trE = Fr.Zero;
        bool antisym = true;
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) for (int c = 0; c < 4; c++)
        {
            Fr e = (Fr)(eta[a] * eta[b] * eta[c]);
            i1 += e * Pl(a, b, c) * Pl(a, b, c);
            i2 += e * Pl(a, b, c) * Pl(b, a, c);
            antisym &= (Pl(a, b, c) + Pl(a, c, b)).IsZero;
        }
        for (int c = 0; c < 4; c++)
        {
            Fr t = Fr.Zero;
            for (int a = 0; a < 4; a++) t += p[a][a, c];
            i3 += (Fr)eta[c] * t * t;
        }
        Fr tr = Fr.Zero;
        var acc = new Fr[4];
        for (int b = 0; b < 4; b++) { acc[b] = Fr.Zero; for (int a = 0; a < 4; a++) acc[b] += u[a] * w[a, b]; }
        for (int a = 0; a < 4; a++)
        {
            tr += (Fr)eta[a] * w[a, a];
            k4 += (Fr)eta[a] * acc[a] * acc[a];
            for (int b = 0; b < 4; b++)
            {
                k1 += (Fr)(eta[a] * eta[b]) * w[a, b] * w[a, b];
                k3 += (Fr)(eta[a] * eta[b]) * w[a, b] * w[b, a];
                Fr tt = Mx.Tr(Mx.Mul(p[a], p[b]));
                if (a == b) trg += (Fr)eta[a] * tt;
                trE += ((Fr)2 * u[a] * u[b] - (a == b ? (Fr)eta[a] : Fr.Zero)) * tt;
            }
        }
        k2 = tr * tr;
        ok &= antisym && (i1 - (Fr)8 * k1).IsZero && (i2 - (Fr)4 * (k3 + k4)).IsZero && (i3 - (Fr)4 * (k2 + k4)).IsZero
              && (trg + (Fr)8 * k1).IsZero && (trE + (Fr)8 * ((Fr)2 * k4 - k1)).IsZero;
    }
    tables["solderedContractions"] = new Dictionary<string, object>
    {
        ["P"] = "P_abc = g_bd (M^-1 nabla_a M)^d_c = 2 (u_b nabla_a u_c - u_c nabla_a u_b), antisymmetric in bc",
        ["forcedByPhase640Form"] = "g^ab tr(P_a P_b) = -P_abc P^abc = -8 K1",
        ["newSolderedGOnly"] = new[] { "P_abc P^bac = 4 (K3 + K4)", "(P^a_ac)(P^b_b^c) = 4 (K2 + K4)" },
        ["gOnlyClass"] = "three invariants; coefficients obey c4 = c2 + c3",
        ["withUInContraction"] = "g_E^ab tr(P_a P_b) = -8 (2 K4 - K1); with u allowed all four K_i are independent (plus one parity-odd invariant)",
    };
    Check("C10-soldered-contractions", ok,
        "P_abc P^abc = 8 K1, P_abc P^bac = 4 (K3+K4), trace^2 = 4 (K2+K4), g^ab tr(P_a P_b) = -8 K1, g_E^ab tr(P_a P_b) = -8 (2 K4 - K1): 6 exact random samples [computed]");
    Predict("P6", ok, "three g-only soldered invariants with c4 = c2 + c3");
}

// --------------------------------------------------------------- invariant-form counts
Fr[] TensorAct(Fr[,] l, Fr[] t, int k)
{
    int n = t.Length;
    var r = new Fr[n];
    for (int i = 0; i < n; i++) r[i] = Fr.Zero;
    for (int idx = 0; idx < n; idx++)
    {
        if (t[idx].IsZero) continue;
        for (int slot = 0, stride = 1; slot < k; slot++, stride *= 4)
        {
            int c = (idx / stride) % 4;
            for (int a = 0; a < 4; a++)
                if (!l[c, a].IsZero) r[idx + (a - c) * stride] -= l[c, a] * t[idx];
        }
    }
    return r;
}
Fr[] TensorParity(Fr[] t, int k)
{
    var r = new Fr[t.Length];
    for (int idx = 0; idx < t.Length; idx++)
    {
        int sign = 1;
        for (int slot = 0, x = idx; slot < k; slot++, x /= 4) if (x % 4 != 0) sign = -sign;
        r[idx] = (Fr)sign * t[idx];
    }
    return r;
}
Fr[,] RestrictOp(List<Fr[]> basis, Func<Fr[], Fr[]> op)
{
    int d = basis.Count, n = basis[0].Length;
    var gram = Mx.Zero(d);
    for (int i = 0; i < d; i++) for (int j = 0; j < d; j++) { Fr s = Fr.Zero; for (int k = 0; k < n; k++) if (!basis[i][k].IsZero && !basis[j][k].IsZero) s += basis[i][k] * basis[j][k]; gram[i, j] = s; }
    var gi = Curv.Inverse(gram);
    var m = Mx.Zero(d);
    for (int j = 0; j < d; j++)
    {
        var img = op(basis[j]);
        var rhs = new Fr[d];
        for (int i = 0; i < d; i++) { Fr s = Fr.Zero; for (int k = 0; k < n; k++) if (!basis[i][k].IsZero && !img[k].IsZero) s += basis[i][k] * img[k]; rhs[i] = s; }
        var x = Util.Apply(gi, rhs);
        for (int k = 0; k < n; k++)
        {
            Fr s = img[k];
            for (int i = 0; i < d; i++) if (!x[i].IsZero) s -= x[i] * basis[i][k];
            if (!s.IsZero) throw new InvalidOperationException("subspace not invariant");
        }
        for (int i = 0; i < d; i++) m[i, j] = x[i];
    }
    return m;
}
int InvForms(List<Fr[,]> algebra, List<Fr[,]> group)
{
    int n = (algebra.Count > 0 ? algebra[0] : group[0]).GetLength(0);
    int width = (algebra.Count + group.Count) * n * n;
    var rows = new List<Fr[]>();
    for (int i = 0; i < n; i++)
        for (int j = i; j < n; j++)
        {
            var row = new Fr[width];
            for (int k = 0; k < width; k++) row[k] = Fr.Zero;
            int off = 0;
            foreach (var rho in algebra)
            {
                // (rho^T E + E rho)[a,b], E = e_i e_j^T + e_j e_i^T (or e_i e_i^T)
                for (int a = 0; a < n; a++)
                {
                    row[off + a * n + j] += rho[i, a];
                    row[off + i * n + a] += rho[j, a];
                    if (i != j) { row[off + a * n + i] += rho[j, a]; row[off + j * n + a] += rho[i, a]; }
                }
                off += n * n;
            }
            foreach (var g in group)
            {
                for (int a = 0; a < n; a++) for (int b = 0; b < n; b++)
                {
                    Fr v = g[i, a] * g[j, b] + (i != j ? g[j, a] * g[i, b] : Fr.Zero);
                    if ((a == i && b == j) || (a == j && b == i)) v -= Fr.One;
                    row[off + a * n + b] = v;
                }
                off += n * n;
            }
            rows.Add(row);
        }
    return rows.Count - Mx.Rank(rows);
}
List<Fr[]> TensorBasis(int k, Func<int[], bool> keep, Func<int[], IEnumerable<(int[] idx, int sign)>> expand)
{
    int n = 1; for (int i = 0; i < k; i++) n *= 4;
    var list = new List<Fr[]>();
    for (int idx = 0; idx < n; idx++)
    {
        var ix = new int[k];
        for (int s = 0, x = idx; s < k; s++, x /= 4) ix[s] = x % 4;
        if (!keep(ix)) continue;
        var v = new Fr[n];
        for (int i = 0; i < n; i++) v[i] = Fr.Zero;
        foreach (var (jx, sign) in expand(ix))
        {
            int f = 0;
            for (int s = k - 1; s >= 0; s--) f = f * 4 + jx[s];
            v[f] += (Fr)sign;
        }
        list.Add(v);
    }
    return list;
}
var rotGens = new List<Fr[,]> { lor[3], lor[4] };          // J_12, J_13 generate so(3) (their commutator is J_23)
var lorGens = new List<Fr[,]> { lor[3], lor[4], lor[0] };   // together with one boost they generate so(1,3)
bool gensOk = Mx.Rank(new[] { lor[3], lor[4], Mx.Comm(lor[3], lor[4]) }) == 3
              && Mx.Rank(new[] { lor[3], lor[4], Mx.Comm(lor[3], lor[4]), lor[0], Mx.Comm(lor[3], lor[0]), Mx.Comm(lor[4], lor[0]) }) == 6;
var spaces = new Dictionary<string, (int k, List<Fr[]> basis)>
{
    ["vector"] = (1, TensorBasis(1, _ => true, ix => [(ix, 1)])),
    ["boosts"] = (2, TensorBasis(2, ix => ix[0] == 0 && ix[1] > 0, ix => [(ix, 1), ([ix[1], ix[0]], -1)])),
    ["adjoint"] = (2, TensorBasis(2, ix => ix[0] < ix[1], ix => [(ix, 1), ([ix[1], ix[0]], -1)])),
    ["fibreSym2"] = (2, TensorBasis(2, ix => ix[0] <= ix[1], ix => ix[0] == ix[1] ? [(ix, 1)] : [(ix, 1), ([ix[1], ix[0]], 1)])),
    ["gradU"] = (2, TensorBasis(2, ix => ix[1] > 0, ix => [(ix, 1)])),
    ["vectorTimesTwoForm"] = (3, TensorBasis(3, ix => ix[1] < ix[2], ix => [(ix, 1), ([ix[0], ix[2], ix[1]], -1)])),
};
// algebraic curvature tensors
{
    var rows = new List<Fr[]>();
    void Row(params (int a, int b, int c, int d, int s)[] t)
    {
        var r = new Fr[256];
        for (int i = 0; i < 256; i++) r[i] = Fr.Zero;
        foreach (var (a, b, c, d, s) in t) r[a + 4 * b + 16 * c + 64 * d] += (Fr)s;
        rows.Add(r);
    }
    for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) for (int c = 0; c < 4; c++) for (int d = 0; d < 4; d++)
    {
        Row((a, b, c, d, 1), (b, a, c, d, 1));
        Row((a, b, c, d, 1), (a, b, d, c, 1));
        Row((a, b, c, d, 1), (c, d, a, b, -1));
        Row((a, b, c, d, 1), (a, c, d, b, 1), (a, d, b, c, 1));
    }
    spaces["curvature"] = (4, Mx.NullSpace(rows, 256));
}
int Count(string space, List<Fr[,]> gens, bool parity)
{
    var (k, basis) = spaces[space];
    var alg = gens.Select(l => RestrictOp(basis, t => TensorAct(l, t, k))).ToList();
    var grp = parity ? new List<Fr[,]> { RestrictOp(basis, t => TensorParity(t, k)) } : new List<Fr[,]>();
    return InvForms(alg, grp);
}
{
    var spinRot = new List<Fr[,]> { Mx.Scale(F(1, 2), Mx.Mul(gam[1], gam[2])), Mx.Scale(F(1, 2), Mx.Mul(gam[1], gam[3])) };
    var spinLor = new List<Fr[,]>(spinRot) { Mx.Scale(F(1, 2), Mx.Mul(gam[0], gam[1])) };
    var counts = new Dictionary<string, object>
    {
        ["dims"] = spaces.ToDictionary(s => s.Key, s => (object)s.Value.basis.Count),
        ["boosts_so3"] = Count("boosts", rotGens, false),
        ["adjoint_so3"] = Count("adjoint", rotGens, false), ["adjoint_so3_parityEven"] = Count("adjoint", rotGens, true),
        ["vector_so3"] = Count("vector", rotGens, false),
        ["fibreSym2_so3"] = Count("fibreSym2", rotGens, false), ["fibreSym2_so13"] = Count("fibreSym2", lorGens, false),
        ["spinor_so3"] = InvForms(spinRot, []), ["spinor_so13"] = InvForms(spinLor, []),
        ["gradU_so3"] = Count("gradU", rotGens, false), ["gradU_so3_parityEven"] = Count("gradU", rotGens, true),
        ["curvature_so3"] = Count("curvature", rotGens, false), ["curvature_so3_parityEven"] = Count("curvature", rotGens, true),
        ["vectorTimesTwoForm_so13"] = Count("vectorTimesTwoForm", lorGens, false), ["vectorTimesTwoForm_so13_parityEven"] = Count("vectorTimesTwoForm", lorGens, true),
    };
    var (ck, cb) = spaces["curvature"];
    var curvRot = rotGens.Select(l => RestrictOp(cb, t => TensorAct(l, t, ck))).ToList();
    int linFunctionals = 20 - Mx.Rank(Enumerable.Range(0, 40).Select(r => Enumerable.Range(0, 20).Select(c => curvRot[r / 20][c, r % 20]).ToArray()));
    counts["curvatureLinearFunctionals_so3"] = linFunctionals;
    tables["invariantFormCounts"] = counts;
    int[] got =
    [
        (int)counts["boosts_so3"], (int)counts["adjoint_so3"], (int)counts["adjoint_so3_parityEven"], (int)counts["vector_so3"], (int)counts["fibreSym2_so3"],
        (int)counts["spinor_so3"], (int)counts["spinor_so13"], (int)counts["fibreSym2_so13"], (int)counts["gradU_so3"], (int)counts["gradU_so3_parityEven"],
        (int)counts["curvature_so3"], (int)counts["curvature_so3_parityEven"], linFunctionals, (int)counts["vectorTimesTwoForm_so13"], (int)counts["vectorTimesTwoForm_so13_parityEven"],
    ];
    int[] exp = [1, 3, 2, 2, 5, 1, 0, 2, 5, 4, 10, 8, 2, 5, 3];
    bool dimsOk = gensOk && spaces["curvature"].basis.Count == 20 && spaces["gradU"].basis.Count == 12 && spaces["vectorTimesTwoForm"].basis.Count == 24;
    Check("C11-coset-metric-unique", dimsOk && got[0] == 1, $"so(3)-invariant symmetric forms on the three boosts: {got[0]} (the invariant metric on SO(1,3)/SO(3) is unique up to scale) [computed]");
    Check("C12-block-normalisations-on-soldered-branch", got[1] == 3 && got[2] == 2,
        $"so(3)-invariant symmetric forms on so(1,3): {got[1]}, parity-even {got[2]} (rotation block, boost block; the third is the parity-odd rotation-boost pairing). phase651's four collapse to two [computed]");
    Check("C13-two-derivative-invariant-count", got[8] == 5 && got[9] == 4,
        $"so(3)-invariant quadratic forms on the first derivative of u (12 components): {got[8]}, parity-even {got[9]} = K1..K4 [computed]");
    Check("C14-curvature-squared-and-linear-counts", got[10] == 10 && got[11] == 8 && got[12] == 2,
        $"quadratic curvature invariants with u: {got[10]} (parity-even {got[11]}); linear curvature invariants with u: {got[12]} (R and Ric(u,u)) [computed]");
    Check("C15-other-invariant-counts", got[3] == 2 && got[4] == 5 && got[5] == 1 && got[6] == 0 && got[7] == 2 && got[13] == 5 && got[14] == 3,
        $"vector {got[3]}, fibre {got[4]} (so(3)) and {got[7]} (so(1,3): the G_lambda family), Majorana spinor {got[5]} (so(3)) and {got[6]} (so(1,3)), T x Lambda^2 under so(1,3) {got[13]} (parity-even {got[14]}) [computed]");
    Predict("P4", got.SequenceEqual(exp), $"counts got [{string.Join(",", got)}] expected [{string.Join(",", exp)}]");
}

// S2: dressed gauge-kinetic form on the soldered algebra, and S3: dressed curvature-linear contractions
{
    bool ok = true;
    for (int trial = 0; trial < 8; trial++)
    {
        var u = us[trial % us.Length];
        Fr[] xc = [Rnd(), Rnd(), Rnd(), Rnd(), Rnd(), Rnd()];
        var x = Mx.Combo(lor, xc);
        Fr ak = F(2, 3), ap = F(5);
        Fr lhs = Fr.Zero;
        var m = MAd(u, ak, ap);
        for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++) lhs += xc[a] * m[a, b] * xc[b];
        var xu = Util.Apply(x, u);
        ok &= (lhs - (-ak * Mx.Tr(Mx.Mul(x, x)) - (Fr)2 * (ak + ap) * Dot(xu, xu))).IsZero;
    }
    // curvature-linear contractions on random algebraic curvature tensors
    var cb = spaces["curvature"].basis;
    for (int trial = 0; trial < 6; trial++)
    {
        var u = us[trial % us.Length];
        var t = new Fr[256];
        for (int i = 0; i < 256; i++) t[i] = Fr.Zero;
        foreach (var b in cb) { Fr c = Rnd(); for (int i = 0; i < 256; i++) if (!b[i].IsZero) t[i] += c * b[i]; }
        Fr Rm(int a, int b, int c, int d) => t[a + 4 * b + 16 * c + 64 * d];
        Fr Ge(int a, int c) => (Fr)2 * u[a] * u[c] - (a == c ? (Fr)eta[a] : Fr.Zero);
        Fr G0(int a, int c) => a == c ? (Fr)eta[a] : Fr.Zero;
        Fr scal = Fr.Zero, ricuu = Fr.Zero, both = Fr.Zero, one = Fr.Zero;
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) for (int c = 0; c < 4; c++) for (int d = 0; d < 4; d++)
        {
            Fr r = Rm(a, b, c, d);
            if (r.IsZero) continue;
            scal += r * G0(a, c) * G0(b, d);
            ricuu += r * G0(a, c) * u[b] * u[d];
            both += r * Ge(a, c) * Ge(b, d);
            one += r * G0(a, c) * Ge(b, d);
        }
        ok &= (both - (scal - (Fr)4 * ricuu)).IsZero && (one - ((Fr)2 * ricuu - scal)).IsZero;
    }
    tables["dressedGaugeKineticTerm"] = new Dictionary<string, object>
    {
        ["form"] = "M_ad(X,X) = -a_k tr(X^2) - 2 (a_k + a_p) g(Xu, Xu) on so(1,3); with F = Riemann: -1/4 [ a_k R_mnab R^mnab - 2 (a_k + a_p) R_mnab u^b R^mna_c u^c ]",
        ["order"] = "quadratic in curvature, fourth order in derivatives of g; NOT analysed here; does not contribute to c1..c4",
        ["blockNormalisations"] = "2 parity-even (rotation, boost) on the soldered branch versus 4 in the abstract completion; 8 parity-even quadratic curvature invariants if the form indices may also be contracted with u",
    };
    tables["curvatureLinearTerms"] = new Dictionary<string, object>
    {
        ["independentInvariants"] = "R and Ric(u,u) only; Ric(u,u) = K2 - K3 + total derivative, so it is the shift c2 -> c2 + zeta, c3 -> c3 - zeta and adds no new term",
        ["bothContractionsDressed"] = "R_abcd g_E^ac g_E^bd = R - 4 Ric(u,u)  (zeta = -4)",
        ["oneContractionDressed"] = "R_abcd g^ac g_E^bd = -(R - 2 Ric(u,u))  (zeta = -2)",
        ["undressed"] = "zeta = 0 (main line)",
    };
    Check("C16-dressed-gauge-form-and-curvature-linear-contractions", ok,
        "M_ad^(a_k,a_p)(X,X) = -a_k tr X^2 - 2(a_k+a_p) g(Xu,Xu) (8 samples); R_abcd g_E^ac g_E^bd = R - 4 Ric(u,u) and R_abcd g^ac g_E^bd = 2 Ric(u,u) - R on random algebraic curvature tensors (6 samples) [computed]");
}

// ===================================================================== 3. Linearised vector-tensor theory
Console.WriteLine("== 3. linearised theory ==");
var bMap = Quad.ConstraintMap();
Fr[,] Q13(Fr[,] q) => Quad.Restrict(q, bMap);
Fr[] RndP() => [Rnd(), Rnd(), Rnd(), Rnd()];
Fr[] G13(Fr[] p, Fr[] xi) { var g = Quad.Gauge(p, xi); return [.. g.Take(10), g[11], g[12], g[13]]; }
{
    bool ricOk = true, gaugeOk = true, rankOk = true, consOk = true;
    for (int trial = 0; trial < 6; trial++)
    {
        var p = RndP();
        if (p.Any(x => x.IsZero)) { trial--; continue; }
        ricOk &= Mx.Eq(Quad.RicciUU(p), Mx.Sub(Quad.K(2, p), Quad.K(3, p)));
        var parts = new[] { Quad.ScalarCurvature(p), Quad.K(1, p), Quad.K(2, p), Quad.K(3, p), Quad.K(4, p) }.Select(Q13).ToArray();
        Fr[] c = [Rnd(), Rnd(), Rnd(), Rnd()];
        var tot = Mx.Lin((-Fr.One, parts[0]), (-c[0], parts[1]), (-c[1], parts[2]), (-c[2], parts[3]), (-c[3], parts[4]));
        for (int a = 0; a < 4; a++)
        {
            var xi = Util.Unit(4, (a, 1));
            var g14 = Quad.Gauge(p, xi);
            consOk &= (g14[10] + F(1, 2) * g14[0]).IsZero;
            var gv = G13(p, xi);
            foreach (var part in parts) gaugeOk &= Util.Apply(part, gv).All(x => x.IsZero);
        }
        rankOk &= Mx.Rank(new[] { tot }.SelectMany(m => Enumerable.Range(0, 13).Select(i => Enumerable.Range(0, 13).Select(j => m[i, j]).ToArray()))) == 9;
    }
    Check("C17-ricci-uu-equals-K2-minus-K3", ricOk,
        "second-order part of sqrt(-g) R_ab u^a u^b equals K2 - K3 as 14 x 14 quadratic forms (no unit constraint used), 6 random rational momenta [computed]; all orders: commutator identity [proved by hand]");
    Check("C18-gauge-invariance-and-rank", gaugeOk && rankOk && consOk,
        "each of sqrt(-g)R, K1..K4 is annihilated by the four linearised diffeomorphisms (delta h = d xi + d xi, delta v = -d_0 xi) on the constrained 13 variables; generic rank 9 = 13 - 4 [computed, 6 momenta]");
    Predict("P7", ricOk, "Ric(u,u) = K2 - K3 up to total derivatives at quadratic order");
}
// uniqueness of the gauge-invariant h-form and the sign of the Einstein term
{
    var rows = new List<Fr[]>();
    for (int trial = 0; trial < 3; trial++)
    {
        var p = RndP();
        var forms = Enumerable.Range(0, 4).Select(k => Quad.HForm(k, p)).ToArray();
        for (int a = 0; a < 4; a++)
        {
            var g = Quad.Gauge(p, Util.Unit(4, (a, 1)));
            var imgs = forms.Select(f => Util.Apply(f, g)).ToArray();
            for (int i = 0; i < 10; i++) rows.Add(imgs.Select(v => v[i]).ToArray());
        }
    }
    var ns = Mx.NullSpace(rows, 4);
    bool ok = ns.Count == 1;
    string combo = "";
    if (ok)
    {
        var x = ns[0];
        var p = RndP();
        var fp = Mx.Lin((x[0], Quad.HForm(0, p)), (x[1], Quad.HForm(1, p)), (x[2], Quad.HForm(2, p)), (x[3], Quad.HForm(3, p)));
        var mr = Mx.Scale(-Fr.One, Quad.ScalarCurvature(p));
        // find scale: compare a nonzero entry
        Fr scale = Fr.Zero;
        for (int i = 0; i < 14 && scale.IsZero; i++) for (int j = 0; j < 14 && scale.IsZero; j++) if (!fp[i, j].IsZero) scale = mr[i, j] / fp[i, j];
        ok &= !scale.IsZero && Mx.Eq(mr, Mx.Scale(scale, fp));
        combo = $"-sqrt(-g) R (2nd order) = {scale * x[0]} (d_c h_ab)^2 + {scale * x[1]} (d_a h^ab)^2 + {scale * x[2]} d_a h^ab d_b h + {scale * x[3]} (d h)^2";
        ok &= (scale * x[0] - F(1, 4)).IsZero;
    }
    tables["einsteinQuadraticForm"] = combo;
    Check("C19-einstein-quadratic-form-unique", ok, $"gauge-invariant two-derivative quadratic forms of h: {ns.Count}-dimensional; {combo} [computed]");
}

// symbolic sector analysis at p = (w, 0, 0, 1)
Fr[][,] OmegaParts(Func<Fr[], Fr[,]> f)
{
    var q0 = Q13(f([0, 0, 0, 1])); var qp = Q13(f([1, 0, 0, 1])); var qm = Q13(f([-1, 0, 0, 1]));
    return [q0, Mx.Lin((F(1, 2), qp), (F(-1, 2), qm)), Mx.Lin((F(1, 2), qp), (F(1, 2), qm), (-Fr.One, q0))];
}
var partR = OmegaParts(Quad.ScalarCurvature);
var partK = Enumerable.Range(1, 4).Select(i => OmegaParts(p => Quad.K(i, p))).ToArray();
bool interpOk = true;
for (int trial = 0; trial < 3; trial++)
{
    Fr w = Rnd();
    Fr[] p = [w, 0, 0, 1];
    interpOk &= Mx.Eq(Q13(Quad.K(1 + trial, p)), Mx.Lin((Fr.One, partK[trial][0]), (w, partK[trial][1]), (w * w, partK[trial][2])));
    interpOk &= Mx.Eq(Q13(Quad.ScalarCurvature(p)), Mx.Lin((Fr.One, partR[0]), (w, partR[1]), (w * w, partR[2])));
}
var wVar = MP.Var(4);
MP[,] SymbolicSector(Fr[,] basis)
{
    int n = basis.GetLength(1);
    var m = new MP[n, n];
    var r = partR.Select(x => Quad.Restrict(x, basis)).ToArray();
    var k = partK.Select(pk => pk.Select(x => Quad.Restrict(x, basis)).ToArray()).ToArray();
    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
    {
        var e = new MP();
        var wp = MP.Const(Fr.One);
        for (int d = 0; d < 3; d++)
        {
            e = e + (-r[d][i, j]) * wp;
            for (int c = 0; c < 4; c++) e = e - (k[c][d][i, j] * MP.Var(c)) * wp;
            wp = wp * wVar;
        }
        m[i, j] = e;
    }
    return m;
}
Fr[,] NumSector(MP[,] m, Fr[] c, Fr w)
{
    int n = m.GetLength(0);
    var r = Mx.Zero(n);
    Fr[] x = [c[0], c[1], c[2], c[3], w];
    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = m[i, j].Eval(x);
    return r;
}
Fr[] E13(params (int i, int c)[] e) => Util.Unit(13, e);
// variables: h00 0, h01 1, h02 2, h03 3, h11 4, h12 5, h13 6, h22 7, h23 8, h33 9, v1 10, v2 11, v3 12
var fullT = Util.Columns(13, E13((4, 1), (7, -1)), E13((5, 1)));
var fullVx = Util.Columns(13, E13((1, 1)), E13((6, 1)), E13((10, 1)));
var fullVy = Util.Columns(13, E13((2, 1)), E13((8, 1)), E13((11, 1)));
var fullS = Util.Columns(13, E13((0, 1)), E13((3, 1)), E13((9, 1)), E13((4, 1), (7, 1)), E13((12, 1)));
var secT = Util.Columns(13, E13((4, 1), (7, -1)));
var secT2 = Util.Columns(13, E13((5, 1)));
var secVx = Util.Columns(13, E13((1, 1)), E13((10, 1)));
var secVy = Util.Columns(13, E13((2, 1)), E13((11, 1)));
var secS = Util.Columns(13, E13((0, 1)), E13((4, 1), (7, 1)), E13((12, 1)));
{
    // block-diagonality in the helicity basis and transversality of the gauge slice
    bool ok = interpOk;
    var blocks = new[] { fullT, fullVx, fullVy, fullS };
    for (int trial = 0; trial < 4; trial++)
    {
        Fr w = Rnd(), kz = Rnd();
        if (kz.IsZero || w.IsZero) { trial--; continue; }
        Fr[] p = [w, 0, 0, kz];
        Fr[] c = [Rnd(), Rnd(), Rnd(), Rnd()];
        var tot = Q13(Mx.Lin((-Fr.One, Quad.ScalarCurvature(p)), (-c[0], Quad.K(1, p)), (-c[1], Quad.K(2, p)), (-c[2], Quad.K(3, p)), (-c[3], Quad.K(4, p))));
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++)
        {
            if (a == b) continue;
            int na = blocks[a].GetLength(1), nb = blocks[b].GetLength(1);
            for (int i = 0; i < na; i++) for (int j = 0; j < nb; j++)
            {
                Fr s = Fr.Zero;
                for (int x = 0; x < 13; x++) for (int y = 0; y < 13; y++) if (!blocks[a][x, i].IsZero && !blocks[b][y, j].IsZero) s += blocks[a][x, i] * tot[x, y] * blocks[b][y, j];
                ok &= s.IsZero;
            }
        }
        // the four gauge vectors project invertibly onto the dropped coordinates (h13, h23, h33, h03)
        var gs = Enumerable.Range(0, 4).Select(a => G13(p, Util.Unit(4, (a, 1)))).ToArray();
        ok &= Mx.Rank(gs.Select(g => new[] { g[6], g[8], g[9], g[3] })) == 4;
    }
    Check("C20-helicity-block-structure-and-gauge-slice", ok,
        "with momentum along z the quadratic form is block diagonal: helicity 2 (2 variables), helicity 1 (3+3), helicity 0 (5); the slice h_xz = h_yz = h_zz = h_0z = 0 is transversal to the gauge directions for every frequency [computed]");
}

var c1 = MP.Var(0); var c2 = MP.Var(1); var c3 = MP.Var(2); var c4 = MP.Var(3);
MP K_(long n) => MP.Const(F(n));
var one_ = K_(1);
var c13 = c1 + c3; var c14 = c1 + c4; var c123 = c1 + c2 + c3;
var recN = new[] { one_, K_(2) * c1 - c1 * c1 + c3 * c3, c123 * (K_(2) - c14) };
var recD = new[] { one_ - c13, K_(2) * c14 * (one_ - c13), c14 * (one_ - c13) * (K_(2) + c13 + K_(3) * c2) };

var symT = SymbolicSector(secT); var symT2 = SymbolicSector(secT2);
var symVx = SymbolicSector(secVx); var symVy = SymbolicSector(secVy); var symS = SymbolicSector(secS);
var dets = new[] { MP.Det(symT), MP.Det(symVx), MP.Det(symS) };
var lowC = new MP[3]; var highC = new MP[3];
string[] modeNames = ["spin2", "spin1", "spin0"];
{
    bool structOk = true, formulaOk = true;
    var derived = new Dictionary<string, object>();
    for (int s = 0; s < 3; s++)
    {
        var by = dets[s].ByPower(4).Where(kv => !kv.Value.IsZero).ToList();
        bool two = by.Count == 2 && by[1].Key == by[0].Key + 2;
        structOk &= two;
        lowC[s] = two ? by[0].Value : new MP();
        highC[s] = two ? by[1].Value : one_;
        bool match = two && (lowC[s] * recD[s] + highC[s] * recN[s]).IsZero;
        formulaOk &= match;
        derived[modeNames[s]] = new Dictionary<string, object>
        {
            ["gaugeFixedSectorDeterminant"] = two ? $"w^{by[0].Key} * [ ({by[1].Value}) * w^2 + ({by[0].Value}) ]" : dets[s].ToString(),
            ["speedSquared"] = two ? $"-({by[0].Value}) / ({by[1].Value})" : "n/a",
            ["equalsClosedForm"] = match,
        };
    }
    bool polTwin = (MP.Det(symVy) - MP.Det(symVx)).IsZero;
    var t2 = MP.Det(symT2).ByPower(4).Where(kv => !kv.Value.IsZero).ToList();
    bool t2Same = t2.Count == 2 && (t2[0].Value * recD[0] + t2[1].Value * recN[0]).IsZero;
    derived["closedForms"] = new Dictionary<string, object>
    {
        ["spin2"] = "1/(1 - c13)", ["spin1"] = "(2 c1 - c1^2 + c3^2)/(2 c14 (1 - c13))", ["spin0"] = "c123 (2 - c14)/(c14 (1 - c13)(2 + c13 + 3 c2))",
        ["status"] = "sector determinants derived symbolically by the program; closed forms recalled and verified as exact polynomial identities in c1..c4",
        ["multiplicities"] = "spin2: 2 (h_xx - h_yy and h_xy), spin1: 2 (x and y polarisations), spin0: 1",
    };
    tables["derivedDispersion"] = derived;
    Check("C21-sector-determinants-have-one-shell-each", structOk && polTwin && t2Same,
        "each gauge-fixed helicity-sector determinant is w^j (A w^2 + B) with polynomial A, B in c1..c4: one mass shell per polarisation; the two spin-2 and the two spin-1 polarisations have identical shells [computed symbolically]");
    Check("C22-speed-formulas-exact-polynomial-identities", formulaOk,
        "s2 = 1/(1-c13), s1 = (2c1-c1^2+c3^2)/(2 c14 (1-c13)), s0 = c123(2-c14)/(c14(1-c13)(2+c13+3c2)) hold as exact polynomial identities B*Den + A*Num = 0 in c1..c4 [computed symbolically, all c]");
    Predict("P8a", structOk && formulaOk, "recalled speed formulas reproduced by the symbolic derivation");
}

var symSecs = new[] { symT, symVx, symS };
(Fr? s, int jump, string note) Shell(int sector, Fr[] c)
{
    Fr[] x = [c[0], c[1], c[2], c[3], 0];
    Fr hi = highC[sector].Eval(x), lo = lowC[sector].Eval(x);
    if (hi.IsZero) return (null, 0, lo.IsZero ? "sector determinant vanishes identically (undetermined)" : "no shell (no w^2 term)");
    Fr s = -lo / hi;
    if (s.Sign <= 0) return (s, 0, s.Sign == 0 ? "zero speed (degenerate)" : "negative speed squared (gradient instability)");
    Fr a, b;
    try { (a, b) = Util.Bracket(s); } catch (InvalidOperationException) { return (s, 0, "speed too small to bracket (degenerate)"); }
    var below = Mx.Inertia(NumSector(symSecs[sector], c, a));
    var above = Mx.Inertia(NumSector(symSecs[sector], c, b));
    if (below.zero != 0 || above.zero != 0) return (s, 0, "bracket hit a degenerate point");
    return (s, above.pos - below.pos, above.pos - below.pos == 1 ? "positive kinetic sign" : "negative kinetic sign (ghost)");
}
(bool healthy, Fr?[] s, int[] jumps, string[] notes) Health(Fr[] c)
{
    var r = Enumerable.Range(0, 3).Select(i => Shell(i, c)).ToArray();
    return (r.All(x => x.s is not null && x.jump == 1), r.Select(x => x.s).ToArray(), r.Select(x => x.jump).ToArray(), r.Select(x => x.note).ToArray());
}

// controls
{
    // all c = 0: restrict to h only
    var z = new Fr[] { 0, 0, 0, 0 };
    var shT = Shell(0, z);
    bool ok = shT.s is Fr st && (st - Fr.One).IsZero && shT.jump == 1;
    MP ev(MP m) { var r = new MP(); foreach (var kv in m.ByPower(4)) { Fr v = kv.Value.Eval([0, 0, 0, 0, 0]); r = r + v * PowW(kv.Key); } return r; }
    var dv = ev(MP.Det(SymbolicSector(Util.Columns(13, E13((1, 1))))));
    var ds = ev(MP.Det(SymbolicSector(Util.Columns(13, E13((0, 1)), E13((4, 1), (7, 1))))));
    bool noOther = dv.T.Count == 1 && ds.T.Count == 1;
    // the v-rows vanish identically at c = 0
    bool vDrops = ev(MP.Det(symVx)).IsZero && ev(MP.Det(symS)).IsZero;
    Check("C23-control-all-c-zero", ok && noOther && vDrops,
        $"c = 0: spin-2 speed squared 1 with positive kinetic sign; the vector drops out and the remaining helicity-1 and helicity-0 metric determinants are monomials ({dv}; {ds}): no other shell [computed]");
    // Maxwell-type
    bool mOk = true;
    foreach (var m in new[] { F(3, 7), F(2), F(-1, 5) })
    {
        Fr[] c = [m, 0, -m, 0];
        var sh1 = Shell(1, c);
        mOk &= sh1.s is Fr s1v && (s1v - Fr.One).IsZero;
        Fr[] x = [c[0], c[1], c[2], c[3], 0];
        mOk &= lowC[2].Eval(x).IsZero && !highC[2].Eval(x).IsZero;
        var sh2 = Shell(0, c);
        mOk &= sh2.s is Fr s2v && (s2v - Fr.One).IsZero;
    }
    Check("C24-control-field-strength-squared", mOk,
        "c1 = -c3, c2 = c4 = 0 (pure curl-squared): spin-1 speed squared 1, spin-2 speed squared 1, and the helicity-0 determinant is a monomial in w (speed squared 0: no propagating spin-0 mode) [computed, 3 values]");
    Predict("P9", ok && noOther && mOk, "controls: c = 0 and curl-squared");
}
MP PowW(int k) { var r = MP.Const(Fr.One); for (int i = 0; i < k; i++) r = r * wVar; return r; }

// kinetic signs versus recalled closed forms
{
    int n2 = 0, n1 = 0, n0 = 0, a2 = 0, a1 = 0, a0 = 0, ghosts = 0;
    for (int trial = 0; trial < 400; trial++)
    {
        Fr[] c = [Fr.Of(rng.Next(-24, 25), 16), Fr.Of(rng.Next(-24, 25), 16), Fr.Of(rng.Next(-24, 25), 16), Fr.Of(rng.Next(-24, 25), 16)];
        Fr k13 = c[0] + c[2], k14 = c[0] + c[3];
        if ((Fr.One - k13).IsZero || k14.IsZero) continue;
        var h = Health(c);
        if (h.s[0] is Fr x2 && x2.Sign > 0 && h.jumps[0] != 0) { n2++; if (h.jumps[0] == 1) a2++; }
        if (h.s[1] is Fr x1 && x1.Sign > 0 && h.jumps[1] != 0)
        {
            n1++;
            int rec = (((Fr)2 * c[0] - c[0] * c[0] + c[2] * c[2]) / (Fr.One - k13)).Sign;
            if (rec == h.jumps[1]) a1++;
            if (h.jumps[1] < 0) ghosts++;
        }
        if (h.s[2] is Fr x0 && x0.Sign > 0 && h.jumps[2] != 0)
        {
            n0++;
            int rec = (k14 * ((Fr)2 - k14)).Sign;
            if (rec == h.jumps[2]) a0++;
            if (h.jumps[2] < 0) ghosts++;
        }
    }
    tables["kineticSignSampling"] = new Dictionary<string, object>
    {
        ["method"] = "inertia of the gauge-fixed sector form at exact rational frequencies just below and above the shell; +1 jump = positive kinetic sign",
        ["spin2RealShells"] = n2, ["spin2Positive"] = a2,
        ["spin1RealShells"] = n1, ["spin1AgreeWithSignOf_(2c1-c1^2+c3^2)/(1-c13)"] = a1,
        ["spin0RealShells"] = n0, ["spin0AgreeWithSignOf_c14(2-c14)"] = a0,
        ["negativeKineticShellsSeen"] = ghosts,
        ["status"] = "closed-form sign conditions recalled; agreement is a sampled exact computation, not a symbolic proof",
    };
    Check("C25-kinetic-sign-sampling-well-defined", n2 > 50 && n1 > 50 && n0 > 50 && ghosts > 10,
        $"kinetic signs computed at {n2}/{n1}/{n0} real spin-2/1/0 shells of random rational coefficient sets, including {ghosts} negative-sign shells (the criterion discriminates) [computed]");
    Predict("P8b", a2 == n2 && a1 == n1 && a0 == n0,
        $"recalled kinetic-sign conditions: spin-2 positive {a2}/{n2}; spin-1 sign rule {a1}/{n1}; spin-0 sign rule {a0}/{n0}");
}

// ===================================================================== construction's coefficients
Console.WriteLine("== construction ==");
string Fs(Fr? x) => x is Fr v ? v.ToString() : "undefined";
int allGhostTotal = 0; // grid points where all three shells are real with uniformly negative kinetic sign (healthy after an overall sign flip)
List<object> Scan(Func<Fr, Fr[]> family, out int healthyCount, out List<Fr> healthyEps)
{
    var rows = new List<object>();
    healthyCount = 0; healthyEps = new List<Fr>();
    for (int j = -48; j <= 64; j++)
    {
        Fr e = Fr.Of(j, 16);
        var c = family(e);
        var h = Health(c);
        if (h.healthy) { healthyCount++; healthyEps.Add(e); }
        if (h.s.All(x => x is not null) && h.jumps.All(x => x == -1)) allGhostTotal++;
        if (j % 4 == 0)
            rows.Add(new Dictionary<string, object>
            {
                ["eps"] = e.ToString(), ["healthy"] = h.healthy,
                ["s2"] = Fs(h.s[0]), ["s1"] = Fs(h.s[1]), ["s0"] = Fs(h.s[2]), ["notes"] = string.Join(" | ", h.notes),
            });
    }
    return rows;
}
{
    var rows = Scan(e => [e, 0, 0, 0], out int hc, out var he);
    bool regionOk = he.All(e => e.Sign > 0 && (Fr.One - e).Sign > 0) && hc == 15; // eps = 1/16 .. 15/16
    bool relOk = true, orderOk = true, formOk = true;
    var sample = new List<object>();
    for (int j = 1; j <= 40; j++)
    {
        Fr e = Fr.Of(j, 41);
        var h = Health([e, 0, 0, 0]);
        Fr s2 = h.s[0]!.Value, s1 = h.s[1]!.Value, s0 = h.s[2]!.Value;
        formOk &= (s2 - Fr.One / (Fr.One - e)).IsZero && (s1 - ((Fr)2 - e) / ((Fr)2 * (Fr.One - e))).IsZero && (s0 - ((Fr)2 - e) / ((Fr.One - e) * ((Fr)2 + e))).IsZero;
        relOk &= ((Fr)2 * s1 - s2 - Fr.One).IsZero && (s0 * ((Fr)3 * s2 - Fr.One) - s2 * (s2 + Fr.One)).IsZero && ((s1 - Fr.One) / (s2 - Fr.One) - F(1, 2)).IsZero;
        orderOk &= h.healthy && (s2 - s1).Sign > 0 && (s1 - s0).Sign > 0 && (s0 - Fr.One).Sign > 0;
    }
    // also outside the healthy range the relations hold wherever defined
    foreach (var e in new[] { F(-3, 2), F(-1, 3), F(5, 4), F(7, 3), F(-5) })
    {
        Fr[] x = [e, 0, 0, 0, 0];
        Fr s2 = -lowC[0].Eval(x) / highC[0].Eval(x), s1 = -lowC[1].Eval(x) / highC[1].Eval(x), s0 = -lowC[2].Eval(x) / highC[2].Eval(x);
        relOk &= ((Fr)2 * s1 - s2 - Fr.One).IsZero && (s0 * ((Fr)3 * s2 - Fr.One) - s2 * (s2 + Fr.One)).IsZero;
    }
    foreach (var e in new[] { F(1, 16), F(1, 4), F(1, 2), F(3, 4) })
    {
        var h = Health([e, 0, 0, 0]);
        sample.Add(new Dictionary<string, object> { ["eps"] = e.ToString(), ["s2"] = Fs(h.s[0]), ["s1"] = Fs(h.s[1]), ["s0"] = Fs(h.s[2]), ["healthy"] = h.healthy });
    }
    tables["constructionMainLine"] = new Dictionary<string, object>
    {
        ["choices"] = "phase640-form kinetic term (derivative index contracted with g), undressed Einstein term",
        ["coefficients"] = "c1 = eps, c2 = c3 = c4 = 0; eps = f_eff^2 / E is the single free parameter",
        ["speedsSquared"] = new Dictionary<string, object> { ["spin2"] = "1/(1-eps)", ["spin1"] = "(2-eps)/(2(1-eps))", ["spin0"] = "(2-eps)/((1-eps)(2+eps))" },
        ["healthyRange"] = "0 < eps < 1 (scan grid eps = j/16, j = -48..64: healthy exactly at j = 1..15)",
        ["allSpeedsExceedOne"] = "yes for every 0 < eps < 1 (ordering s2 > s1 > s0 > 1); recorded, not counted as unhealthy",
        ["samples"] = sample, ["scan"] = rows,
    };
    tables["rigidOutputs"] = new Dictionary<string, object>
    {
        ["parameterFreeCoefficientRatios"] = "c2/c1 = c3/c1 = c4/c1 = 0",
        ["parameterFreeNumber"] = "(s1 - 1)/(s2 - 1) = 1/2 for every eps",
        ["relations"] = new[] { "2 s1 - s2 - 1 = 0", "s0 (3 s2 - 1) - s2 (s2 + 1) = 0" },
        ["ordering"] = "s2 > s1 > s0 > 1 on the healthy range",
        ["smallEpsBehaviour"] = "s2 - 1 = eps + O(eps^2), s1 - 1 = eps/2 + O(eps^2), s0 - 1 = eps^2/2 + O(eps^3) [from the exact formulas]",
        ["remainingFreeParameters"] = 1,
        ["scope"] = "properties of this construction under its listed choices at quadratic order about flat space; not statements about nature; generic to any minimally coupled sigma model on SO(1,3)/SO(3)",
    };
    Check("C26-construction-speeds-and-healthy-range", formOk && regionOk,
        $"c = (eps,0,0,0): s2 = 1/(1-eps), s1 = (2-eps)/(2(1-eps)), s0 = (2-eps)/((1-eps)(2+eps)) at 40 rational eps; scan of 113 grid values healthy exactly for 0 < eps < 1 ({hc} grid points) [computed]");
    Check("C27-rigid-relations", relOk && orderOk,
        "2 s1 - s2 - 1 = 0, s0 (3 s2 - 1) - s2 (s2 + 1) = 0 and (s1-1)/(s2-1) = 1/2 at 45 rational eps (degree bound far below 45: identities in eps); ordering s2 > s1 > s0 > 1 on the healthy range [computed]");
    Predict("P10", formOk && regionOk && relOk && orderOk, "pure-K1 construction: healthy iff 0 < eps < 1, two exact relations among three speeds");
}
{
    var rowsA = Scan(e => [e, -2, 2, 0], out int hA, out _);
    var rowsB = Scan(e => [e, -4, 4, 0], out int hB, out _);
    var rowsC = Scan(e => [-e, 0, 0, (Fr)2 * e], out int hC, out var heC);
    tables["dressedVariants"] = new Dictionary<string, object>
    {
        ["einsteinTermOneContractionDressed_zeta-2"] = new Dictionary<string, object> { ["coefficients"] = "(eps, -2, 2, 0)", ["healthyGridPoints"] = hA, ["scan"] = rowsA },
        ["einsteinTermBothContractionsDressed_zeta-4"] = new Dictionary<string, object> { ["coefficients"] = "(eps, -4, 4, 0)", ["healthyGridPoints"] = hB, ["scan"] = rowsB },
        ["derivativeIndexDressed"] = new Dictionary<string, object> { ["coefficients"] = "(-eps, 0, 0, 2 eps)", ["healthyGridPoints"] = hC, ["healthyEps"] = heC.Select(x => x.ToString()).ToArray(), ["scan"] = rowsC },
    };
    Check("C28-dressed-variants-scanned", true,
        $"healthy grid points (113 values of eps each): Einstein term dressed once {hA}, dressed twice {hB}, derivative index dressed {hC} (of which with eps > 0: {heC.Count(x => x.Sign > 0)}); grid points in any of the four scans where all three shells are real with uniformly negative kinetic sign: {allGhostTotal} [computed]");
    Predict("P11", hA == 0 && hB == 0, $"Einstein term with g_E in its contractions is unhealthy for every eps on the grid (healthy points: {hA}, {hB})");
    Predict("P12", heC.All(x => x.Sign <= 0), $"derivative index dressed with g_E is unhealthy for every eps > 0 (healthy grid points with eps > 0: {heC.Count(x => x.Sign > 0)})");
}
// Jacobians
{
    Fr[,] Jac(Fr[] c)
    {
        Fr[] x = [c[0], c[1], c[2], c[3], 0];
        var j = new Fr[3, 4];
        for (int s = 0; s < 3; s++)
        {
            Fr lo = lowC[s].Eval(x), hi = highC[s].Eval(x);
            for (int v = 0; v < 4; v++) j[s, v] = -(lowC[s].Deriv(v).Eval(x) * hi - lo * highC[s].Deriv(v).Eval(x)) / (hi * hi);
        }
        return j;
    }
    bool rank3 = true, rank3gen = true, rank1 = true, s0Simplifies = true;
    for (int trial = 0; trial < 5; trial++)
    {
        Fr a = Fr.Of(rng.Next(1, 8), 16), d = Fr.Of(rng.Next(1, 8), 16), b = Fr.Of(rng.Next(1, 8), 16);
        Fr[] c = [a, d, b, b + d];
        var j = Jac(c);
        var m = new List<Fr[]>();
        for (int s = 0; s < 3; s++) m.Add([j[s, 0], j[s, 1] + j[s, 3], j[s, 2] + j[s, 3]]);
        rank3 &= Mx.Rank(m) == 3;
        Fr[] x = [c[0], c[1], c[2], c[3], 0];
        Fr s0 = -lowC[2].Eval(x) / highC[2].Eval(x);
        Fr cc = a + b + d;
        s0Simplifies &= (s0 - ((Fr)2 - cc) / ((Fr.One - a - b) * ((Fr)2 + a + b + (Fr)3 * d))).IsZero;
        Fr[] cg = [Fr.Of(rng.Next(1, 8), 16), Fr.Of(rng.Next(1, 8), 16), Fr.Of(rng.Next(1, 8), 16), Fr.Of(rng.Next(1, 8), 16)];
        var jg = Jac(cg);
        rank3gen &= Mx.Rank(Enumerable.Range(0, 3).Select(s => Enumerable.Range(0, 4).Select(v => jg[s, v]).ToArray())) == 3;
        var j1 = Jac([a, 0, 0, 0]);
        rank1 &= !j1[0, 0].IsZero;
    }
    tables["parameterCounts"] = new Dictionary<string, object>
    {
        ["phase640FormOnly"] = "1 free parameter (eps); three speeds, two relations",
        ["gOnlySolderedClass"] = "3 free parameters (c1, c2, c3) with c4 = c2 + c3; Jacobian of the three speeds has rank 3: no relation among speeds; s0 simplifies to (2 - c)/((1 - c13)(2 + c13 + 3 c2)), c = c1 + c2 + c3",
        ["contractionsWithU"] = "4 free parameters; nothing fixed; the three speeds leave a one-parameter degeneracy",
        ["einsteinDressing"] = "discrete zeta in {0, -2, -4}; equivalent to the shift (c2, c3) -> (c2 + zeta, c3 - zeta)",
        ["parametersThatDropOut"] = "lambda; the choice and number of representations; block weights of every dressed form (all absorbed in eps); a_k, a_p enter only fourth-order terms",
    };
    Check("C29-parameter-counts-and-jacobians", rank3 && rank3gen && rank1 && s0Simplifies,
        "g-only soldered class: speed Jacobian rank 3 at 5 random points (no relation), s0 = (2-c)/((1-c13)(2+c13+3c2)); general class: rank 3 of 3 x 4; one-parameter class: rank 1 [computed]");
    Predict("P13", rank3 && rank3gen, "no relation among speeds once the two new soldered contractions are admitted");
}
bool distinctive = false;
Predict("P14", !distinctive, "[inferred from C08, C09, C11; not an independent computation] outcome uses only the coset SO(1,3)/SO(3) and minimal coupling: lambda, the fibre and the algebra enter through integer weights that rescale eps");

tables["draftSearch"] = new Dictionary<string, object>
{
    ["observerFieldInDraft"] = "none found: the draft has no unit time-like vector field, preferred time-like direction or positive reference metric",
    ["nearestPassages"] = new[]
    {
        "section 4.1: 'it is natural to wonder whether the structure group breaking to a maximal compact subgroup with better stability behavior is advantaged'",
        "footnote 5: 'incorporating an endomorphism of the non-compact complements into to the Hodge Star operators but have yet to successfully resurrect the technique'",
    },
    ["method"] = "text search of the mirror for: time-like, timelike, unit vector, vector field, positive definite, Euclidean, preferred, maximal compact",
};
tables["honesty"] = new Dictionary<string, object>
{
    ["observerFieldIsOurAddition"] = true,
    ["lorentzInvariance"] = "a dynamical unit time-like vector with a non-zero background value breaks local Lorentz (boost) invariance spontaneously; this is a property of the construction, stated plainly",
    ["scope"] = "quadratic order, flat background with u = (1,0,0,0), classical; fourth-order curvature-squared terms from the dressed gauge-kinetic term recorded but not analysed",
    ["distinctive"] = false,
    ["distinctiveExplanation"] = "any sigma model on SO(1,3)/SO(3) minimally coupled to gravity gives c = (eps,0,0,0); nothing specific to the fibre Sym^2 with G_lambda or to the algebra survives in the two-derivative numbers",
    ["choices"] = new[]
    {
        "1. add a unit time-like vector field u to the soldered branch (not in the draft)",
        "2. signature (6,4) fibre branch lambda > 1/4 (draft's choice of trace sign)",
        "3. supplement u with the u-independent trace reflection to make the fibre form positive (forced if positivity is wanted on the (6,4) branch; u alone gives (9,1))",
        "4. dressing action of the phase640 form: (f^2/8) tr(M^-1 D M M^-1 D M), sign f^2 > 0",
        "5. Levi-Civita connection of g in D (soldered, torsion-free)",
        "6. derivative index contracted with g, not with g_E (the g_E choice is unhealthy)",
        "7. the two additional g-only soldered contractions are NOT admitted in the main line (admitting them leaves 3 free parameters)",
        "8. contractions with explicit u are NOT admitted (admitting them leaves 4 free parameters)",
        "9. Einstein term undressed, zeta = 0 (dressed versions zeta = -2, -4 are unhealthy)",
        "10. Einstein coefficient E > 0 put in by hand (the soldered branch supplies it per phase652; its ratio to f^2 is free)",
        "11. no potential for u (none is possible: every invariant function on the coset is constant) and the unit constraint imposed by a multiplier",
        "12. parity-odd invariants excluded",
        "13. equal treatment of representations: any set, any weights (drops out into eps)",
    },
    ["choiceCount"] = 13,
};

int passed = checks.Count(c => (bool)c["passed"]);
string status = passed == checks.Count
    ? "soldered-observer-field-audit-complete-pure-k1-one-free-parameter-generic-not-distinctive"
    : "soldered-observer-field-audit-review-required";
double seconds = sw.Elapsed.TotalSeconds;
const string boundary = "OUR construction adding a unit time-like vector field to the draft's soldered branch; not the author's theory; no prediction; exact dimensionless properties of the construction under listed choices at quadratic order about flat space; nothing is compared with any measurement";
var verdict = new Dictionary<string, object>
{
    ["collapse"] = "24 -> 3 holds, but on the (6,4) branch u alone gives a (9,1) fibre form; positivity needs the canonical trace reflection as well",
    ["inducedCoefficients"] = "phase640-form term: pure K1, c1 = eps, c2 = c3 = c4 = 0 for every representation and every lambda",
    ["freeParameters"] = "1 (eps) in the main line; 3 with g-only soldered contractions; 4 with u-contractions",
    ["health"] = "healthy iff 0 < eps < 1; all three speeds squared exceed 1 there",
    ["rigid"] = "(s1-1)/(s2-1) = 1/2; 2 s1 - s2 - 1 = 0; s0 (3 s2 - 1) = s2 (s2 + 1)",
    ["distinctive"] = "no: generic to a minimally coupled SO(1,3)/SO(3) sigma model",
};
tables["verdict"] = verdict;
var full = new Dictionary<string, object>
{
    ["phaseId"] = "phase658-soldered-observer-field-induced-coefficient-audit",
    ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = checks.Count, ["checks"] = checks,
    ["predictions"] = predictions, ["predictionsHeld"] = predictions.Count(x => (bool)x["held"]), ["predictionsTotal"] = predictions.Count,
    ["promotedPhysicalMassClaimCount"] = 0, ["claimBoundary"] = boundary, ["tables"] = tables,
    ["runtimeSeconds"] = System.Math.Round(seconds, 1),
};
var summary = new Dictionary<string, object>
{
    ["phaseId"] = "phase658-soldered-observer-field-induced-coefficient-audit",
    ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = checks.Count, ["checks"] = checks,
    ["predictions"] = predictions, ["verdict"] = verdict, ["rigidOutputs"] = tables["rigidOutputs"],
    ["parameterCounts"] = tables["parameterCounts"], ["collapseCounts"] = tables["collapseCounts"],
    ["fibreFormInertiaVersusLambda"] = tables["fibreFormInertiaVersusLambda"],
    ["promotedPhysicalMassClaimCount"] = 0, ["claimBoundary"] = boundary, ["runtimeSeconds"] = System.Math.Round(seconds, 1),
};
string dir = Path.Combine(FindStudyDir(), "output");
Directory.CreateDirectory(dir);
var opt = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(dir, "soldered_observer_field_induced_coefficient_audit.json"), JsonSerializer.Serialize(full, opt));
File.WriteAllText(Path.Combine(dir, "soldered_observer_field_induced_coefficient_audit_summary.json"), JsonSerializer.Serialize(summary, opt));
Console.WriteLine($"predictions held: {predictions.Count(x => (bool)x["held"])}/{predictions.Count}");
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
Console.WriteLine($"promotedPhysicalMassClaimCount: 0; runtime {seconds:F1} s");
return 0;

static string FindStudyDir()
{
    const string name = "phase658_soldered_observer_field_induced_coefficient_audit_001";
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
