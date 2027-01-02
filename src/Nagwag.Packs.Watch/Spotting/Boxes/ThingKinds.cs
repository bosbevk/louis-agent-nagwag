namespace Nagwag.Packs.Watch.Spotting.Boxes;

/// <summary>What sets some kinds of things apart from the others.</summary>
public static class ThingKinds
{
    /// <summary>Whether it is something to drive or ride.</summary>
    public static bool IsVehicle(this ThingKind kind) => kind is ThingKind.Bicycle or ThingKind.Car
        or ThingKind.Motorcycle or ThingKind.Bus or ThingKind.Truck;

    /// <summary>
    /// Whether it says something only near a person. Lying alone it is most often something else of that shape.
    /// </summary>
    public static bool NeedsAPerson(this ThingKind kind) => kind is ThingKind.Knife or ThingKind.BaseballBat;
}
