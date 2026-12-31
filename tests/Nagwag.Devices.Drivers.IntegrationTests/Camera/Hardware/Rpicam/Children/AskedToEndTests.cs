using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Children;
using Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Running;
using Nagwag.Devices.Drivers.ScriptedRpicamStill;

namespace Nagwag.Devices.Drivers.IntegrationTests.Camera.Hardware.Rpicam.Children;

/// <summary>
/// The asking reaches a real program over a real pipe: one that listens ends by itself, and one that doesn't is killed
/// and gone.
/// </summary>
[Category("Integration")]
[NonParallelizable]
public sealed class AskedToEndTests
{
    /// <summary>
    /// A program that reads whole lines gets exactly "x" and a line end, and gets to its own last act.
    /// </summary>
    [Test]
    public async Task AProgramThatListens_EndsByItself()
    {
        using var standIn = new StandInStill(RpicamScenario.EndsWhenAsked);

        var (gone, said, isRunning) = await EndAsync(standIn);

        Assert.Multiple(() =>
        {
            Assert.That(said, Is.EqualTo($"x\n{StillScript.FinishedMark}\n"));
            Assert.That(gone, Is.True);
            Assert.That(isRunning, Is.False, "the program still runs");
        });
    }

    /// <summary>A program that never reads its input is killed, with nothing of its own said, and gone.</summary>
    [Test]
    public async Task AProgramThatIgnoresTheAsking_IsKilled_AndGone()
    {
        using var standIn = new StandInStill(RpicamScenario.Hang);

        var (gone, said, isRunning) = await EndAsync(standIn);

        Assert.Multiple(() =>
        {
            Assert.That(said, Is.Empty);
            Assert.That(gone, Is.True);
            Assert.That(isRunning, Is.False, "the program still runs");
        });
    }

    /// <summary>
    /// A program that had already ended is gone, though its input is broken by then. Nothing is thrown, and the input
    /// is closed with it.
    /// </summary>
    [Test]
    public async Task AProgramThatHadAlreadyEnded_IsGone()
    {
        using var standIn = new StandInStill(RpicamScenario.NoOutput);
        using var reaper = new ChildReaper(RpicamLimits.Provisional, TimeProvider.System);
        var program = new ProcessCameraChild(StandInStill.ProgramFile, [], canBeAsked: true);
        await program.WaitForExitAsync(CancellationToken.None).WaitAsync(StandInStill.Patience);

        bool? gone = null;
        await Assert.ThatAsync(async () => gone = await reaper.EndAsync(program).WaitAsync(StandInStill.Patience),
            Throws.Nothing);

        Assert.That(gone, Is.True);
        // Asked by writing, since a closed pipe on Linux still says that it can be written to.
        Assert.That(() => program.Input?.WriteByte(0), Throws.TypeOf<ObjectDisposedException>(),
            "its input was left open");
    }

    /// <summary>A photo's program has no input of ours, since it can't be asked.</summary>
    [Test]
    public async Task APhotosProgram_HasNoInput()
    {
        using var standIn = new StandInStill(RpicamScenario.NoOutput);
        using var program = new ProcessCameraChild(StandInStill.ProgramFile, []);
        await program.WaitForExitAsync(CancellationToken.None).WaitAsync(StandInStill.Patience);

        Assert.That(program.Input, Is.Null);
    }

    /// <summary>
    /// Starts the stand-in so that it can be asked, ends it once it runs, and gives the answer, all it wrote on its
    /// output, and whether it still runs.
    /// </summary>
    private static async Task<(bool Gone, string Said, bool IsRunning)> EndAsync(StandInStill standIn)
    {
        using var reaper = new ChildReaper(RpicamLimits.Provisional, TimeProvider.System);
        var program = new ProcessCameraChild(StandInStill.ProgramFile, [], canBeAsked: true);
        using var output = new StreamReader(program.Output);
        var said = output.ReadToEndAsync();
        int id = await standIn.ReadIdAsync();

        bool gone = await reaper.EndAsync(program).WaitAsync(StandInStill.Patience);
        string everything = await said.WaitAsync(StandInStill.Patience);
        using var running = standIn.FindRunning(id);
        return (gone, everything, running is not null);
    }
}
