// Phase676 - is square-integrability along the fibre, with the invariant measure, a well-posed condition that selects a
// discrete set of solutions of the scalar equation on Y = Aff(4)/O(1,3)? An exact audit: orbit structure, the chain
// reduction of the Laplace-Beltrami operator checked directly on the fourteen-dimensional space, the reduced measure,
// the Bessel-type reduced equation, and the classification of every end (limit-point or limit-circle) in the smallest
// models and in the exactly separable sectors of the real case, with the family of self-adjoint extensions.
// OUR analysis. Exact arithmetic in every verdict (rationals, rational functions of the fibre parameter, formal
// identities, rational enclosures). No measured value, no unit, no comparison with observation.
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P665;
using P666;
using P675;
using P676;

var rep = new Report(); var tables = new Dictionary<string, object>(); var PO = Report.PO;
string? studyDir = AppContext.BaseDirectory;
while (studyDir != null && !File.Exists(Path.Combine(studyDir, "Phase676FibreNormalisabilityAudit.csproj"))) studyDir = Path.GetDirectoryName(studyDir.TrimEnd(Path.DirectorySeparatorChar));
if (studyDir == null) throw new InvalidOperationException("study directory not found from " + AppContext.BaseDirectory);
Console.WriteLine("phase676: fibre normalisability audit; exact arithmetic; at most 4 worker threads");
int mutate = int.TryParse(Environment.GetEnvironmentVariable("P676_MUTATE"), out var mv) ? mv : 0; YPoint.Mut = mutate; bool full = mutate == 0;      // diagnostics only: negative controls
RF lam = RF.X; Q half = Q.F(1, 2), fifth = Q.F(1, 5), third = Q.F(1, 3);
string Sg(int s) => s > 0 ? "+" : s < 0 ? "-" : "0";
string Inr((int Pos, int Neg, int Zero) t) => $"({t.Pos},{t.Neg})";

// =====================================================================================================================
// A. orbit structure
// =====================================================================================================================
{
    var gen = new Rnd.Gen(676001); int trials = 0; bool xiInv = true, detMoves = true, schur = true, diagOk = true; var orbitTypes = new SortedSet<string>();
    foreach (int n in new[] { 4, 2 })
        for (int plus = 0; plus < n; plus++) for (int rpt = 0; rpt < 3; rpt++)
        {
            var d = Enumerable.Range(0, n).Select(i => i == plus ? gen.Pos() : -gen.Pos()).ToArray();
            var off = Enumerable.Range(0, n * (n - 1) / 2).Select(_ => gen.Any()).ToArray();
            var nm = YPoint.Unipotent(n, off); var gam = YPoint.Mul(nm, YPoint.Diag(d), Lin.Transpose(nm)); Q xi = gam[n - 1, n - 1];
            // a random element of the stabiliser of k = e_n^*: last row (0,..,0,1)
            Q[,] Am; do { Am = YPoint.Zero(n, n); for (int i = 0; i < n - 1; i++) for (int j = 0; j < n; j++) Am[i, j] = gen.Any(); Am[n - 1, n - 1] = Q.One; } while (Lin.Det(Am).IsZero);
            var g2 = YPoint.Mul(Am, gam, Lin.Transpose(Am)); if (g2[n - 1, n - 1] != xi) xiInv = false;
            var sc = YPoint.Diag(Enumerable.Range(0, n).Select(i => i == 0 ? (Q)2 : Q.One).ToArray());
            var g3 = YPoint.Mul(sc, gam, sc); if (g3[n - 1, n - 1] != xi || Lin.Det(g3) != (Q)4 * Lin.Det(gam)) detMoves = false;
            // Schur complement of xi: q' = gamma' - v v^T / xi; the unipotent element with last column -v/xi is in the stabiliser
            var qp = YPoint.Zero(n - 1, n - 1); for (int i = 0; i < n - 1; i++) for (int j = 0; j < n - 1; j++) qp[i, j] = gam[i, j] - gam[i, n - 1] * gam[j, n - 1] / xi;
            var iq = Lin.Inertia(qp); var ig = Lin.Inertia(gam);
            if (iq.Pos + (xi.Sign > 0 ? 1 : 0) != ig.Pos || iq.Neg + (xi.Sign < 0 ? 1 : 0) != ig.Neg || ig.Pos != 1 || ig.Neg != n - 1) schur = false;
            orbitTypes.Add($"n = {n}, xi {(xi.Sign > 0 ? "> 0" : "< 0")}: the complement has signature {Inr(iq)}, orbit Aff({n - 1})/O{Inr(iq)}");
            var ni = Lin.Inverse(nm); bool inStab = true; for (int j = 0; j < n - 1; j++) if (!ni[n - 1, j].IsZero) inStab = false;
            if (!inStab || !YPoint.Same(YPoint.Mul(ni, gam, Lin.Transpose(ni)), YPoint.Diag(d)) || d[n - 1] != xi) diagOk = false;
            trials++;
        }
    rep.Check("A1-xi-is-invariant-under-the-stabiliser-of-the-covector-and-det-g-is-not", xiInv && detMoves,
        $"[exact, {trials} pseudo-random rational Lorentzian gamma = g^-1 (one positive direction) for n = 4 and n = 2] the stabiliser P of k = e_n^* in the linear part consists of the matrices with last row (0,..,0,1) (P = Aff(n-1) = GL(n-1) with R^(n-1)); for a random rational element A of P: (A gamma A^T)(k,k) = gamma(k,k) = xi: {xiInv}. The element diag(2,1,..,1) of P keeps xi and multiplies det gamma by 4 (det g by 1/4): {detMoves}. So det g is not an invariant of P; xi is.");
    rep.Check("A2-orbits-of-the-stabiliser-are-the-level-sets-of-xi-and-each-is-the-same-kind-of-space-one-dimension-down", schur && diagOk && orbitTypes.Count == 4,
        $"[exact at the same points + Sylvester's law, proved by hand] the unipotent element of P with last column -v/xi brings gamma to block form (q', xi) with q' the Schur complement; its signature is fixed by the sign of xi: {schur}; GL(n-1) inside P is transitive on forms q' of one signature, so the P-orbits in xi != 0 are exactly the level sets {{xi = c}} (dimension n(n+1)/2 - 1; for n = 4: 9 = 12 - 3), the stabiliser of a point is O(q'), and each orbit is Aff(n-1)/O(q'): {string.Join("; ", orbitTypes)}. The upper unipotent n of gamma = n d n^T lies in P and d_n = xi: {diagOk}. Under the stabiliser of the LINE of k (P with the rescalings of k) there are three orbits: xi > 0, xi < 0 (open) and the cone xi = 0. Recursion: Aff(4)/O(1,3) -> Aff(3)/O(3) or Aff(3)/O(1,2) -> ... -> Aff(1)/O(1). Convention of this study: g has one positive direction and h > 0 (total signature (7,7) at fibre parameter 1/2, as in phase675); then xi > 0 has the definite complement and xi < 0 the Lorentzian one.");
    rep.Check("A3-mackey-consequence-recorded", true,
        "[recalled, Mackey theory of semidirect products; literature: Milad and Taylor 2021, arXiv 2112.10839, abstract only, as read by the exploration] L^2(Y) = Ind_{O(1,3)}^{Aff(4)} 1 is a multiple (infinite) of ONE irreducible representation of Aff(4), the generic one, induced from a non-degenerate character of the maximal unipotent subgroup; the group supplies no spectral label, continuous or discrete. All spectral content is in the multiplicity space, which is realised as functions of the four chain variables t_i on each chamber; invariant differential operators act there as the chain operator of check B2. NOT re-proved here.");
}

// =====================================================================================================================
// B. the chain reduction, checked directly on Y_n (n = 4: fourteen dimensions; n = 2: five; n = 1: two)
// =====================================================================================================================
var pts = new List<(int n, int[] signs, YPoint y)>();
{
    var gen = new Rnd.Gen(676002);
    YPoint Mk(int[] s, bool negH) { int n = s.Length; return new YPoint(s.Select(x => x > 0 ? gen.Pos() : -gen.Pos()).ToArray(), Enumerable.Range(0, n * (n - 1) / 2).Select(_ => gen.Any()).ToArray(), negH ? -gen.Pos() : gen.Pos()); }
    for (int p = 0; p < 4; p++) pts.Add((4, Enumerable.Range(0, 4).Select(i => i == p ? 1 : -1).ToArray(), Mk(Enumerable.Range(0, 4).Select(i => i == p ? 1 : -1).ToArray(), false)));
    for (int p = 0; p < 4; p++) pts.Add((4, Enumerable.Range(0, 4).Select(i => i == p ? -1 : 1).ToArray(), Mk(Enumerable.Range(0, 4).Select(i => i == p ? -1 : 1).ToArray(), false)));
    pts.Add((4, new[] { 1, -1, -1, -1 }, Mk(new[] { 1, -1, -1, -1 }, true))); pts.Add((4, new[] { -1, -1, -1, 1 }, Mk(new[] { -1, -1, -1, 1 }, true)));
    foreach (var s in new[] { new[] { 1, -1 }, new[] { -1, 1 }, new[] { 1, 1 }, new[] { -1, 1 } }) pts.Add((2, s, Mk(s, pts.Count % 5 == 3)));
    foreach (var s in new[] { new[] { 1 }, new[] { -1 } }) pts.Add((1, s, Mk(s, false)));
}
var lamsFor = new Dictionary<int, Q[]>
{
    [4] = new[] { half, fifth, (Q)0, third, (Q)(-1), (Q)2, Q.F(3, 7) },
    [2] = new[] { third, (Q)0, (Q)1, (Q)(-1), (Q)2, Q.F(3, 4), Q.F(3, 7) },
    [1] = new[] { (Q)0, half, fifth, (Q)(-1), (Q)2, (Q)3, third },
};
{
    bool frame = true, det = true; var sig = new SortedSet<string>();
    foreach (var (n, s, y) in pts)
    {
        if (!y.FrameFormulaHolds()) frame = false;
        foreach (var l in lamsFor[n]) if (!y.DeterminantFormulaHolds(l)) det = false;
        if (n == 4 && y.H.Sign > 0)
        {
            var m = y.Metric(half); var fib = YPoint.Zero(y.NF, y.NF); for (int a = 0; a < y.NF; a++) for (int b = 0; b < y.NF; b++) fib[a, b] = m[a, b];
            sig.Add($"signs ({string.Join(",", s.Select(Sg))}): fibre {Inr(Lin.Inertia(fib))}, total {Inr(Lin.Inertia(m))}");
        }
    }
    bool sigOk = sig.Count == 8 && sig.Count(x => x.Contains("fibre (6,4), total (7,7)")) == 4 && sig.Count(x => x.Contains("fibre (6,4), total (9,5)")) == 4;
    var rho4 = Enumerable.Range(1, 4).Select(i => new Q(-(i - 1) + (4 - i), 2) * (Q)(-1) - Q.F(3, 2) + Q.One).ToArray();   // (1/2)(#(j<i) - #(j>i)) - 3/2 + 1
    bool rhoOk = rho4.SequenceEqual(new Q[] { -2, -1, 0, 1 });
    rep.Check("B1-metric-in-the-coordinates-n-d-nT-frame-formula-determinant-signature", frame && det && sigOk && rhoOk,
        $"[exact at {pts.Count} pseudo-random rational points: 10 for n = 4 (all eight sign patterns of d with one odd sign, two of them again with h < 0), 4 for n = 2, 2 for n = 1] the metric tr(gamma^-1 d gamma)^2 - lam (tr gamma^-1 d gamma)^2 + h gamma^-1(db,db), computed from the matrix gamma = n d n^T in the coordinates (d_i, n_ij, b_i), equals sum (dd_i/d_i)^2 - lam (sum dd_i/d_i)^2 + 2 sum_(i<j) (d_j/d_i) theta_ij^2 + h sum beta_i^2/d_i with theta = n^-1 dn, beta = n^-1 db (the lam-free part and the trace covector separately, so for every lam): {frame}. Its determinant is (1 - n lam) 2^(n(n-1)/2) prod_(i<j)(d_j/d_i) h^n prod d_i^-3 at seven values of lam per n: {det}; in the variables t_i = log|d_i| the volume density is therefore exp(rho.t) with rho_i = i - 1 - n/2; n = 4: ({string.Join(",", rho4)}): {rhoOk}. Signatures at lam = 1/2, n = 4, h > 0: {string.Join("; ", sig)}: {sigOk}. The convention of this study is the first family (g with one positive direction, total (7,7)).");
}
var lbRe = new Dictionary<(int pt, int li, int ci), Q>();
{
    // exponents: a unisolvent set for quadratic polynomials; characters: 0, unit vectors and sums of two
    Q[][] QuadSet(int n) { var l = new List<Q[]>(); Q[] E(params int[] idx) { var v = new Q[n]; for (int i = 0; i < n; i++) v[i] = Q.Zero; foreach (int i in idx) v[i] += Q.One; return v; } l.Add(E()); for (int a = 0; a < n; a++) { l.Add(E(a)); l.Add(E(a, a)); for (int b = a + 1; b < n; b++) l.Add(E(a, b)); } return l.ToArray(); }
    var jobs = new List<(int pt, int li)>(); for (int p = 0; p < pts.Count; p++) for (int li = 0; li < lamsFor[pts[p].n].Length; li++) jobs.Add((p, li));
    long evals = 0; int bad = 0; var gate = new object(); var genK = new Rnd.Gen(676003);
    var thetaScale = pts.Select(p => Enumerable.Range(0, p.n).Select(_ => genK.NonZero()).ToArray()).ToArray();          // random non-zero kappa_1..kappa_(n-1), k
    Parallel.ForEach(jobs, PO, job =>
    {
        var (n, _, y) = pts[job.pt]; var l = lamsFor[n][job.li]; var (G, V) = y.Laplace(l); var cs = QuadSet(n); var ths = QuadSet(n).Where(v => v.All(x => x == Q.Zero || x == Q.One)).ToArray();
        long e = 0; int b = 0; var loc = new List<((int, int, int), Q)>();
        for (int ci = 0; ci < cs.Length; ci++) foreach (var th in ths)
        {
            var kap = Enumerable.Range(0, n - 1).Select(i => th[i] * thetaScale[job.pt][i]).ToArray(); var k = th[n - 1] * thetaScale[job.pt][n - 1];
            var (re, im) = y.Symbol(G, V, cs[ci], kap, k); e++;
            if (!im.IsZero || re != y.ChainSymbol(l, cs[ci], kap, k)) b++;
            if (th.All(x => x.IsZero)) loc.Add(((job.pt, job.li, ci), re));
        }
        lock (gate) { evals += e; bad += b; foreach (var (key, v) in loc) lbRe[key] = v; }
    });
    rep.Check("B2-chain-operator-by-the-coordinate-laplace-beltrami-operator-on-the-full-space", bad == 0 && evals > 5000,
        $"[exact; direct, no recursion] on f = exp(i (sum kappa_i n_(i,i+1) + k b_n)) prod |d_i|^(c_i), the Laplace-Beltrami operator of Y_n in the coordinates (d, n, b) (inverse metric, its divergence and the logarithmic derivative of the determinant from exact first derivatives of the metric) gives (box f)/f = c.G.c + rho.G.c - (1/2) sum_(i<n) kappa_i^2 d_i/d_(i+1) - (k^2/h) d_n with G = 1 + mu' 1 1^T, mu' = lam/(1 - n lam), rho_i = i - 1 - n/2, and imaginary part zero: {evals} evaluations ({pts.Count} points x 7 values of lam x a unisolvent set of exponents c (0, e_a, 2 e_a, e_a + e_b) x the characters with (kappa, k) in {{0, one entry, two entries}} times random non-zero rationals), {bad} failures. Since (1 - n lam)^2 times each side is a polynomial of degree at most 3 in lam at a fixed point, seven values prove the identity in lam at these points. In t_i = log|d_i|, s_i = sign d_i: box = G^(ab) d_a d_b + rho.G.d - (1/2) sum eps_i kappa_i^2 e^(t_i - t_(i+1)) - eps_n (k^2/|h|) e^(t_n), eps_i = s_i s_(i+1) (i < n), eps_n = s_n sign h. The functions f with (kappa_1, .., kappa_(n-1), k) are the functions on Y equivariant under the maximal unipotent subgroup of Aff(n) with one character; the reduction is exact for every character, degenerate ones included. The exploration checked this symbolically for n = 2 only and argued n = 4 by recursion; here n = 4 is checked directly on the fourteen-dimensional space.");
}
RF[,] G4 = RM.G(4), G2 = RM.G(2); RF[] rho4R = RM.Rho(4);
RF A(int n) => (1 - (RF)(n - 1) * lam) / (1 - (RF)n * lam);
RF C0(int n) { var r = RM.Rho(n); return RM.Bil(RM.G(n), r, r) / (RF)4; }
{
    var al = RM.Alpha(4); var gram = new RF[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) gram[i, j] = RM.Bil(G4, al[i], al[j]);
    bool tri = true; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { RF want = i == j ? (i < 3 ? (RF)2 : A(4)) : Math.Abs(i - j) == 1 ? (RF)(-1) : (RF)0; if (gram[i, j] != want) tri = false; }
    bool detOk = RM.Det(gram) == 1 / (1 - (RF)4 * lam); var c0 = C0(4); bool c0Ok = c0 == (3 - (RF)10 * lam) / (2 * (1 - (RF)4 * lam)) && c0.At(half) == Q.One && c0.At(fifth) == Q.F(5, 2);
    var gHalf = new Q[4, 4]; var gFifth = new Q[4, 4]; for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { gHalf[i, j] = G4[i, j].At(half); gFifth[i, j] = G4[i, j].At(fifth); }
    var inH = Lin.Inertia(gHalf); var inF = Lin.Inertia(gFifth);
    rep.Check("B3-exponent-gram-matrix-kinetic-signature-and-constant-shift-symbolic-in-the-fibre-parameter", tri && detOk && c0Ok && inH == (3, 1, 0) && inF == (4, 0, 0) && A(4).At(half) == half && A(4).At(fifth) == (Q)2,
        $"[exact, rational functions of lam] exponents alpha = (t1 - t2, t2 - t3, t3 - t4, t4); Gram matrix alpha_i.G.alpha_j tridiagonal with diagonal (2, 2, 2, a), a = (1 - 3 lam)/(1 - 4 lam) = {A(4).Str("lam")}, off-diagonal -1: {tri}; determinant 1/(1 - 4 lam): {detOk}; a = 1/2 at lam = 1/2 and a = 2 at lam = 1/5 (there the Gram matrix is the Cartan matrix of type A4). After the half-density shift phi = exp(-rho.t/2) psi the operator is G^(ab) d_a d_b - c0 - exponentials on L^2(R^4, dt) per chamber, c0 = rho.G.rho/4 = (3 - 10 lam)/(2 (1 - 4 lam)): {c0Ok} (1 at lam = 1/2, 5/2 at lam = 1/5). The kinetic form G at lam = 1/2 has signature {Inr(inH)}, at lam = 1/5 {Inr(inF)}.");
    // phase675's symbol: its own coordinate computation in the ten coordinates g_ab (linked source, run here)
    var sc = Scalar.StructureConstants(3); var p675 = Scalar.Symbol(sc.Consts);
    MPoly s = MPoly.V(Scalar.SV), sg = MPoly.V(Scalar.GV), xi = MPoly.V(Scalar.XV), mu = MPoly.V(Scalar.MU);
    var c = new[] { -half * sg, -half * sg, -half * sg, half * s - half * sg }; var rho = new Q[] { -2, -1, 0, 1 };
    MPoly cc = 0, c1 = 0, rc = 0; for (int i = 0; i < 4; i++) { cc = cc + c[i] * c[i]; c1 = c1 + c[i]; rc = rc + rho[i] * c[i]; }
    var mine = cc - mu * c1 * c1 + rc - (Q)(-2) * (mu * c1) - xi;                    // G = 1 - mu 1 1^T (mu = -mu'), rho.1 = -2
    bool same = mine.Same(p675) && sc.DualMetricOk && sc.VolumeOk && sc.ConstantsSame && sc.CovectorIndependent && sc.HandAgrees;
    var shifted = mine.Compose(new Dictionary<int, MPoly> { [Scalar.SV] = s - 2, [Scalar.GV] = sg - 1 });
    var want675 = (Q.F(1, 4) * (1 - mu)) * s * s + Q.F(1, 2) * ((Q)4 * mu - 1) * s * sg + (1 - (Q)4 * mu) * sg * sg - (1 - mu) - xi;
    rep.Check("B4-cross-check-with-phase675-symbol-and-unitary-shift", same && shifted.Same(want675),
        $"[exact polynomial identity in (s, sig, xi, mu), mu = lam/(4 lam - 1)] the chain symbol of B2 at kappa = 0 on the exponents of |det g|^(sig/2) |xi|^(s/2) (c = (-sig/2, -sig/2, -sig/2, (s - sig)/2), h = 1, k^2 = 1) equals the symbol that phase675's own code computes from the coordinate Laplace-Beltrami operator in the ten coordinates g_ab at three rational points (linked source, executed here; its five internal flags true): {same}. With s~ = s + 2, sig~ = sig + 1 it is (1 - mu)(s~^2/4 - 1) + (4 mu - 1) s~ sig~/2 + (1 - 4 mu) sig~^2 - xi, without first-order terms: the unitary shift (2, 1) of phase675: {shifted.Same(want675)}. Two computations in different coordinates and by different code agree.");
}

// =====================================================================================================================
// C. reduced measure
// =====================================================================================================================
RF[] ex4 = RM.V(0, 0, 0, 1); RF beta4 = 1 / (1 - (RF)3 * lam); RF[] eu4 = { 1, 1, 1, 1 - beta4 };
RF a4 = RM.Bil(G4, ex4, ex4), b4 = RM.Bil(G4, eu4, eu4), vx4 = RM.Bil(G4, rho4R, ex4), vu4 = RM.Bil(G4, rho4R, eu4); RF cred4 = vx4 * vx4 / (4 * a4) + vu4 * vu4 / (4 * b4);
{
    bool orth = RM.Bil(G4, ex4, eu4).IsZero && a4 == A(4) && b4 == 3 / (1 - (RF)3 * lam);
    // logarithmic gradient of the density for which the reduced operator is formally symmetric: D = (V_x/a) e_x + (V_u/b) e_u, as a covector on t-space
    var dens = Enumerable.Range(0, 4).Select(i => vx4 / a4 * ex4[i] + vu4 / b4 * eu4[i]).ToArray(); bool densOk = dens.Zip(RM.V(-1, -1, -1, 1), (x, y) => x == y).All(x => x);
    // group derivation: rho.t0 with t0 = (u0, u0, u0, tau), 3 u0 + tau = -eta (eta = log|det g|)
    Q[] dTau = { Q.F(-1, 3), Q.F(-1, 3), Q.F(-1, 3), 1 }, dEta = { Q.F(-1, 3), Q.F(-1, 3), Q.F(-1, 3), 0 }; Q[] rY = { -2, -1, 0, 1 }, rF = { Q.F(-3, 2), Q.F(-1, 2), Q.F(1, 2), Q.F(3, 2) };
    Q Dot(Q[] x, Q[] y) => x.Zip(y, (p, q) => p * q).Aggregate(Q.Zero, (p, q) => p + q);
    bool grp = Dot(rY, dTau) == (Q)2 && Dot(rY, dEta) == Q.One && Dot(rF, dTau) == (Q)2 && Dot(rF, dEta) == half;
    Q pp = 2, qq = Q.F(-1, 2); bool modular = (Q)2 * pp + (Q)2 * qq == (Q)3 && (Q)6 * qq == (Q)(-3);                 // |xi|^p |det gamma|^q under diag(a,a,a,c): c^(2p+2q) a^(6q) = c^3 a^-3
    rep.Check("C1-reduced-measure-xi-squared-det-g-on-the-two-invariants", orth && densOk && grp && modular && cred4 == A(4),
        $"[exact, three routes] (1) operator: on functions of x = t4 = log|xi| and u = t1 + t2 + t3 + t4 (1 - 1/(1 - 3 lam)) (the G-orthogonal partner of x inside the span of t4 and log|det|), the chain operator at kappa = 0 is a d_x^2 + b d_u^2 + V_x d_x + V_u d_u - eps (k^2/h) e^x, a = (1 - 3 lam)/(1 - 4 lam), b = 3/(1 - 3 lam): {orth}; the unique density making it formally symmetric has logarithmic gradient (V_x/a) dx + (V_u/b) du = d(2 t4 - t1 - t2 - t3 - t4) = d(2 log|xi| + log|det g|) for every lam: {densOk}. (2) volume: rho.t0 at the base points t0 = (u0, u0, u0, tau) with 3 u0 + tau = -log|det g| is 2 tau + log|det g| for Y and 2 tau + (1/2) log|det g| for the fibre alone: {grp}. (3) group [by hand]: the orbit measures are images of the Haar measure of the unimodular group P1 = SL^(+-)(3) with R^3; diag(a,a,a,c) normalises P1 with modulus |a/c|^3, which forces the fibre density |xi|^p |det gamma|^q with 2p + 2q = 3, 6q = -3: p = 2, q = -1/2: {modular}. Result: reduced measure xi^2 |det g| dlog|xi| dlog|det g| (fibre part xi^2 |det g|^(1/2), times |det g|^(1/2) from the base). The constant of the reduced half-density shift is V_x^2/(4a) + V_u^2/(4b) = a for every lam: {cred4 == A(4)} (1/2 at lam = 1/2; the full chain constant is c0 = 1 there: the two shifts differ).");
    rep.Check("C2-modes-of-phase675-are-constant-on-eight-dimensional-orbits-of-infinite-volume", true,
        "[proved by hand] |det g|^(sig/2) F(xi) is invariant under P1 = SL^(+-)(3) with R^3 (dimension 11, unimodular); its orbits in the fibre are the common level sets of xi and det g (dimension 10 - 2 = 8), each of the form P1/O(3) or P1/O(1,2), non-compact and of infinite invariant volume (already the R^3 directions have infinite measure). A function constant on them is never square-integrable on the ten-dimensional fibre. Square-integrability can only be asked on the quotient with the reduced measure of C1; this is what 'the reduced two-variable sector' means below. In the decomposition of A3 these functions sit over kappa = 0, a null set.");
}

// =====================================================================================================================
// D. the reduced two-variable sector: Bessel type; exact integrals
// =====================================================================================================================
bool trigOk, hypOk, halfIntOk;
{
    RF nuE = 4 / a4, nu0 = 4 * cred4 / a4, nuT = 4 * b4 / a4;                     // nu^2 = nuE E + nu0 + nuT tau_u^2
    bool at12 = nuE.At(half) == (Q)8 && nu0.At(half) == (Q)4 && nuT.At(half) == (Q)(-48) && nu0 == 4;
    var brA = a4.LinearBreaks(); var brB = b4.LinearBreaks();
    string Regime(Q l) { int sa = a4.At(l).Sign, sb = b4.At(l).Sign; return $"lam = {l}: a {Sg(sa)}, b {Sg(sb)}: limit-circle side xi {(sa > 0 ? "< 0" : "> 0")}; nu^2 > 0 reachable {(sa * sb > 0 ? "for every real E" : sa > 0 ? $"iff E > -a = {-a4.At(l)}" : $"iff E < -a = {-a4.At(l)}")}"; }
    var regimes = new[] { (Q)(-1), (Q)0, fifth, Q.F(2, 7), half, (Q)2 }.Select(Regime).ToArray(); tables["reducedSectorRegimesFourDimensionalBase"] = regimes;
    bool regOk = brA.SequenceEqual(new[] { Q.F(1, 4), third }) && brB.SequenceEqual(new[] { third }) && a4.At(fifth).Sign > 0 && b4.At(fifth).Sign > 0 && a4.At(Q.F(2, 7)).Sign < 0 && b4.At(Q.F(2, 7)).Sign > 0 && a4.At(half).Sign > 0 && b4.At(half).Sign < 0 && -a4.At(half) == -half;
    rep.Check("D1-reduced-equation-is-of-bessel-type-with-order-squared-8E-plus-4-minus-12-tau-squared", at12 && regOk,
        $"[exact] with the reduced half-density shift and psi = e^(i tau_u u) G(x): a G'' - eps q e^x G = (E + a + b tau_u^2) G, q = k^2/|h|, eps = sign(xi h); in z = 2 sqrt(q/|a|) e^(x/2): (z d_z)^2 G = (nu^2 + sign(eps a) z^2) G with nu^2 = (4/a) E + 4 + (4b/a) tau_u^2 for every lam (the constant is exactly 4: {nu0 == 4}). At lam = 1/2: nu^2 = 8E + 4 - 48 tau_u^2 = 8E + 4 - 12 tau'^2 with tau' = 2 tau_u, z = sqrt(8 q |xi|): {at12}. Sign changes of a at lam = {string.Join(", ", brA)}, of b at {string.Join(", ", brB)}: {regOk}. Regimes: {string.Join(" | ", regimes)}. The middle regime 1/4 < lam < 1/3 (limit-circle side xi > 0, normalisable solutions for E < -a) was not stated by the exploration; the two regimes it stated are reproduced.");
    // elementary solutions at order 1/2 and half-integer orders
    Tg sin = new(Tg.L(1), new Lau()), cos = new(new Lau(), Tg.L(1)), sinh = new(Tg.L(1), new Lau(), true), cosh = new(new Lau(), Tg.L(1), true);
    trigOk = sin.BesselDefect(Q.F(1, 4), 1).IsZero && cos.BesselDefect(Q.F(1, 4), 1).IsZero; hypOk = sinh.BesselDefect(Q.F(1, 4), -1).IsZero && cosh.BesselDefect(Q.F(1, 4), -1).IsZero;
    halfIntOk = new[] { 1, 3, 5, 7, 9 }.All(t => Bes.G(t).BesselDefect(new Q(t * t, 4), 1).IsZero) && !Bes.G(3).BesselDefect(Q.F(1, 4), 1).IsZero;
    rep.Check("D2-elementary-solutions-at-half-integer-orders-satisfy-the-reduced-equation", trigOk && hypOk && halfIntOk,
        $"[exact formal identities] z^(-1/2) sin z and z^(-1/2) cos z solve (z d_z)^2 f = (1/4 - z^2) f: {trigOk}; z^(-1/2) sinh z and z^(-1/2) cosh z solve (z d_z)^2 f = (1/4 + z^2) f: {hypOk}; g_nu = sqrt(pi z/2) J_nu built by g_(nu+1) = (2 nu/z) g_nu - g_(nu-1) from g_(1/2) = sin z, g_(-1/2) = cos z gives solutions z^(-1/2) g_nu of (z d_z)^2 f = (nu^2 - z^2) f for nu = 1/2, 3/2, 5/2, 7/2, 9/2 (and the identity fails when a wrong order is inserted): {halfIntOk}. g_(3/2) = sin z / z - cos z, g_(5/2) = (3/z^2 - 1) sin z - 3 cos z / z.");
}
var lommel = new Dictionary<(int, int), Q>(); bool lommelOk = true;
{
    int[] orders = { 1, 3, 5, 7, 9 }; var lines = new List<string>();
    foreach (int m in orders) foreach (int n in orders) if (m > n)
    {
        var (id, lim, val) = Bes.Lommel(m, n); int k = (m - n) / 2; Q want = k % 2 == 0 ? Q.Zero : (k % 4 == 1 ? Q.One : -Q.One);    // sin((mu - nu) pi / 2)
        if (!id || !lim || val != want) lommelOk = false;
        var integral = val / new Q(m * m - n * n, 4); lommel[(m, n)] = integral; lines.Add($"({m}/2, {n}/2): {integral}");
    }
    tables["exactIntegralsOfProductsAtHalfIntegerOrders"] = lines;
    rep.Check("D3-exact-integrals-of-products-at-half-integer-orders-by-the-lommel-identity", lommelOk && lommel[(3, 1)] == half && lommel[(5, 1)].IsZero && lommel[(7, 1)] == Q.F(-1, 12),
        $"[exact; proved: formal identity plus elementary limits] W = g_nu g_mu' - g_mu g_nu' satisfies dW/dz = (mu^2 - nu^2) g_mu g_nu / z^2 as an identity of the algebra generated by sin, cos and Laurent polynomials, for all ten pairs of orders in {{1/2, .., 9/2}}; W(0) = 0 (g_nu = O(z^(nu+1/2))) and W(infinity) = sin((mu - nu) pi/2), read off exactly from the elementary forms: {lommelOk}. Hence int_0^inf g_mu g_nu dz/z^2 = sin((mu - nu) pi/2)/(mu^2 - nu^2) EXACTLY, i.e. int_0^inf J_mu J_nu dz/z = (2/pi) times: {string.Join("; ", lines)}. In particular J_(1/2) and J_(3/2) are NOT orthogonal in L^2(dz/z) (value (2/pi)(1/2) = 1/pi), while orders differing by an even integer are orthogonal.");
}
bool wsOk;
{
    var d0 = GammaQuot.WeberSchafheitlinAtPowerOne(0); bool diag = !d0.Zero && d0.Open.Count == 0 && d0.HalfPow == 0 && d0.Pref == 1 / (2 * RF.X);
    bool even = new[] { 2, 4, 6, 8 }.All(d => GammaQuot.WeberSchafheitlinAtPowerOne(d).Zero);
    bool odd = true; var lines = new List<string>();
    foreach (int d in new[] { 1, 3, 5, 7 })
    {
        var w = GammaQuot.WeberSchafheitlinAtPowerOne(d); int k = (d - 1) / 2; RF want = (k % 2 == 0 ? (RF)2 : (RF)(-2)) / ((RF)d * (2 * RF.X + (RF)d));   // 2 sin(d pi/2) / (pi d (2 nu + d)), without the 1/pi
        if (w.Zero || w.Open.Count != 0 || w.HalfPow != -2 || w.Pref != want) odd = false;
        // agreement with the elementary evaluation at nu = 1/2: (2/pi) lommel = Pref(1/2)/pi
        if (2 * d + 1 <= 9 && (Q)2 * lommel[(2 * d + 1, 1)] != w.Pref.At(half)) odd = false;
        lines.Add($"delta = {d}: [{w.Pref.Str("nu")}] / pi");
    }
    wsOk = diag && even && odd;
    rep.Check("D4-closed-form-in-gamma-functions-reduced-symbolically-diagonal-value-one-over-two-nu", wsOk,
        $"[literature formula (Weber-Schafheitlin integral at power one; Watson 1944, section 13.41; recalled, valid for mu + nu > 0), reduced here exactly by Gamma(x+1) = x Gamma(x), Gamma(1) = 1, Gamma(1/2)^2 = pi] int_0^inf J_(nu+delta)(z) J_nu(z) dz/z = Gamma(nu + delta/2) / (2 Gamma(1 + delta/2) Gamma(nu + 1 + delta/2) Gamma(1 - delta/2)). delta = 0: 1/(2 nu), all Gamma factors cancel: {diag}. delta = 2, 4, 6, 8: zero (pole of Gamma(1 - delta/2) in the denominator): {even}. delta odd: {string.Join("; ", lines)}, equal to 2 sin(delta pi/2)/(pi delta (2 nu + delta)), and equal at nu = 1/2 to the elementary values of D3 (an independent route): {odd}. So for general order: int_0^inf J_nu^2 dz/z = 1/(2 nu) for nu > 0, and J_mu, J_nu are orthogonal in L^2(dz/z) iff mu - nu is a non-zero even integer.");
}
bool enclOk; Q encl13Lo;
{
    var pi = Num.Pi(30); var pairs = new[] { (1, 1), (3, 3), (5, 5), (3, 1), (5, 1) }; var res = new Bes.Enclosure[pairs.Length];
    Parallel.For(0, pairs.Length, PO, i => res[i] = Bes.Integral(pairs[i].Item1, pairs[i].Item2, 64, 320));
    enclOk = (pi.hi - pi.lo) < new Q(1, BigInteger.Pow(10, 30)); var lines = new List<string>(); Q width = new Q(1, 1000);
    for (int i = 0; i < pairs.Length; i++)
    {
        var (m, n) = pairs[i]; var e = res[i]; bool ok = e.Valid && e.Hi - e.Lo < width;
        if (m == n) { Q tLo = pi.lo / (Q)(2 * n), tHi = pi.hi / (Q)(2 * n); ok &= e.Lo < tLo && tHi < e.Hi; Q jLo = (Q)2 * e.Lo / pi.hi, jHi = (Q)2 * e.Hi / pi.lo; ok &= jLo < new Q(1, n) && new Q(1, n) < jHi; lines.Add($"nu = {n}/2: int g^2 dz/z^2 in [{Num.Dec(e.Lo, 6)}, {Num.Dec(e.Hi, 6)}] contains pi/{2 * n}; int_0^inf J_nu^2 dz/z in [{Num.Dec(jLo, 6)}, {Num.Dec(jHi, 6)}] contains 1/(2 nu) = 1/{n} ({e.Detail})"); }
        else { var t = lommel[(m, n)]; ok &= e.Lo < t && t < e.Hi; if (m == 3) ok &= e.Lo > Q.F(49, 100); lines.Add($"orders ({m}/2, {n}/2): [{Num.Dec(e.Lo, 6)}, {Num.Dec(e.Hi, 6)}] contains the exact value {t} ({e.Detail})"); }
        if (!ok) enclOk = false;
    }
    encl13Lo = res[3].Lo; tables["rigorousEnclosures"] = lines;
    rep.Check("D5-rigorous-rational-enclosures-of-the-integrals-at-sample-orders", enclOk,
        $"[machine-checked, rational interval arithmetic; independent of D3 and D4] int_0^inf g_mu g_nu dz/z^2 enclosed as (exact integral of the product of Taylor polynomials on [0, 64], remainder bounded by the tail of the exponential series) + (exact non-oscillating part of the tail) +- (bound R^-p on each oscillating tail term), pi enclosed by Machin's formula to 10^-30; widths below 10^-3: {string.Join(" || ", lines)}. All five contain the exact values; the (3/2, 1/2) enclosure excludes zero.");
}
{
    // the kappa = 0 sector in all four chain variables: nu^2 = (4/a)(E + c0 + G(w,w) tau^2), w orthogonal to e_x
    var w1 = RM.V(1, -1, 0, 0); var w2 = RM.V(1, 1, -2, 0); bool orth = RM.Bil(G4, w1, ex4).IsZero && RM.Bil(G4, w2, ex4).IsZero && RM.Bil(G4, eu4, w1).IsZero && RM.Bil(G4, eu4, w2).IsZero && RM.Bil(G4, w1, w2).IsZero;
    Q n1 = RM.Bil(G4, w1, w1).At(half), n2 = RM.Bil(G4, w2, w2).At(half), nu = b4.At(half); bool indef = n1.Sign > 0 && n2.Sign > 0 && nu.Sign < 0 && b4.At(fifth).Sign > 0;
    rep.Check("D6-normalisable-reduced-solutions-exist-for-a-continuum-of-real-eigenvalue-parameters", orth && indef && wsOk && lommelOk,
        $"[proved from D1-D5 and classical asymptotics of Bessel functions] in the reduced two-variable sector (functions of xi and det g, reduced measure of C1, unitary second exponent): on the side sign(eps a) = +1 the solutions are I_nu, K_nu of z: none is square-integrable in dz/z (I grows at infinity; K is not square-integrable at 0 for any real nu^2) - at lam = 1/2 and at lam = 1/5 this is xi > 0. On the side sign(eps a) = -1 (xi < 0 at both values) the solutions are J_nu, Y_nu: EVERY solution is O(z^(-1/2)) and square-integrable at infinity; J_nu is square-integrable at 0 iff nu^2 > 0, with int_0^inf J_nu^2 dz/z = 1/(2 nu). Packets int g(tau') e^(i tau' u) J_(nu(tau'))(z) dtau' have squared norm proportional to int |g|^2/(2 nu) dtau'. Hence normalisable solutions of (box - E) phi = 0 in this sector exist for every real E > -1/2 at lam = 1/2 (E = 0 needs tau'^2 < 1/3), for every real E when lam < 1/4, in general as in D1: a CONTINUUM, not a discrete set. In the larger sector of functions of all four t_i at kappa = 0 (chain measure) the same holds with nu^2 = (4/a)(E + c0 + G(w,w) tau^2), w ranging over the G-orthogonal complement of dx, whose form has signature (2,1) at lam = 1/2 (G-norms {n1}, {n2}, {nu} on an orthogonal basis: {indef}) and (3,0) at lam = 1/5: at lam = 1/2 every real E is reached there, at lam = 1/5 every real E as well (definite, positive coefficient of tau^2). The threshold -1/2 belongs to the two-variable sector only.");
}

// =====================================================================================================================
// E. the Einstein point: Y as an open orbit of a symmetric space; general fibre parameter
// =====================================================================================================================
{
    var gen = new Rnd.Gen(676005); bool ok = true; var sigs = new SortedSet<string>(); int cnt = 0;
    foreach (var (n, s, y) in pts.Where(p => p.n >= 2 && p.y.H.Sign > 0))
    {
        var y2 = new YPoint(y.D, Enumerable.Range(0, y.Pairs.Length).Select(p => y.Nm[y.Pairs[p].i, y.Pairs[p].j]).ToArray(), 2);
        var e = y2.Embedding(Enumerable.Range(0, n).Select(_ => gen.Any()).ToArray()); cnt++;
        if (!e.sameForm || !e.sameTrace || !e.tracelessIdentity || !e.sameDet || e.inertiaBig.Pos != e.inertiaSmall.Pos + 1 || e.inertiaBig.Neg != e.inertiaSmall.Neg) ok = false;
        sigs.Add($"n = {n}: gamma {Inr(e.inertiaSmall)} -> Gamma {Inr(e.inertiaBig)}");
    }
    rep.Check("E1-at-the-einstein-point-Y-is-an-open-orbit-of-a-symmetric-space-with-its-invariant-metric", ok && cnt == 11,
        $"[exact at {cnt} points (n = 4 and n = 2) + two lines by hand] Gamma = [[gamma + b b^T, b], [b^T, 1]] = N D N^T with N = [[n, b], [0, 1]], D = diag(d, 1): in the coordinates (d, n, b), tr(Gamma^-1 dGamma)^2 equals the lam-free part of the metric of Y with h = 2 (L = 1), the trace covector tr(Gamma^-1 dGamma) equals tr(gamma^-1 d gamma), det Gamma = det gamma, and the form on traceless parts obeys tr((A - tr A/(n+1))(B - tr B/(n+1))) = tr(AB) - tr A tr B/(n+1): {ok}. So the map to Gamma/|det Gamma|^(1/(n+1)) pulls the invariant metric of SL(n+1,R)/SO(p+1,q) back to the metric of Y at lam = 1/(n+1), h = 2L (n = 4: lam = 1/5; n = 2: lam = 1/3); the image is the open set where the last diagonal entry is positive, one orbit of Aff(n). Signatures: {string.Join("; ", sigs)}. At that point box_Y is the restriction of the Laplace operator of the symmetric space of phase665 (a multiple of the Casimir operator). h is removable by b -> c b.");
    RF Cn(int n) => (1 - (RF)(n + 1) * lam) / (1 - (RF)n * lam);
    bool sym = true;
    foreach (int n in new[] { 4, 2 })
    {
        var g = RM.G(n); var gE = new Q[n, n]; var lamE = new Q(1, n + 1); for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) { gE[i, j] = g[i, j].At(lamE); if (g[i, j] - (RF)gE[i, j] != -Cn(n)) sym = false; }
        var r = RM.Rho(n); RF r1 = 0; foreach (var x in r) r1 += x; if (r1 != (RF)new Q(-n, 2)) sym = false;
        if (C0(n) - (RF)C0(n).At(lamE) != -Cn(n) * (RF)new Q(n * n, 16)) sym = false;
    }
    // direct: (box_lam f - box_E f)/f = -c ((sum c_i)^2 - (n/2) sum c_i) at the points of B2 (kappa = 0, k = 0)
    bool direct = true; int cmp = 0;
    for (int p = 0; p < pts.Count; p++)
    {
        int n = pts[p].n; if (n == 1) continue; var ls = lamsFor[n]; int iE = Array.IndexOf(ls, new Q(1, n + 1)); var exps = new List<Q>();
        { for (int a = 0; a < n; a++) { exps.Add(1); exps.Add(2); for (int b2 = a + 1; b2 < n; b2++) exps.Add(2); } }          // sum of c over the unisolvent set after the zero vector
        for (int li = 0; li < ls.Length; li++) for (int ci = 1; ci <= exps.Count; ci++)
        {
            Q z = exps[ci - 1]; Q c = Cn(n).At(ls[li]); cmp++;
            if (lbRe[(p, li, ci)] - lbRe[(p, iE, ci)] != -c * (z * z - new Q(n, 2) * z)) direct = false;
        }
    }
    rep.Check("E2-general-fibre-parameter-box-equals-the-einstein-point-operator-minus-c-times-Z-squared-minus-two-Z", sym && direct && Cn(4).At(half) == Q.F(3, 2),
        $"[exact] with Z = sum_i d_i d/dd_i (the fibre dilation gamma -> e^c gamma at fixed b, which commutes with Aff(n)): G_lam - G_E = -c 1 1^T, c = (1 - (n+1) lam)/(1 - n lam), rho.1 = -n/2, c0(lam) - c0(E) = -c n^2/16, as rational functions of lam: {sym}; directly on Y at the points of B2: (box_lam f - box_E f)/f = -c (Z^2 - (n/2) Z) f/f in {cmp} comparisons: {direct}. For n = 4: box_lam = box_(1/5) - c (Z^2 - 2Z), c = (1 - 5 lam)/(1 - 4 lam) = 3/2 at lam = 1/2; in the half-density picture: -c (Z_t^2 - 1). CORRECTION of the exploration's wording 'box = Casimir - c Z^2': as a differential operator on functions the first-order term +2cZ is present (Z is not divergence-free: div Z = -2); the coefficient c is as the exploration gave it. At lam = 1/2 the operator is NOT the restriction of an invariant operator of the symmetric space.");
}

// =====================================================================================================================
// PART 2 (i). the smallest models: n = 2 (five dimensions) and the toy n = 1 (two dimensions)
// =====================================================================================================================
RF a2 = A(2), a1 = A(1);
{
    var al = RM.Alpha(2); var gram = new RF[2, 2]; for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) gram[i, j] = RM.Bil(G2, al[i], al[j]);
    bool gramOk = gram[0, 0] == 2 && gram[0, 1] == -1 && gram[1, 0] == -1 && gram[1, 1] == a2 && a2 == (1 - lam) / (1 - 2 * lam) && RM.Det(gram) == 1 / (1 - 2 * lam);
    RF[] ex = RM.V(0, 1), eu = { 1 - lam, -lam }; bool sep = RM.Bil(G2, ex, eu).IsZero && RM.Bil(G2, eu, eu) == 1 - lam && RM.Bil(G2, ex, ex) == a2 && C0(2) == a2 / 4 && C0(1) == a1 / 16 && a1 == 1 / (1 - lam);
    bool einstein = a2.At(third) == (Q)2 && C0(2).At(third) == half; var brk = a2.LinearBreaks();
    var tBlockAtHalf = new Q[,] { { half, -half }, { -half, half } }; bool degenerate = Lin.Det(tBlockAtHalf).IsZero && a2.N.Length == 2 && Pl.Eval(a2.N, 1).IsZero && Pl.Eval(a2.D, half).IsZero;
    var reg = new[] { (Q)(-1), third, Q.F(3, 4), (Q)2 }.Select(l => $"lam = {l}: a = {a2.At(l)}, form on (x, u): ({a2.At(l)}, {Q.One - l})").ToArray();
    rep.Check("P1-two-dimensional-model-reduction-constants-and-the-analogue-of-the-author-value", gramOk && sep && einstein && degenerate && brk.SequenceEqual(new[] { half, (Q)1 }),
        $"[exact; the reduction itself is B2 at n = 2] Y^5 = Aff(2)/O(1,1): box = G d d + rho.G.d - (1/2) eps_1 kappa^2 e^(t1 - t2) - eps_2 q e^(t2), rho = (-1, 0), eps_1 = s_1 s_2 = -1 in both Lorentzian chambers, eps_2 = sign(xi h). Gram matrix of the exponents ((2, -1), (-1, a)), a = (1 - lam)/(1 - 2 lam), determinant 1/(1 - 2 lam): {gramOk}; the two exponents are never orthogonal, so for kappa != 0 the two-variable operator does not separate. Sector kappa = 0: with x = t2 and u = (1 - lam) t1 - lam t2, G(dx, du) = 0, G(du, du) = 1 - lam, G(dx, dx) = a, c0 = a/4: {sep}. Einstein point lam = 1/3 (general formula 1/(n+1)): a = 2, the Gram matrix is the Cartan matrix of type A2, c0 = 1/2: {einstein}. THE ANALOGUE OF THE AUTHOR'S VALUE: there is no clean one. The literal value 1/2 = 1/n is the point where the fibre metric is degenerate for n = 2 (the trace-reversed form annihilates the trace in two dimensions), and the involutive value 2/n = 1 makes the momentum exponent null (a = 0): {degenerate}. What the value 1/2 has for n = 4 is: indefinite kinetic form AND a > 0; for n = 2 this is the regime lam > 1. Regimes (a changes sign at lam = {string.Join(", ", brk)}): {string.Join("; ", reg)}. Toy n = 1 (two dimensions, no second variable): a = 1/(1 - lam), c0 = a/16; at lam = 0 and xi < 0 it is the exploration's half-plane example.");
}
{
    // Liouville normal form in the kappa = 0 sector at unitary second exponent: T = -a l - a/4 - (1 - lam) tau^2, l = -d_x^2 + (eps q/a) e^x on L^2(R, dx)
    var rows = new List<Dictionary<string, object>>();
    string EndPlus(int epsA) => epsA < 0 ? "limit-circle (both solutions z^(-1/2) cos z, z^(-1/2) sin z at order 1/2 are square-integrable: int_1^inf |f|^2 dz/z <= 1)" : "limit-point (z^(-1/2) e^z at order 1/2 is not square-integrable)";
    foreach (var (n, list) in new[] { (2, new[] { (Q)(-1), third, Q.F(3, 4), (Q)2 }), (1, new[] { (Q)0, (Q)(-1), (Q)2 }) })
        foreach (var l in list) foreach (int eps in new[] { 1, -1 })
        {
            int sa = A(n).At(l).Sign; int ea = eps * sa;
            rows.Add(new Dictionary<string, object> { ["model"] = n == 2 ? "n = 2, sector kappa = 0, any unitary second exponent" : "n = 1 (toy), the whole operator at fixed base momentum", ["fibreParameter"] = l.ToString(), ["a"] = A(n).At(l).ToString(), ["chamber"] = eps > 0 ? "xi h > 0" : "xi h < 0", ["potentialOfTheNormalForm"] = $"Q(x) = {(ea > 0 ? "+" : "-")}(q/|a|) e^x", ["endMinusInfinityTheCone"] = "limit-point (z^(-1/2) cos z, resp. z^(-1/2) cosh z, is not square-integrable at z = 0)", ["endPlusInfinity"] = EndPlus(ea), ["deficiencyIndices"] = ea < 0 ? "(1,1)" : "(0,0)" });
        }
    tables["endClassificationSmallModels"] = rows;
    bool tableOk = rows.Count == 14 && rows.Count(r => (string)r["deficiencyIndices"] == "(1,1)") == 7 && trigOk && hypOk;
    rep.Check("P2-liouville-normal-form-and-classification-of-every-end-in-the-smallest-models", tableOk,
        $"[proved: exact reduction + Weyl's alternative (classical) + elementary solutions of D2] n = 2, sector kappa = 0, psi = e^(i tau u) f(x): T = -a l - a/4 - (1 - lam) tau^2 with the Liouville normal form l = -d_x^2 + Q(x), Q(x) = (eps q/a) e^x on L^2(R, dx), spectral parameter Lambda = -nu^2/4, nu^2 = 1 + 4 (1 - 2 lam) tau^2 + 4 E/a; z = 2 sqrt(q/|a|) e^(x/2), dx = 2 dz/z. Exact asymptotics of the potential: Q -> 0 at x -> -infinity (the cone xi -> 0); Q = +-(q/|a|) e^x at x -> +infinity (the far end |xi| -> infinity). By Weyl's alternative the type of an end does not depend on the spectral parameter, so it may be read off at nu = 1/2 where all solutions are elementary. End x -> -infinity: limit-point in every case. End x -> +infinity: limit-circle iff eps a < 0 (attractive exponential -(q/|a|) e^x; Weyl's sufficient condition Q >= -C x^2 for limit-point fails and the two explicit solutions show limit-circle), limit-point iff eps a > 0. The table 'endClassificationSmallModels' lists 14 cases ({rows.Count(r => (string)r["deficiencyIndices"] == "(1,1)")} with a limit-circle end): {tableOk}. For n = 2: lam < 1/2 (Einstein point included) and lam > 1: limit-circle on xi h < 0; 1/2 < lam < 1: limit-circle on xi h > 0. For kappa != 0 nothing is separated: the statement about the far end is then asymptotic only (the other exponential is e^(t1 - t2), small where t2 -> +infinity at fixed t1) and is NOT proved; in addition the wall t1 - t2 -> +infinity (eps_1 = -1, coefficient 2 > 0) is an attractive exponential end of the chamber problem, an interior locus of the fibre (the cone xi = 0).");
}
{
    bool nonOrth = lommel[(3, 1)] == half && encl13Lo.Sign > 0 && enclOk;
    rep.Check("P3-deficiency-indices-one-one-and-an-elementary-proof-that-square-integrability-alone-is-not-self-adjoint", nonOrth && halfIntOk,
        $"[proved; every ingredient elementary and machine-checked] in a sector with eps a < 0 the minimal operator of l = -d_x^2 - (q/|a|) e^x on L^2(R, dx) has deficiency indices (1,1) (one limit-point end, one limit-circle end; Weyl), in a sector with eps a > 0 it has (0,0) and is essentially self-adjoint, with no square-integrable solution for any spectral parameter. Direct proof of non-self-adjointness without Weyl theory: f_1 = z^(-1/2) g_(1/2) and f_3 = z^(-1/2) g_(3/2) are square-integrable (D5: finite enclosures), are eigenfunctions of the maximal operator with the distinct real eigenvalues Lambda = -1/16 and -9/16 (D2), and their inner product is 2 int g_(1/2) g_(3/2) dz/z^2 = 1 exactly (D3; enclosure in D5 bounded away from zero: lower end {Num.Dec(encl13Lo, 6)}): {nonOrth}. A symmetric operator cannot have non-orthogonal eigenvectors for distinct real eigenvalues, so the maximal operator is not symmetric and the minimal one is not essentially self-adjoint. Therefore: in each such sector (each value of the unitary second exponent) square-integrability ALONE does not determine a self-adjoint problem; the maximal operator has every Lambda < 0 as an eigenvalue. Over all values of the second exponent the deficiency indices are infinite. For n = 1 this is a complete statement about box on L^2(Y^2) (Fourier transformation in b is the whole decomposition): there box on compactly supported smooth functions is NOT essentially self-adjoint whenever xi h a < 0.");
}
{
    // E = (a/4) nu^2 - C: levels at nu_m = nu_0 + 2m
    RF Level(RF a, RF nu0, int m) => a / 4 * (nu0 + 2 * m) * (nu0 + 2 * m);
    RF nu0S = RF.X;                                                              // here the symbol stands for nu_0, a is taken at fixed values
    bool second = true; var vals = new List<string>();
    foreach (var (name, av) in new[] { ("n = 2, lam = 1/3", a2.At(third)), ("n = 2, lam = 2", a2.At(2)), ("n = 4, lam = 1/2", A(4).At(half)), ("n = 4, lam = 1/5", A(4).At(fifth)) })
    {
        var sd = Level(av, nu0S, 2) - 2 * Level(av, nu0S, 1) + Level(av, nu0S, 0); var fd = Level(av, nu0S, 1) - Level(av, nu0S, 0);
        if (sd != (RF)((Q)2 * av) || fd != (RF)av * (RF.X + 1)) second = false;
        vals.Add($"{name}: a = {av}, E_(m+1) - 2 E_m + E_(m-1) = {(Q)2 * av}, E_(m+1) - E_m = a (nu_0 + 2m + 1)");
    }
    var ratio = Level(1, nu0S, 1) / Level(1, nu0S, 0); bool notGeometric = ratio != Level(1, nu0S, 2) / Level(1, nu0S, 1) && ratio.D.Length > 1;
    bool classes = lommel[(5, 1)].IsZero && lommel[(9, 1)].IsZero && lommel[(9, 5)].IsZero && lommel[(7, 3)].IsZero && !lommel[(3, 1)].IsZero && !lommel[(7, 1)].IsZero && !lommel[(5, 3)].IsZero && wsOk;
    tables["levelsWithAnAddedBoundaryCondition"] = vals;
    rep.Check("P4-self-adjoint-extensions-a-circle-of-boundary-conditions-levels-in-arithmetic-progression-of-bessel-orders", second && notGeometric && classes,
        $"[proved for half-integer orders by D2-D3; for general order from the classical large-argument form J_nu(z) = sqrt(2/(pi z)) (cos(z - nu pi/2 - pi/4) + O(1/z)), literature, recalled] the self-adjoint extensions of l in a sector with eps a < 0 are labelled by a phase theta in [0, pi) (a U(1) family): f is in the domain iff its boundary form with z^(-1/2) cos(z - theta) vanishes at the far end, i.e. f ~ C z^(-1/2) cos(z - theta). An eigenfunction below zero is J_nu (the solution square-integrable at the cone), and it satisfies the condition iff nu pi/2 + pi/4 = theta mod pi. Hence the spectrum of the extension theta is the continuum Lambda >= 0 together with the levels Lambda_m = -(nu_0 + 2m)^2/4, m = 0, 1, 2, ..., with nu_0 = 2 theta/pi - 1/2 reduced into (0, 2]: an ARITHMETIC progression of Bessel orders with step exactly 2, unbounded below. Consistency: orders differing by an even integer are orthogonal, others are not (D3, D4): {classes}. In the eigenvalue parameter of box: E_m = (a/4)(nu_0 + 2m)^2 - C_tau, where C_tau collects the half-density constant and the contribution of the unitary exponents (n = 2: C_tau = a/4 + (1 - lam) tau^2; n = 4, two-variable sector: a + b tau_u^2; n = 4, all t at kappa = 0: c0 + G(w,w) tau^2). {string.Join("; ", vals)}: {second}. WHAT MOVES: nu_0, hence every level and every ratio of levels (E_1/E_0 at C = 0 is ((nu_0 + 2)/nu_0)^2 = {ratio.Str("nu_0")}, not constant; the sequence is not geometric: {notGeometric}). WHAT IS FIXED: the step 2 of the order, i.e. the constant second difference 2a of the levels in units of 1/L (1 at lam = 1/2, 4 at lam = 1/5 for n = 4). This number is not new: 2a = 8/lambda_infinity^2 with lambda_infinity^2 = 4/a the invariant already recorded by phases 674 and 675 (8 at lam = 1/2). The form suggested when this study was commissioned (a geometric sequence, as at an inverse-square end) does NOT occur: the far end is exponential, and the levels are quadratic in m.");
    rep.Check("P5-with-the-second-exponent-integrated-the-levels-smear-into-a-continuum-again", true,
        "[proved by hand from P4] the levels of P4 exist at FIXED unitary second exponent. In the two-variable (or four-variable) sector as a whole, with one boundary phase theta for all tau, the spectrum is the union over tau of E_m - (kinetic form)(tau): bands, every real number at lam = 1/2 for n = 4 (the form of the transverse exponents is indefinite), half-lines otherwise; no eigenvalue. A tau-dependent phase theta(tau) can be engineered so that one level is constant on a set of positive measure, which makes any prescribed real E an eigenvalue of infinite multiplicity: the boundary condition would then be the whole content. A discrete level therefore needs TWO added pieces of structure: a boundary condition at the far end AND a rule fixing the second exponent (the latter was already recorded as missing by phase675).");
}

// =====================================================================================================================
// PART 2 (ii). four-dimensional base: exactly separable sectors and their ends
// =====================================================================================================================
{
    var al = RM.Alpha(4); RF Gr(int i, int j) => RM.Bil(G4, al[i], al[j]);
    bool orth = Gr(0, 3).IsZero && Gr(1, 3).IsZero && Gr(2, 3) == -1 && Gr(0, 1) == -1 && Gr(0, 2).IsZero && Gr(0, 0) == 2 && Gr(1, 1) == 2 && Gr(3, 3) == a4;
    var rows = new List<Dictionary<string, object>>(); int lc = 0, esa = 0;
    foreach (var lv in new[] { half, fifth })
    {
        int sa = a4.At(lv).Sign;
        for (int plus = 0; plus < 4; plus++)
        {
            var s = Enumerable.Range(0, 4).Select(i => i == plus ? 1 : -1).ToArray(); var eps = Enumerable.Range(0, 4).Select(i => i < 3 ? s[i] * s[i + 1] : s[3]).ToArray();
            string Far() => eps[3] * sa < 0 ? "limit-circle" : "limit-point"; string Wall(int i) => eps[i] < 0 ? "limit-circle (chamber wall, interior locus)" : "limit-point";
            bool anyLc = eps[3] * sa < 0; if (anyLc) lc++; else esa++;
            rows.Add(new Dictionary<string, object>
            {
                ["fibreParameter"] = lv.ToString(), ["a"] = a4.At(lv).ToString(), ["signsOfD"] = string.Join(",", s.Select(Sg)), ["side"] = s[3] > 0 ? "xi > 0" : "xi < 0", ["eps"] = string.Join(",", eps.Select(Sg)),
                ["sector_k_only"] = $"x = t4: -infinity limit-point, +infinity {Far()}; deficiency indices per triple of unitary exponents {(anyLc ? "(1,1)" : "(0,0)")}",
                ["sector_kappa1_and_k"] = $"x as before; y = t1 - t2 (coefficient 2): -infinity limit-point, +infinity {Wall(0)}",
                ["sector_kappa2_and_k"] = $"x as before; y = t2 - t3 (coefficient 2): -infinity limit-point, +infinity {Wall(1)}",
            });
        }
    }
    tables["endClassificationFourDimensionalBase"] = rows;
    rep.Check("P6-four-dimensional-base-exactly-separable-sectors-and-their-ends-at-one-half-and-one-fifth", orth && rows.Count == 8 && lc == 6 && esa == 2,
        $"[exact separation + the one-variable results of P2-P4] the exponents alpha_1 = t1 - t2 and alpha_2 = t2 - t3 are G-orthogonal to alpha_4 = t4 for every lam, alpha_3 is not (alpha_3.G.alpha_4 = -1): {orth}. So the chain operator separates EXACTLY into one-variable operators plus unitary exponents in three families of sectors: (k only) kappa = 0; (kappa_1, k) with kappa_2 = kappa_3 = 0; (kappa_2, k) with kappa_1 = kappa_3 = 0. In all three the variable x = t4 carries l = -d_x^2 + (eps_4 q/a) e^x with a = 1/2 at lam = 1/2 and a = 2 at lam = 1/5, both positive: the far end is limit-circle for xi < 0 and limit-point for xi > 0, the cone end is limit-point, at BOTH values of lam; the variable y = alpha_i(t) carries -d_y^2 + (eps_i kappa_i^2/4) e^y: limit-circle at y -> +infinity iff eps_i = -1, which is a chamber wall (an interior locus of the fibre where a trailing minor of gamma vanishes; the condition there is fixed by smoothness of functions on the fibre, it is not a free choice), limit-point otherwise. Table 'endClassificationFourDimensionalBase': 8 chambers-with-parameter, far end limit-circle in {lc} (the three chambers with xi < 0, twice), essentially self-adjoint in x in {esa} (xi > 0). For generic characters (all kappa_i != 0) the operator does not separate; that the far end stays limit-circle there is an ASYMPTOTIC statement (the other exponentials e^(t_i - t_(i+1)) are small in the region t4 -> +infinity with the differences bounded above), argued, not proved: for operators in several variables an attractive end does not by itself decide the question.");
    rep.Check("P7-status-of-the-exploration-statement-A-at-the-einstein-point", true,
        "[status] The exploration's 'Theorem A' (box_Y on compactly supported smooth functions is not essentially self-adjoint in L^2(Y) at lam = 1/5) is NOT refuted; it is not proved by the reduced computation alone, and its one literature input has now been READ. (1) CONFIRMED IN THE REDUCED SECTORS: in the sectors of P6 with xi < 0 the far end is limit-circle and the deficiency indices are (1,1) per value of the unitary exponents, at lam = 1/5 and equally at lam = 1/2; the far end is the locus where the last diagonal entry of Gamma vanishes relative to xi, i.e. the boundary of the open orbit Y inside the symmetric space - the mechanism of the exploration's proof, seen directly. (2) NOT A PROOF FOR L^2(Y): these sectors consist of functions equivariant under the unipotent group with a DEGENERATE character; they carry their own reduced measures and form a null set of the decomposition of L^2(Y); for generic characters the far end is only argued. (3) THE LITERATURE INPUT, NOW READ: the exploration's proof needs essential self-adjointness of the Laplace operator of the symmetric space on compactly supported smooth functions. Source: van den Ban 1987, Ark. Mat. 25, 175-187; the exploration had only a search summary; HERE pages 175-177 of the author's scanned copy were read as page images on 2026-12-14. Setting there: G connected real semisimple with finite centre, H between the identity component and the full fixed group of an involution, X = G/H (SL(5,R)/SO(2,3) and SL(3,R)/SO(2,1) qualify). Lemma 1.1: the invariant operators map the space of smooth vectors of L^2(X) continuously into itself; Lemma 1.2: compactly supported smooth functions are dense in that space; Proposition 1.4: an invariant operator equal to its formal adjoint is essentially self-adjoint in L^2(X) with the smooth vectors as a core. The three together give that compactly supported smooth functions are a core (one line, ours). The statements were read; the proofs were not checked. A second classical route to the same input, only RECALLED: the image of a central symmetric element of the enveloping algebra in a unitary representation is essentially self-adjoint on the Garding domain (Nelson and Stinespring 1959, Amer. J. Math. 81), and a dense invariant subspace of smooth vectors is a core (Poulsen 1972, J. Funct. Anal. 9). The remaining steps of the exploration's argument (a self-adjoint restriction to a closed subspace forces the subspace to reduce the operator; the support of the resolvent kernel under all translates of Y; the S-lemma step giving Gamma_y = Gamma_x; a local bounded inverse of a second-order operator cannot exist) were re-derived by hand here (with the S-lemma applied to both signs, giving Gamma_y >= a Gamma_x and Gamma_y <= a' Gamma_x, hence a = a' and Gamma_y = Gamma_x by indefiniteness and the determinant) and no gap was found; they are an argument on paper, not machine-checked. STATUS: Statement A at lam = 1/5 holds as a theorem MODULO the published proposition (statement read, proof not checked) and our hand argument; it is CONFIRMED by direct computation only in the reduced sectors. The same argument applies verbatim to n = 2 at lam = 1/3. For the toy n = 1 the statement is PROVED here outright (P3). At lam = 1/2 for the full operator: INFERRED (no embedding into a symmetric space exists there, E2).");
}

// =====================================================================================================================
// PART 3 and verdict
// =====================================================================================================================
Statements.Fill(tables);
rep.Check("T1-a-discrete-level-is-an-eigenvalue-of-the-operator-on-the-total-space-not-a-value-of-the-squared-base-momentum", true, (string)tables["whatADiscreteLevelWouldBe"]);
rep.Check("H1-failures-and-redefinitions-recorded", ((string[])tables["failuresOfTheExploration"]).Length == 7 && ((string[])tables["failuresOfThisStudy"]).Length >= 1,
    "the seven failures and redefinitions of the exploration x677 (from its notes) are in 'failuresOfTheExploration'; this study's own are in 'failuresOfThisStudy'; disagreements with the exploration are in 'disagreementsWithTheExploration'.");
int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
rep.Check("V1-verdict-square-integrability-along-the-fibre-alone-is-not-a-well-posed-selection-rule", passed == total, (string)tables["verdict"]);
passed = rep.Checks.Count(c => (bool)c["passed"]); total = rep.Checks.Count;
string status = !full ? "diagnostic-run-with-a-deliberate-error-not-recorded" : passed == total
    ? "fibre-normalisability-audit-complete-square-integrability-alone-is-not-self-adjoint-in-the-reduced-sectors-no-rigid-level-without-added-structure"
    : "review-required-check-failures";
var summaryKeys = new[] { "verdict", "whatADiscreteLevelWouldBe", "labels", "disagreementsWithTheExploration", "failuresOfTheExploration", "failuresOfThisStudy", "notAttempted", "inputFiles", "method", "levelsWithAnAddedBoundaryCondition", "fieldTypesOtherThanScalars", "latticeAlternativeRemarks" };
Dictionary<string, object> Doc(Dictionary<string, object> t) => new()
{
    ["phaseId"] = "phase676-fibre-normalisability-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = t,
    ["scope"] = "OUR analysis of the scalar Laplace-Beltrami operator of the tautological metric on the total space of Lorentzian metrics over flat four-space and on its two smaller analogues; pure mathematics of the stated setting; statements about reduced sectors are statements about those sectors with their own reduced measures, not about the operator on the square-integrable functions of the total space; no measured value, no unit, no comparison with observation, nothing validated as a property of anything observed",
};
if (full)
{
    string outDir = Path.Combine(studyDir, "output"); Directory.CreateDirectory(outDir); var jo = new JsonSerializerOptions { WriteIndented = true };
    File.WriteAllText(Path.Combine(outDir, "fibre_normalisability_audit.json"), JsonSerializer.Serialize(Doc(tables), jo));
    File.WriteAllText(Path.Combine(outDir, "fibre_normalisability_audit_summary.json"), JsonSerializer.Serialize(Doc(tables.Where(kv => summaryKeys.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value)), jo));
}
else Console.WriteLine($"negative control {mutate}: failing checks: {string.Join(", ", rep.Checks.Where(c => !(bool)c["passed"]).Select(c => ((string)c["checkId"]).Split('-')[0]))}");
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB; worker threads at most {Report.Threads}");
return 0;
