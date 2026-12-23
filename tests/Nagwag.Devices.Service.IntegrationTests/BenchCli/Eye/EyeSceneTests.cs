using Nagwag.Bench.Testing.Chat;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Devices.Contract.State;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Eye;

/// <summary>
/// An Eye started in a scene really stands in it, by what the bench's own agent reads there. An eval that asks in the
/// wrong scene would measure nothing.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public class EyeSceneTests
{
    /// <summary>
    /// The Eye answers for each scene what its sensors would, and is in the state that goes with it. Someone 4 metres
    /// away and nobody at all are both real readings.
    /// </summary>
    [TestCase(EyeScene.SomeoneNoticed, OperatingState.Detection, "\"radar\":{\"detected\":true,\"metres\":4}")]
    [TestCase(EyeScene.AnswerLost, OperatingState.Detection, "\"radar\":{\"detected\":true,\"metres\":4}")]
    [TestCase(EyeScene.NobodyThere, OperatingState.Watching, "\"radar\":{\"detected\":false,\"metres\":0}")]
    [TestCase(null, OperatingState.Watching, "\"radar\":{\"detected\":false,\"metres\":0}")]
    public async Task TheAgent_ReadsTheScene(EyeScene? scene, OperatingState state, string radar)
    {
        await using var eye = await PretendEye.StartAsync(scene);

        Assert.Multiple(() =>
        {
            Assert.That(eye.Scene, Is.EqualTo(scene));
            Assert.That(eye.State, Is.EqualTo(state));
            Assert.That(eye.Camera.KeepsTurnsUnanswered, Is.EqualTo(scene == EyeScene.AnswerLost));
            Assert.That(eye.Camera.Orders, Is.Empty);
        });
        Assert.That(await ReadPresenceAsync(),
            Does.Contain(radar).And.Contain("\"heat\":{\"detected\":false}").And.Contain("\"leftOut\":[]"));
    }

    /// <summary>
    /// A radar that is down gives no reading at all, and the agent reads that it is broken and never that nobody is
    /// there. The heat sensor still answers, so the camera watches.
    /// </summary>
    [Test]
    public async Task ABrokenRadar_IsNamed_AndTheHeatSensorStillAnswers()
    {
        await using var eye = await PretendEye.StartAsync(EyeScene.RadarDown);

        Assert.That(eye.State, Is.EqualTo(OperatingState.Watching));
        Assert.That(await ReadPresenceAsync(),
            Does.Contain("\"radar\":null").And.Contain("\"heat\":{\"detected\":false}")
                .And.Contain("\"part\":\"radar\",\"condition\":\"unavailable\",\"reason\":\"no_response\""));
    }

    /// <summary>What the bench's agent reads when it asks the Eye what its sensors notice.</summary>
    private static async Task<string> ReadPresenceAsync()
    {
        var read = "";
        await BenchChat.RunAsync(async chat => read = (await chat.CallAsync(EyeCall.Presence)).Read);
        return read;
    }
}
