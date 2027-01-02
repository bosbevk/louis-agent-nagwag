using Microsoft.Extensions.Time.Testing;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Telling.Blocks;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Waking.Signs;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Reading.Form;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Bench.Cli.Tests.Telling.ToldLinesRig;

namespace Nagwag.Bench.Cli.Tests.Telling.Blocks;

/// <summary>
/// The chat shows who says what of a photo, under what the sensor noticed: each helper by its name, and the answer
/// below them. What nobody needs to read isn't there, and nothing about a person ever waits or goes missing.
/// </summary>
public sealed class PhotoBlocksTests
{
    private const string Row = "├ RF-DETR         ";
    private const string LastRow = "└ Looking agent   ";
    private const string Noticed = "18:00:00 The motion sensor noticed something";

    /// <summary>A whole evening on the screen at 80 columns: nobody, one person, and quiet.</summary>
    [Test]
    public async Task AnEvening_ReadsLikeTheApprovedForm()
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        var host = HostOf(rig);

        rig.Tell(EyeNews.MotionNoticed);
        Look(host, seconds: 2, nobody: true);
        host.Tell(Steps("A blue van is parked on the left.", 2), Origin);
        const string first = """

                             ● 18:00:00  The motion sensor noticed something: nobody, both agree
                               A blue van is parked on the left.

                             """;
        await rig.UntilDrawnAsync(first);

        rig.Pass(66);
        rig.Tell(EyeNews.MotionNoticed);
        host.TellFinding(Finder("1 person, 89% sure", seconds: 67));
        host.TellFinding(
            Model("1 person · A person in a green coat and a cap is standing beside a fence", seconds: 67));
        // The full reading comes later and lists somebody twice. It is for the room, and no row of the chat.
        host.TellFinding(Model("2 people · person, green coat; person, green coat", seconds: 67));
        host.Tell(Steps("Somebody is walking along the road, in the middle.", 67) with { Asks = true }, Origin);
        const string second = $"""
                               {first}
                               ● 18:01:06  The motion sensor noticed something
                                 ├ RF-DETR         1 person, 89% sure
                                 └ Looking agent   1 person · A person in a green coat and a cap is standing
                                                   beside a fence
                                 Somebody is walking along the road, in the middle. Want to see it?

                               """;
        await rig.UntilDrawnAsync(second);

        // Until it says that they are gone, a photo of nobody says nothing, a sensor before it or not.
        rig.Pass(5);
        rig.Tell(EyeNews.RadarNoticed);
        rig.Pass(5);
        Look(host, seconds: 77, nobody: true);
        Look(host, seconds: 83, nobody: true);
        host.Tell(Steps("They are gone. I didn't see which way they went.", 83), Origin);
        host.TellSign(Quiet);
        // That nobody is there is known by now, so no sensor's line says it again.
        rig.Tell(EyeNews.MotionNoticed);
        Look(host, seconds: 88, nobody: true);
        rig.Told.SayBeside("Last.");

        await rig.UntilDrawnAsync($"""
                                   {second}
                                   ● 18:01:23  They are gone. I didn't see which way they went.

                                   ● 18:06  It is quiet again. Nobody came back.
                                     Last.

                                   """);
    }

    /// <summary>
    /// A block that no sensor began has its words behind its time, and not the helpers' rows, so no time ever stands
    /// there with nothing behind it. What is said later of the same photo goes below.
    /// </summary>
    [Test]
    public async Task WithoutASensor_TheWordsStandBehindTheTime()
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        var host = HostOf(rig);
        Look(host, seconds: 7, nobody: false);
        rig.Pass(7);
        host.Tell(Steps("They are standing at the fence now.", 7), Origin);
        host.Tell(Steps("The one in the blue dress looks away.", 7), Origin);

        await rig.UntilDrawnAsync("""

                                  ● 18:00:07  They are standing at the fence now.
                                              The one in the blue dress looks away.

                                  """);
    }

    /// <summary>
    /// A third sentence and the next row of a long one stand under the first one's words too, and after another
    /// photo's time the next goes under that.
    /// </summary>
    [Test]
    public async Task MoreWordsOfAPhoto_StandUnderItsFirstOnes()
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        var host = HostOf(rig);
        Look(host, seconds: 7, nobody: false);
        rig.Pass(9);
        host.Tell(Steps("Somebody is at the fence.", 7), Origin);
        host.Tell(Steps("The one in the blue dress looks away.", 7), Origin);
        host.Tell(Steps("The one in the orange jacket is walking along the fence and looks over the gate.", 7), Origin);
        Look(host, seconds: 9, nobody: true);
        host.Tell(Steps("They are gone.", 9), Origin);
        host.Tell(Steps("I didn't see which way they went.", 9), Origin);

        await rig.UntilDrawnAsync("""

                                  ● 18:00:07  Somebody is at the fence.
                                              The one in the blue dress looks away.
                                              The one in the orange jacket is walking along the fence and looks
                                              over the gate.

                                  ● 18:00:09  They are gone.
                                              I didn't see which way they went.

                                  """);
    }

    /// <summary>
    /// However often a sensor notices something with nobody there, it is said once in ten minutes, whatever
    /// the program says of something else in between.
    /// </summary>
    [Test]
    public async Task NobodyAgainAndAgain_IsSaidOnce()
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        var host = HostOf(rig);
        const string nobody = $"{Noticed}: nobody, both agree";
        rig.Tell(EyeNews.MotionNoticed);
        Look(host, seconds: 1, nobody: true);
        await rig.UntilSaidAsync(nobody);

        rig.Pass(60);
        rig.Tell(EyeNews.MotionNoticed);
        Look(host, seconds: 61, nobody: true);
        rig.Told.SayBeside("Something else.");
        await rig.UntilSaidAsync(nobody, "Something else.");

        rig.Pass(540);
        rig.Tell(EyeNews.MotionNoticed);
        Look(host, seconds: 601, nobody: true);
        await rig.UntilSaidAsync(nobody, "Something else.",
            "18:10:00 The motion sensor noticed something: nobody, both agree");
    }

    /// <summary>
    /// A photo that takes long, or never comes, keeps no sensor's line from the person. The helpers then hang under it.
    /// </summary>
    [Test]
    public async Task ASensorsLine_WaitsTwentySecondsAndNoLonger()
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        var host = HostOf(rig);
        rig.Tell(EyeNews.MotionNoticed);
        // The clock moves on once the line is held, which only another thread can say.
        await PassUntilAsync(rig, () => rig.Screen.Texts.Count == 1);
        Assert.That(rig.Screen.Texts, Is.EqualTo((string[])[$"{Noticed}."]));
        Assert.That(rig.Clock.GetUtcNow() - Began, Is.GreaterThanOrEqualTo(TimeSpan.FromSeconds(20)));

        Look(host, seconds: 21, nobody: false);
        // Something of a later time came first, so this photo's words say their own.
        host.TellSign(Quiet);
        host.Tell(Steps("Somebody is there.", 21), Origin);

        await rig.UntilSaidAsync($"{Noticed}.", $"{Row}1 person, 88% sure\n{LastRow}1 person",
            "18:06  It is quiet again. Nobody came back.", "18:00:21  Somebody is there.");
    }

    /// <summary>A line the watch held for as long already isn't held again, and says when the sensor noticed.</summary>
    [Test]
    public async Task ALineThatWaitedAlready_ComesAtOnce()
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        rig.Pass(20);
        rig.Told.Tell(new News(EyeNews.MotionNoticed, Began, new News.Walk(Began)));

        await rig.UntilSaidAsync($"{Noticed}.");
    }

    /// <summary>A finder that takes a bush for an animal says nothing while the model answers, however long.</summary>
    [Test]
    public async Task ABushTheFinderTakesForAnAnimal_IsNobody()
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        var host = HostOf(rig);
        rig.Tell(EyeNews.MotionNoticed);
        host.TellFinding(Finder("nobody, but an animal", HelperSight.OnlyAnAnimal));
        rig.Pass(4);
        host.TellFinding(Model("nobody · an empty street", HelperSight.Nobody));

        await rig.UntilSaidAsync($"{Noticed}: nobody, both agree");
    }

    /// <summary>
    /// Photos of the same person say nothing, and neither does the sensor before them. One that brings an answer shows
    /// its rows first, and so does one in which the two don't agree.
    /// </summary>
    [Test]
    public async Task TheSamePersonAgain_IsShownOnceSomethingIsNew()
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        var host = HostOf(rig);
        const string rows = $"{Row}1 person, 88% sure\n{LastRow}1 person";
        rig.Tell(EyeNews.MotionNoticed);
        Look(host, seconds: 1, nobody: false);
        await rig.UntilSaidAsync($"{Noticed}\n{rows}");

        rig.Pass(5);
        rig.Tell(EyeNews.RadarNoticed);
        Look(host, seconds: 6, nobody: false);
        Look(host, seconds: 8, nobody: false);
        host.Tell(Steps("They are sitting on the left now.", 8), Origin);
        await rig.UntilSaidAsync($"{Noticed}\n{rows}", $"18:00:05 The radar noticed something\n{rows}",
            "They are sitting on the left now.");

        rig.Pass(60);
        rig.Tell(EyeNews.RadarNoticed);
        host.TellFinding(Finder("1 person, 88% sure", seconds: 66) with { People = 1 });
        host.TellFinding(Model("2 people", seconds: 66) with { People = 2 });

        await rig.UntilSaidAsync($"{Noticed}\n{rows}", $"18:00:05 The radar noticed something\n{rows}",
            "They are sitting on the left now.",
            $"18:01:05 The radar noticed something\n{Row}1 person, 88% sure\n{LastRow}2 people");
    }

    /// <summary>A photo that failed is told at once under the sensor's line, and never as nobody.</summary>
    [Test]
    public async Task AFailedLook_IsToldAtOnce_AndNeverAsNobody()
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        var host = HostOf(rig);

        rig.Tell(EyeNews.MotionNoticed);
        host.Tell(new AwakeNews(Began, Said: null, NoLook.NoPhoto), Origin);

        await rig.UntilSaidAsync($"{Noticed}.", "18:00:00  No photo came. Check the camera.");
        Assert.That(rig.Screen.Draw(80), Does.Contain("\n! 18:00:00  No photo came.").And.Not.Contain("nobody"));
    }

    /// <summary>When the chat ends while a sensor's line waits, it is still said.</summary>
    [Test]
    public async Task TheEndOfTheChat_LosesNoSensorsLine()
    {
        var rig = new ToldLinesRig(awaitsPhotos: true);
        rig.Tell(EyeNews.MotionNoticed);

        await rig.DisposeAsync();

        Assert.That(rig.Screen.Texts, Is.EqualTo((string[])[$"{Noticed}."]));
    }

    /// <summary>
    /// Too dark is never nobody, a finder that didn't look never agrees, and an animal may be news to somebody.
    /// </summary>
    [TestCase(HelperSight.Nobody, "nobody", HelperSight.CannotTell, "too dark to tell")]
    [TestCase(HelperSight.OnlyAnAnimal, "nobody, but an animal", HelperSight.OnlyAnAnimal, "nobody · a brown dog")]
    [TestCase(HelperSight.CannotTell, "didn't look", HelperSight.CannotTell, "no answer")]
    [TestCase(HelperSight.Nobody, "nobody", HelperSight.Somebody, "1 person, by the hedge")]
    public async Task WhatIsMoreThanNobody_KeepsItsRows(HelperSight finder, string found, HelperSight model,
        string told)
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        var host = HostOf(rig);

        rig.Tell(EyeNews.MotionNoticed);
        host.TellFinding(Finder(found, finder));
        host.TellFinding(Model(told, model));

        await rig.UntilSaidAsync($"{Noticed}\n{Row}{found}\n{LastRow}{told}");
    }

    /// <summary>
    /// Without the finder's word it never says that both agree, and waits first for a photo that both looked at.
    /// </summary>
    [Test]
    public async Task AFinderThatDidNotLook_AgreesWithNobody()
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        var host = HostOf(rig);

        rig.Tell(EyeNews.MotionNoticed);
        host.TellFinding(Finder("didn't look", HelperSight.CannotTell));
        host.TellFinding(Model("nobody", HelperSight.Nobody));
        rig.Told.WaitUntilSaid();
        Assert.That(rig.Screen.Texts, Is.Empty);
        rig.Pass(20);

        await rig.UntilSaidAsync($"{Noticed}: nobody, says the Looking agent");
    }

    /// <summary>
    /// A model that takes longer than three seconds holds nobody up whom the finder sees, and with something else said
    /// in between, the photo's own time stands before its answer.
    /// </summary>
    [Test]
    public async Task ALateAnswer_SaysTheTimeOfItsPhoto()
    {
        await using var rig = new ToldLinesRig(awaitsPhotos: true);
        var host = HostOf(rig);
        rig.Tell(EyeNews.MotionNoticed);
        host.TellFinding(Finder("1 person, 88% sure"));
        rig.Pass(3.1);
        const string first = $"{Noticed}\n{Row}1 person, 88% sure";
        await rig.UntilSaidAsync(first);

        host.TellFinding(Model("1 person"));
        rig.Told.SayBeside("Something else.");
        host.Tell(new AwakeNews(Began, "A man walks on the left.", Why: null, HasPhoto: true, PhotoAt: Began)
        {
            Asks = true
        }, Origin);

        await rig.UntilSaidAsync(first, $"{LastRow}1 person", "Something else.",
            "18:00:00  A man walks on the left. Want to see it?");
        Assert.That(rig.Told.Offer, Is.Not.Null, "a yes opens this photo");
    }

    /// <summary>What still waits when the person asks for quiet is never shown.</summary>
    [Test]
    public async Task InQuiet_NothingWaitingIsShown()
    {
        await using var rig = new ToldLinesRig();
        var host = HostOf(rig);
        host.TellFinding(Finder("1 person, 88% sure"));

        host.Hush();
        rig.Pass(4);
        rig.Told.SayBeside("After it.");

        await rig.UntilSaidAsync("After it.");
    }

    private static SignOfLife Quiet { get; } =
        new(SignKind.QuietAgain, Began.AddMinutes(6), Began, PeopleSeen.None, []);

    /// <summary>Only the row that comes before the Looking agent has looked says that more may follow.</summary>
    [Test]
    public void ARowThatComesFirst_SaysThatMoreMayFollow()
    {
        var clock = new FakeTimeProvider(Began);
        var said = new List<bool>();
        var blocks = new PhotoBlocks((text, _, _, _) => said.Add(text.HasMore), clock);

        blocks.Take(Finder("1 person"));
        clock.Advance(PhotoBlocks.LongestWait);
        blocks.Take(Model("1 person"));

        Assert.That(said, Is.EqualTo((bool[])[true, false]));
    }

    private static NewsOrigin Origin { get; } = new(NoticingSensors.Radar, Guid.NewGuid());

    private static AwakeHost HostOf(ToldLinesRig rig) => new(null!, rig.Told.Say,
        rig.Told.SayBeside, rig.Told.SayPassing, rig.Clock, new WatchNotes(rig.Clock));

    private static async Task PassUntilAsync(ToldLinesRig rig, Func<bool> holds)
    {
        for (var tries = 0; !holds() && tries < 200; tries++)
        {
            rig.Pass(0.1);
            await Task.Delay(10);
        }
    }

    private static void Look(AwakeHost host, int seconds, bool nobody)
    {
        var sees = nobody ? HelperSight.Nobody : HelperSight.Somebody;
        var people = nobody ? 0 : 1;
        host.TellFinding(Finder(nobody ? "nobody" : "1 person, 88% sure", sees, seconds) with { People = people });
        host.TellFinding(Model(nobody ? "nobody · an empty street" : "1 person", sees, seconds) with
        {
            People = people
        });
    }

    private static AwakeNews Steps(string words, int seconds) =>
        new(Began, Said: null, Why: null, HasPhoto: true, PhotoAt: Began.AddSeconds(seconds)) { Steps = words };

    private static HelperFinding Finder(string words, HelperSight sees = HelperSight.Somebody, int seconds = 0) =>
        new(HelperName.PersonFinder, words, sees, Began.AddSeconds(seconds));

    private static HelperFinding Model(string words, HelperSight sees = HelperSight.Somebody, int seconds = 0) =>
        new(HelperName.LookingAgent, words, sees, Began.AddSeconds(seconds));
}
