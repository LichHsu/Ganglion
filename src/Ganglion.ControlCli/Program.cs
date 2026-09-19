namespace Ganglion.ControlCli;

public static class Program
{
    public static int Main(string[] args) =>
        GanglionControlCli.Run(args, Console.Out, Console.Error);
}
