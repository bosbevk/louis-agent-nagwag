using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Tests.Camera;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting;

/// <summary>
/// A camera whose head can't turn starts on the settings the program ships, though they ask for more than it can do,
/// and holds a caller to home, the one angle its head has.
/// </summary>
public sealed class FixedHeadTests
{
    /// <summary>The shipped ranges, -35 to 35 on each axis, don't stop a camera that only faces home.</summary>
    [Test]
    public void AHeadThatCantTurn_StartsOnTheShippedSettings() =>
        Assert.DoesNotThrowAsync(async () =>
        {
            await using var scenario = new CameraScenario(new CameraWithReach(CameraWithReach.HomeAlone));
            await scenario.StartWatchingAsync();
        });

    /// <summary>
    /// In Detection, where a caller may pan, a pan to 20 is refused with the range in force, 0 to 0, and the head is
    /// never asked.
    /// </summary>
    [Test]
    public async Task AHeadThatCantTurn_TellsACallerItsRangeIsHomeAlone()
    {
        var camera = new CameraWithReach(CameraWithReach.HomeAlone);
        await using var scenario = new CameraScenario(camera);
        await scenario.StartInDetectionAsync();
        var pastLimit = new AimPastLimitHoles("pan", 20, 0, 0);
        var arguments = new Dictionary<string, object?> { ["degrees"] = 20 };

        var result = await scenario.Client.CallToolAsync(DeviceTool.CameraSetPan.Wire(), arguments).AsTask()
            .WaitAsync(CameraScenario.Patience);

        var words = string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
        Assert.Multiple(() =>
        {
            Assert.That(result.IsError, Is.True);
            Assert.That(words, Is.EqualTo(MessageText.Format(CameraToolMessage.AimPastLimit, pastLimit)));
            Assert.That(camera.AimsAsked, Is.Empty);
        });
    }
}
