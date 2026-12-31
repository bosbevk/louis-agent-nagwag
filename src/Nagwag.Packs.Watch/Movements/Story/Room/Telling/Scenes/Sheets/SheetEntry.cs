using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Entries;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Sheets;

/// <summary>One of a scene in words.</summary>
/// <param name="Entry">Who or what it is, for where and how it is drawn.</param>
/// <param name="Fields">All its fields, the time it was seen first.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SheetEntry(ISceneEntry Entry, IReadOnlyList<SceneField> Fields)
{
    /// <summary>All of it on one line, such as "P1: sure, here since 14:02:04. Place: middle."</summary>
    public string Tell()
    {
        var start = $"{Entry.Id.Tell()}: {Entry.Certainty.Wire()}, {Fields[0].Value}";
        return string.Join(' ', Fields.Skip(1).Select(field => field.Tell()).Prepend(start).Select(one => $"{one}."));
    }
}
