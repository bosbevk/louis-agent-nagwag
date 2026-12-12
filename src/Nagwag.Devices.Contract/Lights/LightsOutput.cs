using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Lights;

/// <summary>The lights' output, as switched or as read back.</summary>
public enum LightsOutput
{
    /// <summary>Dark.</summary>
    [WireName("off")] Off,

    /// <summary>Lit.</summary>
    [WireName("on")] On
}
