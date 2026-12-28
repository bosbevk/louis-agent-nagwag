using System.ComponentModel;

namespace Nagwag.Packs.Watch.Messages.HealthTool;

/// <summary>What the AI reads a part of the Eye called.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum HealthPartMessage
{
    [Description("the camera")] Camera,
    [Description("the picture store")] PictureStore,
    [Description("the head")] Head,
    [Description("the motors' power")] MotorPower,
    [Description("the board's power")] BoardPower,
    [Description("the radar")] Radar,
    [Description("the motion sensor")] MotionSensor,
    [Description("the heat camera")] HeatCamera,
    [Description("the sonar")] Sonar,
    [Description("the infrared lights")] InfraredLights,
    [Description("the microphones")] Microphones,
    [Description("the speaker")] Speaker,
    [Description("the link to the siren's board")] BoardLink
}
