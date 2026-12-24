namespace Nagwag.Packs.Watch.Noticing;

/// <summary>Something worth telling about the motion sensor. Every time in it is in UTC.</summary>
internal abstract record Notice
{
    /// <summary>The sensor noticed movement, first heard of at this time. It can't tell who or what moved.</summary>
    internal sealed record Movement(DateTimeOffset At) : Notice;

    /// <summary>Nothing has been heard since this time, so a movement may be missed.</summary>
    internal sealed record CantHear(DateTimeOffset Since) : Notice;

    /// <summary>After it was told that nothing is heard, the sensor is heard again from this time.</summary>
    internal sealed record HeardAgain(DateTimeOffset At) : Notice;

    /// <summary>Between these two times there was no reading, so a movement may have been missed.</summary>
    internal sealed record Gap(DateTimeOffset From, DateTimeOffset To) : Notice;
}
