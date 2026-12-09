using Nagwag.Devices.Contract.Health;
using Nagwag.Devices.Contract.Lights;
using Nagwag.Devices.Service.Health;

namespace Nagwag.Devices.Service.Lights;

/// <summary>
/// Holds the lights dark for good when the service won't run, through the part calls like every call to a driver, so
/// a fault it reports marks the lights down. A device with no lights has nothing to hold.
/// </summary>
internal sealed class LightsInhibit(IInfraredLights? lights, PartCalls calls)
{
    /// <summary>The parts the inhibit is for.</summary>
    private static readonly DevicePart[] Parts = [DevicePart.InfraredLights];

    /// <summary>Asserts the lights' inhibit, waiting for no other call to the lights.</summary>
    public Task AssertAsync()
    {
        if (lights is null)
            return Task.CompletedTask;

        return calls.RunAsync(Parts, _ =>
        {
            lights.AssertInhibit();
            return Task.CompletedTask;
        }, CancellationToken.None);
    }
}
