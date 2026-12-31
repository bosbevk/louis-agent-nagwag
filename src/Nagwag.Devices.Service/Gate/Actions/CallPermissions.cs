using System.Collections.Frozen;
using Nagwag.Devices.Contract.State;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Gate.Actions;

/// <summary>
/// What each of the camera's states lets a caller do, action by action, as Rev L's table says; a cell it is silent on
/// is refused. An action always allowed, such as the lights' off, is let in whatever the state, and an action bound to
/// its state's lease belongs to the state it was let in under, so a call of it cut off by a change is asked again.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0017-the-camera-keeps-its-own-operating-state.md">decision record 0017: the camera keeps its own operating state</seealso>
public sealed class CallPermissions(IReadOnlySet<DeviceAction> alwaysAllowed, IReadOnlySet<DeviceAction> leaseBound)
{
    /// <summary>
    /// The camera's own permissions, where the lights' off is always allowed and never stale, since it can only darken.
    /// </summary>
    public static CallPermissions Camera { get; } = new(
        new HashSet<DeviceAction> { DeviceAction.InfraredLightsOff },
        Enum.GetValues<DeviceAction>().Where(action => action != DeviceAction.InfraredLightsOff).ToHashSet());

    /// <summary>
    /// The actions that take a picture, a watch's many among them, which the table and the bench's picture switch both
    /// go by. Nobody can add to them.
    /// </summary>
    public static IReadOnlySet<DeviceAction> Pictures { get; } = FrozenSet.ToFrozenSet(
        [DeviceAction.CameraCaptureFrame, DeviceAction.CameraCaptureAdjusted, DeviceAction.CameraWatch]);

    /// <summary>The actions let in whatever the state.</summary>
    public IReadOnlySet<DeviceAction> AlwaysAllowed => alwaysAllowed;

    /// <summary>The actions bound to the lease of the state they were let in under.</summary>
    public IReadOnlySet<DeviceAction> LeaseBound => leaseBound;

    /// <summary>Whether a picture is let in in Watching too, which only the bench's picture switch asks for.</summary>
    private bool LetsPicturesInWatching { get; init; }

    /// <summary>
    /// These same permissions with a picture let in in Watching too, and nothing else. The ones it is asked of stay as
    /// they are.
    /// </summary>
    public CallPermissions WithPicturesInWatching() =>
        new(alwaysAllowed, leaseBound) { LetsPicturesInWatching = true };

    /// <summary>Whether a caller may ask for this action while the camera is in this state.</summary>
    public bool Allows(OperatingState state, DeviceAction action) =>
        alwaysAllowed.Contains(action) || TableAllows(state, action) || SwitchAllows(state, action);

    /// <summary>Whether the bench's picture switch lets this in: a picture in Watching, while it is on.</summary>
    private bool SwitchAllows(OperatingState state, DeviceAction action) =>
        LetsPicturesInWatching && state is Watching && Pictures.Contains(action);

    /// <summary>
    /// The table's row for the action, the states it is allowed in; every other state, forbidden or silent, refuses.
    /// </summary>
    private static bool TableAllows(OperatingState state, DeviceAction action) =>
        action switch
        {
            _ when Pictures.Contains(action) => state is Detection or Verification or Tracking or Interaction or Alert
                or Recovery or Fault,
            DeviceAction.CameraSetPan or DeviceAction.CameraSetTilt => state is Detection or Tracking or Alert,
            DeviceAction.MotionGetPresence => state is Watching or Detection or Verification or Interaction or Alert
                or Recovery or Fault,
            DeviceAction.ThermalGetHotspots => state is Watching or Verification or Tracking or Interaction or Alert
                or Fault,
            DeviceAction.AudioSpeak => state is Interaction or Alert,
            DeviceAction.InfraredLightsOn => state is Verification,
            _ => false
        };
}
