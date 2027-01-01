using System.ComponentModel;
using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Agents;
using Nagwag.Bench.Cli.Messages.Holes.Models;

namespace Nagwag.Bench.Cli.Messages;

/// <summary>
/// What the person reads at the start of the models in use: which agent is on which, where one runs and what it can't
/// do.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum ModelUserText
{
    [Description("at Anthropic")] AtAnthropic,

    [Description("in Ollama's cloud")] InOllamasCloud,

    [Description("on this computer")] ThisComputer,

    [Description("at {Host}")]
    [Holes(typeof(ModelHostHoles))]
    AtHost,

    [Description("at an address your settings don't give")]
    AtUnknownAddress,

    [Description("{Place}, and the way there isn't protected")]
    [Holes(typeof(ModelPlaceHoles))]
    WayNotProtected,

    [Description("Nobody has tested how well it sees.")]
    SightUntried,

    [Description("This model can't point at things on a photo.")]
    CantPoint,

    [Description("{Model} can't see pictures, so none goes to it.")]
    [Holes(typeof(ModelHoles))]
    NoneGoes,

    [Description("Looking agent")] LookingAgent,

    [Description("Manager agent")] ManagerAgent,

    [Description("effort {Effort}")]
    [Holes(typeof(AgentEffortHoles))]
    AgentEffort,

    [Description("effort {Woken}, chat {Chat}")]
    [Holes(typeof(TwoEffortsHoles))]
    TwoEfforts,

    [Description("gets no photo")] GetsNoPhoto,

    [Description("{Manager} : {Looking} - louis-agent Eye")]
    [Holes(typeof(AgentPairHoles))]
    WindowOfAPair
}
