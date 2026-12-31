using LouisAgent.Choices;

namespace Nagwag.Packs.Watch.Movements.Waking.Words.Helpers;

/// <summary>Who finds something in a photo before anybody answers, by the name the person reads.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum HelperName
{
    /// <summary>The person finder on this computer.</summary>
    [WireName("RF-DETR")] PersonFinder,

    /// <summary>The model that looks at the photos.</summary>
    [WireName("Looking agent")] LookingAgent
}
