using System.Diagnostics;
using System.Text.Json;
using P662;

// Phase662 - one-form spinor: healthy propagating content of the pair (nu+, zeta-) at free level, base
// dependence only, abstract-bundle reading. OUR construction; not the author's theory; no prediction; no
// comparison with observation. Exact arithmetic (rationals, Gaussian rationals, integers, one rank modulo a
// prime that is closed by an explicit lower bound).

var sw = Stopwatch.StartNew();
var checks = new List<Dictionary<string, object>>();
var tables = new Dictionary<string, object>();
void Check(string id, bool passed, string detail)
{
    checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["passed"] = passed, ["detail"] = detail });
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}

ulong seed = 662662662UL;
int RandInt(int lo, int hi)
{
    seed = seed * 6364136223846793005UL + 1442695040888963407UL;
    return lo + (int)((seed >> 33) % (ulong)(hi - lo + 1));
}
Q RandQ() => new Q(RandInt(-6, 6), RandInt(1, 4));
Q RandQnz() { while (true) { var q = RandQ(); if (!q.IsZero) return q; } }
GQ RandG() => new GQ(RandQ(), RandQ());
GQ RandGnz() { while (true) { var g = RandG(); if (!g.IsZero) return g; } }

// =====================================================================================================
// A. Bookkeeping by formal characters
// =====================================================================================================
var gR = Reps.Residual; var gL = Reps.Label;
Poly nuF = Reps.BaseL * Reps.Fib16(false);                       // nu+ : (L;16)
Poly psiF = Reps.BaseV * Reps.BaseR * Reps.Fib16(false);         // zeta-_mu : right-handed vector-spinor in the 16
Poly zAF = Reps.BaseL * Reps.Fib10 * Reps.Fib16(true);           // zeta-_A : left-handed, 10 (x) 16bar
Poly zetaReal = psiF + psiF.Conj() + zAF + zAF.Conj();
string zetaLabel = Reps.Content(gL, zetaReal);
var zl = zetaReal.Decompose(gL).ToDictionary(x => Reps.Name(gL, x.Lam2), x => x.Mult);
bool a1 = zl.Count == 6
          && zl.GetValueOrDefault("(1/2,0);16") == 2 && zl.GetValueOrDefault("(0,1/2);16bar") == 2
          && zl.GetValueOrDefault("(1/2,0);144bar") == 1 && zl.GetValueOrDefault("(0,1/2);144") == 1
          && zl.GetValueOrDefault("(1,1/2);16bar") == 1 && zl.GetValueOrDefault("(1/2,1);16") == 1;
Check("A1-zeta-minus-content-matches-phase660-table", a1,
    $"[computed] zeta- (real field, complexified) under base Lorentz + label algebra: {zetaLabel}. Phase660 row: 2 (L;16) + (L;144bar) + ((1,1/2);16bar) plus conjugates.");
string nuLabel = Reps.Content(gL, nuF + nuF.Conj());
Check("A2-nu-plus-content", nuLabel == "[(0,1/2);16bar] + [(1/2,0);16]" || nuLabel == "[(1/2,0);16] + [(0,1/2);16bar]",
    $"[computed] nu+ : {nuLabel}: one Weyl field with its conjugate.");
string psiLabel = Reps.Content(gL, psiF);
var pl = psiF.Decompose(gL).ToDictionary(x => Reps.Name(gL, x.Lam2), x => x.Mult);
Check("A3-zeta-mu-is-right-handed-vector-spinor-in-16", pl.Count == 2 && pl.GetValueOrDefault("(1/2,1);16") == 1 && pl.GetValueOrDefault("(1/2,0);16") == 1,
    $"[computed] zeta_mu as a complex field: {psiLabel}; its gamma-trace is (1/2,0);16, the same type as nu.");
string zALabel = Reps.Content(gL, zAF);
var zaLab = zAF.Decompose(gL).ToDictionary(x => Reps.Name(gL, x.Lam2), x => x.Mult);
Check("A4-zeta-A-is-16-trace-plus-144bar", zaLab.Count == 2 && zaLab.GetValueOrDefault("(1/2,0);16") == 1 && zaLab.GetValueOrDefault("(1/2,0);144bar") == 1,
    $"[computed] zeta_A as a complex field: {zALabel}.");

string nuRes = Reps.Content(gR, nuF), psiRes = Reps.Content(gR, psiF), zARes = Reps.Content(gR, zAF);
var zr = zAF.Decompose(gR).ToDictionary(x => Reps.Name(gR, x.Lam2), x => x.Mult);
bool a5 = zr.GetValueOrDefault("(1/2,0);(4,2,1)") == 2 && zr.GetValueOrDefault("(1/2,0);(4bar,1,2)") == 2 && zr.Count == 6 && zr.Values.Sum() == 8;
Check("A5-residual-group-content-144bar-holds-a-further-16-like-piece", a5,
    $"[computed] under base Lorentz + so(6)+so(4): nu = {nuRes}; zeta_mu = {psiRes}; zeta_A = {zARes}. The classes (4,2,1) and (4bar,1,2) occur twice in zeta_A: once in the gamma-trace and once inside the 144bar.");
// 144bar alone
Poly f144bar = Reps.Fib10 * Reps.Fib16(true) - Reps.Fib16(false);
string c144 = string.Join(" + ", f144bar.Decompose(new Grp((2, 3), (5, 2))).Select(x => (x.Mult == 1 ? "" : x.Mult + "x") + Reps.InternalName(x.Lam2)));
tables["restrictedContent"] = new Dictionary<string, object>
{
    ["nuPlusLabel"] = nuLabel, ["zetaMinusLabel"] = zetaLabel, ["zetaMuComplexFieldLabel"] = psiLabel, ["zetaAComplexFieldLabel"] = zALabel,
    ["nuResidual"] = nuRes, ["zetaMuResidual"] = psiRes, ["zetaAResidual"] = zARes, ["oneFortyFourBarUnderResidualGroup"] = c144,
};

// invariants by characters
Poly fAll = nuF + psiF + zAF;
long sesq1Res = (fAll.Conj() * Reps.BaseV * fAll).Singlets(gR);
long sesq1Lab = (fAll.Conj() * Reps.BaseV * fAll).Singlets(gL);
long sesq0Res = (fAll.Conj() * fAll).Singlets(gR);
long hol0Res = (fAll * fAll).Singlets(gR);
long hol1Res = (fAll * Reps.BaseV * fAll).Singlets(gR);
Check("A6-parameter-counts-by-characters", sesq1Res == 54 && sesq1Lab == 17,
    $"[computed] first-order sesquilinear invariants of {{nu, zeta_mu, zeta_A}}: {sesq1Res} under base Lorentz x so(6)+so(4) (= 25 + 25 + 4), {sesq1Lab} with the internal labels of so(6,4) (= 16 + 1). Each is one real parameter of the Hermitian action.");
Check("A7-no-zeroth-order-invariant-opposite-handedness", sesq0Res == 0 && hol0Res == 0 && hol1Res == 0,
    $"[computed] (nu+, zeta-), residual group: sesquilinear zeroth-order {sesq0Res}, holomorphic zeroth-order {hol0Res}, holomorphic first-order {hol1Res}. No mass-type term; the dressing adds none while base Lorentz invariance is kept.");
// equal handedness comparison
Poly psiE = Reps.BaseV * Reps.BaseR * Reps.Fib16(true);
Poly zAE = Reps.BaseL * Reps.Fib10 * Reps.Fib16(false);
long eqNuPsi = (nuF * psiE).Singlets(gR), eqNuZA = (nuF * zAE).Singlets(gR), eqPsiZA = (psiE * zAE).Singlets(gR);
long eqNuPsiLab = (nuF * psiE).Singlets(gL), eqNuZALab = (nuF * zAE).Singlets(gL);
long eqCross1 = (nuF.Conj() * Reps.BaseV * psiE).Singlets(gR) + (nuF * Reps.BaseV * psiE).Singlets(gR);
long opCross1 = (nuF.Conj() * Reps.BaseV * psiF).Singlets(gR);
Check("A8-equal-handedness-has-mass-type-pairings-and-no-derivative-cross-term", eqNuPsi > 0 && eqNuZA > 0 && eqCross1 == 0 && opCross1 > 0,
    $"[computed] (nu+, zeta+): zeroth-order holomorphic invariants nu.zeta_mu {eqNuPsi}, nu.zeta_A {eqNuZA}, zeta_mu.zeta_A {eqPsiZA} (label algebra: {eqNuPsiLab}, {eqNuZALab}); first-order nu-zeta_mu cross invariants {eqCross1}. (nu+, zeta-): first-order nu-zeta_mu cross invariants {opCross1} per the two internal classes together, zeroth-order none.");
tables["invariantCounts"] = new Dictionary<string, object>
{
    ["firstOrderResidualGroup"] = sesq1Res, ["firstOrderLabelAlgebra"] = sesq1Lab, ["zerothOrderSesquilinear"] = sesq0Res,
    ["zerothOrderHolomorphic"] = hol0Res, ["firstOrderHolomorphic"] = hol1Res,
    ["equalHandednessMassTypeNuZetaMu"] = eqNuPsi, ["equalHandednessMassTypeNuZetaA"] = eqNuZA, ["equalHandednessMassTypeZetaMuZetaA"] = eqPsiZA,
    ["equalHandednessFirstOrderCross"] = eqCross1, ["oppositeHandednessFirstOrderCrossNuZetaMu"] = opCross1,
};

// =====================================================================================================
// B. Internal forms on the fibre-index one-form spinor (real 32-dimensional model = realified 16)
// =====================================================================================================
var gam = Internal.Gammas();
bool cl = true; int symCount = 0, antiCount = 0;
for (int i = 0; i < 10; i++)
{
    var sq = Internal.Mul(gam[i], gam[i]);
    cl &= Internal.Eq(sq, Internal.Lin(i < 6 ? 1 : -1, Internal.Id(32), 0, Internal.Id(32)));
    cl &= Internal.Eq(Internal.T(gam[i]), Internal.Lin(i < 6 ? 1 : -1, gam[i], 0, gam[i]));
    for (int j = i + 1; j < 10; j++)
    {
        var ab = Internal.Mul(gam[i], gam[j]);
        cl &= Internal.IsZero(Internal.Lin(1, ab, 1, Internal.Mul(gam[j], gam[i])));
        bool anti = Internal.Eq(Internal.T(ab), Internal.Lin(-1, ab, 0, ab));
        bool sym = Internal.Eq(Internal.T(ab), ab);
        bool compact = (i < 6) == (j < 6);
        cl &= compact ? anti : sym;
        if (anti) antiCount++; if (sym) symCount++;
    }
}
Check("B1-cl64-model-and-compact-invariance-of-identity-form", cl && antiCount == 21 && symCount == 24,
    $"[computed] 10 real 32x32 generators, 6 symmetric (square +1), 4 antisymmetric (square -1); of the 45 products {antiCount} are antisymmetric (the compact so(6)+so(4): they preserve the identity form) and {symCount} symmetric (non-compact: they do not). The dressed form is the identity on this model, hence positive on EVERY invariant subspace [proved].");
var qt10 = Internal.TraceBlock(gam, _ => true);
var qp6 = Internal.TraceBlock(gam, a => a < 6);
var qn4 = Internal.TraceBlock(gam, a => a >= 6);
var iP = Internal.IndexProjector(a => a < 6);
var iN = Internal.IndexProjector(a => a >= 6);
var fUn = Internal.Lin(1, iP, -1, iN); // undressed index metric (6,4) on the dressed spinor form
var r1x6 = Internal.Lin(6, iP, -1, qp6);
var r2x4 = Internal.Lin(4, iN, -1, qn4);
var r3x60 = Internal.Lin(1, Internal.Lin(10, qp6, 15, qn4), -6, qt10);
bool pj = Internal.Eq(Internal.Mul(qt10, qt10), Internal.Lin(10, qt10, 0, qt10))
          && Internal.Eq(Internal.Mul(r1x6, r1x6), Internal.Lin(6, r1x6, 0, r1x6))
          && Internal.Eq(Internal.Mul(r2x4, r2x4), Internal.Lin(4, r2x4, 0, r2x4))
          && Internal.Eq(Internal.Mul(r3x60, r3x60), Internal.Lin(60, r3x60, 0, r3x60))
          && Internal.Eq(Internal.T(qt10), qt10) && Internal.Eq(Internal.T(r3x60), r3x60);
long rkT = Internal.Trace(qt10) / 10, rk1 = Internal.Trace(r1x6) / 6, rk2 = Internal.Trace(r2x4) / 4, rk3 = Internal.Trace(r3x60) / 60;
// 60 (1 - Q_T) = 10 (6 R1) + 15 (4 R2) + (60 R3)
bool complete = Internal.Eq(Internal.Lin(60, Internal.Id(320), -6, qt10), Internal.Lin(1, Internal.Lin(10, r1x6, 15, r2x4), 1, r3x60));
bool inside = Internal.IsZero(Internal.Mul(qt10, r1x6)) && Internal.IsZero(Internal.Mul(qt10, r2x4)) && Internal.IsZero(Internal.Mul(qt10, r3x60));
Check("B2-gamma-trace-and-gamma-traceless-split-orthogonal-for-dressed-form", pj && complete && inside && rkT == 32 && rk1 == 160 && rk2 == 96 && rk3 == 32,
    $"[computed] symmetric projectors on R^10 (x) R^32: gamma-trace part rank {rkT} (complex 16), gamma-traceless part = R1 (rank {rk1}) + R2 (rank {rk2}) + R3 (rank {rk3}) (complex 144). Dressed form (identity): (16,0) on the gamma-trace part, (144,0) on the gamma-traceless part, and the two are orthogonal.");
bool un1 = Internal.Eq(Internal.Mul(Internal.Mul(qt10, fUn), qt10), Internal.Lin(2, qt10, 0, qt10));   // Q_T F Q_T = (1/5) Q_T
bool un2 = Internal.Eq(Internal.Mul(fUn, r1x6), r1x6) && Internal.Eq(Internal.Mul(fUn, r2x4), Internal.Lin(-1, r2x4, 0, r2x4));
bool un3 = Internal.Eq(Internal.Mul(Internal.Mul(r3x60, fUn), r3x60), Internal.Lin(-12, r3x60, 0, r3x60)); // R3 F R3 = -(1/5) R3
bool un4 = Internal.IsZero(Internal.Mul(Internal.Mul(r1x6, fUn), r3x60)) && Internal.IsZero(Internal.Mul(Internal.Mul(r2x4, fUn), r3x60))
           && Internal.IsZero(Internal.Mul(Internal.Mul(r1x6, fUn), r2x4));
bool un5 = !Internal.IsZero(Internal.Mul(Internal.Mul(qt10, fUn), r3x60));
long trF = Internal.Trace(fUn);
bool un6 = Internal.Eq(Internal.Mul(Internal.Mul(qp6, fUn), qp6), Internal.Lin(6, qp6, 0, qp6)) && Internal.Eq(Internal.Mul(Internal.Mul(qn4, fUn), qn4), Internal.Lin(-4, qn4, 0, qn4));
Check("B3-undressed-index-gives-negative-norm-components", un1 && un2 && un3 && un4 && un5 && un6 && trF == 64,
    "[computed] index left with the (6,4) metric, spinor form dressed: whole zeta_A (96,64) complex; gamma-trace part positive (16,0) (form = 1/5 of the dressed one); gamma-traceless part (80,64) = R1 (+80) + R2 (-48) + R3 (-16); the gamma-trace and gamma-traceless parts are NOT orthogonal for this form. In the residual-group classes (4,2,1) and (4bar,1,2) (multiplicity 2 in zeta_A) the P-trace direction is positive and the N-trace direction negative.");
tables["internalForms"] = new Dictionary<string, object>
{
    ["dressedTracePart"] = "(16,0)", ["dressedTracelessPart"] = "(144,0)", ["dressedWhole"] = "(160,0)",
    ["undressedIndexWhole"] = "(96,64)", ["undressedIndexTracePart"] = "(16,0)", ["undressedIndexTracelessPart"] = "(80,64)",
    ["undressedIndexResidualClassMultiplicitySpace"] = "(1,1): P-trace positive, N-trace negative",
    ["note"] = "complex dimensions; computed on the real 32-dimensional model (all ranks halved)",
};

// =====================================================================================================
// C. The family of free Lagrangians: derivation of the invariants
// =====================================================================================================
var f0 = new Fields(0); var f1 = new Fields(1); var f2 = new Fields(2); var f3 = new Fields(3);
int vecSign = f0.Invariant(f0.T1, 1) ? 1 : -1;
bool gtl = true;
{
    var tr = LA.Zero(4, f2.N);
    for (int mu = 0; mu < 4; mu++) tr = LA.Add(tr, LA.Mul(f2.GamUp[mu], f2.PsiHat[mu]));
    gtl = LA.IsZero(tr);
}
bool wordsInv = true;
foreach (var f in new[] { f0, f2 })
{
    wordsInv &= f.Invariant(f.T1, vecSign) && f.Invariant(f.T2, vecSign) && f.Invariant(f.T3, vecSign) && f.Invariant(f.Qw, vecSign) && f.Invariant(p => f.Y(0, p), vecSign);
    for (int w = 1; w <= f.NWeyl; w++)
        wordsInv &= f.Invariant(p => f.X1(w, p), vecSign) && f.Invariant(p => f.X2(w, p), vecSign) && f.Invariant(p => f.Y(w, p), vecSign) && f.Invariant(p => f.Z(w, 0, p), vecSign) && f.Invariant(p => f.Z(w, w, p), vecSign);
}
Check("C1-words-are-lorentz-invariant-and-psihat-gamma-traceless", wordsInv && gtl && !f0.Invariant(f0.T1, -vecSign),
    $"[computed] every word (T1, T2, T3, X1, X2, Q, Y, Z) satisfies D^dagger K(p) + K(p) D + K(delta p) = 0 for all six generators at a rational momentum; the relative sign of the vector and spinor actions ({vecSign}) is fixed by this and the other sign fails.");

List<GQ[,]> HermitianBasis(Fields f, Q[] p)
{
    var l = new List<GQ[,]> { f.Qw(p) };
    for (int i = 0; i <= f.NWeyl; i++)
    {
        var y = f.Y(i, p);
        l.Add(LA.Add(y, LA.Dagger(y)));
        l.Add(LA.Scale(LA.Sub(y, LA.Dagger(y)), GQ.I));
    }
    for (int i = 0; i <= f.NWeyl; i++)
    {
        l.Add(f.Z(i, i, p));
        for (int j = i + 1; j <= f.NWeyl; j++)
        {
            var z = f.Z(i, j, p);
            l.Add(LA.Add(z, LA.Dagger(z)));
            l.Add(LA.Scale(LA.Sub(z, LA.Dagger(z)), GQ.I));
        }
    }
    return l;
}
int WordRank(Fields f)
{
    var bases = Enumerable.Range(0, 4).Select(mu => HermitianBasis(f, Fields.Unit(mu))).ToList();
    int cnt = bases[0].Count, n2 = f.N * f.N;
    var m = LA.Zero(cnt, 4 * n2);
    for (int k = 0; k < cnt; k++)
        for (int mu = 0; mu < 4; mu++)
            for (int i = 0; i < f.N; i++) for (int j = 0; j < f.N; j++) m[k, mu * n2 + i * f.N + j] = bases[mu][k][i, j];
    return LA.Rank(m);
}
var (unk0, rank0) = ModP.InvariantSymbolRank(f0, 1, vecSign);
var (unk1, rank1) = ModP.InvariantSymbolRank(f1, 1, vecSign);
int wr0 = WordRank(f0), wr1 = WordRank(f1), wr2 = WordRank(f2), wr3 = WordRank(f3);
Check("C2-weyl-vector-spinor-has-exactly-four-real-first-order-invariants", unk0 - rank0 == 4 && wr0 == 4,
    $"[computed + proved] covariance conditions on a general first-order symbol of a right-handed vector-spinor: {unk0} unknowns, rank {rank0} modulo 2^31-1, so at most {unk0 - rank0} invariants; the 4 constructed Hermitian words are independent (exact rank {wr0}); hence exactly 4 complex sesquilinear = 4 real Hermitian parameters: T1, Re T2, Im T2, T3 (one more than the three words usually quoted; for a Weyl field the fourth is the imaginary part of the mixed coefficient).");
Check("C3-family-dimension-n-plus-2-squared", unk1 - rank1 == 9 && wr1 == 9 && wr2 == 16 && wr3 == 25,
    $"[computed] with n Weyl fields of the same type: n=1: nullity bound {unk1 - rank1}, word rank {wr1}; n=2: word rank {wr2}; n=3: word rank {wr3} (n = 2, 3 upper bounds from the character count A6: 16 and 25 per class). (n+2)^2 real parameters.");
var (unkz, rankz) = ModP.InvariantSymbolRank(f1, 0, vecSign);
Check("C4-no-lorentz-scalar-sesquilinear-zeroth-order-term", unkz == rankz,
    $"[computed] zeroth-order sesquilinear symbols on (vector-spinor + Weyl): {unkz} unknowns, rank {rankz} modulo p (full rank modulo p implies full rank exactly): none.");

// T basis <-> irreducible basis
{
    var p = new Q[] { 2, new Q(1, 3), -5, new Q(7, 2) };
    Q c1 = RandQnz(), c3 = RandQ(); GQ c2 = RandG();
    var x1 = new[] { RandG(), RandG() }; var x2 = new[] { RandG(), RandG() };
    var W = LA.Zero(2, 2); W[0, 0] = RandQ(); W[1, 1] = RandQ(); W[0, 1] = RandG(); W[1, 0] = W[0, 1].Conj;
    var kt = f2.KT(c1, c2, c3, x1, x2, W, p);
    var b = new GQ[3]; var A = LA.Zero(3, 3);
    var half = new Q(1, 2); var quarter = new Q(1, 4); var eighth = new Q(1, 8);
    b[0] = new GQ(c1 * half, Q.Zero) + c2; b[1] = x1[0]; b[2] = x1[1];
    A[0, 0] = c3 - c1 * eighth + c2.Re * half;
    for (int w = 1; w <= 2; w++) { A[w, 0] = x1[w - 1] * new GQ(quarter, Q.Zero) + x2[w - 1]; A[0, w] = A[w, 0].Conj; }
    for (int w = 0; w < 2; w++) for (int v = 0; v < 2; v++) A[w + 1, v + 1] = W[w, v];
    var ki = f2.KIrr(c1, b, A, p);
    Check("C5-t-basis-to-irreducible-basis-map", LA.Equal(kt, ki) && LA.IsHermitian(kt),
        "[computed] at a random rational point: a = c1; b_lambda = c1/2 + c2; b_I = x1_I; A_lambda,lambda = c3 - c1/8 + Re(c2)/2; A_I,lambda = x1_I/4 + x2_I; A_IJ = W_IJ.");
}
tables["lagrangianFamily"] = new Dictionary<string, object>
{
    ["fieldsPerInternalClass"] = "one right-handed vector-spinor psi_mu = psihat_mu (gamma-traceless, (1/2,1)) + gamma_mu lambda / 4, and n left-handed Weyl fields; lambda = gamma.psi is a left-handed Weyl field of the same type",
    ["irreducibleWords"] = new[] { "a * psihat-bar p-slash psihat", "b_I * Phi_I-bar p.psihat + h.c. (Phi_0 = lambda)", "A_IJ * Phi_I-bar p-slash Phi_J (Hermitian)" },
    ["realParametersPerClass"] = "(n+2)^2",
    ["labelFamily"] = "n = 2 (nu, chi): 16, plus 1 for the 144-type field: 17",
    ["residualGroupFamily"] = "classes (4,2,1) and (4bar,1,2): n = 3 each (nu, chi, the 144-borne piece): 25 + 25; four further classes with one Weyl field each: 4; total 54",
    ["massTypeTerms"] = "none for (nu+, zeta-)",
    ["invariantUnderFieldRedefinitions"] = "one real invariant, b^dagger A^-1 b / a, plus signature data",
};

// =====================================================================================================
// D. Controls and the vector-spinor core
// =====================================================================================================
var hb = new Dictionary<int, (GQ[,] S, int[] TwoH)>();
foreach (var f in new[] { f0, f1, f2, f3 }) hb[f.NWeyl] = f.HelicityBasis(vecSign);
MemberResult Run(Fields f, Func<Q[], GQ[,]> k)
{
    var (s, th) = hb[f.NWeyl];
    return Member.Analyze(f, k(Fields.Unit(0)), k(Fields.Unit(3)), s, th);
}
MemberResult RunIrr(Fields f, Q a, GQ[] b, GQ[,] A) => Run(f, p => f.KIrr(a, b, A, p));
GQ[,] Diag(params Q[] d) { var m = LA.Zero(d.Length, d.Length); for (int i = 0; i < d.Length; i++) m[i, i] = d[i]; return m; }
GQ[] Vec(params GQ[] v) => v;
var noW = LA.Zero(0, 0);

// single Weyl field
var weyl = RunIrr(f1, Q.Zero, Vec(0, 0), Diag(0, 1));
var weylNeg = RunIrr(f1, Q.Zero, Vec(0, 0), Diag(0, -1));
int rootL = weyl.Blocks[1].Pos[0] == 1 ? 0 : 1; // root index (0: E=+k, 1: E=-k) of a left-handed Weyl field at label h=+1/2
Check("K1-control-single-weyl-field", weyl.Healthy && !weyl.Strict && weyl.N12 == 1 && weyl.N32 == 0 && weyl.Mirror && !weylNeg.Healthy && weylNeg.NegTotal == 2,
    $"[computed] one Weyl field alone: {weyl.Summary()} (the vector-spinor is absent from this action, hence not strict). Sign-reversed: {weylNeg.Summary()}.");

// gauge-invariant vector-spinor
var rsPlus = Run(f0, p => f0.KT(1, -GQ.One, 1, Array.Empty<GQ>(), Array.Empty<GQ>(), noW, p));
var rsMinus = Run(f0, p => f0.KT(-1, GQ.One, -1, Array.Empty<GQ>(), Array.Empty<GQ>(), noW, p));
int sigma = rsPlus.Healthy ? 1 : -1;
var rs = sigma == 1 ? rsPlus : rsMinus;
int root32 = rs.Blocks[3].Pos[0] == 1 ? 0 : 1;
bool rsOk = (rsPlus.Healthy ^ rsMinus.Healthy) && rs.Strict && rs.N32 == 1 && rs.N12 == 0 && rs.Mirror
            && rs.Blocks[1].GaugeDim == 1 && rs.Blocks[-1].GaugeDim == 1 && rs.Blocks[1].ReducedSize == 0 && rs.Blocks[3].GaugeDim == 0;
Check("K2-control-gauge-invariant-vector-spinor-two-helicity-states-no-spin-half-shell", rsOk,
    $"[computed] (c1,c2,c3) = {sigma}*(1,-1,1): {rs.Summary()}; h=+1/2 block: {rs.Blocks[1].Describe()}; h=+3/2 block: {rs.Blocks[3].Describe()}. The other overall sign: {(sigma == 1 ? rsMinus : rsPlus).Summary()}.");
bool chirOpp = root32 != rootL; // particle helicity sign h*r: Weyl at h=+1/2 vs vector-spinor at h=+3/2
{
    // explicit gauge vector p_mu epsilon
    bool gv = true;
    for (int t = 0; t < 5; t++)
    {
        var p = new Q[] { RandQnz(), RandQ(), RandQ(), RandQnz() };
        var k = f0.KT(1, -GQ.One, 1, Array.Empty<GQ>(), Array.Empty<GQ>(), noW, p);
        for (int sp = 0; sp < 2; sp++)
        {
            var g = LA.Zero(8, 1);
            for (int mu = 0; mu < 4; mu++) g[2 * mu + sp, 0] = p[mu];
            gv &= LA.IsZero(LA.Mul(k, g));
        }
    }
    Check("K3-gauge-direction-is-d-epsilon-with-right-handed-16-parameter", gv && chirOpp,
        "[computed] K(p) (p_mu epsilon) = 0 at 5 random rational momenta for both components of epsilon. epsilon has the index structure of zeta_mu itself (right-handed, 16), i.e. the SAME fourteen-dimensional handedness as zeta. The helicity-3/2 mode has the chirality type opposite to a left-handed Weyl field of the 16 (it is a left-handed multiplet of the 16bar).");
}
// naive and generic non-gauge-invariant members
var naive = Run(f0, p => f0.KT(1, GQ.Zero, 0, Array.Empty<GQ>(), Array.Empty<GQ>(), noW, p));
var naiveM = Run(f0, p => f0.KT(-1, GQ.Zero, 0, Array.Empty<GQ>(), Array.Empty<GQ>(), noW, p));
int genericUnhealthy = 0, genericRegular = 0, genericOff = 0, genericOn = 0, genericOnConsistent = 0; const int genericTrials = 24;
var genericKinds = new Dictionary<string, int>();
for (int t = 0; t < genericTrials; t++)
{
    Q c1 = RandQnz(), c3 = RandQ(); GQ c2 = RandG();
    var r = Run(f0, p => f0.KT(c1, c2, c3, Array.Empty<GQ>(), Array.Empty<GQ>(), noW, p));
    // irreducible data of this member: a = c1, b = c1/2 + c2, alpha = c3 - c1/8 + Re(c2)/2
    GQ bb = new GQ(c1 / 2, Q.Zero) + c2; Q alp = c3 - c1 / 8 + c2.Re / 2;
    if (2 * c1 * alp == 3 * bb.NormSq)
    {
        // a random sample that happens to lie ON the gauge hypersurface (possible with small rationals)
        genericOn++;
        if (r.Healthy == (c1.Sign == sigma) && r.GaugeTotal == 2) genericOnConsistent++;
        continue;
    }
    genericOff++;
    if (!r.Healthy) genericUnhealthy++;
    if (r.Regular) genericRegular++;
    string kind = r.Healthy ? "healthy" : (r.AnyDefective ? "non-diagonalisable" : "") + (r.NegTotal > 0 ? "+wrong-sign" : "");
    genericKinds[kind] = genericKinds.GetValueOrDefault(kind) + 1;
}
Check("K4-control-non-gauge-invariant-vector-spinor-is-unhealthy", !naive.Healthy && !naiveM.Healthy && genericUnhealthy == genericOff && genericRegular == genericOff && genericOn == genericOnConsistent && genericOff >= 20,
    $"[computed] psi-bar_mu p-slash psi^mu alone: {naive.Summary()}; sign-reversed: {naiveM.Summary()}. {genericTrials} random rational (c1,c2,c3): {genericOff} off the gauge hypersurface 2 a alpha = 3 |b|^2: regular {genericRegular}, unhealthy {genericUnhealthy}; {genericOn} happened to lie ON it (singular, healthy exactly for the right sign of a: {genericOnConsistent}); kinds off the hypersurface: {string.Join(", ", genericKinds.Select(kv => kv.Key + " x" + kv.Value))}.");

// ---- the core family (a, b, alpha), n = 0 ----
(GQ[,] A, GQ[,] B) Block(Fields f, Func<Q[], GQ[,]> k, int twoH)
{
    var (s, th) = hb[f.NWeyl];
    var ah = LA.Mul(LA.Dagger(s), k(Fields.Unit(0)), s);
    var bh = LA.Mul(LA.Dagger(s), k(Fields.Unit(3)), s);
    var idx = Enumerable.Range(0, f.N).Where(i => th[i] == twoH).ToList();
    var ab = LA.Zero(idx.Count, idx.Count); var bb = LA.Zero(idx.Count, idx.Count);
    for (int i = 0; i < idx.Count; i++) for (int j = 0; j < idx.Count; j++) { ab[i, j] = ah[idx[i], idx[j]]; bb[i, j] = bh[idx[i], idx[j]]; }
    return (ab, bb);
}
MemberResult Core(Q a, GQ b, Q alpha) => RunIrr(f0, a, Vec(b), Diag(alpha));
string Mat(GQ[,] m) => "[" + string.Join("; ", Enumerable.Range(0, m.GetLength(0)).Select(i => string.Join(", ", Enumerable.Range(0, m.GetLength(1)).Select(j => m[i, j].ToString())))) + "]";

var coreLine = new List<Dictionary<string, object>>();
bool lineOk = true; Q? alphaStarCommon = null; bool lemmaApplies = true; bool anyHealthyOffStar = false; bool alpha0IsStar = true;
var lineSummary = new List<string>();
foreach (int sg in new[] { 1, -1 })
{
    foreach (int th in new[] { 1, -1 })
    {
        (GQ[,] A, GQ[,] B) Bl(Q al) => Block(f0, p => f0.KIrr(sg, Vec(1), Diag(al), p), th);
        Q DetAt(Q al, Q e) { var (A, B) = Bl(al); return LA.Det(LA.Sub(LA.Scale(A, e), B)).Re; }
        var es = new Q[] { 2, 3, 5, new Q(-7, 3) };
        Q? astar = null; bool affine = true, constant = true;
        foreach (var e in es)
        {
            Q d0 = DetAt(0, e), d1 = DetAt(1, e) - d0;
            affine &= DetAt(4, e) == d0 + 4 * d1;
            if (d1.IsZero) { constant = false; continue; }
            var r = -d0 / d1;
            if (astar is null) astar = r; else constant &= astar.Value == r;
        }
        var (A0, _) = Bl(0); var (A1, _) = Bl(1); var (A4, _) = Bl(4);
        Q dA0 = LA.Det(A0).Re, dA1 = LA.Det(A1).Re - dA0;
        bool affA = LA.Det(A4).Re == dA0 + 4 * dA1;
        string inert; bool pdSomewhere = false;
        Q? alpha0 = null;
        if (!dA1.IsZero)
        {
            alpha0 = -dA0 / dA1;
            var lo = LA.Inertia(Bl(alpha0.Value - 1).A); var hi = LA.Inertia(Bl(alpha0.Value + 1).A);
            inert = $"alpha < {alpha0}: {lo}; alpha > {alpha0}: {hi}";
            pdSomewhere = lo == (3, 0, 0) || hi == (3, 0, 0);
        }
        else if (!dA0.IsZero)
        {
            var i0 = LA.Inertia(A0); inert = $"all alpha: {i0}"; pdSomewhere = i0 == (3, 0, 0);
        }
        else { inert = "time form singular for every alpha"; lemmaApplies = false; }
        lineOk &= affine && constant && affA && astar is not null;
        alpha0IsStar &= alpha0 is not null && astar is not null && alpha0.Value == astar.Value;
        if (astar is not null) { if (alphaStarCommon is null && sg == 1 && th == 1) alphaStarCommon = astar; }
        anyHealthyOffStar |= pdSomewhere;
        lineSummary.Add($"a={sg}, h={th}/2: alpha* = {astar}, time-form inertia {inert}");
        coreLine.Add(new Dictionary<string, object>
        {
            ["a"] = sg, ["twoH"] = th, ["alphaStar"] = astar?.ToString() ?? "none", ["alphaZeroOfTimeFormDeterminant"] = alpha0?.ToString() ?? "none",
            ["timeFormInertia"] = inert, ["timeFormAtAlpha0"] = Mat(A0), ["timeFormSlope"] = Mat(LA.Sub(A1, A0)), ["spaceFormAtAlpha0"] = Mat(Bl(0).B),
        });
    }
}
Check("D1-core-determinant-affine-in-alpha-single-singular-value", lineOk && lemmaApplies && alpha0IsStar,
    "[computed] core (a = +-1, b = 1, alpha): det(E A - B) of each helicity-1/2 block is affine in alpha and equals (alpha - alpha*) x (alpha-independent cubic); the determinant of the time form A is affine in alpha too and vanishes exactly at the same alpha*: " + string.Join(" | ", lineSummary));
// samples and special points along the line
var coreTable = new List<Dictionary<string, object>>();
int offStarUnhealthy = 0, offStarCount = 0;
var offKinds = new Dictionary<string, int>();
void AddCore(string label, Q a, GQ b, Q alpha, MemberResult r)
{
    coreTable.Add(new Dictionary<string, object>
    {
        ["label"] = label, ["a"] = a.ToString(), ["b"] = b.ToString(), ["alpha"] = alpha.ToString(), ["healthy"] = r.Healthy, ["strict"] = r.Strict,
        ["n32"] = r.N32, ["n12"] = r.N12, ["negative"] = r.NegTotal, ["nonDiagonalisable"] = r.AnyDefective, ["gauge"] = r.GaugeTotal,
        ["blockPlusHalf"] = r.Blocks[1].Describe(), ["blockPlusThreeHalves"] = r.Blocks[3].Describe(),
    });
}
Q aStarP = alphaStarCommon ?? Q.Zero;
foreach (int sg in new[] { 1, -1 })
{
    // alpha* for this sign (tau* = a alpha*)
    Q aStar = sg == 1 ? aStarP : -aStarP;
    var sampleAlphas = new List<Q> { -50, -3, -1, new Q(-1, 7), 0, new Q(1, 9), new Q(1, 2), 1, new Q(3, 2) - new Q(1, 1000), new Q(3, 2) + new Q(1, 1000), -new Q(3, 2), 2, 9, 400 };
    for (int t = 0; t < 12; t++) sampleAlphas.Add(RandQ() * RandQnz());
    foreach (var al in sampleAlphas.Distinct())
    {
        if (al == aStar) continue;
        var r = Core(sg, GQ.One, al);
        offStarCount++;
        if (!r.Healthy) offStarUnhealthy++;
        string kind = r.Healthy ? "healthy" : (r.AnyDefective ? "non-diagonalisable" : "") + (r.NegTotal > 0 ? "+wrong-sign" : "");
        offKinds[kind] = offKinds.GetValueOrDefault(kind) + 1;
        if (coreTable.Count < 60 && (al == 0 || al == 1 || al == -1 || al == 2 || al == -3)) AddCore("line", sg, GQ.One, al, r);
    }
}
var coreStarP = Core(sigma, GQ.One, sigma * aStarP);
var coreStarM = Core(-sigma, GQ.One, -sigma * aStarP);
AddCore("gauge hypersurface, healthy sign", sigma, GQ.One, sigma * aStarP, coreStarP);
AddCore("gauge hypersurface, other sign", -sigma, GQ.One, -sigma * aStarP, coreStarM);
Check("D2-gauge-hypersurface-tau-star-three-halves", aStarP == new Q(3, 2) && coreStarP.Healthy && coreStarP.Strict && coreStarP.N32 == 1 && coreStarP.N12 == 0 && coreStarP.GaugeTotal == 2 && !coreStarM.Healthy,
    $"[computed] alpha* = {aStarP} for a = 1, b = 1 (tau* = a alpha / |b|^2 = 3/2). At tau*: a = {sigma}: {coreStarP.Summary()}; a = {-sigma}: {coreStarM.Summary()}.");
Check("D3-every-core-off-the-gauge-hypersurface-with-a-nonzero-is-unhealthy", !anyHealthyOffStar && offStarUnhealthy == offStarCount,
    $"[proved from the computed inertias of D1; samples as a cross-check] for a = +-1, b = 1 and every alpha != alpha* the helicity-1/2 pencils are regular with non-singular time form; a regular Hermitian pencil with non-singular time form satisfies H2-H4 only if the time form is positive definite (root spaces of distinct real roots are orthogonal for it and span the space); its inertia is (1,2) or (2,1) on the two sides of alpha*, never (3,0). Direct runs at {offStarCount} values of alpha off alpha* (both signs of a): unhealthy {offStarUnhealthy}; kinds: {string.Join(", ", offKinds.Select(kv => kv.Key + " x" + kv.Value))}.");

// special cores
var special = new List<(string, Q, GQ, Q)>();
foreach (int a in new[] { 1, -1, 0 }) foreach (int b in new[] { 0, 1 }) foreach (int al in new[] { 1, 0, -1 }) special.Add(($"special a={a} b={b} alpha={al}", a, b, al));
var specialRes = new Dictionary<string, MemberResult>();
foreach (var (lab, a, b, al) in special) { var r = Core(a, b, al); specialRes[lab] = r; AddCore(lab, a, b, al, r); }
var hatAloneP = specialRes[$"special a={sigma} b=0 alpha=0"]; var hatAloneM = specialRes[$"special a={-sigma} b=0 alpha=0"];
Check("D4-gamma-traceless-vector-spinor-alone-is-unhealthy", !hatAloneP.Healthy && !hatAloneM.Healthy && !specialRes[$"special a={sigma} b=0 alpha=1"].Healthy && !specialRes[$"special a={sigma} b=0 alpha=-1"].Healthy,
    $"[computed] b = 0, a = {sigma}: {hatAloneP.Summary()}; h=+1/2 block: {hatAloneP.Blocks[1].Describe()}. a = {-sigma}: {hatAloneM.Summary()}.");
var a0b0 = new[] { 1, 0, -1 }.Select(al => specialRes[$"special a=0 b=0 alpha={al}"]).ToArray();
Check("D5-locus-a-zero-b-zero-gamma-trace-is-an-ordinary-weyl-field", a0b0[0].Healthy && !a0b0[0].Strict && a0b0[0].N12 == 1 && a0b0[0].N32 == 0 && a0b0[1].Healthy && a0b0[1].N12 == 0 && !a0b0[2].Healthy,
    $"[computed] a = 0, b = 0: alpha = 1: {a0b0[0].Summary()}; alpha = 0: {a0b0[1].Summary()}; alpha = -1: {a0b0[2].Summary()}. The gamma-traceless part is absent from the action (6 absent components); the gamma-trace is then a free Weyl field.");
var a0b1 = new[] { 1, 0, -1 }.Select(al => specialRes[$"special a=0 b=1 alpha={al}"]).ToArray();
bool a0b1Unhealthy = a0b1.All(r => !r.Healthy);
bool a0b1Empty = a0b1.All(r => r.Healthy && !r.Strict && r.N12 == 0 && r.N32 == 0 && r.Blocks[1].GaugeDim == 1 && r.Blocks[3].CommonKernel == 1);
Check("D6-locus-a-zero-b-nonzero-is-healthy-and-empty", a0b1Empty,
    $"[computed] a = 0, b = 1: alpha = 1: {a0b1[0].Summary()} | {a0b1[0].Blocks[1].Describe()}; alpha = 0: {a0b1[1].Summary()} | {a0b1[1].Blocks[1].Describe()}; alpha = -1: {a0b1[2].Summary()} | {a0b1[2].Blocks[1].Describe()}. All unhealthy: {a0b1Unhealthy} (PREDICTION P11 REFUTED: these members are degenerate healthy with nothing propagating: the gamma-traceless part has no kinetic term, acts as a multiplier, and removes the Weyl combination it couples to).");
// hyperbolic cores (type II): a Weyl field entering only through a mixed kinetic term with the coupled one
var hyp = LA.Zero(2, 2); hyp[0, 1] = GQ.One; hyp[1, 0] = GQ.One;
var hypRes = new[] { 1, 0, -1 }.Select(a => RunIrr(f1, a, Vec(1, 0), hyp)).ToArray();
for (int i = 0; i < 3; i++) coreTable.Add(new Dictionary<string, object> { ["label"] = "hyperbolic core", ["a"] = (1 - i).ToString(), ["b"] = "(1,0)", ["alpha"] = "A = [[0,1],[1,0]]", ["healthy"] = hypRes[i].Healthy, ["strict"] = hypRes[i].Strict, ["n32"] = hypRes[i].N32, ["n12"] = hypRes[i].N12, ["negative"] = hypRes[i].NegTotal, ["nonDiagonalisable"] = hypRes[i].AnyDefective, ["gauge"] = hypRes[i].GaugeTotal, ["blockPlusHalf"] = hypRes[i].Blocks[1].Describe(), ["blockPlusThreeHalves"] = hypRes[i].Blocks[3].Describe() });
bool hypUnhealthy = hypRes.All(r => !r.Healthy);
Check("D7-hyperbolic-cores-unhealthy-unless-a-is-zero", !hypRes[0].Healthy && !hypRes[2].Healthy && hypRes[1].Healthy && !hypRes[1].Strict && hypRes[1].N12 == 0 && hypRes[1].N32 == 0,
    $"[computed] b = (1,0), A = [[0,1],[1,0]]: a = 1: {hypRes[0].Summary()}; a = 0: {hypRes[1].Summary()} | {hypRes[1].Blocks[1].Describe()}; a = -1: {hypRes[2].Summary()}. All unhealthy: {hypUnhealthy} (the a = 0 member is degenerate healthy and empty; P9 refuted for that member only).");
tables["coreTable"] = coreTable;
tables["coreLine"] = coreLine;

// =====================================================================================================
// E. The whole family: transport of normal forms, closed form of the healthy set, random members
// =====================================================================================================
GQ[,] RandGl(int n)
{
    while (true)
    {
        var g = LA.Zero(n, n);
        for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) g[i, j] = new GQ(RandInt(-2, 2), RandInt(-1, 1));
        if (!LA.Det(g).IsZero) return g;
    }
}
GQ[] MulVec(GQ[,] m, GQ[] v)
{
    var r = new GQ[m.GetLength(0)];
    for (int i = 0; i < r.Length; i++) { r[i] = GQ.Zero; for (int j = 0; j < v.Length; j++) r[i] = r[i] + m[i, j] * v[j]; }
    return r;
}
GQ[,] Adj(GQ[,] m)
{
    int n = m.GetLength(0);
    var adj = LA.Zero(n, n);
    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
    {
        var minor = LA.Zero(n - 1, n - 1);
        for (int r = 0, rr = 0; r < n; r++) { if (r == i) continue; for (int c = 0, cc = 0; c < n; c++) { if (c == j) continue; minor[rr, cc] = m[r, c]; cc++; } rr++; }
        var d = LA.Det(minor);
        adj[j, i] = (i + j) % 2 == 0 ? d : -d;
    }
    return adj;
}
// h(a,b,A) = 2 a det A - 3 b^dagger adj(A) b
Q Hyper(Q a, GQ[] b, GQ[,] A)
{
    var ab = MulVec(Adj(A), b);
    GQ s = GQ.Zero;
    for (int i = 0; i < b.Length; i++) s = s + b[i].Conj * ab[i];
    var v = new GQ(2 * a, Q.Zero) * LA.Det(A) - new GQ(3, Q.Zero) * s;
    if (!v.IsReal) throw new InvalidOperationException("hypersurface function not real");
    return v.Re;
}
(int P, int N, int Z) RestrictedInertia(GQ[] b, GQ[,] A)
{
    var row = LA.Zero(1, b.Length);
    for (int i = 0; i < b.Length; i++) row[0, i] = b[i].Conj;
    var w = LA.NullSpace(row);
    return LA.Inertia(LA.Mul(LA.Dagger(w), A, w));
}

int transportTrials = 0, transportAgree = 0, hyperAgree = 0, hyperTested = 0;
var transportRows = new List<Dictionary<string, object>>();
var coreChoices = new (string Name, Q A, GQ B, Q Alpha)[]
{
    ("gauge core, healthy sign", sigma, GQ.One, sigma * aStarP),
    ("gauge core, other sign", -sigma, GQ.One, -sigma * aStarP),
    ("off-hypersurface core", sigma, GQ.One, 1),
    ("off-hypersurface core", sigma, GQ.One, -2),
    ("absent gamma-traceless part", 0, GQ.Zero, 1),
    ("decoupled gamma-traceless part", sigma, GQ.Zero, 1),
    ("multiplier core a = 0, b != 0", 0, GQ.One, 1),
    ("multiplier core a = 0, b != 0", 0, GQ.One, -1),
};
foreach (var f in new[] { f2, f3 })
{
    int n = f.NWeyl;
    var signChoices = new List<int[]>();
    signChoices.Add(Enumerable.Repeat(1, n).ToArray());
    signChoices.Add(Enumerable.Range(0, n).Select(i => i == 0 ? 0 : 1).ToArray());
    signChoices.Add(Enumerable.Range(0, n).Select(i => i == n - 1 ? -1 : 1).ToArray());
    foreach (var core in coreChoices)
        foreach (var d in signChoices)
        {
            bool vary = core.Name == "gauge core, healthy sign" || core.Name == "absent gamma-traceless part" || core.Name.StartsWith("multiplier core");
            if (!vary && d != signChoices[0]) continue;
            var cr = Core(core.A, core.B, core.Alpha);
            bool predHealthy = cr.Healthy && d.All(x => x >= 0);
            bool predStrict = cr.Strict && d.All(x => x > 0);
            int predN12 = cr.N12 + d.Count(x => x > 0), predN32 = cr.N32;
            var g = RandGl(n + 1); GQ c = RandGnz();
            var bn = new GQ[n + 1]; bn[0] = core.B; for (int i = 1; i <= n; i++) bn[i] = GQ.Zero;
            var An = LA.Zero(n + 1, n + 1); An[0, 0] = core.Alpha; for (int i = 1; i <= n; i++) An[i, i] = d[i - 1];
            var b2 = MulVec(LA.Dagger(g), bn).Select(x => x * c).ToArray();
            var A2 = LA.Mul(LA.Dagger(g), An, g);
            Q a2 = core.A * c.NormSq;
            var r = RunIrr(f, a2, b2, A2);
            bool agree = r.Healthy == predHealthy && r.Strict == predStrict && r.N32 == predN32 && r.N12 == predN12 && r.Mirror
                         && r.NegTotal == cr.NegTotal + 2 * d.Count(x => x < 0);
            transportTrials++; if (agree) transportAgree++;
            if (!a2.IsZero && d.All(x => x != 0))
            {
                hyperTested++;
                bool onH = Hyper(a2, b2, A2).IsZero;
                bool gaugeFirstOrder = r.GaugeTotal > 0;
                if (onH == gaugeFirstOrder) hyperAgree++;
            }
            transportRows.Add(new Dictionary<string, object> { ["n"] = n, ["core"] = core.Name, ["weylSigns"] = string.Join(",", d), ["healthy"] = r.Healthy, ["strict"] = r.Strict, ["n32"] = r.N32, ["n12"] = r.N12, ["negative"] = r.NegTotal, ["nonDiagonalisable"] = r.AnyDefective, ["agreesWithNormalForm"] = agree });
        }
}
// hyperbolic normal forms: b = e0, A = hyperbolic pair on (0,1) + identity on the rest
foreach (var f in new[] { f2, f3 })
{
    int n = f.NWeyl;
    for (int ai = 0; ai < 3; ai++)
    {
        int a = 1 - ai; var cr = hypRes[ai];
        var bn = new GQ[n + 1]; bn[0] = GQ.One; for (int i = 1; i <= n; i++) bn[i] = GQ.Zero;
        var An = LA.Zero(n + 1, n + 1); An[0, 1] = GQ.One; An[1, 0] = GQ.One; for (int i = 2; i <= n; i++) An[i, i] = GQ.One;
        var g = RandGl(n + 1); GQ c = RandGnz();
        var r = RunIrr(f, a * c.NormSq, MulVec(LA.Dagger(g), bn).Select(x => x * c).ToArray(), LA.Mul(LA.Dagger(g), An, g));
        bool agree = r.Healthy == cr.Healthy && r.N32 == cr.N32 && r.N12 == cr.N12 + (n - 1) && r.NegTotal == cr.NegTotal && r.Mirror;
        transportTrials++; if (agree) transportAgree++;
        transportRows.Add(new Dictionary<string, object> { ["n"] = n, ["core"] = $"hyperbolic core a={a}", ["weylSigns"] = string.Join(",", Enumerable.Repeat(1, n - 1)), ["healthy"] = r.Healthy, ["strict"] = r.Strict, ["n32"] = r.N32, ["n12"] = r.N12, ["negative"] = r.NegTotal, ["nonDiagonalisable"] = r.AnyDefective, ["agreesWithNormalForm"] = agree });
    }
}
Check("E1-normal-forms-transported-by-random-field-redefinitions", transportTrials == transportAgree && transportTrials >= 20,
    $"[computed] {transportTrials} members with n = 2 and n = 3 obtained from (core) + (decoupled Weyl fields of signs +,0,-) by a random invertible Gaussian-rational redefinition of the Weyl multiplet and rescaling of psihat: health, strictness, N3/2, N1/2 and the negative count agree with (core result) + (Weyl signs) in {transportAgree}.");
Check("E2-gauge-locus-equals-hypersurface-2a-detA-equals-3-b-adjA-b", hyperTested == hyperAgree && hyperTested >= 10,
    $"[computed] on {hyperTested} transported members with a != 0 and non-degenerate Weyl part: a first-order gauge direction exists exactly when 2 a det(A) - 3 b^dagger adj(A) b = 0: {hyperAgree}.");
tables["transportedNormalForms"] = transportRows;

// closed form of the strictly healthy set, tested on directly generated members
int cfTrials = 0, cfAgree = 0, cfHealthy = 0, cfUnhealthy = 0;
foreach (var f in new[] { f2, f3 })
{
    int n = f.NWeyl;
    for (int t = 0; t < 14; t++)
    {
        GQ[,] A; GQ[] b;
        if (t % 2 == 0)
        {
            var g = RandGl(n + 1);
            var dg = LA.Id(n + 1); dg[0, 0] = sigma;
            A = LA.Mul(LA.Dagger(g), dg, g);
            var e0 = new GQ[n + 1]; e0[0] = RandGnz(); for (int i = 1; i <= n; i++) e0[i] = GQ.Zero;
            b = MulVec(LA.Dagger(g), e0);
        }
        else
        {
            A = LA.Zero(n + 1, n + 1);
            for (int i = 0; i <= n; i++) { A[i, i] = RandQ(); for (int j = i + 1; j <= n; j++) { A[i, j] = RandG(); A[j, i] = A[i, j].Conj; } }
            b = Enumerable.Range(0, n + 1).Select(_ => RandG()).ToArray();
        }
        var detA = LA.Det(A);
        if (detA.IsZero || b.All(x => x.IsZero)) continue;
        // a = (3/2) b^dagger A^-1 b
        var ab = MulVec(Adj(A), b);
        GQ s = GQ.Zero; for (int i = 0; i <= n; i++) s = s + b[i].Conj * ab[i];
        var aG = new GQ(new Q(3, 2), Q.Zero) * s / detA;
        if (!aG.IsReal || aG.IsZero) continue;
        Q a = aG.Re;
        var (pp, nn, zz) = RestrictedInertia(b, A);
        if (zz != 0) continue;
        bool pred = a.Sign == sigma && nn == 0;
        var r = RunIrr(f, a, b, A);
        bool agree = r.Healthy == pred && (!pred || (r.Strict && r.N32 == 1 && r.N12 == n && r.Blocks[1].GaugeDim == 1)) && Hyper(a, b, A).IsZero && r.GaugeTotal == 2;
        cfTrials++; if (agree) cfAgree++; if (r.Healthy) cfHealthy++; else cfUnhealthy++;
    }
}
Check("E3-closed-form-of-the-strictly-healthy-set", cfTrials == cfAgree && cfHealthy >= 6 && cfUnhealthy >= 6,
    $"[computed] {cfTrials} members generated directly on the hypersurface a = (3/2) b^dagger A^-1 b (n = 2, 3): healthy exactly when sign(a) = {sigma} and A restricted to the orthogonal complement of b is positive definite, and then strict with N3/2 = 1, N1/2 = n: agreement {cfAgree} (healthy {cfHealthy}, unhealthy {cfUnhealthy}).");

int rndTrials = 0, rndUnhealthy = 0, rndRegular = 0;
var rndKinds = new Dictionary<string, int>();
foreach (var f in new[] { f2, f3 })
{
    int n = f.NWeyl;
    for (int t = 0; t < 12; t++)
    {
        var A = LA.Zero(n + 1, n + 1);
        for (int i = 0; i <= n; i++) { A[i, i] = RandQ(); for (int j = i + 1; j <= n; j++) { A[i, j] = RandG(); A[j, i] = A[i, j].Conj; } }
        var b = Enumerable.Range(0, n + 1).Select(_ => RandG()).ToArray();
        Q a = RandQnz();
        if (Hyper(a, b, A).IsZero) continue;
        var r = RunIrr(f, a, b, A);
        rndTrials++; if (!r.Healthy) rndUnhealthy++; if (r.Regular) rndRegular++;
        string kind = r.Healthy ? "healthy" : (r.AnyDefective ? "non-diagonalisable" : "") + (r.NegTotal > 0 ? "+wrong-sign" : "");
        rndKinds[kind] = rndKinds.GetValueOrDefault(kind) + 1;
    }
}
Check("E4-generic-member-of-the-family-is-unhealthy", rndTrials == rndUnhealthy && rndTrials >= 20,
    $"[computed] {rndTrials} random rational members (n = 2, 3) off the hypersurface: unhealthy {rndUnhealthy}, regular {rndRegular}; kinds: {string.Join(", ", rndKinds.Select(kv => kv.Key + " x" + kv.Value))}.");

// =====================================================================================================
// F. Exceptional loci and the cross terms
// =====================================================================================================
var loci = new List<Dictionary<string, object>>();
void AddLocus(string name, string locus, MemberResult r, string note)
{
    loci.Add(new Dictionary<string, object> { ["name"] = name, ["locus"] = locus, ["healthy"] = r.Healthy, ["strict"] = r.Strict, ["n32"] = r.N32, ["n12"] = r.N12, ["negative"] = r.NegTotal, ["nonDiagonalisable"] = r.AnyDefective, ["note"] = note });
}
// label reading n = 2
var bRS = Vec(1, 0, 0);
var strictLabel = RunIrr(f2, sigma, bRS, Diag(sigma * aStarP, 1, 1));
var dropOne = RunIrr(f2, sigma, bRS, Diag(sigma * aStarP, 1, 0));
var dropTwo = RunIrr(f2, sigma, bRS, Diag(sigma * aStarP, 0, 0));
var ghostOne = RunIrr(f2, sigma, bRS, Diag(sigma * aStarP, 1, -1));
var noHat = RunIrr(f2, 0, Vec(0, 0, 0), Diag(1, 1, 1));
var noHat2 = RunIrr(f2, 0, Vec(0, 0, 0), Diag(0, 1, 1));
AddLocus("strictly healthy (generic point of the healthy set)", "2 a det A = 3 b^dagger adj(A) b, sign(a) fixed, A positive on the complement of b", strictLabel, "n = 2");
AddLocus("one Weyl combination absent", "reduced Weyl kinetic form of rank n-1", dropOne, "n = 2");
AddLocus("two Weyl combinations absent", "reduced Weyl kinetic form of rank n-2", dropTwo, "n = 2");
AddLocus("beyond that boundary", "reduced Weyl kinetic form indefinite", ghostOne, "n = 2; not healthy");
AddLocus("gamma-traceless part absent", "a = 0, b = 0, A positive definite", noHat, "n = 2; no helicity-3/2 states; the gamma-trace propagates");
AddLocus("gamma-traceless part absent, gamma-trace absent too", "a = 0, b = 0, A positive semidefinite of rank 2", noHat2, "n = 2");
var multLocus = RunIrr(f2, 0, bRS, Diag(1, 1, 1));
var hyp3 = LA.Zero(3, 3); hyp3[0, 1] = GQ.One; hyp3[1, 0] = GQ.One; hyp3[2, 2] = GQ.One;
var multHyp = RunIrr(f2, 0, bRS, hyp3);
AddLocus("gamma-traceless part without kinetic term but coupled (multiplier)", "a = 0, b != 0, A positive on the complement of b", multLocus, "n = 2; no helicity-3/2 states; the coupled Weyl combination is removed");
AddLocus("same, with one further Weyl field entering only through a mixed term with the coupled one", "a = 0, b != 0, hyperbolic pair", multHyp, "n = 2");
// rank of the full symbol off and on the light cone (independent of the pencil reduction)
int RankAt(Fields f, Q a, GQ[] b, GQ[,] A, Q[] p) => LA.Rank(f.KIrr(a, b, A, p));
var pOff = new Q[] { 3, 1, -2, 5 };
var pNull = new[] { new Q[] { 5, 3, 0, 4 }, new Q[] { 13, 5, 12, 0 }, new Q[] { -5, 3, 0, 4 }, new Q[] { 3, 2, -2, 1 } };
int[] RankProfile(Fields f, Q a, GQ[] b, GQ[,] A) => new[] { RankAt(f, a, b, A, pOff) }.Concat(pNull.Select(p => RankAt(f, a, b, A, p))).ToArray();
var rkRS = RankProfile(f0, sigma, Vec(1), Diag(sigma * aStarP));
var rkStrict = RankProfile(f2, sigma, bRS, Diag(sigma * aStarP, 1, 1));
var rkMult = RankProfile(f2, 0, bRS, Diag(1, 1, 1));
var rkNoHat = RankProfile(f2, 0, Vec(0, 0, 0), Diag(1, 1, 1));
bool rankOk = rkRS.SequenceEqual(new[] { 6, 5, 5, 5, 5 }) && rkStrict.SequenceEqual(new[] { 10, 7, 7, 7, 7 });
bool rankDegOk = rkMult[0] - rkMult[1] == multLocus.N12 + multLocus.N32 && rkNoHat[0] - rkNoHat[1] == noHat.N12 + noHat.N32;
Check("F0-rank-of-the-full-symbol-off-and-on-the-light-cone", rankOk && rankDegOk,
    $"[computed] rank of K(p) at one off-cone and four null rational momenta (no helicity reduction used): gauge-invariant vector-spinor {string.Join(",", rkRS)} of 8 (phase661 found 192 and 160 on 32 real internal components: 6 and 5); strict member n = 2: {string.Join(",", rkStrict)} of 12; a = 0, b != 0 member: {string.Join(",", rkMult)}; a = b = 0 member: {string.Join(",", rkNoHat)}. The drop on the cone equals N3/2 + N1/2 in each case.");
bool lociOk = multLocus.Healthy && !multLocus.Strict && multLocus.N32 == 0 && multLocus.N12 == 2 && multHyp.Healthy && multHyp.N32 == 0 && multHyp.N12 == 1 && strictLabel.Strict && strictLabel.N32 == 1 && strictLabel.N12 == 2
              && dropOne.Healthy && !dropOne.Strict && dropOne.N12 == 1 && dropOne.N32 == 1
              && dropTwo.Healthy && dropTwo.N12 == 0 && dropTwo.N32 == 1
              && !ghostOne.Healthy
              && noHat.Healthy && !noHat.Strict && noHat.N32 == 0 && noHat.N12 == 3
              && noHat2.Healthy && noHat2.N32 == 0 && noHat2.N12 == 2;
Check("F1-content-integers-generic-and-exceptional", lociOk,
    $"[computed] n = 2: strict: (N3/2, N1/2) = ({strictLabel.N32},{strictLabel.N12}); degenerate healthy: ({dropOne.N32},{dropOne.N12}), ({dropTwo.N32},{dropTwo.N12}); a = b = 0: ({noHat.N32},{noHat.N12}), ({noHat2.N32},{noHat2.N12}); a = 0, b != 0: ({multLocus.N32},{multLocus.N12}), with a hyperbolic pair ({multHyp.N32},{multHyp.N12}).");
// chirality types on the strict member
int posL = strictLabel.Blocks[1].Pos[rootL], posR = strictLabel.Blocks[1].Pos[1 - rootL];
Check("F2-chirality-types-of-the-propagating-modes", posL == 2 && posR == 0 && chirOpp,
    $"[computed] strict member, n = 2: at h = +1/2 the {posL} positive roots sit at the root of a left-handed Weyl field of the 16 and {posR} at the opposite root; the helicity-3/2 root has the opposite chirality type. Signed (phase660 convention): N1/2(16) = +{posL}, N3/2(16) = -1.");

// nu "eaten": n = 1, T basis: sigma*(1,-1,1) + x (X1 - X2) + h.c. + W nu-bar p-slash nu
{
    GQ x = GQ.One;
    MemberResult AtW(Q w)
    {
        var W = LA.Zero(1, 1); W[0, 0] = w;
        return Run(f1, p => f1.KT(sigma, new GQ(-sigma, Q.Zero), sigma, new[] { x }, new[] { -x }, W, p));
    }
    // critical W from the irreducible data: A restricted to the complement of b
    Q Crit()
    {
        // b = (sigma/2 - sigma, x) = (-sigma/2, 1); A = [[3 sigma/8, conj(A10)],[A10, W]], A10 = x/4 - x = -3/4
        var b = Vec(new GQ(new Q(-sigma, 2), Q.Zero), x);
        Q lo = -1000, hi = 1000;
        // v^dagger A v is affine in W: solve exactly from two evaluations
        Q Val(Q w)
        {
            var A = LA.Zero(2, 2); A[0, 0] = new Q(3 * sigma, 8); A[1, 0] = new Q(-3, 4); A[0, 1] = new Q(-3, 4); A[1, 1] = w;
            var row = LA.Zero(1, 2); row[0, 0] = b[0].Conj; row[0, 1] = b[1].Conj;
            var v = LA.NullSpace(row);
            return LA.Mul(LA.Dagger(v), A, v)[0, 0].Re;
        }
        Q v0 = Val(0), v1 = Val(1);
        _ = lo; _ = hi;
        return -v0 / (v1 - v0);
    }
    Q wc = Crit();
    var atC = AtW(wc); var above = AtW(wc + 1); var below = AtW(wc - 1);
    AddLocus("zero-form field absorbed (n = 1 example, field-strength cross coupling x = 1)", $"W = {wc}", atC, "the Weyl field enters only through the redefined vector-spinor");
    AddLocus("same, W above the critical value", $"W = {wc + 1}", above, "healthy, cross term present");
    AddLocus("same, W below the critical value", $"W = {wc - 1}", below, "not healthy");
    Check("F3-cross-coupled-member-healthy-until-the-zero-form-is-absorbed", atC.Healthy && !atC.Strict && atC.N12 == 0 && atC.N32 == 1 && above.Strict && above.N12 == 1 && above.N32 == 1 && !below.Healthy,
        $"[computed] n = 1, gauge-invariant vector-spinor word + the gauge-invariant cross word (X1 - X2) with coefficient 1 + W nu-bar p-slash nu: W = {wc + 1}: {above.Summary()}; W = {wc}: {atC.Summary()}; W = {wc - 1}: {below.Summary()}.");
}
// gauge-invariant subfamily under delta psi_mu = p_mu epsilon with the Weyl fields inert
var subDims = new List<int>();
foreach (var f in new[] { f0, f1, f2 })
{
    var ps = new[] { new Q[] { 2, 1, -3, 5 }, new Q[] { 1, new Q(1, 2), 4, -1 }, new Q[] { -3, 2, 1, 1 } };
    int cnt = HermitianBasis(f, ps[0]).Count;
    var rows = new List<GQ[]>();
    foreach (var p in ps)
    {
        var basis = HermitianBasis(f, p);
        for (int sp = 0; sp < 2; sp++)
        {
            var g = LA.Zero(f.N, 1);
            for (int mu = 0; mu < 4; mu++) g[2 * mu + sp, 0] = p[mu];
            var imgs = basis.Select(k => LA.Mul(k, g)).ToList();
            for (int i = 0; i < f.N; i++)
            {
                rows.Add(imgs.Select(v => (GQ)v[i, 0].Re).ToArray());
                rows.Add(imgs.Select(v => (GQ)v[i, 0].Im).ToArray());
            }
        }
    }
    var m = LA.Zero(rows.Count, cnt);
    for (int i = 0; i < rows.Count; i++) for (int j = 0; j < cnt; j++) m[i, j] = rows[i][j];
    subDims.Add(cnt - LA.Rank(m));
}
// the two cross words separately, and their combination
bool crossInv;
{
    var p = new Q[] { 2, 1, -3, 5 };
    var g = LA.Zero(f1.N, 1); for (int mu = 0; mu < 4; mu++) g[2 * mu, 0] = p[mu];
    var x1 = f1.X1(1, p); var x2 = f1.X2(1, p);
    bool i1 = LA.IsZero(LA.Mul(x1, g)), i2 = LA.IsZero(LA.Mul(x2, g)), i12 = LA.IsZero(LA.Mul(LA.Sub(x1, x2), g));
    crossInv = !i1 && !i2 && i12;
}
Check("F4-gauge-invariant-subfamily-and-the-cross-terms", subDims.SequenceEqual(new[] { 1, 4, 9 }) && crossInv,
    $"[computed] members invariant under delta psi_mu = p_mu epsilon with the Weyl fields inert: dimension {string.Join(", ", subDims)} for n = 0, 1, 2 = (n+1)^2: the vector-spinor word is unique up to scale, each Weyl field has ONE complex gauge-invariant cross word (X1 - X2, the coupling to the curl of psi) of the two, and the Weyl kinetic matrix is free. Neither X1 nor X2 alone is invariant.");
// general healthy member: gauge direction p_mu eps + c gamma_mu p-slash eps, delta phi_I = w_I p-slash eps
bool genGauge = true; int genGaugeTrials = 0; bool sawNonzeroShift = false;
for (int t = 0; t < 6; t++)
{
    var f = f2; int n = 2;
    var g = RandGl(n + 1);
    var dg = LA.Id(n + 1); dg[0, 0] = sigma;
    var A = LA.Mul(LA.Dagger(g), dg, g);
    var e0 = new GQ[n + 1]; e0[0] = RandGnz(); for (int i = 1; i <= n; i++) e0[i] = GQ.Zero;
    var b = MulVec(LA.Dagger(g), e0);
    var ab = MulVec(Adj(A), b); GQ s = GQ.Zero; for (int i = 0; i <= n; i++) s = s + b[i].Conj * ab[i];
    Q a = (new GQ(new Q(3, 2), Q.Zero) * s / LA.Det(A)).Re;
    GQ[]? sol = null;
    foreach (var p in new[] { new Q[] { 2, 1, -3, 5 }, new Q[] { 1, new Q(1, 2), 4, -1 }, new Q[] { -3, 2, 1, 7 } })
        for (int sp = 0; sp < 2; sp++)
        {
            var eps = LA.Zero(4, 1); eps[f.RRows[sp], 0] = GQ.One;
            var pe = LA.Mul(f.Slash(p), eps); // left-handed
            var g1 = LA.Zero(f.N, 1); var g2 = LA.Zero(f.N, 1);
            for (int mu = 0; mu < 4; mu++)
            {
                g1[2 * mu + sp, 0] = p[mu];
                var gm = LA.Mul(f.GamDn[mu], pe);
                for (int q = 0; q < 2; q++) g2[2 * mu + q, 0] = gm[f.RRows[q], 0];
            }
            var cols = new List<GQ[,]> { g2 };
            for (int w = 0; w < n; w++) { var gw = LA.Zero(f.N, 1); for (int q = 0; q < 2; q++) gw[8 + 2 * w + q, 0] = pe[f.LRows[q], 0]; cols.Add(gw); }
            var k = f.KIrr(a, b, A, p);
            var lhs = LA.Mul(k, LA.HStack(cols.ToArray()));
            var rhs = LA.Scale(LA.Mul(k, g1), -GQ.One);
            if (sol is null)
            {
                var (rr, piv) = LA.Rref(LA.HStack(lhs, rhs));
                if (piv.Contains(n + 1) || piv.Count != n + 1) { genGauge = false; break; }
                sol = Enumerable.Range(0, n + 1).Select(i => rr[i, n + 1]).ToArray();
                if (sol.Skip(1).Any(v => !v.IsZero)) sawNonzeroShift = true;
            }
            else
            {
                var chk = LA.Add(LA.Mul(k, g1), LA.Mul(lhs, ToCol(sol)));
                genGauge &= LA.IsZero(chk);
            }
        }
    genGaugeTrials++;
}
static GQ[,] ToCol(GQ[] v) { var m = LA.Zero(v.Length, 1); for (int i = 0; i < v.Length; i++) m[i, 0] = v[i]; return m; }
Check("F5-gauge-direction-of-a-general-strictly-healthy-member", genGauge && genGaugeTrials == 6 && sawNonzeroShift,
    "[computed] 6 random strictly healthy members (n = 2): the null direction is delta psi_mu = p_mu eps + c gamma_mu p-slash eps, delta phi_I = w_I p-slash eps with member-dependent constants (c, w_I), the same at three momenta and both components of eps. It is delta zeta = d eps up to the algebraic redefinition psi_mu -> psi_mu + gamma_mu (...); in a general member the Weyl fields shift (w_I != 0 occurs), in a suitable field basis they do not.");
tables["exceptionalLoci"] = loci;

// =====================================================================================================
// G. Content tables and the anomaly-type cubic coefficient
// =====================================================================================================
Poly Int(params int[][] ws)
{
    var l = new List<int[]>();
    foreach (var w in ws) { var v = new int[Grp.Dim]; for (int i = 0; i < w.Length; i++) v[2 + i] = w[i]; l.Add(v); }
    return Poly.From(l);
}
Poly four = Int(new[] { 1, 1, 1 }, new[] { 1, -1, -1 }, new[] { -1, 1, -1 }, new[] { -1, -1, 1 });
Poly fourBar = Int(new[] { -1, -1, -1 }, new[] { -1, 1, 1 }, new[] { 1, -1, 1 }, new[] { 1, 1, -1 });
Poly six = Int(new[] { 2, 0, 0 }, new[] { -2, 0, 0 }, new[] { 0, 2, 0 }, new[] { 0, -2, 0 }, new[] { 0, 0, 2 }, new[] { 0, 0, -2 });
Q c4 = Reps.CubicSu4(four), c4b = Reps.CubicSu4(fourBar), c6 = Reps.CubicSu4(six);
Q c20 = Reps.CubicSu4(six * four - fourBar), c20b = Reps.CubicSu4(six * fourBar - four);
Q c16 = Reps.CubicSu4(Reps.Fib16(false)), c16b = Reps.CubicSu4(Reps.Fib16(true)), c10 = Reps.CubicSu4(Reps.Fib10);
Q c144b = Reps.CubicSu4(f144bar);
var cubicOf = new Dictionary<string, Q> { ["4"] = c4, ["4bar"] = c4b, ["20"] = c20, ["20bar"] = c20b, ["6"] = c6, ["1"] = Q.Zero };
var gInt = new Grp((2, 3), (5, 2));
var anomalyRows = new List<Dictionary<string, object>>();
Q totalStrict = Q.Zero;
void AddAnom(string field, string spin, Poly internalL, int weight)
{
    foreach (var (lam, mult) in internalL.Decompose(gInt))
    {
        var o6 = new int[Grp.Dim]; for (int i = 2; i < 5; i++) o6[i] = lam[i];
        long d6 = new Grp((2, 3)).WeylDim(o6);
        string key = d6 + (lam[4] < 0 ? "bar" : "");
        int da = (lam[5] + lam[6]) / 2 + 1, db = (lam[5] - lam[6]) / 2 + 1;
        Q contrib = cubicOf[key] * (da * db) * mult * weight;
        totalStrict = totalStrict + contrib;
        anomalyRows.Add(new Dictionary<string, object> { ["field"] = field, ["spin"] = spin, ["leftHandedClass"] = Reps.InternalName(lam), ["multiplicity"] = mult, ["weight"] = weight, ["su4CubicContribution"] = contrib.ToString() });
    }
}
AddAnom("nu", "1/2", Reps.Fib16(false), 1);
AddAnom("chi (fibre gamma-trace)", "1/2", Reps.Fib16(false), 1);
AddAnom("rho (144bar)", "1/2", f144bar, 1);
AddAnom("zeta_mu helicity 3/2 (left-handed 16bar)", "3/2", Reps.Fib16(true), 3);
Check("G1-su4-cubic-coefficient-of-the-strictly-healthy-content", c4 == Q.One && c4b == -Q.One && c6.IsZero && c20 == 7 && c20b == -7 && c16.IsZero && c16b.IsZero && c10.IsZero && c144b.IsZero && totalStrict.IsZero,
    $"[computed; the weight 3 of the helicity-3/2 multiplet is recalled] cubic index in units of the 4: 4: {c4}, 4bar: {c4b}, 6: {c6}, 20: {c20}, 20bar: {c20b}; 16: {c16}, 16bar: {c16b}, 10: {c10}, 144bar: {c144b}. Strictly healthy content (nu, chi, rho, helicity-3/2 16bar): total {totalStrict}. Every so(6,4) multiplet cancels by itself (2 x 4 against 2 x 4bar, 2 x 20bar against 2 x 20, 6 x 4bar against 6 x 4). Under the residual group the two classes (4,2,1) and (4bar,1,2) have independent parameters; on a degenerate locus with counts n1, n2 the coefficient is 2 (n1 - n2).");
tables["su4CubicTable"] = anomalyRows;

int n32Signed = -1;
tables["contentIntegers"] = new Dictionary<string, object>
{
    ["strictlyHealthyLabelReading"] = new Dictionary<string, object>
    {
        ["nHalf16Unsigned"] = strictLabel.N12, ["nHalf16Signed"] = posL - posR, ["nThreeHalves16Unsigned"] = strictLabel.N32, ["nThreeHalves16Signed"] = n32Signed,
        ["nHalf144Unsigned"] = 1, ["nHalf144Signed"] = -1,
        ["carriers"] = "two combinations of the three left-handed 16-type Weyl fields {nu, chi, gamma.zeta_mu}; in a member without nu-zeta_mu and chi-zeta_mu cross terms they are nu and chi, and gamma.zeta_mu is the gauge/constraint part",
    },
    ["strictlyHealthyResidualGroupReading"] = new Dictionary<string, object>
    {
        ["nHalfClass421"] = 3, ["nHalfClass4bar12"] = 3, ["nThreeHalvesPerClass"] = 1,
        ["otherClasses"] = "one Weyl field each in (20bar,2,1), (20,1,2), (4bar,3,2), (4,2,3)",
        ["carriers"] = "three combinations of the four Weyl fields {nu, chi, the 144-borne piece, gamma.zeta_mu} in each class",
    },
    ["rigidOnStrictlyHealthySet"] = true,
    ["exceptionalValues"] = "healthy but degenerate members: (N3/2, N1/2) = (1, n-k), k = 1..n, where the reduced Weyl kinetic form has a k-dimensional null space (real codimension k^2 inside the gauge hypersurface); (0, r), r = 0..n+1, on a = 0, b = 0 (real codimension 2n+3) with A positive semidefinite of rank r; and (0, r), r = 0..n, on a = 0, b != 0 (real codimension 1; the gamma-traceless part is a multiplier and removes the Weyl combination it couples to). N3/2 = 1 exactly when a != 0. N1/2 = n+1 occurs only on a = b = 0",
    ["relationToNaiveIndex"] = "naive sum counting (phase660): +3 = nu + gamma-trace + one unit inside the 832. After the forced gauge reduction one of the three left-handed 16-type units is the gauge/constraint part of the vector-spinor: magnitude 2 propagates as spin 1/2 in the label reading. The naive (-1) spin-3/2 unit is the helicity +-3/2 multiplet; the naive (-1) 144 unit is one Weyl field.",
};

// =====================================================================================================
// Draft text (document comparison only)
// =====================================================================================================
tables["draftText"] = new Dictionary<string, object>
{
    ["section11_2"] = "While we do believe that a second copy of Fermionic matter matches this description, we believe that a third family is merely effectively identical to the other two and, presumably, only at low energy.",
    ["section12_10_title"] = "Three Generations Should be Replaced by 2+1 model of two True Generations and one Effective Imposter Generation",
    ["section12_10_text_a"] = "We instead posited here that the so-called third generation of matter is instead part of pure Rarita-Schwinger Spin-3/2 matter on Y and its Spin-1/2 appearance on X is the result of branching rules under pull back from Y where it is native:",
    ["equation12_22"] = "pullback of R(TY) = R(TX (+) N) = [ R(TX) (x) S(N) ] (+) [ S(TX) (x) R(N) ] (+) [ S(TX) (x) S(N) ], the last summand under-braced 'Imposter Third Generation'",
    ["section12_10_text_b"] = "Thus, part of the field zeta in Omega^1(Y, S_R) is an ordinary second generation spinor in Omega^0(Y, S_L) via the Dirac gamma matrix contraction while the complement R_R(TY) corresponding to the sum of the highest weights contains the imposter third generation which is only revealed under decomposition as in the above. Thus, it is not a true generation as it has a different representation structure than the other two beyond its obvious mass difference.",
    ["section12_11_items_viii_ix"] = "viii) The branching rules of nu leads to the appearance of one family of Fermions. ix) zeta branches as a second family due to gamma matrix multiplication on Y as TY (x) S_Y = S_Y (+) R_Y with a Rarita-Schwinger remainder. The Spin 3/2 portion of zeta breaks down under pull back to reveal a third 'imposter generation' that is merely effective, as it has different representation behavior in the full theory.",
    ["comparison"] = "TEXT: three spin-1/2 units: nu; the fourteen-dimensional gamma-contraction of zeta; and the S(TX)(x)S(N) summand of the gamma-traceless remainder. OURS (free level, strictly healthy, label reading): the three left-handed 16-type units are nu, the fibre gamma-trace chi and the base gamma-trace gamma.zeta_mu; the text's second and third units are two combinations of chi and gamma.zeta_mu; exactly ONE combination of the three units is removed by the forced gauge-type symmetry, so TWO spin-1/2 16-families propagate and no third spin-1/2 family is borne by the vector-spinor: what the vector-spinor carries is the helicity-3/2 multiplet (the first summand of eq. 12.22, which the text does not call a generation). Same: two ordinary families, the third unit tied to the vector-spinor. Different: in our healthy free theory that third unit does not appear as a spin-1/2 family at all. In the residual-group reading a third 16-like spin-1/2 piece exists, but it comes from the 144-type part (the MIDDLE summand of eq. 12.22), not from the under-braced one.",
    ["departures"] = "single handedness per field (the text has full non-chiral spinors); an added positive structure (the text has none); base dependence only; free level; the general family of Lagrangians instead of the draft's operator",
};

tables["caveats"] = new List<Dictionary<string, object>>
{
    new() { ["id"] = "i", ["status"] = "recalled; not analysed", ["text"] = "A massless vector-spinor carrying a non-trivial representation of a gauged internal group: interacting consistency of gauge-coupled massless spin-3/2 fields is known to fail outside special theories in which the gauge-type parameter is itself a local symmetry of the whole action. Nothing here addresses interactions. The strictly healthy free content contains such a field in the 16 (both residual classes)." },
    new() { ["id"] = "ii", ["status"] = "computed", ["text"] = "The forced gauge-type parameter has the handedness and internal type of zeta_mu (K3). nu is not required to take part: there is always a field basis in which it is inert (E1, F5). The nu-zeta cross terms are NOT forced to vanish: on the strictly healthy set they are allowed (one gauge-invariant complex word per Weyl field with nu inert, F4; both words when nu shifts, F5) but they are removable by zeta_mu -> zeta_mu + gamma_mu (c nu + ...), after which nu is a decoupled Weyl field (E1, F3). So at free level the cross-coupling carries no content and cannot be what fixes the relative handedness. What does distinguish the two assignments here: with equal handedness mass-type pairings of nu with zeta exist (A8), with opposite handedness none (A7)." },
    new() { ["id"] = "iii", ["status"] = "inferred from phase661; not recomputed", ["text"] = "The constants s and b of phase661 enter no count: b rescales the two residual classes relative to each other (a congruence of the kinetic form), s conjugates the compact subgroup inside so(6,4). Health needs only positivity, which holds for the whole admissible range." },
    new() { ["id"] = "iv", ["status"] = "not treated", ["text"] = "Fields depending on fibre coordinates, the fibre-derivative terms (phase661 found no real first-order term along six fibre directions), and the mixed base/fibre operator are not treated. All statements are for base dependence only." },
    new() { ["id"] = "v", ["status"] = "computed (weight 3 recalled)", ["text"] = "SU(4) cubic coefficient of the strictly healthy content: 0, multiplet by multiplet (G1). It is non-zero, 2 (n1 - n2) in units of the 4, on degenerate healthy loci where the two residual classes lose different numbers of Weyl fields; the residual group does not tie the two classes. The SU(2) factors have no cubic invariant; global and gravitational questions are not analysed." },
};
tables["predictions"] = new Dictionary<string, object>
{
    ["held"] = new[] { "P1", "P2", "P3", "P4", "P5", "P6", "P7", "P8 (for a != 0 and non-degenerate Weyl part)", "P12", "P13", "P14", "P15 (by argument)" },
    ["heldInPart"] = new[] { "P9: every a != 0 statement held; the hyperbolic core with a = 0 is NOT unhealthy but degenerate healthy and empty", "P10: all stated values held; the list of degenerate loci was incomplete (a = 0, b != 0 was missing)" },
    ["refuted"] = new[] { "P11: a = 0, b != 0 is healthy (degenerate): nothing from the vector-spinor propagates and the coupled Weyl combination is removed" },
};

// =====================================================================================================
// output
// =====================================================================================================
int passed = checks.Count(c => (bool)c["passed"]);
string terminal = passed == checks.Count
    ? "one-form-spinor-healthy-content-audit-complete-gauge-type-symmetry-forced-two-spin-half-16-families-rigid-on-strictly-healthy-set-third-naive-unit-is-gauge-part-cross-coupling-removable-interacting-consistency-not-analysed"
    : "one-form-spinor-healthy-content-audit-review-required";
var root = new Dictionary<string, object>
{
    ["phaseId"] = "phase662-one-form-spinor-healthy-content-audit",
    ["terminalStatus"] = terminal,
    ["construction"] = "OUR construction: one handedness per field (nu+, zeta-), added positive structure of phase661, abstract-bundle reading, free level, base dependence only. Not the author's theory; no prediction; no comparison with observation.",
    ["checksPassed"] = passed,
    ["checksTotal"] = checks.Count,
    ["checks"] = checks,
    ["tables"] = tables,
    ["conventions"] = new Dictionary<string, object> { ["healthySignOfGaugeInvariantWord"] = sigma, ["vectorSpinorSignConvention"] = vecSign, ["metric"] = "(+,-,-,-), chiral gamma matrices", ["rootOfLeftHandedWeylAtLabelPlusHalf"] = rootL == 0 ? "E=+k" : "E=-k", ["rootOfVectorSpinorAtLabelPlusThreeHalves"] = root32 == 0 ? "E=+k" : "E=-k" },
    ["promotedPhysicalMassClaimCount"] = 0,
};
var summary = new Dictionary<string, object>
{
    ["phaseId"] = root["phaseId"], ["terminalStatus"] = terminal, ["checksPassed"] = passed, ["checksTotal"] = checks.Count,
    ["realParametersLabelFamily"] = 17, ["realParametersResidualGroupFamily"] = 54,
    ["gaugeTypeSymmetryForcedWhenGammaTracelessPartPropagates"] = true,
    ["contentIntegers"] = tables["contentIntegers"],
    ["su4CubicCoefficientStrictContent"] = totalStrict.ToString(),
    ["exceptionalLoci"] = loci,
    ["draftText"] = tables["draftText"],
    ["caveats"] = tables["caveats"],
    ["predictions"] = tables["predictions"],
    ["checks"] = checks,
    ["promotedPhysicalMassClaimCount"] = 0,
};
string dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "output");
dir = Path.GetFullPath(dir);
Directory.CreateDirectory(dir);
var opt = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(dir, "one_form_spinor_healthy_content_audit.json"), JsonSerializer.Serialize(root, opt));
File.WriteAllText(Path.Combine(dir, "one_form_spinor_healthy_content_audit_summary.json"), JsonSerializer.Serialize(summary, opt));
Console.WriteLine($"terminalStatus: {terminal}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
Console.WriteLine($"elapsed: {sw.Elapsed.TotalSeconds:F1} s");
return 0;
