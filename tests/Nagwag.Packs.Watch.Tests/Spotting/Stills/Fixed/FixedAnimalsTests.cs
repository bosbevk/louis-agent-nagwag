using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Stills.Fixed;
using Nagwag.Packs.Watch.Spotting.Tracks;
using Nagwag.Packs.Watch.Testing.Spotting;

namespace Nagwag.Packs.Watch.Tests.Spotting.Stills.Fixed;

/// <summary>
/// An animal that stays at one place for a minute is part of the view. One that arrives or moves counts, and a person
/// always does.
/// </summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class FixedAnimalsTests
{
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2027, 1, 1, 17, 27, 0, TimeSpan.Zero));
    private readonly PretendSpotter _spotter;
    private readonly StillBook _book;
    private int _photos;

    /// <summary>A book as the watch has it, over a spotter that finds what a test sets.</summary>
    public FixedAnimalsTests()
    {
        _spotter = new PretendSpotter(_clock);
        _book = new StillBook(_spotter, new LocalTracker(new TrackLimits(), _clock), _clock)
        { FixedAnimals = new FixedAnimals(FixedAnimalLimits.Default) };
    }

    /// <summary>
    /// A tree found as up to four giraffes at once, as the finder had it on real photos. Within the minute each counts,
    /// and after it none does, however sure the finder is.
    /// </summary>
    [Test]
    public async Task ATreeFoundAsGiraffes_GoesAfterAMinute()
    {
        var early = await LookAsync(0, Giraffe(0.83, 0.54, 0.05, 0.13, 0.55), Giraffe(0.81, 0.54, 0.06, 0.12, 0.33));
        await LookAsync(5, Giraffe(0.84, 0.54, 0.04, 0.13, 0.62), Giraffe(0.81, 0.54, 0.04, 0.11, 0.31));
        await LookAsync(11, Giraffe(0.83, 0.54, 0.05, 0.13, 0.43), Giraffe(0.81, 0.5, 0.08, 0.18, 0.37),
            Giraffe(0.83, 0.5, 0.06, 0.18, 0.31));
        var within = await LookAsync(51, Giraffe(0.83, 0.54, 0.05, 0.13, 0.49));
        var after = await LookAsync(86, Giraffe(0.84, 0.54, 0.04, 0.14, 0.48));
        var two = await LookAsync(139, Giraffe(0.83, 0.53, 0.06, 0.14, 0.42), Giraffe(0.81, 0.5, 0.05, 0.16, 0.36),
            Giraffe(0.83, 0.55, 0.04, 0.12, 0.33));
        var sure = await LookAsync(149, Giraffe(0.84, 0.54, 0.04, 0.13, 0.7));

        Assert.That((early.Boxes.Count, within.Boxes.Count), Is.EqualTo((2, 1)));
        Assert.That(new[] { after, two, sure }.Select(finds => finds.Boxes.Count), Is.All.Zero);
        Assert.That(new[] { after, two, sure }.Select(finds => finds.PartOfView.Count), Is.EqualTo(new[] { 1, 3, 1 }));
        Assert.That(sure.Tracks!.Tracks, Is.Empty, "the tracker follows the tree");
        Assert.That(_book.Shown.Find(sure.Answer.TakenAt!.Value), Is.Null, "the photo is kept to be shown");
    }

    /// <summary>A minute on two photos alone is too little, and so are many photos within the minute.</summary>
    [TestCase(new[] { 0, 90 }, 1)]
    [TestCase(new[] { 0, 10, 20, 30, 40, 50, 59 }, 1)]
    [TestCase(new[] { 0, 30, 60 }, 0)]
    public async Task ItTakesThreePhotosAndAMinute(int[] seconds, int counted)
    {
        StillFinds? last = null;
        foreach (var second in seconds) last = await LookAsync(second, Giraffe(0.83, 0.54, 0.05, 0.13, 0.55));

        Assert.That(last!.Boxes, Has.Count.EqualTo(counted));
    }

    /// <summary>A dog that walks through the view counts on each photo, faint as it is.</summary>
    [Test]
    public async Task AWalkingDog_Stays()
    {
        for (var step = 0; step < 90; step++)
        {
            var finds = await LookAsync(step, Animal(AnimalKind.Dog, step * 0.01, 0.6, 0.08, 0.1, 0.35));

            Assert.That(finds.Boxes, Has.Count.EqualTo(1), $"second {step}");
        }
    }

    /// <summary>A cat that lies still goes after a minute, and counts again once it gets up and moves.</summary>
    [Test]
    public async Task ACatLyingStill_Goes_AndCountsOnceItMoves()
    {
        var cat = Animal(AnimalKind.Cat, 0.3, 0.7, 0.08, 0.06, 0.8);
        for (var second = 0; second < 60; second += 10) await LookAsync(second, cat);
        var lying = await LookAsync(60, cat);
        var moved = await LookAsync(61, Animal(AnimalKind.Cat, 0.38, 0.68, 0.06, 0.09, 0.8));

        Assert.That((lying.Boxes.Count, moved.Boxes.Count), Is.EqualTo((0, 1)));
    }

    /// <summary>A dog that arrives where the giraffe stands is another animal, so it counts.</summary>
    [Test]
    public async Task ADogAtTheGiraffesPlace_Counts()
    {
        await LearnTheTreeAsync();
        var dog = Animal(AnimalKind.Dog, 0.83, 0.54, 0.05, 0.13, 0.35);

        var finds = await LookAsync(70, Giraffe(0.83, 0.54, 0.05, 0.13, 0.55), dog);

        Assert.That(finds.Boxes, Is.EqualTo(new[] { dog }));
    }

    /// <summary>A person counts however long they stand there, and also right in front of the tree.</summary>
    [Test]
    public async Task APerson_IsNeverTouched()
    {
        var person = new SpottedBox(SpottedKind.Person, new ViewArea(0.83, 0.54, 0.05, 0.13), 0.35);
        for (var second = 0; second <= 120; second += 10)
        {
            var finds = await LookAsync(second, Giraffe(0.83, 0.54, 0.05, 0.13, 0.55), person);

            Assert.That(finds.Boxes, Does.Contain(person), $"second {second}");
        }

        Assert.That(_book.ListFound()[^1].Finds.Boxes, Is.EqualTo(new[] { person }), "the tree counts too");
    }

    /// <summary>A new visit forgets who was there and not what is part of the view.</summary>
    [Test]
    public async Task ItHoldsOverANewVisit()
    {
        await LearnTheTreeAsync();
        _book.BeginVisit();

        var finds = await LookAsync(300, Giraffe(0.83, 0.54, 0.05, 0.13, 0.55));

        Assert.That((finds.Boxes.Count, finds.PartOfView.Count), Is.EqualTo((0, 1)));
    }

    /// <summary>Ten minutes with nothing found there, and the place begins anew.</summary>
    [TestCase(600, 0)]
    [TestCase(601, 1)]
    public async Task APlaceUnseenForTenMinutes_IsForgotten(int secondsLater, int counted)
    {
        await LearnTheTreeAsync();

        var finds = await LookAsync(60 + secondsLater, Giraffe(0.83, 0.54, 0.05, 0.13, 0.55));

        Assert.That(finds.Boxes, Has.Count.EqualTo(counted));
    }

    /// <summary>A camera that turned shows another place, and less than a degree is no turn.</summary>
    [TestCase("facing pan 0.5 and tilt 0 degrees.", 0)]
    [TestCase("facing pan 12 and tilt 0 degrees.", 1)]
    public async Task ATurnOfTheCamera_ForgetsThePlaces(string said, int counted)
    {
        await LearnTheTreeAsync();

        var finds = await LookAsync(70, said, Giraffe(0.83, 0.54, 0.05, 0.13, 0.55));

        Assert.That(finds.Boxes, Has.Count.EqualTo(counted));
    }

    private async Task LearnTheTreeAsync()
    {
        foreach (var second in new[] { 0, 30, 60 }) await LookAsync(second, Giraffe(0.83, 0.54, 0.05, 0.13, 0.55));
    }

    private Task<StillFinds> LookAsync(int second, params SpottedBox[] found) =>
        LookAsync(second, "facing pan 0 and tilt 0 degrees.", found);

    /// <summary>What the book makes of a photo of this second with these on it.</summary>
    private async Task<StillFinds> LookAsync(int second, string said, params SpottedBox[] found)
    {
        _spotter.Boxes = found;
        var photo = new EyePhoto(new byte[] { 1 }, said)
        {
            CaptureSequence = ++_photos,
            AskedAt = _clock.GetTimestamp() + second * _clock.TimestampFrequency,
            TakenAt = _clock.GetUtcNow() + TimeSpan.FromSeconds(second)
        };
        return await _book.LookAsync(photo, CancellationToken.None).WaitAsync(SpotterPhotos.Patience);
    }

    private static SpottedBox Giraffe(double left, double top, double width, double height, double score) =>
        Animal(AnimalKind.Giraffe, left, top, width, height, score);

    private static SpottedBox Animal(AnimalKind kind, double left, double top, double width, double height,
        double score) => new(SpottedKind.Animal, new ViewArea(left, top, width, height), score) { Animal = kind };
}
