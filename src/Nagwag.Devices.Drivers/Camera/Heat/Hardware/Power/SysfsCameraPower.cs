namespace Nagwag.Devices.Drivers.Camera.Heat.Hardware.Power;

/// <summary>
/// Whether the camera on this Pi has its power, as the kernel says of the chip in it. It only reads, and a machine
/// without such a camera simply can't tell.
/// </summary>
/// <remarks>
/// Adapter, over the folder in which the Linux kernel lists every chip that the camera's own driver looks after. The
/// kernel cuts that chip's power by itself a while after its last picture, and says so in a small file beside it.
/// </remarks>
/// <seealso href="https://github.com/torvalds/linux/blob/master/Documentation/ABI/testing/sysfs-devices-power">the kernel's page on that file</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
public sealed class SysfsCameraPower : ICameraPower
{
    /// <summary>The folder where the kernel lists the chips of the Eye's kind of camera.</summary>
    internal const string KernelFolder = "/sys/bus/i2c/drivers/imx708";

    /// <summary>How the camera chip's name ends: its address. The wire it is on comes first, and may change.</summary>
    private const string Address = "-001a";

    private readonly string _folder;
    private readonly Func<string, string> _readText;

    /// <summary>This Pi's own camera. Nothing is read yet.</summary>
    public SysfsCameraPower() : this(KernelFolder, File.ReadAllText)
    {
    }

    /// <summary>The camera listed in this folder, whose files are read with this.</summary>
    internal SysfsCameraPower(string folder, Func<string, string> readText) =>
        (_folder, _readText) = (folder, readText);

    /// <inheritdoc />
    // The kernel answers on the caller's own thread, and nothing can call it off once it is asked.
    public Task<CameraPowerStatus> ReadStatusAsync(CancellationToken cancellationToken) =>
        cancellationToken.IsCancellationRequested
            ? Task.FromCanceled<CameraPowerStatus>(cancellationToken)
            : Task.FromResult(ReadStatus());

    /// <summary>Reads the kernel's word on the one camera there is.</summary>
    private CameraPowerStatus ReadStatus()
    {
        try
        {
            // Two of them, and one that is off would say nothing of the other.
            string[] cameras = [.. Directory.EnumerateDirectories(_folder, $"*{Address}")];
            return cameras is [var only]
                ? StatusIn(_readText(Path.Combine(only, "power", "runtime_status")))
                : CameraPowerStatus.NotKnown;
        }
        catch (Exception unread) when (unread is IOException or UnauthorizedAccessException)
        {
            // Not there, not ours to read, or an error the kernel gave in place of a word.
            return CameraPowerStatus.NotKnown;
        }
    }

    /// <summary>
    /// What the kernel's word means. A chip that is on its way off may still have its power, so only the one word that
    /// says it is off does.
    /// </summary>
    private static CameraPowerStatus StatusIn(string text) => text switch
    {
        "active\n" => CameraPowerStatus.On,
        "suspended\n" => CameraPowerStatus.Off,
        _ => CameraPowerStatus.NotKnown
    };
}
