using System.Text.Json;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Looks;

/// <summary>
/// A car in the very first photo of a visit is told of when the last look before it had none there, and never when it
/// was parked there already.
/// </summary>
public sealed class CarsOfTheVisitBeforeTests
{
    private const string Silver = "A silver sedan is standing in the middle.";
    private static readonly ViewArea Middle = new(0.3, 0.4, 0.35, 0.3);
    private static readonly ViewArea Left = new(0.02, 0.35, 0.25, 0.25);

    /// <summary>It drove in and set off the sensors, so the first photo has it. It is told of once.</summary>
    [Test]
    public async Task ACarThatCameBetweenTwoVisits_IsToldOnce()
    {
        await using var rig = new JudgeRig();
        await SeeAsync(rig, []);
        await BeginNextVisitAsync(rig);

        Show(rig, [Middle], "middle");
        // The look that tells of it ends after its line. Only then does the next one count as its own.
        await rig.Follow.LookAsync();
        await rig.Follow.LookAsync();
        await BeginNextVisitAsync(rig);
        await rig.Follow.LookAsync();

        Assert.That(rig.Follow.Steps, Is.EqualTo(new[] { Silver }));
        Assert.That(rig.Follow.Rig.Told[0] is { HasPhoto: true, Asks: true }, Is.True);
    }

    /// <summary>A parked car has another box in each photo, and one that is seen in part is still that one.</summary>
    [TestCase(0.3, 0.4, 0.35, 0.3)]
    [TestCase(0.33, 0.42, 0.33, 0.3)]
    [TestCase(0.3, 0.4, 0.16, 0.3)]
    public async Task ACarThatStoodThereBefore_IsNotTold(double left, double top, double width, double height)
    {
        await using var rig = new JudgeRig();
        await SeeAsync(rig, [Middle], "middle");
        await BeginNextVisitAsync(rig);

        await SeeAsync(rig, [new ViewArea(left, top, width, height)], "middle");

        Assert.That(rig.Follow.Steps, Is.Empty);
    }

    /// <summary>A finder with no answer for the first photo has one for the next, and then the car is told.</summary>
    [Test]
    public async Task WhereTheFinderHadNoAnswerAtFirst_TheNextLookTells()
    {
        await using var rig = new JudgeRig();
        await SeeAsync(rig, []);
        await BeginNextVisitAsync(rig);
        rig.Finder.Failure = new InvalidOperationException("It stopped.");
        await SeeAsync(rig, [Middle], "middle");
        var atFirst = rig.Follow.Steps.Count;

        rig.Finder.Failure = null;
        await rig.LookToTheEndAsync();

        Assert.That(atFirst, Is.Zero);
        Assert.That(rig.Follow.Steps, Is.EqualTo(new[] { Silver }));
    }

    /// <summary>The parked one is described in its own place, and only the other is told of.</summary>
    [Test]
    public async Task BesideAParkedCar_OnlyTheOneThatCameIsTold()
    {
        await using var rig = new JudgeRig();
        await SeeAsync(rig, [Left], "left");
        await BeginNextVisitAsync(rig);

        Show(rig, [Left, Middle], "left", "middle");
        await rig.LookToTheEndAsync();

        Assert.That(rig.Follow.Steps, Is.EqualTo(new[] { Silver }));
    }

    /// <summary>A parked car that the finder misses in one photo, and the reader still has, didn't go.</summary>
    [Test]
    public async Task AParkedCarTheFinderMissedOnce_IsNotTold()
    {
        await using var rig = new JudgeRig();
        await SeeAsync(rig, [Middle], "middle");
        await SeeAsync(rig, [], "middle");
        await BeginNextVisitAsync(rig);

        await SeeAsync(rig, [Middle], "middle");

        Assert.That(rig.Follow.Steps, Is.Empty);
    }

    /// <summary>One that drove off, by the finder and the reader, and comes home to its own place has come.</summary>
    [Test]
    public async Task ACarThatCameHome_IsTold()
    {
        await using var rig = new JudgeRig();
        await SeeAsync(rig, [Middle], "middle");
        await SeeAsync(rig, []);
        await BeginNextVisitAsync(rig);

        Show(rig, [Middle], "middle");
        await rig.LookToTheEndAsync();

        Assert.That(rig.Follow.Steps, Is.EqualTo(new[] { Silver }));
    }

    /// <summary>A view that moved puts the parked car elsewhere, as large as it was, and that is no news.</summary>
    [Test]
    public async Task AParkedCarInAViewThatMoved_IsNotTold()
    {
        await using var rig = new JudgeRig();
        await SeeAsync(rig, [Middle], "middle");
        await BeginNextVisitAsync(rig);

        await SeeAsync(rig, [new ViewArea(0.62, 0.38, 0.35, 0.3)], "right");

        Assert.That(rig.Follow.Steps, Is.Empty);
    }

    private static async Task SeeAsync(JudgeRig rig, ViewArea[] found, params string[] spots)
    {
        Show(rig, found, spots);
        await rig.Follow.LookAsync();
    }

    /// <summary>The finder is sure of cars here, and the reader describes one parked at each of these spots.</summary>
    private static void Show(JudgeRig rig, ViewArea[] found, params string[] spots)
    {
        rig.Finder.Vehicles = [.. found.Select(area => new SpottedBox(SpottedKind.Vehicle, area, 0.9))];
        var others = spots.Select(spot => new
        {
            kind = "vehicle",
            name = spot == "middle" ? "silver sedan" : "red hatchback",
            match = "another_one",
            like = (int?)null,
            spot,
            box = (int[]?)null,
            colour = spot == "middle" ? "grey" : "red",
            size = "large",
            does = "stands"
        });
        rig.Follow.Show(FollowRig.Nobody.Replace("\"others\":[]", $"\"others\":{JsonSerializer.Serialize(others)}",
            StringComparison.Ordinal));
    }

    /// <summary>
    /// It is quiet until the visit is over, so the next movement begins a new one. A turn that is at work ends first,
    /// or the jump would use its time up.
    /// </summary>
    private static async Task BeginNextVisitAsync(JudgeRig rig)
    {
        var watch = rig.Follow.Rig;
        await watch.UntilAsync(() => !watch.Clock.Runs(watch.Limits.TurnTime), "The end of the turn");
        watch.Watch.Hear(SensorsNow.Nothing);
        watch.PassBetweenTurns(watch.Limits.VisitOverAfter + TimeSpan.FromSeconds(1));
    }
}
