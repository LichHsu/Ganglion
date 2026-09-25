using System.Text.Json.Serialization;
using Ganglion.LocalCore;

namespace Ganglion.WebApi;

public static class Program
{
    public static void Main(
        string[] args)
    {
        var options =
            WebApiStartupOptions.Parse(
                args);

        var builder =
            WebApplication.CreateBuilder(
                Array.Empty<string>());

        builder.WebHost.UseUrls(
            options.ListenUrl);

        builder.Services.ConfigureHttpJsonOptions(
            json =>
            {
                json.SerializerOptions.Converters.Add(
                    new JsonStringEnumConverter());
            });

        builder.Services.AddSingleton(
            ProjectSession.Open(
                options.ProjectPath));

        builder.Services.AddSingleton(
            new GanglionLiveGateway(
                options.PipeName));

        var app =
            builder.Build();

        app.UseDefaultFiles();
        app.UseStaticFiles();

        M24Endpoints.Map(
            app);

        app.Run();
    }
}

public sealed record WebApiStartupOptions(
    string ProjectPath,
    int Port,
    string PipeName)
{
    public string ListenUrl =>
        $"http://127.0.0.1:{Port}";


    public const int DefaultPort =
        5080;

    public static WebApiStartupOptions Parse(
        string[] args)
    {
        ArgumentNullException.ThrowIfNull(
            args);

        string? projectPath =
            null;

        var port =
            DefaultPort;

        var pipeName =
            GanglionLocalCore.DefaultPipeName;

        for (var index = 0;
             index < args.Length;
             index++)
        {
            switch (args[index])
            {
                case "--project":
                    projectPath =
                        RequireValue(
                            args,
                            ref index,
                            "--project");
                    break;

                case "--port":
                    var portText =
                        RequireValue(
                            args,
                            ref index,
                            "--port");

                    if (!int.TryParse(
                            portText,
                            out port) ||
                        port is <= 0 or > 65535)
                    {
                        throw new ArgumentException(
                            "--port must be an integer between 1 and 65535.");
                    }

                    break;

                case "--pipe":
                    pipeName =
                        RequireValue(
                            args,
                            ref index,
                            "--pipe");
                    break;

                default:
                    throw new ArgumentException(
                        $"Unknown WebApi option '{args[index]}'.");
            }
        }

        if (string.IsNullOrWhiteSpace(
                projectPath))
        {
            throw new ArgumentException(
                "--project <file.ganglion> is required.");
        }

        return new WebApiStartupOptions(
            Path.GetFullPath(
                projectPath),
            port,
            pipeName);
    }

    private static string RequireValue(
        string[] args,
        ref int index,
        string option)
    {
        index++;

        if (index >=
                args.Length ||
            string.IsNullOrWhiteSpace(
                args[index]))
        {
            throw new ArgumentException(
                $"Option '{option}' requires a value.");
        }

        return args[index];
    }
}
