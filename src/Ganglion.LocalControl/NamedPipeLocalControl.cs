using System.IO.Pipes;
using System.Text;

namespace Ganglion.LocalControl;

public sealed class NamedPipeLocalControlClient
{
    private readonly string pipeName;

    public NamedPipeLocalControlClient(string pipeName)
    {
        if (string.IsNullOrWhiteSpace(pipeName))
            throw new ArgumentException("Local-control pipe name must be non-empty.", nameof(pipeName));
        this.pipeName = pipeName;
    }

    public LocalControlResponse Send(LocalControlRequest request, int connectTimeoutMilliseconds = 5000)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (connectTimeoutMilliseconds <= 0)
            throw new ArgumentOutOfRangeException(nameof(connectTimeoutMilliseconds));

        using var pipe = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.None);
        pipe.Connect(connectTimeoutMilliseconds);
        using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, leaveOpen: true)
        {
            AutoFlush = true,
            NewLine = "\n",
        };
        using var reader = new StreamReader(pipe, new UTF8Encoding(false, true), false, 1024, leaveOpen: true);
        writer.WriteLine(LocalControlJson.SerializeRequest(request));
        var line = reader.ReadLine() ?? throw new IOException("Local-control server closed without a response.");
        var response = LocalControlJson.DeserializeResponse(line);
        if (!string.Equals(
                response.ContractVersion,
                request.ContractVersion,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Local-control response version '{response.ContractVersion}' does not match request version '{request.ContractVersion}'.");
        }
        if (!string.Equals(response.RequestId, request.RequestId, StringComparison.Ordinal))
            throw new InvalidOperationException("Local-control response request ID does not match the request.");
        return response;
    }
}

public sealed class NamedPipeLocalControlServer
{
    private readonly string pipeName;

    public NamedPipeLocalControlServer(string pipeName)
    {
        if (string.IsNullOrWhiteSpace(pipeName))
            throw new ArgumentException("Local-control pipe name must be non-empty.", nameof(pipeName));
        this.pipeName = pipeName;
    }

    public LocalControlResponse ServeOnce(
        Func<LocalControlRequest, LocalControlResponse> handler,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(handler);
        using var pipe = new NamedPipeServerStream(
            pipeName,
            PipeDirection.InOut,
            1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous);
        pipe.WaitForConnectionAsync(cancellationToken).GetAwaiter().GetResult();

        using var reader = new StreamReader(pipe, new UTF8Encoding(false, true), false, 1024, leaveOpen: true);
        using var writer = new StreamWriter(pipe, new UTF8Encoding(false), 1024, leaveOpen: true)
        {
            AutoFlush = true,
            NewLine = "\n",
        };

        LocalControlResponse response;
        try
        {
            var line = reader.ReadLine() ?? throw new InvalidOperationException("Local-control request was empty.");
            response = handler(LocalControlJson.DeserializeRequest(line));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            response = new LocalControlResponse(
                LocalControlContract.CurrentVersion,
                string.Empty,
                false,
                new SortedDictionary<string, string>(StringComparer.Ordinal),
                exception.Message);
        }

        writer.WriteLine(LocalControlJson.SerializeResponse(response));
        return response;
    }
}
