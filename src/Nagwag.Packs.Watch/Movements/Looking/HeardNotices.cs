using System.Threading.Channels;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Packs.Watch.Movements.Looking;

/// <summary>
/// What was noticed and waits for the waking's one loop, in its order, and with it each end of quiet. Whoever leaves
/// something here never waits.
/// </summary>
/// <param name="clock">The time.</param>
internal sealed class HeardNotices(TimeProvider clock)
{
    /// <summary>What was noticed, with nothing in a notice's place where quiet ended.</summary>
    private readonly Channel<Notice?> _waiting = Channel.CreateUnbounded<Notice?>(new() { SingleReader = true });

    /// <summary>Leaves this for the loop.</summary>
    public void Add(Notice notice) => _waiting.Writer.TryWrite(notice);

    /// <summary>Leaves word that quiet is over.</summary>
    public void AddQuietOver() => _waiting.Writer.TryWrite(null);

    /// <summary>Nothing more will be noticed.</summary>
    public void Complete() => _waiting.Writer.TryComplete();

    /// <summary>Hands on all that waits, in its order.</summary>
    /// <param name="hear">Takes what was noticed.</param>
    /// <param name="hearQuietOver">Hears that quiet is over.</param>
    public void TakeAll(Action<Notice> hear, Action hearQuietOver)
    {
        while (_waiting.Reader.TryRead(out var notice))
        {
            if (notice is not null) hear(notice);
            else hearQuietOver();
        }
    }

    /// <summary>Waits until something is noticed or this time is over, and says no once nothing more will be.</summary>
    public async Task<bool> WaitForMoreAsync(TimeSpan? longest, CancellationToken stop)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop);
        var noticed = _waiting.Reader.WaitToReadAsync(either.Token).AsTask();
        if (longest is not { } wait) return await noticed;

        // A delay counts whole milliseconds and is over at once with less than one, which would be no wait at all.
        var whole = TimeSpan.FromMilliseconds(Math.Ceiling(wait.TotalMilliseconds));
        var first = await Task.WhenAny(noticed, Task.Delay(whole, clock, either.Token));
        var goesOn = first != noticed || await noticed;
        await either.CancelAsync();
        return goesOn;
    }
}
