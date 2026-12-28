namespace Nagwag.Packs.Watch.Reading;

/// <summary>What is known of whether a model sees pictures, which the program's settings say for each model.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum PictureSight
{
    /// <summary>Nobody has tried it, so it is tried, and what it sees nothing in counts for nothing.</summary>
    Untried,

    /// <summary>It sees them.</summary>
    Yes,

    /// <summary>It reads text alone, so no picture goes to it.</summary>
    No
}
