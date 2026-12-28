using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Presence.Hardware;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Messages.ControllerSettings;
using Nagwag.Devices.Service.Messages.ControllerSettings.Holes;
using Nagwag.Devices.Service.Messages.ControllerSettings.Holes.Sampling;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Tests.Control;

/// <summary>
/// The controller's numbers are ones the camera can use, and stay within the camera's range, the motion sensor's hold
/// and the radar's reach; each refusal says which, in its own words. Their ranges never work against each other.
/// </summary>
public class ControllerOptionsValidatorTests
{
    /// <summary>The camera's range in every test: -35 to 35, the settings' default.</summary>
    private static readonly CameraOptions Range = new();

    /// <summary>The numbers as the settings' defaults give them pass.</summary>
    [Test]
    public void TheDefaults_Pass() =>
        Assert.That(Validate(new ControllerOptions()).Succeeded, Is.True);

    /// <summary>Each of the two plain numbers at zero is refused, naming the setting and its value written.</summary>
    [TestCaseSource(nameof(Zeroes))]
    public void ANumberOfZero_IsRefused_NamingIt(ControllerOptions options, string setting, string value)
    {
        var notPositive = new SettingNotPositiveHoles(setting, value);

        var result = Validate(options);

        Assert.That(result.FailureMessage,
            Does.Contain(MessageText.Format(ControllerSettingsMessage.SettingNotPositive, notPositive)));
    }

    /// <summary>
    /// Each wait the clock can't make, nothing, half a millisecond or a millisecond past the longest, is refused,
    /// naming the setting, its value as written and the waits allowed.
    /// </summary>
    [TestCaseSource(nameof(WaitsOutside))]
    public void AWaitTheClockCantMake_IsRefused_NamingIt(ControllerOptions options, string setting, string value)
    {
        var outside = new WaitOutsideLimitsHoles(setting, value, "00:00:00.0010000", "49.17:02:47.2940000");

        var result = Validate(options);

        Assert.That(result.FailureMessage,
            Does.Contain(MessageText.Format(ControllerSettingsMessage.WaitOutsideLimits, outside)));
    }

    /// <summary>A negative wait is refused as written, sign and all, and for nothing else.</summary>
    [Test]
    public void ANegativeWait_IsRefused_AsWritten()
    {
        var options = new ControllerOptions { SweepDwell = TimeSpan.FromSeconds(-1) };
        var outside = new WaitOutsideLimitsHoles(nameof(ControllerOptions.SweepDwell), "-00:00:01",
            "00:00:00.0010000", "49.17:02:47.2940000");

        var result = Validate(options);

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(ControllerSettingsMessage.WaitOutsideLimits, outside)));
    }

    /// <summary>The sweep's rest at the shortest wait the clock makes, or at the longest, passes.</summary>
    [Test]
    public void ADwellAtTheClocksEnds_Passes() =>
        Assert.Multiple(() =>
        {
            Assert.That(Validate(new ControllerOptions { SweepDwell = WaitLimits.Shortest }).Succeeded, Is.True);
            Assert.That(Validate(new ControllerOptions { SweepDwell = WaitLimits.Longest }).Succeeded, Is.True);
        });

    /// <summary>With no setting at all, the numbers that have a range are what they always were.</summary>
    [Test]
    public void TheDefaults_AreWhatTheyAlwaysWere()
    {
        var defaults = new ControllerOptions();

        Assert.Multiple(() =>
        {
            Assert.That(defaults.PresenceSamplePeriod, Is.EqualTo(TimeSpan.FromSeconds(0.5)));
            Assert.That(defaults.LongestReadingGap, Is.EqualTo(TimeSpan.FromSeconds(1)));
            Assert.That(defaults.CorroborationWindow, Is.EqualTo(TimeSpan.FromSeconds(10)));
            Assert.That(defaults.ClearPeriod, Is.EqualTo(TimeSpan.FromSeconds(30)));
            Assert.That(defaults.RecoveryObserveTime, Is.EqualTo(TimeSpan.FromSeconds(3)));
        });
    }

    /// <summary>
    /// No two numbers inside their ranges work against each other, so nothing has to compare them at the start: the
    /// longest gap between two readings is shorter than the window it would restart, or one late reading could end a
    /// visit, and Recovery has observed before its clear period ends, or the camera would never turn back home.
    /// </summary>
    [Test]
    public void NoTwoNumbersInTheirRanges_WorkAgainstEachOther()
    {
        var slowest = new ControllerOptions { PresenceSamplePeriod = ControllerOptions.PresenceSamplePeriodRange.Most };

        Assert.Multiple(() =>
        {
            Assert.That(slowest.LongestReadingGap, Is.LessThan(ControllerOptions.CorroborationWindowRange.Least));
            Assert.That(ControllerOptions.RecoveryObserveTimeRange.Most,
                Is.LessThan(ControllerOptions.ClearPeriodRange.Least));
        });
    }

    /// <summary>
    /// A sample period of half the motion sensor's hold or more is refused for that too, naming both, since one missed
    /// sample would then be enough to lose a short movement. Just under half of it, only its range refuses it.
    /// </summary>
    [TestCase(999, false)]
    [TestCase(1000, true)]
    [TestCase(1900, true)]
    [TestCase(4900, true)]
    public void ASamplePeriodOfHalfTheHoldOrMore_IsRefusedForItToo(int milliseconds, bool isPastTheHold)
    {
        var period = TimeSpan.FromMilliseconds(milliseconds);
        var pastTheHold = new SamplePeriodPastTheHoldHoles(period, TimeSpan.FromSeconds(2));
        var refusal = MessageText.Format(ControllerSettingsMessage.SamplePeriodPastTheHold, pastTheHold);

        var failures = Validate(new ControllerOptions { PresenceSamplePeriod = period }).Failures!.ToList();

        Assert.Multiple(() =>
        {
            Assert.That(failures[0], Does.StartWith("Controller:PresenceSamplePeriod is "));
            Assert.That(failures.Skip(1), Is.EqualTo(isPastTheHold ? new[] { refusal } : []));
        });
    }

    /// <summary>
    /// A sweep step one degree wider than the camera's pan range is refused, naming the step, and the pan's two keys
    /// and ends, so the reader knows which settings to change.
    /// </summary>
    [Test]
    public void ASweepStepWiderThanTheRange_IsRefused()
    {
        var options = new ControllerOptions { SweepStepDegrees = 71 };
        var wider = new SweepStepWiderThanRangeHoles(
            71,
            "Camera:Pan:MinDegrees",
            Range.Pan.MinDegrees,
            "Camera:Pan:MaxDegrees",
            Range.Pan.MaxDegrees);

        var result = Validate(options);

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(ControllerSettingsMessage.SweepStepWiderThanRange, wider)));
    }

    /// <summary>
    /// The sweep pans, so its step is held to the pan's range alone: a tilt range narrower than the step passes, and a
    /// pan range as narrow is refused, naming the pan's ends.
    /// </summary>
    [Test]
    public void TheSweepStep_IsHeldToThePansRangeAlone()
    {
        var options = new ControllerOptions { SweepStepDegrees = 5 };
        var narrow = new AngleRangeOptions
        {
            MinDegrees = -2,
            MaxDegrees = 2
        };
        var wider = new SweepStepWiderThanRangeHoles(5, "Camera:Pan:MinDegrees", -2, "Camera:Pan:MaxDegrees", 2);

        var narrowTilt = Validate(options, new CameraOptions { Tilt = narrow });
        var narrowPan = Validate(options, new CameraOptions { Pan = narrow });

        Assert.Multiple(() =>
        {
            Assert.That(narrowTilt.Succeeded, Is.True, narrowTilt.FailureMessage);
            Assert.That(narrowPan.FailureMessage,
                Is.EqualTo(MessageText.Format(ControllerSettingsMessage.SweepStepWiderThanRange, wider)));
        });
    }

    /// <summary>A sweep step as wide as the whole range passes.</summary>
    [Test]
    public void ASweepStepAsWideAsTheRange_Passes() =>
        Assert.That(Validate(new ControllerOptions { SweepStepDegrees = 70 }).Succeeded, Is.True);

    /// <summary>An interaction distance past the radar's own reach is refused, naming both.</summary>
    [Test]
    public void AnInteractionDistancePastTheRadarsReach_IsRefused()
    {
        var options = new ControllerOptions { InteractionDistanceMetres = 5.5 };
        var past = new InteractionPastRadarReachHoles("5.5", "5");

        var result = Validate(options);

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(ControllerSettingsMessage.InteractionPastRadarReach, past)));
    }

    /// <summary>An interaction distance at the radar's very reach passes.</summary>
    [Test]
    public void AnInteractionDistanceAtTheRadarsReach_Passes() =>
        Assert.That(Validate(new ControllerOptions { InteractionDistanceMetres = 5.0 }).Succeeded, Is.True);

    /// <summary>
    /// A duration written as a bare number is read as days, not seconds, so the settings write each in full.
    /// </summary>
    [Test]
    public void ADurationWrittenAsABareNumber_IsReadAsDays()
    {
        var settings = new Dictionary<string, string?>
        {
            ["Controller:ClearPeriod"] = "30",
            ["Controller:CorroborationWindow"] = "00:00:30"
        };
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();

        var options = configuration.GetSection(ControllerOptions.Section).Get<ControllerOptions>()!;

        Assert.Multiple(() =>
        {
            Assert.That(options.ClearPeriod, Is.EqualTo(TimeSpan.FromDays(30)));
            Assert.That(options.CorroborationWindow, Is.EqualTo(TimeSpan.FromSeconds(30)));
        });
    }

    /// <summary>Each of the two plain numbers set to zero, with its setting's name and its value as written.</summary>
    private static IEnumerable<TestCaseData> Zeroes()
    {
        yield return Named("Zero", new ControllerOptions { InteractionDistanceMetres = 0 },
            nameof(ControllerOptions.InteractionDistanceMetres), "0");
        yield return Named("Zero", new ControllerOptions { SweepStepDegrees = 0 },
            nameof(ControllerOptions.SweepStepDegrees), "0");
    }

    /// <summary>
    /// The sweep's rest at nothing, at half a millisecond and a millisecond past the longest, with its setting's name
    /// and its value as written.
    /// </summary>
    private static IEnumerable<TestCaseData> WaitsOutside()
    {
        (string Name, TimeSpan Value, string Written)[] outside =
        [
            ("Nothing", TimeSpan.Zero, "00:00:00"),
            ("Half a millisecond", TimeSpan.FromTicks(5_000), "00:00:00.0005000"),
            ("Past the longest", WaitLimits.Longest + TimeSpan.FromMilliseconds(1), "49.17:02:47.2950000")
        ];
        return outside.Select(wait => Named(wait.Name, new ControllerOptions { SweepDwell = wait.Value },
            nameof(ControllerOptions.SweepDwell), wait.Written));
    }

    /// <summary>One setting's case, named for what it holds and the setting.</summary>
    private static TestCaseData Named(string what, ControllerOptions options, string setting, string value) =>
        new TestCaseData(options, setting, value).SetName($"{what}: {setting}");

    /// <summary>
    /// Checks the numbers beside the given camera ranges, or the defaults, a pretend radar that reaches 5 metres, and
    /// the limits the real presence driver runs with.
    /// </summary>
    private static ValidateOptionsResult Validate(ControllerOptions options, CameraOptions? camera = null) =>
        new ControllerOptionsValidator(Options.Create(camera ?? Range), new PretendPresenceSensor(),
            PresenceLimits.Provisional).Validate(Options.DefaultName, options);
}
