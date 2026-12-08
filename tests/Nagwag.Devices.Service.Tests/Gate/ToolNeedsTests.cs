using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Gate;
using Nagwag.Devices.Service.Health;

namespace Nagwag.Devices.Service.Tests.Gate;

/// <summary>
/// Every tool says which parts it needs, each need met by any one of its parts, and never names a part no driver
/// answers for.
/// </summary>
public class ToolNeedsTests
{
    /// <summary>Each tool's needs, written out here rather than read from the code: one list per need.</summary>
    private static readonly Dictionary<DeviceTool, DevicePart[][]> Expected = new()
    {
        [DeviceTool.CameraCaptureFrame] = [[DevicePart.CameraModule], [DevicePart.FrameStore]],
        [DeviceTool.CameraSetPan] = [[DevicePart.HeadPosition]],
        [DeviceTool.CameraSetTilt] = [[DevicePart.HeadPosition]],
        [DeviceTool.MotionGetPresence] = [[DevicePart.Radar, DevicePart.HeatSensor]],
        [DeviceTool.ThermalGetHotspots] = [[DevicePart.ThermalSensor]],
        [DeviceTool.AudioSpeak] = [[DevicePart.Speaker]]
    };

    /// <summary>Every tool of the device has its needs, so none reaches the gate with nothing to check.</summary>
    [Test]
    public void EveryTool_HasItsNeeds()
    {
        foreach (var tool in Enum.GetValues<DeviceTool>())
            Assert.That(ToolNeeds.For(tool), Is.Not.Empty, tool.ToString());
    }

    /// <summary>
    /// Each tool needs exactly its own parts: a picture its module and the store, presence the radar or the heat
    /// sensor in one need, the others one part each.
    /// </summary>
    [Test]
    public void EachTool_NeedsExactlyItsOwnParts()
    {
        foreach (var (tool, needs) in Expected)
        {
            var found = ToolNeeds.For(tool).Select(rule => rule.AnyOf.ToArray()).ToArray();
            Assert.That(found, Is.EqualTo(needs), tool.ToString());
        }
    }

    /// <summary>
    /// No need names a part the camera's profile doesn't monitor, since such a part never reads ok and its tool
    /// would never run.
    /// </summary>
    [Test]
    public void NoNeed_NamesAPartNoDriverAnswersFor()
    {
        var named = Enum.GetValues<DeviceTool>().SelectMany(ToolNeeds.For).SelectMany(rule => rule.AnyOf);

        foreach (var part in named)
            Assert.That(DeviceProfile.Camera.PolicyOf(part), Is.Not.EqualTo(PartPolicy.NotMonitored), part.ToString());
    }
}
