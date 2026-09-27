using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Ganglion.Authoring;
using Ganglion.Equipment;

namespace Ganglion.Compiler;

public sealed record EquipmentSemanticCompilationResult(
    IReadOnlyList<AuthoringDiagnostic> Diagnostics,
    EquipmentDefinition? Definition,
    EquipmentDefinitionVersion? DefinitionVersion,
    IReadOnlyList<ProcedureDefinition>? Procedures = null)
{
    public bool Success =>
        Definition is not null &&
        DefinitionVersion is not null &&
        Diagnostics.All(static diagnostic =>
            diagnostic.Severity != DiagnosticSeverity.Error);
}

public static partial class GanglionCompiler
{
    public static EquipmentSemanticCompilationResult CompileEquipmentSemantics(
        GanglionCompilation compilation)
    {
        ArgumentNullException.ThrowIfNull(compilation);

        var diagnostics =
            new List<AuthoringDiagnostic>();

        if (compilation.Sources.Count == 0)
        {
            diagnostics.Add(new AuthoringDiagnostic(
                AuthoringDiagnosticCodes.SyntaxError,
                DiagnosticSeverity.Error,
                "Compilation contains no source units.",
                string.Empty,
                new SourceSpan(0, 0)));

            return EquipmentSemanticFailure(
                diagnostics);
        }

        var units =
            compilation.Sources
                .Select(source =>
                    new EquipmentParsedUnit(
                        source,
                        GanglionParser.Parse(
                            source)))
                .OrderBy(static unit =>
                    unit.Source.NormalizedPath,
                    StringComparer.Ordinal)
                .ToArray();

        diagnostics.AddRange(
            units.SelectMany(static unit =>
                unit.Syntax.Diagnostics));

        foreach (var unit in units)
        {
            if (unit.Syntax.LanguageVersion == 2)
            {
                continue;
            }

            diagnostics.Add(new AuthoringDiagnostic(
                AuthoringDiagnosticCodes.UnsupportedLanguageVersion,
                DiagnosticSeverity.Error,
                $"Equipment semantic compilation requires Ganglion authoring language version '2', got '{unit.Syntax.LanguageVersion}'.",
                unit.Source.NormalizedPath,
                new SourceSpan(0, 0)));
        }

        if (HasErrors(diagnostics))
        {
            return EquipmentSemanticFailure(
                diagnostics);
        }

        var equipmentUnits =
            units
                .Where(static unit =>
                    unit.Syntax.Equipment is not null)
                .ToArray();

        if (equipmentUnits.Length != 1)
        {
            foreach (var unit in equipmentUnits.Skip(1))
            {
                diagnostics.Add(new AuthoringDiagnostic(
                    CompilerDiagnosticCodes.DuplicateEquipmentDefinition,
                    DiagnosticSeverity.Error,
                    "M21 Equipment semantic compilation accepts exactly one equipment definition.",
                    unit.Source.NormalizedPath,
                    unit.Syntax.Equipment!.Span));
            }

            if (equipmentUnits.Length == 0)
            {
                diagnostics.Add(new AuthoringDiagnostic(
                    CompilerDiagnosticCodes.DuplicateEquipmentDefinition,
                    DiagnosticSeverity.Error,
                    "M21 Equipment semantic compilation requires exactly one equipment definition.",
                    string.Empty,
                    new SourceSpan(0, 0)));
            }

            return EquipmentSemanticFailure(
                diagnostics);
        }

        var selectedUnit = equipmentUnits[0];
        var syntax = selectedUnit.Syntax.Equipment!;

        var definition =
            BindEquipmentDefinition(
                selectedUnit.Source,
                syntax,
                diagnostics);

        if (definition is null ||
            HasErrors(diagnostics))
        {
            return EquipmentSemanticFailure(
                diagnostics);
        }

        var procedures =
            BindProcedureDefinitions(
                selectedUnit.Source,
                syntax,
                diagnostics);

        if (HasErrors(diagnostics))
        {
            return EquipmentSemanticFailure(
                diagnostics);
        }

        var version =
            procedures.Count == 0
                ? CanonicalHashing.ComputeEquipmentDefinitionVersion(
                    definition)
                : CanonicalHashing
                    .ComputeProcedureEquipmentDefinitionVersion(
                        definition,
                        procedures);

        return new EquipmentSemanticCompilationResult(
            SortDiagnostics(diagnostics),
            definition,
            version,
            procedures);
    }

    private static EquipmentDefinition? BindEquipmentDefinition(
        SourceText source,
        EquipmentSyntax syntax,
        List<AuthoringDiagnostic> diagnostics)
    {
        var roles =
            new Dictionary<string, EquipmentRoleDeclarationSyntax>(
                StringComparer.Ordinal);
        var observations =
            new Dictionary<string, EquipmentObservationDeclarationSyntax>(
                StringComparer.Ordinal);
        var conditions =
            new Dictionary<string, EquipmentConditionDeclarationSyntax>(
                StringComparer.Ordinal);
        var operations =
            new Dictionary<string, EquipmentOperationDeclarationSyntax>(
                StringComparer.Ordinal);

        foreach (var declaration in syntax.Declarations)
        {
            switch (declaration)
            {
                case EquipmentRoleDeclarationSyntax role:
                    DeclareEquipmentSubject(
                        roles,
                        role,
                        source,
                        syntax.Name,
                        diagnostics);
                    break;

                case EquipmentObservationDeclarationSyntax observation:
                    DeclareEquipmentSubject(
                        observations,
                        observation,
                        source,
                        syntax.Name,
                        diagnostics);
                    break;

                case EquipmentConditionDeclarationSyntax condition:
                    DeclareEquipmentSubject(
                        conditions,
                        condition,
                        source,
                        syntax.Name,
                        diagnostics);
                    break;

                case EquipmentOperationDeclarationSyntax operation:
                    DeclareEquipmentSubject(
                        operations,
                        operation,
                        source,
                        syntax.Name,
                        diagnostics);
                    break;
            }
        }

        if (HasErrors(diagnostics))
        {
            return null;
        }

        var boundRoles =
            roles.Values
                .OrderBy(static role =>
                    role.Name,
                    StringComparer.Ordinal)
                .Select(role =>
                    new EquipmentRole(
                        RoleId(
                            syntax.Name,
                            role.Name)))
                .ToArray();

        var boundObservations =
            new List<Observation>();

        foreach (var observation in observations.Values
                     .OrderBy(static observation =>
                         observation.Name,
                         StringComparer.Ordinal))
        {
            if (!roles.ContainsKey(
                    observation.RoleName))
            {
                diagnostics.Add(new AuthoringDiagnostic(
                    CompilerDiagnosticCodes.UnknownEquipmentRole,
                    DiagnosticSeverity.Error,
                    $"Observation '{syntax.Name}::{observation.Name}' references unknown role '{observation.RoleName}'.",
                    source.NormalizedPath,
                    observation.Span));
                continue;
            }

            boundObservations.Add(
                new Observation(
                    ObservationId(
                        syntax.Name,
                        observation.Name),
                    RoleId(
                        syntax.Name,
                        observation.RoleName),
                    observation.Mode ==
                    EquipmentObservationModeSyntax.Level
                        ? ObservationSemantics.Level
                        : ObservationSemantics.Edge));
        }

        var boundConditions =
            new List<Condition>();

        foreach (var condition in conditions.Values
                     .OrderBy(static condition =>
                         condition.Name,
                         StringComparer.Ordinal))
        {
            if (!observations.ContainsKey(
                    condition.ObservationName))
            {
                diagnostics.Add(new AuthoringDiagnostic(
                    CompilerDiagnosticCodes.UnknownEquipmentObservation,
                    DiagnosticSeverity.Error,
                    $"Condition '{syntax.Name}::{condition.Name}' references unknown observation '{condition.ObservationName}'.",
                    source.NormalizedPath,
                    condition.Span));
                continue;
            }

            boundConditions.Add(
                new Condition(
                    ConditionId(
                        syntax.Name,
                        condition.Name),
                    ObservationId(
                        syntax.Name,
                        condition.ObservationName)));
        }

        var boundOperations =
            new List<Operation>();

        foreach (var operation in operations.Values
                     .OrderBy(static operation =>
                         operation.Name,
                         StringComparer.Ordinal))
        {
            if (!roles.ContainsKey(
                    operation.RoleName))
            {
                diagnostics.Add(new AuthoringDiagnostic(
                    CompilerDiagnosticCodes.UnknownEquipmentRole,
                    DiagnosticSeverity.Error,
                    $"Operation '{syntax.Name}::{operation.Name}' references unknown role '{operation.RoleName}'.",
                    source.NormalizedPath,
                    operation.Span));
                continue;
            }

            var priority = 0;

            if (string.IsNullOrWhiteSpace(
                    operation.IntentType) ||
                string.IsNullOrWhiteSpace(
                    operation.Resource) ||
                (operation.PriorityText is { } priorityText &&
                 !int.TryParse(
                     priorityText,
                     NumberStyles.AllowLeadingSign,
                     CultureInfo.InvariantCulture,
                     out priority)))
            {
                diagnostics.Add(new AuthoringDiagnostic(
                    CompilerDiagnosticCodes.InvalidEquipmentOperation,
                    DiagnosticSeverity.Error,
                    $"Operation '{syntax.Name}::{operation.Name}' is invalid.",
                    source.NormalizedPath,
                    operation.Span));
                continue;
            }

            boundOperations.Add(
                new Operation(
                    OperationId(
                        syntax.Name,
                        operation.Name),
                    RoleId(
                        syntax.Name,
                        operation.RoleName),
                    operation.IntentType,
                    operation.Resource,
                    operation.Payload,
                    priority));
        }

        if (HasErrors(diagnostics))
        {
            return null;
        }

        var equipmentRef =
            EquipmentSubjectRef.ForEquipment(
                syntax.Name);

        var relations =
            new List<EquipmentRelation>();

        foreach (var role in boundRoles)
        {
            relations.Add(
                new EquipmentRelation(
                    equipmentRef,
                    EquipmentRelationKind.Contains,
                    EquipmentSubjectRef.From(
                        role.Id)));
        }

        foreach (var observation in boundObservations)
        {
            relations.Add(
                new EquipmentRelation(
                    equipmentRef,
                    EquipmentRelationKind.Contains,
                    EquipmentSubjectRef.From(
                        observation.Id)));

            relations.Add(
                new EquipmentRelation(
                    EquipmentSubjectRef.From(
                        observation.RoleId),
                    EquipmentRelationKind.Observes,
                    EquipmentSubjectRef.From(
                        observation.Id)));
        }

        foreach (var condition in boundConditions)
        {
            relations.Add(
                new EquipmentRelation(
                    equipmentRef,
                    EquipmentRelationKind.Contains,
                    EquipmentSubjectRef.From(
                        condition.Id)));

            relations.Add(
                new EquipmentRelation(
                    EquipmentSubjectRef.From(
                        condition.Id),
                    EquipmentRelationKind.DerivesFrom,
                    EquipmentSubjectRef.From(
                        condition.SourceObservationId)));
        }

        foreach (var operation in boundOperations)
        {
            relations.Add(
                new EquipmentRelation(
                    equipmentRef,
                    EquipmentRelationKind.Contains,
                    EquipmentSubjectRef.From(
                        operation.Id)));

            relations.Add(
                new EquipmentRelation(
                    EquipmentSubjectRef.From(
                        operation.Id),
                    EquipmentRelationKind.Targets,
                    EquipmentSubjectRef.From(
                        operation.TargetRoleId)));
        }

        return new EquipmentDefinition(
            syntax.Name,
            boundRoles,
            boundObservations,
            boundConditions,
            boundOperations,
            relations
                .OrderBy(static relation =>
                    relation.Source.Kind)
                .ThenBy(static relation =>
                    relation.Source.Value,
                    StringComparer.Ordinal)
                .ThenBy(static relation =>
                    relation.Kind)
                .ThenBy(static relation =>
                    relation.Target.Kind)
                .ThenBy(static relation =>
                    relation.Target.Value,
                    StringComparer.Ordinal));
    }

    private static IReadOnlyList<ProcedureDefinition> BindProcedureDefinitions(
        SourceText source,
        EquipmentSyntax syntax,
        List<AuthoringDiagnostic> diagnostics)
    {
        var procedures =
            new Dictionary<string, EquipmentProcedureDeclarationSyntax>(
                StringComparer.Ordinal);

        var operationNames =
            syntax.Declarations
                .OfType<EquipmentOperationDeclarationSyntax>()
                .Select(static item => item.Name)
                .ToHashSet(StringComparer.Ordinal);

        var conditionNames =
            syntax.Declarations
                .OfType<EquipmentConditionDeclarationSyntax>()
                .Select(static item => item.Name)
                .ToHashSet(StringComparer.Ordinal);

        foreach (var procedure in
                 syntax.Declarations
                     .OfType<EquipmentProcedureDeclarationSyntax>())
        {
            if (!procedures.TryAdd(
                    procedure.Name,
                    procedure))
            {
                diagnostics.Add(
                    new AuthoringDiagnostic(
                        CompilerDiagnosticCodes.DuplicateProcedureDefinition,
                        DiagnosticSeverity.Error,
                        $"Duplicate Procedure '{syntax.Name}::{procedure.Name}'.",
                        source.NormalizedPath,
                        procedure.Span));
            }
        }

        var result =
            new List<ProcedureDefinition>();

        foreach (var procedure in
                 procedures.Values
                     .OrderBy(
                         static item => item.Name,
                         StringComparer.Ordinal))
        {
            var steps =
                new List<ProcedureStep>();

            var valid = true;

            foreach (var step in procedure.Steps)
            {
                switch (step)
                {
                    case ProcedureInvokeStepSyntax invoke:
                        if (!operationNames.Contains(
                                invoke.OperationName))
                        {
                            diagnostics.Add(
                                new AuthoringDiagnostic(
                                    CompilerDiagnosticCodes.UnknownProcedureOperation,
                                    DiagnosticSeverity.Error,
                                    $"Procedure '{syntax.Name}::{procedure.Name}' references unknown Operation '{invoke.OperationName}'.",
                                    source.NormalizedPath,
                                    invoke.Span));
                            valid = false;
                            continue;
                        }

                        steps.Add(
                            new InvokeOperationStep(
                                OperationId(
                                    syntax.Name,
                                    invoke.OperationName)));
                        break;

                    case ProcedureAwaitStepSyntax awaitStep:
                        if (!conditionNames.Contains(
                                awaitStep.ConditionName))
                        {
                            diagnostics.Add(
                                new AuthoringDiagnostic(
                                    CompilerDiagnosticCodes.UnknownProcedureCondition,
                                    DiagnosticSeverity.Error,
                                    $"Procedure '{syntax.Name}::{procedure.Name}' references unknown Condition '{awaitStep.ConditionName}'.",
                                    source.NormalizedPath,
                                    awaitStep.Span));
                            valid = false;
                            continue;
                        }

                        steps.Add(
                            new AwaitConditionStep(
                                ConditionId(
                                    syntax.Name,
                                    awaitStep.ConditionName)));
                        break;

                    case ProcedureAwaitWithinStepSyntax bounded:
                        if (!conditionNames.Contains(
                                bounded.ConditionName))
                        {
                            diagnostics.Add(
                                new AuthoringDiagnostic(
                                    CompilerDiagnosticCodes.UnknownProcedureCondition,
                                    DiagnosticSeverity.Error,
                                    $"Procedure '{syntax.Name}::{procedure.Name}' references unknown Condition '{bounded.ConditionName}'.",
                                    source.NormalizedPath,
                                    bounded.Span));
                            valid = false;
                            continue;
                        }

                        if (!long.TryParse(
                                bounded.MaxLogicalNanosecondsText,
                                NumberStyles.None,
                                CultureInfo.InvariantCulture,
                                out var duration))
                        {
                            diagnostics.Add(
                                new AuthoringDiagnostic(
                                    CompilerDiagnosticCodes.InvalidProcedureDefinition,
                                    DiagnosticSeverity.Error,
                                    $"Procedure '{syntax.Name}::{procedure.Name}' has invalid bounded-await duration '{bounded.MaxLogicalNanosecondsText}'.",
                                    source.NormalizedPath,
                                    bounded.Span));
                            valid = false;
                            continue;
                        }

                        steps.Add(
                            new AwaitConditionWithinStep(
                                ConditionId(
                                    syntax.Name,
                                    bounded.ConditionName),
                                duration));
                        break;

                    case ProcedureCompleteStepSyntax:
                        steps.Add(
                            new CompleteProcedureStep());
                        break;

                    case ProcedureFailStepSyntax fail:
                        steps.Add(
                            new FailProcedureStep(
                                fail.Reason));
                        break;
                }
            }

            if (!valid)
            {
                continue;
            }

            try
            {
                result.Add(
                    new ProcedureDefinition(
                        new ProcedureDefinitionId(
                            EquipmentQualifiedName(
                                syntax.Name,
                                procedure.Name)),
                        steps));
            }
            catch (ArgumentException exception)
            {
                diagnostics.Add(
                    new AuthoringDiagnostic(
                        CompilerDiagnosticCodes.InvalidProcedureDefinition,
                        DiagnosticSeverity.Error,
                        $"Procedure '{syntax.Name}::{procedure.Name}' is invalid: {exception.Message}",
                        source.NormalizedPath,
                        procedure.Span));
            }
        }

        return result;
    }

    private static void DeclareEquipmentSubject<TDeclaration>(
        IDictionary<string, TDeclaration> declarations,
        TDeclaration declaration,
        SourceText source,
        string equipmentName,
        ICollection<AuthoringDiagnostic> diagnostics)
        where TDeclaration : EquipmentDeclarationSyntax
    {
        if (declarations.TryAdd(
                declaration.Name,
                declaration))
        {
            return;
        }

        diagnostics.Add(new AuthoringDiagnostic(
            CompilerDiagnosticCodes.DuplicateEquipmentSubject,
            DiagnosticSeverity.Error,
            $"Duplicate equipment subject '{equipmentName}::{declaration.Name}'.",
            source.NormalizedPath,
            declaration.Span));
    }

    private static EquipmentRoleId RoleId(
        string equipmentName,
        string localName) =>
        new(
            EquipmentQualifiedName(
                equipmentName,
                localName));

    private static ObservationId ObservationId(
        string equipmentName,
        string localName) =>
        new(
            EquipmentQualifiedName(
                equipmentName,
                localName));

    private static ConditionId ConditionId(
        string equipmentName,
        string localName) =>
        new(
            EquipmentQualifiedName(
                equipmentName,
                localName));

    private static OperationId OperationId(
        string equipmentName,
        string localName) =>
        new(
            EquipmentQualifiedName(
                equipmentName,
                localName));

    private static string EquipmentQualifiedName(
        string equipmentName,
        string localName) =>
        $"{equipmentName}::{localName}";

    private static EquipmentDefinitionVersion ComputeEquipmentDefinitionVersion(
        EquipmentDefinition definition)
    {
        using var stream =
            new MemoryStream();

        using (var writer =
               new Utf8JsonWriter(
                   stream,
                   new JsonWriterOptions
                   {
                       Indented = false,
                       SkipValidation = false,
                   }))
        {
            writer.WriteStartObject();
            writer.WriteString(
                "name",
                definition.Name);

            writer.WritePropertyName(
                "roles");
            writer.WriteStartArray();
            foreach (var role in definition.Roles
                         .OrderBy(static role =>
                             role.Id.Value,
                             StringComparer.Ordinal))
            {
                writer.WriteStringValue(
                    role.Id.Value);
            }
            writer.WriteEndArray();

            writer.WritePropertyName(
                "observations");
            writer.WriteStartArray();
            foreach (var observation in definition.Observations
                         .OrderBy(static observation =>
                             observation.Id.Value,
                             StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString(
                    "id",
                    observation.Id.Value);
                writer.WriteString(
                    "role",
                    observation.RoleId.Value);
                writer.WriteString(
                    "semantics",
                    observation.Semantics.ToString());
                writer.WriteEndObject();
            }
            writer.WriteEndArray();

            writer.WritePropertyName(
                "conditions");
            writer.WriteStartArray();
            foreach (var condition in definition.Conditions
                         .OrderBy(static condition =>
                             condition.Id.Value,
                             StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString(
                    "id",
                    condition.Id.Value);
                writer.WriteString(
                    "sourceObservation",
                    condition.SourceObservationId.Value);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();

            writer.WritePropertyName(
                "operations");
            writer.WriteStartArray();
            foreach (var operation in definition.Operations
                         .OrderBy(static operation =>
                             operation.Id.Value,
                             StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString(
                    "id",
                    operation.Id.Value);
                writer.WriteString(
                    "targetRole",
                    operation.TargetRoleId.Value);
                writer.WriteString(
                    "intentType",
                    operation.IntentType);
                writer.WriteString(
                    "resource",
                    operation.Resource);
                writer.WriteString(
                    "payload",
                    operation.Payload);
                writer.WriteNumber(
                    "priority",
                    operation.Priority);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();

            writer.WritePropertyName(
                "relations");
            writer.WriteStartArray();
            foreach (var relation in definition.Relations
                         .OrderBy(static relation =>
                             relation.Source.Kind)
                         .ThenBy(static relation =>
                             relation.Source.Value,
                             StringComparer.Ordinal)
                         .ThenBy(static relation =>
                             relation.Kind)
                         .ThenBy(static relation =>
                             relation.Target.Kind)
                         .ThenBy(static relation =>
                             relation.Target.Value,
                             StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString(
                    "sourceKind",
                    relation.Source.Kind.ToString());
                writer.WriteString(
                    "source",
                    relation.Source.Value);
                writer.WriteString(
                    "kind",
                    relation.Kind.ToString());
                writer.WriteString(
                    "targetKind",
                    relation.Target.Kind.ToString());
                writer.WriteString(
                    "target",
                    relation.Target.Value);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();

            writer.WriteEndObject();
            writer.Flush();
        }

        var hash =
            SHA256.HashData(
                stream.ToArray());

        return new EquipmentDefinitionVersion(
            "sha256:" +
            Convert.ToHexString(
                    hash)
                .ToLowerInvariant());
    }

    private static EquipmentSemanticCompilationResult EquipmentSemanticFailure(
        IEnumerable<AuthoringDiagnostic> diagnostics) =>
        new(
            SortDiagnostics(
                diagnostics),
            null,
            null);

    private sealed record EquipmentParsedUnit(
        SourceText Source,
        CompilationUnitSyntax Syntax);
}
