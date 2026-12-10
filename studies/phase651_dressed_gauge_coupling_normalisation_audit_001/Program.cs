using System.Diagnostics;
using System.Text.Json;
using Phase633;
using Phase639;
using Phase640;
using Phase651;

// Phase651: dressed gauge-coupling normalisation audit.
// Our construction "in the spirit of" the April 2021 draft; not the author's theory.
// Exact rational arithmetic only. No measured value appears anywhere. Every number is a tree-level
// group-theory value at the symmetric point of OUR construction.

const string PhaseId = "phase651-dressed-gauge-coupling-normalisation-audit";
var sw = Stopwatch.StartNew();
string studyDir = FindStudyDir();
string outputDir = Path.Combine(studyDir, "output");
Directory.CreateDirectory(outputDir);

var checks = new List<(string Id, bool Passed, string Detail)>();
var predictions = new List<(string Id, bool Held, string Observed)>();
var tables = new Dictionary<string, object?>();
void Check(string id, bool passed, string detail)
{
    checks.Add((id, passed, detail));
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}
void Predict(string id, bool held, string observed)
{
    predictions.Add((id, held, observed));
    Console.WriteLine($"prediction {id}: {(held ? "HELD" : "REFUTED")} - {observed}");
}
static Fr F(long n, long d = 1) => Fr.Of(n, d);
static string S(Fr v) => v.ToString();
static string Row(IEnumerable<Fr> v) => "(" + string.Join(", ", v.Select(S)) + ")";

// ------------------------------------------------------------------ setup
var m = new CosetModel(6, 4);
var ad = new Adapted(m);
var eta = m.EtaM;
const int D = Adapted.Dim;

{
    var rng0 = new Rng(11);
    bool recon = true;
    for (int t = 0; t < 4; t++)
    {
        var x = m.RandomAlgebra(rng0, 5, 3);
        recon &= m.InAlgebra(x) && Mx.Eq(ad.FromCoords(ad.Coords(x)), x);
    }
    bool inAlg = ad.Basis.All(m.InAlgebra);
    int rank = Mx.Rank(ad.Basis);
    Check("adapted-basis-exact", recon && inAlg && rank == 45,
        $"adapted basis so(6)[15] + su(2)_L[3] + su(2)_R[3] + p[24]: all in so(6,4): {inAlg}; rank {rank}; closed-form coordinates reconstruct 4 random elements: {recon}");
}

var so6 = ad.Basis.Take(15).ToList();
var su2L = ad.Basis.Skip(15).Take(3).ToList();
var su2R = ad.Basis.Skip(18).Take(3).ToList();
var pBasis = ad.Basis.Skip(21).ToList();
var kBasis = ad.Basis.Take(21).ToList();

// phase641 conventions
var J6 = Mx.Lin((Fr.One, Adapted.L(0, 1)), (Fr.One, Adapted.L(2, 3)), (Fr.One, Adapted.L(4, 5)));
var J4 = Mx.Sub(Adapted.L(6, 7), Adapted.L(8, 9));
var t3L = Mx.Scale(F(1, 2), Mx.Add(Adapted.L(6, 7), Adapted.L(8, 9)));
var t3R = Mx.Scale(F(1, 2), Mx.Sub(Adapted.L(6, 7), Adapted.L(8, 9)));
var tBL = Mx.Scale(F(-2, 3), J6);                       // B-L
var yGen = Mx.Add(Mx.Scale(F(1, 2), tBL), t3R);         // Y = (B-L)/2 + T_3R, Q = T_3L + Y
var su3 = Mx.Derived(Mx.Centralizer(so6, new[] { J6 }));
var tc3 = Mx.Scale(F(1, 2), Mx.Sub(Adapted.L(0, 1), Adapted.L(2, 3)));   // diag(1/2,-1/2,0) on the triplet
var tc1 = Mx.Scale(F(1, 2), Mx.Add(Adapted.L(0, 2), Adapted.L(1, 3)));   // off-diagonal generator
var hBasis = su3.Concat(su2L).Append(yGen).ToList();
var hPrime = su3.Concat(su2L).Append(t3R).Append(tBL).ToList();

// ------------------------------------------------------------------ 0. the Standard Model subalgebra, tied to phase641/633
{
    // v0 = Re[(e0+ie1)(e2+ie3)(e4+ie5)(e6+ie7)(e8-ie9)]
    var v0 = new Dictionary<int, Fr>();
    for (int c = 0; c < 32; c++)
    {
        int ones = System.Numerics.BitOperations.PopCount((uint)c);
        if (ones % 2 != 0) continue;
        int mask = 0;
        for (int k = 0; k < 5; k++) mask |= 1 << (2 * k + ((c >> k) & 1));
        int sign = ones % 4 == 0 ? 1 : -1;
        if (((c >> 4) & 1) == 1) sign = -sign;
        v0[mask] = sign;
    }
    Fr[] Vec(Dictionary<int, Fr> f)
    {
        var r = new Fr[1024];
        for (int i = 0; i < 1024; i++) r[i] = Fr.Zero;
        foreach (var (k, v) in f) r[k] = v;
        return r;
    }
    var stab = Mx.Where(kBasis, x => Vec(Ext.Act(x, v0)));
    bool same = Mx.SameSpan(stab, hBasis);
    bool yForm = Mx.Eq(yGen, Mx.Scale(F(-1, 6), Mx.Sub(Mx.Scale(F(2), J6), Mx.Scale(F(3), J4))));
    bool lCommutesJ4 = su2L.All(x => Mx.IsZero(Mx.Comm(x, J4)));
    bool yCentral = hBasis.All(x => Mx.IsZero(Mx.Comm(x, yGen)));
    bool colourIn = Mx.Contains(su3, tc3) && Mx.Contains(su3, tc1);
    Check("standard-model-subalgebra-is-phase641-stabiliser",
        v0.Count == 16 && stab.Count == 12 && same && yForm && lCommutesJ4 && yCentral && su3.Count == 8 && colourIn,
        $"v0 = Re Omega (16 terms): stabiliser in k has dimension {stab.Count}, equal to su(3)[{su3.Count}] + su(2)_L[3] + <Y>: {same}; Y = -(2 J6 - 3 J4)/6 = (B-L)/2 + T_3R: {yForm}; su(2)_L commutes with J4: {lCommutesJ4}; Y central in h: {yCentral}; the two colour generators used below lie in su(3): {colourIn}");
}

// ------------------------------------------------------------------ 1. forms at the base point
Fr[,] G1 = ad.Gram((x, y) => Forms.I1(eta, x, y));
Fr[,] G2 = ad.Gram(Forms.I2);
Fr[,] G3 = ad.Gram((x, y) => Forms.I3(eta, x, y));
Fr[,] G4 = ad.Gram((x, y) => Forms.I4(m.Omega0, eta, x, y));
// block forms, normalised so that F_i(T,T) = 1 for T with -tr_10(T^2) = 1 (isospin 1/2 on a doublet)
var blockForms = Enumerable.Range(0, 4).Select(b => Adapted.BlockPart(G1, b)).ToArray();
var blockFlat = blockForms.Select(Mx.Flat).ToList();

{
    // phase640's form reproduced
    var linked = m.GramAd0;
    bool sameFormula = true;
    for (int a = 0; a < D && sameFormula; a++)
        for (int b = 0; b < D; b++)
            if (!(linked[a, b] - Forms.I1(eta, m.Basis[a], m.Basis[b])).IsZero) { sameFormula = false; break; }
    var i1 = Mx.Inertia(G1);
    var i2 = Mx.Inertia(G2);
    // Killing form and Cartan involution
    bool killing = true, cartan = true;
    for (int a = 0; a < D; a++)
        for (int b = 0; b < D; b++)
        {
            var kil = Lx.TrMul(ad.AdB[a], ad.AdB[b]);
            killing &= (kil - F(8) * Lx.TrMul(ad.Basis[a], ad.Basis[b])).IsZero;
            var thetaY = Q.Mul3(eta, ad.Basis[b], eta);
            var kilTheta = F(8) * Lx.TrMul(ad.Basis[a], thetaY);
            cartan &= (G1[a, b] + kilTheta / F(8)).IsZero;
        }
    bool sum = Mx.Eq(G1, Mx.Lin((Fr.One, blockForms[0]), (Fr.One, blockForms[1]), (Fr.One, blockForms[2]), (Fr.One, blockForms[3])));
    Check("phase640-form-reproduced-at-vacuum",
        sameFormula && i1 == (45, 0, 0) && i2 == (21, 24, 0) && killing && cartan && sum,
        $"linked phase640 GramAd0 equals -tr(X sigma0 Y sigma0): {sameFormula}; inertia {Q.I3(i1)}; invariant form -tr(XY) inertia {Q.I3(i2)}; Killing form = 8 tr(XY): {killing}; M_ad(phi0) = -B(X, theta Y)/8 (Cartan-involution form): {cartan}; it is the member (1,1,1,1) of the block family, no cross terms: {sum}");
    Predict("P3", sameFormula && i1 == (45, 0, 0) && i2 == (21, 24, 0) && cartan && sum, $"single form B_theta, inertia {Q.I3(i1)}; invariant form {Q.I3(i2)}");
}

// K-invariant symmetric forms, block by block
var (kTable, kTotal) = Rep.BlockTable(ad, kBasis);
{
    bool stable = kBasis.Select(ad.AdOf).All(a => Adapted.Blocks.All(b => Adapted.BlockStable(a, b.Start, b.Count)));
    var expect = new[,] { { 1, 0, 0, 0 }, { 0, 1, 0, 0 }, { 0, 0, 1, 0 }, { 0, 0, 0, 1 } };
    bool ok = stable && kTotal == 4;
    for (int u = 0; u < 4; u++) for (int v = 0; v < 4; v++) ok &= kTable[u, v] == expect[u, v];
    // so(4) as one block
    var so4 = su2L.Concat(su2R).ToList();
    var so4Rep = Rep.On(so4, so4);
    int so4Forms = Rep.SymmetricForms(so4Rep);
    // Killing-type and dual (epsilon) pairing on so(4) in terms of the two su(2) forms
    var kap = Q.Coords(blockFlat, Mx.Flat(Mx.Add(blockForms[1], blockForms[2])));
    var g4c = Q.Coords(blockFlat, Mx.Flat(G4));
    bool dualInSpan = g4c is not null && g4c[0].IsZero && g4c[3].IsZero && !g4c[1].IsZero && (g4c[1] + g4c[2]).IsZero;
    tables["kInvariantFormBlockTable"] = BlockTableRows(kTable);
    Check("k-invariant-symmetric-forms-on-so64", ok && so4Forms == 2 && dualInSpan,
        $"blocks stable under k: {stable}; invariant pairings [so(6), su(2)_L, su(2)_R, p]: diagonal {kTable[0, 0]},{kTable[1, 1]},{kTable[2, 2]},{kTable[3, 3]}, all cross counts 0: {ok}; total {kTotal}. so(4) as one block: {so4Forms} forms; the dual (epsilon) pairing on so(4) has block coordinates {Row(g4c ?? [])} = a multiple of (su(2)_L form - su(2)_R form): no additional parity-odd form: {dualInSpan}");
    Predict("P1", ok && so4Forms == 2 && dualInSpan, $"dimension {kTotal} = 1+1+1+1, no cross terms; so(4): {so4Forms}; dual pairing in span");
}

// the four explicit covariant constructions span the K-invariant space
Fr[][] covCoords;
{
    var grams = new[] { G1, G2, G3, G4 };
    var names = new[] { "I1 = -tr(F sigma F sigma)", "I2 = -tr(F F)", "I3 = -tr(F sigma F)", "I4 = Omega^{abcd}(eta F)_ab (eta F)_cd" };
    var coords = grams.Select(g => Q.Coords(blockFlat, Mx.Flat(g))).ToArray();
    bool inSpan = coords.All(c => c is not null);
    covCoords = coords.Select(c => c ?? new Fr[4]).ToArray();
    int rank = inSpan ? Mx.Rank(covCoords) : -1;
    bool sym = grams.All(Q.IsSymmetric);
    bool kInv = true;
    foreach (var x in kBasis)
    {
        var a = ad.AdOf(x);
        foreach (var g in grams) kInv &= Mx.IsZero(Mx.Add(Mx.Mul(Mx.T(a), g), Mx.Mul(g, a)));
    }
    tables["covariantConstructions"] = Enumerable.Range(0, 4).Select(i => new Dictionary<string, object?>
    {
        ["expression"] = names[i],
        ["blockCoordinates_so6_su2L_su2R_p"] = covCoords[i].Select(S).ToArray(),
    }).ToArray();
    Check("four-covariant-constructions-span-k-invariant-forms", inSpan && rank == 4 && sym && kInv,
        $"base-point Gram matrices of I1..I4 are symmetric: {sym}, k-invariant: {kInv}; block coordinates (so(6), su(2)_L, su(2)_R, p): I1 {Row(covCoords[0])}, I2 {Row(covCoords[1])}, I3 {Row(covCoords[2])}, I4 {Row(covCoords[3])}; rank {rank} of 4");
}

// covariance at sampled group elements (so each block coefficient is a separately so(6,4)-invariant kinetic term)
int covariancePoints = 0;
{
    var rng = new Rng(651);
    var gs = new List<(string Name, Fr[,] G)>
    {
        ("Cayley(generic)", Q.Cayley(m.RandomAlgebra(rng, 3, 4))),
        ("Cayley(non-compact)", Q.Cayley(m.RandomAlgebra(rng, 2, 5, nonCompactOnly: true))),
    };
    gs.Add(("product", Mx.Mul(gs[0].G, gs[1].G)));
    bool all = true, teeth = false, positive = true;
    var notes = new List<string>();
    foreach (var (name, g) in gs)
    {
        bool inGroup = m.InGroup(g);
        var gi = Lx.Inverse(g);
        var sigma = Q.Mul3(g, eta, gi);
        var omega = m.OmegaAt(g);
        bool moved = !Mx.Eq(sigma, eta);
        var moved45 = ad.Basis.Select(x => Q.Mul3(g, x, gi)).ToArray();
        var ok = new bool[4];
        var frozenFails = new bool[1];
        var results = new bool[D];
        var frozen = new bool[D];
        Parallel.For(0, D, new ParallelOptions { MaxDegreeOfParallelism = 4 }, a =>
        {
            bool r = true, fz = false;
            for (int b = a; b < D; b++)
            {
                var xa = moved45[a]; var xb = moved45[b];
                r &= (Forms.I1(sigma, xa, xb) - G1[a, b]).IsZero;
                r &= (Forms.I2(xa, xb) - G2[a, b]).IsZero;
                r &= (Forms.I3(sigma, xa, xb) - G3[a, b]).IsZero;
                r &= (Forms.I4(omega, eta, xa, xb) - G4[a, b]).IsZero;
                fz |= !(Forms.I1(eta, xa, xb) - G1[a, b]).IsZero;
            }
            results[a] = r; frozen[a] = fz;
        });
        bool cov = results.All(v => v);
        bool tooth = frozen.Any(v => v);
        var inert = Mx.Inertia(ad.Gram((x, y) => Forms.I1(sigma, x, y)));
        positive &= inert == (45, 0, 0);
        all &= inGroup && moved && cov;
        teeth |= tooth;
        covariancePoints++;
        notes.Add($"{name}: in SO(6,4) {inGroup}, non-base point {moved}, I1..I4 covariant on all 1035 pairs {cov}, frozen form fails {tooth}, dressed inertia {Q.I3(inert)}");
    }
    Check("covariant-constructions-are-so64-invariant-at-sampled-points", all && teeth && positive,
        "I_i(g.phi0)(gXg^-1, gYg^-1) = I_i(phi0)(X,Y), sampled exact rational group elements: " + string.Join("; ", notes));
}

// the disconnected element
int formsWithExchange;
{
    var r = Mx.Id(10);
    r[0, 0] = -Fr.One; r[6, 6] = -Fr.One;
    bool inGroup = m.InGroup(r) && Q.Det(r) == Fr.One;
    bool fixesSigma = Mx.Eq(Q.Mul3(r, eta, r), eta);
    var omegaR = m.OmegaAt(r);
    var negOmega = m.Omega0.ToDictionary(kv => kv.Key, kv => -kv.Value);
    bool flipsOmega = Ext.Eq(omegaR, negOmega);
    var perm = new Fr[4][];
    bool inSpan = true;
    for (int b = 0; b < 4; b++)
    {
        var moved = ad.Gram((x, y) => Adapted.Bil(blockForms[b], ad.Coords(Q.Mul3(r, x, r)), ad.Coords(Q.Mul3(r, y, r))));
        var c = Q.Coords(blockFlat, Mx.Flat(moved));
        inSpan &= c is not null;
        perm[b] = c ?? new Fr[4];
    }
    // invariant subspace of the induced action on the 4-dimensional space
    var rows = new List<Fr[]>();
    for (int b = 0; b < 4; b++)
    {
        var row = new Fr[4];
        for (int c = 0; c < 4; c++) row[c] = perm[c][b] - (b == c ? Fr.One : Fr.Zero);
        rows.Add(row);
    }
    formsWithExchange = Mx.NullSpace(rows, 4).Count;
    bool swaps = inSpan && Row(perm[0]) == "(1, 0, 0, 0)" && Row(perm[1]) == "(0, 0, 1, 0)" && Row(perm[2]) == "(0, 1, 0, 0)" && Row(perm[3]) == "(0, 0, 0, 1)";
    Check("disconnected-stabiliser-element-exchanges-su2-forms", inGroup && fixesSigma && flipsOmega && swaps && formsWithExchange == 3,
        $"r = reflection in e0 and e6: in SO(6,4) with det +1: {inGroup}; fixes the involution sigma0 (same coset point of SO(6,4)/S(O(6)xO(4))): {fixesSigma}; reverses the four-form omega0: {flipsOmega}; induced action on block forms: so(6) -> {Row(perm[0])}, su(2)_L -> {Row(perm[1])}, su(2)_R -> {Row(perm[2])}, p -> {Row(perm[3])}; forms invariant under k and r: {formsWithExchange}");
    Predict("P2", formsWithExchange == 3 && swaps, $"{formsWithExchange} forms once the exchange element is imposed");
}

// the construction's own spinor dressing already depends on the four-form (orientation), not on the involution alone
{
    int mask = (1 << 0) | (1 << 6);
    var sEl = m.GammaProduct(mask);
    bool involutive = sEl.Mul(sEl).Eq(CM.Id(sEl.N));
    var image = m.VectorImage(sEl, sEl);
    var r = Mx.Id(10);
    r[0, 0] = -Fr.One; r[6, 6] = -Fr.One;
    bool coversR = image is not null && Mx.Eq(image, r);
    bool preserves16 = sEl.Preserves(m.PlusIdx);
    var ms0 = m.SpinorFormFromForm(m.Omega0);
    var congruent = sEl.Dagger().Mul(ms0).Mul(sEl);          // S^-dagger M_S S^-1 with S^-1 = S
    var fromForm = m.SpinorFormFromForm(m.OmegaAt(r));       // the phase640 formula evaluated on r.omega0
    bool congruentIsSame = congruent.Eq(ms0);
    bool congruentIsMinus = congruent.Eq(ms0.Scale(-Fr.One));
    bool formulaIsMinus = fromForm.Eq(ms0.Scale(-Fr.One));
    var inert = ms0.Restrict(m.PlusIdx).Inertia();
    bool equivariantUnderR = fromForm.Eq(congruent);
    tables["spinorDressingUnderExchangeElement"] = new Dictionary<string, object?>
    {
        ["spinLift"] = "S = gamma_0 gamma_6 (even, preserves the 16)",
        ["congruenceTransformEqualsBaseForm"] = congruentIsSame,
        ["congruenceTransformEqualsMinusBaseForm"] = congruentIsMinus,
        ["phase640FormulaOnReversedFourFormEqualsMinusBaseForm"] = formulaIsMinus,
        ["phase640SpinorFormEquivariantUnderExchangeElement"] = equivariantUnderR,
    };
    Check("spinor-dressing-depends-on-orientation", involutive && coversR && preserves16 && inert == (16, 0, 0) && formulaIsMinus && (congruentIsSame || congruentIsMinus),
        $"S = gamma_0 gamma_6: S^2 = 1: {involutive}; vector image is the exchange element r: {coversR}; preserves the 16: {preserves16}; base spinor form inertia on the 16 {Q.I3(inert)}; congruence transform S^-dagger M_S S^-1 equals +M_S: {congruentIsSame}, equals -M_S: {congruentIsMinus}; phase640's formula M_S = B_S Theta(omega) on the reversed four-form equals -M_S: {formulaIsMinus}; so the spinor dressing as built is equivariant under r: {equivariantUnderR}");
}

// the only so(6,4)-invariant member
int gInvariantDim;
Fr[] gInvariantMember;
{
    var rows = new List<Fr[]>();
    foreach (var x in pBasis)
    {
        var a = ad.AdOf(x);
        var parts = blockForms.Select(f => Mx.Flat(Mx.Add(Mx.Mul(Mx.T(a), f), Mx.Mul(f, a)))).ToArray();
        for (int e = 0; e < D * D; e++)
        {
            var row = new[] { parts[0][e], parts[1][e], parts[2][e], parts[3][e] };
            if (row.Any(v => !v.IsZero)) rows.Add(row);
        }
    }
    var ns = Mx.NullSpace(rows, 4);
    gInvariantDim = ns.Count;
    gInvariantMember = ns.Count == 1 ? ns[0].Select(v => v / ns[0][0]).ToArray() : [];
    bool ok = gInvariantDim == 1 && Row(gInvariantMember) == "(1, 1, 1, -1)";
    Check("unique-so64-invariant-member-of-the-family", ok,
        $"members of the 4-parameter block family invariant under all 24 non-compact generators with the coset field frozen: dimension {gInvariantDim}, direction {Row(gInvariantMember)} = the undressed form -tr(XY) (indefinite)");
}
{
    bool p4 = covCoords.Length == 4 && Mx.Rank(covCoords) == 4 && covariancePoints == 3;
    Predict("P4", p4, "four explicit covariant expressions span the 4-dimensional space; block normalisations are independent invariant couplings (3 for the massless compact vectors + 1 for the 24)");
    Predict("P9", kTotal == 4 && gInvariantDim == 1, $"parity-odd terms: {kTotal} k-invariant forms, {gInvariantDim} field-independent combination (total derivative), {kTotal - gInvariantDim} field-dependent");
}

// ------------------------------------------------------------------ 3. embedding indices
Fr Tr10(Fr[,] x) => -Lx.TrMul(x, x);
CM Rho16(Fr[,] x)
{
    var rho = m.Rho(x);
    if (!rho.Preserves(m.PlusIdx)) throw new InvalidOperationException("half-spinor not preserved");
    return rho.Restrict(m.PlusIdx);
}
Fr Tr16(Fr[,] x) { var r = Rho16(x); var (re, im) = r.Mul(r).Tr(); if (!im.IsZero) throw new InvalidOperationException("complex trace"); return -re; }
Fr Tr45(Fr[,] x) { var a = ad.AdOf(x); return -Lx.TrMul(a, a); }

var idx10 = new[] { Tr10(t3L), Tr10(yGen), Tr10(tc3), Tr10(tc1) };
var idx16 = new[] { Tr16(t3L), Tr16(yGen), Tr16(tc3), Tr16(tc1) };
var idx45 = new[] { Tr45(t3L), Tr45(yGen), Tr45(tc3), Tr45(tc1) };
{
    bool ok10 = Row(idx10) == "(1, 5/3, 1, 1)";
    bool ok16 = Row(idx16) == "(2, 10/3, 2, 2)";
    bool ok45 = Row(idx45) == "(8, 40/3, 8, 8)";
    bool prop = Enumerable.Range(0, 4).All(i => (idx16[i] - F(2) * idx10[i]).IsZero && (idx45[i] - F(8) * idx10[i]).IsZero);
    tables["embeddingIndices"] = new Dictionary<string, object?>
    {
        ["generators"] = new[] { "T_3L", "Y", "T_colour (diagonal)", "T_colour (off-diagonal)" },
        ["vector10"] = idx10.Select(S).ToArray(),
        ["halfSpinor16"] = idx16.Select(S).ToArray(),
        ["adjoint45"] = idx45.Select(S).ToArray(),
        ["commonFactors"] = "16 = 2 x 10, 45 = 8 x 10 (Dynkin-index ratios)",
        ["ratioYtoT3"] = S(idx10[1] / idx10[0]),
    };
    Check("embedding-indices-10-16-45", ok10 && ok16 && ok45 && prop,
        $"-tr(T^2) for (T_3L, Y, T_colour diag, T_colour off-diag): vector 10 {Row(idx10)}; half-spinor 16 {Row(idx16)}; adjoint 45 {Row(idx45)}; proportional with factors 2 and 8: {prop}");
    Predict("P5", ok10 && ok16 && ok45, $"10: {Row(idx10.Take(3))}; 16: {Row(idx16.Take(3))}; 45: {Row(idx45.Take(3))}");
}

// charge tables: explicit spinor weights against the linked phase643 and phase629 tables
Fr sumT3sq, sumYsq, sumQsq;
{
    Fr Charge(CM r, int i)
    {
        if (!r.Re[i, i].IsZero) throw new InvalidOperationException("Cartan generator not anti-Hermitian diagonal");
        return r.Im[i, i];
    }
    var r3 = Rho16(t3L); var ry = Rho16(yGen); var rb = Rho16(tBL);
    bool diag = true;
    for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++)
            if (i != j) diag &= r3.Re[i, j].IsZero && r3.Im[i, j].IsZero && ry.Re[i, j].IsZero && ry.Im[i, j].IsZero;
    string Multi(IEnumerable<(Fr a, Fr b, Fr c)> rows) => string.Join(";", rows.Select(t => $"{t.a},{t.b},{t.c}").OrderBy(s => s, StringComparer.Ordinal));
    var table643 = Multi(Phase643.Cl.States.Select(s => (s.T3L, s.Y, s.BmL)));
    var plus = Multi(Enumerable.Range(0, 16).Select(i => (Charge(r3, i), Charge(ry, i), Charge(rb, i))));
    var minus = Multi(Enumerable.Range(0, 16).Select(i => (-Charge(r3, i), -Charge(ry, i), -Charge(rb, i))));
    string sign = plus == table643 ? "rho = +i x charge" : minus == table643 ? "rho = -i x charge" : "NO MATCH";
    // phase643 table sums
    sumT3sq = Fr.Zero; sumYsq = Fr.Zero; sumQsq = Fr.Zero;
    bool qOk = true;
    foreach (var s in Phase643.Cl.States)
    {
        sumT3sq += s.T3L * s.T3L; sumYsq += s.Y * s.Y; sumQsq += s.Q * s.Q;
        qOk &= (s.Q - s.T3L - s.Y).IsZero;
    }
    // phase629 weight table (n = 6Y, t = 2 T_3)
    var conv = new Phase629.Convention();
    Fr s629T = Fr.Zero, s629Y = Fr.Zero, v629T = Fr.Zero, v629Y = Fr.Zero;
    foreach (var (key, mult) in Phase629.Alg.Spinor([0, 1, 2, 3, 4], 0))
    {
        var pr = Phase629.Alg.Project(Phase629.Alg.Parse(key), conv);
        s629T += F(mult) * F(pr.T, 2) * F(pr.T, 2); s629Y += F(mult) * F(pr.N, 6) * F(pr.N, 6);
    }
    foreach (var (key, mult) in Phase629.Alg.Vector([0, 1, 2, 3, 4]))
    {
        var pr = Phase629.Alg.Project(Phase629.Alg.Parse(key), conv);
        v629T += F(mult) * F(pr.T, 2) * F(pr.T, 2); v629Y += F(mult) * F(pr.N, 6) * F(pr.N, 6);
    }
    bool sums = S(sumT3sq) == "2" && S(sumYsq) == "10/3" && S(sumQsq) == "16/3" && S(s629T) == "2" && S(s629Y) == "10/3" && S(v629T) == "1" && S(v629Y) == "5/3";
    bool agree = (sumT3sq - idx16[0]).IsZero && (sumYsq - idx16[1]).IsZero;
    tables["familyChargeSums"] = new Dictionary<string, object?>
    {
        ["phase643Table_sumT3Lsq_sumYsq_sumQsq"] = new[] { S(sumT3sq), S(sumYsq), S(sumQsq) },
        ["phase629Weights16_sumT3sq_sumYsq"] = new[] { S(s629T), S(s629Y) },
        ["phase629Weights10_sumT3sq_sumYsq"] = new[] { S(v629T), S(v629Y) },
        ["ratioSumYsqOverSumT3sq"] = S(sumYsq / sumT3sq),
        ["sumT3sqOverSumQsq"] = S(sumT3sq / sumQsq),
        ["explicitSpinorSignConvention"] = sign,
    };
    Check("control-family-charge-sums-five-thirds", diag && sign != "NO MATCH" && qOk && sums && agree && S(sumYsq / sumT3sq) == "5/3",
        $"explicit 16 of the linked phase640 spinor: Cartan generators diagonal: {diag}; (T_3L, Y, B-L) multiset equals the linked phase643 state table ({sign}); Q = T_3L + Y on all 16 states: {qOk}; phase643 table: sum T_3L^2 = {S(sumT3sq)}, sum Y^2 = {S(sumYsq)}, sum Q^2 = {S(sumQsq)}; phase629 weights: 16: {S(s629T)}, {S(s629Y)}; 10: {S(v629T)}, {S(v629Y)}; ratio sum Y^2 / sum T_3^2 = {S(sumYsq / sumT3sq)} (known answer 5/3); equal to the matrix traces: {agree}");
}

// ------------------------------------------------------------------ 3b. couplings from block normalisations
var uY = ad.Coords(yGen);
var u3L = ad.Coords(t3L);
var uC = ad.Coords(tc3);
var u3R = ad.Coords(t3R);
var uBL = ad.Coords(tBL);
var yOn = blockForms.Select(f => Adapted.Bil(f, uY, uY)).ToArray();     // (so6, L, R, p) components of 1/g'^2
var lOn = blockForms.Select(f => Adapted.Bil(f, u3L, u3L)).ToArray();
var cOn = blockForms.Select(f => Adapted.Bil(f, uC, uC)).ToArray();
Fr aR = yOn[2], b6 = yOn[0];
Fr Sin2(Fr c6, Fr cL, Fr cR) => cL / (cL + aR * cR + b6 * c6);
{
    bool norm = Row(lOn) == "(0, 1, 0, 0)" && Row(cOn) == "(1, 0, 0, 0)" && Row(yOn) == "(2/3, 0, 1, 0)";
    // decomposition Y = a T_3R + b (B-L)
    var yDecomp = Mx.Eq(yGen, Mx.Add(t3R, Mx.Scale(F(1, 2), tBL)));
    var blHalf = Mx.Scale(F(1, 2), tBL);
    Fr blHalfNorm = Tr10(blHalf), t3RNorm = Tr10(t3R);
    // direct evaluation with a general member of the family at rational sample points
    var samples = new[] { (F(1), F(1), F(1), F(1)), (F(2), F(3), F(5), F(7)), (F(7, 3), F(1, 2), F(4), F(9, 5)), (F(1, 5), F(11), F(2, 7), F(3)) };
    bool formula = true, cpIndependent = true, sin2ok = true;
    foreach (var (c6, cL, cR, cp) in samples)
    {
        var g = Mx.Lin((c6, blockForms[0]), (cL, blockForms[1]), (cR, blockForms[2]), (cp, blockForms[3]));
        var g2 = Mx.Lin((c6, blockForms[0]), (cL, blockForms[1]), (cR, blockForms[2]), (cp + F(5), blockForms[3]));
        var invGp = Adapted.Bil(g, uY, uY);
        var invG2 = Adapted.Bil(g, u3L, u3L);
        var invG3 = Adapted.Bil(g, uC, uC);
        formula &= (invGp - (cR + F(2, 3) * c6)).IsZero && (invG2 - cL).IsZero && (invG3 - c6).IsZero;
        // sin^2 = g'^2/(g^2+g'^2) with g^2 = 1/invG2, g'^2 = 1/invGp
        var s2 = (Fr.One / invGp) / (Fr.One / invG2 + Fr.One / invGp);
        sin2ok &= (s2 - Sin2(c6, cL, cR)).IsZero && (s2 - cL / (cL + cR + F(2, 3) * c6)).IsZero;
        // massless-sector entries do not depend on the p coefficient
        for (int a = 0; a < 21; a++) for (int b = 0; b < 21; b++) cpIndependent &= (g[a, b] - g2[a, b]).IsZero;
        for (int a = 0; a < 21; a++) for (int b = 21; b < D; b++) cpIndependent &= g[a, b].IsZero;
    }
    var symmetric = Sin2(F(1), F(1), F(1));
    var hyperNorm = (aR + b6);   // g_1^2 = hyperNorm * g'^2 at equal block couplings
    tables["couplingFormulas"] = new Dictionary<string, object?>
    {
        ["convention"] = "L = -(1/4) sum_i c_i F_i(F,F), connection D = d + A, F_i = block of -tr_10(XY); a generator T with -tr_10(T^2) = 1 (isospin 1/2 on a doublet) has coupling g_i^2 = 1/c_i",
        ["hyperchargeDecomposition"] = "Y = T_3R + (1/2)(B-L), T_3R in su(2)_R, B-L in so(6)",
        ["normOfT3R"] = S(t3RNorm),
        ["normOfHalfBminusL"] = S(blHalfNorm),
        ["inverseGPrimeSquared"] = $"1/g'^2 = {S(aR)} * c_R + {S(b6)} * c_6 = {S(aR)}/g_R^2 + {S(b6)}/g_6^2",
        ["inverseG2Squared"] = "1/g_2^2 = c_L",
        ["inverseG3Squared"] = "1/g_3^2 = c_6",
        ["mixingParameterFormula"] = $"sin^2(theta) = g'^2/(g_2^2+g'^2) = c_L / (c_L + {S(aR)} c_R + {S(b6)} c_6)",
        ["symmetricPointValue_treeLevel_ourConstruction"] = S(symmetric),
        ["hyperchargeNormalisation"] = $"g_1^2 = {S(hyperNorm)} g'^2, i.e. Y_normalised^2 = {S(Fr.One / hyperNorm)} Y^2",
        ["sumT3sqOverSumQsqOnThe16"] = S(sumT3sq / sumQsq),
        ["label"] = "tree-level group-theory value at the symmetric point of our construction; not a low-energy quantity; not compared with any measurement",
    };
    Check("coupling-formulas-from-block-normalisations", norm && yDecomp && formula && cpIndependent && sin2ok && S(t3RNorm) == "1" && S(blHalfNorm) == "2/3",
        $"block components (so(6), su(2)_L, su(2)_R, p) of the norms: T_3L {Row(lOn)}, T_colour {Row(cOn)}, Y {Row(yOn)}; Y = T_3R + (B-L)/2: {yDecomp}, norms {S(t3RNorm)} and {S(blHalfNorm)}; 1/g'^2 = c_R + (2/3) c_6, 1/g_2^2 = c_L, 1/g_3^2 = c_6 at 4 rational points: {formula}; sin^2 = c_L/(c_L + c_R + (2/3) c_6): {sin2ok}; no dependence on the coefficient of the non-compact block and no k-p cross entry: {cpIndependent}");
    bool sym = S(symmetric) == "3/8" && S(hyperNorm) == "5/3" && S(sumT3sq / sumQsq) == "3/8";
    Check("symmetric-point-tree-level-value", sym,
        $"single-form point c_6 = c_L = c_R (phase640's M_ad as written): g_3 = g_2 = g_1 with g_1^2 = {S(hyperNorm)} g'^2; sin^2(theta) = {S(symmetric)} (tree level, symmetric point, our construction); cross-check sum T_3L^2 / sum Q^2 over the 16 = {S(sumT3sq / sumQsq)}");
    Predict("P6", sym, $"g_1^2 = {S(hyperNorm)} g'^2, sin^2 = {S(symmetric)} at the single-form point");
    Predict("P7", formula && sin2ok, $"1/g'^2 = {S(aR)} c_R + {S(b6)} c_6; sin^2 = c_L/(c_L + {S(aR)} c_R + {S(b6)} c_6)");
}

// relation counts
{
    // rows: (1/g_3^2, 1/g_2^2, 1/g'^2); columns: free normalisations
    int RankOf(Fr[][] rows) => Mx.Rank(rows);
    var general = new[] { new[] { F(1), F(0), F(0) }, new[] { F(0), F(1), F(0) }, new[] { b6, F(0), aR } };
    var exchange = new[] { new[] { F(1), F(0) }, new[] { F(0), F(1) }, new[] { b6, aR } };
    var single = new[] { new[] { F(1) }, new[] { F(1) }, new[] { aR + b6 } };
    int r4 = RankOf(general), r3 = RankOf(exchange), r1 = RankOf(single);
    // the surviving relation with the exchange element: 1/g'^2 = 1/g_2^2 + (2/3)/g_3^2
    bool rel = true;
    foreach (var (c6, c) in new[] { (F(2), F(3)), (F(5, 7), F(1, 4)), (F(9), F(2, 11)) })
        rel &= ((aR * c + b6 * c6) - (c + F(2, 3) * c6)).IsZero && (Sin2(c6, c, c) - c / (F(2) * c + F(2, 3) * c6)).IsZero;
    tables["relationCounts"] = new object[]
    {
        new Dictionary<string, object?> { ["case"] = "algebra-invariant family (so(6,4) Lie algebra / identity component gauged)", ["independentMasslessNormalisations"] = 3, ["independentKineticInvariantsIncludingNonCompactBlock"] = 4, ["relationsAmong_g3_g2_gPrime"] = 3 - r4, ["relation"] = "none" },
        new Dictionary<string, object?> { ["case"] = "exchange element of the disconnected stabiliser imposed (c_L = c_R)", ["independentMasslessNormalisations"] = 2, ["independentKineticInvariantsIncludingNonCompactBlock"] = 3, ["relationsAmong_g3_g2_gPrime"] = 3 - r3, ["relation"] = "1/g'^2 = 1/g_2^2 + (2/3)/g_3^2; sin^2 = 3 c_L / (6 c_L + 2 c_6)" },
        new Dictionary<string, object?> { ["case"] = "single form (phase640's M_ad as written; a choice, not forced)", ["independentMasslessNormalisations"] = 1, ["independentKineticInvariantsIncludingNonCompactBlock"] = 1, ["relationsAmong_g3_g2_gPrime"] = 3 - r1, ["relation"] = "g_3 = g_2, g'^2 = (3/5) g_2^2; sin^2 = 3/8" },
    };
    Check("relation-counts", r4 == 3 && r3 == 2 && r1 == 1 && rel,
        $"rank of (free normalisations) -> (1/g_3^2, 1/g_2^2, 1/g'^2): general {r4} (0 relations), with su(2) exchange {r3} (1 relation: 1/g'^2 = 1/g_2^2 + (2/3)/g_3^2, exact at 3 points: {rel}), single form {r1} (2 relations)");
    Predict("P8", r4 == 3 && r3 == 2 && r1 == 1, $"relations 0 / 1 / 2 in the three cases");
}

// ------------------------------------------------------------------ 4. kinetic mixing and h-invariant counts
{
    var mixOn = blockForms.Select(f => Adapted.Bil(f, u3R, uBL)).ToArray();
    bool noMix = mixOn.All(v => v.IsZero);
    var hRep = Rep.On(hBasis, hBasis);
    int hForms = Rep.SymmetricForms(hRep);
    var hpRep = Rep.On(hPrime, hPrime);
    int hpForms = Rep.SymmetricForms(hpRep);
    bool hpClosed = hPrime.Count == 13 && Mx.Rank(hPrime) == 13;
    var (hTable, hTotal) = Rep.BlockTable(ad, hBasis);
    int hOnK = 0;
    for (int u = 0; u < 3; u++) for (int v = u; v < 3; v++) hOnK += hTable[u, v];
    var (hpTable, hpTotal) = Rep.BlockTable(ad, hPrime);
    int hpOnK = 0;
    for (int u = 0; u < 3; u++) for (int v = u; v < 3; v++) hpOnK += hpTable[u, v];
    var cent = Mx.Centralizer(ad.Basis, hBasis);
    bool centInK = cent.All(x => Enumerable.Range(21, 24).All(i => ad.Coords(x)[i].IsZero));
    bool centSpan = Mx.SameSpan(cent, new[] { t3R, tBL });
    bool noKP = true;
    for (int u = 0; u < 3; u++) noKP &= hTable[u, 3] == 0;
    tables["hInvariantFormBlockTable"] = BlockTableRows(hTable);
    tables["intermediateAlgebraInvariantFormBlockTable"] = BlockTableRows(hpTable);
    tables["kineticMixing"] = new Dictionary<string, object?>
    {
        ["hInvariantFormsOn_h"] = hForms,
        ["intermediateAlgebra"] = "su(3) + su(2)_L + u(1)_R + u(1)_{B-L} (dimension 13)",
        ["invariantFormsOnIntermediateAlgebra"] = hpForms,
        ["abelianMixingParametersAllowedByIntermediateAlgebraAlone"] = hpForms - 4,
        ["mixingEntryOnEachKInvariantBlockForm_T3R_BminusL"] = mixOn.Select(S).ToArray(),
        ["abelianMixingAtTreeLevelInTheDressedFamily"] = "none: zero on all four k-invariant block forms",
        ["hInvariantFormsOn_k"] = hOnK,
        ["hInvariantFormsOn_so64"] = hTotal,
        ["intermediateAlgebraInvariantFormsOn_k"] = hpOnK,
        ["intermediateAlgebraInvariantFormsOn_so64"] = hpTotal,
        ["centraliserOf_h_in_so64"] = cent.Count,
        ["hInvariantCompactNonCompactCrossForms"] = 0,
    };
    Check("abelian-kinetic-mixing-and-h-invariant-counts",
        noMix && hForms == 3 && hpClosed && hpForms == 5 && hOnK == 7 && hTotal == 9 && cent.Count == 2 && centInK && centSpan && noKP,
        $"k-invariant family: entry between T_3R and B-L on the four block forms {Row(mixOn)} (no abelian kinetic mixing at tree level): {noMix}; invariant symmetric forms on h: {hForms}; on the 13-dimensional intermediate algebra: {hpForms} (one abelian mixing parameter allowed by that algebra alone); h-invariant forms on k: {hOnK}, on so(6,4): {hTotal}; intermediate-algebra-invariant forms on k: {hpOnK}, on so(6,4): {hpTotal}; no h-invariant pairing between compact and non-compact blocks: {noKP}; centraliser of h in so(6,4): dimension {cent.Count}, inside k: {centInK}, = <T_3R, B-L>: {centSpan}");
    Predict("P10", noMix && hForms == 3 && hpForms == 5 && hOnK == 7 && hTotal == 9 && cent.Count == 2,
        $"h: {hForms}; intermediate algebra: {hpForms}; mixing entry zero: {noMix}; h-invariant on k: {hOnK}; on so(6,4): {hTotal}; centraliser {cent.Count}");
}

// ------------------------------------------------------------------ 6. toy controls
{
    int Count(int p, int q) { var t = new CosetModel(p, q); return Rep.SymmetricForms(t.Ad); }
    int so4 = Count(4, 0), so31 = Count(3, 1), so3 = Count(3, 0), so22 = Count(2, 2), so5 = Count(5, 0);
    var su2Rep = Rep.On(su2L, su2L);
    int su2 = Rep.SymmetricForms(su2Rep);
    Check("control-toy-invariant-form-counts", so4 == 2 && so31 == 2 && so3 == 1 && su2 == 1 && so22 == 2 && so5 == 1,
        $"ad-invariant symmetric forms through the same routine: so(4): {so4} (known 2); so(3,1): {so31} (known 2: trace form and its dual); so(2,2): {so22} (known 2); so(3): {so3}; su(2)_L inside so(6,4): {su2}; so(5): {so5} (known 1)");
    Predict("P11", so4 == 2 && so31 == 2 && so3 == 1, $"so(4): {so4}, so(3,1): {so31}, su(2): {so3}");
}

// ------------------------------------------------------------------ counts that are recalled, not computed here
tables["gaugeKineticInvariantCount"] = new Dictionary<string, object?>
{
    ["theorem"] = "G-invariant kinetic functions f_ab(phi) F^a F^b on a homogeneous space G/K correspond one-to-one to K-invariant symmetric forms on g (value at the base point; transitivity). proved in STUDY.md; counts computed.",
    ["lieAlgebraOrIdentityComponent"] = kTotal,
    ["withExchangeElementOfDisconnectedStabiliser"] = formsWithExchange,
    ["soSixFourInvariantWithoutCosetField"] = gInvariantDim,
    ["phase640FormAsWritten"] = "one member (1,1,1,1): the Cartan-involution form",
    ["equalityOfBlockCouplingsForced"] = false,
};
tables["parityOddTerms"] = new Dictionary<string, object?>
{
    ["kInvariantFormsPairedWithEpsilon"] = kTotal,
    ["fieldIndependentCombinationTotalDerivative"] = gInvariantDim,
    ["fieldDependentCombinations"] = kTotal - gInvariantDim,
    ["withExchangeElement"] = formsWithExchange,
    ["status"] = "counts computed; 'total derivative' for the invariant form is recalled (standard); none of these terms was added to the action or analysed",
};
tables["gravityLink"] = new Dictionary<string, object?>
{
    ["source"] = "phase644 STUDY.md section 1 'Free coefficients' (recalled, not re-derived; phase644 code not linked)",
    ["statement"] = "c_G (first-order gravity), c_H, the four block coefficients of the dressed form and f^2 are separately invariant terms; S_G contains no internal connection at any order; the joined quadratic symbol has zero gravity-gauge cross entries",
    ["ratioGravityToGaugeCoupling"] = "free parameter",
    ["relationsBetweenGravitationalAndGaugeCouplings"] = 0,
};
tables["thresholdCount"] = new Dictionary<string, object?>
{
    ["status"] = "recalled from phase640/641/645 STUDY.md and outputs; a count only, no numerics, no evolution performed",
    ["items"] = new object[]
    {
        new Dictionary<string, object?> { ["item"] = "value of the coupling(s) at the symmetric point", ["undetermined"] = "1 (single form) or 3 (general family)" },
        new Dictionary<string, object?> { ["item"] = "dressing scale f: 24 massive vectors, one common shell (p is k-irreducible), plus the normalisation of the non-compact block", ["undetermined"] = "1 scale (+1 normalisation)" },
        new Dictionary<string, object?> { ["item"] = "five-form vacuum amplitude v0: 9 massive vectors in k/h", ["undetermined"] = "1 scale" },
        new Dictionary<string, object?> { ["item"] = "five-form scalars: 243 non-orbit directions; h-invariant curvature parameters (phase641)", ["undetermined"] = "34 (at least 5 independent within the W block alone)" },
        new Dictionary<string, object?> { ["item"] = "exotic fermion pairing terms (phase645): spin-1/2 144-type pair and spin-3/2 pair", ["undetermined"] = "2 at full invariance; 6 + 2 at k level; 40 + 6 at h level (times family structure)" },
        new Dictionary<string, object?> { ["item"] = "heavy neutral singlets (one channel linear in v0, family matrix)", ["undetermined"] = "3 masses" },
        new Dictionary<string, object?> { ["item"] = "weak-doublet scalar content beyond one light doublet (phase643/647 amplitudes)", ["undetermined"] = "not determined" },
    },
    ["minimumUndeterminedScalesInTheMostDegenerateReading"] = 6,
    ["minimumUnknownsIncludingTheCoupling"] = 7,
    ["lowEnergyGaugeCouplingsAvailable"] = 3,
    ["treeLevelRelationsAtBest"] = 2,
    ["evolutionPredictiveInPrinciple"] = false,
    ["reason"] = "three low-energy couplings cannot fix seven or more unknowns; with the general family there is no relation even at the symmetric point",
};
var untested = new[]
{
    new Dictionary<string, object?> { ["predictionId"] = "P12", ["status"] = "not tested by computation here", ["note"] = "agrees with what phase644 reports (free coefficients); recalled" },
    new Dictionary<string, object?> { ["predictionId"] = "P13", ["status"] = "not tested by computation here", ["note"] = "argued in STUDY.md from the inputs used; threshold count recalled from earlier phases" },
};

// ------------------------------------------------------------------ outputs
int passed = checks.Count(c => c.Passed);
bool allPassed = passed == checks.Count;
string terminalStatus = allPassed
    ? "dressed-gauge-coupling-normalisation-audit-completed-block-couplings-independent"
    : "dressed-gauge-coupling-normalisation-audit-review-required";

var summary = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["checksPassed"] = passed,
    ["checksTotal"] = checks.Count,
    ["checks"] = checks.Select(c => new Dictionary<string, object?> { ["checkId"] = c.Id, ["passed"] = c.Passed, ["detail"] = c.Detail }).ToArray(),
    ["predictions"] = predictions.Select(p => new Dictionary<string, object?> { ["predictionId"] = p.Id, ["held"] = p.Held, ["observed"] = p.Observed }).ToArray(),
    ["predictionsNotTestedByComputation"] = untested,
    ["headline"] = new Dictionary<string, object?>
    {
        ["independentGaugeKineticInvariants"] = kTotal,
        ["independentCouplingsOfMasslessCompactVectors"] = 3,
        ["withExchangeElementImposed"] = formsWithExchange,
        ["equalityOfBlockCouplingsForced"] = false,
        ["symmetricPointMixingParameter_treeLevel_singleFormChoice"] = "3/8",
        ["generalMixingParameterFormula"] = "c_L / (c_L + c_R + (2/3) c_6)",
        ["gravityToGaugeRatio"] = "free parameter (recalled from phase644)",
        ["abelianKineticMixingAtTreeLevel"] = "none",
        ["distinctiveToThisConstruction"] = false,
        ["comparisonWithMeasurement"] = "none made or implied",
    },
    ["claimBoundary"] = "Our construction in the spirit of the April 2021 draft, not the author's theory. Tree-level group-theory values at the symmetric point only; no scale evolution; no measured value used or compared; nothing here is a validated prediction.",
    ["promotedPhysicalMassClaimCount"] = 0,
};
var full = new Dictionary<string, object?>(summary)
{
    ["tables"] = tables,
    ["elapsedSeconds"] = Math.Round(sw.Elapsed.TotalSeconds, 1),
};
var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outputDir, "dressed_gauge_coupling_normalisation_audit.json"), JsonSerializer.Serialize(full, jsonOptions));
File.WriteAllText(Path.Combine(outputDir, "dressed_gauge_coupling_normalisation_audit_summary.json"), JsonSerializer.Serialize(summary, jsonOptions));

Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
Console.WriteLine($"predictions held: {predictions.Count(p => p.Held)}/{predictions.Count} tested by computation; {untested.Length} not tested by computation (P12, P13)");
Console.WriteLine($"elapsed: {sw.Elapsed.TotalSeconds:F1}s");
return 0;

static object BlockTableRows(int[,] t)
{
    var names = Adapted.Blocks.Select(b => b.Name).ToArray();
    return Enumerable.Range(0, names.Length).Select(u => new Dictionary<string, object?>
    {
        ["block"] = names[u],
        ["pairingsWith"] = Enumerable.Range(0, names.Length).ToDictionary(v => names[v], v => (object?)t[u, v]),
    }).ToArray();
}

static string FindStudyDir()
{
    const string name = "phase651_dressed_gauge_coupling_normalisation_audit_001";
    var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (dir is not null)
    {
        var cand = Path.Combine(dir.FullName, "studies", name);
        if (Directory.Exists(cand)) return cand;
        if (dir.Name == name) return dir.FullName;
        dir = dir.Parent;
    }
    throw new DirectoryNotFoundException(name);
}
