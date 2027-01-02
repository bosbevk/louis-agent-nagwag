using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Timing;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Testing;

namespace Nagwag.Spotter.RfDetr.Tests.Timing;

/// <summary>What a person gets for typing "timing": a line for each row of looks, or why there is none.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class TimingRunTests : IDisposable
{
    private readonly SkippingClock _clock = new();
    private readonly string _folder = Directory.CreateTempSubdirectory("nagwag-timing-").FullName;
    private readonly List<(int Threads, TimedFinder Finder)> _made = [];
    private readonly StringWriter _screen = new();

    /// <summary>Takes the folder away.</summary>
    public void Dispose()
    {
        _screen.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    /// <summary>
    /// Each thread count has a row without pauses and one at the pace, and the first comes back at the end. All of it
    /// stays within the minute, each finder is let go, and no photo is named.
    /// </summary>
    [Test]
    public async Task EachThreadCount_HasItsTwoRows_AndTheFirstComesBack()
    {
        var began = _clock.GetTimestamp();
        var verdict = await RunAsync("4,6");

        var said = _screen.ToString();
        Assert.Multiple(() =>
        {
            Assert.That(verdict, Is.EqualTo(EvalVerdict.Passed));
            Assert.That(_made.Select(one => one.Threads), Is.EqualTo(new[] { 4, 6, 4 }));
            Assert.That(_made.Select(one => one.Finder.IsLetGo), Is.All.True);
            Assert.That(said, Does.Contain(
                "4 threads, one after the other: 100 looks, middle 100 ms, 95% within 100 ms, slowest 100 ms."));
            Assert.That(said, Does.Contain("6 threads, a photo each half second, of which 0 had to wait: 20 looks"));
            Assert.That(said, Does.Contain("4 threads, one after the other once more"));
            Assert.That(said, Does.Not.Contain("gate").And.Not.Contain(_folder));
            Assert.That(_clock.GetElapsedTime(began), Is.LessThan(TimeSpan.FromMinutes(1)));
        });
    }

    /// <summary>While an Eye runs nothing is loaded or timed, and one that starts meanwhile ends it.</summary>
    [TestCase(1, 0)]
    [TestCase(3, 1)]
    public async Task WhileAnEyeRuns_NothingIsTimed(int thereFrom, int made)
    {
        var asks = 0;
        var verdict = await RunAsync("4", isEyeThere: () => ++asks >= thereFrom);

        Assert.That((verdict, _made.Count), Is.EqualTo((EvalVerdict.Unfinished, made)));
        Assert.That(_screen.ToString(), Does.Contain("Close it first"));
    }

    /// <summary>A file of the finder that can't be used is named, and another fault only says its kind.</summary>
    [Test]
    public async Task AFault_IsSaid_WithNoFolderInIt()
    {
        var refused = await RunAsync("4", new PinnedFileException(PinnedFileFault.Missing, "model.onnx"));
        var failed = await RunAsync("4", new IOException(_folder));

        Assert.That((refused, failed), Is.EqualTo((EvalVerdict.Unfinished, EvalVerdict.Unfinished)));
        Assert.That(_screen.ToString(), Does.Contain("model.onnx").And.Contain("IOException")
            .And.Not.Contain(_folder));
    }

    /// <summary>Too few words, no photo, a folder in the repository or odd threads: each is refused.</summary>
    [Test]
    public void WhatCantBeTimed_IsRefusedWithAReason()
    {
        var empty = Directory.CreateDirectory(Path.Combine(_folder, "empty")).FullName;
        var photos = MakePhotos(1);
        (string[] Words, string Why)[] refused =
        [
            ([], "Say which photos"),
            ([photos], "Say which photos"),
            ([photos, " "], "Say which photos"),
            ([photos, empty, "0"], "up to three different numbers"),
            ([photos, empty, "4,4"], "up to three different numbers"),
            ([photos, empty, "1,2,3,4"], "up to three different numbers"),
            ([empty, empty], "no photo"),
            ([RepositoryFolder.PathOf("tests"), empty], "in the repository"),
            ([photos, Path.Combine(_folder, "none")], "isn't there")
        ];

        Assert.Multiple(() =>
        {
            foreach (var (words, why) in refused)
                Assert.That(AskedTiming.From(words).WhyNone, Does.Contain(why), string.Join(' ', words));
        });
    }

    /// <summary>Without a thread count it is the finder's own, and only the first photos by name are taken.</summary>
    [Test]
    public void WithoutThreads_ItTakesTheFindersOwn()
    {
        var asked = AskedTiming.From([MakePhotos(8), _folder]);

        Assert.That((asked.WhyNone, asked.Threads.Single(), asked.Photos.Count), Is.EqualTo(((string?)null, 4, 6)));
    }

    /// <summary>Runs it with a finder whose looks take a tenth of a second, or that has this fault.</summary>
    private Task<EvalVerdict> RunAsync(string threads, Exception? fault = null, Func<bool>? isEyeThere = null)
    {
        var asked = AskedTiming.From([MakePhotos(2), _folder, threads]);
        var run = new TimingRun(_screen, MakeAsync, isEyeThere ?? (() => false), _clock);
        return run.RunAsync(asked, CancellationToken.None);

        Task<ISpotter> MakeAsync(int count, CancellationToken stopping)
        {
            var finder = new TimedFinder(_clock, _ => TimeSpan.FromMilliseconds(100)) { Fault = fault };
            _made.Add((count, finder));
            return Task.FromResult<ISpotter>(finder);
        }
    }

    /// <summary>A folder with so many files that only look like photos by their names.</summary>
    private string MakePhotos(int count)
    {
        var photos = Directory.CreateDirectory(Path.Combine(_folder, "photos")).FullName;
        for (var number = 1; number <= count; number++)
            File.WriteAllBytes(Path.Combine(photos, $"gate-{number}.jpg"), [1]);
        return photos;
    }
}
