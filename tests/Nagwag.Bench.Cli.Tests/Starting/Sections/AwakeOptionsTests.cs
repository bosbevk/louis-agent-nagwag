using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Packs.Watch.Movements.Looking;
using Nagwag.Packs.Watch.Movements.Waking;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections;

/// <summary>
/// The numbers of the AI that is woken, as a person sets them: each reaches the chat's limits in its range, and stops
/// the start by its name past it.
/// </summary>
public sealed class AwakeOptionsTests
{
    /// <summary>Each setting fills its own limit, and with none of them every limit is its default.</summary>
    [Test]
    public void EachSetting_FillsItsOwnLimit()
    {
        var limits = ChatLimits.ReadFrom(Set(("TurnsAnHour", "10"), ("KeptForNewVisits", "2"),
            ("LookAgainAfter", "00:03:00"), ("ThenEvery", "00:06:00"), ("VisitOverAfter", "00:09:00"),
            ("WaitForPerson", "00:04:00"), ("TurnTime", "00:00:50"), ("ToolCalls", "5"), ("TurnDollars", "0.01"),
            ("AnswerLetters", "200"), ("PhotosKept", "40"), ("PhotoBytes", "67108864"))).Waking;

        var expected = new WakeLimits(new LookLimits(10, 2), TimeSpan.FromMinutes(3), TimeSpan.FromMinutes(6),
            TimeSpan.FromMinutes(9), TimeSpan.FromMinutes(4), TimeSpan.FromSeconds(50), 5, 0.01m, 200, 40, 67108864);
        Assert.Multiple(() =>
        {
            Assert.That(limits, Is.EqualTo(expected));
            Assert.That(ChatLimits.ReadFrom(Set()).Waking, Is.EqualTo(WakeLimits.Default));
        });
    }

    /// <summary>No setting lets it be woken, call, spend, say or keep more than the limits in code.</summary>
    [TestCase("TurnsAnHour", "13")]
    [TestCase("ToolCalls", "7")]
    [TestCase("TurnDollars", "0.03")]
    [TestCase("AnswerLetters", "241")]
    [TestCase("PhotosKept", "201")]
    [TestCase("PhotoBytes", "536870913")]
    [TestCase("KeptForNewVisits", "-1")]
    [TestCase("TurnTime", "01:00:00")]
    public void PastItsRange_ItStopsTheStart_ByName(string name, string value) =>
        Assert.That(Assert.Throws<DamagedSettingsException>(() => ChatLimits.ReadFrom(Set((name, value))))!.Message,
            Does.StartWith($"Awake:{name} is outside its range"));

    /// <summary>These settings of the group, and no others.</summary>
    private static IConfiguration Set(params (string Name, string Value)[] settings) => new ConfigurationBuilder()
        .AddInMemoryCollection(settings.ToDictionary(set => $"Awake:{set.Name}", string? (set) => set.Value))
        .Build();
}
