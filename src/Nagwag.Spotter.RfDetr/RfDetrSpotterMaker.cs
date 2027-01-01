using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Loading;
using Nagwag.Spotter.RfDetr.Native;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Running;
using Nagwag.Spotter.RfDetr.Warming;

namespace Nagwag.Spotter.RfDetr;

/// <summary>Makes the spotter from the files of its folder, or says why it can't be had.</summary>
public static class RfDetrSpotterMaker
{
    /// <summary>The one loading of the real runtime that a program has.</summary>
    internal static RuntimeOnce Real { get; } = new(
        new WindowsRuntimeLoader(), loaded => new NativeOpenVino(loaded), PinnedFiles.Runtime);

    /// <summary>
    /// Checks and loads the runtime in the folder's <c>runtime</c> folder, checks, reads and compiles the model, and
    /// has the new spotter look once at an empty picture, so that the first photo isn't slow.
    /// </summary>
    /// <param name="folder">The folder with the files.</param>
    /// <param name="limits">What the spotter keeps to.</param>
    /// <param name="hear">Hears how that first look went. One that fails makes no spotter.</param>
    /// <param name="cancellationToken">Calls the making off.</param>
    /// <exception cref="PinnedFileException">A file can't be had.</exception>
    public static Task<RfDetrSpotter> MakeAsync(
        string folder, RfDetrLimits limits, Action<WarmUpEnd> hear, CancellationToken cancellationToken) =>
        MakeAsync(folder, limits, Real, PinnedFiles.Model, TimeProvider.System, hear, cancellationToken);

    /// <summary>The same, with the runtime, the model's pin and the clock given.</summary>
    internal static async Task<RfDetrSpotter> MakeAsync(
        string folder, RfDetrLimits limits, RuntimeOnce runtime, PinnedFile model, TimeProvider clock,
        Action<WarmUpEnd> hear, CancellationToken cancellationToken)
    {
        var calls = await runtime.LoadAsync(Path.Combine(folder, "runtime"), cancellationToken);
        var bytes = await PinnedFileReader.ReadAsync(folder, model, cancellationToken);
        var engine = new LookEngine(LoadRunning(calls, bytes, limits.Threads), LookPieces.ForTheProcessor, limits);
        var spotter = new RfDetrSpotter(engine, limits, clock);
        try
        {
            await WarmUp.RunAsync(spotter, clock, hear, cancellationToken);
            return spotter;
        }
        catch
        {
            // By the spotter itself, which waits for a look that is still on the model.
            await spotter.DisposeAsync();
            throw;
        }
    }

    /// <summary>Loads the model and sees that it runs at all. One that doesn't is no spotter.</summary>
    private static LoadedModel LoadRunning(IOpenVinoCalls calls, byte[] bytes, int threads)
    {
        var loaded = LoadedModel.Load(calls, bytes, threads);
        try
        {
            loaded.Run(new float[3 * LoadedModel.Side * LoadedModel.Side]);
            return loaded;
        }
        catch
        {
            loaded.Dispose();
            throw;
        }
    }
}
