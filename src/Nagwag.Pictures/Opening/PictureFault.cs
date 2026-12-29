namespace Nagwag.Pictures.Opening;

/// <summary>Why the cutter could not give a picture back.</summary>
public enum PictureFault
{
    Unreadable,
    TooLarge,
    Turned,
    BoxOutside,
    DrawingLibraryMissing,
    TooFewPhotos
}
