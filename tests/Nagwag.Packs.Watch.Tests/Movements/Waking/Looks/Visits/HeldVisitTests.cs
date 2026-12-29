using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Tests.People;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Looks.Visits;

/// <summary>
/// What the person is told over the looks of one visit, by a reader that wavers: everybody who comes at once, and a
/// doubt once.
/// </summary>
public sealed class HeldVisitTests
{
    private const string Hoodie =
        """{"clothing":"hoodie","colour":"black","hat":"none","shoes":"boots","carries":"nothing"}""";

    private const string Shirt =
        """{"clothing":"shirt","colour":"red","hat":"cap","shoes":"sandals","carries":"nothing"}""";

    /// <summary>The man in the hoodie, as a weak reader gives him from one look to the next.</summary>
    private static readonly string[] Weak =
    [
        """{"clothing":"jacket","colour":"blue","hat":"none","shoes":"cannot_tell","carries":"nothing"}""",
        """{"clothing":"cannot_tell","colour":"cannot_tell","hat":"none","shoes":"cannot_tell","carries":"nothing"}""",
        Hoodie,
        """{"clothing":"hoodie","colour":"grey","hat":"cannot_tell","shoes":"cannot_tell","carries":"tool"}"""
    ];

    /// <summary>
    /// The doubt whether it is still man 1 is told once, and after that he is as quiet as anybody who stays, though the
    /// reader never says who he is.
    /// </summary>
    [Test]
    public async Task ADoubtOfWhoeverStays_IsToldOnce()
    {
        await using var rig = new AwakeRig();
        var watchman = await BeginAsync(rig, "Man 1 sits down.", Person(Hoodie));
        for (var look = 2; look <= 10; look++)
        {
            var word = look % 3 == 0 ? "person" : "man";
            await LookAsync(rig, watchman, look, "", Person(Weak[look % Weak.Length], word: word));
        }

        Assert.That(rig.Told.Select(NamesIn), Is.EqualTo(new[] { "Man 1 sits down.", "man 1?" }));
    }

    /// <summary>
    /// Whoever comes is told of at once, though the AI finds nothing new and there are no more people than before. They
    /// are told of again once a second photo gave them a number, and a poor one between the two is no news.
    /// </summary>
    [Test]
    public async Task SomebodyElseInHisPlace_IsToldAtOnce()
    {
        await using var rig = new AwakeRig();
        var watchman = await BeginAsync(rig, "Man 1 sits down.", Person(Hoodie));
        await LookAsync(rig, watchman, 2, "", Person(Hoodie, "somebody_else"));
        await LookAsync(rig, watchman, 3, "", Person(Weak[1]));
        await LookAsync(rig, watchman, 4, "", Person(Hoodie, "somebody_else"));
        await LookAsync(rig, watchman, 5, "", Person(Hoodie, "on_the_list", 2));

        Assert.That(rig.Told.Select(NamesIn), Is.EqualTo(new[] { "Man 1 sits down.", "man ?", "man 2" }));
        Assert.That(rig.Told.Skip(1).Select(news => news.HasPhoto), Is.All.True);
    }

    /// <summary>
    /// Man 1 is out of one photo, and in the next the reader takes him for somebody else beside woman 2. He never
    /// becomes man 3, and the log says why each of them has the number they have.
    /// </summary>
    [Test]
    public async Task HeWhoWasOutOfOnePhoto_IsNeverANewMan()
    {
        await using var rig = new AwakeRig();
        var her = Person(Shirt, "on_the_list", 2, "woman");
        var watchman = await BeginAsync(rig, "Man 1 and woman 2 talk.", Person(Hoodie), Person(Shirt, word: "woman"));
        await LookAsync(rig, watchman, 2, "", her);
        await LookAsync(rig, watchman, 3, "", Person(Hoodie, "somebody_else"), her);
        await LookAsync(rig, watchman, 4, "", Person(Hoodie, "on_the_list", 1), her);

        Assert.That(rig.Told.Select(NamesIn),
            Is.EqualTo(new[] { "Man 1 and woman 2 talk.", "man ?, woman 2?", "man 1?, woman 2?" }));
        var why = rig.Log.Lines.Select(line => line.Text).Where(line => line.StartsWith("In the photo of"));
        Assert.That(why.Select(line => line[42..]),
            Is.EqualTo(new[]
            {
                "number 1: new, nobody to be.", "number 2: new, nobody to be.",
                "number 2: kept, by the reader's number.",
                "no number: waits for a second photo.", "number 2: kept, by the reader's number.",
                "number 1: kept, by the reader's number.", "number 2: kept, by the reader's number."
            }));
    }

    /// <summary>A third beside two is told of at once too, though two and three are both more than one.</summary>
    [Test]
    public async Task AThirdBesideTwo_IsToldAtOnce()
    {
        await using var rig = new AwakeRig();
        string[] two = [Person(Hoodie, "on_the_list", 1), Person(Shirt, "on_the_list", 2)];
        var watchman = await BeginAsync(rig, "Man 1 and man 2 talk.", Person(Hoodie), Person(Shirt));
        await LookAsync(rig, watchman, 2, "", two);
        await LookAsync(rig, watchman, 3, "", [.. two, Person(Shirt, "somebody_else", word: "woman")]);

        Assert.That(rig.Told.Select(NamesIn),
            Is.EqualTo(new[] { "Man 1 and man 2 talk.", "man 1?, man 2?, woman 3" }));
    }

    /// <summary>
    /// The second goes and comes back. That is told, as somebody who looks like man 2, and only the first time.
    /// </summary>
    [Test]
    public async Task WhoeverComesBack_IsToldOnceAsLookingLikeHim([Values("on_the_list", "cannot_tell")] string match)
    {
        await using var rig = new AwakeRig();
        var one = Person(Hoodie, "on_the_list", 1);
        var watchman = await BeginAsync(rig, "Man 1 and man 2 talk.", Person(Hoodie), Person(Shirt));
        await LookAsync(rig, watchman, 2, "", one);
        var back = Person(Shirt, match, match == "on_the_list" ? 2 : null);
        await LookAsync(rig, watchman, 3, "", one, back);
        await LookAsync(rig, watchman, 4, "", one, back);

        Assert.That(rig.Told.Select(NamesIn), Is.EqualTo(new[] { "Man 1 and man 2 talk.", "man 1?, man 2?" }));
    }

    /// <summary>More people than one sentence names are told of once too, as that there is more than one.</summary>
    [Test]
    public async Task ACrowdThatStays_IsToldOnce()
    {
        await using var rig = new AwakeRig();
        var four = Enumerable.Repeat(Person(Hoodie), 4).ToArray();
        var watchman = await BeginAsync(rig, "Man 1, man 2, man 3 and man 4 talk.", four);
        for (var look = 2; look <= 5; look++) await LookAsync(rig, watchman, look, "", four);

        Assert.That(rig.Told, Has.Count.EqualTo(2));
    }

    /// <summary>
    /// Words that name whoever stays get no "looks like" after them at every look. Once he has gone and somebody like
    /// him is back, they do.
    /// </summary>
    [Test]
    public async Task WhoeverStays_IsNotSaidToLookLikeHimselfEachTime()
    {
        await using var rig = new AwakeRig();
        var one = Person(Hoodie, "on_the_list", 1);
        var watchman = await BeginAsync(rig, "Man 1 sits down.", Person(Hoodie));
        await LookAsync(rig, watchman, 2, "Man 1 drinks.", one);
        await LookAsync(rig, watchman, 3, "Nobody is there.");
        await LookAsync(rig, watchman, 4, "Man 1 is back.", one);
        await LookAsync(rig, watchman, 5, "Man 1 stands up.", one);

        Assert.That(rig.Told.Select(news => news.Doubts?.OnlyLooksLike.Count ?? 0),
            Is.EqualTo(new[] { 0, 0, 0, 1, 0 }));
    }

    /// <summary>
    /// After the visit is over the count runs on. Whoever can't be told keeps the number when he looks the same.
    /// </summary>
    [Test]
    public async Task InTheNextVisit_HeOnlyLooksLikeMan1()
    {
        await using var rig = new AwakeRig();
        var watchman = await BeginAsync(rig, "Man 1 sits down.", Person(Hoodie));
        rig.Clock.Advance(TimeSpan.FromMinutes(12));
        await LookAsync(rig, watchman, 2, "", Person(Hoodie));
        rig.Clock.Advance(TimeSpan.FromMinutes(12));
        await LookAsync(rig, watchman, 3, "", Person(Shirt));

        Assert.That(rig.Told.Select(NamesIn), Is.EqualTo(new[] { "Man 1 sits down.", "man 1?", "man 2" }));
    }

    /// <summary>The first look of a visit, of which the person is told this.</summary>
    private static async Task<Watchman> BeginAsync(AwakeRig rig, string said, params string[] persons)
    {
        var watchman = new Watchman(rig);
        // With nobody remembered the reader is asked of no list.
        var first = persons.Select(person => person.Replace(NoList, "}"));
        watchman.Expect(Read([.. first]), said);
        rig.Move();
        await rig.UntilWokenAsync(1);
        return watchman;
    }

    /// <summary>The next look, 20 seconds later; with no words the AI found nothing new.</summary>
    private static async Task LookAsync(AwakeRig rig, Watchman watchman, int turn, string said, params string[] persons)
    {
        watchman.Expect(Read(persons), said, said == "" ? Finding.NothingNew : Finding.SomethingNew);
        rig.MoveAfterSeconds(20);
        await rig.UntilWokenAsync(turn);
    }

    private const string NoList = ""","match":"cannot_tell","like":null}""";

    /// <summary>Somebody as the reader lists them; it can't tell who they are unless a test says otherwise.</summary>
    private static string Person(string looks, string match = "cannot_tell", int? like = null, string word = "man") =>
        $$"""{"word":"{{word}}","looks":{{looks}},"match":"{{match}}","like":{{like?.ToString() ?? "null"}}}""";

    /// <summary>A reading that counts just the people it lists.</summary>
    private static string Read(IReadOnlyList<string> persons)
    {
        var count = persons.Count switch { 0 => "none", 1 => "one", _ => "more_than_one" };
        return $$"""
                 {"seen":[{"what":"A room.","pictures":[1]}],"cannot_tell":[],"people":"{{count}}",
                 "writing_to_you":false,"persons":[{{string.Join(',', persons)}}]}
                 """;
    }

    /// <summary>What the person was told: the AI's words, or the names the program gave them.</summary>
    private static string NamesIn(AwakeNews news) =>
        news.Said ?? string.Join(", ", news.Names?.Select(Descriptions.TellDoubt) ?? []);
}
