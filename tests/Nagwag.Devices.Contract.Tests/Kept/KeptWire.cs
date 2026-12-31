using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nagwag.Devices.Contract.Tests.Kept;

/// <summary>
/// How these records are written and read here, as strictly as a note in an answer: a name that is missing or unknown
/// is refused.
/// </summary>
internal static class KeptWire
{
    /// <summary>The one set of options.</summary>
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Strict)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false) }
    };
}
