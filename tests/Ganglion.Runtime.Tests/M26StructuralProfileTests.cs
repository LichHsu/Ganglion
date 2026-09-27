using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Compiler;

namespace Ganglion.Runtime.Tests;

public sealed class M26StructuralProfileTests
{
    [Fact]
    public void M26NTU_AuthoringProfileProjectsArtifactAndExistingM7Report()
    {
        var sources =
            new[]
            {
                new SourceText(
                    "producer.ganglion",
                    """
                    ganglion 1;
                    module Producer {
                        input pulse Start;
                        neuron Gate accumulator threshold 1.0;
                        connect start_gate: Start -> Gate weight 1.0 delay 0ms;
                        connect self: Gate -> Gate weight 1.0 delay 0ms;
                        action A1 from Gate
                            intent "DoA"
                            resource "Shared"
                            payload "A";
                    }
                    """),
                new SourceText(
                    "consumer.ganglion",
                    """
                    ganglion 1;
                    module Consumer {
                        neuron Target accumulator threshold 1.0;
                        connect cross:
                            Producer::Gate -> Target
                            weight 1.0
                            delay 0ms;
                        action A2 from Target
                            intent "DoB"
                            resource "Shared"
                            payload "B";
                    }
                    """),
                new SourceText(
                    "orphan.ganglion",
                    """
                    ganglion 1;
                    module Orphan {
                        neuron Alone accumulator threshold 1.0;
                    }
                    """),
            };

        var compilation =
            new GanglionCompilation(
                sources);

        var compiled =
            GanglionCompiler.Compile(
                compilation);

        Assert.True(
            compiled.Success);

        var artifact =
            Assert.IsType<CompiledGanglionArtifact>(
                compiled.Artifact);

        var verification =
            Assert.IsType<NetworkVerificationReport>(
                compiled.VerificationReport);

        var analyzed =
            CapabilityUsageAnalyzer
                .AnalyzeAuthoringV1(
                    new GanglionCompilation(
                        sources));

        Assert.True(
            analyzed.Success);

        var report =
            Assert.IsType<CapabilityUsageReport>(
                analyzed.Report);

        AssertMetric(
            report,
            "network.neuron.count",
            artifact.Network.Neurons.Count);
        AssertMetric(
            report,
            "network.synapse.count",
            artifact.Network.Synapses.Count);
        AssertMetric(
            report,
            "network.sensory-binding.count",
            artifact.SensoryBindings.Count);
        AssertMetric(
            report,
            "network.action-binding.count",
            artifact.ActionBindings.Count);
        AssertMetric(
            report,
            "network.reachable-neuron.count",
            verification.ReachableNeuronIds.Count);
        AssertMetric(
            report,
            "network.unreachable-neuron.count",
            verification.UnreachableNeuronIds.Count);
        AssertMetric(
            report,
            "network.zero-delay-cycle.count",
            verification.ZeroDelayCycles.Count);
        AssertMetric(
            report,
            "network.resource-contention-group.count",
            verification.ResourceContentionGroups.Count);
        AssertMetric(
            report,
            "network.module-dependency.count",
            verification.ModuleDependencies.Count);

        Assert.Equal(
            ["Consumer", "Orphan", "Producer"],
            report.Entities
                .Where(
                    static item =>
                        item.Kind ==
                        CapabilityEntityKind.Module)
                .Select(
                    static item =>
                        item.Id)
                .ToArray());

        Assert.Equal(
            artifact.SymbolMap
                .Select(
                    static item =>
                        item.SourceSymbol)
                .Distinct(
                    StringComparer.Ordinal)
                .OrderBy(
                    static value =>
                        value,
                    StringComparer.Ordinal),
            report.Entities
                .Where(
                    static item =>
                        item.Kind ==
                        CapabilityEntityKind.AuthoringSymbol)
                .Select(
                    static item =>
                        item.Id));

        var networkEntity =
            Assert.Single(
                report.Entities,
                item =>
                    item.Kind ==
                    CapabilityEntityKind.Network);

        Assert.Equal(
            artifact.Network.Version.Value,
            networkEntity.Id);

        foreach (var metric in
                 report.Metrics.Where(
                     static item =>
                         item.Id.StartsWith(
                             "network.",
                             StringComparison.Ordinal)))
        {
            var entityMetric =
                Assert.Single(
                    networkEntity.Metrics,
                    item =>
                        string.Equals(
                            item.Id,
                            metric.Id,
                            StringComparison.Ordinal));

            Assert.Equal(
                metric,
                entityMetric);
        }

        Assert.Equal(
            verification.ModuleDependencies
                .Select(
                    static dependency =>
                        (
                            dependency.SourceModule,
                            dependency.TargetModule))
                .OrderBy(
                    static item =>
                        item.SourceModule,
                    StringComparer.Ordinal)
                .ThenBy(
                    static item =>
                        item.TargetModule,
                    StringComparer.Ordinal),
            report.Relationships
                .Where(
                    static item =>
                        item.Kind ==
                        CapabilityRelationshipKind
                            .ModuleDependsOnModule)
                .Select(
                    static item =>
                        (
                            SourceModule:
                                item.SourceId,
                            TargetModule:
                                item.TargetId)));

        Assert.Equal(
            1,
            verification.ZeroDelayCycles.Count);
        Assert.Equal(
            1,
            verification.ResourceContentionGroups.Count);
        Assert.Equal(
            1,
            verification.ModuleDependencies.Count);
        Assert.Equal(
            1,
            verification.UnreachableNeuronIds.Count);
    }

    [Fact]
    public void M26AuthoringTraitsUseCompiledValuesAndDirectSequenceShape()
    {
        var result =
            CapabilityUsageAnalyzer
                .AnalyzeAuthoringV1(
                    new GanglionCompilation(
                        [
                            new SourceText(
                                "traits.ganglion",
                                """
                                ganglion 1;
                                module Traits {
                                    input pulse Start;

                                    neuron ZeroRefractory accumulator
                                        threshold 1.0
                                        refractory 0ms;

                                    neuron ActiveRefractory leaky
                                        threshold 1.0
                                        leak 0.1
                                        every 10ms
                                        refractory 5ms;

                                    connect zero:
                                        Start -> ZeroRefractory
                                        weight 1.0
                                        delay 0ms;

                                    connect delayed:
                                        Start -> ActiveRefractory
                                        weight 1.0
                                        delay 2ms;

                                    sequence Long
                                        from Start
                                        delay 1ms
                                        steps One, Two, Three;

                                    sequence Short
                                        from Start
                                        delay 0ms
                                        steps Alpha, Beta;
                                }
                                """),
                        ]));

        Assert.True(
            result.Success);

        var report =
            Assert.IsType<CapabilityUsageReport>(
                result.Report);

        AssertMetric(
            report,
            "authoring.neuron.refractory.count",
            1);
        AssertMetric(
            report,
            "authoring.connection.zero-delay.count",
            1);
        AssertMetric(
            report,
            "authoring.connection.positive-delay.count",
            1);
        AssertMetric(
            report,
            "authoring.sequence.step.total",
            5);
        AssertMetric(
            report,
            "authoring.sequence.step.max",
            3);
    }

    [Fact]
    public void M26T_EquipmentProfileAlwaysIncludesExecutableCountsAndNetworkEntity()
    {
        var compilation =
            new GanglionCompilation(
                [
                    new SourceText(
                        "equipment.ganglion",
                        """
                        ganglion 2;
                        equipment Cell {
                            role Axis;
                            observation level Ready on Axis;
                            condition CanMove from Ready;
                            operation Move on Axis
                                intent "Move"
                                resource "Axis"
                                payload "Target=1";
                            procedure Run {
                                invoke Move;
                                await CanMove;
                                complete;
                            }
                        }
                        """),
                ]);

        var compiled =
            GanglionCompiler
                .CompileEquipmentArtifact(
                    compilation);

        Assert.True(
            compiled.Success);

        var artifact =
            Assert.IsType<CompiledGanglionArtifact>(
                compiled.Artifact);

        var analyzed =
            CapabilityUsageAnalyzer
                .AnalyzeEquipmentV2(
                    compilation);

        Assert.True(
            analyzed.Success);

        var report =
            Assert.IsType<CapabilityUsageReport>(
                analyzed.Report);

        AssertMetric(
            report,
            "network.neuron.count",
            artifact.Network.Neurons.Count);
        AssertMetric(
            report,
            "network.synapse.count",
            artifact.Network.Synapses.Count);
        AssertMetric(
            report,
            "network.sensory-binding.count",
            artifact.SensoryBindings.Count);
        AssertMetric(
            report,
            "network.action-binding.count",
            artifact.ActionBindings.Count);

        Assert.DoesNotContain(
            report.Metrics,
            static metric =>
                metric.Id is
                    "network.reachable-neuron.count" or
                    "network.unreachable-neuron.count" or
                    "network.zero-delay-cycle.count" or
                    "network.resource-contention-group.count" or
                    "network.module-dependency.count");

        var network =
            Assert.Single(
                report.Entities,
                item =>
                    item.Kind ==
                    CapabilityEntityKind.Network);

        Assert.Equal(
            artifact.Network.Version.Value,
            network.Id);
    }

    private static void AssertMetric(
        CapabilityUsageReport report,
        string id,
        long value)
    {
        var metric =
            Assert.Single(
                report.Metrics,
                item =>
                    string.Equals(
                        item.Id,
                        id,
                        StringComparison.Ordinal));

        Assert.Equal(
            value,
            metric.Value);
        Assert.Equal(
            CapabilityMetricUnit.Count,
            metric.Unit);
    }
}
