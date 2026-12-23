using System.Text.Json;
using System.Text.Json.Serialization;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Checks.Messages;

namespace Nagwag.Bench.Checks.Evals.Records;

/// <summary>
/// Writes a run out as its file keeps it, and reads a kept one back whole. What a run came to is in the file for a
/// person to read, and is worked out again when it is read.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON goes through records</seealso>
public static class KeptRuns
{
    /// <summary>
    /// The one set of options for a run's file: laid out for a person, a choice by its name. A name it doesn't know,
    /// one it misses, one written twice and a null are each refused, all but a null in a list.
    /// </summary>
    private static readonly JsonSerializerOptions Kept = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
        WriteIndented = true,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true
    };

    /// <summary>The run as its file holds it.</summary>
    public static string Write<TRun>(TRun run) where TRun : IKeptRun<TRun> => JsonSerializer.Serialize(run, Kept);

    /// <summary>
    /// The run this file holds. A file that lacks something the run needs, or holds something no run has, is refused
    /// whole with a <see cref="JsonException"/>, which says where.
    /// </summary>
    public static TRun Read<TRun>(string path) where TRun : class, IKeptRun<TRun>
    {
        var words = File.ReadAllText(path);
        var run = JsonSerializer.Deserialize<TRun>(words, Kept);

        // A file of nothing but "null" gives no run and no fault. A null in a list gives a run with a hole in it.
        using var file = JsonDocument.Parse(words);
        var place = run is null ? "$" : FindNull(file.RootElement, "$");
        return place is null
            ? run!
            : throw new JsonException(MessageText.Format(ChecksUserText.NullInRun), place, null, null);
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
