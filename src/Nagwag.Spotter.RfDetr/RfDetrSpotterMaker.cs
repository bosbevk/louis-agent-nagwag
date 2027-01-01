using Nagwag.Spotter.RfDetr.Engines;
using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Loading;
using Nagwag.Spotter.RfDetr.Native;
using Nagwag.Spotter.RfDetr.Onnx;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Running;
using Nagwag.Spotter.RfDetr.Warming;

namespace Nagwag.Spotter.RfDetr;

/// <summary>Makes the spotter from the files of its folder, or says why it can't be had.</summary>
public static class RfDetrSpotterMaker
{
    /// <summary>The one loading of the processor's real runtime that a program has.</summary>
    internal static RuntimeOnce<IOpenVinoCalls> Real { get; } = new(
        new WindowsRuntimeLoader(), RuntimeFiles.Processor, loaded => new NativeOpenVino(loaded));

    /// <summary>The same for the graphics card's.</summary>
    internal static RuntimeOnce<ICardCalls> RealCard { get; } = new(
        new WindowsRuntimeLoader(), RuntimeFiles.Card, _ => new OnnxCalls());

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
        MakeAsync(
            folder, limits, Real, PinnedFiles.Model, TimeProvider.System, hear, card: null, cancellationToken);

    /// <summary>
    /// The same, and then has it look on a graphics card, with more pieces. Where the card can't be used, or stops
    /// later, the processor looks and the card is tried again.
    /// </summary>
    /// <param name="folder">The folder with the files, the card's in its <c>card</c> folder.</param>
    /// <param name="limits">What the spotter keeps to.</param>
    /// <param name="card">Which of the computer's graphics cards, from 0.</param>
    /// <param name="hear">Hears how the processor's first look went. One that fails makes no spotter.</param>
    /// <param name="hearCard">Hears each change of whether the card looks, with its cause.</param>
    /// <param name="cancellationToken">Calls the making off.</param>
    /// <exception cref="PinnedFileException">A file the processor needs can't be had.</exception>
    public static Task<RfDetrSpotter> MakeWithCardAsync(
        string folder, RfDetrLimits limits, int card, Action<WarmUpEnd> hear, Action<CardNews, Exception?> hearCard,
        CancellationToken cancellationToken)
    {
        var maker = new CardMaker(RealCard, folder, PinnedFiles.Model, card, limits);
        var engine = new CardEngine(maker.MakeAsync, CardLimits.Default, hearCard, TimeProvider.System);
        return MakeAsync(
            folder, limits, Real, PinnedFiles.Model, TimeProvider.System, hear, engine, cancellationToken);
    }

    /// <summary>The same, with the runtime, the model's pin, the clock and the card's engine given.</summary>
    internal static async Task<RfDetrSpotter> MakeAsync(
        string folder, RfDetrLimits limits, RuntimeOnce<IOpenVinoCalls> runtime, PinnedFile model, TimeProvider clock,
        Action<WarmUpEnd> hear, CardEngine? card, CancellationToken cancellationToken)
    {
        var calls = await runtime.LoadAsync(Path.Combine(folder, "runtime"), cancellationToken);
        var bytes = await PinnedFileReader.ReadAsync(folder, model, cancellationToken);
        var engine = new LookEngine(LoadRunning(calls, bytes, limits.Threads), LookPieces.ForTheProcessor, limits);
        var spotter = new RfDetrSpotter(engine, limits, clock, card);
        try
        {
            await WarmUp.RunAsync(spotter, clock, hear, cancellationToken);
            // Only now, so the empty picture above was the processor's, which takes over at any moment.
            if (card is not null)
                await card.StartAsync(cancellationToken);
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
