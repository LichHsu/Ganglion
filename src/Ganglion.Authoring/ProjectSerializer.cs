using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Ganglion.Authoring;

public static class GanglionProjectSerializer
{
    public static string Serialize(
        GanglionProjectSyntax project)
    {
        ArgumentNullException.ThrowIfNull(project);

        if (project.ProjectFormatVersion !=
            GanglionProjectParser.SupportedProjectFormatVersion)
        {
            throw new InvalidDataException(
                $"Unsupported Ganglion Project Document format version '{project.ProjectFormatVersion}'.");
        }

        var equipment =
            project.Equipment ??
            throw new InvalidDataException(
                "Ganglion Project requires one Equipment section.");

        var builder =
            new StringBuilder();

        builder.Append(
            "ganglion project ")
            .Append(
                project.ProjectFormatVersion
                    .ToString(
                        CultureInfo.InvariantCulture))
            .AppendLine(";")
            .AppendLine();

        WriteEquipment(
            builder,
            equipment);

        if (project.Deployment is
            { } deployment)
        {
            builder.AppendLine();
            WriteDeployment(
                builder,
                deployment);
        }

        if (project.Analysis is
            { } analysis)
        {
            builder.AppendLine();
            WriteAnalysis(
                builder,
                analysis);
        }

        return builder.ToString()
            .Replace(
                "\r\n",
                "\n",
                StringComparison.Ordinal);
    }

    private static void WriteEquipment(
        StringBuilder builder,
        EquipmentSyntax equipment)
    {
        builder.Append("equipment ")
            .Append(equipment.Name)
            .AppendLine(" {");

        foreach (var declaration in
                 equipment.Declarations
                     .OrderBy(
                         static item =>
                             DeclarationOrder(
                                 item))
                     .ThenBy(
                         static item =>
                             item.Name,
                         StringComparer.Ordinal))
        {
            switch (declaration)
            {
                case EquipmentRoleDeclarationSyntax role:
                    builder.Append("    role ")
                        .Append(role.Name)
                        .AppendLine(";");
                    break;

                case EquipmentObservationDeclarationSyntax
                    observation:
                    builder.Append("    observation ")
                        .Append(
                            observation.Mode ==
                            EquipmentObservationModeSyntax.Edge
                                ? "edge"
                                : "level")
                        .Append(' ')
                        .Append(observation.Name)
                        .Append(" on ")
                        .Append(observation.RoleName)
                        .AppendLine(";");
                    break;

                case EquipmentConditionDeclarationSyntax
                    condition:
                    builder.Append("    condition ")
                        .Append(condition.Name)
                        .Append(" from ")
                        .Append(condition.ObservationName)
                        .AppendLine(";");
                    break;

                case EquipmentOperationDeclarationSyntax
                    operation:
                    builder.Append("    operation ")
                        .Append(operation.Name)
                        .Append(" on ")
                        .Append(operation.RoleName)
                        .AppendLine()
                        .Append("        intent ")
                        .Append(Quote(operation.IntentType))
                        .AppendLine()
                        .Append("        resource ")
                        .Append(Quote(operation.Resource))
                        .AppendLine()
                        .Append("        payload ")
                        .Append(Quote(operation.Payload))
                        .AppendLine()
                        .Append("        priority ")
                        .Append(
                            operation.PriorityText ??
                            "0")
                        .AppendLine(";");
                    break;

                case EquipmentProcedureDeclarationSyntax
                    procedure:
                    builder.Append("    procedure ")
                        .Append(procedure.Name)
                        .AppendLine(" {");

                    foreach (var step in procedure.Steps)
                    {
                        builder.Append("        ");

                        switch (step)
                        {
                            case ProcedureInvokeStepSyntax invoke:
                                builder.Append("invoke ")
                                    .Append(invoke.OperationName);
                                break;

                            case ProcedureAwaitStepSyntax awaitStep:
                                builder.Append("await ")
                                    .Append(awaitStep.ConditionName);
                                break;

                            case ProcedureAwaitWithinStepSyntax bounded:
                                builder.Append("await within ")
                                    .Append(bounded.MaxLogicalNanosecondsText)
                                    .Append(' ')
                                    .Append(bounded.ConditionName);
                                break;

                            case ProcedureCompleteStepSyntax:
                                builder.Append("complete");
                                break;

                            case ProcedureFailStepSyntax fail:
                                builder.Append("fail ")
                                    .Append(Quote(fail.Reason));
                                break;

                            default:
                                throw new InvalidDataException(
                                    $"Unsupported Procedure step type '{step.GetType().Name}'.");
                        }

                        builder.AppendLine(";");
                    }

                    builder.AppendLine("    }");
                    break;

                default:
                    throw new InvalidDataException(
                        $"Unsupported Equipment declaration type '{declaration.GetType().Name}'.");
            }
        }

        builder.AppendLine("}");
    }

    private static void WriteDeployment(
        StringBuilder builder,
        ProjectDeploymentSyntax deployment)
    {
        builder.AppendLine("deployment {")
            .Append("    vendor ")
            .Append(Quote(deployment.VendorAdapterId))
            .AppendLine(";");

        foreach (var observation in
                 deployment.Observations
                     .OrderBy(
                         static item =>
                             item.ObservationName,
                         StringComparer.Ordinal)
                     .ThenBy(
                         static item =>
                             item.SignalId,
                         StringComparer.Ordinal))
        {
            builder.AppendLine()
                .Append("    observation ")
                .Append(observation.ObservationName)
                .Append(" -> ")
                .Append(Quote(observation.SignalId))
                .AppendLine(" {")
                .Append("        initial ")
                .Append(
                    observation.InitialValue
                        ? "true"
                        : "false")
                .AppendLine(";")
                .Append("        quality ")
                .Append(observation.InitialQuality)
                .AppendLine(";");

            if (observation.InitialCorrelationSequence is
                { } correlation)
            {
                builder.Append("        correlation ")
                    .Append(
                        correlation.ToString(
                            CultureInfo.InvariantCulture))
                    .AppendLine(";");
            }

            builder.AppendLine("    }");
        }

        if (deployment.Safety is
            { } safety)
        {
            builder.AppendLine();
            WriteSafety(
                builder,
                safety);
        }

        if (deployment.Local is
            { } local)
        {
            builder.AppendLine();
            WriteLocal(
                builder,
                local);
        }

        builder.AppendLine("}");
    }

    private static void WriteSafety(
        StringBuilder builder,
        ProjectSafetySyntax safety)
    {
        builder.Append("    safety ")
            .Append(Quote(safety.PolicyVersion))
            .AppendLine(" {");

        foreach (var fact in
                 safety.RequiredTrueFacts
                     .OrderBy(
                         static value =>
                             value,
                         StringComparer.Ordinal))
        {
            builder.Append("        require ")
                .Append(Quote(fact))
                .AppendLine(";");
        }

        if (safety.Context is
            { } context)
        {
            if (safety.RequiredTrueFacts.Count !=
                0)
            {
                builder.AppendLine();
            }

            builder.Append("        context ")
                .Append(Quote(context.ContextVersion))
                .AppendLine(" {")
                .Append("            observed_at ")
                .Append(
                    context.ObservedAtNanoseconds
                        .ToString(
                            CultureInfo.InvariantCulture))
                .AppendLine(";")
                .Append("            valid_until ")
                .Append(
                    context.ValidUntilNanoseconds
                        .ToString(
                            CultureInfo.InvariantCulture))
                .AppendLine(";")
                .Append("            mode ")
                .Append(Quote(context.OperatingMode))
                .AppendLine(";");

            foreach (var fact in
                     context.Facts.OrderBy(
                         static item =>
                             item.Key,
                         StringComparer.Ordinal))
            {
                builder.Append("            fact ")
                    .Append(Quote(fact.Key))
                    .Append(' ')
                    .Append(
                        fact.Value
                            ? "true"
                            : "false")
                    .AppendLine(";");
            }

            builder.AppendLine("        }");
        }

        builder.AppendLine("    }");
    }

    private static void WriteLocal(
        StringBuilder builder,
        ProjectLocalHostSyntax local)
    {
        builder.AppendLine("    local {")
            .Append("        connection_generation ")
            .Append(
                local.ConnectionGeneration
                    .ToString(
                        CultureInfo.InvariantCulture))
            .AppendLine(";")
            .Append("        initial_logical_time ")
            .Append(
                local.InitialLogicalTimeNanoseconds
                    .ToString(
                        CultureInfo.InvariantCulture))
            .AppendLine(";")
            .Append("        max_steps ")
            .Append(
                local.MaxTimestampStepsPerRun
                    .ToString(
                        CultureInfo.InvariantCulture))
            .AppendLine(";")
            .Append("        pipe ")
            .Append(Quote(local.ControlPipeName))
            .AppendLine(";")
            .AppendLine("    }");
    }

    private static void WriteAnalysis(
        StringBuilder builder,
        ProjectAnalysisSyntax analysis)
    {
        builder.Append("analysis ")
            .Append(
                analysis.SourceVersion.ToString(
                    CultureInfo.InvariantCulture))
            .Append(' ')
            .Append(Quote(analysis.ProfileId))
            .AppendLine(" {");

        var rules =
            analysis.Rules
                .OrderBy(
                    static rule =>
                        rule.Id,
                    StringComparer.Ordinal)
                .ToArray();

        for (var index = 0;
             index < rules.Length;
             index++)
        {
            if (index != 0)
            {
                builder.AppendLine();
            }

            WriteAnalysisRule(
                builder,
                rules[index]);
        }

        builder.AppendLine("}");
    }

    private static void WriteAnalysisRule(
        StringBuilder builder,
        ProjectAnalysisRuleSyntax rule)
    {
        builder.Append("    rule ")
            .Append(Quote(rule.Id))
            .Append(' ')
            .Append(rule.Kind)
            .AppendLine(" {");

        WriteMatch(builder, "match", rule.Match);
        WriteMatch(builder, "prerequisite", rule.Prerequisite);
        WriteMatch(builder, "target", rule.Target);
        WriteMatch(builder, "trigger", rule.Trigger);
        WriteMatch(builder, "begin", rule.Begin);
        WriteMatch(builder, "end", rule.End);

        if (rule.CorrelateBy is
            { } correlateBy)
        {
            builder.Append("        correlate_by ");

            for (var index = 0;
                 index < correlateBy.Count;
                 index++)
            {
                if (index != 0)
                {
                    builder.Append(", ");
                }

                builder.Append(
                    Quote(
                        correlateBy[index]));
            }

            builder.AppendLine(";");
        }

        WriteOptionalInt(builder, "minimum", rule.Minimum);
        WriteOptionalInt(builder, "maximum_count", rule.MaximumCount);

        if (rule.MaxLogicalNanoseconds is
            { } maxLogicalNanoseconds)
        {
            builder.Append(
                    "        max_logical_nanoseconds ")
                .Append(
                    maxLogicalNanoseconds
                        .ToString(
                            CultureInfo.InvariantCulture))
                .AppendLine(";");
        }

        WriteOptionalInt(builder, "maximum_open", rule.MaximumOpen);

        builder.AppendLine("    }");
    }

    private static void WriteMatch(
        StringBuilder builder,
        string name,
        ProjectAnalysisMatchSyntax? match)
    {
        if (match is null)
        {
            return;
        }

        builder.Append("        ")
            .Append(name)
            .Append(' ')
            .Append(match.RecordType)
            .AppendLine(" {");

        foreach (var attribute in
                 match.Attributes.OrderBy(
                     static item =>
                         item.Key,
                     StringComparer.Ordinal))
        {
            builder.Append("            attribute ")
                .Append(Quote(attribute.Key))
                .Append(' ')
                .Append(Quote(attribute.Value))
                .AppendLine(";");
        }

        builder.AppendLine("        }");
    }

    private static void WriteOptionalInt(
        StringBuilder builder,
        string name,
        int? value)
    {
        if (value is null)
        {
            return;
        }

        builder.Append("        ")
            .Append(name)
            .Append(' ')
            .Append(
                value.Value.ToString(
                    CultureInfo.InvariantCulture))
            .AppendLine(";");
    }

    private static int DeclarationOrder(
        EquipmentDeclarationSyntax declaration) =>
        declaration switch
        {
            EquipmentRoleDeclarationSyntax =>
                0,
            EquipmentObservationDeclarationSyntax =>
                1,
            EquipmentConditionDeclarationSyntax =>
                2,
            EquipmentOperationDeclarationSyntax =>
                3,
            EquipmentProcedureDeclarationSyntax =>
                4,
            _ =>
                5,
        };

    private static string Quote(
        string value) =>
        JsonSerializer.Serialize(
            value);
}
