using System.Text;
using Ganglion.Analysis;
using Ganglion.WebApi;

namespace Ganglion.Runtime.Tests;

public sealed class M26WebProfileTests : IDisposable
{
    private readonly string root;

    public M26WebProfileTests()
    {
        root =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-m26-profile",
                Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(
            root);
    }

    [Fact]
    public void M26AB_ProfileUsesCurrentUnsavedRevisionWithoutBuildOrFileWrite()
    {
        var projectPath =
            CopyProject();

        var originalBytes =
            File.ReadAllBytes(
                projectPath);

        var session =
            ProjectSession.Open(
                projectPath);

        var initial =
            session.Status();

        var first =
            session.Capabilities();

        Assert.Equal(
            initial.Revision,
            first.Revision);
        Assert.True(
            first.Valid);

        var firstReport =
            Assert.IsType<CapabilityUsageReport>(
                first.Report);

        Assert.Equal(
            CapabilityInputKind.ProjectV1,
            firstReport.InputKind);
        Assert.Equal(
            "Unbuilt",
            session.Status().BuildState);

        var equipment =
            session.Equipment();

        var edited =
            session.ReplaceEquipment(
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
                                                operation.Priority + 7,
                                        }
                                        : operation)
                            .ToArray(),
                },
                initial.Revision);

        Assert.True(
            edited.Dirty);
        Assert.Equal(
            "Unbuilt",
            edited.BuildState);

        var second =
            session.Capabilities();

        Assert.Equal(
            edited.Revision,
            second.Revision);
        Assert.True(
            second.Valid);

        var secondReport =
            Assert.IsType<CapabilityUsageReport>(
                second.Report);

        Assert.NotEqual(
            firstReport.ArtifactVersion,
            secondReport.ArtifactVersion);

        var afterProfile =
            session.Status();

        Assert.Equal(
            edited.Revision,
            afterProfile.Revision);
        Assert.True(
            afterProfile.Dirty);
        Assert.Equal(
            "Unbuilt",
            afterProfile.BuildState);
        Assert.Null(
            afterProfile.Build);
        Assert.Equal(
            originalBytes,
            File.ReadAllBytes(
                projectPath));
    }

    [Fact]
    public void M26AC_InvalidDraftReturnsDiagnosticsAndNoAuthoritativeReport()
    {
        var projectPath =
            CopyProject();

        var originalBytes =
            File.ReadAllBytes(
                projectPath);

        var session =
            ProjectSession.Open(
                projectPath);

        var equipment =
            session.Equipment();

        var draft =
            session.ReplaceEquipment(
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
                                                "XAxisReadyProfile",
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
                                                "XAxisReadyProfile",
                                        }
                                        : item)
                            .ToArray(),
                },
                session.Status().Revision);

        Assert.False(
            draft.Valid);

        var profile =
            session.Capabilities();

        Assert.Equal(
            draft.Revision,
            profile.Revision);
        Assert.False(
            profile.Valid);
        Assert.Null(
            profile.Report);
        Assert.Contains(
            profile.Diagnostics,
            static diagnostic =>
                diagnostic.Code ==
                    "GNGW2401" &&
                diagnostic.Severity ==
                    "Error");

        var afterProfile =
            session.Status();

        Assert.Equal(
            draft.Revision,
            afterProfile.Revision);
        Assert.True(
            afterProfile.Dirty);
        Assert.Equal(
            "Unbuilt",
            afterProfile.BuildState);
        Assert.Equal(
            originalBytes,
            File.ReadAllBytes(
                projectPath));
    }

    [Fact]
    public void M26AN_ProfileRefreshesAfterDraftIsRepairedWithoutSaveOrBuild()
    {
        var session =
            ProjectSession.Open(
                CopyProject());

        var equipment =
            session.Equipment();

        var invalid =
            session.ReplaceEquipment(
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
                                                "XAxisReadyProfile",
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
                                                "XAxisReadyProfile",
                                        }
                                        : item)
                            .ToArray(),
                },
                session.Status().Revision);

        Assert.False(
            session.Capabilities().Valid);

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
                                                "XAxisReadyProfile",
                                        }
                                        : item)
                            .ToArray(),
                },
                invalid.Revision);

        Assert.True(
            repaired.Valid);

        var profile =
            session.Capabilities();

        Assert.Equal(
            repaired.Revision,
            profile.Revision);
        Assert.True(
            profile.Valid);
        Assert.NotNull(
            profile.Report);
        Assert.True(
            session.Status().Dirty);
        Assert.Equal(
            "Unbuilt",
            session.Status().BuildState);
    }

    [Fact]
    public void M26AN_ProfileSurfaceIsReadOnlyTypedJsonAndSeparatedFromLive()
    {
        var webRoot =
            Path.Combine(
                AppContext.BaseDirectory,
                "Fixtures",
                "M24",
                "wwwroot");

        var profilePath =
            Path.Combine(
                webRoot,
                "profile.html");

        var scriptPath =
            Path.Combine(
                webRoot,
                "js",
                "profile.js");

        Assert.True(
            File.Exists(
                profilePath));
        Assert.True(
            File.Exists(
                scriptPath));

        var profile =
            File.ReadAllText(
                profilePath,
                Encoding.UTF8);

        var script =
            File.ReadAllText(
                scriptPath,
                Encoding.UTF8);

        Assert.Contains(
            "product-shell",
            profile,
            StringComparison.Ordinal);
        Assert.Contains(
            "aria-current=\"page\"",
            profile,
            StringComparison.Ordinal);
        Assert.Contains(
            "Project Profile",
            profile,
            StringComparison.Ordinal);
        Assert.Contains(
            "Runtime state remains separate in Live",
            profile,
            StringComparison.Ordinal);
        Assert.Contains(
            "/js/profile.js",
            profile,
            StringComparison.Ordinal);

        Assert.Contains(
            "/api/project/capabilities",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "report.capabilities",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "report.entities",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "report.relationships",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "profile-relationship-view",
            profile,
            StringComparison.Ordinal);
        Assert.Contains(
            "profile-relationship-edge",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "document.createElement(\"details\")",
            script,
            StringComparison.Ordinal);
        Assert.Contains(
            "report.metrics",
            script,
            StringComparison.Ordinal);

        foreach (var forbidden in
                 new[]
                 {
                     "/api/live/",
                     "/api/project/save",
                     "/api/build",
                     "LocalCore",
                     "ganglion project",
                 })
        {
            Assert.DoesNotContain(
                forbidden,
                script,
                StringComparison.OrdinalIgnoreCase);
        }

        foreach (var mutationControl in
                 new[]
                 {
                     "data-action=\"save\"",
                     "data-action=\"build\"",
                     "id=\"run\"",
                 })
        {
            Assert.DoesNotContain(
                mutationControl,
                profile,
                StringComparison.Ordinal);
        }

        foreach (var scoringTerm in
                 new[]
                 {
                     "score",
                     "percentage",
                     "gauge",
                     "ranking",
                 })
        {
            Assert.DoesNotContain(
                scoringTerm,
                profile,
                StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(
                scoringTerm,
                script,
                StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains(
            "Not used is descriptive information, not a warning.",
            profile,
            StringComparison.Ordinal);

        foreach (var page in
                 new[]
                 {
                     "index.html",
                     "design.html",
                     "deployment.html",
                     "analysis.html",
                     "live.html",
                     "profile.html",
                 })
        {
            var pageText =
                File.ReadAllText(
                    Path.Combine(
                        webRoot,
                        page),
                    Encoding.UTF8);

            Assert.Contains(
                "href=\"/profile.html\"",
                pageText,
                StringComparison.Ordinal);
        }
    }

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
