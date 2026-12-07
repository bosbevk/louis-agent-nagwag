using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Health.Trust;

/// <summary>
/// How far a part's word can be trusted at one moment: its health, whether its health check can see it, and a
/// version that rises each time that trust changes. Two snapshots with the same version saw no change between them.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: a presence reading counts only while its health check can see its sensor</seealso>
public sealed record PartTrust(PartHealth Health, bool Seen, long Version)
{
    /// <summary>The part is ok and its health check can see it, so what it reads counts.</summary>
    public bool IsTrusted => Counts(Health, Seen);

    /// <summary>A part's word counts while it is ok and its health check can see it.</summary>
    public static bool Counts(PartHealth health, bool seen) => health.Condition == PartCondition.Ok && seen;

    /// <summary>
    /// Whether a reading taken between this snapshot and a later one counts: trusted at both, with no change of
    /// trust between them.
    /// </summary>
    public bool HeldUntil(PartTrust after) => IsTrusted && after.IsTrusted && Version == after.Version;
}
