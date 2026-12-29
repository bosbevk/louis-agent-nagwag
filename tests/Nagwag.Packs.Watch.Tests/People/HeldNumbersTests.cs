using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Reading.People;
using Nagwag.Packs.Watch.Reading.People.Looks;
using static Nagwag.Packs.Watch.Tests.People.Descriptions;

namespace Nagwag.Packs.Watch.Tests.People;

/// <summary>
/// The numbers of one visit, over many pictures and a reader that wavers: a doubt keeps the number, and only a reason
/// in the picture gives a new one.
/// </summary>
public sealed class HeldNumbersTests
{
    private const string First = "hoodie black none boots nothing";
    private const string Second = "shirt red cap sandals nothing";

    /// <summary>
    /// One man in a black hoodie, as a weak reader gives him: the word, his looks, and whom it says he is.
    /// </summary>
    private static readonly string[] OneMan =
    [
        $"man {First} ?", "man hoodie blue none cannot_tell nothing ?", "man jacket black none boots nothing 1",
        "person jacket blue cannot_tell cannot_tell cannot_tell ?", "man hoodie black cannot_tell cannot_tell tool ?",
        "man cannot_tell cannot_tell cannot_tell cannot_tell cannot_tell ?", "person hoodie grey none boots nothing 1",
        "man shirt grey none cannot_tell other ?", $"man {First} 1", "man coat brown none cannot_tell nothing ?"
    ];

    /// <summary>One man read ten ways is man 1 in all ten.</summary>
    [Test]
    public void OneManReadTenWays_StaysMan1()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);

        var names = OneMan.Select(reading => See(people, reading)).ToList();

        Assert.That(names, Is.All.EqualTo("man 1"));
    }

    /// <summary>With another man beside him there are two numbers in twenty looks, and each keeps his own.</summary>
    [Test]
    public void TwoMenInTwentyLooks_HaveTwoNumbers()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);

        var names = OneMan.Concat(OneMan).Select(reading => See(people, reading, $"man {Second} ?")).ToList();

        Assert.That(names, Is.All.EqualTo("man 1, man 2"));
    }

    /// <summary>When they swap places their numbers go with them, whom the reader names or not.</summary>
    [TestCase("?", "?")]
    [TestCase("2", "1")]
    [TestCase("1", "2")]
    public void WhenTheySwapPlaces_TheirNumbersGoWithThem(string left, string right)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        See(people, $"man {First} ?", $"man {Second} ?");

        Assert.That(See(people, $"man {Second} {left}", $"man {First} {right}"), Is.EqualTo("man 2, man 1"));
    }

    /// <summary>Of two who look the same, each keeps the number of the place he was in.</summary>
    [Test]
    public void OfTwoWhoLookTheSame_ThePlaceDecides()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        var (window, door) = (new ViewArea(0.1, 0.2, 0.2, 0.6), new ViewArea(0.7, 0.2, 0.2, 0.6));
        people.Name(Placed(window, door), people.List());

        Assert.That(Tell(people.Name(Placed(door, window), people.List())), Is.EqualTo("man 2, man 1"));
    }

    /// <summary>
    /// The second goes and comes back under his number. The first time he is told of again he only looks like man 2,
    /// and once that was told he is no news.
    /// </summary>
    [TestCase("?", true)]
    [TestCase("2", false)]
    public void WhoeverComesBack_HasTheirNumberAndADoubt(string like, bool isUnsure)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        See(people, $"man {First} ?", $"man {Second} ?");
        var alone = See(people, $"man {First} ?");

        var back = Look(people, $"man {First} 1", $"man {Second} {like}");
        foreach (var person in back) people.NoteTold(person);
        var after = Look(people, $"man {First} 1", $"man {Second} ?");

        Assert.That((alone, Tell(back), Tell(after)), Is.EqualTo(("man 1", "man 1, man 2", "man 1, man 2")));
        Assert.That((back[1].IsUnsure, back[1].TellLabel(), after[1].IsUnsure),
            Is.EqualTo((isUnsure, "man 2?", false)));
    }

    /// <summary>Somebody else in the place of the first is new, however near their looks are.</summary>
    [Test]
    public void SomebodyElseInHisPlace_IsNew()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        See(people, $"man {First} ?");

        Assert.That(See(people, $"man {First} else"), Is.EqualTo("man 2"));
    }

    /// <summary>
    /// The word alone may be read wrong, and so may the clothes. When both are clearly another's, it is somebody else
    /// though the reader can't tell.
    /// </summary>
    [TestCase($"woman {First} ?", "man 1")]
    [TestCase($"man {Second} ?", "man 1")]
    [TestCase($"woman {Second} ?", "woman 2")]
    public void OneOddReading_IsNobodyNew(string reading, string named)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        See(people, $"man {First} ?");

        Assert.That(See(people, reading), Is.EqualTo(named));
    }

    /// <summary>Of three where two are known, only the third is new, wherever he stands.</summary>
    [Test]
    public void ThreeWhereTwoAreKnown_IsOneNew()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        See(people, $"man {First} ?", $"man {Second} ?");

        var three = See(people, $"man {First} ?", "man overall green beanie shoes bag ?", $"man {Second} ?");

        Assert.That(three, Is.EqualTo("man 1, man 3, man 2"));
    }

    /// <summary>
    /// A poor picture in the middle takes no number away and gives none: it is unsure, and whoever it doesn't show
    /// hasn't gone.
    /// </summary>
    [Test]
    public void APoorPicture_ChangesNobody()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        See(people, $"man {First} ?", $"man {Second} ?");

        var poor = Look(people, "person cannot_tell red cannot_tell cannot_tell cannot_tell else");
        var after = Look(people, $"man {First} 1", $"man {Second} 2");

        Assert.That((Tell(poor), poor[0].IsUnsure, Tell(after)), Is.EqualTo(("man 2", true, "man 1, man 2")));
        Assert.That(after.Select(person => person.IsUnsure || person.CameUnheard), Is.All.False);
    }

    /// <summary>
    /// In another visit somebody nobody can tell keeps the number when their looks fit, unsurely, and gets a new one
    /// when they don't.
    /// </summary>
    [TestCase($"man {First} ?", "man 1", true)]
    [TestCase($"man {First} else", "man 2", false)]
    [TestCase($"man {Second} ?", "man 2", false)]
    public void InAnotherVisit_TheLooksHaveToFit(string reading, string named, bool isUnsure)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        See(people, $"man {First} ?");
        people.BeginVisit();

        var seen = Look(people, reading);

        Assert.That((Tell(seen), seen[0].IsUnsure), Is.EqualTo((named, isUnsure)));
    }

    /// <summary>A picture with these people, whom the person is then told of by name.</summary>
    private static string See(PeopleInThisChat people, params string[] readings)
    {
        var seen = Look(people, readings);
        foreach (var person in seen) people.NoteTold(person);
        return Tell(seen);
    }

    /// <summary>
    /// What the chat makes of a picture with these people: each their word, five looks, and the number the reader
    /// says, "else" for somebody else or "?" when it can't tell.
    /// </summary>
    private static IReadOnlyList<SeenPerson> Look(PeopleInThisChat people, params string[] readings) =>
        people.Name(Descriptions.Look([.. readings.Select(Read)]), people.List());

    private static DescribedPerson Read(string reading)
    {
        var words = reading.Split(' ');
        var looks = new PersonLooks(Of<ClothingKind>(words[1]), Of<ClothingColour>(words[2]), Of<HatKind>(words[3]),
            Of<ShoeKind>(words[4]), Of<CarriedThing>(words[5]));
        int? like = int.TryParse(words[6], out var number) ? number : null;
        return new DescribedPerson(Of<PersonWord>(words[0]), looks, like) { IsSomebodyElse = words[6] == "else" };

        static T Of<T>(string word)
            where T : struct, Enum => Enum.GetValues<T>().Single(choice => choice.Wire() == word);
    }

    /// <summary>Two men who look the same, in these places.</summary>
    private static LookReading Placed(params ViewArea[] areas) => Descriptions.Look(Man(), Man()) with
    {
        Marks = new PhotoMarks([.. areas.Select((area, at) => new PhotoMark(area, MarkKind.Person, "", "", at))], 0)
    };

    private static string Tell(IReadOnlyList<SeenPerson> seen) =>
        string.Join(", ", seen.Select(person => person.TellName()));
}
