namespace Nagwag.Devices.Contract.Qualification;

/// <summary>
/// A driver that must prove itself once at the start before its part can be used, apart from its health check,
/// which only asks.
/// </summary>
public interface IQualifies
{
    /// <summary>
    /// Proves the driver's hardware and saved state fit to use; one whose token is cancelled before its proof has come
    /// stays unqualified, so a late success counts for nothing. A driver that proves nothing and only begins to watch
    /// its parts begins even then, since its health says only what it has really read.
    /// </summary>
    Task QualifyAsync(CancellationToken cancellationToken);
}
