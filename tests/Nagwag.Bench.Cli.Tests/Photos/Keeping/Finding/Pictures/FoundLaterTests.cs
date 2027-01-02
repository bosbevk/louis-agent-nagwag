using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Keeping;
using Nagwag.Packs.Watch.Movements.Keeping.Finding;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;
using Nagwag.Packs.Watch.Movements.Recording.Finds;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Bench.Cli.Tests.Photos.Keeping.Finding.Pictures;

/// <summary>What the person finder found on a kept photo only as it was opened, and where that is kept.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class FoundLaterTests : IDisposable
{
    private static readonly FoundInPhoto ACar = new([], [new PhotoFind("car", 0.9, new ViewArea(0.1, 0.2, 0.3, 0.4))]);

    private readonly WrittenEvents _written = new();

    /// <inheritdoc />
    public void Dispose() => _written.Dispose();

    /// <summary>The photo has its box at once, and the next start finds it in the event.</summary>
    [Test]
    public async Task WhatIsFoundLater_IsDrawnAndKept()
    {
        _written.PlantThings("21-00-00", (["car"], null, null), (["car"], null, null));
        FoundPhoto now;
        await using (var kept = _written.Open()) now = kept.Pictures.NoteFound(Find(kept.Pictures, 2), ACar);

        Assert.That(now.Sight!.Boxes.Single().Name, Is.EqualTo("car"));
        Assert.That(Find(_written.Pictures, 2).Sight!.Boxes.Single().Name, Is.EqualTo("car"));
        Assert.That(Find(_written.Pictures, 1).Sight, Is.Null);
    }

    /// <summary>An answer that is there already stays, also one that says nothing was found.</summary>
    [Test]
    public async Task AnAnswerThatIsThere_Stays()
    {
        _written.PlantThings("21-00-00", ([], [], []));
        await using (var kept = _written.Open()) kept.Pictures.NoteFound(Find(kept.Pictures, 1), ACar);

        Assert.That(Find(_written.Pictures, 1).Sight!.Boxes, Is.Empty);
    }

    /// <summary>In an event that goes on, the photos that come after it don't write it away.</summary>
    [Test]
    public async Task InAnEventThatGoesOn_ItStays()
    {
        var during = new PhotoEvent(WrittenEvents.Photo(0).TakenAt!.Value, NoticingSensors.Radar);
        await using (var kept = _written.Open())
        {
            await kept.KeepAsync(during, WrittenEvents.Photo(1));
            kept.Pictures.NoteFound(Find(kept.Pictures, 1), ACar);
            await kept.KeepAsync(during, WrittenEvents.Photo(2));
        }

        var index = KeptEvent.Read(_written.Agents)!;
        Assert.That(index.Photos.Select(photo => photo.FoundVehicles?.Count), Is.EqualTo(new int?[] { 1, null }));
    }

    private static FoundPhoto Find(IKeptPictures pictures, int number)
    {
        var all = new PhotoSearch(new EventSearch(null, null, null, [], PeopleWanted.Any));
        return pictures.Find(all, CancellationToken.None).Photos.Single(photo => photo.Number == number);
    }
}
