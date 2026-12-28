using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Drivers.Camera.Hardware;
using Nagwag.Devices.Drivers.Camera.Heat;
using Nagwag.Devices.Drivers.Camera.Heat.Hardware;
using Nagwag.Devices.Service.Tests.Camera.Cooling.Rigs;
using Nagwag.Devices.Service.Tests.Camera.Trials;
using Nagwag.Devices.Service.Tests.Hosting.WithoutMotors;

namespace Nagwag.Devices.Service.Tests.Camera.Cooling;

/// <summary>
/// The Eye as the program puts it together, with a real camera that takes single stills. Its own watch over the heat
/// slows the camera, stops it and lets it come back, with nobody asking for anything and nobody starting it again.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
[NonParallelizable]
public sealed class EyeObeysItsHeatTests
{
    /// <summary>A Pi that is too hot for its camera.</summary>
    private const double TooHot = 75;

    /// <summary>A Pi that is cool.</summary>
    private const double Cool = 40;

    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan Round = HeatLimits.WatchPeriod;
    private static readonly TimeSpan Rest = HeatLimits.RestAfterStop;

    /// <summary>A Pi at 60 and a camera at 40 are both cool, so photos come one second after another.</summary>
    [Test]
    public async Task BothCool_PhotosComeAsFastAsAsked()
    {
        await using var eye = await EyeBesideAPi.StartAsync(piCelsius: 60);
        eye.Stills.SetSensorCelsius(40);

        var first = await eye.AskForAPhotoAsync();
        await eye.PassTimeAsync(Second);
        var second = await eye.AskForAPhotoAsync();

        AssertAPhoto(first);
        AssertAPhoto(second);
        Assert.That(await eye.CheckTheModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
    }

    /// <summary>
    /// A Pi whose warmth nobody can read isn't cool. The Eye watches on and rests ten seconds after its own photo at
    /// the start, and callers get one a minute while nothing moves. It says that it can't tell how warm its camera is.
    /// </summary>
    [Test]
    public async Task ThePiCantBeRead_PhotosComeSlower_AndItWatchesOn()
    {
        await using var eye = await EyeBesideAPi.StartAsync(piCelsius: null);

        await eye.PassTimeAsync(9 * Second);
        var early = await eye.AskForAPhotoAsync();
        await eye.PassTimeAsync(Second);
        var taken = await eye.AskForAPhotoAsync();
        await eye.PassTimeAsync(Second);
        var again = await eye.AskForAPhotoAsync();

        AssertTooSoon(early, secondsLeft: 1);
        AssertAPhoto(taken);
        AssertTooSoon(again, secondsLeft: 59);
        Assert.That((await eye.CheckTheModuleAsync(), eye.State),
            Is.EqualTo((Slowed(PartReason.HeatUnread), OperatingState.Watching)));
    }

    /// <summary>
    /// The Pi goes to 75, and then somebody walks past. No photo comes, for a caller either, and the Eye is in Fault,
    /// but it has noticed them all the same.
    /// </summary>
    [Test]
    public async Task ThePiAt75_AndSomebodyMoves_NoPhotoComes_AndTheyAreNoticed()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Cool);
        await StopItAsync(eye);
        int stills = eye.Stills.StillsStarted;

        eye.Presence.Sense(FixedEye.Somebody());
        await eye.PassTimeAsync(2 * Second);
        var asked = await eye.AskForAPhotoAsync();
        var page = await eye.PageAsync();

        Assert.Multiple(() =>
        {
            Assert.That(asked.IsError, Is.True);
            Assert.That(TextOf(asked), Does.Contain("overheated"));
            Assert.That(eye.Stills.StillsStarted, Is.EqualTo(stills));
            Assert.That(page.State, Is.EqualTo(OperatingState.Fault));
            Assert.That(page.NewestEvent?.NoticedBy,
                Is.EquivalentTo(new[] { DevicePart.Radar, DevicePart.HeatSensor }));
        });
    }

    /// <summary>
    /// The Pi is cool again a minute after the stop. Ten minutes after the stop the camera takes one photo for itself,
    /// kept nowhere. The Eye leaves Fault, and its callers get a photo in ten seconds.
    /// </summary>
    [Test]
    public async Task Stopped_ItComesBackByItself_AfterTenMinutes()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Cool);
        AssertAPhoto(await eye.AskForAPhotoAsync());
        Assert.That(await eye.CheckTheModuleAsync(), Is.EqualTo(PartHealth.Ok(DevicePart.CameraModule)));
        int stills = eye.Stills.StillsStarted;

        await StopItAsync(eye);
        var sinceTheStop = Minute - Round;
        eye.Pi.Show(Cool);
        await eye.PassTimeAsync(Rest - sinceTheStop - DeviceSteps.Length);
        Assert.That((eye.Stills.StillsStarted, eye.State), Is.EqualTo((stills, OperatingState.Fault)));

        // The caller's photo is too old to be kept by then, so any that is kept would be the camera's own.
        await eye.PassTimeUntilAsync(stills + 1, atMost: 30 * Second);
        Assert.That(eye.PicturesKept, Is.Zero);
        await ServesSlowedAsync(eye);
    }

    /// <summary>
    /// Once the Pi is cool another program has the camera for a minute. The Eye says so while it is there and that it
    /// was too hot again after, and the ten minutes count from when the camera is seen off again.
    /// </summary>
    [Test]
    public async Task Stopped_AndAnotherProgramHasTheCamera_TheTenMinutesBeginAgain()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Cool);
        await StopItAsync(eye);
        int stills = eye.Stills.StillsStarted;
        eye.Pi.Show(Cool);
        await eye.PassTimeAsync(Minute);

        eye.Power.Show(CameraPowerStatus.On);
        eye.Stills.SetAnotherProgram(new CaptureFailedException(CameraCause.HeldElsewhere, "4711 somebodys-vid"));
        await eye.PassTimeAsync(Minute);
        var whileItIsThere = await eye.CheckTheModuleAsync();
        eye.Power.Show(CameraPowerStatus.Off);
        eye.Stills.SetAnotherProgram(null);

        // The round after it sees the camera off, and the camera looks for the program again half a minute after it
        // was last seen there.
        await eye.PassTimeAsync(TrialRig.Rest + Second);
        var onceItHasGone = await eye.CheckTheModuleAsync();
        var offFor = TrialRig.Rest + Second - Round;

        Assert.That(whileItIsThere, Is.EqualTo(TrialRig.Down(PartReason.InUse)));
        Assert.That(onceItHasGone, Is.EqualTo(TrialRig.Down(PartReason.Overheated)));
        await eye.PassTimeAsync(Rest - offFor - DeviceSteps.Length);
        Assert.That(eye.Stills.StillsStarted, Is.EqualTo(stills), "a photo before it was off for ten minutes");
        await eye.PassTimeUntilAsync(stills + 1, atMost: 30 * Second);
        await eye.ReachesAsync(OperatingState.Watching);
    }

    /// <summary>
    /// The Pi is too hot as the Eye starts, and cool right after. It takes no photo at its start and one ten minutes
    /// later, with nobody asking, and then it serves its callers.
    /// </summary>
    [Test]
    public async Task StartedTooHot_ItComesBackByItself_AfterTenMinutes()
    {
        await using var eye = await EyeBesideAPi.StartAsync(TooHot, first: OperatingState.Fault);
        Assert.That(eye.Module, Is.EqualTo(TrialRig.Down(PartReason.Overheated)));
        eye.Pi.Show(Cool);

        await eye.PassTimeAsync(Rest - DeviceSteps.Length);
        Assert.That((eye.Stills.StillsStarted, eye.State), Is.EqualTo((0, OperatingState.Fault)));

        await eye.PassTimeUntilAsync(stills: 1, atMost: Round + 2 * Second);
        await ServesSlowedAsync(eye);
    }

    /// <summary>
    /// A healthy camera is on for a few seconds after each photo, and a round of the watch sees it so. That is never a
    /// camera that can't be closed.
    /// </summary>
    [Test]
    public async Task AHealthyCamera_OnForAWhileAfterEachPhoto_IsNeverAFault()
    {
        await using var eye = await EyeBesideAPi.StartAsync(Cool);
        await eye.PassTimeAsync(5 * Second);
        for (int photo = 0; photo < 6; photo++)
        {
            AssertAPhoto(await eye.AskForAPhotoAsync());
            eye.Power.Show(CameraPowerStatus.On);
            await eye.PassTimeAsync(6 * Second);
            var whileItIsOn = await eye.CheckTheModuleAsync();
            eye.Power.Show(CameraPowerStatus.Off);
            await eye.PassTimeAsync(14 * Second);

            Assert.That((whileItIsOn, eye.Module, eye.State), Is.EqualTo((PartHealth.Ok(DevicePart.CameraModule),
                PartHealth.Ok(DevicePart.CameraModule), OperatingState.Watching)));
        }
    }

    /// <summary>
    /// Shows the Pi at 75 and lets a minute pass, a round of which reads it first. The Eye is in Fault then, for that
    /// and nothing else.
    /// </summary>
    private static async Task StopItAsync(EyeBesideAPi eye)
    {
        eye.Pi.Show(TooHot);
        await eye.PassTimeAsync(Minute);
        await eye.ReachesAsync(OperatingState.Fault);
        Assert.That(eye.Module, Is.EqualTo(TrialRig.Down(PartReason.Overheated)));
    }

    /// <summary>
    /// Checks, just after the camera's own photo, that the Eye watches again with a slowed camera: nine seconds on a
    /// caller hears that there is one left, and at ten they get their photo.
    /// </summary>
    private static async Task ServesSlowedAsync(EyeBesideAPi eye)
    {
        await eye.ReachesAsync(OperatingState.Watching);
        Assert.That(eye.Module, Is.EqualTo(Slowed(PartReason.Overheated)));
        await eye.PassTimeAsync(9 * Second);
        var early = await eye.AskForAPhotoAsync();
        await eye.PassTimeAsync(Second);
        var taken = await eye.AskForAPhotoAsync();

        AssertTooSoon(early, secondsLeft: 1);
        AssertAPhoto(taken);
    }

    /// <summary>The camera's module, slowed for this reason.</summary>
    private static PartHealth Slowed(PartReason reason) =>
        new(DevicePart.CameraModule, PartCondition.Degraded, reason);

    /// <summary>Checks that this answer is a photo.</summary>
    private static void AssertAPhoto(CallToolResult answer) =>
        Assert.That(answer.Content.OfType<ResourceLinkBlock>().Count(), Is.EqualTo(1), TextOf(answer));

    /// <summary>Checks that this answer refuses the photo as too soon, with this many seconds left.</summary>
    private static void AssertTooSoon(CallToolResult answer, int secondsLeft)
    {
        Assert.That(answer.IsError, Is.True, TextOf(answer));
        Assert.That(TextOf(answer), Does.StartWith("The camera takes fewer pictures for now")
            .And.Contain($"Seconds left before it takes the next one: {secondsLeft}."));
    }

    /// <summary>The words of a result, all in one.</summary>
    private static string TextOf(CallToolResult answer) =>
        string.Concat(answer.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
