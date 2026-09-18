using Ganglion.Adapters;
using Ganglion.Core;
using Ganglion.Runtime;
using Ganglion.Safety;

namespace Ganglion.Simulation;

public sealed class ClosedLoopSimulation
{
    private readonly ActionIntentProjector projector;
    private readonly IActionArbiter arbiter;
    private readonly ISafetyKernel safetyKernel;
    private readonly IActionExecutor executor;
    private readonly OutcomeFeedbackAdapter outcomeFeedbackAdapter;
    private readonly List<ActionIntent> intents = [];
    private readonly List<ArbitrationDecision> arbitrationDecisions = [];
    private readonly List<SafetyDecision> safetyDecisions = [];
    private readonly List<ActionOutcome> outcomes = [];
    private readonly List<SemanticInput> feedbackInputs = [];

    private int processedGeneratedSpikeCount;

    public ClosedLoopSimulation(
        NetworkDefinition network,
        IEnumerable<ActionBinding> actionBindings,
        ISafetyKernel safetyKernel,
        IActionExecutor executor,
        OutcomeFeedbackAdapter outcomeFeedbackAdapter,
        IActionArbiter? arbiter = null,
        RuntimeConfiguration? runtimeConfiguration = null)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(actionBindings);

        Simulation = new VirtualSimulation(network, runtimeConfiguration);
        projector = new ActionIntentProjector(network.Version, actionBindings);
        this.safetyKernel = safetyKernel ?? throw new ArgumentNullException(nameof(safetyKernel));
        this.executor = executor ?? throw new ArgumentNullException(nameof(executor));
        this.outcomeFeedbackAdapter =
            outcomeFeedbackAdapter ?? throw new ArgumentNullException(nameof(outcomeFeedbackAdapter));
        this.arbiter = arbiter ?? new ExclusiveResourceArbiter();
    }

    public VirtualSimulation Simulation { get; }
    public ReferenceRuntime Runtime => Simulation.Runtime;
    public IReadOnlyList<ActionIntent> Intents => intents;
    public IReadOnlyList<ArbitrationDecision> ArbitrationDecisions => arbitrationDecisions;
    public IReadOnlyList<SafetyDecision> SafetyDecisions => safetyDecisions;
    public IReadOnlyList<ActionOutcome> Outcomes => outcomes;
    public IReadOnlyList<SemanticInput> FeedbackInputs => feedbackInputs;

    public Spike Inject(SemanticInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        return Simulation.Inject(
            input.SourceNeuronId,
            input.Strength,
            input.LogicalTimestamp,
            input.CorrelationSequence);
    }

    public void RunUntilQuiescent(
        SafetyContextSnapshot? safetyContext,
        int maxTimestampSteps = 4096)
    {
        if (maxTimestampSteps <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxTimestampSteps),
                "Maximum timestamp steps must be positive.");
        }

        for (var step = 0; step < maxTimestampSteps; step++)
        {
            ProcessNewGeneratedSpikes(safetyContext);

            if (!Runtime.TryGetNextScheduledTime(out var nextTime))
            {
                ProcessNewGeneratedSpikes(safetyContext);

                if (!Runtime.TryGetNextScheduledTime(out _))
                {
                    return;
                }

                continue;
            }

            Simulation.AdvanceTo(nextTime);
            ProcessNewGeneratedSpikes(safetyContext);
        }

        throw new InvalidOperationException(
            $"Closed-loop simulation exceeded {maxTimestampSteps} logical timestamp steps.");
    }

    private void ProcessNewGeneratedSpikes(
        SafetyContextSnapshot? safetyContext)
    {
        var generated = Runtime.GeneratedSpikes;

        if (processedGeneratedSpikeCount >= generated.Count)
        {
            return;
        }

        var newIntents = new List<ActionIntent>();

        while (processedGeneratedSpikeCount < generated.Count)
        {
            var spike = generated[processedGeneratedSpikeCount++];
            newIntents.AddRange(projector.Project(spike));
        }

        if (newIntents.Count == 0)
        {
            return;
        }

        intents.AddRange(newIntents);

        var decisions = arbiter.Arbitrate(newIntents);
        arbitrationDecisions.AddRange(decisions);

        foreach (var arbitration in decisions)
        {
            if (arbitration.Status != ArbitrationStatus.Selected)
            {
                continue;
            }

            var safetyDecision = safetyKernel.Evaluate(
                arbitration.Intent,
                safetyContext);
            safetyDecisions.Add(safetyDecision);

            if (!safetyDecision.Allowed)
            {
                continue;
            }

            var executionOutcomes = executor.Execute(arbitration.Intent);

            foreach (var outcome in executionOutcomes)
            {
                if (outcome.LogicalTimestamp <= Runtime.CurrentTime)
                {
                    throw new InvalidOperationException(
                        $"Executor outcome '{outcome.Id}' must occur after the runtime's committed logical time.");
                }

                outcomes.Add(outcome);

                var feedback = outcomeFeedbackAdapter.Encode(outcome);
                if (feedback is null)
                {
                    continue;
                }

                feedbackInputs.Add(feedback);
                Inject(feedback);
            }
        }
    }
}
