using System.Globalization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Messages.Keeping.Events;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Passing;
using Nagwag.Bench.Cli.Telling.Names;
using Nagwag.Packs.Watch.Noticing;

namespace Nagwag.Bench.Cli.Photos.Keeping.Telling;

/// <summary>
/// All that was kept of an event, in words. What an older event didn't keep is said to be missing. A photo goes by its
/// number, never by its file.
/// </summary>
/// <param name="kept">The event.</param>
/// <param name="zone">The person's zone, which every time is told in.</param>
internal sealed class EventWords(KeptEvent kept, TimeZoneInfo zone)
{
    /// <summary>When its last photo was taken, in the person's own time.</summary>
    public DateTime Until => ToLocal(kept.Photos.Select(photo => photo.TakenAt).Append(kept.StartedAt).Max());

    /// <summary>
    /// The most people on one photo. Nobody is only said when no photo was lost and each was read and counted; else
    /// there is none.
    /// </summary>
    public int? CountPeople()
    {
        var counts = kept.Photos.Select(photo => photo.CountPeople()).ToList();
        return counts.Max() is { } most && (most > 0 || (kept.Lost.Count == 0 && !counts.Contains(null)))
            ? most
            : null;
    }

    /// <summary>The event in one line, which starts with this name.</summary>
    public string TellShortly(string name)
    {
        var read = kept.Photos.Count(photo => photo.Readings.Any(reading => !reading.Failed));
        // A loss of none is one whose number nobody knows.
        long? lost = kept.Lost.Any(loss => loss.Photos == 0) ? null : kept.Lost.Sum(loss => loss.Photos);
        var shortly = new ShortlyHoles(name, TellTime(Until), kept.Photos.Count, read, TellCount(lost),
            TellCount(CountPeople()));
        return MessageText.Format(EventWordsText.Shortly, shortly);
    }

    /// <summary>How often somebody passed, when and which way; none when nobody was found or nothing looked.</summary>
    public string? TellPasses() => PassWords.Tell(Passes.Count(kept.Photos),
        at => ToLocal(at).ToString("HH:mm:ss", CultureInfo.InvariantCulture));

    /// <summary>Everybody who came, in one line; none when no reading shows anybody.</summary>
    public string? TellEverybody() => EverybodyWords.Tell(kept.Photos, TellTime);

    /// <summary>What was told and read, a piece for each line, person and thing, to look for words in.</summary>
    public IEnumerable<SeenPiece> ListPieces()
    {
        var told = (kept.Told ?? []).Select(line =>
            new SeenPiece(TellTime(line.At), WithoutNumbers($"{line.Said}\n{line.InFull}")));
        return told.Concat(
            from photo in kept.Photos
            from reading in photo.Readings
            from words in ReadingWords.ListPieces(reading)
            where !string.IsNullOrWhiteSpace(words)
            select new SeenPiece(TellTime(photo.TakenAt), words));
    }

    /// <summary>Makes a piece of words that were read on this photo.</summary>
    public Func<string, SeenPiece> PieceOf(KeptPhoto photo) => words => new SeenPiece(TellTime(photo.TakenAt), words);

    /// <summary>
    /// What was read on one photo, a piece for each person and thing, so words of two people are never taken for one's.
    /// </summary>
    /// <param name="photo">The photo.</param>
    /// <param name="onlySure">Whether somebody who may be no person is left out.</param>
    public static IEnumerable<string> ListPieces(KeptPhoto photo, bool onlySure)
    {
        // A reading that is only a sentence may name several people in it, so the whole answer goes before it.
        var hasWhole = photo.IsReadInFull();
        return from reading in photo.Readings
               where !hasWhole || reading.Story is not null || reading.Steps is not null
               from words in ReadingWords.ListPieces(reading, onlySure)
               where !string.IsNullOrWhiteSpace(words)
               select words.ReplaceLineEndings("; ").Trim();
    }

    /// <summary>All of it, line by line.</summary>
    public IEnumerable<string> TellAll()
    {
        var began = new BeganHoles(TellTime(kept.StartedAt), NameSensors(), kept.Photos.Count, kept.LookingModel,
            kept.ManagerModel);
        yield return MessageText.Format(EventWordsText.Began, began);
        if (kept.Told is null) yield return MessageText.Format(EventWordsText.Older);

        foreach (var loss in kept.Lost)
        {
            var lost = new LostHoles(loss.Photos == 0 ? "not known" : $"{loss.Photos}", loss.Cause.Wire(),
                TellTime(loss.At));
            yield return MessageText.Format(EventWordsText.Lost, lost);
        }

        if (TellPasses() is { } passes) yield return passes;
        foreach (var line in kept.Told ?? []) yield return TellTold(line);
        if (kept.Photos.Any(photo => photo.Found is not null) is false)
            yield return MessageText.Format(EventWordsText.NothingLookedFirst);

        var words = new ReadingWords(TellTime);
        foreach (var line in kept.Photos.SelectMany((photo, at) => words.TellPhoto(photo, at + 1))) yield return line;
    }

    private string TellTold(KeptLine line)
    {
        var piece = new SeenPiece(TellTime(line.At), WithoutNumbers(line.Said));
        var told = new ToldThenHoles(piece.Tell(), line.Photo is { } photo ? $"photo {photo}" : "no photo");
        var words = MessageText.Format(EventWordsText.Told, told);
        if (line.InFull is not { } all) return words;

        var inFull = new JustWordsHoles(WithoutNumbers(all).ReplaceLineEndings("; "));
        return $"{words} {MessageText.Format(EventWordsText.InFull, inFull)}";
    }

    /// <summary>A number is somebody's in one chat alone, and "man 1" of another evening is another man.</summary>
    private static string WithoutNumbers(string told) => WornNames.Tell(told, []);

    private string NameSensors() => MessageText.Format(kept.NoticedBy switch
    {
        NoticingSensors.MotionSensor => EventWordsText.MotionSensor,
        NoticingSensors.Radar => EventWordsText.Radar,
        NoticingSensors.None => EventWordsText.NoSensor,
        _ => EventWordsText.BothSensors
    });

    /// <summary>A count, or that nobody counted.</summary>
    internal static string TellCount(long? number) =>
        number is { } count ? $"{count}" : MessageText.Format(EventWordsText.NotCounted);

    private DateTime ToLocal(DateTimeOffset at) => TimeZoneInfo.ConvertTime(at, zone).DateTime;

    private string TellTime(DateTimeOffset at) => TellTime(ToLocal(at));

    /// <summary>A time as the person's clock had it, with its day.</summary>
    internal static string TellTime(DateTime local) =>
        local.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}
