using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Core;

namespace Ganglion.Analysis;

public static partial class CapabilityUsageAnalyzer
{
    private static CapabilityMetric[] BuildExecutableMetrics(
        CompiledGanglionArtifact artifact,
        NetworkVerificationReport? verification)
    {
        ArgumentNullException.ThrowIfNull(
            artifact);

        var metrics =
            new List<CapabilityMetric>
            {
                CountMetric(
                    "network.neuron.count",
                    artifact.Network.Neurons.Count),
                CountMetric(
                    "network.synapse.count",
                    artifact.Network.Synapses.Count),
                CountMetric(
                    "network.sensory-binding.count",
                    artifact.SensoryBindings.Count),
                CountMetric(
                    "network.action-binding.count",
                    artifact.ActionBindings.Count),
            };

        if (verification is not null)
        {
            metrics.AddRange(
                [
                    CountMetric(
                        "network.reachable-neuron.count",
                        verification.ReachableNeuronIds.Count),
                    CountMetric(
                        "network.unreachable-neuron.count",
                        verification.UnreachableNeuronIds.Count),
                    CountMetric(
                        "network.zero-delay-cycle.count",
                        verification.ZeroDelayCycles.Count),
                    CountMetric(
                        "network.resource-contention-group.count",
                        verification.ResourceContentionGroups.Count),
                    CountMetric(
                        "network.module-dependency.count",
                        verification.ModuleDependencies.Count),
                ]);
        }

        return metrics.ToArray();
    }

    private static CapabilityEntityProfile BuildNetworkEntity(
        CompiledGanglionArtifact artifact,
        NetworkVerificationReport? verification) =>
        new(
            CapabilityEntityKind.Network,
            artifact.Network.Version.Value,
            BuildExecutableMetrics(
                artifact,
                verification));

    private static CapabilityRelationship[] BuildModuleDependencyRelationships(
        NetworkVerificationReport? verification) =>
        verification is null
            ? []
            : verification.ModuleDependencies
                .Select(
                    static dependency =>
                        new CapabilityRelationship(
                            CapabilityRelationshipKind
                                .ModuleDependsOnModule,
                            dependency.SourceModule,
                            dependency.TargetModule))
                .ToArray();

    private static CapabilityEntityProfile[] BuildAuthoringEntities(
        IReadOnlyList<CompilationUnitSyntax> parsedUnits,
        CompiledGanglionArtifact artifact,
        NetworkVerificationReport verification)
    {
        var entities =
            parsedUnits
                .Select(
                    static unit =>
                        unit.Module!)
                .Select(
                    static module =>
                        new CapabilityEntityProfile(
                            CapabilityEntityKind.Module,
                            module.Name,
                            []))
                .Concat(
                    artifact.SymbolMap
                        .Select(
                            static item =>
                                item.SourceSymbol)
                        .Distinct(
                            StringComparer.Ordinal)
                        .Select(
                            static symbol =>
                                new CapabilityEntityProfile(
                                    CapabilityEntityKind
                                        .AuthoringSymbol,
                                    symbol,
                                    [])))
                .Append(
                    BuildNetworkEntity(
                        artifact,
                        verification))
                .ToArray();

        return entities;
    }

    private static CapabilityMetric[] BuildAuthoringStructuralMetrics(
        IReadOnlyList<CompilationUnitSyntax> parsedUnits,
        CompiledGanglionArtifact artifact,
        NetworkVerificationReport verification)
    {
        var declarations =
            parsedUnits
                .Select(
                    static unit =>
                        unit.Module!)
                .SelectMany(
                    static module =>
                        module.Declarations)
                .ToArray();

        var authoredNeuronIds =
            parsedUnits
                .Select(
                    static unit =>
                        unit.Module!)
                .SelectMany(
                    static module =>
                        module.Declarations
                            .Where(
                                static declaration =>
                                    declaration is
                                        AccumulatorNeuronDeclarationSyntax or
                                        LeakyAccumulatorNeuronDeclarationSyntax)
                            .Select(
                                declaration =>
                                    $"{module.Name}::{declaration.Name}"))
                .ToHashSet(
                    StringComparer.Ordinal);

        var authoredNeurons =
            artifact.Network.Neurons
                .Where(
                    neuron =>
                        authoredNeuronIds.Contains(
                            neuron.Id.Value))
                .ToArray();

        if (authoredNeurons.Length !=
            authoredNeuronIds.Count)
        {
            throw new InvalidOperationException(
                "Authoring structural profile could not map every direct Neuron to compiled structure.");
        }

        var refractoryCount =
            authoredNeurons.Count(
                static neuron =>
                    neuron.RefractoryDuration >
                    NcsTime.Zero);

        var connectionIds =
            parsedUnits
                .Select(
                    static unit =>
                        unit.Module!)
                .SelectMany(
                    static module =>
                        module.Declarations
                            .OfType<ConnectDeclarationSyntax>()
                            .Select(
                                connection =>
                                    $"{module.Name}::{connection.Name}"))
                .ToHashSet(
                    StringComparer.Ordinal);

        var authoredConnections =
            artifact.Network.Synapses
                .Where(
                    synapse =>
                        connectionIds.Contains(
                            synapse.Id.Value))
                .ToArray();

        if (authoredConnections.Length !=
            connectionIds.Count)
        {
            throw new InvalidOperationException(
                "Authoring structural profile could not map every direct Connection to compiled structure.");
        }

        var sequences =
            declarations
                .OfType<SequenceDeclarationSyntax>()
                .ToArray();

        return BuildExecutableMetrics(
                artifact,
                verification)
            .Concat(
                [
                    CountMetric(
                        "authoring.neuron.refractory.count",
                        refractoryCount),
                    CountMetric(
                        "authoring.connection.zero-delay.count",
                        authoredConnections.Count(
                            static synapse =>
                                synapse.Delay ==
                                NcsTime.Zero)),
                    CountMetric(
                        "authoring.connection.positive-delay.count",
                        authoredConnections.Count(
                            static synapse =>
                                synapse.Delay >
                                NcsTime.Zero)),
                    CountMetric(
                        "authoring.sequence.step.total",
                        sequences.Sum(
                            static sequence =>
                                sequence.Steps.Count)),
                    CountMetric(
                        "authoring.sequence.step.max",
                        sequences.Length == 0
                            ? 0
                            : sequences.Max(
                                static sequence =>
                                    sequence.Steps.Count)),
                ])
            .ToArray();
    }
}
