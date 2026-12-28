using System.Globalization;
using Nagwag.Devices.Contract.Camera.Pictures;

namespace Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;

/// <summary>
/// What the still utility is started with for one picture, each argument one item of data. Every picture names all of
/// its settings, so nothing one asked for is left behind for the next.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0004-arguments-as-data.md">the framework's ADR 0004: arguments as data</seealso>
internal sealed class StillArguments(StillSettings settings)
{
    /// <summary>
    /// The arguments for this picture: no preview, the size and quality, how far to turn it, its settle and its lens,
    /// and the still to standard output with its metadata after it.
    /// </summary>
    public IReadOnlyList<string> For(PictureRequest request) =>
    [
        "--nopreview",
        "--width", Number(settings.Width),
        "--height", Number(settings.Height),
        "--quality", Number(settings.Quality),
        "--rotation", Degrees(settings.Mounting),
        .. ForFocus(request.Focus),
        "-o", "-",

        // The metadata follows the JPEG on the same pipe, in the text form: one name and value a line, flushed.
        "--metadata", "-",
        "--metadata-format", "txt"
    ];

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
