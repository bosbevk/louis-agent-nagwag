using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Accepting;

namespace Nagwag.Bench.Cli.Tests.Starting.Accepting;

/// <summary>The release's yes to an Eye, when it is given and when a person's own stands instead.</summary>
[TestFixture]
public sealed class ShippedYesTests
{
    private static readonly AcceptedEyes Accepted = new(["moving-old", "moving"], ["fixed"]);

    [TestCase(false, "moving")]
    [TestCase(true, "fixed")]
    public async Task AShippedEye_GetsItsOwnKindsHash(bool hasNoMotors, string listed)
    {
        var settings = new ConfigurationManager();

        var unknown = await ShippedYes.LayAsync(settings, hasNoMotors, Accepted, Lists(listed));

        Assert.Multiple(() =>
        {
            Assert.That(unknown, Is.Null);
            Assert.That(settings[EyeTools.HashSettingFor(hasNoMotors)], Is.EqualTo(listed));
        });
    }

    [Test]
    public async Task AnUnknownEye_GetsNoYesToItsOwnTools_AndIsNamed()
    {
        var settings = new ConfigurationManager();

        var unknown = await ShippedYes.LayAsync(settings, hasNoMotors: false, Accepted, Lists("somebody-elses"));

        Assert.Multiple(() =>
        {
            Assert.That(unknown, Is.EqualTo("somebody-elses"));
            Assert.That(settings[EyeTools.MovingHashSetting], Is.EqualTo("moving-old"), "one that was shipped");
        });
    }

    [Test]
    public async Task TheOtherKindsHash_NeverStandsIn()
    {
        var settings = new ConfigurationManager();

        var unknown = await ShippedYes.LayAsync(settings, hasNoMotors: true, Accepted, Lists("moving"));

        Assert.That(unknown, Is.EqualTo("moving"));
    }

    [Test]
    public async Task APersonsOwnYes_Stands_AndTheEyeIsntAsked()
    {
        var settings = new ConfigurationManager();
        settings[EyeTools.MovingHashSetting] = "their-own";
        var asked = false;

        var unknown = await ShippedYes.LayAsync(settings, hasNoMotors: false, Accepted, () =>
        {
            asked = true;
            return Task.FromResult<string?>("moving");
        });

        Assert.Multiple(() =>
        {
            Assert.That(unknown, Is.Null);
            Assert.That(asked, Is.False);
            Assert.That(settings[EyeTools.MovingHashSetting], Is.EqualTo("their-own"));
        });
    }

    [Test]
    public async Task AnEyeThatCantBeAsked_IsStillHeldToAShippedHash()
    {
        var settings = new ConfigurationManager();

        var unknown = await ShippedYes.LayAsync(settings, hasNoMotors: false, Accepted, Lists(null));

        Assert.Multiple(() =>
        {
            Assert.That(unknown, Is.Null);
            Assert.That(settings[EyeTools.MovingHashSetting], Is.EqualTo("moving-old"));
        });
    }

    [Test]
    public async Task WithNoList_NothingIsLaid()
    {
        var settings = new ConfigurationManager();

        var unknown = await ShippedYes.LayAsync(settings, hasNoMotors: false, AcceptedEyes.None, Lists("moving"));

        Assert.Multiple(() =>
        {
            Assert.That(unknown, Is.Null);
            Assert.That(settings[EyeTools.MovingHashSetting], Is.Null);
        });
    }

    /// <summary>An Eye whose tools come to this hash.</summary>
    private static Func<Task<string?>> Lists(string? hash) => () => Task.FromResult(hash);
}
