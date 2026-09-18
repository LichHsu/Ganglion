using Ganglion.Core;

namespace Ganglion.Compiler;

public enum ActionReachabilityStatus
{
    Reachable = 0,
    Unreachable = 1,
}

public sealed record ZeroDelayCycle(
    IReadOnlyList<NeuronId> NeuronIds,
    IReadOnlyList<SynapseId> SynapseIds);

public sealed record ActionReachability(
    ActionBindingId ActionBindingId,
    NeuronId SourceNeuronId,
    ActionReachabilityStatus Status);

public sealed record ResourceContentionGroup(
    ResourceId ResourceId,
    IReadOnlyList<ActionBindingId> ActionBindingIds);

public sealed record ModuleDependency(
    string SourceModule,
    string TargetModule);

public sealed record NetworkVerificationReport(
    IReadOnlyList<NeuronId> ReachableNeuronIds,
    IReadOnlyList<NeuronId> UnreachableNeuronIds,
    IReadOnlyList<ZeroDelayCycle> ZeroDelayCycles,
    IReadOnlyList<ActionReachability> ActionReachability,
    IReadOnlyList<ResourceContentionGroup> ResourceContentionGroups,
    IReadOnlyList<ModuleDependency> ModuleDependencies);
