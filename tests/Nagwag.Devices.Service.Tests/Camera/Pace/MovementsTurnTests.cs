using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Presence;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Tests.Camera.Cooling.Rigs;
using Nagwag.Devices.Service.Tests.Camera.Trials;
using Nagwag.Devices.Service.Tests.Control;
using Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;

namespace Nagwag.Devices.Service.Tests.Camera.Pace;

/// <summary>
/// The Eye as the program puts it together, its camera slowed by a warm Pi, and an agent that asks for photos over MCP.
/// Whoever asked before a movement never keeps the agent waiting for more than the camera's own ten seconds.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
[NonParallelizable]
public sealed class MovementsTurnTests
{
    /// <summary>A Pi that is warm enough to slow the camera.</summary>
    private const double Warm = 72;

    /// <summary>One of the steps a test lets time pass in, which is one reading of the sensors.</summary>
    private static readonly TimeSpan Step = DeviceSteps.Length;

    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    /// <summary>
    /// The radar alone has seen something for twelve minutes, and a caller's photo ended five seconds ago. A caller who
    /// asks again hears of the minute. Then the motion sensor joins, and five seconds later the photo comes.
    /// </summary>
    [Test]
    public async Task TheMotionSensorJoinsTheRadar_ThePhotoIsSecondsAway_NotAMinute()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Warm);
        eye.Presence.Sense(ControllerRig.Radar(4));
        await eye.PassTimeAsync(TimeSpan.FromMinutes(12) - 5 * Second);
        AssertAPhoto(await eye.AskForAPhotoAsync());
        await eye.PassTimeAsync(5 * Second);
        var alone = await eye.AskForAPhotoAsync();

        eye.Presence.Sense(FixedEye.Somebody());
        await eye.PassTimeAsync(Step);
        var joined = await eye.AskForAPhotoAsync();
        await eye.PassTimeAsync(5 * Second);
        var after = await eye.AskForAPhotoAsync();

        AssertTooSoon(alone, pace: 60, secondsLeft: 55);
        AssertTooSoon(joined, pace: 10, secondsLeft: 5);
        AssertAPhoto(after);
    }

    /// <summary>
    /// Somebody comes and stands there, and an agent looks three times in one visit. Each look comes ten seconds after
    /// the one before.
    /// </summary>
    [Test]
    public async Task AnAgentsLaterLooksInOneVisit_ComeTenSecondsApart()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Warm);
        await eye.PassTimeAsync(10 * Second);
        eye.Presence.Sense(FixedEye.Somebody());
        await eye.PassTimeAsync(Step);

        // The Eye wakes a moment after its reading, and that change of state rightly cuts off a photo under way.
        await eye.ReachesAsync(OperatingState.Detection);
        AssertAPhoto(await eye.AskForAPhotoAsync());

        eye.Presence.Sense(ControllerRig.Radar(4));
        for (int look = 2; look <= 3; look++)
        {
            await eye.PassTimeAsync(10 * Second - Step);
            AssertTooSoon(await eye.AskForAPhotoAsync(), pace: 10, secondsLeft: 1);
            await eye.PassTimeAsync(Step);
            AssertAPhoto(await eye.AskForAPhotoAsync());
        }
    }

    /// <summary>
    /// A caller hears from the sensors themselves that somebody is there, before the Eye's own next reading. Their
    /// photo has its turn already.
    /// </summary>
    [Test]
    public async Task WhoeverHearsOfSomebodyFromTheSensors_IsNotHeldForAMinute()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Warm);
        await eye.PassTimeAsync(10 * Second);
        AssertAPhoto(await eye.AskForAPhotoAsync());
        await eye.PassTimeAsync(5 * Second);

        eye.Presence.Sense(ControllerRig.Radar(4));
        var there = await eye.AskWhoIsThereAsync();
        var asked = await eye.AskForAPhotoAsync();

        Assert.That(there.StructuredContent?.GetRawText(), Does.Contain("\"detected\":true"));
        AssertTooSoon(asked, pace: 10, secondsLeft: 5);
    }

    /// <summary>
    /// A photo is under way as somebody wakes the Eye, and the change of state cuts it off. The still that was cut off
    /// warmed the camera too, so the next one comes after its ten seconds, and no later.
    /// </summary>
    [Test]
    public async Task ThePhotoIsCutOffByTheMovementItself_TheNextComesTenSecondsLater()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Warm);
        await eye.PassTimeAsync(10 * Second);
        var held = eye.Stills.Hold();
        var cutOff = eye.AskForAPhotoAsync();
        await held.Reached.WaitAsync(TrialRig.Patience);

        eye.Presence.Sense(FixedEye.Somebody());
        await eye.PassTimeAsync(Step);
        await eye.ReachesAsync(OperatingState.Detection);
        var answer = await cutOff;
        var again = await eye.AskForAPhotoAsync();
        await eye.PassTimeAsync(10 * Second);
        var after = await eye.AskForAPhotoAsync();

        Assert.That(RefusalNote.FindIn(answer.Meta), Is.EqualTo(ToolRefusal.StateChanged), TextOf(answer));
        AssertTooSoon(again, pace: 10, secondsLeft: 10);
        AssertAPhoto(after);
    }

    /// <summary>Checks that this answer is a photo.</summary>
    private static void AssertAPhoto(CallToolResult answer) =>
        Assert.That(answer.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1), TextOf(answer));

    /// <summary>
    /// Checks that this answer refuses the photo as too soon, with this pace and these seconds in its words, and the
    /// same seconds beside its code.
    /// </summary>
    private static void AssertTooSoon(CallToolResult answer, int pace, int secondsLeft)
    {
        Assert.That(TextOf(answer), Does.Contain($"at most one picture every {pace} seconds.")
            .And.Contain($"Seconds left before it takes the next one: {secondsLeft}."));
        Assert.That((answer.IsError, RefusalNote.FindIn(answer.Meta), RefusalNote.FindSecondsIn(answer.Meta)),
            Is.EqualTo(((bool?)true, (ToolRefusal?)ToolRefusal.TooSoon, (int?)secondsLeft)));
    }

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult answer) =>
        string.Concat(answer.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
