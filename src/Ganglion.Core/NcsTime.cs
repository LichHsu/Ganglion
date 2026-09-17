namespace Ganglion.Core;

public readonly record struct NcsTime(long Nanoseconds) : IComparable<NcsTime>
{
    public static NcsTime Zero => new(0);

    public static NcsTime FromMilliseconds(long milliseconds) =>
        new(checked(milliseconds * 1_000_000L));

    public int CompareTo(NcsTime other) =>
        Nanoseconds.CompareTo(other.Nanoseconds);

    public static NcsTime operator +(NcsTime left, NcsTime right) =>
        new(checked(left.Nanoseconds + right.Nanoseconds));

    public static NcsTime operator -(NcsTime left, NcsTime right) =>
        new(checked(left.Nanoseconds - right.Nanoseconds));

    public static bool operator <(NcsTime left, NcsTime right) => left.Nanoseconds < right.Nanoseconds;
    public static bool operator <=(NcsTime left, NcsTime right) => left.Nanoseconds <= right.Nanoseconds;
    public static bool operator >(NcsTime left, NcsTime right) => left.Nanoseconds > right.Nanoseconds;
    public static bool operator >=(NcsTime left, NcsTime right) => left.Nanoseconds >= right.Nanoseconds;

    public override string ToString() => $"{Nanoseconds}ns";
}
