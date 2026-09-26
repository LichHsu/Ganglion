using System.Text;
using Ganglion.WebApi;

namespace Ganglion.Runtime.Tests;

public sealed class M24WebEngineeringTests
    : IDisposable
{
    private readonly string root;

    public M24WebEngineeringTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m24-web",
                Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(
            root);
    }

    [Fact]
    public void M24StartupRequiresProjectAndUsesLocalDefaults()
    {
        var options =
            WebApiStartupOptions.Parse(
                [
                    "--project",
                    "Stocker.dev.ganglion",
                ]);

        Assert.Equal(
            WebApiStartupOptions.DefaultPort,
            options.Port);

        Assert.Equal(
            "http://127.0.0.1:5080",
            options.ListenUrl);

        Assert.Equal(
            Ganglion.LocalCore
                .GanglionLocalCore
                .DefaultPipeName,
            options.PipeName);

        Assert.True(
            Path.IsPathRooted(
                options.ProjectPath));

        Assert.Throws<ArgumentException>(
            static () =>
                WebApiStartupOptions.Parse(
                    []));
    }

    [Fact]
    public void M24ProjectSessionTracksRevisionDirtyBuildAndSave()
    {
        var projectPath =
            CopyProject();

        var session =
            ProjectSession.Open(
                projectPath);

        var initial =
            session.Status();

        Assert.Equal(1, initial.Revision);
        Assert.False(initial.Dirty);
        Assert.Equal(
            "Unbuilt",
            initial.BuildState);

        var equipment =
            session.Equipment();

        var changed =
            equipment with
            {
                Operations =
                    equipment.Operations
                        .Select(
                            static operation =>
                                operation.Name ==
                                    "MoveX"
                                    ? operation with
                                    {
                                        Priority =
                                            operation.Priority + 1,
                                    }
                                    : operation)
                        .ToArray(),
            };

        var edited =
            session.ReplaceEquipment(
                changed,
                initial.Revision);

        Assert.Equal(2, edited.Revision);
        Assert.True(edited.Dirty);

        var built =
            session.Build(
                edited.Revision);

        Assert.Equal(
            "Current",
            built.BuildState);
        Assert.NotNull(
            built.Build);

        var changedAgain =
            session.ReplaceEquipment(
                equipment,
                built.Revision);

        Assert.Equal(
            "Outdated",
            changedAgain.BuildState);

        Assert.Throws<ProjectRevisionConflictException>(
            () =>
                session.Save(
                    initial.Revision));

        var saved =
            session.Save(
                changedAgain.Revision);

        Assert.False(saved.Dirty);

        var reopened =
            ProjectSession.Open(
                projectPath);

        Assert.Equal(
            "Stocker",
            reopened.Status().EquipmentName);
    }


    [Fact]
    public void M24DeploymentAndAnalysisReplacementUseOneRevisionEach()
    {
        var session =
            ProjectSession.Open(
                CopyProject());

        var initial =
            session.Status();

        var deployment =
            Assert.IsType<DeploymentSectionDto>(
                session.Deployment());

        var observations =
            deployment.Observations
                .Select(
                    static item =>
                        item.ObservationName ==
                            "XAxisReady"
                            ? item with
                            {
                                InitialValue =
                                    !item.InitialValue,
                            }
                            : item)
                .ToArray();

        var afterDeployment =
            session.ReplaceDeployment(
                deployment with
                {
                    Observations =
                        observations,
                },
                initial.Revision);

        Assert.Equal(
            initial.Revision + 1,
            afterDeployment.Revision);

        var analysis =
            Assert.IsType<AnalysisSectionDto>(
                session.Analysis());

        var afterAnalysis =
            session.ReplaceAnalysis(
                analysis with
                {
                    ProfileId =
                        "Stocker.web",
                },
                afterDeployment.Revision);

        Assert.Equal(
            afterDeployment.Revision + 1,
            afterAnalysis.Revision);

        Assert.True(
            afterAnalysis.Dirty);
    }


    [Fact]
    public void M24WorkingDraftCanResolveCrossSectionEditsAcrossRevisions()
    {
        var session =
            ProjectSession.Open(
                CopyProject());

        var equipment =
            session.Equipment();

        var renamedEquipment =
            equipment with
            {
                Observations =
                    equipment.Observations
                        .Select(
                            static item =>
                                item.Name ==
                                    "XAxisReady"
                                    ? item with
                                    {
                                        Name =
                                            "XAxisReadyWeb",
                                    }
                                    : item)
                        .ToArray(),
                Conditions =
                    equipment.Conditions
                        .Select(
                            static item =>
                                item.ObservationName ==
                                    "XAxisReady"
                                    ? item with
                                    {
                                        ObservationName =
                                            "XAxisReadyWeb",
                                    }
                                    : item)
                        .ToArray(),
            };

        var draft =
            session.ReplaceEquipment(
                renamedEquipment,
                session.Status().Revision);

        Assert.False(
            draft.Valid);
        Assert.Contains(
            draft.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                    "GNGW2401");

        Assert.Throws<InvalidDataException>(
            () =>
                session.Save(
                    draft.Revision));

        var deployment =
            Assert.IsType<DeploymentSectionDto>(
                session.Deployment());

        var repaired =
            session.ReplaceDeployment(
                deployment with
                {
                    Observations =
                        deployment.Observations
                            .Select(
                                static item =>
                                    item.ObservationName ==
                                        "XAxisReady"
                                        ? item with
                                        {
                                            ObservationName =
                                                "XAxisReadyWeb",
                                        }
                                        : item)
                            .ToArray(),
                },
                draft.Revision);

        Assert.True(
            repaired.Valid);

        var saved =
            session.Save(
                repaired.Revision);

        Assert.False(
            saved.Dirty);
        Assert.True(
            saved.Valid);
    }

    [Fact]
    public void M24SaveAsChangesPathOnlyAfterSuccessfulWrite()
    {
        var projectPath =
            CopyProject();

        var session =
            ProjectSession.Open(
                projectPath);

        var newPath =
            Path.Combine(
                root,
                "Stocker.test.ganglion");

        var result =
            session.SaveAs(
                newPath,
                session.Status().Revision);

        Assert.Equal(
            Path.GetFullPath(newPath),
            result.Path);

        Assert.True(
            File.Exists(
                newPath));

        var priorPath =
            result.Path;

        Assert.Throws<DirectoryNotFoundException>(
            () =>
                session.SaveAs(
                    Path.Combine(
                        root,
                        "missing",
                        "Stocker.prod.ganglion"),
                    result.Revision));

        Assert.Equal(
            priorPath,
            session.Status().Path);
    }

    [Fact]
    public void M24StaticMultiPageSurfaceIsCommitted()
    {
        var webRoot =
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "M24",
                "wwwroot");

        foreach (var name in
                 new[]
                 {
                     "index.html",
                     "design.html",
                     "deployment.html",
                     "analysis.html",
                     "live.html",
                 })
        {
            var pagePath =
                Path.Combine(
                    webRoot,
                    name);

            Assert.True(
                File.Exists(
                    pagePath),
                name);

            var page =
                File.ReadAllText(
                    pagePath,
                    Encoding.UTF8);

            Assert.Single(
                System.Text.RegularExpressions.Regex
                    .Matches(
                        page,
                        "<body(?:\\s|>)",
                        System.Text.RegularExpressions.RegexOptions
                            .IgnoreCase));
        }


        foreach (var workspacePage in
                 new[]
                 {
                     "design.html",
                     "deployment.html",
                     "analysis.html",
                     "live.html",
                 })
        {
            var page =
                File.ReadAllText(
                    Path.Combine(
                        webRoot,
                        workspacePage),
                    Encoding.UTF8);

            Assert.Contains(
                "product-shell",
                page,
                StringComparison.Ordinal);

            Assert.Contains(
                "aria-current=\"page\"",
                page,
                StringComparison.Ordinal);

            Assert.Contains(
                "page-actions",
                page,
                StringComparison.Ordinal);
        }

        var cssRoot =
            Path.Combine(
                webRoot,
                "css");


        var workspaceCss =
            File.ReadAllText(
                Path.Combine(
                    cssRoot,
                    "workspace.css"),
                Encoding.UTF8);

        foreach (var convergenceContract in
                 new[]
                 {
                     "product-shell",
                     "page-actions",
                     "summary-strip",
                     "semantic-section",
                     "aria-current",
                 })
        {
            Assert.Contains(
                convergenceContract,
                workspaceCss,
                StringComparison.Ordinal);
        }

        foreach (var name in
                 new[]
                 {
                     "tokens.css",
                     "base.css",
                     "components.css",
                     "workspace.css",
                     "visualization.css",
                 })
        {
            Assert.True(
                File.Exists(
                    Path.Combine(
                        cssRoot,
                        name)),
                name);
        }

        var cssEntry =
            File.ReadAllText(
                Path.Combine(
                    cssRoot,
                    "ganglion.css"),
                Encoding.UTF8);

        foreach (var stylesheet in
                 new[]
                 {
                     "tokens.css",
                     "base.css",
                     "components.css",
                     "workspace.css",
                     "visualization.css",
                 })
        {
            Assert.Contains(
                stylesheet,
                cssEntry,
                StringComparison.Ordinal);
        }

        var tokens =
            File.ReadAllText(
                Path.Combine(
                    cssRoot,
                    "tokens.css"),
                Encoding.UTF8);

        foreach (var semanticToken in
                 new[]
                 {
                     "--state-good",
                     "--state-bad",
                     "--state-unknown",
                     "--state-stale",
                     "--state-denied",
                     "--accent",
                 })
        {
            Assert.Contains(
                semanticToken,
                tokens,
                StringComparison.Ordinal);
        }

        var design =
            File.ReadAllText(
                Path.Combine(
                    webRoot,
                    "design.html"),
                Encoding.UTF8);

        var deployment =
            File.ReadAllText(
                Path.Combine(
                    webRoot,
                    "deployment.html"),
                Encoding.UTF8);

        var analysis =
            File.ReadAllText(
                Path.Combine(
                    webRoot,
                    "analysis.html"),
                Encoding.UTF8);

        var live =
            File.ReadAllText(
                Path.Combine(
                    webRoot,
                    "live.html"),
                Encoding.UTF8);

        var liveScript =
            File.ReadAllText(
                Path.Combine(
                    webRoot,
                    "js",
                    "live.js"),
                Encoding.UTF8);

        Assert.Contains(
            "/api/project/equipment",
            design,
            StringComparison.Ordinal);

        Assert.Contains(
            "semantic-flow",
            design,
            StringComparison.Ordinal);

        Assert.Contains(
            "design-inspector",
            design,
            StringComparison.Ordinal);


        Assert.Contains(
            "spatial-role-view",
            design,
            StringComparison.Ordinal);

        Assert.Contains(
            "view-spatial",
            design,
            StringComparison.Ordinal);

        Assert.Contains(
            "/js/design.js",
            design,
            StringComparison.Ordinal);

        var designScript =
            File.ReadAllText(
                Path.Combine(
                    webRoot,
                    "js",
                    "design.js"),
                Encoding.UTF8);

        foreach (var semanticType in
                 new[]
                 {
                     "Role",
                     "Observation",
                     "Condition",
                     "Operation",
                 })
        {
            Assert.Contains(
                semanticType,
                designScript,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            "relatedKeys",
            designScript,
            StringComparison.Ordinal);

        Assert.Contains(
            "semantic-role-hub",
            designScript,
            StringComparison.Ordinal);

        Assert.Contains(
            "semantic-branches",
            designScript,
            StringComparison.Ordinal);

        foreach (var visualEditor in
                 new[]
                 {
                     "commitEquipment",
                     "segmentedEditor",
                     "objectPickerEditor",
                     "inlineTextEditor",
                 })
        {
            Assert.Contains(
                visualEditor,
                designScript,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            "/api/project/deployment",
            deployment,
            StringComparison.Ordinal);


        Assert.Contains(
            "binding-matrix",
            deployment,
            StringComparison.Ordinal);


        Assert.Contains(
            "add-binding",
            deployment,
            StringComparison.Ordinal);

        Assert.Contains(
            "/js/deployment.js",
            deployment,
            StringComparison.Ordinal);

        var deploymentScript =
            File.ReadAllText(
                Path.Combine(
                    webRoot,
                    "js",
                    "deployment.js"),
                Encoding.UTF8);

        foreach (var deploymentContract in
                 new[]
                 {
                     "commitDeployment",
                     "renderMatrix",
                     "qualityCell",
                     "renderSafety",
                     "renderLocal",
                 })
        {
            Assert.Contains(
                deploymentContract,
                deploymentScript,
                StringComparison.Ordinal);
        }



        Assert.Contains(
            "renderSummaryValueEditor",
            deploymentScript,
            StringComparison.Ordinal);


        foreach (var deploymentCrudContract in
                 new[]
                 {
                     "unboundObservations",
                     "beginCreateBinding",
                     "removeBinding",
                     "/api/project/equipment",
                 })
        {
            Assert.Contains(
                deploymentCrudContract,
                deploymentScript,
                StringComparison.Ordinal);
        }

        foreach (var deploymentEditingContract in
                 new[]
                 {
                     "editableSummaryProperty",
                     "renderRequiredFacts",
                     "renderContextFacts",
                 })
        {
            Assert.Contains(
                deploymentEditingContract,
                deploymentScript,
                StringComparison.Ordinal);
        }

        Assert.Contains(
            "/api/project/analysis",
            analysis,
            StringComparison.Ordinal);


        Assert.Contains(
            "analysis-rules",
            analysis,
            StringComparison.Ordinal);


        Assert.Contains(
            "add-analysis-rule",
            analysis,
            StringComparison.Ordinal);

        Assert.Contains(
            "/js/analysis.js",
            analysis,
            StringComparison.Ordinal);

        var analysisScript =
            File.ReadAllText(
                Path.Combine(
                    webRoot,
                    "js",
                    "analysis.js"),
                Encoding.UTF8);

        foreach (var analysisContract in
                 new[]
                 {
                     "renderRule",
                     "analysis-causal-flow",
                     "kindEditor",
                     "relationEditorNode",
                     "constraintEditor",
                 })
        {
            Assert.Contains(
                analysisContract,
                analysisScript,
                StringComparison.Ordinal);
        }

        foreach (var endpoint in
                 new[]
                 {
                     "/api/live/describe",
                     "/api/live/observation",
                     "/api/live/operation",
                     "/api/live/run",
                     "/api/live/outcome",
                     "/api/live/reconcile",
                 })
        {
            Assert.Contains(
                endpoint,
                liveScript,
                StringComparison.Ordinal);
        }

        Assert.DoesNotContain(
            "ganglion project",
            liveScript,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "LocalControl",
            liveScript,
            StringComparison.Ordinal);

        Assert.DoesNotContain(
            "react",
            live,
            StringComparison.OrdinalIgnoreCase);

        Assert.DoesNotContain(
            "vue",
            live,
            StringComparison.OrdinalIgnoreCase);
    }


    [Fact]
    public void M24WebApiDependsOnLocalCoreNotLocalControl()
    {
        var references =
            typeof(GanglionLiveGateway)
                .Assembly
                .GetReferencedAssemblies()
                .Select(
                    static item =>
                        item.Name ??
                        string.Empty)
                .ToArray();

        Assert.Contains(
            "Ganglion.LocalCore",
            references);

        Assert.DoesNotContain(
            "Ganglion.LocalControl",
            references);
    }


    [Fact]
    public async Task M24LiveGatewayUsesExistingLocalCoreOwnerPath()
    {
        var sourcePath =
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "M23",
                "Stocker.dev.ganglion");

        var pipeName =
            "ganglion-m24-web-" +
            Guid.NewGuid()
                .ToString("N");

        var source =
            File.ReadAllText(
                    sourcePath,
                    Encoding.UTF8)
                .Replace(
                    "pipe \"ganglion-stocker-pilot\";",
                    $"pipe \"{pipeName}\";",
                    StringComparison.Ordinal);

        var generated =
            Ganglion.Cli
                .GanglionProjectGenerator
                .Generate(
                    new Ganglion.Authoring.SourceText(
                        "Stocker.dev.ganglion",
                        source));

        foreach (var file in
                 generated.Files)
        {
            File.WriteAllText(
                Path.Combine(
                    root,
                    file.FileName),
                file.Content,
                new UTF8Encoding(false));
        }

        using var owner =
            Ganglion.LocalCore
                .GanglionLocalCoreOwnerHost
                .Open(
                    Path.Combine(
                        root,
                        "local-host.json"));

        using var live =
            new GanglionLiveGateway(
                pipeName);

        var describeServe =
            Serve(
                owner,
                1);

        var read =
            live.Describe();

        await describeServe;

        Assert.Equal(
            Ganglion.LocalCore
                .GanglionLocalReadConnectionState
                .Connected,
            read.ConnectionState);

        Assert.Equal(
            "Stocker",
            read.Description!
                .Equipment!
                .Name);

        var activeArtifactVersion =
            read.Description.ArtifactVersion;

        var editor =
            ProjectSession.Open(
                CopyProject());

        var editorEquipment =
            editor.Equipment();

        var edited =
            editor.ReplaceEquipment(
                editorEquipment with
                {
                    Operations =
                        editorEquipment.Operations
                            .Select(
                                static item =>
                                    item.Name ==
                                        "MoveX"
                                        ? item with
                                        {
                                            Priority =
                                                item.Priority + 10,
                                        }
                                        : item)
                            .ToArray(),
                },
                editor.Status().Revision);

        Assert.True(
            edited.Valid);
        Assert.True(
            edited.Dirty);

        var afterEditServe =
            Serve(
                owner,
                1);

        var afterEdit =
            live.Describe();

        await afterEditServe;

        Assert.Equal(
            activeArtifactVersion,
            afterEdit.Description!
                .ArtifactVersion);

        var observationServe =
            Serve(
                owner,
                2);

        var observation =
            live.SetObservation(
                new LiveObservationRequest(
                    "Stocker::XAxisReady",
                    false));

        await observationServe;

        Assert.True(
            observation.Success);

        var operationServe =
            Serve(
                owner,
                2);

        var operation =
            live.InvokeOperation(
                new LiveOperationRequest(
                    "Stocker::MoveX"));

        await operationServe;

        Assert.True(
            operation.Success);

        var runServe =
            Serve(
                owner,
                1);

        var run =
            live.Run();

        await runServe;

        Assert.True(
            run.Success);

        Assert.Equal(
            "true",
            run.Result["safetyAllowed"]);

        var executionId =
            run.Result["lastExecutionId"];

        var outcomeServe =
            Serve(
                owner,
                2);

        var outcome =
            live.SubmitOutcome(
                new LiveOutcomeRequest(
                    executionId,
                    "Completed"));

        await outcomeServe;

        Assert.True(
            outcome.Success);
    }

    private static Task Serve(
        Ganglion.LocalCore.GanglionLocalCoreOwnerHost owner,
        int requestCount) =>
        Task.Run(
            () =>
            {
                for (var index = 0;
                     index < requestCount;
                     index++)
                {
                    owner.ServeOnce(
                        TestContext.Current
                            .CancellationToken);
                }
            },
            TestContext.Current
                .CancellationToken);

    private string CopyProject()
    {
        var source =
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "M23",
                "Stocker.dev.ganglion");

        var target =
            Path.Combine(
                root,
                "Stocker.dev.ganglion");

        File.Copy(
            source,
            target);

        return target;
    }

    public void Dispose()
    {
        if (Directory.Exists(
                root))
        {
            Directory.Delete(
                root,
                recursive: true);
        }
    }
}
