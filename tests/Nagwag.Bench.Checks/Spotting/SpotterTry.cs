using System.Globalization;
using LouisAgent.Core.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Nagwag.Bench.Checks.Evals;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Looks;
using Nagwag.Bench.Cli;
using Nagwag.Bench.Cli.Spotting;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Spotting;
using Nagwag.Bench.Testing.Photos;

namespace Nagwag.Bench.Checks.Spotting;

/// <summary>
/// "spotter &lt;folder&gt;": has the spotter look at each photo of a folder, put together and opened as the
/// chat does it, so each photo is a whole turn of the framework. It asks no other model, reaches no Eye and
/// sends nothing anywhere.
/// </summary>
/// <param name="limits">The chat's limits, which the program is put together with.</param>
/// <param name="screen">Where the person reads how it goes.</param>
public sealed class SpotterTry(ChatLimits limits, TextWriter screen)
{
    /// <summary>The settings with the spotter on, whatever the person's own say, since this run asks for it.</summary>
    public static IConfiguration SwitchOn(IConfiguration settings) => new ConfigurationBuilder()
        .AddConfiguration(settings)
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            [$"{SpotterOptions.Section}:{nameof(SpotterOptions.On)}"] = "true"
        })
        .Build();

    /// <summary>How often to go through the folder: what is typed after it, once when nothing is, or none.</summary>
    /// <param name="words">What was typed: the folder, and maybe a number.</param>
    public static int? ReadRounds(string[] words) => words switch
    {
        [_] => 1,
        [_, var typed] when int.TryParse(typed, NumberStyles.None, CultureInfo.InvariantCulture, out var rounds)
            && rounds > 0 => rounds,
        _ => null
    };

    /// <summary>Looks at them all, and says whether each was looked at.</summary>
    /// <param name="asked">The photos.</param>
    /// <param name="rounds">How often to go through them.</param>
    /// <param name="start">The spotter, made on these settings. Whoever made it lets it go.</param>
    /// <param name="settings">The settings, with the spotter on.</param>
    /// <param name="stopping">Stops it.</param>
    public async Task<EvalVerdict> RunAsync(AskedPhotos asked, int rounds, SpotterStart start,
        IConfiguration settings, CancellationToken stopping = default)
    {
        if (start.Setup is not { } setup)
        {
            await screen.WriteLineAsync(start.Said);
            await screen.WriteLineAsync(start.WhyNotMade);
            return EvalVerdict.Unfinished;
        }

        using var photos = new PretendPhotos();
        using var host = Build(settings, setup, photos);
        var spotter = start.Open(() => host.Services.GetRequiredService<AgentHostContext>().Engines)!;
        return await new SpottedPhotos(spotter, screen).LookAsync(asked.Files, rounds, stopping);
    }

    /// <summary>
    /// The chat's own program round this spotter, with no Eye to reach, no key, and no exchange rates to fetch.
    /// </summary>
    private IHost Build(IConfiguration settings, SpotterSetup setup, PretendPhotos photos)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration
            .AddInMemoryCollection(settings.AsEnumerable().Where(setting =>
                setting.Value is not null && !setting.Key.StartsWith("McpServers:Servers", StringComparison.Ordinal)))
            .AddInMemoryCollection(EvalsSettings.WithoutKeys(settings))
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Agent:RatesUrl"] = "" });
        BenchComposition.AddTo(builder, photos.Folder, photos.Viewer, () => TextWriter.Null, picturesGoToTheAi: true,
            limits, spotter: setup);
        return builder.Build();
    }
}
