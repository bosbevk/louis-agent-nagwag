namespace Nagwag.Packs.Watch.Spotting;

/// <summary>How much of a photo one look goes through.</summary>
public enum SpotterCare
{
    /// <summary>The whole view and every piece of it.</summary>
    AllPieces,

    /// <summary>
    /// The whole view and one piece, the next in turn. It is for photos that come less than a second apart, so that
    /// those together cover the view.
    /// </summary>
    NextPiece
}
