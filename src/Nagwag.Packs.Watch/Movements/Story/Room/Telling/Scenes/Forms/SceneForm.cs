using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Forms;

/// <summary>In which form a scene is written. Each holds the same.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum SceneForm
{
    /// <summary>Plain text.</summary>
    [WireName("text")] Text,

    /// <summary>JSON.</summary>
    [WireName("json")] Json,

    /// <summary>A drawing.</summary>
    [WireName("svg")] Svg
}
