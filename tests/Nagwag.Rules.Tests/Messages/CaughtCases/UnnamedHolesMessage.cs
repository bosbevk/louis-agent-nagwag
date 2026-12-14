using DescriptionAttribute = System.ComponentModel.DescriptionAttribute;

namespace Nagwag.Rules.Tests.Messages.CaughtCases;

/// <summary>
/// A message with a hole in its template and no holes record, so only the missing-record check names it.
/// </summary>
public enum UnnamedHolesMessage
{
    [Description("The lights are at {Level}.")]
    HasNoRecord
}
