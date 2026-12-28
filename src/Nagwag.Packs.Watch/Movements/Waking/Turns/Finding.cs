using System.Text.Json.Serialization;

namespace Nagwag.Packs.Watch.Movements.Waking.Turns;

/// <summary>What the AI's turn came to, as it says itself, so code never has to guess it from its words.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
[JsonConverter(typeof(JsonStringEnumConverter<Finding>))]
public enum Finding
{
    /// <summary>The person should read its answer.</summary>
    SomethingNew,

    /// <summary>It saw what is there, and none of it is worth telling, or all is as it last told the person.</summary>
    NothingNew,

    /// <summary>It couldn't see enough to say.</summary>
    CannotTell
}
