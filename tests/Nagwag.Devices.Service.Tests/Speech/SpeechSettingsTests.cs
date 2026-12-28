using LouisAgent.Choices;
using Microsoft.Extensions.DependencyInjection;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Emulators.Camera;
using Nagwag.Devices.Service.Speech;
using Nagwag.Devices.Service.Tests.Hosting;

namespace Nagwag.Devices.Service.Tests.Speech;

/// <summary>What the speaker's settings give the tool and what the client reads of them.</summary>
public sealed class SpeechSettingsTests
{
    /// <summary>The tool and its text parameter both name the limit the device will enforce.</summary>
    [Test]
    public async Task SpeechTool_WithAtMostFiftyLetters_TellsTheAIFifty()
    {
        await using var service = await InMemoryDeviceHost.StartAsync(new PretendCamera(), "--Speech:MaxCharacters=50");
        var tools = await service.Client.ListToolsAsync();
        var speak = tools.Single(tool => tool.Name == DeviceTool.AudioSpeak.Wire());
        var text = speak.ProtocolTool.InputSchema.GetProperty("properties").GetProperty("text");

        Assert.That(speak.Description, Is.EqualTo(
            "Says one utterance aloud through the device's speaker, at the device's own volume. Plain words only, " +
            "at most\n50 characters, one utterance at a time with a short rest after each; the device checks it " +
            "and refuses\nanything else."));
        Assert.That(text.GetProperty("description").GetString(),
            Is.EqualTo("The plain words to say, at most 50 characters, on one line, with no markup."));
    }

    /// <summary>The service gives the speaker all four numbers from the command line.</summary>
    [Test]
    public async Task EachSettingChanged_ReachesTheSpeaker()
    {
        await using var service = await InMemoryDeviceHost.StartAsync(new PretendCamera(),
            "--Speech:MaxCharacters=50", "--Speech:Deadline=00:00:07.500", "--Speech:Cooldown=00:00:20",
            "--Speech:VolumePercent=40");

        var limits = service.Services.GetRequiredService<SpeechLimits>();

        Assert.That(limits, Is.EqualTo(new SpeechLimits(50, TimeSpan.FromSeconds(7.5), TimeSpan.FromSeconds(20), 40)));
    }

    /// <summary>Without settings the speaker keeps its original limits.</summary>
    [Test]
    public void TheDefaults_AreTheLimitsAsTheyWere() =>
        Assert.That(new SpeechOptions().ToLimits(),
            Is.EqualTo(new SpeechLimits(200, TimeSpan.FromSeconds(15), TimeSpan.FromSeconds(5), 70)));
}
