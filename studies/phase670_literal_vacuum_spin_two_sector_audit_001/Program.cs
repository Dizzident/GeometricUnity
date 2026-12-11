using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using P665;
using P666;
using P667;
using P670;

// Phase670: the spin-two-type sector of the fluctuation operator around the literal vacuum of phase665 at fixed base
// momentum: multiplicity spaces U_l of the stabiliser, the diagonal block on U_2, the closed non-unitary sector built on
// Sym^2(W), the transverse-traceless degree-one mode, and sign statements for the zero-frequency form.
// Exact arithmetic only in every verdict. No measured value, no unit, no comparison with observation anywhere.
ThreadPool.SetMinThreads(Report.Threads, Report.Threads); ThreadPool.SetMaxThreads(Report.Threads, Report.Threads);
if (OperatingSystem.IsLinux()) { try { Process.GetCurrentProcess().ProcessorAffinity = (IntPtr)0xF; } catch (Exception) { } }
var rep = new Report();
string studyDir = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar)))))!;
if (!File.Exists(Path.Combine(studyDir, "Phase670LiteralVacuumSpinTwoSectorAudit.csproj"))) studyDir = Path.Combine(Directory.GetCurrentDirectory(), "studies", "phase670_literal_vacuum_spin_two_sector_audit_001");
string outDir = Path.Combine(studyDir, "output"); Directory.CreateDirectory(outDir);
static T[] RunJobs<T>(IReadOnlyList<Func<T>> jobs) { var r = new T[jobs.Count]; Parallel.For(0, jobs.Count, Report.PO, i => r[i] = jobs[i]()); return r; }
static string J<T>(IEnumerable<T> xs) => string.Join(",", xs);
static void Release() { System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce; GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); }
void Log(string s) => Console.WriteLine($"  .. {s} ({rep.Clock.Elapsed.TotalSeconds:F1}s; {Process.GetCurrentProcess().WorkingSet64 / (1024 * 1024)} MiB)");
string[] secNames = MultSpace.SecNames;
static string Dec(Q q, int digits = 12) { var sc = BigInteger.Pow(10, digits); var v = BigInteger.Divide(q.N * sc, q.D); var s = BigInteger.Abs(v).ToString().PadLeft(digits + 1, '0'); return (v.Sign < 0 ? "-" : "") + s[..^digits] + "." + s[^digits..]; }

// ================================================================ A1: geometry and the stabiliser of the ray
var geoT = new Geo("T", new[] { -1, -1, -1, 1 }); var geoS = new Geo("S", new[] { 1, -1, -1, -1 });
var half = Q.F(1, 2);
{
    bool ok = true; var det = new List<string>();
    foreach (var g in new[] { geoT, geoS })
    {
        int posG = g.G.Count(x => x > 0), negG = g.G.Count(x => x < 0); var ein = g.EinsteinConstant();
        bool gok = g.BasisOk && g.GramDiagonal && posG == 8 && negG == 6 && g.TorsionFree() && g.MetricCompatible() && ein != null && ein.Value == Q.F(-5, 4) && g.NormInv(g.Nu, g.Nu) == half;
        ok &= gok; det.Add($"side {g.Side}: eta ({J(g.Eta)}), Gram ({J(g.G)}), signature ({posG},{negG}), Ric = ({ein}) g, g^-1(nu,nu) = {g.NormInv(g.Nu, g.Nu)}");
    }
    rep.Check("A1-geometry-of-phase667-both-sides", ok, "phase667's geometry class (linked): scaled integer frame, ray axis 3, side T eta = (-,-,-,+), side S eta = (+,-,-,-). " + string.Join(" | ", det));
}
{
    // which frame directions of gl(4) fix the ray covector p = omega theta^3 (p X = 0 iff row 3 of X vanishes)
    var g = geoT; var symFix = new List<string>(); var rows = new List<Q[]>();
    for (int a = 4; a < 14; a++) { var m = g.M4(a); rows.Add(Enumerable.Range(0, 4).Select(i => m[3, i]).ToArray()); if (Enumerable.Range(0, 4).All(i => m[3, i].IsZero)) symFix.Add(g.Names[a]); }
    var ech = new Echelon(); foreach (var r in rows) ech.Add(r); int symFixDim = 10 - ech.Dim;
    // the combination of D2 and I with vanishing row 3 (the spatial trace)
    var d2 = g.M4(12); var id = g.M4(13); Q t = -d2[3, 3] / id[3, 3]; var sp = new Q[4, 4]; for (int i = 0; i < 4; i++) sp[i, i] = d2[i, i] + t * id[i, i];
    bool spatialTrace = sp[3, 3].IsZero && sp[0, 0] == sp[1, 1] && sp[1, 1] == sp[2, 2] && !sp[0, 0].IsZero;
    // mixed directions X_i = S_i3 + t_i K_i3 with vanishing row 3: not symmetric; they vanish on W = ker p
    var mixed = new List<string>(); bool mixedOk = true; int[] sAx = { 6, 8, 9 }, kAx = { 2, 4, 5 };
    for (int i = 0; i < 3; i++)
    {
        var s = g.M4(sAx[i]); var k = g.M4(14 + kAx[i]); Q ti = -s[3, i] / k[3, i]; var x = new Q[4, 4]; for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) x[a, b] = s[a, b] + ti * k[a, b];
        bool row3 = Enumerable.Range(0, 4).All(b => x[3, b].IsZero); bool onlyCol3 = true; for (int a = 0; a < 4; a++) for (int b = 0; b < 3; b++) if (!x[a, b].IsZero) onlyCol3 = false;
        bool sym = true; for (int a = 0; a < 4; a++) for (int b = 0; b < 4; b++) if (x[a, b] * (Q)(g.Eta[a]) != x[b, a] * (Q)(g.Eta[b])) sym = false;
        mixedOk &= row3 && onlyCol3 && !sym && !x[i, 3].IsZero; mixed.Add($"{g.Names[sAx[i]]} + ({ti}) {g.Names[14 + kAx[i]]}");
    }
    // [S,S] has a non-zero component in so(3)
    var comm = new List<string>(); bool ssInK = false;
    foreach (var (a, b) in new[] { (4, 5), (4, 7), (5, 7), (4, 10) }) { var kc = Enumerable.Range(14, 6).Where(k => !g.C[a, b, k].IsZero).Select(k => $"({g.C[a, b, k]}) {g.Names[k]}").ToList(); bool pureK = Enumerable.Range(0, 14).All(c => g.C[a, b, c].IsZero); if (kc.Count > 0 && pureK) ssInK = true; comm.Add($"[{g.Names[a]},{g.Names[b]}] = {string.Join(" + ", kc)}"); }
    bool ok = symFix.Count == 5 && symFixDim == 6 && spatialTrace && mixedOk && ssInK;
    rep.Check("A2-stabiliser-of-the-ray-and-why-spin-needs-the-extra-term", ok, $"side T, p = omega theta^3: frame directions of Sym with p S = 0: {J(symFix)} (5 traceless spatial), and the kernel of S -> p S on Sym has dimension {symFixDim} (the sixth is the spatial trace D2 + ({t}) I = {sp[0, 0]} diag(1,1,1,0): {spatialTrace}); the three remaining directions fixing p are the MIXED X_i = {string.Join("; ", mixed)}, not symmetric, non-zero only in column 3, hence zero on W = ker p and on every tensor power of W: {mixedOk}. COUNT: 6 symmetric + 3 mixed (the hand-over text said \"7 symmetric directions\"; the exploration's pre-run file lists \"five traceless spatial, the spatial trace, and X_i\"). Commutators of spatial symmetric directions lie in so(3) and are non-zero: {string.Join("; ", comm)}: {ssInK}. Hence no representation of the stabiliser has all spatial symmetric directions acting by zero while so(3) acts with spin > 0: the sum over the directions fixing p of sigma(theta^a) M F(e_a) cannot vanish for spin > 0 [proved].");
}
// no finite-dimensional representation of gl(3) restricts to so(3) as D_2 alone (recalled classification + enumeration)
{
    var dims = new SortedSet<int>(); for (int p = 0; p <= 6; p++) for (int q = 0; q <= 6; q++) dims.Add((p + 1) * (q + 1) * (p + q + 2) / 2);
    bool no5 = !dims.Contains(5) && dims.Where(d => d <= 5).SequenceEqual(new[] { 1, 3 });
    rep.Check("A3-no-finite-dimensional-representation-restricting-to-spin-two-alone", no5, $"RECALLED: finite-dimensional representations of sl(3) are completely reducible with irreducible dimensions (p+1)(q+1)(p+q+2)/2; COMPUTED: those of dimension at most 5 are {J(dims.Where(d => d <= 5))} (trivial and the two 3-dimensional ones, restricting to so(3) as D_0 and D_1), so no representation of dimension 5 restricts to D_2 alone: {no5}. Smallest ones containing D_2 with the mixed directions trivial: Sym^2(W) and its dual (D_0 + D_2, dimension 6), traceless End(W) (D_1 + D_2, dimension 8); they are non-unitary (the spatial symmetric directions act by real symmetric matrices). RECALLED, not checked here: unitary representations of the stabiliser containing D_2 are infinite-dimensional and contain infinitely many spins.");
}

// ================================================================ Clifford tables and linked-routine equivalence
var clTm = new Cl(geoT.G, -1); clTm.Prebuild(Report.Threads, Enumerable.Range(0, 14).ToArray()); var calcTm = new Calc(geoT, clTm);
{
    bool r1 = Enumerable.Range(0, 6).All(k => new RhoMat(Geo.IntScaled(geoT.K[k]).A).SelfTest(500)) && Enumerable.Range(0, 4).All(m => new RhoMat(Geo.IntScaled(geoT.Lam[m]).A).SelfTest(500));
    bool r2 = Tilde.SelfTest(clTm, 3000);
    rep.Check("S0-own-sparse-routines-equal-the-linked-ones", r1 && r2, $"this phase's delegate-free column routines for rho(A) and for the tilde maps N, N', sigma reproduce phase666's linked Curved.RhoColumn and Cl.TildeColumn on pseudo-random basis vectors (10 matrices x 500 and 3000 x 3 columns): {r1}, {r2}");
}

// ================================================================ B: multiplicities
var chr = new MultSpace.Characters();
int[] mlExpected = { 3904, 9728, 11264, 9024, 5184, 2048, 512, 64 };
var msT = new Dictionary<int, MultSpace>();
for (int l = 0; l <= 7; l++) msT[l] = MultSpace.Build(geoT, l);
var msS2 = MultSpace.Build(geoS, 2); var msS0 = MultSpace.Build(geoS, 0);
Log("bases");
{
    var ml = Enumerable.Range(0, chr.LMax + 1).Select(l => chr.Mult(l)).ToArray(); long tot = 0; for (int l = 0; l < ml.Length; l++) tot += (2L * l + 1) * ml[l];
    var bySec = Enumerable.Range(0, ml.Length).Select(l => Enumerable.Range(0, 4).Select(s => chr.Mult(l, q: s % 2, part: s / 2)).ToArray()).ToArray();
    bool ok = chr.LMax == 7 && ml.SequenceEqual(mlExpected) && tot == 229376 && chr.Total == 229376 && bySec[2].SequenceEqual(new[] { 2784, 2856, 2848, 2776 }) && bySec[0].SequenceEqual(new[] { 944, 1036, 1008, 916 });
    rep.Check("B1-multiplicities-by-characters", ok, $"multiplicity of D_l in V = m* (x) Lambda(m) (dimension {chr.Total}) by a weight count of the complexified stabiliser so(3): m_l = ({J(ml)}) for l = 0..{chr.LMax}; sum (2l+1) m_l = {tot}. By sector (k,P+),(k,P-),(p,P+),(p,P-): " + string.Join("; ", Enumerable.Range(0, ml.Length).Select(l => $"l={l}: {J(bySec[l])}")) + $". l = 2 by Clifford degree: ({J(Enumerable.Range(0, 15).Select(k => chr.Mult(2, k: k)))}); degree one: {chr.Mult(2, k: 1)} = {chr.Mult(2, k: 1, q: 0, r: 0)} (P+, index-3 even) + {chr.Mult(2, k: 1, q: 0, r: 1)} (P+, index-3 odd) + {chr.Mult(2, k: 1, q: 1)} (P-) [proved: character count]");
    rep.Table("multiplicities", ml, true); rep.Table("multiplicitiesBySector", bySec, true);
    bool okB = true; var det = new List<string>();
    foreach (var m in msT.Values.Concat(new[] { msS2, msS0 }))
    {
        int l = m.L; bool deg = Enumerable.Range(0, 15).All(k => m.ByDegree[k] == chr.Mult(l, k: k));
        bool sec = Enumerable.Range(0, 4).All(s => m.SecIdx[s].Length == chr.Mult(l, q: s % 2, part: s / 2));
        bool t3 = Enumerable.Range(0, 4).All(s => m.SecIdx[s].Count(i => m.T3[i] == 0) == chr.Mult(l, q: s % 2, r: 0, part: s / 2));
        bool o = m.T.Count == chr.Mult(l) && m.UpperBound == m.T.Count && m.Failures == 0 && deg && sec && t3; okB &= o;
        det.Add($"side {m.Geo.Side} l={l}: classes ({J(m.GoodClasses)}), candidates {m.CandidateDim} in {m.BlockCount} blocks (largest {m.LargestBlock}), kernel mod p {m.UpperBound}, verified exactly {m.T.Count}, failures {m.Failures}, max |entry| {m.MaxEntry}, non-zeros {m.NonZeros}, sectors ({J(m.SecIdx.Select(x => x.Length))}), agrees with the characters by degree / sector / index-3 class: {deg}/{sec}/{t3}");
    }
    rep.Check("B2-verified-integer-bases-of-the-multiplicity-spaces", okB, "U_l = { v : rho(K_c) v = 0, Cas v = -l(l+1) v } (zero-weight slice of the compact generator K_c = K_01 on side T, K_12 on side S; Cas = sum eta_i eta_j rho(K_ij)^2 over the stabiliser), restricted to the index classes on which the rotations by pi act as on the zero-weight vector of D_l; kernel modulo 2^31-1 block by block, rational reconstruction, EVERY vector verified in exact integers under K_c and the Casimir (lower bound); the character count is the exact dimension (upper bound) [proved]. OWN EXTENSION: bases for all l = 0..7 on side T (the exploration built l = 0, 1, 2) and l = 0, 2 on side S. " + string.Join(" | ", det));
    rep.Table("basisDimensions", msT.ToDictionary(kv => $"T l={kv.Key}", kv => (object)kv.Value.SecIdx.Select(x => x.Length).ToArray()), true);
}

// ================================================================ B0: the form builder against phase667's own builder
{
    var inv = new StabInv(geoT); var b667 = new Build(geoT, clTm, inv, calcTm);
    var mine = new FormBuilder(MultSpace.FromVectors(geoT, 0, inv.T), clTm, calcTm, false);
    bool same = true; long entries = 0;
    for (int s = 0; s < 4; s++)
    {
        var a = b667.Secs[s]; var b = mine.Secs[s]; if (a.N != b.N) { same = false; continue; }
        for (int i = 0; i < a.N; i++) for (int j = 0; j < a.N; j++)
            {
                entries += 6;
                if (a.G[i, j] != b.G[i, j] || a.Hn[i, j] != b.Hn[i, j] || a.An[i, j] * b.Ad != b.An[i, j] * a.Ad || a.AIn[i, j] * b.AId != b.AIn[i, j] * a.AId || a.Bn[i, j] * b.Bd != b.Bn[i, j] * a.Bd) same = false;
                if ((BigInteger)a.Csn[i, j] * b.Csd != (BigInteger)b.Csn[i, j] * a.Csd) same = false;
            }
    }
    rep.Check("B0-form-builder-equals-phase667-on-its-own-basis", same && inv.T.Count == 3904, $"control of this phase's builder: on phase667's own basis of the 3904 stabiliser invariants (linked StabInv) the forms G, H, A_nu, A_I, B, C_s built here coincide entry by entry ({entries} entries, as rationals) with phase667's linked Build, where al_nu = 4 and al_I = -2 were SOLVED for; here they are inserted and the symmetry of C_s is checked: {same}");
}

Release();
// ================================================================ builds on side T, eps = -1
var fbT0 = new FormBuilder(msT[0], clTm, calcTm, true); var fbT1 = new FormBuilder(msT[1], clTm, calcTm, true); var fbT2 = new FormBuilder(msT[2], clTm, calcTm, true);
Log("forms T eps=-1 l=0,1,2");
string BuildLine(FormBuilder f) => $"l={f.Ms.L} {f.Geo.Side} eps={f.Cl.Eps}: images outside U_l (per operator {J(FormBuilder.OpNames.Skip(1))}): ({J(f.ClosureFailures.Skip(1))}); entries between different sectors ({J(f.CrossSector)}); Clifford-parity violations ({J(f.ParityViolations)}); index-3-parity violations ({J(f.T3Violations)}); degree-changing entries of G, H ({J(f.DegreeChanging)}); G, H symmetric and A_nu, A_I, B antisymmetric: {f.Symmetries}; C_s = C + C_K - 2 A_nu + A_I symmetric: {f.CsSymmetric} (stored over {f.Csd})";
bool BuildOk(FormBuilder f) => f.ClosureFailures.All(x => x == 0) && f.CrossSector.All(x => x == 0) && f.ParityViolations.All(x => x == 0) && f.T3Violations.All(x => x == 0) && f.DegreeChanging.All(x => x == 0) && f.Symmetries && f.CsSymmetric;
rep.Check("C0-diagonal-block-closes-on-U_l-operator-level", BuildOk(fbT0) && BuildOk(fbT1) && BuildOk(fbT2), "the ray-gauge operator of phase667 ACTING ON VALUES (A_nu, A_I, B, H, C_s) maps U_l into U_l: for every basis vector and every operator the image, raised to upper components, is annihilated by rho(K_c) and by Cas + l(l+1) in exact integers, and has the sector labels of its source. This is the DIAGONAL BLOCK D_l: it commutes with the stabiliser, so it is a well-defined operator on U_l, but it is the true operator of a closed sector only for l = 0 (A2). G, H even and A_nu, A_I, B, C_s odd under the Clifford parity; only B changes the index-3 parity; G and H preserve the Clifford degree. " + BuildLine(fbT0) + " | " + BuildLine(fbT1) + " | " + BuildLine(fbT2));

if (args.Contains("probe")) { Probe.Run(fbT2, args); return 0; }

// ================================================================ C: structure of the differential-algebraic system
var pts = new[] { (Q.F(3, 7), Q.F(2, 5), Q.F(5, 3), Q.F(1, 10)), (Q.F(-11, 4), Q.F(1, 3), Q.F(7, 2), (Q)2) };
Structure Full(Sec s, bool regular)
{
    var st = Structure.Ranks(s); if (!st.Ok) return st;
    st.Compressions(s); st.Index1a = st.Index1(s, pts[0].Item4); st.Index1b = st.Index1(s, pts[1].Item4);
    if (regular) st.Regular = Structure.RegularAt(s, pts[0].Item1, pts[0].Item2, pts[0].Item3, pts[0].Item4) && Structure.RegularAt(s, pts[1].Item1, pts[1].Item2, pts[1].Item3, pts[1].Item4);
    return st;
}
var stJobs = new List<Func<Structure>>();
foreach (var f in new[] { fbT2, fbT0, fbT1 }) for (int s = 0; s < 4; s++) { var sec = f.Secs[s]; stJobs.Add(() => Full(sec, true)); }
var stAll = RunJobs(stJobs); var stT2 = stAll.Take(4).ToArray(); var stT0 = stAll.Skip(4).Take(4).ToArray(); var stT1 = stAll.Skip(8).Take(4).ToArray();
Log("structure T eps=-1");
string StLine(Structure[] st) => string.Join("; ", Enumerable.Range(0, 4).Select(s => $"{secNames[s]}: dim {st[s].Dim}, N = {st[s].N} = {st[s].RankByT3[0]} + {st[s].RankByT3[1]} by index-3 class ({st[s].Status}), dim ker = {st[s].KernelDim} (max |entry| {st[s].MaxEntry})"));
string CpLine(Structure[] st) => string.Join("; ", Enumerable.Range(0, 4).Select(s => $"{secNames[s]}: non-zero entries of the compressions of B, C_s, A_I to ker A_nu: {st[s].BNonZero}, {st[s].CsNonZero}, {st[s].AINonZero} of {st[s].Pairs}; (H - cG) non-degenerate on ker A_nu at x0 = 1/10, 2 (mod 2^31-1): {st[s].Index1a}, {st[s].Index1b}; pencil of full rank at two rational points (mod 2^31-1): {st[s].Regular}"));
bool CpOk(Structure[] st) => st.All(x => x.Ok && x.BNonZero == 0 && x.CsNonZero == 0 && x.AINonZero == 0 && x.Index1a == true && x.Index1b == true && x.Regular == true);
int[] nExpected = { 1494, 1556, 1560, 1500 }, n0Expected = { 498, 580, 566, 492 };
rep.Check("B3-l0-control-through-the-new-code-path", stT0.Select(x => x.N).SequenceEqual(n0Expected) && fbT0.Secs.Select(x => x.N).SequenceEqual(new[] { 944, 1036, 1008, 916 }) && CpOk(stT0), $"U_0 built by the zero-weight / Casimir route (a different basis of the space of phase667) and this phase's builder: sector dimensions ({J(fbT0.Secs.Select(x => x.N))}), N = rank A_nu = ({J(stT0.Select(x => x.N))}), total {stT0.Sum(x => x.N)} [phase667: 498, 580, 566, 492, total 2136]. " + CpLine(stT0));
rep.Check("C1-spin-two-diagonal-block-ranks-exact-side-T-eps-minus", stT2.All(x => x.Ok) && stT2.Select(x => x.N).SequenceEqual(nExpected), $"N = rank A_nu on U_2 as EXACT ranks (rank modulo two primes = lower bound; exactly verified integer kernel of complementary dimension = upper bound): {StLine(stT2)}. Total N = {stT2.Sum(x => x.N)} of 11264; algebraic part dim ker A_nu = {stT2.Sum(x => x.KernelDim)}");
rep.Check("C2-spin-two-diagonal-block-compressions-vanish-no-finite-singular-point", CpOk(stT2), "side T, eps = -1, U_2: " + CpLine(stT2) + ". Hence in the diagonal block the coefficient of s~^N in det(s~ A_nu + sig~ A_I + i omega B + C_s + x0 (H - cG)) is det(A_nu on its range) x det(x0 (H - cG) on ker A_nu), independent of omega and sig~: index 1 wherever (H - cG) is non-degenerate on ker A_nu, exactly N exponents at every omega, and NO finite singular point; omega = 0 regular singular, infinity irregular [proved for the compressions; the determinant argument is phase667's, inferred]");
rep.Check("C5-l1-diagonal-block", stT1.All(x => x.Ok) && stT1.Sum(x => x.N) == 5308 && CpOk(stT1), $"U_1 (dimension {msT[1].T.Count}): {StLine(stT1)}; total N = {stT1.Sum(x => x.N)}. " + CpLine(stT1));
rep.Table("rankAnu", new Dictionary<string, object> { ["T eps=-1 l=0"] = stT0.Select(x => x.N).ToArray(), ["T eps=-1 l=1"] = stT1.Select(x => x.N).ToArray(), ["T eps=-1 l=2"] = stT2.Select(x => x.N).ToArray() }, true);
{
    var edges = fbT2.Secs.Select(Structure.DegreeEdges).ToArray(); var degs = fbT2.Secs.Select(s => s.Deg.Distinct().OrderBy(d => d).Select(d => (d, s.Deg.Count(x => x == d))).ToArray()).ToArray();
    (int, int)[] chainK = { (1, 2), (2, 5), (5, 6), (6, 9), (9, 10), (10, 13) }, chainP0 = { (0, 3), (3, 4), (4, 7), (7, 8), (8, 11), (11, 12) }, chainP1 = { (3, 4), (4, 7), (7, 8), (8, 11), (11, 12) };
    bool ok = edges[0].SequenceEqual(chainK) && edges[1].SequenceEqual(chainK) && edges[2].SequenceEqual(chainP0) && edges[3].SequenceEqual(chainP1) && degs[0].Any(x => x.d == 14 && x.Item2 == 1) && !edges[0].Any(e => e.Item2 == 14);
    var s0 = fbT2.Secs[0]; int i14 = Array.IndexOf(s0.Deg, 14); bool h14 = i14 >= 0 && s0.Hn[i14, i14] == 0;
    rep.Check("C4-degree-chain-of-the-first-order-part", ok && h14, "Clifford degrees coupled by A_nu, A_I, B, C_s (exact): " + string.Join(" | ", Enumerable.Range(0, 4).Select(s => $"{secNames[s]}: degrees (dims) {string.Join(" ", degs[s].Select(x => $"{x.d}({x.Item2})"))}; coupled pairs {string.Join(" ", edges[s].Select(e => $"{e.Item1}-{e.Item2}"))}")) + $". Sector (k,P+): chain 1-2-5-6-9-10-13; the single degree-14 vector is NOT coupled to anything by the first-order part (as phase667 found for l = 0) and H vanishes on it ({h14}): a separate algebraic 1 x 1 block x0 (0 - c) G");
}

// ================================================================ F1: sign structure of G and the spectral bound
int signViolTm = FormBuilder.SignRuleViolations(geoT, clTm);
int specT2 = fbT2.SpectrumViolations(), specT1 = fbT1.SpectrumViolations();
{
    bool uniform = true; foreach (var s in fbT2.Secs.Concat(fbT1.Secs)) { int sg = s.S % 2 == 0 ? 1 : -1; for (int i = 0; i < s.N; i++) if (Math.Sign(s.G[i, i]) != sg) uniform = false; }
    var table = Enumerable.Range(0, 15).Select(k => $"{k}: {J(Whole.ThreeH(k).Select(x => Q.F(x, 3)))}");
    rep.Check("F1-sign-of-G-and-spectral-bound-on-U_2", signViolTm == 0 && specT2 == 0 && specT1 == 0 && uniform && Enumerable.Range(0, 15).SelectMany(k => Whole.ThreeH(k)).Min() == -144, $"eps = -1, side T: on all 229376 monomials theta_b (x) e_J the sign of G is (-1)^(number of indices 0,1,2 carried) (violations {signViolTm}); every basis vector of U_l lies in one index class, so G = s E on each sector with E a positive-definite Gram matrix and s = +1 on P+, -1 on P- (diagonal signs uniform: {uniform}) [proved]. Spectral bound: for every basis vector of U_2 and of U_1 the product over the table values of phase666 for its Clifford degree (existing components only) of (H - value) vanishes in the full space (violations {specT2}, {specT1}); least table value {Enumerable.Range(0, 15).SelectMany(k => Whole.ThreeH(k)).Min() / 3} (= -48 required: {Enumerable.Range(0, 15).SelectMany(k => Whole.ThreeH(k)).Min() == -144}); so E (H + 48) >= 0 on every sector of U_2 and U_1 [proved]. Table (degree: values): " + string.Join("; ", table));
}

// ================================================================ D: the closed sector on Sym^2(W)
var sym2 = new Sym2(msT[0], msT[2], clTm, 2); Log("Sym^2(W) coupling");
{
    bool nonClosed = Enumerable.Range(0, 4).All(s => sym2.Count(sym2.X02, s) > 0 && sym2.Count(sym2.X20, s) > 0);
    bool ok = sym2.ConventionOk && sym2.RepOk && !sym2.TracelessProjectionIsRep && nonClosed && sym2.Closure02 == 0 && sym2.Closure22 == 0 && sym2.Closure20 == 0 && sym2.Cross == 0 && sym2.WordFailures == 0;
    rep.Check("A4-naive-restriction-to-spin-two-is-not-closed-the-construction-on-Sym2W-is", ok, $"(i) representation level: X -> (y -> X y + y X^t) is a representation of gl(3) on the 6-dimensional Sym^2(W) (all 81 commutators on 6 basis tensors: {sym2.RepOk}); its traceless projection on the 5-dimensional traceless part is NOT a representation of the spatial symmetric directions ({!sym2.TracelessProjectionIsRep}; first defect: {sym2.RepDefect}); the trace parts e_a z + z e_a = c_a delta + y_a are c_a = {{{sym2.TraceParts}}} (scaled frame). (ii) operator level: the coupling X_0 has non-zero blocks U_2 -> U_0 and U_0 -> U_2 in every sector (non-zero entries X02: {J(Enumerable.Range(0, 4).Select(s => sym2.Count(sym2.X02, s)))}; X20: {J(Enumerable.Range(0, 4).Select(s => sym2.Count(sym2.X20, s)))}; X22: {J(Enumerable.Range(0, 4).Select(s => sym2.Count(sym2.X22, s)))}), so the true operator of a mode whose polarisation has a spin-two part does NOT preserve the spin-two part: \"the ray-gauge operator restricted to spin two\" is not a closed sector, it is the polarisation-independent diagonal part (C0). (iii) the corrected construction closes: for every basis vector of U_2 the image (X_0 M)(delta) lies in U_0 (failures {sym2.Closure02}) and the part of (X_0 M)(z) coming from v lies in U_2 (failures {sym2.Closure22}); for every basis vector of U_0 the part of (X_0 M)(z) coming from u lies in U_2 (failures {sym2.Closure20}); entries between different sectors: {sym2.Cross}. Convention: rho(K_ij) acts on the axes e_0, e_1, e_2 as E_ij - E_ji ({sym2.ConventionOk}); M(y) for traceless y from v = M(z) through five words in the generators; four redundant words reproduce the same M on every basis vector (failures {sym2.WordFailures}), i.e. every basis vector of U_2 generates a copy of D_2 with the stated intertwiner. [all exact]");
    rep.Check("B4-real-zero-weight-slice-and-the-schur-factor", sym2.SchurFailures == 0 && sym2.SchurPairs > 0, $"U_2 is identified with the REAL space of zero-weight vectors v = M(z), z = diag(1,1,-2), |z|^2 = 6; the invariant form on Hom(D_2, V) is sum_i G(M(y_i), M'(y_i)) / |y_i|^2 over an orthogonal basis y_i of the traceless symmetric tensors, and equals (5/6) G(v, v') by Schur's lemma [recalled]; VERIFIED exactly on all {sym2.SchurPairs} pairs of basis vectors of U_2 of Clifford degree at most 2 (failures {sym2.SchurFailures}). For U_0, u = M(delta), |delta|^2 = 3: G(u,u')/3. Weighted form of the closed sector: <M,M'> = G(u,u')/3 + (5/6) G(v,v').");
}
{
    bool anti = true; var dims = new int[4]; var nSum = new int[4]; long compNz = 0; var det = new List<string>();
    for (int s = 0; s < 4; s++)
    {
        int n0 = fbT0.Secs[s].N, n2 = fbT2.Secs[s].N; dims[s] = n0 + n2; nSum[s] = stT0[s].N + stT2[s].N;
        var x02 = sym2.X02[s]; var x20 = sym2.X20[s]; var x22 = sym2.X22[s];
        // (1/3) X02 / L02 = - (5/6) (X20 / L20)^t   <=>   2 L20 X02 = - 5 L02 X20^t ;  X22 antisymmetric
        for (int i = 0; i < n0; i++) for (int j = 0; j < n2; j++) if ((BigInteger)x02[i, j] * 2 * sym2.L20 != -(BigInteger)x20[j, i] * 5 * sym2.L02) anti = false;
        for (int i = 0; i < n2; i++) for (int j = 0; j <= i; j++) if (x22[i, j] != -x22[j, i]) anti = false;
        var z0 = stT0[s].Kernel.ToList(); var z2 = stT2[s].Kernel.ToList();
        long c02 = Structure.Compress(z0, x02, z2), c20 = Structure.Compress(z2, x20, z0), c22 = Structure.Compress(z2, x22, z2); compNz += c02 + c20 + c22;
        det.Add($"{secNames[s]}: dim {n0} + {n2} = {dims[s]}; ker A_nu {z0.Count} + {z2.Count}; non-zero entries of the compressions of X_0 (blocks 02, 20, 22): {c02}, {c20}, {c22}; N = {stT0[s].N} + {stT2[s].N} = {nSum[s]}");
    }
    rep.Check("D1-sym2W-closed-sector-coupling-antisymmetric", anti && dims.SequenceEqual(new[] { 3728, 3892, 3856, 3692 }), $"F = Sym^2(W), M <-> (u, v) in U_0 + U_2, side T, eps = -1. Operator: diagonal blocks minus the extra term -(2/3)(A_I - A_nu) - X_0 (the spatial trace acts on F by the scalar 2 and its dual covector is (tr - nu)/3), i.e. s~ = s + 2 + 2/3, sig~ = sig - 1 - 2/3, and the coupling X_0. Dimensions ({J(dims)}). For the weighted form G(u,u')/3 + (5/6) G(v,v') the coupling is EXACTLY antisymmetric: (1/3) X02 = -(5/6) X20^t and X22 = -X22^t in all four sectors: {anti} (integer scales L02, L20, L22 = {sym2.L02}, {sym2.L20}, {sym2.L22}). So the pencil s~ A_nu + K0 - X_0 is real but NOT symmetric: the sector is non-unitary in this normalisation.");
    rep.Check("D2-sym2W-compression-vanishes-N-adds-no-finite-singular-point", compNz == 0 && nSum.SequenceEqual(new[] { 1992, 2136, 2126, 1992 }), string.Join("; ", det) + ". With C2 and B3 (compressions of B, C_s, A_I vanish and (H - cG) is non-degenerate on ker A_nu in both blocks): the leading coefficient in s~ is independent of omega, N = N_0 + N_2 exponents at every omega, NO finite singular point in the closed sector either [compressions proved; determinant argument inferred]");
    rep.Table("sym2WSector", new Dictionary<string, object> { ["dimensions"] = dims, ["N"] = nSum }, true);
}
{
    // regularity of the full pencil of the closed sector at one rational point, modulo 2^31 - 1 (weights 2 and 5 = 6 x (1/3, 5/6))
    var f = new Fp(Fp.P1); var (st, sgt, om, x0) = pts[0];
    var jobs = Enumerable.Range(0, 4).Select(s => (Func<int>)(() =>
    {
        var s0 = fbT0.Secs[s]; var s2 = fbT2.Secs[s]; int n0 = s0.N, n2 = s2.N, n = n0 + n2; var c = s0.CVal(x0 * x0);
        var p0 = s0.PencilMod(f, st, sgt, Q.Zero, x0, c, 0); var p2 = s2.PencilMod(f, st, sgt, Q.Zero, x0, c, 0);
        ulong w02 = f.Neg(f.Of(Q.F(2, sym2.L02))), w20 = f.Neg(f.Of(Q.F(5, sym2.L20))), w22 = f.Neg(f.Of(Q.F(5, sym2.L22))), cb = f.Mul(f.Of(om), f.Inv(f.Of(s0.Bd)));
        var m = new ulong[n][]; int T3(int i) => i < n0 ? s0.T3[i] : s2.T3[i - n0];
        for (int i = 0; i < n; i++)
        {
            var row = new ulong[n];
            for (int j = 0; j < n; j++)
            {
                ulong v, bv;
                if (i < n0 && j < n0) { v = f.Mul(2, p0[i][j]); bv = f.Mul(f.Mul(2, cb), f.Of(s0.Bn[i, j])); }
                else if (i >= n0 && j >= n0) { v = f.Red(f.Mul(5, p2[i - n0][j - n0]) + f.Mul(w22, f.Of(sym2.X22[s][i - n0, j - n0]))); bv = f.Mul(f.Mul(5, cb), f.Of(s2.Bn[i - n0, j - n0])); }
                else if (i < n0) { v = f.Mul(w02, f.Of(sym2.X02[s][i, j - n0])); bv = 0; }
                else { v = f.Mul(w20, f.Of(sym2.X20[s][i - n0, j])); bv = 0; }
                // real form of the pencil with + i omega B: conjugation by diag(1 on index-3 even, i on index-3 odd)
                if (T3(i) == T3(j)) { if (bv != 0) throw new InvalidOperationException("B preserves the index-3 parity"); row[j] = T3(i) == 1 ? f.Neg(v) : v; }
                else { if (v != 0) throw new InvalidOperationException("a non-B term flips the index-3 parity"); row[j] = f.Neg(bv); }
            }
            m[i] = row;
        }
        return Mersenne.Rank(m, n);
    })).ToArray();
    var ranks = RunJobs(jobs); int[] dimsF = Enumerable.Range(0, 4).Select(s => fbT0.Secs[s].N + fbT2.Secs[s].N).ToArray();
    rep.Check("D3-sym2W-pencil-regular", ranks.SequenceEqual(dimsF), $"rank of s~ A_nu + sig~ A_I + i omega B + C_s + x0 (H - cG) - X_0 on U_0 + U_2 at (s~, sig~, omega, x0) = ({st}, {sgt}, {om}, {x0}) modulo 2^31 - 1: ({J(ranks)}) of ({J(dimsF)}): generic kernel 0, the pencil is regular (a full rank modulo a prime proves a full rank) [proved; the exploration used two primes at the same point]");
    Log("Sym^2(W) regularity");
}

// ================================================================ E: the transverse-traceless degree-one mode
TTMode ttM = new TTMode(fbT2.Secs[0], msT[2]);
string TTLine(TTMode t) => $"degree-one part of (k,P+): dim {t.Dim1} (index-3 even {t.Dim1Even}, odd {t.Dim1Odd}), degree two {t.Dim2}, degree five {t.Dim5}; v_TT in the span: {t.InSpace} ({t.NonZeroCoefficients} non-zero coefficient(s)), index-3 class(es) {{{J(t.T3Classes)}}}; H on degree one: (H+48)(H-48) = 0: {t.SpectrumDeg1}, multiplicities {t.MultMinus48} at -48 and {t.MultPlus48} at 48; H v_TT = -48 v_TT: {t.HookEigen}; G(v_TT,v_TT) = {t.GNorm}; first-order part couples degree one only to degree two: {t.Deg1OnlyToDeg2}; degree two is coupled to degrees {{{J(t.Deg2Neighbours)}}}; H on degree two annihilated by (H+56/3)(H-112/3)(H-224): {t.SpectrumDeg2}, multiplicities {J(t.Mult2)}; images of v_TT in the H-eigenspaces (-56/3, 112/3, 224) of degree two, G-norm^2 / G(v_TT,v_TT): A_nu ({J(t.Image["A_nu"])}), B ({J(t.Image["B"])}), C_s ({J(t.Image["C_s"])})";
{
    var t = ttM;
    bool ok = t.InSpace && t.Dim1 == 11 && t.Dim1Even == 7 && t.Dim2 == 49 && t.T3Classes.SequenceEqual(new[] { 0 }) && t.HookEigen && t.GNorm == (Q)6 && t.AnuNonZero && t.Deg1OnlyToDeg2 && t.Deg2Neighbours.SequenceEqual(new[] { 1, 5 }) && t.SpectrumDeg1 && t.SpectrumDeg2 && t.MultMinus48 == 7 && t.MultPlus48 == 4 && t.Mult2.SequenceEqual(new[] { 37, 11, 1 });
    rep.Check("E1-transverse-traceless-degree-one-mode-located", ok, "v_TT = sum_{a,b<3} z_ab theta^a (x) Gamma^b, z = diag(1,1,-2) (Clifford degree one, both indices on the base, traceless, transverse to p), eps = -1: " + TTLine(t) + $". It lies in U_2, sector (k,P+), index-3-even class, is a pure hook vector (algebraic value -48), and A_nu v_TT != 0 ({t.AnuNonZero}): it is NOT in the algebraic part, it is a dynamical component of the system [computed, exact rationals]");
}

// ================================================================ F: exact inertia certificates (eps = -1, side T)
// self-test of this phase's certificate
{
    var s = fbT0.Secs[0]; var ixA = s.Sel(i => s.T3[i] == 0); var small = s.Sel(i => s.Deg[i] <= 2 && s.T3[i] == 0);
    var rhoList = new[] { Q.F(1, 100), Q.F(1, 40), Q.F(1, 10) }; bool same = true; var det = new List<string>();
    foreach (var rho in rhoList)
    {
        var k = s.KhatInt(ixA, rho, s.CVal(rho)); var a = Cert2.Inertia(k); var b = Cert.Inertia(k); same &= a.Ok && b.Ok && a.Pos == b.Pos && a.Neg == b.Neg;
        var ks = s.KhatInt(small, rho, s.CVal(rho)); var c = Cert2.Inertia(ks); var d = XLA.Inertia(ks); same &= c.Ok && d.Zero == 0 && c.Pos == d.Pos && c.Neg == d.Neg;
        det.Add($"rho = {rho}: dim {ixA.Length}: {a} (pivot swaps {a.Swaps}) against phase667's certificate {b} ({b.Method}); dim {small.Length}: {c} against fraction-free elimination ({d.Pos},{d.Neg},{d.Zero})");
    }
    rep.Check("F0-certificate-self-test", same, "this phase's congruence certificate (pivoted factorisation proposal, exact 128-bit verification of scaled diagonal dominance) on the index-3-even block of the l = 0 sector (k,P+) of phase667, definite and indefinite cases: " + string.Join("; ", det));
}
// bracket end points taken from the exploration's bisection logs (INPUTS; the verdicts are this phase's certificates)
var lo = new[] { Q.F(138787, 2621440), Q.F(6689, 131072), Q.F(950899, 41943040), Q.F(21433, 655360) };
var hi = new[] { Q.F(13879, 262144), Q.F(133783, 2621440), Q.F(74289, 3276800), Q.F(17147, 524288) };
var chains = Probe.Chains(lo);
var sampleRho = new[] { Q.F(1, 400), Q.F(1, 100), Q.F(1, 64), Q.F(1, 55), Q.F(1, 50), Q.F(1, 40), Q.F(1, 10), (Q)1 };
var certJobs = new List<Func<Cert2.Result>>(); var certMeta = new List<(string kind, int s, int t, Q rho, Q c, Q cTrue)>();
void AddCert(string kind, Sec sec, int s, Q rho, Q c)
{
    for (int t = 0; t < 2; t++) { int tt = t; var ix = sec.Sel(i => sec.T3[i] == tt); certJobs.Add(() => Cert2.Inertia(sec.KhatInt(ix, rho, c))); certMeta.Add((kind, s, t, rho, c, sec.CVal(rho))); }
}
for (int s = 0; s < 4; s++)
{
    var sec = fbT2.Secs[s]; var ch = chains[s];
    for (int k = 0; k < ch.Length; k++)
    {
        Q c = sec.CVal(ch[k]);
        if (k + 1 < ch.Length) c = Num.LoweredC(sec, ch[k], ch[k + 1]);
        AddCert("chain", sec, s, ch[k], c);
    }
    AddCert("hi", sec, s, hi[s], sec.CVal(hi[s]));
    foreach (var rho in sampleRho) AddCert("sample", sec, s, rho, sec.CVal(rho));
}
// l = 1 (own addition): one certificate pair per sector at rho = 1/50
for (int s = 0; s < 4; s++) AddCert("l1", fbT1.Secs[s], s, Q.F(1, 50), fbT1.Secs[s].CVal(Q.F(1, 50)));
// one full-size cross-check of this phase's certificate against phase667's linked certificate (indefinite case, eigen-decomposition proposal)
{
    var sec = fbT2.Secs[2]; var ix = sec.Sel(i => sec.T3[i] == 0); var rr = hi[2];
    certJobs.Add(() => { var r = Cert.Inertia(sec.KhatInt(ix, rr, sec.CVal(rr))); return new Cert2.Result(r.Pos, r.Neg, r.Ok, r.Margin, 0, 0); }); certMeta.Add(("ref667", 2, 0, rr, sec.CVal(rr), sec.CVal(rr)));
}
var certRes = RunJobs(certJobs); Log($"{certJobs.Count} certificates, side T eps=-1");
(int pos, int neg, bool ok) Tot(string kind, int s, Q rho) { int p = 0, n = 0; bool ok = true; int cnt = 0; for (int q = 0; q < certMeta.Count; q++) if (certMeta[q].kind == kind && certMeta[q].s == s && certMeta[q].rho == rho) { p += certRes[q].Pos; n += certRes[q].Neg; ok &= certRes[q].Ok; cnt++; } return (p, n, ok && cnt == 2); }
string Blocks(string kind, int s, Q rho) => string.Join(" + ", Enumerable.Range(0, certMeta.Count).Where(q => certMeta[q].kind == kind && certMeta[q].s == s && certMeta[q].rho == rho).Select(q => certRes[q].ToString()));
int[] expectSign = { -1, 1, -1, 1 };
{
    int q667 = certMeta.FindIndex(m => m.kind == "ref667"), qMine = certMeta.FindIndex(m => m.kind == "hi" && m.s == 2 && m.t == 0);
    var a667 = certRes[q667]; var mine = certRes[qMine];
    rep.Check("F0b-full-size-cross-check-against-the-phase667-certificate", a667.Ok && mine.Ok && a667.Pos == mine.Pos && a667.Neg == mine.Neg && mine.Pos > 0 && mine.Neg > 0, $"sector (p,P+), index-3-even block (dimension {mine.Pos + mine.Neg}), rho = {hi[2]} (just above the first loss of definiteness): this phase's certificate {mine} (pivot swaps {mine.Swaps}, working precision {mine.TBits} bits) and phase667's linked certificate {a667} (independent proposal by an eigen-decomposition, independent exact verification) agree");
}
{
    // F2: one certificate below 1/48 proves definiteness on the whole interval (0, rho_1]
    bool ok = true; var det = new List<string>();
    for (int s = 0; s < 4; s++)
    {
        var r = Tot("sample", s, Q.F(1, 50)); int n = fbT2.Secs[s].N; bool def = r.ok && (expectSign[s] < 0 ? r.pos == 0 && r.neg == n : r.neg == 0 && r.pos == n); ok &= def;
        det.Add($"{secNames[s]}: Khat(1/50), c = {fbT2.Secs[s].CVal(Q.F(1, 50))}: {Blocks("sample", s, Q.F(1, 50))} -> {(expectSign[s] < 0 ? "negative" : "positive")} definite: {def}");
    }
    rep.Check("F2-K0-definite-on-all-four-spin-two-sectors-for-rho-up-to-one-fiftieth", ok, "eps = -1, side T, diagonal block on U_2. ARGUMENT (own variant of phase667's concavity argument, tangent line instead of a constant): with G = s E, E > 0, x = x0, rho = x^2, F(x) := - s x K0(x) = (15/2) E - x s C_s - x^2 (sH + 48 E) + 360 x^2 E, and sH + 48 E >= 0 (F1). For any x1 the function R(x) := F(x) - 360 (x - x1)^2 E = (15/2 - 360 x1^2) E - x s C_s - x^2 (sH + 48E) + 720 x x1 E is concave in x; R(0) = (15/2 - 360 rho1) E > 0 iff rho1 < 1/48, and R(x1) = F(x1). Hence: if K0 is definite at ONE rho1 < 1/48 then F >= R > 0 on [0, x1], i.e. K0 is definite on all of (0, rho1], with sign -s. Certificates at rho1 = 1/50 (exact inertia of the congruent form Khat on the two index-3 classes): " + string.Join("; ", det) + ". Signs -, +, -, +. Since rho** = 0.0173267... of phase667 (sector (k,0) of l = 0) is below 1/50, the spin-two diagonal block does NOT tighten the phase667 threshold [proved]. The exploration proved the same by 29-step chains per sector (116 certificate pairs); here one certificate pair per sector suffices.");
}
{
    // F3: first loss of definiteness. chain r_1 = 1/50 < r_2 < ... < r_n = lo: tangent at the right end of each step
    bool ok = true; var det = new List<string>(); var table = new List<object>();
    for (int s = 0; s < 4; s++)
    {
        var ch = chains[s]; int n = fbT2.Secs[s].N; bool all = true; var steps = new List<string>();
        for (int k = 0; k < ch.Length; k++)
        {
            var r = Tot("chain", s, ch[k]); bool def = r.ok && (expectSign[s] < 0 ? r.pos == 0 : r.neg == 0) && r.pos + r.neg == n; all &= def;
            var meta = certMeta.First(m => m.kind == "chain" && m.s == s && m.rho == ch[k]);
            steps.Add($"rho = {ch[k]} ({Dec(ch[k])}), c lowered by {Dec(meta.cTrue - meta.c, 6)}: {Blocks("chain", s, ch[k])}");
        }
        var rh = Tot("hi", s, hi[s]); bool indef = rh.ok && rh.pos > 0 && rh.neg > 0 && rh.pos + rh.neg == n;
        bool order = ch[0] == Q.F(1, 50) && ch[^1] == lo[s] && lo[s] < hi[s] && Enumerable.Range(0, ch.Length - 1).All(k => ch[k] < ch[k + 1]);
        ok &= all && indef && order;
        det.Add($"{secNames[s]}: definite on (0, {Dec(lo[s])}] ({ch.Length} certificate pairs: {string.Join(" | ", steps)}): {all}; at rho = {hi[s]} = {Dec(hi[s])}: {Blocks("hi", s, hi[s])}, total ({rh.pos},{rh.neg}), not definite: {indef}");
        table.Add(new Dictionary<string, object> { ["sector"] = secNames[s], ["definiteOnZeroTo"] = lo[s].ToString(), ["definiteOnZeroToDecimal"] = Dec(lo[s]), ["notDefiniteAt"] = hi[s].ToString(), ["notDefiniteAtDecimal"] = Dec(hi[s]), ["inertiaAtUpperEnd"] = new[] { rh.pos, rh.neg }, ["chain"] = ch.Select(x => x.ToString()).ToArray() });
    }
    rep.Check("F3-first-loss-of-definiteness-certified-brackets", ok, "ARGUMENT: for a step [x_i, x_j] take the tangent at the right end: R(x) = F(x) - 360 (x - x_j)^2 E is concave, R(x_j) = F(x_j), R(x_i) = F(x_i) - 360 (x_j - x_i)^2 E; in terms of Khat(rho_i) this is c lowered by 360 (sqrt(rho_j/rho_i) - 1)^2, bounded above with a rational q >= sqrt(rho_j/rho_i) (q^2 >= rho_j/rho_i checked exactly) and then rounded DOWN to a multiple of 1/1024; both only weaken the matrix. Each certificate at rho_i (lowered c) also proves F(x_i) > 0. The first step starts from F2. End points lo, hi are the exploration's bisection end points (inputs); every verdict is a certificate of this phase. RESULT: " + string.Join(" || ", det) + ". So the FIRST loss of definiteness of K0 lies in (lo, hi) in each sector [proved; a strengthening: the exploration had these brackets from a sampled bisection, with certificates only at the points visited].");
    rep.Table("firstLossOfDefinitenessSideTEpsMinus", table, true);
}
{
    // F4: sampled exact inertia; comparison values of the exploration (inputs, to detect disagreement)
    var expl = new Dictionary<(int s, string rho), (int, int)>
    {
        [(0, "1/40")] = (0, 2784), [(0, "1/10")] = (11, 2773), [(0, "1")] = (40, 2744), [(1, "1/40")] = (2856, 0), [(1, "1/10")] = (2844, 12), [(1, "1")] = (2808, 48),
        [(2, "1/40")] = (1, 2847), [(2, "1/10")] = (5, 2843), [(2, "1")] = (5, 2843), [(3, "1/40")] = (2776, 0), [(3, "1/10")] = (2774, 2), [(3, "1")] = (2774, 2),
    };
    bool ok = true; int disagree = 0; var table = new Dictionary<string, object>(); var det = new List<string>();
    for (int s = 0; s < 4; s++)
    {
        int n = fbT2.Secs[s].N; var row = new Dictionary<string, object>(); var parts = new List<string>();
        foreach (var rho in sampleRho)
        {
            var r = Tot("sample", s, rho); ok &= r.ok && r.pos + r.neg == n;
            (int, int) ex = expl.TryGetValue((s, rho.ToString()), out var e) ? e : (expectSign[s] < 0 ? (0, n) : (n, 0));
            if (ex != (r.pos, r.neg)) disagree++;
            row[rho.ToString()] = new[] { r.pos, r.neg }; parts.Add($"{rho}: ({r.pos},{r.neg}) = {Blocks("sample", s, rho)}");
        }
        table[secNames[s]] = row; det.Add($"{secNames[s]}: " + string.Join("; ", parts));
    }
    bool indef = Enumerable.Range(0, 4).All(s => { var a = Tot("sample", s, Q.F(1, 10)); var b = Tot("sample", s, (Q)1); return a.pos > 0 && a.neg > 0 && b.pos > 0 && b.neg > 0; });
    rep.Check("F4-sampled-exact-inertia-side-T-eps-minus", ok && disagree == 0 && indef, $"exact inertia (pos,neg) of Khat(rho) (congruent to K0 for x0 > 0), direct certificates on the two index-3 classes, at the exploration's eight rho: " + string.Join(" || ", det) + $". All {4 * sampleRho.Length * 2} certificates obtained: {ok}; disagreements with the exploration's 32 sector inertias: {disagree}; indefinite in every sector at rho = 1/10 and at rho = 1: {indef} [sampled]");
    rep.Table("zeroFrequencyInertiaSideTEpsMinusSpinTwoDiagonalBlock", table, true);
}
{
    bool ok = true; var det = new List<string>();
    for (int s = 0; s < 4; s++) { var r = Tot("l1", s, Q.F(1, 50)); int n = fbT1.Secs[s].N; bool def = r.ok && (expectSign[s] < 0 ? r.pos == 0 && r.neg == n : r.neg == 0 && r.pos == n); ok &= def; det.Add($"{secNames[s]} (dim {n}): {Blocks("l1", s, Q.F(1, 50))}: {def}"); }
    rep.Check("F5-own-addition-l1-diagonal-block-definite-up-to-one-fiftieth", ok, "by the argument of F2 (spectral bound on U_1: F1) one certificate pair at rho = 1/50 per sector proves that K0 of the l = 1 diagonal block is definite on (0, 1/50], signs -, +, -, +: " + string.Join("; ", det) + " [proved; the exploration sampled four rho]");
}
certRes = Array.Empty<Cert2.Result>(); certJobs.Clear();
stJobs.Clear(); fbT0 = null!; fbT1 = null!; fbT2 = null!; Release();

// ================================================================ the other three cases: (T, +1), (S, -1), (S, +1)
Structure[] RanksOf(FormBuilder f) => RunJobs(f.Secs.Select(sec => (Func<Structure>)(() => Full(sec, false))).ToArray());
var clTp = new Cl(geoT.G, 1); clTp.Prebuild(Report.Threads, Enumerable.Range(0, 14).ToArray()); var calcTp = new Calc(geoT, clTp);
var fbTp = new FormBuilder(msT[2], clTp, calcTp, true); var stTp = RanksOf(fbTp); int signViolTp = FormBuilder.SignRuleViolations(geoT, clTp); int specTp = fbTp.SpectrumViolations();
Log("T eps=+1");
TTMode ttP = new TTMode(fbTp.Secs[0], msT[2]);
// eps = +1: M = H - cG block diagonal by (Clifford degree, index-3 class); even and odd Clifford degree opposite-definite
var epsPlusRho = new[] { Q.F(1, 400), Q.F(1, 100), Q.F(1, 64), Q.F(1, 50) };
string epsPlusDetail; bool epsPlusOk;
{
    var jobs = new List<Func<Cert2.Result>>(); var meta = new List<(int s, Q rho, int par, int dim)>();
    for (int s = 0; s < 4; s++)
    {
        var sec = fbTp.Secs[s];
        foreach (var rho in epsPlusRho)
            foreach (var grp in Enumerable.Range(0, sec.N).GroupBy(i => (sec.Deg[i], sec.T3[i])))
            {
                var ix = grp.ToArray(); var c = sec.CVal(rho); var rr = rho;
                // 3 den(c) (H/3 - c G) on the block
                jobs.Add(() => { var k = new BigInteger[ix.Length, ix.Length]; BigInteger dc = c.D, nc = c.N; for (int a = 0; a < ix.Length; a++) for (int b = 0; b < ix.Length; b++) k[a, b] = dc * sec.Hn[ix[a], ix[b]] - 3 * nc * sec.G[ix[a], ix[b]]; return Cert2.Inertia(k); });
                meta.Add((s, rho, grp.Key.Item1 % 2, ix.Length));
            }
    }
    var res = RunJobs(jobs); epsPlusOk = true; var det = new List<string>();
    for (int s = 0; s < 4; s++)
        foreach (var rho in epsPlusRho)
        {
            int[] pos = new int[2], neg = new int[2]; bool ok = true;
            for (int q = 0; q < meta.Count; q++) if (meta[q].s == s && meta[q].rho == rho) { pos[meta[q].par] += res[q].Pos; neg[meta[q].par] += res[q].Neg; ok &= res[q].Ok; }
            bool opp = ok && ((neg[0] == 0 && pos[1] == 0) || (pos[0] == 0 && neg[1] == 0)) && pos[0] + neg[0] + pos[1] + neg[1] == fbTp.Secs[s].N; epsPlusOk &= opp;
            det.Add($"{secNames[s]} rho={rho} (c = {fbTp.Secs[s].CVal(rho)}): M_ee ({pos[0]},{neg[0]}), M_oo ({pos[1]},{neg[1]})");
        }
    epsPlusDetail = $"{jobs.Count} certificates on the blocks of fixed Clifford degree and index-3 class (M = H - cG couples neither; largest block {meta.Max(m => m.dim)}): " + string.Join("; ", det);
}
Log("eps=+1 blocks");
var tpSecDims = fbTp.Secs.Select(x => x.N).ToArray(); bool tpBuildOk = BuildOk(fbTp); string tpBuildLine = BuildLine(fbTp);
fbTp = null!; clTp = null!; calcTp = null!; Release();

var clSm = new Cl(geoS.G, -1); clSm.Prebuild(Report.Threads, Enumerable.Range(0, 14).ToArray()); var calcSm = new Calc(geoS, clSm);
var fbSm = new FormBuilder(msS2, clSm, calcSm, true); var stSm = RanksOf(fbSm); int signViolSm = FormBuilder.SignRuleViolations(geoS, clSm);
Log("S eps=-1");
var sRho = new[] { Q.F(1, 400), Q.F(1, 100), Q.F(1, 64) }; string sideSDetail; bool sideSOk; var sideSTable = new Dictionary<string, object>();
{
    var jobs = new List<Func<Cert2.Result>>(); var meta = new List<(int s, int t, Q rho)>();
    for (int s = 0; s < 4; s++) foreach (var rho in sRho) for (int t = 0; t < 2; t++) { var sec = fbSm.Secs[s]; int tt = t; var rr = rho; var ix = sec.Sel(i => sec.T3[i] == tt); jobs.Add(() => Cert2.Inertia(sec.KhatInt(ix, rr, sec.CVal(rr)))); meta.Add((s, t, rho)); }
    var res = RunJobs(jobs); sideSOk = true; var det = new List<string>();
    for (int s = 0; s < 4; s++)
    {
        var row = new Dictionary<string, object>();
        foreach (var rho in sRho)
        {
            var r0 = res[meta.IndexOf((s, 0, rho))]; var r1 = res[meta.IndexOf((s, 1, rho))];
            bool opp = r0.Ok && r1.Ok && r0.Pos == 0 && r1.Neg == 0 && r0.Neg > 0 && r1.Pos > 0; sideSOk &= opp;
            det.Add($"{secNames[s]} rho={rho}: index-3 even {r0}, odd {r1}"); row[rho.ToString()] = new[] { new[] { r0.Pos, r0.Neg }, new[] { r1.Pos, r1.Neg } };
        }
        sideSTable[secNames[s]] = row;
    }
    sideSDetail = string.Join("; ", det);
}
Log("S certificates");
bool smBuildOk = BuildOk(fbSm); string smBuildLine = BuildLine(fbSm);
fbSm = null!; clSm = null!; calcSm = null!; Release();
var clSp = new Cl(geoS.G, 1); clSp.Prebuild(Report.Threads, Enumerable.Range(0, 14).ToArray()); var calcSp = new Calc(geoS, clSp);
var fbSp = new FormBuilder(msS2, clSp, calcSp, true); var stSp = RanksOf(fbSp); bool spBuildOk = BuildOk(fbSp); string spBuildLine = BuildLine(fbSp);
fbSp = null!; clSp = null!; calcSp = null!; Release();
Log("S eps=+1");
{
    bool ok = new[] { stTp, stSm, stSp }.All(st => st.All(x => x.Ok) && st.Select(x => x.N).SequenceEqual(nExpected)) && tpBuildOk && smBuildOk && spBuildOk;
    bool cp = new[] { stTp, stSm, stSp }.All(st => st.All(x => x.BNonZero == 0 && x.CsNonZero == 0 && x.AINonZero == 0 && x.Index1a == true && x.Index1b == true));
    rep.Check("C3-spin-two-diagonal-block-other-three-cases-ranks-exact", ok && cp, $"the same construction for (side T, eps = +1), (side S, eps = -1), (side S, eps = +1) on U_2; closure and gradings: {tpBuildLine} | {smBuildLine} | {spBuildLine}. EXACT ranks: T eps=+1: {StLine(stTp)} || S eps=-1: {StLine(stSm)} || S eps=+1: {StLine(stSp)}. Compressions of B, C_s, A_I to ker A_nu vanish and (H - cG) is non-degenerate on ker A_nu at x0 = 1/10, 2 (mod 2^31-1) in all twelve sectors: {cp}. N = 1494, 1556, 1560, 1500 in all sixteen cases (4 sectors, 2 sides, 2 signs). STRENGTHENING: the exploration had the eps = +1 ranks modulo two primes only and did not treat (S, +1). The full-pencil regularity is checked for (T, -1) only (C2).");
    rep.Table("rankAnuSpinTwoAllCases", new Dictionary<string, object> { ["T eps=-1"] = stT2.Select(x => x.N).ToArray(), ["T eps=+1"] = stTp.Select(x => x.N).ToArray(), ["S eps=-1"] = stSm.Select(x => x.N).ToArray(), ["S eps=+1"] = stSp.Select(x => x.N).ToArray() }, true);
}
rep.Check("F6-eps-plus-even-and-odd-blocks-opposite-definite", epsPlusOk && signViolTp == 0 && specTp == 0, $"eps = +1, side T, U_2: on all monomials the sign of G is (-1)^(number of indices 0,1,2 carried) (-1)^(Clifford degree) (violations {signViolTp}); spectral table holds on U_2 (violations {specTp}). " + epsPlusDetail + ". So at the sampled rho the even and odd blocks of M = H - cG are definite of opposite signs in every sector [sampled], as for l = 0 in phase667. With F1-type facts (G = s (-1)^deg E, spec(H) >= -48 > c exactly when rho < 1/48) the statement holds for every rho < 1/48 [proved given the two facts just checked; phase667's argument]. Consequence [proved from the block signs]: Khat = [[M_ee, C_s],[C_s^t, rho M_oo]] has inertia exactly (number of even, number of odd) or the reverse, strongly indefinite; no exponent of the diagonal block is oscillatory (phase667, section 3.E, argument unchanged).");
rep.Check("F7-space-like-type-side-opposite-signs-on-the-two-index-3-classes", sideSOk && signViolSm == 0, $"eps = -1, side S (xi < 0), U_2: on all monomials the sign of G is (-1)^(number of indices 1,2,3 carried) (violations {signViolSm}); on the index classes of U_2 (indices 1 and 2 of equal parity) this is (-1)^(index-3 parity), so G is indefinite on every sector. Exact inertia of Khat on the two index-3 classes at rho = 1/400, 1/100, 1/64: " + sideSDetail + ". In every sector the zero-frequency form is negative definite on the index-3-even class and positive definite on the odd class [sampled; 24 certificates]: both signs occur inside every closed sector of the diagonal block.");
rep.Table("zeroFrequencyInertiaSideSEpsMinusByIndex3Class", sideSTable, true);

// ================================================================ E2, E3: leading-order effective relation for v_TT
{
    bool ok = true; var det = new List<string>(); var relTable = new Dictionary<string, object>();
    foreach (var (t, eps) in new[] { (ttM, -1), (ttP, 1) })
    {
        Q ss = t.Diag["ss"][0], oo = t.Diag["oo"][0], ccA = t.Diag["cc"][0], ccB = t.Diag["cc"][2];
        bool onlyA = t.Diag["ss"][1].IsZero && t.Diag["ss"][2].IsZero && t.Diag["oo"][1].IsZero && t.Diag["oo"][2].IsZero && t.Diag["cc"][1].IsZero;
        bool crossZero = new[] { "s", "o", "so" }.All(nm => t.Diag[nm].All(x => x.IsZero));
        Q kin = Q.One / oo, k1 = ccA / oo, k2 = ccB / oo, ratio = ss / oo;
        bool o = t.InSpace && t.RSymmetric && onlyA && crossZero && kin == Q.F(-eps, 4) && k1 == Q.F(245, 104) && k2 == Q.F(36, 13) && ratio == half && ratio == geoT.NormInv(geoT.Nu, geoT.Nu) && t.GNorm == (Q)(-6 * eps) && t.HookEigen;
        ok &= o;
        bool anyOff = t.OffDiag.Values.Any(a => a.Any(x => x));
        det.Add($"eps = {eps}: G(v_TT,v_TT) = {t.GNorm}; diagonal elements / G(v_TT,v_TT) on the eigenvalues (-56/3, 112/3, 224): ss ({J(t.Diag["ss"])}), oo ({J(t.Diag["oo"])}), cc ({J(t.Diag["cc"])}), s ({J(t.Diag["s"])}), o ({J(t.Diag["o"])}), so ({J(t.Diag["so"])}); R_mu symmetric: {t.RSymmetric}; couplings of v_TT to the G-orthogonal complement of degree one present: {string.Join(", ", t.OffDiag.Select(kv => $"{kv.Key} ({J(kv.Value)})"))}; relation: xi - ({ratio}) s~^2 = ({kin}) rho (c+48)(c+56/3) - ({k1}) - ({k2}) (c+56/3)/(c-224): {o}");
        relTable[$"eps={eps}"] = new Dictionary<string, object> { ["kineticCoefficient"] = kin.ToString(), ["constant"] = (-k1).ToString(), ["poleCoefficient"] = (-k2).ToString(), ["ratioOfFibreToBaseSecondOrderPart"] = ratio.ToString(), ["offDiagonalCouplingsPresent"] = anyOff };
    }
    Q mu1 = Q.F(Whole.ThreeH(1)[0], 3), mu2 = Q.F(Whole.ThreeH(2)[0], 3);
    rep.Check("E2-leading-order-effective-relation-for-the-transverse-traceless-mode", ok, "eliminate Clifford degree two from the degree-one equation with (x0 (H - c))^-1 on degree two only (leading order in 1/c, i.e. rho -> 0; the coupling of degree two to degree five and every off-diagonal coupling inside degree one are IGNORED): diagonal element on v_TT of rho (H - cG)_11 - sum_mu Q_mu/(mu - c), Q_mu = - s~^2 [ss] + xi [oo] + [cc] + s~ [s] + i omega [o] - i s~ omega [so], xi = omega^2. " + string.Join(" || ", det) + ". RESULT (both signs): xi - s~^2/2 = u_TT = -eps rho (c+48)(c+56/3)/4 - 245/104 - (36/13)(c+56/3)/(c-224). It is ASYMPTOTIC in 1/c, it is not the equation of a closed sector (off-diagonal couplings present: see above), and it contains the fibre derivative (s~ <-> omega d/domega + 2) with the non-zero coefficient 1/2: it is a relation on the 14-dimensional total space, NOT an equation on the base [computed, exact rationals].");
    rep.Check("E3-second-order-part-agrees-with-the-phase666-hook-one-shell", ok && mu1 == (Q)(-48) && mu2 == Q.F(-56, 3), $"phase666 (frozen coefficients, section on hook shells): u = -eps rho (mu_1 - c)(mu_2 - c)/4 with the hook values mu_1 = {mu1}, mu_2 = {mu2} (phase667's linked table), u the norm of the total 14-dimensional momentum. Here: the second-order part of the relation is xi - (ss/oo) s~^2 with ss/oo = 1/2 = g^-1(nu,nu) ({geoT.NormInv(geoT.Nu, geoT.Nu)}), i.e. the same quadratic form restricted to the ray, and the leading term -eps rho (c+48)(c+56/3)/4 is the hook-1 shell value: agreement of the second-order part and of the leading term; the terms -245/104 and -(36/13)(c+56/3)/(c-224) are curvature corrections absent from the frozen picture [computed]");
    rep.Table("transverseTracelessRelation", relTable, true);
}

// ================================================================ A5: direct test of the extra term on polarised test fields
{
    var res = ExtraTerm.Run(calcTm, msT[0], msT[2], sym2, 2);
    rep.Check("A5-own-addition-extra-term-tested-on-polarised-test-fields", res.Ok, res.Detail);
}

// ================================================================ summary tables
rep.Table("verdict", new Dictionary<string, object>
{
    ["spinTwoDiagonalBlock"] = "no finite singular point and no four-dimensional dispersion relation: the leading coefficient of the determinant in s~ does not depend on omega; N = 1494, 1556, 1560, 1500 exponents per sector at every omega (C1, C2)",
    ["closedSectorOnSym2W"] = "the smallest finite-dimensional closed sector containing spin two (spin 0 + spin 2, dimensions 3728, 3892, 3856, 3692) has no finite singular point and no four-dimensional dispersion relation either (D1-D3); it is non-unitary: the coupling is antisymmetric for the natural form, the pencil is real but not symmetric",
    ["transverseTracelessMode"] = "present in U_2, sector (k,P+), and dynamical (A_nu v != 0); it is one component of a first-order system with N = 1494 exponents, coupled along the degree chain 1-2-5-6-9-10-13: part of a continuum in the fibre variable, not an isolated level; its leading-order relation contains the fibre derivative and is not an equation on the base (E1, E2)",
    ["healthVerdictForTheClosedSector"] = "NONE POSSIBLE: the criteria I2-I5 of phase667 presuppose a Hermitian pencil in a unitary normalisation; the closed sector is non-Hermitian and no real shift of s~ is canonical for a non-unitary polarisation space. This was declared by the exploration BEFORE its run (reading B2) and is kept",
    ["signStatementsDiagonalBlock"] = "eps = -1, side T: K0 definite on all four spin-two sectors for 0 < rho <= 1/50 (signs -,+,-,+), no tightening of the phase667 threshold; first loss of definiteness in certified brackets (F2, F3). eps = +1: even/odd blocks opposite-definite (F6). Side S: both signs in every sector (F7). These are statements about the DIAGONAL BLOCK, a necessary-structure statement, not the spectrum of a closed sector",
    ["extraTerm"] = "the sign and normalisation of the extra term are validated structurally (closure, antisymmetry: A4, D1) and, as an own addition of this phase, directly on polarised polynomial test fields through phase667's general operator (A5)",
    ["outOfReach"] = new[] { "unitary sectors containing spin two (infinite-dimensional polarisation spaces, infinitely many spins coupled)", "exact thresholds of the spin-two diagonal block (only certified brackets)", "the connection problem between xi -> 0 and xi -> infinity", "any health verdict for the closed non-unitary sector" },
    ["caveats"] = new[] { "every sign statement depends on the Clifford sign convention eps and on x0 > 0", "the background is that of phase665 (lambda = 1/5, metric of the total space fixed), in the fibre signature (8,6) that the draft sets aside", "theory I (H = (2N + N')/3) only", "the relation E2 is asymptotic in 1/c and ignores off-diagonal couplings" },
    ["floatOnlyItemsOfTheExplorationNotPorted"] = new[] { "exponent ranges and histograms of the Sym^2(W) sector (m6b part c)", "invariant-subspace searches (m11, m11b)" },
    ["notPorted"] = new[] { "cone statement at the irregular point (m10, modular, sampled)", "end-block determinant polynomials (m9)", "zero-frequency inertia of the full Khat for eps = +1 (follows from F6)", "regularity of the pencil for the cases other than (T, -1)" },
    ["disagreementsWithTheExploration"] = new[] { "none in any ported number", "wording only: the exploration's pre-run text speaks of \"the 7 directions of Sym that fix p (five traceless spatial, the spatial trace, and X_i)\"; exactly 6 symmetric directions fix p, and the three X_i are mixed (not symmetric): 6 + 3 = 9 generators besides so(3); the formula is unaffected (A2)", "the exploration's pre-run multiplicities of D_2 in Clifford degree one (9 + 6) are not what it and this phase compute (11 + 4, of which 7 + 4 by index-3 class)" },
    ["strengthenings"] = new[] { "one certificate below rho = 1/48 proves definiteness on the whole interval down to 0 (tangent-line variant of the concavity argument): 4 certificate pairs replace the exploration's 4 x 29 (F2)", "the brackets for the first loss of definiteness are PROVED (definite on (0, lo], not definite at hi), not only sampled (F3)", "ranks exact for eps = +1 and for side S with eps = +1 as well: all 16 cases (C3)", "verified integer bases for every l = 0..7 on side T (B2)", "the extra term tested directly on four polarised test fields and tied to the sector forms (A5)", "l = 1 diagonal block definite on (0, 1/50] (F5)" },
    ["recalled"] = new[] { "classification and dimension formula of the finite-dimensional representations of sl(3)", "unitary representations of the stabiliser containing spin two are infinite-dimensional", "Schur's lemma for the factor 5/6 (also verified on a subset, B4)" },
}, true);

// ================================================================ output
int passed = rep.Checks.Count(c => (bool)c["passed"]), total = rep.Checks.Count;
string status = passed == total ? "literal-vacuum-spin-two-sector-audit-complete-no-finite-singular-point-no-four-dimensional-dispersion-relation" : "review-required-check-failures";
Dictionary<string, object> Doc(Dictionary<string, object> tables) => new()
{
    ["phaseId"] = "phase670-literal-vacuum-spin-two-sector-audit", ["terminalStatus"] = status, ["checksPassed"] = passed, ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0, ["exactArithmeticOnlyInVerdicts"] = true, ["maxThreads"] = Report.Threads, ["checks"] = rep.Checks, ["tables"] = tables,
    ["scope"] = "OUR analysis of a quadratic fluctuation operator on a fixed background, at fixed base momentum, for polarisations carrying spin two of the stabiliser; pure mathematics of the stated setting; no measured value, no unit, nothing validated as a property of any observed particle",
};
var jo = new JsonSerializerOptions { WriteIndented = true };
File.WriteAllText(Path.Combine(outDir, "literal_vacuum_spin_two_sector_audit.json"), JsonSerializer.Serialize(Doc(rep.Tables), jo));
File.WriteAllText(Path.Combine(outDir, "literal_vacuum_spin_two_sector_audit_summary.json"), JsonSerializer.Serialize(Doc(rep.SummaryTables), jo));
Console.WriteLine($"terminalStatus: {status}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {rep.Clock.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1024 * 1024)} MiB");
return 0;
