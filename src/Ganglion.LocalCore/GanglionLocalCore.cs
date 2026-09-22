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

    private readonly Semaphore?
        ownerLease;

    private bool disposed;

    private GanglionLocalCore(
        GanglionLocalCoreMode mode,
        string pipeName,
        LocalControlCommandHandler? ownerHandler,
        Semaphore? ownerLease)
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
            lease.Release();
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

        if (ownerLease is not null)
        {
            ownerLease.Release();
            ownerLease.Dispose();
        }
    }

    private void EnsureOpen()
    {
        if (disposed)
        {
            throw new ObjectDisposedException(
                nameof(GanglionLocalCore));
        }
    }

    private static Semaphore AcquireOwnerLease(
        string pipeName)
    {
        var semaphore =
            new Semaphore(
                1,
                1,
                OwnerLeaseName(
                    pipeName));

        if (!semaphore.WaitOne(0))
        {
            semaphore.Dispose();

            throw new InvalidOperationException(
                $"Ganglion LocalCore domain '{pipeName}' already has an Owner.");
        }

        return semaphore;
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
            _ => throw new ArgumentOutOfRangeException(
                nameof(command)),
        };
}
