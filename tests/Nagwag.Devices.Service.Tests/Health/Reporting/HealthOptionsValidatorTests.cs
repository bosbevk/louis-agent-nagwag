using Microsoft.Extensions.Options;
using Nagwag.Devices.Service.Health.Reporting;

namespace Nagwag.Devices.Service.Tests.Health.Reporting;

/// <summary>
/// The parts are checked every thirty seconds, or oftener when a person sets it so, and a check has five seconds and
/// no other time for now.
/// </summary>
public class HealthOptionsValidatorTests
{
    /// <summary>With no setting at all it is thirty seconds and five, as it always was, and both pass.</summary>
    [Test]
    public void TheDefaults_AreThirtySecondsAndFive()
    {
        var defaults = new HealthOptions();

        Assert.Multiple(() =>
        {
            Assert.That(defaults.RefreshPeriod, Is.EqualTo(TimeSpan.FromSeconds(30)));
            Assert.That(defaults.CheckDeadline, Is.EqualTo(TimeSpan.FromSeconds(5)));
            Assert.That(Validate(defaults).Succeeded, Is.True);
        });
    }

    /// <summary>With both numbers wrong, each is named in a refusal of its own.</summary>
    [Test]
    public void BothOutside_AreEachRefused()
    {
        var options = new HealthOptions
        {
            RefreshPeriod = TimeSpan.Zero,
            CheckDeadline = TimeSpan.FromSeconds(6)
        };

        Assert.That(Validate(options).Failures, Is.EqualTo(new[]
        {
            "Health:RefreshPeriod is outside its range: it may be from 00:00:05 to 00:00:30.",
            "Health:CheckDeadline is outside its range: for now it may only be 00:00:05."
        }));
    }

    /// <summary>
    /// A check that hangs has ended by the time the next is due, however often the parts are checked, so a second one
    /// is never asked while the first is still in time.
    /// </summary>
    [Test]
    public void ACheck_EndsBeforeTheNextIsDue() =>
        Assert.That(
            HealthOptions.CheckDeadlineRange.Most, Is.LessThanOrEqualTo(HealthOptions.RefreshPeriodRange.Least));

    /// <summary>Checks the options as the service would.</summary>
    private static ValidateOptionsResult Validate(HealthOptions options) =>
        new HealthOptionsValidator().Validate(Options.DefaultName, options);
}
