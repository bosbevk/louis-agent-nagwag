using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Movements.Story.Room.Telling.Scenes.Choices;

/// <summary>Who says a part of a scene.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
internal enum SceneSource
{
    /// <summary>The program, from times and places, so it stands as a fact.</summary>
    [WireName("program")] Program,

    /// <summary>RF-DETR, which finds where people, animals and things are.</summary>
    [WireName("rf_detr")] RfDetr,

    /// <summary>The Looking agent, a model that may be wrong.</summary>
    [WireName("looking_agent")] LookingAgent
}
