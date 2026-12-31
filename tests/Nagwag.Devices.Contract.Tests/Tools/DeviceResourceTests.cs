using System.Reflection;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Devices.Contract.Tests.Tools;

/// <summary>
/// Every resource a device serves travels by a name a client takes, the same rule a tool's name keeps, so a resource
/// added later is checked the moment it is named.
/// </summary>
public class DeviceResourceTests
{
    // The framework's rule for a name, as a tool's keeps it. \z, not $, so a name with a line break at its end is
    // refused too.
    private const string NameRule = @"^[A-Za-z0-9_-]{1,64}\z";

    /// <summary>Each resource has a wire name of its own, and every one keeps the rule.</summary>
    [Test]
    public void EveryResource_HasAWireName_ThatKeepsTheNameRule()
    {
        foreach (var resource in Enum.GetValues<DeviceResource>())
        {
            var name = WireNameOf(resource);

            Assert.That(name, Is.Not.Null, $"{resource} has no [WireName]");
            Assert.That(name, Does.Match(NameRule), $"{resource}'s wire name");
        }
    }

    /// <summary>A camera's picture travels as camera_frame.</summary>
    [Test]
    public void CameraFrame_TravelsAsCameraFrame() =>
        Assert.That(WireNameOf(DeviceResource.CameraFrame), Is.EqualTo("camera_frame"));

    /// <summary>A device's health travels as health.</summary>
    [Test]
    public void Health_TravelsAsHealth() =>
        Assert.That(WireNameOf(DeviceResource.Health), Is.EqualTo("health"));

    /// <summary>The infrared lights' reading travels as infrared.</summary>
    [Test]
    public void Infrared_TravelsAsInfrared() =>
        Assert.That(WireNameOf(DeviceResource.Infrared), Is.EqualTo("infrared"));

    /// <summary>A group of a watch's photos travels as camera_watch_photos.</summary>
    [Test]
    public void CameraWatchPhotos_TravelsAsCameraWatchPhotos() =>
        Assert.That(WireNameOf(DeviceResource.CameraWatchPhotos), Is.EqualTo("camera_watch_photos"));

    /// <summary>Reads the name a resource is marked with, or nothing when it isn't marked.</summary>
    private static string? WireNameOf(DeviceResource resource) =>
        typeof(DeviceResource).GetField(resource.ToString())!.GetCustomAttribute<WireNameAttribute>()?.Name;
}
