using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Testing;
using Nagwag.Bench.Testing.Eye;
using Nagwag.Bench.Testing.Model;

namespace Nagwag.Devices.Service.IntegrationTests.BenchCli.Evals;

/// <summary>
/// Stands in for what a person keeps on their machine for the bench's command line: user secrets a test writes, in a
/// folder of its own. While it stands nobody's real secrets or photos are looked at, and none of this machine's own
/// settings count.
/// </summary>
internal sealed class PersonsSettings : IDisposable
{
    /// <summary>Stands in for a person's key.</summary>
    public const string StandInKey = "no-real-key";

    /// <summary>The setting a person keeps their key in.</summary>
    public const string KeySetting = "Llm:Profiles:anthropic:ApiKey";

    /// <summary>The setting that holds the hash of the tools a person accepted.</summary>
    public static readonly string HashSetting = EyeTools.MovingHashSetting;

    /// <summary>Where the system looks for user secrets, as a variable of the process.</summary>
    private const string SecretsRoot = "APPDATA";

    /// <summary>Where the command line keeps its photos, as a variable of the process.</summary>
    private const string PhotosRoot = "LOCALAPPDATA";

    /// <summary>The name the command line's secrets are kept under.</summary>
    private const string SecretsName = "nagwag-bench-cli";

    /// <summary>
    /// The settings a machine may hold for a real run, by how their variables start. .NET reads either form of a name.
    /// </summary>
    private static readonly string[] SettingPrefixes =
    [
        "Agent__", "Agent:", "Llm__", "Llm:", "McpServers__", "McpServers:", "EyeWithMotors__", "EyeWithMotors:",
        "EyeWithoutMotors__", "EyeWithoutMotors:", "EyeParts__", "EyeParts:", "Pictures__", "Pictures:",
        "KeptPhotos__", "KeptPhotos:"
    ];

    private readonly Dictionary<string, string?> _before = [];

    /// <summary>
    /// Writes these as the person's secrets, over what every test wants: a model the test plays, 20 rand to the dollar
    /// from a file and not from the network, and logs in the test's own folder.
    /// </summary>
    public PersonsSettings(Dictionary<string, string?> settings)
    {
        var rates = Path.Combine(Root, "rates.json");
        File.WriteAllText(rates, """{"as_of":"2026-12-22","base":"USD","source":"a test","rates":{"ZAR":20}}""");
        var secrets = new Dictionary<string, string?>
        {
            ["Llm:Profiles:anthropic:Provider"] = ScriptedProvider.ProviderName,
            ["Agent:RatesUrl"] = "",
            ["Agent:RatesFile"] = rates,
            ["Agent:LogDirectory"] = Logs
        };
        foreach (var (name, value) in settings)
            secrets[name] = value;

        Directory.CreateDirectory(Path.GetDirectoryName(SecretsFile)!);
        File.WriteAllText(SecretsFile, JsonSerializer.Serialize(secrets));

        foreach (var name in OwnSettings())
            Set(name, null);
        Set(SecretsRoot, Root);
        Set(PhotosRoot, Root);
        // A variable, which a program started from here is checked for, and which wins over any settings file.
        Set("KeptPhotos__Folder", Path.Combine(Root, "events"));
    }

    /// <summary>The folder all of it is in.</summary>
    public string Root { get; } = Directory.CreateTempSubdirectory("persons-settings-").FullName;

    /// <summary>The file that stands in for the person's user secrets.</summary>
    public string SecretsFile => Path.Combine(Root, "Microsoft", "UserSecrets", SecretsName, "secrets.json");

    /// <summary>The folder the person's logs go to.</summary>
    public string Logs => Path.Combine(Root, "logs");

    /// <summary>
    /// The hash a person would accept for this running Eye's tools, those the committed settings name.
    /// </summary>
    public static Task<string> HashOfAsync(PretendEye eye)
    {
        var committed = new ConfigurationBuilder().AddJsonFile(BenchProgram.PathOf("appsettings.json")).Build();
        return PretendEye.HashOfAsync(eye.Address, EyeTools.FindNames(committed, hasNoMotors: false));
    }

    /// <summary>Every kept record of a run, oldest first.</summary>
    public string[] FindRecords() => Directory.Exists(Logs)
        ? [.. Directory.GetFiles(Logs, "*move-9-degrees-left.json", SearchOption.AllDirectories).Order()]
        : [];

    /// <summary>Puts this machine's own settings back, and the folder goes.</summary>
    public void Dispose()
    {
        foreach (var (name, value) in _before)
            Environment.SetEnvironmentVariable(name, value);
        Directory.Delete(Root, recursive: true);
    }

    /// <summary>The variables of this process that would count as settings of the program.</summary>
    private static List<string> OwnSettings() =>
    [
        .. Environment.GetEnvironmentVariables().Keys.Cast<string>()
            .Where(name => SettingPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
    ];

    /// <summary>Sets a variable of this process, and remembers what it was.</summary>
    private void Set(string name, string? value)
    {
        // What it was at first, also for one that is cleared and then set.
        _before.TryAdd(name, Environment.GetEnvironmentVariable(name));
        Environment.SetEnvironmentVariable(name, value);
    }
}
