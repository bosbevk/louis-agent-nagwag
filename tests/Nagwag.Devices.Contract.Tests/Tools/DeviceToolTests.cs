using System.Reflection;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Devices.Contract.Tests.Tools;

/// <summary>
/// Every device tool travels by a name that an MCP client and every model provider take, so a tool added later is
/// checked the moment it is named.
/// </summary>
public class DeviceToolTests
{
    // The framework's rule for a tool's name, the strictest of MCP's and the providers'. \z, not $, so a name with a
    // line break at its end is refused too.
    private const string NameRule = @"^[A-Za-z0-9_-]{1,64}\z";

    /// <summary>Each tool has a wire name of its own, and every one keeps the rule.</summary>
    [Test]
    public void EveryTool_HasAWireName_ThatKeepsTheNameRule()
    {
        foreach (var tool in Enum.GetValues<DeviceTool>())
        {
            var name = WireNameOf(tool);

            Assert.That(name, Is.Not.Null, $"{tool} has no [WireName]");
            Assert.That(name, Does.Match(NameRule), $"{tool}'s wire name");
        }
    }

    /// <summary>Tilting the camera travels as camera_set_tilt.</summary>
    [Test]
    public void CameraSetTilt_TravelsAsCameraSetTilt() =>
        Assert.That(WireNameOf(DeviceTool.CameraSetTilt), Is.EqualTo("camera_set_tilt"));

    /// <summary>Turning the camera travels as camera_set_pan.</summary>
    [Test]
    public void CameraSetPan_TravelsAsCameraSetPan() =>
        Assert.That(WireNameOf(DeviceTool.CameraSetPan), Is.EqualTo("camera_set_pan"));

    /// <summary>Taking a picture travels as camera_capture_frame.</summary>
    [Test]
    public void CameraCaptureFrame_TravelsAsCameraCaptureFrame() =>
        Assert.That(WireNameOf(DeviceTool.CameraCaptureFrame), Is.EqualTo("camera_capture_frame"));

    /// <summary>Taking a picture with settings of its own travels as camera_capture_adjusted.</summary>
    [Test]
    public void CameraCaptureAdjusted_TravelsAsCameraCaptureAdjusted() =>
        Assert.That(WireNameOf(DeviceTool.CameraCaptureAdjusted), Is.EqualTo("camera_capture_adjusted"));

    /// <summary>Asking for a watch travels as camera_watch.</summary>
    [Test]
    public void CameraWatch_TravelsAsCameraWatch() =>
        Assert.That(WireNameOf(DeviceTool.CameraWatch), Is.EqualTo("camera_watch"));

    /// <summary>Reading the radar and the heat sensor travels as motion_get_presence.</summary>
    [Test]
    public void MotionGetPresence_TravelsAsMotionGetPresence() =>
        Assert.That(WireNameOf(DeviceTool.MotionGetPresence), Is.EqualTo("motion_get_presence"));

    /// <summary>Finding the warm places travels as thermal_get_hotspots.</summary>
    [Test]
    public void ThermalGetHotspots_TravelsAsThermalGetHotspots() =>
        Assert.That(WireNameOf(DeviceTool.ThermalGetHotspots), Is.EqualTo("thermal_get_hotspots"));

    /// <summary>Speaking an utterance travels as audio_speak.</summary>
    [Test]
    public void AudioSpeak_TravelsAsAudioSpeak() =>
        Assert.That(WireNameOf(DeviceTool.AudioSpeak), Is.EqualTo("audio_speak"));

    /// <summary>Switching the infrared lights travels as infrared_set_illumination.</summary>
    [Test]
    public void InfraredSetIllumination_TravelsAsInfraredSetIllumination() =>
        Assert.That(WireNameOf(DeviceTool.InfraredSetIllumination), Is.EqualTo("infrared_set_illumination"));

    /// <summary>Reads the name a tool is marked with, or nothing when it isn't marked.</summary>
    private static string? WireNameOf(DeviceTool tool) =>
        typeof(DeviceTool).GetField(tool.ToString())!.GetCustomAttribute<WireNameAttribute>()?.Name;
}
