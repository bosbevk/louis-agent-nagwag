using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Stills;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Packs.Watch.Tests.Spotting.Verdicts;

/// <summary>What the finder's boxes on one or more stills come to.</summary>
public sealed class SpotterOpinionTests
{
    private static readonly SpottedBox Person = new(SpottedKind.Person, new ViewArea(0.1, 0.1, 0.2, 0.5), 0.8);
    private static readonly SpottedBox PerhapsACat = Person with { MayBeAnimal = true };
    private static readonly SpottedBox Dog = new(SpottedKind.Animal, new ViewArea(0.5, 0.5, 0.2, 0.2), 0.7);

    private static readonly StillFinds Failed =
        new(new NotSpotted(1, null, SpotterFailure.TooSlow, Cause: null), Tracks: null);

    /// <summary>A sure person on any still is one, and the most on one still are counted.</summary>
    [Test]
    public void ASurePersonOnAnyStill_Counts() =>
        Assert.That(SpotterOpinion.Of(Found(Person), Found(Person, Person, PerhapsACat), null),
            Is.EqualTo(new SpotterOpinion(SpotterSaid.Person, 2)));

    /// <summary>Somebody inside an animal's box may be that animal.</summary>
    [Test]
    public void OnlyOneInsideAnAnimal_MayBeEither() =>
        Assert.That(SpotterOpinion.Of(Found(PerhapsACat, Dog)).Said, Is.EqualTo(SpotterSaid.PersonOrAnimal));

    /// <summary>Nobody is there only when every still was looked at, and a dog is nobody.</summary>
    [Test]
    public void NobodyIsSaid_OnlyWhenEveryStillWasLookedAt() => Assert.Multiple(() =>
    {
        Assert.That(SpotterOpinion.Of(Found(), Found(Dog)).Said, Is.EqualTo(SpotterSaid.None));
        Assert.That(SpotterOpinion.Of(Found(), Failed).Said, Is.EqualTo(SpotterSaid.NotLooked));
        Assert.That(SpotterOpinion.Of(Found(), null).Said, Is.EqualTo(SpotterSaid.NotLooked));
        Assert.That(SpotterOpinion.Of().Said, Is.EqualTo(SpotterSaid.NotLooked));
    });

    private static StillFinds Found(params SpottedBox[] boxes) =>
        new(new Spotted(1, null, boxes, CallsForALook: false, SpotterCare.AllPieces, []), Tracks: null);
}
