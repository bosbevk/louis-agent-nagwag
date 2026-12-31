using Nagwag.Devices.Contract.Camera;
using Nagwag.Devices.Contract.Camera.Open;
using Nagwag.Devices.Contract.Time;

namespace Nagwag.Devices.Contract.Testing.Camera.Opening;

/// <summary>What the checks of an open camera do again and again, each wait of it bounded in real time.</summary>
internal static class HeldOpen
{
    /// <summary>How long real time is given for something the test has already decided to happen.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    /// <summary>A moment so far off that it ends nothing in a check that isn't about it.</summary>
    public static SteadyMoment FarOff(ICameraOpeningRig rig) => SteadyMoment.After(TimeSpan.FromHours(1), rig.Clock);

    /// <summary>Opens this camera for a long time and lets its first picture come.</summary>
    public static Task<IOpenCamera> OpenAsync(ICameraOpeningRig rig) => OpenAsync(rig, FarOff(rig));

    /// <summary>Opens this camera until this moment and lets its first picture come.</summary>
    public static async Task<IOpenCamera> OpenAsync(ICameraOpeningRig rig, SteadyMoment until)
    {
        var opening = rig.Opener.OpenAsync(until, CancellationToken.None);
        await rig.SendNextAsync();
        return await opening.WaitAsync(Patience);
    }

    /// <summary>Lets this many more pictures come, with the owner saying each time that it still wants them.</summary>
    public static async Task RunOnAsync(ICameraOpeningRig rig, IOpenCamera held, int pictures)
    {
        for (int sent = 0; sent < pictures; sent++)
        {
            Assert.That(held.HoldOn(FarOff(rig)), Is.True, $"it was still held before picture {sent + 1} of these");
            await rig.SendNextAsync();
        }
    }

    /// <summary>Every picture left to read of a hold that has ended.</summary>
    public static async Task<IReadOnlyList<CameraFrame>> ReadToTheEndAsync(IOpenCamera held)
    {
        using var bound = new CancellationTokenSource(Patience);
        List<CameraFrame> pictures = [];
        await foreach (var picture in held.ReadPicturesAsync(bound.Token)) pictures.Add(picture);
        return pictures;
    }

    /// <summary>What this call threw, or none when it ended well.</summary>
    public static async Task<Exception?> OutcomeOfAsync(Task call)
    {
        try
        {
            await call.WaitAsync(Patience);
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }
}
