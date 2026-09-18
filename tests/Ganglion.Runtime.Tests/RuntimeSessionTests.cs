using System.Reflection;
using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hosting;
using Ganglion.Runtime;
using Ganglion.Simulation;

namespace Ganglion.Runtime.Tests;

public sealed class RuntimeSessionTests
{
    [Fact]
    public void M10A_ValidArtifactActivatesWithExactIdentity()
    {
        var artifactBytes =
            CompileBytes(
                BasicProgram("Activate"));

        var inspection =
            DeploymentArtifactInspector.Inspect(
                artifactBytes);

        var loaded =
            RuntimeArtifactLoader.Load(
                artifactBytes);

        var session =
            new GanglionRuntimeSession(
                loaded);

        Assert.Equal(
            RuntimeSessionState.Active,
            session.State);
        Assert.Equal(
            inspection.ArtifactFileDigest,
            loaded.ArtifactFileDigest);
        Assert.Equal(
            inspection.Artifact!.ArtifactVersion.Value,
            loaded.ArtifactVersion);
        Assert.Equal(
            inspection.Artifact.Network.Version,
            loaded.NetworkVersion);
        Assert.Equal(
            NcsTime.Zero,
            session.CurrentTime);
    }

    [Fact]
    public void M10B_InvalidDeploymentEvidenceCannotCreateSession()
    {
        var canonical =
            CompileBytes(
                BasicProgram("Invalid"));

        var nonCanonical =
            canonical.Concat(
                Encoding.UTF8.GetBytes("\n"))
                .ToArray();

        Assert.Throws<RuntimeArtifactValidationException>(
            () => RuntimeArtifactLoader.Load(
                nonCanonical));

        var other =
            CompileBytes(
                BasicProgram("Other"));

        var otherManifest =
            DeploymentManifestSerializer.Serialize(
                DeploymentArtifactInspector.CreateManifest(
                    DeploymentArtifactInspector.Inspect(
                        other)));

        Assert.Throws<RuntimeArtifactValidationException>(
            () => RuntimeArtifactLoader.Load(
                canonical,
                Encoding.UTF8.GetBytes(
                    otherManifest)));

        var incompatible =
            RehashForRuntime(
                CompileArtifact(
                    BasicProgram(
                        "Incompatible")),
                "9.9");

        var incompatibleBytes =
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    incompatible));

        var exception =
            Assert.Throws<RuntimeArtifactValidationException>(
                () => RuntimeArtifactLoader.Load(
                    incompatibleBytes));

        Assert.Contains(
            exception.Findings,
            static finding =>
                finding.Code ==
                DeploymentValidationCodes.RuntimeSemanticIncompatible);
    }

    [Fact]
    public void M10C_SemanticInputMatchesReferenceRuntimeGateway()
    {
        var loaded =
            RuntimeArtifactLoader.Load(
                CompileBytes(
                    BasicProgram("Equivalent")));

        var session =
            new GanglionRuntimeSession(
                loaded);

        var input =
            Input(
                "Equivalent::Input",
                NcsTime.FromMilliseconds(10),
                1m,
                77);

        session.Submit(input);
        var step =
            session.RunUntilIdle();

        var reference =
            new ReferenceRuntime(
                loaded.Network);

        RuntimeInputGateway.Inject(
            reference,
            input);
        reference.RunUntilIdle();

        Assert.Equal(
            reference.GeneratedSpikes.ToArray(),
            session.GeneratedSpikes.ToArray());
        Assert.Equal(
            reference.GetState(
                new NeuronId(
                    "Equivalent::Output")),
            session.GetNeuronState(
                new NeuronId(
                    "Equivalent::Output")));
        Assert.Equal(
            reference.CurrentTime,
            step.CurrentTime);
    }

    [Fact]
    public void M10D_ActionIntentIsProjectedExactlyOnce()
    {
        var loaded =
            RuntimeArtifactLoader.Load(
                CompileBytes(
                    ActionProgram("Intent")));

        var session =
            new GanglionRuntimeSession(
                loaded);

        session.Submit(
            Input(
                "Intent::Input",
                NcsTime.Zero,
                1m,
                100));

        var first =
            session.RunUntilIdle();

        var intent =
            Assert.Single(
                first.NewActionIntents);

        Assert.Equal(
            new ActionBindingId(
                "Intent::Act"),
            intent.BindingId);
        Assert.Equal(
            "Run",
            intent.IntentType);
        Assert.Equal(
            new ResourceId("Tool"),
            intent.TargetResourceId);
        Assert.Equal(
            "Payload",
            intent.Payload);
        Assert.Equal(
            loaded.NetworkVersion,
            intent.NetworkVersion);

        var second =
            session.RunUntilIdle();

        Assert.Empty(
            second.NewActionIntents);
        Assert.Empty(
            second.NewGeneratedSpikes);
    }

    [Fact]
    public void M10E_RunNextTimestampProcessesCallerDrivenLogicalTime()
    {
        var loaded =
            RuntimeArtifactLoader.Load(
                CompileBytes(
                    BasicProgram("Step")));

        var session =
            new GanglionRuntimeSession(
                loaded);

        session.Submit(
            Input(
                "Step::Input",
                NcsTime.FromMilliseconds(10),
                1m,
                1));

        session.Submit(
            Input(
                "Step::Input",
                NcsTime.FromMilliseconds(20),
                1m,
                2));

        var first =
            session.RunNextTimestamp();

        Assert.True(first.Advanced);
        Assert.Equal(
            NcsTime.FromMilliseconds(10),
            first.CurrentTime);
        Assert.Single(
            first.NewGeneratedSpikes);

        var second =
            session.RunNextTimestamp();

        Assert.True(second.Advanced);
        Assert.Equal(
            NcsTime.FromMilliseconds(20),
            second.CurrentTime);
        Assert.Single(
            second.NewGeneratedSpikes);

        var third =
            session.RunNextTimestamp();

        Assert.False(third.Advanced);
        Assert.Equal(
            NcsTime.FromMilliseconds(20),
            third.CurrentTime);
    }

    [Fact]
    public void M10F_IdenticalSessionsProduceIdenticalResults()
    {
        var bytes =
            CompileBytes(
                ActionProgram("Deterministic"));

        var left =
            new GanglionRuntimeSession(
                RuntimeArtifactLoader.Load(
                    bytes));
        var right =
            new GanglionRuntimeSession(
                RuntimeArtifactLoader.Load(
                    bytes));

        var inputs = new[]
        {
            Input(
                "Deterministic::Input",
                NcsTime.Zero,
                1m,
                11),
            Input(
                "Deterministic::Input",
                NcsTime.FromMilliseconds(20),
                1m,
                12),
        };

        foreach (var input in inputs)
        {
            left.Submit(input);
            right.Submit(input);
        }

        var leftStep =
            left.RunUntilIdle();
        var rightStep =
            right.RunUntilIdle();

        Assert.Equal(
            StepSignature(leftStep),
            StepSignature(rightStep));

        Assert.Equal(
            CheckpointSignature(
                left.CreateCheckpoint()),
            CheckpointSignature(
                right.CreateCheckpoint()));
    }

    [Fact]
    public void M10G_RestoreDoesNotReemitHistoricalIntent()
    {
        var loaded =
            RuntimeArtifactLoader.Load(
                CompileBytes(
                    ActionProgram("Restore")));

        var original =
            new GanglionRuntimeSession(
                loaded);

        original.Submit(
            Input(
                "Restore::Input",
                NcsTime.Zero,
                1m,
                1));

        var first =
            original.RunUntilIdle();

        Assert.Single(
            first.NewActionIntents);

        var checkpoint =
            original.CreateCheckpoint();

        var restored =
            GanglionRuntimeSession.Restore(
                loaded,
                checkpoint);

        var noReplay =
            restored.RunUntilIdle();

        Assert.Empty(
            noReplay.NewActionIntents);

        var nextInput =
            Input(
                "Restore::Input",
                NcsTime.FromMilliseconds(10),
                1m,
                2);

        original.Submit(nextInput);
        restored.Submit(nextInput);

        var originalNext =
            original.RunUntilIdle();
        var restoredNext =
            restored.RunUntilIdle();

        Assert.Equal(
            StepSignature(originalNext),
            StepSignature(restoredNext));
        Assert.Equal(
            CheckpointSignature(
                original.CreateCheckpoint()),
            CheckpointSignature(
                restored.CreateCheckpoint()));
    }

    [Fact]
    public void M10H_CheckpointIdentityMismatchIsRejected()
    {
        var first =
            RuntimeArtifactLoader.Load(
                CompileBytes(
                    BasicProgram("FirstIdentity")));

        var second =
            RuntimeArtifactLoader.Load(
                CompileBytes(
                    BasicProgram("SecondIdentity")));

        var session =
            new GanglionRuntimeSession(
                first);

        var checkpoint =
            session.CreateCheckpoint();

        Assert.Throws<InvalidOperationException>(
            () => GanglionRuntimeSession.Restore(
                second,
                checkpoint));

        var wrongContract =
            checkpoint with
            {
                RuntimeSessionContractVersion =
                    "999",
            };

        Assert.Throws<InvalidOperationException>(
            () => GanglionRuntimeSession.Restore(
                first,
                wrongContract));
    }

    [Fact]
    public void M10I_StopIsTerminalAndDoesNotAddSemanticOutput()
    {
        var loaded =
            RuntimeArtifactLoader.Load(
                CompileBytes(
                    BasicProgram("Stop")));

        var session =
            new GanglionRuntimeSession(
                loaded);

        var before =
            session.GeneratedSpikes.Count;

        session.Stop();
        session.Stop();

        Assert.Equal(
            RuntimeSessionState.Stopped,
            session.State);
        Assert.Equal(
            before,
            session.GeneratedSpikes.Count);
        Assert.Empty(session.Trace);

        Assert.Throws<InvalidOperationException>(
            () => session.Submit(
                Input(
                    "Stop::Input",
                    NcsTime.Zero,
                    1m,
                    1)));

        Assert.Throws<InvalidOperationException>(
            () => session.RunUntilIdle());
    }

    [Fact]
    public void M10J_PropagationFaultTransitionsSessionAndBlocksFurtherWork()
    {
        var loaded =
            RuntimeArtifactLoader.Load(
                CompileBytes(
                    CycleProgram()));

        var session =
            new GanglionRuntimeSession(
                loaded,
                new RuntimeConfiguration
                {
                    MaxMicrostepsPerTimestamp = 32,
                    MaxEventsPerTimestamp = 100_000,
                });

        session.Submit(
            Input(
                "Cycle::Input",
                NcsTime.Zero,
                1m,
                5));

        var step =
            session.RunUntilIdle();

        Assert.Equal(
            RuntimeSessionState.Faulted,
            session.State);
        Assert.NotNull(step.Fault);
        Assert.NotEmpty(
            session.Trace);

        Assert.Throws<InvalidOperationException>(
            () => session.CreateCheckpoint());

        Assert.Throws<InvalidOperationException>(
            () => session.RunUntilIdle());

        Assert.Throws<InvalidOperationException>(
            () => session.Submit(
                Input(
                    "Cycle::Input",
                    NcsTime.FromMilliseconds(1),
                    1m,
                    6)));
    }

    [Fact]
    public void M10K_HostingAssemblyDoesNotReferenceSafetyOrSimulation()
    {
        var references =
            typeof(GanglionRuntimeSession)
                .Assembly
                .GetReferencedAssemblies()
                .Select(static name => name.Name)
                .ToArray();

        Assert.DoesNotContain(
            "Ganglion.Safety",
            references);
        Assert.DoesNotContain(
            "Ganglion.Simulation",
            references);

        var publicApi =
            typeof(GanglionRuntimeSession)
                .Assembly
                .GetExportedTypes()
                .SelectMany(static type =>
                    type.GetMembers())
                .Select(static member =>
                    member.ToString() ?? string.Empty)
                .ToArray();

        Assert.DoesNotContain(
            publicApi,
            static signature =>
                signature.Contains(
                    "IActionExecutor",
                    StringComparison.Ordinal));
    }

    [Fact]
    public void M10L_ObservationHasNoEffect()
    {
        var loaded =
            RuntimeArtifactLoader.Load(
                CompileBytes(
                    ActionProgram("Observe")));

        var observed =
            new GanglionRuntimeSession(
                loaded);
        var control =
            new GanglionRuntimeSession(
                loaded);

        var input =
            Input(
                "Observe::Input",
                NcsTime.Zero,
                1m,
                44);

        observed.Submit(input);
        control.Submit(input);

        _ = observed.State;
        _ = observed.CurrentTime;
        _ = observed.CurrentMicrostep;
        _ = observed.Fault;
        _ = observed.GeneratedSpikes;
        _ = observed.Evaluations;
        _ = observed.Trace;
        _ = observed.SpikeCausality;
        _ = observed.GetNeuronState(
            new NeuronId(
                "Observe::Output"));
        _ = observed.CreateCheckpoint();

        Assert.Equal(
            StepSignature(
                control.RunUntilIdle()),
            StepSignature(
                observed.RunUntilIdle()));
    }

    [Fact]
    public void M10M_VersionsRemainStable()
    {
        Assert.Equal(
            "1",
            GanglionRuntimeSession.ContractVersion);
        Assert.Equal(
            "0.4",
            ReferenceRuntime.SemanticVersion);
        Assert.Equal(
            "2",
            ReferenceRuntime.SnapshotFormatVersion);
        Assert.Equal(
            "1.2.0",
            GanglionCompiler.CompilerVersion);
        Assert.Equal(
            2,
            CanonicalArtifactSerializer.SchemaVersion);
        Assert.Equal(
            1,
            DeploymentManifestSerializer.SchemaVersion);
    }

    [Fact]
    public void ManifestValidatedArtifactCanActivate()
    {
        var bytes =
            CompileBytes(
                ActionProgram(
                    "ManifestActivation"));

        var manifest =
            DeploymentManifestSerializer.Serialize(
                DeploymentArtifactInspector.CreateManifest(
                    DeploymentArtifactInspector.Inspect(
                        bytes)));

        var loaded =
            RuntimeArtifactLoader.Load(
                bytes,
                Encoding.UTF8.GetBytes(
                    manifest));

        Assert.NotNull(
            loaded.Manifest);
        Assert.Equal(
            DeploymentManifestSerializer.SchemaVersion,
            loaded.Manifest!.SchemaVersion);
    }

    private static byte[] CompileBytes(
        string source) =>
        Encoding.UTF8.GetBytes(
            CanonicalArtifactSerializer.Serialize(
                CompileArtifact(source)));

    private static CompiledGanglionArtifact CompileArtifact(
        string source)
    {
        var result =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "m10.ganglion",
                            source),
                    ]));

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

    private static CompiledGanglionArtifact RehashForRuntime(
        CompiledGanglionArtifact artifact,
        string runtimeSemanticVersion)
    {
        var hashingType =
            typeof(GanglionCompiler)
                .Assembly
                .GetType(
                    "Ganglion.Compiler.CanonicalHashing",
                    throwOnError: true)!;

        var computeNetwork =
            hashingType.GetMethod(
                "ComputeNetworkVersion",
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Static)!;

        var networkVersion =
            (NetworkVersion)computeNetwork.Invoke(
                null,
                [
                    artifact.Network.Neurons,
                    artifact.Network.Synapses,
                    runtimeSemanticVersion,
                ])!;

        var network =
            new NetworkDefinition(
                networkVersion,
                artifact.Network.Neurons,
                artifact.Network.Synapses);

        var computeArtifact =
            hashingType.GetMethod(
                "ComputeArtifactVersion",
                BindingFlags.Public |
                BindingFlags.NonPublic |
                BindingFlags.Static)!;

        var artifactVersion =
            (ArtifactVersion)computeArtifact.Invoke(
                null,
                [
                    artifact.AuthoringLanguageVersion,
                    artifact.CompilerVersion,
                    artifact.StandardLibraryVersion,
                    runtimeSemanticVersion,
                    network,
                    artifact.SensoryBindings,
                    artifact.ActionBindings,
                ])!;

        return artifact with
        {
            RuntimeSemanticVersion =
                runtimeSemanticVersion,
            Network = network,
            ArtifactVersion =
                artifactVersion,
        };
    }

    private static string StepSignature(
        RuntimeSessionStep step) =>
        string.Join(
            "\n",
            [
                $"state={step.State}",
                $"time={step.CurrentTime.Nanoseconds}",
                $"advanced={step.Advanced}",
                $"fault={step.Fault}",
                "spikes=" +
                string.Join(
                    "|",
                    step.NewGeneratedSpikes.Select(
                        static spike =>
                            $"{spike.Sequence}:{spike.SourceId.Value}:{spike.Timestamp.Nanoseconds}:{spike.Strength}:{spike.CorrelationSequence}")),
                "intents=" +
                string.Join(
                    "|",
                    step.NewActionIntents.Select(
                        static intent =>
                            $"{intent.Id.Value}:{intent.BindingId.Value}:{intent.IntentType}:{intent.TargetResourceId.Value}:{intent.Payload}:{intent.LogicalTimestamp.Nanoseconds}:{intent.SourceSpikeSequence}:{intent.CorrelationSequence}:{intent.NetworkVersion.Value}:{intent.Priority}")),
            ]);

    private static string CheckpointSignature(
        RuntimeSessionCheckpoint checkpoint) =>
        string.Join(
            "\n",
            [
                checkpoint.RuntimeSessionContractVersion,
                checkpoint.ArtifactFileDigest.Value,
                checkpoint.ArtifactVersion,
                checkpoint.NetworkVersion.Value,
                checkpoint.ProcessedGeneratedSpikeCount.ToString(
                    System.Globalization.CultureInfo.InvariantCulture),
                RuntimeSnapshotJson.Serialize(
                    checkpoint.RuntimeSnapshot),
            ]);

    private static SemanticInput Input(
        string sourceNeuronId,
        NcsTime timestamp,
        decimal strength,
        ulong correlation) =>
        new(
            new SemanticInputBindingId(
                "test"),
            new NeuronId(
                sourceNeuronId),
            timestamp,
            strength,
            SemanticInputKind.Observation,
            ObservationQuality.Good,
            1,
            correlation);

    private static string BasicProgram(
        string module) =>
        $$"""
        ganglion 1;
        module {{module}} {
            input pulse Input;
            neuron Output accumulator threshold 1.0;
            connect input_output:
                Input -> Output
                weight 1.0
                delay 0ms;
        }
        """;

    private static string ActionProgram(
        string module) =>
        $$"""
        ganglion 1;
        module {{module}} {
            input pulse Input;
            neuron Output accumulator threshold 1.0;
            connect input_output:
                Input -> Output
                weight 1.0
                delay 0ms;
            action Act
                from Output
                intent "Run"
                resource "Tool"
                payload "Payload";
        }
        """;

    private static string CycleProgram() =>
        """
        ganglion 1;
        module Cycle {
            input pulse Input;
            neuron A accumulator threshold 1.0;
            neuron B accumulator threshold 1.0;
            connect input_a:
                Input -> A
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
        """;
}
