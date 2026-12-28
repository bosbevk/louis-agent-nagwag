using System.Text.Json.Serialization;

namespace Nagwag.Packs.Watch.Photos.Cutting;

/// <summary>How close a place in a photo is looked at.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
[JsonConverter(typeof(JsonStringEnumConverter<Closeness>))]
public enum Closeness
{
    /// <summary>The place with what is around it.</summary>
    WithRoom,

    /// <summary>Hardly more than the place itself.</summary>
    Close
}
