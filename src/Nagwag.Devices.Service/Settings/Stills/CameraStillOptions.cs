using Microsoft.Extensions.Options;
using Nagwag.Devices.Contract.Camera.Pictures;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam.Arguments;

namespace Nagwag.Devices.Service.Settings.Stills;

/// <summary>
/// The working numbers of the real camera's stills, from the device's settings, each the driver's own unless set. They
/// sit in a section of their own, apart from the camera's ranges, whose check needs the camera these numbers make.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record CameraStillOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "CameraStill";

    /// <summary>The driver's own numbers, which every setting left out keeps.</summary>
    private static readonly StillSettings Defaults = new();

    /// <summary>A usual picture that looks over the whole range for focus, inside the usual time.</summary>
    private static readonly PictureRequest SearchingPicture = new()
    {
        Focus = new PictureFocus.Automatic(FocusRange.Full, FocusSpeed.Normal) { KeepsTheUsualTime = true }
    };

    /// <summary>The still's width in pixels.</summary>
    public int Width { get; init; } = Defaults.Width;

    /// <summary>The still's height in pixels.</summary>
    public int Height { get; init; } = Defaults.Height;

    /// <summary>The JPEG's quality, from 1 to 100.</summary>
    public int Quality { get; init; } = Defaults.Quality;

    /// <summary>The most a still may weigh before it is stopped as too big.</summary>
    public int JpegCapBytes { get; init; } = Defaults.JpegCapBytes;

    /// <summary>How long a still may take once the camera has given a good one.</summary>
    public TimeSpan WarmTimeout { get; init; } = Defaults.WarmTimeout;

    /// <summary>How long a still may take until the camera's first good one, the start's own.</summary>
    public TimeSpan ColdTimeout { get; init; } = Defaults.ColdTimeout;

    /// <summary>How long the exposure settles first, in whole milliseconds.</summary>
    public TimeSpan Settle { get; init; } = Defaults.Settle;

    /// <summary>
    /// Where the lens is held, in dioptres, 3 metres unless set; left blank, at the lens's own hyperfocal position.
    /// </summary>
    public double? LensDioptres { get; init; } = Defaults.LensDioptres;

    /// <summary>
    /// Whether a usual photo given to somebody looks for focus, inside its usual time. The service's alone: the
    /// driver is told with each picture it is asked for.
    /// </summary>
    public bool UsualPicturesSearchForFocus { get; init; }

    /// <summary>How long a still that looks for focus may search, in whole milliseconds.</summary>
    public TimeSpan FocusSettle { get; init; } = Defaults.FocusSettle;

    /// <summary>How long a still that looks for focus may take.</summary>
    public TimeSpan FocusTimeout { get; init; } = Defaults.FocusTimeout;

    /// <summary>How the camera sits in its housing, upright unless set.</summary>
    public CameraMounting Mounting { get; init; } = Defaults.Mounting;

    /// <summary>
    /// These numbers as the camera's driver takes them. A method, so the strict binding never takes it for a key.
    /// </summary>
    public StillSettings ToSettings() => new()
    {
        Width = Width,
        Height = Height,
        Quality = Quality,
        JpegCapBytes = JpegCapBytes,
        WarmTimeout = WarmTimeout,
        ColdTimeout = ColdTimeout,
        Settle = Settle,
        LensDioptres = LensDioptres,
        FocusSettle = FocusSettle,
        FocusTimeout = FocusTimeout,
        Mounting = Mounting
    };

    /// <summary>
    /// The usual picture a caller is given, as <see cref="UsualPicturesSearchForFocus"/> has it. A method, so the
    /// strict binding never takes it for a key.
    /// </summary>
    public PictureRequest ToUsualPicture() => UsualPicturesSearchForFocus ? SearchingPicture : PictureRequest.Usual;

    /// <summary>
    /// Adds these settings to a program, bound from their section strictly: a key under it that no setting has stops
    /// the start instead of being dropped, so a misspelt one can't leave the default in force unseen.
    /// </summary>
    public static OptionsBuilder<CameraStillOptions> AddTo(IServiceCollection services) =>
        services.AddOptions<CameraStillOptions>()
            .BindConfiguration(Section, binder => binder.ErrorOnUnknownConfiguration = true);

    /// <summary>The key that sets this setting, such as CameraStill:Width.</summary>
    public static string KeyOf(string setting) => $"{Section}:{setting}";
}
