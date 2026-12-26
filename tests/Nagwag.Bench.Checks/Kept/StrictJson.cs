using System.Text.Json;
using System.Text.Json.Serialization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Testing.Messages;

namespace Nagwag.Bench.Checks.Kept;

/// <summary>
/// Writes a file of this program's for a person to read, and reads one back whole or not at all.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON goes through records</seealso>
public static class StrictJson
{
    /// <summary>
    /// The one set of options for such a file: laid out for a person, a choice by its name. A name it doesn't know,
    /// one it misses, one written twice and a null are each refused, all but a null in a list.
    /// </summary>
    private static readonly JsonSerializerOptions Strict = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
        WriteIndented = true,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };

    /// <summary>The words a file of this value holds.</summary>
    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Strict);

    /// <summary>
    /// The value these words hold. Words that lack something it needs, or hold something it has no place for, are
    /// refused whole with a <see cref="JsonException"/>, which says where.
    /// </summary>
    public static T Read<T>(string words) where T : class
    {
        var value = JsonSerializer.Deserialize<T>(words, Strict);

        // Words of nothing but "null" give no value and no fault. A null in a list gives a value with a hole in it.
        using var file = JsonDocument.Parse(words);
        var place = value is null ? "$" : FindNull(file.RootElement, "$");
        return place is null
            ? value!
            : throw new JsonException(MessageText.Format(EvalFileText.NullInAList), place, null, null);
    }

    /// <summary>
    /// The first null in a list from here down, which the serializer lets into one whose type says it holds none.
    /// </summary>
    private static string? FindNull(JsonElement here, string place) => here.ValueKind switch
    {
        JsonValueKind.Array => here.EnumerateArray().Index()
            .Select(one => one.Item.ValueKind == JsonValueKind.Null
                ? $"{place}[{one.Index}]"
                : FindNull(one.Item, $"{place}[{one.Index}]"))
            .FirstOrDefault(found => found is not null),
        JsonValueKind.Object => here.EnumerateObject()
            .Select(one => FindNull(one.Value, $"{place}.{one.Name}"))
            .FirstOrDefault(found => found is not null),
        _ => null
    };
}
