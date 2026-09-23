using System.Reflection;
using System.Text;
using Ganglion.Adapters;
using Ganglion.Cli;
using Ganglion.Core;
using Ganglion.LocalCore;
using Ganglion.LocalHost;
using Ganglion.LogSchema;
using Ganglion.Operator;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class M22PilotGapClosureTests
    : IDisposable
{
    private readonly string root;

    public M22PilotGapClosureTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m22-gap-closure",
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
    public void M22Gap001_002_RolesRenderAndObservationControlsUseCanonicalIds()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var descriptor =
            OperatorUiDescriptorLoader.Deserialize(
                GeneratedFile(
                    generated,
                    "operator-ui.json"));

        var fixture =
            CreateFixture(
                "signal",
                generated);

        using var session =
            fixture.Session;

        session.Start();
        session.ConnectVendor(
            1,
            NcsTime.Zero);

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                $"ganglion-m22-gap-signal-{Guid.NewGuid():N}");

        var controller =
            new OperatorController(
                owner,
                descriptor);

        var initial =
            controller.Refresh();

        var initialText =
            Render(
                initial);

        Assert.Contains(
            "roles:",
            initialText,
            StringComparison.Ordinal);

        Assert.Contains(
            "Stocker::XAxis",
            initialText,
            StringComparison.Ordinal);

        Assert.Equal(
            [
                "Stocker::XAxisReady",
                "Stocker::YAxisReady",
                "Stocker::ZAxisReady",
            ],
            initial.Signals
                .Select(
                    static item =>
                        item.ObservationId)
                .ToArray());

        var mutation =
            controller.SetObservation(
                1,
                false);

        Assert.True(
            mutation.Success,
            mutation.Error);

        Assert.Equal(
            "Stocker::XAxisReady",
            mutation.Result[
                "observationId"]);

        var updated =
            controller.Refresh();

        var xReady =
            Assert.Single(
                updated.Description!
                    .Equipment!
                    .Observations,
                static item =>
                    item.Id ==
                    "Stocker::XAxisReady");

        Assert.Equal(
            GanglionEquipmentEvidenceState.Current,
            xReady.EvidenceState);

        Assert.False(
            xReady.Value);

        var rendered =
            Render(
                updated);

        Assert.Contains(
            "[s1] Stocker::XAxisReady",
            rendered,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "x-axis-ready",
            rendered,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "$observation:",
            rendered,
            StringComparison.Ordinal);
    }

    [Fact]
    public void M22Gap003_SafetyDenialIsExplicitOperatorResultWithoutDispatch()
    {
        var seed =
            LoadCommittedSeed();

        var deniedSeed =
            seed with
            {
                Safety =
                    seed.Safety with
                    {
                        ContextVersion =
                            "stocker-gap-denied",
                        Facts =
                            new Dictionary<string, bool>(
                                StringComparer.Ordinal)
                            {
                                ["EmergencyStopHealthy"] =
                                    true,
                                ["PermitMotion"] =
                                    false,
                            },
                    },
            };

        var generated =
            EquipmentProjectGenerator.Generate(
                deniedSeed);

        var descriptor =
            OperatorUiDescriptorLoader.Deserialize(
                GeneratedFile(
                    generated,
                    "operator-ui.json"));

        var fixture =
            CreateFixture(
                "denied",
                generated);

        using var session =
            fixture.Session;

        session.Start();
        session.ConnectVendor(
            1,
            NcsTime.Zero);

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                $"ganglion-m22-gap-denied-{Guid.NewGuid():N}");

        var output =
            new StringWriter();

        var exit =
            GanglionOperator.RunInteractive(
                owner,
                descriptor,
                new StringReader(
                    "1\nr\nq\n"),
                output);

        Assert.Equal(
            0,
            exit);

        Assert.Contains(
            "result=safety-denied",
            output.ToString(),
            StringComparison.Ordinal);

        Assert.Contains(
            "RequiredFactFalse:PermitMotion",
            output.ToString(),
            StringComparison.Ordinal);

        Assert.Equal(
            0,
            fixture.Vendor.ExternalCreateCount);

        var records =
            ParseRecords(
                fixture.Sink.Bytes);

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
    }

    [Fact]
    public void M22Gap004_OperatorCompletesDispatchedOutcomeWithoutRawExecutionId()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var descriptor =
            OperatorUiDescriptorLoader.Deserialize(
                GeneratedFile(
                    generated,
                    "operator-ui.json"));

        var fixture =
            CreateFixture(
                "outcome",
                generated);

        using var session =
            fixture.Session;

        session.Start();
        session.ConnectVendor(
            1,
            NcsTime.Zero);

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                $"ganglion-m22-gap-outcome-{Guid.NewGuid():N}");

        var controller =
            new OperatorController(
                owner,
                descriptor);

        controller.Refresh();

        var admission =
            controller.InvokeOperation(
                1);

        Assert.True(
            admission.Success,
            admission.Error);

        var run =
            controller.Run();

        Assert.True(
            run.Success,
            run.Error);

        Assert.Equal(
            "true",
            run.Result[
                "safetyAllowed"]);

        Assert.True(
            run.Result.ContainsKey(
                "lastExecutionId"));

        Assert.Equal(
            1,
            fixture.Vendor.ExternalCreateCount);

        var completion =
            controller.CompleteRecentExecution();

        Assert.True(
            completion.Success,
            completion.Error);

        Assert.Equal(
            "Accepted",
            completion.Result[
                "outcomeIngressStatus"]);

        var refreshed =
            controller.Refresh();

        Assert.Equal(
            0,
            refreshed.Description!
                .Host
                .PendingExecutionCount);

        Assert.Equal(
            "Completed",
            refreshed.Description
                .RecentOutcome!
                .Status);
    }

    [Fact]
    public void M22Gap004_OperatorCanTriggerExistingRestartReconciliation()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var descriptor =
            OperatorUiDescriptorLoader.Deserialize(
                GeneratedFile(
                    generated,
                    "operator-ui.json"));

        var directory =
            WriteGeneratedProject(
                "recovery",
                generated);

        var configuration =
            LoadLocalHostConfiguration(
                directory);

        var vendor =
            Assert.IsType<VirtualVendorAdapter>(
                Invoke(
                    configuration,
                    "CreateVirtualVendor"));

        var store =
            new MemoryCheckpointStore();

        ActionDispatchReceipt receipt;

        using (var firstLog =
               new AppendOnlyExecutionLogWriter(
                   new MemoryLogSink()))
        using (var first =
               CreateSession(
                   generated,
                   configuration,
                   vendor,
                   store,
                   firstLog))
        {
            first.Start();
            first.ConnectVendor(
                1,
                NcsTime.Zero);

            using var firstOwner =
                GanglionLocalCore.OpenOwner(
                    first,
                    vendor,
                    $"ganglion-m22-gap-recovery-first-{Guid.NewGuid():N}");

            var controller =
                new OperatorController(
                    firstOwner,
                    descriptor);

            controller.Refresh();
            controller.InvokeOperation(
                1);
            controller.Run();

            receipt =
                Assert.Single(
                    vendor.Executions);

            first.Stop();
        }

        var recoveredOutcome =
            new ActionOutcome(
                new ActionOutcomeId(
                    $"{receipt.ExecutionId.Value}/completed/2"),
                receipt.ExecutionId,
                receipt.IntentId,
                ActionOutcomeStatus.Completed,
                new NcsTime(2),
                receipt.CorrelationSequence);

        vendor.RecordOutcome(
            recoveredOutcome);

        using var secondLog =
            new AppendOnlyExecutionLogWriter(
                new MemoryLogSink());

        using var restarted =
            CreateSession(
                generated,
                configuration,
                vendor,
                store,
                secondLog);

        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.Start().State);

        using var restartedOwner =
            GanglionLocalCore.OpenOwner(
                restarted,
                vendor,
                $"ganglion-m22-gap-recovery-second-{Guid.NewGuid():N}");

        var restartedController =
            new OperatorController(
                restartedOwner,
                descriptor);

        var recovering =
            restartedController.Refresh();

        Assert.False(
            recovering.ControlsEnabled);

        Assert.Contains(
            "Recovering",
            recovering.ControlBlockReason,
            StringComparison.Ordinal);

        var reconciliation =
            restartedController.Reconcile();

        Assert.True(
            reconciliation.Success,
            reconciliation.Error);

        Assert.Equal(
            "Completed",
            reconciliation.Result[
                "reconciliationStatus"]);

        var ready =
            restartedController.Refresh();

        Assert.Equal(
            "Ready",
            ready.Description!
                .Host
                .State);

        Assert.Equal(
            "Completed",
            ready.Description
                .RecentOutcome!
                .Status);

        Assert.Equal(
            1,
            vendor.ExternalCreateCount);
    }

    [Fact]
    public async Task M22Gap002_SetObservationWorksThroughClientLocalCoreV2()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var descriptor =
            OperatorUiDescriptorLoader.Deserialize(
                GeneratedFile(
                    generated,
                    "operator-ui.json"));

        var fixture =
            CreateFixture(
                "client-signal",
                generated);

        using var session =
            fixture.Session;

        session.Start();
        session.ConnectVendor(
            1,
            NcsTime.Zero);

        var pipeName =
            $"ganglion-m22-gap-client-signal-{Guid.NewGuid():N}";

        using var owner =
            GanglionLocalCore.OpenOwner(
                session,
                fixture.Vendor,
                pipeName);

        using var client =
            GanglionLocalCore.OpenClient(
                pipeName);

        var controller =
            new OperatorController(
                client,
                descriptor);

        var refreshServe =
            ServeOnce(
                owner);

        controller.Refresh(
            1000);

        await refreshServe;

        var setServe =
            ServeOnce(
                owner);

        var result =
            controller.SetObservation(
                1,
                false);

        await setServe;

        Assert.True(
            result.Success,
            result.Error);

        var description =
            owner.Describe()
                .Description!;

        var observation =
            Assert.Single(
                description.Equipment!
                    .Observations,
                static item =>
                    item.Id ==
                    "Stocker::XAxisReady");

        Assert.False(
            observation.Value);
    }

    private Fixture CreateFixture(
        string name,
        GeneratedEquipmentProject generated)
    {
        var directory =
            WriteGeneratedProject(
                name,
                generated);

        var configuration =
            LoadLocalHostConfiguration(
                directory);

        var vendor =
            Assert.IsType<VirtualVendorAdapter>(
                Invoke(
                    configuration,
                    "CreateVirtualVendor"));

        var store =
            new MemoryCheckpointStore();

        var sink =
            new MemoryLogSink();

        var session =
            CreateSession(
                generated,
                configuration,
                vendor,
                store,
                new AppendOnlyExecutionLogWriter(
                    sink));

        return new Fixture(
            vendor,
            store,
            sink,
            session);
    }

    private GanglionLocalSession CreateSession(
        GeneratedEquipmentProject generated,
        object configuration,
        VirtualVendorAdapter vendor,
        MemoryCheckpointStore store,
        AppendOnlyExecutionLogWriter log) =>
        new(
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
            store,
            log);

    private string WriteGeneratedProject(
        string name,
        GeneratedEquipmentProject generated)
    {
        var directory =
            Path.Combine(
                root,
                name);

        Directory.CreateDirectory(
            directory);

        foreach (var file in
                 generated.Files)
        {
            File.WriteAllText(
                Path.Combine(
                    directory,
                    file.FileName),
                file.Content,
                new UTF8Encoding(false));
        }

        return directory;
    }

    private static Task ServeOnce(
        GanglionLocalCore owner) =>
        Task.Run(
            () =>
                owner.ServeOnce(
                    TestContext.Current
                        .CancellationToken),
            TestContext.Current
                .CancellationToken);

    private static string Render(
        OperatorViewState state)
    {
        var writer =
            new StringWriter();

        OperatorConsoleRenderer.Render(
            state,
            writer);

        return writer.ToString();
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

    private static string GeneratedFile(
        GeneratedEquipmentProject project,
        string fileName) =>
        Assert.Single(
                project.Files,
                item =>
                    item.FileName ==
                    fileName)
            .Content;

    private static object LoadLocalHostConfiguration(
        string directory)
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
                           directory,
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
            target.GetType()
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
            target.GetType()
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

    private sealed record Fixture(
        VirtualVendorAdapter Vendor,
        MemoryCheckpointStore Store,
        MemoryLogSink Sink,
        GanglionLocalSession Session);

    private sealed class MemoryCheckpointStore
        : IRecoveryCheckpointStore
    {
        public byte[]? Bytes
        {
            get;
            private set;
        }

        public byte[]? TryRead() =>
            Bytes?.ToArray();

        public void WriteAtomic(
            ReadOnlySpan<byte> value)
        {
            Bytes =
                value.ToArray();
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
