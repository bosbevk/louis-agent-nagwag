using Nagwag.Devices.Service.Hosting.Logging;

namespace Nagwag.Devices.Service.Hosting;

/// <summary>
/// Builds a device and runs it to its end, over a console that never fails a write. A run that fails, or never got a
/// device, ends the program with a failing code, though nobody reads its last words.
/// </summary>
public static class DeviceRun
{
    /// <summary>The code a failed run ends the program with.</summary>
    private const int Failed = 1;

    /// <summary>How long the last words may take, since an output nobody reads would hold them for ever.</summary>
    private static readonly TimeSpan LastWordsBound = TimeSpan.FromSeconds(2);

    /// <summary>Builds a device, runs it until it is asked to stop or fails, and lets it go either way.</summary>
    public static async Task RunToItsEndAsync(Func<DeviceHost> build)
    {
        try
        {
            // Before the device is built, since its log takes the console as it finds it then.
            UnfailingWriter.WrapTheConsole();

            // Built in here, so a setting refused before there is a device ends the program as any failure does,
            // never as a crash. The device's own stop and its letting go are both over before a failure leaves this
            // block, so the end below cuts neither short.
            await using var device = build();
            await device.RunAsync();
        }
        catch (Exception failure)
        {
            // Everything that touches the console is on another thread, so a stuck one can't hold this one.
            var lastWords = Task.Run(() => Console.Error.WriteLine(failure));
            await Task.WhenAny(lastWords, Task.Delay(LastWordsBound));

            // A plain return would still wait for any thread a driver that didn't stop left behind.
            Environment.Exit(Failed);
        }
    }
}
