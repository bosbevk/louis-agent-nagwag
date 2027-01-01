using System.ComponentModel;

namespace Nagwag.Bench.Cli.Messages;

/// <summary>
/// What the AI reads of this computer: why a photo can't be shown on it, or that none was opened. A text that ends in
/// a colon leads up to what the Eye says of the photo.
/// </summary>
public enum BenchToolMessage
{
    [Description("Nothing was opened on the person's screen.")]
    NothingOpened,

    [Description("""
        That call couldn't be read, so nothing was done. Call it once more with one plain value for each part, and leave
        out what you don't need. If that fails too, tell them in one plain sentence that it didn't work.
        """)]
    CallNotRead,

    [Description("That didn't work, and nothing is known of it. Say so in one plain sentence, and don't guess why.")]
    CallBroke,

    [Description("Photos open only on Windows, so no picture was taken.")]
    NotOnWindows,

    [Description("This computer doesn't say where to keep a photo, so no picture was taken.")]
    NoPlaceForPhotos,

    [Description("The photo folder can't be closed to others, so no picture was taken.")]
    PhotoFolderNotPrivate,

    [Description("The photo was taken, but it couldn't be saved, so it wasn't opened. The Eye says of it:")]
    PhotoNotSaved,

    [Description("""
        The photo was saved, but their picture viewer didn't open. It is in %LOCALAPPDATA%\louis-agent Eye\bench-photos.
        The Eye says of it:
        """)]
    ViewerDidNotOpen
}
