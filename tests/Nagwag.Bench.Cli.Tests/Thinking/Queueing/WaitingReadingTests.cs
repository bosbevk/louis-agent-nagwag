using Microsoft.Extensions.AI;
using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Thinking.Queueing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.Failures;

namespace Nagwag.Bench.Cli.Tests.Thinking.Queueing;

/// <summary>
/// A reading that waits for a model on this computer has all its time once the model begins on it, so no photo is lost
/// because something else was asked first.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class WaitingReadingTests
{
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(20);

    /// <summary>The smallest thing that starts and ends as a JPEG does.</summary>
    private static readonly PictureToRead Photo = new(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 1, 0xFF, 0xD9 }, null);

    private readonly FakeTimeProvider _clock = new();
    private readonly QuestionLine _line = new();
    private readonly SilentModel _model = new();

    /// <summary>One photo has 20 seconds and somebody's hands have 5, from when the model begins on them.</summary>
    [TestCase(false, 20)]
    [TestCase(true, 5)]
    public async Task TheWait_TakesNothingOffItsTime(bool isOfHands, int seconds)
    {
        await _line.EnterAsync(look: null, CancellationToken.None);
        var reading = Read(isOfHands);
        _clock.Advance(TimeSpan.FromSeconds(50));
        var wasGivenUp = reading.IsCompleted;
        _line.Leave();
        var asked = await _model.Asked.WaitAsync(Soon);

        _clock.Advance(TimeSpan.FromSeconds(seconds) - TimeSpan.FromTicks(1));
        var before = asked.IsCancellationRequested;
        _clock.Advance(TimeSpan.FromTicks(1));

        Assert.That((wasGivenUp, before, asked.IsCancellationRequested), Is.EqualTo((false, false, true)));
        Assert.That(await WhyAsync(reading), Is.EqualTo(ReadingFailure.TimedOut));
    }

    /// <summary>A reading that nobody gets to in a minute is given up, and leaves the line to the next.</summary>
    [Test]
    public async Task AWaitOfAMinute_IsGivenUp()
    {
        await _line.EnterAsync(look: null, CancellationToken.None);
        var reading = Read(isOfHands: false);

        _clock.Advance(TimeSpan.FromMinutes(1) - TimeSpan.FromTicks(1));
        var before = reading.IsCompleted;
        _clock.Advance(TimeSpan.FromTicks(1));
        var why = await WhyAsync(reading);
        _line.Leave();
        await _line.EnterAsync(look: null, CancellationToken.None).WaitAsync(Soon);

        Assert.That((before, why, _model.Asked.IsCompleted), Is.EqualTo((false, ReadingFailure.TimedOut, false)));
    }

    /// <summary>Time that went by before the wait is time the reading has used.</summary>
    [Test]
    public async Task TimeUsedBeforeTheWait_Counts()
    {
        using var late = new LateClient(new OneAtATimeClient(_model, _line), _clock);
        var reading = new PictureReader(late, ReadingLimits.Default, _clock).ReadAsync([Photo], CancellationToken.None);
        var asked = await _model.Asked.WaitAsync(Soon);

        _clock.Advance(TimeSpan.FromSeconds(8) - TimeSpan.FromTicks(1));
        var before = asked.IsCancellationRequested;
        _clock.Advance(TimeSpan.FromTicks(1));

        Assert.That((before, asked.IsCancellationRequested), Is.EqualTo((false, true)));
        Assert.That(await WhyAsync(reading), Is.EqualTo(ReadingFailure.TimedOut));
    }

    /// <summary>A reading of one photo, or of a close-up of hands, by a model that is asked in turn.</summary>
    private Task Read(bool isOfHands)
    {
        var reader = new PictureReader(new OneAtATimeClient(_model, _line), ReadingLimits.Default, _clock);
        return isOfHands
            ? reader.ReadHandsAsync(Photo, ReasoningEffort.None, CancellationToken.None)
            : reader.ReadAsync([Photo], CancellationToken.None);
    }

    /// <summary>Why this reading came to nothing.</summary>
    private static async Task<ReadingFailure?> WhyAsync(Task reading)
    {
        try
        {
            await reading.WaitAsync(Soon);
            return null;
        }
        catch (ReadingFailedException failure)
        {
            return failure.Why;
        }
    }

    /// <summary>A client that asks only 12 seconds after it was asked.</summary>
    private sealed class LateClient(IChatClient inner, FakeTimeProvider clock) : DelegatingChatClient(inner)
    {
        /// <inheritdoc />
        public override Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            clock.Advance(TimeSpan.FromSeconds(12));
            return base.GetResponseAsync(messages, options, cancellationToken);
        }
    }
}
