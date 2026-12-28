using System.Text;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting.Switches;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Switches;

/// <summary>Only the word true lets a photo open by itself. A word nobody can read is told apart from off.</summary>
public sealed class EventPhotoSwitchTests
{
    /// <summary>One left out, null or blank is off, and so is every other word.</summary>
    [TestCase("""{ "Pictures": { "OpenByThemselves": true } }""", true, true)]
    [TestCase("""{ "Pictures": { "OpenByThemselves": " True " } }""", true, true)]
    [TestCase("""{ "Pictures": { "OpenByThemselves": false } }""", false, true)]
    [TestCase("""{ "Pictures": { "GoToClaude": true } }""", false, true)]
    [TestCase("{ }", false, true)]
    [TestCase("""{ "Pictures": { "OpenByThemselves": null } }""", false, true)]
    [TestCase("""{ "Pictures": { "OpenByThemselves": "  " } }""", false, true)]
    [TestCase("""{ "Pictures": { "OpenByThemselves": "on" } }""", false, false)]
    [TestCase("""{ "Pictures": { "OpenByThemselves": 1 } }""", false, false)]
    [TestCase("""{ "Pictures": { "OpenByThemselves": "yes" } }""", false, false)]
    public void OnlyTheWordTrue_TurnsItOn(string file, bool isOn, bool isReadable)
    {
        using var json = new MemoryStream(Encoding.UTF8.GetBytes(file));
        var settings = new ConfigurationBuilder().AddJsonStream(json).Build();

        Assert.That(EventPhotoSwitch.ReadFrom(settings), Is.EqualTo(new EventPhotoSwitch(isOn, isReadable)));
    }

    /// <summary>The program's own file holds it, and has it off.</summary>
    [Test]
    public void AsCommitted_ItIsOff()
    {
        var settings = new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json")).Build();

        Assert.That(settings[EventPhotoSwitch.Setting], Is.EqualTo("False"));
        Assert.That(EventPhotoSwitch.ReadFrom(settings), Is.EqualTo(new EventPhotoSwitch(false, true)));
    }
}
