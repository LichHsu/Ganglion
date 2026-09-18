using Ganglion.Core;

namespace Ganglion.Adapters;

public sealed record OutcomeFeedbackBinding(
    SemanticInputBindingId Id,
    NeuronId? AcceptedSourceNeuronId = null,
    NeuronId? StartedSourceNeuronId = null,
    NeuronId? CompletedSourceNeuronId = null,
    NeuronId? FailedSourceNeuronId = null,
    NeuronId? CancelledSourceNeuronId = null,
    decimal Strength = 1m);

public sealed class OutcomeFeedbackAdapter
{
    private readonly OutcomeFeedbackBinding binding;

    public OutcomeFeedbackAdapter(OutcomeFeedbackBinding binding)
    {
        this.binding = binding ?? throw new ArgumentNullException(nameof(binding));

        if (string.IsNullOrWhiteSpace(binding.Id.Value))
        {
            throw new ArgumentException("Outcome binding ID must be non-empty.", nameof(binding));
        }

        if (binding.Strength <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(binding), "Outcome strength must be positive.");
        }
    }

    public SemanticInput? Encode(ActionOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);

        var sourceId = outcome.Status switch
        {
            ActionOutcomeStatus.Accepted => binding.AcceptedSourceNeuronId,
            ActionOutcomeStatus.Started => binding.StartedSourceNeuronId,
            ActionOutcomeStatus.Completed => binding.CompletedSourceNeuronId,
            ActionOutcomeStatus.Failed => binding.FailedSourceNeuronId,
            ActionOutcomeStatus.Cancelled => binding.CancelledSourceNeuronId,
            _ => throw new ArgumentOutOfRangeException(nameof(outcome)),
        };

        if (sourceId is null)
        {
            return null;
        }

        return new SemanticInput(
            binding.Id,
            sourceId.Value,
            outcome.LogicalTimestamp,
            binding.Strength,
            SemanticInputKind.ActionOutcome,
            ObservationQuality.Good,
            0,
            outcome.CorrelationSequence);
    }
}
