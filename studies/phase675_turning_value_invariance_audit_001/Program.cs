// Phase675 - are the "turning values" left over by the exact reductions of phases 667, 670 and 674 invariant numbers of
// the construction? An exact audit: the scalar control with the fibre parameter symbolic, the fermion control blocks of
// phase674 (its reduction code is linked read-only), a plain-spinor control, and the behaviour of the frame-dependent
// zeros of the frozen matrix under reparametrisation, under the second exponent, and under changes of frame.
// OUR analysis of our own reductions. Exact arithmetic in every verdict (integers, rationals, polynomial identities,
// Sturm counts, algebraic numbers by minimal polynomial and isolating interval). No measured value, no unit, no
// comparison with observation; nothing here is a statement about any observed particle.
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P665;
using P666;
using P674;
using P675;

var rep = new Report(); var tables = new Dictionary<string, object>(); var PO = Report.PO;
string? studyDir = AppContext.BaseDirectory;
while (studyDir != null && !File.Exists(Path.Combine(studyDir, "Phase675TurningValueInvarianceAudit.csproj"))) studyDir = Path.GetDirectoryName(studyDir.TrimEnd(Path.DirectorySeparatorChar));
if (studyDir == null) throw new InvalidOperationException("study directory not found from " + AppContext.BaseDirectory);
string skip = Environment.GetEnvironmentVariable("P675_SKIP") ?? ""; bool full = skip.Length == 0;       // diagnostics only: letters of parts to skip
bool trace = Environment.GetEnvironmentVariable("P675_TRACE") is { Length: > 0 };
void Tr(string m) { if (trace) Console.WriteLine($"  .. {rep.Clock.Elapsed.TotalSeconds:F1}s {m}"); }
Console.WriteLine("phase675: turning-value invariance audit; exact arithmetic; at most 4 worker threads");
const int NM = 14, NV = 1920;
Q eps9 = new Q(1, BigInteger.Pow(10, 13)), eps7 = new Q(1, BigInteger.Pow(10, 7));
string J(int j2) => j2 == 0 ? "plain spinor" : $"{j2}/2";

// =====================================================================================================================
// C. scalar control, fibre parameter symbolic
// =====================================================================================================================
MPoly sV = MPoly.V(Scalar.SV), gV = MPoly.V(Scalar.GV), xV = MPoly.V(Scalar.XV), muV = MPoly.V(Scalar.MU), tauV = MPoly.V(Scalar.TV), mV = MPoly.V(Scalar.MV);
var sc = Scalar.StructureConstants(3);
rep.Check("C1-scalar-structure-constants-by-coordinate-laplace-beltrami-agree-with-the-hand-derivation",
    sc.DualMetricOk && sc.VolumeOk && sc.ConstantsSame && sc.CovectorIndependent && sc.HandAgrees,
    $"fibre metric G_F = tr(g^-1 dg g^-1 dg) - lam (tr g^-1 dg)^2 in the ten coordinates g_ab at 3 pseudo-random rational Lorentzian points g = A eta A^T: (G_0 - lam G_1)((4 lam - 1) Ga - lam Gb) = (4 lam - 1) 1 as a polynomial identity in lam (three exact matrix identities per point), i.e. the dual metric is tr(g p g p') - mu tr(g p) tr(g p') with mu = lam/(4 lam - 1): {sc.DualMetricOk}; det G_F (det g)^5 = {sc.VolumeConstant} (degree at most 10 in lam, tested at lam = 0..10 at every point), so the fibre volume is |det g|^(-5/2) and the weight of Y is |det g|^(-2): {sc.VolumeOk}. With box_F f = |det g|^2 d_i(|det g|^(-2) G^ij d_j f), u = log|det g|, xi = g^-1(k,k) (exact quotient-rule derivatives of polynomials): the five constants are the same at the three points: {sc.ConstantsSame}; the same for a second covector: {sc.CovectorIndependent}; equal to the hand values 1 - mu, 4 mu - 1, 4 - 16 mu, 2 + mu, 2 - 8 mu: {sc.HandAgrees}. In lam: {string.Join("; ", new[] { "|d xi|^2/xi^2", "<du,d xi>/xi", "|du|^2", "box_F xi/xi", "box_F u" }.Select((nm, i) => $"{nm} = {Scalar.LamStr(sc.Consts[i])}"))}. {string.Join(" | ", sc.Lines)}");
var symb = Scalar.Symbol(sc.Consts);
var shiftMap = new Dictionary<int, MPoly> { [Scalar.SV] = sV - 2, [Scalar.GV] = gV - 1 };
var shifted = symb.Compose(shiftMap);                                   // in the shifted exponents s~ = s + 2, sig~ = sig + 1 (same letters)
var handShifted = (Q.F(1, 4) * (1 - muV)) * sV * sV + Q.F(1, 2) * ((Q)4 * muV - 1) * sV * gV + (1 - (Q)4 * muV) * gV * gV - (1 - muV) - xV;
var half = new Dictionary<int, MPoly> { [Scalar.MU] = MPoly.C(Q.F(1, 2)) };
var atHalf = shifted.Compose(half);
var wantHalf = Q.F(1, 8) * sV * sV + Q.F(1, 2) * sV * gV - gV * gV - MPoly.C(Q.F(1, 2)) - xV;
{
    bool noLinear = shifted.Coef(Scalar.SV, 1).Compose(new Dictionary<int, MPoly> { [Scalar.GV] = 0 }).IsZero && shifted.Coef(Scalar.GV, 1).Compose(new Dictionary<int, MPoly> { [Scalar.SV] = 0 }).IsZero;
    rep.Check("C2-scalar-shifted-symbol-for-general-fibre-parameter", shifted.Same(handShifted) && noLinear && atHalf.Same(wantHalf),
        $"symbol of box on e^(ik.b) |det g|^(sig/2) xi^(s/2), assembled by the chain rule from the five computed constants: {symb.Str("s", "sig", "xi", "mu")}. With s~ = s + 2, sig~ = sig + 1 it has no term linear in s~ or sig~: {noLinear}, and equals the hand form (1 - mu) s~^2/4 + (4 mu - 1) s~ sig~/2 + (1 - 4 mu) sig~^2 - (1 - mu) - xi: {shifted.Same(handShifted)}. At lam = 1/2 (mu = 1/2): s~^2/8 + s~ sig~/2 - sig~^2 - 1/2 - xi: {atHalf.Same(wantHalf)}. The shift (2, 1) is the half-density shift of the fermion blocks (2, -1) up to the sign convention of the second exponent.");
    // exponents at the cone, D0 value, lambda at infinity, for general lam
    var atSig0 = shifted.Compose(new Dictionary<int, MPoly> { [Scalar.GV] = 0 });
    bool factor = atSig0.Same((1 - muV) * (Q.F(1, 4) * sV * sV - 1) - xV);
    var xi0 = (-Q.One, -Q.One);                                         // -(1 - mu) as c0 - c1 mu
    var num = Scalar.LamNumerator(xi0);
    bool lamForm = num.n0 == Q.One && num.n1 == (Q)(-3) && Scalar.AtLam(xi0, Q.F(1, 2)) == Q.F(-1, 2) && Scalar.AtLam(xi0, Q.F(1, 5)) == (Q)(-2);
    rep.Check("C3-scalar-cone-exponents-plus-minus-two-and-frame-zero-minus-(3lam-1)/(4lam-1)", factor && lamForm,
        $"at sig~ = 0 the shifted symbol is (1 - mu)(s~^2/4 - 1) - xi exactly: {factor}. So for EVERY lam the cone exponents are s~ = +-2, the frame-dependent zero of the frozen matrix (s~ = sig~ = 0) is xi0 = -(1 - mu) = -(3 lam - 1)/(4 lam - 1) (numerator {num.n1} lam + {num.n0}: {lamForm}; -1/2 at lam = 1/2, -2 at lam = 1/5), and lambda_infinity^2 = 4/(1 - mu) = 4 (4 lam - 1)/(3 lam - 1) (8 at lam = 1/2, 2 at lam = 1/5). xi0 = -(cone exponent)^2 / lambda_infinity^2 = -4 (1 - mu)/4. Here D0 and D2 coincide (one pair +-s~ meeting at zero).");
    // Bessel-type form at lam = 1/2
    var sq = Q.F(1, 8) * (sV + (Q)2 * gV) * (sV + (Q)2 * gV) - Q.F(3, 2) * gV * gV - MPoly.C(Q.F(1, 2)) - xV;
    var tauMap = new Dictionary<int, MPoly> { [Scalar.SV] = 0 };
    // sig~ = i tau: sig~^2 -> -tau^2 (the symbol at s~ = 0 is even in sig~)
    var atS0 = atHalf.Compose(tauMap); bool evenSig = atS0.Coef(Scalar.GV, 1).IsZero;
    var homCurve = -atS0.Coef(Scalar.GV, 2) * tauV * tauV + atS0.Coef(Scalar.GV, 0);                       // = tau^2 - 1/2 - xi
    var hatPoly = atHalf.Compose(new Dictionary<int, MPoly> { [Scalar.SV] = (Q)(-2) * gV });               // s^ = s~ + 2 sig~ = 0
    var hatCurve = -hatPoly.Coef(Scalar.GV, 2) * tauV * tauV + hatPoly.Coef(Scalar.GV, 0);
    var orderSq = MPoly.C(4) - (Q)12 * tauV * tauV; var hatZero = Q.F(3, 2) * tauV * tauV - MPoly.C(Q.F(1, 2));          // order^2 = -8 xi0 in the frame s^ = 0
    bool curves = evenSig && hatPoly.Coef(Scalar.GV, 1).IsZero && orderSq.Same((Q)(-8) * hatZero) && ((Q)(-8) * hatPoly.Compose(new Dictionary<int, MPoly> { [Scalar.XV] = 0 })).Same(MPoly.C(4) + (Q)12 * gV * gV) && homCurve.Same(tauV * tauV - MPoly.C(Q.F(1, 2)) - xV) && hatCurve.Same(Q.F(3, 2) * tauV * tauV - MPoly.C(Q.F(1, 2)) - xV);
    rep.Check("C4-scalar-bessel-type-form-order-squared-4-plus-12-sigma-squared", atHalf.Same(sq) && curves,
        $"at lam = 1/2 the shifted symbol is (1/8)(s~ + 2 sig~)^2 - (3/2) sig~^2 - 1/2 - xi: {atHalf.Same(sq)}. With s^ = s~ + 2 sig~ (multiplication of the unknown by om^(2 sig~); a pure phase om^(2 i tau) for sig~ = i tau): (om d/dom)^2 H = (4 + 12 sig~^2 + 8 xi) H, i.e. with z = sqrt(8 |xi|), z^2 W'' + z W' = (order^2 +- z^2) W, order^2 = 4 + 12 sig~^2 [the last step is the chain rule om d/dom = z d/dz, by hand]: Bessel functions J, Y on xi < 0 and I, K on xi > 0. Frame-dependent zero for sig~ = i tau in the homogeneous frame (s~ = 0): xi0 = tau^2 - 1/2; in the frame s^ = 0: xi0 = (3/2) tau^2 - 1/2: {curves}. order^2 = 4 - 12 tau^2 = -8 xi0 in that frame: the order is imaginary exactly when tau^2 > 1/3, exactly when (3/2) tau^2 - 1/2 > 0: the turning point has then moved to xi > 0.");
    // recurrence of the regular solution: symbol at s = 2m, sig = -1 (unshifted)
    var rec = symb.Compose(new Dictionary<int, MPoly> { [Scalar.SV] = (Q)2 * mV, [Scalar.GV] = -1, [Scalar.MU] = MPoly.C(Q.F(1, 2)), [Scalar.XV] = 0 });
    bool recOk = rec.Same(Q.F(1, 2) * mV * (mV + 2));
    var e1 = Scalar.Enclose(0, Q.F(-1, 2)); var e2 = Scalar.Enclose(1, Q.F(-1, 2)); var e3 = Scalar.Enclose(2, Q.F(-1, 2));
    var z1 = Scalar.Enclose(0, Q.F(-329, 100)); var z2 = Scalar.Enclose(0, Q.F(-330, 100)); var f15 = Scalar.Enclose(0, Q.F(-15, 32));
    bool p0 = Scalar.PositiveOn(0, -1, 40, out string d0), p1 = Scalar.PositiveOn(1, Q.F(-33, 10), 40, out string d1), p2 = Scalar.PositiveOn(2, -1, 40, out string d2);
    bool zero = z1.lo.Sign > 0 && z2.hi.Sign < 0;
    rep.Check("C5-scalar-regular-solution-nothing-happens-at-the-turning-value", recOk && p0 && p1 && p2 && zero && e1.lo.Sign > 0 && e2.lo.Sign > 0 && e3.lo.Sign > 0,
        $"lam = 1/2, sig~ = 0 (sig = -1): the symbol at s = 2m is m(m+2)/2: {recOk}, so box(e^(ik.b) |det g|^(-1/2) F) = 0 with F = sum c_m xi^m has c_m m(m+2)/2 = c_(m-1): F_reg(xi) = sum_m (2 xi)^m / (m! (m+2)!), entire in xi. Exact enclosures at xi = -1/2: F in [{Roots.Dec(e1.lo, 15)}, {Roots.Dec(e1.hi, 15)}], F'/2 in [{Roots.Dec(e2.lo, 15)}, {Roots.Dec(e2.hi, 15)}], F''/4 in [{Roots.Dec(e3.lo, 15)}, {Roots.Dec(e3.hi, 15)}]; at xi = -15/32: F in [{Roots.Dec(f15.lo, 15)}, {Roots.Dec(f15.hi, 15)}]. On intervals [Sturm count on the truncation with the tail bound subtracted]: F > 0 on [-1, 0]: {p0} ({d0}); F' > 0 on [-33/10, 0]: {p1} ({d1}); F'' > 0 on [-1, 0]: {p2} ({d2}). F(-329/100) in [{Roots.Dec(z1.lo, 12)}, {Roots.Dec(z1.hi, 12)}] > 0 and F(-330/100) in [{Roots.Dec(z2.lo, 12)}, {Roots.Dec(z2.hi, 12)}] < 0: {zero}; with the monotonicity, F_reg has exactly one zero in [-33/10, 0], it lies in (-3.30, -3.29), and F_reg > 0 from there to 0; for xi > 0 every term is positive. So the regular solution is positive, increasing and convex through xi = -1/2 (and through -15/32): nothing happens to it at the turning value. [upgrade: the exploration had signs at listed points only]");
    // two flux-normalised first-order forms of one equation: (H, z H_z) against t = log z, and (u, u_z), u = z^(1/2) H, against z
    Lau L(Q c, int e) => Lau.Mono(c, e);
    var zeroL = new Lau(); Q nu2 = 4;
    // d Psi_H / dz = A_H Psi_H with A_H = (1/z) [[0, 1], [nu^2 - z^2, 0]] (xi < 0 side); w = z^(1/2)
    var AH = new[,] { { zeroL, L(1, -2) }, { L(nu2, -2) - L(1, 2), zeroL } };
    var S = new[,] { { L(1, 1), zeroL }, { L(Q.F(1, 2), -1), L(1, -1) } };
    var Au = new[,] { { zeroL, L(1, 0) }, { L(nu2 - Q.F(1, 4), -4) - L(1, 0), zeroL } };
    bool rule = true, det1 = (S[0, 0] * S[1, 1] - S[0, 1] * S[1, 0] - L(1, 0)).IsZero;
    for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++)
        {
            var lhs = Au[i, 0] * S[0, j] + Au[i, 1] * S[1, j]; var rhs = S[i, 0] * AH[0, j] + S[i, 1] * AH[1, j] + S[i, j].DzOfWSquared();
            if (!(lhs - rhs).IsZero) rule = false;
        }
    Q zeroH = -nu2 / (Q)8, zeroU = -(nu2 - Q.F(1, 4)) / (Q)8;
    rep.Check("B4b-one-scalar-equation-two-flux-normalised-first-order-forms-minus-1/2-and-minus-15/32", rule && det1 && zeroH == Q.F(-1, 2) && zeroU == Q.F(-15, 32),
        $"the scalar at lam = 1/2, sig~ = 0, side xi < 0, z^2 = 8 |xi|: form 1: Psi = (H, z H_z) in the variable log z, frozen matrix [[0, 1], [4 - z^2, 0]], zero eigenvalue at z^2 = 4, xi0 = {zeroH}. Form 2: Psi' = (u, u_z) with u = z^(1/2) H in the variable z, matrix [[0, 1], [(15/4)/z^2 - 1, 0]], zero eigenvalue at z^2 = 15/4, xi0 = {zeroU}. Psi' = S Psi with S = [[z^(1/2), 0], [z^(-1/2)/2, z^(-1/2)]]: the transformation rule A_u S = S A_H + S_z holds as an identity of Laurent polynomials in z^(1/2): {rule}; det S = 1 (both forms are traceless, both have a constant Wronskian in their own variable): {det1}. Two frame-dependent zeros of two frozen matrices of ONE equation; equivalently two inflection points of two graphs of one solution.");
    // E: the sector of functions of det g alone
    var hom = symb.Compose(new Dictionary<int, MPoly> { [Scalar.SV] = 0, [Scalar.XV] = 0 });               // k = 0, s = 0
    var wantHom = (1 - (Q)4 * muV) * (gV * gV + gV);
    var edge = (Q.F(1, 4), Q.One);                                       // (1 - 4 mu)/4
    var en = Scalar.LamNumerator(edge); var du2 = sc.Consts[2];
    bool edgeOk = hom.Same(wantHom) && en.n0 == Q.F(-1, 4) && en.n1.IsZero && Scalar.AtLam(edge, Q.F(1, 5)) == Q.F(5, 4) && Scalar.AtLam(edge, Q.F(1, 2)) == Q.F(-1, 4) && du2.c0 / (Q)16 == edge.Item1 && du2.c1 / (Q)16 == edge.Item2;
    rep.Check("E1-edge-of-the-sector-of-functions-of-det-g-alone-is-minus-1/(4(4lam-1))", edgeOk,
        $"k = 0, functions of det g alone, f = |det g|^(sig/2): box f = (1 - 4 mu)(sig^2 + sig) f = (1 - 4 mu)((sig + 1/2)^2 - 1/4) f: {hom.Same(wantHom)} (half-density shift sig + 1/2 in this sector). On sig = -1/2 + i tau: -box = (1 - 4 mu)(tau^2 + 1/4): the edge is (1 - 4 mu)/4 = |d log det g|^2 / 16 = -1/(4 (4 lam - 1)) (numerator {en.n1} lam + {en.n0}). At lam = 1/5: {Scalar.AtLam(edge, Q.F(1, 5))} with the continuum [5/4, infinity) (phase666's number, L = 1); at lam = 1/2: {Scalar.AtLam(edge, Q.F(1, 2))} with the continuum (-infinity, -1/4], running the other way. This is a spectral parameter (an eigenvalue of -box) of ONE sector, well defined once the operator and the sector are stated; it is not a value of the squared base momentum xi, and it is a different object from a frame-dependent zero of a frozen matrix. Ratio to the scalar's frame zero: xi0 / edge = 4 (3 lam - 1), not a constant.");
    tables["scalar"] = new Dictionary<string, object>
    {
        ["symbol"] = symb.Str("s", "sig", "xi", "mu"), ["shiftedSymbol"] = shifted.Str("s~", "sig~", "xi", "mu"), ["shiftedSymbolAtFibreParameterOneHalf"] = atHalf.Str("s~", "sig~", "xi"),
        ["structureConstantsInLam"] = new[] { "|d xi|^2/xi^2", "<du,d xi>/xi", "|du|^2", "box_F xi/xi", "box_F u" }.Select((nm, i) => $"{nm} = {Scalar.LamStr(sc.Consts[i])}").ToArray(),
        ["frameZeroGeneralLam"] = "-(3 lam - 1)/(4 lam - 1)", ["coneExponents"] = "+-2 for every lam", ["lambdaInfinitySquared"] = "4 (4 lam - 1)/(3 lam - 1)", ["sectorEdge"] = "-1/(4 (4 lam - 1))",
        ["pointLines"] = sc.Lines,
    };
}

// =====================================================================================================================
// fermion control blocks: phase674's reduction (linked), side S
// =====================================================================================================================
var geo = new Geo();
var sig = new SpM[NM]; Parallel.For(0, NM, PO, a => sig[a] = geo.Sigma(a));
var rhoLam = new SpM[NM]; Parallel.For(0, NM, PO, m => rhoLam[m] = geo.Rho(geo.Lam[m]));
var rhoK = new SpM[6]; Parallel.For(0, 6, PO, k => rhoK[k] = geo.Rho(geo.K[k]));
var rayS = new RayOps(geo, sig, rhoLam, rhoK, 3); var rayT = new RayOps(geo, sig, rhoLam, rhoK, 0);
var sS = new SideS(geo); var blocks = sS.Blocks;
Q Dot(Q[] x, Q[] y) { Q t = Q.Zero; for (int a = 0; a < NM; a++) t += (Q)Geo.EtaF[a] * x[a] * y[a]; return t; }
{
    var opS = new Dictionary<string, SpM> { ["A"] = rayS.ANu, ["AI"] = rayS.AI, ["B"] = rayS.B, ["K0"] = rayS.K0 };
    var names = opS.Keys.ToArray(); var ad = new SpM[names.Length]; Parallel.For(0, names.Length, PO, t => ad[t] = sS.Adapt(opS[names[t]]));
    bool weightOk = true, closureOk = true;
    for (int t = 0; t < names.Length; t++) { if (!sS.PreservesWeight(ad[t])) weightOk = false; foreach (var b in blocks.Values) { b.Op[names[t]] = sS.Restrict(b, ad[t], out bool cl); if (!cl) closureOk = false; } }
    foreach (var b in blocks.Values) b.Op["Kt"] = RatMat.Lin(((Q)1, b.Op["K0"]), ((Q)(-2), b.Op["A"]), ((Q)1, b.Op["AI"]));
    var dims = blocks.Values.Select(b => b.Dim).ToArray(); int totalDim = blocks.Values.Sum(b => (b.J2 + 1) * b.Dim);
    Q nn = Dot(rayS.Nu, rayS.Nu), tt = Dot(rayS.Tr, rayS.Tr), nt = Dot(rayS.Nu, rayS.Tr); var gram = nn * tt - nt * nt;
    bool geoOk = geo.GramOk && geo.DecompositionOk && geo.MetricCompatible && geo.TorsionFree && geo.Reductive && geo.CliffordOk;
    rep.Check("A0-fermion-control-blocks-of-phase674-rebuilt-from-its-linked-reduction-code", geoOk && sS.SlotStructureOk && sS.BoostDiagonalOk && sS.HalfOdd && sS.LadderOk && sS.RaisingOk && weightOk && closureOk && dims.SequenceEqual(new[] { 104, 160, 112, 40, 8 }) && totalDim == 1920 && rayS.EquivarianceOnCovector,
        $"geometry, frame, gamma matrices, operators on the 1920 values and highest-weight spaces U_j exactly as in phase674 (its Geo.cs, Blocks.cs, Mp.cs, Tools.cs are compiled into this program; nothing is read from the exploration's tables): frame and Levi-Civita data {geoOk}; dim U_j = {string.Join(", ", dims)}; sum (2j+1) dim U_j = {totalDim}; A_nu, A_I, B, C + C_K restrict to every U_j with exact closure: {weightOk && closureOk}. K~ = C + C_K - 2 A_nu + A_I (shift s~ = s + 2, sig~ = sig - 1 of phase674). On a block: om Psi' = M Psi, M = y N + M0, N = -A_nu^-1 B, M0 = -A_nu^-1 K~, y^2 = xi.");
    // the quadratic part of the scalar symbol at lam = 1/2 is this form (second exponent of the scalar = minus that of the fermions)
    Q Cf(int es, int eg) { var c = atHalf.Coef(Scalar.SV, es).Coef(Scalar.GV, eg).Compose(new Dictionary<int, MPoly> { [Scalar.XV] = 0 }); return c.IsZero ? Q.Zero : c.T[0]; }
    Q c20 = Cf(2, 0), c11 = Cf(1, 1), c02 = Cf(0, 2), c00 = Cf(0, 0); var discQ = c11 * c11 - (Q)4 * c20 * c02; bool sameForm = c20 == nn && c11 == (Q)(-2) * nt && c02 == tt;
    rep.Check("F1-fibre-form-on-the-span-of-the-two-exponent-covectors-is-indefinite", nn == Q.F(1, 8) && tt == (Q)(-1) && nt == Q.F(-1, 4) && gram.Sign < 0 && sameForm && discQ == Q.F(3, 4) && c00 == Q.F(-1, 2),
        $"g^-1(nu,nu) = {nn}, g^-1(tr,tr) = {tt}, g^-1(nu,tr) = {nt}: Gram determinant {gram} < 0, so the fibre form restricted to span(nu, tr) - the two directions carrying the exponents s and sig - is indefinite. The quadratic part ({c20}) s~^2 + ({c11}) s~ sig~ + ({c02}) sig~^2 of the scalar symbol computed in C2 is this same form (with the scalar's second exponent equal to minus the fermions'): {sameForm}; its discriminant is {discQ} > 0. On the unitary axes s~ = i rho, sig~ = i tau the frozen relation of the scalar is xi = -({c20}) rho^2 - ({c11}) rho tau - ({c02}) tau^2 + ({c00}), an indefinite quadratic form plus a constant: it takes every real value. There is no sign-definite bound from the fibre directions.");
}

// ---- invariant forms of phase674 (its basis), symmetry types on the 1920 values, both rays
Mon? FindC(int sign)
{
    var sym = geo.G.Select(g => g.T().Same(g)).ToArray();
    foreach (var cand in new[] { Enumerable.Range(0, NM).Where(a => !sym[a]).ToArray(), Enumerable.Range(0, NM).Where(a => sym[a]).ToArray() })
    {
        var cm = Mon.Id(); foreach (int a in cand) cm = cm * geo.G[a];
        if (Enumerable.Range(0, NM).All(a => (cm * geo.G[a]).Same((geo.G[a].T() * cm).Scaled(sign)))) return cm;
    }
    return null;
}
var cP = FindC(1); var cM = FindC(-1); if (cP == null || cM == null) throw new InvalidOperationException("charge conjugation matrices not found");
var forms = new List<SpM>(); var fluxFullLines = new List<string>(); bool fluxFull = true;
if (!skip.Contains('F'))
{
    var cands = new List<SpM>();
    foreach (var cm in new[] { cP, cM })
    {
        var D = new long[(long)NV * NV]; Geo.AddBlockMon(D, 14, 14, cm, 1); cands.Add(SpM.FromDense(D, 1));
        D = new long[(long)NV * NV]; for (int a = 0; a < NM; a++) Geo.AddBlockMon(D, a, a, cm, Geo.EtaF[a]); cands.Add(SpM.FromDense(D, 1));
        D = new long[(long)NV * NV]; for (int a = 0; a < NM; a++) for (int b = 0; b < NM; b++) Geo.AddBlockMon(D, a, b, geo.Up[a].T() * cm * geo.Up[b], 1); cands.Add(SpM.FromDense(D, 1));
        D = new long[(long)NV * NV]; for (int a = 0; a < NM; a++) Geo.AddBlockMon(D, a, 14, geo.Up[a].T() * cm, 1); cands.Add(SpM.FromDense(D, 1));
        D = new long[(long)NV * NV]; for (int a = 0; a < NM; a++) Geo.AddBlockMon(D, 14, a, cm * geo.Up[a], 1); cands.Add(SpM.FromDense(D, 1));
    }
    var xb = new[] { new long[] { 1, 1, 0, 0, 0, 0, 0, 0, 0, 0 }, new long[] { 12, 0, 12, 144, 1, 0, 0, 0, 0, 0 }, new long[] { 0, 0, 0, 0, 0, -1, 1, 0, 0, 0 }, new long[] { 0, 0, 0, 0, 0, 12, 0, 12, 144, 1 } };
    forms = xb.Select(x => SpM.Lin(Enumerable.Range(0, 10).Where(k => x[k] != 0).Select(k => ((Q)x[k], cands[k])).ToArray())).ToList();
    var lines = new string[8]; var ok = new bool[8];
    Parallel.For(0, 8, PO, t =>
    {
        var G = forms[t / 2]; var ray = t % 2 == 0 ? rayS : rayT; bool sigAnti = true;
        if (t % 2 == 0) for (int a = 0; a < NM; a++) { int ty = (G * sig[a]).SymType(); if (ty != -1 && ty != 2) sigAnti = false; }
        var ga = G * ray.ANu; var gk = SpM.Lin(((Q)1, G * ray.K0), ((Q)(-2), ga), ((Q)1, G * ray.AI)); int sa = ga.SymType(), sb = (G * ray.B).SymType(), sk = gk.SymType();
        ok[t] = sigAnti && sa == -1 && sb == -1 && sk == 1;
        lines[t] = $"form {t / 2}, side {(ray.R == 3 ? "S" : "T")}: (G A_nu)^T = {sa} G A_nu, (G B)^T = {sb} G B, (G K~)^T = {sk} G K~{(t % 2 == 0 ? $"; G sigma(theta^a) antisymmetric or zero for all 14 a: {sigAnti}" : "")}";
    });
    fluxFull = ok.All(v => v); fluxFullLines = lines.ToList();
}

// ---- per-block algebra
BigInteger[,] Comb(BigInteger[,] k, BigInteger c0, BigInteger[,] b, BigInteger c1) { int n = k.GetLength(0); var r = new BigInteger[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = c0 * k[i, j] + c1 * b[i, j]; return r; }
BigInteger[,] Tp(BigInteger[,] a) { int n = a.GetLength(0); var r = new BigInteger[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = a[j, i]; return r; }
bool IsScalarInt(BigInteger[,] a, BigInteger c) { int n = a.GetLength(0); for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (a[i, j] != (i == j ? c : BigInteger.Zero)) return false; return true; }
bool SameInt(BigInteger[,] a, BigInteger[,] b) { int n = a.GetLength(0); for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) if (a[i, j] != b[i, j]) return false; return true; }
bool ZeroInt(BigInteger[,] a) { foreach (var v in a) if (!v.IsZero) return false; return true; }

/// the bivariate block polynomial R(Z, W), Z = 4 s~^2, W = 32 xi, from exact determinant polynomials at integer y
BigInteger[][] BuildR(BigInteger[,] ai, BigInteger[,] bi, BigInteger[,] ki, out bool evenS, out bool extraOk, out BigInteger[] q0, out int nodes)
{
    int n = ai.GetLength(0), m = n / 2; var q = new BigInteger[m + 2][];
    for (int y = 0; y <= m + 1; y++) q[y] = Mp.DetPoly(ai, Comb(ki, 1, bi, y), out _);
    bool ev = true; foreach (var p in q) if (!ZP.IsEven(p)) ev = false; evenS = ev; q0 = q[0]; nodes = m + 1;
    BigInteger fact = 1; for (int i = 2; i <= n; i++) fact *= i;
    var R = new BigInteger[m + 1][]; int bad = 0;
    Parallel.For(0, m + 1, PO, i =>
    {
        var v = new BigInteger[n + 1]; for (int t = 0; t <= n; t++) v[t] = q[Math.Abs(t - m)][2 * i];
        for (int k = 1; k <= n; k++) for (int t = n; t >= k; t--) v[t] -= v[t - 1];
        var pol = new BigInteger[n + 2]; int deg = -1; BigInteger fk = 1;                       // fk = n! / k!
        for (int k = n; k >= 0; k--)
        {
            BigInteger c = m - k;
            if (deg >= 0) { for (int jx = deg + 1; jx >= 1; jx--) pol[jx] = pol[jx - 1] + c * pol[jx]; pol[0] = c * pol[0]; deg++; } else deg = 0;
            pol[0] += v[k] * fk; fk *= k == 0 ? 1 : k;
        }
        for (int jx = 1; jx <= n; jx += 2) if (!pol[jx].IsZero) Interlocked.Increment(ref bad);
        BigInteger chk = 0, yp = 1, y2 = (BigInteger)(m + 1) * (m + 1); for (int k = 0; k <= m; k++) { chk += pol[2 * k] * yp; yp *= y2; }
        if (chk != fact * q[m + 1][2 * i]) Interlocked.Increment(ref bad);
        var row = new BigInteger[m + 1]; for (int k = 0; k <= m; k++) row[k] = pol[2 * k] * BigInteger.Pow(4, m - i) * BigInteger.Pow(32, m - k);
        R[i] = row;
    });
    extraOk = bad == 0; return Biv.Primitive(R);
}
(int zero, int neg, int pos, int nonReal) Cen(BigInteger[][] R, Q xi) { var c = Tl.Census(Biv.AtW(R, (Q)32 * xi)); return (c.zero, c.neg, c.pos, c.sqfDeg - c.neg - c.pos); }
BigInteger[] XToW(BigInteger[] tp) { int d = tp.Length - 1; return ZP.Primitive(tp.Select((c, k) => c * BigInteger.Pow(32, d - k)).ToArray()); }
BigInteger[] QSig(int k, BigInteger a) { BigInteger k2 = k * k, c = 32 * a * a - k2; return new[] { c * c + 128 * k2 * a * a, 2 * c, BigInteger.One }; }          // (W + 32 a^2 - k^2)^2 + 128 k^2 a^2
BigInteger[] ShiftedInS(int k, int y) { BigInteger c = (BigInteger)k * k - 32 * y * y; return ZP.Mul(new BigInteger[] { c, -4 * k, 4 }, new BigInteger[] { c, 4 * k, 4 }); }   // ((2s-k)^2 - 32 y^2)((2s+k)^2 - 32 y^2)

var sysR = new Dictionary<int, BigInteger[][]>(); var sysInts = new Dictionary<int, (BigInteger[,] a, BigInteger[,] b, BigInteger[,] k, BigInteger[,] ai)>();
var d0Table = new Dictionary<string, object>(); var blockLines = new List<string>(); var censusLines = new List<string>(); var algebraLines = new List<string>();
var shiftMult = new Dictionary<int, int[]>(); var tpMult = new Dictionary<int, (int m1, int m9)>(); var d0Real = new Dictionary<int, List<(string val, string dec, int mult, int deg)>>();
var commute = new Dictionary<int, bool>(); var nSq8 = new Dictionary<int, bool>(); var nNil = new Dictionary<int, bool>(); var m0Quarter = new Dictionary<int, bool>();
var m0Sol = new Dictionary<int, (BigInteger[,] X, BigInteger D)>(); var nSol = new Dictionary<int, (BigInteger[,] X, BigInteger D)>();
bool princAll = true; bool evenAll = true, extraAll = true, tpAgree = true, certAll = true, censusEqual = true, noNegative = true, cofactorClean = true; var explorationRoots = new List<string>(); bool rootsAgree = true;
var targets = new Dictionary<int, string[]> { [1] = new[] { "0.289785396", "0.830844043" }, [3] = new[] { "0.016972112", "0.302971859", "0.843857363" }, [5] = new[] { "0.331471277", "0.870929661" }, [7] = Array.Empty<string>(), [9] = Array.Empty<string>() };
int MultOf(List<FactorEntry> f, Q root) => f.Where(x => x.F.Length == 2 && new Q(-x.F[0], x.F[1]) == root).Sum(x => x.Mult);
Q ParseDec(string s) { var parts = s.Split('.'); return new Q(BigInteger.Parse(parts[0] + parts[1]), BigInteger.Pow(10, parts[1].Length)); }
var censusJobs = new List<(int j2, string label, Q below, Q above)>();
if (!skip.Contains('B'))
{
    foreach (var b in blocks.Values)
    {
        int n = b.Dim; var A = b.Op["A"]; var Bm = b.Op["B"]; var Kt = b.Op["Kt"]; var AIm = b.Op["AI"];
        var d = Mp.Lm(Mp.Lm(A.D, Bm.D), Mp.Lm(Kt.D, AIm.D)); var ai = A.Scaled(d); var bi = Bm.Scaled(d); var ki = Kt.Scaled(d); var aii = AIm.Scaled(d); sysInts[b.J2] = (ai, bi, ki, aii);
        Tr($"j={b.JName} start");
        var (xB, dB) = Mp.ExactSolve(ai, bi); var (xK, dK) = Mp.ExactSolve(ai, ki); m0Sol[b.J2] = (xK, dK); nSol[b.J2] = (xB, dB);
        var n2 = RatMat.MulInt(xB, xB); nSq8[b.J2] = IsScalarInt(n2, 8 * dB * dB); for (int i = 0; i < n; i++) n2[i, i] -= 8 * dB * dB; nNil[b.J2] = ZeroInt(RatMat.MulInt(n2, n2)); int rk = nSq8[b.J2] ? 0 : Mp.RankExact(n2);
        commute[b.J2] = SameInt(RatMat.MulInt(xB, xK), RatMat.MulInt(xK, xB)); m0Quarter[b.J2] = IsScalarInt(RatMat.MulInt(xK, xK), dK * dK / 4) && (dK * dK % 4).IsZero;
        var qP = Tl.Poly(A, Bm); if (qP[n].IsZero || !ZP.Same(qP, ZP.Scale(ZP.Pow(new BigInteger[] { -8, 0, 1 }, n / 2), qP[n]))) princAll = false;
        Tr("algebra done");
        var R = BuildR(ai, bi, ki, out bool evS, out bool exOk, out var qI, out int nodes); sysR[b.J2] = R; if (!evS) evenAll = false; if (!exOk) extraAll = false;
        Tr("bivariate done");
        // exponents at the cone (y = 0): rational roots in z~ = s~^2
        var expF = Roots.FactorList(ZP.Half(qI), 4, eps9, out _); string expTxt = string.Join(" ", expF.Select(f => f.F.Length == 2 ? $"(z~ - {new Q(-f.F[0], f.F[1])})^{f.Mult}" : $"[degree {f.F.Length - 1}]^{f.Mult}"));
        // exact factors B_k
        var mult = new int[5]; var cur = R;
        for (int kx = 0; kx < 5; kx++) { int k = 2 * kx + 1; while (true) { var qd = Biv.DivByShifted(cur, k); if (qd == null) break; cur = Biv.Primitive(qd); mult[kx]++; } }
        shiftMult[b.J2] = mult; var cof0 = ZP.Trim(cur[0]); if (cof0.Length == 0 || ZP.SignAt(cof0, 1) == 0 || ZP.SignAt(cof0, 9) == 0) cofactorClean = false;
        var back = cur; for (int kx = 0; kx < 5; kx++) back = Biv.Mul(back, Biv.Pow(Biv.Shifted(2 * kx + 1), mult[kx])); if (!Biv.Same(Biv.Primitive(back), R)) cofactorClean = false;
        Tr("factors done");
        // the D0 polynomial, directly and from R
        var qT = Tl.Poly(Bm, Kt); bool tpEven = ZP.IsEven(qT); var TP = ZP.Primitive(ZP.Half(qT)); if (!tpEven || !ZP.Same(XToW(TP), ZP.Primitive(R[0]))) tpAgree = false;
        var fl = Roots.FactorList(TP, 32, eps9, out bool cert); if (!cert) certAll = false;
        int m1 = MultOf(fl, Q.F(1, 32)), m9 = MultOf(fl, Q.F(9, 32)); tpMult[b.J2] = (m1, m9);
        var entries = new List<object>(); var real = new List<(string, string, int, int)>(); var parts = new List<string>(); var found = new List<Q>();
        foreach (var f in fl)
        {
            int dg = f.F.Length - 1; var e = new Dictionary<string, object> { ["degree"] = dg, ["multiplicity"] = f.Mult, ["minimalPolynomialInXi"] = Roots.PolyStr(f.F, "xi"), ["coefficientsAscending"] = f.F.Select(c => c.ToString()).ToArray(), ["irreducibilityCertificate"] = f.Cert ?? "NONE", ["realRoots"] = f.RealRoots.Select(r => r.lo == r.hi ? r.lo.ToString() : $"({r.lo}, {r.hi}] ~ {Roots.Dec(r.lo, 12)}").ToArray() };
            entries.Add(e);
            foreach (var (lo, hi) in f.RealRoots)
            {
                if (hi.Sign <= 0) noNegative = false;
                real.Add((lo == hi ? lo.ToString() : $"root of the degree-{dg} factor in ({lo}, {hi}]", Roots.Dec(lo, 12), f.Mult, dg)); if (lo != hi) found.Add(lo);
                censusJobs.Add((b.J2, lo == hi ? lo.ToString() : Roots.Dec(lo, 12) + "..", lo - eps7, hi + eps7));
            }
            parts.Add(dg == 1 ? $"({Roots.PolyStr(f.F, "xi")})^{f.Mult}" : $"[degree {dg}{(f.Cert != null ? ", irreducible" : ", NOT certified")}, {f.RealRoots.Count} real root(s){(dg <= 2 ? ": " + Roots.PolyStr(f.F, "xi") : "")}]^{f.Mult}");
        }
        real.Sort((x, y) => ParseDec(x.Item2).CompareTo(ParseDec(y.Item2))); d0Real[b.J2] = real;
        foreach (var tg in targets[b.J2]) { var tq = ParseDec(tg); bool hit = found.Any(lo => { var df = lo - tq; return (df.Sign < 0 ? -df : df) < new Q(1, 100000000); }); if (!hit) rootsAgree = false; explorationRoots.Add($"j={b.JName}: exploration {tg}: {(hit ? "reproduced" : "NOT reproduced")}"); }
        if (found.Count != targets[b.J2].Length) rootsAgree = false;
        d0Table[b.JName] = new Dictionary<string, object> { ["dimension"] = n, ["degreeInXi"] = TP.Length - 1, ["factors"] = entries, ["realFrameZeros"] = real.Select(r => $"{r.Item1} ~ {r.Item2} (multiplicity {r.Item3})").ToArray() };
        blockLines.Add($"j={b.JName} (dim {n}): exponents at the cone in z~: {expTxt} | D0 polynomial det(y B + K~) in xi, degree {TP.Length - 1}: {string.Join(" ", parts)} | exact factors B_m = ((s~ - m)^2 - 8 xi)((s~ + m)^2 - 8 xi) of R_j: multiplicities for m = 1/2, 3/2, 5/2, 7/2, 9/2: [{string.Join(", ", mult)}], cofactor of degree {cur.Length - 1} in z~");
        algebraLines.Add($"j={b.JName}: N^2 = 8 as a matrix identity: {nSq8[b.J2]}; (N^2 - 8)^2 = 0: {nNil[b.J2]}; rank(N^2 - 8) = {rk}; [N, M0] = 0: {commute[b.J2]}; M0^2 = 1/4: {m0Quarter[b.J2]}");
        Tr("d0 done");
    }
    // censuses on both sides of every real D0 value
    var cb = new (int, int, int, int)[censusJobs.Count]; var ca = new (int, int, int, int)[censusJobs.Count];
    Parallel.For(0, censusJobs.Count * 2, PO, t => { var jb = censusJobs[t / 2]; if (t % 2 == 0) cb[t / 2] = Cen(sysR[jb.j2], jb.below); else ca[t / 2] = Cen(sysR[jb.j2], jb.above); });
    for (int t = 0; t < censusJobs.Count; t++)
    {
        var jb = censusJobs[t]; bool same = cb[t] == ca[t] && cb[t].Item1 == 0; if (!same) censusEqual = false;
        censusLines.Add($"j={J(jb.j2)}, xi0 = {jb.label}: (multiplicity of z~ = 0, distinct z~ < 0, distinct z~ > 0, distinct non-real z~) at xi0 - 1e-7: {cb[t]}, at xi0 + 1e-7: {ca[t]}; equal: {same}");
    }
    Tr("census done");
    bool evenProof = true; var formLines = new List<string>(); bool fluxBlocks = true;
    if (forms.Count == 4)
    {
        foreach (int fi in new[] { 0, 2 })
        {
            var gAd = sS.Tm.T() * forms[fi] * sS.Tm;
            foreach (var b in blocks.Values)
            {
                int n = b.Dim; var g = sS.FormOn(b, gAd); var num = new BigInteger[n, n]; var l2 = b.L * b.L;
                for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { var v = g[i, j] * new Q(l2, 1); if (!v.D.IsOne) throw new InvalidOperationException("form denominator"); num[i, j] = v.N; }
                var gm = new RatMat(num, 1); var fa = gm * b.Op["A"]; var fb = gm * b.Op["B"]; var fk = gm * b.Op["Kt"]; int sa = fa.SymType(), sb = fb.SymType(), sk = fk.SymType();
                bool inv = Mp.Rank(gm.Mod(Mp.Primes[7]), n, n, Mp.Primes[7]) == n;
                // flux form W = g A_nu; om^(M0) preserves it iff M0^T W + W M0 = 0, M0 = -X/D
                var (xK, _) = m0Sol[b.J2]; var w = fa.Num; var lhs = RatMat.MulInt(Tp(xK), w); var rhs = RatMat.MulInt(w, xK); bool pres = true; for (int i = 0; i < n && pres; i++) for (int j = 0; j < n; j++) if (!(lhs[i, j] + rhs[i, j]).IsZero) { pres = false; break; }
                if (!(inv && sa == sb && (sa == 1 || sa == -1) && sk == -sa)) evenProof = false; if (!pres) fluxBlocks = false;
                formLines.Add($"form {fi}, j={b.JName}: induced form invertible: {inv}; (g A_nu)^T = {sa}, (g B)^T = {sb}, (g K~)^T = {sk}; M0^T W + W M0 = 0 with W = g A_nu: {pres}");
            }
        }
        Tr("forms on blocks done");
    }
    else { evenProof = false; fluxBlocks = false; }
    tables["blockLines"] = blockLines; tables["frameZerosAtSecondExponentZero"] = d0Table; tables["censusLines"] = censusLines; tables["blockAlgebraLines"] = algebraLines; tables["formsOnBlocks"] = formLines; tables["formsOnAllValues"] = fluxFullLines; tables["explorationRootComparison"] = explorationRoots;

    rep.Check("A1-pencil-algebra-on-the-blocks-N-squared-minus-eight-nilpotent-commutator-vanishes-only-for-nine-halves",
        nNil.Values.All(v => v) && nSq8[7] && nSq8[9] && !nSq8[1] && !nSq8[3] && !nSq8[5] && commute[9] && !commute[7] && !commute[5] && !commute[3] && !commute[1] && m0Quarter[9],
        $"N = -A_nu^-1 B and M0 = -A_nu^-1 K~ as verified rational matrices: {string.Join(" | ", algebraLines)}. So 'N^2 = 8' holds as a matrix identity on j = 7/2, 9/2 only; on j = 1/2, 3/2, 5/2 it holds for the eigenvalues (N^2 - 8 is nilpotent and not zero: Jordan blocks, as in phase674 C5). [N, M0] = 0 on j = 9/2 only.");
    rep.Check("A2-bivariate-block-polynomials-exact-and-even-in-both-variables", evenAll && extraAll && evenProof && tpAgree,
        $"P_j(s~, y) = det(s~ A_nu + y B + K~) (sig~ = 0) as exact integer polynomials in s~ at the integer nodes y = 0..m_j/2 + 1: even in s~ at every node: {evenAll}. Forms 0 and 2 of phase674 induce invertible forms g on every U_j with g A_nu, g B of one symmetry type and g K~ of the opposite type: {evenProof}; hence P_j(s, y) = P_j(-s, -y) identically [proved: transpose], and with evenness in s~ at the nodes, P_j(s, y) - P_j(s, -y) (odd in y, degree below m_j) vanishes at m_j + 3 points: P_j is even in y [proved]. Then interpolation on the symmetric nodes -m_j/2..m_j/2 (m_j + 1 points, degree at most m_j) is exact; self-test at the extra node m_j/2 + 1 and vanishing of every odd coefficient: {extraAll}. R_j(z~ = s~^2, xi) at z~ = 0 equals the D0 polynomial det(y B + K~) computed independently: {tpAgree}. [upgrade: the exploration tested evenness in y at one point]");
    bool multOk = shiftMult[1].SequenceEqual(new[] { 2, 0, 0, 0, 0 }) && shiftMult[3].SequenceEqual(new[] { 4, 2, 0, 0, 0 }) && shiftMult[5].SequenceEqual(new[] { 4, 0, 0, 0, 0 }) && shiftMult[7].SequenceEqual(new[] { 2, 0, 0, 0, 0 }) && shiftMult[9].SequenceEqual(new[] { 2, 0, 0, 0, 0 });
    bool tpOk = tpMult[1] == (4, 0) && tpMult[3] == (8, 4) && tpMult[5] == (8, 0) && tpMult[7] == (4, 0) && tpMult[9] == (4, 0);
    bool r9Whole = sysR[9].Length - 1 == 4 && Biv.Same(Biv.Primitive(Biv.Pow(Biv.Shifted(1), 2)), sysR[9]);
    rep.Check("B5a-one-over-32-and-nine-over-32-sit-in-exact-factors-with-real-exponents-crossing-zero", multOk && tpOk && cofactorClean && r9Whole,
        $"exact division of R_j by B_m = ((s~ - m)^2 - 8 xi)((s~ + m)^2 - 8 xi): multiplicities (m = 1/2, 3/2, 5/2, 7/2, 9/2): {string.Join("; ", shiftMult.Select(kv => $"j={J(kv.Key)}: [{string.Join(", ", kv.Value)}]"))}: {multOk}. Multiplicities of xi = 1/32 and 9/32 in the D0 polynomial: {string.Join("; ", tpMult.Select(kv => $"j={J(kv.Key)}: {kv.Value.m1}, {kv.Value.m9}"))}: {tpOk}, twice those of B_(1/2), B_(3/2); the cofactor (re-multiplied to R_j exactly) no longer vanishes at (z~, xi) = (0, 1/32) or (0, 9/32): {cofactorClean}. So on every block the values 1/32 and 9/32 come ONLY from the local exponents s~ = +-m +- sqrt(8 xi), m = 1/2, 3/2: REAL for every xi > 0, one of them passing through zero at xi = m^2/8. No pair of exponents meets there; nothing changes type. On j = 9/2, R = B_(1/2)^2 is the whole polynomial: {r9Whole}.");
    rep.Check("B5b-exact-censuses-on-both-sides-of-every-frame-zero-show-no-change-of-root-type", censusEqual && censusJobs.Count == 13,
        $"Sturm counts for R_j(., xi) at rational xi 1e-7 below and above each of the {censusJobs.Count} real D0 values of the five blocks (for the algebraic ones: below and above the isolating interval): {string.Join(" | ", censusLines)}. Equal on both sides in every case: {censusEqual}. A D0 value is not a D2 value. [exact at the two rational points of each pair]");
    var want = new Dictionary<int, (int deg, int mult)[]> { [1] = new[] { (1, 4), (10, 4), (10, 4) }, [3] = new[] { (7, 4), (1, 8), (1, 4), (10, 4), (10, 4) }, [5] = new[] { (1, 8), (10, 4), (10, 4) }, [7] = new[] { (1, 4) }, [9] = new[] { (1, 4) } };
    bool listOk = want.All(kv => d0Real[kv.Key].Select(r => (r.deg, r.mult)).SequenceEqual(kv.Value));
    rep.Check("D1-frame-zeros-of-the-fermion-blocks-at-second-exponent-zero", listOk && certAll && noNegative && rootsAgree,
        $"real roots of the D0 polynomial det(y B + K~) (sig~ = 0, homogeneous half-density frame), in increasing order, as (value, multiplicity): {string.Join(" || ", d0Real.Select(kv => $"j={J(kv.Key)}: " + string.Join(", ", kv.Value.Select(r => $"{(r.deg == 1 ? r.val : r.dec + ".. (degree " + r.deg + ")")} ({r.mult})"))))}. Structure as expected: {listOk}; every factor certified irreducible over the rationals (degree patterns modulo primes): {certAll}; none negative: {noNegative}; the exploration's seven decimal values are reproduced to 1e-8: {rootsAgree}. Minimal polynomials and isolating intervals are in the table 'frameZerosAtSecondExponentZero'. These are frame numbers (zeros of the frozen matrix in one frame at sig~ = 0), NOT thresholds and not invariants. {string.Join(" || ", blockLines)}");
    rep.Check("B4c-flux-form-is-preserved-by-the-change-of-frame-om-to-the-M0", fluxFull && fluxBlocks,
        $"EXACT CHECK of what the exploration inferred. On the 1920 values, for the four forms G of phase674's family and both rays: {string.Join(" | ", fluxFullLines)}: {fluxFull}. With W = G A_nu (antisymmetric) and G K~ symmetric: W M0 = -G K~ and M0^T W = +(G K~)^T = G K~, so M0^T W + W M0 = 0 [algebra]: M0 lies in the Lie algebra of the group preserving the flux form, and S = om^(M0) = exp(M0 log om) satisfies S^T W S = W for every om > 0. (That W is a flux form at all, i.e. that Psi_1^T W Psi_2 is constant along the ray for a solution at y against a solution at -y, is M(y)^T W + W M(-y) = 0, which follows from the same three symmetry types [algebra].) Directly on the blocks with the induced forms (M0 as a verified rational matrix): {string.Join(" | ", formLines)}: {fluxBlocks}. OUTCOME: the transformation Psi = om^(M0) Phi DOES preserve the flux form, exactly, on all values, both rays, all four forms. What it does NOT preserve is the shape of the system: see B4a.");
}

// =====================================================================================================================
// B4a. the change of frame om^(M0): algebra, and an exact instance on a block where N and M0 do not commute
// =====================================================================================================================
if (!skip.Contains('B'))
{
    var b = blocks[7]; int n = b.Dim; var (xK, dK) = m0Sol[7]; var (xB, dB) = nSol[7];
    var M0 = new Q[n, n]; var Nq = new Q[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { M0[i, j] = new Q(-xK[i, j], dK); Nq[i, j] = new Q(-xB[i, j], dB); }
    var lams = new[] { Q.F(-5, 2), Q.F(-1, 2), Q.F(1, 2), Q.F(5, 2) }; var id = new Q[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) id[i, j] = i == j ? Q.One : Q.Zero;
    Q[,] Shift(Q l) { var r = (Q[,])M0.Clone(); for (int i = 0; i < n; i++) r[i, i] -= l; return r; }
    Q[,] Scal(Q[,] a, Q c) { var r = new Q[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = a[i, j] * c; return r; }
    Q[,] AddM(Q[,] a, Q[,] c) { var r = new Q[n, n]; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) r[i, j] = a[i, j] + c[i, j]; return r; }
    var proj = new Q[4][,];
    for (int a = 0; a < 4; a++) { var p = id; Q den = Q.One; for (int c = 0; c < 4; c++) if (c != a) { p = Lin.Mul(p, Shift(lams[c])); den *= lams[a] - lams[c]; } proj[a] = Scal(p, Q.One / den); }
    bool semis = Lin.IsZero(Lin.Mul(proj[0], Shift(lams[0]))) && Enumerable.Range(0, 4).All(a => Lin.IsZero(Lin.Mul(Shift(lams[a]), proj[a])));
    bool idem = true; var sum = Scal(id, Q.Zero); var spec = Scal(id, Q.Zero);
    for (int a = 0; a < 4; a++) { sum = AddM(sum, proj[a]); spec = AddM(spec, Scal(proj[a], lams[a])); for (int c = 0; c < 4; c++) { var pp = Lin.Mul(proj[a], proj[c]); if (!(a == c ? Lin.IsZero(Lin.Sub(pp, proj[a])) : Lin.IsZero(pp))) idem = false; } }
    bool resolve = Lin.IsZero(Lin.Sub(sum, id)) && Lin.IsZero(Lin.Sub(spec, M0)); var ranks = proj.Select(p => (int)Lin.Tr(p).N).ToArray();
    // N(om) = om^(-M0) N om^(M0) = sum over (a, c) of om^(lam_c - lam_a) P_a N P_c: which powers occur
    var powers = new SortedDictionary<int, int>(); var pieces = new Q[4, 4][,];
    for (int a = 0; a < 4; a++) for (int c = 0; c < 4; c++) { pieces[a, c] = Lin.Mul(Lin.Mul(proj[a], Nq), proj[c]); if (!Lin.IsZero(pieces[a, c])) { int pw = (int)(lams[c] - lams[a]).N; powers[pw] = powers.GetValueOrDefault(pw) + 1; } }
    // the instance om = 4: S = sum 4^lam P_lam is rational (4^(1/2) = 2)
    Q P2(Q l) => ((Q)2).Pow((int)((Q)2 * l).N);
    var S4 = Scal(id, Q.Zero); var S4i = Scal(id, Q.Zero); for (int a = 0; a < 4; a++) { S4 = AddM(S4, Scal(proj[a], P2(lams[a]))); S4i = AddM(S4i, Scal(proj[a], P2(-lams[a]))); }
    var N4 = Lin.Mul(Lin.Mul(S4i, Nq), S4); var N4sq = Lin.Mul(N4, N4); bool n4 = Lin.IsZero(Lin.Sub(Lin.Mul(S4i, S4), id)) && Lin.IsZero(Lin.Sub(N4sq, Scal(id, 8))) && !Lin.IsZero(Lin.Sub(N4, Nq));
    // transformed matrix at om = 4: S^-1 (y N + M0) S - M0 (om S' = M0 S) equals y N(4): the M0 part cancels exactly
    bool cancel = Lin.IsZero(Lin.Sub(Lin.Mul(Lin.Mul(S4i, M0), S4), M0));
    rep.Check("B4a-change-of-frame-om-to-the-M0-removes-every-frame-zero-and-every-change-of-root-type", princAll && semis && idem && resolve && n4 && cancel && ranks.SequenceEqual(new[] { 16, 4, 4, 16 }) && powers.Keys.Any(k => k != 0),
        $"[proved, algebra] Psi = S Phi with S = om^(M0) = exp(M0 log om): S commutes with M0 and om S' = M0 S, so M -> S^-1 (y N + M0) S - om S^-1 S' = y N(om), N(om) = om^(-M0) N om^(M0), SIMILAR to N for every om > 0. Its characteristic polynomial is that of y N: det(s - y N(om)) = (s^2 - 8 xi)^(m_j/2) (principal part: det(s A_nu + y B) = det(A_nu)(s^2 - 8 y^2)^(m_j/2) recomputed here as an exact identity on every block: {princAll}). All local exponents of the transformed frozen matrix are +-sqrt(8 xi) for EVERY xi != 0: it has no zero eigenvalue and no change of root type at any finite xi != 0. No D0 value and no D2 value survives, on any block of this pencil type, for any K~. [exact instance, j = 7/2, where [N, M0] != 0] M0 is semisimple with spectrum -5/2, -1/2, 1/2, 5/2 (rational spectral projectors of ranks {string.Join(", ", ranks)}; product of the four factors vanishes: {semis}; orthogonal idempotents: {idem}; resolve 1 and M0: {resolve}); N(om) = sum of om^(lam_c - lam_a) P_a N P_c with non-zero pieces at the powers of om {{{string.Join(", ", powers.Keys)}}}; at om = 4 (S rational): N(4)^2 = 8 exactly and N(4) != N: {n4}; S^-1 M0 S - M0 = 0: {cancel}. CAVEAT (ours, not in the exploration): where [N, M0] != 0 the transformed coefficient carries the powers listed (negative ones included; on j = 1/2, 3/2, 5/2 irrational and complex powers), so the transformed system is no longer of the first kind at the cone IN APPEARANCE. The transformation has moderate growth at both ends and maps solutions to solutions one to one, so every property of solutions is kept; the frame zeros are not such a property. On the commuting blocks (j = 9/2, plain spinor) N(om) = N and the transformed system has constant coefficients.");
    tables["changeOfFrameInstance"] = new Dictionary<string, object> { ["block"] = "7/2", ["spectrumOfM0"] = lams.Select(l => l.ToString()).ToArray(), ["projectorRanks"] = ranks, ["powersOfOmegaInTransformedN"] = powers.Keys.ToArray() };
}

// =====================================================================================================================
// plain-spinor control
// =====================================================================================================================
var spinorD0 = new List<string>(); BigInteger[,]? spA = null, spB = null, spK = null, spAI = null;
if (!skip.Contains('P'))
{
    var sp = new SpinorControl(geo, 3); var A = sp.A; var AI = sp.AI; var Bm = sp.B; var K0 = sp.K0;
    bool stab = sp.Stab.All(s => new[] { A, AI, Bm, K0 }.All(x => (s * x).Same(x * s)));
    var a2 = SpinorControl.ScalarOf(A * A); var i2 = SpinorControl.ScalarOf(AI * AI); var b2 = SpinorControl.ScalarOf(Bm * Bm); var ac = SpinorControl.ScalarOf(RatMat.Lin(((Q)1, A * AI), ((Q)1, AI * A))); bool ab = RatMat.Lin(((Q)1, A * Bm), ((Q)1, Bm * A)).IsZero;
    Q g11 = SpinorControl.Trace(A * A), g12 = SpinorControl.Trace(A * AI), g22 = SpinorControl.Trace(AI * AI), t1 = SpinorControl.Trace(A * K0), t2 = SpinorControl.Trace(AI * K0); var dt = g11 * g22 - g12 * g12;
    Q al = (t1 * g22 - t2 * g12) / dt, be = (g11 * t2 - g12 * t1) / dt;
    var Kt = RatMat.Lin(((Q)1, K0), (-al, A), (-be, AI));
    var qI = Tl.Poly(A, Kt); var qT = Tl.Poly(Bm, Kt); bool evI = ZP.IsEven(qI), evT = ZP.IsEven(qT);
    var fI = Roots.FactorList(ZP.Half(qI), 4, eps9, out _); var fT = Roots.FactorList(ZP.Half(qT), 32, eps9, out _);
    string Fs(List<FactorEntry> f, string v) => string.Join(" ", f.Select(x => x.F.Length == 2 ? $"({v} - {new Q(-x.F[0], x.F[1])})^{x.Mult}" : $"[degree {x.F.Length - 1}]^{x.Mult}"));
    bool expOk = fI.Count == 2 && fI.All(x => x.F.Length == 2) && MultOf(fI, Q.F(1, 4)) == 48 && MultOf(fI, Q.F(9, 4)) == 16;
    bool d0Ok = fT.Count == 2 && fT.All(x => x.F.Length == 2) && MultOf(fT, Q.F(1, 32)) == 48 && MultOf(fT, Q.F(9, 32)) == 16;
    rep.Check("P1-plain-spinor-control-reduction-shift-exponents-and-frame-zeros", stab && a2 == Q.F(1, 8) && i2 == (Q)(-1) && b2 == (Q)(-1) && ac == Q.F(-1, 2) && ab && al == (Q)2 && be == (Q)(-1) && evI && evT && expOk && d0Ok,
        $"D = sum_a gamma^a (X_a + s(Lambda(f_a))) on the 128 spinor components, reduced on the ray along the third space axis like the fermionic operator (all little-group spins together): A_nu, A_I, B, C_D + C_K commute with the three stabiliser generators: {stab}; A_nu^2 = {a2}, A_I^2 = {i2}, B^2 = {b2}, A_nu A_I + A_I A_nu = {ac}, A_nu B + B A_nu = 0: {ab}. Clifford-trace projection of C_D + C_K on span(A_nu, A_I): {al} A_nu + ({be}) A_I, i.e. the shift s~ = s + 2, sig~ = sig - 1 of the fermion blocks. det(s~ A_nu + K~) even in s~: {evI}: exponents at the cone in z~ = s~^2: {Fs(fI, "z~")}; det(y B + K~) even in y: {evT}: D0 polynomial in xi: {Fs(fT, "xi")}. Frame zeros of the plain spinor: 1/32 (48) and 9/32 (16), nothing else. Ratio 9 = (3/2 : 1/2)^2.");
    spinorD0.Add("1/32 (multiplicity 48)"); spinorD0.Add("9/32 (multiplicity 16)");
    // commuting structure: N = -8 A B, M0 = -8 A K~ (A^-1 = 8 A)
    var Nm = RatMat.Lin(((Q)(-8), A * Bm)); var M0 = RatMat.Lin(((Q)(-8), A * Kt)); bool com = (Nm * M0).Same(M0 * Nm); var n2 = SpinorControl.ScalarOf(Nm * Nm);
    var m2 = M0 * M0; var minPoly = RatMat.Lin(((Q)1, m2), (Q.F(-1, 4), sp.One)) * RatMat.Lin(((Q)1, m2), (Q.F(-9, 4), sp.One));
    var d = Mp.Lm(Mp.Lm(A.D, Bm.D), Mp.Lm(Kt.D, AI.D)); spA = A.Scaled(d); spB = Bm.Scaled(d); spK = Kt.Scaled(d); spAI = AI.Scaled(d);
    bool closed = true; var want0 = ZP.Primitive(ZP.Mul(ZP.Pow(ShiftedInS(1, 0), 24), ZP.Pow(ShiftedInS(3, 0), 8)));
    if (!ZP.Same(ZP.Primitive(qI), want0)) closed = false;
    foreach (int y in new[] { 1, 2, 3 }) { var q = Mp.DetPoly(spA, Comb(spK, 1, spB, y), out _); var want = ZP.Mul(ZP.Pow(ShiftedInS(1, y), 24), ZP.Pow(ShiftedInS(3, y), 8)); if (!ZP.Same(ZP.Primitive(q), ZP.Primitive(want))) closed = false; }
    // flux form of the spinor
    var fl = new List<string>(); bool fluxSp = false;
    foreach (var (nm, cm) in new[] { ("C+", cP), ("C-", cM) }) { var G = SpinorControl.FromMon(cm); int sa = (G * A).SymType(), sb = (G * Bm).SymType(), sk = (G * Kt).SymType(); if ((sa == 1 || sa == -1) && sk == -sa) fluxSp = true; fl.Add($"{nm}: (G A_nu)^T = {sa}, (G B)^T = {sb}, (G K~)^T = {sk}"); }
    rep.Check("B5c-commuting-blocks-have-elementary-solutions-with-no-change-of-character-anywhere", com && n2 == (Q)8 && minPoly.IsZero && closed && commute.GetValueOrDefault(9) && m0Quarter.GetValueOrDefault(9) && nSq8.GetValueOrDefault(9) && fluxSp,
        $"plain spinor: [N, M0] = 0: {com}; N^2 = {n2}; (M0^2 - 1/4)(M0^2 - 9/4) = 0: {minPoly.IsZero} (M0 semisimple, spectrum +-1/2 with multiplicity 48 each and +-3/2 with 16 each, from the exponent polynomial). Fermion block j = 9/2: [N, M0] = 0: {commute.GetValueOrDefault(9)}, N^2 = 8: {nSq8.GetValueOrDefault(9)}, M0^2 = 1/4: {m0Quarter.GetValueOrDefault(9)}. [proved] With N and M0 commuting and semisimple, om^(M0) exp(y N) is a fundamental matrix of om Psi' = (y N + M0) Psi with y = +-om (xi > 0) or y = +-i om (xi < 0): every solution is a combination of om^(+-m) e^(+-sqrt(8) y) v, m = 1/2 (and 3/2 for the spinor): purely exponential times a power on xi > 0, purely oscillatory times a power on xi < 0; no change of character at any finite xi. The joint multiplicities of (m, +-sqrt 8) are equal because tr(P_m N) is rational, so P(s~, y) = prod_m ((s~ - m)^2 - 8 xi)^(mult(m)/2); for the spinor B_(1/2)^24 B_(3/2)^8, confirmed as exact polynomial identities in s~ at y = 0, 1, 2, 3: {closed}. A D0 value xi = m^2/8 is the stationary point of the amplitude om^(-m) e^(sqrt(8) om) (om = m/sqrt 8) in this one frame: 1/32 = (1/2)^2/8, 9/32 = (3/2)^2/8, i.e. (cone exponent)^2 / lambda_infinity^2. Flux form of the spinor (charge-conjugation forms): {string.Join("; ", fl)}; opposite types for G A_nu and G K~ for at least one: {fluxSp}, so om^(M0) preserves that flux form here too, and the transformed system is Phi' = +-N Phi with constant coefficients.");
}

// =====================================================================================================================
// B2 / B3. dependence on the second exponent; scalar changes of frame
// =====================================================================================================================
if (!skip.Contains('B') && !skip.Contains('S'))
{
    var lines = new List<string>(); bool allOk = true; var minMult = new Dictionary<int, int>(); var realCounts = new List<string>(); bool noRealForRealSigma = true;
    var systems = new[] { 9, 7, 5, 3, 1 }.Select(j => (j2: j, sysInts[j].a, sysInts[j].b, sysInts[j].k, sysInts[j].ai)).ToList();
    if (spA != null) systems.Add((0, spA, spB!, spK!, spAI!));
    foreach (var (j2, a, b, k, aii) in systems)
    {
        int n = a.GetLength(0); int mn1 = int.MaxValue, mn3 = int.MaxValue; bool even = true, whole = true;
        for (int av = 0; av <= n; av++)
        {
            var q = Mp.DetPoly(b, Comb(k, 1, aii, av), out _); if (!ZP.IsEven(q)) { even = false; break; }
            var tw = XToW(ZP.Primitive(ZP.Half(q))); var (m1, rest) = ZP.DivideOut(tw, QSig(1, av)); var (m3, rest3) = ZP.DivideOut(rest, QSig(3, av));
            mn1 = Math.Min(mn1, m1); mn3 = Math.Min(mn3, m3); if (ZP.Trim(rest3).Length > 1) whole = false;
        }
        minMult[j2] = mn1; bool ok = even && (j2 == 0 ? mn1 == 24 && mn3 == 8 && whole : mn1 == tpMult[j2].m1 / 2 && mn3 == tpMult[j2].m9 / 2 && (j2 != 9 || whole)); if (!ok) allOk = false;
        lines.Add($"{(j2 == 0 ? "plain spinor" : "j=" + J(j2))} (dim {n}): det(sig~ A_I + y B + K~) even in y at sig~ = 0..{n}: {even}; q_(1/2)(xi; sig~) divides it with multiplicity at least {mn1} at each of these {n + 1} values, q_(3/2) with multiplicity at least {mn3}{(whole ? "; nothing else is left (the product is the whole polynomial)" : "")}");
        // real sig~: number of real D0 values at sig~ = 1/10 and 1/2
        foreach (var (num, den) in new[] { (1, 10), (1, 2) })
        {
            var q = Mp.DetPoly(Comb(b, den, b, 0), Comb(k, den, aii, num), out _); var cen = Tl.Census(ZP.Primitive(ZP.Half(q))); if (!ZP.IsEven(q) || cen.neg + cen.pos + cen.zero != 0) noRealForRealSigma = false;
            realCounts.Add($"{(j2 == 0 ? "plain spinor" : "j=" + J(j2))}, sig~ = {num}/{den}: {cen.neg + cen.pos + cen.zero} real D0 values");
        }
        Tr($"sigma dependence {j2} done");
    }
    // hand identities for the quadratic
    MPoly X = xV, sg = gV, tau = tauV;
    var q12 = ((Q)32 * X + (Q)32 * sg * sg - 1) * ((Q)32 * X + (Q)32 * sg * sg - 1) + (Q)128 * sg * sg;
    bool expl = q12.Same((Q)1024 * X * X + ((Q)2048 * sg * sg - 64) * X + (Q)1024 * sg * sg * sg * sg + (Q)64 * sg * sg + 1);
    // roots 1/32 - sig^2 +- i sqrt(2) sig/4: with w^2 = -2, (32 X + 32 sig^2 - 1)^2 + 128 sig^2 at 32 X + 32 sig^2 - 1 = 8 w sig gives 64 w^2 sig^2 + 128 sig^2 = 0
    bool rootId = ((Q)64 * (Q)(-2) + (Q)128).IsZero;
    // sig = i tau: (32 X - 32 tau^2 - 1)^2 - 128 tau^2 = 1024 [ (X - tau^2 - 1/32)^2 - tau^2/8 ]; roots X = (tau +- 1/(4 sqrt 2))^2 since (tau^2 + 1/32 - X)^2 = tau^2/8 and 2 tau /(4 sqrt 2) = tau / sqrt 8
    var qTau = ((Q)32 * X - (Q)32 * tau * tau - 1) * ((Q)32 * X - (Q)32 * tau * tau - 1) - (Q)128 * tau * tau;
    var disc = ((Q)2048 * tau * tau + 64) * ((Q)2048 * tau * tau + 64) - (Q)4096 * ((Q)1024 * tau * tau * tau * tau - (Q)64 * tau * tau + 1);
    bool tauOk = qTau.Same((Q)1024 * X * X - ((Q)2048 * tau * tau + 64) * X + (Q)1024 * tau * tau * tau * tau - (Q)64 * tau * tau + 1) && disc.Same((Q)524288 * tau * tau);
    rep.Check("B2-frame-zeros-are-curves-in-the-second-exponent", allOk && expl && rootId && tauOk && noRealForRealSigma,
        $"q_m(xi; sig~) = (xi + sig~^2 - m^2/8)^2 + m^2 sig~^2/2, in integers for m = 1/2: (32 xi + 32 sig~^2 - 1)^2 + 128 sig~^2 = 1024 xi^2 + (2048 sig~^2 - 64) xi + 1024 sig~^4 + 64 sig~^2 + 1: {expl}; its roots are xi0 = 1/32 - sig~^2 +- i sqrt(2) sig~/4 (substitution with w^2 = -2: {rootId}): not real for real sig~ != 0. For sig~ = i tau: (32 xi - 32 tau^2 - 1)^2 - 128 tau^2, discriminant 524288 tau^2 >= 0: {tauOk}, roots xi0 = (tau +- 1/(4 sqrt 2))^2, real, non-negative, sweeping [0, infinity) as tau runs over the reals; for general m: (tau +- m/sqrt 8)^2. EXACT DIVISIBILITY of the sig~-dependent D0 polynomial det(sig~ A_I + y B + K~) by q_m, tested at dim + 1 integer values of sig~ (the remainder of the division by a power of q_m in Q[sig~][xi] has degree at most dim in sig~, so this proves divisibility as polynomials in (sig~, xi), hence for complex sig~): {string.Join(" | ", lines)}. The multiplicity of q_(1/2) (and of q_(3/2) on j = 3/2) is half the multiplicity of xi = 1/32 (9/32) at sig~ = 0, where q_m is the square (xi - m^2/8)^2: the WHOLE factor carrying 1/32 (9/32) moves with the second exponent, on all five blocks and on the plain spinor; on j = 9/2 and the spinor nothing else is there. Real sig~ (exact Sturm counts of the whole D0 polynomial): {string.Join("; ", realCounts)}: no real D0 value at all: {noRealForRealSigma}. Scalar (C4): xi0 = tau^2 - 1/2. [upgrade: the exploration had the curve exactly on j = 9/2, at sampled tau on j = 7/2, 1/2 and the spinor, and nothing on j = 3/2, 5/2]");
    tables["secondExponentLines"] = lines; tables["realSecondExponentCounts"] = realCounts;
    // B3: scalar changes of frame
    var cV = MPoly.V(6); var Wv = MPoly.V(7); var Zc = (Q)4 * cV * cV;
    var b1 = (Zc + 1 - Wv) * (Zc + 1 - Wv) - (Q)4 * Zc; bool shiftOk = b1.Same((Wv - ((Q)2 * cV - 1) * ((Q)2 * cV - 1)) * (Wv - ((Q)2 * cV + 1) * ((Q)2 * cV + 1)));
    rep.Check("B3-scalar-changes-of-frame-move-the-frame-zeros", shiftOk,
        $"(a) Psi = om^c Phi shifts s~ by c. On j = 9/2, R = B_(1/2)^2 (B5a), and B_(1/2) at s~ = c is (W - (2c - 1)^2)(W - (2c + 1)^2)/16 with W = 32 xi: {shiftOk}: the frame zeros become xi0 = (2c +- 1)^2/32, any non-negative number. Real c changes the flux normalisation; it is excluded only by that convention. (b) A pure phase om^(2 i tau) keeps the modulus of the unknown, hence any normalisation of half-density type, and in the scalar at sig~ = i tau turns xi0 = tau^2 - 1/2 into (3/2) tau^2 - 1/2 (C4). So frame zeros are not invariant under scalar changes of frame either.");
}

// =====================================================================================================================
// D2 change points (changes of root type of the frozen exponents), bracketed by exact censuses
// =====================================================================================================================
if (!skip.Contains('B') && !skip.Contains('D'))
{
    var width = new Q(1, 100000000); var d2Table = new Dictionary<string, object>(); var d2Lines = new List<string>(); int calls = 0; bool noneAtD0 = true, hitsOk = true; var counts = new Dictionary<int, int>();
    var grid0 = new[] { "1/1000", "7/1000", "1/50", "3/100", "63/2000", "1/20", "1/8", "1/4", "2/7", "1/2", "13/20", "7/10", "17/20", "1", "2" }.Select(s => { var p = s.Split('/'); return new Q(BigInteger.Parse(p[0]), p.Length > 1 ? BigInteger.Parse(p[1]) : 1); }).ToArray();
    var explD2 = new Dictionary<int, string[]> { [1] = new[] { "0.005076", "0.030921", "0.254252", "0.679214" }, [5] = new[] { "0.027470", "0.052577", "0.646024" } };
    foreach (int j2 in new[] { 1, 3, 5, 7, 9 })
    {
        var R = sysR[j2]; var raw = new (int, int, int, int)[grid0.Length]; Parallel.For(0, grid0.Length, PO, i => raw[i] = Cen(R, grid0[i])); calls += grid0.Length;
        int generic = raw.Max(c => c.Item2 + c.Item3 + c.Item4); int moved = 0;
        // a point where two exponent curves merely cross (or where z~ = 0 is a root) has fewer distinct non-zero roots; such a point is moved slightly
        (Q x, (int, int, int, int) c) Generic(Q x, Q step)
        {
            for (int t = 0; t < 12; t++) { var c = Cen(R, x); Interlocked.Increment(ref calls); if (c.zero == 0 && c.neg + c.pos + c.nonReal == generic) return (x, c); Interlocked.Increment(ref moved); x += step; }
            throw new InvalidOperationException("no generic point found");
        }
        var pts = new (Q x, (int, int, int, int) c)[grid0.Length]; Parallel.For(0, grid0.Length, PO, i => pts[i] = Generic(grid0[i], new Q(1, 1000003)));
        var open = new List<(Q lo, (int, int, int, int) cl, Q hi, (int, int, int, int) ch)>(); for (int i = 0; i + 1 < pts.Length; i++) if (pts[i].c != pts[i + 1].c) open.Add((pts[i].x, pts[i].c, pts[i + 1].x, pts[i + 1].c));
        var brackets = new List<(Q lo, Q hi, (int, int, int, int) cl, (int, int, int, int) ch)>();
        while (open.Count > 0)
        {
            var todo = open.Where(o => !(o.hi - o.lo < width)).ToArray(); foreach (var o in open.Where(o => o.hi - o.lo < width)) brackets.Add((o.lo, o.hi, o.cl, o.ch));
            var mids = new (Q x, (int, int, int, int) c)[todo.Length]; Parallel.For(0, todo.Length, PO, i => mids[i] = Generic((todo[i].lo + todo[i].hi) * Q.F(1, 2), (todo[i].hi - todo[i].lo) * Q.F(1, 97)));
            open = new();
            for (int i = 0; i < todo.Length; i++) { if (mids[i].c != todo[i].cl) open.Add((todo[i].lo, todo[i].cl, mids[i].x, mids[i].c)); if (mids[i].c != todo[i].ch) open.Add((mids[i].x, mids[i].c, todo[i].hi, todo[i].ch)); }
        }
        brackets.Sort((a, b) => a.lo.CompareTo(b.lo)); counts[j2] = brackets.Count;
        var bl = brackets.Select(b => $"({b.lo}, {b.hi}) ~ {Roots.Dec(b.lo, 8)}: {b.cl} -> {b.ch}").ToArray(); d2Table[J(j2)] = bl;
        string hitTxt = "";
        if (explD2.TryGetValue(j2, out var ex)) { var hits = ex.Select(e => brackets.Any(b => { var t = ParseDec(e); return b.lo - Q.F(1, 100000) < t && t < b.hi + Q.F(1, 100000); })).ToArray(); if (!hits.All(h => h)) hitsOk = false; hitTxt = $"; the exploration's positions ({string.Join(", ", ex)}) lie within 1e-5 of brackets found here: [{string.Join(", ", hits)}]"; }
        foreach (var b in brackets) foreach (var r in d0Real[j2]) { var v = ParseDec(r.dec); if (b.lo - eps7 < v && v < b.hi + eps7) noneAtD0 = false; }
        d2Lines.Add($"j={J(j2)}: generic number of distinct z~: {generic}; census (multiplicity of z~ = 0, distinct z~ < 0, distinct z~ > 0, distinct non-real z~) on the grid: {string.Join("; ", pts.Select(g => $"{Roots.Dec(g.x, 4)}: {g.c}"))}; points moved off a non-generic position: {moved}; {brackets.Count} brackets: {string.Join(" | ", brackets.Select(b => $"{Roots.Dec(b.lo, 8)}..: {b.cl} -> {b.ch}"))}{hitTxt}");
        Tr($"D2 scan {j2} done");
    }
    rep.Check("D2-changes-of-root-type-are-elsewhere-bracketed-not-located", hitsOk && noneAtD0 && counts[1] == 6 && counts[3] == 9 && counts[5] == 6 && counts[7] == 0 && counts[9] == 0,
        $"[BRACKETED: each bracket has width below 1e-8 and is certified by exact Sturm censuses at its two rational ends; positions are NOT exact algebraic numbers] xi in [1/1000, 2], bisection of every grid cell with different censuses ({calls} censuses in all): {string.Join(" || ", d2Lines)}. Numbers of brackets 6, 9, 6, 0, 0 (asserted against drift; these are the counts found by the port's second run, not expectations fixed in advance; the exploration followed four on j = 1/2 and three on j = 5/2). No bracket lies within 1e-7 of a D0 value of its block: {noneAtD0}. NOT located exactly: a change of root type is a root of the discriminant in z~ of a factor of R_j (degree in xi of several hundred), and a certified isolation of its roots is not cheap; changes that compensate inside one grid cell, and changes outside [1/1000, 2], would not be seen. All of them are removed by the change of frame of B4a. Exact rational end points are in the table 'rootTypeChangeBrackets'.");
    tables["rootTypeChangeBrackets"] = d2Table; tables["rootTypeChangeBracketCounts"] = counts.ToDictionary(kv => J(kv.Key), kv => kv.Value);
}

// =====================================================================================================================
// definitions, transformation rules, section observer, verdict, output
// =====================================================================================================================
{
    Q r1 = Q.F(9, 32) / Q.F(1, 32), r2 = Q.F(1, 32) / Q.F(1, 2); Q c1 = Q.F(1, 2), c3 = Q.F(3, 2), cs = 2, l2 = 8;
    bool ok = r1 == (c3 / c1) * (c3 / c1) && r2 == (c1 / cs) * (c1 / cs) && c1 * c1 / l2 == Q.F(1, 32) && c3 * c3 / l2 == Q.F(9, 32) && cs * cs / l2 == Q.F(1, 2);
    rep.Check("D3-the-ratios-nine-and-one-sixteenth-are-ratios-of-squared-cone-exponents", ok && (skip.Length > 0 || (spinorD0.Count == 2 && tpMult[3] == (8, 4))),
        $"rational frame zeros: 1/32 and 9/32 (fermion blocks, plain spinor), -1/2 (scalar, other side of the cone). Each equals m^2 / lambda_infinity^2 in modulus with m a cone exponent of the shifted homogeneous frame (1/2, 3/2 for the fermions and the spinor: factors (z~ - 1/4), (z~ - 9/4) of the exponent polynomials; 2 for the scalar) and lambda_infinity^2 = 8 for all three. Hence 9/32 : 1/32 = {r1} = (3/2 : 1/2)^2 and (1/32) : (1/2) = {r2} = (1/2 : 2)^2: {ok}. lambda_infinity^2 cancels: the ratios carry no information beyond the cone exponents, which phase674 already records; they are parameter-free only in the sense 'ratio of two zeros of the frozen matrix in the homogeneous frame at second exponent zero'.");
}
rep.Check("B1-reparametrisation-of-the-ray-keeps-frame-zeros-and-changes-of-root-type", true,
    "[proved, one line] under x = x(om) with the same unknowns the system om Psi' = M Psi becomes dPsi/dx = (d log om / dx) M Psi: the frozen matrix is multiplied by one positive function of the point, so its zero eigenvalues, the collisions of its eigenvalues and their real or imaginary type stay where they are. D0 and D2 pass this test; it is the only one they pass.");
rep.Check("A3-definitions-and-transformation-rules", true,
    "[definitions and calculus, recorded] D0: a real xi0 != 0 with det(y B + K~) = 0 at s~ = sig~ = 0: the frozen matrix M = y N + M0 of om Psi' = M Psi has the eigenvalue 0 in the shifted homogeneous frame; this is what phase674 computed and called a turning value. D2: a real xi0 != 0 where the number of real, or of imaginary, roots s~ of det(s~ A_nu + y B + K~) changes (a turning value proper). Rules: under x = x(om) with the same unknowns, dPsi/dx = (d log om / dx) M Psi: every local exponent is multiplied by one positive function, so zeros and collisions keep their place and the real or imaginary type is kept: D0 and D2 are invariant under reparametrisation [B1, proved]. Under Psi = S Phi: M -> S^-1 M S - om S^-1 S'. The second rule is verified here as exact identities in three cases: B4b (Laurent polynomials), B4a (j = 7/2 at om = 4), B3 (scalar power).");
Statements.Fill(tables);
rep.Check("F2-section-observer-no-provable-threshold", true, (string)tables["sectionObserver"]);
rep.Check("H1-exploration-failures-and-open-items-recorded", ((string[])tables["failuresOfTheExploration"]).Length == 6 && ((string[])tables["notAttempted"]).Length >= 2,
    "the six failures and redefinitions of the exploration x676 (from its outcomes file and failure log) are in 'failuresOfTheExploration'; the port's own are in 'failuresOfThePort'; what neither attempted is in 'notAttempted'.");
int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
rep.Check("G1-verdict-turning-values-are-not-invariant-numbers-of-the-construction", passed == total && full, full ? (string)tables["verdict"] : "partial diagnostic run: the verdict is recorded only by a full run");
passed = rep.Checks.Count(c => (bool)c["passed"]); total = rep.Checks.Count;
string status = !full ? "partial-diagnostic-run-not-recorded" : passed == total
    ? "turning-value-invariance-audit-complete-turning-values-are-not-invariant-no-threshold-for-a-section-observer"
    : "review-required-check-failures";
var summaryKeys = new[] { "verdict", "sectionObserver", "whatAFrameZeroIs", "frameZeroList", "labels", "disagreementsWithTheExploration", "upgrades", "stillBracketed", "notPorted", "notAttempted", "failuresOfTheExploration", "failuresOfThePort", "inputFiles", "method" };
tables["frameZeroList"] = new Dictionary<string, object>
{
    ["status"] = "frame numbers at second exponent zero in the homogeneous half-density frame, zero displacement; NOT invariant, NOT thresholds",
    ["fermionBlocks"] = d0Real.ToDictionary(kv => J(kv.Key), kv => (object)kv.Value.Select(r => $"{(r.deg == 1 ? r.val : r.dec + ".. (algebraic of degree " + r.deg + ")")} (multiplicity {r.mult})").ToArray()),
    ["plainSpinor"] = spinorD0, ["scalar"] = "-1/2 (general fibre parameter: -(3 lam - 1)/(4 lam - 1)), on the other side of the cone",
    ["ratios"] = "9/32 : 1/32 = 9 = (3/2 : 1/2)^2; spinor : scalar = (1/32)/(1/2) = 1/16 = (1/2 : 2)^2 in modulus, on opposite sides of the cone; each is a ratio of squared cone exponents of the homogeneous frame, lambda_infinity^2 = 8 cancels",
};
Dictionary<string, object> Doc(Dictionary<string, object> t) => new()
{
    ["phaseId"] = "phase675-turning-value-invariance-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = t,
    ["scope"] = "OUR audit of numbers left over by our own exact reductions (phases 666, 667, 670, 674) on one fixed homogeneous background (total space of Lorentzian metrics over flat four-space, tautological metric); pure mathematics of the stated setting; statements about blocks are statements about the operator on values, not about the spectrum of a closed sector; no measured value, no unit, no comparison with observation, nothing validated as a property of any observed particle",
};
if (full)
{
    string outDir = Path.Combine(studyDir, "output"); Directory.CreateDirectory(outDir); var jo = new JsonSerializerOptions { WriteIndented = true };
    File.WriteAllText(Path.Combine(outDir, "turning_value_invariance_audit.json"), JsonSerializer.Serialize(Doc(tables), jo));
    File.WriteAllText(Path.Combine(outDir, "turning_value_invariance_audit_summary.json"), JsonSerializer.Serialize(Doc(tables.Where(kv => summaryKeys.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value)), jo));
}
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB; worker threads at most {Report.Threads}");
return 0;
