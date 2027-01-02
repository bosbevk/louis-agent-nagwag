using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Kept.Reading;

namespace Nagwag.Devices.Contract.Tests.Kept.Reading;

/// <summary>
/// A watch's photos are read at one address and no other: from the first, or after one number, on this device alone.
/// </summary>
public sealed class KeptAddressTests
{
    private const string Name = "0f8fad5b-d9cb-469f-a165-70867728950e";
    private static readonly KeptAddress Address = new("gate-camera");

    /// <summary>The address with no number is that of all photos.</summary>
    [Test]
    public void WithoutANumber_ItReadsFromTheFirst()
    {
        var isRead = Address.TryRead("nagwag://camera/gate-camera/watch", out var after);

        Assert.That((isRead, after), Is.EqualTo((true, (KeptNumber?)null)));
        Assert.That(Address.WriteAfter(null), Is.EqualTo("nagwag://camera/gate-camera/watch"));
    }

    /// <summary>The address with a number is written and read back as that number.</summary>
    [Test]
    public void WithANumber_ItReadsAfterThat()
    {
        const string written = $"nagwag://camera/gate-camera/watch/{Name}/42";

        var isRead = Address.TryRead(written, out var after);

        Assert.That(isRead, Is.True);
        Assert.That((after!.Start.ToString(), after.Place), Is.EqualTo((Name, 42L)));
        Assert.That(Address.WriteAfter(after), Is.EqualTo(written));
    }

    /// <summary>
    /// Another device, another case, half a number, a place that is none or written otherwise, and anything before or
    /// behind it are no address.
    /// </summary>
    [TestCase("nagwag://camera/other-camera/watch")]
    [TestCase("nagwag://camera/gate-camera/WATCH")]
    [TestCase("nagwag://camera/gate-camera/watch/")]
    [TestCase($"nagwag://camera/gate-camera/watch/{Name}")]
    [TestCase($"nagwag://camera/gate-camera/watch/{Name}/")]
    [TestCase($"nagwag://camera/gate-camera/watch/{Name}/0")]
    [TestCase($"nagwag://camera/gate-camera/watch/{Name}/-1")]
    [TestCase($"nagwag://camera/gate-camera/watch/{Name}/042")]
    [TestCase($"nagwag://camera/gate-camera/watch/{Name}/42/")]
    [TestCase($"nagwag://camera/gate-camera/watch/{Name}/42?x=1")]
    [TestCase($"nagwag://camera/gate-camera/watch/{Name}/99999999999999999999")]
    [TestCase($"nagwag://camera/gate-camera/watch#{Name}/42")]
    [TestCase($"nagwag://camera/other-camera/watch/{Name}/42")]
    [TestCase("nagwag://camera/gate-camera/watch/0F8FAD5B-D9CB-469F-A165-70867728950E/42")]
    [TestCase("nagwag://camera/gate-camera/watch/00000000-0000-0000-0000-000000000000/42")]
    [TestCase($"{Name}/42")]
    [TestCase("")]
    public void AnythingElse_IsNoAddress(string uri)
    {
        var isRead = Address.TryRead(uri, out var after);

        Assert.That((isRead, after), Is.EqualTo((false, (KeptNumber?)null)));
    }

    /// <summary>One template says both addresses, and one photo's name beside its facts is none of them.</summary>
    [Test]
    public void TheTemplate_AndAPhotosName_AreWrittenSo()
    {
        Address.TryRead($"nagwag://camera/gate-camera/watch/{Name}/7", out var seventh);

        Assert.That(Address.Template, Is.EqualTo("nagwag://camera/gate-camera/watch{/start,place}"));
        Assert.That(Address.WriteNameOf(seventh!), Is.EqualTo($"nagwag://camera/gate-camera/watch#{Name}/7"));
    }
}
