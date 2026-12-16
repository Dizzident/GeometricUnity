using System.Text.Json;

const string DefaultOutputDir = "studies/phase207_higgs_quartic_self_coupling_source_scan_001/output";
const int MaxFindings = 240;

var outputDir = Environment.GetEnvironmentVariable("PHASE207_OUTPUT_DIR") ?? DefaultOutputDir;
Directory.CreateDirectory(outputDir);

var roots = new[]
{
    "studies",
    "docs",
    "TheoryCompletitionRevisions",
    "src",
};
var selfOutputPrefix = Path.Combine("studies", "phase207_higgs_quartic_self_coupling_source_scan_001", "output") + Path.DirectorySeparatorChar;

var extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    ".md",
    ".cs",
    ".json",
};

var allCandidateFindings = new List<Finding>();
var retainedFindings = new List<Finding>();
var scannedFileCount = 0;
var relevantFileCount = 0;

foreach (var file in roots
    .Where(Directory.Exists)
    .SelectMany(root => Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
    .Where(file => extensions.Contains(Path.GetExtension(file)))
    .Where(file => !IsReferenceTrackerFile(file.Replace('\\', '/').TrimStart('.', '/')))
    .Where(file => !IsGeneratedDiagnosticScanPath(file.Replace('\\', '/').TrimStart('.', '/')))
    .Where(file => !file.StartsWith(selfOutputPrefix, StringComparison.Ordinal))
    .OrderBy(file => file, StringComparer.Ordinal))
{
    scannedFileCount++;
    string[] lines;
    try
    {
        lines = File.ReadAllLines(file);
    }
    catch
    {
        continue;
    }

    var fileHadRelevantLine = false;
    for (var i = 0; i < lines.Length; i++)
    {
        var line = lines[i].Trim();
        if (line.Length == 0)
            continue;

        var lower = line.ToLowerInvariant();
        if (!IsPotentialRelevant(lower))
            continue;

        fileHadRelevantLine = true;
        var blockers = ClassifyBlockers(lower, file);
        var evidenceSignals = ClassifyEvidenceSignals(lower);
        var intakeReady = blockers.Count == 0
            && evidenceSignals.Contains("higgs-sector")
            && evidenceSignals.Contains("source-or-operator")
            && evidenceSignals.Contains("potential-or-self-coupling")
            && evidenceSignals.Contains("massive-profile-or-excitation")
            && evidenceSignals.Contains("target-independent")
            && evidenceSignals.Contains("promotable-or-validated");

        var finding = new Finding(
            file,
            i + 1,
            DetermineKind(lower, file),
            intakeReady,
            evidenceSignals.ToArray(),
            blockers.ToArray(),
            line.Length > 360 ? line[..360] : line);

        allCandidateFindings.Add(finding);
        if (retainedFindings.Count < MaxFindings || intakeReady)
            retainedFindings.Add(finding);
    }

    if (fileHadRelevantLine)
        relevantFileCount++;
}

var intakeReadyFindings = allCandidateFindings.Where(finding => finding.IntakeReady).ToArray();
var blockerHistogram = allCandidateFindings
    .SelectMany(finding => finding.Blockers)
    .GroupBy(blocker => blocker, StringComparer.Ordinal)
    .Select(group => new { blocker = group.Key, count = group.Count() })
    .OrderByDescending(row => row.count)
    .ThenBy(row => row.blocker, StringComparer.Ordinal)
    .ToArray();

var signalHistogram = allCandidateFindings
    .SelectMany(finding => finding.EvidenceSignals)
    .GroupBy(signal => signal, StringComparer.Ordinal)
    .Select(group => new { signal = group.Key, count = group.Count() })
    .OrderByDescending(row => row.count)
    .ThenBy(row => row.signal, StringComparer.Ordinal)
    .ToArray();

var canPromoteHiggsQuarticSelfCouplingSource = intakeReadyFindings.Length > 0;
var terminalStatus = canPromoteHiggsQuarticSelfCouplingSource
    ? "higgs-quartic-self-coupling-source-scan-found-intake-ready-evidence"
    : "higgs-quartic-self-coupling-source-scan-no-source";

var result = new
{
    phaseId = "phase207-higgs-quartic-self-coupling-source-scan",
    terminalStatus,
    generatedAt = DateTimeOffset.UtcNow,
    canPromoteHiggsQuarticSelfCouplingSource,
    scannedFileCount,
    relevantFileCount,
    candidateFindingCount = allCandidateFindings.Count,
    retainedFindingCount = retainedFindings.Count,
    intakeReadyFindingCount = intakeReadyFindings.Length,
    blockerHistogram,
    signalHistogram,
    intakeReadyFindings,
    findings = retainedFindings,
    decision = canPromoteHiggsQuarticSelfCouplingSource
        ? "At least one local text/source artifact appears to contain an intake-ready Higgs potential or self-coupling source. Review before promotion."
        : "Do not promote a Higgs mass prediction from local quartic/self-coupling material. The local hits are open issues, draft approximations/postdictions, generic gauge-lambda/eigenvalue notation, or already-blocked audit text rather than a solved target-independent Higgs potential/self-coupling source.",
    nextRequiredArtifact = "A solved target-independent Higgs scalar potential or self-coupling operator with quartic/higher interaction evidence, Higgs excitation identity, massive scalar profile, promotion gates, and stability sidecars.",
    sourceEvidence = new
    {
        scannedRoots = roots,
        scannedExtensions = extensions.OrderBy(extension => extension, StringComparer.Ordinal).ToArray(),
    },
};

var options = new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
File.WriteAllText(Path.Combine(outputDir, "higgs_quartic_self_coupling_source_scan.json"), JsonSerializer.Serialize(result, options));
File.WriteAllText(
    Path.Combine(outputDir, "higgs_quartic_self_coupling_source_scan_summary.json"),
    JsonSerializer.Serialize(new
    {
        result.phaseId,
        result.terminalStatus,
        result.canPromoteHiggsQuarticSelfCouplingSource,
        result.scannedFileCount,
        result.relevantFileCount,
        result.candidateFindingCount,
        result.retainedFindingCount,
        result.intakeReadyFindingCount,
        result.blockerHistogram,
        result.signalHistogram,
        result.intakeReadyFindings,
        result.decision,
        result.nextRequiredArtifact,
    }, options));

Console.WriteLine(terminalStatus);
Console.WriteLine($"canPromoteHiggsQuarticSelfCouplingSource={canPromoteHiggsQuarticSelfCouplingSource}");
Console.WriteLine($"candidateFindingCount={allCandidateFindings.Count}");
Console.WriteLine($"intakeReadyFindingCount={intakeReadyFindings.Length}");

static bool IsPotentialRelevant(string lower)
{
    var hasPotentialTerm = lower.Contains("quartic", StringComparison.Ordinal)
        || lower.Contains("self-coupling", StringComparison.Ordinal)
        || lower.Contains("self coupling", StringComparison.Ordinal)
        || lower.Contains("scalar potential", StringComparison.Ordinal)
        || lower.Contains("higgs potential", StringComparison.Ordinal)
        || lower.Contains("potential/self", StringComparison.Ordinal)
        || lower.Contains("massive scalar", StringComparison.Ordinal)
        || lower.Contains("scalar excitation", StringComparison.Ordinal)
        || lower.Contains("lambda", StringComparison.Ordinal)
        || lower.Contains("\\lambda", StringComparison.Ordinal)
        || lower.Contains("λ", StringComparison.Ordinal);

    if (!hasPotentialTerm)
        return false;

    var hasHiggsOrScalarContext = lower.Contains("higgs", StringComparison.Ordinal)
        || lower.Contains("scalar", StringComparison.Ordinal)
        || lower.Contains("quartic", StringComparison.Ordinal)
        || lower.Contains("self-coupling", StringComparison.Ordinal)
        || lower.Contains("self coupling", StringComparison.Ordinal)
        || lower.Contains("massive scalar", StringComparison.Ordinal);

    return hasHiggsOrScalarContext;
}

static bool IsReferenceTrackerFile(string normalizedPath) =>
    normalizedPath == "ExperimentReferences.md"
    || normalizedPath == "docs/BOSON_PREDICTION_AGENT_RESTART_PROMPT.md"
    || normalizedPath.StartsWith("docs/Reference/ExperimentReferences/", StringComparison.Ordinal);

static bool IsGeneratedDiagnosticScanPath(string normalizedPath) =>
    normalizedPath == "scripts/verify_boson_claim_integrity.sh"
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
    || normalizedPath.StartsWith("studies/phase627_full_mixed_metric_native_field_variation_audit_001/", StringComparison.Ordinal);

static string DetermineKind(string lower, string file)
{
    if (lower.Contains("higgs", StringComparison.Ordinal))
        return "higgs-potential-or-self-coupling";
    if (lower.Contains("quartic", StringComparison.Ordinal) || lower.Contains("self-coupling", StringComparison.Ordinal) || lower.Contains("self coupling", StringComparison.Ordinal))
        return "quartic-or-self-coupling";
    if (lower.Contains("massive scalar", StringComparison.Ordinal) || lower.Contains("scalar excitation", StringComparison.Ordinal))
        return "scalar-excitation";
    if (file.Contains("Phase3", StringComparison.OrdinalIgnoreCase) || file.Contains("phase3", StringComparison.OrdinalIgnoreCase))
        return "phase3-scalar-spectrum";
    return "generic-scalar-or-lambda";
}

static List<string> ClassifyEvidenceSignals(string lower)
{
    var signals = new List<string>();
    AddIf(signals, lower.Contains("higgs", StringComparison.Ordinal), "higgs-sector");
    AddIf(signals, lower.Contains("source", StringComparison.Ordinal) || lower.Contains("operator", StringComparison.Ordinal), "source-or-operator");
    AddIf(signals, lower.Contains("potential", StringComparison.Ordinal)
        || lower.Contains("quartic", StringComparison.Ordinal)
        || lower.Contains("self-coupling", StringComparison.Ordinal)
        || lower.Contains("self coupling", StringComparison.Ordinal), "potential-or-self-coupling");
    AddIf(signals, lower.Contains("massive scalar", StringComparison.Ordinal)
        || lower.Contains("scalar excitation", StringComparison.Ordinal)
        || lower.Contains("excitation", StringComparison.Ordinal), "massive-profile-or-excitation");
    AddIf(signals, lower.Contains("target-independent", StringComparison.Ordinal)
        || lower.Contains("target independent", StringComparison.Ordinal)
        || lower.Contains("target-blind", StringComparison.Ordinal), "target-independent");
    AddIf(signals, lower.Contains("promotable", StringComparison.Ordinal)
        || lower.Contains("promoted", StringComparison.Ordinal)
        || lower.Contains("validated", StringComparison.Ordinal)
        || lower.Contains("passed", StringComparison.Ordinal), "promotable-or-validated");
    AddIf(signals, lower.Contains("stability", StringComparison.Ordinal)
        || lower.Contains("sidecar", StringComparison.Ordinal)
        || lower.Contains("stable", StringComparison.Ordinal), "stability-evidence");
    return signals;
}

static List<string> ClassifyBlockers(string lower, string file)
{
    var blockers = new List<string>();
    AddIf(blockers, lower.Contains("open issue", StringComparison.Ordinal)
        || lower.Contains("defer", StringComparison.Ordinal)
        || lower.Contains("deferred", StringComparison.Ordinal)
        || lower.Contains("not approximated", StringComparison.Ordinal), "open-or-deferred-material");
    AddIf(blockers, lower.Contains("approximate", StringComparison.Ordinal)
        || lower.Contains("postdiction", StringComparison.Ordinal)
        || lower.Contains("not fully derived", StringComparison.Ordinal)
        || lower.Contains("requires explicit", StringComparison.Ordinal)
        || lower.Contains("should be", StringComparison.Ordinal), "draft-approximate-or-postdictive");
    AddIf(blockers, lower.Contains("blocked", StringComparison.Ordinal)
        || lower.Contains("missing", StringComparison.Ordinal)
        || lower.Contains("no solved", StringComparison.Ordinal)
        || lower.Contains("do not promote", StringComparison.Ordinal)
        || lower.Contains("not promote", StringComparison.Ordinal)
        || lower.Contains("not a higgs", StringComparison.Ordinal), "negative-audit-text");
    AddIf(blockers, lower.Contains("gauge-lambda", StringComparison.Ordinal)
        || lower.Contains("gauge lambda", StringComparison.Ordinal)
        || lower.Contains("gauge penalty", StringComparison.Ordinal)
        || lower.Contains("generalized eigenproblem", StringComparison.Ordinal)
        || lower.Contains("eigenvalue", StringComparison.Ordinal), "generic-gauge-or-eigenvalue-lambda");
    AddIf(blockers, file.Contains("phase207_higgs_quartic_self_coupling_source_scan", StringComparison.Ordinal), "self-scan-artifact");
    AddIf(blockers, file.Contains("phase223_higgs_casimir_quartic_numerical_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase224_electroweak_parameter_dependency_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase225_su2_normalization_representation_compatibility_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase226_official_gu_higgs_potential_notation_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase227_official_gu_shiab_upsilon_extraction_obstruction_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase228_boson_mass_matrix_extraction_obstruction_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase229_electroweak_vev_source_lineage_obstruction_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase230_native_gu_vacuum_hessian_candidate_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase231_external_cox_gu_paper_i_source_intake_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase232_external_cox_gu_paper_ii_source_intake_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase233_external_cox_gu_papers_iii_iv_source_intake_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase234_cox_ii_electroweak_formula_dependency_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase235_pati_salam_weak_mixing_normalization_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase236_low_energy_rg_transport_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase237_cox_ii_higgs_yukawa_texture_dependency_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase238_cox_ii_ready_to_fit_formula_dependency_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase239_cox_iv_gubc_single_parameter_boson_relevance_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase240_cox_iii_axial_contact_rg_boson_parameter_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase241_cox_iv_quartic_gauge_sign_falsifier_boson_mass_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase242_post_p241_external_lead_consolidation_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase243_public_web_source_delta_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase244_electroweak_identifiability_rank_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase245_rank_deficit_minimal_unlock_contract", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase246_minimal_unlock_candidate_inventory", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase247_direct_bridge_repairability_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase248_higgs_scalar_repairability_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase249_invariant_origin_search_for_near_miss_constants", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase250_phase46_electroweak_feature_source_lineage_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase251_upstream_wz_identity_rule_source_chain_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase252_wz_normalization_closure_source_contract_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase253_global_observed_sector_vacuum_scan", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase254_local_completion_revision_boson_source_scan", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase255_observed_field_extraction_no_go_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase256_observed_field_extraction_intake_contract", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase257_observation_pipeline_physical_boson_capability_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase258_recent_electroweak_relation_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase259_recent_target_value_sensitivity_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase260_mass_definition_convention_sensitivity_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase261_electroweak_scheme_radiative_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase262_higgs_top_empirical_relation_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase263_top_yukawa_unity_higgs_closure_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase264_higgs_vacuum_criticality_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase265_gauge_higgs_boundary_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase266_veltman_naturalness_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase267_completion_revision_direct_bridge_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase268_spectral_action_boson_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase269_coleman_weinberg_scale_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase270_composite_higgs_pngb_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase271_asymptotic_safety_higgs_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase272_supersymmetric_higgs_boundary_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase273_boson_fermion_coupling_proxy_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase274_neutrino_option_electroweak_scale_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase275_multiple_point_principle_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase276_top_condensation_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase277_finite_unified_gauge_yukawa_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase278_relaxion_electroweak_scale_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase279_technicolor_walking_electroweak_scale_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase280_direct_bridge_analytic_variation_upgrade_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase281_geometric_refractive_unification_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase282_branch_local_direct_invariant_census", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase283_legacy_electroweak_bridge_source_survivability_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase284_predicted_ratio_alpha_gf_external_closure_diagnostic", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase285_recent_qtp_weak_geometry_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase286_alpha_running_threshold_source_viability_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase287_official_draft_parameter_source_gap_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase288_parameter_source_contract_candidate_scan", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase289_phase288_coverage_false_negative_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase290_charged_lepton_threshold_source_replacement_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase291_koide_charged_lepton_threshold_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase292_electromagnetic_alpha_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase293_fermi_vev_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase294_rg_scheme_transport_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase295_observed_field_extraction_contract_candidate_scan", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase296_source_lineage_contract_field_candidate_scan", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase297_wz_direct_bridge_source_contract_application_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase298_production_analytic_wz_source_row_replay_attempt", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase299_identity_split_production_wz_replay_attempt", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase300_identity_split_common_normalization_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase301_identity_split_production_transition_sweep", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase302_identity_split_particle_normalization_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase303_identity_split_branch_source_normalization_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase304_phase27_sector_aggregate_wz_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase305_phase27_charged_ladder_operator_wz_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase306_decoupled_charged_ladder_wz_row_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase307_target_independent_decoupled_wz_row_selection_law_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase308_phase302_scale_transfer_to_decoupled_charged_ladder_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase309_source_mode_vector_length_measure_normalization_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase310_completion_variational_branch_to_wz_normalization_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase311_completion_observed_sector_wz_row_selector_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase312_current_public_gu_rvg_revision_delta_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase313_official_draft_electroweak_projection_map_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase314_dimension_casimir_wz_source_law_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase315_ucsd_dark_geometric_energy_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase316_ucsd_transcript_source_strength_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase317_electroweak_mass_matrix_bridge_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase318_deferred_implementation_gap_repairability_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase319_legacy_selector_spectrum_source_law_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase320_standard_electroweak_ladder_normalization_boundary_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase321_neutral_electroweak_mixing_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase322_higgs_upsilon_scalar_source_boundary_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase323_coupled_yang_mills_higgs_mass_extraction_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase324_custodial_rho_parameter_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase325_electroweak_unitarity_scattering_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase326_anomaly_hypercharge_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase327_oblique_precision_electroweak_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase328_superphysics_draft_energy_scale_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase329_seiberg_witten_monopole_electroweak_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase330_weyl_geometric_mass_generation_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase331_theta_omega_inhomogeneous_gauge_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase332_string_m_theory_compactification_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase333_kaluza_klein_internal_symmetry_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase334_su21_superconnection_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase335_graviweak_plebanski_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase336_heft_scalar_geometry_source_law_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase337_octonion_clifford_internal_space_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase338_metric_affine_torsion_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase339_macdowell_mansouri_cartan_breaking_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase340_bf_topological_mass_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase341_scherk_schwarz_twisted_compactification_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase342_higgsless_boundary_condition_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase343_stueckelberg_vector_mass_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase344_fms_gauge_invariant_spectrum_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase345_fradkin_shenker_complementarity_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase346_nielsen_pole_mass_gauge_independence_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase347_dispersive_electroweak_scale_mass_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase348_right_handed_weak_coupling_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase349_spin_exchange_preon_boson_mass_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase350_spin_charge_family_boson_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase351_weak_hypercharge_superselection_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase352_higgs_top_z_nnlo_matching_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase353_gauge_higgs_unification_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase354_multiplicative_higgs_lagrangian_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase355_dirac_lichnerowicz_yang_mills_higgs_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase356_eguchi_hanson_substandard_higgs_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase357_causal_fermion_systems_boson_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase358_exceptional_e8_boson_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase359_finite_ncg_discrete_higgs_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase360_exceptional_jordan_magic_square_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase361_matrix_model_higgs_geometry_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase362_framed_standard_model_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase363_hitchin_higgs_bundle_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase364_moment_map_symplectic_reduction_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase365_dressing_field_electroweak_observed_variables_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase366_bost_connes_arithmetic_gauge_coupling_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase367_theta_omega_source_equation_availability_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase368_oxford_inhomogeneous_gauge_equation_bridge_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase369_weyl_conformal_sm_stueckelberg_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase370_completion_fermionic_yukawa_higgs_mixed_linearization_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase371_discrete_connection_dirac_first_variation_coverage_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase372_discrete_fermionic_bilinear_reciprocal_mixed_block_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase373_mass_psi_stiffness_operator_convention_repair_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase374_shared_weighted_fermion_spectral_solver_repair_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase375_weighted_reciprocal_mixed_block_replay_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase376_persisted_nonzero_shell_reciprocal_replay_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase377_selected_source_mode_shell_response_gram_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase378_full_connection_carrier_shell_response_gram_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase379_response_image_carrier_axis_characterization", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase380_response_image_wz_contract_application_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase381_phase302_307_response_image_selector_compatibility_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase382_response_image_observed_projection_requirement_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase383_phase307_suppressed_axis_counterfactual_selector_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase384_phase307_basis_energy_response_image_proxy_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase385_observed_electroweak_namespace_map_intake_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase386_current_cox_first_principles_i_source_delta_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase387_current_cox_first_principles_i_full_text_contract_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase388_vo7_observed_electroweak_namespace_source_theorem_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase389_vo7_mixed_linearization_gauge_compatibility_identity_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase390_converged_control_branch_fermion_mode_rebuild", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase391_dense_converged_shell_response_replay_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase392_coupled_mixed_hessian_fermion_induced_response_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase393_coupled_stationarity_fermionic_source_residual_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase394_positive_bosonic_spectrum_backreaction_construction", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase395_source_current_axis_structure_gauge_covariance_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase396_gauge_invariant_neutral_charged_sector_separation_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase397_parametrized_u1_extension_neutral_mixing_underdetermination_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase398_vo6_vo7_control_branch_completion_ledger_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase399_quadratic_model_coupled_critical_point_solve", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase400_full_bosonic_action_flat_direction_lift_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase401_full_quartic_action_coupled_critical_point_construction", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase402_gu_draft_scalar_route_dictionary_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase403_adjoint_doublet_substructure_branching_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase404_gu_embedding_chain_coupling_ratio_enumeration", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase405_vacuum_manifold_doublet_vev_orbit_scan", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase406_choice_space_falsification_sweep", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase407_chimeric_adjoint_sm_content_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase408_vertical_spin_zero_extraction_obstruction_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase409_invariant_pairing_menu_spin_zero_extraction_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase410_curvature_coupled_vev_selection_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase411_quartic_dirac_squared_spinor_composite_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase412_quartic_sm_doublet_intersection_analysis", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase413_noncompact_real_form_transfer_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase414_general_shiab_epsilon_operator_ansatz_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase415_fermionic_cohomology_square_root_ansatz_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase416_unobserved_phase_carrier_census", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase417_vector_spinor_144_decomposition_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase418_direction_dependent_curvature_vev_coupling_scan", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase419_observed_field_symbolic_extraction_template", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase420_naive_curvature_mass_scale_sanity_check", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase421_cox_gu_iv_v2_lcdm_rig_boson_contract_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase422_vector_spinor_144_bilinear_scalar_capacity_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase423_zenodo_gu_rvg_spinorial_dark_sector_boson_contract_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase424_vector_spinor_144_bilinear_sm_doublet_intersection", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase425_cross_carrier_bilinear_sm_doublet_completion_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase426_cox_gu_series_boson_contract_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase427_hofseth_gu_rvg_superluminal_source_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase428_fermion_loop_block_selection_no_go_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase429_target_blind_dimensionless_ratio_ledger", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase430_net_one_loop_direction_selection_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase431_lambda8_background_doublet_reopening_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase432_welded_fermion_loop_block_selection_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase433_blind_beta_coefficient_running_ledger", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase434_conditional_observed_field_extraction_row_ledger", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase435_two_condensate_scale_gap_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase436_exact_hessian_saturation_no_go_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase437_four_dimensional_transmutation_scaling_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase438_self_consistent_condensate_gap_equation_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase439_gap_equation_lambda8_background_channel_steering_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase440_coupled_background_condensate_fixed_point_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase441_toy_branch_family_universality_sweep", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase442_joint_omega_theta_hessian_degree_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase443_joint_effective_potential_saturation_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase444_mode_volume_scaled_saturation_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase445_rg_improved_joint_potential_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase446_rg_scheme_dependence_resolution_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase447_two_loop_saturation_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase448_torus_mode_volume_saturation_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase449_variational_gaussian_effective_potential_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase450_constraint_effective_potential_hmc_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase451_two_loop_unification_ledger", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase453_wham_parity_error_model_repair", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase454_beyond_ray_quadratic_certificate_probe", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase460_source_corpus_units_equivariance_kernel", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase461_dimensional_transmutation_reading_menu", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase467_derived_operator_stabilizer_ray_census", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase468_two_loop_content_row_closure_filter", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase469_c_lift_representation_bookkeeping_gate", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase470_c_permanence_five_limb_ledger", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P470.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase477_o4_adjudication_infrastructure", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase478_phase458_gate_specification_closure", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase479_phase457_post_ruling_readiness", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase480_o4_physicist_adjudication_intake", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase481_phase456_prospective_repair_preregistration", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase482_a5_theorem_scout", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase483_source_defined_reopening_intake", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase484_exploratory_lane_governance_firewall", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase485_o4_assumption_falsifier_census", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase486_committed_evidence_sensitivity_triage", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase487_independent_so3_haar_measure_control", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase488_haar_proposal_invariance_control", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase489_reduced_sampler_restart_equivalence", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase490_zero_mode_quotient_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase491_committed_bosonic_model_family_sensitivity", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase492_phase455_combined_robustness_adjudicator", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase493_phase456_stored_artifact_failure_decomposition", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase494_phase456_estimator_oracle_battery", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase495_phase456_prospective_repair_readiness_adjudicator", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase496_phase456_retained_data_information_census", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase497_phase456_prospective_estimator_acquisition_oracle", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase498_phase456_acquisition_repair_readiness_adjudicator", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase499_phase456_retained_empirical_noise_information_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase500_phase456_adversarial_prospective_acquisition_stress_test", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase501_phase456_robust_sampling_readiness_adjudicator", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase502_phase456_adaptive_calibration_protocol_specification", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase503_phase456_adaptive_calibration_protocol_validation", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase504_phase456_calibration_repair_pack_readiness_adjudicator", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase505_phase503_frozen_failure_localization", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase506_phase456_selective_inference_protocol_validation", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase507_phase456_selective_inference_pack_readiness_adjudicator", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase508_phase481_acquisition_geometry_closure", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase509_phase481_anisotropic_cpu_reference_feasibility", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase510_phase481_execution_readiness_adjudicator", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase511_phase481_throughput_benchmark_eligibility_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase514_a5_registered_reflection_foundation_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase517_a5_dual_reflection_candidate_foundation", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase518_a5_dual_reflection_exact_consistency", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase519_a5_candidate_foundation_readiness", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase520_a5_action_subject_lineage_parity_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase521_a5_frozen_reflection_compatible_triangulation_census", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase522_a5_foundation_candidate_reduction", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase523_a5_action_member_universalization_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase524_a5_exact_omega_parity_decomposition", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase525_a5_survivor_reflection_pullback_boundary_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase526_a5_certificate_reducer", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase527_a5_sd2_theta_zero_exact_parity_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase528_a5_even_sector_premise_applicability_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase529_a5_action_premise_route_adjudicator", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase530_o4_g4_authentication_admissibility_audit", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase531_o4_g4_disposition_resolution_semantics", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("phase532_phase458_g4_consumer_correction_adjudicator", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P477.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P478.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P479.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P480.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P481.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P482.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P483.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P484.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P485.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P486.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P487.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P488.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P489.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P490.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P491.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P492.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P493.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P494.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P495.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P496.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P497.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P498.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P499.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P500.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P501.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P502.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P503.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P504.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P505.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P506.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P507.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P508.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P509.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P510.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P511.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P514.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P517.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P518.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P519.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P520.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P521.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P522.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P523.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P524.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P525.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P526.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P527.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P528.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P529.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P530.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P531.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P532.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P533.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P534.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P535.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P536.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P537.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P538.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P539.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P540.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P541.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P542.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P543.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P544.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P545.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P546.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P547.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P548.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P549.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P550.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P551.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P552.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P555.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P556.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P558.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P559.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P560.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P562.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P563.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P564.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P565.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P566.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P567.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P568.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P569.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P570.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P571.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P572.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P573.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P574.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P575.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P576.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P577.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P578.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P579.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P580.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P581.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P582.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P583.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P584.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P585.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P586.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P587.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P588.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P589.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P590.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P591.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P592.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P593.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P594.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P595.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P596.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P597.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P598.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P599.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P600.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P601.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P602.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P603.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P604.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P605.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P606.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P607.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P608.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P609.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P610.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P611.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P612.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P613.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P614.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P615.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P616.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P617.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P618.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P619.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P620.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P621.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P622.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P623.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P624.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P625.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P626.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P627.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Reference/ExperimentReferences/COLLECTIVE-COORDINATE-ASSUMPTIONS-20260908.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Reference/ExperimentReferences/RELATIVE-TRANSPORT-OBSERVABLE-20260908.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Reference/ExperimentReferences/BICONNECTION-CONVENTIONS-20260908.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Reference/ExperimentReferences/SIGNED-SECTION-ACTION-LEADS-20260908.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Reference/ExperimentReferences/RECONSTRUCTION-ACTION-SECTION-20260908.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Reference/ExperimentReferences/SOURCE-CLIFFORD-CONTRACTION-20260908.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Reference/ExperimentReferences/CHIRAL-COMPANION-ASSUMPTIONS-20260908.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Reference/ExperimentReferences/ACTION-GRADIENT-AND-INVARIANT-CLOSURE-20260909.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Reference/ExperimentReferences/HELMHOLTZ-AND-QUADRATIC-ACTION-20260909.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Reference/ExperimentReferences/CONTINUUM-ACTION-DESCENT-20260909.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Reference/ExperimentReferences/FULL-ADJOINT-AND-HESSIAN-CLOSURE-20260909.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Reference/ExperimentReferences/STATIONARY-BACKGROUND-AND-INVARIANT-FAMILY-20260909.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase578_consolidated_conditional_electroweak_sector_ledger_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase579_collective_coordinate_jacobian_self_check_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase580_external_review_packet_assembly_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase581_collective_coordinate_assumption_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase582_relative_transport_observable_control_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase583_biconnection_convention_reconciliation_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase584_signed_spatial_curvature_consistency_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase585_quotient_section_measure_controls_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase586_action_restriction_pairing_controls_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase587_exact_residual_factorization_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase588_fixed_domain_action_force_consistency_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase589_section_density_joint_lift_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase590_source_clifford_tensor_controls_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase591_source_hodge_curvature_branch_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase592_companion_tensor_chirality_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase593_companion_action_first_variation_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase594_actual_gradient_reciprocity_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase595_invariant_tensor_dimension_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase596_fixed_operator_helmholtz_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase597_actual_quadratic_joint_null_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase598_continuum_action_descent_ward_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase599_source_registered_residual_kernel_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase600_full_trace_adjoint_periodic_gradient_norm_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase601_full_hessian_cyclic_closure_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase602_stationary_odd_background_closure_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase603_homogeneous_invariant_stationary_family_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase604_squared_action_stationary_equivalence_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase605_stationary_background_fourier_closure_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase606_general_companion_stationary_fourier_closure_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase607_source_induced_vertical_curvature_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase608_source_induced_ambient_ricci_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase609_chiral_null_branch_stationarity_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase610_induced_spin_curvature_contraction_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase611_untied_caa_response_joint_gauge_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase612_covariant_caa_symbol_null_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase613_canonical_isotropic_stationarity_potential_hessian_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase614_conditional_metric_homothety_stationarity_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase615_source_induced_splitting_volume_scope_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase616_curved_canonical_isotropic_gradient_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase617_nonparallel_projector_two_weight_gradient_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase618_homogeneous_covariant_connection_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase619_invariant_bivector_nonlinear_feedback_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase620_curved_caa_action_descent_ward_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase621_induced_metric_full_variation_scope_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase622_full_homogeneous_kinetic_carrier_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase623_full_inverse_kappa_fifth_order_feedback_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase624_exact_algebraic_bc_stationary_background_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase625_full_algebraic_kappa_jet_obstruction_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase626_fixed_cubic_full_stationary_residual_certificate_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("studies/phase627_full_mixed_metric_native_field_variation_audit_001/", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("scripts/verify_boson_claim_integrity.sh", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Adjudication/O4_INTERNAL_ASSESSMENT_2026-09-02.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/EXPLORATORY_SELF_AUDIT_PLAN_2026-07-15.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/CONVENTION_ROBUSTNESS_TRANCHE_PLAN_2026-07-15.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/PHASE455_CONVENTION_CLOSURE_PLAN_2026-07-15.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/PHASE456_FORENSIC_RECOVERY_PLAN_2026-07-15.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P278.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P279.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P280.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P281.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P415.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P282.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P283.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P284.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P324.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P325.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P326.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P327.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P342.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P366.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P367.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P368.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P369.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P370.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P371.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P372.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P373.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P374.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P375.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P376.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P343.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P344.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P345.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P346.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P347.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P328.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P285.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P286.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P287.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P288.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P289.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P290.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P291.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P292.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P293.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P294.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P295.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P296.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P423.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P424.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P425.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P426.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P427.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P428.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P429.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P430.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P431.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P432.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P433.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P434.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P435.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P436.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P437.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P438.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P439.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P440.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P441.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P442.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P443.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P444.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P445.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P446.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P447.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P448.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P449.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P450.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P451.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P460.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P461.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P467.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P468.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P469.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P304.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P305.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P306.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P307.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P308.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P309.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P313.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P314.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P315.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P316.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P317.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P318.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P319.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P320.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P321.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P322.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P323.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P332.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P333.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P334.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P335.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P361.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P362.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P363.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P364.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/Phases/Implementation/IMPLEMENTATION_P365.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/BOSON_PREDICTION_DIAGNOSIS_JOURNAL.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("docs/BOSON_PREDICTION_AGENT_RESTART_PROMPT.md", StringComparison.Ordinal), "generated-diagnostic-artifact");
    AddIf(blockers, file.Contains("/output/", StringComparison.Ordinal) && lower.Contains("nextrequiredartifact", StringComparison.Ordinal), "requirement-output-not-source");
    return blockers;
}

static void AddIf(List<string> list, bool condition, string value)
{
    if (condition && !list.Contains(value, StringComparer.Ordinal))
        list.Add(value);
}

sealed record Finding(
    string File,
    int Line,
    string Kind,
    bool IntakeReady,
    IReadOnlyList<string> EvidenceSignals,
    IReadOnlyList<string> Blockers,
    string Excerpt);
