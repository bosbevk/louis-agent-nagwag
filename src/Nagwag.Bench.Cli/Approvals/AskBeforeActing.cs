using LouisAgent.Abstractions.Sessions;
using LouisAgent.Choices;
using LouisAgent.Core.Agent.Approvals;
using LouisAgent.Core.Agent.EngineTools.Clock;
using LouisAgent.Core.Agent.Tools;
using LouisAgent.Core.Mcp;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Identity;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Movements.Waking.Told;
using Nagwag.Packs.Watch.Photos.Describing;
using Nagwag.Packs.Watch.Photos.Showing;

namespace Nagwag.Bench.Cli.Approvals;

/// <summary>
/// The bench's rule for what waits for a person's yes: the Eye's three reads, how it is, the photo they asked for, the
/// photo of something the watchman told, their question what the camera sees and the framework's clock run, and
/// anything else is asked about, whatever the Eye says of it. For that question their yes is a setting, which they
/// turned on before the program started.
/// </summary>
/// <remarks>
/// Strategy (Gang of Four), this program's own for the framework's <see cref="IApprovalPolicy"/>. The framework's
/// default goes by what a tool says of itself, and here that is the Eye's word, so an Eye that called a turn a read
/// would be turned with nobody asked.
/// </remarks>
/// <param name="server">The name the settings give the Eye's server, which its tools' names start with.</param>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0138-a-call-waits-for-a-person-bound-to-its-answer.md">the framework's ADR 0138: a call waits for a person, bound to its answer</seealso>
internal sealed class AskBeforeActing(string server) : IApprovalPolicy
{
    /// <summary>The Eye's tools that only read.</summary>
    private static readonly DeviceTool[] Reads =
        [DeviceTool.MotionGetPresence, DeviceTool.ThermalGetHotspots, DeviceTool.CameraCaptureFrame];

    /// <summary>The tools that run without a yes, by the names the model calls them by.</summary>
    private readonly HashSet<string> _runs =
    [
        nameof(ClockTools.GetToday), nameof(PhotoTools.ShowPhoto), nameof(ViewTools.DescribeView),
        nameof(HealthTools.ReadEyeHealth), nameof(ToldPhotoTools.ShowToldPhoto),
        .. Reads.Select(tool => ServerToolName.Of(server, tool.Wire()))
    ];

    /// <summary>
    /// The tools of the AI that is woken. It has no others, and nobody is asked for a yes in its turn, so any other
    /// would be refused.
    /// </summary>
    private static readonly HashSet<string> RunsAwake =
        [nameof(ClockTools.GetToday), WatchPack.LookingTool, WatchPack.CloserTool, WatchPack.EndingTool];

    /// <summary>
    /// In the chat's own turn, runs a tool on the list and asks about any other every time, so no yes to an act
    /// reaches further than its one call. A reading the model asks for beside an act is asked about too, by the
    /// framework and not by this rule, and there a yes may count for the rest of the chat. The AI that is woken has its
    /// own list, and any other agent, or a turn nobody named, gets no tool at all.
    /// </summary>
    public ToolApproval Decide(ToolEffect effect, string tool, TurnIdentity? identity) => identity?.Name switch
    {
        BenchIdentity.IdentityName => _runs.Contains(tool) ? ToolApproval.Run : ToolApproval.AskEachTime,
        AwakeIdentity.IdentityName => RunsAwake.Contains(tool) ? ToolApproval.Run : ToolApproval.Refuse,
        _ => ToolApproval.Refuse
    };
}
