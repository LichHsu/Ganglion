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
            Assert.True(
                File.Exists(
                    Path.Combine(
                        webRoot,
                        name)),
                name);
        }

        var design =
            File.ReadAllText(
                Path.Combine(
                    webRoot,
                    "design.html"),
                Encoding.UTF8);

        var live =
            File.ReadAllText(
                Path.Combine(
                    webRoot,
                    "live.html"),
                Encoding.UTF8);

        Assert.Contains(
            "/api/project/equipment",
            design,
            StringComparison.Ordinal);

        Assert.Contains(
            "/api/live/describe",
            File.ReadAllText(
                Path.Combine(
                    webRoot,
                    "js",
                    "live.js"),
                Encoding.UTF8),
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
