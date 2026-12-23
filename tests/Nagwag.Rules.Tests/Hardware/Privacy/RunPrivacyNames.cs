namespace Nagwag.Rules.Tests.Hardware.Privacy;

/// <summary>Judges a run's file and folder names, which are as public as what the files hold.</summary>
internal static class RunPrivacyNames
{
    private const string Gzip = ".gz";

    private static readonly string[] SecretFiles =
        ["token", "secret", "password", "credentials", "key", "settings", "appsettings"];

    /// <summary>Whether the whole name, without its ending, is one a secret is kept under.</summary>
    public static bool IsNamedForASecret(string file)
    {
        string name = Path.GetFileName(file);
        if (name.EndsWith(Gzip, StringComparison.OrdinalIgnoreCase)) name = name[..^Gzip.Length];
        return SecretFiles.Contains(Path.GetFileNameWithoutExtension(name), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The finding for the first part of a path that holds an address or a radar's name, which gives the path only
    /// up to the part before it.
    /// </summary>
    public static string? FindPrivateName(string path)
    {
        string[] parts = path.Split('/');
        for (int i = 0; i < parts.Length; i++)
        {
            string? kind = KindIn(parts[i]);
            if (kind is not null) return $"{string.Join('/', parts[..i])}: a name in it holds {kind}";
        }

        return null;
    }

    private static string? KindIn(string name)
    {
        if (RunPrivacyLines.HoldsAddress(name)) return RunPrivacyLines.Address;
        return RunPrivacyLines.HoldsRadarName(name) ? RunPrivacyLines.RadarName : null;
    }
}
