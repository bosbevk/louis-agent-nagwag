using LouisAgent.Choices;

namespace Nagwag.Devices.Service.Lights;

/// <summary>Who asked for a switch of the lights, as the lights' log names them.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum LightsRequester
{
    /// <summary>A caller of the lights' tool.</summary>
    [WireName("caller")] Caller,

    /// <summary>The camera's own controller.</summary>
    [WireName("controller")] Controller
}
