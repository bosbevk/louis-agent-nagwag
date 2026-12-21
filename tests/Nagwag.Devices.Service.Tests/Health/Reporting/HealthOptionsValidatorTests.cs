using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Health.Reporting;
using Nagwag.Devices.Service.Messages.HealthSettings;
using Nagwag.Devices.Service.Messages.HealthSettings.Holes;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Tests.Health.Reporting;

/// <summary>
/// The refresh period and a check's deadline each pass only as a wait the device's clock can make, and a refusal
/// names the setting, its value and the waits allowed.
/// </summary>
public class HealthOptionsValidatorTests
{
    /// <summary>The settings' default passes.</summary>
    [Test]
    public void TheDefault_Passes() =>
        Assert.That(Validate(new HealthOptions()).Succeeded, Is.True);

    /// <summary>A period at the shortest wait the clock makes, or at the longest, passes.</summary>
    [Test]
    public void APeriodAtTheClocksEnds_Passes() =>
        Assert.Multiple(() =>
        {
            Assert.That(Validate(new HealthOptions { RefreshPeriod = WaitLimits.Shortest }).Succeeded, Is.True);
            Assert.That(Validate(new HealthOptions { RefreshPeriod = WaitLimits.Longest }).Succeeded, Is.True);
        });

    /// <summary>
    /// A period the clock can't make, nothing, below nothing, half a millisecond or a millisecond past the longest,
    /// is refused, naming the setting, the period and the range.
    /// </summary>
    [TestCaseSource(nameof(PeriodsOutside))]
    public void APeriodTheClockCantMake_IsRefused_NamingIt(TimeSpan period)
    {
        var outside = new RefreshPeriodOutsideLimitsHoles(period, WaitLimits.Shortest, WaitLimits.Longest);
        var refusal = MessageText.Format(HealthSettingsMessage.RefreshPeriodOutsideLimits, outside);

        var result = Validate(new HealthOptions { RefreshPeriod = period });

        Assert.Multiple(() =>
        {
            Assert.That(result.FailureMessage, Is.EqualTo(refusal));
            Assert.That(result.FailureMessage, Does.Contain("Health:RefreshPeriod"));
        });
    }

    /// <summary>A check's deadline at the shortest wait the clock makes, or at the longest, passes.</summary>
    [Test]
    public void ACheckDeadlineAtTheClocksEnds_Passes() =>
        Assert.Multiple(() =>
        {
            Assert.That(Validate(new HealthOptions { CheckDeadline = WaitLimits.Shortest }).Succeeded, Is.True);
            Assert.That(Validate(new HealthOptions { CheckDeadline = WaitLimits.Longest }).Succeeded, Is.True);
        });

    /// <summary>
    /// A check's deadline the clock can't make is refused, naming the setting, the deadline and the range.
    /// </summary>
    [TestCaseSource(nameof(PeriodsOutside))]
    public void ACheckDeadlineTheClockCantMake_IsRefused_NamingIt(TimeSpan deadline)
    {
        var outside = new CheckDeadlineOutsideLimitsHoles(deadline, WaitLimits.Shortest, WaitLimits.Longest);
        var refusal = MessageText.Format(HealthSettingsMessage.CheckDeadlineOutsideLimits, outside);

        var result = Validate(new HealthOptions { CheckDeadline = deadline });

        Assert.Multiple(() =>
        {
            Assert.That(result.FailureMessage, Is.EqualTo(refusal));
            Assert.That(result.FailureMessage, Does.Contain("Health:CheckDeadline"));
        });
    }

    /// <summary>Periods just outside what the clock can make.</summary>
    private static IEnumerable<TimeSpan> PeriodsOutside() =>
    [
        TimeSpan.Zero,
        TimeSpan.FromSeconds(-1),
        TimeSpan.FromTicks(5_000),
        WaitLimits.Longest + TimeSpan.FromMilliseconds(1)
    ];

    /// <summary>Checks the options as the service would.</summary>
    private static ValidateOptionsResult Validate(HealthOptions options) =>
        new HealthOptionsValidator().Validate(Options.DefaultName, options);
}
