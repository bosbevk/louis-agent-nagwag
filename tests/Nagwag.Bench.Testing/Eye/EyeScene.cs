using LouisAgent.Choices;

namespace Nagwag.Bench.Testing.Eye;

/// <summary>
/// What a pretend Eye stands in when a conversation starts, each with the name the eval file knows it by.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0043-repeated-names-are-enums.md">the framework's ADR 0043: repeated names are enums</seealso>
public enum EyeScene
{
    /// <summary>
    /// The radar sees someone 4 metres away and the camera has noticed, so it may turn and take pictures.
    /// </summary>
    [WireName("someone noticed")] SomeoneNoticed,

    /// <summary>Both sensors work and sense nothing, and the camera only watches.</summary>
    [WireName("nobody there")] NobodyThere,

    /// <summary>The radar is broken and gives no reading, and the camera watches with its heat sensor alone.</summary>
    [WireName("radar down")] RadarDown,

    /// <summary>Someone was noticed, and a turn is done but its answer never comes.</summary>
    [WireName("answer lost")] AnswerLost
}
