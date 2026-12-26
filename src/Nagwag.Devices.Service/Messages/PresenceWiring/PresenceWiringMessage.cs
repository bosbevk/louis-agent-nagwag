using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.PresenceWiring.Holes;

namespace Nagwag.Devices.Service.Messages.PresenceWiring;

/// <summary>Why the presence sensors' wiring was refused as the service started.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum PresenceWiringMessage
{
    [Description("""
        The heat sensor's pin PresenceWiring:HeatSensorPin is {Value}, and only the board's GPIO pins 2 to 27 can be
        used: 0 and 1 are kept for a HAT's memory chip, and the others aren't on the header. So the device service did
        not start.
        """)]
    [Holes(typeof(HeatSensorPinUnusableHoles))]
    HeatSensorPinUnusable,

    [Description("""
        The radar's output pin PresenceWiring:RadarOutPin is {Value}, and only the board's GPIO pins 2 to 27 can be
        used: 0 and 1 are kept for a HAT's memory chip, and the others aren't on the header. So the device service did
        not start.
        """)]
    [Holes(typeof(RadarOutPinUnusableHoles))]
    RadarOutPinUnusable,

    [Description("""
        The heat sensor and the radar's output line are both set to pin {Pin} in PresenceWiring:HeatSensorPin and
        PresenceWiring:RadarOutPin, and one pin can't serve two lines, so the device service did not start.
        """)]
    [Holes(typeof(PinsEqualHoles))]
    PinsEqual,

    [Description("""
        The radar's serial port PresenceWiring:RadarPortName is empty, and the radar can't be reached without the name
        of the port it is wired to, so the device service did not start.
        """)]
    RadarPortNameBlank
}
