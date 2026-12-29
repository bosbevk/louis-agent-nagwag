using System.ComponentModel;

namespace Nagwag.Bench.Cli.Messages.Warming;

/// <summary>
/// What a model is asked so it is ready, where it takes no request without a message. It names no person, no home and
/// no photo.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum WarmingPromptText
{
    [Description("ok")] Ready
}
