using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;

namespace Nagwag.Bench.Cli.Starting.Sections.Reaching;

/// <summary>
/// Where the program's own line to the Eye goes, and how long it takes its time over it. A blank host or account opens
/// no line. No key and no password is a setting here: ssh uses what the person's own ssh has.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record EyeLineOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "EyeLine";

    /// <summary>The Eye's name or number on the network.</summary>
    public string Host { get; init; } = "nagwag-eye.local";

    /// <summary>The account on the Eye that ssh logs in to.</summary>
    public string Account { get; init; } = "nagwag-eye";

    /// <summary>The port the Eye's service listens on, on the Eye itself.</summary>
    public int EyePort { get; init; } = 5100;

    /// <summary>How long the program waits for the line to answer.</summary>
    public TimeSpan Patience { get; init; } = TimeSpan.FromSeconds(20);

    /// <summary>How long ssh tries to connect.</summary>
    public TimeSpan ConnectTime { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>How often ssh asks a quiet line whether the Eye is still there.</summary>
    public TimeSpan AliveEvery { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>How many of those go unanswered before ssh ends the line.</summary>
    public int AliveMisses { get; init; } = 3;

    /// <summary>The first wait before a dropped line is opened again; each later one is twice the one before.</summary>
    public TimeSpan RetryAfter { get; init; } = TimeSpan.FromSeconds(2);

    /// <summary>The longest of those waits.</summary>
    public TimeSpan RetryAtMost { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// The longest wait between two tries while the chat waits at its start for an Eye that isn't on yet. The first is
    /// <see cref="RetryAfter"/>, and each later one twice the one before.
    /// </summary>
    public TimeSpan StartRetryAtMost { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>Each setting and its range; the two names are held to their own rule once read.</summary>
    private static IReadOnlyList<SettingRule<EyeLineOptions>> Rules =>
    [
        SettingRule<EyeLineOptions>.ForName(nameof(Host)),
        SettingRule<EyeLineOptions>.ForName(nameof(Account)),
        SettingRule<EyeLineOptions>.For(nameof(EyePort), options => options.EyePort, EyeLineRanges.EyePort),
        SettingRule<EyeLineOptions>.For(nameof(Patience), options => options.Patience, EyeLineRanges.Patience),
        SettingRule<EyeLineOptions>.For(nameof(ConnectTime), options => options.ConnectTime, EyeLineRanges.ConnectTime),
        SettingRule<EyeLineOptions>.For(nameof(AliveEvery), options => options.AliveEvery, EyeLineRanges.AliveEvery),
        SettingRule<EyeLineOptions>.For(nameof(AliveMisses), options => options.AliveMisses, EyeLineRanges.AliveMisses),
        SettingRule<EyeLineOptions>.For(nameof(RetryAfter), options => options.RetryAfter, EyeLineRanges.RetryAfter),
        SettingRule<EyeLineOptions>.For(nameof(RetryAtMost), options => options.RetryAtMost, EyeLineRanges.RetryAtMost),
        SettingRule<EyeLineOptions>.For(nameof(StartRetryAtMost), options => options.StartRetryAtMost,
            EyeLineRanges.StartRetryAtMost)
    ];

    /// <summary>
    /// Whether this is a name ssh can only read as a name: letters, digits, dots, hyphens and underscores, and no
    /// hyphen first.
    /// </summary>
    public static bool IsPlainName(string name) =>
        name.Length > 0 && name[0] != '-' &&
        name.All(letter => char.IsAsciiLetterOrDigit(letter) || letter is '.' or '-' or '_');

    /// <summary>The settings, at their defaults where nobody set one.</summary>
    /// <exception cref="DamagedSettingsException">Something written there isn't taken.</exception>
    public static EyeLineOptions ReadFrom(IConfiguration settings)
    {
        var read = SettingsSection.Read(settings, Section, Rules);
        RequirePlain(nameof(Host), read.Host);
        RequirePlain(nameof(Account), read.Account);
        return read;
    }

    private static void RequirePlain(string key, string name)
    {
        if (name.Length == 0 || IsPlainName(name)) return;

        var wrong = new SettingKeyHoles($"{Section}:{key}");
        throw new DamagedSettingsException(SettingUserText.SettingNotAName, wrong);
    }
}
