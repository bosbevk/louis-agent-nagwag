using LouisAgent.Core.Mcp;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting;

/// <summary>Which tools the framework is given for each kind of Eye, and whose yes to them.</summary>
public sealed class EyeToolsTests
{
    /// <summary>Where the framework reads the person's yes.</summary>
    private const string FrameworksHash = "McpServers:Servers:eye:Hash";

    /// <summary>Stands in for the yes to an Eye with motors.</summary>
    private const string MovingYes = "yes-to-the-moving-one";

    /// <summary>Stands in for the yes to an Eye without motors.</summary>
    private const string FixedYes = "yes-to-the-fixed-one";

    /// <summary>
    /// The tools of an Eye with motors, in the order the model gets them: another order may be another request.
    /// </summary>
    private static readonly string[] WithTurns =
    [
        "audio_speak", "camera_capture_frame", "camera_set_pan", "camera_set_tilt", "motion_get_presence",
        "thermal_get_hotspots"
    ];

    /// <summary>The tools of an Eye without motors.</summary>
    private static readonly string[] WithoutTurns =
        ["audio_speak", "camera_capture_frame", "motion_get_presence", "thermal_get_hotspots"];

    /// <summary>An Eye with motors gets every tool, in the one order, on the yes the framework reads itself.</summary>
    [Test]
    public void AnEyeWithMotors_GetsEveryTool_InOrder_OnItsOwnYes()
    {
        var eye = LayOverCommitted(hasNoMotors: false,
            (FrameworksHash, MovingYes), (EyeTools.FixedHashSetting, FixedYes));

        Assert.Multiple(() =>
        {
            Assert.That(eye.Tools, Is.EqualTo(WithTurns));
            Assert.That(eye.Hash, Is.EqualTo(MovingYes));
        });
    }

    /// <summary>An Eye without motors gets the tools without the turns, on a yes of its own.</summary>
    [Test]
    public void AnEyeWithoutMotors_GetsNoTurn_OnItsOwnYes()
    {
        var eye = LayOverCommitted(hasNoMotors: true,
            (FrameworksHash, MovingYes), (EyeTools.FixedHashSetting, FixedYes));

        Assert.Multiple(() =>
        {
            Assert.That(eye.Tools, Is.EqualTo(WithoutTurns));
            Assert.That(eye.Hash, Is.EqualTo(FixedYes));
        });
    }

    /// <summary>With no yes to its own kind an Eye has none, whatever the person said to the other.</summary>
    [Test]
    public void TheOtherKindsYes_IsNeverUsed()
    {
        var withoutMotors = LayOverCommitted(hasNoMotors: true, (FrameworksHash, MovingYes));
        var withMotors = LayOverCommitted(hasNoMotors: false, (EyeTools.FixedHashSetting, FixedYes));

        Assert.Multiple(() =>
        {
            Assert.That(withoutMotors.Hash, Is.Null.Or.Empty);
            Assert.That(withMotors.Hash, Is.Null.Or.Empty);
        });
    }

    /// <summary>A name in both lists stays twice, so the framework refuses it and it is never quietly mended.</summary>
    [Test]
    public void ANameInBothLists_StaysTwice()
    {
        var settings = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["McpServers:Servers:eye:Tools:0"] = "camera_set_pan",
                ["EyeWithMotors:Tools:0"] = "camera_set_pan"
            })
            .Build();

        Assert.That(EyeTools.FindNames(settings, hasNoMotors: false),
            Is.EqualTo(new[] { "camera_set_pan", "camera_set_pan" }));
    }

    /// <summary>
    /// Settings that name no Eye still name none afterwards, so the person is told that the Eye is missing.
    /// </summary>
    [Test]
    public void WithNoEyeInTheSettings_NothingIsLaidOver([Values] bool hasNoMotors)
    {
        var settings = new ConfigurationManager();
        var turnsAlone = new Dictionary<string, string?> { ["EyeWithMotors:Tools:0"] = "camera_set_pan" };
        settings.AddInMemoryCollection(turnsAlone);

        EyeTools.LayOver(settings, hasNoMotors);

        Assert.That(settings.GetSection(McpServersOptions.Section).Exists(), Is.False);
    }

    /// <summary>
    /// The server the framework reads, once this kind's tools are laid over the committed file and these.
    /// </summary>
    private static McpServerOptions LayOverCommitted(bool hasNoMotors, params (string Setting, string Value)[] persons)
    {
        var settings = new ConfigurationManager();
        settings.AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"));
        // Every part, so these cases are about the kinds of Eye alone.
        settings.AddInMemoryCollection(EyeParts.EveryPartSettings);
        settings.AddInMemoryCollection(persons.ToDictionary(set => set.Setting, string? (set) => set.Value));

        EyeTools.LayOver(settings, hasNoMotors);

        return settings.GetSection(McpServersOptions.KeyOf(BenchComposition.Eye)).Get<McpServerOptions>()!;
    }
}
