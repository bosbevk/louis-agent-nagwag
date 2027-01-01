using LouisAgent.Abstractions.Logging;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.Keeping;
using Nagwag.Bench.Cli.Messages.Keeping.Holes;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Staying;
using Nagwag.Packs.Watch.Noticing.Logging;

namespace Nagwag.Bench.Cli.Photos.Keeping.Saving;

/// <summary>
/// Has written beside each photo of an event that is over why it stays, and counts in the log those that nothing keeps.
/// It moves no photo.
/// </summary>
/// <param name="isOn">Whether the person wants only people, cars and animals kept. If not, it does nothing.</param>
/// <param name="clock">The steady time.</param>
/// <param name="findLog">Gives the log, asked for each line.</param>
internal sealed class JudgedEvents(bool isOn, TimeProvider clock, Func<ILogger> findLog)
{
    /// <summary>How often it is worth a look whether an event is over.</summary>
    public static readonly TimeSpan LookEvery = TimeSpan.FromMinutes(1);

    private readonly EndedEvents _ended = new(clock);

    /// <summary>Something was added to the event in this folder, so it is judged once it is over.</summary>
    public void NoteChange(string folder)
    {
        if (isOn) _ended.NoteChange(folder);
    }

    /// <summary>Judges the events that are over, or all when the program ends.</summary>
    /// <param name="isTheEnd">Whether the program ends.</param>
    /// <param name="tryChange">Changes the index in this folder, and says whether that went well.</param>
    public void JudgeOver(bool isTheEnd, Func<string, Func<KeptEvent, KeptEvent?>, bool> tryChange)
    {
        foreach (var folder in _ended.Take(isTheEnd))
        {
            KeptEvent? judged = null;
            if (!tryChange(folder, kept => judged = KeepRule.Judge(kept))) _ended.NoteChange(folder);
            else if (judged is not null) Log(judged);
        }
    }

    private void Log(KeptEvent judged)
    {
        var counted = new JudgedEventHoles(UtcLogTime.Write(judged.StartedAt), judged.Photos.Count,
            judged.Photos.Count(photo => photo.Stays is KeepReason.Nothing));
        findLog().Log(LogLevel.Information, KeepingLogMessage.EventJudged, counted);
    }
}
