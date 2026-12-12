using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Messages.Lights.Holes;

namespace Nagwag.Devices.Service.Messages.Lights;

/// <summary>
/// What the lights' tool answers a caller in words once the lights are switched, read by the model that called it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum LightsToolMessage
{
    [Description("The infrared lights are {Output} now.")]
    [Holes(typeof(IlluminationSetHoles))]
    IlluminationSet
}
