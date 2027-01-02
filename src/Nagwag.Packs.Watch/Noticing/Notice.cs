namespace Nagwag.Packs.Watch.Noticing;

/// <summary>Something worth telling about the Eye's sensors. Every time in it is in UTC.</summary>
/// <param name="By">Which sensor it is about, or both.</param>
internal abstract record Notice(NoticingSensors By)
{
    /// <summary>
    /// A sensor noticed something, first heard of at this time, or both did at once. Neither can tell who or what.
    /// </summary>
    internal sealed record Movement(DateTimeOffset At, NoticingSensors By) : Notice(By)
    {
        /// <summary>Whether it was there in each sensor's very first reading, so nobody knows when it began.</summary>
        public bool IsFromTheStart { get; init; }
    }

    /// <summary>
    /// The other sensor noticed something soon after a movement began, so it belongs to that one, and this is its time.
    /// </summary>
    internal sealed record Joined(DateTimeOffset MovementAt, NoticingSensors By) : Notice(By)
    {
        /// <summary>Whether it was there in this sensor's very first reading.</summary>
        public bool IsFromTheStart { get; init; }
    }

    /// <summary>The sensor hasn't been read since this time, so something may be missed.</summary>
    internal sealed record CantHear(DateTimeOffset Since, NoticingSensors By) : Notice(By)
    {
        /// <summary>When the Eye last answered, or none while it answers and only its sensors are silent.</summary>
        public DateTimeOffset? EyeSilentSince { get; init; }
    }

    /// <summary>The Eye answers again after a silence, even if it has no sensor reading.</summary>
    internal sealed record AnswersAgain(DateTimeOffset At, NoticingSensors By) : Notice(By);

    /// <summary>After it was told that the sensor can't be heard, it is heard again from this time.</summary>
    internal sealed record HeardAgain(DateTimeOffset At, NoticingSensors By) : Notice(By);

    /// <summary>Between these two times the sensor wasn't read, so something may have been missed.</summary>
    internal sealed record Gap(DateTimeOffset From, DateTimeOffset To, NoticingSensors By) : Notice(By);
}
