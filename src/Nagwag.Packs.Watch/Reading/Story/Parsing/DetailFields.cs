using System.Text.Json;
using Nagwag.Packs.Watch.Reading.People.Details;
using static Nagwag.Packs.Watch.Reading.Story.StoryForm;

namespace Nagwag.Packs.Watch.Reading.Story.Parsing;

/// <summary>Reads somebody's hair, face and age, which are called the same in every form.</summary>
internal static class DetailFields
{
    /// <summary>What this entry says of them. What it leaves out, or says in an odd word, can't be told.</summary>
    public static PersonDetails Read(JsonElement entry, FormFields fields) => new(
        fields.ReadChoice(entry, NameOf(nameof(Person.Hair)), HairKind.CannotTell),
        fields.ReadChoice(entry, NameOf(nameof(Person.Face)), FaceKind.CannotTell),
        fields.ReadChoice(entry, NameOf(nameof(Person.Age)), AgeKind.CannotTell));
}
