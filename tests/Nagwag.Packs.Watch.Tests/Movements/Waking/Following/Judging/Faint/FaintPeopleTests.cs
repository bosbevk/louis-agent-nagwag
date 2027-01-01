using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Movements.Story.Room.Maybe;
using Nagwag.Packs.Watch.Movements.Waking.Following.Judging.Faint;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Boxes;
using Nagwag.Packs.Watch.Spotting.Maybe;
using Nagwag.Packs.Watch.Spotting.Stills;

namespace Nagwag.Packs.Watch.Tests.Movements.Waking.Following.Judging.Faint;

/// <summary>A faint second box is somebody once the photo next to it has them too, and never by itself.</summary>
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public sealed class FaintPeopleTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 31, 20, 0, 0, TimeSpan.Zero);

    private readonly FaintPeople _faint = new(new MaybePeople(MaybeLimits.Default, new FakeTimeProvider(At)));

    /// <summary>
    /// Somebody sure walks, and a faint one is beside them. They count when they are about as far on in the next photo
    /// as anybody walks, and not when they are elsewhere or that photo comes later. It is the same whichever photo was
    /// looked at first.
    /// </summary>
    [TestCase(0.64, 500, 0)]
    [TestCase(0.70, 500, 1)]
    [TestCase(0.50, 2500, 1)]
    public void AFaintOne_CountsOnceTheNextPhotoHasThem(double then, int later, int faint)
    {
        var (first, second) = (Finds(0, (0.1, 0.8), (0.5, 0.35)), Finds(later, (0.2, 0.8), (then, 0.35)));

        Assert.That(_faint.List(first, counted: 1), Has.Count.EqualTo(1), "by itself");
        Assert.That(_faint.List(second, counted: 1), Has.Count.EqualTo(faint), "the newer");
        Assert.That(_faint.List(first, counted: 1), Has.Count.EqualTo(faint), "the older");
    }

    /// <summary>
    /// A faint box round somebody who walks lies near where they were and will be. They are that one themselves, so it
    /// isn't a second one.
    /// </summary>
    [Test]
    public void AFaintBoxRoundSomebody_IsNotTheOneTheyWere()
    {
        _faint.Note(Finds(0, (0.20, 0.86)));
        _faint.Note(Finds(1000, (0.39, 0.78)));

        Assert.That(_faint.List(Finds(500, (0.31, 0.84), (0.34, 0.34)), counted: 1), Has.Count.EqualTo(1));
    }

    /// <summary>Everybody else is told of: the surest, whoever isn't faint and as many as are counted.</summary>
    [TestCase(0, 2)]
    [TestCase(1, 2)]
    [TestCase(3, 3)]
    public void TheOthers_AreToldOf(int counted, int told)
    {
        var finds = Finds(0, (0.1, 0.8), (0.4, 0.5), (0.6, 0.41), (0.8, 0.32));

        Assert.That(_faint.ListTold(finds, counted), Has.Count.EqualTo(told));
    }

    /// <summary>What was found this many milliseconds on, with people at these places and as sure as that.</summary>
    private static StillFinds Finds(int after, params (double Left, double Score)[] people)
    {
        SpottedBox[] boxes =
        [
            .. people.Select(one =>
                new SpottedBox(SpottedKind.Person, new ViewArea(one.Left, 0.3, 0.1, 0.5), one.Score))
        ];
        var spotted = new Spotted(after, At.AddMilliseconds(after), boxes, false, SpotterCare.AllPieces, []);
        return new StillFinds(spotted, null);
    }
}
