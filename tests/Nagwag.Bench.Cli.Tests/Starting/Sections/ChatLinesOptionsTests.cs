using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Packs.Watch.Telling;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections;

/// <summary>
/// How often the chat speaks first, as a person sets it: each number reaches the chat's limits when it is in its range,
/// and stops the start by its name when it isn't.
/// </summary>
public sealed class ChatLinesOptionsTests
{
    /// <summary>Each setting fills its own limit, and the two that are no setting stay as they are.</summary>
    [Test]
    public void EachSetting_FillsItsOwnLimit()
    {
        var limits = ChatLimits.ReadFrom(Set(("InHand", "5"), ("LineGap", "00:00:20"), ("GatherAfter", "00:02:00"),
            ("SameAgainAfter", "00:30:00"))).Lines;

        var expected = new LineLimits(Stock: 5, LineGap: TimeSpan.FromSeconds(20), Refill: TimeSpan.FromMinutes(10),
            FreshAfter: TimeSpan.FromMinutes(10), GatherAfter: TimeSpan.FromMinutes(2), Hour: TimeSpan.FromMinutes(30));
        Assert.That(limits, Is.EqualTo(expected));
    }

    /// <summary>Both ends of a range start the chat, and one step past either stops it, by name and range.</summary>
    [TestCase("InHand", "1", "30", "0", "31")]
    [TestCase("LineGap", "00:00:05", "00:01:00", "00:00:04", "00:01:01")]
    [TestCase("GatherAfter", "00:01:00", "00:10:00", "00:00:59", "00:10:01")]
    [TestCase("SameAgainAfter", "00:10:00", "01:00:00", "00:09:59", "01:00:01")]
    public void ARange_TakesItsEnds_AndNothingPastThem(string name, string least, string most, string under,
        string over)
    {
        var refused = $"ChatLines:{name} is outside its range: it may be from {least} to {most}. " +
                      "Mend it, or take it away, wherever you set it.";

        Assert.Multiple(() =>
        {
            Assert.That(() => ChatLimits.ReadFrom(Set((name, least))), Throws.Nothing);
            Assert.That(() => ChatLimits.ReadFrom(Set((name, most))), Throws.Nothing);
            Assert.That(RefusalOf(Set((name, under))), Is.EqualTo(refused));
            Assert.That(RefusalOf(Set((name, over))), Is.EqualTo(refused));
        });
    }

    /// <summary>The words these settings are refused with.</summary>
    private static string RefusalOf(IConfiguration settings) =>
        Assert.Throws<DamagedSettingsException>(() => ChatLimits.ReadFrom(settings))!.Message;

    /// <summary>These settings of the group, and no others.</summary>
    private static IConfiguration Set(params (string Name, string Value)[] settings) => new ConfigurationBuilder()
        .AddInMemoryCollection(settings.ToDictionary(set => $"ChatLines:{set.Name}", string? (set) => set.Value))
        .Build();
}
