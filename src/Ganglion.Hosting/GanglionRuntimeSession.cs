using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Equipment;
using Ganglion.Runtime;

namespace Ganglion.Hosting;

public sealed partial class GanglionRuntimeSession
{
    public const string ContractVersion = "1";

    private readonly ValidatedRuntimeArtifact artifact;
    private readonly ReferenceRuntime runtime;
    private readonly ActionIntentProjector projector;

    private RuntimeSessionState state;
    private int processedGeneratedSpikeCount;

    public GanglionRuntimeSession(
        ValidatedRuntimeArtifact artifact,
        RuntimeConfiguration? configuration = null)
        : this(
            artifact,
            new ReferenceRuntime(
                artifact?.Network ??
                throw new ArgumentNullException(nameof(artifact)),
                configuration),
            0)
    {
    }

    private GanglionRuntimeSession(
        ValidatedRuntimeArtifact artifact,
        ReferenceRuntime runtime,
        int processedGeneratedSpikeCount)
    {
        this.artifact =
            artifact ??
            throw new ArgumentNullException(nameof(artifact));
        this.runtime =
            runtime ??
            throw new ArgumentNullException(nameof(runtime));

        if (processedGeneratedSpikeCount < 0 ||
            processedGeneratedSpikeCount >
            runtime.GeneratedSpikes.Count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(processedGeneratedSpikeCount));
        }

        this.processedGeneratedSpikeCount =
            processedGeneratedSpikeCount;

        projector = new ActionIntentProjector(
            artifact.NetworkVersion,
            artifact.ActionBindings);

        state = runtime.IsFaulted
            ? RuntimeSessionState.Faulted
            : RuntimeSessionState.Active;
    }

    public RuntimeSessionState State => state;
    public NcsTime CurrentTime => runtime.CurrentTime;
    public uint CurrentMicrostep => runtime.CurrentMicrostep;
    public SemanticFault? Fault => runtime.Fault;

    public IReadOnlyList<Spike> GeneratedSpikes =>
        runtime.GeneratedSpikes.ToArray();

    public IReadOnlyList<NeuronEvaluationRecord> Evaluations =>
        runtime.Evaluations.ToArray();

    public IReadOnlyList<RuntimeTraceRecord> Trace =>
        runtime.Trace.ToArray();

    public IReadOnlyList<SpikeCausalityRecord> SpikeCausality =>
        runtime.SpikeCausality.ToArray();

    public NeuronState GetNeuronState(
        NeuronId neuronId) =>
        runtime.GetState(neuronId);

    public bool TryGetNextScheduledTime(
        out NcsTime timestamp) =>
        runtime.TryGetNextScheduledTime(
            out timestamp);

    public Spike Submit(
        SemanticInput input)
    {
        EnsureActive();
        ArgumentNullException.ThrowIfNull(input);

        return RuntimeInputGateway.Inject(
            runtime,
            input);
    }

    public OperationInvocationAdmission SubmitOperation(
        OperationId operationId,
        NcsTime logicalTimestamp,
        ulong? correlationSequence = null)
    {
        EnsureActive();

        if (string.IsNullOrWhiteSpace(
                operationId.Value))
        {
            throw new ArgumentException(
                "Operation ID must be non-empty.",
                nameof(operationId));
        }

        var projection =
            artifact.EquipmentProjection
            ?? throw new InvalidOperationException(
                "The active artifact does not contain Equipment projection metadata.");

        var matches =
            projection.Operations
                .Where(operation =>
                    operation.OperationId ==
                    operationId)
                .Take(2)
                .ToArray();

        if (matches.Length == 0)
        {
            throw new InvalidOperationException(
                $"Operation '{operationId.Value}' is not declared by the active artifact.");
        }

        if (matches.Length != 1)
        {
            throw new InvalidOperationException(
                $"Operation '{operationId.Value}' has an ambiguous invocation projection.");
        }

        var operation =
            matches[0];

        var input =
            new SemanticInput(
                operation.InvocationBindingId,
                operation.InvocationSourceNeuronId,
                logicalTimestamp,
                1m,
                SemanticInputKind.OperationInvocation,
                ObservationQuality.Good,
                0,
                correlationSequence);

        var root =
            Submit(
                input);

        return new OperationInvocationAdmission(
            OperationInvocationId.FromRootSpike(
                operationId,
                root.Sequence),
            operationId,
            input,
            root);
    }

    public RuntimeSessionStep RunNextTimestamp()
    {
        EnsureActive();

        var traceBefore = runtime.Trace.Count;
        var generatedBefore =
            runtime.GeneratedSpikes.Count;

        var advanced =
            runtime.RunNextTimestamp();

        return CompleteStep(
            advanced ||
            runtime.Trace.Count != traceBefore,
            generatedBefore);
    }

    public RuntimeSessionStep RunUntil(
        NcsTime inclusiveTime)
    {
        EnsureActive();

        var timeBefore = runtime.CurrentTime;
        var traceBefore = runtime.Trace.Count;
        var generatedBefore =
            runtime.GeneratedSpikes.Count;

        runtime.RunUntil(inclusiveTime);

        return CompleteStep(
            runtime.CurrentTime != timeBefore ||
            runtime.Trace.Count != traceBefore,
            generatedBefore);
    }

    public RuntimeSessionStep RunUntilIdle()
    {
        EnsureActive();

        var traceBefore = runtime.Trace.Count;
        var generatedBefore =
            runtime.GeneratedSpikes.Count;

        runtime.RunUntilIdle();

        return CompleteStep(
            runtime.Trace.Count != traceBefore,
            generatedBefore);
    }

    public void Stop()
    {
        if (state == RuntimeSessionState.Faulted)
        {
            return;
        }

        state = RuntimeSessionState.Stopped;
    }

    public RuntimeSessionCheckpoint CreateCheckpoint()
    {
        EnsureActive();

        return new RuntimeSessionCheckpoint(
            ContractVersion,
            artifact.ArtifactFileDigest,
            artifact.ArtifactVersion,
            artifact.NetworkVersion,
            processedGeneratedSpikeCount,
            runtime.CreateSnapshot(),
            CreateProcedureCheckpoint());
    }

    public static GanglionRuntimeSession Restore(
        ValidatedRuntimeArtifact artifact,
        RuntimeSessionCheckpoint checkpoint)
    {
        ArgumentNullException.ThrowIfNull(artifact);
        ArgumentNullException.ThrowIfNull(checkpoint);

        if (!string.Equals(
                checkpoint.RuntimeSessionContractVersion,
                ContractVersion,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Runtime-session contract version does not match.");
        }

        if (checkpoint.ArtifactFileDigest !=
            artifact.ArtifactFileDigest)
        {
            throw new InvalidOperationException(
                "Runtime-session checkpoint artifact file digest does not match.");
        }

        if (!string.Equals(
                checkpoint.ArtifactVersion,
                artifact.ArtifactVersion,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Runtime-session checkpoint artifact version does not match.");
        }

        if (checkpoint.NetworkVersion !=
            artifact.NetworkVersion)
        {
            throw new InvalidOperationException(
                "Runtime-session checkpoint network version does not match.");
        }

        if (checkpoint.ProcessedGeneratedSpikeCount < 0 ||
            checkpoint.ProcessedGeneratedSpikeCount >
            checkpoint.RuntimeSnapshot.GeneratedSpikes.Length)
        {
            throw new InvalidOperationException(
                "Runtime-session checkpoint generated-spike cursor is invalid.");
        }

        var restored =
            ReferenceRuntime.Restore(
                artifact.Network,
                checkpoint.RuntimeSnapshot);

        var session =
            new GanglionRuntimeSession(
                artifact,
                restored,
                checkpoint.ProcessedGeneratedSpikeCount);

        session.RestoreProcedureCheckpoint(
            checkpoint.Procedure);

        return session;
    }

    private RuntimeSessionStep CompleteStep(
        bool advanced,
        int generatedBefore)
    {
        var generated =
            runtime.GeneratedSpikes;

        var newGenerated =
            generated
                .Skip(generatedBefore)
                .ToArray();

        var newIntents =
            ProjectPendingIntents();

        if (runtime.IsFaulted)
        {
            state =
                RuntimeSessionState.Faulted;
        }

        return new RuntimeSessionStep(
            state,
            runtime.CurrentTime,
            advanced,
            newGenerated,
            newIntents,
            runtime.Fault);
    }

    private ActionIntent[] ProjectPendingIntents()
    {
        var generated =
            runtime.GeneratedSpikes;

        if (processedGeneratedSpikeCount >
            generated.Count)
        {
            throw new InvalidOperationException(
                "Runtime-session generated-spike cursor exceeds runtime output.");
        }

        var intents =
            new List<ActionIntent>();

        while (processedGeneratedSpikeCount <
               generated.Count)
        {
            var spike =
                generated[
                    processedGeneratedSpikeCount++];

            intents.AddRange(
                projector.Project(spike));
        }

        return intents.ToArray();
    }

    private void EnsureActive()
    {
        if (state != RuntimeSessionState.Active)
        {
            throw new InvalidOperationException(
                $"Runtime session is '{state}' and cannot execute this operation.");
        }
    }
}
