using Ganglion.Core;

namespace Ganglion.Adapters;

public enum SensoryBindingMode
{
    EdgeOnly = 0,
    LevelWithReconciliation = 1,
}

public enum ObservationQuality
{
    Good = 0,
    Unknown = 1,
    Bad = 2,
}

public enum SemanticInputKind
{
    Observation = 0,
    Reconciliation = 1,
    ActionOutcome = 2,
    OperationInvocation = 3,
}

public sealed record SemanticInput(
    SemanticInputBindingId BindingId,
    NeuronId SourceNeuronId,
    NcsTime LogicalTimestamp,
    decimal Strength,
    SemanticInputKind Kind,
    ObservationQuality Quality,
    ulong ConnectionGeneration,
    ulong? CorrelationSequence = null);

public interface ISensoryAdapter<in TObservation>
{
    SemanticInput Encode(TObservation observation);
}

public sealed record BooleanObservation(
    bool Value,
    ObservationQuality Quality,
    NcsTime LogicalTimestamp,
    ulong ConnectionGeneration,
    bool IsReconciliation,
    ulong? CorrelationSequence = null);

public sealed record BooleanSensoryBinding(
    SemanticInputBindingId Id,
    SensoryBindingMode Mode,
    NeuronId TrueSourceNeuronId,
    NeuronId FalseSourceNeuronId,
    NeuronId UnknownQualitySourceNeuronId,
    decimal Strength = 1m);
