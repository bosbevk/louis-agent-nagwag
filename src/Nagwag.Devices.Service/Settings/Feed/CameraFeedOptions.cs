using Microsoft.Extensions.Options;
using Nagwag.Devices.Drivers.Camera.Hardware.Rpicam;

namespace Nagwag.Devices.Service.Settings.Feed;

/// <summary>
/// Whether the real camera may be kept open between pictures, how many it then takes, and how long it may take to
/// prove itself, whether programs may have photos fast from it, and whether it stays open with nobody there. The
/// switches are off as shipped, and then it takes single photos alone.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0004-a-devices-limits-live-in-the-device.md">decision record 0004: a device's limits live in the device</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record CameraFeedOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "CameraFeed";

    /// <summary>The key of the longest a camera that is kept open may take to prove itself.</summary>
    public const string OpeningDeadlineKey = $"{Section}:{nameof(OpeningDeadline)}";

    /// <summary>Whether the real camera may be kept open. It is read once, as the service starts.</summary>
    public bool KeepOpen { get; init; }

    /// <summary>
    /// Whether a program may ask for a photo every half second for a while, which needs a camera that may be kept open.
    /// It is read once, as the service starts.
    /// </summary>
    public bool FastPhotos { get; init; }

    /// <summary>
    /// Whether the camera stays open though nobody was noticed, for as long as its heat allows, which needs fast
    /// photos. It is read once, as the service starts.
    /// </summary>
    public bool AlwaysOn { get; init; }

    /// <summary>How many pictures a second a camera that is kept open takes, two unless set.</summary>
    public int PicturesPerSecond { get; init; } = new FeedSettings(new StillSettings()).PicturesPerSecond;

    /// <summary>
    /// How long a camera that is kept open may take to prove itself, at the start and in each trial after a failure.
    /// </summary>
    public TimeSpan OpeningDeadline { get; init; } = TimeSpan.FromSeconds(20);

    /// <summary>
    /// These numbers as the open camera's driver takes them, beside the still's own. A method, so the strict binding
    /// never takes it for a key.
    /// </summary>
    public FeedSettings ToSettings(StillSettings still) => new(still) { PicturesPerSecond = PicturesPerSecond };

    /// <summary>
    /// Adds these settings to a program, bound from their section strictly: a key under it that no setting has stops
    /// the start instead of being dropped.
    /// </summary>
    public static OptionsBuilder<CameraFeedOptions> AddTo(IServiceCollection services) =>
        services.AddOptions<CameraFeedOptions>()
            .BindConfiguration(Section, binder => binder.ErrorOnUnknownConfiguration = true);

    /// <summary>The key that sets this setting, such as CameraFeed:KeepOpen.</summary>
    public static string KeyOf(string setting) => $"{Section}:{setting}";
}
