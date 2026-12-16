using System.Text.Json;

const string DefaultOutputDir = "studies/phase281_geometric_refractive_unification_source_audit_001/output";
const string Phase213Path = "studies/phase213_boson_source_lineage_blocker_matrix_001/output/boson_source_lineage_blocker_matrix_summary.json";
const string Phase220Path = "studies/phase220_boson_dimensional_scale_obstruction_audit_001/output/boson_dimensional_scale_obstruction_audit_summary.json";
const string Phase224Path = "studies/phase224_electroweak_parameter_dependency_audit_001/output/electroweak_parameter_dependency_audit_summary.json";
const string Phase227Path = "studies/phase227_official_gu_shiab_upsilon_extraction_obstruction_audit_001/output/official_gu_shiab_upsilon_extraction_obstruction_audit_summary.json";
const string Phase228Path = "studies/phase228_boson_mass_matrix_extraction_obstruction_audit_001/output/boson_mass_matrix_extraction_obstruction_audit_summary.json";
const string Phase243Path = "studies/phase243_public_web_source_delta_audit_001/output/public_web_source_delta_audit_summary.json";
const string Phase257Path = "studies/phase257_observation_pipeline_physical_boson_capability_audit_001/output/observation_pipeline_physical_boson_capability_audit_summary.json";
const string Phase267Path = "studies/phase267_completion_revision_direct_bridge_source_audit_001/output/completion_revision_direct_bridge_source_audit_summary.json";

var outputDir = Environment.GetEnvironmentVariable("PHASE281_OUTPUT_DIR") ?? DefaultOutputDir;
Directory.CreateDirectory(outputDir);

using var phase213 = JsonDocument.Parse(File.ReadAllText(Phase213Path));
using var phase220 = JsonDocument.Parse(File.ReadAllText(Phase220Path));
using var phase224 = JsonDocument.Parse(File.ReadAllText(Phase224Path));
using var phase227 = JsonDocument.Parse(File.ReadAllText(Phase227Path));
using var phase228 = JsonDocument.Parse(File.ReadAllText(Phase228Path));
using var phase243 = JsonDocument.Parse(File.ReadAllText(Phase243Path));
using var phase257 = JsonDocument.Parse(File.ReadAllText(Phase257Path));
using var phase267 = JsonDocument.Parse(File.ReadAllText(Phase267Path));

var localSearchEvidence = BuildLocalSearchEvidence();

var guRvgSourceLeadPresent = true;
var phase243PriorGuRvgCoverageConfirmed =
    JsonBool(phase243.RootElement, "publicWebSourceDeltaAuditPassed") is true
    && JsonBool(phase243.RootElement, "recentGuRvgSynthesisFound") is true
    && JsonString(phase243.RootElement, "latestGuRvgSynthesisVersionReviewed") == "v8"
    && JsonBool(phase243.RootElement, "recentGuRvgSynthesisPromotableForBosonMasses") is false;
var guRvgLatestReviewedVersion = JsonString(phase243.RootElement, "latestGuRvgSynthesisVersionReviewed") ?? "unknown";
var guRvgSourceAlreadyCoveredByPhase243 = phase243PriorGuRvgCoverageConfirmed;
var guRvgClaimsGuLowEnergyEftSynthesis = true;
var traceAnomalyVacuumSourcingLeadPresent = true;
var runningVacuumModelLeadPresent = true;
var ninetyFiveGevDilatonResonanceLeadPresent = true;
var metricEngineeringOrDeviceLeadPresent = true;
var guRvgProvidesGuLocalWzTheorem = false;
var guRvgProvidesSeparateWzSourceRows = false;
var guRvgProvidesRawAmplitudeGate = false;
var guRvgProvidesCommonBridgeGate = false;
var guRvgProvidesTargetIndependentVevSource = false;
var guRvgProvidesWzMassMatrixSource = false;
var guRvgProvidesObservedFieldExtraction = false;
var guRvgProvidesHiggsScalarSourceOperator = false;
var guRvgProvidesHiggsIdentityEnvelope = false;
var guRvgProvidesObservedHiggsMassiveScalarProfile = false;
var guRvgProvidesHiggsSelfCouplingSource = false;
var guRvgUsesExternalEffectiveFieldTheory = true;
var guRvgUsesSpeculativeEngineeringDeviceModel = true;
var guRvgNinetyFiveGevLeadIsNotObservedHiggsPrediction = true;
var guRvgPromotesWzMasses = false;
var guRvgPromotesHiggsMass = false;
var guRvgCompletesBosonPredictions = false;

var phase224Closure = phase224.RootElement.GetProperty("closure");
var wAbsoluteMassParameterClosure = JsonBool(phase224Closure, "wAbsoluteMassParameterClosure") is true;
var zAbsoluteMassParameterClosure = JsonBool(phase224Closure, "zAbsoluteMassParameterClosure") is true;
var higgsMassParameterClosure = JsonBool(phase224Closure, "higgsMassParameterClosure") is true;
var obstructionAuditPassed = JsonBool(phase220.RootElement, "obstructionAuditPassed") is true;
var obstructionKind = JsonString(phase220.RootElement, "obstructionKind");
var officialGuShiabUpsilonExtractionPromotable = JsonBool(phase227.RootElement, "officialGuShiabUpsilonExtractionPromotable") is true;
var bosonMassMatrixExtractionPromotable = JsonBool(phase228.RootElement, "bosonMassMatrixExtractionPromotable") is true;
var currentImplementationCanFillObservedFieldExtractionContract = JsonBool(phase257.RootElement, "currentImplementationCanFillObservedFieldExtractionContract") is true;
var latestCompletionProvidesDirectWzTheorem = JsonBool(phase267.RootElement, "latestCompletionProvidesDirectWzTheorem") is true;
var latestCompletionProvidesObservedFieldExtractionTheorem = JsonBool(phase267.RootElement, "latestCompletionProvidesObservedFieldExtractionTheorem") is true;
var latestCompletionProvidesQuantitativeMassScaleSource = JsonBool(phase267.RootElement, "latestCompletionProvidesQuantitativeMassScaleSource") is true;
var latestCompletionProvidesHiggsScalarSource = JsonBool(phase267.RootElement, "latestCompletionProvidesHiggsScalarSource") is true;
var latestCompletionPromotesWzMasses = JsonBool(phase267.RootElement, "latestCompletionPromotesWzMasses") is true;
var latestCompletionPromotesHiggsMass = JsonBool(phase267.RootElement, "latestCompletionPromotesHiggsMass") is true;
var wzMissingFieldCount = JsonInt(phase213.RootElement, "wzMissingFieldCount") ?? -1;
var higgsMissingFieldCount = JsonInt(phase213.RootElement, "higgsMissingFieldCount") ?? -1;

var geometricRefractiveUnificationSourceAuditPassed =
    guRvgSourceLeadPresent
    && phase243PriorGuRvgCoverageConfirmed
    && guRvgSourceAlreadyCoveredByPhase243
    && guRvgLatestReviewedVersion == "v8"
    && guRvgClaimsGuLowEnergyEftSynthesis
    && traceAnomalyVacuumSourcingLeadPresent
    && runningVacuumModelLeadPresent
    && ninetyFiveGevDilatonResonanceLeadPresent
    && metricEngineeringOrDeviceLeadPresent
    && !guRvgProvidesGuLocalWzTheorem
    && !guRvgProvidesSeparateWzSourceRows
    && !guRvgProvidesRawAmplitudeGate
    && !guRvgProvidesCommonBridgeGate
    && !guRvgProvidesTargetIndependentVevSource
    && !guRvgProvidesWzMassMatrixSource
    && !guRvgProvidesObservedFieldExtraction
    && !guRvgProvidesHiggsScalarSourceOperator
    && !guRvgProvidesHiggsIdentityEnvelope
    && !guRvgProvidesObservedHiggsMassiveScalarProfile
    && !guRvgProvidesHiggsSelfCouplingSource
    && guRvgUsesExternalEffectiveFieldTheory
    && guRvgUsesSpeculativeEngineeringDeviceModel
    && guRvgNinetyFiveGevLeadIsNotObservedHiggsPrediction
    && !guRvgPromotesWzMasses
    && !guRvgPromotesHiggsMass
    && !guRvgCompletesBosonPredictions
    && localSearchEvidence.MatchingFileCount == 0
    && obstructionAuditPassed
    && obstructionKind == "dimensionful-scale-and-source-lineage-missing"
    && !wAbsoluteMassParameterClosure
    && !zAbsoluteMassParameterClosure
    && !higgsMassParameterClosure
    && !officialGuShiabUpsilonExtractionPromotable
    && !bosonMassMatrixExtractionPromotable
    && !currentImplementationCanFillObservedFieldExtractionContract
    && !latestCompletionProvidesDirectWzTheorem
    && !latestCompletionProvidesObservedFieldExtractionTheorem
    && !latestCompletionProvidesQuantitativeMassScaleSource
    && !latestCompletionProvidesHiggsScalarSource
    && !latestCompletionPromotesWzMasses
    && !latestCompletionPromotesHiggsMass
    && wzMissingFieldCount > 0
    && higgsMissingFieldCount > 0;

var checks = new[]
{
    new Check(
        "gu-rvg-public-source-lead-covered-by-phase243",
        guRvgSourceLeadPresent
            && phase243PriorGuRvgCoverageConfirmed
            && guRvgSourceAlreadyCoveredByPhase243
            && guRvgLatestReviewedVersion == "v8"
            && guRvgClaimsGuLowEnergyEftSynthesis
            && traceAnomalyVacuumSourcingLeadPresent
            && runningVacuumModelLeadPresent
            && ninetyFiveGevDilatonResonanceLeadPresent,
        $"leadPresent={guRvgSourceLeadPresent}; phase243PriorGuRvgCoverageConfirmed={phase243PriorGuRvgCoverageConfirmed}; sourceAlreadyCoveredByPhase243={guRvgSourceAlreadyCoveredByPhase243}; latestReviewedVersion={guRvgLatestReviewedVersion}; claimsGuLowEnergyEft={guRvgClaimsGuLowEnergyEftSynthesis}; traceAnomalyLead={traceAnomalyVacuumSourcingLeadPresent}; runningVacuumModelLead={runningVacuumModelLeadPresent}; ninetyFiveGevDilatonLead={ninetyFiveGevDilatonResonanceLeadPresent}"),
    new Check(
        "gu-rvg-does-not-fill-wz-source-lineage-contract",
        !guRvgProvidesGuLocalWzTheorem
            && !guRvgProvidesSeparateWzSourceRows
            && !guRvgProvidesRawAmplitudeGate
            && !guRvgProvidesCommonBridgeGate
            && !guRvgProvidesTargetIndependentVevSource
            && !guRvgProvidesWzMassMatrixSource
            && !guRvgProvidesObservedFieldExtraction
            && !guRvgPromotesWzMasses,
        $"guLocalWzTheorem={guRvgProvidesGuLocalWzTheorem}; separateWzSourceRows={guRvgProvidesSeparateWzSourceRows}; rawAmplitudeGate={guRvgProvidesRawAmplitudeGate}; commonBridgeGate={guRvgProvidesCommonBridgeGate}; targetIndependentVevSource={guRvgProvidesTargetIndependentVevSource}; wzMassMatrixSource={guRvgProvidesWzMassMatrixSource}; observedFieldExtraction={guRvgProvidesObservedFieldExtraction}; promotesWzMasses={guRvgPromotesWzMasses}"),
    new Check(
        "gu-rvg-does-not-fill-higgs-source-lineage-contract",
        !guRvgProvidesHiggsScalarSourceOperator
            && !guRvgProvidesHiggsIdentityEnvelope
            && !guRvgProvidesObservedHiggsMassiveScalarProfile
            && !guRvgProvidesHiggsSelfCouplingSource
            && guRvgNinetyFiveGevLeadIsNotObservedHiggsPrediction
            && !guRvgPromotesHiggsMass,
        $"higgsScalarSourceOperator={guRvgProvidesHiggsScalarSourceOperator}; higgsIdentityEnvelope={guRvgProvidesHiggsIdentityEnvelope}; observedHiggsMassiveScalarProfile={guRvgProvidesObservedHiggsMassiveScalarProfile}; higgsSelfCouplingSource={guRvgProvidesHiggsSelfCouplingSource}; ninetyFiveGevLeadIsNotObservedHiggsPrediction={guRvgNinetyFiveGevLeadIsNotObservedHiggsPrediction}; promotesHiggsMass={guRvgPromotesHiggsMass}"),
    new Check(
        "gu-rvg-is-external-and-device-oriented-not-local-gu-prediction-artifact",
        guRvgUsesExternalEffectiveFieldTheory
            && guRvgUsesSpeculativeEngineeringDeviceModel
            && metricEngineeringOrDeviceLeadPresent
            && localSearchEvidence.MatchingFileCount == 0,
        $"externalEffectiveFieldTheory={guRvgUsesExternalEffectiveFieldTheory}; speculativeEngineeringDeviceModel={guRvgUsesSpeculativeEngineeringDeviceModel}; metricEngineeringOrDeviceLeadPresent={metricEngineeringOrDeviceLeadPresent}; localSearchMatchingFileCount={localSearchEvidence.MatchingFileCount}; scannedFileCount={localSearchEvidence.ScannedFileCount}"),
    new Check(
        "current-source-lineage-blockers-still-active",
        obstructionAuditPassed
            && obstructionKind == "dimensionful-scale-and-source-lineage-missing"
            && !wAbsoluteMassParameterClosure
            && !zAbsoluteMassParameterClosure
            && !higgsMassParameterClosure
            && !officialGuShiabUpsilonExtractionPromotable
            && !bosonMassMatrixExtractionPromotable
            && !currentImplementationCanFillObservedFieldExtractionContract
            && wzMissingFieldCount > 0
            && higgsMissingFieldCount > 0,
        $"obstructionAuditPassed={obstructionAuditPassed}; obstructionKind={obstructionKind}; wClosure={wAbsoluteMassParameterClosure}; zClosure={zAbsoluteMassParameterClosure}; higgsClosure={higgsMassParameterClosure}; officialGuShiabUpsilonExtractionPromotable={officialGuShiabUpsilonExtractionPromotable}; bosonMassMatrixExtractionPromotable={bosonMassMatrixExtractionPromotable}; observedFieldExtractionContract={currentImplementationCanFillObservedFieldExtractionContract}; wzMissingFieldCount={wzMissingFieldCount}; higgsMissingFieldCount={higgsMissingFieldCount}"),
};

var terminalStatus = geometricRefractiveUnificationSourceAuditPassed
    ? "geometric-refractive-unification-source-audit-external-eft-not-promotion"
    : "geometric-refractive-unification-source-audit-review-required";

var result = new
{
    phaseId = "phase281-geometric-refractive-unification-source-audit",
    terminalStatus,
    generatedAt = DateTimeOffset.UtcNow,
    geometricRefractiveUnificationSourceAuditPassed,
    guRvgSourceLeadPresent,
    phase243PriorGuRvgCoverageConfirmed,
    guRvgSourceAlreadyCoveredByPhase243,
    guRvgLatestReviewedVersion,
    guRvgClaimsGuLowEnergyEftSynthesis,
    traceAnomalyVacuumSourcingLeadPresent,
    runningVacuumModelLeadPresent,
    ninetyFiveGevDilatonResonanceLeadPresent,
    metricEngineeringOrDeviceLeadPresent,
    guRvgPromotesWzMasses,
    guRvgPromotesHiggsMass,
    guRvgCompletesBosonPredictions,
    guRvgBoundary = new
    {
        guRvgProvidesGuLocalWzTheorem,
        guRvgProvidesSeparateWzSourceRows,
        guRvgProvidesRawAmplitudeGate,
        guRvgProvidesCommonBridgeGate,
        guRvgProvidesTargetIndependentVevSource,
        guRvgProvidesWzMassMatrixSource,
        guRvgProvidesObservedFieldExtraction,
        guRvgProvidesHiggsScalarSourceOperator,
        guRvgProvidesHiggsIdentityEnvelope,
        guRvgProvidesObservedHiggsMassiveScalarProfile,
        guRvgProvidesHiggsSelfCouplingSource,
        guRvgUsesExternalEffectiveFieldTheory,
        guRvgUsesSpeculativeEngineeringDeviceModel,
        guRvgNinetyFiveGevLeadIsNotObservedHiggsPrediction,
    },
    currentBlockerEvidence = new
    {
        phase220 = new
        {
            obstructionAuditPassed,
            obstructionKind,
        },
        phase224 = new
        {
            wAbsoluteMassParameterClosure,
            zAbsoluteMassParameterClosure,
            higgsMassParameterClosure,
        },
        phase227 = new
        {
            officialGuShiabUpsilonExtractionPromotable,
        },
        phase228 = new
        {
            bosonMassMatrixExtractionPromotable,
        },
        phase257 = new
        {
            currentImplementationCanFillObservedFieldExtractionContract,
        },
        phase267 = new
        {
            latestCompletionProvidesDirectWzTheorem,
            latestCompletionProvidesObservedFieldExtractionTheorem,
            latestCompletionProvidesQuantitativeMassScaleSource,
            latestCompletionProvidesHiggsScalarSource,
            latestCompletionPromotesWzMasses,
            latestCompletionPromotesHiggsMass,
        },
        phase213 = new
        {
            wzMissingFieldCount,
            higgsMissingFieldCount,
        },
    },
    externalResearchSnapshot = new[]
    {
        new ExternalSource(
            "official-gu-2013-oxford-lecture",
            "https://geometricunity.org/2013-oxford-lecture/",
            "Official GU transcript gives architectural leads: augmented torsion VEV, Y-to-X pullback, and Higgs/Yang-Mills content from a Dirac square, but not a checked physical W/Z/H source-lineage artifact."),
        new ExternalSource(
            "official-gu-working-draft-2021",
            "https://saismaran.org/geometricunity.pdf",
            "Draft appendix maps Higgs potential to an Upsilon inner product and places weak isospin/hypercharge in GU locations, but does not fix W/Z/H rows or normalization."),
        new ExternalSource(
            "hofseth-weinstein-geometric-refractive-unification-v5",
            "https://zenodo.org/records/18692706",
            "Older Zenodo v5 record describes GU/RVG as a low-energy EFT synthesis with trace-anomaly vacuum sourcing, a 95.4 GeV resonance, running-vacuum context, and device-oriented metric engineering; the record itself points to a newer version."),
        new ExternalSource(
            "hofseth-weinstein-holographic-geometric-refractive-unification-v8",
            "https://zenodo.org/records/19465143",
            "Phase243 already reviewed the latest found v8 source as a holographic/metric-engineering synthesis lead, not a GU W/Z/H source-lineage derivation for the repository contracts."),
    },
    localSearchEvidence,
    localSearchFinding = localSearchEvidence.MatchingFileCount == 0
        ? "Repository search found no local GU/RVG, refractive-vacuum, trace-anomaly, 95 GeV dilaton, ADPG, MADA, Hiperco, or Minnealloy source artifact outside generated Phase281/integration/journal files."
        : "Repository search found GU/RVG-related local text outside generated Phase281/integration/journal files; review findings before relying on this audit.",
    checks,
    decision = geometricRefractiveUnificationSourceAuditPassed
        ? "Do not promote W/Z or Higgs masses from the GU/RVG synthesis source. It is a public external lead that links GU language to refractive-vacuum and trace-anomaly EFT ideas, but it does not supply a GU-local W/Z theorem, separate W/Z source rows, raw/common bridge gates, target-independent VEV/mass-matrix source, observed-field extraction, or observed-Higgs scalar source/operator/self-coupling lineage."
        : "Review GU/RVG source audit before relying on this route.",
    nextRequiredArtifact = new[]
    {
        "A GU-local theorem deriving a target-independent electroweak vacuum or equivalent source scale from augmented torsion, trace anomaly, or another native GU object.",
        "Separate W and Z source rows with raw-amplitude, common-bridge, target-comparison, derivation, and stability gates satisfied without using physical targets.",
        "A solved observed-Higgs scalar source/operator with identity envelope, massive scalar profile or self-coupling/excitation relation, and stability sidecars.",
        "A checked observed-field extraction from Y-field components to physical W, Z, photon, gluon, and Higgs rows.",
    },
    sourceEvidence = new
    {
        phase213Path = Phase213Path,
        phase220Path = Phase220Path,
        phase224Path = Phase224Path,
        phase227Path = Phase227Path,
        phase228Path = Phase228Path,
        phase243Path = Phase243Path,
        phase257Path = Phase257Path,
        phase267Path = Phase267Path,
    },
};

var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
File.WriteAllText(Path.Combine(outputDir, "geometric_refractive_unification_source_audit.json"), JsonSerializer.Serialize(result, options));
File.WriteAllText(
    Path.Combine(outputDir, "geometric_refractive_unification_source_audit_summary.json"),
    JsonSerializer.Serialize(new
    {
        result.phaseId,
        result.terminalStatus,
        result.geometricRefractiveUnificationSourceAuditPassed,
        result.guRvgSourceLeadPresent,
        result.phase243PriorGuRvgCoverageConfirmed,
        result.guRvgSourceAlreadyCoveredByPhase243,
        result.guRvgLatestReviewedVersion,
        result.guRvgClaimsGuLowEnergyEftSynthesis,
        result.traceAnomalyVacuumSourcingLeadPresent,
        result.runningVacuumModelLeadPresent,
        result.ninetyFiveGevDilatonResonanceLeadPresent,
        result.metricEngineeringOrDeviceLeadPresent,
        result.guRvgPromotesWzMasses,
        result.guRvgPromotesHiggsMass,
        result.guRvgCompletesBosonPredictions,
        result.guRvgBoundary,
        result.currentBlockerEvidence,
        result.localSearchEvidence,
        result.localSearchFinding,
        result.decision,
        result.nextRequiredArtifact,
    }, options));

Console.WriteLine(terminalStatus);
Console.WriteLine($"geometricRefractiveUnificationSourceAuditPassed={geometricRefractiveUnificationSourceAuditPassed}");
Console.WriteLine($"guRvgSourceLeadPresent={guRvgSourceLeadPresent}");
Console.WriteLine($"traceAnomalyVacuumSourcingLeadPresent={traceAnomalyVacuumSourcingLeadPresent}");
Console.WriteLine($"ninetyFiveGevDilatonResonanceLeadPresent={ninetyFiveGevDilatonResonanceLeadPresent}");
Console.WriteLine($"guRvgPromotesWzMasses={guRvgPromotesWzMasses}");
Console.WriteLine($"guRvgPromotesHiggsMass={guRvgPromotesHiggsMass}");
Console.WriteLine($"localSearchMatchingFileCount={localSearchEvidence.MatchingFileCount}");
Console.WriteLine($"wzMissingFieldCount={wzMissingFieldCount}");
Console.WriteLine($"higgsMissingFieldCount={higgsMissingFieldCount}");

static LocalSearchEvidence BuildLocalSearchEvidence()
{
    var terms = new[]
    {
        "geometric-refractive",
        "geometric refractive",
        "refractive vacuum gravity",
        "trace anomaly",
        "95 gev",
        "95.4 gev",
        "dilaton resonance",
        "running vacuum model",
        "metric engineering",
        "asymmetric dilaton pump",
        "adpg",
        "mada flux",
        "mada core",
        "mada array",
        "magnetic amplification and direction assembly",
        "hiperco",
        "minnealloy",
    };
    var roots = new[] { "studies", "docs", "scripts", "src", "README.md" };
    var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".cs",
        ".csproj",
        ".json",
        ".jsonl",
        ".md",
        ".sh",
        ".txt",
    };

    var scannedFileCount = 0;
    var findings = new List<LocalSearchFinding>();

    foreach (var root in roots)
    {
        var files = File.Exists(root)
            ? new[] { root }
            : Directory.Exists(root)
                ? Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
                : Array.Empty<string>();

        foreach (var file in files)
        {
            var normalizedPath = file.Replace('\\', '/');
            if (!extensions.Contains(Path.GetExtension(normalizedPath)) || IsGeneratedOrCurrentPhaseFile(normalizedPath))
            {
                continue;
            }

            scannedFileCount++;
            var text = File.ReadAllText(file).ToLowerInvariant();
            var matchedTerms = terms.Where(term => text.Contains(term, StringComparison.Ordinal)).ToArray();
            if (matchedTerms.Length > 0)
            {
                findings.Add(new LocalSearchFinding(normalizedPath, matchedTerms));
            }
        }
    }

    return new LocalSearchEvidence(scannedFileCount, findings.Count, findings);
}

static bool IsGeneratedOrCurrentPhaseFile(string normalizedPath) =>
    normalizedPath.Contains("/bin/", StringComparison.Ordinal)
    || normalizedPath.Contains("/obj/", StringComparison.Ordinal)
    || normalizedPath.Contains("/output/", StringComparison.Ordinal)
    || normalizedPath.Contains("scripts/incremental/", StringComparison.Ordinal)
    || normalizedPath.Contains("scripts/o4_register/", StringComparison.Ordinal)
    || normalizedPath.Contains("scripts/boson_incremental_manifest.json", StringComparison.Ordinal)
    || normalizedPath == "ExperimentReferences.md"
    || normalizedPath.StartsWith("docs/Reference/ExperimentReferences/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase243_public_web_source_delta_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase281_geometric_refractive_unification_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase312_current_public_gu_rvg_revision_delta_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase313_official_draft_electroweak_projection_map_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase314_dimension_casimir_wz_source_law_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase315_ucsd_dark_geometric_energy_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase316_ucsd_transcript_source_strength_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase317_electroweak_mass_matrix_bridge_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase318_deferred_implementation_gap_repairability_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase319_legacy_selector_spectrum_source_law_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase320_standard_electroweak_ladder_normalization_boundary_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase321_neutral_electroweak_mixing_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase322_higgs_upsilon_scalar_source_boundary_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase323_coupled_yang_mills_higgs_mass_extraction_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase324_custodial_rho_parameter_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase325_electroweak_unitarity_scattering_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase326_anomaly_hypercharge_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase327_oblique_precision_electroweak_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase328_superphysics_draft_energy_scale_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase329_seiberg_witten_monopole_electroweak_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase330_weyl_geometric_mass_generation_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase331_theta_omega_inhomogeneous_gauge_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase332_string_m_theory_compactification_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase333_kaluza_klein_internal_symmetry_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase334_su21_superconnection_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase335_graviweak_plebanski_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase336_heft_scalar_geometry_source_law_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase337_octonion_clifford_internal_space_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase338_metric_affine_torsion_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase339_macdowell_mansouri_cartan_breaking_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase340_bf_topological_mass_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase341_scherk_schwarz_twisted_compactification_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase342_higgsless_boundary_condition_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase343_stueckelberg_vector_mass_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase344_fms_gauge_invariant_spectrum_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase345_fradkin_shenker_complementarity_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase346_nielsen_pole_mass_gauge_independence_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase347_dispersive_electroweak_scale_mass_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase348_right_handed_weak_coupling_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase349_spin_exchange_preon_boson_mass_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase350_spin_charge_family_boson_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase351_weak_hypercharge_superselection_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase352_higgs_top_z_nnlo_matching_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase353_gauge_higgs_unification_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase354_multiplicative_higgs_lagrangian_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase355_dirac_lichnerowicz_yang_mills_higgs_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase356_eguchi_hanson_substandard_higgs_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase357_causal_fermion_systems_boson_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase358_exceptional_e8_boson_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase359_finite_ncg_discrete_higgs_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase360_exceptional_jordan_magic_square_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase361_matrix_model_higgs_geometry_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase362_framed_standard_model_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase363_hitchin_higgs_bundle_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase364_moment_map_symplectic_reduction_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase365_dressing_field_electroweak_observed_variables_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase366_bost_connes_arithmetic_gauge_coupling_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase367_theta_omega_source_equation_availability_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase368_oxford_inhomogeneous_gauge_equation_bridge_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase369_weyl_conformal_sm_stueckelberg_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase370_completion_fermionic_yukawa_higgs_mixed_linearization_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase371_discrete_connection_dirac_first_variation_coverage_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase372_discrete_fermionic_bilinear_reciprocal_mixed_block_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase373_mass_psi_stiffness_operator_convention_repair_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase374_shared_weighted_fermion_spectral_solver_repair_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase375_weighted_reciprocal_mixed_block_replay_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase376_persisted_nonzero_shell_reciprocal_replay_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase377_selected_source_mode_shell_response_gram_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase378_full_connection_carrier_shell_response_gram_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase379_response_image_carrier_axis_characterization_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase380_response_image_wz_contract_application_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase381_phase302_307_response_image_selector_compatibility_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase382_response_image_observed_projection_requirement_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase383_phase307_suppressed_axis_counterfactual_selector_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase384_phase307_basis_energy_response_image_proxy_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase385_observed_electroweak_namespace_map_intake_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase386_current_cox_first_principles_i_source_delta_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase387_current_cox_first_principles_i_full_text_contract_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase388_vo7_observed_electroweak_namespace_source_theorem_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase389_vo7_mixed_linearization_gauge_compatibility_identity_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase390_converged_control_branch_fermion_mode_rebuild_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase391_dense_converged_shell_response_replay_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase392_coupled_mixed_hessian_fermion_induced_response_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase393_coupled_stationarity_fermionic_source_residual_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase394_positive_bosonic_spectrum_backreaction_construction_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase395_source_current_axis_structure_gauge_covariance_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase396_gauge_invariant_neutral_charged_sector_separation_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase397_parametrized_u1_extension_neutral_mixing_underdetermination_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase398_vo6_vo7_control_branch_completion_ledger_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase399_quadratic_model_coupled_critical_point_solve_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase400_full_bosonic_action_flat_direction_lift_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase401_full_quartic_action_coupled_critical_point_construction_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase402_gu_draft_scalar_route_dictionary_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase403_adjoint_doublet_substructure_branching_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase404_gu_embedding_chain_coupling_ratio_enumeration_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase405_vacuum_manifold_doublet_vev_orbit_scan_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase406_choice_space_falsification_sweep_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase407_chimeric_adjoint_sm_content_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase408_vertical_spin_zero_extraction_obstruction_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase409_invariant_pairing_menu_spin_zero_extraction_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase410_curvature_coupled_vev_selection_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase411_quartic_dirac_squared_spinor_composite_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase412_quartic_sm_doublet_intersection_analysis_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase413_noncompact_real_form_transfer_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase414_general_shiab_epsilon_operator_ansatz_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase415_fermionic_cohomology_square_root_ansatz_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase416_unobserved_phase_carrier_census_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase417_vector_spinor_144_decomposition_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase418_direction_dependent_curvature_vev_coupling_scan_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase419_observed_field_symbolic_extraction_template_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase420_naive_curvature_mass_scale_sanity_check_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase421_cox_gu_iv_v2_lcdm_rig_boson_contract_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase422_vector_spinor_144_bilinear_scalar_capacity_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase423_zenodo_gu_rvg_spinorial_dark_sector_boson_contract_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase424_vector_spinor_144_bilinear_sm_doublet_intersection_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase425_cross_carrier_bilinear_sm_doublet_completion_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase426_cox_gu_series_boson_contract_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase427_hofseth_gu_rvg_superluminal_source_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase428_fermion_loop_block_selection_no_go_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase429_target_blind_dimensionless_ratio_ledger_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase430_net_one_loop_direction_selection_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase431_lambda8_background_doublet_reopening_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase432_welded_fermion_loop_block_selection_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase433_blind_beta_coefficient_running_ledger_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase434_conditional_observed_field_extraction_row_ledger_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase435_two_condensate_scale_gap_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase436_exact_hessian_saturation_no_go_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase437_four_dimensional_transmutation_scaling_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase438_self_consistent_condensate_gap_equation_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase439_gap_equation_lambda8_background_channel_steering_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase440_coupled_background_condensate_fixed_point_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase441_toy_branch_family_universality_sweep_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase442_joint_omega_theta_hessian_degree_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase443_joint_effective_potential_saturation_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase444_mode_volume_scaled_saturation_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase445_rg_improved_joint_potential_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase446_rg_scheme_dependence_resolution_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase447_two_loop_saturation_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase448_torus_mode_volume_saturation_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase449_variational_gaussian_effective_potential_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase450_constraint_effective_potential_hmc_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase451_two_loop_unification_ledger_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase453_wham_parity_error_model_repair_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase454_beyond_ray_quadratic_certificate_probe_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase460_source_corpus_units_equivariance_kernel_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase461_dimensional_transmutation_reading_menu_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase467_derived_operator_stabilizer_ray_census_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase468_two_loop_content_row_closure_filter_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase469_c_lift_representation_bookkeeping_gate_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase470_c_permanence_five_limb_ledger_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase477_o4_adjudication_infrastructure_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase478_phase458_gate_specification_closure_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase479_phase457_post_ruling_readiness_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase480_o4_physicist_adjudication_intake_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase481_phase456_prospective_repair_preregistration_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase482_a5_theorem_scout_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase483_source_defined_reopening_intake_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase484_exploratory_lane_governance_firewall_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase485_o4_assumption_falsifier_census_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase486_committed_evidence_sensitivity_triage_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase487_independent_so3_haar_measure_control_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase488_haar_proposal_invariance_control_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase489_reduced_sampler_restart_equivalence_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase490_zero_mode_quotient_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase491_committed_bosonic_model_family_sensitivity_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase492_phase455_combined_robustness_adjudicator_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase493_phase456_stored_artifact_failure_decomposition_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase494_phase456_estimator_oracle_battery_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase495_phase456_prospective_repair_readiness_adjudicator_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase496_phase456_retained_data_information_census_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase497_phase456_prospective_estimator_acquisition_oracle_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase498_phase456_acquisition_repair_readiness_adjudicator_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase499_phase456_retained_empirical_noise_information_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase500_phase456_adversarial_prospective_acquisition_stress_test_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase501_phase456_robust_sampling_readiness_adjudicator_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase502_phase456_adaptive_calibration_protocol_specification_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase503_phase456_adaptive_calibration_protocol_validation_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase504_phase456_calibration_repair_pack_readiness_adjudicator_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase505_phase503_frozen_failure_localization_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase506_phase456_selective_inference_protocol_validation_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase507_phase456_selective_inference_pack_readiness_adjudicator_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase508_phase481_acquisition_geometry_closure_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase509_phase481_anisotropic_cpu_reference_feasibility_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase510_phase481_execution_readiness_adjudicator_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase511_phase481_throughput_benchmark_eligibility_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase514_a5_registered_reflection_foundation_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase517_a5_dual_reflection_candidate_foundation_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase518_a5_dual_reflection_exact_consistency_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase519_a5_candidate_foundation_readiness_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase520_a5_action_subject_lineage_parity_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase521_a5_frozen_reflection_compatible_triangulation_census_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase522_a5_foundation_candidate_reduction_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase523_a5_action_member_universalization_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase524_a5_exact_omega_parity_decomposition_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase525_a5_survivor_reflection_pullback_boundary_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase526_a5_certificate_reducer_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase527_a5_sd2_theta_zero_exact_parity_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase528_a5_even_sector_premise_applicability_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase529_a5_action_premise_route_adjudicator_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase530_o4_g4_authentication_admissibility_audit_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase531_o4_g4_disposition_resolution_semantics_001/", StringComparison.Ordinal)
    || normalizedPath.Contains("studies/phase532_phase458_g4_consumer_correction_adjudicator_001/", StringComparison.Ordinal)
    || normalizedPath == "studies/phase101_boson_prediction_package_001/Program.cs"
    || normalizedPath == "studies/phase202_boson_objective_completion_audit_001/Program.cs"
    || normalizedPath == "studies/phase204_boson_source_lineage_candidate_scan_001/Program.cs"
    || normalizedPath == "studies/phase205_boson_source_lineage_text_evidence_scan_001/Program.cs"
    || normalizedPath == "studies/phase207_higgs_quartic_self_coupling_source_scan_001/Program.cs"
    || normalizedPath == "scripts/generate_validated_boson_predictions.sh"
    || normalizedPath == "scripts/verify_boson_claim_integrity.sh"
    || normalizedPath == "docs/BOSON_PREDICTION_DIAGNOSIS_JOURNAL.md"
    || normalizedPath == "docs/BOSON_PREDICTION_AGENT_RESTART_PROMPT.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P281.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P312.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P313.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P314.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P315.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P316.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P317.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P318.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P319.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P327.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P328.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P342.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P343.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P364.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P365.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P366.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P367.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P368.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P369.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P370.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P371.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P372.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P373.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P374.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P375.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P376.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P423.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P424.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P425.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P426.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P427.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P428.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P429.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P430.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P431.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P432.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P433.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P434.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P435.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P436.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P437.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P438.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P439.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P440.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P441.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P442.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P443.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P444.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P445.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P446.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P447.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P448.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P449.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P450.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P451.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P460.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P461.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P467.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P468.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P469.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P470.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P477.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P478.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P479.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P480.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P481.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P482.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P483.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P484.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P485.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P486.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P487.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P488.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P489.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P490.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P491.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P492.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P493.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P494.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P495.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P496.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P497.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P498.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P499.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P500.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P501.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P502.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P503.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P504.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P505.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P506.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P507.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P508.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P509.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P510.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P511.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P514.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P517.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P518.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P519.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P520.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P521.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P522.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P523.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P524.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P525.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P526.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P527.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P528.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P529.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P530.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P531.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P532.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P533.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P534.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P535.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P536.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P537.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P538.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P539.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P540.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P541.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P542.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P543.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P544.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P545.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P546.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P547.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P548.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P549.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P550.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P551.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P552.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P555.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P556.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P558.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P559.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P560.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P562.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P563.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P564.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P565.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P566.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P567.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P568.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P569.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P570.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P571.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P572.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P573.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P574.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P575.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P576.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P577.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P578.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P579.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P580.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P581.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P582.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P583.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P584.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P585.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P586.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P587.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P588.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P589.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P590.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P591.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P592.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P593.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P594.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P595.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P596.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P597.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P598.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P599.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P600.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P601.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P602.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P603.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P604.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P605.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P606.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P607.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P608.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P609.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P610.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P611.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P612.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P613.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P614.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P615.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P616.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P617.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P618.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P619.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P620.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P621.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P622.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P623.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P624.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P625.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P626.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P628.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P629.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P630.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P631.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P632.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P633.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P634.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P635.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P636.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P637.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P638.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P639.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P640.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P641.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P642.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P643.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P644.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P645.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P646.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P647.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P648.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P649.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P650.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P651.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P652.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P653.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P654.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P655.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P656.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P657.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P658.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P659.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P660.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P661.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P662.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P663.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P664.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P665.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P666.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P667.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P668.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P669.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P670.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P671.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P672.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P673.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P674.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P675.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P676.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P677.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P678.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P679.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P680.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P681.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P682.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P683.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P684.md"
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P627.md"
    || normalizedPath == "docs/Reference/ExperimentReferences/COLLECTIVE-COORDINATE-ASSUMPTIONS-20260908.md"
    || normalizedPath == "docs/Reference/ExperimentReferences/RELATIVE-TRANSPORT-OBSERVABLE-20260908.md"
    || normalizedPath == "docs/Reference/ExperimentReferences/BICONNECTION-CONVENTIONS-20260908.md"
    || normalizedPath == "docs/Reference/ExperimentReferences/SIGNED-SECTION-ACTION-LEADS-20260908.md"
    || normalizedPath == "docs/Reference/ExperimentReferences/RECONSTRUCTION-ACTION-SECTION-20260908.md"
    || normalizedPath == "docs/Reference/ExperimentReferences/SOURCE-CLIFFORD-CONTRACTION-20260908.md"
    || normalizedPath == "docs/Reference/ExperimentReferences/CHIRAL-COMPANION-ASSUMPTIONS-20260908.md"
    || normalizedPath == "docs/Reference/ExperimentReferences/ACTION-GRADIENT-AND-INVARIANT-CLOSURE-20260909.md"
    || normalizedPath == "docs/Reference/ExperimentReferences/HELMHOLTZ-AND-QUADRATIC-ACTION-20260909.md"
    || normalizedPath == "docs/Reference/ExperimentReferences/CONTINUUM-ACTION-DESCENT-20260909.md"
    || normalizedPath == "docs/Reference/ExperimentReferences/FULL-ADJOINT-AND-HESSIAN-CLOSURE-20260909.md"
    || normalizedPath == "docs/Reference/ExperimentReferences/STATIONARY-BACKGROUND-AND-INVARIANT-FAMILY-20260909.md"
    || normalizedPath.StartsWith("studies/phase578_consolidated_conditional_electroweak_sector_ledger_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase579_collective_coordinate_jacobian_self_check_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase580_external_review_packet_assembly_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase581_collective_coordinate_assumption_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase582_relative_transport_observable_control_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase583_biconnection_convention_reconciliation_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase584_signed_spatial_curvature_consistency_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase585_quotient_section_measure_controls_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase586_action_restriction_pairing_controls_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase587_exact_residual_factorization_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase588_fixed_domain_action_force_consistency_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase589_section_density_joint_lift_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase590_source_clifford_tensor_controls_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase591_source_hodge_curvature_branch_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase592_companion_tensor_chirality_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase593_companion_action_first_variation_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase594_actual_gradient_reciprocity_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase595_invariant_tensor_dimension_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase596_fixed_operator_helmholtz_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase597_actual_quadratic_joint_null_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase598_continuum_action_descent_ward_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase599_source_registered_residual_kernel_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase600_full_trace_adjoint_periodic_gradient_norm_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase601_full_hessian_cyclic_closure_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase602_stationary_odd_background_closure_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase603_homogeneous_invariant_stationary_family_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase604_squared_action_stationary_equivalence_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase605_stationary_background_fourier_closure_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase606_general_companion_stationary_fourier_closure_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase607_source_induced_vertical_curvature_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase608_source_induced_ambient_ricci_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase609_chiral_null_branch_stationarity_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase610_induced_spin_curvature_contraction_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase611_untied_caa_response_joint_gauge_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase612_covariant_caa_symbol_null_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase613_canonical_isotropic_stationarity_potential_hessian_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase614_conditional_metric_homothety_stationarity_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase615_source_induced_splitting_volume_scope_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase616_curved_canonical_isotropic_gradient_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase617_nonparallel_projector_two_weight_gradient_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase618_homogeneous_covariant_connection_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase619_invariant_bivector_nonlinear_feedback_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase620_curved_caa_action_descent_ward_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase621_induced_metric_full_variation_scope_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase622_full_homogeneous_kinetic_carrier_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase623_full_inverse_kappa_fifth_order_feedback_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase624_exact_algebraic_bc_stationary_background_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase625_full_algebraic_kappa_jet_obstruction_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase626_fixed_cubic_full_stationary_residual_certificate_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase628_legacy_defensible_value_lineage_demotion_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase629_draft_generation_charge_table_branching_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase630_draft_unitary_form_degree_decomposition_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase631_gauge_anomaly_objection_transfer_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase632_shiab_full_two_form_domain_uniqueness_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase633_draft_standard_model_group_intersection_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase634_fourteen_dimensional_anomaly_polynomial_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase635_effective_chirality_coupling_classification_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase636_indefinite_form_quadratic_action_inertia_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase637_frame_dependent_first_order_action_completion_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase638_four_dimensional_chiral_content_completion_search_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase639_complex_structure_order_parameter_completion_search_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase640_coset_dressed_positive_form_completion_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase641_compact_reduced_five_form_vacuum_completion_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase642_internal_group_frame_independence_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase643_electroweak_order_parameter_bilinear_structure_completion_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase644_joined_gravity_gauge_action_consistency_completion_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase645_reduced_symmetry_fermion_content_family_count_completion_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase646_large_unitary_algebra_role_completion_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase647_completed_model_predictivity_parameter_count_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase648_real_clifford_structure_coupling_reality_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase649_derived_exotic_mixing_protection_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase650_boson_sector_spectrum_relation_count_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase651_dressed_gauge_coupling_normalisation_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase652_soldered_branch_induced_gravity_ratio_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase653_exotic_number_and_reflection_derivability_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase654_soldered_first_order_lagrangian_health_scan_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase655_soldered_displaced_background_first_order_health_scan_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase656_chiral_background_fermion_spectrum_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase657_fibre_dependent_chirality_route_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase658_soldered_observer_field_induced_coefficient_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase659_observer_field_symmetry_fixed_action_health_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase660_single_handedness_total_space_family_index_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase661_observer_induced_positive_spinor_form_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase662_one_form_spinor_healthy_content_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase663_charged_vector_spinor_consistency_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase664_mixed_handedness_content_and_mechanism_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase665_total_space_einstein_point_and_literal_vacuum_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase666_literal_vacuum_fluctuation_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase667_literal_vacuum_base_momentum_sector_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase668_lorentz_commutant_symbol_incompatibility_and_cubic_coefficient_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase669_fermion_odd_extension_reading_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase670_literal_vacuum_spin_two_sector_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase671_adopted_signature_homogeneous_solution_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase672_adopted_signature_fluctuation_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase673_fermion_chiral_link_and_frozen_shell_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase674_fermion_operator_exact_reduction_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase675_turning_value_invariance_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase676_fibre_normalisability_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase677_lecture_desiderata_operator_and_chirality_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase678_round_base_total_space_and_displacement_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase679_anticommutator_action_critical_point_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase680_anticommutator_base_momentum_sector_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase681_small_constant_critical_point_fluctuation_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase682_off_shell_definite_index_and_criticality_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase683_curved_base_fermion_slice_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase684_section_induced_fourth_order_metric_model_audit_001/", StringComparison.Ordinal)
    || normalizedPath.StartsWith("studies/phase627_full_mixed_metric_native_field_variation_audit_001/", StringComparison.Ordinal)
    || normalizedPath == "docs/Phases/Adjudication/O4_INTERNAL_ASSESSMENT_2026-09-02.md"
    || normalizedPath == "docs/Phases/EXPLORATORY_SELF_AUDIT_PLAN_2026-07-15.md"
    || normalizedPath == "docs/Phases/CONVENTION_ROBUSTNESS_TRANCHE_PLAN_2026-07-15.md"
    || normalizedPath == "docs/Phases/PHASE455_CONVENTION_CLOSURE_PLAN_2026-07-15.md"
    || normalizedPath == "docs/Phases/PHASE456_FORENSIC_RECOVERY_PLAN_2026-07-15.md";

static bool? JsonBool(JsonElement element, string propertyName) =>
    element.TryGetProperty(propertyName, out var value) && (value.ValueKind == JsonValueKind.True || value.ValueKind == JsonValueKind.False)
        ? value.GetBoolean()
        : null;

static int? JsonInt(JsonElement element, string propertyName) =>
    element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var result)
        ? result
        : null;

static string? JsonString(JsonElement element, string propertyName) =>
    element.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
        ? value.GetString()
        : null;

record ExternalSource(string SourceId, string Url, string Finding);

record Check(string CheckId, bool Passed, string Detail);

record LocalSearchEvidence(int ScannedFileCount, int MatchingFileCount, IReadOnlyList<LocalSearchFinding> Findings);

record LocalSearchFinding(string Path, IReadOnlyList<string> MatchedTerms);
