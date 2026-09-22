using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Compiler;
using Ganglion.Equipment;

namespace Ganglion.Hosting;

public sealed partial class GanglionRuntimeSession
{
    public EquipmentOperationProjection GetOperationProjection(
        OperationId operationId)
    {
        if (string.IsNullOrWhiteSpace(
                operationId.Value))
        {
            throw new ArgumentException(
                "Operation ID must be non-empty.",
                nameof(operationId));
        }

        var projection =
            artifact.EquipmentProjection
            ?? throw new InvalidOperationException(
                "The active artifact does not contain Equipment projection metadata.");

        var matches =
            projection.Operations
                .Where(operation =>
                    operation.OperationId ==
                    operationId)
                .Take(2)
                .ToArray();

        return matches.Length switch
        {
            1 => matches[0],
            0 => throw new InvalidOperationException(
                $"Operation '{operationId.Value}' is not declared by the active artifact."),
            _ => throw new InvalidOperationException(
                $"Operation '{operationId.Value}' has an ambiguous executable projection."),
        };
    }

    public IReadOnlyList<EquipmentSubjectRef> FindEquipmentSubjects(
        NeuronId generatedNeuronId)
    {
        if (string.IsNullOrWhiteSpace(
                generatedNeuronId.Value))
        {
            throw new ArgumentException(
                "Generated neuron ID must be non-empty.",
                nameof(generatedNeuronId));
        }

        var projection =
            artifact.EquipmentProjection
            ?? throw new InvalidOperationException(
                "The active artifact does not contain Equipment projection metadata.");

        var subjects =
            new List<EquipmentSubjectRef>();

        subjects.AddRange(
            projection.Observations
                .Where(item =>
                    item.TrueSourceNeuronId == generatedNeuronId ||
                    item.FalseSourceNeuronId == generatedNeuronId ||
                    item.UnknownQualitySourceNeuronId == generatedNeuronId)
                .Select(item =>
                    EquipmentSubjectRef.From(
                        item.ObservationId)));

        subjects.AddRange(
            projection.Conditions
                .Where(item =>
                    item.PositiveEvidenceNeuronId == generatedNeuronId ||
                    item.NegativeEvidenceNeuronId == generatedNeuronId ||
                    item.UnknownEvidenceNeuronId == generatedNeuronId)
                .Select(item =>
                    EquipmentSubjectRef.From(
                        item.ConditionId)));

        subjects.AddRange(
            projection.Operations
                .Where(item =>
                    item.InvocationSourceNeuronId == generatedNeuronId ||
                    item.ActionSourceNeuronId == generatedNeuronId)
                .Select(item =>
                    EquipmentSubjectRef.From(
                        item.OperationId)));

        return Array.AsReadOnly(
            subjects
                .Distinct()
                .OrderBy(static subject =>
                    subject.Kind)
                .ThenBy(static subject =>
                    subject.Value,
                    StringComparer.Ordinal)
                .ToArray());
    }

    public OperationInvocationCorrespondence ExplainOperationInvocation(
        OperationInvocationAdmission admission)
    {
        ArgumentNullException.ThrowIfNull(
            admission);

        var projection =
            GetOperationProjection(
                admission.OperationId);

        if (!runtime.TryGetSpike(
                admission.RootSpike.Sequence,
                out var root) ||
            root != admission.RootSpike)
        {
            throw new InvalidOperationException(
                $"Operation invocation '{admission.InvocationId.Value}' does not reference a root Spike retained by this Runtime session.");
        }

        if (root.SourceId !=
            projection.InvocationSourceNeuronId)
        {
            throw new InvalidOperationException(
                $"Operation invocation '{admission.InvocationId.Value}' root Spike does not match the compiled Operation ingress projection.");
        }

        if (admission.Input.BindingId !=
                projection.InvocationBindingId ||
            admission.Input.SourceNeuronId !=
                projection.InvocationSourceNeuronId ||
            admission.Input.Kind !=
                SemanticInputKind.OperationInvocation)
        {
            throw new InvalidOperationException(
                $"Operation invocation '{admission.InvocationId.Value}' SemanticInput does not match the compiled Operation ingress projection.");
        }

        var expectedInvocationId =
            OperationInvocationId.FromRootSpike(
                admission.OperationId,
                root.Sequence);

        if (admission.InvocationId !=
            expectedInvocationId)
        {
            throw new InvalidOperationException(
                $"Operation invocation identity '{admission.InvocationId.Value}' does not match its admitted root Spike.");
        }

        return BuildOperationCorrespondence(
            projection,
            root);
    }

    public OperationInvocationCorrespondence ExplainActionIntent(
        ActionIntent intent)
    {
        ArgumentNullException.ThrowIfNull(
            intent);

        if (intent.NetworkVersion !=
            artifact.NetworkVersion)
        {
            throw new InvalidOperationException(
                $"ActionIntent '{intent.Id.Value}' belongs to a different NetworkVersion.");
        }

        if (!runtime.TryGetSpike(
                intent.SourceSpikeSequence,
                out var generatedSpike))
        {
            throw new InvalidOperationException(
                $"ActionIntent '{intent.Id.Value}' references a Spike not retained by this Runtime session.");
        }

        if (!projector.Project(
                generatedSpike)
            .Contains(
                intent))
        {
            throw new InvalidOperationException(
                $"ActionIntent '{intent.Id.Value}' is not the deterministic projection of its source Spike in this session.");
        }

        var equipmentProjection =
            artifact.EquipmentProjection
            ?? throw new InvalidOperationException(
                "The active artifact does not contain Equipment projection metadata.");

        var operationMatches =
            equipmentProjection.Operations
                .Where(operation =>
                    operation.ActionSourceNeuronId ==
                        generatedSpike.SourceId &&
                    operation.ActionBindingIds.Contains(
                        intent.BindingId))
                .Take(2)
                .ToArray();

        if (operationMatches.Length == 0)
        {
            throw new InvalidOperationException(
                $"ActionIntent '{intent.Id.Value}' is not owned by an Equipment Operation projection.");
        }

        if (operationMatches.Length != 1)
        {
            throw new InvalidOperationException(
                $"ActionIntent '{intent.Id.Value}' has ambiguous Equipment Operation ownership.");
        }

        var operation =
            operationMatches[0];

        var rootSequences =
            FindOperationRootSequences(
                generatedSpike.Sequence,
                operation);

        if (rootSequences.Length == 0)
        {
            throw new InvalidOperationException(
                $"ActionIntent '{intent.Id.Value}' has no retained Operation invocation root.");
        }

        if (rootSequences.Length != 1)
        {
            throw new InvalidOperationException(
                $"ActionIntent '{intent.Id.Value}' has ambiguous multiple-root Operation attribution.");
        }

        if (!runtime.TryGetSpike(
                rootSequences[0],
                out var root))
        {
            throw new InvalidOperationException(
                $"ActionIntent '{intent.Id.Value}' references an unavailable Operation root Spike.");
        }

        return BuildOperationCorrespondence(
            operation,
            root);
    }

    private OperationInvocationCorrespondence BuildOperationCorrespondence(
        EquipmentOperationProjection operation,
        Spike root)
    {
        var generatedActionSpikes =
            runtime.GeneratedSpikes
                .Where(spike =>
                    spike.SourceId ==
                        operation.ActionSourceNeuronId &&
                    HasAncestor(
                        spike.Sequence,
                        root.Sequence))
                .OrderBy(static spike =>
                    spike.Sequence)
                .ToArray();

        foreach (var spike in
                 generatedActionSpikes)
        {
            var roots =
                FindOperationRootSequences(
                    spike.Sequence,
                    operation);

            if (roots.Length != 1 ||
                roots[0] != root.Sequence)
            {
                throw new InvalidOperationException(
                    $"Generated action Spike '{spike.Sequence}' has ambiguous Operation invocation attribution.");
            }
        }

        var bindingIds =
            operation.ActionBindingIds
                .ToHashSet();

        var intents =
            generatedActionSpikes
                .SelectMany(spike =>
                    projector.Project(
                        spike))
                .Where(intent =>
                    bindingIds.Contains(
                        intent.BindingId))
                .OrderBy(static intent =>
                    intent.SourceSpikeSequence)
                .ThenBy(static intent =>
                    intent.BindingId.Value,
                    StringComparer.Ordinal)
                .ToArray();

        return new OperationInvocationCorrespondence(
            OperationInvocationId.FromRootSpike(
                operation.OperationId,
                root.Sequence),
            operation.OperationId,
            operation,
            root,
            Array.AsReadOnly(
                generatedActionSpikes),
            Array.AsReadOnly(
                intents));
    }

    private ulong[] FindOperationRootSequences(
        ulong effectSpikeSequence,
        EquipmentOperationProjection operation)
    {
        var ancestors =
            FindAncestorSequences(
                effectSpikeSequence);

        return ancestors
            .Where(sequence =>
                runtime.TryGetSpike(
                    sequence,
                    out var spike) &&
                spike.SourceId ==
                    operation.InvocationSourceNeuronId)
            .OrderBy(static sequence =>
                sequence)
            .ToArray();
    }

    private bool HasAncestor(
        ulong effectSpikeSequence,
        ulong ancestorSequence) =>
        FindAncestorSequences(
                effectSpikeSequence)
            .Contains(
                ancestorSequence);

    private HashSet<ulong> FindAncestorSequences(
        ulong effectSpikeSequence)
    {
        var causality =
            runtime.SpikeCausality
                .ToDictionary(
                    static record =>
                        record.SpikeSequence);

        var ancestors =
            new HashSet<ulong>();

        var pending =
            new Stack<ulong>();

        pending.Push(
            effectSpikeSequence);

        while (pending.Count > 0)
        {
            var current =
                pending.Pop();

            if (!causality.TryGetValue(
                    current,
                    out var record))
            {
                continue;
            }

            foreach (var cause in
                     record.CauseSequences)
            {
                if (!ancestors.Add(
                        cause))
                {
                    continue;
                }

                pending.Push(
                    cause);
            }
        }

        return ancestors;
    }
}
