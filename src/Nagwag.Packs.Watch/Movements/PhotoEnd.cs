namespace Nagwag.Packs.Watch.Movements;

/// <summary>How a photo that a movement was the reason for ended, once the camera had been asked for it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum PhotoEnd
{
    /// <summary>The person's screen took it. Nobody knows whether they have seen it.</summary>
    Opened,

    /// <summary>The Eye never said no, and yet no whole photo came: lost, too late, too big or none at all.</summary>
    DidntArrive,

    /// <summary>The Eye said no.</summary>
    Refused,

    /// <summary>
    /// The Eye broke off the last try because its state changed. After two tries that was so both times; after one,
    /// it couldn't be asked once more.
    /// </summary>
    CutOff,

    /// <summary>It came, and couldn't be kept or opened on this computer.</summary>
    CouldntOpen
}
