using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.Asking;

namespace Nagwag.Packs.Watch.Tests.Noticing;

/// <summary>What the pretend Eye does with one ask: this answer, after this long.</summary>
internal sealed record Reply(PresenceAnswer Answer, TimeSpan After)
{
    /// <summary>The motion sensor notices something and the radar doesn't, told at once.</summary>
    public static Reply Yes { get; } = Read(motionSensor: true, radar: false);

    /// <summary>The radar notices something and the motion sensor doesn't, told at once.</summary>
    public static Reply RadarYes { get; } = Read(motionSensor: false, radar: true);

    /// <summary>Both sensors notice something, told at once.</summary>
    public static Reply BothYes { get; } = Read(motionSensor: true, radar: true);

    /// <summary>Neither sensor notices anything, told at once.</summary>
    public static Reply No { get; } = Read(motionSensor: false, radar: false);

    /// <summary>The Eye's state lets nobody read, told at once.</summary>
    public static Reply Refused { get; } = new(PresenceAnswer.Refused, TimeSpan.Zero);

    /// <summary>The Eye answers at once without a reading of either sensor.</summary>
    public static Reply Unread { get; } = new(PresenceAnswer.Unread, TimeSpan.Zero);

    /// <summary>No reading comes of the ask, and that is clear at once.</summary>
    public static Reply Nothing { get; } = new(PresenceAnswer.Nothing, TimeSpan.Zero);

    /// <summary>A no that would take a minute, far longer than any ask may.</summary>
    public static Reply Held { get; } = No with { After = TimeSpan.FromMinutes(1) };

    /// <summary>How long the ask goes on once it was given up.</summary>
    public TimeSpan LetsGoAfter { get; init; }

    /// <summary>What each sensor says, told at once. Null is a half of the answer that is empty.</summary>
    public static Reply Read(bool? motionSensor, bool? radar) =>
        new(new PresenceAnswer(motionSensor, radar), TimeSpan.Zero);

    /// <summary>The same answer, this many seconds late.</summary>
    public Reply Late(double seconds) => this with { After = TimeSpan.FromSeconds(seconds) };
}
