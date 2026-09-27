using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Core;
using Ganglion.Equipment;

namespace Ganglion.Compiler;

public static partial class GanglionCompiler
{
    public static CompilationResult CompileEquipmentArtifact(
        GanglionCompilation compilation)
    {
        ArgumentNullException.ThrowIfNull(compilation);

        var targetDiagnostics =
            new List<AuthoringDiagnostic>();

        ValidateTargetVersions(
            compilation.Options,
            targetDiagnostics);

        if (HasErrors(targetDiagnostics))
        {
            return new CompilationResult(
                SortDiagnostics(
                    targetDiagnostics),
                null);
        }

        var executable =
            CompileEquipmentExecutable(
                compilation);

        if (!executable.Success)
        {
            return new CompilationResult(
                executable.Diagnostics,
                null,
                null,
                executable.Network?.Version);
        }

        var hasProcedures =
            executable.Procedures is { Count: > 0 };

        var schemaVersion =
            hasProcedures
                ? CanonicalArtifactSerializer.ProcedureSchemaVersion
                : CanonicalArtifactSerializer.EquipmentSchemaVersion;

        var artifactVersion =
            hasProcedures
                ? CanonicalHashing
                    .ComputeProcedureEquipmentArtifactVersion(
                        EquipmentAuthoringLanguageVersion,
                        EquipmentCompilerVersion,
                        compilation.Options.StandardLibraryVersion,
                        compilation.Options.RuntimeSemanticVersion,
                        executable.DefinitionVersion!.Value,
                        executable.Definition!,
                        executable.Projection!,
                        executable.Procedures!,
                        executable.Network!,
                        executable.SensoryBindings,
                        executable.ActionBindings)
                : CanonicalHashing.ComputeEquipmentArtifactVersion(
                    EquipmentAuthoringLanguageVersion,
                    EquipmentCompilerVersion,
                    compilation.Options.StandardLibraryVersion,
                    compilation.Options.RuntimeSemanticVersion,
                    executable.DefinitionVersion!.Value,
                    executable.Definition!,
                    executable.Projection!,
                    executable.Network!,
                    executable.SensoryBindings,
                    executable.ActionBindings);

        var artifact =
            new CompiledGanglionArtifact(
                EquipmentAuthoringLanguageVersion,
                EquipmentCompilerVersion,
                compilation.Options.StandardLibraryVersion,
                compilation.Options.RuntimeSemanticVersion,
                artifactVersion,
                executable.Network!,
                executable.SensoryBindings,
                executable.ActionBindings,
                [],
                schemaVersion,
                executable.Definition,
                executable.DefinitionVersion,
                executable.Projection,
                hasProcedures
                    ? executable.Procedures
                    : null);

        return new CompilationResult(
            executable.Diagnostics,
            artifact,
            null,
            artifact.Network.Version);
    }

    public static EquipmentExecutableCompilationResult CompileEquipmentExecutable(
        GanglionCompilation compilation)
    {
        ArgumentNullException.ThrowIfNull(compilation);

        var semantic = CompileEquipmentSemantics(compilation);

        if (!semantic.Success)
        {
            return new EquipmentExecutableCompilationResult(
                semantic.Diagnostics,
                null,
                null,
                null,
                [],
                [],
                null);
        }

        var definition = semantic.Definition!;
        var definitionVersion = semantic.DefinitionVersion!.Value;

        var neurons = new List<NeuronDefinition>();
        var synapses = new List<SynapseDefinition>();
        var sensoryBindings = new List<BooleanSensoryBinding>();
        var actionBindings = new List<ActionBinding>();
        var observationProjections = new List<EquipmentObservationProjection>();
        var conditionProjections = new List<EquipmentConditionProjection>();
        var operationProjections = new List<EquipmentOperationProjection>();
        var procedureProjections = new List<ProcedureProjection>();

        foreach (var observation in definition.Observations
                     .OrderBy(static item => item.Id.Value, StringComparer.Ordinal))
        {
            var trueSource = GeneratedNeuronId(observation.Id.Value, "observation", "true");
            var falseSource = GeneratedNeuronId(observation.Id.Value, "observation", "false");
            var unknownSource = GeneratedNeuronId(observation.Id.Value, "observation", "unknown");

            neurons.Add(new NeuronDefinition(trueSource, 1m));
            neurons.Add(new NeuronDefinition(falseSource, 1m));
            neurons.Add(new NeuronDefinition(unknownSource, 1m));

            var bindingId = new SemanticInputBindingId(
                $"{observation.Id.Value}::$observation:input");

            sensoryBindings.Add(new BooleanSensoryBinding(
                bindingId,
                observation.Semantics == ObservationSemantics.Level
                    ? SensoryBindingMode.LevelWithReconciliation
                    : SensoryBindingMode.EdgeOnly,
                trueSource,
                falseSource,
                unknownSource));

            observationProjections.Add(new EquipmentObservationProjection(
                observation.Id,
                bindingId,
                trueSource,
                falseSource,
                unknownSource));
        }

        var observationProjectionById = observationProjections.ToDictionary(
            static item => item.ObservationId);

        foreach (var condition in definition.Conditions
                     .OrderBy(static item => item.Id.Value, StringComparer.Ordinal))
        {
            var observationProjection =
                observationProjectionById[condition.SourceObservationId];

            conditionProjections.Add(new EquipmentConditionProjection(
                condition.Id,
                condition.SourceObservationId,
                observationProjection.TrueSourceNeuronId,
                observationProjection.FalseSourceNeuronId,
                observationProjection.UnknownQualitySourceNeuronId));
        }

        foreach (var operation in definition.Operations
                     .OrderBy(static item => item.Id.Value, StringComparer.Ordinal))
        {
            var invocationSource = GeneratedNeuronId(
                operation.Id.Value,
                "operation",
                "invoke");

            var actionSource = GeneratedNeuronId(
                operation.Id.Value,
                "operation",
                "action");

            neurons.Add(new NeuronDefinition(invocationSource, 1m));
            neurons.Add(new NeuronDefinition(actionSource, 1m));

            synapses.Add(new SynapseDefinition(
                new SynapseId(
                    $"{operation.Id.Value}::$operation:invoke-to-action"),
                invocationSource,
                actionSource,
                1m,
                NcsTime.Zero));

            var invocationBindingId = new SemanticInputBindingId(
                $"{operation.Id.Value}::$operation:invoke");

            var actionBindingId = new ActionBindingId(
                $"{operation.Id.Value}::$operation:action");

            actionBindings.Add(new ActionBinding(
                actionBindingId,
                actionSource,
                operation.IntentType,
                new ResourceId(operation.Resource),
                operation.Payload,
                operation.Priority));

            operationProjections.Add(new EquipmentOperationProjection(
                operation.Id,
                invocationBindingId,
                invocationSource,
                actionSource,
                [actionBindingId]));
        }

        var operationProjectionById =
            operationProjections.ToDictionary(
                static item => item.OperationId);

        var conditionProjectionById =
            conditionProjections.ToDictionary(
                static item => item.ConditionId);

        foreach (var procedure in
                 (semantic.Procedures ?? [])
                     .OrderBy(
                         static item => item.Id.Value,
                         StringComparer.Ordinal))
        {
            var steps =
                new List<ProcedureStepProjection>();

            for (var index = 0;
                 index < procedure.Steps.Count;
                 index++)
            {
                var step =
                    procedure.Steps[index];

                switch (step)
                {
                    case InvokeOperationStep invoke:
                    {
                        var operationProjection =
                            operationProjectionById[
                                invoke.OperationId];

                        steps.Add(
                            new ProcedureStepProjection(
                                index,
                                step.Kind,
                                OperationId:
                                    invoke.OperationId,
                                OperationInvocationBindingId:
                                    operationProjection
                                        .InvocationBindingId));
                        break;
                    }

                    case AwaitConditionStep awaitCondition:
                    {
                        var conditionProjection =
                            conditionProjectionById[
                                awaitCondition.ConditionId];

                        steps.Add(
                            new ProcedureStepProjection(
                                index,
                                step.Kind,
                                ConditionId:
                                    awaitCondition.ConditionId,
                                PositiveEvidenceNeuronId:
                                    conditionProjection
                                        .PositiveEvidenceNeuronId,
                                NegativeEvidenceNeuronId:
                                    conditionProjection
                                        .NegativeEvidenceNeuronId,
                                UnknownEvidenceNeuronId:
                                    conditionProjection
                                        .UnknownEvidenceNeuronId));
                        break;
                    }

                    case AwaitConditionWithinStep bounded:
                    {
                        var conditionProjection =
                            conditionProjectionById[
                                bounded.ConditionId];

                        steps.Add(
                            new ProcedureStepProjection(
                                index,
                                step.Kind,
                                ConditionId:
                                    bounded.ConditionId,
                                PositiveEvidenceNeuronId:
                                    conditionProjection
                                        .PositiveEvidenceNeuronId,
                                NegativeEvidenceNeuronId:
                                    conditionProjection
                                        .NegativeEvidenceNeuronId,
                                UnknownEvidenceNeuronId:
                                    conditionProjection
                                        .UnknownEvidenceNeuronId,
                                MaxLogicalNanoseconds:
                                    bounded
                                        .MaxLogicalNanoseconds));
                        break;
                    }

                    case CompleteProcedureStep:
                    case FailProcedureStep:
                        steps.Add(
                            new ProcedureStepProjection(
                                index,
                                step.Kind));
                        break;
                }
            }

            procedureProjections.Add(
                new ProcedureProjection(
                    procedure.Id,
                    steps));
        }

        var networkVersion = CanonicalHashing.ComputeNetworkVersion(
            neurons,
            synapses,
            SupportedRuntimeSemanticVersion);

        NetworkDefinition network;

        try
        {
            network = new NetworkDefinition(
                networkVersion,
                neurons,
                synapses);
        }
        catch (Exception exception)
            when (exception is ArgumentException or
                  ArgumentOutOfRangeException or
                  OverflowException)
        {
            var diagnostics = semantic.Diagnostics
                .Concat(
                    [
                        new AuthoringDiagnostic(
                            CompilerDiagnosticCodes.NetworkValidationFailed,
                            DiagnosticSeverity.Error,
                            exception.Message,
                            string.Empty,
                            new SourceSpan(0, 0)),
                    ])
                .OrderBy(
                    static diagnostic => diagnostic,
                    AuthoringDiagnostic.DeterministicComparer)
                .ToArray();

            return new EquipmentExecutableCompilationResult(
                diagnostics,
                definition,
                definitionVersion,
                null,
                [],
                [],
                null);
        }

        var projection = new EquipmentProjection(
            definition.Roles
                .OrderBy(static role => role.Id.Value, StringComparer.Ordinal)
                .Select(role => new EquipmentRoleProjection(
                    role.Id,
                    OwnedSubjects(definition, role.Id)))
                .ToArray(),
            observationProjections
                .OrderBy(static item => item.ObservationId.Value, StringComparer.Ordinal)
                .ToArray(),
            conditionProjections
                .OrderBy(static item => item.ConditionId.Value, StringComparer.Ordinal)
                .ToArray(),
            operationProjections
                .OrderBy(static item => item.OperationId.Value, StringComparer.Ordinal)
                .ToArray(),
            procedureProjections.Count == 0
                ? null
                : procedureProjections
                    .OrderBy(
                        static item => item.ProcedureId.Value,
                        StringComparer.Ordinal)
                    .ToArray());

        return new EquipmentExecutableCompilationResult(
            semantic.Diagnostics,
            definition,
            definitionVersion,
            network,
            sensoryBindings
                .OrderBy(static binding => binding.Id.Value, StringComparer.Ordinal)
                .ToArray(),
            actionBindings
                .OrderBy(static binding => binding.Id.Value, StringComparer.Ordinal)
                .ToArray(),
            projection,
            semantic.Procedures);
    }

    private static IReadOnlyList<EquipmentSubjectRef> OwnedSubjects(
        EquipmentDefinition definition,
        EquipmentRoleId roleId)
    {
        var observationIds = definition.Observations
            .Where(observation => observation.RoleId == roleId)
            .Select(static observation => observation.Id)
            .ToHashSet();

        return definition.Observations
            .Where(observation => observation.RoleId == roleId)
            .Select(static observation => EquipmentSubjectRef.From(observation.Id))
            .Concat(
                definition.Conditions
                    .Where(condition =>
                        observationIds.Contains(condition.SourceObservationId))
                    .Select(static condition =>
                        EquipmentSubjectRef.From(condition.Id)))
            .Concat(
                definition.Operations
                    .Where(operation => operation.TargetRoleId == roleId)
                    .Select(static operation =>
                        EquipmentSubjectRef.From(operation.Id)))
            .OrderBy(static subject => subject.Kind)
            .ThenBy(static subject => subject.Value, StringComparer.Ordinal)
            .ToArray();
    }

    private static NeuronId GeneratedNeuronId(
        string semanticId,
        string category,
        string role) =>
        new($"{semanticId}::${category}:{role}");
}
