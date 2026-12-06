namespace Nagwag.Devices.Contract.Speech;

/// <summary>
/// The speaker that says a sentence aloud: the pretend one, and later the real one's driver. How much may be said,
/// and how often, is the device service's to hold, not the speaker's.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public interface ISpeaker
{
    /// <summary>
    /// Says the text at this volume, while the caller waits. It completes only once playback has stopped, and a
    /// cancelled one stops the sound before it returns.
    /// </summary>
    Task SpeakAsync(string text, int volumePercent, CancellationToken cancellationToken);
}
