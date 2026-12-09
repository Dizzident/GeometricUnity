using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using Phase633;

// Phase633: Draft Standard Model Group Intersection Audit.
//
// Exact Lie-algebra (and torus-level group) audit of the April 2021 draft's
// claim (section 4.1 / eq 4.6, eq 4.8-4.9, section 11.4) that the maximal
// compact reduction Spin(6) x Spin(4) of Spin(6,4), intersected with a unitary
// reduction U(3,2) (a compatible complex structure J on R^{6,4}), gives the
// Standard Model group "up to a reductive factor of U(1)".
//
// All verdict arithmetic is exact: rationals for 10x10 matrices, Gaussian
// integers for the 32x32 Clifford/spinor representation.  No floating point.
// This is representation theory of the draft's own statement.  It makes no
// claim about any measured quantity.

var sw = Stopwatch.StartNew();
const string OutputDir = "studies/phase633_draft_standard_model_group_intersection_audit_001/output";
Directory.CreateDirectory(OutputDir);

var checks = new List<Check>();
void AddCheck(string id, bool passed, string detail) => checks.Add(new Check(id, passed, detail));

const int N = 10;
int[] eta64 = { 1, 1, 1, 1, 1, 1, -1, -1, -1, -1 };
int[] eta10 = { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };
Fr[,] E(int i, int j) => Mx.E(N, i, j);
Fr[,] EtaM(int[] eta) => Mx.Diag(eta);

// ---------------------------------------------------------------------------
// Section 1. so(6,4), its maximal compact so(6)+so(4), Pati-Salam labels.
// ---------------------------------------------------------------------------
List<Fr[,]> SoBasis(int[] eta)
{
    var xs = new List<Fr[,]>();
    for (int i = 0; i < N; i++)
        for (int j = i + 1; j < N; j++)
        {
            var x = Mx.Zero(N);
            x[i, j] = eta[i];
            x[j, i] = -(Fr)eta[j];
            xs.Add(x);
        }
    return xs;
}
bool Preserves(Fr[,] x, int[] eta) => Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(x), EtaM(eta)), Mx.Mul(EtaM(eta), x)));
bool IsBlockDiagonal(Fr[,] x)
{
    for (int i = 0; i < 6; i++) for (int j = 6; j < N; j++) if (!x[i, j].IsZero || !x[j, i].IsZero) return false;
    return true;
}
Fr[] OffBlock(Fr[,] x)
{
    var v = new List<Fr>();
    for (int i = 0; i < 6; i++) for (int j = 6; j < N; j++) { v.Add(x[i, j]); v.Add(x[j, i]); }
    return v.ToArray();
}
Fr[] OnBlock(Fr[,] x)
{
    var v = new List<Fr>();
    for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) if ((i < 6) == (j < 6)) v.Add(x[i, j]);
    return v.ToArray();
}
Fr[] OutsideLower4(Fr[,] x)
{
    var v = new List<Fr>();
    for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) if (i < 6 || j < 6) v.Add(x[i, j]);
    return v.ToArray();
}
Fr[] OutsideUpper6(Fr[,] x)
{
    var v = new List<Fr>();
    for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) if (i >= 6 || j >= 6) v.Add(x[i, j]);
    return v.ToArray();
}

var so64 = SoBasis(eta64);
var so10 = SoBasis(eta10);
var kBasis = so64.Where(IsBlockDiagonal).ToList();          // so(6)+so(4): identical matrices in both real forms
var pBasis64 = so64.Where(x => !IsBlockDiagonal(x)).ToList();
var so6 = kBasis.Where(x => OutsideUpper6(x).All(v => v.IsZero)).ToList();
var so4 = kBasis.Where(x => OutsideLower4(x).All(v => v.IsZero)).ToList();

bool so64Ok = so64.Count == 45 && Mx.Rank(so64) == 45 && so64.All(x => Preserves(x, eta64));
bool closure = true;
for (int a = 0; a < so64.Count && closure; a++)
    for (int b = a + 1; b < so64.Count; b++)
        if (!Preserves(Mx.Comm(so64[a], so64[b]), eta64)) { closure = false; break; }
AddCheck("so64-explicit-basis", so64Ok && closure,
    $"45 explicit generators of so(6,4) for eta=diag(+^6,-^4); rank {Mx.Rank(so64)}; all preserve eta: {so64Ok}; commutators preserve eta: {closure}");

// Cartan involution theta(X) = eta X eta; trace form sign splits compact / noncompact.
bool thetaSplit = kBasis.All(x => Mx.Eq(Mx.Mul(EtaM(eta64), Mx.Mul(x, EtaM(eta64))), x))
    && pBasis64.All(x => Mx.Eq(Mx.Mul(EtaM(eta64), Mx.Mul(x, EtaM(eta64))), Mx.Scale(-Fr.One, x)));
bool traceFormSigns = kBasis.All(x => Mx.Tr(Mx.Mul(x, x)).Sign < 0) && pBasis64.All(x => Mx.Tr(Mx.Mul(x, x)).Sign > 0);
bool traceOrthogonal = true;
for (int a = 0; a < so64.Count && traceOrthogonal; a++)
    for (int b = a + 1; b < so64.Count; b++)
        if (!Mx.Tr(Mx.Mul(so64[a], so64[b])).IsZero) { traceOrthogonal = false; break; }
AddCheck("maximal-compact-so6-plus-so4",
    kBasis.Count == 21 && pBasis64.Count == 24 && so6.Count == 15 && so4.Count == 6 && thetaSplit && traceFormSigns && traceOrthogonal,
    $"k = +1 eigenspace of theta: dim {kBasis.Count} = so(6) {so6.Count} + so(4) {so4.Count}; p dim {pBasis64.Count}; trace form negative on k, positive on p, basis orthogonal: {traceFormSigns && traceOrthogonal}");

// Phase467 conventions for su(3)_c, su(2)_L, su(2)_R (copied, not linked: they are local functions there).
Fr[,] Sum(params (int c, Fr[,] m)[] t) => Mx.Lin(t.Select(z => ((Fr)z.c, z.m)).ToArray());
List<Fr[,]> ColorSu3()
{
    var xs = new List<Fr[,]>();
    foreach (var (p, q) in new[] { (0, 1), (0, 2), (1, 2) })
    {
        xs.Add(Sum((1, E(2 * p, 2 * q)), (1, E(2 * p + 1, 2 * q + 1))));
        xs.Add(Sum((-1, E(2 * p, 2 * q + 1)), (1, E(2 * p + 1, 2 * q))));
    }
    xs.Add(Sum((1, E(0, 1)), (-1, E(2, 3))));
    xs.Add(Sum((1, E(0, 1)), (1, E(2, 3)), (-2, E(4, 5))));
    return xs;
}
var color = ColorSu3();
var weakL = new List<Fr[,]> { Sum((1, E(6, 7)), (1, E(8, 9))), Sum((1, E(6, 8)), (-1, E(7, 9))), Sum((1, E(6, 9)), (1, E(7, 8))) };
var weakR = new List<Fr[,]> { Sum((1, E(6, 7)), (-1, E(8, 9))), Sum((1, E(6, 8)), (1, E(7, 9))), Sum((1, E(6, 9)), (-1, E(7, 8))) };
var j6Std = Sum((1, E(0, 1)), (1, E(2, 3)), (1, E(4, 5)));

bool su2Relations = Mx.SameSpan(weakL.Concat(weakR).ToList(), so4)
    && weakL.All(l => weakR.All(r => Mx.IsZero(Mx.Comm(l, r))))
    && Mx.Rank(Mx.Derived(weakL)) == 3 && Mx.SameSpan(Mx.Derived(weakL), weakL)
    && Mx.Rank(Mx.Derived(weakR)) == 3 && Mx.SameSpan(Mx.Derived(weakR), weakR);
AddCheck("so4-equals-su2L-plus-su2R", su2Relations,
    "so(4) block = span(weakLeft) + span(weakRight) (phase467 conventions), the two ideals commute and each is perfect of dimension 3");

// Spinor representations (Clifford algebra).  rho4 = 4 rho.
var spin64 = new Spinor(eta64);
var spin10 = new Spinor(eta10);
bool CliffordOk(Spinor s)
{
    int n = s.Eta.Length;
    for (int i = 0; i < n; i++)
        for (int j = i; j < n; j++)
        {
            var anti = Gm.Add(Gm.Mul(s.Gamma[i], s.Gamma[j]), Gm.Mul(s.Gamma[j], s.Gamma[i]));
            var expect = i == j ? Gm.Scale(new Gi(2 * s.Eta[i], 0), Gm.Id(s.Dim)) : Gm.Zero(s.Dim);
            if (!Gm.Eq(anti, expect)) return false;
        }
    return true;
}
bool SpinorHom(Spinor s, List<Fr[,]> basis)
{
    var rho = basis.Select(s.Rho4).ToArray();
    // [rho(X), gamma_k] = sum_i gamma_i X_ik  (times 4)
    for (int b = 0; b < basis.Count; b++)
        for (int k = 0; k < s.Eta.Length; k++)
        {
            var lhs = Gm.Comm(rho[b], s.Gamma[k]);
            var rhs = Gm.Zero(s.Dim);
            for (int i = 0; i < s.Eta.Length; i++)
                if (!basis[b][i, k].IsZero) rhs = Gm.Add(rhs, Gm.Scale(new Gi(4 * (long)basis[b][i, k].N, 0), s.Gamma[i]));
            if (!Gm.Eq(lhs, rhs)) return false;
        }
    // [4rho X, 4rho Y] = 4 * 4rho([X,Y])
    for (int a = 0; a < basis.Count; a++)
        for (int b = a + 1; b < basis.Count; b++)
            if (!Gm.Eq(Gm.Comm(rho[a], rho[b]), Gm.Scale(new Gi(4, 0), s.Rho4(Mx.Comm(basis[a], basis[b]))))) return false;
    return true;
}
bool cl64 = CliffordOk(spin64), cl10 = CliffordOk(spin10);
bool hom64 = SpinorHom(spin64, so64), hom10 = SpinorHom(spin10, so10);
AddCheck("clifford-and-spinor-representation", cl64 && cl10 && hom64 && hom10,
    $"Cl(6,4) and Cl(10) relations exact on 32 dims: {cl64}/{cl10}; rho(X)=(1/4)(X eta)_ij gamma_i gamma_j is a Lie homomorphism covering the vector action on all 45 generators: {hom64}/{hom10}");

// so(6) = su(4): the Cl(6) half-spinor is 4-dimensional and rho(so(6)) fills all of su(4).
bool so6IsSu4;
{
    var s6 = new Spinor(new[] { 1, 1, 1, 1, 1, 1 });
    var plus = Enumerable.Range(0, s6.Dim).Where(b => s6.Chirality(b) > 0).ToArray();
    var rows = new List<Fr[]>();
    bool antiHermitianTraceless = true, blockPreserved = true;
    for (int i = 0; i < 6; i++)
        for (int j = i + 1; j < 6; j++)
        {
            var x = Mx.E(6, i, j);
            var r = s6.Rho4(x);
            for (int a = 0; a < s6.Dim; a++) for (int b = 0; b < s6.Dim; b++)
                if (s6.Chirality(a) != s6.Chirality(b) && !r[a, b].IsZero) blockPreserved = false;
            var v = new List<Fr>();
            Gi tr = Gi.Zero;
            foreach (int a in plus)
            {
                tr += r[a, a];
                foreach (int b in plus)
                {
                    v.Add((Fr)(int)r[a, b].Re); v.Add((Fr)(int)r[a, b].Im);
                    if (r[a, b].Re != -r[b, a].Re || r[a, b].Im != r[b, a].Im) antiHermitianTraceless = false;
                }
            }
            if (!tr.IsZero) antiHermitianTraceless = false;
            rows.Add(v.ToArray());
        }
    int rank = Mx.Rank(rows);
    so6IsSu4 = plus.Length == 4 && rank == 15 && antiHermitianTraceless && blockPreserved;
    AddCheck("so6-is-su4-on-half-spinor", so6IsSu4,
        $"Cl(6) half-spinor dimension {plus.Length}; the 15 so(6) generators act by traceless anti-Hermitian 4x4 matrices of real rank {rank} = dim su(4)");
}

// The 16 of the (6,4) form: charges are read from diagonal Cartan generators.
int[] states16 = Enumerable.Range(0, 32).Where(b => spin64.Chirality(b) > 0).ToArray();
int[] states16bar = Enumerable.Range(0, 32).Where(b => spin64.Chirality(b) < 0).ToArray();

// charge of the state = eigenvalue of -i rho(G) = Im(diag(4 rho))/4, returned as an exact rational.
Fr[] Charges(Spinor s, Fr[,] g)
{
    var r = s.Rho4(g);
    if (!Gm.IsDiagonal(r)) throw new InvalidOperationException("generator is not diagonal in the weight basis");
    var q = new Fr[s.Dim];
    for (int b = 0; b < s.Dim; b++)
    {
        if (r[b, b].Re != 0) throw new InvalidOperationException("non anti-Hermitian diagonal");
        q[b] = Fr.Of(r[b, b].Im, 4);
    }
    return q;
}
// Quadratic Casimir (unnormalized, sign fixed positive) = -sum_a rho4(X_a)^2 / tr-norm, diagonal in the weight basis.
Fr[] CasimirDiag(Spinor s, List<Fr[,]> orthBasis)
{
    var acc = new Fr[s.Dim];
    for (int b = 0; b < s.Dim; b++) acc[b] = Fr.Zero;
    bool diag = true;
    var total = new Fr[s.Dim, s.Dim];
    var totalIm = new Fr[s.Dim, s.Dim];
    for (int a = 0; a < s.Dim; a++) for (int b = 0; b < s.Dim; b++) { total[a, b] = Fr.Zero; totalIm[a, b] = Fr.Zero; }
    foreach (var x in orthBasis)
    {
        var norm = -Mx.Tr(Mx.Mul(x, x));
        var r = s.Rho4(x);
        var r2 = Gm.Mul(r, r);
        for (int a = 0; a < s.Dim; a++) for (int b = 0; b < s.Dim; b++)
        {
            total[a, b] -= Fr.Of(r2[a, b].Re, 16) / norm;
            totalIm[a, b] -= Fr.Of(r2[a, b].Im, 16) / norm;
        }
    }
    for (int a = 0; a < s.Dim; a++) for (int b = 0; b < s.Dim; b++)
    {
        if (!totalIm[a, b].IsZero) diag = false;
        if (a != b && !total[a, b].IsZero) diag = false;
    }
    if (!diag) throw new InvalidOperationException("Casimir not diagonal");
    for (int b = 0; b < s.Dim; b++) acc[b] = total[b, b];
    return acc;
}
bool colorOrthogonal = true;
for (int a = 0; a < color.Count; a++) for (int b = a + 1; b < color.Count; b++)
    if (!Mx.Tr(Mx.Mul(color[a], color[b])).IsZero) colorOrthogonal = false;
var casColor = CasimirDiag(spin64, color);
var casL = CasimirDiag(spin64, weakL);
var casR = CasimirDiag(spin64, weakR);
var so6Chir = new int[32];
for (int b = 0; b < 32; b++) so6Chir[b] = spin64.TwiceEps(b, 0) * spin64.TwiceEps(b, 1) * spin64.TwiceEps(b, 2);
// 16 = (4,2,1) + (4bar,1,2): each state is a doublet of exactly one su(2), correlated with so(6) chirality.
bool psDecomposition = states16.Count(b => !casL[b].IsZero && casR[b].IsZero) == 8
    && states16.Count(b => casL[b].IsZero && !casR[b].IsZero) == 8
    && states16.Where(b => !casL[b].IsZero).Select(b => so6Chir[b]).Distinct().Count() == 1
    && states16.Where(b => !casR[b].IsZero).Select(b => so6Chir[b]).Distinct().Count() == 1
    && states16.Where(b => !casL[b].IsZero).Select(b => so6Chir[b]).First() != states16.Where(b => !casR[b].IsZero).Select(b => so6Chir[b]).First()
    && states16.Select(b => casL[b]).Where(v => !v.IsZero).Distinct().Count() == 1
    && states16.Select(b => casR[b]).Where(v => !v.IsZero).Distinct().Count() == 1;
AddCheck("pati-salam-16-decomposition", psDecomposition && colorOrthogonal,
    "on the chirality-plus 16 of so(6,4): 8 states are su(2)_L doublets and su(2)_R singlets with one so(6) chirality (4,2,1), 8 are su(2)_R doublets and su(2)_L singlets with the other (4bar,1,2); Casimirs exact");

// ---------------------------------------------------------------------------
// Section 2. Compatible complex structures J and the intersection with k.
// ---------------------------------------------------------------------------
Fr[,] TorusJ(int[] s) => Sum(Enumerable.Range(0, 5).Select(k => (s[k], E(2 * k, 2 * k + 1))).ToArray());
bool IsComplexStructure(Fr[,] j, int[] eta) =>
    Mx.Eq(Mx.Mul(j, j), Mx.Scale(-Fr.One, Mx.Id(N))) && Mx.Eq(Mx.Mul(Mx.T(j), Mx.Mul(EtaM(eta), j)), EtaM(eta));
Fr[] TraceAgainst(Fr[,] j, Fr[,] x) => new[] { Mx.Tr(Mx.Mul(j, x)) };
int[] idx6 = { 0, 1, 2, 3, 4, 5 }, idx4 = { 6, 7, 8, 9 };
Fr[,] Block6(Fr[,] x) { var m = Mx.Zero(N); foreach (int i in idx6) foreach (int j in idx6) m[i, j] = x[i, j]; return m; }
Fr[,] Block4(Fr[,] x) { var m = Mx.Zero(N); foreach (int i in idx4) foreach (int j in idx4) m[i, j] = x[i, j]; return m; }

var torusRows = new List<object>();
var distinctIntersections = new Dictionary<string, List<string>>();
var distinctSu32Intersections = new HashSet<string>();
var classCounts = new Dictionary<string, int>();
bool allTorusOk = true;
var survivorByOrient4 = new Dictionary<int, HashSet<string>>();
var intersectionKeyClasses = new Dictionary<string, string>();
for (int mask = 0; mask < 32; mask++)
{
    var s = Enumerable.Range(0, 5).Select(k => ((mask >> k) & 1) == 0 ? 1 : -1).ToArray();
    var j = TorusJ(s);
    bool compatible = IsComplexStructure(j, eta64) && Preserves(j, eta64) && IsBlockDiagonal(j);
    int o6 = Mx.Pf(j, idx6).Sign, o4 = Mx.Pf(j, idx4).Sign;
    var cent = Mx.Centralizer(so64, new[] { j });
    var centK = Mx.Where(cent, OffBlock);
    var centP = Mx.Where(cent, OnBlock);
    var inter = Mx.Centralizer(kBasis, new[] { j });
    var derived = Mx.Derived(inter);
    var centre = Mx.Centralizer(inter, inter);
    var d6 = Mx.Where(derived, OutsideUpper6);
    var d4 = Mx.Where(derived, OutsideLower4);
    string survivor = Mx.SameSpan(d4, weakL) ? "su2_L" : Mx.SameSpan(d4, weakR) ? "su2_R" : "other";
    var smInter = Mx.Where(inter, x => TraceAgainst(j, x));
    var smCentre = Mx.Centralizer(smInter, smInter);
    var su32 = Mx.Where(cent, x => TraceAgainst(j, x));
    var gen = smCentre.Count == 1 ? Primitive(smCentre[0]) : Mx.Zero(N);
    var coeffs = Enumerable.Range(0, 5).Select(k => gen[2 * k, 2 * k + 1]).ToArray();
    // complex eigenvalues (divided by i) of the generator on C^{3,2} with complex structure J: c_k * s_k
    var complexDiag = Enumerable.Range(0, 5).Select(k => coeffs[k] * (Fr)s[k]).ToArray();
    bool hyperType = complexDiag.Take(3).Distinct().Count() == 1 && complexDiag.Skip(3).Distinct().Count() == 1
        && (complexDiag[0] * (Fr)3 + complexDiag[3] * (Fr)2).IsZero && !complexDiag[0].IsZero;
    bool ok = compatible && cent.Count == 25 && centK.Count == 13 && centP.Count == 12 && inter.Count == 13
        && derived.Count == 11 && centre.Count == 2 && d6.Count == 8 && d4.Count == 3 && survivor != "other"
        && Mx.SameSpan(centre, new[] { Block6(j), Block4(j) }) && smInter.Count == 12 && smCentre.Count == 1
        && su32.Count == 24 && hyperType && Mx.SameSpan(inter, centK);
    allTorusOk &= ok;
    string cls = $"o6={(o6 > 0 ? "+" : "-")},o4={(o4 > 0 ? "+" : "-")}";
    classCounts[cls] = classCounts.GetValueOrDefault(cls) + 1;
    string key = Mx.Key(inter);
    if (!distinctIntersections.ContainsKey(key)) distinctIntersections[key] = new List<string>();
    distinctIntersections[key].Add(string.Join("", s.Select(v => v > 0 ? "+" : "-")));
    distinctSu32Intersections.Add(Mx.Key(smInter));
    if (!survivorByOrient4.ContainsKey(o4)) survivorByOrient4[o4] = new HashSet<string>();
    survivorByOrient4[o4].Add(survivor);
    torusRows.Add(new
    {
        signs = string.Join("", s.Select(v => v > 0 ? "+" : "-")),
        orientation6 = o6,
        orientation4 = o4,
        centralizerDimension = cent.Count,
        centralizerCompactDimension = centK.Count,
        centralizerNoncompactDimension = centP.Count,
        intersectionDimension = inter.Count,
        derivedDimension = derived.Count,
        centreDimension = centre.Count,
        survivingSu2 = survivor,
        specialIntersectionDimension = smInter.Count,
        tracelessGeneratorPlaneCoefficients = coeffs.Select(c => c.ToString()).ToArray(),
        tracelessGeneratorComplexDiagonalOverI = complexDiag.Select(c => c.ToString()).ToArray(),
        passed = ok,
    });
}
AddCheck("split-complex-structures-give-u3-plus-u2", allTorusOk,
    "for all 32 torus representatives J(s)=sum s_k E_{2k,2k+1}: J^2=-1, J preserves eta and the 6+4 split; centralizer in so(6,4) has dim 25 = 13 compact + 12 noncompact (u(3,2)); (so(6)+so(4)) cap u(3,2) has dim 13 with derived algebra 11 = su(3) 8 + su(2) 3 and centre 2 = span(J|R^6, J|R^4)");
AddCheck("two-u1-factors-before-determinant-condition", allTorusOk,
    "the intersection is su(3)+su(2)+u(1)+u(1): centre dimension is exactly 2 for every compatible J; imposing tr(JX)=0 (su(3,2), i.e. a complex volume form on C^{3,2}) cuts it to dim 12 with a 1-dimensional centre");
bool survivorRule = survivorByOrient4.Count == 2 && survivorByOrient4.Values.All(v => v.Count == 1)
    && survivorByOrient4[1].Single() != survivorByOrient4[-1].Single();
string survivorPlus = survivorByOrient4.TryGetValue(1, out var sp) ? string.Join(",", sp) : "?";
string survivorMinus = survivorByOrient4.TryGetValue(-1, out var sm) ? string.Join(",", sm) : "?";
AddCheck("surviving-su2-fixed-by-orientation-of-J-on-R4", survivorRule,
    $"Pfaffian sign of J on R^4 = +1 -> surviving {survivorPlus}; = -1 -> surviving {survivorMinus}; the orientation on R^6 does not matter");
AddCheck("distinct-torus-intersections", distinctIntersections.Count == 8 && distinctSu32Intersections.Count == 16 && classCounts.Count == 4 && classCounts.Values.All(v => v == 8),
    $"32 torus J's fall in 4 orientation classes of 8; they give {distinctIntersections.Count} distinct u(3)+u(2) subalgebras (J and -J and sign flips of the R^4 part share one) and {distinctSu32Intersections.Count} distinct 12-dim special intersections (J up to overall sign)");

// Conjugacy: diagonal sign matrices in SO(6) x SO(4) connect all J(s) of equal (o6,o4);
// r = diag(-1 on e5, -1 on e9) in S(O(6) x O(4)) connects (o6,o4) to (-o6,-o4).
bool diagConjugacy = true;
{
    var reps = new Dictionary<string, Fr[,]>();
    for (int mask = 0; mask < 32; mask++)
    {
        var s = Enumerable.Range(0, 5).Select(k => ((mask >> k) & 1) == 0 ? 1 : -1).ToArray();
        var j = TorusJ(s);
        string cls = $"{Mx.Pf(j, idx6).Sign},{Mx.Pf(j, idx4).Sign}";
        if (!reps.ContainsKey(cls)) { reps[cls] = j; continue; }
        bool found = false;
        for (int dm = 0; dm < 32 && !found; dm++)
        {
            // flip axis 2k+1 for the planes selected by dm; need an even number of flips in each block
            var d = Enumerable.Repeat(1, N).ToArray();
            int flips6 = 0, flips4 = 0;
            for (int k = 0; k < 5; k++) if (((dm >> k) & 1) == 1) { d[2 * k + 1] = -1; if (k < 3) flips6++; else flips4++; }
            if (flips6 % 2 != 0 || flips4 % 2 != 0) continue;
            var g = Mx.Diag(d);
            if (Mx.Eq(Mx.Mul(g, Mx.Mul(j, g)), reps[cls])) found = true;
        }
        diagConjugacy &= found;
    }
    diagConjugacy &= reps.Count == 4;
}
var refl = Enumerable.Repeat(1, N).ToArray(); refl[5] = -1; refl[9] = -1;
var reflM = Mx.Diag(refl);
var jLL = TorusJ(new[] { 1, 1, 1, 1, 1 });
var jReflected = Mx.Mul(reflM, Mx.Mul(jLL, reflM));
bool reflSwaps = Mx.Pf(jReflected, idx6).Sign == -Mx.Pf(jLL, idx6).Sign && Mx.Pf(jReflected, idx4).Sign == -Mx.Pf(jLL, idx4).Sign
    && Mx.SameSpan(weakL.Select(x => Mx.Mul(reflM, Mx.Mul(x, reflM))).ToList(), weakR);
// Spin lift U = gamma_5 gamma_9 (even, so it lies in the even Clifford group and preserves each half-spinor).
bool reflSpin;
{
    var u = Gm.Mul(spin64.Gamma[5], spin64.Gamma[9]);
    bool involution = Gm.Eq(Gm.Mul(u, u), Gm.Id(32));
    bool chiralityPreserved = true;
    for (int a = 0; a < 32; a++) for (int b = 0; b < 32; b++)
        if (!u[a, b].IsZero && spin64.Chirality(a) != spin64.Chirality(b)) chiralityPreserved = false;
    bool covers = so64.All(x => Gm.Eq(Gm.Mul(u, Gm.Mul(spin64.Rho4(x), u)), spin64.Rho4(Mx.Mul(reflM, Mx.Mul(x, reflM)))));
    reflSpin = involution && chiralityPreserved && covers;
}
AddCheck("conjugacy-classes-of-split-J", diagConjugacy && reflSwaps && reflSpin,
    "under SO(6)xSO(4) the split J fall in exactly the 4 Pfaffian-sign classes (explicit diagonal conjugators inside each class; Pfaffian sign is an SO invariant); the element r=diag(e5->-e5,e9->-e9) of S(O(6)xO(4)) in SO(6,4) swaps (o6,o4)->(-o6,-o4) and su(2)_L<->su(2)_R, and its even Clifford lift gamma_5 gamma_9 preserves the 16 and covers r on all 45 generators");

// Non-split J: conjugate a split J by a boost.  Then the two reductions are NOT simultaneous-compatible.
Fr[,] Boost(int a, int b, int num, int den, int hyp)
{
    // cosh = hyp/den, sinh = num/den with hyp^2 - num^2 = den^2; a spacelike, b timelike.
    var g = Mx.Id(N);
    g[a, a] = Fr.Of(hyp, den); g[b, b] = Fr.Of(hyp, den); g[a, b] = Fr.Of(num, den); g[b, a] = Fr.Of(num, den);
    return g;
}
Fr[,] BoostInv(int a, int b, int num, int den, int hyp) => Boost(a, b, -num, den, hyp);
var jStdR = TorusJ(new[] { 1, 1, 1, 1, -1 });
var nonSplitRows = new List<object>();
bool nonSplitOk = true;
int nonSplitMaxDim = 0;
{
    var samples = new (string name, Fr[,] g, Fr[,] gInv, bool expectSplit)[]
    {
        ("boost(e0,e6; cosh 5/4)", Boost(0, 6, 3, 4, 5), BoostInv(0, 6, 3, 4, 5), false),
        ("boost(e0,e6; cosh 5/3)", Boost(0, 6, 4, 3, 5), BoostInv(0, 6, 4, 3, 5), false),
        ("boost(e0,e6; 5/4) * boost(e2,e8; 5/3)", Mx.Mul(Boost(0, 6, 3, 4, 5), Boost(2, 8, 4, 3, 5)), Mx.Mul(BoostInv(2, 8, 4, 3, 5), BoostInv(0, 6, 3, 4, 5)), false),
        ("boost(e0,e6; 5/4) * boost(e3,e9; 13/12) * boost(e4,e7; 5/3)", Mx.Mul(Boost(0, 6, 3, 4, 5), Mx.Mul(Boost(3, 9, 5, 12, 13), Boost(4, 7, 4, 3, 5))), Mx.Mul(BoostInv(4, 7, 4, 3, 5), Mx.Mul(BoostInv(3, 9, 5, 12, 13), BoostInv(0, 6, 3, 4, 5))), false),
        ("control: complex-linear boost(e0,e6)*boost(e1,e7), equal rapidity (lies in U(3,2))", Mx.Mul(Boost(0, 6, 3, 4, 5), Boost(1, 7, 3, 4, 5)), Mx.Mul(BoostInv(1, 7, 3, 4, 5), BoostInv(0, 6, 3, 4, 5)), true),
    };
    foreach (var (name, g, gInv, expectSplit) in samples)
    {
        bool inGroup = Mx.Eq(Mx.Mul(Mx.T(g), Mx.Mul(EtaM(eta64), g)), EtaM(eta64)) && Mx.Eq(Mx.Mul(g, gInv), Mx.Id(N));
        var jp = Mx.Mul(g, Mx.Mul(jStdR, gInv));
        bool compat = IsComplexStructure(jp, eta64) && Preserves(jp, eta64);
        bool split = IsBlockDiagonal(jp);
        var cent = Mx.Centralizer(so64, new[] { jp });
        var inter = Mx.Centralizer(kBasis, new[] { jp });
        var derived = Mx.Derived(inter);
        var centre = Mx.Centralizer(inter, inter);
        bool containsSmAlgebra = derived.Count >= 11;
        bool ok = inGroup && compat && cent.Count == 25 && split == expectSplit && (expectSplit ? inter.Count == 13 : inter.Count < 13);
        nonSplitOk &= ok;
        if (!expectSplit) nonSplitMaxDim = Math.Max(nonSplitMaxDim, inter.Count);
        nonSplitRows.Add(new
        {
            conjugator = name,
            compatibleWithEta = compat,
            commutesWithCartanInvolution = split,
            u32Dimension = cent.Count,
            intersectionWithMaximalCompactDimension = inter.Count,
            derivedDimension = derived.Count,
            centreDimension = centre.Count,
            containsSu3PlusSu2 = containsSmAlgebra,
            passed = ok,
        });
    }
}
AddCheck("non-split-J-shrinks-the-intersection", nonSplitOk,
    $"J'=gJg^-1 for rational boosts g is still an eta-compatible complex structure with a 25-dim u(3,2), but it does not commute with the Cartan involution and (so(6)+so(4)) cap u(3,2)' drops below 13 (largest sample: {nonSplitMaxDim}); a boost inside U(3,2) leaves J fixed (control, dim 13)");

// Freedom count.
int dimAllJ = so64.Count - 25;                 // O(6,4)/U(3,2)
int dimSplitJ = (15 - 9) + (6 - 4);           // O(6)/U(3) x O(4)/U(2)
int dimCartan = so64.Count - kBasis.Count;    // SO(6,4)/K
var u3Dim = Mx.Centralizer(so6, new[] { j6Std }).Count;
var u2Dim = Mx.Centralizer(so4, new[] { Block4(jStdR) }).Count;
AddCheck("freedom-count", dimAllJ == 20 && dimSplitJ == 8 && dimCartan == 24 && u3Dim == 9 && u2Dim == 4,
    $"eta-compatible J form O(6,4)/U(3,2) of dimension 45-25={dimAllJ}; those commuting with a fixed Cartan involution form (O(6)/U(3))x(O(4)/U(2)) of dimension (15-{u3Dim})+(6-{u2Dim})={dimSplitJ} with 4 components; Cartan involutions form SO(6,4)/K of dimension {dimCartan}");

// ---------------------------------------------------------------------------
// Section 3. Charges on the 16 for every reading.
// ---------------------------------------------------------------------------
Fr[,] Primitive(Fr[,] g)
{
    BigInteger lcm = 1, gcd = 0;
    foreach (var v in g) if (!v.IsZero) lcm = lcm / BigInteger.GreatestCommonDivisor(lcm, v.D) * v.D;
    var scaled = Mx.Scale(Fr.Of(lcm, 1), g);
    foreach (var v in scaled) gcd = BigInteger.GreatestCommonDivisor(gcd, BigInteger.Abs(v.N));
    if (gcd.IsZero) return scaled;
    scaled = Mx.Scale(Fr.Of(1, gcd), scaled);
    // sign: first nonzero plane coefficient positive
    for (int k = 0; k < 5; k++)
    {
        var c = scaled[2 * k, 2 * k + 1];
        if (c.IsZero) continue;
        if (c.Sign < 0) scaled = Mx.Scale(-Fr.One, scaled);
        break;
    }
    return scaled;
}

// Standard Model one-family pattern, n = 6Y, left-handed Weyl convention.
var smPattern = new[] { ("3", 2, 1), ("3bar", 1, -4), ("3bar", 1, 2), ("1", 2, -3), ("1", 1, 6), ("1", 1, 0) };
string PatternKey(IEnumerable<(string c, int w, BigInteger n, int states)> ms) =>
    string.Join(";", ms.Select(m => $"{m.c},{m.w},{m.n},{m.states}").OrderBy(x => x, StringComparer.Ordinal));
string smKey = PatternKey(smPattern.Select(p => (p.Item1, p.Item2, (BigInteger)p.Item3, (p.Item1 == "1" ? 1 : 3) * p.Item2)));

ReadingResult Evaluate(string readingId, string jLabel, string u1Label, Fr[,] jFull, Fr[,]? generator, string note)
{
    // colour: su(3) = derived centralizer of J|R^6 = J6std for all spinor-level readings.
    var j4 = Block4(jFull);
    bool j4InR = Mx.Contains(weakR, j4), j4InL = Mx.Contains(weakL, j4);
    string survivor = j4InR ? "su2_L" : j4InL ? "su2_R" : "other";
    var survivorCartan = survivor == "su2_L" ? weakL[0] : weakR[0];
    var mu = Charges(spin64, j6Std);              // eps1+eps2+eps3
    var nu = Charges(spin64, survivorCartan);     // eps4 +/- eps5
    var cas2 = survivor == "su2_L" ? casL : casR;
    var t3L = Charges(spin64, weakL[0]).Select(v => v / (Fr)2).ToArray();
    var t3R = Charges(spin64, weakR[0]).Select(v => v / (Fr)2).ToArray();
    var bl = mu.Select(v => v * Fr.Of(2, 3)).ToArray();

    Fr[]? q = generator is null ? null : Charges(spin64, generator);
    BigInteger[]? n = null;
    if (q is not null)
    {
        BigInteger lcm = 1, gcd = 0;
        foreach (int b in states16) lcm = lcm / BigInteger.GreatestCommonDivisor(lcm, q[b].D) * q[b].D;
        n = q.Select(v => (v * Fr.Of(lcm, 1)).N).ToArray();
        foreach (int b in states16) gcd = BigInteger.GreatestCommonDivisor(gcd, BigInteger.Abs(n[b]));
        if (!gcd.IsZero) n = n.Select(v => v / gcd).ToArray();
    }

    string ColourOf(int b)
    {
        var m = mu[b];
        if (m == Fr.Of(3, 2) || m == Fr.Of(-3, 2)) return "1";
        // central element exp((4 pi/3) J6) has phase 2 mu/3 mod 1; the holomorphic C^3 (vector, mu=+1) has 2/3.
        return (m * Fr.Of(2, 3)).Mod1() == Fr.Of(2, 3) ? "3" : "3bar";
    }
    bool consistent = true;
    List<(string c, int w, BigInteger n, int states)> Multiplets(int[] states)
    {
        var groups = states.GroupBy(b => (c: ColourOf(b), w: nu[b].IsZero ? 1 : 2, n: n is null ? BigInteger.Zero : n[b]));
        var list = new List<(string, int, BigInteger, int)>();
        foreach (var g in groups)
        {
            int unit = (g.Key.c == "1" ? 1 : 3) * g.Key.w;
            if (g.Count() % unit != 0) consistent = false;
            foreach (int b in g)
            {
                if ((g.Key.c == "1") != casColor[b].IsZero) consistent = false;
                if ((g.Key.w == 1) != cas2[b].IsZero) consistent = false;
            }
            list.Add((g.Key.c, g.Key.w, g.Key.n, g.Count()));
        }
        return list.OrderBy(m => m.Item1, StringComparer.Ordinal).ThenBy(m => m.Item2).ThenBy(m => m.Item3).ToList();
    }
    var m16 = Multiplets(states16);
    var m16bar = Multiplets(states16bar);

    string match = "not-applicable";
    if (n is not null)
    {
        match = "no";
        foreach (int signFlip in new[] { 1, -1 })
            foreach (bool conj in new[] { false, true })
            {
                var transformed = m16.Select(m => (conj ? (m.c == "3" ? "3bar" : m.c == "3bar" ? "3" : "1") : m.c, m.w, m.n * signFlip, m.states));
                if (PatternKey(transformed) == smKey && match == "no")
                    match = (signFlip, conj) switch
                    {
                        (1, false) => "yes-exact",
                        (-1, false) => "yes-after-overall-sign",
                        (1, true) => "yes-after-3-3bar-relabel",
                        _ => "yes-after-overall-sign-and-3-3bar-relabel",
                    };
            }
    }

    // anomaly sums on the 16 (left-handed Weyl): all must vanish for a consistent U(1).
    object? anomalies = null;
    bool anomalyFree = false;
    if (n is not null)
    {
        BigInteger grav = 0, cubic = 0, su3 = 0, su2 = 0;
        int doublets = 0;
        foreach (int b in states16)
        {
            grav += n[b]; cubic += n[b] * n[b] * n[b];
            if (ColourOf(b) != "1") su3 += n[b];
            if (!nu[b].IsZero) { su2 += n[b]; doublets++; }
        }
        anomalyFree = grav.IsZero && cubic.IsZero && su3.IsZero && su2.IsZero && (doublets / 2) % 2 == 0;
        anomalies = new { gravitationalSumN = grav.ToString(), cubicSumN3 = cubic.ToString(), su3SquaredSumN = su3.ToString(), su2SquaredSumN = su2.ToString(), su2DoubletCount = doublets / 2, allVanish = anomalyFree };
    }

    object? expression = null;
    if (generator is not null)
    {
        // -i rho(G) = c6 (3/2)(B-L) + (a+b) T3L + (a-b) T3R, for G = c6 J6std + a E67 + b E89; then normalized like n.
        var c6 = generator[0, 1]; var a = generator[6, 7]; var b = generator[8, 9];
        Fr cBl = c6 * Fr.Of(3, 2), cL = a + b, cR = a - b;
        // verify on all 32 states and find the scale to the integer normalization
        Fr? scale = null; bool exprOk = true;
        for (int st = 0; st < 32; st++)
        {
            var val = cBl * bl[st] + cL * t3L[st] + cR * t3R[st];
            if (val != q![st]) exprOk = false;
            if (!val.IsZero && scale is null) scale = Fr.Of(n![st], 1) / val;
        }
        if (!exprOk) consistent = false;
        var sc = scale ?? Fr.One;
        expression = new { normalizedChargeN = $"({cBl * sc})*(B-L) + ({cL * sc})*T3_L + ({cR * sc})*T3_R", coefficientBMinusL = (cBl * sc).ToString(), coefficientT3L = (cL * sc).ToString(), coefficientT3R = (cR * sc).ToString(), verifiedOnAll32States = exprOk };
    }

    return new ReadingResult(readingId, jLabel, u1Label, survivor,
        generator is null ? null : Enumerable.Range(0, 5).Select(k => generator[2 * k, 2 * k + 1].ToString()).ToArray(),
        expression,
        m16.Select(m => new MultipletRow(m.c, m.w, m.n.ToString(), m.states)).ToArray(),
        m16bar.Select(m => new MultipletRow(m.c, m.w, m.n.ToString(), m.states)).ToArray(),
        match, anomalies, anomalyFree, consistent, note);
}

var readings = new List<ReadingResult>();
var jChoices = new (string id, string label, int[] s)[]
{
    ("JR+", "J = J6 + (E67 - E89): J|R^4 in su(2)_R (Pfaffian -), matches the labelling of draft eq 4.8", new[] { 1, 1, 1, 1, -1 }),
    ("JR-", "J = J6 - (E67 - E89): same orientation class, J|R^4 reversed inside su(2)_R", new[] { 1, 1, 1, -1, 1 }),
    ("JL+", "J = J6 + (E67 + E89): J|R^4 in su(2)_L (Pfaffian +)", new[] { 1, 1, 1, 1, 1 }),
    ("JL-", "J = J6 - (E67 + E89): same orientation class, J|R^4 reversed inside su(2)_L", new[] { 1, 1, 1, -1, -1 }),
};
foreach (var (id, label, s) in jChoices)
{
    var j = TorusJ(s);
    var inter = Mx.Centralizer(kBasis, new[] { j });
    var smInter = Mx.Where(inter, x => TraceAgainst(j, x));
    var gSpecial = Primitive(Mx.Centralizer(smInter, smInter).Single());
    readings.Add(Evaluate($"{id}/special-unitary", label, "SU(3,2) privileged: tr_C X = 0 (complex volume form on C^{3,2}); surviving centre of the 12-dim intersection", j, gSpecial,
        "the draft's 'special unitary group SU(3,2) privileged' / 'privileging a complex volume form' reading"));
    readings.Add(Evaluate($"{id}/full-unitary", label, "U(3,2) not privileged: both u(1) factors kept (no single generator selected)", j, null,
        "the draft's 'up to a reductive factor of U(1)' reading: su(3)+su(2)+u(1)+u(1); the hypercharge direction is then a free ray in a 2-plane"));
    readings.Add(Evaluate($"{id}/centre-of-u32-kept", label, "alternative: keep the central generator J of u(3,2) itself and drop the traceless one", j, Primitive(j),
        "control reading: the U(1) that the determinant condition REMOVES; its charges are the non-hypercharge pattern"));
    readings.Add(Evaluate($"{id}/block-u1-R6", label, "alternative: keep only J|R^6 (the u(1) of u(3))", j, Primitive(Block6(j)), "control reading: proportional to B-L"));
    readings.Add(Evaluate($"{id}/block-u1-R4", label, "alternative: keep only J|R^4 (the u(1) of u(2))", j, Primitive(Block4(j)), "control reading: proportional to T3 of the broken su(2)"));
    readings.Add(Evaluate($"{id}/separate-volume-forms", label, "alternative: complex volume forms on C^3 and C^2 separately (SU(3) x SU(2)): no u(1) survives", j, null,
        "if 'a complex volume form' is read blockwise, both u(1) factors are removed and there is no hypercharge at all"));
}
bool specialAllMatch = readings.Where(r => r.ReadingId.EndsWith("/special-unitary")).All(r => r.StandardModelPatternMatch.StartsWith("yes") && r.AnomalySumsVanish && r.InternallyConsistent);
bool controlsDoNotMatch = readings.Where(r => r.ReadingId.Contains("/centre-of-u32-kept") || r.ReadingId.Contains("/block-u1")).All(r => r.StandardModelPatternMatch == "no");
bool allConsistent = readings.All(r => r.InternallyConsistent);
AddCheck("special-unitary-reading-gives-hypercharge-pattern", specialAllMatch,
    "for each of the four split J representatives, the unique u(1) of (so(6)+so(4)) cap su(3,2) has charges on the 16 equal to the one-family pattern n=6Y=(1,-4,2,-3,6,0) up to overall sign and 3<->3bar relabelling: "
    + string.Join("; ", readings.Where(r => r.ReadingId.EndsWith("/special-unitary")).Select(r => $"{r.ReadingId}: {r.StandardModelPatternMatch}, survivor {r.SurvivingSu2}")));
AddCheck("other-u1-readings-do-not-give-hypercharge", controlsDoNotMatch && allConsistent,
    "the centre J of u(3,2), the R^6 block u(1) (B-L) and the R^4 block u(1) (T3 of the broken su(2)) each give a pattern that is NOT the hypercharge pattern; multiplet labels cross-checked against exact Casimirs");

// Express the JR+ special-unitary generator: must be 3(B-L) -/+ 6 T3R = 6 ((B-L)/2 -/+ T3R).
var readingRPlus = readings.Single(r => r.ReadingId == "JR+/special-unitary");
var readingRMinus = readings.Single(r => r.ReadingId == "JR-/special-unitary");

// Ray scan in the u(1)+u(1) plane (full-unitary reading): which rays a*J6 + b*J4 give the pattern?
var rayRows = new List<object>();
var matchingRays = new Dictionary<string, List<string>>();
foreach (var (id, j4) in new[] { ("R", weakR[0]), ("L", weakL[0]) })
{
    matchingRays[id] = new List<string>();
    int scanned = 0;
    for (int a = 0; a <= 12; a++)
        for (int b = -12; b <= 12; b++)
        {
            if (a == 0 && b <= 0) continue;
            if (BigInteger.GreatestCommonDivisor(a, Math.Abs(b)) != 1) continue;
            scanned++;
            var g = Mx.Lin(((Fr)a, j6Std), ((Fr)b, j4));
            var jRef = id == "R" ? jStdR : jLL;
            var res = Evaluate($"scan-{id}-{a}-{b}", "", "", jRef, g, "");
            if (res.StandardModelPatternMatch.StartsWith("yes")) matchingRays[id].Add($"({a},{b})");
        }
    rayRows.Add(new { brokenSu2 = id == "R" ? "su2_R" : "su2_L", generatorFamily = $"a*J6 + b*J4_{id}", coprimeRaysScanned = scanned, bound = 12, matchingRays = matchingRays[id].ToArray() });
}
bool rayScanOk = matchingRays["R"].SequenceEqual(new[] { "(2,-3)", "(2,3)" }) && matchingRays["L"].SequenceEqual(new[] { "(2,-3)", "(2,3)" });
AddCheck("hypercharge-is-two-isolated-rays-in-the-u1-plane", rayScanOk,
    $"scanning all coprime rays a*J6+b*J4 with |a|,|b|<=12 in the 2-dim centre: the pattern occurs only at (a,b)=(2,+-3) [R: {string.Join(" ", matchingRays["R"])}; L: {string.Join(" ", matchingRays["L"])}]; these are exactly the two traceless directions for J=J6+-J4, exchanged by the Weyl reflection of the broken su(2)");

// Weyl reflection of the broken su(2)_R: an element of SO(4) mapping J4R -> -J4R, fixing u(3)+u(2) as a set.
bool weylOk;
{
    var d = Enumerable.Repeat(1, N).ToArray(); d[7] = -1; d[9] = -1;   // e7,e9 -> -e7,-e9 : det +1 on R^4
    var w = Mx.Diag(d);
    var jr = weakR[0];
    var moved = Mx.Mul(w, Mx.Mul(jr, w));
    var inter = Mx.Centralizer(kBasis, new[] { jStdR });
    weylOk = Mx.Eq(moved, Mx.Scale(-Fr.One, jr)) && Mx.SameSpan(inter.Select(x => Mx.Mul(w, Mx.Mul(x, w))).ToList(), inter)
        && weakL.All(x => Mx.Contains(weakL, Mx.Mul(w, Mx.Mul(x, w))));
}
AddCheck("two-rays-are-conjugate", weylOk,
    "diag(e7->-e7,e9->-e9) in SO(4) maps J4_R to -J4_R, preserves su(2)_L and preserves the u(3)+u(2) intersection as a set: the two hypercharge rays 2*J6+-3*J4_R are conjugate inside the maximal compact subgroup");

// Draft eq 4.8: (h, g, alpha) -> (diag(alpha h, alpha^-3) in SU(4), g in SU(2)_L, diag(alpha^3, alpha^-3) in SU(2)_R).
bool eq48Ok; string eq48Detail;
{
    // generator of alpha on SU(4): diag(1,1,1,-3); on SU(2)_R: diag(3,-3).
    var mu = Charges(spin64, j6Std);
    var tR = Charges(spin64, weakR[0]);
    var fourStates = states16.Where(b => !casL[b].IsZero).ToArray();     // (4,2,1)
    var rStates = states16.Where(b => !casR[b].IsZero).ToArray();        // (4bar,1,2)
    // on the 4: -2 mu or +2 mu has spectrum {1,1,1,-3} (each twice because of the L doublet)
    var spec4 = fourStates.Select(b => mu[b] * (Fr)(-2)).OrderBy(v => v.N * 1000 / v.D).Select(v => v.ToString()).ToArray();
    int sign4 = spec4.Count(v => v == "1") == 6 && spec4.Count(v => v == "-3") == 2 ? -2
        : fourStates.Count(b => mu[b] * (Fr)2 == (Fr)1) == 6 && fourStates.Count(b => mu[b] * (Fr)2 == (Fr)(-3)) == 2 ? 2 : 0;
    // on the R doublet: 3 * tR has spectrum {3,-3}
    bool rSpec = rStates.Select(b => tR[b] * (Fr)3).Distinct().OrderBy(v => v.N).Select(v => v.ToString()).SequenceEqual(new[] { "-3", "3" });
    var g48 = Mx.Lin(((Fr)sign4, j6Std), ((Fr)3, weakR[0]));
    var res = sign4 == 0 ? null : Evaluate("draft-eq-4.8", "eq 4.8 exponents", "eq 4.8 U(1)", jStdR, g48, "");
    bool inSpecial = sign4 != 0 && (Mx.Tr(Mx.Mul(TorusJ(new[] { 1, 1, 1, 1, -1 }), g48)).IsZero || Mx.Tr(Mx.Mul(TorusJ(new[] { 1, 1, 1, -1, 1 }), g48)).IsZero);
    eq48Ok = sign4 != 0 && rSpec && res is not null && res.StandardModelPatternMatch.StartsWith("yes") && res.SurvivingSu2 == "su2_L" && inSpecial;
    eq48Detail = $"eq 4.8 exponents diag(1,1,1,-3) on the 4 and diag(3,-3) on the su(2)_R doublet correspond to the generator {sign4}*J6 + 3*(E67-E89); it is traceless for one of J6+-J4_R, leaves su(2)_L unbroken and gives pattern match '{res?.StandardModelPatternMatch}'";
}
AddCheck("draft-eq-4.8-is-the-special-unitary-generator", eq48Ok, eq48Detail);

// ---------------------------------------------------------------------------
// Section 5. Group-level (torus / centre) data, computed from eigenvalues.
// ---------------------------------------------------------------------------
object groupLevel;
{
    var gY = Mx.Lin(((Fr)2, j6Std), ((Fr)3, weakR[0]));   // n = 6Y generator (JR-/special-unitary up to sign)
    var nS = Charges(spin64, gY); var muS = Charges(spin64, j6Std); var nuS = Charges(spin64, weakL[0]);
    // vector representation eigen-data: complexified eigenvalues of commuting torus generators on C^10.
    // plane k has complex coordinates with eigenvalues +-i c_k; take both signs.
    var vec = new List<(Fr n, Fr mu, Fr nu)>();
    for (int k = 0; k < 5; k++)
        foreach (int sgn in new[] { 1, -1 })
            vec.Add(((Fr)sgn * gY[2 * k, 2 * k + 1], (Fr)sgn * j6Std[2 * k, 2 * k + 1], (Fr)sgn * weakL[0][2 * k, 2 * k + 1]));
    // central torus element (a in Z3, b in Z2, x in Q/Z): phase = a*(2 mu/3) + b*(nu/2) + x*n   (mod 1)
    const int Den = 72;
    var k16 = new List<(int a, int b, int k)>(); var k10 = new List<(int a, int b, int k)>(); var k16bar = new List<(int a, int b, int k)>();
    bool minusOneOn16WithTrivial10 = false;
    for (int a = 0; a < 3; a++)
        for (int b = 0; b < 2; b++)
            for (int k = 0; k < Den; k++)
            {
                Fr x = Fr.Of(k, Den);
                Fr Phase(Fr n, Fr mu, Fr nu) => ((Fr)a * mu * Fr.Of(2, 3) + (Fr)b * nu * Fr.Of(1, 2) + x * n).Mod1();
                bool t16 = states16.All(s => Phase(nS[s], muS[s], nuS[s]).IsZero);
                bool t16bar = states16bar.All(s => Phase(nS[s], muS[s], nuS[s]).IsZero);
                bool t10 = vec.All(v => Phase(v.n, v.mu, v.nu).IsZero);
                bool m16 = states16.All(s => Phase(nS[s], muS[s], nuS[s]) == Fr.Of(1, 2));
                if (t16) k16.Add((a, b, k));
                if (t16bar) k16bar.Add((a, b, k));
                if (t10) k10.Add((a, b, k));
                if (t10 && m16) minusOneOn16WithTrivial10 = true;
            }
    bool cyclic6(List<(int a, int b, int k)> ker) => ker.Count == 6 && ker.Any(e => e.a != 0 && e.b != 0 && Fr.Of(e.k, Den).D == 6);
    bool sameKernel = k16.SequenceEqual(k10) && k16.SequenceEqual(k16bar);
    bool gcdOne = states16.Select(s => BigInteger.Abs(nS[s].N)).Aggregate(BigInteger.Zero, BigInteger.GreatestCommonDivisor).IsOne && states16.All(s => nS[s].D.IsOne);
    AddCheck("group-level-z6-quotient", cyclic6(k16) && cyclic6(k10) && sameKernel && gcdOne && !minusOneOn16WithTrivial10,
        $"with U(1) parametrized by the primitive integer charge n: the kernel of SU(3)xSU(2)xU(1) on the 10 is cyclic of order {k10.Count}, on the 16 cyclic of order {k16.Count}, and they coincide; so the image in SO(6,4) and its lift in Spin(6,4) are both (SU(3)xSU(2)xU(1))/Z_6 = S(U(3)xU(2)); no element acts trivially on the 10 and as -1 on the 16");

    // Lift of tori: an element exp(sum theta_k E_{2k,2k+1}) with theta_k = 2 pi m_k is the identity on the vector
    // and acts on every spinor weight as exp(i pi sum(+-m_k)) = (-1)^{sum m_k}.
    bool specialLifts = true, fullDoesNotLift = false;
    int[] sR = { 1, 1, 1, -1, 1 };  // complex structure for which gY is traceless: sum s_k c_k = 2*3 - 3 - 3 = 0
    bool tracelessCheck = Enumerable.Range(0, 5).Sum(k => sR[k] * (int)gY[2 * k, 2 * k + 1].N) == 0;
    for (int code = 0; code < 3125; code++)
    {
        var m = new int[5]; int c = code;
        for (int k = 0; k < 5; k++) { m[k] = c % 5 - 2; c /= 5; }
        int parity = ((m.Sum() % 2) + 2) % 2;
        bool inSpecialTorus = Enumerable.Range(0, 5).Sum(k => sR[k] * m[k]) == 0;   // complex determinant = 1 along the loop
        if (inSpecialTorus && parity != 0) specialLifts = false;
        if (parity != 0) fullDoesNotLift = true;
    }
    AddCheck("spin-lift-of-the-intersection", specialLifts && fullDoesNotLift && tracelessCheck,
        "closed torus loops (winding numbers m_k per plane) act on spinors as (-1)^(sum m_k): every loop in the torus of S(U(3)xU(2)) (sum s_k m_k = 0) has even total winding, so S(U(3)xU(2)) lifts isomorphically to Spin(6,4) and its full preimage is S(U(3)xU(2)) x Z_2; loops of U(3)xU(2) with odd winding exist, so its preimage is a connected double cover (the draft's 'U(3,2) subset Spin(6,4)' holds only for the double cover, or in SO(6,4))");

    // Draft eq 4.8 map kernel into SU(4)xSU(2)_LxSU(2)_R and on the 16.
    int kerProduct = 0, kerOn16 = 0;
    for (int a = 0; a < 3; a++)
        for (int b = 0; b < 2; b++)
            for (int k = 0; k < Den; k++)
            {
                Fr al = Fr.Of(k, Den), om = Fr.Of(a, 3), gs = Fr.Of(b, 2);
                // entries (phases as fractions of a turn)
                Fr e4a = (al + om).Mod1(), e4b = ((Fr)(-3) * al).Mod1(), eR1 = ((Fr)3 * al).Mod1(), eR2 = ((Fr)(-3) * al).Mod1();
                if (e4a.IsZero && e4b.IsZero && gs.IsZero && eR1.IsZero && eR2.IsZero) kerProduct++;
                // (4,2,1): 4-entry phase + g ; (4bar,1,2): -(4-entry) + R-entry
                bool trivial = new[] { e4a + gs, e4b + gs, -e4a + eR1, -e4a + eR2, -e4b + eR1, -e4b + eR2 }.All(p => p.Mod1().IsZero);
                if (trivial) kerOn16++;
            }
    AddCheck("draft-eq-4.8-kernel", kerProduct == 3 && kerOn16 == 6,
        $"the eq 4.8 homomorphism SU(3)xSU(2)xU(1) -> SU(4)xSU(2)_LxSU(2)_R restricted to central elements has kernel of order {kerProduct} (Z_3) into the product and of order {kerOn16} (Z_6) on the 16 = (4,2,1)+(4bar,1,2)");

    groupLevel = new
    {
        level = "torus-and-centre data computed exactly; identification of the full groups from this data uses the standard facts that a discrete normal subgroup is central and that U(3,2) is connected with maximal compact U(3)xU(2) (recalled, not recomputed)",
        intersectionInSO64 = new { fullUnitary = "U(3) x U(2)  (connected; Lie algebra su(3)+su(2)+u(1)+u(1))", specialUnitary = "S(U(3) x U(2)) = (SU(3) x SU(2) x U(1))/Z_6" },
        intersectionInSpin64 = new { fullUnitary = "connected double cover of U(3) x U(2) (contains -1)", specialUnitary = "S(U(3) x U(2)) x Z_2 (identity component = (SU(3) x SU(2) x U(1))/Z_6, acting faithfully on the 16)" },
        kernelOrderOn10 = k10.Count,
        kernelOrderOn16 = k16.Count,
        kernelGenerator = k16.Where(e => e.a != 0 && e.b != 0 && Fr.Of(e.k, Den).D == 6).Select(e => new { su3CentreExponent = e.a, su2CentreExponent = e.b, u1Angle = Fr.Of(e.k, Den).ToString() }).ToArray(),
        draftEq48KernelIntoProduct = kerProduct,
        draftEq48KernelOn16 = kerOn16,
    };
}

// ---------------------------------------------------------------------------
// Section 6. Controls: the compact textbook statement through the same code path.
// ---------------------------------------------------------------------------
object compactControl;
{
    var j = TorusJ(new[] { 1, 1, 1, 1, -1 });
    var kCompact = so10.Where(IsBlockDiagonal).ToList();
    var u5 = Mx.Centralizer(so10, new[] { j });
    var su5 = Mx.Where(u5, x => TraceAgainst(j, x));
    var inter = Mx.Centralizer(kCompact, new[] { j });
    var smInter = Mx.Where(inter, x => TraceAgainst(j, x));
    var smCentre = Mx.Centralizer(smInter, smInter);
    var g = Primitive(smCentre.Single());
    var derived = Mx.Derived(inter);
    var interNc = Mx.Centralizer(kBasis, new[] { j });
    var smNc = Mx.Where(interNc, x => TraceAgainst(j, x));
    var u32 = Mx.Centralizer(so64, new[] { j });
    bool kSame = Mx.SameSpan(kCompact, kBasis);
    bool sameIntersection = Mx.SameSpan(inter, interNc) && Mx.SameSpan(smInter, smNc);
    bool u5DiffersFromU32 = !Mx.SameSpan(u5, u32) && Mx.Rank(u5.Concat(u32)) == 25 + 12;
    bool compactSimple = su5.Count == 24 && Mx.Derived(su5).Count == 24 && Mx.Centralizer(su5, su5).Count == 0;
    int[] sJ = { 1, 1, 1, 1, -1 };
    var complexDiag = Enumerable.Range(0, 5).Select(k => g[2 * k, 2 * k + 1] * (Fr)sJ[k]).Select(v => v.ToString()).ToArray();
    // charges on the 16 of so(10) via the compact Clifford algebra
    var q10 = Charges(spin10, g);
    var qNc = Charges(spin64, g);
    bool sameCharges = Enumerable.Range(0, 32).All(b => q10[b] == qNc[b]);
    var res = Evaluate("compact-control", "so(10) control", "su(5) cap Pati-Salam", j, g, "");
    // phase467 statement reproduced: commutant of su(3)+su(2)_L is 4-dimensional = u(1)_{B-L} + su(2)_R in both real forms.
    var emb = color.Concat(weakL).ToList();
    int comm10 = Mx.Centralizer(so10, emb).Count, comm64 = Mx.Centralizer(so64, emb).Count;
    bool commutantOk = comm10 == 4 && comm64 == 4 && Mx.SameSpan(Mx.Centralizer(so64, emb), weakR.Append(j6Std).ToList());
    bool colorIsDerived = Mx.SameSpan(Mx.Where(derived, OutsideUpper6), color);
    bool ok = u5.Count == 25 && su5.Count == 24 && inter.Count == 13 && smInter.Count == 12 && smCentre.Count == 1 && derived.Count == 11
        && kSame && sameIntersection && u5DiffersFromU32 && compactSimple && sameCharges
        && complexDiag.SequenceEqual(new[] { "2", "2", "2", "-3", "-3" }) && res.StandardModelPatternMatch.StartsWith("yes") && res.AnomalySumsVanish && commutantOk && colorIsDerived;
    AddCheck("compact-so10-textbook-control", ok,
        $"same code path in so(10): centralizer of J is u(5) (dim {u5.Count}), su(5) dim {su5.Count} perfect and centreless; (su(5)+u(1)) cap (so(6)+so(4)) dim {inter.Count}; su(5) cap (so(6)+so(4)) dim {smInter.Count} = su(3)+su(2)+u(1) with u(1) generator i*diag({string.Join(",", complexDiag)}) on C^5; pattern match '{res.StandardModelPatternMatch}'");
    AddCheck("noncompact-intersection-equals-compact-intersection", kSame && sameIntersection && u5DiffersFromU32 && sameCharges,
        "so(6)+so(4) is the same set of matrices in so(10) and so(6,4); u(5) and u(3,2) differ (they share exactly the 13-dim compact part) but their intersections with so(6)+so(4), with and without the trace condition, are identical matrix sets with identical charges on the 16: the (6,4) statement is the textbook compact statement");
    AddCheck("phase467-commutant-reproduced", commutantOk && colorIsDerived,
        $"commutant of su(3)_c+su(2)_L (phase467 generators) is 4-dimensional in so(10) ({comm10}) and so(6,4) ({comm64}) and equals u(1)_(B-L)+su(2)_R; the colour algebra found here as the derived part of the intersection on R^6 equals the phase467 colour span");
    var y = readings.Single(r => r.ReadingId == "JR+/special-unitary");
    AddCheck("one-family-anomaly-sum-rules", y.AnomalySumsVanish && res.AnomalySumsVanish && readings.Where(r => r.GeneratorPlaneCoefficients is not null).All(r => r.AnomalySumsVanish),
        "for the hypercharge generator on the 16: sum n = 0, sum n^3 = 0, SU(3)^2-U(1) = 0, SU(2)^2-U(1) = 0, even number of doublets. NOTE: the same sums vanish for EVERY u(1) reading tested (any u(1) inside so(10) is anomaly-free on the 16), so this is a consistency control, not evidence that selects hypercharge");
    compactControl = new
    {
        u5Dimension = u5.Count,
        su5Dimension = su5.Count,
        intersectionDimension = inter.Count,
        specialIntersectionDimension = smInter.Count,
        hyperchargeGeneratorComplexDiagonalOverI = complexDiag,
        identicalToNoncompactIntersection = sameIntersection,
        patternMatch = res.StandardModelPatternMatch,
        multiplets16 = res.Multiplets16,
        anomalies = res.Anomalies,
        commutantOfSu3PlusSu2LDimensionCompact = comm10,
        commutantOfSu3PlusSu2LDimensionNoncompact = comm64,
    };
}

// ---------------------------------------------------------------------------
// Section 4 auxiliary. Is J supplied by the natural structure on the fibre of metrics?
// N = Sym^2(R^{1,3}) with the induced so(1,3) action h -> -(X^T h + h X).
// ---------------------------------------------------------------------------
object fibreAudit;
{
    int[] g4 = { 1, -1, -1, -1 };
    var symBasis = new List<Fr[,]>();
    for (int i = 0; i < 4; i++) for (int j = i; j < 4; j++)
    {
        var h = Mx.Zero(4); h[i, j] = Fr.One; h[j, i] = Fr.One; symBasis.Add(h);
    }
    Fr[] Coords(Fr[,] h) { var v = new List<Fr>(); for (int i = 0; i < 4; i++) for (int j = i; j < 4; j++) v.Add(h[i, j]); return v.ToArray(); }
    Fr[,] Induced(Fr[,] x)
    {
        var m = Mx.Zero(10);
        for (int b = 0; b < 10; b++)
        {
            var img = Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(Mx.T(x), symBasis[b]), Mx.Mul(symBasis[b], x)));
            var c = Coords(img);
            for (int a = 0; a < 10; a++) m[a, b] = c[a];
        }
        return m;
    }
    var lor = new List<Fr[,]>();
    for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++)
    {
        var x = Mx.Zero(4); x[i, j] = g4[i]; x[j, i] = -(Fr)g4[j]; lor.Add(x);
    }
    var rot = lor.Where(x => x[0, 1].IsZero && x[0, 2].IsZero && x[0, 3].IsZero && x[1, 0].IsZero && x[2, 0].IsZero && x[3, 0].IsZero).ToList();
    var lorInd = lor.Select(Induced).ToList();
    var rotInd = rot.Select(Induced).ToList();
    bool homOk = true;
    for (int a = 0; a < lor.Count; a++) for (int b = a + 1; b < lor.Count; b++)
        if (!Mx.Eq(Mx.Comm(lorInd[a], lorInd[b]), Induced(Mx.Comm(lor[a], lor[b])))) homOk = false;
    // Frobenius-type form G(h,h') = tr(g^-1 h g^-1 h') - c tr(g^-1 h) tr(g^-1 h'), with c = 1/2 (trace direction negative).
    var gInv = Mx.Diag(g4);
    Fr Form(Fr[,] h1, Fr[,] h2, Fr c) => Mx.Tr(Mx.Mul(gInv, Mx.Mul(h1, Mx.Mul(gInv, h2)))) - c * Mx.Tr(Mx.Mul(gInv, h1)) * Mx.Tr(Mx.Mul(gInv, h2));
    Fr[,] Gram(Fr c) { var m = Mx.Zero(10); for (int a = 0; a < 10; a++) for (int b = 0; b < 10; b++) m[a, b] = Form(symBasis[a], symBasis[b], c); return m; }
    var gram = Gram(Fr.Of(1, 2));
    var inertia = Mx.Inertia(gram);
    var inertiaPlain = Mx.Inertia(Gram(Fr.Zero));
    bool invariantForm = lorInd.All(x => Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(x), gram), Mx.Mul(gram, x))));
    var all = new List<Fr[,]>();
    for (int a = 0; a < 10; a++) for (int b = 0; b < 10; b++) all.Add(Mx.Unit(10, a, b));
    var commLor = Mx.Centralizer(all, lorInd);
    var commRot = Mx.Centralizer(all, rotInd);
    // trace projector P1: h -> (tr(g^-1 h)/4) g
    var p1 = Mx.Zero(10);
    var gMat = Mx.Diag(g4);
    for (int b = 0; b < 10; b++)
    {
        var img = Mx.Scale(Mx.Tr(Mx.Mul(gInv, symBasis[b])) / (Fr)4, gMat);
        var c = Coords(img);
        for (int a = 0; a < 10; a++) p1[a, b] = c[a];
    }
    bool commLorIsSpan = commLor.Count == 2 && Mx.SameSpan(commLor, new[] { Mx.Id(10), p1 }) && Mx.Eq(Mx.Mul(p1, p1), p1);
    // (a + b P1)^2 = a^2 + (2ab + b^2) P1 = -1 needs a^2 = -1: impossible over the reals.
    // so(3): Casimir C = sum L_i^2; a commuting J preserves every Casimir eigenspace; an odd-dimensional one forbids J^2=-1.
    var cas = Mx.Zero(10);
    foreach (var l in rotInd) cas = Mx.Add(cas, Mx.Mul(l, l));
    var eigenDims = new Dictionary<int, int>();
    foreach (int spin in new[] { 0, 1, 2, 3 })
    {
        var shifted = Mx.Add(cas, Mx.Scale((Fr)(spin * (spin + 1)), Mx.Id(10)));
        eigenDims[spin] = 10 - Mx.Rank(new[] { shifted }.SelectMany(m => Enumerable.Range(0, 10).Select(r => Enumerable.Range(0, 10).Select(c => m[r, c]).ToArray())));
    }
    bool casimirSplit = eigenDims[0] == 2 && eigenDims[1] == 3 && eigenDims[2] == 5 && eigenDims[3] == 0;
    bool ok = homOk && inertia == (6, 4, 0) && inertiaPlain == (7, 3, 0) && invariantForm && commLorIsSpan && commRot.Count == 6 && casimirSplit;
    AddCheck("no-invariant-complex-structure-on-the-fibre-of-metrics", ok,
        $"on N=Sym^2(R^(1,3)) with the trace-reversed Frobenius form (inertia {inertia.pos},{inertia.neg}; plain Frobenius form {inertiaPlain.pos},{inertiaPlain.neg}), invariant under the induced so(1,3): the commutant of so(1,3) is span(1, trace projector) (dim {commLor.Count}), which contains no J with J^2=-1; even after reducing to so(3) (commutant dim {commRot.Count}) the Casimir eigenspaces have dims spin0:{eigenDims[0]}, spin1:{eigenDims[1]}, spin2:{eigenDims[2]} and the odd ones forbid an invariant J");
    fibreAudit = new
    {
        fibre = "Sym^2(R^{1,3}) with induced tangent-frame action",
        formInertiaTraceReversed = new[] { inertia.pos, inertia.neg, inertia.zero },
        formInertiaPlainFrobenius = new[] { inertiaPlain.pos, inertiaPlain.neg, inertiaPlain.zero },
        lorentzCommutantDimension = commLor.Count,
        rotationCommutantDimension = commRot.Count,
        rotationCasimirEigenspaceDimensions = new { spin0 = eigenDims[0], spin1 = eigenDims[1], spin2 = eigenDims[2] },
        invariantComplexStructureExists = false,
        scope = "applies if the normal bundle is the bundle associated to the tangent frames via Sym^2, as in the draft's construction of the fibre of metrics; it does not exclude a non-invariant J supplied as additional data",
    };
}

// ---------------------------------------------------------------------------
// Verdict.
// ---------------------------------------------------------------------------
bool allPassed = checks.All(c => c.Passed);
string terminalStatus = allPassed
    ? "draft-intersection-claim-reproduced-as-textbook-fact-conditional-on-chosen-compatible-complex-structure-and-determinant-condition"
    : "audit-internal-check-failed-review-required";

var perReadingTable = readings.Select(r => new
{
    readingId = r.ReadingId,
    complexStructure = r.ComplexStructure,
    u1Reading = r.U1Reading,
    survivingSu2 = r.SurvivingSu2,
    intersectionLieAlgebra = r.ReadingId.EndsWith("/full-unitary") ? "su(3)+su(2)+u(1)+u(1) (dim 13)"
        : r.ReadingId.EndsWith("/separate-volume-forms") ? "su(3)+su(2) (dim 11)" : "su(3)+su(2)+u(1) (dim 12)",
    generatorPlaneCoefficients = r.GeneratorPlaneCoefficients,
    generatorInBMinusLAndT3 = r.Expression,
    multiplets16 = r.Multiplets16,
    multiplets16bar = r.Multiplets16bar,
    standardModelPatternMatch = r.StandardModelPatternMatch,
    anomalies = r.Anomalies,
    note = r.Note,
}).ToArray();

var derivedVersusChosen = new
{
    derivedGivenTheNormalBundleSignature = new[]
    {
        "so(6,4) and its maximal compact so(6)+so(4) = su(4)+su(2)_L+su(2)_R, unique up to conjugation (the choice of Cartan involution is a 24-dimensional contractible family, all conjugate)",
        "GIVEN a complex structure J commuting with the Cartan involution: the intersection u(3)+u(2) = su(3)+su(2)+u(1)+u(1)",
        "GIVEN additionally the determinant condition for that same J: a single u(1), whose charges on the 16 are the one-family hypercharge pattern",
    },
    chosenNotDerived = new[]
    {
        "the complex structure J itself: the draft says the dimension 'suggests seeking' one; nothing in the quoted passages constructs it",
        "compatibility of J with the maximal compact reduction (J commuting with the Cartan involution): 8-dimensional subfamily of the 20-dimensional space of eta-compatible J",
        "the determinant (complex volume form) condition: the draft itself says SU(3,2) 'is not privileged' and that the factor 'may be removed or not'",
        "which su(2) is called L: fixed by the orientation of J on R^4, a discrete choice exchanged by an element of S(O(6)xO(4)) that preserves the 16",
    },
    freedom = new
    {
        allCompatibleComplexStructuresDimension = dimAllJ,
        complexStructuresCommutingWithFixedCartanInvolutionDimension = dimSplitJ,
        connectedComponentsOfSplitFamily = 4,
        classesUnderIdentityComponentOfMaximalCompact = 4,
        subalgebraClassesUnderIdentityComponentOfMaximalCompact = 2,
        subalgebraClassesUnderFullMaximalCompactOfSO64 = 1,
        hyperchargeRaysPerIntersection = 2,
        hyperchargeRaysConjugate = true,
        u1PlaneRayFamilyWithoutDeterminantCondition = "continuous (a projective line of rays a*J6+b*J4); the pattern occurs at exactly two points of it",
    },
    comparisonWithCompactTextbookStatement = "identical: so(6)+so(4), the intersection and the hypercharge generator are the same matrices as in u(5) cap (so(6)+so(4)) inside so(10). The real form (6,4) adds only that so(6)+so(4) is THE maximal compact subalgebra (so the first reduction is canonical up to conjugacy), and replaces su(5) by su(3,2). It does not derive J or the determinant condition.",
};

var result = new
{
    phaseId = "phase633-draft-standard-model-group-intersection-audit",
    terminalStatus,
    exactArithmetic = true,
    scope = "representation-theoretic audit of the April 2021 draft's own group-intersection claim; no measured quantity is used or predicted",
    checks = checks.Select(c => new { checkId = c.CheckId, passed = c.Passed, detail = c.Detail }).ToArray(),
    checksPassed = checks.Count(c => c.Passed),
    checksTotal = checks.Count,
    conventions = new
    {
        metric = "eta = diag(+,+,+,+,+,+,-,-,-,-); so(6,4) = { X : X^T eta + eta X = 0 }",
        planes = "torus planes (e0,e1),(e2,e3),(e4,e5) in R^6 and (e6,e7),(e8,e9) in R^4; E_ij has +1 at (i,j), -1 at (j,i)",
        colour = "phase467 colour generators; su(3) = derived centralizer of J6 = E01+E23+E45 in so(6)",
        weak = "phase467: su(2)_L = span(E67+E89, E68-E79, E69+E78), su(2)_R = span(E67-E89, E68+E79, E69-E78)",
        charges = "charge = eigenvalue of -i rho(G) on the Jordan-Wigner weight basis; B-L = (2/3)(-i rho(J6)); T3_L = (1/2)(-i rho(E67+E89)); T3_R = (1/2)(-i rho(E67-E89)); n is the primitive integer multiple",
        sixteen = "the 16 is the chirality-plus half-spinor; the 16bar table is also reported",
        colourLabel = "'3' means the central element exp((4 pi/3) J6) acts with the same phase as on the holomorphic C^3 of the vector",
        patternTarget = "n = 6Y on (3,2),(3bar,1),(3bar,1),(1,2),(1,1),(1,1) = 1,-4,2,-3,6,0; matches are reported up to overall sign and 3<->3bar relabelling (automorphisms of the abstract group)",
    },
    perReadingTable,
    torusComplexStructures = torusRows,
    nonSplitComplexStructures = nonSplitRows,
    u1PlaneRayScan = rayRows,
    derivedVersusChosen,
    groupLevel,
    compactControl,
    fibreOfMetricsAudit = fibreAudit,
    limitations = new[]
    {
        "Lie-algebra statements are exact matrix computations; group-level statements are exact at the level of maximal tori and centres and use standard structure facts for the rest",
        "conjugacy-class counts use explicit conjugating elements for 'conjugate' and the Pfaffian sign for 'not conjugate under SO(6)xSO(4)'; completeness of the list of split J up to conjugacy (every split J is conjugate to a torus representative) is the standard normal form of an orthogonal complex structure, recalled",
        "non-split J are sampled (rational boosts), not classified",
        "the fibre-of-metrics commutant result assumes the normal bundle carries the Sym^2 action of the tangent frames",
        "nothing here addresses dynamics, symmetry breaking, couplings, masses or any measured value",
    },
    promotedPhysicalMassClaimCount = 0,
    elapsedSeconds = Math.Round(sw.Elapsed.TotalSeconds, 2),
};

var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
File.WriteAllText(Path.Combine(OutputDir, "draft_standard_model_group_intersection_audit.json"), JsonSerializer.Serialize(result, options));
var summary = new
{
    phaseId = result.phaseId,
    terminalStatus,
    checksPassed = result.checksPassed,
    checksTotal = result.checksTotal,
    checks = result.checks,
    perReadingSummary = readings.Select(r => new
    {
        readingId = r.ReadingId,
        survivingSu2 = r.SurvivingSu2,
        generatorInBMinusLAndT3 = r.Expression,
        charges16 = r.Multiplets16.Select(m => $"({m.Su3},{m.Su2})_{m.N}").ToArray(),
        standardModelPatternMatch = r.StandardModelPatternMatch,
    }).ToArray(),
    derivedVersusChosen,
    groupLevel,
    promotedPhysicalMassClaimCount = 0,
};
File.WriteAllText(Path.Combine(OutputDir, "draft_standard_model_group_intersection_audit_summary.json"), JsonSerializer.Serialize(summary, options));

foreach (var c in checks.Where(c => !c.Passed)) Console.WriteLine($"FAILED {c.CheckId}: {c.Detail}");
Console.WriteLine($"JR+/special-unitary: {JsonSerializer.Serialize(readingRPlus.Expression)} match={readingRPlus.StandardModelPatternMatch} survivor={readingRPlus.SurvivingSu2}");
Console.WriteLine($"JR-/special-unitary: {JsonSerializer.Serialize(readingRMinus.Expression)} match={readingRMinus.StandardModelPatternMatch}");
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => c.Passed)}/{checks.Count}");
Console.WriteLine("promotedPhysicalMassClaimCount: 0");
return allPassed ? 0 : 1;

record Check(string CheckId, bool Passed, string Detail);
record MultipletRow(string Su3, int Su2, string N, int States);
record ReadingResult(string ReadingId, string ComplexStructure, string U1Reading, string SurvivingSu2,
    string[]? GeneratorPlaneCoefficients, object? Expression, MultipletRow[] Multiplets16, MultipletRow[] Multiplets16bar,
    string StandardModelPatternMatch, object? Anomalies, bool AnomalySumsVanish, bool InternallyConsistent, string Note);
