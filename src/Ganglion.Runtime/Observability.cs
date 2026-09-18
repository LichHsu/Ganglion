using Ganglion.Core;
using Ganglion.Runtime;

namespace Ganglion.Observability;

public readonly record struct CausalEdge(
    ulong EffectSpikeSequence,
    ulong CauseSpikeSequence);

public sealed record CausalExplanation(
    Spike Effect,
    Spike[] Ancestors,
    CausalEdge[] Edges);

public static class TraceRecorder
{
    public static RuntimeTraceRecord[] Capture(ReferenceRuntime runtime)
    {
        ArgumentNullException.ThrowIfNull(runtime);
        return runtime.Trace.ToArray();
    }
}

public static class CausalExplorer
{
    public static CausalExplanation ExplainSpike(
        ReferenceRuntime runtime,
        ulong spikeSequence)
    {
        ArgumentNullException.ThrowIfNull(runtime);

        var effect = runtime.GetSpike(spikeSequence);
        var causalityBySpike = runtime.SpikeCausality
            .ToDictionary(static item => item.SpikeSequence);

        var ancestors = new SortedDictionary<ulong, Spike>();
        var edges = new List<CausalEdge>();
        var visited = new HashSet<ulong>();

        Visit(spikeSequence);

        return new CausalExplanation(
            effect,
            ancestors.Values.ToArray(),
            edges
                .OrderBy(static edge => edge.EffectSpikeSequence)
                .ThenBy(static edge => edge.CauseSpikeSequence)
                .ToArray());

        void Visit(ulong effectSequence)
        {
            if (!visited.Add(effectSequence))
            {
                return;
            }

            if (!causalityBySpike.TryGetValue(effectSequence, out var record))
            {
                return;
            }

            foreach (var causeSequence in record.CauseSequences.OrderBy(static sequence => sequence))
            {
                edges.Add(new CausalEdge(effectSequence, causeSequence));

                if (runtime.TryGetSpike(causeSequence, out var causeSpike))
                {
                    ancestors[causeSequence] = causeSpike;
                }

                Visit(causeSequence);
            }
        }
    }
}
