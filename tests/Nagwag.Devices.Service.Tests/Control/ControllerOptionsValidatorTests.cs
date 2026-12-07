using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Emulators.Presence;
using Nagwag.Devices.Service.Control;
using Nagwag.Devices.Service.Messages.ControllerSettings;
using Nagwag.Devices.Service.Messages.ControllerSettings.Holes;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Tests.Control;

/// <summary>
/// The controller's numbers are each more than zero, keep the relations the controller needs between them, and stay
/// within the camera's range and the radar's reach; each refusal says which, in its own words.
/// </summary>
public class ControllerOptionsValidatorTests
{
    /// <summary>The camera's range in every test: -35 to 35, the settings' default.</summary>
    private static readonly CameraOptions Range = new();

    /// <summary>The numbers as the settings' defaults give them pass.</summary>
    [Test]
    public void TheDefaults_Pass() =>
        Assert.That(Validate(new ControllerOptions()).Succeeded, Is.True);

    /// <summary>Each number of zero is refused, naming the setting and its value as written.</summary>
    [TestCaseSource(nameof(Zeroes))]
    public void ANumberOfZero_IsRefused_NamingIt(ControllerOptions options, string setting, string value)
    {
        var notPositive = new SettingNotPositiveHoles(setting, value);

        var result = Validate(options);

        Assert.That(result.FailureMessage,
            Does.Contain(MessageText.Format(ControllerSettingsMessage.SettingNotPositive, notPositive)));
    }

    /// <summary>A negative duration is refused as written, sign and all.</summary>
    [Test]
    public void ANegativeDuration_IsRefused_AsWritten()
    {
        var options = new ControllerOptions { SweepDwell = TimeSpan.FromSeconds(-1) };
        var notPositive = new SettingNotPositiveHoles(nameof(ControllerOptions.SweepDwell), "-00:00:01");

        var result = Validate(options);

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(ControllerSettingsMessage.SettingNotPositive, notPositive)));
    }

    /// <summary>A sample period as long as the corroboration window is refused, naming both.</summary>
    [Test]
    public void ASamplePeriodAsLongAsTheWindow_IsRefused()
    {
        var options = new ControllerOptions { PresenceSamplePeriod = TimeSpan.FromSeconds(10) };
        var notShorter = new SamplePeriodNotShorterHoles(TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(10));

        var result = Validate(options);

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(ControllerSettingsMessage.SamplePeriodNotShorter, notShorter)));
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
    /// A sweep step one degree wider than the camera's range is refused, naming the step and the range.
    /// </summary>
    [Test]
    public void ASweepStepWiderThanTheRange_IsRefused()
    {
        var options = new ControllerOptions { SweepStepDegrees = 71 };
        var wider = new SweepStepWiderThanRangeHoles(71, Range.MinDegrees, Range.MaxDegrees);

        var result = Validate(options);

        Assert.That(result.FailureMessage,
            Is.EqualTo(MessageText.Format(ControllerSettingsMessage.SweepStepWiderThanRange, wider)));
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

    /// <summary>Each of the seven numbers set to zero, with its setting's name and its value as written.</summary>
    private static IEnumerable<TestCaseData> Zeroes()
    {
        yield return Zero(new ControllerOptions { CorroborationWindow = TimeSpan.Zero },
            nameof(ControllerOptions.CorroborationWindow), "00:00:00");
        yield return Zero(new ControllerOptions { ClearPeriod = TimeSpan.Zero },
            nameof(ControllerOptions.ClearPeriod), "00:00:00");
        yield return Zero(new ControllerOptions { InteractionDistanceMetres = 0 },
            nameof(ControllerOptions.InteractionDistanceMetres), "0");
        yield return Zero(new ControllerOptions { PresenceSamplePeriod = TimeSpan.Zero },
            nameof(ControllerOptions.PresenceSamplePeriod), "00:00:00");
        yield return Zero(new ControllerOptions { SweepStepDegrees = 0 },
            nameof(ControllerOptions.SweepStepDegrees), "0");
        yield return Zero(new ControllerOptions { SweepDwell = TimeSpan.Zero },
            nameof(ControllerOptions.SweepDwell), "00:00:00");
        yield return Zero(new ControllerOptions { RecoveryObserveTime = TimeSpan.Zero },
            nameof(ControllerOptions.RecoveryObserveTime), "00:00:00");
    }

    /// <summary>One number of zero, named for its setting.</summary>
    private static TestCaseData Zero(ControllerOptions options, string setting, string value) =>
        new TestCaseData(options, setting, value).SetName($"Zero: {setting}");

    /// <summary>Checks the numbers beside the default camera range and a pretend radar that reaches 5 metres.</summary>
    private static ValidateOptionsResult Validate(ControllerOptions options) =>
        new ControllerOptionsValidator(Options.Create(Range), new PretendPresenceSensor())
            .Validate(Options.DefaultName, options);
}
