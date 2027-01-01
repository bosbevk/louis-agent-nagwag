using System.Globalization;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Packs.Watch.Marks;
using Nagwag.Packs.Watch.Marks.Telling;
using Nagwag.Packs.Watch.Messages.Scene;
using Nagwag.Packs.Watch.Messages.Scene.Holes;
using Nagwag.Packs.Watch.Movements.Story.Room.Members;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms.Pictured;

/// <summary>
/// The few words on the person's picture, each one of ours. A model's own may be copied from a sign, so none gets here.
/// </summary>
/// <param name="zone">The person's own time zone.</param>
internal sealed class PictureWords(TimeZoneInfo zone)
{
    /// <summary>What belongs to the place and is drawn as a fence.</summary>
    private static readonly string[] Fences = ["fence", "gate", "railing", "palisade", "barrier"];

    /// <summary>What belongs to the place and is drawn as a box, which only its word tells apart.</summary>
    private static readonly string[] Fixed =
    [
        "wall", "hedge", "door", "window", "tree", "bush", "pole", "post", "house", "building", "garage", "bridge"
    ];

    private static readonly ViewArea Anywhere = new(0, 0, 1, 1);

    /// <summary>The title, such as "1 January 2027, 11:44 to 11:45".</summary>
    public string TellTitle(DateTimeOffset from, DateTimeOffset until)
    {
        var day = TimeZoneInfo.ConvertTime(from, zone).ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
        var title = new PictureTitleHoles(day, TellTimes(from, until));
        return MessageText.Format(PictureMessage.Title, title);
    }

    /// <summary>From when until when, or the one time when both are in the same minute.</summary>
    public string TellTimes(DateTimeOffset from, DateTimeOffset until)
    {
        var times = new FromUntilHoles(WriteTime(from), WriteTime(until));
        return times.From == times.Until ? times.From : MessageText.Format(PictureMessage.FromUntil, times);
    }

    /// <summary>What stands beside one, such as "blue shirt" or "dog"; empty for an unknown thing.</summary>
    public static string NameOf(ISceneEntry entry) => entry switch
    {
        ScenePerson { Certainty: SceneCertainty.Maybe } => MessageText.Format(SceneMessage.MaybeAPerson),
        ScenePerson person => person.Looks?.TellClothing() is { Length: > 0 } worn ? worn : person.Word.Wire(),
        SceneAnimal animal => NameMark(MarkKind.Animal, animal.Name),
        SceneThing { Id.Kind: SceneIdKind.Vehicle } vehicle => NameMark(MarkKind.Vehicle, vehicle.Name),
        SceneThing thing => FindFixed(thing.Name) ?? NameThing(thing.Name),
        _ => ""
    };

    /// <summary>Whether it belongs to the place itself, so when it was seen says nothing.</summary>
    public static bool IsFixed(SceneThing thing) => IsFence(thing) || FindFixed(thing.Name) is not null;

    /// <summary>Whether it is drawn as a fence, which needs no word.</summary>
    public static bool IsFence(SceneThing thing) => thing.Id.Kind is SceneIdKind.Thing &&
        Array.Exists(Fences, word => ComparedWords.ShareOne(thing.Name, word));

    private static string? FindFixed(string name) =>
        Array.Find(Fixed, word => ComparedWords.ShareOne(name, word));

    private static string NameThing(string name) =>
        NameMark(MarkKind.Thing, name) is var known && known == MarkKind.Thing.Wire() ? "" : known;

    private static string NameMark(MarkKind kind, string name) =>
        ThingNames.NameOf(new PhotoMark(Anywhere, kind, name, "", null));

    private string WriteTime(DateTimeOffset at) =>
        TimeZoneInfo.ConvertTime(at, zone).ToString("HH:mm", CultureInfo.InvariantCulture);
}
