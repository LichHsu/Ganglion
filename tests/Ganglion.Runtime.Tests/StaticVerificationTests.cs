using System.Globalization;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Core;

namespace Ganglion.Runtime.Tests;

public sealed class StaticVerificationTests
{
    [Fact]
    public void M7A_ComputesReachabilityClosure()
    {
        var result = Compile(
            """
            ganglion 1;
            module Reachable {
                input pulse Input;
                neuron A accumulator threshold 1.0;
                neuron B accumulator threshold 1.0;
                connect input_a: Input -> A weight 1.0 delay 0ms;
                connect a_b: A -> B weight 1.0 delay 1ms;
            }
            """);

        var report = RequiredReport(result);

        Assert.Equal(
            ["Reachable::A", "Reachable::B", "Reachable::Input"],
            report.ReachableNeuronIds
                .Select(static id => id.Value)
                .ToArray());
        Assert.Empty(report.UnreachableNeuronIds);
        Assert.DoesNotContain(
            result.Diagnostics,
            static diagnostic =>
                diagnostic.Code.StartsWith(
                    "GNG5",
                    StringComparison.Ordinal));
    }

    [Fact]
    public void M7B_DisconnectedNeuronProducesAdvisoryWarning()
    {
        var result = Compile(
            """
            ganglion 1;
            module Reachability {
                input pulse Input;
                neuron Disconnected accumulator threshold 1.0;
            }
            """);

        Assert.NotNull(result.Artifact);

        var report = RequiredReport(result);
        Assert.Equal(
            ["Reachability::Disconnected"],
            report.UnreachableNeuronIds
                .Select(static id => id.Value)
                .ToArray());

        var warning = Assert.Single(
            result.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                CompilerDiagnosticCodes.UnreachableNeuron);

        Assert.Equal(
            DiagnosticSeverity.Warning,
            warning.Severity);
    }

    [Fact]
    public void M7C_UnreachableActionSourceIsClassifiedAndDiagnosed()
    {
        var result = Compile(
            """
            ganglion 1;
            module ActionGraph {
                input pulse Input;
                neuron Hidden accumulator threshold 1.0;
                action HiddenAction
                    from Hidden
                    intent "Do"
                    resource "R"
                    payload "P";
            }
            """);

        var report = RequiredReport(result);

        var action = Assert.Single(
            report.ActionReachability);

        Assert.Equal(
            new ActionBindingId(
                "ActionGraph::HiddenAction"),
            action.ActionBindingId);
        Assert.Equal(
            ActionReachabilityStatus.Unreachable,
            action.Status);

        Assert.Contains(
            result.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                CompilerDiagnosticCodes.UnreachableActionSource);
    }

    [Fact]
    public void M7D_ZeroDelayCycleIsCanonicalAndOrderIndependent()
    {
        const string first = """
            ganglion 1;
            module Cycle {
                input pulse Input;
                neuron A accumulator threshold 1.0;
                neuron B accumulator threshold 1.0;
                connect input_a: Input -> A weight 1.0 delay 0ms;
                connect a_b: A -> B weight 1.0 delay 0ms;
                connect b_a: B -> A weight 1.0 delay 0ms;
            }
            """;

        const string second = """
            ganglion 1;
            module Cycle {
                neuron B accumulator threshold 1.0;
                input pulse Input;
                neuron A accumulator threshold 1.0;
                connect b_a: B -> A weight 1.0 delay 0ms;
                connect input_a: Input -> A weight 1.0 delay 0ms;
                connect a_b: A -> B weight 1.0 delay 0ms;
            }
            """;

        var left = Compile(first);
        var right = Compile(second);

        var leftReport = RequiredReport(left);
        var rightReport = RequiredReport(right);

        Assert.Equal(
            ReportSignature(leftReport),
            ReportSignature(rightReport));

        var cycle = Assert.Single(
            leftReport.ZeroDelayCycles);

        Assert.Equal(
            ["Cycle::A", "Cycle::B"],
            cycle.NeuronIds
                .Select(static id => id.Value)
                .ToArray());

        Assert.Equal(
            ["Cycle::a_b", "Cycle::b_a"],
            cycle.SynapseIds
                .Select(static id => id.Value)
                .ToArray());

        Assert.Single(
            left.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                CompilerDiagnosticCodes.PotentialZeroDelayCycle);
    }

    [Fact]
    public void M7E_PositiveDelayBreaksZeroDelayScc()
    {
        var result = Compile(
            """
            ganglion 1;
            module DelayedCycle {
                input pulse Input;
                neuron A accumulator threshold 1.0;
                neuron B accumulator threshold 1.0;
                connect input_a: Input -> A weight 1.0 delay 0ms;
                connect a_b: A -> B weight 1.0 delay 0ms;
                connect b_a: B -> A weight 1.0 delay 1ms;
            }
            """);

        Assert.Empty(
            RequiredReport(result).ZeroDelayCycles);
        Assert.DoesNotContain(
            result.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                CompilerDiagnosticCodes.PotentialZeroDelayCycle);
    }

    [Fact]
    public void M7F_StrictModePromotesFindingsAndBlocksArtifact()
    {
        const string source = """
            ganglion 1;
            module Strict {
                input pulse Input;
                neuron Hidden accumulator threshold 1.0;
            }
            """;

        var advisory = Compile(
            source,
            VerificationMode.Advisory);
        var strict = Compile(
            source,
            VerificationMode.Strict,
            requireArtifact: false);

        Assert.NotNull(advisory.Artifact);
        Assert.Null(strict.Artifact);

        Assert.Equal(
            ReportSignature(
                RequiredReport(advisory)),
            ReportSignature(
                RequiredReport(strict)));

        Assert.Contains(
            advisory.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                    CompilerDiagnosticCodes.UnreachableNeuron &&
                diagnostic.Severity ==
                    DiagnosticSeverity.Warning);

        Assert.Contains(
            strict.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                    CompilerDiagnosticCodes.UnreachableNeuron &&
                diagnostic.Severity ==
                    DiagnosticSeverity.Error);
    }

    [Fact]
    public void M7G_CleanNetworkHasNoVerificationDiagnostics()
    {
        var result = Compile(
            """
            ganglion 1;
            module Clean {
                input pulse Input;
                neuron Output accumulator threshold 1.0;
                connect input_output:
                    Input -> Output
                    weight 1.0
                    delay 0ms;
                action Act
                    from Output
                    intent "Act"
                    resource "R"
                    payload "P";
            }
            """);

        var report = RequiredReport(result);

        Assert.Empty(report.UnreachableNeuronIds);
        Assert.Empty(report.ZeroDelayCycles);
        Assert.All(
            report.ActionReachability,
            static action =>
                Assert.Equal(
                    ActionReachabilityStatus.Reachable,
                    action.Status));
        Assert.DoesNotContain(
            result.Diagnostics,
            static diagnostic =>
                diagnostic.Code.StartsWith(
                    "GNG5",
                    StringComparison.Ordinal));
    }

    [Fact]
    public void M7H_SharedResourceIsReportedWithoutDiagnostic()
    {
        var result = Compile(
            """
            ganglion 1;
            module ResourceGraph {
                input pulse A;
                input pulse B;
                action ActA
                    from A
                    intent "A"
                    resource "Axis"
                    payload "A";
                action ActB
                    from B
                    intent "B"
                    resource "Axis"
                    payload "B";
            }
            """);

        var group = Assert.Single(
            RequiredReport(result)
                .ResourceContentionGroups);

        Assert.Equal(
            new ResourceId("Axis"),
            group.ResourceId);
        Assert.Equal(
            ["ResourceGraph::ActA", "ResourceGraph::ActB"],
            group.ActionBindingIds
                .Select(static id => id.Value)
                .ToArray());

        Assert.DoesNotContain(
            result.Diagnostics,
            static diagnostic =>
                diagnostic.Code.StartsWith(
                    "GNG5",
                    StringComparison.Ordinal));
    }

    [Fact]
    public void M7I_CrossModuleDependencyIsInputOrderIndependent()
    {
        var producer = new SourceText(
            "producer.ganglion",
            """
            ganglion 1;
            module Producer {
                input pulse Source;
            }
            """);

        var consumer = new SourceText(
            "consumer.ganglion",
            """
            ganglion 1;
            module Consumer {
                neuron Target accumulator threshold 1.0;
                connect cross:
                    Producer::Source -> Target
                    weight 1.0
                    delay 0ms;
            }
            """);

        var forward = Compile(
            [producer, consumer]);
        var reverse = Compile(
            [consumer, producer]);

        Assert.Equal(
            ReportSignature(
                RequiredReport(forward)),
            ReportSignature(
                RequiredReport(reverse)));

        var dependency = Assert.Single(
            RequiredReport(forward)
                .ModuleDependencies);

        Assert.Equal(
            new ModuleDependency(
                "Producer",
                "Consumer"),
            dependency);
    }

    [Fact]
    public void M7J_CleanVerificationModeIsHashNeutral()
    {
        const string source = """
            ganglion 1;
            module HashNeutral {
                input pulse Input;
                neuron Output accumulator threshold 1.0;
                connect edge:
                    Input -> Output
                    weight 1.0
                    delay 0ms;
            }
            """;

        var advisory = Compile(
            source,
            VerificationMode.Advisory);
        var strict = Compile(
            source,
            VerificationMode.Strict);

        Assert.Equal(
            advisory.Artifact!.Network.Version,
            strict.Artifact!.Network.Version);
        Assert.Equal(
            advisory.Artifact.ArtifactVersion,
            strict.Artifact.ArtifactVersion);

        var first = ReportSignature(
            RequiredReport(advisory));
        var second = ReportSignature(
            RequiredReport(advisory));

        Assert.Equal(first, second);
    }

    [Fact]
    public void M7K_AnalysisIsCultureAndInputOrderDeterministic()
    {
        var originalCulture =
            CultureInfo.CurrentCulture;
        var originalUiCulture =
            CultureInfo.CurrentUICulture;

        var producer = new SourceText(
            "producer.ganglion",
            """
            ganglion 1;
            module P {
                input pulse Source;
            }
            """);

        var consumer = new SourceText(
            "consumer.ganglion",
            """
            ganglion 1;
            module C {
                neuron A accumulator threshold 1.0;
                neuron B accumulator threshold 1.0;
                connect p_a:
                    P::Source -> A
                    weight 1.0
                    delay 0ms;
                connect a_b:
                    A -> B
                    weight 1.0
                    delay 0ms;
                connect b_a:
                    B -> A
                    weight 1.0
                    delay 0ms;
            }
            """);

        try
        {
            CultureInfo.CurrentCulture =
                CultureInfo.GetCultureInfo("fr-FR");
            CultureInfo.CurrentUICulture =
                CultureInfo.GetCultureInfo("fr-FR");
            var french = Compile(
                [producer, consumer]);

            CultureInfo.CurrentCulture =
                CultureInfo.GetCultureInfo("tr-TR");
            CultureInfo.CurrentUICulture =
                CultureInfo.GetCultureInfo("tr-TR");
            var turkish = Compile(
                [consumer, producer]);

            Assert.Equal(
                ReportSignature(
                    RequiredReport(french)),
                ReportSignature(
                    RequiredReport(turkish)));

            Assert.Equal(
                DiagnosticSignature(
                    french.Diagnostics),
                DiagnosticSignature(
                    turkish.Diagnostics));
        }
        finally
        {
            CultureInfo.CurrentCulture =
                originalCulture;
            CultureInfo.CurrentUICulture =
                originalUiCulture;
        }
    }

    [Fact]
    public void M7L_RuntimeCompatibilityVersionsRemainUnchanged()
    {
        Assert.Equal(
            "1.2.0",
            GanglionCompiler.CompilerVersion);
        Assert.Equal(
            "0.4",
            GanglionCompiler.SupportedRuntimeSemanticVersion);
        Assert.Equal(
            2,
            CanonicalArtifactSerializer.SchemaVersion);
    }

    private static CompilationResult Compile(
        string source,
        VerificationMode mode =
            VerificationMode.Advisory,
        bool requireArtifact = true) =>
        Compile(
            [new SourceText(
                "verification.ganglion",
                source)],
            mode,
            requireArtifact);

    private static CompilationResult Compile(
        SourceText[] sources,
        VerificationMode mode =
            VerificationMode.Advisory,
        bool requireArtifact = true)
    {
        var result = GanglionCompiler.Compile(
            new GanglionCompilation(
                sources,
                new CompilerOptions(
                    VerificationMode: mode)));

        if (requireArtifact)
        {
            Assert.True(
                result.Success,
                string.Join(
                    Environment.NewLine,
                    result.Diagnostics.Select(
                        static diagnostic =>
                            ¤"{diagnostic.Code}: {diagnostic.Message}")));
            Assert.NotNull(result.Artifact);
        }

        return result;
    }

    private static NetworkVerificationReport RequiredReport(
        CompilationResult result) =>
        Assert.IsType<NetworkVerificationReport>(
            result.VerificationReport);

    private static string ReportSignature(
        NetworkVerificationReport report) =>
        string.Join(
            "\n",
            [
                "reachable:" +
                string.Join(
                    ",",
                    report.ReachableNeuronIds
                        .Select(static id => id.Value)),
                "unreachable:" +
                string.Join(
                    ",",
                    report.UnreachableNeuronIds
                        .Select(static id => id.Value)),
                "cycles:" +
                string.Join(
                    ";",
                    report.ZeroDelayCycles.Select(
                        static cycle =>
                            string.Join(
                                ",",
                                cycle.NeuronIds.Select(
                                    static id => id.Value)) +
                            "|" +
                            string.Join(
                                ",",
                                cycle.SynapseIds.Select(
                                    static id => id.Value)))),
                "actions:" +
                string.Join(
                    ",",
                    report.ActionReachability.Select(
                        static action =>
                            ¤"{action.ActionBindingId.Value}:{action.SourceNeuronId.Value}:{action.Status}")),
                "resources:" +
                string.Join(
                    ";",
                    report.ResourceContentionGroups.Select(
                        static group =>
                            group.ResourceId.Value +
                            ":" +
                            string.Join(
                                ",",
                                group.ActionBindingIds.Select(
                                    static id => id.Value)))),
                "modules:" +
                string.Join(
                    ",",
                    report.ModuleDependencies.Select(
                        static dependency =>
                            ¤"{dependency.SourceModule}->{dependency.TargetModule}")),
            ]);

    private static string DiagnosticSignature(
        IEnumerable<AuthoringDiagnostic> diagnostics) =>
        string.Join(
            "\n",
            diagnostics.Select(
                static diagnostic =>
                    ¤"{diagnostic.Code}:{diagnostic.Severity}:{diagnostic.Message}"));
}
