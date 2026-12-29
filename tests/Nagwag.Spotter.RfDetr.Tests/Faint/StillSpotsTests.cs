using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Spotter.RfDetr.Faint;

namespace Nagwag.Spotter.RfDetr.Tests.Faint;

/// <summary>Only what is new or has moved calls again, and nothing is remembered for ever.</summary>
public sealed class StillSpotsTests
{
    private static readonly SpottedBox Shelf = At(0.3, 0.2, 0.1, 0.3);

    private readonly FakeTimeProvider _clock = new();
    private StillSpots _still = null!;

    [SetUp]
    public void SetUp() => _still = new StillSpots(new StillLimits(), _clock);

    /// <summary>Each number set stricter calls again where the default stays quiet.</summary>
    [Test]
    public void AStricterNumber_CallsMoreOften()
    {
        var nearlyThere = At(0.305, 0.2, 0.1, 0.3);
        var elsewhere = At(0.6, 0.2, 0.1, 0.3);

        Assert.Multiple(() =>
        {
            Assert.That(CallsAgain(new StillLimits(), nearlyThere), Is.False);
            Assert.That(CallsAgain(new StillLimits(same: 0.95), nearlyThere), Is.True);
            Assert.That(CallsAgain(new StillLimits(forgottenAfter: TimeSpan.FromMinutes(1)), Shelf), Is.True);
            Assert.That(CallsAgain(new StillLimits(most: 1), Shelf), Is.True);
        });

        // The shelf, then something elsewhere, then this one two minutes later.
        bool CallsAgain(StillLimits limits, SpottedBox then)
        {
            var still = new StillSpots(limits, _clock);
            still.SeeNew([Shelf]);
            still.SeeNew([elsewhere]);
            _clock.Advance(TimeSpan.FromMinutes(2));
            return still.SeeNew([then]);
        }
    }

    /// <summary>A step too small to matter on each photo adds up, since the first place is what counts.</summary>
    [Test]
    public void AFaintOneThatCreeps_CallsAgain()
    {
        _still.SeeNew([Shelf]);

        var calls = Enumerable.Range(1, 3)
            .Select(step => _still.SeeNew([At(0.3 + (step * 0.005), 0.2, 0.1, 0.3)]))
            .ToList();

        Assert.That(calls, Is.EqualTo(new[] { false, false, true }));
    }

    /// <summary>Another spot beside a still one calls, in the same photo too.</summary>
    [Test]
    public void ANewFaintOneBesideAStillOne_Calls()
    {
        _still.SeeNew([Shelf]);

        Assert.That(_still.SeeNew([Shelf, At(0.6, 0.2, 0.1, 0.3)]), Is.True);
    }

    /// <summary>Ten minutes unseen and it is forgotten; a spot seen all along is not.</summary>
    [Test]
    public void ASpotNotFoundForTenMinutes_CallsAfresh()
    {
        _still.SeeNew([Shelf]);
        _clock.Advance(TimeSpan.FromMinutes(9));
        Assert.That(_still.SeeNew([Shelf]), Is.False);
        _clock.Advance(TimeSpan.FromMinutes(9));
        Assert.That(_still.SeeNew([Shelf]), Is.False);

        _clock.Advance(TimeSpan.FromMinutes(10));

        Assert.That(_still.SeeNew([Shelf]), Is.True);
    }

    /// <summary>With fifty spots kept the one unseen longest gives way, so at worst it calls once too often.</summary>
    [Test]
    public void AFullList_CallsTooOftenNotTooSeldom()
    {
        var spots = Enumerable.Range(0, 51)
            .Select(number => At(number % 10 * 0.1, number / 10 * 0.1, 0.05, 0.05))
            .ToList();
        foreach (var spot in spots)
        {
            Assert.That(_still.SeeNew([spot]), Is.True);
            _clock.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.That(_still.SeeNew([spots[50]]), Is.False);
        Assert.That(_still.SeeNew([spots[0]]), Is.True);
    }

    /// <summary>A faint person at a place.</summary>
    private static SpottedBox At(double left, double top, double width, double height) =>
        new(SpottedKind.Person, new ViewArea(left, top, width, height), 0.2);
}
