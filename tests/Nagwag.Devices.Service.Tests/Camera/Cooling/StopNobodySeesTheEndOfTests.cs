using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Service.Tests.Camera.Cooling.Rigs;
using Nagwag.Devices.Service.Tests.Camera.Trials;

namespace Nagwag.Devices.Service.Tests.Camera.Cooling;

/// <summary>
/// A stopped camera comes back once it has been seen off for ten minutes, so one whose switch can't be read never
/// does. The whole Eye says that beside why it was stopped, and says the same whoever asks it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
[NonParallelizable]
public sealed class StopNobodySeesTheEndOfTests
{
    /// <summary>A Pi that is too hot for its camera.</summary>
    private const double TooHot = 75;

    /// <summary>A Pi that is cool.</summary>
    private const double Cool = 40;

    /// <summary>How far apart the looks at the camera's switch are.</summary>
    private static readonly TimeSpan Round = HeatLimits.WatchPeriod;

    /// <summary>How long the last look that could read the switch still counts.</summary>
    private static readonly TimeSpan LongestUnread = TimeSpan.FromSeconds(32);

    /// <summary>
    /// The switch can't be read any more after the stop. At 32 seconds the Eye says only why it was stopped. A tick
    /// later it says the second reason too, before a photo is refused, by that refusal and after it. A round that reads
    /// the switch again ends that.
    /// </summary>
    [TestCase(PartReason.Overheated)]
    [TestCase(PartReason.HeatUnread)]
    public async Task Stopped_AndItsSwitchUnread_SaysBothReasons_WhoeverAsks(PartReason why)
    {
        await using var eye = await EyeBesideAPi.StartAsync(Cool);
        await StopItAsync(eye, why);
        var (stopped, unseen) = (TrialRig.Down(why), Unseen(why));

        eye.Power.Show(CameraPowerStatus.NotKnown);
        await eye.PassTimeAsync(LongestUnread);
        var atItsAge = await eye.CheckTheModuleAsync();
        eye.MoveATick();
        var before = await eye.CheckTheModuleAsync();
        var refused = await eye.AskTheDriverForAPhotoAsync();
        var after = await eye.CheckTheModuleAsync();
        eye.Power.Show(CameraPowerStatus.Off);
        await eye.PassTimeAsync(Round);
        var readAgain = await eye.CheckTheModuleAsync();

        Assert.That(atItsAge, Is.EqualTo(stopped), "32 seconds after the last good look");
        Assert.That((before, refused, after), Is.EqualTo((unseen, unseen, unseen)), "a tick later");
        Assert.That(readAgain, Is.EqualTo(stopped), "once the switch is read again");
    }

    /// <summary>
    /// A camera that is only slowed still takes photos, whatever its switch says, so nobody hears of the switch. The
    /// photo that stops it makes the same switch count at once.
    /// </summary>
    [Test]
    public async Task Slowed_AndItsSwitchUnread_SaysOnlyWhyItIsSlowed()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Cool);
        eye.Pi.Refuse();
        eye.Power.Show(CameraPowerStatus.NotKnown);

        await eye.PassTimeAsync(TimeSpan.FromMinutes(1));
        var slowed = await eye.CheckTheModuleAsync();
        eye.Stills.SetSensorCelsius(null);
        await eye.AskForAPhotoAsync();
        var stopped = await eye.CheckTheModuleAsync();

        Assert.That(slowed,
            Is.EqualTo(new PartHealth(DevicePart.CameraModule, PartCondition.Degraded, PartReason.HeatUnread)));
        Assert.That(stopped, Is.EqualTo(Unseen(PartReason.HeatUnread)), "once it is stopped");
    }

    /// <summary>The module of a camera that was stopped for this reason, with nobody able to see it off.</summary>
    private static PartHealth Unseen(PartReason why) =>
        new(DevicePart.CameraModule, PartCondition.Unavailable, why, PartReason.CameraOffUnseen);

    /// <summary>
    /// Has the Pi read too hot, or has it fall silent and then a photo come without a number. The Eye is in Fault for
    /// that then, and the round that has just ended saw the camera off.
    /// </summary>
    private static async Task StopItAsync(EyeBesideAPi eye, PartReason why)
    {
        if (why is PartReason.Overheated)
        {
            eye.Pi.Show(TooHot);
            await eye.PassTimeAsync(Round);
        }
        else
        {
            eye.Pi.Refuse();
            eye.Stills.SetSensorCelsius(null);
            await eye.PassTimeAsync(4 * Round);
            await eye.AskForAPhotoAsync();
        }

        Assert.That(await eye.CheckTheModuleAsync(), Is.EqualTo(TrialRig.Down(why)), "it is stopped first");
        await eye.ReachesAsync(OperatingState.Fault);
    }
}
