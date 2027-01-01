using LouisAgent.Abstractions.Sessions;
using LouisAgent.Choices;
using LouisAgent.Core.Agent.Approvals;
using LouisAgent.Core.Agent.Tools;
using LouisAgent.Core.Mcp;
using Nagwag.Bench.Cli.Approvals;
using Nagwag.Bench.Cli.Awake;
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

        Assert.That(Rule.Decide(said, NameOf(tool), identity: null), Is.EqualTo(expected));
    }

    /// <summary>With the Eye away only the kept events are looked in, and no yes can be asked for any other.</summary>
    [Test]
    public void WithTheEyeAway_NoToolOfAnEyeRuns([Values] DeviceTool tool,
        [ValueSource(nameof(EffectsAnEyeMaySay))]
        ToolEffect said)
    {
        var rule = new AskBeforeActing(BenchComposition.Eye, () => true);

        Assert.That(rule.Decide(said, NameOf(tool), identity: null), Is.EqualTo(ToolApproval.Refuse));
        foreach (var other in (string[])["ShowPhoto", "DescribeView", "ReadEyeHealth", "AskToldPhoto", "unknown"])
            Assert.That(rule.Decide(said, other, identity: null), Is.EqualTo(ToolApproval.Refuse), other);
        foreach (var kept in (string[])["FindEvents", "ReadEvent", "ShowKeptPhotos", "GetToday"])
            Assert.That(rule.Decide(said, kept, identity: null), Is.EqualTo(ToolApproval.Run), kept);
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
    [TestCase("FindEvents", ToolApproval.Run)]
    [TestCase("ReadEvent", ToolApproval.Run)]
    [TestCase("ShowKeptPhotos", ToolApproval.Run)]
    [TestCase("AskToldPhoto", ToolApproval.Run)]
    [TestCase("eye_AskToldPhoto", ToolApproval.AskEachTime)]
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
        Assert.That(Rule.Decide(EffectsAnEyeMaySay[0], tool, identity: null), Is.EqualTo(expected));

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
    [TestCase("FindEvents", ToolApproval.Refuse)]
    [TestCase("ReadEvent", ToolApproval.Refuse)]
    [TestCase("ShowKeptPhotos", ToolApproval.Refuse)]
    [TestCase("AskToldPhoto", ToolApproval.Refuse)]
    [TestCase("DescribeView", ToolApproval.Refuse)]
    [TestCase("ReadEyeHealth", ToolApproval.Refuse)]
    [TestCase("eye_motion_get_presence", ToolApproval.Refuse)]
    [TestCase("eye_motion_pan_tilt", ToolApproval.Refuse)]
    public void TheWokenAi_IsNeverAskedAbout(string tool, ToolApproval expected) => Assert.That(
        Rule.Decide(EffectsAnEyeMaySay[0], tool, TurnIdentity.Of(new AwakeIdentity())), Is.EqualTo(expected));

    /// <summary>The name the model calls one of the Eye's tools by.</summary>
    private static string NameOf(DeviceTool tool) =>
        ServerToolName.Of(BenchComposition.Eye, tool.Wire());
}
