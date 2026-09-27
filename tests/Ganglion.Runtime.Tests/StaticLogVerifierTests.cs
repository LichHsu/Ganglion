using System.Text;
using System.Text.Json;
using Ganglion.Adapters;
using Ganglion.Analysis;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hardware;
using Ganglion.LocalHost;
using Ganglion.LogSchema;
using Ganglion.LogVerifier;
using Ganglion.Production;
using Ganglion.Release;
using Ganglion.Safety;
using Ganglion.Vendors.Abstractions;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class StaticLogVerifierTests
{
    [Fact]
    public void M19A_RuntimeSideIsPatternBlind()
    {
        foreach (var type in new[]
                 {
                     typeof(GanglionLocalSession),
                     typeof(GanglionProductionHost),
                     typeof(Ganglion.Hosting.GanglionRuntimeSession),
                     typeof(Ganglion.Runtime.ReferenceRuntime),
                     typeof(GanglionLifecycleControlSession),
                     typeof(ReferenceSafetyKernel),
                     typeof(HardwareSensoryGateway),
                     typeof(IVendorAdapter),
                     typeof(VirtualVendorAdapter),
                 })
        {
            var references =
                type.Assembly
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

        var configurationNames =
            typeof(LocalSessionDefinition)
                .GetMembers()
                .Select(
                    static member =>
                        member.Name)
                .ToArray();

        Assert.DoesNotContain(
            configurationNames,
            static name =>
                name.Contains(
                    "Pattern",
                    StringComparison.OrdinalIgnoreCase) ||
                name.Contains(
                    "Verifier",
                    StringComparison.OrdinalIgnoreCase) ||
                name.Contains(
                    "gngp",
                    StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void M19B_CompiledPatternBindsExactTarget()
    {
        var target =
            CompileTarget(
                "PatternBind");

        var pattern =
            CompilePattern(
                target,
                NoFaultSource());

        Assert.Equal(
            target.Digest,
            pattern.TargetArtifactFileDigest);
        Assert.Equal(
            target.Artifact.ArtifactVersion.Value,
            pattern.TargetArtifactVersion);
        Assert.Equal(
            target.Artifact.Network.Version.Value,
            pattern.TargetNetworkVersion);

        Assert.Equal(
            target.Bytes,
            AnalysisPatternArtifactSerializer
                .DecodeEmbeddedArtifact(
                    pattern));
    }

    [Fact]
    public void M19C_GngpIsSelfContainedForVerification()
    {
        var target =
            CompileTarget(
                "SelfContained");

        var pattern =
            CompilePattern(
                target,
                NoFaultSource());

        var log =
            BasicLog(
                target);

        var result =
            StaticLogVerifier.Verify(
                log,
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.True(
            result.IsValid);
        Assert.Equal(
            VerificationStatus.Pass,
            result.IntegrityStatus);
        Assert.Equal(
            VerificationStatus.Pass,
            result.GenericStatus);
        Assert.Equal(
            VerificationStatus.Pass,
            result.PatternStatus);
    }

    [Fact]
    public void M19D_PatternArtifactIsDeterministicAndTargetSensitive()
    {
        var leftTarget =
            CompileTarget(
                "StablePattern");
        var rightTarget =
            CompileTarget(
                "StablePattern");

        var source =
            NoFaultSource();

        var left =
            CompilePattern(
                leftTarget,
                source);

        var right =
            CompilePattern(
                rightTarget,
                source);

        Assert.Equal(
            AnalysisPatternArtifactSerializer
                .SerializeUtf8(
                    left),
            AnalysisPatternArtifactSerializer
                .SerializeUtf8(
                    right));

        Assert.Equal(
            left.PatternArtifactVersion,
            right.PatternArtifactVersion);

        var changedSource =
            Source(
                "changed",
                Rule(
                    "no-faults",
                    "Forbid",
                    match:
                        Match(
                            ExecutionLogRecordType.FaultRaised)),
                Rule(
                    "one-stop",
                    "RequireCount",
                    match:
                        Match(
                            ExecutionLogRecordType.SessionStopped),
                    minimum: 1,
                    maximumCount: 1));

        var changed =
            CompilePattern(
                leftTarget,
                changedSource);

        Assert.NotEqual(
            left.PatternArtifactVersion,
            changed.PatternArtifactVersion);
    }

    [Fact]
    public void M19E_EmbeddedTargetTamperingIsRejected()
    {
        var target =
            CompileTarget(
                "TamperTarget");

        var pattern =
            CompilePattern(
                target,
                NoFaultSource());

        var bytes =
            AnalysisPatternArtifactSerializer
                .SerializeUtf8(
                    pattern);

        var text =
            Encoding.UTF8.GetString(
                bytes);

        var marker =
            "\"embeddedArtifact\":\"";

        var start =
            text.IndexOf(
                marker,
                StringComparison.Ordinal);

        Assert.True(
            start >= 0);

        start += marker.Length;

        var replacement =
            text[start] == 'A'
                ? 'B'
                : 'A';

        var tampered =
            text[..start] +
            replacement +
            text[(start + 1)..];

        Assert.Throws<InvalidOperationException>(
            () =>
                AnalysisPatternArtifactSerializer.Load(
                    Encoding.UTF8.GetBytes(
                        tampered)));
    }

    [Fact]
    public void M19F_TargetIdentityMismatchFailsBeforePatternPass()
    {
        var targetA =
            CompileTarget(
                "TargetA");

        var targetB =
            CompileTarget(
                "TargetB");

        var patternB =
            CompilePattern(
                targetB,
                NoFaultSource());

        var result =
            StaticLogVerifier.Verify(
                BasicLog(
                    targetA),
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        patternB));

        Assert.False(
            result.IsValid);

        Assert.Equal(
            VerificationStatus.Fail,
            result.GenericStatus);

        Assert.Equal(
            VerificationStatus.NotEvaluated,
            result.PatternStatus);

        Assert.Contains(
            result.Findings,
            static finding =>
                finding.Code ==
                LogVerificationCodes.TargetArtifactMismatch);
    }

    [Fact]
    public void M19G_LogIntegrityPrecedesSemanticAnalysis()
    {
        var target =
            CompileTarget(
                "IntegrityTarget");

        var pattern =
            CompilePattern(
                target,
                NoFaultSource());

        var log =
            BasicLog(
                target);

        var text =
            Encoding.UTF8.GetString(
                log);

        var tampered =
            text.Replace(
                "\"profile\":\"basic\"",
                "\"profile\":\"tampered\"",
                StringComparison.Ordinal);

        var result =
            StaticLogVerifier.Verify(
                Encoding.UTF8.GetBytes(
                    tampered),
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.False(
            result.IsValid);
        Assert.Equal(
            VerificationStatus.Fail,
            result.IntegrityStatus);
        Assert.Equal(
            VerificationStatus.NotEvaluated,
            result.GenericStatus);
        Assert.Equal(
            VerificationStatus.NotEvaluated,
            result.PatternStatus);
    }

    [Fact]
    public void M19H_GenericConformanceDetectsDispatchWithoutSafety()
    {
        var target =
            CompileTarget(
                "GenericDispatch");

        var bindingId =
            Assert.Single(
                target.Artifact.ActionBindings)
                .Id.Value;

        var log =
            BuildLog(
                target,
                Spec(
                    ExecutionLogRecordType.ActionIntentProduced,
                    10,
                    ("intentId", "intent-1"),
                    ("bindingId", bindingId)),
                Spec(
                    ExecutionLogRecordType.ArbitrationDecision,
                    10,
                    ("intentId", "intent-1"),
                    ("status", "Selected")),
                Spec(
                    ExecutionLogRecordType.ActionDispatched,
                    10,
                    ("executionId", "exec-1"),
                    ("intentId", "intent-1"),
                    ("correlationSequence", "7")));

        var pattern =
            CompilePattern(
                target,
                NoFaultSource());

        var result =
            StaticLogVerifier.Verify(
                log,
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.False(
            result.IsValid);

        Assert.Contains(
            result.Findings,
            static finding =>
                finding.Code ==
                LogVerificationCodes.DispatchWithoutSafety);
    }

    [Fact]
    public void M19I_ForbidRuleEvaluatesFrozenFacts()
    {
        var target =
            CompileTarget(
                "ForbidRule");

        var source =
            Source(
                "forbid",
                Rule(
                    "no-vendor-disconnect",
                    "Forbid",
                    match:
                        Match(
                            ExecutionLogRecordType.VendorDisconnected)));

        var pattern =
            CompilePattern(
                target,
                source);

        var pass =
            StaticLogVerifier.Verify(
                BasicLog(
                    target),
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.True(
            pass.IsValid);

        var fail =
            StaticLogVerifier.Verify(
                BuildLog(
                    target,
                    Spec(
                        ExecutionLogRecordType.VendorDisconnected,
                        1,
                        ("adapterId", "virtual"))),
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.False(
            fail.IsValid);

        Assert.Contains(
            fail.Findings,
            static finding =>
                finding.RuleId ==
                    "no-vendor-disconnect" &&
                finding.Code ==
                    LogVerificationCodes.PatternForbid);
    }

    [Fact]
    public void M19J_RequireCountDoesNotRequireGoldenTrace()
    {
        var target =
            CompileTarget(
                "CountRule");

        var source =
            Source(
                "count",
                Rule(
                    "checkpoints",
                    "RequireCount",
                    match:
                        Match(
                            ExecutionLogRecordType.CheckpointCommitted),
                    minimum: 1,
                    maximumCount: 3));

        var pattern =
            CompilePattern(
                target,
                source);

        var result =
            StaticLogVerifier.Verify(
                BuildLog(
                    target,
                    Spec(
                        ExecutionLogRecordType.CheckpointCommitted,
                        1,
                        ("digest", Hash('a'))),
                    Spec(
                        ExecutionLogRecordType.CheckpointCommitted,
                        2,
                        ("digest", Hash('b')))),
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.True(
            result.IsValid);
    }

    [Fact]
    public void M19K_BeforeUsesExplicitCorrelation()
    {
        var target =
            CompileTarget(
                "BeforeRule");

        var source =
            Source(
                "before",
                Rule(
                    "connect-before-snapshot",
                    "Before",
                    prerequisite:
                        Match(
                            ExecutionLogRecordType.VendorConnected),
                    target:
                        Match(
                            ExecutionLogRecordType.HardwareSnapshotAccepted),
                    correlateBy:
                        ["connectionGeneration"]));

        var pattern =
            CompilePattern(
                target,
                source);

        var pass =
            StaticLogVerifier.Verify(
                BuildLog(
                    target,
                    Spec(
                        ExecutionLogRecordType.VendorConnected,
                        1,
                        ("connectionGeneration", "1")),
                    Spec(
                        ExecutionLogRecordType.HardwareSnapshotAccepted,
                        1,
                        ("connectionGeneration", "1"))),
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.True(
            pass.IsValid);

        var fail =
            StaticLogVerifier.Verify(
                BuildLog(
                    target,
                    Spec(
                        ExecutionLogRecordType.VendorConnected,
                        1,
                        ("connectionGeneration", "2")),
                    Spec(
                        ExecutionLogRecordType.HardwareSnapshotAccepted,
                        1,
                        ("connectionGeneration", "1"))),
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.False(
            fail.IsValid);
    }

    [Fact]
    public void M19L_EventuallyAfterUsesLogicalTimeWindow()
    {
        var target =
            CompileTarget(
                "EventuallyRule");

        var source =
            Source(
                "eventually",
                Rule(
                    "frame-to-input",
                    "EventuallyAfter",
                    trigger:
                        Match(
                            ExecutionLogRecordType.HardwareFrameAccepted),
                    target:
                        Match(
                            ExecutionLogRecordType.SemanticInputAccepted),
                    correlateBy:
                        ["correlationSequence"],
                    maxLogicalNanoseconds:
                        20));

        var pattern =
            CompilePattern(
                target,
                source);

        var pass =
            StaticLogVerifier.Verify(
                BuildLog(
                    target,
                    Spec(
                        ExecutionLogRecordType.HardwareFrameAccepted,
                        10,
                        ("correlationSequence", "9")),
                    Spec(
                        ExecutionLogRecordType.SemanticInputAccepted,
                        25,
                        ("correlationSequence", "9"))),
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.True(
            pass.IsValid);

        var fail =
            StaticLogVerifier.Verify(
                BuildLog(
                    target,
                    Spec(
                        ExecutionLogRecordType.HardwareFrameAccepted,
                        10,
                        ("correlationSequence", "9")),
                    Spec(
                        ExecutionLogRecordType.SemanticInputAccepted,
                        40,
                        ("correlationSequence", "9"))),
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.False(
            fail.IsValid);
    }

    [Fact]
    public void M19M_MaxOpenConstrainsConcurrency()
    {
        var target =
            CompileTarget(
                "MaxOpenRule");

        var source =
            Source(
                "max-open",
                Rule(
                    "single-vendor-connection",
                    "MaxOpen",
                    begin:
                        Match(
                            ExecutionLogRecordType.VendorConnected),
                    end:
                        Match(
                            ExecutionLogRecordType.VendorDisconnected),
                    correlateBy:
                        ["adapterId"],
                    maximumOpen: 1));

        var pattern =
            CompilePattern(
                target,
                source);

        var fail =
            StaticLogVerifier.Verify(
                BuildLog(
                    target,
                    Spec(
                        ExecutionLogRecordType.VendorConnected,
                        1,
                        ("adapterId", "virtual")),
                    Spec(
                        ExecutionLogRecordType.VendorConnected,
                        2,
                        ("adapterId", "virtual")),
                    Spec(
                        ExecutionLogRecordType.VendorDisconnected,
                        3,
                        ("adapterId", "virtual"))),
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.False(
            fail.IsValid);

        Assert.Contains(
            fail.Findings,
            static finding =>
                finding.Code ==
                LogVerificationCodes.PatternMaxOpen);
    }

    [Fact]
    public void M19N_FrozenLogCanBeReevaluatedWithoutRerun()
    {
        var target =
            CompileTarget(
                "Reevaluate");

        var log =
            BuildLog(
                target,
                Spec(
                    ExecutionLogRecordType.CheckpointCommitted,
                    1,
                    ("digest", Hash('c'))));

        var permissive =
            CompilePattern(
                target,
                NoFaultSource());

        var strict =
            CompilePattern(
                target,
                Source(
                    "strict",
                    Rule(
                        "need-two-checkpoints",
                        "RequireCount",
                        match:
                            Match(
                                ExecutionLogRecordType.CheckpointCommitted),
                        minimum: 2)));

        var first =
            StaticLogVerifier.Verify(
                log,
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        permissive));

        var second =
            StaticLogVerifier.Verify(
                log,
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        strict));

        Assert.True(
            first.IsValid);
        Assert.False(
            second.IsValid);
    }

    [Fact]
    public void M19O_PropertyContractAcceptsDifferentValidTraces()
    {
        var target =
            CompileTarget(
                "PropertyNotTrace");

        var pattern =
            CompilePattern(
                target,
                NoFaultSource());

        var firstLog =
            BuildLog(
                target,
                Spec(
                    ExecutionLogRecordType.CheckpointCommitted,
                    1,
                    ("digest", Hash('d'))));

        var secondLog =
            BuildLog(
                target,
                Spec(
                    ExecutionLogRecordType.CheckpointCommitted,
                    1,
                    ("digest", Hash('d'))),
                Spec(
                    ExecutionLogRecordType.CheckpointCommitted,
                    2,
                    ("digest", Hash('e'))));

        Assert.NotEqual(
            firstLog,
            secondLog);

        Assert.True(
            StaticLogVerifier.Verify(
                firstLog,
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern))
            .IsValid);

        Assert.True(
            StaticLogVerifier.Verify(
                secondLog,
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern))
            .IsValid);
    }

    [Fact]
    public void M19P_StaticVerifierDoesNotReferenceExecutionAssemblies()
    {
        var references =
            typeof(StaticLogVerifier)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name ??
                        string.Empty)
                .ToArray();

        foreach (var forbidden in new[]
                 {
                     "Ganglion.LocalHost",
                     "Ganglion.Production",
                     "Ganglion.Hosting",
                     "Ganglion.Runtime",
                     "Ganglion.Control",
                     "Ganglion.Safety",
                     "Ganglion.Hardware",
                     "Ganglion.Vendors.Abstractions",
                     "Ganglion.Vendors.Virtual",
                     "Ganglion.Simulation",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                references);
        }
    }

    [Fact]
    public void M19Q_FindingsAndReportAreDeterministic()
    {
        var target =
            CompileTarget(
                "ReportDeterminism");

        var pattern =
            CompilePattern(
                target,
                Source(
                    "deterministic",
                    Rule(
                        "forbid-stop",
                        "Forbid",
                        match:
                            Match(
                                ExecutionLogRecordType.SessionStopped))));

        var log =
            BasicLog(
                target);

        var bytes =
            AnalysisPatternArtifactSerializer
                .SerializeUtf8(
                    pattern);

        var first =
            StaticLogVerifier.Verify(
                log,
                bytes);

        var second =
            StaticLogVerifier.Verify(
                log,
                bytes);

        Assert.Equal(
            first.Findings,
            second.Findings);

        Assert.Equal(
            LogVerificationReportSerializer
                .Serialize(
                    first),
            LogVerificationReportSerializer
                .Serialize(
                    second));
    }

    [Fact]
    public void M19R_InvalidRuleContractsAreRejected()
    {
        var target =
            CompileTarget(
                "InvalidRule");

        foreach (var source in new[]
                 {
                     """{"sourceVersion":1,"profileId":"x","rules":[{"id":"x","kind":"Unknown"}]}""",
                     """{"sourceVersion":1,"profileId":"x","rules":[{"id":"x","kind":"RequireCount","match":{"recordType":"SessionStarted","attributes":{}},"minimum":2,"maximumCount":1}]}""",
                     """{"sourceVersion":1,"profileId":"x","rules":[{"id":"x","kind":"EventuallyAfter","trigger":{"recordType":"SessionStarted","attributes":{}},"target":{"recordType":"SessionStopped","attributes":{}},"maxLogicalNanoseconds":-1}]}""",
                     """{"sourceVersion":1,"profileId":"x","rules":[{"id":"x","kind":"Before","prerequisite":{"recordType":"SessionStarted","attributes":{}},"target":{"recordType":"SessionStopped","attributes":{}},"correlateBy":["a","a"]}]}""",
                 })
        {
            var result =
                AnalysisPatternCompiler.Compile(
                    Encoding.UTF8.GetBytes(
                        source),
                    target.Bytes);

            Assert.False(
                result.Success);
        }
    }

    [Fact]
    public void M19S_EndToEndPilotKeepsPatternOutsideNcs()
    {
        var target =
            CompileTarget(
                "Pilot");

        var source =
            Source(
                "pilot",
                Rule(
                    "no-faults",
                    "Forbid",
                    match:
                        Match(
                            ExecutionLogRecordType.FaultRaised)),
                Rule(
                    "one-dispatch",
                    "RequireCount",
                    match:
                        Match(
                            ExecutionLogRecordType.ActionDispatched),
                    minimum: 1,
                    maximumCount: 1));

        var pattern =
            CompilePattern(
                target,
                source);

        var vendor =
            NewVendor(
                "Pilot",
                initialValue: true);

        var store =
            new MemoryCheckpointStore();

        var sink =
            new MemoryLogSink();

        using var writer =
            new AppendOnlyExecutionLogWriter(
                sink);

        using var session =
            new GanglionLocalSession(
                new LocalSessionDefinition(
                    target.Bytes,
                    target.ManifestBytes,
                    FeedbackBinding(
                        "Pilot"),
                    AllowedContext()),
                SafetyKernel(),
                vendor,
                store,
                writer);

        Assert.Equal(
            ProductionHostState.Ready,
            session.Start().State);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            session.ConnectVendor(
                1,
                NcsTime.Zero).Status);

        session.RunUntilQuiescent();
        session.Stop();

        Assert.Single(
            vendor.Executions);

        var result =
            StaticLogVerifier.Verify(
                sink.Bytes,
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.True(
            result.IsValid,
            LogVerificationReportSerializer.Serialize(
                result));
    }

    [Fact]
    public void M19T_VersionAndRegressionContractIsExplicit()
    {
        Assert.Equal(
            1,
            AnalysisPatternVersions.SourceVersion);
        Assert.Equal(
            1,
            AnalysisPatternVersions.ArtifactSchemaVersion);
        Assert.Equal(
            "1",
            LogVerifierContract.Version);
        Assert.Equal(
            1,
            ExecutionLogSchema.Version);
        Assert.Equal(
            "1",
            LocalHostContract.Version);
        Assert.Equal(
            "1",
            VendorAdapterContract.Version);
        Assert.Equal(
            "1.0.0",
            GanglionReleaseInfo.ReleaseVersion);
    }

    [Fact]
    public void M27Pipeline_ValidVerificationReportRemainsContractIdentical()
    {
        var target =
            CompileTarget(
                "M27PipelineValid");

        var pattern =
            CompilePattern(
                target,
                NoFaultSource());

        var log =
            BasicLog(
                target);

        var result =
            StaticLogVerifier.Verify(
                log,
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.True(
            result.IsValid);
        Assert.Equal(
            VerificationStatus.Pass,
            result.IntegrityStatus);
        Assert.Equal(
            VerificationStatus.Pass,
            result.GenericStatus);
        Assert.Equal(
            VerificationStatus.Pass,
            result.PatternStatus);
        Assert.Empty(
            result.Findings);

        var lines =
            Encoding.UTF8.GetString(
                    log)
                .Split(
                    '\n',
                    StringSplitOptions.RemoveEmptyEntries);

        var last =
            ExecutionLogCanonical.Deserialize(
                lines[^1]);

        Assert.Equal(
            last.RecordHash,
            result.LogRootHash);
        Assert.Equal(
            pattern.PatternArtifactVersion,
            result.PatternArtifactVersion);
        Assert.Equal(
            target.Digest,
            result.TargetArtifactFileDigest);

        using var json =
            JsonDocument.Parse(
                LogVerificationReportSerializer
                    .Serialize(
                        result));

        Assert.Equal(
            new[]
            {
                "isValid",
                "logRootHash",
                "patternArtifactVersion",
                "targetArtifactFileDigest",
                "integrityStatus",
                "genericStatus",
                "patternStatus",
                "findings",
            },
            json.RootElement
                .EnumerateObject()
                .Select(
                    static property =>
                        property.Name)
                .ToArray());
    }

    [Fact]
    public void M27Pipeline_IntegrityFailurePreservesExistingFindingSemantics()
    {
        var target =
            CompileTarget(
                "M27PipelineIntegrity");

        var pattern =
            CompilePattern(
                target,
                NoFaultSource());

        var log =
            BasicLog(
                target);

        var nonCanonical =
            log[..^1];

        var result =
            StaticLogVerifier.Verify(
                nonCanonical,
                AnalysisPatternArtifactSerializer
                    .SerializeUtf8(
                        pattern));

        Assert.False(
            result.IsValid);
        Assert.Equal(
            VerificationStatus.Fail,
            result.IntegrityStatus);
        Assert.Equal(
            VerificationStatus.NotEvaluated,
            result.GenericStatus);
        Assert.Equal(
            VerificationStatus.NotEvaluated,
            result.PatternStatus);
        Assert.Null(
            result.LogRootHash);

        var finding =
            Assert.Single(
                result.Findings);

        Assert.Equal(
            VerificationCategory.Integrity,
            finding.Category);
        Assert.Equal(
            "canonical-lines",
            finding.RuleId);
        Assert.Equal(
            LogVerificationCodes.NonCanonicalLog,
            finding.Code);
        Assert.Null(
            finding.RecordSequence);
        Assert.Null(
            finding.RelatedRecordSequence);
        Assert.Equal(
            "InvalidLineTermination",
            finding.MessageKey);
    }

    [Fact]
    public void M27Pipeline_SharedParserRemainsInternalAndContractNeutral()
    {
        var pipeline =
            typeof(StaticLogVerifier)
                .Assembly
                .GetType(
                    "Ganglion.LogVerifier.CanonicalExecutionLogPipeline",
                    throwOnError: true)!;

        Assert.False(
            pipeline.IsPublic);
        Assert.False(
            pipeline.IsNestedPublic);

        Assert.Equal(
            "1",
            LogVerifierContract.Version);
        Assert.Equal(
            1,
            ExecutionLogSchema.Version);
    }

    private static TargetArtifact CompileTarget(
        string module)
    {
        var result =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "m19.ganglion",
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

    private static AnalysisPatternArtifact CompilePattern(
        TargetArtifact target,
        byte[] source)
    {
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

        return Assert.IsType<AnalysisPatternArtifact>(
            result.Artifact);
    }

    private static byte[] NoFaultSource() =>
        Source(
            "basic",
            Rule(
                "no-faults",
                "Forbid",
                match:
                    Match(
                        ExecutionLogRecordType.FaultRaised)));

    private static byte[] Source(
        string profileId,
        params object[] rules) =>
        Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(
                new
                {
                    sourceVersion = 1,
                    profileId,
                    rules,
                }));

    private static object Rule(
        string id,
        string kind,
        object? match = null,
        object? prerequisite = null,
        object? target = null,
        object? trigger = null,
        object? begin = null,
        object? end = null,
        string[]? correlateBy = null,
        int? minimum = null,
        int? maximumCount = null,
        long? maxLogicalNanoseconds = null,
        int? maximumOpen = null) =>
        new
        {
            id,
            kind,
            match,
            prerequisite,
            target,
            trigger,
            begin,
            end,
            correlateBy,
            minimum,
            maximumCount,
            maxLogicalNanoseconds,
            maximumOpen,
        };

    private static object Match(
        ExecutionLogRecordType recordType,
        params (string Key, string Value)[] attributes) =>
        new
        {
            recordType =
                recordType.ToString(),
            attributes =
                attributes.ToDictionary(
                    static item =>
                        item.Key,
                    static item =>
                        item.Value,
                    StringComparer.Ordinal),
        };

    private static byte[] BasicLog(
        TargetArtifact target) =>
        BuildLog(
            target);

    private static byte[] BuildLog(
        TargetArtifact target,
        params LogSpec[] middle)
    {
        var records =
            new List<LogSpec>
            {
                Spec(
                    ExecutionLogRecordType.SessionStarted,
                    null,
                    ("profile", "basic")),
                Spec(
                    ExecutionLogRecordType.ArtifactActivated,
                    0,
                    ("artifactFileDigest",
                        target.Digest),
                    ("artifactVersion",
                        target.Artifact.ArtifactVersion.Value),
                    ("networkVersion",
                        target.Artifact.Network.Version.Value)),
            };

        records.AddRange(
            middle);

        records.Add(
            Spec(
                ExecutionLogRecordType.SessionStopped,
                middle.Length == 0
                    ? 0
                    : middle
                        .Where(
                            static item =>
                                item.LogicalTimestamp.HasValue)
                        .Select(
                            static item =>
                                item.LogicalTimestamp!.Value)
                        .DefaultIfEmpty(0)
                        .Max()));

        var builder =
            new StringBuilder();

        var previous =
            ExecutionLogSchema.ZeroHash;

        ulong sequence =
            1;

        foreach (var spec in records)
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

    private static LogSpec Spec(
        ExecutionLogRecordType type,
        long? logicalTimestamp,
        params (string Key, string Value)[] attributes) =>
        new(
            type,
            logicalTimestamp,
            attributes
                .Select(
                    static item =>
                        new KeyValuePair<string, string>(
                            item.Key,
                            item.Value))
                .ToArray());

    private static string Hash(
        char value) =>
        "sha256:" +
        new string(
            value,
            64);

    private static VirtualVendorAdapter NewVendor(
        string module,
        bool initialValue) =>
        new(
            [
                new VirtualBooleanSignalDefinition(
                    new HardwareBooleanChannelBinding(
                        new HardwareSignalId(
                            "sensor"),
                        new BooleanSensoryBinding(
                            new SemanticInputBindingId(
                                $"{module}::sensor"),
                            SensoryBindingMode.LevelWithReconciliation,
                            new NeuronId(
                                $"{module}::SensorTrue"),
                            new NeuronId(
                                $"{module}::SensorFalse"),
                            new NeuronId(
                                $"{module}::SensorUnknown"))),
                    initialValue,
                    ObservationQuality.Good,
                    9),
            ]);

    private static OutcomeFeedbackBinding FeedbackBinding(
        string module) =>
        new(
            new SemanticInputBindingId(
                $"{module}::OutcomeFeedback"),
            AcceptedSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"),
            StartedSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"),
            CompletedSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"),
            FailedSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"),
            CancelledSourceNeuronId:
                new NeuronId(
                    $"{module}::Outcome"));

    private static ReferenceSafetyKernel SafetyKernel() =>
        new(
            new SafetyPolicy(
                new SafetyPolicyVersion(
                    "m19-policy"),
                ["Permit"]));

    private static SafetyContextSnapshot AllowedContext() =>
        new(
            "m19-context",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(
                10000),
            [
                new SafetyFact(
                    "Permit",
                    true),
            ]);

    private static string ProgramText(
        string module) =>
        $$"""
        ganglion 1;
        module {{module}} {
            input bool Sensor mode level {
                true -> SensorTrue;
                false -> SensorFalse;
                unknown -> SensorUnknown;
            };
            input pulse Outcome;
            neuron Output accumulator threshold 1.0;
            connect sensor_output:
                SensorTrue -> Output
                weight 1.0
                delay 0ms;
            action Act
                from Output
                intent "Run"
                resource "Tool"
                payload "Payload";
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
        IReadOnlyList<KeyValuePair<string, string>> Attributes);

    private sealed class MemoryCheckpointStore
        : IRecoveryCheckpointStore
    {
        public byte[]? Bytes { get; private set; }

        public byte[]? TryRead() =>
            Bytes?.ToArray();

        public void WriteAtomic(
            ReadOnlySpan<byte> bytes)
        {
            Bytes =
                bytes.ToArray();
        }
    }

    private sealed class MemoryLogSink
        : IExecutionLogSink
    {
        private readonly List<byte>
            bytes = [];

        public byte[] Bytes =>
            bytes.ToArray();

        public void Append(
            ReadOnlySpan<byte> value)
        {
            foreach (var item in value)
            {
                bytes.Add(
                    item);
            }
        }

        public void Dispose()
        {
        }
    }
}
