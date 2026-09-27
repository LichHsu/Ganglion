using System.Text.Json;
using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Equipment;

namespace Ganglion.Compiler;

internal static partial class CanonicalHashing
{
    public static EquipmentDefinitionVersion ComputeEquipmentDefinitionVersion(
        EquipmentDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var bytes =
            WriteCanonical(
                writer =>
                    WriteEquipmentDefinitionValue(
                        writer,
                        definition));

        return new EquipmentDefinitionVersion(
            Hash(bytes));
    }

    public static EquipmentDefinitionVersion ComputeProcedureEquipmentDefinitionVersion(
        EquipmentDefinition definition,
        IEnumerable<ProcedureDefinition> procedures)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(procedures);

        var bytes =
            WriteCanonical(
                writer =>
                {
                    writer.WriteStartObject();
                    WriteEquipmentDefinition(
                        writer,
                        definition);
                    WriteProcedureDefinitions(
                        writer,
                        procedures);
                    writer.WriteEndObject();
                });

        return new EquipmentDefinitionVersion(
            Hash(bytes));
    }

    public static ArtifactVersion ComputeEquipmentArtifactVersion(
        string authoringLanguageVersion,
        string compilerVersion,
        string standardLibraryVersion,
        string runtimeSemanticVersion,
        EquipmentDefinitionVersion equipmentDefinitionVersion,
        EquipmentDefinition equipmentDefinition,
        EquipmentProjection equipmentProjection,
        NetworkDefinition network,
        IEnumerable<BooleanSensoryBinding> sensoryBindings,
        IEnumerable<ActionBinding> actionBindings)
    {
        ArgumentNullException.ThrowIfNull(equipmentDefinition);
        ArgumentNullException.ThrowIfNull(equipmentProjection);
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(sensoryBindings);
        ArgumentNullException.ThrowIfNull(actionBindings);

        var bytes =
            WriteCanonical(writer =>
            {
                writer.WriteStartObject();
                writer.WriteNumber(
                    "artifactSchemaVersion",
                    CanonicalArtifactSerializer.EquipmentSchemaVersion);
                writer.WriteString(
                    "authoringLanguageVersion",
                    authoringLanguageVersion);
                writer.WriteString(
                    "compilerVersion",
                    compilerVersion);
                writer.WriteString(
                    "standardLibraryVersion",
                    standardLibraryVersion);
                writer.WriteString(
                    "runtimeSemanticVersion",
                    runtimeSemanticVersion);
                writer.WriteString(
                    "equipmentDefinitionVersion",
                    equipmentDefinitionVersion.Value);

                WriteEquipmentDefinition(
                    writer,
                    equipmentDefinition);
                WriteEquipmentProjection(
                    writer,
                    equipmentProjection);
                WriteNetworkContent(
                    writer,
                    network.Neurons,
                    network.Synapses);
                WriteSensoryBindings(
                    writer,
                    sensoryBindings);
                WriteActionBindings(
                    writer,
                    actionBindings);

                writer.WriteEndObject();
            });

        return new ArtifactVersion(
            Hash(bytes));
    }

    public static ArtifactVersion ComputeProcedureEquipmentArtifactVersion(
        string authoringLanguageVersion,
        string compilerVersion,
        string standardLibraryVersion,
        string runtimeSemanticVersion,
        EquipmentDefinitionVersion equipmentDefinitionVersion,
        EquipmentDefinition equipmentDefinition,
        EquipmentProjection equipmentProjection,
        IReadOnlyList<ProcedureDefinition> procedures,
        NetworkDefinition network,
        IEnumerable<BooleanSensoryBinding> sensoryBindings,
        IEnumerable<ActionBinding> actionBindings)
    {
        ArgumentNullException.ThrowIfNull(equipmentDefinition);
        ArgumentNullException.ThrowIfNull(equipmentProjection);
        ArgumentNullException.ThrowIfNull(procedures);
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(sensoryBindings);
        ArgumentNullException.ThrowIfNull(actionBindings);

        var bytes =
            WriteCanonical(writer =>
            {
                writer.WriteStartObject();
                writer.WriteNumber(
                    "artifactSchemaVersion",
                    CanonicalArtifactSerializer.ProcedureSchemaVersion);
                writer.WriteString(
                    "authoringLanguageVersion",
                    authoringLanguageVersion);
                writer.WriteString(
                    "compilerVersion",
                    compilerVersion);
                writer.WriteString(
                    "standardLibraryVersion",
                    standardLibraryVersion);
                writer.WriteString(
                    "runtimeSemanticVersion",
                    runtimeSemanticVersion);
                writer.WriteString(
                    "equipmentDefinitionVersion",
                    equipmentDefinitionVersion.Value);

                WriteEquipmentDefinition(
                    writer,
                    equipmentDefinition);
                WriteEquipmentProjection(
                    writer,
                    equipmentProjection);
                WriteProcedureDefinitions(
                    writer,
                    procedures);
                WriteNetworkContent(
                    writer,
                    network.Neurons,
                    network.Synapses);
                WriteSensoryBindings(
                    writer,
                    sensoryBindings);
                WriteActionBindings(
                    writer,
                    actionBindings);

                writer.WriteEndObject();
            });

        return new ArtifactVersion(
            Hash(bytes));
    }

    internal static void WriteEquipmentDefinition(
        Utf8JsonWriter writer,
        EquipmentDefinition definition)
    {
        writer.WritePropertyName(
            "equipmentDefinition");

        WriteEquipmentDefinitionValue(
            writer,
            definition);
    }

    internal static void WriteEquipmentProjection(
        Utf8JsonWriter writer,
        EquipmentProjection projection)
    {
        writer.WritePropertyName(
            "equipmentProjection");

        writer.WriteStartObject();

        writer.WritePropertyName("roles");
        writer.WriteStartArray();
        foreach (var role in projection.Roles
                     .OrderBy(
                         static item => item.RoleId.Value,
                         StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString(
                "roleId",
                role.RoleId.Value);

            writer.WritePropertyName(
                "ownedSubjects");
            writer.WriteStartArray();
            foreach (var subject in role.OwnedSubjects
                         .OrderBy(static item => item.Kind)
                         .ThenBy(
                             static item => item.Value,
                             StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString(
                    "kind",
                    subject.Kind.ToString());
                writer.WriteString(
                    "value",
                    subject.Value);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();

            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        writer.WritePropertyName(
            "observations");
        writer.WriteStartArray();
        foreach (var observation in projection.Observations
                     .OrderBy(
                         static item => item.ObservationId.Value,
                         StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString(
                "observationId",
                observation.ObservationId.Value);
            writer.WriteString(
                "bindingId",
                observation.BindingId.Value);
            writer.WriteString(
                "trueSource",
                observation.TrueSourceNeuronId.Value);
            writer.WriteString(
                "falseSource",
                observation.FalseSourceNeuronId.Value);
            writer.WriteString(
                "unknownSource",
                observation.UnknownQualitySourceNeuronId.Value);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        writer.WritePropertyName(
            "conditions");
        writer.WriteStartArray();
        foreach (var condition in projection.Conditions
                     .OrderBy(
                         static item => item.ConditionId.Value,
                         StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString(
                "conditionId",
                condition.ConditionId.Value);
            writer.WriteString(
                "sourceObservationId",
                condition.SourceObservationId.Value);
            writer.WriteString(
                "positiveEvidence",
                condition.PositiveEvidenceNeuronId.Value);
            writer.WriteString(
                "negativeEvidence",
                condition.NegativeEvidenceNeuronId.Value);
            writer.WriteString(
                "unknownEvidence",
                condition.UnknownEvidenceNeuronId.Value);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        writer.WritePropertyName(
            "operations");
        writer.WriteStartArray();
        foreach (var operation in projection.Operations
                     .OrderBy(
                         static item => item.OperationId.Value,
                         StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString(
                "operationId",
                operation.OperationId.Value);
            writer.WriteString(
                "invocationBindingId",
                operation.InvocationBindingId.Value);
            writer.WriteString(
                "invocationSource",
                operation.InvocationSourceNeuronId.Value);
            writer.WriteString(
                "actionSource",
                operation.ActionSourceNeuronId.Value);

            writer.WritePropertyName(
                "actionBindingIds");
            writer.WriteStartArray();
            foreach (var actionBindingId in operation.ActionBindingIds
                         .OrderBy(
                             static id => id.Value,
                             StringComparer.Ordinal))
            {
                writer.WriteStringValue(
                    actionBindingId.Value);
            }
            writer.WriteEndArray();

            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        if (projection.Procedures is not null)
        {
            writer.WritePropertyName(
                "procedures");
            writer.WriteStartArray();

            foreach (var procedure in projection.Procedures
                         .OrderBy(
                             static item => item.ProcedureId.Value,
                             StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString(
                    "procedureId",
                    procedure.ProcedureId.Value);

                writer.WritePropertyName(
                    "steps");
                writer.WriteStartArray();

                foreach (var step in procedure.Steps
                             .OrderBy(
                                 static item => item.StepIndex))
                {
                    writer.WriteStartObject();
                    writer.WriteNumber(
                        "stepIndex",
                        step.StepIndex);
                    writer.WriteString(
                        "kind",
                        step.Kind.ToString());

                    if (step.OperationId is { } operationId)
                    {
                        writer.WriteString(
                            "operationId",
                            operationId.Value);
                    }

                    if (step.OperationInvocationBindingId is
                        { } invocationBindingId)
                    {
                        writer.WriteString(
                            "operationInvocationBindingId",
                            invocationBindingId.Value);
                    }

                    if (step.ConditionId is { } conditionId)
                    {
                        writer.WriteString(
                            "conditionId",
                            conditionId.Value);
                    }

                    if (step.PositiveEvidenceNeuronId is
                        { } positive)
                    {
                        writer.WriteString(
                            "positiveEvidence",
                            positive.Value);
                    }

                    if (step.NegativeEvidenceNeuronId is
                        { } negative)
                    {
                        writer.WriteString(
                            "negativeEvidence",
                            negative.Value);
                    }

                    if (step.UnknownEvidenceNeuronId is
                        { } unknown)
                    {
                        writer.WriteString(
                            "unknownEvidence",
                            unknown.Value);
                    }

                    if (step.MaxLogicalNanoseconds is
                        { } maxLogicalNanoseconds)
                    {
                        writer.WriteNumber(
                            "maxLogicalNanoseconds",
                            maxLogicalNanoseconds);
                    }

                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
        }

        writer.WriteEndObject();
    }

    internal static void WriteProcedureDefinitions(
        Utf8JsonWriter writer,
        IEnumerable<ProcedureDefinition> procedures)
    {
        writer.WritePropertyName(
            "procedureDefinitions");
        writer.WriteStartArray();

        foreach (var procedure in procedures
                     .OrderBy(
                         static item => item.Id.Value,
                         StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString(
                "id",
                procedure.Id.Value);

            writer.WritePropertyName(
                "steps");
            writer.WriteStartArray();

            foreach (var step in procedure.Steps)
            {
                writer.WriteStartObject();
                writer.WriteString(
                    "kind",
                    step.Kind.ToString());

                switch (step)
                {
                    case InvokeOperationStep invoke:
                        writer.WriteString(
                            "operationId",
                            invoke.OperationId.Value);
                        break;

                    case AwaitConditionStep awaitCondition:
                        writer.WriteString(
                            "conditionId",
                            awaitCondition.ConditionId.Value);
                        break;

                    case AwaitConditionWithinStep bounded:
                        writer.WriteString(
                            "conditionId",
                            bounded.ConditionId.Value);
                        writer.WriteNumber(
                            "maxLogicalNanoseconds",
                            bounded.MaxLogicalNanoseconds);
                        break;

                    case FailProcedureStep fail:
                        writer.WriteString(
                            "reason",
                            fail.Reason);
                        break;
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    private static void WriteEquipmentDefinitionValue(
        Utf8JsonWriter writer,
        EquipmentDefinition definition)
    {
        writer.WriteStartObject();
        writer.WriteString(
            "name",
            definition.Name);

        writer.WritePropertyName(
            "roles");
        writer.WriteStartArray();
        foreach (var role in definition.Roles
                     .OrderBy(
                         static item => item.Id.Value,
                         StringComparer.Ordinal))
        {
            writer.WriteStringValue(
                role.Id.Value);
        }
        writer.WriteEndArray();

        writer.WritePropertyName(
            "observations");
        writer.WriteStartArray();
        foreach (var observation in definition.Observations
                     .OrderBy(
                         static item => item.Id.Value,
                         StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString(
                "id",
                observation.Id.Value);
            writer.WriteString(
                "role",
                observation.RoleId.Value);
            writer.WriteString(
                "semantics",
                observation.Semantics.ToString());
            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        writer.WritePropertyName(
            "conditions");
        writer.WriteStartArray();
        foreach (var condition in definition.Conditions
                     .OrderBy(
                         static item => item.Id.Value,
                         StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString(
                "id",
                condition.Id.Value);
            writer.WriteString(
                "sourceObservation",
                condition.SourceObservationId.Value);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        writer.WritePropertyName(
            "operations");
        writer.WriteStartArray();
        foreach (var operation in definition.Operations
                     .OrderBy(
                         static item => item.Id.Value,
                         StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString(
                "id",
                operation.Id.Value);
            writer.WriteString(
                "targetRole",
                operation.TargetRoleId.Value);
            writer.WriteString(
                "intentType",
                operation.IntentType);
            writer.WriteString(
                "resource",
                operation.Resource);
            writer.WriteString(
                "payload",
                operation.Payload);
            writer.WriteNumber(
                "priority",
                operation.Priority);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        writer.WritePropertyName(
            "relations");
        writer.WriteStartArray();
        foreach (var relation in definition.Relations
                     .OrderBy(
                         static item => item.Source.Kind)
                     .ThenBy(
                         static item => item.Source.Value,
                         StringComparer.Ordinal)
                     .ThenBy(
                         static item => item.Kind)
                     .ThenBy(
                         static item => item.Target.Kind)
                     .ThenBy(
                         static item => item.Target.Value,
                         StringComparer.Ordinal))
        {
            writer.WriteStartObject();
            writer.WriteString(
                "sourceKind",
                relation.Source.Kind.ToString());
            writer.WriteString(
                "source",
                relation.Source.Value);
            writer.WriteString(
                "kind",
                relation.Kind.ToString());
            writer.WriteString(
                "targetKind",
                relation.Target.Kind.ToString());
            writer.WriteString(
                "target",
                relation.Target.Value);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();

        writer.WriteEndObject();
    }
}
