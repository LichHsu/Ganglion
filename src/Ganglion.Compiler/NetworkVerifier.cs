using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Core;

namespace Ganglion.Compiler;

internal static class NetworkVerifier
{
    public static VerificationAnalysis Analyze(
        NetworkDefinition network,
        IReadOnlyList<ActionBinding> actionBindings,
        IReadOnlyList<SymbolMapEntry> symbolMap,
        VerificationMode mode)
    {
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(actionBindings);
        ArgumentNullException.ThrowIfNull(symbolMap);

        var roots = symbolMap
            .Where(static entry =>
                entry.GeneratedKind == GeneratedDefinitionKind.Neuron &&
                entry.SourceKind is
                    SourceSymbolKind.ExternalPulseInput or
                    SourceSymbolKind.BooleanSourceNeuron)
            .Select(static entry => new NeuronId(entry.GeneratedId))
            .Distinct()
            .OrderBy(static id => id.Value, StringComparer.Ordinal)
            .ToArray();

        var activeSynapses = network.Synapses
            .Where(static synapse =>
                synapse.Enabled &&
                synapse.Weight != 0m)
            .ToArray();

        var reachable = ComputeReachability(
            network.Neurons,
            activeSynapses,
            roots);

        var reachableSet = new HashSet<NeuronId>(reachable);

        var unreachable = network.Neurons
            .Select(static neuron => neuron.Id)
            .Where(id => !reachableSet.Contains(id))
            .OrderBy(static id => id.Value, StringComparer.Ordinal)
            .ToArray();

        var zeroDelayCycles = ComputeZeroDelayCycles(
            network.Neurons,
            activeSynapses);

        var actionReachability = actionBindings
            .OrderBy(static binding => binding.Id.Value, StringComparer.Ordinal)
            .Select(binding => new ActionReachability(
                binding.Id,
                binding.SourceNeuronId,
                reachableSet.Contains(binding.SourceNeuronId)
                    ? ActionReachabilityStatus.Reachable
                    : ActionReachabilityStatus.Unreachable))
            .ToArray();

        var resourceGroups = actionBindings
            .GroupBy(
                static binding => binding.TargetResourceId,
                static binding => binding.Id)
            .Select(static group => new ResourceContentionGroup(
                group.Key,
                group
                    .OrderBy(static id => id.Value, StringComparer.Ordinal)
                    .ToArray()))
            .Where(static group => group.ActionBindingIds.Count > 1)
            .OrderBy(static group => group.ResourceId.Value, StringComparer.Ordinal)
            .ToArray();

        var moduleDependencies = ComputeModuleDependencies(
            activeSynapses);

        var report = new NetworkVerificationReport(
            reachable,
            unreachable,
            zeroDelayCycles,
            actionReachability,
            resourceGroups,
            moduleDependencies);

        var diagnostics = CreateDiagnostics(
            report,
            symbolMap,
            mode);

        return new VerificationAnalysis(
            report,
            diagnostics);
    }

    private static NeuronId[] ComputeReachability(
        IReadOnlyList<NeuronDefinition> neurons,
        IReadOnlyList<SynapseDefinition> synapses,
        IReadOnlyList<NeuronId> roots)
    {
        var known = new HashSet<NeuronId>(
            neurons.Select(static neuron => neuron.Id));

        var adjacency = neurons.ToDictionary(
            static neuron => neuron.Id,
            static _ => new List<NeuronId>());

        foreach (var synapse in synapses)
        {
            adjacency[synapse.SourceNeuronId]
                .Add(synapse.TargetNeuronId);
        }

        foreach (var targets in adjacency.Values)
        {
            targets.Sort(static (left, right) =>
                string.CompareOrdinal(left.Value, right.Value));
        }

        var visited = new HashSet<NeuronId>();
        var queue = new Queue<NeuronId>();

        foreach (var root in roots)
        {
            if (known.Contains(root) &&
                visited.Add(root))
            {
                queue.Enqueue(root);
            }
        }

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            foreach (var target in adjacency[current])
            {
                if (visited.Add(target))
                {
                    queue.Enqueue(target);
                }
            }
        }

        return visited
            .OrderBy(static id => id.Value, StringComparer.Ordinal)
            .ToArray();
    }

    private static ZeroDelayCycle[] ComputeZeroDelayCycles(
        IReadOnlyList<NeuronDefinition> neurons,
        IReadOnlyList<SynapseDefinition> activeSynapses)
    {
        var zeroDelaySynapses = activeSynapses
            .Where(static synapse =>
                synapse.Delay == NcsTime.Zero)
            .OrderBy(static synapse => synapse.Id.Value, StringComparer.Ordinal)
            .ToArray();

        var adjacency = neurons.ToDictionary(
            static neuron => neuron.Id,
            static _ => new List<NeuronId>());

        foreach (var synapse in zeroDelaySynapses)
        {
            adjacency[synapse.SourceNeuronId]
                .Add(synapse.TargetNeuronId);
        }

        foreach (var targets in adjacency.Values)
        {
            targets.Sort(static (left, right) =>
                string.CompareOrdinal(left.Value, right.Value));
        }

        var indexByNode = new Dictionary<NeuronId, int>();
        var lowLinkByNode = new Dictionary<NeuronId, int>();
        var stack = new Stack<NeuronId>();
        var onStack = new HashSet<NeuronId>();
        var components = new List<NeuronId[]>();
        var nextIndex = 0;

        void StrongConnect(NeuronId node)
        {
            indexByNode[node] = nextIndex;
            lowLinkByNode[node] = nextIndex;
            nextIndex++;

            stack.Push(node);
            onStack.Add(node);

            foreach (var target in adjacency[node])
            {
                if (!indexByNode.ContainsKey(target))
                {
                    StrongConnect(target);
                    lowLinkByNode[node] = Math.Min(
                        lowLinkByNode[node],
                        lowLinkByNode[target]);
                }
                else if (onStack.Contains(target))
                {
                    lowLinkByNode[node] = Math.Min(
                        lowLinkByNode[node],
                        indexByNode[target]);
                }
            }

            if (lowLinkByNode[node] !=
                indexByNode[node])
            {
                return;
            }

            var component = new List<NeuronId>();
            NeuronId popped;

            do
            {
                popped = stack.Pop();
                onStack.Remove(popped);
                component.Add(popped);
            }
            while (popped != node);

            component.Sort(static (left, right) =>
                string.CompareOrdinal(left.Value, right.Value));

            components.Add(component.ToArray());
        }

        foreach (var neuron in neurons
                     .OrderBy(
                         static neuron => neuron.Id.Value,
                         StringComparer.Ordinal))
        {
            if (!indexByNode.ContainsKey(neuron.Id))
            {
                StrongConnect(neuron.Id);
            }
        }

        var cycles = new List<ZeroDelayCycle>();

        foreach (var component in components)
        {
            var set = new HashSet<NeuronId>(component);

            var edges = zeroDelaySynapses
                .Where(synapse =>
                    set.Contains(synapse.SourceNeuronId) &&
                    set.Contains(synapse.TargetNeuronId))
                .Select(static synapse => synapse.Id)
                .OrderBy(static id => id.Value, StringComparer.Ordinal)
                .ToArray();

            var isCycle =
                component.Length > 1 ||
                zeroDelaySynapses.Any(synapse =>
                    synapse.SourceNeuronId == component[0] &&
                    synapse.TargetNeuronId == component[0]);

            if (!isCycle)
            {
                continue;
            }

            cycles.Add(new ZeroDelayCycle(
                component,
                edges));
        }

        return cycles
            .OrderBy(
                static cycle =>
                    string.Join(
                        "\u001f",
                        cycle.NeuronIds.Select(
                            static id => id.Value)),
                StringComparer.Ordinal)
            .ToArray();
    }

    private static ModuleDependency[] ComputeModuleDependencies(
        IReadOnlyList<SynapseDefinition> synapses)
    {
        var dependencies = new HashSet<string>(
            StringComparer.Ordinal);

        foreach (var synapse in synapses)
        {
            var sourceModule =
                GetModuleName(synapse.SourceNeuronId.Value);
            var targetModule =
                GetModuleName(synapse.TargetNeuronId.Value);

            if (sourceModule.Length == 0 ||
                targetModule.Length == 0 ||
                string.Equals(
                    sourceModule,
                    targetModule,
                    StringComparison.Ordinal))
            {
                continue;
            }

            dependencies.Add(
                ¤"{sourceModule}\u001f{targetModule}");
        }

        return dependencies
            .OrderBy(
                static dependency => dependency,
                StringComparer.Ordinal)
            .Select(static dependency =>
            {
                var separator =
                    dependency.IndexOf(
                        '\u001f',
                        StringComparison.Ordinal);

                return new ModuleDependency(
                    dependency[..separator],
                    dependency[(separator + 1)..]);
            })
            .ToArray();
    }

    private static AuthoringDiagnostic[] CreateDiagnostics(
        NetworkVerificationReport report,
        IReadOnlyList<SymbolMapEntry> symbolMap,
        VerificationMode mode)
    {
        var diagnostics =
            new List<AuthoringDiagnostic>();

        var severity =
            mode == VerificationMode.Strict
                ? DiagnosticSeverity.Error
                : DiagnosticSeverity.Warning;

        foreach (var cycle in report.ZeroDelayCycles)
        {
            var source = cycle.SynapseIds
                .Select(id => FindSourceMap(
                    symbolMap,
                    GeneratedDefinitionKind.Synapse,
                    id.Value))
                .FirstOrDefault(
                    static entry => entry is not null);

            diagnostics.Add(new AuthoringDiagnostic(
                CompilerDiagnosticCodes.PotentialZeroDelayCycle,
                severity,
                ¤"Potential zero-delay cycle contains neurons: {string.Join(", ", cycle.NeuronIds.Select(static id => id.Value))}.",
                source?.SourcePath ?? string.Empty,
                source?.SourceSpan ?? new SourceSpan(0, 0)));
        }

        foreach (var neuronId in report.UnreachableNeuronIds)
        {
            var source = FindSourceMap(
                symbolMap,
                GeneratedDefinitionKind.Neuron,
                neuronId.Value);

            diagnostics.Add(new AuthoringDiagnostic(
                CompilerDiagnosticCodes.UnreachableNeuron,
                severity,
                ¤"Neuron '{neuronId.Value}' is unreachable from declared external inputs.",
                source?.SourcePath ?? string.Empty,
                source?.SourceSpan ?? new SourceSpan(0, 0)));
        }

        foreach (var action in report.ActionReachability
                     .Where(static action =>
                         action.Status ==
                         ActionReachabilityStatus.Unreachable))
        {
            var source = FindSourceMap(
                symbolMap,
                GeneratedDefinitionKind.ActionBinding,
                action.ActionBindingId.Value);

            diagnostics.Add(new AuthoringDiagnostic(
                CompilerDiagnosticCodes.UnreachableActionSource,
                severity,
                ¤"Action '{action.ActionBindingId.Value}' uses unreachable source neuron '{action.SourceNeuronId.Value}'.",
                source?.SourcePath ?? string.Empty,
                source?.SourceSpan ?? new SourceSpan(0, 0)));
        }

        return diagnostics
            .OrderBy(
                static diagnostic => diagnostic,
                AuthoringDiagnostic.DeterministicComparer)
            .ToArray();
    }

    private static SymbolMapEntry? FindSourceMap(
        IReadOnlyList<SymbolMapEntry> symbolMap,
        GeneratedDefinitionKind kind,
        string generatedId) =>
        symbolMap
            .Where(entry =>
                entry.GeneratedKind == kind &&
                string.Equals(
                    entry.GeneratedId,
                    generatedId,
                    StringComparison.Ordinal))
            .OrderBy(
                static entry => entry.SourcePath,
                StringComparer.Ordinal)
            .ThenBy(
                static entry => entry.SourceSpan.Start)
            .ThenBy(
                static entry => entry.SourceSymbol,
                StringComparer.Ordinal)
            .ThenBy(
                static entry => entry.Role,
                StringComparer.Ordinal)
            .FirstOrDefault();

    private static string GetModuleName(
        string fullyQualifiedId)
    {
        var separator =
            fullyQualifiedId.IndexOf(
                "::",
                StringComparison.Ordinal);

        return separator <= 0
            ? string.Empty
            : fullyQualifiedId[..separator];
    }

    internal sealed record VerificationAnalysis(
        NetworkVerificationReport Report,
        IReadOnlyList<AuthoringDiagnostic> Diagnostics);
}
