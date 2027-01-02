using System.Diagnostics;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Models;
using Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting;
using static Nagwag.Devices.Service.IntegrationTests.BenchCli.Starting.ChatProgram;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Thinking;

/// <summary>
/// The program as one of its icons starts it, beside the pretend Eye that runs, and which of the Manager's two lanes a
/// request of its came from.
/// </summary>
internal static class IconProgram
{
    /// <summary>What the person types.</summary>
    public const string Question = "Say hello.";

    /// <summary>The tool that ends a turn of the AI that is woken, which no other request offers.</summary>
    private const string Ending = "\"Conclude\"";

    /// <summary>The program with this icon's file, every model it names at a server of the test's.</summary>
    public static async Task<ProcessStartInfo> PrepareAsync(ChatProgram program, string icon, ModelStandIn haiku,
        ModelStandIn other)
    {
        var start = program.PrepareForTheEye(("Llm:Profiles:anthropic:Endpoint", haiku.Address),
            ("Llm:Profiles:sonnet:Endpoint", other.Address), ("Llm:Profiles:sonnet:ApiKey", StandInKey),
            ("Llm:Profiles:gemma:Endpoint", $"{other.Address}/v1"),
            (EyeTools.MovingHashSetting, await HashOfAsync(hasNoMotors: false)),
            ("Pictures:GoToTheAi", "true"), ("Pictures:LookByThemselves", "true"));
        start.ArgumentList.Add("--settings");
        start.ArgumentList.Add(icon);
        return start;
    }

    /// <summary>Whether the watch woke the Manager for this request.</summary>
    public static bool IsWoken(string body) => body.Contains(Ending, StringComparison.Ordinal);

    /// <summary>Whether the person's question brought this request.</summary>
    public static bool IsTyped(string body) => !IsWoken(body) && body.Contains(Question, StringComparison.Ordinal);
}
