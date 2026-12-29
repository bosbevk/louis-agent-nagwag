using Microsoft.Extensions.Time.Testing;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing;
using Nagwag.Packs.Watch.Noticing.State;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using Nagwag.Packs.Watch.Telling.Sources;
using static Nagwag.Packs.Watch.Noticing.NoticingSensors;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;

namespace Nagwag.Packs.Watch.Tests.Telling.Sources;

/// <summary>
/// A visit's first movement is told at once, and once the person was told of a movement no line of it follows, wherever
/// it waited. The sensors' lines and the chat's door are both real here, on a clock the test moves.
/// </summary>
public sealed class VisitLineTests
{
    private static readonly DateTimeOffset Began = new(2026, 12, 29, 2, 0, 0, TimeSpan.Zero);

    private FakeTimeProvider _clock = null!;
    private readonly List<(int At, News Line)> _lines = [];
    private readonly List<(int At, GatheredNews.Entry Entry)> _messages = [];
    private LineDoor _door = null!;
    private MovementLines _sensorLines = null!;
    private int _second;

    /// <summary>A door and the sensors' lines before it, which have said nothing yet.</summary>
    [SetUp]
    public void Start()
    {
        _second = 0;
        _lines.Clear();
        _messages.Clear();
        _clock = new FakeTimeProvider(Began);
        _door = new LineDoor(LineLimits.Default, _clock);
        _sensorLines = new MovementLines(news => Keep(_door.Take(news)), _clock, _door.Withdraw);
    }

    /// <summary>The visit's first line comes within two seconds, and nothing of that movement follows it.</summary>
    [Test]
    public void Visit_IsToldWithinTwoSeconds_AndNoLineOfItComesLater()
    {
        _sensorLines.LookAfter();

        var movement = Move(1);
        var toldBy = _lines.Count(line => line.At <= 3);
        _sensorLines.BeginTurn();
        Pass(20);
        _sensorLines.DropSeen([movement]);
        Pass(20 * 60);

        Assert.Multiple(() =>
        {
            Assert.That(toldBy, Is.EqualTo(1), "told within two seconds");
            Assert.That(_lines.Select(line => line.Line.When), Is.EqualTo(new[] { movement.At }));
            Assert.That(_messages, Is.Empty);
        });
    }

    /// <summary>
    /// The person was busy when a turn began, so what moved during it went to the door, which had no line for two of
    /// them and kept them for later. The turn that saw them told the person, and they still came ten minutes later.
    /// </summary>
    [Test]
    public void WhatTheDoorKeptForLater_NeverComes_OnceThePersonWasToldOfIt()
    {
        _sensorLines.LookAfter();
        _sensorLines.GiveUp();
        Move(100);
        var moved = new[] { Move(105), Move(110), Move(113) };

        Pass(269);
        _sensorLines.DropSeen(moved);
        Pass(20 * 60);

        Assert.That(_messages, Is.Empty);
    }

    /// <summary>The AI's own word of a movement takes what waited of it out of the door as well.</summary>
    [Test]
    public void WhatTheAiToldOf_TakesTheDoorsCountWithIt()
    {
        Move(100);
        var moved = new[] { Move(105) };
        _sensorLines.Hear(SensorsNow.Notices);
        var counted = Move(108);

        _sensorLines.Withdraw([moved[0], counted]);
        Pass(20 * 60);

        Assert.That(_messages, Is.Empty);
    }

    /// <summary>A movement nobody told the person of still comes, however late.</summary>
    [Test]
    public void AMovementNobodyToldOf_StillComes()
    {
        Move(100);
        var toldOf = Move(105);
        var untold = Move(108);

        _sensorLines.Withdraw([toldOf]);
        Pass(20 * 60);

        Assert.That(_messages.Select(message => (message.Entry.Count, message.Entry.Since)),
            Is.EqualTo(new[] { (1, (DateTimeOffset?)untold.At) }));
    }

    /// <summary>A new visit has its line at once, though the sensor has no line left in its stock.</summary>
    [Test]
    public void EachNewVisit_HasItsLineAtOnce_ThoughNoLineIsLeft()
    {
        for (var visit = 0; visit < 20; visit++)
        {
            Move(visit * 20 + 1);
            Pass(12);
            _sensorLines.Hear(SensorsNow.Nothing);
        }

        var eachVisit = Enumerable.Range(0, 20).Select(visit => visit * 20 + 1);
        Assert.That(_lines.Select(line => line.At), Is.EqualTo(eachVisit));
    }

    /// <summary>With both sensors out nobody knows of the visit, so the next movement is told at once.</summary>
    [Test]
    public void AfterBothSensorsWereOut_TheNextMovementIsToldAtOnce()
    {
        _sensorLines.LookAfter();
        Move(1);
        _sensorLines.Hear(SensorsNow.Out);

        Move(60);

        Assert.That(_lines.Select(line => line.At), Is.EqualTo(new[] { 1, 60 }));
    }

    /// <summary>While a sensor still notices, a later movement waits for the turn, as it did.</summary>
    [Test]
    public void ALaterMovementOfTheVisit_IsHeld_UntilNobodyCanLook()
    {
        _sensorLines.LookAfter();
        Move(1);
        _sensorLines.Hear(SensorsNow.Notices);
        Move(30);
        var before = _lines.Count;

        _sensorLines.GiveUp();

        Assert.That((before, _lines.Count), Is.EqualTo((1, 2)));
    }

    /// <summary>
    /// The other sensor on the visit's first movement is said to notice it too, once, after a line that named one.
    /// </summary>
    [Test]
    public void TheOtherSensorOnTheFirstMovement_IsSaidOnce()
    {
        _sensorLines.LookAfter();
        At(1);
        var walk = new News.Walk(_clock.GetUtcNow());
        _sensorLines.Tell(new News(MotionNoticed, walk.Began, walk));

        At(2);
        _sensorLines.Tell(new News(RadarNoticed, walk.Began, walk));
        _sensorLines.Tell(new News(RadarNoticed, walk.Began, walk));
        _sensorLines.GiveUp();
        Pass(20 * 60);

        Assert.Multiple(() =>
        {
            Assert.That(_lines.Select(line => (line.At, line.Line.Kind, line.Line.IsAlso)),
                Is.EqualTo(new[] { (1, MotionNoticed, false), (2, RadarNoticed, true) }));
            Assert.That(_messages, Is.Empty);
        });
    }

    /// <summary>What moved in quiet told nobody, so the first movement after it is the one that is told.</summary>
    [Test]
    public void AfterQuiet_TheNextMovementIsToldAtOnce()
    {
        _sensorLines.LookAfter();
        _sensorLines.SetQuiet(true);
        _door.Quiet();
        Move(1);
        _sensorLines.SetQuiet(false);
        _door.Listen();

        Move(30);

        Assert.That(_lines.Select(line => line.At), Is.EqualTo(new[] { 30 }));
    }

    /// <summary>Has the motion sensor notice something at this second.</summary>
    private Moved Move(int second)
    {
        At(second);
        var now = _clock.GetUtcNow();
        _sensorLines.Tell(new News(MotionNoticed, now, new News.Walk(now)));
        return new Moved(now, MotionSensor);
    }

    /// <summary>Lets this many seconds pass, and has the door look at the time each second, as the chat does.</summary>
    private void Pass(int seconds) => At(_second + seconds);

    /// <summary>Goes on to this second.</summary>
    private void At(int second)
    {
        while (_second < second)
        {
            _second++;
            _clock.Advance(TimeSpan.FromSeconds(1));
            if (_door.IsDue) Keep(_door.Take());
        }
    }

    /// <summary>Keeps what the door let through, with the second it did.</summary>
    private void Keep((News? Line, GatheredNews? Message) told)
    {
        if (told.Line is { } line) _lines.Add((_second, line));
        if (told.Message is { } message)
            _messages.AddRange(message.Entries.Select(entry => (_second, entry)));
    }
}
