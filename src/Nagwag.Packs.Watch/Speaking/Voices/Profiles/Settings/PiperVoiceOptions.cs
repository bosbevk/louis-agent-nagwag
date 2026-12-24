namespace Nagwag.Packs.Watch.Speaking.Voices.Profiles.Settings;

/// <summary>Where Piper and its voices are on this computer. Both are blank where Piper isn't installed.</summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record PiperVoiceOptions
{
    /// <summary>The full path of the Python that has Piper in it.</summary>
    public string Program { get; init; } = "";

    /// <summary>The full path of the folder the voices were downloaded to.</summary>
    public string VoicesFolder { get; init; } = "";

    /// <summary>
    /// Whether this is a full path on this computer. A drive letter that stands for a folder elsewhere isn't noticed.
    /// </summary>
    internal static bool IsOnThisComputer(string? path)
    {
        if (!Path.IsPathFullyQualified(path ?? ""))
            return false;

        // To Windows \\ starts a path to another computer, and so can \??\, with either kind of slash.
        return path is not ['/' or '\\', '/' or '\\' or '?', ..];
    }

    /// <summary>
    /// Whether a path is given and isn't a full one on this computer. One left blank only means Piper isn't used.
    /// </summary>
    internal static bool IsPathRefused(string? path) => !string.IsNullOrWhiteSpace(path) && !IsOnThisComputer(path);
}
