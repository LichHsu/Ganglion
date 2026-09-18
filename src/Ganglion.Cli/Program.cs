namespace Ganglion.Cli;

public static class Program
{
    public static int Main(string[] args) =>
        GanglionCli.Run(
            args,
            Console.Out,
            Console.Error,
            Directory.GetCurrentDirectory());
}
