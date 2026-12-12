using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Contract.State;
using Nagwag.Devices.Contract.Tools;
using Nagwag.Devices.Service.Messages.Gate;
using Nagwag.Devices.Service.Messages.Gate.Holes;
using Nagwag.Devices.Service.Messages.Lights;
using Nagwag.Devices.Service.Messages.Lights.Holes;
using Nagwag.Devices.Service.Tests.Lights;
using static Nagwag.Devices.Contract.State.OperatingState;

namespace Nagwag.Devices.Service.Tests.Gate;

/// <summary>
/// The gate decides the lights' one tool by the action its argument asks: the off is let in in all nine states,
/// whatever the lights' health, and the on only in Verification with the lights ok. Each call goes through the real
/// gate and tool to the pretend lights' real driver, the camera walked to its state by its own inputs.
/// </summary>
public sealed class LightsGateTests
{
    private static readonly string Tool = DeviceTool.InfraredSetIllumination.Wire();

    /// <summary>The camera's nine states.</summary>
    private static IEnumerable<OperatingState> NineStates => Enum.GetValues<OperatingState>();

    /// <summary>With the lights marked down, the off is let in and switches them off, in every state.</summary>
    [TestCaseSource(nameof(NineStates))]
    public async Task TheLightsOff_IsLetIn_InEveryState_WhateverTheLightsHealth(OperatingState state)
    {
        await using var rig = await LightsRig.StartAsync();
        rig.Register.MarkDown(DevicePart.InfraredLights, PartReason.ProtectionLockout);
        rig.WalkTo(state);
        var set = new IlluminationSetHoles(LightsOutput.Off.Wire());

        var result = await rig.CallAsync(LightsOutput.Off);

        Assert.Multiple(() =>
        {
            Assert.That(Enum.GetValues<OperatingState>(), Has.Length.EqualTo(9));
            Assert.That(result.IsError, Is.Not.True, LightsRig.TextOf(result));
            Assert.That(LightsRig.TextOf(result),
                Is.EqualTo(MessageText.Format(LightsToolMessage.IlluminationSet, set)));
        });
    }

    /// <summary>
    /// With the lights ok, the on lights them in Verification, and is refused in every other state, naming it, with
    /// nothing lit.
    /// </summary>
    [TestCaseSource(nameof(NineStates))]
    public async Task TheLightsOn_IsLetIn_OnlyInVerification(OperatingState state)
    {
        await using var rig = await LightsRig.StartAsync();
        rig.WalkTo(state);
        var notNow = new StateRefusedHoles(Tool, state);
        var set = new IlluminationSetHoles(LightsOutput.On.Wire());
        var expected = state == Verification
            ? MessageText.Format(LightsToolMessage.IlluminationSet, set)
            : MessageText.Format(GateToolMessage.StateRefused, notNow);

        var result = await rig.CallAsync(LightsOutput.On);

        Assert.Multiple(() =>
        {
            Assert.That(LightsRig.TextOf(result), Is.EqualTo(expected));
            Assert.That(rig.Hardware.IsLit, Is.EqualTo(state == Verification));
        });
    }

    /// <summary>In Verification with the lights not ok, the on is refused, naming them, and nothing is lit.</summary>
    [Test]
    public async Task TheLightsOn_InVerification_WithTheLightsNotOk_IsRefused()
    {
        await using var rig = await LightsRig.StartAsync();
        rig.WalkTo(Verification);
        rig.Register.MarkDown(DevicePart.InfraredLights, PartReason.ProtectionLockout);
        var part = new PartNotOkHoles("infrared_lights", "unavailable", "protection_lockout");
        var notOk = new PartsNotOkHoles(Tool, MessageText.Format(GateToolMessage.PartNotOk, part));

        var result = await rig.CallAsync(LightsOutput.On);

        Assert.Multiple(() =>
        {
            Assert.That(LightsRig.TextOf(result), Is.EqualTo(MessageText.Format(GateToolMessage.PartsNotOk, notOk)));
            Assert.That(rig.Hardware.IsLit, Is.False);
        });
    }
}
