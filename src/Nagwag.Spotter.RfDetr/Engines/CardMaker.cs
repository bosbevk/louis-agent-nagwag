using Nagwag.Spotter.RfDetr.Files;
using Nagwag.Spotter.RfDetr.Onnx;
using Nagwag.Spotter.RfDetr.Pieces;
using Nagwag.Spotter.RfDetr.Running;
using Nagwag.Spotter.RfDetr.Warming;

namespace Nagwag.Spotter.RfDetr.Engines;

/// <summary>Makes the engine on the graphics card from the files of the spotter's folder.</summary>
/// <param name="runtime">Microsoft's runtime, loaded once.</param>
/// <param name="folder">The spotter's folder, with the runtime's files in <c>card</c>.</param>
/// <param name="model">The model's pin.</param>
/// <param name="card">Which of the computer's graphics cards, from 0.</param>
/// <param name="limits">What counts as a find.</param>
internal sealed class CardMaker(
    RuntimeOnce<ICardCalls> runtime, string folder, PinnedFile model, int card, RfDetrLimits limits)
{
    /// <summary>
    /// A new engine that has looked at an empty picture once, so the first photo isn't slow on it. One that can't do
    /// that look is none.
    /// </summary>
    /// <exception cref="PinnedFileException">A file can't be had.</exception>
    public async Task<LookEngine> MakeAsync(CancellationToken cancellationToken)
    {
        var calls = await runtime.LoadAsync(Path.Combine(folder, "card"), cancellationToken);
        var bytes = await PinnedFileReader.ReadAsync(folder, model, cancellationToken);

        var engine = new LookEngine(Open(calls, bytes), LookPieces.ForTheCard, limits);
        try
        {
            engine.Look(engine.Press(WarmUp.MakeEmptyPhoto()), cancellationToken);
            return engine;
        }
        catch
        {
            engine.Dispose();
            throw;
        }
    }

    /// <summary>Opens the model on the card, with the usage data switched off before and after it.</summary>
    private IRunningModel Open(ICardCalls calls, byte[] bytes)
    {
        calls.StopUsageData();
        try
        {
            return calls.Open(bytes, card);
        }
        finally
        {
            // Opening one may switch it on again.
            calls.StopUsageData();
        }
    }
}
