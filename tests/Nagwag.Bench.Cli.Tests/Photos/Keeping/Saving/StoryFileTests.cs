using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Saving;

/// <summary>The story of an event is what the person read in the chat, and nothing more.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class StoryFileTests : IDisposable
{
    private static readonly DateTimeOffset Began = new(2026, 12, 31, 18, 15, 3, TimeSpan.Zero);
    private static readonly TimeZoneInfo Zone = new TwoHoursAhead(Began).LocalTimeZone;

    private readonly string _folder = Directory.CreateTempSubdirectory("story-file-").FullName;

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>
    /// Each line has its own time as the person's clock had it, and after midnight its date. Words that are longer
    /// than the chat's, or that never stood there, are left out.
    /// </summary>
    [Test]
    public void TheStory_IsTheLinesOfTheChat_WithTheirTimes()
    {
        var story = StoryFile.Tell(Event(
            new KeptLine(Began.AddSeconds(2), "A man is at the gate.", "A man in a black shirt.", 1),
            new KeptLine(Began.AddSeconds(5), "The man is at the van.", null, 2) { IsAside = true },
            new KeptLine(Began.AddHours(4), "He left.\nThe gate is open.", null, null)), Zone);

        Assert.That(story, Is.EqualTo("""
            20:15:05  A man is at the gate.
            1 January 00:15:03  He left. The gate is open.

            """.ReplaceLineEndings()));
    }

    /// <summary>A line that was told late stands at its own time, and lines of one time stay as they were told.</summary>
    [Test]
    public void ALineToldLate_StandsAtItsOwnTime()
    {
        var story = StoryFile.Tell(Event(
            new KeptLine(Began.AddSeconds(9), "He went left.", null, 3),
            new KeptLine(Began.AddSeconds(2), "He came in.", null, 1),
            new KeptLine(Began.AddSeconds(9), "It is quiet.", null, null)), Zone);

        Assert.That(story!.Split(Environment.NewLine), Is.EqualTo(new[]
        {
            "20:15:05  He came in.", "20:15:12  He went left.", "20:15:12  It is quiet.", ""
        }));
    }

    /// <summary>With no line of the chat it says when the event began and which sensors noticed it.</summary>
    [TestCase(NoticingSensors.MotionSensor, "The motion sensor noticed something.")]
    [TestCase(NoticingSensors.Radar, "The radar noticed something.")]
    [TestCase(NoticingSensors.MotionSensor | NoticingSensors.Radar,
        "The motion sensor and the radar noticed something.")]
    public void WithNoLineOfTheChat_ItSaysWhatNoticedIt(NoticingSensors by, string noticed)
    {
        var aside = new KeptLine(Began.AddSeconds(5), "Aside.", null, 1) { IsAside = true };
        var expected = $"20:15:03. {noticed} Nothing was written in the chat.{Environment.NewLine}";

        Assert.That(StoryFile.Tell(Event() with { NoticedBy = by }, Zone), Is.EqualTo(expected));
        Assert.That(StoryFile.Tell(Event(aside) with { NoticedBy = by }, Zone), Is.EqualTo(expected));
    }

    /// <summary>Where no sensor noticed it either, as for a photo somebody only asked for, there is no file.</summary>
    [Test]
    public void WithNoLineAndNoSensor_ThereIsNoFile()
    {
        var paths = NewPaths();

        Assert.That(StoryFile.TryWrite(paths, Event() with { NoticedBy = NoticingSensors.None }, Zone), Is.True);

        Assert.That(File.Exists(paths.Story), Is.False);
    }

    /// <summary>A longer story takes the place of the one before, and nothing half written stays.</summary>
    [Test]
    public void ALongerStory_TakesThePlaceOfTheOneBefore()
    {
        var paths = NewPaths();
        var first = new KeptLine(Began, "One.", null, null);

        StoryFile.TryWrite(paths, Event(first), Zone);
        StoryFile.TryWrite(paths, Event(first, first with { Said = "Twee, één." }), Zone);

        Assert.That(File.ReadAllLines(paths.Story), Is.EqualTo(new[] { "20:15:03  One.", "20:15:03  Twee, één." }));
        Assert.That(Directory.GetFiles(_folder, "*", SearchOption.AllDirectories), Has.Length.EqualTo(1));
    }

    /// <summary>A story that can't be written now says so and throws nothing, since it costs no photo.</summary>
    [Test]
    public void AStoryThatCantBeWritten_SaysSo()
    {
        var paths = NewPaths();
        Directory.CreateDirectory(paths.Story);

        Assert.That(StoryFile.TryWrite(paths, Event(new KeptLine(Began, "One.", null, null)), Zone), Is.False);
    }

    private EventPaths NewPaths()
    {
        var paths = EventPaths.OfNew(_folder);
        foreach (var folder in paths.Folders) Directory.CreateDirectory(folder);
        return paths;
    }

    private static KeptEvent Event(params KeptLine[] told) =>
        new(Began, NoticingSensors.Radar, "looker", "manager", []) { Told = told };
}
