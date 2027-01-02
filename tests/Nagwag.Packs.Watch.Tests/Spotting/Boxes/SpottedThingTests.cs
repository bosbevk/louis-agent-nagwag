using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;

namespace Nagwag.Packs.Watch.Tests.Spotting.Boxes;

/// <summary>A thing is near somebody when no more than their own height lies between.</summary>
public sealed class SpottedThingTests
{
    /// <summary>Somebody three tenths of the view high, in the middle of it.</summary>
    private static readonly ViewArea Somebody = new(0.45, 0.4, 0.1, 0.3);

    /// <summary>
    /// The view is wider than high, so three tenths of its height is less than two tenths of its width.
    /// </summary>
    [TestCase(0.45, 0.5, true, TestName = "In their hands")]
    [TestCase(0.70, 0.5, true, TestName = "Just near enough beside them")]
    [TestCase(0.73, 0.5, false, TestName = "Just too far beside them")]
    [TestCase(0.45, 0.95, true, TestName = "At their feet")]
    [TestCase(0.45, 0.0, false, TestName = "Too far above them")]
    [TestCase(0.68, 0.95, false, TestName = "Too far down and aside together")]
    public void AThing_IsNear_WithinTheirOwnHeight(double left, double top, bool isNear)
    {
        var thing = new SpottedThing(ThingKind.Knife, new ViewArea(left, top, 0.05, 0.05), 0.6);

        Assert.That(thing.IsNear(Somebody), Is.EqualTo(isNear));
    }

    /// <summary>Five kinds are vehicles, and two say something only near a person.</summary>
    [Test]
    public void SomeKinds_AreSetApart()
    {
        var kinds = Enum.GetValues<ThingKind>();

        Assert.That(kinds.Where(kind => kind.IsVehicle()), Is.EqualTo(new[]
        {
            ThingKind.Bicycle, ThingKind.Car, ThingKind.Motorcycle, ThingKind.Bus, ThingKind.Truck
        }));
        Assert.That(kinds.Where(kind => kind.NeedsAPerson()),
            Is.EqualTo(new[] { ThingKind.Knife, ThingKind.BaseballBat }));
    }
}
