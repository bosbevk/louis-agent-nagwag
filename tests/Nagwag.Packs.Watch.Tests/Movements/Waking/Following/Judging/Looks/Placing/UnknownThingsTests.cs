using System.Text.Json;
using Microsoft.Extensions.AI;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking.Words.Adding;
using Nagwag.Packs.Watch.Reading.Story.Others;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Tests.Movements.Story.Room;
using static Nagwag.Packs.Watch.Tests.Movements.Story.Room.PlayedVisit;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Looks.Placing;

/// <summary>A thing whose kind nobody could name is told in no line, and no AI hears of it.</summary>
public sealed class UnknownThingsTests
{
    private static readonly ViewArea Left = new(0, 0.65, 0.33, 0.34);

    /// <summary>
    /// The first run on the real street: the finder was late for the first photo and had a faint car in the next, and
    /// the person read "A white unknown is in the middle."
    /// </summary>
    [Test]
    public async Task AWhiteUnknown_IsNeverTold()
    {
        await using var rig = new JudgeRig();
        rig.Finder.Failure = new InvalidOperationException("It is late.");
        await SeeAsync(rig, "unknown", "left", "parked on side of street");
        rig.Finder.Failure = null;
        rig.Finder.Vehicles = [new SpottedBox(SpottedKind.Vehicle, Left, 0.15)];
        await SeeAsync(rig, "", "middle", "");
        await SeeAsync(rig, "unknown", "left", "");
        await SeeAsync(rig, "unknown white", "left", "parked on street");

        Assert.That(rig.Follow.Steps, Is.Empty);
        Assert.That(Heard(rig), Does.Not.Contain("white unknown").And.Not.Contain("the unknown"));
    }

    /// <summary>
    /// One single look: the finder has nobody and the model counts nobody, with no vehicle found or only a faint one.
    /// </summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task InASingleLookOfNobody_TheUnknownIsNotTold(bool hasAFaintCar)
    {
        await using var rig = new JudgeRig();
        rig.Finder.Vehicles = hasAFaintCar ? [new SpottedBox(SpottedKind.Vehicle, Left, 0.15)] : [];

        await SeeAsync(rig, "unknown white", "middle", "parked on street");

        Assert.That(rig.Follow.Steps, Is.Empty);
        Assert.That(rig.Logged.Single(), Does.Contain("The person finder says none, the model nobody"));
    }

    /// <summary>Where the finder is sure of a car there, the thing is that car.</summary>
    [Test]
    public async Task WhatTheFinderHasAKindFor_IsThatKind()
    {
        await using var rig = new JudgeRig();
        rig.Finder.Vehicles = [];
        rig.Follow.Show(FollowRig.Nobody);
        await rig.Follow.LookAsync();

        rig.Finder.Vehicles = [new SpottedBox(SpottedKind.Vehicle, Left, 0.9) { Name = "car" }];
        Show(rig, "unknown", "left", "");
        await rig.LookToTheEndAsync();

        Assert.That(rig.Follow.Steps, Is.EqualTo(new[] { "A white car is on the left." }));
    }

    /// <summary>
    /// The second run read "A grey street is in the middle." What the place itself is made of never came, also where
    /// the model calls it a vehicle and the finder is sure of a car.
    /// </summary>
    [Test]
    public async Task ThePlaceItself_IsNeverTold(
        [Values("grey street", "ground", "road", "pavement", "house", "sky")] string name,
        [Values("vehicle", "thing")] string kind)
    {
        await using var rig = new JudgeRig();
        rig.Finder.Vehicles = [];
        rig.Follow.Show(FollowRig.Nobody);
        await rig.Follow.LookAsync();

        rig.Finder.Vehicles = [new SpottedBox(SpottedKind.Vehicle, Left, 0.9)];
        Show(rig, name, "middle", "", kind);
        await rig.Follow.LookAsync();
        await rig.Follow.LookAsync();

        Assert.That(rig.Follow.Steps, Is.Empty);
    }

    /// <summary>What the Manager makes of such a thing goes, and who is there stays.</summary>
    [TestCase("A white object, the unknown, was seen on the left of the street at 16:05:10.", "")]
    [TestCase("A white object, the unknown, was seen moving across the place and is now on the left.", "")]
    [TestCase("I need more information about the unknown to tell you what I see.", "")]
    [TestCase("A grey street is in the middle.", "")]
    [TestCase("The sky is visible. The man waits.", "The man waits.")]
    [TestCase("An unknown is on the left. The man waits.", "The man waits.")]
    [TestCase("A white object is standing on the left.", "")]
    [TestCase("There is a small white object on the street.", "")]
    [TestCase("The man waits, and a white object is on the left.", "The man waits.")]
    [TestCase("Man 1 is climbing the fence with an unknown object.", "Man 1 is climbing the fence with something.")]
    [TestCase("Man 1 throws a white object over the fence.", "Man 1 throws a white object over the fence.")]
    public void WhatTheManagerSaysOfTheUnknown_Goes(string words, string told)
    {
        var visit = new PlayedVisit();
        visit.See(Who("man jacket blue none shoes ?", does: "climbing the fence"));

        Assert.That(new BorneOutWords().Keep(words, visit.Last), Is.EqualTo(told));
    }

    /// <summary>Somebody or a car nobody knows is no thing without a kind.</summary>
    [TestCase("An unknown man is at the gate.")]
    [TestCase("An unknown white car drives in.")]
    [TestCase("It is unknown where the man went.")]
    public void AnUnknownMan_Stays(string words) => Assert.That(UnknownSaid.TakeOut(words), Is.EqualTo(words));

    private static async Task SeeAsync(JudgeRig rig, string name, string spot, string does)
    {
        Show(rig, name, spot, does);
        await rig.Follow.LookAsync();
    }

    private static void Show(JudgeRig rig, string name, string spot, string does, string kind = "vehicle")
    {
        var other = new { kind, name, match = "another_one", spot, colour = "white", size = "small", does };
        rig.Follow.Show(FollowRig.Nobody.Replace("\"others\":[]", $"\"others\":[{JsonSerializer.Serialize(other)}]",
            StringComparison.Ordinal));
    }

    /// <summary>All the words that went to a model.</summary>
    private static string Heard(JudgeRig rig) => string.Join('\n', rig.Follow.Reader.Asks
        .SelectMany(ask => ask.Messages).SelectMany(message => message.Contents).OfType<TextContent>()
        .Select(text => text.Text));
}
