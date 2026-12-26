namespace Nagwag.Devices.Drivers.Stopping;

/// <summary>
/// Lets something of the board go, and waits for it only for a while, so a kernel that doesn't answer never keeps the
/// program from ending.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal static class BoundedRelease
{
    /// <summary>
    /// How long a letting go is waited for. A healthy one may already wait a second for the kernel's files.
    /// </summary>
    public static readonly TimeSpan Longest = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Runs this letting go, and comes back when it is done or after this long. A failure that comes in time is thrown
    /// as it is.
    /// </summary>
    public static void Run(Action letGo, TimeSpan longest)
    {
        // Letting go is the kernel's work too, and a call that hangs there must not hold the caller's thread.
        var lettingGo = Task.Run(letGo);

        // Left alone, it still finishes as soon as the kernel answers.
        if (Task.WaitAny([lettingGo], longest) < 0) return;

        // It has ended by now, so this waits for nothing, and a failure comes out as it was thrown.
        lettingGo.GetAwaiter().GetResult();
    }
}
