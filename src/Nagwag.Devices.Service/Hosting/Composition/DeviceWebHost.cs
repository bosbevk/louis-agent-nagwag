namespace Nagwag.Devices.Service.Hosting.Composition;

/// <summary>
/// Makes the web host builder the service starts on. Its settings files are read as it is made and never again, so a
/// wrong value saved while the service runs can't fail its work or its stop.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
internal static class DeviceWebHost
{
    /// <summary>.NET's own switch for reading a changed settings file again, which its host builder looks up.</summary>
    /// <seealso href="https://github.com/dotnet/runtime/blob/v11.0.0/src/libraries/Microsoft.Extensions.Hosting/src/HostingHostBuilderExtensions.cs">where .NET 11's host builder reads it</seealso>
    private const string FollowsChanges = "hostBuilder:reloadConfigOnChange";

    /// <summary>.NET's usual web builder with these arguments, whatever they or the computer's variables ask.</summary>
    public static WebApplicationBuilder CreateBuilder(string[] args)
    {
        // .NET looks the switch up before it reads any settings file, an argument over a variable and the last
        // argument over the others, so ours stands last.
        string[] heard = EndsInANameWithoutValue(args) ? args[..^1] : args;
        return WebApplication.CreateBuilder([.. heard, $"--{FollowsChanges}=false"]);
    }

    /// <summary>
    /// Whether the last argument is a name still waiting for its value. .NET leaves such a one out, but would take an
    /// argument put after it for that value.
    /// </summary>
    private static bool EndsInANameWithoutValue(string[] args)
    {
        // .NET's own reader says so: an argument put last is then no setting of its own.
        const string probe = "probe";
        return new ConfigurationBuilder().AddCommandLine([.. args, $"--{probe}={probe}"]).Build()[probe] is null;
    }
}
