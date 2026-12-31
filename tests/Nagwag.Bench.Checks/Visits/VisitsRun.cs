using System.Diagnostics;
using LouisAgent.Abstractions.Messages;
using LouisAgent.Choices;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Nagwag.Bench.Checks.Evals.Records;
using Nagwag.Bench.Checks.Messages.Holes.Visits;
using Nagwag.Bench.Checks.Messages.Visits;
using Nagwag.Bench.Checks.Visits.Plays;
using Nagwag.Bench.Cli.Starting;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Sections.Agents;
using Nagwag.Bench.Cli.Starting.Sections.Finding;
using Nagwag.Bench.Cli.Warming;
using Nagwag.Bench.Testing;
using Nagwag.Packs.Watch.Reading;
using Nagwag.Packs.Watch.Spotting;
using Nagwag.Packs.Watch.Spotting.Answers;
using Nagwag.Packs.Watch.Spotting.Recovery;
using Nagwag.Testing;

namespace Nagwag.Bench.Checks.Visits;

/// <summary>Plays kept photos through a visit with the real person finder and the model on this computer.</summary>
/// <param name="screen">Where the person reads how it goes.</param>
public sealed class VisitsRun(TextWriter screen)
{
    /// <summary>The longest a run may take.</summary>
    private static readonly TimeSpan Longest = TimeSpan.FromMinutes(10);

    /// <summary>The settings the shortcut with Gemma for both agents lays over the program's own.</summary>
    private const string Laid = "gemma-gemma.json";

    private const string AnyPicture = "src/Nagwag.Devices.Emulators/Camera/Pictures/night-001.jpg";

    /// <summary>Plays them, writes what came of it, and says whether all were played.</summary>
    public async Task<EvalVerdict> RunAsync(AskedVisits asked, CancellationToken stopping)
    {
        var program = new HostApplicationBuilderSettings { ContentRootPath = BenchProgram.Folder };
        var builder = BenchHost.CreateBuilder(out var limits, program, Path.Combine(BenchProgram.Folder, Laid));
        using var model = LocalLooker.TryCreate(builder.Configuration);
        if (model is null) return await StopAsync(VisitsUserText.NotThisComputer);

        await using var finder = PersonFinder.For(builder);
        if (await FindFaultAsync(finder.Fitted.Spotter, stopping) is { } fault)
        {
            var why = new NoFinderHoles(fault.Why.Wire(), fault.Cause?.GetType().Name ?? "none",
                fault.Cause?.Message ?? "");
            await screen.WriteLineAsync(MessageText.Format(VisitsUserText.NoFinder, why));
            return EvalVerdict.Unfinished;
        }

        using var over = CancellationTokenSource.CreateLinkedTokenSource(stopping);
        over.CancelAfter(Longest);
        var looking = AgentsOptions.ReadFrom(builder.Configuration).Looking.Profile;
        var sight = ModelPictures.SightOf(builder.Configuration, looking);
        var player = new VisitPlayer(model, limits, finder.Fitted, sight, NullLogger.Instance);
        var played = new List<PlayedPhoto>();
        try
        {
            if (asked.Way is VisitWay.Together) played.AddRange(await player.PlayAsync(asked.Files, 1, over.Token));
            else
                for (var index = 0; index < asked.Files.Count && !over.IsCancellationRequested; index++)
                    played.AddRange(await player.PlayAsync([asked.Files[index]], index + 1, over.Token));
        }
        catch (OperationCanceledException) when (over.IsCancellationRequested)
        {
            // What was played until then still counts.
        }

        var report = new VisitReport(asked, played);
        await report.SaveAsync(CancellationToken.None);
        await screen.WriteLineAsync(report.Summary);
        return played.Count == asked.Files.Count ? EvalVerdict.Passed : EvalVerdict.Unfinished;
    }

    /// <summary>
    /// Waits until the finder looks, tried on a drawing of ours and on no photo of anybody's. Gives why it never did.
    /// </summary>
    private static async Task<NotSpotted?> FindFaultAsync(ISpotter spotter, CancellationToken stop)
    {
        NotSpotted? last = null;
        (spotter as RecoveringSpotter)?.Prepare();
        var picture = new PictureToRead(await File.ReadAllBytesAsync(RepositoryFolder.PathOf(AnyPicture), stop), null);
        var began = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(began) < RecoveringSpotter.LongestMaking)
        {
            if (await spotter.LookAsync(new PhotoToSpot(1, picture, null), stop) is not NotSpotted fault) return null;
            last = fault;
            await Task.Delay(TimeSpan.FromSeconds(0.5), stop);
        }

        return last;
    }

    private async Task<EvalVerdict> StopAsync(VisitsUserText why)
    {
        await screen.WriteLineAsync(MessageText.Format(why));
        return EvalVerdict.Unfinished;
    }
}
