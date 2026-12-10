using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Phase660;

// Phase660 - single 14-dimensional handedness: is the family number a net index, and what does the choice cost?
// OUR construction (a departure from the draft's full spinors). Exact integer / Gaussian-integer / rational arithmetic.
// Ranks are computed modulo a prime (an exact lower bound) and closed with a proved upper bound.

var sw = Stopwatch.StartNew();
var checks = new List<(string Id, bool Passed, string Detail)>();
void Check(string id, bool passed, string detail) { checks.Add((id, passed, detail)); Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}"); }
var full = new JsonObject();
var summary = new JsonObject();

var M = new Model();
var G = M.G;
string Hand(int e) => e > 0 ? "S+" : "S-";

// =====================================================================================================
// A. The Clifford algebra, the chirality operator, the real structure
// =====================================================================================================
{
    bool rel = true;
    for (int a = 0; a < 14; a++)
        for (int b = a; b < 14; b++)
        {
            int c = G[a].Mul(G[b]).Cmp(a == b ? M.Id : G[b].Mul(G[a]));
            rel &= a == b ? c == M.Eta[a] : c == -1;
        }
    Check("A1-clifford-relations", rel, "14 generators of Cl(7,7) on R^128: squares (+1)^7 (-1)^7, all distinct pairs anticommute");

    bool omegaSq = M.Omega.Mul(M.Omega).Cmp(M.Id) == 1;
    bool omegaPar = Enumerable.Range(0, SP.N).All(j => M.Omega.T[j] == j && M.Omega.S[j] == -M.Parity[j]);
    Check("A2-chirality-operator", omegaSq && omegaPar, "Omega = product of generators 0..13 is a real diagonal matrix, Omega^2 = +1, Omega = -(Fock parity); S+ := even Fock states has Omega = -1, S- has Omega = +1; 64 + 64");

    // every generator is an integer (real) matrix, so entrywise complex conjugation K is a real structure on S (x) C commuting with
    // every Clifford element and in particular with Omega: the half-spinors are real (Majorana-Weyl).
    bool anti = Enumerable.Range(0, 14).All(a => G[a].Mul(M.Omega).Cmp(M.Omega.Mul(G[a])) == -1);
    Check("A3-real-structure", omegaSq && anti, "all generators and Omega are real integer matrices: entrywise conjugation is a real structure commuting with Omega (Majorana-Weyl half-spinors of 64 real components exist); Omega anticommutes with every generator");

    int vol4sq = M.Vol4.Mul(M.Vol4).Cmp(M.Id), jsq = M.J.Mul(M.J).Cmp(M.Id), rel3 = M.Omega.Cmp(M.Vol4.Mul(M.J));
    bool jcomm = true;
    for (int a = 0; a < 14; a++)
    {
        bool normal = M.Normal.Contains(a);
        jcomm &= M.J.Mul(G[a]).Cmp(G[a].Mul(M.J)) == (normal ? -1 : 1);
        jcomm &= M.Vol4.Mul(G[a]).Cmp(G[a].Mul(M.Vol4)) == (normal ? 1 : -1);
    }
    Check("A4-base-and-fibre-volume-elements", vol4sq == -1 && jsq == -1 && rel3 != 0 && jcomm,
        $"base volume (e6 f4 f5 f6) squares to -1; fibre volume J (e0..e5 f0..f3, signature (6,4)) squares to -1; Omega = {(rel3 > 0 ? "+" : "-")} Vol4 J; J commutes with base generators and anticommutes with fibre generators (so it commutes with spin(1,3)+spin(6,4)), Vol4 the reverse. Both are REAL with square -1, so each acts as a complex structure: its +i and -i eigenspaces are exchanged by conjugation");
    full["omegaEqualsSignTimesVol4J"] = rel3;

    bool cart = true;
    for (int k = 0; k < 7; k++)
    {
        int sq = M.HM[k].Mul(M.HM[k]).Cmp(M.Id);
        cart &= sq == (M.HUnit[k] == 1 ? -1 : 1);
        bool tA = M.Tangent.Contains(M.HPair[k].A), tB = M.Tangent.Contains(M.HPair[k].B);
        cart &= tA == tB && (k < 5) == !tA;
        for (int l = k + 1; l < 7; l++) cart &= M.HM[k].Mul(M.HM[l]).Cmp(M.HM[l].Mul(M.HM[k])) == 1;
        for (int a = 0; a < 14; a++)
        {
            bool inPair = a == M.HPair[k].A || a == M.HPair[k].B;
            cart &= M.HM[k].Mul(G[a]).Cmp(G[a].Mul(M.HM[k])) == (inPair ? -1 : 1);
        }
    }
    Check("A5-adapted-cartan", cart, "seven commuting elements H_k (H0..H3 = e_i f_i boosts, H4 = i e4 e5 rotation: fibre; H5 = i f4 f5 rotation, H6 = e6 f6 boost: base), each squaring to +1 and lying in spin(1,3)+spin(6,4); H_k anticommutes with its own two generators and commutes with the other twelve, so the vector has weights +-e_k, each once");
}

// =====================================================================================================
// B. Weights of S+ and S- by exact projector traces; decomposition; reality type
// =====================================================================================================
var S = new Dictionary<int, Dictionary<long, long>>();   // keyed by Fock parity +1 (S+) / -1 (S-)
var sub = new WeylGroup(new[] { 0, 1, 2, 3, 4 }, new[] { 5, 6 });
string LorentzName(int a, int b) => (a, b) switch
{
    (0, 0) => "(0,0)", (1, 1) => "L(1/2,0)", (1, -1) => "R(0,1/2)", (3, 1) => "L32(1,1/2)", (3, -1) => "R32(1/2,1)", (2, 0) => "(1/2,1/2)",
    _ => $"so4hw({a},{b})/2"
};
string InternalName(int[] w) => string.Join(",", w.Take(5)) switch
{
    "0,0,0,0,0" => "1", "1,1,1,1,1" => "16", "1,1,1,1,-1" => "16bar", "3,1,1,1,1" => "144", "3,1,1,1,-1" => "144bar", "2,0,0,0,0" => "10",
    var s => $"so10hw({s})/2"
};
string IrrepName(int[] w) => $"{LorentzName(w[5], w[6])};{InternalName(w)}";
Dictionary<string, long> DecompSub(Dictionary<long, long> m) => sub.Decompose(m).ToDictionary(x => IrrepName(x.Hw), x => x.Mult);
JsonObject ToJson(Dictionary<string, long> d) { var o = new JsonObject(); foreach (var (k, v) in d.OrderBy(x => x.Key)) o[k] = v; return o; }
{
    // traces of all products of subsets of the Cartan elements, with and without Omega
    var trA = new GI[128]; var trAO = new GI[128];
    for (int A = 0; A < 128; A++)
    {
        var m = M.Id; int unit = 0;
        for (int k = 0; k < 7; k++) if ((A >> k & 1) == 1) { m = m.Mul(M.HM[k]); unit += M.HUnit[k]; }
        trA[A] = new GI(m.Trace(), 0).Unit(unit);
        trAO[A] = new GI(m.TraceMul(M.Omega), 0).Unit(unit);
    }
    bool integral = true;
    foreach (int par in new[] { 1, -1 })
    {
        int omega = -par;   // Omega eigenvalue on this Fock parity
        var ms = new Dictionary<long, long>();
        for (int sv = 0; sv < 128; sv++)
        {
            var s = Enumerable.Range(0, 7).Select(k => (sv >> k & 1) == 1 ? -1 : 1).ToArray();
            GI tot = new(0, 0);
            for (int A = 0; A < 128; A++)
            {
                int sg = 1;
                for (int k = 0; k < 7; k++) if ((A >> k & 1) == 1) sg *= s[k];
                tot += (trA[A] + trAO[A].Scale(omega)).Scale(sg);
            }
            integral &= tot.Im == 0 && tot.Re % 256 == 0 && tot.Re >= 0;
            if (tot.Re != 0) ms[Wt.Enc(s)] = tot.Re / 256;
        }
        S[par] = ms;
    }
    bool once = S.Values.All(ms => ms.Count == 64 && ms.Values.All(v => v == 1));
    Check("B1-weights-by-projector-traces", integral && once, "multiplicity of each of the 128 sign vectors in each Omega eigenspace = trace of prod_k (1 + s_k H_k)/2 * (1 -+ Omega)/2: every half-spinor has 64 weights, each once");

    // classify by chi4 = s5 s6 and chi10 = s0..s4
    var cls = new JsonObject();
    bool pat = true;
    foreach (int par in new[] { 1, -1 })
    {
        var cnt = new Dictionary<(int, int), int>();
        foreach (var key in S[par].Keys)
        {
            var w = Wt.Dec(key);
            var c = (w[5] * w[6], w[0] * w[1] * w[2] * w[3] * w[4]);
            cnt[c] = cnt.GetValueOrDefault(c) + 1;
        }
        pat &= cnt.Count == 2 && cnt.GetValueOrDefault((1, par)) == 32 && cnt.GetValueOrDefault((-1, -par)) == 32;
        cls[Hand(par)] = string.Join("; ", cnt.OrderByDescending(x => x.Key).Select(x => $"(chi4={x.Key.Item1}, chi10={x.Key.Item2}): {x.Value}"));
    }
    var dP = DecompSub(S[1]); var dM = DecompSub(S[-1]);
    bool dec = dP.Count == 2 && dP.GetValueOrDefault("L(1/2,0);16") == 1 && dP.GetValueOrDefault("R(0,1/2);16bar") == 1
            && dM.Count == 2 && dM.GetValueOrDefault("L(1/2,0);16bar") == 1 && dM.GetValueOrDefault("R(0,1/2);16") == 1;
    Check("B2-half-spinor-decomposition", pat && dec, "CONFIRMED: S+ = (L;16) + (R;16bar), S- = (L;16bar) + (R;16) under spin(1,3)+spin(6,4) (Weyl alternating sum, dimension 64 = 2*16 + 2*16 each). L := H5 H6 = +1, 16 := H0..H4 = +1 (even number of minus signs), S+ := even Fock = Omega -1; the labels are conventions, the pairing 'one four-dimensional chirality with one internal half-spinor, the other with the other' is not");
    full["halfSpinorClasses"] = cls;
    full["halfSpinorDecomposition"] = new JsonObject { ["S+"] = ToJson(dP), ["S-"] = ToJson(dM) };

    // labels as matrices
    int c4 = M.HM[5].Mul(M.HM[6]).Cmp(M.Vol4);
    int c10 = M.Prod(M.HM[0], M.HM[1], M.HM[2], M.HM[3], M.HM[4]).Cmp(M.J);
    // conjugation: H4 and H5 are i times real matrices, the other five are real. The conjugate representation of the REAL algebra
    // therefore has s4 and s5 reversed.
    bool conj = true;
    foreach (int par in new[] { 1, -1 })
        foreach (var key in S[par].Keys)
        {
            var w = Wt.Dec(key); w[4] = -w[4]; w[5] = -w[5];
            conj &= S[par].ContainsKey(Wt.Enc(w));
        }
    Check("B3-reality-type", c4 != 0 && c10 != 0 && conj,
        $"chi4 = H5 H6 = {(c4 > 0 ? "+" : "-")} i Vol4 and chi10 = H0..H4 = {(c10 > 0 ? "+" : "-")} i J, with Vol4 and J real: complex conjugation reverses chi4 and chi10 separately (it reverses exactly s4 and s5). So for Spin(6,4) the 16 and the 16bar are complex conjugates of each other (COMPLEX type, neither real nor quaternionic), L and R likewise, and conj(L;16) = (R;16bar): each real half-spinor is self-conjugate as it must be");
    summary["realSPlusRealComponents"] = 64;
    summary["weylFamiliesPerRealSPlus"] = 1;
    summary["weylFamiliesPerComplexSPlus"] = 2;
    Check("B4-family-count-per-half-spinor", dec && conj, "a REAL S+ (64 real components) is exactly ONE four-dimensional Weyl multiplet (L;16) [16 complex two-component spinors = 64 real]; its (R;16bar) part is the conjugate, not a second field. A COMPLEX S+ (128 real components) is TWO Weyl multiplets of type (L;16): the (L;16) part and the conjugate of the independent (R;16bar) part");
}

// =====================================================================================================
// C. Invariant bilinears; where the vector sits
// =====================================================================================================
var d7 = new WeylGroup(new[] { 0, 1, 2, 3, 4, 5, 6 });
string D7Name(int[] w)
{
    if (w.All(x => System.Math.Abs(x) == 1)) return w[6] > 0 ? "S+(64)" : "S-(64)";
    int k = w.Count(x => x == 2 || x == -2);
    if (w.All(x => x == 0 || x == 2 || x == -2) && w.Take(k).All(x => System.Math.Abs(x) == 2))
        return k == 7 ? (w[6] > 0 ? "Lambda7+" : "Lambda7-") : $"Lambda{k}";
    return "hw(" + string.Join(",", w) + ")/2";
}
Dictionary<string, long> DecompD7(Dictionary<long, long> m) => d7.Decompose(m).ToDictionary(x => $"{D7Name(x.Hw)}[{x.Dim}]", x => x.Mult);
{
    bool cOk = Enumerable.Range(0, 14).All(a => M.C.Mul(G[a]).Cmp(G[a].Transpose().Mul(M.C)) == 1)
            && M.C.Transpose().Cmp(M.C) == -1 && M.C.ParityType() == -1;
    var CO = M.C.Mul(M.Omega);
    bool coOk = Enumerable.Range(0, 14).All(a => CO.Mul(G[a]).Cmp(G[a].Transpose().Mul(CO)) == -1)
            && CO.Transpose().Cmp(CO) == 1 && CO.ParityType() == -1;

    // scan all 2^14 monomials
    var mono = new SP[1 << 14];
    mono[0] = M.Id;
    for (int i = 1; i < mono.Length; i++) { int low = BitOperations.TrailingZeroCount(i); mono[i] = G[low].Mul(mono[i & (i - 1)]); }
    var biv = Enumerable.Range(0, 13).Select(a => G[a].Mul(G[a + 1])).ToArray();
    var commutant = new List<int>();
    bool traceless = true;
    var symByDeg = new int[15]; var parByDeg = new int[15]; bool uniform = true;
    for (int i = 0; i < mono.Length; i++)
    {
        var m = mono[i];
        if (biv.All(b => b.Mul(m).Cmp(m.Mul(b)) == 1)) commutant.Add(i);
        if (i != 0) traceless &= m.Trace() == 0;
        int k = BitOperations.PopCount((uint)i);
        var cm = M.C.Mul(m);
        int sym = cm.Transpose().Cmp(cm), par = cm.ParityType();
        if (symByDeg[k] == 0) { symByDeg[k] = sym; parByDeg[k] = par; }
        uniform &= sym != 0 && symByDeg[k] == sym && parByDeg[k] == par;
    }
    bool comm2 = commutant.Count == 2 && commutant.Contains(0) && commutant.Contains((1 << 14) - 1);
    Check("C1-invariant-bilinears", cOk && coOk && comm2 && traceless,
        "C = e0..e6 satisfies C Gamma_a = Gamma_a^T C and is ANTIsymmetric; C Omega is SYMMETRIC with C Omega Gamma_a = -Gamma_a^T C Omega. Of the 16384 Clifford monomials (a basis of the 128 x 128 matrices; all but the identity traceless) exactly two commute with spin(7,7): 1 and Omega. So the invariant bilinears on S are spanned by C and C Omega, and BOTH exchange the Fock parities: they pair S+ only with S-. There is NO Spin(7,7)-invariant bilinear (mass-type term) on a single handedness");

    long Binom(int n, int k) { long r = 1; for (int i = 1; i <= k; i++) r = r * (n - i + 1) / i; return r; }
    long sym2 = 0, alt2 = 0, cross = 0;
    var degTable = new JsonArray();
    for (int k = 0; k <= 14; k++)
    {
        bool same = parByDeg[k] == 1;
        if (same) { if (symByDeg[k] == 1) sym2 += Binom(14, k); else alt2 += Binom(14, k); } else cross += Binom(14, k);
        degTable.Add(new JsonObject { ["degree"] = k, ["count"] = Binom(14, k), ["pairs"] = same ? "same handedness" : "opposite handedness", ["symmetryOfCGamma"] = symByDeg[k] == 1 ? "symmetric" : "antisymmetric" });
    }
    full["bilinearsByFormDegree"] = degTable;
    bool vecAnti = symByDeg[1] == -1 && parByDeg[1] == 1;
    bool counts = uniform && sym2 / 2 == 2080 && alt2 / 2 == 2016 && cross / 2 == 4096
        && symByDeg[3] == 1 && symByDeg[5] == -1 && symByDeg[7] == 1 && Enumerable.Range(0, 8).All(k => (parByDeg[2 * k] == -1) && (k == 7 || parByDeg[2 * k + 1] == 1));
    Check("C2-vector-in-antisymmetric-square", vecAnti && counts,
        "psi^T C Gamma_I chi pairs equal handedness exactly for odd form degree. C Gamma_a is ANTIsymmetric for all 14 a: the vector lies in Lambda^2 S+. Degrees 1, 5 (9, 13) antisymmetric, 3, 7 (11) symmetric; with k and 14-k identified on a half-spinor: Lambda^2 S+ = 14 + 2002 = 2016, Sym^2 S+ = 364 + 1716 = 2080, S+ (x) S- = 1 + 91 + 1001 + 3003 = 4096");

    // the same by characters (independent of the matrices beyond the weights)
    var symD = DecompD7(Wt.Sym2(S[1])); var altD = DecompD7(Wt.Alt2(S[1])); var crossD = DecompD7(Wt.Tensor(S[1], S[-1]));
    full["tensorSquares"] = new JsonObject { ["Sym2(S+)"] = ToJson(symD), ["Lambda2(S+)"] = ToJson(altD), ["S+ (x) S-"] = ToJson(crossD) };
    bool chars = altD.Count == 2 && altD.GetValueOrDefault("Lambda1[14]") == 1 && altD.GetValueOrDefault("Lambda5[2002]") == 1
        && symD.Count == 2 && symD.GetValueOrDefault("Lambda3[364]") == 1 && symD.Keys.Any(k => k.StartsWith("Lambda7") && k.EndsWith("[1716]"))
        && crossD.Count == 4 && crossD.GetValueOrDefault("Lambda0[1]") == 1 && crossD.GetValueOrDefault("Lambda2[91]") == 1 && crossD.GetValueOrDefault("Lambda4[1001]") == 1 && crossD.GetValueOrDefault("Lambda6[3003]") == 1;
    Check("C3-tensor-squares-by-characters", chars, "Weyl alternating sum over the 322560 elements of W(D7): Lambda^2 S+ = " + string.Join(" + ", altD.Keys) + "; Sym^2 S+ = " + string.Join(" + ", symD.Keys) + "; S+ (x) S- = " + string.Join(" + ", crossD.Keys));

    // residual symmetry only
    var zero = new int[7]; var vec4 = new[] { 0, 0, 0, 0, 0, 2, 0 };
    long trivSym = sub.Mult(Wt.Sym2(S[1]), zero), trivAlt = sub.Mult(Wt.Alt2(S[1]), zero);
    long vecSym = sub.Mult(Wt.Sym2(S[1]), vec4), vecAlt = sub.Mult(Wt.Alt2(S[1]), vec4);
    Check("C4-residual-symmetry-bilinears", trivSym == 0 && trivAlt == 0 && vecSym == 1 && vecAlt == 1,
        $"under spin(1,3)+spin(6,4) only: S+ (x) S+ contains the trivial representation {trivSym + trivAlt} times (no mass-type term on one handedness even after the symmetry is reduced this far) and the base vector (1/2,1/2;1) once in Sym^2 and once in Lambda^2");
    summary["invariantMassTermOnSingleHandedness"] = false;
    summary["vectorLiesIn"] = "Lambda^2 S+ (antisymmetric)";
}

// =====================================================================================================
// D. Kinetic terms and the blocks of the draft-type operator
// =====================================================================================================
var words = new Words(M);
var selCache = new Dictionary<(int, int), (int[] Map, int Count)>();
(int[] Map, int Count) Sel(int en, int ez) { if (!selCache.TryGetValue((en, ez), out var v)) selCache[(en, ez)] = v = BlockForm.Select(M, en, ez); return v; }
var wordFlags = new Dictionary<string, (bool[,] Block, bool[] Sym, bool[] Anti, bool SameField)>();
{
    // (i) explicit kinetic matrices of a spinor
    bool allAnti = Enumerable.Range(0, 14).All(a => { var k = M.C.Mul(G[a]); return k.Transpose().Cmp(k) == -1 && k.ParityType() == 1; });
    bool jKin = true;
    for (int a = 0; a < 14; a++)
    {
        var k = M.Prod(M.C, G[a], M.J);
        jKin &= k.ParityType() == 1 && k.Transpose().Cmp(k) == (M.Tangent.Contains(a) ? 1 : -1);
    }
    // signature of the symmetric signed permutation C Gamma_time J on S+
    var kt = M.Prod(M.C, G[6], M.J);
    int pos = 0, neg = 0;
    for (int j = 0; j < SP.N; j++)
    {
        if (M.Parity[j] != 1) continue;
        if (kt.T[j] == j) { if (kt.S[j] > 0) pos++; else neg++; }
        else if (kt.T[j] > j) { pos++; neg++; }   // a symmetric 2-cycle +-(e_j e_k^T + e_k e_j^T) has eigenvalues +1 and -1
    }
    Check("D1-no-covariant-kinetic-term-for-one-real-half-spinor", allAnti,
        "for anticommuting fields psi^T M d psi equals psi^T M^T d psi up to a total derivative, so only the SYMMETRIC part of M survives. C Gamma_a restricted to S+ is antisymmetric for every a (and it is the only invariant vector bilinear, C3): the Spin(7,7)-covariant first-order term of ONE real S+ vanishes identically. Two real copies with an antisymmetric pairing (= one complex S+ with the Hermitian form i psi^dagger C Gamma^a d_a psi) are needed; i times a non-singular real antisymmetric 64 x 64 matrix has signature (32,32)");
    Check("D2-base-only-kinetic-term-for-one-real-half-spinor", jKin && pos == 32 && neg == 32,
        $"with only spin(1,3)+spin(6,4) there is a second vector bilinear (C4): C Gamma_a J, J the real fibre volume element. It is SYMMETRIC for the 4 base directions and ANTIsymmetric for the 10 fibre directions. So one real S+ has a first-order term with base derivatives only (the usual four-dimensional Weyl term of (L;16)), not 14-covariant, and none with fibre derivatives. The time form C Gamma_t J on S+ has signature ({pos},{neg}): indefinite, as for any invariant form of the non-compact internal group");

    // (ii) flags of every free word
    foreach (var id in Words.KineticIds.Concat(Words.MassIds))
    {
        bool kin = id.StartsWith("k_");
        var forms = kin ? Enumerable.Range(0, 14).Select(d => words.Kinetic(id, d)).ToArray() : new[] { words.Mass(id) };
        bool same = !id.Contains("nz");
        var block = new bool[2, 2]; var sym = new bool[2]; var anti = new bool[2];
        foreach (var f in forms)
            for (int l = 0; l < 2; l++)
                for (int r = 0; r < 2; r++)
                {
                    int el = l == 0 ? 1 : -1, er = r == 0 ? 1 : -1;
                    var sp = f.Sparse(Sel(el, el).Map, Sel(er, er).Map);
                    if (sp.Count > 0) block[l, r] = true;
                    if (same && l == r) { sym[l] |= BlockForm.PartNonZero(sp, 1); anti[l] |= BlockForm.PartNonZero(sp, -1); }
                }
        wordFlags[id] = (block, sym, anti, same);
    }
    var tab = new JsonArray();
    foreach (var (id, fl) in wordFlags)
        tab.Add(new JsonObject
        {
            ["word"] = id, ["text"] = Words.Text[id],
            ["nonZeroEqualHandedness"] = fl.Block[0, 0] || fl.Block[1, 1], ["nonZeroOppositeHandedness"] = fl.Block[0, 1] || fl.Block[1, 0],
            ["sameField"] = fl.SameField,
            ["symmetricPartOnOneHandedness"] = fl.SameField ? fl.Sym[0] : null, ["antisymmetricPartOnOneHandedness"] = fl.SameField ? fl.Anti[0] : null,
        });
    full["freeWordTable"] = tab;
    bool mirror = wordFlags.Values.All(f => f.Block[0, 0] == f.Block[1, 1] && f.Block[0, 1] == f.Block[1, 0] && f.Sym[0] == f.Sym[1] && f.Anti[0] == f.Anti[1]);
    bool eq(string id) => wordFlags[id].Block[0, 0] && !wordFlags[id].Block[0, 1];
    bool op(string id) => !wordFlags[id].Block[0, 0] && wordFlags[id].Block[0, 1];
    bool parityRule = eq("k_nn") && op("k_nz1") && op("k_nz2") && eq("k_zz1") && eq("k_zz2") && eq("k_zz3") && eq("k_zz4") && eq("k_rs")
                   && op("m_nn") && eq("m_nz") && op("m_zz1") && op("m_zz2");
    Check("D3-block-selection-rules", mirror && parityRule,
        "first-order: nu-nu and zeta-zeta words need EQUAL handedness, the nu-zeta derivative words (nu C d.zeta, nu C Gamma Gamma d zeta) need OPPOSITE handedness. Zeroth-order: nu C nu and both zeta-zeta words need OPPOSITE handedness; the algebraic word nu C Gamma^a zeta_a needs EQUAL handedness. Identical under exchange of the two handednesses");

    // (iii) completeness by characters: number of invariants
    var V = new Dictionary<long, long>();
    for (int k = 0; k < 7; k++) foreach (int sg in new[] { 2, -2 }) { var w = new int[7]; w[k] = sg; V[Wt.Enc(w)] = 1; }
    var zero = new int[7];
    var VV = Wt.Tensor(V, V); var VVV = Wt.Tensor(VV, V);
    var pp = Wt.Tensor(S[1], S[1]); var pm = Wt.Tensor(S[1], S[-1]);
    long[] eqCount = { d7.Mult(pp, zero), d7.Mult(Wt.Tensor(V, pp), zero), d7.Mult(Wt.Tensor(VV, pp), zero), d7.Mult(Wt.Tensor(VVV, pp), zero) };
    long[] opCount = { d7.Mult(pm, zero), d7.Mult(Wt.Tensor(V, pm), zero), d7.Mult(Wt.Tensor(VV, pm), zero), d7.Mult(Wt.Tensor(VVV, pm), zero) };
    full["invariantCountsVectorPowerTimesSpinorPair"] = new JsonObject { ["equalHandedness_V0_V1_V2_V3"] = new JsonArray(eqCount.Select(x => (JsonNode)x).ToArray()), ["oppositeHandedness_V0_V1_V2_V3"] = new JsonArray(opCount.Select(x => (JsonNode)x).ToArray()) };
    Check("D4-invariant-counts-by-characters", eqCount.SequenceEqual(new long[] { 0, 1, 0, 4 }) && opCount.SequenceEqual(new long[] { 1, 0, 2, 0 }),
        $"number of Spin(7,7) invariants in V^k (x) S_a (x) S_b, k = 0..3: equal handedness {string.Join(",", eqCount)}; opposite {string.Join(",", opCount)}. So the word list is complete: mass nu-nu 0/1, [nu-nu derivative and nu-zeta algebraic] 1/0, [nu-zeta derivative and zeta-zeta mass] 0/2, zeta-zeta derivative 4/0 (spanned by k_zz1, k_zz2, k_zz3, k_zz4; the Rarita-Schwinger word lies in their span)");

    bool nnDead = !wordFlags["k_nn"].Sym[0] && wordFlags["k_nn"].Anti[0];
    bool zz1Dead = !wordFlags["k_zz1"].Sym[0], zz4Dead = !wordFlags["k_zz4"].Sym[0], rsDead = !wordFlags["k_rs"].Sym[0];
    bool zz2Sym = wordFlags["k_zz2"].Sym[0], zz3Sym = wordFlags["k_zz3"].Sym[0];
    // k_zz2 + k_zz3 antisymmetric, k_zz2 - k_zz3 symmetric?
    bool plusSym = false, minusSym = false;
    for (int d = 0; d < 14; d++)
    {
        var a = words.Kinetic("k_zz2", d); var b = words.Kinetic("k_zz3", d);
        var plus = new BlockForm().AddScaled(a, 1).AddScaled(b, 1).Sparse(Sel(1, 1).Map, Sel(1, 1).Map);
        var minus = new BlockForm().AddScaled(a, 1).AddScaled(b, -1).Sparse(Sel(1, 1).Map, Sel(1, 1).Map);
        plusSym |= BlockForm.PartNonZero(plus, 1);
        minusSym |= BlockForm.PartNonZero(minus, 1);
    }
    full["realOneFormSpinorFirstOrderSymmetricParts"] = new JsonObject { ["k_zz1"] = !zz1Dead, ["k_zz4"] = !zz4Dead, ["k_rs"] = !rsDead, ["k_zz2"] = zz2Sym, ["k_zz3"] = zz3Sym, ["k_zz2+k_zz3"] = plusSym, ["k_zz2-k_zz3"] = minusSym };
    Check("D5-real-one-form-spinor-first-order-terms", nnDead && zz1Dead && zz4Dead && rsDead && !plusSym && minusSym,
        "one REAL handedness of the one-form spinor: the Dirac-type word k_zz1, the triple-gamma word k_zz4, the Rarita-Schwinger word and k_zz2 + k_zz3 are antisymmetric and vanish; exactly ONE of the four invariants survives, k_zz2 - k_zz3 = 2 (Gamma.zeta)^T C (d.zeta), which pairs the gamma-trace with the divergence only. (This REFUTES the part of prediction P6 that said every such term vanishes.)");
}

// ranks of generic first-order symbols
var rankTable = new JsonArray();
var rankResult = new Dictionary<(int, int, bool), int>();
{
    long[] p = { 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37, 41, 43, 47 };
    string[] ids = { "k_nn", "k_nz1", "k_nz2", "k_zz1", "k_zz2", "k_zz3", "k_zz4" };
    long[] ca = { 2, 3, 5, 7, 11, 13, 17 }, cb = { 19, 23, 29, 31, 37, 41, 43 };
    const long P = 998244353;                      // = 1 mod 4
    long I = ModRank.PowMod(3, (P - 1) / 4, P);    // a square root of -1 mod P
    if ((long)((Int128)I * I % P) != P - 1) throw new InvalidOperationException("sqrt(-1) mod P");
    var jobs = new List<(int En, int Ez, bool Cplx)>();
    foreach (int en in new[] { 1, -1 }) foreach (int ez in new[] { 1, -1 }) foreach (bool c in new[] { false, true }) jobs.Add((en, ez, c));
    var results = new int[jobs.Count];
    Sel(1, 1); Sel(1, -1); Sel(-1, 1); Sel(-1, -1);
    Parallel.For(0, jobs.Count, new ParallelOptions { MaxDegreeOfParallelism = 4 }, q =>
    {
        var (en, ez, cplx) = jobs[q];
        var (map, n) = selCache[(en, ez)];
        var a = new long[n, n];
        for (int w = 0; w < ids.Length; w++)
            for (int d = 0; d < 14; d++)
            {
                var sp = words.Kinetic(ids[w], d).Sparse(map, map);
                foreach (var (key, v) in sp)
                {
                    int r = (int)(key / 4096), c = (int)(key % 4096);
                    long x = ((v * p[d]) % P + P) % P;
                    // real anticommuting fields: symmetric part.   complex fields: ca (B + B^T) + i cb (B - B^T), Hermitian
                    long s1 = cplx ? (long)((Int128)x * ((ca[w] + (long)((Int128)I * cb[w] % P)) % P) % P) : (long)((Int128)x * ca[w] % P);
                    long s2 = cplx ? (long)((Int128)x * (((ca[w] - (long)((Int128)I * cb[w] % P)) % P + P) % P) % P) : s1;
                    a[r, c] = (a[r, c] + s1) % P;
                    a[c, r] = (a[c, r] + s2) % P;
                }
            }
        results[q] = ModRank.Rank(a, P);
    });
    for (int q = 0; q < jobs.Count; q++)
    {
        rankResult[(jobs[q].En, jobs[q].Ez, jobs[q].Cplx)] = results[q];
        rankTable.Add(new JsonObject { ["nu"] = Hand(jobs[q].En), ["zeta"] = Hand(jobs[q].Ez), ["fields"] = jobs[q].Cplx ? "complex" : "real", ["components"] = 960, ["rankModPrimeOfGenericFirstOrderSymbol"] = results[q] });
    }
    full["firstOrderSymbolRanks"] = rankTable;
    int rOpp = rankResult[(1, -1, false)], rEq = rankResult[(1, 1, false)];
    bool realDeg = rOpp == rankResult[(-1, 1, false)] && rEq == rankResult[(-1, -1, false)] && rOpp == 128 && rEq == 128;
    Check("D6-real-single-handed-content-is-degenerate", realDeg,
        $"generic combination of all invariant first-order words at a generic momentum, REAL anticommuting fields, 960 components: rank {rOpp} for opposite handedness (nu+, zeta-) and {rEq} for equal handedness (nu+, zeta+) [rank mod 998244353 is a lower bound; upper bound 128 proved: with chi = Gamma.zeta and delta = p.zeta the form is (b nu + c chi)^T (C delta + (a/b) C pslash chi) for opposite handedness, since chi^T C pslash chi vanishes, and c chi^T C delta for equal handedness; so the rank is exactly 128]. {960 - 128} of 960 real components have no first-order term at all: no 14-covariant real single-handed theory with a propagating one-form spinor exists in this word family");
    int cOpp = rankResult[(1, -1, true)], cEq = rankResult[(1, 1, true)];
    Check("D7-complex-single-handed-content-first-order-rank", cOpp == rankResult[(-1, 1, true)] && cEq == rankResult[(-1, -1, true)] && cOpp > rOpp && cEq > rEq,
        $"same with COMPLEX fields and a generic Hermitian combination: rank {cOpp} of 960 (opposite handedness) and {cEq} of 960 (equal handedness) [mod-prime lower bound; exact when equal to 960]. Rank says nothing about the signs of the residues (health): not examined here");
    summary["firstOrderRankRealOpposite"] = rOpp; summary["firstOrderRankRealEqual"] = rEq;
    summary["firstOrderRankComplexOpposite"] = cOpp; summary["firstOrderRankComplexEqual"] = cEq;
}

// =====================================================================================================
// E. The net family index
// =====================================================================================================
var net = new Dictionary<string, (long Half16, long Half144, long ThreeHalf16)>();
var pieceDec = new Dictionary<string, Dictionary<string, long>>();
{
    var V4 = new Dictionary<long, long>(); var V10 = new Dictionary<long, long>();
    for (int k = 0; k < 7; k++) foreach (int sg in new[] { 2, -2 }) { var w = new int[7]; w[k] = sg; (k < 5 ? V10 : V4)[Wt.Enc(w)] = 1; }
    foreach (int par in new[] { 1, -1 })
    {
        string h = par > 0 ? "+" : "-";
        pieceDec["nu" + h] = DecompSub(S[par]);
        pieceDec["zeta" + h + ":base-index"] = DecompSub(Wt.Tensor(V4, S[par]));
        pieceDec["zeta" + h + ":fibre-index"] = DecompSub(Wt.Tensor(V10, S[par]));
        pieceDec["zeta" + h] = DecompSub(Wt.Tensor(Wt.Sum(V4, V10), S[par]));
    }
    (long, long, long) Net(Dictionary<string, long> d) => (
        d.GetValueOrDefault("L(1/2,0);16") - d.GetValueOrDefault("L(1/2,0);16bar"),
        d.GetValueOrDefault("L(1/2,0);144") - d.GetValueOrDefault("L(1/2,0);144bar"),
        d.GetValueOrDefault("L32(1,1/2);16") - d.GetValueOrDefault("L32(1,1/2);16bar"));
    var known = new HashSet<string> { "L(1/2,0);16", "L(1/2,0);16bar", "R(0,1/2);16", "R(0,1/2);16bar", "L(1/2,0);144", "L(1/2,0);144bar", "R(0,1/2);144", "R(0,1/2);144bar", "L32(1,1/2);16", "L32(1,1/2);16bar", "R32(1/2,1);16", "R32(1/2,1);16bar" };
    bool onlyKnown = true, conjSym = true;
    var pj = new JsonObject();
    foreach (var (name, d) in pieceDec)
    {
        onlyKnown &= d.Keys.All(known.Contains);
        // self-conjugacy of every real piece: (L;R) <-> (R;Rbar)
        foreach (var (k, v) in d)
        {
            var parts = k.Split(';');
            string lc = parts[0] switch { "L(1/2,0)" => "R(0,1/2)", "R(0,1/2)" => "L(1/2,0)", "L32(1,1/2)" => "R32(1/2,1)", _ => "L32(1,1/2)" };
            string ic = parts[1].EndsWith("bar") ? parts[1][..^3] : parts[1] + "bar";
            conjSym &= d.GetValueOrDefault(lc + ";" + ic) == v;
        }
        net[name] = Net(d);
        pj[name] = ToJson(d);
    }
    full["restrictedContent"] = pj;
    bool dims = Wt.Count(Wt.Tensor(V4, S[1])) == 256 && Wt.Count(Wt.Tensor(V10, S[1])) == 640;
    Check("E1-restricted-content", onlyKnown && conjSym && dims,
        "content of each real piece under spin(1,3)+spin(6,4) (dimension totals 64, 256, 640 enforced): only spin-1/2 with 16, 16bar, 144, 144bar and spin-3/2 with 16, 16bar occur; every piece is self-conjugate ((L;R) with (R;Rbar)), as a real field must be. zeta+ = base-index part [(R;16) + (L32;16) + conj] + fibre-index part [(L;16bar) + (L;144) + conj]");

    bool tableOk = net["nu+"] == (1, 0, 0) && net["nu-"] == (-1, 0, 0) && net["zeta+"] == (-2, 1, 1) && net["zeta-"] == (2, -1, -1);
    var nt = new JsonArray();
    foreach (var name in new[] { "nu+", "nu-", "zeta+:base-index", "zeta+:fibre-index", "zeta+", "zeta-:base-index", "zeta-:fibre-index", "zeta-" })
        nt.Add(new JsonObject { ["piece"] = name, ["netSpinHalf16"] = net[name].Half16, ["netSpinHalf144"] = net[name].Half144, ["netSpinThreeHalves16"] = net[name].ThreeHalf16 });
    summary["netIndexPerRealPiece"] = nt;
    Check("E2-net-index-per-piece", tableOk,
        $"net numbers per REAL field, n(R) = #(L;R) - #(L;Rbar): nu+ {net["nu+"]}, nu- {net["nu-"]}, zeta+ {net["zeta+"]}, zeta- {net["zeta-"]} as (spin-1/2 16, spin-1/2 144, spin-3/2 16). A complex field doubles every entry");

    var at = new JsonArray();
    var sums = new Dictionary<(int, int), long>(); var diffs = new Dictionary<(int, int), long>();
    bool signRule = true, odd = true;
    foreach (int en in new[] { 1, -1 })
        foreach (int ez in new[] { 1, -1 })
        {
            var n = net["nu" + (en > 0 ? "+" : "-")]; var z = net["zeta" + (ez > 0 ? "+" : "-")];
            long sum = n.Half16 + z.Half16, diff = z.Half16 - n.Half16;
            sums[(en, ez)] = sum; diffs[(en, ez)] = diff;
            foreach (long v in new[] { sum, diff })
            {
                odd &= System.Math.Abs(v) is 1 or 3;
                signRule &= System.Math.Sign(v) == -System.Math.Sign(z.ThreeHalf16) && System.Math.Sign(v) == -System.Math.Sign(z.Half144);
            }
            at.Add(new JsonObject
            {
                ["nu"] = Hand(en), ["zeta"] = Hand(ez),
                ["netSpinHalf16_sumCounting"] = sum, ["netSpinHalf16_oneFormMinusZeroFormCounting"] = diff,
                ["netSpinHalf16_sum_complexFields"] = 2 * sum, ["netSpinHalf16_difference_complexFields"] = 2 * diff,
                ["netSpinHalf144"] = z.Half144, ["netSpinThreeHalves16"] = z.ThreeHalf16,
                ["derivativeCrossTermExists"] = en != ez, ["algebraicCrossTermExists"] = en == ez,
            });
        }
    summary["familyIndexByAssignmentAndCounting"] = at;
    bool famOk = sums[(1, 1)] == -1 && sums[(1, -1)] == 3 && sums[(-1, 1)] == -3 && sums[(-1, -1)] == 1
              && diffs[(1, 1)] == -3 && diffs[(1, -1)] == 1 && diffs[(-1, 1)] == -1 && diffs[(-1, -1)] == 3;
    Check("E3-family-integers", famOk,
        "net spin-1/2 16 number per real field, (nu, zeta) handedness: SUM counting (++) -1, (+-) +3, (-+) -3, (--) +1; ONE-FORM-MINUS-ZERO-FORM counting (++) -3, (+-) +1, (-+) -1, (--) +3. With the derivative cross term present (opposite handedness) and both fields physical: 3. With zeta = d(nu)-type gauge complex Omega^0(S) -> Omega^1(S) (equal handedness, d preserves handedness): 3 in absolute value. The other two pairings give 1");
    Check("E4-no-counting-and-assignment-independent-integer", famOk && odd && signRule,
        "NEGATIVE: the eight values are {+-1, +-3}; no single integer survives both the choice of counting and the choice of assignment. What is common to all eight: the number is odd, never 0; its sign is opposite to the net spin-3/2 16 number (+-1) and to the net 144 number (+-1), which cannot be removed inside one handedness. The equality 'sum on opposite handedness = difference on equal handedness' is the identity n(nu-) = -n(nu+), not an independent agreement");

    // controls
    bool fullZero = true;
    foreach (var f in new[] { "nu", "zeta" })
    {
        var a = net[f + "+"]; var b = net[f + "-"];
        fullZero &= a.Half16 + b.Half16 == 0 && a.Half144 + b.Half144 == 0 && a.ThreeHalf16 + b.ThreeHalf16 == 0;
    }
    Check("E5-control-full-spinors-net-zero", fullZero, "the draft's full spinors (both handednesses of nu and of zeta): net 0 in every sector, reproducing phase656's self-conjugacy");
    var halfA = new Dictionary<string, long>();
    foreach (var src in new[] { "nu+", "zeta-" }) foreach (var (k, v) in pieceDec[src]) halfA[k] = halfA.GetValueOrDefault(k) + v;
    bool p645 = halfA.GetValueOrDefault("L(1/2,0);16") == 3 && halfA.GetValueOrDefault("L(1/2,0);16bar") == 0 && halfA.GetValueOrDefault("L32(1,1/2);16bar") == 1 && halfA.GetValueOrDefault("L(1/2,0);144bar") == 1 && halfA.Values.Sum() == 10;
    Check("E6-control-phase645-three-copies", p645, "phase645's selected half (nu in S+, zeta in S-): gross multiplicity of (L;16) at spin 1/2 is 3 (zero-form, base trace, fibre trace) with no (L;16bar) at spin 1/2, plus (L32;16bar) and (L;144bar); here that gross 3 coincides with the net spin-1/2 number of that assignment, and the two accompanying net-chiral sectors remain");
    full["phase645HalfA"] = ToJson(halfA);
    // the 14-dimensional split of the one-form spinor: gamma-trace spinor + irreducible remainder
    var V14 = Wt.Sum(V4, V10);
    var z14 = DecompD7(Wt.Tensor(V14, S[-1]));
    full["oneFormSpinorUnderSpin77"] = ToJson(z14);
    bool split = z14.Count == 2 && z14.GetValueOrDefault("S+(64)[64]") == 1 && z14.Any(x => x.Key.EndsWith("[832]") && x.Value == 1);
    var rem = (net["zeta-"].Half16 - net["nu+"].Half16, net["zeta-"].Half144, net["zeta-"].ThreeHalf16);
    Check("E7-fourteen-dimensional-split-of-the-one-form-spinor", split && rem == (1, -1, -1),
        $"under Spin(7,7): Lambda^1 (x) S- = {string.Join(" + ", z14.Keys)}. The gamma-trace part is a copy of S+ (net (1,0,0)); the irreducible 832 carries net {rem}: one further spin-1/2 16, one spin-3/2 16bar-type and one 144bar-type multiplet. So the sum-counting 3 of (nu+, zeta-) is 1 (zero-form) + 1 (gamma-trace) + 1 (inside the 14-dimensionally irreducible remainder, inseparable from its spin-3/2 and 144-type partners)");
}

// =====================================================================================================
// F. Anomaly-type traces
// =====================================================================================================
{
    // projector term lists
    List<(SP Q, int U, int Sg)> Proj(params (SP M, int U, int Sign)[] f)
    {
        var l = new List<(SP, int, int)>();
        for (int mask = 0; mask < 1 << f.Length; mask++)
        {
            var q = M.Id; int u = 0, sg = 1;
            for (int i = 0; i < f.Length; i++) if ((mask >> i & 1) == 1) { q = q.Mul(f[i].M); u += f[i].U; sg *= f[i].Sign; }
            l.Add((q, u, sg));
        }
        return l;
    }
    GI Tr(List<(SP Q, int U, int Sg)> proj, SP x)
    {
        GI t = new(0, 0);
        foreach (var (q, u, sg) in proj) t += new GI(q.TraceMul(x), 0).Unit(u).Scale(sg);
        return t;
    }
    var chi4 = M.HM[5].Mul(M.HM[6]); var chi10 = M.Prod(M.HM[0], M.HM[1], M.HM[2], M.HM[3], M.HM[4]);
    var gens = new List<SP>();
    for (int i = 0; i < 10; i++) for (int j = i + 1; j < 10; j++) gens.Add(G[M.Normal[i]].Mul(G[M.Normal[j]]));
    var res = new JsonObject();
    bool cubicZero = true, linearZero = true, dimsOk = true;
    foreach (int sg10 in new[] { 1, -1 })
    {
        var proj = Proj((chi4, 1, 1), (chi10, 1, sg10));
        dimsOk &= Tr(proj, M.Id) == new GI(128, 0);   // 4 * dim(2 x 16) = 128
        long nonzero = 0;
        foreach (var g in gens) linearZero &= Tr(proj, g).IsZero;
        for (int a = 0; a < gens.Count; a++)
            for (int b = a; b < gens.Count; b++)
            {
                var ab = gens[a].Mul(gens[b]); var ba = gens[b].Mul(gens[a]);
                for (int c = b; c < gens.Count; c++)
                    if (!(Tr(proj, ab.Mul(gens[c])) + Tr(proj, ba.Mul(gens[c]))).IsZero) nonzero++;
            }
        cubicZero &= nonzero == 0;
        res[sg10 > 0 ? "16" : "16bar"] = new JsonObject { ["generatorTriples"] = 16215, ["nonZeroSymmetrisedCubicTraces"] = nonzero };
    }
    // vector representation
    var E = new List<long[,]>();
    bool vecRep = true;
    for (int i = 0; i < 10; i++)
        for (int j = i + 1; j < 10; j++)
        {
            int gi = M.Normal[i], gj = M.Normal[j];
            var e = new long[10, 10];
            e[i, j] = M.Eta[gj]; e[j, i] = -M.Eta[gi];   // [ (1/2) G_i G_j , G_b ] = eta_jb G_i - eta_ib G_j
            E.Add(e);
            var x = G[gi].Mul(G[gj]);
            for (int b = 0; b < 10; b++)
            {
                var gb = G[M.Normal[b]];
                int cmp = x.Mul(gb).Cmp(gb.Mul(x));
                if (b == j) vecRep &= cmp == -1 && x.Mul(gb).Cmp(G[gi]) == M.Eta[gj];
                else if (b == i) vecRep &= cmp == -1 && x.Mul(gb).Cmp(G[gj]) == -M.Eta[gi];
                else vecRep &= cmp == 1;
            }
        }
    long[,] MulM(long[,] a, long[,] b) { var r = new long[10, 10]; for (int i = 0; i < 10; i++) for (int k = 0; k < 10; k++) { if (a[i, k] == 0) continue; for (int j = 0; j < 10; j++) r[i, j] += a[i, k] * b[k, j]; } return r; }
    long TrM(long[,] a) { long t = 0; for (int i = 0; i < 10; i++) t += a[i, i]; return t; }
    long vecNonZero = 0;
    for (int a = 0; a < 45; a++)
    {
        if (TrM(E[a]) != 0) vecNonZero++;
        for (int b = a; b < 45; b++)
        {
            var ab = MulM(E[a], E[b]); var ba = MulM(E[b], E[a]);
            for (int c = b; c < 45; c++) if (TrM(MulM(ab, E[c])) + TrM(MulM(ba, E[c])) != 0) vecNonZero++;
        }
    }
    res["10"] = new JsonObject { ["nonZeroSymmetrisedCubicTraces"] = vecNonZero };
    Check("F1-cubic-trace-vanishes-on-16", dimsOk && cubicZero && linearZero,
        "symmetrised cubic trace tr(X {Y, Z}) over the (L;16) and (L;16bar) subspaces (projector (1 + chi4)(1 +- chi10)/4, Gaussian-integer traces of Clifford monomials) for all 16215 unordered triples of the 45 generators of the fibre algebra: identically zero; single-generator traces zero (no mixed trace with the base curvature either)");
    Check("F2-cubic-trace-vanishes-on-10-hence-144", vecRep && vecNonZero == 0,
        "vector representation built from [ (1/2) Gamma_i Gamma_j, Gamma_b ] (verified against the Clifford matrices): cubic and linear traces all zero. For traceless generators tr over a tensor product is dim(W) d_V + dim(V) d_W, so d(144) = 16 d(10) + 10 d(16) - d(16bar) = 0 and likewise d(144bar) = 0");

    // weights: third moments (the cubic invariant is determined by its restriction to the Cartan subalgebra)
    var w16 = new Dictionary<long, long>(); var w16b = new Dictionary<long, long>(); var v10 = new Dictionary<long, long>();
    for (int sv = 0; sv < 32; sv++)
    {
        var w = new int[7]; int prod = 1;
        for (int k = 0; k < 5; k++) { w[k] = (sv >> k & 1) == 1 ? -1 : 1; prod *= w[k]; }
        (prod > 0 ? w16 : w16b)[Wt.Enc(w)] = 1;
    }
    for (int k = 0; k < 5; k++) foreach (int sg in new[] { 2, -2 }) { var w = new int[7]; w[k] = sg; v10[Wt.Enc(w)] = 1; }
    var w144 = Wt.Sum(Wt.Tensor(v10, w16), w16b, -1); var w144b = Wt.Sum(Wt.Tensor(v10, w16b), w16, -1);
    var dec144 = sub.Decompose(w144); var dec144b = sub.Decompose(w144b);
    bool irr = dec144.Count == 1 && dec144[0].Dim == 144 && InternalName(dec144[0].Hw) == "144" && dec144b.Count == 1 && dec144b[0].Dim == 144 && InternalName(dec144b[0].Hw) == "144bar";
    bool MomentsZero(Dictionary<long, long> ms)
    {
        for (int i = 0; i < 5; i++)
        {
            long m1 = 0;
            foreach (var (k, v) in ms) m1 += v * Wt.Dec(k)[i];
            if (m1 != 0) return false;
            for (int j = i; j < 5; j++)
                for (int l = j; l < 5; l++)
                {
                    long m3 = 0;
                    foreach (var (k, v) in ms) { var w = Wt.Dec(k); m3 += v * w[i] * w[j] * w[l]; }
                    if (m3 != 0) return false;
                }
        }
        return true;
    }
    bool mom = MomentsZero(w16) && MomentsZero(w16b) && MomentsZero(w144) && MomentsZero(w144b) && MomentsZero(v10);
    Check("F3-weight-third-moments", irr && mom, "independent of the matrices: 10 (x) 16 - 16bar is one irreducible representation of dimension 144 (and the conjugate statement); every first and third moment sum_w w_i w_j w_k of the weights of 16, 16bar, 144, 144bar, 10 vanishes");

    // control 1: the unitary rank-4 subalgebra (x traceless): pieces of the 16 by number of minus signs
    var testX = new[] { new long[] { 1, 1, 1, 1, -4 }, new long[] { 1, 2, -3, 0, 0 }, new long[] { 2, -1, 3, -5, 1 } };
    var ctl = new JsonArray(); bool ctlOk = true;
    foreach (var x in testX)
    {
        var bySigns = new long[6];
        foreach (var key in w16.Keys)
        {
            var w = Wt.Dec(key);
            long dot = 0; int minus = 0;
            for (int k = 0; k < 5; k++) { dot += w[k] * x[k]; if (w[k] < 0) minus++; }
            bySigns[minus] += dot * dot * dot;   // (2 w.x)^3
        }
        ctlOk &= bySigns[0] == 0 && bySigns[2] != 0 && bySigns[4] != 0 && bySigns[2] + bySigns[4] == 0;
        ctl.Add(new JsonObject { ["x"] = string.Join(",", x), ["singlet"] = bySigns[0], ["tenDimensionalPiece"] = bySigns[2], ["fiveDimensionalPiece"] = bySigns[4], ["sum"] = bySigns[0] + bySigns[2] + bySigns[4] });
    }
    res["unitarySubalgebraControl_cubicSumsTimes8"] = ctl;
    // control 2 (matrices): so(6) inside so(10) on one of its four-dimensional half-spinors
    var chi6 = M.Monomial(new[] { 0, 1, 2, 3, 4, 5 });
    bool chi6ok = chi6.Mul(chi6).Cmp(M.Id) == -1;
    var gens6 = new List<SP>();
    for (int i = 0; i < 6; i++) for (int j = i + 1; j < 6; j++) gens6.Add(G[i].Mul(G[j]));
    var nz6 = new long[2]; bool opposite = true;
    var pPlus = Proj((chi4, 1, 1), (chi10, 1, 1), (chi6, 1, 1)); var pMinus = Proj((chi4, 1, 1), (chi10, 1, 1), (chi6, 1, -1));
    for (int a = 0; a < 15; a++)
        for (int b = a; b < 15; b++)
        {
            var ab = gens6[a].Mul(gens6[b]); var ba = gens6[b].Mul(gens6[a]);
            for (int c = b; c < 15; c++)
            {
                var tp = Tr(pPlus, ab.Mul(gens6[c])) + Tr(pPlus, ba.Mul(gens6[c]));
                var tm = Tr(pMinus, ab.Mul(gens6[c])) + Tr(pMinus, ba.Mul(gens6[c]));
                if (!tp.IsZero) nz6[0]++;
                if (!tm.IsZero) nz6[1]++;
                opposite &= (tp + tm).IsZero;
            }
        }
    res["so6Control_nonZeroTriples"] = new JsonObject { ["plusPiece"] = nz6[0], ["minusPiece"] = nz6[1] };
    Check("F4-controls-detect-a-cubic-invariant", ctlOk && chi6ok && nz6[0] > 0 && nz6[1] > 0 && opposite,
        $"the same machinery is not blind: (i) restricted to the unitary rank-4 subalgebra the five-dimensional and the ten-dimensional piece of the 16 each have a non-zero cubic sum and cancel exactly; (ii) by matrices, the so(6) subalgebra on one of its four-dimensional half-spinors inside (L;16) has {nz6[0]} non-zero symmetrised cubic traces, the other half-spinor the exact negatives");
    full["cubicTraces"] = res;

    // index densities
    var c2 = IndexDensity.Compute(2, 1); var c10 = IndexDensity.Compute(10, 3); var c14 = IndexDensity.Compute(14, 4);
    bool ctl2 = c2.Half[0].Equals(new Frac(-1, 24)) && c2.ThreeHalf[0].Equals(new Frac(23, 24));
    int r10 = IndexDensity.Rank2(c10.Half, c10.ThreeHalf), r14 = IndexDensity.Rank2(c14.Half, c14.ThreeHalf);
    JsonObject Dens((string[] Monomials, Frac[] Half, Frac[] ThreeHalf, Frac[] OneFormSpinor) c)
    {
        var o = new JsonObject();
        for (int i = 0; i < c.Monomials.Length; i++) o[c.Monomials[i]] = new JsonObject { ["spinor"] = c.Half[i].ToString(), ["gaugeSubtractedOneFormSpinor"] = c.ThreeHalf[i].ToString(), ["fullOneFormSpinor"] = c.OneFormSpinor[i].ToString() };
        return o;
    }
    full["indexDensities"] = new JsonObject { ["dimension2_degree4"] = Dens(c2), ["dimension10_degree12"] = Dens(c10), ["dimension14_degree16"] = Dens(c14) };
    summary["indexDensityDimension14Degree16"] = Dens(c14);
    Check("F5-fourteen-dimensional-index-densities", ctl2 && r10 == 2 && r14 == 2,
        $"degree-16 parts of A-hat and of A-hat (ch(T) - 1) in 14 dimensions, in power sums of the formal curvature eigenvalues (formulas RECALLED; expansion computed over the rationals): linearly independent (rank {r14}), so no combination of spinors and one-form spinors of any handedness and multiplicity cancels the purely gravitational density. Controls: in 2 dimensions the ratio is -23 (recalled value reproduced); in 10 dimensions the rank is 2. Whether this density is an obstruction in signature (7,7), and for a theory whose metric on Y is not dynamical in the usual sense, is UNRESOLVED");
    summary["gravitationalDensityCancellableBySpinorsAndOneFormSpinorsAlone"] = false;
}

// =====================================================================================================
// G. The chirally projected background of phase655/656 on a single handedness
// =====================================================================================================
{
    // T_a = Gamma_a (1 + s Omega): acting directly on a field of Omega eigenvalue omega it is (1 + s omega) Gamma_a
    bool direct = true;
    foreach (int s in new[] { 1, -1 })
        for (int j = 0; j < SP.N; j++)
        {
            int omega = M.Omega.S[j];
            direct &= (1 + s * omega == 0) == (s * omega == -1) && M.Omega.T[j] == j;
        }
    var bw = Words.BackgroundWords();
    var gt = new JsonArray();
    var surv = new Dictionary<(int, int, int), List<string>>();
    foreach (int s in new[] { 1, -1 })
    {
        var forms = bw.Select(w => words.WordForm(w, 1, s)).ToArray();
        foreach (int en in new[] { 1, -1 })
            foreach (int ez in new[] { 1, -1 })
            {
                var map = Sel(en, ez).Map;
                var alive = new List<string>();
                for (int i = 0; i < bw.Count; i++)
                {
                    var sp = forms[i].Sparse(map, map);
                    bool sameField = bw[i].LeftZeta == bw[i].RightZeta;
                    // a mass-type term of one anticommuting field keeps only its antisymmetric part; a cross term keeps everything
                    bool live = sameField ? BlockForm.PartNonZero(sp, -1) || BlockForm.PartNonZero(sp, 1) : sp.Count > 0;
                    if (live) alive.Add(bw[i].Id);
                }
                surv[(s, en, ez)] = alive;
                gt.Add(new JsonObject { ["s"] = s, ["nu"] = Hand(en), ["zeta"] = Hand(ez), ["omegaNu"] = -en, ["omegaZeta"] = -ez, ["survivingWords"] = alive.Count, ["ids"] = string.Join(" ", alive) });
            }
    }
    summary["backgroundWordsOnSingleHandedness"] = gt;
    bool oppDead = new[] { 1, -1 }.All(s => surv[(s, 1, -1)].Count == 0 && surv[(s, -1, 1)].Count == 0);
    Check("G1-background-decouples-from-opposite-handedness-assignment", oppDead,
        "all 26 words of phase656, linear in T0_a = Gamma_a (1 + s Omega), vanish identically on (nu+, zeta-) and on (nu-, zeta+), for both signs of s: with the handedness assignment that carries the derivative cross terms, the fermions do not see the displacement background at this order at all (every word is cross-handedness, as phase656 proved for the full content)");
    // equal handedness: which words survive depends on s * omega
    bool eqRule = true; var adj = new[] { "nz1", "nz2", "zn1", "zn2" };
    foreach (int s in new[] { 1, -1 })
        foreach (int e in new[] { 1, -1 })
        {
            var a = surv[(s, e, e)];
            eqRule &= a.All(id => id.StartsWith("nz") || id.StartsWith("zn"));
            int omega = -e;
            // words with T standing directly next to the right-hand field survive iff s * omega = +1
            eqRule &= adj.All(id => a.Contains(id) == (s * omega == 1));
            eqRule &= a.Count > 0;
        }
    bool mirrorRule = surv[(1, 1, 1)].SequenceEqual(surv[(-1, -1, -1)]) && surv[(-1, 1, 1)].SequenceEqual(surv[(1, -1, -1)]);
    Check("G2-background-on-equal-handedness-assignment", direct && eqRule && mirrorRule,
        $"on (nu+, zeta+) [Omega = -1]: only nu-zeta words survive; s = +1 keeps {{{string.Join(" ", surv[(1, 1, 1)])}}}, s = -1 keeps {{{string.Join(" ", surv[(-1, 1, 1)])}}}. The words in which T acts DIRECTLY on the field (the literal covariant-derivative reading d_A = d + T.) survive exactly when s * omega = +1: on a field of Omega eigenvalue omega, T0 acts as (1 + s omega) Gamma_a, i.e. 2 Gamma_a or 0. In the wider word family (gammas on both sides of T) neither sign decouples completely. The pattern depends only on the product s * omega");
    summary["literalCouplingDecouplesWhen"] = "s * omega = -1 (omega = Omega eigenvalue of the single handedness; S+ = even Fock has omega = -1)";
}

// =====================================================================================================
// output
// =====================================================================================================
var choices = new[]
{
    "C1 one 14-dimensional handedness instead of the draft's full spinors (the departure)",
    "C2 which handedness for the zero-form",
    "C3 which handedness for the one-form (equal or opposite)",
    "C4 real (Majorana-Weyl) or complex fields",
    "C5 covariance demanded of the kinetic term: full Spin(7,7) or only spin(1,3)+spin(6,4) with base derivatives",
    "C6 counting rule: sum of zero-form and one-form content, or one-form minus zero-form",
    "C7 base/fibre split: time e6, space f4 f5 f6, fibre signature (6,4) (phases 638/645/656)",
    "C8 restriction to the base keeps all components (no zero-mode or compactification prescription; phase657)",
    "C9 naming conventions L/R and 16/16bar (do not affect any net statement up to overall sign)",
    "C10 the bilinear word family for couplings (phase656's 26 words; Clifford left multiplication)",
    "C11 flat constant background; no fibre dependence; no topology",
};
int passedCount = checks.Count(c => c.Passed);
bool allOk = passedCount == checks.Count;
string terminal = allOk
    ? "single-handedness-family-index-audit-complete-net-index-nonzero-odd-but-counting-and-assignment-dependent-no-covariant-real-kinetic-term-gravitational-density-uncancelled"
    : "single-handedness-family-index-audit-complete-with-failed-checks-review-required";
foreach (var o in new[] { full, summary })
{
    o["phaseId"] = "phase660-single-handedness-total-space-family-index-audit";
    o["terminalStatus"] = terminal;
    o["checksPassed"] = passedCount;
    o["checksTotal"] = checks.Count;
    o["promotedPhysicalMassClaimCount"] = 0;
    o["claimBoundary"] = "OUR construction, departing from the draft's full spinors; representation theory and exact algebra only; no measured value, no physical unit, no comparison with observation, no prediction";
    o["choices"] = new JsonArray(choices.Select(c => (JsonNode)c).ToArray());
    o["choiceCount"] = choices.Length;
    var ca = new JsonArray();
    foreach (var (id, p, d) in checks) ca.Add(new JsonObject { ["checkId"] = id, ["passed"] = p, ["detail"] = d });
    o["checks"] = ca;
}
string here = AppContext.BaseDirectory;
string? dir = here;
while (dir != null && !File.Exists(Path.Combine(dir, "Phase660SingleHandednessTotalSpaceFamilyIndexAudit.csproj"))) dir = Path.GetDirectoryName(dir);
string outDir = Path.Combine(dir ?? Directory.GetCurrentDirectory(), "output");
Directory.CreateDirectory(outDir);
var opt = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "single_handedness_total_space_family_index_audit.json"), full.ToJsonString(opt) + "\n");
File.WriteAllText(Path.Combine(outDir, "single_handedness_total_space_family_index_audit_summary.json"), summary.ToJsonString(opt) + "\n");
Console.WriteLine($"terminalStatus: {terminal}");
Console.WriteLine($"checks: {passedCount}/{checks.Count}");
Console.WriteLine($"elapsed: {sw.Elapsed.TotalSeconds:F1} s");
return 0;
