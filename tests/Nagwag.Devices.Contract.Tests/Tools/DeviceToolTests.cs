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

    /// <summary>Turning the camera travels as camera_set_pan.</summary>
    [Test]
    public void CameraSetPan_TravelsAsCameraSetPan() =>
        Assert.That(WireNameOf(DeviceTool.CameraSetPan), Is.EqualTo("camera_set_pan"));

    /// <summary>Reads the name a tool is marked with, or nothing when it isn't marked.</summary>
    private static string? WireNameOf(DeviceTool tool) =>
        typeof(DeviceTool).GetField(tool.ToString())!.GetCustomAttribute<WireNameAttribute>()?.Name;
}
