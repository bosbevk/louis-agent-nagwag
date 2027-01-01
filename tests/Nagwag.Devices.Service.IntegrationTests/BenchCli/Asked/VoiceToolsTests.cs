using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Asked;

/// <summary>
/// The bench's voice tells the model which tool to call by its name, and so may the guide after it on an Eye without
/// motors. A name that is no tool of the chat's would have the model call something that isn't there, and nothing else
/// would say so.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class VoiceToolsTests
{
    /// <summary>
    /// Every name written as a tool's is one the model is really offered, on either kind of Eye: the one that shows a
    /// photo, the one that has a picture read, the two that look up earlier events and photos, and the one that says
    /// how warm the Eye is. The raw picture tool is offered only to a camera that turns, so the voice says when to
    /// use it without naming it.
    /// </summary>
    [Test]
    public async Task EveryToolTheVoiceNames_IsOneTheModelIsOffered([Values] bool hasNoMotors)
    {
        await using var eye = await PretendEye.StartAsync(hasNoMotors: hasNoMotors);
        var model = new ScriptedModel();

        await BenchChat.TypeOnAsync(model, hasNoMotors, "Go on.");

        // The framework's own principles come before the voice, and name no tool.
        var prompt = model.Requests.All.Single().Parts["system prompt"]
            .Split("# The night watchman of the louis-agent Eye");
        Assert.That(prompt, Has.Length.EqualTo(2), "the voice's own heading");
        var named = FindNames(prompt[1]);
        var expected = new[] { "ShowPhoto", "DescribeView", "FindEvents", "ShowKeptPhotos", "ReadEyeHealth" };
        Assert.Multiple(() =>
        {
            Assert.That(named, Is.EquivalentTo(expected));
            Assert.That(named, Is.SubsetOf(model.Offered));
            Assert.That(model.Offered.Contains("eye_camera_capture_frame"), Is.EqualTo(!hasNoMotors));
            Assert.That(prompt[1], Does.Contain("To find out where the camera faces")
                .And.Contain("the Eye's own picture tool"));
        });
    }

    /// <summary>
    /// Each name that stands between backticks, once: every second piece of a text that is split at them.
    /// </summary>
    private static List<string> FindNames(string prompt) =>
        [.. prompt.Split('`').Where((_, at) => at % 2 == 1).Distinct()];
}
