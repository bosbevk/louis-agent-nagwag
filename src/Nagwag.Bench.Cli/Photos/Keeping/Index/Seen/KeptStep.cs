using System.Text.Json.Serialization;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Time;
using Nagwag.Packs.Watch.Movements.Recording;
using Nagwag.Packs.Watch.Photos;

namespace Nagwag.Bench.Cli.Photos.Keeping.Index.Seen;

/// <summary>One thing somebody did over a few photos.</summary>
/// <param name="From">When the photo was taken that it starts in, in UTC; none when that isn't known.</param>
/// <param name="To">The same for the photo it is done in.</param>
/// <param name="Who">Who did it, by where they are.</param>
/// <param name="Did">What they did, by a fixed word.</param>
/// <param name="What">What it is about, in the model's words; empty for nothing.</param>
internal sealed record KeptStep(
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset? From,
    [property: JsonConverter(typeof(UtcTimeConverter))]
    DateTimeOffset? To,
    string Who,
    string Did,
    string What)
{
    /// <summary>The steps of an answer about a few photos; none when it isn't one, or couldn't tell.</summary>
    public static IReadOnlyList<KeptStep>? AllOf(WatchPhotoRead read)
    {
        if (read.Action is not { Answer: { } answer } action) return null;

        return
        [
            .. answer.Steps.Select(step => new KeptStep(Find(step.From)?.TakenAt, Find(step.To)?.TakenAt,
                step.Who.Wire(), step.Kind.Wire(), step.What))
        ];

        // The newest photo isn't among the earlier ones, so a number that isn't theirs is its own.
        EyePhoto? Find(long number) =>
            action.Prior.FirstOrDefault(frame => frame.TileNumber == number)?.Photo ??
            (number > action.Prior.Select(frame => frame.TileNumber).DefaultIfEmpty().Max() ? read.Photo : null);
    }
}
