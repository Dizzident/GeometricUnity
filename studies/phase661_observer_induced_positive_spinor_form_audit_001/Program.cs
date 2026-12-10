using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Phase660;
using Phase661;

// Phase661 - does the observer field, through the negative 4-plane it determines in the fibre, supply a positive-definite
// time form for the fermions? OUR construction (observer field added to the soldered branch; one handedness as in phase660).
// Exact arithmetic only: integers, rationals, Gaussian integers. Inertia of large forms is obtained from exact polynomial
// identities and traces (an involution with trace t on n dimensions has inertia ((n+t)/2, (n-t)/2)); small forms by exact
// rational congruence diagonalisation; ranks by fraction-free elimination over the integers.

var sw = Stopwatch.StartNew();
var checks = new List<(string Id, bool Passed, string Detail)>();
void Check(string id, bool passed, string detail) { checks.Add((id, passed, detail)); Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}"); }
var full = new JsonObject();
var summary = new JsonObject();
JsonArray Arr<T>(IEnumerable<T> xs) => new(xs.Select(x => (JsonNode?)JsonValue.Create(x)).ToArray());
string In3((int Pos, int Neg, int Zero) t) => t.Zero == 0 ? $"({t.Pos},{t.Neg})" : $"({t.Pos},{t.Neg},null {t.Zero})";

// =====================================================================================================
// S. The fibre Sym^2 T*X with G_lambda: the negative 4-plane determined by (g, u)
// =====================================================================================================
var lams = new (string Name, Q V)[]
{
    ("251/1000", Q.F(251, 1000)), ("13/50", Q.F(13, 50)), ("1/3", Q.F(1, 3)), ("1/2", Q.F(1, 2)),
    ("1", 1), ("2", 2), ("7", 7), ("1000", 1000),
};
var (GA, GB) = Sym2.GramAB();
var u0 = new Q[] { 1, 0, 0, 0 };
var gVec = Sym2.Vec(Sym2.MetricG());
var N0 = Sym2.NegativePlane(u0);
List<Q[]> P0;
Q[,] theta0;
bool SameSpan(IReadOnlyList<Q[]> a, IReadOnlyList<Q[]> b)
{
    int ra = QM.Rank(QM.Rows(a)), rb = QM.Rank(QM.Rows(b));
    return ra == rb && QM.Rank(QM.Rows(a.Concat(b).ToList())) == ra;
}
List<Q[]> Apply(Q[,] m, IReadOnlyList<Q[]> vs) => vs.Select(v =>
{
    var r = new Q[10];
    for (int i = 0; i < 10; i++) { Q s = 0; for (int j = 0; j < 10; j++) if (!m[i, j].IsZero && !v[j].IsZero) s = s + m[i, j] * v[j]; r[i] = s; }
    return r;
}).ToList();
{
    // S1: symbolic in lambda. G_lambda = A - lambda B with A(h,k) = tr(g^-1 h g^-1 k), B(h,k) = tr(g^-1 h) tr(g^-1 k).
    var aN = Sym2.Gram(N0, GA); var bN = Sym2.Gram(N0, GB);
    bool diagN = true;
    for (int i = 0; i < 4; i++)
        for (int j = 0; j < 4; j++)
        {
            Q ea = i != j ? 0 : (i < 3 ? -2 : 4), eb = i != j ? 0 : (i < 3 ? 0 : 16);
            diagN &= aN[i, j] == ea && bN[i, j] == eb;
        }
    // P := common A- and B-orthogonal complement of N_u (lambda-independent by construction)
    var stack = QM.Rows(Apply(GA, N0).Concat(Apply(GB, N0)).ToList());
    P0 = QM.Null(stack);
    var aP = Sym2.Gram(P0, GA); var bP = Sym2.Gram(P0, GB);
    var inP = QM.Inertia(aP);
    bool pOk = P0.Count == 6 && QM.IsZero(bP) && inP == (6, 0, 0) && P0.All(p => Sym2.Trace(Sym2.Mat(p)).IsZero)
        && P0.All(p => Enumerable.Range(1, 3).All(i => Sym2.Mat(p)[0, i].IsZero));
    Check("S1-negative-plane-symbolic-in-lambda", diagN && pOk && QM.Rank(QM.Rows(N0.Concat(P0).ToList())) == 10,
        "g = diag(-1,1,1,1), u = (1,0,0,0). On N_u = span{u(.)e_i} + R g the Gram matrices are A = diag(-2,-2,-2,4), B = diag(0,0,0,16): G_lambda = diag(-2,-2,-2,4(1-4 lambda)), negative definite exactly for lambda > 1/4. The common A- and B-orthogonal complement P_u is 6-dimensional (traceless tensors with no time-space component), B vanishes on it and A has inertia (6,0): P_u is G_lambda-positive for EVERY lambda, and both subspaces are lambda-independent. [proved for all lambda from the two exact Gram matrices]");

    var tab = new JsonArray(); bool all = true;
    foreach (var (name, lam) in lams)
    {
        var g = Sym2.GramG(lam);
        var iAll = QM.Inertia(g); var iN = QM.Inertia(Sym2.Gram(N0, g)); var iP = QM.Inertia(Sym2.Gram(P0, g));
        bool cross = QM.IsZero(QM.Mul(QM.Mul(QM.Rows(N0), g), QM.T(QM.Rows(P0))));
        bool comp = SameSpan(Sym2.OrthoComplement(N0, g), P0);
        all &= iAll == (6, 4, 0) && iN == (0, 4, 0) && iP == (6, 0, 0) && cross && comp;
        tab.Add(new JsonObject { ["lambda"] = name, ["inertiaSym2"] = In3(iAll), ["inertiaOnN"] = In3(iN), ["inertiaOnP"] = In3(iP), ["crossTermsVanish"] = cross, ["orthogonalComplementOfNEqualsP"] = comp });
    }
    var iQuarter = QM.Inertia(Sym2.GramG(Q.F(1, 4))); var iBelow = QM.Inertia(Sym2.GramG(Q.F(1, 5)));
    full["negativePlaneByLambda"] = tab;
    Check("S2-negative-plane-at-eight-rational-lambda", all && iQuarter == (6, 3, 1) && iBelow == (7, 3, 0),
        $"at lambda = {string.Join(", ", lams.Select(l => l.Name))}: Sym^2 has inertia (6,4), N_u (0,4), P_u (6,0), cross terms zero, and the G_lambda-orthogonal complement of N_u is P_u. Boundary controls: lambda = 1/4 gives {In3(iQuarter)}, lambda = 1/5 gives {In3(iBelow)}. [computed, exact congruence diagonalisation]");

    theta0 = Sym2.Involution(N0, Sym2.GramG(Q.F(1, 2)));
}

// rational Lorentz transformation: boost in x (3/5), rotation in yz (3-4-5), boost in y (5/13)
Q[,] Lor;
{
    var bx = QM.Id(4); bx[0, 0] = Q.F(5, 4); bx[1, 1] = Q.F(5, 4); bx[0, 1] = Q.F(3, 4); bx[1, 0] = Q.F(3, 4);
    var rot = QM.Id(4); rot[2, 2] = Q.F(3, 5); rot[3, 3] = Q.F(3, 5); rot[2, 3] = Q.F(-4, 5); rot[3, 2] = Q.F(4, 5);
    var by = QM.Id(4); by[0, 0] = Q.F(13, 12); by[2, 2] = Q.F(13, 12); by[0, 2] = Q.F(5, 12); by[2, 0] = Q.F(5, 12);
    Lor = QM.Mul(QM.Mul(bx, rot), by);
    var g4 = Sym2.MetricG();
    bool isLor = QM.Eq(QM.Mul(QM.Mul(QM.T(Lor), g4), Lor), g4);
    var u1 = new Q[4];
    for (int a = 0; a < 4; a++) u1[a] = Lor[a, 0];
    var dL = Sym2.DFinite(Lor);
    bool gInv = QM.Eq(QM.Mul(QM.Mul(QM.T(dL), GA), dL), GA) && QM.Eq(QM.Mul(QM.Mul(QM.T(dL), GB), dL), GB);
    var N1 = Sym2.NegativePlane(u1);
    bool nCov = SameSpan(Apply(dL, N0), N1) && N1.Count == 4;
    bool pCov = true, thCov = true;
    foreach (var lam in new[] { Q.F(1, 2), (Q)7 })
    {
        var g = Sym2.GramG(lam);
        pCov &= SameSpan(Apply(dL, P0), Sym2.OrthoComplement(N1, g));
        var th1 = Sym2.Involution(N1, g);
        thCov &= QM.Eq(QM.Mul(th1, dL), QM.Mul(dL, theta0));
    }
    Check("S3-boost-covariance", isLor && Sym2.Dot(u1, u1) == (Q)(-1) && gInv && nCov && pCov && thCov,
        $"rational Lorentz transformation L (boost 3/5 in x, rotation in yz, boost 5/13 in y), u' = L u = ({string.Join(", ", u1.Select(x => x.ToString()))}): G_lambda is invariant, N_u' built from its definition equals L N_u, P_u' = L P_u, and theta_u' L = L theta_u. [computed]");
    full["boostedObserver"] = Arr(u1.Select(x => x.ToString()));
}

// involutions, Cartan property, stabiliser, the singlet family
int singletFamilyDimension;
{
    var g4 = Sym2.MetricG();
    // theta_u (phase658): h -> R^T h R with R = 1 - 2 u u_flat / (u.u); trace reflection tau: h -> h - (tr h / 2) g
    var R = QM.Id(4); var ul = Sym2.Lower(u0);
    for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) R[a, b] = R[a, b] + (Q)2 * u0[a] * ul[b];
    var thU = Sym2.Op(h => QM.Mul(QM.Mul(QM.T(R), h), R));
    var tau = Sym2.Op(h => QM.Add(h, QM.Scale(g4, -Sym2.Trace(h) / (Q)2)));
    bool comp = QM.Eq(QM.Mul(thU, tau), theta0) && QM.Eq(QM.Mul(tau, thU), theta0);
    bool lamIndep = true, inert = true, isom = true;
    foreach (var (_, lam) in lams)
    {
        var g = Sym2.GramG(lam);
        lamIndep &= QM.Eq(Sym2.Involution(N0, g), theta0);
        inert &= QM.Inertia(QM.Mul(g, thU)) == (9, 1, 0) && QM.Inertia(QM.Mul(g, theta0)) == (10, 0, 0);
        isom &= QM.Eq(QM.Mul(QM.Mul(QM.T(theta0), g), theta0), g) && QM.Eq(QM.Mul(QM.Mul(QM.T(tau), g), tau), g);
    }
    // tau is Lorentz invariant (built from g alone)
    var dL = Sym2.DFinite(Lor);
    bool tauInv = QM.Eq(QM.Mul(tau, dL), QM.Mul(dL, tau));
    Check("S4-involution-factorises-phase658-control", comp && lamIndep && inert && isom && tauInv,
        "theta := (-1 on N_u, +1 on P_u) is lambda-independent and equals theta_u composed with the trace reflection tau (h -> h - (tr h / 2) g); tau is built from g alone, commutes with the Lorentz action and is a G_lambda-isometry for every lambda. Phase658 control reproduced at all eight lambda: G(h, theta_u k) has inertia (9,1); G(h, theta k) has (10,0). [computed]");

    // Cartan involution of so(G): dimensions of the algebra, of the theta-fixed part and of the theta-odd part
    var gram = Sym2.GramG(Q.F(1, 2));
    int Dim(int mode)
    {
        var rows = new List<Q[]>();
        for (int i = 0; i < 10; i++)
            for (int j = i; j < 10; j++)
            {
                var r = new Q[100];   // (X^T G + G X)_{ij} = sum_k X_{ki} G_{kj} + G_{ik} X_{kj}
                for (int k = 0; k < 10; k++) { r[k * 10 + i] = r[k * 10 + i] + gram[k, j]; r[k * 10 + j] = r[k * 10 + j] + gram[i, k]; }
                rows.Add(r);
            }
        if (mode != 0)
            for (int i = 0; i < 10; i++)
                for (int j = 0; j < 10; j++)
                {
                    var r = new Q[100];   // (theta X -+ X theta)_{ij}
                    for (int k = 0; k < 10; k++) { r[k * 10 + j] = r[k * 10 + j] + theta0[i, k]; r[i * 10 + k] = r[i * 10 + k] + (Q)(-mode) * theta0[k, j]; }
                    rows.Add(r);
                }
        return 100 - QM.Rank(QM.Rows(rows));
    }
    int dSo = Dim(0), dK = Dim(1), dP = Dim(-1);
    Check("S5-cartan-involution-of-so-6-4", dSo == 45 && dK == 21 && dP == 24,
        $"the isometry algebra of G_lambda (lambda = 1/2) has dimension {dSo}; the part commuting with theta has dimension {dK} = 15 + 6 (so(6)+so(4)); the part anticommuting has dimension {dP}: theta is a Cartan involution. [computed, exact rank]");

    // image of so(1,3)
    Q[,] Gen(int a, int b, bool boost) { var x = new Q[4, 4]; x[a, b] = 1; x[b, a] = boost ? 1 : -1; return x; }
    var rots = new[] { Sym2.D(Gen(1, 2, false)), Sym2.D(Gen(1, 3, false)), Sym2.D(Gen(2, 3, false)) };
    var boosts = new[] { Sym2.D(Gen(0, 1, true)), Sym2.D(Gen(0, 2, true)), Sym2.D(Gen(0, 3, true)) };
    bool inSo = rots.Concat(boosts).All(d => QM.IsZero(QM.Add(QM.Mul(QM.T(d), gram), QM.Mul(gram, d))));
    bool rotC = rots.All(d => QM.Eq(QM.Mul(d, theta0), QM.Mul(theta0, d)));
    bool boostA = boosts.All(d => QM.IsZero(QM.Add(QM.Mul(d, theta0), QM.Mul(theta0, d))) && !QM.IsZero(d));
    var comm = new Q[100, 6]; int ci = 0;
    foreach (var d in rots.Concat(boosts))
    {
        var c = QM.Add(QM.Mul(d, theta0), QM.Mul(theta0, d), -1);
        for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) comm[i * 10 + j, ci] = c[i, j];
        ci++;
    }
    int stab = 6 - QM.Rank(comm);
    var flat = new Q[6, 100]; ci = 0;
    foreach (var d in rots.Concat(boosts)) { for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) flat[ci, i * 10 + j] = d[i, j]; ci++; }
    bool faithful = QM.Rank(flat) == 6;
    Check("S6-observer-map-is-the-coset-embedding", inSo && rotC && boostA && stab == 3 && faithful,
        "the image of so(1,3) in so(6,4) is 6-dimensional; the three rotations commute with theta, the three boosts ANTICOMMUTE with it (they lie entirely in the non-compact part); the stabiliser of theta in the image is exactly so(3). With S3 (theta_{Lu} = L theta_u L^-1) the map u -> theta_u is the equivariant embedding of the 3-dimensional space of unit time-like vectors SO(1,3)/SO(3) into the 24-dimensional SO(6,4)/(SO(6)xSO(4)): the dressing is a function of u only (3 components instead of 24). [computed]");
    summary["dressingComponentsSoldered"] = 3;
    summary["dressingComponentsAbstractPhase640"] = 24;

    // so(3)-singlets and the family of so(3)-invariant splittings
    var stackR = new Q[30, 10];
    for (int k = 0; k < 3; k++) for (int i = 0; i < 10; i++) for (int j = 0; j < 10; j++) stackR[k * 10 + i, j] = rots[k][i, j];
    var singlets = QM.Null(stackR);
    var e00 = new Q[4, 4]; e00[0, 0] = 1;
    var uu = Sym2.Vec(e00);
    bool sing = singlets.Count == 2 && SameSpan(singlets, new List<Q[]> { gVec, uu });
    // commutant of so(3) in End(Sym^2)
    var rowsC = new List<Q[]>();
    foreach (var d in rots)
        for (int i = 0; i < 10; i++)
            for (int j = 0; j < 10; j++)
            {
                var r = new Q[100];
                for (int k = 0; k < 10; k++) { r[k * 10 + j] = r[k * 10 + j] + d[i, k]; r[i * 10 + k] = r[i * 10 + k] - d[k, j]; }
                rowsC.Add(r);
            }
    int commDim = 100 - QM.Rank(QM.Rows(rowsC));
    bool det = true;
    foreach (var (_, lam) in lams)
    {
        var g = Sym2.GramG(lam);
        var gr = Sym2.Gram(new List<Q[]> { gVec, uu }, g);
        det &= gr[0, 0] * gr[1, 1] - gr[0, 1] * gr[1, 0] == (Q)3 * ((Q)1 - (Q)4 * lam) && QM.Inertia(gr) == (1, 1, 0);
        det &= gr[1, 1] == (Q)1 - lam;
    }
    Check("S7-two-so3-singlets", sing && commDim == 6 && det,
        $"the so(3)-invariant vectors of Sym^2 form a 2-plane spanned by g and u(.)u; the commutant of so(3) in End(Sym^2) has dimension {commDim} = 2^2 + 1 + 1 (two singlets, one triplet, one quintet). On the singlet plane G_lambda has determinant 3(1 - 4 lambda) (eight lambda; a polynomial of degree at most 2, so an identity) and inertia (1,1); G(u(.)u, u(.)u) = 1 - lambda. The negative singlet line is therefore NOT unique. [computed]");

    // family: N_s = span{u(.)e_i} + R (g + s w), w = 4 u(.)u + g (traceless singlet, G(w,w) = 12, G(g,w) = 0)
    var w = new Q[10];
    for (int i = 0; i < 10; i++) w[i] = (Q)4 * uu[i] + gVec[i];
    bool wOk = Sym2.Trace(Sym2.Mat(w)).IsZero && Sym2.G(w, w, 2) == (Q)12 && Sym2.G(w, gVec, 2).IsZero && Sym2.G(w, w, Q.F(1, 2)) == (Q)12;
    List<Q[]> Ns(Q s) { var l = N0.Take(3).ToList(); l.Add(Enumerable.Range(0, 10).Select(i => gVec[i] + s * w[i]).ToArray()); return l; }
    var famTab = new JsonArray(); bool famOk = true;
    var sVals = new (string, Q)[] { ("0", 0), ("1/4", Q.F(1, 4)), ("1/2", Q.F(1, 2)), ("-1/2", Q.F(-1, 2)), ("3/5", Q.F(3, 5)), ("-1", -1), ("1", 1), ("2", 2) };
    foreach (var (ln, lam) in new[] { ("13/50", Q.F(13, 50)), ("1/2", Q.F(1, 2)), ("1", (Q)1), ("2", (Q)2) })
        foreach (var (sn, s) in sVals)
        {
            var g = Sym2.GramG(lam);
            var n = Ns(s);
            var iN = QM.Inertia(Sym2.Gram(n, g));
            bool valid = iN == (0, 4, 0) && QM.Inertia(Sym2.Gram(Sym2.OrthoComplement(n, g), g)) == (6, 0, 0);
            bool predicted = ((Q)3 * s * s - ((Q)4 * lam - (Q)1)).Sign < 0;
            famOk &= valid == predicted;
            famTab.Add(new JsonObject { ["lambda"] = ln, ["s"] = sn, ["inertiaOnNs"] = In3(iN), ["validSplitting"] = valid, ["predictedBy3sSquaredLessThan4LambdaMinus1"] = predicted });
        }
    full["singletFamily"] = famTab;
    // the member s = -1 is N' = u(.)(all covectors)
    var allU = Enumerable.Range(0, 4).Select(a => { var v = new Q[4]; v[a] = 1; return Sym2.SymProd(u0, v); }).ToList();
    bool altMember = SameSpan(Ns(-1), allU);
    // lambda-independence of the splitting only at s = 0
    bool indep0 = SameSpan(Sym2.OrthoComplement(Ns(0), Sym2.GramG(Q.F(1, 2))), Sym2.OrthoComplement(Ns(0), Sym2.GramG(2)));
    bool dep = !SameSpan(Sym2.OrthoComplement(Ns(Q.F(1, 4)), Sym2.GramG(Q.F(1, 2))), Sym2.OrthoComplement(Ns(Q.F(1, 4)), Sym2.GramG(2)));
    // every member is so(3)-invariant and G-orthogonally split by construction; G-orthogonality does not select one
    bool inv = rots.All(d => SameSpan(Apply(d, Ns(Q.F(1, 4))).Concat(Ns(Q.F(1, 4))).ToList(), Ns(Q.F(1, 4))));
    singletFamilyDimension = 1;
    Check("S8-one-parameter-family-of-so3-invariant-splittings", wOk && famOk && altMember && indep0 && dep && inv,
        "N_s = span{u(.)e_i} + R(g + s w), w = 4 u(.)u + g the traceless singlet: an so(3)-invariant maximal negative subspace with positive G-orthogonal complement exactly when 3 s^2 < 4 lambda - 1 (32 (lambda, s) pairs, all as predicted). A maximal negative so(3)-invariant subspace must contain the triplet and one negative line of the (1,1) singlet plane, so this ONE-parameter family is all of them [proved from S7]. Requiring G-orthogonality of P does not select a member (each member has its own orthogonal complement). s = 0 (N contains g, P traceless; equivalently theta = theta_u o tau with tau u-independent) is the only member whose splitting is lambda-independent [computed at s = 0 and s = 1/4; proved: the complement of g + s w in the singlet plane is spanned by 3 s g + (4 lambda - 1) w]. The member s = -1 is N' = u(.)(all covectors), 'everything with a time index'; it is a valid member exactly for lambda > 1. So (g, u, lambda) supply the splitting only up to one real parameter; s = 0 is a natural member, not a forced one.");
    summary["soThreeInvariantSplittingFamilyDimension"] = singletFamilyDimension;
    summary["naturalMember"] = "s = 0: N_u contains the trace direction g; the only member with a lambda-independent splitting";
    summary["secondNaturalLookingMember"] = "s = -1: N' = u(.)T*X, valid only for lambda > 1";
}

// =====================================================================================================
// A. The Clifford model: Cl(7,7), base (1,3), fibre (6,4) adapted to P_u + N_u
// =====================================================================================================
var M = new Model();
var G = M.G;
const int TT = 6;
int[] Space = { 11, 12, 13 };
int[] PP = { 0, 1, 2, 3, 4, 5 };
int[] NN = { 7, 8, 9, 10 };
int[] Fibre = PP.Concat(NN).ToArray();
var gt = G[TT];
var PiN = M.Monomial(NN);
var PiP = M.Monomial(PP);
var S3 = M.Monomial(Space);
var evenMap = new int[SP.N];
{ int n = 0; for (int j = 0; j < SP.N; j++) evenMap[j] = M.Parity[j] == 1 ? n++ : -1; }
var oddMap = new int[SP.N];
{ int n = 0; for (int j = 0; j < SP.N; j++) oddMap[j] = M.Parity[j] == -1 ? n++ : -1; }
int SymT(SP m) => m.Transpose().Cmp(m);
int Comm(SP a, SP b) => a.Mul(b).Cmp(b.Mul(a));   // +1 commute, -1 anticommute
int Sq(SP a) => a.Mul(a).Cmp(M.Id);
long TrPar(SP m, int par) { long t = 0; for (int j = 0; j < SP.N; j++) if (M.Parity[j] == par && m.T[j] == j) t += m.S[j]; return t; }
// invariance of the bilinear (or Hermitian) form M under the real generator B: B^T M + M B = 0
bool Inv(SP form, SP b) => b.Transpose().Mul(form).Cmp(form.Mul(b)) == -1;
var gens = new List<(int A, int B, string Cat, SP X)>();
{
    string Cat(int a, int b)
    {
        bool ta = M.Tangent.Contains(a), tb = M.Tangent.Contains(b);
        if (ta && tb) return a == TT || b == TT ? "baseBoost" : "baseRotation";
        bool pa = PP.Contains(a), pb = PP.Contains(b);
        return pa && pb ? "so6" : !pa && !pb ? "so4" : "fibreNonCompact";
    }
    for (int a = 0; a < 14; a++)
        for (int b = a + 1; b < 14; b++)
            if (M.Tangent.Contains(a) == M.Tangent.Contains(b)) gens.Add((a, b, Cat(a, b), G[a].Mul(G[b])));
}
string[] Cats = { "baseRotation", "baseBoost", "so6", "so4", "fibreNonCompact" };
Dictionary<string, int> InvDims(SP form) => Cats.ToDictionary(c => c, c => gens.Count(g => g.Cat == c && Inv(form, g.X)));
string DimStr(Dictionary<string, int> d) => $"{d.Values.Sum()} = rot {d["baseRotation"]} + boost {d["baseBoost"]} + so(6) {d["so6"]} + so(4) {d["so4"]} + non-compact {d["fibreNonCompact"]}";
{
    bool rel = true;
    for (int a = 0; a < 14; a++)
        for (int b = a; b < 14; b++)
        {
            int c = G[a].Mul(G[b]).Cmp(a == b ? M.Id : G[b].Mul(G[a]));
            rel &= a == b ? c == M.Eta[a] : c == -1;
        }
    bool types = Enumerable.Range(0, 14).All(a => SymT(G[a]) == M.Eta[a]);
    bool catCount = Cats.Select(c => gens.Count(g => g.Cat == c)).SequenceEqual(new[] { 3, 3, 15, 6, 24 });
    Check("A1-clifford-relations-and-sign-bookkeeping", rel && types && catCount,
        "14 generators of Cl(7,7) on R^128 (Fock model): squares (+1)^7 (-1)^7, all distinct pairs anticommute; the seven square-(+1) generators are symmetric matrices and the seven square-(-1) ones antisymmetric. Sign bookkeeping: base time e6 and the six fibre directions of P_u have square +1; the three base space directions and the four fibre directions of N_u have square -1 ((1+6, 3+4) = (7,7)). spin(1,3)+spin(6,4) has 51 generators: 3 base rotations, 3 base boosts, 15 so(6), 6 so(4), 24 non-compact fibre. [computed]");
    bool vols = Sq(PiN) == 1 && SymT(PiN) == 1 && Sq(PiP) == -1 && SymT(PiP) == -1 && Sq(M.J) == -1 && SymT(M.J) == -1
        && M.J.Cmp(PiP.Mul(PiN)) != 0 && Sq(S3) == 1 && SymT(S3) == 1 && M.C.Cmp(PiP.Mul(gt)) != 0
        && PiN.ParityType() == 1 && PiP.ParityType() == 1 && TrPar(PiN, 1) == 0 && TrPar(PiN, -1) == 0;
    Check("A2-volume-elements", vols,
        "Pi_N = f0 f1 f2 f3: symmetric, square +1, handedness-preserving, trace 0 on S+ and on S- (eigenvalues +-1, 32 each). Pi_P = e0..e5: antisymmetric, square -1. J = +-Pi_P Pi_N (fibre volume): antisymmetric, square -1. Base space volume f4 f5 f6: symmetric, square +1. C = e0...e6 = +-Pi_P gamma_t. [computed]");
}

// =====================================================================================================
// B. Candidate time forms {C, C Omega} x <gamma_t, Pi_N, Pi_P>; the positive ones; invariance algebras
// =====================================================================================================
int definiteCandidates = 0;
List<SP> commutant16 = new();
{
    var cand = new List<(string Name, SP F)>();
    foreach (var (bn, bf) in new[] { ("C", M.C), ("C Omega", M.C.Mul(M.Omega)) })
        for (int mask = 0; mask < 8; mask++)
        {
            var f = bf; var nm = bn;
            if ((mask & 1) != 0) { f = f.Mul(gt); nm += " gamma_t"; }
            if ((mask & 2) != 0) { f = f.Mul(PiN); nm += " Pi_N"; }
            if ((mask & 4) != 0) { f = f.Mul(PiP); nm += " Pi_P"; }
            cand.Add((nm, f));
        }
    var tab = new JsonArray(); bool consistent = true; string definiteName = ""; int definiteSign = 0;
    var dimsOfDefinite = new Dictionary<string, int>();
    int splitFull = 0, definiteOnHalf = 0; string halfOnly = "";
    foreach (var (nm, f) in cand)
    {
        int st = SymT(f), par = f.ParityType();
        consistent &= st != 0 && par != 0 && f.Mul(f.Transpose()).Cmp(M.Id) == 1;
        // Hermitian representative: f if symmetric, i f if antisymmetric; it is an involution, inertia from the trace
        long tr = st == 1 ? f.Trace() : 0;
        (int, int, int) inFull = ((int)(128 + tr) / 2, (int)(128 - tr) / 2, 0);
        (int, int, int) InHalf(int p)
        {
            if (par == -1) return (0, 0, 64);
            long t = st == 1 ? TrPar(f, p) : 0;
            return ((int)(64 + t) / 2, (int)(64 - t) / 2, 0);
        }
        var ip = InHalf(1); var im = InHalf(-1);
        int idc = f.Cmp(M.Id);
        bool definite = inFull.Item2 == 0 || inFull.Item1 == 0;
        consistent &= definite == (idc != 0);
        if (definite) { definiteCandidates++; definiteName = nm; definiteSign = idc; dimsOfDefinite = InvDims(f); }
        if (inFull == (64, 64, 0)) splitFull++;
        if (ip.Item3 == 0 && (ip.Item1 == 0 || ip.Item2 == 0)) { definiteOnHalf++; if (!definite) halfOnly = nm; consistent &= f.Cmp(M.Id) != 0 || f.Cmp(M.Omega) != 0; }
        var dims = InvDims(f);
        tab.Add(new JsonObject
        {
            ["form"] = nm, ["type"] = st == 1 ? "real symmetric (Hermitian as it stands)" : "real antisymmetric (i times it is Hermitian)",
            ["handedness"] = par == 1 ? "pairs S+ with S+ and S- with S-" : "pairs S+ with S-",
            ["inertiaFull128"] = In3(inFull), ["inertiaOnSPlus"] = In3(ip), ["inertiaOnSMinus"] = In3(im),
            ["invarianceAlgebra"] = DimStr(dims), ["invarianceDimension"] = dims.Values.Sum(),
            ["equalsSignedIdentity"] = idc,
        });
    }
    full["candidateTimeForms"] = tab;
    Check("B1-sixteen-candidate-time-forms", consistent && definiteCandidates == 1 && definiteName == "C gamma_t Pi_P" && splitFull == 15 && definiteOnHalf == 2 && halfOnly == "C Omega gamma_t Pi_P",
        $"of the 16 candidates exactly one is definite: {definiteName} = {(definiteSign > 0 ? "+" : "-")}identity, inertia (128,0) on the full spinor, (64,0) on S+ and on S-, after the overall sign. The other 15 have inertia (64,64) on the full spinor. One of them, {halfOnly} = +-Omega, is definite on each half-spinor separately with opposite signs: on S+ alone it is the same form as H+ up to sign, and on the full spinor the relative sign and weight of the two halves is a free parameter of the cone (B3). Each candidate is a signed permutation matrix F with F F^T = 1, so its Hermitian representative is an involution and the inertia follows exactly from the trace. [computed]");
    bool dimsOk = dimsOfDefinite["baseRotation"] == 3 && dimsOfDefinite["baseBoost"] == 0 && dimsOfDefinite["so6"] == 15 && dimsOfDefinite["so4"] == 6 && dimsOfDefinite["fibreNonCompact"] == 0;
    Check("B2-invariance-algebra-of-the-positive-form", dimsOk,
        $"invariance algebra of H+ inside spin(1,3)+spin(6,4): {DimStr(dimsOfDefinite)}, i.e. so(3)+so(6)+so(4). The invariance algebra of a monomial form is spanned by the monomial generators that preserve it [proved: the defects M Gamma_ab are linearly independent]. Broken: the 3 base boosts and the 24 non-compact fibre generators. Both splittings used by H+ depend on u: gamma_t = gamma(u) (base 1|3) and Pi_P = volume of P_u (fibre 6|4). [computed]");

    // commutant of so(3)+so(6)+so(4) among all 16384 monomials
    var mono = new SP[1 << 14];
    mono[0] = M.Id;
    for (int i = 1; i < mono.Length; i++) { int low = BitOperations.TrailingZeroCount(i); mono[i] = G[low].Mul(mono[i & (i - 1)]); }
    var res = gens.Where(g => g.Cat is "baseRotation" or "so6" or "so4").Select(g => g.X).ToArray();
    var commIdx = new List<int>();
    for (int i = 0; i < mono.Length; i++) if (res.All(b => Comm(b, mono[i]) == 1)) commIdx.Add(i);
    commutant16 = commIdx.Select(i => mono[i]).ToList();
    bool exhaust = commutant16.All(m => cand.Count(c => c.F.Cmp(M.C.Mul(m)) != 0) == 1);
    int symFull = commutant16.Count(m => SymT(m) == 1);
    var even = commutant16.Where(m => m.ParityType() == 1).ToList();
    // on S+ (Omega = -1) the even monomials m and m Omega coincide up to sign: classes
    var classes = new List<SP>();
    foreach (var m in even) if (!classes.Any(c => c.Cmp(m) != 0 || c.Cmp(m.Mul(M.Omega)) != 0)) classes.Add(m);
    int symPlus = classes.Count(m => SymT(m) == 1), asymPlus = classes.Count(m => SymT(m) == -1);
    bool named = classes.Any(c => c.Cmp(M.Id) != 0) && classes.Any(c => c.Cmp(PiN) != 0 || c.Cmp(PiN.Mul(M.Omega)) != 0)
        && classes.Any(c => c.Cmp(PiP) != 0 || c.Cmp(PiP.Mul(M.Omega)) != 0) && classes.Any(c => c.Cmp(M.J) != 0 || c.Cmp(M.J.Mul(M.Omega)) != 0);
    Check("B3-all-invariant-forms-and-positive-cones", commutant16.Count == 16 && exhaust && symFull == 8 && even.Count == 8 && classes.Count == 4 && symPlus == 2 && asymPlus == 2 && named,
        $"of the 16384 Clifford monomials exactly {commutant16.Count} commute with so(3)+so(6)+so(4) (generated by gamma_t, the base space volume, Pi_P, Pi_N); the commutant is spanned by monomials [proved], and C times these are exactly the 16 candidates, so the candidate list is complete. Every invariant form is H+ times a commutant element. Symmetric ones: {symFull} of 16 on the full spinor; on S+ the 8 handedness-preserving ones reduce to {classes.Count} classes (1, Pi_N symmetric; Pi_P, J antisymmetric). Cones of positive invariant forms: complex full spinor 16 real parameters; real full spinor {symFull}; complex S+ {classes.Count}; real S+ {symPlus}: a + b Pi_N with a > |b| (Pi_N is an involution with trace 0). The positive form on a real S+ is therefore NOT unique up to scale: one relative weight between the two Pi_N sectors. [computed; cone dimensions proved from the commutant]");
    summary["positiveConeDimensions"] = new JsonObject { ["complexFullSpinorHermitian"] = 16, ["realFullSpinorSymmetric"] = symFull, ["complexSPlusHermitian"] = classes.Count, ["realSPlusSymmetric"] = symPlus };

    // spatial-reflection-type element: reflects the 3 base space directions and the 3 directions u(.)e_i of N_u
    var refl = M.Monomial(new[] { 11, 12, 13, 7, 8, 9 });
    bool reflOk = refl.ParityType() == 1 && Comm(refl, PiN) == -1 && Comm(refl, PiP) == 1 && Comm(refl, M.J) == -1 && refl.Mul(refl.Transpose()).Cmp(M.Id) == 1;
    Check("B4-reflection-fixes-the-relative-weight", reflOk,
        "the lift of the spatial reflection (it reverses the three base space directions and, on the soldered branch, the three directions u(.)e_i of N_u) preserves handedness, is orthogonal, anticommutes with Pi_N and commutes with Pi_P: demanding invariance under it forces b = 0, leaving H+ unique up to scale. Demanding it is a further choice. [computed]");

    // the so(3)-singlet family at the spinor level: H_t = cosh t + sinh t e5 f3
    var bst = G[5].Mul(G[10]);
    bool fam = SymT(bst) == 1 && Sq(bst) == 1 && bst.ParityType() == 1 && TrPar(bst, 1) == 0;
    int keep = gens.Count(g => g.A != 5 && g.B != 5 && g.A != 10 && g.B != 10 && g.Cat is "baseRotation" or "so6" or "so4" && Comm(g.X, bst) == 1);
    int lost = gens.Count(g => g.Cat is "so6" or "so4" && Comm(g.X, bst) == -1);
    Check("B5-singlet-family-on-spinors", fam && keep == 3 + 10 + 3 && lost == 8,
        $"the family parameter of S8 acts on spinors through the boost e5 f3 (singlet direction of P_u with the trace direction): H_t = cosh t + sinh t e5 f3 is symmetric positive definite for every t (e5 f3 is a symmetric involution, trace 0), handedness-preserving, and invariant under so(3)+so(5)+so(3) ({keep} generators, containing the diagonal so(3)); it is not invariant under {lost} of the 21 compact fibre generators of the t = 0 member. Different t give inequivalent choices of the compact subalgebra. [computed]");
}

// =====================================================================================================
// K. The dressed first-order base operator K^a = H+ gamma_t^-1 gamma^a
// =====================================================================================================
int[] BaseIdx = { TT, 11, 12, 13 };
var Ksp = new SP[4]; var kw = new long[] { 1, -1, -1, -1 };   // K^a = kw[a] * Ksp[a]
Ksp[0] = M.Id;
for (int i = 1; i < 4; i++) Ksp[i] = gt.Mul(G[BaseIdx[i]]);
var F660 = Enumerable.Range(0, 14).Select(a => M.Prod(M.C, G[a], M.J)).ToArray();
{
    // phase660 controls
    bool c660a = Enumerable.Range(0, 14).All(a => SymT(M.C.Mul(G[a])) == -1 && M.C.Mul(G[a]).ParityType() == 1);
    bool c660b = Enumerable.Range(0, 14).All(a => SymT(F660[a]) == (M.Tangent.Contains(a) ? 1 : -1));
    long tr = TrPar(F660[TT], 1);
    bool c660c = SymT(F660[TT]) == 1 && F660[TT].ParityType() == 1 && tr == 0 && F660[TT].Cmp(PiN) != 0;
    bool rel = Enumerable.Range(0, 4).All(a => PiN.Mul(F660[BaseIdx[a]]).Cmp(Ksp[a]) != 0);
    Check("K1-phase660-controls-reproduced", c660a && c660b && c660c && rel,
        "undressed forms: C Gamma_a is antisymmetric for all 14 directions; C Gamma_a J is symmetric for the 4 base directions and antisymmetric for the 10 fibre directions; the phase660 time form C Gamma_t J on S+ is +-Pi_N, an involution with trace 0, inertia (32,32). The dressed operator is K^a = +-Pi_N (C Gamma^a J) for base a: the dressing is multiplication by the volume element of the negative 4-plane, i.e. a sign flip on the Pi_N = -1 sector. [computed]");

    bool sym = Ksp.All(k => SymT(k) == 1 && k.ParityType() == 1);
    bool sq = Enumerable.Range(1, 3).All(i => Sq(Ksp[i]) == 1);
    bool anti = true;
    for (int i = 1; i < 4; i++) for (int j = i + 1; j < 4; j++) anti &= Comm(Ksp[i], Ksp[j]) == -1;
    bool dense = true; var samples = new[] { new long[] { 1, 2, 2 }, new long[] { 2, 3, 6 }, new long[] { 0, 0, 5 } };
    foreach (var k in samples)
    {
        var x = new IM(64);
        for (int i = 0; i < 3; i++) x.AddSP(Ksp[i + 1], kw[i + 1] * k[i], evenMap, 0, 0, 64);
        long k2 = k.Sum(v => v * v);
        dense &= x.Mul(x).IsScalar(k2) && x.Trace() == 0 && x.IsSymmetric();
    }
    Check("K2-base-operator-symmetric-positive-speed-one", sym && sq && anti && dense,
        "K^t = H+ = identity (positive definite); K^i = -e6 f_i, i = 1..3: real SYMMETRIC, handedness-preserving, square +1, mutually anticommuting. Hence (k.K)^2 = |k|^2 for every k [proved from the computed relations; confirmed densely on S+ at k = (1,2,2), (2,3,6), (0,0,5)] and k.K is traceless: det(w K^t - k_i K^i) = (w^2 - |k|^2)^32 on S+, all roots real, squared speeds exactly 1, independent of u. A REAL single-handed anticommuting S+ has a non-vanishing base kinetic term psi^T K^a d_a psi with positive time form; health criteria H1-H4 hold on the base directions for real S+, complex S+ and the full spinor (K is real symmetric and block-diagonal in handedness). [computed + proved]");

    // covariance of the base operator under each of the 51 generators
    var eta = new long[] { 1, -1, -1, -1 };
    var preserved = Cats.ToDictionary(c => c, _ => 0);
    bool rhoOk = true;
    foreach (var g in gens)
    {
        var rho = new long[4, 4]; bool ok = true;
        for (int a = 0; a < 4; a++)
        {
            var l = g.X.Transpose().Mul(Ksp[a]); var r = Ksp[a].Mul(g.X);
            int s = l.Cmp(r);
            if (s == -1) continue;            // defect zero
            if (s == 0) { ok = false; continue; }
            int found = -1, c = 0;
            for (int b = 0; b < 4; b++) { int cc = r.Cmp(Ksp[b]); if (cc != 0) { found = b; c = cc; } }
            if (found < 0) { ok = false; continue; }
            rho[a, found] = 2 * kw[a] * c * kw[found];
        }
        if (ok)
        {
            preserved[g.Cat]++;
            for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) rhoOk &= rho[a, b] * eta[b] == -rho[b, a] * eta[a];
        }
    }
    bool cov = preserved["baseRotation"] == 3 && preserved["baseBoost"] == 3 && preserved["so6"] == 15 && preserved["so4"] == 6 && preserved["fibreNonCompact"] == 0;
    Check("K3-covariance-of-the-base-operator", cov && rhoOk,
        $"B^T K^a + K^a B = rho(B)^a_b K^b with rho in so(1,3) holds for {preserved.Values.Sum()} of the 51 generators: all 3 base rotations, all 3 base BOOSTS (K^t = H+ is the time component of a base vector of bilinears), the 15 + 6 compact fibre generators; it fails for all 24 non-compact fibre generators. With the internal bundle treated as abstract the free base operator keeps base Lorentz covariance and loses only the non-compact internal generators. On the soldered branch a boost is (base boost) + (its image in so(6,4)), and that image lies entirely in the non-compact part (S6), so the boosts are broken there: the residual algebra is the diagonal so(3). The breaking is spontaneous in the sense that the operator is covariant when u is transformed too (S3). [computed; the soldered statement proved from S6 and the linear independence of the defects]");
    full["baseOperatorCovariancePreservedByCategory"] = new JsonObject(preserved.Select(p => new KeyValuePair<string, JsonNode?>(p.Key, p.Value)));
    summary["baseSquaredSpeed"] = "1";
}

// =====================================================================================================
// F. Fibre derivatives
// =====================================================================================================
int fibreSymmetricCount, fibreAntisymmetricCount;
{
    var Kf = Fibre.ToDictionary(a => a, a => gt.Mul(G[a]));
    bool pAnti = PP.All(a => SymT(Kf[a]) == -1 && Sq(Kf[a]) == -1 && Kf[a].ParityType() == 1);
    bool nSym = NN.All(a => SymT(Kf[a]) == 1 && Sq(Kf[a]) == 1 && Kf[a].ParityType() == 1);
    var all13 = Enumerable.Range(1, 3).Select(i => Ksp[i]).Concat(Fibre.Select(a => Kf[a])).ToList();
    bool anti = true;
    for (int i = 0; i < 13; i++) for (int j = i + 1; j < 13; j++) anti &= Comm(all13[i], all13[j]) == -1;
    // dense check of the covariant symbol square on the full spinor
    var ks = new long[] { 1, 2, 3, 2, 1, 3, 1, 2, 1, 4, 1, 2, 3 };   // base 3, P 6, N 4
    var x = new IM(128);
    for (int i = 0; i < 13; i++) x.AddSP(all13[i], ks[i]);
    long expect = ks.Take(3).Sum(v => v * v) - ks.Skip(3).Take(6).Sum(v => v * v) + ks.Skip(9).Sum(v => v * v);
    bool dense = x.Mul(x).IsScalar(expect);
    fibreSymmetricCount = Fibre.Count(a => SymT(Kf[a]) == 1);
    fibreAntisymmetricCount = Fibre.Count(a => SymT(Kf[a]) == -1);
    Check("F1-fibre-direction-symmetry-types", pAnti && nSym && anti && dense,
        $"K^a = H+ gamma_t^-1 gamma^a for fibre a: SYMMETRIC with square +1 for the 4 directions of N_u (they behave as space directions); ANTISYMMETRIC with square -1 for the 6 directions of P_u (they carry the Clifford sign of the base time). All 13 non-time K^a anticommute pairwise, so the covariant symbol squares to k_base^2 + k_N^2 - k_P^2 [proved; dense check on the full spinor at one integer sample gives {expect}]: the roots w are imaginary for momenta along P_u. With phase660's C Gamma_a J all 10 fibre directions were antisymmetric; the dressing repairs the 4 of N_u and not the 6 of P_u. [computed]");

    // is there ANY residual-covariant real symmetric first-order matrix for the P_u directions on real S+?
    int symAlt = 0, total = 0;
    foreach (var m in commutant16)
    {
        var k = m.Mul(Kf[0]);
        if (k.ParityType() != 1) continue;
        total++;
        if (SymT(k) == 1) symAlt++;
    }
    int symAltN = commutant16.Count(m => m.Mul(Kf[7]).ParityType() == 1 && SymT(m.Mul(Kf[7])) == 1);
    Check("F2-no-real-first-order-term-along-P", total == 8 && symAlt == 0 && symAltN == 4,
        $"every so(3)+so(6)+so(4)-covariant handedness-preserving matrix carrying a P_u vector index is (commutant element) x e6 e_j: {total} monomials, of which {symAlt} are symmetric. On a REAL anticommuting S+ no first-order term with a derivative along P_u exists at all (it is a total derivative), even after reducing the symmetry to the residual compact algebra. For N_u {symAltN} of 8 are symmetric (2 independent on S+). [computed]");

    var tab = new JsonArray
    {
        new JsonObject { ["field"] = "real S+ (anticommuting), covariant operator", ["timeFormPositive"] = true, ["directionsWithSymmetricK"] = 1 + 3 + fibreSymmetricCount, ["defect"] = fibreAntisymmetricCount, ["symmetricHyperbolicOn"] = "t + 3 base + 4 N_u (8 of 14); the 6 P_u derivatives drop out" },
        new JsonObject { ["field"] = "complex S+, covariant operator i psi^dagger K^a d_a psi", ["timeFormPositive"] = true, ["directionsWithHermitianK"] = 1 + 3 + fibreSymmetricCount, ["defect"] = fibreAntisymmetricCount, ["symmetricHyperbolicOn"] = "t + 3 base + 4 N_u; the P_u terms are anti-Hermitian (imaginary roots if kept, total derivative in the real part of the action)" },
        new JsonObject { ["field"] = "full spinor (real or complex), covariant operator", ["timeFormPositive"] = true, ["directionsWithSymmetricK"] = 1 + 3 + fibreSymmetricCount, ["defect"] = fibreAntisymmetricCount, ["symmetricHyperbolicOn"] = "same 8 of 14" },
        new JsonObject { ["field"] = "complex field, P_u terms multiplied by i (a further choice, not the covariant operator)", ["timeFormPositive"] = true, ["directionsWithHermitianK"] = 14, ["defect"] = 0, ["symmetricHyperbolicOn"] = "all 14: one time and 13 space-like directions, symbol square k_base^2 + k_N^2 + k_P^2; the relative coefficients of the N_u and P_u terms are free under the residual algebra" },
    };
    full["fibreHyperbolicity"] = tab;
    bool iDress = PP.All(a => Sq(Kf[a]) == -1);   // (i K)^2 = +1, anticommutation unchanged
    Check("F3-fourteen-dimensional-hyperbolicity", fibreSymmetricCount == 4 && fibreAntisymmetricCount == 6 && iDress,
        "with the covariant operator and the positive form the first-order system is symmetric-hyperbolic on 8 of the 14 directions (time, 3 base space, 4 of N_u) for real S+, complex S+ and the full spinor alike; defect 6 (P_u). Multiplying the six P_u matrices by i makes all 14 Hermitian for a COMPLEX field, with symbol square k_base^2 + k_N^2 + k_P^2 (one time, 13 space-like) [proved from the computed squares and anticommutators]; that is a further choice, it is unavailable for a real field (F2), and under the residual algebra nothing fixes the relative coefficients of the base, N_u and P_u terms [inferred: so(3), so(4), so(6) act on separate index blocks]. No claim is made about what fibre dependence means.");
    summary["fibreDirectionsSymmetric"] = fibreSymmetricCount;
    summary["fibreDirectionsAntisymmetric"] = fibreAntisymmetricCount;
}

// =====================================================================================================
// Z. The one-form spinor
// =====================================================================================================
int rsRankGeneric, rsRankNull;
{
    // (a) spinor part dressed (H+ = 1), index undressed (the (7,7) metric): 64 x diag(eta); (b) both dressed
    int posDir = M.Eta.Count(e => e == 1), negDir = 14 - posDir;
    var a = (64 * posDir, 64 * negDir, 0);
    var aBase = (64 * M.Tangent.Count(i => M.Eta[i] == 1), 64 * M.Tangent.Count(i => M.Eta[i] == -1), 0);
    var aFib = (64 * Fibre.Count(i => M.Eta[i] == 1), 64 * Fibre.Count(i => M.Eta[i] == -1), 0);
    var b = (64 * 14, 0, 0);
    var fibOnly = (64 * (1 + 10), 64 * 3, 0);
    full["oneFormTimeFormInertiaRealSPlus"] = new JsonObject
    {
        ["spinorDressedIndexUndressed"] = In3(a), ["ofWhichBaseIndex"] = In3(aBase), ["ofWhichFibreIndex"] = In3(aFib),
        ["spinorDressedFibreIndexDressedBaseIndexUndressed"] = In3(fibOnly), ["bothDressed"] = In3(b),
        ["undressedPhase660FormTimesUndressedIndex"] = "(448,448)",
    };
    Check("Z1-one-form-time-form-inertia", a == (448, 448, 0) && aBase == (64, 192, 0) && aFib == (384, 256, 0) && b == (896, 0, 0) && fibOnly == (704, 192, 0),
        $"real one-form spinor with values in S+ (896 real components), algebraic time form (spinor form) x (index metric): (a) spinor part dressed, index undressed (the (7,7) metric, signs as in A1): {In3(a)} [base index {In3(aBase)}, fibre index {In3(aFib)}]; fibre index dressed by G(., theta .), base index undressed: {In3(fibOnly)}; (b) both dressed (base index by g_E = g + 2 u u, fibre index by G(., theta .)): {In3(b)}. The invariance algebra of (b) is again so(3)+so(6)+so(4) [proved: X (x) g + H (x) Y = 0 with H, g invertible forces X = c H, and B + B^T = c forces c = 0 by tracelessness]; in particular dressing the BASE index with g_E breaks the base boosts even for the abstract bundle. [computed; inertia of a diagonal sign matrix]");

    // simplest dressed Rarita-Schwinger-type base operator on base-index components: K^d_{bc} = e6 gamma^b gamma^d gamma^c (b, d, c distinct)
    long[] etaB = { 1, -1, -1, -1 };
    SP Blk(int bb, int d, int c) => M.Prod(gt, G[BaseIdx[bb]], G[BaseIdx[d]], G[BaseIdx[c]]);
    bool blockSym = true, undressedAnti = true;
    for (int bb = 0; bb < 4; bb++)
        for (int d = 0; d < 4; d++)
            for (int c = 0; c < 4; c++)
            {
                if (bb == d || d == c || bb == c) continue;
                blockSym &= Blk(bb, d, c).Transpose().Cmp(Blk(c, d, bb)) == 1 && Blk(bb, d, c).ParityType() == 1;
                var und = M.Prod(M.C, G[BaseIdx[bb]], G[BaseIdx[d]], G[BaseIdx[c]]);
                var undT = M.Prod(M.C, G[BaseIdx[c]], G[BaseIdx[d]], G[BaseIdx[bb]]);
                undressedAnti &= und.Transpose().Cmp(undT) == -1;
            }
    IM Symbol(long[] p)
    {
        var k = new IM(256);
        for (int bb = 0; bb < 4; bb++)
            for (int d = 0; d < 4; d++)
                for (int c = 0; c < 4; c++)
                {
                    if (bb == d || d == c || bb == c || p[d] == 0) continue;
                    k.AddSP(Blk(bb, d, c), etaB[bb] * etaB[d] * etaB[c] * p[d], evenMap, bb, c, 64);
                }
        return k;
    }
    // time form: coefficient of p_t; zero on the time-index block; on the 192 space-index components an exact quadratic identity
    var kt = Symbol(new long[] { 1, 0, 0, 0 });
    bool tNull = true;
    for (int i = 0; i < 64; i++) for (int j = 0; j < 256; j++) tNull &= kt.A[i, j] == 0 && kt.A[j, i] == 0;
    var m192 = new IM(192);
    for (int i = 0; i < 192; i++) for (int j = 0; j < 192; j++) m192.A[i, j] = kt.A[64 + i, 64 + j];
    var m2 = m192.Mul(m192);
    int sigma = m2.Lin(1, m192, -1).Lin(1, IM.Scalar(192, 1), -2).IsZero() ? 1 : m2.Lin(1, m192, 1).Lin(1, IM.Scalar(192, 1), -2).IsZero() ? -1 : 0;
    // sigma = +1: (M - 2)(M + 1) = 0, eigenvalues 2 and -1; sigma = -1: eigenvalues -2 and 1. trace 0 => multiplicities 64 (|2|) and 128 (|1|)
    bool inert = sigma != 0 && m192.Trace() == 0 && m192.IsSymmetric() && kt.IsSymmetric();
    full["rsTypeTimeForm"] = new JsonObject { ["nullDirections"] = 64, ["eigenvalueOfMagnitudeTwoCount"] = 64, ["eigenvalueOfMagnitudeOneCount"] = 128, ["signsOpposite"] = true, ["sigma"] = sigma };

    var mom = new (string Kind, long[] P)[]
    {
        ("time-like", new long[] { 1, 0, 0, 0 }), ("time-like", new long[] { 3, 1, 2, 1 }), ("space-like", new long[] { 0, 1, 0, 0 }),
        ("space-like", new long[] { 1, 2, 2, 1 }), ("null", new long[] { 1, 1, 0, 0 }), ("null", new long[] { 3, 1, 2, 2 }),
    };
    var rtab = new JsonArray(); bool gauge = true; var ranks = new Dictionary<string, HashSet<int>>();
    var rk = new int[mom.Length];
    Parallel.For(0, mom.Length, new ParallelOptions { MaxDegreeOfParallelism = 3 }, i => rk[i] = Symbol(mom[i].P).RankExact());
    for (int i = 0; i < mom.Length; i++)
    {
        var k = Symbol(mom[i].P);
        // gauge direction zeta_c = p_c epsilon
        var pv = new IM(256);
        for (int c = 0; c < 4; c++) for (int s = 0; s < 64; s++) pv.A[c * 64 + s, s] = mom[i].P[c];
        var prod = k.Mul(pv);
        gauge &= prod.IsZero() && k.IsSymmetric();
        if (!ranks.ContainsKey(mom[i].Kind)) ranks[mom[i].Kind] = new HashSet<int>();
        ranks[mom[i].Kind].Add(rk[i]);
        rtab.Add(new JsonObject { ["momentumLowerIndex"] = "(" + string.Join(",", mom[i].P) + ")", ["kind"] = mom[i].Kind, ["rankOf256"] = rk[i] });
    }
    full["rsTypeSymbolRanks"] = rtab;
    bool rankPattern = ranks["time-like"].Count == 1 && ranks["space-like"].Count == 1 && ranks["null"].Count == 1
        && ranks["time-like"].First() == 192 && ranks["space-like"].First() == 192 && ranks["null"].First() < 192;
    rsRankGeneric = ranks["time-like"].First(); rsRankNull = ranks["null"].First();
    Check("Z2-dressed-rarita-schwinger-type-base-operator", blockSym && undressedAnti && tNull && inert && gauge && rankPattern,
        $"simplest dressed operator on the base-index components of a real S+ one-form spinor (4 x 64 = 256): zeta_b^T e6 gamma^[b gamma^d gamma^c] d_d zeta_c, base index contracted with the UNDRESSED base metric. It is block-symmetric, so it does NOT vanish on a real anticommuting S+ (the undressed C-based form is block-antisymmetric: phase660 control). Time form: identically zero on the 64 time-index components; on the 192 space-index components M^2 {(sigma > 0 ? "-" : "+")} M - 2 = 0 with trace 0, so 64 directions of one sign (|eigenvalue| 2, the gamma-trace part) and 128 of the other (|eigenvalue| 1): INDEFINITE before any gauge reduction, criterion H1 fails as it stands. Symbol: K(p)(p (x) epsilon) = 0 for all six sample momenta (64 gauge directions, zeta -> zeta + d epsilon); exact rank {rsRankGeneric} of 256 at time-like and space-like samples, {rsRankNull} at null samples. Covariance under the base Lorentz algebra holds because e6 intertwines it (K3), so the rank depends only on the orbit of p: the rank drops exactly on the null cone, squared speed 1 [computed at samples + proved by covariance]. No canonical operator was found for the mixed base/fibre index sector; none is claimed. [computed]");
    summary["oneFormTimeFormBothDressed"] = In3(b);
    summary["oneFormTimeFormSpinorDressedOnly"] = In3(a);
    summary["rsTypeTimeFormBeforeGaugeReduction"] = "indefinite: 128 of one sign, 64 of the other, 64 null (of 256)";
    summary["rsTypeSymbolRankGeneric"] = rsRankGeneric;
    summary["rsTypeSymbolRankNull"] = rsRankNull;

    // handedness bookkeeping of the gauge map versus the action cross-coupling
    bool dPreserves = true;                     // zeta_a = d_a epsilon carries no gamma matrix: same handedness as epsilon
    bool crossOpp = M.C.ParityType() == -1 && M.C.Mul(G[0]).Mul(G[1]).ParityType() == -1;   // nu^T C d.zeta and nu^T C Gamma Gamma d zeta pair opposite parities
    // dressed intertwiners: with base Lorentz kept they are e6 x (even fibre commutant element), still handedness-exchanging;
    // with only the residual compact algebra the identity (handedness-preserving) is also an intertwiner
    bool dressedOdd = gt.ParityType() == -1 && new[] { PiN, PiP, M.J }.All(x => x.ParityType() == 1)
        && gens.Where(g => g.Cat is "baseRotation" or "baseBoost").All(g => Inv(gt, g.X)) && gens.Where(g => g.Cat == "baseBoost").All(g => !Inv(M.Id, g.X));
    bool residualEven = M.Id.ParityType() == 1 && gens.Where(g => g.Cat is "baseRotation" or "so6" or "so4").All(g => Inv(M.Id, g.X));
    Check("Z3-gauge-map-versus-cross-coupling-handedness", dPreserves && crossOpp && dressedOdd && residualEven,
        "removing the wrong-sign and null index components needs a gauge symmetry zeta -> zeta + d epsilon; d carries no gamma matrix, so epsilon has the SAME handedness as zeta. The draft-type action cross-coupling (nu^T C d.zeta, nu^T C Gamma Gamma d zeta) pairs OPPOSITE handedness because C exchanges the two (phase660 and its verification). So with (nu, zeta) of opposite handedness nu cannot be the partner of the gauge parameter of zeta, and with equal handedness the cross-coupling is absent: TENSION, reported squarely. The dressing does not remove it while base Lorentz covariance is kept: the base-covariant dressed intertwiners are e6 times an even fibre commutant element, still handedness-exchanging, so the same words still need opposite handedness. If only the residual compact algebra is demanded, the identity (handedness-preserving) is an intertwiner too and an equal-handedness cross term nu^T d.zeta with the dressed index metric exists; but then S+ and S- are isomorphic (R2) and the handedness assignment has no invariant meaning. Either way the tension is not resolved by this construction. [computed parity types and invariances; the conclusion inferred]");
}

// =====================================================================================================
// R. Representation content under the residual algebras; the index with a positive norm; mass-type singlets
// =====================================================================================================
long symSoldSo3 = 0, asymSoldSo3 = 0, symSoldLorentz = 0, asymSoldLorentz = 0;
{
    // commuting involutions: i e0e1, i e2e3, i e4e5 (so(6)), i f0f1, i f2f3 (so(4)), i f4f5 (base rotation), chi4 = i Vol4
    var pairs = new (int, int)[] { (0, 1), (2, 3), (4, 5), (7, 8), (9, 10), (11, 12) };
    var tm = pairs.Select(p => G[p.Item1].Mul(G[p.Item2])).Append(M.Vol4).ToArray();
    bool invol = tm.All(t => Sq(t) == -1);
    for (int i = 0; i < 7; i++) for (int j = i + 1; j < 7; j++) invol &= Comm(tm[i], tm[j]) == 1;
    var trA = new GI[128]; var trAO = new GI[128];
    for (int A = 0; A < 128; A++)
    {
        var m = M.Id; int unit = 0;
        for (int k = 0; k < 7; k++) if ((A >> k & 1) == 1) { m = m.Mul(tm[k]); unit++; }
        trA[A] = new GI(m.Trace(), 0).Unit(unit);
        trAO[A] = new GI(m.TraceMul(M.Omega), 0).Unit(unit);
    }
    var wt = new Dictionary<int, List<int[]>> { [1] = new(), [-1] = new() };
    bool integral = true;
    foreach (int par in new[] { 1, -1 })
        for (int sv = 0; sv < 128; sv++)
        {
            var s = Enumerable.Range(0, 7).Select(k => (sv >> k & 1) == 1 ? -1 : 1).ToArray();
            GI tot = new(0, 0);
            for (int A = 0; A < 128; A++)
            {
                int sg = 1;
                for (int k = 0; k < 7; k++) if ((A >> k & 1) == 1) sg *= s[k];
                tot += (trA[A] + trAO[A].Scale(-par)).Scale(sg);   // Omega = -par on Fock parity par: projector (1 - par Omega)/2
            }
            integral &= tot.Im == 0 && (tot.Re == 0 || tot.Re == 256);
            if (tot.Re == 256) wt[par].Add(s);
        }
    bool cnt = wt[1].Count == 64 && wt[-1].Count == 64;
    // labels: chi10 = i J = T0 T1 T2 T3 T4 (phase660: chi10 = + i J, chi4 = + i Vol4)
    int c10 = M.Prod(tm[0], tm[1], tm[2], tm[3], tm[4]).Cmp(M.J);
    string Lbl(int[] s) => $"{(s[6] > 0 ? "L" : "R")};{(s[0] * s[1] * s[2] > 0 ? "4" : "4bar")},{(s[3] * s[4] > 0 ? "2,1" : "1,2")}";
    int Chi10(int[] s) => c10 * s[0] * s[1] * s[2] * s[3] * s[4];   // T0..T4 = i^5 (monomial) = i * (c10 J)
    var content = new Dictionary<int, SortedDictionary<string, int>> { [1] = new(), [-1] = new() };
    var content16 = new SortedDictionary<string, int>();
    foreach (int par in new[] { 1, -1 })
        foreach (var s in wt[par])
        {
            string l = Lbl(s);
            content[par][l] = content[par].GetValueOrDefault(l) + 1;
            if (par == 1) { string k = $"({(s[6] > 0 ? "L" : "R")};{(Chi10(s) > 0 ? "16" : "16bar")}) -> ({Lbl(s)})"; content16[k] = content16.GetValueOrDefault(k) + 1; }
        }
    bool dec = content[1].Count == 4 && content[1].Values.All(v => v == 16)
        && content16.Count == 4 && content16.Values.All(v => v == 16)
        && content16.Keys.All(k => k.StartsWith("(L;16) ->") || k.StartsWith("(R;16bar) ->"));
    // within (L;16): so(6) and so(4) chiralities are correlated
    var l16 = content16.Keys.Where(k => k.StartsWith("(L;16)")).ToList();
    bool corr = l16.Count == 2 && ((l16.Any(k => k.EndsWith("(L;4,2,1)")) && l16.Any(k => k.EndsWith("(L;4bar,1,2)"))) || (l16.Any(k => k.EndsWith("(L;4,1,2)")) && l16.Any(k => k.EndsWith("(L;4bar,2,1)"))));
    full["sPlusUnderBaseLorentzTimesCompactInternal"] = new JsonObject(content16.Select(p => new KeyValuePair<string, JsonNode?>(p.Key, p.Value)));
    Check("R1-s-plus-under-the-compact-internal-algebra", invol && integral && cnt && c10 != 0 && dec && corr,
        $"weights by exact projector traces over seven commuting involutions. S+ = (L;16) + (R;16bar) (phase660 labels chi4 = +i Vol4, chi10 = +i J) restricts under so(6)+so(4) = su(4)+su(2)+su(2) as: {string.Join("; ", content16.Keys)} (16 weights each). With the naming '4' := positive so(6) chirality and '(2,1)' := positive so(4) chirality: (L;16) -> (4,2,1) + (4bar,1,2) or its relabelling; the computed fact is that inside (L;16) the so(6) and so(4) chiralities are correlated. [computed]");

    // characters under so(3)+so(6)+so(4): drop chi4, keep the six compact involutions
    string Key6(int[] s) => string.Join(",", s.Take(6));
    var cp = wt[1].GroupBy(Key6).ToDictionary(g => g.Key, g => g.Count());
    var cm = wt[-1].GroupBy(Key6).ToDictionary(g => g.Key, g => g.Count());
    bool sameChar = cp.Count == 64 && cm.Count == 64 && cp.All(p => p.Value == 1 && cm.GetValueOrDefault(p.Key) == 1);
    Check("R2-handedness-invisible-to-the-residual-compact-algebra", sameChar,
        "under so(3)+so(6)+so(4) (boosts dropped) S+ and S- have IDENTICAL characters: each of the 64 weights occurs once in each. Both are (2;4,2,1) + (2;4bar,1,2) + (2;4bar,2,1) + (2;4,1,2). The distinction between the two handednesses, and with it any net chirality count, is carried by the base boosts alone (L versus R); it is not visible to the residual compact algebra. [computed]");

    // net chirality with base Lorentz kept: unchanged by the dressing
    int nL16 = wt[1].Count(s => s[6] > 0 && Chi10(s) > 0) / 32, nL16bar = wt[1].Count(s => s[6] > 0 && Chi10(s) < 0) / 32;
    int w421 = wt[1].Count(s => s[6] > 0 && s[0] * s[1] * s[2] > 0 && s[3] * s[4] > 0), w4b21 = wt[1].Count(s => s[6] > 0 && s[0] * s[1] * s[2] < 0 && s[3] * s[4] > 0);
    int w4b12 = wt[1].Count(s => s[6] > 0 && s[0] * s[1] * s[2] < 0 && s[3] * s[4] < 0), w412 = wt[1].Count(s => s[6] > 0 && s[0] * s[1] * s[2] > 0 && s[3] * s[4] < 0);
    bool net = nL16 - nL16bar == 1 && ((w421 == 16 && w4b21 == 0 && w4b12 == 16 && w412 == 0) || (w421 == 0 && w4b21 == 16 && w4b12 == 0 && w412 == 16));
    Check("R3-net-index-with-positive-norm", net && definiteCandidates == 1,
        "the net count n(L;16) - n(L;16bar) = +1 per real S+ is a statement about the module under spin(1,3)+spin(6,4); no bilinear form enters it, so the dressing cannot change it [proved]. Refined to spin(1,3)+so(6)+so(4) it is still chiral: among the L states one of (4,2,1), (4bar,2,1) occurs and not the other, likewise for (1,2) [computed]. H+ is the identity on S+, so every counted state has positive norm [computed]. So in the abstract-bundle reading (base Lorentz kept, internal algebra reduced to its compact part) the phase660 net index per real field is a count of positive-norm states and is unchanged; the phase660 caveats (counting rule, assignment, accompanying higher-spin and 144-type content) are untouched by this study.");

    // invariant bilinears on real S+ under so(3)+so(6)+so(4): from the commutant (B3): symmetric {1, Pi_N}, antisymmetric {Pi_P, J}
    bool shift = Enumerable.Range(1, 3).All(i => Comm(PiP, Ksp[i]) == 1 && Comm(M.J, Ksp[i]) == 1) && Sq(PiP) == -1 && Sq(M.J) == -1;
    var boostGens = gens.Where(g => g.Cat == "baseBoost").Select(g => g.X).ToList();
    int withBoosts = new[] { M.Id, PiN, PiP, M.J }.Count(f => boostGens.All(b => Inv(f, b)));
    Check("R4-mass-type-singlets-abstract-reading", shift && withBoosts == 0,
        "abstract-bundle reading. Under so(3)+so(6)+so(4) a real S+ carries 2 symmetric invariant bilinears (1, Pi_N: the positive cone) and 2 antisymmetric ones (Pi_P, J) (B3). For anticommuting real fields the antisymmetric ones are the candidate zeroth-order terms; both COMMUTE with every K^i, so w = +-|k| +- mu: a u-dependent frame-shift of the spectrum, no gap [proved from the computed relations]. With the base boosts restored none of the four is invariant: 0 symmetric and 0 antisymmetric singlets. In this reading no mass-type bilinear on a single handedness is permitted by the dressed structure. [computed]");
    summary["massTypeSingletsAbstractWithBaseLorentz"] = 0;
    summary["antisymmetricSingletsAbstractWithoutBoosts"] = 2;

    // soldered reading: the diagonal so(3). Cartan L_z = base rotation + rotation in N_u (charge 1) + so(5) quintet (charges 2, 1)
    Dictionary<int, long> So3W(List<int[]> ws)
    {
        var d = new Dictionary<int, long>();
        foreach (var s in ws) { int m2 = s[5] + s[3] + 2 * s[0] + s[1]; d[m2] = d.GetValueOrDefault(m2) + 1; }
        return d;
    }
    var so3P = Chars.Sl2(So3W(wt[1])); var so3M = Chars.Sl2(So3W(wt[-1]));
    bool so3ok = so3P.Count == 3 && so3P.GetValueOrDefault(6) == 4 && so3P.GetValueOrDefault(4) == 8 && so3P.GetValueOrDefault(2) == 4 && so3P.SequenceEqual(so3M);
    foreach (var (dim, mult) in so3P) { bool half = dim % 2 == 0; symSoldSo3 += half ? mult * (mult - 1) / 2 : mult * (mult + 1) / 2; asymSoldSo3 += half ? mult * (mult + 1) / 2 : mult * (mult - 1) / 2; }
    Check("R5-soldered-reading-diagonal-so3", so3ok && symSoldSo3 == 40 && asymSoldSo3 == 56,
        $"soldered reading (internal = image of the Lorentz algebra; residual algebra = the diagonal so(3), whose Cartan element is the base rotation plus the rotation of the triplet of N_u plus the charge-(2,1) rotation of the quintet of P_u): real S+ = {string.Join(" + ", so3P.Reverse().Select(p => $"{p.Value} x (dim {p.Key})"))}, i.e. spins 5/2, 3/2, 1/2 with multiplicities 4, 8, 4; S- identical. Invariant bilinears: {symSoldSo3} symmetric (so the cone of so(3)-invariant positive forms is {symSoldSo3}-dimensional) and {asymSoldSo3} antisymmetric. [computed by characters; the Cartan charges derived from the 1+1+3+5 content of S7]");

    // soldered reading with NO observer field: the diagonal so(1,3), by formal characters of sl2 x sl2
    Dictionary<(int, int), long> LorW(bool sPlus)
    {
        var d = new Dictionary<(int, int), long>();
        for (int sv = 0; sv < 32; sv++)
        {
            var sg = Enumerable.Range(0, 5).Select(k => (sv >> k & 1) == 1 ? -1 : 1).ToArray();
            bool is16 = sg.Aggregate(1, (x, y) => x * y) > 0;
            int a = sg[0] + sg[1] + sg[2], b = sg[1] - sg[0] - sg[3];
            // S+ = L (x) 16 + R (x) 16bar ; S- = L (x) 16bar + R (x) 16
            bool withL = is16 == sPlus;
            foreach (int e in new[] { 1, -1 })
            {
                var key = withL ? (a + e, b) : (a, b + e);
                d[key] = d.GetValueOrDefault(key) + 1;
            }
        }
        return d;
    }
    var vec = new Dictionary<(int, int), long>();
    foreach (var (a, b) in new[] { (2, -2), (2, 2), (2, 0), (0, -2), (0, 0) }) foreach (int e in new[] { 1, -1 }) vec[(e * a, e * b)] = vec.GetValueOrDefault((e * a, e * b)) + 1;
    var vecDec = Chars.Sl2Sl2(vec);
    var s16 = new Dictionary<(int, int), long>();
    for (int sv = 0; sv < 32; sv++)
    {
        var sg = Enumerable.Range(0, 5).Select(k => (sv >> k & 1) == 1 ? -1 : 1).ToArray();
        if (sg.Aggregate(1, (x, y) => x * y) < 0) continue;
        var key = (sg[0] + sg[1] + sg[2], sg[1] - sg[0] - sg[3]);
        s16[key] = s16.GetValueOrDefault(key) + 1;
    }
    var dec16 = Chars.Sl2Sl2(s16);
    bool ctrl = vecDec.Count == 2 && vecDec.GetValueOrDefault((3, 3)) == 1 && vecDec.GetValueOrDefault((1, 1)) == 1
        && dec16.Count == 2 && dec16.GetValueOrDefault((4, 2)) == 1 && dec16.GetValueOrDefault((2, 4)) == 1;
    var lorP = Chars.Sl2Sl2(LorW(true)); var lorM = Chars.Sl2Sl2(LorW(false));
    foreach (var ((a, b), mult) in lorP) { bool orth = (a + b) % 2 == 0; symSoldLorentz += orth ? mult * (mult + 1) / 2 : mult * (mult - 1) / 2; asymSoldLorentz += orth ? mult * (mult - 1) / 2 : mult * (mult + 1) / 2; }
    // consistency with R5: restrict (a,b) to the diagonal sl2
    var restr = new Dictionary<int, long>();
    foreach (var ((a, b), mult) in lorP) for (int d = System.Math.Abs(a - b) + 1; d <= a + b - 1; d += 2) restr[d] = restr.GetValueOrDefault(d) + mult;
    bool cons = restr.Count == so3P.Count && restr.All(p => so3P.GetValueOrDefault(p.Key) == p.Value);
    bool lorOk = lorP.Count == 8 && lorP.Values.All(v => v == 1) && lorP.Keys.All(k => (k.Item1 + k.Item2) % 2 == 1) && lorP.Sum(p => p.Key.Item1 * p.Key.Item2 * p.Value) == 64 && lorP.SequenceEqual(lorM);
    // explicit members
    var ag = M.C.Mul(G[10]); var agJ = ag.Mul(M.J);
    var dAg = InvDims(ag);
    bool agOk = SymT(ag) == -1 && SymT(agJ) == -1 && ag.ParityType() == 1 && Sq(ag) == -1 && Enumerable.Range(1, 3).All(i => Comm(ag, Ksp[i]) == -1)
        && dAg["baseRotation"] == 3 && dAg["baseBoost"] == 3 && gens.Where(g => g.A != 10 && g.B != 10).All(g => Inv(ag, g.X)) && dAg.Values.Sum() == 42;
    var asg = gt.Mul(G[5]); var dAs = InvDims(asg);
    bool asOk = SymT(asg) == -1 && asg.ParityType() == 1 && Sq(asg) == -1 && Enumerable.Range(1, 3).All(i => Comm(asg, Ksp[i]) == -1) && dAs["baseBoost"] == 3;
    full["sPlusUnderDiagonalLorentz"] = new JsonObject(lorP.Select(p => new KeyValuePair<string, JsonNode?>($"({p.Key.Item1},{p.Key.Item2})", p.Value)));
    Check("R6-soldered-reading-mass-type-singlets", ctrl && lorOk && cons && symSoldLorentz == 0 && asymSoldLorentz == 8 && agOk && asOk,
        $"soldered reading with the FULL diagonal Lorentz algebra (no observer field needed for this statement), by formal sl2 x sl2 characters with the Cartan charges read off Sym^2 = (3,3) + (1,1) [controls: the 10 decomposes as (3,3)+(1,1), the 16 as (4,2)+(2,4)]: complexified S+ = {string.Join(" + ", lorP.Keys.Select(k => $"({k.Item1},{k.Item2})"))}, eight irreducibles, each once, all symplectic; S- identical; restriction to the diagonal so(3) reproduces R5. Hence {symSoldLorentz} symmetric and {asymSoldLorentz} ANTISYMMETRIC Lorentz-invariant bilinears on a single real handedness. Explicit member: C Gamma(g), g the trace direction (invariant because the metric itself is an invariant vector of the fibre Sym^2): antisymmetric, handedness-preserving, square -1, invariant under all 6 base generators and the 36 fibre generators fixing g ({dAg.Values.Sum()} in all), and it ANTICOMMUTES with every K^i, so with the positive form w^2 = |k|^2 + mu^2: a gap-type term [proved from the computed relations]. A second, u-dependent one: e6 e5 (e5 the traceless singlet of P_u), also gap type. On the soldered branch a single real handedness is NOT protected against a mass-type bilinear, with or without the observer field. [characters computed; embedding charges derived by hand; explicit members computed]");
    summary["massTypeSingletsSolderedDiagonalLorentz"] = asymSoldLorentz;
    summary["antisymmetricSingletsSolderedDiagonalSo3"] = asymSoldSo3;
    summary["symmetricSingletsSolderedDiagonalSo3"] = symSoldSo3;
}

// =====================================================================================================
// C. Controls
// =====================================================================================================
{
    // compact control: the identity form is invariant under exactly the 42 compact generators of spin(7,7)
    int compactInv = 0, nonCompactInv = 0;
    for (int a = 0; a < 14; a++)
        for (int b = a + 1; b < 14; b++)
        {
            bool inv = Inv(M.Id, G[a].Mul(G[b]));
            if (M.Eta[a] == M.Eta[b]) compactInv += inv ? 1 : 0; else nonCompactInv += inv ? 1 : 0;
        }
    // all-positive subalgebra Cl(7,0) generated by e0..e6: its spin algebra is compact and preserves the identity with no dressing
    bool cl7 = Enumerable.Range(0, 7).All(a => Enumerable.Range(0, 7).Where(b => b > a).All(b => Inv(M.Id, G[a].Mul(G[b]))));
    Check("C1-compact-control", compactInv == 42 && nonCompactInv == 0 && cl7,
        "the identity form is invariant under exactly the 42 generators of the maximal compact spin(7)+spin(7) of spin(7,7) and under none of the 49 non-compact ones; for the compact algebra spin(7) of the seven square-(+1) generators alone the positive form is invariant with no dressing at all. The need for a dressing is exactly the non-compactness. [computed]");

    // wrong splitting: one N_u gamma replaced by a P_u gamma
    var badP = M.Monomial(new[] { 0, 1, 2, 3, 4, 10 });       // P' = e0..e4, f3
    var badN = M.Monomial(new[] { 7, 8, 9, 5 });              // N' = f0, f1, f2, e5
    var h1 = M.Prod(M.C, gt, badP);
    var h2 = F660[TT].Mul(badN);
    bool bad = h1.Cmp(M.Id) == 0 && h2.Cmp(M.Id) == 0 && SymT(h1) == 1 && SymT(h2) == 1 && h1.ParityType() == 1 && TrPar(h1, 1) == 0 && TrPar(h2, 1) == 0 && h1.Trace() == 0 && h2.Trace() == 0;
    Check("C2-positivity-lost-with-a-wrong-splitting", bad,
        "with one gamma of N_u exchanged for one of P_u (N' = f0, f1, f2, e5; P' = e0..e4, f3) the same two recipes, C gamma_t Pi_P' and (C Gamma_t J) Pi_N', give symmetric involutions of trace 0: inertia (64,64) on the full spinor and (32,32) on S+. Positivity needs the 4-plane to be exactly a maximal negative subspace. [computed]");

    // base sector control: the four-dimensional first-order operator alone
    bool base4 = Ksp[0].Cmp(M.Id) == 1 && Enumerable.Range(1, 3).All(i => Ksp[i].Cmp(gens.First(g => g.Cat == "baseBoost" && g.B == BaseIdx[i]).X) != 0);
    Check("C3-base-sector-control", base4,
        "base-sector control: K^t = identity and K^i equals (up to sign) the base boost generator e6 f_i, the standard real form of the four-dimensional first-order operator with positive density and unit speed (K2). [computed]");
}

// =====================================================================================================
// verdict, ledger, output
// =====================================================================================================
var handMade = new[]
{
    "I1 the observer field u itself (unit time-like vector; not in the draft)",
    "I2 the soldered branch: fibre = Sym^2 T*X, internal algebra = image of the Lorentz algebra",
    "I3 lambda > 1/4 (signature (6,4)); the splitting at s = 0 does not otherwise depend on lambda",
    "I4 the member s = 0 of the one-parameter family of so(3)-invariant splittings (equivalently the use of the trace reflection)",
    "I5 the relative weight b of the two Pi_N sectors in the positive form on real S+ (set to 0; fixed only by demanding the spatial reflection)",
    "I6 invariance under the full compact so(6)+so(4) of theta demanded of the form, although the soldered residual algebra is only the diagonal so(3) (cone of dimension 40 otherwise)",
    "I7 one handedness (phase660) and real versus complex field",
    "I8 the kinetic operator K^a = H+ gamma_t^-1 gamma^a (gamma_t along u)",
    "I9 treatment of fibre derivatives (dropped along P_u for real fields; factor i and free relative coefficients for complex fields)",
    "I10 one-form index dressing: g_E on the base or not, G(., theta .) on the fibre, relative sign of base and fibre blocks",
    "I11 the Rarita-Schwinger-type base operator as the 'simplest' one-form operator; no operator for the mixed sector",
    "I12 naming and orientation conventions (L/R, 16/16bar, 4/4bar, the Fock model)",
};
var open = new[]
{
    "interactions and the back-reaction of the fermions on u",
    "the gauge structure of the one-form spinor (which symmetry removes the 64 wrong-sign and 64 null base-index components, and the fibre-index sector)",
    "the tension between the gauge-map handedness (equal) and the action cross-coupling handedness (opposite), and whether dressed cross terms change the phase660 assignment table",
    "fourth-order terms recorded and not analysed in phase658",
    "the fourteen-dimensional index densities of phase660 (meaning in this signature unresolved)",
    "derivatives along P_u for real fields (none exists at first order)",
    "whether anything selects s and b dynamically",
};
int passedCount = checks.Count(c => c.Passed);
bool allOk = passedCount == checks.Count;
string terminal = allOk
    ? "observer-induced-positive-spinor-form-audit-complete-positive-form-exists-up-to-a-family-zero-form-base-propagation-healthy-unit-speed-fibre-and-one-form-sectors-incomplete-soldered-single-handedness-unprotected"
    : "observer-induced-positive-spinor-form-audit-complete-with-failed-checks-review-required";
var verdict = new JsonObject
{
    ["i_canonicalPositiveForm"] = "yes up to a family: the splitting is fixed by (g, u, lambda) only up to ONE real parameter s (two so(3)-singlets); given the splitting, the positive form on real S+ is fixed up to scale and ONE relative weight b. Natural member s = 0, b = 0. If only the soldered residual so(3) is demanded the cone has dimension 40.",
    ["ii_zeroFormPropagation"] = "healthy on the base for real S+, complex S+ and the full spinor: K^t = 1, K^i symmetric, squared speeds exactly 1. Fibre: symmetric along N_u (4), no real first-order term along P_u (6).",
    ["iii_oneForm"] = "algebraic time form positive only with BOTH spinor and index dressed ((896,0)); spinor-only dressing gives (448,448). The simplest Rarita-Schwinger-type base operator is indefinite before gauge reduction (128/64/64 null of 256), gauge kernel 64, unit speed. Gauge structure and the mixed sector open; handedness tension unresolved.",
    ["iv_symmetryBroken"] = "the 24 non-compact internal generators; on the soldered branch therefore the local boosts (spontaneously: covariant when u transforms too). Residual: so(3)+so(6)+so(4) for the form (abstract reading, plus base boosts for the free base operator), the diagonal so(3) on the soldered branch.",
    ["v_versusPhase640"] = "different: the dressing is the image of u under the equivariant embedding SO(1,3)/SO(3) -> SO(6,4)/(SO(6)xSO(4)), 3 components instead of 24 free ones; the singlet ambiguity adds one constant parameter s (one more scalar component if promoted to a field), and the form adds one constant b.",
    ["vi_handMadeInputs"] = handMade.Length,
    ["vii_open"] = new JsonArray(open.Select(o => (JsonNode)o).ToArray()),
    ["indexWithPositiveNorm"] = "abstract reading: yes, the phase660 net index per real field counts positive-norm states and is unchanged; no mass-type singlet with base Lorentz kept (0). Soldered reading: S+ and S- are indistinguishable to the residual compact algebra, and 8 Lorentz-invariant antisymmetric bilinears exist on a single real handedness (56 under the diagonal so(3)), at least one of gap type: not protected.",
};
foreach (var o in new[] { full, summary })
{
    o["phaseId"] = "phase661-observer-induced-positive-spinor-form-audit";
    o["terminalStatus"] = terminal;
    o["checksPassed"] = passedCount;
    o["checksTotal"] = checks.Count;
    o["promotedPhysicalMassClaimCount"] = 0;
    o["claimBoundary"] = "OUR construction (observer field added to the soldered branch, one handedness); exact algebra and representation theory only; no measured value, no physical unit, no comparison with observation, no prediction";
    o["verdict"] = verdict.DeepClone();
    o["handMadeInputs"] = new JsonArray(handMade.Select(c => (JsonNode)c).ToArray());
    o["handMadeInputCount"] = handMade.Length;
    var ca = new JsonArray();
    foreach (var (id, p, d) in checks) ca.Add(new JsonObject { ["checkId"] = id, ["passed"] = p, ["detail"] = d });
    o["checks"] = ca;
}
string? dir = AppContext.BaseDirectory;
while (dir != null && !File.Exists(Path.Combine(dir, "Phase661ObserverInducedPositiveSpinorFormAudit.csproj"))) dir = Path.GetDirectoryName(dir);
string outDir = Path.Combine(dir ?? Directory.GetCurrentDirectory(), "output");
Directory.CreateDirectory(outDir);
var opt = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "observer_induced_positive_spinor_form_audit.json"), full.ToJsonString(opt) + "\n");
File.WriteAllText(Path.Combine(outDir, "observer_induced_positive_spinor_form_audit_summary.json"), summary.ToJsonString(opt) + "\n");
Console.WriteLine($"terminalStatus: {terminal}");
Console.WriteLine($"checks: {passedCount}/{checks.Count}");
Console.WriteLine($"elapsed: {sw.Elapsed.TotalSeconds:F1} s");
return 0;
