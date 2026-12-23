using LouisAgent.Core.Mcp;

namespace Nagwag.Bench.Testing.Eye;

/// <summary>
/// The bench's own waits for the Eye, cut short, so an answer that never comes is given up on before the Eye itself
/// gives up on the turn and says so.
/// </summary>
public static class ShortWaits
{
    /// <summary>
    /// The settings that cut them, by their names. The call's stays the longer, as the framework wants it.
    /// </summary>
    public static Dictionary<string, string?> Settings => new()
    {
        [$"{McpServerLimits.Section}:{nameof(McpServerLimits.ConnectTimeout)}"] = "00:00:01",
        [$"{McpServerLimits.Section}:{nameof(McpServerLimits.CallTimeout)}"] = "00:00:02"
    };
}
