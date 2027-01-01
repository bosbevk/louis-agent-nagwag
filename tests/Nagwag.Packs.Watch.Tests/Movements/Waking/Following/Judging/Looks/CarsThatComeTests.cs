using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Waking.Turns;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Looks;

/// <summary>
/// A car that stands still is told of when the finder saw no vehicle before it came, and not when it was there first.
/// </summary>
public sealed class CarsThatComeTests
{
    private static readonly SpottedBox Car = Vehicle(0.96);

    /// <summary>The finder is sure of a car where the photo before had none, so the person hears of it.</summary>
    [Test]
    public async Task ACarWhereNoneWas_IsTold()
    {
        await using var rig = await EmptyYardAsync();

        Show(rig, Car);
        await rig.LookToTheEndAsync();

        Assert.That(rig.Follow.Steps, Is.EqualTo(new[] { "A silver sedan is standing in the middle." }));
        Assert.That(rig.Follow.Rig.Told[0] is { HasPhoto: true, Asks: true }, Is.True);
    }

    /// <summary>A car the description missed at first is still one that came.</summary>
    [Test]
    public async Task ACarTheDescriptionMissedAtFirst_IsToldOnce()
    {
        await using var rig = await EmptyYardAsync();
        rig.Finder.Vehicles = [Car];
        await rig.Follow.LookAsync();

        Show(rig, Car);
        await rig.LookUntilToldAsync(1);
        await rig.Follow.LookAsync();

        Assert.That(rig.Follow.Steps, Has.Count.EqualTo(1));
    }

    /// <summary>
    /// A faint find may be a gate, and a car of the first photo was parked there before, so neither is told.
    /// </summary>
    [TestCase(true, 0.4)]
    [TestCase(false, 0.96)]
    public async Task AFaintOneOrOneThatWasThere_IsNotTold(bool wasEmpty, double score)
    {
        await using var rig = wasEmpty ? await EmptyYardAsync() : new JudgeRig();

        Show(rig, Vehicle(score));
        await rig.Follow.LookAsync();

        Assert.That(rig.Follow.Steps, Is.Empty);
    }

    /// <summary>With a parked car in the photo before, nobody can say that this one came.</summary>
    [Test]
    public async Task ACarBesideOneTheFinderHadBefore_IsNotTold()
    {
        await using var rig = new JudgeRig();
        rig.Finder.Vehicles = [Vehicle(0.3)];
        await rig.Follow.LookAsync();

        Show(rig, Car);
        await rig.Follow.LookAsync();

        Assert.That(rig.Follow.Steps, Is.Empty);
    }

    /// <summary>
    /// A car that drove through is told as gone once, in the program's words, whatever the AI makes of its going.
    /// </summary>
    [Test]
    public async Task ACarThatDroveThrough_IsToldAsGoneOnceAndNotByTheAi()
    {
        await using var rig = await EmptyYardAsync();
        Show(rig, Car, "drives forward through fence");
        await rig.Follow.LookAsync();

        rig.Finder.Vehicles = [];
        rig.Follow.Show(FollowRig.Nobody.Replace("\"others\":[]",
            """
              "others":[{"kind":"thing","name":"metal fence","match":"another_one","like":null,"spot":"middle",
              "box":null,"colour":"brown","size":"medium","does":"stands"}]
              """, StringComparison.Ordinal));
        rig.Follow.End(Finding.SomethingNew,
            "A silver sedan was seen driving through the fence after it was partially moved.");
        await rig.Follow.LookAsync("the movement of 2027-01-10T18:00:09.000Z:");

        Assert.That(rig.Follow.Rig.Told.Select(news => news.Said ?? news.Steps), Is.EqualTo(new[]
        {
            "A silver sedan is driving forward through the fence, in the middle.", "The silver sedan is gone."
        }));
    }

    /// <summary>A visit whose first photo is an empty yard, for the reader and for the finder.</summary>
    private static async Task<JudgeRig> EmptyYardAsync()
    {
        var rig = new JudgeRig();
        rig.Finder.Vehicles = [];
        await rig.Follow.LookAsync();
        return rig;
    }

    /// <summary>From now on a sedan that does this there is described, and the finder has this.</summary>
    private static void Show(JudgeRig rig, SpottedBox found, string does = "stands")
    {
        rig.Finder.Vehicles = [found];
        rig.Follow.Show(FollowRig.Nobody.Replace("\"others\":[]",
            """
              "others":[{"kind":"vehicle","name":"silver sedan","match":"another_one","like":null,"spot":"middle",
              "box":[300,200,800,700],"colour":"grey","size":"large","does":"stands"}]
              """.Replace("stands", does, StringComparison.Ordinal), StringComparison.Ordinal));
    }

    private static SpottedBox Vehicle(double score) =>
        new(SpottedKind.Vehicle, new ViewArea(0.24, 0.25, 0.57, 0.49), score) { Name = "car" };
}
