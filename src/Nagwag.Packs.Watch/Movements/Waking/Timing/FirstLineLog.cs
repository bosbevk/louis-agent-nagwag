using System.Globalization;
using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using Microsoft.Extensions.Logging;
using Nagwag.Packs.Watch.Messages.AwakeLog;
using Nagwag.Packs.Watch.Messages.AwakeLog.Holes.Timing;
using Nagwag.Packs.Watch.Noticing.Logging;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Packs.Watch.Movements.Waking.Timing;

/// <summary>
/// Writes how long after the sensor a visit's first line came, and each step of the look at its photo. It holds times
/// alone, and no word of the line or of a model.
/// </summary>
/// <param name="log">Where it goes. What it can't take is lost, and nothing else.</param>
internal sealed class FirstLineLog(ILogger log)
{
    /// <summary>The most photos whose times are kept, since the line is about one of the last.</summary>
    private const int MostPhotos = 8;

    /// <summary>A reading and the watch's own loop note times beside each other.</summary>
    private readonly Lock _gate = new();

    private readonly List<LookTimes> _looks = [];

    /// <summary>When the visit's first sensor noticed something; none once its first line is written down.</summary>
    private DateTimeOffset? _sensorAt;

    /// <summary>When the first line was told, and the look it is about; none before that.</summary>
    private (DateTimeOffset At, LookTimes? Look)? _line;

    /// <summary>A new visit begins, of which the person read nothing yet.</summary>
    public void BeginVisit(DateTimeOffset sensorAt)
    {
        lock (_gate)
        {
            _sensorAt = sensorAt;
            _line = null;
            _looks.Clear();
        }
    }

    /// <summary>This step of the look at this photo is done now.</summary>
    public void Note(EyePhoto photo, LookStep step, TimeProvider clock)
    {
        lock (_gate)
        {
            if (_sensorAt is null) return;

            var look = _looks.Find(one => one.IsOf(photo));
            if (look is null) _looks.Add(look = new LookTimes(photo, clock));
            look.Note(step);
            if (_looks.Count > MostPhotos) _looks.RemoveAt(0);
        }

        WriteWhenDone();
    }

    /// <summary>The person has a line now, which counts when it is the visit's first.</summary>
    /// <param name="photoAt">
    /// When the photo it is about was taken; none when the Eye didn't say, or for a line about no photo.
    /// </param>
    /// <param name="at">The time.</param>
    public void NoteLine(DateTimeOffset? photoAt, DateTimeOffset at)
    {
        lock (_gate)
        {
            if (_sensorAt is null || _line is not null) return;

            var look = _looks.FindLast(one => one.TakenAt == photoAt);
            // That the watch can't look isn't the line that a visit is timed by.
            if (look is null && photoAt is null) return;

            _line = (at, look);
        }

        WriteWhenDone();
    }

    /// <summary>Writes the times down once, when nothing about the line's photo is open any more.</summary>
    private void WriteWhenDone()
    {
        FirstLineHoles told;
        lock (_gate)
        {
            if (_sensorAt is not { } sensorAt || _line is not var (at, look) || look is { IsOpen: true }) return;

            told = new FirstLineHoles(UtcLogTime.Write(sensorAt), Tell(at), Tell(look?.AskedAt), Tell(look?.CameAt),
                Tell(look?.Find(LookStep.Finder)), Tell(look?.Find(LookStep.Count)),
                Tell(look?.Find(LookStep.Story)), Tell(look?.Find(LookStep.Hands)));
            _sensorAt = null;
            _looks.Clear();

            string Tell(DateTimeOffset? step) => step is { } done
                ? ((long)(done - sensorAt).TotalMilliseconds).ToString(CultureInfo.InvariantCulture)
                : MessageText.Template(AwakeLogMessage.NotDone);
        }

        AwakeLog.Guard(() => log.Log(LogLevel.Information, AwakeLogMessage.FirstLine, told));
    }
}
