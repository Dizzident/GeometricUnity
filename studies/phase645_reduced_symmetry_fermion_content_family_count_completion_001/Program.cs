using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using Phase629;
using Phase645;

// Phase645: reduced-symmetry fermion content and the family count.
// OUR construction in the spirit of the April 2021 draft; not the author's theory.
// Exact integer arithmetic only. Representation bookkeeping only: no dynamics, no spectrum, no quantity in
// physical units, no comparison with any measured value.

const string PhaseId = "phase645-reduced-symmetry-fermion-content-family-count-completion";
const string StudyDir = "studies/phase645_reduced_symmetry_fermion_content_family_count_completion_001";
string outputDir = Path.Combine(Directory.Exists(StudyDir) ? StudyDir : AppContext.BaseDirectory, "output");
Directory.CreateDirectory(outputDir);
var sw = Stopwatch.StartNew();

var checks = new List<Dictionary<string, object>>();
var predictions = new List<Dictionary<string, object>>();
var tables = new Dictionary<string, object>();
void Check(string id, string kind, bool passed, string detail)
{
    checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["kind"] = kind, ["passed"] = passed, ["detail"] = detail });
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}
void Prediction(string id, string statement, bool held, string observed)
{
    predictions.Add(new Dictionary<string, object> { ["predictionId"] = id, ["statement"] = statement, ["held"] = held, ["observed"] = observed });
    Check("prediction-" + id, "prediction", true, $"{(held ? "HELD" : "REFUTED")}: {statement} | observed: {observed}");
}

// =====================================================================================================
// PART A. The family count for a spinor plus spinor-valued forms in D = 4 + n, any internal rank r = n/2
// =====================================================================================================
// Weights of so(4+n,C): indices 0..r-1 internal, r and r+1 Lorentz. S^D_s = all sign patterns with minus-parity s
//   = (L; Delta_s) + (R; Delta_(1-s)),  L = Lorentz weights (+,+),(-,-) = (1/2,0),  R = (0,1/2).
// Conjugation of the real form: swap L <-> R and negate the internal weights.
string Half(int twice) => twice % 2 == 0 ? (twice / 2).ToString() : $"{twice}/2";
string LorentzName(int l1, int l2) => $"({Half((l1 + l2) / 2)},{Half((l1 - l2) / 2)})";
string InternalName(int[] h, int r)
{
    bool headOnes = h.Take(r - 1).All(x => x == 1);
    int last = h[r - 1];
    string basic = r == 5 ? "16" : "Delta";
    string big = r == 5 ? "144" : "R";
    string Tag(bool plus) => r == 5 ? (plus ? "" : "bar") : (plus ? "+" : "-");
    if (headOnes && System.Math.Abs(last) == 1) return basic + Tag(last > 0);
    if (r == 1 && System.Math.Abs(last) == 3) return big + Tag(last > 0);
    if (r >= 2 && h[0] == 3 && h.Skip(1).Take(r - 2).All(x => x == 1) && System.Math.Abs(last) == 1) return big + Tag(last > 0);
    if (h.Take(r).All(x => x == 0)) return "1";
    return "hw[" + string.Join(",", h.Take(r)) + "]/2";
}

var familyCountRows = new List<Dictionary<string, object>>();
var perDegree = new Dictionary<(int R, int K), (int LPlus, int LMinus, int RPlus, int RMinus)>();
var perPiece = new Dictionary<(int R, int K, int J), (int LPlus, int LMinus)>();
var closedUnderConjugation = new Dictionary<int, bool>();
bool allDimsOk = true;

void RunDimension(int r, int maxK)
{
    int rank = r + 2;
    var intIdx = Enumerable.Range(0, r).ToArray();
    var lor = new[] { r, r + 1 };
    var all = Enumerable.Range(0, rank).ToArray();
    var weyl = new WeylProduct(rank, intIdx, lor);
    bool closed = true;
    for (int k = 0; k <= maxK; k++)
    {
        int parity = k % 2; // 0-form in S+, 1-form in S-, 2-form in S+, ...
        var spinor = WSet.Spinor(rank, all, parity);
        int lp = 0, lm = 0, rp = 0, rm = 0;
        var whole = new WSet(rank);
        for (int j = 0; j <= System.Math.Min(k, 4); j++)
        {
            int m = k - j;
            if (m > 2 * r) continue;
            var piece = WSet.Tensor(WSet.Tensor(WSet.Exterior(rank, lor, j), WSet.Exterior(rank, intIdx, m)), spinor);
            whole = WSet.Sum(whole, piece);
            var dec = weyl.Decompose(piece);
            int plp = 0, plm = 0;
            var rows = new List<string>();
            foreach (var (hw, mult) in dec)
            {
                string ln = LorentzName(hw[r], hw[r + 1]), inn = InternalName(hw, r);
                rows.Add($"{mult} x {ln} (x) {inn} [dim {weyl.Dim(hw)}]");
                bool isL = hw[r] == 1 && hw[r + 1] == 1, isR = hw[r] == 1 && hw[r + 1] == -1;
                bool basicPlus = hw.Take(r - 1).All(x => x == 1) && hw[r - 1] == 1, basicMinus = hw.Take(r - 1).All(x => x == 1) && hw[r - 1] == -1;
                if (isL && basicPlus) { lp += mult; plp += mult; }
                if (isL && basicMinus) { lm += mult; plm += mult; }
                if (isR && basicPlus) rp += mult;
                if (isR && basicMinus) rm += mult;
            }
            perPiece[(r, k, j)] = (plp, plm);
            familyCountRows.Add(new Dictionary<string, object>
            {
                ["internalDimension"] = 2 * r, ["totalDimension"] = 4 + 2 * r, ["formDegree"] = k, ["tangentDegree"] = j, ["normalDegree"] = m,
                ["spinorChirality"] = parity == 0 ? "S+" : "S-", ["complexDimension"] = piece.Count,
                ["leftHandedBasicSpinorPlus"] = plp, ["leftHandedBasicSpinorMinus"] = plm, ["irreducibleContent"] = rows
            });
        }
        // conjugation closure of the carrier (swap L/R = flip the second Lorentz coordinate; negate internal weights)
        var conj = new WSet(rank);
        foreach (var (key, c) in whole.M)
        {
            var w = whole.Dec(key);
            for (int i = 0; i < r; i++) w[i] = -w[i];
            w[r + 1] = -w[r + 1];
            conj.Add(w, c);
        }
        closed &= conj.Same(whole);
        long expectDim = (long)Binomial(4 + 2 * r, k) * (1L << (r + 1));
        if (whole.Count != expectDim) allDimsOk = false;
        perDegree[(r, k)] = (lp, lm, rp, rm);
    }
    closedUnderConjugation[r] = closed;
}
static BigInteger Binomial(int n, int k)
{
    BigInteger b = 1;
    for (int i = 0; i < k; i++) b = b * (n - i) / (i + 1);
    return b;
}

var dimensionRuns = new (int R, int MaxK)[] { (1, 2), (3, 2), (5, 3), (7, 2), (4, 2) };
foreach (var (r, maxK) in dimensionRuns)
{
    var t = Stopwatch.StartNew();
    RunDimension(r, maxK);
    Console.WriteLine($"-- internal dimension {2 * r}: form degrees 0..{maxK} decomposed in {t.Elapsed.TotalSeconds:F1}s");
}
tables["familyCountByDimensionAndFormDegree"] = familyCountRows;

int[] oddRanks = { 1, 3, 5, 7 };
{
    bool ok = true;
    var parts = new List<string>();
    foreach (var r in oddRanks)
    {
        var d0 = perDegree[(r, 0)]; var d1 = perDegree[(r, 1)];
        int total = d0.LPlus + d1.LPlus, anti = d0.LMinus + d1.LMinus;
        int fromNu = perPiece[(r, 0, 0)].LPlus, fromTangent = perPiece[(r, 1, 1)].LPlus, fromNormal = perPiece[(r, 1, 0)].LPlus;
        ok &= total == 3 && anti == 0 && fromNu == 1 && fromTangent == 1 && fromNormal == 1
              && d0.RMinus + d1.RMinus == 3 && d0.RPlus + d1.RPlus == 0 && closedUnderConjugation[r];
        parts.Add($"n={2 * r} (D={4 + 2 * r}): (L;Delta+) x {total} = {fromNu} [0-form] + {fromTangent} [tangent trace] + {fromNormal} [normal trace], (L;Delta-) x {anti}, carrier self-conjugate: {closedUnderConjugation[r]}");
    }
    Check("family-count-three-independent-of-internal-dimension", "computed", ok,
        "half A = {spinor in S+, spinor-valued one-form in S-}, exact Weyl-formula decomposition under so(1,3) x so(n): " + string.Join("; ", parts) +
        ". The count 3 = 1 + 1 + 1 is the same for every internal dimension tested; it is fixed by the field content (form degrees 0 and 1), not by the number 14");
    Prediction("P2", "the count 3 is the same for n = 2, 6, 10, 14; for n = 8 the multiplicity is 3 but the internal spinor is self-conjugate",
        ok && perDegree[(4, 0)].LPlus + perDegree[(4, 1)].LPlus == 3 && !closedUnderConjugation[4],
        $"odd ranks all 3; n=8: (L;Delta+) x {perDegree[(4, 0)].LPlus + perDegree[(4, 1)].LPlus}, carrier closed under the L<->R, weight-negating conjugation: {closedUnderConjugation[4]} (Delta+ and Delta- are each self-conjugate there, so the half carries L(3 Delta+) + R(3 Delta-) with no complex internal representation)");
}
{
    var d = new List<string>();
    bool ok = true;
    foreach (var (r, maxK) in dimensionRuns.Where(x => x.R % 2 == 1))
        for (int k = 0; k <= maxK; k++)
        {
            int got = perDegree[(r, k)].LPlus, expected = System.Math.Min(k, 4) + 1;
            // n = 2 has no normal forms above degree 2; all tested (r,k) have k <= 2r
            ok &= got == expected && perDegree[(r, k)].LMinus == 0;
            d.Add($"n={2 * r},k={k}: {got}");
        }
    int zeroOneTwo = perDegree[(5, 0)].LPlus + perDegree[(5, 1)].LPlus + perDegree[(5, 2)].LPlus;
    Check("family-count-per-form-degree", "computed", ok,
        "multiplicity of (L;Delta+) in a spinor-valued k-form with chirality alternating in k (one per pair of tangent degree j <= min(k,4) and normal degree k-j): " + string.Join(", ", d) +
        $". A 0+1+2-form content would give {zeroOneTwo} for n=10; 0+1+2+3 gives {zeroOneTwo + perDegree[(5, 3)].LPlus}");
    Prediction("P3", "a spinor-valued k-form contributes min(k,4)+1: 1, 2, 3, 4 for k = 0..3; 0+1+2-form content gives 6", ok && zeroOneTwo == 6,
        $"n=10: {string.Join(",", Enumerable.Range(0, 4).Select(k => perDegree[(5, k)].LPlus))}; 0+1+2 total {zeroOneTwo}");
    Check("control-dimension-totals-all-form-degrees", "control", allDimsOk, "every Omega^k (x) S half has dimension binom(D,k) * 2^(D/2-1) in the weight model, for all (n,k) run");
}

// =====================================================================================================
// PART B. n = 10: sectors, handedness, Standard Model content (phase629 conventions)
// =====================================================================================================
const int Rk = 7;
int[] Int = { 0, 1, 2, 3, 4 }, Lor = { 5, 6 }, All = { 0, 1, 2, 3, 4, 5, 6 };
var weylLorInt = new WeylProduct(Rk, Int, Lor);
var weylInt = new WeylProduct(Rk, Int);
var weylK = new WeylProduct(Rk, new[] { 0, 1, 2 }, new[] { 3, 4 });
WSet S64(int s) => WSet.Spinor(Rk, All, s);
WSet S16(int s) => WSet.Spinor(Rk, Int, s);
var V4 = WSet.Vector(Rk, Lor);
var V10 = WSet.Vector(Rk, Int);
var V14 = WSet.Vector(Rk, All);

// left-handed internal weight multiset with Lorentz labels (a,b) = (2 j1, 2 j2), by Lorentz highest-weight peeling
WSet LeftInternal(WSet piece, int a, int b)
{
    int N(int[] h, int aa, int bb)
    {
        var w = (int[])h.Clone();
        w[5] = aa + bb; w[6] = aa - bb;
        return piece.Get(w);
    }
    var res = new WSet(Rk);
    foreach (var key in piece.M.Keys)
    {
        var w = piece.Dec(key);
        if (w[5] != a + b || w[6] != a - b) continue;
        var h = (int[])w.Clone(); h[5] = 0; h[6] = 0;
        int mult = N(h, a, b) - N(h, a + 2, b) - N(h, a, b + 2) + N(h, a + 2, b + 2);
        if (mult < 0) throw new InvalidOperationException("negative Lorentz multiplicity");
        if (mult > 0) res.Add(h, mult);
    }
    return res;
}
Dictionary<string, int> ToAlg(WSet s)
{
    var m = new Dictionary<string, int>();
    foreach (var (k, c) in s.M) Alg.Add(m, s.Dec(k), c);
    return m;
}
var std = new Convention();
Dictionary<Irrep, int> Sm(WSet s, Convention? c = null)
{
    var proj = Alg.ProjectAll(ToAlg(s), c ?? std);
    var dec = Alg.Decompose(proj);
    if (!Alg.SameProj(Alg.Reconstruct(dec), proj)) throw new InvalidOperationException("Standard Model decomposition failed character reconstruction");
    return dec;
}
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
Irrep I(int p, int q, int weakDim, int n) => new(0, 0, p, q, weakDim - 1, n);
Irrep[] fam = { I(1, 0, 2, 1), I(0, 1, 1, -4), I(0, 1, 1, 2), I(0, 0, 2, -3), I(0, 0, 1, 6) };
string[] famNames = { "(3,2)_1", "(3bar,1)_-4", "(3bar,1)_2", "(1,2)_-3", "(1,1)_6" };
int[] FamilyIndex(Dictionary<Irrep, int> inv) => fam.Select(f => inv.GetValueOrDefault(f) - inv.GetValueOrDefault(f.Conj())).ToArray();

// pieces of the two halves
var pieceSets = new Dictionary<string, WSet>();
for (int s = 0; s < 2; s++)
{
    string g = s == 0 ? "+" : "-";
    pieceSets[$"nu{g}"] = S64(s);
    pieceSets[$"zeta{g}.tangent"] = WSet.Tensor(V4, S64(s));
    pieceSets[$"zeta{g}.normal"] = WSet.Tensor(V10, S64(s));
}
// Lorentz x so(10) sector table of half A (and B)
var sectorRows = new List<Dictionary<string, object>>();
var sectorMult = new Dictionary<(string Piece, string Lorentz, string Internal), int>();
foreach (var (id, set) in pieceSets)
    foreach (var (hw, mult) in weylLorInt.Decompose(set))
    {
        string ln = LorentzName(hw[5], hw[6]), inn = InternalName(hw, 5);
        bool left = hw[5] + hw[6] > hw[5] - hw[6];
        sectorMult[(id, ln, inn)] = mult;
        sectorRows.Add(new Dictionary<string, object>
        {
            ["piece"] = id, ["half"] = id is "nu+" or "zeta-.tangent" or "zeta-.normal" ? "A" : "B",
            ["lorentz"] = ln, ["spin"] = hw[5] == 1 ? "1/2" : "3/2", ["handedness"] = left ? "left (j1 > j2)" : "right (j1 < j2); the conjugate of a left-handed row of the same piece",
            ["internal"] = inn, ["multiplicity"] = mult, ["complexDimension"] = weylLorInt.Dim(hw).ToString()
        });
    }
tables["sectorTableLorentzTimesInternal"] = sectorRows;
int SM(string piece, string lorentz, string intl) => sectorMult.GetValueOrDefault((piece, lorentz, intl));
{
    int n16 = SM("nu+", "(1/2,0)", "16") + SM("zeta-.tangent", "(1/2,0)", "16") + SM("zeta-.normal", "(1/2,0)", "16");
    int n16bar = SM("nu+", "(1/2,0)", "16bar") + SM("zeta-.tangent", "(1/2,0)", "16bar") + SM("zeta-.normal", "(1/2,0)", "16bar");
    bool ok = SM("nu+", "(1/2,0)", "16") == 1 && SM("zeta-.tangent", "(1/2,0)", "16") == 1 && SM("zeta-.normal", "(1/2,0)", "16") == 1 && n16 == 3 && n16bar == 0
        && SM("zeta-.tangent", "(1,1/2)", "16bar") == 1 && SM("zeta-.tangent", "(1,1/2)", "16") == 0 && SM("zeta-.normal", "(1/2,0)", "144bar") == 1 && SM("zeta-.normal", "(1/2,0)", "144") == 0
        && sectorRows.Count(r => (string)r["half"] == "A") == 10
        && pieceSets["nu+"].Count == 64 && pieceSets["zeta-.tangent"].Count + pieceSets["zeta-.normal"].Count == 896;
    Check("half-a-sector-list-three-left-handed-16", "computed", ok,
        $"half A = nu+ (64) + zeta- (896) = 960. Left-handed rows: (1/2,0;16) x {n16} = 1 [nu+] + 1 [4D gamma-trace of zeta_mu] + 1 [internal gamma-trace of zeta_n]; (1/2,0;16bar) x {n16bar}; (1,1/2;16bar) x {SM("zeta-.tangent", "(1,1/2)", "16bar")} [spin 3/2, from zeta_mu]; (1/2,0;144bar) x {SM("zeta-.normal", "(1/2,0)", "144bar")} [from zeta_n]. Each right-handed row is the conjugate of a left-handed row (real carrier). The main session's reading is confirmed");
    Prediction("P1", "half A: exactly 3 (L;16) = 1+1+1, no (L;16bar) at spin 1/2, one (1,1/2;16bar), one (L;144bar); 64 + 896 = 960", ok, $"(L;16) x {n16}, (L;16bar) x {n16bar}");
    // half B is the conjugate
    bool conjOk = SM("nu-", "(1/2,0)", "16bar") == 1 && SM("zeta+.tangent", "(1/2,0)", "16bar") == 1 && SM("zeta+.normal", "(1/2,0)", "16bar") == 1
        && SM("zeta+.tangent", "(1,1/2)", "16") == 1 && SM("zeta+.normal", "(1/2,0)", "144") == 1
        && SM("nu-", "(1/2,0)", "16") + SM("zeta+.tangent", "(1/2,0)", "16") + SM("zeta+.normal", "(1/2,0)", "16") == 0;
    Check("half-b-is-the-exact-conjugate", "computed", conjOk,
        "half B = nu- + zeta+: three (1/2,0;16bar) [mirror families], one (1,1/2;16) and one (1/2,0;144); no (1/2,0;16)");
}

// sectors as left-handed internal multisets
var sectors = new List<Sector>();
foreach (var (half, s) in new[] { ("A", 0), ("B", 1) })
{
    string g = s == 0 ? "+" : "-", zg = s == 0 ? "-" : "+";
    var nu = LeftInternal(pieceSets[$"nu{g}"], 1, 0);
    var tan12 = LeftInternal(pieceSets[$"zeta{zg}.tangent"], 1, 0);
    var tan32 = LeftInternal(pieceSets[$"zeta{zg}.tangent"], 2, 1);
    var nor12 = LeftInternal(pieceSets[$"zeta{zg}.normal"], 1, 0);
    var z = WSet.Minus(nor12, nu);
    sectors.Add(new Sector($"nu{g}", half, 1, "family", nu));
    sectors.Add(new Sector($"zeta{zg}.tangentTrace", half, 1, "family", tan12));
    sectors.Add(new Sector($"zeta{zg}.normalTrace", half, 1, "family", WSet.Minus(nor12, z)));
    sectors.Add(new Sector($"zeta{zg}.Z", half, 1, "Z", z));
    sectors.Add(new Sector($"zeta{zg}.Q", half, 3, "Q", tan32));
}
Sector Sec(string id) => sectors.Single(x => x.Id == id);
var W16 = S16(0); var W16bar = S16(1);
{
    var a = sectors.Where(x => x.Half == "A" && x.Kind == "family").ToList();
    bool sameWeights = a.All(x => x.W.Same(W16));
    var zDec = weylInt.Decompose(Sec("zeta-.Z").W);
    bool zIrreducible = zDec.Count == 1 && zDec[0].Mult == 1 && zDec[0].Hw.Take(5).SequenceEqual(new[] { 3, 1, 1, 1, -1 }) && Sec("zeta-.Z").W.Count == 144;
    bool qOk = Sec("zeta-.Q").W.Same(W16bar);
    // signed Standard Model content in every phase629 convention
    bool allConventions = true; int conventions = 0;
    foreach (bool weakSum in new[] { true, false })
        foreach (int ys in new[] { 1, -1 })
            foreach (bool cf in new[] { false, true })
            {
                var conv = new Convention { WeakIsSum = weakSum, YSign = ys, ColourFlip = cf };
                var c0 = Sm(a[0].W, conv);
                allConventions &= a.All(x => Alg.SameIrreps(Sm(x.W, conv), c0));
                conventions++;
            }
    var famContent = Sm(a[0].W);
    var expected16 = new Dictionary<Irrep, int> { [fam[0]] = 1, [fam[1]] = 1, [fam[2]] = 1, [fam[3]] = 1, [fam[4]] = 1, [I(0, 0, 1, 0)] = 1 };
    bool smOk = Alg.SameIrreps(famContent, expected16);
    var qContent = Sm(Sec("zeta-.Q").W);
    bool qIsConj = Alg.SameIrreps(qContent, Alg.ConjAll(famContent));
    Check("three-families-identical-signed-content", "computed", sameWeights && allConventions && smOk,
        $"the left-handed internal weight multisets of nu+, tangentTrace(zeta-), normalTrace(zeta-) are identical (= the 16 with an even number of minus signs): {sameWeights}; identical signed Standard Model content in all {conventions} phase629 naming conventions: {allConventions}; standard convention: {Show(famContent)} (n = 6Y). Three families of one handedness, not two plus a mirror");
    Check("spin-three-halves-sector-is-a-conjugate-family", "computed", qOk && qIsConj,
        $"Q- = the (1,1/2) part of zeta_mu: internal multiset = 16bar: {qOk}; content {Show(qContent)} = the conjugate of a family: {qIsConj}. Relative to the three families it is an ANTI-family at spin 3/2");
    Check("z-sector-is-one-irreducible-144bar", "computed", zIrreducible,
        "Z- = normal components minus their internal gamma-trace: a single irreducible of so(10) with highest weight (3,1,1,1,-1)/2, dimension 144, the traceless part of 10 (x) 16bar");
    tables["familyContent"] = Ordered(famContent).Select(kv => new Dictionary<string, object> { ["colour"] = kv.Key.ColourName, ["weakDim"] = kv.Key.WeakDim, ["n"] = kv.Key.N, ["y"] = YOf(kv.Key.N), ["multiplicity"] = kv.Value }).ToList();
}

// ---- the 144bar block: Standard Model and k content -------------------------------------------------
var zInv = Sm(Sec("zeta-.Z").W);
int zVectorLike = 0, zChiral = 0;
int[] zIndex = FamilyIndex(zInv);
{
    var rows = new List<Dictionary<string, object>>();
    foreach (var (r, m) in Ordered(zInv))
    {
        bool self = r.P == r.Q && r.N == 0;
        int mc = self ? m : zInv.GetValueOrDefault(r.Conj());
        int paired = self ? m : System.Math.Min(m, mc);
        int net = self ? 0 : m - mc;
        zVectorLike += paired * r.InternalDim;
        zChiral += (m - paired) * r.InternalDim;
        rows.Add(new Dictionary<string, object>
        {
            ["colour"] = r.ColourName, ["weakDim"] = r.WeakDim, ["n"] = r.N, ["y"] = YOf(r.N), ["multiplicity"] = m,
            ["conjugateMultiplicity"] = self ? "self-conjugate" : mc.ToString(), ["netIndex"] = net,
            ["status"] = self ? "self-conjugate (real): can be paired with itself" : net == 0 ? "vector-like inside the 144bar" : paired > 0 ? $"{paired} vector-like pair(s) inside the 144bar, net {net} chiral" : "chiral",
            ["familyType"] = fam.Contains(r) ? "family-type" : fam.Contains(r.Conj()) ? "conjugate-family-type" : "exotic"
        });
    }
    tables["zSectorStandardModelContent"] = rows;
    var kDec = weylK.Decompose(Sec("zeta-.Z").W);
    string kNames = string.Join(" + ", kDec.Select(x => (x.Mult > 1 ? x.Mult + "*" : "") + KName(x.Hw)));
    var kFam = weylK.Decompose(W16);
    bool containsFamilyK = kFam.All(f => kDec.Any(x => x.Hw.SequenceEqual(f.Hw)));
    tables["zSectorCompactContent"] = kNames;
    tables["familyCompactContent"] = string.Join(" + ", kFam.Select(x => KName(x.Hw)));
    bool ok = zIndex.SequenceEqual(new[] { 3, 2, 1, 1, 1 }) && zVectorLike + zChiral == 144;
    Check("z-sector-standard-model-content", "computed", ok,
        $"Z- (144bar): {Show(zInv)}. Net index {Show(Alg.NetIndex(zInv))}. Family-type index ({string.Join(",", zIndex)}) for {string.Join(", ", famNames)}. Vector-like inside itself: {zVectorLike} states; chiral under the Standard Model algebra: {zChiral} states. Under k = so(6)+so(4): {kNames}; the family is {tables["familyCompactContent"]}; Z- contains a k-level copy of the family representation: {containsFamilyK}");
    Prediction("P6", "Z-: family-type index (3,2,1,1,1); 34 states vector-like inside it, 110 chiral; k-content (4,2,1)+(4bar,1,2)+(20,2,1)+(20bar,1,2)+(4bar,3,2)+(4,2,3)",
        ok && zVectorLike == 34 && zChiral == 110 && containsFamilyK && kDec.Count == 6, $"index ({string.Join(",", zIndex)}); vector-like {zVectorLike}, chiral {zChiral}; k: {kNames}");
}
string KName(int[] hw)
{
    var d3 = new[] { hw[0], hw[1], hw[2] };
    BigInteger dim = Alg.WeylDimD(d3);
    string bar = hw[2] < 0 ? "bar" : "";
    int a = (hw[3] + hw[4]) / 2, b = (hw[3] - hw[4]) / 2;
    return $"({dim}{bar};{a + 1},{b + 1})";
}

// =====================================================================================================
// PART C. Bilinear pairings and what can be lifted
// =====================================================================================================
// A Lorentz-invariant non-derivative bilinear of two left-handed fields exists only between equal spins:
// (1/2,0)x(1/2,0) and (1,1/2)x(1,1/2) each contain the Lorentz scalar once, (1,1/2)x(1/2,0) does not.
// The Lorentz invariant is antisymmetric in both cases, so with anticommuting fields the internal x flavour
// form is symmetric: a single sector pairs with itself through Sym^2 only.
int[] zeroW = new int[Rk];
int[] r0 = { 2, 2, 2, 2, -2, 0, 0 }, r0bar = { 2, 2, -2, 2, -2, 0, 0 };
var su3Shifts = new (int D1, int D2, int Sign)[] { (0, 0, 1), (2, -1, -1), (-1, 2, -1), (0, 3, 1), (3, 0, 1), (2, 2, -1) };
int EmSinglets(WSet s)
{
    // singlets of su(3) + u(1)_em, 6Q = 3*(2 T3) + n
    var proj = Alg.ProjectAll(ToAlg(s), std);
    var n = new Dictionary<(int, int), int>();
    foreach (var (k, c) in proj)
        if (3 * k.Item5 + k.Item6 == 0) n[(k.Item3, k.Item4)] = n.GetValueOrDefault((k.Item3, k.Item4)) + c;
    int mult = 0;
    foreach (var (d1, d2, sg) in su3Shifts) mult += sg * n.GetValueOrDefault((d1, d2));
    return mult;
}
Dictionary<string, object> PairRow(string x, string y, string spin, string part, WSet product)
{
    var smDec = Sm(product);
    int h = smDec.GetValueOrDefault(I(0, 0, 1, 0));
    int so10 = weylInt.Mult(product, zeroW), k = weylK.Mult(product, zeroW);
    int lin = weylK.Mult(product, r0) + weylK.Mult(product, r0bar);
    int dUp = smDec.GetValueOrDefault(I(0, 0, 2, 3)), dDown = smDec.GetValueOrDefault(I(0, 0, 2, -3));
    int em = EmSinglets(product);
    string level = so10 > 0 ? "bare term invariant under the full internal algebra"
        : k > 0 ? "bare term invariant under k only (needs the compact dressing)"
        : h > 0 ? (lin > 0 ? "electroweak-preserving, induced by v0 (reached linearly in the five-form)" : "electroweak-preserving, only at higher order in v0")
        : dUp + dDown > 0 ? "electroweak doublet only" : em > 0 ? "only higher electroweak-breaking representations" : "none";
    return new Dictionary<string, object>
    {
        ["x"] = x, ["y"] = y, ["spin"] = spin, ["part"] = part, ["dimension"] = product.Count,
        ["singletsOfFullInternalAlgebra"] = so10, ["singletsOfK"] = k, ["singletsOfH"] = h, ["v0LinearChannels"] = lin,
        ["doubletsYPlusHalf"] = dUp, ["doubletsYMinusHalf"] = dDown, ["singletsOfColourTimesElectromagnetism"] = em, ["lowestLevel"] = level
    };
}
var pairRows = new List<Dictionary<string, object>>();
Dictionary<string, object> AddPair(string x, string y, string spin, string part, WSet product) { var r = PairRow(x, y, spin, part, product); pairRows.Add(r); return r; }
var W144bar = Sec("zeta-.Z").W; var W144 = Sec("zeta+.Z").W;
var rowFamSym = AddPair("family 16 (A)", "family 16 (A)", "1/2", "symmetric square (symmetric family matrix)", W16.Square(1));
var rowFamAlt = AddPair("family 16 (A)", "family 16 (A)", "1/2", "exterior square (antisymmetric family matrix)", W16.Square(-1));
var rowFamZm = AddPair("family 16 (A)", "Z- 144bar (A)", "1/2", "full product", WSet.Tensor(W16, W144bar));
var rowFamMirror = AddPair("family 16 (A)", "mirror family 16bar (B)", "1/2", "full product", WSet.Tensor(W16, W16bar));
var rowFamZp = AddPair("family 16 (A)", "Z+ 144 (B)", "1/2", "full product", WSet.Tensor(W16, W144));
var rowZmZm = AddPair("Z- 144bar (A)", "Z- 144bar (A)", "1/2", "symmetric square (single sector)", W144bar.Square(1));
var rowZmMirror = AddPair("Z- 144bar (A)", "mirror family 16bar (B)", "1/2", "full product", WSet.Tensor(W144bar, W16bar));
var rowZmZp = AddPair("Z- 144bar (A)", "Z+ 144 (B)", "1/2", "full product", WSet.Tensor(W144bar, W144));
var rowQmQm = AddPair("Q- 16bar (A)", "Q- 16bar (A)", "3/2", "symmetric square (single sector)", W16bar.Square(1));
var rowQmQp = AddPair("Q- 16bar (A)", "Q+ 16 (B)", "3/2", "full product", WSet.Tensor(W16bar, W16));
tables["bilinearPairings"] = pairRows;
int V(Dictionary<string, object> row, string key) => (int)row[key];
{
    // v0 controls
    var lam5 = WSet.Exterior(Rk, Int, 5);
    bool v0Ok = lam5.Count == 252 && weylK.Mult(lam5, r0) == 1 && weylK.Mult(lam5, r0bar) == 1 && lam5.Get(r0) == 1 && lam5.Get(r0.Select(x => -x).ToArray()) == 1
        && Sm(lam5).GetValueOrDefault(I(0, 0, 1, 0)) == 2;
    var nn = new[] { -2, -2, -2, -2, 2, 0, 0 };
    var sym16 = W16.Square(1);
    bool nnOk = sym16.Get(nn) == 1 && Alg.Project(new[] { -1, -1, -1, -1, 1, 0, 0 }, std) == (0, 0, 0, 0, 0, 0) && W16.Get(new[] { -1, -1, -1, -1, 1, 0, 0 }) == 1
        && weylK.Mult(sym16, r0bar) == 1 && weylK.Mult(sym16, r0) == 0;
    Check("control-v0-channel", "control", v0Ok && nnOk,
        $"the five-form (252) contains the k-irreducibles (10;1,3) and (10bar;1,3) once each; the weights +-(1,1,1,1,-1) of v0 = Re(z0 z1 z2 z3 zbar4) (phase641) are their extreme weights, multiplicity 1, and the five-form has exactly 2 h-singlets (Re and Im): {v0Ok}. In Sym^2(16) the product [N,N] has weight (-1,-1,-1,-1,1), multiplicity 1, and is the extreme weight of the single (10bar;1,3) there: the Majorana-type entry is reached linearly in v0 and is the only h-singlet (phase641/643 reproduced at weight level): {nnOk}");
    bool lorentzOk = LorentzScalarCount(1, 0, 1, 0) == 1 && LorentzScalarCount(2, 1, 2, 1) == 1 && LorentzScalarCount(2, 1, 1, 0) == 0;
    Check("lorentz-scalar-bilinears-are-diagonal-in-spin", "computed", lorentzOk,
        "weight count: (1/2,0)x(1/2,0) and (1,1/2)x(1,1/2) contain the Lorentz scalar exactly once, (1,1/2)x(1/2,0) does not. The spin-3/2 sector can pair only with a spin-3/2 sector");
    bool ok = V(rowFamSym, "singletsOfH") == 1 && V(rowFamAlt, "singletsOfH") == 0 && V(rowFamSym, "singletsOfK") == 0 && V(rowFamSym, "v0LinearChannels") == 1
        && V(rowZmZp, "singletsOfFullInternalAlgebra") == 1 && V(rowQmQp, "singletsOfFullInternalAlgebra") == 1 && V(rowFamMirror, "singletsOfFullInternalAlgebra") == 1
        && V(rowFamZp, "singletsOfFullInternalAlgebra") == 0 && V(rowFamZm, "singletsOfFullInternalAlgebra") == 0;
    Check("bilinear-pairing-table", "computed", ok, string.Join(" | ", pairRows.Select(r =>
        $"{r["x"]} x {r["y"]} [{r["part"]}]: full-algebra singlets {r["singletsOfFullInternalAlgebra"]}, k-singlets {r["singletsOfK"]}, h-singlets {r["singletsOfH"]}, v0-linear channels {r["v0LinearChannels"]}, doublets {r["doubletsYPlusHalf"]}+{r["doubletsYMinusHalf"]}")));
    Prediction("P9", "16 (x) Z+ contains exactly 2 k-singlets and no singlet of the full internal algebra: the origin families are not protected, only the number 3",
        V(rowFamZp, "singletsOfK") == 2 && V(rowFamZp, "singletsOfFullInternalAlgebra") == 0,
        $"k-singlets {V(rowFamZp, "singletsOfK")}, full-algebra singlets {V(rowFamZp, "singletsOfFullInternalAlgebra")}, h-singlets {V(rowFamZp, "singletsOfH")}; 16 (x) Z-: k {V(rowFamZm, "singletsOfK")}, h {V(rowFamZm, "singletsOfH")}, v0-linear {V(rowFamZm, "v0LinearChannels")}");
}
int LorentzScalarCount(int a1, int b1, int a2, int b2)
{
    // multiplicity of (0,0) in (a1,b1) x (a2,b2) for sl2 x sl2: delta(a1,a2) delta(b1,b2)
    WSet Irr(int a, int b)
    {
        var s = new WSet(Rk);
        for (int x = -a; x <= a; x += 2) for (int y = -b; y <= b; y += 2) { var w = new int[Rk]; w[5] = x + y; w[6] = x - y; s.Add(w, 1); }
        return s;
    }
    return new WeylProduct(Rk, Lor).Mult(WSet.Tensor(Irr(a1, b1), Irr(a2, b2)), zeroW);
}

// ---- maximal rank of an invariant mass pairing ------------------------------------------------------
// W = sum m_r r. Complex pair (r, rbar): an arbitrary m_r x m_rbar block, generic rank min; real self-conjugate r:
// symmetric m x m block, generic rank m; pseudoreal r: antisymmetric m x m block, generic rank m - (m mod 2).
(Dictionary<Irrep, int> Remainder, int Paired, int Parameters) HRemainder(WSet w)
{
    var inv = w.Count == 0 ? new Dictionary<Irrep, int>() : Sm(w);
    var rem = new Dictionary<Irrep, int>();
    int paired = 0, par = 0;
    foreach (var (r, m) in inv)
    {
        bool self = r.P == r.Q && r.N == 0;
        if (self)
        {
            bool pseudo = r.T % 2 == 1;
            int left = pseudo ? m % 2 : 0;
            if (left > 0) rem[r] = left;
            paired += (m - left) * r.InternalDim;
            par += pseudo ? m * (m - 1) / 2 : m * (m + 1) / 2;
        }
        else
        {
            int mc = inv.GetValueOrDefault(r.Conj());
            if (m > mc) rem[r] = m - mc;
            paired += System.Math.Min(m, mc) * r.InternalDim;
            if (r.N > 0 || (r.N == 0 && r.P > r.Q)) par += m * mc;
        }
    }
    return (rem, paired, par);
}
(List<(int[] Hw, int Mult)> Remainder, int Paired, int Parameters) GenericRemainder(WSet w, WeylProduct weyl, int conjCoordinate, Func<int[], bool> pseudoreal)
{
    var dec = w.Count == 0 ? new List<(int[] Hw, int Mult)>() : weyl.Decompose(w);
    string Key(int[] h) => string.Join(",", h);
    var lookup = dec.ToDictionary(x => Key(x.Hw), x => x.Mult);
    var rem = new List<(int[], int)>();
    int paired = 0, par = 0;
    foreach (var (hw, m) in dec)
    {
        var c = (int[])hw.Clone(); c[conjCoordinate] = -c[conjCoordinate];
        int dim = (int)weyl.Dim(hw);
        if (hw[conjCoordinate] == 0)
        {
            bool pseudo = pseudoreal(hw);
            int left = pseudo ? m % 2 : 0;
            if (left > 0) rem.Add((hw, left));
            paired += (m - left) * dim;
            par += pseudo ? m * (m - 1) / 2 : m * (m + 1) / 2;
        }
        else
        {
            int mc = lookup.GetValueOrDefault(Key(c));
            if (m > mc) rem.Add((hw, m - mc));
            paired += System.Math.Min(m, mc) * dim;
            if (hw[conjCoordinate] > 0) par += m * mc;
        }
    }
    return (rem, paired, par);
}
WSet Total(IEnumerable<Sector> sel, int spin)
{
    var t = new WSet(Rk);
    foreach (var s in sel.Where(x => x.Spin == spin)) t = WSet.Sum(t, s.W);
    return t;
}
string ShowK(List<(int[] Hw, int Mult)> l) => l.Count == 0 ? "(empty)" : string.Join(" + ", l.Select(x => (x.Mult > 1 ? x.Mult + "*" : "") + KName(x.Hw)));
string Show10(List<(int[] Hw, int Mult)> l) => l.Count == 0 ? "(empty)" : string.Join(" + ", l.Select(x => (x.Mult > 1 ? x.Mult + "*" : "") + InternalName(x.Hw, 5)));
var threeFamilies = fam.ToDictionary(f => f, _ => 3);
var halfA = sectors.Where(x => x.Half == "A").ToList();
var halfBIds = sectors.Where(x => x.Half == "B").Select(x => x.Id).ToArray();

var levelRows = new List<Dictionary<string, object>>();
bool parameterCountsAgree = true;
Dictionary<string, object> Levels(string name, List<Sector> sel)
{
    var row = new Dictionary<string, object> { ["selection"] = name, ["sectors"] = sel.Select(x => x.Id).ToList() };
    foreach (int spin in new[] { 1, 3 })
    {
        var w = Total(sel, spin);
        string tag = spin == 1 ? "SpinHalf" : "SpinThreeHalves";
        var full = GenericRemainder(w, weylInt, 4, _ => false);
        var k = GenericRemainder(w, weylK, 2, hw => hw[3] % 2 != 0);
        var h = HRemainder(w);
        if (w.Count > 0)
        {
            var sym = w.Square(1);
            parameterCountsAgree &= weylInt.Mult(sym, zeroW) == full.Parameters && weylK.Mult(sym, zeroW) == k.Parameters && Sm(sym).GetValueOrDefault(I(0, 0, 1, 0)) == h.Parameters;
        }
        row["states" + tag] = w.Count;
        row["fullInternalAlgebraPaired" + tag] = full.Paired; row["fullInternalAlgebraUnpaired" + tag] = Show10(full.Remainder); row["fullInternalAlgebraInvariantTerms" + tag] = full.Parameters;
        row["kPaired" + tag] = k.Paired; row["kUnpaired" + tag] = ShowK(k.Remainder); row["kInvariantTerms" + tag] = k.Parameters;
        row["hPaired" + tag] = h.Paired; row["hUnpaired" + tag] = Show(h.Remainder); row["hInvariantTerms" + tag] = h.Parameters;
        row["hUnpairedStates" + tag] = Alg.DimOf(h.Remainder);
        row["hUnpairedFamilyIndex" + tag] = FamilyIndex(h.Remainder);
    }
    levelRows.Add(row);
    return row;
}
var lvA = Levels("half A", halfA);
var lvZonly = Levels("Z- alone", new List<Sector> { Sec("zeta-.Z") });
var lvAZ = Levels("half A + Z+", halfA.Append(Sec("zeta+.Z")).ToList());
var lvAQ = Levels("half A + Q+", halfA.Append(Sec("zeta+.Q")).ToList());
var lvAZQ = Levels("half A + Z+ + Q+", halfA.Append(Sec("zeta+.Z")).Append(Sec("zeta+.Q")).ToList());
tables["maximalPairingByLevel"] = levelRows;
Check("control-invariant-term-counts-agree-with-symmetric-square", "control", parameterCountsAgree,
    "for every selection and each of the three algebras (full internal, k, h) the number of independent invariant mass terms predicted by the pairing rule (complex pairs m*mbar, real m(m+1)/2, pseudoreal m(m-1)/2) equals the exact number of singlets in the symmetric square of the whole field space: the reality assignments and the generic-rank rule are consistent");
{
    var idxA = (int[])lvA["hUnpairedFamilyIndexSpinHalf"];
    bool kNothing = (int)lvA["kPairedSpinHalf"] == 0 && (int)lvA["kPairedSpinThreeHalves"] == 0;
    bool ok = idxA.SequenceEqual(new[] { 6, 5, 4, 4, 4 }) && (int)lvA["hUnpairedStatesSpinThreeHalves"] == 15;
    Check("half-a-alone-cannot-be-reduced-to-three-families", "computed", ok && kNothing,
        $"half A alone. k-invariant bare terms: paired states spin 1/2 = {lvA["kPairedSpinHalf"]}, spin 3/2 = {lvA["kPairedSpinThreeHalves"]} (no conjugate pair of k-irreducibles exists). Standard-Model-invariant terms (generic, any order in v0): spin 1/2 paired {lvA["hPairedSpinHalf"]} of {lvA["statesSpinHalf"]}, unpaired {lvA["hUnpairedStatesSpinHalf"]} states = {lvA["hUnpairedSpinHalf"]}, family-type index ({string.Join(",", idxA)}); spin 3/2 paired {lvA["hPairedSpinThreeHalves"]} of 16, unpaired {lvA["hUnpairedSpinThreeHalves"]}. Z- by itself: paired {lvZonly["hPairedSpinHalf"]}, unpaired {lvZonly["hUnpairedStatesSpinHalf"]}. The unpaired states are chiral under the Standard Model algebra and can only be paired by electroweak-breaking terms");
    Prediction("P7", "half A alone: k-invariant terms pair nothing; h-invariant terms leave index (6,5,4,4,4) plus exotics at spin 1/2 and 15 states at spin 3/2", ok && kNothing,
        $"k paired {lvA["kPairedSpinHalf"]}/{lvA["kPairedSpinThreeHalves"]}; index ({string.Join(",", idxA)}); spin-3/2 unpaired states {lvA["hUnpairedStatesSpinThreeHalves"]}");
    Check("control-phase638-half-a-index-reproduced", "control", idxA.SequenceEqual(new[] { 6, 5, 4, 4, 4 }) && FamilyIndex(Sm(Total(halfA, 1))).SequenceEqual(new[] { 6, 5, 4, 4, 4 }),
        "half A spin-1/2 family-type index (6,5,4,4,4) as in phase629/638");
}

// all 32 subsets of half-B sectors added to half A
var subsetRows = new List<Dictionary<string, object>>();
var cleanThree = new List<string[]>();
for (int mask = 0; mask < 1 << halfBIds.Length; mask++)
{
    var added = halfBIds.Where((_, i) => (mask >> i & 1) == 1).ToArray();
    var sel = halfA.Concat(added.Select(Sec)).ToList();
    var h12 = HRemainder(Total(sel, 1)); var h32 = HRemainder(Total(sel, 3));
    bool exactlyThree = Alg.SameIrreps(h12.Remainder, threeFamilies) && h32.Remainder.Count == 0;
    if (exactlyThree) cleanThree.Add(added);
    subsetRows.Add(new Dictionary<string, object>
    {
        ["addedFromHalfB"] = added, ["unpairedSpinHalfStates"] = Alg.DimOf(h12.Remainder), ["unpairedSpinHalfFamilyIndex"] = FamilyIndex(h12.Remainder),
        ["unpairedSpinHalf"] = Show(h12.Remainder), ["unpairedSpinThreeHalves"] = Show(h32.Remainder), ["exactlyThreeFamiliesAndNothingElse"] = exactlyThree
    });
}
tables["halfBSubsetsAddedToHalfA"] = subsetRows;
{
    bool unique = cleanThree.Count == 1 && cleanThree[0].OrderBy(x => x).SequenceEqual(new[] { "zeta+.Q", "zeta+.Z" });
    var kRem = (string)lvAZQ["kUnpairedSpinHalf"];
    bool kThree = (int)lvAZQ["kPairedSpinHalf"] == 288 && (int)lvAZQ["kPairedSpinThreeHalves"] == 32 && (int)lvAZQ["fullInternalAlgebraPairedSpinHalf"] == 288;
    bool hThree = Alg.SameIrreps(HRemainder(Total(halfA.Append(Sec("zeta+.Z")).Append(Sec("zeta+.Q")), 1)).Remainder, threeFamilies) && (int)lvAZQ["hUnpairedStatesSpinHalf"] == 45;
    Check("minimal-half-b-sectors-for-three-light-families", "computed", unique && kThree && hThree,
        $"of the 32 subsets of half-B sectors added to all of half A, exactly {cleanThree.Count} leave(s) exactly three families and nothing else after generic Standard-Model-invariant terms: {{{string.Join(", ", cleanThree.Select(c => string.Join(" + ", c)))}}}. With Z+ and Q+: terms invariant under the full internal algebra already pair {lvAZQ["fullInternalAlgebraPairedSpinHalf"]} spin-1/2 states (Z- with Z+) and {lvAZQ["fullInternalAlgebraPairedSpinThreeHalves"]} spin-3/2 states (Q- with Q+), leaving {lvAZQ["fullInternalAlgebraUnpairedSpinHalf"]}; k-invariant terms leave {kRem}; h-invariant terms leave {lvAZQ["hUnpairedSpinHalf"]} = 45 states; the three neutral singlets are paired through the v0 channel. Spin 3/2: nothing unpaired");
    Prediction("P8", "exactly one subset, {Z+, Q+}, leaves exactly three families (45 chiral states) and nothing else", unique && hThree, $"{cleanThree.Count} subset(s): {string.Join(" ; ", cleanThree.Select(c => string.Join(" + ", c)))}");
    bool mixing = V(rowFamZp, "singletsOfK") > 0;
    Check("origin-families-are-not-protected-only-the-index-is", "computed", mixing && V(rowFamZp, "singletsOfFullInternalAlgebra") == 0 && V(rowFamZm, "singletsOfH") > 0,
        $"bilinears that touch a family once Z+ and Q+ are present: 16 x 16 has {V(rowFamSym, "singletsOfH")} h-singlet ([N,N], v0-linear) and no k-singlet; 16 x Z+ has {V(rowFamZp, "singletsOfK")} k-singlets and {V(rowFamZp, "singletsOfH")} h-singlets (none under the full internal algebra); 16 x Z- has {V(rowFamZm, "singletsOfK")} k-singlets, {V(rowFamZm, "singletsOfH")} h-singlets, {V(rowFamZm, "v0LinearChannels")} v0-linear channel(s). So the task's hoped-for statement 'no electroweak-preserving bilinear pairs any of the three families' is FALSE once the symmetry is only k: each origin family can be paired with Z+ by a k-invariant bare term. What survives is the index: exactly three families stay unpaired, as mixtures of the three origin sectors with the family-like k-submultiplet (4;2,1)+(4bar;1,2) of Z-. With the full internal algebra unbroken in the bare terms the three origin sectors themselves stay unpaired");
}

// =====================================================================================================
// PART D. Explicit Cl(7,7) checks: gamma-trace relation, equivariance, family-space reduction
// =====================================================================================================
var ex = new ExplicitModel();
long[] cT = ex.Coeff(1, 0), cN = ex.Coeff(0, 1), cG = ex.Coeff(1, 1), cF = ex.Coeff(5, -2);
{
    bool cl = ex.CliffordRelations() && ex.ChargeConjugationRelation();
    bool parityFlip = ex.G.All(g => g.BlockType(ex.Parity) == -1);
    Check("control-clifford-model", "control", cl && parityFlip,
        "Cl(7,7) Fock model (phase635): {Gamma_a,Gamma_b} = 2 eta_ab with signature (7,7); C = e0...e6 satisfies C Gamma_a = Gamma_a^T C; every Gamma_a exchanges S+ and S- (so chi in S+ gives zeta_a = Gamma_a chi in S-)");
    long? tT = ex.Trace(cT), tN = ex.Trace(cN), tG = ex.Trace(cG), tF = ex.Trace(cF);
    long? t4T = ex.Trace(cT, ex.Tangent), tnN = ex.Trace(cN, ex.Normal), t4N = ex.Trace(cN, ex.Tangent), tnT = ex.Trace(cT, ex.Normal);
    bool traceOk = tT == 4 && tN == 10 && tG == 14 && tF == 0 && t4T == 4 && tnN == 10 && t4N == 0 && tnT == 0;
    long? gTT = ex.GramInvariant(cT, cT), gNN = ex.GramInvariant(cN, cN), gTN = ex.GramInvariant(cT, cN), gGF = ex.GramInvariant(cG, cF);
    long? pTT = ex.GramPositive(cT, cT), pNN = ex.GramPositive(cN, cN), pGF = ex.GramPositive(cG, cF);
    bool gramOk = gTT == 4 && gNN == 10 && gTN == 0 && gGF == 0 && pTT == 4 && pNN == 10 && pGF == 0;
    int tanTan = 0, norNor = 0, mixed = 0, eqT = 0, eqN = 0, eqG = 0, eqF = 0, eqTmixed = 0, eqNmixed = 0, eqFmixed = 0;
    for (int a = 0; a < ExplicitModel.D; a++)
        for (int b = a + 1; b < ExplicitModel.D; b++)
        {
            bool ta = ex.Tangent.Contains(a), tb = ex.Tangent.Contains(b);
            bool isMixed = ta != tb;
            if (isMixed) mixed++; else if (ta) tanTan++; else norNor++;
            bool t = ex.Equivariant(cT, a, b), n = ex.Equivariant(cN, a, b), g = ex.Equivariant(cG, a, b), f = ex.Equivariant(cF, a, b);
            if (g) eqG++;
            if (isMixed) { if (t) eqTmixed++; if (n) eqNmixed++; if (f) eqFmixed++; }
            else { if (t) eqT++; if (n) eqN++; if (f) eqF++; }
        }
    bool eqOk = tanTan == 6 && norNor == 45 && mixed == 40 && eqT == 51 && eqN == 51 && eqF == 51 && eqG == 91 && eqTmixed == 0 && eqNmixed == 0 && eqFmixed == 0;
    int fIn832 = SM("zeta-.tangent", "(1/2,0)", "16") + SM("zeta-.normal", "(1/2,0)", "16") - 1;
    Check("gamma-trace-relation-between-the-four-spin-half-sectors", "computed", traceOk && gramOk && eqOk && fIn832 == 1,
        $"embeddings chi -> zeta: T (zeta_mu = gamma_mu chi), N (zeta_n = Gamma_n chi), G = T + N (zeta_a = Gamma_a chi), F = 5T - 2N. 14D gamma-trace: T -> {tT} chi, N -> {tN} chi, G -> {tG} chi, F -> {tF}: G is the 14D gamma-trace sector and F is the 14D-gamma-traceless combination (the spin-1/2 16 inside the 832, which has multiplicity {fIn832} there). 4D trace of T = {t4T}, internal trace of N = {tnN}. Gram coefficients, invariant pairing: TT {gTT}, NN {gNN}, TN {gTN}, GF {gGF}; positive form: TT {pTT}, NN {pNN}, GF {pGF}: G and F are orthogonal for both. Equivariance: T, N and F intertwine {eqT}/{eqN}/{eqF} of the 51 generators of so(1,3)+so(6,4) and {eqTmixed}/{eqNmixed}/{eqFmixed} of the 40 mixed ones; G intertwines all {eqG} of 91. So T, N (and nu) are three equivariant copies of ONE module S+: same handedness, same internal representation");
    Prediction("P4", "G = T + N; F = 5T - 2N is 14D-gamma-traceless; trace(T) = 4, trace(N) = 10; G orthogonal to F; T and N preserved by exactly the 51 reduced generators, G by all 91", traceOk && gramOk && eqOk,
        $"traces {tT},{tN},{tG},{tF}; Gram GF {gGF}/{pGF}; equivariant generators T {eqT}+{eqTmixed}, N {eqN}+{eqNmixed}, G {eqG}");
    Prediction("P5", "the three families are images of one module S+ under equivariant injections; identical signed Standard Model content; half B is the conjugate",
        eqOk && (bool)checks.Single(c => (string)c["checkId"] == "three-families-identical-signed-content")["passed"] && (bool)checks.Single(c => (string)c["checkId"] == "half-b-is-the-exact-conjugate")["passed"],
        "see checks three-families-identical-signed-content, half-b-is-the-exact-conjugate and the equivariance counts");
    tables["explicitTraceAndGram"] = new Dictionary<string, object>
    {
        ["traceT"] = tT ?? -999, ["traceN"] = tN ?? -999, ["traceG"] = tG ?? -999, ["traceF"] = tF ?? -999,
        ["fCombination"] = "F = n*T - 4*N in D = 4 + n; here 10T - 4N = 2(5T - 2N)",
        ["gramInvariant"] = new Dictionary<string, object> { ["tt"] = gTT ?? -999, ["nn"] = gNN ?? -999, ["tn"] = gTN ?? -999, ["gf"] = gGF ?? -999 },
        ["equivariantGenerators"] = new Dictionary<string, object> { ["tReduced"] = eqT, ["nReduced"] = eqN, ["fReduced"] = eqF, ["tMixed"] = eqTmixed, ["nMixed"] = eqNmixed, ["gAll"] = eqG }
    };
}

// ---- family-space structure of the couplings --------------------------------------------------------
var textureRows = new List<Dictionary<string, object>>();
bool textureAllFull = true, textureConsistent = true, p11 = false, textureControlDetects = true;
var traceOnlyRanks = new List<string>();
{
    var forms = new (string Name, int Degree, int[][] Samples)[]
    {
        ("vector (10): doublet of phase643", 1, new[] { new[] { 0 }, new[] { 7 }, new[] { 5 } }),
        ("three-form (120)", 3, new[] { new[] { 0, 1, 2 }, new[] { 0, 7, 8 }, new[] { 3, 9, 10 } }),
        ("five-form (126 + conjugate): doublet and the singlet direction v0", 5, new[] { new[] { 0, 1, 2, 3, 4 }, new[] { 0, 2, 4, 7, 9 }, new[] { 1, 5, 7, 8, 10 } }),
    };
    foreach (var (name, degree, samples) in forms)
    {
        long[][,]? first = null; bool same = true; int sym = 0, block = 0;
        foreach (var smp in samples)
        {
            var m = ex.FamilyMatrices(smp);
            var (sy, bl) = ex.BaseFormType(smp);
            if (m == null) { same = false; continue; }
            if (first == null) { first = m; sym = sy; block = bl; }
            else
            {
                same &= sy == sym && bl == block;
                for (int s = 0; s < m.Length; s++) for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) same &= m[s][i, j] == first[s][i, j];
            }
        }
        textureConsistent &= same && first != null && block == 1 && sym != 0;
        if (first == null) continue;
        // anticommuting fields: chi_i^T B chi_j = -sym * chi_j^T B chi_i, so the effective family matrix is M - sym * M^T
        int es = -sym; // +1: symmetric family matrix, -1: antisymmetric
        var entries = new List<(int I, int J)>();
        for (int i = 0; i < 3; i++) for (int j = i; j < 3; j++) if (es == 1 || i != j) entries.Add((i, j));
        var rows = first.Select(m => entries.Select(e => m[e.I, e.J] + es * m[e.J, e.I]).ToArray()).ToArray();
        int rank = ExplicitModel.RankOf(rows.Select(r => (long[])r.Clone()).ToArray());
        textureAllFull &= rank == entries.Count;
        // synthetic control: only the structures that see zeta through its 14D gamma-trace (A1, B1, C2)
        int traceOnlyRank = ExplicitModel.RankOf(new[] { 0, 1, 4 }.Select(s => (long[])rows[s].Clone()).ToArray());
        traceOnlyRanks.Add($"degree {degree}: {traceOnlyRank} of {entries.Count}");
        textureControlDetects &= traceOnlyRank < entries.Count && traceOnlyRank == (es == 1 ? 3 : 1);
        if (degree == 5) p11 = first[2][0, 2] == 0 && first[2][0, 1] != 0;
        string[] label = { "0-form", "tangent-trace", "normal-trace" };
        textureRows.Add(new Dictionary<string, object>
        {
            ["orderParameter"] = name, ["degree"] = degree, ["baseFormSymmetryOnSpinors"] = sym == 1 ? "symmetric" : "antisymmetric",
            ["familyMatrixSymmetry"] = es == 1 ? "symmetric (6 entries)" : "antisymmetric (3 entries)", ["independentEntries"] = entries.Count,
            ["rankOfReductionFromFourteenDimensionalStructures"] = rank, ["textureForced"] = rank < entries.Count,
            ["entryOrder"] = entries.Select(e => $"{label[e.I]} x {label[e.J]}").ToList(),
            ["structures"] = ExplicitModel.StructureIds.Select((id, s) => new Dictionary<string, object> { ["structure"] = id, ["effectiveEntries"] = rows[s] }).ToList(),
            ["sameForAllSampledMonomials"] = same
        });
    }
    tables["familySpaceStructure"] = textureRows;
    Check("family-space-no-forced-texture", "computed", textureAllFull && textureConsistent,
        "Schur: nu+, tangentTrace(zeta-), normalTrace(zeta-) are isomorphic irreducible modules of Spin(1,3) x Spin(6,4) (and of its compact part), so every invariant bilinear 16_i 16_j Phi exists for all nine (i,j) with free coefficients, subject only to the symmetry of the internal form. Stronger test: couplings required to descend from 14D-covariant bilinears of nu and zeta (8 structures: 1 nu-nu, 2 nu-zeta, 5 zeta-zeta) with Phi a normal form: " +
        string.Join("; ", textureRows.Select(r => $"{r["orderParameter"]}: base form {r["baseFormSymmetryOnSpinors"]}, family matrix {r["familyMatrixSymmetry"]}, reduction rank {r["rankOfReductionFromFourteenDimensionalStructures"]} of {r["independentEntries"]}")) +
        ". Full rank in every case: no zero and no fixed ratio is forced. The origin labelling (0-form / tangent trace / normal trace) is not a symmetry label");
    Check("control-texture-test-detects-a-restricted-coupling", "control", textureControlDetects,
        "synthetic control: if zeta is allowed to couple only through its 14D gamma-trace (structures A1, B1, C2) the same rank test reports a deficient family matrix (" + string.Join("; ", traceOnlyRanks) +
        "): only nu and the combination G = T + N couple, i.e. two families, the third (F) decoupled. The test does distinguish a texture from none; the 14D-irreducible reading 'nu and gamma-trace(zeta) are the families, F sits in the 832' is exactly this restricted case");
    Prediction("P10", "no texture: six free symmetric entries for the vector and the five-form, three antisymmetric for the three-form, also from 14D-covariant structures", textureAllFull && textureConsistent
        && (int)textureRows[0]["independentEntries"] == 6 && (int)textureRows[1]["independentEntries"] == 3 && (int)textureRows[2]["independentEntries"] == 6,
        string.Join("; ", textureRows.Select(r => $"degree {r["degree"]}: {r["familyMatrixSymmetry"]}, rank {r["rankOfReductionFromFourteenDimensionalStructures"]}")));
    Prediction("P11", "for a normal five-form, Gamma^n Phi Gamma_n = 0, so structure B2 does not reach the normal-trace family; the map is still of full rank", p11 && textureAllFull,
        $"B2 entry (0-form x normal-trace) vanishes and (0-form x tangent-trace) does not: {p11}");
}

// ---- control: phase638 sector tables ---------------------------------------------------------------
{
    string path = Path.Combine("studies", "phase638_four_dimensional_chiral_content_completion_search_001", "output", "four_dimensional_chiral_content_completion_search_summary.json");
    bool ok = false; string detail;
    if (!File.Exists(path)) detail = $"phase638 summary not found at {path} (run from the repository root after phase638)";
    else
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var their = doc.RootElement.GetProperty("pieces").EnumerateArray().ToDictionary(p => p.GetProperty("pieceId").GetString()!, p => (Half: p.GetProperty("spinHalfContent").GetString()!, ThreeHalves: p.GetProperty("spinThreeHalvesContent").GetString()!));
        int compared = 0; ok = true;
        foreach (var s in sectors)
        {
            if (!their.TryGetValue(s.Id, out var t)) { ok = false; continue; }
            string mine = Show(Sm(s.W));
            ok &= s.Spin == 1 ? (t.Half == mine && t.ThreeHalves == "(empty)") : (t.ThreeHalves == mine && t.Half == "(empty)");
            compared++;
        }
        ok &= compared == 10;
        detail = $"{compared} sector tables (nu, tangentTrace, normalTrace, Z, Q of both halves) agree string-for-string with the phase638 summary";
    }
    Check("control-phase638-sector-tables-reproduced", "control", ok, detail);
}

// =====================================================================================================
// Output
// =====================================================================================================
bool allPassed = checks.All(c => (bool)c["passed"]);
int held = predictions.Count(p => (bool)p["held"]);
string terminalStatus = allPassed
    ? "construction-complete-three-left-handed-families-forced-by-zero-form-plus-one-form-content-independent-of-dimension-partners-lifted-only-with-hand-picked-conjugate-sectors-no-forced-family-texture-no-physical-claim"
    : "construction-internal-check-failed-review-required";
var answers = new Dictionary<string, object>
{
    ["q1FamilyCount"] = "proved + computed: for a spinor (0-form) plus a spinor-valued one-form in D = 4 + n reduced to Spin(1,3) x Spin(internal), one chiral half contains exactly 3 left-handed spin-1/2 copies of the basic internal spinor: 1 (0-form) + 1 (4D gamma-trace of the tangent components) + 1 (internal gamma-trace of the normal components). Independent of n (tested n = 2, 6, 10, 14). It follows from the field content, not from the dimension 14; a k-form spinor contributes min(k,4)+1.",
    ["q2Partners"] = "computed: half A also carries a spin-3/2 conjugate family and a 144-dimensional block that is chiral under the Standard Model algebra (110 of 144 states). Within half A no electroweak-preserving term removes them. Adding the conjugate block Z+ and the conjugate spin-3/2 sector Q+ from half B (and nothing else from half B) pairs everything except exactly three families; this is the unique such subset and it is chosen by hand (it splits the field zeta+). The three surviving families are protected as an index only: k-invariant bare terms mix the origin sectors with Z+.",
    ["familyTexture"] = "computed: none forced. All entries allowed by the symmetry of the internal form are free, both by Schur and from 14D-covariant structures.",
    ["byHand"] = new[]
    {
        "the reduction of the symmetry to Spin(1,3) x internal and the compact dressing (phases 637-640)",
        "keeping half A and, from half B, only Z+ and Q+ (splits zeta+; no principle offered by the draft or by this study)",
        "the scales of the bare terms and of v0",
        "treating the gamma-trace components of zeta as independent propagating spin-1/2 fields (no kinetic analysis here)"
    }
};
var summary = new Dictionary<string, object>
{
    ["phaseId"] = PhaseId, ["generatedAt"] = DateTime.UtcNow.ToString("o"), ["terminalStatus"] = terminalStatus, ["promotedPhysicalMassClaimCount"] = 0,
    ["scope"] = "our construction in the spirit of the April 2021 draft, not the author's theory; exact representation bookkeeping; no dynamics, no quantity in physical units, no comparison with measurement, no validated prediction",
    ["conventions"] = "phase629/638: so(14,C) weights, indices 0..4 internal, 5,6 Lorentz; S+ = (L;16)+(R;16bar); left-handed = j1 > j2; n = 6Y; real-carrier counting (one left-handed multiplet per conjugate pair); k = so(6)+so(4), h = su(3)+su(2)+u(1); v0 = Re(z0 z1 z2 z3 zbar4)",
    ["answers"] = answers, ["predictions"] = predictions, ["predictionsHeld"] = held, ["predictionsTotal"] = predictions.Count,
    ["checks"] = checks, ["checksPassed"] = checks.Count(c => (bool)c["passed"]), ["checksTotal"] = checks.Count,
};
var summaryTables = new Dictionary<string, object>
{
    ["sectorTableLorentzTimesInternal"] = sectorRows.Where(r => (string)r["half"] == "A").ToList(),
    ["familyCountSummary"] = dimensionRuns.SelectMany(x => Enumerable.Range(0, x.MaxK + 1).Select(k => new Dictionary<string, object>
    {
        ["internalDimension"] = 2 * x.R, ["formDegree"] = k, ["leftHandedBasicSpinorPlus"] = perDegree[(x.R, k)].LPlus, ["leftHandedBasicSpinorMinus"] = perDegree[(x.R, k)].LMinus
    })).ToList(),
    ["zSectorStandardModelContent"] = tables["zSectorStandardModelContent"], ["zSectorCompactContent"] = tables["zSectorCompactContent"],
    ["bilinearPairings"] = pairRows, ["maximalPairingByLevel"] = levelRows, ["halfBSubsetsAddedToHalfA"] = subsetRows,
    ["explicitTraceAndGram"] = tables["explicitTraceAndGram"], ["familySpaceStructure"] = textureRows
};
var jsonOpts = new JsonSerializerOptions { WriteIndented = true };
var full = new Dictionary<string, object>(summary) { ["tables"] = tables };
var brief = new Dictionary<string, object>(summary) { ["tables"] = summaryTables };
File.WriteAllText(Path.Combine(outputDir, "reduced_symmetry_fermion_content_family_count_completion.json"), JsonSerializer.Serialize(full, jsonOpts));
File.WriteAllText(Path.Combine(outputDir, "reduced_symmetry_fermion_content_family_count_completion_summary.json"), JsonSerializer.Serialize(brief, jsonOpts));

Console.WriteLine($"predictions held: {held}/{predictions.Count}");
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => (bool)c["passed"])}/{checks.Count}");
Console.WriteLine($"promotedPhysicalMassClaimCount: 0   elapsed {sw.Elapsed.TotalSeconds:F1}s");
return allPassed ? 0 : 2;

public sealed record Sector(string Id, string Half, int Spin, string Kind, WSet W);
