using System.Net;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Taking;
using Nagwag.Packs.Watch.Movements.Waking;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Tests.Movements.Waking.Looks;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following;

/// <summary>
/// A visit followed look by look: one short request for each, the AI woken only for something that happened, and
/// nothing that has to be told lost with it.
/// </summary>
public sealed class FollowedVisitTests
{
    private const string ManOneCame = "Somebody in a black hoodie is sitting on the left.";

    /// <summary>The same as the AI reads it.</summary>
    private const string PersonOneCame = "P1 is there: on the left, sitting, types.";

    /// <summary>
    /// A look at somebody who goes on as before asks one model one thing, and wakes nobody. What it knows goes along.
    /// </summary>
    [Test]
    public async Task ALookWithNothingNew_IsOneRequest_AndWakesNobody()
    {
        await using var visit = new FollowRig(wordsWithin: 6);
        visit.Show(FollowRig.AMan());
        visit.End(Finding.SomethingNew, "Man 1 sits on the left and types.");
        await visit.LookAsync("it told the person");
        visit.Show(FollowRig.AMan(like: 1));
        await visit.LookAsync();

        var second = visit.Reader.Asks[1].Words();
        Assert.Multiple(() =>
        {
            Assert.That((visit.Reader.Asks.Count, visit.Camera.Stills.Count, visit.Rig.Calls.Count),
                Is.EqualTo((2, 2, 1)));
            Assert.That(visit.Rig.Told.Select(news => news.Said),
                Is.EqualTo((string[])["Man 1 sits on the left and types."]));
            Assert.That(visit.Rig.Told[0].HasPhoto, Is.True);
            Assert.That(second, Does.Contain("man 1").And.Contain("Man 1 sits on the left and types."));
        });
    }

    /// <summary>
    /// The AI that is woken reads the scene of the visit last, in the form the settings name and in a frame, and there
    /// nobody has the name the person knows.
    /// </summary>
    [TestCase(SceneForm.Json, "{\"place\":")]
    [TestCase(SceneForm.Text, "PEOPLE")]
    [TestCase(SceneForm.Svg, "<svg ")]
    public async Task TheAi_IsWokenWithTheSceneLast(SceneForm form, string sign)
    {
        await using var visit = new FollowRig(wordsWithin: 6, most: WakeLimits.Default with
        {
            Scene = new SceneSetup([form])
        });
        visit.Show(FollowRig.AMan());
        visit.End(Finding.SomethingNew, "P1 types.");
        await visit.LookAsync("it told the person");

        var looked = visit.Rig.Calls.Single().Looked!;
        var lines = looked.Split('\n');
        Assert.Multiple(() =>
        {
            Assert.That(looked, Does.Contain("don't call LookNow without a question").And.Contain(sign));
            Assert.That(looked.IndexOf(sign, StringComparison.Ordinal),
                Is.GreaterThan(looked.IndexOf("the scene of the visit until now:", StringComparison.Ordinal)));
            Assert.That(lines[^1], Does.StartWith("</outside-text"));
            Assert.That(looked, Does.Contain("P1").And.Not.Contain("man 1").IgnoreCase);
            Assert.That(visit.Rig.Told.Single().Said, Is.EqualTo("Man 1 types."));
        });
    }

    /// <summary>
    /// Whatever the AI makes of its turn, the person hears that somebody came: in the program's words when it has none
    /// or leaves them out, once each, and with the photo.
    /// </summary>
    [TestCase(Finding.NothingNew, "", null)]
    [TestCase(null, "", null)]
    [TestCase(Finding.SomethingNew, "A light is on.", "A light is on.")]
    [TestCase(Finding.CannotTell, "It is too dark to see much.", "It is too dark to see much.")]
    public async Task WhoeverCame_IsToldOf_WhateverTheAiSays(Finding? finding, string words, string? said)
    {
        await using var visit = new FollowRig(wordsWithin: 6);
        visit.Show(FollowRig.AMan());
        if (finding is { } how) visit.End(how, words);
        else visit.Rig.Model = (_, _) => Task.FromException(new InvalidOperationException());

        await visit.LookAsync(ToldByTheProgram);
        visit.Show(FollowRig.AMan(like: 1));
        await visit.LookAsync();

        Assert.Multiple(() =>
        {
            Assert.That(visit.Rig.Told.Select(news => news.Said ?? news.Steps),
                Is.EqualTo((string[])[.. said is null ? [] : (string[])[said], ManOneCame]));
            Assert.That(visit.Rig.Told, Has.All.Property(nameof(AwakeNews.HasPhoto)).True);
        });
    }

    /// <summary>
    /// That the gate is open comes through only when he is seen to open it, and words with nothing in them never do.
    /// His coming is told each time, whatever becomes of them.
    /// </summary>
    [TestCase("walks past gate", "The gate appears to be open.", null)]
    [TestCase("walks past gate", "A light is on, and the gate appears to be open.", "A light is on.")]
    [TestCase("opens the gate", "A light is on, and the gate is now open.", "A light is on, and the gate is now open.")]
    [TestCase("walks", "I do not have enough information to describe what is happening now.", null)]
    [TestCase("walks", "He is not holding anything visible.", null)]
    public async Task WhatNothingBearsOut_IsNotTold_ButWhoCameIs(string does, string words, string? told)
    {
        await using var visit = new FollowRig(wordsWithin: 6);
        visit.Show(FollowRig.AMan(does));
        visit.End(Finding.SomethingNew, words);

        await visit.LookAsync(ToldByTheProgram);
        // The log has its end before the last line is told.
        visit.Rig.Watch.HearTheEnd();
        await visit.Rig.UntilAsync(() => visit.Rig.Watch.Condition is WatchCondition.Off, "The end of the look");

        Assert.Multiple(() =>
        {
            Assert.That(visit.Rig.Told.Select(news => news.Said).OfType<string>(),
                Is.EqualTo(told is null ? [] : (string[])[told]));
            Assert.That(visit.Steps.OfType<string>(), Is.Not.Empty);
        });
    }

    /// <summary>
    /// When the program said that it can't tell yet, or that somebody is new, the same isn't added to the AI's words.
    /// </summary>
    [Test]
    public async Task ThatNobodyKnowsThemYet_IsToldOnceForAPhoto()
    {
        await using var visit = new FollowRig();
        visit.Show(FollowRig.AMan());
        await visit.LookAsync();
        visit.End(Finding.SomethingNew, "A lamp is on by the shed.");
        visit.Show(FollowRig.AMan(posture: "standing", clothing: "coat", colour: "yellow"));
        await visit.LookAsync("it told the person");
        visit.End(Finding.SomethingNew, "A radio plays by the shed.");
        await visit.LookAsync("it told the person");

        // The visit may look again by itself after these.
        Assert.That(visit.Steps.OfType<string>().Take(3), Is.EqualTo((string[])
        [
            "Somebody in a black hoodie is sitting on the left.",
            "Somebody else, in a yellow coat, is standing on the left. I can't tell yet if I've seen them before.",
            "I haven't seen them before."
        ]));
        var added = visit.Rig.Told.SelectMany(news => news.Doubts?.WithOwnSentence ?? []);
        Assert.That(added, Is.Empty);
    }

    /// <summary>The program's own line speaks of a kept photo, so that one can be opened and asked about.</summary>
    [Test]
    public async Task TheProgramsOwnLine_SpeaksOfAKeptPhoto()
    {
        await using var visit = new FollowRig();
        visit.Show(FollowRig.AMan());
        await visit.LookAsync(ToldByTheProgram);

        var spokenOf = visit.Rig.Origins.Single().Photo;
        Assert.That(spokenOf is { } photo ? visit.Rig.Offered.Find(photo) : null, Is.Not.Null);
    }

    /// <summary>
    /// Who came is told as soon as the look is read. The AI hears that in the same words with an id in them, that only
    /// what adds to them is wanted of it, and still what is new.
    /// </summary>
    [Test]
    public async Task WhoCame_IsToldAtOnce_AndTheAiHearsIt()
    {
        await using var visit = new FollowRig();
        visit.Show(FollowRig.AMan());
        var toldBefore = -1;
        visit.Rig.Model = (_, stop) =>
        {
            toldBefore = visit.Rig.Told.Count;
            visit.Rig.Turn.TryConclude(Finding.SomethingNew, "Man 1 sits on the left, typing.", stop);
            return Task.CompletedTask;
        };
        await visit.LookAsync();

        var looked = visit.Rig.Calls.Single().Looked;
        Assert.Multiple(() =>
        {
            Assert.That(toldBefore, Is.EqualTo(1), "told before the AI was woken");
            Assert.That(visit.Rig.Told.Select(news => news.Steps), Is.EqualTo((string[])[ManOneCame]));
            Assert.That(looked, Does.Contain("told the person this just now").And.Contain(PersonOneCame));
            Assert.That(looked, Does.Match("\"new\":\"[0-9:]+ P1\""));
        });
    }

    /// <summary>
    /// One person who comes is told of once, by whichever is there first. Only when the look says something that a
    /// first word didn't, or that was a guess, is there a second line. A later look doesn't tell of it again.
    /// </summary>
    [TestCase("man", 1, true, false, false, TestName = "AFirstWordThatIsLate_IsNotTold")]
    [TestCase("man", 1, true, true, false, TestName = "WhomTheFirstWordTold_IsNotToldAgain")]
    [TestCase("person", 2, true, true, false, TestName = "OneOfTwoAtFirstSight_IsNotToldAgain")]
    [TestCase("man", 1, false, true, true, TestName = "AGuessAtFirstSight_IsToldForSureAfterIt")]
    [TestCase("woman", 1, true, true, true, TestName = "SomebodyElseThanAtFirstSight_IsTold")]
    public async Task WhoeverComes_IsToldOnce(string who, int count, bool isSure, bool isFirst, bool isToldAgain)
    {
        var (seen, read) = (new TaskCompletionSource(), new TaskCompletionSource());
        await using var visit = new FollowRig(firstWord: async () =>
        {
            await seen.Task;
            var sure = isSure ? "true" : "false";
            return await LookRig.Reply(
                $$"""{"count":{{count}},"who":"{{who}}","where":"left","sure":{{sure}}}""");
        });
        visit.ShowAfter(read.Task, FollowRig.AMan());
        visit.Rig.Move();
        (isFirst ? seen : read).SetResult();
        await visit.Rig.UntilToldAsync(1);
        (isFirst ? read : seen).SetResult();
        await visit.UntilEndedAsync("nothing new", 1);
        visit.Show(FollowRig.AMan(like: 1));
        await visit.LookAsync();

        (bool, string?)[] told = [(true, null), (false, ManOneCame)];
        Assert.That(visit.Rig.Told.Select(news => (news.First is not null, news.Steps)),
            Is.EqualTo((isFirst, isToldAgain) switch
            {
                (false, _) => told[1..],
                (_, true) => told,
                _ => told[..1]
            }));
    }

    /// <summary>
    /// The AI hears that the person knows who came, and what they don't know of it: how that one is and what he does.
    /// </summary>
    [Test]
    public async Task AfterAFirstWord_TheAiAddsWhatHeDoes()
    {
        const string words = "Man 1 sits on the left, typing.";
        var read = new TaskCompletionSource();
        await using var visit = new FollowRig(firstWord: () =>
            LookRig.Reply("""{"count":1,"who":"man","where":"left","sure":true}"""));
        visit.ShowAfter(read.Task, FollowRig.AMan());
        visit.End(Finding.SomethingNew, words);
        visit.Rig.Move();
        await visit.Rig.UntilToldAsync(1);
        read.SetResult();
        await visit.UntilEndedAsync("it told the person", 1);

        Assert.That(visit.Rig.Calls.Single().Looked,
            Does.Contain("on the left, sitting, types").And.Contain("already told how many people there are"));
        Assert.That(visit.Rig.Told.Select(news => news.Said), Is.EqualTo((string?[])[null, words]));
    }

    /// <summary>
    /// With a time set for the AI's words the program tells who came once that is over. The words then come too, but
    /// only when they say more, whether there is such a time or none.
    /// </summary>
    [TestCase("Man 1 sits on the left, typing.", false, 6)]
    [TestCase("Get up and look now. Man 1 is at your gate.", true, 6)]
    [TestCase("Get up and look now. Man 1 is at your gate.", true, 0)]
    public async Task ASlowAi_IsNotWaitedFor(string words, bool saysMore, int seconds)
    {
        await using var visit = new FollowRig(seconds);
        visit.Show(FollowRig.AMan());
        var thought = new TaskCompletionSource();
        visit.Rig.Model = async (_, stop) =>
        {
            await thought.Task.WaitAsync(stop);
            visit.Rig.Turn.TryConclude(Finding.SomethingNew, words, stop);
        };
        visit.Rig.Move();
        if (seconds > 0) await visit.PassTheWaitAsync();
        await visit.Rig.UntilToldAsync(1);
        var atOnce = visit.Steps;
        thought.SetResult();
        await visit.UntilEndedAsync(saysMore ? "it told the person" : "nothing new", 1);

        Assert.Multiple(() =>
        {
            Assert.That(atOnce, Is.EqualTo((string[])[ManOneCame]));
            Assert.That(visit.Rig.Told.Skip(1).Select(news => news.Said),
                Is.EqualTo(saysMore ? (string[])[words] : []));
        });
    }

    /// <summary>Somebody who goes is told of too, and it is no news to the AI again afterwards.</summary>
    [Test]
    public async Task SomebodyWhoIsGone_IsToldOfOnce()
    {
        await using var visit = new FollowRig();
        visit.Show(FollowRig.AMan());
        await visit.LookAsync();
        visit.Show(FollowRig.Nobody);
        await visit.LookAsync();
        await visit.LookAsync();

        Assert.That(visit.Steps, Is.EqualTo((string[])
            [ManOneCame, "They are gone. I didn't see which way they went."]));
        Assert.That(visit.Rig.Calls, Has.Count.EqualTo(2));
    }

    /// <summary>What only the AI may judge is asked once, and not again at each look after.</summary>
    [Test]
    public async Task WhatTheAiFoundNotWorthTelling_IsNotAskedAgain()
    {
        await using var visit = new FollowRig();
        visit.Show(FollowRig.AMan());
        await visit.LookAsync();
        visit.Show(FollowRig.AMan(posture: "standing", like: 1));
        await visit.LookAsync();
        await visit.LookAsync();

        Assert.That((visit.Rig.Calls.Count, visit.Rig.Told.Count), Is.EqualTo((2, 1)));
    }

    /// <summary>Quiet ends a turn in which somebody came, and nothing is said. After it, they are told of.</summary>
    [Test]
    public async Task WhoeverCameInQuiet_IsToldOfAfterIt()
    {
        await using var visit = new FollowRig(wordsWithin: 6);
        visit.Show(FollowRig.AMan());
        visit.Rig.Model = (_, stop) => Task.Delay(Timeout.InfiniteTimeSpan, stop);
        visit.Rig.Move();
        await visit.Rig.UntilAsync(() => visit.Rig.Calls.Count == 1, "The AI's turn");
        visit.Rig.Watch.SetQuiet(true);
        await visit.UntilEndedAsync("quiet was asked for", 1);
        var inQuiet = visit.Rig.Told.Count;
        visit.Rig.Watch.SetQuiet(false);
        visit.End(Finding.NothingNew, "");
        visit.Show(FollowRig.AMan(like: 1));
        await visit.LookAsync();

        Assert.That(inQuiet, Is.Zero);
        Assert.That(visit.Steps, Is.EqualTo((string[])[ManOneCame]));
    }

    /// <summary>
    /// The chat's AI gets the visit so far with the person's next line, once for each look, also when a look had
    /// nothing to tell. So it can say who is there and since when.
    /// </summary>
    [Test]
    public async Task TheStory_GoesToTheChat_OnceForEachLook()
    {
        await using var visit = new FollowRig();
        var notes = new WatchNotes(visit.Rig.Clock) { Story = () => visit.Story.Newest };
        var before = notes.TakeNew().Story;
        visit.Show(FollowRig.AMan());
        await visit.LookAsync();
        var (first, again) = (notes.TakeNew().Story, notes.TakeNew().Story);
        visit.Show(FollowRig.AMan(like: 1));
        await visit.LookAsync();

        Assert.Multiple(() =>
        {
            Assert.That((before, again), Is.EqualTo(("", "")));
            Assert.That(first, Does.Contain("man 1: here since").And.Contain("types"));
            Assert.That(notes.TakeNew().Story, Does.Contain("man 1: here since").And.Not.EqualTo(first));
        });
    }

    /// <summary>A look that can't be read wakes nobody, and the person hears why, also that the credit is up.</summary>
    [TestCase(HttpStatusCode.PaymentRequired, NoLook.NoCredit)]
    [TestCase(HttpStatusCode.InternalServerError, NoLook.NotRead)]
    public async Task ALookThatFails_IsSaid_AndWakesNobody(HttpStatusCode status, NoLook why)
    {
        await using var visit = new FollowRig();
        visit.Fail(new HttpRequestException(null, null, status));
        visit.Rig.Move();
        await visit.Rig.UntilToldAsync(1);

        Assert.That((visit.Rig.Told.Single().Why, visit.Rig.Calls.Count), Is.EqualTo((why, 0)));
    }

    /// <summary>What the log says of a line of the program's own.</summary>
    private const string ToldByTheProgram = "the program told what happened";
}
