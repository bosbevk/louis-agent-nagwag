using System.Globalization;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Contract.Camera.Pictures.Reported;
using Nagwag.Devices.Contract.Camera.Pictures.Settings;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;

/// <summary>
/// What the still utility is started with for one picture, each argument one item of data. Every picture names all of
/// its settings, so nothing one asked for is left behind for the next.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md">the framework's ADR 0004: arguments as data</seealso>
internal sealed class StillArguments(StillSettings settings)
{
    /// <summary>
    /// How every usual picture looks, whichever program takes it: its size, its quality, how far it is turned and where
    /// the lens is held.
    /// </summary>
    public IReadOnlyList<string> UsualLook =>
    [
        .. ForSize(new PixelSize(settings.Width, settings.Height)),
        "--quality", Number(settings.Quality),
        "--rotation", Degrees(settings.Mounting),
        "--lens-position", HeldPosition()
    ];

    /// <summary>
    /// The arguments for this picture: no preview, its part of the view and its size, the quality, how far to turn it,
    /// its settle and its lens, its light and finish when it has its own, and the still to standard output with its
    /// metadata after it.
    /// </summary>
    public IReadOnlyList<string> For(PictureRequest request) =>
    [
        "--nopreview",
        .. ForFraming(request.Framing),
        "--quality", Number(settings.Quality),
        "--rotation", Degrees(settings.Mounting),
        .. ForFocus(FocusOn(request)),
        .. Unless(PictureRequest.Usual.Light.Ev, "--ev", request.Light.Ev),
        .. Unless(PictureRequest.Usual.Finish.Sharpness, "--sharpness", request.Finish.Sharpness),
        "-o", "-",

        // The metadata follows the JPEG on the same pipe, in the text form: one name and value a line, flushed.
        "--metadata", "-",
        "--metadata-format", "txt"
    ];

    /// <summary>
    /// The picture's part of the view and its size. One framed as usual names only the size the settings give, and any
    /// other has the sensor read in full.
    /// </summary>
    // Left to itself, the utility chooses how to read the sensor by the picture's size: joined in fours, which halves a
    // part's detail each way, or for a size such as 1536 by 864 only the middle of the view.
    private string[] ForFraming(PictureFraming framing)
    {
        if (framing == PictureRequest.Usual.Framing) return ForSize(new PixelSize(settings.Width, settings.Height));

        // The part it really shows, which has the picture's own shape, since the utility stretches any other to fit.
        var worked = framing.WorkOutReading();
        string[] part = worked.Shown is null or { Width: 1, Height: 1 } ? [] : ["--roi", Crop(worked.Shown)];
        return ["--mode", SensorMode.Full.ToArgument(), .. part, .. ForSize(worked.Size!)];
    }

    /// <summary>A part of the view as the utility crops the sensor to it: left, top, width and height.</summary>
    private static string Crop(ViewArea part) => string.Join(',',
        CropShare(part.Left, SensorMode.Full.Width), CropShare(part.Top, SensorMode.Full.Height),
        CropShare(part.Width, SensorMode.Full.Width), CropShare(part.Height, SensorMode.Full.Height));

    /// <summary>
    /// This share of a side of the sensor, set half a pixel on, since the utility drops what is left of a pixel and
    /// would show one fewer when its own number comes out a hair short.
    /// </summary>
    private static string CropShare(double share, int pixels) =>
        Math.Min(1, (Math.Round(share * pixels) + 0.5) / pixels).ToString("0.######", CultureInfo.InvariantCulture);

    /// <summary>The picture's size.</summary>
    private static string[] ForSize(PixelSize size) =>
        ["--width", Number(size.Width), "--height", Number(size.Height)];

    /// <summary>
    /// The picture's focus. A search that names no window looks at the part shown, since the utility would look at the
    /// middle of the whole view, which may not be in the picture.
    /// </summary>
    private static PictureFocus FocusOn(PictureRequest request) =>
        request is { Focus: PictureFocus.Automatic { Window: null } search, Framing.Area: { } shown }
            ? search with { Window = shown }
            : request.Focus;

    /// <summary>This number behind its flag, or nothing when it is the usual one.</summary>
    private static string[] Unless(double usual, string flag, double asked) =>
        asked == usual ? [] : [flag, Number(asked)];

    /// <summary>How long it settles and what the lens does: held as always, sent somewhere, or searching.</summary>
    private string[] ForFocus(PictureFocus focus) => focus switch
    {
        PictureFocus.Held => [.. UsualSettle(), "--lens-position", HeldPosition()],
        PictureFocus.AtDistance at => [.. UsualSettle(), "--lens-position", Number(at.LensDioptres)],
        PictureFocus.Automatic search => ForSearch(search),
        _ => throw new ArgumentOutOfRangeException(nameof(focus), focus, null)
    };

    /// <summary>
    /// The search for focus, which ends with its settle, the usual one for a search that keeps the usual time. The
    /// utility's own search before the capture is never asked for, since it has no end.
    /// </summary>
    // No lens position either: the search moves the lens, and the still is taken where that left it.
    private string[] ForSearch(PictureFocus.Automatic search) =>
    [
        "-t", Milliseconds(search.KeepsTheUsualTime ? settings.Settle : settings.FocusSettle),
        "--autofocus-mode", "auto",
        "--autofocus-range", Word(search.Range),
        "--autofocus-speed", Word(search.Speed),
        .. search.Window is { } window ? new[] { "--autofocus-window", Area(window) } : []
    ];

    /// <summary>The usual settle, never zero, which the utility would read as no end at all.</summary>
    private string[] UsualSettle() => ["-t", Milliseconds(settings.Settle)];

    /// <summary>Where the settings hold the lens, or the utility's word for its hyperfocal position.</summary>
    private string HeldPosition() => settings.LensDioptres is { } lens ? Number(lens) : "default";

    /// <summary>How many degrees round the camera turns its picture, for the way it sits.</summary>
    private static string Degrees(CameraMounting mounting) => mounting switch
    {
        CameraMounting.Upright => "0",
        CameraMounting.UpsideDown => "180",
        _ => throw new ArgumentOutOfRangeException(nameof(mounting), mounting, null)
    };

    /// <summary>The utility's word for this range.</summary>
    private static string Word(FocusRange range) => range switch
    {
        FocusRange.Normal => "normal",
        FocusRange.Macro => "macro",
        FocusRange.Full => "full",
        _ => throw new ArgumentOutOfRangeException(nameof(range), range, null)
    };

    /// <summary>The utility's word for this speed.</summary>
    private static string Word(FocusSpeed speed) => speed switch
    {
        FocusSpeed.Normal => "normal",
        FocusSpeed.Fast => "fast",
        _ => throw new ArgumentOutOfRangeException(nameof(speed), speed, null)
    };

    /// <summary>A part of the view as the utility reads it: left, top, width and height.</summary>
    private static string Area(ViewArea area) =>
        $"{Number(area.Left)},{Number(area.Top)},{Number(area.Width)},{Number(area.Height)}";

    /// <summary>A time in whole milliseconds, with no unit, which is how the utility takes a bare number.</summary>
    private static string Milliseconds(TimeSpan time) =>
        ((long)time.TotalMilliseconds).ToString(CultureInfo.InvariantCulture);

    /// <summary>A whole number, the same in every culture.</summary>
    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// A number with a dot in every culture. With a comma the utility would read only the whole part, or drop a window
    /// and focus on the whole view, and say nothing.
    /// </summary>
    // Adding 0 turns a zero with a minus sign into a plain one, since a leading minus could be taken for an option.
    private static string Number(double value) => (value + 0.0).ToString(CultureInfo.InvariantCulture);
}
