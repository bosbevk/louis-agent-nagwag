using System.ComponentModel;

namespace Nagwag.Bench.Checks.Messages;

/// <summary>What the program says to the person who has the judge asked.</summary>
public enum JudgeUserText
{
    [Description("What the judge costs can't be counted with these settings, so no spending limit could hold.")]
    NoLedger
}
