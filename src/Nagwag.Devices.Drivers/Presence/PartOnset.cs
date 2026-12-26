using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Drivers.Presence;

/// <summary>
/// Whether one part's turn from ok to a fault is still to be thrown. It is thrown once, and then not again until a
/// health check has shown the part ok.
/// </summary>
internal sealed class PartOnset
{
    /// <summary>How a part stands with whoever reads it.</summary>
    private enum Standing
    {
        /// <summary>Nobody has seen it ok yet, so it has nothing to turn from.</summary>
        NeverOk,

        /// <summary>A read or a check saw it ok, so its next fault is thrown.</summary>
        SeenOk,

        /// <summary>Its fault was thrown, and only a check that shows it ok ends that.</summary>
        Thrown
    }

    private Standing _standing = Standing.NeverOk;
    private int _failedSpellsKnown;

    /// <summary>
    /// The failure for a read to throw, or none: a fault the part has now, or a spell of failed reads that began since
    /// it was seen ok, even one that is over.
    /// </summary>
    public PartFailedException? TakeFor(PartHealth health, int failedSpells)
    {
        var reason = health.Reason;
        if (_standing != Standing.SeenOk)
        {
            if (reason is null && _standing == Standing.NeverOk) SeeOk(failedSpells);
            return null;
        }

        if (reason is null && failedSpells > _failedSpellsKnown) reason = PartReason.NoResponse;
        if (reason is not { } why) return null;

        _standing = Standing.Thrown;
        return new PartFailedException(health.Part, why);
    }

    /// <summary>
    /// Takes what a health check showed. A part it shows ok is trusted from then on, so its next fault is thrown; one
    /// it shows faulty stays as it was.
    /// </summary>
    public void TakeCheck(PartHealth health, int failedSpells)
    {
        // A failed read not thrown yet isn't forgotten for a check that saw the line read well again.
        if (health.Reason is null && _standing != Standing.SeenOk) SeeOk(failedSpells);
    }

    /// <summary>The part was seen ok, and the failed reads up to now are behind it.</summary>
    private void SeeOk(int failedSpells)
    {
        _standing = Standing.SeenOk;
        _failedSpellsKnown = failedSpells;
    }
}
