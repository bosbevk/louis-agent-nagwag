using System.Reflection;
using LouisAgent.Core.Logging;
using Serilog.Core;
using Serilog.Events;

namespace Nagwag.Bench.Cli.Launching;

/// <summary>
/// Keeps every log line off a published program's screen, which is the chat's alone; the log file has them all. The
/// framework quietens its console to warnings and no further, so its own console level is reached for.
/// </summary>
internal static class QuietConsole
{
    private const string FrameworksLevel = "ConsoleLevel";

    /// <summary>Quietens a published program's console. One run from source says what it always did.</summary>
    public static void KeepIfPublished(string folder)
    {
        if (ProgramFolder.IsFromSource(folder)) return;

        var field = typeof(AgentLogging).GetField(FrameworksLevel, BindingFlags.NonPublic | BindingFlags.Static);
        if (field?.GetValue(null) is not LoggingLevelSwitch level) return;

        // The framework sets the level again as the agent is built, before what it warns of there.
        level.MinimumLevelChanged += (_, _) => Silence(level);
        Silence(level);
    }

    private static void Silence(LoggingLevelSwitch level) => level.MinimumLevel = LevelAlias.Off;
}
