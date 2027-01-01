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
    /// <summary>What was noticed. One with no notice says that quiet ended, or only has the loop look round.</summary>
    private readonly Channel<(Notice? Notice, bool EndsQuiet)> _waiting =
        Channel.CreateUnbounded<(Notice?, bool)>(new() { SingleReader = true });

    /// <summary>When the newest movement began, as the ticks of its time in UTC; 0 before the first.</summary>
    private long _newest;

    /// <summary>Leaves this for the loop.</summary>
    public void Add(Notice notice)
    {
        if (notice is Notice.Movement { At.UtcTicks: var at }) Volatile.Write(ref _newest, at);
        _waiting.Writer.TryWrite((notice, false));
    }

    /// <summary>Whether a movement began after this moment, also one that the loop has yet to take.</summary>
    public bool HasMovedSince(DateTimeOffset moment) => Volatile.Read(ref _newest) > moment.UtcTicks;

    /// <summary>Leaves word that quiet is over.</summary>
    public void AddQuietOver() => _waiting.Writer.TryWrite((null, true));

    /// <summary>Has the loop look round, since something else may be due.</summary>
    public void Nudge() => _waiting.Writer.TryWrite((null, false));

    /// <summary>Nothing more will be noticed.</summary>
    public void Complete() => _waiting.Writer.TryComplete();

    /// <summary>Hands on all that waits, in its order.</summary>
    /// <param name="hear">Takes what was noticed.</param>
    /// <param name="hearQuietOver">Hears that quiet is over.</param>
    public void TakeAll(Action<Notice> hear, Action hearQuietOver)
    {
        while (_waiting.Reader.TryRead(out var word))
        {
            if (word.Notice is { } notice) hear(notice);
            if (word.EndsQuiet) hearQuietOver();
        }
    }

    /// <summary>Waits until something is noticed or this time is over, and says no once nothing more will be.</summary>
    public async Task<bool> WaitForMoreAsync(TimeSpan? longest, CancellationToken stop)
    {
        using var either = CancellationTokenSource.CreateLinkedTokenSource(stop);
        var noticed = _waiting.Reader.WaitToReadAsync(either.Token).AsTask();
        if (longest is not { } wait) return await noticed;

        var first = await Task.WhenAny(noticed, Task.Delay(wait, clock, either.Token));
        var goesOn = first != noticed || await noticed;
        await either.CancelAsync();
        return goesOn;
    }
}
