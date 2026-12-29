using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Loading;
using Nagwag.Spotter.RfDetr.Native;
using Nagwag.Spotter.RfDetr.Running;

namespace Nagwag.Spotter.RfDetr;

/// <summary>Makes the spotter from the files of its folder, or says why it can't be had.</summary>
public static class RfDetrSpotterMaker
{
    /// <summary>The one loading of the real runtime that a program has.</summary>
    internal static RuntimeOnce Real { get; } = new(
        new WindowsRuntimeLoader(), loaded => new NativeOpenVino(loaded), PinnedFiles.Runtime);

    /// <summary>
    /// Checks and loads the runtime in the folder's <c>runtime</c> folder, checks and reads the model, compiles it and
    /// runs it once on an empty picture, so that the first photo isn't slow.
    /// </summary>
    /// <exception cref="PinnedFileException">A file can't be had.</exception>
    public static Task<RfDetrSpotter> MakeAsync(
        string folder, RfDetrLimits limits, CancellationToken cancellationToken) =>
        MakeAsync(folder, limits, Real, PinnedFiles.Model, TimeProvider.System, cancellationToken);

    /// <summary>The same, with the runtime, the model's pin and the clock given.</summary>
    internal static async Task<RfDetrSpotter> MakeAsync(
        string folder, RfDetrLimits limits, RuntimeOnce runtime, PinnedFile model, TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var calls = await runtime.LoadAsync(Path.Combine(folder, "runtime"), cancellationToken);
        var bytes = await PinnedFileReader.ReadAsync(folder, model, cancellationToken);
        var loaded = LoadedModel.Load(calls, bytes, limits.Threads);
        try
        {
            loaded.Run(new float[3 * LoadedModel.Side * LoadedModel.Side]);
            return new RfDetrSpotter(loaded, limits, clock);
        }
        catch
        {
            loaded.Dispose();
            throw;
        }
    }
}
