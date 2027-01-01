using System.Collections.Concurrent;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Bar;

namespace Nagwag.Bench.Cli.Tests.Bar;

/// <summary>When the bar is drawn: at the start, on a change, at most once a second, never where it can't be.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class BottomBarTests
{
    private readonly FakeTimeProvider _clock = new();
    private readonly PretendCount _photos = new();
    private readonly ConcurrentQueue<string> _drawn = new();
    private volatile string _spent = "Spent: R0";
    private volatile bool _hasPlace = true;
    private (int Width, int Height) _size = (120, 40);

    /// <summary>It stands there as the chat opens, and is drawn again only when the money or photos changed.</summary>
    [Test]
    public async Task TheBar_IsDrawnAgain_OnlyWhenItChanged()
    {
        await using var bar = Make();
        bar.Start();
        await PassSecondsAsync(3);

        _spent = "Spent: R0,42";
        await PassSecondsAsync(1);
        _photos.Tally = new PhotoTally(10, 3, "network", false);
        await PassSecondsAsync(2);
        await bar.DisposeAsync();

        Assert.That(_drawn, Is.EqualTo(new[]
        {
            "Spent: R0", "Spent: R0,42", "Spent: R0,42 · Photos lost: 3 of 10, 70% success (network)", ""
        }));
    }

    /// <summary>Many changes within a second are one drawing, with the newest.</summary>
    [Test]
    public async Task ManyChangesInASecond_AreOneDrawing()
    {
        await using var bar = Make();
        bar.Start();
        await PassSecondsAsync(1);

        for (var cents = 1; cents <= 9; cents++) _spent = $"Spent: R0,0{cents}";
        await PassSecondsAsync(1);
        await bar.DisposeAsync();

        Assert.That(_drawn, Is.EqualTo(new[] { "Spent: R0", "Spent: R0,09", "" }));
    }

    /// <summary>A window of another size has another last row, so the same words are drawn there.</summary>
    [Test]
    public async Task AnotherWindow_HasItDrawnAgain()
    {
        await using var bar = Make();
        bar.Start();
        await PassSecondsAsync(1);

        _size = (120, 50);
        await PassSecondsAsync(2);
        await bar.DisposeAsync();

        Assert.That(_drawn, Is.EqualTo(new[] { "Spent: R0", "Spent: R0", "" }));
    }

    /// <summary>A chat with no place for it breaks nothing, and gets the bar once there is one.</summary>
    [Test]
    public async Task WithNoPlace_NothingBreaks_AndItComesLater()
    {
        _hasPlace = false;
        await using var bar = Make();
        bar.Start();
        await PassSecondsAsync(2);
        var plain = _drawn.ToArray();

        _hasPlace = true;
        await PassSecondsAsync(1);
        await bar.DisposeAsync();

        Assert.Multiple(() =>
        {
            Assert.That(plain, Is.Empty);
            Assert.That(_drawn, Is.EqualTo(new[] { "Spent: R0", "" }));
        });
    }

    /// <summary>One that never started, as with a single question, ends at once and draws nothing.</summary>
    [Test]
    public async Task OneNeverStarted_DrawsNothing()
    {
        await Make().DisposeAsync();

        Assert.That(_drawn, Is.Empty);
    }

    /// <summary>A bar over this test's money, photos and screen.</summary>
    private BottomBar Make() => new(() => () => _spent, _photos, TrySet, () => _size, _clock);

    /// <summary>The chat's place for the bar.</summary>
    private bool TrySet(string text)
    {
        if (!_hasPlace) return false;
        _drawn.Enqueue(text);
        return true;
    }

    /// <summary>Lets this many seconds go by, each only once the bar has looked in the one before.</summary>
    private async Task PassSecondsAsync(int seconds)
    {
        await UntilLookedAsync(1);
        for (var second = 0; second < seconds; second++)
        {
            var looks = _photos.Reads;
            _clock.Advance(TimeSpan.FromSeconds(1));
            await UntilLookedAsync(looks + 1);
        }
    }

    /// <summary>Waits, in real time and no longer than a test may, until the bar has looked this often.</summary>
    private async Task UntilLookedAsync(int looks)
    {
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (_photos.Reads < looks && !patience.IsCancellationRequested)
            await Task.Delay(TimeSpan.FromMilliseconds(5), CancellationToken.None);
    }

    /// <summary>A count a test sets, that says how often it was read.</summary>
    private sealed class PretendCount : IPhotoCount
    {
        private readonly Lock _gate = new();
        private PhotoTally _tally;
        private int _reads;

        /// <summary>How often the bar has looked.</summary>
        public int Reads
        {
            get
            {
                lock (_gate) return _reads;
            }
        }

        /// <summary>The count as the test has it.</summary>
        public PhotoTally Tally
        {
            set
            {
                lock (_gate) _tally = value;
            }
        }

        /// <inheritdoc />
        public PhotoTally Read()
        {
            lock (_gate)
            {
                _reads++;
                return _tally;
            }
        }
    }
}
