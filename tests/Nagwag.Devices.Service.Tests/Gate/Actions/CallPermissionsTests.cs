using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Service.Gate.Actions;
using static Nagwag.Devices.Contract.State.OperatingState;
using static Nagwag.Devices.Service.Gate.Actions.DeviceAction;

namespace Nagwag.Devices.Service.Tests.Gate.Actions;

/// <summary>
/// What each state allows a caller, cell by cell, for every action: every cell the table marks allowed is let in, and
/// every other one, those Rev L forbids and those it is silent on, is refused. The lights' off is let in in every
/// state, and their on only in Verification.
/// </summary>
public class CallPermissionsTests
{
    /// <summary>The cells the table allows, written out here as the plan lists them, not read from the code.</summary>
    private static readonly HashSet<(DeviceAction, OperatingState)> Allowed =
    [
        (CameraCaptureFrame, Detection), (CameraCaptureFrame, Verification), (CameraCaptureFrame, Tracking),
        (CameraCaptureFrame, Interaction), (CameraCaptureFrame, Alert), (CameraCaptureFrame, Recovery),
        (CameraCaptureFrame, Fault),
        (CameraCaptureAdjusted, Detection), (CameraCaptureAdjusted, Verification), (CameraCaptureAdjusted, Tracking),
        (CameraCaptureAdjusted, Interaction), (CameraCaptureAdjusted, Alert), (CameraCaptureAdjusted, Recovery),
        (CameraCaptureAdjusted, Fault),
        (CameraWatch, Detection), (CameraWatch, Verification), (CameraWatch, Tracking), (CameraWatch, Interaction),
        (CameraWatch, Alert), (CameraWatch, Recovery), (CameraWatch, Fault),
        (CameraSetPan, Detection), (CameraSetPan, Tracking), (CameraSetPan, Alert),
        (CameraSetTilt, Detection), (CameraSetTilt, Tracking), (CameraSetTilt, Alert),
        (MotionGetPresence, Watching), (MotionGetPresence, Detection), (MotionGetPresence, Verification),
        (MotionGetPresence, Interaction), (MotionGetPresence, Alert), (MotionGetPresence, Recovery),
        (MotionGetPresence, Fault),
        (ThermalGetHotspots, Watching), (ThermalGetHotspots, Verification), (ThermalGetHotspots, Tracking),
        (ThermalGetHotspots, Interaction), (ThermalGetHotspots, Alert), (ThermalGetHotspots, Fault),
        (AudioSpeak, Interaction), (AudioSpeak, Alert),
        (InfraredLightsOn, Verification),
        (InfraredLightsOff, Boot), (InfraredLightsOff, Watching), (InfraredLightsOff, Detection),
        (InfraredLightsOff, Verification), (InfraredLightsOff, Tracking), (InfraredLightsOff, Interaction),
        (InfraredLightsOff, Alert), (InfraredLightsOff, Recovery), (InfraredLightsOff, Fault)
    ];

    /// <summary>Every action in every state: each cell is allowed exactly when the table says so.</summary>
    [Test]
    public void EachCell_IsAllowed_ExactlyWhenTheTableSaysSo()
    {
        var permissions = CallPermissions.Camera;

        var wrong = Cells()
            .Where(cell => permissions.Allows(cell.State, cell.Action) != Allowed.Contains((cell.Action, cell.State)))
            .Select(cell => $"{cell.Action} in {cell.State}")
            .ToList();

        Assert.That(wrong, Is.Empty);
    }

    /// <summary>
    /// With pictures let in in Watching, exactly three of the ninety cells differ, the two kinds of picture and a watch
    /// in Watching, and the permissions it was asked of still refuse them.
    /// </summary>
    [Test]
    public void WithPicturesInWatching_ExactlyThePicturesCellsDiffer()
    {
        var camera = CallPermissions.Camera;
        var opened = camera.WithPicturesInWatching();

        var differing = Cells()
            .Where(cell => opened.Allows(cell.State, cell.Action) != camera.Allows(cell.State, cell.Action));

        Assert.Multiple(() =>
        {
            Assert.That(Cells().Count(), Is.EqualTo(90));
            Assert.That(differing, Is.EquivalentTo(new[]
            {
                (CameraCaptureFrame, Watching), (CameraCaptureAdjusted, Watching), (CameraWatch, Watching)
            }));
            Assert.That(opened.Allows(Watching, CameraCaptureFrame), Is.True);
            Assert.That(camera.Allows(Watching, CameraCaptureFrame), Is.False);
        });
    }

    /// <summary>
    /// Opening Watching leaves the two lists as they were, so a picture let in there is still cut off when the state
    /// ends, and still needs its parts.
    /// </summary>
    [Test]
    public void WithPicturesInWatching_KeepsBothLists()
    {
        var opened = CallPermissions.Camera.WithPicturesInWatching();

        Assert.Multiple(() =>
        {
            Assert.That(opened.AlwaysAllowed, Is.EquivalentTo(CallPermissions.Camera.AlwaysAllowed));
            Assert.That(opened.LeaseBound, Is.EquivalentTo(CallPermissions.Camera.LeaseBound));
        });
    }

    /// <summary>
    /// Nobody can add an action to the ones that take a picture, which the switch would then let in in Watching too.
    /// </summary>
    [Test]
    public void ThePictures_CantBeAddedTo()
    {
        var pictures = CallPermissions.Pictures as ICollection<DeviceAction>;

        Assert.That(pictures?.IsReadOnly, Is.True);
    }

    /// <summary>The lights' off is let in in all nine states, as one action always allowed.</summary>
    [Test]
    public void TheLightsOff_IsLetIn_InAllNineStates()
    {
        var refused = Enum.GetValues<OperatingState>()
            .Where(state => !CallPermissions.Camera.Allows(state, InfraredLightsOff));

        Assert.Multiple(() =>
        {
            Assert.That(Enum.GetValues<OperatingState>(), Has.Length.EqualTo(9));
            Assert.That(refused, Is.Empty);
        });
    }

    /// <summary>The lights' on is let in only in Verification, and refused in the eight other states.</summary>
    [Test]
    public void TheLightsOn_IsLetIn_OnlyInVerification()
    {
        var allowed = Enum.GetValues<OperatingState>()
            .Where(state => CallPermissions.Camera.Allows(state, InfraredLightsOn));

        Assert.That(allowed, Is.EqualTo(new[] { Verification }));
    }

    /// <summary>The camera's own list of actions always allowed holds the lights' off, and nothing else.</summary>
    [Test]
    public void TheCamerasAlwaysAllowedList_HoldsOnlyTheLightsOff()
    {
        Assert.That(CallPermissions.Camera.AlwaysAllowed, Is.EquivalentTo(new[] { InfraredLightsOff }));
    }

    /// <summary>
    /// Names the actions bound to their state's lease: every one but the lights' off, which is never stale.
    /// This list is the policy's half only. Each tool's own state-change tests hold that it really joins its
    /// state's lease, and the lights' are held by their tool's tests.
    /// </summary>
    [Test]
    public void TheCamerasLeaseBoundActions_AreEveryActionButTheLightsOff()
    {
        DeviceAction[] leaseBound =
        [
            CameraSetPan, CameraSetTilt, CameraCaptureFrame, CameraCaptureAdjusted, CameraWatch, MotionGetPresence,
            ThermalGetHotspots, AudioSpeak, InfraredLightsOn
        ];

        Assert.Multiple(() =>
        {
            Assert.That(CallPermissions.Camera.LeaseBound, Is.EquivalentTo(leaseBound));
            Assert.That(CallPermissions.Camera.LeaseBound, Does.Not.Contain(InfraredLightsOff));
        });
    }

    /// <summary>
    /// An action always allowed is let in in every state, even where the table refuses it, and the others keep their
    /// rows.
    /// </summary>
    [Test]
    public void AnActionAlwaysAllowed_IsLetIn_InEveryState()
    {
        var leaseBound = Enum.GetValues<DeviceAction>().ToHashSet();
        var permissions = new CallPermissions(new HashSet<DeviceAction> { AudioSpeak }, leaseBound);

        var refusedSpeech = Enum.GetValues<OperatingState>().Where(state => !permissions.Allows(state, AudioSpeak));

        Assert.Multiple(() =>
        {
            Assert.That(refusedSpeech, Is.Empty);
            Assert.That(permissions.Allows(Watching, CameraSetPan), Is.False);
        });
    }

    /// <summary>Every state with every action, the ninety cells of the table.</summary>
    private static IEnumerable<(DeviceAction Action, OperatingState State)> Cells() =>
        from action in Enum.GetValues<DeviceAction>()
        from state in Enum.GetValues<OperatingState>()
        select (action, state);
}
