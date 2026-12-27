using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Packs.Watch.Health;

/// <summary>
/// What one read of an Eye's health brought: the health, or the kind of failure that kept it from being read.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record HealthRead
{
    /// <summary>A read with one of the two in it, never both.</summary>
    private HealthRead(HealthReply? health, string? failure)
    {
        Health = health;
        Failure = failure;
    }

    /// <summary>The health; none when it couldn't be read.</summary>
    public HealthReply? Health { get; }

    /// <summary>The kind of failure, by its type's name; none when the health was read.</summary>
    public string? Failure { get; }

    /// <summary>A read that brought this health.</summary>
    public static HealthRead Of(HealthReply health) => new(health, null);

    /// <summary>
    /// A read that failed. Only the failure's type is kept, since its message may hold words the Eye wrote.
    /// </summary>
    public static HealthRead Unread(Exception failure) => new(null, failure.GetType().Name);

    /// <summary>
    /// Whether this may be the Eye of an earlier read: both name the same pretend parts and the same picture switch, or
    /// neither could be read. Its state, its parts' conditions and its warmth change by themselves, so they tell
    /// nothing.
    /// </summary>
    public bool IsSameEyeAs(HealthRead earlier) => (Health, earlier.Health) switch
    {
        (null, null) => true,
        ({ } now, { } then) => now.PicturesInWatching == then.PicturesInWatching &&
                               now.PretendParts.SequenceEqual(then.PretendParts),
        _ => false
    };
}
