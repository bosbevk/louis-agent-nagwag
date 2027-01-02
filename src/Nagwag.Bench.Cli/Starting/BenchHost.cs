using System.Reflection;
using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting.Builder.ProgramFiles;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.EnvironmentVariables;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Messages.Holes;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Parts;
using Nagwag.Bench.Cli.Starting.Sections.Finding;
using Nagwag.Bench.Cli.Starting.Sections.Keeping;
using Nagwag.Bench.Cli.Starting.Sections.Reaching;
using Nagwag.Bench.Cli.Starting.Sections.Scenes;
using Nagwag.Bench.Cli.Starting.Sections.Warming;
using Nagwag.Bench.Cli.Starting.Switches;

namespace Nagwag.Bench.Cli.Starting;

/// <summary>
/// Makes the host builder this command line starts on, and the evals' program with it. Settings that can't be read end
/// in words that say how to mend them and never in what stands in them.
/// </summary>
/// <remarks>
/// Exception shielding. The error for a damaged settings file quotes the rest of that file, and the one for a value its
/// setting doesn't take quotes the value. Either can be a key, and a crash prints all of an error. So both stop here,
/// and one that is safe to show whole goes on in their place.
/// </remarks>
public static class BenchHost
{
    /// <summary>.NET's own switch for reading a changed settings file again, which its host builder looks up.</summary>
    /// <seealso href="https://github.com/dotnet/runtime/blob/v11.0.0/src/libraries/Microsoft.Extensions.Hosting/src/HostingHostBuilderExtensions.cs">where .NET 11's host builder reads it</seealso>
    private const string FollowsChanges = "hostBuilder:reloadConfigOnChange";

    /// <summary>
    /// .NET's usual builder with these settings of its own, or with none, and the chat's limits read with it. Its files
    /// are read as it is made, and never again, so a file changed later counts from the next start.
    /// </summary>
    /// <exception cref="DamagedSettingsException">
    /// One of those files can't be read as settings, the program's own isn't there, a setting of the model, the agent
    /// or the chat's limits holds something it doesn't take, or a section of ours has a setting nobody knows.
    /// </exception>
    /// <param name="limits">The chat's limits.</param>
    /// <param name="settings">Settings of the builder's own.</param>
    /// <param name="laid">A settings file that counts over the program's own; none leaves them as they are.</param>
    public static HostApplicationBuilder CreateBuilder(out ChatLimits limits,
        HostApplicationBuilderSettings? settings = null, string? laid = null)
    {
        var readOnce = ReadingFilesOnce(settings ?? new HostApplicationBuilderSettings());
        HostApplicationBuilder builder;
        try
        {
            builder = Host.CreateApplicationBuilder(readOnce);
            ReadTheirSecrets(builder);
            if (laid is not null) SettingsFile.AddTo(builder, laid);
        }
        catch (InvalidDataException damaged)
        {
            throw new DamagedSettingsException(damaged);
        }

        // The file comes first: without it other settings look wrong that aren't.
        RequireFile(builder.Environment);
        RequireReadable(builder.Configuration);
        // Our own sections too, so a wrong number is told before anything is asked of the Eye.
        limits = ChatLimits.ReadFrom(builder.Configuration);
        PictureSwitches.RequireNoOther(builder.Configuration);
        // Each read for its refusal alone: whoever needs one reads it again from these settings.
        PictureConsent.IsGiven(builder.Configuration);
        PictureConsent.StaysHere(builder.Configuration);
        ModelPictures.RequireReadable(builder.Configuration);
        ModelScenes.RequireReadable(builder.Configuration);
        ModelServers.RequireReadable(builder.Configuration);
        AgentModels.RequireReadable(builder.Configuration);
        ModelWarmthOptions.RequireReadable(builder.Configuration);
        LookSwitch.IsOn(builder.Configuration);
        EyeParts.ReadFrom(builder.Configuration);
        EyeLineOptions.ReadFrom(builder.Configuration);
        SpotterOptions.ReadFrom(builder.Configuration);
        MaybePersonOptions.ReadFrom(builder.Configuration);
        KeptPhotosOptions.ReadFrom(builder.Configuration);
        return builder;
    }

    /// <summary>
    /// .NET reads a person's user secrets in Development alone. A no of theirs counts however the program is run, so in
    /// every other environment they are read here, in the place .NET gives them: before the environment's variables.
    /// </summary>
    /// <seealso href="https://learn.microsoft.com/aspnet/core/security/app-secrets">Microsoft: user secrets</seealso>
    private static void ReadTheirSecrets(HostApplicationBuilder builder)
    {
        if (builder.Environment.IsDevelopment() || builder.Environment.ApplicationName is not { Length: > 0 } name)
            return;

        var theirs = new ConfigurationBuilder();
        try
        {
            theirs.AddUserSecrets(Assembly.Load(new AssemblyName(name)), optional: true, reloadOnChange: false);
        }
        // As .NET has it: a program's name that is no assembly's has no secrets.
        catch (FileNotFoundException)
        {
            return;
        }

        var sources = builder.Configuration.Sources;
        var variables = sources.ToList().FindLastIndex(source =>
            source is EnvironmentVariablesConfigurationSource { Prefix: null or "" });
        foreach (var secrets in theirs.Sources)
            sources.Insert(variables < 0 ? sources.Count : variables, secrets);
    }

    /// <summary>Has .NET read the settings files once, where it would follow every change to them.</summary>
    private static HostApplicationBuilderSettings ReadingFilesOnce(HostApplicationBuilderSettings settings)
    {
        // The framework reads its settings again after these checks, so a file that turned wrong in between would end
        // the program in an error that quotes what stands there.
        var readOnce = new Dictionary<string, string?> { [FollowsChanges] = "false" };
        settings.Configuration ??= new ConfigurationManager();
        settings.Configuration.AddInMemoryCollection(readOnce);
        return settings;
    }

    /// <summary>Checks that the program's own settings file was there to read.</summary>
    private static void RequireFile(IHostEnvironment environment)
    {
        try
        {
            AppSettingsFile.Require(environment);
        }
        catch (InvalidOperationException)
        {
            // The framework's words can't say where this program's own folder is, so ours stand in their place.
            var noFile = new NoSettingsFileHoles(environment.ContentRootPath);
            throw new DamagedSettingsException(noFile);
        }
    }

    /// <summary>Reads the framework's settings as it will itself, so a wrong one is found here.</summary>
    private static void RequireReadable(IConfiguration settings)
    {
        try
        {
            CoreSettingsBinding.From(settings);
        }
        // Any failure at all: whichever it is, its words may hold a key.
        catch (Exception refused)
        {
            throw new DamagedSettingsException(FindWrong(settings, refused.Message));
        }
    }

    /// <summary>
    /// The names of the settings these words are about: the one they name, or when they name none, each whose value
    /// they quote.
    /// </summary>
    private static List<string> FindWrong(IConfiguration settings, string words)
    {
        // A section has no value of its own. The framework writes some values in small letters.
        var held = settings.AsEnumerable().Where(setting => setting.Value is not null).ToList();
        bool Says(string piece) => words.Contains(piece, StringComparison.OrdinalIgnoreCase);

        // .NET says where a value stands. The framework's checks say the name before the value, or what it must be.
        var named = held.Where(setting =>
                Says($"at '{setting.Key}'") || Says($"{setting.Key} must ") ||
                Says($"{ConfigurationPath.GetSectionKey(setting.Key)} '{setting.Value}'"))
            .ToList();

        // Many settings are blank or hold one same word, so a value alone says little: it is the last resort.
        var blamed = named.Count > 0 ? named : held.Where(setting => Says($"'{setting.Value}'"));
        return [.. blamed.Select(setting => setting.Key)];
    }
}
