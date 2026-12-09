using System.Diagnostics;
using System.Text.Json;
using Phase633;
using Phase639;
using Phase642;

// Phase642: internal group frame independence audit.
//
// Exact rational linear algebra supporting a source analysis (STUDY.md) of one question: does the internal
// Spin(6,4) of the normal fibre N act independently of the spacetime tangent frame, or is N soldered to
// Sym^2(T*) so that a frame Lorentz transformation acts on N through the induced representation?
// No measured quantity is used or predicted. promotedPhysicalMassClaimCount = 0.

const string OutputDir = "studies/phase642_internal_group_frame_independence_audit_001/output";
var clock = Stopwatch.StartNew();
var rep = new Report();
var tables = new Dictionary<string, object?>();
string I3((int pos, int neg, int zero) t) => Lx.I3(t);

// Generic images -----------------------------------------------------------------------------------------------
// soldering tensor sigma in N* (x) T* (x) T*, given as Dim symmetric matrices sigma_k; (L,Y) acts by
// (X.sigma)_k = - sum_k' Y[k',k] sigma_k' - (L^T sigma_k + sigma_k L).
Fr[] SolderImage(IReadOnlyList<Fr[,]> sig, Fr[,] l, Fr[,] y)
{
    int d = sig.Count, n = l.GetLength(0);
    var v = new List<Fr>();
    for (int k = 0; k < d; k++)
    {
        var m = Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(Mx.T(l), sig[k]), Mx.Mul(sig[k], l)));
        for (int kp = 0; kp < d; kp++) if (!y[kp, k].IsZero) m = Mx.Sub(m, Mx.Scale(y[kp, k], sig[kp]));
        v.AddRange(Mx.Flat(m));
    }
    return v.ToArray();
}
Fr[] FormImage(Fr[,] form, Fr[,] x) => Mx.Flat(Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(Mx.T(x), form), Mx.Mul(form, x))));
List<(Fr[,] L, Fr[,] Y)> DirectSum(IReadOnlyList<Fr[,]> ls, IReadOnlyList<Fr[,]> ys)
{
    int n = ls[0].GetLength(0), d = ys[0].GetLength(0);
    var r = new List<(Fr[,], Fr[,])>();
    foreach (var l in ls) r.Add((l, Mx.Zero(d)));
    foreach (var y in ys) r.Add((Mx.Zero(n), y));
    return r;
}
List<Fr[,]> GlBasis(int n)
{
    var r = new List<Fr[,]>();
    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r.Add(Mx.Unit(n, i, j));
    return r;
}

// =================================================================================================================
// Controls on small cases (same code paths as the main computation)
// =================================================================================================================
{
    // Sym^2(R^(1,1)): the trace-reversed form is degenerate in two dimensions; use the plain Frobenius form.
    var sDeg = new SymSq(new[] { 1, -1 }, Alg.F(1, 2), requireNonDegenerate: false);
    var s = new SymSq(new[] { 1, -1 }, Fr.Zero);
    var lor = s.LorentzBasis();
    var ind = lor.Select(l => s.Iota(l.L)).ToList();
    var so = s.SoBasis();
    int cent = Mx.Centralizer(so, ind).Count;
    var gens = DirectSum(lor.Select(l => l.L).ToList(), so);
    int stab = Alg.StabDim(gens.Select(g => SolderImage(s.Units, g.L, g.Y)).ToList());
    bool ok = Mx.Inertia(sDeg.Gram).zero == 1 && Mx.Inertia(s.Gram) == (2, 1, 0) && ind.All(x => Alg.InSo(s.Gram, x)) && Mx.Rank(ind) == 1 && so.Count == 3 && cent == 1 && stab == 1;
    rep.Check("control/sym2-of-R11", ok,
        $"Sym^2(R^(1,1)): trace-reversed form inertia {I3(Mx.Inertia(sDeg.Gram))} (degenerate, as expected in two dimensions); Frobenius form {I3(Mx.Inertia(s.Gram))}; induced so(1,1) has dimension {Mx.Rank(ind)} inside so(2,1) (dim {so.Count}); its centraliser there has dimension {cent} (a non-zero element of a rank-one algebra centralises only its own line); soldering stabiliser in so(1,1)+so(2,1): {stab}");
    tables["controlR11"] = new { frobeniusInertia = I3(Mx.Inertia(s.Gram)), inducedDimension = Mx.Rank(ind), centraliserDimension = cent, solderingStabiliser = stab };
}
{
    var s = new SymSq(new[] { 1, 1, 1 }, Alg.F(1, 2));
    var lor = s.LorentzBasis();
    var ind = lor.Select(l => s.Iota(l.L)).ToList();
    var so = s.SoBasis();
    int cent = Mx.Centralizer(so, ind).Count;
    int commutant3 = Mx.Centralizer(GlBasis(6), ind).Count;
    var ad = ind.Select(x => Alg.AdOnSo(s.Gram, so, x)).ToList();
    var cas = Mx.Zero(so.Count);
    foreach (var a in ad) cas = Mx.Add(cas, Mx.Mul(a, a));
    var mult = Enumerable.Range(0, 5).ToDictionary(j => j, j => Alg.Nullity(Mx.Add(cas, Mx.Scale(Alg.F(j * (j + 1)), Mx.Id(so.Count)))));
    var gens = DirectSum(lor.Select(l => l.L).ToList(), so);
    int stab = Alg.StabDim(gens.Select(g => SolderImage(s.Units, g.L, g.Y)).ToList());
    var n = s.TraceVector;
    int lineStab = Alg.StabDim(gens.Select(g => Lx.MulVec(g.Y, n)).ToList());
    // Schur count: Sym^2(R^3) = 1 + 5 with distinct real-type irreducibles -> commutant3 2, all of it symmetric w.r.t. the form -> skew part 0.
    bool ok = Mx.Inertia(s.Gram) == (5, 1, 0) && Mx.Rank(ind) == 3 && so.Count == 15 && cent == 0 && commutant3 == 2
        && mult[0] == 0 && mult[1] == 3 && mult[2] == 5 && mult[3] == 7 && mult[4] == 0 && stab == 3 && lineStab == 13;
    rep.Check("control/sym2-of-R3", ok,
        $"Sym^2(R^3), trace-reversed form inertia {I3(Mx.Inertia(s.Gram))}; induced so(3) dim {Mx.Rank(ind)}; commutant in gl(6): {commutant3} (Schur: 1 + 5, two distinct real-type irreducibles); centraliser in so(5,1): {cent} (the commutant is symmetric for the form, its skew part is zero); so(5,1) under so(3): spin 1: {mult[1]}, spin 2: {mult[2]}, spin 3: {mult[3]} dimensions (15 = 3+5+7), no invariants; soldering stabiliser in so(3)+so(5,1): {stab}; trace-line stabiliser: {lineStab} = so(3)+so(5)");
    tables["controlR3"] = new { inertia = I3(Mx.Inertia(s.Gram)), commutantInGl = commutant3, centraliserInSo = cent, adjointSpin1 = mult[1], adjointSpin2 = mult[2], adjointSpin3 = mult[3], solderingStabiliser = stab, traceLineStabiliser = lineStab };
}

// =================================================================================================================
// 2(a). The induced embedding for T = R^(1,3)
// =================================================================================================================
var S4 = new SymSq(new[] { 1, -1, -1, -1 }, Alg.F(1, 2));
var g4 = S4.G;
var gram = S4.Gram;
var gramInv = S4.GramInv;
var lorentz = S4.LorentzBasis();
var lorL = lorentz.Select(l => l.L).ToList();
var rotIdx = Enumerable.Range(0, 6).Where(i => lorentz[i].Compact).ToList();
var boostIdx = Enumerable.Range(0, 6).Where(i => !lorentz[i].Compact).ToList();
var ind4 = lorL.Select(S4.Iota).ToList();
var soN = S4.SoBasis();
{
    var gl4 = GlBasis(4);
    var preserving = Mx.Where(gl4, l => FormImage(gram, S4.Iota(l)));
    bool isLorentz = Mx.SameSpan(preserving, lorL);
    var confImages = gl4.Select(l => FormImage(gram, S4.Iota(l))).Append(Mx.Flat(gram)).ToList();
    int conformal = confImages.Count - Mx.Rank(confImages);
    var dil = S4.Iota(Mx.Id(4));
    bool dilScales = Mx.Eq(dil, Mx.Scale(Alg.F(-2), Mx.Id(10)));
    bool glInjective = Mx.Rank(gl4.Select(S4.Iota)) == 16;
    rep.Check("induced/form-preserving-subalgebra-of-gl4", S4.Dim == 10 && Mx.Inertia(gram) == (6, 4, 0) && preserving.Count == 6 && isLorentz && conformal == 7 && dilScales && glInjective,
        $"N = Sym^2(T*) with the trace-reversed form has inertia {I3(Mx.Inertia(gram))}. gl(4,R) -> gl(N), iota(L)h = -(L^T h + h L), is injective (rank 16). Elements whose image lies in so(N): dimension {preserving.Count}, equal to so(1,3). Preserving the form up to scale: {conformal} (the dilation acts as -2 on N). At a fixed fibre point no element of gl(4) outside so(1,3) preserves the (6,4) form");
    bool hom = true;
    for (int a = 0; a < 6; a++) for (int b = 0; b < 6; b++) hom &= Mx.Eq(Mx.Comm(ind4[a], ind4[b]), S4.Iota(Mx.Comm(lorL[a], lorL[b])));
    rep.Check("induced/lorentz-embedding", ind4.All(x => Alg.InSo(gram, x)) && hom && Mx.Rank(ind4) == 6 && soN.Count == 45,
        $"iota: so(1,3) -> so(N) = so(6,4) (dim {soN.Count}) is an injective Lie-algebra homomorphism; the image has dimension {Mx.Rank(ind4)}");
    tables["inducedEmbedding"] = new { normalFibreInertia = I3(Mx.Inertia(gram)), formPreservingInGl4 = preserving.Count, conformalInGl4 = conformal, imageDimension = Mx.Rank(ind4) };
}

// observer involution (phase640 conventions): positive 6 = span(s, five spatial traceless), negative 4 = span(g, u.e_i)
var obsVectors = new List<Fr[]>();
{
    var s = Mx.Zero(4); s[0, 0] = Fr.One; s = Mx.Sub(s, Mx.Scale(Alg.F(1, 4), g4));
    obsVectors.Add(S4.FromSym(s));
    foreach (var (a, b) in new[] { (1, 2), (1, 3), (2, 3) }) { var h = Mx.Zero(4); h[a, b] = Fr.One; h[b, a] = Fr.One; obsVectors.Add(S4.FromSym(h)); }
    { var h = Mx.Zero(4); h[1, 1] = Fr.One; h[2, 2] = -Fr.One; obsVectors.Add(S4.FromSym(h)); }
    { var h = Mx.Zero(4); h[1, 1] = Fr.One; h[2, 2] = Fr.One; h[3, 3] = Alg.F(-2); obsVectors.Add(S4.FromSym(h)); }
    obsVectors.Add(S4.FromSym(g4));
    for (int i = 1; i <= 3; i++) { var h = Mx.Zero(4); h[0, i] = Fr.One; h[i, 0] = Fr.One; obsVectors.Add(S4.FromSym(h)); }
}
var bm = Mx.Zero(10);
for (int c = 0; c < 10; c++) for (int r = 0; r < 10; r++) bm[r, c] = obsVectors[c][r];
var sigmaU = Alg.Mul3(bm, Mx.Diag(1, 1, 1, 1, 1, 1, -1, -1, -1, -1), Lx.Inverse(bm));
var mU = Mx.Mul(gram, sigmaU);
var kU = Mx.Where(soN, x => Mx.Flat(Mx.Sub(Alg.Mul3(sigmaU, x, sigmaU), x)));
var pU = Mx.Where(soN, x => Mx.Flat(Mx.Add(Alg.Mul3(sigmaU, x, sigmaU), x)));
{
    bool invol = Mx.Eq(Mx.Mul(sigmaU, sigmaU), Mx.Id(10)) && Mx.Eq(Alg.Mul3(Mx.T(sigmaU), gram, sigmaU), gram) && Mx.Inertia(mU) == (10, 0, 0);
    bool rotInK = rotIdx.All(i => Mx.Eq(Alg.Mul3(sigmaU, ind4[i], sigmaU), ind4[i]));
    bool boostInP = boostIdx.All(i => Mx.Eq(Alg.Mul3(sigmaU, ind4[i], sigmaU), Mx.Scale(-Fr.One, ind4[i])));
    var trSq = ind4.Select(x => Lx.TrMul(x, x)).ToArray();
    bool signs = rotIdx.All(i => trSq[i].Sign < 0) && boostIdx.All(i => trSq[i].Sign > 0);
    rep.Check("induced/compact-and-non-compact-parts", invol && kU.Count == 21 && pU.Count == 24 && rotIdx.Count == 3 && boostIdx.Count == 3 && rotInK && boostInP && signs,
        $"observer Cartan involution sigma_u (M_u = G sigma_u positive, {I3(Mx.Inertia(mU))}); dim k_u = {kU.Count}, dim p_u = {pU.Count}; iota(so(1,3)) = 3 (rotations, in k_u, tr X^2 < 0) + 3 (boosts, in p_u, tr X^2 > 0): tr X^2 = {string.Join(",", trSq.Select(v => v.ToString()))}");

    // control: phase640's decomposition of p_u under so(3)_u
    var adRot = rotIdx.Select(i => Alg.AdOnSo(gram, soN, ind4[i])).ToList();
    var cas = Mx.Zero(45);
    foreach (var a in adRot) cas = Mx.Add(cas, Mx.Mul(a, a));
    var pCoords = pU.Select(x => Alg.SoCoords(gram, x)).ToList();
    var kCoords = kU.Select(x => Alg.SoCoords(gram, x)).ToList();
    var multP = Enumerable.Range(0, 5).ToDictionary(j => j, j => Alg.NullityOn(Mx.Add(cas, Mx.Scale(Alg.F(j * (j + 1)), Mx.Id(45))), pCoords));
    var multK = Enumerable.Range(0, 5).ToDictionary(j => j, j => Alg.NullityOn(Mx.Add(cas, Mx.Scale(Alg.F(j * (j + 1)), Mx.Id(45))), kCoords));
    rep.Check("control/phase640-coset-tangent-decomposition", multP[0] == 1 && multP[1] == 6 && multP[2] == 10 && multP[3] == 7 && multP[4] == 0 && multK.Values.Sum() == 21,
        $"p_u under so(3)_u: spin 0: {multP[0]}, spin 1: {multP[1]}, spin 2: {multP[2]}, spin 3: {multP[3]} dimensions = 1+3+3+5+5+7 (phase640 reproduced through this phase's code); k_u: spin 0: {multK[0]}, spin 1: {multK[1]}, spin 2: {multK[2]}, spin 3: {multK[3]}");
    tables["observerSplit"] = new { dimK = kU.Count, dimP = pU.Count, rotationsInK = rotInK, boostsInP = boostInP, cosetTangentSpin0 = multP[0], cosetTangentSpin1 = multP[1], cosetTangentSpin2 = multP[2], cosetTangentSpin3 = multP[3] };
}

// centraliser and commutantGl
var centInSo = Mx.Centralizer(soN, ind4);
var commutantGl = Mx.Centralizer(GlBasis(10), ind4);
var nTrace = S4.TraceVector;
var tauTrace = S4.TraceCovector;
{
    var traceProjector = Lx.Outer(nTrace, tauTrace);
    bool commutantIsIdAndTrace = commutantGl.Count == 2 && Mx.SameSpan(commutantGl, new[] { Mx.Id(10), traceProjector });
    // (a Id + b n tau)^2 = -1 would need a^2 = -1 on ker tau: impossible over R. Exact check: the minimal relation P^2 = 4 P.
    bool projRelation = Mx.Eq(Mx.Mul(traceProjector, traceProjector), Mx.Scale(Alg.F(4), traceProjector));
    var ad = ind4.Select(x => Alg.AdOnSo(gram, soN, x)).ToList();
    var cas = Mx.Zero(45);
    foreach (int i in rotIdx) cas = Mx.Add(cas, Mx.Mul(ad[i], ad[i]));
    foreach (int i in boostIdx) cas = Mx.Sub(cas, Mx.Mul(ad[i], ad[i]));
    var mult = new[] { 0, 4, 8, 16 }.ToDictionary(c => c, c => Alg.Nullity(Mx.Add(cas, Mx.Scale(Alg.F(c), Mx.Id(45)))));
    rep.Check("induced/centraliser-in-so64-is-zero", centInSo.Count == 0 && commutantIsIdAndTrace && projRelation && mult[0] == 0 && mult[4] == 6 && mult[8] == 9 && mult[16] == 30,
        $"centraliser of iota(so(1,3)) in so(6,4): dimension {centInSo.Count}. Commutant in gl(10): dimension {commutantGl.Count}, spanned by the identity and the trace projector n (x) tau (P^2 = 4P), so it contains no complex structure. so(6,4) under the induced algebra: Casimir -4: {mult[4]}, -8: {mult[8]}, -16: {mult[16]}, 0: {mult[0]} (45 = 6+9+30, no invariant). A 12-dimensional internal algebra commuting with the induced Lorentz action cannot exist: there is no room for even one generator");
    tables["centraliser"] = new { centraliserOfInducedLorentzInSo64 = centInSo.Count, commutantInGl10 = commutantGl.Count, invariantComplexStructureExists = false, adjointCasimirMinus4 = mult[4], adjointCasimirMinus8 = mult[8], adjointCasimirMinus16 = mult[16], standardModelAlgebraDimension = 12, standardModelAlgebraFits = false };
}

// =================================================================================================================
// 2(b), 2(c). Stabilisers in so(1,3) + so(6,4)
// =================================================================================================================
var gens51 = DirectSum(lorL, soN);
int stabSolder, stabSolderInternal, stabForms, stabLine, stabTracePart, stabTracelessPart, stabSolderGl, stabSolderAndFormsGl, stabTeeth;
{
    var images = gens51.Select(g => SolderImage(S4.Units, g.L, g.Y)).ToList();
    stabSolder = Alg.StabDim(images);
    var coeffs = Alg.StabCoeffs(images);
    bool diagonal = coeffs.All(c =>
    {
        var l = Mx.Combo(lorL, c.Take(6).ToArray());
        var y = Mx.Combo(soN, c.Skip(6).ToArray());
        return Mx.Eq(y, S4.Iota(l));
    }) && Mx.Rank(coeffs.Select(c => c.Take(6).ToArray())) == 6;
    stabSolderInternal = Alg.StabDim(gens51.Skip(6).Select(g => SolderImage(S4.Units, g.L, g.Y)).ToList());
    int stabSolderLorentzOnly = Alg.StabDim(gens51.Take(6).Select(g => SolderImage(S4.Units, g.L, g.Y)).ToList());
    rep.Check("stabiliser/soldering-is-diagonal-lorentz-only", stabSolder == 6 && diagonal && stabSolderInternal == 0 && stabSolderLorentzOnly == 0,
        $"stabiliser of the soldering tensor sigma in so(1,3)+so(6,4) (51 generators): dimension {stabSolder}; every element is (L, iota(L)) (the diagonal so(1,3)); purely internal elements (0,Y) fixing sigma: {stabSolderInternal}; purely tangent elements (L,0): {stabSolderLorentzOnly}. If sigma enters the action, no internal gauge symmetry is left");

    var glGens = DirectSum(GlBasis(4), GlBasis(10));
    stabSolderGl = Alg.StabDim(glGens.Select(g => SolderImage(S4.Units, g.L, g.Y)).ToList());
    stabForms = Alg.StabDim(glGens.Select(g => FormImage(g4, g.L).Concat(FormImage(gram, g.Y)).ToArray()).ToList());
    stabSolderAndFormsGl = Alg.StabDim(glGens.Select(g => SolderImage(S4.Units, g.L, g.Y).Concat(FormImage(g4, g.L)).Concat(FormImage(gram, g.Y)).ToArray()).ToList());
    rep.Check("stabiliser/forms-alone-keep-everything", stabForms == 51 && stabSolderGl == 16 && stabSolderAndFormsGl == 6,
        $"in gl(4)+gl(10) (116 generators): stabiliser of the two forms alone: {stabForms} = so(1,3)+so(6,4), 6+45 (the fibre metric used only as a (6,4) form leaves both algebras intact and independent); of sigma alone: {stabSolderGl} (the graph of gl(4)); of sigma and the forms: {stabSolderAndFormsGl}");

    // trace line
    var normN = Lx.Dot(nTrace, Lx.MulVec(gram, nTrace));
    var complement = Mx.NullSpace(new[] { Lx.MulVec(gram, nTrace) }, 10);
    var inComp = Mx.Inertia(Lx.Restrict(gram, complement));
    bool lorentzTrivialOnLine = ind4.All(x => Lx.MulVec(x, nTrace).All(v => v.IsZero));
    stabLine = Alg.StabDim(gens51.Select(g => Lx.MulVec(g.Y, nTrace)).ToList());
    var tracePart = S4.Units.Select((_, k) => Mx.Scale(tauTrace[k] * Alg.F(1, 4), g4)).ToList();
    var tracelessPart = S4.Units.Select((e, k) => Mx.Sub(e, tracePart[k])).ToList();
    stabTracePart = Alg.StabDim(gens51.Select(g => SolderImage(tracePart, g.L, g.Y)).ToList());
    stabTracelessPart = Alg.StabDim(gens51.Select(g => SolderImage(tracelessPart, g.L, g.Y)).ToList());
    rep.Check("stabiliser/trace-line", normN == Alg.F(-4) && inComp == (6, 3, 0) && lorentzTrivialOnLine && stabLine == 42 && stabTracePart == 42 && stabTracelessPart == 6,
        $"trace vector n = g: <n,n> = {normN} (negative), orthogonal complement inertia {I3(inComp)}; the induced Lorentz action is trivial on n. Stabiliser of the line (Lorentz acting trivially on it) in so(1,3)+so(6,4): {stabLine} = so(1,3)+so(6,3), 6+36. Using only the trace part of the soldering gives the same algebra ({stabTracePart}); using only the traceless part already cuts to the diagonal ({stabTracelessPart})");

    // teeth: a soldering precomposed with a non-isometric map
    var d = Mx.Id(10); d[0, 0] = Alg.F(2);
    var bent = Enumerable.Range(0, 10).Select(k => { var m = Mx.Zero(4); for (int kp = 0; kp < 10; kp++) if (!d[kp, k].IsZero) m = Mx.Add(m, Mx.Scale(d[kp, k], S4.Units[kp])); return m; }).ToList();
    stabTeeth = Alg.StabDim(gens51.Select(g => SolderImage(bent, g.L, g.Y)).ToList());
    rep.Check("control/teeth-non-isometric-soldering", stabTeeth < 6,
        $"a soldering precomposed with a non-isometric map (h_00 rescaled by 2) has stabiliser {stabTeeth} < 6 in so(1,3)+so(6,4): the stabiliser routine does return smaller answers when the tensor is less symmetric");
    tables["stabilisers"] = new
    {
        ambientAlgebra = "so(1,3)+so(6,4), dimension 51",
        solderingTensor = stabSolder, solderingTensorInternalPart = stabSolderInternal,
        formsAlone = stabForms, traceLine = stabLine, tracePartOfSoldering = stabTracePart, tracelessPartOfSoldering = stabTracelessPart,
        solderingInGl4PlusGl10 = stabSolderGl, nonIsometricSolderingTeeth = stabTeeth,
        traceVectorNorm = normN.ToString(), traceComplementInertia = I3(inComp),
    };
}

// =================================================================================================================
// Abstract so(6,4): the Standard Model algebra and a distinguished line
// =================================================================================================================
var eta = Mx.Diag(1, 1, 1, 1, 1, 1, -1, -1, -1, -1);
var so64 = new List<Fr[,]>();
for (int i = 0; i < 10; i++) for (int j = i + 1; j < 10; j++) so64.Add(Mx.Mul(eta, Mx.E(10, i, j)));
var kAbs = Mx.Where(so64, x => Mx.Flat(Mx.Comm(x, eta)));
var jAbs = Mx.Lin((Fr.One, Mx.E(10, 0, 1)), (Fr.One, Mx.E(10, 2, 3)), (Fr.One, Mx.E(10, 4, 5)), (Fr.One, Mx.E(10, 6, 7)), (-Fr.One, Mx.E(10, 8, 9)));
var smAbs = Mx.Where(kAbs, x => Mx.Flat(Mx.Comm(x, jAbs)).Append(Lx.TrMul(jAbs, x)).ToArray());
Fr[] UnitVec(int k) { var v = new Fr[10]; for (int i = 0; i < 10; i++) v[i] = i == k ? Fr.One : Fr.Zero; return v; }
{
    bool jOk = Mx.Eq(Mx.Mul(jAbs, jAbs), Mx.Scale(-Fr.One, Mx.Id(10))) && Alg.InSo(eta, jAbs) && Mx.IsZero(Mx.Comm(jAbs, eta));
    var derived = Mx.Derived(smAbs);
    var centre = Mx.Centralizer(smAbs, smAbs);
    int smInvariantVectors = Lx.Invariants(smAbs, 10).Count;
    int kInvariantVectors = Lx.Invariants(kAbs, 10).Count;
    rep.Check("standard-model-algebra/no-invariant-vector", jOk && so64.Count == 45 && kAbs.Count == 21 && smAbs.Count == 12 && derived.Count == 11 && centre.Count == 1 && smInvariantVectors == 0 && kInvariantVectors == 0,
        $"abstract R^(6,4): k = so(6)+so(4) (dim {kAbs.Count}); the algebra {{X in k: [X,J]=0, tr(JX)=0}} has dimension {smAbs.Count}, derived algebra {derived.Count} (8+3), centre {centre.Count} (phase633/639 reproduced). It fixes {smInvariantVectors} vectors of the 10 (k fixes {kInvariantVectors}). An algebra with no invariant vector cannot lie in the stabiliser of any non-null line, whatever the position of the line");

    var nNeg = UnitVec(6);
    var nPos = UnitVec(0);
    var nTilt = Enumerable.Range(0, 10).Select(i => i == 6 ? Alg.F(5, 4) : i == 0 ? Alg.F(3, 4) : Fr.Zero).ToArray();
    (int G, int K, int Sm, string Inertia, int SmDerived) Line(Fr[] n)
    {
        var comp = Mx.NullSpace(new[] { Lx.MulVec(eta, n) }, 10);
        var smStab = Mx.Where(smAbs, x => Lx.MulVec(x, n));
        return (Mx.Where(so64, x => Lx.MulVec(x, n)).Count, Mx.Where(kAbs, x => Lx.MulVec(x, n)).Count, smStab.Count, I3(Mx.Inertia(Lx.Restrict(eta, comp))), smStab.Count < 2 ? 0 : Mx.Derived(smStab).Count);
    }
    var neg = Line(nNeg); var pos = Line(nPos); var tilt = Line(nTilt);
    bool tiltNorm = Lx.Dot(nTilt, Lx.MulVec(eta, nTilt)) == -Fr.One;
    rep.Check("trace-line-reading/what-survives", neg == (36, 18, 9, "(6,3,0)", 8) && pos.G == 36 && pos.K == 16 && pos.Sm == 7 && pos.Inertia == "(5,4,0)" && tiltNorm && tilt.G == 36 && tilt.Sm == 4,
        $"negative line inside the reference negative 4-plane: stabiliser so(6,3) (dim {neg.G}, complement {neg.Inertia}); compact part so(6)+so(3) (dim {neg.K}); intersection with the 12-dim algebra: {neg.Sm} with derived algebra {neg.SmDerived} (su(3) plus one abelian generator: the su(2) factor does not survive). Positive line: so(5,4) (dim {pos.G}, complement {pos.Inertia}), compact part {pos.K}, intersection {pos.Sm}. Negative line tilted out of the reference 4-plane by a rational boost: intersection {tilt.Sm}");
    tables["traceLineReading"] = new
    {
        standardModelAlgebraDimension = smAbs.Count, standardModelInvariantVectors = smInvariantVectors,
        negativeLine = new { stabiliser = "so(6,3)", stabiliserDimension = neg.G, compactPartDimension = neg.K, standardModelIntersection = neg.Sm, standardModelIntersectionDerived = neg.SmDerived },
        positiveLine = new { stabiliser = "so(5,4)", stabiliserDimension = pos.G, compactPartDimension = pos.K, standardModelIntersection = pos.Sm },
        tiltedNegativeLine = new { stabiliserDimension = tilt.G, standardModelIntersection = tilt.Sm },
        cosetWithNegativeLineFixed = "SO(6,3)/S(O(6)xO(3)), dimension 36-18 = 18",
    };
}

// =================================================================================================================
// so(7,7) on T + N: the dichotomy as a centraliser statement; structures of our completion
// =================================================================================================================
var gram14 = Alg.BlockDiag(g4, gram);
var gram14Inv = Lx.Inverse(gram14);
var so77 = new List<Fr[,]>();
for (int i = 0; i < 14; i++) for (int j = i + 1; j < 14; j++) so77.Add(Mx.Mul(gram14Inv, Mx.E(14, i, j)));
var zero4 = Mx.Zero(4); var zero10 = Mx.Zero(10);
var blockInternal = soN.Select(y => Alg.BlockDiag(zero4, y)).ToList();
int centTangentOnly, centDiagonal, stabFrame, stabProjector, stabCosetIndependent, stabCosetTied, stabSolderAndCoset, stabLineAndCoset;
{
    var tangentOnly = lorL.Select(l => Alg.BlockDiag(l, zero10)).ToList();
    var diagonal = lorL.Select((l, i) => Alg.BlockDiag(l, ind4[i])).ToList();
    var cT = Mx.Centralizer(so77, tangentOnly);
    var cD = Mx.Centralizer(so77, diagonal);
    centTangentOnly = cT.Count; centDiagonal = cD.Count;
    rep.Check("dichotomy/centraliser-of-lorentz-in-so77", Mx.Inertia(gram14) == (7, 7, 0) && so77.Count == 91 && centTangentOnly == 45 && Mx.SameSpan(cT, blockInternal) && centDiagonal == 0,
        $"R^(7,7) = T + N, so(7,7) of dimension {so77.Count}. Centraliser of the Lorentz algebra acting on T only: {centTangentOnly}, equal to the internal so(6,4) block. Centraliser of the Lorentz algebra acting diagonally on T + Sym^2(T*): {centDiagonal}. In the soldered reading no generator of so(7,7) is Lorentz-inert: the 45 'internal' generators are Lorentz tensors (6+9+30), not internal symmetries");

    // phase637 frame: theta = dx^a (x) e_a, an element of T*_X (x) R^(7,7); algebra so(1,3)_X + so(7,7)
    var theta = Alg.Rect(14, 4);
    for (int a = 0; a < 4; a++) theta[a, a] = Fr.One;
    Fr[] FrameImage(Fr[,] lx, Fr[,] z)
    {
        var a = Alg.MulR(z, theta); var b = Alg.MulR(theta, lx);
        var m = Alg.Rect(14, 4);
        for (int i = 0; i < 14; i++) for (int j = 0; j < 4; j++) m[i, j] = a[i, j] - b[i, j];
        return Alg.FlatR(m);
    }
    var frameImages = lorL.Select(l => FrameImage(l, Mx.Zero(14))).Concat(so77.Select(z => FrameImage(zero4, z))).ToList();
    stabFrame = Alg.StabDim(frameImages);
    bool allInternalFixFrame = blockInternal.All(z => FrameImage(zero4, z).All(v => v.IsZero));
    bool diagonalTangentFixesFrame = lorL.All(l => FrameImage(l, Alg.BlockDiag(l, zero10)).All(v => v.IsZero));
    bool solderedAlsoFixesFrame = lorL.Select((l, i) => FrameImage(l, Alg.BlockDiag(l, ind4[i]))).All(v => v.All(t => t.IsZero));
    var projT = Mx.Zero(14);
    for (int a = 0; a < 4; a++) projT[a, a] = Fr.One;
    var stabP = Mx.Centralizer(so77, new[] { projT });
    stabProjector = stabP.Count;
    bool projectorStabIsSplit = Mx.SameSpan(stabP, tangentOnly.Concat(blockInternal).ToList());
    rep.Check("completion/phase637-frame-uses-only-the-split", stabFrame == 51 && allInternalFixFrame && diagonalTangentFixesFrame && solderedAlsoFixesFrame && stabProjector == 51 && projectorStabIsSplit,
        $"frame theta = dx^a (x) e_a (tangent components only): stabiliser in so(1,3)_X + so(7,7) (97 generators) has dimension {stabFrame} = diagonal so(1,3) + so(6,4); all 45 internal generators fix it. Tangent projector (equivalently the tangent or normal volume element used in phase637): stabiliser in so(7,7) is {stabProjector} = so(1,3)+so(6,4). No soldering tensor is involved");

    // phase640 coset form M_u
    stabCosetIndependent = Alg.StabDim(gens51.Select(g => FormImage(mU, g.Y)).ToList());
    stabCosetTied = Alg.StabDim(ind4.Select(y => FormImage(mU, y)).ToList());
    stabSolderAndCoset = Alg.StabDim(gens51.Select(g => SolderImage(S4.Units, g.L, g.Y).Concat(FormImage(mU, g.Y)).ToArray()).ToList());
    stabLineAndCoset = Alg.StabDim(gens51.Select(g => Lx.MulVec(g.Y, nTrace).Concat(FormImage(mU, g.Y)).ToArray()).ToList());
    bool allLorentzFixCoset = gens51.Take(6).All(g => FormImage(mU, g.Y).All(v => v.IsZero));
    rep.Check("completion/phase640-coset-field", stabCosetIndependent == 27 && allLorentzFixCoset && stabCosetTied == 3 && stabSolderAndCoset == 3 && stabLineAndCoset == 24,
        $"coset form M_u on N: stabiliser in so(1,3)+so(6,4) when the frame Lorentz algebra does not act on N: {stabCosetIndependent} = so(1,3) + k (6+21), all six Lorentz generators unbroken. With the soldering tensor also present: {stabSolderAndCoset} (= so(3)_u; inside the induced Lorentz algebra alone: {stabCosetTied}): all three boosts broken. With only the trace line present: {stabLineAndCoset} = so(1,3) + so(6)+so(3) (6+18): Lorentz unbroken, compact part reduced");
    tables["dichotomy"] = new { centraliserLorentzOnTangentOnly = centTangentOnly, centraliserDiagonalLorentz = centDiagonal };
}

// =================================================================================================================
// Five-forms: phase641's v0 on an abstract fibre; Lorentz-invariant five-forms in the soldered reading
// =================================================================================================================
int stabV0InG, stabV0InK, invariantFiveForms;
List<int> invariantFiveFormStabs;
{
    var v0 = Ext5.RealPartOfComplexVolume(new[] { (0, 1, 1), (2, 3, 1), (4, 5, 1), (6, 7, 1), (8, 9, -1) });
    int nonzero = v0.Count(v => !v.IsZero);
    var stabG = Mx.Where(so64, x => Ext5.Act(x, v0));
    var stabK = Mx.Where(kAbs, x => Ext5.Act(x, v0));
    stabV0InG = stabG.Count; stabV0InK = stabK.Count;
    bool isSm = Mx.SameSpan(stabK, smAbs);
    bool commutesWithJ = stabG.All(x => Mx.IsZero(Mx.Comm(x, jAbs)));
    rep.Check("completion/phase641-five-form-on-abstract-fibre", nonzero == 16 && stabV0InG == 24 && commutesWithJ && stabV0InK == 12 && isSm,
        $"v0 = Re(Omega_J) on an abstract R^(6,4) ({nonzero} monomials): stabiliser in so(6,4): {stabV0InG} (commutes with J: su(3,2)); in k = so(6)+so(4): {stabV0InK}, equal to the 12-dim algebra. Its definition uses J and the form on the fibre, nothing from T. Together with the frame and the coset form the stabiliser in so(1,3)_X + so(7,7) is so(1,3) + this 12-dim algebra (6+12 = 18)");

    var mats = ind4.Select(Ext5.Matrix).ToList();
    var inv = Lx.Invariants(mats, Ext5.Dim);
    invariantFiveForms = inv.Count;
    invariantFiveFormStabs = new List<int>();
    var candidates = inv.ToList();
    if (inv.Count == 2) candidates.Add(inv[0].Zip(inv[1], (a, b) => a + Alg.F(3) * b).ToArray());
    foreach (var w in candidates) invariantFiveFormStabs.Add(Alg.StabDim(soN.Select(y => Ext5.Act(y, w)).ToList()));
    rep.Check("soldered-reading/lorentz-invariant-five-forms", invariantFiveForms == 2 && invariantFiveFormStabs.All(d => d >= 6),
        $"five-forms on N = Sym^2(T*) invariant under the induced so(1,3): dimension {invariantFiveForms}; stabiliser dimensions in so(6,4) of the two basis elements and of one combination: {string.Join(",", invariantFiveFormStabs)}. None can be of the Re(Omega_J) type: its stabiliser commutes with J, and the commutant of the induced Lorentz algebra contains no complex structure (check induced/centraliser-in-so64-is-zero). In the soldered reading every phase641-type order parameter breaks Lorentz invariance");
    tables["fiveForms"] = new { abstractV0StabiliserInSo64 = stabV0InG, abstractV0StabiliserInCompact = stabV0InK, lorentzInvariantFiveFormsSoldered = invariantFiveForms, theirStabiliserDimensionsInSo64 = invariantFiveFormStabs };
}

// =================================================================================================================
// Geometry of the draft's Y = Met(X) for a flat metric on X (two readings of the horizontal metric)
// =================================================================================================================
int fibreCurvatureSpan, stabSecondFundamentalForm, centConnectionCoefficients, generatedDim, generatedCentraliser, generatedCapBlock;
{
    // fibre GL(4)/O(1,3) at the point h = g: p = { S : gS symmetric } = { g E_k }; curvature operators are ad([S_k,S_l])
    var pBasis = S4.Units.Select(e => Mx.Mul(g4, e)).ToList();
    var brackets = new List<Fr[,]>();
    for (int k = 0; k < 10; k++) for (int l = k + 1; l < 10; l++) brackets.Add(Mx.Comm(pBasis[k], pBasis[l]));
    fibreCurvatureSpan = Mx.Rank(brackets);
    bool inLorentz = brackets.All(b => Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(b), g4), Mx.Mul(g4, b)))) && Mx.SameSpan(Mx.SpanBasis(brackets), lorL);
    bool actsByIota = true;
    foreach (var b in Mx.SpanBasis(brackets))
    {
        var io = S4.Iota(b);
        for (int m = 0; m < 10; m++)
        {
            var lhs = Mx.Mul(g4, Mx.Comm(b, pBasis[m]));
            var rhs = S4.ToSym(Lx.MulVec(io, S4.Unit(m)));
            actsByIota &= Mx.Eq(lhs, rhs);
        }
    }
    rep.Check("draft-geometry/fibre-curvature-is-the-induced-lorentz-algebra", fibreCurvatureSpan == 6 && inLorentz && actsByIota && centInSo.Count == 0,
        $"fibre of Y over X = GL(4)/O(1,3) at the point g: [p,p] (p = g-symmetric matrices) spans so(1,3) (rank {fibreCurvatureSpan}) and acts on p = Sym^2(T*) exactly through iota. The curvature of the invariant fibre metric therefore takes values in iota(so(1,3)) inside so(6,4), whose centraliser there is {centInSo.Count}: no constant so(6,4) rotation commutes with the fibre part of the distinguished connection");

    // Reading A (tautological horizontal metric): G = h_mn dx^m dx^n + <dh,dh>_h, horizontal distribution d/dx at fixed h (flat base).
    // Christoffel symbols of the first kind at the section h = g: Gamma_{mn,l} = -(1/2) d/dh_l (h_mn) = -(1/2) (E_l)_mn.
    // T-N block of the Levi-Civita connection along d/dx^m, as an element X_m of so(7,7): <n_l, X_m e_n> = -(1/2)(E_l)_mn.
    var xs = new List<Fr[,]>();
    for (int m = 0; m < 4; m++)
    {
        var a = Mx.Zero(14);
        for (int l = 0; l < 10; l++) for (int n = 0; n < 4; n++)
        {
            var c = Alg.F(-1, 2) * S4.Units[l][m, n];
            a[4 + l, n] = c; a[n, 4 + l] = -c;
        }
        xs.Add(Mx.Mul(gram14Inv, a));
    }
    bool xsInSo = xs.All(x => Alg.InSo(gram14, x));
    // second fundamental form II^k_mn = -(1/2) G^{kl} (E_l)_mn, tensor in N (x) T* (x) T*
    var second = Enumerable.Range(0, 10).Select(k => { var m = Mx.Zero(4); for (int l = 0; l < 10; l++) if (!gramInv[k, l].IsZero) m = Mx.Add(m, Mx.Scale(Alg.F(-1, 2) * gramInv[k, l], S4.Units[l])); return m; }).ToList();
    bool blockMatches = true;
    for (int m = 0; m < 4; m++) for (int n = 0; n < 4; n++) for (int k = 0; k < 10; k++) blockMatches &= xs[m][4 + k, n] == second[k][m, n];
    Fr[] SecondImage(Fr[,] l, Fr[,] y)
    {
        var v = new List<Fr>();
        for (int k = 0; k < 10; k++)
        {
            var mm = Mx.Scale(-Fr.One, Mx.Add(Mx.Mul(Mx.T(l), second[k]), Mx.Mul(second[k], l)));
            for (int kp = 0; kp < 10; kp++) if (!y[k, kp].IsZero) mm = Mx.Add(mm, Mx.Scale(y[k, kp], second[kp]));
            v.AddRange(Mx.Flat(mm));
        }
        return v.ToArray();
    }
    var secondImages = gens51.Select(g => SecondImage(g.L, g.Y)).ToList();
    stabSecondFundamentalForm = Alg.StabDim(secondImages);
    bool secondDiagonal = Alg.StabCoeffs(secondImages).All(c => Mx.Eq(Mx.Combo(soN, c.Skip(6).ToArray()), S4.Iota(Mx.Combo(lorL, c.Take(6).ToArray()))));
    centConnectionCoefficients = Mx.Centralizer(so77, xs).Count;
    var generated = Alg.Generate(gram14, xs);
    generatedDim = generated.Count;
    generatedCentraliser = Mx.Centralizer(so77, generated).Count;
    var block = lorL.Select(l => Alg.BlockDiag(l, zero10)).Concat(blockInternal).ToList();
    generatedCapBlock = generated.Count + block.Count - Mx.Rank(generated.Concat(block));
    bool containsInternal = blockInternal.All(z => Mx.Contains(generated, z));
    var fieldStrength = new List<Fr[,]>();
    for (int m = 0; m < 4; m++) for (int n = m + 1; n < 4; n++) fieldStrength.Add(Mx.Comm(xs[m], xs[n]));
    int fieldStrengthRank = Mx.Rank(fieldStrength);
    bool fieldStrengthInBlock = fieldStrength.All(f => Mx.Contains(block, f));
    rep.Check("draft-geometry/section-second-fundamental-form-is-the-soldering", xsInSo && blockMatches && stabSecondFundamentalForm == 6 && secondDiagonal && centConnectionCoefficients == 0 && generatedCentraliser == 0,
        $"reading A (horizontal metric at the point h is h itself), flat base: the T-N block of the Levi-Civita connection along the section is II = -(1/2) G^-1 sigma (the inverse soldering). Its stabiliser in so(1,3)+so(6,4) is {stabSecondFundamentalForm} (the diagonal); centraliser in so(7,7) of the four coefficients X_m: {centConnectionCoefficients}; they generate a Lie algebra of dimension {generatedDim} (intersection with the so(1,3)+so(6,4) block: {generatedCapBlock}; contains all of the internal so(6,4): {containsInternal}) with centraliser {generatedCentraliser}. The commutators [X_m,X_n] (the curvature of the pulled-back connection for constant coefficients) have rank {fieldStrengthRank} and lie in the so(1,3)+so(6,4) block: {fieldStrengthInBlock}");
    tables["draftGeometry"] = new
    {
        fibreCurvatureSpan, fibreCurvatureActsThroughInducedRepresentation = actsByIota,
        secondFundamentalFormStabiliser = stabSecondFundamentalForm, connectionCoefficientCentraliserInSo77 = centConnectionCoefficients,
        generatedAlgebraDimension = generatedDim, generatedAlgebraCentraliser = generatedCentraliser, generatedAlgebraIntersectionWithSplitBlock = generatedCapBlock, generatedAlgebraContainsInternalSo64 = containsInternal, pulledBackCurvatureRank = fieldStrengthRank, pulledBackCurvatureInSplitBlock = fieldStrengthInBlock,
        note = "second-fundamental-form statement is proved in STUDY.md from the Koszul formula under reading A; the code verifies only the algebra of the resulting tensor",
    };
    rep.Predict("P11-guess-generated-algebra-is-so77", generatedDim == 91, $"generated algebra dimension {generatedDim}");
}

// =================================================================================================================
// Predictions, verdict, output
// =================================================================================================================
bool Passed(string id) => rep.Checks.Single(c => c.Id == id).Passed;
rep.Predict("P1-P3", Passed("induced/form-preserving-subalgebra-of-gl4") && Passed("induced/compact-and-non-compact-parts") && Passed("induced/centraliser-in-so64-is-zero"), "6 / 7; 3+3; centraliser 0, commutant 2");
rep.Predict("P4-P6", Passed("stabiliser/soldering-is-diagonal-lorentz-only") && Passed("stabiliser/forms-alone-keep-everything") && Passed("stabiliser/trace-line"), $"soldering {stabSolder}, internal part {stabSolderInternal}, forms {stabForms}, trace line {stabLine}");
rep.Predict("P7", Passed("standard-model-algebra/no-invariant-vector") && Passed("trace-line-reading/what-survives"), "no invariant vector; 18 / 9; 16 / 7; tilted 4");
rep.Predict("P8", Passed("dichotomy/centraliser-of-lorentz-in-so77"), $"{centTangentOnly} / {centDiagonal}");
rep.Predict("P9", invariantFiveForms == 2, $"{invariantFiveForms} Lorentz-invariant five-forms in the soldered reading");
rep.Predict("P10", Passed("completion/phase637-frame-uses-only-the-split") && Passed("completion/phase640-coset-field") && Passed("completion/phase641-five-form-on-abstract-fibre"), $"frame {stabFrame}, projector {stabProjector}, coset {stabCosetIndependent}/{stabCosetTied}, five-form {stabV0InG}/{stabV0InK}");
rep.Predict("P11", Passed("draft-geometry/fibre-curvature-is-the-induced-lorentz-algebra") && Passed("draft-geometry/section-second-fundamental-form-is-the-soldering"), $"[p,p] rank {fibreCurvatureSpan}; II stabiliser {stabSecondFundamentalForm}; centraliser {centConnectionCoefficients}");
rep.Predict("P12", Passed("control/sym2-of-R11") && Passed("control/sym2-of-R3") && Passed("control/phase640-coset-tangent-decomposition") && Passed("control/teeth-non-isometric-soldering"), $"controls; teeth stabiliser {stabTeeth}");

tables["dichotomyStatement"] = new
{
    solderingUsed = "symmetry of the pair (frame, fibre) is the diagonal so(1,3) only (dimension 6); internal algebra commuting with Lorentz has dimension 0; no room for a 12-dimensional internal gauge algebra; any coset or five-form order parameter breaks boosts",
    solderingNotUsed = "symmetry is so(1,3) + so(6,4) (dimension 51) with the internal factor Lorentz-inert; the coset form and the five-form are Lorentz scalars; the phase640 mechanism is Lorentz-safe",
    traceLineOnly = "symmetry is so(1,3) + so(6,3) (dimension 42); Lorentz-safe; compact part so(6)+so(3); the 12-dimensional algebra is cut to 9 (su(3) plus one abelian generator)",
};
tables["completionStructures"] = new[]
{
    new { phase = "phase637", structure = "frame theta in degree 1 (tangent components), tangent/normal volume elements", usesSoldering = false, stabiliser = "diagonal so(1,3) + so(6,4), dimension 51" },
    new { phase = "phase640", structure = "coset form M on the normal fibre", usesSoldering = false, stabiliser = "so(1,3) + so(6)+so(4), dimension 27" },
    new { phase = "phase641", structure = "five-form Re(Omega_J) on the normal fibre", usesSoldering = false, stabiliser = "with M: so(1,3) + 12-dimensional algebra, dimension 18" },
};

int passed = rep.Checks.Count(c => c.Passed), total = rep.Checks.Count;
bool allChecks = passed == total;
string terminalStatus = allChecks
    ? "audit-complete-draft-gauge-group-is-formally-frame-independent-but-its-distinguished-connection-is-soldered-and-our-completion-uses-only-the-tangent-normal-split"
    : "audit-incomplete-check-failure";
var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DictionaryKeyPolicy = null };
var checks = rep.Checks.Select(c => new Dictionary<string, object?> { ["checkId"] = c.Id, ["passed"] = c.Passed, ["detail"] = c.Detail }).ToList();
var predictions = rep.Predictions.ToDictionary(p => p.Key, p => (object?)new Dictionary<string, object?> { ["held"] = p.Value.Held, ["observed"] = p.Value.Observed });
var result = new Dictionary<string, object?>
{
    ["phaseId"] = "phase642-internal-group-frame-independence-audit",
    ["terminalStatus"] = terminalStatus,
    ["checksPassed"] = passed,
    ["checksTotal"] = total,
    ["checks"] = checks,
    ["predictions"] = predictions,
    ["tables"] = tables,
    ["arithmetic"] = "exact rational (BigInteger fractions); no floating point",
    ["sourceAnalysis"] = "STUDY.md (quoted, with mirror line numbers); the classification of the draft is a reading of the text, not a computation",
    ["promotedPhysicalMassClaimCount"] = 0,
    ["elapsedSeconds"] = (int)clock.Elapsed.TotalSeconds,
};
Directory.CreateDirectory(OutputDir);
File.WriteAllText(Path.Combine(OutputDir, "internal_group_frame_independence_audit.json"), JsonSerializer.Serialize(result, options));
var summary = new Dictionary<string, object?>
{
    ["phaseId"] = "phase642-internal-group-frame-independence-audit",
    ["terminalStatus"] = terminalStatus,
    ["checksPassed"] = passed,
    ["checksTotal"] = total,
    ["checks"] = checks,
    ["predictionsHeld"] = rep.Predictions.Count(p => p.Value.Held),
    ["predictionsTotal"] = rep.Predictions.Count,
    ["tables"] = new Dictionary<string, object?> { ["dichotomyStatement"] = tables["dichotomyStatement"], ["stabilisers"] = tables["stabilisers"], ["centraliser"] = tables["centraliser"], ["traceLineReading"] = tables["traceLineReading"], ["completionStructures"] = tables["completionStructures"] },
    ["promotedPhysicalMassClaimCount"] = 0,
};
File.WriteAllText(Path.Combine(OutputDir, "internal_group_frame_independence_audit_summary.json"), JsonSerializer.Serialize(summary, options));
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {passed}/{total}");
return 0;
