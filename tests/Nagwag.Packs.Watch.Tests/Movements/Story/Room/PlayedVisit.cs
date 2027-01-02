using System.Globalization;
using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Grounds;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Moves.Ways;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.Doing;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using Nagwag.Packs.Watch.Reading.People.Postures;
using Nagwag.Packs.Watch.Reading.Story;
using Nagwag.Packs.Watch.Reading.Story.Choices;

namespace Nagwag.Packs.Watch.Tests.Movements.Story.Room;

/// <summary>
/// A visit played look by look, three seconds apart, by a reader whose every word the test gives. All that is untold
/// after a look is told at once in the program's own words, unless the test says that it can't be.
/// </summary>
internal sealed class PlayedVisit
{
    private static readonly DateTimeOffset Start = new(2026, 12, 28, 14, 0, 0, TimeSpan.Zero);
    private readonly PeopleInThisChat _people = new(PeopleLimits.Default);
    private readonly VisitRoom _room;
    private int _looks;
    private TimeSpan _waited;

    /// <summary>A visit that just began.</summary>
    public PlayedVisit(RoomLimits? limits = null) => _room = new VisitRoom(_people, limits ?? RoomLimits.Default);

    /// <summary>The last look.</summary>
    public RoomLook Last { get; private set; } = null!;

    /// <summary>What the chat says of the last look, all that has to be told; empty for nothing.</summary>
    public string InTheChat { get; private set; } = "";

    /// <summary>What the chat says once of whoever is still there now; empty when that was said.</summary>
    public string TakeStillThere() => _room.TakeStillThere();

    /// <summary>What the chat says after a look at these people and others.</summary>
    public string Tell(params object[] seen)
    {
        See(seen);
        return InTheChat;
    }

    /// <summary>The story as it goes to an AI, its times as the clock of the visit has them.</summary>
    public string Story => _room.TellStory(TimeOf);

    /// <summary>Who was last seen and when, by the same clock.</summary>
    public string LastSeen => _room.TellLastSeen(TimeOf);

    /// <summary>Who the last look showed, by the same clock.</summary>
    public string Shown => _room.TellLastSeen(TimeOf, Last.At);

    /// <summary>The scene of the visit as text, with all that the last look left untold as new.</summary>
    public string Scene => new SceneSetup([SceneForm.Text]).Write(TakeScene().Scene, TimeOf);

    /// <summary>The scene of the visit at the last look, and its names.</summary>
    public TakenScene TakeScene() => _room.TakeScene(Last.Untold, Last.At, SceneBackground.Blank);

    /// <summary>Whether every sensor is quiet while the next looks are read; not, until a test says so.</summary>
    public bool IsQuiet { get; set; }

    /// <summary>Whether a person finder looks at each photo, so who has no box is only guessed to be there.</summary>
    public bool HasAFinder { get; init; }

    /// <summary>Whether somebody who was there wasn't in the last look, and isn't told of as gone yet.</summary>
    public bool MissesSomebody => _room.MissesSomebody;

    /// <summary>Nobody looks for this long.</summary>
    public void Wait(TimeSpan time) => _waited += time;

    /// <summary>How many animals and things go along with the next look.</summary>
    public int CountListed() => _room.ListOthers().Count;

    /// <summary>How many people go along with the next look, each with their clothes.</summary>
    public int CountPeopleListed() => _people.List().Count;

    /// <summary>What the person reads after a look at these people and others.</summary>
    public string See(params object[] seen) => See(new StoryReading(seen.OfType<StoryPerson>().Count(), false,
        [.. seen.OfType<StoryPerson>()], [.. seen.OfType<StoryOther>()], "", ""));

    /// <summary>What they read after a look with this reading.</summary>
    /// <param name="reading">What the reader says.</param>
    /// <param name="isTold">Whether the telling works.</param>
    public string See(StoryReading reading, bool isTold = true)
    {
        var at = Start.AddSeconds(3 * _looks++) + _waited;
        Last = _room.Take(reading, at, _people.List(), _room.ListOthers(), IsQuiet,
            HasAFinder ? new CountedPeople(reading.Persons.Count, reading.Persons.Count, []) : null);
        var said = StepWords.Tell(Last.Untold);
        InTheChat = _room.TellPlainly([.. Last.Untold.Where(step => step.MustBeTold)]);
        if (isTold && said.Length > 0) _room.NoteTold(Last, said, at);
        return said;
    }

    /// <summary>When the last look was.</summary>
    public DateTimeOffset Now => Last.At;

    /// <summary>The boxes gave these ways, and nothing is told of them before the next look.</summary>
    public void NoteWays(params SeenWay[] ways) => _room.Ways.Take(ways, Last.At);

    /// <summary>What the chat says once the person finder's boxes gave these ways; empty for nothing.</summary>
    public string TellWays(DateTimeOffset from, params SeenWay[] ways)
    {
        if (_room.Ways.Take(ways, from) is not { } untold) return "";

        Last = Last with { Untold = untold };
        var said = _room.TellPlainly([.. untold.Where(step => step.MustBeTold)]);
        _room.NoteTold(Last, said, Last.At);
        return said;
    }

    /// <summary>
    /// Somebody: their word, five looks and whom they are like, as "man hoodie black none boots 1", with "?" when the
    /// reader can't tell and "else" for somebody else.
    /// </summary>
    public static StoryPerson Who(string looks, string posture = "cannot_tell", string does = "",
        string? holds = "", string spot = "middle")
    {
        var words = looks.Split(' ');
        var worn = new PersonLooks(Of<ClothingKind>(words[1]), Of<ClothingColour>(words[2]), Of<HatKind>(words[3]),
            Of<ShoeKind>(words[4]), CarriedThing.CannotTell);
        int? like = int.TryParse(words[5], CultureInfo.InvariantCulture, out var number) ? number : null;
        var seen = new DescribedPerson(Of<PersonWord>(words[0]), worn, like)
        {
            IsSomebodyElse = words[5] == "else",
            Posture = Of<PersonPosture>(posture)
        };
        return new StoryPerson(seen, Of<StorySpot>(spot), null, does, holds);
    }

    /// <summary>An animal or a thing: its kind, colour and size, and what it is called.</summary>
    public static StoryOther What(string looks, string name, string does = "", bool isAnother = false)
    {
        var words = looks.Split(' ');
        return new StoryOther(Of<OtherKind>(words[0]), name, Of<ClothingColour>(words[1]), Of<OtherSize>(words[2]),
            null, isAnother, StorySpot.Left, null, does);
    }

    private static string TimeOf(DateTimeOffset at) => at.ToString("HH:mm:ss", CultureInfo.InvariantCulture);

    private static T Of<T>(string word)
        where T : struct, Enum => Enum.GetValues<T>().Single(choice => choice.Wire() == word);
}
