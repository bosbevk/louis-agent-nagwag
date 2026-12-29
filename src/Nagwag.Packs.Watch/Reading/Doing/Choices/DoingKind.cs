using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Reading.Doing.Choices;

/// <summary>What somebody or an animal did between two small photos, in one fixed word.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum DoingKind
{
    /// <summary>They sit down.</summary>
    [WireName("sits_down")] SitsDown,

    /// <summary>They stand up.</summary>
    [WireName("stands_up")] StandsUp,

    /// <summary>They walk into the picture.</summary>
    [WireName("walks_in")] WalksIn,

    /// <summary>They walk out of it.</summary>
    [WireName("walks_out")] WalksOut,

    /// <summary>They pick something up.</summary>
    [WireName("picks_up")] PicksUp,

    /// <summary>They put something down.</summary>
    [WireName("puts_down")] PutsDown,

    /// <summary>They drink.</summary>
    [WireName("drinks")] Drinks,

    /// <summary>They type.</summary>
    [WireName("types")] Types,

    /// <summary>They reach towards something.</summary>
    [WireName("reaches")] Reaches,

    /// <summary>They turn round.</summary>
    [WireName("turns")] Turns,

    /// <summary>They talk.</summary>
    [WireName("talks")] Talks,

    /// <summary>They stay as they are.</summary>
    [WireName("stays_still")] StaysStill,

    /// <summary>They open something.</summary>
    [WireName("opens")] Opens,

    /// <summary>They close something.</summary>
    [WireName("closes")] Closes,

    /// <summary>They climb.</summary>
    [WireName("climbs")] Climbs,

    /// <summary>They lie down.</summary>
    [WireName("lies_down")] LiesDown,

    /// <summary>They swing something.</summary>
    [WireName("swings")] Swings,

    /// <summary>They throw something.</summary>
    [WireName("throws")] Throws,

    /// <summary>Anything else.</summary>
    [WireName("other")] Other
}
