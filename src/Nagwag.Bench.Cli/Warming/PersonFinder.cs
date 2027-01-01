using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Starting.Sections.Finding;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Recovery;
using Nagwag.Spotter.RfDetr;

namespace Nagwag.Bench.Cli.Warming;

/// <summary>
/// The program that finds people on the watch's photos, on this computer alone. It is loaded beside the chat, and
/// while it isn't there, or when it breaks, the watch goes on without it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed class PersonFinder : IAsyncDisposable
{
    private readonly RecoveringSpotter _spotter;
    private readonly FinderNews _news = new();

    /// <summary>One that nothing is loaded for yet.</summary>
    /// <param name="options">What a person set.</param>
    /// <param name="maybe">What a person set for somebody who only may be there.</param>
    /// <param name="programsFolder">The program's own folder.</param>
    public PersonFinder(SpotterOptions options, MaybePersonOptions maybe, string programsFolder)
    {
        var (folder, limits) = (options.FindFolder(programsFolder), options.ToFinderLimits());
        _spotter = new RecoveringSpotter(null,
            async stop => await RfDetrSpotterMaker.MakeAsync(folder, limits, _news.HearWarmUp, stop),
            options.LongestLook, _news.Hear, TimeProvider.System);
        Fitted = new FittedSpotter(_spotter, options.ToWatchLimits() with { Maybe = maybe.ToLimits() });
    }

    /// <summary>What the watch looks with.</summary>
    public FittedSpotter Fitted { get; }

    /// <summary>The one for this program, by its settings and its folder.</summary>
    public static PersonFinder For(IHostApplicationBuilder builder) =>
        new(SpotterOptions.ReadFrom(builder.Configuration), MaybePersonOptions.ReadFrom(builder.Configuration),
            builder.Environment.ContentRootPath);

    /// <summary>
    /// Begins to load it when this pack looks at photos by itself. Nobody waits for it, and what becomes of it goes to
    /// this log and, when the person has to know, to the chat.
    /// </summary>
    public void StartFor(WatchPack pack, ILogger log, Action<string> say)
    {
        if (!pack.AwakeToolsets.Contains(WatchPack.Looking)) return;

        _news.TellIn(log, say);
        _spotter.Prepare();
    }

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => _spotter.DisposeAsync();
}
