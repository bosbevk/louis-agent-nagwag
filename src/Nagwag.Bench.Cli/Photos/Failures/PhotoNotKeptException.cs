namespace Nagwag.Bench.Cli.Photos.Failures;

/// <summary>A photo that couldn't be kept, with why as a code. Nothing of it is left on the disk.</summary>
public sealed class PhotoNotKeptException(KeepingFault why, Exception? failure = null) : Exception(null, failure)
{
    /// <summary>Why it couldn't be kept.</summary>
    public KeepingFault Why { get; } = why;
}
