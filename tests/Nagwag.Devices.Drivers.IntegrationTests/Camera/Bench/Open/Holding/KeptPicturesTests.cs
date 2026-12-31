using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Drivers.Camera.Hardware.Feed;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Bench.Open.Holding;

/// <summary>Of a hold's many pictures only one a minute is kept, the newest there is then.</summary>
[Category("Integration")]
public sealed class KeptPicturesTests
{
    private string _folder = null!;

    /// <summary>An empty folder for them.</summary>
    [SetUp]
    public void MakeTheFolder() => _folder = Directory.CreateTempSubdirectory("kept-pictures-").FullName;

    /// <summary>Takes the folder away.</summary>
    [TearDown]
    public void RemoveTheFolder() => Directory.Delete(_folder, recursive: true);

    /// <summary>A second picture within the minute isn't kept, and the one after it is.</summary>
    [Test]
    public void OneAMinute_IsKept()
    {
        var clock = new FakeTimeProvider();
        var kept = new KeptPictures(_folder, clock);

        kept.KeepOneIfDue();
        Keep(kept, 1);
        clock.Advance(TimeSpan.FromSeconds(30));
        Keep(kept, 2);
        clock.Advance(TimeSpan.FromSeconds(30));
        Keep(kept, 3);

        var files = Directory.GetFiles(_folder).Order(StringComparer.Ordinal).ToArray();
        Assert.That(files.Select(Path.GetFileName), Is.EqualTo(new[] { "001.jpg", "002.jpg" }));
        Assert.That(files.Select(file => File.ReadAllBytes(file).Single()), Is.EqualTo(new byte[] { 1, 3 }));
    }

    /// <summary>Has a picture of this one byte come, and asks for one to be kept.</summary>
    private static void Keep(KeptPictures kept, byte picture)
    {
        kept.Notice(new FeedPicture([picture], SensorTimestamp: 0));
        kept.KeepOneIfDue();
    }
}
