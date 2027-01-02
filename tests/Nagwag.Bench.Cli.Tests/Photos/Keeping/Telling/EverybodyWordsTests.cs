using System.Globalization;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Photos.Keeping.Telling;
using Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Recording;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Telling;

/// <summary>Everybody who came in an event, in the one line that the chat's AI is given of it.</summary>
public sealed class EverybodyWordsTests
{
    private static readonly DateTimeOffset Began = new(2027, 1, 1, 7, 29, 0, TimeSpan.Zero);

    private static readonly KeptPerson Woman = WrittenEvents.Wearing("blue", "dress") with
    {
        Name = "woman 1",
        Kind = "woman",
        Does = "walks past the fence"
    };

    private static readonly KeptPerson Man = WrittenEvents.Wearing("red", "jacket") with { Name = "man 2" };

    /// <summary>Each is named once, with the first and the last photo they were on, whoever came first first.</summary>
    [Test]
    public void EachIsToldOnce_WithTheirTimes()
    {
        var told = Tell(Photo(0, Woman), Photo(20, Woman with { Does = "opens the gate" }), Photo(40), Photo(360, Man));

        Assert.That(told, Is.EqualTo("Everybody who came, 2 by what was read: woman, blue dress, walks past the " +
                                     "fence, opens the gate, seen from 07:29:00 to 07:29:20; man, red jacket, seen " +
                                     "from 07:35:00 to 07:35:00."));
    }

    /// <summary>However long the event is, whoever came last is in it.</summary>
    [Test]
    public void ALongEvent_LeavesOutNobody()
    {
        var photos = Enumerable.Range(0, 300).Select(at => Photo(at, Woman)).Append(Photo(301, Man));

        Assert.That(Tell([.. photos]), Does.Contain("red jacket"));
    }

    /// <summary>What nobody could tell of them isn't told, and clothes that one photo showed hold for all.</summary>
    [Test]
    public void WhatCouldNotBeTold_IsLeftOut()
    {
        var unclear = WrittenEvents.Wearing("cannot_tell", "cannot_tell") with { Name = "man 2" };

        Assert.Multiple(() =>
        {
            Assert.That(Tell(Photo(0, unclear)), Does.Contain(": man, seen from"));
            Assert.That(Tell(Photo(0, unclear), Photo(3, Man)), Does.Contain(": man, red jacket, seen from 07:29:00"));
        });
    }

    /// <summary>An event in which nobody was read has no such line.</summary>
    [Test]
    public void WithNobody_ThereIsNoLine() => Assert.That(Tell(Photo(0), Photo(3)), Is.Null);

    private static string? Tell(params KeptPhoto[] photos) =>
        EverybodyWords.Tell(photos, at => at.ToString("HH:mm:ss", CultureInfo.InvariantCulture));

    private static KeptPhoto Photo(int second, params KeptPerson[] people)
    {
        var at = Began.AddSeconds(second);
        var reading = new KeptReading(WatchPhotoStage.Story, at, people.Length, "said")
        {
            Story = new KeptStory(people, [], "", "", MayBeMore: false, WordsLeftOut: false)
        };
        return new KeptPhoto("photo-1.jpg", at, false, [reading]);
    }
}
