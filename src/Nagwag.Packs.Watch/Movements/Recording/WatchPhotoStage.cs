namespace Nagwag.Packs.Watch.Movements.Recording;

/// <summary>What one record about a watched still describes.</summary>
public enum WatchPhotoStage
{
    /// <summary>The first quick reading of a visit.</summary>
    First,

    /// <summary>The short reading that follows the visit.</summary>
    Story,

    /// <summary>The woken model's initial look.</summary>
    Look,

    /// <summary>A question about the still that the woken model asked.</summary>
    Question,

    /// <summary>A question about a close-up of the still.</summary>
    Closer,

    /// <summary>A line the watch showed the person about this still.</summary>
    Told,

    /// <summary>The tool-free action reading of a collage and the current still.</summary>
    Action
}
