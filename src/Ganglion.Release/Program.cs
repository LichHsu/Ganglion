namespace Ganglion.Release;

public static class Program
{
    public static int Main(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        if (args.Length != 0)
        {
            Console.Error.WriteLine(
                "Ganglion.Release does not accept arguments.");
            return 2;
        }

        Console.Out.WriteLine(
            GanglionReleaseInfo.Serialize());

        return 0;
    }
}
