using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P662;
using P663;

// Phase663 - charged helicity-3/2 multiplet of OUR single-handedness construction: consistency beyond free
// level. Not the author's theory; no prediction; no comparison with observation. Exact arithmetic only
// (rationals, Gaussian rationals, integers). Criteria and predictions: predictions_before_run.txt.

var sw = Stopwatch.StartNew();
var checks = new List<Dictionary<string, object>>();
var tables = new Dictionary<string, object>();
void Check(string id, bool passed, string detail)
{
    checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["passed"] = passed, ["detail"] = detail });
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}

ulong seed = 663663663UL;
int RandInt(int lo, int hi)
{
    seed = seed * 6364136223846793005UL + 1442695040888963407UL;
    return lo + (int)((seed >> 33) % (ulong)(hi - lo + 1));
}
Q RandQ() => new Q(RandInt(-6, 6), RandInt(1, 4));
Q RandQnz() { while (true) { var q = RandQ(); if (!q.IsZero) return q; } }
GQ RandG() => new GQ(RandQ(), RandQ());
GQ Half = new GQ(new Q(1, 2), Q.Zero);

// =====================================================================================================
// A. The obstruction (four-component form, chiral basis)
// =====================================================================================================
var Gam = G4.Gam; var Eta = G4.Eta;
bool cliff = true;
for (int m = 0; m < 4; m++)
    for (int n = 0; n < 4; n++)
    {
        var ac = LA.Add(LA.Mul(Gam[m], Gam[n]), LA.Mul(Gam[n], Gam[m]));
        cliff &= LA.Equal(ac, LA.Scale(G4.One4, m == n ? 2 * Eta[m] : 0));
    }
bool g5ok = LA.Equal(LA.Mul(G4.G5, G4.G5), G4.One4) && Enumerable.Range(0, 4).All(m => LA.IsZero(LA.Add(LA.Mul(G4.G5, Gam[m]), LA.Mul(Gam[m], G4.G5))));
bool cOk = Enumerable.Range(0, 4).All(m => LA.Equal(LA.Mul(G4.C, Gam[m]), LA.Scale(LA.Mul(G4.Transpose(Gam[m]), G4.C), -GQ.One)));
bool cAnti = LA.Equal(G4.Transpose(G4.C), LA.Scale(G4.C, -GQ.One));
Check("A1-gamma-algebra-chirality-and-charge-conjugation", cliff && g5ok && cOk && cAnti && G4.RIdx.Length == 2,
    $"Clifford relations (+,-,-,-): {cliff}; gamma5 squares to 1 and anticommutes: {g5ok}; C gamma^mu = -(gamma^mu)^T C: {cOk}; C antisymmetric: {cAnti}; right-handed components: [{string.Join(",", G4.RIdx)}]");

// gamma^{mu nu rho} = c eps^{mu nu rho sigma} gamma_sigma gamma5
GQ cEps = GQ.Zero; bool cFound = false; int cCases = 0;
foreach (var cand in new[] { GQ.One, -GQ.One, GQ.I, -GQ.I })
{
    bool ok = true; int cases = 0;
    for (int m = 0; m < 4 && ok; m++)
        for (int n = 0; n < 4 && ok; n++)
            for (int r = 0; r < 4 && ok; r++)
            {
                var lhs = G4.Gam3(m, n, r);
                var rhs = LA.Zero(4, 4);
                for (int s = 0; s < 4; s++)
                {
                    int e = G4.Eps(m, n, r, s);
                    if (e != 0) rhs = LA.Add(rhs, LA.Scale(LA.Mul(G4.Low(s), G4.G5), cand * e));
                }
                ok &= LA.Equal(lhs, rhs); cases++;
            }
    if (ok) { cEps = cand; cFound = true; cCases = cases; break; }
}
Check("A2-three-gamma-word-is-dual-vector-word", cFound && !cEps.IsReal,
    $"gamma^(mu nu rho) = c eps^(mu nu rho sigma) gamma_sigma gamma5 holds for all {cCases} index triples with c = {cEps} (eps^0123 = +1, gamma5 = i g0 g1 g2 g3)");

// 16 x 16 blocks B_nu[(mu a),(rho b)] = (gamma0 gamma^{mu nu rho})_{ab}
var Bnu = new GQ[4][,];
for (int n = 0; n < 4; n++)
{
    Bnu[n] = LA.Zero(16, 16);
    for (int m = 0; m < 4; m++)
        for (int r = 0; r < 4; r++)
        {
            var g = LA.Mul(Gam[0], G4.Gam3(m, n, r));
            for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) Bnu[n][m * 4 + a, r * 4 + b] = g[a, b];
        }
}
GQ[,] Comm(GQ[,] a, GQ[,] b) => LA.Sub(LA.Mul(a, b), LA.Mul(b, a));
GQ[,] Kernel(GQ[][,] M)
{
    int d = M[0].GetLength(0);
    var k = LA.Zero(16 * d, 16 * d);
    for (int n = 0; n < 4; n++) k = LA.Add(k, G4.Kron(Bnu[n], M[n]));
    return k;
}
GQ[,] GaugeMap(GQ[][,] M)   // (rho b j) <- (b k): (M_rho)_{jk}
{
    int d = M[0].GetLength(0);
    var g = LA.Zero(16 * d, 4 * d);
    for (int r = 0; r < 4; r++)
        for (int b = 0; b < 4; b++)
            for (int j = 0; j < d; j++)
                for (int k = 0; k < d; k++)
                    g[(r * 4 + b) * d + j, b * d + k] = M[r][j, k];
    return g;
}
GQ[,][,] FieldStrength(GQ[][,] M)
{
    var f = new GQ[4, 4][,];
    for (int n = 0; n < 4; n++) for (int r = 0; r < 4; r++) f[n, r] = Comm(M[n], M[r]);
    return f;
}
GQ[,][,] Dual(GQ[,][,] f)   // Ft^{mu sigma} = (1/2) eps^{mu sigma nu rho} F_{nu rho}
{
    int d = f[0, 0].GetLength(0);
    var t = new GQ[4, 4][,];
    for (int m = 0; m < 4; m++)
        for (int s = 0; s < 4; s++)
        {
            t[m, s] = LA.Zero(d, d);
            for (int n = 0; n < 4; n++)
                for (int r = 0; r < 4; r++)
                {
                    int e = G4.Eps(m, s, n, r);
                    if (e != 0) t[m, s] = LA.Add(t[m, s], LA.Scale(f[n, r], Half * e));
                }
        }
    return t;
}
GQ[,] Obstruction(GQ[,][,] ft)   // [(mu a i),(b k)] = c sum_sigma (gamma0 gamma_sigma gamma5)_{ab} Ft^{mu sigma}_{ik}
{
    int d = ft[0, 0].GetLength(0);
    var o = LA.Zero(16 * d, 4 * d);
    for (int m = 0; m < 4; m++)
        for (int s = 0; s < 4; s++)
        {
            var g = LA.Scale(LA.Mul(LA.Mul(Gam[0], G4.Low(s)), G4.G5), cEps);
            for (int a = 0; a < 4; a++)
                for (int b = 0; b < 4; b++)
                {
                    if (g[a, b].IsZero) continue;
                    for (int i = 0; i < d; i++)
                        for (int k = 0; k < d; k++)
                            o[(m * 4 + a) * d + i, b * d + k] = o[(m * 4 + a) * d + i, b * d + k] + g[a, b] * ft[m, s][i, k];
                }
        }
    return o;
}
GQ[,] RandAntiHerm(int d)
{
    var a = LA.Zero(d, d);
    for (int i = 0; i < d; i++) for (int j = 0; j < d; j++) a[i, j] = RandG();
    return LA.Sub(a, LA.Dagger(a));
}

// Operator model: D_mu -> arbitrary anti-Hermitian matrices M_mu, F = [M, M]
int trials = 4; bool idAll = true; bool hermAll = true; bool nonZeroAll = true; GQ kappa = GQ.Zero; int rankGeneric = -1;
for (int t = 0; t < trials; t++)
{
    var M = Enumerable.Range(0, 4).Select(_ => RandAntiHerm(3)).ToArray();
    var K = Kernel(M);
    if (LA.IsHermitian(K)) { if (t == 0) kappa = GQ.One; hermAll &= kappa == GQ.One; }
    else if (LA.IsHermitian(LA.Scale(K, GQ.I))) { if (t == 0) kappa = GQ.I; hermAll &= kappa == GQ.I; }
    else hermAll = false;
    var lhs = LA.Mul(K, GaugeMap(M));
    var ob = Obstruction(Dual(FieldStrength(M)));
    idAll &= LA.Equal(lhs, ob);
    nonZeroAll &= !LA.IsZero(ob);
    if (t == 0) rankGeneric = LA.Rank(ob);
}
Check("A3-minimal-coupling-variation-equals-field-strength-word", idAll && hermAll && nonZeroAll,
    $"operator model, {trials} random anti-Hermitian quadruples M_mu (3x3 Gaussian rationals): kernel k*gamma0 gamma^(mu nu rho) M_nu is Hermitian with k = {kappa}; " +
    $"K (M eps) = (1/2) gamma0 gamma^(mu nu rho) [M_nu, M_rho] eps = c gamma0 Ft^(mu sigma) gamma_sigma gamma5 eps exactly, c = {cEps}; non-zero in every trial; rank of the 48x12 matrix in trial 0: {rankGeneric}");

// Controls: commuting covariant derivatives
bool ctlA0, ctlSinglet;
{
    var p = new[] { new Q(5, 1), new Q(3, 1), new Q(4, 1), new Q(0, 1) };
    var M = p.Select(x => LA.Scale(LA.Id(3), new GQ(Q.Zero, x))).ToArray();
    ctlA0 = LA.IsZero(LA.Mul(Kernel(M), GaugeMap(M))) && LA.IsZero(Obstruction(Dual(FieldStrength(M))));
    var M2 = Enumerable.Range(0, 4).Select(_ =>
    {
        var m = LA.Zero(3, 3);
        for (int i = 0; i < 3; i++) m[i, i] = new GQ(Q.Zero, RandQnz());
        return m;
    }).ToArray();
    ctlSinglet = LA.IsZero(LA.Mul(Kernel(M2), GaugeMap(M2))) && !LA.IsZero(Kernel(M2));
}
Check("A4-controls-variation-vanishes-for-commuting-derivatives", ctlA0 && ctlSinglet,
    $"A = 0 (M_mu = i p_mu): variation zero: {ctlA0}; uncharged field (T = 0, three independent momenta, M_mu diagonal): variation zero with non-zero kernel: {ctlSinglet}");

// Explicit generators: su(2), D = i p + A^a T_a
bool su2Ok;
{
    var z = GQ.Zero; var o = GQ.One; var ii = GQ.I;
    var sig = new[] { new GQ[,] { { z, o }, { o, z } }, new GQ[,] { { z, -ii }, { ii, z } }, new GQ[,] { { o, z }, { z, -o } } };
    var T = sig.Select(s => LA.Scale(s, new GQ(Q.Zero, new Q(-1, 2)))).ToArray();
    var A = new Q[4, 3];
    for (int m = 0; m < 4; m++) for (int a = 0; a < 3; a++) A[m, a] = RandQnz();
    var p = new[] { RandQnz(), RandQnz(), RandQnz(), RandQnz() };
    var M = new GQ[4][,];
    for (int m = 0; m < 4; m++)
    {
        M[m] = LA.Scale(LA.Id(2), new GQ(Q.Zero, p[m]));
        for (int a = 0; a < 3; a++) M[m] = LA.Add(M[m], LA.Scale(T[a], A[m, a]));
    }
    var F = FieldStrength(M);
    bool fOk = true;
    for (int m = 0; m < 4; m++)
        for (int n = 0; n < 4; n++)
        {
            var expect = LA.Zero(2, 2);
            for (int a = 0; a < 3; a++)
            {
                int b = (a + 1) % 3, c2 = (a + 2) % 3;
                // F^a = A^b_m A^c_n - A^c_m A^b_n  (structure constants eps_abc for T_a = -i sigma_a / 2)
                expect = LA.Add(expect, LA.Scale(T[a], A[m, b] * A[n, c2] - A[m, c2] * A[n, b]));
            }
            fOk &= LA.Equal(F[m, n], expect);
        }
    var ob = Obstruction(Dual(F));
    su2Ok = fOk && LA.Equal(LA.Mul(Kernel(M), GaugeMap(M)), ob) && !LA.IsZero(ob);
}
Check("A5-explicit-su2-doublet-constant-potential", su2Ok,
    "D_mu = i p_mu + A^a_mu T_a on a doublet (T_a = -i sigma_a/2, random rational A, p): F^a_(mu nu) = eps_abc A^b_mu A^c_nu and the variation equals c gamma0 Ft^(a mu sigma) gamma_sigma gamma5 T_a, non-zero");

// Abelian-type obstruction matrix for a numerical antisymmetric F (one internal component)
GQ[,][,] NumF(Q[,] f)
{
    var r = new GQ[4, 4][,];
    for (int m = 0; m < 4; m++) for (int n = 0; n < 4; n++) r[m, n] = new GQ[,] { { f[m, n] } };
    return r;
}
Q[,] RandF()
{
    var f = new Q[4, 4];
    for (int m = 0; m < 4; m++) { f[m, m] = Q.Zero; for (int n = m + 1; n < 4; n++) { f[m, n] = RandQnz(); f[n, m] = -f[m, n]; } }
    return f;
}
int[] R = G4.RIdx; int[] L = Enumerable.Range(0, 4).Except(R).ToArray();
int[] VR = Enumerable.Range(0, 4).SelectMany(m => R.Select(a => m * 4 + a)).ToArray();   // right-handed vector-spinor rows
int[] VL = Enumerable.Range(0, 4).SelectMany(m => L.Select(a => m * 4 + a)).ToArray();
bool weylRank = true; bool mixZero = true; var weylRanks = new List<int>();
for (int t = 0; t < 3; t++)
{
    var ob = Obstruction(Dual(NumF(RandF())));
    int rk = LA.Rank(G4.Sub(ob, VR, R)); weylRanks.Add(rk);
    weylRank &= rk == 2 && LA.Rank(G4.Sub(ob, VL, L)) == 2;
    mixZero &= LA.IsZero(G4.Sub(ob, VR, L)) && LA.IsZero(G4.Sub(ob, VL, R));
}
Check("A6-obstruction-has-full-rank-on-weyl-parameters", weylRank && mixZero,
    $"psi-bar_mu Ft^(mu sigma) gamma_sigma eps between a right-handed vector-spinor and a right-handed parameter: rank [{string.Join(",", weylRanks)}] of 2 for three random rational CONSTANT F (no parameter escapes); blocks mixing the two handednesses vanish: {mixZero}. A constant F solves the free gauge-field equation, so the obstruction is not proportional to that equation.");

// On-shell survival: null momentum, solution space of the free gauge-invariant equation
int solDim, gaugeRankOn, solRankOn; bool gaugeInSol;
{
    var p = new[] { new Q(5, 1), new Q(3, 1), new Q(4, 1), new Q(0, 1) };
    var Mp = p.Select(x => new GQ[,] { { new GQ(Q.Zero, x) } }).ToArray();
    var Kp = Kernel(Mp);
    var KpR = G4.Sub(Kp, Enumerable.Range(0, 16).ToArray(), VR);
    var sol = LA.NullSpace(KpR);                       // 8 x s
    solDim = sol.GetLength(1);
    var gauge = LA.Zero(8, 2);
    for (int m = 0; m < 4; m++) for (int a = 0; a < 2; a++) gauge[m * 2 + a, a] = p[m];
    gaugeInSol = LA.IsZero(LA.Mul(KpR, gauge));
    var obRR = G4.Sub(Obstruction(Dual(NumF(RandF()))), VR, R);   // 8 x 2
    solRankOn = LA.Rank(LA.Mul(LA.Dagger(sol), obRR));
    gaugeRankOn = LA.Rank(LA.Mul(LA.Dagger(gauge), obRR));
}
Check("A7-obstruction-nonzero-on-free-solutions", solDim == 3 && gaugeInSol && solRankOn >= 1,
    $"null momentum (5,3,4,0): solution space of the free right-handed equation has dimension {solDim} (2 pure gauge + 1 helicity state), pure gauge inside it: {gaugeInSol}; " +
    $"the obstruction form restricted to solutions has rank {solRankOn}, on the pure-gauge part alone rank {gaugeRankOn}. It does not vanish on free solutions; with 3 solutions against 2 parameters this test CANNOT isolate the helicity state, so it says nothing about amplitudes (that statement is taken from the literature).");

// Pauli-type words psi-bar_mu X^{mu nu}(F) psi_nu and the shift delta psi_nu = gamma_nu eps'
GQ[,] Sslash(Q[,] f)
{
    var s = LA.Zero(4, 4);
    for (int r = 0; r < 4; r++) for (int q = 0; q < 4; q++) if (!f[r, q].IsZero) s = LA.Add(s, LA.Scale(LA.Mul(Gam[r], Gam[q]), Half * f[r, q]));
    return s;
}
Q Fup(Q[,] f, int m, int n) => f[m, n] * Eta[m] * Eta[n];
GQ[][,] PauliWords(Q[,] f, int m, int n)
{
    var ft = Dual(NumF(f));
    var S = Sslash(f);
    var fg = LA.Zero(4, 4); var fgm = LA.Zero(4, 4);
    for (int r = 0; r < 4; r++)
    {
        fg = LA.Add(fg, LA.Scale(G4.Low(r), Fup(f, n, r)));     // F^{nu rho} gamma_rho
        fgm = LA.Add(fgm, LA.Scale(G4.Low(r), Fup(f, m, r)));   // F^{mu rho} gamma_rho
    }
    return new[]
    {
        LA.Scale(G4.One4, Fup(f, m, n)),
        LA.Scale(G4.G5, ft[m, n][0, 0]),
        LA.Scale(S, m == n ? Eta[m] : 0),
        LA.Mul(LA.Mul(Gam[m], S), Gam[n]),
        LA.Mul(Gam[m], fg),
        LA.Mul(fgm, Gam[n]),
    };
}
string[] pauliNames = { "F^(mu nu)", "gamma5 Ft^(mu nu)", "eta^(mu nu) F-slash", "gamma^mu F-slash gamma^nu", "gamma^mu F^(nu rho) gamma_rho", "F^(mu rho) gamma_rho gamma^nu" };
var basisF = new List<Q[,]>();
for (int m = 0; m < 4; m++)
    for (int n = m + 1; n < 4; n++)
    {
        var f = new Q[4, 4];
        for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) f[i, j] = Q.Zero;
        f[m, n] = Q.One; f[n, m] = -Q.One; basisF.Add(f);
    }
int nW = 6;
// Dirac: rows (F basis) x (mu a) x b ; columns: words ; rhs: obstruction
var sysD = LA.Zero(6 * 64, nW); var rhsD = LA.Zero(6 * 64, 1);
bool weylWordsVanish = true; bool weylShiftVanish = true;
for (int fi = 0; fi < 6; fi++)
{
    var f = basisF[fi];
    var ob = Obstruction(Dual(NumF(f)));
    for (int m = 0; m < 4; m++)
    {
        var acc = Enumerable.Range(0, nW).Select(_ => LA.Zero(4, 4)).ToArray();
        for (int n = 0; n < 4; n++)
        {
            var w = PauliWords(f, m, n);
            for (int k = 0; k < nW; k++)
            {
                acc[k] = LA.Add(acc[k], LA.Mul(LA.Mul(Gam[0], w[k]), G4.Low(n)));
                // the word itself between two right-handed fields: P_R gamma0 X P_R
                var bil = LA.Mul(LA.Mul(G4.PR, LA.Mul(Gam[0], w[k])), G4.PR);
                weylWordsVanish &= LA.IsZero(bil);
            }
        }
        for (int k = 0; k < nW; k++)
        {
            // shift of a right-handed field by gamma_nu eta, eta left-handed: P_R gamma0 X gamma_nu P_L
            weylShiftVanish &= LA.IsZero(LA.Mul(LA.Mul(G4.PR, acc[k]), G4.PL));
            for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) sysD[fi * 64 + (m * 4 + a) * 4 + b, k] = acc[k][a, b];
        }
        for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) rhsD[fi * 64 + (m * 4 + a) * 4 + b, 0] = -ob[m * 4 + a, b];
    }
}
int rkD = LA.Rank(sysD); int rkDaug = LA.Rank(LA.HStack(sysD, rhsD));
var solD = new List<string>();
if (rkD == rkDaug)
{
    var ns = LA.NullSpace(LA.HStack(sysD, rhsD));   // vectors (x, t) with sys x + t rhs = 0
    for (int k = 0; k < ns.GetLength(1); k++)
    {
        if (ns[nW, k].IsZero) continue;
        var x = Enumerable.Range(0, nW).Select(i => (-(ns[i, k] / ns[nW, k])).ToString());
        solD.Add("(" + string.Join(", ", x) + ")"); break;
    }
}
Check("A8-control-vector-like-multiplet-lowest-order-pauli-condition-solvable", rkD == rkDaug && rkD > 0,
    $"Dirac (vector-like) vector-spinor, six Pauli-type words [{string.Join("; ", pauliNames)}], shift delta psi_nu = gamma_nu eps: 'shift variation of the words = minus the obstruction' for all F has rank {rkD}, augmented rank {rkDaug}: solvable; one solution {string.Join("", solD)}. Only this single condition is tested.");
int rkWaug;
{
    // Weyl: every word and every shift variation vanishes; the right-hand side restricted to right-handed fields does not.
    var rhsW = LA.Zero(6 * 16, 1);
    for (int fi = 0; fi < 6; fi++)
    {
        var obRR = G4.Sub(Obstruction(Dual(NumF(basisF[fi]))), VR, R);
        for (int i = 0; i < 8; i++) for (int b = 0; b < 2; b++) rhsW[fi * 16 + i * 2 + b, 0] = obRR[i, b];
    }
    rkWaug = LA.Rank(rhsW);
}
Check("A9-weyl-vector-spinor-dirac-type-pauli-words-vanish-identically", weylWordsVanish && weylShiftVanish && rkWaug == 1,
    $"between two right-handed fields all six words vanish (P_R gamma0 X P_R = 0): {weylWordsVanish}; so do their shift variations: {weylShiftVanish}; system rank 0, augmented rank {rkWaug}: NOT solvable. Any Pauli-type word on one Weyl field must be of Majorana type and needs an internal invariant (section B).");

// Lorentz-invariant zeroth-order bilinears on one right-handed vector-spinor
int lorInv, lorAnti; bool lorKnown; int lorSign = 0;
{
    var CR = G4.Sub(G4.C, R, R);
    var N1 = LA.Zero(8, 8); var N2 = LA.Zero(8, 8);
    for (int m = 0; m < 4; m++)
        for (int n = 0; n < 4; n++)
        {
            var cg = G4.Sub(LA.Mul(G4.C, G4.Gam2(m, n)), R, R);
            for (int a = 0; a < 2; a++)
                for (int b = 0; b < 2; b++)
                {
                    N1[m * 2 + a, n * 2 + b] = cg[a, b] * new GQ(new Q(Eta[m] * Eta[n], 1), Q.Zero);
                    if (m == n) N2[m * 2 + a, n * 2 + b] = CR[a, b] * new GQ(new Q(Eta[m], 1), Q.Zero);
                }
        }
    List<GQ[,]> GensFor(int s)
    {
        var gens = new List<GQ[,]>();
        for (int m = 0; m < 4; m++)
            for (int n = m + 1; n < 4; n++)
            {
                var sig = G4.Sub(LA.Scale(G4.Gam2(m, n), Half), R, R);
                var lv = LA.Zero(4, 4);
                // (L^{mn})^alpha_beta = eta^{m alpha} delta^n_beta - eta^{n alpha} delta^m_beta
                lv[m, n] = lv[m, n] + new GQ(new Q(Eta[m], 1), Q.Zero);
                lv[n, m] = lv[n, m] - new GQ(new Q(Eta[n], 1), Q.Zero);
                gens.Add(LA.Add(G4.Kron(LA.Id(4), sig), LA.Scale(G4.Kron(lv, LA.Id(2)), s)));
            }
        return gens;
    }
    List<GQ[,]>? lg = null;
    foreach (int s in new[] { 1, -1 })
    {
        var g = GensFor(s);
        if (Inv.CheckInvariant(g, N1, true) && Inv.CheckInvariant(g, N2, true)) { lg = g; lorSign = s; break; }
    }
    lorKnown = lg != null && !LA.IsZero(N1) && !LA.IsZero(N2);
    var basis = lg == null ? new List<GQ[,]>() : Inv.Invariants(lg, true);
    lorInv = basis.Count;
    lorAnti = Inv.SymDim(basis, -1);
    int lorSym = Inv.SymDim(basis, +1);
    lorKnown &= lorSym == 0;
}
Check("A10-mass-type-lorentz-bilinears-require-symmetric-internal-matrix", lorKnown && lorInv == 2 && lorAnti == 2,
    $"right-handed vector-spinor (8 components): psi^T C gamma_(mu nu) psi and psi^T C psi (index contracted) are invariant (vector-generator sign {lorSign}); explicit null space of the invariance equations: {lorInv} invariants, antisymmetric part of dimension {lorAnti}, symmetric part 0. Fields anticommute, so the internal mass matrix must be SYMMETRIC.");

// =====================================================================================================
// B. Internal representation theory
// =====================================================================================================
bool cl10 = true;
var G10 = Enumerable.Range(0, 10).Select(Fock.Gamma).ToArray();
for (int a = 0; a < 10; a++)
    for (int b = a; b < 10; b++)
        cl10 &= LA.Equal(LA.Add(LA.Mul(G10[a], G10[b]), LA.Mul(G10[b], G10[a])), LA.Scale(LA.Id(32), a == b ? 2 : 0));
bool cartanOk = true;
for (int k = 0; k < 5; k++)
{
    var j = Fock.Restrict(Fock.J(2 * k, 2 * k + 1));
    cartanOk &= j != null && LA.Equal(j, LA.Scale(Fock.Diag16(w => new Q(w[k], 2)), GQ.I));
}
GQ[,] Res(GQ[,] m32) => Fock.Restrict(m32) ?? throw new InvalidOperationException("operator leaks out of the 16");
GQ[,] E(int i, int j) => Res(LA.Mul(Fock.Adag(i), Fock.A(j)));
GQ[,] EE(int i, int j) => Res(LA.Mul(Fock.Adag(i), Fock.Adag(j)));
GQ[,] AA(int i, int j) => Res(LA.Mul(Fock.A(i), Fock.A(j)));
GQ[,] Jr(int a, int b) => Res(Fock.J(a, b));
GQ[,] Cart(int k) => Fock.Diag16(w => new Q(w[k], 2));
int[] Rt(int i, int si, int j, int sj) { var v = new int[5]; v[i] = si; v[j] = sj; return v; }
Q[,] Rows(params Q[][] rows)
{
    var p = new Q[rows.Length, 5];
    for (int i = 0; i < rows.Length; i++) for (int k = 0; k < 5; k++) p[i, k] = rows[i][k];
    return p;
}
Q[] Row(params int[] num3) => num3.Select(x => new Q(x, 3)).ToArray();   // entries in thirds
Q[] Unit(int k) => Enumerable.Range(0, 5).Select(i => i == k ? Q.One : Q.Zero).ToArray();
GQ[,] DiagRow(Q[,] p, int r) => Fock.Diag16(w => { Q v = Q.Zero; for (int k = 0; k < 5; k++) v = v + p[r, k] * new Q(w[k], 2); return v; });
var id5 = Rows(Unit(0), Unit(1), Unit(2), Unit(3), Unit(4));
// traceless colour coordinates t_i = s_i - mean(s1,s2,s3)
Q[] t1 = Row(2, -1, -1, 0, 0), t2 = Row(-1, 2, -1, 0, 0), t3 = Row(-1, -1, 2, 0, 0);
Q[] t3A = new[] { Q.Zero, Q.Zero, Q.Zero, new Q(1, 2), new Q(1, 2) };
Q[] yRow = new[] { new Q(-1, 3), new Q(-1, 3), new Q(-1, 3), new Q(1, 2), new Q(-1, 2) };
Q[] qRow = new[] { new Q(-1, 3), new Q(-1, 3), new Q(-1, 3), Q.One, Q.Zero };

List<GQ[,]> su3Gens = new(); List<int[]> su3Roots = new();
for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) if (i != j) su3Gens.Add(E(i, j));
for (int i = 0; i < 3; i++) for (int j = i + 1; j < 3; j++) su3Roots.Add(Rt(i, 1, j, -1));
List<GQ[,]> so6Gens = new(); List<int[]> so6Roots = new();
for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) if (i != j) so6Gens.Add(E(i, j));
for (int i = 0; i < 3; i++) for (int j = i + 1; j < 3; j++) { so6Gens.Add(EE(i, j)); so6Gens.Add(AA(i, j)); so6Roots.Add(Rt(i, 1, j, -1)); so6Roots.Add(Rt(i, 1, j, 1)); }
var su2AGens = new List<GQ[,]> { EE(3, 4), AA(3, 4) }; var su2ARoot = Rt(3, 1, 4, 1);
var su2BGens = new List<GQ[,]> { E(3, 4), E(4, 3) }; var su2BRoot = Rt(3, 1, 4, -1);
var cart5 = Enumerable.Range(0, 5).Select(Cart).ToList();
List<GQ[,]> so10Gens = new(); List<int[]> so10Roots = new();
for (int i = 0; i < 5; i++) for (int j = 0; j < 5; j++) if (i != j) so10Gens.Add(E(i, j));
for (int i = 0; i < 5; i++) for (int j = i + 1; j < 5; j++) { so10Gens.Add(EE(i, j)); so10Gens.Add(AA(i, j)); so10Roots.Add(Rt(i, 1, j, -1)); so10Roots.Add(Rt(i, 1, j, 1)); }

List<GQ[,]> Cat(params IEnumerable<GQ[,]>[] parts) => parts.SelectMany(x => x).ToList();
var pY = Rows(t1, t2, t3, t3A, yRow);
var pQ = Rows(t1, t2, t3, qRow);
var pSo6So3 = Rows(Unit(0), Unit(1), Unit(2), Unit(3));
var pSo5So4 = Rows(Unit(0), Unit(1), Unit(3), Unit(4));
var so5Gens = new List<GQ[,]>();
for (int a = 0; a < 5; a++) for (int b = a + 1; b < 5; b++) so5Gens.Add(Jr(a, b));
var so3Gens = new List<GQ[,]> { Jr(6, 7), Jr(6, 8), Jr(7, 8) };

var subs = new List<(SubAlg S, int Rank, string Reading, long ExpectedWeyl)>
{
    (new SubAlg("so(10) label (complexified spin(6,4))", id5, so10Roots, Cat(so10Gens, cart5), 45), 5, "label", 1920),
    (new SubAlg("so(6)+so(4) = su(4)+su(2)+su(2) (compact residual)", id5, so6Roots.Concat(new[] { su2ARoot, su2BRoot }), Cat(so6Gens, su2AGens, su2BGens, cart5), 21), 5, "residual", 96),
    (new SubAlg("su(3)+su(2)_A+su(2)_B+u(1)_(B-L)", id5, su3Roots.Concat(new[] { su2ARoot, su2BRoot }), Cat(su3Gens, su2AGens, su2BGens, cart5), 15), 5, "chain", 24),
    (new SubAlg("su(3)+su(2)_A+u(1)_T3B+u(1)_(B-L)", id5, su3Roots.Concat(new[] { su2ARoot }), Cat(su3Gens, su2AGens, cart5), 13), 5, "chain", 12),
    (new SubAlg("su(3)+su(2)_A+u(1)_Y (hypercharge-type)", pY, su3Roots.Concat(new[] { su2ARoot }), Cat(su3Gens, su2AGens, Enumerable.Range(0, 5).Select(r => DiagRow(pY, r))), 12), 4, "chain", 12),
    (new SubAlg("su(3)+u(1)_Q (colour-and-charge)", pQ, su3Roots, Cat(su3Gens, Enumerable.Range(0, 4).Select(r => DiagRow(pQ, r))), 9), 3, "chain", 6),
    (new SubAlg("so(6)+so(3) = su(4)+su(2)_diag (stabiliser of a fibre vector in the so(4) block)", pSo6So3, so6Roots.Concat(new[] { su2ARoot, su2BRoot }), Cat(so6Gens, new[] { Cart(0), Cart(1), Cart(2) }, so3Gens), 18), 4, "vector stabiliser", 48),
    (new SubAlg("so(5)+so(4) = sp(4)+su(2)+su(2) (stabiliser of a fibre vector in the so(6) block)", pSo5So4,
        new[] { Rt(0, 1, 1, 1), Rt(0, 1, 1, -1), Rt(0, 1, 2, 1), Rt(1, 1, 2, 1), su2ARoot, su2BRoot }, Cat(so5Gens, su2AGens, su2BGens, new[] { Cart(3), Cart(4) }), 16), 4, "vector stabiliser", 32),
};

var W16 = Fock.Even16.Select(Fock.Weight2).ToList();
var W16bar = W16.Select(w => w.Select(x => -x).ToArray()).ToList();
var W10 = Enumerable.Range(0, 5).SelectMany(k => new[] { 1, -1 }.Select(s => { var v = new int[5]; v[k] = 2 * s; return v; })).ToList();
var sym16 = new List<int[]>(); var alt16 = new List<int[]>();
for (int i = 0; i < 16; i++)
    for (int j = i; j < 16; j++)
    {
        var w = W16[i].Zip(W16[j], (a, b) => a + b).ToArray();
        sym16.Add(w); if (i != j) alt16.Add(w);
    }
bool evenMinus = W16.All(w => w.Count(x => x < 0) % 2 == 0) && W16.Count == 16;
Check("B1-oscillator-model-of-the-16", cl10 && cartanOk && evenMinus,
    $"ten generators satisfy the Clifford relations: {cl10}; J_(2k,2k+1) = i s_k on the 16: {cartanOk}; 16 weights (+-1/2)^5 with an even number of minus signs: {evenMinus}");

int SpanRank(List<GQ[,]> gens)
{
    int n = gens[0].GetLength(0);
    var m = LA.Zero(gens.Count, n * n);
    for (int k = 0; k < gens.Count; k++) for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) m[k, i * n + j] = gens[k][i, j];
    return LA.Rank(m);
}
string WStr(Q[] w) => "(" + string.Join(",", w.Select(x => x.ToString())) + ")";

bool dimsOk = true; var dimDetail = new List<string>();
foreach (var (s, rank, _, expW) in subs)
{
    int span = SpanRank(s.Gens);
    int dim = s.Roots.Count + rank;
    bool ok = span == s.DeclaredDim && dim == s.DeclaredDim && s.Weyl.Count == expW;
    dimsOk &= ok;
    dimDetail.Add($"{s.Name}: dim {dim}, generator span {span}, |W| {s.Weyl.Count}");
}
Check("B2-subalgebra-dimensions-generator-spans-and-weyl-groups", dimsOk, string.Join("; ", dimDetail));

WSet Adj(SubAlg s, int rank)
{
    var r = new WSet();
    foreach (var x in s.Roots) r.Add(x, 1);
    r.Add(Enumerable.Repeat(Q.Zero, s.M).ToArray(), rank);
    return r;
}

var massRows = new List<Dictionary<string, object>>();
var routeRows = new List<Dictionary<string, object>>();
var goldRows = new List<Dictionary<string, object>>();
bool twoMethods = true, rankExact = true, selfConjIff = true, goldMatches = true;
var rankBy = new Dictionary<string, int>(); var symBy = new Dictionary<string, int>(); var altBy = new Dictionary<string, int>();
var pauliBy = new Dictionary<string, long>(); var adjBy = new Dictionary<string, long>(); var dABy = new Dictionary<string, long>();
var decompBy = new Dictionary<string, List<(Q[] Lam, long Mult, long Dim)>>();
string colourChargePairs = "";
foreach (var (s, rank, reading, _) in subs)
{
    var p16 = s.Project(W16); var p16b = s.Project(W16bar); var p10 = s.Project(W10);
    var pSym = s.Project(sym16); var pAlt = s.Project(alt16);
    long symChar = s.Singlets(pSym), altChar = s.Singlets(pAlt), sesqChar = s.Singlets(p16 * p16b);
    var bil = Inv.Invariants(s.Gens, true);
    var com = Inv.Invariants(s.Gens, false);
    bool invOk = bil.All(b => Inv.CheckInvariant(s.Gens, b, true)) && com.All(b => Inv.CheckInvariant(s.Gens, b, false));
    int symExp = Inv.SymDim(bil, +1), altExp = Inv.SymDim(bil, -1);
    bool agree = invOk && symExp == symChar && altExp == altChar && com.Count == sesqChar && symExp + altExp == bil.Count;
    twoMethods &= agree;
    // generic rank of a symmetric invariant (two random rational points), and the Cartan upper bound
    int genRank = 0;
    for (int t = 0; t < 2 && bil.Count > 0; t++)
    {
        var mm = LA.Zero(16, 16);
        foreach (var b in bil) mm = LA.Add(mm, LA.Scale(LA.Add(b, G4.Transpose(b)), RandQnz()));
        genRank = Math.Max(genRank, LA.Rank(mm));
    }
    long cartanBound = 0;
    foreach (var e in p16.T.Values) cartanBound += Math.Min(e.N, p16.Mult(e.W.Select(q => -q).ToArray()));
    // irreducible content and the bound by irreducible constituents
    var dec = s.Decompose(p16);
    decompBy[s.Name] = dec;
    long dimSum = dec.Sum(x => x.Mult * x.Dim);
    long irrepBound = 0; long goldAvail = 0;
    var gold = new List<Dictionary<string, object>>();
    var pFib = p10 * p16b;                       // left-handed fibre-index part: 10 x 16bar = 16 + 144bar
    foreach (var (lam, mult, dim) in dec)
    {
        long conjIn16 = s.Mult(p16.Neg(), lam);  // multiplicity of the conjugate irrep in the 16
        long conjInFib = s.Mult(pFib.Neg(), lam);
        irrepBound += dim * Math.Min(mult, conjIn16);
        goldAvail += dim * Math.Min(mult, conjIn16);
        gold.Add(new Dictionary<string, object>
        {
            ["vectorSpinorIrrepHighestWeight"] = WStr(lam), ["dimension"] = dim, ["multiplicityInVectorSpinor16"] = mult,
            ["conjugateIrrepMultiplicityInOne16TypeSpinHalfField"] = conjIn16,
            ["conjugateIrrepMultiplicityInFibreIndexField10x16bar"] = conjInFib,
        });
    }
    bool selfConj = p16.SameAs(p16b);
    bool exact = genRank == cartanBound && dimSum == 16;
    rankExact &= exact;
    selfConjIff &= selfConj == (genRank == 16);
    goldMatches &= irrepBound == genRank;
    rankBy[s.Name] = genRank; symBy[s.Name] = symExp; altBy[s.Name] = altExp;
    massRows.Add(new Dictionary<string, object>
    {
        ["subalgebra"] = s.Name, ["reading"] = reading, ["dimension"] = s.DeclaredDim, ["rank"] = rank,
        ["symmetricInvariantsExplicit"] = symExp, ["symmetricInvariantsCharacter"] = symChar,
        ["antisymmetricInvariantsExplicit"] = altExp, ["antisymmetricInvariantsCharacter"] = altChar,
        ["commutantDimensionExplicit"] = com.Count, ["sesquilinearInvariantsCharacter"] = sesqChar,
        ["maximalRankOfSymmetricInvariantMassMatrix"] = genRank, ["cartanUpperBound"] = cartanBound, ["irrepBound"] = irrepBound,
        ["sixteenEquivalentToConjugate"] = selfConj, ["componentsGappable"] = genRank, ["componentsLeftMasslessAndCharged"] = 16 - genRank,
        ["irreducibleContentOf16"] = dec.Select(x => $"{x.Mult} x dim {x.Dim} hw {WStr(x.Lam)}").ToList(),
    });
    goldRows.Add(new Dictionary<string, object> { ["subalgebra"] = s.Name, ["componentsWithGoldstoneOfRightTypeInOne16TypeField"] = goldAvail, ["perIrrep"] = gold });
    // routes for an order-g cancellation, and adjoint-type spin-1/2 content
    var adj = Adj(s, rank);
    long pauli = s.Singlets(p16 * p16 * adj);
    long shift = symChar + altChar;
    long dA = s.Singlets(p16 * p16b * adj);
    long adjIn16 = s.Singlets(p16 * adj);
    long adjInFib = s.Singlets(pFib * adj);
    // spin-1/2 fields of the type of the parameter: left-handed fields in the conjugate of each irrep of the 16
    long paramTypeIn16 = s.Singlets(p16 * p16);        // Hom(16bar, 16)
    long paramTypeInFib = s.Singlets(pFib * p16);      // Hom(16bar, 10 x 16bar)
    pauliBy[s.Name] = pauli; adjBy[s.Name] = adjIn16 + adjInFib; dABy[s.Name] = dA;
    routeRows.Add(new Dictionary<string, object>
    {
        ["subalgebra"] = s.Name,
        ["majoranaTypePauliInvariants_16x16xAdj"] = pauli,
        ["shiftInvariants_16x16"] = shift,
        ["compensatingGaugeFieldVariationInvariants_16barx16xAdj"] = dA,
        ["adjointTypePiecesIn16TypeSpinHalf"] = adjIn16,
        ["adjointTypePiecesInFibreIndexField"] = adjInFib,
        ["parameterTypeSpinHalfIn16TypeField_HomCount"] = paramTypeIn16,
        ["parameterTypeSpinHalfInFibreIndexField_HomCount"] = paramTypeInFib,
    });
    if (s.Name.StartsWith("su(3)+u(1)_Q"))
        colourChargePairs = string.Join("; ", dec.Select(x => $"{x.Mult} x [dim {x.Dim}, (t1,t2,t3,Q) = {WStr(x.Lam)}] with conjugate multiplicity {s.Mult(p16.Neg(), x.Lam)}"));
}
tables["massRankBySubalgebra"] = massRows;
tables["orderGCancellationRoutesBySubalgebra"] = routeRows;
tables["goldstoneAvailabilityBySubalgebra"] = goldRows;

string lab = subs[0].S.Name, res = subs[1].S.Name, lr = subs[2].S.Name, lr2 = subs[3].S.Name, hy = subs[4].S.Name, cq = subs[5].S.Name, v3 = subs[6].S.Name, v5 = subs[7].S.Name;
Check("B3-invariant-counts-agree-by-two-methods", twoMethods,
    "explicit null space of the invariance equations on the 16 vs Weyl-formula singlet counts (symmetric, antisymmetric, sesquilinear) agree for all " + subs.Count + " subalgebras: " +
    string.Join("; ", massRows.Select(r => $"{((string)r["subalgebra"]).Split(' ')[0]}: sym {r["symmetricInvariantsExplicit"]}, antisym {r["antisymmetricInvariantsExplicit"]}, sesq {r["commutantDimensionExplicit"]}")));
Check("B4-maximal-mass-rank-exact-exhibited-matrix-attains-cartan-bound", rankExact,
    "generic rank of the symmetric invariants equals the Cartan upper bound in every row: " +
    string.Join("; ", massRows.Select(r => $"{((string)r["subalgebra"]).Split(' ')[0]}: {r["maximalRankOfSymmetricInvariantMassMatrix"]}")));
Check("B5-no-mass-at-label-residual-and-left-right-levels", rankBy[lab] == 0 && rankBy[res] == 0 && rankBy[lr] == 0 && rankBy[lr2] == 0 && symBy[lab] + altBy[lab] + symBy[res] + altBy[res] == 0,
    $"maximal rank 0 at: label, residual, su(3)+su(2)+su(2)+u(1), su(3)+su(2)+u(1)+u(1)");
Check("B6-hypercharge-type-level-gaps-one-component-colour-and-charge-level-gaps-all", rankBy[hy] == 1 && symBy[hy] == 1 && altBy[hy] == 0 && rankBy[cq] == 16 && symBy[cq] == 6 && altBy[cq] == 4,
    $"hypercharge-type: sym {symBy[hy]}, antisym {altBy[hy]}, rank {rankBy[hy]} (15 components stay massless and charged); colour-and-charge: sym {symBy[cq]}, antisym {altBy[cq]}, rank {rankBy[cq]}");
Check("B7-full-rank-already-at-fibre-vector-stabilisers", rankBy[v3] == 16 && rankBy[v5] == 16,
    $"so(6)+so(3): sym {symBy[v3]}, antisym {altBy[v3]}, rank {rankBy[v3]}; so(5)+so(4): sym {symBy[v5]}, antisym {altBy[v5]}, rank {rankBy[v5]}. Full rank does NOT require breaking to the colour-and-charge subalgebra: a non-null fibre vector (10-type order parameter) suffices.");
Check("B8-16-self-conjugate-exactly-where-rank-is-16", selfConjIff,
    "restricted weight multisets of 16 and 16bar coincide exactly in the rows with maximal rank 16: " + string.Join(", ", massRows.Where(r => (bool)r["sixteenEquivalentToConjugate"]).Select(r => ((string)r["subalgebra"]).Split(' ')[0])));
Check("B9-colour-and-charge-content-is-conjugate-pairs", colourChargePairs.Length > 0 && decompBy[cq].All(x => subs[5].S.Mult(subs[5].S.Project(W16).Neg(), x.Lam) == x.Mult),
    colourChargePairs);
Check("B10-goldstone-fermion-of-right-type-exists-exactly-for-gappable-components", goldMatches,
    "per subalgebra, sum over irreps of dim * min(multiplicity, conjugate multiplicity in one 16-type spin-1/2 field) equals the maximal mass rank: " +
    string.Join("; ", goldRows.Select(r => $"{((string)r["subalgebra"]).Split(' ')[0]}: {r["componentsWithGoldstoneOfRightTypeInOne16TypeField"]}")));
// Run 1 asserted the predicted value 3 for the residual count of the compensating variation and failed: the computed
// value is 4 (su(4) acts on both classes, so its adjoint occurs twice; plus one for each su(2)). The assertion now
// states the computed value; prediction P4 is recorded as refuted in that part. Nothing else depends on it.
Check("B11-order-g-routes-closed-at-label-and-residual-level", pauliBy[lab] == 0 && pauliBy[res] == 0 && symBy[lab] + altBy[lab] == 0 && symBy[res] + altBy[res] == 0 && dABy[lab] == 1 && dABy[res] == 4,
    $"Majorana-type Pauli invariants (16 x 16 x adjoint): label {pauliBy[lab]}, residual {pauliBy[res]}; shift invariants (16 x 16): 0, 0; compensating gauge-field variation (16bar x 16 x adjoint): label {dABy[lab]}, residual {dABy[res]} (predicted 3: refuted; it exists, but its variation of the gauge-field term is proportional to D_mu F^(mu nu), which vanishes for constant F where the obstruction does not: see A6)");
Check("B12-no-adjoint-type-and-no-parameter-type-spin-half-field-at-label-and-residual-level",
    adjBy[lab] == 0 && adjBy[res] == 0
    && (long)routeRows[0]["parameterTypeSpinHalfIn16TypeField_HomCount"] == 0 && (long)routeRows[0]["parameterTypeSpinHalfInFibreIndexField_HomCount"] == 0
    && (long)routeRows[1]["parameterTypeSpinHalfIn16TypeField_HomCount"] == 0 && (long)routeRows[1]["parameterTypeSpinHalfInFibreIndexField_HomCount"] == 0,
    $"copies of the adjoint in the spin-1/2 content {{16, 10 x 16bar}}: label {adjBy[lab]}, residual {adjBy[res]}; left-handed fields in the conjugate of the parameter type: none at either level. At the colour-and-charge level: adjoint-type pieces {adjBy[cq]} (recorded).");

// content controls against phase662
{
    var s0 = subs[0].S; var s1 = subs[1].S;
    var fib0 = s0.Project(W10) * s0.Project(W16bar);
    long has16 = s0.Singlets(fib0 * s0.Project(W16bar));     // Hom(16, 10 x 16bar)
    var dec1 = s1.Decompose(s1.Project(W16));
    var fib1 = s1.Project(W10) * s1.Project(W16bar);
    var mults = dec1.Select(x => s1.Mult(fib1, x.Lam)).ToList();
    var decFib1 = s1.Decompose(fib1);
    bool ok = has16 == 1 && dec1.Count == 2 && dec1.All(x => x.Dim == 8 && x.Mult == 1) && mults.All(m => m == 2) && decFib1.Sum(x => x.Mult * x.Dim) == 160 && decFib1.Count == 6;
    Check("B13-control-content-reproduces-phase662", ok,
        $"10 x 16bar contains the 16 exactly {has16} time(s) under the label algebra; under the residual algebra the 16 is two 8-dimensional classes, each contained {string.Join(",", mults)} times in 10 x 16bar (so 3 spin-1/2 Weyl fields per class with nu); 10 x 16bar has {decFib1.Count} distinct irreducible types, dimensions [{string.Join(",", decFib1.Select(x => $"{x.Mult}x{x.Dim}"))}]");
}

// colour-and-charge level: how many left-handed Weyl fields of each type exist, before and after gapping
{
    var s = subs[5].S;
    var p16 = s.Project(W16); var pFib = s.Project(W10) * s.Project(W16bar);
    var rows = new List<Dictionary<string, object>>();
    foreach (var (lam, mult, dim) in decompBy[cq])
    {
        long in16 = s.Mult(p16, lam), inFib = s.Mult(pFib, lam);
        rows.Add(new Dictionary<string, object>
        {
            ["irrepHighestWeight_t1_t2_t3_Q"] = WStr(lam), ["dimension"] = dim,
            ["leftHandedWeylFieldsBefore_nu"] = in16, ["leftHandedWeylFieldsBefore_fibreIndexField"] = inFib,
            ["totalBefore"] = in16 + inFib, ["eatenByVectorSpinor"] = mult, ["totalAfter"] = in16 + inFib - mult,
        });
    }
    tables["colourAndChargeLevelSpinHalfMultiplicities"] = rows;
}

// =====================================================================================================
// C. Counting for option A
// =====================================================================================================
BigInteger Binom(int n, int k) { BigInteger r = 1; for (int i = 1; i <= k; i++) r = r * (n - k + i) / i; return r; }
int nParam = 16;                                  // complex Weyl parameters = number of generators N in the usual counting
int realComponents = nParam * 2 * 2;              // 2 complex components each
var countRows = new List<Dictionary<string, object>>();
bool countOk = true;
foreach (int N in new[] { 1, 2, 4, 8, 16 })
{
    // helicity span N/2; minimal top helicity of a multiplet closed under conjugation: smallest half-integer >= N/4
    int twiceMinTop = (N + 1) / 2;               // 2 * (N/4) rounded up to an integer number of half-units
    var span2 = N;                                // twice the span N/2
    countRows.Add(new Dictionary<string, object>
    {
        ["generators"] = N, ["helicitySpan"] = new Q(N, 2).ToString(), ["minimalMaximalHelicity"] = new Q(twiceMinTop, 2).ToString(),
        ["allowedWithMaximalHelicityTwo"] = twiceMinTop <= 4,
    });
    countOk &= (twiceMinTop <= 4) == (N <= 8) && span2 == N;
}
var n8 = Enumerable.Range(0, 9).Select(k => (Hel: new Q(4 - k, 2), Mult: Binom(8, k))).ToList();
var n16 = Enumerable.Range(0, 17).Select(k => (Hel: new Q(8 - k, 2), Mult: Binom(16, k))).ToList();
tables["optionACounting"] = new Dictionary<string, object>
{
    ["parameterComplexWeylSpinors"] = nParam, ["parameterRealComponents"] = realComponents, ["generatorsInUsualCounting"] = nParam,
    ["byNumberOfGenerators"] = countRows,
    ["selfConjugateMultipletEightGenerators"] = n8.Select(x => $"helicity {x.Hel}: {x.Mult}").ToList(),
    ["selfConjugateMultipletSixteenGenerators"] = n16.Select(x => $"helicity {x.Hel}: {x.Mult}").ToList(),
    ["masslessHelicityThreeHalvesFieldsOurs"] = 16, ["maximumWithHelicityAtMostTwo"] = 8,
    ["status"] = "arithmetic computed; the multiplet-structure theorem (each generator lowers helicity by 1/2; span N/2) is RECALLED, not read in this session",
};
bool c1 = countOk && realComponents == 64 && n16[0].Hel == new Q(4, 1) && n8.Single(x => x.Hel == new Q(3, 2)).Mult == 8 && n16.Sum(x => (long)x.Mult) == 65536;
Check("C1-counting-sixteen-generators-need-helicity-four", c1,
    $"parameter: {nParam} complex Weyl spinors = {realComponents} real components; span N/2 = 8; minimal maximal helicity 4 > 2; N <= 8 is the bound for maximal helicity 2, with exactly 8 helicity-3/2 states there; ours: 16. [theorem recalled; arithmetic computed]");
{
    // one residual class alone (8 complex parameters): the eight-generator multiplet vs our content
    long need1 = (long)n8.Single(x => x.Hel == Q.One).Mult, needHalf = (long)n8.Single(x => x.Hel == new Q(1, 2)).Mult, need0 = (long)n8.Single(x => x.Hel == Q.Zero).Mult;
    int haveVec = 21;                              // compact residual gauge fields
    int haveHalfLabel = 2 * 16 + 144;              // Weyl components, label reading
    bool mismatch = need1 == 28 && needHalf == 56 && need0 == 70 && haveVec != need1 && haveHalfLabel != needHalf;
    tables["truncationToOneResidualClass"] = new Dictionary<string, object>
    {
        ["requiredHelicityOne"] = need1, ["requiredHelicityHalf"] = needHalf, ["requiredHelicityZero"] = need0,
        ["oursHelicityOneCompactResidual"] = haveVec, ["oursSpinHalfWeylComponentsLabelReading"] = haveHalfLabel,
        ["note"] = "the other class of vector-spinor components is present in the field and needs its gauge symmetry too (phase662), so the truncation is not available in any case",
    };
    Check("C2-truncation-to-one-residual-class-does-not-match-the-eight-generator-multiplet", mismatch,
        $"eight generators need 28 helicity-1, 56 helicity-1/2, 70 helicity-0 states; ours: {haveVec} compact gauge fields, {haveHalfLabel} spin-1/2 Weyl components; and the second class of 8 vector-spinor components cannot be dropped");
}

// =====================================================================================================
// D. The full (non-chiral) one-form spinor: vector-spinor in 16 + 16bar
// =====================================================================================================
List<GQ[,]> Doubled(List<GQ[,]> gens) => gens.Select(x =>
{
    var m = LA.Zero(32, 32); var xt = G4.Transpose(x);
    for (int i = 0; i < 16; i++) for (int j = 0; j < 16; j++) { m[i, j] = x[i, j]; m[16 + i, 16 + j] = -xt[i, j]; }
    return m;
}).ToList();
var fullRows = new List<Dictionary<string, object>>(); bool fullOk = true;
foreach (int idx in new[] { 0, 1 })
{
    var s = subs[idx].S;
    var g32 = Doubled(s.Gens);
    var bil = Inv.Invariants(g32, true);
    int symE = Inv.SymDim(bil, +1), altE = Inv.SymDim(bil, -1);
    var w32 = W16.Concat(W16bar).ToList();
    var symW = new List<int[]>(); var altW = new List<int[]>();
    for (int i = 0; i < 32; i++) for (int j = i; j < 32; j++) { var w = w32[i].Zip(w32[j], (a, b) => a + b).ToArray(); symW.Add(w); if (i != j) altW.Add(w); }
    long symC = s.Singlets(s.Project(symW)), altC = s.Singlets(s.Project(altW));
    var mm = LA.Zero(32, 32);
    foreach (var b in bil) mm = LA.Add(mm, LA.Scale(LA.Add(b, G4.Transpose(b)), RandQnz()));
    int rk = bil.Count == 0 ? 0 : LA.Rank(mm);
    fullOk &= symE == symC && altE == altC && rk == 32 && bil.All(b => Inv.CheckInvariant(g32, b, true));
    fullRows.Add(new Dictionary<string, object>
    {
        ["subalgebra"] = s.Name, ["symmetricInvariantsExplicit"] = symE, ["symmetricInvariantsCharacter"] = symC,
        ["antisymmetricInvariantsExplicit"] = altE, ["antisymmetricInvariantsCharacter"] = altC, ["maximalRankOfSymmetricInvariantMassMatrix"] = rk,
    });
}
tables["fullSpinorVectorSpinorIn16Plus16bar"] = fullRows;
Check("D1-vector-like-16-plus-16bar-admits-invariant-full-rank-mass-pairing", fullOk && (int)fullRows[0]["symmetricInvariantsExplicit"] == 1 && (int)fullRows[1]["symmetricInvariantsExplicit"] == 2,
    $"right-handed vector-spinor in 16 + 16bar: symmetric invariants {fullRows[0]["symmetricInvariantsExplicit"]} (label), {fullRows[1]["symmetricInvariantsExplicit"]} (residual), both methods; maximal rank 32 with the internal algebra unbroken (a Dirac-type mass). Also the vector-like control of the task.");

// =====================================================================================================
// Verdict tables and output
// =====================================================================================================
tables["obstruction"] = new Dictionary<string, object>
{
    ["lagrangianWord"] = $"L = k psi-bar_mu gamma^(mu nu rho) D_nu psi_rho, k = {kappa}, D anti-Hermitian",
    ["variation"] = "delta L = (k/2) psi-bar_mu gamma^(mu nu rho) F_(nu rho) eps + conjugate, F_(nu rho) = [D_nu, D_rho] acting on eps",
    ["tensorForm"] = $"(1/2) gamma^(mu nu rho) F_(nu rho) = c Ft^(mu sigma) gamma_sigma gamma5, c = {cEps}, Ft^(mu sigma) = (1/2) eps^(mu sigma nu rho) F_(nu rho), eps^0123 = +1; on a right-handed parameter gamma5 = +1",
    ["rankOnWeylParameter"] = 2,
    ["solutionSpaceRank"] = solRankOn, ["pureGaugeRank"] = gaugeRankOn,
    ["diracControlPauliSolution"] = solD, ["pauliWordsTested"] = pauliNames,
};
tables["massTermLorentzStructure"] = new Dictionary<string, object>
{
    ["lorentzInvariantBilinears"] = lorInv, ["antisymmetricAsMatrices"] = lorAnti, ["requiredInternalSymmetry"] = "symmetric",
};
tables["familyCountsAfterGapping"] = new Dictionary<string, object>
{
    ["spinHalfWeylComponentsEaten"] = 16, ["sixteenEquivalentsEaten"] = 1,
    ["labelReading"] = "2 -> 1", ["residualReading"] = "3 per class -> 2 per class",
    ["caveat"] = "wherever all 16 components can be gapped the 16 is self-conjugate, so the remaining spin-1/2 fields are no longer protected from invariant mass terms either; the counts are counts of fields not removed by this mechanism, not of protected families",
};
tables["literature"] = new List<Dictionary<string, object>>
{
    new() { ["source"] = "Henneaux, Lucena Gomez, Rahman, JHEP 08 (2012) 093, arXiv:1206.1048", ["read"] = "abstract, introduction, the spin-3/2 section and the closing remark of the second-order section (full text extracted)",
            ["statement"] = "massless spin-3/2 in flat space: minimal coupling to a vector field is ruled out; the one-derivative Pauli-type vertex is non-abelian and is obstructed at second order unless a new dynamical field (the helicity-2 field) is added or locality is given up" },
    new() { ["source"] = "Rahman, lectures, PoS Modave VIII (2012) 004, arXiv:1307.3199", ["read"] = "sections 3.1.3, 3.2, 4 (opening), 5 (cutoff formula), 6 (opening) (full text extracted)",
            ["statement"] = "no massless particle of spin >= 3/2 can have minimal coupling to a vector field in flat space; massive charged spin-3/2 with minimal coupling propagates superluminally for arbitrarily small background invariants and loses propagation at a critical field; cures: specific non-minimal terms, or a broken extended local fermionic symmetry with a helicity-2 field where charge and mass are tied; a local description has a cutoff bounded by mass over a power of the charge" },
    new() { ["source"] = "Boulanger, Julia, Traina, arXiv:1802.02966 (2018)", ["read"] = "first half of the full text, through an automated summary with short quotations (not read line by line)",
            ["statement"] = "coupling two or more real massless vector-spinors to vector gauge fields consistently requires the helicity-2 field; charge requires mass-like terms and a negative cosmological term; with three, one massless spin-1/2 field is also required" },
    new() { ["source"] = "Porrati, Rahman, Phys. Rev. D 80 (2009) 025009, arXiv:0906.1432", ["read"] = "abstract only",
            ["statement"] = "a Lagrangian with chosen non-minimal couplings propagates a massive charged spin-3/2 field causally in a CONSTANT external background, without extra fields" },
    new() { ["source"] = "Deser, Pascalutsa, Waldron, Phys. Rev. D 62 (2000) 105031, arXiv:hep-th/0003011", ["read"] = "abstract only (paraphrased by the fetch tool, one sentence quoted)",
            ["statement"] = "none of the non-minimal massive charged spin-3/2 models considered there is free of the acausality of the minimal model" },
    new() { ["source"] = "multiplet-structure theorem for N generators (span N/2, N <= 8 for maximal helicity 2)", ["read"] = "not read in this session", ["statement"] = "RECALLED" },
};
tables["draftText"] = new List<Dictionary<string, object>>
{
    new() { ["section"] = "2.5", ["quote"] = "One of the goals of GU is to ensure that the bundles for spinors and Rarita-Schwinger matter do not vanish in the absence of a metric." },
    new() { ["section"] = "9.3, after eq. 9.17", ["quote"] = "where chi contains three generations of observed Fermions as well as [...] Rarita-Schwinger matter and more" },
    new() { ["section"] = "11.1, eq. 11.1", ["quote"] = "a second piece giving the pure Rarita-Schwinger spin 3/2 representation corresponding to the sum of the highest weights of the factors" },
    new() { ["section"] = "12.5, table 12.9", ["quote"] = "Naive Spin 1/2, 3/2 - 'Dirac-Rarita-Schwinger' - Lepton and Hadron Fields nu, zeta - Order 1" },
    new() { ["section"] = "12.8", ["quote"] = "(paraphrase) the fields nu and zeta are suggested as carriers of a fermionic symmetry acting on the space of connections rather than on space-time" },
    new() { ["section"] = "12.10", ["quote"] = "the so-called third generation of matter is instead part of pure Rarita-Schwinger Spin-3/2 matter on Y" },
    new() { ["section"] = "assessment", ["quote"] = "no passage discusses the consistency of a charged spin-3/2 field once the gauge field is switched on (search terms: Rarita, 3/2, imposter, acausal, Velo, consisten); document comparison only" },
};
tables["verdict"] = new Dictionary<string, object>
{
    ["optionA"] = "impossible within the content: obstruction non-zero; every order-g route needs an invariant or a field type that is absent at the label and residual levels; 16 parameters exceed the bound 8 (recalled theorem); literature read: needs a helicity-2 field in a theory whose content ours does not match",
    ["optionB"] = "representation-theoretically possible only when the unbroken algebra makes the 16 self-conjugate: first on the hypercharge chain at the colour-and-charge level, but already at the stabiliser of a non-null fibre vector (so(6)+so(3) or so(5)+so(4)); at the hypercharge-type level 15 of 16 components remain massless and charged",
    ["familiesEaten"] = "one 16-equivalent of spin-1/2 Weyl fields; label 2 -> 1; residual 3 -> 2 per class",
    ["ourConstruction"] = "conditionally viable only: (1) the internal algebra is broken at least to a subalgebra under which the 16 is self-conjugate, at the scale of the spin-3/2 mass; (2) the mass is of Majorana type with a symmetric order parameter (10-type or 126-type); (3) the massive charged spin-3/2 is treated as an effective description with non-minimal couplings (causality for general backgrounds unresolved) or completed by structure not in our content; (4) the massless phase with unbroken residual algebra does not exist as a consistent interacting theory",
    ["draftFullSpinor"] = "the same obstruction holds for each massless Weyl vector-spinor; but the content 16 + 16bar is vector-like and admits an invariant Dirac-type mass with the algebra unbroken, so option B is open there without symmetry breaking, subject to the same massive-charged-spin-3/2 problems; whether the draft's operator contains that pairing is not determined here",
    ["rigidOutput"] = "in OUR construction the helicity-3/2 multiplet cannot stay massless and charged, and can be gapped only by a symmetric order parameter that makes the 16 self-conjugate, removing exactly 16 spin-1/2 Weyl components (one 16-equivalent)",
};

int passed = checks.Count(c => (bool)c["passed"]);
string terminal = passed == checks.Count
    ? "charged-vector-spinor-consistency-audit-complete-massless-option-excluded-within-content-massive-option-needs-self-conjugate-16-and-eats-one-16-equivalent-construction-conditionally-viable-only"
    : "charged-vector-spinor-consistency-audit-review-required-check-failed";
var predictions = new List<Dictionary<string, object>>
{
    new() { ["id"] = "P1", ["held"] = cFound && !cEps.IsReal && weylRank, ["note"] = $"c = {cEps}" },
    new() { ["id"] = "P2", ["held"] = ctlA0 && ctlSinglet },
    new() { ["id"] = "P3", ["held"] = rkD == rkDaug && weylWordsVanish && rkWaug == 1 },
    new() { ["id"] = "P4", ["held"] = pauliBy[lab] == 0 && pauliBy[res] == 0 && dABy[lab] == 1 && dABy[res] == 3 && adjBy[lab] == 0 && adjBy[res] == 0, ["note"] = $"zeros held; the residual count of the compensating variation is {dABy[res]}, predicted 3" },
    new() { ["id"] = "P5", ["held"] = lorInv == 2 && lorAnti == 2 },
    new() { ["id"] = "P6-chain-rows", ["held"] = rankBy[lab] == 0 && rankBy[res] == 0 && rankBy[lr] == 0 && rankBy[lr2] == 0 && rankBy[hy] == 1 && symBy[hy] == 1 && rankBy[cq] == 16 && symBy[cq] == 6 && altBy[cq] == 4 },
    new() { ["id"] = "P6-extra-rows", ["held"] = rankBy[v3] == 16 && rankBy[v5] == 16 && symBy[v3] == 1 && altBy[v3] == 1 && symBy[v5] == 2 && altBy[v5] == 0, ["note"] = $"so(6)+so(3): {symBy[v3]}/{altBy[v3]}/{rankBy[v3]}; so(5)+so(4): {symBy[v5]}/{altBy[v5]}/{rankBy[v5]}" },
    new() { ["id"] = "P7", ["held"] = selfConjIff },
    new() { ["id"] = "P8", ["held"] = c1 },
    new() { ["id"] = "P9", ["held"] = fullOk && (int)fullRows[0]["symmetricInvariantsExplicit"] == 1 },
    new() { ["id"] = "P10", ["held"] = goldMatches },
    new() { ["id"] = "P11", ["held"] = adjBy[cq] > 0, ["note"] = $"adjoint-type pieces at the colour-and-charge level: {adjBy[cq]}" },
};
tables["predictions"] = predictions;

var full = new Dictionary<string, object>
{
    ["phaseId"] = "phase663-charged-vector-spinor-consistency-audit",
    ["terminalStatus"] = terminal,
    ["scope"] = "OUR single-handedness construction with the added positive structure, abstract-bundle reading. Not the author's theory. No prediction. No comparison with observation.",
    ["checks"] = checks, ["checksPassed"] = passed, ["checksTotal"] = checks.Count,
    ["tables"] = tables,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["elapsedSeconds"] = Math.Round(sw.Elapsed.TotalSeconds, 1),
};
var summary = new Dictionary<string, object>
{
    ["phaseId"] = "phase663-charged-vector-spinor-consistency-audit",
    ["terminalStatus"] = terminal,
    ["scope"] = full["scope"],
    ["checks"] = checks, ["checksPassed"] = passed, ["checksTotal"] = checks.Count,
    ["tables"] = new Dictionary<string, object>
    {
        ["obstruction"] = tables["obstruction"], ["massRankBySubalgebra"] = massRows.Select(r => new Dictionary<string, object>
        {
            ["subalgebra"] = r["subalgebra"], ["symmetricInvariants"] = r["symmetricInvariantsExplicit"], ["antisymmetricInvariants"] = r["antisymmetricInvariantsExplicit"],
            ["maximalRank"] = r["maximalRankOfSymmetricInvariantMassMatrix"], ["sixteenEquivalentToConjugate"] = r["sixteenEquivalentToConjugate"],
        }).ToList(),
        ["orderGCancellationRoutesBySubalgebra"] = routeRows, ["optionACounting"] = tables["optionACounting"],
        ["fullSpinorVectorSpinorIn16Plus16bar"] = fullRows, ["familyCountsAfterGapping"] = tables["familyCountsAfterGapping"],
        ["verdict"] = tables["verdict"], ["predictions"] = predictions,
    },
    ["promotedPhysicalMassClaimCount"] = 0,
};
string outDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "output");
outDir = Path.GetFullPath(outDir);
Directory.CreateDirectory(outDir);
var jo = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "charged_vector_spinor_consistency_audit.json"), JsonSerializer.Serialize(full, jo));
File.WriteAllText(Path.Combine(outDir, "charged_vector_spinor_consistency_audit_summary.json"), JsonSerializer.Serialize(summary, jo));
Console.WriteLine($"terminalStatus: {terminal}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
Console.WriteLine($"elapsed: {sw.Elapsed.TotalSeconds:F1} s");
return 0;
