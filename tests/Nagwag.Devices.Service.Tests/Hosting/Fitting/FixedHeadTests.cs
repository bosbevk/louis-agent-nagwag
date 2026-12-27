using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Aim;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Messages.Camera;
using Nagwag.Devices.Service.Messages.Camera.Holes;
using Nagwag.Devices.Service.Tests.Camera;
using Nagwag.Devices.Service.Tests.State;

namespace Nagwag.Devices.Service.Tests.Hosting.Fitting;

/// <summary>
/// A camera whose head can tilt but not pan is still one that turns: it starts on the settings the program ships,
/// though they ask for more than it can do, holds a caller's pan to home, the one angle it has there, and tilts.
/// </summary>
public sealed class FixedHeadTests
{
    /// <summary>A head that pans nowhere and tilts from -35 to 35.</summary>
    private static readonly AimReach TiltAlone = new(new AngleRange(0, 0), new AngleRange(-35, 35));

    /// <summary>The shipped ranges, -35 to 35 on each axis, don't stop a camera that can't pan.</summary>
    [Test]
    public void AHeadThatCantPan_StartsOnTheShippedSettings() =>
        Assert.DoesNotThrowAsync(async () =>
        {
            await using var scenario = new CameraScenario(new CameraWithReach(TiltAlone));
            await scenario.StartWatchingAsync();
        });

    /// <summary>
    /// In Detection, where a caller may turn, a pan to 20 is refused with the range in force, 0 to 0, and the head is
    /// never asked. A tilt to 20 turns it.
    /// </summary>
    [Test]
    public async Task AHeadThatCantPan_TellsACallerItsRangeIsHomeAlone_AndStillTilts()
    {
        var camera = new CameraWithReach(TiltAlone);
        await using var scenario = new CameraScenario(camera);
        await scenario.StartInDetectionAsync();
        var pastLimit = new AimPastLimitHoles("pan", 20, 0, 0);

        var pan = await TurnAsync(scenario, DeviceTool.CameraSetPan);
        var askedByThePan = camera.AimsAsked;
        var tilt = await TurnAsync(scenario, DeviceTool.CameraSetTilt);

        Assert.Multiple(() =>
        {
            Assert.That(pan.IsError, Is.True);
            Assert.That(TextOf(pan), Is.EqualTo(MessageText.Format(CameraToolMessage.AimPastLimit, pastLimit)));
            Assert.That(askedByThePan, Is.Empty);
            Assert.That(tilt.IsError, Is.Not.True, TextOf(tilt));
            Assert.That(camera.Aim, Is.EqualTo(new AimAngles(0, 20)));
        });
    }

    /// <summary>Asks this turn to 20 degrees over MCP; a call that never answers fails the test.</summary>
    private static async Task<CallToolResult> TurnAsync(CameraScenario scenario, DeviceTool turn)
    {
        var arguments = new Dictionary<string, object?> { ["degrees"] = 20 };
        return await scenario.Client.CallToolAsync(turn.Wire(), arguments).AsTask().WaitAsync(CameraScenario.Patience);
    }

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult result) =>
        string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
