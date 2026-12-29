using System.ComponentModel;

namespace Nagwag.Bench.Cli.Messages.Spotter;

/// <summary>
/// Why the spotter is off though it was switched on: the middle of the one sentence the person reads. None names a
/// path, which is for the log.
/// </summary>
/// <seealso href="https://github.com/bosbevk/louis-agent/blob/main/src/docs/adr/0009-message-text-as-enum-templates.md">the framework's ADR 0009: message text as enum templates</seealso>
public enum SpotterOffText
{
    [Description("its file isn't on this computer")] NoModel,

    [Description("its file isn't the one I know")] AnotherModel,

    [Description("I can't open its file")] ModelUnreadable,

    [Description("its program files are missing")] NoProgramFiles,

    [Description("its program files aren't the ones I know")] OtherProgramFiles,

    [Description("I can't open its program files")] ProgramFilesUnreadable,

    [Description("there are files beside its program files that I don't know")] ExtraFiles,

    [Description("it only works on Windows for now")] OtherSystem,

    [Description("it took too long to start")] TooSlow,

    [Description("it didn't start, and the log says why")] DidntStart
}
