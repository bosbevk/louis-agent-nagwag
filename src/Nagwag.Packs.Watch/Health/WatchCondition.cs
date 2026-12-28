namespace Nagwag.Packs.Watch.Health;

/// <summary>Whether the program looks by itself as it is now.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum WatchCondition
{
    /// <summary>It doesn't, and nothing the person types changes that.</summary>
    Off,

    /// <summary>It does, when a sensor notices something.</summary>
    On,

    /// <summary>It doesn't, since the person asked for quiet, until they ask it to listen again.</summary>
    Quiet
}
