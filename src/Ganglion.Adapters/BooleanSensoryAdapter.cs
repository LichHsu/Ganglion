using Ganglion.Core;

namespace Ganglion.Adapters;

public sealed class BooleanSensoryAdapter : ISensoryAdapter<BooleanObservation>
{
    private readonly BooleanSensoryBinding binding;

    public BooleanSensoryAdapter(BooleanSensoryBinding binding)
    {
        this.binding = binding ?? throw new ArgumentNullException(nameof(binding));

        if (string.IsNullOrWhiteSpace(binding.Id.Value))
        {
            throw new ArgumentException("Sensory binding ID must be non-empty.", nameof(binding));
        }

        if (binding.Strength <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(binding), "Sensory strength must be positive.");
        }
    }

    public SemanticInput Encode(BooleanObservation observation)
    {
        if (observation.IsReconciliation &&
            binding.Mode != SensoryBindingMode.LevelWithReconciliation)
        {
            throw new InvalidOperationException(
                $"Binding '{binding.Id}' does not support level reconciliation.");
        }

        var sourceId = observation.Quality switch
        {
            ObservationQuality.Good when observation.Value => binding.TrueSourceNeuronId,
            ObservationQuality.Good => binding.FalseSourceNeuronId,
            ObservationQuality.Unknown or ObservationQuality.Bad => binding.UnknownQualitySourceNeuronId,
            _ => throw new ArgumentOutOfRangeException(nameof(observation)),
        };

        return new SemanticInput(
            binding.Id,
            sourceId,
            observation.LogicalTimestamp,
            binding.Strength,
            observation.IsReconciliation
                ? SemanticInputKind.Reconciliation
                : SemanticInputKind.Observation,
            observation.Quality,
            observation.ConnectionGeneration,
            observation.CorrelationSequence);
    }
}
