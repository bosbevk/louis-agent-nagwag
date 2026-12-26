namespace Nagwag.Bench.Cli.Photos.Failures;

/// <summary>Why a photo can't be kept on this computer.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum KeepingFault
{
    /// <summary>The computer doesn't say where a person's own files go.</summary>
    NoPlace,

    /// <summary>The photo folder can't be closed to others.</summary>
    NotPrivate,

    /// <summary>The file couldn't be written.</summary>
    NotWritten
}
