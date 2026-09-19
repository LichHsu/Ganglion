using Ganglion.Core;

namespace Ganglion.Runtime;

public sealed partial class ReferenceRuntime
{
    private void ProcessAccumulatorBatch(
        NeuronDefinition definition,
        NeuronState previousState,
        decimal inputSum,
        ulong[] batchCauses,
        ulong correlationSequence)
    {
        var refractory = CurrentTime < previousState.RefractoryUntil;
        var potentialAfterIntegration = previousState.Potential;
        var fired = false;
        var contributors = causalContributors[definition.Id];

        if (!refractory)
        {
            potentialAfterIntegration = checked(previousState.Potential + inputSum);
            fired = potentialAfterIntegration >= definition.Threshold;

            foreach (var cause in batchCauses)
            {
                contributors.Add(cause);
            }
        }

        ulong? primaryCause = batchCauses.Length == 0 ? null : batchCauses[0];

        if (fired)
        {
            if (definition.ResetPolicy != ResetPolicy.ResetToZero)
            {
                throw new NotSupportedException(
                    $"Reset policy '{definition.ResetPolicy}' is not implemented by semantic version {SemanticVersion}.");
            }

            var firingCauses = contributors.ToArray();
            primaryCause = firingCauses.Length == 0 ? primaryCause : firingCauses[0];

            states[definition.Id] = new NeuronState(
                0m,
                CurrentTime + definition.RefractoryDuration,
                CurrentTime,
                previousState.Generation,
                previousState.LeakAnchorAt);

            EmitSpike(definition.Id, firingCauses, correlationSequence);
            contributors.Clear();
        }
        else
        {
            states[definition.Id] = previousState with
            {
                Potential = potentialAfterIntegration,
                LastEvaluatedAt = CurrentTime,
            };
        }

        RecordEvaluation(new NeuronEvaluationRecord(
            definition.Id,
            CurrentTime,
            CurrentMicrostep,
            previousState.Potential,
            inputSum,
            potentialAfterIntegration,
            fired,
            refractory,
            primaryCause,
            correlationSequence,
            definition.Kind));
    }

    private void ProcessLeakyAccumulatorBatch(
        NeuronDefinition definition,
        NeuronState previousState,
        decimal inputSum,
        ulong[] batchCauses,
        ulong correlationSequence)
    {
        var elapsed = CurrentTime - previousState.LeakAnchorAt;
        if (elapsed < NcsTime.Zero)
        {
            throw new InvalidOperationException(
                $"Leaky neuron '{definition.Id}' has a leak anchor in the future.");
        }

        var leakQuanta =
            elapsed.Nanoseconds / definition.LeakInterval.Nanoseconds;

        var leakMagnitude = checked(
            definition.LeakAmount * leakQuanta);

        var potentialAfterLeak = previousState.Potential;

        if (potentialAfterLeak > 0m)
        {
            potentialAfterLeak =
                leakMagnitude >= potentialAfterLeak
                    ? 0m
                    : checked(potentialAfterLeak - leakMagnitude);
        }
        else if (potentialAfterLeak < 0m)
        {
            var magnitude = decimal.Negate(potentialAfterLeak);
            potentialAfterLeak =
                leakMagnitude >= magnitude
                    ? 0m
                    : checked(potentialAfterLeak + leakMagnitude);
        }

        var anchorAdvanceNanoseconds = checked(
            leakQuanta * definition.LeakInterval.Nanoseconds);

        var nextLeakAnchor =
            previousState.LeakAnchorAt +
            new NcsTime(anchorAdvanceNanoseconds);

        var refractory =
            CurrentTime < previousState.RefractoryUntil;

        var contributors =
            causalContributors[definition.Id];

        if (previousState.Potential != 0m &&
            potentialAfterLeak == 0m)
        {
            contributors.Clear();
        }

        var potentialAfterIntegration = potentialAfterLeak;
        var fired = false;

        if (!refractory)
        {
            potentialAfterIntegration =
                checked(potentialAfterLeak + inputSum);

            foreach (var cause in batchCauses)
            {
                contributors.Add(cause);
            }

            fired =
                potentialAfterIntegration >= definition.Threshold;
        }

        ulong? primaryCause =
            batchCauses.Length == 0 ? null : batchCauses[0];

        if (fired)
        {
            if (definition.ResetPolicy != ResetPolicy.ResetToZero)
            {
                throw new NotSupportedException(
                    $"Reset policy '{definition.ResetPolicy}' is not implemented by semantic version {SemanticVersion}.");
            }

            var firingCauses = contributors.ToArray();
            primaryCause =
                firingCauses.Length == 0
                    ? primaryCause
                    : firingCauses[0];

            states[definition.Id] = new NeuronState(
                0m,
                CurrentTime + definition.RefractoryDuration,
                CurrentTime,
                previousState.Generation,
                CurrentTime);

            EmitSpike(
                definition.Id,
                firingCauses,
                correlationSequence);

            contributors.Clear();
        }
        else
        {
            states[definition.Id] = previousState with
            {
                Potential = potentialAfterIntegration,
                LastEvaluatedAt = CurrentTime,
                LeakAnchorAt = nextLeakAnchor,
            };
        }

        RecordEvaluation(new NeuronEvaluationRecord(
            definition.Id,
            CurrentTime,
            CurrentMicrostep,
            previousState.Potential,
            inputSum,
            potentialAfterIntegration,
            fired,
            refractory,
            primaryCause,
            correlationSequence,
            definition.Kind));
    }

    private void ProcessResettableTimeoutBatch(
        NeuronDefinition definition,
        NeuronState previousState,
        decimal inputSum,
        ulong[] batchCauses,
        ulong correlationSequence,
        IReadOnlyList<ScheduledEvent> batch)
    {
        var nextGeneration = checked(previousState.Generation + 1);
        states[definition.Id] = previousState with
        {
            Potential = 0m,
            LastEvaluatedAt = CurrentTime,
            Generation = nextGeneration,
        };

        var contributors = causalContributors[definition.Id];
        contributors.Clear();
        foreach (var cause in batchCauses)
        {
            contributors.Add(cause);
        }

        var representative = batch.OrderBy(static item => item.Spike.Sequence).First().Spike;
        var wakeupSequence = AllocateSequence();

        scheduler.Enqueue(new ScheduledEvent(
            wakeupSequence,
            CurrentTime + definition.TemporalDuration,
            0,
            RuntimePhase.NeuronEvaluation,
            ScheduledEventKind.TemporalWakeup,
            definition.Id,
            definition.Id,
            representative,
            0m,
            null,
            nextGeneration));

        RecordEvaluation(new NeuronEvaluationRecord(
            definition.Id,
            CurrentTime,
            CurrentMicrostep,
            previousState.Potential,
            inputSum,
            0m,
            false,
            false,
            batchCauses.Length == 0 ? null : batchCauses[0],
            correlationSequence,
            definition.Kind));
    }

    private void ProcessSetResetLatchBatch(
        NeuronDefinition definition,
        NeuronState previousState,
        decimal inputSum,
        ulong[] batchCauses,
        ulong correlationSequence)
    {
        var nextPotential = previousState.Potential;
        var contributors = causalContributors[definition.Id];

        if (inputSum > 0m)
        {
            nextPotential = definition.Threshold;
        }
        else if (inputSum < 0m)
        {
            nextPotential = 0m;
            contributors.Clear();
        }

        var fired = previousState.Potential < definition.Threshold &&
                    nextPotential >= definition.Threshold;

        states[definition.Id] = previousState with
        {
            Potential = nextPotential,
            LastEvaluatedAt = CurrentTime,
        };

        if (fired)
        {
            contributors.Clear();
            foreach (var cause in batchCauses)
            {
                contributors.Add(cause);
            }

            EmitSpike(definition.Id, contributors, correlationSequence);
        }

        RecordEvaluation(new NeuronEvaluationRecord(
            definition.Id,
            CurrentTime,
            CurrentMicrostep,
            previousState.Potential,
            inputSum,
            nextPotential,
            fired,
            false,
            batchCauses.Length == 0 ? null : batchCauses[0],
            correlationSequence,
            definition.Kind));
    }

    private void ProcessTemporalWakeup(ScheduledEvent scheduledEvent)
    {
        var definition = definitions[scheduledEvent.TargetId];

        if (definition.Kind != NeuronKind.ResettableTimeout)
        {
            throw new InvalidOperationException($"Temporal wakeup targeted non-temporal neuron '{definition.Id}'.");
        }

        var previousState = states[definition.Id];
        var stale = scheduledEvent.Generation != previousState.Generation;

        RecordTrace(
            RuntimeTraceKind.TemporalWakeup,
            scheduledEvent.Timestamp,
            scheduledEvent.Microstep,
            scheduledEvent.Sequence,
            scheduledEvent.SourceId,
            scheduledEvent.TargetId,
            0m,
            scheduledEvent.Spike.Sequence,
            scheduledEvent.Spike.CorrelationSequence,
            null,
            !stale,
            stale,
            null);

        ulong? primaryCause = scheduledEvent.Spike.Sequence;

        if (!stale)
        {
            states[definition.Id] = previousState with { LastEvaluatedAt = CurrentTime };

            var contributors = causalContributors[definition.Id];
            var causes = contributors.Count == 0
                ? [scheduledEvent.Spike.Sequence]
                : contributors.ToArray();

            primaryCause = causes[0];
            EmitSpike(definition.Id, causes, scheduledEvent.Spike.CorrelationSequence);
            contributors.Clear();
        }

        RecordEvaluation(new NeuronEvaluationRecord(
            definition.Id,
            CurrentTime,
            CurrentMicrostep,
            previousState.Potential,
            0m,
            previousState.Potential,
            !stale,
            false,
            primaryCause,
            scheduledEvent.Spike.CorrelationSequence,
            definition.Kind,
            stale));
    }
}
