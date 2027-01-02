using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Cli.Messages.Keeping.Events;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes;
using Nagwag.Bench.Cli.Messages.Keeping.Events.Holes.Reading;
using Nagwag.Bench.Cli.Photos.Keeping.Index;
using Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;
using Nagwag.Packs.Watch.Movements.Recording;

namespace Nagwag.Bench.Cli.Photos.Keeping.Telling;

/// <summary>
/// What was found and read on one photo, in lines. Each person, thing and find is a line of JSON, so whatever is kept
/// of them is told as it was kept.
/// </summary>
/// <param name="tellTime">How a time is written for the person.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal sealed class ReadingWords(Func<DateTimeOffset, string> tellTime)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>The words of a reading, apart for each person, thing and step.</summary>
    /// <param name="reading">The reading.</param>
    /// <param name="onlySure">Whether somebody who may be no person is left out.</param>
    public static IEnumerable<string> ListPieces(KeptReading reading, bool onlySure = false) =>
    [
        .. from person in reading.Story?.Persons ?? []
        where !(onlySure && person.MayBeAnimal)
        select person.ToWords(),
        .. (reading.Story?.Others ?? []).Select(other => other.ToWords()),
        .. (reading.Steps ?? []).Select(step => $"{step.Did} {step.What}"),
        .. (reading.Looks ?? []).Select(looks => looks.ToWords()),
        // With the whole answer there, its words are in the pieces above, but for these.
        .. reading.Story is { } story ? new[] { story.Changed } : [reading.Said ?? ""]
    ];

    /// <summary>Everything about this photo, which goes by its number.</summary>
    public IEnumerable<string> TellPhoto(KeptPhoto photo, int number)
    {
        var taken = new PhotoTakenHoles(number, tellTime(photo.TakenAt));
        yield return MessageText.Format(photo.AskedFor ? EventWordsText.AskedPhoto : EventWordsText.Photo, taken);

        foreach (var find in photo.Found ?? []) yield return Tell(EventWordsText.FoundOne, find);
        if (photo.Found is { Count: 0 }) yield return MessageText.Format(EventWordsText.FoundNothing);
        if (photo.Readings.Count == 0) yield return MessageText.Format(EventWordsText.NotRead);
        foreach (var line in photo.Readings.SelectMany(TellReading)) yield return line;
    }

    private IEnumerable<string> TellReading(KeptReading reading)
    {
        yield return TellHead(reading);

        foreach (var step in reading.Steps ?? []) yield return TellStep(step);
        foreach (var looks in reading.Looks ?? []) yield return Tell(EventWordsText.Person, looks);
        if (reading.Story is not { } story)
        {
            // An older event kept only the words of such an answer.
            if (reading.Stage is WatchPhotoStage.Story) yield return MessageText.Format(EventWordsText.OnlyWords);
            yield break;
        }

        foreach (var person in story.Persons) yield return Tell(EventWordsText.Person, person);
        foreach (var other in story.Others) yield return Tell(EventWordsText.Other, other);
        if (story.Changed.Length > 0) yield return TellWords(EventWordsText.Changed, story.Changed);
        if (story.CannotSee.Length > 0) yield return TellWords(EventWordsText.CannotSee, story.CannotSee);
        if (story.MayBeMore) yield return MessageText.Format(EventWordsText.MayBeMore);
        if (story.WordsLeftOut) yield return MessageText.Format(EventWordsText.WordsLeftOut);
    }

    /// <summary>What kind of reading it was, and its words where nothing more of it was kept.</summary>
    private static string TellHead(KeptReading reading)
    {
        if (reading.Failed) return MessageText.Format(EventWordsText.ReadingFailed);
        if (reading is { Story: null, Steps: null, Said: null, People: null })
            return MessageText.Format(EventWordsText.CouldNotTell);

        var (stage, people) = (NameOf(reading.Stage), EventWords.TellCount(reading.People));
        if (reading.Story is not null)
        {
            var counted = new CountedHoles(stage, people);
            return MessageText.Format(EventWordsText.Whole, counted);
        }

        var said = string.IsNullOrWhiteSpace(reading.Said)
            ? MessageText.Format(EventWordsText.NoWords)
            : reading.Said.ReplaceLineEndings("; ");
        var whole = new ReadingHoles(stage, people, said);
        return MessageText.Format(EventWordsText.Reading, whole);
    }

    private string TellStep(KeptStep step)
    {
        var from = step.From is { } start ? tellTime(start) : MessageText.Format(EventWordsText.NotCounted);
        var to = step.To is { } end ? tellTime(end) : MessageText.Format(EventWordsText.NotCounted);
        var holes = new StepHoles(from, to, step.Who, step.Did, step.What.ReplaceLineEndings("; "));
        return MessageText.Format(EventWordsText.Step, holes);
    }

    private static string NameOf(WatchPhotoStage stage) => MessageText.Format(stage switch
    {
        WatchPhotoStage.First => EventWordsText.FirstStage,
        WatchPhotoStage.Question => EventWordsText.QuestionStage,
        WatchPhotoStage.Closer => EventWordsText.CloserStage,
        WatchPhotoStage.Action => EventWordsText.ActionStage,
        _ => EventWordsText.LookStage
    });

    private static string Tell<T>(EventWordsText what, T seen) => TellWords(what, JsonSerializer.Serialize(seen, Json));

    private static string TellWords(EventWordsText what, string words)
    {
        var holes = new JustWordsHoles(words.ReplaceLineEndings("; "));
        return MessageText.Format(what, holes);
    }
}
