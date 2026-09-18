using Ganglion.Core;
using Ganglion.Runtime;

namespace Ganglion.Adapters;

public static class RuntimeInputGateway
{
    public static Spike Inject(
        ReferenceRuntime runtime,
        SemanticInput input)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        ArgumentNullException.ThrowIfNull(input);

        return runtime.InjectExternalSpike(
            input.SourceNeuronId,
            input.Strength,
            input.LogicalTimestamp,
            input.CorrelationSequence);
    }
}
