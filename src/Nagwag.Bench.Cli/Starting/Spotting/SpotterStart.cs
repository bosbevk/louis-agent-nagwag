using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Hosting;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages.Spotter;
using Nagwag.Bench.Cli.Spotting;
using Nagwag.Packs.Watch.Spotting;

namespace Nagwag.Bench.Cli.Starting.Spotting;

/// <summary>
/// The spotter of one run of the program: made before the chat opens, if the settings want one, and let go after the
/// watching has ended. With none wanted no file of it is opened, nothing is loaded and nothing is said.
/// </summary>
internal sealed class SpotterStart : IAsyncDisposable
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

    /// <summary>Makes the spotter these settings want.</summary>
    /// <param name="settings">The program's settings.</param>
    /// <param name="isWanted">Whether a photo could go to it: they may go to the AI, and it looks by itself.</param>
    /// <param name="make">
    /// Makes the real one on its model's settings, and loads what it needs. None in a version that hasn't got it.
    /// </param>
    /// <exception cref="DamagedSettingsException">A setting of it isn't taken.</exception>
    public static async Task<SpotterStart> MakeAsync(IConfiguration settings, bool isWanted,
        Func<ModelSpottingOptions, Task<ISpotter>>? make)
    {
        var options = SpotterOptions.ReadFrom(settings);
        if (!options.On || !isWanted) return new SpotterStart(said: null);
        if (make is null) return new SpotterStart(MessageText.Format(SpotterUserText.NotHereYet));

        return new SpotterStart(await make(ModelSpottingOptions.ReadFrom(settings, options.Profile)), options);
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
}
