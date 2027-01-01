using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe.Late;
using Nagwag.Packs.Watch.Movements.Waking.Lines.Maybe;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Showing.Marked;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Late;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Lines.Maybe;

/// <summary>Somebody found late has a line of their own, told at once and once, with their photo offered.</summary>
public sealed class LateLineTests
{
    private readonly record struct Told(AwakeNews News, OfferedPhoto? Photo);

    /// <summary>The line is due at once, tells of that very photo and offers it, and comes once.</summary>
    [Test]
    public async Task SomebodyFoundLate_GetsALineAtOnce()
    {
        await using var rig = await LateRig.OpenAsync();
        List<Told> told = [];
        var teller = TellerOf(rig, told, isQuiet: () => false);
        var photo = await FindLateAsync(rig);

        var due = teller.UntilDue();
        teller.TellDue();
        teller.TellDue();

        Assert.That(due, Is.EqualTo(TimeSpan.Zero));
        var (news, offered) = told.Single();
        Assert.That(news.Steps, Does.StartWith("I found somebody on an earlier photo, from ")
            .And.EndsWith("14:00:01: a person, on the left."));
        Assert.That((news.PhotoAt, news.HasPhoto, news.Asks), Is.EqualTo((photo.TakenAt, true, true)));
        Assert.That(offered?.Photo, Is.SameAs(photo));
    }

    /// <summary>The line has where they are, and of two people it tells of the one the finder is surest of.</summary>
    [TestCase(0.05, "on the left")]
    [TestCase(0.4, "in the middle")]
    [TestCase(0.75, "on the right")]
    public void TheLine_SaysWhenAndWhere(double left, string place)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 31, 18, 36, 50, TimeSpan.Zero));
        var photo = new EyePhoto(new byte[] { 1 }, "") { TakenAt = clock.GetUtcNow().AddSeconds(-39) };
        FoundPerson[] people = [Person(0.3, 0.5), Person(left, 0.9), Person(0.6, 0.4)];

        var words = LateWords.Tell(new LatePerson(photo, people, Verdict: null), clock);

        Assert.That(words, Is.EqualTo($"I found somebody on an earlier photo, from 18:36:11: a person, {place}."));

        static FoundPerson Person(double left, double score) =>
            new(new ViewArea(left, 0.3, 0.2, 0.6), score, Track: null, MayBeAnimal: false);
    }

    /// <summary>What was found in quiet, or later in a photo from before it, is never told.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task APhotoFromBeforeQuiet_IsNotToldOf(bool isFoundInQuiet)
    {
        await using var rig = await LateRig.OpenAsync();
        var (isQuiet, told) = (true, new List<Told>());
        var teller = TellerOf(rig, told, () => isQuiet);
        var photo = rig.Photo(1);
        rig.Rig.Follow.Rig.Clock.Advance(TimeSpan.FromSeconds(1));
        if (isFoundInQuiet) await FindLateAsync(rig, photo);
        teller.TellDue();

        isQuiet = false;
        if (!isFoundInQuiet) await FindLateAsync(rig, photo);
        teller.TellDue();

        Assert.That(told, Is.Empty);
    }

    private static MaybeTeller TellerOf(LateRig rig, List<Told> told, Func<bool> isQuiet) =>
        new(rig.Rig.Follow.Rig.Parts, rig.Rig.Follow.Rig.Clock, isQuiet,
            (news, photo) => told.Add(new Told(news, photo)));

    /// <summary>A newer look saw nobody, and then the row finds somebody in this photo.</summary>
    private static async Task<EyePhoto> FindLateAsync(LateRig rig, EyePhoto? photo = null)
    {
        photo ??= rig.Photo(1);
        await rig.LookAsync(rig.Photo(5), 0);
        await rig.LookInTheRowAsync(photo, 1);
        return photo;
    }
}
