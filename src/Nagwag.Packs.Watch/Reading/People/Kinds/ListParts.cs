using System.Text;
using System.Text.Json;

namespace Nagwag.Packs.Watch.Reading.People.Kinds;

/// <summary>
/// Writes a model's list again without some of its parts, which are read one by one, so a wrong one of those never
/// costs the list.
/// </summary>
internal static class ListParts
{
    /// <summary>These entries as a list, each without the parts by these names.</summary>
    public static string Write(IEnumerable<JsonElement> entries, IReadOnlyCollection<string> without)
    {
        using var list = new MemoryStream();
        using (var writer = new Utf8JsonWriter(list))
        {
            writer.WriteStartArray();
            foreach (var entry in entries) WriteOne(entry, without, writer);
            writer.WriteEndArray();
        }

        return Encoding.UTF8.GetString(list.ToArray());
    }

    /// <summary>One entry without those parts, and one that has no parts as it is.</summary>
    private static void WriteOne(JsonElement entry, IReadOnlyCollection<string> without, Utf8JsonWriter writer)
    {
        if (entry.ValueKind is not JsonValueKind.Object)
        {
            entry.WriteTo(writer);
            return;
        }

        writer.WriteStartObject();
        foreach (var part in entry.EnumerateObject().Where(part => !without.Contains(part.Name))) part.WriteTo(writer);
        writer.WriteEndObject();
    }
}
