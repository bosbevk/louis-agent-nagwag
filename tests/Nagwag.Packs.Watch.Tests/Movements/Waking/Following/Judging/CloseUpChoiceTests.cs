using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading.CloseUps;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Maybe;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Testing;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging;

/// <summary>Which places a model gets a close-up of, and what stands before each.</summary>
public sealed class CloseUpChoiceTests
{
    private static readonly SpottedBox Cat =
        new(SpottedKind.Animal, new ViewArea(0.6, 0.6, 0.2, 0.2), 0.95) { Animal = AnimalKind.Cat };

    private static readonly byte[] Jpeg = File.ReadAllBytes(
        RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"));

    private readonly FakeTimeProvider _clock = new();
    private readonly LocalTracker _tracker;

    /// <summary>Begins with nobody followed yet.</summary>
    public CloseUpChoiceTests() => _tracker = new LocalTracker(new TrackLimits(), _clock);

    /// <summary>People come before animals, the surest first, and no more go out than were asked for.</summary>
    [Test]
    public void PeopleComeFirst_TheSurestBeforeTheRest()
    {
        var faint = JudgeRig.Person with { Area = new ViewArea(0.45, 0.3, 0.1, 0.6), Score = 0.4 };

        var all = Cut(3, Still(null, Cat, faint, JudgeRig.Person));
        var two = Cut(2, Still(null, Cat, faint, JudgeRig.Person));

        Assert.That(all.Select(one => (one.Kind, one.Percent)),
            Is.EqualTo(new[] { ("person", 87), ("person", 40), ("cat", 95) }));
        Assert.That(two.Select(one => one.Percent), Is.EqualTo(new[] { 87, 40 }));
        Assert.That(all[0].Tell(1), Is.EqualTo("Close-up 1. A detector guesses 'person', 87% sure, 20% from the " +
                                               "left, 60% from the top. It can be wrong:"));
    }

    /// <summary>Somebody on several photos has one close-up, from where they were seen best, and it says so.</summary>
    [Test]
    public void SomebodyFollowed_HasOne_FromTheirSurestPhoto()
    {
        var faint = JudgeRig.Person with { Score = 0.4 };

        var cut = Cut(4, Still(3, faint), Still(4, JudgeRig.Person));

        Assert.That(cut.Single().Tell(1), Does.StartWith("Close-up 1, from photo 4. A detector guesses 'person', 87%"));
    }

    /// <summary>A photo that can't be opened gives no close-up, and the question goes out without it.</summary>
    [Test]
    public void APhotoThatCantBeCut_GivesNone()
    {
        var (sent, finds) = Still(null, JudgeRig.Person);

        var cut = Cut(2, (sent with { Photo = new EyePhoto(new byte[] { 1, 2 }, "") }, finds));

        Assert.That(cut, Is.Empty);
    }

    /// <summary>So many close-ups of these photos, in a visit where nobody is unsure yet.</summary>
    private IReadOnlyList<CloseUp> Cut(int most, params (SentPhoto Sent, StillFinds Finds)[] stills) =>
        CloseUpChoice.Cut(stills, most, new MaybePeople(MaybeLimits.Default, _clock));

    /// <summary>The next photo, half a second later, with these boxes on it and all in them followed.</summary>
    private (SentPhoto Sent, StillFinds Finds) Still(long? number, params SpottedBox[] boxes)
    {
        _clock.Advance(TimeSpan.FromSeconds(0.5));
        var answer = new Spotted(number ?? 0, null, boxes, CallsForALook: false, SpotterCare.AllPieces, []);
        return (new SentPhoto(number, new EyePhoto(Jpeg, "")),
            new StillFinds(answer, _tracker.Follow(answer, _clock.GetTimestamp())));
    }
}
