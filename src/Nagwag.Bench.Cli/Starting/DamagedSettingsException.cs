using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes;

namespace Nagwag.Bench.Cli.Starting;

/// <summary>
/// The settings can't be read: one of their files, or something a setting holds. It is safe to show whole, since the
/// error it stands for, which quotes what is in them, isn't kept in it.
/// </summary>
public sealed class DamagedSettingsException : Exception
{
    /// <summary>The program's own file isn't there: which folder lacks it, and where to start instead.</summary>
    public DamagedSettingsException(NoSettingsFileHoles noFile)
        : base(MessageText.Format(BenchUserText.NoSettingsFile, noFile))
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

    /// <summary>The words for a file.</summary>
    private static string Describe(InvalidDataException damaged)
    {
        var told = DamagedSettingsHoles.Of(damaged);
        return MessageText.Format(BenchUserText.DamagedSettings, told);
    }

    /// <summary>The words for a setting.</summary>
    private static string Describe(IReadOnlyList<string> settings)
    {
        var wrong = WrongSettingHoles.Of(settings);
        return MessageText.Format(BenchUserText.WrongSetting, wrong);
    }
}
