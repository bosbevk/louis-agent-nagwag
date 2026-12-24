using LouisAgent.Abstractions.Messages;
using Nagwag.Bench.Cli.Messages;
using Nagwag.Bench.Cli.Messages.Holes;

namespace Nagwag.Bench.Cli.Starting;

/// <summary>
/// A settings file can't be read. It is safe to show whole: .NET's own error, which quotes the file, isn't kept in it.
/// </summary>
public sealed class DamagedSettingsException(InvalidDataException damaged) : Exception(Describe(damaged))
{
    /// <summary>Which file it is, what is wrong with it in .NET's words, and how to mend it.</summary>
    private static string Describe(InvalidDataException damaged)
    {
        var told = DamagedSettingsHoles.Of(damaged);
        return MessageText.Format(BenchUserText.DamagedSettings, told);
    }
}
