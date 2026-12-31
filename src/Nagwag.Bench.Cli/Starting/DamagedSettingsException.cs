using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes;
using Nagwag.Bench.Cli.Messages.Holes.Sections;

namespace Nagwag.Bench.Cli.Starting;

/// <summary>
/// The settings can't be read: one of their files, or something a setting holds. It is safe to show whole, since the
/// error it stands for, which quotes what is in them, isn't kept in it.
/// </summary>
public sealed class DamagedSettingsException : Exception
{
    /// <summary>The program's own file isn't there: which folder lacks it, and where to start instead.</summary>
    public DamagedSettingsException(NoSettingsFileHoles noFile)
        : base(MessageText.Format(SettingUserText.NoSettingsFile, noFile))
    {
    }

    /// <summary>The file named at the start isn't there: which one, and where one is looked for.</summary>
    public DamagedSettingsException(SettingsFileNotThereHoles notThere)
        : base(MessageText.Format(SettingUserText.SettingsFileNotThere, notThere))
    {
    }

    /// <summary>A file can't be read: which one, what is wrong with it in .NET's words, and how to mend it.</summary>
    public DamagedSettingsException(InvalidDataException damaged) : base(Describe(damaged))
    {
    }

    /// <summary>One of these settings, by name, holds something it doesn't take. None named means unknown.</summary>
    public DamagedSettingsException(IReadOnlyList<string> settings) : base(Describe(settings))
    {
    }

    /// <summary>A setting of a section is outside its range or can't be read: which, and what it may be.</summary>
    public DamagedSettingsException(SettingUserText why, SettingRangeHoles range) : base(MessageText.Format(why, range))
    {
    }

    /// <summary>A setting in its range is still too small for another one: which, and the least it may be.</summary>
    public DamagedSettingsException(SettingRoomHoles room)
        : base(MessageText.Format(SettingUserText.SettingLeavesNoRoom, room))
    {
    }

    /// <summary>A key no setting takes, or a section that holds no settings, by its name alone.</summary>
    public DamagedSettingsException(SettingUserText why, SettingKeyHoles key) : base(MessageText.Format(why, key))
    {
    }

    /// <summary>A setting names no model there is: which setting, and the names it may hold.</summary>
    public DamagedSettingsException(UnknownProfileHoles profile)
        : base(MessageText.Format(SettingUserText.UnknownProfile, profile))
    {
    }

    /// <summary>What these words say, which were made from the settings and hold no value of theirs.</summary>
    internal DamagedSettingsException(string said) : base(said)
    {
    }

    /// <summary>What these words of the program's own say by themselves.</summary>
    public DamagedSettingsException(BenchUserText why) : base(MessageText.Format(why))
    {
    }

    /// <summary>The words for a file.</summary>
    private static string Describe(InvalidDataException damaged)
    {
        var told = DamagedSettingsHoles.Of(damaged);
        return MessageText.Format(SettingUserText.DamagedSettings, told);
    }

    /// <summary>The words for a setting.</summary>
    private static string Describe(IReadOnlyList<string> settings)
    {
        var wrong = WrongSettingHoles.Of(settings);
        return MessageText.Format(SettingUserText.WrongSetting, wrong);
    }
}
