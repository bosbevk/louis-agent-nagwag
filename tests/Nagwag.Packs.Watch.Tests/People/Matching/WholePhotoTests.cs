using Nagwag.Packs.Watch.Marks.Scales;
using Nagwag.Packs.Watch.People;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Tests.Reading.Fakes;

namespace Nagwag.Packs.Watch.Tests.People.Matching;

/// <summary>
/// Whose number each person of a photo keeps when the reader wavers over several at once: it goes by all that is known
/// of the whole photo, their place in the last one too, and never by the order they are listed in.
/// </summary>
public sealed class WholePhotoTests
{
    private const string AtTheBench = "100,300,300,900";
    private const string InTheMiddle = "450,400,600,900";
    private const string OnTheRight = "700,200,900,950";

    private const string Him = "man jacket green cap boots nothing";
    private const string Her = "woman dress red none sandals nothing";

    /// <summary>
    /// A man sits at a bench. A woman comes in and holds up a big dog, which the reader takes for a man. In the last
    /// photo it is sure of nobody, and lists the dog before him. He is man 1 all the same.
    /// </summary>
    [TestCase("him last")]
    [TestCase("him first")]
    public async Task ADogReadAsAMan_TakesNobodysNumber(string order)
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        await ShowAsync(people, $"{Him} {AtTheBench}");
        await ShowAsync(people, $"{Him} {AtTheBench}", $"{Her} {OnTheRight}");
        await ShowAsync(people, $"{Him} {AtTheBench}");
        var before = await ShowAsync(people, $"{Him} {AtTheBench}",
            $"man cannot_tell yellow cannot_tell cannot_tell cannot_tell {InTheMiddle}");

        const string dog = $"man jacket cannot_tell cannot_tell cannot_tell cannot_tell {InTheMiddle}";
        const string he = $"man cannot_tell cannot_tell cannot_tell cannot_tell cannot_tell {AtTheBench}";
        const string she = $"woman cannot_tell cannot_tell cannot_tell cannot_tell cannot_tell {OnTheRight}";
        var isLast = order == "him last";
        var last = await ShowAsync(people, isLast ? [she, dog, he] : [he, dog, she]);

        Assert.Multiple(() =>
        {
            Assert.That(before.Select(person => person.Number), Is.EqualTo(new int?[] { 1, null }),
                "one photo makes nobody new whom nothing says is somebody else");
            Assert.That((last[isLast ? 2 : 0].TellName(), last[isLast ? 0 : 2].TellName()),
                Is.EqualTo(("man 1", "woman 2")));
        });
    }

    /// <summary>
    /// Man 1 got up, and man 2 sits in his place now in a jacket like his. That one fits man 1 best of all, but then
    /// nobody is left whom the other could be. The whole photo decides, and not the closest pair alone.
    /// </summary>
    [Test]
    public async Task TheWholePhoto_CountsMoreThanTheClosestTwo()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        await ShowAsync(people, $"{Him} {AtTheBench}", $"man jacket red beanie shoes bag {OnTheRight}");

        var after = await ShowAsync(people,
            $"man jacket cannot_tell cannot_tell cannot_tell cannot_tell {AtTheBench}",
            $"man cannot_tell cannot_tell cap boots cannot_tell {InTheMiddle}");

        Assert.That(after.Select(person => person.TellName()), Is.EqualTo(new[] { "man 2", "man 1" }));
    }

    /// <summary>Clear clothes still count more than a place, so whoever walks takes his number along.</summary>
    [Test]
    public async Task WhoeverWalksInClearClothes_KeepsHisNumber()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        const string other = "man shirt red none sandals bag";
        await ShowAsync(people, $"{Him} {AtTheBench}", $"{other} {OnTheRight}");

        var after = await ShowAsync(people, $"{other} {AtTheBench}", $"{Him} {OnTheRight}");

        Assert.That(after.Select(person => person.TellName()), Is.EqualTo(new[] { "man 2", "man 1" }));
    }

    /// <summary>
    /// Two men changed places, and a photo that showed little of either mixed them up. The next clear one gives each
    /// his number back.
    /// </summary>
    [Test]
    public async Task AfterAMistake_AClearPhotoGivesHisNumberBack()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        const string other = "man shirt red none sandals bag";
        await ShowAsync(people, $"{Him} {AtTheBench}", $"{other} {OnTheRight}");
        const string poor = "man cannot_tell cannot_tell cannot_tell cannot_tell cannot_tell";
        var mixedUp = await ShowAsync(people, $"{poor} {AtTheBench}", $"{poor} {OnTheRight}");

        var clear = await ShowAsync(people, $"{other} {AtTheBench}", $"{Him} {OnTheRight}");

        Assert.That((mixedUp[0].TellName(), clear[0].TellName(), clear[1].TellName()),
            Is.EqualTo(("man 1", "man 2", "man 1")));
    }

    /// <summary>
    /// Somebody who fits nobody of the visit waits for a second photo. When that says no more, they are new then.
    /// </summary>
    [Test]
    public async Task SomebodyWhoFitsNobody_IsNewInTheSecondPhoto()
    {
        var people = new PeopleInThisChat(PeopleLimits.Default);
        await ShowAsync(people, $"{Him} {AtTheBench}", $"{Her} {OnTheRight}");
        await ShowAsync(people, $"{Him} {AtTheBench}");
        const string stranger = $"man cannot_tell red beanie cannot_tell bag {InTheMiddle}";

        var first = await ShowAsync(people, $"{Him} {AtTheBench}", stranger);
        var second = await ShowAsync(people, $"{Him} {AtTheBench}", stranger);

        Assert.That((first[1].Number, first[1].CameUnheard, second[1].TellName()),
            Is.EqualTo(((int?)null, true, "man 3")));
    }

    /// <summary>
    /// A photo as a reader lists it, each their word, five looks and four edges in thousandths. It never says whom
    /// anybody looks like.
    /// </summary>
    private static async Task<IReadOnlyList<SeenPerson>> ShowAsync(PeopleInThisChat people, params string[] persons)
    {
        var listed = people.List();
        var count = persons.Length > 1 ? "more_than_one" : "one";
        var model = PretendModel.Saying(
            $$"""
              {"seen":[],"cannot_tell":["much"],"people":"{{count}}","writing_to_you":false,
              "persons":[{{string.Join(',', persons.Select(person => Write(person, listed.Count > 0)))}}],"marks":[]}
              """);
        var limits = ReadingLimits.Default with { Places = new Thousandths() };
        var look = await new PictureReader(model, limits, TimeProvider.System).ReadLookAsync(
            new PictureToRead(ReadingTry.Sized(1000, 1000), Strip: null), listed, CancellationToken.None);
        return people.Name(look, listed);
    }

    private static string Write(string person, bool compares)
    {
        var words = person.Split(' ');
        var edges = words[6].Split(',');
        var match = compares ? """ "match":"cannot_tell","like":null, """ : "";
        return $$"""
                 {"word":"{{words[0]}}","looks":{"clothing":"{{words[1]}}","colour":"{{words[2]}}",
                 "hat":"{{words[3]}}","shoes":"{{words[4]}}","carries":"{{words[5]}}"},{{match}}
                 "left":{{edges[0]}},"top":{{edges[1]}},"right":{{edges[2]}},"bottom":{{edges[3]}}}
                 """;
    }
}
