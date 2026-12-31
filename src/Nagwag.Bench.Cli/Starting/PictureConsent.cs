using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Config;
using Microsoft.Extensions.Configuration;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes.Agents;
using Nagwag.Bench.Cli.Starting.Models;
using Nagwag.Bench.Cli.Starting.Switches;

namespace Nagwag.Bench.Cli.Starting;

/// <summary>
/// Whether a picture may go to the Looking agent's model, when the person asks what the camera sees and when the
/// sensors notice something, and whether that model has to be on this computer. Only the person's own settings say so,
/// and no tool can change those.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent-nagwag/blob/main/docs/adr/0016-camera-captures-are-returned-by-reference.md">decision record 0016: camera captures are returned by reference</seealso>
public static class PictureConsent
{
    /// <summary>The setting that gives it.</summary>
    public const string Setting = "Pictures:GoToTheAi";

    /// <summary>What that setting was called before, which gives nothing any more.</summary>
    public const string OldSetting = "Pictures:GoToClaude";

    /// <summary>The setting that keeps photos to a model on this computer.</summary>
    public const string StayHere = "Pictures:StayHere";

    /// <summary>What it is where nobody set it, the same as in the program's own settings file.</summary>
    public const bool Default = true;

    /// <summary>Whether it may.</summary>
    /// <exception cref="DamagedSettingsException">
    /// Something else than true or false is written there, or the old name is still set to anything but true.
    /// </exception>
    public static bool IsGiven(IConfiguration settings)
    {
        // Whoever said no under the old name would be overruled by a setting that is on when it is missing.
        if (HasOldName(settings) && !(bool.TryParse(settings[OldSetting], out var said) && said))
            throw new DamagedSettingsException(BenchUserText.OldPictureNameSaysNo);

        return SwitchWord.Read(settings, Setting) ?? Default;
    }

    /// <summary>Whether the old name is still set, which the person is told once at the start.</summary>
    public static bool HasOldName(IConfiguration settings) => SwitchWord.IsWritten(settings, OldSetting);

    /// <summary>Whether photos may go only to a model on this computer. One left out keeps nothing here.</summary>
    /// <exception cref="DamagedSettingsException">Something else than true or false is written there.</exception>
    public static bool StaysHere(IConfiguration settings) => SwitchWord.Read(settings, StayHere) ?? false;

    /// <summary>
    /// Whether a settings file keeps photos here and something that counts over it says no, which the person is told
    /// at the start.
    /// </summary>
    public static bool IsStayOverruled(IConfiguration settings) =>
        !StaysHere(settings) && settings is IConfigurationRoot { Providers: var providers } &&
        providers.Any(one => one.TryGet(StayHere, out var held) && bool.TryParse(held, out var stays) && stays);

    /// <summary>
    /// Why no photo may go to this profile's model, in words that name the setting and the profile; none when one may.
    /// </summary>
    internal static string? FindWhyNotTo(IConfiguration settings, LlmSettings models, string looking) =>
        StaysHere(settings) && !ChosenModel.IsHere(models, looking)
            ? MessageText.Format(SettingUserText.LookingAgentElsewhere, new LookingElsewhereHoles(StayHere, looking))
            : null;
}
