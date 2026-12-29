using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Packs.Watch.Photos.Failures;

/// <summary>
/// There is no photo, with why as a code and, when the Eye refused, its own words. Those are text from outside, so they
/// stand apart, and neither the message nor an exception underneath ever repeats them.
/// </summary>
public sealed class PhotoFailedException(PhotoFailure why, string? said = null, ToolRefusal? code = null)
    : Exception(null)
{
    /// <summary>Why there is no photo.</summary>
    public PhotoFailure Why { get; } = why;

    /// <summary>What the Eye said when it refused, or none when it didn't.</summary>
    public string? Said { get; } = said;

    /// <summary>The code beside those words, when the refusal had one.</summary>
    public ToolRefusal? Code { get; } = code;

    /// <summary>Whether the Eye had answered that it took the photo, so only the way here failed.</summary>
    public bool WasTaken { get; init; }
}
