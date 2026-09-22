using System.Globalization;
using Ganglion.Adapters;
using Ganglion.Authoring;
using Ganglion.Circuits;
using Ganglion.Core;

namespace Ganglion.Compiler;

public static partial class GanglionCompiler
{
    public const string AuthoringLanguageVersion = "1";
    public const string EquipmentAuthoringLanguageVersion = "2";
    public const string CompilerVersion = "1.2.0";
    public const string EquipmentCompilerVersion = "1.3.0";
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

        foreach (var unit in parsedUnits
                     .Where(static unit =>
                         unit.Syntax.LanguageVersion != 1))
        {
            if (unit.Syntax.Diagnostics.Any(static diagnostic =>
                    diagnostic.Code ==
                    AuthoringDiagnosticCodes.UnsupportedLanguageVersion))
            {
                continue;
            }

            diagnostics.Add(new AuthoringDiagnostic(
                AuthoringDiagnosticCodes.UnsupportedLanguageVersion,
                DiagnosticSeverity.Error,
                $"Compiler {CompilerVersion} does not compile Ganglion authoring language version '{unit.Syntax.LanguageVersion}'.",
                unit.Source.NormalizedPath,
                new SourceSpan(0, 0)));
        }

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
