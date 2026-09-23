using System.Reflection;
using System.Text;
using Ganglion.Adapters;
using Ganglion.Analysis;
using Ganglion.Cli;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hardware;
using Ganglion.LocalHost;
using Ganglion.LogSchema;
using Ganglion.LogVerifier;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class M22AnalysisPilotTests : IDisposable
{
    private readonly string root;

    public M22AnalysisPilotTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m22-analysis",
                Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(
            root);
    }

    public void Dispose()
    {
        if (Directory.Exists(
                root))
        {
            Directory.Delete(
                root,
                recursive: true);
        }
    }

    [Fact]
    public void M22AI_AJ_AK_StockerProducesFrozenLogThenCompilesAndVerifiesOffline()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        WriteGeneratedProject(
            generated);

        var logPath =
            Path.Combine(
                root,
                "Stocker.gnglog");

        var patternPath =
            Path.Combine(
                root,
                "Stocker.gngp");

        Assert.False(
            File.Exists(
                patternPath));

        RunPilot(
            generated,
            logPath,
            submitOperation: true);

        Assert.True(
            File.Exists(
                logPath));

        var frozenLog =
            File.ReadAllBytes(
                logPath);

        Assert.NotEmpty(
            frozenLog);

        Assert.Equal(
            (byte)'\n',
            frozenLog[^1]);

        Assert.False(
            File.Exists(
                patternPath));

        var records =
            ParseRecords(
                frozenLog);

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                    ExecutionLogRecordType.SessionStarted);

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                    ExecutionLogRecordType.ActionDispatched);

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                    ExecutionLogRecordType.SessionStopped);

        var sourceBytes =
            File.ReadAllBytes(
                Path.Combine(
                    root,
                    "Stocker.gnga"));

        var artifactBytes =
            File.ReadAllBytes(
                Path.Combine(
                    root,
                    "Stocker.gngc"));

        var compilation =
            AnalysisPatternCompiler.Compile(
                sourceBytes,
                artifactBytes);

        Assert.True(
            compilation.Success,
            string.Join(
                Environment.NewLine,
                compilation.Diagnostics
                    .Select(
                        static diagnostic =>
                            $"{diagnostic.Code}: {diagnostic.Message}")));

        var pattern =
            Assert.IsType<AnalysisPatternArtifact>(
                compilation.Artifact);

        Assert.Equal(
            "Stocker.acceptance",
            pattern.ProfileId);

        Assert.Equal(
            generated.Artifact
                .ArtifactVersion
                .Value,
            pattern.TargetArtifactVersion);

        Assert.Equal(
            generated.Artifact
                .Network
                .Version
                .Value,
            pattern.TargetNetworkVersion);

        var inspection =
            DeploymentArtifactInspector.Inspect(
                artifactBytes);

        Assert.True(
            inspection.IsValid);

        Assert.Equal(
            inspection.ArtifactFileDigest.Value,
            pattern.TargetArtifactFileDigest);

        Assert.Equal(
            artifactBytes,
            AnalysisPatternArtifactSerializer
                .DecodeEmbeddedArtifact(
                    pattern));

        Assert.Equal(
            [
                "no-faults",
                "one-dispatch",
            ],
            pattern.Rules
                .Select(
                    static rule => rule.Id)
                .ToArray());

        File.WriteAllBytes(
            patternPath,
            AnalysisPatternArtifactSerializer
                .SerializeUtf8(
                    pattern));

        var first =
            StaticLogVerifier.Verify(
                File.ReadAllBytes(
                    logPath),
                File.ReadAllBytes(
                    patternPath));

        var second =
            StaticLogVerifier.Verify(
                File.ReadAllBytes(
                    logPath),
                File.ReadAllBytes(
                    patternPath));

        Assert.True(
            first.IsValid,
            LogVerificationReportSerializer
                .Serialize(
                    first));

        Assert.Equal(
            VerificationStatus.Pass,
            first.IntegrityStatus);

        Assert.Equal(
            VerificationStatus.Pass,
            first.GenericStatus);

        Assert.Equal(
            VerificationStatus.Pass,
            first.PatternStatus);

        Assert.Empty(
            first.Findings);

        Assert.Equal(
            first.LogRootHash,
            second.LogRootHash);

        Assert.Equal(
            LogVerificationReportSerializer
                .Serialize(
                    first),
            LogVerificationReportSerializer
                .Serialize(
                    second));
    }

    [Fact]
    public void M22AK_StockerAnalysisRulesProduceDeterministicFindingWhenDispatchIsMissing()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        WriteGeneratedProject(
            generated);

        var logPath =
            Path.Combine(
                root,
                "Stocker.no-dispatch.gnglog");

        RunPilot(
            generated,
            logPath,
            submitOperation: false);

        var compilation =
            AnalysisPatternCompiler.Compile(
                File.ReadAllBytes(
                    Path.Combine(
                        root,
                        "Stocker.gnga")),
                File.ReadAllBytes(
                    Path.Combine(
                        root,
                        "Stocker.gngc")));

        Assert.True(
            compilation.Success);

        var patternBytes =
            AnalysisPatternArtifactSerializer
                .SerializeUtf8(
                    Assert.IsType<AnalysisPatternArtifact>(
                        compilation.Artifact));

        var first =
            StaticLogVerifier.Verify(
                File.ReadAllBytes(
                    logPath),
                patternBytes);

        var second =
            StaticLogVerifier.Verify(
                File.ReadAllBytes(
                    logPath),
                patternBytes);

        Assert.False(
            first.IsValid);

        Assert.Equal(
            VerificationStatus.Pass,
            first.IntegrityStatus);

        Assert.Equal(
            VerificationStatus.Pass,
            first.GenericStatus);

        Assert.Equal(
            VerificationStatus.Fail,
            first.PatternStatus);

        var finding =
            Assert.Single(
                first.Findings);

        Assert.Equal(
            VerificationCategory.Pattern,
            finding.Category);

        Assert.Equal(
            "one-dispatch",
            finding.RuleId);

        Assert.Equal(
            LogVerificationCodes.PatternCount,
            finding.Code);

        Assert.Equal(
            LogVerificationReportSerializer
                .Serialize(
                    first),
            LogVerificationReportSerializer
                .Serialize(
                    second));
    }

    [Fact]
    public void M22AL_LocalHostAndExecutionAssembliesRemainBlindToAnalysisArtifacts()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var localHost =
            GeneratedFile(
                generated,
                "local-host.json");

        Assert.DoesNotContain(
            ".gnga",
            localHost,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            ".gngp",
            localHost,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "Stocker.acceptance",
            localHost,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "\"analysis\"",
            localHost,
            StringComparison.Ordinal);

        var assemblies =
            new[]
            {
                typeof(GanglionLocalSession)
                    .Assembly,
                typeof(GanglionProductionHost)
                    .Assembly,
                typeof(Ganglion.LocalHost.Program)
                    .Assembly,
            };

        foreach (var assembly in assemblies)
        {
            var references =
                assembly
                    .GetReferencedAssemblies()
                    .Select(
                        static item =>
                            item.Name ??
                            string.Empty)
                    .ToArray();

            Assert.DoesNotContain(
                "Ganglion.Analysis",
                references);

            Assert.DoesNotContain(
                "Ganglion.LogVerifier",
                references);
        }
    }

    private void RunPilot(
        GeneratedEquipmentProject generated,
        string logPath,
        bool submitOperation)
    {
        var configuration =
            LoadLocalHostConfiguration();

        var vendor =
            Assert.IsType<VirtualVendorAdapter>(
                Invoke(
                    configuration,
                    "CreateVirtualVendor"));

        using var log =
            new AppendOnlyExecutionLogWriter(
                new FileExecutionLogSink(
                    logPath));

        using var session =
            new GanglionLocalSession(
                new LocalSessionDefinition(
                    Encoding.UTF8.GetBytes(
                        GeneratedFile(
                            generated,
                            "Stocker.gngc")),
                    Encoding.UTF8.GetBytes(
                        GeneratedFile(
                            generated,
                            "Stocker.gngm")),
                    Assert.IsType<OutcomeFeedbackBinding>(
                        Invoke(
                            configuration,
                            "CreateOutcomeFeedback")),
                    Assert.IsType<SafetyContextSnapshot>(
                        Invoke(
                            configuration,
                            "CreateSafetyContext")),
                    (int)GetProperty(
                        configuration,
                        "MaxTimestampStepsPerRun")),
                Assert.IsAssignableFrom<ISafetyKernel>(
                    Invoke(
                        configuration,
                        "CreateSafetyKernel")),
                vendor,
                new FileRecoveryCheckpointStore(
                    Path.Combine(
                        root,
                        submitOperation
                            ? "Stocker.checkpoint.json"
                            : "Stocker.no-dispatch.checkpoint.json")),
                log);

        Assert.Equal(
            ProductionHostState.Ready,
            session.Start().State);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            session.ConnectVendor(
                1,
                NcsTime.Zero).Status);

        if (submitOperation)
        {
            session.SubmitOperation(
                new Ganglion.Equipment.OperationId(
                    "Stocker::MoveX"),
                new NcsTime(1),
                9101);

            session.RunUntilQuiescent();

            Assert.Equal(
                1,
                vendor.ExternalCreateCount);
        }
        else
        {
            Assert.Equal(
                0,
                vendor.ExternalCreateCount);
        }

        session.Stop();
    }

    private static ExecutionLogRecord[] ParseRecords(
        byte[] bytes) =>
        Encoding.UTF8
            .GetString(
                bytes)
            .Split(
                '\n',
                StringSplitOptions
                    .RemoveEmptyEntries)
            .Select(
                ExecutionLogCanonical
                    .Deserialize)
            .ToArray();

    private static EquipmentPilotSeedDocument LoadCommittedSeed()
    {
        var path =
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "M22",
                "Stocker.seed.json");

        return EquipmentPilotSeedSerializer
            .Deserialize(
                File.ReadAllText(
                    path,
                    Encoding.UTF8));
    }

    private void WriteGeneratedProject(
        GeneratedEquipmentProject generated)
    {
        foreach (var file in
                 generated.Files)
        {
            File.WriteAllText(
                Path.Combine(
                    root,
                    file.FileName),
                file.Content,
                new UTF8Encoding(false));
        }
    }

    private object LoadLocalHostConfiguration()
    {
        var type =
            typeof(Ganglion.LocalHost.Program)
                .Assembly
                .GetType(
                    "Ganglion.LocalHost.LocalHostFileConfiguration",
                    throwOnError: true)!;

        var load =
            type.GetMethod(
                "Load",
                BindingFlags.Public |
                BindingFlags.Static)
            ?? throw new InvalidOperationException(
                "LocalHostFileConfiguration.Load was not found.");

        return load.Invoke(
                   null,
                   [
                       Path.Combine(
                           root,
                           "local-host.json"),
                   ])
               ?? throw new InvalidOperationException(
                   "LocalHost configuration load returned null.");
    }

    private static object Invoke(
        object target,
        string methodName)
    {
        var method =
            target
                .GetType()
                .GetMethod(
                    methodName,
                    BindingFlags.Public |
                    BindingFlags.Instance)
            ?? throw new InvalidOperationException(
                $"Method '{methodName}' was not found.");

        return method.Invoke(
                   target,
                   null)
               ?? throw new InvalidOperationException(
                   $"Method '{methodName}' returned null.");
    }

    private static object GetProperty(
        object target,
        string propertyName)
    {
        var property =
            target
                .GetType()
                .GetProperty(
                    propertyName,
                    BindingFlags.Public |
                    BindingFlags.Instance)
            ?? throw new InvalidOperationException(
                $"Property '{propertyName}' was not found.");

        return property.GetValue(
                   target)
               ?? throw new InvalidOperationException(
                   $"Property '{propertyName}' returned null.");
    }

    private static string GeneratedFile(
        GeneratedEquipmentProject project,
        string fileName) =>
        Assert.Single(
                project.Files,
                item =>
                    item.FileName ==
                    fileName)
            .Content;
}
