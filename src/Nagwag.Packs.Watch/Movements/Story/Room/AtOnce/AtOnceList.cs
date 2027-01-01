using Nagwag.Devices.Contract.Ranges;

namespace Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;

/// <summary>
/// What the program warns the person of by itself, the moment a look shows it. Each part can be turned off.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
public sealed record AtOnceList
{
    /// <summary>The whole list, as the program comes with it.</summary>
    public static AtOnceList Default { get; } = new();

    /// <summary>Whether it warns of what looks like a weapon or a tool to break in with.</summary>
    public bool Weapon { get; init; } = true;

    /// <summary>Whether it warns of somebody who tries a gate, a door or a car.</summary>
    public bool GettingIn { get; init; } = true;

    /// <summary>Whether it warns of somebody who climbs a wall or a fence.</summary>
    public bool Climbing { get; init; } = true;

    /// <summary>Whether it warns of a covered face at night.</summary>
    public bool CoveredFaceAtNight { get; init; } = true;

    /// <summary>Whether it warns of somebody who stays long.</summary>
    public bool StayingLong { get; init; } = true;

    /// <summary>How long somebody may be there before that is long.</summary>
    public TimeSpan StaysLongAfter { get; init; } = TimeSpan.FromMinutes(2);

    /// <summary>What that may be set to.</summary>
    public static AllowedRange<TimeSpan> StaysLongAfterRange { get; } =
        new(TimeSpan.FromMinutes(1), TimeSpan.FromHours(1));

    /// <summary>The time of day at which the night begins, where the person is.</summary>
    public TimeSpan NightFrom { get; init; } = TimeSpan.FromHours(18);

    /// <summary>What that may be set to.</summary>
    public static AllowedRange<TimeSpan> NightFromRange { get; } =
        new(TimeSpan.FromHours(12), new TimeSpan(23, 59, 0));

    /// <summary>The time of day at which the night ends.</summary>
    public TimeSpan NightUntil { get; init; } = TimeSpan.FromHours(6);

    /// <summary>What that may be set to.</summary>
    public static AllowedRange<TimeSpan> NightUntilRange { get; } = new(TimeSpan.Zero, TimeSpan.FromHours(12));

    /// <summary>Where the person is, by which the time of day is told.</summary>
    public TimeZoneInfo Zone { get; init; } = TimeZoneInfo.Utc;

    /// <summary>Whether it is night then, by the clock alone and not by the light.</summary>
    public bool IsNight(DateTimeOffset at)
    {
        var time = TimeZoneInfo.ConvertTime(at, Zone).TimeOfDay;
        return time >= NightFrom || time < NightUntil;
    }
}
