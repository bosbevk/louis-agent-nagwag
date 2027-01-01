using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Sections.Keeping;

namespace Nagwag.Bench.Cli.Tests.Starting.Sections.Keeping;

/// <summary>Where the watch's photos are kept and how much of them, as a person sets it.</summary>
public sealed class KeptPhotosOptionsTests
{
    /// <summary>With nothing set they go under the person's own folder. A folder they set is taken as it is.</summary>
    [Test]
    public void TheFolder_IsThePersonsOwn_UnlessTheySetOne()
    {
        var usual = KeptPhotosOptions.ReadFrom(Set([]));
        var theirs = KeptPhotosOptions.ReadFrom(Set(new() { ["KeptPhotos:Folder"] = "/nights" }));

        Assert.That((usual.Days, usual.Gigabytes), Is.EqualTo((7, 20)));
        Assert.That(usual.FindFolder("me"),
            Is.EqualTo(Path.Combine("me", "Documents", "louis-agent Eye", "events")));
        Assert.That(theirs.FindFolder("me"), Is.EqualTo("/nights"));
    }

    /// <summary>A number outside its range stops the start by its name, so nothing is ever cleared by a slip.</summary>
    [TestCase("KeptPhotos:Days", "0")]
    [TestCase("KeptPhotos:Days", "366")]
    [TestCase("KeptPhotos:Gigabytes", "0")]
    [TestCase("KeptPhotos:Gigabytes", "2001")]
    public void PastItsRange_ItStopsTheStart_ByName(string setting, string written) =>
        Assert.That(Assert.Throws<DamagedSettingsException>(() =>
                KeptPhotosOptions.ReadFrom(Set(new() { [setting] = written })))!.Message,
            Does.StartWith($"{setting} is outside its range"));

    /// <summary>Everything is kept until somebody sets it otherwise, and another word stops the start.</summary>
    [Test]
    public void OnlyPeopleCarsAnimals_IsOff_UntilItIsSet()
    {
        const string setting = "KeptPhotos:OnlyPeopleCarsAnimals";

        Assert.That(KeptPhotosOptions.ReadFrom(Set([])).OnlyPeopleCarsAnimals, Is.False);
        Assert.That(KeptPhotosOptions.ReadFrom(Set(new() { [setting] = "true" })).OnlyPeopleCarsAnimals, Is.True);
        Assert.That(Assert.Throws<DamagedSettingsException>(() =>
            KeptPhotosOptions.ReadFrom(Set(new() { [setting] = "sometimes" })))!.Message, Does.Contain(setting));
    }

    private static IConfiguration Set(Dictionary<string, string?> settings) =>
        new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
}
