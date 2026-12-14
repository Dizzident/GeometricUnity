// Phase677 - the author's own stated requirements on the contraction operator (2013 lecture) and his chirality
// assignment (2025 lecture), imposed exactly on the 16-dimensional operator span of phase632 and on the draft's two
// printed fermionic equations. OUR analysis of statements in three texts by the same author. Exact arithmetic in every
// verdict (Gaussian rationals, integer ranks, exact polynomial identities). No measured value, no unit, no comparison
// with observation; nothing here is a statement about nature.
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P665;
using P666;
using P677;

var rep = new Report(); var tables = new Dictionary<string, object>(); var PO = Report.PO;
string? studyDir = AppContext.BaseDirectory;
while (studyDir != null && !File.Exists(Path.Combine(studyDir, "Phase677LectureDesiderataOperatorAndChiralityAudit.csproj"))) studyDir = Path.GetDirectoryName(studyDir.TrimEnd(Path.DirectorySeparatorChar));
if (studyDir == null) throw new InvalidOperationException("study directory not found from " + AppContext.BaseDirectory);
string repoRoot = Path.GetFullPath(Path.Combine(studyDir, "..", ".."));
Console.WriteLine("phase677: lecture desiderata, operator span and chirality audit; exact arithmetic; at most 4 worker threads");
int mutate = int.TryParse(Environment.GetEnvironmentVariable("P677_MUTATE"), out var mv) ? mv : 0; Mut.Level = mutate; bool full = mutate == 0;      // diagnostics only: negative controls
string B(bool b) => b ? "yes" : "NO";
string Vec(IEnumerable<Gq> v) => "(" + string.Join(", ", v) + ")";

var ca = new Ca(7, 7); int n = ca.N; var sp = new Spinor(ca); var fam = new Family(ca);
var elem = fam.Elem; var named = fam.Named;
Func<long, bool> rightPart = key => Tv.Un(key).K != 0;
Dictionary<long, Gq> LeftPart(Dictionary<long, Gq> v) => v.Where(kv => Tv.Un(kv.Key).K == 0).ToDictionary(kv => kv.Key, kv => kv.Value);
Dictionary<long, Gq> Scale(Dictionary<long, Gq> v, Gq c) => Tv.Comb((c, v));

// =====================================================================================================================
// A. the span
// =====================================================================================================================
{
    bool om2 = ca.Sgn(ca.Full, ca.Full) == 1, omAnti = Enumerable.Range(0, n).All(a => ca.Sgn(ca.Full, 1 << a) == -ca.Sgn(1 << a, ca.Full));
    // gamma relations on the module
    long relBad = 0;
    for (int a = 0; a < n; a++) for (int b = a; b < n; b++) for (int s = 0; s < sp.Dim; s++)
    {
        var (s1, g1) = sp.Gen(b, s); var (s2, g2) = sp.Gen(a, s1);      // g_a g_b |s>
        var (t1, h1) = sp.Gen(a, s); var (t2, h2) = sp.Gen(b, t1);      // g_b g_a |s>
        if (s2 != t2) { relBad++; continue; }
        int sum = g1 * g2 + h1 * h2;
        if (sum != (a == b ? 2 * ca.Eta(a) : 0)) relBad++;
    }
    // the blade action is a homomorphism for the abstract sign rule (sample) and has trace zero off the identity (all blades)
    var rnd = new Lcg(677001); long homBad = 0; int homPairs = 20000;
    for (int t = 0; t < homPairs; t++)
    {
        int bi = rnd.Next(1 << n), bj = rnd.Next(1 << n); int sg = ca.Sgn(bi, bj);
        for (int s = 0; s < sp.Dim; s++)
        {
            int mid = s ^ sp.Flip(bj);
            if ((mid ^ sp.Flip(bi)) != (s ^ sp.Flip(bi ^ bj)) || sp.Sign(bi, mid) * sp.Sign(bj, s) != sg * sp.Sign(bi ^ bj, s)) homBad++;
        }
    }
    long traceBad = 0; int diagBlades = 0;
    for (int bl = 1; bl < (1 << n); bl++) { if (sp.Flip(bl) != 0) continue; diagBlades++; int tr = 0; for (int s = 0; s < sp.Dim; s++) tr += sp.Sign(bl, s); if (tr != 0) traceBad++; }
    int plus = Enumerable.Range(0, sp.Dim).Count(s => sp.Chi(s) == 1);
    rep.Check("A1-algebra-and-module-conventions-and-faithfulness", om2 && omAnti && relBad == 0 && homBad == 0 && traceBad == 0 && sp.Flip(ca.Full) == 0 && plus == 64,
        $"[exact] signature (7,7), g_a g_b + g_b g_a = 2 eta_ab on the 128-dimensional real module (signed permutations): violations {relBad}; Om = g_0...g_13 squares to +1: {B(om2)}, anticommutes with every generator: {B(omAnti)}, is diagonal with 64 + 64 eigenvalues: {B(sp.Flip(ca.Full) == 0 && plus == 64)}. The blade action follows the abstract sign rule e_I e_J = +-e_(I xor J) on {homPairs} pseudo-random pairs and all 128 states: violations {homBad}. Every non-identity blade has trace zero (only the {diagBlades} diagonal ones need a computation): violations {traceBad}; with the product rule this gives tr(e_I^-1 e_J) = 0 for I != J, so the 16384 blades act as linearly independent matrices: the module is FAITHFUL and the algebra is the full 128 x 128 matrix algebra. Consequence used throughout: two-sided multiplications X -> e_I X e_K are linearly independent, so an operator given by a coefficient table on (j,a,b,I,K) is zero exactly when the table is empty, and O(F) psi = O'(F) psi for all F, psi forces O = O'.");
}
Dictionary<long, Gq>[] raw; string[] rawNames;
{
    var cv = Family.ConvertRaw(ca); raw = cv.Raw; rawNames = cv.Names;
    bool allReal = raw.All(v => Tv.Same(Tv.Conj(v), v));
    rep.Check("A2-linked-phase632-tables-equal-two-sided-multiplications-on-every-input", cv.Mismatch == 0 && cv.Inputs == 20L * 91 * 14 * 16384 && cv.RealFlag && allReal && raw.All(v => v.Count > 0),
        $"[exact, exhaustive] the 20 raw operators of the linked phase632 tables (read-only; true value = table value / 2 on the real basis f_J) were converted to coefficient tensors: for each (operator, pair, component) the bracket template C(X,Y) = XY - YX, A(X,Y) = i(XY + YX) with one scalar calibrated at one input, then compared on ALL {cv.Inputs} (operator, pair, component, basis element) inputs: mismatches {cv.Mismatch}. {cv.Scalars} scalars, values {{{string.Join(", ", cv.ScalarValues)}}}. phase632's own real-form flag: {B(cv.RealFlag)}; all 20 fixed by the real structure in the coefficient picture (independent code): {B(allReal)}. Entries per operator: {raw.Min(v => v.Count)}..{raw.Max(v => v.Count)}.");
}
List<Dictionary<long, Gq>> rawIndep = new(); List<int> rawIndepIdx = new();
{
    var (rkE, _) = Tv.Reduce(elem); var (rkR, relR) = Tv.Reduce(raw);
    int rkBoth = Tv.Rank(elem.Concat(raw).ToList());
    var ids = relR.Select(t => string.Join(" + ", t.OrderBy(kv => kv.Key).Select(kv => $"({kv.Value}) {rawNames[kv.Key]}"))).ToList();
    tables["rawIdentities"] = ids; tables["elementaryNames"] = fam.ENames; tables["rawNames"] = rawNames;
    for (int k = 0; k < raw.Length; k++) { rawIndep.Add(raw[k]); if (Tv.Rank(rawIndep) == rawIndep.Count) rawIndepIdx.Add(k); else rawIndep.RemoveAt(rawIndep.Count - 1); }
    rep.Check("A3-raw-operators-have-rank-16-and-span-the-16-two-sided-multiplications", rkE == 16 && rkR == 16 && relR.Count == 4 && rkBoth == 16,
        $"[exact, Q(i), full coefficient tensors] the 16 two-sided multiplications g^a F_aj, F_aj g^a (x 1, Om); P g_j g^ab F_ab; P g_j F_ab Q g^ab; Q g^ab F_ab P g_j; F_ab g^ab g_j P are independent (rank {rkE}); the 20 raw operators have complex rank {rkR} with {relR.Count} linear identities; rank of both sets together {rkBoth}: the spans are EQUAL. Identities: {string.Join(" || ", ids)}.");
}
List<Dictionary<long, Gq>> gperpSol;
{
    var gimg = elem.Select(v => Tv.Gperp(ca, v)).ToList(); var (rkg, relg) = Tv.Reduce(gimg);
    gperpSol = relg.Select(t => Tv.Comb(t.Select(kv => (kv.Value, elem[kv.Key])).ToArray())).ToList();
    int rkNamed = Tv.Rank(named), rkJoint = Tv.Rank(gperpSol.Concat(named).ToList());
    bool namedPerp = named.All(v => Tv.Gperp(ca, v).Count == 0); int rawPerp = raw.Count(v => Tv.Gperp(ca, v).Count == 0);
    rep.Check("A4-gauge-perpendicular-part-of-the-span-is-L-R-and-their-volume-partners", rkg == 12 && relg.Count == 4 && rkNamed == 4 && rkJoint == 4 && namedPerp && rawPerp == 0,
        $"[exact] gauge-perpendicularity p^j O(p ^ alpha)_j = 0 for all p, alpha, i.e. eta^jj T_j^ab + eta^aa T_a^jb = 0: on the 16-dimensional span the condition has rank {rkg}, solution space of dimension {relg.Count}; L, R, L', R' (left / right multiplication by the degree-three element g_j^ab, primes with Om) are independent ({rkNamed}), each satisfies the condition ({B(namedPerp)}), and together with the solution space they span {rkJoint} dimensions: the gauge-perpendicular part IS span{{L, R, L', R'}}. Of the 20 raw operators (each of the printed two-term shape) {rawPerp} are gauge-perpendicular.");
}
{
    bool inSpan = new[] { fam.L, fam.R, fam.Lp, fam.Rp, fam.E3A, fam.E3C, fam.OE3A, fam.OE3C }.All(v => Tv.Rank(elem.Append(v).ToList()) == 16);
    bool real4 = new[] { fam.E3A, fam.E3C, fam.OE3A, fam.OE3C }.All(v => Tv.Same(Tv.Conj(v), v));
    bool notReal = named.All(v => !Tv.Same(Tv.Conj(v), v));
    bool cLR = Tv.Same(Tv.Conj(fam.L), fam.R), cLRp = Tv.Same(Tv.Conj(fam.Lp), fam.Rp);
    bool lSplit = Tv.Same(fam.L, Tv.Comb((1, elem[2]), (1, elem[0])));       // L = LL[1] + c_left[1]
    // phase632 STUDY: E3A = first[G,C] - second[G,C;Gamma2,C] + second[G,A;Gamma2,A]; phase668 P2-10: E3A = first[G,C] - second[OmG,C;iOmGamma2,A] - second[OmG,A;iOmGamma2,C]
    int S2(int i, int x2, int k, int x3) => Phase632.Ops.OpSecond(i, x2, k, x3);
    bool form632 = Tv.Same(fam.E3A, Tv.Comb((1, raw[0]), (-1, raw[S2(0, 0, 0, 0)]), (1, raw[S2(0, 1, 0, 1)])));
    bool form668 = Tv.Same(fam.E3A, Tv.Comb((1, raw[0]), (-1, raw[S2(1, 0, 1, 1)]), (-1, raw[S2(1, 1, 1, 0)])));
    bool form668c = Tv.Same(fam.E3C, Tv.Comb((-1, raw[1]), (-1, raw[S2(1, 0, 1, 0)]), (1, raw[S2(1, 1, 1, 1)])));
    var expr = new Dictionary<string, string>();
    foreach (var (nm, v) in new[] { ("E3A", fam.E3A), ("E3C", fam.E3C), ("OmE3A", fam.OE3A), ("OmE3C", fam.OE3C) })
    {
        var c = Tv.Express(v, rawIndep);
        expr[nm] = c == null ? "not in the span" : string.Join(" + ", Enumerable.Range(0, c.Length).Where(i => !c[i].IsZero).Select(i => $"({c[i]}) {rawNames[rawIndepIdx[i]]}"));
    }
    tables["namedMembersInRawOperators"] = expr;
    rep.Check("A5-named-members-E3A-E3C-on-the-unitary-type-real-form", inSpan && real4 && notReal && cLR && cLRp && lSplit && form632 && form668 && form668c,
        $"[exact] L, R, L', R', E3A = -(L+R), E3C = i(L-R), OmE3A = -(L'+R'), OmE3C = i(L'-R') lie in the span: {B(inSpan)}. Real structure of the unitary-type real form: conj(L) = R: {B(cLR)}, conj(L') = R': {B(cLRp)}; L, R, L', R' are not real ({B(notReal)}); E3A, E3C, OmE3A, OmE3C are real ({B(real4)}) (as in phase668). L = (g_j g^ab F_ab) + (g^a F_aj): {B(lSplit)}. In the linked operators: E3A = first[G,C] - second[G,C;Gamma2,C] + second[G,A;Gamma2,A] exactly (the formula of the phase632 STUDY): {B(form632)}; the phase668 forms of E3A and E3C (which differ from it by the four identities): {B(form668)}, {B(form668c)}. One expression each on the first independent raw operators: {string.Join(" || ", expr.Select(kv => kv.Key + " = " + kv.Value))}.");
}
var ops20 = elem.Concat(named).ToArray(); var ops20Names = fam.ENames.Concat(Family.NamedNames).ToArray();
{
    var gens = new List<(int, int)>(); for (int c = 0; c < n; c++) for (int d = c + 1; d < n; d++) gens.Add((c, d));
    long bad = 0;
    Parallel.For(0, gens.Count, PO, g => { long lb = 0; foreach (var v in ops20) if (Tv.EquivDefect(ca, v, gens[g].Item1, gens[g].Item2).Count != 0) lb++; Interlocked.Add(ref bad, lb); });
    int control = ops20.Count(v => Tv.EquivDefect(ca, v, 0, 1, -1).Count != 0) + ops20.Count(v => Tv.EquivDefect(ca, v, 2, 9, -1).Count != 0);
    rep.Check("A6-equivariance-under-all-91-generators", bad == 0 && control > 0,
        $"[exact, all generators] for each of the 91 generators g_c g_d of so(7,7) (commutator on the algebra, rotation on every form index, normalised so that the tensor g_j is invariant) and each of the 16 two-sided multiplications and L, R, L', R': O(delta F) - delta(O(F)) has an empty coefficient table: failures {bad} of {gens.Count * ops20.Length}. Negative control (rotation of the form index reversed, generators (0,1) and (2,9)): {control} of {2 * ops20.Length} operators fail, as they must. Hence every member of the span is equivariant under the identity component of the group (the exploration tested 3 generators on one random input).");
}
int antiDim, symDim;
{
    var (_, relA) = Tv.Reduce(elem.Select(v => Tv.TransposePlus(ca, v, +1)).ToList());      // T^T = -T
    var (_, relS) = Tv.Reduce(elem.Select(v => Tv.TransposePlus(ca, v, -1)).ToList());      // T^T = +T
    antiDim = relA.Count; symDim = relS.Count;
    var solA = relA.Select(t => Tv.Comb(t.Select(kv => (kv.Value, elem[kv.Key])).ToArray())).ToList();
    var solS = relS.Select(t => Tv.Comb(t.Select(kv => (kv.Value, elem[kv.Key])).ToArray())).ToList();
    bool aIs = Tv.Rank(solA.Concat(new[] { fam.E3A, fam.OE3A }).ToList()) == 2 && Tv.Rank(new[] { fam.E3A, fam.OE3A }) == 2;
    bool sIs = Tv.Rank(solS.Concat(new[] { fam.E3C, fam.OE3C }).ToList()) == 2 && Tv.Rank(new[] { fam.E3C, fam.OE3C }) == 2;
    bool ltr = Tv.Same(Tv.TransposePlus(ca, fam.L, 0), Tv.Full(Scale(fam.R, -1))) && Tv.Same(Tv.TransposePlus(ca, fam.Lp, 0), Tv.Full(Scale(fam.Rp, -1)));
    rep.Check("A7-formally-self-adjoint-locus-of-the-span-recomputed", antiDim == 2 && symDim == 2 && aIs && sIs && ltr,
        $"[exact, whole span, all covectors at once] pairing B(s,t) = sum_j eta^jj (scalar part of s_j t_j); transpose of the symbol on coefficient tensors: (T^T)_j^ab(I,K) = eta_j eta_b T_b^aj(K,I). L^T = -R and L'^T = -R': {B(ltr)}. Members of the 16-dimensional span with antisymmetric symbol (formally self-adjoint first-order operator t -> O(d t)): dimension {antiDim}, equal to span{{E3A, OmE3A}}: {B(aIs)}; with symmetric symbol: dimension {symDim}, equal to span{{E3C, OmE3C}}: {B(sIs)}. phase668 (check P2-10) found the same two families from a column sample plus verified members; here the condition is solved on the complete coefficient tensors.");
}

// =====================================================================================================================
// B. action on spinor-valued forms
// =====================================================================================================================
List<Dictionary<long, Gq>> leftSol;
{
    var (_, rell) = Tv.Reduce(elem, rightPart);
    leftSol = rell.Select(t => Tv.Comb(t.Select(kv => (kv.Value, elem[kv.Key])).ToArray())).ToList();
    var leftNames = rell.Select(t => string.Join(" + ", t.Select(kv => $"({kv.Value}) {fam.ENames[kv.Key]}"))).ToList();
    int lgDim = leftSol.Count + 4 - Tv.Rank(leftSol.Concat(named).ToList());
    bool hasL = Tv.Rank(leftSol.Append(fam.L).ToList()) == leftSol.Count, hasLp = Tv.Rank(leftSol.Append(fam.Lp).ToList()) == leftSol.Count;
    var (_, relr) = Tv.Reduce(elem, key => Tv.Un(key).I != 0);
    int realAll = Tv.Rank(raw.Select(v => Tv.Realify(v)).ToList()), realCut = Tv.Rank(raw.Select(v => Tv.Realify(v, rightPart)).ToList());
    bool parts = Tv.Same(LeftPart(fam.E3A), Scale(fam.L, -1)) && Tv.Same(LeftPart(fam.E3C), Scale(fam.L, Gq.I)) && Tv.Same(LeftPart(fam.OE3A), Scale(fam.Lp, -1)) && Tv.Same(LeftPart(fam.OE3C), Scale(fam.Lp, Gq.I));
    rep.Check("B1-only-left-multiplication-acts-on-spinors-left-only-members-complex-4-real-0", leftSol.Count == 4 && lgDim == 2 && hasL && hasLp && relr.Count == 4 && realAll == 16 && realCut == 16 && parts,
        $"[proved + exact] a spinor-valued form is a column: U F W acts on it only when W = 1. Left-only subspace of the complex span: dimension {leftSol.Count} ({string.Join("; ", leftNames)}); right-only: {relr.Count}; left-only and gauge-perpendicular: dimension {lgDim}, containing L ({B(hasL)}) and L' ({B(hasLp)}). REAL span: real rank of the 20 raw operators {realAll}; after deleting every left-only coefficient still {realCut}: the real span contains NO non-zero left-only operator. The left-multiplication parts: E3A -> -L, E3C -> i L, OmE3A -> -L', OmE3C -> i L': {B(parts)}. So 'E3A on a spinor' and 'E3C on a spinor', READ as 'keep the left-multiplication part', are the same map g_j^ab chi_ab up to the factors -1 and i; the commutator / anticommutator distinction does not exist on spinors. (That reading is ours; no member of the real span acts on spinors as it stands.)");
}
{
    long h(int m, int dx, int a, int dy, int b) => Characters.Hom(m, dx, a, dy, b);
    bool controls = true; var ctl = new List<string>();
    foreach (int m in new[] { 2, 3, 4, 7 })
    {
        long s00 = h(m, 0, 0, 0, 0), s01 = h(m, 0, 0, 0, 1), v01 = h(m, 1, 0, 0, 1), v00 = h(m, 1, 0, 0, 0);
        if (s00 != 1 || s01 != 0 || v01 != 1 || v00 != 0) controls = false;
        ctl.Add($"n = {2 * m}: Hom(S+,S+) = {s00}, Hom(S+,S-) = {s01}, Hom(V(x)S+,S-) = {v01}, Hom(V(x)S+,S+) = {v00}");
    }
    var counts = new Dictionary<int, long[]>();
    foreach (int m in new[] { 2, 3, 4, 5, 6, 7 }) counts[m] = [h(m, 2, 0, 1, 0), h(m, 2, 0, 1, 1), h(m, 2, 1, 1, 0), h(m, 2, 1, 1, 1)];
    var ca4 = new Ca(2, 2); var brute = HomBrute.Run(ca4, new Spinor(ca4));
    var c7 = counts[7]; var c2 = counts[2];
    bool leftOdd = leftSol.All(v => v.Keys.All(key => (Ca.Deg(Tv.Un(key).I) & 1) == 1));
    long flipBad = 0; for (int bl = 0; bl < (1 << n); bl++) { if ((Ca.Deg(bl) & 1) == 0) continue; for (int s = 0; s < sp.Dim; s++) if (sp.Chi(s ^ sp.Flip(bl)) != -sp.Chi(s)) flipBad++; }
    tables["intertwinerCountsByCharacters"] = counts.ToDictionary(kv => $"n={2 * kv.Key}", kv => (object)new Dictionary<string, long> { ["S+ to S+"] = kv.Value[0], ["S+ to S-"] = kv.Value[1], ["S- to S+"] = kv.Value[2], ["S- to S-"] = kv.Value[3] });
    rep.Check("B2-intertwiners-from-spinor-two-forms-to-spinor-one-forms-dimension-4-all-chirality-flipping", controls && c7.SequenceEqual(new long[] { 0, 2, 2, 0 }) && c2.Sum() == 4 && brute.Total == 4 && brute.Preserving == 0 && brute.Flipping == 4 && leftOdd && flipBad == 0 && leftSol.Count == 4,
        $"[exact by characters at n = 14; uses Weyl's character formula, a classical result, not re-proved] dim Hom(Lam^2 (x) S_a, Lam^1 (x) S_b) = sum over the Weyl group of D_7 (322560 elements) of sgn(w) x multiplicity of the weight rho - w rho: S+ -> S+: {c7[0]}, S+ -> S-: {c7[1]}, S- -> S+: {c7[2]}, S- -> S-: {c7[3]}; total {c7.Sum()} for the full (non-chiral) spinor, ALL chirality-flipping. The same routine at n = 4, 6, 8, 10, 12: {string.Join("; ", counts.Where(kv => kv.Key != 7).Select(kv => $"n = {2 * kv.Key}: ({string.Join(",", kv.Value)})"))}. Controls of the routine: {string.Join(" | ", ctl)}: {B(controls)}. Brute force at n = 4 (signature (2,2), {brute.Unknowns} unknowns, exact integer rank, all 6 generators): total {brute.Total}, chirality-preserving {brute.Preserving}, chirality-flipping {brute.Flipping}. The four left-only members of B1 are independent equivariant maps (A6) with odd left factors ({B(leftOdd)}); every odd blade maps each chirality eigenstate to the opposite chirality (all 8192 odd blades x 128 states, violations {flipBad}); so they are ALL the intertwiners at n = 14. The exploration computed n = 4 and inferred n = 14; here n = 14 is computed.");
}

// =====================================================================================================================
// C. the nilpotency principle in three readings
// =====================================================================================================================
{
    // independence of (F, psi) -> L(F) psi, R(F) psi, L'(F) psi, R'(F) psi on explicit inputs: F = e_2 on the pair (0,1), psi two basis states of opposite chirality
    int k0 = 1 << 2; int sPlus = Enumerable.Range(0, sp.Dim).First(s => sp.Chi(s) == 1), sMinus = Enumerable.Range(0, sp.Dim).First(s => sp.Chi(s) == -1);
    var vecs = new List<Dictionary<long, Gq>>();
    foreach (var op in named)
    {
        var v = new Dictionary<long, Gq>();
        foreach (var kv in op)
        {
            var (j, a, b, i, k) = Tv.Un(kv.Key); if (a != 0 || b != 1) continue;
            foreach (var (q, s) in new[] { (0, sPlus), (1, sMinus) })
            {
                int s1 = s ^ sp.Flip(k), s2 = s1 ^ sp.Flip(k0), s3 = s2 ^ sp.Flip(i);
                Tv.Add(v, ((long)(q * 16 + j) << 14) | (uint)s3, kv.Value * (sp.Sign(k, s) * sp.Sign(k0, s1) * sp.Sign(i, s2)));
            }
        }
        vecs.Add(v);
    }
    int rk4 = Tv.Rank(vecs);
    rep.Check("C1-reading-A-plain-two-step-second-order-part-selects-nothing-strict-condition-has-no-real-solution", rk4 == 4 && leftSol.Count == 4,
        $"[proved + exact] Reading C-A: Om^0(S) --d_A--> Om^1(S) --O_S o d_A--> Om^(d-1)(S). (i) Second-order part of delta_2 delta_1: O_S(p ^ p psi) = 0 for EVERY algebraic O_S because the coefficient tensor is antisymmetric in (a,b) [proved; nothing to compute]: it selects nothing. (ii) Zeroth-order part: delta_2 delta_1 psi = O_S(F psi) = (left part of O)(F) psi [associativity]. Strict condition 'delta_2 delta_1 psi = O(F) psi for all algebra-valued F and all psi, with O in the span': by faithfulness (A1) this forces O to be left-only. Solutions: the 4-dimensional left-only space of B1; with gauge-perpendicularity span_C{{L, L'}}; in the REAL span: none (B1). Supporting exact check: the four bilinear maps (F, psi) -> L(F)psi, R(F)psi, L'(F)psi, R'(F)psi are independent already on F = e_2 theta^0 theta^1 and two basis spinors of opposite chirality: rank {rk4}. (L = -(1/2)(E3A + i E3C) is a complex mixture; phase668 recorded 'L alone' as the member whose symbol kernel is exactly gauge.)");
}
{
    var wFam = leftSol.Concat(new[] { fam.R, fam.Rp }).ToList(); int wDim = Tv.Rank(wFam);
    var rawReal = raw.Select(v => Tv.Realify(v)).ToList();
    int RealMeet(IEnumerable<Dictionary<long, Gq>> gens)
    {
        var all = new List<Dictionary<long, Gq>>(rawReal);
        foreach (var g in gens) { all.Add(Tv.Realify(g)); all.Add(Tv.Realify(Scale(g, Gq.I))); }
        return Tv.Reduce(all).Rels.Count - (raw.Length - 16);
    }
    int meetW = RealMeet(wFam);
    var tied = new Dictionary<string, int>();
    foreach (var (nm, s) in new[] { ("s = +1", new Gq(1, 0)), ("s = -1", new Gq(-1, 0)), ("s = 0", Gq.Zero), ("s = 2", new Gq(2, 0)), ("s = 1/3", new Gq(1, 0, 3)) })
        tied[nm] = RealMeet(new[] { Tv.Comb((1, fam.L), (s, fam.R)), Tv.Comb((1, fam.Lp), (s, fam.Rp)) });
    tables["tiedOperatorRealSolutionsBySign"] = tied;
    bool ok = wDim == 6 && meetW == 4 && tied["s = +1"] == 2 && tied["s = -1"] == 2 && tied["s = 0"] == 0 && tied["s = 2"] == 0 && tied["s = 1/3"] == 0;
    rep.Check("C2-reading-B-identity-leg-holds-by-construction-and-converts-the-choice-into-a-sign", ok,
        $"[symbolic derivation + exact] Reading C-B (identity leg; draft 10.3, 10.7-10.9 transferred to spinors): delta_1 psi = (d_A psi, c' psi), delta_2(zeta, nu) = O_S(d_A zeta) + k1 *zeta + s F_A ^ O_0(nu) + k2 * d_B nu, A - B = T, s = +-1. Then delta_2 delta_1 psi = O_S(F psi) + s c' F ^ O_0(psi) + (k1 + k2 c') * d_A psi - k2 c' * T psi: the first-order terms cancel iff k2 = -k1/c', and what is left is L-part(F) psi + s c' R-part(F) psi + k1 * T psi; with c' = 1 (the leg is 'the identity'): (L + s R)(F) psi + k1 * T psi. Identities used: O_S(F psi) = L(F) psi and F ^ O_0(psi) = R(F) psi [associativity; the module is a representation, A1]. Obstruction operators reachable with independent O_S, O_0: left-only (4) + span{{R, R'}}, complex dimension {wDim}; its intersection with the REAL span has real dimension {meetW} (the gauge-perpendicular real family span_R{{E3A, E3C, OmE3A, OmE3C}}). TIED operator (O_S and O_0 from one element (a + b Om) g_j^ab): real members a(L + sR) + b(L' + sR'): s = +1: {tied["s = +1"]} (a, b real: -(a + b Om)E3A); s = -1: {tied["s = -1"]} (a, b imaginary: (gamma + delta Om)E3C); controls s = 0: {tied["s = 0"]}, s = 2: {tied["s = 2"]}, s = 1/3: {tied["s = 1/3"]}. The underlying identity is trivial: Phi (F psi) = {{Phi, F}} psi - F Phi psi = [Phi, F] psi + F Phi psi. So with an identity leg the principle HOLDS BY CONSTRUCTION for the bracket type that matches the sign; it is NOT a selector by itself: it converts the choice of member into the choice of a sign (and the lecture says the signs were not kept straight).");
}
Dictionary<long, Gq> opC = elem[0], opG = elem[2];
{
    var left4 = new[] { elem[0], elem[8], elem[2], elem[10] };      // c, Om c, g, Om g
    bool left4Ok = left4.All(v => v.Keys.All(key => Tv.Un(key).K == 0)) && fam.ENames[0] == "c_left[1]" && fam.ENames[8] == "c_left[Om]" && fam.ENames[2] == "LL[1]" && fam.ENames[10] == "LL[Om]";
    var (rkc, relc) = Tv.Reduce(left4.Select(v => Tv.Gperp(ca, v)).ToList());
    var sols = relc.Select(t => Tv.Comb(t.Select(kv => (kv.Value, left4[kv.Key])).ToArray())).ToList();
    bool solIs = Tv.Rank(sols.Concat(new[] { fam.L, fam.Lp }).ToList()) == 2;
    // exact ranks at representatives of the three orbits of non-zero covectors (up to scale) and at further covectors
    var covs = new (string Name, long[] P)[]
    {
        ("e0 (p.p > 0)", Cov((0, 1))), ("e7 (p.p < 0)", Cov((7, 1))), ("e0 + e7 (null)", Cov((0, 1), (7, 1))),
        ("3 e0 + 2 e7 (p.p = 5)", Cov((0, 3), (7, 2))), ("2 e0 + e1 (p.p = 5)", Cov((0, 2), (1, 1))), ("2 e8 + 3 e9 (p.p = -13)", Cov((8, 2), (9, 3))), ("3 e0 + 4 e1 + 5 e7 (null)", Cov((0, 3), (1, 4), (7, 5))),
    };
    long[] Cov(params (int A, long V)[] e) { var p = new long[n]; foreach (var (a, v) in e) p[a] = v; return p; }
    var members = new (string Name, Dictionary<long, Gq> Op)[] { ("L", fam.L), ("c", opC), ("g", opG), ("c + 2g", Tv.Comb((1, opC), (2, opG))) };
    var rankTab = new Dictionary<string, Dictionary<string, int>>(); bool ranksOk = true, compOk = true; int maxBlock = 0;
    foreach (var (cn, p) in covs)
    {
        long pp = 0; for (int a = 0; a < n; a++) pp += ca.Eta(a) * p[a] * p[a];
        var row = new Dictionary<string, int>();
        foreach (var (mn, op) in members)
        {
            var m = Sym.Left(sp, op, p); var (rk, _, mb) = m.ExactRank(); row[mn] = rk; maxBlock = System.Math.Max(maxBlock, mb);
            int expect = mn == "g" ? 128 : pp != 0 ? 1664 : 960;
            if (rk != expect) ranksOk = false;
            if (mn == "L")
            {
                // M D1(p) = 0 and Dv(p) M = 0
                var md = new Dictionary<long, long>(); var dm = new Dictionary<long, long>(); int d = sp.Dim;
                foreach (var (r, c, v) in m.Entries())
                {
                    long pb = p[c / d]; if (pb != 0) { long key = (long)r * d + c % d; md[key] = md.GetValueOrDefault(key) + v * pb; }
                    long pj = ca.Eta(r / d) * p[r / d]; if (pj != 0) { long key = (long)(r % d) * (n * d) + c; dm[key] = dm.GetValueOrDefault(key) + v * pj; }
                }
                if (md.Values.Any(x => x != 0) || dm.Values.Any(x => x != 0)) compOk = false;
            }
        }
        rankTab[cn] = row;
    }
    tables["symbolRanksExact"] = rankTab;
    rep.Check("C3-reading-C-rolled-composite-vanishes-exactly-for-the-gauge-perpendicular-spinor-operator-symbol-ranks", left4Ok && rkc == 2 && relc.Count == 2 && solIs && ranksOk && compOk,
        $"[exact; all-covector statement by covariance] Reading C-C (rolled: Om^0 --d_A--> Om^1 --O_S o d_A--> Om^13 --d_A--> Om^14). Symbol of the third composite, p^j O_S(p ^ zeta)_j, on the four intertwiners {{c, Om c, g, Om g}} (c: g^a chi_aj, g: g_j g^ab chi_ab): the condition has rank {rkc}; solutions: dimension {relc.Count}, equal to span{{L, L'}} = (a + b Om) g_j^ab: {B(solIs)} (L = g + c). By faithfulness this is the gauge-perpendicularity selector of A4 / phase632 again: nothing new. Symbol sequence 128 -> 1792 -> 1792 -> 128 at integer covectors, EXACT ranks over Q (block decomposition, integer elimination; largest block {maxBlock}): {string.Join(" | ", rankTab.Select(kv => kv.Key + ": " + string.Join(", ", kv.Value.Select(x => x.Key + " " + x.Value))))}. Expected 1664 (non-null) / 960 (null) for L, c, c + 2g and 128 for g: {B(ranksOk)}. For L: M(p) D1(p) = 0 and Dv(p) M(p) = 0 exactly at each of these covectors ({B(compOk)}); D1 and Dv have rank 128 for p != 0 [obvious]; so with L the symbol sequence is exact at non-null covectors (1792 - 1664 = 128) and not at null ones. ALL covectors: the symbol is linear in p and equivariant under so(7,7) (A6); the identity component of SO(7,7) is transitive on each level set p.p = const != 0 and on the non-zero null cone [classical; not machine-checked], and scaling p does not change a rank; e0, e7, e0 + e7 represent the three classes; the four further covectors are exact spot checks of that argument. (The exploration had these ranks modulo two primes for L and one prime for the others.)");
}

// =====================================================================================================================
// D. the desiderata table
// =====================================================================================================================
var coef = new Dictionary<string, Q[]>();       // (x, y, x', y') on Riemann-type curvature
bool coefComplete = true;                        // false if some operator has no consistent coefficients (then D4 and D5 fail closed)
{
    var curv = new Curvature(ca); var res = curv.Run(ops20, 8);
    bool allSolved = true; long off = res.OffBlade.Sum();
    for (int o = 0; o < ops20.Length; o++)
    {
        var d = Curvature.Solve(res.RowsDirect[o]); var om = Curvature.Solve(res.RowsOm[o]);
        if (d == null || om == null) { allSolved = false; continue; }
        coef[ops20Names[o]] = [d.Value.X, d.Value.Y, om.Value.X, om.Value.Y];
    }
    Q q(long a, long b) => Q.F(a, b); Q z = Q.Zero;
    var expect = new Dictionary<string, Q[]>
    {
        ["c_left[1]"] = [q(1, 2), z, z, z], ["c_right[1]"] = [q(-1, 2), z, z, z], ["LL[1]"] = [z, q(-1, 4), z, z], ["RR[1]"] = [z, q(-1, 4), z, z],
        ["LR[1;1]"] = [z, q(-1, 4), z, z], ["RL[1;1]"] = [z, q(-1, 4), z, z], ["LR[1;Om]"] = [z, z, z, q(1, 4)], ["RL[1;Om]"] = [z, z, z, q(-1, 4)],
        ["c_left[Om]"] = [z, z, q(1, 2), z], ["c_right[Om]"] = [z, z, q(-1, 2), z], ["LL[Om]"] = [z, z, z, q(-1, 4)], ["RR[Om]"] = [z, z, z, q(1, 4)],
        ["LR[Om;1]"] = [z, z, z, q(-1, 4)], ["RL[Om;1]"] = [z, z, z, q(-1, 4)], ["LR[Om;Om]"] = [z, q(1, 4), z, z], ["RL[Om;Om]"] = [z, q(-1, 4), z, z],
        ["L"] = [q(1, 2), q(-1, 4), z, z], ["R"] = [q(1, 2), q(-1, 4), z, z], ["L'"] = [z, z, q(1, 2), q(-1, 4)], ["R'"] = [z, z, q(1, 2), q(-1, 4)],
    };
    var diffs = expect.Where(kv => !coef.TryGetValue(kv.Key, out var c) || !c.SequenceEqual(kv.Value)).Select(kv => kv.Key).ToList();
    foreach (var nm in ops20Names) if (!coef.ContainsKey(nm)) { coef[nm] = [Q.Zero, Q.Zero, Q.Zero, Q.Zero]; coefComplete = false; }
    tables["riemannTypeCoefficients"] = coef.ToDictionary(kv => kv.Key, kv => (object)$"x = {kv.Value[0]}, y = {kv.Value[1]}, x' = {kv.Value[2]}, y' = {kv.Value[3]}");
    tables["riemannTypeCoefficientsDifferingFromTheExploration"] = diffs;
    int dimCurv = n * n * (n * n - 1) / 12;
    rep.Check("D1-kulkarni-nomizu-products-span-the-algebraic-curvature-tensors", res.Tensors == 5565 && res.KnRank == dimCurv && dimCurv == 3185 && res.SymmetryViolations == 0,
        $"[exact] all {res.Tensors} Kulkarni-Nomizu products of pairs of the 105 symmetric basis tensors: each has the symmetries of a curvature tensor and satisfies the first Bianchi identity (violations {res.SymmetryViolations}); a product only has components whose index multiset equals its own, so the rank is the sum over {res.Groups} multisets of small exact ranks: {res.KnRank} = n^2 (n^2 - 1)/12 = {dimCurv}, the dimension of the space of algebraic curvature tensors (kernel of the Bianchi map from the 4186-dimensional symmetric square of the two-forms onto the 1001-dimensional four-forms). So a LINEAR identity verified on these products holds for every algebraic curvature tensor. (The exploration used one random sum of three products.)");
    rep.Check("D2-riemann-type-curvature-every-member-gives-ricci-and-scalar-parts-with-fixed-coefficients", allSolved && off == 0 && diffs.Count == 0 && coefComplete && coef.Count == 20,
        $"[exact on a spanning set, hence for all algebraic curvature tensors] F_ab = (1/4) R_abcd g^c g^d. For each of the 16 two-sided multiplications and L, R, L', R': O(F)_j = x Ric_j^k g_k + y R g_j + x' Om Ric_j^k g_k + y' Om R g_j on all 5565 products, with no component on any other blade (entries elsewhere: {off}); coefficients uniquely determined and consistent on every product: {B(allSolved)}. Values: {string.Join("; ", coef.Select(kv => $"{kv.Key} ({string.Join(",", kv.Value)})"))}. Differences from the exploration's table (obtained there from one random tensor): {(diffs.Count == 0 ? "none" : string.Join(", ", diffs))}.");
    rep.Check("D3-weyl-part-is-removed-by-every-member", res.WeylViolations == 0 && res.TraceViolations == 0 && res.WeylNonZero > 0 && allSolved,
        $"[proved from D2 + exact direct check] by D2 the output of every member is linear in the Ricci tensor alone, so it vanishes on every algebraic curvature tensor with zero Ricci tensor, i.e. on every Weyl-type tensor: all members of the span remove the Weyl part. Direct check: the Weyl parts (times 2(n-1)(n-2), integer) of {res.WeylTensors} of the products (every 8th), {res.WeylNonZero} of them non-zero, trace-free (violations {res.TraceViolations}): non-zero output components over all 20 operators: {res.WeylViolations}.");
}
Leibniz.Solution d1Fam, d1Span, m1Fam, m1Span;
{
    var rnd = new Lcg(677002); var inputs = new List<(int, int, int, int)>();
    for (int t = 0; t < 64; t++)
    {
        int a = rnd.Next(n), b = rnd.Next(n); if (a == b) { t--; continue; }
        if (a > b) (a, b) = (b, a);
        int Blade() { if (t % 2 == 0) return rnd.Next(1 << n); int deg = rnd.Next(4), bl = 0; while (Ca.Deg(bl) < deg) bl |= 1 << rnd.Next(n); return bl; }
        inputs.Add((a, b, Blade(), Blade()));
    }
    var inp = inputs.ToArray();
    d1Fam = Leibniz.Solve(ca, named, named, -1, inp); m1Fam = Leibniz.Solve(ca, named, named, +1, inp);
    d1Span = Leibniz.Solve(ca, elem, elem, -1, inp); m1Span = Leibniz.Solve(ca, elem, elem, +1, inp);
    string Show(Leibniz.Solution s, string[] names) => string.Join(" || ", s.XBasis.Zip(s.YBasis, (x, y) => "O = " + string.Join(" + ", Enumerable.Range(0, x.Length).Where(i => !x[i].IsZero).Select(i => $"({x[i]}) {names[i]}")) + " with O0 = " + string.Join(" + ", Enumerable.Range(0, y.Length).Where(i => !y[i].IsZero).Select(i => $"({y[i]}) {names[i]}"))));
    tables["literalDerivationSolutionsInTheFamily"] = Show(d1Fam, Family.NamedNames); tables["mixedBracketSolutionsInTheFamily"] = Show(m1Fam, Family.NamedNames);
    tables["literalDerivationSolutionsInTheSpan"] = Show(d1Span, fam.ENames); tables["mixedBracketSolutionsInTheSpan"] = Show(m1Span, fam.ENames);
    bool exactDims = d1Fam.FormalDim == d1Fam.NecessaryDim && m1Fam.FormalDim == m1Fam.NecessaryDim && d1Span.FormalDim == d1Span.NecessaryDim && m1Span.FormalDim == m1Span.NecessaryDim
        && d1Fam.XDimFormal == d1Fam.XDimNecessary && m1Fam.XDimFormal == m1Fam.XDimNecessary && d1Span.XDimFormal == d1Span.XDimNecessary && m1Span.XDimFormal == m1Span.XDimNecessary;
    Gq[] C4(params long[] v) => v.Select(x => (Gq)x).ToArray();
    bool famD = Leibniz.InSpan(d1Fam.XBasis, C4(1, -1, 0, 0)) && Leibniz.InSpan(d1Fam.XBasis, C4(0, 0, 1, -1)) && !Leibniz.InSpan(d1Fam.XBasis, C4(1, 1, 0, 0));
    bool famM = Leibniz.InSpan(m1Fam.XBasis, C4(1, 1, 0, 0)) && Leibniz.InSpan(m1Fam.XBasis, C4(0, 0, 1, 1)) && !Leibniz.InSpan(m1Fam.XBasis, C4(1, -1, 0, 0));
    // the whole span: what the literal derivations and the mixed-bracket solutions are, and what they give on Riemann-type curvature
    Q[] RiemannOf(Gq[] x) { var r = new[] { Q.Zero, Q.Zero, Q.Zero, Q.Zero }; for (int i = 0; i < x.Length; i++) { if (x[i].IsZero) continue; if (!x[i].IsReal) throw new InvalidOperationException("complex coordinate"); var c = coef[fam.ENames[i]]; for (int t = 0; t < 4; t++) r[t] += Q.F(x[i].Re, x[i].Den) * c[t]; } return r; }
    bool coordOk = true;      // false if a named member is not in the span (then the check fails closed)
    Gq[] Coord(Dictionary<long, Gq> v) { var c = Tv.Express(v, elem); if (c == null) { coordOk = false; return new Gq[elem.Length]; } return c; }
    var gp = new List<Gq[]>(); foreach (var v in named) gp.Add(Coord(v));
    int Meet(List<Gq[]> xs, int dim) { static Dictionary<long, Gq> D(Gq[] v) { var d = new Dictionary<long, Gq>(); for (int i = 0; i < v.Length; i++) if (!v[i].IsZero) d[i] = v[i]; return d; } return dim + 4 - Tv.Rank(xs.Concat(gp).Select(D).ToList()); }
    (int ImageRank, bool Einstein, bool InjectiveOnRicci, List<string> Rows) Image(List<Gq[]> xs)
    {
        var rows = xs.Select(RiemannOf).ToList(); var ech = new Echelon(); foreach (var r in rows) ech.Add(r);
        bool ein = ech.Contains([(Q)1, Q.F(-1, 2), Q.Zero, Q.Zero]) || ech.Contains([Q.Zero, Q.Zero, (Q)1, Q.F(-1, 2)]);
        // injective on the Ricci tensor: x != 0 and x + n y != 0 (direct part) or the same for the Om part
        bool inj = rows.Any(r => (!r[0].IsZero && !(r[0] + (Q)n * r[1]).IsZero) || (!r[2].IsZero && !(r[2] + (Q)n * r[3]).IsZero));
        return (ech.Dim, ein, inj, rows.Select(r => $"({string.Join(",", r)})").ToList());
    }
    var imD = Image(d1Span.XBasis); var imM = Image(m1Span.XBasis);
    int derivPerp = Meet(d1Span.XBasis, d1Span.XDimFormal), mixedPerp = Meet(m1Span.XBasis, m1Span.XDimFormal);
    var contrC = Tv.Comb((1, elem[0]), (-1, elem[1])); var contrA = Tv.Comb((1, elem[0]), (1, elem[1]));       // g^a F_aj -+ F_aj g^a
    bool spanHasE3C = Leibniz.InSpan(d1Span.XBasis, Coord(fam.E3C)) && Leibniz.InSpan(d1Span.XBasis, Coord(fam.OE3C));
    bool spanHasContr = Leibniz.InSpan(d1Span.XBasis, Coord(contrC)) && Leibniz.InSpan(d1Span.XBasis, Coord(Tv.Comb((1, elem[8]), (-1, elem[9]))));
    bool spanNoE3A = !Leibniz.InSpan(d1Span.XBasis, Coord(fam.E3A));
    bool mixHasE3A = Leibniz.InSpan(m1Span.XBasis, Coord(fam.E3A)) && Leibniz.InSpan(m1Span.XBasis, Coord(fam.OE3A)) && Leibniz.InSpan(m1Span.XBasis, Coord(contrA));
    bool contrPerp = Tv.Gperp(ca, contrC).Count == 0, contrSelfAdj = Tv.TransposePlus(ca, contrC, +1).Count == 0 || Tv.TransposePlus(ca, contrC, -1).Count == 0, contrReal = Tv.Same(Tv.Conj(contrC), contrC) || Tv.Same(Tv.Conj(Scale(contrC, Gq.I)), Scale(contrC, Gq.I));
    var cc = RiemannOf(Coord(contrC));
    tables["literalDerivationsOfTheSpanOnRiemannType"] = imD.Rows; tables["mixedBracketSolutionsOfTheSpanOnRiemannType"] = imM.Rows;
    rep.Check("D4-derivation-readings-literal-and-mixed-bracket", coefComplete && coordOk && exactDims && d1Fam.XDimFormal == 2 && m1Fam.XDimFormal == 2 && famD && famM && d1Span.XDimFormal == 4 && derivPerp == 2 && spanHasE3C && spanHasContr && spanNoE3A && mixHasE3A,
        $"[exact: formal identity (sufficient) and evaluation on 64 basis inputs (necessary) give the SAME dimensions: {B(exactDims)}] Literal derivation, O([F,phi]) = [O(F),phi] + [F ^ O0(phi)] for all algebra-valued F, phi, with O0 of the shape of a member (phi in the place of F_ab): inside the gauge-perpendicular family (O, O0 in span{{L,R,L',R'}}): dimension {d1Fam.XDimFormal} = the commutator type span{{L - R, L' - R'}} = (gamma + delta Om)E3C: {B(famD)} [{tables["literalDerivationSolutionsInTheFamily"]}]. Mixed-bracket Leibniz, O([F,phi]) = [O(F),phi] + {{F ^ O0(phi)}}: dimension {m1Fam.XDimFormal} = the anticommutator type span{{L + R, L' + R'}}: {B(famM)} [{tables["mixedBracketSolutionsInTheFamily"]}]. In the WHOLE 16-dimensional span (O0 of the 16 shapes): literal derivations: dimension {d1Span.XDimFormal} [{tables["literalDerivationSolutionsInTheSpan"]}]; the space contains E3C and OmE3C ({B(spanHasE3C)}) and the two CONTRACTION commutators [g^a, F_aj], [Om g^a, F_aj] ({B(spanHasContr)}), not E3A ({B(spanNoE3A)}); its intersection with the gauge-perpendicular family has dimension {derivPerp}. On Riemann-type curvature the basis gives (x,y,x',y') = {string.Join(" ", imD.Rows)}: image of rank {imD.ImageRank}, so only a {d1Span.XDimFormal - imD.ImageRank}-dimensional part (the commutator type of the family) is zero there; [g^a, F_aj] gives ({string.Join(",", cc)}), the Ricci contraction with no scalar part. The combination Ric - R g/2 is in the Riemann-type image of the derivation space: {B(imD.Einstein)}; some derivation is injective on the Ricci tensor (so that the Einstein tensor can be recovered from its output): {B(imD.InjectiveOnRicci)}. The contraction commutator is gauge-perpendicular: {B(contrPerp)}; has a symmetric or antisymmetric symbol: {B(contrSelfAdj)}; is real up to a factor i: {B(contrReal)}. Mixed bracket in the whole span: dimension {m1Span.XDimFormal}, containing E3A, OmE3A and the contraction anticommutator ({B(mixHasE3A)}), intersection with the family {mixedPerp}, Riemann-type rows {string.Join(" ", imM.Rows)}. CONSEQUENCE: 'literal derivation' and 'Einstein' exclude each other inside the gauge-perpendicular family, and in the whole span when 'Einstein' means proportional to Ric - R g/2; they do NOT exclude each other in the whole span if 'Einstein' only means that the Einstein tensor can be recovered: the contraction commutator is a literal derivation that returns the Ricci tensor (compare OX:773), but it is not gauge-perpendicular.");
    tables["derivationDimensions"] = new Dictionary<string, int> { ["literalInFamily"] = d1Fam.XDimFormal, ["mixedInFamily"] = m1Fam.XDimFormal, ["literalInSpan"] = d1Span.XDimFormal, ["mixedInSpan"] = m1Span.XDimFormal, ["literalInSpanRiemannTypeImageRank"] = imD.ImageRank, ["literalInSpanMeetGaugePerpendicular"] = derivPerp, ["mixedInSpanMeetGaugePerpendicular"] = mixedPerp };
    tables["literalDerivationInSpanEinsteinCombinationInImage"] = imD.Einstein; tables["literalDerivationInSpanInjectiveOnRicci"] = imD.InjectiveOnRicci;
}
{
    // the table: rows are members given by coordinates on (L, R, L', R')
    Gq i = Gq.I;
    var rows = new (string Name, Gq[] X)[]
    {
        ("E3A", [-1, -1, 0, 0]), ("OmE3A", [0, 0, -1, -1]), ("(1+Om)E3A", [-1, -1, -1, -1]), ("(1-Om)E3A", [-1, -1, 1, 1]),
        ("E3C", [i, -i, 0, 0]), ("OmE3C", [0, 0, i, -i]), ("E3A + E3C", [-1 + i, -1 - i, 0, 0]), ("E3A + 2 E3C", [-1 + 2 * i, -1 - 2 * i, 0, 0]), ("L alone", [1, 0, 0, 0]),
    };
    var table = new List<Dictionary<string, object>>(); bool expected = true;
    foreach (var (nm, x) in rows)
    {
        var op = Tv.Comb(x.Select((c, k) => (c, named[k])).ToArray());
        // Riemann-type coefficients (complex combination of the four rational rows)
        var rc = new Gq[4]; for (int k = 0; k < 4; k++) for (int t = 0; t < 4; t++) { var c = coef[Family.NamedNames[k]][t]; rc[t] += x[k] * new Gq((long)c.N, 0, (long)c.D); }
        bool zero = rc.All(v => v.IsZero);
        bool einstein = !zero && rc[1] == rc[0] * new Gq(-1, 0, 2) && rc[3] == rc[2] * new Gq(-1, 0, 2);
        bool perp = Tv.Gperp(ca, op).Count == 0, real = Tv.Same(Tv.Conj(op), op);
        bool deriv = Leibniz.InSpan(d1Fam.XBasis, x), mixed = Leibniz.InSpan(m1Fam.XBasis, x);
        bool selfAdj = Tv.TransposePlus(ca, op, +1).Count == 0, symm = Tv.TransposePlus(ca, op, -1).Count == 0;
        table.Add(new Dictionary<string, object> { ["member"] = nm, ["onRiemannType"] = Vec(rc), ["einsteinProportional"] = einstein, ["zeroOnRiemannType"] = zero, ["removesWeyl"] = true, ["equivariant"] = true, ["gaugePerpendicular"] = perp, ["real"] = real, ["literalDerivation"] = deriv, ["mixedBracketLeibniz"] = mixed, ["formallySelfAdjoint"] = selfAdj, ["symmetricSymbol"] = symm });
        bool a = nm.Contains("E3A"), c2 = nm.Contains("E3C"), l = nm == "L alone";
        bool want = perp && einstein == (a || l) && zero == (c2 && !a) && real == !l && deriv == (c2 && !a) && mixed == (a && !c2) && selfAdj == (a && !c2) && symm == (c2 && !a);
        if (!want) expected = false;
    }
    tables["desiderataTable"] = table;
    // the 16 two-sided multiplications and the 20 raw operators: none gauge-perpendicular; Einstein-proportional among the 16: none
    int elemEinstein = fam.ENames.Count(nm => { var c = coef[nm]; return c.Any(v => !v.IsZero) && c[1] == -c[0] / (Q)2 && c[3] == -c[2] / (Q)2; });
    int elemPerp = elem.Count(v => Tv.Gperp(ca, v).Count == 0);
    // the coefficient map span -> Q^4 and the subspace of members proportional to Ric - R g/2 (or zero) on Riemann-type curvature
    var echAll = new Echelon(); foreach (var nm in fam.ENames) echAll.Add(coef[nm].ToArray());
    var echQuot = new Echelon(); foreach (var nm in fam.ENames) { var c = coef[nm]; echQuot.Add([c[1] + c[0] / (Q)2, c[3] + c[2] / (Q)2]); }      // conditions y = -x/2, y' = -x'/2
    int einsteinSubspace = 16 - echQuot.Dim, zeroSubspace = 16 - echAll.Dim;
    // intersection: Einstein-proportional, gauge-perpendicular, formally self-adjoint, real
    //   gauge-perpendicular real family: a E3A + b OmE3A + c E3C + d OmE3C; self-adjoint: c = d = 0 (A7); Einstein: (a,b) != 0
    rep.Check("D5-desiderata-table-and-the-two-dimensional-intersection", coefComplete && expected && elemEinstein == 0 && elemPerp == 0 && antiDim == 2 && echAll.Dim == 4 && einsteinSubspace == 14,
        $"[exact; rows computed from the coefficient tensors and the tables of D2, D4, A7] columns: on Riemann-type (x,y,x',y') / proportional to Ric - R g/2 / zero on Riemann-type / gauge-perpendicular / real / literal derivation / mixed-bracket Leibniz / formally self-adjoint: {string.Join(" | ", table.Select(r => $"{r["member"]}: {r["onRiemannType"]} / {B((bool)r["einsteinProportional"])} / {B((bool)r["zeroOnRiemannType"])} / {B((bool)r["gaugePerpendicular"])} / {B((bool)r["real"])} / {B((bool)r["literalDerivation"])} / {B((bool)r["mixedBracketLeibniz"])} / {B((bool)r["formallySelfAdjoint"])}"))}. Every member removes the Weyl part (D3) and is equivariant (A6). E3C and OmE3C are ZERO on Riemann-type curvature; E3A = -(Ric - R g/2) g; (1 +- Om)E3A are non-zero (the blades g_k and Om g_k are independent); in E3A + t E3C the E3C part is invisible on Riemann-type curvature for every t [linearity]. Of the 16 two-sided multiplications none is gauge-perpendicular ({elemPerp}) and none is proportional to Ric - R g/2 ({elemEinstein}): they give the Ricci part only or the scalar part only. In the whole span the coefficient map has rank {echAll.Dim}: members that are zero on Riemann-type curvature form a subspace of dimension {zeroSubspace}, members proportional to Ric - R g/2 (or zero) one of dimension {einsteinSubspace}; so the Einstein requirement ALONE, even in its strict reading, leaves a {einsteinSubspace}-dimensional subspace. ACCOUNTING OF THE NARROWING: gauge-perpendicularity takes 16 to 4 (A4; known from phase632); antisymmetry of the symbol takes the WHOLE span directly to the 2-dimensional family (A7; phase668), with or without the Einstein requirement; what the Einstein requirement adds is the choice of bracket type inside the 4-dimensional family (it excludes the commutator plane, on which the output is zero), independently of self-adjointness and against the literal derivation remark. INTERSECTION: gauge-perpendicular and real: a E3A + b OmE3A + c E3C + d OmE3C (A4, A5); formally self-adjoint: c = d = 0 (A7); the sign reading s = +1 of C2 gives the same two-dimensional family; the Einstein requirement then only excludes a = b = 0. Result: (alpha + beta Om)E3A, two real dimensions; no stated requirement fixes beta/alpha; the chirally projected members beta = +-alpha satisfy the same columns as the others and are not singled out. READING (not a derivation): if the lecture's remark that the Hodge-dual invariants are not used means beta = 0, the result is plain E3A.");
}

// =====================================================================================================================
// E. the fermionic equations against the chirality assignment
// =====================================================================================================================
{
    // 9.18 read literally: E_j = L(d zeta)_j + d_j nu, E_nu = d^b zeta_b; structural pattern at a covector with all components non-zero and distinct
    var p = Enumerable.Range(1, n).Select(x => (long)x).ToArray(); int d = sp.Dim;
    var m = Sym.Frozen(sp, fam.L, p, 0, 1, 0);
    bool InHalf(int idx) => idx < n * d ? sp.Chi(idx % d) == (Mut.Level == 6 ? 1 : -1) : sp.Chi(idx % d) == 1;       // unknowns: zeta in S-, nu in S+
    bool OutHalf(int idx) => idx < n * d ? sp.Chi(idx % d) == 1 : sp.Chi(idx % d) == -1;      // equations: E_j of chirality +, E_nu of chirality -
    long bad = 0, entries = 0; foreach (var (r, c, _) in m.Entries()) { entries++; if (InHalf(c) != OutHalf(r)) bad++; }
    int nin = Enumerable.Range(0, (n + 1) * d).Count(InHalf), nout = Enumerable.Range(0, (n + 1) * d).Count(OutHalf);
    long zeroBad = 0; for (int idx = 0; idx < (n + 1) * d; idx++) if (InHalf(idx) == OutHalf(idx)) zeroBad++;      // identity-type terms: same index in and out
    rep.Check("E1-eq-9-18-read-literally-closes-on-zeta-minus-nu-plus-and-the-zeroth-order-terms-are-cross-terms", bad == 0 && nin == 960 && nout == 960 && zeroBad == 0,
        $"[exact pattern check] assignment of the 2025 lecture: nu in S+ (zero-forms), zeta in S- (one-forms). Symbol of eq. 9.18 read literally (E_j = g_j^ab d_a zeta_b + d_j nu, E_nu = d^b zeta_b) at the covector (1,2,...,14), {entries} non-zero entries on 1920 components: every entry maps the half {{zeta-, nu+}} ({nin} unknowns: 896 + 64) to the equations {{E_j of chirality +, E_nu of chirality -}} ({nout} equations) and the complementary half to the complementary equations: violations {bad}. So 9.18 literal CLOSES on {{zeta-, nu+}}: 960 equations for 960 unknowns (phase673's half). Zeroth-order terms of the identity-leg variant (k1 *zeta in E_j, c nu in E_nu) are diagonal in the spinor index: every one of the 1920 diagonal positions maps the half to the COMPLEMENTARY equations (positions that do not: {zeroBad}); the term F ^ O_0(nu) with even F (Riemann-type) is an odd element and flips chirality (B2), so it also lands in the complementary equations. On the chiral half alone the zeroth-order terms are extra algebraic equations; in the non-chiral system they are the cross terms between the two halves.");
}
{
    const int FLIP = -1, KEEP = 1;
    // eq. 9.16 as printed: rows (zeta-bar -, zeta-bar +, nu-bar -, nu-bar +), columns (zeta +, zeta -, nu +, nu -)
    var deriv = new (char Rf, int Rl, char Cf, int Cl, int Par)[]
    {
        ('z', -1, 'z', -1, FLIP),   // row 1, column 2: * O (d0 + varpi+-)
        ('z', -1, 'n', -1, KEEP),   // row 1, column 4: d0 + varpi+-
        ('z', +1, 'z', +1, FLIP),   // row 2, column 1: * O (d0 + varpi-+)
        ('z', +1, 'n', +1, KEEP),   // row 2, column 3: d0 + varpi-+
        ('n', -1, 'z', -1, KEEP),   // row 3, column 2: -d0^* - varpi-bar+-^*
        ('n', +1, 'z', +1, KEEP),   // row 4, column 1: -d0^* - varpi-bar-+^*
    };
    var zeroth = new (char Rf, int Rl, char Cf, int Cl, int Par, string Blk)[]
    {
        ('z', -1, 'z', +1, FLIP, "++"), ('z', -1, 'n', +1, KEEP, "++"), ('z', +1, 'z', -1, FLIP, "--"), ('z', +1, 'n', -1, KEEP, "--"),
        ('n', -1, 'z', +1, KEEP, "++"), ('n', +1, 'z', -1, KEEP, "--"),
        ('z', -1, 'z', -1, FLIP, "+-"), ('z', -1, 'n', -1, KEEP, "+-"), ('z', +1, 'z', +1, FLIP, "-+"), ('z', +1, 'n', +1, KEEP, "-+"),
        ('n', -1, 'z', -1, KEEP, "+-"), ('n', +1, 'z', +1, KEEP, "-+"),
    };
    var good = new List<string>(); int uniform = 0, coherent = 0; var parities = new SortedSet<string>(); bool pairing = true;
    foreach (int a in new[] { 1, -1 }) foreach (int b in new[] { 1, -1 }) foreach (int u in new[] { 1, -1 }) foreach (int w in new[] { 1, -1 })
    {
        int Col(char f) => f == 'z' ? a : b; int Row(char f) => f == 'z' ? u : w;
        if (!deriv.All(e => Row(e.Rf) * e.Rl == e.Par * Col(e.Cf) * e.Cl)) continue;
        good.Add($"(a,b,u,w) = ({a},{b},{u},{w})"); if (a == b) uniform++;
        var pv = new Dictionary<string, int>(); bool coh = true;
        foreach (var e in zeroth) { int need = Row(e.Rf) * e.Rl * e.Par * Col(e.Cf) * e.Cl; if (pv.TryGetValue(e.Blk, out int have)) { if (have != need) coh = false; } else pv[e.Blk] = need; }
        if (coh) coherent++;
        parities.Add(string.Join(", ", pv.OrderBy(kv => kv.Key).Select(kv => $"varpi{kv.Key} {(kv.Value == FLIP ? "odd" : "even")}")));
        // first-order pairing: zeta of printed label l is paired with nu of printed label l (rows 1, 2); their chiralities are a l and b l
        if (a * b != -1) pairing = false;
    }
    tables["eq916ConsistentLabelConventions"] = good;
    rep.Check("E2-eq-9-16-labels-cannot-be-read-uniformly-two-of-sixteen-conventions-consistent", good.Count == 2 && uniform == 0 && coherent == 2 && pairing && parities.Count == 1,
        $"[exact, combinatorial; rules: d, d^*, the Hodge star and the identity keep the chirality of the spinor index, every spinor contraction operator flips it (B2)] eq. 9.16 as printed (rows zeta-bar-, zeta-bar+, nu-bar-, nu-bar+; columns zeta+, zeta-, nu+, nu-; the six first-order entries and the twelve zeroth-order entries as printed). Label conventions: chirality of zeta_l = a l, of nu_l = b l, of the equation of row zeta-bar_r = u r, nu-bar_r = w r; 16 conventions. First-order entries consistent in {good.Count}: {string.Join("; ", good)}; with a uniform rule a = b: {uniform}. Reason, visible in row 1 alone: O(d0 + ...) acts on zeta- and (d0 + ...) on nu- in the SAME row; the first flips and the second keeps, so zeta- and nu- must have opposite chirality. In both consistent conventions b = -a and w = -u: the nu labels follow the rule opposite to the zeta labels; the zeroth-order blocks are then coherent ({coherent} of {good.Count}; {string.Join(" / ", parities)}). The first-order pairing is then zeta of one chirality with nu of the opposite one: the halves {{zeta-, nu+}} and {{zeta+, nu-}}, the SAME pairing as eq. 9.18 read literally (E1) and as the upper half of the draft's diagram 11.6 (lines checked in E4).");
}
{
    string mirror = Path.Combine(repoRoot, "docs", "Reference", "ExperimentReferences", "texts", "GU-DRAFT-2021-TEXT.txt");
    var lines = File.Exists(mirror) ? File.ReadAllLines(mirror) : [];
    var missing = Statements.DraftFragments.Where(f => f.Line > lines.Length || !lines[f.Line - 1].Contains(f.Text, StringComparison.Ordinal)).Select(f => $"L{f.Line}").ToList();
    tables["draftFragmentsMachineChecked"] = Statements.DraftFragments.Select(f => new Dictionary<string, object> { ["line"] = f.Line, ["fragment"] = f.Text, ["usedFor"] = f.Use }).ToList();
    tables["lectureFragmentsNotMachineChecked"] = Statements.LectureFragments.Select(f => new Dictionary<string, object> { ["source"] = f.Source, ["line"] = f.Line, ["fragment"] = f.Text, ["usedFor"] = f.Use }).ToList();
    rep.Check("E4-draft-fragments-found-at-their-lines", lines.Length > 0 && missing.Count == 0,
        $"[machine-checked] {Statements.DraftFragments.Length} fragments of the draft's text mirror (docs/Reference/ExperimentReferences/texts/GU-DRAFT-2021-TEXT.txt, {lines.Length} lines) are present verbatim at their stated lines: not found: {(missing.Count == 0 ? "none" : string.Join(", ", missing))}. Among them: eq. 9.16 (lines 2302-2313, rows and column labels as transcribed in E2), 'other versions of the theory exist including one with a non-trivial' / 'map in the lower right quadrant of the operator.' (2314-2315), eq. 9.18 (2331-2337), the identity-type leg DL (2446) and delta_2 (2456-2459), the diagram 11.6 with Om^1(S-) carrying zeta- and Om^0(S+) carrying nu+ in its upper half (2606-2650), and 'unadorned non-chiral Dirac spinors' (3363). The {Statements.LectureFragments.Length} lecture fragments in the table 'lectureFragmentsNotMachineChecked' are NOT checked by the program (the transcripts are not in the repository).");
}

// =====================================================================================================================
// F. the frozen symbol of the identity-leg variant at zero curvature and zero displacement
// =====================================================================================================================
var detRecords = new List<string>(); bool detAll = true; var blockPolys = new Dictionary<string, object>();
(bool Ok, string Text) AxisDeterminant(Ca cax, Spinor spx, Dictionary<long, Gq> opL, int axis)
{
    int nn = cax.N, d = spx.Dim, eta = cax.Eta(axis);
    var p = new long[nn]; p[axis] = 1;
    var a = Sym.Left(spx, opL, p);
    if (a.Entries().Any(e => e.R == e.C)) return (false, "diagonal entry in the symbol");
    // index graph with the couplings (axis, s) - (nu, s)
    var m = new Sm((nn + 1) * d, (nn + 1) * d);
    foreach (var (r, c, v) in a.Entries()) m.Add(r, c, v);
    for (int s = 0; s < d; s++) { m.Add(axis * d + s, nn * d + s, 1); m.Add(nn * d + s, axis * d + s, 1); m.Add(nn * d + s, nn * d + s, 1); }
    for (int idx = 0; idx < nn * d; idx++) m.Add(idx, idx, 1);
    var blocks = m.Blocks(); int twoBlocks = 0; bool shape = true;
    BigInteger[] prod = [BigInteger.One]; var kinds = new Dictionary<string, int>(); var sizes = new SortedSet<int>();
    foreach (var blk in blocks)
    {
        if (blk.Any(i => i >= nn * d))
        {
            // E_axis = k1 zeta_axis + k2 x nu, E_nu = eta x zeta_axis + c nu: determinant k1 c - eta k2 x^2
            if (blk.Length != 2 || blk[0] != axis * d + (blk[1] - nn * d) || a.Entries().Any(e => blk.Contains(e.R) || blk.Contains(e.C))) shape = false;
            twoBlocks++; continue;
        }
        sizes.Add(blk.Length);
        var dense = a.Dense(blk); var poly = Up.CharPlus(dense);       // det(t I + A_block), t = k1, x = 1
        string key = string.Join(",", poly.Select(x => x.ToString())); kinds[key] = kinds.GetValueOrDefault(key) + 1;
        prod = Up.Mul(prod, poly);
    }
    int big = d * (nn - 2) / 2, small = d / 2;
    BigInteger[] f1 = [eta, 0, -1], f2 = [(BigInteger)(nn - 2) * (nn - 2) * eta, 0, -1];      // (s - t^2), ((n-2)^2 s - t^2) at x = 1, s = eta
    var expect = Up.Mul(Up.Pow(f1, big), Up.Pow(f2, small));
    int sign = Up.Same(prod, expect) ? 1 : Up.Same(prod, Up.Neg(expect)) ? -1 : 0;
    // (k1 c - eta k2 x^2)^d = (k2 s - k1 c)^d because d is even
    blockPolys[$"n={nn},axis={axis}"] = kinds.Select(kv => $"{kv.Value} blocks: det(t + A) coefficients [{kv.Key}]").ToList();
    return (shape && twoBlocks == d && sign != 0,
        $"n = {nn}, covector x e_{axis} (s = p.p = {(eta > 0 ? "+" : "-")}x^2): {twoBlocks} blocks of size 2 with determinant k1 c - ({eta}) k2 x^2 each, {blocks.Count - twoBlocks} blocks of sizes {{{string.Join(",", sizes)}}} ({kinds.Count} distinct characteristic polynomials); total = {(sign > 0 ? "+" : sign < 0 ? "-" : "NOT ")}(k2 s - k1 c)^{d} (s - k1^2)^{big} ({(nn - 2) * (nn - 2)} s - k1^2)^{small}");
}
{
    foreach (int axis in new[] { 0, 7 }) { var (ok, text) = AxisDeterminant(ca, sp, fam.L, axis); detAll &= ok; detRecords.Add(text); }
    rep.Check("F1-frozen-symbol-determinant-on-both-axis-classes-exact-polynomial-identity", detAll,
        $"[exact polynomial identities in (x, k1, k2, c)] frozen symbol of the identity-leg variant at F = 0 = T on 1920 components: E_j = g_j^ab p_a zeta_b + k1 zeta_j + k2 p_j nu, E_nu = p^b zeta_b + c nu. For p on a coordinate axis the matrix is block diagonal (index graph; the same permutation on rows and columns, so no sign); the blocks without nu are x A + k1 and their determinants are the homogenised characteristic polynomials det(k1 + x A) (Faddeev-LeVerrier, exact integers): {string.Join(" || ", detRecords)}. The first formula of the exploration's expectations (an additional factor k1^128) is NOT what is found; the exploration had already corrected it.");
    tables["frozenBlockPolynomials"] = blockPolys;
}
{
    BigInteger Formula(long s, long k1, long k2, long c) => BigInteger.Pow((BigInteger)k2 * s - (BigInteger)k1 * c, 128) * BigInteger.Pow((BigInteger)s - (BigInteger)k1 * k1, 768) * BigInteger.Pow(144 * (BigInteger)s - (BigInteger)k1 * k1, 64);
    var cases = new (string Name, (int, long)[] P, long K1, long K2, long C)[]
    {
        ("3 e0 + 2 e7", [(0, 3), (7, 2)], 5, -2, 7), ("2 e0 + e1", [(0, 2), (1, 1)], 3, 4, -5), ("e0 + e7 (null)", [(0, 1), (7, 1)], 2, 3, 5), ("2 e8 + 3 e9", [(8, 2), (9, 3)], 1, -1, 1),
        ("e0", [(0, 1)], 3, 2, 5), ("e7", [(7, 1)], 3, 2, 5),
        ("3 e0 + 2 e7, eq. 9.18 literal", [(0, 3), (7, 2)], 0, 1, 0), ("2 e8 + 3 e9, eq. 9.18 literal", [(8, 2), (9, 3)], 0, 1, 0), ("e0 + e7 (null), eq. 9.18 literal", [(0, 1), (7, 1)], 0, 1, 0),
        ("3 e0 + 2 e7, lower-right identity only", [(0, 3), (7, 2)], 0, 1, 7),
    };
    bool ok = true; var recs = new List<string>(); int maxBlock = 0;
    foreach (var (nm, pe, k1, k2, c) in cases)
    {
        var p = new long[n]; foreach (var (a, v) in pe) p[a] = v;
        long s = 0; for (int a = 0; a < n; a++) s += ca.Eta(a) * p[a] * p[a];
        var (det, nb, mb) = Sym.Frozen(sp, fam.L, p, k1, k2, c).ExactDet(); maxBlock = System.Math.Max(maxBlock, mb);
        var f = Formula(s, k1, k2, c); bool eq = det == f; ok &= eq;
        recs.Add($"{nm}, (k1,k2,c) = ({k1},{k2},{c}), p.p = {s}: {nb} blocks, exact determinant {(eq ? "equals" : det == -f ? "equals MINUS" : "DIFFERS from")} the formula ({(det.IsZero ? "zero" : $"{det.ToString().Length} digits, sign {(det.Sign > 0 ? "+" : "-")}")})");
    }
    BigInteger lit = Formula(5, 0, 1, 0); bool litOk = lit == BigInteger.Pow(144, 64) * BigInteger.Pow(5, 960);
    rep.Check("F2-determinant-for-all-covectors-by-covariance-with-exact-spot-checks-and-agreement-with-phase673", ok && litOk && detAll,
        $"[exact + covariance] det M(p) is a polynomial in p, invariant under the identity component of SO(7,7) because M(g p) is conjugate to M(p) (equivariance of L under all 91 generators, A6; the blocks p_j nu and p^b zeta_b are manifestly covariant); an invariant polynomial of one vector is a polynomial in s = p.p [first fundamental theorem for the orthogonal group; classical, not machine-checked]; F1 fixes that polynomial on both axis classes, with sign +. Hence for ALL p: det M(p) = (k2 s - k1 c)^128 (s - k1^2)^768 (144 s - k1^2)^64. Exact spot checks of the statement at integer covectors off the axes, including a null one (integer blocks up to {maxBlock}): {string.Join(" | ", recs)}. eq. 9.18 read literally (k1 = 0, c = 0, k2 = 1): 144^64 s^960 ({B(litOk)}), the value recorded by phase673 (its check C2). (The exploration had the two axis classes, four two-axis spot checks and 'invariance, standard'.)");
}
{
    var recs = new List<string>(); bool ok = true;
    foreach (int mm in new[] { 2, 3 })
    {
        var cax = new Ca(mm, mm); var spx = new Spinor(cax); var famx = new Family(cax);
        foreach (int axis in new[] { 0, mm }) { var (o, text) = AxisDeterminant(cax, spx, famx.L, axis); ok &= o; recs.Add(text); }
    }
    rep.Check("F3-the-only-parameter-free-number-is-n-minus-2-squared-checked-in-three-dimensions-of-the-algebra", ok && detAll,
        $"[exact, same code in signatures (2,2) and (3,3)] {string.Join(" || ", recs)}. With n = 14 (F1): the factor is (n-2)^2 s - k1^2 with (n-2)^2 = 4, 16, 144 for n = 4, 6, 14 and exponents 2^(n/2) for the nu factor, (n-2) 2^(n/2)/2 and 2^(n/2)/2; the pattern for general n is inferred from these three cases. 144 is a property of g_j^ab on the gamma-trace part of zeta.");
    rep.Check("F4-shells-of-the-frozen-symbol-are-set-by-coefficients-the-complex-does-not-fix", detAll,
        "[consequences of the exact formula of F2; statements about the FROZEN symbol only] (i) eq. 9.18 read literally (k1 = 0 = c): det = 144^64 k2^128 s^960, a pure power of s: no shell. (ii) the lower-right identity alone (k1 = 0, c != 0): still 144^64 k2^128 s^960: NO shell; the 'non-trivial map in the lower right quadrant' does nothing at this level. (iii) with the *zeta term (k1 != 0): zeros at s = k1 c / k2 (128-fold), s = k1^2 (768-fold), s = k1^2/144 (64-fold); with the first-order cancellation of C2, k2 = -k1/c', the first is s = -c c', independent of k1. k1 is the coefficient of the star in delta_2 (the constant multiplying *T in the obstruction); c c' is the identity-leg coefficient times that of its adjoint, which contains the relative weight of the inner products on zero-forms and one-forms; the complex does not fix k1, c or c' [inferred from reading the texts; no stated normalisation was found]. The only parameter-free number is the ratio 144 = (n-2)^2 between the two k1 zeros. (iv) LIMIT: these are zeros of a frozen-coefficient symbol at zero curvature and zero displacement. phase674 showed that the frozen shells of phase673 do not survive the exact reduction on the literal background (no exact shell structure there). Nothing here is a statement about a spectrum.");
}

// =====================================================================================================================
// G. verdict and record
// =====================================================================================================================
Statements.Fill(tables);
bool derivQualified = ((Dictionary<string, int>)tables["derivationDimensions"])["literalInSpanRiemannTypeImageRank"] > 0;
tables["qualificationOfTheDerivationConflict"] = derivQualified
    ? "FOUND: in the whole 16-dimensional span there are literal derivations that are NOT zero on Riemann-type curvature (the contraction commutators [g^a, F_aj] and its volume partner give the Ricci contraction). The conflict 'literal derivation versus the Einstein requirement' therefore holds (i) inside the gauge-perpendicular family, and (ii) in the whole span only if the Einstein requirement is read as proportionality to Ric - R g/2 In the whole span, if the requirement is read only as 'the Einstein tensor can be recovered', the two statements do not exclude each other (D4)."
    : "not found: every literal derivation of the whole span is zero on Riemann-type curvature.";
bool allPrior = rep.Checks.All(c => (bool)c["passed"]);
rep.Check("G1-what-the-requirements-select", allPrior, (string)tables["verdict"]);
rep.Check("G2-conflicts-among-the-author-s-statements-and-what-remains-our-choice", true, (string)tables["conflicts"] + " WHAT REMAINS OUR CHOICE: " + (string)tables["ourChoices"] + " UNRESOLVED: " + (string)tables["unresolved"]);
rep.Check("H1-failures-and-redefinitions-recorded", ((string[])tables["failuresOfTheExploration"]).Length >= 6 && ((string[])tables["failuresOfThisStudy"]).Length >= 1,
    "the failures and redefinitions of the exploration x678 (from its notes) are in 'failuresOfTheExploration'; this study's own are in 'failuresOfThisStudy'; disagreements and qualifications are in 'disagreementsWithTheExploration' and 'qualificationOfTheDerivationConflict': " + (string)tables["qualificationOfTheDerivationConflict"]);
int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
string status = !full ? "diagnostic-run-with-a-deliberate-error-not-recorded" : passed == total
    ? "lecture-desiderata-audit-complete-span-narrowed-to-a-two-dimensional-family-ratio-free-nilpotency-alone-selects-nothing-chirality-assignment-favours-eq-9-18"
    : "review-required-check-failures";
var summaryKeys = new[] { "verdict", "conflicts", "ourChoices", "unresolved", "labels", "disagreementsWithTheExploration", "qualificationOfTheDerivationConflict", "failuresOfTheExploration", "failuresOfThisStudy", "notAttempted", "inputFiles", "method", "desiderataTable", "derivationDimensions", "literalDerivationInSpanEinsteinCombinationInImage", "literalDerivationInSpanInjectiveOnRicci", "riemannTypeCoefficients", "tiedOperatorRealSolutionsBySign", "symbolRanksExact", "eq916ConsistentLabelConventions", "lectureFragmentsNotMachineChecked" };
Dictionary<string, object> Doc(Dictionary<string, object> t) => new()
{
    ["phaseId"] = "phase677-lecture-desiderata-operator-and-chirality-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = t,
    ["scope"] = "OUR analysis of requirements stated by the author in two lectures and of two equations printed in the draft, imposed on the operator span of phase632; pure algebra of the stated setting; frozen-symbol statements are statements about a constant-coefficient symbol at zero curvature and zero displacement; no measured value, no unit, no comparison with observation, nothing validated as a property of anything observed",
};
if (full)
{
    string outDir = Path.Combine(studyDir, "output"); Directory.CreateDirectory(outDir); var jo = new JsonSerializerOptions { WriteIndented = true };
    File.WriteAllText(Path.Combine(outDir, "lecture_desiderata_operator_and_chirality_audit.json"), JsonSerializer.Serialize(Doc(tables), jo));
    File.WriteAllText(Path.Combine(outDir, "lecture_desiderata_operator_and_chirality_audit_summary.json"), JsonSerializer.Serialize(Doc(tables.Where(kv => summaryKeys.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value)), jo));
}
else Console.WriteLine($"negative control {mutate}: failing checks: {string.Join(", ", rep.Checks.Where(c => !(bool)c["passed"]).Select(c => ((string)c["checkId"]).Split('-')[0]))}");
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB; worker threads at most {Report.Threads}");
return 0;
