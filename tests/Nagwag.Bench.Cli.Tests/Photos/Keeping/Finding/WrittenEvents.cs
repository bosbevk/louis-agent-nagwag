using System.Globalization;
using System.Text;
using Nagwag.Bench.Cli.Photos.Keeping;
using Nagwag.Bench.Cli.Photos.Keeping.Finding;
using Nagwag.Bench.Cli.Photos.Keeping.Finding.Pictures;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Bench.Cli.Starting.Sections.Keeping;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Photos.Losing;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.Doing.Choices;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Details;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding;

/// <summary>A folder with events in it: one the program wrote, and older ones a test plants.</summary>
internal sealed class WrittenEvents : IDisposable
{
    /// <summary>What the event the program wrote is called; its start is two hours ahead of UTC.</summary>
    public const string Name = "2026-12-31 20-15-03";

    /// <summary>What a photo's bytes say here, so a test can look for them.</summary>
    public const string PhotoBytes = "THE-PHOTO-ITSELF";

    private static readonly DateTimeOffset Began = new(2026, 12, 31, 18, 15, 3, TimeSpan.Zero);

    /// <summary>How far apart the photos with things are taken.</summary>
    public double SecondsApart { get; init; } = 5;

    private readonly string _person = Directory.CreateTempSubdirectory("kept-events-").FullName;

    /// <summary>The folder of all events.</summary>
    public string Root => Path.Combine(_person, "events");

    /// <summary>The folder of the event the program wrote.</summary>
    public string Folder => Path.Combine(Root, "2026-12-31", "20-15-03");

    /// <summary>Where the files for the program and its agents lie in that event, its index too.</summary>
    public string Agents => Path.Combine(Folder, "agents");

    /// <summary>What a test looks things up in, in a new start of the program.</summary>
    public IKeptEvents Events => new KeptEvents(Root, new TwoHoursAhead(Began.AddDays(1)));

    /// <summary>What a test finds photos in, likewise.</summary>
    public IKeptPictures Pictures => new KeptPictures(Root, new TwoHoursAhead(Began.AddDays(1)));

    /// <summary>
    /// Plants an event of the last day of the year with a photo at each of these seconds after it began, which all
    /// show these people.
    /// </summary>
    public void PlantPhotos(string time, IReadOnlyList<int> seconds, params KeptPerson[] people) =>
        PlantVisit(time, [.. seconds.Select(at => (at, people))]);

    /// <summary>Plants an event whose photos, each so many seconds after it began, show their own people.</summary>
    public void PlantVisit(string time, params (int At, KeptPerson[] People)[] seen) =>
        Plant(time, began => [.. seen.Select(one => ShotOf(began.AddSeconds(one.At), one.People, []))]);

    /// <summary>
    /// Plants an event with nobody in it, a photo every five seconds: the vehicles the model names, and the finder's
    /// finds.
    /// </summary>
    public void PlantThings(string time,
        params (string[] Named, KeptFind[]? Animals, KeptFind[]? Vehicles)[] seen) => Plant(time, began =>
    [
        .. seen.Select((one, at) => ShotOf(began.AddSeconds(at * SecondsApart), [], one.Named) with
        {
            Found = one.Animals,
            FoundVehicles = one.Vehicles
        })
    ]);

    /// <summary>A photo these people and vehicles were read on.</summary>
    private static KeptPhoto ShotOf(DateTimeOffset at, KeptPerson[] people, string[] vehicles)
    {
        // "silver sedan: is parked" has what the model says it does behind its name.
        var others = vehicles.Select(told => told.Split(": ")).Select(told =>
            new KeptOther("vehicle", told[0], "cannot_tell", "large", "left", null, told.ElementAtOrDefault(1) ?? ""));
        var story = new KeptStory(people, [.. others], "", "", MayBeMore: false, WordsLeftOut: false);
        var reading = new KeptReading(WatchPhotoStage.Story, at, people.Length, "said") { Story = story };
        return new KeptPhoto("../../x.jpg", at, AskedFor: false, [reading]);
    }

    private void Plant(string time, Func<DateTimeOffset, KeptPhoto[]> take)
    {
        var began = DateTimeOffset.ParseExact($"2026-12-31 {time} +02:00", "yyyy-MM-dd HH-mm-ss zzz",
            CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal);
        var photos = take(began);
        var folder = Plant("2026-12-31", time, "");
        new KeptEvent(began, NoticingSensors.Radar, "looker", "manager", photos).Write(folder, isFirst: false);
        for (var number = 1; number <= photos.Length; number++)
            File.WriteAllText(Path.Combine(folder, $"photo-{number}.jpg"), PhotoBytes);
    }

    /// <summary>Somebody who wears this.</summary>
    public static KeptPerson Wearing(string colour, string clothing, bool mayBeAnimal = false) =>
        new(null, "man", mayBeAnimal, colour, clothing, "none", "boots", "nothing", "standing", "left", null, "", null);

    /// <summary>The folder goes, with whatever a test left in it.</summary>
    public void Dispose() => Directory.Delete(_person, recursive: true);

    /// <summary>
    /// Keeps two photos: a man in a blue shirt who put a box down, told to the person, and one nobody read. Two more
    /// were lost.
    /// </summary>
    public async Task WriteAsync()
    {
        await using var kept = Open();
        await kept.KeepAsync(new PhotoEvent(Began, NoticingSensors.Radar), Photo(1));
        await kept.KeepAsync(new PhotoEvent(Began, NoticingSensors.Radar), Photo(2));
        kept.NoteRead(new WatchPhotoRead(Photo(1), WatchPhotoStage.Story, null, "a man at the gate", 1)
        {
            Story = Seen(),
            Names = ["man 1"],
            Found = new FoundInPhoto([new PhotoFind("person", 0.913, new ViewArea(0.1, 0.2, 0.3, 0.4))])
        });
        DoingStep[] steps = [new(DoingWho.Only, DoingKind.PutsDown, From: 4, To: 5, "a red crate")];
        kept.NoteRead(new WatchPhotoRead(Photo(2), WatchPhotoStage.Action, null, "waves")
        {
            Action = new WatchActionRead(null, [new WatchActionFrame(Photo(1), 4)], null)
            {
                Answer = new DoingReading(steps, "waves", DoingSeen.Clear)
                {
                    Persons =
                    [
                        new DoingLooks(StorySpot.Left,
                            new PersonDetails(HairKind.Bald, FaceKind.CoveredFace, AgeKind.Teenager))
                    ]
                }
            }
        });
        kept.NoteTold(new ToldLine(Began.AddSeconds(9), "I see man 1.", "I see man 1 with a lamp.", Photo(1)));
        kept.NoteLost(new PhotoEvent(Began, NoticingSensors.Radar),
            [new PhotoLoss(LossCause.Network, 2, Began.AddSeconds(5), TimeSpan.Zero)]);
    }

    /// <summary>What keeps photos here.</summary>
    public KeptPhotos Open() => new(new KeptPhotosOptions { Folder = Root }, _person, ("looker", "manager"),
        new TwoHoursAhead(Began));

    /// <summary>Plants an event whose index says just this, and gives its folder.</summary>
    public string Plant(string day, string time, string index)
    {
        var folder = Directory.CreateDirectory(Path.Combine(Root, day, time)).FullName;
        File.WriteAllText(Path.Combine(folder, "what-it-saw.json"), index);
        return folder;
    }

    /// <summary>One photo, with bytes a test can look for.</summary>
    public static EyePhoto Photo(long number) => new(Encoding.ASCII.GetBytes(PhotoBytes), "")
    {
        CaptureSequence = number,
        TakenAt = Began.AddSeconds(number)
    };

    /// <summary>All the lines that reading an event gives, as one text.</summary>
    public string Read(string name = Name, bool asDrawing = false) =>
        string.Join('\n', Events.Read(name, asDrawing, CancellationToken.None).Lines);

    private static StoryReading Seen()
    {
        var looks = new PersonLooks(ClothingKind.Shirt, ClothingColour.Blue, HatKind.Cap, ShoeKind.Boots,
            CarriedThing.Bag);
        var man = new DescribedPerson(PersonWord.Man, looks, null) { Posture = PersonPosture.Standing };
        var person = new StoryPerson(man, StorySpot.Left, new ViewArea(0.1, 0.2, 0.3, 0.4), "looks over the gate",
            "a lamp")
        {
            Details = new PersonDetails(HairKind.ShortDarkHair, FaceKind.Glasses, AgeKind.Adult)
        };
        var car = new StoryOther(OtherKind.Vehicle, "van", ClothingColour.White, OtherSize.Large, null, false,
            StorySpot.Right, null, "parked");
        return new StoryReading(1, false, [person], [car], "the gate is open", "behind the wall") { MayBeMore = true };
    }
}
