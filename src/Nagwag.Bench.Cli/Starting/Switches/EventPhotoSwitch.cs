using Microsoft.Extensions.Configuration;

namespace Nagwag.Bench.Cli.Starting.Switches;

/// <summary>
/// Whether a photo may open by itself when both of the Eye's sensors notice something. Only the word true turns it on,
/// so a damaged setting never opens one.
/// </summary>
/// <param name="IsOn">Whether it is on.</param>
/// <param name="IsReadable">Whether the setting could be read. One left out, null or blank can, and is off.</param>
public sealed record EventPhotoSwitch(bool IsOn, bool IsReadable)
{
    /// <summary>The setting that holds it.</summary>
    public const string Setting = "Pictures:OpenByThemselves";

    /// <summary>The switch as these settings have it.</summary>
    // Not bound as an option, since that would stop the program on a word it can't read, where this has to stay off.
    public static EventPhotoSwitch ReadFrom(IConfiguration settings)
    {
        var written = settings[Setting];
        var isAWord = bool.TryParse(written, out var isOn);
        return new EventPhotoSwitch(isOn, IsReadable: isAWord || string.IsNullOrWhiteSpace(written));
    }
}
