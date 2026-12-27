using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Asked;

/// <summary>
/// The bench's voice tells the model which tool to call by its name. A name that is no tool of the chat's would have
/// the model call something that isn't there, and nothing else would say so.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class VoiceToolsTests
{
    /// <summary>
    /// Every name the voice writes as a tool's is one the model is really offered. The two ways to a picture are both
    /// named, beside the one that has a picture read and the one that says how warm the Eye is.
    /// </summary>
    [Test]
    public async Task EveryToolTheVoiceNames_IsOneTheModelIsOffered()
    {
        await using var eye = await PretendEye.StartAsync();
        var model = new ScriptedModel();

        await BenchChat.TypeAsync(model, "Go on.");

        // The framework's own principles come before the voice, and name no tool.
        var prompt = model.Requests.All.Single().Parts["system prompt"].Split("# Nagwag's bench agent");
        Assert.That(prompt, Has.Length.EqualTo(2), "the voice's own heading");
        var named = FindNames(prompt[1]);
        var expected = new[] { "ShowPhoto", "DescribeView", "ReadEyeTemperatures", "eye_camera_capture_frame" };
        Assert.Multiple(() =>
        {
            Assert.That(named, Is.EquivalentTo(expected));
            Assert.That(named, Is.SubsetOf(model.Offered));
        });
    }

    /// <summary>
    /// Each name that stands between backticks, once: every second piece of a text that is split at them.
    /// </summary>
    private static List<string> FindNames(string prompt) =>
        [.. prompt.Split('`').Where((_, at) => at % 2 == 1).Distinct()];
}
