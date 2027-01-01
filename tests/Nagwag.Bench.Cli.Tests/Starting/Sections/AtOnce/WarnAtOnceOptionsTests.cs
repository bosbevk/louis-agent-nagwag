using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Packs.Watch.Movements.Story.Room.AtOnce;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections.AtOnce;

/// <summary>What the chat warns of at once, as a person sets it.</summary>
public sealed class WarnAtOnceOptionsTests
{
    /// <summary>Each switch and number reaches the watch, and with none of them the whole list is on.</summary>
    [Test]
    public void EachSetting_ReachesTheWatch()
    {
        var expected = new AtOnceList
        {
            Weapon = false,
            GettingIn = false,
            Climbing = false,
            CoveredFaceAtNight = false,
            StayingLong = false,
            StaysLongAfter = TimeSpan.FromMinutes(5),
            NightFrom = TimeSpan.FromHours(20),
            NightUntil = TimeSpan.FromHours(5)
        };

        var list = Read(("Weapon", "false"), ("GettingIn", "false"), ("Climbing", "false"),
            ("CoveredFaceAtNight", "false"), ("StayingLong", "false"), ("StaysLongAfter", "00:05:00"),
            ("NightFrom", "20:00:00"), ("NightUntil", "05:00:00"));

        Assert.That(list, Is.EqualTo(expected));
        Assert.That(Read(), Is.EqualTo(AtOnceList.Default));
    }

    /// <summary>A number outside its range, or a switch that is no switch, stops the start by its name.</summary>
    [TestCase("StaysLongAfter", "00:00:59")]
    [TestCase("NightFrom", "11:59:00")]
    [TestCase("NightUntil", "12:00:01")]
    [TestCase("Weapon", "maybe")]
    public void WhatCannotBe_StopsTheStart(string name, string value) => Assert.That(() => Read((name, value)),
        Throws.TypeOf<DamagedSettingsException>().With.Message.Contains($"WarnAtOnce:{name}"));

    private static AtOnceList Read(params (string Name, string Value)[] settings) =>
        ChatLimits.ReadFrom(new ConfigurationBuilder()
            .AddInMemoryCollection(settings.ToDictionary(set => $"WarnAtOnce:{set.Name}", string? (set) => set.Value))
            .Build()).Waking.AtOnce;
}
