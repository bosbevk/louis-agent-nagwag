using System.Globalization;
using Nagwag.Bench.Cli.Photos.Keeping;
using Nagwag.Bench.Cli.Photos.Keeping.Finding;
using Nagwag.Bench.Cli.Starting.Sections.Keeping;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;
using Nagwag.Packs.Watch.Spotting.Boxes;
using static Nagwag.Bench.Cli.Tests.Telling.Played.PlayedPhoto;

namespace Nagwag.Bench.Cli.Tests.Telling.Played;

/// <summary>
/// Two people who come one after the other, played through the watch and kept on a disk. Whoever asks the record later
/// is given both, whether they came in one event or in two.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class TwoVisitsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("two-visits-").FullName;

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>
    /// One who comes 58 s after the other is in the same event, and one who comes once it was told to be quiet again
    /// is in an event of their own.
    /// </summary>
    [TestCase("19:21:06", "19:21:07.6", false)]
    [TestCase("19:25:38", "19:25:39.6", true)]
    public async Task BothVisitors_AreInTheRecord_WithTheirTimes(string comes, string taken, bool isNewEvent)
    {
        var (found, screen) = await PlayAsync(comes, taken);

        var second = $"2027-01-10 {taken[..8]}";
        string[] events = [.. found.Split('\n').Where(line => line.Contains(": until "))];
        Assert.Multiple(() =>
        {
            Assert.That(screen.Contains("It is quiet again."), Is.EqualTo(isNewEvent));
            Assert.That(events, Has.Length.EqualTo(isNewEvent ? 2 : 1));
            Assert.That(events[^1], Does.Contain("grey jacket, walks along the path, seen from 2027-01-10 19:20:01"));
            // The newest event is the first, and holds the second visitor either way.
            Assert.That(events[0], Does.Contain($"red jacket, stands by the gate, seen from {second}"));
            Assert.That(events[0], Does.Contain(isNewEvent ? "came, 1 by" : "came, 2 by"));
        });
    }

    /// <summary>
    /// A reader that calls the second visitor by the first one's number doesn't make them one person, since red is no
    /// blue. The one event has both, each with their own clothes and times.
    /// </summary>
    [Test]
    public async Task RedAfterBlue_AreTwoInTheOneEvent()
    {
        var (found, screen) = await PlayAsync("19:21:06", "19:21:07.6", "blue", like: 1);

        var line = found.Split('\n').Single(line => line.Contains(": until "));
        Assert.Multiple(() =>
        {
            Assert.That(line, Does.Contain("came, 2 by"));
            Assert.That(line, Does.Contain("blue jacket, walks along the path, seen from 2027-01-10 19:20:01"));
            Assert.That(line, Does.Contain("red jacket, stands by the gate, seen from 2027-01-10 19:21:07"));
            Assert.That(screen, Does.Not.Contain("I think").And.Not.Contain("back,"));
        });
    }

    /// <summary>Plays both visits, and gives what the look-up tells of that day and what the person read.</summary>
    private async Task<(string Found, string Screen)> PlayAsync(string comes, string taken, string colour = "grey",
        int? like = null)
    {
        KeptPhotos? kept = null;
        var folder = Path.Combine(_folder, "events");
        var options = new KeptPhotosOptions { Folder = folder };
        var evening = new PlayedEvening("19:20:00",
            clock => kept = new KeptPhotos(options, _folder, ("looker", "manager"), clock),
            Visitor("19:20:01.6", "19:20:04.0", "19:20:05.0", "walks along the path", colour),
            Nobody("19:20:06.5", "19:20:08.0", "19:20:08.5"),
            Nobody("19:20:10.0", "19:20:11.0", "19:20:12.0"),
            Visitor(taken, After(2), After(3), "stands by the gate", "red", like),
            Nobody(After(5), After(6), After(7)),
            Nobody(After(8), After(9), After(10)));
        await using (evening)
        {
            await evening.MoveAsync("19:20:00");
            await evening.QuietAsync("19:20:06");
            await evening.MoveAsync(comes);
            await evening.QuietAsync(After(4));
            await evening.PassUntilAsync(After(20));
        }

        await kept!.DisposeAsync();
        var events = new KeptEvents(folder, evening.Clock);
        var found = await new EventTools(() => events) { Clock = evening.Clock }.FindEvents("today");
        return (found, evening.Screen.Draw(80));

        string After(int seconds) => TimeSpan.Parse(taken, CultureInfo.InvariantCulture)
            .Add(TimeSpan.FromSeconds(seconds)).ToString(@"hh\:mm\:ss\.f", CultureInfo.InvariantCulture);
    }

    private static PlayedPhoto Visitor(string taken, string counted, string read, string does, string colour,
        int? like = null) =>
        new(taken, counted, read, 1, $"A person in a {colour} jacket")
        {
            Boxes = [Found(SpottedKind.Person, 0.92)],
            Persons = [Somebody(does, colour: colour, like: like)]
        };

    private static PlayedPhoto Nobody(string taken, string counted, string read) =>
        new(taken, counted, read, 0, "an empty garden");
}
