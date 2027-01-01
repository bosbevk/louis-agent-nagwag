using System.Diagnostics;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Testing;

namespace Nagwag.Spotter.RfDetr.IntegrationTests;

/// <summary>
/// How far the spotter falls behind a camera that gives a photo every half second. A person starts it by hand, with
/// other heavy work on the computer beside it, such as a build of the whole solution.
/// </summary>
[Category("Integration")]
[NonParallelizable]
[Explicit("It takes half a minute and means something only beside other heavy work.")]
public sealed class BesideOtherWorkTests
{
    private const int Photos = 60;
    private static readonly TimeSpan Apart = TimeSpan.FromSeconds(0.5);

    /// <summary>Each photo has its answer, and how long they waited for it is written out.</summary>
    [TestCase(true)]
    [TestCase(false)]
    public async Task SixtyPhotos_EachHaveAnAnswer(bool onTheCard)
    {
        SpotterFiles.SkipWithoutTheCards();
        var news = new List<CardNews>();
        await using var spotter = await MakeAsync(onTheCard, news);
        var picture = new PictureToRead(
            File.ReadAllBytes(
                RepositoryFolder.PathFromSource("src/Nagwag.Devices.Emulators/Camera/Pictures/night-002.jpg")),
            Strip: null);

        var waits = new List<double>();
        var places = new List<int>();
        var clock = Stopwatch.StartNew();
        for (var number = 0; number < Photos; number++)
        {
            // One that is late already begins at once, and its wait counts from when it should have begun.
            var due = Apart * number;
            if (due > clock.Elapsed)
                await Task.Delay(due - clock.Elapsed);
            var answer = await spotter.LookAsync(new PhotoToSpot(number, picture, null), CancellationToken.None);
            waits.Add((clock.Elapsed - due).TotalMilliseconds);
            places.Add(((Spotted)answer).Looked.Count);
        }

        waits.Sort();
        TestContext.Out.WriteLine(
            $"""
             {(onTheCard ? "card" : "processor")}: middle {waits[Photos / 2]:0} ms,
             95% {waits[(Photos * 95 / 100) - 1]:0} ms,
             worst {waits[^1]:0} ms, {waits.Count(wait => wait > Apart.TotalMilliseconds)} over half a second,
             {places.Count} looked at, {places.Count(count => count == 6)} on the card, news: {string.Join(", ", news)}.
             """);
        Assert.That(places, Has.Count.EqualTo(Photos));
    }

    /// <summary>The spotter as the program makes it, with the card or without.</summary>
    private static Task<RfDetrSpotter> MakeAsync(bool onTheCard, List<CardNews> news) => onTheCard
        ? RfDetrSpotterMaker.MakeWithCardAsync(
            SpotterFiles.Folder, new RfDetrLimits(), card: 0, _ => { }, (one, _) => news.Add(one),
            CancellationToken.None)
        : RfDetrSpotterMaker.MakeAsync(SpotterFiles.Folder, new RfDetrLimits(), _ => { }, CancellationToken.None);
}
