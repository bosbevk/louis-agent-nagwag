using LouisAgent.Abstractions.Logging;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.Keeping;
using Nagwag.Bench.Cli.Messages.Keeping.Holes;
using Nagwag.Bench.Cli.Photos.Keeping.Finding;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Saving;
using Nagwag.Packs.Watch.Noticing.Logging;

namespace Nagwag.Bench.Cli.Photos.Keeping.Sorting;

/// <summary>
/// Has written beside each photo of an event that is over why it stays, and has those that nothing keeps put away.
/// </summary>
/// <param name="isOn">Whether the person wants only people, cars and animals kept. If not, no more photos go.</param>
/// <param name="putAway">Moves the photos.</param>
/// <param name="clock">The steady time, and the time now.</param>
/// <param name="findLog">Gives the log, asked for each line.</param>
internal sealed class JudgedEvents(bool isOn, PutAwayPhotos putAway, TimeProvider clock, Func<ILogger> findLog)
{
    /// <summary>How often it is worth a look whether an event is over.</summary>
    public static readonly TimeSpan LookEvery = TimeSpan.FromMinutes(1);

    /// <summary>
    /// How long ago the last photo of an event has to be before it counts as left behind, since another window of the
    /// program may still be writing it.
    /// </summary>
    public static readonly TimeSpan LeftAfter = TimeSpan.FromMinutes(10);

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
            if (TryJudge(folder, tryChange)) putAway.Settle(folder, mayPutAway: isOn, tryChange);
            else _ended.NoteChange(folder);
    }

    /// <summary>
    /// Finishes what an earlier start of the program left: an event it never judged, and photos it was still moving.
    /// </summary>
    /// <param name="root">The folder of all events.</param>
    /// <param name="open">The event that is being written, which has its turn once it is over.</param>
    /// <param name="tryChange">Changes the index in this folder, and says whether that went well.</param>
    /// <exception cref="IOException">The folder of all events can't be looked into.</exception>
    public void FinishEarlier(string root, string? open, Func<string, Func<KeptEvent, KeptEvent?>, bool> tryChange)
    {
        foreach (var place in EventPlace.ListIn(root).Where(place => place.Path != open))
        {
            if (place.ReadIndex() is not { KeepsOnlyFinds: true } kept || !IsLeft(kept)) continue;

            if (isOn && kept.Photos.Any(photo => photo.Stays is null)) TryJudge(place.Path, tryChange);
            putAway.Settle(place.Path, mayPutAway: isOn, tryChange);
        }
    }

    private bool IsLeft(KeptEvent kept) =>
        kept.Photos.Count > 0 && clock.GetUtcNow() - kept.Photos.Max(photo => photo.TakenAt) >= LeftAfter;

    private bool TryJudge(string folder, Func<string, Func<KeptEvent, KeptEvent?>, bool> tryChange)
    {
        KeptEvent? judged = null;
        if (!tryChange(folder, kept => judged = KeepRule.Judge(kept))) return false;

        if (judged is not null) Log(judged);
        return true;
    }

    private void Log(KeptEvent judged)
    {
        var counted = new JudgedEventHoles(UtcLogTime.Write(judged.StartedAt), judged.Photos.Count,
            judged.Photos.Count(photo => photo.IsEmpty()));
        findLog().Log(LogLevel.Information, KeepingLogMessage.EventJudged, counted);
    }
}
