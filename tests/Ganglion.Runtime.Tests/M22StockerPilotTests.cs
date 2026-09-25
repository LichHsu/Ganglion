using System.Reflection;
using System.Text;
using System.Text.Json;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Cli;
using Ganglion.Core;
using Ganglion.Hardware;
using Ganglion.LocalHost;
using Ganglion.LogSchema;
using Ganglion.Production;
using Ganglion.Safety;
using Ganglion.Vendors.Virtual;

namespace Ganglion.Runtime.Tests;

public sealed class M22StockerPilotTests : IDisposable
{
    private readonly string root;

    public M22StockerPilotTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m22-stocker",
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
    public void M22Z_CommittedSeedRepresentsThreeAxisThreeFaceEightByFourStocker()
    {
        var seed =
            LoadCommittedSeed();

        Assert.Equal(
            "Stocker",
            seed.Equipment.Name);

        Assert.Equal(
            [
                "Stocker::XAxis",
                "Stocker::YAxis",
                "Stocker::ZAxis",
            ],
            seed.Equipment.Roles
                .Select(
                    static item => item.Id)
                .Where(
                    static id =>
                        id is
                            "Stocker::XAxis" or
                            "Stocker::YAxis" or
                            "Stocker::ZAxis")
                .OrderBy(
                    static id => id,
                    StringComparer.Ordinal)
                .ToArray());

        Assert.Equal(
            [
                "Stocker::Face1",
                "Stocker::Face2",
                "Stocker::Face3",
            ],
            seed.Equipment.Roles
                .Select(
                    static item => item.Id)
                .Where(
                    static id =>
                        id is
                            "Stocker::Face1" or
                            "Stocker::Face2" or
                            "Stocker::Face3")
                .OrderBy(
                    static id => id,
                    StringComparer.Ordinal)
                .ToArray());

        var expectedSlots =
            (
                from face in Enumerable.Range(1, 3)
                from row in Enumerable.Range(1, 8)
                from column in Enumerable.Range(1, 4)
                select
                    $"Stocker::Face{face}_R{row}_C{column}")
            .OrderBy(
                static id => id,
                StringComparer.Ordinal)
            .ToArray();

        var actualSlots =
            seed.Equipment.Roles
                .Select(
                    static item => item.Id)
                .Where(
                    static id =>
                        id.StartsWith(
                            "Stocker::Face",
                            StringComparison.Ordinal) &&
                        id.Contains(
                            "_R",
                            StringComparison.Ordinal))
                .OrderBy(
                    static id => id,
                    StringComparer.Ordinal)
                .ToArray();

        Assert.Equal(
            96,
            actualSlots.Length);
        Assert.Equal(
            expectedSlots,
            actualSlots);

        Assert.Equal(
            [
                "Stocker::MoveX",
                "Stocker::MoveY",
                "Stocker::MoveZ",
            ],
            seed.Equipment.Operations
                .Select(
                    static item => item.Id)
                .OrderBy(
                    static id => id,
                    StringComparer.Ordinal)
                .ToArray());

        var serialized =
            EquipmentPilotSeedSerializer.Serialize(
                seed);

        Assert.DoesNotContain(
            "Procedure",
            serialized,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "\"job\"",
            serialized,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "inventory",
            serialized,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void M22AA_GeneratedStockerStartsWithVirtualVendorOnly()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        WriteGeneratedProject(
            generated);

        var configuration =
            LoadLocalHostConfiguration();

        var vendor =
            Assert.IsType<VirtualVendorAdapter>(
                Invoke(
                    configuration,
                    "CreateVirtualVendor"));

        Assert.Equal(
            "virtual",
            vendor.Descriptor.AdapterId);
        Assert.Equal(
            3,
            vendor.HardwareBindings.Count);

        var safetyKernel =
            Assert.IsAssignableFrom<ISafetyKernel>(
                Invoke(
                    configuration,
                    "CreateSafetyKernel"));

        var safetyContext =
            Assert.IsType<SafetyContextSnapshot>(
                Invoke(
                    configuration,
                    "CreateSafetyContext"));

        var outcomeFeedback =
            Assert.IsType<OutcomeFeedbackBinding>(
                Invoke(
                    configuration,
                    "CreateOutcomeFeedback"));

        var maxSteps =
            (int)GetProperty(
                configuration,
                "MaxTimestampStepsPerRun");

        using var log =
            new AppendOnlyExecutionLogWriter(
                new MemoryLogSink());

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
                    outcomeFeedback,
                    safetyContext,
                    maxSteps),
                safetyKernel,
                vendor,
                new FileRecoveryCheckpointStore(
                    Path.Combine(
                        root,
                        "Stocker.checkpoint.json")),
                log);

        var health =
            session.Start();

        Assert.Equal(
            ProductionHostState.Ready,
            health.State);

        var ingress =
            session.ConnectVendor(
                1,
                NcsTime.Zero);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            ingress.Status);
        Assert.Equal(
            3,
            ingress.SemanticInputs.Count);

        session.Stop();
    }

    [Fact]
    public void M22AA_GeneratedStockerConfigUsesCompiledProjectionBindings()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var projection =
            Assert.IsType<Ganglion.Compiler.EquipmentProjection>(
                generated.Artifact.EquipmentProjection);

        using var document =
            JsonDocument.Parse(
                GeneratedFile(
                    generated,
                    "local-host.json"));

        var signals =
            document.RootElement
                .GetProperty(
                    "signals")
                .EnumerateArray()
                .ToArray();

        Assert.Equal(
            3,
            signals.Length);

        foreach (var signal in
                 signals)
        {
            var bindingId =
                signal.GetProperty(
                        "bindingId")
                    .GetString();

            var projected =
                Assert.Single(
                    projection.Observations,
                    item =>
                        item.BindingId.Value ==
                        bindingId);

            Assert.Equal(
                projected.TrueSourceNeuronId.Value,
                signal.GetProperty(
                        "trueNeuronId")
                    .GetString());
            Assert.Equal(
                projected.FalseSourceNeuronId.Value,
                signal.GetProperty(
                        "falseNeuronId")
                    .GetString());
            Assert.Equal(
                projected.UnknownQualitySourceNeuronId.Value,
                signal.GetProperty(
                        "unknownNeuronId")
                    .GetString());
        }
    }

    [Fact]
    public void M22AB_AC_AllowedStockerObservationConditionAndOperationUseExistingPaths()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        WriteGeneratedProject(
            generated);

        var configuration =
            LoadLocalHostConfiguration();

        var vendor =
            Assert.IsType<VirtualVendorAdapter>(
                Invoke(
                    configuration,
                    "CreateVirtualVendor"));

        var safetyKernel =
            Assert.IsAssignableFrom<ISafetyKernel>(
                Invoke(
                    configuration,
                    "CreateSafetyKernel"));

        var safetyContext =
            Assert.IsType<SafetyContextSnapshot>(
                Invoke(
                    configuration,
                    "CreateSafetyContext"));

        var outcomeFeedback =
            Assert.IsType<OutcomeFeedbackBinding>(
                Invoke(
                    configuration,
                    "CreateOutcomeFeedback"));

        var maxSteps =
            (int)GetProperty(
                configuration,
                "MaxTimestampStepsPerRun");

        var sink =
            new MemoryLogSink();

        using var log =
            new AppendOnlyExecutionLogWriter(
                sink);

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
                    outcomeFeedback,
                    safetyContext,
                    maxSteps),
                safetyKernel,
                vendor,
                new FileRecoveryCheckpointStore(
                    Path.Combine(
                        root,
                        "allowed.checkpoint.json")),
                log);

        Assert.Equal(
            ProductionHostState.Ready,
            session.Start().State);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            session.ConnectVendor(
                1,
                NcsTime.Zero).Status);

        vendor.SetBoolean(
            new HardwareSignalId(
                "x-axis-ready"),
            false,
            ObservationQuality.Good,
            new NcsTime(1),
            101);

        var frame =
            Assert.Single(
                session.DrainVendorFrames());

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            frame.Status);

        var projection =
            generated.Artifact
                .EquipmentProjection!;

        var observation =
            Assert.Single(
                projection.Observations,
                item =>
                    item.ObservationId.Value ==
                    "Stocker::XAxisReady");

        var condition =
            Assert.Single(
                projection.Conditions,
                item =>
                    item.ConditionId.Value ==
                    "Stocker::XAxisReadyCondition");

        Assert.Equal(
            observation.ObservationId,
            condition.SourceObservationId);
        Assert.Equal(
            observation.TrueSourceNeuronId,
            condition.PositiveEvidenceNeuronId);
        Assert.Equal(
            observation.FalseSourceNeuronId,
            condition.NegativeEvidenceNeuronId);
        Assert.Equal(
            observation.UnknownQualitySourceNeuronId,
            condition.UnknownEvidenceNeuronId);

        var admission =
            session.SubmitOperation(
                new Ganglion.Equipment.OperationId(
                    "Stocker::MoveX"),
                new NcsTime(2),
                102);

        var run =
            session.RunUntilQuiescent();

        Assert.Equal(
            "Stocker::MoveX",
            admission.OperationId.Value);
        Assert.NotEmpty(
            run.Steps);
        Assert.Equal(
            1,
            vendor.ExternalCreateCount);

        var records =
            ParseRecords(
                sink.Bytes);

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                    ExecutionLogRecordType.SemanticInputAccepted &&
                record.Attributes.TryGetValue(
                    "bindingId",
                    out var bindingId) &&
                bindingId ==
                    "Stocker::XAxisReady::$observation:input");

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                    ExecutionLogRecordType.SafetyDecision &&
                record.Attributes["allowed"] ==
                    "true");

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                    ExecutionLogRecordType.ActionDispatched);
    }

    [Fact]
    public void M22AC_DeniedStockerOperationCannotDispatch()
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
                            "stocker-context-denied",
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

        WriteGeneratedProject(
            generated);

        var configuration =
            LoadLocalHostConfiguration();

        var vendor =
            Assert.IsType<VirtualVendorAdapter>(
                Invoke(
                    configuration,
                    "CreateVirtualVendor"));

        var sink =
            new MemoryLogSink();

        using var log =
            new AppendOnlyExecutionLogWriter(
                sink);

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
                        "denied.checkpoint.json")),
                log);

        session.Start();
        session.ConnectVendor(
            1,
            NcsTime.Zero);

        session.SubmitOperation(
            new Ganglion.Equipment.OperationId(
                "Stocker::MoveY"),
            new NcsTime(1),
            201);

        session.RunUntilQuiescent();

        Assert.Equal(
            0,
            vendor.ExternalCreateCount);

        var records =
            ParseRecords(
                sink.Bytes);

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
    public void M22AD_RestartRecoveryPreservesExecutionIdentityWithoutDuplicateDispatch()
    {
        var generated =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        WriteGeneratedProject(
            generated);

        var configuration =
            LoadLocalHostConfiguration();

        var vendor =
            Assert.IsType<VirtualVendorAdapter>(
                Invoke(
                    configuration,
                    "CreateVirtualVendor"));

        var checkpointPath =
            Path.Combine(
                root,
                "recovery.checkpoint.json");

        var firstSink =
            new MemoryLogSink();

        using (var firstLog =
               new AppendOnlyExecutionLogWriter(
                   firstSink))
        using (var first =
               CreateSession(
                   generated,
                   configuration,
                   vendor,
                   checkpointPath,
                   firstLog))
        {
            Assert.Equal(
                ProductionHostState.Ready,
                first.Start().State);

            first.ConnectVendor(
                1,
                NcsTime.Zero);

            first.SubmitOperation(
                new Ganglion.Equipment.OperationId(
                    "Stocker::MoveZ"),
                new NcsTime(1),
                301);

            first.RunUntilQuiescent();

            Assert.Equal(
                1,
                vendor.ExternalCreateCount);
            Assert.Single(
                vendor.Executions);

            first.Stop();
        }

        var receiptBefore =
            Assert.Single(
                vendor.Executions);

        var secondSink =
            new MemoryLogSink();

        using var secondLog =
            new AppendOnlyExecutionLogWriter(
                secondSink);

        using var restarted =
            CreateSession(
                generated,
                configuration,
                vendor,
                checkpointPath,
                secondLog);

        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.Start().State);

        var reconciliation =
            restarted.Reconcile();

        Assert.Equal(
            Ganglion.Control.ActionLifecycleReconciliationStatus.Pending,
            reconciliation.Status);
        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.Health.State);
        Assert.Equal(
            1,
            vendor.ExternalCreateCount);

        var receiptAfter =
            Assert.Single(
                vendor.Executions);

        Assert.Equal(
            receiptBefore.ExecutionId,
            receiptAfter.ExecutionId);
        Assert.Equal(
            receiptBefore.IntentId,
            receiptAfter.IntentId);
        Assert.Equal(
            receiptBefore.CorrelationSequence,
            receiptAfter.CorrelationSequence);

        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.Health.State);
        Assert.Equal(
            1,
            vendor.ExternalCreateCount);
        Assert.Single(
            reconciliation.QueriedExecutionIds);
        Assert.Equal(
            receiptBefore.ExecutionId,
            reconciliation.QueriedExecutionIds[0]);
    }


    [Fact]
    public void M23ProjectStockerPreservesEquipmentAndNetworkIdentity()
    {
        var fromSeed =
            EquipmentProjectGenerator.Generate(
                LoadCommittedSeed());

        var fromProject =
            LoadCommittedProject();

        Assert.Equal(
            fromSeed.Artifact
                .EquipmentDefinitionVersion,
            fromProject.Artifact
                .EquipmentDefinitionVersion);

        Assert.Equal(
            fromSeed.Artifact
                .Network
                .Version,
            fromProject.Artifact
                .Network
                .Version);

        Assert.Equal(
            fromSeed.Artifact
                .EquipmentDefinition!
                .Operations
                .Select(static operation =>
                    operation.Id.Value)
                .OrderBy(static value =>
                    value,
                    StringComparer.Ordinal),
            fromProject.Artifact
                .EquipmentDefinition!
                .Operations
                .Select(static operation =>
                    operation.Id.Value)
                .OrderBy(static value =>
                    value,
                    StringComparer.Ordinal));
    }

    [Fact]
    public void M23ProjectStockerUsesExistingAllowedOperationPath()
    {
        var generated =
            LoadCommittedProject();

        WriteGeneratedProject(
            generated);

        var configuration =
            LoadLocalHostConfiguration();

        var vendor =
            Assert.IsType<VirtualVendorAdapter>(
                Invoke(
                    configuration,
                    "CreateVirtualVendor"));

        var sink =
            new MemoryLogSink();

        using var log =
            new AppendOnlyExecutionLogWriter(
                sink);

        using var session =
            CreateSession(
                generated,
                configuration,
                vendor,
                Path.Combine(
                    root,
                    "m23-allowed.checkpoint.json"),
                log);

        Assert.Equal(
            ProductionHostState.Ready,
            session.Start().State);

        Assert.Equal(
            HardwareIngressStatus.Accepted,
            session.ConnectVendor(
                1,
                NcsTime.Zero).Status);

        session.SubmitOperation(
            new Ganglion.Equipment.OperationId(
                "Stocker::MoveX"),
            new NcsTime(1),
            401);

        session.RunUntilQuiescent();

        Assert.Equal(
            1,
            vendor.ExternalCreateCount);

        var records =
            ParseRecords(
                sink.Bytes);

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                    ExecutionLogRecordType.SafetyDecision &&
                record.Attributes["allowed"] ==
                    "true");

        Assert.Contains(
            records,
            static record =>
                record.RecordType ==
                    ExecutionLogRecordType.ActionDispatched);
    }

    [Fact]
    public void M23ProjectSafetyDenialBlocksDispatch()
    {
        var path =
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "M23",
                "Stocker.dev.ganglion");

        var source =
            File.ReadAllText(
                    path,
                    Encoding.UTF8)
                .Replace(
                    "fact \"PermitMotion\" true;",
                    "fact \"PermitMotion\" false;",
                    StringComparison.Ordinal);

        var generated =
            GanglionProjectGenerator.Generate(
                new SourceText(
                    "Stocker.denied.ganglion",
                    source));

        WriteGeneratedProject(
            generated);

        var configuration =
            LoadLocalHostConfiguration();

        var vendor =
            Assert.IsType<VirtualVendorAdapter>(
                Invoke(
                    configuration,
                    "CreateVirtualVendor"));

        var sink =
            new MemoryLogSink();

        using var log =
            new AppendOnlyExecutionLogWriter(
                sink);

        using var session =
            CreateSession(
                generated,
                configuration,
                vendor,
                Path.Combine(
                    root,
                    "m23-denied.checkpoint.json"),
                log);

        session.Start();
        session.ConnectVendor(
            1,
            NcsTime.Zero);

        session.SubmitOperation(
            new Ganglion.Equipment.OperationId(
                "Stocker::MoveY"),
            new NcsTime(1),
            402);

        session.RunUntilQuiescent();

        Assert.Equal(
            0,
            vendor.ExternalCreateCount);

        var records =
            ParseRecords(
                sink.Bytes);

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
    public void M23ProjectStockerRecoveryPreservesNoDuplicateDispatch()
    {
        var generated =
            LoadCommittedProject();

        WriteGeneratedProject(
            generated);

        var configuration =
            LoadLocalHostConfiguration();

        var vendor =
            Assert.IsType<VirtualVendorAdapter>(
                Invoke(
                    configuration,
                    "CreateVirtualVendor"));

        var checkpointPath =
            Path.Combine(
                root,
                "m23-recovery.checkpoint.json");

        using (var firstLog =
               new AppendOnlyExecutionLogWriter(
                   new MemoryLogSink()))
        using (var first =
               CreateSession(
                   generated,
                   configuration,
                   vendor,
                   checkpointPath,
                   firstLog))
        {
            Assert.Equal(
                ProductionHostState.Ready,
                first.Start().State);

            first.ConnectVendor(
                1,
                NcsTime.Zero);

            first.SubmitOperation(
                new Ganglion.Equipment.OperationId(
                    "Stocker::MoveZ"),
                new NcsTime(1),
                403);

            first.RunUntilQuiescent();

            Assert.Equal(
                1,
                vendor.ExternalCreateCount);

            first.Stop();
        }

        var receiptBefore =
            Assert.Single(
                vendor.Executions);

        using var secondLog =
            new AppendOnlyExecutionLogWriter(
                new MemoryLogSink());

        using var restarted =
            CreateSession(
                generated,
                configuration,
                vendor,
                checkpointPath,
                secondLog);

        Assert.Equal(
            ProductionHostState.Recovering,
            restarted.Start().State);

        var reconciliation =
            restarted.Reconcile();

        Assert.Equal(
            Ganglion.Control
                .ActionLifecycleReconciliationStatus
                .Pending,
            reconciliation.Status);

        Assert.Equal(
            1,
            vendor.ExternalCreateCount);

        var receiptAfter =
            Assert.Single(
                vendor.Executions);

        Assert.Equal(
            receiptBefore.ExecutionId,
            receiptAfter.ExecutionId);

        Assert.Equal(
            receiptBefore.IntentId,
            receiptAfter.IntentId);
    }

    private GanglionLocalSession CreateSession(
        GeneratedEquipmentProject generated,
        object configuration,
        VirtualVendorAdapter vendor,
        string checkpointPath,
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
            new FileRecoveryCheckpointStore(
                checkpointPath),
            log);

    private static ExecutionLogRecord[] ParseRecords(
        byte[] bytes) =>
        Encoding.UTF8.GetString(
                bytes)
            .Split(
                '\n',
                StringSplitOptions.RemoveEmptyEntries)
            .Select(
                ExecutionLogCanonical.Deserialize)
            .ToArray();


    private static GeneratedEquipmentProject LoadCommittedProject()
    {
        var path =
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "M23",
                "Stocker.dev.ganglion");

        return GanglionProjectGenerator.Generate(
            new SourceText(
                "Stocker.dev.ganglion",
                File.ReadAllText(
                    path,
                    Encoding.UTF8)));
    }

    private static EquipmentPilotSeedDocument LoadCommittedSeed()
    {
        var path =
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "M22",
                "Stocker.seed.json");

        return EquipmentPilotSeedSerializer.Deserialize(
            File.ReadAllText(
                path,
                Encoding.UTF8));
    }

    private void WriteGeneratedProject(
        GeneratedEquipmentProject project)
    {
        foreach (var file in
                 project.Files)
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

    private static string GeneratedFile(
        GeneratedEquipmentProject project,
        string fileName) =>
        Assert.Single(
                project.Files,
                item =>
                    item.FileName ==
                    fileName)
            .Content;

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
                bytes.Add(item);
            }
        }

        public void Dispose()
        {
        }
    }
}
