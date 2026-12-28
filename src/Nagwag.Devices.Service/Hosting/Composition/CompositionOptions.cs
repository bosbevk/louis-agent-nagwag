using LouisAgent.Abstractions.Messages;
using Nagwag.Devices.Service.Health;
using Nagwag.Devices.Service.Messages.Start;

namespace Nagwag.Devices.Service.Hosting.Composition;

/// <summary>
/// Which driver each part runs on, the pretend twin unless a setting names the real one. A word or a key it doesn't
/// know stops the composition, naming the key, and a real driver chosen never falls back to its twin.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0024-choices-are-enums.md">the framework's ADR 0024: choices are enums</seealso>
public sealed record CompositionOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Composition";

    /// <summary>The driver the camera runs on, the real one only with no head.</summary>
    public DriverSource Camera { get; init; } = DriverSource.Pretend;

    /// <summary>The driver the radar and the heat sensor run on.</summary>
    public DriverSource Presence { get; init; } = DriverSource.Pretend;

    /// <summary>The head the camera sits on, or none on a device without motors.</summary>
    public HeadSource Head { get; init; } = HeadSource.Pretend;

    /// <summary>
    /// The choices these settings make, read strictly: a key under the section that no choice has, a word that names
    /// none, or one left blank, is refused in words that name the key. So is a null, or a key nothing takes, in any
    /// setting of ours, and two choices no device can keep together.
    /// </summary>
    public static CompositionOptions From(IConfiguration configuration)
    {
        var section = configuration.GetSection(Section);

        // An empty word reads as the first choice too, so a setting exported empty by mistake is refused here, before a
        // bench run's readings could quietly come from the pretend driver. One of spaces alone is refused with it.
        if (IsBlank(section[nameof(Camera)]))
            throw new InvalidOperationException(MessageText.Template(DeviceServiceStartMessage.CameraSettingBlank));
        if (IsBlank(section[nameof(Presence)]))
            throw new InvalidOperationException(MessageText.Template(DeviceServiceStartMessage.PresenceSettingBlank));
        if (IsBlank(section[nameof(Head)]))
            throw new InvalidOperationException(MessageText.Template(DeviceServiceStartMessage.HeadSettingBlank));

        // The binder reads a null here as the first choice, the pretend driver, drops a misspelt choice, and repeats a
        // word it doesn't know, which may be a key.
        OwnSettings.RefuseNullsAndUnknowns(configuration);

        var chosen = section.Get<CompositionOptions>(binder => binder.ErrorOnUnknownConfiguration = true)
                     ?? new CompositionOptions();

        // The real camera has no motors, so it never makes a device that turns. A head left out is the pretend one, and
        // is refused too, rather than read as none.
        if (chosen is { Camera: DriverSource.Real, Head: HeadSource.Pretend })
            throw new InvalidOperationException(MessageText.Template(DeviceServiceStartMessage.RealCameraWithAHead));

        return chosen;
    }

    /// <summary>The kind of device these choices make.</summary>
    public DeviceProfile ToProfile() => Head switch
    {
        HeadSource.Pretend => DeviceProfile.Camera,
        HeadSource.None => DeviceProfile.FixedCamera,
        _ => throw new ArgumentOutOfRangeException(nameof(Head))
    };

    /// <summary>Whether a setting is there but says nothing; one left out isn't blank.</summary>
    private static bool IsBlank(string? word) => word is not null && string.IsNullOrWhiteSpace(word);
}
