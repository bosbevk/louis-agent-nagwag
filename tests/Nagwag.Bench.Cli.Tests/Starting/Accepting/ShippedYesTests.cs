using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Accepting;

namespace Nagwag.Bench.Cli.Tests.Starting.Accepting;

/// <summary>
/// An Eye gets a yes when its hash is the person's own or is on the release's list, and from nothing else.
/// </summary>
[TestFixture]
public sealed class ShippedYesTests
{
    private static readonly string Shipped = new('a', 64);
    private static readonly string Older = new('b', 64);
    private static readonly string Fixed = new('c', 64);
    private static readonly string Unshipped = new('d', 64);
    private static readonly string Stale = new('e', 64);
    private static readonly AcceptedEyes Accepted = new([Older, Shipped], [Fixed]);

    [Test]
    public async Task AShippedEye_GetsTheReleasesYes()
    {
        var (yes, laid) = await LayAsync(own: null, listed: Shipped);

        Assert.Multiple(() =>
        {
            Assert.That(yes, Is.EqualTo(new EyeYes(YesGiver.Releases, Shipped)));
            Assert.That(laid, Is.EqualTo(Shipped));
        });
    }

    [Test]
    public async Task AStaleOwnHash_DoesntShutOutAShippedEye()
    {
        var (yes, laid) = await LayAsync(Stale, Shipped);

        Assert.Multiple(() =>
        {
            Assert.That(yes, Is.EqualTo(new EyeYes(YesGiver.Releases, Shipped)));
            Assert.That(laid, Is.EqualTo(Shipped));
        });
    }

    [Test]
    public async Task AnOwnHash_LetsInAnEyeThatIsntShipped()
    {
        var own = $" {Unshipped.ToUpperInvariant()} ";

        var (yes, laid) = await LayAsync(own, Unshipped);

        Assert.Multiple(() =>
        {
            Assert.That(yes, Is.EqualTo(new EyeYes(YesGiver.Persons, Unshipped)));
            Assert.That(laid, Is.EqualTo(own), "theirs stands as they wrote it");
        });
    }

    [TestCase(null)]
    [TestCase("stale")]
    public async Task AnEyeNeitherHolds_GetsNoYesToItsOwnTools(string? own)
    {
        var (yes, laid) = await LayAsync(own is null ? null : Stale, Unshipped);

        Assert.Multiple(() =>
        {
            Assert.That(yes, Is.EqualTo(new EyeYes(YesGiver.Neither, Unshipped)));
            Assert.That(laid, Is.EqualTo(Older), "one that was shipped, which this Eye doesn't match");
        });
    }

    [TestCase("yes please")]
    [TestCase("abc123")]
    public async Task AnOwnValueThatIsNoHash_DoesntStopAShippedEye_AndIsNoted(string own)
    {
        var (yes, laid) = await LayAsync(own, Shipped);

        Assert.Multiple(() =>
        {
            Assert.That(yes, Is.EqualTo(new EyeYes(YesGiver.Releases, Shipped, OwnIsNoHash: true)));
            Assert.That(laid, Is.EqualTo(Shipped));
        });
    }

    [Test]
    public async Task TheOtherKindsList_NeverStandsIn()
    {
        var settings = new ConfigurationManager();

        var yes = await ShippedYes.LayAsync(settings, hasNoMotors: true, Accepted, Lists(Shipped));

        Assert.Multiple(() =>
        {
            Assert.That(yes.By, Is.EqualTo(YesGiver.Neither));
            Assert.That(settings[EyeTools.FixedHashSetting], Is.EqualTo(Fixed));
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task AnEyeThatCantBeAsked_IsHeldToTheirOwn_OrElseAShippedOne(bool hasItsOwn)
    {
        var (yes, laid) = await LayAsync(hasItsOwn ? Stale : null, listed: null);

        Assert.Multiple(() =>
        {
            Assert.That(yes.By, Is.EqualTo(YesGiver.Unasked));
            Assert.That(laid, Is.EqualTo(hasItsOwn ? Stale : Older));
        });
    }

    [Test]
    public async Task WithNoList_NothingIsLaid_AndTheEyeIsntAsked()
    {
        var settings = new ConfigurationManager();
        var asked = false;

        var yes = await ShippedYes.LayAsync(settings, hasNoMotors: false, AcceptedEyes.None, () =>
        {
            asked = true;
            return Task.FromResult<string?>(Shipped);
        });

        Assert.Multiple(() =>
        {
            Assert.That(yes.By, Is.EqualTo(YesGiver.Unasked));
            Assert.That(asked, Is.False);
            Assert.That(settings[EyeTools.MovingHashSetting], Is.Null);
        });
    }

    /// <summary>
    /// Lays the yes for an Eye with motors, with this in the person's own setting, and gives what is in it after.
    /// </summary>
    private static async Task<(EyeYes Yes, string? Laid)> LayAsync(string? own, string? listed)
    {
        var settings = new ConfigurationManager();
        settings[EyeTools.MovingHashSetting] = own;

        var yes = await ShippedYes.LayAsync(settings, hasNoMotors: false, Accepted, Lists(listed));

        return (yes, settings[EyeTools.MovingHashSetting]);
    }

    /// <summary>An Eye whose tools come to this hash.</summary>
    private static Func<Task<string?>> Lists(string? hash) => () => Task.FromResult(hash);
}
