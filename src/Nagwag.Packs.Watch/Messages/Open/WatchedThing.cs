using System.ComponentModel;

namespace Nagwag.Packs.Watch.Messages.Open;

/// <summary>
/// The things that stay open for the whole visit once a photo showed one. It is a safety list, so a test holds all of
/// it. Each has the words a model may write for it, with commas between, and the first is what the person reads.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum WatchedThing
{
    [Description("gun, guns")] Gun,
    [Description("pistol, pistols")] Pistol,
    [Description("rifle, rifles")] Rifle,
    [Description("shotgun, shotguns")] Shotgun,
    [Description("revolver, revolvers")] Revolver,
    [Description("firearm, firearms")] Firearm,

    [Description("knife, knives")] Knife,
    [Description("dagger, daggers")] Dagger,
    [Description("axe, axes, ax")] Axe,
    [Description("hatchet, hatchets")] Hatchet,
    [Description("panga, pangas")] Panga,
    [Description("machete, machetes")] Machete,
    [Description("sword, swords")] Sword,
    [Description("spear, spears")] Spear,

    [Description("bat, bats")] Bat,
    [Description("baton, batons")] Baton,

    [Description("knobkierie, knobkieries, knobkerrie, knobkerries")]
    Knobkierie,

    [Description("crowbar, crowbars")] Crowbar,
    [Description("hammer, hammers")] Hammer,
    [Description("iron bar, iron bars")] IronBar,
    [Description("metal bar, metal bars")] MetalBar,

    [Description("tyre iron, tyre irons, tire iron, tire irons")]
    TyreIron,

    [Description("bolt cutter, bolt cutters")]
    BoltCutter,

    [Description("weapon, weapons")] Weapon
}
