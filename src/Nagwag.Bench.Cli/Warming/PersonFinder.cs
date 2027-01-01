using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Starting.Sections.Finding;
using Nagwag.Packs.Watch;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Recovery;
using Nagwag.Spotter.RfDetr;

namespace Nagwag.Bench.Cli.Warming;

/// <summary>
/// The program that finds people on the watch's photos, on this computer alone. The chat waits for it to start, and
/// when it can't, or when it breaks later, the watch goes on without it.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
internal sealed class PersonFinder : IAsyncDisposable
{
    /// <summary>How often it is started before the chat opens without it. A busy PC can spoil one start.</summary>
    private const int TriesAtTheStart = 2;

    private readonly RecoveringSpotter _spotter;
    private readonly FinderNews _news = new();

    /// <summary>One that nothing is loaded for yet.</summary>
    /// <param name="options">What a person set.</param>
    /// <param name="maybe">What a person set for somebody who only may be there.</param>
    /// <param name="programsFolder">The program's own folder.</param>
    public PersonFinder(SpotterOptions options, MaybePersonOptions maybe, string programsFolder)
        : this(options, maybe, MakeFrom(options, programsFolder), TimeProvider.System)
    {
    }

    /// <summary>The same, with the way to make a spotter and the clock given.</summary>
    internal PersonFinder(SpotterOptions options, MaybePersonOptions maybe,
        Func<FinderNews, CancellationToken, Task<ISpotter>> make, TimeProvider clock)
    {
        _spotter = new RecoveringSpotter(null, stop => make(_news, stop), options.LongestLook, _news.Hear, clock);
        Fitted = new FittedSpotter(_spotter, options.ToWatchLimits() with { Maybe = maybe.ToLimits() });
    }

    /// <summary>What the watch looks with.</summary>
    public FittedSpotter Fitted { get; }

    /// <summary>The one for this program, by its settings and its folder.</summary>
    public static PersonFinder For(IHostApplicationBuilder builder) =>
        new(SpotterOptions.ReadFrom(builder.Configuration), MaybePersonOptions.ReadFrom(builder.Configuration),
            builder.Environment.ContentRootPath);

    /// <summary>Whether this pack looks at photos by itself. For any other nothing is loaded.</summary>
    public static bool IsNeededBy(WatchPack pack) => pack.AwakeToolsets.Contains(WatchPack.Looking);

    /// <summary>
    /// Loads it, once more when that fails, and says whether it can look. What becomes of it goes to this log.
    /// </summary>
    public async Task<bool> StartAsync(ILogger log, CancellationToken stop)
    {
        _news.TellIn(log);
        for (var tries = 0; tries < TriesAtTheStart; tries++)
            if (await _spotter.PrepareAsync(stop)) return true;

        return false;
    }

    /// <summary>From now on the person is told here when it isn't working, also of a start that failed.</summary>
    public void SayIn(Action<string> say) => _news.SayIn(say);

    /// <summary>Lets it go.</summary>
    public ValueTask DisposeAsync() => _spotter.DisposeAsync();

    /// <summary>The way to make the real one from the files in its folder, on the card where that works.</summary>
    private static Func<FinderNews, CancellationToken, Task<ISpotter>> MakeFrom(SpotterOptions options,
        string programsFolder)
    {
        var (folder, limits) = (options.FindFolder(programsFolder), options.ToFinderLimits());
        return async (news, stop) => await RfDetrSpotterMaker.MakeWithCardAsync(
            folder, limits, options.Card, news.HearWarmUp, news.HearCard, stop);
    }
}
