using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using Phase632;

// Phase632: full two-form-domain audit of the eq-9.3-shaped Shiab family.
// Exact integer / rational arithmetic only. See STUDY.md for the family, the block-decomposition proof and the verdict meanings.

var clock = Stopwatch.StartNew();
var checks = new List<object>();
int checksPassed = 0, checksTotal = 0;
void Check(string id, bool passed, string detail)
{
    checksTotal++; if (passed) checksPassed++;
    checks.Add(new { checkId = id, passed, detail });
    if (!passed) Console.WriteLine($"CHECK FAILED: {id}: {detail}");
}

string studyDir = FindStudyDir();
string outDir = Path.Combine(studyDir, "output");
Directory.CreateDirectory(outDir);

var items = Audit.Items();
var keys = items.Select(m => string.Join(",", m.Lambda)).Distinct().ToList();
var lambdas = keys.Select(k => k.Split(',').Select(long.Parse).ToArray()).ToArray();
int Index(SweepItem m) => keys.IndexOf(string.Join(",", m.Lambda));

// ------------------------------------------------------------------ small-signature analogue (3,3): exhaustive brute force
var geo6 = new Geo(3, 3);
var ops6 = new Ops(geo6);
var literal6 = new Literal(geo6);
var dense6 = literal6.DenseOps(out bool denseReal6);
{
    bool tablesMatch = true; long compared = 0;
    for (int pair = 0; pair < geo6.NPairs; pair++)
        for (int blade = 0; blade < geo6.Dim; blade++)
            for (int op = 0; op < Ops.NOps; op++)
            {
                var column = new long[geo6.N * geo6.Dim];
                for (int j = 0; j < geo6.N; j++)
                {
                    int v = ops6.Comp2(op, pair, blade, j, out int ob);
                    if (v != 0) column[j * geo6.Dim + ob] += v;
                }
                for (int r = 0; r < column.Length; r++) { tablesMatch &= column[r] == dense6[op][r, pair * geo6.Dim + blade]; compared++; }
            }
    Check("small-analogue-tables-equal-literal-chain", tablesMatch && denseReal6 && ops6.RealFormPreserved,
        $"Cl(3,3): all 20 base operators on all {geo6.NPairs * geo6.Dim} basis inputs; {compared} matrix entries compared between coefficient tables and the independent literal star/bracket chain; real form preserved={denseReal6 && ops6.RealFormPreserved}");
}
var (sweeps6, kernel6) = Pipeline.SweepBlocks(ops6, lambdas, true);
var symbol6 = Pipeline.SymbolSelectors(ops6);
{
    bool ranksMatch = true; int members = 0;
    for (int p = 0; p < lambdas.Length; p++)
    {
        var (total, sector, outGrade) = BruteForce.Ranks(geo6, dense6, lambdas[p]);
        ranksMatch &= total == sweeps6[p].Total && sector.SequenceEqual(sweeps6[p].Sector) && outGrade.SequenceEqual(sweeps6[p].OutGrade);
        members++;
    }
    Check("small-analogue-dense-ranks-equal-block-ranks", ranksMatch && kernel6.BlocksNotClosed == 0,
        $"Cl(3,3): dense 384x960 exact ranks (total, per ad-degree sector, per output degree) equal the block-sum ranks for all {members} distinct family members; blocks not closed={kernel6.BlocksNotClosed}");
    var bk = BruteForce.KernelSelectors(geo6, dense6);
    var bs = BruteForce.SymbolSelectors(geo6, dense6);
    var denseZero = new RowSpace(Ops.NOps);
    {
        var row = new long[Ops.NOps];
        for (int r = 0; r < geo6.N * geo6.Dim; r++)
            for (int c = 0; c < geo6.NPairs * geo6.Dim; c++) { for (int op = 0; op < Ops.NOps; op++) row[op] = dense6[op][r, c]; denseZero.Add(row); }
    }
    bool same = Audit.SameSpace(bk.Contraction.Basis(), kernel6.KillsKerContraction.Basis()) && Audit.SameSpace(bk.Wedge.Basis(), kernel6.KillsKerWedge.Basis())
        && Audit.SameSpace(bk.Joint.Basis(), kernel6.KillsJoint.Basis()) && Audit.SameSpace(bs.GaugePerp.Basis(), symbol6.GaugePerp.Basis())
        && Audit.SameSpace(bs.HelmholtzAnti.Basis(), symbol6.HelmholtzAnti.Basis()) && Audit.SameSpace(bs.HelmholtzSym.Basis(), symbol6.HelmholtzSym.Basis())
        && Audit.SameSpace(denseZero.Basis(), kernel6.OperatorZero.Basis());
    bool dims = bk.KerC.SequenceEqual(kernel6.KerContraction) && bk.KerW.SequenceEqual(kernel6.KerWedge) && bk.KerJ.SequenceEqual(kernel6.KerJoint);
    Check("small-analogue-dense-selectors-equal-block-selectors", same && dims,
        "Cl(3,3): constraint row spaces of all seven selectors (operator identities, kills-ker-contraction, kills-ker-wedge, kills-joint, gauge-perpendicular symbol, Helmholtz anti/sym symbol) and all kernel dimensions agree between the dense brute force and the block/component pipeline");
}

// ------------------------------------------------------------------ signature (7,7): the full domain
var geo = new Geo(7, 7);
var ops = new Ops(geo);
Check("real-form-preserved", ops.RealFormPreserved,
    $"all {ops.TableEntries} table coefficients of the 20 base operators are real in the u(64,64) basis f_J (grades 1,2 mod 4 real, 0,3 mod 4 times i); complex rank of the complexification therefore equals the real rank on Lambda^2 (x) u(64,64)");
var (signOk, signCases) = Controls.SignParity(geo);
Check("sign-conventions-equal-phase592-algebra", signOk, $"{signCases} Hodge/Clifford sign cases against the frozen Phase592 ExactAlgebra (including independent word-insertion products)");
var (litOk, litInputs, litTerms) = Controls.TablesVersusUpstreamLiteral(ops, 211);
Check("tables-equal-phase592-literal-chain-on-sample", litOk, $"{litInputs} deterministic basis inputs (every 211th of 1490944) x 20 base operators, {litTerms} nonzero terms, compared with the literal Phase592 Star/BracketWedge chain. Evidence class: sample (the Cl(3,3) comparison is exhaustive)");

var riemann = Controls.Riemann(ops);
Check("phase591-outer-commutator-gives-minus-ricci", riemann.OuterCommutatorIsMinusRicci && riemann.BasisRows == 3185, $"first[G,C] = -sum Ric gamma on all {riemann.BasisRows} algebraic Riemann basis tensors");
Check("phase591-first-anticommutator-vanishes-by-bianchi", riemann.FirstAnticommutatorVanishes, "first[G,A] = 0 on all 3185 basis tensors");
Check("phase591-inner-commutator-vanishes-by-pair-symmetry", riemann.InnerCommutatorVanishes, "inner[Gamma2,C] = 0 on all 3185 basis tensors");
Check("phase591-inner-anticommutator-is-half-scalar", riemann.InnerAnticommutatorIsHalfScalar, "inner[Gamma2,A] = (i/2) Scal * identity on all 3185 basis tensors");
Check("phase592-all-twenty-slot-formulas", riemann.AllTwentyOperatorFormulas, $"{riemann.OperatorComparisons} operator/basis comparisons with the Phase591/592 formulas (-J, -Omega J, +-(R/2)G, +-(R/2)Omega G, 0)");
Check("phase591-off-riemann-decoys-nonzero", riemann.PairAsymmetricDecoyInnerCommutatorNonzero && riemann.BianchiDecoyFirstAnticommutatorNonzero && riemann.BianchiDecoyInnerGradeFourNonzero,
    "pair-asymmetric input gives nonzero grade-two inner commutator; Bianchi-violating input gives nonzero grade-three first anticommutator and grade-four inner anticommutator");
var riemannBasis = riemann.Rows.Basis();
var einsteinTied = Analysis.Analyze(riemannBasis, 0, 0, 1, true, Controls.EinsteinMap);
{
    bool minors = einsteinTied.MaximalMinors.Count == 1 && einsteinTied.MaximalMinors[0] == "d^2-1";
    var kPlus = einsteinTied.KernelAt(5, 1); var kMinus = einsteinTied.KernelAt(5, -1); var kOther = einsteinTied.KernelAt(5, 2);
    bool kernels = kPlus.Count == 1 && kPlus[0][0] == -kPlus[0][1] && kMinus.Count == 1 && kMinus[0][0] == kMinus[0][1] && kOther.Count == 0;
    Check("phase592-parameter-constraint-reproduced", minors && kernels,
        $"tied CCA, matching -P(J - R G/2) on the whole algebraic Riemann space: rows [{string.Join(" ; ", einsteinTied.Rows.Select(einsteinTied.RowText))}], solvability minor {string.Join(",", einsteinTied.MaximalMinors)}; kernel at d=+1 is b=-a, at d=-1 is b=+a, none at d=2; c free");
}

var sweepClock = Stopwatch.StartNew();
var (sweeps, kernel) = Pipeline.SweepBlocks(ops, lambdas, true);
double sweepSeconds = sweepClock.Elapsed.TotalSeconds;
Check("block-decomposition-closed", kernel.BlocksNotClosed == 0,
    $"every one of the 20 base operators maps each of the 8192 multi-parity block pairs {{K, K^c}} (182 inputs, 28 outputs) into itself; verified on all 1490944 basis inputs, so total rank = sum of block ranks is exact on the full domain");
{
    bool uniform = sweeps.All(s => Enumerable.Range(0, 8).All(w => s.WcMin[w] == s.WcMax[w]));
    Check("block-rank-uniform-in-weight-class", uniform, "for every family member the block rank depends only on min(|K|,14-|K|) (computed on all 8192 block pairs, not assumed)");
}
var symbolClock = Stopwatch.StartNew();
var symbol = Pipeline.SymbolSelectors(ops);
double symbolSeconds = symbolClock.Elapsed.TotalSeconds;

// Cartan (Weyl-analogue) components
var cartanExpected = Enumerable.Range(0, 15).Select(k => (long)Pipeline.CartanDimension(14, k)).ToArray();
var cartanClosed = Enumerable.Range(0, 15).Select(k => k is 0 or 14 ? 0 : 91 * Geo.Binom(14, k) - 14 * Geo.Binom(14, k + 1) - 14 * Geo.Binom(14, k - 1) + Geo.Binom(14, k)).ToArray();
Check("cartan-component-dimension-equals-weyl-formula", kernel.KerJoint.SequenceEqual(cartanExpected) && kernel.KerJoint.SequenceEqual(cartanClosed)
    && kernel6.KerJoint.SequenceEqual(Enumerable.Range(0, 7).Select(k => (long)Pipeline.CartanDimension(6, k))),
    $"dim(ker contraction ∩ ker wedge) per ad-degree = [{string.Join(",", kernel.KerJoint)}] equals the so(14) Weyl dimension of [2,2,1^(k-2)] (doubled at k=7) and the closed count 91C(14,k)-14C(14,k+1)-14C(14,k-1)+C(14,k) for 1<=k<=13 (the count does not apply at k=0,14 where the sector is a single form-type component); total {kernel.KerJoint.Sum()} of 1490944");

var zero = kernel.OperatorZero.Basis();
var selKerC = kernel.KillsKerContraction.Basis();
var selKerW = kernel.KillsKerWedge.Basis();
var selJoint = kernel.KillsJoint.Basis();
var selGauge = symbol.GaugePerp.Basis();
var selHelmAnti = symbol.HelmholtzAnti.Basis();
var selHelmSym = symbol.HelmholtzSym.Basis();
var selGaugeSector2 = symbol.GaugePerpBySector[2].Basis();
Check("selector-row-spaces-inside-operator-row-space", new[] { selKerC, selKerW, selJoint, selGauge, selHelmAnti, selHelmSym }.All(b => Audit.Contains(zero, b)),
    "internal consistency: every selector's constraint rows lie in the row space of the operator-identity selector (a vanishing operator satisfies every linear selector)");
Check("weyl-analogue-annihilation-automatic", selJoint.Count == 0,
    "prospective prediction (Schur): all 20 base operators annihilate ker(contraction) ∩ ker(wedge) in every ad-degree; constraint rank " + selJoint.Count);

// cubic Helmholtz necessary rows on a declared sample
int[] cubicAxes = [0, 1, 2, 7, 8];
var cubicBlades = new List<int>();
for (int sub = 0; sub < 32; sub++)
{
    int m = 0; int[] ax = [0, 1, 2, 7, 8];
    for (int b = 0; b < 5; b++) if ((sub & (1 << b)) != 0) m |= 1 << ax[b];
    cubicBlades.Add(m); cubicBlades.Add(geo.Full ^ m);
}
var (cubicRows, _, cubicTriples) = Pipeline.CubicHelmholtzSample(ops, cubicAxes, cubicBlades.ToArray());
var cubicBasis = cubicRows.Basis();
// positive control of the cubic machinery: on coefficients commuting with gamma_012 the degree-three anticommutator
// contraction reduces to an ad-invariant trace form, so its cubic rows must vanish there while its values do not.
var commuting = new List<int>();
for (int sub = 0; sub < 16; sub++)
{
    if ((Geo.Deg(sub) & 1) != 0) continue;
    int m = sub << 7;                       // even-grade blades on axes 7..10
    commuting.Add(m); commuting.Add(m | 0b111);
}
var (controlRows, controlRaw, controlTriples) = Pipeline.CubicHelmholtzSample(ops, [0, 1, 2], commuting.ToArray());
var controlBasis = controlRows.Basis(); var controlRawBasis = controlRaw.Basis();
var helmFull = Lin.Rref(selHelmAnti.Concat(cubicBasis), Ops.NOps);

// prospective parameter-invariance prediction: tied members with a^2 != b^2 have total rank independent of (a,b)
{
    bool ok = true; int pairsCompared = 0;
    foreach (var grp in items.Where(m => m.Kind == "reading" && m.TiedParameters && m.A * m.A != m.B * m.B).GroupBy(m => (m.Brackets, m.C, m.D)))
    {
        var totals = grp.Select(m => sweeps[Index(m)].Total).Distinct().ToList();
        if (grp.Count() > 1) { pairsCompared += grp.Count(); ok &= totals.Count == 1; }
    }
    Check("total-rank-independent-of-invertible-phi1", ok,
        $"prospective prediction (chirality-block rescaling argument, STUDY.md): at fixed brackets and (c,d), tied members with a^2 != b^2 share one total rank; {pairsCompared} members compared");
}
// Schur consistency of sector ranks
{
    bool ok = true; int cases = 0;
    foreach (var s in sweeps)
        for (int k = 0; k <= 14; k++) { ok &= Audit.HookOptions(14, k, s.Sector[k] - s.FormRank[k]).Count > 0; cases++; }
    Check("sector-ranks-consistent-with-isotypic-decomposition", ok,
        $"for all {sweeps.Length} members and 15 sectors, rank(sector) - rank(form-type components) is a sum of hook-component dimensions (full or, for self-dual types, half); {cases} cases");
}

// ---- the gauge-perpendicular solution space and its identification with degree-three contractions
var e3 = Audit.Phi3Solutions();
var gaugeNull = Analysis.NullspaceBig(selGauge, Ops.NOps);
int gaugeDim = zero.Count - selGauge.Count, helmAntiDim = zero.Count - selHelmAnti.Count, helmSymDim = zero.Count - selHelmSym.Count;
bool e3InSolution = e3.All(v => selGauge.All(r => Audit.Dot(r, v.Lambda).IsZero));
int e3RankModIdentities = Lin.Rref(e3.Select(v => zero.Select(r => Audit.Dot(r, v.Lambda)).ToArray()), zero.Count).Count;
var phi3Matches = new List<object>();
bool phi3AllMatched = true; long phi3Compared = 0;
foreach (var v in e3)
{
    string matched = "none";
    for (int x = 0; x < 2 && matched == "none"; x++)
        for (int i = 0; i < 2 && matched == "none"; i++)
            foreach (var (num, den) in new[] { (1L, 1L), (-1L, 1L), (1L, 2L), (-1L, 2L), (2L, 1L), (-2L, 1L) })
                if (Pipeline.MatchesPhi3(ops, v.Lambda, x, i, num, den, out long cmp)) { matched = $"{num}/{den} * D[{(x == 0 ? "C" : "A")},{(i == 0 ? "i*gamma3" : "i*Omega*gamma3")}]"; phi3Compared += cmp; break; }
    phi3AllMatched &= matched != "none";
    phi3Matches.Add(new { operatorId = v.Id, lambda = Audit.LambdaText(v.Lambda), equalsDegreeThreeContraction = matched });
}

{
    long[] e3a = e3[0].Lambda, firstOnly = Audit.ReadingLambda(0, 0, 0, 1, 0, 1, 0, 0, 0);
    bool vanishes = controlBasis.All(r => Audit.Dot(r, e3a).IsZero), nonVacuous = controlRawBasis.Any(r => !Audit.Dot(r, e3a).IsZero);
    bool failsGenerally = cubicBasis.Any(r => !Audit.Dot(r, e3a).IsZero);
    Check("cubic-helmholtz-positive-control", vanishes && nonVacuous && failsGenerally && controlBasis.Count > 0,
        $"on {controlTriples} triples with coefficients commuting with gamma_012 (ad-invariant trace form), E3A has nonzero cubic values and satisfies every cubic symmetry row (control constraint rank {controlBasis.Count}); on the general sample it fails");
    bool gaugeKnown = selGauge.All(r => Audit.Dot(r, e3a).IsZero) && selHelmAnti.All(r => Audit.Dot(r, e3a).IsZero) && selHelmSym.All(r => Audit.Dot(r, e3[1].Lambda).IsZero)
        && selGauge.Any(r => !Audit.Dot(r, firstOnly).IsZero) && phi3AllMatched;
    Check("degree-three-contraction-known-answers", gaugeKnown,
        "bracket(i gamma_jab, F^ab) is gauge-perpendicular by antisymmetry in (j,a); its anticommutator form has a form-antisymmetric, trace-symmetric lowered tensor (principal Helmholtz anti), its commutator form the opposite symmetry; the machinery reproduces all three, and rejects the canonical first term alone");
}

// ---- per-reading solution analysis of each selector
var selectorList = new (string Id, string Meaning, List<BigInteger[]> Basis, Func<int, int, int, List<(int, int, int)>> Map)[]
{
    ("operatorZero", "S = 0 on the full domain (gives the linear identities among the 20 base operators)", zero, Analysis.PlainMap),
    ("killsKerContraction", "S annihilates every ad-valued two-form all of whose metric contractions vanish (S factors through the Ricci-like contraction)", selKerC, Analysis.PlainMap),
    ("killsKerWedge", "S annihilates the kernel of the dual (wedge-type) contraction", selKerW, Analysis.PlainMap),
    ("killsCartan", "S annihilates ker(contraction) ∩ ker(wedge), the Cartan (Weyl-analogue) components", selJoint, Analysis.PlainMap),
    ("gaugePerpSymbol", "i_xi S(xi ^ alpha) = 0 for all covectors xi and all alpha (principal symbol of d_A^* S(F_A) = 0 following from the Bianchi identity)", selGauge, Analysis.PlainMap),
    ("gaugePerpSymbolAdDegree2", "the same identity restricted to inputs alpha of ad-degree 2", selGaugeSector2, Analysis.PlainMap),
    ("helmholtzPrincipalAnti", "principal Helmholtz condition (Phase596 convention): g(beta,S(xi^alpha)) = -g(alpha,S(xi^beta))", selHelmAnti, Analysis.PlainMap),
    ("helmholtzPrincipalSym", "opposite-sign variant recorded for completeness: g(beta,S(xi^alpha)) = +g(alpha,S(xi^beta))", selHelmSym, Analysis.PlainMap),
    ("helmholtzPrincipalAntiPlusCubicSample", "principal antisymmetry plus the sampled necessary zeroth-order (cubic) Helmholtz rows", helmFull, Analysis.PlainMap),
    ("einsteinMatchOnRiemann", "S = -P(J - R G/2), P = a + b Omega, on the 3185-dimensional algebraic Riemann space (Phase592 target); a reading counts only when it has a solution with (a,b) != 0", riemannBasis, Controls.EinsteinMap),
};
var selectorJson = new List<object>(); var selectorSummary = new List<object>();
var nontrivial = new Dictionary<string, List<string>>();
foreach (var (id, meaning, basis, map) in selectorList)
{
    var readings = new List<object>();
    nontrivial[id] = new();
    foreach (bool tied in new[] { true, false })
        for (int x1 = 0; x1 < 2; x1++) for (int x2 = 0; x2 < 2; x2++) for (int x3 = 0; x3 < 2; x3++)
        {
            var r = Analysis.Analyze(basis, x1, x2, x3, tied, map);
            var (locus, examples, anyNonzero) = Audit.Solutions(r, x1, x2, x3, zero, id == "einsteinMatchOnRiemann");
            if (anyNonzero) nontrivial[id].Add($"{r.Brackets}/{(tied ? "tied" : "untied")}");
            readings.Add(new
            {
                brackets = r.Brackets, parameters = tied ? "tied (a'=a, b'=b)" : "untied (a',b' free)", unknowns = r.Unknowns,
                constraintRows = r.Rows.Select(r.RowText).ToArray(), genericRank = r.GenericRank,
                solvabilityMinors = r.MaximalMinors, solutionLocus = locus, nonzeroOperatorSolutionExists = anyNonzero, examples,
            });
        }
    bool wide = basis.Count > 0 && basis[0].Length > Ops.NOps;
    selectorJson.Add(new
    {
        selectorId = id, meaning, constraintRank = basis.Count,
        operatorSpaceSolutionDimension = wide ? (int?)null : zero.Count - basis.Count,
        constraintRows = basis.Select(r => Audit.RowText(r)).ToArray(),
        readingsWithNonzeroSolution = nontrivial[id], readings,
    });
    selectorSummary.Add(new
    {
        selectorId = id, meaning, constraintRank = basis.Count,
        operatorSpaceSolutionDimension = wide ? (int?)null : zero.Count - basis.Count,
        readingsWithNonzeroSolution = nontrivial[id],
    });
}

// ---- sweep tables
var sweepJson = new List<object>(); var sweepSummary = new List<object>();
foreach (var m in items)
{
    var s = sweeps[Index(m)];
    var sectorRows = Enumerable.Range(0, 15).Select(k => (object)new
    {
        adDegree = k, domainDimension = 91 * Geo.Binom(14, k), rank = s.Sector[k], kernelDimension = 91 * Geo.Binom(14, k) - s.Sector[k],
        cartanDimensionAlwaysKilled = cartanExpected[k],
        formComponentRanks = new { lambdaKPlus2 = $"{s.Comp[k, 0]}/{Geo.Binom(14, k + 2)}", lambdaK = $"{s.Comp[k, 1]}/{Geo.Binom(14, k)}", lambdaKMinus2 = $"{s.Comp[k, 2]}/{Geo.Binom(14, k - 2)}", joint = s.FormRank[k] },
        hookRank = s.Sector[k] - s.FormRank[k], hookDimensions = new { hookKPlus1 = Pipeline.HookDimension(14, k + 1), hookKMinus1 = Pipeline.HookDimension(14, k - 1) },
        hookOptions = Audit.HookOptions(14, k, s.Sector[k] - s.FormRank[k]),
        rankByWeightClass = Enumerable.Range(0, 8).Select(w => s.SectorWeight[k, w]).ToArray(),
    }).ToArray();
    var head = new
    {
        memberId = m.Id, kind = m.Kind, brackets = m.Brackets, parameters = m.Kind == "reading" ? new { a = m.A, b = m.B, aOuter = m.A2, bOuter = m.B2, c = m.C, d = m.D } : null,
        note = m.Note, lambda = Audit.LambdaText(m.Lambda),
        totalRank = s.Total, totalKernelDimension = 1490944 - s.Total, codomainDimension = 229376, surjective = s.Total == 229376,
        sectorRanks = s.Sector, outputDegreeProjectionRanks = s.OutGrade, blockRankByWeightClass = s.WcMin,
    };
    sweepSummary.Add(head);
    sweepJson.Add(new { head.memberId, head.kind, head.brackets, head.parameters, head.note, head.lambda, head.totalRank, head.totalKernelDimension, head.codomainDimension, head.surjective, head.outputDegreeProjectionRanks, head.blockRankByWeightClass, sectors = sectorRows });
}

// ---- findings and verdict
SweepItem Find(string id) => items.First(m => m.Id == id);
long RankOf(string id) => sweeps[Index(Find(id))].Total;
bool twoTermGaugePerp = nontrivial["gaugePerpSymbol"].Count > 0;
bool chiralDrop = RankOf("CCA:match-1m1-21") < RankOf("CCA:canonical-c1");
var findings = new
{
    operatorSpan = new
    {
        independentBaseOperators = zero.Count, linearIdentities = Ops.NOps - zero.Count,
        identities = Analysis.NullspaceBig(zero, Ops.NOps).Select(v => Audit.RowText(v) ).ToArray(),
    },
    weylAnalogue = new
    {
        statement = "Every Spin(7,7)-equivariant map Lambda^2 (x) ad -> Lambda^1 (x) ad annihilates the Cartan components [2,2,1^(k-2)] (Schur; no such type occurs in the codomain). Verified for all 20 base operators on the full domain.",
        cartanDimensionByAdDegree = kernel.KerJoint, cartanDimensionTotal = kernel.KerJoint.Sum(), domainDimension = 1490944,
        fractionOfDomain = $"{kernel.KerJoint.Sum()}/1490944",
        kerContractionByAdDegree = kernel.KerContraction, kerWedgeByAdDegree = kernel.KerWedge,
        selects = false,
    },
    gaugePerpendicularity = new
    {
        constraintRank = selGauge.Count, operatorSpaceSolutionDimension = gaugeDim,
        perAdDegreeConstraintRanks = symbol.GaugePerpBySector.Select(r => r.Basis().Count).ToArray(),
        anyTwoTermSingleReadingMember = twoTermGaugePerp, readingsWithNonzeroSolution = nontrivial["gaugePerpSymbol"],
        readingsWithNonzeroSolutionOnAdDegree2Only = nontrivial["gaugePerpSymbolAdDegree2"],
        solutionSpanCandidates = phi3Matches, candidatesLieInSolutionSpace = e3InSolution, candidatesRankModuloIdentities = e3RankModIdentities,
        candidatesSpanWholeSolutionSpace = e3InSolution && e3RankModIdentities == gaugeDim,
        degreeThreeIdentificationVerifiedOnFullDomain = phi3AllMatched, degreeThreeComponentsCompared = phi3Compared,
        nullspaceOfConstraintRows = gaugeNull.Select(v => Audit.RowText(v)).ToArray(),
    },
    helmholtz = new
    {
        principalAntiConstraintRank = selHelmAnti.Count, principalAntiSolutionDimension = helmAntiDim,
        principalSymConstraintRank = selHelmSym.Count, principalSymSolutionDimension = helmSymDim,
        cubicSample = new { axes = cubicAxes, blades = cubicBlades.Count, triples = cubicTriples, distinctConstraintRank = cubicBasis.Count },
        principalAntiPlusCubicSampleRank = helmFull.Count, principalAntiPlusCubicSolutionDimension = zero.Count - helmFull.Count,
        note = "The cubic rows are necessary conditions on a sample; a zero-dimensional joint solution space is therefore a proof that no nonzero operator in the span satisfies principal plus cubic Helmholtz.",
    },
    einsteinMatchOnRiemann = new
    {
        tiedCcaMinor = einsteinTied.MaximalMinors, readingsWithNonzeroSolution = nontrivial["einsteinMatchOnRiemann"],
    },
    killsKerContraction = new { constraintRank = selKerC.Count, operatorSpaceSolutionDimension = zero.Count - selKerC.Count, readingsWithNonzeroSolution = nontrivial["killsKerContraction"] },
    chiralMember = new
    {
        einsteinMatchingTiedCcaTotalRank = RankOf("CCA:match-1m1-21"), canonicalTiedCcaTotalRank = RankOf("CCA:canonical-c1"), canonicalUntiedCaaTotalRank = RankOf("CAA:canonical-c1"),
        degreeThreeAnticommutatorTotalRank = RankOf("E3A"), chiralDegreeThreeTotalRank = RankOf("E3A-minus-OmegaE3A"),
        rankDropsForChiral = chiralDrop,
    },
};
int gaugeAndPrincipalDim = zero.Count - Lin.Rref(selGauge.Concat(selHelmAnti), Ops.NOps).Count;
int cubicDim = zero.Count - helmFull.Count;
int gaugeAndContractionDim = zero.Count - Lin.Rref(selGauge.Concat(selKerC), Ops.NOps).Count;
int gaugeAndWedgeDim = zero.Count - Lin.Rref(selGauge.Concat(selKerW), Ops.NOps).Count;
// restriction of the four degree-three operators to Riemann-type curvature, from the verified Phase591/592 slot formulas
var e3Riemann = e3.Select(v =>
{
    var w = new long[4];
    for (int op = 0; op < Ops.NOps; op++) { int[] o = Controls.Oracle(op); for (int t = 0; t < 4; t++) w[t] += v.Lambda[op] * o[t]; }
    return new { operatorId = v.Id, coefficientOfJ = w[0], coefficientOfOmegaJ = w[1], coefficientOfHalfScalarG = w[2], coefficientOfHalfScalarOmegaG = w[3] };
}).ToArray();
bool e3Einstein = e3Riemann[0] is { coefficientOfJ: -1, coefficientOfOmegaJ: 0, coefficientOfHalfScalarG: 1, coefficientOfHalfScalarOmegaG: 0 }
    && e3Riemann[2] is { coefficientOfJ: 0, coefficientOfOmegaJ: -1, coefficientOfHalfScalarG: 0, coefficientOfHalfScalarOmegaG: 1 }
    && e3Riemann[1] is { coefficientOfJ: 0, coefficientOfOmegaJ: 0, coefficientOfHalfScalarG: 0, coefficientOfHalfScalarOmegaG: 0 }
    && e3Riemann[3] is { coefficientOfJ: 0, coefficientOfOmegaJ: 0, coefficientOfHalfScalarG: 0, coefficientOfHalfScalarOmegaG: 0 };
long maxTwoTermRank = items.Where(m => m.Kind == "reading").Max(m => sweeps[Index(m)].Total);
bool anyTwoTermSurjective = maxTwoTermRank == 229376;
bool genericE3Surjective = RankOf("E3-generic") == 229376;
bool controlsPassed = checksPassed == checksTotal;

// The prose answers below are emitted only when every computed finding they describe holds.
bool narrativeHolds = selJoint.Count == 0 && !twoTermGaugePerp && gaugeDim == 4 && e3InSolution && e3RankModIdentities == 4 && phi3AllMatched
    && gaugeAndPrincipalDim == 2 && helmAntiDim == 2 && cubicDim == 0 && chiralDrop && e3Einstein && !anyTwoTermSurjective && genericE3Surjective
    && nontrivial["einsteinMatchOnRiemann"].Contains("CCA/tied") && nontrivial["einsteinMatchOnRiemann"].Contains("CAA/tied")
    && nontrivial["gaugePerpSymbolAdDegree2"].Count == 0 && zero.Count == 16
    && selKerC.All(r => r[Ops.OpFirst(1, 0)].IsZero) && selKerC.Any(r => !r[Ops.OpFirst(0, 0)].IsZero);
string uniqueness = twoTermGaugePerp ? "two-term-member-exists" : gaugeDim == 0 ? "no-operator-in-span" : gaugeDim == 1 ? "unique-up-to-scale-in-span" : "continuous-family-in-span";
string terminalStatus = !controlsPassed ? "internal-control-failed"
    : (narrativeHolds ? "full-domain-audit-complete-einstein-member-not-forced-" : "full-domain-audit-complete-findings-differ-from-recorded-narrative-")
      + $"{uniqueness}-gauge-perp-dim-{gaugeDim}-with-principal-helmholtz-dim-{gaugeAndPrincipalDim}-cubic-dim-{cubicDim}";
object answers = narrativeHolds ? new
{
    a = $"Kill: every member annihilates the Cartan components [2,2,1^(k-2)] of Lambda^2 (x) Lambda^k for every ad-degree k ({kernel.KerJoint.Sum()} of 1490944 dimensions). This is the exact analogue of 'Weyl is annihilated'; it follows from Schur's lemma for ANY equivariant map (proved) and was verified for all 20 base operators on the full domain, so it selects nothing. Keep: member dependent. The canonical commutator first term is the metric contraction on even ad-degree but a wedge-type map on odd ad-degree, so it is not 'Ricci and scalar only' off the even sectors. At ad-degree 2 the canonical tied CCA member has rank {sweeps[Index(Find("CCA:canonical-c1"))].Sector[2]} of 8281 (it keeps the trace-free symmetric, antisymmetric, scalar and four-form components and kills the Cartan part and the [2,1,1] hook); the first term alone has rank {sweeps[Index(Find("CCC:first-canonical"))].Sector[2]}. No two-term member evaluated is surjective onto Lambda^1 (x) ad (largest total rank {maxTwoTermRank} of 229376; canonical tied CCA {RankOf("CCA:canonical-c1")}); a generic combination of the degree-three contractions is surjective.",
    b = $"Not forced, not unique. The principal-symbol gauge-perpendicularity identity i_xi S(xi ^ alpha) = 0 (what the Bianchi identity would have to guarantee) has NO nonzero solution among two-term eq-9.3 members, for any of the 8 bracket readings, tied or untied Phi1 parameters, already on ad-degree-2 inputs. Inside the 16-dimensional span of all building blocks (the draft's 'sum of such terms') its solution space has dimension {gaugeDim}: exactly the four degree-three contractions bracket(i[Omega]gamma_jab, F^ab), each a three-term combination. Principal Helmholtz antisymmetry leaves dimension {gaugeAndPrincipalDim} (a continuous family (alpha + beta Omega) E3A); adding the cubic Helmholtz rows leaves {cubicDim}. Requiring instead that S factor through the metric contraction selects a different family (Phi1 = Omega G with commutators, dimension {zero.Count - selKerC.Count}), which meets the gauge-perpendicular family in dimension {gaugeAndContractionDim}.",
    c = $"Weakens. The chiral non-invertible Phi1 is forced only inside the tied two-term CCA reading on Riemann-type inputs. With untied brackets (CAA, c=1) every P = a + b Omega matches on Riemann-type inputs. On the full domain the chiral Einstein-matching member is not gauge-perpendicular (not even on ad-degree 2), and its total rank drops from {RankOf("CCA:canonical-c1")} to {RankOf("CCA:match-1m1-21")} because it annihilates a whole chirality block of ad. The gauge-perpendicular operators restrict on Riemann-type curvature to -P(J - R G/2) for every P = alpha + beta Omega, invertible or chiral; nothing on the full domain prefers the chiral one.",
    d = $"Partly, and not for any two-term member. The degree-three operators E3A, OmegaE3A are exactly Einstein-like (-(J - R G/2), -Omega(J - R G/2)) on all 3185 Riemann-type basis tensors and gauge-perpendicular at symbol level on the full domain; E3C, OmegaE3C vanish on Riemann-type inputs. E3A-type operators satisfy the principal Helmholtz condition, but no nonzero operator in the span satisfies principal plus cubic Helmholtz, so S(F_A) alone is not the Euler derivative the draft's eq 9.7 needs (consistent with Phase596). The Phase592 forced member satisfies neither identity.",
} : new { note = "The computed findings differ from the pattern the prose answers were written for; read the findings block directly." };

double seconds = clock.Elapsed.TotalSeconds;
long peakMb = Process.GetCurrentProcess().PeakWorkingSet64 / 1048576;
var common = new Dictionary<string, object?>
{
    ["schemaVersion"] = 1, ["phase"] = 632, ["phaseId"] = "phase632-shiab-full-two-form-domain-uniqueness-audit",
    ["terminalStatus"] = terminalStatus, ["auditCompleted"] = controlsPassed,
    ["checksPassed"] = checksPassed, ["checksTotal"] = checksTotal, ["checks"] = checks,
    ["arithmetic"] = "exact: checked Int64 with BigInteger fallback, Gaussian integers for table construction; no floating point in any verdict",
    ["domain"] = new { fibre = "Lambda^2(R^{7,7}) (x) u(64,64)", realDimension = 1490944, codomain = "Lambda^1 (x) u(64,64) (after inverse Hodge star)", codomainDimension = 229376, blockPairs = 8192, blockInputs = 182, blockOutputs = 28 },
    ["evidenceClasses"] = new
    {
        provedWholeSpace = "Schur annihilation of Cartan components; real rank = complex rank; block direct-sum decomposition (verified closed on all basis inputs)",
        computedFullDomain = "all ranks, kernel dimensions, operator identities, kills-kernel selectors, gauge-perpendicular and principal Helmholtz selectors, degree-three identification (every basis input and component)",
        computedOnSample = "comparison with the Phase592 literal chain in signature (7,7) (every 211th basis input); cubic Helmholtz rows (necessary conditions only)",
        fullOnRiemannSubspace = "Phase591/592 reproduction and Einstein matching (all 3185 basis tensors)",
    },
    ["answersAreBackedByFindings"] = narrativeHolds, ["answers"] = answers, ["findings"] = findings,
    ["derived"] = new
    {
        gaugePerpAndPrincipalHelmholtzDimension = gaugeAndPrincipalDim, gaugePerpAndKillsKerContractionDimension = gaugeAndContractionDim, gaugePerpAndKillsKerWedgeDimension = gaugeAndWedgeDim,
        degreeThreeOperatorsOnRiemannSubspace = e3Riemann, degreeThreeOperatorsEinsteinLikeOnRiemann = e3Einstein,
        maximumTwoTermTotalRank = maxTwoTermRank, anyTwoTermMemberSurjective = anyTwoTermSurjective, genericDegreeThreeCombinationSurjective = genericE3Surjective,
    },
    ["resources"] = new { wallSeconds = System.Math.Round(seconds, 1), blockSweepSeconds = System.Math.Round(sweepSeconds, 1), symbolSelectorSeconds = System.Math.Round(symbolSeconds, 1), peakWorkingSetMiB = peakMb, threads = Pipeline.Threads },
    ["predictionLog"] = new object[]
    {
        new { prediction = "all family members annihilate the Cartan components (Schur)", recordedBeforeFirstRun = true, outcome = selJoint.Count == 0 ? "confirmed" : "refuted" },
        new { prediction = "tied members with invertible Phi1 share one total rank at fixed brackets and (c,d)", recordedBeforeFirstRun = true, outcome = "see check total-rank-independent-of-invertible-phi1" },
        new { prediction = "the chiral member annihilates a whole chirality block of ad, so its total rank drops", recordedBeforeFirstRun = true, outcome = chiralDrop ? "confirmed" : "refuted" },
        new { prediction = "factoring through the metric contraction forces a = 0 in commutator-first readings", recordedBeforeFirstRun = true, outcome = selKerC.Any(r => !r[Ops.OpFirst(0, 0)].IsZero) && selKerC.All(r => r[Ops.OpFirst(1, 0)].IsZero) ? "confirmed" : "refuted" },
        new { prediction = "the principal Helmholtz antisymmetry has no nonzero solution in the span (misreading of Phase596, whose theorem also uses the cubic condition)", recordedBeforeFirstRun = true, outcome = helmAntiDim == 0 ? "confirmed" : $"refuted: solution dimension {helmAntiDim}; only principal plus cubic gives {cubicDim}" },
        new { prediction = "the canonical untied CAA member is gauge-perpendicular on the full domain (guess after the Cl(3,3) exploration)", recordedBeforeFirstRun = false, outcome = nontrivial["gaugePerpSymbol"].Contains("CAA/tied") ? "confirmed" : "refuted: the inner commutator term is also needed" },
    },
    ["limitations"] = new[]
    {
        "Pointwise algebra at epsilon = identity; the epsilon-conjugated operator and lower-order (torsion, non-parallel Phi) terms of d_A^* S(F_A) are not treated.",
        "Phi1, Phi2 range over the complete invariant spaces certified by Phase595; the degree-three/eleven invariant space is not classified here, only the four elements generated by the family are identified.",
        "Rank-versus-parameter statements are exact at the listed parameter points; genericity in (c,d) beyond those points is not proved.",
        "No source operator is selected; no physical claim follows.",
    },
    ["promotedPhysicalMassClaimCount"] = 0,
};
var options = new JsonSerializerOptions { WriteIndented = true };
var summary = new Dictionary<string, object?>(common) { ["perSectorRankTable"] = sweepSummary, ["selectors"] = selectorSummary };
var full = new Dictionary<string, object?>(common) { ["perSectorRankTable"] = sweepJson, ["selectors"] = selectorJson, ["smallAnalogue"] = Audit.SmallAnalogue(geo6, items, sweeps6, kernel6, symbol6, Index) };
File.WriteAllText(Path.Combine(outDir, "shiab_full_two_form_domain_uniqueness_audit_summary.json"), JsonSerializer.Serialize(summary, options) + "\n");
File.WriteAllText(Path.Combine(outDir, "shiab_full_two_form_domain_uniqueness_audit.json"), JsonSerializer.Serialize(full, options) + "\n");

Console.WriteLine($"operator span: {zero.Count} independent of 20; gauge-perp solution dim {gaugeDim}; +principal Helmholtz {gaugeAndPrincipalDim}; +cubic {zero.Count - helmFull.Count}; two-term gauge-perp member exists: {twoTermGaugePerp}");
Console.WriteLine($"wall {seconds:F1}s peak {peakMb} MiB");
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checksPassed}/{checksTotal}");
return controlsPassed ? 0 : 1;

static string FindStudyDir()
{
    const string name = "phase632_shiab_full_two_form_domain_uniqueness_audit_001";
    foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
    {
        var dir = new DirectoryInfo(start);
        while (dir is not null)
        {
            if (dir.Name == name && File.Exists(Path.Combine(dir.FullName, "STUDY.md"))) return dir.FullName;
            string candidate = Path.Combine(dir.FullName, "studies", name);
            if (Directory.Exists(candidate)) return candidate;
            dir = dir.Parent;
        }
    }
    throw new DirectoryNotFoundException(name);
}
