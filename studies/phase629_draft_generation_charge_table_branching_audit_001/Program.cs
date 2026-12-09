using System.Numerics;
using System.Text.Json;
using Phase629;
using static Phase629.Alg;

// Phase629 - exact branching audit of the section 11 particle-content tables of the April 2021 draft.
// Everything below is integer weight arithmetic; no floating point enters any verdict.

const string PhaseId = "phase629-draft-generation-charge-table-branching-audit";

var checks = new List<Dictionary<string, object>>();
bool controlFailed = false;
void Check(string id, string kind, bool passed, string detail)
{
    checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["kind"] = kind, ["passed"] = passed, ["detail"] = detail });
    if (kind == "control" && !passed) controlFailed = true;
}

List<Dictionary<string, object>> Rows(Dictionary<Irrep, int> inv) => inv
    .OrderByDescending(kv => kv.Key.A + kv.Key.B).ThenByDescending(kv => kv.Key.ColourDim).ThenByDescending(kv => kv.Key.T)
    .ThenBy(kv => kv.Key.P).ThenBy(kv => kv.Key.N)
    .Select(kv => new Dictionary<string, object>
    {
        ["lorentz"] = kv.Key.LorentzName, ["colour"] = kv.Key.ColourName, ["weakDim"] = kv.Key.WeakDim,
        ["n"] = kv.Key.N, ["multiplicity"] = kv.Value, ["dimEach"] = kv.Key.Dim
    }).ToList();
string Show(Dictionary<Irrep, int> inv) => string.Join(" + ", inv
    .OrderByDescending(kv => kv.Key.ColourDim).ThenByDescending(kv => kv.Key.T).ThenBy(kv => kv.Key.P).ThenBy(kv => kv.Key.N)
    .Select(kv => (kv.Value > 1 ? kv.Value + "*" : "") + (kv.Key.A + kv.Key.B > 0 ? kv.Key.ToString() : kv.Key.InternalName)));

int[] Int = { 0, 1, 2, 3, 4 }, Lor = { 5, 6 }, All = { 0, 1, 2, 3, 4, 5, 6 };
Dictionary<string, int> S16(int par) => Spinor(Int, par);
var V10 = Vector(Int);
var V4 = Vector(Lor);
var V14 = Vector(All);
Dictionary<string, int> Weyl(int par) => Spinor(Lor, par);           // parity 0 = (1/2,0) "L", parity 1 = (0,1/2) "R"
Dictionary<string, int> S64(int par) => Spinor(All, par);
Dictionary<string, int> X144(int par) => Minus(Tensor(V10, S16(par)), S16(1 - par));   // gamma-traceless part of 10 x 16_par
Dictionary<string, int> Rs4(int par) => Minus(Tensor(V4, Weyl(par)), Weyl(1 - par));   // gamma-traceless part of 4 x Weyl_par
Dictionary<string, int> T832(int par) => Minus(Tensor(V14, S64(par)), S64(1 - par));   // gamma-traceless part of 14 x 64_par
Dictionary<string, int> PieceF(int s) => Sum(Tensor(Weyl(1), S16(s)), Tensor(Weyl(0), S16(1 - s)));
Dictionary<string, int> PieceQ(int s) => Sum(Tensor(Rs4(0), S16(s)), Tensor(Rs4(1), S16(1 - s)));
Dictionary<string, int> PieceZ(int s) => Sum(Tensor(Weyl(0), X144(s)), Tensor(Weyl(1), X144(1 - s)));

var std = new Convention();
bool decomposeValidated = true;
Dictionary<Irrep, int> Dec(Dictionary<string, int> m, Convention c)
{
    var proj = ProjectAll(m, c);
    var d = Decompose(proj);
    if (!SameProj(Reconstruct(d), proj)) decomposeValidated = false;
    return d;
}
Dictionary<Irrep, int> LhInternal(Dictionary<string, int> m, Convention c, int a, int b, ref bool selfConj)
{
    var (kept, conj) = LeftHanded(Dec(m, c));
    if (!SameIrreps(kept, conj)) selfConj = false;
    return InternalOf(kept, a, b);
}

// ---------------------------------------------------------------------------------------------------
// A. Structural controls: dimensions, exact gamma-trace ranks, irreducibility, piece split (eq. 11.3)
// ---------------------------------------------------------------------------------------------------
foreach (var (n, label, expect) in new[] { (2, "4x2->2", 2), (5, "10x16->16", 16), (7, "14x64->64", 64) })
    for (int par = 0; par < 2; par++)
    {
        var (rank, wp, rows, cols) = CliffordTraceRank(n, par);
        Check($"clifford-trace-rank-{label}-parity{par}", "control", rank == expect && wp && rows == expect,
            $"exact integer rank {rank} of the {rows}x{cols} Clifford contraction (expected {expect}); weight-preserving={wp}; so the kernel has dimension {cols - rank} and its weights are the multiset difference");
    }

int d16 = Count(S16(0)), d160 = Count(Tensor(V10, S16(0))), d144 = Count(X144(0)), d64 = Count(S64(0));
int d896 = Count(Tensor(V14, S64(0))), d832 = Count(T832(0)), dF = Count(PieceF(0)), dQ = Count(PieceQ(0)), dZ = Count(PieceZ(0));
Check("dimension-totals", "control",
    d16 == 16 && d160 == 160 && d144 == 144 && d64 == 64 && d896 == 896 && d832 == 832 && dF == 64 && dQ == 192 && dZ == 576,
    $"16={d16}, 10x16={d160}, 144={d144}, 64={d64}, 14x64={d896}, 832={d832}, F={dF}, Q={dQ}, Z={dZ}; 64+192+576={dF + dQ + dZ}");

var w832 = WeylDimD(new[] { 3, 1, 1, 1, 1, 1, 1 });
var w832b = WeylDimD(new[] { 3, 1, 1, 1, 1, 1, -1 });
var w144 = WeylDimD(new[] { 3, 1, 1, 1, 1 });
var w144b = WeylDimD(new[] { 3, 1, 1, 1, -1 });
var w6 = WeylDimD(new[] { 3, 1 });
Check("weyl-dimension-irreducibility", "control", w832 == 832 && w832b == 832 && w144 == 144 && w144b == 144 && w6 == 6,
    $"Weyl dimension formula: D7 (3/2,1/2^6)={w832},{w832b}; D5 (3/2,1/2^4)={w144},{w144b}; D2 (3/2,1/2)={w6}; equal to the kernel dimensions, so each gamma-traceless kernel is the single irreducible 'sum of highest weights' representation of eq. 11.1");

bool split64 = true, split832 = true;
for (int s = 0; s < 2; s++)
{
    split64 &= Same(S64(s), Sum(Tensor(Weyl(0), S16(s)), Tensor(Weyl(1), S16(1 - s))));
    split832 &= Same(T832(s), Sum(PieceF(s), PieceQ(s), PieceZ(s)));
}
Check("spinor-product-rule-eq-11-2", "control", split64,
    "64_s = (1/2,0)x16_s + (0,1/2)x16_(1-s) as exact so(14) weight multisets, both parities");
Check("rarita-schwinger-sum-rule-eq-11-3", "control", split832,
    "832_s = [R(4)xS(10)] + [S(4)xR(10)] + [S(4)xS(10)] = Q(192) + Z(576) + F(64) as exact so(14) weight multisets, both parities; the draft's eq. 11.3 holds with these chirality assignments");

// Eq. 11.6 naming enumeration. The draft writes F(+-) = 2(-+) x 16(+) + 2(+-) x 16(-), Q(+-) = 6(-+) x 16(+) + 6(+-) x 16(-),
// Z(+-) = 2(-+) x 144(+) + 2(+-) x 144(-) and groups one 832 as Z(-) + Q(+) + F(-), the other as Z(+) + Q(-) + F(+),
// without fixing which Weyl spinor is 2(-), which spin-3/2 piece is 6(-), or which 144 is 144(+). All 8 namings are tested
// (16(+) := even parity; the odd choice is the same list with every name exchanged).
{
    var working = new List<string>();
    for (int a = 0; a < 2; a++)          // 2(-) := Weyl(a)
        for (int b = 0; b < 2; b++)      // 6(-) := gamma-traceless part of 4 x Weyl(b)
            for (int e = 0; e < 2; e++)  // 144(+) := gamma-traceless part of 10 x 16_e
            {
                Dictionary<string, int> F(int sign) => sign > 0
                    ? Sum(Tensor(Weyl(a), S16(0)), Tensor(Weyl(1 - a), S16(1)))
                    : Sum(Tensor(Weyl(1 - a), S16(0)), Tensor(Weyl(a), S16(1)));
                Dictionary<string, int> Qd(int sign) => sign > 0
                    ? Sum(Tensor(Rs4(b), S16(0)), Tensor(Rs4(1 - b), S16(1)))
                    : Sum(Tensor(Rs4(1 - b), S16(0)), Tensor(Rs4(b), S16(1)));
                Dictionary<string, int> Zd(int sign) => sign > 0
                    ? Sum(Tensor(Weyl(a), X144(e)), Tensor(Weyl(1 - a), X144(1 - e)))
                    : Sum(Tensor(Weyl(1 - a), X144(e)), Tensor(Weyl(a), X144(1 - e)));
                var minus = Sum(Zd(-1), Qd(1), F(-1));
                var plus = Sum(Zd(1), Qd(-1), F(1));
                bool ok = (Same(minus, T832(0)) && Same(plus, T832(1))) || (Same(minus, T832(1)) && Same(plus, T832(0)));
                if (ok) working.Add($"2(-)={(a == 0 ? "(1/2,0)" : "(0,1/2)")}, 6(-)=traceless part of 4 x {(b == 0 ? "(1/2,0)" : "(0,1/2)")}, 144(+) inside 10 x 16({(e == 0 ? "+" : "-")})");
            }
    Check("draft-eq-11-6-grouping-realised-by-some-naming", "draft", working.Count > 0,
        $"namings (of 8) under which the draft's groupings Z(-)+Q(+)+F(-) and Z(+)+Q(-)+F(+) are exactly the two irreducible 832s: {working.Count}: " + string.Join(" | ", working));
}

// ---------------------------------------------------------------------------------------------------
// B. Internal branching in the standard convention
// ---------------------------------------------------------------------------------------------------
bool sc = true;
var rep16 = InternalOf(Dec(S16(0), std), 0, 0);
var rep16bar = InternalOf(Dec(S16(1), std), 0, 0);
var rep10 = InternalOf(Dec(V10, std), 0, 0);
var rep144of16 = InternalOf(Dec(X144(0), std), 0, 0);      // 144 inside 10 x 16
var rep144of16bar = InternalOf(Dec(X144(1), std), 0, 0);   // 144 inside 10 x 16bar
var rep160 = InternalOf(Dec(Tensor(V10, S16(0)), std), 0, 0);

Irrep I(int p, int q, int weakDim, int n) => new(0, 0, p, q, weakDim - 1, n);
// Textbook reference (not taken from the draft): one left-handed family with a right-handed-neutrino conjugate, n = 6Y, Q = T3 + Y.
var family = new Dictionary<Irrep, int>
{
    [I(1, 0, 2, 1)] = 1, [I(0, 1, 1, -4)] = 1, [I(0, 1, 1, 2)] = 1, [I(0, 0, 2, -3)] = 1, [I(0, 0, 1, 6)] = 1, [I(0, 0, 1, 0)] = 1
};
var mirror = ConjAll(family);

Check("sixteen-is-one-family-standard-convention", "control", SameIrreps(rep16, family),
    $"16 (even minus-parity) = {Show(rep16)}");
Check("sixteen-bar-is-conjugate", "control", SameIrreps(rep16bar, mirror) && SameIrreps(rep16bar, ConjAll(rep16)),
    $"16bar (odd minus-parity) = {Show(rep16bar)}");
Check("vector-ten-branching", "control",
    SameIrreps(rep10, new Dictionary<Irrep, int> { [I(1, 0, 1, -2)] = 1, [I(0, 1, 1, 2)] = 1, [I(0, 0, 2, 3)] = 1, [I(0, 0, 2, -3)] = 1 }),
    $"10 = {Show(rep10)}");
Check("product-160-split", "control", SameIrreps(rep160, AddInv(rep16bar, rep144of16)) && DimOf(rep144of16) == 144 && DimOf(rep144of16bar) == 144
    && SameIrreps(rep144of16bar, ConjAll(rep144of16)),
    $"10x16 = 16bar + 144' with 144' = {Show(rep144of16)}; the 144 inside 10x16bar is its conjugate");

var an16 = AnomalySums(rep16);
Check("anomaly-sum-rules-one-family", "control", an16.Values.All(v => v.IsZero),
    "from the computed 16: " + string.Join(", ", an16.Select(kv => $"{kv.Key}={kv.Value}")) + " (n = 6Y; sum Y, sum Y^3, SU(2)^2 U(1), SU(3)^2 U(1), SU(3)^3, weak index mod 2)");
var an144 = AnomalySums(rep144of16bar);
Check("anomaly-sum-rules-144", "control", an144.Where(kv => kv.Key != "weakIndexTotalMod2").All(kv => kv.Value.IsZero),
    "from the computed 144: " + string.Join(", ", an144.Select(kv => $"{kv.Key}={kv.Value}")));

// phase417 cross-check (recorded |Y|-only blocks, real dimensions). Recorded decimals are rounded to integer keys.
{
    string? root = Directory.GetCurrentDirectory();
    while (root != null && !Directory.Exists(Path.Combine(root, "studies"))) root = Path.GetDirectoryName(root);
    string p417 = root == null ? "" : Path.Combine(root, "studies", "phase417_vector_spinor_144_decomposition_probe_001", "output", "vector_spinor_144_decomposition_probe_summary.json");
    if (!File.Exists(p417))
        Check("phase417-block-cross-check", "crossReference", false, "phase417 summary not found; cross-check not performed");
    else
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(p417));
        var theirs = new Dictionary<(long, long, long), long>();
        foreach (var b in doc.RootElement.GetProperty("vectorSpinor144SmBlocks").EnumerateArray())
        {
            var k = ((long)System.Math.Round(3 * b.GetProperty("colorCasimir").GetDouble()), (long)System.Math.Round(4 * b.GetProperty("su2LCasimir").GetDouble()),
                (long)System.Math.Round(36 * b.GetProperty("ySquared").GetDouble()));
            theirs[k] = theirs.GetValueOrDefault(k) + b.GetProperty("dimension").GetInt64();
        }
        var mine = new Dictionary<(long, long, long), long>();
        foreach (var (r, m) in rep144of16bar)
        {
            var k = ((long)2 * (r.P * r.P + r.Q * r.Q + r.P * r.Q + 3 * r.P + 3 * r.Q), (long)r.T * (r.T + 2), (long)r.N * r.N);
            mine[k] = mine.GetValueOrDefault(k) + 2L * m * r.InternalDim;
        }
        bool same = mine.Count == theirs.Count && mine.All(kv => theirs.GetValueOrDefault(kv.Key) == kv.Value);
        Check("phase417-block-cross-check", "crossReference", same,
            $"phase417 records {theirs.Count} blocks keyed by (colour Casimir, weak Casimir, Y^2) with real dimensions totalling {theirs.Values.Sum()}; this phase's signed-Y 144 collapses to {mine.Count} such blocks totalling {mine.Values.Sum()}; blockwise equal={same}");
    }
}

// ---------------------------------------------------------------------------------------------------
// C. Sectors with the 4D Lorentz side, for both pairings of nu and zeta
// ---------------------------------------------------------------------------------------------------
// Pairing P1: nu in Omega^0(S_p), zeta in Omega^1(S_(1-p))  (draft text after eq. 12.22: zeta in Omega^1(S_R), trace in Omega^0(S_L))
// Pairing P2: nu in Omega^0(S_p), zeta in Omega^1(S_p)
Dictionary<string, Dictionary<Irrep, int>> Sectors(Convention c, bool oppositeChirality, ref bool selfConj)
{
    int p = c.NuParity, zs = oppositeChirality ? 1 - p : p;
    return new Dictionary<string, Dictionary<Irrep, int>>
    {
        ["nu"] = LhInternal(S64(p), c, 1, 0, ref selfConj),
        ["zetaGammaTrace"] = LhInternal(S64(1 - zs), c, 1, 0, ref selfConj),
        ["F"] = LhInternal(PieceF(zs), c, 1, 0, ref selfConj),
        ["Q"] = LhInternal(PieceQ(zs), c, 2, 1, ref selfConj),
        ["Z"] = LhInternal(PieceZ(zs), c, 1, 0, ref selfConj),
        ["remainder832SpinHalf"] = LhInternal(T832(zs), c, 1, 0, ref selfConj),
        ["remainder832SpinThreeHalves"] = LhInternal(T832(zs), c, 2, 1, ref selfConj),
    };
}
var p1 = Sectors(std, true, ref sc);
var p2 = Sectors(std, false, ref sc);
Check("carriers-self-conjugate", "control", sc,
    "every carrier (64, F, Q, Z, 832) is closed under conjugation as a Lorentz x SM representation, so the left-handed inventory (keep j1>j2, conjugate j1<j2) is well defined; one left-handed multiplet is counted per conjugate pair (real Spin(7,7) spinor counting; a complex field doubles every multiplicity uniformly)");
Check("remainder-equals-pieces-lh", "control",
    SameIrreps(p1["remainder832SpinHalf"], AddInv(p1["F"], p1["Z"])) && SameIrreps(p1["remainder832SpinThreeHalves"], p1["Q"])
    && DimOf(p1["remainder832SpinHalf"]) == 160 && DimOf(p1["remainder832SpinThreeHalves"]) == 16,
    "left-handed content of the 832: spin-1/2 internal dimension 160 = 16 (F) + 144 (Z); spin-3/2 internal dimension 16 (Q)");

// ---------------------------------------------------------------------------------------------------
// D. Draft tables (transcribed from section 11.3; fractions in the charge column are stacked in the PDF
//    text layer and were reconstructed as numerator/3)
// ---------------------------------------------------------------------------------------------------
var table1 = new (string Name, int P, int Q, int W, int N)[]
{
    ("Left Quarks", 1, 0, 2, 1), ("Left Anti-Quarks", 0, 1, 1, 2), ("Left Anti-Quarks", 0, 1, 1, -4),
    ("Left Leptons", 0, 0, 2, -3), ("Left Anti-Lepton", 0, 0, 1, 6), ("Left Anti-Lepton", 0, 0, 1, 0)
};
var table2 = new (string Name, int P, int Q, int W, int N)[]
{
    ("", 0, 1, 2, -1), ("", 1, 0, 1, -2), ("", 1, 0, 1, 4), ("", 0, 0, 2, 3), ("", 0, 0, 1, -6), ("", 0, 0, 1, 0)
};
var table3 = new (int Row, string Mult, int Dim, int P, int Q, int W, int N, int[] Charge3, string Label)[]
{
    (1, "1", 16, 1, 1, 2, -3, new[] { -3, 0 }, ""),
    (2, "1", 8, 1, 1, 1, 0, new[] { 0 }, ""),
    (3, "1", 8, 1, 1, 1, 6, new[] { 3 }, ""),
    (6, "1", 12, 0, 2, 2, 1, new[] { 2, -1 }, ""),
    (5, "1", 6, 2, 0, 1, 2, new[] { 1 }, ""),
    (4, "1", 6, 2, 0, 1, -4, new[] { -2 }, ""),
    (12, "1", 9, 0, 1, 3, 2, new[] { 4, 1, -2 }, ""),
    (11, "1", 9, 0, 1, 3, -4, new[] { 1, -2, -5 }, ""),
    (8, "1", 6, 1, 0, 2, 7, new[] { 5, 2 }, ""),
    (7, "1", 6, 1, 0, 2, -5, new[] { -1, -4 }, ""),
    (20, "*1", 6, 1, 0, 2, 1, new[] { 2, -1 }, ""),
    (13, "1", 6, 0, 1, 2, 5, new[] { 4, 1 }, ""),
    (10, "1", 3, 1, 0, 1, -2, new[] { -1 }, ""),
    (9, "1", 3, 1, 0, 1, -8, new[] { -4 }, ""),
    (20, "*2", 6, 1, 0, 2, 1, new[] { 2, -1 }, "Imposter Quarks"),
    (18, "2", 3, 0, 1, 1, 2, new[] { 1 }, "Imposter Anti-Quarks"),
    (19, "2", 3, 0, 1, 1, -4, new[] { -2 }, "Imposter Anti-Quarks"),
    (15, "1", 3, 0, 0, 3, 6, new[] { 6, 3, 0 }, ""),
    (16, "1", 2, 0, 0, 2, -9, new[] { -6, -3 }, ""),
    (23, "1", 1, 0, 0, 1, 0, new[] { 0 }, "Imposter Anti-Neutrino"),
    (14, "1", 3, 0, 0, 3, 0, new[] { 3, 0, -3 }, ""),
    (21, "*1", 2, 0, 0, 2, -3, new[] { -3, 0 }, "Imposter Leptons"),
    (22, "1", 1, 0, 0, 1, 6, new[] { 3 }, "Imposter Anti-Electron"),
    (17, "1", 2, 0, 0, 2, 3, new[] { 3, 0 }, ""),
    (21, "*1", 2, 0, 0, 2, -3, new[] { -3, 0 }, ""),
};
Dictionary<Irrep, int> Inv((string Name, int P, int Q, int W, int N)[] t)
{
    var d = new Dictionary<Irrep, int>();
    foreach (var r in t) d[I(r.P, r.Q, r.W, r.N)] = d.GetValueOrDefault(I(r.P, r.Q, r.W, r.N)) + 1;
    return d;
}
var t1 = Inv(table1);
var t2 = Inv(table2);

string[] readingNames =
{
    "A-sum-printed-multiplicities-star-ignored", "B-each-starred-line-is-one-copy",
    "C-repeated-row-number-is-duplicate-print-take-max", "D-first-printed-line-only"
};
int ReadMult(IReadOnlyList<string> mults, int reading)
{
    var nums = mults.Select(m => int.Parse(m.TrimStart('*'))).ToList();
    return reading switch
    {
        0 => nums.Sum(),
        1 => mults.Select((m, i) => m.StartsWith('*') ? 1 : nums[i]).Sum(),
        2 => nums.Max(),
        _ => nums[0]
    };
}
var rowGroups = table3.GroupBy(r => r.Row).OrderBy(g => g.Key).ToList();
var readingTotals = new int[4];
var readingInv = new Dictionary<Irrep, int>[4];
for (int rd = 0; rd < 4; rd++)
{
    readingInv[rd] = new Dictionary<Irrep, int>();
    foreach (var g in rowGroups)
    {
        var f = g.First();
        int m = ReadMult(g.Select(x => x.Mult).ToList(), rd);
        readingInv[rd][I(f.P, f.Q, f.W, f.N)] = m;
        readingTotals[rd] += m * f.Dim;
    }
}

// Which computed 144 is the draft table? Both candidates are recorded.
var zP1 = p1["Z"];   // = 144 inside 10 x 16bar when nu carries the 16 at L
var zP2 = p2["Z"];   // = 144 inside 10 x 16
int[] ChargesTimes3(Irrep r)
{
    var l = new List<int>();
    for (int m = r.T; m >= -r.T; m -= 2)
    {
        int six = 3 * m + r.N;                    // 6Q = 6*T3 + n, with m = 2*T3
        if (six % 2 != 0) throw new InvalidOperationException("non-integral 3Q");
        l.Add(six / 2);
    }
    return l.ToArray();
}
string Q3(int q3) => q3 % 3 == 0 ? (q3 / 3).ToString() : $"{q3}/3";

var rowComparisons = new List<Dictionary<string, object>>();
int rowsMatchedPrimary = 0, structureMatched = 0, chargeMatched = 0, dimMatched = 0;
var perReadingMultMatches = new int[4];
foreach (var g in rowGroups)
{
    var f = g.First();
    var irrep = I(f.P, f.Q, f.W, f.N);
    int computed = zP1.GetValueOrDefault(irrep);
    int computedOther = zP2.GetValueOrDefault(irrep);
    bool consistentLines = g.All(x => x.P == f.P && x.Q == f.Q && x.W == f.W && x.N == f.N && x.Dim == f.Dim && x.Charge3.SequenceEqual(f.Charge3));
    bool structure = computed > 0;
    bool dimOk = f.Dim == irrep.InternalDim;
    var cc = ChargesTimes3(irrep);
    bool chargeOk = cc.OrderBy(x => x).SequenceEqual(f.Charge3.OrderBy(x => x));
    var mults = g.Select(x => x.Mult).ToList();
    var multByReading = Enumerable.Range(0, 4).ToDictionary(rd => readingNames[rd], rd => (object)ReadMult(mults, rd));
    var matchByReading = Enumerable.Range(0, 4).ToDictionary(rd => readingNames[rd], rd => (object)(ReadMult(mults, rd) == computed));
    for (int rd = 0; rd < 4; rd++) if (ReadMult(mults, rd) == computed) perReadingMultMatches[rd]++;
    bool full = consistentLines && structure && dimOk && chargeOk && ReadMult(mults, 0) == computed;
    if (full) rowsMatchedPrimary++;
    if (structure) structureMatched++;
    if (chargeOk) chargeMatched++;
    if (dimOk) dimMatched++;
    var labels = g.Select(x => x.Label).Where(x => x.Length > 0).Distinct().ToList();
    rowComparisons.Add(new Dictionary<string, object>
    {
        ["table"] = "section-11.3-third-table-(144)",
        ["draftRowNumber"] = g.Key,
        ["draftStructure"] = irrep.InternalName + " (left-handed)",
        ["draftPrintedMultiplicities"] = mults,
        ["draftPrintedDimension"] = f.Dim,
        ["draftElectricCharges"] = f.Charge3.Select(Q3).ToList(),
        ["draftGenerationLabel"] = labels.Count == 0 ? "none (unlabelled / exotic row)" : string.Join("; ", labels) + (g.Any(x => x.Label.Length == 0) ? " [only on some printed lines]" : ""),
        ["draftLabelledLineMultiplicities"] = g.Where(x => x.Label.Length > 0).Select(x => x.Mult).ToList(),
        ["computedStructurePresent"] = structure,
        ["computedMultiplicity"] = computed,
        ["computedMultiplicityInConjugate144"] = computedOther,
        ["computedDimension"] = irrep.InternalDim,
        ["computedElectricCharges"] = cc.Select(Q3).ToList(),
        ["draftMultiplicityByReading"] = multByReading,
        ["multiplicityMatchByReading"] = matchByReading,
        ["dimensionMatch"] = dimOk,
        ["chargeMatch"] = chargeOk,
        ["matchPrimaryReading"] = full,
    });
}
var familyTableComparisons = new List<Dictionary<string, object>>();
void CompareSmall(string table, string label, (string Name, int P, int Q, int W, int N)[] t, Dictionary<Irrep, int> computed, string carrier)
{
    foreach (var r in t)
    {
        var irr = I(r.P, r.Q, r.W, r.N);
        familyTableComparisons.Add(new Dictionary<string, object>
        {
            ["table"] = table, ["draftName"] = r.Name, ["draftStructure"] = irr.InternalName + " (left-handed)", ["draftMultiplicity"] = 1,
            ["draftGenerationLabel"] = label, ["computedCarrier"] = carrier, ["computedMultiplicity"] = computed.GetValueOrDefault(irr),
            ["match"] = computed.GetValueOrDefault(irr) == 1
        });
    }
}
CompareSmall("section-11.3-first-table", "known family (the draft's F rows; first/second generation)", table1, p1["nu"], "nu: (1/2,0) x 16");
CompareSmall("section-11.3-second-table", "spin-3/2 cousin 'generation' Q", table2, p1["Q"], "Q under pairing P1: (1,1/2) x 16bar");

Check("draft-table1-equals-computed-16", "draft", SameIrreps(t1, rep16), $"draft first table = {Show(t1)}; computed 16 = {Show(rep16)}");
Check("draft-table2-equals-computed-16bar", "draft", SameIrreps(t2, rep16bar), $"draft second table = {Show(t2)}; computed 16bar = {Show(rep16bar)}");
Check("draft-table3-row-numbers-are-1-to-23", "draft", rowGroups.Select(g => g.Key).SequenceEqual(Enumerable.Range(1, 23)) && zP1.Count == 23,
    $"draft prints {table3.Length} lines carrying {rowGroups.Count} distinct row numbers; the computed 144 has {zP1.Count} distinct (colour, isospin, signed Y) types");
Check("draft-table3-dimension-total-by-reading", "draft", readingTotals[0] == 144,
    "total dimension under each reading of the starred rows: " + string.Join(", ", Enumerable.Range(0, 4).Select(rd => $"{readingNames[rd]}={readingTotals[rd]}")) + "; only a reading totalling 144 can be a decomposition of the 144");
Check("draft-table3-matches-144-in-10x16bar-reading-A", "draft", SameIrreps(readingInv[0], zP1) && rowsMatchedPrimary == 23,
    $"rows fully matched (structure, signed n, multiplicity under reading A, dimension, electric charges): {rowsMatchedPrimary}/23");
for (int rd = 1; rd < 4; rd++)
    Check($"draft-table3-multiplicities-reading-{readingNames[rd]}", "draft", SameIrreps(readingInv[rd], zP1),
        $"multiplicity matches {perReadingMultMatches[rd]}/23, total dimension {readingTotals[rd]}; mismatching rows: " +
        string.Join(", ", rowGroups.Where(g => ReadMult(g.Select(x => x.Mult).ToList(), rd) != zP1.GetValueOrDefault(I(g.First().P, g.First().Q, g.First().W, g.First().N)))
            .Select(g => $"row {g.Key} draft {ReadMult(g.Select(x => x.Mult).ToList(), rd)} vs computed {zP1.GetValueOrDefault(I(g.First().P, g.First().Q, g.First().W, g.First().N))}")));
Check("draft-table3-is-not-the-144-in-10x16", "draft", !SameIrreps(readingInv[0], zP2) && SameIrreps(ConjAll(readingInv[0]), zP2),
    "the third table is the conjugate of the 144 inside 10 x 16; relative to the first table it is the 144 inside 10 x 16bar, i.e. the left-handed Z content when zeta is valued in the spinor of chirality opposite to nu (pairing P1)");
Check("draft-table3-charges", "draft", chargeMatched == 23 && dimMatched == 23, $"electric charge column Q = T3 + n/6 matches on {chargeMatched}/23 rows; printed per-copy dimension matches on {dimMatched}/23 rows");

// ---------------------------------------------------------------------------------------------------
// E. Generation claims
// ---------------------------------------------------------------------------------------------------
int CompleteSets(Dictionary<Irrep, int> inv, Dictionary<Irrep, int> set) => set.Keys.Min(k => inv.GetValueOrDefault(k));
Dictionary<Irrep, int> Remove(Dictionary<Irrep, int> inv, Dictionary<Irrep, int> set, int times)
{
    var d = new Dictionary<Irrep, int>(inv);
    foreach (var k in set.Keys) { d[k] -= times; if (d[k] == 0) d.Remove(k); }
    return d;
}

// (i)
bool nuOne = SameIrreps(p1["nu"], family);
bool traceP1Same = SameIrreps(p1["zetaGammaTrace"], family), traceP2Mirror = SameIrreps(p2["zetaGammaTrace"], mirror);
Check("claim-i-nu-is-one-family", "draft", nuOne, $"nu sector, (1/2,0): {Show(p1["nu"])}");
Check("claim-i-gamma-trace-same-chirality-pairing-P1", "draft", traceP1Same,
    $"zeta in Omega^1(S of chirality opposite to nu): 14-dimensional gamma trace at (1/2,0) = {Show(p1["zetaGammaTrace"])} - identical to the nu family, same chirality");
Check("claim-i-gamma-trace-mirror-pairing-P2", "draft", traceP2Mirror,
    $"zeta in Omega^1(S of the same chirality as nu): gamma trace at (1/2,0) = {Show(p2["zetaGammaTrace"])} - the conjugate (mirror) family");

// (ii)
bool fSame = SameIrreps(p1["F"], family), qMirror = SameIrreps(p1["Q"], mirror);
int zFamilySets = CompleteSets(zP1, family), zMirrorSets = CompleteSets(zP1, mirror);
var swapConv = new Convention { WeakIsSum = false };
bool dummy = true;
var nuSwapped = LhInternal(S64(0), swapConv, 1, 0, ref dummy);
bool qIsSwap = SameIrreps(p1["Q"], nuSwapped);
Check("claim-ii-eq-12-22-imposter-F-piece", "draft", fSame,
    $"the S(TX) x S(N) term of the 832 (eq. 12.22 'Imposter Third Generation'), pairing P1, at (1/2,0): {Show(p1["F"])} - identical to the nu family in every Lorentz x SM label; it differs only by sitting inside the irreducible 832 of Spin(7,7)");
Check("claim-ii-spin-three-halves-cousin-is-conjugate-family", "draft", qMirror && SameIrreps(p1["Q"], t2),
    $"Q, pairing P1, at (1,1/2): {Show(p1["Q"])} - the conjugate family; equals the draft's second table");
Check("claim-ii-cousin-equals-family-with-the-two-su2-factors-exchanged", "draft", qIsSwap,
    "the Q content equals the nu family recomputed with the roles of the two su(2) factors of so(4) exchanged (weak isospin read off H4-H5 instead of H4+H5): 'reversed weak isospin' is exact at the SU(4)xSU(2)xSU(2) stage");
Check("claim-ii-144-contains-exactly-one-complete-family-set", "draft", zFamilySets == 1 && zMirrorSets == 0,
    $"complete family sets inside the 144 (pairing P1, left-handed): {zFamilySets}; complete conjugate-family sets: {zMirrorSets}");

// labelled imposter lines of the third table
var labelled = new Dictionary<Irrep, int>();
foreach (var r in table3.Where(r => r.Label.Length > 0))
{
    var k = I(r.P, r.Q, r.W, r.N);
    labelled[k] = labelled.GetValueOrDefault(k) + int.Parse(r.Mult.TrimStart('*'));
}
bool labelledIsOneFamily = SameIrreps(labelled, family);
bool labelledContained = labelled.All(kv => zP1.GetValueOrDefault(kv.Key) >= kv.Value);
var labelledExcess = Remove(labelled, family, 1);
Check("claim-ii-labelled-imposter-lines-form-one-family", "draft", labelledIsOneFamily,
    $"lines labelled 'Imposter' (reading A multiplicities): {Show(labelled)}; internal dimension {DimOf(labelled)} (one family is 16); all present in the computed 144: {labelledContained}; excess over one family: {Show(labelledExcess)}");

// (iii)
var exoticComputed = Remove(zP1, family, 1);
var exoticDraftA = new Dictionary<Irrep, int>(readingInv[0]);
foreach (var (k, m) in labelled) { exoticDraftA[k] -= m; if (exoticDraftA[k] == 0) exoticDraftA.Remove(k); }
var exoticNonFamilyComputed = zP1.Where(kv => !family.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
var exoticNonFamilyDraft = readingInv[0].Where(kv => !family.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
Check("claim-iii-exotic-rows-match", "draft", SameIrreps(exoticNonFamilyComputed, exoticNonFamilyDraft),
    $"multiplets in the 144 whose quantum numbers are not those of a family member: computed {exoticNonFamilyComputed.Count} types, internal dimension {DimOf(exoticNonFamilyComputed)}; draft {exoticNonFamilyDraft.Count} types, dimension {DimOf(exoticNonFamilyDraft)}; identical={SameIrreps(exoticNonFamilyComputed, exoticNonFamilyDraft)}");
Check("claim-iii-remainder-after-one-family-set", "draft", SameIrreps(Remove(readingInv[0], family, 1), exoticComputed),
    $"144 minus one complete family set (dimension {DimOf(exoticComputed)}) still holds family-type multiplets: " +
    Show(exoticComputed.Where(kv => family.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value)) +
    "; the draft's unlabelled lines hold: " + Show(exoticDraftA.Where(kv => family.ContainsKey(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value)));

// (iv)
bool scFull = true;
var fullWeights = Sum(S64(0), S64(1), Tensor(V14, S64(0)), Tensor(V14, S64(1)));
var (fullKept, fullConj) = LeftHanded(Dec(fullWeights, std));
var fullHalf = InternalOf(fullKept, 1, 0);
var fullRs = InternalOf(fullKept, 2, 1);
bool fullVectorLike = NetIndex(fullHalf).Count == 0 && NetIndex(fullRs).Count == 0 && SameIrreps(fullKept, fullConj);
var halfP1Spin12 = AddInv(p1["nu"], p1["zetaGammaTrace"], p1["F"], p1["Z"]);
var halfP1Rs = p1["Q"];
var netHalf = NetIndex(halfP1Spin12);
var netRs = NetIndex(halfP1Rs);
var net144 = NetIndex(zP1);
var anHalf = AnomalySums(AddInv(halfP1Spin12));
Check("claim-iv-full-dirac-content-is-vector-like", "draft", fullVectorLike && scFull,
    $"nu in Omega^0(S+ + S-), zeta in Omega^1(S+ + S-): left-handed inventory internal dimension spin-1/2 {DimOf(fullHalf)}, spin-3/2 {DimOf(fullRs)}; net index N(r)-N(conj r) vanishes for every SM irrep at each Lorentz type: {fullVectorLike}");
Check("claim-iv-one-chiral-half-is-chiral", "draft", netHalf.Count > 0 && netRs.Count > 0,
    $"pairing P1 half (nu in S_p, zeta in Omega^1(S_(1-p))): spin-1/2 net index = {Show(netHalf)}; spin-3/2 net index = {Show(netRs)}");
Check("chiral-half-spin-half-anomaly-sums", "control", anHalf.Where(kv => kv.Key != "weakIndexTotalMod2").All(kv => kv.Value.IsZero),
    "spin-1/2 content of the P1 half: " + string.Join(", ", anHalf.Select(kv => $"{kv.Key}={kv.Value}")));

// ---------------------------------------------------------------------------------------------------
// F. Convention sweep (16 conventions): which statements are convention-independent
// ---------------------------------------------------------------------------------------------------
var sweep = new List<Dictionary<string, object>>();
int matchT1 = 0, matchT2 = 0, neither = 0;
bool relationalInvariant = true, tablesConsistentWheneverT1 = true, p2NeverMatchesTables = true;
foreach (bool weakSum in new[] { true, false })
    foreach (int ys in new[] { 1, -1 })
        foreach (bool cf in new[] { false, true })
            foreach (int par in new[] { 0, 1 })
            {
                var c = new Convention { WeakIsSum = weakSum, YSign = ys, ColourFlip = cf, NuParity = par };
                bool s2 = true;
                var a = Sectors(c, true, ref s2);
                var b = Sectors(c, false, ref s2);
                bool rel = s2 && SameIrreps(a["zetaGammaTrace"], a["nu"]) && SameIrreps(a["F"], a["nu"]) && SameIrreps(a["Q"], ConjAll(a["nu"]))
                    && CompleteSets(a["Z"], a["nu"]) == 1 && CompleteSets(a["Z"], ConjAll(a["nu"])) == 0
                    && SameIrreps(b["zetaGammaTrace"], ConjAll(a["nu"])) && SameIrreps(b["F"], ConjAll(a["nu"])) && SameIrreps(b["Q"], a["nu"])
                    && SameIrreps(b["Z"], ConjAll(a["Z"]));
                relationalInvariant &= rel;
                bool isT1 = SameIrreps(a["nu"], t1), isT2 = SameIrreps(a["nu"], t2);
                if (isT1) matchT1++; else if (isT2) matchT2++; else neither++;
                bool tabs = SameIrreps(a["Q"], t2) && SameIrreps(a["Z"], readingInv[0]);
                if (isT1 && !tabs) tablesConsistentWheneverT1 = false;
                if (isT1 && (SameIrreps(b["Q"], t2) || SameIrreps(b["Z"], readingInv[0]))) p2NeverMatchesTables = false;
                sweep.Add(new Dictionary<string, object>
                {
                    ["convention"] = c.Name, ["nuLeftHandedContent"] = Show(a["nu"]),
                    ["nuMatches"] = isT1 ? "draft first table" : isT2 ? "draft second table (conjugate family)" : "neither table literally (colour naming or Y sign flipped relative to both)",
                    ["relationalStatementsHold"] = rel,
                    ["pairingP1ReproducesSecondAndThirdTables"] = tabs
                });
            }
Check("convention-sweep-relational-invariance", "control", relationalInvariant,
    "in all 16 conventions (spinor parity x which su(2) is weak x sign of Y x colour naming): P1 gives trace = F = nu family, Q = conjugate, 144 holds exactly one complete nu-type set and no conjugate set; P2 gives the conjugate of every zeta piece");
Check("convention-sweep-table-consistency", "draft", tablesConsistentWheneverT1 && p2NeverMatchesTables && matchT1 > 0,
    $"conventions in which nu reproduces the first table: {matchT1}; the second table: {matchT2}; neither literally: {neither}. In every convention where nu is the first table, pairing P1 reproduces the second table (Q) and third table (Z) and pairing P2 reproduces neither");
Check("weyl-decomposition-validated-by-character-reconstruction", "control", decomposeValidated,
    "every irrep decomposition produced by the Weyl alternating-sum formula was rebuilt from independently generated su(2) and su(3) characters (Sym^p x Sym^q - Sym^(p-1) x Sym^(q-1)) and compared exactly with the input weight multiset");

// ---------------------------------------------------------------------------------------------------
// G. Verdict and output
// ---------------------------------------------------------------------------------------------------
bool tablesReproduced = SameIrreps(t1, rep16) && SameIrreps(t2, rep16bar) && rowsMatchedPrimary == 23;
string terminalStatus = controlFailed
    ? "internal-control-failure"
    : tablesReproduced
        ? (labelledIsOneFamily
            ? "draft-charge-tables-reproduced-by-exact-branching-imposter-labels-form-one-family"
            : "draft-charge-tables-reproduced-by-exact-branching-under-sum-reading-imposter-labelling-not-a-single-family-chirality-vector-like-only-in-full-dirac-content")
        : "draft-charge-table-mismatch-recorded";

var claimVerdicts = new Dictionary<string, object>
{
    ["i"] = new Dictionary<string, object>
    {
        ["nuSectorIsExactlyOneFamilyWithRightHandedNeutrino"] = nuOne,
        ["gammaTraceSectorIsExactlyOneFamily"] = traceP1Same || traceP2Mirror,
        ["gammaTraceSameChiralityAsNuUnderPairingP1"] = traceP1Same,
        ["gammaTraceMirrorOfNuUnderPairingP2"] = traceP2Mirror,
        ["statement"] = "Both sectors are exactly one family. Whether they are same-chirality or mirror is fixed entirely by which chiral half-spinor zeta is valued in; the draft's text after eq. 12.22 selects P1 (same chirality), and only P1 reproduces the second and third tables."
    },
    ["ii"] = new Dictionary<string, object>
    {
        ["eq1222ImposterPieceIsFamilyIdenticalToNu"] = fSame,
        ["spinThreeHalvesPieceIsConjugateFamily"] = qMirror,
        ["spinThreeHalvesPieceEqualsFamilyWithSu2FactorsExchanged"] = qIsSwap,
        ["completeFamilySetsInside144"] = zFamilySets,
        ["completeConjugateFamilySetsInside144"] = zMirrorSets,
        ["labelledImposterLinesFormOneFamily"] = labelledIsOneFamily,
        ["labelledImposterLines"] = Rows(labelled),
        ["labelledImposterExcessOverOneFamily"] = Rows(labelledExcess),
        ["statement"] = "Two different objects are called 'imposter' in the draft. Eq. 12.22 labels the spin-1/2 S(TX)xS(N) term (64 = one family, indistinguishable from nu by Lorentz x SM labels). The third table labels lines of the 144. The spin-3/2 piece is the conjugate family (second table); 'reversed weak isospin' is exact."
    },
    ["iii"] = new Dictionary<string, object>
    {
        ["exoticNonFamilyTypesMatchDraft"] = SameIrreps(exoticNonFamilyComputed, exoticNonFamilyDraft),
        ["exoticNonFamilyMultiplets"] = Rows(exoticNonFamilyComputed),
        ["remainderAfterOneFamilySet"] = Rows(exoticComputed),
    },
    ["iv"] = new Dictionary<string, object>
    {
        ["fullDiracContentVectorLike"] = fullVectorLike,
        ["oneChiralHalfSpinHalfNetIndex"] = Rows(netHalf),
        ["oneChiralHalfSpinThreeHalvesNetIndex"] = Rows(netRs),
        ["netIndexOf144Alone"] = Rows(net144),
        ["statement"] = "Established: with nu and zeta valued in full (S+ + S-) spinors the Lorentz x SM content is exactly vector-like. Established: one chiral half (P1) is chiral, with non-uniform net index across family members. Not established: any dynamical decoupling of the halves; no operator, action or mass term is examined here."
    }
};

var result = new Dictionary<string, object>
{
    ["phaseId"] = PhaseId,
    ["generatedAt"] = DateTimeOffset.UtcNow.ToString("o"),
    ["terminalStatus"] = terminalStatus,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["exactArithmeticOnly"] = true,
    ["conventions"] = new Dictionary<string, object>
    {
        ["weights"] = "so(14,C) Cartan weights H1..H7 (doubled); H1..H5 internal so(10), H6,H7 Lorentz so(4,C)",
        ["colour"] = "su(3) Dynkin labels a1=(H1-H2)/2, a2=(H2-H3)/2; 3 = (1,0)",
        ["weakIsospin"] = "2*T3_L = (H4+H5)/2; 2*T3_R = (H4-H5)/2",
        ["hypercharge"] = "Y = (B-L)/2 + T3_R with B-L = -(1/3)(H1+H2+H3); n = 6Y = -(H1+H2+H3) + 3*(H4-H5)/2; Q = T3_L + Y",
        ["lorentz"] = "2*j1 = (H6+H7)/2, 2*j2 = (H6-H7)/2; L = (1/2,0), spin-3/2 L-type = (1,1/2); left-handed inventory keeps j1>j2 and conjugates j1<j2",
        ["spinors"] = "16 = even number of minus signs in (H1..H5); 64_even = L x 16 + R x 16bar",
        ["counting"] = "one left-handed multiplet per conjugate pair (real spinor counting)",
        ["pairings"] = "P1: zeta valued in the half-spinor of chirality opposite to nu; P2: same chirality"
    },
    ["internalBranching"] = new Dictionary<string, object>
    {
        ["sixteen"] = Rows(rep16), ["sixteenBar"] = Rows(rep16bar), ["ten"] = Rows(rep10),
        ["oneFortyFourInsideTenTimesSixteen"] = Rows(rep144of16), ["oneFortyFourInsideTenTimesSixteenBar"] = Rows(rep144of16bar),
    },
    ["sectorsPairingP1"] = p1.ToDictionary(kv => kv.Key, kv => (object)Rows(kv.Value.ToDictionary(x => kv.Key is "Q" or "remainder832SpinThreeHalves" ? new Irrep(2, 1, x.Key.P, x.Key.Q, x.Key.T, x.Key.N) : new Irrep(1, 0, x.Key.P, x.Key.Q, x.Key.T, x.Key.N), x => x.Value))),
    ["sectorsPairingP2"] = p2.ToDictionary(kv => kv.Key, kv => (object)Rows(kv.Value.ToDictionary(x => kv.Key is "Q" or "remainder832SpinThreeHalves" ? new Irrep(2, 1, x.Key.P, x.Key.Q, x.Key.T, x.Key.N) : new Irrep(1, 0, x.Key.P, x.Key.Q, x.Key.T, x.Key.N), x => x.Value))),
    ["starReadings"] = Enumerable.Range(0, 4).Select(rd => new Dictionary<string, object>
    {
        ["reading"] = readingNames[rd], ["totalDimension"] = readingTotals[rd], ["multiplicityRowMatches"] = perReadingMultMatches[rd], ["equalsComputed144"] = SameIrreps(readingInv[rd], zP1)
    }).ToList(),
    ["rowMatchCountPrimaryReading"] = rowsMatchedPrimary,
    ["rowCount"] = rowGroups.Count,
    ["rowComparisons"] = rowComparisons,
    ["familyTableComparisons"] = familyTableComparisons,
    ["claimVerdicts"] = claimVerdicts,
    ["conventionSweep"] = sweep,
    ["anomalySumsOneFamily"] = an16.ToDictionary(kv => kv.Key, kv => (object)kv.Value.ToString()),
    ["checks"] = checks,
    ["checksPassed"] = checks.Count(c => (bool)c["passed"]),
    ["checksTotal"] = checks.Count,
    ["limitations"] = new[]
    {
        "Representation bookkeeping only: no operator, action, coupling, mass term or decoupling mechanism is tested.",
        "The compact SU(3)xSU(2)xU(1) labels are read through the maximal compact subgroup of Spin(6,4); weights are computed on the complexification.",
        "The draft's 16+/16-, 144+/144- and S_L/S_R names are not fixed by the draft; both pairings and 16 label conventions are enumerated instead of choosing one.",
        "Electric-charge fractions in the third table were reconstructed from a stacked-fraction PDF text layer.",
        "No statement about any measured quantity or particle mass is made."
    }
};

string outDir = Path.Combine(FindStudyDir(), "output");
Directory.CreateDirectory(outDir);
var opts = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "draft_generation_charge_table_branching_audit.json"), JsonSerializer.Serialize(result, opts));
var summary = new Dictionary<string, object>
{
    ["phaseId"] = PhaseId,
    ["generatedAt"] = result["generatedAt"],
    ["terminalStatus"] = terminalStatus,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["rowMatchCountPrimaryReading"] = rowsMatchedPrimary,
    ["rowCount"] = rowGroups.Count,
    ["starReadings"] = result["starReadings"],
    ["rowComparisons"] = rowComparisons.Select(r => new Dictionary<string, object>
    {
        ["draftRowNumber"] = r["draftRowNumber"], ["draftStructure"] = r["draftStructure"], ["draftPrintedMultiplicities"] = r["draftPrintedMultiplicities"],
        ["computedMultiplicity"] = r["computedMultiplicity"], ["draftGenerationLabel"] = r["draftGenerationLabel"], ["matchPrimaryReading"] = r["matchPrimaryReading"]
    }).ToList(),
    ["claimVerdicts"] = claimVerdicts,
    ["checks"] = checks,
    ["checksPassed"] = result["checksPassed"],
    ["checksTotal"] = result["checksTotal"],
};
File.WriteAllText(Path.Combine(outDir, "draft_generation_charge_table_branching_audit_summary.json"), JsonSerializer.Serialize(summary, opts));

foreach (var c in checks.Where(c => !(bool)c["passed"])) Console.WriteLine($"NOT PASSED [{c["kind"]}] {c["checkId"]}: {c["detail"]}");
Console.WriteLine($"rows matched (primary reading A): {rowsMatchedPrimary}/{rowGroups.Count}");
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => (bool)c["passed"])}/{checks.Count}");
return controlFailed ? 2 : 0;

static string FindStudyDir()
{
    const string name = "phase629_draft_generation_charge_table_branching_audit_001";
    foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
    {
        string? d = start;
        while (d != null)
        {
            if (Path.GetFileName(d.TrimEnd(Path.DirectorySeparatorChar)) == name) return d;
            string cand = Path.Combine(d, "studies", name);
            if (Directory.Exists(cand)) return cand;
            d = Path.GetDirectoryName(d.TrimEnd(Path.DirectorySeparatorChar));
        }
    }
    throw new InvalidOperationException("study directory not found");
}
