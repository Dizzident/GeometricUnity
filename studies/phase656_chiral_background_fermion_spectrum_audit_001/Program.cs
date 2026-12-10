using System.Diagnostics;
using System.Text.Json;
using Phase633;
using Phase635;
using Phase645;
using Phase656;

// Phase656 - fermion spectrum on the chiral displaced background of phase655 (soldered branch).
// Exact arithmetic only (integers, Gaussian integers, rationals; determinant polynomials by CRT against a rigorous bound).
// Exploration under explicitly listed choices; not the author's theory; no prediction; no measured value anywhere.

var sw = Stopwatch.StartNew();
var checks = new List<Dictionary<string, object>>();
var predictions = new List<Dictionary<string, object>>();
var tables = new Dictionary<string, object>();
void Check(string id, bool passed, string detail)
{
    checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["passed"] = passed, ["detail"] = detail });
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}
void Predict(string id, string statement, string outcome, string observed)
{
    predictions.Add(new Dictionary<string, object> { ["predictionId"] = id, ["statement"] = statement, ["outcome"] = outcome, ["observed"] = observed });
    Console.WriteLine($"[prediction {id}] {outcome.ToUpperInvariant()}: {statement} | observed: {observed}");
}
string Tab(IDictionary<string, int> d) => d.Count == 0 ? "(empty)" : string.Join(", ", d.Select(kv => $"{kv.Key}: {kv.Value}"));

var fm = new Fm();
var bl = new Blocks(fm, new[] { 0, 1, 2, 3, 4, 5 });
var st = new Study(fm, bl);
var words = st.Words;
var par = new SignedPerm(Enumerable.Range(0, 128).ToArray(), fm.M.Parity);
Op Herm(Op f) => Op.Lin((1, f), (-1, f.Transpose()));

// =====================================================================================================
// A. Clifford model, invariant forms, background identities
// =====================================================================================================
bool cliff = fm.M.CliffordRelations() && fm.M.ChargeConjugationRelation() && fm.Omega.Mul(fm.Omega).Cmp(fm.Id) == 1
    && Enumerable.Range(0, 14).All(a => fm.Omega.Mul(fm.G[a]).Cmp(fm.G[a].Mul(fm.Omega)) == -1);
int omPar = fm.Omega.Cmp(par);
Check("clifford-model-and-volume-element", cliff && omPar == -1,
    $"Cl(7,7) on the 128-dimensional real Fock space (phase635/645 model, linked): Clifford relations and C Gamma_a = Gamma_a^T C hold ({fm.M.CliffordRelations()}, {fm.M.ChargeConjugationRelation()}); Omega = product of the 14 generators squares to +1, anticommutes with every generator and equals {(omPar == -1 ? "minus" : omPar == 1 ? "plus" : "neither sign of")} the Fock parity: S+ (even states, the convention of phase653) is the Omega = -1 eigenspace. Tangent directions: time e6, space f4 f5 f6; normal: e0..e5 (+), f0..f3 (-)");

var cOm = fm.C.Mul(fm.Omega);
int cType = fm.C.BlockType(fm.M.Parity), coType = cOm.BlockType(fm.M.Parity), cSym = fm.C.Transpose().Cmp(fm.C), coSym = cOm.Transpose().Cmp(cOm);
bool formsOk = cType == -1 && coType == -1 && cSym * coSym == -1;
Check("invariant-forms-pair-opposite-half-spinors", formsOk,
    $"the two Spin(7,7)-invariant bilinear forms on S: C (block type {cType}, symmetry {cSym}) and C Omega (block type {coType}, symmetry {coSym}); block type -1 = pairs S+ with S- only. Exactly one is antisymmetric ({(cSym == -1 ? "C" : "C Omega")}). For anticommuting real fields nu^T C (a + b Omega) nu keeps only the antisymmetric structure: the chiral projector cannot survive in a nu-nu term");
Predict("P1", "C and C.Omega pair S+ with S- only; exactly one antisymmetric", formsOk ? "held" : "refuted", $"types {cType}, {coType}; symmetries {cSym}, {coSym}");

bool bgOk = true;
foreach (int s in new[] { 1, -1 })
{
    var m1 = new LM(); var m2 = new LM();
    foreach (int a in fm.Tangent)
    {
        m1.AddPerm(fm.G[a].Mul(fm.G[a]), fm.Eta[a]); m1.AddPerm(fm.G[a].Mul(fm.G[a]).Mul(fm.Omega), fm.Eta[a] * s);
        m2.AddPerm(fm.G[a].Mul(fm.G[a]), fm.Eta[a]); m2.AddPerm(fm.G[a].Mul(fm.Omega).Mul(fm.G[a]), fm.Eta[a] * s);
    }
    m1.AddPerm(fm.Id, -4); m1.AddPerm(fm.Omega, -4 * s);
    m2.AddPerm(fm.Id, -4); m2.AddPerm(fm.Omega, 4 * s);
    bgOk &= m1.IsZero() && m2.IsZero();
    foreach (int a in fm.Tangent)
    {
        // ad_Omega T_a = -2 s T_a
        var ad = new LM();
        ad.AddPerm(fm.Omega.Mul(fm.G[a]), 1); ad.AddPerm(fm.Omega.Mul(fm.G[a]).Mul(fm.Omega), s);
        ad.AddPerm(fm.G[a].Mul(fm.Omega), -1); ad.AddPerm(fm.G[a].Mul(fm.Omega).Mul(fm.Omega), -s);
        ad.AddPerm(fm.G[a], 2 * s); ad.AddPerm(fm.G[a].Mul(fm.Omega), 2);
        bgOk &= ad.IsZero();
        foreach (int b in fm.Tangent)
        {
            var nil = new LM();
            nil.AddPerm(fm.G[a].Mul(fm.G[b]), 1); nil.AddPerm(fm.G[a].Mul(fm.G[b]).Mul(fm.Omega), s);
            nil.AddPerm(fm.G[a].Mul(fm.Omega).Mul(fm.G[b]), s); nil.AddPerm(fm.G[a].Mul(fm.Omega).Mul(fm.G[b]).Mul(fm.Omega), 1);
            bgOk &= nil.IsZero();
        }
    }
}
Check("background-identities", bgOk,
    "T0_a = Gamma_a (1 + s Omega) for the 4 tangent a (0 for normal a; the constant c of phase655 is absorbed in the family coefficients), s = +-1: Gamma^a T0_a = 4 (1 + s Omega); T0_a Gamma^a = 4 (1 - s Omega); T0_a T0_b = 0 for all a, b (the two opposite projectors multiply to zero, as in phase655); (1/2) ad_Omega T0 = -s T0 (charge -s under half the adjoint action of Omega, with this orientation of Omega). All as exact identities of 128 x 128 integer matrices");

// =====================================================================================================
// B. The word family and its span on the background
// =====================================================================================================
var sectorCounts = words.GroupBy(w => w.Sector).ToDictionary(g => g.Key, g => g.Count());
bool countsOk = words.Count == 26 && sectorCounts["nu-nu"] == 2 && sectorCounts["nu-zeta"] == 5 && sectorCounts["zeta-nu"] == 5 && sectorCounts["zeta-zeta"] == 14;
Check("word-family-counts", countsOk,
    $"bilinears linear in T with T acting on S by Clifford multiplication and every index contracted with a gamma or the metric, modulo the Clifford relations: nu-nu {sectorCounts["nu-nu"]}, nu-zeta {sectorCounts["nu-zeta"]}, zeta-nu {sectorCounts["zeta-nu"]}, zeta-zeta {sectorCounts["zeta-zeta"]} (6 with one metric contraction + 2^3 placements of three gammas around T): {words.Count} words; index balance verified for each");

var rankRows = new Dictionary<string, object>();
var rankBy = new Dictionary<int, (int HMin, int HExt, int OMin, int OExt)>();
var secRank = new Dictionary<string, (int HMin, int HExt, int OMin, int OExt)>();
foreach (int s in new[] { 1, -1 })
{
    var raw = words.Select(w => st.Form(w.Id, 1, s)).ToList();
    var rawX = words.Select(w => st.Form(w.Id, 1, -s)).ToList();
    var h = raw.Select(Herm).ToList(); var hX = rawX.Select(Herm).ToList();
    rankBy[s] = (Study.SpanRank(h), Study.SpanRank(h.Concat(hX).ToList()), Study.SpanRank(raw), Study.SpanRank(raw.Concat(rawX).ToList()));
    if (s == 1)
        foreach (var sec in new[] { "nu-nu", "nu-zeta+zeta-nu", "zeta-zeta" })
        {
            var idx = Enumerable.Range(0, words.Count).Where(i => sec.Split('+').Contains(words[i].Sector)).ToList();
            secRank[sec] = (Study.SpanRank(idx.Select(i => h[i]).ToList()), Study.SpanRank(idx.Select(i => h[i]).Concat(idx.Select(i => hX[i])).ToList()),
                Study.SpanRank(idx.Select(i => raw[i]).ToList()), Study.SpanRank(idx.Select(i => raw[i]).Concat(idx.Select(i => rawX[i])).ToList()));
        }
}
var hnn1 = Herm(st.Form("nn1", 1, 1)); var hnn2 = Herm(st.Form("nn2", 1, 1));
bool nnEqual = Op.Lin((1, hnn1), (-1, hnn2)).IsZero, nnOpp = Op.Lin((1, hnn1), (1, hnn2)).IsZero;
bool znIsMinusTranspose = Enumerable.Range(1, 5).All(i => words.Where(w => w.Sector == "nu-zeta").Any(w => Op.Lin((1, st.Form($"zn{i}", 1, 1)), (1, st.Form(w.Id, 1, 1).Transpose())).IsZero));
bool ranksOk = rankBy[1] == rankBy[-1] && rankBy[1].HMin <= rankBy[1].HExt && rankBy[1].HExt <= 22 && secRank["nu-nu"].HMin == 1 && (nnEqual || nnOpp);
tables["wordFamilySpanOnBackground"] = new Dictionary<string, object>
{
    ["readings"] = "Hermitian = real anticommuting fields, form antisymmetrised (B - B^T); operator = independent barred fields, form not symmetrised",
    ["minimalFamily"] = "26 words on T0 = theta (1 + s Omega)", ["extendedFamily"] = "the same 26 words also on theta (1 - s Omega), the image of T0 under the covariant degree-reweighting map X -> Gamma^b X Gamma_b (= -12 theta (1 - s Omega)): 52",
    ["hermitianRankMinimal"] = rankBy[1].HMin, ["hermitianRankExtended"] = rankBy[1].HExt, ["operatorRankMinimal"] = rankBy[1].OMin, ["operatorRankExtended"] = rankBy[1].OExt,
    ["bySector_hMin_hExt_oMin_oExt"] = secRank.ToDictionary(kv => kv.Key, kv => (object)new[] { kv.Value.HMin, kv.Value.HExt, kv.Value.OMin, kv.Value.OExt }),
    ["sameRanksForBothSignsOfS"] = rankBy[1] == rankBy[-1],
    ["upperBoundFromResidualSymmetry"] = "22 real invariant antisymmetric mass-type forms under spin(1,3) x spin(6,4) (9 + 9 family, 2 exotic, 2 spin-3/2): counted by hand from the multiplicity table of phase645 (recalled), NOT computed here",
    ["nuNuWordsAfterAntisymmetrisation"] = nnEqual ? "equal" : nnOpp ? "opposite" : "independent",
    ["everyZetaNuWordIsMinusTheTransposeOfANuZetaWord"] = znIsMinusTranspose,
};
Check("word-family-span-on-background", ranksOk,
    $"exact rank of the span of the forms on the background (same for s = +1 and s = -1: {rankBy[1] == rankBy[-1]}): Hermitian reading {rankBy[1].HMin} (26 words), {rankBy[1].HExt} (52 words, both projectors); operator reading {rankBy[1].OMin} and {rankBy[1].OExt}. By sector (Hermitian minimal/extended): nu-nu {secRank["nu-nu"].HMin}/{secRank["nu-nu"].HExt}, nu-zeta with zeta-nu {secRank["nu-zeta+zeta-nu"].HMin}/{secRank["nu-zeta+zeta-nu"].HExt}, zeta-zeta {secRank["zeta-zeta"].HMin}/{secRank["zeta-zeta"].HExt}. The two nu-nu words are {(nnEqual ? "equal" : nnOpp ? "opposite" : "independent")} after antisymmetrisation although one carries (1 + s Omega) and the other (1 - s Omega); every zeta-nu word is minus the transpose of a nu-zeta word ({znIsMinusTranspose}), i.e. the same real bilinear. Upper bound from spin(1,3) x spin(6,4): 22 (hand count, not computed)");
Predict("P2", "the two nu-nu words are proportional after antisymmetrisation (rank 1)", secRank["nu-nu"].HMin == 1 ? "held" : "refuted", $"rank {secRank["nu-nu"].HMin}; {(nnEqual ? "equal" : nnOpp ? "opposite" : "independent")}");
Predict("P3", "26 words; Hermitian span rank 10 (minimal), 11 (extended); bound 22", rankBy[1].HMin == 10 && rankBy[1].HExt == 11 ? "held" : "refuted in part",
    $"26 words held; ranks {rankBy[1].HMin} and {rankBy[1].HExt} (predicted 10 and 11): the zeta-zeta sector has rank {secRank["zeta-zeta"].HMin}/{secRank["zeta-zeta"].HExt}, not 5/6; the bound 22 was not computed");

// per-word table: what each word pairs
var (stdT, stdZ) = st.Kin("M-std");
var wordRows = new List<Dictionary<string, object>>();
bool allCross = true;
var wordSig = new Dictionary<string, string>();
foreach (var w in words)
{
    var a = Herm(st.Form(w.Id, 1, 1));
    var sig = st.PairingSignature(a);
    bool cross = sig.Keys.All(k => k.Contains("(A)") && k.Contains("(B)"));
    allCross &= cross;
    var sysW = Sys.Build(w.Id, bl, stdT, stdZ, st.Form(w.Id, 1, 1), true, st.TwoJ, null, st.ClassOf);
    int rk = sysW.Rank(0, 0);
    wordSig[w.Id] = string.Join("; ", sig.Keys);
    wordRows.Add(new Dictionary<string, object>
    {
        ["word"] = w.Id, ["text"] = w.Text, ["sector"] = w.Sector, ["pairs_sPlus"] = sig.Keys.ToList(), ["crossHalfOnly"] = cross,
        ["rankOfTheAntisymmetrisedFormOn1920Components"] = rk,
    });
}
tables["words"] = wordRows;
string projectedWords = string.Join(", ", words.Where(w => w.Sector != "zeta-zeta" && w.Sector != "nu-nu").Select(w => $"{w.Id}: {wordSig[w.Id]}"));
Check("every-background-term-pairs-the-two-halves", allCross,
    $"half A = {{nu+, zeta-}} (nu even, zeta odd Fock parity: the half above the dashed line of the draft's section 11 diagram), half B = {{nu-, zeta+}}. Every one of the 26 words, antisymmetrised, has non-zero entries only between a half-A and a half-B component ({allCross}): the background is an odd Clifford element, so each term linear in it is a cross-half mass-type term; none acts inside one half. The projector decides WHICH cross pairing: for s = +1 the nu-zeta words pair: {projectedWords}");

// =====================================================================================================
// C. Residual symmetry
// =====================================================================================================
var rng = new Lcg656(656);
(string, long, long, long)[] Gen(int s, bool ext, Func<Word, bool>? filter = null) => words.Where(w => filter is null || filter(w))
    .SelectMany(w => ext ? new[] { (w.Id, 1L, (long)s, rng.NonZero(7)), (w.Id, 1L, (long)-s, rng.NonZero(7)) } : new[] { (w.Id, 1L, (long)s, rng.NonZero(7)) }).ToArray();
(string, long, long, long)[] Draft(int s) => new[] { ("nz1", 1L, (long)s, 1L), ("zz14", 1L, (long)s, 1L), ("zz4", 1L, (long)s, -1L), ("zz1", 1L, (long)s, 1L), ("zz5", 1L, (long)s, -1L) };
var genMin = Enumerable.Range(0, 5).Select(_ => Gen(1, false)).ToList();
var genExt = Enumerable.Range(0, 5).Select(_ => Gen(1, true)).ToList();
var genMinNeg = Gen(-1, false);
var genNz = Gen(1, true, w => w.Sector is "nu-zeta" or "zeta-nu");
var genZz = Gen(1, true, w => w.Sector == "zeta-zeta");

var aGen = Herm(st.MassForm(genExt[0]));
var symRows = new List<Dictionary<string, object>>();
bool symOk = true;
foreach (var (a, b, kind, expectMass, expectKin) in new[]
{
    (11, 12, "rotation about the momentum axis", true, true), (6, 13, "boost along the momentum axis", true, false), (6, 11, "transverse boost", true, false),
    (0, 1, "spin(6) (compact)", true, true), (7, 8, "spin(4) (compact)", true, true), (0, 7, "spin(6,4) non-compact", true, false), (4, 9, "spin(6,4) non-compact", true, false),
    (6, 0, "mixed tangent-normal", false, false), (13, 7, "mixed tangent-normal", false, false),
})
{
    var x = fm.TwoJ(a, b);
    bool im = Fm.FormAnnihilated(aGen, x), ik = Fm.FormAnnihilated(stdT, x);
    symOk &= im == expectMass && ik == expectKin;
    symRows.Add(new Dictionary<string, object> { ["generator"] = $"J_{a},{b}", ["kind"] = kind, ["annihilatesGenericBackgroundMassForm"] = im, ["annihilatesTimeKineticFormOfMStd"] = ik });
}
bool grpOk = fm.Sym.All(g => Fm.FormInvariant(aGen, g.Spin, g.Eps) && Fm.FormInvariant(stdT, g.Spin, g.Eps) && Fm.FormInvariant(stdZ, g.Spin, g.Eps));
tables["residualSymmetry"] = symRows;
Check("residual-symmetry", symOk && grpOk,
    $"a generic member of the 52-word family (Hermitian form): annihilated by every tested generator of spin(1,3) (rotation, two boosts) and of spin(6,4) (two compact, two non-compact), NOT by mixed tangent-normal generators: the background breaks spin(7,7) to spin(1,3) x spin(6,4) and nothing internal. The time kinetic form of M-std (phase653; the dressed positive normal metric) is annihilated by the compact generators only (and by rotations): the symmetry of the whole quadratic action is the Lorentz algebra times K = spin(6) x spin(4). The six commuting order-4 elements used for the block decomposition preserve all forms ({grpOk})");

bool blocksOk = bl.Count == 64 && Enumerable.Range(0, 64).All(b => bl.Size(b) == 30) && bl.Gram == 512;
Check("block-decomposition", blocksOk,
    $"joint eigenspaces of e0e1, e2e3, e4e5, f0f1, f2f3 (rotations by pi in Spin(6) x Spin(4)) and f4f5 (rotation by pi about the momentum axis), each of square -1: {bl.Count} blocks of dimension {string.Join("/", Enumerable.Range(0, 64).Select(bl.Size).Distinct())} over the Gaussian rationals (1920 = 64 x 30), orthogonal basis vectors of equal norm {bl.Gram}; every projected operator is verified to map each block into itself. Class labels: c6 = product of the three Spin(6) signs (4 versus 4bar type), c4 = product of the two Spin(4) signs (which su(2) factor); helicity = eigenvalue of J along the momentum, computed on each kernel");

// =====================================================================================================
// D. Kinetic baseline (phase653 members on the doubled content) and the chirality calibration
// =====================================================================================================
string[] healthy = { "M-std", "M-nu-comp", "M-zf-comp" };
var free = new Dictionary<string, MemberResult>();
foreach (var k in Fm.KineticIds) free[k] = st.Analyse("no background term", k, null, true, false);
bool baseOk = healthy.All(k => free[k].GaugeCorankSpacelike == 128 && free[k].GaugeCorankTimelike == 128 && free[k].Residue == "(768,0,128)" && free[k].ResidueHealthy && !free[k].NetChiral
    && free[k].MasslessSpinHalf == 704 && free[k].MasslessSpinThreeHalf == 64) && free["M-dirac"].Residue == "(896,64,0)";
tables["kineticBaseline"] = Fm.KineticIds.Select(k => free[k].ToJson()).ToList();
Check("kinetic-sector-of-phase653-on-the-doubled-content", baseOk,
    $"phase653's members extended verbatim to both half-spinors (1920 real components), no background term: " + string.Join("; ", Fm.KineticIds.Select(k => $"{k}: gauge corank {free[k].GaugeCorankSpacelike}, residue {free[k].Residue}, massless helicity-1/2 modes {free[k].MasslessSpinHalf}, helicity-3/2 {free[k].MasslessSpinThreeHalf}"))
    + ". The three healthy members stay healthy (twice phase653's (384,0,64)); M-dirac is the unhealthy reference (wrong-sign modes) and is not used for any verdict. 704 = 2 x (32 + 32 + 288): two family-type multiplets and the exotic block per half; one family-type multiplet per half is pure gauge");

var projA = new Op(); var projB = new Op();
projA.AddBlock(0, 0, fm.Id, 1); projA.AddBlock(0, 0, par, 1); projB.AddBlock(0, 0, fm.Id, 1); projB.AddBlock(0, 0, par, -1);
for (int a = 1; a < 15; a++) { projA.AddBlock(a, a, fm.Id, 1); projA.AddBlock(a, a, par, -1); projB.AddBlock(a, a, fm.Id, 1); projB.AddBlock(a, a, par, 1); }
var nuPlus = new Op(); nuPlus.AddBlock(0, 0, fm.Id, 1); nuPlus.AddBlock(0, 0, par, 1);
var calNu = st.Analyse("free nu+ alone", "M-std", null, true, false, nuPlus);
var calA = st.Analyse("free half A", "M-std", null, true, false, projA);
var calB = st.Analyse("free half B", "M-std", null, true, false, projB);
string FlipH(string key) { var p = key.Split('|'); return p[0] + "|" + p[1].Replace("2h=+", "2h=#").Replace("2h=-", "2h=+").Replace("2h=#", "2h=-"); }
bool mirror = calA.Physical.Count > 0 && calA.Physical.All(kv => calB.Physical.GetValueOrDefault(FlipH(kv.Key)) == kv.Value) && calA.Physical.Count == calB.Physical.Count;
bool calOk = calNu.NetChiral && calA.NetChiral && calB.NetChiral && mirror && calNu.NullKernel == 32 && calA.Residue == "(384,0,64)" && calB.Residue == "(384,0,64)"
    && calA.HalfIndex.Values.All(v => Math.Abs(v) == 88) && calA.ThreeHalfIndex.Values.All(v => Math.Abs(v) == 8);
tables["chiralityCalibration"] = new Dictionary<string, object> { ["nuPlusAlone"] = calNu.ToJson(), ["halfA"] = calA.ToJson(), ["halfB"] = calB.ToJson(), ["halfBIsHalfAWithHelicitiesReversed"] = mirror };
Check("one-half-is-chiral-and-the-other-half-is-its-conjugate", calOk,
    $"criterion K1 through the same code on a single half: free nu+ alone: {Tab(calNu.Physical)} (a 16-type left-handed multiplet: 16 modes + 16 conjugate modes; in each class only ONE helicity occurs). Half A alone: {Tab(calA.Physical)}: index +-88 = 8 x (1 + 1 + 9) per class in helicity 1/2 and -+8 in helicity 3/2: half A is chiral and K1 detects it. Half B alone is the same table with every helicity reversed ({mirror}): as a representation of the Lorentz algebra times ANY internal subalgebra the content is R + conjugate(R). This is the counting behind the no-go below");

// =====================================================================================================
// E. Members on the healthy kinetic sector
// =====================================================================================================
var memberRows = new List<Dictionary<string, object>>();
var all = new List<MemberResult>();
MemberResult Run(string label, string kin, IEnumerable<(string, long, long, long)> terms, bool hermitian, bool rest)
{
    var r = st.Analyse(label, kin, st.MassForm(terms), hermitian, rest);
    all.Add(r); memberRows.Add(r.ToJson());
    Console.WriteLine("   " + r.Line());
    return r;
}
var draftRes = new Dictionary<(string, int), MemberResult>();
var genRes = new Dictionary<string, List<MemberResult>>();
var extRes = new Dictionary<string, List<MemberResult>>();
var singleRes = new Dictionary<string, List<MemberResult>>();
var support = new Dictionary<(string, int), (int A, int B, int Nu, int NuA, int NuB)>();
foreach (var kin in healthy)
{
    foreach (int s in new[] { 1, -1 })
    {
        var d = Run($"draft-literal (s = {(s > 0 ? "+1" : "-1")})", kin, Draft(s), true, true);
        draftRes[(kin, s)] = d;
        var sys = d.System!;
        support[(kin, s)] = (sys.KernelSupportedOn(1, 1, (c, e) => c == 0 ? e : !e), sys.KernelSupportedOn(1, 1, (c, e) => c == 0 ? !e : e), sys.KernelSupportedOn(1, 1, (c, e) => c == 0), sys.KernelSupportedOn(1, 1, (c, e) => c == 0 && e), sys.KernelSupportedOn(1, 1, (c, e) => c == 0 && !e));
        d.System = null;
    }
    genRes[kin] = genMin.Select((g, i) => Run($"generic 26-word member #{i + 1} (s = +1)", kin, g, true, kin == "M-std" || i == 0)).ToList();
    extRes[kin] = genExt.Select((g, i) => Run($"generic 52-word member #{i + 1} (s = +1)", kin, g, true, kin == "M-std" || i == 0)).ToList();
    genRes[kin].Add(Run("generic 26-word member (s = -1)", kin, genMinNeg, true, false));
    extRes[kin].Add(Run("generic nu-zeta-only member (20 coefficients)", kin, genNz, true, kin == "M-std"));
    extRes[kin].Add(Run("generic zeta-zeta-only member (28 coefficients)", kin, genZz, true, kin == "M-std"));
    singleRes[kin] = words.Select(w => Run($"single word {w.Id}", kin, new[] { (w.Id, 1L, 1L, 1L) }, true, kin == "M-std" && w.Id is "nn1" or "zz1" or "nz1")).ToList();
    foreach (var r in genRes[kin].Concat(extRes[kin]).Concat(singleRes[kin])) r.System = null;
}
tables["members"] = memberRows;

var healthyAll = all.ToList();
int nChiral = healthyAll.Count(r => r.NetChiral);
bool realityAll = healthyAll.All(r => r.RealityOk);
Check("conjugation-symmetry-of-every-massless-table", realityAll,
    $"n(class (c6, c4), helicity h) = n(class (-c6, c4), -h) for all {healthyAll.Count} analysed members on the three healthy kinetic members ({realityAll}): the reality of the fields, as it must be");
Predict("P5", "n(kappa,h) = n(conjugate kappa,-h) for every member", realityAll ? "held" : "refuted", $"{healthyAll.Count(r => r.RealityOk)} of {healthyAll.Count}");

bool genericNoChiral = healthy.All(k => genRes[k].Concat(extRes[k]).All(r => !r.NetChiral));
Check("no-net-chirality-for-generic-members", genericNoChiral,
    $"criterion K1 (fixed before running) on the three healthy kinetic members x (5 random 26-word members + 1 at s = -1 + 5 random 52-word members + a nu-zeta-only and a zeta-zeta-only member), integer coefficients in +-1..+-7: net chiral in {healthy.Sum(k => genRes[k].Concat(extRes[k]).Count(r => r.NetChiral))} of {healthy.Sum(k => genRes[k].Count + extRes[k].Count)}. In every class the numbers of massless modes of the two helicities are equal");
bool singleNoChiral = healthy.All(k => singleRes[k].All(r => !r.NetChiral)) && draftRes.Values.All(r => !r.NetChiral);
Check("no-net-chirality-for-special-members", singleNoChiral,
    $"each of the 26 words alone, and the draft-literal member for s = +-1, on the three healthy kinetic members ({healthy.Sum(k => singleRes[k].Count) + draftRes.Count} analyses): net chiral in {healthy.Sum(k => singleRes[k].Count(r => r.NetChiral)) + draftRes.Values.Count(r => r.NetChiral)}. A single chirally projected word does not leave a chiral remainder either");
Predict("P4", "no member is net chiral (healthy kinetic members; generic and special; both s)", nChiral == 0 ? "held" : "refuted", $"{nChiral} net-chiral of {healthyAll.Count} analyses on the healthy kinetic members (the unhealthy reference member is reported separately)");

// generic members: nothing massless, gauge invariance gone
bool genNothing = healthy.All(k => genRes[k].Take(6).Concat(extRes[k].Take(5)).All(r => r.GaugeCorankSpacelike == 0 && r.GaugeCorankTimelike == 0 && r.NullKernel == 0));
Check("generic-members-leave-nothing-massless", genNothing,
    "for every generic 26-word and 52-word member (5 + 1 + 5 per kinetic member, 3 kinetic members): gauge corank 0 at a spacelike and at a timelike momentum (the fermionic gauge invariance of the one-form spinor is broken by the background terms) and the kernel at the null momentum is 0: no massless fermion at all. " +
    $"Restricted families: nu-zeta-only: {string.Join(" | ", healthy.Select(k => $"{k}: gauge {extRes[k][5].GaugeCorankSpacelike}, massless 1/2 {extRes[k][5].MasslessSpinHalf}, 3/2 {extRes[k][5].MasslessSpinThreeHalf}, residue {extRes[k][5].Residue}"))}; zeta-zeta-only: {string.Join(" | ", healthy.Select(k => $"{k}: gauge {extRes[k][6].GaugeCorankSpacelike}, massless 1/2 {extRes[k][6].MasslessSpinHalf}, 3/2 {extRes[k][6].MasslessSpinThreeHalf}, residue {extRes[k][6].Residue}"))}");
Predict("P6", "generic 26-word member with M-std: gauge corank 0 and no physical massless mode", genRes["M-std"].Take(5).All(r => r.GaugeCorankSpacelike == 0 && r.NullKernel == 0) ? "held" : "refuted",
    string.Join("; ", genRes["M-std"].Take(5).Select(r => $"gauge {r.GaugeCorankSpacelike}, null kernel {r.NullKernel}")));

// draft-literal member
var dStd = draftRes[("M-std", 1)]; var dStdNeg = draftRes[("M-std", -1)];
bool draftOk = healthy.All(k => draftRes[(k, 1)].GaugeCorankSpacelike == 0 && draftRes[(k, 1)].NullKernel == 64 && draftRes[(k, 1)].MasslessSpinHalf == 64 && draftRes[(k, 1)].MasslessSpinThreeHalf == 0
    && draftRes[(k, 1)].Physical.Count == 8 && draftRes[(k, 1)].Physical.Values.All(v => v == 8) && draftRes[(k, -1)].NullKernel == 64);
bool swapOk = support[("M-std", 1)] == (32, 0, 32, 32, 0) && support[("M-std", -1)] == (0, 32, 32, 0, 32);
string Sup((int A, int B, int Nu, int NuA, int NuB) x) => $"half A {x.A}, half B {x.B}, nu {x.Nu} (nu+ {x.NuA}, nu- {x.NuB})";
tables["draftLiteralMember"] = new Dictionary<string, object>
{
    ["definition"] = "nu^T C T^c zeta_c (the zeta-bar (d_A nu) and nu-bar (d_A^* zeta) terms of eq. 9.16/9.18: one real bilinear) + zeta_b^T C Gamma^{bac} T_a zeta_c (the reading of the term 'star eth d_A zeta' as the Rarita-Schwinger-type contraction; = zz14 - zz4 + zz1 - zz5), both with coefficient 1",
    ["masslessKernelSupport"] = support.ToDictionary(kv => $"{kv.Key.Item1}, s={kv.Key.Item2}", kv => (object)new Dictionary<string, int> { ["dimensionSupportedInHalfA"] = kv.Value.A, ["dimensionSupportedInHalfB"] = kv.Value.B, ["dimensionSupportedOnNu"] = kv.Value.Nu, ["dimensionSupportedOnNuPlus"] = kv.Value.NuA, ["dimensionSupportedOnNuMinus"] = kv.Value.NuB }),
    ["results"] = draftRes.ToDictionary(kv => $"{kv.Key.Item1}, s={kv.Key.Item2}", kv => (object)kv.Value.ToJson()),
};
Check("draft-literal-member-leaves-one-conjugate-pair-massless", draftOk,
    $"draft-literal member on the three healthy kinetic members: gauge corank 0 (the gauge invariance is broken), kernel at the null momentum 64 = 2 x 32: massless table (M-std, s = +1): {Tab(dStd.Physical)}: 8 modes of EACH helicity in EACH of the four classes: exactly one 16-type multiplet and one conjugate multiplet, helicity 1/2, no massless helicity 3/2. Residues: {string.Join("; ", healthy.Select(k => $"{k}: {draftRes[(k, 1)].Residue}"))}");
Check("the-sign-of-the-background-selects-the-half-of-the-untouched-nu", swapOk,
    $"where the chirality of the background does show (M-std): of the 64 massless modes of the draft-literal member, the dimension of the subspace supported inside one half / on nu is, for s = +1: {Sup(support[("M-std", 1)])}; for s = -1: {Sup(support[("M-std", -1)])}. One chirality of nu is left untouched (which one is fixed by s) and its massless partner is a conjugate-type multiplet mixing both halves: a vector-like pair, not a chiral remainder. This description is specific to M-std: M-nu-comp (nu is the compensator): s = +1: {Sup(support[("M-nu-comp", 1)])}; s = -1: {Sup(support[("M-nu-comp", -1)])}; M-zf-comp: s = +1: {Sup(support[("M-zf-comp", 1)])}; s = -1: {Sup(support[("M-zf-comp", -1)])}. The class-and-helicity table is the same vector-like one in all six cases");
Predict("P7", "draft-literal member: massless modes remain, equal numbers in both classes; gauge corank below 128", draftOk ? "held" : "refuted", dStd.Line());

// single words
var singleRows = new List<Dictionary<string, object>>();
foreach (var kin in healthy)
    for (int i = 0; i < words.Count; i++)
    {
        var r = singleRes[kin][i];
        singleRows.Add(new Dictionary<string, object>
        {
            ["word"] = words[i].Id, ["kineticMember"] = kin, ["gaugeCorank"] = r.GaugeCorankSpacelike, ["kernelAtNullMomentum"] = r.NullKernel, ["residue"] = r.Residue,
            ["masslessHelicityHalf"] = r.MasslessSpinHalf, ["masslessHelicityThreeHalf"] = r.MasslessSpinThreeHalf, ["netChiral_K1"] = r.NetChiral, ["masslessSectorHealthy_K2"] = r.ResidueHealthy,
        });
    }
tables["singleWords"] = singleRows;
var nz1Std = singleRes["M-std"][words.FindIndex(w => w.Id == "nz1")];
bool p8 = allCross && healthy.All(k => singleRes[k].All(r => !r.NetChiral));
Predict("P8", "a single projected nu-zeta word pairs one multiplet of one half with one conjugate-type multiplet of the other half; it never gaps one half and leaves the other", p8 ? "held" : "refuted",
    $"all 26 words are cross-half; no single word is net chiral. Not anticipated: with M-std the word nz1 alone gives NO mass (it couples nu to the pure-gauge trace): {nz1Std.Line()}");
int unhealthySingles = healthy.Sum(k => singleRes[k].Count(r => !r.ResidueHealthy));
Check("gauge-invariance-scrutiny", nz1Std.GaugeCorankSpacelike == 64 && !nz1Std.ResidueHealthy && nz1Std.MasslessSpinHalf == 704,
    $"the background terms and the fermionic gauge invariance (M-std: delta zeta_mu = p_mu eps, gauge corank 128): the word nz1 (the draft's zeta-bar T nu coupling) alone keeps corank {nz1Std.GaugeCorankSpacelike}, gives no mass (massless helicity-1/2 modes {nz1Std.MasslessSpinHalf}, as free) and produces residue {nz1Std.Residue}: {nz1Std.ResZero - nz1Std.GaugeCorankSpacelike} zero-norm on-shell solutions beyond the gauge kernel (K2 fails). Over the 78 single-word analyses K2 fails in {unhealthySingles}. Any 'massless' count on such members is not a physical spectrum; no chirality claim rests on them");

// rest-frame spectra
var restRows = new List<Dictionary<string, object>>();
foreach (var r in all.Where(x => x.Rest is not null)) restRows.Add(new Dictionary<string, object> { ["member"] = r.Label, ["kineticMember"] = r.Kinetic, ["restFrameSpectrum"] = r.Rest!.ToJson() });
tables["restFrameSpectra"] = restRows;
string Sq(MemberResult r) => string.Join(", ", r.Rest!.MassSquared.Select(m => $"{m.X} [{m.ModesPerSign} modes, time form ({m.Pos},{m.Neg},{m.Zero})]"));
var dr = dStd.Rest!;
bool draftSpec = dr.AllReal && dr.DistinctSquares == 3 && dr.RationalSquares == 3 && dr.ZeroRoots == 128
    && dr.MassSquared.Any(m => m.X == Fr.Of(16, 1) && m.ModesPerSign == 576 && m.Neg == 0) && dr.MassSquared.Any(m => m.X == Fr.Of(4, 1) && m.ModesPerSign == 128 && m.Neg == 0)
    && dr.MassSquared.Any(m => m.X == Fr.Of(240, 119) && m.ModesPerSign == 64 && m.Pos == 0 && m.Neg == 128);
bool draftUnhealthyEverywhere = healthy.All(k => draftRes[(k, 1)].ResNeg > 0 || draftRes[(k, 1)].Rest!.MassSquared.Any(m => m.Neg > 0) || !draftRes[(k, 1)].Rest!.AllReal);
Check("draft-literal-member-rest-frame-spectrum", draftSpec && draftUnhealthyEverywhere,
    $"M-std, draft-literal member, s = +1 (identical for s = -1: {Sq(dStdNeg) == Sq(dStd)}): rest-frame determinant: {dr.ZeroRoots} roots at E = 0 (the 64 massless modes, both signs), {dr.NonzeroRoots} non-zero roots, {dr.InfiniteRoots} at infinity (constraints); all {dr.DistinctNonzero} distinct non-zero roots real; values of E^2 (units of the background coefficient squared, kinetic normalisation of M-std; time form summed over the kernels at +E and -E): {Sq(dStd)}. Reading (inferred from the multiplicities, not computed): 576 = the exotic 144-type pair (Z- with Z+), 128 = a massive spin-3/2 16-type pair (64 helicity-3/2 + 64 helicity-1/2 modes, the latter were gauge), 64 = one massive family-type pair. The time form is positive on the first two and NEGATIVE on the 64-mode family-type pair: criterion K3 FAILS, that pair is a wrong-sign state. Ratios of E^2 to the smallest: {string.Join(" : ", dr.MassSquaredRatiosToSmallest)}. The same member on the other kinetic members: " +
    string.Join("; ", new[] { "M-nu-comp", "M-zf-comp" }.Select(k => $"{k}: rational E^2 {Sq(draftRes[(k, 1)])} of {draftRes[(k, 1)].Rest!.DistinctSquares} distinct, all real {draftRes[(k, 1)].Rest!.AllReal}, massless residue {draftRes[(k, 1)].Residue}")) +
    $". On each of the three healthy kinetic members the draft-literal member has one 64-mode sector of the wrong sign ({draftUnhealthyEverywhere}): the background terms break the fermionic gauge invariance without the tuning a consistent massive one-form spinor needs");
bool ratiosDiffer = Sq(draftRes[("M-nu-comp", 1)]) != Sq(dStd);
int genComplex = genRes["M-std"].Take(5).Concat(extRes["M-std"].Take(5)).Count(r => !r.Rest!.AllReal);
int genNeg = genRes["M-std"].Take(5).Concat(extRes["M-std"].Take(5)).Count(r => r.Rest!.MassSquared.Any(m => m.Neg > 0));
int genMulti = genRes["M-std"].Take(5).Concat(extRes["M-std"].Take(5)).Count(r => r.Rest!.DistinctSquares > 1);
Check("generic-member-spectra-and-health", genMulti == 10,
    $"M-std, the 10 generic members: more than one value of E^2 in {genMulti} of 10; NON-REAL rest-frame roots in {genComplex} of 10 (K3 fails), a negative time form on some rational-E^2 kernel in {genNeg} of 10. First 26-word member: {genRes["M-std"][0].Rest!.DistinctNonzero} distinct roots, {genRes["M-std"][0].Rest!.DistinctReal} real; rational E^2: {Sq(genRes["M-std"][0])}. First generic member on the other kinetic members: " +
    string.Join("; ", new[] { "M-nu-comp", "M-zf-comp" }.Select(k => $"{k}: 26-word: {genRes[k][0].Rest!.DistinctReal} real of {genRes[k][0].Rest!.DistinctNonzero}, rational E^2 {Sq(genRes[k][0])}; 52-word: {extRes[k][0].Rest!.DistinctReal} real of {extRes[k][0].Rest!.DistinctNonzero}, rational E^2 {Sq(extRes[k][0])}")) +
    ". Generic members are not healthy massive theories on M-std; health was not searched for systematically");
Predict("P10", "generic members have more than one mass value and at least one unhealthy feature", genMulti == 10 && genComplex + genNeg > 0 ? (genComplex == 10 ? "held" : "held in part") : "refuted",
    $"M-std: several values in {genMulti}/10; non-real roots in {genComplex}/10; negative time form on a rational kernel in {genNeg}/10");
Check("mass-ratios-depend-on-the-kinetic-normalisation-and-on-the-member", ratiosDiffer,
    $"the draft-literal member has E^2 values {Sq(dStd)} on M-std but {Sq(draftRes[("M-nu-comp", 1)])} on M-nu-comp and {Sq(draftRes[("M-zf-comp", 1)])} on M-zf-comp: the three healthy kinetic members normalise the sectors differently (K-level kinetic terms have one free normalisation per K-multiplet), so no ratio is an output of the construction. Within M-std (unit normalisation of every component): exotic : spin-3/2 = 16 : 4 for the draft-literal member, single word zz1: {Sq(singleRes["M-std"][words.FindIndex(w => w.Id == "zz1")])}; single word nn1: {Sq(singleRes["M-std"][words.FindIndex(w => w.Id == "nn1")])}");
Predict("P11", "mass ratios depend on the family parameters; no parameter-free ratio except inside single-word members", ratiosDiffer ? "held" : "refuted",
    "ratios change with the member and also with the kinetic member (not anticipated: the kinetic normalisation enters too)");

// health scan (not predicted; exploration): is any member with masses a healthy massive theory?
var scanMembers = new List<(string Label, (string, long, long, long)[] Terms, bool AllKinetic)>
{
    ("nn1 alone", new[] { ("nn1", 1L, 1L, 1L) }, true), ("zz1 alone", new[] { ("zz1", 1L, 1L, 1L) }, true), ("zz11 alone", new[] { ("zz11", 1L, 1L, 1L) }, true), ("zz13 alone", new[] { ("zz13", 1L, 1L, 1L) }, true),
    ("zeta_b^T C Gamma^{bc} (projector) zeta_c over all 14 indices: zz10 on theta (1 - s Omega) minus zz1", new[] { ("zz10", 1L, -1L, 1L), ("zz1", 1L, 1L, -1L) }, true),
    ("the same plus nn1", new[] { ("zz10", 1L, -1L, 1L), ("zz1", 1L, 1L, -1L), ("nn1", 1L, 1L, 1L) }, true),
    ("draft-literal zeta-zeta term alone", Draft(1).Skip(1).ToArray(), true), ("draft-literal zeta-zeta term plus nn1", Draft(1).Skip(1).Append(("nn1", 1L, 1L, 1L)).ToArray(), true),
};
for (int i = 0; i < 10; i++) scanMembers.Add(($"random nu-nu + zeta-zeta member #{i + 1} (32 coefficients)", Gen(1, true, w => w.Sector is "nu-nu" or "zeta-zeta"), false));
var scanRows = new List<Dictionary<string, object>>();
int scanCount = 0, scanHealthy = 0, scanMassive = 0; var scanHealthyList = new List<string>(); int scanChiral = 0;
foreach (var (label, terms, allKin) in scanMembers)
    foreach (var kin in allKin ? healthy : new[] { "M-std" })
    {
        var r = st.Analyse(label, kin, st.MassForm(terms), true, true);
        r.System = null;
        var rs = r.Rest!;
        bool massive = rs.MassSquared.Count > 0 || rs.DistinctSquares > 0;
        bool certified = r.ResidueHealthy && r.ResNeg == 0 && rs.AllReal && rs.RationalSquares == rs.DistinctSquares && rs.MassSquared.All(m => m.X.Sign > 0 && m.Neg == 0 && m.Zero == 0);
        scanCount++; if (massive) scanMassive++; if (r.NetChiral) scanChiral++;
        if (certified && massive) { scanHealthy++; scanHealthyList.Add($"{label} on {kin}: gauge {r.GaugeCorankSpacelike}, massless 1/2 {r.MasslessSpinHalf}, 3/2 {r.MasslessSpinThreeHalf}, E^2 {Sq(r)}"); }
        var row = r.ToJson(); row["certifiedHealthy_K2_and_K3_withAllEnergySquaredRational"] = certified && massive;
        scanRows.Add(row);
        Console.WriteLine($"   scan {(certified && massive ? "HEALTHY" : "-")} " + r.Line());
    }
tables["healthScan"] = new Dictionary<string, object>
{
    ["note"] = "exploration added after the first full run showed that the draft-literal member has a wrong-sign massive sector; not predicted in advance; 'certified' needs every E^2 rational (so that every time form could be evaluated exactly)",
    ["analyses"] = scanCount, ["withMassiveStates"] = scanMassive, ["certifiedHealthy"] = scanHealthy, ["certifiedHealthyMembers"] = scanHealthyList, ["netChiral"] = scanChiral, ["rows"] = scanRows,
};
Check("health-scan-of-massive-members", scanChiral == 0,
    $"exploration: {scanCount} further analyses (8 named members on the three healthy kinetic members, 10 random nu-nu + zeta-zeta members on M-std): net chiral {scanChiral}; certified healthy with massive states (K2 and K3, every E^2 rational and positive, every time form positive): {scanHealthy}. {(scanHealthyList.Count == 0 ? "None." : "They are: " + string.Join(" || ", scanHealthyList) + ".")} A member that gives masses to the one-form spinor and is certified healthy was {(scanHealthyList.Any(x => !x.StartsWith("nn1")) ? "found (listed)" : "NOT found in this scan")}; the scan is not exhaustive");

// =====================================================================================================
// F. Hermiticity: the two readings
// =====================================================================================================
var only0 = fm.SpinorOp(new[] { (0, fm.Id, 1L) });
var opRows = new List<Dictionary<string, object>>();
var nuOnly = new Dictionary<(long, long, bool), MemberResult>();
foreach (var (a, b) in new[] { (1L, 0L), (0L, 1L), (1L, 1L), (2L, 3L), (1L, 4L), (3L, -3L) })
    foreach (bool herm in new[] { true, false })
    {
        var r = st.Analyse($"nu alone: {a} nn1 + {b} nn2", "M-std", st.MassForm(new[] { ("nn1", 1L, 1L, a), ("nn2", 1L, 1L, b) }), herm, true, only0);
        nuOnly[(a, b, herm)] = r; opRows.Add(r.ToJson());
    }
string E2(MemberResult r) => r.Rest!.MassSquared.Count == 0 ? (r.Rest.NonzeroRoots == 0 && r.Rest.Reliable ? "none (all roots at E = 0)" : "?") : string.Join(",", r.Rest.MassSquared.Select(m => m.X.ToString()));
bool hermOk = nuOnly[(1, 0, false)].Rest!.Reliable && nuOnly[(1, 0, false)].Rest!.NonzeroRoots == 0 && nuOnly[(1, 0, false)].Rest!.ZeroRoots == 128 && nuOnly[(0, 1, false)].Rest!.NonzeroRoots == 0
    && E2(nuOnly[(1, 0, true)]) == "16" && E2(nuOnly[(0, 1, true)]) == "16"
    && E2(nuOnly[(1, 1, false)]) == "64" && E2(nuOnly[(2, 3, false)]) == "384" && E2(nuOnly[(1, 4, false)]) == "256";
tables["hermiticity"] = opRows;
Check("hermiticity-of-the-projected-nu-term", hermOk,
    "field nu alone (128 real components), form a nu^T C Gamma^a T0_a nu + b nu^T C T0_a Gamma^a nu = 4 nu^T C (a (1 + Omega) + b (1 - Omega)) nu. OPERATOR reading (barred field independent, not symmetrised): E^2 = " +
    string.Join("; ", new[] { (1L, 0L), (0L, 1L), (1L, 1L), (2L, 3L), (1L, 4L), (3L, -3L) }.Select(t => $"(a,b)=({t.Item1},{t.Item2}): {E2(nuOnly[(t.Item1, t.Item2, false)])}")) +
    ": the mass squared is 64 a b, the PRODUCT of the two chirality coefficients; a single projector (b = 0 or a = 0) gives no mass at all and leaves BOTH chiralities massless; opposite signs give a negative E^2. HERMITIAN reading (real fields): E^2 = " +
    string.Join("; ", new[] { (1L, 0L), (0L, 1L), (1L, 1L), (2L, 3L), (1L, 4L), (3L, -3L) }.Select(t => $"({t.Item1},{t.Item2}): {E2(nuOnly[(t.Item1, t.Item2, true)])}")) +
    ": 16 (a + b)^2: the projector drops out and all of nu gets one Dirac-type mass pairing nu+ with nu-. In neither reading does the projected term make one chirality heavy and leave the other light");
Predict("P9", "operator reading of the single nu-nu word: no massive root; Hermitian reading: all of nu massive with one mass", hermOk ? "held" : "refuted",
    $"operator (1,0): {E2(nuOnly[(1, 0, false)])}; Hermitian (1,0): E^2 = {E2(nuOnly[(1, 0, true)])}");

// full content, operator reading (M-dirac has no gauge kernel, so its determinant is available)
var opFull = new List<MemberResult>();
foreach (var kin in new[] { "M-std", "M-dirac" })
{
    opFull.Add(st.Analyse("draft-literal, operator reading (nz1 + zn1 + the zeta-zeta term)", kin, st.MassForm(Draft(1).Append(("zn1", 1L, 1L, 1L))), false, kin == "M-dirac"));
    opFull.Add(st.Analyse("generic 26-word member #1, operator reading", kin, st.MassForm(genMin[0]), false, kin == "M-dirac"));
}
foreach (var r in opFull) { Console.WriteLine("   " + r.Line()); r.System = null; }
tables["operatorReadingFullContent"] = opFull.Select(r => r.ToJson()).ToList();
Check("operator-reading-full-content", opFull.All(r => !r.NetChiral),
    "full content, operator reading (non-Hermitian; kernel dimensions only, no residue form exists): " + string.Join("; ", opFull.Select(r => $"{r.Label} on {r.Kinetic}: gauge {r.GaugeCorankSpacelike}, kernel at null momentum {r.NullKernel}, massless 1/2: {r.MasslessSpinHalf}, 3/2: {r.MasslessSpinThreeHalf}, net chiral {r.NetChiral}" + (r.Rest is null ? "" : $", rest-frame determinant: {(r.Rest.Reliable ? $"{r.Rest.ZeroRoots} roots at 0, {r.Rest.NonzeroRoots} non-zero, {r.Rest.DistinctReal} real of {r.Rest.DistinctNonzero} distinct" : r.Rest.SquareFreePolynomial)}"))) +
    ". No net chirality in the kernel count; the non-Hermitian reading is not a healthy theory and is reported for completeness only");

// =====================================================================================================
// G. The unhealthy reference member: a K1 flag and its scrutiny
// =====================================================================================================
var refRows = new List<Dictionary<string, object>>();
var refFlags = new List<string>();
bool allFlagsAreArtefacts = true; int flaggedModes = 0;
foreach (var (label, terms) in new (string, (string, long, long, long)[])[] { ("draft-literal (s = +1)", Draft(1)), ("generic 26-word member #1", genMin[0]), ("generic 52-word member #1", genExt[0]) }
    .Concat(words.Select(w => ($"single word {w.Id}", new[] { (w.Id, 1L, 1L, 1L) }))))
{
    var r = st.Analyse(label, "M-dirac", st.MassForm(terms), true, false);
    var row = r.ToJson();
    if (r.NetChiral)
    {
        var alg = r.System!.AlgebraicNullMultiplicity();
        row["algebraicMultiplicityOfTheNullMomentumByClassAndRotationLabel"] = alg is null ? "singular" : alg;
        bool algSym = alg is not null && alg.Values.Distinct().Count() == 1;
        refFlags.Add($"{label}: residue {r.Residue}, kernel table index {Tab(r.HalfIndex)}; algebraic multiplicities {(alg is null ? "n/a" : algSym ? $"all equal ({alg.Values.First()} per class and rotation label)" : Tab(alg))}");
        allFlagsAreArtefacts &= algSym && !r.ResidueHealthy && r.ResZero > r.GaugeCorankSpacelike;
        flaggedModes = Math.Max(flaggedModes, r.HalfIndex.Values.Sum(Math.Abs));
    }
    r.System = null;
    refRows.Add(row);
}
tables["unhealthyReferenceMember"] = refRows;
int refChiral = refRows.Count(r => (bool)r["netChiral_K1"]);
bool artefact = allFlagsAreArtefacts;
Check("criterion-k1-flags-on-the-unhealthy-reference-member-are-jordan-artefacts", artefact,
    $"M-dirac (phase653: wrong-sign modes, no gauge invariance; NOT a healthy member, used for no verdict), 29 members: K1 flags {refChiral} (the ten single nu-zeta / zeta-nu words; the kernel asymmetry is 8 modes per class, {flaggedModes} in all = the size of one 16-type multiplet, with the sign set by which projector the word carries). {(refFlags.Count == 0 ? "" : "Flagged: " + string.Join(" || ", refFlags.Take(3)) + " || ... (all in the output JSON). ")}Scrutiny (every flagged member: {allFlagsAreArtefacts}): on a flagged member the massless sector contains zero-norm solutions (the residue form has zeros without any gauge kernel) and the KERNEL at the null momentum is smaller than the algebraic multiplicity of the root, by different amounts for the two helicities; the algebraic multiplicity (root multiplicity of det H at the null momentum, block by block) is the same for both rotation labels in every class. The asymmetry is a non-diagonalisable (Jordan) structure (inferred cause: the word pairs a right-sign field with a wrong-sign one), not a chiral spectrum. Reported because K1 was fixed in advance and it fired");

// =====================================================================================================
// H. Controls
// =====================================================================================================
var controls = Controls.Run(fm, st, bl);
foreach (var c in controls) Check(c.Id, c.Passed, c.Detail);
tables["controls"] = controls.ToDictionary(c => c.Id, c => (object)c.Table);
Predict("P12", "controls: Dirac mass; chirally projected term (operator: no mass; Hermitian: one massive Dirac); Weyl + Majorana; toy index invariant", controls.All(c => c.Passed) ? "held" : "refuted in part",
    string.Join("; ", controls.Select(c => $"{c.Id}: {(c.Passed ? "ok" : "FAIL")}")));

// =====================================================================================================
// Verdict
// =====================================================================================================
bool noChirality = nChiral == 0 && calOk && mirror;
tables["verdict"] = new Dictionary<string, object>
{
    ["question"] = "does the chiral background T0 = c theta (1 + s Omega) leave a net-chiral massless fermion spectrum?",
    ["answer"] = noChirality ? "NO" : "see checks",
    ["netChiralMembersOnHealthyKineticSector"] = nChiral, ["analysesOnHealthyKineticSector"] = healthyAll.Count,
    ["proof"] = "the field content is R + conjugate(R) under the Lorentz algebra times any subalgebra of the internal spin(6,4) (computed: half B is half A with helicities reversed); a healthy quadratic action that is continuous in the background coefficients can only remove massless modes in conjugate pairs, so the index of every class stays at its free value, which is zero. Each background term is moreover cross-half (computed): no term can gap one half alone",
    ["whatTheBackgroundDoes"] = "pairs multiplets of half A with conjugate multiplets of half B; generic member: nothing massless; draft-literal member: one massless conjugate pair of 16-type multiplets (the nu of one half, selected by s, and a mixed partner), exotic pair and spin-3/2 pair and one family-type pair massive",
    ["k1FlagsOnTheUnhealthyReferenceKineticMember"] = refChiral,
    ["k1FlagsExplained"] = "single nu-zeta words on M-dirac: kernel asymmetry of one multiplet's size with zero-norm solutions; algebraic multiplicities symmetric; a non-diagonalisable structure on a kinetic member with wrong-sign modes, not a spectrum",
    ["choicesBeyondTheDraft"] = 12,
    ["status"] = "conditional on the bilinear family, the real-field reading, phase653's kinetic members and phase655's branch; flat background, quadratic order",
};
Predict("Q-main", "is the net chiral index non-zero for some member on a healthy kinetic member (the question of the phase)?", noChirality ? "answered NO" : "see checks", $"{nChiral} of {healthyAll.Count} (+ {scanChiral} of {scanCount} in the health scan); {refChiral} K1 flags on the unhealthy reference member, all Jordan artefacts: {allFlagsAreArtefacts}");

int passed = checks.Count(c => (bool)c["passed"]);
string status = passed == checks.Count
    ? (noChirality ? "chiral-background-fermion-spectrum-audit-complete-no-net-chirality" : "chiral-background-fermion-spectrum-audit-complete-net-chirality-flagged-review-required")
    : "chiral-background-fermion-spectrum-audit-complete-with-failed-checks-review-required";
double seconds = sw.Elapsed.TotalSeconds;
var full = new Dictionary<string, object>
{
    ["phaseId"] = "phase656-chiral-background-fermion-spectrum-audit",
    ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = checks.Count, ["checks"] = checks,
    ["predictions"] = predictions, ["promotedPhysicalMassClaimCount"] = 0,
    ["claimBoundary"] = "exploration under explicitly listed choices; not the author's theory; no prediction; every number is a property of the stated construction at quadratic order on a flat background, in units of the background coefficient; nothing is compared with any measurement",
    ["tables"] = tables, ["runtimeSeconds"] = Math.Round(seconds, 1),
};
var summary = new Dictionary<string, object>
{
    ["phaseId"] = "phase656-chiral-background-fermion-spectrum-audit",
    ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = checks.Count,
    ["checks"] = checks.Select(c => new Dictionary<string, object> { ["checkId"] = c["checkId"], ["passed"] = c["passed"], ["detail"] = c["detail"] }).ToList(),
    ["predictions"] = predictions, ["verdict"] = tables["verdict"], ["wordFamilySpanOnBackground"] = tables["wordFamilySpanOnBackground"],
    ["promotedPhysicalMassClaimCount"] = 0, ["runtimeSeconds"] = Math.Round(seconds, 1),
};
string dir = Path.Combine(FindStudyDir(), "output");
Directory.CreateDirectory(dir);
var opt = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(dir, "chiral_background_fermion_spectrum_audit.json"), JsonSerializer.Serialize(full, opt));
File.WriteAllText(Path.Combine(dir, "chiral_background_fermion_spectrum_audit_summary.json"), JsonSerializer.Serialize(summary, opt));
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
Console.WriteLine($"promotedPhysicalMassClaimCount: 0; runtime {seconds:F1} s");
return 0;

static string FindStudyDir()
{
    const string name = "phase656_chiral_background_fermion_spectrum_audit_001";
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

/// <summary>Deterministic small integers.</summary>
public sealed class Lcg656
{
    private ulong _s;
    public Lcg656(ulong seed) { _s = seed * 6364136223846793005UL + 1442695040888963407UL; Next(); Next(); }
    public ulong Next() { _s = _s * 6364136223846793005UL + 1442695040888963407UL; return _s >> 33; }
    public long NonZero(int bound) { long v = (long)(Next() % (ulong)(2 * bound)) - bound; return v >= 0 ? v + 1 : v; }
}
