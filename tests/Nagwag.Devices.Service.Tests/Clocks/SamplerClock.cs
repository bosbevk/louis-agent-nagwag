namespace Nagwag.Devices.Service.Tests.Clocks;

/// <summary>
/// The presence sampler's own view of a test's clock, which knows when the sampler is through with a reading: stamped,
/// and whatever it changed queued. A reading that changes nothing gives no other sign of that.
/// </summary>
/// <seealso href="https://learn.microsoft.com/dotnet/api/system.threading.asynclocal-1.-ctor">Microsoft Learn: AsyncLocal, told of each change of its value on any thread</seealso>
internal sealed class SamplerClock : TimeProvider
{
    private readonly TimeProvider _clock;
    private readonly AsyncLocal<Round?> _round;
    private int _roundsEnded;

    /// <summary>The sampler's view of this clock.</summary>
    public SamplerClock(TimeProvider clock)
    {
        _clock = clock;
        _round = new AsyncLocal<Round?>(changed => End(changed.PreviousValue));
    }

    /// <summary>How many readings the sampler is through with, those that failed or came too late included.</summary>
    public int RoundsEnded => Volatile.Read(ref _roundsEnded);

    /// <summary>The time, which the sampler asks for once a reading, to stamp it.</summary>
    public override DateTimeOffset GetUtcNow()
    {
        // The mark belongs to the sampler's own flow, so .NET takes it off this thread only once the sampler waits
        // again, and by then it has queued what the reading changed.
        _round.Value = new Round();
        return _clock.GetUtcNow();
    }

    /// <inheritdoc />
    public override long TimestampFrequency => _clock.TimestampFrequency;

    /// <inheritdoc />
    public override long GetTimestamp() => _clock.GetTimestamp();

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        _clock.CreateTimer(callback, state, dueTime, period);

    /// <summary>Counts a round once, though the start of the next one still carries its mark.</summary>
    private void End(Round? round)
    {
        if (round?.TryEnd() == true)
            Interlocked.Increment(ref _roundsEnded);
    }

    /// <summary>The mark of one reading, from its stamp on.</summary>
    private sealed class Round
    {
        private int _ended;

        /// <summary>Ends it, unless it ended before.</summary>
        public bool TryEnd() => Interlocked.Exchange(ref _ended, 1) == 0;
    }
}
