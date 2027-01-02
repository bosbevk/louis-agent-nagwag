using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Following.Actions;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Reading.Doing.Asking;
using Nagwag.Packs.Watch.Tests.Reading.Doing;
using Nagwag.Packs.Watch.Tests.Speaking.Voices;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Actions;

/// <summary>The log's line of a set of photos says how they really went.</summary>
public sealed class PhotoSetLogTests
{
    /// <summary>A strip with a close-up is told by its rows, and only one without says why it has none.</summary>
    [TestCase(DoingWay.FilmStrip, 4, 2, true, "one strip, 2 rows of 2")]
    [TestCase(DoingWay.FilmStrip, 3, 3, true, "one strip, one row")]
    [TestCase(DoingWay.FilmStrip, 3, 3, false, "one strip, no close-up (somebody was found and none was cut), one row")]
    [TestCase(DoingWay.Separate, 5, null, false, "5 pictures (no strip was made of them)")]
    [TestCase(DoingWay.Collage, 4, null, false, "one collage")]
    public async Task ASet_IsToldAsItWent(DoingWay way, int photos, int? columns, bool hasCloseUp, string told)
    {
        var log = new KeptLog<AwakeWatch>();
        var closeUp = new CloseUp(new PictureToRead(new byte[] { 1 }, null), "person", 87, 14, 48, 1);
        var sent = Questions.About(photos, way) with
        {
            Columns = columns,
            CloseUps = hasCloseUp ? [closeUp] : []
        };

        await new PhotoSetLog(log).WriteWhenReadAsync(Task.CompletedTask, DateTimeOffset.UnixEpoch, sent,
            AwakeLogMessage.NoneCut, new FakeTimeProvider(), CancellationToken.None);

        Assert.That(log.Lines.Single().Text, Does.Contain($"went to the Looking agent as {told}. It was read"));
    }

    /// <summary>A reading that was called off is no news of how the photos went.</summary>
    [Test]
    public async Task ASetThatWasCalledOff_IsNotWritten()
    {
        var (log, sent) = (new KeptLog<AwakeWatch>(), Questions.About(5, DoingWay.Separate));
        var stop = new CancellationToken(canceled: true);

        await new PhotoSetLog(log).WriteWhenReadAsync(Task.FromCanceled(stop), DateTimeOffset.UnixEpoch, sent,
            AwakeLogMessage.NoCloseUp, new FakeTimeProvider(), stop);

        Assert.That(log.Lines, Is.Empty);
    }
}
