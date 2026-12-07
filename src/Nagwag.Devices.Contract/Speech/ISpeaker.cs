using Nagwag.Devices.Contract.Health;

namespace Nagwag.Devices.Contract.Speech;

/// <summary>
/// The speaker that says an utterance aloud: the pretend one, and later the real one's driver. How much may be said,
/// and how often, is the device service's to hold, not the speaker's.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ISpeaker : IReportsHealth
{
    /// <summary>
    /// Says the text at this volume, while the caller waits, and completes normally only once all of it was said.
    /// A cancellation that cuts it short stops the sound, waits until the speaker is silent, and then throws
    /// <see cref="OperationCanceledException"/>, so a cut-off is never taken for a whole utterance.
    /// </summary>
    Task SpeakAsync(string text, int volumePercent, CancellationToken cancellationToken);
}
