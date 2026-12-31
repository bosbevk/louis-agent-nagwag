using LouisAgent.Choices;
using Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Parts;

/// <summary>One field in words, the same in every form of a scene, and who says it.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0040-records-for-values-classes-for-things.md">the framework's ADR 0040: records for values, classes for things</seealso>
internal sealed record SceneField(SceneFieldName Name, string Value, SceneSource SaidBy)
{
    /// <summary>The field as the text has it, such as "Stands on: grass".</summary>
    public string Tell()
    {
        var name = Name.Wire().Replace('_', ' ');
        return $"{char.ToUpperInvariant(name[0])}{name[1..]}: {Value}";
    }
}
