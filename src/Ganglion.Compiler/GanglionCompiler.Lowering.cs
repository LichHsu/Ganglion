using System.Globalization;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Circuits;
using Ganglion.Core;

namespace Ganglion.Compiler;

public static partial class GanglionCompiler
{
    private static void LowerModule(
        ModuleContext module,
        IReadOnlyDictionary<string, ModuleContext> modules,
        List<NeuronDefinition> neurons,
        List<SynapseDefinition> synapses,
        List<BooleanSensoryBinding> sensoryBindings,
        List<ActionBinding> actionBindings,
        List<SymbolMapEntry> symbolMap,
        List<AuthoringDiagnostic> diagnostics)
    {
        foreach (var declaration in module.Syntax.Declarations)
        {
            switch (declaration)
            {
                case PulseInputDeclarationSyntax pulse:
                    LowerPulseInput(module, pulse, neurons, symbolMap);
                    break;

                case BooleanInputDeclarationSyntax booleanInput:
                    LowerBooleanInput(module, booleanInput, neurons, sensoryBindings, symbolMap, diagnostics);
                    break;

                case AccumulatorNeuronDeclarationSyntax neuron:
                    LowerAccumulator(module, neuron, neurons, symbolMap, diagnostics);
                    break;

                case LeakyAccumulatorNeuronDeclarationSyntax neuron:
                    LowerLeakyAccumulator(module, neuron, neurons, symbolMap, diagnostics);
                    break;

                case ConnectDeclarationSyntax connect:
                    LowerConnect(module, modules, connect, synapses, symbolMap, diagnostics);
                    break;

                case TimeoutDeclarationSyntax timeout:
                    LowerTimeoutLike(
                        "timeout", module, modules, timeout.Name, timeout.Source,
                        timeout.DurationText, timeout, neurons, synapses, symbolMap, diagnostics);
                    break;

                case WatchdogDeclarationSyntax watchdog:
                    LowerTimeoutLike(
                        "watchdog", module, modules, watchdog.Name, watchdog.Source,
                        watchdog.TimeoutText, watchdog, neurons, synapses, symbolMap, diagnostics);
                    break;

                case DebounceDeclarationSyntax debounce:
                    LowerTimeoutLike(
                        "debounce", module, modules, debounce.Name, debounce.Source,
                        debounce.QuietText, debounce, neurons, synapses, symbolMap, diagnostics);
                    break;

                case LatchDeclarationSyntax latch:
                    LowerLatch(module, modules, latch, neurons, synapses, symbolMap, diagnostics);
                    break;

                case SequenceDeclarationSyntax sequence:
                    LowerSequence(module, modules, sequence, neurons, synapses, symbolMap, diagnostics);
                    break;

                case ActionDeclarationSyntax action:
                    LowerAction(module, modules, action, actionBindings, symbolMap, diagnostics);
                    break;
            }
        }
    }

    private static void LowerPulseInput(
        ModuleContext module,
        PulseInputDeclarationSyntax declaration,
        ICollection<NeuronDefinition> neurons,
        ICollection<SymbolMapEntry> symbolMap)
    {
        var id = NeuronIdFor(module.Name, declaration.Name);
        neurons.Add(new NeuronDefinition(id, 1m));
        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.ExternalPulseInput,
            GeneratedDefinitionKind.Neuron,
            id.Value,
            "external-pulse-source");
    }

    private static void LowerBooleanInput(
        ModuleContext module,
        BooleanInputDeclarationSyntax declaration,
        ICollection<NeuronDefinition> neurons,
        ICollection<BooleanSensoryBinding> sensoryBindings,
        ICollection<SymbolMapEntry> symbolMap,
        List<AuthoringDiagnostic> diagnostics)
    {
        var targetNames = new[]
        {
            declaration.TrueTargetName,
            declaration.FalseTargetName,
            declaration.UnknownTargetName,
        };

        if (targetNames.Any(string.IsNullOrWhiteSpace) ||
            targetNames.Distinct(StringComparer.Ordinal).Count() != 3)
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidBooleanInputDefinition,
                $"Boolean input '{module.Name}::{declaration.Name}' must define three distinct target symbols.",
                module.Source,
                declaration.Span));
            return;
        }

        var trueId = NeuronIdFor(module.Name, declaration.TrueTargetName);
        var falseId = NeuronIdFor(module.Name, declaration.FalseTargetName);
        var unknownId = NeuronIdFor(module.Name, declaration.UnknownTargetName);

        neurons.Add(new NeuronDefinition(trueId, 1m));
        neurons.Add(new NeuronDefinition(falseId, 1m));
        neurons.Add(new NeuronDefinition(unknownId, 1m));

        var binding = new BooleanSensoryBinding(
            new SemanticInputBindingId(FullyQualified(module.Name, declaration.Name)),
            declaration.Mode == BooleanInputModeSyntax.Level
                ? SensoryBindingMode.LevelWithReconciliation
                : SensoryBindingMode.EdgeOnly,
            trueId,
            falseId,
            unknownId);

        sensoryBindings.Add(binding);

        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.BooleanInput,
            GeneratedDefinitionKind.SensoryBinding,
            binding.Id.Value,
            "boolean-input-binding");

        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.BooleanSourceNeuron,
            GeneratedDefinitionKind.Neuron,
            trueId.Value,
            "true-source");
        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.BooleanSourceNeuron,
            GeneratedDefinitionKind.Neuron,
            falseId.Value,
            "false-source");
        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.BooleanSourceNeuron,
            GeneratedDefinitionKind.Neuron,
            unknownId.Value,
            "unknown-source");
    }

    private static void LowerAccumulator(
        ModuleContext module,
        AccumulatorNeuronDeclarationSyntax declaration,
        ICollection<NeuronDefinition> neurons,
        ICollection<SymbolMapEntry> symbolMap,
        List<AuthoringDiagnostic> diagnostics)
    {
        if (!TryParseDecimal(declaration.ThresholdText, out var threshold) ||
            threshold <= 0m)
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidThreshold,
                $"Neuron '{module.Name}::{declaration.Name}' has invalid threshold '{declaration.ThresholdText}'.",
                module.Source,
                declaration.Span));
            return;
        }

        var refractory = NcsTime.Zero;

        if (declaration.RefractoryDurationText is { } refractoryText &&
            !TryParseDuration(refractoryText, true, out refractory))
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidDuration,
                $"Neuron '{module.Name}::{declaration.Name}' has invalid refractory duration '{refractoryText}'.",
                module.Source,
                declaration.Span));
            return;
        }

        var id = NeuronIdFor(module.Name, declaration.Name);
        neurons.Add(new NeuronDefinition(id, threshold, refractory));

        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.AccumulatorNeuron,
            GeneratedDefinitionKind.Neuron,
            id.Value,
            "accumulator");
    }

    private static void LowerLeakyAccumulator(
        ModuleContext module,
        LeakyAccumulatorNeuronDeclarationSyntax declaration,
        ICollection<NeuronDefinition> neurons,
        ICollection<SymbolMapEntry> symbolMap,
        List<AuthoringDiagnostic> diagnostics)
    {
        if (!TryParseDecimal(declaration.ThresholdText, out var threshold) ||
            threshold <= 0m)
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidThreshold,
                $"Neuron '{module.Name}::{declaration.Name}' has invalid threshold '{declaration.ThresholdText}'.",
                module.Source,
                declaration.Span));
            return;
        }

        if (!TryParseDecimal(declaration.LeakAmountText, out var leakAmount) ||
            leakAmount <= 0m)
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidLeakDefinition,
                $"Leaky neuron '{module.Name}::{declaration.Name}' has invalid leak amount '{declaration.LeakAmountText}'.",
                module.Source,
                declaration.Span));
            return;
        }

        if (!TryParseDuration(
                declaration.LeakIntervalText,
                allowZero: false,
                out var leakInterval))
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidLeakDefinition,
                $"Leaky neuron '{module.Name}::{declaration.Name}' has invalid leak interval '{declaration.LeakIntervalText}'.",
                module.Source,
                declaration.Span));
            return;
        }

        var refractory = NcsTime.Zero;
        if (declaration.RefractoryDurationText is { } refractoryText &&
            !TryParseDuration(refractoryText, allowZero: true, out refractory))
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidDuration,
                $"Neuron '{module.Name}::{declaration.Name}' has invalid refractory duration '{refractoryText}'.",
                module.Source,
                declaration.Span));
            return;
        }

        var id = NeuronIdFor(module.Name, declaration.Name);
        neurons.Add(NeuronDefinition.LeakyAccumulator(
            id,
            threshold,
            leakAmount,
            leakInterval,
            refractory));

        AddMap(
            symbolMap,
            module,
            declaration,
            SourceSymbolKind.LeakyAccumulatorNeuron,
            GeneratedDefinitionKind.Neuron,
            id.Value,
            "leaky-accumulator");
    }

    private static void LowerConnect(
        ModuleContext module,
        IReadOnlyDictionary<string, ModuleContext> modules,
        ConnectDeclarationSyntax declaration,
        ICollection<SynapseDefinition> synapses,
        ICollection<SymbolMapEntry> symbolMap,
        List<AuthoringDiagnostic> diagnostics)
    {
        var source = ResolveNeuron(module, modules, declaration.Source, declaration, diagnostics);
        var target = ResolveNeuron(module, modules, declaration.Target, declaration, diagnostics);

        if (!TryParseDecimal(declaration.WeightText, out var weight))
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidWeight,
                $"Connection '{module.Name}::{declaration.Name}' has invalid weight '{declaration.WeightText}'.",
                module.Source,
                declaration.Span));
            return;
        }

        if (!TryParseDuration(declaration.DelayText, true, out var delay))
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidDuration,
                $"Connection '{module.Name}::{declaration.Name}' has invalid delay '{declaration.DelayText}'.",
                module.Source,
                declaration.Span));
            return;
        }

        if (source is null || target is null)
        {
            return;
        }

        var id = new SynapseId(FullyQualified(module.Name, declaration.Name));
        synapses.Add(new SynapseDefinition(id, source.Value, target.Value, weight, delay));

        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.Connection,
            GeneratedDefinitionKind.Synapse,
            id.Value,
            "explicit-connection");
    }

    private static void LowerTimeoutLike(
        string operatorName,
        ModuleContext module,
        IReadOnlyDictionary<string, ModuleContext> modules,
        string name,
        SymbolReferenceSyntax sourceReference,
        string durationText,
        DeclarationSyntax declaration,
        ICollection<NeuronDefinition> neurons,
        ICollection<SynapseDefinition> synapses,
        ICollection<SymbolMapEntry> symbolMap,
        List<AuthoringDiagnostic> diagnostics)
    {
        var source = ResolveNeuron(
            module, modules, sourceReference, declaration, diagnostics);

        if (!TryParseDuration(durationText, false, out var duration))
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidDuration,
                $"{operatorName} '{module.Name}::{name}' has invalid duration '{durationText}'.",
                module.Source,
                declaration.Span));
            return;
        }

        if (source is null)
        {
            return;
        }

        var outputId = NeuronIdFor(module.Name, name);
        var synapseId =
            new SynapseId($"{module.Name}::${operatorName}:{name}:input");

        CircuitFragment fragment = operatorName switch
        {
            "watchdog" => StandardCircuits.HeartbeatWatchdog(
                source.Value, outputId, synapseId, duration),
            "debounce" => StandardCircuits.Debounce(
                source.Value, outputId, synapseId, duration),
            _ => StandardCircuits.ResettableTimeout(
                source.Value, outputId, synapseId, duration),
        };

        foreach (var neuron in fragment.Neurons)
        {
            neurons.Add(neuron);
        }

        foreach (var synapse in fragment.Synapses)
        {
            synapses.Add(synapse);
        }

        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.TemporalCircuitOutput,
            GeneratedDefinitionKind.Neuron,
            outputId.Value,
            $"{operatorName}-output");

        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.TemporalCircuitOutput,
            GeneratedDefinitionKind.Synapse,
            synapseId.Value,
            $"{operatorName}-input");
    }

    private static void LowerLatch(
        ModuleContext module,
        IReadOnlyDictionary<string, ModuleContext> modules,
        LatchDeclarationSyntax declaration,
        ICollection<NeuronDefinition> neurons,
        ICollection<SynapseDefinition> synapses,
        ICollection<SymbolMapEntry> symbolMap,
        List<AuthoringDiagnostic> diagnostics)
    {
        var setSource = ResolveNeuron(
            module, modules, declaration.SetSource, declaration, diagnostics);
        var resetSource = ResolveNeuron(
            module, modules, declaration.ResetSource, declaration, diagnostics);

        if (setSource is null || resetSource is null)
        {
            return;
        }

        var outputId = NeuronIdFor(module.Name, declaration.Name);
        var setSynapseId =
            new SynapseId($"{module.Name}::$latch:{declaration.Name}:set");
        var resetSynapseId =
            new SynapseId($"{module.Name}::$latch:{declaration.Name}:reset");

        var fragment = StandardCircuits.SetResetLatch(
            setSource.Value,
            resetSource.Value,
            outputId,
            setSynapseId,
            resetSynapseId);

        foreach (var neuron in fragment.Neurons)
        {
            neurons.Add(neuron);
        }

        foreach (var synapse in fragment.Synapses)
        {
            synapses.Add(synapse);
        }

        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.LatchOutput,
            GeneratedDefinitionKind.Neuron,
            outputId.Value,
            "latch-output");
        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.LatchOutput,
            GeneratedDefinitionKind.Synapse,
            setSynapseId.Value,
            "latch-set");
        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.LatchOutput,
            GeneratedDefinitionKind.Synapse,
            resetSynapseId.Value,
            "latch-reset");
    }

    private static void LowerSequence(
        ModuleContext module,
        IReadOnlyDictionary<string, ModuleContext> modules,
        SequenceDeclarationSyntax declaration,
        ICollection<NeuronDefinition> neurons,
        ICollection<SynapseDefinition> synapses,
        ICollection<SymbolMapEntry> symbolMap,
        List<AuthoringDiagnostic> diagnostics)
    {
        if (declaration.Steps.Count == 0)
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.SequenceHasNoSteps,
                $"Sequence '{module.Name}::{declaration.Name}' must contain at least one step.",
                module.Source,
                declaration.Span));
            return;
        }

        if (!TryParseDuration(declaration.DelayText, true, out var delay))
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidDuration,
                $"Sequence '{module.Name}::{declaration.Name}' has invalid delay '{declaration.DelayText}'.",
                module.Source,
                declaration.Span));
            return;
        }

        var source = ResolveNeuron(
            module, modules, declaration.Source, declaration, diagnostics);

        if (source is null)
        {
            return;
        }

        var stepIds = declaration.Steps
            .Select(step => NeuronIdFor(module.Name, step))
            .ToArray();

        var prefix = $"{module.Name}::$sequence:{declaration.Name}:edge";
        CircuitFragment fragment;

        try
        {
            fragment = StandardCircuits.TimedSequence(
                source.Value,
                stepIds,
                prefix,
                delay);
        }
        catch (ArgumentException exception)
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.SequenceHasNoSteps,
                exception.Message,
                module.Source,
                declaration.Span));
            return;
        }

        foreach (var neuron in fragment.Neurons)
        {
            neurons.Add(neuron);
            AddMap(
                symbolMap, module, declaration,
                SourceSymbolKind.SequenceStep,
                GeneratedDefinitionKind.Neuron,
                neuron.Id.Value,
                "sequence-step");
        }

        foreach (var synapse in fragment.Synapses)
        {
            synapses.Add(synapse);
            AddMap(
                symbolMap, module, declaration,
                SourceSymbolKind.Sequence,
                GeneratedDefinitionKind.Synapse,
                synapse.Id.Value,
                "sequence-edge");
        }
    }

    private static void LowerAction(
        ModuleContext module,
        IReadOnlyDictionary<string, ModuleContext> modules,
        ActionDeclarationSyntax declaration,
        ICollection<ActionBinding> actionBindings,
        ICollection<SymbolMapEntry> symbolMap,
        List<AuthoringDiagnostic> diagnostics)
    {
        var source = ResolveNeuron(
            module, modules, declaration.Source, declaration, diagnostics);

        var priority = 0;

        if (string.IsNullOrWhiteSpace(declaration.IntentType) ||
            string.IsNullOrWhiteSpace(declaration.Resource) ||
            (declaration.PriorityText is { } priorityText &&
             !int.TryParse(
                 priorityText,
                 NumberStyles.AllowLeadingSign,
                 CultureInfo.InvariantCulture,
                 out priority)))
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidActionDefinition,
                $"Action '{module.Name}::{declaration.Name}' is invalid.",
                module.Source,
                declaration.Span));
            return;
        }

        if (source is null)
        {
            return;
        }

        var binding = new ActionBinding(
            new ActionBindingId(FullyQualified(module.Name, declaration.Name)),
            source.Value,
            declaration.IntentType,
            new ResourceId(declaration.Resource),
            declaration.Payload,
            priority);

        actionBindings.Add(binding);

        AddMap(
            symbolMap, module, declaration,
            SourceSymbolKind.Action,
            GeneratedDefinitionKind.ActionBinding,
            binding.Id.Value,
            "action-binding");
    }
}
