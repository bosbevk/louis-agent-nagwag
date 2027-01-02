using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Lines;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Sensors;
using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;
using static Nagwag.Packs.Watch.Telling.Kinds.EyeNews;
using Movement = Nagwag.Bench.Cli.Messages.Eye.MovementUserText;

namespace Nagwag.Bench.Cli.Telling.Noticing;

/// <summary>
/// What the sensors notice while the AI is awake: one line for each event, with the time it began and every sensor that
/// noticed it before the line stood there. A sensor that joins later is left out, and no count of movements is ever
/// said. Only one thread may use it.
/// </summary>
/// <param name="show">Where a line goes.</param>
/// <param name="clock">The person's own time of day.</param>
internal sealed class AwakeNotices(ShowLine show, TimeProvider clock)
{
    private readonly WaitingText _last = new(show);

    /// <summary>The event of the last line; none once something else stands below it.</summary>
    private News? _event;

    /// <summary>The same message without the movements counted in it; none when nothing else is in it.</summary>
    public static GatheredNews? LeaveOut(GatheredNews? message)
    {
        if (message is null) return null;

        GatheredNews.Entry[] others = [.. message.Entries.Where(entry => !IsMovement(entry.Now))];
        return others.Length == 0 ? null : new GatheredNews(others);
    }

    /// <summary>Says the movements the door let through, and gives back all else for the chat to say.</summary>
    public (News? Line, GatheredNews? Message) Take(News? line, GatheredNews? message)
    {
        // What was only counted may be all that is said of it, so the newest of it has a line like any other.
        if (message?.Entries.Where(entry => IsMovement(entry.Now)).ToArray() is { Length: > 0 } counted &&
            counted.Max(entry => entry.LastAt) is { } newest)
            Show(new News(counted is [var only] ? only.Now : BothNoticed, newest));

        if (line is null || !IsMovement(line.Kind)) return (line, LeaveOut(message));

        if (!TryJoin(line) && !line.IsAlso) Show(line);
        return (null, LeaveOut(message));
    }

    /// <summary>Something else stands below the last line now, so no sensor joins it any more.</summary>
    public void LetGo()
    {
        _last.LetGo();
        _event = null;
    }

    private static bool IsMovement(EyeNews kind) => kind is MotionNoticed or RadarNoticed or BothNoticed;

    /// <summary>Names the other sensor in the line of the same event, unless that stands there already.</summary>
    /// <returns>Whether the last line is about this event.</returns>
    private bool TryJoin(News news)
    {
        if (_event is not { Movement: { } movement } told || news.Movement != movement) return false;

        var both = told with { Kind = BothNoticed, IsFromTheStart = told.IsFromTheStart && news.IsFromTheStart };
        if (told.Kind != news.Kind) _last.TryReplace(TextOf(both));
        return true;
    }

    private void Show(News news)
    {
        _event = news;
        _last.Show(TextOf(news));
    }

    private ChatText TextOf(News news)
    {
        var at = LocalTimes.Write(news.When, clock.GetLocalNow(), clock.LocalTimeZone, "HH:mm:ss");
        var words = news.Kind is BothNoticed
            ? MessageText.Format(Movement.BothNoticed, new AtHoles(at))
            : MessageText.Format(Movement.Noticed, new SensorAtHoles(at, NewsWords.Sensor(news.Kind)));
        return new ChatText(words)
        {
            Voice = ChatVoice.Sensor,
            NoticedAt = news.LastAt ?? news.When,
            IsFromTheStart = news.IsFromTheStart
        };
    }
}
