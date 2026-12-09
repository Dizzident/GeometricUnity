// Phase631: gauge-anomaly objection transfer audit.
// Exact (integer / Gaussian-integer / BigInteger) arithmetic only. No floating point enters any verdict.
// See STUDY.md for the analysis; this program performs every exact computation that STUDY.md relies on.
using System.Numerics;
using System.Text.Json;

const string PhaseId = "phase631-gauge-anomaly-objection-transfer-audit";
var checks = new List<Check>();
void Add(string id, bool passed, string detail) => checks.Add(new Check(id, passed, detail));

// ---------------------------------------------------------------------------------------------
// Part 1. Explicit real representation of Cl(7,7) on R^128 and the invariant forms.
// ---------------------------------------------------------------------------------------------
const int N = 7;
const int Dim = 1 << N;          // 128
const int Gens = 2 * N;          // 14
var gen = Clifford.Generators(N); // gen[0..6] square to +1, gen[7..13] square to -1
var id128 = Mono.Identity(Dim);

bool cliffordOk = true;
for (int a = 0; a < Gens; a++)
    for (int b = a; b < Gens; b++)
    {
        var ab = gen[a].Mul(gen[b]);
        var ba = gen[b].Mul(gen[a]);
        if (a == b) cliffordOk &= a < N ? ab.Eq(id128) : ab.EqNeg(id128);
        else cliffordOk &= ab.EqNeg(ba);
    }
Add("C01-clifford-relations-cl77", cliffordOk,
    "14 real 128x128 signed-permutation generators; 7 square to +1, 7 square to -1, all pairs anticommute (exact).");

// All 2^14 ordered monomials e_S.
var mono = new Mono[1 << Gens];
var grade = new int[1 << Gens];
mono[0] = id128;
for (int m = 1; m < (1 << Gens); m++)
{
    int hi = 31 - BitOperations.LeadingZeroCount((uint)m);
    mono[m] = mono[m & ~(1 << hi)].Mul(gen[hi]);
    grade[m] = BitOperations.PopCount((uint)m);
}

// B1 = product of the seven negative generators: implements the draft's adjoint
// (canonical automorphism composed with reversal), i.e. gamma^T B1 = -B1 gamma.
Mono b1 = id128, b2 = id128;
for (int k = 0; k < N; k++) { b1 = b1.Mul(gen[N + k]); b2 = b2.Mul(gen[k]); }
bool b1Adj = true, b2Adj = true;
for (int a = 0; a < Gens; a++)
{
    b1Adj &= gen[a].T().Mul(b1).EqNeg(b1.Mul(gen[a]));
    b2Adj &= gen[a].T().Mul(b2).Eq(b2.Mul(gen[a]));
}
bool b1Sym = b1.T().Eq(b1);
bool b1Inv = b1.Mul(b1).Eq(id128);
bool b1NoFixed = Enumerable.Range(0, Dim).All(i => b1.P[i] != i);
// A real symmetric signed permutation that is an involution without fixed points is a direct sum of
// 64 blocks [[0,s],[s,0]], s = +-1, each with eigenvalues +1 and -1: signature exactly (64,64).
Add("C02-form-b1-symmetric-signature-64-64", b1Adj && b1Sym && b1Inv && b1NoFixed,
    "B1 = product of the 7 negative generators satisfies gamma^T B1 = -B1 gamma for all 14 generators, is symmetric, squares to +1 and has no diagonal entry: 64 hyperbolic 2x2 blocks, signature (64,64). Hermitian form h(x,y) = x^dagger B1 y on C^128 has signature (64,64).");

// Adjoint sign of every monomial: e_S^T B1 = sigma(S) B1 e_S.
int[] gradeCount = new int[Gens + 1];
bool adjRule = true;
var antiSelfAdjoint = new bool[1 << Gens]; // true: e_S itself is in u(64,64); false: i*e_S is.
for (int m = 0; m < (1 << Gens); m++)
{
    int k = grade[m];
    gradeCount[k]++;
    var lhs = mono[m].T().Mul(b1);
    var rhs = b1.Mul(mono[m]);
    bool plus = lhs.Eq(rhs), minus = lhs.EqNeg(rhs);
    bool expectMinus = ((k * (k + 1) / 2) & 1) == 1;
    adjRule &= expectMinus ? minus : plus;
    antiSelfAdjoint[m] = minus;
}
int realCoeffCount = antiSelfAdjoint.Count(x => x);
Add("C03-u6464-clifford-grade-rule-matches-draft-3-27", adjRule && realCoeffCount == 8128,
    $"All 16384 monomials checked: e_S is B1-anti-self-adjoint iff grade = 1,2 mod 4 and B1-self-adjoint iff grade = 0,3 mod 4. Hence u(64,64) = span_R{{e_S (grade 1,2 mod 4), i e_S (grade 0,3 mod 4)}}, real dimension 16384, exactly draft eq (3.27). Real-coefficient elements: {realCoeffCount}; imaginary-coefficient elements: {16384 - realCoeffCount}.");

// Chirality (volume) element.
int allMask = (1 << Gens) - 1;
var gammaVol = mono[allMask];
bool volSq = gammaVol.Mul(gammaVol).Eq(id128);
bool volAnti = Enumerable.Range(0, Gens).All(a => gammaVol.Mul(gen[a]).EqNeg(gen[a].Mul(gammaVol)));
bool volAdjMinus = gammaVol.T().Mul(b1).EqNeg(b1.Mul(gammaVol));
bool volDiag = gammaVol.IsDiagonal();
int plusCount = Enumerable.Range(0, Dim).Count(i => gammaVol.S[i] > 0);
Add("C04-chirality-element-anti-self-adjoint", volSq && volAnti && volAdjMinus && volDiag && plusCount == 64 && antiSelfAdjoint[allMask],
    "Gamma = e_1...e_14: Gamma^2 = +1, anticommutes with all 14 generators, Gamma^T B1 = -B1 Gamma (B1-ANTI-self-adjoint). So Gamma itself (real coefficient) lies in u(64,64) and generates the NON-COMPACT one-parameter group exp(s Gamma) = cosh s + Gamma sinh s; i*Gamma is B1-self-adjoint and is NOT in u(64,64): the compact axial rotation exp(i theta Gamma) is not an element of U(64,64). Gamma is diagonal with 64 entries +1 and 64 entries -1.");

// Null half-spinors.
bool halvesNull = true, crossPairs = true;
for (int i = 0; i < Dim; i++)
{
    int j = b1.P[i];
    crossPairs &= gammaVol.S[i] == -gammaVol.S[j];
    halvesNull &= gammaVol.S[i] != gammaVol.S[j];
}
Add("C05-half-spinors-are-null-for-the-64-64-form", halvesNull && crossPairs,
    "B1 pairs every Gamma=+1 basis vector with a Gamma=-1 basis vector and has no entry inside either eigenspace: S+ and S- are each totally null (maximal isotropic, dimension 64) for the (64,64) form; the form is a perfect pairing S+ x S-. They are NOT the positive/negative subspaces. Agrees with draft eq (3.24).");

// Alternative form B2 (reversal-type adjoint).
bool b2Skew = b2.T().EqNeg(b2);
bool volAdjB2 = gammaVol.T().Mul(b2).EqNeg(b2.Mul(gammaVol));
bool b2Cross = Enumerable.Range(0, Dim).All(i => gammaVol.S[i] == -gammaVol.S[b2.P[i]]);
Add("C06-alternative-reversal-form-same-conclusion", b2Adj && b2Skew && volAdjB2 && b2Cross,
    "The other Spin-invariant bilinear form B2 (gamma^T B2 = +B2 gamma, reversal-type adjoint) is antisymmetric; i*B2 is again a Hermitian form of signature (64,64) (64 blocks [[0,i s],[-i s,0]]). Gamma is again anti-self-adjoint and the half-spinors are again null. The conclusion does not depend on which invariant form is taken.");

// Small split controls: sign of the volume element's adjoint is (-1)^n in Cl(n,n).
var ctl = new List<string>();
bool ctlOk = true;
foreach (int n in new[] { 1, 2, 3, 4, 5 })
{
    var g = Clifford.Generators(n);
    int d = 1 << n;
    Mono bb = Mono.Identity(d), vol = Mono.Identity(d);
    // The form implementing the draft's adjoint (gamma^T B = -B gamma) is the product of the n negative
    // generators for n odd and of the n positive generators for n even.
    for (int k = 0; k < n; k++) bb = bb.Mul(g[(n & 1) == 1 ? n + k : k]);
    for (int a = 0; a < 2 * n; a++) vol = vol.Mul(g[a]);
    bool adjOk = Enumerable.Range(0, 2 * n).All(a => g[a].T().Mul(bb).EqNeg(bb.Mul(g[a])));
    var lhs = vol.T().Mul(bb); var rhs = bb.Mul(vol);
    bool anti = lhs.EqNeg(rhs), self = lhs.Eq(rhs);
    bool nullHalves = Enumerable.Range(0, d).All(i => vol.S[i] != vol.S[bb.P[i]]);
    bool expectAnti = (n & 1) == 1;
    ctlOk &= adjOk && (expectAnti ? anti && nullHalves : self && !nullHalves);
    ctl.Add($"Cl({n},{n}): volume element {(anti ? "anti-self-adjoint, half-spinors null" : "self-adjoint, half-spinors non-null")}");
}
Add("C07-control-split-clifford-volume-adjoint-parity", ctlOk,
    "Known-answer control with teeth: in Cl(n,n) the volume element is anti-self-adjoint (half-spinors null) iff n is odd. " + string.Join("; ", ctl) + ". n = 7 is in the odd class.");

// Commutant of Clifford multiplication inside u(64,64): conjugation by a generator acts diagonally (by a sign)
// on the monomial basis, so the commutant of all 14 generators is spanned by the monomials commuting with all.
int commuteAll = 0, commuteVol = 0, antiVol = 0;
for (int m = 0; m < (1 << Gens); m++)
{
    bool all = true;
    for (int a = 0; a < Gens && all; a++)
    {
        // sign of e_a e_S e_a^{-1}: (-1)^{|S|} if a not in S, (-1)^{|S|-1} if a in S; verified on matrices below for a sample.
        bool inS = (m >> a & 1) == 1;
        bool commutes = ((grade[m] - (inS ? 1 : 0)) & 1) == 0;
        all &= commutes;
    }
    if (all) commuteAll++;
    if ((grade[m] & 1) == 0) commuteVol++; else antiVol++;
}
bool signRuleSample = true;
var rng = new Lcg(631);
for (int t = 0; t < 400; t++)
{
    int m = rng.Next(1 << Gens); int a = rng.Next(Gens);
    bool inS = (m >> a & 1) == 1;
    bool commutes = ((grade[m] - (inS ? 1 : 0)) & 1) == 0;
    var l = gen[a].Mul(mono[m]); var r = mono[m].Mul(gen[a]);
    signRuleSample &= commutes ? l.Eq(r) : l.EqNeg(r);
}
Add("C08-linear-symmetry-of-clifford-multiplication-is-central-u1", commuteAll == 1 && signRuleSample && commuteVol == 8192 && antiVol == 8192,
    $"Elements of u(64,64) commuting with all 14 gamma matrices: real dimension {commuteAll} (the centre i*1 only). So the only subgroup of H = U(64,64) that is a linear symmetry of a fixed Clifford multiplication (any Dirac-type operator with a fixed symbol) is the central U(1); every other element of H, including exp(s Gamma), changes the symbol and is a symmetry only through the draft's epsilon-conjugation. 8192 basis elements commute with Gamma (chirality-preserving, even grades), 8192 anticommute (odd grades: they exchange S+ and S-), so H does mix the half-spinors.");

// Chirality-preserving subalgebra = even part of u(64,64).
int evenCompact = 0, evenNoncompact = 0, evenTraceNonzero = 0;
long totalPos = 0, totalNeg = 0;
int so77c = 0, so77n = 0, so64c = 0, so64n = 0;
// normal (6,4) directions: positive generators 1..6 (drop 0), negative generators 7+3..7+6 (drop 3): tangent (1,3) = {0, 7,8,9}.
int normalMask = 0; for (int k = 1; k < 7; k++) normalMask |= 1 << k; for (int k = 3; k < 7; k++) normalMask |= 1 << (N + k);
bool traceFormDiagonal = true;
for (int m = 0; m < (1 << Gens); m++)
{
    var sq = mono[m].Mul(mono[m]);
    bool sqPlus = sq.Eq(id128), sqMinus = sq.EqNeg(id128);
    traceFormDiagonal &= sqPlus || sqMinus;
    // basis element b = c e_S with c = 1 (anti-self-adjoint) or i; tr(b^2) = c^2 * (+-128)
    bool positive = antiSelfAdjoint[m] ? sqPlus : sqMinus;
    if (positive) totalPos++; else totalNeg++;
    if ((grade[m] & 1) == 0)
    {
        if (positive) evenNoncompact++; else evenCompact++;
        // trace of the S+ block
        int tr = 0; for (int i = 0; i < Dim; i++) if (gammaVol.S[i] > 0 && mono[m].P[i] == i) tr += mono[m].S[i];
        if (tr != 0) evenTraceNonzero++;
    }
    if (grade[m] == 2)
    {
        if (positive) so77n++; else so77c++;
        if ((m & ~normalMask) == 0) { if (positive) so64n++; else so64c++; }
    }
}
Add("C09-chirality-preserving-subgroup-is-gl64c", commuteVol == 8192 && evenCompact == 4096 && evenNoncompact == 4096 && evenTraceNonzero == 2,
    $"Even part of u(64,64): real dimension 8192 = dim_R gl(64,C); {evenCompact} compact generators (= dim u(64)) and {evenNoncompact} non-compact. Exactly {evenTraceNonzero} even monomials (1 and Gamma) have non-zero trace on S+, so the 4096 classes of even monomials modulo Gamma restrict to a trace-orthogonal basis of End(S+): X -> X|S+ is a real-linear bijection from the chirality-preserving subalgebra onto gl(64,C). Because the form pairs S+ with S-, the action on S- is forced to be X|S- = -(X|S+)^dagger (conjugate-dual). The chirality-preserving subgroup of U(64,64) is GL(64,C), NOT U(64) x U(64); its maximal compact subgroup is a single diagonal U(64).");

// ---------------------------------------------------------------------------------------------
// Part 2. Degree-8 invariant on the chirality-preserving subalgebra.
// ---------------------------------------------------------------------------------------------
// Cartan: H_k = P_k N_k (diagonal), H_S = prod_{k in S} H_k, 128 commuting diagonal even elements.
var hk = new Mono[N];
bool hDiag = true;
for (int k = 0; k < N; k++) { hk[k] = gen[k].Mul(gen[N + k]); hDiag &= hk[k].IsDiagonal() && hk[k].Mul(hk[k]).Eq(id128); }
var hS = new Mono[1 << N];
hS[0] = id128;
for (int s = 1; s < (1 << N); s++) { int hi = 31 - BitOperations.LeadingZeroCount((uint)s); hS[s] = hS[s & ~(1 << hi)].Mul(hk[hi]); }
bool cartanPairing = true, cartanAdj = true;
int comp = Dim - 1;
for (int s = 0; s < (1 << N); s++)
{
    int sz = BitOperations.PopCount((uint)s);
    bool odd = (sz & 1) == 1;
    var lhs = hS[s].T().Mul(b1); var rhs = b1.Mul(hS[s]);
    cartanAdj &= odd ? lhs.EqNeg(rhs) : lhs.Eq(rhs); // odd |S|: real coefficient; even |S|: imaginary coefficient
    for (int w = 0; w < Dim; w++)
    {
        // eigenvalue on the complementary weight
        int e = hS[s].S[w], ec = hS[s].S[w ^ comp];
        cartanPairing &= ec == (odd ? -e : e);
    }
}
bool compFlipsChirality = Enumerable.Range(0, Dim).All(w => gammaVol.S[w] == -gammaVol.S[w ^ comp]);
Add("C10-cartan-weight-pairing-xminus-equals-minus-conj-xplus", hDiag && cartanPairing && cartanAdj && compFlipsChirality,
    "For all 128 Cartan monomials H_S and all 128 weights w: H_S(w-bar) = (-1)^|S| H_S(w), w-bar the complementary weight (opposite chirality), and H_S enters u(64,64) with a real coefficient iff |S| is odd. Hence for every Cartan element X of the chirality-preserving subalgebra, eigenvalue(w-bar) = -conj(eigenvalue(w)): the spectrum on S- is minus the complex conjugate of the spectrum on S+. Therefore Tr_+(X^8) - Tr_-(X^8) = Tr_+(X^8) - conj(Tr_+(X^8)) = 2i Im Tr_+(X^8) identically on the Cartan subalgebra.");

// Symbolic degree-8 polynomial on a 5-parameter Cartan family:
// X = s*Gamma + i*theta*1 + u*H_0 + i*v*H_0H_1 + t*H_0H_1H_2  (s,u,t non-compact; theta,v compact).
var polyPlus = Poly.Zero(); var polyMinus = Poly.Zero();
for (int w = 0; w < Dim; w++)
{
    var x = Poly.Zero();
    x.AddTerm(Poly.Key(1, 0, 0, 0, 0), new Gi(gammaVol.S[w], 0));
    x.AddTerm(Poly.Key(0, 1, 0, 0, 0), new Gi(0, 1));
    x.AddTerm(Poly.Key(0, 0, 1, 0, 0), new Gi(hS[1].S[w], 0));
    x.AddTerm(Poly.Key(0, 0, 0, 1, 0), new Gi(0, hS[3].S[w]));
    x.AddTerm(Poly.Key(0, 0, 0, 0, 1), new Gi(hS[7].S[w], 0));
    var x2 = x.Mul(x); var x4 = x2.Mul(x2); var x8 = x4.Mul(x4);
    if (gammaVol.S[w] > 0) polyPlus.AddPoly(x8, 1); else polyMinus.AddPoly(x8, 1);
}
var diff = Poly.Zero(); diff.AddPoly(polyPlus, 1); diff.AddPoly(polyMinus, -1);
diff.Prune();
// restrictions
bool compactVanishes = diff.Terms.Keys.All(k => { var e = Poly.Exps(k); return e[0] + e[2] + e[4] > 0; });      // every term has a non-compact variable
bool nonCompactVanishes = diff.Terms.Keys.All(k => { var e = Poly.Exps(k); return e[1] + e[3] > 0; });           // every term has a compact variable
bool purelyImaginary = diff.Terms.Values.All(c => c.Re.IsZero);
var cSTheta7 = diff.Coefficient(Poly.Key(1, 7, 0, 0, 0));
var cS7Theta = diff.Coefficient(Poly.Key(7, 1, 0, 0, 0));
var cS3Theta5 = diff.Coefficient(Poly.Key(3, 5, 0, 0, 0));
var cS5Theta3 = diff.Coefficient(Poly.Key(5, 3, 0, 0, 0));
bool abelianCoeffs = cSTheta7.Equals(new Gi(0, -1024)) && cS3Theta5.Equals(new Gi(0, 7168)) && cS5Theta3.Equals(new Gi(0, -7168)) && cS7Theta.Equals(new Gi(0, 1024));
Add("C11-degree8-polynomial-on-cartan-family", diff.Terms.Count > 0 && compactVanishes && nonCompactVanishes && purelyImaginary && abelianCoeffs,
    $"Exact symbolic P(X) = Tr_+(X^8) - Tr_-(X^8) on X = s*Gamma + i*theta*1 + u*H_0 + i*v*H_0H_1 + t*H_0H_1H_2: {diff.Terms.Count} non-zero monomials, all purely imaginary. P vanishes identically when the non-compact parameters (s,u,t) are zero [maximal compact U(64): vector-like] and when the compact parameters (theta,v) are zero [real directions, contains Spin(7,7)]; it is NON-zero only on mixed compact/non-compact terms. On the two generators named by the objection (Gamma and the centre): P = 64[(s+i theta)^8 - (-s+i theta)^8] = i(-1024 s theta^7 + 7168 s^3 theta^5 - 7168 s^5 theta^3 + 1024 s^7 theta).");

// Dense exact checks off the Cartan subalgebra.
var evenMasks = Enumerable.Range(0, 1 << Gens).Where(m => (grade[m] & 1) == 0).ToArray();
GMat RandomElement(Func<int, bool> filter, int terms, int[] pool)
{
    var x = new GMat(Dim);
    int added = 0;
    while (added < terms)
    {
        int m = pool[rng.Next(pool.Length)];
        if (!filter(m)) continue;
        int a = rng.Next(3) + 1; if (rng.Next(2) == 0) a = -a;
        x.AddMono(mono[m], antiSelfAdjoint[m] ? new Gl(a, 0) : new Gl(0, a));
        added++;
    }
    return x;
}
bool IsCompact(int m) { var sq = mono[m].Mul(mono[m]); return antiSelfAdjoint[m] ? sq.EqNeg(id128) : sq.Eq(id128); }
(Gl plus, Gl minus) ChiralTraces(GMat p)
{
    Gl a = default, b = default;
    for (int i = 0; i < Dim; i++) { if (gammaVol.S[i] > 0) a = a.Add(p.Get(i, i)); else b = b.Add(p.Get(i, i)); }
    return (a, b);
}
var denseDetails = new List<string>();
bool denseOk = true;
// (a) generic non-commuting chirality-preserving element
bool sawNonzero = false;
for (int trial = 0; trial < 3; trial++)
{
    var x = RandomElement(_ => true, 5, evenMasks);
    // Sparse random monomial sums have real traces unless the sample contains a pair (e_S, e_S * Gamma);
    // add Gamma, the centre and one complementary pair so the sample is generic in gl(64,C).
    int pairMask = evenMasks[rng.Next(evenMasks.Length)];
    foreach (int m in new[] { allMask, 0, pairMask, allMask ^ pairMask })
        x.AddMono(mono[m], antiSelfAdjoint[m] ? new Gl(1 + trial, 0) : new Gl(0, 1));
    bool inAlgebra = x.IsAntiSelfAdjoint(b1);
    var x8 = x.Pow8();
    var (tp, tm) = ChiralTraces(x8);
    bool conj = tm.Re == tp.Re && tm.Im == -tp.Im;
    denseOk &= inAlgebra && conj;
    sawNonzero |= tp.Im != 0;
    denseDetails.Add($"generic#{trial}: Tr_+(X^8)={tp}, Tr_-(X^8)={tm}, difference={new Gl(0, 2 * tp.Im)}");
}
denseOk &= sawNonzero;
// (b) compact chirality-preserving element (in u(64))
for (int trial = 0; trial < 2; trial++)
{
    var x = RandomElement(IsCompact, 7, evenMasks);
    var (tp, tm) = ChiralTraces(x.Pow8());
    denseOk &= x.IsAntiSelfAdjoint(b1) && tp.Equals(tm) && tp.Im == 0;
    denseDetails.Add($"compact#{trial}: Tr_+ = Tr_- = {tp}");
}
// (c) spin(7,7) element (bivectors)
var biv = Enumerable.Range(0, 1 << Gens).Where(m => grade[m] == 2).ToArray();
{
    var x = RandomElement(_ => true, 12, biv);
    var (tp, tm) = ChiralTraces(x.Pow8());
    denseOk &= tp.Equals(tm);
    denseDetails.Add($"spin(7,7) bivector element: Tr_+(X^8) = Tr_-(X^8) = {tp}");
    // teeth: degree 7 (Pfaffian) does distinguish the halves
    var c = new GMat(Dim);
    for (int k = 0; k < N; k++) c.AddMono(hk[k], new Gl(1, 0));
    var c2 = c.Mul(c); var c4 = c2.Mul(c2); var c7 = c4.Mul(c2).Mul(c);
    var (p7, m7) = ChiralTraces(c7);
    denseOk &= p7.Re == -m7.Re && System.Math.Abs(p7.Re) == 5040L * 64 / 1 / 1 && p7.Im == 0;
    denseDetails.Add($"teeth: X = H_0+...+H_6 gives Tr_+(X^7) = {p7.Re}, Tr_-(X^7) = {m7.Re} (= +-7!*64, the Pfaffian), so the half-spinor trace difference is odd under X -> -X and has no degree-8 part on spin(7,7)");
}
Add("C12-dense-exact-degree8-checks-off-the-cartan", denseOk, string.Join(" | ", denseDetails));

// Known-answer controls in D = 14 (degree-8 abelian polynomial).
{
    // single Weyl fermion of charge q: q^8; Dirac (both chiralities same charge): 0; vector+axial: (V+A)^8-(V-A)^8.
    BigInteger q = 3;
    BigInteger single = BigInteger.Pow(q, 8);
    BigInteger dirac = BigInteger.Pow(q, 8) - BigInteger.Pow(q, 8);
    var va = new long[9];
    for (int j = 0; j <= 8; j++) { long c = Binom(8, j); va[j] = c - ((j & 1) == 1 ? -c : c); } // coefficient of V^{8-j} A^j
    bool vaOk = va.SequenceEqual(new long[] { 0, 16, 0, 112, 0, 112, 0, 16, 0 });
    Add("C13-control-14d-abelian-degree8", single == 6561 && dirac == 0 && vaOk,
        "Known-answer controls for the D=14 degree-8 abelian polynomial: one Weyl fermion of charge 3 gives 3^8 = 6561 (non-zero); a Dirac fermion with the same charge on both chiralities gives 0; a Dirac fermion with compact vector+axial charges gives (V+A)^8-(V-A)^8 = 16 V^7 A + 112 V^5 A^3 + 112 V^3 A^5 + 16 V A^7 (the objection's abelian anomaly in the lecture setting).");
}

// ---------------------------------------------------------------------------------------------
// Part 3. Invariant trace form on u(64,64): signature.
// ---------------------------------------------------------------------------------------------
Add("C14-trace-form-signature-neutral", traceFormDiagonal && totalPos == 8192 && totalNeg == 8192 && so77c == 42 && so77n == 49 && so64c == 21 && so64n == 24,
    $"tr(XY) is diagonal on the Clifford basis of u(64,64) with {totalPos} positive (non-compact) and {totalNeg} negative (compact) directions: signature (8192,8192). On su(64,64) (drop the compact centre): (8192,8191). The second invariant form tr(X)tr(Y) has rank 1, so every invariant symmetric form a*tr(XY)+b*tr(X)tr(Y) with a != 0 has at least 8191 directions of each sign: no definite invariant form exists. Bivectors so(7,7): {so77c} compact / {so77n} non-compact; normal-bundle so(6,4): {so64c} compact (= dim so(6)+so(4)) / {so64n} non-compact.");

// ---------------------------------------------------------------------------------------------
// Part 4. Four-dimensional sum rules.
// ---------------------------------------------------------------------------------------------
var su3 = Su3.Table();
AnomalySums Sums(IEnumerable<Row> rows)
{
    BigInteger c3 = 0, c3c3y = 0, w2w2y = 0, y3 = 0, gy = 0, w = 0; int dim = 0;
    foreach (var r in rows)
    {
        var c = su3[r.Color];
        int t2 = r.Weak * (r.Weak * r.Weak - 1) / 6; // 2*T(R) for SU(2): doublet 1, triplet 4
        c3 += r.Mult * c.Anomaly * r.Weak;
        c3c3y += r.Mult * c.TwoIndex * r.Weak * r.N;
        w2w2y += r.Mult * t2 * c.Dim * r.N;
        y3 += r.Mult * (BigInteger)c.Dim * r.Weak * BigInteger.Pow(r.N, 3);
        gy += r.Mult * c.Dim * r.Weak * r.N;
        w += r.Mult * c.Dim * t2;
        dim += r.Mult * c.Dim * r.Weak;
    }
    return new AnomalySums(dim, c3, c3c3y, w2w2y, y3, gy, w);
}
var family16 = new[] { new Row("3", 2, 1, 1), new Row("3b", 1, 2, 1), new Row("3b", 1, -4, 1), new Row("1", 2, -3, 1), new Row("1", 1, 6, 1), new Row("1", 1, 0, 1) };
var cousin16 = new[] { new Row("3b", 2, -1, 1), new Row("3", 1, -2, 1), new Row("3", 1, 4, 1), new Row("1", 2, 3, 1), new Row("1", 1, -6, 1), new Row("1", 1, 0, 1) };
var table144 = new[]
{
    new Row("8", 2, -3, 1), new Row("8", 1, 0, 1), new Row("8", 1, 6, 1), new Row("6b", 2, 1, 1), new Row("6", 1, 2, 1), new Row("6", 1, -4, 1),
    new Row("3b", 3, 2, 1), new Row("3b", 3, -4, 1), new Row("3", 2, 7, 1), new Row("3", 2, -5, 1), new Row("3", 2, 1, 1), new Row("3b", 2, 5, 1),
    new Row("3", 1, -2, 1), new Row("3", 1, -8, 1), new Row("3", 2, 1, 2), new Row("3b", 1, 2, 2), new Row("3b", 1, -4, 2),
    new Row("1", 3, 6, 1), new Row("1", 2, -9, 1), new Row("1", 1, 0, 1), new Row("1", 3, 0, 1), new Row("1", 2, -3, 1), new Row("1", 1, 6, 1),
    new Row("1", 2, 3, 1), new Row("1", 2, -3, 1),
};
{
    var one = Sums(new[] { new Row("1", 1, 1, 1) });
    var fam = Sums(family16);
    var fam15 = Sums(family16.Take(5));
    var broken = Sums(family16.Where(r => !(r.Color == "3b" && r.N == 2)));
    bool ok = one.U1Cubed == 1 && one.GravU1 == 1 && fam.AllZero && fam15.AllZero && !broken.AllZero && fam.Dim == 16 && fam.WittenIndexSum % 2 == 0;
    Add("C15-control-4d-known-answers", ok,
        $"Known-answer controls: a single left-handed Weyl fermion with U(1) charge 1 has [U(1)]^3 = {one.U1Cubed} and [grav]^2U(1) = {one.GravU1} (anomalous). One Standard Model family in the draft's n = 6Y normalisation: {fam}. Without the neutral singlet (15 states) still all zero. Deleting one colour-antitriplet singlet gives {broken} (non-zero, so the test has teeth).");
}
// so(10) weights (doubled).
var w16 = new List<int[]>(); var w16b = new List<int[]>();
for (int m = 0; m < 32; m++)
{
    var lam = new int[5]; int prod = 1;
    for (int i = 0; i < 5; i++) { lam[i] = (m >> i & 1) == 1 ? -1 : 1; prod *= lam[i]; }
    (prod > 0 ? w16 : w16b).Add(lam);
}
var vec10 = new List<int[]>();
for (int i = 0; i < 5; i++) foreach (int sgn in new[] { 2, -2 }) { var v = new int[5]; v[i] = sgn; vec10.Add(v); }
List<int[]> Tensor(List<int[]> a, List<int[]> b) => a.SelectMany(x => b.Select(y => x.Zip(y, (p, q) => p + q).ToArray())).ToList();
List<int[]> Negate(List<int[]> a) => a.Select(x => x.Select(p => -p).ToArray()).ToList();
string WKey(int[] x) => string.Join(",", x);
Dictionary<string, int> Multiset(IEnumerable<string> keys) { var d = new Dictionary<string, int>(); foreach (var k in keys) d[k] = d.GetValueOrDefault(k) + 1; return d; }
bool SameMultiset(Dictionary<string, int> a, Dictionary<string, int> b) => a.Count == b.Count && a.All(kv => b.TryGetValue(kv.Key, out int v) && v == kv.Value);
List<int[]> Subtract(List<int[]> a, List<int[]> b)
{
    var d = Multiset(a.Select(WKey));
    foreach (var x in b) { string k = WKey(x); if (!d.TryGetValue(k, out int v) || v == 0) throw new InvalidOperationException("weight subtraction failed"); d[k] = v - 1; }
    return d.Where(kv => kv.Value > 0).SelectMany(kv => Enumerable.Repeat(kv.Key.Split(',').Select(int.Parse).ToArray(), kv.Value)).ToList();
}
(bool cubicZero, bool linearZero) CartanSymmetricSums(List<int[]> ws)
{
    bool cz = true, lz = true;
    for (int i = 0; i < 5; i++)
    {
        lz &= ws.Sum(x => (long)x[i]) == 0;
        for (int j = i; j < 5; j++) for (int k = j; k < 5; k++) cz &= ws.Sum(x => (long)x[i] * x[j] * x[k]) == 0;
    }
    return (cz, lz);
}
// Branching to (colour Dynkin weight a1,a2; 2*T3; n = 6Y). Hypercharge functional n = (2,2,2,-3,-3).w.
string Branch(int[] l) => $"{(l[1] - l[0]) / 2},{(l[2] - l[1]) / 2},{(l[3] - l[4]) / 2},{(2 * (l[0] + l[1] + l[2]) - 3 * (l[3] + l[4])) / 2}";
IEnumerable<string> RowWeights(IEnumerable<Row> rows)
{
    foreach (var r in rows)
        for (int c = 0; c < r.Mult; c++)
            foreach (var cw in su3[r.Color].Weights)
                for (int mm = -(r.Weak - 1); mm <= r.Weak - 1; mm += 2)
                    yield return $"{cw.a},{cw.b},{mm},{r.N}";
}
var w144 = Subtract(Tensor(vec10, w16), w16b);
var w144b = Negate(w144);
{
    var (cz16, lz16) = CartanSymmetricSums(w16);
    bool tableA = SameMultiset(Multiset(w16.Select(Branch)), Multiset(RowWeights(family16)));
    bool tableB = SameMultiset(Multiset(w16b.Select(Branch)), Multiset(RowWeights(cousin16)));
    var sa = Sums(family16); var sb = Sums(cousin16);
    Add("C16-draft-family-tables-equal-spinor-branching", w16.Count == 16 && cz16 && lz16 && tableA && tableB && sa.AllZero && sb.AllZero,
        "Half-spinor 16 of so(10): the complete symmetric cubic Cartan tensor sum_w w_i w_j w_k and the linear sum vanish exactly. Its branching under colour x weak x n (n = (2,2,2,-3,-3).w) equals, as a weight multiset, the draft's first section-11.3 table [3x2]^1,[3bx1]^2,[3bx1]^-4,[1x2]^-3,[1x1]^6,[1x1]^0; the conjugate half-spinor equals the draft's second ('cousin') table. All five sum rules vanish for each.");
    var (cz144, lz144) = CartanSymmetricSums(w144);
    var printed = Multiset(RowWeights(table144));
    bool match144 = SameMultiset(Multiset(w144.Select(Branch)), printed);
    bool match144b = SameMultiset(Multiset(w144b.Select(Branch)), printed);
    var s144 = Sums(table144);
    Add("C17-draft-144-table-vs-exact-branching", w144.Count == 144 && cz144 && lz144 && s144.Dim == 144 && s144.AllZero && s144.WittenIndexSum % 2 == 0 && (match144 || match144b),
        $"144 = (10 x 16) minus conjugate-16, built from weights (144 weights): symmetric cubic Cartan tensor and linear sum vanish exactly. The draft's printed 25-row table (total dimension {s144.Dim}) evaluated as printed: {s144}. Weight-multiset comparison of the printed table with the exact branching: equals remainder of (10 x 16) = {match144}; equals remainder of (10 x conjugate-16) = {match144b}. (With the family table fixed as the 16, the printed table is exactly the gamma-traceless remainder of 10 x conjugate-16, whose gamma-trace part is a 16; the printed table contains no misprint that affects any sum rule.)");
}
// 14D -> 4D x 10D branching of the Dirac spinor and of the spinor-valued one-form.
{
    // 14D weights: (a,b | c1..c5), all +-1. chi14 = product of all; chi4 = a*b; chi10 = product of c.
    int[] cnt = new int[4]; // S+: (chi4,chi10) = (+,+),(-,-); S-: (+,-),(-,+)
    var leftNormPlus = new List<int[]>(); var leftNormMinus = new List<int[]>();
    for (int m = 0; m < 128; m++)
    {
        var x = new int[7]; int p = 1;
        for (int i = 0; i < 7; i++) { x[i] = (m >> i & 1) == 1 ? -1 : 1; p *= x[i]; }
        int chi4 = x[0] * x[1]; int chi10 = p * chi4;
        var lam = x.Skip(2).ToArray();
        // left-normalised internal weight: a right-handed 4D field with weight w is the conjugate of a left-handed field with weight -w
        var ln = chi4 > 0 ? lam : lam.Select(v => -v).ToArray();
        if (p > 0) { cnt[chi4 > 0 && chi10 > 0 ? 0 : 1]++; leftNormPlus.Add(ln); if (chi4 * chi10 < 0) throw new InvalidOperationException(); }
        else { cnt[chi4 > 0 ? 2 : 3]++; leftNormMinus.Add(ln); }
    }
    var two16 = Multiset(w16.Concat(w16).Concat(w16).Concat(w16).Select(WKey)); // 2 (helicity components) x 2 (L + conjugated R)
    bool plusIs16 = SameMultiset(Multiset(leftNormPlus.Select(WKey)), two16);
    bool vectorLike = SameMultiset(Multiset(Negate(leftNormPlus).Select(WKey)), Multiset(leftNormMinus.Select(WKey)));
    // spinor-valued one-form: internal components 10 x S contribute spin-1/2 fields; space-time components 4 x S contribute
    // a spin-3/2 part and one more spin-1/2 part with the SAME internal weights as S of the opposite 4D chirality.
    var zetaPlusInternal = Tensor(vec10, leftNormPlus);   // left-normalised: 10 is self-conjugate
    var zetaMinusInternal = Tensor(vec10, leftNormMinus);
    var (czI, lzI) = CartanSymmetricSums(zetaPlusInternal);
    var (czS, lzS) = CartanSymmetricSums(leftNormPlus);
    bool zetaVectorLike = SameMultiset(Multiset(Negate(zetaPlusInternal).Select(WKey)), Multiset(zetaMinusInternal.Select(WKey)));
    Add("C18-4d-content-of-nu-and-zeta-vector-like-in-total", cnt.SequenceEqual(new[] { 32, 32, 32, 32 }) && plusIs16 && vectorLike && czI && lzI && czS && lzS && zetaVectorLike,
        "Complexified 14D half-spinor S+ = (2_L x 16) + (2_R x conj-16), S- = (2_L x conj-16) + (2_R x 16), agreeing with draft (12.20). Left-normalised, S+ carries only 16-type internal weights and S- only conjugate-16-type: the internal weight multiset of S- is exactly minus that of S+, so nu in the full Dirac spinor is vector-like in 4D (family plus conjugate partner). Same for zeta: the internal multiset of T*Y x S- is minus that of T*Y x S+. Separately, each half ALONE has vanishing symmetric cubic and linear Cartan sums (both the spinor and the 10 x spinor multisets), because they are complete so(10) representations.");
}

// ---------------------------------------------------------------------------------------------
// Verdict table (analysis recorded in STUDY.md; evidence classes P proved, C computed here, L literature recalled, I inference, U unresolved).
// ---------------------------------------------------------------------------------------------
var verdictTable = new[]
{
    new Verdict("O1", "The gauge group contains the axial transformation exp(i theta gamma-bar) acting on psi_L/R with opposite phases",
        "does not transfer",
        "P+C", "The compact axial rotation exp(i theta Gamma) is not in U(64,64) (i*Gamma is self-adjoint for the (64,64) form: C04). What is in U(64,64) is the non-compact exp(s Gamma), which preserves the pairing S+ x S- (a mass-type bilinear) and does not preserve any fixed Clifford multiplication."),
    new Verdict("O2", "The gauge group contains a gauged central U(1)",
        "transfers as stated",
        "C", "i*1 is in u(64,64) (grade 0, imaginary coefficient: C03). It acts with the same charge on S+ and S- (vector-like)."),
    new Verdict("O3", "Abelian chiral gauge anomaly between the central U(1) and the axial transformation, in D = 14 (degree-8 invariant)",
        "does not transfer as stated; a formal analogue survives only under an assumption the draft contradicts",
        "P+C (algebra), I (physical reading)", "Formal chirality-graded degree-8 polynomial on the chirality-preserving subalgebra gl(64,C) is non-zero (C11, C12) but vanishes on the maximal compact U(64) and on all real directions including Spin(7,7); every generator on which it is non-zero fails to commute with Clifford multiplication (C08), so it is not the anomaly of any operator with those generators as linear symmetries. For the draft's stated non-chiral content with H acting by conjugation on a single operator on a single space, the regulated determinant is H-invariant (spectral argument; formal in (7,7) signature)."),
    new Verdict("O4", "Fermions are chiral (Weyl) in 14 dimensions so that left and right halves carry different gauge representations",
        "does not transfer (draft states the opposite); undetermined for the effective decoupled halves",
        "source text + I", "Draft sections 9.3, 11.2, 12.9 and the summary: nu and zeta are 'unadorned non-chiral Dirac spinors' and spinor-valued one-forms; eq (9.16) carries both nu+,nu- and zeta+,zeta-. If one nevertheless took a single half as fundamental, H would have to be reduced to GL(64,C) and the formal single-half degree-8 trace is non-zero already on the central U(1) (64 theta^8) and a D = 14 gravitational anomaly is expected (L); the draft does not adopt that reading."),
    new Verdict("O5", "No anomaly cancellation mechanism is available / restricting to the spin group removes the anomaly but destroys the Shiab identification",
        "undetermined because the draft does not specify the quantum theory",
        "I+U", "In both versions the homogeneous gauge group acts on the Clifford structure only through the group-valued field epsilon, on which it acts freely (compensator). The draft does not say whether epsilon is dynamical or pure gauge, gives no measure, no regularisation and no counterterms. The dilemma 'unitary group versus spin group' is not forced by an anomaly in the draft's non-chiral setting, but nothing in the draft demonstrates quantum consistency either."),
    new Verdict("O6", "Gauge anomalies break unitarity, so the quantum theory is ill-defined",
        "does not transfer via the anomaly route; unitarity is independently open (see O7)",
        "I", "No perturbative H-anomaly is identified for the stated non-chiral content; the unitarity problem comes instead from indefinite forms."),
    new Verdict("O7", "Complexified gauge group gives non-unitarity or energy unbounded in both directions (section 3.1 of the response)",
        "transfers in modified form",
        "P+C (indefiniteness), L (consequence), source text (draft concession)", "The draft does not complexify: it uses the real form U(64,64). But every invariant symmetric form on u(64,64) is indefinite with at least 8191 directions of each sign (C14); a second-order kinetic term built from an invariant form has opposite-sign quadratic energy on compact and non-compact components. The base signature (7,7) is a second, independent source of indefiniteness. The draft concedes the difficulty (section 4.2, footnote 5) and supplies no reduction to a maximal compact subgroup, no Cartan-involution-twisted pairing and no constraint removing the non-compact components."),
    new Verdict("D1", "Four-dimensional Standard Model gauge anomaly of the content the draft lists",
        "no anomaly found: cancels exactly for every listed multiplet",
        "C+P (sum rules), L (spin-3/2 multiplicity factors), U (whether a 4D quantum theory with this content is defined)", "Each listed multiplet is a complete so(10) representation; all cubic and linear Cartan sums vanish exactly (C16, C17, C18), independent of the spin-dependent multiplicity factor. The total content of non-chiral nu and zeta is vector-like in 4D. Consistency of charged spin-3/2 fields is a separate open problem not addressed here."),
};

bool allPassed = checks.All(c => c.Passed);
string terminalStatus = allPassed
    ? "objection-transfer-audit-completed-anomaly-component-does-not-transfer-as-stated-indefinite-form-component-transfers-modified-quantum-consistency-unresolved"
    : "objection-transfer-audit-incomplete-check-failed";

var result = new
{
    phaseId = PhaseId,
    terminalStatus,
    auditCompleted = allPassed,
    checkCount = checks.Count,
    passedCheckCount = checks.Count(c => c.Passed),
    checks = checks.Select(c => new { checkId = c.CheckId, passed = c.Passed, detail = c.Detail }).ToArray(),
    verdictTable = verdictTable.Select(v => new { componentId = v.Id, component = v.Component, verdict = v.Outcome, evidenceClass = v.EvidenceClass, basis = v.Basis }).ToArray(),
    evidenceClassLegend = new { p = "proved in STUDY.md", c = "verified by exact computation in this program", l = "standard literature result recalled, not re-derived", i = "inference of this audit", u = "unresolved" },
    exactFacts = new
    {
        hermitianFormSignature = new[] { 64, 64 },
        chiralityElementAdjointness = "anti-self-adjoint",
        halfSpinorsAreNull = true,
        compactAxialRotationInGaugeGroup = false,
        chiralityPreservingSubgroup = "GL(64,C), with S- the conjugate-dual of S+",
        centraliserOfCliffordMultiplicationRealDimension = commuteAll,
        degree8AbelianPolynomial = "64[(s+i theta)^8-(-s+i theta)^8] = i(-1024 s theta^7 + 7168 s^3 theta^5 - 7168 s^5 theta^3 + 1024 s^7 theta)",
        degree8VanishesOnMaximalCompactSubgroup = compactVanishes,
        degree8VanishesOnRealDirections = nonCompactVanishes,
        traceFormSignatureOnU6464 = new[] { totalPos, totalNeg },
    },
    limitations = new[]
    {
        "The draft gives no quantisation, measure, regulator or counterterms; all anomaly statements are formal and conditional on the stated reading.",
        "In signature (7,7) the fermion operator is ultrahyperbolic; determinants and spectral regularisation are formal.",
        "The contribution of the spinor-valued one-form zeta to a 14D anomaly polynomial was not computed; only its non-chirality and 4D representation content were checked.",
        "Global (non-perturbative) anomalies were not analysed beyond the 4D doublet-parity count.",
        "No statement here is a physical prediction; this is a representation-theoretic and exact-arithmetic audit.",
    },
    promotedPhysicalMassClaimCount = 0,
};
var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
string studyDir = Locate.StudyDir();
string outDir = Path.Combine(studyDir, "output");
Directory.CreateDirectory(outDir);
File.WriteAllText(Path.Combine(outDir, "gauge_anomaly_objection_transfer_audit.json"), JsonSerializer.Serialize(result, options));
var summary = new
{
    phaseId = PhaseId,
    terminalStatus,
    auditCompleted = allPassed,
    checkCount = checks.Count,
    passedCheckCount = checks.Count(c => c.Passed),
    checks = checks.Select(c => new { checkId = c.CheckId, passed = c.Passed, detail = c.Detail.Length > 160 ? c.Detail[..160] + "..." : c.Detail }).ToArray(),
    verdictTable = verdictTable.Select(v => new { componentId = v.Id, component = v.Component, verdict = v.Outcome, evidenceClass = v.EvidenceClass }).ToArray(),
    promotedPhysicalMassClaimCount = 0,
};
File.WriteAllText(Path.Combine(outDir, "gauge_anomaly_objection_transfer_audit_summary.json"), JsonSerializer.Serialize(summary, options));

foreach (var c in checks.Where(c => !c.Passed)) Console.WriteLine($"FAILED {c.CheckId}: {c.Detail}");
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => c.Passed)}/{checks.Count}");
Console.WriteLine("promotedPhysicalMassClaimCount: 0");
return allPassed ? 0 : 1;

static long Binom(int n, int k) { long r = 1; for (int i = 1; i <= k; i++) r = r * (n - k + i) / i; return r; }

// ---------------------------------------------------------------------------------------------
sealed record Check(string CheckId, bool Passed, string Detail);
sealed record Verdict(string Id, string Component, string Outcome, string EvidenceClass, string Basis);
sealed record Row(string Color, int Weak, int N, int Mult);
sealed record AnomalySums(int Dim, BigInteger Su3Cubed, BigInteger Su3Su3U1, BigInteger Su2Su2U1, BigInteger U1Cubed, BigInteger GravU1, BigInteger WittenIndexSum)
{
    public bool AllZero => Su3Cubed.IsZero && Su3Su3U1.IsZero && Su2Su2U1.IsZero && U1Cubed.IsZero && GravU1.IsZero;
    public override string ToString() => $"[SU(3)]^3={Su3Cubed}, [SU(3)]^2U(1)={Su3Su3U1}, [SU(2)]^2U(1)={Su2Su2U1}, [U(1)]^3={U1Cubed}, [grav]^2U(1)={GravU1}, doublet-index sum={WittenIndexSum}";
}

sealed record Su3Rep(int Dim, int Anomaly, int TwoIndex, (int a, int b)[] Weights);
static class Su3
{
    public static Dictionary<string, Su3Rep> Table()
    {
        var w3 = new[] { (1, 0), (-1, 1), (0, -1) };
        var w3b = w3.Select(x => (-x.Item1, -x.Item2)).ToArray();
        var w6 = new List<(int, int)>();
        for (int i = 0; i < 3; i++) for (int j = i; j < 3; j++) w6.Add((w3[i].Item1 + w3[j].Item1, w3[i].Item2 + w3[j].Item2));
        var w6b = w6.Select(x => (-x.Item1, -x.Item2)).ToArray();
        var w8 = new List<(int, int)>();
        foreach (var x in w3) foreach (var y in w3b) w8.Add((x.Item1 + y.Item1, x.Item2 + y.Item2));
        w8.Remove((0, 0));
        // (dimension, cubic anomaly coefficient A(R), twice the Dynkin index 2T(R))
        return new Dictionary<string, Su3Rep>
        {
            ["1"] = new(1, 0, 0, new[] { (0, 0) }),
            ["3"] = new(3, 1, 1, w3),
            ["3b"] = new(3, -1, 1, w3b),
            ["6"] = new(6, 7, 5, w6.ToArray()),
            ["6b"] = new(6, -7, 5, w6b),
            ["8"] = new(8, 0, 6, w8.ToArray()),
        };
    }
}

static class Locate
{
    public static string StudyDir()
    {
        const string csproj = "Phase631GaugeAnomalyObjectionTransferAudit.csproj";
        foreach (string start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            var d = new DirectoryInfo(start);
            while (d != null)
            {
                if (File.Exists(Path.Combine(d.FullName, csproj))) return d.FullName;
                string candidate = Path.Combine(d.FullName, "studies", "phase631_gauge_anomaly_objection_transfer_audit_001");
                if (File.Exists(Path.Combine(candidate, csproj))) return candidate;
                d = d.Parent;
            }
        }
        throw new InvalidOperationException("study directory not found");
    }
}

/// <summary>Deterministic generator for reproducible sample selection (samples are verified exactly; no statistics).</summary>
sealed class Lcg
{
    private ulong _s;
    public Lcg(ulong seed) { _s = seed * 6364136223846793005UL + 1442695040888963407UL; }
    public int Next(int bound) { _s = _s * 6364136223846793005UL + 1442695040888963407UL; return (int)((_s >> 33) % (ulong)bound); }
}

/// <summary>Signed permutation matrix: entry (i, P[i]) = S[i].</summary>
sealed class Mono
{
    public readonly int[] P; public readonly sbyte[] S;
    public Mono(int[] p, sbyte[] s) { P = p; S = s; }
    public static Mono Identity(int n) => new(Enumerable.Range(0, n).ToArray(), Enumerable.Repeat((sbyte)1, n).ToArray());
    public Mono Mul(Mono b)
    {
        int n = P.Length; var p = new int[n]; var s = new sbyte[n];
        for (int i = 0; i < n; i++) { int j = P[i]; p[i] = b.P[j]; s[i] = (sbyte)(S[i] * b.S[j]); }
        return new Mono(p, s);
    }
    public Mono T()
    {
        int n = P.Length; var p = new int[n]; var s = new sbyte[n];
        for (int i = 0; i < n; i++) { p[P[i]] = i; s[P[i]] = S[i]; }
        return new Mono(p, s);
    }
    public bool Eq(Mono b) { for (int i = 0; i < P.Length; i++) if (P[i] != b.P[i] || S[i] != b.S[i]) return false; return true; }
    public bool EqNeg(Mono b) { for (int i = 0; i < P.Length; i++) if (P[i] != b.P[i] || S[i] != -b.S[i]) return false; return true; }
    public bool IsDiagonal() { for (int i = 0; i < P.Length; i++) if (P[i] != i) return false; return true; }
}

static class Clifford
{
    /// <summary>Real generators of Cl(n,n) on R^(2^n): g[k] = s3^(k) (x) s1 (x) 1 (square +1), g[n+k] = s3^(k) (x) eps (x) 1 (square -1).</summary>
    public static Mono[] Generators(int n)
    {
        int d = 1 << n; var g = new Mono[2 * n];
        for (int k = 0; k < n; k++)
        {
            var p = new int[d]; var sp = new sbyte[d]; var sn = new sbyte[d];
            for (int i = 0; i < d; i++)
            {
                p[i] = i ^ (1 << k);
                int below = BitOperations.PopCount((uint)(i & ((1 << k) - 1)));
                sbyte s3 = (sbyte)((below & 1) == 0 ? 1 : -1);
                sp[i] = s3;
                sn[i] = (sbyte)(((i >> k) & 1) == 0 ? s3 : -s3);
            }
            g[k] = new Mono(p, sp);
            g[n + k] = new Mono((int[])p.Clone(), sn);
        }
        return g;
    }
}

/// <summary>Gaussian integer with BigInteger parts.</summary>
readonly record struct Gi(BigInteger Re, BigInteger Im)
{
    public Gi(long re, long im) : this((BigInteger)re, (BigInteger)im) { }
    public Gi Add(Gi o) => new(Re + o.Re, Im + o.Im);
    public Gi Mul(Gi o) => new(Re * o.Re - Im * o.Im, Re * o.Im + Im * o.Re);
    public Gi Scale(int k) => new(Re * k, Im * k);
    public bool IsZero => Re.IsZero && Im.IsZero;
}

/// <summary>Polynomial in five commuting variables (exponents 0..8) with Gaussian-integer coefficients.</summary>
sealed class Poly
{
    public readonly Dictionary<int, Gi> Terms = new();
    public static Poly Zero() => new();
    public static int Key(int a, int b, int c, int d, int e) => a + 9 * (b + 9 * (c + 9 * (d + 9 * e)));
    public static int[] Exps(int key) { var r = new int[5]; for (int i = 0; i < 5; i++) { r[i] = key % 9; key /= 9; } return r; }
    public void AddTerm(int key, Gi c) { Terms[key] = Terms.TryGetValue(key, out var v) ? v.Add(c) : c; }
    public void AddPoly(Poly p, int scale) { foreach (var kv in p.Terms) AddTerm(kv.Key, kv.Value.Scale(scale)); }
    public Poly Mul(Poly o)
    {
        var r = new Poly();
        foreach (var a in Terms)
        {
            var ea = Exps(a.Key);
            foreach (var b in o.Terms)
            {
                var eb = Exps(b.Key);
                r.AddTerm(Key(ea[0] + eb[0], ea[1] + eb[1], ea[2] + eb[2], ea[3] + eb[3], ea[4] + eb[4]), a.Value.Mul(b.Value));
            }
        }
        return r;
    }
    public void Prune() { foreach (int k in Terms.Where(kv => kv.Value.IsZero).Select(kv => kv.Key).ToList()) Terms.Remove(k); }
    public Gi Coefficient(int key) => Terms.TryGetValue(key, out var v) ? v : new Gi(0, 0);
}

/// <summary>Gaussian integer with checked 64-bit parts (dense matrix arithmetic).</summary>
readonly record struct Gl(long Re, long Im)
{
    public Gl Add(Gl o) => checked(new Gl(Re + o.Re, Im + o.Im));
    public Gl Mul(Gl o) => checked(new Gl(Re * o.Re - Im * o.Im, Re * o.Im + Im * o.Re));
    public bool IsZero => Re == 0 && Im == 0;
    public override string ToString() => Im == 0 ? $"{Re}" : Re == 0 ? $"{Im}i" : $"{Re}{(Im < 0 ? "-" : "+")}{System.Math.Abs(Im)}i";
}

/// <summary>Dense Gaussian-integer matrix, exact checked arithmetic.</summary>
sealed class GMat
{
    private readonly int _n; private readonly long[] _re; private readonly long[] _im;
    public GMat(int n) { _n = n; _re = new long[n * n]; _im = new long[n * n]; }
    public Gl Get(int i, int j) => new(_re[i * _n + j], _im[i * _n + j]);
    public void AddMono(Mono m, Gl c)
    {
        for (int i = 0; i < _n; i++) { int k = i * _n + m.P[i]; checked { _re[k] += c.Re * m.S[i]; _im[k] += c.Im * m.S[i]; } }
    }
    public GMat Mul(GMat o)
    {
        var r = new GMat(_n);
        for (int i = 0; i < _n; i++)
            for (int k = 0; k < _n; k++)
            {
                long ar = _re[i * _n + k], ai = _im[i * _n + k];
                if (ar == 0 && ai == 0) continue;
                for (int j = 0; j < _n; j++)
                {
                    long br = o._re[k * _n + j], bi = o._im[k * _n + j];
                    if (br == 0 && bi == 0) continue;
                    checked { r._re[i * _n + j] += ar * br - ai * bi; r._im[i * _n + j] += ar * bi + ai * br; }
                }
            }
        return r;
    }
    public GMat Pow8() { var a = Mul(this); var b = a.Mul(a); return b.Mul(b); }
    /// <summary>X^dagger B + B X = 0 for a real signed-permutation B.</summary>
    public bool IsAntiSelfAdjoint(Mono b)
    {
        // (X^dagger B)_{ij} = conj(X_{k i}) B_{k j} with k = B^T-row of j; (B X)_{ij} = B_{i,P[i]} X_{P[i], j}
        var bt = b.T();
        for (int i = 0; i < _n; i++)
            for (int j = 0; j < _n; j++)
            {
                int k = bt.P[j]; // B_{k j} = bt.S[j]
                long re1 = _re[k * _n + i] * bt.S[j], im1 = -_im[k * _n + i] * bt.S[j];
                long re2 = _re[b.P[i] * _n + j] * b.S[i], im2 = _im[b.P[i] * _n + j] * b.S[i];
                if (re1 + re2 != 0 || im1 + im2 != 0) return false;
            }
        return true;
    }
}
