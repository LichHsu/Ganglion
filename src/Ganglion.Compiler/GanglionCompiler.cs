using System.Globalization;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Circuits;
using Ganglion.Core;

namespace Ganglion.Compiler;

public static class GanglionCompiler
{
    public const string AuthoringLanguageVersion = "1";
    public const string CompilerVersion = "1.2.0";
    public const string StandardLibraryVersion = "1";
    public const string SupportedRuntimeSemanticVersion = "0.4";

    public static CompilationResult Compile(GanglionCompilation compilation)
    {
        ArgumentNullException.ThrowIfNull(compilation);

        var diagnostics = new List<AuthoringDiagnostic>();

        ValidateTargetVersions(compilation.Options, diagnostics);
        if (HasErrors(diagnostics))
        {
            return Failure(diagnostics);
        }

        if (compilation.Sources.Count == 0)
        {
            diagnostics.Add(new AuthoringDiagnostic(
                AuthoringDiagnosticCodes.SyntaxError,
                DiagnosticSeverity.Error,
                "Compilation contains no source units.",
                string.Empty,
                new SourceSpan(0, 0)));
            return Failure(diagnostics);
        }

        var parsedUnits = compilation.Sources
            .Select(source => new ParsedUnit(source, GanglionParser.Parse(source)))
            .ToArray();

        diagnostics.AddRange(parsedUnits.SelectMany(
            static unit => unit.Syntax.Diagnostics));

        if (HasErrors(diagnostics))
        {
            return Failure(diagnostics);
        }

        var moduleContexts = BuildModuleContexts(parsedUnits, diagnostics);
        if (HasErrors(diagnostics))
        {
            return Failure(diagnostics);
        }

        DeclareSymbols(moduleContexts, diagnostics);
        if (HasErrors(diagnostics))
        {
            return Failure(diagnostics);
        }

        var neurons = new List<NeuronDefinition>();
        var synapses = new List<SynapseDefinition>();
        var sensoryBindings = new List<BooleanSensoryBinding>();
        var actionBindings = new List<ActionBinding>();
        var symbolMap = new List<SymbolMapEntry>();

        foreach (var module in moduleContexts.Values
                     .OrderBy(static module => module.Name, StringComparer.Ordinal))
        {
            LowerModule(
                module,
                moduleContexts,
                neurons,
                synapses,
                sensoryBindings,
                actionBindings,
                symbolMap,
                diagnostics);
        }

        if (HasErrors(diagnostics))
        {
            return Failure(diagnostics);
        }

        var networkVersion = CanonicalHashing.ComputeNetworkVersion(
            neurons,
            synapses,
            compilation.Options.RuntimeSemanticVersion);

        NetworkDefinition network;
        try
        {
            network = new NetworkDefinition(networkVersion, neurons, synapses);
        }
        catch (Exception exception)
            when (exception is ArgumentException or
                  ArgumentOutOfRangeException or
                  OverflowException)
        {
            diagnostics.Add(new AuthoringDiagnostic(
                CompilerDiagnosticCodes.NetworkValidationFailed,
                DiagnosticSeverity.Error,
                exception.Message,
                string.Empty,
                new SourceSpan(0, 0)));
            return Failure(diagnostics);
        }

        var orderedSensoryBindings = sensoryBindings
            .OrderBy(static binding => binding.Id.Value, StringComparer.Ordinal)
            .ToArray();
        var orderedActionBindings = actionBindings
            .OrderBy(static binding => binding.Id.Value, StringComparer.Ordinal)
            .ToArray();
        var orderedSymbolMap = symbolMap
            .OrderBy(static entry => entry.SourceSymbol, StringComparer.Ordinal)
            .ThenBy(static entry => entry.GeneratedId, StringComparer.Ordinal)
            .ThenBy(static entry => entry.Role, StringComparer.Ordinal)
            .ToArray();

        var verification = NetworkVerifier.Analyze(
            network,
            orderedActionBindings,
            orderedSymbolMap,
            compilation.Options.VerificationMode);

        diagnostics.AddRange(verification.Diagnostics);

        if (HasErrors(diagnostics))
        {
            return new CompilationResult(
                SortDiagnostics(diagnostics),
                null,
                verification.Report,
                network.Version);
        }

        var artifactVersion = CanonicalHashing.ComputeArtifactVersion(
            AuthoringLanguageVersion,
            CompilerVersion,
            compilation.Options.StandardLibraryVersion,
            compilation.Options.RuntimeSemanticVersion,
            network,
            orderedSensoryBindings,
            orderedActionBindings);

        var artifact = new CompiledGanglionArtifact(
            AuthoringLanguageVersion,
            CompilerVersion,
            compilation.Options.StandardLibraryVersion,
            compilation.Options.RuntimeSemanticVersion,
            artifactVersion,
            network,
            orderedSensoryBindings,
            orderedActionBindings,
            orderedSymbolMap);

        return new CompilationResult(
            SortDiagnostics(diagnostics),
            artifact,
            verification.Report,
            network.Version);
    }

    private static void ValidateTargetVersions(
        CompilerOptions options,
        ICollection<AuthoringDiagnostic> diagnostics)
    {
        if (!string.Equals(
                options.RuntimeSemanticVersion,
                SupportedRuntimeSemanticVersion,
                StringComparison.Ordinal))
        {
            diagnostics.Add(new AuthoringDiagnostic(
                CompilerDiagnosticCodes.UnsupportedRuntimeSemanticVersion,
                DiagnosticSeverity.Error,
                $"Unsupported runtime semantic version '{options.RuntimeSemanticVersion}'. Expected '{SupportedRuntimeSemanticVersion}'.",
                string.Empty,
                new SourceSpan(0, 0)));
        }

        if (!string.Equals(
                options.StandardLibraryVersion,
                StandardLibraryVersion,
                StringComparison.Ordinal))
        {
            diagnostics.Add(new AuthoringDiagnostic(
                CompilerDiagnosticCodes.UnsupportedStandardLibraryVersion,
                DiagnosticSeverity.Error,
                $"Unsupported standard-library version '{options.StandardLibraryVersion}'. Expected '{StandardLibraryVersion}'.",
                string.Empty,
                new SourceSpan(0, 0)));
        }
    }

    private static Dictionary<string, ModuleContext> BuildModuleContexts(
        IEnumerable<ParsedUnit> parsedUnits,
        List<AuthoringDiagnostic> diagnostics)
    {
        var result = new Dictionary<string, ModuleContext>(StringComparer.Ordinal);

        foreach (var unit in parsedUnits
                     .OrderBy(
                         static unit => unit.Syntax.Module?.Name ?? string.Empty,
                         StringComparer.Ordinal)
                     .ThenBy(
                         static unit => unit.Source.NormalizedPath,
                         StringComparer.Ordinal))
        {
            if (unit.Syntax.Module is not { } module)
            {
                continue;
            }

            if (result.ContainsKey(module.Name))
            {
                diagnostics.Add(Diagnostic(
                    CompilerDiagnosticCodes.DuplicateSymbol,
                    $"Duplicate module '{module.Name}'.",
                    unit.Source,
                    module.Span));
                continue;
            }

            result.Add(
                module.Name,
                new ModuleContext(module.Name, unit.Source, module));
        }

        return result;
    }

    private static void DeclareSymbols(
        IReadOnlyDictionary<string, ModuleContext> modules,
        List<AuthoringDiagnostic> diagnostics)
    {
        foreach (var module in modules.Values
                     .OrderBy(static module => module.Name, StringComparer.Ordinal))
        {
            foreach (var declaration in module.Syntax.Declarations)
            {
                switch (declaration)
                {
                    case PulseInputDeclarationSyntax pulse:
                        Declare(module, pulse.Name, SourceSymbolKind.ExternalPulseInput, true, pulse, diagnostics);
                        break;

                    case BooleanInputDeclarationSyntax booleanInput:
                        Declare(module, booleanInput.Name, SourceSymbolKind.BooleanInput, false, booleanInput, diagnostics);
                        Declare(module, booleanInput.TrueTargetName, SourceSymbolKind.BooleanSourceNeuron, true, booleanInput, diagnostics);
                        Declare(module, booleanInput.FalseTargetName, SourceSymbolKind.BooleanSourceNeuron, true, booleanInput, diagnostics);
                        Declare(module, booleanInput.UnknownTargetName, SourceSymbolKind.BooleanSourceNeuron, true, booleanInput, diagnostics);
                        break;

                    case AccumulatorNeuronDeclarationSyntax neuron:
                        Declare(module, neuron.Name, SourceSymbolKind.AccumulatorNeuron, true, neuron, diagnostics);
                        break;

                    case LeakyAccumulatorNeuronDeclarationSyntax neuron:
                        Declare(module, neuron.Name, SourceSymbolKind.LeakyAccumulatorNeuron, true, neuron, diagnostics);
                        break;

                    case ConnectDeclarationSyntax connect:
                        Declare(module, connect.Name, SourceSymbolKind.Connection, false, connect, diagnostics);
                        break;

                    case TimeoutDeclarationSyntax timeout:
                        Declare(module, timeout.Name, SourceSymbolKind.TemporalCircuitOutput, true, timeout, diagnostics);
                        break;

                    case WatchdogDeclarationSyntax watchdog:
                        Declare(module, watchdog.Name, SourceSymbolKind.TemporalCircuitOutput, true, watchdog, diagnostics);
                        break;

                    case DebounceDeclarationSyntax debounce:
                        Declare(module, debounce.Name, SourceSymbolKind.TemporalCircuitOutput, true, debounce, diagnostics);
                        break;

                    case LatchDeclarationSyntax latch:
                        Declare(module, latch.Name, SourceSymbolKind.LatchOutput, true, latch, diagnostics);
                        break;

                    case SequenceDeclarationSyntax sequence:
                        Declare(module, sequence.Name, SourceSymbolKind.Sequence, false, sequence, diagnostics);
                        foreach (var step in sequence.Steps)
                        {
                            Declare(module, step, SourceSymbolKind.SequenceStep, true, sequence, diagnostics);
                        }
                        break;

                    case ActionDeclarationSyntax action:
                        Declare(module, action.Name, SourceSymbolKind.Action, false, action, diagnostics);
                        break;
                }
            }
        }
    }

    private static void Declare(
        ModuleContext module,
        string name,
        SourceSymbolKind kind,
        bool isNeuron,
        DeclarationSyntax declaration,
        List<AuthoringDiagnostic> diagnostics)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.DuplicateSymbol,
                "Symbol name cannot be empty.",
                module.Source,
                declaration.Span));
            return;
        }

        if (!module.Symbols.TryAdd(
                name,
                new SymbolInfo(module.Name, name, kind, isNeuron)))
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.DuplicateSymbol,
                $"Duplicate symbol '{module.Name}::{name}'.",
                module.Source,
                declaration.Span));
        }
    }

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

    private static NeuronId? ResolveNeuron(
        ModuleContext currentModule,
        IReadOnlyDictionary<string, ModuleContext> modules,
        SymbolReferenceSyntax reference,
        DeclarationSyntax declaration,
        List<AuthoringDiagnostic> diagnostics)
    {
        var targetModuleName = reference.ModuleName ?? currentModule.Name;

        if (!modules.TryGetValue(targetModuleName, out var targetModule))
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.InvalidQualifiedReference,
                $"Unknown module '{targetModuleName}' in reference '{reference.DisplayName}'.",
                currentModule.Source,
                reference.Span));
            return null;
        }

        if (!targetModule.Symbols.TryGetValue(reference.Name, out var symbol))
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.UnknownSymbol,
                $"Unknown symbol '{reference.DisplayName}' referenced by '{currentModule.Name}::{declaration.Name}'.",
                currentModule.Source,
                reference.Span));
            return null;
        }

        if (!symbol.IsNeuron)
        {
            diagnostics.Add(Diagnostic(
                CompilerDiagnosticCodes.UnknownSymbol,
                $"Symbol '{reference.DisplayName}' is not a neuron source/target.",
                currentModule.Source,
                reference.Span));
            return null;
        }

        return NeuronIdFor(symbol.ModuleName, symbol.LocalName);
    }

    private static bool TryParseDecimal(string text, out decimal value) =>
        decimal.TryParse(
            text,
            NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out value);

    private static bool TryParseDuration(
        string text,
        bool allowZero,
        out NcsTime value)
    {
        value = NcsTime.Zero;

        var suffix =
            text.EndsWith("ns", StringComparison.Ordinal) ? "ns" :
            text.EndsWith("us", StringComparison.Ordinal) ? "us" :
            text.EndsWith("ms", StringComparison.Ordinal) ? "ms" :
            text.EndsWith("s", StringComparison.Ordinal) ? "s" :
            null;

        if (suffix is null)
        {
            return false;
        }

        var numeric = text[..^suffix.Length];

        if (!long.TryParse(
                numeric,
                NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out var integer) ||
            integer < 0 ||
            (!allowZero && integer == 0))
        {
            return false;
        }

        var multiplier = suffix switch
        {
            "ns" => 1L,
            "us" => 1_000L,
            "ms" => 1_000_000L,
            "s" => 1_000_000_000L,
            _ => throw new InvalidOperationException(),
        };

        try
        {
            value = new NcsTime(checked(integer * multiplier));
            return true;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    private static NeuronId NeuronIdFor(string moduleName, string localName) =>
        new(FullyQualified(moduleName, localName));

    private static string FullyQualified(string moduleName, string localName) =>
        $"{moduleName}::{localName}";

    private static void AddMap(
        ICollection<SymbolMapEntry> symbolMap,
        ModuleContext module,
        DeclarationSyntax declaration,
        SourceSymbolKind sourceKind,
        GeneratedDefinitionKind generatedKind,
        string generatedId,
        string role)
    {
        symbolMap.Add(new SymbolMapEntry(
            FullyQualified(module.Name, declaration.Name),
            sourceKind,
            module.Source.NormalizedPath,
            declaration.Span,
            generatedKind,
            generatedId,
            role));
    }

    private static AuthoringDiagnostic Diagnostic(
        string code,
        string message,
        SourceText source,
        SourceSpan span) =>
        new(
            code,
            DiagnosticSeverity.Error,
            message,
            source.NormalizedPath,
            span);

    private static bool HasErrors(IEnumerable<AuthoringDiagnostic> diagnostics) =>
        diagnostics.Any(static diagnostic =>
            diagnostic.Severity == DiagnosticSeverity.Error);

    private static CompilationResult Failure(
        IEnumerable<AuthoringDiagnostic> diagnostics) =>
        new(SortDiagnostics(diagnostics), null);

    private static AuthoringDiagnostic[] SortDiagnostics(
        IEnumerable<AuthoringDiagnostic> diagnostics) =>
        diagnostics
            .OrderBy(
                static diagnostic => diagnostic,
                AuthoringDiagnostic.DeterministicComparer)
            .ToArray();

    private sealed record ParsedUnit(
        SourceText Source,
        CompilationUnitSyntax Syntax);

    private sealed class ModuleContext
    {
        public ModuleContext(
            string name,
            SourceText source,
            ModuleSyntax syntax)
        {
            Name = name;
            Source = source;
            Syntax = syntax;
        }

        public string Name { get; }
        public SourceText Source { get; }
        public ModuleSyntax Syntax { get; }
        public Dictionary<string, SymbolInfo> Symbols { get; } =
            new(StringComparer.Ordinal);
    }

    private sealed record SymbolInfo(
        string ModuleName,
        string LocalName,
        SourceSymbolKind Kind,
        bool IsNeuron);
}
