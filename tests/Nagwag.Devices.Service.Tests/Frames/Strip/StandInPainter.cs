using Nagwag.Devices.Service.Frames.Strip;
using Nagwag.Devices.Service.Frames.Strip.Words;

namespace Nagwag.Devices.Service.Tests.Frames.Strip;

/// <summary>
/// A painter that does what the test tells it, and keeps what it was asked, on which thread, and how many drew at once.
/// </summary>
internal sealed class StandInPainter(Func<CancellationToken, PaintedStrip> paint) : IStripPainter
{
    private readonly SemaphoreSlim _began = new(0);
    private readonly SemaphoreSlim _ended = new(0);
    private int _calls;
    private int _drawing;
    private int _mostAtOnce;

    /// <summary>How often it was asked.</summary>
    public int Calls => Volatile.Read(ref _calls);

    /// <summary>The most drawings that ran at the same time.</summary>
    public int MostAtOnce => Volatile.Read(ref _mostAtOnce);

    /// <summary>The words it was last given.</summary>
    public StripWords? LastWords { get; private set; }

    /// <summary>Whether the last drawing had a thread of its own that keeps no program alive.</summary>
    public bool HadItsOwnThread { get; private set; }

    /// <summary>Does what the test told it, and says when it began and when it ended.</summary>
    public PaintedStrip Paint(ReadOnlyMemory<byte> jpeg, StripWords words, CancellationToken token)
    {
        var now = Interlocked.Increment(ref _drawing);
        InterlockedMax(now);
        Interlocked.Increment(ref _calls);
        LastWords = words;
        HadItsOwnThread = Thread.CurrentThread is { IsThreadPoolThread: false, IsBackground: true };
        _began.Release();
        try
        {
            return paint(token);
        }
        finally
        {
            Interlocked.Decrement(ref _drawing);
            _ended.Release();
        }
    }

    /// <summary>Waits until a drawing has begun.</summary>
    public async Task WaitUntilBegunAsync() =>
        Assert.That(await _began.WaitAsync(FrameStripRig.Patience).ConfigureAwait(false), Is.True, "no drawing began");

    /// <summary>Waits until a drawing has ended.</summary>
    public async Task WaitUntilEndedAsync() =>
        Assert.That(await _ended.WaitAsync(FrameStripRig.Patience).ConfigureAwait(false), Is.True, "no drawing ended");

    /// <summary>Keeps the highest number of drawings seen at once.</summary>
    private void InterlockedMax(int now)
    {
        var most = Volatile.Read(ref _mostAtOnce);
        while (now > most)
        {
            var seen = Interlocked.CompareExchange(ref _mostAtOnce, now, most);
            if (seen == most)
                return;

            most = seen;
        }
    }
}
