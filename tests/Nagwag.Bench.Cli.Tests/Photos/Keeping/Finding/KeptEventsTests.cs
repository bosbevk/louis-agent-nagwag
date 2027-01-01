using Nagwag.Bench.Cli.Photos.Keeping;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding;

/// <summary>What the chat's AI finds and reads in the kept events, also after a new start.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class KeptEventsTests : IDisposable
{
    /// <summary>An index as it was written before the whole answers were kept.</summary>
    private const string Older = """
        {
          "startedAt": "2026-12-30T18:00:00Z", "noticedBy": "motionSensor, radar",
          "lookingModel": "looker", "managerModel": "manager",
          "photos": [{
            "file": "photo-1.jpg", "takenAt": "2026-12-30T18:00:01Z", "askedFor": false,
            "readings": [{ "stage": "story", "at": "2026-12-30T18:00:05Z", "people": 0, "said": "an empty road" }]
          }]
        }
        """;

    private readonly WrittenEvents _written = new();

    /// <inheritdoc />
    public void Dispose() => _written.Dispose();

    /// <summary>All that was found, read, told and lost comes back, at the person's own times.</summary>
    [Test]
    public async Task AReadEvent_TellsAllThatWasKept()
    {
        await _written.WriteAsync();

        var read = _written.Read();

        string[] parts =
        [
            "Began at 2026-12-31 20:15:03, noticed by the radar. Photos kept: 2. Read by looker, told by manager.",
            "Photos lost: 2, because of: network, the last at 2026-12-31 20:15:08.",
            "The person was told (photo 1): At 2026-12-31 20:15:12: I see the man.", "I see the man with a lamp.",
            """RF-DETR found: {"kind":"person","sure":0.91,"box":{"left":0.1,"top":0.2,"width":0.3,"height":0.4}}""",
            "\"name\":\"man 1\"", "\"colour\":\"blue\"", "\"clothing\":\"shirt\"", "\"holds\":\"a lamp\"",
            "\"spot\":\"left\"", "\"name\":\"van\"", "Open or changed: the gate is open",
            "It couldn't see: behind the wall", "Something may have been there",
            "From 2026-12-31 20:15:04 to 2026-12-31 20:15:05, only: puts_down. a red crate", "It said: waves",
            """{"spot":"left","hair":"bald","face":"covered_face","age":"teenager"}""",
            "No scene that can be read is kept"
        ];
        Assert.Multiple(() =>
        {
            foreach (var part in parts) Assert.That(read, Does.Contain(part));
        });
    }

    /// <summary>An older event is still read, and says what it never kept.</summary>
    [Test]
    public void AnOlderEvent_IsRead_AndSaysWhatIsMissing()
    {
        _written.Plant("2026-12-30", "20-00-00", Older);

        var read = _written.Read("2026-12-30 20-00-00");

        Assert.That(read, Does.Contain("an empty road").And.Contain("This is an older event.")
            .And.Contain("Only those words were kept").And.Contain("What RF-DETR found on the photos wasn't kept."));
    }

    /// <summary>"Man 1" of another evening is another man, so nobody in the record has a number.</summary>
    [Test]
    public void WhatWasToldEarlier_HasNoNumbers()
    {
        const string told = """
            [{"at":"2026-12-30T18:00:03Z","said":"Man 1 is at the gate.","photo":1,
            "inFull":"Man 1 is there with woman 2."}]
            """;
        _written.Plant("2026-12-30", "20-00-00", Older.Replace("\"photos\": [", $"\"told\": {told}, \"photos\": ["));
        EventSearch.TryParse(("", "", ""), [], PeopleWanted.Any, default, out var search);

        var words = _written.Read("2026-12-30 20-00-00") +
                    string.Join('\n', _written.Events.Find(search, CancellationToken.None).Lines);

        Assert.That(words, Does.Contain("The man is at the gate.").And.Contain("The man is there with the woman.")
            .And.Not.Contain("an 1").And.Not.Contain("an 2"));
    }

    /// <summary>Events are found by day, by any of a few near words, and by whether somebody was seen.</summary>
    [TestCase("", "", PeopleWanted.Any, "2026-12-31 20-15-03,2026-12-30 20-00-00")]
    [TestCase("2026-12-30", "", PeopleWanted.Any, "2026-12-30 20-00-00")]
    [TestCase("", "green coat,Blue shirt", PeopleWanted.Any, "2026-12-31 20-15-03")]
    [TestCase("", "white shirt", PeopleWanted.Any, "")]
    [TestCase("", "crate", PeopleWanted.Any, "2026-12-31 20-15-03")]
    [TestCase("", "glasses", PeopleWanted.Any, "2026-12-31 20-15-03")]
    [TestCase("", "dark hair", PeopleWanted.Any, "2026-12-31 20-15-03")]
    [TestCase("", "grey hair", PeopleWanted.Any, "")]
    [TestCase("", "covered face", PeopleWanted.Any, "2026-12-31 20-15-03")]
    [TestCase("", "", PeopleWanted.With, "2026-12-31 20-15-03")]
    [TestCase("", "", PeopleWanted.Without, "2026-12-30 20-00-00")]
    public async Task EventsAreFound(string day, string words, PeopleWanted people, string expected)
    {
        await _written.WriteAsync();
        _written.Plant("2026-12-30", "20-00-00", Older);
        _written.Plant("2026-12-29", "20-00-00", "not an index");
        EventSearch.TryParse((day, "", ""), words.Split(','), people, new DateTime(2026, 12, 31, 21, 0, 0),
            out var search);

        var found = _written.Events.Find(search, CancellationToken.None);

        Assert.That(string.Join(',', found.Lines.Select(line => line.Split(':')[0])), Is.EqualTo(expected));
        Assert.That(found.Unreadable, Is.EqualTo(day.Length == 0 ? 1 : 0));
    }

    /// <summary>
    /// An event is said to show nobody only when each photo was kept, read and counted. Else it isn't known, and the
    /// short line has what was lost.
    /// </summary>
    [TestCase("0", "[]", PeopleWanted.Without, 1)]
    [TestCase("null", "[]", PeopleWanted.Without, 0)]
    [TestCase("""
        0, "story": {"persons":[],"others":[],"changed":"","cannotSee":"","mayBeMore":true,"wordsLeftOut":false}
        """, "[]", PeopleWanted.Without, 0)]
    [TestCase("0", """[{"cause":"network","photos":2,"at":"2026-12-30T18:00:03Z","away":"00:00:00"}]""",
        PeopleWanted.Without, 0)]
    [TestCase("0", """[{"cause":"network","photos":2,"at":"2026-12-30T18:00:03Z","away":"00:00:00"}]""",
        PeopleWanted.Any, 1)]
    public void NobodySeen_IsOnlySaidWhenItIsKnown(string people, string lost, PeopleWanted wanted, int listed)
    {
        var index = Older.Replace("\"people\": 0", $"\"people\": {people}")
            .Replace("\"photos\": [", $"\"lost\": {lost}, \"photos\": [");
        _written.Plant("2026-12-30", "20-00-00", index);
        EventSearch.TryParse(("", "", ""), [], wanted, default, out var search);

        var found = _written.Events.Find(search, CancellationToken.None);

        Assert.That((found.Lines.Count, found.NobodyCounted), Is.EqualTo((listed, 1 - listed)));
        if (wanted is PeopleWanted.Any) Assert.That(found.Lines.Single(), Does.Contain("lost 2,"));
    }

    /// <summary>The scene's files go with their event when it is cleared away.</summary>
    [Test]
    public void AScene_GoesWithItsEvent()
    {
        var folder = _written.Plant("2026-12-30", "20-00-00", Older);
        foreach (var file in new[] { "scene.json", "scene-for-model.svg", "scene.svg" })
            File.WriteAllText(Path.Combine(folder, file), "{}");

        var later = new TwoHoursAhead(new DateTimeOffset(2027, 1, 30, 18, 0, 0, TimeSpan.Zero));
        new EventShelf(_written.Root, TimeSpan.FromDays(7), long.MaxValue, later).Clean(open: null);

        Assert.That(Directory.Exists(folder), Is.False);
    }
}
