using System.Security.Cryptography;
using System.Text;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Compiler;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Deployment;
using Ganglion.Hardware;
using Ganglion.LocalHost;
using Ganglion.LogSchema;
using Ganglion.Production;
using Ganglion.Release;
using Ganglion.Runtime;
using Ganglion.Safety;
using Ganglion.Vendors.Abstractions;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class ImmutableExecutionLogTests
{
    [Fact]
    public void M18A_CanonicalRecordRoundTripIsByteIdentical()
    {
        var record =
            ExecutionLogCanonical.Create(
                1,
                ExecutionLogRecordType.SessionStarted,
                10,
                [
                    new KeyValuePair<string, string>(
                        "z",
                        "2"),
                    new KeyValuePair<string, string>(
                        "a",
                        "1"),
                ],
                ExecutionLogSchema.ZeroHash);

        var json =
            ExecutionLogCanonical.Serialize(
                record);

        Assert.True(
            json.IndexOf(
                "\"a\":\"1\"",
                StringComparison.Ordinal) <
            json.IndexOf(
                "\"z\":\"2\"",
                StringComparison.Ordinal));

        Assert.DoesNotContain(
            "\n",
            json,
            StringComparison.Ordinal);
        Assert.DoesNotContain(
            "\r",
            json,
            StringComparison.Ordinal);

        var parsed =
            ExecutionLogCanonical.Deserialize(
                json);

        Assert.Equal(
            json,
            ExecutionLogCanonical.Serialize(
                parsed));
    }

    [Fact]
    public void M18B_HashChainIsDeterministic()
    {
        var left =
            BuildSimpleLog();
        var right =
            BuildSimpleLog();

        Assert.Equal(
            left.Bytes,
            right.Bytes);
        Assert.Equal(
            left.RootHash,
            right.RootHash);

        var records =
            ParseRecords(
                left.Bytes);

        Assert.True(
            ExecutionLogCanonical.ValidateChain(
                records).IsValid);
    }

    [Fact]
    public void M18C_HistoricalMutationBreaksStoredChain()
    {
        var log =
            BuildSimpleLog();

        var lines =
            Encoding.UTF8.GetString(
                    log.Bytes)
                .Split(
                    '\n',
                    StringSplitOptions.RemoveEmptyEntries);

        lines[0] =
            lines[0].Replace(
                "\"value\":\"one\"",
                "\"value\":\"tampered\"",
                StringComparison.Ordinal);

        var records =
            lines.Select(
                    ExecutionLogCanonical.Deserialize)
                .ToArray();

        var result =
            ExecutionLogCanonical.ValidateChain(
                records);

        Assert.False(
            result.IsValid);
        Assert.Equal(
            1UL,
            result.FailedSequence);
    }

    [Fact]
    public void M18D_FileWriterRefusesToOverwriteExistingLog()
    {
        var path =
            System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "ganglion-m18-append-only.log");

        if (File.Exists(path))
        {
            File.Delete(path);
        }

        try
        {
            using (var first =
                   new FileExecutionLogSink(
                       path))
            {
                first.Append(
                    "first\n"u8);
            }

            Assert.Throws<IOException>(
                () => new FileExecutionLogSink(
                    path));
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }

    [Fact]
    public void M18E_FailedAppendDoesNotAdvanceWriterState()
    {
        var sink =
            new FailingLogSink();

        using var writer =
            new AppendOnlyExecutionLogWriter(
                sink);

        sink.FailNext = true;

        Assert.Throws<IOException>(
            () => writer.Append(
                ExecutionLogRecordType.SessionStarted));

        Assert.Equal(
            1UL,
            writer.NextSequence);
        Assert.Equal(
            ExecutionLogSchema.ZeroHash,
            writer.RootHash);

        var record =
            writer.Append(
                ExecutionLogRecordType.SessionStarted);

        Assert.Equal(
            1UL,
            record.Sequence);
        Assert.Equal(
            2UL,
            writer.NextSequence);
        Assert.Equal(
            record.RecordHash,
            writer.RootHash);
    }

    [Fact]
    public void M18F_LocalStartRecordsActivationAndCheckpointFacts()
    {
        var fixture =
            Fixture(
                "LocalStart",
                initialValue: false);

        fixture.Session.Start();

        var records =
            fixture.Records();

        Assert.Equal(
            ExecutionLogRecordType.SessionStarted,
            records[0].RecordType);
        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                ExecutionLogRecordType.ArtifactActivated);
        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                ExecutionLogRecordType.CheckpointCommitted);
        Assert.Equal(
            0,
            fixture.Vendor.ExternalCreateCount);
    }

    [Fact]
    public void M18G_VendorSnapshotFactsRemainPassive()
    {
        var fixture =
            Fixture(
                "SnapshotFacts",
                initialValue: true);

        fixture.Session.Start();

        var result =
            fixture.Session.ConnectVendor(
                1,
                NcsTime.Zero);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            result.Status);

        var records =
            fixture.Records();

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                ExecutionLogRecordType.VendorConnected);

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                ExecutionLogRecordType.HardwareSnapshotAccepted);

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                ExecutionLogRecordType.SemanticInputAccepted &&
                record.Attributes["kind"] ==
                SemanticInputKind.Reconciliation.ToString());

        Assert.Equal(
            0,
            fixture.Vendor.ExternalCreateCount);
    }

    [Fact]
    public void M18H_IncrementalFrameAndSemanticInputAreLoggedExactlyOnce()
    {
        var fixture =
            Fixture(
                "FrameFacts",
                initialValue: false);

        fixture.Session.Start();
        fixture.Session.ConnectVendor(
            1,
            NcsTime.Zero);

        fixture.Vendor.SetBoolean(
            new HardwareSignalId(
                "sensor"),
            true,
            ObservationQuality.Good,
            NcsTime.FromMilliseconds(1),
            7);

        var results =
            fixture.Session.DrainVendorFrames();

        Assert.Single(
            results);

        var records =
            fixture.Records();

        Assert.Single(
            records.Where(
                static record =>
                    record.RecordType ==
                    ExecutionLogRecordType.HardwareFrameAccepted));

        Assert.Single(
            records.Where(
                static record =>
                    record.RecordType ==
                        ExecutionLogRecordType.SemanticInputAccepted &&
                    record.Attributes["kind"] ==
                        SemanticInputKind.Observation.ToString()));
    }

    [Fact]
    public void M18I_AllowedRunLogsCompleteControlEvidence()
    {
        var fixture =
            Fixture(
                "ControlEvidence",
                initialValue: true);

        fixture.Session.Start();
        fixture.Session.ConnectVendor(
            1,
            NcsTime.Zero);

        var result =
            fixture.Session.RunUntilQuiescent();

        Assert.Equal(
            ControlSessionState.Active,
            result.State);

        var receipt =
            Assert.Single(
                fixture.Vendor.Executions);

        var records =
            fixture.Records();

        foreach (var type in new[]
                 {
                     ExecutionLogRecordType.RuntimeTimestampAdvanced,
                     ExecutionLogRecordType.SpikeEmitted,
                     ExecutionLogRecordType.ActionIntentProduced,
                     ExecutionLogRecordType.ArbitrationDecision,
                     ExecutionLogRecordType.SafetyDecision,
                     ExecutionLogRecordType.ActionDispatched,
                 })
        {
            Assert.Contains(
                records,
                record =>
                    record.RecordType ==
                    type);
        }

        var dispatched =
            Assert.Single(
                records.Where(
                    static record =>
                        record.RecordType ==
                        ExecutionLogRecordType.ActionDispatched));

        Assert.Equal(
            receipt.ExecutionId.Value,
            dispatched.Attributes["executionId"]);
        Assert.Equal(
            receipt.IntentId.Value,
            dispatched.Attributes["intentId"]);
    }

    [Fact]
    public void M18J_DeniedActionIsNeverLoggedAsDispatched()
    {
        var fixture =
            Fixture(
                "DeniedEvidence",
                initialValue: true,
                allowed: false);

        fixture.Session.Start();
        fixture.Session.ConnectVendor(
            1,
            NcsTime.Zero);

        fixture.Session.RunUntilQuiescent();

        var records =
            fixture.Records();

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                ExecutionLogRecordType.ActionIntentProduced);

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                    ExecutionLogRecordType.SafetyDecision &&
                record.Attributes["allowed"] ==
                    "false");

        Assert.DoesNotContain(
            records,
            static record =>
                record.RecordType ==
                ExecutionLogRecordType.ActionDispatched);

        Assert.Equal(
            0,
            fixture.Vendor.ExternalCreateCount);
    }

    [Fact]
    public void M18K_OutcomeAndFeedbackFactsAreIdempotent()
    {
        var fixture =
            PendingActionFixture(
                "OutcomeFacts");

        var receipt =
            Assert.Single(
                fixture.Vendor.Executions);

        var outcome =
            Outcome(
                receipt,
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(2));

        fixture.Vendor.RecordOutcome(
            outcome);

        var accepted =
            fixture.Session.SubmitOutcome(
                outcome);

        Assert.Equal(
            ActionOutcomeIngressStatus.Accepted,
            accepted.Status);

        var duplicate =
            fixture.Session.SubmitOutcome(
                outcome);

        Assert.Equal(
            ActionOutcomeIngressStatus.DuplicateIgnored,
            duplicate.Status);

        var records =
            fixture.Records();

        Assert.Single(
            records.Where(
                static record =>
                    record.RecordType ==
                    ExecutionLogRecordType.ActionOutcomeAccepted));

        Assert.Single(
            records.Where(
                static record =>
                    record.RecordType ==
                    ExecutionLogRecordType.FeedbackInputAccepted));
    }

    [Fact]
    public void M18L_ReconciliationFactsExistOnlyForExplicitCall()
    {
        var original =
            PendingActionFixture(
                "ReconcileFacts");

        var recoverySink =
            new MemoryLogSink();

        using var recoveryWriter =
            new AppendOnlyExecutionLogWriter(
                recoverySink);

        using var recovered =
            NewSession(
                original.Deployment,
                original.Vendor,
                original.Store,
                recoveryWriter,
                "ReconcileFacts",
                allowed: true);

        Assert.Equal(
            ProductionHostState.Recovering,
            recovered.Start().State);

        Assert.DoesNotContain(
            ParseRecords(
                recoverySink.Bytes),
            static record =>
                record.RecordType ==
                ExecutionLogRecordType.ReconciliationCompleted);

        var result =
            recovered.Reconcile();

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Pending,
            result.Status);

        var record =
            Assert.Single(
                ParseRecords(
                    recoverySink.Bytes)
                .Where(
                    static item =>
                        item.RecordType ==
                        ExecutionLogRecordType.ReconciliationCompleted));

        Assert.Equal(
            ActionLifecycleReconciliationStatus.Pending.ToString(),
            record.Attributes["status"]);
    }

    [Fact]
    public void M18M_CheckpointFactMatchesExactPersistedBytes()
    {
        var fixture =
            Fixture(
                "CheckpointDigest",
                initialValue: false);

        fixture.Session.Start();

        var checkpoint =
            fixture.Store.Bytes ??
            throw new InvalidOperationException();

        var expected =
            "sha256:" +
            Convert.ToHexString(
                SHA256.HashData(
                    checkpoint))
            .ToLowerInvariant();

        var lastCheckpoint =
            fixture.Records()
                .Last(
                    static record =>
                        record.RecordType ==
                        ExecutionLogRecordType.CheckpointCommitted);

        Assert.Equal(
            expected,
            lastCheckpoint.Attributes["digest"]);
    }

    [Fact]
    public void M18N_HardwareFaultProducesStableFaultAndNoDispatch()
    {
        var fixture =
            Fixture(
                "FaultEvidence",
                initialValue: false);

        fixture.Session.Start();
        fixture.Session.ConnectVendor(
            1,
            NcsTime.Zero);

        fixture.Vendor.QueueRawIncrementalForFaultInjection(
            new HardwareBooleanIncrementalFrame(
                1,
                12,
                NcsTime.FromMilliseconds(1),
                new HardwareSignalId(
                    "sensor"),
                true,
                ObservationQuality.Good,
                5));

        fixture.Session.DrainVendorFrames();

        Assert.Equal(
            ProductionHostState.Faulted,
            fixture.Session.Health.State);

        var records =
            fixture.Records();

        var fault =
            Assert.Single(
                records.Where(
                    static record =>
                        record.RecordType ==
                        ExecutionLogRecordType.FaultRaised));

        Assert.Equal(
            ProductionHostFaultKind.HardwareFault.ToString(),
            fault.Attributes["hostFaultKind"]);
        Assert.Equal(
            HardwareGatewayFaultKind.SequenceGap.ToString(),
            fault.Attributes["hardwareFaultKind"]);

        Assert.DoesNotContain(
            records,
            static record =>
                record.RecordType ==
                ExecutionLogRecordType.ActionDispatched);
    }

    [Fact]
    public void M18O_NormalStopIsSingleTerminalRecord()
    {
        var fixture =
            Fixture(
                "StopEvidence",
                initialValue: false);

        fixture.Session.Start();
        fixture.Session.ConnectVendor(
            1,
            NcsTime.Zero);

        fixture.Session.Stop();

        var bytesAfterFirst =
            fixture.Sink.Bytes.ToArray();

        fixture.Session.Stop();

        Assert.Equal(
            bytesAfterFirst,
            fixture.Sink.Bytes);

        var records =
            fixture.Records();

        Assert.Equal(
            ExecutionLogRecordType.SessionStopped,
            records[^1].RecordType);

        Assert.Single(
            records.Where(
                static record =>
                    record.RecordType ==
                    ExecutionLogRecordType.SessionStopped));
    }

    [Fact]
    public void M18P_IdenticalOperationsProduceByteIdenticalLogs()
    {
        var deployment =
            CompileDeployment(
                Program(
                    "StableLog"));

        var left =
            Fixture(
                "StableLog",
                initialValue: true,
                deployment: deployment);

        var right =
            Fixture(
                "StableLog",
                initialValue: true,
                deployment: deployment);

        RunCleanSequence(
            left);
        RunCleanSequence(
            right);

        Assert.Equal(
            left.Sink.Bytes,
            right.Sink.Bytes);

        Assert.Equal(
            left.Session.LogRootHash,
            right.Session.LogRootHash);
    }

    [Fact]
    public void M18Q_LoggingHasNoSemanticObserverEffect()
    {
        var deployment =
            CompileDeployment(
                Program(
                    "ObserverNeutral"));

        var logged =
            Fixture(
                "ObserverNeutral",
                initialValue: true,
                deployment: deployment);

        logged.Session.Start();
        logged.Session.ConnectVendor(
            1,
            NcsTime.Zero);
        logged.Session.RunUntilQuiescent();

        var directVendor =
            Vendor(
                "ObserverNeutral",
                true);

        var directStore =
            new MemoryCheckpointStore();

        var direct =
            NewProduction(
                deployment,
                directVendor,
                directStore,
                "ObserverNeutral",
                allowed: true);

        direct.Start();

        var snapshot =
            directVendor.Connect(
                new VendorConnectionRequest(
                    1,
                    NcsTime.Zero));

        direct.BeginHardwareConnection(
            1);
        direct.ApplyHardwareSnapshot(
            snapshot);
        direct.RunUntilQuiescent(
            AllowedContext());

        Assert.Equal(
            HealthSignature(
                logged.Session.Health),
            HealthSignature(
                direct.Health));

        Assert.Equal(
            logged.Vendor.Executions,
            directVendor.Executions);

        Assert.Equal(
            logged.Store.Bytes,
            directStore.Bytes);
    }

    [Fact]
    public void M18R_LogProducerHasNoVerifierOrPatternDependency()
    {
        var schemaReferences =
            typeof(ExecutionLogRecord)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name)
                .ToArray();

        Assert.DoesNotContain(
            schemaReferences,
            static name =>
                name is not null &&
                name.StartsWith(
                    "Ganglion.",
                    StringComparison.Ordinal));

        var hostReferences =
            typeof(GanglionLocalSession)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name ??
                        string.Empty)
                .ToArray();

        foreach (var forbidden in new[]
                 {
                     "Ganglion.Compiler",
                     "Ganglion.Authoring",
                     "Ganglion.Simulation",
                     "Ganglion.Release",
                     "Ganglion.LogVerifier",
                     "Ganglion.PatternCompiler",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                hostReferences);
        }
    }

    [Fact]
    public void M18S_LocalExecutableBoundaryRemainsLocalOnly()
    {
        var references =
            typeof(Ganglion.LocalHost.Program)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name ??
                        string.Empty)
                .ToArray();

        Assert.DoesNotContain(
            references,
            static name =>
                name.StartsWith(
                    "Microsoft.AspNetCore",
                    StringComparison.Ordinal) ||
                name.Contains(
                    "Service",
                    StringComparison.OrdinalIgnoreCase));

        Assert.Equal(
            "1",
            LocalHostContract.Version);
    }

    [Fact]
    public void M18T_PostV1VersionsDoNotAlterFrozenReleaseMatrix()
    {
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
        Assert.Equal(
            "0.4",
            GanglionReleaseInfo.Current.RuntimeSemanticVersion);
        Assert.Equal(
            "1",
            GanglionReleaseInfo.Current.HardwareIntegrationContractVersion);
        Assert.Equal(
            "1",
            GanglionReleaseInfo.Current.ProductionHostContractVersion);
    }

    private static SimpleLog BuildSimpleLog()
    {
        var sink =
            new MemoryLogSink();

        using var writer =
            new AppendOnlyExecutionLogWriter(
                sink);

        writer.Append(
            ExecutionLogRecordType.SessionStarted,
            attributes:
            [
                new KeyValuePair<string, string>(
                    "value",
                    "one"),
            ]);

        writer.Append(
            ExecutionLogRecordType.SessionStopped);

        return new SimpleLog(
            sink.Bytes.ToArray(),
            writer.RootHash);
    }

    private static LocalFixture PendingActionFixture(
        string module)
    {
        var fixture =
            Fixture(
                module,
                initialValue: true);

        fixture.Session.Start();
        fixture.Session.ConnectVendor(
            1,
            NcsTime.Zero);
        fixture.Session.RunUntilQuiescent();

        Assert.Single(
            fixture.Vendor.Executions);

        return fixture;
    }

    private static void RunCleanSequence(
        LocalFixture fixture)
    {
        fixture.Session.Start();
        fixture.Session.ConnectVendor(
            1,
            NcsTime.Zero);
        fixture.Session.RunUntilQuiescent();

        var receipt =
            Assert.Single(
                fixture.Vendor.Executions);

        var outcome =
            Outcome(
                receipt,
                ActionOutcomeStatus.Completed,
                NcsTime.FromMilliseconds(2));

        fixture.Vendor.RecordOutcome(
            outcome);
        fixture.Session.SubmitOutcome(
            outcome);
        fixture.Session.RunUntilQuiescent();
        fixture.Session.Stop();
    }

    private static LocalFixture Fixture(
        string module,
        bool initialValue,
        bool allowed = true,
        DeploymentBytes? deployment = null)
    {
        var actualDeployment =
            deployment ??
            CompileDeployment(
                Program(
                    module));

        var vendor =
            Vendor(
                module,
                initialValue);

        var store =
            new MemoryCheckpointStore();

        var sink =
            new MemoryLogSink();

        var writer =
            new AppendOnlyExecutionLogWriter(
                sink);

        var session =
            NewSession(
                actualDeployment,
                vendor,
                store,
                writer,
                module,
                allowed);

        return new LocalFixture(
            module,
            actualDeployment,
            vendor,
            store,
            sink,
            writer,
            session);
    }

    private static GanglionLocalSession NewSession(
        DeploymentBytes deployment,
        IVendorAdapter vendor,
        IRecoveryCheckpointStore store,
        AppendOnlyExecutionLogWriter writer,
        string module,
        bool allowed) =>
        new(
            new LocalSessionDefinition(
                deployment.ArtifactBytes,
                deployment.ManifestBytes,
                FeedbackBinding(
                    module),
                allowed
                    ? AllowedContext()
                    : DeniedContext()),
            SafetyKernel(),
            vendor,
            store,
            writer);

    private static GanglionProductionHost NewProduction(
        DeploymentBytes deployment,
        IVendorAdapter vendor,
        IRecoveryCheckpointStore store,
        string module,
        bool allowed) =>
        new(
            new ProductionHostDefinition(
                deployment.ArtifactBytes,
                deployment.ManifestBytes,
                vendor.HardwareBindings,
                FeedbackBinding(
                    module)),
            SafetyKernel(),
            vendor,
            store);

    private static VirtualVendorAdapter Vendor(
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
                    99),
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
                    "local-policy"),
                ["Permit"]));

    private static SafetyContextSnapshot AllowedContext() =>
        new(
            "allowed",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(10_000),
            [
                new SafetyFact(
                    "Permit",
                    true),
            ]);

    private static SafetyContextSnapshot DeniedContext() =>
        new(
            "denied",
            NcsTime.Zero,
            NcsTime.FromMilliseconds(10_000),
            [
                new SafetyFact(
                    "Permit",
                    false),
            ]);

    private static ActionOutcome Outcome(
        ActionDispatchReceipt receipt,
        ActionOutcomeStatus status,
        NcsTime timestamp) =>
        new(
            new ActionOutcomeId(
                $"{receipt.ExecutionId.Value}/{status.ToString().ToLowerInvariant()}"),
            receipt.ExecutionId,
            receipt.IntentId,
            status,
            timestamp,
            receipt.CorrelationSequence);

    private static DeploymentBytes CompileDeployment(
        string source)
    {
        var compile =
            GanglionCompiler.Compile(
                new GanglionCompilation(
                    [
                        new SourceText(
                            "m18.ganglion",
                            source),
                    ]));

        Assert.True(
            compile.Success,
            string.Join(
                Environment.NewLine,
                compile.Diagnostics.Select(
                    static diagnostic =>
                        $"{diagnostic.Code}: {diagnostic.Message}")));

        var artifact =
            Assert.IsType<CompiledGanglionArtifact>(
                compile.Artifact);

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

        return new DeploymentBytes(
            artifactBytes,
            manifestBytes);
    }

    private static string Program(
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

    private static ExecutionLogRecord[] ParseRecords(
        byte[] bytes)
    {
        var text =
            Encoding.UTF8.GetString(
                bytes);

        Assert.EndsWith(
            "\n",
            text,
            StringComparison.Ordinal);

        return text.Split(
                '\n',
                StringSplitOptions.RemoveEmptyEntries)
            .Select(
                ExecutionLogCanonical.Deserialize)
            .ToArray();
    }

    private static string HealthSignature(
        ProductionHostHealth health) =>
        string.Join(
            "|",
            health.State,
            health.ArtifactFileDigest,
            health.ArtifactVersion,
            health.NetworkVersion?.Value,
            health.ControlState,
            health.HardwareState,
            health.CurrentLogicalTime?.Nanoseconds,
            health.PendingExecutionCount,
            health.Fault?.Kind);

    private sealed record DeploymentBytes(
        byte[] ArtifactBytes,
        byte[] ManifestBytes);

    private sealed record SimpleLog(
        byte[] Bytes,
        string RootHash);

    private sealed record LocalFixture(
        string Module,
        DeploymentBytes Deployment,
        VirtualVendorAdapter Vendor,
        MemoryCheckpointStore Store,
        MemoryLogSink Sink,
        AppendOnlyExecutionLogWriter Writer,
        GanglionLocalSession Session)
    {
        public ExecutionLogRecord[] Records() =>
            ParseRecords(
                Sink.Bytes);
    }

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

    private class MemoryLogSink
        : IExecutionLogSink
    {
        private readonly List<byte>
            bytes = [];

        public byte[] Bytes =>
            bytes.ToArray();

        public virtual void Append(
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

    private sealed class FailingLogSink
        : MemoryLogSink
    {
        public bool FailNext { get; set; }

        public override void Append(
            ReadOnlySpan<byte> value)
        {
            if (FailNext)
            {
                FailNext = false;
                throw new IOException(
                    "Configured append failure.");
            }

            base.Append(
                value);
        }
    }
}
