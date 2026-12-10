using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P662;
using P664;

// Phase664 - mixed-handedness content of OUR construction and the mechanisms that could make it a consequence.
// Exact port (rationals, Gaussian rationals, exact ranks) of two exploratory Python computations (x664, x665).
// Not the author's theory; no prediction; no comparison with observation. Criteria: predictions_before_run.txt.

var sw = Stopwatch.StartNew();
var checks = new List<Dictionary<string, object>>();
var tables = new Dictionary<string, object>();
var disagreements = new List<string>();
var recordNotes = new List<string>();     // discrepancies in the exploration's records that do not change a result
void Check(string id, bool passed, string detail)
{
    checks.Add(new Dictionary<string, object> { ["checkId"] = id, ["passed"] = passed, ["detail"] = detail });
    Console.WriteLine($"[{(passed ? "ok" : "FAIL")}] {id}: {detail}");
}
var po = new ParallelOptions { MaxDegreeOfParallelism = 4 };

ulong seed = 664664664UL;
int RandInt(int lo, int hi)
{
    seed = seed * 6364136223846793005UL + 1442695040888963407UL;
    return lo + (int)((seed >> 33) % (ulong)(hi - lo + 1));
}
Q RQ(int lo, int hi, int den) => new Q(RandInt(lo * den, hi * den), den);
Q RQnz(int lo, int hi, int den) { while (true) { var q = RQ(lo, hi, den); if (!q.IsZero) return q; } }
GQ Gq(Q re) => new GQ(re, Q.Zero);
GQ Gc(Q re, Q im) => new GQ(re, im);
Q Qf(int n, int d = 1) => new Q(n, d);

// =====================================================================================================
// A. Fourteen-dimensional facts (explicit 128 x 128 integer gammas of Cl(7,7))
// =====================================================================================================
const int N = Cl14.N, D = Cl14.D;
var G = Cl14.G; var Gu = Cl14.Gu; var eta = Cl14.Eta; var C14 = Cl14.C; var Id = Cl14.Id;
var ip = Cl14.Ip; var im = Cl14.Im; int sC = Cl14.SC;
var zp = Cl14.Idx(ip); var zm = Cl14.Idx(im);
var pairs = new List<(int, int)>();
for (int a = 0; a < D; a++) for (int b = a + 1; b < D; b++) pairs.Add((a, b));

bool cliff = true;
for (int a = 0; a < D; a++)
    for (int b = 0; b < D; b++)
    {
        var ac = G[a] * G[b] + G[b] * G[a];
        cliff &= a == b ? ac.Same(Sp.Id(N, 2 * eta[a])) : ac.IsZero;
    }
bool chiOk = (Cl14.Chi * Cl14.Chi).Same(Id) && Cl14.Chi.IsDiagonal && ip.Count == 64 && im.Count == 64;
int nSym = G.Count(g => g.Same(g.T())), nAsym = G.Count(g => g.Same(g.T().Scale(-1)));
bool cUniform = Enumerable.Range(0, D).All(a => (C14 * G[a]).Same((G[a].T() * C14).Scale(sC)));
bool cBlocks = C14.Sub(ip, ip).IsZero && C14.Sub(im, im).IsZero;
bool SignedPerm(Sp m) => m.R == m.C && m.Ci.All(r => r.Length == 1) && m.Vi.All(v => v.Length == 1 && System.Math.Abs(v[0]) == 1) && m.T().Ci.All(r => r.Length == 1);
bool cPerm = SignedPerm(C14.Sub(ip, im));
bool cInv = pairs.All(p => { var s = G[p.Item1] * G[p.Item2]; return (s.T() * C14 + C14 * s).IsZero; });
Check("A0-clifford-7-7-chirality-and-charge-conjugation", cliff && chiOk && nSym == 7 && nAsym == 7 && cUniform && cBlocks && cPerm && cInv && sC == -1,
    $"Clifford relations of signature (7,7), integer 128x128: {cliff}; chirality squares to 1, diagonal, dim S+ = {ip.Count}, dim S- = {im.Count}: {chiOk}; symmetric gammas {nSym}, antisymmetric {nAsym}; C Gamma_a = s Gamma_a^T C with uniform s = {sC}: {cUniform}; C pairs S+ with S- only: {cBlocks}, as a signed permutation (invertible): {cPerm}; x^T C y invariant under all 91 generators: {cInv}");

// ---- A1 trace idempotent
var Pn = Cl14.Blk((a, b) => G[a] * Gu[b]);                // 14 * P_trace
var Tr14 = Sp.HStack(Gu);                                 // Gamma-trace, 128 x 1792
var Sh = Sp.VStack(G);                                    // trace embedding eps -> Gamma_a eps, 1792 x 128
bool idem = (Pn * Pn).Same(Pn.Scale(14));
var Pm = Pn.Sub(zm, zm); var Pp = Pn.Sub(zp, zp);
bool pChir = Pn.Sub(zp, zm).IsZero && Pn.Sub(zm, zp).IsZero;
long rkM = Pm.Trace() / 14, rkP = Pp.Trace() / 14;
bool traceDiv = Pm.Trace() % 14 == 0 && Pp.Trace() % 14 == 0;
var gg = Sp.Zero(N, N);
for (int a = 0; a < D; a++) gg += Gu[a] * G[a];
bool gg14 = gg.Same(Sp.Id(N, 14));
bool traceKills = (Tr14.Scale(14) - Tr14 * Pn).IsZero;
var Js = pairs.Select(p => Cl14.TwoJ(p.Item1, p.Item2)).ToArray();
bool equiv = Js.All(j => (j * Pn).Same(Pn * j));
Q WeylDim(Q[] lam)
{
    int n = 7;
    Q num = Q.One, den = Q.One;
    for (int i = 0; i < n; i++)
        for (int j = i + 1; j < n; j++)
            foreach (int sg in new[] { 1, -1 })
            {
                Q ri = n - 1 - i, rj = n - 1 - j;
                num *= (lam[i] + ri) + (Q)sg * (lam[j] + rj);
                den *= ri + (Q)sg * rj;
            }
    return num / den;
}
Q hq = Qf(1, 2);
var wd1 = WeylDim(new[] { Qf(3, 2), hq, hq, hq, hq, hq, hq });
var wd2 = WeylDim(new[] { Qf(3, 2), hq, hq, hq, hq, hq, -hq });
var wd0 = WeylDim(new[] { hq, hq, hq, hq, hq, hq, hq });
Check("A1-trace-idempotent-rank-64-complement-832", idem && pChir && traceDiv && rkM == 64 && rkP == 64 && gg14 && traceKills && equiv && wd1 == (Q)832 && wd2 == (Q)832 && wd0 == (Q)64,
    $"P = (1/14) Gamma_a Gamma^b on Lambda^1 x S: (14P)^2 = 14(14P): {idem}; preserves chirality: {pChir}; rank on Lambda^1 x S- = trace = {rkM}, complement {896 - rkM}; on Lambda^1 x S+: {rkP}, {896 - rkP}; Gamma^a Gamma_a = 14: {gg14}; Gamma-trace of (1-P) psi vanishes: {traceKills}; P commutes with all 91 generators: {equiv}; Weyl dimension of highest weight (3/2,1/2^6): {wd1}, mirror: {wd2}, spinor: {wd0} (so the complement, which contains that highest weight, is the irreducible 832)");

// ---- A2 invariant bilinears
var B1 = Cl14.Blk((a, b) => a == b ? C14.Scale(eta[a]) : null);
var B2 = Tr14.T() * C14 * Tr14;
bool b1Inv = Js.All(j => (j.T() * B1 + B1 * j).IsZero), b2Inv = Js.All(j => (j.T() * B2 + B2 * j).IsZero);
bool selfZero = B1.Sub(zm, zm).IsZero && B1.Sub(zp, zp).IsZero && B2.Sub(zm, zm).IsZero && B2.Sub(zp, zp).IsZero;
bool mixedNonZero = !B1.Sub(zm, zp).IsZero && !B2.Sub(zm, zp).IsZero;
bool adj = (Pn.T() * B1).Same(B1 * Pn);
bool b1Perm = SignedPerm(B1.Sub(zm, zp));
bool b2IsTrace = (B1 * Pn).Same(B2.Scale(sC));
var B1h = B1.Scale(14) - B1 * Pn;                         // 14 * B1 (1-P): the traceless x traceless pairing
var rkB1h = ModRank.Rank(B1h.Sub(zm, zp));
var rkB2 = ModRank.Rank(B2.Sub(zm, zp));
bool crossZero = (Sh.T() * B1h).IsZero && (B1h * Sh).IsZero;   // trace x traceless and traceless x trace vanish for the traceless pairing
// weights: Cartan generators H_j = (1/2) Gamma_{2j} Gamma_{2j+1} are diagonal with entries +-1 (weights +-1/2)
var cart = Enumerable.Range(0, 7).Select(j => G[2 * j] * G[2 * j + 1]).ToArray();
bool cartDiag = cart.All(h => h.IsDiagonal);
int[] WeightOf(int i) => cart.Select(h => (int)h.Get(i, i)).ToArray();     // doubled weights
bool parityP = ip.All(i => WeightOf(i).Aggregate(1, (x, y) => x * y) == 1), parityM = im.All(i => WeightOf(i).Aggregate(1, (x, y) => x * y) == -1);
var wLm = new HashSet<string>();
foreach (int i in im)
    for (int j = 0; j < 7; j++)
        foreach (int sg in new[] { 2, -2 })
        {
            var w = WeightOf(i); w[j] += sg;
            wLm.Add(string.Join(",", w));
        }
bool zeroWeightPair = wLm.Any(w => wLm.Contains(string.Join(",", w.Split(',').Select(x => -int.Parse(x)))));
// Casimir separates the two pieces
var cas = Sp.Zero(D * N, D * N);
for (int t = 0; t < pairs.Count; t++) cas = Sp.Lin(cas, 1, Js[t] * Js[t], eta[pairs[t].Item1] * eta[pairs[t].Item2]);
var Cm = cas.Sub(zm, zm);
var PmC = Sp.Id(896, 14) - Pm;
long cTr = (Cm * Pm).Trace() / Pm.Trace(), cTl = (Cm * PmC).Trace() / PmC.Trace();
bool casScalar = Cm.Scale(14).Same(Sp.Lin(Pm, cTr, PmC, cTl));
bool a2 = b1Inv && b2Inv && selfZero && mixedNonZero && adj && b1Perm && b2IsTrace && rkB1h.Exact && rkB1h.Rank == 832 && rkB2.Exact && rkB2.Rank == 64 && crossZero && cartDiag && parityP && parityM && !zeroWeightPair && casScalar && cTr != cTl;
Check("A2-invariant-bilinears-on-one-form-spinors", a2,
    $"B1 = eta x C and B2 = trace-trace invariant under all 91 generators: {b1Inv}, {b2Inv}; both vanish on equal handedness and are non-zero on (Lambda^1 x S-) x (Lambda^1 x S+): {selfZero}, {mixedNonZero}; P^T B1 = B1 P: {adj}; B1 is a signed permutation (invertible): {b1Perm}; B1 P = s B2 (B2 lives on trace x trace): {b2IsTrace}. " +
    $"Count on (Lambda^1 x S-) x (Lambda^1 x S+): exactly 2 = span{{B1(1-P), B1 P}} [Schur: Lambda^1 x S- = S+ + 832 with two inequivalent irreducibles (dimensions 64, 832; Casimir values {cTr}, {cTl} in the 4J^2 normalisation, scalar on each piece: {casScalar}), and the two explicit non-degenerate pairings identify the duals]. " +
    $"traceless x traceless: 1, rank {rkB1h.Rank} = rank(1-P) since B1 is invertible and commutes with P [cross-check {rkB1h.Note}]; trace x traceless: 0 (B1(1-P) annihilates the trace embedding on both sides: {crossZero}); trace x trace: 1, rank {rkB2.Rank} [{rkB2.Note}]. " +
    $"Self-pairings of Lambda^1 x S-: 0 [weights: Cartan generators diagonal {cartDiag}, weight parity of S+ / S- = +1 / -1: {parityP}, {parityM}; a pair of opposite weights in Lambda^1 x S-: {zeroWeightPair}]");

// ---- A3 nu pairs with the trace of zeta+
var CT = C14 * Tr14;                                       // nu^T C Gamma.zeta, 128 x 1792
bool ntNonZero = !CT.Sub(ip, zp).IsZero, ntOtherZero = CT.Sub(ip, zm).IsZero;
bool ntInv = Enumerable.Range(0, pairs.Count).All(t => { var s = G[pairs[t].Item1] * G[pairs[t].Item2]; return (s.T() * CT + CT * Js[t]).IsZero; });
var rkNt = ModRank.Rank(CT.Sub(ip, zp).T());
Check("A3-nu-pairs-with-the-trace-of-zeta-plus", ntNonZero && ntOtherZero && ntInv && rkNt.Rank == 64,
    $"nu^T C Gamma.zeta is invariant under all 91 generators: {ntInv}; non-zero on nu (S+) x zeta+ (Lambda^1 x S+): {ntNonZero}, rank {rkNt.Rank} (pairs all of nu with the trace of zeta+); identically zero on nu (S+) x zeta-: {ntOtherZero}. So nu and tau stay unpaired only because the trace of zeta+ is removed by hand.");

// ---- A4 net indices by weights (complexified so(4) + so(10) inside so(14)); exact multisets
long Pack(IEnumerable<int> w) { long k = 0; foreach (int x in w) k = (k << 4) | (uint)(x + 8); return k; }
Dictionary<long, int> Spin(int n, int sign)
{
    var d = new Dictionary<long, int>();
    for (int m = 0; m < (1 << n); m++)
    {
        int minus = BitOperations.PopCount((uint)m);
        if ((minus % 2 == 0) != (sign > 0)) continue;
        d[Pack(Enumerable.Range(0, n).Select(i => ((m >> i) & 1) == 1 ? -1 : 1))] = 1;
    }
    return d;
}
Dictionary<long, int> Vec(int n)
{
    var d = new Dictionary<long, int>();
    for (int j = 0; j < n; j++) foreach (int sg in new[] { 2, -2 }) d[Pack(Enumerable.Range(0, n).Select(i => i == j ? sg : 0))] = 1;
    return d;
}
int[] Unpack(long k, int n) { var w = new int[n]; for (int i = n - 1; i >= 0; i--) { w[i] = (int)(k & 15) - 8; k >>= 4; } return w; }
Dictionary<long, int> Tens(Dictionary<long, int> x, Dictionary<long, int> y, int n)
{
    var d = new Dictionary<long, int>();
    foreach (var (ka, ma) in x)
        foreach (var (kb, mb) in y)
        {
            var wa = Unpack(ka, n); var wb = Unpack(kb, n);
            long k = Pack(wa.Zip(wb, (p, q) => p + q));
            d[k] = d.GetValueOrDefault(k) + ma * mb;
        }
    return d;
}
Dictionary<long, int> Minus(Dictionary<long, int> x, Dictionary<long, int> y)
{
    var d = new Dictionary<long, int>(x);
    foreach (var (k, m) in y)
    {
        int v = d.GetValueOrDefault(k) - m;
        if (v < 0) throw new InvalidOperationException("negative multiplicity");
        if (v == 0) d.Remove(k); else d[k] = v;
    }
    return d;
}
Dictionary<long, int> Cat(Dictionary<long, int> x, Dictionary<long, int> y)
{
    var d = new Dictionary<long, int>();
    foreach (var (ka, ma) in x) foreach (var (kb, mb) in y) d[(ka << 20) | kb] = ma * mb;
    return d;
}
var wL = Spin(2, 1); var wR = Spin(2, -1); var wV4 = Vec(2);
var wRSR = Minus(Tens(wV4, wR, 2), wL); var wRSL = Minus(Tens(wV4, wL, 2), wR);
var w16 = Spin(5, 1); var w16p = Spin(5, -1); var wV10 = Vec(5);
var w144 = Minus(Tens(wV10, w16, 5), w16p); var w144p = Minus(Tens(wV10, w16p, 5), w16);
var baseIr = new (string, Dictionary<long, int>)[] { ("L", wL), ("R", wR), ("RS_R", wRSR), ("RS_L", wRSL) };
var intIr = new (string, Dictionary<long, int>)[] { ("16", w16), ("16'", w16p), ("144", w144), ("144'", w144p) };
var prods = (from bI in baseIr from iI in intIr select (Name: $"({bI.Item1};{iI.Item1})", W: Cat(bI.Item2, iI.Item2))).ToList();
Dictionary<string, int> Decompose(Dictionary<long, int> src)
{
    var c = new Dictionary<long, int>(src);
    var outp = new Dictionary<string, int>();
    while (c.Count > 0)
    {
        long top = c.Keys.Max();
        var found = prods.Where(p => p.W.Keys.Max() == top).ToList();
        if (found.Count != 1) throw new InvalidOperationException("highest weight not matched uniquely");
        int mult = c[top];
        outp[found[0].Name] = outp.GetValueOrDefault(found[0].Name) + mult;
        foreach (var (k, m) in found[0].W)
        {
            int v = c.GetValueOrDefault(k) - m * mult;
            if (v < 0) throw new InvalidOperationException("negative multiplicity");
            if (v == 0) c.Remove(k); else c[k] = v;
        }
    }
    return outp;
}
var wSp = Spin(7, 1); var wSm = Spin(7, -1); var wV14 = Vec(7);
var dSp = Decompose(wSp); var dSm = Decompose(wSm);
var w832 = Minus(Tens(wV14, wSm, 7), wSp); var w832p = Minus(Tens(wV14, wSp, 7), wSm);
var d832 = Decompose(w832); var d832p = Decompose(w832p);
Dictionary<string, int> SumD(params Dictionary<string, int>[] ds) { var r = new Dictionary<string, int>(); foreach (var d in ds) foreach (var (k, v) in d) r[k] = r.GetValueOrDefault(k) + v; return r; }
(int Half16, int ThreeHalf16, int Half144) Index(Dictionary<string, int> d) => (d.GetValueOrDefault("(L;16)") - d.GetValueOrDefault("(L;16')"), d.GetValueOrDefault("(RS_L;16)") - d.GetValueOrDefault("(RS_L;16')"), d.GetValueOrDefault("(L;144)") - d.GetValueOrDefault("(L;144')"));
string ShowD(Dictionary<string, int> d) => string.Join(" + ", d.OrderBy(kv => kv.Key, StringComparer.Ordinal).Select(kv => $"{kv.Value}{kv.Key}"));
var content4 = SumD(dSp, dSp, d832, d832p);                // nu (S+), tau (S+), 832, 832'
var idx4 = Index(content4);
var idxNoShift = Index(SumD(dSp, dSp, dSm, d832, d832p)); // nu, tau, tau', 832, 832'
var idxShiftMinus = Index(SumD(dSp, dSm, d832, d832p));   // nu, tau', 832, 832'
var idxBoth = Index(SumD(dSp, d832, d832p));
var idxSingle = Index(SumD(dSp, Decompose(Tens(wV14, wSm, 7))));
int dim832 = w832.Values.Sum();
Check("A4-net-indices-of-the-mixed-handedness-content", dim832 == 832 && idx4 == (2, 0, 0) && Index(d832) == (1, -1, -1) && Index(d832p) == (-1, 1, 1),
    $"S+ = {ShowD(dSp)}; S- = {ShowD(dSm)}; 832 = {ShowD(d832)}; 832' = {ShowD(d832p)}; content {{nu+, tau, 832, 832'}} = {ShowD(content4)}; signed indices (L-type, Y minus Y'): spin-1/2 16: {idx4.Half16}, spin-3/2 16: {idx4.ThreeHalf16}, 144: {idx4.Half144}; unsigned L-type 16-like pieces: (L;16) = {content4["(L;16)"]}, (L;16') = {content4["(L;16')"]}; 832 alone {Index(d832)}, 832' alone {Index(d832p)}; for comparison all-single-handed nu + Lambda^1 x S-: {idxSingle}");
tables["fourteenDimensionalDecomposition"] = new Dictionary<string, object>
{
    ["sPlus"] = ShowD(dSp), ["sMinus"] = ShowD(dSm), ["rep832"] = ShowD(d832), ["rep832Mirror"] = ShowD(d832p), ["mixedHandednessContent"] = ShowD(content4),
    ["netIndexSpinHalf16"] = idx4.Half16, ["netIndexSpinThreeHalf16"] = idx4.ThreeHalf16, ["netIndex144"] = idx4.Half144,
    ["spinHalf16IndexByTraceShift"] = new Dictionary<string, int> { ["noShift"] = idxNoShift.Half16, ["shiftOnZetaPlus"] = idx4.Half16, ["shiftOnZetaMinus"] = idxShiftMinus.Half16, ["shiftOnBoth"] = idxBoth.Half16 },
};

// ---- A5 base/internal map of the invariant pairing
int[] baseIdx = { 0, 1, 3, 5 };
var intIdx = Enumerable.Range(0, D).Where(a => !baseIdx.Contains(a)).ToArray();
bool baseSig = eta[0] == 1 && eta[1] == -1 && eta[3] == -1 && eta[5] == -1 && intIdx.Count(a => eta[a] == 1) == 6 && intIdx.Count(a => eta[a] == -1) == 4;
Sp TrOn(int[] idx) => Sp.Block(1, D, N, N, (_, b) => idx.Contains(b) ? Gu[b] : null);
Sp EmbOn(int[] idx) => Sp.Block(D, 1, N, N, (a, _) => idx.Contains(a) ? G[a] : null);
Sp IdOn(int[] idx, long s) => Cl14.Blk((a, b) => a == b && idx.Contains(a) ? Sp.Id(N, s) : null);
var Tb = TrOn(baseIdx); var Ti = TrOn(intIdx);
var Hb = IdOn(baseIdx, 4) - EmbOn(baseIdx) * Tb;           // 4 * (base hat part)
var Hi = IdOn(intIdx, 10) - EmbOn(intIdx) * Ti;            // 10 * (internal hat part)
var hatPart = (Hb.T() * B1 * Hb).Scale(25) + (Hi.T() * B1 * Hi).Scale(4);
var trPart = (Tb.T() * C14 * Tb).Scale(100) + (Ti.T() * C14 * Ti).Scale(40);
bool mapPlus = B1.Scale(400).Same(hatPart + trPart), mapMinus = B1.Scale(400).Same(hatPart - trPart);
bool emb410 = (Tb * Sh).Same(Sp.Id(N, 4)) && (Ti * Sh).Same(Sp.Id(N, 10));
var Zt = Sp.Id(D * N, 14) - Pn;                            // 14 * (1-P)
bool trlessPair = (Sh.T() * B1 * Zt).IsZero, lamChi = ((Tb + Ti) * Zt).IsZero;
var mixPart = (Sp.Lin(Tb.Scale(100), 1, Ti.Scale(40), -1)).T() * C14 * Tb;
bool massMap = (B1.Scale(400) * Zt).Same((hatPart - mixPart) * Zt);
Check("A5-base-internal-map-of-the-invariant-pairing", baseSig && mapMinus && !mapPlus && emb410 && trlessPair && lamChi && massMap,
    $"base directions (0,1,3,5) of signature (+,-,-,-), internal 6 plus 4 minus: {baseSig}; exact matrix identity B1 = hat.hat' + rho.rho' - (lam C lam'/4 + chi C chi'/10): {mapMinus} (with the opposite sign: {mapPlus}); trace embedding Gamma_a eps has base trace 4 eps and internal trace 10 eps: {emb410}; B1(Gamma_a eps, traceless zeta+) = 0: {trlessPair}; on traceless zeta+ lambda' + chi' = 0: {lamChi}; B1(zeta-, traceless zeta+) = hat.hat' + rho.rho' - (lam/4 - chi/10)^T C lam': {massMap}. So lambda' pairs with the 832-type combination; tau = lam + chi and nu have no mass term.");

// ---- A6 reduction of the 14D words on the internal-trace ansatz zeta_i = Gamma_i X / 10 (uniform bar rule bar(Gamma_a e) = bar(e) Gamma_a)
Sp Gam3u(int a, int b, int c) => (a == b || b == c || a == c) ? Sp.Zero(N, N) : Gu[a] * Gu[b] * Gu[c];
bool redChiChi = true, redCross = true, redCross2 = true, redW1 = true;
foreach (int b in baseIdx)
{
    var s1 = Sp.Zero(N, N); var s4 = Sp.Zero(N, N);
    foreach (int i in intIdx)
    {
        foreach (int j in intIdx) s1 += G[i] * Gam3u(i, b, j) * G[j];
        s4 += G[i] * Gu[b] * Gu[i];
    }
    redChiChi &= s1.Same(Gu[b].Scale(90));
    redW1 &= s4.Same(Gu[b].Scale(-10));
    foreach (int m in baseIdx)
    {
        var s2 = Sp.Zero(N, N); var s3 = Sp.Zero(N, N);
        foreach (int j in intIdx) { s2 += Gam3u(m, b, j) * G[j]; s3 += G[j] * Gam3u(j, b, m); }
        redCross &= s2.Scale(2).Same((Gu[m] * Gu[b] - Gu[b] * Gu[m]).Scale(10));
        redCross2 &= s3.Scale(2).Same((Gu[b] * Gu[m] - Gu[m] * Gu[b]).Scale(10));
    }
}
Check("A6-reduction-coefficients-of-the-14d-words-on-the-internal-trace-ansatz", redChiChi && redCross && redCross2 && redW1,
    $"for every base direction b, exact 128x128 identities: (1/100) Gamma_i Gamma^(i b j) Gamma_j = (9/10) Gamma^b: {redChiChi}; (1/10) Gamma^(m b j) Gamma_j = Gamma^(m b): {redCross}; (1/10) Gamma_i Gamma^(i b m) = Gamma^(b m): {redCross2}; (1/100) Gamma_i Gamma^b Gamma^i = -(1/10) Gamma^b: {redW1}. These are the coefficients 9/10, 1 and -1/10 used in the four-dimensional reduction of the gauge-type word and of the full contraction; the uniform bar rule itself is an inherited assumption, not checked here.");

// ---- C1 (14D part): mass words and kinetic words under the trace shift
var Shp = Sh.Sub(zp, im); var Shm = Sh.Sub(zm, ip);       // shift embeddings into zeta+ (eta in S-) and zeta- (eta in S+)
var massWords = new (string, Sp)[] { ("B1 full contraction", B1), ("B2 trace-trace (tau-tau')", B2), ("B1(1-P) 832-832' pairing", B1h) };
var massRows = new List<Dictionary<string, object>>();
foreach (var (nm, bm) in massWords)
{
    var x = bm.Sub(zm, zp);
    massRows.Add(new Dictionary<string, object> { ["word"] = nm, ["nonZero"] = !x.IsZero, ["invariantUnderShiftOfZetaPlus"] = (x * Shp).IsZero, ["invariantUnderShiftOfZetaMinus"] = (Shm.T() * x).IsZero });
}
var ntW = CT.Sub(ip, zp);
bool ntShiftInv = (ntW * Shp).IsZero;
massRows.Add(new Dictionary<string, object> { ["word"] = "nu-tau' word nu^T C Gamma.zeta+", ["nonZero"] = !ntW.IsZero, ["invariantUnderShiftOfZetaPlus"] = ntShiftInv, ["invariantUnderShiftOfZetaMinus"] = true });
bool massCount = !(bool)massRows[0]["invariantUnderShiftOfZetaPlus"] && !(bool)massRows[1]["invariantUnderShiftOfZetaPlus"] && (bool)massRows[2]["invariantUnderShiftOfZetaPlus"] && (bool)massRows[2]["invariantUnderShiftOfZetaMinus"] && !ntShiftInv && !ntW.IsZero;
Check("C1a-trace-shift-invariant-mass-words-three-to-one", massCount,
    $"mass words on the content with full zeta+: 3 independent invariants (832-832' pairing, tau-tau' = B2, nu-tau'; A2 and A3 give 2 + 1, and nu-nu, nu-zeta- vanish by handedness). Under delta zeta+_a = Gamma_a eta: 832-832' invariant: {massRows[2]["invariantUnderShiftOfZetaPlus"]}; tau-tau' invariant: {massRows[1]["invariantUnderShiftOfZetaPlus"]}; nu-tau' invariant: {ntShiftInv}; full contraction B1 invariant: {massRows[0]["invariantUnderShiftOfZetaPlus"]}. Invariant mass words: 3 -> 1. The pairing is trace-blind on both sides (shift of zeta- also leaves it invariant: {massRows[2]["invariantUnderShiftOfZetaMinus"]}), so a one-handed action is consistent.");
tables["massWordsUnderTraceShift"] = massRows;

long[] pGen = { 2, 1, -1, 3, 1, -2, 1, 1, 2, -1, 1, 3, -2, 1 };
long[] pNull = new long[D]; pNull[0] = 1; pNull[1] = 1;
long[] pBase = new long[D]; pBase[0] = 5; pBase[3] = 3;
long[] Unit(int c) { var p = new long[D]; p[c] = 1; return p; }
Sp[] KinWords(long[] p)
{
    var P = Cl14.PSlash(p);
    var CP = C14 * P;
    long[] pu = Enumerable.Range(0, D).Select(a => eta[a] * p[a]).ToArray();
    var CG = Gu.Select(g => C14 * g).ToArray();
    var CGP = CG.Select(g => g * P).ToArray();
    return new[]
    {
        Cl14.Blk((a, b) => a == b ? CP.Scale(eta[a]) : null),                         // W1 zeta_a C pslash zeta^a
        Cl14.Blk((a, b) => pu[b] == 0 ? null : CG[a].Scale(sC * pu[b])),               // W2 (Gamma.zeta) C p.zeta
        Cl14.Blk((a, b) => pu[a] == 0 ? null : CG[b].Scale(pu[a])),                    // W3 (p.zeta) C Gamma.zeta
        Cl14.Blk((a, b) => (CGP[a] * Gu[b]).Scale(sC)),                                // W4 (Gamma.zeta) C pslash Gamma.zeta
    };
}
Sp GaugeMap(long[] p) => Sp.Block(D, 1, N, N, (a, _) => p[a] == 0 ? null : Sp.Id(N, p[a]));
GQ[,] GramOf(List<Sp[]> vecs)
{
    int n = vecs.Count;
    var g = LA.Zero(n, n);
    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { BigInteger s = 0; for (int t = 0; t < vecs[i].Length; t++) s += Sp.Dot(vecs[i][t], vecs[j][t]); g[i, j] = new Q(s, 1); }
    return g;
}
long[] IntVec(GQ[,] ns, int col)
{
    int n = ns.GetLength(0);
    BigInteger lcm = 1;
    for (int i = 0; i < n; i++) lcm = lcm * ns[i, col].Re.D / BigInteger.GreatestCommonDivisor(lcm, ns[i, col].Re.D);
    return Enumerable.Range(0, n).Select(i => (long)(ns[i, col].Re.N * (lcm / ns[i, col].Re.D))).ToArray();
}
Sp Comb(Sp[] ws, long[] c) { var s = Sp.Zero(ws[0].R, ws[0].C); for (int i = 0; i < ws.Length; i++) s = Sp.Lin(s, 1, ws[i], c[i]); return s; }
var kinRows = new List<Dictionary<string, object>>();
bool kinOk = true;
var wGen = KinWords(pGen);
var ggGen = GaugeMap(pGen);
// words at the 14 unit covectors (the words are linear in p)
var wUnit = Enumerable.Range(0, D).Select(c => KinWords(Unit(c))).ToArray();
foreach (var (lab, z, ch, opp) in new[] { ("zeta+ x zeta+", zp, ip, im), ("zeta- x zeta-", zm, im, ip) })
{
    var s_ = Sh.Sub(z, opp); var g_ = ggGen.Sub(z, ch);
    var xs = wGen.Select(w => w.Sub(z, z)).ToArray();
    int indep = LA.Rank(GramOf(xs.Select(x => new[] { x }).ToList()));
    var nsShift = LA.NullSpace(GramOf(xs.Select(x => new[] { x * s_, s_.T() * x }).ToList()));
    var nsGauge = LA.NullSpace(GramOf(xs.Select(x => new[] { x * g_, g_.T() * x }).ToList()));
    var nsBoth = LA.NullSpace(GramOf(xs.Select(x => new[] { x * s_, s_.T() * x, x * g_, g_.T() * x }).ToList()));
    int nShift = nsShift.GetLength(1), nGauge = nsGauge.GetLength(1), nBoth = nsBoth.GetLength(1);
    long[] vShift = nShift == 1 ? IntVec(nsShift, 0) : Array.Empty<long>(), vGauge = nGauge == 1 ? IntVec(nsGauge, 0) : Array.Empty<long>();
    // all covectors: shift-invariance is linear in p (14 unit covectors); gauge invariance is quadratic (unit covectors and pairs)
    bool shiftAll = nShift == 1, gaugeAll = nGauge == 1;
    if (nShift == 1)
        for (int c = 0; c < D; c++)
        {
            var x = Comb(wUnit[c], vShift).Sub(z, z);
            shiftAll &= (x * s_).IsZero && (s_.T() * x).IsZero;
        }
    if (nGauge == 1)
    {
        var xu = Enumerable.Range(0, D).Select(c => Comb(wUnit[c], vGauge).Sub(z, z)).ToArray();
        var gu = Enumerable.Range(0, D).Select(c => GaugeMap(Unit(c)).Sub(z, ch)).ToArray();
        for (int c = 0; c < D; c++)
            for (int d = c; d < D; d++)
            {
                var right = c == d ? xu[c] * gu[c] : xu[c] * gu[d] + xu[d] * gu[c];
                var left = c == d ? gu[c].T() * xu[c] : gu[c].T() * xu[d] + gu[d].T() * xu[c];
                gaugeAll &= right.IsZero && left.IsZero;
            }
    }
    kinOk &= indep == 4 && nShift == 1 && nGauge == 1 && nBoth == 0 && shiftAll && gaugeAll;
    kinRows.Add(new Dictionary<string, object>
    {
        ["sector"] = lab, ["independentWords"] = indep, ["shiftInvariant"] = nShift, ["shiftInvariantCombination"] = vShift, ["shiftInvariantForAllCovectors"] = shiftAll,
        ["gaugeTypeInvariant"] = nGauge, ["gaugeTypeInvariantCombination"] = vGauge, ["gaugeTypeInvariantForAllCovectors"] = gaugeAll, ["invariantUnderBoth"] = nBoth,
    });
}
bool crossKinZero = wGen.All(w => w.Sub(zp, zm).IsZero);
// nu couplings
Sp[] NuWords(long[] p)
{
    var P = Cl14.PSlash(p);
    return new[] { Sp.Block(1, D, N, N, (_, b) => p[b] == 0 ? null : C14.Scale(eta[b] * p[b])), C14 * P * Tr14 };
}
var nuW = NuWords(pGen);
bool nuPlusZero = nuW.All(v => v.Sub(ip, zp).IsZero), nuMinusNon = nuW.All(v => !v.Sub(ip, zm).IsZero);
var nuX = nuW.Select(v => v.Sub(ip, zm)).ToArray();
int nuIndep = LA.Rank(GramOf(nuX.Select(x => new[] { x }).ToList()));
var nuNsShift = LA.NullSpace(GramOf(nuX.Select(x => new[] { x * Shm }).ToList()));
var nuNsGauge = LA.NullSpace(GramOf(nuX.Select(x => new[] { x * ggGen.Sub(zm, im) }).ToList()));
bool nuKin = !(C14 * Cl14.PSlash(pGen)).Sub(ip, ip).IsZero;
long[] nuShiftComb = nuNsShift.GetLength(1) == 1 ? IntVec(nuNsShift, 0) : Array.Empty<long>(), nuGaugeComb = nuNsGauge.GetLength(1) == 1 ? IntVec(nuNsGauge, 0) : Array.Empty<long>();
Check("C1b-trace-shift-invariant-kinetic-words-four-to-one", kinOk && crossKinZero,
    $"kinetic bilinear words W1..W4 at a generic covector (p^2 = {Cl14.PSq(pGen)}): " + string.Join("; ", kinRows.Select(r => $"{r["sector"]}: independent {r["independentWords"]}, shift-invariant {r["shiftInvariant"]} [{string.Join(",", (long[])r["shiftInvariantCombination"])}] (verified for all covectors by linearity: {r["shiftInvariantForAllCovectors"]}), gauge-type-invariant {r["gaugeTypeInvariant"]} [{string.Join(",", (long[])r["gaugeTypeInvariantCombination"])}] (verified for all covectors, quadratic: {r["gaugeTypeInvariantForAllCovectors"]}), invariant under both {r["invariantUnderBoth"]}")) + $"; kinetic words between zeta+ and zeta- all vanish: {crossKinZero}. Kinetic words 4 -> 1.");
Check("C1c-nu-kinetic-couplings", nuPlusZero && nuMinusNon && nuIndep == 2 && nuShiftComb.Length == 2 && nuGaugeComb.Length == 2 && nuKin,
    $"nu+ kinetic couplings V1 = nu C p.zeta, V2 = nu C pslash Gamma.zeta: with zeta+ both vanish: {nuPlusZero}; with zeta- both non-zero: {nuMinusNon}, independent {nuIndep}; invariant under the shift of zeta-: [{string.Join(",", nuShiftComb)}]; under the gauge-type map: [{string.Join(",", nuGaugeComb)}]; nu C pslash nu non-zero: {nuKin}");
tables["kineticWordsUnderTraceShift"] = kinRows;

// ---- C3 (14D part): symbol of the draft-type operator
Sp Rop(long[] p, long al, long be)
{
    var P = Cl14.PSlash(p);
    long[] pu = Enumerable.Range(0, D).Select(a => eta[a] * p[a]).ToArray();
    var PG = Gu.Select(g => P * g).ToArray();
    return Cl14.Blk((a, c) =>
    {
        var t1 = Sp.Lin(Gu[c].Scale(p[a]), 1, a == c ? P : Sp.Zero(N, N), -1);
        var t2 = G[a] * Sp.Lin(PG[c], 1, Id, -pu[c]);
        return Sp.Lin(t1, al, t2, be);
    });
}
Sp PRow(long[] p) => Sp.Block(1, D, N, N, (_, a) => p[a] == 0 ? null : Sp.Id(N, eta[a] * p[a]));
var x1 = PRow(pGen) * Rop(pGen, 1, 0); var x2 = PRow(pGen) * Rop(pGen, 0, 1);
bool onlyRS = !x1.IsZero && (x1 - x2).IsZero;              // p.R(al,be) = (al+be) X1 with X1 != 0
var rUnit = Enumerable.Range(0, D).Select(c => Rop(Unit(c), 1, -1)).ToArray();
bool complexAll = true, killsGaugeAll = true;
{
    var prU = Enumerable.Range(0, D).Select(c => PRow(Unit(c))).ToArray();
    var gU = Enumerable.Range(0, D).Select(c => GaugeMap(Unit(c))).ToArray();
    for (int c = 0; c < D; c++)
        for (int d = c; d < D; d++)
        {
            complexAll &= (c == d ? prU[c] * rUnit[c] : prU[c] * rUnit[d] + prU[d] * rUnit[c]).IsZero;
            killsGaugeAll &= (c == d ? rUnit[c] * gU[c] : rUnit[c] * gU[d] + rUnit[d] * gU[c]).IsZero;
        }
}
var Rgen = Rop(pGen, 1, -1); var Rnull = Rop(pNull, 1, -1); var RbaseP = Rop(pBase, 1, -1);
bool notTraceBlindMinus = !(Rgen.Sub(zp, zm) * Shm).IsZero, notTraceBlindPlus = !(Rgen.Sub(zm, zp) * Shp).IsZero;
bool imageNotTraceless = !(Pn * Rgen).Sub(zp, zm).IsZero && !(Pn * Rgen).Sub(zm, zp).IsZero;
bool handedness = Rgen.Sub(zm, zm).IsZero && Rgen.Sub(zp, zp).IsZero;   // R maps Lambda^1 x S- to Lambda^1 x S+ and back
Sp Place(int rows, int cols, params (int R0, int C0, Sp M)[] parts)
{
    var rs = Enumerable.Range(0, rows).Select(_ => new Dictionary<int, long>()).ToArray();
    foreach (var (r0, c0, m) in parts)
        for (int i = 0; i < m.R; i++) for (int t = 0; t < m.Ci[i].Length; t++) rs[r0 + i][c0 + m.Ci[i][t]] = m.Vi[i][t];
    return Sp.FromRows(rows, cols, rs);
}
Sp FullSymbol(long[] p, Sp rm)
{
    // (zeta-, nu+) -> ( R zeta- + p_a nu+ , -p.zeta- )
    var pcol = GaugeMap(p).Sub(zp, ip);
    var prow = PRow(p).Sub(im, zm).Scale(-1);
    return Place(960, 960, (0, 0, rm.Sub(zp, zm)), (0, 896, pcol), (896, 0, prow));
}
var rankJobs = new (string Name, Sp M)[]
{
    ("gauge-type block on zeta-, generic covector", Rgen.Sub(zp, zm)),
    ("gauge-type block on zeta-, null covector", Rnull.Sub(zp, zm)),
    ("full symbol on (zeta-, nu+), generic covector", FullSymbol(pGen, Rgen)),
    ("full symbol on (zeta-, nu+), base timelike covector", FullSymbol(pBase, RbaseP)),
    ("full symbol on (zeta-, nu+), null covector", FullSymbol(pNull, Rnull)),
};
var rankRes = new RankResult[rankJobs.Length];
Parallel.For(0, rankJobs.Length, po, i => rankRes[i] = ModRank.Rank(rankJobs[i].M));
int[] rankExpect = { 832, 480, 960, 960, 512 };
bool ranksOk = Enumerable.Range(0, 5).All(i => rankRes[i].Rank == rankExpect[i]);
bool ranksExact = rankRes.All(r => r.Exact);
Check("C3a-draft-type-symbol-complex-property-and-trace-parts", onlyRS && complexAll && killsGaugeAll && notTraceBlindMinus && notTraceBlindPlus && imageNotTraceless && handedness,
    $"two-parameter contraction R(al,be): p.R(al,be) = (al+be) X with X non-zero at a generic covector: {onlyRS}, so only the gauge-map-type contraction (1,-1) has the complex property; for (1,-1), p.R = 0 and R(p eps) = 0 for all covectors (quadratic identities on unit covectors and pairs): {complexAll}, {killsGaugeAll}; it does not annihilate the trace embedding (zeta- side: {notTraceBlindMinus}, zeta+ side: {notTraceBlindPlus}) and its image is not traceless ({imageNotTraceless}): neither trace part is projected out; it exchanges handedness of the one-form spinor ({handedness}), so p_a nu+ can only be added to R zeta-, and nu- to R zeta+.");
Check("C3b-draft-type-symbol-ranks", ranksOk,
    string.Join("; ", Enumerable.Range(0, 5).Select(i => $"{rankJobs[i].Name}: {rankRes[i].Rank} [{rankRes[i].Note}]")) + $". All five certified exactly: {ranksExact}.");
tables["draftTypeSymbolRanks"] = Enumerable.Range(0, 5).Select(i => new Dictionary<string, object> { ["matrix"] = rankJobs[i].Name, ["rank"] = rankRes[i].Rank, ["exact"] = rankRes[i].Exact, ["note"] = rankRes[i].Note, ["explorationValue"] = rankExpect[i] }).ToList();
if (!ranksOk) disagreements.Add("C3 symbol ranks differ from the exploration");

// ---- C5 involutions
string[] pieces = { "nu+", "nu-", "tau", "tau'", "832", "832'" };
int[] gX = { 1, -1, -1, 1, -1, 1 }, gF = { 1, 1, -1, -1, -1, -1 }, gT = { 1, 1, -1, -1, 1, 1 };
var keptSet = new HashSet<string> { "nu+", "tau", "832", "832'" };
var invRows = new List<Dictionary<string, object>>();
int hits = 0;
foreach (int a in new[] { 0, 1 }) foreach (int b in new[] { 0, 1 }) foreach (int c in new[] { 0, 1 }) foreach (int sg in new[] { 1, -1 })
{
    var fix = Enumerable.Range(0, 6).Where(q => sg * (a == 1 ? gX[q] : 1) * (b == 1 ? gF[q] : 1) * (c == 1 ? gT[q] : 1) == 1).Select(q => pieces[q]).ToList();
    if (keptSet.SetEquals(fix)) hits++;
    invRows.Add(new Dictionary<string, object> { ["involution"] = $"{(sg > 0 ? "+" : "-")} X^{a} F^{b} T^{c}", ["fixedSet"] = fix });
}
var rkTauSlot = ModRank.Rank(Shp);
Check("C5-no-signed-product-of-the-three-gradings-fixes-the-kept-content", hits == 0 && invRows.Count == 16 && rkTauSlot.Rank == 64 && (Pn * Sh).Same(Sh.Scale(14)),
    $"16 signed products of chirality X, form parity F and trace grading T on {{nu+, nu-, tau, tau', 832, 832'}}: number whose fixed set is exactly {{nu+, tau, 832, 832'}}: {hits}. The removed set is the S- isotypic part {{nu-, Gamma_a nu-}} (Gamma_a(S-) is the tau' slot: rank {rkTauSlot.Rank}, fixed by P): a rule for the spin-1/2 pieces only.");
tables["involutions"] = invRows;
Console.WriteLine($"-- 14D part done at {sw.Elapsed.TotalSeconds:F1}s");

// =====================================================================================================
// B. Four dimensions (x664)
// =====================================================================================================
int vE = G4.VE, vk = G4.Vk, vmu = Poly.Var("mu"), vaR = Poly.Var("alpha_R"), vaL = Poly.Var("alpha_L"), vb2 = Poly.Var("b2"), vx = Poly.Var("x"), vy = Poly.Var("y"), vc2 = Poly.Var("c2"), vc4 = Poly.Var("c4"), vbL = Poly.Var("bL"), valL = Poly.Var("alL");
Poly E = Poly.X(vE), kk = Poly.X(vk), mu = Poly.X(vmu), aR = Poly.X(vaR), aL = Poly.X(vaL), b2 = Poly.X(vb2), px = Poly.X(vx), py = Poly.X(vy), c2 = Poly.X(vc2), c4 = Poly.X(vc4), bLs = Poly.X(vbL), alLs = Poly.X(valL);
Poly u = E * E - kk * kk;
Poly Pq(int n, int d = 1) => new Q(n, d);
var PR = G4.PR; var PL = G4.PL; var I4 = G4.Id4;
(bool Ok, GQ C) Prop(Poly det, Poly expected)
{
    if (expected.IsZero || det.IsZero) return (false, GQ.Zero);
    var key = expected.MaxKey;
    var c = det.CoeffOf(key) / expected.CoeffOf(key);
    return (!c.IsZero && det.Same(expected.Scale(c)), c);
}
List<int> KeepOf(Sys s) => Enumerable.Range(0, s.N).Where(i => Enumerable.Range(0, s.N).Any(j => !s.K[i, j].IsZero)).ToList();
GQ[,] EvalX(Poly[,] x, Q e, Q k, List<int> keep)
{
    var m = LA.Zero(x.GetLength(0), keep.Count);
    for (int i = 0; i < x.GetLength(0); i++) for (int j = 0; j < keep.Count; j++) m[i, j] = x[i, keep[j]].Subs(vE, e).Subs(vk, k).ConstValue;
    return m;
}
int methodAgree = 0, methodCompared = 0;
var methodLock = new object();
Content An(Sys s, Q k, Q? m2 = null, Q? eM = null)
{
    var c = Health.Analyse(s, k, m2, eM);
    lock (methodLock)
        foreach (var b in c.Blocks)
            if (b.KernelMethodHealthy is bool km) { methodCompared++; if (km == b.Healthy) methodAgree++; }
    return c;
}
string Desc(Content c) => c.ToString() + (c.Healthy ? "" : $" [{c.Modes}]");

// ---- B1 control: standard massive vector-like vector-spinor
bool b1Num = true;
var b1Rows = new List<string>();
foreach (var shift in new[] { Qf(0), Qf(1, 3), Qf(-2, 5) })
{
    var c = An(Models.Baseline(4, shift), 3, 16, 5);
    bool ok = c.Healthy && c.Massive == 8 && c.Massless == 0 && c.Other == 0 && c.Blocks.Count == 4 && c.Blocks.All(b => b.Deg == 2 && b.OnlyExpectedRoots) && c.Blocks.Select(b => b.Dim).SequenceEqual(new[] { 2, 6, 6, 2 });
    b1Num &= ok;
    b1Rows.Add($"redefinition parameter {shift}: {Desc(c)}, block dims {string.Join(",", c.Blocks.Select(b => b.Dim))}, every block has exactly the two roots E = +-5 (k = 3, M = 4)");
}
var sBase = Models.Baseline(mu, 0);
var blBase = sBase.Blocks();
var pb32 = Prop(PM.Det(blBase["3/2"]), u - mu * mu);
var pb12 = Prop(PM.Det(blBase["1/2"]), mu.Pow(4) * (u - mu * mu));
var pbm12 = Prop(PM.Det(blBase["-1/2"]), mu.Pow(4) * (u - mu * mu));
bool onShell = true;
{
    var s = Models.Baseline(4, 0);
    var keep = KeepOf(s);
    foreach (int e0 in new[] { 5, -5 })
    {
        var ns = LA.NullSpace(s.ReducedAt(e0, 3));
        onShell &= ns.GetLength(1) == 4 && LA.IsZero(LA.Mul(EvalX(s.Tr(I4), e0, 3, keep), ns)) && LA.IsZero(LA.Mul(EvalX(s.Div(I4, hat: false), e0, 3, keep), ns));
    }
}
var cFlip = An(Models.Baseline(4, 0, sign: 1), 3, 16, 5);
bool flipBad = !cFlip.Blocks.First(b => b.Hel == "3/2").Healthy;
bool gaugeM0 = true, gaugeM4 = false;
foreach (int sidx in new[] { 0, 1, 2, 3 })
{
    var v = PM.Zero(16, 1);
    for (int m = 0; m < 4; m++) v[4 * m + sidx, 0] = G4.PLow[m];
    gaugeM0 &= PM.IsZero(PM.Mul(Models.Baseline(0, 0).K, v));
    gaugeM4 |= PM.IsZero(PM.Mul(Models.Baseline(4, 0).K, v));
}
var sWeyl = new Sys(1); sWeyl.AddReal(1, sWeyl.Ex(0, PL), G4.PSlash, sWeyl.Ex(0, PL));
var cWeyl = An(sWeyl, 3);
bool weylCal = cWeyl.Healthy && cWeyl.LType == 1 && cWeyl.RType == 0 && cWeyl.Blocks.First(b => b.Hel == "-1/2").MultPlusK == 1;
var sHat = new Sys(0);
foreach (var p in new[] { PR, PL })
{
    sHat.VV(-1, p, p, G4.PSlash);
    sHat.Add(Pq(1, 2), sHat.Tr(p), I4, sHat.Div(p));
    sHat.AddReal(Pq(-3, 8), sHat.Tr(p), G4.PSlash, sHat.Tr(p));
}
sHat.VV(-mu, PL, PR, I4);
sHat.Add(mu * Pq(3, 4), sHat.Tr(PL), I4, sHat.Tr(PR));
bool hatWords = PM.Same(sHat.K, sBase.K);
Check("B1-control-standard-massive-vector-spinor", b1Num && pb32.Ok && pb12.Ok && pbm12.Ok && onShell && flipBad && gaugeM0 && !gaugeM4 && weylCal && hatWords,
    string.Join("; ", b1Rows) + $". Symbolic determinants (M, k symbolic): helicity 3/2 = ({pb32.C}) (u - M^2): {pb32.Ok}; helicity +-1/2 = ({pb12.C}) M^4 (u - M^2): {pb12.Ok}, {pbm12.Ok}, u = E^2 - k^2 (spin-3/2 poles only). On shell (E = +-5): kernel dimension 4, gamma-trace and divergence vanish: {onShell}. Overall sign flipped: helicity 3/2 unhealthy: {flipBad}. M = 0: K (p_mu eps) = 0 identically: {gaugeM0} (at M = 4: {gaugeM4}). Calibration: +phibar pslash phi for an L Weyl field is healthy with its root at E = -k in the helicity +1/2 block: {weylCal}. In hat/trace words the control is (a, b, alpha, mu_hat, mu_trace) = (-1, 1/2, -3/8, -M, 3M/4): {hatWords}.");

// ---- B2 / B3 minimal set without chi
Sys MinSet(Poly b1, Poly a, Poly m) => Models.Build(-1, new[] { b1 }, new[,] { { a } }, -1, 0, 0, m, new Poly[] { 0 }, nextra: 0, traceL: false);
var sMin1 = MinSet(1, aR, mu); var blMin1 = sMin1.Blocks(); int absMin = sMin1.Absent;
var detMin1 = PM.Det(blMin1["1/2"]);
var pMin1 = Prop(detMin1, (E + kk) * (u - mu * mu) * (-(aR * 2 + 3) * u + aR * mu * mu * 8));
var pMin32 = Prop(PM.Det(blMin1["3/2"]), u - mu * mu);
var sMin0 = MinSet(0, aR, mu); var blMin0 = sMin0.Blocks();
var pMin0 = Prop(PM.Det(blMin0["1/2"]), aR * (E + kk) * (u - mu * mu) * (u - mu * mu * 4));
Check("B2-minimal-set-without-chi-determinant-factorisation", pMin1.Ok && pMin0.Ok && pMin32.Ok && blMin1["1/2"].GetLength(0) == 5 && absMin == 2,
    $"fields psi^R (base trace lambda = tau kept, no mass partner), psi^L gamma-traceless, hat-hat mass mu, nu decoupled; helicity-1/2 block dimension {blMin1["1/2"].GetLength(0)} after removing {absMin} absent combinations (one per helicity +-1/2). b_lambda = 1: det = ({pMin1.C}) (E+k)(u-mu^2)(-(2 alpha_R + 3) u + 8 alpha_R mu^2): {pMin1.Ok}; b_lambda = 0: det = ({pMin0.C}) alpha_R (E+k)(u-mu^2)(u-4mu^2): {pMin0.Ok}; helicity 3/2: ({pMin32.C}) (u-mu^2): {pMin32.Ok}. An extra massive pole is absent only on the gauge-type hypersurface alpha_R = -3/2 with b_lambda non-zero (alpha_R = 0, b_lambda = 1 puts the extra root at u = 0).");

// sign of the massless residue on the hypersurface, symbolic in k and mu
string qkStr; bool qkNeg;
{
    var s = MinSet(1, Pq(-3, 2), mu);
    var kb = s.Blocks()["1/2"];
    int n = kb.GetLength(0);
    var det = PM.Det(kb);
    var tradj = Poly.Zero;
    for (int i = 0; i < n; i++)
    {
        var minor = new Poly[n - 1, n - 1];
        for (int r = 0, rr = 0; r < n; r++) { if (r == i) continue; for (int c = 0, cc = 0; c < n; c++) { if (c == i) continue; minor[rr, cc] = kb[r, c]; cc++; } rr++; }
        tradj += PM.Det(minor);
    }
    var q = (det.Deriv(vE) * tradj).Compose(vE, -kk);
    qkStr = q.ToString();
    var terms = q.Terms.ToList();
    // negative for all real k and non-zero mu: every term has a negative real coefficient and even exponents, and a pure power of mu is present
    qkNeg = terms.Count > 0 && terms.All(t => t.Value.IsReal && t.Value.Re.Sign < 0 && Poly.Exp(t.Key, vmu) % 2 == 0 && Poly.Exp(t.Key, vk) % 2 == 0) && terms.Any(t => Poly.Exp(t.Key, vk) == 0 && Poly.Exp(t.Key, vmu) > 0);
}
var minRows = new List<Dictionary<string, object>>();
bool minAllBad = true, minHyperNeg = false;
foreach (var av in new[] { Qf(-3, 2), Qf(-1), Qf(1, 2), Qf(2), Qf(-3), Qf(0) })
{
    var c = An(MinSet(1, av, 4), 3, 16, 5);
    minAllBad &= !c.Healthy;
    if (av == Qf(-3, 2)) minHyperNeg = c.Half.MultMinusK == 1 && c.Half.GramMinusK == (0, 1, 0) && c.Half.OnlyExpectedRoots && c.Massive == 8 && c.Other == 0;
    minRows.Add(new Dictionary<string, object> { ["bLambda"] = 1, ["alphaR"] = av.ToString(), ["healthy"] = c.Healthy, ["massive"] = c.Massive, ["massless"] = c.Massless, ["other"] = c.Other, ["failure"] = c.Modes, ["masslessGramInertia"] = c.Half.GramMinusK.ToString() });
}
{
    var c = An(MinSet(0, 1, 4), 3, 16, 5);
    minAllBad &= !c.Healthy;
    minRows.Add(new Dictionary<string, object> { ["bLambda"] = 0, ["alphaR"] = "1", ["healthy"] = c.Healthy, ["massive"] = c.Massive, ["massless"] = c.Massless, ["other"] = c.Other, ["failure"] = c.Modes, ["masslessGramInertia"] = c.Half.GramMinusK.ToString() });
    var c0 = An(MinSet(0, 0, 4), 3, 16, 5);
    minAllBad &= !c0.Healthy;
    minRows.Add(new Dictionary<string, object> { ["bLambda"] = 0, ["alphaR"] = "0", ["healthy"] = c0.Healthy, ["massive"] = c0.Massive, ["massless"] = c0.Massless, ["other"] = c0.Other, ["failure"] = c0.Modes, ["masslessGramInertia"] = c0.Half.GramMinusK.ToString() });
}
// nu mixed with lambda in the minimal set (sub-case printed but not health-tested in the exploration)
Sys MinNu(Poly al, Poly bnu, Poly m, Poly[,]? aMat = null) => Models.Build(-1, new[] { (Poly)1, bnu }, aMat ?? Models.Diag(al, 1), -1, 0, 0, m, new Poly[] { 0, 0 }, nextra: 1, traceL: false);
var pMinNu = Prop(PM.Det(MinNu(aR, b2, mu).Blocks()["1/2"]), (E + kk).Pow(2) * (u - mu * mu) * (-(aR * b2 * b2 * 3 + aR * 2 + 3) * u + aR * mu * mu * 8));
var pMinHyp = Prop(PM.Det(MinNu(aR, 0, mu, new[,] { { aR, (Poly)1 }, { (Poly)1, (Poly)0 } }).Blocks()["1/2"]), (E + kk).Pow(2) * (u - mu * mu) * (u - mu * mu * 4));
int minNuHealthy = 0, minNuTotal = 0; var minNuModes = new List<string>();
foreach (var bv in new[] { Qf(1, 2), Qf(1), Qf(-2), Qf(3, 2), Qf(-1, 3), Qf(3) })
{
    var al = Qf(-3) / (bv * bv * 3 + 2);
    var c = An(MinNu(al, bv, 4), 3, 16, 5);
    minNuTotal++; if (c.Healthy) minNuHealthy++;
    minNuModes.Add($"b_nu={bv}, alpha={al}: {Desc(c)}, massless Gram inertia {c.Half.GramMinusK}");
}
Check("B3-minimal-set-without-chi-healthy-set-empty", qkNeg && minAllBad && minHyperNeg && pMinNu.Ok && pMinHyp.Ok && minNuHealthy == 0,
    $"on alpha_R = -3/2, b_lambda = 1 the helicity-1/2 determinant is a constant times (E+k)(u-mu^2), and det'(E) tr adj K(E) at the massless root E = -k equals {qkStr} (symbolic in k, mu; all coefficients negative, all exponents even): negative for all real k and non-zero mu: {qkNeg}, i.e. the massless trace mode has NEGATIVE residue; numerically (mu = 4, k = 3) Gram inertia (+,-,0) = (0,1,0) with all other roots at E = +-5: {minHyperNeg}. Sampled members all unhealthy: {minAllBad} ({string.Join("; ", minRows.Select(r => $"b={r["bLambda"]}, alpha_R={r["alphaR"]}: {(string)r["failure"]}"))}). " +
    $"Sub-cases with nu mixed in: nu coupled to the divergence: det = ({pMinNu.C}) (E+k)^2 (u-mu^2)(-(3 alpha b_nu^2 + 2 alpha + 3) u + 8 alpha mu^2): {pMinNu.Ok}; on its hypersurface {minNuHealthy} of {minNuTotal} sampled points healthy [sampled; this sub-case was printed but not health-tested in the exploration] ({string.Join(" | ", minNuModes.Take(2))}); nu without own kinetic term mixed with lambda: det = ({pMinHyp.C}) (E+k)^2 (u-mu^2)(u-4mu^2): {pMinHyp.Ok} (extra pole always). Healthy set with the target content: EMPTY in this normal form [determinant proved; residue sign proved on the main stratum; nu-mixed stratum sampled].");
tables["minimalSetWithoutChi"] = minRows;
if (minNuHealthy > 0) disagreements.Add($"minimal set without chi: {minNuHealthy} healthy sampled points found in the nu-mixed sub-case (exploration states the healthy set is empty)");

// ---- B4 normal form with chi
Poly mxy = px + py.Scale(GQ.I);
Poly m2abs = px * px + py * py;
Sys NF(Poly bRv, Poly bLv, Poly a2, Poly aRp, Poly aLp, Poly b2p, Poly mup, Poly mp) => Models.Build(-1, new[] { bRv, b2p }, Models.Diag(aRp, a2), -1, bLv, aLp, mup, new[] { mp, (Poly)0 }, nextra: 1);
var strata = new (string Name, int BR, int BL, int A2)[] { ("generic", 1, 1, 1), ("b_R=0", 0, 1, 1), ("b_L=0", 1, 0, 1), ("alpha2=-1", 1, 1, -1), ("b_R=0,alpha2=-1", 0, 1, -1), ("b_L=0,alpha2=-1", 1, 0, -1) };
var strataDet = new Poly[strata.Length];
var strata32 = new Poly[strata.Length];
var strataDim = new int[strata.Length];
Parallel.For(0, strata.Length, po, i =>
{
    var s = NF(strata[i].BR, strata[i].BL, strata[i].A2, aR, aL, b2, mu, mxy);
    var bl = s.Blocks();
    strataDim[i] = bl["1/2"].GetLength(0);
    strataDet[i] = PM.Det(bl["1/2"]);
    strata32[i] = PM.Det(bl["3/2"]);
});
Poly Qform(Poly c, Poly d, Poly e) => (E + kk) * (u - mu * mu) * (c * u * u - d * u + e);
var eNF = mu * mu * m2abs * 16;
var expGen = Qform((aL * 2 + 3) * (aR * 2 + 3 + aR * b2 * b2 * 3), aL * aR * mu * mu * 16 + mu * px * 24 + (b2 * b2 * 6 + 4) * m2abs, eNF);
var expBR0 = Qform(aR * (aL * 2 + 3) * (b2 * b2 * 3 + 2), aL * aR * mu * mu * 16 + (b2 * b2 * 6 + 4) * m2abs, eNF);
var expBL0 = Qform(aL * 2 * (aR * 2 + 3 + aR * b2 * b2 * 3), aL * aR * mu * mu * 16 + (b2 * b2 * 6 + 4) * m2abs, eNF);
var expFlip = Qform((aL * 2 + 3) * (aR * b2 * b2 * 3 - aR * 2 - 3), -(aL * aR * mu * mu * 16) + (b2 * b2 * 6 - 4) * m2abs - mu * px * 24, -eNF);
var pGenNF = Prop(strataDet[0], expGen); var pBR0 = Prop(strataDet[1], expBR0); var pBL0 = Prop(strataDet[2], expBL0); var pFlip = Prop(strataDet[3], expFlip);
var pNF32 = Prop(strata32[0], u - mu * mu);
Check("B4-normal-form-with-chi-determinant-factorisation", pGenNF.Ok && pBR0.Ok && pBL0.Ok && pFlip.Ok && pNF32.Ok && strataDim[0] == 7,
    $"normal form Phi = (Phi1 mass-partnered, Phi2 massless candidate), b = (1, b2), A = diag(alpha_R, 1), L: (b_L = 1, alpha_L), masses mu (hat-hat), x + i y (lambda'-bar Phi1); helicity-1/2 block {strataDim[0]}x{strataDim[0]}, 8 symbols. det = ({pGenNF.C}) (E+k)(u-mu^2)(c u^2 - d u + e) with c = (2 alpha_L+3)(2 alpha_R+3+3 alpha_R b2^2), d = 16 alpha_L alpha_R mu^2 + 24 mu x + (4+6 b2^2)(x^2+y^2), e = 16 mu^2 (x^2+y^2): {pGenNF.Ok}. Stratum b_R = 0: c = alpha_R (2 alpha_L+3)(3 b2^2+2), d = 16 alpha_L alpha_R mu^2 + (6 b2^2+4)(x^2+y^2), same e, constant ({pBR0.C}): {pBR0.Ok}. Stratum b_L = 0: c = 2 alpha_L (2 alpha_R+3+3 alpha_R b2^2), same d as b_R = 0, same e, constant ({pBL0.C}): {pBL0.Ok}. Massless kinetic sign flipped (alpha2 = -1): c = (2 alpha_L+3)(3 alpha_R b2^2 - 2 alpha_R - 3), d = -16 alpha_L alpha_R mu^2 + (6 b2^2 - 4)(x^2+y^2) - 24 mu x, e = -16 mu^2 (x^2+y^2), constant ({pFlip.C}): {pFlip.Ok}. Helicity 3/2: ({pNF32.C}) (u-mu^2): {pNF32.Ok}.");
Check("B5-necessity-of-the-codimension-two-locus", pGenNF.Ok && pBR0.Ok && pBL0.Ok,
    "the target content allows, in the helicity-1/2 block, only the roots E = -k and E^2 = k^2 + mu^2 once each; by B4 every further root is a root of c u^2 - d u + e, with e = 16 mu^2 |m|^2 non-zero when the mass terms are present. Hence the target content REQUIRES c = 0 and d = 0: one of the two chiral kinetic sectors on its gauge-type hypersurface (a factor of c) plus one real mass tuning (d = 0). Real codimension 2. [necessity proved from the determinant, in this normal form; completeness of the normal-form strata is inherited from the exploration]");

// ---- B6 health on the locus (sampled)
(Q C, Q D, Q E0) QCoeffs(int si, Q vaRv, Q vaLv, Q vb2v, Q vmuv, Q vxv, Q vyv, Q kv)
{
    var p = strataDet[si].Subs(vaR, vaRv).Subs(vaL, vaLv).Subs(vb2, vb2v).Subs(vmu, vmuv).Subs(vx, vxv).Subs(vy, vyv).Subs(vk, kv);
    var uni = p.ToUni(vE);
    var div = UP.Mul(new[] { kv, Q.One }, new[] { -(kv * kv + vmuv * vmuv), Q.Zero, Q.One });
    var (quo, rem) = UP.DivRem(uni, div);
    if (rem.Length != 0) throw new InvalidOperationException("factor missing");
    Q At(int i) => i < quo.Length ? quo[i] : Q.Zero;
    if (!At(1).IsZero || !At(3).IsZero || quo.Length > 5) throw new InvalidOperationException("Q is not an even degree-four polynomial");
    Q c = At(4), d = -(At(2) + c * kv * kv * 2), e = At(0) - c * kv * kv * kv * kv - d * kv * kv;
    return (c, d, e);
}
Q? SolveAffine(Func<Q, Q> f)
{
    Q f0 = f(0), f1 = f(1), f2 = f(2);
    if (f2 - f1 != f1 - f0) throw new InvalidOperationException("not affine");
    if ((f1 - f0).IsZero) return null;
    return -f0 / (f1 - f0);
}
var locusPts = new List<(int Si, Q AR, Q AL, Q B2, Q Mu, Q X, Q Y)>();
int[] draws = { 14, 12, 12, 8, 8, 8 };
for (int si = 0; si < strata.Length; si++)
    for (int t = 0; t < draws[si]; t++)
    {
        Q b2v = t < 3 ? Qf(0) : RQnz(-2, 2, 2), muv = RQnz(-3, 3, 2), xv = RQnz(-5, 5, 2), yv = t % 2 == 1 ? Qf(0) : RQnz(-2, 2, 2);
        Q k3 = 3;
        // branch 1: alpha_L kills c identically; d = 0 solved for alpha_R
        var aL1 = SolveAffine(v => QCoeffs(si, 1, v, b2v, muv, xv, yv, k3).C);
        if (aL1 is Q al1 && QCoeffs(si, 2, al1, b2v, muv, xv, yv, k3).C.IsZero)
        {
            var aR1 = SolveAffine(v => QCoeffs(si, v, al1, b2v, muv, xv, yv, k3).D);
            if (aR1 is Q ar1) locusPts.Add((si, ar1, al1, b2v, muv, xv, yv));
        }
        // branch 2: alpha_R kills the other factor of c; d = 0 solved for alpha_L
        var aR2 = SolveAffine(v => QCoeffs(si, v, 1, b2v, muv, xv, yv, k3).C);
        if (aR2 is Q ar2 && QCoeffs(si, ar2, 2, b2v, muv, xv, yv, k3).C.IsZero)
        {
            var aL2 = SolveAffine(v => QCoeffs(si, ar2, v, b2v, muv, xv, yv, k3).D);
            if (aL2 is Q al2) locusPts.Add((si, ar2, al2, b2v, muv, xv, yv));
        }
    }
var locusRes = new (bool OnLocus, bool Target, string Desc)[locusPts.Count];
Parallel.For(0, locusPts.Count, po, i =>
{
    var (si, arv, alv, b2v, muv, xv, yv) = locusPts[i];
    var (c, d, e) = QCoeffs(si, arv, alv, b2v, muv, xv, yv, 3);
    var cont = An(NF(strata[si].BR, strata[si].BL, strata[si].A2, arv, alv, b2v, muv, Gc(xv, yv)), 3, muv * muv);
    bool tgt = cont.Healthy && cont.Massive == 8 && cont.Massless == 2 && cont.Other == 0 && cont.Blocks.All(b => b.OnlyExpectedRoots);
    locusRes[i] = (c.IsZero && d.IsZero && !e.IsZero, tgt, $"{strata[si].Name}: alpha_R={arv} alpha_L={alv} b2={b2v} mu={muv} m={xv}+{yv}i: {Desc(cont)}");
});
var locusRows = new List<Dictionary<string, object>>();
bool locusOk = locusRes.All(r => r.OnLocus);
int posTotal = 0, posTarget = 0, negTotal = 0, negTarget = 0;
for (int si = 0; si < strata.Length; si++)
{
    var idxs = Enumerable.Range(0, locusPts.Count).Where(i => locusPts[i].Si == si).ToList();
    int tg = idxs.Count(i => locusRes[i].Target);
    if (strata[si].A2 > 0) { posTotal += idxs.Count; posTarget += tg; } else { negTotal += idxs.Count; negTarget += tg; }
    locusRows.Add(new Dictionary<string, object> { ["stratum"] = strata[si].Name, ["masslessKineticSign"] = strata[si].A2, ["sampledLocusPoints"] = idxs.Count, ["meetingTarget"] = tg, ["examples"] = idxs.Take(3).Select(i => locusRes[i].Desc).ToList() });
}
var cStd = An(NF(1, 1, 1, Pq(-3, 2), Pq(-3, 2), 0, -4, 12), 3, 16, 5);
bool stdTarget = cStd.Healthy && cStd.Massive == 8 && cStd.Massless == 2 && cStd.Other == 0;
Check("B6-health-on-the-codimension-two-locus-sampled", locusOk && posTotal > 40 && posTarget == posTotal && stdTarget,
    $"SAMPLED, not proved: exact rational points with c = d = 0, e non-zero (verified from the proved determinant: {locusOk}), both branches, three strata, k = 3: {posTarget} of {posTotal} healthy with the target content (massive spin-3/2 at mu^2 only, one massless positive L mode; the decoupled nu is left out of the normal form); per stratum: {string.Join(", ", locusRows.Where(r => (int)r["masslessKineticSign"] > 0).Select(r => $"{r["stratum"]} {r["meetingTarget"]}/{r["sampledLocusPoints"]}"))}. Standard point (alpha_R = alpha_L = -3/2, b2 = 0, mu = -4, m = 12): {stdTarget}. Exploration: 53/53.");
if (posTarget != posTotal) disagreements.Add($"locus sample: {posTotal - posTarget} sampled locus points are NOT healthy (exploration: 53/53 healthy)");

// ---- B7 controls: flipped massless sign on its own determinantal locus; generic members
Q Mv = 4;
GQ[,] ColQ(params Q[] v) { var m = LA.Zero(v.Length, 1); for (int i = 0; i < v.Length; i++) m[i, 0] = Gq(v[i]); return m; }
(GQ[,] B, GQ[,] A, GQ[,] M) Solution(Q kap, Q wtau, Q wnu, GQ[,]? shiftvec = null, GQ[,]? gextra = null)
{
    var bNew = ColQ(Qf(1, 2), 0, 0);
    var aNew = LA.Zero(3, 3); aNew[0, 0] = Gq(Qf(-3, 8)); aNew[1, 1] = Gq(wtau); aNew[2, 2] = Gq(wnu);
    var mNew = LA.Zero(1, 3); mNew[0, 0] = Gq(Qf(3, 4) * Mv);
    var w = ColQ(Qf(-3) / kap, 0, 0);
    if (shiftvec != null) w = LA.Add(w, shiftvec);
    var g = LA.HStack(w, ColQ(4, 10, 0), ColQ(0, 0, 1));
    if (gextra != null) g = LA.Mul(g, gextra);
    var gi = Models.Inv(g);
    return (LA.Mul(LA.Dagger(gi), bNew), LA.Mul(LA.Dagger(gi), aNew, gi), LA.Mul(mNew, gi));
}
Poly[] PolyCol(GQ[,] v) => Enumerable.Range(0, v.GetLength(0)).Select(i => (Poly)v[i, 0]).ToArray();
Poly[] PolyRow(GQ[,] v) => Enumerable.Range(0, v.GetLength(1)).Select(i => (Poly)v[0, i]).ToArray();
Sys Raw(GQ[,] b, GQ[,] a, GQ[,] m, Q? aRv = null, Q? aLv = null, Q? bLv = null, Q? alLv = null, Q? mu1 = null) =>
    Models.Build(aRv ?? Qf(-1), PolyCol(b), PM.From(a), aLv ?? Qf(-1), bLv ?? Qf(1, 2), alLv ?? Qf(-3, 8), mu1 ?? -Mv, PolyRow(m));
bool Target4(Content c) => c.Healthy && c.Massive == 8 && c.Massless == 4 && c.Other == 0;
var (m0b, m0a, m0m) = Solution(1, 1, 1);
int genHealthy = 0, genTarget = 0; const int genN = 12;
var genPts = new List<(GQ[,] B, GQ[,] A, Q BL, Q AlL)>();
for (int t = 0; t < genN; t++)
{
    var b = LA.Zero(3, 1);
    for (int i = 0; i < 3; i++) b[i, 0] = Gc(RQnz(-3, 3, 4), RQnz(-3, 3, 4));
    var hm = LA.Zero(3, 3);
    for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) hm[i, j] = i == j ? Gq(RQnz(-3, 3, 4)) : Gc(RQnz(-3, 3, 4), RQnz(-3, 3, 4));
    var a = LA.Scale(LA.Add(hm, LA.Dagger(hm)), Gq(Qf(1, 2)));
    genPts.Add((b, a, RQnz(-3, 3, 4), RQnz(-3, 3, 4)));
}
var genRes = new Content[genN];
Parallel.For(0, genN, po, t => genRes[t] = An(Raw(genPts[t].B, genPts[t].A, m0m, bLv: genPts[t].BL, alLv: genPts[t].AlL), 3, 16, 5));
genHealthy = genRes.Count(c => c.Healthy); genTarget = genRes.Count(Target4);
Check("B7-controls-flipped-massless-sign-and-generic-members", negTotal >= 24 && negTarget == 0 && genHealthy == 0 && genTarget == 0,
    $"SAMPLED: massless kinetic sign flipped (alpha2 = -1), points on the corresponding determinantal locus: {negTarget} of {negTotal} meet the target ({string.Join(", ", locusRows.Where(r => (int)r["masslessKineticSign"] < 0).Select(r => $"{r["stratum"]} {r["meetingTarget"]}/{r["sampledLocusPoints"]}"))}); generic members of the 20-parameter family (random Gaussian-rational kinetic parameters, 14D mass form): healthy {genHealthy} of {genN}, target {genTarget} of {genN}. Exploration: 0/32 and 0/12.");
tables["locusSample"] = locusRows;
if (negTarget != 0 || genHealthy != 0) disagreements.Add("controls: a flipped-sign or generic member came out healthy (exploration: none)");

// ---- B8 constructed solutions and transversal perturbations
bool rawForm = m0b[0, 0] == Gq(Qf(-1, 6)) && m0b[1, 0] == Gq(Qf(1, 15)) && m0b[2, 0].IsZero
    && m0a[0, 0] == Gq(Qf(-1, 24)) && m0a[0, 1] == Gq(Qf(1, 60)) && m0a[1, 1] == Gq(Qf(1, 300)) && m0a[2, 2] == GQ.One && m0a[0, 2].IsZero && m0a[1, 2].IsZero
    && m0m[0, 0] == Gq(-Mv * Qf(1, 4)) && m0m[0, 1] == Gq(Mv * Qf(1, 10)) && m0m[0, 2].IsZero;
var sT1 = Raw(m0b, m0a, m0m);
var cT1 = An(sT1, 3, 16, 5);
bool t1Kernel = true;
{
    var keep = KeepOf(sT1);
    foreach (int e0 in new[] { 3, -3 })
    {
        var ns = LA.NullSpace(sT1.ReducedAt(e0, 3));
        var lam = LA.Mul(EvalX(sT1.Tr(PR), e0, 3, keep), ns); var chi = LA.Mul(EvalX(sT1.Ex(0, PL), e0, 3, keep), ns);
        t1Kernel &= ns.GetLength(1) == 2 && LA.IsZero(LA.Sub(LA.Scale(lam, 10), LA.Scale(chi, 4)));
        for (int m = 0; m < 4; m++) t1Kernel &= LA.IsZero(LA.Mul(EvalX(sT1.Hat(m, PR), e0, 3, keep), ns)) && LA.IsZero(LA.Mul(EvalX(sT1.Psi(m, PL), e0, 3, keep), ns));
    }
}
int famOk = 0, famTot = 0;
var famPts = new List<(GQ[,], GQ[,], GQ[,])>();
while (famPts.Count < 6)
{
    var sh = LA.Add(LA.Scale(ColQ(4, 10, 0), Gq(RQnz(-3, 3, 4))), LA.Scale(ColQ(0, 0, 1), Gq(RQnz(-3, 3, 4))));
    var ge = LA.Id(3);
    ge[1, 1] = Gq(RQnz(-3, 3, 4)); ge[1, 2] = Gq(RQnz(-3, 3, 4)); ge[2, 1] = Gq(RQnz(-3, 3, 4)); ge[2, 2] = Gq(RQnz(-3, 3, 4));
    if ((ge[1, 1] * ge[2, 2] - ge[1, 2] * ge[2, 1]).IsZero) continue;
    Q wt = RQnz(-3, 3, 4), wn = RQnz(-3, 3, 4);
    famPts.Add(Solution(1, wt.Sign > 0 ? wt : -wt, wn.Sign > 0 ? wn : -wn, sh, ge));
}
var famRes = new Content[famPts.Count];
Parallel.For(0, famPts.Count, po, t => famRes[t] = An(Raw(famPts[t].Item1, famPts[t].Item2, famPts[t].Item3), 3, 16, 5));
famTot = famPts.Count; famOk = famRes.Count(Target4);
bool famMass = famPts.All(f => LA.Equal(f.Item3, m0m));
var kapRows = new List<string>(); bool kapOk = true;
foreach (var kv in new[] { Qf(-1), Qf(7, 3), Qf(2) })
{
    var (b, a, m) = Solution(kv, 1, 2);
    var c = An(Raw(b, a, m), 3, 16, 5);
    kapOk &= Target4(c);
    kapRows.Add($"kap={kv}: m=({m[0, 0]},{m[0, 1]},{m[0, 2]}) target {Target4(c)}");
}
// the exploration's log labels a run "kap=7/3" but prints m = (-2, 4/5, 0): that is kap = 2 (its script truncates 7/3 to the integer 2)
var (_, _, mKap2) = Solution(2, 1, 2);
var (_, _, mKap73) = Solution(Qf(7, 3), 1, 2);
bool kapLabel = mKap2[0, 0] == Gq(-2) && mKap2[0, 1] == Gq(Qf(4, 5)) && mKap73[0, 0] == Gq(Qf(-7, 3)) && mKap73[0, 1] == Gq(Qf(14, 15));
recordNotes.Add($"x664 b3.out labels a run 'kap=7/3' with m = (-2, 4/5, 0). Exact computation here: kap = 7/3 gives m = ({mKap73[0, 0]}, {mKap73[0, 1]}, 0); m = (-2, 4/5, 0) is kap = 2 ({kapLabel}). The exploration script converts kap with an integer truncation, so its 'kap=7/3' run was a kap = 2 run. Both values (and kap = -1) meet the target here; the conclusion is unchanged.");
var shT2 = LA.Add(LA.Scale(ColQ(4, 10, 0), Gq(RQnz(-3, 3, 4))), LA.Scale(ColQ(0, 0, 1), Gq(RQnz(-3, 3, 4))));
var (b0, a0, mm0) = Solution(1, 1, 2, shT2);
var giH = LA.Dagger(Models.Inv(LA.HStack(ColQ(-3, 0, 0), ColQ(4, 10, 0), ColQ(0, 0, 1))));
GQ[,] D3(Q x0, Q x1, Q x2) { var m = LA.Zero(3, 3); m[0, 0] = Gq(x0); m[1, 1] = Gq(x1); m[2, 2] = Gq(x2); return m; }
var mixM = LA.Zero(3, 3); mixM[0, 1] = Gq(Qf(1, 7)); mixM[1, 0] = Gq(Qf(1, 7));
var aN = LA.Mul(Models.Inv(giH), a0, Models.Inv(LA.Dagger(giH)));
var aN2 = (GQ[,])aN.Clone(); aN2[0, 1] += Gq(Qf(1, 7)); aN2[1, 0] += Gq(Qf(1, 7));
{
    var ak = new GQ[,] { { aN2[1, 1], aN2[1, 2] }, { aN2[2, 1], aN2[2, 2] } };
    var v = new GQ[,] { { aN2[0, 1], aN2[0, 2] } };
    aN2[0, 0] = Gq(Qf(-3, 8)) + LA.Mul(v, Models.Inv(ak), LA.Dagger(v))[0, 0];
}
var t2 = new (string Name, Sys S, bool ExpectTarget)[]
{
    ("unperturbed", Raw(b0, a0, mm0), true),
    ("coupling of tau to p.psihat^R added", Raw(LA.Add(b0, LA.Mul(giH, ColQ(0, Qf(1, 3), 0))), a0, mm0), false),
    ("coupling of nu to p.psihat^R added", Raw(LA.Add(b0, LA.Mul(giH, ColQ(0, 0, Qf(1, 3)))), a0, mm0), false),
    ("sigma-sigma kinetic entry off the R hypersurface", Raw(b0, LA.Add(a0, LA.Mul(giH, D3(Qf(1, 5), 0, 0), LA.Dagger(giH))), mm0), false),
    ("L hypersurface off", Raw(b0, a0, mm0, alLv: Qf(-3, 8) + Qf(1, 5)), false),
    ("hat mass rescaled (real mass tuning off)", Raw(b0, a0, mm0, mu1: -Mv * Qf(6, 5)), false),
    ("trace mass phase off (m -> (1 + i/3) m)", Raw(b0, a0, LA.Scale(mm0, Gc(1, Qf(1, 3)))), false),
    ("kinetic sign of tau flipped", Raw(b0, LA.Sub(a0, LA.Scale(LA.Mul(giH, D3(0, 1, 0), LA.Dagger(giH)), Gq(2))), mm0), false),
    ("a_R sign flipped", Raw(b0, a0, mm0, aRv: Qf(1)), false),
    ("tau-sigma kinetic mixing added, sigma-sigma entry not compensated", Raw(b0, LA.Add(a0, LA.Mul(giH, mixM, LA.Dagger(giH))), mm0), false),
    ("tau-sigma mixing added and sigma-sigma entry compensated (Schur complement -3/8)", Raw(b0, LA.Mul(giH, aN2, LA.Dagger(giH)), mm0), true),
};
var t2Res = new Content[t2.Length];
Parallel.For(0, t2.Length, po, i => t2Res[i] = An(t2[i].S, 3, 16, 5));
var t2Rows = Enumerable.Range(0, t2.Length).Select(i => new Dictionary<string, object> { ["perturbation"] = t2[i].Name, ["healthy"] = t2Res[i].Healthy, ["massive"] = t2Res[i].Massive, ["massless"] = t2Res[i].Massless, ["other"] = t2Res[i].Other, ["target"] = Target4(t2Res[i]), ["explorationTarget"] = t2[i].ExpectTarget, ["failure"] = t2Res[i].Modes }).ToList();
bool t2Ok = Enumerable.Range(0, t2.Length).All(i => Target4(t2Res[i]) == t2[i].ExpectTarget);
Check("B8-constructed-solutions-and-transversal-perturbations", rawForm && Target4(cT1) && cT1.Dim == 20 && t1Kernel && famOk == famTot && famMass && kapOk && t2Ok,
    $"decoupled solution in raw variables (lambda, chi, nu): b_R = (-1/6, 1/15, 0), A_R = [[-1/24, 1/60, 0],[1/60, 1/300, 0],[0,0,1]], m = (-1, 2/5, 0) = -M (1/4, -1/10, 0): {rawForm}; content {Desc(cT1)}: target {Target4(cT1)}; massless kernel (dimension 2 at each of E = +-3) is exactly the tau direction (lambda : chi = 4 : 10) and nu, with psihat^R = 0 and psi^L = 0: {t1Kernel}; random members (shifted complement, GL2 on the massless pair, 14D mass form kept: {famMass}): {famOk}/{famTot} meet the target; other normalisations of the trace mass: {string.Join(", ", kapRows)} [the exploration's run labelled kap=7/3 was in fact kap=2: {kapLabel}]. Transversal perturbations (target met / expected): {string.Join("; ", t2Rows.Select(r => $"{r["perturbation"]}: {r["target"]}/{r["explorationTarget"]}"))}.");
tables["transversalPerturbations"] = t2Rows;
if (!t2Ok) disagreements.Add("transversal perturbation outcomes differ from the exploration");

// ---- B9 fallback: constrained vector-like sector alone
var cB4a = An(Models.Build(-1, new Poly[] { 1 }, new[,] { { Pq(-3, 2) } }, -1, 1, Pq(-3, 2), -4, new Poly[] { 12 }, nextra: 0), 3, 16, 5);
var cB4b = An(Models.Build(-1, new Poly[] { 1 }, new[,] { { Pq(-3, 2) } }, -1, 1, Pq(-3, 2), -12, new Poly[] { 36 }, nextra: 0), 5, 144, 13);
var cB4c = An(Models.Build(-1, new Poly[] { 1 }, new[,] { { Pq(7, 6) } }, -1, 1, Pq(-3, 2), 4, new Poly[] { 4 }, nextra: 0), 3, 16, 5);
var cB4d = An(NF(1, 1, 1, Pq(29, 48), Pq(-3, 2), 1, 12, 6), 5, 144, 13);
bool asymKernel; Content cAsym;
{
    var s = NF(1, 1, 1, Pq(29, 48), Pq(-3, 2), 1, 4, 2);
    cAsym = An(s, 3, 16, 5);
    var keep = KeepOf(s);
    var ns = LA.NullSpace(s.ReducedAt(-3, 3));
    bool Zero(Poly[,] xm) => LA.IsZero(LA.Mul(EvalX(xm, -3, 3, keep), ns));
    asymKernel = cAsym.Healthy && cAsym.Massive == 8 && cAsym.Massless == 2 && ns.GetLength(1) == 1 && Enumerable.Range(0, 4).All(m => Zero(s.Hat(m, PR))) && Zero(s.Tr(PR)) && !Zero(s.Ex(0, PL)) && !Enumerable.Range(0, 4).All(m => Zero(s.Psi(m, PL))) && Zero(s.Div(PR));
}
bool fbOk = asymKernel && new[] { cB4a, cB4b, cB4c }.All(c => c.Healthy && c.Massive == 8 && c.Massless == 0 && c.Other == 0 && c.Dim == 16) && cB4d.Healthy && cB4d.Massive == 8 && cB4d.Massless == 2 && cB4d.Other == 0;
Check("B9-fallback-constrained-vector-like-sector", fbOk,
    $"gamma-traceless (14D sense) massive vector-like sector alone, fields (psihat^R, sigma | psihat^L, lambda'): standard point k=3: {Desc(cB4a)}; k=5: {Desc(cB4b)}; asymmetric member (alpha_L = -3/2, alpha_R = 7/6, mu = 4, m = 4): {Desc(cB4c)}; a locus point with b2 = 1 at a second momentum (alpha_R = 29/48, mu = 12, m = 6, k = 5): {Desc(cB4d)}. Adding two free 0-form L spinors gives the same free theory as the decoupled solutions of B8. Chirally asymmetric locus point with b2 = 1 (alpha_L = -3/2, alpha_R = 29/48, mu = 4, m = 2, k = 3): {Desc(cAsym)}; its massless kernel has psihat^R = 0 and Phi1 = 0 but Phi2 and psi^L non-zero: {asymKernel} (so healthy members are NOT all of the decoupled standard form: the exploration's own first prediction was refuted, and is refuted here too).");

// ---- B10 the natural 14D-contracted kinetic term
var sW1 = new Sys(0); Models.W1(sW1, -1, PL, PM.Scale(sW1.Tr(PL), -1));
var sW1h = new Sys(0); sW1h.VV(-1, PL, PL, G4.PSlash); sW1h.Add(Pq(-1, 2), sW1h.Tr(PL), I4, sW1h.Div(PL)); sW1h.AddReal(Pq(9, 40), sW1h.Tr(PL), G4.PSlash, sW1h.Tr(PL));
bool w1Hat = PM.Same(sW1.K, sW1h.K);
var sRs = new Sys(0); Models.Rs14(sRs, -1, PL, null);
var sRsh = new Sys(0); sRsh.VV(-1, PL, PL, G4.PSlash); sRsh.Add(Pq(1, 2), sRsh.Tr(PL), I4, sRsh.Div(PL)); sRsh.AddReal(Pq(-3, 8), sRsh.Tr(PL), G4.PSlash, sRsh.Tr(PL));
bool rsHat = PM.Same(sRs.K, sRsh.K);
var cNat = An(Models.M1(0, 0, 1, 0, 0, 4, 1), 3, 16, 5);
var sRsBoth = new Sys(0); Models.Rs14(sRsBoth, 1, PR, null); Models.Rs14(sRsBoth, 1, PL, null);
int grBoth = sRsBoth.GaugeRank();
Check("B10-natural-14d-contracted-kinetic-term-not-healthy", w1Hat && rsHat && !cNat.Healthy && grBoth == 4,
    $"the unique shift-invariant 14D word on traceless zeta+ (full contraction with chi' = -lambda') equals the hat words (a, b, alpha) = (-1, -1/2, 9/40): {w1Hat}, i.e. alpha_L = 9/10 in the normal form, not -3/2; the gauge-type word equals (-1, 1/2, -3/8): {rsHat}, i.e. -3/2. Both one-form fields with the full 14D contraction and the 14D mass pairing (c2 = c4 = 0, nu free, mu = 4, k = 3): {Desc(cNat)}. NOT healthy. (Control: the massless four-dimensional gauge-type word on both handednesses has rank deficiency {grBoth} at an off-shell point; the exploration first expected 8.)");
if (cNat.Healthy) disagreements.Add("natural 14D-contracted kinetic term came out healthy");
Console.WriteLine($"-- x664 4D part done at {sw.Elapsed.TotalSeconds:F1}s");

// =====================================================================================================
// C. Mechanisms (x665), four-dimensional parts
// =====================================================================================================
// ---- C1d determinant of the 14D-covariant trace-shift family
Poly Apoly = c2 * c2 * 39 - c2 * 6 + c4 * 36 + 3, Bpoly = c2 * 7 + c4 * 49 + 3;
Poly[] c1Dets = new Poly[3];
Poly c1Det32 = Poly.Zero; int c1Dim = 0;
Parallel.For(0, 2, po, i =>
{
    var bl = Models.M1(c2, c4, 1, 0, 0, mu, i == 0 ? 1 : -1).Blocks();
    c1Dets[i] = PM.Det(bl["1/2"]);
    if (i == 0) { c1Det32 = PM.Det(bl["3/2"]); c1Dim = bl["1/2"].GetLength(0); }
});
var pC1 = Prop(c1Dets[0], (E + kk).Pow(2) * (u - mu * mu).Pow(2) * (-Apoly * u + Bpoly * mu * mu));
var pC132 = Prop(c1Det32, u - mu * mu);
// kap = -1: not of the degenerate form (evaluate at a point and test divisibility by (u - mu^2)^2)
bool kapMinusDegenerate;
{
    var uni = c1Dets[1].Subs(vc2, Qf(1)).Subs(vc4, Qf(-1, 2)).Subs(vmu, Qf(4)).Subs(vk, Qf(3)).ToUni(vE);
    var quad = new[] { Qf(-25), Q.Zero, Q.One };
    kapMinusDegenerate = UP.DivRem(uni, UP.Mul(quad, quad)).Rem.Length == 0;
}
string kapMinusNature;
{
    var uni = c1Dets[1].Subs(vc2, Qf(1)).Subs(vc4, Qf(-1)).Subs(vmu, Qf(4)).Subs(vk, Qf(3)).ToUni(vE);
    var (quo, rem) = UP.DivRem(uni, UP.Mul(UP.Mul(new[] { Qf(3), Q.One }, new[] { Qf(3), Q.One }), new[] { Qf(-25), Q.Zero, Q.One }));
    // quo = a4 E^4 + a2 E^2 + a0 = qa u^2 + qb u + qc with E^2 = u + 9
    Q e4 = quo.Length > 4 ? quo[4] : Q.Zero, e2 = quo.Length > 2 ? quo[2] : Q.Zero, e0 = quo.Length > 0 ? quo[0] : Q.Zero;
    Q qa = e4, qb = e2 + e4 * 18, qc = e0 + e2 * 9 + e4 * 81;
    Q disc = qb * qb - qa * qc * 4;
    kapMinusNature = rem.Length != 0 || quo.Length > 5 || (quo.Length > 1 && !quo[1].IsZero) || (quo.Length > 3 && !quo[3].IsZero) ? "unexpected form"
        : $"at (c2, c4) = (1, -1), mu = 4, k = 3 the remaining factor is ({qa}) u^2 + ({qb}) u + ({qc}): " + (qa.IsZero ? $"single root u = {-qc / qb}" + ((-qc / qb).Sign < 0 ? " < 0, a negative mass-squared" : " >= 0") : disc.Sign < 0 ? "complex mass-squared pair" : "two real roots in u");
}
Poly curveB = Bpoly.Compose(vc4, -(c2 * c2 * 39 - c2 * 6 + 3).Scale(Gq(Qf(1, 36))));
bool curveOk = curveB.Same(-(c2 * 7 - 1).Pow(2).Scale(Gq(Qf(39, 36))));
Check("C1d-trace-shift-family-with-14d-covariant-kinetic-words-determinant", pC1.Ok && pC132.Ok && c1Dim == 8 && !kapMinusDegenerate && curveOk,
    $"zeta- with c1 = -1 times the full contraction plus c2 (tau-bar p.zeta + h.c.) + c4 tau-bar pslash tau, traceless zeta+ with its unique word, 14D mass pairing, nu free; helicity-1/2 block {c1Dim}x{c1Dim}, symbols E, k, mu, c2, c4: det = ({pC1.C}) (E+k)^2 (u-mu^2)^2 (-A u + B mu^2) with A = 39 c2^2 - 6 c2 + 36 c4 + 3, B = 7 c2 + 49 c4 + 3: {pC1.Ok}; helicity 3/2: ({pC132.C}) (u-mu^2): {pC132.Ok}. The mass tuning is automatic (double factor (u-mu^2)^2); the extra pole sits at u = mu^2 B/A. With the other sign of the trace mass the double factor is absent: {!kapMinusDegenerate} ({kapMinusNature}). On A = 0: B = -(39/36)(7 c2 - 1)^2 exactly: {curveOk}.");
if (!pC1.Ok) disagreements.Add("C1 determinant factorisation (E+k)^2 (u-mu^2)^2 (-A u + B mu^2) NOT reproduced");

// ---- C1e Gram of the massless trace mode, unit-chi normalisation
(GQ[,]? Gram, int Ker) MasslessGram(Sys s, Q k)
{
    var basis = new Dictionary<string, GQ[,]>();
    var bl = s.Blocks(basis);
    var (a, b) = Health.Pencil(bl["1/2"], k);
    int n = a.GetLength(0);
    var km = LA.Zero(n, n);
    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) km[i, j] = b[i, j] - a[i, j] * Gq(k);
    var ns = LA.NullSpace(km);
    if (ns.GetLength(1) != 2) return (null, ns.GetLength(1));
    var full = LA.Mul(basis["1/2"], ns);                    // components over the original fields
    var comp = new GQ[,] { { full[16, 0], full[16, 1] }, { full[20, 0], full[20, 1] } };   // (chi, nu) components, upper spin
    if ((comp[0, 0] * comp[1, 1] - comp[0, 1] * comp[1, 0]).IsZero) return (null, 2);
    var nn = LA.Mul(ns, Models.Inv(comp));
    return (LA.Mul(LA.Dagger(nn), a, nn), 2);
}
Q[] gridVals = { Qf(-3), Qf(-1), Qf(-1, 3), Qf(0), Qf(1, 7), Qf(1, 2), Qf(1), Qf(2), Qf(4) };
var gridPts = (from x in gridVals from y in gridVals select (x, y)).ToList();
var gramRes = new (bool Used, bool Match)[gridPts.Count];
Parallel.For(0, gridPts.Count, po, i =>
{
    var (cv2, cv4) = gridPts[i];
    var (g, ker) = MasslessGram(Models.M1(cv2, cv4, 1, 0, 0, 4, 1), 3);
    if (g == null) { gramRes[i] = (false, false); return; }
    Q bq = cv2 * 7 + cv4 * 49 + 3;
    gramRes[i] = (true, g[0, 0] == Gq(bq / 25) && g[0, 1].IsZero && g[1, 0].IsZero && g[1, 1] == GQ.One);
});
int gramUsed = gramRes.Count(r => r.Used), gramMatch = gramRes.Count(r => r.Match);
bool curveGram = true; var curveRows = new List<string>();
foreach (var cv2 in new[] { Qf(1), Qf(0), Qf(1, 2), Qf(-1), Qf(2), Qf(1, 13) })
{
    Q cv4 = -(cv2 * cv2 * 39 - cv2 * 6 + 3) / 36;
    var sC1 = Models.M1(cv2, cv4, 1, 0, 0, 4, 1);
    var (g, _) = MasslessGram(sC1, 3);
    var cc = An(sC1, 3, 16, 5);
    Q expect = -(cv2 * 7 - 1) * (cv2 * 7 - 1) * 13 / 300;
    bool ok = g != null && g[0, 0] == Gq(expect) && g[1, 1] == GQ.One && g[0, 1].IsZero && !cc.Healthy && cc.Massive == 12 && cc.Massless == 4;
    curveGram &= ok;
    curveRows.Add($"c2={cv2}: {(g == null ? "n/a" : g[0, 0].ToString())}");
}
var (gRS, _) = MasslessGram(Models.M1(1, -1, 1, 0, 0, 4, 1), 3);
bool gramRSok = gRS != null && gRS[0, 0] == Gq(Qf(-39, 25)) && gRS[1, 1] == GQ.One && gRS[0, 1].IsZero;
Check("C1e-massless-trace-mode-gram", gramUsed >= 70 && gramMatch == gramUsed && gramRSok && curveGram,
    $"massless kernel of the helicity-1/2 block at E = -k (mu = 4, k = 3), basis normalised to unit chi component and unit nu component: Gram = diag(B/25, 1) at {gramMatch} of {gramUsed} exact grid points with a two-dimensional kernel (81-point grid; SAMPLED identity); at (c2, c4) = (1, -1): trace-mode Gram = {(gRS == null ? "n/a" : gRS[0, 0].ToString())} (exploration: -39/25). With C1d: on A = 0 the trace-mode Gram is -13 (7 c2 - 1)^2 / 300 <= 0; six exact points on that curve, all unhealthy with exactly that Gram value: {curveGram} ({string.Join(", ", curveRows)}).");
if (!gramRSok) disagreements.Add("Gram value -39/25 NOT reproduced");

// ---- C1f exact scan of the family
var scanPts = new List<(string Set, GQ C2, Q C4, GQ N2, GQ N3)>();
foreach (var (x, y) in gridPts) scanPts.Add(("grid, nu decoupled", Gq(x), y, GQ.Zero, GQ.Zero));
for (int i = 0; i < 40; i++) scanPts.Add(("random real, nu coupled", Gq(RQ(-3, 3, 4)), RQ(-3, 3, 4), Gq(RQ(-3, 3, 4)), Gq(RQ(-3, 3, 4))));
while (scanPts.Count < 81 + 40 + 160)
{
    Q cv2 = RQ(-4, 4, 6), cv4 = RQ(-4, 6, 6);
    Q av = cv2 * cv2 * 39 - cv2 * 6 + cv4 * 36 + 3, bv = cv2 * 7 + cv4 * 49 + 3;
    if (av.Sign > 0 && bv.Sign > 0) scanPts.Add(("real, A>0 and B>0, nu decoupled", Gq(cv2), cv4, GQ.Zero, GQ.Zero));
}
for (int i = 0; i < 40; i++) scanPts.Add(("complex c2, nu decoupled", Gc(RQ(-2, 2, 6), RQ(-2, 2, 6)), RQ(-2, 4, 6), GQ.Zero, GQ.Zero));
for (int i = 0; i < 40; i++) scanPts.Add(("complex c2, complex nu couplings", Gc(RQ(-2, 2, 6), RQ(-2, 2, 6)), RQ(-2, 4, 6), Gc(RQ(-2, 2, 6), RQ(-1, 1, 6)), Gc(RQ(-2, 2, 6), RQ(-1, 1, 6))));
var scanRes = new (bool Healthy, bool MasslessPairPositive, string Mode)[scanPts.Count];
Parallel.For(0, scanPts.Count, po, i =>
{
    var (_, cv2, cv4, nv2, nv3) = scanPts[i];
    var c = An(Models.M1(cv2, cv4, 1, nv2, nv3, 4, 1), 3, 16, 5);
    var h = c.Half;
    bool mpos = h.Regular && h.MultMinusK == 2 && h.KerMinusK == 2 && h.GramMinusK == (2, 0, 0);
    scanRes[i] = (c.Healthy, mpos, h.Mode);
});
int scanHealthy = scanRes.Count(r => r.Healthy), scanMpos = scanRes.Count(r => r.MasslessPairPositive), scanMposHealthy = scanRes.Count(r => r.MasslessPairPositive && r.Healthy);
var scanRows = scanPts.Select((p, i) => (p.Set, i)).GroupBy(t => t.Set).Select(g => new Dictionary<string, object>
{
    ["set"] = g.Key, ["points"] = g.Count(), ["healthy"] = g.Count(t => scanRes[t.i].Healthy), ["masslessPairPositive"] = g.Count(t => scanRes[t.i].MasslessPairPositive),
    ["failureModesHelicityHalf"] = g.GroupBy(t => scanRes[t.i].Mode).OrderByDescending(x => x.Count()).ToDictionary(x => x.Key, x => x.Count()),
}).ToList();
Check("C1f-trace-shift-family-exact-scan-no-healthy-member", scanPts.Count == 361 && scanHealthy == 0,
    $"SAMPLED, not proved: exact scan of {scanPts.Count} points (mu = 4, k = 3): healthy {scanHealthy}; " + string.Join("; ", scanRows.Select(r => $"{r["set"]}: {r["healthy"]}/{r["points"]}")) + $". Points with a positive massless pair: {scanMpos}; of these healthy: {scanMposHealthy} (the extra massive pole has negative norm or the block is non-diagonalisable). Exploration: 0/361, 257 points with a positive massless pair.");
tables["traceShiftFamilyScan"] = scanRows;
if (scanHealthy != 0) disagreements.Add($"C1 scan: {scanHealthy} healthy points found (exploration: 0/361)");

// ---- C2 compensator readings
var sM2 = Models.M2(1, 0, mu, 1, null);
bool m2IsCurvePoint = PM.Same(sM2.K, Models.M1(1, -1, 1, 0, 0, mu, 1).K);
var m2Bl = Models.M2(1, 0, mu, 1, (-1, bLs, alLs)).Blocks();
var pM2 = Prop(PM.Det(m2Bl["1/2"]), mu * mu * (E + kk).Pow(2) * (u - mu * mu) * (-(alLs * 120 - bLs * 60 - 5) * u + mu * mu * 52));
int vn2 = Poly.Var("n2"); Poly n2s = Poly.X(vn2);
var pM2n = Prop(PM.Det(Models.M2(1, n2s, mu, 1, (-1, bLs, alLs)).Blocks()["1/2"]), mu * mu * (E + kk).Pow(2) * (n2s * n2s * 13 + 12) * (u - mu * mu) * (-(alLs * 120 - bLs * 60 - 5) * u + mu * mu * 52));
var cM2 = An(Models.M2(1, 0, 4, 1, null), 3, 16, 5);
var cM2b = An(Models.M2(1, Qf(2, 3), 4, 1, null), 3, 16, 5);
var cM2c = An(Models.M2(1, Qf(2, 3), 12, 1, null), 5, 144, 13);
var cM2k = An(Models.M2(1, 0, 4, -1, null), 3, 16, 5);
var (gM2, _) = MasslessGram(Models.M2(1, 0, 4, 1, null), 3);
bool gM2ok = gM2 != null && gM2[0, 0] == Gq(Qf(-39, 25)) && gM2[1, 1] == GQ.One && gM2[0, 1].IsZero;
var tunedRows = new List<string>(); bool tunedBad = true;
foreach (var bv in new[] { Qf(1, 2), Qf(-1, 2), Qf(1) })
{
    var c = An(Models.M2(1, 0, 4, 1, (-1, bv, bv / 2 + Qf(1, 24))), 3, 16, 5);
    tunedBad &= !c.Healthy && c.Massive == 8 && c.Massless == 4;
    tunedRows.Add($"bL={bv}: {Desc(c)}");
}
// (A) nu as compensator of the gauge-type map on zeta+
Sys ModelA(bool nuCoupling, bool nuKinetic)
{
    var s = new Sys(3); var f = Models.Fields(s);
    Models.Rs14(s, -1, PR, f.Chi); Models.Rs14(s, -1, PL, f.Chip); Models.MassFull(s, f, 4, 0);
    if (nuCoupling) s.Add(1, f.Nu, I4, s.Div(PR, hat: false));
    if (nuKinetic) s.AddReal(1, f.Nu, G4.PSlash, f.Nu);
    return s;
}
int grA = ModelA(true, false).GaugeRank(), grAkin = ModelA(true, true).GaugeRank();
var cAsing = An(ModelA(true, false), 3, 16, 5);
var cAu = An(ModelA(false, false), 3, 16, 5);
// (C) mirror of (B)
Sys ModelC()
{
    var s = new Sys(3); var f = Models.Fields(s);
    Models.Rs14(s, -1, PL, f.Chip); Models.W1(s, -1, PR, PM.Scale(f.Lam, -1)); s.AddReal(1, f.Nu, G4.PSlash, f.Nu);
    s.VV(4, PL, PR, I4); s.Add(1, f.Lamp, I4, f.Lam); s.Add(Pq(-4, 10), f.Chip, I4, f.Lam);
    return s;
}
var cC = An(ModelC(), 3, 16, 5);
bool c2ok = m2IsCurvePoint && pM2.Ok && pM2n.Ok && !cM2.Healthy && cM2.Massive == 12 && cM2.Massless == 4 && gM2ok && !cM2b.Healthy && !cM2c.Healthy && !cM2k.Healthy && tunedBad
    && grA == 2 && !cAsing.Regular && grAkin == 0 && !cAu.Healthy && cAu.Massless == 0 && !cC.Healthy && cC.LType == 1 && cC.RType == 1;
Check("C2-compensator-readings-fail", c2ok,
    $"(B) tau' as compensator of the gauge-type map on zeta-, first-order requirement: zeta- kinetic term = the reduced 14D gauge-type word; this model is the point (c2, c4) = (1, -1) of the C1 family exactly: {m2IsCurvePoint}; with a general 4D kinetic term (-1, bL, alL) on traceless zeta+: det = ({pM2.C}) mu^2 (E+k)^2 (u-mu^2)(-(120 alL - 60 bL - 5) u + 52 mu^2): {pM2.Ok}; with the gauge-invariant nu coupling n2 the same times (13 n2^2 + 12), constant ({pM2n.C}): {pM2n.Ok}; with the 14D word: {Desc(cM2)}; trace-mode Gram (unit chi) = {(gM2 == null ? "n/a" : gM2[0, 0].ToString())}: NEGATIVE NORM; with the gauge-invariant nu coupling 2/3: {Desc(cM2b)}; second momentum: {Desc(cM2c)}; other sign of the trace mass: {Desc(cM2k)}; extra pole tuned away (alL = bL/2 + 1/24): {string.Join(" | ", tunedRows)}. " +
    $"(A) nu as compensator on zeta+: rank deficiency of the pencil at an off-shell point {grA}, helicity blocks singular: {!cAsing.Regular} (nu is pure gauge); unitary gauge (no nu): {Desc(cAu)}: 0 massless families and unhealthy; with a nu kinetic term the deficiency is {grAkin}. " +
    $"(C) mirror, tau as compensator on zeta+: {Desc(cC)}; massless L-type {cC.LType}, R-type {cC.RType}: signed count {cC.LType - cC.RType}, unhealthy.");
if (!gM2ok) disagreements.Add("C2(B) Gram value -39/25 NOT reproduced");

// ---- C3c the draft-type operator in four dimensions
Sys M3(bool zm_, bool zpl, Q m1, Q m2, Q cNu, bool nuKin)
{
    var s = new Sys(3); var f = Models.Fields(s);
    if (zm_) Models.Rs14(s, -1, PR, f.Chi);
    if (zpl) Models.Rs14(s, -1, PL, f.Chip);
    Models.MassFull(s, f, m1, m2);
    if (!cNu.IsZero) s.Add(cNu, f.Nu, I4, s.Div(PR, hat: false));
    if (nuKin) s.AddReal(1, f.Nu, G4.PSlash, f.Nu);
    return s;
}
var sM3a = M3(true, false, 0, 0, 1, false);
int grM3a = sM3a.GaugeRank(); var cM3a = An(sM3a, 3);
int grM3a0 = M3(true, false, 0, 0, 0, false).GaugeRank();
var sM3b = M3(false, true, 0, 0, 0, false); int grM3b = sM3b.GaugeRank(); var cM3b = An(sM3b, 3);
var m3cRows = new List<Dictionary<string, object>>();
foreach (var (m1, m2v) in new[] { (4, -4), (-4, 4), (4, 0), (4, 4), (4, -2) })
{
    var s = M3(true, true, m1, m2v, 0, false);
    var c = An(s, 3, 16, 5);
    m3cRows.Add(new Dictionary<string, object> { ["m1"] = m1, ["m2"] = m2v, ["rankDeficiency"] = s.GaugeRank(), ["healthy"] = c.Healthy, ["massive"] = c.Massive, ["massless"] = c.Massless, ["other"] = c.Other, ["failure"] = c.Modes });
}
var m3dRows = new List<Dictionary<string, object>>();
foreach (var (m1, cn) in new[] { (4, Qf(1)), (-4, Qf(1)), (4, Qf(1, 3)) })
{
    var c = An(M3(true, true, m1, -m1, cn, false), 3, 16, 5);
    m3dRows.Add(new Dictionary<string, object> { ["m1"] = m1, ["cNu"] = cn.ToString(), ["healthy"] = c.Healthy, ["massive"] = c.Massive, ["massless"] = c.Massless, ["failure"] = c.Modes });
}
var m3eRows = new List<Dictionary<string, object>>();
bool m3eOk = true;
foreach (var (m1, cn) in new[] { (4, 0), (-4, 0), (4, 1), (-4, 1) })
{
    var c = An(M3(true, true, m1, -m1, cn, true), 3, 16, 5);
    m3eRows.Add(new Dictionary<string, object> { ["m1"] = m1, ["cNu"] = cn, ["healthy"] = c.Healthy, ["massive"] = c.Massive, ["massless"] = c.Massless, ["lType"] = c.LType, ["rType"] = c.RType, ["failure"] = c.Modes });
    m3eOk &= cn == 0 ? (c.Healthy && c.Massive == 12 && c.Massless == 2 && c.LType == 1 && c.RType == 0) : !c.Healthy;
}
bool nuOnly;
{
    var s = M3(true, true, 4, -4, 0, true);
    var keep = KeepOf(s);
    var ns = LA.NullSpace(s.ReducedAt(-3, 3));
    nuOnly = ns.GetLength(1) == 1 && LA.IsZero(LA.Mul(EvalX(s.Tr(PR), -3, 3, keep), ns)) && LA.IsZero(LA.Mul(EvalX(s.Tr(PL), -3, 3, keep), ns)) && LA.IsZero(LA.Mul(EvalX(s.Ex(0, PL), -3, 3, keep), ns)) && LA.IsZero(LA.Mul(EvalX(s.Ex(2, PR), -3, 3, keep), ns)) && !LA.IsZero(LA.Mul(EvalX(s.Ex(1, PL), -3, 3, keep), ns));
}
bool m3cOk = (bool)m3cRows[0]["healthy"] && (int)m3cRows[0]["massive"] == 12 && (int)m3cRows[0]["massless"] == 0 && (bool)m3cRows[1]["healthy"] && (int)m3cRows[1]["massless"] == 0 && m3cRows.Skip(2).All(r => !(bool)r["healthy"]) && m3cRows.All(r => (int)r["rankDeficiency"] == 0);
bool m3dOk = m3dRows.All(r => !(bool)r["healthy"]);
bool c3c = grM3a == 0 && !cM3a.Healthy && cM3a.Half.Mode.Contains("non-diagonalisable") && cM3a.Massless == 12 && grM3a0 == 2 && grM3b == 2 && !cM3b.Regular && m3cOk && m3dOk && m3eOk && nuOnly;
Check("C3c-draft-type-operator-in-four-dimensions-gives-one-family", c3c,
    $"(zeta-, nu+) block, massless: rank deficiency {grM3a}, {Desc(cM3a)} (helicity 1/2: {cM3a.Half.Mode}); the same without nu: deficiency {grM3a0} (gauge). zeta+ alone: deficiency {grM3b}, blocks singular: {!cM3b.Regular}: a massless charged helicity-3/2 gauge-type field, not acceptable content. Both handednesses with the invariant mass m1 B1 + m2 B2, no nu: m2 = -m1 healthy with 0 massless ({string.Join("; ", m3cRows.Select(r => $"({r["m1"]},{r["m2"]}): healthy {r["healthy"]}, massive {r["massive"]}, massless {r["massless"]}"))}). Plus the draft's nu coupling without a nu kinetic term: {string.Join("; ", m3dRows.Select(r => $"m1={r["m1"]}, c_nu={r["cNu"]}: healthy {r["healthy"]}"))}. Plus nu with its own kinetic term (the 'other version' with a non-trivial lower-right block): {string.Join("; ", m3eRows.Select(r => $"m1={r["m1"]}, c_nu={r["cNu"]}: healthy {r["healthy"]}, massless roots {r["massless"]} (L-type {r["lType"]})"))}. The healthy reading has ONE massless family; its massless kernel is nu alone, both trace parts tau and tau' are auxiliary: {nuOnly}.");
tables["draftTypeOperatorFourDimensional"] = new Dictionary<string, object> { ["bothHandednessesWithInvariantMass"] = m3cRows, ["withDraftNuCoupling"] = m3dRows, ["withNuKineticTerm"] = m3eRows };
if (!m3eOk) disagreements.Add("C3 healthy reading does not give exactly one massless family");

// ---- C4 multiplier
var c4Cases = new (string Name, Sys S)[]
{
    ("reference: decree tau' = 0", Models.C4(0, 0, 0, 0, 1, 0, 1, constrained: true)),
    ("4a multiplier, no other tau' words", Models.C4(0, 0, 0, 0, 1, 0, 1)),
    ("4b multiplier plus tau' kinetic words and nu-tau', tau-tau' mass terms", Models.C4(Qf(2, 3), Qf(1, 3), 2, -3, 1, 0, 1)),
    ("4c multiplier with kinetic term e=1, t1=1", Models.C4(1, 0, 0, 0, 1, 1, 1)),
    ("4c multiplier with kinetic term e=1, t1=0", Models.C4(0, 0, 0, 0, 1, 1, 1)),
    ("4c multiplier with kinetic term e=1/10, t1=1", Models.C4(1, 0, 0, 0, 1, Qf(1, 10), 1)),
    ("4c multiplier with kinetic term e=-1, t1=1", Models.C4(1, 0, 0, 0, 1, -1, 1)),
    ("4c multiplier with kinetic term e=1, t1=-1", Models.C4(-1, 0, 0, 0, 1, 1, 1)),
    ("4d nu as the multiplier (no nu kinetic term)", Models.C4(0, 0, 2, 0, 1, 0, 0, withMu: false)),
    ("4e no decree, nu-tau' mass 2, t1=1", Models.C4(1, 0, 2, 0, 1, 0, 1, withMu: false)),
    ("4e no decree, nu-tau' mass 2, t1=-1", Models.C4(-1, 0, 2, 0, 1, 0, 1, withMu: false)),
    ("4e no decree, nu-tau' mass -3, t1=1", Models.C4(1, 0, -3, 0, 1, 0, 1, withMu: false)),
    ("4f no tau' mass term at all, t1=1", Models.C4(1, 0, 0, 0, 1, 0, 1, withMu: false)),
};
var c4Res = new Content[c4Cases.Length];
Parallel.For(0, c4Cases.Length, po, i => c4Res[i] = An(c4Cases[i].S, 3, 16, 5));
var c4Rows = Enumerable.Range(0, c4Cases.Length).Select(i => new Dictionary<string, object>
{
    ["case"] = c4Cases[i].Name, ["healthy"] = c4Res[i].Healthy, ["massive"] = c4Res[i].Massive, ["massless"] = c4Res[i].Massless, ["other"] = c4Res[i].Other, ["components"] = c4Res[i].Dim,
    ["masslessLType"] = c4Res[i].LType, ["masslessRType"] = c4Res[i].RType, ["failure"] = c4Res[i].Modes,
}).ToList();
bool H(int i, int massive, int massless) => c4Res[i].Healthy && c4Res[i].Massive == massive && c4Res[i].Massless == massless && c4Res[i].Other == 0;
bool c4ok = H(0, 8, 4) && H(1, 8, 4) && H(2, 8, 4) && H(3, 12, 4) && H(4, 8, 4) && H(5, 12, 4) && !c4Res[6].Healthy && !c4Res[7].Healthy && H(8, 8, 2) && H(9, 12, 2) && !c4Res[10].Healthy && H(11, 12, 2) && H(12, 8, 6)
    && c4Res[1].LType == 2 && c4Res[8].LType == 1 && c4Res[9].LType == 1 && c4Res[12].LType == 2 && c4Res[12].RType == 1 && c4Res[0].Dim == 20 && c4Res[1].Dim == 24 && c4Res[8].Dim == 22;
Check("C4-multiplier-restates-the-decree", c4ok,
    string.Join("; ", c4Rows.Select(r => $"{r["case"]}: healthy {r["healthy"]}, massive {r["massive"]}, massless {r["massless"]} (L {r["masslessLType"]}, R {r["masslessRType"]})")) + ". Massless L-type families by sub-case: multiplier 2 (also when the multiplier has a positive kinetic term), nu as the multiplier 1, no decree with a nu-tau' mass term 1; without any tau' mass term signed 1, unsigned 3. The multiplier has the quantum numbers of nu and tau; nothing forbids its kinetic term; tunings enforced: 0 of 2.");
tables["multiplierCases"] = c4Rows;

Check("M1-residue-criterion-agrees-with-kernel-and-gram-criterion", methodCompared > 500 && methodAgree == methodCompared,
    $"on every analysed helicity block whose roots are all rational and known (E = +-k and the expected massive pair), the residue criterion used here (simple poles, positive semidefinite residues, Sturm-Tarski counts) and the exploration's criterion (kernel dimension = multiplicity, positive definite Gram) agree: {methodAgree} of {methodCompared} blocks");
Console.WriteLine($"-- 4D mechanisms done at {sw.Elapsed.TotalSeconds:F1}s");

// =====================================================================================================
// D. Verdict table
// =====================================================================================================
int famDecree = cT1.LType, famDraft = (int)m3eRows[0]["lType"], famMult = c4Res[1].LType, famNuMult = c4Res[8].LType, famNoDecree = c4Res[9].LType;
var verdict = new List<Dictionary<string, object>>
{
    new() { ["mechanism"] = "decree (x664): trace of zeta+ removed by hand, tuned locus", ["masslessFamilies"] = famDecree, ["healthy"] = "yes, on a real codimension-2 locus (sampled)", ["protected"] = "no", ["tuningsEnforcedOfTwo"] = 0, ["handMade"] = "removal of tau'; gauge-type hypersurface of one chiral sector; one real mass tuning" },
    new() { ["mechanism"] = "C1 trace-shift symmetry on zeta+", ["masslessFamilies"] = idx4.Half16, ["healthy"] = "same family as the decree", ["protected"] = "masslessness of nu and tau yes (mass words 3 -> 1); the handedness of the shift no", ["tuningsEnforcedOfTwo"] = 0, ["handMade"] = "which one-form field is shifted (index 1 / 2 / 0 / 1 for none / zeta+ / zeta- / both); both tunings" },
    new() { ["mechanism"] = "C1 with 14D-covariant kinetic words", ["masslessFamilies"] = "2 massless roots but no healthy member", ["healthy"] = $"no: 0 of {scanPts.Count} sampled", ["protected"] = "mass tuning automatic", ["tuningsEnforcedOfTwo"] = "1 (mass), at the price of health", ["handMade"] = "nothing left to choose that restores health in the sample" },
    new() { ["mechanism"] = "C2 compensator (A) nu compensates zeta+", ["masslessFamilies"] = 0, ["healthy"] = "no (negative norm in unitary gauge)", ["protected"] = "n/a", ["tuningsEnforcedOfTwo"] = 0, ["handMade"] = "n/a" },
    new() { ["mechanism"] = "C2 compensator (B) tau' compensates zeta-", ["masslessFamilies"] = "2 massless roots, trace mode Gram -39/25", ["healthy"] = "no (negative norm)", ["protected"] = "nu-tau', tau-tau' masses forbidden", ["tuningsEnforcedOfTwo"] = 1, ["handMade"] = "n/a (fails)" },
    new() { ["mechanism"] = "C2 compensator (C) mirror", ["masslessFamilies"] = cC.LType - cC.RType, ["healthy"] = "no", ["protected"] = "n/a", ["tuningsEnforcedOfTwo"] = 0, ["handMade"] = "n/a" },
    new() { ["mechanism"] = "C3 draft-type operator (healthy reading)", ["masslessFamilies"] = famDraft, ["healthy"] = "yes", ["protected"] = "tau and tau' auxiliary, no trace part projected out", ["tuningsEnforcedOfTwo"] = "n/a (m2 = -m1 needed)", ["handMade"] = "nu kinetic term; relative mass m2 = -m1" },
    new() { ["mechanism"] = "C4 multiplier for tau'", ["masslessFamilies"] = famMult, ["healthy"] = "yes (restated decree)", ["protected"] = "no (multiplier kinetic term allowed)", ["tuningsEnforcedOfTwo"] = 0, ["handMade"] = "the multiplier itself; both tunings" },
    new() { ["mechanism"] = "C4 nu as the multiplier", ["masslessFamilies"] = famNuMult, ["healthy"] = "yes", ["protected"] = "no", ["tuningsEnforcedOfTwo"] = 0, ["handMade"] = "absence of the nu kinetic term" },
    new() { ["mechanism"] = "C4 no decree, nu-tau' mass term", ["masslessFamilies"] = famNoDecree, ["healthy"] = "yes for positive tau' kinetic sign", ["protected"] = "no", ["tuningsEnforcedOfTwo"] = 0, ["handMade"] = "both tunings" },
    new() { ["mechanism"] = "C5 involution", ["masslessFamilies"] = "n/a", ["healthy"] = "n/a", ["protected"] = "none of 16 fixes the kept content", ["tuningsEnforcedOfTwo"] = 0, ["handMade"] = "everything" },
};
tables["verdict"] = verdict;
bool verdictOk = famDecree == 2 && idx4.Half16 == 2 && idxNoShift.Half16 == 1 && idxShiftMinus.Half16 == 0 && idxBoth.Half16 == 1 && famDraft == 1 && famMult == 2 && famNuMult == 1 && famNoDecree == 1 && scanHealthy == 0 && hits == 0;
Check("D1-verdict-table", verdictOk,
    $"massless L-type 16-families: decree on the tuned locus {famDecree}; trace-shift index (none / zeta+ / zeta- / both) {idxNoShift.Half16} / {idx4.Half16} / {idxShiftMinus.Half16} / {idxBoth.Half16}; draft-type operator {famDraft}; multiplier {famMult}; nu as multiplier {famNuMult}; no decree {famNoDecree}; compensator readings 0 or unhealthy; no involution. Overall: the two-family content is realisable at free level only by choice (a decree or its equivalent) on a tuned locus; the draft-type operator gives one; no mechanism examined makes two a consequence.");

// =====================================================================================================
int passed = checks.Count(c => (bool)c["passed"]);
bool allOk = passed == checks.Count && disagreements.Count == 0;
string terminal = allOk
    ? "mixed-handedness-content-and-mechanism-audit-complete-exploration-reproduced-two-family-content-only-by-choice-on-tuned-locus-draft-type-operator-gives-one-no-mechanism-forces-two"
    : "mixed-handedness-content-and-mechanism-audit-complete-review-required-port-disagrees-with-exploration-or-check-failed";
recordNotes.Add("Counting convention: 'other' here counts non-real or tachyonic ROOTS with multiplicity; the exploration counted irreducible FACTORS (so e.g. its 'other=2' appears here as 'other=4'). Healthy / unhealthy outcomes are unaffected.");
recordNotes.Add("Sample points of the scans and locus samples are this program's own (deterministic generator); only the outcomes (all healthy / none healthy) are compared with the exploration, not the per-point lists. Exploration: 257 of 361 scan points with a positive massless pair; here: " + scanMpos + " of " + scanPts.Count + ".");
tables["disagreementsWithExploration"] = disagreements;
tables["explorationRecordNotes"] = recordNotes;
string scope = "OUR construction, free level, base momentum only, internal 16 as a label. Not the author's theory. No prediction. No comparison with observation. Exact port of two exploratory Python computations.";
var full = new Dictionary<string, object>
{
    ["phaseId"] = "phase664-mixed-handedness-content-and-mechanism-audit",
    ["terminalStatus"] = terminal,
    ["scope"] = scope,
    ["checks"] = checks, ["checksPassed"] = passed, ["checksTotal"] = checks.Count,
    ["tables"] = tables,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["elapsedSeconds"] = System.Math.Round(sw.Elapsed.TotalSeconds, 1),
};
var summary = new Dictionary<string, object>
{
    ["phaseId"] = "phase664-mixed-handedness-content-and-mechanism-audit",
    ["terminalStatus"] = terminal,
    ["scope"] = scope,
    ["checks"] = checks, ["checksPassed"] = passed, ["checksTotal"] = checks.Count,
    ["tables"] = new Dictionary<string, object>
    {
        ["fourteenDimensionalDecomposition"] = tables["fourteenDimensionalDecomposition"], ["draftTypeSymbolRanks"] = tables["draftTypeSymbolRanks"],
        ["locusSample"] = locusRows.Select(r => new Dictionary<string, object> { ["stratum"] = r["stratum"], ["masslessKineticSign"] = r["masslessKineticSign"], ["sampledLocusPoints"] = r["sampledLocusPoints"], ["meetingTarget"] = r["meetingTarget"] }).ToList(),
        ["traceShiftFamilyScan"] = scanRows, ["multiplierCases"] = c4Rows, ["verdict"] = verdict, ["disagreementsWithExploration"] = disagreements, ["explorationRecordNotes"] = recordNotes,
    },
    ["promotedPhysicalMassClaimCount"] = 0,
};
string outDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "output"));
Directory.CreateDirectory(outDir);
var jo = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "mixed_handedness_content_and_mechanism_audit.json"), JsonSerializer.Serialize(full, jo));
File.WriteAllText(Path.Combine(outDir, "mixed_handedness_content_and_mechanism_audit_summary.json"), JsonSerializer.Serialize(summary, jo));
Console.WriteLine($"disagreements with the exploration: {(disagreements.Count == 0 ? "none" : string.Join(" | ", disagreements))}");
foreach (var note in recordNotes) Console.WriteLine($"record note: {note}");
Console.WriteLine($"terminalStatus: {terminal}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
Console.WriteLine($"elapsed: {sw.Elapsed.TotalSeconds:F1}s");
return 0;
