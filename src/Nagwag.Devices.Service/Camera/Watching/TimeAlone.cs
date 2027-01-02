namespace Nagwag.Devices.Service.Camera.Watching;

/// <summary>
/// Counts how long the camera was open by one sensor alone, whichever it was, so that no hour has more than
/// <see cref="WatchLease.AnHourAlone" /> of it.
/// </summary>
internal sealed class TimeAlone(TimeProvider clock)
{
    private static readonly TimeSpan OneHour = TimeSpan.FromHours(1);

    /// <summary>
    /// How long one stretch takes in what is added. Time comes back a stretch at a time, so the camera doesn't open and
    /// close again for each second that turns an hour old.
    /// </summary>
    private static readonly TimeSpan StretchOf = TimeSpan.FromMinutes(1);

    private readonly List<Stretch> _stretches = [];

    /// <summary>How much of this hour's time one sensor alone still has.</summary>
    public TimeSpan FindLeft()
    {
        var used = _stretches.Where(IsOfThisHour).Aggregate(TimeSpan.Zero, (sum, one) => sum + one.Open);
        var left = WatchLease.AnHourAlone - used;
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }

    /// <summary>Adds time the camera was open until now.</summary>
    public void Add(TimeSpan open)
    {
        if (open <= TimeSpan.Zero) return;

        _stretches.RemoveAll(one => !IsOfThisHour(one));
        if (_stretches is [.., var last] && clock.GetElapsedTime(last.Since) < StretchOf)
            _stretches[^1] = last with { Open = last.Open + open };
        else
            _stretches.Add(new Stretch(clock.GetTimestamp(), open));
    }

    /// <summary>Whether any of this may be less than an hour old. The last of it came up to a stretch later.</summary>
    private bool IsOfThisHour(Stretch one) => clock.GetElapsedTime(one.Since) < OneHour + StretchOf;

    /// <summary>Time the camera was open, with the moment the first of it was added.</summary>
    private readonly record struct Stretch(long Since, TimeSpan Open);
}
