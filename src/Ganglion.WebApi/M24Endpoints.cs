namespace Ganglion.WebApi;

public static class M24Endpoints
{
    public static void Map(
        WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(
            app);

        app.MapGet(
            "/api/project",
            static (
                ProjectSession session) =>
                Results.Ok(
                    session.Status()));

        app.MapGet(
            "/api/project/equipment",
            static (
                ProjectSession session) =>
                Results.Ok(
                    session.Equipment()));

        app.MapGet(
            "/api/project/deployment",
            static (
                ProjectSession session) =>
                Results.Ok(
                    session.Deployment()));

        app.MapGet(
            "/api/project/analysis",
            static (
                ProjectSession session) =>
                Results.Ok(
                    session.Analysis()));

        app.MapGet(
            "/api/project/capabilities",
            static (
                ProjectSession session) =>
                Results.Ok(
                    session.Capabilities()));

        app.MapPut(
            "/api/project/equipment",
            static (
                HttpRequest request,
                EquipmentSectionDto body,
                ProjectSession session) =>
                Mutate(
                    request,
                    session,
                    revision =>
                        session.ReplaceEquipment(
                            body,
                            revision)));

        app.MapPut(
            "/api/project/deployment",
            static (
                HttpRequest request,
                DeploymentSectionDto body,
                ProjectSession session) =>
                Mutate(
                    request,
                    session,
                    revision =>
                        session.ReplaceDeployment(
                            body,
                            revision)));

        app.MapPut(
            "/api/project/analysis",
            static (
                HttpRequest request,
                AnalysisSectionDto body,
                ProjectSession session) =>
                Mutate(
                    request,
                    session,
                    revision =>
                        session.ReplaceAnalysis(
                            body,
                            revision)));

        app.MapPost(
            "/api/project/save",
            static (
                HttpRequest request,
                ProjectSession session) =>
                Mutate(
                    request,
                    session,
                    session.Save));

        app.MapPost(
            "/api/project/save-as",
            static (
                HttpRequest request,
                SaveAsRequest body,
                ProjectSession session) =>
                Mutate(
                    request,
                    session,
                    revision =>
                        session.SaveAs(
                            body.Path,
                            revision)));

        app.MapPost(
            "/api/build",
            static (
                HttpRequest request,
                ProjectSession session) =>
                Mutate(
                    request,
                    session,
                    session.Build));

        app.MapGet(
            "/api/live/describe",
            static (
                GanglionLiveGateway live) =>
                Execute(
                    live.Describe));

        app.MapPost(
            "/api/live/observation",
            static (
                HttpRequest request,
                LiveObservationRequest body,
                ProjectSession session,
                GanglionLiveGateway live) =>
                LiveMutate(
                    request,
                    session,
                    () =>
                        live.SetObservation(
                            body)));

        app.MapPost(
            "/api/live/operation",
            static (
                HttpRequest request,
                LiveOperationRequest body,
                ProjectSession session,
                GanglionLiveGateway live) =>
                LiveMutate(
                    request,
                    session,
                    () =>
                        live.InvokeOperation(
                            body)));

        app.MapPost(
            "/api/live/run",
            static (
                HttpRequest request,
                ProjectSession session,
                GanglionLiveGateway live) =>
                LiveMutate(
                    request,
                    session,
                    live.Run));

        app.MapPost(
            "/api/live/outcome",
            static (
                HttpRequest request,
                LiveOutcomeRequest body,
                ProjectSession session,
                GanglionLiveGateway live) =>
                LiveMutate(
                    request,
                    session,
                    () =>
                        live.SubmitOutcome(
                            body)));

        app.MapPost(
            "/api/live/reconcile",
            static (
                HttpRequest request,
                ProjectSession session,
                GanglionLiveGateway live) =>
                LiveMutate(
                    request,
                    session,
                    live.Reconcile));

        app.MapGet(
            "/api/health",
            static () =>
                Results.Ok(
                    new
                    {
                        status = "ok",
                    }));
    }

    private static IResult Mutate(
        HttpRequest request,
        ProjectSession session,
        Func<long, ProjectStatusDto> mutation)
    {
        if (!request.HasJsonContentType())
        {
            return Error(
                StatusCodes.Status415UnsupportedMediaType,
                "json-required",
                "Mutating requests require application/json.");
        }

        if (!TryRevision(
                request,
                out var revision))
        {
            return Error(
                StatusCodes
                    .Status428PreconditionRequired,
                "revision-required",
                "If-Match with the current Project revision is required.");
        }

        try
        {
            return Results.Ok(
                mutation(
                    revision));
        }
        catch (ProjectRevisionConflictException exception)
        {
            return Error(
                StatusCodes.Status409Conflict,
                "revision-conflict",
                exception.Message);
        }
        catch (Exception exception)
            when (exception is
                InvalidDataException or
                ArgumentException or
                DirectoryNotFoundException or
                IOException)
        {
            return Error(
                StatusCodes.Status400BadRequest,
                "project-invalid",
                exception.Message);
        }
    }

    private static IResult LiveMutate(
        HttpRequest request,
        ProjectSession session,
        Func<object> action)
    {
        if (!request.HasJsonContentType())
        {
            return Error(
                StatusCodes.Status415UnsupportedMediaType,
                "json-required",
                "Mutating requests require application/json.");
        }

        if (!TryRevision(
                request,
                out var revision))
        {
            return Error(
                StatusCodes
                    .Status428PreconditionRequired,
                "revision-required",
                "If-Match with the current Project revision is required.");
        }

        try
        {
            session.EnsureRevision(
                revision);

            return Results.Ok(
                action());
        }
        catch (ProjectRevisionConflictException exception)
        {
            return Error(
                StatusCodes.Status409Conflict,
                "revision-conflict",
                exception.Message);
        }
        catch (Exception exception)
            when (exception is
                InvalidDataException or
                InvalidOperationException or
                ArgumentException or
                IOException or
                TimeoutException)
        {
            return Error(
                StatusCodes.Status409Conflict,
                "live-unavailable",
                exception.Message);
        }
    }

    private static IResult Execute(
        Func<object> action)
    {
        try
        {
            return Results.Ok(
                action());
        }
        catch (Exception exception)
            when (exception is
                InvalidDataException or
                InvalidOperationException or
                IOException or
                TimeoutException)
        {
            return Error(
                StatusCodes.Status409Conflict,
                "live-unavailable",
                exception.Message);
        }
    }

    private static bool TryRevision(
        HttpRequest request,
        out long revision)
    {
        var value =
            request.Headers["If-Match"]
                .ToString()
                .Trim();

        if (value.StartsWith(
                "\"",
                StringComparison.Ordinal) &&
            value.EndsWith(
                "\"",
                StringComparison.Ordinal) &&
            value.Length >= 2)
        {
            value =
                value[1..^1];
        }

        return long.TryParse(
            value,
            out revision) &&
            revision > 0;
    }

    private static IResult Error(
        int statusCode,
        string code,
        string message) =>
        Results.Json(
            new
            {
                code,
                message,
            },
            statusCode: statusCode);
}
