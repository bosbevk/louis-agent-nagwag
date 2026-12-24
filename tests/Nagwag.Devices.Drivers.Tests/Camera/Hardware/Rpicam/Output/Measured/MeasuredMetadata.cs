namespace Nagwag.Devices.Drivers.Tests.Camera.Hardware.Rpicam.Output.Measured;

/// <summary>
/// What the real camera on the Eye printed after two of its pictures, whole and unchanged, in the files beside this
/// one. The still utility was run by hand for both on the Eye's Raspberry Pi, on 24 December 2026.
/// </summary>
internal static class MeasuredMetadata
{
    /// <summary>After a picture that looked for focus and found it, on things about 40 cm away in daylight.</summary>
    public static byte[] Found => Read("found.txt");

    /// <summary>After an ordinary picture, its lens held at its usual place.</summary>
    public static byte[] Ordinary => Read("ordinary.txt");

    /// <summary>The file's bytes, which the build copies beside the tests.</summary>
    private static byte[] Read(string file)
    {
        string folder = Path.Combine("Camera", "Hardware", "Rpicam", "Output", "Measured");
        return File.ReadAllBytes(Path.Combine(TestContext.CurrentContext.TestDirectory, folder, file));
    }
}
