using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Packs.Watch.Movements;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections;

/// <summary>
/// The numbers of a photo that opens by itself, as a person sets them: each reaches the chat's limits when it is in its
/// range, and stops the start by its name when it isn't.
/// </summary>
public sealed class EventPhotosOptionsTests
{
    /// <summary>Each setting fills its own limit, and those that are no setting stay as they are.</summary>
    [Test]
    public void EachSetting_FillsItsOwnLimit()
    {
        var limits = ChatLimits.ReadFrom(Set(("Between", "00:02:00"), ("LookEvery", "00:00:02"),
            ("LookFor", "00:00:04"))).EventPhotos;

        var expected = EventPhotoLimits.Default with
        {
            Between = TimeSpan.FromMinutes(2),
            LookEvery = TimeSpan.FromSeconds(2),
            LookFor = TimeSpan.FromSeconds(4)
        };
        Assert.That(limits, Is.EqualTo(expected));
    }

    /// <summary>Both ends of a range start the chat, and one step past either stops it, by name and range.</summary>
    [TestCase("Between", "00:00:30", "00:10:00", "00:00:29", "00:10:01")]
    [TestCase("LookEvery", "00:00:00.5000000", "00:00:02", "00:00:00.4", "00:00:03")]
    [TestCase("LookFor", "00:00:02", "00:00:10", "00:00:01", "00:00:11")]
    public void ARange_TakesItsEnds_AndNothingPastThem(string name, string least, string most, string under,
        string over)
    {
        var refused = $"EventPhotos:{name} is outside its range: it may be from {least} to {most}. " +
                      "Mend it, or take it away, wherever you set it.";

        Assert.Multiple(() =>
        {
            Assert.That(() => ChatLimits.ReadFrom(Set((name, least))), Throws.Nothing);
            Assert.That(() => ChatLimits.ReadFrom(Set((name, most))), Throws.Nothing);
            Assert.That(RefusalOf(Set((name, under))), Is.EqualTo(refused));
            Assert.That(RefusalOf(Set((name, over))), Is.EqualTo(refused));
        });
    }

    /// <summary>A number that is no setting is refused by name, so nobody believes they changed it.</summary>
    [Test]
    public void ALimitThatIsNoSetting_IsRefused() => Assert.That(RefusalOf(Set(("Time", "00:00:20"))),
        Is.EqualTo("No setting takes EventPhotos:Time. Take it away, wherever you set it."));

    /// <summary>The words these settings are refused with.</summary>
    private static string RefusalOf(IConfiguration settings) =>
        Assert.Throws<DamagedSettingsException>(() => ChatLimits.ReadFrom(settings))!.Message;

    /// <summary>These settings of the group, and no others.</summary>
    private static IConfiguration Set(params (string Name, string Value)[] settings) => new ConfigurationBuilder()
        .AddInMemoryCollection(settings.ToDictionary(set => $"EventPhotos:{set.Name}", string? (set) => set.Value))
        .Build();
}
