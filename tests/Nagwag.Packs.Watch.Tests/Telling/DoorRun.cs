using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using static Nagwag.Packs.Watch.Telling.Kinds.NewsRule;

namespace Nagwag.Packs.Watch.Tests.Telling;

/// <summary>Plays the chat's news by elapsed seconds, checking the door each whole second in between.</summary>
internal sealed class DoorRun
{
    private static readonly LineLimits Limits = new(12, TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(10),
        TimeSpan.FromMinutes(10), TimeSpan.FromMinutes(10), TimeSpan.FromHours(1));

    private readonly Clock _clock = new();
    private double _at;
    private int _nextRadar;

    /// <summary>A fresh door on this run's clock.</summary>
    public DoorRun() => Door = new LineDoor(Limits, _clock);

    public LineDoor Door { get; }
    public List<(double At, News Line)> Lines { get; } = [];
    public List<(double At, GatheredNews News)> Messages { get; } = [];

    /// <summary>Gives the door the news before asking what time alone would bring at the same instant.</summary>
    public News.Walk Give(double at, EyeNews kind, News.Walk? movement = null)
    {
        MoveTo(at);
        movement ??= new News.Walk(_clock.GetUtcNow());
        Take(new News(kind, _clock.GetUtcNow(), movement));
        return movement;
    }

    /// <summary>Gives the door news while the screen still holds the last text back.</summary>
    public void GiveHeld(double at, EyeNews kind, News.Walk? movement = null)
    {
        MoveTo(at, held: true);
        movement ??= new News.Walk(_clock.GetUtcNow());
        Take(new News(kind, _clock.GetUtcNow(), movement), held: true);
    }

    /// <summary>The same for news as it is, such as one line of several movements.</summary>
    public void GiveHeld(double at, News news)
    {
        MoveTo(at, held: true);
        Take(news, held: true);
    }

    /// <summary>Reads on while the screen holds the last text back, including the last instant.</summary>
    public void ThroughHeld(double at)
    {
        MoveTo(at, held: true);
        Take(null, held: true);
    }

    /// <summary>Asks for quiet before a message due at this instant.</summary>
    public void Quiet(double at) => Request(at, () => Door.Quiet());

    /// <summary>Asks for quiet while the screen still holds the last text back.</summary>
    public void QuietHeld(double at) => Request(at, () => Door.Quiet(held: true));

    /// <summary>Asks to listen again and keeps every line that comes at once.</summary>
    public void Listen(double at) => Request(at, Door.Listen);

    /// <summary>Gives the request its turn on the same clock as the news.</summary>
    private void Request(double at, Func<(IReadOnlyList<News> Lines, GatheredNews? Message)> request)
    {
        MoveTo(at);
        var (lines, message) = request();
        foreach (var line in lines) Lines.Add((at, line));
        if (message is not null) Messages.Add((at, message));
    }

    /// <summary>Reads on, including the last instant.</summary>
    public void Through(double at)
    {
        MoveTo(at);
        Take(null);
    }

    /// <summary>The radar notices a new movement every 21 seconds up to and including this time.</summary>
    public void RadarUntil(int at)
    {
        while (_nextRadar <= at)
        {
            Give(_nextRadar, RadarNoticed);
            _nextRadar += 21;
        }
        Through(at);
    }

    /// <summary>The Eye goes away one second into each minute and comes back thirty seconds later.</summary>
    public void LoseAndHear(int minutes)
    {
        for (int i = 0; i < minutes; i++)
        {
            Give(i * 60 + 1, EyeLost);
            Give(i * 60 + 31, EyeHeard);
        }
    }

    /// <summary>Moves the PC's time without moving steady time.</summary>
    public void Jump(TimeSpan by) => _clock.Jump(by);

    /// <summary>All the lines in order, including when the person heard each.</summary>
    public void ExpectLines(params (double At, EyeNews Kind)[] expected) =>
        Assert.That(Lines.Select(line => (line.At, line.Line.Kind)), Is.EqualTo(expected));

    /// <summary>Exactly one message per expected time, holding the subjects in order.</summary>
    public void ExpectMessages(params (double At, Subject About, int Count, EyeNews Now)[] expected)
    {
        Assert.That(Messages.Select(message => message.At), Is.EqualTo(expected.Select(row => row.At).Distinct()));
        var rows = Messages.SelectMany(message => message.News.Entries.Select(entry =>
            (message.At, entry.About, entry.Count, entry.Now)));
        Assert.That(rows, Is.EqualTo(expected));
    }

    /// <summary>Checks the intervening seconds, leaving the last instant to the caller.</summary>
    private void MoveTo(double at, bool held = false)
    {
        for (double next = Math.Floor(_at) + 1; next < at; next++)
        {
            _at = next;
            _clock.Seconds = next;
            Take(null, held);
        }
        _at = at;
        _clock.Seconds = at;
    }

    /// <summary>Keeps every answer with the steady time at which it came.</summary>
    private void Take(News? news, bool held = false)
    {
        var (line, message) = Door.Take(news, held);
        if (line is not null) Lines.Add((_at, line));
        if (message is not null) Messages.Add((_at, message));
    }

    /// <summary>A clock with a steady reading and a time of day that can jump either way.</summary>
    private sealed class Clock : TimeProvider
    {
        private TimeSpan _jump;
        public double Seconds { get; set; }
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => TimeSpan.FromSeconds(Seconds).Ticks;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddTicks(GetTimestamp()) + _jump;
        public void Jump(TimeSpan by) => _jump += by;
    }
}
