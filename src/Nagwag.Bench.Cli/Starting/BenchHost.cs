using LouisAgent.Core.Config.Settings;
using LouisAgent.Core.Hosting.Builder.ProgramFiles;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Cli.Messages.Holes;
using Nagwag.Bench.Cli.Starting.Sections;
using Nagwag.Packs.Watch.Health;
using Nagwag.Packs.Watch.Photos;
using Nagwag.Packs.Watch.Reading;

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
    /// <summary>
    /// .NET's usual builder and the chat's limits, read together before anything is asked of the Eye.
    /// </summary>
    /// <exception cref="DamagedSettingsException">
    /// One of those files can't be read as settings, the program's own isn't there, or a setting of the model, the
    /// agent or the chat's limits holds something it doesn't take.
    /// </exception>
    public static HostApplicationBuilder CreateBuilder(out ReadingLimits reading, out PhotoLimits photos,
        out EyeHealthLimits health, HostApplicationBuilderSettings? settings = null)
    {
        HostApplicationBuilder builder;
        try
        {
            builder = Host.CreateApplicationBuilder(settings);
        }
        catch (InvalidDataException damaged)
        {
            throw new DamagedSettingsException(damaged);
        }

        // The file comes first: without it other settings look wrong that aren't.
        RequireFile(builder.Environment);
        RequireReadable(builder.Configuration);
        // Our own sections too, so a wrong number is told before anything is asked of the Eye.
        reading = PictureReadingOptions.ReadFrom(builder.Configuration).ToLimits();
        photos = EyePhotosOptions.ReadFrom(builder.Configuration).ToLimits();
        health = EyeHealthOptions.ReadFrom(builder.Configuration).ToLimits();
        return builder;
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
