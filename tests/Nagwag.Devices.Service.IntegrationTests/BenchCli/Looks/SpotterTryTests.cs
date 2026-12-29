using LouisAgent.Core.Logging;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Looks;
using Nagwag.Bench.Checks.Spotting;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Spotting;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Pretend;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Testing;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Looks;

/// <summary>
/// The run that has the spotter look at each photo of a folder, with a pretend one under the chat's whole program. What
/// the real one finds, and how fast, is for a person to run and see. It opens no port.
/// </summary>
[Category("Integration")]
public sealed class SpotterTryTests
{
    private string _folder = "";

    /// <summary>Two photos in a folder outside the repository.</summary>
    [SetUp]
    public void MakeThePhotos()
    {
        _folder = Directory.CreateTempSubdirectory("nagwag-spotter-").FullName;
        foreach (var name in (string[])["a.jpg", "b.jpg"])
            File.Copy(RepositoryFolder.PathOf("src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg"),
                Path.Combine(_folder, name));
    }

    /// <summary>Takes them away again, with what the run logged.</summary>
    [TearDown]
    public void DeleteThePhotos()
    {
        AgentLogging.Configure(null);
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// Each photo goes through the framework to the spotter, and its line has the boxes' kinds and scores and the time,
    /// and never the folder. The spotter is on here though the settings have it off.
    /// </summary>
    [Test]
    public async Task EachPhoto_IsAWholeTurn_AndToldByItsNameAlone()
    {
        var spotter = new PretendSpotter(TimeProvider.System)
        {
            Boxes =
            [
                new SpottedBox(SpottedKind.Person, new ViewArea(0.1, 0.1, 0.2, 0.5), 0.913),
                new SpottedBox(SpottedKind.Animal, new ViewArea(0.6, 0.5, 0.2, 0.2), 0.44)
            ],
            CallsForALook = true
        };

        var (ended, said) = await RunAsync(_ => Task.FromResult<ISpotter>(spotter));

        Assert.That(ended, Is.EqualTo(EvalVerdict.Passed));
        Assert.That(said, Does.Match(
            @"a: 2 boxes \(person 0\.91, animal 0\.44\), and something faint that calls for a look, \d+ ms"));
        Assert.That(said, Does.Contain("b: 2 boxes"));
        Assert.That(said, Does.Match(@"Looked at 2 of 2 photos\. Middle \d+ ms, slowest \d+ ms\."));
        Assert.That(said, Does.Not.Contain(Path.GetFileName(_folder)));
        Assert.That(spotter.Asked, Is.EqualTo(new[] { 1, 2 }));
    }

    /// <summary>A look that fails or takes too long is a photo not looked at, never one with nobody on it.</summary>
    [TestCase(false, "Failed, InvalidDataException")]
    [TestCase(true, "TooSlow")]
    public async Task ALookThatEndsInNothing_IsSaid_AndTheRunIsNoPass(bool isSlow, string why)
    {
        var spotter = new PretendSpotter(TimeProvider.System)
        {
            TakesToLook = isSlow ? Timeout.InfiniteTimeSpan : TimeSpan.Zero,
            Failure = isSlow ? null : new InvalidDataException()
        };

        var (ended, said) = await RunAsync(_ => Task.FromResult<ISpotter>(spotter));

        Assert.That(ended, Is.EqualTo(EvalVerdict.Unfinished));
        Assert.That(said, Does.Match($@"a: not looked at, \d+ ms \({why}\)").And.Not.Contain("0 boxes"));
        Assert.That(said, Does.Match($@"b: not looked at, \d+ ms \({why}\)"));
        Assert.That(said, Does.Contain("None of 2 photos was looked at."));
    }

    /// <summary>With its files missing it says so, in the chat's own words and with the log's under them.</summary>
    [Test]
    public async Task WithNoFiles_ItSaysWhichAreMissing()
    {
        var (ended, said) = await RunAsync(_ =>
            throw new PinnedFileException(PinnedFileFault.Missing, PinnedFiles.Model.Name));

        Assert.That(ended, Is.EqualTo(EvalVerdict.Unfinished));
        Assert.That(said, Does.Contain("its file isn't on this computer").And.Contain("Missing: rfdetr-nano.onnx"));
    }

    /// <summary>
    /// Over many rounds the memory is told before, at each hundredth photo and after, so a leak shows. A photo's own
    /// line comes in the first round alone.
    /// </summary>
    [Test]
    public async Task ManyRounds_TellTheMemory_EachHundredPhotos()
    {
        var spotter = new PretendSpotter(TimeProvider.System);

        var (ended, said) = await RunAsync(_ => Task.FromResult<ISpotter>(spotter), rounds: 105);

        var memory = said.Split('\n').Where(line => line.StartsWith("Private memory", StringComparison.Ordinal))
            .Select(line => line[..line.IndexOf(':', StringComparison.Ordinal)]);
        Assert.That(ended, Is.EqualTo(EvalVerdict.Passed));
        Assert.That(memory, Is.EqualTo(new[]
        {
            "Private memory after 0 photos", "Private memory after 100 photos", "Private memory after 200 photos",
            "Private memory after 210 photos"
        }));
        Assert.That(said, Does.Match(@"after 210 photos: [1-9]\d* MB, of which \.NET's own objects \d+ MB"));
        Assert.That(said.Split("a: 0 boxes"), Has.Length.EqualTo(2));
        Assert.That(said, Does.Contain("Looked at 210 of 210 photos."));
    }

    /// <summary>The rounds are one unless a number is given, and anything else asks for nothing.</summary>
    [TestCase("photos", 1)]
    [TestCase("photos 1000", 1000)]
    [TestCase("photos 0", null)]
    [TestCase("photos -5", null)]
    [TestCase("photos many", null)]
    [TestCase("photos 5 6", null)]
    [TestCase("", null)]
    public void TheRounds_AreANumberAboveNothing(string typed, int? rounds) => Assert.That(
        SpotterTry.ReadRounds(typed.Split(' ', StringSplitOptions.RemoveEmptyEntries)), Is.EqualTo(rounds));

    /// <summary>The run on the committed settings, with this in the real model's place.</summary>
    private async Task<(EvalVerdict Ended, string Said)> RunAsync(Func<ModelSpottingOptions, Task<ISpotter>> make,
        int rounds = 1)
    {
        var settings = SpotterTry.SwitchOn(new ConfigurationBuilder()
            .AddJsonFile(RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/appsettings.json"))
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Agent:WorkspaceRoot"] = Directory.CreateDirectory(Path.Combine(_folder, "work")).FullName,
                ["Agent:LogDirectory"] = Path.Combine(_folder, "logs"),
                ["Agent:PricesFile"] = RepositoryFolder.PathOf("src/Nagwag.Bench.Cli/prices.json"),
                ["Llm:Profiles:spotter:Timeout"] = "00:00:01"
            })
            .Build());
        await using var start = await SpotterStart.MakeAsync(settings, isWanted: true, make, TimeProvider.System);
        await using var screen = new StringWriter();

        var ended = await new SpotterTry(ChatLimits.ReadFrom(settings), screen)
            .RunAsync(AskedPhotos.From(_folder), rounds, start, settings);
        return (ended, screen.ToString());
    }
}
