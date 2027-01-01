namespace Nagwag.Packs.Watch.Movements.Waking.Following.News;

/// <summary>
/// Where the packets' readers leave what they saw until the waking's one loop takes it in, since only that loop may
/// hold anything against the visit.
/// </summary>
internal sealed class PacketNewsBox
{
    private readonly Lock _gate = new();
    private List<PacketNews> _waiting = [];
    private TaskCompletionSource _arrival = NewArrival();

    /// <summary>Hears each time something is left, from whichever thread that was on. It never waits.</summary>
    public Action? Arrived { get; set; }

    /// <summary>Done once something waits here, or may.</summary>
    public Task Arrival
    {
        get
        {
            lock (_gate) return _arrival.Task;
        }
    }

    /// <summary>Leaves it here for the loop.</summary>
    public void Put(PacketNews news)
    {
        lock (_gate)
        {
            _waiting.Add(news);
            _arrival.TrySetResult();
        }

        Arrived?.Invoke();
    }

    /// <summary>Has the loop look too when something else than a packet may have news.</summary>
    public void Ring()
    {
        lock (_gate) _arrival.TrySetResult();
        Arrived?.Invoke();
    }

    /// <summary>Takes all that waits, the oldest photo first.</summary>
    public IReadOnlyList<PacketNews> TakeAll()
    {
        lock (_gate)
        {
            if (!_arrival.Task.IsCompleted) return [];

            List<PacketNews> taken = [.. _waiting.OrderBy(one => one.At)];
            (_waiting, _arrival) = ([], NewArrival());
            return taken;
        }
    }

    private static TaskCompletionSource NewArrival() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
