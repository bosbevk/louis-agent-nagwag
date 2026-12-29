using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages.Eye;
using Nagwag.Bench.Cli.Messages.Eye.Holes.Lines;
using Nagwag.Bench.Cli.Photos.Viewing;
using Nagwag.Bench.Cli.Typing;
using Nagwag.Packs.Watch.Photos.Showing;
using Nagwag.Packs.Watch.Photos.Showing.Marked;

namespace Nagwag.Bench.Cli.Listening;

/// <summary>
/// Opens the photo of an offer the person said yes to, and tells them in one line how that went. No model is asked.
/// </summary>
/// <param name="open">Opens the kept photo with this id; it gives none once that photo was let go.</param>
/// <param name="say">Where the program's line goes.</param>
/// <param name="noteOpened">Is told of a photo that opened, so the chat's AI knows which one "it" is.</param>
/// <param name="clock">The time now and the person's zone.</param>
internal sealed class OfferOpening(Func<Guid, CancellationToken, Task<OpenedPhoto?>> open, Action<string> say,
    Action<Guid> noteOpened, TimeProvider clock)
{
    /// <summary>Opens the photo of this offer.</summary>
    public async Task OpenAsync(ShownOffer offer, CancellationToken cancellationToken)
    {
        OpenedPhoto? opened;
        try
        {
            opened = await open(offer.Photo, cancellationToken);
        }
        catch (Exception)
        {
            // Whatever went wrong, the person hears that it didn't open. After the chat's end nobody is left to.
            opened = OpenedPhoto.None;
        }

        if (opened is null)
        {
            say(MessageText.Format(TypedUserText.PhotoLetGo));
            return;
        }

        if (opened.How is ShownPhoto.NotShown)
        {
            say(MessageText.Format(TypedUserText.PhotoNotShown));
            return;
        }

        noteOpened(offer.Photo);
        var here = new AtHoles(LocalTimes.Write(offer.At, clock));
        // One line, with what has no mark on it at its end.
        string?[] said = [MessageText.Format(TypedUserText.PhotoShownFrom, here), OpenedWords.TellUnmarked(opened)];
        say(string.Join(' ', said.OfType<string>()));
    }
}
