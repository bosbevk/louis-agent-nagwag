using LouisAgent.Abstractions.Guardrails.Frames;
using LouisAgent.Abstractions.Messages;
using Nagwag.Packs.Watch.Messages.EventTool;
using Nagwag.Packs.Watch.Messages.EventTool.Holes;
using Nagwag.Packs.Watch.Movements.Keeping.Finding.Pictures;

namespace Nagwag.Packs.Watch.Movements.Keeping.Finding.Tools;

/// <summary>What the AI reads once it asked for kept photos.</summary>
internal static class KeptPhotoWords
{
    /// <summary>What became of these photos, each on a line with what fits, and what isn't among them.</summary>
    public static string Tell(KeptPhotoMessage what, FoundPhotos found)
    {
        var lines = found.Photos.Select(photo =>
            photo.Words.Length == 0 ? photo.TellWhich() : $"{photo.TellWhich()}: {photo.Words}");
        // A page of the look-up's own size is far more than so few lines need.
        var list = EventPages.Cut([.. lines], page: 1).Text;
        var source = new OutsideSource(OutsideSourceKind.ToolResult, nameof(KeptPhotoTools.ShowKeptPhotos));
        var framed = new OpenedPhotosHoles(new OutsideText(source, list).Framed());
        return string.Join('\n', [MessageText.Format(what, framed), .. TellMissing(found)]);
    }

    /// <summary>Why there is none to open, and how many can't be told of.</summary>
    /// <param name="found">What the look gave.</param>
    /// <param name="isForOne">Whether one photo was asked for by its number.</param>
    public static string TellNone(FoundPhotos found, bool isForOne)
    {
        var why = (found.How, isForOne) switch
        {
            (EventLookUp.NoSuchEvent, _) => MessageText.Format(EventToolMessage.NoSuchEvent),
            (not EventLookUp.Read, _) => MessageText.Format(EventToolMessage.CantBeRead),
            (_, true) => MessageText.Format(KeptPhotoMessage.NoSuchPhoto),
            _ => MessageText.Format(KeptPhotoMessage.NoneFound)
        };
        return string.Join('\n', [why, .. TellMissing(found)]);
    }

    /// <summary>A line for each kind of photo that isn't among them.</summary>
    private static IEnumerable<string> TellMissing(FoundPhotos found)
    {
        var names = new OtherNamesHoles(string.Join(", ", found.OtherNames));
        if (found.OtherNames.Count > 0) yield return MessageText.Format(KeptPhotoMessage.OtherNames, names);
        var more = new MorePhotosHoles(found.More, found.MoreMoments);
        if (found.More > 0) yield return MessageText.Format(KeptPhotoMessage.More, more);
        if (found.NotRead > 0) yield return Count(KeptPhotoMessage.NotRead, found.NotRead);
        if (found.Lost is { } lost) yield return Count(KeptPhotoMessage.Lost, lost);
        if (found.Unreadable > 0) yield return Count(KeptPhotoMessage.Unreadable, found.Unreadable);
    }

    private static string Count(KeptPhotoMessage what, int count)
    {
        var many = new HowManyHoles(count);
        return MessageText.Format(what, many);
    }
}
