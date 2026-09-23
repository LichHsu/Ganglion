using System.Security.Cryptography;
using System.Text;
using Ganglion.LocalControl;
using Ganglion.LocalHost;
using Ganglion.Vendors.Virtual;

namespace Ganglion.LocalCore;

public enum GanglionLocalCoreMode
{
    Owner = 0,
    Client = 1,
}

public enum GanglionLocalCoreCommand
{
    Status = 0,
    Set = 1,
    Run = 2,
    Outcome = 3,
    Reconcile = 4,
    Connect = 5,
    Disconnect = 6,
    Stop = 7,
    Operation = 8,
    Describe = 9,
    SetObservation = 10,
}

public sealed record GanglionLocalCoreResult(
    string ContractVersion,
    string RequestId,
    bool Success,
    IReadOnlyDictionary<string, string> Result,
    string? Error);

public sealed class GanglionLocalCore
    : IDisposable
{
    public const string DefaultPipeName =
        LocalControlContract.DefaultPipeName;

    private const string FacadeRequestId =
        "ganglion-localcore";

    private readonly LocalControlCommandHandler?
        ownerHandler;

    private readonly NamedPipeLocalControlClient?
        client;

    private readonly NamedPipeLocalControlServer?
        server;

    private readonly FileStream?
        ownerLease;

    private GanglionEquipmentDescription?
        cachedDescription;

    private bool disposed;

    private GanglionLocalCore(
        GanglionLocalCoreMode mode,
        string pipeName,
        LocalControlCommandHandler? ownerHandler,
        FileStream? ownerLease)
    {
        if (string.IsNullOrWhiteSpace(
                pipeName))
        {
            throw new ArgumentException(
                "Ganglion LocalCore pipe name must be non-empty.",
                nameof(pipeName));
        }

        Mode =
            mode;

        PipeName =
            pipeName;

        this.ownerHandler =
            ownerHandler;

        this.ownerLease =
            ownerLease;

        if (mode ==
            GanglionLocalCoreMode.Owner)
        {
            if (ownerHandler is null ||
                ownerLease is null)
            {
                throw new ArgumentException(
                    "Owner mode requires an owner handler and lease.");
            }

            server =
                new NamedPipeLocalControlServer(
                    pipeName);
        }
        else
        {
            client =
                new NamedPipeLocalControlClient(
                    pipeName);
        }
    }

    public GanglionLocalCoreMode Mode
    {
        get;
    }

    public string PipeName
    {
        get;
    }

    public static GanglionLocalCore OpenOwner(
        GanglionLocalSession session,
        VirtualVendorAdapter vendor,
        string pipeName =
            DefaultPipeName)
    {
        ArgumentNullException.ThrowIfNull(
            session);

        ArgumentNullException.ThrowIfNull(
            vendor);

        var lease =
            AcquireOwnerLease(
                pipeName);

        try
        {
            return new GanglionLocalCore(
                GanglionLocalCoreMode.Owner,
                pipeName,
                new LocalControlCommandHandler(
                    session,
                    vendor),
                lease);
        }
        catch
        {
            lease.Dispose();
            throw;
        }
    }

    public static GanglionLocalCore OpenClient(
        string pipeName =
            DefaultPipeName) =>
        new(
            GanglionLocalCoreMode.Client,
            pipeName,
            ownerHandler: null,
            ownerLease: null);

    public GanglionLocalCoreResult Execute(
        GanglionLocalCoreCommand command,
        IReadOnlyDictionary<string, string>?
            arguments = null)
    {
        EnsureOpen();

        var request =
            new LocalControlRequest(
                LocalControlContract
                    .CurrentVersion,
                FacadeRequestId,
                CommandName(
                    command),
                arguments ??
                EmptyArguments());

        var response =
            Mode ==
            GanglionLocalCoreMode.Owner
                ? ownerHandler!.Handle(
                    request)
                : client!.Send(
                    request);

        return ToResult(
            response);
    }

    public GanglionEquipmentReadModel Describe(
        int connectTimeoutMilliseconds = 500)
    {
        EnsureOpen();

        if (connectTimeoutMilliseconds <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(connectTimeoutMilliseconds));
        }

        var request =
            new LocalControlRequest(
                LocalControlContract
                    .CurrentVersion,
                FacadeRequestId,
                LocalControlCommands.Describe,
                EmptyArguments());

        LocalControlResponse response;

        if (Mode ==
            GanglionLocalCoreMode.Owner)
        {
            response =
                ownerHandler!.Handle(
                    request);
        }
        else
        {
            try
            {
                response =
                    client!.Send(
                        request,
                        connectTimeoutMilliseconds);
            }
            catch (Exception exception)
                when (exception is
                    IOException or
                    TimeoutException)
            {
                if (cachedDescription is not null)
                {
                    return new GanglionEquipmentReadModel(
                        GanglionLocalReadConnectionState
                            .Stale,
                        true,
                        cachedDescription);
                }

                return new GanglionEquipmentReadModel(
                    GanglionLocalReadConnectionState
                        .Disconnected,
                    false,
                    null);
            }
        }

        if (!response.Success)
        {
            throw new InvalidOperationException(
                response.Error ??
                "LocalCore describe failed.");
        }

        if (response.Result.Count != 1 ||
            !response.Result.TryGetValue(
                "description",
                out var json))
        {
            throw new InvalidDataException(
                "LocalCore describe response must contain exactly one description payload.");
        }

        var description =
            GanglionEquipmentReadModelJson
                .Deserialize(
                    json);

        if (Mode ==
            GanglionLocalCoreMode.Client)
        {
            cachedDescription =
                description;

            return new GanglionEquipmentReadModel(
                GanglionLocalReadConnectionState
                    .Connected,
                false,
                description);
        }

        return new GanglionEquipmentReadModel(
            GanglionLocalReadConnectionState
                .Owner,
            false,
            description);
    }

    public GanglionLocalCoreResult Status() =>
        Execute(
            GanglionLocalCoreCommand.Status);

    public GanglionLocalCoreResult Run() =>
        Execute(
            GanglionLocalCoreCommand.Run);

    public GanglionLocalCoreResult Reconcile() =>
        Execute(
            GanglionLocalCoreCommand.Reconcile);

    public GanglionLocalCoreResult Disconnect() =>
        Execute(
            GanglionLocalCoreCommand.Disconnect);

    public GanglionLocalCoreResult Stop() =>
        Execute(
            GanglionLocalCoreCommand.Stop);

    public void ServeOnce(
        CancellationToken cancellationToken =
            default)
    {
        EnsureOpen();

        if (Mode !=
            GanglionLocalCoreMode.Owner)
        {
            throw new InvalidOperationException(
                "Only a Ganglion LocalCore Owner can serve IPC clients.");
        }

        server!.ServeOnce(
            ownerHandler!.Handle,
            cancellationToken);
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;

        ownerLease?.Dispose();
    }

    private void EnsureOpen()
    {
        if (disposed)
        {
            throw new ObjectDisposedException(
                nameof(GanglionLocalCore));
        }
    }

    private static FileStream AcquireOwnerLease(
        string pipeName)
    {
        var directory =
            Path.Combine(
                Path.GetTempPath(),
                "ganglion-localcore");

        Directory.CreateDirectory(
            directory);

        var path =
            Path.Combine(
                directory,
                OwnerLeaseName(
                    pipeName) +
                ".owner");

        try
        {
            return new FileStream(
                path,
                FileMode.OpenOrCreate,
                FileAccess.ReadWrite,
                FileShare.None,
                1,
                FileOptions.None);
        }
        catch (IOException exception)
        {
            throw new InvalidOperationException(
                $"Ganglion LocalCore domain '{pipeName}' already has an Owner.",
                exception);
        }
    }

    private static string OwnerLeaseName(
        string pipeName)
    {
        var hash =
            Convert.ToHexString(
                    SHA256.HashData(
                        Encoding.UTF8.GetBytes(
                            pipeName)))
                .ToLowerInvariant();

        return $"ganglion-localcore-{hash}";
    }

    public static string SerializeResult(
        GanglionLocalCoreResult result)
    {
        ArgumentNullException.ThrowIfNull(
            result);

        return LocalControlJson.SerializeResponse(
            new LocalControlResponse(
                result.ContractVersion,
                result.RequestId,
                result.Success,
                result.Result,
                result.Error));
    }

    private static GanglionLocalCoreResult ToResult(
        LocalControlResponse response) =>
        new(
            response.ContractVersion,
            response.RequestId,
            response.Success,
            response.Result,
            response.Error);

    private static IReadOnlyDictionary<string, string>
        EmptyArguments() =>
        new SortedDictionary<string, string>(
            StringComparer.Ordinal);

    private static string CommandName(
        GanglionLocalCoreCommand command) =>
        command switch
        {
            GanglionLocalCoreCommand.Status =>
                LocalControlCommands.Status,
            GanglionLocalCoreCommand.Set =>
                LocalControlCommands.Set,
            GanglionLocalCoreCommand.SetObservation =>
                LocalControlCommands.SetObservation,
            GanglionLocalCoreCommand.Run =>
                LocalControlCommands.Run,
            GanglionLocalCoreCommand.Outcome =>
                LocalControlCommands.Outcome,
            GanglionLocalCoreCommand.Reconcile =>
                LocalControlCommands.Reconcile,
            GanglionLocalCoreCommand.Connect =>
                LocalControlCommands.Connect,
            GanglionLocalCoreCommand.Disconnect =>
                LocalControlCommands.Disconnect,
            GanglionLocalCoreCommand.Stop =>
                LocalControlCommands.Stop,
            GanglionLocalCoreCommand.Operation =>
                LocalControlCommands.Operation,
            GanglionLocalCoreCommand.Describe =>
                LocalControlCommands.Describe,
            _ => throw new ArgumentOutOfRangeException(
                nameof(command)),
        };
}
