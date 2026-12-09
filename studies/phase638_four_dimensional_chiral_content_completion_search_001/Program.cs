using System.Numerics;
using System.Text.Json;
using Phase629;
using Phase635;
using Phase638;
using static Phase629.Alg;

// Phase638 - four-dimensional chiral content completion search.
// OUR completion attempt "in the spirit of" the April 2021 draft, not the author's theory: take chiral selections of
// the draft's fermion pieces (nu in Omega^0(S), zeta in Omega^1(S) on Y^14 of signature (7,7)) as fields on X^4 and
// ask which are consistent in four dimensions and what family structure they have. Exact integer / rational /
// Gaussian-integer arithmetic only. No statement about any measured quantity is made.

const string PhaseId = "phase638-four-dimensional-chiral-content-completion-search";

var checks = new List<Dictionary<string, object>>();
bool controlFailed = false;
void Check(string id, string kind, bool passed, string detail)
{
    checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["kind"] = kind, ["passed"] = passed, ["detail"] = detail });
    if (kind == "control" && !passed) controlFailed = true;
}
var predictions = new List<Dictionary<string, object>>();
void Prediction(string id, string statement, bool held, string outcome)
{
    predictions.Add(new Dictionary<string, object> { ["predictionId"] = id, ["statement"] = statement, ["held"] = held, ["outcome"] = outcome });
    Check("prediction-" + id, "prediction", held, statement + " | outcome: " + outcome);
}

// =====================================================================================================
// PART 1. Kinetic bilinears and their sign (explicit Cl(7,7), signed-permutation matrices on R^128)
// =====================================================================================================
// Generators (phase635 Fock model): g[0..6] = e_i with square +1 (real symmetric), g[7..13] = f_i with square -1
// (real antisymmetric). Split used here (a choice of basis; (1,3) + (6,4) = (7,7)):
//   tangent: time = e_6 (square +1), space = f_4, f_5, f_6 (square -1)
//   normal : six positive e_0..e_5, four negative f_0..f_3
var gen = Cl77.Generators();
const int TimeIdx = 6;
int[] tangentIdx = { 6, 11, 12, 13 };
int[] normalPos = { 0, 1, 2, 3, 4, 5 };
int[] normalNeg = { 7, 8, 9, 10 };
int[] normalIdx = normalPos.Concat(normalNeg).ToArray();
int SquareSign(int a) => a < 7 ? 1 : -1;
var identity = SignedPerm.Identity();
var parity = Cl77.ParityGrading();
int[] plusIdx = Enumerable.Range(0, SignedPerm.N).Where(s => parity[s] == 1).ToArray();
SignedPerm Prod(IEnumerable<int> idx) { var m = identity; foreach (var i in idx) m = m.Mul(gen[i]); return m; }

{
    bool ok = true;
    for (int a = 0; a < 14; a++)
    {
        ok &= gen[a].Mul(gen[a]).Cmp(identity) == SquareSign(a);
        ok &= gen[a].Transpose().Cmp(gen[a]) == SquareSign(a);
        ok &= gen[a].BlockType(parity) == -1;
        for (int b = a + 1; b < 14; b++) ok &= gen[a].Mul(gen[b]).Cmp(gen[b].Mul(gen[a])) == -1;
    }
    Check("kinetic-clifford-relations", "control", ok,
        "14 real signed-permutation generators on R^128: seven with square +1 (symmetric), seven with square -1 (antisymmetric), pairwise anticommuting, each exchanging the two half-spinor spaces S+ (even Fock parity) and S- (odd)");
}

var formE = Prod(Enumerable.Range(0, 7));
var formF = Prod(Enumerable.Range(7, 7));
var pairs = new List<(int A, int B)>();
for (int a = 0; a < 14; a++) for (int b = a + 1; b < 14; b++) pairs.Add((a, b));
// invariance of the bilinear form x^T B y under the generator X = g_a g_b:  X^T B + B X = 0
bool Invariant(SignedPerm form, int a, int b)
{
    var x = gen[a].Mul(gen[b]);
    return x.Transpose().Mul(form).Cmp(form.Mul(x)) == -1;
}
{
    bool ok = true;
    int symE = formE.Transpose().Cmp(formE), symF = formF.Transpose().Cmp(formF);
    ok &= symE == -1 && symF == 1;
    ok &= formE.BlockType(parity) == -1 && formF.BlockType(parity) == -1;
    int invE = pairs.Count(p => Invariant(formE, p.A, p.B)), invF = pairs.Count(p => Invariant(formF, p.A, p.B));
    ok &= invE == 91 && invF == 91;
    Check("kinetic-invariant-forms", "control", ok,
        $"C_E = product of the seven positive generators (antisymmetric: {symE == -1}), C_F = product of the seven negative generators (symmetric: {symF == 1}); both invariant under all {invE}/{invF} of the 91 generators of so(7,7); both pair S+ only with S- (each half-spinor space is totally null). Reproduces phase630/631/635.");
}

// M_a = C gamma_a : the kinetic matrices. x^T M_a d_a y.
bool allAntisym = true, allWithinHalf = true, formsAgreeOnSPlus = true;
for (int a = 0; a < 14; a++)
{
    var mE = formE.Mul(gen[a]);
    var mF = formF.Mul(gen[a]);
    allAntisym &= mE.Transpose().Cmp(mE) == -1 && mF.Transpose().Cmp(mF) == -1;
    allWithinHalf &= mE.BlockType(parity) == 1 && mF.BlockType(parity) == 1;
    // compare the two forms on S+ only
    int rel = 0; bool same = true;
    foreach (var j in plusIdx)
    {
        if (mE.T[j] != mF.T[j]) { same = false; break; }
        int r = mE.S[j] * mF.S[j];
        if (rel == 0) rel = r; else if (rel != r) { same = false; break; }
    }
    formsAgreeOnSPlus &= same;
}
Check("kinetic-real-half-spinor-has-no-invariant-kinetic-bilinear", "control", allAntisym && allWithinHalf,
    "for both invariant forms and all 14 directions, C gamma_a maps each half-spinor space to itself and is real ANTISYMMETRIC; for one real anticommuting half-spinor psi^T (C gamma^a) d_a psi is a total derivative (it needs a symmetric matrix): no Spin(7,7)-invariant kinetic bilinear exists for a single real half-spinor (reproduces phase634 K16)");
Check("kinetic-two-forms-give-one-kinetic-form-on-each-half", "computed", formsAgreeOnSPlus,
    "restricted to S+, C_F gamma_a = +-C_E gamma_a for every a (the forms differ by the chirality operator): there is one Spin(7,7)-invariant kinetic form on a half-spinor up to scale");

// Projector factors (unnormalised; a positive overall scale does not change inertia).
var gamma4 = Prod(tangentIdx);                 // four-dimensional chirality operator, square -1
var gammaN4 = Prod(normalNeg);                 // chirality operator of the compact so(4) (negative normal directions), square +1
var rot12 = gen[11].Mul(gen[12]);              // spatial rotation generator, square -1
{
    bool ok = gamma4.Mul(gamma4).Cmp(identity) == -1 && gammaN4.Mul(gammaN4).Cmp(identity) == 1 && rot12.Mul(rot12).Cmp(identity) == -1;
    ok &= gamma4.Mul(gammaN4).Cmp(gammaN4.Mul(gamma4)) == 1 && gamma4.Mul(rot12).Cmp(rot12.Mul(gamma4)) == 1 && gammaN4.Mul(rot12).Cmp(rot12.Mul(gammaN4)) == 1;
    ok &= gamma4.BlockType(parity) == 1 && gammaN4.BlockType(parity) == 1 && rot12.BlockType(parity) == 1;
    // Gamma4 and GammaN4 commute with every generator of so(1,3) + so(6,4)
    foreach (var (a, b) in pairs)
    {
        bool tangent = tangentIdx.Contains(a) && tangentIdx.Contains(b);
        bool normal = normalIdx.Contains(a) && normalIdx.Contains(b);
        if (!tangent && !normal) continue;
        var x = gen[a].Mul(gen[b]);
        ok &= gamma4.Mul(x).Cmp(x.Mul(gamma4)) == 1;
        bool compactOrTangent = tangent || (normalPos.Contains(a) && normalPos.Contains(b)) || (normalNeg.Contains(a) && normalNeg.Contains(b));
        if (compactOrTangent) ok &= gammaN4.Mul(x).Cmp(x.Mul(gammaN4)) == 1;
    }
    Check("kinetic-projector-operators", "control", ok,
        "Gamma_4 = e6 f4 f5 f6 squares to -1 (eigenvalues +-i: the two four-dimensional chiralities are complex conjugate, as they must be for (1,3)) and commutes with so(1,3)+so(6,4); the so(4) chirality operator f0 f1 f2 f3 squares to +1 and commutes with so(1,3)+so(6)+so(4); the rotation f4 f5 squares to -1; all three commute and preserve S+");
}
GMat Dense(SignedPerm p) => GMat.FromPerm(p);
GMat One() => GMat.Identity(SignedPerm.N);
// (1 + c X) with c = cre + i cim
GMat Factor(SignedPerm x, long cre, long cim) => One().Add(GMat.FromPerm(x, cre, cim));
// eigenvalue +i of X (X^2 = -1): projector (1 - iX)/2; eigenvalue -i: (1 + iX)/2
GMat EigI(SignedPerm x, int sign) => Factor(x, 0, -sign);
GMat EigReal(SignedPerm x, int sign) => Factor(x, sign, 0);
(int Pos, int Neg, int Zero) RestrictedInertia(GMat hermitianOnFull, params GMat[] projectors)
{
    GMat p = One();
    foreach (var f in projectors) p = p.Mul(f);
    var g = p.Dagger().Mul(hermitianOnFull).Mul(p).Restrict(plusIdx);
    return Inertia.OfHermitian(g);
}
string Sig((int Pos, int Neg, int Zero) s) => $"({s.Pos},{s.Neg})";

// Invariant form: density matrix H_a = i * C_E gamma_a (Hermitian because C_E gamma_a is real antisymmetric).
GMat InvariantDensity(int a) => GMat.FromPerm(formE.Mul(gen[a]), 0, 1);
var hTime = InvariantDensity(TimeIdx);
var sigAllDirections = Enumerable.Range(0, 14).Select(a => Inertia.OfHermitian(InvariantDensity(a).Restrict(plusIdx))).ToList();
var sigFull = sigAllDirections[TimeIdx];
Check("kinetic-invariant-form-complex-half-spinor-exists-and-is-indefinite", "computed",
    sigAllDirections.All(s => s == (32, 32, 0)),
    $"for complex psi in S+ (x) C the sesquilinear form psi^dagger (C_E gamma^a) d_a psi is Spin(7,7)-invariant, non-vanishing and real up to a total derivative as it stands (the matrix is real antisymmetric, hence anti-Hermitian; no extra factor of i is needed in the action, and i*C_E*gamma_a is the Hermitian density form). Its signature on the 64 complex dimensions is {Sig(sigFull)} for the time direction and (32,32) for every one of the 14 directions: i times a real antisymmetric matrix always has a symmetric spectrum, so the 14-dimensionally invariant density is never definite");

// Four-dimensional chirality and internal blocks.
var blockRows = new List<Dictionary<string, object>>();
var sigL = RestrictedInertia(hTime, EigI(gamma4, 1));
var sigR = RestrictedInertia(hTime, EigI(gamma4, -1));
var sigLUp = RestrictedInertia(hTime, EigI(gamma4, 1), EigI(rot12, 1));
var sigLDown = RestrictedInertia(hTime, EigI(gamma4, 1), EigI(rot12, -1));
var blockSig = new Dictionary<(int Chir, int So4), (int Pos, int Neg, int Zero)>();
foreach (int chir in new[] { 1, -1 })
    foreach (int so4 in new[] { 1, -1 })
    {
        var s = RestrictedInertia(hTime, EigI(gamma4, chir), EigReal(gammaN4, so4));
        blockSig[(chir, so4)] = s;
        var sUp = RestrictedInertia(hTime, EigI(gamma4, chir), EigReal(gammaN4, so4), EigI(rot12, 1));
        var sDown = RestrictedInertia(hTime, EigI(gamma4, chir), EigReal(gammaN4, so4), EigI(rot12, -1));
        blockRows.Add(new Dictionary<string, object>
        {
            ["fourDimensionalChiralityEigenvalue"] = chir == 1 ? "+i" : "-i", ["so4ChiralityEigenvalue"] = so4,
            ["complexDimension"] = s.Pos + s.Neg, ["signature"] = Sig(s),
            ["signatureSpinUp"] = Sig(sUp), ["signatureSpinDown"] = Sig(sDown),
            ["definite"] = s.Pos == 0 || s.Neg == 0, ["sign"] = s.Neg == 0 ? "+" : s.Pos == 0 ? "-" : "indefinite"
        });
    }
{
    bool ok = sigL == (16, 16, 32) && sigR == (16, 16, 32) && sigLUp == (8, 8, 48) && sigLDown == (8, 8, 48);
    Check("kinetic-invariant-form-on-one-four-dimensional-chirality", "computed", ok,
        $"restricted to one four-dimensional chirality of S+ (x) C (complex dimension 32 = (2,1;16)): time-direction density signature {Sig(sigL)} (other chirality {Sig(sigR)}); on one spin state (complex dimension 16 = the internal 16 of Spin(6,4)): {Sig(sigLUp)} and {Sig(sigLDown)}. The internal Spin(6,4)-invariant Hermitian form on the 16 has signature (8,8)");
    bool definiteBlocks = blockSig.Values.All(s => (s.Pos == 16 && s.Neg == 0) || (s.Pos == 0 && s.Neg == 16));
    bool opposite = blockSig[(1, 1)].Pos != blockSig[(1, -1)].Pos && blockSig[(-1, 1)].Pos != blockSig[(-1, -1)].Pos;
    Check("kinetic-wrong-sign-block-is-one-so4-chirality", "computed", definiteBlocks && opposite,
        "inside one four-dimensional chirality the density is definite on each eigenspace of the so(4) chirality operator (16 complex dimensions each = 2 spin states x 8 internal states) and the two eigenspaces have OPPOSITE sign: " +
        string.Join("; ", blockSig.Select(kv => $"chirality {(kv.Key.Chir == 1 ? "+i" : "-i")}, so(4) chirality {(kv.Key.So4 == 1 ? "+1" : "-1")}: {Sig(kv.Value)}")));
}
// which su(2) of so(4) acts on which so(4)-chirality block
var su2Rows = new List<Dictionary<string, object>>();
bool su2Clean = true;
{
    var triples = new[] { (7, 8, 9, 10), (7, 9, 10, 8), (7, 10, 8, 9) };
    foreach (int s in new[] { 1, -1 })
        foreach (int block in new[] { 1, -1 })
        {
            bool annihilates = true;
            foreach (var (a, b, c, d) in triples)
            {
                var j = Dense(gen[a].Mul(gen[b])).Add(GMat.FromPerm(gen[c].Mul(gen[d]), s, 0));
                annihilates &= j.Mul(EigReal(gammaN4, block)).IsZero();
            }
            su2Rows.Add(new Dictionary<string, object> { ["su2Factor"] = s == 1 ? "f_a f_b + f_c f_d" : "f_a f_b - f_c f_d", ["so4ChiralityBlock"] = block, ["actsTrivially"] = annihilates });
            su2Clean &= annihilates == (s == block);
        }
    Check("kinetic-so4-chirality-blocks-are-the-two-su2-doublet-blocks", "computed", su2Clean,
        "each su(2) factor of so(4) = su(2) + su(2) annihilates exactly one so(4)-chirality eigenspace: one block is (doublet, singlet), the other (singlet, doublet). With one factor identified as weak isospin (either naming; phase629 enumerates both) the 16 splits as (4,2,1) + (4bar,1,2): the weak doublets (3,2) and (1,2) carry one sign of the invariant kinetic density, the weak singlets (3bar,1), (3bar,1), (1,1), (1,1) the other");
}
// weight-level confirmation that the weak doublets of the 16 are one so(4)-chirality block (H4*H5 = +1)
{
    bool ok = true; int doublets = 0, singlets = 0;
    foreach (var (k, c) in Spinor(new[] { 0, 1, 2, 3, 4 }, 0))
    {
        var w = Parse(k);
        var p = Project(w, new Convention());
        bool so4Plus = w[3] * w[4] == 1;
        if (p.T != 0) { doublets += c; ok &= so4Plus; } else { singlets += c; ok &= !so4Plus; }
    }
    Check("kinetic-weak-doublets-are-one-so4-block-weight-check", "control", ok && doublets == 8 && singlets == 8,
        $"phase629 weights of the 16: the {doublets} states with weak isospin 1/2 all have H4*H5 = +1 and the {singlets} weak-singlet states all have H4*H5 = -1 (H4*H5 is the so(4) chirality)");
}

// Compact (Dirac-adjoint) form built with gamma_t alone: x^dagger (i gamma_t gamma^mu) d_mu y.
var formT = gen[TimeIdx];
var invariantPairsT = pairs.Where(p => Invariant(formT, p.A, p.B)).ToList();
string Classify((int A, int B) p)
{
    bool ta = tangentIdx.Contains(p.A), tb = tangentIdx.Contains(p.B);
    if (ta && tb) return "lorentz so(1,3)";
    if (!ta && !tb)
    {
        bool pa = normalPos.Contains(p.A), pb = normalPos.Contains(p.B);
        if (pa && pb) return "internal compact so(6)";
        if (!pa && !pb) return "internal compact so(4)";
        return "internal non-compact (so(6,4) boost)";
    }
    return "mixed tangent-normal";
}
var invByClass = pairs.GroupBy(Classify).ToDictionary(g => g.Key, g => (Total: g.Count(), Invariant: g.Count(p => Invariant(formT, p.A, p.B))));
{
    var dens = GMat.FromPerm(formT.Mul(gen[TimeIdx]));
    var sigT = Inertia.OfHermitian(dens.Restrict(plusIdx));
    var sigTL = RestrictedInertia(dens, EigI(gamma4, 1));
    bool tangentSymmetric = tangentIdx.All(m => { var k = formT.Mul(gen[m]); return k.Transpose().Cmp(k) == 1 && k.BlockType(parity) == 1; });
    bool ok = sigT == (64, 0, 0) && sigTL == (32, 0, 32) && tangentSymmetric && invariantPairsT.Count == 43
        && invByClass["lorentz so(1,3)"] == (6, 6) && invByClass["internal compact so(6)"] == (15, 15) && invByClass["internal compact so(4)"] == (6, 6)
        && invByClass["internal non-compact (so(6,4) boost)"] == (24, 0);
    Check("kinetic-compact-form-positive-but-not-spin64-invariant", "computed", ok,
        $"the Dirac-type form with gamma_t alone, psi^dagger (i e6 gamma^mu) d_mu psi (mu tangent): e6 gamma^mu is real symmetric on S+ for all four tangent directions (so it is non-vanishing even for ONE real half-spinor, and needs the factor i for a complex one); density = identity, signature {Sig(sigT)} on S+ (x) C and {Sig(sigTL)} on one four-dimensional chirality: positive definite. Invariance algebra inside so(7,7): {invariantPairsT.Count} of 91 generators = so(1,7) + so(6): " +
        string.Join("; ", invByClass.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}: {kv.Value.Invariant}/{kv.Value.Total}")) +
        ". It keeps Lorentz and the maximal compact so(6)+so(4) (which contains the Standard Model algebra) and breaks every one of the 24 non-compact generators of so(6,4)");
}
// Real single half-spinor with only Spin(1,3) x Spin(6,4) invariance: form C_E Gamma_4.
(int Pos, int Neg, int Zero) sigRealReduced;
int reducedInvariantCount;
{
    var formR = formE.Mul(gamma4);
    var inv = pairs.Where(p => Invariant(formR, p.A, p.B)).ToList();
    reducedInvariantCount = inv.Count;
    bool invOk = pairs.All(p => Invariant(formR, p.A, p.B) == (Classify(p) != "mixed tangent-normal"));
    bool sym = tangentIdx.All(m => { var k = formR.Mul(gen[m]); return k.Transpose().Cmp(k) == 1 && k.BlockType(parity) == 1; });
    sigRealReduced = Inertia.OfHermitian(Dense(formR.Mul(gen[TimeIdx])).Restrict(plusIdx));
    Check("kinetic-real-half-spinor-reduced-invariance-form", "computed", invOk && sym && sigRealReduced == (32, 32, 0),
        $"with invariance reduced to Spin(1,3) x Spin(6,4) the form C_E Gamma_4 is invariant under exactly {reducedInvariantCount} = 6 + 45 generators (all of so(1,3)+so(6,4), none of the 40 mixed ones); C_E Gamma_4 gamma^mu is real SYMMETRIC on S+ for the four tangent directions, so one real half-spinor (one four-dimensional family) does get a kinetic term once the fields live on X^4; its time-direction quadratic form on the 64 real dimensions has signature {Sig(sigRealReduced)}: indefinite again, the same (8,8) internal form");
}
Prediction("P1", "invariant sesquilinear kinetic form on S+ (x) C exists, is real as it stands, density signature (32,32)",
    allAntisym && allWithinHalf && sigFull == (32, 32, 0), $"antisymmetric on each half: {allAntisym && allWithinHalf}; signature {Sig(sigFull)}");
Prediction("P2", "on (2,1;16) the time-direction density has signature (16,16); the internal form on the 16 has signature (8,8)",
    sigL == (16, 16, 32) && sigLUp == (8, 8, 48), $"{Sig(sigL)} and {Sig(sigLUp)}");
Prediction("P3", "the definite blocks are the two so(4)-chirality blocks (4,2,1) and (4bar,1,2)",
    su2Clean && blockSig.Values.All(s => s.Pos == 0 || s.Neg == 0), string.Join(", ", blockSig.Values.Select(Sig)));
Prediction("P4", "gamma_t form: density (64,0); invariance algebra of dimension 43 containing so(1,3), so(6), so(4) and none of the 24 non-compact so(6,4) generators",
    invariantPairsT.Count == 43 && invByClass["internal non-compact (so(6,4) boost)"].Invariant == 0 && invByClass["lorentz so(1,3)"].Invariant == 6,
    $"{invariantPairsT.Count} invariant generators; non-compact internal invariant: {invByClass["internal non-compact (so(6,4) boost)"].Invariant}");

const string PositivityFlag =
    "computed: every kinetic term invariant under the internal Spin(6,4) has an indefinite (8,8) internal form on each 16 (opposite signs for the weak-doublet block (4,2,1) and the weak-singlet block (4bar,1,2)); a positive-definite kinetic term exists only for the form invariant under the maximal compact Spin(6) x Spin(4) (it breaks all 24 non-compact generators). Applies to every selection in this study.";

// =====================================================================================================
// PART 2. Pieces and their four-dimensional content (phase629 conventions)
// =====================================================================================================
int[] Int = { 0, 1, 2, 3, 4 }, Lor = { 5, 6 }, All = { 0, 1, 2, 3, 4, 5, 6 };
Dictionary<string, int> S16(int par) => Spinor(Int, par);
var V10 = Vector(Int);
var V4 = Vector(Lor);
var V14 = Vector(All);
Dictionary<string, int> Weyl(int par) => Spinor(Lor, par);
Dictionary<string, int> S64(int par) => Spinor(All, par);
Dictionary<string, int> X144(int par) => Minus(Tensor(V10, S16(par)), S16(1 - par));
Dictionary<string, int> Rs4(int par) => Minus(Tensor(V4, Weyl(par)), Weyl(1 - par));
Dictionary<string, int> PieceF(int s) => Sum(Tensor(Weyl(1), S16(s)), Tensor(Weyl(0), S16(1 - s)));
Dictionary<string, int> PieceQ(int s) => Sum(Tensor(Rs4(0), S16(s)), Tensor(Rs4(1), S16(1 - s)));
Dictionary<string, int> PieceZ(int s) => Sum(Tensor(Weyl(0), X144(s)), Tensor(Weyl(1), X144(1 - s)));
Dictionary<string, int> R832(int s) => Minus(Tensor(V14, S64(s)), S64(1 - s));

var std = new Convention();
bool decomposeValidated = true, carriersSelfConjugate = true, onlyExpectedLorentzTypes = true;
Irrep I(int p, int q, int weakDim, int n) => new(0, 0, p, q, weakDim - 1, n);
string YOf(int n)
{
    int g = (int)BigInteger.GreatestCommonDivisor(System.Math.Abs(n), 6);
    if (g == 0) return "0";
    int num = n / g, den = 6 / g;
    return den == 1 ? num.ToString() : $"{num}/{den}";
}
IEnumerable<KeyValuePair<Irrep, int>> Ordered(Dictionary<Irrep, int> inv) => inv
    .OrderByDescending(kv => kv.Key.ColourDim).ThenByDescending(kv => kv.Key.T).ThenBy(kv => kv.Key.P).ThenBy(kv => kv.Key.N);
string Show(Dictionary<Irrep, int> inv) => inv.Count == 0 ? "(empty)" : string.Join(" + ", Ordered(inv).Select(kv => (kv.Value > 1 ? kv.Value + "*" : "") + kv.Key.InternalName));
List<Dictionary<string, object>> Rows(Dictionary<Irrep, int> inv, string lorentz) => Ordered(inv)
    .Select(kv => new Dictionary<string, object>
    {
        ["lorentz"] = lorentz, ["colour"] = kv.Key.ColourName, ["weakDim"] = kv.Key.WeakDim, ["n"] = kv.Key.N, ["y"] = YOf(kv.Key.N),
        ["multiplicity"] = kv.Value, ["dimEach"] = kv.Key.InternalDim
    }).ToList();

Irrep[] fam = { I(1, 0, 2, 1), I(0, 1, 1, -4), I(0, 1, 1, 2), I(0, 0, 2, -3), I(0, 0, 1, 6) };
string[] famNames = { "(3,2)_1", "(3bar,1)_-4", "(3bar,1)_2", "(1,2)_-3", "(1,1)_6" };

Piece MakePiece(string id, string description, Dictionary<string, int> w)
{
    var proj = ProjectAll(w, std);
    var dec = Decompose(proj);
    if (!SameProj(Reconstruct(dec), proj)) decomposeValidated = false;
    var (kept, conj) = LeftHanded(dec);
    if (!SameIrreps(kept, conj)) carriersSelfConjugate = false;
    foreach (var r in kept.Keys) if (!((r.A == 1 && r.B == 0) || (r.A == 2 && r.B == 1))) onlyExpectedLorentzTypes = false;
    // Lorentz x so(10) level: internal weight multisets of the left-handed (1/2,0) and (1,1/2) parts
    var lw = new Dictionary<(int A, int B, string H), int>();
    foreach (var (k, c) in w)
    {
        var h = Parse(k);
        var key = ((h[5] + h[6]) / 2, (h[5] - h[6]) / 2, string.Join(",", h.Take(5)));
        lw[key] = lw.GetValueOrDefault(key) + c;
    }
    var w12 = new Dictionary<string, int>();
    var w32 = new Dictionary<string, int>();
    foreach (var key in lw.Keys)
    {
        var (a, b, h) = key;
        if (a < 0 || b < 0 || a <= b) continue;
        int mult = lw.GetValueOrDefault((a, b, h)) - lw.GetValueOrDefault((a + 2, b, h)) - lw.GetValueOrDefault((a, b + 2, h)) + lw.GetValueOrDefault((a + 2, b + 2, h));
        if (mult < 0) throw new InvalidOperationException("negative Lorentz multiplicity");
        if (mult == 0) continue;
        if (a == 1 && b == 0) w12[h] = w12.GetValueOrDefault(h) + mult;
        else if (a == 2 && b == 1) w32[h] = w32.GetValueOrDefault(h) + mult;
        else onlyExpectedLorentzTypes = false;
    }
    return new Piece(id, description, Count(w), InternalOf(kept, 1, 0), InternalOf(kept, 2, 1), w12, w32);
}

// ---- the piece catalogue --------------------------------------------------------------------------
// s = 0 is "S+", s = 1 is "S-". Half A = {nu+, zeta-} (the draft's upper half), half B = {nu-, zeta+}.
string Sg(int s) => s == 0 ? "+" : "-";
var cat = new Dictionary<string, Piece>();
void AddPiece(string id, string description, Dictionary<string, int> w) => cat[id] = MakePiece(id, description, w);
for (int s = 0; s < 2; s++)
{
    string g = Sg(s);
    AddPiece($"nu{g}", $"nu in Omega^0 (x) S{g} (64)", S64(s));
    AddPiece($"zeta{g}.gammaTrace", $"14-dimensional gamma-trace part of zeta in Omega^1 (x) S{g} (64, isomorphic to S{Sg(1 - s)})", S64(1 - s));
    AddPiece($"zeta{g}.traceless832", $"14-dimensionally gamma-traceless remainder of zeta{g} (irreducible 832)", R832(s));
    AddPiece($"zeta{g}.tangent", $"zeta{g} restricted to its components along X: a four-dimensional vector-spinor valued in S{g} (4 x 64 = 256)", Tensor(V4, S64(s)));
    AddPiece($"zeta{g}.normal", $"zeta{g} restricted to its ten normal components: ten four-dimensional spinors valued in S{g} (10 x 64 = 640)", Tensor(V10, S64(s)));
    AddPiece($"zeta{g}.F", $"S(TX) (x) S(N) part of the 832 of zeta{g} (64; the piece eq. 12.22 of the draft calls the imposter)", PieceF(s));
    AddPiece($"zeta{g}.Q", $"R(TX) (x) S(N) part of the 832 of zeta{g} (192; four-dimensional spin 3/2)", PieceQ(s));
    AddPiece($"zeta{g}.Z", $"S(TX) (x) R(N) part of the 832 of zeta{g} (576)", PieceZ(s));
    AddPiece($"zeta{g}.tangentTrace", $"four-dimensional gamma-trace part of the tangent components of zeta{g} (64)", Minus(Tensor(V4, S64(s)), PieceQ(s)));
    AddPiece($"zeta{g}.normalTrace", $"normal gamma-trace part of the normal components of zeta{g} (64)", Minus(Tensor(V10, S64(s)), PieceZ(s)));
}
Check("pieces-decomposition-validated", "control", decomposeValidated && carriersSelfConjugate && onlyExpectedLorentzTypes,
    "every piece: irreducible content under Lorentz x SU(3) x SU(2) x U(1) from the Weyl alternating-sum formula reproduces the weight multiset through independently generated characters; every piece is closed under conjugation (one left-handed multiplet per conjugate pair, real-carrier counting); the only left-handed Lorentz types that occur are (1/2,0) and (1,1/2)");
{
    bool ok = true;
    for (int s = 0; s < 2; s++)
    {
        ok &= Same(Sum(S64(1 - s), R832(s)), Tensor(V14, S64(s)));
        ok &= Same(Sum(PieceF(s), PieceQ(s), PieceZ(s)), R832(s));
        ok &= Same(Sum(Tensor(V4, S64(s)), Tensor(V10, S64(s))), Tensor(V14, S64(s)));
        ok &= Same(Minus(Tensor(V4, S64(s)), PieceQ(s)), S64(1 - s));
        ok &= Same(Minus(Tensor(V10, S64(s)), PieceZ(s)), S64(1 - s));
        ok &= Same(PieceF(s), S64(1 - s));
    }
    var (r4, _, _, _) = CliffordTraceRank(2, 0);
    var (r10, _, _, _) = CliffordTraceRank(5, 0);
    var (r14, _, _, _) = CliffordTraceRank(7, 0);
    ok &= r4 == 2 && r10 == 16 && r14 == 64;
    ok &= WeylDimD(new[] { 3, 1, 1, 1, 1, 1, 1 }) == 832;
    Check("pieces-splittings-exhaust-zeta", "control", ok,
        "exact weight multisets: Omega^1 (x) S_s = gammaTrace(64) + 832 = tangent(256) + normal(640); 832 = F(64) + Q(192) + Z(576); tangent = Q + tangentTrace(64); normal = Z + normalTrace(64); the four spin-1/2 64s (gammaTrace, F, tangentTrace, normalTrace) of zeta_s are all isomorphic to S_(1-s) (two of the four are independent: gammaTrace and F are the two combinations of tangentTrace and normalTrace). Exact ranks of the gamma-trace maps 2, 16, 64; Weyl dimension of the kernel 832");
}

var pieceRows = new List<Dictionary<string, object>>();
foreach (var p in cat.Values)
{
    var rows = Rows(p.Inv12, "(1/2,0) spin 1/2").Concat(Rows(p.Inv32, "(1,1/2) spin 3/2")).ToList();
    pieceRows.Add(new Dictionary<string, object>
    {
        ["pieceId"] = p.Id, ["description"] = p.Description, ["complexDimension"] = p.Dim,
        ["leftHandedSpinHalfInternalDimension"] = DimOf(p.Inv12), ["leftHandedSpinThreeHalvesInternalDimension"] = DimOf(p.Inv32),
        ["spinHalfContent"] = Show(p.Inv12), ["spinThreeHalvesContent"] = Show(p.Inv32),
        ["spinHalfNetIndex"] = Show(NetIndex(p.Inv12)), ["spinThreeHalvesNetIndex"] = Show(NetIndex(p.Inv32)),
        ["multiplets"] = rows
    });
}

// ---- anomaly machinery ---------------------------------------------------------------------------
// Weightings of a left-handed (1,1/2) field relative to a left-handed Weyl fermion: (gauge-cubic and mixed gauge
// weight, mixed gravitational weight).
var weightings = new (string Id, string Description, int Gauge, int Grav)[]
{
    ("spinHalfMultiplets", "treat each (1,1/2) multiplet like a spin-1/2 multiplet", 1, 1),
    ("gaugeTypeSpinThreeHalves", "gauge-type spin 3/2 (a Rarita-Schwinger field with its own local fermionic symmetry): 3 and -21 (recalled; rederived below from the recalled index density)", 3, -21),
    ("bareOneHalfField", "bare (1,1/2) field without a gauge symmetry of its own: 5 and -19 (derived below from the recalled index density; inferred reading)", 5, -19),
    ("spinThreeHalvesDropped", "spin-3/2 content ignored (tests whether it is needed for cancellation)", 0, 0),
};
string[] anomalyKeys = { "colourCubed", "weakSquaredN", "colourSquaredN", "sumNCubed", "sumN", "weakIndexTotal" };
Dictionary<string, BigInteger> RawSums(Dictionary<Irrep, int> inv)
{
    var a = AnomalySums(inv);
    BigInteger w2 = 0;
    foreach (var (r, m) in inv) { BigInteger dc = r.ColourDim, dw = r.WeakDim; w2 += m * dc * (dw * (dw * dw - 1) / 6); }
    return new Dictionary<string, BigInteger>
    {
        ["colourCubed"] = a["colourCubed"], ["weakSquaredN"] = a["weakSquaredN"], ["colourSquaredN"] = a["colourSquaredN"],
        ["sumNCubed"] = a["sumNCubed"], ["sumN"] = a["sumN"], ["weakIndexTotal"] = w2
    };
}
Dictionary<string, BigInteger> Weighted(Dictionary<string, BigInteger> s12, Dictionary<string, BigInteger> s32, int gauge, int grav)
{
    var d = new Dictionary<string, BigInteger>();
    foreach (var k in anomalyKeys) d[k] = s12[k] + (k == "sumN" ? grav : gauge) * s32[k];
    return d;
}
bool AnomalyFree(Dictionary<string, BigInteger> d) =>
    d["colourCubed"].IsZero && d["weakSquaredN"].IsZero && d["colourSquaredN"].IsZero && d["sumNCubed"].IsZero && d["sumN"].IsZero && d["weakIndexTotal"].IsEven;
string ShowAnomaly(Dictionary<string, BigInteger> d) =>
    $"SU(3)^3={d["colourCubed"]}, SU(2)^2U(1)={d["weakSquaredN"]}, SU(3)^2U(1)={d["colourSquaredN"]}, U(1)^3={d["sumNCubed"]}, grav-U(1)={d["sumN"]}, SU(2) global parity={(d["weakIndexTotal"].IsEven ? "even" : "odd")}";

// Spin-3/2 weights rederived from the index density A-hat(R) ch(V) ch(F) in four dimensions (formal six-form):
// A-hat = 1 - p1/24, ch(T_C) = 4 + p1. Gauge-cubic weight = rank(V); gravitational weight = (coefficient of p1) / (-1/24).
(Frac Gauge, Frac Grav) IndexWeights(Frac rank, Frac p1Coeff)
{
    var coeff = p1Coeff - rank / Frac.Of(24);          // coefficient of p1 * ch_1(F)
    return (rank, coeff / new Frac(-1, 24));
}
var wWeyl = IndexWeights(Frac.Of(1), Frac.Of(0));
var wVectorSpinor = IndexWeights(Frac.Of(4), Frac.Of(1));
var wGaugeType = (Gauge: wVectorSpinor.Gauge - wWeyl.Gauge, Grav: wVectorSpinor.Grav - wWeyl.Grav);
// vector-spinor on a left-handed spinor = (1,1/2) + (0,1/2); the (0,1/2) part is a right-handed spinor = -1 Weyl unit
var wBare = (Gauge: wVectorSpinor.Gauge + wWeyl.Gauge, Grav: wVectorSpinor.Grav + wWeyl.Grav);
{
    bool ok = wWeyl.Gauge.ToString() == "1" && wWeyl.Grav.ToString() == "1" && wVectorSpinor.Gauge.ToString() == "4" && wVectorSpinor.Grav.ToString() == "-20"
        && wGaugeType.Gauge.ToString() == "3" && wGaugeType.Grav.ToString() == "-21";
    Check("anomaly-weights-rederived-from-index-density", "control", ok,
        $"from the recalled index density A-hat(R) ch(V) ch(F) with A-hat = 1 - p1/24 and ch(T_C) = 4 + p1 (exact rationals): Weyl ({wWeyl.Gauge},{wWeyl.Grav}); vector-spinor ({wVectorSpinor.Gauge},{wVectorSpinor.Grav}); gauge-type spin 3/2 = vector-spinor minus one Weyl ({wGaugeType.Gauge},{wGaugeType.Grav}) - equal to the recalled 3 and -21. This is a consistency derivation from a recalled formula, not an independent verification of it; that is why all weightings are carried");
    Prediction("P11", "(less certain) a bare (1,1/2) field has weights (5,-19) relative to a Weyl fermion", wBare.Gauge.ToString() == "5" && wBare.Grav.ToString() == "-19", $"({wBare.Gauge},{wBare.Grav})");
}
// synthetic control: content that is anomaly-free only with the (3,-21) weighting
{
    var s12 = RawSums(new Dictionary<Irrep, int> { [I(0, 0, 1, -3)] = 1, [I(0, 0, 1, 1)] = 24 });
    var s32 = RawSums(new Dictionary<Irrep, int> { [I(0, 0, 1, 1)] = 1 });
    var free = weightings.ToDictionary(w => w.Id, w => AnomalyFree(Weighted(s12, s32, w.Gauge, w.Grav)));
    bool ok = free["gaugeTypeSpinThreeHalves"] && !free["spinHalfMultiplets"] && !free["bareOneHalfField"] && !free["spinThreeHalvesDropped"];
    Check("anomaly-weighting-sensitivity-synthetic-control", "control", ok,
        "synthetic abelian content {one spin-3/2 singlet with n=1; spin-1/2 singlets: one with n=-3, twenty-four with n=1}: cubic 3-27+24 = 0 and linear -21-3+24 = 0 only with the (3,-21) weighting; the code flags it anomalous under the other three weightings (" +
        string.Join(", ", free.Select(kv => $"{kv.Key}: {(kv.Value ? "free" : "anomalous")}")) + ")");
}

// ---- controls on single pieces ---------------------------------------------------------------------
var expected16 = new Dictionary<Irrep, int> { [fam[0]] = 1, [fam[1]] = 1, [fam[2]] = 1, [fam[3]] = 1, [fam[4]] = 1, [I(0, 0, 1, 0)] = 1 };
var empty = new Dictionary<Irrep, int>();
var zeroSums = RawSums(empty);
{
    var nuP = cat["nu+"];
    bool ok = SameIrreps(nuP.Inv12, expected16) && nuP.Inv32.Count == 0;
    var a = Weighted(RawSums(nuP.Inv12), zeroSums, 1, 1);
    ok &= AnomalyFree(a);
    Check("control-one-family-anomaly-free", "control", ok,
        $"nu+ alone = {Show(nuP.Inv12)} (one left-handed family with a singlet): {ShowAnomaly(a)}");
    var broken = new Dictionary<Irrep, int>(expected16); broken.Remove(fam[4]);
    var b = Weighted(RawSums(broken), zeroSums, 1, 1);
    var oneDoublet = Weighted(RawSums(new Dictionary<Irrep, int> { [I(0, 0, 2, 0)] = 1 }), zeroSums, 1, 1);
    Check("control-incomplete-family-flagged-anomalous", "control", !AnomalyFree(b) && !AnomalyFree(oneDoublet),
        $"negative controls: the family with (1,1)_6 removed gives {ShowAnomaly(b)} and is flagged; a single neutral weak doublet has odd SU(2) global parity and is flagged");
}

// so(10)-level cubic sums per piece (larger-group conditions)
var largerGroupRows = new List<Dictionary<string, object>>();
bool allCubicZero = true, allLinearZero = true, allColourFourCubicZero = true, allWeakParityEven = true;
(BigInteger Linear, BigInteger Cubic, BigInteger CubicColourFour, BigInteger Quadratic) WeightSums(Dictionary<string, int> ws)
{
    BigInteger maxLin = 0, maxCub = 0, maxCub4 = 0, quad = 0;
    var list = ws.Select(kv => (H: kv.Key.Split(',').Select(int.Parse).ToArray(), M: kv.Value)).ToList();
    for (int i = 0; i < 5; i++)
    {
        BigInteger lin = 0;
        foreach (var (h, m) in list) lin += m * h[i];
        maxLin = BigInteger.Max(maxLin, BigInteger.Abs(lin));
        for (int j = i; j < 5; j++)
            for (int k = j; k < 5; k++)
            {
                BigInteger c = 0;
                foreach (var (h, m) in list) c += (BigInteger)m * h[i] * h[j] * h[k];
                maxCub = BigInteger.Max(maxCub, BigInteger.Abs(c));
                if (k < 3) maxCub4 = BigInteger.Max(maxCub4, BigInteger.Abs(c));
            }
    }
    foreach (var (h, m) in list) quad += (BigInteger)m * h[0] * h[0];
    return (maxLin, maxCub, maxCub4, quad);
}
foreach (var p in cat.Values)
{
    var s12 = WeightSums(p.W12);
    var s32 = WeightSums(p.W32);
    var raw12 = RawSums(p.Inv12);
    var raw32 = RawSums(p.Inv32);
    bool pieceFreeAll = weightings.All(w => AnomalyFree(Weighted(raw12, raw32, w.Gauge, w.Grav))) && AnomalyFree(Weighted(raw12, zeroSums, 1, 1)) && AnomalyFree(Weighted(raw32, zeroSums, 1, 1));
    allCubicZero &= s12.Cubic.IsZero && s32.Cubic.IsZero;
    allLinearZero &= s12.Linear.IsZero && s32.Linear.IsZero;
    allColourFourCubicZero &= s12.CubicColourFour.IsZero && s32.CubicColourFour.IsZero;
    allWeakParityEven &= raw12["weakIndexTotal"].IsEven && raw32["weakIndexTotal"].IsEven;
    largerGroupRows.Add(new Dictionary<string, object>
    {
        ["pieceId"] = p.Id,
        ["spinHalfInternalStates"] = p.W12.Values.Sum(), ["spinThreeHalvesInternalStates"] = p.W32.Values.Sum(),
        ["maxAbsLinearWeightSum"] = (s12.Linear + s32.Linear).ToString(),
        ["maxAbsCubicWeightSumSo10"] = (s12.Cubic + s32.Cubic).ToString(),
        ["maxAbsCubicWeightSumColourFour"] = (s12.CubicColourFour + s32.CubicColourFour).ToString(),
        ["quadraticIndexSpinHalf"] = s12.Quadratic.ToString(), ["quadraticIndexSpinThreeHalves"] = s32.Quadratic.ToString(),
        ["weakIndexTotalSpinHalf"] = raw12["weakIndexTotal"].ToString(), ["weakIndexTotalSpinThreeHalves"] = raw32["weakIndexTotal"].ToString(),
        ["standardModelAnomalyFreeSpinByspin"] = pieceFreeAll
    });
}
bool everyPieceFree = largerGroupRows.All(r => (bool)r["standardModelAnomalyFreeSpinByspin"]);
Check("larger-group-cubic-index-sums-vanish-per-piece", "computed", allCubicZero && allLinearZero && allColourFourCubicZero,
    "for every piece and separately for its left-handed spin-1/2 and spin-3/2 parts: sum over internal weights of h_i h_j h_k = 0 for all 35 index triples of the rank-5 internal algebra (no cubic anomaly for the complexified so(6,4) = so(10)-type algebra, hence none for any subalgebra: the left-right colour-four algebra su(4)+su(2)+su(2), triples with all indices among the three colour-four Cartan directions checked separately) and all linear sums vanish (no mixed gravitational anomaly for any abelian factor inside)");
Check("every-piece-separately-anomaly-free", "computed", everyPieceFree && allWeakParityEven,
    "every piece, and separately its spin-1/2 part and its spin-3/2 part, has vanishing SU(3)^3, SU(2)^2U(1), SU(3)^2U(1), U(1)^3, gravitational-U(1) coefficients and even SU(2) global parity: each piece consists of complete internal Spin(6,4) multiplets (16, 16bar, 144-type)");
Prediction("P10", "cubic weight sums of every piece vanish for the whole internal algebra; weak-index parity of every piece is even",
    allCubicZero && allColourFourCubicZero && allWeakParityEven, $"cubic all zero: {allCubicZero}; weak parity all even: {allWeakParityEven}");

// =====================================================================================================
// PART 3. Enumeration of selections
// =====================================================================================================
var setDefs = new (string SetId, string Description, string[] Pieces)[]
{
    ("fourteenDimensionalIrreducible", "the six 14-dimensionally irreducible pieces: nu+-, gamma-trace of zeta+-, gamma-traceless 832+-",
        new[] { "nu+", "nu-", "zeta+.gammaTrace", "zeta-.gammaTrace", "zeta+.traceless832", "zeta-.traceless832" }),
    ("fourDimensionalTangentNormal", "the four-dimensionally natural split: nu+-, tangent components of zeta+- (vector-spinor), normal components of zeta+- (ten spinors)",
        new[] { "nu+", "nu-", "zeta+.tangent", "zeta-.tangent", "zeta+.normal", "zeta-.normal" }),
    ("fullyReducedSectors", "the ten Lorentz x Spin(6,4)-irreducible sectors (phase635's list): nu+-, and gammaTrace, F, Q, Z of zeta+-. In terms of content this also covers the tangent/normal basis (tangentTrace, normalTrace in place of gammaTrace, F)",
        new[] { "nu+", "zeta+.gammaTrace", "zeta+.F", "zeta+.Q", "zeta+.Z", "nu-", "zeta-.gammaTrace", "zeta-.F", "zeta-.Q", "zeta-.Z" }),
};

Dictionary<Irrep, int> SumInv(IEnumerable<Dictionary<Irrep, int>> parts)
{
    var d = new Dictionary<Irrep, int>();
    foreach (var p in parts) foreach (var (r, m) in p) d[r] = d.GetValueOrDefault(r) + m;
    return d;
}
int[] FamilyIndex(Dictionary<Irrep, int> inv) => fam.Select(f => inv.GetValueOrDefault(f) - inv.GetValueOrDefault(f.Conj())).ToArray();
Dictionary<Irrep, int> Exotics(Dictionary<Irrep, int> inv)
{
    var d = new Dictionary<Irrep, int>();
    foreach (var (r, m) in NetIndex(inv))
        if (!fam.Contains(r) && !fam.Contains(r.Conj())) d[r] = m;
    return d;
}
int CompleteSets(int[] idx)
{
    if (idx.All(x => x > 0)) return idx.Min();
    if (idx.All(x => x < 0)) return idx.Max();
    return 0;
}

Selection Evaluate(string setId, string[] pieceIds)
{
    var ps = pieceIds.Select(id => cat[id]).ToList();
    var inv12 = SumInv(ps.Select(p => p.Inv12));
    var inv32 = SumInv(ps.Select(p => p.Inv32));
    var raw12 = RawSums(inv12);
    var raw32 = RawSums(inv32);
    var anomalies = weightings.ToDictionary(w => w.Id, w => Weighted(raw12, raw32, w.Gauge, w.Grav));
    var free = anomalies.ToDictionary(kv => kv.Key, kv => AnomalyFree(kv.Value));
    var f12 = FamilyIndex(inv12);
    var f32 = FamilyIndex(inv32);
    var ex12 = Exotics(inv12);
    var ex32 = Exotics(inv32);
    bool chiral = NetIndex(inv12).Count > 0 || NetIndex(inv32).Count > 0;
    bool complete12 = f12.Distinct().Count() == 1 && ex12.Count == 0;
    bool complete32 = f32.Distinct().Count() == 1 && ex32.Count == 0;
    string cls;
    if (!chiral) cls = "non-chiral (vector-like)";
    else if (complete12 && complete32 && f32[0] == 0) cls = "complete spin-1/2 families plus vector-like matter";
    else if (complete12 && complete32) cls = "complete families at spin 1/2 and at spin 3/2 plus vector-like matter";
    else cls = "chiral with incomplete families or unpaired exotics";
    bool has32 = inv32.Count > 0;
    string spinFlag = !has32 ? "spin-1/2 only" : NetIndex(inv32).Count > 0 ? "contains chiral charged spin-3/2 matter" : "contains charged spin-3/2 matter in vector-like pairs";
    return new Selection(setId, pieceIds, inv12, inv32, anomalies, free, chiral, f12, f32, ex12, ex32, complete12, complete32, cls, spinFlag);
}

Dictionary<string, object> SelectionRow(Selection s, bool full)
{
    var d = new Dictionary<string, object>
    {
        ["selection"] = s.Pieces.Length == 0 ? "(empty)" : string.Join(" | ", s.Pieces),
        ["pieceCount"] = s.Pieces.Length,
        ["anomalyFreeByWeighting"] = s.Free,
        ["chiral"] = s.Chiral,
        ["classification"] = s.Classification,
        ["familyIndexSpinHalf"] = s.F12, ["familyIndexSpinThreeHalves"] = s.F32,
        ["completeFamilySetsSpinHalf"] = CompleteSets(s.F12), ["completeFamilySetsSpinThreeHalves"] = CompleteSets(s.F32),
        ["netFamiliesSpinHalfIfComplete"] = s.Complete12 ? (object)s.F12[0] : "n/a",
        ["netFamiliesSpinThreeHalvesIfComplete"] = s.Complete32 ? (object)s.F32[0] : "n/a",
        ["unpairedExoticsSpinHalf"] = Show(s.Ex12), ["unpairedExoticsSpinThreeHalves"] = Show(s.Ex32),
        ["unpairedExoticInternalStatesSpinHalf"] = DimOf(s.Ex12),
        ["spinFlag"] = s.SpinFlag,
        ["spinThreeHalvesNeededForAnomalyCancellation"] = !s.Free["spinThreeHalvesDropped"],
    };
    if (full)
    {
        d["netIndexSpinHalf"] = Show(NetIndex(s.Inv12));
        d["netIndexSpinThreeHalves"] = Show(NetIndex(s.Inv32));
        d["anomalyCoefficientsByWeighting"] = s.Anomalies.ToDictionary(kv => kv.Key, kv => kv.Value.ToDictionary(x => x.Key, x => x.Value.ToString()));
        d["leftHandedSpinHalfInternalStates"] = DimOf(s.Inv12);
        d["leftHandedSpinThreeHalvesInternalStates"] = DimOf(s.Inv32);
        d["positivityFlag"] = "indefinite under Spin(6,4)-invariant kinetic term; definite only with the compact-subgroup form (see kinetic section)";
    }
    return d;
}

var allSelections = new Dictionary<string, List<Selection>>();
var setSummaries = new List<Dictionary<string, object>>();
foreach (var (setId, description, pieceIds) in setDefs)
{
    var list = new List<Selection>();
    for (int mask = 0; mask < 1 << pieceIds.Length; mask++)
        list.Add(Evaluate(setId, Enumerable.Range(0, pieceIds.Length).Where(i => (mask >> i & 1) == 1).Select(i => pieceIds[i]).ToArray()));
    allSelections[setId] = list;
    var hist = list.GroupBy(s => s.Classification).OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.Count());
    var cleanHist = list.Where(s => s.Chiral && s.Complete12 && s.Complete32)
        .GroupBy(s => $"spinHalfFamilies={s.F12[0]},spinThreeHalvesFamilies={s.F32[0]}").OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.Count());
    var absHist = list.Where(s => s.Complete12 && s.Complete32 && s.F32[0] == 0)
        .GroupBy(s => System.Math.Abs(s.F12[0])).OrderBy(g => g.Key).ToDictionary(g => "absK=" + g.Key, g => g.Count());
    var setsHist = list.GroupBy(s => $"completeSetsSpinHalf={CompleteSets(s.F12)}").OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.Count());
    setSummaries.Add(new Dictionary<string, object>
    {
        ["setId"] = setId, ["description"] = description, ["pieces"] = pieceIds, ["selectionCount"] = list.Count,
        ["anomalyFreeCountByWeighting"] = weightings.ToDictionary(w => w.Id, w => list.Count(s => s.Free[w.Id])),
        ["chiralCount"] = list.Count(s => s.Chiral),
        ["anomalyFreeAndChiralCountByWeighting"] = weightings.ToDictionary(w => w.Id, w => list.Count(s => s.Free[w.Id] && s.Chiral)),
        ["classificationHistogram"] = hist,
        ["completeFamiliesPlusVectorLikeBySpin"] = cleanHist,
        ["spinHalfOnlyChiralityCompleteFamiliesByAbsK"] = absHist,
        ["completeFamilySetsContainedInSpinHalfIndexHistogram"] = setsHist,
        ["selectionsNeedingSpinThreeHalvesForAnomalyCancellation"] = list.Count(s => !s.Free["spinThreeHalvesDropped"]),
    });
}
var setI = allSelections["fourteenDimensionalIrreducible"];
var setII = allSelections["fourDimensionalTangentNormal"];
var setIII = allSelections["fullyReducedSectors"];
Selection Find(List<Selection> list, params string[] ids) => list.Single(s => s.Pieces.Length == ids.Length && ids.All(s.Pieces.Contains));
bool CleanHalf(Selection s) => s.Chiral && s.Complete12 && s.Complete32 && s.F32[0] == 0;
bool CleanAny(Selection s) => s.Chiral && s.Complete12 && s.Complete32;

bool allFree = allSelections.Values.All(l => l.All(s => s.Free.Values.All(v => v)));
Check("all-selections-anomaly-free", "computed", allFree,
    $"all {setI.Count} + {setII.Count} + {setIII.Count} selections have vanishing SU(3)^3, SU(2)^2U(1), SU(3)^2U(1), U(1)^3 and gravitational-U(1) coefficients and even SU(2) global parity under every one of the four spin-3/2 weightings (including spin 3/2 dropped altogether): the four-dimensional anomaly conditions select nothing, and no selection needs its spin-3/2 content for cancellation");
Prediction("P5", "every selection is free of all listed four-dimensional anomalies under every spin-3/2 weighting", allFree, $"{allSelections.Values.Sum(l => l.Count(s => s.Free.Values.All(v => v)))} of {allSelections.Values.Sum(l => l.Count)} selections free under all weightings");

// ---- controls from item 6 --------------------------------------------------------------------------
{
    var one = Find(setI, "nu+");
    var pair = Find(setI, "nu+", "nu-");
    bool ok = one.Free.Values.All(v => v) && CleanHalf(one) && one.F12[0] == 1 && !pair.Chiral && pair.F12.All(x => x == 0) && pair.Free.Values.All(v => v);
    Check("control-one-family-k1-family-plus-conjugate-k0", "control", ok,
        $"selection {{nu+}}: anomaly-free, classification '{one.Classification}', k = {one.F12[0]}; selection {{nu+, nu-}}: family + conjugate family, k = 0, classification '{pair.Classification}'");
}
int[] expectedHalfA = { 6, 5, 4, 4, 4 };
var halfA_I = Find(setI, "nu+", "zeta-.gammaTrace", "zeta-.traceless832");
var halfA_II = Find(setII, "nu+", "zeta-.tangent", "zeta-.normal");
var halfA_III = Find(setIII, "nu+", "zeta-.gammaTrace", "zeta-.F", "zeta-.Q", "zeta-.Z");
string crossReference = "phase635 summary not read";
{
    bool ok = halfA_I.F12.SequenceEqual(expectedHalfA) && halfA_II.F12.SequenceEqual(expectedHalfA) && halfA_III.F12.SequenceEqual(expectedHalfA);
    ok &= SameIrreps(halfA_I.Inv12, halfA_II.Inv12) && SameIrreps(halfA_I.Inv12, halfA_III.Inv12) && SameIrreps(halfA_I.Inv32, halfA_II.Inv32) && SameIrreps(halfA_I.Inv32, halfA_III.Inv32);
    Check("control-half-a-index-reproduced", "control", ok,
        $"half A = {{nu+, zeta-}} through all three splittings: spin-1/2 family-type index ({string.Join(",", halfA_I.F12)}) for {string.Join(", ", famNames)} (expected 6,5,4,4,4 from phase629); full spin-1/2 net index = {Show(NetIndex(halfA_I.Inv12))}; spin-3/2 net index = {Show(NetIndex(halfA_I.Inv32))}");
    // cross-reference with the recorded phase635 summary text (same Show format); non-fatal if the file is absent
    string path = Path.Combine("studies", "phase635_effective_chirality_coupling_classification_audit_001", "output", "effective_chirality_coupling_classification_audit_summary.json");
    if (File.Exists(path))
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        string? detail = null;
        foreach (var c in doc.RootElement.GetProperty("checks").EnumerateArray())
            if (c.GetProperty("checkId").GetString() == "phase629-net-index-reproduced-task-statement") detail = c.GetProperty("detail").GetString();
        string want = $"full net index = {Show(NetIndex(halfA_I.Inv12))}; spin-3/2 net index = {Show(NetIndex(halfA_I.Inv32))}";
        bool match = detail != null && detail.Contains(want);
        crossReference = match ? "matches the recorded phase635 summary string exactly" : "does NOT match the recorded phase635 summary string";
        Check("crossreference-phase635-half-a-net-index", "crossReference", match, $"half A net index (spin 1/2 and spin 3/2) compared with the text recorded in the phase635 summary: {crossReference}");
    }
    Prediction("P9", "half A reproduces the phase629 index (6,5,4,4,4) and is not 'k families + vector-like'", halfA_I.F12.SequenceEqual(expectedHalfA) && !CleanAny(halfA_I),
        $"index ({string.Join(",", halfA_I.F12)}); classification '{halfA_I.Classification}'");
}
{
    var sectorIds = setDefs[2].Pieces;
    int dim12 = sectorIds.Sum(id => DimOf(cat[id].Inv12)), dim32 = sectorIds.Sum(id => DimOf(cat[id].Inv32));
    int multiplets = sectorIds.Sum(id => cat[id].Inv12.Values.Sum() + cat[id].Inv32.Values.Sum());
    var fullContent = Find(setIII, sectorIds);
    bool ok = dim12 == 384 && dim32 == 32 && multiplets == 104 && !fullContent.Chiral;
    bool perSector = SameIrreps(cat["nu+"].Inv12, expected16) && SameIrreps(cat["zeta-.gammaTrace"].Inv12, expected16) && SameIrreps(cat["zeta-.F"].Inv12, expected16)
        && SameIrreps(cat["zeta-.Q"].Inv32, ConjAll(expected16)) && cat["zeta-.Q"].Inv12.Count == 0 && DimOf(cat["zeta-.Z"].Inv12) == 144 && cat["zeta-.Z"].Inv32.Count == 0;
    Check("control-phase635-sector-totals-reproduced", "control", ok && perSector,
        $"ten sectors: left-handed spin-1/2 internal dimension {dim12} (expected 384), spin-3/2 {dim32} (expected 32), {multiplets} Standard Model multiplets (expected 104); full content non-chiral: {!fullContent.Chiral}; half A sector by sector: nu+ = 16, gammaTrace(zeta-) = 16, F- = 16, Q- = 16bar at spin 3/2, Z- of internal dimension 144 (as recorded by phase635)");
}

// ---- answers --------------------------------------------------------------------------------------
List<Dictionary<string, object>> Candidates(IEnumerable<Selection> sel) => sel.Select(s => SelectionRow(s, true)).ToList();
var answers = new Dictionary<string, object>();
var perSetAnswers = new List<Dictionary<string, object>>();
foreach (var (setId, _, _) in setDefs)
{
    var list = allSelections[setId];
    var d = new Dictionary<string, object> { ["setId"] = setId };
    foreach (int k in new[] { 1, 2, 3, 4 })
    {
        var spinHalfOnly = list.Where(s => CleanHalf(s) && System.Math.Abs(s.F12[0]) == k).ToList();
        var withRs = list.Where(s => CleanAny(s) && s.F32[0] != 0 && System.Math.Abs(s.F12[0]) == k).ToList();
        d[$"exactly{k}SpinHalfFamiliesRestVectorLikeCount"] = spinHalfOnly.Count;
        d[$"exactly{k}SpinHalfFamiliesRestVectorLike"] = spinHalfOnly.Select(s => string.Join(" | ", s.Pieces)).ToList();
        d[$"exactly{k}SpinHalfFamiliesPlusChiralSpinThreeHalvesFamilyCount"] = withRs.Count;
        d[$"exactly{k}SpinHalfFamiliesPlusChiralSpinThreeHalvesFamily"] = withRs.Select(s => $"{string.Join(" | ", s.Pieces)}  [spin-3/2 families: {s.F32[0]}]").ToList();
    }
    d["zeroSpinHalfFamiliesWithChiralSpinThreeHalvesFamily"] = list.Where(s => CleanAny(s) && s.F12[0] == 0).Select(s => $"{string.Join(" | ", s.Pieces)}  [spin-3/2 families: {s.F32[0]}]").ToList();
    d["maxCompleteFamilySetsInsideAnySpinHalfIndex"] = list.Max(s => System.Math.Abs(CompleteSets(s.F12)));
    perSetAnswers.Add(d);
}
answers["familyCountsBySet"] = perSetAnswers;

// (c) two ordinary families plus a third in a distinguished piece, everything else vector-like
var twoPlusRsSame = new List<Selection>();
var twoPlusRsConj = new List<Selection>();
foreach (var list in new[] { setI, setII, setIII })
    foreach (var s in list)
        if (CleanAny(s) && System.Math.Abs(s.F12[0]) == 2 && s.F32[0] != 0)
        {
            if (System.Math.Sign(s.F12[0]) == System.Math.Sign(s.F32[0])) twoPlusRsSame.Add(s); else twoPlusRsConj.Add(s);
        }
// third family = the F piece (the draft's eq. 12.22 "imposter"): selections of sectors that contain nu+, gammaTrace(zeta-), F-
// (or the conjugate triple) and are exactly three spin-1/2 families plus vector-like matter
var threeWithF = setIII.Where(s => CleanHalf(s) && System.Math.Abs(s.F12[0]) == 3).ToList();
var draftPattern = threeWithF.Where(s => s.F12[0] == 3).ToList();
var draftPatternKeeping832 = draftPattern.Where(s => s.Pieces.Contains("zeta-.Q") && s.Pieces.Contains("zeta-.Z")).ToList();
answers["twoSpinHalfFamiliesPlusSpinThreeHalvesFamilySameHandedness"] = Candidates(twoPlusRsSame);
answers["twoSpinHalfFamiliesPlusSpinThreeHalvesConjugateFamily"] = Candidates(twoPlusRsConj);
answers["threeSpinHalfFamiliesWithThirdInTheFPiece"] = Candidates(threeWithF);
answers["halfA"] = SelectionRow(halfA_I, true);
answers["minimalAnomalyFreeChiralSelections"] = Candidates(new[] { setI, setII }.SelectMany(l => l).Where(s => s.Chiral && s.Pieces.Length == 1));

// Tangent pieces read as gauge-type fields: only the (1,1/2) part is physical, the tangent trace is not counted.
var gaugeTypeRows = new List<Dictionary<string, object>>();
foreach (var s in setII.Where(s => s.Pieces.Any(p => p.EndsWith(".tangent"))))
{
    var translated = s.Pieces.SelectMany(p => p.EndsWith(".tangent") ? new[] { p.Replace(".tangent", ".Q") }
        : p.EndsWith(".normal") ? new[] { p.Replace(".normal", ".Z"), p.Replace(".normal", ".gammaTrace") } : new[] { p }).ToArray();
    var t = Evaluate("gaugeTypeReading", translated);
    gaugeTypeRows.Add(new Dictionary<string, object>
    {
        ["selection"] = string.Join(" | ", s.Pieces), ["classification"] = t.Classification,
        ["familyIndexSpinHalf"] = t.F12, ["familyIndexSpinThreeHalves"] = t.F32, ["unpairedExoticsSpinHalf"] = Show(t.Ex12),
        ["anomalyFreeByWeighting"] = t.Free
    });
}

{
    var cleanI = setI.Where(s => s.Complete12 && s.Complete32 && s.F32[0] == 0).ToList();
    int k0 = cleanI.Count(s => s.F12[0] == 0), k1 = cleanI.Count(s => System.Math.Abs(s.F12[0]) == 1), k2 = cleanI.Count(s => System.Math.Abs(s.F12[0]) == 2), k3 = cleanI.Count(s => System.Math.Abs(s.F12[0]) >= 3);
    int chiralI = setI.Count(s => s.Chiral);
    Prediction("P6", "14-dimensional pieces: complete families + vector-like only for |k| <= 2 with counts k=0:12, |k|=1:16, |k|=2:4; 52 chiral selections",
        k0 == 12 && k1 == 16 && k2 == 4 && k3 == 0 && chiralI == 52, $"k=0: {k0}, |k|=1: {k1}, |k|=2: {k2}, |k|>=3: {k3}; chiral: {chiralI}");
    var cand = Find(setII, "nu+", "zeta-.tangent");
    bool noThreeII = !setII.Any(s => CleanAny(s) && System.Math.Abs(s.F12[0]) >= 3);
    Prediction("P7", "tangent/normal pieces: no selection with three complete spin-1/2 families and the rest vector-like; {nu+, zeta-.tangent} = two spin-1/2 families + one spin-3/2 conjugate family and nothing else",
        noThreeII && CleanAny(cand) && cand.F12[0] == 2 && cand.F32[0] == -1, $"three-family selections: {setII.Count(s => CleanAny(s) && System.Math.Abs(s.F12[0]) >= 3)}; {{nu+, zeta-.tangent}}: spin-1/2 families {cand.F12[0]}, spin-3/2 families {cand.F32[0]}, classification '{cand.Classification}'");
    int p3 = setIII.Count(s => CleanHalf(s) && s.F12[0] == 3), m3 = setIII.Count(s => CleanHalf(s) && s.F12[0] == -3), k4 = setIII.Count(s => CleanAny(s) && System.Math.Abs(s.F12[0]) >= 4);
    Prediction("P8", "sectors: exactly 4 selections with k=+3 (spin-1/2 only chirality), 4 with k=-3, none with |k|=4",
        p3 == 4 && m3 == 4 && k4 == 0, $"k=+3: {p3}, k=-3: {m3}, |k|>=4: {k4}");
    Check("draft-two-plus-one-pattern-needs-partners-from-the-other-half", "computed",
        draftPatternKeeping832.Count == 1 && draftPatternKeeping832[0].Pieces.Contains("zeta+.Q") && draftPatternKeeping832[0].Pieces.Contains("zeta+.Z") && !CleanAny(halfA_I),
        "the draft's pattern (nu and the gamma-trace of zeta as two families, the F piece inside the 832 as the third) as a selection of sectors: half A itself is not 'three families plus vector-like matter' (its Q- is a chiral spin-3/2 16bar and its Z- has unpaired exotics). With the whole of half A kept, the only selection that is exactly three spin-1/2 families with everything else vector-like is: " +
        string.Join(" || ", draftPatternKeeping832.Select(s => string.Join(" | ", s.Pieces))) +
        " - i.e. half A plus the Q and Z sectors of zeta+ from the other half, without that half's nu-, gamma-trace and F. That selection splits the 14-dimensionally irreducible 832+ (and is not a union of tangent/normal pieces either)");
}

// =====================================================================================================
// OUTPUT
// =====================================================================================================
bool kineticIndefinite = sigFull == (32, 32, 0) && sigLUp == (8, 8, 48);
bool threeInIrreducible = setI.Any(s => CleanAny(s) && System.Math.Abs(s.F12[0]) == 3) || setII.Any(s => CleanAny(s) && System.Math.Abs(s.F12[0]) == 3);
bool threeInSectors = setIII.Any(s => CleanHalf(s) && System.Math.Abs(s.F12[0]) == 3);
string terminalStatus = controlFailed
    ? "internal-control-failure"
    : "search-completed-"
      + (allFree ? "every-selection-four-dimensionally-anomaly-free-anomalies-select-nothing" : "anomaly-conditions-select-a-proper-subset")
      + (threeInIrreducible ? "-three-families-among-irreducible-or-tangent-normal-selections" : threeInSectors ? "-three-families-only-by-splitting-the-832" : "-no-three-family-selection")
      + (kineticIndefinite ? "-invariant-kinetic-term-indefinite" : "-invariant-kinetic-term-not-shown-indefinite");

var kinetic = new Dictionary<string, object>
{
    ["basisChoice"] = "time = e6 (square +1), space = f4,f5,f6 (square -1), normal = e0..e5 (positive) and f0..f3 (negative): (1,3) + (6,4) = (7,7)",
    ["invariantKineticFormExistsForComplexHalfSpinor"] = sigFull == (32, 32, 0),
    ["invariantKineticFormExistsForSingleRealHalfSpinor"] = false,
    ["invariantFormIsRealAsItStands"] = allAntisym,
    ["invariantDensitySignatureOnComplexHalfSpinor"] = Sig(sigFull),
    ["invariantDensitySignaturesAllFourteenDirections"] = sigAllDirections.Select(Sig).ToList(),
    ["invariantDensitySignatureOnOneFourDimensionalChirality"] = Sig(sigL),
    ["internalSixteenFormSignature"] = Sig(sigLUp),
    ["blocks"] = blockRows,
    ["su2FactorsVersusSo4ChiralityBlocks"] = su2Rows,
    ["wrongSignComponents"] = "one of the two blocks (4,2,1) [weak doublets: (3,2)_1 and (1,2)_-3] and (4bar,1,2) [weak singlets: (3bar,1)_-4, (3bar,1)_2, (1,1)_6, (1,1)_0] of each 16, whichever sign convention is chosen; the overall sign is free, the relative sign is not",
    ["compactForm"] = new Dictionary<string, object>
    {
        ["form"] = "psi^dagger (i e6 gamma^mu) d_mu psi, mu tangent (Dirac adjoint built with the time generator only)",
        ["densitySignatureOnComplexHalfSpinor"] = "(64,0)",
        ["invariantGeneratorCount"] = invariantPairsT.Count,
        ["invarianceAlgebra"] = "so(1,7) + so(6)",
        ["invariantGeneratorsByClass"] = invByClass.ToDictionary(kv => kv.Key, kv => $"{kv.Value.Invariant}/{kv.Value.Total}"),
        ["existsForSingleRealHalfSpinor"] = true
    },
    ["reducedInvarianceRealForm"] = new Dictionary<string, object>
    {
        ["form"] = "psi^T (C_E Gamma_4 gamma^mu) d_mu psi for one real half-spinor, mu tangent",
        ["invariantGeneratorCount"] = reducedInvariantCount,
        ["invarianceAlgebra"] = "so(1,3) + so(6,4)",
        ["timeDirectionSignatureOnRealHalfSpinor"] = Sig(sigRealReduced)
    },
    ["statement"] = PositivityFlag,
    ["evidence"] = "computed (explicit matrices, exact inertia); proved (elementary): a non-compact generator is anti-Hermitian for the invariant form and Hermitian for the positive form and exchanges the two compact blocks, which forces opposite signs; recalled: a connected non-compact simple group has no non-trivial finite-dimensional unitary representation, so the same holds for the 144-type and spin-3/2 pieces (not separately computed here)"
};

var flags = new Dictionary<string, object>
{
    ["chargedSpinThreeHalves"] = "recalled: a charged spin-3/2 field without a local fermionic gauge symmetry of its own has known consistency problems (acausal propagation in gauge backgrounds, loss of constraints). Every selection flagged 'contains ... spin-3/2' inherits this. No selection here NEEDS spin-3/2 content for anomaly cancellation: every piece cancels by itself.",
    ["positivity"] = PositivityFlag,
    ["complexVersusReal"] = "counting is per real carrier (one real half-spinor = one left-handed 16 = one family with a singlet). A complex half-spinor, which is what the 14-dimensionally invariant kinetic term requires, is two real ones and doubles every family number uniformly: with that kinetic term the family number of every selection is even.",
    ["notADerivation"] = "selections are imposed by hand; nothing in the draft singles one out, and no dynamics, masses or couplings are examined"
};

var opts = new JsonSerializerOptions { WriteIndented = true };
var generatedAt = DateTime.UtcNow.ToString("o");
int passed = checks.Count(c => (bool)c["passed"]);
var common = new Dictionary<string, object>
{
    ["phaseId"] = PhaseId,
    ["generatedAt"] = generatedAt,
    ["terminalStatus"] = terminalStatus,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["scope"] = "our completion attempt in the spirit of the April 2021 draft; not the author's theory; representation bookkeeping and exact linear algebra only; no measured quantity enters",
    ["conventions"] = new Dictionary<string, object>
    {
        ["weights"] = "phase629: so(14,C) weights in doubled units H1..H7; H1..H5 internal, H6,H7 Lorentz; n = 6Y; 16 = even minus-parity",
        ["counting"] = "one left-handed multiplet per conjugate pair of a real carrier",
        ["familySet"] = "(3,2)_1, (3bar,1)_-4, (3bar,1)_2, (1,2)_-3, (1,1)_6 with n = 6Y; the singlet (1,1)_0 is not counted",
        ["familyIndexOrder"] = famNames,
        ["spinThreeHalvesWeightings"] = weightings.Select(w => new Dictionary<string, object> { ["id"] = w.Id, ["description"] = w.Description, ["gaugeWeight"] = w.Gauge, ["gravitationalWeight"] = w.Grav }).ToList()
    },
    ["kinetic"] = kinetic,
    ["selectionSetSummaries"] = setSummaries,
    ["answers"] = answers,
    ["flags"] = flags,
    ["predictions"] = predictions,
    ["checks"] = checks,
    ["checksPassed"] = passed,
    ["checksTotal"] = checks.Count
};
var summary = new Dictionary<string, object>(common);
var full = new Dictionary<string, object>(common)
{
    ["pieces"] = pieceRows,
    ["largerGroupIndexSumsPerPiece"] = largerGroupRows,
    ["tangentPiecesReadAsGaugeTypeFields"] = gaugeTypeRows,
    ["selectionTables"] = new Dictionary<string, object>
    {
        ["fourteenDimensionalIrreducible"] = setI.Select(s => SelectionRow(s, true)).ToList(),
        ["fourDimensionalTangentNormal"] = setII.Select(s => SelectionRow(s, true)).ToList(),
        ["fullyReducedSectors"] = setIII.Select(s => SelectionRow(s, false)).ToList()
    }
};
summary["pieces"] = pieceRows.Select(r => new Dictionary<string, object>
{
    ["pieceId"] = r["pieceId"], ["spinHalfContent"] = r["spinHalfContent"], ["spinThreeHalvesContent"] = r["spinThreeHalvesContent"],
    ["spinHalfNetIndex"] = r["spinHalfNetIndex"], ["spinThreeHalvesNetIndex"] = r["spinThreeHalvesNetIndex"]
}).ToList();
summary["selectionTables"] = new Dictionary<string, object>
{
    ["fourteenDimensionalIrreducible"] = setI.Select(s => SelectionRow(s, false)).ToList(),
    ["fourDimensionalTangentNormal"] = setII.Select(s => SelectionRow(s, false)).ToList(),
    ["fullyReducedSectors"] = "1024 rows: see the full output file"
};

string outDir = Path.Combine("studies", "phase638_four_dimensional_chiral_content_completion_search_001", "output");
Directory.CreateDirectory(outDir);
File.WriteAllText(Path.Combine(outDir, "four_dimensional_chiral_content_completion_search.json"), JsonSerializer.Serialize(full, opts));
File.WriteAllText(Path.Combine(outDir, "four_dimensional_chiral_content_completion_search_summary.json"), JsonSerializer.Serialize(summary, opts));

foreach (var c in checks.Where(c => !(bool)c["passed"])) Console.WriteLine($"NOT PASSED [{c["kind"]}] {c["checkId"]}: {c["detail"]}");
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
return controlFailed ? 2 : 0;

public sealed record Piece(string Id, string Description, int Dim, Dictionary<Irrep, int> Inv12, Dictionary<Irrep, int> Inv32, Dictionary<string, int> W12, Dictionary<string, int> W32);

public sealed record Selection(string SetId, string[] Pieces, Dictionary<Irrep, int> Inv12, Dictionary<Irrep, int> Inv32,
    Dictionary<string, Dictionary<string, BigInteger>> Anomalies, Dictionary<string, bool> Free, bool Chiral,
    int[] F12, int[] F32, Dictionary<Irrep, int> Ex12, Dictionary<Irrep, int> Ex32, bool Complete12, bool Complete32,
    string Classification, string SpinFlag);
