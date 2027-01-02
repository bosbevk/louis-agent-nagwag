using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Sensors;
using Nagwag.Bench.Cli.Messages.LinesLog;
using Nagwag.Bench.Cli.Messages.LinesLog.Holes;
using Nagwag.Bench.Cli.Messages.LinesLog.Holes.Shown;
using Nagwag.Bench.Cli.Telling.Drawing;
using Nagwag.Packs.Watch.Movements.Waking.Words;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Telling;
using Nagwag.Packs.Watch.Telling.Kinds;

namespace Nagwag.Bench.Cli.Telling;

/// <summary>
/// The words for whatever the chat says by itself. One that can't be put in words is lost alone, and the log gets the
/// kind of fault, never the words.
/// </summary>
internal sealed class LineWords(TimeProvider clock, ILogger log)
{
    private readonly NewsWords _words = new(clock);

    /// <summary>When the chat took the line before; none before the first.</summary>
    private long? _lineAt;

    /// <summary>
    /// The same screen, with each line it takes written down with the time since the one before, so a long silence
    /// can be found afterwards. A screen may still hold a line back, which nothing here can see.
    /// </summary>
    public ShowLine Timed(ShowLine show) => text =>
    {
        var replace = show(text);
        if (replace is not null) WriteGap();
        return replace;
    };

    /// <summary>The words of a line, or none.</summary>
    /// <param name="line">The news it tells.</param>
    /// <param name="eyeHeard">Whether the Eye can be heard, without which no sensor of it can.</param>
    public string? For(News? line, bool eyeHeard)
    {
        if (line is null) return null;
        try
        {
            return _words.Line(line, eyeHeard);
        }
        catch (Exception fault)
        {
            Write(LinesLogMessage.LineLost, fault);
            return null;
        }
    }

    /// <summary>The words of a message, without a part that can't be put in words; none when nothing is left.</summary>
    public string? For(GatheredNews? message)
    {
        if (message is null) return null;

        var sound = message.Entries.Where(CanSay).ToArray();
        return sound.Length == 0 ? null : _words.Message(new GatheredNews(sound));
    }

    /// <summary>These texts as one, each on a line of its own; none when there is nothing to say.</summary>
    public static string? Join(IEnumerable<string?> texts)
    {
        var said = texts.OfType<string>().ToArray();
        return said.Length == 0 ? null : string.Join('\n', said);
    }

    /// <summary>How this news is meant: what a sensor noticed, what is wrong, or neither.</summary>
    public static ChatVoice VoiceOf(News? line, GatheredNews? message)
    {
        EyeNews[] all = [.. (message?.Entries ?? []).Select(entry => entry.Now)];
        if (line is not null) all = [.. all, line.Kind];
        if (all.Any(IsWrong)) return ChatVoice.Wrong;

        return all.All(kind => kind is EyeNews.MotionNoticed or EyeNews.RadarNoticed or EyeNews.BothNoticed)
            ? ChatVoice.Sensor
            : ChatVoice.Sure;
    }

    private static bool IsWrong(EyeNews kind) => kind is
        EyeNews.EyeLost or EyeNews.MotionLost or EyeNews.RadarLost or EyeNews.BothLost or EyeNews.OnlyMotionLost or
        EyeNews.OnlyRadarLost or EyeNews.AnotherEye or EyeNews.CutOffTwice or EyeNews.PhotoMissing or
        EyeNews.OpenFailed or EyeNews.PhotoRefused or EyeNews.ListeningEnded;

    /// <summary>What still can't be heard, by its name.</summary>
    public static string ForStillLost(EyeNews lost)
    {
        var other = new StillLostHoles(lost switch
        {
            EyeNews.EyeLost => MessageText.Format(LinkUserText.Eye),
            EyeNews.BothLost => MessageText.Format(LinkUserText.EitherSensor),
            _ => NewsWords.Sensor(lost)
        });
        return MessageText.Format(LinkUserText.StillLost, other);
    }

    /// <summary>Writes a fault down by its kind. A log that can't take it, as on a full disk, stops nothing.</summary>
    public void Write(LinesLogMessage message, Exception fault)
    {
        try
        {
            var kind = new LineFaultHoles(fault.GetType().Name);
            log.Log(LogLevel.Information, message, kind);
        }
        catch (Exception)
        {
            // The log is the only one to tell, and just couldn't be told.
        }
    }

    /// <summary>Writes that a line of the watchman's reached the screen: its kind and times, never its words.</summary>
    public void WriteShown(AwakeNews news)
    {
        var kind = news switch
        {
            { First: not null } => LinesLogMessage.ShownFirstSight,
            { Why: NoLook.SeesAgain } => LinesLogMessage.ShownSeesAgain,
            { Why: NoLook.CreditBack } => LinesLogMessage.ShownCreditBack,
            { Why: not null } => LinesLogMessage.ShownNoLook,
            { Said: not null } => LinesLogMessage.ShownWords,
            _ => LinesLogMessage.ShownPeople
        };
        try
        {
            var photoAt = news.PhotoAt is { } taken
                ? UtcLogTime.Write(taken)
                : MessageText.Template(LinesLogMessage.NoPhotoTime);
            if (news.IsOfASet) photoAt = MessageText.Format(LinesLogMessage.PhotoOfASet, new PhotoOfASetHoles(photoAt));
            var shown = new LineShownHoles(MessageText.Template(kind), UtcLogTime.Write(news.MovementAt), photoAt);
            log.Log(LogLevel.Information, LinesLogMessage.LineShown, shown);
        }
        catch (Exception)
        {
            // The log is the only one to tell, and just couldn't be told.
        }
    }

    /// <summary>Writes how long after the line before this one came; nothing for the first.</summary>
    private void WriteGap()
    {
        var before = _lineAt;
        _lineAt = clock.GetTimestamp();
        if (before is not { } last) return;

        try
        {
            var gap = new LineGapHoles((long)clock.GetElapsedTime(last).TotalMilliseconds);
            log.Log(LogLevel.Information, LinesLogMessage.LineGap, gap);
        }
        catch (Exception)
        {
            // The log is the only one to tell, and just couldn't be told.
        }
    }

    /// <summary>Whether this part of a message has words.</summary>
    private bool CanSay(GatheredNews.Entry entry)
    {
        try
        {
            return _words.Message(new GatheredNews([entry])).Length > 0;
        }
        catch (Exception fault)
        {
            Write(LinesLogMessage.LineLost, fault);
            return false;
        }
    }
}
