using System.Text;
using System.Text.Json;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hosting;
using Ganglion.LogSchema;
using Ganglion.LogVerifier;
using Ganglion.Recovery;
using Ganglion.Runtime;

namespace Ganglion.Runtime.Tests;

public sealed class SerializedArtifactCorruptionTests
{
    [Fact]
    public void CompiledArtifactCorruptionIsRejectedDeterministically()
    {
        var target =
            CompileTarget(
                "ArtifactCorruption");

        foreach (var corrupted in new[]
                 {
                     Truncate(
                         target.Bytes),
                     AppendGarbage(
                         target.Bytes),
                     InvalidUtf8(
                         target.Bytes),
                 })
        {
            var first =
                DeploymentArtifactInspector.Inspect(
                    corrupted);

            var second =
                DeploymentArtifactInspector.Inspect(
                    corrupted);

            Assert.False(
                first.IsValid);
            Assert.Equal(
                first.Findings,
                second.Findings);
            Assert.Equal(
                first.ArtifactFileDigest,
                second.ArtifactFileDigest);
        }
    }

    [Fact]
    public void DeploymentManifestCorruptionIsRejectedDeterministically()
    {
        var target =
            CompileTarget(
                "ManifestCorruption");

        foreach (var corrupted in new[]
                 {
                     Truncate(
                         target.ManifestBytes),
                     AppendGarbage(
                         target.ManifestBytes),
                     InvalidUtf8(
                         target.ManifestBytes),
                 })
        {
            var first =
                DeploymentArtifactInspector
                    .ValidateWithManifest(
                        target.Bytes,
                        corrupted);

            var second =
                DeploymentArtifactInspector
                    .ValidateWithManifest(
                        target.Bytes,
                        corrupted);

            Assert.False(
                first.IsValid);
            Assert.Equal(
                first.Findings,
                second.Findings);
        }
    }

    [Fact]
    public void RecoveryCheckpointStructuralCorruptionIsRejectedDeterministically()
    {
        var bytes =
            CreateRecoveryCheckpointBytes();

        var text =
            Encoding.UTF8.GetString(
                bytes);

        var wrongVersion =
            Encoding.UTF8.GetBytes(
                text.Replace(
                    @"""formatVersion"":1",
                    @"""formatVersion"":999",
                    StringComparison.Ordinal));

        Assert.NotEqual(
            bytes,
            wrongVersion);

        foreach (var corrupted in new[]
                 {
                     Truncate(
                         bytes),
                     wrongVersion,
                     Encoding.UTF8.GetBytes(
                         @"{""formatVersion"":1,""checkpoint"":null}"),
                     Encoding.UTF8.GetBytes(
                         @"{""formatVersion"":1,""checkpoint"":"),
                 })
        {
            AssertDeterministicException(
                () =>
                    ActionLifecycleRecoveryCheckpointJson
                        .Deserialize(
                            corrupted));
        }
    }

    [Fact]
    public void AnalysisPatternCorruptionIsRejectedDeterministically()
    {
        var target =
            CompileTarget(
                "PatternCorruption");

        var patternBytes =
            CompilePatternBytes(
                target);

        var text =
            Encoding.UTF8.GetString(
                patternBytes);

        var hashMarker =
            @"""patternArtifactVersion"":""sha256:";

        var hashIndex =
            text.IndexOf(
                hashMarker,
                StringComparison.Ordinal);

        Assert.True(
            hashIndex >= 0);

        var hashValueIndex =
            hashIndex +
            hashMarker.Length;

        var replacement =
            text[hashValueIndex] == '0'
                ? '1'
                : '0';

        var hashCorruptedText =
            text[..hashValueIndex] +
            replacement +
            text[(hashValueIndex + 1)..];

        foreach (var corrupted in new[]
                 {
                     Truncate(
                         patternBytes),
                     AppendNewline(
                         patternBytes),
                     InvalidUtf8(
                         patternBytes),
                     Encoding.UTF8.GetBytes(
                         hashCorruptedText),
                 })
        {
            AssertDeterministicException(
                () =>
                    AnalysisPatternArtifactSerializer
                        .Load(
                            corrupted));
        }
    }

    [Fact]
    public void ImmutableLogCorruptionFailsIntegrityDeterministically()
    {
        var target =
            CompileTarget(
                "LogCorruption");

        var patternBytes =
            CompilePatternBytes(
                target);

        var logBytes =
            BuildBasicLog(
                target);

        var baseline =
            StaticLogVerifier.Verify(
                logBytes,
                patternBytes);

        Assert.True(
            baseline.IsValid,
            LogVerificationReportSerializer.Serialize(
                baseline));

        var lines =
            Encoding.UTF8.GetString(
                    logBytes)
                .Split(
                    '\n',
                    StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(
            3,
            lines.Length);

        var removedMiddle =
            Encoding.UTF8.GetBytes(
                lines[0] +
                "\n" +
                lines[2] +
                "\n");

        foreach (var corrupted in new[]
                 {
                     logBytes[..^1],
                     AppendCarriageReturnBeforeFinalNewline(
                         logBytes),
                     InvalidUtf8(
                         logBytes),
                     removedMiddle,
                 })
        {
            var first =
                StaticLogVerifier.Verify(
                    corrupted,
                    patternBytes);

            var second =
                StaticLogVerifier.Verify(
                    corrupted,
                    patternBytes);

            Assert.False(
                first.IsValid);
            Assert.Equal(
                VerificationStatus.Fail,
                first.IntegrityStatus);
            Assert.Equal(
                LogVerificationReportSerializer.Serialize(
                    first),
                LogVerificationReportSerializer.Serialize(
                    second));
        }
    }

    private static void AssertDeterministicException(
        Action action)
    {
        var first =
            Record.Exception(
                action);

        var second =
            Record.Exception(
                action);

        Assert.NotNull(
            first);
        Assert.NotNull(
            second);
        Assert.Equal(
            first.GetType(),
            second.GetType());
        Assert.Equal(
            first.Message,
            second.Message);
    }

    private static byte[] CreateRecoveryCheckpointBytes()
    {
        var neuron =
            new NeuronId(
                "CheckpointSource");

        var network =
            new NetworkDefinition(
                new NetworkVersion(
                    "corruption-checkpoint"),
                [
                    new NeuronDefinition(
                        neuron,
                        1m),
                ],
                []);

        var runtime =
            new ReferenceRuntime(
                network);

        var runtimeCheckpoint =
            new RuntimeSessionCheckpoint(
                GanglionRuntimeSession.ContractVersion,
                new ArtifactFileDigest(
                    "sha256:" +
                    new string(
                        '0',
                        64)),
                "corruption-artifact",
                network.Version,
                0,
                runtime.CreateSnapshot());

        var checkpoint =
            new ActionLifecycleRecoveryCheckpoint(
                GanglionLifecycleControlSession
                    .RecoveryContractVersion,
                runtimeCheckpoint,
                [],
                []);

        var bytes =
            ActionLifecycleRecoveryCheckpointJson
                .SerializeUtf8(
                    checkpoint);

        var restored =
            ActionLifecycleRecoveryCheckpointJson
                .Deserialize(
                    bytes);

        Assert.Equal(
            checkpoint.RecoveryContractVersion,
            restored.RecoveryContractVersion);

        return bytes;
    }

    private static TargetArtifact CompileTarget(
        string module)
    {
        var result =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "corruption.ganglion",
                            ProgramText(
                                module)),
                    ]));

        Assert.True(
            result.Success,
            string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(
                    static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));

        var artifact =
            Assert.IsType<CompiledGanglionArtifact>(
                result.Artifact);

        var bytes =
            Encoding.UTF8.GetBytes(
                CanonicalArtifactSerializer.Serialize(
                    artifact));

        var inspection =
            DeploymentArtifactInspector.Inspect(
                bytes);

        Assert.True(
            inspection.IsValid);

        var manifestBytes =
            Encoding.UTF8.GetBytes(
                DeploymentManifestSerializer.Serialize(
                    DeploymentArtifactInspector.CreateManifest(
                        inspection)));

        return new TargetArtifact(
            bytes,
            manifestBytes,
            artifact,
            inspection.ArtifactFileDigest.Value);
    }

    private static byte[] CompilePatternBytes(
        TargetArtifact target)
    {
        var source =
            Encoding.UTF8.GetBytes(
                JsonSerializer.Serialize(
                    new
                    {
                        sourceVersion = 1,
                        profileId =
                            "corruption",
                        rules =
                            new object[]
                            {
                                new
                                {
                                    id =
                                        "no-faults",
                                    kind =
                                        "Forbid",
                                    match =
                                        new
                                        {
                                            recordType =
                                                ExecutionLogRecordType
                                                    .FaultRaised
                                                    .ToString(),
                                            attributes =
                                                new Dictionary<string, string>(),
                                        },
                                },
                            },
                    }));

        var result =
            AnalysisPatternCompiler.Compile(
                source,
                target.Bytes);

        Assert.True(
            result.Success,
            string.Join(
                Environment.NewLine,
                result.Diagnostics.Select(
                    static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));

        var artifact =
            Assert.IsType<AnalysisPatternArtifact>(
                result.Artifact);

        var bytes =
            AnalysisPatternArtifactSerializer
                .SerializeUtf8(
                    artifact);

        var restored =
            AnalysisPatternArtifactSerializer.Load(
                bytes);

        Assert.True(
            bytes.AsSpan().SequenceEqual(
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        restored)));

        return bytes;
    }

    private static byte[] BuildBasicLog(
        TargetArtifact target)
    {
        var specs =
            new[]
            {
                new LogSpec(
                    ExecutionLogRecordType.SessionStarted,
                    null,
                    [
                        Pair(
                            "profile",
                            "basic"),
                    ]),
                new LogSpec(
                    ExecutionLogRecordType.ArtifactActivated,
                    0,
                    [
                        Pair(
                            "artifactFileDigest",
                            target.Digest),
                        Pair(
                            "artifactVersion",
                            target.Artifact.ArtifactVersion.Value),
                        Pair(
                            "networkVersion",
                            target.Artifact.Network.Version.Value),
                    ]),
                new LogSpec(
                    ExecutionLogRecordType.SessionStopped,
                    0,
                    []),
            };

        var builder =
            new StringBuilder();

        var previous =
            ExecutionLogSchema.ZeroHash;

        ulong sequence =
            1;

        foreach (var spec in specs)
        {
            var record =
                ExecutionLogCanonical.Create(
                    sequence,
                    spec.RecordType,
                    spec.LogicalTimestamp,
                    spec.Attributes,
                    previous);

            builder.Append(
                ExecutionLogCanonical.Serialize(
                    record));
            builder.Append(
                '\n');

            previous =
                record.RecordHash;
            sequence++;
        }

        return Encoding.UTF8.GetBytes(
            builder.ToString());
    }

    private static KeyValuePair<string, string> Pair(
        string key,
        string value) =>
        new(
            key,
            value);

    private static byte[] Truncate(
        byte[] bytes)
    {
        Assert.True(
            bytes.Length > 4);

        return bytes[
            ..(bytes.Length / 2)];
    }

    private static byte[] AppendGarbage(
        byte[] bytes) =>
        bytes
            .Concat(
                Encoding.UTF8.GetBytes(
                    "garbage"))
            .ToArray();

    private static byte[] AppendNewline(
        byte[] bytes) =>
        bytes
            .Concat(
                new byte[]
                {
                    (byte)'\n',
                })
            .ToArray();

    private static byte[] InvalidUtf8(
        byte[] bytes)
    {
        var corrupted =
            bytes.ToArray();

        corrupted[
            corrupted.Length / 2] =
            0xff;

        return corrupted;
    }

    private static byte[]
        AppendCarriageReturnBeforeFinalNewline(
            byte[] bytes)
    {
        Assert.Equal(
            (byte)'\n',
            bytes[^1]);

        return bytes[..^1]
            .Concat(
                new byte[]
                {
                    (byte)'\r',
                    (byte)'\n',
                })
            .ToArray();
    }

    private static string ProgramText(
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

    private sealed record TargetArtifact(
        byte[] Bytes,
        byte[] ManifestBytes,
        CompiledGanglionArtifact Artifact,
        string Digest);

    private sealed record LogSpec(
        ExecutionLogRecordType RecordType,
        long? LogicalTimestamp,
        IReadOnlyList<KeyValuePair<string, string>>
            Attributes);
}
