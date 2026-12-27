using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Packs.Watch.Telling;

/// <summary>One thing that happened, at the time the person's computer showed.</summary>
public sealed record News(EyeNews Kind, DateTimeOffset When, News.Walk? Movement = null)
{
    /// <summary>
    /// A movement shared by all its sightings and its photo. Keep the same instance until the last of them.
    /// </summary>
    public sealed class Walk
    {
    }

    /// <summary>How this kind of news is told.</summary>
    public NewsRule Rule => NewsRule.For(Kind);
}
