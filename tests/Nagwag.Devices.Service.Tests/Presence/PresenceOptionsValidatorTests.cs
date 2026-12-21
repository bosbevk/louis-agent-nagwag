using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Messages.PresenceSettings;
using Nagwag.Devices.Service.Messages.PresenceSettings.Holes;
using Nagwag.Devices.Service.Presence;
using Nagwag.Devices.Service.Settings;

namespace Nagwag.Devices.Service.Tests.Presence;

/// <summary>
/// The presence read's deadline passes only as a wait the device's clock can make, and a refusal names the setting,
/// its value and the waits allowed.
/// </summary>
public class PresenceOptionsValidatorTests
{
    /// <summary>The settings' default passes.</summary>
    [Test]
    public void TheDefault_Passes() =>
        Assert.That(Validate(new PresenceOptions()).Succeeded, Is.True);

    /// <summary>A deadline at the shortest wait the clock makes, or at the longest, passes.</summary>
    [Test]
    public void ADeadlineAtTheClocksEnds_Passes() =>
        Assert.Multiple(() =>
        {
            Assert.That(Validate(new PresenceOptions { ReadDeadline = WaitLimits.Shortest }).Succeeded, Is.True);
            Assert.That(Validate(new PresenceOptions { ReadDeadline = WaitLimits.Longest }).Succeeded, Is.True);
        });

    /// <summary>
    /// A deadline the clock can't make, nothing, below nothing, half a millisecond or a millisecond past the longest,
    /// is refused, naming the setting, the deadline and the range.
    /// </summary>
    [TestCaseSource(nameof(DeadlinesOutside))]
    public void ADeadlineTheClockCantMake_IsRefused_NamingIt(TimeSpan deadline)
    {
        var outside = new ReadDeadlineOutsideLimitsHoles(deadline, WaitLimits.Shortest, WaitLimits.Longest);
        var refusal = MessageText.Format(PresenceSettingsMessage.ReadDeadlineOutsideLimits, outside);

        var result = Validate(new PresenceOptions { ReadDeadline = deadline });

        Assert.Multiple(() =>
        {
            Assert.That(result.FailureMessage, Is.EqualTo(refusal));
            Assert.That(result.FailureMessage, Does.Contain("Presence:ReadDeadline"));
        });
    }

    /// <summary>Deadlines just outside what the clock can make.</summary>
    private static IEnumerable<TimeSpan> DeadlinesOutside() =>
    [
        TimeSpan.Zero,
        TimeSpan.FromSeconds(-1),
        TimeSpan.FromTicks(5_000),
        WaitLimits.Longest + TimeSpan.FromMilliseconds(1)
    ];

    /// <summary>Checks the options as the service would.</summary>
    private static ValidateOptionsResult Validate(PresenceOptions options) =>
        new PresenceOptionsValidator().Validate(Options.DefaultName, options);
}
