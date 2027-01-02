using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

/// <summary>The light in the newest photo, as the Looking agent reads it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum SceneLight
{
    /// <summary>The photo doesn't let it tell, or there is none yet.</summary>
    [WireName("cannot_tell")] CannotTell,

    /// <summary>Day.</summary>
    [WireName("daylight")] Daylight,

    /// <summary>Between day and night.</summary>
    [WireName("dusk")] Dusk,

    /// <summary>Night, with no lamp on.</summary>
    [WireName("dark")] Dark,

    /// <summary>Night, with a lamp on.</summary>
    [WireName("lamp_light")] LampLight
}
