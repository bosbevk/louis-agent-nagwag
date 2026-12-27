using Nagwag.Devices.Drivers.Camera.Heat;

namespace Nagwag.Devices.Drivers.Tests.Camera.Heat.Sharing;

/// <summary>
/// Each way the camera can be started ends its rest first, so the heat never thinks that it rests while it works, and
/// the first number after a long rest is worth what it should be.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class ProgramsEndTheRestTests
{
    /// <summary>What starts a program of the camera.</summary>
    public enum Program
    {
        /// <summary>The still that proves the driver as it starts.</summary>
        StartsProof,

        /// <summary>The still that tries a camera which failed.</summary>
        Trial,

        /// <summary>A photo somebody asked the driver for.</summary>
        CallersPhoto,

        /// <summary>The same photo, of a camera that can open and is at rest.</summary>
        CallersPhotoUnopened,

        /// <summary>A proof that opens such a camera.</summary>
        ProofThatOpens,

        /// <summary>An opening of it, to stay open.</summary>
        Opening
    }

    /// <summary>
    /// The camera was too warm and has rested for 5 minutes. As its hardware is called that rest is over, and the 44 it
    /// then says is enough to be well again.
    /// </summary>
    [Test]
    public async Task EveryProgram_EndsTheRestBeforeItBegins([Values] Program program)
    {
        var camera = new WarmCamera();
        await (program switch
        {
            Program.StartsProof => camera.ProveAtTheStartAsync(),
            Program.Trial => camera.TakeTrialAsync(),
            Program.CallersPhoto => camera.TakePhotoAsync(),
            Program.CallersPhotoUnopened => camera.TakePhotoUnopenedAsync(),
            Program.ProofThatOpens => camera.ProveByOpeningAsync(),
            Program.Opening => camera.OpenAsync(),
            _ => throw new ArgumentOutOfRangeException(nameof(program))
        });

        // Nobody hands in what an opening's pictures say yet, so after one the camera is as warm as it was.
        var stage = program is Program.Opening ? HeatStage.Warm : HeatStage.Normal;
        Assert.Multiple(() =>
        {
            Assert.That(camera.RestAsCalled, Is.EqualTo(new TimeSpan?[] { null }), "the rest as it is called");
            Assert.That(camera.Heat.JudgeNow(), Is.EqualTo(stage));
        });
    }
}
