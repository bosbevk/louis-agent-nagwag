using LouisAgent.Abstractions.Messages;
using LouisAgent.Core.Agent.Toolsets;

namespace Nagwag.Bench.Cli.Messages.Holes;

/// <summary>
/// The framework's own reason why the Eye's tools can't be used, without a full stop at its end, and the setting this
/// kind of Eye's hash goes in. The reason names our settings and the hash the framework worked out, and holds nothing
/// the Eye wrote.
/// </summary>
/// <param name="Reason">That reason.</param>
/// <param name="OtherName">
/// A line that says which name to go by, when the framework's log names another one; empty when there is only one.
/// </param>
/// <param name="HashSetting">The setting for the hash.</param>
public sealed record EyeNotReadyHoles(string Reason, string OtherName, string HashSetting)
{
    /// <summary>
    /// What to say of this refusal. The framework knows one setting for a hash, so its name makes way in the reason for
    /// the one this kind of Eye has.
    /// </summary>
    public static EyeNotReadyHoles Of(ToolsetException refused, string frameworksSetting, string hashSetting)
    {
        // The framework ends some reasons with a full stop and some without.
        var reason = refused.Message.TrimEnd('.').Replace(frameworksSetting, hashSetting);
        var otherName = hashSetting == frameworksSetting
            ? ""
            : $"\n{MessageText.Format(BenchUserText.OtherHashName)}";
        return new EyeNotReadyHoles(reason, otherName, hashSetting);
    }
}
