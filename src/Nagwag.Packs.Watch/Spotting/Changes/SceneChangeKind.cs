namespace Nagwag.Packs.Watch.Spotting.Changes;

/// <summary>What changed in front of the camera, as far as the boxes tell. None says that nobody is there.</summary>
public enum SceneChangeKind
{
    /// <summary>One came into view, or was found there.</summary>
    Came,

    /// <summary>More are seen than was said last.</summary>
    More,

    /// <summary>Fewer are seen than was said last. With none left they may still be there.</summary>
    Went,

    /// <summary>One went from one part of the picture to another.</summary>
    Moved
}
