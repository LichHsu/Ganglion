using System.Globalization;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Circuits;
using Ganglion.Core;

namespace Ganglion.Compiler;

public static partial class GanglionCompiler
{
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
}
