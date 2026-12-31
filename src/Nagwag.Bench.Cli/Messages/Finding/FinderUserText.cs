using System.ComponentModel;

namespace Nagwag.Bench.Cli.Messages.Finding;

/// <summary>What the person reads in the chat when nobody finds people for the watch, and when that is over.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum FinderUserText
{
    [Description("The person finder isn't working. I'm still watching without it.")]
    NotWorking,

    [Description("The person finder is working again.")]
    WorksAgain
}
