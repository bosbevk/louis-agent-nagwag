using System.Text.Json;
using ModelContextProtocol.Protocol;
using Nagwag.Devices.Contract.Kept;
using Nagwag.Devices.Contract.Kept.Reading;
using Nagwag.Packs.Watch.Photos.Failures;

namespace Nagwag.Packs.Watch.Photos.Streaming.Reading;

/// <summary>One read of the Eye's queue: its photos and gaps in order, and where to read on.</summary>
/// <param name="Start">The start of the Eye these numbers are of.</param>
/// <param name="Parts">The photos and the gaps, by number.</param>
/// <param name="ReadUpTo">The last number it covers; none when the Eye took nothing yet.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record KeptGroup(StartName Start, IReadOnlyList<StreamPart> Parts, KeptNumber? ReadUpTo)
{
    /// <summary>What the list of the photos' facts is called in an answer.</summary>
    private static readonly string Pictures = JsonNamingPolicy.CamelCase.ConvertName(nameof(KeptGroupReply.Pictures));

    /// <summary>
    /// The group in this answer. One whose numbers aren't in order, that repeats one the reader has, or whose photos
    /// don't go with its facts is a failure, and one bad photo costs that photo alone.
    /// </summary>
    /// <param name="answer">What the Eye answered.</param>
    /// <param name="address">The queue that was read, which names each photo.</param>
    /// <param name="after">The number it was read after; none when it was read from the first.</param>
    public static KeptGroup Of(ReadResourceResult answer, KeptAddress address, KeptNumber? after)
    {
        if (answer.Contents.FirstOrDefault() is not TextResourceContents facts) throw Unusable();

        var told = ReadFacts(facts.Text);
        if (answer.Contents.Count - 1 != told.Pictures.Count) throw Unusable();

        // The photos stand behind the facts, in the same order.
        var photos = told.Pictures.Zip(answer.Contents.Skip(1), (one, picture) => ReadPhoto(one, picture, address));
        StreamPart[] parts = [.. photos.Concat(told.Gaps.Select(StreamPart.Of)).OrderBy(part => part.Number.Place)];
        return AreInOrder(parts, told, after) ? new KeptGroup(told.Start, parts, told.ReadUpTo) : throw Unusable();
    }

    /// <summary>
    /// The answer to where the queue ends, which is the last number alone. One of this start that has anything else in
    /// it is a failure, and one of another start is that one's first group.
    /// </summary>
    /// <param name="answer">What the Eye answered.</param>
    /// <param name="address">The queue that was asked about.</param>
    /// <param name="start">The start whose end was asked for.</param>
    public static KeptGroup EndOf(ReadResourceResult answer, KeptAddress address, StartName start)
    {
        var group = Of(answer, address, after: null);
        return group.Start != start || group.Parts.Count == 0 ? group : throw Unusable();
    }

    /// <summary>The photo of these facts, or that it can't be used.</summary>
    private static StreamPart ReadPhoto(KeptFacts facts, ResourceContents content, KeptAddress address)
    {
        // Under another name it may be another photo's picture, so nothing of the group can be trusted.
        if (content is not BlobResourceContents picture || picture.Uri != address.WriteNameOf(facts.Number))
            throw Unusable();

        var photo = TakenPicture.TryRead(picture, facts.Bytes, said: "", facts.Strip, facts.TakenAtUtc);
        return photo is null
            ? StreamPart.OfUnusable(facts.Number)
            : StreamPart.Of(facts.Number, photo with { IsLightUnsettled = !facts.IsLightSettled },
                TimeSpan.FromMilliseconds(facts.AgeMilliseconds));
    }

    /// <summary>
    /// Whether every number is of this start and comes once, after the last one the reader has and up to where the
    /// group says it goes.
    /// </summary>
    private static bool AreInOrder(IReadOnlyList<StreamPart> parts, KeptGroupReply told, KeptNumber? after)
    {
        var start = told.Start;
        if (told.ReadUpTo is { } end && end.Start != start) return false;

        // A start that isn't the reader's counts from its own first number.
        var last = after is not null && after.Start == start ? after.Place : 0;
        foreach (var part in parts)
        {
            if (part.Number.Start != start || part.Number.Place <= last) return false;

            last = part.Last.Place;
        }

        return told.ReadUpTo is { } upTo ? upTo.Place >= last : parts.Count == 0;
    }

    /// <summary>The facts, as strictly as the Eye writes them.</summary>
    private static KeptGroupReply ReadFacts(string text)
    {
        try
        {
            return JsonSerializer.Deserialize<KeptGroupReply>(text, WatchWire.Options) ?? throw Unusable();
        }
        // A number or a gap the contract refuses throws as it is made. Its words may be the Eye's.
        catch (Exception wrong) when (wrong is JsonException or ArgumentException)
        {
            throw LacksAFact(text) ? new OlderEyeException() : Unusable();
        }
    }

    /// <summary>Whether a photo lacks one of its facts, as those of an Eye with an older program do.</summary>
    private static bool LacksAFact(string text)
    {
        try
        {
            using var told = JsonDocument.Parse(text);
            if (told.RootElement.ValueKind is not JsonValueKind.Object ||
                !told.RootElement.TryGetProperty(Pictures, out var pictures) ||
                pictures.ValueKind is not JsonValueKind.Array) return false;

            var names = WatchWire.Options.GetTypeInfo(typeof(KeptFacts)).Properties.Select(fact => fact.Name).ToArray();
            return pictures.EnumerateArray().Any(one => one.ValueKind is JsonValueKind.Object &&
                                                        names.Any(name => !one.TryGetProperty(name, out _)));
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static PhotoFailedException Unusable() => new(PhotoFailure.NotAPhoto);
}
