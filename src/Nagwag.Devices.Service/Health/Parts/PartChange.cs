using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Service.Health.Parts;

/// <summary>A part's health before a driver's answer changed it, and after.</summary>
internal sealed record PartChange(PartHealth Was, PartHealth Now)
{
    /// <summary>
    /// Whether the change is news for the log: every change but a part's first answer of ok, which is how each
    /// healthy part starts.
    /// </summary>
    public bool IsWorthALine => !(Was.Reason == PartReason.NotCheckedYet && Now.Condition == PartCondition.Ok);
}
