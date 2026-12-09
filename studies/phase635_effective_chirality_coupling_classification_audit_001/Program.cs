using System.Numerics;
using System.Text.Json;
using Phase629;
using Phase635;
using static Phase629.Alg;

// Phase635 - exact classification of the mass-type couplings that "effective chirality" would need,
// for the fermion content of the April 2021 draft (nu in Omega^0(S), zeta in Omega^1(S) on Y^14, signature (7,7),
// reduced along X^4 with normal fibre N^(6,4)). Integer weight arithmetic and signed-permutation Clifford
// matrices only; no floating point enters any verdict. No statement about any measured quantity is made.

const string PhaseId = "phase635-effective-chirality-coupling-classification-audit";

var checks = new List<Dictionary<string, object>>();
bool controlFailed = false;
void Check(string id, string kind, bool passed, string detail)
{
    checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["kind"] = kind, ["passed"] = passed, ["detail"] = detail });
    if (kind == "control" && !passed) controlFailed = true;
}

// ---------------------------------------------------------------------------------------------------
// 0. Predictions, written down before any of the computations below were run (see STUDY.md).
// ---------------------------------------------------------------------------------------------------
var predictions = new List<Dictionary<string, object>>();
void Prediction(string id, string statement, bool held, string outcome)
{
    predictions.Add(new Dictionary<string, object> { ["predictionId"] = id, ["statement"] = statement, ["held"] = held, ["outcome"] = outcome });
    Check("prediction-" + id, "prediction", held, statement + " | outcome: " + outcome);
}

// ---------------------------------------------------------------------------------------------------
// 1. Weights and sectors (conventions of phase629)
// ---------------------------------------------------------------------------------------------------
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

var std = new Convention();
bool decomposeValidated = true;
Dictionary<Irrep, int> Dec(Dictionary<string, int> m)
{
    var proj = ProjectAll(m, std);
    var d = Decompose(proj);
    if (!SameProj(Reconstruct(d), proj)) decomposeValidated = false;
    return d;
}
Irrep I(int p, int q, int weakDim, int n) => new(0, 0, p, q, weakDim - 1, n);
string YOf(int n)
{
    int g = (int)BigInteger.GreatestCommonDivisor(System.Math.Abs(n), 6);
    int num = n / g, den = 6 / g;
    return den == 1 ? num.ToString() : $"{num}/{den}";
}
string Show(Dictionary<Irrep, int> inv) => inv.Count == 0 ? "(empty)" : string.Join(" + ", inv
    .OrderByDescending(kv => kv.Key.ColourDim).ThenByDescending(kv => kv.Key.T).ThenBy(kv => kv.Key.P).ThenBy(kv => kv.Key.N)
    .Select(kv => (kv.Value > 1 ? kv.Value + "*" : "") + kv.Key.InternalName));
List<Dictionary<string, object>> Rows(Dictionary<Irrep, int> inv) => inv
    .OrderByDescending(kv => kv.Key.ColourDim).ThenByDescending(kv => kv.Key.T).ThenBy(kv => kv.Key.P).ThenBy(kv => kv.Key.N)
    .Select(kv => new Dictionary<string, object>
    {
        ["colour"] = kv.Key.ColourName, ["weakDim"] = kv.Key.WeakDim, ["n"] = kv.Key.N, ["y"] = YOf(kv.Key.N),
        ["multiplicity"] = kv.Value, ["dimEach"] = kv.Key.InternalDim
    }).ToList();

// Sector list. s = 0 is "S+", s = 1 is "S-" (minus-parity of the so(14) half-spinor weights).
// Half A = {nu+, zeta-} is the draft's upper half (nu in Omega^0(S+), zeta in Omega^1(S-), section 11 diagram and the
// text after eq. 12.22); half B = {nu-, zeta+} is its conjugate.
var sectors = new List<Sector>();
for (int s = 0; s < 2; s++)
{
    string sg = s == 0 ? "+" : "-";
    string zHalf = s == 1 ? "A" : "B";
    sectors.Add(new Sector($"nu{sg}", s == 0 ? "A" : "B", s, 0, "nu", S64(s)));
    sectors.Add(new Sector($"zeta{sg}.gammaTrace", zHalf, s, 1, "trace", S64(1 - s)));
    sectors.Add(new Sector($"zeta{sg}.F", zHalf, s, 1, "F", PieceF(s)));
    sectors.Add(new Sector($"zeta{sg}.Q", zHalf, s, 1, "Q", PieceQ(s)));
    sectors.Add(new Sector($"zeta{sg}.Z", zHalf, s, 1, "Z", PieceZ(s)));
}
{
    bool ok = true;
    for (int s = 0; s < 2; s++)
        ok &= Same(Sum(S64(1 - s), PieceF(s), PieceQ(s), PieceZ(s)), Tensor(V14, S64(s)));
    int total = sectors.Sum(x => Count(x.W));
    Check("sector-split-exhausts-field-content", "control", ok && total == 2 * (64 + 896),
        $"Omega^1 (x) S_s = gamma-trace (64) + F (64) + Q (192) + Z (576) as exact so(14) weight multisets for both s; total complex dimension of nu+, nu-, zeta+, zeta- = {total} (expected {2 * (64 + 896)})");
}

// ---------------------------------------------------------------------------------------------------
// 2. Symmetry groups and left-handed entries
// ---------------------------------------------------------------------------------------------------
int[] E(int i, int j, int sign) { var v = new int[Rank]; v[i] = 2; v[j] = 2 * sign; return v; }
var lorentzRoots = new[] { E(5, 6, -1), E(5, 6, 1) };
var rsSmBl = new RootSystem("su3+su2+u1+u1", new[] { E(0, 1, -1), E(1, 2, -1), E(3, 4, 1) }.Concat(lorentzRoots));
var rsLr = new RootSystem("su3+su2+su2+u1", new[] { E(0, 1, -1), E(1, 2, -1), E(3, 4, -1), E(3, 4, 1) }.Concat(lorentzRoots));
var rsCompact = new RootSystem("so6+so4", new[] { E(0, 1, -1), E(1, 2, -1), E(1, 2, 1), E(3, 4, -1), E(3, 4, 1) }.Concat(lorentzRoots));
var rsSo10 = new RootSystem("so10", new[] { E(0, 1, -1), E(1, 2, -1), E(2, 3, -1), E(3, 4, -1), E(3, 4, 1) }.Concat(lorentzRoots));
var rsSo14 = new RootSystem("so14", new[] { E(0, 1, -1), E(1, 2, -1), E(2, 3, -1), E(3, 4, -1), E(4, 5, -1), E(5, 6, -1), E(5, 6, 1) });

bool carriersSelfConjugate = true, unresolvedReality = false;
List<Entry> SmEntries(IEnumerable<Sector> secs)
{
    var list = new List<Entry>();
    foreach (var sec in secs)
    {
        var (kept, conj) = LeftHanded(Dec(sec.W));
        if (!SameIrreps(kept, conj)) carriersSelfConjugate = false;
        foreach (var (r, m) in kept)
        {
            string cls = $"({r.A},{r.B})|{r.P},{r.Q},{r.T},{r.N}";
            string ccls = $"({r.A},{r.B})|{r.Q},{r.P},{r.T},{-r.N}";
            int reality = cls == ccls ? (r.T % 2 == 0 ? 1 : -1) : 0;
            list.Add(new Entry(sec, r.A, r.B, cls, ccls, reality, r.InternalDim, new Dictionary<Irrep, int> { [r.Internal()] = 1 }, m, r.InternalName));
        }
    }
    return list;
}
List<Entry> EmEntries(List<Entry> smEntries)
{
    // SU(3) x U(1)_em: 6Q = 3*(2 T3) + n. The abelian label carried in the Irrep record is 6Q here.
    var list = new List<Entry>();
    foreach (var e in smEntries)
    {
        var r = e.Sm.Keys.Single();
        for (int m = -r.T; m <= r.T; m += 2)
        {
            int q6 = 3 * m + r.N;
            string cls = $"({e.LA},{e.LB})|{r.P},{r.Q}|6Q={q6}";
            string ccls = $"({e.LA},{e.LB})|{r.Q},{r.P}|6Q={-q6}";
            var lab = new Irrep(0, 0, r.P, r.Q, 0, q6);
            list.Add(new Entry(e.Sector, e.LA, e.LB, cls, ccls, cls == ccls ? 1 : 0, lab.ColourDim, new Dictionary<Irrep, int> { [lab] = 1 }, e.Mult,
                $"[{lab.ColourName}] 6Q={q6}"));
        }
    }
    return list;
}
List<Entry> GenericEntries(RootSystem rs, IEnumerable<Sector> secs)
{
    var list = new List<Entry>();
    foreach (var sec in secs)
    {
        var dec = rs.Decompose(sec.W);
        foreach (var (k, m) in dec)
        {
            var hw = Parse(k);
            int a = (hw[5] + hw[6]) / 2, b = (hw[5] - hw[6]) / 2;
            if (a == b) throw new InvalidOperationException("bosonic Lorentz label in a fermion carrier");
            if (a < b)
            {
                var fc = (int[])hw.Clone();
                for (int i = 0; i < 5; i++) fc[i] = -fc[i];
                fc[6] = -fc[6];
                if (dec.GetValueOrDefault(Key(rs.Dominant(fc))) != m) carriersSelfConjugate = false;
                continue;
            }
            var ic = (int[])hw.Clone();
            for (int i = 0; i < 5; i++) ic[i] = -ic[i];
            string ccls = Key(rs.Dominant(ic));
            int reality = 0;
            if (ccls == k) { reality = 2; unresolvedReality = true; }
            var ch = rs.Character(hw);
            int dim = Count(ch) / ((a + 1) * (b + 1));
            var sm = InternalOf(Dec(ch), a, b);
            if (DimOf(sm) != dim) throw new InvalidOperationException("Standard Model branching dimension mismatch");
            list.Add(new Entry(sec, a, b, k, ccls, reality, dim, sm, m, $"{rs.Name} irrep dim {dim} hw[{string.Join(",", hw.Take(5))}]"));
        }
    }
    return list;
}

var groupNames = new (string Id, string Name)[]
{
    ("sm", "SU(3) x SU(2) x U(1)_Y (Standard Model group, rank 4)"),
    ("smPlusBminusL", "SU(3) x SU(2) x U(1) x U(1) (rank 5: Standard Model group plus B-L)"),
    ("su3su2su2u1", "SU(3) x SU(2) x SU(2) x U(1) (full-rank subgroup with both su(2) factors of so(4))"),
    ("spin6spin4", "Spin(6) x Spin(4) (maximal compact subgroup of Spin(6,4))"),
    ("spin64", "Spin(6,4) (complexified so(10); the full normal-bundle structure group)"),
    ("su3u1em", "SU(3) x U(1)_em (weak isospin broken; abelian label is 6Q)")
};
var smEntriesFull = SmEntries(sectors);
var entriesByGroup = new Dictionary<string, List<Entry>>
{
    ["sm"] = smEntriesFull,
    ["smPlusBminusL"] = GenericEntries(rsSmBl, sectors),
    ["su3su2su2u1"] = GenericEntries(rsLr, sectors),
    ["spin6spin4"] = GenericEntries(rsCompact, sectors),
    ["spin64"] = GenericEntries(rsSo10, sectors),
    ["su3u1em"] = EmEntries(smEntriesFull)
};
Check("carriers-self-conjugate-and-reality-resolved", "control", carriersSelfConjugate && !unresolvedReality,
    "every sector is closed under conjugation as a Lorentz x G representation for all six groups G (so one left-handed multiplet per conjugate pair is well defined; real Spin(7,7)-spinor counting, a complex field doubles every multiplicity uniformly); no self-conjugate internal irrep occurs for the four full-rank groups (their centre acts by a non-real character on every spinorial irrep), and for the Standard Model and SU(3) x U(1)_em groups every self-conjugate irrep's reality type is decided (colour (p,p), even weak dimension labels, zero abelian charge)");
{
    bool dimsOk = entriesByGroup.All(kv => kv.Value.Where(e => e.LA == 1).Sum(e => e.Dim * e.Mult) == 2 * (16 + 16 + 16 + 144)
        && kv.Value.Where(e => e.LA == 2).Sum(e => e.Dim * e.Mult) == 2 * 16);
    Check("left-handed-internal-dimension-totals", "control", dimsOk,
        "for every group: left-handed spin-1/2 internal dimension = 2*(16+16+16+144) = 384 (nu, gamma-trace, F, Z in both halves) and spin-3/2 internal dimension = 2*16 = 32; " +
        string.Join("; ", entriesByGroup.Select(kv => $"{kv.Key}: {kv.Value.Sum(e => e.Mult)} multiplets")));
}

// ---------------------------------------------------------------------------------------------------
// 3. Mass-pairing engine
// ---------------------------------------------------------------------------------------------------
// A mass-type bilinear of two left-handed fields of the same Lorentz type exists exactly when their internal classes are
// conjugate (and all imposed gradings allow it). For conjugate classes c != cbar with N, Nbar copies the invariant
// bilinears form an N x Nbar matrix (maximal rank min(N, Nbar)); for a real self-conjugate class the mass matrix is
// symmetric N x N (maximal rank N); for a pseudoreal one antisymmetric (maximal rank 2*floor(N/2)).
string ClassKey(Entry e, Grading g) => $"{e.Cls}#{g.Z2(e)}#{g.U1(e)}";
string ConjKey(Entry e, Grading g) => $"{e.ConjCls}#{g.Z2(e)}#{-g.U1(e)}";

RemainderResult Remainder(List<Entry> entries, Grading g)
{
    var count = new Dictionary<string, int>();
    var rep = new Dictionary<string, Entry>();
    var conjOf = new Dictionary<string, string>();
    foreach (var e in entries)
    {
        var k = ClassKey(e, g);
        count[k] = count.GetValueOrDefault(k) + e.Mult;
        rep.TryAdd(k, e);
        conjOf[k] = ConjKey(e, g);
    }
    long bilinears = 0;
    int total = 0;
    var rem = new List<(Entry Rep, int N, string Key)>();
    foreach (var (k, n) in count)
    {
        total += n;
        var ck = conjOf[k];
        var e = rep[k];
        if (ck == k)
        {
            if (e.Reality == 1) bilinears += (long)n * (n + 1) / 2;
            else if (e.Reality == -1) { bilinears += (long)n * (n - 1) / 2; if (n % 2 == 1) rem.Add((e, 1, k)); }
            else throw new InvalidOperationException("self-conjugate class of undecided reality");
        }
        else
        {
            int nb = count.GetValueOrDefault(ck);
            if (string.CompareOrdinal(k, ck) < 0) bilinears += (long)n * nb;
            if (n > nb) rem.Add((e, n - nb, k));
        }
    }
    var sm = new Dictionary<(int, int), Dictionary<Irrep, int>>();
    foreach (var (e, n, _) in rem)
    {
        if (!sm.TryGetValue((e.LA, e.LB), out var d)) sm[(e.LA, e.LB)] = d = new Dictionary<Irrep, int>();
        foreach (var (ir, c) in e.Sm) d[ir] = d.GetValueOrDefault(ir) + n * c;
    }
    return new RemainderResult(bilinears, total, rem, sm);
}

int ExplicitRank(List<Entry> entries, Grading g)
{
    // One deterministic pseudo-random integer instance of the most general allowed mass matrix (multiplet space),
    // exact rank by fraction-free elimination. It is a lower bound for the maximal rank; the class formula is the upper bound.
    var keys = new List<(string K, string Ck, int Reality)>();
    foreach (var e in entries)
        for (int m = 0; m < e.Mult; m++) keys.Add((ClassKey(e, g), ConjKey(e, g), e.Reality));
    int n = keys.Count;
    var mat = new BigInteger[n][];
    for (int i = 0; i < n; i++) mat[i] = new BigInteger[n];
    ulong state = 88172645463325252UL;
    int Next() { state ^= state << 13; state ^= state >> 7; state ^= state << 17; return 1 + (int)(state % 997); }
    for (int i = 0; i < n; i++)
        for (int j = i; j < n; j++)
        {
            if (keys[j].K != keys[i].Ck) continue;
            int r = Next();
            bool self = keys[i].K == keys[i].Ck;
            if (i == j) { if (keys[i].Reality == 1) mat[i][i] = r; }
            else if (self && keys[i].Reality == -1) { mat[i][j] = r; mat[j][i] = -r; }
            else { mat[i][j] = r; mat[j][i] = r; }
        }
    return ExactRank(mat, n);
}

Irrep[] fam5 = { I(1, 0, 2, 1), I(0, 1, 1, -4), I(0, 1, 1, 2), I(0, 0, 2, -3), I(0, 0, 1, 6) };
Irrep singlet = I(0, 0, 1, 0);
(int Fam, int Mir, bool Exact, bool NetEmpty, int StatesHalf, int StatesRs) Analyse(RemainderResult r)
{
    var half = r.Sm.GetValueOrDefault((1, 0)) ?? new Dictionary<Irrep, int>();
    var rs = r.Sm.GetValueOrDefault((2, 1)) ?? new Dictionary<Irrep, int>();
    int fam = fam5.Min(f => half.GetValueOrDefault(f));
    int mir = fam5.Min(f => half.GetValueOrDefault(f.Conj()));
    bool exact = rs.Count == 0;
    foreach (var (ir, c) in half)
    {
        if (ir == singlet) continue;
        if (fam5.Contains(ir)) { if (c != fam) exact = false; }
        else if (fam5.Contains(ir.Conj())) { if (c != mir) exact = false; }
        else exact = false;
    }
    bool net = r.Sm.Values.All(d => NetIndex(d).Count == 0);
    return (fam, mir, exact, net, DimOf(half), DimOf(rs));
}

string HalfName(int la) => la == 1 ? "spin-1/2 (1/2,0)" : la == 2 ? "spin-3/2 (1,1/2)" : $"A={la}";

// Gradings (candidate extra symmetries beyond the continuous group). Z2 gradings allow a bilinear only between equal
// labels; U(1) charges must add to zero.
var gNone = new Grading("none", "no symmetry beyond Lorentz x G", _ => "", _ => 0);
var gHalf = new Grading("z2-half", "Z2 distinguishing the draft's two halves A = {nu+, zeta-}, B = {nu-, zeta+} (the grading respected by all odd-derivative terms; this is the draft's decoupling limit)", e => e.Sector.Half, _ => 0);
var gSChir = new Grading("z2-spinor-chirality", "Z2 = 14-dimensional chirality of the spinor factor (S+ fields versus S- fields)", e => e.Sector.SChir.ToString(), _ => 0);
var gForm = new Grading("z2-form-degree", "Z2 = form degree (nu versus zeta; forbids nu-zeta mixing)", e => e.Sector.FormDeg.ToString(), _ => 0);
var gHalfForm = new Grading("z2-half-and-form-degree", "both Z2 gradings (equivalently spinor chirality and form degree separately)", e => e.Sector.Half + e.Sector.FormDeg, _ => 0);
var gAxial4 = new Grading("u1-four-dimensional-axial", "U(1) with charge +1 on every left-handed multiplet (the four-dimensional chiral rotation)", _ => "", _ => 1);
var gHalfU1 = new Grading("u1-half-number", "U(1) with charge +1 on left-handed multiplets of half A and -1 on those of half B (allows only A-B pairings)", _ => "", e => e.Sector.Half == "A" ? 1 : -1);
var gSpinorAxial = new Grading("u1-axial-on-nu-and-gamma-trace-only", "U(1) with charge +1 on the left-handed multiplets of nu and of the gamma-trace of zeta, 0 on the 832 pieces (covariant in 14 dimensions)", _ => "", e => e.Sector.Kind is "nu" or "trace" ? 1 : 0);
var gTripleAxial = new Grading("u1-axial-on-nu-gamma-trace-and-F", "U(1) with charge +1 on nu, gamma-trace and the F piece, 0 on Q and Z (splits the irreducible 832, so not covariant in 14 dimensions)", _ => "", e => e.Sector.Kind is "nu" or "trace" or "F" ? 1 : 0);
var namedGradings = new[] { gNone, gHalf, gSChir, gForm, gHalfForm, gAxial4, gHalfU1, gSpinorAxial, gTripleAxial };

// ---------------------------------------------------------------------------------------------------
// 4. Controls: phase629 counts, toy index-theorem cases, singlet counting
// ---------------------------------------------------------------------------------------------------
var rep16 = InternalOf(Dec(S16(0)), 0, 0);
var rep16bar = InternalOf(Dec(S16(1)), 0, 0);
var family = new Dictionary<Irrep, int>
{
    [I(1, 0, 2, 1)] = 1, [I(0, 1, 1, -4)] = 1, [I(0, 1, 1, 2)] = 1, [I(0, 0, 2, -3)] = 1, [I(0, 0, 1, 6)] = 1, [I(0, 0, 1, 0)] = 1
};
Check("sixteen-is-one-family", "control", SameIrreps(rep16, family) && SameIrreps(rep16bar, ConjAll(family)),
    $"16 = {Show(rep16)}; 16bar = {Show(rep16bar)} (n = 6Y)");

Dictionary<Irrep, int> SectorInv(string name, int la) => smEntriesFull.Where(e => e.Sector.Name == name && e.LA == la)
    .GroupBy(e => e.Sm.Keys.Single()).ToDictionary(gr => gr.Key, gr => gr.Sum(e => e.Mult));
Dictionary<Irrep, int> HalfInv(string half, int la) => smEntriesFull.Where(e => e.Sector.Half == half && e.LA == la)
    .GroupBy(e => e.Sm.Keys.Single()).ToDictionary(gr => gr.Key, gr => gr.Sum(e => e.Mult));
{
    bool ok = SameIrreps(SectorInv("nu+", 1), rep16) && SameIrreps(SectorInv("zeta-.gammaTrace", 1), rep16)
        && SameIrreps(SectorInv("zeta-.F", 1), rep16) && SameIrreps(SectorInv("zeta-.Q", 2), rep16bar)
        && DimOf(SectorInv("zeta-.Z", 1)) == 144
        && SameIrreps(SectorInv("nu-", 1), rep16bar) && SameIrreps(SectorInv("zeta+.gammaTrace", 1), rep16bar)
        && SameIrreps(SectorInv("zeta+.F", 1), rep16bar) && SameIrreps(SectorInv("zeta+.Q", 2), rep16)
        && SameIrreps(SectorInv("zeta+.Z", 1), ConjAll(SectorInv("zeta-.Z", 1)));
    Check("phase629-sector-content-reproduced", "control", ok,
        "half A: nu+ = 16, gamma-trace(zeta-) = 16, F- = 16 (spin 1/2), Q- = 16bar (spin 3/2), Z- of internal dimension 144; half B is the conjugate sector by sector (16 = one left-handed family incl. a singlet, as in phase629)");
}
var fullHalf = AddInv(HalfInv("A", 1), HalfInv("B", 1));
var fullRs = AddInv(HalfInv("A", 2), HalfInv("B", 2));
var netA12 = NetIndex(HalfInv("A", 1));
var netA32 = NetIndex(HalfInv("A", 2));
Check("full-content-vector-like", "control", NetIndex(fullHalf).Count == 0 && NetIndex(fullRs).Count == 0,
    "full Dirac content (both halves): N(R) = N(Rbar) for every Standard Model irrep at spin 1/2 and at spin 3/2");
{
    var expect = new Dictionary<Irrep, int>
    {
        [I(1, 0, 2, 1)] = 6, [I(0, 1, 1, -4)] = 5, [I(0, 1, 1, 2)] = 4, [I(0, 0, 2, -3)] = 4, [I(0, 0, 1, 6)] = 4
    };
    bool ok = expect.All(kv => netA12.GetValueOrDefault(kv.Key) == kv.Value);
    Check("phase629-net-index-reproduced-task-statement", "control", ok,
        $"half A spin-1/2 net index contains (3,2)_1 x6, (3bar,1)_-4 x5, (3bar,1)_2 x4, (1,2)_-3 x4, (1,1)_6 x4 (n = 6Y) plus exotics; full net index = {Show(netA12)}; spin-3/2 net index = {Show(netA32)}");
}
// cross-reference with the recorded phase629 output
string? repoRoot = Directory.GetCurrentDirectory();
while (repoRoot != null && !Directory.Exists(Path.Combine(repoRoot, "studies"))) repoRoot = Path.GetDirectoryName(repoRoot);
{
    string p629 = repoRoot == null ? "" : Path.Combine(repoRoot, "studies", "phase629_draft_generation_charge_table_branching_audit_001", "output", "draft_generation_charge_table_branching_audit_summary.json");
    if (!File.Exists(p629)) Check("phase629-recorded-net-index-cross-check", "crossReference", false, "phase629 summary not found; cross-check not performed");
    else
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(p629));
        Dictionary<Irrep, int> Read(string prop)
        {
            var d = new Dictionary<Irrep, int>();
            foreach (var row in doc.RootElement.GetProperty("claimVerdicts").GetProperty("iv").GetProperty(prop).EnumerateArray())
            {
                var (p, q) = row.GetProperty("colour").GetString() switch
                {
                    "1" => (0, 0), "3" => (1, 0), "3bar" => (0, 1), "6" => (2, 0), "6bar" => (0, 2), "8" => (1, 1),
                    _ => throw new InvalidOperationException("unknown colour name")
                };
                d[I(p, q, row.GetProperty("weakDim").GetInt32(), row.GetProperty("n").GetInt32())] = row.GetProperty("multiplicity").GetInt32();
            }
            return d;
        }
        bool ok = SameIrreps(Read("oneChiralHalfSpinHalfNetIndex"), netA12) && SameIrreps(Read("oneChiralHalfSpinThreeHalvesNetIndex"), netA32);
        Check("phase629-recorded-net-index-cross-check", "crossReference", ok,
            "the net index of half A computed here equals the rows recorded in the phase629 summary (spin 1/2 and spin 3/2), row by row");
    }
}

// singlet counting, independent of the label-matching rule: number of trivial irreps in R_i (x) R_j by exact product decomposition
Dictionary<Irrep, int> SmProduct(Irrep a, Irrep b)
{
    var ca = Reconstruct(new Dictionary<Irrep, int> { [a] = 1 });
    var cb = Reconstruct(new Dictionary<Irrep, int> { [b] = 1 });
    var prod = new Dictionary<(int, int, int, int, int, int), int>();
    foreach (var (x, cx) in ca)
        foreach (var (y, cy) in cb)
        {
            var k = (x.Item1 + y.Item1, x.Item2 + y.Item2, x.Item3 + y.Item3, x.Item4 + y.Item4, x.Item5 + y.Item5, x.Item6 + y.Item6);
            prod[k] = prod.GetValueOrDefault(k) + cx * cy;
        }
    var d = Decompose(prod);
    if (!SameProj(Reconstruct(d), prod)) decomposeValidated = false;
    return d;
}
var smTypes = fullHalf.Keys.OrderByDescending(r => r.ColourDim).ThenByDescending(r => r.T).ThenBy(r => r.P).ThenBy(r => r.N).ToList();
var productCache = new Dictionary<(Irrep, Irrep), Dictionary<Irrep, int>>();
{
    bool ok = true;
    int pairs = 0, withSinglet = 0;
    for (int i = 0; i < smTypes.Count; i++)
        for (int j = i; j < smTypes.Count; j++)
        {
            var pr = SmProduct(smTypes[i], smTypes[j]);
            productCache[(smTypes[i], smTypes[j])] = pr;
            int s = pr.GetValueOrDefault(singlet);
            pairs++;
            if (s > 0) withSinglet++;
            if (s != (smTypes[j] == smTypes[i].Conj() ? 1 : 0)) ok = false;
        }
    Check("bare-mass-selection-rule-by-product-decomposition", "control", ok,
        $"{smTypes.Count} distinct Standard Model irreps occur at spin 1/2; of the {pairs} unordered pairs exactly {withSinglet} have a group-invariant bilinear, and the count of invariants in R_i (x) R_j (exact product decomposition) is 1 if R_j = conj(R_i) and 0 otherwise in every case");
}

// toy cases with known answers
{
    var toyFamily = new List<Sector> { new("toy.family", "A", 0, 0, "nu", S64(0)) };
    var toyPair = new List<Sector> { new("toy.family", "A", 0, 0, "nu", S64(0)), new("toy.mirror", "B", 1, 0, "nu", S64(1)) };
    var smOne = Remainder(SmEntries(toyFamily), gNone);
    var blOne = Remainder(GenericEntries(rsSmBl, toyFamily), gNone);
    var so10One = Remainder(GenericEntries(rsSo10, toyFamily), gNone);
    var emOne = Remainder(EmEntries(SmEntries(toyFamily)), gNone);
    var smPair = Remainder(SmEntries(toyPair), gNone);
    var so10Pair = Remainder(GenericEntries(rsSo10, toyPair), gNone);
    int st(RemainderResult r) => r.Rem.Sum(x => x.N * x.Rep.Dim);
    Check("toy-one-family-alone", "control", st(smOne) == 15 && st(blOne) == 16 && st(so10One) == 16 && st(emOne) == 0,
        $"one left-handed 16 alone: massless internal states = {st(so10One)} under Spin(6,4), {st(blOne)} under the rank-5 group with B-L, {st(smOne)} under the bare Standard Model group (the singlet (1,1)_0 has an invariant symmetric self-pairing; the 15 charged states are protected), {st(emOne)} under SU(3) x U(1)_em (every state has a conjugate partner once weak isospin is broken). Known answers 16 / 16 / 15 / 0.");
    Check("toy-family-plus-mirror", "control", st(smPair) == 0 && st(so10Pair) == 0 && ExplicitRank(SmEntries(toyPair), gNone) == 12,
        $"one 16 plus one 16bar: massless states = {st(smPair)} (Standard Model group), {st(so10Pair)} (Spin(6,4)); explicit generic mass matrix on the 12 multiplets has exact rank {ExplicitRank(SmEntries(toyPair), gNone)}. Known answer 0.");
}

// ---------------------------------------------------------------------------------------------------
// 5. Task 2: multiplet table and bare-mass classification
// ---------------------------------------------------------------------------------------------------
var multipletTable = smEntriesFull.Select(e =>
{
    var r = e.Sm.Keys.Single();
    return new Dictionary<string, object>
    {
        ["sector"] = e.Sector.Name, ["half"] = e.Sector.Half, ["lorentz"] = HalfName(e.LA), ["colour"] = r.ColourName,
        ["weakDim"] = r.WeakDim, ["n"] = r.N, ["y"] = YOf(r.N), ["multiplicity"] = e.Mult, ["internalDim"] = r.InternalDim
    };
}).ToList();
var aggregateTable = new List<Dictionary<string, object>>();
foreach (var (la, inv) in new[] { (1, fullHalf), (2, fullRs) })
    foreach (var row in Rows(inv))
    {
        var ir = inv.Keys.First(k => k.ColourName == (string)row["colour"] && k.WeakDim == (int)row["weakDim"] && k.N == (int)row["n"]);
        row["lorentz"] = HalfName(la);
        row["conjugateMultiplicity"] = inv.GetValueOrDefault(ir.Conj());
        row["selfConjugate"] = ir == ir.Conj();
        aggregateTable.Add(row);
    }

var bareFull = Remainder(smEntriesFull, gNone);
int bareFullRank = ExplicitRank(smEntriesFull, gNone);
var bareFullAn = Analyse(bareFull);
Check("task2a-bare-mass-full-content", "result", bareFull.Rem.Count == 0 && bareFullRank == bareFull.Total,
    $"full Dirac content, Standard Model group, no insertion: {bareFull.Total} left-handed multiplets, {bareFull.Bilinears} independent invariant mass bilinears, maximal rank {bareFull.Total - bareFull.Rem.Sum(x => x.N)} (explicit generic instance: exact rank {bareFullRank}), massless remainder {bareFull.Rem.Sum(x => x.N)} multiplets = the net chiral index, which is empty");
var entriesA = smEntriesFull.Where(e => e.Sector.Half == "A").ToList();
var bareA = Remainder(entriesA, gNone);
int bareARank = ExplicitRank(entriesA, gNone);
{
    var remHalf = bareA.Sm.GetValueOrDefault((1, 0)) ?? new Dictionary<Irrep, int>();
    var remRs = bareA.Sm.GetValueOrDefault((2, 1)) ?? new Dictionary<Irrep, int>();
    bool ok = SameIrreps(remHalf, netA12) && SameIrreps(remRs, netA32) && bareARank == bareA.Total - bareA.Rem.Sum(x => x.N);
    Check("task2a-index-statement-half-A-alone", "control", ok,
        $"half A alone: {bareA.Total} multiplets, {bareA.Bilinears} invariant bilinears, maximal rank {bareA.Total - bareA.Rem.Sum(x => x.N)} (explicit: {bareARank}); the unpaired remainder equals the net chiral index exactly (spin 1/2: {DimOf(remHalf)} internal states, spin 3/2: {DimOf(remRs)})");
}

// ---------------------------------------------------------------------------------------------------
// 6. Task 3: per-symmetry table
// ---------------------------------------------------------------------------------------------------
var symmetryTable = new List<Dictionary<string, object>>();
var analysed = new Dictionary<(string, string), (int Fam, int Mir, bool Exact, bool NetEmpty, int StatesHalf, int StatesRs)>();
bool allRanksAgree = true, allNetEmpty = true;
foreach (var (gid, gname) in groupNames)
    foreach (var gr in namedGradings)
    {
        var entries = entriesByGroup[gid];
        var r = Remainder(entries, gr);
        int rank = ExplicitRank(entries, gr);
        int remN = r.Rem.Sum(x => x.N);
        if (rank != r.Total - remN) allRanksAgree = false;
        var an = Analyse(r);
        if (!an.NetEmpty) allNetEmpty = false;
        analysed[(gid, gr.Name)] = an;
        bool em = gid == "su3u1em";
        var row = new Dictionary<string, object>
        {
            ["group"] = gid, ["groupName"] = gname, ["extraSymmetry"] = gr.Name, ["extraSymmetryDescription"] = gr.Description,
            ["leftHandedMultiplets"] = r.Total, ["invariantMassBilinears"] = r.Bilinears,
            ["maximalMassRankMultiplets"] = r.Total - remN, ["explicitGenericInstanceRank"] = rank,
            ["masslessMultiplets"] = remN,
            ["masslessInternalStatesSpinHalf"] = an.StatesHalf, ["masslessInternalStatesSpinThreeHalves"] = an.StatesRs,
            ["netChiralIndexOfRemainderEmpty"] = an.NetEmpty,
            ["remainderSpinHalf"] = Show(r.Sm.GetValueOrDefault((1, 0)) ?? new Dictionary<Irrep, int>()),
            ["remainderSpinThreeHalves"] = Show(r.Sm.GetValueOrDefault((2, 1)) ?? new Dictionary<Irrep, int>()),
        };
        if (!em)
        {
            row["masslessCompleteFamilySets"] = an.Fam;
            row["masslessCompleteConjugateFamilySets"] = an.Mir;
            row["remainderIsExactlyFamiliesPlusConjugateFamilies"] = an.Exact;
        }
        symmetryTable.Add(row);
    }
Check("mass-rank-formula-matches-explicit-instances", "control", allRanksAgree,
    $"for all {symmetryTable.Count} (group, extra symmetry) rows the exact rank of an explicit pseudo-random integer instance of the most general allowed mass matrix equals (multiplets - remainder) from the class formula");
Check("task3-net-index-of-massless-remainder-is-empty-in-every-row", "result", allNetEmpty,
    "in every (group, extra symmetry) row the massless remainder has N(R) = N(Rbar) for every irrep of the unbroken group: the number of massless complete families always equals the number of massless complete conjugate families");

// exhaustive scan over all Z2 gradings generated by independent signs on the ten sectors
var scanHistogram = new Dictionary<string, Dictionary<string, int>>();
var scanExactOutcomes = new Dictionary<string, SortedSet<string>>();
var scanExactCovariant = new Dictionary<string, SortedSet<string>>();
bool scanNetEmpty = true, scanFamEqualsMir = true;
int scanCount = 0;
var sectorIndex = sectors.Select((s, i) => (s.Name, i)).ToDictionary(x => x.Name, x => x.i);
foreach (var (gid, _) in groupNames)
{
    var hist = scanHistogram[gid] = new Dictionary<string, int>();
    var exactSet = scanExactOutcomes[gid] = new SortedSet<string>();
    var covSet = scanExactCovariant[gid] = new SortedSet<string>();
    for (int mask = 0; mask < 1 << sectors.Count; mask++)
    {
        int m = mask;
        var gr = new Grading("scan", "", e => (m >> sectorIndex[e.Sector.Name] & 1).ToString(), _ => 0);
        var r = Remainder(entriesByGroup[gid], gr);
        var an = Analyse(r);
        scanCount++;
        if (!an.NetEmpty) scanNetEmpty = false;
        if (gid == "su3u1em")
        {
            string ke = $"masslessStatesSpinHalf={an.StatesHalf},spinThreeHalves={an.StatesRs}";
            hist[ke] = hist.GetValueOrDefault(ke) + 1;
            continue;
        }
        if (an.Fam != an.Mir) scanFamEqualsMir = false;
        string key = $"families={an.Fam},conjugateFamilies={an.Mir},nothingElse={an.Exact}";
        hist[key] = hist.GetValueOrDefault(key) + 1;
        if (an.Exact)
        {
            exactSet.Add($"{an.Fam}+{an.Mir}");
            bool cov = true;
            for (int s = 0; s < 2; s++)
            {
                string sg = s == 0 ? "+" : "-";
                int bf = m >> sectorIndex[$"zeta{sg}.F"] & 1, bq = m >> sectorIndex[$"zeta{sg}.Q"] & 1, bz = m >> sectorIndex[$"zeta{sg}.Z"] & 1;
                if (bf != bq || bq != bz) cov = false;
            }
            if (cov) covSet.Add($"{an.Fam}+{an.Mir}");
        }
    }
}
Check("task3-exhaustive-z2-sector-grading-scan", "result", scanNetEmpty && scanFamEqualsMir,
    $"all {scanCount} = 6 groups x 2^10 sign assignments on the ten sectors (nu, gamma-trace, F, Q, Z in each half): the massless remainder always has empty net index and (complete families) = (complete conjugate families); clean outcomes 'k families + k conjugate families and nothing else' by group: " +
    string.Join("; ", scanExactOutcomes.Where(kv => kv.Key != "su3u1em").Select(kv => $"{kv.Key}: {{{string.Join(", ", kv.Value)}}} (14-dimensionally covariant gradings: {{{string.Join(", ", scanExactCovariant[kv.Key])}}})")));

// 14-dimensional level: Spin(7,7)-invariant bilinears among the six 14-dimensional irreducible pieces
var so14Rows = new List<Dictionary<string, object>>();
{
    var pieces = new List<(string Name, string Grade, string Hw, string ConjHw, int Dim)>();
    for (int s = 0; s < 2; s++)
    {
        string sg = s == 0 ? "+" : "-";
        foreach (var (k, m) in rsSo14.Decompose(S64(s)))
        {
            var hw = Parse(k);
            pieces.Add(($"nu{sg}", $"{s}{(s == 0 ? "A" : "B")}", k, Key(rsSo14.Dominant(hw.Select(x => -x).ToArray())), rsSo14.Dimension(hw)));
        }
        foreach (var (k, m) in rsSo14.Decompose(Tensor(V14, S64(s))))
        {
            var hw = Parse(k);
            int dim = rsSo14.Dimension(hw);
            pieces.Add(($"zeta{sg}.{(dim == 64 ? "gammaTrace" : "traceless832")}", $"{s}{(s == 1 ? "A" : "B")}", k, Key(rsSo14.Dominant(hw.Select(x => -x).ToArray())), dim));
        }
    }
    bool shape = pieces.Count == 6 && pieces.Count(p => p.Dim == 64) == 4 && pieces.Count(p => p.Dim == 832) == 2 && pieces.All(p => p.Hw != p.ConjHw);
    // grade string: character 0 = spinor chirality label s, character 1 = half
    foreach (var (label, pos) in new[] { ("none", -1), ("z2-spinor-chirality", 0), ("z2-half", 1) })
    {
        string G(string grade) => pos < 0 ? "" : "#" + grade[pos];
        var cnt = new Dictionary<string, int>();
        foreach (var p in pieces) { var k = p.Hw + G(p.Grade); cnt[k] = cnt.GetValueOrDefault(k) + 1; }
        int rem = 0;
        long bil = 0;
        foreach (var p in pieces.DistinctBy(p => p.Hw + G(p.Grade)))
        {
            int n = cnt[p.Hw + G(p.Grade)], nb = cnt.GetValueOrDefault(p.ConjHw + G(p.Grade));
            if (string.CompareOrdinal(p.Hw, p.ConjHw) < 0) bil += (long)n * nb;
            rem += System.Math.Max(0, n - nb);
        }
        so14Rows.Add(new Dictionary<string, object>
        {
            ["group"] = "spin77", ["groupName"] = "Spin(7,7) (complexified so(14)); pieces are the 14-dimensional irreducible fields, no Lorentz split",
            ["extraSymmetry"] = label, ["irreduciblePieces"] = pieces.Count, ["invariantBilinears"] = bil, ["unpairedPieces"] = rem
        });
    }
    bool ok = shape && (long)so14Rows[0]["invariantBilinears"] == 5 && (int)so14Rows[0]["unpairedPieces"] == 0
        && (long)so14Rows[1]["invariantBilinears"] == 2 && (int)so14Rows[1]["unpairedPieces"] == 2
        && (long)so14Rows[2]["invariantBilinears"] == 0 && (int)so14Rows[2]["unpairedPieces"] == 6;
    Check("task3-spin77-level-invariant-bilinears", "result", ok,
        "14-dimensional irreducible pieces: nu+ (64), nu- (64), gamma-trace of zeta+ (64, isomorphic to S-), gamma-trace of zeta- (64, isomorphic to S+), 832+, 832-; the dual of S+ is S- and the dual of 832+ is 832-. Spin(7,7)-invariant zeroth-order bilinears: 2x2 = 4 among the 64s plus 1 for the 832 pair = 5, pairing every piece (nothing protected). Imposing the Z2 that labels fields by the chirality of their spinor factor removes 3 of them (nu+ nu-, the two gamma-traces with each other, 832+ 832-) but keeps the two pairings of nu with the gamma-trace of the same-label zeta, leaving only the two 832s unpaired. Imposing the Z2 that separates the draft's halves removes all five and leaves all six pieces unpaired: all five invariants link half A with half B. (The first version of this check expected the spinor-chirality Z2 to remove all five; that expectation was wrong and is recorded as such in STUDY.md.)");
}

// ---------------------------------------------------------------------------------------------------
// 7. Task 2b: bosonic representation content available for insertions
// ---------------------------------------------------------------------------------------------------
var S128 = Sum(S64(0), S64(1));
var adC = Tensor(S128, S128);
{
    // exterior algebra of the 14-dimensional vector representation, built independently subset by subset
    var vecWeights = new List<int[]>();
    foreach (var (k, c) in V14) for (int i = 0; i < c; i++) vecWeights.Add(Parse(k));
    var ext = new Dictionary<string, int>();
    for (int mask = 0; mask < 1 << 14; mask++)
    {
        var w = new int[Rank];
        for (int b = 0; b < 14; b++) if ((mask >> b & 1) == 1) for (int i = 0; i < Rank; i++) w[i] += vecWeights[b][i];
        Add(ext, w, 1);
    }
    var dec14 = rsSo14.Decompose(adC);
    int singlets = dec14.GetValueOrDefault(Key(new int[Rank]));
    Check("ad-is-clifford-algebra-as-representation", "control", Same(adC, ext) && Count(adC) == 16384 && singlets == 2 && dec14.Count == 9 && dec14.Values.Sum() == 16,
        $"complexified ad = u(64,64) (x) C = S (x) S with S = S+ + S- (128): weight multiset of dimension {Count(adC)} equals the exterior algebra of the 14-dimensional vector representation exactly; so(14) decomposition has {dec14.Values.Sum()} irreducible summands ({dec14.Count} distinct: Lambda^k for k = 0..6 twice each, Lambda^7 as two halves) and exactly {singlets} invariants (Lambda^0 and Lambda^14), i.e. exactly two independent Spin(7,7)-invariant bilinear forms on S");
}
var adDec = Dec(adC);
var adScalars = InternalOf(adDec, 0, 0);
var om1 = Tensor(V14, adC);
var om1Scalars = InternalOf(Dec(om1), 0, 0);
bool VevCapable(Irrep r)
{
    if (r.P != 0 || r.Q != 0) return false;
    for (int m = -r.T; m <= r.T; m += 2) if (3 * m + r.N == 0) return true;
    return false;
}
var adScalarsSo10 = new List<Dictionary<string, object>>();
{
    var d10 = rsSo10.Decompose(adC);
    foreach (var (k, m) in d10.OrderBy(kv => rsSo10.Dimension(Parse(kv.Key))).ThenBy(kv => kv.Key))
    {
        var hw = Parse(k);
        if (hw[5] != 0 || hw[6] != 0) continue;
        adScalarsSo10.Add(new Dictionary<string, object> { ["so10Dimension"] = rsSo10.Dimension(hw), ["highestWeightDoubled"] = string.Join(",", hw.Take(5)), ["multiplicity"] = m });
    }
    var byDim = adScalarsSo10.GroupBy(r => (int)r["so10Dimension"]).ToDictionary(gr => gr.Key, gr => gr.Sum(r => (int)r["multiplicity"]));
    bool ok = byDim.Count == 6 && byDim.GetValueOrDefault(1) == 4 && byDim.GetValueOrDefault(10) == 4 && byDim.GetValueOrDefault(45) == 4
        && byDim.GetValueOrDefault(120) == 4 && byDim.GetValueOrDefault(210) == 4 && byDim.GetValueOrDefault(126) == 4 && DimOf(adScalars) == 2048;
    Check("ad-lorentz-scalars-under-spin64", "control", ok,
        "Lorentz-scalar part of complexified ad = (Lambda^0 + Lambda^4)(R^4) (x) Lambda^*(R^10), dimension 2048: so(10) irreps by dimension " +
        string.Join(", ", byDim.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key} x{kv.Value}")) + " (the 126-dimensional entry is 126 x2 + 126bar x2)");
}
int adSinglets = adScalars.GetValueOrDefault(singlet), adDoubletPlus = adScalars.GetValueOrDefault(I(0, 0, 2, 3)), adDoubletMinus = adScalars.GetValueOrDefault(I(0, 0, 2, -3));
int omSinglets = om1Scalars.GetValueOrDefault(singlet), omDoubletPlus = om1Scalars.GetValueOrDefault(I(0, 0, 2, 3)), omDoubletMinus = om1Scalars.GetValueOrDefault(I(0, 0, 2, -3));
var adVev = adScalars.Where(kv => VevCapable(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
var omVev = om1Scalars.Where(kv => VevCapable(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value);
Check("task2b-insertion-representations-available", "result", adSinglets > 0 && adDoubletPlus > 0 && adDoubletMinus > 0 && omDoubletPlus > 0,
    $"Lorentz scalars in complexified ad (dim {DimOf(adScalars)}): {adScalars.Count} distinct Standard Model irreps; singlets (1,1)_0 x{adSinglets}; colour-singlet weak doublets Y=+1/2 x{adDoubletPlus}, Y=-1/2 x{adDoubletMinus}. Lorentz scalars in Omega^1(ad) (dim {DimOf(om1Scalars)}): {om1Scalars.Count} distinct irreps; singlets x{omSinglets}; doublets Y=+1/2 x{omDoubletPlus}, Y=-1/2 x{omDoubletMinus}. Irreps able to take a colour- and charge-preserving expectation value: ad: {Show(adVev)}; Omega^1(ad): {Show(omVev)}");

// which pairs of fermion multiplets can be given a mass by an available insertion
int pairTotal = 0, pairBare = 0, pairAnyAd = 0, pairVevAd = 0, pairVevOm = 0, pairVevAdNonSinglet = 0;
var mirrorPairRows = new List<Dictionary<string, object>>();
var mirrorTypes = rep16bar.Keys.ToList();
bool mirrorSingletOnlySterile = true;
foreach (var ((a, b), pr) in productCache)
{
    pairTotal++;
    bool bare = pr.ContainsKey(singlet);
    if (bare) pairBare++;
    if (pr.Keys.Any(x => adScalars.ContainsKey(x.Conj()))) pairAnyAd++;
    var vevAd = pr.Keys.Select(x => x.Conj()).Where(x => VevCapable(x) && adScalars.ContainsKey(x)).ToList();
    var vevOm = pr.Keys.Select(x => x.Conj()).Where(x => VevCapable(x) && om1Scalars.ContainsKey(x)).ToList();
    if (vevAd.Count > 0) pairVevAd++;
    if (vevOm.Count > 0) pairVevOm++;
    if (vevAd.Any(x => x != singlet)) pairVevAdNonSinglet++;
    if (mirrorTypes.Contains(a) && mirrorTypes.Contains(b))
    {
        if (bare && !(a == singlet && b == singlet)) mirrorSingletOnlySterile = false;
        if (vevAd.Count > 0)
            mirrorPairRows.Add(new Dictionary<string, object>
            {
                ["first"] = a.InternalName, ["second"] = b.InternalName,
                ["insertionsWithNeutralColourSingletComponent"] = vevAd.Select(x => x.InternalName).OrderBy(x => x).ToList()
            });
    }
}
{
    var toyMirror = new List<Sector> { new("toy.mirror", "B", 1, 0, "nu", S64(1)) };
    int smStates = Remainder(SmEntries(toyMirror), gNone).Rem.Sum(x => x.N * x.Rep.Dim);
    int emStates = Remainder(EmEntries(SmEntries(toyMirror)), gNone).Rem.Sum(x => x.N * x.Rep.Dim);
    Check("task3-order-parameter-for-conjugate-family-masses", "result", mirrorSingletOnlySterile && smStates == 15 && emStates == 0 && mirrorPairRows.Count > 0,
        $"a conjugate family (16bar) on its own: the only pair with a Standard-Model-invariant bilinear is the singlet with itself, so {smStates} of 16 states stay massless for every choice of Standard-Model-singlet order parameters; with SU(3) x U(1)_em as the unbroken group all 16 are liftable ({emStates} remain). The insertions that do it must have a colour-singlet electrically neutral component and non-zero weak isospin; those occurring in ad for the 16bar x 16bar pairs: " +
        string.Join("; ", mirrorPairRows.Select(r => $"{r["first"]} with {r["second"]} via {string.Join(" or ", (List<string>)r["insertionsWithNeutralColourSingletComponent"])}")));
}
Check("task2b-pair-coverage-by-available-insertions", "result", true,
    $"of {pairTotal} unordered pairs of distinct-type spin-1/2 Standard Model multiplets: {pairBare} have a bare invariant; {pairAnyAd} have a group-invariant coupling to some Lorentz scalar of ad; {pairVevAd} to one that can take a colour- and charge-preserving expectation value ({pairVevAdNonSinglet} through a non-singlet one); {pairVevOm} likewise within Omega^1(ad)");

// ---------------------------------------------------------------------------------------------------
// 8. Task 4: explicit Clifford block structure (Cl(7,7), signed permutation matrices, exact)
// ---------------------------------------------------------------------------------------------------
var gens = Cl77.Generators();
var mono = Cl77.Monomials(gens);
var grade = Cl77.ParityGrading();
var ident = SignedPerm.Identity();
{
    bool ok = true;
    for (int a = 0; a < 14; a++)
        for (int b = 0; b < 14; b++)
        {
            var ab = gens[a].Mul(gens[b]);
            if (a == b) ok &= ab.Cmp(ident) == (a < 7 ? 1 : -1);
            else ok &= ab.Cmp(gens[b].Mul(gens[a])) == -1;
        }
    Check("clifford-relations-signature-7-7", "control", ok, "14 signed-permutation generators on R^128: seven square to +1, seven to -1, all anticommute");
}
var vol = mono[(1 << 14) - 1];
int volSign = 0;
{
    bool diag = true;
    for (int j = 0; j < SignedPerm.N; j++) diag &= vol.T[j] == j;
    bool matches = diag;
    if (diag)
    {
        volSign = vol.S[0] * grade[0];
        for (int j = 0; j < SignedPerm.N; j++) matches &= vol.S[j] == volSign * grade[j];
    }
    int plus = grade.Count(x => x == 1);
    Check("chirality-operator", "control", matches && plus == 64 && vol.Mul(vol).Cmp(ident) == 1,
        $"the volume element is diagonal, squares to +1 and equals {(volSign > 0 ? "+" : "-")}(parity grading): S = S+ (64) + S- (64)");
}
var formE = mono[0x7F];
var formF = mono[0x3F80];
var forms = new[] { ("C_E = product of the seven positive generators", formE), ("C_F = product of the seven negative generators", formF) };
var formRows = new List<Dictionary<string, object>>();
bool formsOk = true;
var realByDegree = new Dictionary<string, int[]>();
foreach (var (fname, c) in forms)
{
    int t = 0;
    bool uniformT = true;
    for (int a = 0; a < 14; a++)
    {
        int r = gens[a].Transpose().Mul(c).Cmp(c.Mul(gens[a]));
        if (t == 0) t = r; else if (t != r) uniformT = false;
    }
    bool invariant = true;
    for (int a = 0; a < 14; a++)
        for (int b = a + 1; b < 14; b++)
        {
            var m = mono[1 << a | 1 << b];
            invariant &= m.Transpose().Mul(c).Cmp(c.Mul(m)) == -1;
        }
    int block = c.BlockType(grade);
    int sym = c.Transpose().Cmp(c);
    // which Clifford monomials generate isometries of the form: gamma_I^T C + C gamma_I = 0  <=>  s_I = -1
    var byMod4 = new int[4];
    bool uniform = true;
    for (int i = 0; i < mono.Length; i++)
    {
        int k = BitOperations.PopCount((uint)i) % 4;
        int s = mono[i].Transpose().Mul(c).Cmp(c.Mul(mono[i]));
        if (s == 0) uniform = false;
        if (byMod4[k] == 0) byMod4[k] = s; else if (byMod4[k] != s) uniform = false;
    }
    realByDegree[fname] = byMod4;
    formsOk &= uniformT && t != 0 && invariant && block == -1 && sym != 0 && uniform;
    formRows.Add(new Dictionary<string, object>
    {
        ["form"] = fname, ["gammaTransposeSign"] = t, ["spin77Invariant"] = invariant,
        ["pairsOnlyOppositeChirality"] = block == -1, ["halfSpinorsTotallyNull"] = block == -1,
        ["symmetry"] = sym == 1 ? "symmetric" : "antisymmetric",
        ["cliffordDegreesMod4GeneratingRealIsometries"] = Enumerable.Range(0, 4).Where(k => byMod4[k] == -1).ToList(),
        ["cliffordDegreesMod4NeedingFactorI"] = Enumerable.Range(0, 4).Where(k => byMod4[k] == 1).ToList()
    });
}
Check("task4-i-invariant-form-block-structure", "result", formsOk && formE.Mul(vol).Cmp(formF) != 0,
    "both Spin(7,7)-invariant bilinear forms (C_E, and C_F = +-C_E * chirality; by the ad decomposition there are exactly two) have every non-zero entry between S+ and S-: each half-spinor space is totally null, the form is a pairing S+ x S-. " +
    string.Join(" | ", formRows.Select(r => $"{r["form"]}: gamma^T C = {((int)r["gammaTransposeSign"] > 0 ? "+" : "-")}C gamma, {r["symmetry"]}")));
{
    var f = realByDegree[forms[1].Item1];
    bool matchesDraft = f[1] == -1 && f[2] == -1 && f[0] == 1 && f[3] == 1;
    Check("draft-eq-3-27-degree-pattern", "draft", matchesDraft,
        "draft eq. 3.27 writes u(64,64) = Lambda^(4i+2) + i Lambda^(4i) + Lambda^(4i+1) + i Lambda^(4i+3). Computed for C_F (gamma^T C = -C gamma): real generators in degrees 1,2 mod 4 and i-times generators in degrees 0,3 mod 4: " + (matchesDraft ? "agrees" : "does not agree") +
        ". For C_E the real degrees are " + string.Join(",", Enumerable.Range(0, 4).Where(k => realByDegree[forms[0].Item1][k] == -1)) + " mod 4. Either way ad contains Clifford elements of every degree, odd ones included.");
}
// chirality-type symmetries versus the gauge algebra
var omega4 = mono[1 | 1 << 7 | 1 << 8 | 1 << 9];   // X^(1,3): one positive and three negative directions
bool chiralityIsNoncompactGenerator, axialPhaseInGaugeAlgebra, omega4RotationInGaugeAlgebra;
{
    int sVolE = vol.Transpose().Mul(formE).Cmp(formE.Mul(vol)), sVolF = vol.Transpose().Mul(formF).Cmp(formF.Mul(vol));
    chiralityIsNoncompactGenerator = sVolE == -1 && sVolF == -1;           // Gamma itself is in u(64,64): exp(t Gamma) rescales S+ and S- oppositely
    axialPhaseInGaugeAlgebra = sVolE == 1 || sVolF == 1;                    // i*Gamma would be in u(64,64) only if s = +1
    int sq = omega4.Mul(omega4).Cmp(ident);
    int sOmE = omega4.Transpose().Mul(formE).Cmp(formE.Mul(omega4)), sOmF = omega4.Transpose().Mul(formF).Cmp(formF.Mul(omega4));
    omega4RotationInGaugeAlgebra = sOmE == -1 || sOmF == -1;
    bool commutesInternal = true;
    for (int a = 0; a < 14; a++)
    {
        bool isX = a == 0 || a == 7 || a == 8 || a == 9;
        commutesInternal &= omega4.Mul(gens[a]).Cmp(gens[a].Mul(omega4)) == (isX ? -1 : 1);
    }
    Check("task3-chirality-symmetries-are-not-in-the-gauge-algebra", "result",
        chiralityIsNoncompactGenerator && !axialPhaseInGaugeAlgebra && !omega4RotationInGaugeAlgebra && sq == -1 && commutesInternal,
        $"the chirality operator Gamma is itself a real generator of u(64,64) for both forms (exp(t Gamma) rescales S+ by e^t and S- by e^-t: non-compact, and it preserves the S+ x S- pairing, so it forbids nothing); the compact axial phase exp(i theta Gamma) is not in U(64,64) for either form; the X^4 volume element omega4 (square {sq}, commutes with the ten normal generators) is not a real generator for either form, so the four-dimensional chiral rotation exp(theta omega4) is not in U(64,64) either. Since the Hermitian form defining U(64,64) is itself the bare nu+ nu- pairing, no subgroup of U(64,64) can forbid that pairing.");
}
// block structure of insertions, all 2^14 Clifford monomials
var termRows = new List<Dictionary<string, object>>();
bool termsUniform = true, ruleHolds = true;
int[,] t1 = new int[2, 2], t2 = new int[2, 2];   // [form, parity of degree] -> +1 same chirality paired, -1 opposite
{
    var formArr = new[] { formE, formF };
    for (int f = 0; f < 2; f++)
    {
        var cg = new SignedPerm[14];
        for (int a = 0; a < 14; a++) cg[a] = formArr[f].Mul(gens[a]);
        for (int i = 0; i < mono.Length; i++)
        {
            int par = BitOperations.PopCount((uint)i) % 2;
            int b1 = formArr[f].Mul(mono[i]).BlockType(grade);
            if (b1 == 0) termsUniform = false;
            if (t1[f, par] == 0) t1[f, par] = b1; else if (t1[f, par] != b1) termsUniform = false;
            for (int a = 0; a < 14; a++)
            {
                int b2 = cg[a].Mul(mono[i]).BlockType(grade);
                if (b2 == 0) termsUniform = false;
                if (t2[f, par] == 0) t2[f, par] = b2; else if (t2[f, par] != b2) termsUniform = false;
            }
        }
    }
    termsUniform &= t1[0, 0] == t1[1, 0] && t1[0, 1] == t1[1, 1] && t2[0, 0] == t2[1, 0] && t2[0, 1] == t2[1, 1];
    // term types: (description, uses matrix family 1 or 2, form-degree sum p+q, insertion form degree r)
    var terms = new (string Name, int Family, int FormSum, int InsertionFormDegree)[]
    {
        ("nu-nu, ad-valued 0-form insertion: nu^T C gamma_I nu", 1, 0, 0),
        ("nu-nu, ad-valued 1-form insertion Clifford-contracted: nu^T C gamma^mu gamma_I nu", 2, 0, 1),
        ("zeta-nu, ad-valued 1-form insertion: zeta_mu^T C gamma_I nu", 1, 1, 1),
        ("zeta-nu, ad-valued 0-form insertion through the gamma trace: zeta_mu^T C gamma^mu gamma_I nu", 2, 1, 0),
        ("zeta-zeta, ad-valued 0-form insertion: zeta_mu^T C gamma_I zeta^mu", 1, 2, 0),
        ("zeta-zeta, ad-valued 1-form insertion: zeta_mu^T C gamma^nu gamma_I zeta_nu", 2, 2, 1),
    };
    foreach (var (name, fam, formSum, r) in terms)
        for (int par = 0; par < 2; par++)
        {
            int same = fam == 1 ? t1[0, par] : t2[0, par];
            bool halfPreserving = (same == 1) ^ (formSum % 2 == 1);
            bool expected = r == 0 ? par == 1 : par == 0;   // rule: (insertion form degree + Clifford degree) odd  <=>  half-preserving
            if (halfPreserving != expected) ruleHolds = false;
            termRows.Add(new Dictionary<string, object>
            {
                ["term"] = name, ["cliffordDegreeParity"] = par == 0 ? "even" : "odd",
                ["spinorChiralitiesPaired"] = same == 1 ? "equal (S+ with S+, S- with S-)" : "opposite (S+ with S-)",
                ["preservesHalves"] = halfPreserving, ["role"] = halfPreserving ? "within one half (gauge/kinetic-like or intra-half mass)" : "links half A with half B (inter-half mass-like)"
            });
        }
}
Check("task4-ii-iii-insertion-block-structure", "result", termsUniform && ruleHolds && t1[0, 0] == -1 && t2[0, 0] == 1,
    "for all 16384 Clifford monomials gamma_I and both forms: the bilinear a^T C gamma_I b pairs opposite chirality when |I| is even and equal chirality when |I| is odd; with one more gamma (a vector Clifford-multiplying) the rule flips. Hence Clifford multiplication by a vector is chirality-odd as an operator (S+ -> S-) and a Dirac-type kinetic term pairs each chirality with itself. In terms of the draft's halves A = {nu+, zeta-}, B = {nu-, zeta+}: a zeroth-order bilinear with an ad-valued r-form insertion of Clifford degree m stays inside one half exactly when r + m is odd, in all six nu/zeta term types checked; with no insertion every zeroth-order invariant bilinear (nu nu, zeta zeta, nu with gamma-trace of zeta) links A with B, while the first-order terms (nu Dirac, zeta d nu, zeta Rarita-Schwinger) stay inside a half.");
{
    int evenOps = 0, oddOps = 0;
    bool opsOk = true;
    for (int i = 0; i < mono.Length; i++)
    {
        int b = mono[i].BlockType(grade);
        int par = BitOperations.PopCount((uint)i) % 2;
        if (b != (par == 0 ? 1 : -1)) opsOk = false;
        if (par == 0) evenOps++; else oddOps++;
    }
    Check("task4-decoupling-is-algebraically-coherent", "result", opsOk && evenOps == 8192 && oddOps == 8192,
        $"as operators on S, the {evenOps} even-degree monomials preserve chirality and the {oddOps} odd-degree ones exchange it. For an operator M = (Dirac part and odd-degree 0-form insertions) + (even-degree 0-form insertions) the equation M psi = 0 reads M_odd psi+ + M_even psi- = 0 and M_odd psi- + M_even psi+ = 0: the S+ and S- equations separate exactly when the even-degree part vanishes (for a 1-form insertion contracted with a gamma: when its odd-degree part vanishes). The draft's statement that the operator 'decouples effectively into two separate Dirac like operators' when the relevant sub-fields vanish is therefore algebraically coherent.");
}
// what the decoupled limit contains
var halfRow = analysed[("sm", "z2-half")];
var halfRowSo10 = analysed[("spin64", "z2-half")];
var remHalfSm = Remainder(smEntriesFull, gHalf);
{
    var remA = new Dictionary<Irrep, int>();
    var remB = new Dictionary<Irrep, int>();
    foreach (var (e, n, _) in remHalfSm.Rem.Where(x => x.Rep.LA == 1))
        foreach (var (ir, c) in e.Sm)
        {
            var d = e.Sector.Half == "A" ? remA : remB;
            d[ir] = d.GetValueOrDefault(ir) + n * c;
        }
    bool ok = SameIrreps(remA, netA12) && SameIrreps(remB, ConjAll(netA12)) && halfRow.NetEmpty && halfRow.Fam == halfRow.Mir;
    Check("task4-decoupled-limit-is-not-a-chiral-spectrum", "result", ok,
        $"with every inter-half coupling switched off (the decoupling limit) and the Standard Model group unbroken, the massless content is half A's net index ({DimOf(remA)} spin-1/2 internal states: {Show(remA)}) together with its exact conjugate from half B ({DimOf(remB)} states), plus the spin-3/2 16bar and 16. Both halves are present and both are charged under the same Spin(6,4) connection (the invariant form pairs S+ with S-, so any subgroup acting on S+ acts on S- by the conjugate-dual representation and cannot act trivially on it). The total is vector-like: separation of the equations does not remove the conjugate half from the spectrum.");
}

// ---------------------------------------------------------------------------------------------------
// 9. Predictions (statements recorded in STUDY.md before the computation)
// ---------------------------------------------------------------------------------------------------
Prediction("P1", "with no symmetry beyond Lorentz x G, for every G in the list, the massless remainder of the full Dirac content is empty",
    groupNames.All(gn => analysed[(gn.Id, "none")].StatesHalf == 0 && analysed[(gn.Id, "none")].StatesRs == 0),
    string.Join(", ", groupNames.Select(gn => $"{gn.Id}: {analysed[(gn.Id, "none")].StatesHalf}+{analysed[(gn.Id, "none")].StatesRs} states")));
Prediction("P2", "for every (G, extra symmetry) the massless remainder has empty net chiral index", allNetEmpty && scanNetEmpty,
    $"named rows: {allNetEmpty}; exhaustive Z2 scan: {scanNetEmpty}");
Prediction("P3", "with the Z2 separating the halves and the Standard Model group, the remainder is exactly phase629's net index of half A plus its conjugate",
    checks.Any(c => (string)c["checkId"] == "task4-decoupled-limit-is-not-a-chiral-spectrum" && (bool)c["passed"]), "see task4-decoupled-limit-is-not-a-chiral-spectrum");
Prediction("P4", "the multiplicity of the Standard Model singlet among the Lorentz scalars of complexified ad is 28", adSinglets == 28, $"computed {adSinglets}");
Prediction("P5", "the multiplicity of the colour-singlet weak doublet with Y = +1/2 (and of Y = -1/2) among the Lorentz scalars of complexified ad is 20",
    adDoubletPlus == 20 && adDoubletMinus == 20, $"computed {adDoubletPlus} and {adDoubletMinus}");
Prediction("P6", "in the decoupling-limit row (Standard Model group, Z2 separating halves) there are 4 complete massless family sets and 4 complete conjugate sets, with unequal member multiplicities and exotics left over",
    halfRow.Fam == 4 && halfRow.Mir == 4 && !halfRow.Exact, $"families {halfRow.Fam}, conjugate families {halfRow.Mir}, nothing else: {halfRow.Exact}");
Prediction("P7", "vanishing of the even-Clifford-degree 0-form insertions separates the S+ and S- equations, and the conjugate half remains in the spectrum",
    checks.Any(c => (string)c["checkId"] == "task4-decoupling-is-algebraically-coherent" && (bool)c["passed"]) && halfRow.Mir > 0, "see task 4 checks");
{
    var emHalf = analysed[("su3u1em", "z2-half")];
    Prediction("P8", "(stated as expected, not certain) with weak isospin broken to SU(3) x U(1)_em and the Z2 separating halves, nothing remains massless: each half is vector-like under SU(3) x U(1)_em by itself",
        emHalf.StatesHalf == 0 && emHalf.StatesRs == 0, $"remaining states: spin 1/2 {emHalf.StatesHalf}, spin 3/2 {emHalf.StatesRs}");
}

// ---------------------------------------------------------------------------------------------------
// 10. Draft statements (quoted; anchors checked against the repository mirror of the draft text)
// ---------------------------------------------------------------------------------------------------
var draftStatements = new List<Dictionary<string, object>>
{
    new() { ["location"] = "section 9.3, eq. 9.16 (text layer damaged: the glyphs for the field written here as varpi and for the operator written here as eth print as '$' and '}'; bars and stars are displaced)",
        ["quote"] = "For nu, nu-bar in Omega^0(Y, S) and zeta, zeta-bar in Omega^1(Y, S) we can begin with operators like: (zeta-bar_- zeta-bar_+ nu-bar_- nu-bar_+) rho(epsilon) . [ [ *eth.varpi_++ , *eth.(d_0 + varpi_+-) , varpi_++ , d_0 + varpi_+- ], [ *eth.(d_0 + varpi_-+) , *eth.varpi_-- , d_0 + varpi_-+ , varpi_-- ], [ -varpi-bar*_++ , -d_0* - varpi-bar*_+- , 0 , 0 ], [ -d_0* - varpi-bar*_-+ , -varpi-bar*_-- , 0 , 0 ] ] . (zeta_+ zeta_- nu_+ nu_-)^T rho(epsilon^-1)",
        ["evidenceClass"] = "quoted (reconstructed from a damaged text layer; block positions as printed)" },
    new() { ["location"] = "section 9.3 after eq. 9.16", ["quote"] = "noting that other versions of the theory exist including one with a non-trivial map in the lower right quadrant of the operator.", ["evidenceClass"] = "quoted" },
    new() { ["location"] = "section 9.3 after eq. 9.17", ["quote"] = "the various subfields of omega accomodate the functionings of the CKM matrix, the Higgs-Like soft mass fields, the Yukawa couplings, Gauge Potentials and the like.", ["evidenceClass"] = "quoted" },
    new() { ["location"] = "section 9.3, eq. 9.18", ["quote"] = "Upsilon^F = * ( d_A nu + *eth . d_A zeta  (+)  d_A zeta  (+)  nu-bar zeta + zeta-bar nu + eth . zeta-bar zeta )", ["evidenceClass"] = "quoted (reconstructed from a damaged text layer)" },
    new() { ["location"] = "section 11, after eq. 11.6", ["quote"] = "The idea being explored here is that the full operator depicted decouples effectively into two separate Dirac like operators, when there is no vacuum expectation value pulling the various sub-fields of varpi to values significantly above zero. Thus we assert that a non-chiral total theory splits at the emergent level into two separate chiral theories and that the one above the dashed line corresponds to matter in our world with the other sectors not labeled by F to the left and above the line are currently dark to us.", ["evidenceClass"] = "quoted" },
    new() { ["location"] = "section 12.9, eq. 12.12-12.17", ["quote"] = "a non-chiral Dirac operator operating on full Dirac Spinors [...] leading to a stylized massive Dirac Equation with mass m = R(y)/4 [...] in any region where the scalar curvature was zero or sufficiently close to zero [...] the differential equations would decouple as they are only linked by the scalar curvature term of order zero.", ["evidenceClass"] = "quoted" },
    new() { ["location"] = "section 12.9, eq. 12.20", ["quote"] = "S_L(TY) = (S_L(TX) (x) S_L(N)) + (S_R(TX) (x) S_R(N)) ['Luminous Light Standard Model Family Matter'];  S_R(TY) = (S_L(TX) (x) S_R(N)) + (S_R(TX) (x) S_L(N)) ['Dark Decoupled Looking Glass Matter']", ["evidenceClass"] = "quoted" },
    new() { ["location"] = "section 12.9, before eq. 12.21", ["quote"] = "the field playing the role of the fundamental mass for the generalized Dirac equations is actually part of the gauge potential.", ["evidenceClass"] = "quoted" },
    new() { ["location"] = "section 12.10, after eq. 12.22", ["quote"] = "part of the field zeta in Omega^1(Y, S_R) is an ordinary second generation spinor in Omega^0(Y, S_L) via the Dirac gamma matrix contraction while the complement R_R(TY) corresponding to the sum of the highest weights contains the imposter third generation", ["evidenceClass"] = "quoted" },
    new() { ["location"] = "section 12.11 item iii", ["quote"] = "In low gravitational regimes, the equations governing the fractional spin fields decouple leading to emergent effective chirality that disguises the non-chiral fundamental theory", ["evidenceClass"] = "quoted" },
    new() { ["location"] = "public remark attributed to the author (not in the draft)", ["quote"] = "the decoupling happens 'as a VEV decreases'", ["evidenceClass"] = "recalled (supplied in the task statement; not verified here)" },
};
{
    string[] anchors =
    {
        "depicted decouples effectively into two separate Dirac like operators",
        "at the emergent level into two separate chiral theories",
        "the differential equations would decouple as they are only linked by the scalar",
        "Dark Decoupled Looking Glass Matter",
        "playing the role of the fundamental mass for the generalized Dirac equations",
        "fields decouple leading to emergent effective chirality"
    };
    string mirror = repoRoot == null ? "" : Path.Combine(repoRoot, "docs", "Reference", "ExperimentReferences", "texts", "GU-DRAFT-2021-TEXT.txt");
    if (!File.Exists(mirror)) Check("draft-quote-anchors-present-in-mirror", "crossReference", false, "draft text mirror not found; anchors not checked");
    else
    {
        string text = string.Join(" ", File.ReadAllText(mirror).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var missing = anchors.Where(a => !text.Contains(a, StringComparison.Ordinal)).ToList();
        Check("draft-quote-anchors-present-in-mirror", "crossReference", missing.Count == 0,
            $"{anchors.Length - missing.Count}/{anchors.Length} single-line anchor phrases of the quoted passages found verbatim in the repository mirror of the draft" + (missing.Count > 0 ? "; missing: " + string.Join(" | ", missing) : ""));
    }
}
var fermionBilinearFields = new List<Dictionary<string, object>>
{
    new() { ["field"] = "varpi in Omega^1(Y, ad)", ["appearsInPrintedOperator"] = true, ["evidenceClass"] = "quoted + computed",
        ["note"] = "explicit in every block of eq. 9.16. Components of even Clifford degree (including the spin(7,7) gauge potential, degree 2) act within a half; components of odd Clifford degree link the halves. Components with the form index along the normal fibre are four-dimensional Lorentz scalars." },
    new() { ["field"] = "epsilon in the gauge group H = U(64,64)", ["appearsInPrintedOperator"] = true, ["evidenceClass"] = "quoted + computed",
        ["note"] = "enters only as the conjugation rho(epsilon) ... rho(epsilon^-1) in eq. 9.16-9.17; as an ad-valued 0-form it has both chirality-preserving (even degree) and chirality-exchanging (odd degree) parts, so the conjugation does not in general respect the split into halves." },
    new() { ["field"] = "d_0 (the covariant exterior derivative of the reference connection, i.e. metric / Levi-Civita data) and the operator eth with the Hodge star", ["appearsInPrintedOperator"] = true, ["evidenceClass"] = "quoted",
        ["note"] = "first-order part; stays within a half (computed for the Dirac, d and Rarita-Schwinger structures)." },
    new() { ["field"] = "curvature F_A and torsion T of the bosonic sector", ["appearsInPrintedOperator"] = false, ["evidenceClass"] = "quoted (absence)",
        ["note"] = "do not appear in eq. 9.16-9.18 as printed; eq. 10.5 has fermion bilinears sourcing the bosonic equation, not the reverse. By the index-parity lemma (proved in STUDY.md, machine-checked only for r = 0 and r = 1) a zeroth-order 2-form insertion behaves like a 0-form insertion: within a half for odd Clifford degree, linking the halves for even Clifford degree." },
    new() { ["field"] = "scalar curvature R(y)", ["appearsInPrintedOperator"] = false, ["evidenceClass"] = "quoted",
        ["note"] = "used as the mass term only in the stylized toy system eq. 12.12; a Spin(7,7)-singlet 0-form of Clifford degree 0, i.e. exactly the bare inter-half pairing." },
    new() { ["field"] = "second fundamental form of X in Y / normal-bundle data", ["appearsInPrintedOperator"] = false, ["evidenceClass"] = "unresolved",
        ["note"] = "not written into any fermion operator in the draft; it would be a pullback-level (Spin(1,3) x Spin(6,4)-covariant only) insertion." },
};

// ---------------------------------------------------------------------------------------------------
// 11. Verdicts and output
// ---------------------------------------------------------------------------------------------------
Check("exact-decomposition-validated", "control", decomposeValidated,
    "every Standard Model decomposition used was validated by rebuilding the weight multiset from independently generated characters; every decomposition under a full-rank group was obtained by exact highest-weight peeling with Freudenthal characters (exhausts the multiset exactly or throws)");

var rowNoneSm = analysed[("sm", "none")];
bool nothingProtected = groupNames.All(gn => analysed[(gn.Id, "none")].StatesHalf == 0 && analysed[(gn.Id, "none")].StatesRs == 0);
bool neverChiral = allNetEmpty && scanNetEmpty && scanFamEqualsMir;
bool decouplingCoherent = checks.Any(c => (string)c["checkId"] == "task4-decoupling-is-algebraically-coherent" && (bool)c["passed"]);
bool decoupledNotChiral = checks.Any(c => (string)c["checkId"] == "task4-decoupled-limit-is-not-a-chiral-spectrum" && (bool)c["passed"]);
bool orderParameterPresent = adDoubletPlus > 0 && adDoubletMinus > 0;
string terminalStatus = controlFailed
    ? "internal-control-failure"
    : nothingProtected && neverChiral && decouplingCoherent && decoupledNotChiral
        ? "audit-completed-decoupling-algebraically-coherent-but-spectrum-vector-like-no-listed-symmetry-protects-families-against-conjugate-partners-chiral-spectrum-requires-unspecified-ingredient"
        : "audit-completed-with-unexpected-classification-see-checks";

var verdicts = new Dictionary<string, object>
{
    ["item3"] = new Dictionary<string, object>
    {
        ["anySubgroupOfStructureGroupForbidsFamilyConjugateFamilyMass"] = !nothingProtected,
        ["masslessNetChiralityPossibleWithUnbrokenStandardModelGroup"] = !neverChiral,
        ["statement"] = "Computed: for each continuous group in the list (Standard Model group, its rank-5 extension by B-L, SU(3)xSU(2)xSU(2)xU(1), Spin(6)xSpin(4), Spin(6,4)) and at the Spin(7,7) level, the invariant bare mass bilinears pair every multiplet; nothing is protected, zero families stay massless. Proved (elementary): the Hermitian form that defines U(64,64) is itself a pairing of S+ with S-, i.e. the family-with-conjugate-family mass term, so no subgroup of U(64,64) can forbid it (likewise the Spin(7,7)-invariant bilinear form); computed: the compact chirality rotations that would forbid it do not lie in U(64,64). Computed: imposing extra discrete or abelian gradings by hand can keep k complete families massless for k = 0..4, but always together with exactly k complete conjugate families: no symmetry in the list, and none of the 2^10 Z2 gradings of the ten sectors, leaves a net-chiral massless spectrum. Clean outcomes (k families + k conjugate families and nothing else) occur for k = 0, 1, 2, 3 (" + string.Join("; ", scanExactOutcomes.Where(kv => kv.Key != "su3u1em").Select(kv => kv.Key + ": " + string.Join(",", kv.Value))) + "); for gradings that respect the 14-dimensional irreducible pieces only k = 0, 1, 2. Exactly three families with every exotic row lifted therefore requires a grading that splits the 14-dimensionally irreducible 832 (F kept, Z and Q lifted), and the three conjugate 16bars then stay massless as well. With weak isospin broken to SU(3) x U(1)_em nothing at all is protected, even with the halves separated: each half is vector-like under SU(3) x U(1)_em by itself.",
        ["orderParameterNeeded"] = "To remove the conjugate families without pairing them to families, the mass terms must pair conjugate-family members with each other; no Standard-Model-invariant order parameter can do this (15 of 16 states of a lone 16bar are protected). It takes an order parameter with a colour-singlet electrically neutral component and non-zero weak isospin (minimally the colour-singlet weak doublet with Y = +-1/2), i.e. the same representation that gives the families their own masses, coupled differently to the two halves.",
        ["orderParameterPresentInDraftBosonicContent"] = orderParameterPresent,
        ["orderParameterSelectionSpecifiedInDraft"] = false,
        ["evidenceClass"] = "computed (classification, representation content); proved (structure-group statement); inferred (that the needed coupling pattern is unspecified: no such term is written in the draft)"
    },
    ["item4"] = new Dictionary<string, object>
    {
        ["diracTypeOperatorIsChiralityOdd"] = true,
        ["decouplingAsInsertionsVanishIsAlgebraicallyCoherent"] = decouplingCoherent,
        ["decoupledLimitIsChiralSpectrum"] = !decoupledNotChiral,
        ["statement"] = "Computed: the invariant form pairs S+ only with S-; Clifford multiplication by a vector is chirality-odd, so the kinetic terms pair each chirality with itself and the bare (zeroth-order, no insertion) terms pair opposite chiralities; the draft's halves A = {nu+, zeta-} and B = {nu-, zeta+} are each closed under all first-order terms and are linked only by zeroth-order terms: bare ones, ad-valued 0-form insertions of even Clifford degree, and ad-valued 1-form (varpi) insertions of odd Clifford degree. When those vanish the equations for the two halves separate. That is a decoupled non-chiral theory, not a chiral one: half B is the exact conjugate of half A, it is still in the spectrum, still massless, and carries the same colour, weak isospin and hypercharge couplings. Even half A alone is not three families: its net index has unequal multiplicities (6, 5, 4, 4, 4) and exotic colour octets, sextets and weak triplets (phase629).",
        ["additionalIngredientNeeded"] = "Something that removes or lifts half B without an A-B pairing: either weak-isospin-breaking masses for the conjugate families with couplings that distinguish the halves, or a mechanism outside the fermion operator as printed (a constraint, boundary condition or localisation that keeps half B off X^4). The draft specifies neither.",
        ["evidenceClass"] = "computed (block structures, classification); inferred (reading of the damaged eq. 9.16 block labels); unresolved (whether an unprinted mechanism exists)"
    }
};

int passed = checks.Count(c => (bool)c["passed"]);
var common = new Dictionary<string, object>
{
    ["phaseId"] = PhaseId,
    ["generatedAt"] = DateTimeOffset.UtcNow.ToString("o"),
    ["terminalStatus"] = terminalStatus,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["checksPassed"] = passed,
    ["checksTotal"] = checks.Count,
    ["verdicts"] = verdicts,
    ["predictions"] = predictions,
    ["perSymmetryTable"] = symmetryTable,
    ["spin77LevelTable"] = so14Rows,
    ["exhaustiveZ2SectorGradingScan"] = new Dictionary<string, object>
    {
        ["gradingsPerGroup"] = 1 << sectors.Count, ["sectors"] = sectors.Select(s => s.Name).ToList(),
        ["histogramByGroup"] = scanHistogram.ToDictionary(kv => kv.Key, kv => (object)kv.Value.OrderBy(x => x.Key).ToDictionary(x => x.Key, x => x.Value)),
        ["cleanOutcomesByGroup"] = scanExactOutcomes.Where(kv => kv.Key != "su3u1em").ToDictionary(kv => kv.Key, kv => (object)kv.Value.ToList()),
        ["cleanOutcomesCovariantIn14DimensionsByGroup"] = scanExactCovariant.Where(kv => kv.Key != "su3u1em").ToDictionary(kv => kv.Key, kv => (object)kv.Value.ToList()),
        ["netIndexAlwaysEmpty"] = scanNetEmpty, ["familiesAlwaysEqualConjugateFamilies"] = scanFamEqualsMir
    },
    ["bosonicInsertionContent"] = new Dictionary<string, object>
    {
        ["adLorentzScalarDimension"] = DimOf(adScalars),
        ["adLorentzScalarsUnderSpin64"] = adScalarsSo10,
        ["adSinglets"] = adSinglets, ["adWeakDoubletsYPlusHalf"] = adDoubletPlus, ["adWeakDoubletsYMinusHalf"] = adDoubletMinus,
        ["omega1AdLorentzScalarDimension"] = DimOf(om1Scalars),
        ["omega1AdSinglets"] = omSinglets, ["omega1AdWeakDoubletsYPlusHalf"] = omDoubletPlus, ["omega1AdWeakDoubletsYMinusHalf"] = omDoubletMinus,
        ["adIrrepsWithNeutralColourSingletComponent"] = Rows(adVev),
        ["omega1AdIrrepsWithNeutralColourSingletComponent"] = Rows(omVev),
        ["pairCoverage"] = new Dictionary<string, object>
        {
            ["unorderedPairsOfSpinHalfTypes"] = pairTotal, ["withBareInvariant"] = pairBare, ["withSomeAdScalarInsertion"] = pairAnyAd,
            ["withVevCapableAdScalarInsertion"] = pairVevAd, ["withVevCapableNonSingletAdScalarInsertion"] = pairVevAdNonSinglet, ["withVevCapableOmega1AdScalarInsertion"] = pairVevOm
        },
        ["conjugateFamilyInternalPairs"] = mirrorPairRows
    },
    ["cliffordBlockStructure"] = new Dictionary<string, object>
    {
        ["invariantForms"] = formRows,
        ["chiralityOperatorIsNonCompactGeneratorOfGaugeAlgebra"] = chiralityIsNoncompactGenerator,
        ["compactAxialPhaseInGaugeAlgebra"] = axialPhaseInGaugeAlgebra,
        ["fourDimensionalChiralRotationInGaugeAlgebra"] = omega4RotationInGaugeAlgebra,
        ["termTable"] = termRows,
        ["rule"] = "a zeroth-order bilinear with an ad-valued r-form insertion of Clifford degree m stays inside one of the halves A = {nu+, zeta-}, B = {nu-, zeta+} exactly when r + m is odd; first-order terms without insertion stay inside a half; zeroth-order terms without insertion link the halves (general lemma: a covariantly contracted term with d derivatives stays inside a half exactly when m + r + d is odd)"
    },
    ["draftStatements"] = draftStatements,
    ["fieldsAvailableForFermionBilinears"] = fermionBilinearFields,
    ["conventions"] = new Dictionary<string, object>
    {
        ["weights"] = "phase629: so(14,C) weights in doubled units H1..H7; H1..H5 internal so(10), H6,H7 Lorentz so(4); n = 6Y; 16 = even minus-parity",
        ["counting"] = "one left-handed multiplet per conjugate pair of a real Spin(7,7) carrier; a complex (Dirac) field doubles every multiplicity uniformly and adds a fermion-number U(1) that lies in U(64,64) and forbids only same-number (Majorana-type) pairings",
        ["halves"] = "A = {nu+, zeta-} (draft: above the dashed line), B = {nu-, zeta+}",
        ["spinThreeHalves"] = "the Lorentz irreducible (1,1/2) pieces are paired among themselves like spin-1/2 fields; no statement about consistent massive spin-3/2 dynamics is made",
        ["familySet"] = "(3,2)_1, (3bar,1)_-4, (3bar,1)_2, (1,2)_-3, (1,1)_6 with n = 6Y; the singlet (1,1)_0 is optional"
    }
};
var full = new Dictionary<string, object>(common)
{
    ["checks"] = checks,
    ["fermionMultipletsBySector"] = multipletTable,
    ["fermionMultipletsAggregated"] = aggregateTable,
};
var summary = new Dictionary<string, object>(common) { ["checks"] = checks };
summary.Remove("draftStatements");
var cliffordSummary = new Dictionary<string, object>((Dictionary<string, object>)common["cliffordBlockStructure"]);
cliffordSummary.Remove("termTable");
summary["cliffordBlockStructure"] = cliffordSummary;

string outDir = repoRoot == null
    ? Path.Combine(Directory.GetCurrentDirectory(), "output")
    : Path.Combine(repoRoot, "studies", "phase635_effective_chirality_coupling_classification_audit_001", "output");
Directory.CreateDirectory(outDir);
var opts = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "effective_chirality_coupling_classification_audit.json"), JsonSerializer.Serialize(full, opts));
File.WriteAllText(Path.Combine(outDir, "effective_chirality_coupling_classification_audit_summary.json"), JsonSerializer.Serialize(summary, opts));

foreach (var c in checks.Where(c => !(bool)c["passed"])) Console.WriteLine($"NOT PASSED [{c["kind"]}] {c["checkId"]}: {c["detail"]}");
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
Console.WriteLine("promotedPhysicalMassClaimCount: 0");
return controlFailed ? 2 : 0;

// ---------------------------------------------------------------------------------------------------
public sealed record Sector(string Name, string Half, int SChir, int FormDeg, string Kind, Dictionary<string, int> W);
public sealed record Entry(Sector Sector, int LA, int LB, string Cls, string ConjCls, int Reality, int Dim,
    Dictionary<Irrep, int> Sm, int Mult, string Label);
public sealed record Grading(string Name, string Description, Func<Entry, string> Z2, Func<Entry, int> U1);
public sealed record RemainderResult(long Bilinears, int Total, List<(Entry Rep, int N, string Key)> Rem, Dictionary<(int, int), Dictionary<Irrep, int>> Sm);
