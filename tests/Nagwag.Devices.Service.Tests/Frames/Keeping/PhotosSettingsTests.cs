using LouisAgent.Choices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Frames;
using Nagwag.Devices.Service.Frames.Keeping;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Frames.Keeping;

/// <summary>
/// How long, how many and how much the Eye keeps of its photos is a setting, checked as the service starts.
/// </summary>
public sealed class PhotosSettingsTests
{
    private static readonly TimeSpan TenMinutes = TimeSpan.FromMinutes(10);

    /// <summary>A start with photos kept for two hours is refused, saying which setting and what it may be.</summary>
    [Test]
    public async Task Start_WithPhotosKeptForTwoHours_IsRefusedNamingKeyAndRange()
    {
        var builder = CompleteCamera.Create(new PretendCamera(), "--Photos:MaxAge=02:00:00");

        var refusal = await InMemoryDeviceHost.RefusalOfAStartAsync(builder);

        Assert.That(refusal,
            Does.Contain("Photos:MaxAge is outside its range: it may be from 00:01:00 to 01:00:00."));
    }

    /// <summary>
    /// The picture tool promises no time, since a setting decides it and newer pictures push one out sooner.
    /// </summary>
    [Test]
    public async Task ThePictureToolsWords_NameNoTime()
    {
        await using var service = await InMemoryDeviceHost.StartAsync(new PretendCamera(), "--Photos:MaxAge=00:05:00");

        var tools = await service.Client.ListToolsAsync();
        var picture = tools.Single(tool => tool.Name == DeviceTool.CameraCaptureFrame.Wire());
        var words = string.Join(' ', picture.Description.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        Assert.Multiple(() =>
        {
            Assert.That(words, Does.Contain("while the device still keeps it"));
            Assert.That(words, Does.Not.Contain("minute"));
        });
    }

    /// <summary>With no setting at all, the Eye keeps its photos as it always has.</summary>
    [Test]
    public void TheDefaults_AreTheLimitsAsTheyWere() =>
        Assert.That(new PhotosOptions().ToLimits(), Is.EqualTo(new FrameLimits(20, 16 * 1024 * 1024, TenMinutes)));

    /// <summary>A setting left out keeps today's value beside one that is set.</summary>
    [Test]
    public void ASettingLeftOut_KeepsItsDefault()
    {
        var keys = new Dictionary<string, string?> { ["Photos:MaxFrames"] = "7" };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(keys).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        PhotosOptions.AddTo(services);

        var options = services.BuildServiceProvider().GetRequiredService<IOptions<PhotosOptions>>().Value;

        Assert.That(options.ToLimits(), Is.EqualTo(new FrameLimits(7, 16 * 1024 * 1024, TenMinutes)));
    }

    /// <summary>Each setting, changed, is what the store that keeps the photos holds to.</summary>
    [Test]
    public async Task EachSettingChanged_ReachesTheStore()
    {
        await using var service = await InMemoryDeviceHost.StartAsync(new PretendCamera(),
            "--Photos:MaxAge=00:05:00", "--Photos:MaxFrames=7", "--Photos:MaxBytes=33554432");

        var limits = service.Services.GetRequiredService<FrameStore>().Limits;

        Assert.That(limits, Is.EqualTo(new FrameLimits(7, 33554432, TimeSpan.FromMinutes(5))));
    }
}
