namespace Nagwag.Packs.Watch.Movements.Waking.Signs;

/// <summary>
/// Keeps how long the person saw no line while a sensor noticed something, and writes the longest of each visit in the
/// log. It changes nothing of what is told.
/// </summary>
/// <param name="log">Where a visit's longest silence is written.</param>
/// <param name="visitOverAfter">How long nothing is noticed before a visit is over.</param>
/// <param name="clock">The time.</param>
internal sealed class SilenceWatch(AwakeLog log, TimeSpan visitOverAfter, TimeProvider clock)
{
    private readonly Lock _gate = new();

    /// <summary>Since when the person sees nothing; none while no sensor notices anything.</summary>
    private long? _silentFrom;

    /// <summary>The longest silence of this visit; none while there is no visit.</summary>
    private TimeSpan? _longest;

    private ITimer? _end;

    /// <summary>Takes in whether a sensor notices something that the person wants to hear of.</summary>
    public void Hear(bool notices)
    {
        lock (_gate)
        {
            if (notices && _silentFrom is null) Begin();
            if (!notices && _silentFrom is not null) Stop();
        }
    }

    /// <summary>The person got a line, which ends a silence.</summary>
    public void NoteLine()
    {
        lock (_gate)
        {
            if (_silentFrom is null) return;

            Measure();
            _silentFrom = clock.GetTimestamp();
        }
    }

    /// <summary>The visit is over, or the chat is.</summary>
    public void End()
    {
        lock (_gate)
        {
            if (_silentFrom is not null) Measure();
            Write();
        }
    }

    /// <summary>A sensor notices something, in a new visit or in the one that goes on.</summary>
    private void Begin()
    {
        _end?.Dispose();
        _silentFrom = clock.GetTimestamp();
        _longest ??= TimeSpan.Zero;
    }

    /// <summary>The sensors notice nothing any more, and if it stays so the visit is over.</summary>
    private void Stop()
    {
        Measure();
        _silentFrom = null;
        _end = clock.CreateTimer(_ => EndUnlessNoticed(), null, visitOverAfter, Timeout.InfiniteTimeSpan);
    }

    /// <summary>A sensor may have noticed something just as the visit's time was up.</summary>
    private void EndUnlessNoticed()
    {
        lock (_gate)
        {
            if (_silentFrom is null) Write();
        }
    }

    /// <summary>Counts the silence that goes on now.</summary>
    private void Measure()
    {
        var silent = clock.GetElapsedTime(_silentFrom!.Value);
        if (silent > _longest) _longest = silent;
    }

    /// <summary>Writes the visit's longest silence, once, and forgets the visit.</summary>
    private void Write()
    {
        _end?.Dispose();
        if (_longest is { } longest) log.WriteSilence(longest);
        (_end, _silentFrom, _longest) = (null, null, null);
    }
}
