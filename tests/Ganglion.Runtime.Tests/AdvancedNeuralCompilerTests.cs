using System.Globalization;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Core;
using Ganglion.Safety;
using Ganglion.Simulation;

namespace Ganglion.Runtime.Tests;

public sealed class AdvancedNeuralCompilerTests
{
    [Fact]
    public void M6H_LeakyAuthoringLowersToOneStableNeuron()
    {
        var artifact = Compile(
            """
            ganglion 1;
            module Neural {
                input pulse Sensor;
                neuron Evidence leaky
                    threshold 1.0
                    leak 0.2
                    every 100ms
                    refractory 10ms;
                connect sensor_evidence:
                    Sensor -> Evidence
                    weight 1.0
                    delay 0ms;
            }
            """);

        var evidence = artifact.Network.Neurons.Single(
            static neuron =>
                neuron.Id.Value == "Neural::Evidence");

        Assert.Equal(
            NeuronKind.LeakyAccumulator,
            evidence.Kind);
        Assert.Equal(1m, evidence.Threshold);
        Assert.Equal(0.2m, evidence.LeakAmount);
        Assert.Equal(
            NcsTime.FromMilliseconds(100),
            evidence.LeakInterval);
        Assert.Equal(
            NcsTime.FromMilliseconds(10),
            evidence.RefractoryDuration);

        Assert.DoesNotContain(
            artifact.Network.Neurons,
            static neuron =>
                neuron.Id.Value.Contains(
                    "$leak",
                    StringComparison.Ordinal));

        Assert.Contains(
            artifact.SymbolMap,
            static entry =>
                entry.SourceSymbol == "Neural::Evidence" &&
                entry.GeneratedId == "Neural::Evidence" &&
                entry.Role == "leaky-accumulator");
    }

    [Fact]
    public void M6I_LeakParametersChangeNetworkAndArtifactVersions()
    {
        var original = Compile(Program("0.2", "100ms"));
        var amountChanged = Compile(Program("0.3", "100ms"));
        var intervalChanged = Compile(Program("0.2", "200ms"));

        Assert.NotEqual(
            original.Network.Version,
            amountChanged.Network.Version);
        Assert.NotEqual(
            original.ArtifactVersion,
            amountChanged.ArtifactVersion);

        Assert.NotEqual(
            original.Network.Version,
            intervalChanged.Network.Version);
        Assert.NotEqual(
            original.ArtifactVersion,
            intervalChanged.ArtifactVersion);
    }

    [Fact]
    public void M6J_InvalidLeakDefinitionsFailDeterministically()
    {
        AssertInvalid(
            Program("0", "100ms"),
            CompilerDiagnosticCodes.InvalidLeakDefinition);

        AssertInvalid(
            Program("-0.1", "100ms"),
            CompilerDiagnosticCodes.InvalidLeakDefinition);

        AssertInvalid(
            Program("0.2", "0ms"),
            CompilerDiagnosticCodes.InvalidLeakDefinition);

        AssertInvalid(
            """
            ganglion 1;
            module Neural {
                neuron Evidence leaky threshold 1.0 every 100ms;
            }
            """,
            AuthoringDiagnosticCodes.SyntaxError);

        AssertInvalid(
            """
            ganglion 1;
            module Neural {
                neuron Evidence leaky threshold 1.0 leak 0.2 100ms;
            }
            """,
            AuthoringDiagnosticCodes.SyntaxError);
    }

    [Fact]
    public void M6K_LeakyCompilationIsCultureIndependent()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture =
            CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture =
                CultureInfo.GetCultureInfo("fr-FR");
            CultureInfo.CurrentUICulture =
                CultureInfo.GetCultureInfo("fr-FR");
            var french = Compile(
                Program("0.2", "100ms"));

            CultureInfo.CurrentCulture =
                CultureInfo.GetCultureInfo("tr-TR");
            CultureInfo.CurrentUICulture =
                CultureInfo.GetCultureInfo("tr-TR");
            var turkish = Compile(
                Program("0.2", "100ms"));

            Assert.Equal(
                CanonicalArtifactSerializer.Serialize(french),
                CanonicalArtifactSerializer.Serialize(turkish));
            Assert.Equal(
                french.Network.Version,
                turkish.Network.Version);
            Assert.Equal(
                french.ArtifactVersion,
                turkish.ArtifactVersion);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture =
                originalUiCulture;
        }
    }

    [Fact]
    public void M6L_CompiledLeakyEvidenceRemainsBehindSafetyBoundary()
    {
        var artifact = Compile(
            """
            ganglion 1;
            module Neural {
                input pulse Sensor;
                neuron Evidence leaky
                    threshold 1.0
                    leak 0.2
                    every 100ms;
                connect sensor_evidence:
                    Sensor -> Evidence
                    weight 1.0
                    delay 0ms;
                action Act
                    from Evidence
                    intent "Act"
                    resource "Tool"
                    payload "Run";
            }
            """);

        var first = RunClosedLoop(
            artifact,
            ready: true);
        var second = RunClosedLoop(
            artifact,
            ready: true);

        Assert.Equal(first, second);
        Assert.Equal(1, first.IntentCount);
        Assert.Equal(1, first.SafetyDecisionCount);
        Assert.Equal(1, first.AllowedSafetyDecisionCount);
        Assert.Equal(1, first.ExecutorInvocationCount);
        Assert.Equal(1, first.OutcomeCount);

        var denied = RunClosedLoop(
            artifact,
            ready: false);

        Assert.Equal(1, denied.IntentCount);
        Assert.Equal(1, denied.SafetyDecisionCount);
        Assert.Equal(0, denied.AllowedSafetyDecisionCount);
        Assert.Equal(0, denied.ExecutorInvocationCount);
        Assert.Equal(0, denied.OutcomeCount);
    }

    [Fact]
    public void ArtifactSchemaTwoRoundTripsLeakParameters()
    {
        var artifact = Compile(
            Program("0.2", "100ms"));

        Assert.Equal(
            2,
            CanonicalArtifactSerializer.SchemaVersion);
        Assert.Equal(
            GanglionCompiler.CompilerVersion,
            artifact.CompilerVersion);
        Assert.Equal(
            "0.4",
            GanglionCompiler.SupportedRuntimeSemanticVersion);

        var json =
            CanonicalArtifactSerializer.Serialize(artifact);
        var restored =
            CanonicalArtifactSerializer.Deserialize(json);

        Assert.Equal(
            json,
            CanonicalArtifactSerializer.Serialize(restored));

        var leaky = restored.Network.Neurons.Single(
            static neuron =>
                neuron.Kind == NeuronKind.LeakyAccumulator);

        Assert.Equal(0.2m, leaky.LeakAmount);
        Assert.Equal(
            NcsTime.FromMilliseconds(100),
            leaky.LeakInterval);
    }

    private static ClosedLoopResult RunClosedLoop(
        CompiledGanglionArtifact artifact,
        bool ready)
    {
        var executor =
            new VirtualActionExecutor(new NcsTime(1));

        var safety = new ReferenceSafetyKernel(
            new SafetyPolicy(
                new SafetyPolicyVersion("m6-policy"),
                ["Ready"]));

        var loop = new ClosedLoopSimulation(
            artifact.Network,
            artifact.ActionBindings,
            safety,
            executor,
            new OutcomeFeedbackAdapter(
                new OutcomeFeedbackBinding(
                    new SemanticInputBindingId(
                        "m6-feedback"))));

        loop.Inject(new SemanticInput(
            new SemanticInputBindingId("sensor"),
            new NeuronId("Neural::Sensor"),
            NcsTime.Zero,
            0.6m,
            SemanticInputKind.Observation,
            ObservationQuality.Good,
            1,
            100));

        loop.Inject(new SemanticInput(
            new SemanticInputBindingId("sensor"),
            new NeuronId("Neural::Sensor"),
            NcsTime.FromMilliseconds(50),
            0.5m,
            SemanticInputKind.Observation,
            ObservationQuality.Good,
            2,
            100));

        loop.RunUntilQuiescent(
            new SafetyContextSnapshot(
                "m6-context",
                NcsTime.Zero,
                NcsTime.FromMilliseconds(1000),
                [new SafetyFact("Ready", ready)]));

        return new ClosedLoopResult(
            string.Join(
                "|",
                loop.Runtime.GeneratedSpikes.Select(
                    static spike =>
                        $"{spike.SourceId.Value}:{spike.Timestamp.Nanoseconds}:{spike.Strength}:{spike.CorrelationSequence}")),
            string.Join(
                "|",
                loop.Intents.Select(
                    static intent =>
                        $"{intent.Id.Value}:{intent.IntentType}:{intent.TargetResourceId.Value}:{intent.Payload}:{intent.CorrelationSequence}")),
            string.Join(
                "|",
                loop.SafetyDecisions.Select(
                    static decision =>
                        $"{decision.Id.Value}:{decision.Allowed}:{decision.PolicyVersion.Value}:{decision.ContextVersion}")),
            string.Join(
                "|",
                loop.Outcomes.Select(
                    static outcome =>
                        $"{outcome.Id.Value}:{outcome.Status}:{outcome.LogicalTimestamp.Nanoseconds}:{outcome.CorrelationSequence}")),
            RuntimeSnapshotJson.Serialize(
                loop.Simulation.Snapshot()),
            loop.Intents.Count,
            loop.SafetyDecisions.Count,
            loop.SafetyDecisions.Count(
                static decision => decision.Allowed),
            executor.Invocations.Count,
            loop.Outcomes.Count);
    }

    private sealed record ClosedLoopResult(
        string Spikes,
        string Intents,
        string SafetyDecisions,
        string Outcomes,
        string Snapshot,
        int IntentCount,
        int SafetyDecisionCount,
        int AllowedSafetyDecisionCount,
        int ExecutorInvocationCount,
        int OutcomeCount);

    private static string Program(
        string leak,
        string interval) =>
        $$"""
        ganglion 1;
        module Neural {
            neuron Evidence leaky
                threshold 1.0
                leak {{leak}}
                every {{interval}};
        }
        """;

    private static CompiledGanglionArtifact Compile(
        string source)
    {
        var result = GanglionCompiler.Compile(
            new GanglionCompilation(
                [new SourceText(
                    "m6.ganglion",
                    source)]));

        Assert.True(
            result.Success,
            string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(
                    static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));

        return Assert.IsType<CompiledGanglionArtifact>(
            result.Artifact);
    }

    private static void AssertInvalid(
        string source,
        string expectedCode)
    {
        var first = GanglionCompiler.Compile(
            new GanglionCompilation(
                [new SourceText(
                    "invalid-m6.ganglion",
                    source)]));
        var second = GanglionCompiler.Compile(
            new GanglionCompilation(
                [new SourceText(
                    "invalid-m6.ganglion",
                    source)]));

        Assert.Null(first.Artifact);
        Assert.Equal(
            first.Diagnostics,
            second.Diagnostics);
        Assert.Contains(
            first.Diagnostics,
            diagnostic =>
                diagnostic.Code == expectedCode);
    }
}
