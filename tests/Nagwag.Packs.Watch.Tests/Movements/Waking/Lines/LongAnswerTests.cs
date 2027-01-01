using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Lines;

/// <summary>An answer of a few sentences, through a whole turn: nothing that was seen is lost without a word.</summary>
public sealed class LongAnswerTests
{
    private const string TwoStart =
        "Man 1 sits at the desk in the front room with his hands behind his head, just as he did when I last told you.";

    private const string TwoPeople = TwoStart +
        " Woman 2 climbs in through the back window with a crowbar in her right hand and is now pulling the curtain " +
        "aside while she looks about her. Get up and look now.";

    private const string OneStart =
        "Man 1 stands beside your bakkie in the driveway, close to the front door of the house, in a dark coat and a " +
        "cap.";

    private const string TheAct = OneStart +
        " He has pushed something long and thin into the door on the driver side and he is pulling at the handle " +
        "with his other hand while he looks at the road. Get up and look now.";

    private const string DarkStart =
        "The picture is very dark and I can make out little more than the gate and part of the wall.";

    private const string Somebody = DarkStart +
        " Somebody may be lying on the ground beside the gate with one arm under them, though it could also be a bag " +
        "or a blanket that the wind blew there from the road.";

    private const string FireStart =
        "The gate is shut and the yard is empty in this picture, with the car where it always stands near the wall.";

    private const string Fire = FireStart +
        " Smoke and flames come out of the window of the back room, and the fire has already reached the edge of the " +
        "roof above it, so get up and look now, and go out by the front.";

    private const string AMan =
        """
        {"word":"man","looks":{"clothing":"coat","colour":"black","hat":"cap","shoes":"boots","carries":"nothing"}}
        """;

    private const string AWoman =
        """
        {"word":"woman","looks":{"clothing":"dress","colour":"red","hat":"none","shoes":"boots","carries":"bag"}}
        """;

    /// <summary>With the usual bound the person reads all of it, whoever was counted.</summary>
    [TestCase(TwoPeople, "more_than_one", AMan + "," + AWoman)]
    [TestCase(TheAct, "one", AMan)]
    [TestCase(Somebody, "cannot_tell", "")]
    [TestCase(Fire, "none", "")]
    public async Task ItIsTold_Whole(string answer, string people, string persons)
    {
        await using var rig = new AwakeRig();

        await TellAsync(rig, answer, people, persons);

        Assert.That((rig.Told[0].Said, rig.Told[0].InFull), Is.EqualTo((answer, (string?)null)));
    }

    /// <summary>
    /// With the least bound there is, the person reads its whole sentences, and all of it goes with the news. So the
    /// program can say that more was seen, and the AI they ask can tell the rest.
    /// </summary>
    [TestCase(TwoPeople, "more_than_one", AMan + "," + AWoman, TwoStart)]
    [TestCase(TheAct, "one", AMan, OneStart)]
    [TestCase(Somebody, "cannot_tell", "", DarkStart)]
    [TestCase(Fire, "none", "", FireStart)]
    public async Task PastTheBound_AllOfItGoesWithTheNews(string answer, string people, string persons, string read)
    {
        await using var rig = new AwakeRig(Least);

        await TellAsync(rig, answer, people, persons);

        Assert.That((rig.Told[0].Said, rig.Told[0].InFull), Is.EqualTo((read, answer)));
    }

    /// <summary>What the AI says of somebody's origin or skin is neither shown nor kept.</summary>
    [Test]
    public async Task WhatItSaysOfOrigin_IsLeftOut()
    {
        await using var rig = new AwakeRig();

        await TellAsync(rig, "A tall black man waits at the gate. His jacket is black.", "one", AMan);

        Assert.That((rig.Told[0].Said, rig.Told[0].InFull),
            Is.EqualTo(("A tall man waits at the gate. His jacket is black.", (string?)null)));
    }

    /// <summary>What is kept has a bound of its own, and ends whole there too.</summary>
    [Test]
    public async Task WhatIsKept_IsBounded()
    {
        await using var rig = new AwakeRig();
        const string sentence = "A dog runs past the gate and back. ";

        await TellAsync(rig, string.Concat(Enumerable.Repeat(sentence, 100)), "none", "");

        var inFull = rig.Told[0].InFull!;
        Assert.That((inFull.Length, inFull[^5..]), Is.EqualTo((57 * sentence.Length - 1, "back.")));
    }

    /// <summary>Somebody of before whom only the unread part names too surely is still said to look so.</summary>
    [Test]
    public async Task SomebodyInTheRest_IsStillOnlyLikeTheOneOfBefore()
    {
        await using var rig = new AwakeRig(Least);
        await TellAsync(rig, "Man 1 stands at the gate.", "one", AMan);
        var again = $"{AMan[..^1]},\"match\":\"on_the_list\",\"like\":1}}";
        var watchman = new Watchman(rig);
        watchman.Expect(Read("one", again), $"{FireStart} {DarkStart} He is back: man 1 stands at the back door now.");

        rig.MoveAfter(minutes: 12);
        await rig.UntilToldAsync(2);

        Assert.That(rig.Told[1].Said, Does.Not.Contain("man 1"));
        Assert.That(rig.Told[1].Doubts?.OnlyLooksLike.Select(person => person.TellName()),
            Is.EqualTo(new[] { "man 1" }));
    }

    /// <summary>The shortest answer a person can set.</summary>
    private static WakeLimits Least =>
        WakeLimits.Default with { AnswerLetters = WakeLimits.AnswerLettersRange.Least };

    /// <summary>One turn that sees these people and says this.</summary>
    private static async Task TellAsync(AwakeRig rig, string answer, string people, string persons)
    {
        var watchman = new Watchman(rig);
        watchman.Expect(Read(people, persons), answer);
        rig.Move();
        await rig.UntilToldAsync(1);
    }

    /// <summary>A reading that counts this many people and lists these.</summary>
    private static string Read(string people, string persons) =>
        $$"""
          {"seen":[{"what":"A yard.","pictures":[1]}],"cannot_tell":[],
          "people":"{{people}}","writing_to_you":false,"persons":[{{persons}}]}
          """;
}
