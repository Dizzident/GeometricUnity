using System.Text.Json;

// Phase628: lineage audit of the three legacy rows that Phase192/Phase203 list
// as "defensible-promoted". It reads committed artifacts and one source file,
// recomputes a few scalar relations, and records a NEGATIVE result: none of the
// three rows is a valid target-independent prediction. It edits no earlier
// phase, gate or output; the legacy artifacts are preserved as negative
// evidence. It computes no new physical quantity and promotes nothing.
const string DefaultOutputDir = "studies/phase628_legacy_defensible_value_lineage_demotion_audit_001/output";
const string ModeSourcesPath = "studies/phase46_electroweak_term_wz_source_spectra_001/source_spectra/candidate_mode_sources.json";
const string Phase44DiagnosticPath = "studies/phase44_selector_eigen_wz_physical_prediction_001/wz_ratio_failure_diagnostic.json";
const string Phase45AuditPath = "studies/phase45_selector_eigen_operator_term_audit_001/selector_eigen_operator_term_audit.json";
const string Phase46DiagnosticPath = "studies/phase46_electroweak_term_wz_physical_prediction_001/wz_ratio_diagnostic.json";
const string CampaignSourcePath = "src/Gu.Phase5.QuantitativeValidation/InternalVectorBosonSourceMatrixCampaign.cs";
const string Phase175Path = "studies/phase175_massless_gauge_identity_split_feasibility_001/output/massless_gauge_identity_split_feasibility_summary.json";
const string Phase177Path = "studies/phase177_massless_benchmark_contracts_001/output/massless_benchmark_contracts_summary.json";
const string Phase203Path = "studies/phase203_defensible_boson_value_manifest_001/output/defensible_boson_value_manifest_summary.json";
const double NoiseCeiling = 1e-12;

var outputDir = Environment.GetEnvironmentVariable("PHASE628_OUTPUT_DIR") ?? DefaultOutputDir;
Directory.CreateDirectory(outputDir);
var checks = new List<Check>();
var missing = new[] { ModeSourcesPath, Phase44DiagnosticPath, Phase45AuditPath, Phase46DiagnosticPath, CampaignSourcePath, Phase175Path, Phase177Path, Phase203Path }
    .Where(path => !File.Exists(path)).ToArray();
checks.Add(new("all-bound-inputs-present", missing.Length == 0, missing.Length == 0 ? "8 inputs present" : "missing: " + string.Join(", ", missing)));

double baseMaximum = double.NaN, phase44Ratio = double.NaN, phase46Ratio = double.NaN, requiredShift = double.NaN, appliedShift = double.NaN,
    closedFraction = double.NaN, targetValue = double.NaN, targetUncertainty = double.NaN, quotedUncertainty = double.NaN, quotedPull = double.NaN, targetOnlyPull = double.NaN;
int baseCount = 0, gaugeComponents = -1;
string[] promotedLegacyRows = [];
if (missing.Length == 0)
{
    using var modeSources = Parse(ModeSourcesPath);
    var values = modeSources.RootElement.GetProperty("candidateModeSources").EnumerateArray().ToArray();
    baseCount = values.Length;
    baseMaximum = values.Max(row => Math.Abs(row.GetProperty("value").GetDouble()));
    checks.Add(new("base-values-are-roundoff-level", baseCount == 12 && baseMaximum < NoiseCeiling
        && values.All(row => row.GetProperty("unit").GetString() == "internal-mass-unit"),
        $"count={baseCount}; maxAbsValue={baseMaximum:R}; ceiling={NoiseCeiling:R}; every W/Z source value is a null-space eigenvalue at floating-point round-off"));

    var source = File.ReadAllText(CampaignSourcePath);
    string[] signatures =
    [
        "var branchOffset = StableOffset($\"{candidate.SourceCandidateId}|{branch}\", 0.0012);",
        "var selectorValue = baseValue * (1.0 + branchOffset + environmentOffset + termShift);",
        "[selectorValue, secondary, tertiary],",
        "[1.0, 1.0, 1.0],",
        "var relativeShift = chargedProjector * meanMagnitude * anisotropy;",
        "* 0.0002, 1e-18);"
    ];
    var absent = signatures.Where(s => !source.Contains(s, StringComparison.Ordinal)).ToArray();
    checks.Add(new("operator-is-synthetic-diagonal-with-hash-offsets", absent.Length == 0,
        absent.Length == 0 ? "diagonal selector operator, identity mass operator, string-hash offsets, charged-only shift term and hard-coded 0.0002 extraction error all present in the campaign source"
            : "source signature drift: " + string.Join(" || ", absent)));

    using var phase44 = Parse(Phase44DiagnosticPath);
    using var phase45 = Parse(Phase45AuditPath);
    using var phase46 = Parse(Phase46DiagnosticPath);
    var pair44 = phase44.RootElement.GetProperty("selectedPair");
    var pair46 = phase46.RootElement.GetProperty("selectedPair");
    phase44Ratio = pair44.GetProperty("ratio").GetDouble();
    phase46Ratio = pair46.GetProperty("ratio").GetDouble();
    requiredShift = phase45.RootElement.GetProperty("requiredRatioShiftFraction").GetDouble();
    appliedShift = phase46Ratio / phase44Ratio - 1.0;
    closedFraction = appliedShift / requiredShift;
    checks.Add(new("pre-term-comparison-failed", pair44.GetProperty("passesSigma5").GetBoolean() == false
        && Math.Abs(pair44.GetProperty("pull").GetDouble()) > 5.0
        && pair44.GetProperty("pairId").GetString() == pair46.GetProperty("pairId").GetString(),
        $"phase44Ratio={phase44Ratio:R}; phase44Pull={pair44.GetProperty("pull").GetDouble():R}; same selected pair as Phase46"));
    checks.Add(new("required-shift-was-computed-before-the-term", requiredShift > 0
        && phase45.RootElement.GetProperty("nonTrivialOperatorTermEvidenceCount").GetInt32() == 0,
        $"phase45RequiredRatioShiftFraction={requiredShift:R}; Phase45 found zero non-trivial operator-term evidence"));
    checks.Add(new("added-term-closes-most-of-the-computed-shortfall", appliedShift > 0 && closedFraction > 0.85 && closedFraction < 1.15,
        $"appliedShift={appliedShift:R}; fractionOfRequiredShiftClosed={closedFraction:R}; the charged-only term has no derivation in the source"));

    targetValue = phase46.RootElement.GetProperty("targetValue").GetDouble();
    targetUncertainty = phase46.RootElement.GetProperty("targetUncertainty").GetDouble();
    var uncertainty = pair46.GetProperty("uncertainty");
    quotedUncertainty = uncertainty.GetProperty("totalUncertainty").GetDouble();
    quotedPull = pair46.GetProperty("pull").GetDouble();
    targetOnlyPull = (phase46Ratio - targetValue) / targetUncertainty;
    checks.Add(new("pass-depends-on-the-synthetic-uncertainty", uncertainty.GetProperty("refinementError").GetDouble() == 0
        && Math.Abs(quotedPull) < 5.0 && Math.Abs(targetOnlyPull) > 5.0,
        $"quotedPull={quotedPull:R}; pullAgainstTargetUncertaintyAlone={targetOnlyPull:R}; refinementError=0; quotedUncertainty={quotedUncertainty:R} is hash-offset spread plus a hard-coded relative term"));

    using var phase175 = Parse(Phase175Path);
    using var phase177 = Parse(Phase177Path);
    gaugeComponents = phase175.RootElement.GetProperty("gaugeComponentCount").GetInt32();
    var split = phase175.RootElement.GetProperty("identitySplitAudit");
    var contracts = phase177.RootElement.GetProperty("contracts").EnumerateArray().ToArray();
    checks.Add(new("masslessness-rows-have-no-identity-rule", gaugeComponents == 3
        && split.GetProperty("u1IdentityCandidatePresent").GetBoolean() == false
        && split.GetProperty("colorOctetIdentityCandidatePresent").GetBoolean() == false
        && split.GetProperty("anyKnownMasslessPredictionAllowed").GetBoolean() == false
        && phase177.RootElement.GetProperty("anyKnownMasslessPredictionAllowed").GetBoolean() == false
        && contracts.Length == 2 && contracts.All(c => c.GetProperty("predictionAllowed").GetBoolean() == false && c.GetProperty("identityCandidatePresent").GetBoolean() == false),
        $"gaugeComponentCount={gaugeComponents}; Phase175 and Phase177 both record anyKnownMasslessPredictionAllowed=false with no U(1) or colour-octet identity candidate"));

    using var phase203 = Parse(Phase203Path);
    promotedLegacyRows = phase203.RootElement.GetProperty("defensibleValues").EnumerateArray()
        .Where(row => row.GetProperty("status").GetString() == "defensible-promoted")
        .Select(row => row.GetProperty("observableId").GetString()!).ToArray();
    checks.Add(new("legacy-manifest-still-lists-the-three-rows", promotedLegacyRows.SequenceEqual(new[]
        { "physical-w-z-mass-ratio", "physical-photon-masslessness", "physical-gluon-masslessness" }),
        "phase203 defensible-promoted rows: " + string.Join(", ", promotedLegacyRows)));
}

var auditPassed = checks.All(c => c.Passed);
var terminalStatus = auditPassed
    ? "legacy-defensible-value-lineage-demotion-audit-complete-no-valid-prediction"
    : "legacy-defensible-value-lineage-demotion-audit-review-required";
var demotedRows = new[]
{
    new DemotedRow("physical-w-z-mass-ratio", "not-a-valid-prediction",
        "Quotient of two round-off-level null eigenvalues passed through a synthetic diagonal operator with string-hash offsets; a charged-only term with no derivation was added after a failed comparison and a computed required shift; the pass depends on a synthetic uncertainty; the construction has no hypercharge."),
    new DemotedRow("physical-photon-masslessness", "not-a-valid-prediction",
        "Phase175 and Phase177 record that no target-independent U(1) identity exists and that no known massless prediction is allowed; the protected null subspace is a generic gauge-sector diagnostic."),
    new DemotedRow("physical-gluon-masslessness", "not-a-valid-prediction",
        "The gauge basis has three components, not a colour octet; Phase175 and Phase177 record that no colour-octet identity exists and that no known massless prediction is allowed.")
};
var summary = new
{
    phaseId = "phase628-legacy-defensible-value-lineage-demotion-audit",
    terminalStatus,
    legacyDefensibleValueLineageDemotionAuditPassed = auditPassed,
    legacyPromotedRowCount = promotedLegacyRows.Length,
    demotedRowCount = auditPassed ? demotedRows.Length : 0,
    effectiveValidPredictionCount = 0,
    legacyGatesEdited = false,
    legacyArtifactsPreservedAsNegativeEvidence = true,
    wzRatioBaseValueCount = baseCount,
    wzRatioBaseMaxAbsValue = baseMaximum,
    phase44Ratio,
    phase46Ratio,
    phase45RequiredRatioShiftFraction = requiredShift,
    appliedShiftFraction = appliedShift,
    fractionOfRequiredShiftClosed = closedFraction,
    targetValue,
    targetUncertainty,
    quotedUncertainty,
    quotedPull,
    pullAgainstTargetUncertaintyAlone = targetOnlyPull,
    gaugeComponentCount = gaugeComponents,
    citedNotMachineChecked = new[]
    {
        "Commit order 622e976e (Phase45, 2026-04-28 20:05:47 -0400) then f431c1ba (Phase46, 20:12:49 -0400) is cited from git history and is not checked by this program.",
        "That the term was chosen to meet the target is an inference from that order and from the closed fraction; the run itself does not read the target."
    },
    promotedPhysicalMassClaimCount = 0,
    demotedRows = auditPassed ? demotedRows : [],
    checks,
    decision = auditPassed
        ? "None of the three legacy defensible-promoted rows is a valid target-independent prediction. Treat the legacy count of three as superseded by this audit: the repository currently holds zero valid predictions. Legacy phases and gates are not edited."
        : "Bound evidence is missing or has drifted; no demotion is asserted until the mismatch is reviewed."
};
var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
File.WriteAllText(Path.Combine(outputDir, "legacy_defensible_value_lineage_demotion_audit.json"), JsonSerializer.Serialize(new { summary, inputs = new[] { ModeSourcesPath, Phase44DiagnosticPath, Phase45AuditPath, Phase46DiagnosticPath, CampaignSourcePath, Phase175Path, Phase177Path, Phase203Path } }, options));
File.WriteAllText(Path.Combine(outputDir, "legacy_defensible_value_lineage_demotion_audit_summary.json"), JsonSerializer.Serialize(summary, options));
Console.WriteLine(terminalStatus);
Console.WriteLine($"legacyDefensibleValueLineageDemotionAuditPassed={auditPassed}");
Console.WriteLine($"demotedRowCount={summary.demotedRowCount}");
Console.WriteLine("effectiveValidPredictionCount=0");
Console.WriteLine($"checks: {checks.Count(c => c.Passed)}/{checks.Count} green; failing=[{string.Join(",", checks.Where(c => !c.Passed).Select(c => c.CheckId))}]");
return auditPassed ? 0 : 1;

static JsonDocument Parse(string path) => JsonDocument.Parse(File.ReadAllText(path));

sealed record Check(string CheckId, bool Passed, string Detail);
sealed record DemotedRow(string ObservableId, string AuditStatus, string Reason);
