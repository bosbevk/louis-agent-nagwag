using LouisAgent.Abstractions.Logging;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Nagwag.Bench.Cli.Messages.Holes.Spotter;
using Nagwag.Bench.Cli.Messages.Spotter;
using Nagwag.Bench.Cli.Spotting;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Spotter.RfDetr.Files;

namespace Nagwag.Bench.Cli.Starting.Spotting;

/// <summary>
/// The spotter of one run of the program: made before the chat opens, if the settings want one, and let go after the
/// watching has ended. With none wanted no file of it is opened, nothing is loaded and nothing is said. One that can't
/// be made is said once, and never stops the chat.
/// </summary>
public sealed class SpotterStart : IAsyncDisposable
{
    private readonly ISpotter? _spotter;
    private readonly TimeSpan _lookTime;
    private BoundedSpotter? _opened;

    /// <summary>One with no spotter, and what is said of that.</summary>
    private SpotterStart(string? said) => Said = said;

    /// <summary>One with this spotter.</summary>
    private SpotterStart(ISpotter spotter, SpotterOptions options) : this(MessageText.Format(SpotterUserText.Ready))
    {
        (_spotter, _lookTime) = (spotter, options.LookTime);
        Setup = new SpotterSetup(spotter, options.Profile);
    }

    /// <summary>What the person is told of it at the start; nothing with none wanted.</summary>
    public string? Said { get; }

    /// <summary>What the framework is given of it; none when there is no spotter.</summary>
    public SpotterSetup? Setup { get; }

    /// <summary>
    /// Why one that was wanted couldn't be made, whole and with its folder, as the log has it. It isn't for the chat.
    /// </summary>
    public string? WhyNotMade => NotMade is { } why ? MessageText.Format(SpotterLogMessage.NotMade, why) : null;

    /// <summary>What the log is told of one that couldn't be made; none when it was, or when none was wanted.</summary>
    private SpotterNotMadeHoles? NotMade { get; init; }

    /// <summary>Makes the spotter these settings want, with the real model.</summary>
    /// <param name="settings">The program's settings.</param>
    /// <param name="isWanted">Whether a photo could go to it: they may go to the AI, and it looks by itself.</param>
    /// <exception cref="DamagedSettingsException">A setting of it isn't taken.</exception>
    public static Task<SpotterStart> MakeAsync(IConfiguration settings, bool isWanted) =>
        MakeAsync(settings, isWanted, SpotterModel.MakeAsync, TimeProvider.System);

    /// <summary>The same, with what makes the model and the clock given.</summary>
    internal static async Task<SpotterStart> MakeAsync(IConfiguration settings, bool isWanted,
        Func<ModelSpottingOptions, Task<ISpotter>> make, TimeProvider clock)
    {
        var options = SpotterOptions.ReadFrom(settings);
        if (!options.On || !isWanted) return new SpotterStart(said: null);

        var model = ModelSpottingOptions.ReadFrom(settings, options.Profile);
        // On the pool, since the loading itself waits for nothing and would hold the start past its time.
        var making = Task.Run(() => make(model));
        try
        {
            return new SpotterStart(await making.WaitAsync(model.StartTime, clock), options);
        }
        // Whatever it is: the chat looked at photos before there was a spotter, and does without one.
        catch (Exception failure)
        {
            _ = LetGoWhenItComesAsync(making);
            var off = new SpotterOffHoles(MessageText.Format(SpotterModel.WhyNot(failure)));
            return new SpotterStart(MessageText.Format(SpotterUserText.Off, off))
            {
                NotMade = new SpotterNotMadeHoles(model.Folder, Describe(failure))
            };
        }
    }

    /// <summary>Writes to the log why it couldn't be made, whole, when it couldn't.</summary>
    public void Report(ILogger log)
    {
        if (NotMade is { } why) log.Log(LogLevel.Warning, SpotterLogMessage.NotMade, why);
    }

    /// <summary>
    /// What photos are given to while the chat is open: the agent, one photo at a time and each within its time. None
    /// when there is no spotter.
    /// </summary>
    /// <param name="engines">Gives where the framework makes agents, on the host the setup went to.</param>
    // The limits go round the agent, so the framework's part counts in a look's time, and a photo that comes while
    // another is looked at costs no turn.
    public ISpotter? Open(Func<AgentEngineFactory> engines) =>
        Setup is { } setup
            ? _opened ??= new BoundedSpotter(setup.MakeAgent(engines), _lookTime, TimeProvider.System)
            : null;

    /// <summary>Lets no look start any more and ends the one that runs, and then lets go of what is under it.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_opened is not null) await _opened.DisposeAsync();
        if (_spotter is IAsyncDisposable real) await real.DisposeAsync();
    }

    /// <summary>Lets one go that came after it was given up, since nobody will ever ask it.</summary>
    private static async Task LetGoWhenItComesAsync(Task<ISpotter> making)
    {
        await ((Task)making).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        if (making.IsCompletedSuccessfully && await making is IAsyncDisposable late) await late.DisposeAsync();
    }

    /// <summary>What went wrong, for the log. A file's own fault says neither which nor why in its message.</summary>
    private static string Describe(Exception failure) =>
        failure is PinnedFileException file ? $"{file.Fault}: {file.FileName}" : $"{failure}";
}
