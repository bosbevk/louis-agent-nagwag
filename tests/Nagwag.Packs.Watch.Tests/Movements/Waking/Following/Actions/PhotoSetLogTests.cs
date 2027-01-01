using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Doing;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Actions;

/// <summary>The log's line of a set of photos says how they really went.</summary>
public sealed class PhotoSetLogTests
{
    /// <summary>A strip is told by its rows, and single pictures of no strip blame no finder.</summary>
    [TestCase(DoingWay.FilmStrip, 4, 2, "one strip, 2 rows of 2")]
    [TestCase(DoingWay.FilmStrip, 3, 3, "one strip, one row")]
    [TestCase(DoingWay.Separate, 5, null, "5 pictures (no strip was made of them)")]
    [TestCase(DoingWay.Collage, 4, null, "one collage")]
    public async Task ASet_IsToldAsItWent(DoingWay way, int photos, int? columns, string told)
    {
        var (log, sent) = (new KeptLog<AwakeWatch>(), Questions.About(photos, way) with { Columns = columns });

        await new PhotoSetLog(log).WriteWhenReadAsync(Task.CompletedTask, DateTimeOffset.UnixEpoch, sent, sent,
            sawNobody: true, new FakeTimeProvider(), CancellationToken.None);

        Assert.That(log.Lines.Single().Text, Does.Contain($"went to the Looking agent as {told}. It was read"));
    }

    /// <summary>A reading that was called off is no news of how the photos went.</summary>
    [Test]
    public async Task ASetThatWasCalledOff_IsNotWritten()
    {
        var (log, sent) = (new KeptLog<AwakeWatch>(), Questions.About(5, DoingWay.Separate));
        var stop = new CancellationToken(canceled: true);

        await new PhotoSetLog(log).WriteWhenReadAsync(Task.FromCanceled(stop), DateTimeOffset.UnixEpoch, sent, sent,
            sawNobody: false, new FakeTimeProvider(), stop);

        Assert.That(log.Lines, Is.Empty);
    }
}
