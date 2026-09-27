using System.Text.Json;
using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Equipment;

namespace Ganglion.Compiler;

public static partial class CanonicalArtifactSerializer
{
    private static void ValidateSchemaContract(
        CompiledGanglionArtifact artifact)
    {
        if (artifact.SchemaVersion == SchemaVersion)
        {
            if (artifact.EquipmentDefinition is not null ||
                artifact.EquipmentDefinitionVersion is not null ||
                artifact.EquipmentProjection is not null)
            {
                throw new InvalidOperationException(
                    "Schema-2 artifacts cannot contain Equipment semantic metadata.");
            }

            return;
        }

        if (artifact.SchemaVersion == EquipmentSchemaVersion)
        {
            if (artifact.EquipmentDefinition is null ||
                artifact.EquipmentDefinitionVersion is null ||
                artifact.EquipmentProjection is null)
            {
                throw new InvalidOperationException(
                    "Schema-3 artifacts require complete Equipment semantic metadata.");
            }

            if (artifact.ProcedureDefinitions is not null ||
                artifact.EquipmentProjection.Procedures is not null)
            {
                throw new InvalidOperationException(
                    "Schema-3 artifacts cannot contain Procedure metadata.");
            }

            if (!string.Equals(
                    artifact.AuthoringLanguageVersion,
                    GanglionCompiler.EquipmentAuthoringLanguageVersion,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Schema-3 Equipment artifacts require authoring language version 2.");
            }

            return;
        }

        if (artifact.SchemaVersion == ProcedureSchemaVersion)
        {
            if (artifact.EquipmentDefinition is null ||
                artifact.EquipmentDefinitionVersion is null ||
                artifact.EquipmentProjection is null ||
                artifact.ProcedureDefinitions is null ||
                artifact.EquipmentProjection.Procedures is null)
            {
                throw new InvalidOperationException(
                    "Schema-4 artifacts require complete Equipment and Procedure semantic metadata.");
            }

            if (!string.Equals(
                    artifact.AuthoringLanguageVersion,
                    GanglionCompiler.EquipmentAuthoringLanguageVersion,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Schema-4 Procedure artifacts require authoring language version 2.");
            }

            return;
        }

        throw new InvalidOperationException(
            "Unsupported compiled artifact schema version.");
    }

    private static EquipmentDefinition ReadEquipmentDefinition(
        JsonElement element)
    {
        var roles =
            element.GetProperty("roles")
                .EnumerateArray()
                .Select(item =>
                    new EquipmentRole(
                        new EquipmentRoleId(
                            item.GetString()
                            ?? throw new InvalidOperationException(
                                "Equipment role ID must be a string."))))
                .ToArray();

        var observations =
            element.GetProperty("observations")
                .EnumerateArray()
                .Select(item =>
                    new Observation(
                        new ObservationId(
                            RequiredString(
                                item,
                                "id")),
                        new EquipmentRoleId(
                            RequiredString(
                                item,
                                "role")),
                        Enum.Parse<ObservationSemantics>(
                            RequiredString(
                                item,
                                "semantics"),
                            false)))
                .ToArray();

        var conditions =
            element.GetProperty("conditions")
                .EnumerateArray()
                .Select(item =>
                    new Condition(
                        new ConditionId(
                            RequiredString(
                                item,
                                "id")),
                        new ObservationId(
                            RequiredString(
                                item,
                                "sourceObservation"))))
                .ToArray();

        var operations =
            element.GetProperty("operations")
                .EnumerateArray()
                .Select(item =>
                    new Operation(
                        new OperationId(
                            RequiredString(
                                item,
                                "id")),
                        new EquipmentRoleId(
                            RequiredString(
                                item,
                                "targetRole")),
                        RequiredString(
                            item,
                            "intentType"),
                        RequiredString(
                            item,
                            "resource"),
                        RequiredString(
                            item,
                            "payload"),
                        item.GetProperty(
                                "priority")
                            .GetInt32()))
                .ToArray();

        var relations =
            element.GetProperty("relations")
                .EnumerateArray()
                .Select(item =>
                    new EquipmentRelation(
                        new EquipmentSubjectRef(
                            Enum.Parse<EquipmentSubjectKind>(
                                RequiredString(
                                    item,
                                    "sourceKind"),
                                false),
                            RequiredString(
                                item,
                                "source")),
                        Enum.Parse<EquipmentRelationKind>(
                            RequiredString(
                                item,
                                "kind"),
                            false),
                        new EquipmentSubjectRef(
                            Enum.Parse<EquipmentSubjectKind>(
                                RequiredString(
                                    item,
                                    "targetKind"),
                                false),
                            RequiredString(
                                item,
                                "target"))))
                .ToArray();

        return new EquipmentDefinition(
            RequiredString(
                element,
                "name"),
            roles,
            observations,
            conditions,
            operations,
            relations);
    }

    private static IReadOnlyList<ProcedureDefinition> ReadProcedureDefinitions(
        JsonElement element)
    {
        return element
            .EnumerateArray()
            .Select(item =>
            {
                var steps =
                    item.GetProperty("steps")
                        .EnumerateArray()
                        .Select(step =>
                        {
                            var kind =
                                Enum.Parse<ProcedureStepKind>(
                                    RequiredString(
                                        step,
                                        "kind"),
                                    false);

                            return kind switch
                            {
                                ProcedureStepKind.InvokeOperation =>
                                    (ProcedureStep)
                                    new InvokeOperationStep(
                                        new OperationId(
                                            RequiredString(
                                                step,
                                                "operationId"))),

                                ProcedureStepKind.AwaitCondition =>
                                    new AwaitConditionStep(
                                        new ConditionId(
                                            RequiredString(
                                                step,
                                                "conditionId"))),

                                ProcedureStepKind.AwaitConditionWithin =>
                                    new AwaitConditionWithinStep(
                                        new ConditionId(
                                            RequiredString(
                                                step,
                                                "conditionId")),
                                        step.GetProperty(
                                                "maxLogicalNanoseconds")
                                            .GetInt64()),

                                ProcedureStepKind.Complete =>
                                    new CompleteProcedureStep(),

                                ProcedureStepKind.Fail =>
                                    new FailProcedureStep(
                                        RequiredString(
                                            step,
                                            "reason")),

                                _ =>
                                    throw new InvalidOperationException(
                                        "Unsupported Procedure step kind."),
                            };
                        })
                        .ToArray();

                return new ProcedureDefinition(
                    new ProcedureDefinitionId(
                        RequiredString(
                            item,
                            "id")),
                    steps);
            })
            .OrderBy(
                static item => item.Id.Value,
                StringComparer.Ordinal)
            .ToArray();
    }

    private static EquipmentProjection ReadEquipmentProjection(
        JsonElement element)
    {
        var roles =
            element.GetProperty("roles")
                .EnumerateArray()
                .Select(item =>
                    new EquipmentRoleProjection(
                        new EquipmentRoleId(
                            RequiredString(
                                item,
                                "roleId")),
                        item.GetProperty(
                                "ownedSubjects")
                            .EnumerateArray()
                            .Select(subject =>
                                new EquipmentSubjectRef(
                                    Enum.Parse<EquipmentSubjectKind>(
                                        RequiredString(
                                            subject,
                                            "kind"),
                                        false),
                                    RequiredString(
                                        subject,
                                        "value")))
                            .ToArray()))
                .ToArray();

        var observations =
            element.GetProperty("observations")
                .EnumerateArray()
                .Select(item =>
                    new EquipmentObservationProjection(
                        new ObservationId(
                            RequiredString(
                                item,
                                "observationId")),
                        new SemanticInputBindingId(
                            RequiredString(
                                item,
                                "bindingId")),
                        new NeuronId(
                            RequiredString(
                                item,
                                "trueSource")),
                        new NeuronId(
                            RequiredString(
                                item,
                                "falseSource")),
                        new NeuronId(
                            RequiredString(
                                item,
                                "unknownSource"))))
                .ToArray();

        var conditions =
            element.GetProperty("conditions")
                .EnumerateArray()
                .Select(item =>
                    new EquipmentConditionProjection(
                        new ConditionId(
                            RequiredString(
                                item,
                                "conditionId")),
                        new ObservationId(
                            RequiredString(
                                item,
                                "sourceObservationId")),
                        new NeuronId(
                            RequiredString(
                                item,
                                "positiveEvidence")),
                        new NeuronId(
                            RequiredString(
                                item,
                                "negativeEvidence")),
                        new NeuronId(
                            RequiredString(
                                item,
                                "unknownEvidence"))))
                .ToArray();

        var operations =
            element.GetProperty("operations")
                .EnumerateArray()
                .Select(item =>
                    new EquipmentOperationProjection(
                        new OperationId(
                            RequiredString(
                                item,
                                "operationId")),
                        new SemanticInputBindingId(
                            RequiredString(
                                item,
                                "invocationBindingId")),
                        new NeuronId(
                            RequiredString(
                                item,
                                "invocationSource")),
                        new NeuronId(
                            RequiredString(
                                item,
                                "actionSource")),
                        item.GetProperty(
                                "actionBindingIds")
                            .EnumerateArray()
                            .Select(binding =>
                                new ActionBindingId(
                                    binding.GetString()
                                    ?? throw new InvalidOperationException(
                                        "Equipment action binding ID must be a string.")))
                            .ToArray()))
                .ToArray();

        IReadOnlyList<ProcedureProjection>? procedures =
            null;

        if (element.TryGetProperty(
                "procedures",
                out var procedureElement))
        {
            procedures =
                procedureElement
                    .EnumerateArray()
                    .Select(item =>
                        new ProcedureProjection(
                            new ProcedureDefinitionId(
                                RequiredString(
                                    item,
                                    "procedureId")),
                            item.GetProperty(
                                    "steps")
                                .EnumerateArray()
                                .Select(step =>
                                    new ProcedureStepProjection(
                                        step.GetProperty(
                                                "stepIndex")
                                            .GetInt32(),
                                        Enum.Parse<ProcedureStepKind>(
                                            RequiredString(
                                                step,
                                                "kind"),
                                            false),
                                        step.TryGetProperty(
                                                "operationId",
                                                out var operationId)
                                            ? new OperationId(
                                                operationId.GetString()!)
                                            : null,
                                        step.TryGetProperty(
                                                "operationInvocationBindingId",
                                                out var bindingId)
                                            ? new SemanticInputBindingId(
                                                bindingId.GetString()!)
                                            : null,
                                        step.TryGetProperty(
                                                "conditionId",
                                                out var conditionId)
                                            ? new ConditionId(
                                                conditionId.GetString()!)
                                            : null,
                                        step.TryGetProperty(
                                                "positiveEvidence",
                                                out var positive)
                                            ? new NeuronId(
                                                positive.GetString()!)
                                            : null,
                                        step.TryGetProperty(
                                                "negativeEvidence",
                                                out var negative)
                                            ? new NeuronId(
                                                negative.GetString()!)
                                            : null,
                                        step.TryGetProperty(
                                                "unknownEvidence",
                                                out var unknown)
                                            ? new NeuronId(
                                                unknown.GetString()!)
                                            : null,
                                        step.TryGetProperty(
                                                "maxLogicalNanoseconds",
                                                out var max)
                                            ? max.GetInt64()
                                            : null))
                                .OrderBy(
                                    static step => step.StepIndex)
                                .ToArray()))
                    .OrderBy(
                        static item => item.ProcedureId.Value,
                        StringComparer.Ordinal)
                    .ToArray();
        }

        return new EquipmentProjection(
            roles,
            observations,
            conditions,
            operations,
            procedures);
    }
}
