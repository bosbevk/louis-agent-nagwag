using Microsoft.Extensions.Options;

namespace Nagwag.Devices.Service.Frames.Keeping;

/// <summary>
/// How long, how many and how much the Eye keeps of its photos, from the device's settings, each as it always was
/// unless set.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0139-a-hosts-settings-are-options-appsettings-their-defaults.md">the framework's ADR 0139: a host's settings are options, appsettings their defaults</seealso>
public sealed record PhotosOptions
{
    /// <summary>Where the settings sit in the program's configuration.</summary>
    public const string Section = "Photos";

    /// <summary>How long a photo is kept before it is gone.</summary>
    public TimeSpan MaxAge { get; init; } = FrameLimits.Default.MaxAge;

    /// <summary>The most photos kept at once.</summary>
    public int MaxFrames { get; init; } = FrameLimits.Default.MaxFrames;

    /// <summary>The most bytes all the kept photos may take together.</summary>
    public long MaxBytes { get; init; } = FrameLimits.Default.MaxBytes;

    /// <summary>
    /// These numbers as the store takes them. A method, so the strict binding never takes it for a key.
    /// </summary>
    public FrameLimits ToLimits() =>
        FrameLimits.Create(maxFrames: MaxFrames, maxBytes: MaxBytes, maxAge: MaxAge);

    /// <summary>
    /// Adds these settings to a program, bound from their section strictly: a key under it that no setting has stops
    /// the start.
    /// </summary>
    public static OptionsBuilder<PhotosOptions> AddTo(IServiceCollection services) =>
        services.AddOptions<PhotosOptions>()
            .BindConfiguration(Section, binder => binder.ErrorOnUnknownConfiguration = true);

    /// <summary>The key that sets this setting, such as Photos:MaxAge.</summary>
    public static string KeyOf(string setting) => $"{Section}:{setting}";
}
