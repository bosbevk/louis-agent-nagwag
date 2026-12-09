using Nagwag.Storage;

namespace Nagwag.Devices.Drivers.InfraredLights;

/// <summary>
/// Where the lights' history lives, and where a writer for it comes from. An empty folder means there is none, and the
/// lights stay locked out. The writer is asked for only once qualification needs to save, never when the driver is
/// made.
/// </summary>
public sealed record HistoryLocation(string Folder, Func<DurableWriter> WriterSource)
{
    /// <summary>Whether a folder was named at all.</summary>
    public bool IsNamed => Folder.Length > 0;
}
