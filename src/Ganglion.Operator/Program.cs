namespace Ganglion.Operator;

public static class Program
{
    public static int Main(
        string[] args) =>
        GanglionOperator.Run(
            args,
            Console.In,
            Console.Out,
            Console.Error);
}
