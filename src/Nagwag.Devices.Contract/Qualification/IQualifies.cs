namespace Nagwag.Devices.Contract.Qualification;

/// <summary>
/// A driver that must prove itself once at the start before its part can be used, apart from its health check,
/// which only asks.
/// </summary>
public interface IQualifies
{
    /// <summary>
    /// Proves the driver's hardware and saved state fit to use. A driver whose token is cancelled before its proof has
    /// come stays unqualified, so a late success counts for nothing.
    /// </summary>
    Task QualifyAsync(CancellationToken cancellationToken);
}
