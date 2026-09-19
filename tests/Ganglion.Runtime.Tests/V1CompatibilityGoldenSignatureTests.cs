using System.Security.Cryptography;
using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hosting;
using Ganglion.Recovery;
using Ganglion.Release;
using Ganglion.Simulation;

namespace Ganglion.Runtime.Tests;

public sealed class V1CompatibilityGoldenSignatureTests
{
    private const string ExpectedSignatures =
        """
        gngc=sha256:812520dccc907eb07eef0cf554f9a7464922d3cc484b95aca06680e0df222dd7
        gngm=sha256:af46e192ab576d34743e93e9e066558ce45db56e534ab5bb48ce3f514956a6e7
        runtimeSnapshot=sha256:f79318f7e40694744766ddd61bf020fce0ff89b86ca17084099d4f68aff326c6
        recoveryCheckpoint=sha256:749ea63aa2b924f9fe4a39382a670d7983172c15a4532487c7c305563fd9195f
        """;

    [Fact]
    public void FrozenV1CanonicalOutputsMatchGoldenSignatures()
    {
        Assert.Equal(
            "1.0.0",
            GanglionReleaseInfo.ReleaseVersion);

        var compiled =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "compatibility/v1/golden.ganglion",
                            Source),
                    ]));

        Assert.True(
            compiled.Success,
            string.Join(
                Environment.NewLine,
                compiled.Diagnostics.Select(
                    static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));

        var artifact =
            Assert.IsType<CompiledGanglionArtifact>(
                compiled.Artifact);

        var artifactBytes =
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact));

        var inspection =
            DeploymentArtifactInspector.Inspect(
                artifactBytes);

        Assert.True(
            inspection.IsValid);

        var manifestBytes =
            Encoding.UTF8.GetBytes(
                DeploymentManifestSerializer.Serialize(
                    DeploymentArtifactInspector.CreateManifest(
                        inspection)));

        var validated =
            RuntimeArtifactLoader.Load(
                artifactBytes,
                manifestBytes);

        var session =
            new GanglionRuntimeSession(
                validated);

        session.Submit(
            Input(
                10,
                1001));

        session.RunUntil(
            NcsTime.FromMilliseconds(
                50));

        session.Submit(
            Input(
                120,
                1002));

        session.RunUntilIdle();

        Assert.Equal(
            RuntimeSessionState.Active,
            session.State);
        Assert.Null(
            session.Fault);

        var runtimeCheckpoint =
            session.CreateCheckpoint();

        var runtimeSnapshotBytes =
            Encoding.UTF8.GetBytes(
                RuntimeSnapshotJson.Serialize(
                    runtimeCheckpoint
                        .RuntimeSnapshot));

        var recoveryCheckpointBytes =
            ActionLifecycleRecoveryCheckpointJson
                .SerializeUtf8(
                    new ActionLifecycleRecoveryCheckpoint(
                        GanglionLifecycleControlSession
                            .RecoveryContractVersion,
                        runtimeCheckpoint,
                        [],
                        []));

        var actual =
            string.Join(
                "\n",
                $"gngc={Digest(artifactBytes)}",
                $"gngm={Digest(manifestBytes)}",
                $"runtimeSnapshot={Digest(runtimeSnapshotBytes)}",
                $"recoveryCheckpoint={Digest(recoveryCheckpointBytes)}");

        Assert.Equal(
            ExpectedSignatures.Trim(),
            actual);
    }

    private static SemanticInput Input(
        long milliseconds,
        ulong correlationSequence) =>
        new(
            new SemanticInputBindingId(
                "golden-v1-input"),
            new NeuronId(
                "GoldenV1::Kick"),
            NcsTime.FromMilliseconds(
                milliseconds),
            1m,
            SemanticInputKind.Observation,
            ObservationQuality.Good,
            1,
            correlationSequence);

    private static string Digest(
        ReadOnlySpan<byte> bytes) =>
        "sha256:" +
        Convert.ToHexString(
                SHA256.HashData(
                    bytes))
            .ToLowerInvariant();

    private const string Source =
        """
        ganglion 1;
        module GoldenV1 {
            input bool Sensor mode level {
                true -> SensorTrue;
                false -> SensorFalse;
                unknown -> SensorUnknown;
            };
            input pulse Kick;
            neuron Evidence leaky
                threshold 1.5
                leak 0.2
                every 100ms
                refractory 10ms;
            connect kick_evidence:
                Kick -> Evidence
                weight 0.5
                delay 2ms;
            action Act
                from Evidence
                intent "Run"
                resource "Tool"
                payload "Payload";
        }
        """;
}
