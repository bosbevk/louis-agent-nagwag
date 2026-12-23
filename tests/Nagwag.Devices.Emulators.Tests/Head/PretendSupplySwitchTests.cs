using Microsoft.Extensions.Time.Testing;
using Nagwag.Devices.Emulators.Head;

namespace Nagwag.Devices.Emulators.Tests.Head;

/// <summary>
/// The pretend switch is closed by its edges, and opens by itself once they stop.
/// </summary>
public sealed class PretendSupplySwitchTests
{
    private static readonly TimeSpan OpensAfter = TimeSpan.FromSeconds(0.6);

    private FakeTimeProvider _clock = null!;
    private PretendSupplySwitch _switch = null!;

    /// <summary>A new switch, on a clock that begins at zero as a board's does when it starts.</summary>
    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider(DateTimeOffset.MinValue);
        _switch = new PretendSupplySwitch(_clock, OpensAfter);
    }

    /// <summary>Nothing has told a new switch to close, so it is open however little time has gone by.</summary>
    [Test]
    public void ANewSwitch_IsOpen()
    {
        Assert.That(_switch.IsClosed, Is.False);
        Assert.That((_switch.Edges, _switch.LongestGap), Is.EqualTo((0, TimeSpan.Zero)));
    }

    /// <summary>
    /// An edge closes it, and it stays closed until its whole time has gone by without another. The next edge closes it
    /// again.
    /// </summary>
    [Test]
    public void AnEdge_KeepsItClosed_ForItsWholeTime()
    {
        _switch.MakeEdge();
        _clock.Advance(OpensAfter / 2);
        _switch.MakeEdge();

        _clock.Advance(OpensAfter - TimeSpan.FromMilliseconds(1));
        Assert.That(_switch.IsClosed, Is.True, "just before its time");
        _clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.That(_switch.IsClosed, Is.False, "at its time");

        _switch.MakeEdge();
        Assert.That(_switch.IsClosed, Is.True, "after one more edge");
    }

    /// <summary>
    /// It counts its edges and keeps the longest time between two, which neither a shorter one after it nor the time
    /// since the last edge changes.
    /// </summary>
    [Test]
    public void ItCountsItsEdges_AndKeepsTheLongestGap()
    {
        _clock.Advance(TimeSpan.FromSeconds(5));
        foreach (int gap in (int[])[50, 80, 50])
        {
            _switch.MakeEdge();
            _clock.Advance(TimeSpan.FromMilliseconds(gap));
        }

        _switch.MakeEdge();
        _clock.Advance(TimeSpan.FromSeconds(5));

        Assert.That(_switch.Edges, Is.EqualTo(4));
        Assert.That(_switch.LongestGap, Is.EqualTo(TimeSpan.FromMilliseconds(80)));
    }

    /// <summary>
    /// An edge that fails never came down the line, so the switch opens as if nobody had tried. The next one works.
    /// </summary>
    [Test]
    public void AnEdgeThatFails_NeitherCountsNorKeepsItClosed()
    {
        _switch.MakeEdge();
        _clock.Advance(OpensAfter / 2);

        _switch.FailTheNextEdge();
        Assert.That(_switch.MakeEdge, Throws.InstanceOf<IOException>());
        Assert.That(_switch.Edges, Is.EqualTo(1), "after the failed one");
        _clock.Advance(OpensAfter / 2);
        Assert.That(_switch.IsClosed, Is.False, "at the first one's time");

        _switch.MakeEdge();
        Assert.That((_switch.Edges, _switch.IsClosed), Is.EqualTo((2, true)), "after the next");
    }

    /// <summary>
    /// What a test runs inside an edge's call runs in each one, on the side of the edge it asked for, until it is taken
    /// away. The edge comes at the time it is by then.
    /// </summary>
    [Test]
    public void WhatATestRunsInsideAnEdgesCall_RunsOnItsOwnSideOfTheEdge()
    {
        var seen = new List<(string Side, int Edges)>();
        _switch.RunBeforeEachEdge(() =>
        {
            seen.Add(("before", _switch.Edges));
            _clock.Advance(OpensAfter);
        });
        _switch.RunAfterEachEdge(() => seen.Add(("after", _switch.Edges)));

        _switch.MakeEdge();
        Assert.That(_switch.IsClosed, Is.True, "counted from the edge, not from the call");
        _switch.MakeEdge();
        _switch.RunBeforeEachEdge(null);
        _switch.RunAfterEachEdge(null);
        _switch.MakeEdge();

        Assert.That(seen, Is.EqualTo(new[] { ("before", 0), ("after", 1), ("before", 1), ("after", 2) }));
    }
}
