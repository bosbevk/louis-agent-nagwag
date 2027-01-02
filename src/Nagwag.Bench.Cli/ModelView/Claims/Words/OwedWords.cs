using System.Text.RegularExpressions;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Awake.Holes.Notes;
using Nagwag.Bench.Cli.Messages.ModelView;
using Nagwag.Bench.Cli.Messages.ModelView.Holes;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Messages.EventTool;
using Nagwag.Packs.Watch.Messages.EventTool.Holes;
using Nagwag.Packs.Watch.Messages.HealthTool;
using Nagwag.Packs.Watch.Messages.HealthTool.Holes;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;

namespace Nagwag.Bench.Cli.ModelView.Claims.Words;

/// <summary>
/// What an answer has to say by what its tools told, and a small model leaves out now and then: that the Eye is a
/// pretend one, that more photos fit, and whom the watch saw last. The program adds it in its own words.
/// </summary>
/// <param name="tellLastSeen">Who was last seen and when, while somebody counts as there; empty else.</param>
internal sealed partial class OwedWords(Func<string> tellLastSeen)
{
    /// <summary>A mark that no text of ours holds, to cut one where its hole is.</summary>
    private const string Hole = "\0";

    /// <summary>How the health tool begins its line of what is pretend.</summary>
    private static readonly string Pretend =
        MessageText.Format(HealthToolMessage.Pretend, new PartNamesHoles(Hole)).Split(Hole)[0];

    private static readonly string Camera = MessageText.Format(HealthPartMessage.Camera);

    /// <summary>
    /// The end of this answer with what it still owes, before a question it closes with.
    /// </summary>
    /// <param name="turn">The turn it is the answer of.</param>
    /// <param name="before">The words that went on already.</param>
    /// <param name="rest">The last sentence.</param>
    public string AddTo(ChatTurn turn, string before, string rest)
    {
        var owed = string.Join(' ', List(turn, before + rest));
        if (owed.Length == 0) return rest;
        if (rest.TrimEnd().EndsWith('?'))
        {
            var question = rest.TrimStart();
            var blanks = rest[..^question.Length];
            if (blanks.Length == 0 && before.Length > 0 && !char.IsWhiteSpace(before[^1])) blanks = " ";
            return $"{blanks}{owed} {question}";
        }

        var said = before + rest.TrimEnd(' ');
        var gap = said.Length == 0 || char.IsWhiteSpace(said[^1]) ? "" : " ";
        return $"{rest.TrimEnd(' ')}{gap}{owed}";
    }

    /// <summary>Whether more photos fit than were opened in this turn.</summary>
    public static bool HasMore(ChatTurn turn) => FindMore(turn).Success;

    /// <summary>Whether a photo was opened for a garment that has another name there.</summary>
    public static bool HasOtherNames(ChatTurn turn) => FindOtherNames(turn).Success;

    private static Match FindOtherNames(ChatTurn turn) =>
        OtherNames.Match(turn.AnswerOf(nameof(KeptPhotoTools.ShowKeptPhotos)));

    private static Match FindMore(ChatTurn turn) => More.Match(turn.AnswerOf(nameof(KeptPhotoTools.ShowKeptPhotos)));

    private IEnumerable<string> List(ChatTurn turn, string said)
    {
        // All it said may have been that somebody is there, which was taken out.
        if (turn is { KnowsSensorsAlone: true, SeenNow: "" } && string.IsNullOrWhiteSpace(said))
            yield return SensorWords.Tell(turn.SensorAnswer);

        // What they read before the call needn't be said again.
        said = $"{turn.Said}\n{said}";
        if (IsPretend(turn.AnswerOf(nameof(HealthTools.ReadEyeHealth))) &&
            !said.Contains("pretend", StringComparison.OrdinalIgnoreCase))
            yield return MessageText.Format(BenchUserText.PretendEye);

        if (FindOtherNames(turn) is { Success: true } other)
        {
            var garments = other.Groups["garments"].Value.Split(", ").Select(garment => $"a {garment}");
            var noted = new NotedAsHoles(string.Join(" and ", garments));
            yield return MessageText.Format(NowText.NotedAs, noted);
        }

        if (FindMore(turn) is { Success: true } more)
        {
            var count = new MoreFitHoles(more.Groups["count"].Value);
            yield return MessageText.Format(NowText.MoreFit, count);
        }

        if (turn.SeenNow.Length > 0)
        {
            var answer = new SeenNowHoles(turn.SeenNow);
            if (!said.Contains(Clock.Match(turn.SeenNow).Value, StringComparison.Ordinal))
                yield return string.IsNullOrWhiteSpace(said)
                    ? MessageText.Format(NowText.YesSeen, answer)
                    : turn.SeenNow;
            if (turn.IsYesSaid && turn.SeenBefore.Length > 0) yield return turn.SeenBefore;
        }
        else if (turn.SeenBefore.Length > 0)
        {
            if (!said.Contains(turn.SeenBefore, StringComparison.Ordinal)) yield return turn.SeenBefore;
        }
        else if (turn.HasReadSensors && tellLastSeen() is { Length: > 0 } seen && !TellsLastSeen(said, seen))
            yield return seen;
    }

    /// <summary>Whether the answer has it already, by its time, since it may say who in other words.</summary>
    private static bool TellsLastSeen(string said, string seen) =>
        said.Contains(Clock.Match(seen).Value, StringComparison.Ordinal) &&
        said.Contains("last saw", StringComparison.OrdinalIgnoreCase);

    /// <summary>Whether the camera itself is among what is pretend, and not only a part of a real Eye.</summary>
    private static bool IsPretend(string health) => health.Split('\n').Any(line =>
        line.StartsWith(Pretend, StringComparison.Ordinal) &&
        line[Pretend.Length..].TrimEnd('.').Split(", ").Contains(Camera));

    /// <summary>The tool's own line of how many photos more fit.</summary>
    private static Regex More { get; } = new(Regex.Escape(
            MessageText.Format(KeptPhotoMessage.More, new MorePhotosHoles(0, 0)).Split('0')[0]) + @"(?<count>\d+)",
        RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    /// <summary>The tool's own line of the garments with another name.</summary>
    private static Regex OtherNames { get; } = new(Regex.Escape(
            MessageText.Format(KeptPhotoMessage.OtherNames, new OtherNamesHoles(Hole)).Split(Hole)[0]) +
        @"(?<garments>[\w, ]+)\.", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    [GeneratedRegex(@"\d{2}:\d{2}")]
    private static partial Regex Clock { get; }
}
