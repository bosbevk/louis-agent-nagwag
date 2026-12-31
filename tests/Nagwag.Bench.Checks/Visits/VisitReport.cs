using System.Globalization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Bench.Checks.Messages.Holes.Visits;
using Nagwag.Bench.Checks.Messages.Visits;
using Nagwag.Bench.Checks.Visits.Plays;
using Nagwag.Packs.Watch.Spotting.Verdicts;

namespace Nagwag.Bench.Checks.Visits;

/// <summary>What came of the photos that were played, held against who is really in them.</summary>
/// <param name="asked">What was asked.</param>
/// <param name="played">What each photo came to.</param>
internal sealed class VisitReport(AskedVisits asked, IReadOnlyList<PlayedPhoto> played)
{
    /// <summary>The counts, and each photo that went wrong.</summary>
    public string Summary
    {
        get
        {
            var empty = played.Where(photo => !asked.WithPeople.Contains(photo.Number)).ToList();
            var missed = played.Where(photo => asked.WithPeople.Contains(photo.Number) &&
                                               photo.Verdict is not (PersonVerdict.Person or PersonVerdict.Maybe));
            var counts = new VisitCountsHoles(asked.Way.Wire(), played.Count, asked.Files.Count,
                Count(PersonVerdict.Person), Count(PersonVerdict.Maybe), Count(PersonVerdict.Nobody), Count(null),
                List(empty.Where(photo => photo.Verdict is PersonVerdict.Person)),
                List(empty.Where(photo => photo.Verdict is PersonVerdict.Maybe)),
                List(empty.Where(photo => TellsOfPeople(photo, VisitReader.Person))),
                List(empty.Where(photo => TellsOfPeople(photo, VisitReader.Manager))), List(missed),
                Median(photo => photo.Answered), Longest(photo => photo.Answered),
                Median(photo => photo.Seconds), Longest(photo => photo.Seconds));
            return MessageText.Format(VisitsUserText.Counts, counts);
        }
    }

    /// <summary>Writes the counts and all that was read of each photo.</summary>
    public async Task SaveAsync(CancellationToken stop)
    {
        Directory.CreateDirectory(asked.Results);
        var folder = Path.GetFileName(Path.GetDirectoryName(asked.Files[0]));
        await File.WriteAllLinesAsync(Path.Combine(asked.Results, $"{folder}-{asked.Way.Wire()}.txt"),
            [Summary, .. played.Select(Describe)], stop);
    }

    private string Describe(PlayedPhoto photo)
    {
        var one = new VisitPhotoHoles(photo.Number, asked.WithPeople.Contains(photo.Number),
            photo.Verdict?.Wire() ?? "none", photo.Read?.Finder.Wire() ?? "none", photo.Read?.Model.Wire() ?? "none",
            Write(photo.Answered), Write(photo.Seconds), string.Join('\n', photo.Lines
                .Where(line => line.Reader is not VisitReader.Nobody)
                .Select(line => $"[{line.Reader.Wire()}] {line.Text}")));
        return MessageText.Format(VisitsUserText.Photo, one);
    }

    private static bool TellsOfPeople(PlayedPhoto photo, VisitReader reader) =>
        photo.Lines.Any(line => line.Reader == reader && line.FindSurePeople().Any());

    private int Count(PersonVerdict? verdict) => played.Count(photo => photo.Verdict == verdict);

    private static string List(IEnumerable<PlayedPhoto> photos) =>
        string.Join(", ", photos.Select(photo => photo.Number)) is { Length: > 0 } some ? some : "none";

    private string Median(Func<PlayedPhoto, double?> of)
    {
        var all = played.Select(of).OfType<double>().Order().ToList();
        return Write(all.Count == 0 ? null : all[all.Count / 2]);
    }

    private string Longest(Func<PlayedPhoto, double?> of) => Write(played.Max(of));

    private static string Write(double? seconds) =>
        seconds is { } known ? string.Create(CultureInfo.InvariantCulture, $"{known:0.0}") : "none";
}
