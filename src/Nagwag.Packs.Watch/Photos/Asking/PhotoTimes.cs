namespace Nagwag.Packs.Watch.Photos.Asking;

/// <summary>How long one try for a photo may take. Each try begins both times again.</summary>
/// <param name="Waiting">
/// How long it may wait for the camera's turn. Where the try begins only with the ask, the look at the Eye and the
/// opening of the connection are in it too.
/// </param>
/// <param name="Try">How long the try itself may take, to the whole picture.</param>
/// <param name="BeginsWithTheTurn">
/// Whether the try begins as soon as the turn is there, as a person's does, or only with the ask.
/// </param>
/// <param name="MayRetry">Whether a refusal may leave time for another ask.</param>
internal sealed record PhotoTimes(TimeSpan Waiting, TimeSpan Try, bool BeginsWithTheTurn, bool MayRetry = true);
