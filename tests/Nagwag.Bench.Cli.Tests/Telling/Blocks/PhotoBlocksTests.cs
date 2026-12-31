using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Telling.Blocks;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Bench.Cli.Tests.Telling.ToldLinesRig;

namespace Nagwag.Bench.Cli.Tests.Telling.Blocks;

/// <summary>
/// The chat shows who says what of a photo: each helper's finding by its name, and the answer below them. A photo in
/// which nobody is seen is one short line.
/// </summary>
public sealed class PhotoBlocksTests
{
    private const string Row = "├ RF-DETR         ";
    private const string LastRow = "└ Looking agent   ";

    /// <summary>Two people walk past: one block, with the Manager's words as the answer.</summary>
    [Test]
    public async Task APhotoWithPeople_IsOneBlock_WithTheManagersAnswer()
    {
        await using var rig = new ToldLinesRig();
        var host = HostOf(rig);

        host.TellFinding(Finder("1 person, 88% sure"));
        host.TellFinding(Model("2 people · a white car, parked"));
        host.Tell(News("Person 1 walks along the road on the left, and woman 2 is crossing it."), Origin);

        await rig.UntilSaidAsync(
            $"18:00:00  Photo 1\n{Row}1 person, 88% sure\n{LastRow}2 people · a white car, parked",
            "Manager: Person 1 walks along the road on the left, and woman 2 is crossing it. Want to see it?");
        Assert.That(rig.Told.Offer, Is.Not.Null, "a yes opens this photo");
    }

    /// <summary>An empty street is one short line, and never says that a finder agrees that didn't look.</summary>
    [TestCase(HelperSight.Nobody, "18:00:00  Photo 1: nobody, both agree")]
    [TestCase(HelperSight.CannotTell, "18:00:00  Photo 1: nobody, says the Looking agent")]
    public async Task AnEmptyStreet_IsOneLine(HelperSight finder, string expected)
    {
        await using var rig = new ToldLinesRig();
        var host = HostOf(rig);

        host.TellFinding(Finder("nobody", finder));
        host.TellFinding(Model("nobody · an empty street", HelperSight.Nobody));

        await rig.UntilSaidAsync(expected);
    }

    /// <summary>Too dark is never nobody, and neither is an animal that somebody may want to hear of.</summary>
    [TestCase(HelperSight.Nobody, "nobody", HelperSight.CannotTell, "too dark to tell")]
    [TestCase(HelperSight.OnlyAnAnimal, "nobody, but an animal", HelperSight.Nobody, "nobody · a brown dog")]
    public async Task WhatIsMoreThanNobody_KeepsItsBlock(HelperSight finder, string found, HelperSight model,
        string told)
    {
        await using var rig = new ToldLinesRig();
        var host = HostOf(rig);

        host.TellFinding(Finder(found, finder));
        host.TellFinding(Model(told, model));

        await rig.UntilSaidAsync($"18:00:00  Photo 1\n{Row}{found}\n{LastRow}{told}");
    }

    /// <summary>A maybe and a late Manager are both told by the program, under its own name.</summary>
    [TestCase("Maybe a person. I'm still looking.")]
    [TestCase("Man 1 is there: on the left, standing.")]
    public async Task WhatTheProgramTells_IsUnderItsOwnName(string steps)
    {
        await using var rig = new ToldLinesRig();
        var host = HostOf(rig);

        host.TellFinding(Finder("nobody", HelperSight.Nobody));
        host.TellFinding(Model("1 person"));
        host.Tell(News(said: null) with { Steps = steps }, Origin);

        await rig.UntilSaidAsync($"18:00:00  Photo 1\n{Row}nobody\n{LastRow}1 person",
            $"Program: {steps} Want to see it?");
    }

    /// <summary>
    /// A model that takes longer than three seconds holds nothing up. Once something else was said in between, the
    /// photo's time and number stand above its next line again.
    /// </summary>
    [Test]
    public async Task ALateAnswer_SaysWhichPhotoItIsAbout()
    {
        await using var rig = new ToldLinesRig();
        var host = HostOf(rig);
        host.TellFinding(Finder("1 person, 88% sure"));
        rig.Pass(2.9);
        rig.Told.SayBeside("Something else.");
        await rig.UntilSaidAsync("Something else.");

        rig.Pass(0.2);
        var first = $"18:00:00  Photo 1\n{Row}1 person, 88% sure";
        await rig.UntilSaidAsync("Something else.", first);
        host.TellFinding(Model("1 person"));
        host.TellFinding(Finder("nobody", HelperSight.Nobody, seconds: 3));
        host.TellFinding(Model("nobody", HelperSight.Nobody, seconds: 3));
        host.Tell(News("A man walks on the left."), Origin);

        await rig.UntilSaidAsync("Something else.", first, $"{LastRow}1 person",
            "18:00:03  Photo 2: nobody, both agree",
            "18:00:00  Photo 1\nManager: A man walks on the left. Want to see it?");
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

    /// <summary>A line about no photo, or one no helper told of, stays as it is.</summary>
    [Test]
    public async Task ALineOfNoSuchPhoto_HasNoBlock()
    {
        await using var rig = new ToldLinesRig();
        var host = HostOf(rig);

        host.Tell(News("A man walks on the left."), Origin);
        host.Tell(new AwakeNews(Began, Said: null, NoLook.SeesAgain), Origin);

        await rig.UntilSaidAsync("18:00  A man walks on the left. Want to see it?", "18:00  I can see again.");
    }

    private static NewsOrigin Origin { get; } = new(NoticingSensors.Radar, Guid.NewGuid());

    private static AwakeHost HostOf(ToldLinesRig rig) => new(null!, new ChatPause(), rig.Told.Say,
        rig.Told.SayBeside, rig.Told.SayPassing, rig.Clock, new WatchNotes(rig.Clock));

    private static AwakeNews News(string? said) =>
        new(Began, said, Why: null, HasPhoto: true, PhotoAt: Began) { Asks = true };

    private static HelperFinding Finder(string words, HelperSight sees = HelperSight.Somebody, int seconds = 0) =>
        new(HelperName.PersonFinder, words, sees, Began.AddSeconds(seconds));

    private static HelperFinding Model(string words, HelperSight sees = HelperSight.Somebody, int seconds = 0) =>
        new(HelperName.LookingAgent, words, sees, Began.AddSeconds(seconds));
}
