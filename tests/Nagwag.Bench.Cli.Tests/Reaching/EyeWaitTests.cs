using System.Net.Sockets;
using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Reaching;
using Nagwag.Bench.Cli.Reaching.Waiting;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;
using Nagwag.Devices.Contract.Health.Reporting;
using Nagwag.Packs.Watch.Health;

namespace Nagwag.Bench.Cli.Tests.Reaching;

/// <summary>
/// The chat's start with an Eye that isn't on: it says so once and goes on by itself when the Eye answers, unless
/// waiting can't mend what is wrong, nobody is there to wait, or the person stops it.
/// </summary>
public sealed class EyeWaitTests
{
    private static readonly HealthRead Silent = HealthRead.Unread(new SocketException());

    private static readonly HealthRead Up = HealthRead.Of(new HealthReply(default, default, [], null, [], [],
        default, null, null!));

    private readonly FakeTimeProvider _clock = new();
    private readonly Queue<LineOutcome> _lines = new();
    private readonly Queue<HealthRead> _reads = new();
    private readonly List<TimeSpan> _waits = [];
    private int _linesAsked;
    private int _said;

    [SetUp]
    public void Forget()
    {
        _lines.Clear();
        _reads.Clear();
        _waits.Clear();
        (_linesAsked, _said) = (0, 0);
    }

    [Test]
    public async Task AnEyeThatIsNeverOn_IsSaidOnce_AndTriedWithAGrowingWait_UntilStopped()
    {
        using var stop = new CancellationTokenSource();

        var waiting = Wait(keepsTrying: true, stop.Token);
        foreach (var seconds in new[] { 2, 4, 8, 16, 30, 30 })
            await PassAsync(waiting, TimeSpan.FromSeconds(seconds));
        await stop.CancelAsync();

        Assert.Multiple(() =>
        {
            Assert.That(async () => await waiting, Throws.InstanceOf<OperationCanceledException>());
            Assert.That(_said, Is.EqualTo(1));
            Assert.That(_linesAsked, Is.EqualTo(7));
        });
    }

    [Test]
    public async Task AnEyeThatComesOnAfterAWhile_IsHad()
    {
        Script((LineOutcome.NotReached, Silent), (LineOutcome.Opened, Silent), (LineOutcome.AlreadyOpen, Up));

        var waiting = Wait(keepsTrying: true);
        await PassAsync(waiting, TimeSpan.FromSeconds(2));
        await PassAsync(waiting, TimeSpan.FromSeconds(4));
        var arrival = await waiting.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.That((arrival.Opening, arrival.HasOpenedTheLine, _said), Is.EqualTo((Up, true, 1)));
    }

    [Test]
    public async Task ABoardThatGoesAwayAgain_WhileWaiting_IsWaitedForStill()
    {
        Script((LineOutcome.Opened, Silent), (LineOutcome.NotReached, Silent), (LineOutcome.Opened, Up));

        var waiting = Wait(keepsTrying: true);
        await PassAsync(waiting, TimeSpan.FromSeconds(2));
        await PassAsync(waiting, TimeSpan.FromSeconds(4));
        var arrival = await waiting.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.That((arrival.Line, arrival.Opening, _said), Is.EqualTo((LineOutcome.Opened, Up, 1)));
    }

    /// <summary>A question, or input from elsewhere: nobody waits, and it ends after the one try.</summary>
    [Test]
    public async Task WithNobodyToWait_TheOneTryIsAll()
    {
        Script((LineOutcome.NotReached, Silent));

        var arrival = await Wait(keepsTrying: false).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.That((arrival.Opening, _linesAsked, _said), Is.EqualTo((Silent, 1, 0)));
    }

    [TestCase(nameof(LineOutcome.NoSsh))]
    [TestCase(nameof(LineOutcome.KeyRefused))]
    [TestCase(nameof(LineOutcome.HostKeyUnknown))]
    [TestCase(nameof(LineOutcome.PortTaken))]
    public async Task WhatWaitingCantMend_EndsAtOnce_WithNothingAsked(string outcome)
    {
        var line = Enum.Parse<LineOutcome>(outcome);
        Script((line, Silent));

        var arrival = await Wait(keepsTrying: true).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.That((arrival.Line, arrival.Opening, _reads.Count, _said),
            Is.EqualTo((line, (HealthRead?)null, 1, 0)));
    }

    /// <summary>An Eye that answered nonsense is on, so waiting for it would mend nothing.</summary>
    [Test]
    public async Task AnAnswerThatIsNoEyes_EndsTheWait()
    {
        var nonsense = HealthRead.Unread(new JsonException());
        Script((LineOutcome.Opened, nonsense));

        var arrival = await Wait(keepsTrying: true).WaitAsync(TimeSpan.FromSeconds(10));

        Assert.That((arrival.Opening, _said), Is.EqualTo((nonsense, 0)));
    }

    /// <summary>Stopped while the Eye is being asked, it ends at once, whenever the answer comes.</summary>
    [Test]
    public async Task StoppedWhileTheEyeIsAsked_ItEndsAtOnce()
    {
        using var stop = new CancellationTokenSource();
        var never = new TaskCompletionSource<HealthRead>();
        var wait = new EyeWait(_ => Task.FromResult(LineOutcome.Opened), () => never.Task, new EyeLineOptions(),
            _clock);

        var waiting = wait.ArriveAsync(keepsTrying: true, () => { }, stop.Token);
        await stop.CancelAsync();

        Assert.That(async () => await waiting.WaitAsync(TimeSpan.FromSeconds(10)),
            Throws.InstanceOf<OperationCanceledException>());
    }

    /// <summary>The script's answers in turn; once it is out, the Eye stays away.</summary>
    private void Script(params (LineOutcome Line, HealthRead Read)[] tries)
    {
        foreach (var (line, read) in tries)
        {
            _lines.Enqueue(line);
            _reads.Enqueue(read);
        }
    }

    private Task<EyeArrival> Wait(bool keepsTrying, CancellationToken stop = default)
    {
        var wait = new EyeWait(_ =>
            {
                _linesAsked++;
                return Task.FromResult(_lines.TryDequeue(out var line) ? line : LineOutcome.NotReached);
            },
            () => Task.FromResult(_reads.TryDequeue(out var read) ? read : Silent), new EyeLineOptions(), _clock);
        return wait.ArriveAsync(keepsTrying, () => _said++, stop);
    }

    /// <summary>Holds that nothing more is tried until this long has passed, then lets it pass.</summary>
    private async Task PassAsync(Task waiting, TimeSpan wait)
    {
        var asked = _linesAsked;
        _clock.Advance(wait - TimeSpan.FromMilliseconds(1));
        await Task.Yield();
        Assert.That((waiting.IsCompleted, _linesAsked), Is.EqualTo((false, asked)), $"before {wait}");

        _clock.Advance(TimeSpan.FromMilliseconds(1));
        for (var looks = 0; looks < 1000 && _linesAsked == asked; looks++)
            await Task.Delay(1);
        Assert.That(_linesAsked, Is.EqualTo(asked + 1), $"after {wait}");
    }
}
