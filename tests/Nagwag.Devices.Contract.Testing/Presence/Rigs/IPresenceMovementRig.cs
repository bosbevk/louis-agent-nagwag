namespace Nagwag.Devices.Contract.Testing.Presence.Rigs;

/// <summary>
/// A presence rig with nobody in front of it, whose heat sensor a test can make feel somebody and rest again. The real
/// sensors on the bench can't be told to, so theirs is only an <see cref="IPresenceRig"/>.
/// </summary>
public interface IPresenceMovementRig : IPresenceRig
{
    /// <summary>The heat sensor feels somebody from now on. It ends once the sensor has taken that in.</summary>
    Task MoveAsync();

    /// <summary>
    /// The heat sensor feels nobody from now on. It ends once that lasted long enough for the next one to be new.
    /// </summary>
    Task RestAsync();
}
