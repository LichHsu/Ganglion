using System.Globalization;
using Ganglion.Authoring;
using Ganglion.Compiler;

namespace Ganglion.Analysis;

public static partial class CapabilityUsageAnalyzer
{
    public static CapabilityUsageAnalysisResult AnalyzeEquipmentV2(
        GanglionCompilation compilation)
    {
        ArgumentNullException.ThrowIfNull(
            compilation);

        var compiled =
            GanglionCompiler.CompileEquipmentArtifact(
                compilation);

        if (!compiled.Success ||
            compiled.Artifact is null)
        {
            return new CapabilityUsageAnalysisResult(
                compiled.Diagnostics,
                null);
        }

        var parsedUnits =
            compilation.Sources
                .Select(
                    source =>
                        GanglionParser.Parse(
                            source))
                .ToArray();

        var parsedEquipment =
            parsedUnits
                .Where(
                    static syntax =>
                        syntax.LanguageVersion == 2 &&
                        syntax.Equipment is not null)
                .Select(
                    static syntax =>
                        syntax.Equipment!)
                .ToArray();

        if (parsedEquipment.Length != 1 ||
            parsedUnits.Any(
                static syntax =>
                    syntax.LanguageVersion != 2 ||
                    syntax.Equipment is null ||
                    syntax.Diagnostics.Any(
                        static diagnostic =>
                            diagnostic.Severity ==
                            DiagnosticSeverity.Error)))
        {
            throw new InvalidOperationException(
                "Successful Equipment v2 compilation produced inconsistent parsed syntax.");
        }

        var equipment =
            parsedEquipment[0];

        var occurrences =
            CreateOccurrenceMap(
                CapabilityInputKind.EquipmentV2);

        CollectEquipmentOccurrences(
            equipment,
            occurrences);

        var artifact =
            compiled.Artifact;

        var equipmentDefinitionVersion =
            artifact.EquipmentDefinitionVersion?.Value ??
            throw new InvalidOperationException(
                "Successful Equipment v2 compilation must provide EquipmentDefinitionVersion.");

        var report =
            CapabilityUsageReport.Create(
                CapabilityCatalogV1.Current,
                CapabilityInputKind.EquipmentV2,
                artifact.ArtifactVersion.Value,
                artifact.Network.Version.Value,
                equipmentDefinitionVersion,
                BuildAssessments(
                    CapabilityInputKind.EquipmentV2,
                    occurrences),
                BuildEquipmentEntities(
                        equipment)
                    .Append(
                        BuildNetworkEntity(
                            artifact,
                            verification: null)),
                BuildEquipmentRelationships(
                    equipment),
                BuildEquipmentMetrics(
                        equipment)
                    .Concat(
                        BuildExecutableMetrics(
                            artifact,
                            verification: null)));

        return new CapabilityUsageAnalysisResult(
            compiled.Diagnostics,
            report);
    }

    private static void CollectEquipmentOccurrences(
        EquipmentSyntax equipment,
        IDictionary<string, List<string>> occurrences)
    {
        foreach (var declaration in
                 equipment.Declarations)
        {
            switch (declaration)
            {
                case EquipmentRoleDeclarationSyntax role:
                    AddOccurrence(
                        occurrences,
                        CapabilityIds.EquipmentRole,
                        SubjectId(
                            equipment.Name,
                            role.Name));
                    break;

                case EquipmentObservationDeclarationSyntax observation:
                    AddOccurrence(
                        occurrences,
                        observation.Mode ==
                            EquipmentObservationModeSyntax.Edge
                            ? CapabilityIds
                                .EquipmentObservationEdge
                            : CapabilityIds
                                .EquipmentObservationLevel,
                        SubjectId(
                            equipment.Name,
                            observation.Name));
                    break;

                case EquipmentConditionDeclarationSyntax condition:
                    AddOccurrence(
                        occurrences,
                        CapabilityIds.EquipmentCondition,
                        SubjectId(
                            equipment.Name,
                            condition.Name));
                    break;

                case EquipmentOperationDeclarationSyntax operation:
                    AddOccurrence(
                        occurrences,
                        CapabilityIds.EquipmentOperation,
                        SubjectId(
                            equipment.Name,
                            operation.Name));
                    break;

                case EquipmentProcedureDeclarationSyntax procedure:
                    AddOccurrence(
                        occurrences,
                        CapabilityIds.EquipmentProcedure,
                        SubjectId(
                            equipment.Name,
                            procedure.Name));

                    for (var stepIndex = 0;
                         stepIndex < procedure.Steps.Count;
                         stepIndex++)
                    {
                        AddOccurrence(
                            occurrences,
                            CapabilityIdFor(
                                procedure.Steps[
                                    stepIndex]),
                            ProcedureStepEvidenceId(
                                equipment.Name,
                                procedure.Name,
                                stepIndex));
                    }

                    break;

                default:
                    throw new InvalidOperationException(
                        $"Unsupported Equipment v2 declaration type '{declaration.GetType().Name}'.");
            }
        }
    }

    private static Dictionary<string, List<string>> CreateOccurrenceMap(
        CapabilityInputKind inputKind)
    {
        return CapabilityCatalogV1.Current
            .Capabilities
            .Where(
                definition =>
                    definition
                        .ApplicableInputKinds
                        .Contains(
                            inputKind))
            .ToDictionary(
                static definition =>
                    definition.Id,
                static _ =>
                    new List<string>(),
                StringComparer.Ordinal);
    }

    private static CapabilityAssessment[] BuildAssessments(
        CapabilityInputKind inputKind,
        IReadOnlyDictionary<string, List<string>> occurrences)
    {
        return CapabilityCatalogV1.Current
            .Capabilities
            .Select(
                definition =>
                {
                    if (!definition
                            .ApplicableInputKinds
                            .Contains(
                                inputKind))
                    {
                        return new CapabilityAssessment(
                            definition.Id,
                            CapabilityApplicability
                                .NotApplicable,
                            CapabilityEvidenceAvailability
                                .Unavailable,
                            CapabilityUsageState
                                .Undetermined,
                            0);
                    }

                    var evidence =
                        occurrences[
                            definition.Id];

                    return new CapabilityAssessment(
                        definition.Id,
                        CapabilityApplicability.Applicable,
                        CapabilityEvidenceAvailability.Complete,
                        evidence.Count == 0
                            ? CapabilityUsageState.NotUsed
                            : CapabilityUsageState.Used,
                        evidence.Count,
                        evidence.Count == 0
                            ? null
                            : evidence);
                })
            .ToArray();
    }

    private static CapabilityEntityProfile[] BuildEquipmentEntities(
        EquipmentSyntax equipment)
    {
        var procedures =
            equipment.Declarations
                .OfType<EquipmentProcedureDeclarationSyntax>()
                .ToArray();

        var operationReferenceCounts =
            procedures
                .SelectMany(
                    static procedure =>
                        procedure.Steps
                            .OfType<ProcedureInvokeStepSyntax>())
                .GroupBy(
                    static step =>
                        step.OperationName,
                    StringComparer.Ordinal)
                .ToDictionary(
                    static group =>
                        group.Key,
                    static group =>
                        group.Count(),
                    StringComparer.Ordinal);

        var conditionReferenceCounts =
            procedures
                .SelectMany(
                    static procedure =>
                        procedure.Steps)
                .Select(
                    static step =>
                        step switch
                        {
                            ProcedureAwaitStepSyntax awaitStep =>
                                awaitStep.ConditionName,
                            ProcedureAwaitWithinStepSyntax bounded =>
                                bounded.ConditionName,
                            _ =>
                                null,
                        })
                .Where(
                    static name =>
                        name is not null)
                .GroupBy(
                    static name =>
                        name!,
                    StringComparer.Ordinal)
                .ToDictionary(
                    static group =>
                        group.Key,
                    static group =>
                        group.Count(),
                    StringComparer.Ordinal);

        var entities =
            new List<CapabilityEntityProfile>
            {
                new(
                    CapabilityEntityKind.Equipment,
                    equipment.Name,
                    []),
            };

        foreach (var role in
                 equipment.Declarations
                     .OfType<EquipmentRoleDeclarationSyntax>())
        {
            var observationCount =
                equipment.Declarations
                    .OfType<EquipmentObservationDeclarationSyntax>()
                    .Count(
                        item =>
                            string.Equals(
                                item.RoleName,
                                role.Name,
                                StringComparison.Ordinal));

            var operationCount =
                equipment.Declarations
                    .OfType<EquipmentOperationDeclarationSyntax>()
                    .Count(
                        item =>
                            string.Equals(
                                item.RoleName,
                                role.Name,
                                StringComparison.Ordinal));

            entities.Add(
                new CapabilityEntityProfile(
                    CapabilityEntityKind.Role,
                    SubjectId(
                        equipment.Name,
                        role.Name),
                    [
                        CountMetric(
                            "role.observation.count",
                            observationCount),
                        CountMetric(
                            "role.operation.count",
                            operationCount),
                    ]));
        }

        foreach (var observation in
                 equipment.Declarations
                     .OfType<EquipmentObservationDeclarationSyntax>())
        {
            entities.Add(
                new CapabilityEntityProfile(
                    CapabilityEntityKind.Observation,
                    SubjectId(
                        equipment.Name,
                        observation.Name),
                    []));
        }

        foreach (var condition in
                 equipment.Declarations
                     .OfType<EquipmentConditionDeclarationSyntax>())
        {
            entities.Add(
                new CapabilityEntityProfile(
                    CapabilityEntityKind.Condition,
                    SubjectId(
                        equipment.Name,
                        condition.Name),
                    [
                        CountMetric(
                            "condition.procedure-reference.count",
                            conditionReferenceCounts
                                .GetValueOrDefault(
                                    condition.Name)),
                    ]));
        }

        foreach (var operation in
                 equipment.Declarations
                     .OfType<EquipmentOperationDeclarationSyntax>())
        {
            entities.Add(
                new CapabilityEntityProfile(
                    CapabilityEntityKind.Operation,
                    SubjectId(
                        equipment.Name,
                        operation.Name),
                    [
                        CountMetric(
                            "operation.procedure-reference.count",
                            operationReferenceCounts
                                .GetValueOrDefault(
                                    operation.Name)),
                    ]));
        }

        foreach (var procedure in procedures)
        {
            entities.Add(
                new CapabilityEntityProfile(
                    CapabilityEntityKind.Procedure,
                    SubjectId(
                        equipment.Name,
                        procedure.Name),
                    ProcedureMetrics(
                        procedure)));
        }

        return entities.ToArray();
    }

    private static CapabilityRelationship[] BuildEquipmentRelationships(
        EquipmentSyntax equipment)
    {
        var relationships =
            new List<CapabilityRelationship>();

        foreach (var observation in
                 equipment.Declarations
                     .OfType<EquipmentObservationDeclarationSyntax>())
        {
            relationships.Add(
                new CapabilityRelationship(
                    CapabilityRelationshipKind
                        .ObservationOnRole,
                    SubjectId(
                        equipment.Name,
                        observation.Name),
                    SubjectId(
                        equipment.Name,
                        observation.RoleName)));
        }

        foreach (var condition in
                 equipment.Declarations
                     .OfType<EquipmentConditionDeclarationSyntax>())
        {
            relationships.Add(
                new CapabilityRelationship(
                    CapabilityRelationshipKind
                        .ConditionFromObservation,
                    SubjectId(
                        equipment.Name,
                        condition.Name),
                    SubjectId(
                        equipment.Name,
                        condition.ObservationName)));
        }

        foreach (var operation in
                 equipment.Declarations
                     .OfType<EquipmentOperationDeclarationSyntax>())
        {
            relationships.Add(
                new CapabilityRelationship(
                    CapabilityRelationshipKind
                        .OperationOnRole,
                    SubjectId(
                        equipment.Name,
                        operation.Name),
                    SubjectId(
                        equipment.Name,
                        operation.RoleName)));
        }

        foreach (var procedure in
                 equipment.Declarations
                     .OfType<EquipmentProcedureDeclarationSyntax>())
        {
            var procedureId =
                SubjectId(
                    equipment.Name,
                    procedure.Name);

            for (var stepIndex = 0;
                 stepIndex < procedure.Steps.Count;
                 stepIndex++)
            {
                switch (procedure.Steps[
                            stepIndex])
                {
                    case ProcedureInvokeStepSyntax invoke:
                        relationships.Add(
                            new CapabilityRelationship(
                                CapabilityRelationshipKind
                                    .ProcedureInvokesOperation,
                                procedureId,
                                SubjectId(
                                    equipment.Name,
                                    invoke.OperationName),
                                stepIndex));
                        break;

                    case ProcedureAwaitStepSyntax awaitStep:
                        relationships.Add(
                            new CapabilityRelationship(
                                CapabilityRelationshipKind
                                    .ProcedureAwaitsCondition,
                                procedureId,
                                SubjectId(
                                    equipment.Name,
                                    awaitStep.ConditionName),
                                stepIndex));
                        break;

                    case ProcedureAwaitWithinStepSyntax bounded:
                        relationships.Add(
                            new CapabilityRelationship(
                                CapabilityRelationshipKind
                                    .ProcedureAwaitsCondition,
                                procedureId,
                                SubjectId(
                                    equipment.Name,
                                    bounded.ConditionName),
                                stepIndex));
                        break;
                }
            }
        }

        return relationships.ToArray();
    }

    private static CapabilityMetric[] BuildEquipmentMetrics(
        EquipmentSyntax equipment)
    {
        var procedures =
            equipment.Declarations
                .OfType<EquipmentProcedureDeclarationSyntax>()
                .ToArray();

        var steps =
            procedures
                .SelectMany(
                    static procedure =>
                        procedure.Steps)
                .ToArray();

        var invokedOperations =
            steps
                .OfType<ProcedureInvokeStepSyntax>()
                .Select(
                    static step =>
                        step.OperationName)
                .Distinct(
                    StringComparer.Ordinal)
                .Count();

        var referencedConditions =
            steps
                .Select(
                    static step =>
                        step switch
                        {
                            ProcedureAwaitStepSyntax awaitStep =>
                                awaitStep.ConditionName,
                            ProcedureAwaitWithinStepSyntax bounded =>
                                bounded.ConditionName,
                            _ =>
                                null,
                        })
                .Where(
                    static name =>
                        name is not null)
                .Distinct(
                    StringComparer.Ordinal)
                .Count();

        var metrics =
            new List<CapabilityMetric>
            {
                CountMetric(
                    "equipment.role.count",
                    equipment.Declarations
                        .OfType<EquipmentRoleDeclarationSyntax>()
                        .Count()),
                CountMetric(
                    "equipment.observation.count",
                    equipment.Declarations
                        .OfType<EquipmentObservationDeclarationSyntax>()
                        .Count()),
                CountMetric(
                    "equipment.condition.count",
                    equipment.Declarations
                        .OfType<EquipmentConditionDeclarationSyntax>()
                        .Count()),
                CountMetric(
                    "equipment.operation.count",
                    equipment.Declarations
                        .OfType<EquipmentOperationDeclarationSyntax>()
                        .Count()),
                CountMetric(
                    "equipment.procedure.count",
                    procedures.Length),
                CountMetric(
                    "procedure.step.count",
                    steps.Length),
                CountMetric(
                    "procedure.step.max",
                    procedures.Length == 0
                        ? 0
                        : procedures.Max(
                            static procedure =>
                                procedure.Steps.Count)),
                CountMetric(
                    "procedure.invoke.count",
                    steps
                        .OfType<ProcedureInvokeStepSyntax>()
                        .Count()),
                CountMetric(
                    "procedure.await.count",
                    steps
                        .OfType<ProcedureAwaitStepSyntax>()
                        .Count()),
                CountMetric(
                    "procedure.await-within.count",
                    steps
                        .OfType<ProcedureAwaitWithinStepSyntax>()
                        .Count()),
                CountMetric(
                    "procedure.complete.count",
                    steps
                        .OfType<ProcedureCompleteStepSyntax>()
                        .Count()),
                CountMetric(
                    "procedure.fail.count",
                    steps
                        .OfType<ProcedureFailStepSyntax>()
                        .Count()),
                CountMetric(
                    "procedure.referenced-operation.distinct-count",
                    invokedOperations),
                CountMetric(
                    "procedure.referenced-condition.distinct-count",
                    referencedConditions),
            };

        var boundedDurations =
            steps
                .OfType<ProcedureAwaitWithinStepSyntax>()
                .Select(
                    static step =>
                        long.Parse(
                            step.MaxLogicalNanosecondsText,
                            NumberStyles.None,
                            CultureInfo.InvariantCulture))
                .ToArray();

        if (boundedDurations.Length > 0)
        {
            metrics.Add(
                NanosecondsMetric(
                    "procedure.await-within.max-logical-nanoseconds",
                    boundedDurations.Max()));
        }

        return metrics.ToArray();
    }

    private static CapabilityMetric[] ProcedureMetrics(
        EquipmentProcedureDeclarationSyntax procedure)
    {
        var invokedOperations =
            procedure.Steps
                .OfType<ProcedureInvokeStepSyntax>()
                .Select(
                    static step =>
                        step.OperationName)
                .Distinct(
                    StringComparer.Ordinal)
                .Count();

        var referencedConditions =
            procedure.Steps
                .Select(
                    static step =>
                        step switch
                        {
                            ProcedureAwaitStepSyntax awaitStep =>
                                awaitStep.ConditionName,
                            ProcedureAwaitWithinStepSyntax bounded =>
                                bounded.ConditionName,
                            _ =>
                                null,
                        })
                .Where(
                    static name =>
                        name is not null)
                .Distinct(
                    StringComparer.Ordinal)
                .Count();

        var metrics =
            new List<CapabilityMetric>
            {
                CountMetric(
                    "procedure.step.count",
                    procedure.Steps.Count),
                CountMetric(
                    "procedure.invoke.count",
                    procedure.Steps
                        .OfType<ProcedureInvokeStepSyntax>()
                        .Count()),
                CountMetric(
                    "procedure.await.count",
                    procedure.Steps
                        .OfType<ProcedureAwaitStepSyntax>()
                        .Count()),
                CountMetric(
                    "procedure.await-within.count",
                    procedure.Steps
                        .OfType<ProcedureAwaitWithinStepSyntax>()
                        .Count()),
                CountMetric(
                    "procedure.complete.count",
                    procedure.Steps
                        .OfType<ProcedureCompleteStepSyntax>()
                        .Count()),
                CountMetric(
                    "procedure.fail.count",
                    procedure.Steps
                        .OfType<ProcedureFailStepSyntax>()
                        .Count()),
                CountMetric(
                    "procedure.referenced-operation.distinct-count",
                    invokedOperations),
                CountMetric(
                    "procedure.referenced-condition.distinct-count",
                    referencedConditions),
            };

        var boundedDurations =
            procedure.Steps
                .OfType<ProcedureAwaitWithinStepSyntax>()
                .Select(
                    static step =>
                        long.Parse(
                            step.MaxLogicalNanosecondsText,
                            NumberStyles.None,
                            CultureInfo.InvariantCulture))
                .ToArray();

        if (boundedDurations.Length > 0)
        {
            metrics.Add(
                NanosecondsMetric(
                    "procedure.await-within.max-logical-nanoseconds",
                    boundedDurations.Max()));
        }

        return metrics.ToArray();
    }

    private static string CapabilityIdFor(
        ProcedureStepSyntax step) =>
        step switch
        {
            ProcedureInvokeStepSyntax =>
                CapabilityIds.ProcedureInvoke,
            ProcedureAwaitStepSyntax =>
                CapabilityIds.ProcedureAwait,
            ProcedureAwaitWithinStepSyntax =>
                CapabilityIds.ProcedureAwaitWithin,
            ProcedureCompleteStepSyntax =>
                CapabilityIds.ProcedureComplete,
            ProcedureFailStepSyntax =>
                CapabilityIds.ProcedureFail,
            _ =>
                throw new InvalidOperationException(
                    $"Unsupported Procedure step type '{step.GetType().Name}'."),
        };

    private static void AddOccurrence(
        IDictionary<string, List<string>> occurrences,
        string capabilityId,
        string evidenceId)
    {
        occurrences[
            capabilityId]
            .Add(
                evidenceId);
    }

    private static string SubjectId(
        string equipmentName,
        string localName) =>
        $"{equipmentName}::{localName}";

    private static string ProcedureStepEvidenceId(
        string equipmentName,
        string procedureName,
        int stepIndex) =>
        $"{SubjectId(equipmentName, procedureName)}#step:{stepIndex.ToString("D4", CultureInfo.InvariantCulture)}";

    private static CapabilityMetric CountMetric(
        string id,
        long value) =>
        new(
            id,
            value,
            CapabilityMetricUnit.Count);

    private static CapabilityMetric NanosecondsMetric(
        string id,
        long value) =>
        new(
            id,
            value,
            CapabilityMetricUnit
                .LogicalNanoseconds);
}
