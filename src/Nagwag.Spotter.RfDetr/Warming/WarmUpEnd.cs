using Nagwag.Packs.Watch.Spotting.Answers;

namespace Nagwag.Spotter.RfDetr.Warming;

/// <summary>How a new spotter's look at an empty picture ended.</summary>
/// <param name="Took">How long it took, or how long was waited for it.</param>
/// <param name="Why">Why it didn't look; none when it did.</param>
/// <param name="Cause">The fault behind that, where there is one.</param>
public sealed record WarmUpEnd(TimeSpan Took, SpotterFailure? Why, Exception? Cause);
