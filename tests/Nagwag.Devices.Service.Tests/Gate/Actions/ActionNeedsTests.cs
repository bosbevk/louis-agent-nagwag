using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Service.Gate.Actions;
using Nagwag.Devices.Service.Health;

namespace Nagwag.Devices.Service.Tests.Gate.Actions;

/// <summary>
/// Every action says which parts it needs, each need met by any one of its parts, and never names a part no driver
/// answers for; the lights' off needs none, so their health never holds it back.
/// </summary>
public class ActionNeedsTests
{
    /// <summary>Each action's needs, written out here rather than read from the code: one list per need.</summary>
    private static readonly Dictionary<DeviceAction, DevicePart[][]> Expected = new()
    {
        [DeviceAction.CameraCaptureFrame] = [[DevicePart.CameraModule], [DevicePart.FrameStore]],
        [DeviceAction.CameraCaptureAdjusted] = [[DevicePart.CameraModule], [DevicePart.FrameStore]],
        [DeviceAction.CameraSetPan] = [[DevicePart.HeadPosition]],
        [DeviceAction.CameraSetTilt] = [[DevicePart.HeadPosition]],
        [DeviceAction.MotionGetPresence] = [[DevicePart.Radar, DevicePart.HeatSensor]],
        [DeviceAction.ThermalGetHotspots] = [[DevicePart.ThermalSensor]],
        [DeviceAction.AudioSpeak] = [[DevicePart.Speaker]],
        [DeviceAction.InfraredLightsOn] = [[DevicePart.InfraredLights]],
        [DeviceAction.InfraredLightsOff] = [],
        [DeviceAction.CameraWatch] = []
    };

    /// <summary>
    /// Every action has its needs but two, the lights' off, which can only darken, and asking for a watch, which asks
    /// no part and says itself what stands in the way.
    /// </summary>
    [Test]
    public void EveryActionButTwo_HasItsNeeds()
    {
        var without = Enum.GetValues<DeviceAction>().Where(action => ActionNeeds.For(action).Count == 0);

        Assert.That(without, Is.EquivalentTo(new[] { DeviceAction.InfraredLightsOff, DeviceAction.CameraWatch }));
    }

    /// <summary>
    /// Each action needs exactly its own parts: a picture its module and the store, presence the radar or the heat
    /// sensor in one need, the lights' on the lights, their off nothing, the others one part each.
    /// </summary>
    [Test]
    public void EachAction_NeedsExactlyItsOwnParts()
    {
        foreach (var (action, needs) in Expected)
        {
            var found = ActionNeeds.For(action).Select(rule => rule.AnyOf.ToArray()).ToArray();
            Assert.That(found, Is.EqualTo(needs), action.ToString());
        }
    }

    /// <summary>
    /// No need names a part the camera's profile doesn't monitor, since such a part never reads ok and its action
    /// would never run.
    /// </summary>
    [Test]
    public void NoNeed_NamesAPartNoDriverAnswersFor()
    {
        var named = Enum.GetValues<DeviceAction>().SelectMany(ActionNeeds.For).SelectMany(rule => rule.AnyOf);

        foreach (var part in named)
            Assert.That(DeviceProfile.Camera.PolicyOf(part), Is.Not.EqualTo(PartPolicy.NotMonitored), part.ToString());
    }
}
