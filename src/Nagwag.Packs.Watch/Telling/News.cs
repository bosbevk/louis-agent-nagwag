using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Packs.Watch.Telling;

/// <summary>One thing that happened, at the time the person's computer showed.</summary>
public sealed record News(EyeNews Kind, DateTimeOffset When, News.Walk? Movement = null)
{
    /// <summary>
    /// A movement shared by all its sightings and its photo. Keep the same instance until the last of them.
    /// </summary>
    public sealed class Walk(DateTimeOffset began)
    {
        /// <summary>When the movement began, however late its photo came.</summary>
        public DateTimeOffset Began { get; } = began;
    }

    /// <summary>The first loss since the person last heard that this sensor was back.</summary>
    public DateTimeOffset? LostSince { get; init; }

    /// <summary>How many movements this one line tells of, the first of them at <see cref="When"/>.</summary>
    public int Times { get; init; } = 1;

    /// <summary>When the last of those movements began; none for one that was never put together with others.</summary>
    public DateTimeOffset? LastAt { get; init; }

    /// <summary>Whether this is the first movement of a visit, which has a line at once, whatever was said.</summary>
    public bool OpensVisit { get; init; }

    /// <summary>
    /// Whether this is the other sensor of a movement whose line named only one, so it is said to notice it too.
    /// </summary>
    public bool IsAlso { get; init; }

    /// <summary>
    /// Whether the sensors said it in their very first reading, so it is news only when somebody or something is there.
    /// </summary>
    public bool IsFromTheStart { get; init; }

    /// <summary>Whether the caller shows the waiting message before this line.</summary>
    public bool ComesLast => Kind is EyeNews.ListeningEnded or EyeNews.AnotherEye;

    /// <summary>Whether this news can still come from a photo already on its way.</summary>
    internal bool IsPhoto => Kind == EyeNews.PhotoOpened || Rule.About == NewsRule.Subject.Photos;

    /// <summary>How this kind of news is told.</summary>
    public NewsRule Rule => NewsRule.For(Kind);
}
