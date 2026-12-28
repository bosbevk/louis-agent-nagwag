using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Drivers.Camera;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Emulators.Events;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Emulators.Speech;
using Nagwag.Devices.Emulators.Thermal;
using Nagwag.Devices.Service.Camera;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Hosting;
using Nagwag.Devices.Service.Settings.Retries;
using Nagwag.Devices.Service.Tests.Camera.Cooling;
using Nagwag.Devices.Service.Tests.Hosting;
using Nagwag.Devices.Service.Tests.Hosting.Fitting;
using Nagwag.Devices.Service.Tests.Hosting.Stopping;

namespace Nagwag.Devices.Service.Tests.Settings.Changed;

/// <summary>
/// The service reads its settings files as it starts and never again, whatever asks it to follow them, so a wrong value
/// saved while it runs can't fail its work or its stop.
/// </summary>
[NonParallelizable]
public sealed class SettingsReadOnceTests
{
    /// <summary>.NET's own switch for following a settings file.</summary>
    private const string Follow = "hostBuilder:reloadConfigOnChange";

    private const string MostPhotos = "Photos:MaxFrames";

    private string _folder = "";

    private string SettingsFile => Path.Combine(_folder, "appsettings.json");

    /// <summary>A folder of its own for the service's settings file.</summary>
    [SetUp]
    public void MakeFolder()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-read-once-").FullName;
        File.WriteAllText(SettingsFile, """{ "Photos": { "MaxFrames": 10 } }""");
    }

    /// <summary>The folder goes with its test.</summary>
    [TearDown]
    public void RemoveFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>
    /// A stop's deadline that would be refused is saved while the service runs. The stop still ends clean, on the one
    /// it started with, with the camera's driver and the sensor's both asked to stop.
    /// </summary>
    [Test]
    public async Task ARefusedStopDeadlineSavedWhileItRuns_LeavesTheStopClean()
    {
        var camera = new CameraDriver(new PretendCameraHardware(), QuietWatch.BuildBesideACoolPi(TimeProvider.System),
            new CameraLog(NullLogger<CameraLog>.Instance), TimeProvider.System);
        var sensor = new StoppingSensor();
        await using var service = Built(camera, sensor);

        var thrown = await RealPresenceTests.RunThenStopAsync(service,
            () => SaveAndWaitAsync("OrderlyStop", "Deadline", "00:00:00"));
        var health = await camera.CheckHealthAsync(CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(sensor.Stops, Is.EqualTo(1));
            Assert.That(health.Single(part => part.Part == DevicePart.CameraModule).Reason,
                Is.EqualTo(PartReason.ProtectionLockout), "the camera's driver was never asked to stop");
        });
    }

    /// <summary>
    /// A number of tries that would be refused is saved while an all-pretend service runs, which reads it only once
    /// work first fails. It is then still the one it started with.
    /// </summary>
    [Test]
    public async Task ARefusedNumberOfTriesSavedWhileItRuns_IsNeverRead()
    {
        await using var service = Built(new PretendCamera(), new PretendPresenceSensor());
        var retries = service.Services.GetRequiredService<IOptions<RetriesOptions>>();
        var triesAgain = 0;

        var thrown = await RealPresenceTests.RunThenStopAsync(service, async () =>
        {
            await SaveAndWaitAsync("Retries", "WorkTriesAgain", "99");
            triesAgain = retries.Value.WorkTriesAgain;
        });

        Assert.Multiple(() =>
        {
            Assert.That(thrown, Is.Null);
            Assert.That(triesAgain, Is.EqualTo(new RetriesOptions().WorkTriesAgain));
        });
    }

    /// <summary>
    /// No argument, in any form .NET takes one, has a file followed, and neither does a last argument that waits for
    /// its value.
    /// </summary>
    [Test]
    public void NoArgument_HasAFileFollowed([Values] Maker maker, [Values(
        "", $"--{Follow}=true", $"/{Follow}=true", $"{Follow}=true", $"--{Follow} true",
        "--HOSTBUILDER:reloadconfigonchange=true", $"--{MostPhotos}", $"/{MostPhotos}",
        $"--{Follow}=true --{MostPhotos}", $"--{Follow}=false --{MostPhotos}", $"--{Follow}")]
        string arguments) =>
        Assert.That(FollowedFiles(Make(maker, arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries))), Is.Empty);

    /// <summary>No variable of the computer has a file followed, by any name .NET reads one under.</summary>
    [Test]
    public void NoVariable_HasAFileFollowed(
        [Values] Maker maker, [Values("ASPNETCORE_", "DOTNET_", "")] string prefix) =>
        WithVariable($"{prefix}hostBuilder__reloadConfigOnChange", "true",
            () => Assert.That(FollowedFiles(Make(maker)), Is.Empty));

    /// <summary>The file can't ask to be followed itself.</summary>
    [Test]
    public void TheFileItself_CantAskToBeFollowed([Values] Maker maker)
    {
        File.WriteAllText(SettingsFile, """{ "hostBuilder": { "reloadConfigOnChange": true } }""");

        Assert.That(FollowedFiles(Make(maker)), Is.Empty);
    }

    /// <summary>
    /// Every source still stands where .NET puts it: a variable over the file, an argument over both, and the last of
    /// two arguments. A last argument with no value is still left out.
    /// </summary>
    [Test]
    public void EverySource_KeepsItsPlace([Values] Maker maker)
    {
        List<string?> read = [Make(maker)[MostPhotos], Make(maker, $"--{MostPhotos}")[MostPhotos]];
        WithVariable("Photos__MaxFrames", "11", () =>
        {
            read.Add(Make(maker)[MostPhotos]);
            read.Add(Make(maker, $"--{MostPhotos}=12")[MostPhotos]);
            read.Add(Make(maker, $"--{MostPhotos}=12", $"--{MostPhotos}", "13")[MostPhotos]);
        });

        Assert.That(read, Is.EqualTo(new[] { "10", "10", "11", "12", "13" }));
    }

    /// <summary>The two ways a service is put together: from a kind of device, and from its settings.</summary>
    public enum Maker
    {
        /// <summary>The kind of device is given.</summary>
        Profile,

        /// <summary>The settings choose it, as the program has them do.</summary>
        Settings
    }

    /// <summary>A complete service with this camera and sensor over this test's file, served in memory.</summary>
    private DeviceHost Built(ICamera camera, IPresenceSensor sensor)
    {
        var service = CompleteCamera.Create(camera, sensor, new PretendThermalSensor(), new PretendSpeaker(),
            new PretendEventFlow(), "--contentRoot", _folder).WithWebHost(web => web.UseTestServer()).Build();
        InMemoryDeviceHost.TellAddresses(service, InMemoryDeviceHost.LoopbackAddresses);
        return service;
    }

    /// <summary>The settings of a service made this way over this test's file, with these arguments last.</summary>
    private IConfiguration Make(Maker maker, params string[] args)
    {
        string[] given = [.. CompleteCamera.Arguments([]), "--contentRoot", _folder, .. args];
        return maker == Maker.Profile
            ? DeviceHostBuilder.Create(DeviceProfile.Camera, given).Configuration
            : CameraComposition.Compose(given, new PretendEventFlow()).Configuration;
    }

    /// <summary>The settings files a service follows, once it is seen to have read this test's.</summary>
    private static List<string?> FollowedFiles(IConfiguration settings)
    {
        var files = ((IConfigurationBuilder)settings).Sources.OfType<FileConfigurationSource>().ToList();
        Assert.That(files.Select(file => file.Path), Does.Contain("appsettings.json"));
        return [.. files.Where(file => file.ReloadOnChange).Select(file => file.Path)];
    }

    /// <summary>
    /// Saves one setting in the service's file, and waits until another reader that does follow it has seen it, and a
    /// moment more.
    /// </summary>
    private async Task SaveAndWaitAsync(string section, string setting, string value)
    {
        var key = $"{section}:{setting}";
        var follower = new ConfigurationBuilder()
            .AddJsonFile(SettingsFile, optional: false, reloadOnChange: true).Build();
        using var following = (IDisposable)follower;

        await File.WriteAllTextAsync(SettingsFile, $$"""{ "{{section}}": { "{{setting}}": "{{value}}" } }""");
        var patience = DateTime.UtcNow.AddSeconds(10);
        while (follower[key] != value && DateTime.UtcNow < patience)
            await Task.Delay(TimeSpan.FromMilliseconds(50));

        Assert.That(follower[key], Is.EqualTo(value), "the file's change was never seen");
        await Task.Delay(TimeSpan.FromSeconds(1));
    }

    /// <summary>Does this with one variable of the computer set, and puts it back as it was.</summary>
    private static void WithVariable(string name, string value, Action act)
    {
        var left = Environment.GetEnvironmentVariable(name);
        Environment.SetEnvironmentVariable(name, value);
        try
        {
            act();
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, left);
        }
    }
}
