namespace Nagwag.Devices.Drivers.InfraredLights.Commissioning;

/// <summary>
/// A person's reset of the lights' protection, after they have looked at the hardware: it clears every lockout and
/// never lights the LEDs. From no history at all, it is installation, the one way a history is made, after the same
/// check of the hardware.
/// </summary>
public interface IRecommissions
{
    /// <summary>
    /// Recommissions the lights, and answers whether it was done, failed, or is uncertain until the next start reads
    /// the disk.
    /// </summary>
    Task<RecommissioningAnswer> RecommissionAsync(CancellationToken cancellationToken);
}
