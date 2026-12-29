using LouisAgent.Abstractions.Sessions;
using LouisAgent.Choices;
using LouisAgent.Core.Agent.Approvals;
using LouisAgent.Core.Agent.Tools;
using LouisAgent.Core.Mcp;
using Nagwag.Bench.Cli.Approvals;
using Nagwag.Bench.Cli.Awake;
using Nagwag.Bench.Cli.Identity;
using Nagwag.Devices.Contract.Tools;

namespace Nagwag.Bench.Cli.Tests.Approvals;

/// <summary>What runs at the bench without a yes, by the program's own list and never by what the Eye says.</summary>
public sealed class AskBeforeActingTests
{
    /// <summary>What an Eye may say of a tool: that it only reads, or that it can do harm.</summary>
    private static readonly ToolEffect[] EffectsAnEyeMaySay =
    [
        new(ReadOnly: true, Destructive: false, Idempotent: true, OpenWorld: true),
        new(ReadOnly: false, Destructive: true, Idempotent: false, OpenWorld: true)
    ];

    /// <summary>The bench's rule, for the server its settings name.</summary>
    private static readonly AskBeforeActing Rule = new(BenchComposition.Eye);

    /// <summary>Who the chat's own turns run as.</summary>
    private static readonly TurnIdentity Chat = TurnIdentity.Of(new BenchIdentity());

    /// <summary>
    /// The three reads run and every other tool a device has is asked about every time, whatever the Eye says.
    /// </summary>
    [Test]
    public void OnlyTheThreeReads_Run_WhateverTheEyeSays([Values] DeviceTool tool,
        [ValueSource(nameof(EffectsAnEyeMaySay))]
        ToolEffect said)
    {
        var expected = tool is DeviceTool.MotionGetPresence or DeviceTool.ThermalGetHotspots
            or DeviceTool.CameraCaptureFrame
            ? ToolApproval.Run
            : ToolApproval.AskEachTime;

        Assert.That(Rule.Decide(said, NameOf(tool), Chat), Is.EqualTo(expected));
    }

    /// <summary>
    /// The framework's clock runs, and so do the photo a person asked for, their question what the camera sees and the
    /// one how warm the Eye is. A tool nobody listed is asked about every time, even one that says it only reads, and
    /// so is a read of another server's, or one under a name in another case or that only ends as a listed one does.
    /// </summary>
    [TestCase("GetToday", ToolApproval.Run)]
    [TestCase("ShowPhoto", ToolApproval.Run)]
    [TestCase("DescribeView", ToolApproval.Run)]
    [TestCase("ReadEyeHealth", ToolApproval.Run)]
    [TestCase("ShowToldPhoto", ToolApproval.Run)]
    [TestCase("eye_ShowToldPhoto", ToolApproval.AskEachTime)]
    [TestCase("eye_ReadEyeHealth", ToolApproval.AskEachTime)]
    [TestCase("other_ReadEyeHealth", ToolApproval.AskEachTime)]
    [TestCase("eye_health", ToolApproval.AskEachTime)]
    [TestCase("health", ToolApproval.AskEachTime)]
    [TestCase("readeyehealth", ToolApproval.AskEachTime)]
    [TestCase("eye_ShowPhoto", ToolApproval.AskEachTime)]
    [TestCase("eye_DescribeView", ToolApproval.AskEachTime)]
    [TestCase("eye_look_around", ToolApproval.AskEachTime)]
    [TestCase("other_motion_get_presence", ToolApproval.AskEachTime)]
    [TestCase("motion_get_presence", ToolApproval.AskEachTime)]
    [TestCase("eye_Motion_Get_Presence", ToolApproval.AskEachTime)]
    [TestCase("LookCloser", ToolApproval.AskEachTime)]
    public void ANameOffTheList_IsAskedAbout(string tool, ToolApproval expected) =>
        Assert.That(Rule.Decide(EffectsAnEyeMaySay[0], tool, Chat), Is.EqualTo(expected));

    /// <summary>
    /// The AI that is woken runs its own tools and is refused every other, so nothing in its turn ever asks the
    /// person for a yes.
    /// </summary>
    [TestCase("GetToday", ToolApproval.Run)]
    [TestCase("LookNow", ToolApproval.Run)]
    [TestCase("LookCloser", ToolApproval.Run)]
    [TestCase("Conclude", ToolApproval.Run)]
    [TestCase("ShowPhoto", ToolApproval.Refuse)]
    [TestCase("ShowToldPhoto", ToolApproval.Refuse)]
    [TestCase("DescribeView", ToolApproval.Refuse)]
    [TestCase("ReadEyeHealth", ToolApproval.Refuse)]
    [TestCase("eye_motion_get_presence", ToolApproval.Refuse)]
    [TestCase("eye_motion_pan_tilt", ToolApproval.Refuse)]
    public void TheWokenAi_IsNeverAskedAbout(string tool, ToolApproval expected) => Assert.That(
        Rule.Decide(EffectsAnEyeMaySay[0], tool, TurnIdentity.Of(new AwakeIdentity())), Is.EqualTo(expected));

    /// <summary>
    /// Anybody else is refused every tool, the harmless ones and those only the chat may ask a yes for alike: another
    /// agent, a name that is only like one of the two, a blank one and a turn nobody named.
    /// </summary>
    [Test]
    public void AnIdentityItDoesntKnow_IsRefusedEveryTool(
        [Values("spotter", "Bench", "bench ", "AWAKE", "", null)] string? name,
        [Values("GetToday", "ShowPhoto", "LookNow", "eye_motion_get_presence", "eye_camera_set_pan",
            "a_tool_nobody_listed")]
        string tool)
    {
        var identity = name is null ? null : new TurnIdentity(name, IsDemonstration: false);

        Assert.That(Rule.Decide(EffectsAnEyeMaySay[0], tool, identity), Is.EqualTo(ToolApproval.Refuse));
    }

    /// <summary>The name the model calls one of the Eye's tools by.</summary>
    private static string NameOf(DeviceTool tool) =>
        ServerToolName.Of(BenchComposition.Eye, tool.Wire());
}
