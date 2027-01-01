using System.Collections.Concurrent;
using System.Diagnostics;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Testing.Spotting;
using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Native;
using Nagwag.Spotter.RfDetr.Onnx;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Running;
using Nagwag.Testing;

namespace Nagwag.Spotter.RfDetr.IntegrationTests;

/// <summary>
/// What only a run on a real graphics card can show: that it finds what the processor finds, that its files are ours,
/// and that a card that isn't there is a fault and no crash. Never run it while an Eye looks.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class CardOnTheRuntimeTests
{
    /// <summary>How far the two may differ in a score or a side, as they count in numbers of their own kind.</summary>
    private const double Apart = 0.02;

    private static readonly RfDetrLimits Limits = new();
    private readonly ConcurrentQueue<CardNews> _news = new();
    private RfDetrSpotter? _spotter;

    /// <summary>Makes the one spotter, or skips all of this when the files aren't here.</summary>
    [OneTimeSetUp]
    public async Task MakeTheSpotter()
    {
        SpotterFiles.SkipWithoutTheCards();
        _spotter = await RfDetrSpotterMaker.MakeWithCardAsync(
            SpotterFiles.Folder, Limits, card: 0, _ => { }, (news, _) => _news.Enqueue(news), CancellationToken.None);
    }

    [OneTimeTearDown]
    public async Task LetItGo()
    {
        if (_spotter is not null)
            await _spotter.DisposeAsync();
    }

    /// <summary>What every spotter does, on the real card and a real night photo.</summary>
    [TestCaseSource(typeof(SpotterContract), nameof(SpotterContract.Cases))]
    public Task ItKeepsTheContract(Func<ISpotter, PictureToRead, Task> check) =>
        check(_spotter!, Picture("night-002.jpg"));

    /// <summary>A hundred looks, all on the card, the middle one and the slowest written out.</summary>
    [Test]
    public async Task ALook_TakesThisLong()
    {
        var picture = Picture("night-002.jpg");
        var times = new List<double>();
        for (var look = 0; look < 100; look++)
        {
            var taken = Stopwatch.StartNew();
            var photo = new PhotoToSpot(look, picture, null);
            var answer = (Spotted)await _spotter!.LookAsync(photo, CancellationToken.None);
            times.Add(taken.Elapsed.TotalMilliseconds);
            Assert.That(answer.Looked, Has.Count.EqualTo(6));
        }

        times.Sort();
        TestContext.Out.WriteLine($"middle {times[50]:0} ms, slowest {times[^1]:0} ms.");
        Assert.That(_news, Is.EqualTo(new[] { CardNews.Used }));
    }

    /// <summary>On the same six places the two find the same, in the same places and as surely.</summary>
    [TestCase("night-002.jpg")]
    [TestCase("night-003.jpg")]
    public async Task TheCardAndTheProcessor_FindTheSame(string name)
    {
        var bytes = await PinnedFileReader.ReadAsync(SpotterFiles.Folder, PinnedFiles.Model, CancellationToken.None);
        var intels = await RfDetrSpotterMaker.Real.LoadAsync(SpotterFiles.Runtime, CancellationToken.None);
        var calls = await LoadCardAsync();
        using var processor = new LookEngine(LoadedModel.Load(intels, bytes, 4), LookPieces.ForTheCard, Limits);
        using var card = new LookEngine(calls.Open(bytes, 0), LookPieces.ForTheCard, Limits);
        var photo = new PhotoToSpot(1, Picture(name), null);

        var expected = processor.Look(processor.Press(photo), CancellationToken.None).Finds;
        var found = card.Look(card.Press(photo), CancellationToken.None).Finds;

        // One near the lowest score may fall on either side of it, so only the surer ones are held to each other.
        foreach (var one in expected.Where(find => find.Box.Score > Limits.BoxScore))
        {
            Assert.That(found.Any(other => other.Run == one.Run && other.Box.Kind == one.Box.Kind &&
                Math.Abs(other.Box.Score - one.Box.Score) < Apart &&
                Math.Abs(other.Box.Area.Left - one.Box.Area.Left) < Apart &&
                Math.Abs(other.Box.Area.Top - one.Box.Area.Top) < Apart &&
                Math.Abs(other.Box.Area.Width - one.Box.Area.Width) < Apart &&
                Math.Abs(other.Box.Area.Height - one.Box.Area.Height) < Apart), Is.True, $"{one}");
        }
    }

    /// <summary>A card the computer hasn't got is an exception, and the other goes on.</summary>
    [Test]
    public async Task ACardThatIsNotThere_IsAnException()
    {
        var bytes = await PinnedFileReader.ReadAsync(SpotterFiles.Folder, PinnedFiles.Model, CancellationToken.None);
        var calls = await LoadCardAsync();

        Assert.That(() => calls.Open(bytes, 7), Throws.Exception);

        var photo = new PhotoToSpot(1, Picture("night-002.jpg"), null);
        Assert.That(await _spotter!.LookAsync(photo, CancellationToken.None), Is.InstanceOf<Spotted>());
    }

    /// <summary>Of Microsoft's files only our three are in the program, from our folder.</summary>
    [Test]
    public void OnlyOurThreeFiles_AreLoaded()
    {
        using var process = Process.GetCurrentProcess();
        var theirs = process.Modules.Cast<ProcessModule>().Select(module => module.FileName).Where(file =>
            PinnedFiles.Card.Any(pin => pin.Name.Equals(Path.GetFileName(file), StringComparison.OrdinalIgnoreCase)));

        Assert.That(theirs, Is.EquivalentTo(
            PinnedFiles.Card.Select(pin => Path.Combine(SpotterFiles.Folder, "card", pin.Name))).IgnoreCase);
    }

    private static Task<ICardCalls> LoadCardAsync() => RfDetrSpotterMaker.RealCard.LoadAsync(
        Path.Combine(SpotterFiles.Folder, "card"), CancellationToken.None);

    /// <summary>A real night photo of the pretend camera's.</summary>
    private static PictureToRead Picture(string name) => new(
        File.ReadAllBytes(
            RepositoryFolder.PathFromSource($"src/Nagwag.Devices.Emulators/Camera/Pictures/{name}")),
        Strip: null);
}
