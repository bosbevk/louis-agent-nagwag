using System.Net.Sockets;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Health.Reporting;

namespace Nagwag.Packs.Watch.Health;

/// <summary>
/// What one read of an Eye's health brought: the health, or the kind of failure that kept it from being read.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0123-ask-the-type.md">the framework's ADR 0123: ask the type</seealso>
public sealed record HealthRead
{
    /// <summary>What an Eye without motors says of its head.</summary>
    private static readonly PartHealth NoHead =
        new(DevicePart.HeadPosition, PartCondition.NotFitted, PartReason.NotFitted);

    /// <summary>A read with one of the two in it, never both.</summary>
    private HealthRead(HealthReply? health, string? failure, bool isSilence = false)
    {
        Health = health;
        Failure = failure;
        IsSilence = isSilence;
    }

    /// <summary>
    /// Whether nothing answered at all: no connection, one that closed, or no answer in time. An Eye that answered
    /// something that is no health did answer.
    /// </summary>
    public bool IsSilence { get; }

    /// <summary>The health; none when it couldn't be read.</summary>
    public HealthReply? Health { get; }

    /// <summary>The kind of failure, by its type's name; none when the health was read.</summary>
    public string? Failure { get; }

    /// <summary>
    /// Whether the Eye itself says that it can't turn: its head, named once, isn't fitted. A health that couldn't be
    /// read, one with no head in it and a head that is down in any way all count as an Eye with motors.
    /// </summary>
    public bool HasNoMotors =>
        Health?.Parts.Where(part => part.Part == DevicePart.HeadPosition).ToList() is [var head] && head == NoHead;

    /// <summary>A read that brought this health.</summary>
    public static HealthRead Of(HealthReply health) => new(health, null);

    /// <summary>
    /// A read that failed. Only the failure's type is kept, since its message may hold words the Eye wrote.
    /// </summary>
    public static HealthRead Unread(Exception failure) =>
        new(null, failure.GetType().Name, IsNoAnswer(failure));

    /// <summary>
    /// Whether this may be the Eye of an earlier read: both can turn or neither can, and both name the same pretend
    /// parts and the same picture switch, or neither could be read. Its state, its parts' conditions and its warmth
    /// change by themselves, so they tell nothing.
    /// </summary>
    public bool IsSameEyeAs(HealthRead earlier) => (Health, earlier.Health) switch
    {
        (null, null) => true,
        ({ } now, { } then) => HasNoMotors == earlier.HasNoMotors &&
                               now.PicturesInWatching == then.PicturesInWatching &&
                               now.PretendParts.SequenceEqual(then.PretendParts),
        _ => false
    };

    /// <summary>
    /// Whether this failure means that nobody answered. A reply with a status, and one too big to take, are answers.
    /// </summary>
    private static bool IsNoAnswer(Exception failure) => failure switch
    {
        HttpRequestException refused =>
            refused is { StatusCode: null, HttpRequestError: not HttpRequestError.ConfigurationLimitExceeded },
        IOException or SocketException or TimeoutException or OperationCanceledException => true,
        _ => false
    };
}
