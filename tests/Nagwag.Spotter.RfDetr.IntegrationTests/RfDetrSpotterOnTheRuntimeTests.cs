using System.Diagnostics;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Testing.Spotting;
using Nagwag.Testing;

namespace Nagwag.Spotter.RfDetr.IntegrationTests;

/// <summary>
/// The spotter on the real model keeps the contract every spotter keeps, and says how long a look takes here.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class RfDetrSpotterOnTheRuntimeTests
{
    private static readonly string Night =
        RepositoryFolder.PathFromSource("src/Nagwag.Devices.Emulators/Camera/Pictures/night-002.jpg");

    private RfDetrSpotter? _spotter;

    /// <summary>Makes the one spotter, or skips all of this when the files aren't here.</summary>
    [OneTimeSetUp]
    public async Task MakeTheSpotter()
    {
        SpotterFiles.SkipWithoutThem();
        _spotter = await RfDetrSpotterMaker.MakeAsync(
            SpotterFiles.Folder, new RfDetrLimits(), _ => { }, CancellationToken.None);
    }

    [OneTimeTearDown]
    public async Task LetItGo()
    {
        if (_spotter is not null)
            await _spotter.DisposeAsync();
    }

    /// <summary>What every spotter does, on the real model and a real night photo.</summary>
    [TestCaseSource(typeof(SpotterContract), nameof(SpotterContract.Cases))]
    public Task ItKeepsTheContract(Func<ISpotter, PictureToRead, Task> check) => check(_spotter!, Picture());

    /// <summary>Twenty looks of each care, the middle one and the slowest written out.</summary>
    [TestCase(SpotterCare.AllPieces)]
    [TestCase(SpotterCare.NextPiece)]
    public async Task ALook_TakesThisLong(SpotterCare care)
    {
        var picture = Picture();
        var times = new List<double>();
        for (var look = 0; look < 20; look++)
        {
            var taken = Stopwatch.StartNew();
            var answer = await _spotter!.LookAsync(
                new PhotoToSpot(look, picture, SpotterPhotos.Taken, care), CancellationToken.None);
            times.Add(taken.Elapsed.TotalSeconds);
            Assert.That(answer, Is.InstanceOf<Spotted>());
        }

        times.Sort();
        TestContext.Out.WriteLine($"{care}: middle {times[10]:0.000} s, slowest {times[^1]:0.000} s.");
    }

    /// <summary>
    /// The real runtime loads a second model while the first one looks, so one can take another's place at any time.
    /// </summary>
    [Test]
    public async Task WhileOneLooks_AnotherIsMadeAndLooks()
    {
        var picture = Picture();
        var making = Task.Run(() => RfDetrSpotterMaker.MakeAsync(
            SpotterFiles.Folder, new RfDetrLimits(), _ => { }, CancellationToken.None));
        var looks = 0;
        while (!making.IsCompleted)
        {
            await _spotter!.LookAsync(new PhotoToSpot(++looks, picture, SpotterPhotos.Taken), CancellationToken.None);
        }

        await using var other = await making;
        var answer = await other.LookAsync(
            new PhotoToSpot(1, picture, SpotterPhotos.Taken), CancellationToken.None);

        Assert.That(looks, Is.Positive);
        Assert.That(answer, Is.InstanceOf<Spotted>());
    }

    /// <summary>A real night photo of the pretend camera's.</summary>
    private static PictureToRead Picture() => new(File.ReadAllBytes(Night), Strip: null);
}
