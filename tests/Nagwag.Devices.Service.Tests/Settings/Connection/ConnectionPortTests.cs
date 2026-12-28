using LouisAgent.Abstractions.Messages;
using Microsoft.AspNetCore.Http;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Messages.Start;
using Nagwag.Devices.Service.Messages.Start.Holes;
using Nagwag.Devices.Service.Messages.UnknownSettings;
using Nagwag.Devices.Service.Messages.UnknownSettings.Holes;
using Nagwag.Devices.Service.Tests.Guards;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Settings.Connection;

/// <summary>
/// A person may choose the port and nothing else of where the service listens. With a port of theirs, every setting
/// that would open an address is still refused, and only this machine, and only a page on that very port, gets in.
/// </summary>
public sealed class ConnectionPortTests
{
    /// <summary>The port these tests set, as the command line gives it.</summary>
    private const string OnAnotherPort = "--Connection:Port=5123";

    /// <summary>The angle each request asks for.</summary>
    private const int Asked = 20;

    /// <summary>An address beside a port is refused by its key, even the very address the service would take.</summary>
    [TestCase("urls", "http://0.0.0.0:5123")]
    [TestCase("urls", "http://127.0.0.1:5123")]
    [TestCase("http_ports", "5123")]
    [TestCase("https_ports", "5123")]
    [TestCase("Kestrel:Endpoints:Any:Url", "http://0.0.0.0:5123")]
    public void AnAddressBesideAPort_IsRefused_NamingItsKey(string key, string value) =>
        Assert.That(RefusalOfABuild(OnAnotherPort, $"--{key}={value}"), Is.EqualTo(OpensAnAddress(key)));

    /// <summary>The same from the environment, by each name .NET reads one under.</summary>
    [TestCase("ASPNETCORE_URLS", "http://0.0.0.0:5123", "urls")]
    [TestCase("DOTNET_URLS", "http://0.0.0.0:5123", "urls")]
    [TestCase("URLS", "http://0.0.0.0:5123", "urls")]
    [TestCase("ASPNETCORE_HTTP_PORTS", "5123", "http_ports")]
    [TestCase("HTTP_PORTS", "5123", "http_ports")]
    [TestCase("HTTPS_PORTS", "5123", "https_ports")]
    [TestCase("Kestrel__Endpoints__Any__Url", "http://0.0.0.0:5123", "Kestrel:Endpoints:Any:Url")]
    [NonParallelizable]
    public void AnAddressInTheEnvironmentBesideAPort_IsRefused(string variable, string value, string key)
    {
        var left = Environment.GetEnvironmentVariable(variable);
        Environment.SetEnvironmentVariable(variable, value);
        try
        {
            Assert.That(RefusalOfABuild(OnAnotherPort), Is.EqualTo(OpensAnAddress(key)));
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, left);
        }
    }

    /// <summary>The connection has a port and no more, so an address or a host under it stops the start.</summary>
    [TestCase("Connection:Address")]
    [TestCase("Connection:Host")]
    [TestCase("Connection:Port:Address")]
    public void AnythingButAPort_IsRefused_NamingIt(string key)
    {
        var holes = new UnknownSettingHoles(key);

        Assert.That(RefusalOfABuild($"--{key}=0.0.0.0"),
            Is.EqualTo(MessageText.Format(UnknownSettingsMessage.UnknownSetting, holes)));
    }

    /// <summary>
    /// The service's own origins are on the port it was given, so a page on that port is served and one on the usual
    /// port, another program's by then, is not.
    /// </summary>
    [Test]
    public async Task OnlyAPageOnTheSetPort_IsServed()
    {
        await using var device = await CameraScenario.InDetectionAsync(new PretendCamera(), OnAnotherPort);

        List<int> own = [];
        foreach (var host in new[] { "127.0.0.1:5123", "[::1]:5123", "localhost:5123" })
            own.Add(await PanRequest.SendAsync(device.Server, Asked, host, $"http://{host}"));
        var usual = await PanRequest.SendAsync(device.Server, Asked, "127.0.0.1:5123", "http://127.0.0.1:5100");

        Assert.Multiple(() =>
        {
            Assert.That(own, Is.All.EqualTo(StatusCodes.Status200OK));
            Assert.That(usual, Is.EqualTo(StatusCodes.Status403Forbidden));
        });
    }

    /// <summary>A request addressed to another machine is still turned away on the set port.</summary>
    [Test]
    public async Task AForeignHostOnTheSetPort_IsRefused()
    {
        await using var device = await CameraScenario.InDetectionAsync(new PretendCamera(), OnAnotherPort);

        var status = await PanRequest.SendAsync(device.Server, Asked, "evil.example:5123");

        Assert.That(status, Is.EqualTo(StatusCodes.Status400BadRequest));
    }

    /// <summary>What a service with these arguments was refused with as it was built, or nothing.</summary>
    private static string? RefusalOfABuild(params string[] args)
    {
        var builder = CompleteCamera.Create(new PretendCamera(), args);
        return Assert.Catch(() => builder.Build())?.Message;
    }

    /// <summary>The words that refuse this key for opening an address.</summary>
    private static string OpensAnAddress(string key)
    {
        var opening = new OpeningSettingHoles(key);
        return MessageText.Format(DeviceServiceStartMessage.OpeningSetting, opening);
    }
}
