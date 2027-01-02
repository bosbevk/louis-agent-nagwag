using System.Text;
using Nagwag.Packs.Watch.Movements.Waking.Told.Asking;
using static Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding.WrittenEvents;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding.Visitors;

/// <summary>The photo of an earlier day that a question is about, found in the events on the disk.</summary>
public sealed class EarlierPhotoTests
{
    private const string Question = "what was the man in the blue shirt holding?";
    private static readonly DateTime NewYear = new(2027, 1, 1, 13, 0, 0);

    /// <summary>It is the photo itself, of the event and day that fit, and another event that fits is said.</summary>
    [Test]
    public void TheManOfYesterday_IsFoundByHisClothes()
    {
        using var events = new WrittenEvents();
        events.PlantPhotos("09-00-00", [0], Wearing("red", "dress"));
        events.PlantPhotos("10-00-00", [0], Wearing("blue", "shirt"));
        var alone = Find(events, Question, "yesterday");
        events.PlantPhotos("11-00-00", [0], Wearing("blue", "shirt"));

        Assert.That(alone.Photo?.Event, Is.EqualTo("2026-12-31 10-00-00"));
        Assert.That(Encoding.ASCII.GetString(alone.Photo!.Photo.Jpeg.Span), Is.EqualTo(PhotoBytes));
        Assert.That(alone.Said, Is.Empty);
        Assert.That(Find(events, Question, "yesterday").Said, Does.Contain("other events of that day too: 1."));
    }

    /// <summary>Other clothes and another day each give no photo, and say so.</summary>
    [TestCase("what was the man in the green coat holding?", "yesterday")]
    [TestCase(Question, "2026-12-30")]
    public void WhereNobodyFits_ThereIsNoPhoto(string question, string day)
    {
        using var events = new WrittenEvents();
        events.PlantPhotos("10-00-00", [0], Wearing("blue", "shirt"));

        var found = Find(events, question, day);

        Assert.That(found.Photo, Is.Null);
        Assert.That(found.Said, Does.StartWith("No kept photo fits."));
    }

    private static EarlierPhoto Find(WrittenEvents events, string question, string day) =>
        EarlierPhoto.Find(events.Pictures, question, day, NewYear, CancellationToken.None);
}
