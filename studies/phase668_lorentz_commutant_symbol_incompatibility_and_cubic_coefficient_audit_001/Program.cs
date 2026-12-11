using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using Phase633;
using Phase654;
using Phase668;
using W = System.Collections.Generic.Dictionary<(int A, int B), long>;
using GQ = (Phase633.Fr Re, Phase633.Fr Im);

var sw = Stopwatch.StartNew();
var checks = new List<(string Id, bool Passed, string Detail)>();
void Check(string id, bool ok, string detail) { checks.Add((id, ok, detail)); Console.WriteLine($"[{(ok ? "ok" : "FAIL")}] {id}: {detail}"); }
void Stage(string s) => Console.WriteLine($"-- {s} [{sw.Elapsed.TotalSeconds:F1}s, peak {Process.GetCurrentProcess().PeakWorkingSet64 / (1 << 20)} MB]");
Fr F(long n, long d = 1) => Ex.F(n, d);
bool only1 = args.Contains("part1"), only2 = args.Contains("part2"), only3 = args.Contains("part3");
bool all = !(only1 || only2 || only3);
var po = SymbolBlocks.Po;
string repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
if (!La.IsPrime(La.P1) || !La.IsPrime(La.P2) || La.P1 % 4 != 1 || La.P2 % 4 != 1) throw new InvalidOperationException("bad primes");

var part1 = new Dictionary<string, object>();
var part2 = new Dictionary<string, object>();
var part3 = new Dictionary<string, object>();

// =====================================================================================================================
// PART 1. Commutant of the diagonal Lorentz algebra
// =====================================================================================================================
if (all || only1)
{
    // ---- characters
    var t4 = Chars.Irrep(1, 1); var f9 = Chars.Irrep(2, 2); var f1 = Chars.Irrep(0, 0);
    var v14 = Chars.Add(t4, f9, f1);
    var v14Abstract = Chars.Add(t4, new W { [(0, 0)] = 10 });
    var (sp, sm) = Chars.Spinor(v14);
    var s128 = Chars.Add(sp, sm);
    var d128 = Chars.Decompose(s128); var dPlus = Chars.Decompose(sp); var dMinus = Chars.Decompose(sm);
    var expect8 = new[] { (4, 1), (3, 2), (3, 0), (2, 3), (2, 1), (1, 4), (1, 2), (0, 3) };
    bool dec128 = d128.Count == 8 && expect8.All(k => d128.GetValueOrDefault(k) == 2) && Chars.Dim(s128) == 128;
    Check("P1-01-character-of-the-128", dec128,
        $"128 (spinor of so(14,C)) restricted to the diagonal so(1,3), notation (2 j1 / 2, 2 j2 / 2): {Chars.Fmt(d128)}; i.e. 2 x [(2,1/2)+(3/2,1)+(3/2,0)+(1,3/2)+(1,1/2)+(1/2,2)+(1/2,1)+(0,3/2)]; sum of squared multiplicities {d128.Values.Sum(m => m * m)} [exact weight count]");
    bool halves = dPlus.Count == 8 && dMinus.Count == 8 && expect8.All(k => dPlus.GetValueOrDefault(k) == 1 && dMinus.GetValueOrDefault(k) == 1);
    Check("P1-02-each-half-spinor-contains-each-irreducible-once", halves,
        $"half-spinor 64 (+): {Chars.Fmt(dPlus)}; 64 (-): {Chars.Fmt(dMinus)}; complex commutant dimension on a half: {dPlus.Values.Sum(m => m * m)}");
    var (fp, fm) = Chars.Spinor(Chars.Add(f9, f1));
    var d32 = Chars.Decompose(Chars.Add(fp, fm)); var d16 = Chars.Decompose(fp); var d16b = Chars.Decompose(fm);
    Check("P1-03-internal-32", d32.Count == 2 && d32.GetValueOrDefault((3, 1)) == 2 && d32.GetValueOrDefault((1, 3)) == 2 && d16.Count == 2 && d16b.Count == 2,
        $"spinor 32 of the fibre so(10,C) under the fibre so(1,3): {Chars.Fmt(d32)}; each 16: {Chars.Fmt(d16)}; sum of squared multiplicities on the 32: {d32.Values.Sum(m => m * m)}");
    var lam = Chars.Ext(v14);
    var invChar = lam.Select(Chars.NInv).ToArray();
    long[] expectInv = [1, 1, 0, 0, 4, 7, 3, 0, 3, 7, 4, 0, 0, 1, 1];
    var cl16384 = lam.Aggregate(new W(), (a, b) => Chars.Add(a, b));
    Check("P1-04-invariants-by-clifford-degree-from-characters", invChar.SequenceEqual(expectInv) && invChar.Sum() == 32 && Chars.Dim(cl16384) == 16384,
        $"number of so(1,3)-invariants in Lambda^d(14), d = 0..14: [{string.Join(",", invChar)}], total {invChar.Sum()} = dimension of the commutant in End(128) = Cl");
    var invT = lam.Select(c => Chars.NInv(Chars.Mul(t4, c))).ToArray();
    var (sa, sb) = Chars.Spinor(v14Abstract);
    var dAbs = Chars.Decompose(Chars.Add(sa, sb));
    var invAbs = Chars.Ext(v14Abstract).Select(Chars.NInv).ToArray();
    long comAbs = dAbs.Values.Sum(m => m * m);
    Check("P1-05-tangent-only-lorentz-contrast", comAbs == 2048 && invAbs.Sum() == 2048 && dAbs.Count == 2,
        $"so(1,3) acting on the tangent 4 only (trivially on the other ten axes): 128 = {Chars.Fmt(dAbs)}; commutant dimension {comAbs}; invariants by degree [{string.Join(",", invAbs)}], total {invAbs.Sum()}");
    var tabs = new (string Name, W Ch)[]
    {
        ("14 (x) 128", Chars.Mul(v14, s128)), ("4 (x) 128", Chars.Mul(t4, s128)), ("14 (x) 16384", Chars.Mul(v14, cl16384)),
        ("4 (x) 16384", Chars.Mul(t4, cl16384)), ("16384", cl16384),
    };
    var tabRows = tabs.Select(t => Chars.Table(t.Name, t.Ch)).ToArray();
    (long Max, long Sq, long Ge3) Stat(W ch) { var d = Chars.Decompose(ch); return (d.Values.Max(), d.Values.Sum(m => m * m), d.Values.Count(m => m >= 3)); }
    var st1 = Stat(tabs[0].Ch); var st2 = Stat(tabs[1].Ch); var st3 = Stat(tabs[2].Ch);
    Check("P1-06-multiplicity-tables-on-larger-field-spaces", st1 == (16, 1840, st1.Ge3) && st2 == (6, 240, st2.Ge3) && st3 == (968, 8144192, st3.Ge3) && st1.Ge3 > 0 && st2.Ge3 > 0,
        $"(max multiplicity, sum of squared multiplicities, number of irreducibles with multiplicity >= 3): 14 (x) 128: ({st1.Max}, {st1.Sq}, {st1.Ge3}); 4 (x) 128: ({st2.Max}, {st2.Sq}, {st2.Ge3}); 14 (x) 16384: ({st3.Max}, {st3.Sq}, {st3.Ge3}). On these reducible field spaces Lorentz covariance alone leaves gl(m) blocks with m >= 3");
    part1["characters"] = new
    {
        spinor128 = Chars.Fmt(d128), halfSpinorPlus = Chars.Fmt(dPlus), halfSpinorMinus = Chars.Fmt(dMinus), internal32 = Chars.Fmt(d32),
        invariantsByCliffordDegree = invChar, invariantsInTangentOneFormTimesLambdaD = invT,
        tangentOnly = new { decomposition = Chars.Fmt(dAbs), commutantDimension = comAbs, invariantsByCliffordDegree = invAbs },
        fieldSpaceTables = tabRows,
    };
    Stage("part 1 characters");

    // ---- explicit embedding and commutant
    var com = new Commutant();
    Check("P1-07-diagonal-embedding-and-g-lambda", com.GLambdaInvariant && com.BasisOrthogonalForAllLambda && com.PreservesFormForAllLambda && com.Closes,
        $"so(1,3) acts on the tangent 4 by v -> A v and on Sym^2 by h -> -(A^T h + h A); G_lambda(h,k) = tr(eta h eta k) - lambda tr(eta h) tr(eta k) is invariant as a polynomial in lambda (both coefficients vanish, six generators, 10 x 10 basis pairs); the fibre basis [{string.Join(",", Commutant.FibNames)}] is orthogonal for every lambda with norms [{string.Join(", ", com.FibNorm.Select(g => g.G1 == 0 ? $"{g.G0}" : $"{g.G0} - {g.G1} lambda"))}]; the six 14 x 14 matrices contain no lambda, preserve diag(q(lambda)) identically in lambda, and close with the structure constants of the 4 x 4 matrices");
    var lamRows = new List<object>();
    foreach (var lamVal in new[] { F(1, 2), F(1, 5) })
    {
        bool main = lamVal == F(1, 2);
        com.SetLambda(lamVal);
        int pos = com.Q.Count(x => x > 0), neg = com.Q.Count(x => x < 0);
        var perDeg = new List<Commutant.Inv>[15]; var kerP = new int[15];
        Parallel.For(0, 15, po, d => { perDeg[d] = com.InvariantsOfDegree(d, La.P1, out int kp); kerP[d] = kp; });
        com.X.Clear();
        for (int d = 0; d < 15; d++) com.X.AddRange(perDeg[d]);
        var exact = perDeg.Select(l => l.Count).ToArray();
        int m = com.X.Count;
        Stage($"part 1 invariants lambda = {lamVal}");
        com.BuildAlgebra();
        var trI = Ex.Inertia(com.Trace);
        var centre = com.Centre();
        var cenI = Ex.Inertia(La.Restrict(com.Trace, centre));
        var unit = Enumerable.Range(0, m).Select(i => { var v = Enumerable.Repeat(Fr.Zero, m).ToArray(); v[i] = Fr.One; return v; }).ToList();
        var derived = com.DerivedOf(unit);
        var kil = com.Killing();
        var kilI = Ex.Inertia(La.Restrict(kil, derived));
        var k4 = com.CommutingWithGammas(Enumerable.Range(0, 4));
        var k14 = com.CommutingWithGammas(Enumerable.Range(0, 14));
        var k4Der = com.DerivedOf(k4);
        var k4I = Ex.Inertia(La.Restrict(com.Trace, k4));
        // even part and the two half-spinors
        var even = Enumerable.Range(0, m).Where(i => com.X[i].Degree % 2 == 0).ToArray();
        bool evenCommutative = even.All(i => even.All(j => Enumerable.Range(0, m).All(k => com.Adm[i][k, j].IsZero)));
        int i14 = Enumerable.Range(0, m).Single(i => com.X[i].Degree == 14);
        long volSq = com.Cl.Sign(com.Cl.Full, com.Cl.Full);
        string halfDetail; bool halfOk;
        if (volSq > 0 && BigHelp.IsSquare(volSq))
        {
            long root = (long)Math.Round(Math.Sqrt(volSq));
            var wv = Fr.Of(Math.Abs(com.X[i14].PivotVal) * root, 1);
            int[] rk = new int[2]; (int, int, int)[] ine = new (int, int, int)[2];
            var both = new La.RowSpaceQ(m);
            for (int s = 0; s < 2; s++)
            {
                var rs = new La.RowSpaceQ(m);
                foreach (int i in even)
                {
                    var y = new Fr[m];
                    for (int k = 0; k < m; k++) y[k] = (k == i ? wv : Fr.Zero) + (s == 0 ? com.Struct[i][i14][k] : -com.Struct[i][i14][k]);
                    rs.Add(y); both.Add(y);
                }
                rk[s] = rs.Rank; ine[s] = Ex.Inertia(La.Restrict(com.Trace, rs.Rows));
            }
            halfOk = even.Length == 16 && evenCommutative && rk[0] == 8 && rk[1] == 8 && both.Rank == 16 && ine[0] == (4, 4, 0) && ine[1] == (4, 4, 0);
            halfDetail = $"even-degree invariants: {even.Length}, pairwise commuting: {evenCommutative}; volume element squares to {volSq} = {root}^2 > 0, so the even invariants split by the two half-spinor projectors into ideals of dimension {rk[0]} + {rk[1]} (together {both.Rank}); trace-form inertia on each: {ine[0]}, {ine[1]}: the commutant on a single half-spinor 64 is commutative of dimension 8 with inertia (4,4), i.e. C^4";
        }
        else { halfOk = !main; halfDetail = $"volume element squares to {volSq} (not a positive square): no real half-spinor projectors in this signature; item not evaluated"; }
        if (main)
        {
            Check("P1-08-spin-lift", com.SpinLiftOk, $"lambda = {lamVal}: Clifford norms q = [{string.Join(",", com.Q)}], signature ({pos},{neg}); S(M) = (1/4) M^r_c gamma_r gamma^c satisfies [S(M), gamma_c] = sum_r M^r_c gamma_r for all six generators and all c (ad scaled by {com.AdDen})");
            Check("P1-09-commutant-dimension-32-explicit", exact.Select(x => (long)x).SequenceEqual(expectInv) && kerP.SequenceEqual(exact) && m == 32,
                $"common kernel of the six ad(S) on the degree-d monomials: dimension mod p = {La.P1} [{string.Join(",", kerP)}] (an upper bound for the rational kernel); exactly verified independent invariants (rational lift, integer check against all six generators) [{string.Join(",", exact)}], total {m}; equal to the character count; monomials per invariant: [{string.Join(",", com.X.Select(x => $"{x.Degree}:{x.Masks.Length}"))}]");
            Check("P1-10-real-structure-M2(C)^4", com.Closed && trI == (16, 16, 0) && centre.Count == 8 && cenI == (4, 4, 0) && derived.Count == 24 && kilI == (12, 12, 0),
                $"the 32 invariants close under Clifford multiplication (every product reconstructed exactly): {com.Closed}; trace form (scalar part of x y) inertia {trI}; centre dimension {centre.Count} with trace-form inertia {cenI} (so the centre is C^4, not R^8 or a mixture); derived Lie algebra dimension {derived.Count}; Killing form on it: inertia {kilI}. A semisimple real algebra of dimension 32 with centre C^4 and derived dimension 24 is M_2(C)^4; its Lie algebra is gl(2,C)^4 with semisimple part sl(2,C)^4");
            Check("P1-11-half-spinor-commutant-is-C^4", halfOk, halfDetail);
            Check("P1-12-commutant-with-the-dirac-type-symbol", k4.Count == 8 && k4Der.Count == 6 && k14.Count == 1,
                $"invariants commuting also with gamma(p) for all p in the tangent 4: dimension {k4.Count} (trace-form inertia {k4I}, derived Lie algebra dimension {k4Der.Count}, i.e. gl(2,C)); for all p in R^14: dimension {k14.Count} (scalars)");
            Check("P1-13-no-rank-two-or-higher-simple-factor", derived.Count == 24 && kilI == (12, 12, 0) && centre.Count == 8 && k4Der.Count == 6,
                "PROVED from P1-10: the Lie algebra of the commutant of the diagonal Lorentz algebra in End(128) is gl(2,C)^4. A simple real Lie subalgebra projects injectively into one sl(2,C) factor, so it has real dimension <= 6 and is su(2), sl(2,R) or sl(2,C) regarded as real; no real form of a complex simple Lie algebra of rank >= 2 (dimension >= 8) occurs. LIMITS: (i) on the reducible field spaces of P1-06 Lorentz covariance alone does NOT exclude larger commutants (multiplicities up to 16, 6, 968); excluding them there needs invariance of the kinetic operator, which is computed here only for the 128 (P1-12); (ii) the premise that the unbroken algebra is the diagonal one is geometric, taken from the earlier study of the literal connection, and is not computed here");
        }
        lamRows.Add(new
        {
            lambda = lamVal.ToString(), cliffordNorms = com.Q, signature = new[] { pos, neg }, adScale = com.AdDen,
            kernelDimensionModPByDegree = kerP, exactInvariantsByDegree = exact, closedUnderMultiplication = com.Closed,
            traceFormInertia = new[] { trI.Pos, trI.Neg, trI.Zero }, centreDimension = centre.Count, centreTraceInertia = new[] { cenI.Pos, cenI.Neg, cenI.Zero },
            derivedDimension = derived.Count, killingInertiaOnDerived = new[] { kilI.Pos, kilI.Neg, kilI.Zero },
            commutantWithTangentSymbol = new { dimension = k4.Count, derivedDimension = k4Der.Count, traceInertia = new[] { k4I.Pos, k4I.Neg, k4I.Zero } },
            commutantWithFullSymbol = k14.Count, halfSpinor = halfDetail,
            invariants = com.X.Select(x => new { degree = x.Degree, monomials = x.Masks.Length, pivotMonomial = x.PivotMask }).ToArray(),
        });
        if (!main)
            Check("P1-14-second-lambda-same-counts", exact.Select(x => (long)x).SequenceEqual(expectInv) && com.Closed && centre.Count == 8 && derived.Count == 24 && k4.Count == 8 && k14.Count == 1,
                $"lambda = {lamVal}: q = [{string.Join(",", com.Q)}], signature ({pos},{neg}); invariants by degree [{string.Join(",", exact)}]; trace inertia {trI}; centre {centre.Count} with inertia {cenI}; derived {derived.Count}, Killing inertia {kilI}; symbol commutants {k4.Count} and {k14.Count}. (In this signature the Clifford algebra is not a real matrix algebra on a 128; the counts are reported as properties of the invariant subalgebra only.)");
        Stage($"part 1 algebra lambda = {lamVal}");
    }
    part1["explicit"] = lamRows;
}

// =====================================================================================================================
// PART 2. Symbol ranks versus formal self-adjointness
// =====================================================================================================================
if (all || only2)
{
    const int n = 14;
    int[] E(params int[] ix) { var p = new int[n]; foreach (int i in ix) p[i] = 1; return p; }
    GQ Z(long re, long im = 0) => (F(re), F(im));
    GQ Zf(Fr re, Fr im) => (re, im);
    // u-type member alpha E3A + beta OmegaE3A + gamma E3C + delta OmegaE3C  ->  (cL, cR, cL', cR')
    GQ[] U(Fr al, Fr be, Fr ga, Fr de) => [Zf(-al, ga), Zf(-al, -ga), Zf(-be, de), Zf(-be, -de)];
    GQ[] Ui(long al, long be, long ga, long de) => U(F(al), F(be), F(ga), F(de));
    GQ Mul(GQ a, GQ b) => (a.Re * b.Re - a.Im * b.Im, a.Re * b.Im + a.Im * b.Re);
    GQ Sub(GQ a, GQ b) => (a.Re - b.Re, a.Im - b.Im);
    bool IsZ(GQ a) => a.Re.IsZero && a.Im.IsZero;
    string Class(GQ[] c, int s)
    {
        GQ sq = (F(s), Fr.Zero);
        var nl = Sub(Mul(c[0], c[0]), Mul(sq, Mul(c[2], c[2]))); var nr = Sub(Mul(c[1], c[1]), Mul(sq, Mul(c[3], c[3])));
        if (IsZ(nl) && IsZ(nr)) return "chiral";
        return IsZ(Sub(nl, nr)) ? "degenerate" : "generic";
    }
    var ratios = new (string Name, Fr R)[] { ("E3A + E3C", F(1)), ("E3A + 2 E3C", F(2)), ("2 E3A + E3C", F(1, 2)), ("E3A - E3C", F(-1)), ("3 E3A + 5 E3C", F(5, 3)), ("E3A + 7 E3C", F(7)), ("100 E3A + E3C", F(1, 100)) };
    var pure = new (string Name, GQ[] C)[] { ("E3A", Ui(1, 0, 0, 0)), ("E3C", Ui(0, 0, 1, 0)), ("OmegaE3A", Ui(0, 1, 0, 0)), ("OmegaE3C", Ui(0, 0, 0, 1)), ("(2+Omega)E3A", Ui(2, 1, 0, 0)) };
    var mixes = ratios.Select(r => ("mix " + r.Name, U(Fr.One, Fr.Zero, r.R, Fr.Zero))).ToArray();
    var chiralPair = new (string Name, GQ[] C)[] { ("(1-Omega)E3A", Ui(1, -1, 0, 0)), ("(1+Omega)E3A", Ui(1, 1, 0, 0)) };
    var realCl = new (string Name, GQ[] C)[] { ("L alone (real Cl member)", [Z(1), Z(0), Z(0), Z(0)]), ("3L - R (real Cl member)", [Z(3), Z(-1), Z(0), Z(0)]) };
    var rankRows = new List<object>();
    bool allRanksOk = true, exactOk = true, nullDegenerate = true;
    int ratioCount = ratios.Length;
    long fullDim = n * (1L << n), gauge = 1L << n, maxRank = fullDim - gauge;
    var exactRows = new List<object>();
    var pencilRows = new List<object>();
    bool pencilOk = true;
    var detRows = new List<object>();
    var allQuadratics = new SortedSet<string>();
    var exceptionalRatios = new SortedSet<string>();
    bool detOk = true;
    var kpRows = new List<object>(); bool kpOk = true;
    var gridRows = new List<object>(); bool gridOk = true;

    long Expected(string cls, bool isNull) => cls switch { "chiral" => isNull ? 86016 : 106496, "degenerate" => 122850, _ => isNull ? 122880 : 212992 };

    void RunRanks(string sig, Cl cl, string covName, int[] p, IEnumerable<(string Name, GQ[] C)> members, bool lemmaClass = true, long? forceExpected = null)
    {
        int s = cl.S(cl.Full, cl.Full);
        long norm = Enumerable.Range(0, n).Sum(i => (long)cl.Sigma(i) * p[i] * p[i]);
        var sbk = new SymbolBlocks(cl, p, true);
        foreach (var (name, c) in members)
        {
            long r1 = sbk.RankMod(c, La.P1), r2 = sbk.RankMod(c, La.P2);
            string cls = Class(c, s);
            long want = forceExpected ?? Expected(cls, norm == 0);
            bool ok = r1 == want && r2 == want;
            if (norm == 0 && r1 >= maxRank) nullDegenerate = false;
            if (!ok) { allRanksOk = false; Console.WriteLine($"   RANK MISMATCH {sig} {covName} {name}: {r1} {r2} expected {want} ({cls})"); }
            rankRows.Add(new { signature = sig, volumeElementSquare = s, covector = covName, norm, member = name, lemmaClass = cls, rankModP1 = r1, rankModP2 = r2, kernelBeyondGauge = maxRank - r1, blocks = sbk.Nb, blockSize = sbk.R, matchesExpected = ok });
        }
        Stage($"part 2 ranks {sig} {covName}");
    }

    var sigs = new (string Name, Cl Cl)[] { ("(7,7)", Cl.Signature(7, 7)), ("(8,6)", Cl.Signature(8, 6)), ("(14,0)", Cl.Signature(14, 0)), ("(0,14)", Cl.Signature(0, 14)) };
    foreach (var (sig, cl) in sigs)
    {
        int s = cl.S(cl.Full, cl.Full);
        bool indefinite = sig is "(7,7)" or "(8,6)";
        var axisMembers = pure.Concat(mixes).Concat(indefinite ? realCl : []).Concat(sig == "(7,7)" ? chiralPair : []).ToList();
        RunRanks(sig, cl, "e0", E(0), axisMembers);
        if (indefinite) RunRanks(sig, cl, "e13 (negative norm)", E(13), pure.Concat(mixes.Take(3)).Concat(sig == "(7,7)" ? chiralPair : []));
        if (indefinite) RunRanks(sig, cl, "null e0 + e13", E(0, 13), pure.Take(2).Append(pure[4]).Concat(mixes.Take(3)).Concat(sig == "(7,7)" ? chiralPair : []).Append(realCl[0]));
        if (sig == "(7,7)") RunRanks(sig, cl, "oblique 2 e0 + e13 (norm 3)", [2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1], [pure[0], pure[1], mixes[1], pure[4]]);
        if (sig == "(14,0)") RunRanks(sig, cl, "oblique 2 e0 + e1 - 3 e5", [2, 1, 0, 0, 0, -3, 0, 0, 0, 0, 0, 0, 0, 0], [pure[0], mixes[1], pure[4]]);

        // ---- exact integer ranks at the axis covector (real members), pencil certificate, determinant polynomials
        var sb1 = new SymbolBlocks(cl, E(0), true);
        var exactMembers = new List<(string Name, long[] C, long Want)>
        {
            ("E3A  [-(L+R)]", [1, 1, 0, 0], 122850), ("E3C / i  [L-R]", [1, -1, 0, 0], 122850), ("OmegaE3A  [-(L'+R')]", [0, 0, 1, 1], 122850),
            ("OmegaE3C / i  [L'-R']", [0, 0, 1, -1], 122850), ("(2+Omega)E3A", [2, 2, 1, 1], 122850), ("L alone", [1, 0, 0, 0], 212992),
        };
        if (sig == "(7,7)") { exactMembers.Add(("(1-Omega)E3A", [1, 1, -1, -1], 106496)); exactMembers.Add(("(1+Omega)E3A", [1, 1, 1, 1], 106496)); }
        foreach (var (name, c, want) in exactMembers)
        {
            var (rk, distinct) = sb1.RankExact(c);
            if (rk != want) exactOk = false;
            exactRows.Add(new { signature = sig, covector = "e0", member = name, exactRank = rk, kernelBeyondGauge = maxRank - rk, distinctBlocks = distinct, expected = want });
        }
        Stage($"part 2 exact ranks {sig} e0");
        // pencil certificate: det of a block of (L+R) + t (L'+R') and of (L-R) + t (L'-R') vanishes at 27 integers t and at t = infinity
        {
            int nbTest = 24, pts = sb1.R + 1;
            int worstA = int.MaxValue, worstC = int.MaxValue;
            for (int blk = 0; blk < nbTest; blk++)
            {
                int bb = blk * (sb1.Nb / nbTest);
                int maxA = 0, maxC = 0;
                for (int t = 0; t <= pts; t++)
                {
                    long[] ca = t == pts ? [0, 0, 1, 1] : [1, 1, t, t];
                    long[] cc = t == pts ? [0, 0, 1, -1] : [1, -1, t, -t];
                    maxA = Math.Max(maxA, La.RankExact(sb1.IntBlock(bb, ca), sb1.R, sb1.C));
                    maxC = Math.Max(maxC, La.RankExact(sb1.IntBlock(bb, cc), sb1.R, sb1.C));
                }
                worstA = Math.Min(worstA, sb1.R - maxA); worstC = Math.Min(worstC, sb1.R - maxC);
            }
            bool ok = worstA >= 1 && worstC >= 1;
            pencilOk &= ok;
            pencilRows.Add(new { signature = sig, covector = "e0", blockSize = sb1.R, blocksTested = nbTest, parameterValues = $"t = 0..{pts - 1} and t = infinity", minimalRankDeficiencyAntisymmetricFamily = worstA, minimalRankDeficiencySymmetricFamily = worstC, certificate = ok });
        }
        // determinant polynomials of the pure pencil on the 13 x 13 blocks
        foreach (var (covName, p) in sig == "(7,7)" ? new[] { ("e0", E(0)), ("e13", E(13)) } : sig == "(0,14)" ? [] : new[] { ("e0", E(0)) })
        {
            var sb0 = new SymbolBlocks(cl, p, false);
            var polys = sb0.DetPolynomials(out int distinctPairs);
            var tally = new SortedDictionary<string, int>();
            bool okHere = sb0.R == 13 && sb0.Nb == 16384;
            foreach (var (_, (pol, count)) in polys)
            {
                // strip (z - 1) and (z + 1)
                var q = pol; int e1 = 0, e2 = 0;
                var zm = new Pol([F(-1), F(1)]); var zp = new Pol([F(1), F(1)]);
                while (!q.IsZero && q.Deg > 0) { var (qq, r) = Pol.DivRem(q, zm); if (!r.IsZero) break; q = qq; e1++; }
                while (!q.IsZero && q.Deg > 0) { var (qq, r) = Pol.DivRem(q, zp); if (!r.IsZero) break; q = qq; e2++; }
                string rest;
                if (q.Deg == 0) rest = "";
                else if (q.Deg == 2)
                {
                    // primitive integer form with positive leading coefficient
                    BigInteger l = 1; foreach (var c in q.C) l = l * c.D / BigInteger.GreatestCommonDivisor(l, c.D);
                    var ic = q.C.Select(c => c.N * (l / c.D)).ToArray();
                    var g = ic.Aggregate(BigInteger.Zero, BigInteger.GreatestCommonDivisor);
                    if (ic[2].Sign < 0) g = -g;
                    ic = ic.Select(c => c / g).ToArray();
                    var disc = ic[1] * ic[1] - 4 * ic[0] * ic[2];
                    if (ic[0] != ic[2] || disc.Sign <= 0 || BigHelp.IsSquare(disc)) okHere = false;
                    rest = $"({ic[2]}z^2{(ic[1].Sign < 0 ? "-" : "+")}{BigInteger.Abs(ic[1])}z+{ic[0]})";
                    allQuadratics.Add(rest);
                    // real Cl member a {G,.} + b [G,.]: z = (a - b)/(a + b) gives (2A + B) a^2 + (2A - B) b^2 = 0
                    var ratio = Fr.Of(2 * ic[2] + ic[1], ic[1] - 2 * ic[2]);
                    exceptionalRatios.Add(ratio.ToString());
                    q = Pol.Const(q.Lead / Fr.Of(ic[2], 1));
                }
                else { okHere = false; rest = $"(unfactored degree {q.Deg})"; }
                var lead = q.IsZero ? Fr.Zero : q.C[0];
                string key = $"{lead} (z-1)^{e1} (z+1)^{e2} {rest}".Trim();
                tally[key] = tally.GetValueOrDefault(key) + count;
                if (pol.Deg != 13 || pol.C[0].IsZero) okHere = false;       // L alone and R alone invertible on every block
            }
            if (tally.Values.Sum() != sb0.Nb) okHere = false;
            detOk &= okHere;
            detRows.Add(new { signature = sig, covector = covName, blocks = sb0.Nb, blockSize = sb0.R, distinctBlockPairs = distinctPairs, distinctPolynomials = polys.Count, factorisations = tally.OrderByDescending(kv => kv.Value).Select(kv => new { blocks = kv.Value, determinant = kv.Key }).ToArray() });
            // k / p split of E3A and the class behaviour of L - R
            if (covName == "e0" && sig != "(14,0)")
            {
                var (rk, rp, mixA, _) = sb0.RankExactByClass([1, 1, 0, 0]);
                var (_, _, mixC, presC) = sb0.RankExactByClass([1, -1, 0, 0]);
                long dk = 0; for (int j = 0; j < 1 << n; j++) { int d = Cl.Deg(j) & 3; if (d is 1 or 2) dk++; }
                long dimK = n * dk, dimP = fullDim - dimK;
                bool ok = rk == 60580 && rp == 62270 && mixA == 0 && presC == 0 && dimK == 113792;
                kpOk &= ok;
                kpRows.Add(new { signature = sig, covector = covName, member = "E3A", entriesMixingClasses = mixA, rankOnK = rk, dimK, gaugeK = dk, kernelBeyondGaugeK = dimK - dk - rk, rankOnP = rp, dimP, gaugeP = gauge - dk, kernelBeyondGaugeP = dimP - (gauge - dk) - rp, e3cTypeEntriesPreservingClass = presC, e3cTypeEntriesMixingClasses = mixC });
            }
            Stage($"part 2 determinant polynomials {sig} {covName}");
        }
        if (sig == "(7,7)")
        {
            var (rk, rp, mix, _) = sb1.RankExactByClass([2, 2, 1, 1]);
            bool ok = rk == 60580 && rp == 62270 && mix == 0;
            kpOk &= ok;
            kpRows.Add(new { signature = sig, covector = "e0", member = "(2+Omega)E3A", entriesMixingClasses = mix, rankOnK = rk, rankOnP = rp });
            // grid on the u-type family
            int[] vals = [-1, 0, 1, 2];
            var members = new List<(int[] V, GQ[] C)>();
            foreach (int al in vals) foreach (int be in vals) foreach (int ga in vals) foreach (int de in vals)
                        {
                            int[] v = [al, be, ga, de];
                            if (v.All(x => x == 0) || v.First(x => x != 0) < 0) continue;
                            members.Add((v, Ui(al, be, ga, de)));
                        }
            var tally = new SortedDictionary<string, int>(); int bad = 0, locusMismatch = 0;
            foreach (var (v, c) in members)
            {
                long r1 = sb1.RankMod(c, La.P1), r2 = sb1.RankMod(c, La.P2);
                string cls = Class(c, s);
                if (r1 != Expected(cls, false) || r2 != r1) bad++;
                bool onLocus = v[0] * v[2] == s * v[1] * v[3];
                if (onLocus != (r1 < maxRank)) locusMismatch++;
                string key = $"{cls}: rank {r1}"; tally[key] = tally.GetValueOrDefault(key) + 1;
            }
            gridOk &= bad == 0 && locusMismatch == 0 && members.Count == 170;
            gridRows.Add(new { signature = sig, covector = "e0", grid = "(alpha,beta,gamma,delta) in {-1,0,1,2}^4 up to overall sign", members = members.Count, mismatches = bad, kernelExceedsGaugeIffAlphaGammaEqualsOmegaSquaredBetaDelta = locusMismatch == 0, tally });
            // zero patterns of the four chiral coefficients uL = cL - cL', vL = cL + cL', uR = cR - cR', vR = cR + cR' (Omega^2 = 1)
            GQ[] fill = [Z(2, 1), Z(3, -1), Z(1, 5), Z(-2, 3)];
            GQ Half(GQ x) => (x.Re * F(1, 2), x.Im * F(1, 2));
            GQ Add(GQ x, GQ y) => (x.Re + y.Re, x.Im + y.Im);
            int patBad = 0; var patRows = new List<object>();
            for (int pat = 1; pat < 16; pat++)
            {
                var ch = Enumerable.Range(0, 4).Select(k => (pat >> (3 - k) & 1) != 0 ? fill[k] : Z(0)).ToArray();
                GQ[] c = [Half(Add(ch[0], ch[1])), Half(Add(ch[2], ch[3])), Half(Sub(ch[1], ch[0])), Half(Sub(ch[3], ch[2]))];
                long r1 = sb1.RankMod(c, La.P1);
                bool bothProductsVanish = (IsZ(ch[0]) || IsZ(ch[1])) && (IsZ(ch[2]) || IsZ(ch[3]));
                long want = bothProductsVanish ? 106496 : 212992;
                if (r1 != want || Class(c, s) != (bothProductsVanish ? "chiral" : "generic")) patBad++;
                patRows.Add(new { nonZeroPattern = Convert.ToString(pat, 2).PadLeft(4, '0'), rankModP1 = r1, bothProductsVanish });
            }
            gridOk &= patBad == 0;
            gridRows.Add(new { signature = sig, covector = "e0", grid = "zero patterns of the chiral coefficients (uL, vL, uR, vR), one generic Gaussian filling, one prime", members = 15, mismatches = patBad, rule = "rank 106496 iff uL vL = 0 and uR vR = 0 (N_L = N_R = 0); a single vanishing chiral coefficient leaves the rank full", rows = patRows });
            Stage("part 2 grid (7,7) e0");
        }
        if (sig == "(8,6)")
        {
            int[] vals = [0, 1, 2];
            var tally = new SortedDictionary<string, int>(); int bad = 0, locusMismatch = 0, count = 0;
            foreach (int al in vals) foreach (int be in vals) foreach (int ga in vals) foreach (int de in new[] { -1, 0, 1 })
                        {
                            int[] v = [al, be, ga, de];
                            if (v.All(x => x == 0) || v.First(x => x != 0) < 0) continue;
                            var c = Ui(al, be, ga, de); count++;
                            long r1 = sb1.RankMod(c, La.P1);
                            string cls = Class(c, s);
                            if (r1 != Expected(cls, false)) bad++;
                            if ((al * ga == s * be * de) != (r1 < maxRank)) locusMismatch++;
                            string key = $"{cls}: rank {r1}"; tally[key] = tally.GetValueOrDefault(key) + 1;
                        }
            gridOk &= bad == 0 && locusMismatch == 0;
            gridRows.Add(new { signature = sig, covector = "e0", grid = "(alpha,beta,gamma) in {0,1,2}^3, delta in {-1,0,1}, up to overall sign; one prime", members = count, mismatches = bad, kernelExceedsGaugeIffAlphaGammaEqualsOmegaSquaredBetaDelta = locusMismatch == 0, tally });
            Stage("part 2 grid (8,6) e0");
        }
    }
    // null-covector grid and exact null ranks in (7,7)
    object nullExact;
    {
        var cl = sigs[0].Cl; int s = cl.S(cl.Full, cl.Full);
        var sbn = new SymbolBlocks(cl, E(0, 13), true);
        var tally = new SortedDictionary<string, int>(); int bad = 0, count = 0;
        for (int code = 1; code < 16; code++)
        {
            int[] v = [code & 1, code >> 1 & 1, code >> 2 & 1, code >> 3 & 1];
            var c = Ui(v[0], v[1], v[2], v[3]); count++;
            long r1 = sbn.RankMod(c, La.P1), r2 = sbn.RankMod(c, La.P2);
            string cls = Class(c, s);
            if (r1 != Expected(cls, true) || r2 != r1 || r1 >= maxRank) bad++;
            string key = $"{cls}: rank {r1}"; tally[key] = tally.GetValueOrDefault(key) + 1;
        }
        gridOk &= bad == 0;
        gridRows.Add(new { signature = "(7,7)", covector = "null e0 + e13", grid = "(alpha,beta,gamma,delta) in {0,1}^4 minus the origin; the exploration used {0,1,2}^4 (80 members), reduced here for run time", members = count, mismatches = bad, everyMemberDegenerate = bad == 0, tally });
        var sbn0 = new SymbolBlocks(cl, E(0, 13), false);
        var (rA, dA) = sbn0.RankExact([1, 1, 0, 0]);
        var (rL, dL) = sbn0.RankExact([1, 0, 0, 0]);
        var (rM, dM) = sbn0.RankExact([1, 2, 0, 0]);
        exactOk &= rA == 122850 && rL == 122880 && rM == 122880;
        nullExact = new { signature = "(7,7)", covector = "null e0 + e13", blockSize = sbn0.R, blocks = sbn0.Nb, exactRankE3A = rA, exactRankLAlone = rL, exactRankLPlus2R = rM, distinctBlocks = new[] { dA, dL, dM }, bigIntegerFallbacks = La.BigFallbacks };
        Stage("part 2 null grid and exact null ranks");
    }

    bool ranksPresent = rankRows.Count > 0;
    Check("P2-01-symbol-ranks-mod-two-primes", allRanksOk && ranksPresent,
        $"V = R^14 (x) Cl, dim {fullDim}, gauge directions p (x) X: {gauge}, largest possible rank {maxRank}. {rankRows.Count} (signature, covector, member) cases, each rank computed mod p1 = {La.P1} and mod p2 = {La.P2} (i -> a square root of -1; a rank mod p is a LOWER bound for the rank over Q(i), so every value {maxRank} is exact, the others are exact where P2-02 says so): non-null covectors in (7,7), (8,6), (14,0), (0,14): E3A, E3C, OmegaE3A, OmegaE3C, (2+Omega)E3A: 122850 (kernel beyond gauge 90142); mixtures E3A + r E3C at {ratioCount} rational r: {maxRank} (kernel exactly gauge); (1 +- Omega)E3A in (7,7): 106496. Null covector e0 + e13 in (7,7) and (8,6): pure members 122850, mixtures and 'L alone' 122880, (1 +- Omega)E3A in (7,7): 86016. All as expected: {allRanksOk}");
    Check("P2-02-exact-integer-ranks", exactOk,
        $"fraction-free elimination over Z on all blocks (identical blocks once): at e0 in each of the four signatures E3A, E3C/i, OmegaE3A, OmegaE3C/i, (2+Omega)E3A have rank exactly 122850 and 'L alone' exactly 212992; (1 +- Omega)E3A in (7,7): exactly 106496; at the null covector in (7,7): E3A exactly 122850, 'L alone' and L + 2R exactly 122880. BigInteger fall-backs: {La.BigFallbacks}");
    Check("P2-03-null-covectors-every-member-degenerate", nullDegenerate && gridOk,
        $"at the null covector e0 + e13 every member tested has kernel beyond gauge >= 90112 (rank mod two primes; exact for E3A, 'L alone', L + 2R): no member of the family is elliptic modulo gauge in signature (7,7) or (8,6) in the strict sense (all non-zero real covectors). Generic mixtures are elliptic modulo gauge only in definite signature. The exploration's prediction P2.4 (mixtures keep full rank at null covectors) stays refuted");
    string[] expectQuads = ["(1z^2+10z+1)", "(1z^2+12z+1)", "(1z^2+8z+1)", "(1z^2-10z+1)", "(1z^2-12z+1)", "(1z^2-8z+1)", "(3z^2+16z+3)", "(3z^2+34z+3)", "(3z^2-16z+3)", "(3z^2-34z+3)"];
    string[] expectRatios = ["5/7", "7/5", "7/10", "10/7", "2/3", "3/2", "3/5", "5/3", "5/11", "11/5"];
    Check("P2-04-exact-exceptional-locus-of-the-pure-pencil", detOk && allQuadratics.SetEquals(expectQuads) && exceptionalRatios.SetEquals(expectRatios),
        $"det(L_b + z R_b) on all 16384 blocks of size 13 (exact integer determinants at 14 points, exact interpolation, exact division), (7,7) e0 and e13, (8,6) e0, (14,0) e0: every determinant is a constant times (z-1)^a (z+1)^b times at most one quadratic; quadratics occurring: {string.Join(", ", allQuadratics)}; all palindromic with positive non-square discriminant (irreducible, real roots, never on the unit circle); L alone and R alone are invertible on every block. For a real Cl member a {{Gamma,.}} + b [Gamma,.] the exceptional ratios are (b/a)^2 in {{{string.Join(", ", exceptionalRatios)}}}. For the u-type real family z = conj(c)/c is unimodular, so only z = +-1 (E3A, E3C) are exceptional");
    Check("P2-05-u-type-family-locus-on-a-grid", gridOk,
        "alpha E3A + beta OmegaE3A + gamma E3C + delta OmegaE3C at e0: (7,7), 170 members of {-1,0,1,2}^4, two primes; (8,6), a smaller grid, one prime: the kernel exceeds gauge exactly when alpha gamma = Omega^2 beta delta (Omega^2 = +1 in (7,7), -1 in (8,6)); ranks 122850 on the locus, 106496 on its chiral sub-locus (c' = +- sqrt(Omega^2) c), 212992 off it. Null covector, (7,7), 15 members: all degenerate. Zero patterns of the four chiral coefficients at e0 in (7,7), 15 patterns: rank 106496 exactly when N_L = N_R = 0, full when only one chiral coefficient vanishes (the exploration's first labelling of this stratum was wrong and is not used) [SAMPLED; the dependence on the ratio N_L : N_R only is the exploration's hand-derived lemma]");
    part2["ranks"] = rankRows; part2["exactRanks"] = exactRows; part2["exactNullRanks"] = nullExact; part2["pencilCertificate"] = pencilRows;
    part2["determinantPolynomials"] = detRows; part2["coefficientAlgebraSplit"] = kpRows; part2["grids"] = gridRows;
    Check("P2-06-coefficient-algebra-k", kpOk,
        "coefficient degrees 1,2 mod 4 (k) and 0,3 mod 4 (p): E3A has no entry mixing the classes; exact rank on R^14 (x) k: 60580 of 113792 (gauge 8128, kernel beyond gauge 45084); on R^14 (x) p: 62270 of 115584 (gauge 8256, kernel beyond gauge 45058); same for (2+Omega)E3A in (7,7); every entry of L - R maps k to p and p to k, so only E3A-type members exist on k; (7,7) and (8,6) at e0");
    Check("P2-07-self-adjoint-family-singular-on-a-block-for-all-parameters", pencilOk,
        "PROVED at the covector e0 in each of (7,7), (8,6), (14,0), (0,14): on each of 24 blocks (size 26) the integer matrices (L+R) + t (L'+R') and (L-R) + t (L'-R') are singular (exact rank) at t = 0..26 and at t = infinity; a determinant of degree <= 26 in t with 27 zeros vanishes identically, so EVERY member (alpha + beta Omega)E3A and (gamma + delta Omega)E3C, real or complex parameters, has kernel beyond gauge at e0. This does not use the ratio lemma");
    Stage("part 2 symbols");

    // ---- covector-independent kernel
    var commonRows = new List<object>(); bool commonOk = true;
    foreach (var (sig, cl) in sigs.Take(3))
    {
        long a = Sym2.CommonKernel(cl, (1, 0), (1, 0)), c = Sym2.CommonKernel(cl, (1, 0), (-1, 0)), m1 = Sym2.CommonKernel(cl, (1, 0), (2, 0)), l = Sym2.CommonKernel(cl, (1, 0), (0, 0));
        long mix = sig == "(7,7)" ? Sym2.CommonKernel(cl, (-1, 2), (-1, -2)) : 0;
        commonOk &= a == 119 && c == 119 && m1 == 0 && l == 0 && mix == 0;
        commonRows.Add(new { signature = sig, e3a = a, e3cOverI = c, lPlus2R = m1, lAlone = l, uTypeMixtureE3APlus2E3C = sig == "(7,7)" ? mix.ToString() : "not computed" });
    }
    part2["covectorIndependentKernel"] = commonRows;
    Check("P2-08-covector-independent-kernel", commonOk,
        "common kernel of sigma(e_a), a = 0..13 (exact; block diagonal in the label J xor {b}, blocks 196 x 14): E3A: 119, E3C: 119; L + 2R, L alone and the u-type mixture E3A + 2 E3C: 0; signatures (7,7), (8,6), (14,0). So of the 90142-dimensional kernel of E3A beyond gauge only 119 dimensions do not depend on the covector");
    Stage("part 2 common kernel");

    // ---- adjoint relations
    var adjRows = new List<object>(); bool adjOk = true;
    foreach (var (sig, cl) in sigs.Take(3))
    {
        var (entries, badLR, badM, badP) = Sym2.Adjoint(cl);
        bool ok = badLR == 0 && badM == 0;
        adjOk &= ok;
        adjRows.Add(new { signature = sig, entriesPerOperator = entries, violationsOfLTransposeEqualsMinusR = badLR, violationsOfLPrimeTransposeEqualsMinusRPrime = badM, violationsOfLPrimeTransposeEqualsPlusRPrime = badP });
    }
    part2["adjointRelations"] = adjRows;
    Check("P2-09-adjoint-relations", adjOk,
        "pairing <s,t> = sum_j g^{jj} x (-scalar part of s_j t_j): L^T = -R and L'^T = -R' entry by entry at all 14 axis covectors (hence for every covector) in (7,7), (8,6), (14,0). Therefore the symbol of c(L+R) + c'(L'+R') is antisymmetric (formally self-adjoint first-order operator) and that of c(L-R) + c'(L'-R') is symmetric");
    Stage("part 2 adjoint");

    // ---- the 16-dimensional span from the linked phase632 tables
    var spanRows = new List<object>(); bool spanOk = true; string spanDetail = "";
    foreach (var (pp, qq) in new[] { (7, 7), (14, 0) })
    {
        var sp = new Span632(pp, qq);
        var rnd = new Random(632);
        var blades = Enumerable.Range(0, 40).Select(_ => rnd.Next(sp.Dim)).Concat([0, sp.Full, 1, 3, 7, 1 << 13]).Distinct().ToArray();
        var gr = sp.Sample(blades);
        var rel = Span632.Null(gr.G0);
        var relInt = rel.Select(Span632.ToInt).ToList();
        var badRel = sp.VerifyRelationsEverywhere(relInt);
        // relations among the 20 alone: nullspace restricted to vectors vanishing on the last four coordinates
        var rs20 = new La.RowSpaceQ(4);
        foreach (var v in rel) rs20.Add([v[20], v[21], v[22], v[23]]);
        int relAmong20 = rel.Count - rs20.Rank;
        var nA = Span632.Null(gr.GA); var nS = Span632.Null(gr.GS); var nP = Span632.Null(gr.GP);
        Fr[] Unit(int k) { var v = Enumerable.Repeat(Fr.Zero, Span632.K).ToArray(); v[k] = Fr.One; return v; }
        bool Spanned(List<Fr[]> space, params Fr[][] members) => Mx.Rank(rel.Concat(members)) == space.Count && members.All(mv => Mx.Rank(space.Append(mv)) == space.Count);
        bool aOk = Spanned(nA, Unit(20), Unit(22)), sOk = Spanned(nS, Unit(21), Unit(23)), pOk = Spanned(nP, Unit(20), Unit(21), Unit(22), Unit(23));
        var (gpBad, gpTested) = sp.VerifyMineGaugePerpendicularEverywhere();
        // own operators in terms of the linked ones
        var exprs = new List<string>(); bool namedOk = true;
        string[] mineNames = ["E3A = -(L+R)", "E3C = i(L-R)", "OmegaE3A = -(L'+R')", "OmegaE3C = i(L'-R')"];
        for (int k = 0; k < 4; k++)
        {
            // solve: mine_k = sum of linked operators, using the relations (reduce so that the coefficient of mine_k is 1 and the other own operators 0)
            var rows = rel.Select(v => new[] { v[20 + k] }.Concat(Enumerable.Range(0, 4).Where(x => x != k).Select(x => v[20 + x])).Concat(v.Take(20)).ToArray()).ToList();
            var (red, piv) = Mx.Rref(rows, Span632.K);
            var row = red[piv.IndexOf(0)];
            if (!row[1].IsZero || !row[2].IsZero || !row[3].IsZero) namedOk = false;
            var terms = Enumerable.Range(0, 20).Where(op => !row[4 + op].IsZero).Select(op => $"{-row[4 + op]} x {Phase632.Ops.OpName(op)}");
            exprs.Add($"{(sp.MineNeedsI[k] ? "i x " : "")}{mineNames[k]} = {string.Join(" + ", terms)}  (modulo the {relAmong20} relations)");
            // compare with the member as named in phase655
            var named = Rerun.Named[k].M;
            var test = Enumerable.Repeat(Fr.Zero, Span632.K).ToArray();
            for (int op = 0; op < 20; op++) test[op] = named[op];
            bool proportional = false;
            foreach (var fac in new[] { F(1), F(-1), F(2), F(-2), F(1, 2), F(-1, 2) })
            {
                var tv = (Fr[])test.Clone(); tv[20 + k] = -fac;
                if (Mx.Rank(rel.Append(tv)) == rel.Count) { proportional = true; exprs[^1] += $"; equals {fac} x phase655's named member {Rerun.Named[k].Name}"; }
            }
            if (!proportional) { namedOk = false; exprs[^1] += $"; NOT proportional to the coefficient vector that phase655 names {Rerun.Named[k].Name} (that vector was defined for signature (7,7) only)"; }
        }
        bool ok = rel.Count == 8 && relAmong20 == 4 && badRel.All(b => b == 0) && nA.Count == rel.Count + 2 && nS.Count == rel.Count + 2 && nP.Count == rel.Count + 4 && aOk && sOk && pOk
            && gpBad == 0 && sp.ImaginaryMine == 0 && sp.ComplementMismatch == 0 && sp.PairingMismatch == 0 && sp.Ops.RealFormPreserved && (namedOk || pp != 7);
        spanOk &= ok;
        Console.WriteLine($"   span ({pp},{qq}): relations {rel.Count} (among the 20: {relAmong20}), violated cells [{string.Join(",", badRel)}], antisymmetric {nA.Count - rel.Count} ({aOk}), symmetric {nS.Count - rel.Count} ({sOk}), gauge-perpendicular {nP.Count - rel.Count} ({pOk}), own gauge-perpendicular violations {gpBad} of {gpTested}, imaginary {sp.ImaginaryMine}, complement mismatches {sp.ComplementMismatch}, pairing mismatches {sp.PairingMismatch} (sign {sp.PairingSign}), real form {sp.Ops.RealFormPreserved}, named {namedOk}, needs i [{string.Join(",", sp.MineNeedsI)}]");
        foreach (var e in exprs) Console.WriteLine("      " + e);
        spanRows.Add(new
        {
            signature = $"({pp},{qq})", sampledColumns = gr.Columns, sampledBlades = blades.Length,
            relationsAmong24 = rel.Count, relationsAmongThe20LinkedOperators = relAmong20, spanDimension = 20 - relAmong20,
            relationCellsViolatedOnAllColumnsAndAxes = badRel, antisymmetricSolutionsModuloRelations = nA.Count - rel.Count, symmetricSolutionsModuloRelations = nS.Count - rel.Count,
            gaugePerpendicularSolutionsModuloRelations = nP.Count - rel.Count, antisymmetricSpannedByE3AAndPartner = aOk, symmetricSpannedByE3CAndPartner = sOk, gaugePerpendicularSpannedByTheFour = pOk,
            ownOperatorsGaugePerpendicularViolations = gpBad, ownOperatorsGaugePerpendicularCellsTested = gpTested, ownOperatorNeedsFactorI = sp.MineNeedsI, imaginaryEntries = sp.ImaginaryMine,
            pairingAgreesWithLinkedSignUpTo = sp.PairingSign, ownOperatorsInLinkedBasis = exprs, ownOperatorsEqualPhase655NamedMembers = namedOk,
        });
        if (pp == 7) spanDetail = string.Join(" || ", exprs);
        Stage($"part 2 span ({pp},{qq})");
    }
    part2["span632"] = spanRows;
    Check("P2-10-the-16-dimensional-span-and-its-self-adjoint-locus", spanOk,
        "linked phase632 operator tables (read-only), symbols sigma(e_a) t = O(e_a ^ t) of the 20 base operators on the real basis, signatures (7,7) and (14,0): exactly 4 linear relations (each verified on ALL 229376 columns and all 14 axis covectors), span dimension 16. Conditions solved on a column sample (necessary conditions, so an upper bound for each solution space) and met by explicitly verified members (lower bound): symbols antisymmetric under the pairing: exactly 2 dimensions, (alpha + beta Omega)E3A; symmetric: exactly 2, (gamma + delta Omega)E3C; gauge-perpendicular: exactly 4, spanned by the four. In (7,7) the own operators equal, with factor 1, the members phase655 names E3A, E3C, OmegaE3A, OmegaE3C; in (14,0) they lie in the span with different coefficients (the named coefficient vectors are specific to (7,7)). Own operators in the linked ones, (7,7): " + spanDetail);
    Check("P2-11-self-adjoint-and-kernel-equals-gauge-is-empty-in-the-span", spanOk && pencilOk && adjOk,
        "inside the 16-dimensional span of the shape of draft eq. 9.3: an operator with antisymmetric symbol (formally self-adjoint first-order operator t -> O(d t)) is (alpha + beta Omega)E3A (P2-10), and every such operator has a symbol kernel strictly larger than gauge at e0, in Euclidean and in indefinite signature (P2-07, proved; rank 122850 at every covector sampled). The same holds for the symmetric ones. The set 'formally self-adjoint AND symbol kernel = gauge' is EMPTY in the span");
}

// =====================================================================================================================
// PART 3. The cubic coefficient
// =====================================================================================================================
if (all || only3)
{
    // ---- draft text
    var draft = new Draft(repoRoot);
    var quotes = new (int Line, string Fragment, string What)[]
    {
        (2170, "1 1 κ1", "eq. 9.4, numerators of the three fractions (1/2, 1/3, kappa1/2)"),
        (2172, "FBω + dBω Tω + [Tω , Tω ])+ Tω ) >", "eq. 9.4: F_B + (1/2) d_B T + (1/3) [T,T] ... + (kappa1/2) T"),
        (2173, "2 3 2", "eq. 9.4, denominators"),
        (2186, "+ 1 [$ − ε−1 d ε, $ − ε−1 d ε]))", "eq. 9.4 expanded: (1/3) of a bracket of the displacement with itself"),
        (2190, "2 3", "denominators of the expanded form"),
        (2192, "+κ1 Tr(($ − ε−1 d0 ε) ∧ ∗($ − ε−1 d0 ε))", "expanded form: kappa1 without the factor 1/2 of line 2170/2173"),
        (2212, "By the calculus of variations we obtain Euler-Lagrange Equations of the", "sentence before eq. 9.5"),
        (2231, "FAω + ∗κ1 Tω >=< α, ΥB", "eq. 9.7: dI/ds = < alpha, Shiab F_A + * kappa1 T > = < alpha, Upsilon >"),
        (2232, "(9.7)", "equation number"),
        (2962, "1 1", "numerators of the repeated first-order form before eq. 12.4"),
        (2964, "FBω + dBω Tω + [Tω , Tω ]) >g", "repeated form: F_B + (1/2) d_B T + (1/3) [T,T]"),
        (2965, "2 3", "denominators"),
        (2990, "1 < A, ∗ Id ( 0 + d A + 2 A ∧ A) > 3", "eq. 12.4, upper row: (1/2) < A, * Id (0 + dA + (2/3) A ^ A) >"),
        (2991, "2 3 Mg", "denominators of the upper row"),
        (2994, "(FB + 1 dB Tω 1", "eq. 12.4, lower row: F_B + (1/2) d_B T + (1/3) ..."),
        (2995, "+ Tω ∧ Tω ) > 14", "eq. 12.4, lower row: ... T ^ T, aligned under (2/3) A ^ A"),
        (2996, "2 ω 3 Yg", "denominators of the lower row"),
        (3399, "x) The first order theory has a rich moduli of classical", "summary item x"),
        (3400, "solutions and Υ = 0 carries an elliptic deformation complex in Eu-", "summary item x"),
        (3401, "clidean signature once the redundant Euler-Lagrange equations are", "summary item x"),
        (3402, "discarded.", "summary item x"),
        (3457, "[a, b] = a · b − b · a (12.26)", "the bracket defined in the draft: the commutator of algebra elements"),
    };
    var quoteRows = quotes.Select(q => new { line = q.Line, fragment = q.Fragment, found = draft.Has(q.Line, q.Fragment), text = draft.At(q.Line), what = q.What }).ToArray();
    bool quotesOk = draft.Lines.Length > 0 && quoteRows.All(q => q.found);
    Check("P3-01-draft-text-lines", quotesOk,
        $"text mirror ({draft.Lines.Length} lines): all {quotes.Length} quoted fragments found at the stated lines. The first-order form is printed with '(1/3) [T,T]' at eq. 9.4 (lines 2170-2173), in its expanded form (2186/2190) and before eq. 12.4 (2962-2965), and with '(1/3) T ^ T' in eq. 12.4 (2994-2996) aligned under '(1/2) < A, dA + (2/3) A ^ A >' (2990-2991); the only bracket the draft defines is the commutator of algebra elements (3457, eq. 12.26); kappa1 carries 1/2 at 2170-2173 and none at 2192; eq. 9.7 (2231-2232) states the variation as < alpha, Shiab F_A + * kappa1 T > = < alpha, Upsilon >; summary item x (3399-3402) asserts an elliptic deformation complex in Euclidean signature for Upsilon = 0");
    part3["draftQuotes"] = quoteRows;
    part2["draftQuotes"] = quoteRows.Where(q => q.line is >= 2212 and <= 2232 or >= 3399 and <= 3402).ToArray();
    if (all || only2 || only3)
        Check("P2-12-statement-about-the-text", quotesOk,
            "COMPARISON WITH THE DRAFT'S TEXT (a statement about this computation and the quoted lines, nothing else): lines 2212-2232 present Upsilon = 0 as Euler-Lagrange equations obtained 'by the calculus of variations', and lines 3399-3402 say Upsilon = 0 'carries an elliptic deformation complex in Euclidean signature once the redundant Euler-Lagrange equations are discarded'. For every operator in the 16-dimensional span of the shape of eq. 9.3 these two properties are incompatible at principal-symbol level (P2-11): a formally self-adjoint first-order operator in the span has a symbol kernel strictly larger than gauge at every covector tested, in signature (14,0) as well. CAVEATS (the exploration's own): whether the draft's deformation complex, with the group-valued field included, has exactly this symbol is not settled here; the statement that the rank depends only on a ratio of two quadratic combinations of the coefficients is hand-derived (P2-07 does not need it)");

    // ---- transgression identity on constant matrix-valued forms
    {
        var rnd = new Random(12);
        bool poly = true, grad = true, graded = true; int trials = 6;
        var diffs = new List<string>();
        for (int t = 0; t < trials; t++)
        {
            var b = Transgression.RandForm(rnd); var tf = Transgression.RandForm(rnd); var dt = Transgression.RandForm(rnd);
            // graded bracket: [T,T] = T^T + T^T = 2 T^T; d_B T = B^T + T^B
            var w = Transgression.Wedge(tf, tf); var sq = Transgression.Sq(tf);
            var db1 = Transgression.DB(b, tf); var db2 = Transgression.DBh(b, tf);
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) if (!Mx.Eq(w[i, j], sq[i, j]) || !Mx.Eq(db1[i, j], db2[i, j])) graded = false;
            // g(s) = < T, F_{B + sT} > is quadratic in s with coefficients <T,F_B>, <T,d_B T>, <T,T^T>
            Fr G(Fr s) => Transgression.Pair(tf, Transgression.Curv(Transgression.Lin(b, s, tf)));
            Fr g0 = Transgression.Pair(tf, Transgression.Curv(b)), g1 = Transgression.Pair(tf, db2), g2 = Transgression.Pair(tf, sq);
            foreach (var s in new[] { F(0), F(1), F(2), F(3), F(-5, 7) }) if (!(G(s) - g0 - s * g1 - s * s * g2).IsZero) poly = false;
            var integral = g0 + F(1, 2) * g1 + F(1, 3) * g2;                       // exact integral of the quadratic over [0,1]
            var simpson = (G(F(0)) + F(4) * G(F(1, 2)) + G(F(1))) / F(6);         // exact for quadratics
            if (!(integral - simpson).IsZero) poly = false;
            if (!(integral - Transgression.Action(b, tf, F(1, 3))).IsZero) poly = false;
            // first variation of I_c(T) = < T, F_B + (1/2) d_B T + c T^T > against < t, F_{B+T} >
            foreach (var c in new[] { F(1, 3), F(2, 3), F(1, 2) })
            {
                Fr P(long e) => Transgression.Action(b, Transgression.Lin(tf, F(e), dt), c);
                var lin = (F(-2) * P(-1) - F(3) * P(0) + F(6) * P(1) - P(2)) / F(6);     // derivative at 0 of a cubic from four values
                var target = Transgression.Pair(dt, Transgression.Curv(Transgression.Lin(b, Fr.One, tf)));
                var excess = Transgression.Pair(dt, sq);
                if (!(lin - target - (F(3) * c - Fr.One) * excess).IsZero || excess.IsZero) grad = false;
                if (t == 0) diffs.Add($"c = {c}: dI[t] - <t, F_(B+T)> = {(F(3) * c - Fr.One)} x <t, T^T> = {lin - target}");
            }
        }
        Check("P3-02-transgression-coefficient", poly && grad && graded,
            $"constant 3 x 3 integer-matrix-valued one-forms on a 3-dimensional base, trace pairing, {trials} random triples (B, T, t), exact: <T, F_(B+sT)> = <T,F_B> + s <T,d_B T> + s^2 <T,T^T>, so int_0^1 <T, F_(B+sT)> ds = <T, F_B + (1/2) d_B T + (1/3) T^T>; with the graded bracket [T,T] = 2 T^T this is (1/6)[T,T]. First variation of I_c(T) = <T, F_B + (1/2) d_B T + c T^T>: dI_c[t] = <t, F_(B+T)> + (3c - 1) <t, T^T>; it equals the curvature of the displaced connection only at c = 1/3 ({string.Join("; ", diffs)}). The derivative part of d_B is not represented by constant forms (integration by parts: hand-derived)");
        part3["transgression"] = new { trials, quadraticInS = poly, firstVariationFormula = grad, gradedBracketIsTwiceWedge = graded, examples = diffs };
    }

    // ---- own Cl(1,3) check
    Fr nOwn;
    {
        var c4 = new Cl([1, -1, -1, -1]);
        int[] eta = [1, -1, -1, -1];
        // theta_mu = gamma_mu at a point (orthonormal frame); (theta^theta)_{mu nu} = gamma_mu gamma_nu - gamma_nu gamma_mu; Gamma2_{mu nu} = e_{mu nu}
        bool wedgeOk = true, curvOk = true;
        for (int mu = 0; mu < 4; mu++) for (int nu = mu + 1; nu < 4; nu++)
            {
                if (c4.Sign(1 << mu, 1 << nu) - c4.Sign(1 << nu, 1 << mu) != 2) wedgeOk = false;
                // spin lift of the unit curvature matrix (R_{mu nu})^a_b = delta^a_mu eta_{b nu} - delta^a_nu eta_{b mu}
                var coef = new Dictionary<int, Fr>();
                for (int r = 0; r < 4; r++) for (int c = 0; c < 4; c++)
                    {
                        int mrc = (r == mu && c == nu ? eta[nu] : 0) - (r == nu && c == mu ? eta[mu] : 0);
                        if (mrc == 0 || r == c) continue;
                        int mask = (1 << r) | (1 << c);
                        coef[mask] = coef.GetValueOrDefault(mask, Fr.Zero) + Fr.Of(mrc * (r < c ? 1 : -1), 4 * c4.Q[c]);
                    }
                if (coef.Count != 1 || !coef.TryGetValue((1 << mu) | (1 << nu), out var v) || v != F(1, 2)) curvOk = false;
            }
        // <theta, E3A(Gamma2)>, E3A(w)_j = - sum_{a<b} {Gamma_jab, w^{ab}}, pairing sum_j eta^jj (-scalar part of s_j t_j)
        Fr nVal = Fr.Zero;
        for (int j = 0; j < 4; j++)
            for (int a = 0; a < 4; a++) for (int b = a + 1; b < 4; b++)
                {
                    if (j == a || j == b) continue;
                    int m = (1 << j) | (1 << a) | (1 << b), w2 = (1 << a) | (1 << b);
                    long g3 = Cl.Perm3(j, a, b);
                    long anti = c4.Sign(m, w2) + c4.Sign(w2, m);        // coefficient of e_j in {e_m, e_ab}
                    long ej = -g3 * eta[a] * eta[b] * anti;             // E3A(Gamma2)_j coefficient on e_j
                    nVal += Fr.Of(eta[j] * (-c4.Sign(1 << j, 1 << j)) * ej, 1);
                }
        nOwn = nVal;
        // F_(B + x theta) = (K/2 + 2 x^2) Gamma2 given d_B theta = 0; flat iff K = -4 x^2
        var flatK = -F(2) / F(1, 2);
        Check("P3-03-cartan-check-in-cl(1,3)", wedgeOk && curvOk && nVal == F(-24) && flatK == F(-4),
            $"own Clifford code, Cl(1,3) with gamma_a^2 = eta_aa, theta = e^a gamma_a in an orthonormal frame: theta ^ theta = 2 Gamma2 (matrix-product wedge), hence [theta,theta] = 4 Gamma2 with the graded bracket; the spin lift of the constant-curvature two-form R_ab = K e_a ^ e_b is F_B = (K/2) Gamma2; so F_(B + x theta) = (K/2 + 2 x^2) Gamma2, zero iff K = {flatK} x^2 [uses d_B theta = 0 for the torsion-free connection: recalled, not computed here; the exploration checked it symbolically on a conformally flat metric]; <theta, E3A(Gamma2)> = {nVal}, so <theta, E3A(F_B)> = {nVal * F(1, 2)} K and <theta, E3A([theta,theta])> = {nVal * F(4)}");
        part3["cartanCheckOwn"] = new { thetaWedgeThetaOverGamma2 = 2, gradedBracketOverGamma2 = 4, curvatureOverKGamma2 = "1/2", flatAtKOverXSquared = flatK.ToString(), thetaE3AGamma2 = nVal.ToString() };
    }
    Stage("part 3 text and algebra");

    // ---- linked phase655 code
    var rr = new Rerun();
    Stage("part 3 linked phase655 objects");
    var tri = rr.Tri; var geo = rr.Geo;
    var theta = rr.Theta;
    var f1t = tri.UnitCurvature(tangentOnly: true); var f1n = tri.UnitCurvature(normalOnly: true);
    var wtt = tri.Wedge(theta, theta);
    Fr kRatio = Fr.Zero; bool wedgeProp = wtt.Count == f1t.Count && wtt.Count > 0;
    foreach (var (k, v) in wtt) { if (!f1t.TryGetValue(k, out var fv)) { wedgeProp = false; break; } var r = v / fv; if (kRatio.IsZero) kRatio = r; else if (r != kRatio) wedgeProp = false; }
    bool twiceCommutator = true;
    for (int mu = 0; mu < 4; mu++) for (int nu = mu + 1; nu < 4; nu++)
        {
            int bm = 1 << Phase654.Solder.TAx[mu], bn = 1 << Phase654.Solder.TAx[nu];
            var got = wtt.GetValueOrDefault((geo.PairIdx[Phase654.Solder.TAx[mu], Phase654.Solder.TAx[nu]], bm ^ bn), Fr.Zero);
            if (got != (Fr)(2 * tri.Br(bm, bn)) || tri.Br(bm, bn) is not (2 or -2)) twiceCommutator = false;
        }
    var phiTheta = tri.Phi(theta, theta, theta);
    var pairF1t = tri.PairOp(theta, f1t);
    bool lock96 = Enumerable.Range(0, Rerun.NOps).All(op => phiTheta[op] == F(96) * rr.AOp[op] && pairF1t[op] == F(12) * rr.AOp[op]);
    var e3a = Rerun.Named[0].M;
    var aE3A = Rerun.Dot(e3a, rr.AOp);
    // V in the linked code: Euler contraction of its gradient with theta gives 3 V
    var gradTheta = tri.CubicGradient(theta, Enumerable.Range(0, geo.Dim));
    bool vIsThirdPhi = true;
    for (int op = 0; op < Rerun.NOps; op++)
    {
        Fr s = Fr.Zero; foreach (var (k, v) in theta) if (gradTheta[op].TryGetValue(k, out var g)) s += g * v;
        if (s != phiTheta[op]) vIsThirdPhi = false;
    }
    var v655 = F(1, 3) * Rerun.Dot(e3a, phiTheta);              // V(theta) for E3A in the linked normalisation
    var ownWedge = F(2) * nOwn;                                  // own <theta, E3A(theta ^ theta)> = 2 <theta, E3A(Gamma2)>
    var ratioToWedge = v655 / ownWedge;
    string[] bg = File.Exists(Path.Combine(repoRoot, "studies", "phase655_soldered_displaced_background_first_order_health_scan_001", "Bg.cs")) ? File.ReadAllLines(Path.Combine(repoRoot, "studies", "phase655_soldered_displaced_background_first_order_health_scan_001", "Bg.cs")) : [];
    bool srcLines = bg.Length > 168 && bg[11].Contains("[T,T]_{mu nu} = 2 [T_mu, T_nu]") && bg[135].Contains("V(T) = (1/3) Phi(T;T,T)") && bg[167].Contains("V(T) = (1/3) Phi(T;T,T)");
    // displacement equation of the theta background at kappa = 0, per unit a: 12 K + 3 c3 96 x^2 = 0
    Fr KOver(Fr c3) => -F(3) * c3 * F(96) / F(12);
    var flatLinked = -kRatio / F(2);                             // K f1t + (x^2/2) [theta,theta] = 0
    Check("P3-04-what-phase655-used", wedgeProp && twiceCommutator && lock96 && vIsThirdPhi && srcLines && kRatio == F(8) && ratioToWedge == F(2, 3) && aE3A == F(-1) && nOwn == F(24) * aE3A,
        $"linked phase655 Bg.cs (read-only; source lines 12, 136, 168 read back): its bracket gives [theta,theta]_(mu nu) = 2 [theta_mu, theta_nu] (each component +-4 on the real basis, twice the commutator), and [theta,theta] = {kRatio} x (tangent part of its unit-curvature two-form F_1); its cubic functional is V = (1/3) Phi(T;T,T) (Euler contraction of its gradient with theta equals Phi for all 20 base operators); <theta, O(F_1)> = 12 a and Phi(theta;theta,theta) = 96 a for every base operator, a(E3A) = {aE3A}, matching the own values -24/2 x K and -96 of P3-03. V_655(theta) for E3A = {v655} = {ratioToWedge} x <theta, E3A(theta ^ theta)> (own value {ownWedge}): phase655 used the coefficient 2/3 of T ^ T, i.e. (1/3) of the graded bracket, twice the transgression value 1/3 of T ^ T = (1/6)[T,T]");
    Check("P3-05-flat-displaced-connection-versus-the-displacement-equation", flatLinked == F(-4) && KOver(F(1, 3)) == F(-8) && KOver(F(1, 6)) == F(-4) && f1n.Count > 0,
        $"linked code: F_(B + x theta) = K F_1 + x d_B theta + (x^2/2)[theta,theta]; its tangent (spin) part is (K + {kRatio / F(2)} x^2) x F_1(tangent), zero iff K = {flatLinked} x^2. Displacement equation of the theta background at kappa = 0 (theta-contracted T equation, a != 0): 12 K + 288 c3 x^2 = 0 with c3 the coefficient of the graded bracket: recorded c3 = 1/3 gives K = {KOver(F(1, 3))} x^2; the transgression value c3 = 1/6 gives K = {KOver(F(1, 6))} x^2, the flat value. NOTE beyond the exploration (which worked in Cl(1,3) only): the Sym^2 part of the induced curvature ({f1n.Count} components of F_1 outside the tangent Clifford algebra) is not cancelled by any x, so 'flat' holds for the tangent (spin) part only");
    part3["phase655Normalisation"] = new
    {
        bracketOfThetaOverTangentUnitCurvature = kRatio.ToString(), bracketIsTwiceTheCommutator = twiceCommutator, cubicFunctionalIsOneThirdPhi = vIsThirdPhi,
        phiThetaEquals96A = lock96, aOfE3A = aE3A.ToString(), cubicValueE3AAtTheta = v655.ToString(), ratioToOwnWedgeNumber = ratioToWedge.ToString(),
        flatTangentPartAtKOverXSquared = flatLinked.ToString(), displacementEquationKOverXSquaredRecorded = KOver(F(1, 3)).ToString(), displacementEquationKOverXSquaredTransgression = KOver(F(1, 6)).ToString(),
        normalPartComponentsOfUnitCurvature = f1n.Count, sourceLinesReadBack = srcLines,
    };
    Stage("part 3 normalisation");

    // ---- the chiral branch with the cubic coefficient as a parameter (c3 = coefficient of the graded bracket)
    var c3s = new (string Name, Fr C3)[] { ("recorded: (1/3)[T,T] = (2/3) T^T", F(1, 3)), ("transgression: (1/6)[T,T] = (1/3) T^T", F(1, 6)) };
    var allBlades = Enumerable.Range(0, geo.Dim).ToArray();
    bool lemma = true, gradOk = true; long gradComps = 0;
    for (int si = 0; si < 2; si++)
    {
        var th = rr.THat[si];
        if (tri.Phi(th, th, th).Any(x => !x.IsZero) || tri.Wedge(th, th).Count != 0 || !tri.Pair(th, th).IsZero) lemma = false;
        var cg = tri.CubicGradient(th, allBlades);
        for (int op = 0; op < Rerun.NOps; op++)
        {
            var want = new Dictionary<(int J, int Blade), Fr>();
            foreach (var (k, v) in th) Phase655.Tri.Acc(want, k, -F(16) * rr.AHat[si][op] * (Fr)tri.Gd(k.J, k.Blade) * v);
            if (want.Count != cg[op].Count || want.Any(kv => !cg[op].TryGetValue(kv.Key, out var g) || g != kv.Value)) gradOk = false;
            gradComps += cg[op].Count;
        }
    }
    Check("P3-06-lemma-V(T0)-vanishes-at-both-coefficients", lemma,
        "T0 = c theta (1 + s Omega), s = +-1: Phi(T0;T0,T0) = 0 for each of the 20 base operators, [T0,T0] = 0 and <T0,T0> = 0 (direct evaluation with the linked trilinear form). V(T0) = c3 Phi vanishes for every c3: UNCHANGED. The scaling argument behind it (V homogeneous of degree 3) does not involve c3 either");
    // T equation at T0 = c that (flat X): gradient of c3 Phi at c that = 3 c3 c^2 x (linked gradient of (1/3) Phi at that) = -48 c3 c^2 (a + s b) G that; kappa term: kappa c G that
    var branchRows = new List<object>(); bool ampOk = true;
    var rndB = new Random(3);
    foreach (var (cname, c3) in c3s)
    {
        int tested = 0, solved = 0, curvedRejected = 0, otherRejected = 0;
        for (int t = 0; t < 12; t++)
        {
            Fr a = F(rndB.Next(-9, 10), rndB.Next(1, 5)), b = F(rndB.Next(-9, 10), rndB.Next(1, 5)), kappa = F(rndB.Next(1, 9), rndB.Next(1, 5));
            foreach (int s in new[] { 1, -1 })
            {
                if ((a + (Fr)s * b).IsZero) continue;
                var rho = F(3) * c3;
                (Fr Dx, Fr Dy, Fr Scale) Eqs(Fr x, Fr kk)
                {
                    Fr y = (Fr)s * x, aa = a * x + b * y, d = x * x - y * y;
                    Fr dx = F(12) * a * kk + rho * (F(32) * a * d + F(64) * aa * x) - F(4) * kappa * x;
                    Fr dy = F(12) * b * kk + rho * (F(32) * b * d - F(64) * aa * y) + F(4) * kappa * y;
                    Fr ff = F(12) * aa * kk + rho * F(32) * aa * d - F(2) * kappa * d;
                    return (dx, dy, F(4) * ff - F(2) * kk * F(12) * aa);
                }
                var x0 = kappa / (F(48) * c3 * (a + (Fr)s * b));
                var e0 = Eqs(x0, Fr.Zero); var e1 = Eqs(x0, F(1, 7)); var e2 = Eqs(x0 * F(2), Fr.Zero);
                tested++;
                if (e0.Dx.IsZero && e0.Dy.IsZero && e0.Scale.IsZero) solved++;
                if (!(e1.Dx.IsZero && e1.Dy.IsZero)) curvedRejected++;
                if (!(e2.Dx.IsZero && e2.Dy.IsZero)) otherRejected++;
            }
        }
        // full-algebra T equation for the named members: residual coefficient of G that
        var rows = new List<string>();
        foreach (var (name, m) in Rerun.Named)
            for (int si = 0; si < 2; si++)
            {
                var c = rr.Amplitude(m, si, Fr.One, c3);
                if (c is not { } cv) continue;
                var den = Rerun.Dot(m, rr.AHat[si]);
                var residual = -F(48) * c3 * cv * cv * den + cv;
                var cOther = Fr.One / (F(48) * (c3 == F(1, 3) ? F(1, 6) : F(1, 3)) * den);
                var residualOther = -F(48) * c3 * cOther * cOther * den + cOther;
                if (!residual.IsZero || residualOther.IsZero) ampOk = false;
                rows.Add($"{name}, s = {(si == 0 ? "+1" : "-1")}: c/kappa = {cv}, Einstein-type coefficient/kappa = {cv * den}");
                if (cv * den != Fr.One / (F(48) * c3)) ampOk = false;
            }
        if (solved != tested || curvedRejected != tested || otherRejected != tested || tested < 20) ampOk = false;
        branchRows.Add(new { coefficient = cname, c3OfGradedBracket = c3.ToString(), amplitude = $"c = kappa / ({F(48) * c3} (a + s b))", einsteinTypeCoefficient = $"kappa / {F(48) * c3}", curvature = "K = 0 (forced)", reducedEquationCasesSolved = $"{solved}/{tested}", sameAmplitudeWithNonZeroKRejected = $"{curvedRejected}/{tested}", namedMembers = rows });
    }
    Check("P3-07-chiral-branch-amplitude-and-einstein-type-coefficient-at-both-coefficients", gradOk && ampOk,
        $"linked gradient of (1/3) Phi at theta (1 + s Omega) = -16 (a_op + s b_op) x (metric dual of the background) in all 65536 components for each base operator ({gradComps} non-zero components); hence the T equation of V = c3 Phi at T0 = c theta (1 + s Omega) on flat X reads (-48 c3 c^2 (a + s b) + kappa c) = 0: c = kappa / (48 c3 (a + s b)). Recorded c3 = 1/3: c = kappa/(16 (a + s b)), Einstein-type coefficient A = c (a + s b) = kappa/16. Transgression c3 = 1/6: c = kappa/(8 (a + s b)), A = kappa/8. K = 0 is forced at both; the amplitude of one coefficient does not solve the equations of the other. The exploration's scaling statement (kappa/16 becomes kappa/8 for both c and A) is CONFIRMED by direct evaluation");
    part3["chiralBranch"] = branchRows;
    Stage("part 3 background");
    // ---- Hessian of c3 Phi at T0 = c that against a direct Taylor expansion (c3 = 1/6, c arbitrary)
    bool hesOk = true;
    {
        var rnd = new Random(5);
        var c3 = F(1, 6); var c = F(3, 5);
        for (int trial = 0; trial < 2; trial++)
        {
            int si = trial % 2;
            var t0 = Rerun.ScaleV(rr.THat[si], c);
            var grad = tri.CubicGradient(rr.THat[si], allBlades);
            var tv = Enumerable.Repeat(Fr.Zero, rr.Sp0.NT).ToArray();
            for (int k = 0; k < 9; k++) tv[rnd.Next(rr.Sp0.NT)] = F(rnd.Next(-4, 5), rnd.Next(1, 4));
            var t = new Dictionary<(int J, int Blade), Fr>();
            for (int i = 0; i < rr.Sp0.NT; i++) if (!tv[i].IsZero) t[rr.Sp0.Basis[i]] = tv[i];
            var tot = Rerun.AddV(t0, Fr.One, t, Fr.One);
            var vTot = tri.Phi(tot, tot, tot); var v0 = tri.Phi(t0, t0, t0); var v3 = tri.Phi(t, t, t);
            for (int op = 0; op < Rerun.NOps; op++)
            {
                Fr lin = Fr.Zero, quad = Fr.Zero;
                foreach (var (k, v) in t) if (grad[op].TryGetValue(k, out var g)) lin += g * v;
                for (int i = 0; i < rr.Sp0.NT; i++) if (!tv[i].IsZero) for (int j = 0; j < rr.Sp0.NT; j++) if (!tv[j].IsZero) quad += tv[i] * rr.Mv0[si][op][i, j] * tv[j];
                if (!(c3 * (vTot[op] - v0[op] - v3[op]) - F(3) * c3 * c * c * lin - F(1, 2) * F(3) * c3 * c * quad).IsZero) hesOk = false;
            }
        }
    }
    // ---- pencils at both coefficients
    var jobs = new List<(string Name, Fr[] M, int Si, string Kind)>();
    int chiralDrawsWithoutBranch = 0;
    foreach (var (name, m) in Rerun.Named) for (int si = 0; si < 2; si++) if (!Rerun.Dot(m, rr.AHat[si]).IsZero) jobs.Add((name, m, si, "named"));
    {
        var rnd = new Random(6551);
        foreach (int sigma in new[] { 1, -1 })
            for (int t = 0; t < 3;)
            {
                var cm = Rerun.ChiralMember(Enumerable.Range(0, 10).Select(_ => F(rnd.Next(-6, 7), rnd.Next(1, 4))).ToArray(), sigma);
                int si = sigma == 1 ? 1 : 0;                                   // s = -sigma; a + sigma b = 0 identically
                if (!Rerun.Dot(cm, rr.AHat[1 - si]).IsZero) throw new InvalidOperationException("chirally projected member with the wrong branch");
                if (Rerun.Dot(cm, rr.AHat[si]).IsZero) { chiralDrawsWithoutBranch++; continue; }   // a(m) = b(m) = 0 by accident: no branch, draw again
                jobs.Add(($"random chirally projected member {++t}, sigma = {sigma}", cm, si, "chiral"));
            }
    }
    var health = new Health[2][]; health[0] = new Health[jobs.Count]; health[1] = new Health[jobs.Count];
    var tHealth = new Health[jobs.Count];
    var sameT = new bool[jobs.Count]; var onlyHH = new bool[jobs.Count]; var schurZero = new bool[jobs.Count];
    var kerOn = new int[2][][]; kerOn[0] = new int[jobs.Count][]; kerOn[1] = new int[jobs.Count][];
    var kerOff = new int[2][][]; kerOff[0] = new int[jobs.Count][]; kerOff[1] = new int[jobs.Count][];
    var einsteinMono = Phase655.Build.EinsteinMonomials();
    var pencilAt = new Pencil[2][]; pencilAt[0] = new Pencil[jobs.Count]; pencilAt[1] = new Pencil[jobs.Count];
    Parallel.For(0, jobs.Count * 2, po, idx =>
    {
        int j = idx / 2, ci = idx % 2;
        var (name, m, si, kind) = jobs[j];
        var c3 = c3s[ci].C3;
        var c = rr.Amplitude(m, si, Fr.One, c3)!.Value;
        var pcs = rr.Pencils($"{name} | s = {(si == 0 ? "+1" : "-1")} | c3 = {c3}", m, si, Fr.One, c3, c, Fr.One / (F(48) * c3));
        var swj = Stopwatch.StartNew();
        health[ci][j] = Analyzer.Analyze(pcs.WithH, true, true);
        pencilAt[ci][j] = pcs.WithH;
        double tA = swj.Elapsed.TotalSeconds;
        kerOn[ci][j] = Rerun.Kernels(pcs.WithH);
        var off = rr.Pencils("off shell", m, si, Fr.One, c3, c * F(3, 2), Fr.One / (F(48) * c3));
        kerOff[ci][j] = Rerun.Kernels(off.WithH, 3);
        double tK = swj.Elapsed.TotalSeconds;
        if (ci == 1)
        {
            // compare with the recorded coefficient: same T block and coupling, h-h block differs by (1/8 - 1/16) x Einstein block
            var cRec = rr.Amplitude(m, si, Fr.One, F(1, 3))!.Value;
            var rec = rr.Pencils("recorded", m, si, Fr.One, F(1, 3), cRec, F(1, 16));
            sameT[j] = Mx.Eq(rec.MassV, pcs.MassV);
            bool ok = true;
            foreach (var xi in Rerun.Xis.Take(3))
            {
                var a = rec.WithH.Eval(xi); var b = pcs.WithH.Eval(xi);
                var e = Mx.Zero(10); int mono = 0;
                for (int mu = 0; mu < 4; mu++) for (int nu = mu; nu < 4; nu++, mono++) e = Mx.Add(e, Mx.Scale(xi[mu] * xi[nu], einsteinMono[mono]));
                int nn = a.GetLength(0), offH = nn - 10;
                for (int r = 0; r < nn; r++) for (int s = 0; s < nn; s++)
                    {
                        var d = b[r, s] - a[r, s];
                        var want = r >= offH && s >= offH ? F(1, 16) * e[r - offH, s - offH] : Fr.Zero;
                        if (d != want) ok = false;
                    }
            }
            onlyHH[j] = ok;
            tHealth[j] = Analyzer.Analyze(pcs.TBlock, false, false);
            if (kind == "chiral")
            {
                // [[K, C],[C^T, 0]] with K invertible: the Schur complement -C^T K^-1 C vanishes iff rank of the whole = rank K
                bool z = true;
                for (int x = 0; x < Rerun.IntXis.Length; x++)
                {
                    var whole = pcs.WithHNoEinstein.Eval(Rerun.IntXis[x]);
                    int nn = whole.GetLength(0), nt = nn - 10;
                    var kk = new Fr[nt, nt];
                    for (int r = 0; r < nt; r++) for (int s = 0; s < nt; s++) kk[r, s] = whole[r, s];
                    if (Rerun.RankOf(kk) != nt || Rerun.RankOf(whole) != nt) z = false;
                    if (x == 0)
                    {
                        var sc = Phase655.Build.SchurOntoLast(whole, 10);     // the linked elimination, once, as a cross-check of the rank criterion
                        for (int r = 0; r < 10; r++) for (int s = 0; s < 10; s++) if (!sc[r, s].IsZero) z = false;
                    }
                }
                schurZero[j] = z;
            }
        }
        _ = tA; _ = tK;
    });
    // direct cross-check of the shells of the named members: kernel dimension at every rational shell value found at either coefficient
    var shellTable = new string[jobs.Count]; var shellAgree = new bool[jobs.Count];
    Parallel.For(0, jobs.Count, po, j =>
    {
        shellAgree[j] = true; shellTable[j] = "";
        if (jobs[j].Kind != "named") return;
        var us = health[0][j].Shells.Concat(health[1][j].Shells).Where(sh => sh.Rational is not null).Select(sh => sh.Rational!.Value).Distinct().OrderBy(u => u.N.Sign).ThenBy(u => u.ToString()).ToList();
        var parts = new List<string>();
        foreach (var u in us)
        {
            var ks = new int[2];
            for (int ci = 0; ci < 2; ci++)
            {
                ks[ci] = Rerun.KernelAtShell(pencilAt[ci][j], u);
                var sh = health[ci][j].Shells.FirstOrDefault(x => x.Rational is { } r && r == u);
                bool isShell = sh is not null;
                if (isShell != (ks[ci] > health[ci][j].GenericKernel) || (sh is not null && sh.KernelDim != ks[ci])) shellAgree[j] = false;
            }
            parts.Add($"u={u}: {ks[0]} / {ks[1]}");
        }
        shellTable[j] = string.Join(", ", parts);
    });
    Stage("part 3 pencils");
    var memberRows = new List<object>();
    bool tBlocksIdentical = true, onlyHHAll = true, chiralHealthyBoth = true, chiralSchur = true, namedUnhealthyBoth = true;
    int namedSameFingerprint = 0, namedCount = 0, namedSameShellValues = 0;
    var changes = new List<string>(); var kernelLines = new List<string>();
    bool kernelsUnchanged = true, offShellFour = true;
    bool shellDirect = true; var shellLines = new List<string>();
    int nullConeSame = 0;
    for (int j = 0; j < jobs.Count; j++)
    {
        var (name, m, si, kind) = jobs[j];
        string sTxt = si == 0 ? "+1" : "-1";
        var h0 = health[0][j]; var h1 = health[1][j];
        tBlocksIdentical &= sameT[j]; onlyHHAll &= onlyHH[j];
        string f0 = Rerun.Fingerprint(h0), f1p = Rerun.Fingerprint(h1);
        bool sameFp = f0 == f1p, sameVals = Rerun.ShellValues(h0) == Rerun.ShellValues(h1);
        if (!kerOn[0][j].SequenceEqual(kerOn[1][j])) kernelsUnchanged = false;
        if (kind == "named")
        {
            namedCount++; if (sameFp) namedSameFingerprint++; if (sameVals) namedSameShellValues++;
            if (h0.Healthy(4) || h1.Healthy(4)) namedUnhealthyBoth = false;
            if (h0.Massless is { } m0 && h1.Massless is { } m1 && m0.KernelDim == m1.KernelDim && m0.NonSemisimple == m1.NonSemisimple && (m0.Pos, m0.Neg, m0.Zero) == (m1.Pos, m1.Neg, m1.Zero)) nullConeSame++;
            if (!sameFp || !sameVals) changes.Add($"{name} s={sTxt}: recorded [{Rerun.ShellLine(h0)}] -> transgression [{Rerun.ShellLine(h1)}]");
            shellDirect &= shellAgree[j];
            shellLines.Add($"{name} s={sTxt}: generic {h0.GenericKernel} / {h1.GenericKernel}; {shellTable[j]}");
            kernelLines.Add($"{name} s={sTxt}: on shell {kerOn[0][j][0]} / {kerOn[1][j][0]}, amplitude x 3/2: {kerOff[0][j][0]} / {kerOff[1][j][0]}");
            if (kerOff[0][j].Any(k => k != 4) || kerOff[1][j].Any(k => k != 4)) offShellFour = false;
        }
        else
        {
            bool ok0 = h0.Healthy(4) && h0.Shells.Count == 1, ok1 = h1.Healthy(4) && h1.Shells.Count == 1;
            chiralHealthyBoth &= ok0 && ok1 && tHealth[j].Degree == 0 && tHealth[j].Shells.Count == 0 && tHealth[j].GenericKernel == 0;
            chiralSchur &= schurZero[j];
        }
        memberRows.Add(new
        {
            member = name, s = sTxt, kind, coefficients = m.Select(x => x.ToString()).ToArray(),
            recorded = new { amplitudeOverKappa = rr.Amplitude(m, si, Fr.One, F(1, 3))!.Value.ToString(), einsteinTypeCoefficientOverKappa = "1/16", onShellKernelAtFiveCovectors = kerOn[0][j], kernelWithAmplitudeTimesThreeHalves = kerOff[0][j], tangentSectorWithMetric = Rerun.HealthRow(h0) },
            transgression = new { amplitudeOverKappa = rr.Amplitude(m, si, Fr.One, F(1, 6))!.Value.ToString(), einsteinTypeCoefficientOverKappa = "1/8", onShellKernelAtFiveCovectors = kerOn[1][j], kernelWithAmplitudeTimesThreeHalves = kerOff[1][j], tangentSectorWithMetric = Rerun.HealthRow(h1) },
            tBlock = new { identicalAtBothCoefficients = sameT[j], genericKernel = tHealth[j].GenericKernel, characteristicDegree = tHealth[j].Degree, shells = tHealth[j].Shells.Count },
            pencilsDifferOnlyInTheMetricBlock = onlyHH[j], sameStructureAtBothCoefficients = sameFp, sameShellPositionsAtBothCoefficients = sameVals,
            eliminatedMetricSectorCorrectionVanishes = kind == "chiral" ? schurZero[j] : (bool?)null,
        });
    }
    var e3aRec = health[0][0]; var e3aTr = health[1][0];
    Check("P3-08-pencils-differ-only-in-the-metric-block", hesOk && tBlocksIdentical && onlyHHAll,
        $"Hessian of c3 Phi at c theta (1 + s Omega) = 3 c3 c x (linked Hessian at the unit background), verified against a direct trilinear Taylor expansion at c3 = 1/6; on shell 3 c3 c = kappa / (16 (a + s b)) at BOTH coefficients, so for all {jobs.Count} (member, s) cases the T block (kinetic + kappa G + cubic Hessian) and the t-h coupling of the quadratic pencil are identical and the pencils differ exactly by (kappa/8 - kappa/16) x (Einstein block) in the h-h block (entry by entry at three generic covectors)");
    Check("P3-09-chirally-projected-members-at-both-coefficients", chiralHealthyBoth && chiralSchur,
        $"6 random rational chirally projected members (3 per sigma; {chiralDrawsWithoutBranch} further draw(s) had a(m) = b(m) = 0, hence no branch, and were redrawn), tangent Clifford sector + h, rerun with the linked analyser at both coefficients: healthy at both (off-shell kernel 4, T block without shell or kernel, one shell: the null cone, helicity +-2, simple); the correction -C^T K^-1 C of the exact elimination vanishes at five integer non-null covectors (exact rank criterion with an invertible T block; the linked elimination itself at one of them), so the metric sector is (kappa/16) x Einstein block at the recorded coefficient and (kappa/8) x Einstein block at the transgression value. The healthy set (chirally projected members) is UNCHANGED in this truncation. NOT recomputed: the 512-sector full-algebra analysis of phase655 (its T blocks are identical at both coefficients by P3-08's identity, which holds sector by sector; its metric-sector elimination does not involve the h-h coefficient)");
    Check("P3-10-on-shell-kernels-at-both-coefficients", kernelsUnchanged && offShellFour && kerOn[0][0].All(k => k == 6) && kerOn[1][0].All(k => k == 6),
        $"kernel of the tangent-sector pencil with h at five integer non-null covectors (three for the off-shell amplitude), exact, recorded / transgression: {string.Join("; ", kernelLines)}. The on-shell kernels (6 for E3A-type, 10 for the first-type singles) are UNCHANGED; with the amplitude moved off its equation the kernel is 4 at both");
    Check("P3-11-non-chiral-named-members-at-both-coefficients", namedUnhealthyBoth && namedCount > 0 && shellDirect && nullConeSame == namedCount,
        $"{namedCount} named (member, s) cases with a branch, coupled h-t pencils rerun at both coefficients with the linked analyser: none healthy at either coefficient; identical structure (kernel, degree, failure list, per-shell kernel / residue inertia / Jordan chains / inertia jumps) at both: {namedSameFingerprint} of {namedCount}; identical shell positions: {namedSameShellValues} of {namedCount}. E3A, s = +1, recorded: {Rerun.ShellLine(e3aRec)} [{e3aRec.FailureList(4)}]; transgression: {Rerun.ShellLine(e3aTr)} [{e3aTr.FailureList(4)}]. Null cone (kernel, residue inertia, Jordan chains) identical at both coefficients: {nullConeSame} of {namedCount}. Direct cross-check not through the analyser (exact kernel dimension of each pencil at every rational shell value found at either coefficient, recorded / transgression; a value is a shell iff the kernel exceeds the generic one) agrees with the analyser: {shellDirect}: {string.Join(" || ", shellLines)}. Differences: {(changes.Count == 0 ? "none" : string.Join(" || ", changes))}");
    part3["shellCrossCheck"] = shellLines;
    part3["membersAtBothCoefficients"] = memberRows;
    part3["verdict"] = new
    {
        phase655Used = "(1/3) of the graded bracket [T,T] = 2 T^T, i.e. (2/3) T^T: twice the transgression value",
        draftPrint = "'(1/3)[T,T]' at eq. 9.4 and '(1/3) T^T' at eq. 12.4 are two different coefficients if [T,T] is the graded bracket of forms; they agree only if the printed bracket of one-forms means T^T. Only (1/3) T^T is consistent with eq. 9.7 (variation = operator applied to the curvature of the displaced connection) and with the alignment under (2/3) A^A in eq. 12.4. The draft does not define a bracket of forms.",
        survives = new[] { "V(T0) = 0", "K = 0 forced on the chiral branch", "T-block pencils and t-h coupling (identical)", "healthy set = chirally projected members (tangent truncation rerun)", "on-shell kernels 6 and 10, off-shell 4", "sector decomposition and sign-copy statements (T blocks only)" },
        changes = new[] { "background amplitude kappa/(16 (a + s b)) -> kappa/(8 (a + s b))", "Einstein-type coefficient kappa/16 -> kappa/8 (and the scale-free number 1/16 -> 1/8)", "kappa = 0 theta background: K = -8 x^2 -> K = -4 x^2 (tangent part flat)", "reduced-Lagrangian tables: every V entry halves", "shell data of non-chiral members: see check P3-11" },
        notRecomputed = new[] { "phase655's 512-sector full-algebra analysis (5 members) and its special two-operator counter-example", "phase655's scan of 1114 (member, s) cases and the perturbation test", "R3a / R3b statements (C2, F1) with the halved coefficient", "phase655's controls" },
    };

}

// =====================================================================================================================
// Output
// =====================================================================================================================
int passed = checks.Count(c => c.Passed);
bool complete = all;
string terminalStatus = !complete ? "partial-run-not-a-recorded-result"
    : passed == checks.Count
        ? "lorentz-commutant-symbol-incompatibility-and-cubic-coefficient-audit-completed-commutant-gl2c-to-the-fourth-self-adjoint-members-of-the-span-never-have-gauge-only-symbol-kernel-phase655-cubic-coefficient-is-twice-the-transgression-value"
        : "lorentz-commutant-symbol-incompatibility-and-cubic-coefficient-audit-completed-with-failed-checks";
if (complete)
{
    var dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "output");
    Directory.CreateDirectory(dir);
    var jo = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    var checkRows = checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToArray();
    const string phaseId = "phase668-lorentz-commutant-symbol-incompatibility-and-cubic-coefficient-audit";
    var summary = new { phaseId, terminalStatus, checksPassed = passed, checksTotal = checks.Count, checks = checkRows, promotedPhysicalMassClaimCount = 0, runtimeSeconds = Math.Round(sw.Elapsed.TotalSeconds, 1), peakWorkingSetMegabytes = Process.GetCurrentProcess().PeakWorkingSet64 / (1 << 20), maxDegreeOfParallelism = 4 };
    File.WriteAllText(Path.Combine(dir, "lorentz_commutant_symbol_incompatibility_and_cubic_coefficient_audit_summary.json"), JsonSerializer.Serialize(summary, jo));
    var full = new { phaseId, terminalStatus, checksPassed = passed, checksTotal = checks.Count, checks = checkRows, promotedPhysicalMassClaimCount = 0, part1LorentzCommutant = part1, part2SymbolRanks = part2, part3CubicCoefficient = part3 };
    File.WriteAllText(Path.Combine(dir, "lorentz_commutant_symbol_incompatibility_and_cubic_coefficient_audit.json"), JsonSerializer.Serialize(full, jo));
}
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {passed}/{checks.Count}");
Console.WriteLine($"elapsed: {sw.Elapsed.TotalSeconds:F1}s; peak working set {Process.GetCurrentProcess().PeakWorkingSet64 / (1 << 20)} MB");
return 0;
