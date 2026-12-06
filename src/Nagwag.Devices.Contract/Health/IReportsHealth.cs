namespace Nagwag.Devices.Contract.Health;

/// <summary>
/// A driver that can say how its parts are doing. Only the driver can tell, so every part's interface takes this on,
/// and a check only asks: it never takes a picture or moves the head to find out.
/// </summary>
public interface IReportsHealth
{
    /// <summary>The health of each part this driver holds, one each, as it is now.</summary>
    Task<IReadOnlyList<PartHealth>> CheckHealthAsync(CancellationToken cancellationToken);
}
