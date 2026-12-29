using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Spotting;
using Nagwag.Spotter.RfDetr;
using Nagwag.Spotter.RfDetr.Faint;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Testing;

namespace Nagwag.Bench.Cli.Tests.Starting.Spotting;

/// <summary>
/// The spotter's settings: off as committed, never the model a person talks to, and anything it doesn't take stops the
/// start by the setting's name.
/// </summary>
public sealed class SpotterSettingsTests
{
    /// <summary>As committed it is off, and what stands there is what the code takes without it.</summary>
    [Test]
    public void AsCommitted_ItIsOff()
    {
        var settings = Settings();

        Assert.Multiple(() =>
        {
            Assert.That(SpotterOptions.ReadFrom(settings), Is.EqualTo(new SpotterOptions
            {
                LookTime = TimeSpan.FromSeconds(2)
            }));
            Assert.That(ModelSpottingOptions.ReadFrom(settings, "spotter").BoxScore, Is.EqualTo(0.3));
            Assert.That(() => ModelSpottingOptions.RequireReadable(settings), Throws.Nothing);
        });
    }

    /// <summary>Whoever picks it for the chat reads what it is for and which setting to mend.</summary>
    [Test]
    public void ASpotterCantBeTheChat()
    {
        const string said = "RF-DETR finds people in photos, and can't talk. Choose another model in Llm:Profile.";
        var settings = Settings(("Llm:Profile", "spotter"));

        Assert.Multiple(() =>
        {
            Assert.That(BenchComposition.FindWhyNoModel(settings), Is.EqualTo(said));
            // The evals ask this one alone, for the agent they play and for their judge.
            Assert.That(BenchComposition.FindWhyItCantTalk(settings), Is.EqualTo(said));
        });
    }

    /// <summary>Nobody is offered it as something to talk to.</summary>
    [Test]
    public void AnUnknownProvider_IsNotToldOfIt() =>
        Assert.That(BenchComposition.FindWhyNoModel(Settings(("Llm:Profiles:anthropic:Provider", "nobody"))),
            Is.EqualTo("This program can't talk to nobody. It can talk to anthropic, ollama, openai-compatible."));

    /// <summary>Switched on it needs a profile that spots, with no address and a time that is short.</summary>
    [TestCase("Spotter:Profile", "anthropic", "Spotter:Profile has to name a profile whose Provider is rf-detr.")]
    [TestCase("Spotter:Profile", "nobodys", "Spotter:Profile has to name a profile whose Provider is rf-detr.")]
    [TestCase("Llm:Profiles:spotter:Endpoint", "https://marker.invalid",
        "Llm:Profiles:spotter:Endpoint has to be blank")]
    [TestCase("Llm:Profiles:spotter:Timeout", "00:10:00",
        "Llm:Profiles:spotter:Timeout is outside its range: it may be from 00:00:01 to 00:00:10.")]
    public void SwitchedOn_ItsProfileHasToBeASpotters(string setting, string value, string says)
    {
        var on = Settings(("Spotter:On", "true"), (setting, value));

        Assert.That(Refusal(() => SpotterOptions.ReadFrom(on)), Does.StartWith(says).And.Not.Contain("marker"));
        Assert.That(() => SpotterOptions.ReadFrom(Settings((setting, value))), Throws.Nothing);
    }

    /// <summary>A word that is neither true nor false may be a no, so it stops the start, as a stray does.</summary>
    [TestCase("Spotter:On", "nee", "Spotter:On can't be read. It is true or false.")]
    [TestCase("Spotter:Onn", "true", "No setting takes Spotter:Onn.")]
    public void AWordNobodyCanRead_StopsTheStart(string setting, string value, string says) =>
        Assert.That(Refusal(() => SpotterOptions.ReadFrom(Settings((setting, value)))), Does.StartWith(says));

    /// <summary>Under the floor in code shadows would be people, whatever a person sets.</summary>
    [TestCase("BoxScore", "0.29", "is outside its range: it may be from 0.3 to 0.9.")]
    [TestCase("BoxScore", "NaN", "is outside its range")]
    [TestCase("FaintScore", "0.04", "is outside its range: it may be from 0.05 to 0.9.")]
    [TestCase("Threads", "0", "is outside its range: it may be from 1 to 32.")]
    [TestCase("Pieces", "some", "can't be read. It may be from by_pace to always_all.")]
    [TestCase("StartTime", "00:05:00", "is outside its range: it may be from 00:00:05 to 00:02:00.")]
    [TestCase("CutEdge", "0.02", "is outside its range: it may be from 0 to 0.01.")]
    [TestCase("CutCovered", "0.4", "is outside its range: it may be from 0.5 to 1.")]
    [TestCase("SameAcrossRuns", "0.4", "is outside its range: it may be from 0.5 to 1.")]
    [TestCase("SameInOneRun", "0.7", "is outside its range: it may be from 0.8 to 1.")]
    [TestCase("SameAsPerson", "0.7", "is outside its range: it may be from 0.8 to 1.")]
    [TestCase("SameSpot", "0.7", "is outside its range: it may be from 0.8 to 1.")]
    [TestCase("ForgottenAfter", "00:11:00", "is outside its range: it may be from 00:01:00 to 00:10:00.")]
    [TestCase("MostSpots", "51", "is outside its range: it may be from 1 to 50.")]
    [TestCase("Folder", "spotter", "has to be a folder's whole path on this computer")]
    [TestCase("Boxes", "3", null)]
    public void ANumberItDoesntTake_IsRefused(string setting, string value, string? says)
    {
        var name = $"ModelSpotting:spotter:{setting}";

        Assert.That(Refusal(() => ModelSpottingOptions.RequireReadable(Settings((name, value)))),
            Does.StartWith(says is null ? $"No setting takes {name}." : $"{name} {says}"));
    }

    /// <summary>What calls for a look has to be fainter than what gets a box, or it would never call for one.</summary>
    [TestCase("0.5", "0.5")]
    [TestCase("0.5", "0.6")]
    public void ALowThresholdAboveTheHighOne_IsRefused(string box, string faint) =>
        Assert.That(Refusal(() => ModelSpottingOptions.RequireReadable(Settings(
            ("ModelSpotting:spotter:BoxScore", box), ("ModelSpotting:spotter:FaintScore", faint)))),
            Does.StartWith("ModelSpotting:spotter:FaintScore has to be lower than BoxScore"));

    /// <summary>A person's own numbers are read, and the threads never take more than half of this computer.</summary>
    [Test]
    public void APersonsOwnNumbers_AreRead()
    {
        var read = ModelSpottingOptions.ReadFrom(Settings(("ModelSpotting:spotter:Threads", "32"),
            ("ModelSpotting:spotter:BoxScore", "0.5"), ("ModelSpotting:spotter:Pieces", "always_all")), "spotter");

        Assert.That((read.Threads, read.BoxScore, read.Pieces), Is.EqualTo(
            (Math.Clamp(Environment.ProcessorCount / 2, 1, 32), 0.5, SpotterPieces.AlwaysAll)));
    }

    /// <summary>Every number a person set reaches the model, and as committed they are its own.</summary>
    [Test]
    public void EveryNumber_GoesToTheModel()
    {
        const string group = "ModelSpotting:spotter:";
        var set = ModelSpottingOptions.ReadFrom(Settings((group + "Threads", "1"), (group + "BoxScore", "0.6"),
            (group + "FaintScore", "0.2"), (group + "CutEdge", "0.005"), (group + "CutCovered", "0.6"),
            (group + "SameAcrossRuns", "0.7"), (group + "SameInOneRun", "0.85"), (group + "SameAsPerson", "0.9"),
            (group + "SameSpot", "0.95"), (group + "ForgottenAfter", "00:02:00"), (group + "MostSpots", "7")),
            "spotter");
        var committed = ModelSpottingOptions.ReadFrom(Settings((group + "Threads", "1")), "spotter");

        Assert.That(set.ToLimits(), Is.EqualTo(new RfDetrLimits(1, 0.6, 0.2,
            new JoinLimits(0.005, 0.6, 0.7, 0.85, 0.9), new StillLimits(0.95, TimeSpan.FromMinutes(2), 7))));
        Assert.That(committed.ToLimits(), Is.EqualTo(new RfDetrLimits(threads: 1)));
    }

    /// <summary>Blank is the program's own folder in the person's data, and what they set is taken as it is.</summary>
    [Test]
    public void TheFolder_IsTheirs_OrTheProgramsOwn()
    {
        var data = Path.GetTempPath();
        var theirs = Path.Combine(data, "theirs");

        Assert.Multiple(() =>
        {
            Assert.That(SpotterModel.FolderOf(new ModelSpottingOptions(), data),
                Is.EqualTo(Path.Combine(data, "louis-agent Eye", "spotter")));
            Assert.That(SpotterModel.FolderOf(new ModelSpottingOptions { Folder = theirs }, data),
                Is.EqualTo(theirs));
            // With no data folder there is no file either, and no path from wherever the program stands.
            Assert.That(() => SpotterModel.FolderOf(new ModelSpottingOptions(), null),
                Throws.TypeOf<PinnedFileException>());
        });
    }

    /// <summary>What the start says as it stops.</summary>
    private static string Refusal(Action read) =>
        Assert.Throws<DamagedSettingsException>(() => read())!.Message.ReplaceLineEndings(" ");

    /// <summary>The committed settings with these laid over them, and a key for the chat's model.</summary>
    private static IConfiguration Settings(params (string Key, string Value)[] own) => new ConfigurationBuilder()
        .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
        .AddInMemoryCollection(own.Select(setting => new KeyValuePair<string, string?>(setting.Key, setting.Value)))
        .AddInMemoryCollection([new KeyValuePair<string, string?>("Llm:Profiles:anthropic:ApiKey", "made-up")])
        .Build();
}
