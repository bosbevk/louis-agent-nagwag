namespace Nagwag.Bench.Cli.Spotting.Failures;

/// <summary>
/// The spotter wasn't asked, or didn't look, with why as a code. It holds nothing of what the request said, since that
/// may be anybody's words.
/// </summary>
/// <param name="why">Why there is no answer.</param>
/// <param name="cause">What the spotter itself gave as its reason, or none.</param>
public sealed class SpotterAskException(SpotterAskFailure why, Exception? cause = null) : Exception(null, cause)
{
    /// <summary>Why there is no answer.</summary>
    public SpotterAskFailure Why { get; } = why;
}
