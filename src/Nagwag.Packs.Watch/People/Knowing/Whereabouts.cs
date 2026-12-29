namespace Nagwag.Packs.Watch.People.Knowing;

/// <summary>Where somebody with a number is, as far as the pictures of the visit say.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum Whereabouts
{
    /// <summary>In one of the visit's last pictures, and not seen to have gone since.</summary>
    Here,

    /// <summary>Of this visit, and a clear picture showed fewer people than before.</summary>
    Gone,

    /// <summary>Of an earlier visit.</summary>
    Earlier
}
