namespace Nagwag.Packs.Watch.Reading.First;

/// <summary>What somebody is at first sight.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum FirstWho
{
    /// <summary>A man.</summary>
    Man,

    /// <summary>A woman.</summary>
    Woman,

    /// <summary>A child.</summary>
    Child,

    /// <summary>A person, when nothing more can be told.</summary>
    Person
}
