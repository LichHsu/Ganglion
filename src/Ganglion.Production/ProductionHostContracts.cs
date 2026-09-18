using Ganglion.Adapters;
using Ganglion.Control;
using Ganglion.Core;
using Ganglion.Hardware;

namespace Ganglion.Production;

public static class ProductionHostContract
{
    public const string Version = "1";
}

public enum ProductionHostState
{
    Created = 0,
    Recovering = 1,
    Ready = 2,
    Faulted = 3,
    Stopped = 4,
}

public enum ProductionHostFaultKind
{
    ActivationFailure = 0,
    CheckpointReadFailure = 1,
    CheckpointDeserializeFailure = 2,
    CheckpointWriteFailure = 3,
    RecoveryFailure = 4,
    HardwareFault = 5,
    ControlFault = 6,
    InvalidHostOperation = 7,
}

public sealed record ProductionHostFault(
    ProductionHostFaultKind Kind,
    LifecycleControlFault? ControlFault = null,
    HardwareGatewayFault? HardwareFault = null);

public sealed record ProductionHostHealth(
    string ContractVersion,
    ProductionHostState State,
    string? ArtifactFileDigest,
    string? ArtifactVersion,
    NetworkVersion? NetworkVersion,
    ControlSessionState? ControlState,
    HardwareConnectionState? HardwareState,
    NcsTime? CurrentLogicalTime,
    int PendingExecutionCount,
    ProductionHostFault? Fault);

public sealed class ProductionHostDefinition
{
    private readonly byte[] artifactBytes;
    private readonly byte[] manifestBytes;
    private readonly HardwareBooleanChannelBinding[]
        hardwareBindings;

    public ProductionHostDefinition(
        ReadOnlySpan<byte> artifactBytes,
        ReadOnlySpan<byte> manifestBytes,
        IEnumerable<HardwareBooleanChannelBinding> hardwareBindings,
        OutcomeFeedbackBinding outcomeFeedbackBinding)
    {
        if (artifactBytes.IsEmpty)
        {
            throw new ArgumentException(
                "Artifact bytes must be non-empty.",
                nameof(artifactBytes));
        }

        if (manifestBytes.IsEmpty)
        {
            throw new ArgumentException(
                "Manifest bytes must be non-empty.",
                nameof(manifestBytes));
        }

        ArgumentNullException.ThrowIfNull(
            hardwareBindings);

        OutcomeFeedbackBinding =
            outcomeFeedbackBinding ??
            throw new ArgumentNullException(
                nameof(outcomeFeedbackBinding));

        this.artifactBytes =
            artifactBytes.ToArray();
        this.manifestBytes =
            manifestBytes.ToArray();
        this.hardwareBindings =
            hardwareBindings.ToArray();
    }

    internal ReadOnlySpan<byte> ArtifactBytes =>
        artifactBytes;

    internal ReadOnlySpan<byte> ManifestBytes =>
        manifestBytes;

    internal IReadOnlyList<HardwareBooleanChannelBinding>
        HardwareBindings =>
        hardwareBindings;

    internal OutcomeFeedbackBinding
        OutcomeFeedbackBinding { get; }
}

public interface IRecoveryCheckpointStore
{
    byte[]? TryRead();

    void WriteAtomic(
        ReadOnlySpan<byte> bytes);
}
