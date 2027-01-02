using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Spotting.Maybe;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room.Maybe;

/// <summary>
/// What becomes of somebody who may be there: they are told once, looked at until they are a person or gone, muted
/// when they never move, and never forgotten.
/// </summary>
public sealed class MaybePeopleTests
{
    private const string OnTheLeft = "Maybe a person, on the left. I'm still looking.";
    private const string NoPlace = "Maybe a person. I'm still looking.";

    /// <summary>Somebody at the left, as the finder has them.</summary>
    private static readonly FoundPerson Bush = new(new ViewArea(0.1, 0.3, 0.1, 0.4), 0.6, Track: 1, MayBeAnimal: false);

    private FakeTimeProvider _clock = null!;
    private MaybePeople _people = null!;

    /// <summary>Nobody was seen yet.</summary>
    [SetUp]
    public void Begin()
    {
        _clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 31, 20, 0, 0, TimeSpan.Zero));
        _people = new MaybePeople(MaybeLimits.Default, _clock);
    }

    /// <summary>One the finder alone sees is told once with its place, and again only after ten minutes.</summary>
    [Test]
    public void AMaybe_IsToldOnce_AndAgainAfterTenMinutes()
    {
        Assert.That((See(Maybe(Bush)), See(Maybe(Bush))), Is.EqualTo((OnTheLeft, "")));

        _clock.Advance(MaybeLimits.Default.ToldAgainAfter);

        Assert.That(See(Maybe(Bush)), Is.EqualTo(OnTheLeft));
    }

    /// <summary>
    /// It is muted once three answers over twelve seconds saw nobody in it. An answer that couldn't make it out, or a
    /// box that moved, begins that anew.
    /// </summary>
    [Test]
    public void AMaybeThatStandsStill_Settles()
    {
        StandStill(answers: 3, apart: 5);
        Assert.That(_people.HasOpen, Is.True, "ten seconds are too short");
        See(Maybe(Bush) with { IsUnclear = true });
        StandStill(answers: 3, apart: 5);
        Assert.That(_people.HasOpen, Is.True, "one answer couldn't make it out");

        StandStill(answers: 1, apart: 5);

        Assert.That((_people.HasOpen, _people.IsAny), Is.EqualTo((false, true)));
    }

    /// <summary>A muted one starts no burst until it is due for a check, and does then.</summary>
    [Test]
    public void ASettledMaybe_GetsAPacketAgainEveryMinute()
    {
        Assert.That(_people.IsMuted(Bush), Is.False);
        StandStill(answers: 4, apart: 5);
        Assert.That(_people.IsMuted(Bush), Is.True);
        Assert.That(_people.IsMuted(Bush with { Track = 9 }), Is.True, "it goes by its place too");

        _clock.Advance(MaybeLimits.Default.RecheckEvery);

        Assert.That(_people.IsMuted(Bush), Is.False);
    }

    /// <summary>A muted one that moves, or that the model sees after all, is told at once.</summary>
    [TestCase(true, ModelSaid.Nobody)]
    [TestCase(false, ModelSaid.Mismatch)]
    public void ASettledMaybe_ThatMovesOrIsSeen_IsToldAtOnce(bool moves, ModelSaid model)
    {
        StandStill(answers: 4, apart: 5);
        var now = moves ? Bush with { Area = new ViewArea(0.8, 0.3, 0.1, 0.4) } : Bush;

        var told = See(Maybe(now) with { Model = model });

        Assert.That(told, Is.EqualTo(moves ? "Maybe a person, on the right. I'm still looking." : OnTheLeft));
        Assert.That(_people.HasOpen, Is.True);
    }

    /// <summary>A real person beside a muted one is that person. The muted one stays what it was.</summary>
    [Test]
    public void APersonBesideASettledMaybe_DoesNotMakeItOne()
    {
        StandStill(answers: 4, apart: 5);
        var man = new FoundPerson(new ViewArea(0.6, 0.2, 0.1, 0.5), 0.5, Track: 2, MayBeAnimal: false);

        var told = See(Person(counted: 1, sure: 1, Bush, man));

        Assert.That((told, _people.HasOpen, _people.IsAny), Is.EqualTo(("", false, true)));
    }

    /// <summary>Once both see that very one, it is a person.</summary>
    [Test]
    public void AMaybeBothSee_BecomesAPerson()
    {
        See(Maybe(Bush));

        Assert.That(See(Person(counted: 1, sure: 1, Bush)), Is.EqualTo("It is a person."));
        Assert.That(_people.IsAny, Is.False);
    }

    /// <summary>One that only the model saw has no place, and becomes a person once both see somebody.</summary>
    [Test]
    public void AMaybeOnlyTheModelSaw_BecomesAPersonOnceBothSeeSomebody()
    {
        Assert.That(See(OnlyTheModel()), Is.EqualTo(NoPlace));

        Assert.That(See(Person(counted: 1, sure: 1, Bush)), Is.EqualTo("It is a person."));
    }

    /// <summary>It goes once it is out of sight and two answers running saw nobody, and not a look sooner.</summary>
    [Test]
    public void AMaybeOutOfSight_GoesAfterTwoAnswers()
    {
        See(Maybe(Bush));

        Assert.That(See(Nobody() with { Followed = [1] }), Is.Empty);
        Assert.That(See(Nobody() with { Followed = [1] }), Is.Empty, "it is still followed");
        Assert.That(See(Nobody() with { HasLooked = false }), Is.Empty, "the finder didn't look");
        Assert.That(See(Nobody()), Is.EqualTo("I no longer see what may have been a person."));
        Assert.That(_people.IsAny, Is.False);
    }

    /// <summary>That one is gone has the time of the photo that shows it, as something may move after that.</summary>
    [Test]
    public void ThatAMaybeIsGone_HasItsPhotosTime()
    {
        var at = new DateTimeOffset(2027, 1, 10, 18, 0, 0, TimeSpan.Zero);
        See(Maybe(Bush));
        _people.Take(Nobody());
        _people.Take(Nobody() with { Photo = new EyePhoto(new byte[1], "") { TakenAt = at } });

        Assert.That(_people.TakeWaiting()?.GoneAt, Is.EqualTo(at));
    }

    /// <summary>More people than the finder found are one maybe beside the sure ones, however many there are.</summary>
    [Test]
    public void MoreThanTheFinderFound_AreOneMaybeSomebodyElse()
    {
        var man = Bush with { Track = 2 };

        Assert.That(See(Person(counted: 3, sure: 1, man)), Is.EqualTo("I see 1 person, maybe 3."));
        Assert.That(See(Person(counted: 2, sure: 1, man)), Is.Empty);
        Assert.That(_people.TellStory(), Is.EqualTo("Maybe somebody else, not sure."));
        See(Person(counted: 2, sure: 2, man, man with { Area = new ViewArea(0.7, 0.3, 0.1, 0.4), Track = 3 }));
        Assert.That(_people.IsAny, Is.False);
    }

    /// <summary>
    /// Once nobody is there at all, the sure ones are told of as gone, so nothing more is said of who may have been
    /// with them. While the sure one is still there it is said.
    /// </summary>
    [TestCase(true, "")]
    [TestCase(false, "I no longer see what may have been a person.")]
    public void OneMoreThanTheSure_GoesWithThem(bool allGone, string told)
    {
        See(Person(counted: 2, sure: 1, Bush));
        var after = allGone ? Nobody() : Person(counted: 1, sure: 1, Bush);
        See(after);

        Assert.That((See(after), _people.IsAny), Is.EqualTo((told, false)));
    }

    /// <summary>A higher count that comes only with the full description is told as a doubt too, and once.</summary>
    [Test]
    public void AHigherCountThatComesLater_IsADoubtToldOnce()
    {
        var look = Person(counted: 1, sure: 1, Bush);
        Assert.That(See(look), Is.Empty);

        _people.NoteMore(look, counted: 2);
        Assert.That(TellAll(), Is.EqualTo("I see 1 person, maybe 2."));
        _people.NoteMore(look, counted: 2);

        Assert.That(TellAll(), Is.Empty);
        Assert.That(_people.TellStory(), Is.EqualTo("Maybe somebody else, not sure."));
    }

    /// <summary>One that went before the person read of it is told of as gone, so it isn't lost.</summary>
    [Test]
    public void AMaybeGoneBeforeItWasTold_IsStillTold()
    {
        _people.Take(Maybe(Bush));
        _people.Take(Nobody());
        _people.Take(Nobody());

        Assert.That(TellAll(), Is.EqualTo("Maybe a person was there, on the left. I no longer see it."));
    }

    /// <summary>
    /// The person read that the one who was there is gone. Whoever may have been that one, in an older photo or in the
    /// very one that told it, is no news any more. A second one in that photo, or one in a newer photo, still is.
    /// </summary>
    [TestCase(1, 5, "")]
    [TestCase(1, 20, "")]
    [TestCase(2, 5, "Maybe a person was there, on the left. I no longer see it. " +
                    "Maybe a person was there, on the right. I no longer see it.")]
    [TestCase(1, 30, "Maybe a person was there, on the left. I no longer see it.")]
    public void AnOldMaybe_IsNoNews_OnceAllAreToldAsGone(int inThePhoto, int second, string told)
    {
        FoundPerson[] found = [Bush, Bush with { Area = new ViewArea(0.8, 0.3, 0.1, 0.4), Track = 2 }];
        foreach (var isToldFirst in new[] { true, false })
        {
            Begin();
            // They read of one person in a look that was too slow to be taken in here.
            _people.NoteRead(people: 1, allGoneAt: null);
            _people.Take(At(second, Maybe(found[..inThePhoto])));
            if (isToldFirst) _people.NoteRead(people: 0, At(20, Nobody()).Photo.TakenAt);
            _people.Take(At(40, Nobody()));
            _people.Take(At(41, Nobody()));
            if (!isToldFirst) _people.NoteRead(people: 0, At(20, Nobody()).Photo.TakenAt);

            Assert.That((_people.HasWaiting, TellAll()), Is.EqualTo((told.Length > 0, told)), $"{isToldFirst}");
        }
    }

    /// <summary>An answer that says nothing at all changes nothing.</summary>
    [Test]
    public void NoVerdict_ChangesNothing()
    {
        See(Maybe(Bush));

        See(Nobody() with { Verdict = null, Model = ModelSaid.CannotTell });
        See(Nobody() with { Verdict = null, Model = ModelSaid.CannotTell });

        Assert.That(_people.HasOpen, Is.True);
    }

    private void StandStill(int answers, int apart)
    {
        for (var answer = 0; answer < answers; answer++)
        {
            See(Maybe(Bush));
            _clock.Advance(TimeSpan.FromSeconds(apart));
        }
    }

    /// <summary>Takes this in, and gives all that the person reads of it.</summary>
    private string See(WeighedLook look)
    {
        _people.Take(look);
        return TellAll();
    }

    private string TellAll() =>
        string.Join(' ', new[] { _people.TakeSure()?.Words, _people.TakeWaiting()?.Words }.OfType<string>());

    /// <summary>The same of a photo that was taken so many seconds after eight in the evening.</summary>
    private static WeighedLook At(int second, WeighedLook look) => look with
    {
        Photo = new EyePhoto(new byte[1], "")
        {
            TakenAt = new DateTimeOffset(2026, 12, 31, 20, 0, second, TimeSpan.Zero)
        }
    };

    private static WeighedLook Maybe(params FoundPerson[] found) =>
        Look(PersonVerdict.Maybe, ModelSaid.Nobody, counted: 0, sure: 0, found);

    private static WeighedLook OnlyTheModel() => Look(PersonVerdict.Maybe, ModelSaid.Person, counted: 1, sure: 0);

    private static WeighedLook Person(int counted, int sure, params FoundPerson[] found) =>
        Look(PersonVerdict.Person, ModelSaid.Person, counted, sure, found);

    private static WeighedLook Nobody() => Look(PersonVerdict.Nobody, ModelSaid.Nobody, counted: 0, sure: 0);

    private static WeighedLook Look(PersonVerdict verdict, ModelSaid model, int counted, int sure,
        params FoundPerson[] found) =>
        new(new EyePhoto(new byte[1], ""), verdict, model, counted, sure)
        {
            HasLooked = true,
            Found = found,
            Followed = [.. found.Select(one => one.Track).OfType<long>()],
            IsInTheStory = true
        };
}
