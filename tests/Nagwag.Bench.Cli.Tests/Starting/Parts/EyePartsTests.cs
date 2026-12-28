using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Parts;

/// <summary>What the settings say an Eye has, and which of its tools that leaves the AI.</summary>
public sealed class EyePartsTests
{
    /// <summary>Every tool of an Eye with motors, in the order the model gets them.</summary>
    private static readonly string[] Every =
    [
        "audio_speak", "camera_capture_frame", "camera_set_pan", "camera_set_tilt", "motion_get_presence",
        "thermal_get_hotspots"
    ];

    /// <summary>The committed Eye has its two sensors, and neither a heat camera nor a speaker.</summary>
    [Test]
    public void TheCommittedEye_HasItsTwoSensors_AndNoHeatCameraOrSpeaker() =>
        Assert.That(EyeParts.ReadFrom(Read()).Missing, Is.EqualTo(new[] { EyePart.HeatCamera, EyePart.Speaker }));

    /// <summary>A part that isn't there takes its own tool out, and the rest keep their places.</summary>
    [TestCase("", "")]
    [TestCase("HeatCamera", "thermal_get_hotspots")]
    [TestCase("Speaker", "audio_speak")]
    [TestCase("MotionSensor", "")]
    [TestCase("Radar", "")]
    [TestCase("MotionSensor Radar", "motion_get_presence")]
    public void APartThatIsntThere_TakesItsToolOut(string missing, string gone)
    {
        var settings = Read(Enum.GetValues<EyePart>()
            .Select(part => (EyeParts.SettingOf(part), missing.Contains(part.ToString()) ? "false" : "true"))
            .ToArray());

        var names = EyeTools.FindNames(settings, hasNoMotors: false, EyeParts.ReadFrom(settings));

        Assert.That(names, Is.EqualTo(Every.Where(name => name != gone)));
    }

    /// <summary>Asked for with no parts the list is the whole one, whatever a person's own settings say.</summary>
    [Test]
    public void WithNoPartsGiven_TheListIsTheWholeOne() =>
        Assert.That(EyeTools.FindNames(Read(("EyeParts:Speaker", "false")), hasNoMotors: false), Is.EqualTo(Every));

    /// <summary>What the framework reads is the list without the tools of what isn't there.</summary>
    [Test]
    public void WhatTheFrameworkReads_HoldsNoToolOfAPartThatIsntThere()
    {
        var settings = new ConfigurationManager();
        settings.AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"));
        settings.AddInMemoryCollection(new Dictionary<string, string?> { ["EyeParts:Speaker"] = "true" });

        EyeTools.LayOver(settings, hasNoMotors: true);

        var eye = settings.GetSection(McpServersOptions.KeyOf(BenchComposition.Eye)).Get<McpServerOptions>()!;
        Assert.That(eye.Tools,
            Is.EqualTo(new[] { "audio_speak", "camera_capture_frame", "motion_get_presence" }));
    }

    /// <summary>
    /// A part nobody has, a word that is neither yes nor no, a blank and a null stop the start. The words name the
    /// setting and never what stands in it.
    /// </summary>
    [TestCase("""{ "EyeParts": { "Motors": true } }""", "EyeParts:Motors")]
    [TestCase("""{ "EyeParts": { "Radar": "perhaps" } }""", "EyeParts:Radar")]
    [TestCase("""{ "EyeParts": { "Radar": "" } }""", "EyeParts:Radar")]
    [TestCase("""{ "EyeParts": { "Radar": null } }""", "EyeParts:Radar")]
    [TestCase("""{ "EyeParts": { "Radar": { "on": "perhaps" } } }""", "EyeParts:Radar")]
    [TestCase("""{ "EyeParts": "perhaps" }""", "EyeParts")]
    public void AnUnknownName_StopsTheStart_AndIsNamed(string written, string named)
    {
        using var file = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(written));
        var settings = new ConfigurationBuilder().AddJsonStream(file).Build();

        var stopped = Assert.Throws<DamagedSettingsException>(() => EyeParts.ReadFrom(settings))!;

        Assert.Multiple(() =>
        {
            Assert.That(stopped.Message, Does.Contain(named));
            Assert.That(stopped.Message, Does.Not.Contain("perhaps"));
        });
    }

    /// <summary>A part nobody wrote of is there, as every part was before this section.</summary>
    [Test]
    public void APartNobodyWroteOf_IsThere() =>
        Assert.That(EyeParts.ReadFrom(new ConfigurationBuilder().Build()).Missing, Is.Empty);

    /// <summary>The committed settings, with these of a person's over them.</summary>
    private static IConfiguration Read(params (string Setting, string Value)[] persons) =>
        new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .AddInMemoryCollection(persons.ToDictionary(set => set.Setting, string? (set) => set.Value))
            .Build();
}
