using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Config;
using LouisAgent.Core.Config.Settings;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Checks.Messages;
using Nagwag.Bench.Checks.Messages.Holes;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Testing;

namespace Nagwag.Bench.Checks.Evals;

/// <summary>
/// The settings every paid model of this program runs on, the agent's and the judge's: the command line's own, with a
/// person's key, but for where a run is kept, what a spending limit needs and the currency a cost is shown in.
/// </summary>
public static class EvalsSettings
{
    /// <summary>What the usage ledger calls this program, and its folder among the logs.</summary>
    public const string Name = "evals";

    /// <summary>The setting that says where the logs go.</summary>
    private const string LogDirectory = "Agent:LogDirectory";

    /// <summary>The repository's logs, seen from the command line's folder. Git leaves them out.</summary>
    private const string UsualLogs = "../../logs";

    /// <summary>The setting that says where the prices are.</summary>
    private const string PricesFile = "Agent:PricesFile";

    /// <summary>The setting that says where the framework keeps its recordings.</summary>
    private const string ReplayDirectory = "Agent:ReplayDirectory";

    /// <summary>What stands where a key would, for an agent that asks no model.</summary>
    private const string? NoKey = "no key: this is a replay";

    /// <summary>
    /// The folder a run is kept in, with its logs: the evals' own, in the command line's logs folder.
    /// </summary>
    public static string Folder
    {
        get
        {
            using var settings = CreateBuilder().Configuration;
            return settings[LogDirectory]!;
        }
    }

    /// <summary>
    /// The folder a run of the judge is kept in, apart from the plays, so neither can be taken for the other.
    /// </summary>
    public static string JudgedFolder => Path.Combine(Folder, "judged");

    /// <summary>
    /// The command line's own host builder, wherever this program was started: its folder holds the settings and its
    /// name finds the user secrets, which .NET reads only in Development.
    /// </summary>
    public static HostApplicationBuilder CreateBuilder() => CreateBuilder(out _);

    /// <summary>The same builder, with the chat's limits read as it is made.</summary>
    internal static HostApplicationBuilder CreateBuilder(out ChatLimits limits)
    {
        var asTheCommandLine = new HostApplicationBuilderSettings
        {
            ApplicationName = typeof(BenchComposition).Assembly.GetName().Name,
            ContentRootPath = BenchProgram.Folder,
            EnvironmentName = Environments.Development
        };
        var builder = BenchHost.CreateBuilder(out limits, asTheCommandLine);
        var given = builder.Configuration[LogDirectory];
        // Left blank it would be the command line's own folder, where git takes every file.
        var folder = Path.Combine(PathFrom(string.IsNullOrWhiteSpace(given) ? UsualLogs : given), Name);
        var forARun = new Dictionary<string, string?>
        {
            [LogDirectory] = folder,
            [PricesFile] = PathFrom(builder.Configuration[PricesFile] ?? ""),
            // Always set: with nowhere to look for a recording, a replay would ask the real model.
            [ReplayDirectory] = Path.Combine(folder, "recordings"),
            ["Agent:UsageLedger"] = "true",
            ["Agent:DisplayCurrency"] = "ZAR"
        };
        // Every part, whatever the person's own Eye has, so a run is offered the same tools on every computer.
        builder.Configuration.AddInMemoryCollection(forARun).AddInMemoryCollection(EyeParts.EveryPartSettings);
        return builder;
    }

    /// <summary>
    /// What to lay over these settings so that no model in them has a person's key. Each gets words in its place, since
    /// a provider that is given no key at all may look for one elsewhere on the machine.
    /// </summary>
    public static Dictionary<string, string?> WithoutKeys(IConfiguration settings)
    {
        var models = ConfigurationPath.Combine(CoreSettingsBinding.LlmSection, nameof(LlmSettings.Profiles));
        return settings.GetSection(models).GetChildren()
            .ToDictionary(model => ConfigurationPath.Combine(model.Path, nameof(LlmOptions.ApiKey)), _ => NoKey);
    }

    /// <summary>
    /// What a run can't start without, in words that say how to fix it; none when nothing is missing.
    /// </summary>
    public static string? FindWhatIsMissing()
    {
        using var settings = CreateBuilder().Configuration;
        if (!BenchComposition.HasModel(settings)) return MessageText.Format(SettingUserText.NoModelChosen);
        if (BenchComposition.FindWhyItCantTalk(settings) is { } silent) return silent;
        if (BenchComposition.FindWrongAddress(settings) is { } wrong) return wrong;
        if (BenchComposition.FindMissingKey(settings) is not { } setting) return null;

        var noKey = new NoKeyHoles(setting);
        return MessageText.Format(ChecksUserText.NoKey, noKey);
    }

    /// <summary>The full path a setting means, seen from the command line's own folder.</summary>
    private static string PathFrom(string given) => Path.GetFullPath(given, BenchProgram.Folder);
}
