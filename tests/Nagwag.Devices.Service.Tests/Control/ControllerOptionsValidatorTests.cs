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
/// The controller's numbers are each more than zero, keep the relations the controller needs between them, and stay
/// within the camera's range, the motion sensor's hold and the radar's reach; each refusal says which, in its own
/// words.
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

    /// <summary>Every wait at the shortest the clock makes, or at the longest, passes, its relations kept.</summary>
    [Test]
    public void WaitsAtTheClocksEnds_Pass()
    {
        var shortest = new ControllerOptions
        {
            CorroborationWindow = WaitLimits.Longest,
            ClearPeriod = WaitLimits.Longest,
            PresenceSamplePeriod = WaitLimits.Shortest,
            SweepDwell = WaitLimits.Shortest,
            RecoveryObserveTime = WaitLimits.Shortest
        };
        var longest = shortest with { SweepDwell = WaitLimits.Longest };

        Assert.Multiple(() =>
        {
            Assert.That(Validate(shortest).Succeeded, Is.True);
            Assert.That(Validate(longest).Succeeded, Is.True);
        });
    }

    /// <summary>
    /// A sample period of half the corroboration window or more is refused, naming both, since a gap of two periods
    /// would then outlast the window and one late reading of nobody could end a visit. The window is a second here, so
    /// the motion sensor's hold refuses none of them.
    /// </summary>
    [TestCase(500)]
    [TestCase(600)]
    [TestCase(999)]
    public void ASamplePeriodOfHalfTheWindowOrMore_IsRefused(int milliseconds)
    {
        var options = SampledEvery(milliseconds) with { CorroborationWindow = TimeSpan.FromSeconds(1) };
        var notShorter = new SamplePeriodNotShorterHoles(options.PresenceSamplePeriod, TimeSpan.FromSeconds(1));

        var result = Validate(options);

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(ControllerSettingsMessage.SamplePeriodNotShorter, notShorter)));
    }

    /// <summary>A sample period just under half the window is kept.</summary>
    [Test]
    public void ASamplePeriodJustUnderHalfTheWindow_IsKept()
    {
        var options = SampledEvery(499) with { CorroborationWindow = TimeSpan.FromSeconds(1) };

        var result = Validate(options);

        Assert.That(result.Succeeded, Is.True, result.FailureMessage);
    }

    /// <summary>
    /// A sample period of half the motion sensor's hold or more is refused, naming both, since one missed sample
    /// would then be enough to lose a short movement.
    /// </summary>
    [TestCase(1000)]
    [TestCase(1900)]
    [TestCase(2000)]
    [TestCase(4900)]
    public void ASamplePeriodOfHalfTheHoldOrMore_IsRefused(int milliseconds)
    {
        var options = SampledEvery(milliseconds);
        var pastTheHold = new SamplePeriodPastTheHoldHoles(options.PresenceSamplePeriod, TimeSpan.FromSeconds(2));

        var result = Validate(options);

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(ControllerSettingsMessage.SamplePeriodPastTheHold, pastTheHold)));
    }

    /// <summary>A sample period just under half the hold is kept.</summary>
    [Test]
    public void ASamplePeriodJustUnderHalfTheHold_IsKept()
    {
        var result = Validate(SampledEvery(999));

        Assert.That(result.Succeeded, Is.True, result.FailureMessage);
    }

    /// <summary>An observe time as long as the clear period is refused, naming both.</summary>
    [Test]
    public void AnObserveTimeAsLongAsTheClearPeriod_IsRefused()
    {
        var options = new ControllerOptions { RecoveryObserveTime = TimeSpan.FromSeconds(30) };
        var notShorter = new ObserveTimeNotShorterHoles(TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(30));

        var result = Validate(options);

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(ControllerSettingsMessage.ObserveTimeNotShorter, notShorter)));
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
    /// Each of the five waits at nothing, at half a millisecond and a millisecond past the longest, with its setting's
    /// name and its value as written.
    /// </summary>
    private static IEnumerable<TestCaseData> WaitsOutside()
    {
        (string Name, TimeSpan Value, string Written)[] outside =
        [
            ("Nothing", TimeSpan.Zero, "00:00:00"),
            ("Half a millisecond", TimeSpan.FromTicks(5_000), "00:00:00.0005000"),
            ("Past the longest", WaitLimits.Longest + TimeSpan.FromMilliseconds(1), "49.17:02:47.2950000")
        ];
        foreach (var (name, value, written) in outside)
        {
            yield return Named(name, new ControllerOptions { CorroborationWindow = value },
                nameof(ControllerOptions.CorroborationWindow), written);
            yield return Named(name, new ControllerOptions { ClearPeriod = value },
                nameof(ControllerOptions.ClearPeriod), written);
            yield return Named(name, new ControllerOptions { PresenceSamplePeriod = value },
                nameof(ControllerOptions.PresenceSamplePeriod), written);
            yield return Named(name, new ControllerOptions { SweepDwell = value },
                nameof(ControllerOptions.SweepDwell), written);
            yield return Named(name, new ControllerOptions { RecoveryObserveTime = value },
                nameof(ControllerOptions.RecoveryObserveTime), written);
        }
    }

    /// <summary>One setting's case, named for what it holds and the setting.</summary>
    private static TestCaseData Named(string what, ControllerOptions options, string setting, string value) =>
        new TestCaseData(options, setting, value).SetName($"{what}: {setting}");

    /// <summary>The default numbers, but for the sensors read this often.</summary>
    private static ControllerOptions SampledEvery(int milliseconds) =>
        new() { PresenceSamplePeriod = TimeSpan.FromMilliseconds(milliseconds) };

    /// <summary>
    /// Checks the numbers beside the given camera ranges, or the defaults, a pretend radar that reaches 5 metres, and
    /// the limits the real presence driver runs with.
    /// </summary>
    private static ValidateOptionsResult Validate(ControllerOptions options, CameraOptions? camera = null) =>
        new ControllerOptionsValidator(Options.Create(camera ?? Range), new PretendPresenceSensor(),
            PresenceLimits.Provisional).Validate(Options.DefaultName, options);
}
