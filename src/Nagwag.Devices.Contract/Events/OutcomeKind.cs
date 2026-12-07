using LouisAgent.Choices;

namespace Nagwag.Devices.Contract.Events;

/// <summary>What was decided about an event the camera made, each with the name it travels by.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public enum OutcomeKind
{
    /// <summary>The event was accepted for a closer look.</summary>
    [WireName("accepted")] Accepted,

    /// <summary>The event was confirmed real.</summary>
    [WireName("confirmed")] Confirmed,

    /// <summary>The closer look couldn't confirm it.</summary>
    [WireName("not_confirmed")] NotConfirmed,

    /// <summary>A danger was confirmed for the event.</summary>
    [WireName("danger_confirmed")] DangerConfirmed,

    /// <summary>The event reached its final word on the siren's board, and is over.</summary>
    [WireName("finished")] Finished
}
