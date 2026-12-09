using System.Diagnostics;
using System.Text.Json;
using Phase639;
using Phase640;

// Phase640: coset-dressed positive form completion.
// OUR construction in the spirit of the April 2021 draft; not the author's theory.
// Exact rational / Gaussian-rational arithmetic only. No measured quantity is used or predicted.

const string PhaseId = "phase640-coset-dressed-positive-form-completion";
const string StudyDir = "studies/phase640_coset_dressed_positive_form_completion_001";
string outputDir = Path.Combine(Directory.Exists(StudyDir) ? StudyDir : AppContext.BaseDirectory, "output");
Directory.CreateDirectory(outputDir);

var sw = Stopwatch.StartNew();
var rep = new Report();
var tables = rep.Tables;

try
{
    // ------------------------------------------------------------------ criterion controls (same residue code)
    var maxwell = new GaugeSpec { Name = "abelian massless vector", DG = 1, DP = 0, GramA = new long[,] { { 1 } }, GramP = new long[0, 0], C = new long[1, 0], F2 = 0 };
    var ghost = new GaugeSpec { Name = "abelian massless vector, wrong overall sign", DG = 1, DP = 0, GramA = new long[,] { { -1 } }, GramP = new long[0, 0], C = new long[1, 0], F2 = 0 };
    var proca = new GaugeSpec { Name = "abelian vector with compensating scalar", DG = 1, DP = 1, GramA = new long[,] { { 1 } }, GramP = new long[,] { { 1 } }, C = new long[,] { { 1 } }, F2 = PartGroup.F2 };
    var scalar = new GaugeSpec { Name = "massless scalar", DG = 0, DP = 1, GramA = new long[0, 0], GramP = new long[,] { { 1 } }, C = new long[0, 1], F2 = 1 };
    var ghostScalar = new GaugeSpec { Name = "massless scalar, wrong sign", DG = 0, DP = 1, GramA = new long[0, 0], GramP = new long[,] { { 1 } }, C = new long[0, 1], F2 = -1 };

    var cMax = PartGroup.NullShells.Select(xi => Gauge.Residue(maxwell, xi)).ToList();
    var cMaxMassive = PartGroup.MassiveShells.Select(xi => Gauge.Residue(maxwell, xi)).ToList();
    var cGhost = PartGroup.NullShells.Select(xi => Gauge.Residue(ghost, xi)).ToList();
    var cProcaNull = PartGroup.NullShells.Select(xi => Gauge.Residue(proca, xi)).ToList();
    var cProca = PartGroup.MassiveShells.Select(xi => Gauge.Residue(proca, xi)).ToList();
    var cScalar = PartGroup.NullShells.Select(xi => Gauge.Residue(scalar, xi)).ToList();
    var cGhostScalar = PartGroup.NullShells.Select(xi => Gauge.Residue(ghostScalar, xi)).ToList();
    var procaComplete = Gauge.ShellCompleteness(proca, PartGroup.KSpatial, [new Phase633.Fr(PartGroup.F2, 1)]);
    var maxwellComplete = Gauge.ShellCompleteness(maxwell, PartGroup.KSpatial, []);

    rep.Check("control/massless-scalar", cScalar.All(r => r.Pos == 1 && r.Neg == 0 && r.Zero == 0) && cGhostScalar.All(r => r.Pos == 0 && r.Neg == 1),
        "healthy massless scalar: residue (1,0) at the null cone; wrong-sign scalar: (0,1). Fixes the sign convention: positive = healthy");
    rep.Check("control/abelian-massless-vector", cMax.All(r => r.Pos == 2 && r.Neg == 0 && r.Zero == 1 && r.NonSimple == 0) && cMaxMassive.All(r => r.Pos == 0 && r.Neg == 0 && r.NonSimple == 0)
        && cGhost.All(r => r.Pos == 0 && r.Neg == 2) && maxwellComplete.Complete && maxwellComplete.NullExponent == 2,
        $"massless abelian vector: residue (2,0) + 1 gauge zero at the null cone, nothing at xi^2 = {PartGroup.F2}; wrong overall sign: (0,2); gauge-reduced determinant: {maxwellComplete.Summary}");
    rep.Check("control/abelian-vector-with-compensator-has-three-healthy-polarisations", cProca.All(r => r.Pos == 3 && r.Neg == 0 && r.Zero == 1 && r.NonSimple == 0)
        && cProcaNull.All(r => r.Pos == 0 && r.Neg == 0 && r.NonSimple == 0) && procaComplete.Complete && procaComplete.MassiveExponent == 3 && procaComplete.NullExponent == 0,
        $"abelian vector + compensating scalar (5 components, 1 gauge direction): residue (3,0) + 1 gauge zero at xi^2 = m^2 = {PartGroup.F2} (rest frame and three moving frames), nothing at the null cone; gauge-reduced determinant: {procaComplete.Summary}. The massive-shell extension of the phase636 criterion reproduces the known count");
    tables["criterionControls"] = new
    {
        definition = "Q(xi) real symmetric with L2 = 1/2 v^T Q v, signature (+,-,-,-). A characteristic root is a covector xi0 at which ker Q(xi0) exceeds the gauge radical. Residue form: d/d omega Q(xi0 + omega n), n = (1,0,0,0), restricted to ker Q(xi0), computed exactly as [Q(xi0+n) - Q(xi0-n)]/2 (Q is quadratic in xi). For future-directed xi0: positive directions = healthy modes, negative = wrong-sign modes, zeros beyond the gauge radical = non-simple roots. Roots at spacelike xi0 are tachyonic irrespective of residue sign. Shell-list completeness: every gauge-reduced block determinant factors completely over the listed shells. At xi0^2 = 0 and with no mass terms this is the phase636 criterion (same kernel/inertia routine, Sym.OnKernel).",
        masslessVector = cMax.Select(PartGroup.ShellRow).ToList(),
        masslessVectorWrongSign = cGhost.Select(PartGroup.ShellRow).ToList(),
        vectorWithCompensatorNullCone = cProcaNull.Select(PartGroup.ShellRow).ToList(),
        vectorWithCompensatorMassiveShell = cProca.Select(PartGroup.ShellRow).ToList(),
        scalar = cScalar.Select(PartGroup.ShellRow).ToList(),
    };

    // ------------------------------------------------------------------ item 7: small analogues, end to end
    Console.WriteLine($"-- so(2,1) [{sw.Elapsed.TotalSeconds:F1}s]");
    var m21 = new CosetModel(2, 1);
    tables["so(2,1)"] = PartGroup.Run(rep, m21, countForms: true, spinorChecks: false);
    Console.WriteLine($"-- so(2,2) [{sw.Elapsed.TotalSeconds:F1}s]");
    var m22 = new CosetModel(2, 2);
    var t22 = PartGroup.Run(rep, m22, countForms: true, spinorChecks: true);
    t22["fermions"] = PartFermion.Run(rep, m22);
    tables["so(2,2)"] = t22;

    // ------------------------------------------------------------------ Lorentz spinor facts
    Console.WriteLine($"-- Lorentz spinor forms [{sw.Elapsed.TotalSeconds:F1}s]");
    tables["lorentzSpinor"] = PartFermion.RunLorentzSpinor(rep);

    // ------------------------------------------------------------------ items 1-3, 5: so(6,4)
    Console.WriteLine($"-- so(6,4) [{sw.Elapsed.TotalSeconds:F1}s]");
    var m64 = new CosetModel(6, 4);
    var t64 = PartGroup.Run(rep, m64, countForms: true, spinorChecks: true);
    Console.WriteLine($"-- so(6,4) fermions [{sw.Elapsed.TotalSeconds:F1}s]");
    t64["fermions"] = PartFermion.Run(rep, m64);
    // formal control: positive form but no coset field (not invariant under the non-compact part)
    var frozen = PartGroup.DressedSpec(m64, 0, "so(6,4) positive form, coset field deleted");
    frozen.DP = 0; frozen.GramP = new long[0, 0]; frozen.C = new long[m64.DimG, 0];
    var frozenRows = PartGroup.NullShells.Select(xi => Gauge.Residue(frozen, xi)).ToList();
    rep.Check("so(6,4)/control-positive-form-without-coset-field", frozenRows.All(r => r.Pos == 90 && r.Neg == 0),
        "formal control (phase636 'posAd'): the fixed positive form with no coset field gives residue (90,0), but that action is invariant only under the 21 compact generators (see base-forms-invariant-under-exactly-k); the coset field is what restores the other 24");
    t64["positiveFormWithoutCosetField"] = frozenRows.Select(PartGroup.ShellRow).ToList();
    tables["so(6,4)"] = t64;

    // ------------------------------------------------------------------ the Lorentz algebra itself and the chimeric so(7,7)
    Console.WriteLine($"-- so(1,3) [{sw.Elapsed.TotalSeconds:F1}s]");
    tables["so(1,3)"] = PartGroup.Run(rep, new CosetModel(1, 3), countForms: false, spinorChecks: false);
    Console.WriteLine($"-- so(7,7) [{sw.Elapsed.TotalSeconds:F1}s]");
    tables["so(7,7)"] = PartGroup.Run(rep, new CosetModel(7, 7), countForms: false, spinorChecks: false);

    // ------------------------------------------------------------------ item 4
    Console.WriteLine($"-- Lorentz question [{sw.Elapsed.TotalSeconds:F1}s]");
    tables["lorentz"] = PartLorentz.Run(rep);
}
catch (Exception ex)
{
    Console.WriteLine($"INTERNAL FAILURE: {ex}");
    Console.WriteLine("terminalStatus: internal-failure");
    return 2;
}

bool Ok(params string[] ids) => ids.All(id => rep.Checks.Any(c => c.Id == id && c.Passed));
bool AllWithPrefix(string prefix) => rep.Checks.Where(c => c.Id.StartsWith(prefix, StringComparison.Ordinal)).All(c => c.Passed) && rep.Checks.Any(c => c.Id.StartsWith(prefix, StringComparison.Ordinal));
var fc = (FormCounts)((Dictionary<string, object?>)tables["so(6,4)"]!)["kInvariantForms"]!;

rep.Predict("P1", Ok("so(6,4)/base-forms-positive", "so(6,4)/base-forms-invariant-under-exactly-k", "so(6,4)/vector-form-transformation-law", "so(6,4)/vector-form-positive-at-sampled-points",
        "so(6,4)/adjoint-form-transformation-law", "so(6,4)/adjoint-form-positive-at-sampled-points", "so(6,4)/spinor-invariant-form", "so(6,4)/spinor-dressed-form-base-point",
        "so(6,4)/spinor-form-transformation-law", "so(6,4)/spinor-form-positive-at-sampled-points"),
    "base inertias (10,0), (16,0), (45,0); invariant (6,4), (8,8), (21,24); stabiliser exactly k; law and positivity at all sampled elements");
rep.Predict("P2", fc.Vector == 2 && fc.Adjoint == 4 && fc.CosetTangent == 1 && fc.HalfSpinorRealSymmetric == 2,
    $"K-invariant symmetric forms: vector {fc.Vector}, adjoint {fc.Adjoint}, coset tangent {fc.CosetTangent}, half-spinor {fc.HalfSpinorRealSymmetric}");
rep.Predict("P3", Ok("control/abelian-massless-vector", "control/abelian-vector-with-compensator-has-three-healthy-polarisations", "so(6,4)/control-undressed-invariant-form-has-wrong-sign-modes", "so(1,3)/control-undressed-invariant-form-has-wrong-sign-modes"),
    "controls: (2,0); (3,0) at the massive shell; undressed so(6,4) (42,48); undressed so(1,3) (6,6)");
rep.Predict("P4", Ok("so(6,4)/quadratic-form-structure", "so(6,4)/quadratic-form-gauge-invariance", "so(6,4)/dressed-null-cone-residue", "so(6,4)/dressed-massive-shell-residue", "so(6,4)/dressed-shell-list-complete"),
    "dressed so(6,4): (42,0) null, (72,0) massive, gauge radical 45, no non-simple roots, no other shells, one common mass");
rep.Predict("P5", Ok("so(6,4)/negative-coset-coefficient-is-tachyonic"), "negative coset coefficient moves the massive shell to spacelike momenta");
rep.Predict("P6", Ok("so(6,4)/fermion-undressed-density-indefinite", "so(6,4)/fermion-dressed-density-positive", "so(6,4)/fermion-dressed-term-lorentz-invariant",
        "so(6,4)/fermion-dressed-term-internal-invariant-with-phi-transforming", "so(6,4)/fermion-frozen-form-keeps-only-k", "lorentz/no-invariant-hermitian-form-on-weyl-spinor"),
    "undressed (16,16); dressed (32,0); invariant under 6 + 45 with phi transforming, 6 + 21 frozen; no invariant Hermitian form on the Weyl spinor");
rep.Predict("P7", AllWithPrefix("tied/") && Ok("chimeric/no-lorentz-invariant-compact-reduction-of-so(7,7)"),
    "tied reading: boosts in p, hyperbolic; invariant forms 2-dimensional, none positive; stabiliser so(3)_u; p = 1+3+3+5+5+7; 45 = 6+9+30; so(7,7): none");
rep.Predict("P8", Ok("so(6,4)/group-valued-field-gives-the-dressed-form", "so(6,4)/group-valued-field-modulo-k-is-the-coset-field"),
    "eps^dagger P eps = B (eps^-1 Theta0 eps); right-covariant; left-K invariant; differential rank 24");
rep.Predict("P9", Ok("so(6,4)/negative-plane-form-stabiliser-is-k", "so(6,4)/involution-is-quadratic-in-negative-plane-form", "so(6,4)/spinor-form-transformation-law"),
    "four-form stabiliser exactly k; sigma quadratic in the form; spinor involution linear in it");
rep.Predict("P10", Ok("so(2,2)/dressed-null-cone-residue", "so(2,2)/dressed-massive-shell-residue", "so(2,1)/dressed-null-cone-residue", "so(2,1)/dressed-massive-shell-residue",
        "so(2,2)/control-undressed-invariant-form-has-wrong-sign-modes", "so(2,1)/control-undressed-invariant-form-has-wrong-sign-modes"),
    "so(2,2): (4,0) and (12,0); so(2,1): (2,0) and (6,0); undressed (4,8) and (2,4)");
rep.Predict("P11", Ok("so(7,7)/dressed-null-cone-residue", "so(7,7)/dressed-massive-shell-residue", "so(7,7)/dressed-shell-list-complete"),
    "full so(7,7) dressing: (84,0) null, (147,0) massive");
rep.Predict("P12", AllWithPrefix("so(6,4)/"), "no wrong-sign mode and no failed invariance in the frame-independent reading at quadratic level");

bool allChecks = rep.Checks.All(c => c.Passed);

var verdictTable = new object[]
{
    new { item = "1 forms", verdict = "holds", detail = "positive-definite dressed forms on the 10, 16 and 45; invariant under all of the group when phi transforms; positive at every sampled point", evidence = "computed (base point: full; transformation law and positivity: sampled exact rational elements); inertia invariance under congruence is Sylvester's law (recalled)" },
    new { item = "2 gauge sector", verdict = "holds at quadratic level", detail = "42 healthy massless polarisations (21 compact vectors) + 72 healthy massive ones (24 non-compact vectors that absorbed the 24 coset scalars); 0 wrong-sign; undressed control 42/48. Required signs: gauge form coefficient(s) > 0 and coset coefficient > 0; they are independent couplings and mutually consistent. The dressed adjoint form is NOT unique: 4 independent K-invariant coefficients (so(6), two su(2), p)", evidence = "computed (full quadratic form; residue at sampled covectors on each shell; shell-list completeness by exact determinant factorisation at one spatial momentum; Lorentz invariance of the symbol is used to extend to all covectors: proved)" },
    new { item = "3 fermions", verdict = "holds", detail = "time density (32,0) on (2,1;16); invariant under Spin(1,3) x Spin(6,4) with phi transforming; dressing only on the internal factor", evidence = "computed (6 + 45 generators, base point and one boosted point)" },
    new { item = "4 Lorentz, frame-independent reading", verdict = "no conflict", detail = "the internal generators commute with the Lorentz generators, phi is 24 Lorentz scalars, the vacuum value is Lorentz invariant", evidence = "computed (commutation) + definitional" },
    new { item = "4 Lorentz, tied reading", verdict = "conflict", detail = "if the action uses the identification N = Sym^2(T*) (so that only the diagonal so(1,3) is a symmetry), no coset point is Lorentz invariant; any vacuum value breaks all three boosts and keeps at most so(3) of an observer. If the action does not use that identification, internal so(6,4) is a separate symmetry and the tied reading reduces to the frame-independent one (compensated Lorentz transformations)", evidence = "computed + proved" },
    new { item = "4 full so(7,7) and u(64,64) dressing", verdict = "healthy modes, but breaks boosts", detail = "(84,0) massless + (147,0) massive for so(7,7); no Lorentz-invariant positive form on the 14 or on the spinor; U(64,64)/(U(64)xU(64)) has 8192 coset scalars", evidence = "computed (so(7,7) residues, invariant-form spaces); proved (spinor statement from the Dirac check)" },
    new { item = "5 is the dressing field in the draft", verdict = "half", detail = "the draft's eps transforms by right multiplication under the (tilted) gauge group and is inert under the translation part; eps^dagger P eps = B (eps^-1 Theta0 eps) is exactly the dressed form and depends on eps modulo K (24 of the 45 internal directions). But the reference element Theta0 / P (K-invariant, not G-invariant) is NOT in the draft: every Phi_i that the draft conjugates by eps is Spin(7,7)-invariant. P is a choice of base point; (eps,P) modulo K is the same data as the field M alone. On a background whose base connection has non-compact holonomy no parallel P exists, so M is then a genuinely new field. Alternative: a normal-fibre four-form on the orbit of the negative-plane volume form determines the involution (quadratically on the vector, linearly on spinors); a general four-form has 210 components against 24 on the orbit", evidence = "computed (algebra); quoted (draft eq 5.9, 5.10, 6.13, 9.x, footnote 5); inferred (holonomy remark)" },
    new { item = "6 not fixed", verdict = "open", detail = "(a) u(64,64) beyond the spin algebra: same dressing exists (8192 scalars) but breaks boosts unless restricted to directions commuting with Spin(1,3); (b) the dressed kinetic term is a curvature-squared term that must be added; it is not produced by the first-order action of phase637, and the Lorentz part of any curvature-squared term keeps residue {6,6} (undressed so(1,3) control) because it cannot be dressed without breaking boosts; (c) hypercharge / complex structure still needs the five-form, now inside the compact K; (d) nothing selects three families; (e) the coset scalar action is non-polynomial (recalled: not power-counting renormalisable in 4D); (f) 5+ free coefficients instead of one", evidence = "computed where numbers are given; otherwise inferred/recalled" },
};

string terminalStatus = allChecks
    ? "construction-complete-coset-dressing-removes-wrong-sign-modes-for-frame-independent-internal-group-but-breaks-lorentz-boosts-if-tied-to-the-frame-and-needs-a-reference-element-absent-from-the-draft"
    : "construction-internal-check-failed-review-required";

var checks = rep.Checks.Select(c => new { checkId = c.Id, passed = c.Passed, detail = c.Detail }).ToList();
var predictions = rep.Predictions.OrderBy(kv => int.Parse(kv.Key[1..])).Select(kv => new { predictionId = kv.Key, held = kv.Value.Held, observed = kv.Value.Observed }).ToList();
var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DictionaryKeyPolicy = null };

var result = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["scope"] = "Our construction in the spirit of the April 2021 draft, not the author's theory. Exact Lie-algebra and quadratic-action computations only. No measured quantity is used or predicted; 'mass' below is a parameter of a quadratic form in arbitrary units.",
    ["checksPassed"] = checks.Count(c => c.passed),
    ["checksTotal"] = checks.Count,
    ["checks"] = checks,
    ["predictions"] = predictions,
    ["predictionsHeld"] = predictions.Count(p => p.held),
    ["predictionsTotal"] = predictions.Count,
    ["verdictTable"] = verdictTable,
    ["tables"] = tables,
    ["promotedPhysicalMassClaimCount"] = 0,
    ["elapsedSeconds"] = Math.Round(sw.Elapsed.TotalSeconds, 1),
};
File.WriteAllText(Path.Combine(outputDir, "coset_dressed_positive_form_completion.json"), JsonSerializer.Serialize(result, options));

var summary = new Dictionary<string, object?>
{
    ["phaseId"] = PhaseId,
    ["terminalStatus"] = terminalStatus,
    ["checksPassed"] = checks.Count(c => c.passed),
    ["checksTotal"] = checks.Count,
    ["checks"] = checks,
    ["predictions"] = predictions,
    ["predictionsHeld"] = predictions.Count(p => p.held),
    ["predictionsTotal"] = predictions.Count,
    ["verdictTable"] = verdictTable,
    ["promotedPhysicalMassClaimCount"] = 0,
};
File.WriteAllText(Path.Combine(outputDir, "coset_dressed_positive_form_completion_summary.json"), JsonSerializer.Serialize(summary, options));

Console.WriteLine($"terminalStatus: {terminalStatus}");
Console.WriteLine($"checks: {checks.Count(c => c.passed)}/{checks.Count}");
Console.WriteLine($"predictions held: {predictions.Count(p => p.held)}/{predictions.Count}");
Console.WriteLine($"promotedPhysicalMassClaimCount: 0; elapsed {sw.Elapsed.TotalSeconds:F1}s");
return 0;
