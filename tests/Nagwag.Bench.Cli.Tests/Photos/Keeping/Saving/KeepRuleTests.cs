using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Staying;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Saving;

/// <summary>Which photos stay when only people, animals and moving vehicles are kept. In doubt one stays.</summary>
public sealed class KeepRuleTests
{
    private static readonly DateTimeOffset Began = new(2026, 12, 31, 18, 15, 3, TimeSpan.Zero);
    private static readonly KeptBox Here = new(0.4, 0.5, 0.2, 0.2);

    /// <summary>A photo both looked at, and neither saw anything on.</summary>
    private static readonly KeptPhoto Empty = new("photo-1.jpg", Began, AskedFor: false, [])
    {
        Found = [],
        FoundVehicles = [],
        FoundFaintPerson = false,
        PlacesLooked = 6,
        Looker = ModelSaid.Nobody
    };

    /// <summary>Only a photo that both looked at, and on which neither saw anything, is kept by nothing.</summary>
    [Test]
    public void AnEmptyPhoto_IsKeptByNothing() => Assert.That(Judge(Empty), Is.EqualTo(KeepReason.Nothing));

    /// <summary>No guess at a person is too weak, and the list says whether it is a sure one.</summary>
    [TestCase(0.05, ModelSaid.Nobody, true)]
    [TestCase(0.9, ModelSaid.Nobody, true)]
    [TestCase(0.05, ModelSaid.Person, false)]
    [TestCase(0.9, null, true)]
    public void APersonWhoWasFound_KeepsIt(double sure, ModelSaid? looker, bool isMaybe) =>
        Assert.That(Judge(Empty with { Found = [Find("person", sure)], Looker = looker }),
            Is.EqualTo(isMaybe ? KeepReason.MaybePerson : KeepReason.Person));

    /// <summary>Whoever only the Looking agent saw may be there too.</summary>
    [TestCase(ModelSaid.Person)]
    [TestCase(ModelSaid.Mismatch)]
    public void SomebodyOnlyTheLookingAgentSaw_KeepsIt(ModelSaid said) =>
        Assert.That(Judge(Empty with { Looker = said }), Is.EqualTo(KeepReason.MaybePerson));

    /// <summary>Something too faint for a box that may be a person keeps it, also beside a sure animal.</summary>
    [Test]
    public void AFaintPerson_KeepsIt([Values] bool isBesideADog)
    {
        var photo = Empty with { FoundFaintPerson = true, Found = isBesideADog ? [Find("dog", 0.9)] : [] };

        Assert.That(Judge(photo), Is.EqualTo(KeepReason.MaybePerson));
    }

    /// <summary>An animal counts from the measured score on, or when the Looking agent saw one.</summary>
    [TestCase("dog", 0.3, false, true)]
    [TestCase("animal", 0.3, false, true)]
    [TestCase("dog", 0.29, false, false)]
    [TestCase("dog", 0.1, true, true)]
    public void AnAnimal_KeepsIt_WhenItIsSureEnough(string kind, double sure, bool isSeen, bool isKept) =>
        Assert.That(Judge(Empty with { Found = [Find(kind, sure)], LookerSawAnimal = isSeen }),
            Is.EqualTo(isKept ? KeepReason.Animal : KeepReason.Nothing));

    /// <summary>A photo somebody asked for stays, with nothing on it too.</summary>
    [Test]
    public void OneThatWasAskedFor_Stays() =>
        Assert.That(Judge(Empty with { AskedFor = true }), Is.EqualTo(KeepReason.AskedFor));

    /// <summary>
    /// One that either didn't look at, or couldn't tell of, was not checked and stays. So does one the finder went
    /// through with fewer than five pieces, as it does on the processor.
    /// </summary>
    [Test]
    public void OneThatWasNotChecked_Stays()
    {
        KeptPhoto[] photos =
        [
            Empty with { Found = null },
            Empty with { FoundVehicles = null },
            Empty with { FoundFaintPerson = null },
            Empty with { PlacesLooked = null },
            Empty with { PlacesLooked = 3 },
            Empty with { Looker = null },
            Empty with { LookerWasUnsure = true }
        ];

        Assert.That(photos.Select(Judge), Is.All.EqualTo(KeepReason.NotChecked));
    }

    /// <summary>A parked car keeps no photo, however sure it is, from the first to the last of the event.</summary>
    [Test]
    public void AParkedCar_KeepsNone() =>
        Assert.That(JudgeAll(Here, Here, Here with { Left = 0.41 }, Here), Is.All.EqualTo(KeepReason.Nothing));

    /// <summary>A car that was parked keeps the photos round its leaving, and none of those long before.</summary>
    [Test]
    public void AParkedCarThatDrivesOff_KeepsThosePhotos()
    {
        KeptBox? away = null;
        KeptBox?[] places = [.. Enumerable.Repeat(Here, 6), Here with { Left = 0.1 }, away, away];

        Assert.That(JudgeAll(places), Is.EqualTo(new[]
        {
            KeepReason.Nothing, KeepReason.Nothing, KeepReason.MovingVehicle, KeepReason.MovingVehicle,
            KeepReason.MovingVehicle, KeepReason.MovingVehicle, KeepReason.MovingVehicle, KeepReason.Nothing,
            KeepReason.Nothing
        }));
    }

    /// <summary>A car that comes into view keeps its photo beside one that stands there all the time.</summary>
    [Test]
    public void ACarThatComes_KeepsIt_BesideAParkedOne()
    {
        var parked = Find("car", 0.9);
        var comes = new KeptFind("truck", 0.5, new KeptBox(0, 0.2, 0.2, 0.2));
        var photos = Photos([parked], [parked], [parked, comes]);

        Assert.That(JudgeAll(photos)[2], Is.EqualTo(KeepReason.MovingVehicle));
    }

    /// <summary>A slow car hardly moves from photo to photo, and still counts within two seconds.</summary>
    [Test]
    public void ASlowCar_KeepsThem()
    {
        KeptBox?[] places = [.. Enumerable.Range(0, 9).Select(at => Here with { Left = 0.1 + at * 0.03 })];

        Assert.That(JudgeAll(places), Is.All.EqualTo(KeepReason.MovingVehicle));
    }

    /// <summary>A car the finder is too unsure of keeps nothing, and a parked one turned faint isn't gone.</summary>
    [Test]
    public void AFaintCar_KeepsNone_AndIsNotGone()
    {
        KeptFind[] sure = [Find("car", 0.9)];
        KeptFind[] faint = [Find("car", 0.15)];

        Assert.That(JudgeAll(Photos([], faint, [])), Is.All.EqualTo(KeepReason.Nothing));
        Assert.That(JudgeAll(Photos(sure, faint, sure)), Is.All.EqualTo(KeepReason.Nothing));
    }

    /// <summary>A car on a photo with no other beside it may move for all anybody knows.</summary>
    [Test]
    public void ACarOnASinglePhoto_KeepsIt() =>
        Assert.That(JudgeAll(Here), Is.EqualTo(new[] { KeepReason.MovingVehicle }));

    /// <summary>A car the Looking agent saw drive keeps its photo, whatever the finder has.</summary>
    [Test]
    public void ACarTheLookingAgentSawDrive_KeepsIt() =>
        Assert.That(Judge(Empty with { LookerSawMovingVehicle = true }), Is.EqualTo(KeepReason.MovingVehicle));

    /// <summary>An event that was judged already changes only once something new is known of a photo.</summary>
    [Test]
    public void AJudgedEvent_ChangesOnlyWithSomethingNew()
    {
        var judged = KeepRule.Judge(EventOf([Empty]))!;
        var later = judged with { Photos = [judged.Photos[0] with { Found = [Find("person", 0.2)] }] };

        Assert.That(KeepRule.Judge(judged), Is.Null);
        Assert.That(KeepRule.Judge(later)!.Photos[0].Stays, Is.EqualTo(KeepReason.MaybePerson));
    }

    private static KeepReason? Judge(KeptPhoto photo) => JudgeAll([photo])[0];

    /// <summary>Photos half a second apart, each with one sure car at this place; none for no car.</summary>
    private static KeepReason?[] JudgeAll(params KeptBox?[] places) => JudgeAll(Photos(
        [.. places.Select(place => place is null ? Array.Empty<KeptFind>() : [new KeptFind("car", 0.9, place)])]));

    private static KeepReason?[] JudgeAll(IReadOnlyList<KeptPhoto> photos) =>
        [.. KeepRule.Judge(EventOf(photos))!.Photos.Select(photo => photo.Stays)];

    private static KeptPhoto[] Photos(params KeptFind[][] vehicles) =>
    [
        .. vehicles.Select((found, at) => Empty with
        {
            TakenAt = Began.AddSeconds(at * 0.5),
            FoundVehicles = found
        })
    ];

    private static KeptEvent EventOf(IReadOnlyList<KeptPhoto> photos) =>
        new(Began, NoticingSensors.Radar, "looker", "manager", photos);

    private static KeptFind Find(string kind, double sure) => new(kind, sure, Here);
}
