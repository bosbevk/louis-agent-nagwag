namespace Nagwag.Spotter.RfDetr.Native;

/// <summary>
/// A call to Intel's C interface failed. Its message is Intel's own words, which may hold a path, so it is for the log
/// and never for the chat or a model.
/// </summary>
internal sealed class OpenVinoException(OpenVinoStatus status, string? intelText) : Exception(intelText)
{
    /// <summary>What the call answered.</summary>
    public OpenVinoStatus Status { get; } = status;
}
