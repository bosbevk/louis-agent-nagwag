using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Sections.Finding;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Stills.Fixed;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections.Finding;

/// <summary>What a person can set of the program that finds people on a photo.</summary>
public sealed class SpotterOptionsTests
{
    private static readonly string Somewhere = Path.Combine(Path.GetTempPath(), "finder");

    /// <summary>The committed file says what the code would do without it.</summary>
    [Test]
    public void TheCommittedFile_IsAtTheCodesDefaults()
    {
        var committed = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json")).Build();

        var options = SpotterOptions.ReadFrom(committed);

        Assert.That(options, Is.EqualTo(new SpotterOptions()));
        Assert.That(options.ToWatchLimits(), Is.EqualTo(SpotLimits.Default));
    }

    /// <summary>Each setting reaches what goes by it.</summary>
    [Test]
    public void WhatAPersonSets_ReachesTheFinderAndTheWatch()
    {
        var options = SpotterOptions.ReadFrom(Set(("Folder", Somewhere), ("Threads", "2"), ("BoxScore", "0.5"),
            ("LookWaits", "00:00:00"), ("CloseUps", "4"), ("AnimalStaysFor", "00:02:00"), ("AnimalPhotos", "5"),
            ("AnimalOverlap", "0.5"), ("AnimalForgottenAfter", "00:20:00")));

        Assert.That(options.FindFolder("elsewhere"), Is.EqualTo(Somewhere));
        Assert.That((options.ToFinderLimits().Threads, options.ToFinderLimits().BoxScore), Is.EqualTo((2, 0.5)));
        Assert.That((options.ToWatchLimits().LookWaits, options.ToWatchLimits().CloseUps),
            Is.EqualTo((TimeSpan.Zero, 4)));
        Assert.That(options.ToWatchLimits().FixedAnimals,
            Is.EqualTo(new FixedAnimalLimits(TimeSpan.FromMinutes(2), 5, 0.5, TimeSpan.FromMinutes(20))));
    }

    /// <summary>Left blank, its files lie beside the program's own folder, so one copy serves every version.</summary>
    [Test]
    public void ABlankFolder_IsTheOneBesideTheProgram()
    {
        var program = Path.Combine(Path.GetTempPath(), "eye", "program");

        Assert.That(new SpotterOptions().FindFolder(program),
            Is.EqualTo(Path.Combine(Path.GetTempPath(), "eye", "spotter")));
    }

    /// <summary>What it can't take stops the start by the setting's name, and never repeats what was written.</summary>
    [TestCase("Folder", "models/finder")]
    [TestCase("Threads", "0")]
    [TestCase("Card", "-1")]
    [TestCase("BoxScore", "0.29")]
    [TestCase("LongestLook", "00:00:06")]
    [TestCase("LookWaits", "00:00:02.5")]
    [TestCase("CloseUps", "5")]
    [TestCase("AnimalStaysFor", "00:00:59")]
    [TestCase("AnimalPhotos", "1")]
    [TestCase("AnimalOverlap", "0.95")]
    [TestCase("AnimalForgottenAfter", "00:00:30")]
    public void WhatItCantTake_IsRefusedByName(string name, string value) =>
        Assert.That(() => SpotterOptions.ReadFrom(Set((name, value))), Throws.InstanceOf<DamagedSettingsException>()
            .With.Message.Contains($"Spotter:{name}").And.Message.Not.Contains(value));

    private static IConfiguration Set(params (string Name, string Value)[] settings) => new ConfigurationBuilder()
        .AddInMemoryCollection(settings.ToDictionary(one => $"Spotter:{one.Name}", string? (one) => one.Value))
        .Build();
}
