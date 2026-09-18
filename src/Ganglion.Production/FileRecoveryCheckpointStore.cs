namespace Ganglion.Production;

public sealed class FileRecoveryCheckpointStore
    : IRecoveryCheckpointStore
{
    private readonly string path;
    private readonly string tempPath;

    public FileRecoveryCheckpointStore(
        string path)
    {
        if (string.IsNullOrWhiteSpace(
                path))
        {
            throw new ArgumentException(
                "Checkpoint path must be non-empty.",
                nameof(path));
        }

        this.path =
            System.IO.Path.GetFullPath(
                path);

        tempPath =
            this.path + ".tmp";
    }

    public string Path =>
        path;

    public string TempPath =>
        tempPath;

    public byte[]? TryRead() =>
        File.Exists(path)
            ? File.ReadAllBytes(path)
            : null;

    public void WriteAtomic(
        ReadOnlySpan<byte> bytes)
    {
        var directory =
            System.IO.Path.GetDirectoryName(
                path);

        if (!string.IsNullOrEmpty(
                directory))
        {
            Directory.CreateDirectory(
                directory);
        }

        if (File.Exists(tempPath))
        {
            File.Delete(tempPath);
        }

        using (var stream =
               new FileStream(
                   tempPath,
                   FileMode.CreateNew,
                   FileAccess.Write,
                   FileShare.None,
                   4096,
                   FileOptions.WriteThrough))
        {
            stream.Write(bytes);
            stream.Flush(
                flushToDisk: true);
        }

        File.Move(
            tempPath,
            path,
            overwrite: true);
    }
}
