using System.Collections.Concurrent;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Starting.Sections.Finding;
using Nagwag.Bench.Cli.Warming;
using Nagwag.Bench.Cli.Warming.Waiting;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Maybe;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Recovery;

namespace Nagwag.Bench.Cli.Tests.Warming.Waiting;

/// <summary>
/// The chat waits until the person finder can look, and never longer than its two tries. The finder here is a stand-in.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class FinderWaitTests
{
    private const string Row = "  RF-DETR         starting";
    private const string NotWorking = "The person finder isn't working. I'm still watching without it.";

    private readonly FakeTimeProvider _clock = new();
    private readonly ConcurrentQueue<TaskCompletionSource<ISpotter>> _makings = new();
    private readonly ConcurrentQueue<char> _keys = new();
    private readonly StringWriter _screen = new();
    private readonly List<string> _said = [];

    /// <summary>While it starts the person reads so, and the wait ends as soon as it can look.</summary>
    [Test]
    public async Task OneThatStartsLate_IsWaitedFor()
    {
        await using var finder = MakeFinder();
        var waiting = WaitAsync(finder);
        var making = await NextMakingAsync(1);
        _clock.Advance(RecoveringSpotter.LongestMaking - TimeSpan.FromSeconds(1));
        await Task.Delay(100);
        Assert.That((waiting.IsCompleted, _screen.ToString()), Is.EqualTo((false, Row)));

        making.SetResult(new PretendSpotter(_clock));

        Assert.That(await waiting, Is.EqualTo(FinderStart.Works));
        finder.SayIn(_said.Add);
        Assert.That(_said, Is.Empty);
    }

    /// <summary>A start over its time is tried again at once, and the second one counts.</summary>
    [Test]
    public async Task OneThatStartsAtTheSecondTry_Works()
    {
        await using var finder = MakeFinder();
        var waiting = WaitAsync(finder);
        await NextMakingAsync(1);

        _clock.Advance(RecoveringSpotter.LongestMaking);
        (await NextMakingAsync(2)).SetResult(new PretendSpotter(_clock));

        Assert.That(await waiting, Is.EqualTo(FinderStart.Works));
        finder.SayIn(_said.Add);
        Assert.That(_said, Is.Empty);
    }

    /// <summary>After two failed starts the chat opens without it, and the person reads that once.</summary>
    [Test]
    public async Task OneThatNeverStarts_IsSaidOnce_OnceTheChatIsThere()
    {
        await using var finder = MakeFinder();
        var waiting = WaitAsync(finder);
        (await NextMakingAsync(1)).SetException(new IOException());
        (await NextMakingAsync(2)).SetException(new IOException());

        Assert.That(await waiting, Is.EqualTo(FinderStart.NotWorking));
        finder.SayIn(_said.Add);
        Assert.That(_said, Is.EqualTo(new[] { NotWorking }));
    }

    /// <summary>Where nothing looks by itself nobody waits, reads a row or loads a thing.</summary>
    [Test]
    public async Task WhereNothingLooks_NobodyWaits()
    {
        await using var finder = MakeFinder();

        Assert.That(await WaitAsync(finder, looks: false), Is.EqualTo(FinderStart.NotNeeded));
        Assert.That((_screen.ToString(), _makings.Count), Is.EqualTo(("", 0)));
    }

    /// <summary>Typing exit ends the wait, and so does Ctrl+C. Another line doesn't.</summary>
    [TestCase("hello\rexiy\bt\r", false)]
    [TestCase("hello\r", true)]
    public async Task ThePerson_CanLeaveWhileItStarts(string typed, bool pressesCtrlC)
    {
        using var key = new CancellationTokenSource();
        await using var finder = MakeFinder();
        var waiting = WaitAsync(finder, stop: key.Token);
        await NextMakingAsync(1);

        foreach (var letter in typed) _keys.Enqueue(letter);
        if (pressesCtrlC)
        {
            await Task.Delay(150);
            Assert.That(waiting.IsCompleted, Is.False, "another line ended it");
            await key.CancelAsync();
        }

        Assert.That(await waiting.WaitAsync(TimeSpan.FromSeconds(10)), Is.EqualTo(FinderStart.Left));
        Assert.That(_makings, Has.Count.EqualTo(1));
    }

    /// <summary>On a terminal the row goes again, since the chat's own table has it. A file keeps it.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task TheRow_MakesPlaceForTheChatsTable(bool canRedraw)
    {
        await using var finder = MakeFinder();
        var waiting = WaitAsync(finder, canRedraw: canRedraw);
        (await NextMakingAsync(1)).SetResult(new PretendSpotter(_clock));
        await waiting;

        var after = canRedraw ? $"\r{new string(' ', Row.Length)}\r" : Environment.NewLine;
        Assert.That(_screen.ToString(), Is.EqualTo(Row + after));
    }

    private PersonFinder MakeFinder() => new(new SpotterOptions(), new MaybePersonOptions(), (_, _) =>
    {
        var making = new TaskCompletionSource<ISpotter>();
        _makings.Enqueue(making);
        return making.Task;
    }, _clock);

    private Task<FinderStart> WaitAsync(PersonFinder finder, bool looks = true, bool canRedraw = true,
        CancellationToken stop = default)
    {
        var exit = new TypedExit(() => _keys.TryDequeue(out var letter) ? letter : null);
        var wait = new FinderWait(_screen, canRedraw, exit);
        return wait.ForAsync(finder, PersonFinderTests.PackThatLooks(looks), NullLogger.Instance, stop);
    }

    /// <summary>The making with this number, once it has begun.</summary>
    private async Task<TaskCompletionSource<ISpotter>> NextMakingAsync(int number)
    {
        using var patience = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (_makings.Count < number) await Task.Delay(5, patience.Token);
        // Its time limit begins just after it does, so the clock may not move before that.
        await Task.Delay(50, patience.Token);
        return _makings.ElementAt(number - 1);
    }
}
