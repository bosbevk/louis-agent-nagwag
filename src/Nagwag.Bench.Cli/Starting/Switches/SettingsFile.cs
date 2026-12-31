using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Sections;

namespace Nagwag.Bench.Cli.Starting.Switches;

/// <summary>
/// The start option that names one settings file more, which counts over the program's own. So one program can be
/// started in several ways, each with a small file of its own.
/// </summary>
internal static class SettingsFile
{
    private const string Switch = "--settings";

    /// <summary>The file .NET keeps a person's user secrets in, the only one that isn't the program's own.</summary>
    private const string Secrets = "secrets.json";

    /// <summary>How a key of the usual AI providers begins, wherever it was pasted.</summary>
    private const string KeyBeginning = "sk-";

    /// <summary>How the name of an answer's length ends, which is a number and no secret.</summary>
    private const string Tokens = "Tokens";

    /// <summary>
    /// How the name of a setting that holds a secret ends, but for a number after it. With an s it is a map of them.
    /// </summary>
    private static readonly string[] SecretEndings =
        ["Key", "Hash", "Token", "Secret", "Password", "Passphrase", "Authorization", "ConnectionString"];

    /// <summary>
    /// Takes the option and its file out of the arguments, wherever they stand. It fails when the option has no name
    /// after it, or stands there twice.
    /// </summary>
    public static bool TryTake(string[] args, out string? file, out string[] rest)
    {
        file = null;
        rest = args;
        var at = Array.IndexOf(args, Switch);
        if (at < 0) return true;

        var named = args.ElementAtOrDefault(at + 1);
        rest = [.. args[..at], .. args.Skip(at + 2)];
        if (string.IsNullOrWhiteSpace(named) || rest.Contains(Switch)) return false;

        file = named;
        return true;
    }

    /// <summary>
    /// Lays this file over the program's own settings files, and under the person's secrets, the environment's
    /// variables and the command line. A name alone is looked for in the program's folder.
    /// </summary>
    /// <exception cref="DamagedSettingsException">There is no such file, or a secret stands in it.</exception>
    /// <exception cref="InvalidDataException">It can't be read as settings.</exception>
    public static void AddTo(HostApplicationBuilder builder, string file)
    {
        var path = Path.Combine(builder.Environment.ContentRootPath, file);
        if (!File.Exists(path)) throw new DamagedSettingsException(new SettingsFileNotThereHoles(path));

        var laid = new ConfigurationBuilder().AddJsonFile(path, optional: false, reloadOnChange: false);
        if (FindSecret(laid.Build()) is { } secret)
            throw new DamagedSettingsException(SettingUserText.SecretInSettingsFile, new SettingKeyHoles(secret));

        var sources = builder.Configuration.Sources;
        var own = sources.ToList().FindLastIndex(source =>
            source is JsonConfigurationSource { Path: not Secrets });
        sources.Insert(own + 1, laid.Sources.Single());
    }

    /// <summary>The name of a setting in it that holds a secret; none when there is none.</summary>
    private static string? FindSecret(IConfiguration held)
    {
        // A yes or no is no secret, such as whether an Eye's line carries a token.
        var filled = held.AsEnumerable()
            .Where(setting => !string.IsNullOrWhiteSpace(setting.Value) && !bool.TryParse(setting.Value, out _));
        return filled.Where(setting => IsSecret(setting.Key, setting.Value!)).Select(setting => setting.Key)
            .FirstOrDefault();
    }

    /// <summary>Whether a setting holds a secret, by its name, by the map it stands in, or by what it holds.</summary>
    private static bool IsSecret(string key, string value)
    {
        if (value.TrimStart().StartsWith(KeyBeginning, StringComparison.OrdinalIgnoreCase)) return true;

        var parts = key.Split(ConfigurationPath.KeyDelimiter);
        var isLength = parts[^1].EndsWith(Tokens, StringComparison.OrdinalIgnoreCase) && long.TryParse(value, out _);
        return (isLength ? parts[..^1] : parts).Any(IsSecretName);
    }

    /// <summary>Whether one part of a name says secret, with an s or a number after it too.</summary>
    private static bool IsSecretName(string part)
    {
        var name = part.TrimEnd([.. "0123456789_-"]);
        return SecretEndings.Any(ending => name.EndsWith(ending, StringComparison.OrdinalIgnoreCase) ||
                                           name.EndsWith($"{ending}s", StringComparison.OrdinalIgnoreCase));
    }
}
