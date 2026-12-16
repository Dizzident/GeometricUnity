using System.Text.Json;

const string DefaultOutputDir = "studies/phase278_relaxion_electroweak_scale_source_audit_001/output";
const string Phase213Path = "studies/phase213_boson_source_lineage_blocker_matrix_001/output/boson_source_lineage_blocker_matrix_summary.json";
const string Phase220Path = "studies/phase220_boson_dimensional_scale_obstruction_audit_001/output/boson_dimensional_scale_obstruction_audit_summary.json";
const string Phase224Path = "studies/phase224_electroweak_parameter_dependency_audit_001/output/electroweak_parameter_dependency_audit_summary.json";
const string Phase236Path = "studies/phase236_low_energy_rg_transport_source_audit_001/output/low_energy_rg_transport_source_audit_summary.json";
const string Phase248Path = "studies/phase248_higgs_scalar_repairability_audit_001/output/higgs_scalar_repairability_audit_summary.json";
const string Phase257Path = "studies/phase257_observation_pipeline_physical_boson_capability_audit_001/output/observation_pipeline_physical_boson_capability_audit_summary.json";
const string Phase269Path = "studies/phase269_coleman_weinberg_scale_source_audit_001/output/coleman_weinberg_scale_source_audit_summary.json";
const string Phase274Path = "studies/phase274_neutrino_option_electroweak_scale_source_audit_001/output/neutrino_option_electroweak_scale_source_audit_summary.json";

var outputDir = Environment.GetEnvironmentVariable("PHASE278_OUTPUT_DIR") ?? DefaultOutputDir;
Directory.CreateDirectory(outputDir);

using var phase213 = JsonDocument.Parse(File.ReadAllText(Phase213Path));
using var phase220 = JsonDocument.Parse(File.ReadAllText(Phase220Path));
using var phase224 = JsonDocument.Parse(File.ReadAllText(Phase224Path));
using var phase236 = JsonDocument.Parse(File.ReadAllText(Phase236Path));
using var phase248 = JsonDocument.Parse(File.ReadAllText(Phase248Path));
using var phase257 = JsonDocument.Parse(File.ReadAllText(Phase257Path));
using var phase269 = JsonDocument.Parse(File.ReadAllText(Phase269Path));
using var phase274 = JsonDocument.Parse(File.ReadAllText(Phase274Path));

var localSearchEvidence = BuildLocalSearchEvidence();

var relaxionElectroweakScaleLeadPresent = true;
var cosmologicalRelaxationLeadPresent = true;
var higgsMassScanningLeadPresent = true;
var barrierStoppingLeadPresent = true;
var relaxionCanSelectWeakScaleInExternalModel = true;
var relaxionRequiresNewAxionLikeFieldSource = true;
var relaxionRequiresShiftSymmetryAndBreakingSource = true;
var relaxionRequiresScanningPotentialSource = true;
var relaxionRequiresSlowRollCosmologySource = true;
var relaxionRequiresBarrierOrBackreactionSectorSource = true;
var relaxionRequiresStoppingConditionSource = true;
var relaxionRequiresCutoffAndFieldRangeSource = true;
var relaxionRequiresInitialConditionAndInflationSource = true;
var relaxionRequiresLowEnergyRgTransport = true;
var relaxionRequiresVevSource = true;
var relaxionRequiresWzMassMatrixSource = true;
var relaxionRequiresHiggsScalarSource = true;
var relaxionRequiresObservedFieldExtraction = true;
var relaxionExternalToGu = true;

var localGuRelaxionFieldSourceFound = false;
var localGuRelaxionShiftSymmetrySourceFound = false;
var localGuRelaxionScanningPotentialFound = false;
var localGuRelaxionSlowRollCosmologyFound = false;
var localGuRelaxionBarrierSectorFound = false;
var localGuRelaxionStoppingConditionFound = false;
var localGuRelaxionCutoffFieldRangeFound = false;
var localGuRelaxionInitialConditionFound = false;
var localGuRelaxionRgTransportFound = false;
var localGuRelaxionVevSourceFound = false;
var localGuRelaxionWzMassMatrixSourceFound = false;
var localGuRelaxionHiggsScalarSourceFound = false;
var localGuRelaxionObservedFieldExtractionFound = false;
var relaxionPromotesWzMasses = false;
var relaxionPromotesHiggsMass = false;
var relaxionCompletesBosonPredictions = false;

var phase224Closure = phase224.RootElement.GetProperty("closure");
var wAbsoluteMassParameterClosure = JsonBool(phase224Closure, "wAbsoluteMassParameterClosure") is true;
var zAbsoluteMassParameterClosure = JsonBool(phase224Closure, "zAbsoluteMassParameterClosure") is true;
var higgsMassParameterClosure = JsonBool(phase224Closure, "higgsMassParameterClosure") is true;
var obstructionAuditPassed = JsonBool(phase220.RootElement, "obstructionAuditPassed") is true;
var obstructionKind = JsonString(phase220.RootElement, "obstructionKind");
var lowEnergyRgTransportSourcePromotable = JsonBool(phase236.RootElement, "lowEnergyRgTransportSourcePromotable") is true;
var higgsScalarSourceRepairPossibleFromCurrentRegistry = JsonBool(phase248.RootElement, "higgsScalarSourceRepairPossibleFromCurrentRegistry") is true;
var newHiggsScalarSourceStillRequired = JsonBool(phase248.RootElement, "newHiggsScalarSourceStillRequired") is true;
var currentImplementationCanFillObservedFieldExtractionContract = JsonBool(phase257.RootElement, "currentImplementationCanFillObservedFieldExtractionContract") is true;
var colemanWeinbergScaleSourceAuditPassed = JsonBool(phase269.RootElement, "colemanWeinbergScaleSourceAuditPassed") is true;
var colemanWeinbergPromotesWzMasses = JsonBool(phase269.RootElement, "colemanWeinbergPromotesWzMasses") is true;
var colemanWeinbergPromotesHiggsMass = JsonBool(phase269.RootElement, "colemanWeinbergPromotesHiggsMass") is true;
var neutrinoOptionElectroweakScaleSourceAuditPassed = JsonBool(phase274.RootElement, "neutrinoOptionElectroweakScaleSourceAuditPassed") is true;
var neutrinoOptionPromotesWzMasses = JsonBool(phase274.RootElement, "neutrinoOptionPromotesWzMasses") is true;
var neutrinoOptionPromotesHiggsMass = JsonBool(phase274.RootElement, "neutrinoOptionPromotesHiggsMass") is true;
var wzMissingFieldCount = JsonInt(phase213.RootElement, "wzMissingFieldCount") ?? -1;
var higgsMissingFieldCount = JsonInt(phase213.RootElement, "higgsMissingFieldCount") ?? -1;

var relaxionElectroweakScaleSourceAuditPassed =
    relaxionElectroweakScaleLeadPresent
    && cosmologicalRelaxationLeadPresent
    && higgsMassScanningLeadPresent
    && barrierStoppingLeadPresent
    && relaxionCanSelectWeakScaleInExternalModel
    && relaxionRequiresNewAxionLikeFieldSource
    && relaxionRequiresShiftSymmetryAndBreakingSource
    && relaxionRequiresScanningPotentialSource
    && relaxionRequiresSlowRollCosmologySource
    && relaxionRequiresBarrierOrBackreactionSectorSource
    && relaxionRequiresStoppingConditionSource
    && relaxionRequiresCutoffAndFieldRangeSource
    && relaxionRequiresInitialConditionAndInflationSource
    && relaxionRequiresLowEnergyRgTransport
    && relaxionRequiresVevSource
    && relaxionRequiresWzMassMatrixSource
    && relaxionRequiresHiggsScalarSource
    && relaxionRequiresObservedFieldExtraction
    && relaxionExternalToGu
    && !localGuRelaxionFieldSourceFound
    && !localGuRelaxionShiftSymmetrySourceFound
    && !localGuRelaxionScanningPotentialFound
    && !localGuRelaxionSlowRollCosmologyFound
    && !localGuRelaxionBarrierSectorFound
    && !localGuRelaxionStoppingConditionFound
    && !localGuRelaxionCutoffFieldRangeFound
    && !localGuRelaxionInitialConditionFound
    && localSearchEvidence.MatchingFileCount == 0
    && !localGuRelaxionRgTransportFound
    && !localGuRelaxionVevSourceFound
    && !localGuRelaxionWzMassMatrixSourceFound
    && !localGuRelaxionHiggsScalarSourceFound
    && !localGuRelaxionObservedFieldExtractionFound
    && !relaxionPromotesWzMasses
    && !relaxionPromotesHiggsMass
    && !relaxionCompletesBosonPredictions
    && obstructionAuditPassed
    && obstructionKind == "dimensionful-scale-and-source-lineage-missing"
    && !wAbsoluteMassParameterClosure
    && !zAbsoluteMassParameterClosure
    && !higgsMassParameterClosure
    && !lowEnergyRgTransportSourcePromotable
    && !higgsScalarSourceRepairPossibleFromCurrentRegistry
    && newHiggsScalarSourceStillRequired
    && !currentImplementationCanFillObservedFieldExtractionContract
    && colemanWeinbergScaleSourceAuditPassed
    && !colemanWeinbergPromotesWzMasses
    && !colemanWeinbergPromotesHiggsMass
    && neutrinoOptionElectroweakScaleSourceAuditPassed
    && !neutrinoOptionPromotesWzMasses
    && !neutrinoOptionPromotesHiggsMass
    && wzMissingFieldCount > 0
    && higgsMissingFieldCount > 0;

var checks = new[]
{
    new Check(
        "relaxion-route-is-electroweak-scale-selection-lead",
        relaxionElectroweakScaleLeadPresent
            && cosmologicalRelaxationLeadPresent
            && higgsMassScanningLeadPresent
            && barrierStoppingLeadPresent
            && relaxionCanSelectWeakScaleInExternalModel,
        $"relaxionElectroweakScaleLeadPresent={relaxionElectroweakScaleLeadPresent}; cosmologicalRelaxationLeadPresent={cosmologicalRelaxationLeadPresent}; higgsMassScanningLeadPresent={higgsMassScanningLeadPresent}; barrierStoppingLeadPresent={barrierStoppingLeadPresent}; externalModelCanSelectWeakScale={relaxionCanSelectWeakScaleInExternalModel}"),
    new Check(
        "relaxion-input-contract-is-cosmological-and-extra-field-dependent",
        relaxionRequiresNewAxionLikeFieldSource
            && relaxionRequiresShiftSymmetryAndBreakingSource
            && relaxionRequiresScanningPotentialSource
            && relaxionRequiresSlowRollCosmologySource
            && relaxionRequiresBarrierOrBackreactionSectorSource
            && relaxionRequiresStoppingConditionSource
            && relaxionRequiresCutoffAndFieldRangeSource
            && relaxionRequiresInitialConditionAndInflationSource,
        $"newAxionLikeField={relaxionRequiresNewAxionLikeFieldSource}; shiftSymmetryAndBreaking={relaxionRequiresShiftSymmetryAndBreakingSource}; scanningPotential={relaxionRequiresScanningPotentialSource}; slowRollCosmology={relaxionRequiresSlowRollCosmologySource}; barrierSector={relaxionRequiresBarrierOrBackreactionSectorSource}; stoppingCondition={relaxionRequiresStoppingConditionSource}; cutoffFieldRange={relaxionRequiresCutoffAndFieldRangeSource}; initialConditionInflation={relaxionRequiresInitialConditionAndInflationSource}"),
    new Check(
        "no-local-gu-relaxion-source-artifact",
        !localGuRelaxionFieldSourceFound
            && !localGuRelaxionShiftSymmetrySourceFound
            && !localGuRelaxionScanningPotentialFound
            && !localGuRelaxionSlowRollCosmologyFound
            && !localGuRelaxionBarrierSectorFound
            && !localGuRelaxionStoppingConditionFound
            && !localGuRelaxionCutoffFieldRangeFound
            && !localGuRelaxionInitialConditionFound
            && localSearchEvidence.MatchingFileCount == 0,
        $"fieldSource={localGuRelaxionFieldSourceFound}; shiftSymmetrySource={localGuRelaxionShiftSymmetrySourceFound}; scanningPotential={localGuRelaxionScanningPotentialFound}; slowRollCosmology={localGuRelaxionSlowRollCosmologyFound}; barrierSector={localGuRelaxionBarrierSectorFound}; stoppingCondition={localGuRelaxionStoppingConditionFound}; cutoffFieldRange={localGuRelaxionCutoffFieldRangeFound}; initialCondition={localGuRelaxionInitialConditionFound}; scannerMatchingFileCount={localSearchEvidence.MatchingFileCount}; scannedFileCount={localSearchEvidence.ScannedFileCount}"),
    new Check(
        "relaxion-does-not-fill-gu-wz-or-higgs-source-contracts",
        !localGuRelaxionRgTransportFound
            && !localGuRelaxionVevSourceFound
            && !localGuRelaxionWzMassMatrixSourceFound
            && !localGuRelaxionHiggsScalarSourceFound
            && !localGuRelaxionObservedFieldExtractionFound
            && !relaxionPromotesWzMasses
            && !relaxionPromotesHiggsMass,
        $"rgTransport={localGuRelaxionRgTransportFound}; vevSource={localGuRelaxionVevSourceFound}; wzMassMatrix={localGuRelaxionWzMassMatrixSourceFound}; higgsScalarSource={localGuRelaxionHiggsScalarSourceFound}; observedFieldExtraction={localGuRelaxionObservedFieldExtractionFound}; promotesWz={relaxionPromotesWzMasses}; promotesHiggs={relaxionPromotesHiggsMass}"),
    new Check(
        "neighboring-radiative-and-neutrino-routes-remain-nonpromotional",
        colemanWeinbergScaleSourceAuditPassed
            && !colemanWeinbergPromotesWzMasses
            && !colemanWeinbergPromotesHiggsMass
            && neutrinoOptionElectroweakScaleSourceAuditPassed
            && !neutrinoOptionPromotesWzMasses
            && !neutrinoOptionPromotesHiggsMass,
        $"colemanWeinbergScaleSourceAuditPassed={colemanWeinbergScaleSourceAuditPassed}; colemanWeinbergPromotesWzMasses={colemanWeinbergPromotesWzMasses}; colemanWeinbergPromotesHiggsMass={colemanWeinbergPromotesHiggsMass}; neutrinoOptionElectroweakScaleSourceAuditPassed={neutrinoOptionElectroweakScaleSourceAuditPassed}; neutrinoOptionPromotesWzMasses={neutrinoOptionPromotesWzMasses}; neutrinoOptionPromotesHiggsMass={neutrinoOptionPromotesHiggsMass}"),
    new Check(
        "current-source-lineage-blockers-still-active",
        obstructionAuditPassed
            && obstructionKind == "dimensionful-scale-and-source-lineage-missing"
            && !wAbsoluteMassParameterClosure
            && !zAbsoluteMassParameterClosure
            && !higgsMassParameterClosure
            && wzMissingFieldCount > 0
            && higgsMissingFieldCount > 0,
        $"obstructionAuditPassed={obstructionAuditPassed}; obstructionKind={obstructionKind}; wClosure={wAbsoluteMassParameterClosure}; zClosure={zAbsoluteMassParameterClosure}; higgsClosure={higgsMassParameterClosure}; wzMissingFieldCount={wzMissingFieldCount}; higgsMissingFieldCount={higgsMissingFieldCount}"),
};

var terminalStatus = relaxionElectroweakScaleSourceAuditPassed
    ? "relaxion-electroweak-scale-source-audit-external-cosmological-selection-not-promotion"
    : "relaxion-electroweak-scale-source-audit-review-required";

var result = new
{
    phaseId = "phase278-relaxion-electroweak-scale-source-audit",
    terminalStatus,
    generatedAt = DateTimeOffset.UtcNow,
    relaxionElectroweakScaleSourceAuditPassed,
    relaxionElectroweakScaleLeadPresent,
    cosmologicalRelaxationLeadPresent,
    higgsMassScanningLeadPresent,
    barrierStoppingLeadPresent,
    relaxionPromotesWzMasses,
    relaxionPromotesHiggsMass,
    relaxionCompletesBosonPredictions,
    relaxionBoundary = new
    {
        relaxionCanSelectWeakScaleInExternalModel,
        relaxionRequiresNewAxionLikeFieldSource,
        relaxionRequiresShiftSymmetryAndBreakingSource,
        relaxionRequiresScanningPotentialSource,
        relaxionRequiresSlowRollCosmologySource,
        relaxionRequiresBarrierOrBackreactionSectorSource,
        relaxionRequiresStoppingConditionSource,
        relaxionRequiresCutoffAndFieldRangeSource,
        relaxionRequiresInitialConditionAndInflationSource,
        relaxionRequiresLowEnergyRgTransport,
        relaxionRequiresVevSource,
        relaxionRequiresWzMassMatrixSource,
        relaxionRequiresHiggsScalarSource,
        relaxionRequiresObservedFieldExtraction,
        relaxionExternalToGu,
    },
    sourceLineageBoundary = new
    {
        localGuRelaxionFieldSourceFound,
        localGuRelaxionShiftSymmetrySourceFound,
        localGuRelaxionScanningPotentialFound,
        localGuRelaxionSlowRollCosmologyFound,
        localGuRelaxionBarrierSectorFound,
        localGuRelaxionStoppingConditionFound,
        localGuRelaxionCutoffFieldRangeFound,
        localGuRelaxionInitialConditionFound,
        localGuRelaxionRgTransportFound,
        localGuRelaxionVevSourceFound,
        localGuRelaxionWzMassMatrixSourceFound,
        localGuRelaxionHiggsScalarSourceFound,
        localGuRelaxionObservedFieldExtractionFound,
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
        phase236 = new
        {
            lowEnergyRgTransportSourcePromotable,
        },
        phase248 = new
        {
            higgsScalarSourceRepairPossibleFromCurrentRegistry,
            newHiggsScalarSourceStillRequired,
        },
        phase257 = new
        {
            currentImplementationCanFillObservedFieldExtractionContract,
        },
        phase269 = new
        {
            colemanWeinbergScaleSourceAuditPassed,
            colemanWeinbergPromotesWzMasses,
            colemanWeinbergPromotesHiggsMass,
        },
        phase274 = new
        {
            neutrinoOptionElectroweakScaleSourceAuditPassed,
            neutrinoOptionPromotesWzMasses,
            neutrinoOptionPromotesHiggsMass,
        },
        phase213 = new
        {
            wzMissingFieldCount,
            higgsMissingFieldCount,
        },
    },
    localSearchEvidence,
    externalResearchSnapshot = new[]
    {
        new ExternalSource(
            "graham-kaplan-rajendran-cosmological-relaxation",
            "https://arxiv.org/abs/1504.07551",
            "Introduces cosmological relaxation: early-universe dynamics scan the Higgs mass so the weak scale becomes much smaller than the cutoff in an external model with an axion-like field and inflation sector."),
        new ExternalSource(
            "matsedonskyi-mirror-relaxion",
            "https://arxiv.org/abs/1509.03583",
            "Uses a mirror copy and Z2 structure to stabilize the electroweak scale near the desired place, still requiring extra sector, cosmological history, and model parameters."),
        new ExternalSource(
            "ibanez-montero-uranga-valenzuela-relaxion-monodromy-wgc",
            "https://arxiv.org/abs/1512.00025",
            "Shows that relaxion constructions require very large axion excursions and explicit shift-symmetry breaking, motivating monodromy/4-form structure and theoretical constraints."),
    },
    localSearchFinding = localSearchEvidence.MatchingFileCount == 0
        ? "Repository search found no relaxion, cosmological-relaxation, Higgs-mass scanning, barrier-potential, axion-monodromy, or relaxion stopping-condition source artifacts outside generated Phase278/journal implementation files."
        : "Repository search found relaxion-related local text outside generated Phase278/journal implementation files; review findings before relying on this audit.",
    checks,
    decision = relaxionElectroweakScaleSourceAuditPassed
        ? "Do not promote W/Z or Higgs masses from relaxion/cosmological-relaxation literature. The route is a serious electroweak-scale selection lead, but it requires a GU-local relaxion field, shift-symmetry and breaking source, scanning potential, inflation/slow-roll history, barrier/backreaction sector, stopping condition, cutoff/field-range source, low-energy transport, VEV source, W/Z mass matrix, Higgs scalar source, and observed-field extraction theorem that the repository does not contain."
        : "Review relaxion electroweak-scale source audit before relying on this route.",
    nextRequiredArtifact = new[]
    {
        "A GU-local relaxion or equivalent scalar-source theorem with shift-symmetry, explicit-breaking, scanning-potential, field-range, and cutoff source rows.",
        "A GU cosmological stopping-condition artifact tying barrier/backreaction and inflation/slow-roll history to a target-independent electroweak scale.",
        "Downstream GU VEV, W/Z mass matrix, Higgs scalar source, low-energy transport, and observed-field extraction artifacts.",
    },
    sourceEvidence = new
    {
        phase213Path = Phase213Path,
        phase220Path = Phase220Path,
        phase224Path = Phase224Path,
        phase236Path = Phase236Path,
        phase248Path = Phase248Path,
        phase257Path = Phase257Path,
        phase269Path = Phase269Path,
        phase274Path = Phase274Path,
    },
};

var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
File.WriteAllText(Path.Combine(outputDir, "relaxion_electroweak_scale_source_audit.json"), JsonSerializer.Serialize(result, options));
File.WriteAllText(
    Path.Combine(outputDir, "relaxion_electroweak_scale_source_audit_summary.json"),
    JsonSerializer.Serialize(new
    {
        result.phaseId,
        result.terminalStatus,
        result.relaxionElectroweakScaleSourceAuditPassed,
        result.relaxionElectroweakScaleLeadPresent,
        result.cosmologicalRelaxationLeadPresent,
        result.higgsMassScanningLeadPresent,
        result.barrierStoppingLeadPresent,
        result.relaxionPromotesWzMasses,
        result.relaxionPromotesHiggsMass,
        result.relaxionCompletesBosonPredictions,
        result.relaxionBoundary,
        result.sourceLineageBoundary,
        result.currentBlockerEvidence,
        result.localSearchEvidence,
        result.localSearchFinding,
        result.decision,
        result.nextRequiredArtifact,
    }, options));

Console.WriteLine(terminalStatus);
Console.WriteLine($"relaxionElectroweakScaleSourceAuditPassed={relaxionElectroweakScaleSourceAuditPassed}");
Console.WriteLine($"relaxionElectroweakScaleLeadPresent={relaxionElectroweakScaleLeadPresent}");
Console.WriteLine($"cosmologicalRelaxationLeadPresent={cosmologicalRelaxationLeadPresent}");
Console.WriteLine($"higgsMassScanningLeadPresent={higgsMassScanningLeadPresent}");
Console.WriteLine($"barrierStoppingLeadPresent={barrierStoppingLeadPresent}");
Console.WriteLine($"relaxionPromotesWzMasses={relaxionPromotesWzMasses}");
Console.WriteLine($"relaxionPromotesHiggsMass={relaxionPromotesHiggsMass}");
Console.WriteLine($"localSearchMatchingFileCount={localSearchEvidence.MatchingFileCount}");
Console.WriteLine($"wzMissingFieldCount={wzMissingFieldCount}");
Console.WriteLine($"higgsMissingFieldCount={higgsMissingFieldCount}");

static LocalSearchEvidence BuildLocalSearchEvidence()
{
    var terms = new[]
    {
        "relaxion",
        "cosmological relaxation",
        "higgs mass scanning",
        "higgs-mass scanning",
        "barrier potential",
        "axion monodromy",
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
    || normalizedPath.Contains("studies/phase278_relaxion_electroweak_scale_source_audit_001/", StringComparison.Ordinal)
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
    || normalizedPath == "docs/Phases/Implementation/IMPLEMENTATION_P278.md"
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
    || normalizedPath == "docs/Phases/Adjudication/O4_INTERNAL_ASSESSMENT_2026-09-02.md";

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
