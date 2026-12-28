using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.AI;

namespace Nagwag.Devices.Service.Tools.Adjusting.Reading;

/// <summary>
/// How a record of arguments travels: the names its values go by, which must be there, the words a choice may be, and
/// the schema a caller is shown. The schema and the reader both ask here, so neither knows a name the other doesn't.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0041-json-through-records-by-hand-only-for-bytes.md">the framework's ADR 0041: JSON through records</seealso>
internal static class ArgumentForm
{
    /// <summary>What stands between a group's name and a value's, as in focus.mode.</summary>
    private const string PathSeparator = ".";

    /// <summary>
    /// Nothing extra, nothing twice, no number in a text, and only a value marked as required has to be there.
    /// </summary>
    private static readonly JsonSerializerOptions Wire = new(JsonSerializerDefaults.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) },
        RespectRequiredConstructorParameters = false,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver()
    };

    /// <summary>The schema of this record of arguments, which allows no name but its own.</summary>
    public static JsonElement CreateSchemaOf<T>() =>
        AIJsonUtilities.CreateJsonSchema(typeof(T), serializerOptions: Wire);

    /// <summary>The values a group of this type holds, in the schema's order.</summary>
    public static IList<JsonPropertyInfo> ValuesOf(Type group) => Wire.GetTypeInfo(group).Properties;

    /// <summary>The name this property of a record travels by.</summary>
    public static string NameOf(string property) => JsonNamingPolicy.SnakeCaseLower.ConvertName(property);

    /// <summary>A value's full name inside its group, or its own name when the group is the whole call.</summary>
    public static string PathOf(string group, string name) =>
        group.Length == 0 ? name : string.Join(PathSeparator, group, name);

    /// <summary>The words this choice may be, in its own order.</summary>
    public static IReadOnlyList<string> ChoicesOf(Type choice) =>
    [
        .. Enum.GetValuesAsUnderlyingType(choice).Cast<object>()
            .Select(value => JsonSerializer.SerializeToElement(Enum.ToObject(choice, value), choice, Wire).GetString()!)
    ];

    /// <summary>A value of this type from what was sent, once nothing is wrong with it.</summary>
    public static T Read<T>(JsonElement sent) => sent.Deserialize<T>(Wire)!;
}
