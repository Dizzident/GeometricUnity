using System.Diagnostics;
using System.Text.Json;
using P669;

// Phase669 - test of the "odd extension" reading of the draft's fermion fields.
// OUR test of a reading of the April 2021 draft; nothing here is a statement about nature. No external data, no units.
// promotedPhysicalMassClaimCount = 0. Exact arithmetic only (integers, rationals, Gaussian rationals; ranks modulo
// two labelled primes where stated). At most 4 worker threads.

var sw = Stopwatch.StartNew();
var ctx = new Ctx();
string repoRoot = Locate.RepoRoot();
string studyDir = Locate.StudyDir(repoRoot);
ctx.Verbose = args.Contains("-v");
var parts = args.Where(a => a != "-v").Select(a => a.ToLowerInvariant()).ToHashSet();
var only = parts.Count > 0 ? parts : null;
bool Want(string p) => only == null || only.Contains(p);

if (Want("a")) { ctx.Section("A: document test"); PartA.Run(ctx, repoRoot, studyDir); }
if (Want("b")) { ctx.Section("B: algebra"); DriverB.Run(ctx); }
if (Want("c")) { ctx.Section("C: literal odd extension against the printed structure"); PartC.Run(ctx); }
if (Want("d")) { ctx.Section("D: the supporting computation"); PartD.Run(ctx); }
if (Want("e")) { ctx.Section("E: conditional consequences"); PartE.Run(ctx); }

int passed = ctx.Checks.Count(c => c.Passed), total = ctx.Checks.Count;
bool complete = only == null;
string terminalStatus = !complete ? "partial-run-no-output-written"
    : passed == total ? "odd-extension-reading-refuted-as-reading-of-printed-draft-algebraic-skeleton-exists"
    : "review-required";
long peak = Process.GetCurrentProcess().PeakWorkingSet64;
Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {passed}/{total}");
Console.WriteLine($"elapsed: {sw.Elapsed.TotalSeconds:F1} s; peak working set: {peak / (1024.0 * 1024.0):F0} MiB; worker threads: {ctx.Po.MaxDegreeOfParallelism}");
foreach (var c in ctx.Checks.Where(c => !c.Passed)) Console.WriteLine($"FAILED: {c.CheckId}: {c.Detail}");
if (!complete) return 0;

var comparison = new Cmp[]
{
    new("zeta-zeta, first order", "G_JAB d^A (vector-spinor operator), coefficient 1", "'* shiab d' of eqs. 9.16/9.18 (reading R1: the degree-three one-sided contraction)", "MATCH", new[] { "c-engine-equals-formula-n=4", "c-engine-equals-formula-n=6", "c-einstein-form-n=14" }),
    new("zeta-zeta, coupling to the displacement", "(2/3)({T, G} - t G)", "minimal '* shiab (varpi zeta)'", "MISMATCH", new[] { "c-displacement-coupling-not-minimal-n=4", "c-displacement-coupling-not-minimal-n=6" }),
    new("zeta-zeta, zeroth order", "-(kappa_1/nE) g (metric type)", "absent", "MISMATCH", new[] { "c-engine-equals-formula-n=4", "c-engine-equals-formula-n=6" }),
    new("zeta-nu cross term", "+(kappa_1/nE) d_A", "d_A, coefficient 1", "MATCH in type (coefficient removable by rescaling nu)", new[] { "c-trivial-background-blocks-n=4", "c-trivial-background-blocks-n=6" }),
    new("nu-zeta cross term", "+(kappa_1/nE) d_A^*", "-d_A^*", "MATCH in type; relative sign UNDETERMINED (bar and star conventions of eq. 9.16 not stated)", new[] { "c-trivial-background-blocks-n=4", "c-trivial-background-blocks-n=6" }),
    new("nu-nu", "-(kappa_1/nE) d_A^* d_A (second order)", "0 in eq. 9.16; a zeroth-order kappa_2 in diagram 10.10", "MISMATCH", new[] { "c-trivial-background-blocks-n=4", "c-trivial-background-blocks-n=6", "c-kappa2-slot-n=14" }),
    new("source of the bosonic equation, shiab(zeta zetabar) type", "coefficient 2/3 in the true gradient", "coefficient 1", "MATCH in type", new[] { "c-source-coefficient-n=4", "c-source-coefficient-n=6" }),
    new("source (nu zetabar - zeta nubar)", "coefficient kappa_1", "'nubar zeta + zetabar nu', coefficient 1", "MATCH in type", new[] { "c-dressing-n=4", "c-dressing-n=6" }),
    new("sources with derivatives, nu-nubar sources", "present", "absent", "MISMATCH", new[] { "c-dressing-n=4", "c-dressing-n=6" }),
    new("invariance under delta nu = c eta, delta zeta = d eta", "exact (complete square)", "printed pattern invariant only if both cross blocks vanish", "MISMATCH (decisive)", new[] { "c-printed-pattern-not-invariant-n=4", "c-printed-pattern-not-invariant-n=6" }),
};

var verdict = new
{
    hypothesis = "the draft's fermion fields (spinor zero-form nu, spinor-valued one-form zeta) together with its bosonic fields form a compensator plus connection for an odd extension of the draft's algebra, with nu a pure compensator",
    byThePreDeclaredRulesOfTheExploration = "REFUTED as a reading of the printed draft",
    reasons = new[]
    {
        "the text treats nu as matter (one family of Fermions from its branching rules; first generation located in nu)",
        "the deformation complex lists only the even gauge symmetries; no odd symmetry is listed anywhere",
        "the printed fermionic block pattern is not invariant under the compensated odd shift: invariance needs the complete square",
        "the reviewer's supporting computation is refuted as stated (part D)",
    },
    whatStands = "the algebraic skeleton exists exactly as stated in part B: even part u(64,64) in its defining action on the 128-dimensional spinor, odd part one complex spinor, bracket psi (x) chibar - (chibar psi) 1, no new even generator",
    postHocObservationOfTheExploration = "the printed pattern [[K, d],[-d*, 0 or kappa_2]] is that of a gauge-type operator K together with nu acting as a multiplier enforcing d_A^* zeta = 0. This was noticed after the runs; it is NOT a pre-registered result and is not tested here.",
    conditionalConsequences = "IF the literal extension were adopted (it is not the draft's): nu is pure gauge at every background (by construction of the dressing), and for kappa_1 != 0 there is no massless mode of any spin at either background: zero massless families. In a four-dimensional Lorentzian analogue the spin-1/2-type shell has norm opposite to the spin-3/2-type shell whenever the kappa_1 term is present.",
    explorationLeastSure = new[]
    {
        "its reading of the garbled eqs. 9.16 and 10.10 (bar, star and sign conventions; the placement of kappa_2)",
        "health judged on a four-dimensional Lorentzian analogue, not in the 14-dimensional split-signature setting",
        "the literature was read only through automated page summaries, not line by line",
    },
};

var json = new Dictionary<string, object?>
{
    ["phaseId"] = "phase669-fermion-odd-extension-reading-audit",
    ["title"] = "Test of the odd-extension (compensator plus connection) reading of the draft's fermion fields",
    ["statusOfThisStudy"] = "OUR test of a reading of the April 2021 draft. Comparison is with the draft's text only. No external data, no units, nothing validated.",
    ["terminalStatus"] = terminalStatus,
    ["checksPassed"] = passed,
    ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["verdict"] = verdict,
    ["comparisonTable"] = comparison,
    ["checks"] = ctx.Checks.Select(c => new { checkId = c.CheckId, passed = c.Passed, detail = c.Detail }).ToList(),
    ["recalledNotComputed"] = new[]
    {
        "classification statement: a simple Lie superalgebra with odd part a single real spinor has symplectic even part (orthosymplectic type); nothing exists with orthogonal even part so(64,64). The explicit checks (Jacobi with C_+, failure with C_-, no equivariant map at n = 6) are computed here; the classification itself is recalled.",
        "identification of real forms by the count of compact directions (u(64,64): 8192; sp(128,R): 4096)",
        "covariance under Spin(7,7) used to pass from the one-parameter family u(s) to all momenta in part E (hand argument)",
        "literature (authors, year, arXiv number only): Alvarez, Pais, Zanelli 2013, arXiv:1306.1247; Francois, Ravera 2024, arXiv:2412.01898 and arXiv:2405.04379; Alvarez, Villavicencio, Zanelli 2026, arXiv:2606.06221; Troncoso, Zanelli 1997, arXiv:hep-th/9710180; Kallosh, Kofman, Linde, Van Proeyen 2000, arXiv:hep-th/0006179 (first half); Buchbinder, Snegirev, Zinoviev 2014, arXiv:1405.7781. Read by the exploration through summaries only; not used in any check.",
    },
    ["notPorted"] = new[]
    {
        "symmetrised kinetic variants K1p, K2, K3 and the post-hoc decomposition of part D",
        "internal model at n = 14",
        "curved Einstein-point coefficient of part E",
        "floating-point cross-check of the Lorentzian analogue in a second representation",
        "ten draft fragments carrying words on the repository hygiene list (not load-bearing)",
    },
    ["runInfo"] = new { elapsedSeconds = System.Math.Round(sw.Elapsed.TotalSeconds, 1), peakWorkingSetMiB = peak / (1024 * 1024), workerThreads = ctx.Po.MaxDegreeOfParallelism },
};
foreach (var kv in ctx.Tables) json[kv.Key] = kv.Value;

var opts = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DictionaryKeyPolicy = JsonNamingPolicy.CamelCase, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
string outDir = Path.Combine(studyDir, "output");
Directory.CreateDirectory(outDir);
File.WriteAllText(Path.Combine(outDir, "fermion_odd_extension_reading_audit.json"), JsonSerializer.Serialize(json, opts) + "\n");
var summary = new Dictionary<string, object?>
{
    ["phaseId"] = "phase669-fermion-odd-extension-reading-audit",
    ["terminalStatus"] = terminalStatus,
    ["checksPassed"] = passed,
    ["checksTotal"] = total,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["verdict"] = verdict.byThePreDeclaredRulesOfTheExploration,
    ["whatStands"] = verdict.whatStands,
    ["checks"] = ctx.Checks.Select(c => new { checkId = c.CheckId, passed = c.Passed, detail = c.Detail }).ToList(),
    ["failedChecks"] = ctx.Checks.Where(c => !c.Passed).Select(c => c.CheckId).ToList(),
    ["comparisonStatuses"] = comparison.Select(r => new { block = r.Block, status = r.Status }).ToList(),
};
File.WriteAllText(Path.Combine(outDir, "fermion_odd_extension_reading_audit_summary.json"), JsonSerializer.Serialize(summary, opts) + "\n");
return 0;

namespace P669
{
    public sealed record CheckRow(string CheckId, bool Passed, string Detail);

    public sealed record Cmp(string Block, string Extension, string Draft, string Status, string[] Checks);

    public sealed class Ctx
    {
        public readonly List<CheckRow> Checks = new();
        public readonly Dictionary<string, object?> Tables = new();
        public readonly ParallelOptions Po = new() { MaxDegreeOfParallelism = 4 };
        private readonly Stopwatch _sw = Stopwatch.StartNew();
        public bool Verbose;

        public void Section(string name) => Console.WriteLine($"== {name}  [{_sw.Elapsed.TotalSeconds:F1} s]");

        public void Check(string id, bool passed, string detail)
        {
            if (Checks.Any(c => c.CheckId == id)) throw new InvalidOperationException("duplicate check id " + id);
            Checks.Add(new CheckRow(id, passed, detail));
            Console.WriteLine($"  [{(passed ? "ok" : "FAIL")}] {id}  [{_sw.Elapsed.TotalSeconds:F1} s]");
            if (Verbose) Console.WriteLine("        " + detail);
        }
    }

    public static class Locate
    {
        public static string RepoRoot()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
            {
                var d = new DirectoryInfo(start);
                while (d != null)
                {
                    if (File.Exists(Path.Combine(d.FullName, PartA.MirrorRelative))) return d.FullName;
                    d = d.Parent;
                }
            }
            throw new InvalidOperationException("repository root not found");
        }

        public static string StudyDir(string repoRoot)
        {
            string p = Path.Combine(repoRoot, "studies", "phase669_fermion_odd_extension_reading_audit_001");
            if (!Directory.Exists(p)) throw new InvalidOperationException("study directory not found");
            return p;
        }
    }

    public static class DriverB
    {
        public static void Run(Ctx ctx)
        {
            var cls = new[] { new Cl(2), new Cl(3), new Cl(7) };
            ctx.Check("b-clifford-relations", cls.All(c => c.CheckClifford()), "{G_a, G_b} = 2 g_ab, g = diag(+^m, -^m), for Cl(2,2), Cl(3,3), Cl(7,7) in the real 2^m-dimensional representation (all generators signed permutations)");

            // graded Jacobi, full enumeration
            var tab = new List<object>();
            bool okM1 = true, okFail = true; string exhibit = "";
            foreach (int n in new[] { 4, 8 })
            {
                foreach (long s in new long[] { -1, 0, 1, -2 })
                {
                    var (triples, viol, ooo, first) = PartB.JacobiAllBasis(n, s, ctx.Po);
                    tab.Add(new { spinorDimension = n, s, basisElements = n * n + 2 * n, orderedTriples = triples, violations = viol, violationsOddOddOdd = ooo, firstViolation = first });
                    if (s == -1) okM1 &= viol == 0;
                    else { okFail &= viol > 0 && viol == ooo; if (s == 0 && n == 4) exhibit = first ?? ""; }
                }
            }
            ctx.Tables["partBJacobiEnumeration"] = tab;
            ctx.Check("b-graded-jacobi-all-basis-triples", okM1,
                "even part gl(N) in the DEFINING action on S, odd part S + S*, {psi, chibar} = psi (x) chibar - (chibar psi) 1: zero graded-Jacobi violations over ALL ordered basis triples, 24^3 = 13824 at N = 4 (n = 4) and 80^3 = 512000 at N = 8 (n = 6). By trilinearity this is a proof at these N.");
            ctx.Check("b-bare-tensor-bracket-fails", okFail && exhibit.Length > 0,
                $"family psi (x) chibar + s (chibar psi) 1 with s = 0 (bare tensor), 1, -2: Jacobi fails, every violation is of odd-odd-odd type. Exhibit at N = 4, s = 0: {exhibit}. Hand identity: the defect on (psi, chibar, psi') is -(1+s)[(chibar psi) psi' + (chibar psi') psi], zero iff s = -1.");

            // N = 128 samples
            {
                var cl = cls[2];
                var monos = new[] { cl.G[0], cl.G[3] * cl.G[9], cl.G[1] * cl.G[2] * cl.G[8], cl.Mono(new[] { 0, 4, 7, 11 }), cl.Mono(new[] { 2, 5, 6, 10, 13 }), cl.G[12] };
                var rnd = new Lcg(128);
                var els = new List<PartB.El> { PartB.RandEven(cl, rnd, monos), PartB.RandEven(cl, rnd, monos), PartB.RandOdd(128, rnd), PartB.RandOdd(128, rnd), PartB.RandOdd(128, rnd) };
                var (t1, v1) = PartB.JacobiSamples(els, -1);
                var (_, v0) = PartB.JacobiSamples(els, 0);
                long tr0 = 0, tr1 = 0;
                for (int i = 0; i < 128; i++) { tr0 += els[0].A![i, i]; tr1 += els[1].A![i, i]; }
                ctx.Check("b-graded-jacobi-samples-N=128", v1 == 0 && v0 > 0 && tr0 != 0 && tr1 != 0,
                    $"N = 128 (the draft's spinor): 2 even integer samples (Clifford monomials + diagonal + identity multiple + dense rows; traces {tr0}, {tr1}, so the centre is exercised) and 3 odd integer samples; {t1} ordered triples: violations {v1} at s = -1, {v0} at s = 0. [sampled; integer data, equivalent to rational data by multilinearity]");
                // invariant form on samples
                var pa = PartB.Phi(els[0], 128); var pb = PartB.Phi(els[1], 128);
                Q str = PartB.Str(QM.Mul(pa, pb));
                long trab = 0;
                for (int i = 0; i < 128; i++) for (int j = 0; j < 128; j++) trab += els[0].A![i, j] * els[1].A![j, i];
                Q want = (Q)trab - new Q(tr0 * tr1, 127);
                var id = new long[128, 128];
                for (int i = 0; i < 128; i++) id[i, i] = 1;
                var pid = PartB.Phi(new PartB.El(id), 128);
                Q centre = PartB.Str(QM.Mul(pid, pid));
                bool okForm = str == want && centre == Q.Of(-128, 127) && centre == PartB.CentreConstant(128);
                var (hom4, form4, strz4, inj4) = PartB.PhiChecks(4);
                var (hom8, form8, strz8, inj8) = PartB.PhiChecks(8);
                ctx.Check("b-supermatrix-image-and-invariant-form", hom4 && form4 && strz4 && inj4 && hom8 && form8 && strz8 && inj8,
                    $"phi: (A, psi, chibar) -> [[A - trA/(N-1), psi],[chibar, -trA/(N-1)]] over all basis pairs at N = 4 and 8: injective homomorphism into supertraceless (N|1) supermatrices for s = -1 (N=4: {hom4 && inj4 && strz4}; N=8: {hom8 && inj8 && strz8}); str(phi(A) phi(B)) = tr(AB) - trA trB/(N-1) on all even basis pairs (N=4: {form4}; N=8: {form8}). No generator beyond gl(N), S, S* is needed.");
                ctx.Check("b-centre-constant", okForm && PartB.CentreConstant(4) == Q.Of(-4, 3) && PartB.CentreConstant(8) == Q.Of(-8, 7),
                    $"invariant form on the centre: str(phi(1) phi(1)) = {centre} at N = 128 (explicit 129 x 129 product) against tr(1.1) = 128; -N/(N-1) also at N = 4, 8. On two N = 128 even samples str(phi(A) phi(B)) = tr(AB) - trA trB/127 = {want}: {str == want}. On the traceless part the form equals the trace form.");
                ctx.Tables["partBCentre"] = new { spinorDimension = 128, superFormOnCentre = centre.ToString(), traceFormOnCentre = "128" };
            }

            // degree patterns and real forms
            var pats = cls.Select(PartB.Structure).ToArray();
            var ptab = new List<object>();
            for (int i = 0; i < 3; i++)
            {
                var p = pats[i];
                ptab.Add(new
                {
                    n = p.N, spinorDimension = cls[i].Ns, cMinusGenerators = p.CmIdx, cPlusGenerators = p.CpIdx, cMinusSymmetric = p.CmSym, cMinusAntisymmetric = p.CmAnti, cPlusSymmetric = p.CpSym, cPlusAntisymmetric = p.CpAnti,
                    adjointnessDependsOnDegreeOnly = p.DegreeOnly, antiSelfAdjointDegreesCMinus = p.AntiMinusDegrees, antiSelfAdjointDegreesCPlus = p.AntiPlusDegrees,
                    dimOrthogonalOrSymplecticOfCMinus = p.DimSoMinus, dimOfCPlusAlgebra = p.DimSpPlus, compactDirectionsOfUnitaryPattern = p.CompactU, intersectionDimension = p.DimIntersection, intersectionCompactDirections = p.CompactIntersection
                });
            }
            ctx.Tables["partBDegreePatterns"] = ptab;
            {
                var p6 = pats[1]; var p14 = pats[2];
                bool ok = p6.CmSym && p6.CpAnti && p14.CmSym && p14.CpAnti && p6.CmSquareOne && p14.CmSquareOne && p6.CmTrace == 0 && p14.CmTrace == 0
                          && p6.DegreeOnly && p14.DegreeOnly && p6.AntiMinusIs12Mod4 && p14.AntiMinusIs12Mod4 && p6.AntiPlusIs23Mod4 && p14.AntiPlusIs23Mod4
                          && p14.DimSoMinus == 8128 && p14.DimSpPlus == 8256 && p14.CompactU == 8192 && p14.DimIntersection == 8256 && p14.CompactIntersection == 4096
                          && p6.DimSoMinus == 28 && p6.DimSpPlus == 36 && p6.CompactU == 32 && p6.CompactIntersection == 16 && p14.VolumeAnticommutesWithCm;
                ctx.Check("b-degree-patterns-and-real-forms", ok,
                    $"n = 6 and 14, all 2^n monomials: C_- (product of the negative generators) symmetric with square 1 and trace 0 [inertia (N/2, N/2)], C_+ (product of the positive generators) antisymmetric; anti-self-adjoint degrees: 1,2 mod 4 for C_- ({p14.DimSoMinus} monomials at n = 14), 2,3 mod 4 for C_+ ({p14.DimSpPlus}). The unitary algebra of C_- is real on degrees 1,2 mod 4 and i times degrees 0,3 mod 4 (the pattern of draft eq. 3.27, which contains i times the identity); compact directions {p14.CompactU} = 2 x 64^2 [u(64,64), identification by compact count: recalled criterion]. Its intersection with the complex symplectic algebra of C_+: dimension {p14.DimIntersection}, compact directions {p14.CompactIntersection} = 64^2 [sp(128,R)]. At n = 4 both forms are antisymmetric (C_- antisymmetric: {pats[0].CmAnti}).");
            }
            foreach (int idx in new[] { 1, 2 })
            {
                var cl = cls[idx];
                var h = cl.FindC(-1)!.Value.c;
                var (evenIn, ooIn, eoIn, centreIn, gensIn) = PartB.RealFormChecks(cl, h, 60 + idx);
                ctx.Check($"b-real-form-closure-n={cl.Nv}", evenIn && ooIn && eoIn && centreIn && gensIn,
                    $"real form with h = C_- (Gaussian-integer samples): even X with X^dagger h + h X = 0, odd (psi, chibar = i psi^dagger h); odd-odd brackets land in the unitary algebra of h: {ooIn}; even-odd brackets stay of the form (psi', i psi'^dagger h): {eoIn}; i.1 lies in it: {centreIn}; all G_a lie in it: {gensIn}. [sampled; the closure is also a two-line hand identity]");
            }

            // single real spinor
            {
                var notes = new List<string>(); bool ok = true;
                for (int i = 0; i < 3; i++)
                {
                    var cl = cls[i];
                    var cp = cl.FindC(+1)!.Value.c; var cm = cl.FindC(-1)!.Value.c;
                    var rp = PartB.SingleSpinor(cp);
                    var rm = PartB.SingleSpinor(cm);
                    notes.Add($"n={cl.Nv}: C_+ violations {rp.violations}/{rp.triples}, lands {rp.lands}; C_- ({(cm.IsSymmetric() ? "symmetric" : "antisymmetric")}) violations {rm.violations}/{rm.triples}, lands {rm.lands}");
                    ok &= rp.violations == 0 && rp.lands;
                    if (cm.IsSymmetric()) ok &= rm.violations > 0 && !rm.lands; else ok &= rm.violations == 0 && rm.lands;
                }
                var p14 = pats[2];
                bool lacks = p14.AntiPlusIs23Mod4;   // degrees 0 and 1 are not anti-self-adjoint for C_+
                ctx.Check("b-single-real-spinor", ok && lacks,
                    $"single real spinor, {{p, q}} = (p q^T + q p^T) C, all N^3 ordered basis triples of the odd Jacobi identity: {string.Join("; ", notes)}. With the antisymmetric C_+ the bracket closes on the algebra of C_+ (Clifford degrees 2, 3 mod 4: it contains neither the generators G_a nor the centre, so it is not the draft's algebra); with the symmetric C_- (the draft's orthogonal form, n = 6, 14) the bracket leaves the algebra and Jacobi fails.");
            }
            {
                var r6 = PartB.AnticommutatorPattern(cls[1], pats[1], ctx.Po);
                var r14 = PartB.AnticommutatorPattern(cls[2], pats[2], ctx.Po);
                ctx.Check("b-anticommutator-form-vanishes-on-symplectic", r6.spOrthogonal && r14.spOrthogonal && r6.nonzeroOnSp > 0 && r14.nonzeroOnSp > 0,
                    $"for every a<b<c and every monomial X in the algebra of C_+ (n = 6: 36, n = 14: 8256): whenever {{G_abc, X}} != 0 it is C_+-self-adjoint, hence trace-orthogonal to the algebra: the anticommutator-type kinetic form vanishes identically there (non-zero anticommutators inspected: {r6.nonzeroOnSp} at n = 6, {r14.nonzeroOnSp} at n = 14)");
                ctx.Check("b-anticommutator-preserves-draft-algebra", r6.uPreserved && r14.uPreserved && r6.commutatorLeavesU && r14.commutatorLeavesU,
                    $"control on the draft's algebra: {{G_abc, .}} preserves the unitary algebra of C_- (all 2^n monomials, n = 6, 14: {r14.nonzeroOnU} non-zero anticommutators at n = 14), while the commutator [G_abc, .] maps it to i times itself (the real commutator-type operator leaves the real form)");
            }
            {
                var r = PartB.EquivariantSymmetricMaps(cls[1], pats[1]);
                ctx.Check("b-no-equivariant-map-orthogonal-n=6", r.dimSo == 28 && r.unknowns == 1008 && r.rank1 == 1008 && r.rank2 == 1008,
                    $"n = 6 analogue of so(64,64): so(C_-)-equivariant symmetric bilinear maps R^8 x R^8 -> so(C_-) (dimension {r.dimSo}): {r.unknowns} unknowns, constraint rank {r.rank1} modulo {Lin.P1} and {r.rank2} modulo {Lin.P2} [mod p: lower bound; equal to the number of unknowns, hence exact]: only the zero map. At n = 14 the same statement is recalled (Sym^2 of the defining representation has no constituent in common with the adjoint), not computed.");
            }
        }
    }
}
