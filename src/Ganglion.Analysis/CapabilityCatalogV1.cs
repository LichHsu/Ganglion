namespace Ganglion.Analysis;

public static class CapabilityIds
{
    public const string AuthoringPulseInput =
        "authoring.pulse-input";
    public const string AuthoringBooleanInputEdge =
        "authoring.boolean-input.edge";
    public const string AuthoringBooleanInputLevel =
        "authoring.boolean-input.level";
    public const string AuthoringNeuronAccumulator =
        "authoring.neuron.accumulator";
    public const string AuthoringNeuronLeakyAccumulator =
        "authoring.neuron.leaky-accumulator";
    public const string AuthoringConnection =
        "authoring.connection";
    public const string AuthoringCircuitTimeout =
        "authoring.circuit.timeout";
    public const string AuthoringCircuitWatchdog =
        "authoring.circuit.watchdog";
    public const string AuthoringCircuitDebounce =
        "authoring.circuit.debounce";
    public const string AuthoringCircuitLatch =
        "authoring.circuit.latch";
    public const string AuthoringCircuitSequence =
        "authoring.circuit.sequence";
    public const string AuthoringAction =
        "authoring.action";

    public const string EquipmentRole =
        "equipment.role";
    public const string EquipmentObservationEdge =
        "equipment.observation.edge";
    public const string EquipmentObservationLevel =
        "equipment.observation.level";
    public const string EquipmentCondition =
        "equipment.condition";
    public const string EquipmentOperation =
        "equipment.operation";
    public const string EquipmentProcedure =
        "equipment.procedure";

    public const string ProcedureInvoke =
        "procedure.invoke";
    public const string ProcedureAwait =
        "procedure.await";
    public const string ProcedureAwaitWithin =
        "procedure.await-within";
    public const string ProcedureComplete =
        "procedure.complete";
    public const string ProcedureFail =
        "procedure.fail";

    public const string ProjectDeployment =
        "project.deployment";
    public const string ProjectDeploymentVirtualVendor =
        "project.deployment.virtual-vendor";
    public const string ProjectDeploymentObservationBinding =
        "project.deployment.observation-binding";
    public const string ProjectDeploymentSafetyPolicy =
        "project.deployment.safety-policy";
    public const string ProjectDeploymentSafetyContext =
        "project.deployment.safety-context";
    public const string ProjectDeploymentLocalHost =
        "project.deployment.local-host";

    public const string ProjectAnalysis =
        "project.analysis";
    public const string ProjectAnalysisRuleForbid =
        "project.analysis.rule.forbid";
    public const string ProjectAnalysisRuleRequireCount =
        "project.analysis.rule.require-count";
    public const string ProjectAnalysisRuleBefore =
        "project.analysis.rule.before";
    public const string ProjectAnalysisRuleEventuallyAfter =
        "project.analysis.rule.eventually-after";
    public const string ProjectAnalysisRuleMaxOpen =
        "project.analysis.rule.max-open";
}

public static class CapabilityCatalogV1
{
    private static readonly CapabilityInputKind[]
        EquipmentInputKinds =
        [
            CapabilityInputKind.EquipmentV2,
            CapabilityInputKind.ProjectV1,
        ];

    private static readonly CapabilityInputKind[]
        ProjectInputKinds =
        [
            CapabilityInputKind.ProjectV1,
        ];

    private static readonly CapabilityInputKind[]
        AuthoringInputKinds =
        [
            CapabilityInputKind.AuthoringV1,
        ];

    public static CapabilityCatalog Current { get; } =
        CapabilityCatalog.Create(
            CapabilityUsageVersions.CatalogVersion,
            [
                Authoring(
                    CapabilityIds.AuthoringPulseInput,
                    "Pulse input"),
                Authoring(
                    CapabilityIds.AuthoringBooleanInputEdge,
                    "Boolean edge input"),
                Authoring(
                    CapabilityIds.AuthoringBooleanInputLevel,
                    "Boolean level input"),
                Authoring(
                    CapabilityIds.AuthoringNeuronAccumulator,
                    "Accumulator neuron"),
                Authoring(
                    CapabilityIds.AuthoringNeuronLeakyAccumulator,
                    "Leaky accumulator neuron"),
                Authoring(
                    CapabilityIds.AuthoringConnection,
                    "Connection"),
                Authoring(
                    CapabilityIds.AuthoringCircuitTimeout,
                    "Timeout circuit"),
                Authoring(
                    CapabilityIds.AuthoringCircuitWatchdog,
                    "Watchdog circuit"),
                Authoring(
                    CapabilityIds.AuthoringCircuitDebounce,
                    "Debounce circuit"),
                Authoring(
                    CapabilityIds.AuthoringCircuitLatch,
                    "Latch circuit"),
                Authoring(
                    CapabilityIds.AuthoringCircuitSequence,
                    "Sequence circuit"),
                Authoring(
                    CapabilityIds.AuthoringAction,
                    "Action"),

                Equipment(
                    CapabilityIds.EquipmentRole,
                    "Role",
                    CapabilityEvidenceDomain.AuthoringDeclaration),
                Equipment(
                    CapabilityIds.EquipmentObservationEdge,
                    "Edge observation",
                    CapabilityEvidenceDomain.AuthoringDeclaration),
                Equipment(
                    CapabilityIds.EquipmentObservationLevel,
                    "Level observation",
                    CapabilityEvidenceDomain.AuthoringDeclaration),
                Equipment(
                    CapabilityIds.EquipmentCondition,
                    "Condition",
                    CapabilityEvidenceDomain.AuthoringDeclaration),
                Equipment(
                    CapabilityIds.EquipmentOperation,
                    "Operation",
                    CapabilityEvidenceDomain.AuthoringDeclaration),
                Equipment(
                    CapabilityIds.EquipmentProcedure,
                    "Procedure",
                    CapabilityEvidenceDomain.AuthoringDeclaration),

                Equipment(
                    CapabilityIds.ProcedureInvoke,
                    "Procedure invoke",
                    CapabilityEvidenceDomain.ProcedureStep,
                    group: "Procedure"),
                Equipment(
                    CapabilityIds.ProcedureAwait,
                    "Procedure await",
                    CapabilityEvidenceDomain.ProcedureStep,
                    group: "Procedure"),
                Equipment(
                    CapabilityIds.ProcedureAwaitWithin,
                    "Procedure bounded await",
                    CapabilityEvidenceDomain.ProcedureStep,
                    group: "Procedure"),
                Equipment(
                    CapabilityIds.ProcedureComplete,
                    "Procedure complete",
                    CapabilityEvidenceDomain.ProcedureStep,
                    group: "Procedure"),
                Equipment(
                    CapabilityIds.ProcedureFail,
                    "Procedure fail",
                    CapabilityEvidenceDomain.ProcedureStep,
                    group: "Procedure"),

                ProjectConfiguration(
                    CapabilityIds.ProjectDeployment,
                    "Deployment"),
                ProjectConfiguration(
                    CapabilityIds.ProjectDeploymentVirtualVendor,
                    "Virtual Vendor"),
                ProjectConfiguration(
                    CapabilityIds.ProjectDeploymentObservationBinding,
                    "Observation binding"),
                ProjectConfiguration(
                    CapabilityIds.ProjectDeploymentSafetyPolicy,
                    "Safety policy"),
                ProjectConfiguration(
                    CapabilityIds.ProjectDeploymentSafetyContext,
                    "Safety context"),
                ProjectConfiguration(
                    CapabilityIds.ProjectDeploymentLocalHost,
                    "Local host"),

                ProjectAnalysis(
                    CapabilityIds.ProjectAnalysis,
                    "Analysis section"),
                ProjectAnalysis(
                    CapabilityIds.ProjectAnalysisRuleForbid,
                    "Forbid rule"),
                ProjectAnalysis(
                    CapabilityIds.ProjectAnalysisRuleRequireCount,
                    "RequireCount rule"),
                ProjectAnalysis(
                    CapabilityIds.ProjectAnalysisRuleBefore,
                    "Before rule"),
                ProjectAnalysis(
                    CapabilityIds.ProjectAnalysisRuleEventuallyAfter,
                    "EventuallyAfter rule"),
                ProjectAnalysis(
                    CapabilityIds.ProjectAnalysisRuleMaxOpen,
                    "MaxOpen rule"),
            ]);

    private static CapabilityDefinition Authoring(
        string id,
        string displayName) =>
        new(
            id,
            "Authoring",
            displayName,
            AuthoringInputKinds,
            CapabilityEvidenceDomain
                .AuthoringDeclaration);

    private static CapabilityDefinition Equipment(
        string id,
        string displayName,
        CapabilityEvidenceDomain evidenceDomain,
        string group = "Equipment") =>
        new(
            id,
            group,
            displayName,
            EquipmentInputKinds,
            evidenceDomain);

    private static CapabilityDefinition ProjectConfiguration(
        string id,
        string displayName) =>
        new(
            id,
            "Project Deployment",
            displayName,
            ProjectInputKinds,
            CapabilityEvidenceDomain
                .ProjectConfiguration);

    private static CapabilityDefinition ProjectAnalysis(
        string id,
        string displayName) =>
        new(
            id,
            "Project Analysis",
            displayName,
            ProjectInputKinds,
            CapabilityEvidenceDomain
                .ProjectAnalysisRule);
}
