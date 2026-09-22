using Ganglion.LogSchema;

namespace Ganglion.LocalHost;

public interface IExecutionLogSink
    : IDisposable
{
    void Append(
        ReadOnlySpan<byte> bytes);
}

public sealed class FileExecutionLogSink
    : IExecutionLogSink
{
    private readonly FileStream stream;

    public FileExecutionLogSink(
        string path)
    {
        if (string.IsNullOrWhiteSpace(
                path))
        {
            throw new ArgumentException(
                "Execution log path must be non-empty.",
                nameof(path));
        }

        var fullPath =
            System.IO.Path.GetFullPath(
                path);

        var directory =
            System.IO.Path.GetDirectoryName(
                fullPath);

        if (!string.IsNullOrEmpty(
                directory))
        {
            Directory.CreateDirectory(
                directory);
        }

        Path =
            fullPath;

        stream =
            new FileStream(
                fullPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.Read,
                4096,
                FileOptions.WriteThrough);
    }

    public string Path { get; }

    public void Append(
        ReadOnlySpan<byte> bytes)
    {
        stream.Write(
            bytes);

        stream.Flush(
            flushToDisk: true);
    }

    public void Dispose() =>
        stream.Dispose();
}

public sealed class AppendOnlyExecutionLogWriter
    : IDisposable
{
    private readonly IExecutionLogSink sink;
    private bool closed;
    private ulong nextSequence = 1;
    private string rootHash =
        ExecutionLogSchema.ZeroHash;

    public AppendOnlyExecutionLogWriter(
        IExecutionLogSink sink)
    {
        this.sink =
            sink ??
            throw new ArgumentNullException(
                nameof(sink));
    }

    public ulong NextSequence =>
        nextSequence;

    public string RootHash =>
        rootHash;

    public bool IsClosed =>
        closed;

    public ExecutionLogRecord Append(
        ExecutionLogRecordType recordType,
        long? logicalTimestampNanoseconds = null,
        IEnumerable<KeyValuePair<string, string>>?
            attributes = null)
    {
        if (closed)
        {
            throw new InvalidOperationException(
                "Execution log writer is closed.");
        }

        var record =
            ExecutionLogCanonical.Create(
                nextSequence,
                recordType,
                logicalTimestampNanoseconds,
                attributes,
                rootHash);

        var payload =
            ExecutionLogCanonical.SerializeUtf8(
                record);

        var line =
            new byte[
                payload.Length + 1];

        payload.CopyTo(
            line,
            0);

        line[^1] =
            (byte)'\n';

        sink.Append(
            line);

        rootHash =
            record.RecordHash;

        nextSequence =
            checked(
                nextSequence + 1);

        return record;
    }

    public void Close()
    {
        if (closed)
        {
            return;
        }

        sink.Dispose();
        closed = true;
    }

    public void Dispose() =>
        Close();
}
